// RPGスタジオ for Unity — 書き出したゲーム (StreamingAssets/Games/<フォルダ>) を読みこむ
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEngine;

namespace RPGAtelier
{
    public class TileInfo { public int id, row, anim; public bool pass, over, quad; public string name; }

    public class GameData
    {
        public string dir;
        public JV P;
        public Texture2D tiles;
        public readonly Dictionary<int, TileInfo> tileInfo = new Dictionary<int, TileInfo>();
        public readonly Dictionary<string, Texture2D> sprites = new Dictionary<string, Texture2D>();  // "c:hero" など
        public readonly Dictionary<string, Texture2D> pc = new Dictionary<string, Texture2D>();
        readonly Dictionary<string, Texture2D> icons = new Dictionary<string, Texture2D>();
        /// <summary>アイテム・わざの アイコン: ゲームの icons/ → 共通 (Resources/Icons) の じゅんに さがす</summary>
        public Texture2D Icon(string k)
        {
            if (string.IsNullOrEmpty(k)) return null;
            if (icons.TryGetValue(k, out var t)) return t;
            string f = dir == null ? null : Path.Combine(dir, "icons", k + ".png");
            t = f != null && File.Exists(f) ? Tex(f, FilterMode.Bilinear) : Resources.Load<Texture2D>("Icons/" + k);
            icons[k] = t; return t;
        }       // "hero", "hero_face", "hero_e1"
        public readonly Dictionary<string, Texture2D> enemies = new Dictionary<string, Texture2D>();  // 敵の id
        public readonly Dictionary<string, Texture2D> images = new Dictionary<string, Texture2D>();   // P.images のキー

        public string Title => P["title"]["name"].Or(P["name"].S);

        public static string GamesRoot => Path.Combine(Application.streamingAssetsPath, "Games");

        /// <summary>遊べるゲームの フォルダ一覧</summary>
        public static List<string> FindGames()
        {
            var r = new List<string>();
            if (!Directory.Exists(GamesRoot)) return r;
            foreach (var d in Directory.GetDirectories(GamesRoot)) if (File.Exists(Path.Combine(d, "game.json"))) r.Add(d);
            r.Sort(StringComparer.Ordinal);
            return r;
        }
        public static string PeekTitle(string dir)
        {
            try { var p = JV.Parse(File.ReadAllText(Path.Combine(dir, "game.json"))); return p["title"]["name"].Or(p["name"].Or(Path.GetFileName(dir))); }
            catch { return Path.GetFileName(dir); }
        }

        public static GameData Load(string dir)
        {
            var g = new GameData { dir = dir };
            g.P = JV.Parse(File.ReadAllText(Path.Combine(dir, "game.json")));
            g.tiles = Tex(Path.Combine(dir, "tiles.png"), FilterMode.Point);
            foreach (var t in g.P["_tiles"].Items)
                g.tileInfo[t["id"].I] = new TileInfo { id = t["id"].I, row = t["row"].I, anim = t["anim"].I, pass = t["p"].B, over = t["over"].B, quad = t["quad"].B, name = t["n"].S };
            MergeTex(g);
            foreach (var f in Files(dir, "sprites"))
            {
                var n = Path.GetFileNameWithoutExtension(f); int u = n.IndexOf('_');
                if (u > 0) g.sprites[n.Substring(0, u) + ":" + n.Substring(u + 1)] = Tex(f, FilterMode.Point);
            }
            foreach (var f in Files(dir, "enemies")) g.enemies[Path.GetFileNameWithoutExtension(f)] = Smooth(Tex(f, FilterMode.Point));
            foreach (var kv in g.P["images"].Pairs)
            {
                var f = Path.Combine(dir, "images", kv.Value.S + ".png");
                if (File.Exists(f)) { var tx = Tex(f, FilterMode.Point); g.images[kv.Key] = kv.Key.StartsWith("e") ? Smooth(tx) : tx; }
            }
            return g;
        }
        // 絵の パーツ (木・建物など) が 入っていない ゲームにも、キットに 入っている 絵を くわえる (前に 書き出した ゲームでも つかえる)
        static void MergeTex(GameData g)
        {
            try
            {
                var ja = Resources.Load<TextAsset>("RPGAtelierTex/tiles_ex"); var pa = Resources.Load<TextAsset>("RPGAtelierTex/tiles_ex_png"); if (ja == null || pa == null) return;
                var J = JV.Parse(ja.text); if (!g.P["_tgrp"].IsObj) g.P["_tgrp"] = J["tgrp"];
                var miss = J["tiles"].Items.Where(t => !g.tileInfo.ContainsKey(t["id"].I)).ToList(); if (miss.Count == 0) return;
                var ex = new Texture2D(2, 2, TextureFormat.RGBA32, false); ex.LoadImage(pa.bytes);
                int h1 = g.tiles.height, h2 = ex.height, W = Math.Max(g.tiles.width, ex.width);
                var nt = new Texture2D(W, h1 + h2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "tiles+ex" };
                nt.SetPixels32(new Color32[W * (h1 + h2)]);
                nt.SetPixels(0, h2, g.tiles.width, h1, g.tiles.GetPixels()); nt.SetPixels(0, 0, ex.width, h2, ex.GetPixels()); nt.Apply();
                int off = h1 / 16;
                foreach (var t in miss) g.tileInfo[t["id"].I] = new TileInfo { id = t["id"].I, row = t["row"].I + off, anim = 0, pass = t["p"].B, over = t["over"].B, quad = t["quad"].B, name = t["n"].S };
                g.tiles = nt;
            }
            catch (Exception e) { Debug.LogWarning("RPGスタジオ: 絵の パーツを よみこめませんでした " + e.Message); }
        }
        static IEnumerable<string> Files(string dir, string sub)
        {
            var d = Path.Combine(dir, sub);
            return Directory.Exists(d) ? Directory.GetFiles(d, "*.png") : Array.Empty<string>();
        }
        /// <summary>大きい絵 (イラスト) は なめらかに、小さい ドット絵は くっきり</summary>
        static Texture2D Smooth(Texture2D t) { if (t != null && t.width > 64) t.filterMode = FilterMode.Bilinear; return t; }
        public static Texture2D Tex(string path, FilterMode fm)
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (File.Exists(path)) t.LoadImage(File.ReadAllBytes(path));
            t.filterMode = fm; t.wrapMode = TextureWrapMode.Clamp; t.name = Path.GetFileName(path);
            return t;
        }
        public static string Safe(string s)
        {
            var c = (s ?? "").ToCharArray();
            for (int i = 0; i < c.Length; i++) if (!(char.IsLetterOrDigit(c[i]) && c[i] < 128) && c[i] != '_' && c[i] != '-') c[i] = '_';
            return new string(c);
        }

        // ---------- 絵をさがす ----------
        public Texture2D Face(string k, int ex)
        {
            if (string.IsNullOrEmpty(k) || k == "-") return null;
            int hh = k.IndexOf('#'); if (hh > 0) { if (ex <= 0) int.TryParse(k.Substring(hh + 1), out ex); k = k.Substring(0, hh); }   // 表情つきの 顔 'pc:key#3'
            if (k.StartsWith("pc:"))
            {
                var key = k.Substring(3);
                if (ex > 0) { var e = PC(key + "_e" + ex); if (e != null) return e; }
                return PC(key + "_face");
            }
            return images.TryGetValue(k, out var im) ? im : null;
        }
        /// <summary>ドットのキャラの絵 (32x64)。自分の絵 (img:) は その場で 作る</summary>
        public Texture2D Sprite(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (sprites.TryGetValue(id, out var s)) return s;
            if (id.StartsWith("o:") || id.StartsWith("c:"))
            {
                // あとから ふえた 絵 (船など) は おためしゲームの フォルダから (自動更新で 入る)
                var f = Path.Combine(Application.streamingAssetsPath, "Games", "rpg_sample", "sprites", id.Replace(':', '_') + ".png");
                s = File.Exists(f) ? Tex(f, FilterMode.Point) : null; sprites[id] = s; return s;
            }
            if (!id.StartsWith("img:")) return null;
            var im = Image(id.Substring(4)); if (im == null) return null;
            // 2コマ × 4方向。2コマめは 1ドット ちぢめて 歩いているように
            var src = im.GetPixels32(); int iw = im.width, ih = im.height; var o = new Color32[32 * 64];
            for (int f = 0; f < 2; f++) for (int d = 0; d < 4; d++)
                {
                    int top = d * 16 + f, hh = 16 - f;
                    for (int y = 0; y < hh; y++) for (int x = 0; x < 16; x++)
                        {
                            int sx = x * iw / 16, sy = y * ih / hh;               // 上から
                            var c = src[(ih - 1 - sy) * iw + sx];
                            o[(63 - (top + y)) * 32 + f * 16 + x] = c;
                        }
                }
            s = new Texture2D(32, 64, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            s.SetPixels32(o); s.Apply(); sprites[id] = s; return s;
        }
        public Texture2D Image(string k) => !string.IsNullOrEmpty(k) && images.TryGetValue(k, out var t) ? t : null;
        /// <summary>敵の絵: 自分の絵なら その画像、ちがえば 見た目と色から作る</summary>
        public Texture2D Enemy(JV e)
        {
            if (e["img"].B)
            {
                if (enemies.TryGetValue(Safe(e["id"].S), out var t)) return t;
                var im = Image(e["img"].S); if (im != null) return im;
            }
            var art = e["art"].Or("slime");
            if (art.StartsWith("pc:")) { var mt = PC(art.Substring(3) + "_b"); if (mt != null) return mt; art = "slime"; }
            var key = "art:" + art + e["col"].S;
            if (!enemies.TryGetValue(key, out var a)) enemies[key] = a = EnemyArt.Make(art, e["col"].S);
            return a;
        }

        // イラストのキャラ: 共通フォルダ (StreamingAssets/RPGAtelier/chars) → ゲームのフォルダ の じゅんに さがす
        public static string CharsRoot => Path.Combine(Application.streamingAssetsPath, "RPGAtelier", "chars");
        public Texture2D PC(string name)
        {
            if (pc.TryGetValue(name, out var t)) return t;
            // 共通フォルダの 絵が あれば そちらを つかう (絵の なおしが すぐ はんえい される)
            string f = Path.Combine(CharsRoot, name + ".png");
            if (!File.Exists(f)) f = Path.Combine(dir, "pc", name + ".png");
            t = File.Exists(f) ? Tex(f, FilterMode.Bilinear) : null;
            pc[name] = t; return t;
        }

        public const float PCW = 22, PCH = PCW * 128 / 96;
        /// <summary>キャラを描く。f: 0=立ち 1,2=一歩</summary>
        public void DrawSprite(string id, float x, float y, int dir, int f)
        {
            if (string.IsNullOrEmpty(id) || id == "none") return;
            dir = ((dir % 4) + 4) % 4;
            if (id.StartsWith("pc:"))
            {
                var im = PC(id.Substring(3)); if (im == null) return;
                int col = new[] { 1, 0, 2 }[((f % 3) + 3) % 3];
                Gfx.Img(im, col * 96, dir * 128, 96, 128, x + 8 - PCW / 2, y + 18 - PCH, PCW, PCH, 1, false);
                return;
            }
            var s = Sprite(id); if (s == null) return;
            int fr = id.StartsWith("o:") ? f % 2 : (f != 0 ? 1 : 0);
            Gfx.Img(s, fr * 16, dir * 16, 16, 16, Mathf.Round(x), Mathf.Round(y), 16, 16);
        }
        // もようの 床 (quad): マスの 位置で 4分の1ずつ つかう (data.js の tileXY と おなじ)
        public int QF(int id, int x, int y, int frame) => tileInfo.TryGetValue(id, out var t) && t.quad ? (x & 1) + (y & 1) * 2 : frame;
        public void DrawTile(int id, int frame, float x, float y)
        {
            if (!tileInfo.TryGetValue(id, out var t)) return;
            int f = t.quad ? frame % 4 : t.anim > 0 ? frame % t.anim : 0;
            Gfx.Img(tiles, f * 16, t.row * 16, 16, 16, x, y, 16, 16);
        }

        // ---------- つながる 地形 (data.js の tileAuto と おなじ: 水・道・砂などの ふちに となりの 地面を まぜる) ----------
        static readonly Dictionary<int, int> AC = new Dictionary<int, int> { { 6, 0 }, { 5, 1 }, { 22, 1 }, { 21, 2 }, { 3, 4 }, { 4, 4 }, { 16, 5 } };
        static readonly Dictionary<int, int> SOFTB = new Dictionary<int, int> { { 1, 1 }, { 2, 2 }, { 24, 24 }, { 17, 17 }, { 7, 1 }, { 8, 1 }, { 470, 470 }, { 471, 471 }, { 472, 472 }, { 473, 473 } };
        static readonly int[][] NB8 = { new[] { 0, -1 }, new[] { 1, 0 }, new[] { 0, 1 }, new[] { -1, 0 }, new[] { 1, -1 }, new[] { 1, 1 }, new[] { -1, 1 }, new[] { -1, -1 } };
        static int AcSrc(int self, int nb) { if (nb < 0 || nb == self) return 0; if (AC.TryGetValue(nb, out var h)) return h > AC[self] ? nb : 0; return SOFTB.TryGetValue(nb, out var b) ? b : 0; }
        static int AcNoise(int i, int s) => 3 + ((i * 5 + s * 7) % 4 == 0 ? 1 : 0) - ((i * 3 + s) % 5 == 0 ? 1 : 0);
        static int AcPick(int x, int y, bool[] s, bool[] d)
        {
            int[] dep = { AcNoise(x, 0), AcNoise(y, 1), AcNoise(x, 2), AcNoise(y, 3) }, dist = { y, 15 - x, 15 - y, x };
            int best = -1, bv = 99;
            for (int k = 0; k < 4; k++) if (s[k] && dist[k] < dep[k] && dist[k] - dep[k] < bv) { bv = dist[k] - dep[k]; best = k; }
            if (best >= 0) return best;
            const int R = 6; int[][] C = { new[] { 0, 1, 15 - R, R }, new[] { 1, 2, 15 - R, 15 - R }, new[] { 2, 3, R, 15 - R }, new[] { 3, 0, R, R } };
            foreach (var c in C) { int a = c[0], b = c[1], cx = c[2], cy = c[3]; if (!s[a] || !s[b]) continue; bool inX = a == 1 || b == 1 ? x > cx : x < cx, inY = a == 2 || b == 2 ? y > cy : y < cy; if (inX && inY && (x - cx) * (x - cx) + (y - cy) * (y - cy) > (R - 2.5) * (R - 2.5)) return dist[a] < dist[b] ? a : b; }
            int[][] D = { new[] { 0, 1, 15, 0 }, new[] { 1, 2, 15, 15 }, new[] { 2, 3, 0, 15 }, new[] { 3, 0, 0, 0 } };
            for (int k = 0; k < 4; k++) { int a = D[k][0], b = D[k][1], cx = D[k][2], cy = D[k][3]; if (d[k] && !s[a] && !s[b] && (x - cx) * (x - cx) + (y - cy) * (y - cy) < 10) return 4 + k; }
            return -1;
        }
        readonly Dictionary<string, Texture2D> acTex = new Dictionary<string, Texture2D>();
        readonly Dictionary<long, Color32[]> tilePx = new Dictionary<long, Color32[]>();
        // タイルの ピクセル (上から下の じゅん)
        Color32[] TilePx(int id, int f)
        {
            long key = id * 16L + f; if (tilePx.TryGetValue(key, out var px)) return px;
            var t = tileInfo[id]; var raw = tiles.GetPixels(f * 16, tiles.height - (t.row + 1) * 16, 16, 16); px = new Color32[256];
            for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++) px[y * 16 + x] = raw[(15 - y) * 16 + x];
            return tilePx[key] = px;
        }
        readonly Dictionary<long, Color32> tileAvg = new Dictionary<long, Color32>();
        /// <summary>タイルの 平均の 色 (ミニマップ用)</summary>
        public Color32 TileAvg(int id, int[] n = null)
        {
            if (!tileInfo.ContainsKey(id)) return new Color32(0, 0, 0, 255);
            var tex = n != null ? TileAuto(id, 0, n) : null; long key = tex != null ? -1 - tex.GetInstanceID() * 1L : id;
            if (tileAvg.TryGetValue(key, out var c)) return c;
            Color32[] px = tex != null ? tex.GetPixels32() : TilePx(id, 0); double r = 0, g = 0, b = 0, a = 0;
            foreach (var q in px) { double w = q.a / 255.0; r += q.r * w; g += q.g * w; b += q.b * w; a += w; }
            if (a <= 0) a = 1; c = new Color32((byte)(r / a), (byte)(g / a), (byte)(b / a), 255); return tileAvg[key] = c;
        }
        public static int[] Neighbors(Func<int, int, int> at, int w, int h, int x, int y)
        {
            var n = new int[8]; for (int k = 0; k < 8; k++) { int X = x + NB8[k][0], Y = y + NB8[k][1]; n[k] = X < 0 || Y < 0 || X >= w || Y >= h ? -1 : at(X, Y); } return n;
        }
        /// <summary>つなげた タイルの 絵 (つなげる ひつようが なければ null)</summary>
        public Texture2D TileAuto(int id, int frame, int[] n)
        {
            if (!AC.ContainsKey(id) || !tileInfo.TryGetValue(id, out var t)) return null;
            var s = new int[4]; var d = new int[4]; bool any = false;
            for (int k = 0; k < 4; k++) { s[k] = AcSrc(id, n[k]); d[k] = AcSrc(id, n[4 + k]); if (s[k] != 0 && !tileInfo.ContainsKey(s[k])) s[k] = 0; if (d[k] != 0 && !tileInfo.ContainsKey(d[k])) d[k] = 0; any |= s[k] != 0 || d[k] != 0; }
            if (!any) return null;
            int ff = t.anim > 0 ? frame % t.anim : 0; string key = id + ":" + ff + ":" + string.Join(",", s) + ":" + string.Join(",", d);
            if (acTex.TryGetValue(key, out var tex)) return tex;
            var px = (Color32[])TilePx(id, ff).Clone(); var src = new Color32[8][]; for (int k = 0; k < 4; k++) { if (s[k] != 0) src[k] = TilePx(s[k], ff); if (d[k] != 0) src[4 + k] = TilePx(d[k], ff); }
            bool[] bs = Array.ConvertAll(s, v => v != 0), ds = Array.ConvertAll(d, v => v != 0); var band = new bool[256];
            for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++) { int k = AcPick(x, y, bs, ds); if (k < 0) continue; band[y * 16 + x] = true; var q = src[k][y * 16 + x]; q.a = 255; px[y * 16 + x] = q; }
            if (id == 5 || id == 6)
                for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++)
                    {
                        if (band[y * 16 + x]) continue; bool nb = (x > 0 && band[y * 16 + x - 1]) || (x < 15 && band[y * 16 + x + 1]) || (y > 0 && band[(y - 1) * 16 + x]) || (y < 15 && band[(y + 1) * 16 + x]); if (!nb) continue;
                        var c = px[y * 16 + x]; px[y * 16 + x] = new Color32((byte)Math.Round(c.r * 0.4 + 230 * 0.6), (byte)Math.Round(c.g * 0.4 + 244 * 0.6), (byte)Math.Round(c.b * 0.4 + 255 * 0.6), c.a);
                    }
            var outp = new Color32[256]; for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++) outp[(15 - y) * 16 + x] = px[y * 16 + x];
            tex = new Texture2D(16, 16, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; tex.SetPixels32(outp); tex.Apply(false);
            return acTex[key] = tex;
        }
        public void DrawTileAuto(int id, int frame, float x, float y, int[] n)
        {
            var tex = TileAuto(id, frame, n); if (tex != null) Gfx.Img(tex, x, y, 16, 16, 1, false); else DrawTile(id, frame, x, y);
        }

        // ---------- 計算 (data.js と おなじ) ----------
        public static double Rnd(double v) => Math.Floor(v + 0.5);   // Math.round
        static double GShape(string t, double x) => t == "mid" ? x * x * (3 - 2 * x) : Math.Pow(x, t == "early" ? 0.55 : t == "late" ? 1.8 : 1);
        // じゆうの 点: レベル 10,20,…,90 で「レベル1 → レベル99 の どこまで のびたか (%)」
        public static readonly int[] GLV = { 1, 10, 20, 30, 40, 50, 60, 70, 80, 90, 99 };
        public static string GType(JV a, string k) { var g = a["g"]; string t = g["t_" + k].S; if (t == "") t = g["type"].S; return t == "" ? "normal" : t; }
        public static double[] GPts(JV a, string k)
        {
            var c = a["g"]["c_" + k]; if (c.IsArr && c.Count == 9) return c.Items.Select(x => x.D).ToArray();
            string t0 = a["g"]["type"].S; if (t0 == "" || t0 == "custom") t0 = "normal"; return GLV.Skip(1).Take(9).Select(l => Rnd(GShape(t0, (l - 1) / 98.0) * 100)).ToArray();
        }
        public static double GrowFrac(JV a, string k, int lv)
        {
            lv = Math.Max(1, Math.Min(99, lv)); string t = GType(a, k); if (t != "custom") return GShape(t, (lv - 1) / 98.0);
            var Q = new List<double> { 0 }; Q.AddRange(GPts(a, k)); Q.Add(100); int i = 0; while (i < 9 && lv > GLV[i + 1]) i++;
            return (Q[i] + (Q[i + 1] - Q[i]) * (lv - GLV[i]) / (double)(GLV[i + 1] - GLV[i])) / 100;
        }
        static double ExpK(string t) => t == "fast" ? 0.7 : t == "slow" ? 1.4 : 1;
        public static int GrowAuto(JV a, string k)
        {
            double v = a[k].D, L = 98;
            switch (k)
            {
                case "hp": return (int)Rnd(v * (1 + 0.14 * L) + 2 * L);
                case "mp": return v != 0 ? (int)Rnd(v * (1 + 0.12 * L) + L) : 0;
                case "atk": return (int)Rnd(v * (1 + 0.09 * L) + L);
                case "def": case "mdf": return (int)Rnd(v * (1 + 0.09 * L) + L * 0.6);
                case "mat": return (int)Rnd(v * (1 + 0.09 * L) + L);
                default: return (int)Rnd(v * (1 + 0.07 * L) + L * 0.5);
            }
        }
        public static double GrowMax(JV a, string k) { var g = a["g"][k]; return !g.IsNull && g.S != "" ? g.D : GrowAuto(a, k); }
        // 魔力・魔力防御: 入れていない (からっぽ) ときは こうげき・ぼうぎょと おなじ (engine.js の stK / eMat / eMdf と おなじ)
        public static bool NoV(JV v) => v.IsNull || v.S == "";
        public static string StK(JV a, string k) => k == "mat" && NoV(a["mat"]) ? "atk" : k == "mdf" && NoV(a["mdf"]) ? "def" : k;
        public static double EMat(JV e) => NoV(e["mat"]) ? e["atk"].D : e["mat"].D;
        public static double EMdf(JV e) => NoV(e["mdf"]) ? e["def"].D : e["mdf"].D;
        public static int GrowVal(JV a, string k, int lv)
        {
            k = StK(a, k); double v1 = a[k].D;
            return (int)Math.Max(0, Rnd(v1 + (GrowMax(a, k) - v1) * GrowFrac(a, k, lv)));
        }
        public static int ExpNeed(JV a, int lv)
        {
            if (lv <= 1) return 0; var g = a == null ? JV.Obj() : a["g"];
            if (g["exp"].S == "custom") return (int)Rnd((g["e1"].D > 0 ? g["e1"].D : 14) * Math.Pow(lv - 1, (g["ep"].D > 0 ? g["ep"].D : 188) / 100));
            return (int)Rnd((8.0 * (lv - 1) * (lv - 1) + 6 * (lv - 1)) * ExpK(g["exp"].S));
        }

        // バランスの 目安 (Web 版 mapBal と おなじ 計算): 敵2体と 戦って HPの 35%いかの へりで かてる いちばん ひくい レベル
        public struct Bal { public int lv, exp, gold, from1, next; }
        public static Bal? MapBal(JV P, JV enc)
        {
            if (enc == null || enc["rate"].I <= 0 || enc["list"].Count == 0) return null;
            var E0 = new List<JV>(); foreach (var id in enc["list"].Items) { foreach (var e in P["enemies"].Items) if (e["id"].S == id.S) { E0.Add(e); break; } }
            if (E0.Count == 0) return null;
            int pm = Math.Max(1, Math.Min(6, P["pmax"].I > 0 ? P["pmax"].I : 4));
            var ids = new List<string>(); if (P["party"].Count > 0) foreach (var x in P["party"].Items) ids.Add(x.S); else if (P["actors"].Count > 0) ids.Add(P["actors"][0]["id"].S);
            var A = new List<JV>(); foreach (var id in ids) { if (A.Count >= pm) break; foreach (var a in P["actors"].Items) if (a["id"].S == id) { A.Add(a); break; } }
            if (A.Count == 0) return null;
            const int N = 2; var ES = new List<JV>(); foreach (var e in E0) ES.Add(EnemyAt(e, enc["lv"].I > 0 ? enc["lv"].I : (int)e["lv"].Or(1), P["diff"].S));
            double Avg(string k) { double s = 0; foreach (var e in ES) s += e[k].D; return s / ES.Count; }
            double eh = Avg("hp"), ea = Avg("atk"), ed = Avg("def");
            double Loss(int L)
            {
                double give = 0, take = 0, hp = 0;
                foreach (var a in A) { give += Math.Max(1, GrowVal(a, "atk", L) - ed * 0.5); take += Math.Max(1, ea - GrowVal(a, "def", L) * 0.5); hp += GrowVal(a, "hp", L); }
                take /= A.Count; double rounds = Math.Ceiling(eh * N / give); return rounds * take * (N + 1) / 2 / hp;
            }
            int lv = 1; while (lv < 99 && Loss(lv) > 0.35) lv++;
            int exp = (int)Rnd(Avg("exp") * N), gold = (int)Rnd(Avg("gold") * N); var a0 = A[0];
            int Fights(int l0, int l1) => exp > 0 ? (int)Math.Ceiling(Math.Max(0, ExpNeed(a0, l1) - ExpNeed(a0, l0)) / (double)exp) : 0;
            return new Bal { lv = lv, exp = exp, gold = gold, from1 = Fights(1, lv), next = Fights(lv, lv + 1) };
        }

        public static readonly (string k, string n)[] ICONS = { ("sword", "つるぎ"), ("flamesword", "ほのおの つるぎ"), ("dagger", "たんけん"), ("katana", "かたな"), ("axe", "おの"), ("hammer", "ハンマー"), ("spear", "やり"), ("trident", "トライデント"), ("bow", "ゆみ"), ("crossbow", "ボウガン"), ("quiver", "やの つつ"), ("shuriken", "しゅりけん"), ("staff", "まほうの つえ"), ("wand", "ほしの ステッキ"), ("mace", "トゲの こんぼう"), ("scythe", "おおがま"), ("helm", "かぶと"), ("wizhat", "まほうの ぼうし"), ("crown", "おうかん"), ("hood", "フード"), ("plate", "てつの よろい"), ("leather", "かわの よろい"), ("robe", "まほうの ローブ"), ("cape", "マント"), ("woodshield", "木の たて"), ("holyshield", "聖なる たて"), ("gauntlet", "こて"), ("leatherboots", "かわの ブーツ"), ("ring", "ゆびわ"), ("necklace", "くびかざり"), ("bracelet", "うでわ"), ("wingcharm", "つばさの おまもり"), ("potion_r", "赤い くすり"), ("potion_b", "青い くすり"), ("potion_g", "緑の くすり"), ("elixir", "金の くすり"), ("herb", "やくそう"), ("lavender", "ラベンダー"), ("mushroom", "きのこ"), ("rainbowfeather", "にじいろの はね"), ("bread", "パン"), ("meat", "にく"), ("cheese", "チーズ"), ("apple", "りんご"), ("fish", "さかな"), ("berry", "きのみ"), ("honey", "はちみつ"), ("soup", "スープ"), ("key", "カギ"), ("lock", "カギ (しまった)"), ("chest", "宝箱"), ("coins", "コイン"), ("bag", "リュック"), ("map", "地図"), ("compass", "方位磁石"), ("hourglass", "砂時計"), ("letter", "手紙"), ("scroll", "まきもの"), ("book", "本"), ("quill", "羽ペン"), ("lantern", "ランタン"), ("rope", "ロープ"), ("pickaxe", "つるはし"), ("tent", "テント"), ("fire", "ほのお"), ("ice", "こおり"), ("thunder", "かみなり"), ("wind", "かぜ"), ("water", "みず"), ("earth", "つち"), ("moon", "つき"), ("sun", "たいよう"), ("heart", "ハート"), ("heal", "かいふく"), ("angelwings", "天使の はね"), ("barrier", "バリア"), ("skull", "ドクロ"), ("shackle", "かせ"), ("sleep", "ねむり"), ("broken", "われた ハート"), ("swords", "剣が 2本"), ("target", "まと"), ("boots", "はやての くつ"), ("fist", "こぶし"), ("gear", "はぐるま"), ("house", "いえ"), ("star", "ほし"), ("flag", "はた"), ("stall", "おみせ"), ("castle", "おしろ"), ("cave", "どうくつ"), ("ship", "ふね"), ("crystal", "クリスタル"), ("talk", "ふきだし"), ("trophy", "トロフィー"), ("purse", "がまぐち"), ("silver", "銀の かたまり"), ("goldore", "金の 原石"), ("ruby", "ルビー"), ("amethyst", "アメジスト"), ("wood", "まるた"), ("cotton", "わた"), ("cloth", "ぬの"), ("fur", "けがわ"), ("fang", "きば"), ("scale", "うろこ"), ("bone", "ほね"), ("drop", "しずく"), ("pearl", "しんじゅ"), ("coral", "さんご"), ("web", "くものす"), ("wing", "つばさ"), ("firesword", "ほのおの 剣"), ("claw", "ツメあと"), ("bomb", "ばくだん"), ("meteor", "いんせき"), ("up", "上 やじるし"), ("down", "下 やじるし"), ("unlock", "カギ (あいた)"), ("check", "チェック"), ("note", "音符"), ("speaker", "スピーカー"), ("lens", "むしめがね"), ("pin", "目じるし"), ("bell", "ベル"), ("vortex", "うず"), ("grimoire", "まどうしょ"), ("orb", "すいしょう玉"), ("firstaid", "きゅうきゅうばこ"), ("bandage", "ほうたい"), ("spray", "スプレー"), ("pillbottle", "くすりびん"), ("petbottle", "ペットボトル"), ("energycan", "エナジードリンク"), ("coffee", "コーヒー"), ("milk", "いちごミルク"), ("onigiri", "おにぎり"), ("sandwich", "サンドイッチ"), ("melonpan", "メロンパン"), ("pudding", "プリン"), ("goldkey", "金の かぎ"), ("cardkey", "カードキー"), ("smartphone", "スマホ"), ("flashlight", "かいちゅうでんとう"), ("goldcoin", "金貨"), ("cash", "さつたば"), ("wallet", "さいふ"), ("piggybank", "ぶたの ちょきんばこ"), ("envelope", "ふうとう"), ("notebook", "手帳"), ("citymap", "町の 地図"), ("goldcompass", "金の コンパス"), ("usb", "USBメモリ"), ("camera", "カメラ"), ("radio", "ラジオ"), ("battery", "でんち"), ("redgem", "赤い 宝石"), ("pearlneck", "しんじゅの ネックレス"), ("sapphirering", "青い 宝石の ゆびわ"), ("luckycat", "まねきねこ"), ("pistol", "ピストル"), ("pistol2", "ぎんの ピストル"), ("goldpistol", "金の ピストル"), ("redpistol", "赤い ピストル"), ("smg", "マシンガン"), ("rifle", "ライフル"), ("assault", "アサルトライフル"), ("raygun", "光線銃"), ("bronzekey", "銅の かぎ"), ("silverkey", "銀の かぎ"), ("redcard", "赤い カードキー"), ("pill_b", "青い くすりびん"), ("pill_g", "緑の くすりびん"), ("bluegem", "青い 宝石"), ("greengem", "緑の 宝石"), ("purplegem", "紫の 宝石") };

        // メッセージの {アイコン:herb} / {アイコン:やくそう} → 1文字 (U+E000 + 番号)
        public const char ICON_PUA = '\uE000';
        static readonly System.Text.RegularExpressions.Regex ICON_RE = new System.Text.RegularExpressions.Regex(@"\{アイコン[:：]([^}]+)\}");
        public static string IconTok(string s)
        {
            if (string.IsNullOrEmpty(s) || s.IndexOf("{アイコン", StringComparison.Ordinal) < 0) return s ?? "";
            return ICON_RE.Replace(s, m => { var k = m.Groups[1].Value.Trim(); for (int i = 0; i < ICONS.Length; i++) if (ICONS[i].k == k || ICONS[i].n == k) return ((char)(ICON_PUA + i)).ToString(); return m.Value; });
        }
        public static string IconOf(char ch) { int i = ch - ICON_PUA; return i >= 0 && i < ICONS.Length ? ICONS[i].k : null; }

        // 装備の しゅるい と 欄 (作品で 共通 / キャラごとに かえられる。Web 版 etypes / slotsOf)
        public static readonly (string id, string name)[] ETYPES_DEF = { ("weapon", "ぶき"), ("shield", "盾"), ("head", "頭"), ("armor", "体"), ("foot", "足"), ("acc", "アクセサリー") };
        public static readonly string[] DEF_TYPES = { "armor", "shield", "head", "foot" };
        // まえの データに 盾・頭・足を たす (1かいだけ。Web 版 fixEtypes)
        public static void FixEtypes(JV P)
        {
            if (P["et2"].B) return; P["et2"] = true; if (!P["etypes"].IsArr || P["etypes"].Count == 0) return;
            for (int i = 0; i < ETYPES_DEF.Length; i++) { var d = ETYPES_DEF[i]; if (!P["etypes"].Items.Any(t => t["id"].S == d.id)) { var q = JV.Obj(); q["id"] = d.id; q["name"] = d.name; P["etypes"].Insert(System.Math.Min(i, P["etypes"].Count), q); } }
            var a = P["etypes"].Items.FirstOrDefault(t => t["id"].S == "armor"); if (a != null && a["name"].S == "よろい") a["name"] = "体";
        }
        public static List<(string id, string name)> ETypes(JV P) { var r = new List<(string, string)>(); foreach (var t in P["etypes"].Items) if (t["id"].S != "") r.Add((t["id"].S, t["name"].Or(t["id"].S))); if (r.Count == 0) r.AddRange(ETYPES_DEF); return r; }
        public static List<(string n, string t)> Slots(JV P, JV a)
        {
            JV src = a != null && a["slotOn"].B && a["slots"].Count > 0 ? a["slots"] : P["slots"].Count > 0 ? P["slots"] : null; var r = new List<(string, string)>();
            if (src == null) { r.Add(("ぶき", "weapon")); r.Add(("よろい", "armor")); r.Add(("アクセサリー", "acc")); return r; }
            foreach (var s in src.Items) r.Add((s["n"].S, s["t"].S)); return r;
        }
        // 装備の カテゴリ (Web 版 canEquip): アイテムの ecat (そうびできる カテゴリ) と onlyA (専用キャラ)。どちらも からなら だれでも
        public static bool CanEquip(JV a, string aid, JV it)
        {
            if (it == null) return false; var oa = it["onlyA"].Items.Select(x => x.S).ToList(); var oc = it["ecat"].Items.Select(x => x.S).ToList();
            // 武器タイプ: キャラ・職業で 決めて いれば、それ以外の 武器タイプは 装備できない (data.js の canEquip と 同じ)
            if (it["wtype"].S != "" && a != null && a["wts"].Count > 0 && !a["wts"].Items.Any(x => x.S == it["wtype"].S) && !oa.Contains(aid)) return false;
            if (oa.Count == 0 && oc.Count == 0) return true; if (oa.Contains(aid)) return true;
            return a != null && a["cats"].Items.Any(c => oc.Contains(c.S));
        }
        public static bool IsEquip(JV P, JV it) => it != null && ETypes(P).Any(t => t.id == it["kind"].S);
        // 効果の 名前 (装備・パッシブスキル・キャラの 特殊効果で おなじ)
        public static readonly string[] TRK = { "cnt", "cover", "adds", "slay", "slayM", "p_hp", "p_mp", "p_atk", "p_def", "p_spd", "crit", "dbl", "bareA", "bareC", "bareDbl", "elw", "ailA", "ailAP", "guard", "elr", "regen", "mpr", "mpc", "expUp", "goldUp" };

        // ダメージの 計算式: a = つかう人, b = あいて, v[1] = 変数。+ - * / % ( ) と min max rand abs floor round ceil。まちがいは NaN
        public static double CalcF(string src, Dictionary<string, double> a, Dictionary<string, double> b, JV v)
        {
            if (string.IsNullOrWhiteSpace(src)) return double.NaN;
            try { var p = new FParser { s = src, a = a, b = b, v = v }; double r = p.Add(); p.Ws(); return p.i < src.Length || double.IsNaN(r) || double.IsInfinity(r) ? double.NaN : r; }
            catch (FormatException) { return double.NaN; }
        }
        class FParser
        {
            public string s; public int i; public Dictionary<string, double> a, b; public JV v;
            public void Ws() { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }
            static void Fail() => throw new FormatException();
            char C => i < s.Length ? s[i] : '\0';
            string Id() { int j = i; if (!(char.IsLetter(C) && C < 128 || C == '_')) Fail(); while (i < s.Length && (s[i] < 128 && char.IsLetterOrDigit(s[i]) || s[i] == '_')) i++; return s.Substring(j, i - j); }
            double Prim()
            {
                Ws(); char ch = C;
                if (ch == '(') { i++; double x = Add(); Ws(); if (C != ')') Fail(); i++; return x; }
                if (ch == '-') { i++; return -Prim(); }
                if (ch == '+') { i++; return Prim(); }
                if (char.IsDigit(ch)) { int j = i; while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '.')) i++; if (!double.TryParse(s.Substring(j, i - j), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var n)) Fail(); return n; }
                string w = Id(); Ws();
                if ((w == "a" || w == "b") && C == '.') { i++; string k = Id(); var o = w == "a" ? a : b; double val = 0; if (o == null || !o.TryGetValue(k, out val)) Fail(); return val; }
                if (w == "v" && C == '[') { i++; double n = Add(); Ws(); if (C != ']') Fail(); i++; return v == null ? 0 : v[((int)Math.Floor(n)).ToString()].D; }
                if (C == '(')
                {
                    i++; var L = new List<double>(); Ws(); if (C != ')') for (;;) { L.Add(Add()); Ws(); if (C == ',') { i++; continue; } break; }
                    if (C != ')') Fail(); i++; if (L.Count == 0) Fail();
                    switch (w)
                    {
                        case "min": return L.Min(); case "max": return L.Max(); case "abs": return Math.Abs(L[0]); case "floor": return Math.Floor(L[0]); case "round": return Math.Floor(L[0] + 0.5); case "ceil": return Math.Ceiling(L[0]);
                        case "rand": { double x = L[0], y = L.Count > 1 ? L[1] : L[0]; return Math.Floor(x + UnityEngine.Random.value * (y - x + 1)); }
                    }
                }
                Fail(); return 0;
            }
            double Mul() { double x = Prim(); for (;;) { Ws(); char o = C; if (o != '*' && o != '/' && o != '%') return x; i++; double y = Prim(); x = o == '*' ? x * y : o == '/' ? (y != 0 ? x / y : 0) : (y != 0 ? x % y : 0); } }
            public double Add() { double x = Mul(); for (;;) { Ws(); char o = C; if (o != '+' && o != '-') return x; i++; double y = Mul(); x = o == '+' ? x + y : x - y; } }
        }

        // スイッチ・変数の 数 (30〜500。Web 版 SWN / VARN)
        public static int SwN(JV P) { int n = Math.Max(30, Math.Min(500, P["swN"].I)); foreach (var kv in P["swNames"].Pairs) if (int.TryParse(kv.Key, out var k) && k <= 500) n = Math.Max(n, k); return n; }
        public static int VarN(JV P) { int n = Math.Max(30, Math.Min(500, P["varN"].I)); foreach (var kv in P["varNames"].Pairs) if (int.TryParse(kv.Key, out var k) && k <= 500) n = Math.Max(n, k); return n; }

        public static JV EnemyAt(JV e, int lv, string diff)
        {
            double r = e["gr"].S == "low" ? 0.05 : e["gr"].S == "high" ? 0.18 : 0.1;
            int bas = Math.Max(1, (int)e["lv"].Or(1));
            int L = Math.Max(1, Math.Min(99, lv > 0 ? lv : bas));
            double k = (1 + r * (L - 1)) / (1 + r * (bas - 1)), ks = (1 + r * 0.5 * (L - 1)) / (1 + r * 0.5 * (bas - 1));
            double dhp = 1, datk = 1, dexp = 1, dgold = 1;
            if (diff == "easy") { dhp = 0.75; datk = 0.8; dexp = 1.25; dgold = 1.25; }
            if (diff == "hard") { dhp = 1.4; datk = 1.25; }
            var o = e.Clone();
            o["lv"] = L;
            o["hp"] = Math.Max(1, Rnd(e["hp"].Or(1) * k * dhp));
            o["mp"] = Rnd(e["mp"].D * k);
            o["atk"] = Rnd(e["atk"].D * k * datk);
            o["def"] = Rnd(e["def"].D * k);
            o["mat"] = Rnd(EMat(e) * k * datk);
            o["mdf"] = Rnd(EMdf(e) * k);
            o["spd"] = Rnd(e["spd"].D * ks);
            o["exp"] = Rnd(e["exp"].D * k * dexp);
            o["gold"] = Rnd(e["gold"].D * k * dgold);
            return o;
        }
    }
}
