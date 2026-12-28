// RPGスタジオ for Unity — 2/4: 画面のまど・メニュー・お店・宿屋
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace RPGAtelier
{
    public class CI { public string t = "", r, h, id, ic; public bool dis; }
    public class CO { public bool compact; public int cols = 1, rows = 7, sel; public float? x, y, w; public bool alignR, up, cancel = true, help, still; public string title; public Action<int, float> panel; public Action<int, float, float> panel2; public Action<int, float> panelB; public float resv; public Func<float, float, bool> panelHit; public Action<int, int> onLR; }

    public partial class RpgEngine
    {
        static readonly Color WHITE = Color.white;
        void RmUI(UIEl u) => UI.Remove(u);
        // アイコン入りの 文字 (Web 版 tx と おなじ: アイコンは 文字の 高さ +1、うしろに 2 あける)
        static GameData icG;
        static bool HasIc(string s) { if (s == null) return false; foreach (var ch in s) if (GameData.IconOf(ch) != null) return true; return false; }
        static float Mw(string s, float size = 10)
        {
            if (!HasIc(s)) return Gfx.Measure(s ?? "", size);
            float w = 0; var buf = new System.Text.StringBuilder();
            foreach (var ch in s) { if (GameData.IconOf(ch) != null) { w += Gfx.Measure(buf.ToString(), size) + size + 2; buf.Clear(); } else buf.Append(ch); }
            return w + Gfx.Measure(buf.ToString(), size);
        }
        static void Tx(string s, float x, float y, string col = "#ffffff", float size = 10, int al = 0)
        {
            if (!HasIc(s)) { Gfx.Text(s, x, y, col, size, al); return; }
            float xx = al == 2 ? x - Mw(s, size) : al == 1 ? x - Mw(s, size) / 2 : x; var buf = new System.Text.StringBuilder();
            void Flush() { if (buf.Length == 0) return; var b = buf.ToString(); Gfx.Text(b, xx, y, col, size, 0); xx += Gfx.Measure(b, size); buf.Clear(); }
            foreach (var ch in s)
            {
                var k = GameData.IconOf(ch); if (k == null) { buf.Append(ch); continue; }
                Flush(); var t = icG != null ? icG.Icon(k) : null; if (t != null) Gfx.Img(t, xx + 0.5f, y - 1, size + 1, size + 1, 1, false); xx += size + 2;
            }
            Flush();
        }

        const string NOBREAK = "、。，．！？!?」』）)ー…っゃゅょぁぃぅぇぉ";
        static List<string> Wrap(string s, float maxW, float size = 10)
        {
            var output = new List<string>();
            foreach (var par in (s ?? "").Replace("\r", "").Split('\n'))
            {
                string line = "";
                foreach (var ch in par)
                {
                    if (Mw(line + ch, size) > maxW && line != "" && NOBREAK.IndexOf(ch) < 0) { output.Add(line); line = ch.ToString(); }
                    else line += ch;
                }
                output.Add(line);
            }
            return output;
        }

        class MsgWin : UIEl { public string name, emote; public Texture2D fi; public List<List<string>> pages; public int pg; public double t0, fullT, skT; public bool full, waitless, read; public Task done; }
        // 表情の マーク (表情の 絵が ない 顔や、顔なしの とき)
        static readonly string[] EXM = { "", "♪", "anger", "tear", "！", "sweat", "blush", "…", "♪", "…", "…", "…", "sweat", "anger", "！", "♪", "♪", "…", "anger", "♪", "sweat", "…", "blush", "♪" };
        void DrawEmote(string k, float x, float y)
        {
            if (string.IsNullOrEmpty(k)) return; y += Mathf.Round(Mathf.Sin(t * 6) * 1.2f);
            void R2(float xx, float yy, float w, float h, string col) => Gfx.Rect(x + xx * 2, y + yy * 2, w * 2, h * 2, col);
            if (k == "anger") { foreach (var (ax, ay) in new[] { (0, 0), (7, 0), (0, 7), (7, 7) }) { R2(ax + (ax > 0 ? 0 : 2), ay + 2, 3, 1, "#ff3a3a"); R2(ax + (ax > 0 ? 0 : 2), ay + (ay > 0 ? 0 : 2), 1, 3, "#ff3a3a"); } return; }
            if (k == "tear" || k == "sweat") { string col = k == "tear" ? "#4aa8ff" : "#9ad8ff"; R2(2, 0, 1, 1, col); R2(1, 1, 3, 2, col); R2(0, 3, 5, 3, col); R2(1, 6, 3, 1, col); R2(1, 3, 1, 2, "#ffffff"); if (k == "sweat") { R2(7, 4, 1, 1, col); R2(6, 5, 3, 2, col); } return; }
            if (k == "blush") { foreach (var ox in new[] { 0, 8 }) { R2(ox, 2, 5, 2, "#ff8ab0"); R2(ox + 1, 1, 3, 4, "#ff8ab0"); } return; }
            Tx(k, x + 8, y - 2, k == "！" ? "#ffe680" : "#ffffff", 15, 1);
        }
        MsgWin ShowMsg(string text, string name, bool waitless, Texture2D face, string emote = null)
        {
            var lines = Wrap(text, face != null ? W - 74 : W - 28); var pages = new List<List<string>>();
            for (int i = 0; i < lines.Count; i += 3) pages.Add(lines.Skip(i).Take(3).ToList());
            var u = new MsgWin { name = name, fi = face, pages = pages, t0 = Now, full = waitless, waitless = waitless, emote = emote };
            u.read = !P["noSkip"].B && !string.IsNullOrEmpty(text) && readSet.Contains(HashT(text));
            if (!P["noLog"].B && !string.IsNullOrEmpty(text)) { var last = msgLog.Count > 0 ? msgLog[msgLog.Count - 1] : default; if (msgLog.Count == 0 || last.t != text || last.n != (name ?? "")) { msgLog.Add((name ?? "", text)); if (msgLog.Count > 100) msgLog.RemoveAt(0); } }
            u.draw = () =>
            {
                float y = H - 54; Gfx.Box(4, y, W - 8, 50);
                if (!string.IsNullOrEmpty(u.name)) { float w = Gfx.Measure(u.name, 9) + 12; Gfx.Box(8, y - 15, w, 16); Tx(u.name, 14, y - 12, "#ffe680", 9); }
                var p = u.pg < u.pages.Count ? u.pages[u.pg] : new List<string>(); int all = p.Sum(l => l.Length);
                int n = u.full || GO["msg"].I == 3 ? 1000000000 : (int)Math.Floor((Now - u.t0) / (fast ? 7 : GO["msg"].I == 0 ? 48 : GO["msg"].I == 2 ? 12 : 28));
                if (n >= all) u.full = true;
                if (!string.IsNullOrEmpty(u.emote)) { if (u.fi != null) DrawEmote(u.emote, 36, y - 6); else DrawEmote(u.emote, W - 34, y - 20); }
                float ox = u.fi != null ? 58 : 12;
                if (u.fi != null) { Gfx.Img(u.fi, 9, y + 4, 42, 42, 1, false); Gfx.Frame(9, y + 4, 42, 42, new Color(1, 1, 1, 0.7f), 1); }
                for (int i = 0; i < p.Count; i++) { var l = p[i]; Tx(l.Substring(0, Math.Max(0, Math.Min(l.Length, n))), ox, y + 7 + i * 13); n -= l.Length; }
                if (u.full && !u.waitless && Mathf.FloorToInt(t * 3) % 2 == 1) Tx("▼", W - 18, y + 38, "#ffffff", 8);
                // 会話の オート送り: 文字が でおわって すこし まったら つぎへ
                if (SkipOn && u.read && !u.waitless && logU == null && UI.Count > 0 && UI[UI.Count - 1] == u && waiters.Count > 0) { u.full = true; if (Now - u.skT > 70) { u.skT = Now; FeedKey("a"); } }
                else if (AmsgOn && u.full && !u.waitless && logU == null && UI.Count > 0 && UI[UI.Count - 1] == u && waiters.Count > 0) { if (u.fullT <= 0) u.fullT = Now; else if (Now - u.fullT > SpdMs(900 + all * 45)) { u.fullT = 0; FeedKey("a"); } } else if (!u.full) u.fullT = 0;
            };
            UI.Add(u);
            u.done = waitless ? Task.CompletedTask : MsgLoop(u);
            return u;
        }
        async Task MsgLoop(MsgWin u)
        {
            for (;;)
            {
                var k = await Key(); if (k != "a" && k != "b") continue;
                if (!u.full) { u.full = true; continue; }
                if (u.pg < u.pages.Count - 1) { u.pg++; u.full = false; u.t0 = Now; AU.SE("cursor"); continue; }
                return;
            }
        }
        async Task Message(string text, string name = "", Texture2D face = null, string emote = null) { var u = ShowMsg(text, name, false, face, emote); await u.done; RmUI(u); ReadAdd(text); }

        // 選ぶまど
        async Task<int> Choose(List<CI> its, CO o)
        {
            int cols = o.cols, nrow = (int)Math.Ceiling(its.Count / (double)cols), mr = o.rows;
            // たて長の 画面では、上から ひらく リストの 行を ふやす
            // たて長の 画面では 行を 高く・文字を 大きく (指で さわりやすく)
            float RH = o.compact ? (H > H0 ? 15 : 12) : H > H0 ? 18 : 13, PADY = (RH - 13) / 2; int FS = o.compact ? 10 : H > H0 ? 11 : 10;
            if (H > H0 && !o.up && nrow > o.rows) { float yy0 = o.y ?? 4; mr = Math.Max(o.rows, Math.Min(24, (int)Math.Floor((H - yy0 - (o.help ? 32 : 8) - o.resv - 10) / RH))); }
            int rows = Math.Min(nrow, mr);
            var u = new UIEl(); int sel = Math.Min(o.sel, its.Count - 1), off = 0;
            float io = its.Any(x => !string.IsNullOrEmpty(x.ic)) ? 13 : 0;
            float w = Math.Min(W - 8, o.w ?? (its.Count == 0 ? 0 : its.Max(x => Mw(x.t, FS) + (x.r != null ? Mw(x.r, FS) + 16 : 0))) + 26 + io), h = rows * RH + 10;
            float x0 = o.alignR ? (o.x ?? W - 4) - w : (o.x ?? 4), y0 = o.up ? (o.y ?? H - 4) - h : (o.y ?? 4);
            u.draw = () =>
            {
                if (o.title != null) { Gfx.Box(x0, y0 - 17, w, 17); Tx(o.title, x0 + 8, y0 - 13, "#ffe680", 9); }
                Gfx.Box(x0, y0, w, h);
                int sr = sel / cols; if (sr < off) off = sr; if (sr >= off + rows) off = sr - rows + 1;
                float cw = (w - 4) / cols;
                for (int r = 0; r < rows; r++) for (int q = 0; q < cols; q++)
                    {
                        int idx = (off + r) * cols + q; if (idx >= its.Count) break; var it = its[idx];
                        float yy = y0 + 5 + r * RH + PADY, xx = x0 + q * cw; string col = it.dis ? "#7a7f99" : "#ffffff";
                        if (idx == sel && u.fl > 0 && Time.unscaledTime - u.fl < 0.26f) Gfx.Rect(xx + 3, y0 + 4 + r * RH, cw - 2, RH, new Color(1f, 0.9f, 0.47f, 0.35f));
                        if (io > 0) { var ict = G.Icon(it.ic); if (ict != null) Gfx.Img(ict, xx + 15, yy - 1, 11, 11, it.dis ? 0.5f : 1, false); }
                        Tx(it.t, xx + 16 + io, yy, col, FS); if (it.r != null) Tx(it.r, xx + cw - 6, yy, col, FS, 2);
                        if (idx == sel && (Mathf.FloorToInt(t * 3) % 3 != 0 || o.still)) Tx("▶", xx + 5, yy, "#ffffff", 9);
                    }
                int nr = (int)Math.Ceiling(its.Count / (double)cols);
                if (off > 0) Tx("▲", x0 + w / 2, y0 - 2, "#ffffff", 7, 1);
                if (off + rows < nr) Tx("▼", x0 + w / 2, y0 + h - 7, "#ffffff", 7, 1);
                if (o.help && sel >= 0 && sel < its.Count && !string.IsNullOrEmpty(its[sel].h)) { Gfx.Box(4, H - 26, W - 8, 22); Tx(its[sel].h, 12, H - 20, "#ffffff", 9); }
                if (o.panel != null) o.panel(sel, x0 + w + 4);
                if (o.panel2 != null) o.panel2(sel, x0 + w + 4, y0);
                if (o.panelB != null) o.panelB(sel, y0 + h);   // リストの 下に 出す 情報   // リストの 上に 出す 情報 (y0 = リストの 上)   // えらんで いる ものの くわしい 情報 (リストの 右に)
            };
            // タッチ: どの 行を さわったか (-2 = まどの そと)
            u.hit = (px, py) => { if (o.panelHit != null && o.panelHit(px, py)) return -3; if (px < x0 || px > x0 + w || py < y0 || py > y0 + h) return -2; int r = Mathf.FloorToInt((py - y0 - 4) / RH), q = Mathf.Clamp(Mathf.FloorToInt((px - x0 - 2) / ((w - 4) / cols)), 0, cols - 1); if (r < 0 || r >= rows) return -1; int idx = (off + r) * cols + q; return idx < its.Count ? idx : -1; };
            u.pick = r => sel = r;
            UI.Add(u);
            try
            {
                for (;;)
                {
                    var k = await Key(); int n = its.Count, rowsAll = (int)Math.Ceiling(n / (double)cols);
                    if (k == "up") { sel = cols > 1 ? (sel - cols + n * cols) % (rowsAll * cols) : (sel + n - 1) % n; if (sel >= n) sel = n - 1; AU.SE("cursor"); }
                    else if (k == "down") { sel = cols > 1 ? (sel + cols) % (rowsAll * cols) : (sel + 1) % n; if (sel >= n) sel = cols > 1 ? sel % cols : 0; AU.SE("cursor"); }
                    else if (o.onLR != null && (k == "left" || k == "right")) { o.onLR(k == "left" ? -1 : 1, sel); AU.SE("cursor"); }
                    else if (cols > 1 && (k == "left" || k == "right")) { sel = k == "left" ? (sel + n - 1) % n : (sel + 1) % n; AU.SE("cursor"); }
                    else if (k == "a") { if (its[sel].dis) { AU.SE("buzz"); continue; } AU.SE("ok"); return sel; }
                    else if (k == "b" && o.cancel) { AU.SE("cancel"); return -1; }
                }
            }
            finally { RmUI(u); }
        }
        static List<CI> Items(params string[] xs) => xs.Select(x => new CI { t = x }).ToList();
        // 数を 入れる まど: 上下で 数字・左右で けた・決定で おわり
        async Task<int> NumInput(int d)
        {
            var digs = new int[d]; int sel = d - 1; float w = d * 14 + 20, x = (W - w) / 2, y = H - 92;
            var u = new UIEl();
            u.draw = () =>
            {
                Gfx.Box(x, y, w, 30);
                for (int i = 0; i < d; i++)
                {
                    float xx = x + 10 + i * 14; Tx(digs[i].ToString(), xx + 7, y + 10, "#ffffff", 12, 1);
                    if (i == sel) { Tx("▲", xx + 7, y + 1, "#ffe680", 7, 1); Tx("▼", xx + 7, y + 23, "#ffe680", 7, 1); }
                }
            };
            UI.Add(u);
            try
            {
                for (;;)
                {
                    var k = await Key();
                    if (k == "up") digs[sel] = (digs[sel] + 1) % 10;
                    else if (k == "down") digs[sel] = (digs[sel] + 9) % 10;
                    else if (k == "left") sel = Math.Max(0, sel - 1);
                    else if (k == "right") sel = Math.Min(d - 1, sel + 1);
                    else if (k == "a") { AU.SE("ok"); break; }
                    else continue;
                    AU.SE("cursor");
                }
            }
            finally { RmUI(u); }
            int v = 0; foreach (var n in digs) v = v * 10 + n; return v;
        }
        async Task<bool> AskYN(string q)
        {
            var w = ShowMsg(q, "", true, null);
            int i = await Choose(Items("はい", "いいえ"), new CO { alignR = true, x = W - 8, up = true, y = H - 58 });
            RmUI(w); return i == 0;
        }
        // ステータスの 名前 (「設定」で かえた 名前)
        static readonly Dictionary<string, string> TDEF = new Dictionary<string, string> { ["hp"] = "HP", ["mp"] = "MP", ["atk"] = "こうげき", ["def"] = "ぼうぎょ", ["spd"] = "すばやさ", ["mat"] = "魔力", ["mdf"] = "魔力防御", ["lv"] = "レベル", ["exp"] = "けいけんち", ["gold"] = "G" };
        string TM(string k) { var c = P["terms"][k].S.Trim(); return c != "" ? c : TDEF[k]; }
        string TS1(string k) { var c = P["terms"][k].S.Trim(); return c != "" ? c.Substring(0, 1) : k == "atk" ? "攻" : k == "def" ? "守" : k == "spd" ? "速" : k == "mat" ? "魔" : k == "mdf" ? "魔守" : "L"; }
        static readonly Dictionary<string, string> CDEF = new Dictionary<string, string> { ["b_fight"] = "たたかう", ["b_skill"] = "わざ", ["b_item"] = "どうぐ", ["b_guard"] = "ぼうぎょ", ["b_run"] = "にげる", ["m_item"] = "どうぐ", ["m_skill"] = "わざ", ["m_equip"] = "そうび", ["m_status"] = "つよさ", ["m_order"] = "ならびかえ", ["m_tac"] = "さくせん", ["m_quest"] = "クエスト", ["m_rec"] = "きろく", ["m_opt"] = "オプション", ["m_heal"] = "まとめて回復", ["m_map"] = "ちず", ["m_play"] = "プレイデータ", ["m_save"] = "セーブ", ["m_title"] = "タイトルへ", ["b_stance"] = "かまえ", ["t_new"] = "はじめから", ["t_cont"] = "つづきから" };
        string CN(string k) { var c = P["cmdN"][k].S.Trim(); return c != "" ? c : CDEF[k]; }
        float CW(IEnumerable<string> L, float pad) => L.Max(s => Gfx.Measure(s, 10)) + pad;
        string GN() { var c = P["terms"]["gold"].S.Trim(); return c != "" ? c : "ゴールド"; }
        float goldY = 4;   // お金の まどの 高さ (2れつの メニューの ときは メニューの 下に ずらす)
        UIEl GoldWin() => new UIEl { draw = () => { Gfx.Box(W - 84, goldY, 80, 20); Tx($"{st["gold"].I} {TM("gold")}", W - 12, goldY + 5, "#ffe680", 10, 2); } };
        // 戦闘の 仲間の まど: 1人の ときは せまくして まんなかに おく。ひろい ときは 顔も のせる
        (float w, float x0) PwLay(int n, bool top) { if (top && n == 1) { float w1 = Math.Min(W - 8f, 150); return (w1, (W - w1) / 2); } return ((W - 8f) / Math.Max(1, n), 4); }
        UIEl PartyWin(bool top)
        {
            var o = new UIEl { pw = true };
            o.draw = () =>
            {
                if (top && B != null && SIDE) { DrawSideStat(o.hi); return; }
                int n = Party.Count; var (w, x0) = PwLay(n, top); float y0 = top ? 4 : H - 46, hh = top ? 38 : 42, lh = top ? 11 : 12;
                for (int i = 0; i < n; i++)
                {
                    var m = Party[i]; var s = StatOf(m); float xb = x0 + i * w;
                    var fi = top ? (s.mon != null ? G.Enemy(s.mon) : G.Face(s.face != "" ? s.face : (s.spr != null && s.spr.StartsWith("pc:") ? s.spr : ""), 0)) : null; bool fbg = fi != null && w < 50; float fw = fi == null ? 0 : fbg || w >= 96 ? hh - 8 : w >= 70 ? 24 : 18, sh = fi != null && !fbg ? fw + 3 : 0, x = xb + sh, wf = w - sh;
                    Gfx.Box(xb, y0, w - 2, hh);
                    if (i == o.hi) Gfx.Frame(xb + 1, y0 + 1, w - 4, hh - 2, Gfx.Hex("#ffe680"), 1.5f);
                    if (fi != null && fbg) Gfx.Img(fi, xb + w - 5 - fw, y0 + 4, fw, fw, m["hp"].I <= 0 ? 0.15f : 0.35f, false); else if (fi != null) { Gfx.Img(fi, xb + 4, y0 + 4, fw, fw, m["hp"].I <= 0 ? 0.4f : 1, false); Gfx.Frame(xb + 4, y0 + 4, fw, fw, Gfx.Hex("#ffffff", 0.5f), 1); }
                    bool dead = m["hp"].I <= 0;
                    bool nar = n > 4; string nm = s.name; int mc = Math.Max(1, (int)((wf - 8) / 8)); if (nar && nm.Length > mc) nm = nm.Substring(0, mc);
                    Tx(nm, x + 5, y0 + 4, dead ? "#ff7a7a" : "#ffffff", nar ? 8 : 9);
                    Tx($"{TM("hp")}{m["hp"].I}", x + 5, y0 + 4 + lh, dead ? "#ff7a7a" : m["hp"].I < s.hp / 4.0 ? "#ffd23a" : "#ffffff", 9);
                    Tx($"{TM("mp")}{m["mp"].I}", x + 5, y0 + 4 + lh * 2, "#ffffff", 9);
                    if (!nar && wf >= 48) Tx($"{TS1("lv")}{m["lv"].I}", x + wf - 7, y0 + 4, "#a8b0d8", 8, 2);
                    if (B != null && !dead) { var IL = StIcons(m); if (IL.Count > 0) DrawIcons(IL, x + wf - 6, y0 + 3 + lh * 2, 2); }
                    if (B != null && !dead && bfs.TryGetValue(m, out var bo)) { float bx2 = x + wf - 7; foreach (var bk in new[] { "spd", "mdf", "mat", "def", "atk" }) if (bo.TryGetValue(bk, out var bv)) { bool up = bv.n > 0; Tx(TS1(bk) + (up ? "↑" : "↓"), bx2, y0 + 4 + lh, up ? "#ff9a7a" : "#7ab0ff", 8, 2); bx2 -= 17; } }
                }
            };
            return o;
        }
        // さくせん: 仲間ごとに 戦闘での うごき方を きめる
        async Task TacMenu()
        {
            for (; ; )
            {
                string TN(JV m) { var t = TACS.FirstOrDefault(x => x[0] == (m["tac"].S != "" ? m["tac"].S : "manual")) ?? TACS[0]; return t[1]; }
                int i = await Choose(Party.Select(m => new CI { t = StatOf(m).name, r = TN(m) }).ToList(), new CO { title = "だれの さくせん？", x = 12, y = 30, w = 216 }); if (i < 0) return;
                var mm = Party[i]; int cur = Math.Max(0, Array.FindIndex(TACS, x => x[0] == (mm["tac"].S != "" ? mm["tac"].S : "manual")));
                int j = await Choose(TACS.Select(x => new CI { t = x[1], h = x[2] }).ToList(), new CO { title = $"{StatOf(mm).name}の さくせん", x = 12, y = 30, w = 130, sel = cur, help = true }); if (j < 0) continue;
                mm["tac"] = TACS[j][0]; AU.SE("ok");
            }
        }
        async Task<int> PickMember(string title, bool aliveOnly = false, int sel = 0, Func<JV, string> rf = null)
        {
            var L = Party.Select(m => { var s = StatOf(m); return new CI { t = s.name, r = rf != null ? rf(m) : $"{TM("hp")}{m["hp"].I}/{s.hp}", dis = aliveOnly && m["hp"].I <= 0 }; }).ToList();
            return await Choose(L, new CO { title = title, x = 4, y = 24, sel = sel, w = rf != null ? 196 : (float?)null });
        }

        /* ---------- メニュー ---------- */
        async Task<bool> UseItem(string id)
        {
            var it = IT(id); if (it == null) return false; string kind = it["kind"].S;
            if (GameData.IsEquip(P, IT(id))) { await Message("「そうび」から そうびしてね。"); return false; }
            if (kind == "key") { await Message(it["desc"].Or("だいじなものだ。")); return false; }
            bool use = kind == "heal" || kind == "mp" || kind == "revive" || kind == "cure";
            if (use && !ItWhereOk(it)) { AU.SE("buzz"); await Message("戦闘の ときに つかってね。"); return false; }
            if (kind == "cure") { AU.SE("buzz"); await Message("なにも おこらなかった。"); return false; }
            if (use && it["iscope"].S == "all")
            {
                bool ok = false;
                foreach (var pm in Party.ToList())
                {
                    var ps = StatOf(pm);
                    if (kind == "revive") { if (pm["hp"].I <= 0) { pm["hp"] = Math.Max(1, (int)Round(ps.hp * it["val"].Or(50) / 100)); ok = true; } }
                    else if (pm["hp"].I > 0) { if (kind == "mp") { if (pm["mp"].I < ps.mp) ok = true; pm["mp"] = Math.Min(ps.mp, pm["mp"].I + it["val"].I); } else { if (pm["hp"].I < ps.hp) ok = true; pm["hp"] = Math.Min(ps.hp, pm["hp"].I + it["val"].I); } }
                }
                if (!ok) { AU.SE("buzz"); await Message("なにも おこらなかった。"); return false; }
                if (!it["keep"].B) st["items"][id] = st["items"][id].I - 1; AU.SE("heal"); await Message($"みんなに {it["name"].S}を つかった！"); return true;
            }
            if (kind == "warp") { if (!await WarpMenu()) return false; if (!it["keep"].B) st["items"][id] = st["items"][id].I - 1; return true; }
            bool BookOk(JV bm) => (it["lskA"].Count == 0 || it["lskA"].Items.Any(x => x.S == bm["a"].S)) && (it["lskC"].Count == 0 || it["lskC"].Items.Any(x => x.S == ClsId(bm)));
            var bsk = kind == "learn" ? SK(it["lsk"].S) : null;
            int i = await PickMember($"{it["name"].S}を だれに？", false, 0, bsk != null ? (Func<JV, string>)(bm => !BookOk(bm) ? "つかえない" : SkillsAll(bm).Contains(bsk) ? "おぼえている" : "✨ おぼえられる") : null); if (i < 0) return false;
            var m = Party[i]; var s = StatOf(m);
            if (kind == "learn")
            {
                var sk = SK(it["lsk"].S); if (sk == null) { AU.SE("buzz"); await Message("なにも おこらなかった。"); return false; }
                if (!BookOk(m)) { AU.SE("buzz"); await Message($"{s.name}には つかえない。"); return false; }
                if (SkillsAll(m).Contains(sk)) { AU.SE("buzz"); await Message($"{s.name}は もう {sk["name"].S}を おぼえている。"); return false; }
                if (!m["xsk"].IsArr) m["xsk"] = JV.Arr(); m["xsk"].Add(sk["id"].S); if (!it["keep"].B) st["items"][id] = st["items"][id].I - 1; AU.SE("lvup"); await Message($"{s.name}は {sk["name"].S}を おぼえた！"); return true;
            }
            if (kind == "revive")
            {
                if (m["hp"].I > 0) { AU.SE("buzz"); await Message("なにも おこらなかった。"); return false; }
                m["hp"] = Math.Max(1, (int)Round(s.hp * it["val"].Or(50) / 100));
            }
            else
            {
                if (m["hp"].I <= 0) { AU.SE("buzz"); await Message($"{s.name}は たおれている。"); return false; }
                if (kind == "mp") m["mp"] = Math.Min(s.mp, m["mp"].I + it["val"].I); else m["hp"] = Math.Min(s.hp, m["hp"].I + it["val"].I);
            }
            if (!it["keep"].B) st["items"][id] = st["items"][id].I - 1; AU.SE("heal"); await Message($"{s.name}は {it["name"].S}を つかった！"); return true;
        }
        List<CI> ItemList(Func<JV, bool> filt = null)
        {
            var r = new List<CI>();
            var KV = st["items"].Pairs.ToList(); string so = st["isort"].S;
            // どうぐの ならび: get = 手に入れた じゅん / kind = 種類じゅん / name = 名前じゅん
            if (so == "kind") { var pi = P["items"].Items.Select((x, i) => (x["id"].S, i)).GroupBy(q => q.Item1).ToDictionary(g => g.Key, g => g.First().i); int Ko(string id) { var it0 = IT(id); int k = it0 == null ? -1 : Array.IndexOf(IK_ORD, it0["kind"].S); return k < 0 ? 99 : k; } KV = KV.OrderBy(q => Ko(q.Key)).ThenBy(q => pi.TryGetValue(q.Key, out var ix) ? ix : 9999).ToList(); }
            else if (so == "name") KV = KV.OrderBy(q => IT(q.Key)?["name"].S ?? "", StringComparer.Ordinal).ToList();
            foreach (var kv in KV)
            {
                var it = IT(kv.Key); if (kv.Value.I <= 0 || it == null || (filt != null && !filt(it))) continue;
                r.Add(new CI { id = kv.Key, ic = it["icon"].S, t = it["name"].S, r = (!P["noNew"].B && st["seenI"].IsObj && !st["seenI"][kv.Key].B ? "NEW " : "") + "×" + kv.Value.I, h = it["desc"].S });
            }
            return r;
        }
        // NEW の しるし: 見た どうぐを おぼえる
        void SeeAll() { if (!st["seenI"].IsObj) st["seenI"] = JV.Obj(); foreach (var kv in st["items"].Pairs.ToList()) if (kv.Value.I > 0) st["seenI"][kv.Key] = true; }
        // むかしの セーブで 敵ずかん (seen) に まざった どうぐの id を とりのぞく
        void FixSeen() { if (!st["seen"].IsObj) return; var en = new HashSet<string>(P["enemies"].Items.Select(e => e["id"].S)); var bad = P["items"].Items.Select(it => it["id"].S).Where(id => !en.Contains(id) && st["seen"].Has(id)).ToList(); if (bad.Count == 0) return; var nw = JV.Obj(); foreach (var kv in st["seen"].Pairs.ToList()) if (!bad.Contains(kv.Key)) nw[kv.Key] = kv.Value; st["seen"] = nw; }
        // ならびかえ (engine.js の orderMenu と おなじ): パーティの じゅんばんを かえる。あずけている なかまとも いれかえ・くわえる・あずける
        async Task OrderMenu()
        {
            for (;;)
            {
                var R = Res; int np = Party.Count; var all = Party.Concat(R).ToList();
                if (all.Count < 2) { await Message("ならびかえる なかまが いない。"); return; }
                // 右に 能力・装備・技 (左右 / タップで きりかえ)。「控」は あずけている なかま
                string Lab(int i, bool star) { var m = all[i]; return (star ? "★" : "") + (i < np ? $"{i + 1}. {StatOf(m).name}" : $"控 {StatOf(m).name}"); }
                int a = await PickWithStat(all, R.Count > 0 ? "ならびかえ: 1人め (控 = ひかえ)" : "ならびかえ: 1人めを えらぶ", Enumerable.Range(0, all.Count).Select(i => Lab(i, false)).ToList()); if (a < 0) return;
                string ex = a >= np ? (np < PMax ? "パーティに くわえる" : "") : (np > 1 && R.Count < RMax ? "ひかえに まわす" : "");
                var L2 = Enumerable.Range(0, all.Count).Select(i => Lab(i, i == a)).ToList();
                int b = await PickWithStat(all, "だれと いれかえる？", L2, ex != "" ? new List<string> { "➜ " + ex } : null, a); if (b < 0 || b == a) continue;
                if (b == all.Count) { if (a >= np) { var m0 = R[a - np]; st["reserve"].RemoveAt(a - np); st["party"].Add(m0); } else { var m0 = Party[a]; st["party"].RemoveAt(a); st["reserve"].Add(m0); } AU.SE("ok"); continue; }
                var ma = all[a]; var mb = all[b];
                if (a < np) Party[a] = mb; else R[a - np] = mb;
                if (b < np) Party[b] = ma; else R[b - np] = ma;
                AU.SE("ok");
            }
        }
        // なかまの 能力・装備・おぼえた 技を 小さな まどに 出す (酒場で えらぶ とき。左右 / タップで ページを かえる。engine.js の memPanel と 同じ)
        static readonly string[] PANEL_PG = { "能力", "装備", "技" };
        float MemPanel(JV m, float x, float y, float w, int pg)
        {
            if (m == null) return 0; var s = StatOf(m); var cl = ClsOf(m); float lh = 10; int ROWS = Math.Max(8, Math.Min(11, (int)Math.Floor((H - y - 6 - 42) / lh))), cols = 1;
            var R = new List<(string a, string b)>();
            if (pg == 1) { var S = SlotsM(m); var E = EqOf(m); for (int q = 0; q < S.Count; q++) { var gi = q < E.Count ? IT(E[q].S) : null; R.Add((S[q].n != "" ? S[q].n : "?", gi != null ? gi["name"].S : "なし")); } }
            else if (pg == 2) { var K = SkillsOf(m); foreach (var k in K) R.Add((k["name"].S, k["mp"].I > 0 ? $"{k["mp"].I}{TM("mp")}" : "")); if (R.Count == 0) R.Add(("おぼえた 技は ない", "")); if (R.Count > ROWS) { cols = 2; R = R.Select(r => (r.a, "")).ToList(); } }
            else { R.Add((TM("lv"), m["lv"].I.ToString())); if (cl != null) R.Add(("職業", cl["name"].S)); R.AddRange(new[] { (TM("hp"), $"{m["hp"].I} / {s.hp}"), (TM("mp"), $"{m["mp"].I} / {s.mp}"), (TM("atk"), s.atk.ToString()), (TM("def"), s.def.ToString()), (TM("mat"), s.mat.ToString()), (TM("mdf"), s.mdf.ToString()), (TM("spd"), s.spd.ToString()) }); }
            int per = ROWS * cols, more = R.Count - per; if (more > 0) { R = R.Take(per - 1).ToList(); R.Add(($"ほか {more + 1}個", "")); }
            float h = 30 + ROWS * lh + 12; Gfx.Box(x, y, w, h);
            var fi = s.mon != null ? G.Enemy(s.mon) : G.Face(s.face != "" ? s.face : (s.spr.StartsWith("pc:") ? s.spr : ""), 0);
            if (fi != null) { Gfx.Img(fi, x + 6, y + 4, 20, 20, 1, false); Gfx.Frame(x + 6, y + 4, 20, 20, WHITE, 1); } else G.DrawSprite(s.spr, x + 8, y + 6, 0, 0);
            Tx(s.name, x + 30, y + 10, "#ffe680", 10);
            float cw = (w - 12) / cols;
            for (int i = 0; i < R.Count; i++)
            {
                int col = i / ROWS, row = i % ROWS; float xx = x + 8 + col * cw, yy = y + 30 + row * lh;
                if (pg == 1) { Tx(R[i].a, xx, yy, "#a8b0d8", 8); Tx(R[i].b, x + w - 8, yy, "#ffffff", 8, 2); }
                else { Tx(R[i].a, xx, yy, pg > 0 ? "#ffffff" : "#a8b0d8", 8); if (R[i].b != "") Tx(R[i].b, x + w - 8, yy, pg > 0 ? "#a8b0d8" : "#ffffff", 8, 2); }
            }
            // ページの 見出し: ◀ 能力 ・ 装備 ・ 技 ▶
            float fy = y + h - 11; Tx("◀", x + 6, fy, "#ffe680", 8); Tx("▶", x + w - 6, fy, "#ffe680", 8, 2);
            float seg = (w - 28) / PANEL_PG.Length; for (int i = 0; i < PANEL_PG.Length; i++) Tx(PANEL_PG[i], x + 14 + seg * i + seg / 2, fy, i == pg ? "#ffe680" : "#7a7f99", 8, 1);
            return h;
        }
        // なかまを えらぶ リスト + 右に 能力 (左右で 装備・技に きりかえ)
        // labels: リストの 文字 (なければ 名前) / extra: 下に 足す 項目 / sel0: はじめの カーソル
        int panelPg;
        async Task<int> PickWithStat(List<JV> L, string title, List<string> labels = null, List<string> extra = null, int sel0 = 0)
        {
            var its = (labels ?? L.Select(m => StatOf(m).name).ToList()).Concat(extra ?? new List<string>()).ToList();
            float lw = Math.Max(84, Math.Min(130, (its.Count == 0 ? 0 : its.Max(t0 => Mw(t0, 10))) + 26)); int pg = panelPg; float bx = 0, by = 0, bw = 0, bh = 0;
            // 下の 仲間の まどは 重なるので、えらぶ あいだ かくす
            var hid = UI.Select((u, i) => (u, i)).Where(q => q.u.pw).ToList(); foreach (var q in hid) RmUI(q.u);
            try
            {
            return await Choose(its.Select(t0 => new CI { t = t0 }).ToList(), new CO
            {
                x = 8, y = 30, w = lw, title = title, sel = sel0,
                panel = (i, px) => { if (i < 0 || i >= L.Count) { bh = 0; return; } bw = W - px - 6; bx = px; by = 30; bh = MemPanel(L[i], px, 30, bw, pg); },
                panelHit = (qx, qy) => bh > 0 && qx >= bx && qx <= bx + bw && qy >= by && qy <= by + bh,
                onLR = (d, _) => { pg = panelPg = (pg + d + PANEL_PG.Length) % PANEL_PG.Length; }
            });
            }
            finally { foreach (var q in hid) UI.Insert(Math.Min(q.i, UI.Count), q.u); }
        }
        // そうび画面: えらんで いる 装備に かえたら 能力が どう なるか (いま → あと。engine.js の eqPanel と 同じ)
        void EqPanel(JV m, int sl, string id, float x, float y, float w, bool no)
        {
            var E = EqOf(m); var m2 = m.Clone(); var E2 = EqOf(m2); while (E2.Count <= sl) E2.Add(""); E2[sl] = id ?? "";
            Stat a = StatOf(m), b = StatOf(m2); float lh = 11; string[] ks = { "atk", "def", "mat", "mdf", "spd", "hp", "mp" };
            float h = 8 + 13 + ks.Length * lh; Gfx.Box(x, y, w, h);
            Tx(no ? "× 装備できない" : (sl < E.Count && E[sl].S == (id ?? "")) ? "E 装備中" : "そうびすると", x + 6, y + 5, no ? "#7a7f99" : "#ffe680", 8);
            for (int i = 0; i < ks.Length; i++)
            {
                string k = ks[i]; float yy = y + 18 + i * lh; int va = StV(a, k), vb = StV(b, k), d = vb - va; string col = no || d == 0 ? "#ffffff" : d > 0 ? "#8cff9a" : "#ff8c8c";
                Tx(k == "hp" || k == "mp" ? TM(k) : TS1(k), x + 6, yy, "#a8b0d8", 8); Tx(va.ToString(), x + w - 34, yy, "#ffffff", 8, 2);
                if (!no) { Tx("→", x + w - 30, yy, "#a8b0d8", 8); Tx(vb.ToString(), x + w - 6, yy, col, 8, 2); }
            }
        }
        // ショップ: この 装備を つけたら どう かわるか (仲間ごと。engine.js の eqCmp / shopPanel と 同じ)
        static readonly string[] CMP_ST = { "hp", "mp", "atk", "def", "spd", "mat", "mdf" };
        static int StV(Stat s, string k) => k switch { "hp" => s.hp, "mp" => s.mp, "atk" => s.atk, "def" => s.def, "spd" => s.spd, "mat" => s.mat, _ => s.mdf };
        class Cmp { public bool no, now; public List<(string k, int v)> d = new List<(string, int)>(); }
        Cmp EqCmp(JV m, JV it)
        {
            if (it == null) return null; var S = SlotsM(m); var E = EqOf(m);
            var fit = Enumerable.Range(0, S.Count).Where(i => SlotFits(m, S[i].t, it)).ToList(); if (fit.Count == 0) return null;
            if (!GameData.CanEquip(CatsOf(m), m["a"].S, it)) return new Cmp { no = true };
            if (fit.Any(i => i < E.Count && E[i].S == it["id"].S)) return new Cmp { now = true };
            int slot = fit.FirstOrDefault(q => q >= E.Count || E[q].S == ""); if (!fit.Contains(slot)) slot = fit[0];
            var m2 = m.Clone(); var E2 = EqOf(m2); while (E2.Count <= slot) E2.Add(""); E2[slot] = it["id"].S;
            Stat a = StatOf(m), b = StatOf(m2); var r = new Cmp(); foreach (var k in CMP_ST) { int v = StV(b, k) - StV(a, k); if (v != 0) r.d.Add((k, v)); }
            return r;
        }
        void ShopPanel(JV it, float x, float y, float w)
        {
            if (it == null) return; var R = Party.Select(m => (m, r: EqCmp(m, it))).Where(q => q.r != null).ToList(); if (R.Count == 0) return;
            float lh = Math.Min(20, Math.Max(14, (H - y - 34) / R.Count)), h = R.Count * lh + 8; Gfx.Box(x, y, w, h);
            for (int i = 0; i < R.Count; i++)
            {
                var (m, r) = R[i]; var s = StatOf(m); float yy = y + 5 + i * lh, fs = lh >= 18 ? 12 : 10;
                var fi = s.mon != null ? G.Enemy(s.mon) : G.Face(s.face != "" ? s.face : (s.spr.StartsWith("pc:") ? s.spr : ""), 0);
                if (fi != null) Gfx.Img(fi, x + 4, yy, fs, fs, 1, false); else G.DrawSprite(s.spr, x + 2, yy - 2, 0, 0);
                Tx(s.name, x + 6 + fs, yy + 1, r.no ? "#7a7f99" : "#ffffff", 8);
                bool two = lh >= 18; float y2 = two ? yy + 10 : yy + 1, x2 = two ? x + 6 + fs : x + w - 6; int al = two ? 0 : 2;
                if (r.no) Tx("× 装備できない", x2, y2, "#7a7f99", 8, al);
                else if (r.now) Tx("E 装備中", x2, y2, "#ffe680", 8, al);
                else if (r.d.Count == 0) Tx("= かわらない", x2, y2, "#a8b0d8", 8, al);
                else Tx(string.Join(" ", r.d.Take(3).Select(q => $"{(q.k == "hp" || q.k == "mp" ? TM(q.k) : TS1(q.k))}{(q.v > 0 ? "▲" : "▼")}{Math.Abs(q.v)}")), x2, y2, r.d.Any(q => q.v > 0) ? "#8cff9a" : "#ff8c8c", 8, al);
            }
        }
        // ---- 便利機能 (engine.js と 同じ): オプション・まとめて回復・さいきょう そうび・どうぐの ならび・目的地ナビ ----
        static readonly (string k, string n)[] ISORT = { ("get", "手に入れた順"), ("kind", "種類順"), ("name", "名前順") };
        static readonly string[] IK_ORD = { "heal", "mp", "revive", "cure", "warp", "learn", "weapon", "shield", "armor", "acc", "key" };
        // 会話ログ: よみおわった 会話を あとから 見かえす (H キー・LOG ボタン)
        readonly List<(string n, string t)> msgLog = new List<(string n, string t)>();
        class LogWin : UIEl { public List<(string s, string c)> R; public int rows, off; public bool wasBusy; }
        LogWin logU;
        void FeedKey(string k) { if (waiters.Count > 0) { var w = waiters[0]; waiters.RemoveAt(0); w.tcs.TrySetResult(k); } }
        void OpenLog()
        {
            if (P == null || P["noLog"].B || logU != null || !alive || mode == "title") return; var R0 = new List<(string s, string c)>();
            foreach (var q in msgLog) { if (q.n != "") R0.Add((q.n, "#ffe680")); foreach (var l in Wrap(q.t, W - 30)) R0.Add((l, "#ffffff")); R0.Add(("", "#ffffff")); }
            if (R0.Count == 0) R0.Add(("まだ 会話は ありません。", "#aaaabb"));
            var u = new LogWin { R = R0, rows = Math.Max(3, (int)((H - 34) / 13)), wasBusy = busy };
            u.draw = () =>
            {
                Gfx.Rect(0, 0, W, H, new Color(0, 0, 0, 0.55f)); Gfx.Box(4, 4, W - 8, H - 8); Tx("会話ログ", 12, 9, "#8cd8ff", 9); Tx("↑↓ スクロール  A・B とじる", W - 12, 9, "#aaaabb", 8, 2);
                int end = Math.Max(0, u.R.Count - u.off), beg = Math.Max(0, end - u.rows);
                for (int i = beg; i < end; i++) Tx(u.R[i].s, 14, 24 + (i - beg) * 13, u.R[i].c, 10);
                if (beg > 0) Tx("▲", W / 2, 18, "#ffffff", 8, 1); if (u.off > 0) Tx("▼", W / 2, H - 14, "#ffffff", 8, 1);
            };
            u.hit = (px, py) => -2;   // タップで とじる
            logU = u; busy = true; UI.Add(u); AU.SE("ok");
        }
        void LogKey(string k)
        {
            var u = logU; int mx = Math.Max(0, u.R.Count - u.rows);
            if (k == "up") u.off = Math.Min(mx, u.off + 1); else if (k == "down") u.off = Math.Max(0, u.off - 1); else if (k == "left") u.off = Math.Min(mx, u.off + u.rows); else if (k == "right") u.off = Math.Max(0, u.off - u.rows);
            else if (k == "a" || k == "b") { RmUI(u); logU = null; busy = u.wasBusy; AU.SE("cancel"); }
        }
        void ToggleLog() { if (logU != null) LogKey("b"); else OpenLog(); }
        // 会話の オート送り (M キー・MSG ボタン。オプションでも かえられる)
        bool AmsgOn => P != null && !P["noAmsg"].B && GO["amsg"].I != 0;
        void ToggleAmsg() { if (P == null || P["noAmsg"].B) return; GO["amsg"] = GO["amsg"].I != 0 ? 0 : 1; GoSave(); AU.SE(GO["amsg"].I != 0 ? "ok" : "cancel"); }
        // まとめ買い・まとめ売り: 左右で 1こ、上下で 10こ
        async Task<int> AskNum(string title, int max, int unit, string verb)
        {
            int n = 1; float bw = Math.Min(W - 16, 210), bx = (W - bw) / 2, by = H / 2f - 34;
            var u = new UIEl { draw = () => { Gfx.Box(bx, by, bw, 60); Tx(title, bx + 10, by + 6, "#ffffff", 10); Tx("◀", bx + 30, by + 22, "#ffffff", 12, 1); Tx($"{n} こ", bx + bw / 2, by + 22, "#ffe680", 12, 1); Tx("▶", bx + bw - 30, by + 22, "#ffffff", 12, 1); Tx($"{verb} {n * unit} {TM("gold")}", bx + bw - 10, by + 42, "#ffffff", 9, 2); Tx($"(さいだい {max})", bx + 10, by + 42, "#aaaabb", 8); } };
            u.hit = (px, py) => py < by || py > by + 60 || px < bx || px > bx + bw ? -2 : px < bx + bw / 3 ? -4 : px > bx + bw * 2 / 3 ? -3 : 0;
            UI.Add(u);
            try
            {
                for (;;)
                {
                    var k = await Key(); int d = k == "right" ? 1 : k == "left" ? -1 : k == "up" ? 10 : k == "down" ? -10 : 0;
                    if (d != 0) { n = Math.Abs(d) == 1 ? ((n - 1 + d + max) % max) + 1 : Math.Max(1, Math.Min(max, n + d)); AU.SE("cursor"); continue; }
                    if (k == "a") { AU.SE("ok"); return n; }
                    if (k == "b") { AU.SE("cancel"); return 0; }
                }
            }
            finally { RmUI(u); }
        }
        // マップの 宝箱: まだ あけていない かず
        int ChestLeft() => evs.Count(e => e.pg != null && (e.pg["spr"].S == "chest" || e.pg["spr"].S.EndsWith(":chest")));
        // むずかしさ: 遊ぶ人が オプションで えらぶ (0 = 作者の おすすめ)
        string EffDiff() => !P["noDiff"].B && GO["diff"].I > 0 ? new[] { "easy", "normal", "hard" }[Math.Min(2, GO["diff"].I - 1)] : P["diff"].S;
        static string DiffName(string d) => d == "easy" ? "かんたん" : d == "hard" ? "むずかしい" : "ふつう";
        // マップの 全体図 (メニューの「ちず」)
        async Task MapView()
        {
            if (!ReferenceEquals(miniFor, map) || miniTex == null) BuildMini(); int mw0 = map["w"].I, mh0 = map["h"].I;
            float z = Mathf.Max(0.5f, Mathf.Min(8, Mathf.Min((W - 16f) / mw0, (H - 44f) / mh0))), ww = mw0 * z, hh = mh0 * z, x0 = Mathf.Round((W - ww) / 2), y0 = Mathf.Round(26 + (H - 34 - hh) / 2);
            var u = new UIEl
            {
                draw = () =>
                {
                    Gfx.Rect(0, 0, W, H, "#000000", 0.8f); Gfx.Box(4, 4, W - 8, 18); Tx("🗺 " + map["name"].S, 12, 8, "#ffffff", 9); Tx("A・B とじる", W - 12, 8, "#aaaabb", 8, 2);
                    Gfx.Img(miniTex, 0, 0, mw0, mh0, x0, y0, ww, hh, 1, false); Gfx.Frame(x0 - 1, y0 - 1, ww + 2, hh + 2, Color.white, 1); float d = Mathf.Max(2, z);
                    foreach (var e in evs)
                    {
                        if (e.pg == null || e.gone) continue; var sp = e.pg["spr"].S; if (sp == "" || sp == "none") continue;
                        bool ch = sp == "chest" || sp.EndsWith(":chest"), dr = sp.Contains("door") || sp.Contains("stairs") || sp.Contains("warp") || e.pg["cmds"].Items.Any(q => q["c"].S == "move");
                        if (!ch && !dr && sp.StartsWith("o:")) continue;
                        Gfx.Rect(x0 + e.x * z + (z - d) / 2, y0 + e.y * z + (z - d) / 2, d, d, ch ? "#ffb040" : dr ? "#8cd8ff" : e.ev["id"].S.StartsWith("sym") ? "#ff5a5a" : "#ffe680");
                    }
                    Gfx.Rect(x0 + pl.x * z + z / 2 - d / 2 - 1, y0 + pl.y * z + z / 2 - d / 2 - 1, d + 2, d + 2, Mathf.FloorToInt(t * 3) % 2 == 1 ? "#ff3a3a" : "#ffffff");
                    var LG = new[] { ("じぶん", "#ff3a3a"), ("でぐち", "#8cd8ff"), ("たからばこ", "#ffb040"), ("ひと", "#ffe680") }; float tw = 0; foreach (var q in LG) tw += Mw(q.Item1, 8) + 16; float lx = W / 2f - tw / 2;
                    foreach (var q in LG) { Gfx.Rect(lx, H - 10, 6, 6, q.Item2); Tx(q.Item1, lx + 8, H - 12, "#ccccdd", 8); lx += Mw(q.Item1, 8) + 16; }
                }
            };
            u.hit = (px, py) => -2; UI.Add(u); AU.SE("ok");
            try { for (;;) { var k = await Key(); if (k == "a" || k == "b") break; } } finally { RmUI(u); }
        }
        // プレイデータ (メニュー): あそんだ 時間・歩数・戦闘の きろく
        JV PS { get { if (!st["ps"].IsObj) st["ps"] = JV.Obj(); return st["ps"]; } }
        void PsAdd(string k, int n = 1) { if (SIM) return; PS[k] = PS[k].I + n; }
        async Task PlayRec()
        {
            var p = PS; int bk = st["book"].IsObj ? st["book"].Pairs.Count() : 0;
            var R0 = new[] { ("あそんだ 時間", PtStr(st["pt"].D)), ("あるいた 歩数", $"{st["steps"].I} 歩"), ("たたかった 回数", $"{p["bat"].I} 回"), ("かった 回数", $"{p["win"].I} 回"), ("にげた 回数", $"{p["run"].I} 回"), ("たおした 敵", $"{p["kill"].I} 体"), ("見つけた 敵の しゅるい", $"{bk} しゅ"), ("戦闘で 手に入れた お金", $"{p["gold"].I} {TM("gold")}"), ("いまの お金", $"{st["gold"].I} {TM("gold")}") };
            float bw = Math.Min(W - 16, 220), bh = R0.Length * 14 + 30, bx = (W - bw) / 2, by = Math.Max(4, (H - bh) / 2 - 20);
            var u = new UIEl { draw = () => { Gfx.Box(bx, by, bw, bh); Tx("📊 プレイデータ", bx + 10, by + 6, "#8cd8ff", 10); for (int i = 0; i < R0.Length; i++) { Tx(R0[i].Item1, bx + 12, by + 24 + i * 14, "#ffffff", 10); Tx(R0[i].Item2, bx + bw - 12, by + 24 + i * 14, "#ffe680", 10, 2); } } };
            u.hit = (px, py) => -2; UI.Add(u); AU.SE("ok");
            try { for (;;) { var k = await Key(); if (k == "a" || k == "b") break; } } finally { RmUI(u); }
        }
        // いちど よんだ 会話: Ctrl・MSG ボタン ながおしの あいだ とばす
        HashSet<string> readSet = new HashSet<string>(); bool skipHold;
        string ReadKey => "RPGAtelier.read." + P["id"].S;
        static string HashT(string s) { unchecked { int h = 5381; foreach (char ch in s) h = (h << 5) + h + ch; return ((uint)h).ToString("x"); } }
        void ReadLoad() { readSet = new HashSet<string>(PlayerPrefs.GetString(ReadKey, "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)); }
        void ReadAdd(string text) { if (P["noSkip"].B || string.IsNullOrEmpty(text)) return; if (!readSet.Add(HashT(text))) return; if (readSet.Count > 5000) readSet = new HashSet<string>(readSet.Skip(1000)); PlayerPrefs.SetString(ReadKey, string.Join(",", readSet)); }
        bool SkipOn => !P["noSkip"].B && (skipHold || Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl));
        // ショップ: だれも そうび できない ものを まとめて うる
        List<CI> JunkList() { var mem = Party.Concat(Res).ToList(); return ItemList(it => GameData.IsEquip(P, it) && !it["curse"].B && it["price"].I > 0 && !mem.Any(m => GameData.CanEquip(CatsOf(m), m["a"].S, it))); }
        async Task SellJunk()
        {
            var L = JunkList(); if (L.Count == 0) { await Message("いらない ものは ないようです。"); return; }
            int tot = L.Sum(x => IT(x.id)["price"].I / 2 * st["items"][x.id].I);
            string nm = string.Join("、", L.Take(4).Select(x => IT(x.id)["name"].S + (st["items"][x.id].I > 1 ? "×" + st["items"][x.id].I : ""))) + (L.Count > 4 ? $" ほか{L.Count - 4}しゅるい" : "");
            if (!await AskYN($"だれも そうび できない ものを ぜんぶ {tot}ゴールドで かいとります。\n({nm})")) return;
            foreach (var x in L) st["items"][x.id] = 0; st["gold"] = st["gold"].I + tot; AU.SE("item"); await Message("まいど ありがとう！");
        }
        async Task OptMenu()
        {
            var R0 = new List<(string k, string n, string[] v, string h)> { ("dash", "ダッシュ", new[] { "オフ", "オン" }, "オンで 速く 歩く (Shift を おす あいだは 反対)"), ("msg", "文字の はやさ", new[] { "おそい", "ふつう", "はやい", "いっしゅん" }, null), ("bspd", "戦闘の はやさ", new[] { "ふつう", "はやい", "とても はやい" }, null), ("bgm", "BGM", null, null), ("se", "効果音", null, null) };
            if (P["noDash"].B) R0.RemoveAll(q => q.k == "dash"); if (!P["noDiff"].B) R0.Insert(R0.FindIndex(q => q.k == "bspd") + 1, ("diff", "むずかしさ", new[] { "おすすめ", "かんたん", "ふつう", "むずかしい" }, $"敵の 強さ (おすすめ = {DiffName(P["diff"].S)})")); if (!P["noAmsg"].B) R0.Insert(R0.FindIndex(q => q.k == "msg") + 1, ("amsg", "会話の オート送り", new[] { "オフ", "オン" }, "オンで 会話が 自動で すすむ (M キー・MSG ボタンでも かえられる)")); var R = R0.ToArray();
            string Lab(int i) { int v = GO[R[i].k].I; return R[i].v != null ? R[i].v[Mathf.Clamp(v, 0, R[i].v.Length - 1)] : new string('■', v) + new string('□', 10 - v) + " " + v; }
            var its = R.Select((r, i) => new CI { t = r.n, r = Lab(i), h = r.h ?? "左右で かえる" }).ToList(); its.Add(new CI { t = "はじめに もどす", h = "オプションを さいしょの 設定に もどす" }); its.Add(new CI { t = "とじる" });
            void Set(int i, int d) { if (i < 0 || i >= R.Length) return; int n = R[i].v != null ? R[i].v.Length : 11; GO[R[i].k] = (GO[R[i].k].I + d + n) % n; its[i].r = Lab(i); GoSave(); if (R[i].k == "se") AU.SE("ok"); }
            int sel = 0;
            for (;;)
            {
                int i = await Choose(its, new CO { x = 8, y = 30, w = Math.Min(W - 16, 232), title = "オプション", sel = sel, help = true, onLR = (d, q) => Set(q, d) }); if (i < 0 || i == its.Count - 1) break; sel = i;
                if (i == R.Length) { GoReset(); for (int j = 0; j < R.Length; j++) its[j].r = Lab(j); continue; }
                Set(i, 1);
            }
        }
        float EqScore(JV x) { var s = StatOf(x); return s.atk + s.def + s.mat + s.mdf + s.spd + (s.hp + s.mp) / 5f; }
        int BestEquip(JV m)
        {
            var S = SlotsM(m); var E = EqOf(m); int ch = 0;
            for (int i = 0; i < S.Count; i++)
            {
                while (E.Count <= i) E.Add(""); var cur = IT(E[i].S); if (cur != null && cur["curse"].B) continue;
                var Cs = st["items"].Pairs.Where(kv => kv.Key != E[i].S && kv.Value.I > 0 && IT(kv.Key) != null && !IT(kv.Key)["curse"].B && SlotFits(m, S[i].t, IT(kv.Key)) && GameData.CanEquip(CatsOf(m), m["a"].S, IT(kv.Key))).Select(kv => kv.Key).ToList();
                string best = E[i].S; float bs = EqScore(m) + 1e-4f;
                foreach (var id in Cs) { var m2 = m.Clone(); var E2 = EqOf(m2); while (E2.Count <= i) E2.Add(""); E2[i] = id; float v = EqScore(m2); if (v > bs) { bs = v; best = id; } }
                if (best != E[i].S) { if (E[i].S != "") st["items"][E[i].S] = st["items"][E[i].S].I + 1; st["items"][best] = st["items"][best].I - 1; E[i] = best; ch++; }
            }
            return ch;
        }
        async Task HealAll()
        {
            List<JV> Miss() => Party.Where(x => x["hp"].I > 0 && x["hp"].I < StatOf(x).hp).ToList();
            if (Miss().Count == 0) { await Message("みんな げんきだ！"); return; }
            int mpU = 0; var used = new Dictionary<string, int>();
            for (int g = 0; g < 300 && Miss().Count > 0; g++)
            {
                var L = Miss().OrderBy(a => a["hp"].I / (double)StatOf(a).hp).ToList(); var tg = L[0]; int need = StatOf(tg).hp - tg["hp"].I;
                JV bm = null, bsk = null; int bc = 0; List<JV> bT = null; double bsc = 0;
                foreach (var m in Party) { if (m["hp"].I <= 0) continue; foreach (var s in SkillsOf(m)) { string kd = s["kind"].S; if ((kd != "heal" && kd != "healall") || s["hpc"].I > 0 || !WhereOk(s["where"].S) || !CanUse(m, s)) continue; int c = MpCost(m, s); if (m["mp"].I < c) continue;
                    var T = kd == "healall" || s["allP"].B ? L : new List<JV> { tg }; int got = T.Sum(x => Math.Min(SkVal(s, m, x), StatOf(x).hp - x["hp"].I)); if (got <= 0) continue; double sc = got / (c + 0.5); if (bsk == null || sc > bsc) { bm = m; bsk = s; bc = c; bT = T; bsc = sc; } } }
                if (bsk != null) { bm["mp"] = bm["mp"].I - bc; mpU += bc; foreach (var x in bT) { x["hp"] = Math.Min(StatOf(x).hp, x["hp"].I + SkVal(bsk, bm, x)); if (bsk["cure"].B) x["ail"] = JV.Null; } continue; }
                var IL = st["items"].Pairs.Where(kv => kv.Value.I > 0 && IT(kv.Key) != null && IT(kv.Key)["kind"].S == "heal" && ItWhereOk(IT(kv.Key)) && IT(kv.Key)["val"].I > 0).Select(kv => IT(kv.Key)).OrderBy(x => x["val"].I).ToList(); if (IL.Count == 0) break;
                var it = IL.FirstOrDefault(x => x["val"].I >= need) ?? IL[IL.Count - 1];
                foreach (var x in it["iscope"].S == "all" ? L : new List<JV> { tg }) x["hp"] = Math.Min(StatOf(x).hp, x["hp"].I + it["val"].I);
                if (!it["keep"].B) st["items"][it["id"].S] = st["items"][it["id"].S].I - 1; used[it["name"].S] = (used.TryGetValue(it["name"].S, out var u0) ? u0 : 0) + 1;
            }
            var Us = new List<string>(); if (mpU > 0) Us.Add($"{TM("mp")} {mpU}"); Us.AddRange(used.Select(kv => $"{kv.Key}×{kv.Value}"));
            if (Us.Count == 0) { AU.SE("buzz"); await Message("かいふく できる わざも どうぐも ない。"); return; }
            AU.SE("heal"); await Message($"みんなの {TM("hp")}を かいふくした！\nつかったもの: {string.Join("・", Us)}" + (Miss().Count > 0 ? "\n(まだ かいふく しきれて いない なかまが いる)" : ""));
        }
        // 目的地ナビ: 選んだ クエストの 行き先を 矢印で しめす (ちがう マップなら そこへ 行く 出口を さがす)
        JV NaviDest(JV q)
        {
            if (q == null || q["done"].B) return null;
            if (q["rq"].S != "") { var r = RQ(q["rq"].S); if (r != null && q["from"].IsObj && st["reqs"][r["id"].S]["s"].S == "on" && ReqHave(r) >= ReqNeed(r)) { var o = q["from"].Clone(); o["rep"] = true; return o; } }
            return q["to"].IsObj ? q["to"] : null;
        }
        void DrawNavi()
        {
            var q = st["quests"].Items.FirstOrDefault(x => x["n"].S == st["navi"].S); var d = NaviDest(q); if (d == null) return;
            int tx0 = 0, ty0 = 0; bool has = false; string far = "";
            if (d["map"].S == map["id"].S) { tx0 = d["x"].I; ty0 = d["y"].I; has = true; }
            else { var e = evs.FirstOrDefault(e0 => e0.pg != null && !e0.gone && e0.pg["cmds"].Items.Any(k => k["c"].S == "move" && k["map"].S == d["map"].S)); if (e != null) { tx0 = e.x; ty0 = e.y; has = true; } var mp = P["maps"].Items.FirstOrDefault(m0 => m0["id"].S == d["map"].S); far = mp != null ? mp["name"].S : "?"; }
            string lab = $"📍 {q["n"].S}" + (d["rep"].B ? " (ほうこく)" : "") + (far != "" ? $" → {far}" : has ? $"  あと {Math.Abs(tx0 - pl.x) + Math.Abs(ty0 - pl.y)}歩" : "");
            float bw = Math.Min(W - 60, Mw(lab, 8) + 14); Gfx.Box((W - bw) / 2, 4, bw, 14); Tx(lab, W / 2, 7, "#ffe680", 8, 1);
            if (!has) return;
            float sx = tx0 * TS - camXs + TS / 2f, sy = ty0 * TS - camYs + TS / 2f, bob = Mathf.Sin((float)t * 6) * 2;
            if (sx >= 0 && sx <= W && sy >= 0 && sy <= H) { Tx("▼", sx, sy - TS - 4 + bob, "#ffe680", 10, 1); return; }
            float px = pl.x * TS - camXs + TS / 2f, py = pl.y * TS - camYs + TS / 2f, a = Mathf.Atan2(sy - py, sx - px), mg = 14, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
            float kx = Math.Abs((ca > 0 ? W - mg - px : px - mg) / (Math.Abs(ca) < 1e-6f ? 1e-6f : ca)), ky = Math.Abs((sa > 0 ? H - mg - 30 - py : py - mg - 16) / (Math.Abs(sa) < 1e-6f ? 1e-6f : sa)), kk = Math.Min(kx, ky);
            string[] AR = { "▶", "◢", "▼", "◣", "◀", "◤", "▲", "◥" }; int oc = ((Mathf.RoundToInt(a / (Mathf.PI / 4)) % 8) + 8) % 8;
            Tx(AR[oc], px + ca * kk, py + sa * kk - 5 + bob, "#ffe680", 11, 1);
        }
        // なかまの 酒場 (engine.js の tavern と おなじ)
        async Task Tavern()
        {
            var pw = PartyWin(false); UI.Add(pw);
            try
            {
                for (;;)
                {
                    int k = await Choose(Items("なかまを くわえる", "なかまを あずける", "やめる"), new CO { x = 12, y = 30, w = 150, title = "なかまの 酒場" }); if (k < 0 || k == 2) break;
                    if (k == 0)
                    {
                        if (Res.Count == 0) { await Message("あずけている なかまは いない。"); continue; }
                        if (Party.Count >= PMax) { await Message("パーティが いっぱいです。\nさきに だれかを あずけてね。"); continue; }
                        RmUI(pw); int i = await PickWithStat(Res, "だれを くわえる？"); UI.Add(pw); if (i < 0) continue;
                        var m0 = Res[i]; st["reserve"].RemoveAt(i); st["party"].Add(m0); AU.SE("lvup"); await Message($"{StatOf(m0).name}が パーティに くわわった！");
                    }
                    else
                    {
                        if (Party.Count <= 1 || Res.Count >= RMax) { await Message("これいじょう あずけられない。"); continue; }
                        RmUI(pw); int i = await PickWithStat(Party, "だれを あずける？"); UI.Add(pw); if (i < 0) continue;
                        var m0 = Party[i]; st["party"].RemoveAt(i); Res.Add(m0); AU.SE("ok"); await Message($"{StatOf(m0).name}を 酒場に あずけた。");
                    }
                }
            }
            finally { RmUI(pw); }
        }
        // モンスター図鑑 (engine.js の bookMenu と おなじ)
        // きろく: ずかん・じっせき・ワープ
        bool warpFlag; string achPopN; double achPopT; float gotT;
        async Task RecMenu()
        {
            for (;;)
            {
                var L = new List<(string k, string n)> { ("mon", "モンスターずかん"), ("item", "アイテムずかん") };
                if (P["achs"].Count > 0) L.Add(("ach", "じっせき")); if (P["warpMenu"].B) L.Add(("warp", "ワープ"));
                int i = await Choose(L.Select(x => new CI { t = x.n }).ToList(), new CO { x = 12, y = 30, w = 150, title = "きろく" }); if (i < 0) return; string k = L[i].k;
                if (k == "mon") await BookMenu(); if (k == "item") await ItemBook(); if (k == "ach") await AchMenu(); if (k == "warp" && await WarpMenu()) return;
            }
        }
        async Task ItemBook()
        {
            var L = P["items"].Items; int sel = 0; bool Got(JV it) => st["gotI"][it["id"].S].B;
            for (;;)
            {
                int n = L.Count(Got);
                int i = await Choose(L.Select((it, j) => new CI { ic = Got(it) ? it["icon"].S : "", t = (j + 1).ToString("00") + " " + (Got(it) ? it["name"].S : "？？？"), dis = !Got(it), h = Got(it) ? it["desc"].S : "まだ てにいれていない" }).ToList(), new CO { x = 12, y = 30, w = 216, title = $"アイテムずかん  {n} / {L.Count}", rows = 6, sel = sel, help = true });
                if (i < 0) return; sel = i;
            }
        }
        void MarkGot()
        {
            if (!st["gotI"].IsObj) st["gotI"] = JV.Obj(); var G0 = st["gotI"];
            foreach (var kv in st["items"].Pairs.ToList()) if (kv.Value.I > 0) G0[kv.Key] = 1;
            foreach (var m in Party.Concat(Res)) foreach (var id in m["eq"].Items) if (id.S != "") G0[id.S] = 1;
        }
        bool AchOk(JV a)
        {
            int v = a["v"].I; var all = Party.Concat(Res);
            switch (a["c"].S)
            {
                case "sw": return st["sw"][a["n"].I.ToString()].B;
                case "var": return st["v"][a["n"].I.ToString()].I >= v;
                case "kills": return st["book"].Pairs.Sum(kv => kv.Value.I) >= v;
                case "wins": return st["wins"].I >= v;
                case "gold": return st["gold"].I >= v;
                case "item": return a["it"].S != "" && st["gotI"][a["it"].S].B;
                case "lv": return all.Any(m => m["lv"].I >= v);
                case "steps": return st["steps"].I >= v;
                case "book": return st["seen"].Pairs.Count() >= v;
            }
            return false;
        }
        void AchCheck()
        {
            if (st == null || P["achs"].Count == 0) return; if (!st["ach"].IsObj) st["ach"] = JV.Obj();
            foreach (var a in P["achs"].Items)
                if (!st["ach"][a["id"].S].B && AchOk(a)) { st["ach"][a["id"].S] = 1; if (a["rsw"].I > 0) st["sw"][a["rsw"].I.ToString()] = true; achPopN = a["name"].S; achPopT = Now; AU.SE("lvup"); Refresh(); return; }
        }
        async Task AchMenu()
        {
            var L = P["achs"].Items; bool Got(JV a) => st["ach"][a["id"].S].B; int n = L.Count(Got);
            await Choose(L.Select(a => new CI { t = (Got(a) ? "★ " : "・") + (Got(a) || !a["hide"].B ? a["name"].S : "？？？"), r = Got(a) ? "たっせい" : "", h = Got(a) || !a["hide"].B ? a["desc"].S : "かくし じっせき" }).ToList(), new CO { x = 12, y = 30, w = 216, title = $"じっせき  {n} / {L.Count}", rows = 6, help = true });
        }
        async Task<bool> WarpMenu()
        {
            var L = st["warps"].Items.Where(w => Find(P["maps"], w["map"].S) != null).ToList(); if (L.Count == 0) { await Message("まだ ワープできる 場所が ない。"); return false; }
            if (st["riding"].B || st["flying"].B) { await Message("のりものに のっている あいだは ワープできない。"); return false; }
            int i = await Choose(L.Select(w => new CI { t = w["n"].S }).ToList(), new CO { x = 12, y = 30, w = 180, title = "どこへ ワープする？", rows = 6 }); if (i < 0) return false;
            AU.SE("magic"); await Transfer(L[i]["map"].S, L[i]["x"].I, L[i]["y"].I, 0); warpFlag = true; return true;
        }
        async Task Craft(JV ids, JV ck = null)
        {
            var RC = P["recipes"].Items.Where(r => ids.Count == 0 || ids.Items.Any(x => x.S == r["id"].S)).ToList(); if (RC.Count == 0) { await Message(ck != null ? "りょうりできる ものが ない。" : "つくれる ものが ない。"); return; }
            var gw = GoldWin(); UI.Add(gw);
            try
            {
                for (;;)
                {
                    var L = RC.Select(r =>
                    {
                        var it = IT(r["out"].S); bool ok = r["mats"].Items.All(q => st["items"][q["id"].S].I >= Math.Max(1, q["n"].I)) && st["gold"].I >= r["gold"].I;
                        string h = string.Join(" ", r["mats"].Items.Select(q => $"{IT(q["id"].S)?["name"].S ?? "?"}×{Math.Max(1, q["n"].I)}({st["items"][q["id"].S].I})"));
                        return new CI { ic = it?["icon"].S, t = (it != null ? it["name"].S : "?") + (r["outN"].I > 1 ? " ×" + r["outN"].I : ""), r = r["gold"].I > 0 ? r["gold"].I + TM("gold") : "", dis = it == null || !ok, h = h != "" ? h : "ざいりょう なし" };
                    }).ToList();
                    int i = await Choose(L, new CO { x = 4, y = 28, w = 210, help = true, title = ck != null ? "なにを りょうりする？" : "なにを つくる？", rows = 6 }); if (i < 0) break;
                    var r0 = RC[i]; var it0 = IT(r0["out"].S); if (L[i].dis) { AU.SE("buzz"); continue; }
                    foreach (var q in r0["mats"].Items) st["items"][q["id"].S] = st["items"][q["id"].S].I - Math.Max(1, q["n"].I);
                    st["gold"] = st["gold"].I - r0["gold"].I; int n = Math.Max(1, r0["outN"].I);
                    if (ck != null)
                    {
                        RmUI(gw); int sc = await CookGame(it0["name"].S, Math.Max(1, Math.Min(3, ck["hard"].I > 0 ? ck["hard"].I : 1))); UI.Add(gw); SetV(ck["v"].I, sc);
                        if (sc == 0) { AU.SE("miss"); await Message("こげてしまった…"); continue; }
                        if (sc == 3) { n *= 2; st["items"][it0["id"].S] = st["items"][it0["id"].S].I + n; AU.SE("lvup"); await Message($"だいせいこう！ {it0["name"].S}が {n}こ できた！"); continue; }
                    }
                    st["items"][it0["id"].S] = st["items"][it0["id"].S].I + n; AU.SE("item"); await Message($"{it0["name"].S}が できあがった！");
                }
            }
            finally { RmUI(gw); }
        }
        /* ---------- ミニゲーム ---------- */
        void SetV(int n, int v) { if (n > 0) st["v"][n.ToString()] = v; }
        static JV PickW(List<JV> L) { double tot = L.Sum(q => Math.Max(1, q["n"].I)), r = Rand() * tot; foreach (var q in L) { r -= Math.Max(1, q["n"].I); if (r < 0) return q; } return L[L.Count - 1]; }
        static readonly float[] ZW = { 0, 0.3f, 0.2f, 0.13f };
        async Task<int> CookGame(string name, int hard)
        {
            float zw = ZW[hard], zx = 0.5f, g = 0; int n = 0, hit = 0; double t0 = Now; var res = new List<bool>();
            var u = new UIEl();
            u.draw = () =>
            {
                float x0 = 30, y0 = 30, w = W - 60; Gfx.Box(x0, y0, w, 92); Tx("🍳 " + name, x0 + 8, y0 + 6, "#ffe680", 10); Tx("みどりの ところで A！", W / 2, y0 + 22, "#ffffff", 9, 1);
                float gx = x0 + 16, gw = w - 32, gy = y0 + 40; Gfx.Rect(gx, gy, gw, 10, "#333333"); Gfx.Rect(gx + (zx - zw / 2) * gw, gy, zw * gw, 10, "#3ecf5a");
                g = (float)(Math.Sin((Now - t0) / 1000 * (2.4 + hard + n * 0.6)) + 1) / 2; Gfx.Rect(gx + g * gw - 1, gy - 3, 2, 16, "#ff8a4a");
                for (int i = 0; i < 3; i++) Tx(i >= res.Count ? "・" : res[i] ? "◎" : "×", W / 2 - 24 + i * 24, y0 + 64, i >= res.Count ? "#7a7f99" : res[i] ? "#3ecf5a" : "#ff5a5a", 12, 1);
                for (int i = 0; i < 5; i++) { float fh = 4 + Mathf.Abs(Mathf.Sin(t * 9 + i)) * 4; Gfx.Rect(W / 2 - 20 + i * 10, y0 + 86 - fh, 4, fh, i % 2 == 1 ? "#ffb84a" : "#ff5a3a"); }
            };
            UI.Add(u);
            try
            {
                for (; n < 3; n++) { zx = (float)(0.2 + Rand() * 0.6); t0 = Now; var k = await KeyIn(8000); bool ok = k == "a" && Math.Abs(g - zx) <= zw / 2; res.Add(ok); if (ok) hit++; AU.SE(ok ? "ok" : "miss"); await Sleep(350); }
                await Sleep(300);
            }
            finally { RmUI(u); }
            return hit;
        }
        // 釣り
        async Task Fish(JV c)
        {
            var L = c["list"].Items.Where(q => IT(q["id"].S) != null).ToList(); if (L.Count == 0) { await Message("ここでは なにも つれそうにない。"); return; }
            int hard = Math.Max(1, Math.Min(3, c["hard"].I > 0 ? c["hard"].I : 1)); double react = new[] { 0, 900, 650, 450 }[hard]; float zw = ZW[hard];
            string ph = "ready"; float g = 0, zx = 0.5f; double t0 = Now; int got = 0;
            var u = new UIEl();
            u.draw = () =>
            {
                float x0 = 20, y0 = 20, w = W - 40, h = 120; Gfx.Box(x0, y0, w, h);
                Gfx.Rect(x0 + 6, y0 + 50, w - 12, h - 56, "#1d4f8a"); for (int i = 0; i < 6; i++) Gfx.Rect(x0 + 14 + ((i * 47 + t * 12) % (w - 40)), y0 + 60 + (i * 13) % 50, 14, 1, "#ffffff", 0.25f);
                float bx = W / 2, by = y0 + 82 + (ph == "bite" ? 5 : Mathf.Sin(t * 3) * 1.5f);
                if (ph != "ready") { for (int i = 0; i < 12; i++) { float k = i / 12f; Gfx.Rect(x0 + 12 + (bx - x0 - 12) * k, y0 + 12 + (by - 3 - y0 - 12) * k, 1, 1, "#ffffff", 0.6f); } Gfx.Rect(bx - 3, by - 3, 6, 6, "#ff4a4a"); Gfx.Rect(bx - 3, by - 1, 6, 1, "#ffffff"); }
                if (ph == "bite") Tx("！", bx, by - 22, "#ffe680", 16, 1);
                string msg = ph == "ready" ? "A で なげる (B で やめる)" : ph == "wait" ? "まっている…" : ph == "bite" ? "いまだ！ A！" : "みどりの ところで A！";
                Tx("🎣 釣り", x0 + 8, y0 + 6, "#ffe680", 10); Tx(msg, W / 2, y0 + 26, "#ffffff", 10, 1);
                if (ph == "reel") { float gx = x0 + 20, gw = w - 40, gy = y0 + 40; Gfx.Rect(gx, gy, gw, 8, "#333333"); Gfx.Rect(gx + (zx - zw / 2) * gw, gy, zw * gw, 8, "#3ecf5a"); g = (float)(Math.Sin((Now - t0) / 1000 * (2 + hard)) + 1) / 2; Gfx.Rect(gx + g * gw - 1, gy - 3, 2, 14, "#ffffff"); }
            };
            UI.Add(u);
            try
            {
                for (;;)
                {
                    ph = "ready"; var k = await KeyIn(600000); if (k != "a") break;
                    AU.SE("cursor"); ph = "wait";
                    var early = await KeyIn(1200 + Rand() * 2800);
                    if (early == "b") break;
                    if (early != null) { AU.SE("buzz"); RmUI(u); await Message("はやすぎた！ さかなが にげてしまった…"); UI.Add(u); }
                    else
                    {
                        ph = "bite"; AU.SE("ok"); var k2 = await KeyIn(react);
                        if (k2 != "a") { AU.SE("miss"); RmUI(u); await Message("にげられた…"); UI.Add(u); }
                        else
                        {
                            ph = "reel"; zx = (float)(0.2 + Rand() * 0.6); t0 = Now; var k3 = await KeyIn(6000);
                            bool ok = k3 == "a" && Math.Abs(g - zx) <= zw / 2; RmUI(u);
                            if (ok) { var it = IT(PickW(L)["id"].S); st["items"][it["id"].S] = st["items"][it["id"].S].I + 1; got++; AU.SE("item"); await Message($"{it["name"].S}を つりあげた！"); }
                            else { AU.SE("miss"); await Message("いとが きれてしまった…"); }
                            UI.Add(u);
                        }
                    }
                    if (c["once"].B) break;
                }
            }
            finally { RmUI(u); }
            SetV(c["v"].I, got);
        }
        // ハイ＆ロー
        static readonly string[] CARDN = { "", "A", "2", "3", "4", "5", "6", "7", "8", "9", "10", "J", "Q", "K" };
        void DrawCard(float x, float y, int n, int s, bool open)
        {
            Gfx.Box(x, y, 44, 60); Gfx.Rect(x + 3, y + 3, 38, 54, open ? "#fbf7ec" : "#7a3fd0");
            if (!open) { Gfx.Rect(x + 7, y + 7, 30, 1, "#ffe680"); Gfx.Rect(x + 7, y + 52, 30, 1, "#ffe680"); Gfx.Rect(x + 7, y + 7, 1, 46, "#ffe680"); Gfx.Rect(x + 36, y + 7, 1, 46, "#ffe680"); return; }
            string col = s == 1 || s == 2 ? "#d23a3a" : "#222222", S = new[] { "♠", "♥", "♦", "♣" }[s];
            Tx(CARDN[n], x + 7, y + 6, col, 10); Tx(S, x + 22, y + 22, col, 16, 1); Tx(CARDN[n], x + 37, y + 44, col, 10, 2);
        }
        List<int> Bets(JV c) { var b = c["bets"].Items.Select(x => x.I).Where(x => x > 0).ToList(); return b.Count > 0 ? b : new List<int> { 10, 50, 100, 500 }; }
        async Task HiLo(JV c)
        {
            int an = 0, asu = 0, bn = 0, bs = 0, pot = 0, win = 0, net = 0; bool bOpen = false, show = false;
            var gw = GoldWin(); UI.Add(gw);
            var u = new UIEl();
            u.draw = () =>
            {
                Gfx.Box(20, 26, W - 40, 88); Tx("🃏 ハイ＆ロー", 28, 32, "#ffe680", 10);
                if (show) { DrawCard(W / 2 - 60, 46, an, asu, true); DrawCard(W / 2 + 16, 46, bn, bs, bOpen); }
                if (pot > 0) Tx($"{pot} {TM("gold")} ({win}れんしょう)", W - 28, 33, "#ffffff", 8, 2);
            };
            try
            {
                for (;;)
                {
                    var BETS = Bets(c);
                    var items = BETS.Select(b => new CI { t = $"{b} {TM("gold")} かける", dis = st["gold"].I < b }).ToList(); items.Add(new CI { t = "やめる" });
                    int bi = await Choose(items, new CO { title = "いくら かける？", x = 4, y = 28 });
                    if (bi < 0 || bi >= BETS.Count) break;
                    int bet = BETS[bi]; st["gold"] = st["gold"].I - bet; net -= bet; pot = bet; win = 0; an = 1 + (int)(Rand() * 13); asu = (int)(Rand() * 4); bOpen = false; show = true; UI.Add(u);
                    for (;;)
                    {
                        int gs = await Choose(Items("⬆ 大きい", "⬇ 小さい"), new CO { alignR = true, x = W - 8, up = true, y = H - 4, cancel = false, title = $"つぎは {CARDN[an]} より…" });
                        bn = 1 + (int)(Rand() * 13); while (bn == an && Rand() < 0.5) bn = 1 + (int)(Rand() * 13); bs = (int)(Rand() * 4); bOpen = true; AU.SE("cursor"); await Sleep(450);
                        if (bn == an) { await Message("おなじ 数！ もう いちど。"); an = bn; asu = bs; bOpen = false; continue; }
                        if ((gs == 0) == (bn > an))
                        {
                            pot *= 2; win++; AU.SE("item");
                            if (win >= Math.Max(1, c["max"].I > 0 ? c["max"].I : 5)) { await Message($"{win}れんしょう！ これで おしまい。"); break; }
                            int go = await Choose(Items($"つづける ({pot * 2} {TM("gold")} を ねらう)", $"やめて {pot} {TM("gold")} もらう"), new CO { alignR = true, x = W - 8, up = true, y = H - 4, cancel = false, title = "あたり！" });
                            if (go == 1) break; an = bn; asu = bs; bOpen = false;
                        }
                        else { AU.SE("miss"); await Message("はずれ…"); pot = 0; break; }
                    }
                    if (pot > 0) { st["gold"] = st["gold"].I + pot; net += pot; AU.SE("lvup"); await Message($"{pot} {TM("gold")} を てにいれた！"); }
                    RmUI(u); show = false; pot = 0;
                    if (c["once"].B) break;
                }
            }
            finally { RmUI(u); RmUI(gw); }
            SetV(c["v"].I, net);
        }
        // モンスター闘技場
        async Task Arena(JV c)
        {
            var L = c["en"].Items.Select(x => EN(x.S)).Where(x => x != null).ToList(); if (L.Count < 2) { await Message("きょうは しあいが ないようだ。"); return; }
            double Pw(JV e) => Math.Max(1, e["hp"].D * Math.Max(1, e["atk"].D - e["def"].D * 0.3) * Math.Sqrt(Math.Max(1, e["spd"].D)));
            var gw = GoldWin(); UI.Add(gw); int wins = 0;
            try
            {
                for (;;)
                {
                    int i1 = (int)(Rand() * L.Count), i2 = (int)(Rand() * (L.Count - 1)); if (i2 >= i1) i2++;
                    var E = new[] { L[i1], L[i2] }; var hp = new[] { E[0]["hp"].I, E[1]["hp"].I }; var mx = new[] { Math.Max(1, hp[0]), Math.Max(1, hp[1]) }; var fl = new double[2];
                    double p0 = Pw(E[0]) / (Pw(E[0]) + Pw(E[1])); var odds = new[] { Math.Max(1.1, Math.Round(0.95 / p0 * 10) / 10), Math.Max(1.1, Math.Round(0.95 / (1 - p0) * 10) / 10) };
                    string txt = "";
                    var u = new UIEl();
                    u.draw = () =>
                    {
                        Gfx.Box(12, 24, W - 24, 128); Tx("🏟 モンスター闘技場", 20, 30, "#ffe680", 10);
                        for (int k = 0; k < 2; k++)
                        {
                            float x = k == 1 ? W - 112 : 22; var img = G.Enemy(E[k]);
                            if (img != null && (hp[k] > 0 || Mathf.FloorToInt(t * 8) % 2 == 0)) Gfx.Img(img, x + 10 + (Now < fl[k] ? (float)(Rand() - 0.5) * 4 : 0), 46, 64, 64, hp[k] > 0 ? 1 : 0.35f, false);
                            Tx(E[k]["name"].S, x + 42, 112, "#ffffff", 9, 1); Gfx.Rect(x + 6, 124, 72, 4, "#333333"); Gfx.Rect(x + 6, 124, 72f * Math.Max(0, hp[k]) / mx[k], 4, hp[k] / (float)mx[k] > 0.3f ? "#3ecf5a" : "#ff5a5a"); Tx("×" + odds[k], x + 42, 132, "#ffe680", 9, 1);
                        }
                        Tx("VS", W / 2, 74, "#ff8a4a", 14, 1); if (txt != "") Tx(txt, W / 2, 140, "#ffffff", 9, 1);
                    };
                    UI.Add(u);
                    int who = await Choose(Items($"{E[0]["name"].S} (×{odds[0]})", $"{E[1]["name"].S} (×{odds[1]})", "やめる"), new CO { title = "どちらが かつ？", alignR = true, x = W - 8, up = true, y = H - 4 });
                    if (who < 0 || who > 1) { RmUI(u); break; }
                    var BETS = Bets(c);
                    int bi = await Choose(BETS.Select(b => new CI { t = $"{b} {TM("gold")}", dis = st["gold"].I < b }).ToList(), new CO { title = "いくら かける？", alignR = true, x = W - 8, up = true, y = H - 4 });
                    if (bi < 0) { RmUI(u); continue; }
                    int bet = BETS[bi]; st["gold"] = st["gold"].I - bet; AU.SE("ok");
                    int turn = E[0]["spd"].D * Rnd(0.7, 1.3) >= E[1]["spd"].D * Rnd(0.7, 1.3) ? 0 : 1;
                    for (int r = 0; r < 60 && hp[0] > 0 && hp[1] > 0; r++)
                    {
                        var a = E[turn]; var d = E[1 - turn]; int dm = Math.Max(1, (int)Math.Round((a["atk"].D - d["def"].D * 0.5) * Rnd(0.8, 1.2) * (Rand() < 0.08 ? 2 : 1)));
                        hp[1 - turn] -= dm; fl[1 - turn] = Now + 250; txt = $"{a["name"].S}の こうげき！ {dm}の ダメージ"; AU.SE("hit"); await Sleep(520); turn = 1 - turn;
                    }
                    int wi = hp[0] > 0 && (hp[1] <= 0 || hp[0] / (double)mx[0] >= hp[1] / (double)mx[1]) ? 0 : 1; txt = $"{E[wi]["name"].S}の かち！"; await Sleep(500);
                    if (wi == who) { int gg = (int)Math.Floor(bet * odds[who]); st["gold"] = st["gold"].I + gg; wins++; AU.SE("lvup"); await Message($"あたり！ {gg} {TM("gold")} を てにいれた！"); }
                    else { AU.SE("miss"); await Message("はずれ…"); }
                    RmUI(u);
                    if (c["once"].B) break;
                }
            }
            finally { RmUI(gw); }
            SetV(c["v"].I, wins);
        }
        async Task LearnMenu(JV m)
        {
            for (;;)
            {
                var C = SpCands(m); int sp = SpOf(m); if (C.Count == 0) { await Message("おぼえられる わざが ない。"); return; }
                var all = SkillsAll(m);
                int j = await Choose(C.Select(c =>
                {
                    var sk = c.sk; bool has = m["learned"].Items.Any(x => x.S == sk["id"].S); var rq = sk["req"].S != "" ? SK(sk["req"].S) : null; bool rqOk = rq == null || all.Any(x => x["id"].S == sk["req"].S);
                    return new CI { ic = sk["icon"].S, t = (has ? "✓ " : "") + sk["name"].S, r = has ? "おぼえた" : sk["sp"].I + "SP", dis = has || m["lv"].I < c.lv || sp < sk["sp"].I || !rqOk, h = has ? sk["desc"].S : m["lv"].I < c.lv ? $"レベル{c.lv}から" : !rqOk ? $"さきに {rq["name"].S}を おぼえる" : sp < sk["sp"].I ? "SPが たりない" : sk["desc"].S };
                }).ToList(), new CO { x = 4, y = 4, w = 210, help = true, title = $"{StatOf(m).name}  のこり {sp}SP", rows = 6 });
                if (j < 0) return; var s0 = C[j].sk;
                if (!await AskYN($"{s0["name"].S}を おぼえますか？ ({s0["sp"].I}SP)")) continue;
                if (!m["learned"].IsArr) m["learned"] = JV.Arr(); m["learned"].Add(s0["id"].S); m["spU"] = m["spU"].I + s0["sp"].I; AU.SE("lvup"); await Message($"{StatOf(m).name}は {s0["name"].S}を おぼえた！");
            }
        }
        async Task BookMenu()
        {
            var L = P["enemies"].Items; int sel = 0;
            bool Seen(JV e) => st["seen"][e["id"].S].B;
            string ElN(string k) => k == "fire" ? "ほのお" : k == "ice" ? "こおり" : k == "thunder" ? "いなずま" : "なし";
            for (;;)
            {
                int n = L.Count(Seen);
                int i = await Choose(L.Select((e, j) => new CI { t = (j + 1).ToString("00") + " " + (Seen(e) ? e["name"].S : "？？？"), r = Seen(e) ? $"{st["book"][e["id"].S].I}たい" : "", dis = !Seen(e) }).ToList(), new CO { x = 12, y = 30, w = 216, title = $"モンスターずかん  {n} / {L.Count}", rows = 6, sel = sel });
                if (i < 0) return; sel = i; var e0 = L[i]; if (!Seen(e0)) { AU.SE("buzz"); continue; }
                var dr = IT(e0["drop"].S); string ail = AILN.TryGetValue(e0["ail"].S, out var an) ? an.n : "";
                var rows = new[] { (TM("hp"), e0["hp"].I.ToString()), (TM("atk"), e0["atk"].I.ToString()), (TM("def"), e0["def"].I.ToString()), (TM("mat"), ((int)GameData.EMat(e0)).ToString()), (TM("mdf"), ((int)GameData.EMdf(e0)).ToString()), (TM("spd"), e0["spd"].I.ToString()), (TM("exp"), e0["exp"].I.ToString()), ("お金", e0["gold"].I + TM("gold")), ("弱点", ElN(e0["weak"].S)), ("つよい 属性", ElN(e0["res"].S)), ("おとす もの", e0["drop"].S != "" && dr != null ? dr["name"].S : "なし"), ("たおした 数", $"{st["book"][e0["id"].S].I}たい") };
                var u = new UIEl();
                u.draw = () =>
                {
                    Gfx.Box(12, 10, W - 24, H - 20); var img = G.Enemy(e0); if (img != null) Gfx.Img(img, 20, 30, 84, 84, 1, false);
                    Tx(e0["name"].S, 20, 16, "#ffe680", 11);
                    for (int j = 0; j < rows.Length; j++) { Tx(rows[j].Item1, 112, 32 + j * 12, "#a8b0d8", 9); Tx(rows[j].Item2, W - 22, 32 + j * 12, "#ffffff", 9, 2); }
                    if (ail != "") Tx($"こうげきで {ail}に する", 20, 120, "#c8b0ff", 9);
                };
                UI.Add(u); AU.SE("ok"); for (;;) { var kk = await Key(); if (kk == "a" || kk == "b") break; } RmUI(u); AU.SE("cancel");
            }
        }
        // 依頼 (データ「依頼」と コマンド「依頼の けいじばん」 / engine.js と おなじ)
        JV RQ(string id) => P["reqs"].Items.FirstOrDefault(r => r["id"].S == id);
        int ReqNeed(JV r) => r["c"].S == "item" || r["c"].S == "kill" ? Math.Max(1, r["n"].I) : 1;
        int ReqHave(JV r)
        {
            var q = st["reqs"][r["id"].S]; string c = r["c"].S;
            if (c == "item") return st["items"][r["it"].S].I;
            if (c == "kill") return Math.Max(0, st["book"][r["en"].S].I - q["k0"].I);
            if (c == "sw") return st["sw"][r["sw"].S].B ? 1 : 0;
            return st["quests"].IsArr && st["quests"].Items.Any(x => x["n"].S == r["name"].S && x["done"].B) ? 1 : 0;
        }
        string ReqProg(JV r) => r["c"].S == "item" || r["c"].S == "kill" ? $"{Math.Min(ReqNeed(r), ReqHave(r))} / {ReqNeed(r)}" : ReqHave(r) > 0 ? "できた" : "まだ";
        string ReqSt(JV r) { var q = st["reqs"][r["id"].S]; if (!q.IsObj) return "new"; if (q["s"].S == "done") return r["again"].B ? "new" : "done"; return ReqHave(r) >= ReqNeed(r) ? "ready" : "on"; }
        string ReqGoal(JV r) => r["c"].S == "item" ? $"{IT(r["it"].S)?["name"].S ?? "？"}を {ReqNeed(r)}こ とどける" : r["c"].S == "kill" ? $"{EN(r["en"].S)?["name"].S ?? "？"}を {ReqNeed(r)}たい たおす" : r["desc"].S != "" ? r["desc"].S : "おねがいを はたす";
        string ReqRw(JV r)
        {
            var L = new List<string>(); if (r["gold"].I > 0) L.Add($"{r["gold"].I}{GN()}"); if (r["exp"].I > 0) L.Add($"{TM("exp")} {r["exp"].I}");
            var it = IT(r["rid"].S); if (it != null) L.Add(it["name"].S + (r["rn"].I > 1 ? "×" + r["rn"].I : "")); return L.Count > 0 ? string.Join("、", L) : "なし";
        }
        bool IsWanted(JV r) => r["c"].S == "kill" && r["wanted"].B && EN(r["en"].S) != null;
        List<JV> WantedHere() => P["reqs"].Items.Where(r => IsWanted(r) && ReqSt(r) == "on" && (r["wmap"].S == "" || r["wmap"].S == st["map"].S)).ToList();
        // 手配書の はり紙
        UIEl Poster(JV r)
        {
            var e = EN(r["en"].S); var mp = r["wmap"].S != "" ? P["maps"].Items.FirstOrDefault(m => m["id"].S == r["wmap"].S) : null;
            var u = new UIEl();
            u.draw = () =>
            {
                float w = Math.Min(W - 40, 130), x0 = (float)Math.Round((W - w) / 2), h = Math.Min(H - 66, (float)Math.Round(w * 1.4)), y0 = Math.Max(4, (float)Math.Round((H - 62 - h) / 2));
                Gfx.Rect(x0 - 2, y0 - 2, w + 4, h + 4, "#5a3a1a"); Gfx.Rect(x0, y0, w, h, "#ead6a4");
                for (int i = 0; i < 9; i++) Gfx.Rect(x0 + (i * 37) % (w - 6), y0 + (i * 53) % (h - 6), 3, 2, "#d8bf86");
                Tx("WANTED", W / 2f, y0 + 4, "#5a2a0a", 15, 1); Gfx.Rect(x0 + 10, y0 + 22, w - 20, 1, "#5a2a0a");
                float S = Math.Max(40, Math.Min(w - 24, h - (mp != null ? 80 : 68))); var img = e != null ? G.Enemy(e) : null; if (img != null) Gfx.Img(img, W / 2f - S / 2, y0 + 27, S, S, 1, false);
                Tx(e != null ? e["name"].S : "？", W / 2f, y0 + 30 + S, "#2a1a0a", 10, 1); Tx($"賞金 {r["gold"].I} {GN()}", W / 2f, y0 + 43 + S, "#a01a0a", 11, 1);
                if (mp != null) Tx($"{mp["name"].S} に あらわれる", W / 2f, y0 + h - 10, "#5a3a1a", 8, 1);
            };
            return u;
        }
        async Task WantedJob(JV r)
        {
            busy = true; var res = await WFight(r); busy = false; if (res == "lose") await GameOver();
        }
        async Task<string> WFight(JV r)
        {
            AU.SE("buzz"); flashA = 0.5f; var e = EN(r["en"].S); await Message($"⚠ 手配中の {e["name"].S}が あらわれた！");
            var res = await Battle(new List<string> { r["en"].S }, new BO { esc = !r["wnoesc"].B, boss = true, bg = map["bbg"].S });
            if (res != "lose" && ReqSt(r) == "ready") { AU.SE("item"); await Message($"🎯 {e["name"].S}を たおした！\nけいじばんで ほうこくしよう。"); }
            return res;
        }
        async Task ReqGive(JV r)
        {
            int g = r["gold"].I, x = r["exp"].I, rn = Math.Max(1, r["rn"].I); var it = IT(r["rid"].S); var lv = new List<string>();
            if (g > 0) st["gold"] = st["gold"].I + g; if (it != null) st["items"][it["id"].S] = st["items"][it["id"].S].I + rn; if (r["rsw"].S != "") st["sw"][r["rsw"].S] = true;
            if (x > 0) foreach (var m in Party.ToList())
            {
                if (m["hp"].I <= 0) continue; var s0 = SkillsAll(m).Select(s => s["id"].S).ToList(); int l0 = m["lv"].I; m["exp"] = m["exp"].I + x;
                while (m["exp"].I >= ExpFor(m["lv"].I + 1, m) && m["lv"].I < 99) { var a = StatOf(m); m["lv"] = m["lv"].I + 1; var b = StatOf(m); m["hp"] = m["hp"].I + b.hp - a.hp; m["mp"] = m["mp"].I + b.mp - a.mp; }
                if (m["lv"].I > l0) lv.Add($"{StatOf(m).name}は {TM("lv")}{m["lv"].I}に あがった！"); foreach (var s in SkillsAll(m)) if (!s0.Contains(s["id"].S)) { s0.Add(s["id"].S); lv.Add($"{StatOf(m).name}は {s["name"].S}を おぼえた！"); }
            }
            Refresh(); AU.SE("lvup"); await Message($"🎉 依頼「{r["name"].S}」 たっせい！" + (g > 0 || x > 0 || it != null ? $"\nごほうび: {ReqRw(r)}" : ""));
            foreach (var t in lv) { AU.SE("lvup"); await Message(t); }
        }
        // クエスト (engine.js の questMenu と おなじ): すすめている ものを 上に。えらぶと せつめい
        async Task QuestMenu()
        {
            for (;;)
            {
                var Q = st["quests"].IsArr ? st["quests"].Items.OrderBy(q => q["done"].B ? 1 : 0).ToList() : new List<JV>();
                if (Q.Count == 0) { await Message("まだ クエストを うけていない。"); return; }
                string QS(JV q) { var r = q["rq"].S != "" ? RQ(q["rq"].S) : null; if (r == null) return q["done"].B ? "たっせい" : "すすめている"; return st["reqs"][r["id"].S]["s"].S == "done" ? "ほうこくずみ" : ReqHave(r) >= ReqNeed(r) ? "ほうこく できる" : ReqProg(r); }
                int i = await Choose(Q.Select(q => new CI { t = (q["done"].B ? "✓ " : st["navi"].S == q["n"].S && NaviDest(q) != null ? "📍" : "・") + q["n"].S, r = QS(q) }).ToList(), new CO { x = 12, y = 30, w = 216, title = "クエスト" });
                if (i < 0) return;
                var qq = Q[i]; var dd = NaviDest(qq); bool on = st["navi"].S == qq["n"].S;
                if (dd == null) { await Message($"「{qq["n"].S}」\n{(qq["d"].S != "" ? qq["d"].S : qq["done"].B ? "たっせいした！" : "")}"); continue; }
                var w = ShowMsg($"「{qq["n"].S}」\n{qq["d"].S}", "", true, null); int j = await Choose(Items(on ? "ナビを やめる" : "📍 ナビする", "もどる"), new CO { alignR = true, x = W - 8, up = true, y = H - 58 }); RmUI(w);
                if (j == 0) { st["navi"] = on ? "" : qq["n"].S; AU.SE("ok"); }
            }
        }
        // テストの べんり画面 (Unity の エディタで あそぶ ときだけ。F9 で ひらく / engine.js の debugMenu と おなじ)
        bool dbgThru, dbgNoEnc, dbgGod, dbgWin, dbgRun, dbgWalk2, dbgShowEv; Action dbgAfter; string dbgSnap;
        void OpenDebug()
        {
            if (!Application.isEditor || mode != "map" || busy || UI.Count > 0 || waiters.Count > 0) return;
            Guard(DebugJob());
        }
        async Task DebugJob() { busy = true; dbgAfter = null; try { await DebugMenu(); } finally { busy = false; } var f = dbgAfter; dbgAfter = null; f?.Invoke(); }
        static string OnOff(bool b) => b ? "ON" : "OFF";
        CO DBox(string title, int sel = 0, int w = 210) => new CO { title = title, x = 12, y = 30, w = w, rows = 9, sel = sel };
        async Task WarpTo(JV mm, int x, int y)
        {
            UI.Clear(); await FadeTo(1, 200); LoadMap(mm["id"].S, x, y, st["dir"].I);
            if (!Pass(x, y, null)) { bool found = false; for (int r = 1; r < Math.Max(mm["w"].I, mm["h"].I) && !found; r++) for (int yy = y - r; yy <= y + r && !found; yy++) for (int xx = x - r; xx <= x + r; xx++) if (Pass(xx, yy, null)) { pl.x = xx; pl.y = yy; found = true; break; } }
            st["map"] = mm["id"].S; st["x"] = pl.x; st["y"] = pl.y; await FadeTo(0, 200);
        }
        async Task<bool> DbgWarp()
        {
            int i = await Choose(P["maps"].Items.Select(x => new CI { t = x["name"].S }).ToList(), DBox("どの マップへ？")); if (i < 0) return false;
            var mm = P["maps"][i]; var L = new List<(string t, int x, int y)> { ("まんなか", mm["w"].I / 2, mm["h"].I / 2) };
            if (mm["id"].S == P["start"]["map"].S) L.Insert(0, ("🚩 スタート地点", P["start"]["x"].I, P["start"]["y"].I));
            foreach (var e in mm["events"].Items) L.Add(($"{e["name"].Or("イベント")} ({e["x"].I},{e["y"].I})", e["x"].I, e["y"].I + 1));
            int j = await Choose(L.Select(q => new CI { t = q.t }).ToList(), DBox($"{mm["name"].S} の どこへ？", 0, W - 24)); if (j < 0) return false;
            await WarpTo(mm, L[j].x, L[j].y); return true;
        }
        async Task<bool> DbgMove()
        {
            int s = 0;
            for (; ; )
            {
                int k = await Choose(Items("ほかの マップ・場所へ", $"かべ すりぬけ: {OnOff(dbgThru)}", $"歩く はやさ 2ばい: {OnOff(dbgWalk2)}", $"イベントの 場所を 光らせる: {OnOff(dbgShowEv)}", "イベントを うごかす"), DBox("いどう・マップ", s)); if (k < 0) return false; s = k;
                if (k == 0 && await DbgWarp()) return true;
                if (k == 1) dbgThru = !dbgThru; if (k == 2) dbgWalk2 = !dbgWalk2; if (k == 3) dbgShowEv = !dbgShowEv;
                if (k == 4)
                {
                    var L = evs.Where(e => e.pg != null && !e.gone && e.pg["cmds"].Count > 0).ToList(); if (L.Count == 0) { AU.SE("buzz"); continue; }
                    int j = await Choose(L.Select(e => new CI { t = e.ev["name"].Or("イベント"), r = e.ev["mev"].B ? "🎬" : $"{e.x},{e.y}" }).ToList(), DBox("どの イベントを うごかす？", 0, W - 24)); if (j < 0) continue;
                    var ev = L[j]; dbgAfter = () => RunEv(ev, false); return true;
                }
            }
        }
        async Task<bool> DbgBattle()
        {
            int s = 0;
            for (; ; )
            {
                int k = await Choose(Items("敵と たたかう", $"敵が でない: {OnOff(dbgNoEnc)}", $"負けない (HPが 0に ならない): {OnOff(dbgGod)}", $"すぐ かつ (敵を ぜんぶ たおす): {OnOff(dbgWin)}", $"ぜったい にげられる: {OnOff(dbgRun)}"), DBox("戦闘", s, 240)); if (k < 0) return false; s = k;
                if (k == 0)
                {
                    var EL = P["enemies"].Items.ToList(); if (EL.Count == 0) { AU.SE("buzz"); continue; }
                    int j = await Choose(EL.Select(e => new CI { t = e["name"].S, r = e["big"].B ? "ボス" : "" }).ToList(), DBox("どの 敵と たたかう？", 0, W - 24)); if (j < 0) continue;
                    var e0 = EL[j]; int nn = e0["big"].B ? 0 : await Choose(Items("1たい", "2たい", "3たい"), new CO { title = "なんたい？", x = W - 100, y = 60, w = 86 }); if (nn < 0) continue;
                    var ids = Enumerable.Repeat(e0["id"].S, nn + 1).ToList(); bool boss = e0["big"].B;
                    dbgAfter = () => Guard(DbgFight(ids, boss)); return true;
                }
                if (k == 1) dbgNoEnc = !dbgNoEnc; if (k == 2) dbgGod = !dbgGod; if (k == 3) dbgWin = !dbgWin; if (k == 4) dbgRun = !dbgRun;
            }
        }
        async Task DbgFight(List<string> ids, bool boss) { busy = true; await Battle(ids, new BO { esc = true, boss = boss, bg = map["bbg"].S }); busy = false; }
        async Task DbgParty()
        {
            int s = 0;
            for (; ; )
            {
                int k = await Choose(Items("ぜんいん 全回復", "ぜんいん レベル +5", "仲間を いれかえる", "お金 +1000", "アイテムを ぜんぶ +10"), DBox("なかま・もちもの", s)); if (k < 0) return; s = k;
                if (k == 0) { foreach (var m in Party.Concat(Res)) { var t2 = StatOf(m); m["hp"] = t2.hp; m["mp"] = t2.mp; } AU.SE("heal"); }
                if (k == 1) { foreach (var m in Party) { var a = StatOf(m); m["lv"] = Math.Min(99, m["lv"].I + 5); m["exp"] = Math.Max(m["exp"].I, ExpFor(m["lv"].I, m)); var b = StatOf(m); m["hp"] = m["hp"].I + b.hp - a.hp; m["mp"] = m["mp"].I + b.mp - a.mp; } AU.SE("lvup"); }
                if (k == 2)
                {
                    int s2 = 0;
                    for (; ; )
                    {
                        var AL = P["actors"].Items.ToList();
                        int j = await Choose(AL.Select(a => new CI { t = a["name"].S, r = Party.Any(m => m["a"].S == a["id"].S) ? "✓ なかま" : "" }).ToList(), DBox("Aで くわえる / はずす", s2, W - 24)); if (j < 0) break; s2 = j;
                        var aid = AL[j]["id"].S; int pi = -1; for (int q = 0; q < Party.Count; q++) if (Party[q]["a"].S == aid) pi = q;
                        if (pi >= 0) { if (Party.Count <= 1) { AU.SE("buzz"); continue; } st["party"].RemoveAt(pi); AU.SE("cancel"); }
                        else
                        {
                            if (Party.Count >= PMax) { AU.SE("buzz"); continue; }
                            int ri = -1; for (int q = 0; q < Res.Count; q++) if (Res[q]["a"].S == aid) ri = q;
                            if (ri >= 0) { var r = Res[ri]; st["reserve"].RemoveAt(ri); st["party"].Add(r); } else { var nm = NewMember(aid, 0); if (nm != null) st["party"].Add(nm); }
                            AU.SE("ok");
                        }
                    }
                }
                if (k == 3) { st["gold"] = st["gold"].I + 1000; AU.SE("item"); }
                if (k == 4) { foreach (var it in P["items"].Items) st["items"][it["id"].S] = st["items"][it["id"].S].I + 10; AU.SE("item"); }
            }
        }
        async Task DbgFlags()
        {
            int s = 0;
            for (; ; )
            {
                int k = await Choose(Items("スイッチ", "変数", "いまの じょうたいを 見る"), DBox("スイッチ・変数", s)); if (k < 0) return; s = k;
                if (k == 0) { int s0 = 0; for (; ; ) { var SL = Enumerable.Range(1, GameData.SwN(P)).Select(j => new CI { t = $"{j}: {(P["swNames"][j.ToString()].S != "" ? P["swNames"][j.ToString()].S : "スイッチ" + j)}", r = st["sw"][j.ToString()].B ? "ON" : "OFF" }).ToList(); int i = await Choose(SL, new CO { title = "スイッチ (Aで きりかえ)", x = 12, y = 30, w = W - 24, rows = 9, sel = s0 }); if (i < 0) break; s0 = i; st["sw"][(i + 1).ToString()] = !st["sw"][(i + 1).ToString()].B; AU.SE("ok"); Refresh(); } }
                if (k == 1)
                {
                    int s0 = 0;
                    for (; ; )
                    {
                        var VL = Enumerable.Range(1, GameData.VarN(P)).Select(j => new CI { t = $"{j}: {(P["varNames"][j.ToString()].S != "" ? P["varNames"][j.ToString()].S : "変数" + j)}", r = st["v"][j.ToString()].I.ToString() }).ToList();
                        int i = await Choose(VL, new CO { title = "変数", x = 12, y = 30, w = W - 24, rows = 9, sel = s0 }); if (i < 0) break; s0 = i; string vk = (i + 1).ToString(); int s1 = 0;
                        for (; ; ) { int d = await Choose(Items("+1", "-1", "+10", "-10", "0に する"), new CO { title = $"変数{i + 1} = {st["v"][vk].I}", x = W - 110, y = 60, w = 96, sel = s1 }); if (d < 0) break; s1 = d; st["v"][vk] = d == 4 ? 0 : st["v"][vk].I + new[] { 1, -1, 10, -10 }[d]; AU.SE("ok"); Refresh(); }
                    }
                }
                if (k == 2)
                {
                    var L = new List<CI>();
                    foreach (var n in st["sw"].Pairs.Select(q0 => q0.Key).ToList()) if (st["sw"][n].B) L.Add(new CI { t = $"🔘 {n}: {(P["swNames"][n].S != "" ? P["swNames"][n].S : "スイッチ" + n)}", r = "ON" });
                    foreach (var n in st["v"].Pairs.Select(q0 => q0.Key).ToList()) if (st["v"][n].I != 0) L.Add(new CI { t = $"🔢 {n}: {(P["varNames"][n].S != "" ? P["varNames"][n].S : "変数" + n)}", r = st["v"][n].I.ToString() });
                    foreach (var n in st["self"].Pairs.Select(q0 => q0.Key).ToList()) if (st["self"][n].B)
                    {
                        var q = n.Split(':'); var mm = P["maps"].Items.FirstOrDefault(x => x["id"].S == q[0]); var ev = mm == null ? null : mm["events"].Items.Concat(mm["mevs"].Items).FirstOrDefault(x => q.Length > 1 && x["id"].S == q[1]);
                        L.Add(new CI { t = $"🔑 {(mm != null ? mm["name"].S : "?")} {(ev != null ? ev["name"].Or("イベント") : "?")}", r = q.Length > 2 ? q[2] : "A" });
                    }
                    if (L.Count == 0) L.Add(new CI { t = "ON の ものは ありません" });
                    await Choose(L, new CO { title = $"いまの じょうたい ({L.Count})", x = 12, y = 30, w = W - 24, rows = 9 });
                }
            }
        }
        async Task<bool> DbgSave()
        {
            for (; ; )
            {
                int k = await Choose(new List<CI> { new CI { t = "いまの じょうたいを おぼえる", r = dbgSnap != null ? "✓" : "" }, new CI { t = "おぼえた ところから やりなおす" } }, DBox("テストセーブ", 0, 240)); if (k < 0) return false;
                if (k == 0) { st["map"] = map["id"].S; st["x"] = pl.x; st["y"] = pl.y; st["dir"] = pl.dir; dbgSnap = st.ToJson(); AU.SE("save"); await Message("いまの じょうたいを おぼえました。"); }
                if (k == 1) { if (dbgSnap == null) { AU.SE("buzz"); continue; } st = JV.Parse(dbgSnap); UI.Clear(); await FadeTo(1, 200); LoadMap(st["map"].S, st["x"].I, st["y"].I, st["dir"].I); await FadeTo(0, 200); return true; }
            }
        }
        async Task DebugMenu()
        {
            AU.SE("ok"); int sel = 0;
            for (; ; )
            {
                int k = await Choose(Items("🗺 いどう・マップ", "⚔ 戦闘", "🧑 なかま・もちもの", "🔍 スイッチ・変数", "💾 テストセーブ"), DBox("テストの べんり画面", sel)); if (k < 0) return; sel = k;
                bool close = false;
                if (k == 0) close = await DbgMove(); if (k == 1) close = await DbgBattle(); if (k == 2) await DbgParty(); if (k == 3) await DbgFlags(); if (k == 4) close = await DbgSave();
                if (close) return;
            }
        }
        // 戦闘だけの テスト (エディタの 敵から)
        void BtSetup(int lv)
        {
            st = NewGame();
            var bp = P["btParty"].Items.Where(q => A(q["a"].S) != null).Take(PMax).ToList();   // 自由に くんだ パーティ (Web版と おなじ)
            if (bp.Count > 0) { var l = JV.Arr(); foreach (var q in bp) { var m = NewMember(q["a"].S, Math.Max(1, Math.Min(99, q["lv"].I > 0 ? q["lv"].I : 1))); if (q["eq"].IsArr) { var S = SlotsM(m); var eq = JV.Arr(); for (int i = 0; i < S.Count; i++) { string id = i < q["eq"].Count ? q["eq"].Items[i].S : ""; eq.Add(!string.IsNullOrEmpty(id) && IT(id) != null ? id : ""); } m["eq"] = eq; } l.Add(m); } st["party"] = l; }
            else if (lv > 0) foreach (var m in Party) { m["lv"] = Math.Max(1, Math.Min(99, lv)); m["exp"] = ExpFor(m["lv"].I, m); }
        }
        int lastTurns;
        // 戦闘バランスの しらべ: おなじ くみあわせで n回 自動で たたかう (Web版 simTest と おなじ)
        async Task SimTest(List<string> ids, bool boss, int lv, int n, string tac)
        {
            n = Math.Max(1, Math.Min(500, n)); int win = 0, lose = 0, draw = 0, done = 0; var hp = new List<double>(); var wt = new List<int>(); var down = new List<int>();
            LoadMap(P["start"]["map"].S, P["start"]["x"].I, P["start"]["y"].I, 0); mode = "map"; busy = true;
            for (; ; )
            {
                win = lose = draw = done = 0; hp.Clear(); wt.Clear(); down.Clear();
                if (AU != null) AU.mute = true;
                try
                {
                    for (int i = 0; i < n && alive; i++)
                    {
                        BtSetup(lv);
                        foreach (var m in Party) { var t2 = StatOf(m); m["hp"] = t2.hp; m["mp"] = t2.mp; m["ail"] = JV.Null; m["tac"] = tac != "" ? tac : IsAuto(m) ? m["tac"].S : "balance"; }
                        if (P["btItems"].IsObj) { var its = JV.Obj(); foreach (var kv in P["btItems"].Pairs) if (IT(kv.Key) != null && kv.Value.I > 0) its[kv.Key] = kv.Value.I; st["items"] = its; }
                        SIM = true; string r; try { r = await Battle(ids, new BO { esc = false, noJoin = true, boss = boss, bg = map["bbg"].S }); } finally { SIM = false; }
                        UI.Clear(); mode = "map";
                        double mx = Math.Max(1, Party.Sum(m => StatOf(m).hp)), now = Party.Sum(m => Math.Max(0, m["hp"].I));
                        done++; if (r == "win") { win++; hp.Add(now / mx); wt.Add(lastTurns); } else if (r == "lose") lose++; else draw++;
                        down.Add(Party.Count(m => m["hp"].I <= 0));
                        if (i % 10 == 9) { B = null; simInfo = $"しらべて います… {done}/{n}"; await Sleep(1); }
                    }
                }
                finally { if (AU != null) AU.mute = false; simInfo = null; }
                double w = (double)win / Math.Max(1, done), ah = hp.Count > 0 ? hp.Average() : 0, at = wt.Count > 0 ? wt.Average() : 0;
                string vd = w < 0.3 ? "😱 とても むずかしい — レベルを あげるか、敵を よわく しよう" : w < 0.65 ? "😣 むずかしい — ボス なら ちょうど いいかも" : w < 0.95 ? "🙂 ちょうど いい — はらはら する 戦い" : ah > 0.75 && at <= 2.5 ? "😪 かんたん すぎる — ざこ なら OK。ボスなら もっと つよく" : "😊 かんたん — ざこ には ちょうど いい";
                string Pc(int k) => Math.Round(100.0 * k / Math.Max(1, done)) + "%";
                await Message($"📊 {done}回 たたかった けっか\nかち {Pc(win)}・まけ {Pc(lose)}・ひきわけ {Pc(draw)}\nかつまで へいきん {at:0.#}ターン・のこり HP {Math.Round(ah * 100)}%・たおれた 人 へいきん {(down.Count > 0 ? down.Average() : 0):0.#}\n{vd}");
                int k2 = await Choose(Items("もういちど しらべる", "おわる"), new CO { x = W / 2 - 80, y = H / 2 - 30, w = 160 });
                if (k2 != 0) { busy = false; battleOnly = false; await Message("しらべ おわり。▶ を おして とめてね。"); return; }
            }
        }
        string simInfo;
        async Task BattleTest(List<string> ids, bool boss, int lv)
        {
            BtSetup(lv);
            LoadMap(P["start"]["map"].S, P["start"]["x"].I, P["start"]["y"].I, 0); mode = "map"; busy = true;
            for (; ; )
            {
                foreach (var m in Party) { var t2 = StatOf(m); m["hp"] = t2.hp; m["mp"] = t2.mp; }
                if (P["btItems"].IsObj) { var its = JV.Obj(); foreach (var kv in P["btItems"].Pairs) if (IT(kv.Key) != null && kv.Value.I > 0) its[kv.Key] = kv.Value.I; st["items"] = its; }   // もちもの (たびに もどる)
                var r = await Battle(ids, new BO { noRetry = true, esc = true, boss = boss, bg = map["bbg"].S }); mode = "map"; busy = true; UI.Clear();
                int k = await Choose(Items("もういちど たたかう", "テストを おわる"), new CO { title = r == "win" ? "🏆 かった！" : r == "lose" ? "💀 まけた…" : "🏃 にげた", x = W / 2 - 80, y = H / 2 - 30, w = 160 });
                if (k != 0) { busy = false; battleOnly = false; await Message("テストおわり。▶ を おして とめてね。"); return; }
            }
        }
        async Task Menu()
        {
            int msel = 0; busy = true; AU.SE("ok"); var pw = PartyWin(false); var gw = GoldWin(); UI.Add(pw); UI.Add(gw);
            try
            {
                for (;;)
                {
                    var MFull = new[] { "m_item", "m_skill", "m_equip", "m_status", "m_order", "m_tac", "m_quest", "m_rec", "m_opt", "m_heal", "m_save", "m_title" };
                    var MKeys = MFull.Take(8).Concat(new[] { "m_map", "m_play" }).Concat(MFull.Skip(8)).Where(mq => !(mq == "m_opt" && P["noOpt"].B) && !(mq == "m_heal" && P["noHealAll"].B) && !(mq == "m_map" && P["noMapView"].B) && !(mq == "m_play" && P["noStats"].B)).ToArray(); var ML = MKeys.Select(CN).ToArray();
                    int chN = P["noChest"].B ? -1 : ChestLeft(); UIEl chU = null;
                    if (chN > 0) { string chS = $"🎁 このマップの 宝箱 のこり {chN}"; float chW = Mw(chS, 9) + 14; chU = new UIEl { draw = () => { Gfx.Box(W - chW - 4, H - 66, chW, 16); Tx(chS, W - 11, H - 62, "#ffffff", 9, 2); } }; UI.Add(chU); }
                    // 2れつの メニュー (たて長に ならない ように)。お金の まどは メニューの 下に ずらす
                    float mW = Math.Min(W - 8, Math.Max(132, CW(ML, 18) * 2)); int mRows = (ML.Length + 1) / 2; goldY = mW > W - 92 ? 4 + mRows * (H > H0 ? 15 : 12) + 10 + 4 : 4;
                    int k0r = await Choose(Items(ML), new CO { x = 4, y = 4, w = mW, cols = 2, rows = mRows, compact = true, sel = Math.Min(msel, ML.Length - 1) }); if (chU != null) RmUI(chU); goldY = 4; if (k0r >= 0) msel = k0r;
                    if (k0r >= 0 && MKeys[k0r] == "m_map") { await MapView(); continue; }
                    if (k0r >= 0 && MKeys[k0r] == "m_play") { await PlayRec(); continue; }
                    int k0 = k0r < 0 ? -1 : Array.IndexOf(MFull, MKeys[k0r]);
                    if (k0 < 0) break;
                    if (k0 == 4) { await OrderMenu(); continue; }
                    if (k0 == 5) { await TacMenu(); continue; }
                    if (k0 == 6) { await QuestMenu(); continue; }
                    if (k0 == 7) { await RecMenu(); if (warpFlag) { warpFlag = false; break; } continue; }
                    if (k0 == 8) { await OptMenu(); continue; }
                    if (k0 == 9) { await HealAll(); continue; }
                    int k = k0 > 9 ? k0 - 6 : k0;
                    if (k == 0)
                    {
                        int isel = P["noSort"].B ? 0 : 1; int srtR = P["noSort"].B ? 0 : 1;
                        for (;;)
                        {
                            var L0 = ItemList(); if (L0.Count == 0) { await Message("どうぐを もっていない。"); break; }
                            int so = Math.Max(0, Array.FindIndex(ISORT, q => q.k == (st["isort"].S != "" ? st["isort"].S : "get")));
                            var L = new List<CI>(); if (srtR == 1) L.Add(new CI { t = "⇅ ならびかえ", r = ISORT[so].n }); L.AddRange(L0);
                            int i = await Choose(L, new CO { x = 4, y = 4, w = 170, rows = 7, resv = 74, sel = Math.Min(isel, L.Count - 1), panelB = (q, pb) => { if (q >= srtR && q < L.Count) ItInfo(IT(L[q].id), 4, pb, Math.Min(W - 8, 236), true); } }); if (i < 0) break;
                            isel = i; if (srtR == 1 && i == 0) { st["isort"] = ISORT[(so + 1) % ISORT.Length].k; continue; }
                            await UseItem(L[i].id); if (warpFlag) break;
                        }
                        SeeAll(); if (warpFlag) { warpFlag = false; break; }
                    }
                    if (k == 1)
                    {
                        int mi = await PickMember("だれの わざ？"); if (mi < 0) continue;
                        var m = Party[mi]; var L = SkillsOf(m); int lc = SpCands(m).Count > 0 ? 1 : 0; if (L.Count == 0 && lc == 0) { await Message("つかえる わざが ない。"); continue; }
                        var FK = new[] { "heal", "healall", "revive", "mpheal", "cure" };
                        var CL = new List<CI>(); if (lc == 1) CL.Add(new CI { t = "📘 わざを おぼえる", r = SpOf(m) + "SP", h = "スキルポイントで あたらしい わざを おぼえる" });
                        CL.AddRange(L.Select(s => new CI { ic = s["icon"].S, t = s["name"].S, r = MpCost(m, s) + "MP", dis = !FK.Contains(s["kind"].S) || !CanUse(m, s) || m["hp"].I <= 0 }));
                        int j = await Choose(CL, new CO { x = 4, y = 4, w = 170, help = true, resv = 74, panelB = (q, pb) => { int si = q - lc; if (si >= 0 && si < L.Count) SkInfo(m, L[si], 4, pb, Math.Min(W - 8, 236), true); } });
                        if (j < 0) continue; if (lc == 1 && j == 0) { await LearnMenu(m); continue; } var sk = L[j - lc]; string kd = sk["kind"].S;
                        int tg = kd == "healall" || sk["allP"].B ? 0 : sk["self"].B ? mi : await PickMember($"{sk["name"].S}を だれに？", kd != "revive"); if (tg < 0) continue;
                        m["mp"] = m["mp"].I - MpCost(m, sk); if (sk["hpc"].I > 0) m["hp"] = Math.Max(1, m["hp"].I - sk["hpc"].I);
                        foreach (var x in kd == "healall" ? Party.Where(p => p["hp"].I > 0).ToList() : sk["allP"].B ? Party.Where(p => kd == "revive" ? p["hp"].I <= 0 : p["hp"].I > 0).ToList() : new List<JV> { Party[tg] })
                        {
                            var xs = StatOf(x); int v = SkVal(sk, m, x);
                            if (kd == "revive") { if (x["hp"].I <= 0) x["hp"] = Math.Max(1, (int)Round(xs.hp * sk["power"].Or(50) / 100)); }
                            else if (kd == "mpheal") x["mp"] = Math.Min(xs.mp, x["mp"].I + v);
                            else if (kd == "cure") { }
                            else x["hp"] = Math.Min(xs.hp, x["hp"].I + v);
                        }
                        AU.SE("heal"); await Message($"{StatOf(m).name}は {sk["name"].S}を となえた！");
                    }
                    if (k == 2)
                    {
                        int mi = await PickMember("だれの そうび？"); if (mi < 0) continue; var m = Party[mi];
                        for (;;)
                        {
                            var S = SlotsM(m); var E = EqOf(m); var s = StatOf(m);
                            var SLs = S.Select((x, i) => new CI { t = x.n != "" ? x.n : "?", r = IT(E[i].S) != null ? IT(E[i].S)["name"].S : "なし" }).ToList(); if (!P["noBest"].B) SLs.Add(new CI { t = "⭐ さいきょう そうび", h = "能力が いちばん 高く なる ように 自動で そうびする" });
                            int sl = await Choose(SLs, new CO { x = 4, y = 24, w = 170, title = s.name + $" {TM("atk")}{s.atk} {TM("def")}{s.def}", rows = Math.Min(9, S.Count + 1), help = true });
                            if (sl < 0) break;
                            if (sl == S.Count) { int n = BestEquip(m); AU.SE(n > 0 ? "item" : "buzz"); await Message(n > 0 ? $"{s.name}は いちばん つよい そうびに かえた！" : "いまの そうびが いちばん つよい。"); continue; }
                            string kind = S[sl].t;
                            var L = new List<CI> { new CI { id = "", t = "はずす" } };
                            foreach (var ci in ItemList(it => SlotFits(m, kind, it))) { if (!GameData.CanEquip(CatsOf(m), m["a"].S, IT(ci.id))) { ci.dis = true; ci.h = $"{s.name}は そうびできない" + (ci.h != null && ci.h != "" ? "  " + ci.h : ""); } L.Add(ci); }
                            var cur = IT(E[sl].S); if (cur != null && cur["curse"].B) { AU.SE("buzz"); await Message($"{cur["name"].S}は のろわれていて はずせない！"); continue; }
                            float ew = Math.Min(170, W - 96); int s0i = Math.Max(0, L.FindIndex(q => q.id != "" && q.id == E[sl].S));
                            int j = await Choose(L, new CO { x = 4, y = 24, w = ew, help = true, sel = s0i, panel = (q, px) => { if (q >= 0 && q < L.Count) EqPanel(m, sl, L[q].id, px, 24, W - px - 4, L[q].dis); } }); if (j < 0) continue;
                            if (E[sl].S != "") st["items"][E[sl].S] = st["items"][E[sl].S].I + 1;
                            E[sl] = L[j].id; if (L[j].id != "") st["items"][L[j].id] = st["items"][L[j].id].I - 1;
                            var ni = IT(L[j].id); if (ni != null && ni["curse"].B) { AU.SE("buzz"); await Message($"{s.name}は {ni["name"].S}に のろわれてしまった！"); } else AU.SE("item");
                        }
                    }
                    if (k == 3)
                    {
                        int mi = await PickMember("だれの つよさ？"); if (mi < 0) continue;
                        var m = Party[mi]; var s = StatOf(m); int nx = ExpFor(m["lv"].I + 1, m) - m["exp"].I;
                        var u = new UIEl();
                        u.draw = () =>
                        {
                            Gfx.Box(20, 14, W - 40, H - 66);
                            var fi = s.mon != null ? G.Enemy(s.mon) : G.Face(s.face != "" ? s.face : (s.spr.StartsWith("pc:") ? s.spr : ""), 0);
                            if (fi != null) { Gfx.Img(fi, 28, 18, 26, 26, 1, false); Gfx.Frame(28, 18, 26, 26, WHITE, 1); }
                            else G.DrawSprite(s.spr, 33, 23, 0, Mathf.FloorToInt(t * 2));
                            Tx(s.name, 60, 26, "#ffe680", 11); Tx($"{TM("lv")} {m["lv"].I}", 140, 26);
                            var rl = new List<(string, string)> { (TM("hp"), $"{m["hp"].I} / {s.hp}"), (TM("mp"), $"{m["mp"].I} / {s.mp}"), (TM("atk"), s.atk.ToString()), (TM("def"), s.def.ToString()), (TM("mat"), s.mat.ToString()), (TM("mdf"), s.mdf.ToString()), (TM("spd"), s.spd.ToString()) };
                            var S2 = SlotsM(m); var E2 = EqOf(m); for (int q = 0; q < S2.Count; q++) { var gi = IT(E2[q].S); rl.Add((S2[q].n != "" ? S2[q].n : "?", gi != null ? gi["name"].S : "なし")); }
                            var cl0 = ClsOf(m); if (cl0 != null) rl.Add(("職業", cl0["name"].S)); if (SpAny()) rl.Add(("SP", SpOf(m).ToString()));
                            foreach (var ps in PassOf(m)) rl.Add(("パッシブ", ps["name"].S)); rl.Add(($"つぎの{TM("lv")}まで", nx.ToString())); var rows = rl.ToArray();
                            float lh = Math.Min(8.8f, (H - 66 - 34f) / rows.Length); int fs = lh < 8 ? 7 : 9;
                            for (int i = 0; i < rows.Length; i++) { Tx(rows[i].Item1, 30, 44 + i * lh, "#a8b0d8", fs); Tx(rows[i].Item2, W - 30, 44 + i * lh, "#ffffff", fs, 2); }
                        };
                        UI.Add(u); for (;;) { var kk = await Key(); if (kk == "a" || kk == "b") break; } RmUI(u); AU.SE("cancel");
                    }
                    if (k == 4) await SaveMenu();
                    if (k == 5)
                    {
                        if (await AskYN("タイトルに もどりますか？")) { RmUI(pw); RmUI(gw); busy = false; await Title(); return; }
                    }
                }
            }
            finally { RmUI(pw); RmUI(gw); }
            busy = false; AutoCheck();
        }

        /* ---------- お店・宿屋 ---------- */
        async Task Shop(List<string> ids)
        {
            var gw = GoldWin(); UI.Add(gw);
            try
            {
                await Message("いらっしゃい！ なんの ごようですか？");
                for (;;)
                {
                    var SLs = new List<string> { "かう", "うる" }; if (!P["noJunk"].B) SLs.Add("いらないものを うる"); SLs.Add("やめる");
                    int k = await Choose(Items(SLs.ToArray()), new CO { x = 4, y = 4 }); if (k < 0 || k == SLs.Count - 1) break;
                    if (k == 2) { await SellJunk(); continue; }
                    if (k == 0)
                    {
                        for (;;)
                        {
                            var L = ids.Select(IT).Where(x => x != null).Select(it => new CI { id = it["id"].S, ic = it["icon"].S, t = it["name"].S, r = it["price"].I + TM("gold"), h = it["desc"].S + (st["items"][it["id"].S].I > 0 ? $"(もっている:{st["items"][it["id"].S].I})" : "") }).ToList();
                            bool hasEq = L.Any(q => Party.Any(m => EqCmp(m, IT(q.id)) != null));
                            float lw = hasEq ? Math.Min(200, Math.Min(W - 92, Math.Max(120, L.Max(q => Mw(q.t, 10) + Mw(q.r, 10) + 16 + 26 + (string.IsNullOrEmpty(q.ic) ? 0 : 13))))) : 200;
                            int i = await Choose(L, new CO { x = 4, y = 28, w = lw, help = true, title = "なにを かいますか？", panel = hasEq ? (j, px) => { if (j >= 0 && j < L.Count) ShopPanel(IT(L[j].id), px, 28, W - px - 4); } : (Action<int, float>)null }); if (i < 0) break;
                            var it2 = IT(L[i].id); int price = it2["price"].I;
                            if (st["gold"].I < price) { AU.SE("buzz"); await Message("お金が たりないようです。"); continue; }
                            int mxB = Math.Max(1, Math.Min(99 - st["items"][it2["id"].S].I, price > 0 ? st["gold"].I / price : 99));
                            int nb = P["noBulk"].B || mxB <= 1 ? (await AskYN($"{it2["name"].S}は {price}ゴールドです。かいますか？") ? 1 : 0) : await AskNum($"{it2["name"].S}を いくつ かいますか？", mxB, price, "ごうけい"); if (nb <= 0) continue;
                            st["gold"] = st["gold"].I - price * nb; st["items"][it2["id"].S] = st["items"][it2["id"].S].I + nb; AU.SE("item"); await Message("まいど ありがとう！");
                        }
                    }
                    if (k == 1)
                    {
                        for (;;)
                        {
                            var L = ItemList(it => it["kind"].S != "key"); foreach (var x in L) x.r = (IT(x.id)["price"].I / 2) + TM("gold");
                            if (L.Count == 0) { await Message("うれるものを もっていないようです。"); break; }
                            int i = await Choose(L, new CO { x = 4, y = 28, w = 200, resv = 74, title = "なにを うりますか？", panelB = (q, pb) => { if (q >= 0 && q < L.Count) ItInfo(IT(L[q].id), 4, pb, Math.Min(W - 8, 236), true); } }); if (i < 0) break;
                            var it2 = IT(L[i].id); int pr = it2["price"].I / 2;
                            int mxS = st["items"][it2["id"].S].I;
                            int nSell = P["noBulk"].B || mxS <= 1 ? (await AskYN($"{it2["name"].S}なら {pr}ゴールドで かいとります。") ? 1 : 0) : await AskNum($"{it2["name"].S}を いくつ うりますか？", mxS, pr, "うりね"); if (nSell <= 0) continue;
                            st["items"][it2["id"].S] = st["items"][it2["id"].S].I - nSell; st["gold"] = st["gold"].I + pr * nSell; AU.SE("item");
                        }
                    }
                }
                await Message("また どうぞ！");
            }
            finally { RmUI(gw); }
        }
        async Task Inn(int price)
        {
            var gw = GoldWin(); UI.Add(gw);
            try
            {
                if (!await AskYN($"たびの やどやへ ようこそ。ひとばん {price}ゴールドです。とまりますか？")) { await Message("また どうぞ。"); return; }
                if (st["gold"].I < price) { AU.SE("buzz"); await Message("お金が たりないようです…"); return; }
                st["gold"] = st["gold"].I - price; await FadeTo(1, 500); AU.SE("inn");
                foreach (var m in Party.Concat(Res).ToList()) { var s = StatOf(m); m["hp"] = s.hp; m["mp"] = s.mp; }
                await Sleep(1600); await FadeTo(0, 500); await Message("おはようございます。いってらっしゃい！");
            }
            finally { RmUI(gw); }
        }
    }
}
