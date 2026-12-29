// RPGスタジオ for Unity — エディタ: 入力の部品とコマンドの一覧
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace RPGAtelier.Tools
{
    public partial class AtelierWindow
    {
        // ---------- 小さな部品 ----------
        static string NameOf(JV list, string id) { foreach (var x in list.Items) if (x["id"].S == id) return x["name"].S; return "(なし)"; }

        /// <summary>[値, 名前] の リストから えらぶ</summary>
        // エフェクトの 見本: うごく 絵 (Web の fxPrevDraw と おなじ)。えらびなおすと 音つきで もう いちど、▶ でも ならせる。atk = ぶきの こうげき
        static readonly Dictionary<string, Texture2D> fxPrev = new Dictionary<string, Texture2D>();
        object fxOwner; string fxLast; double fxT0;
        Texture2D FxTex(string key)
        {
            if (!fxPrev.TryGetValue(key, out var t))
            {
                var f = System.IO.Path.Combine(GameData.CharsRoot, "fx_" + key + ".png"); t = null;
                if (System.IO.File.Exists(f)) { t = new Texture2D(2, 2); t.LoadImage(System.IO.File.ReadAllBytes(f)); }
                fxPrev[key] = t;
            }
            return t;
        }
        static List<(string n, double at)> FxSEList(string k, bool atk)
        {
            var L = new List<(string n, double at)>(); if (k == "none") return L; var x = (k ?? "").Replace("x:", "");
            if (RpgEngine.FXT.TryGetValue(x, out var t))
            {
                if (t.scene) foreach (var fr in t.shots ?? new[] { 0 }) L.Add((t.se, fr / (double)t.fps)); else L.Add(("throw", 0));
                L.Add(("hit", t.hit / (double)t.fps)); return L;
            }
            if (atk) { L.Add((RpgEngine.AtkSE(k == "" ? "slash" : k) ?? "swing", 0)); L.Add(("hit", 0.2)); return L; }
            L.Add((k == "" ? "magic" : RpgEngine.FxSE(k), 0)); return L;
        }
        void FxPreview(string key, bool atk = false, object owner = null)
        {
            key = key ?? ""; double now = EditorApplication.timeSinceStartup;
            if (!ReferenceEquals(owner, fxOwner)) { fxOwner = owner; fxLast = key; fxT0 = now; }
            else if (key != fxLast) { fxLast = key; fxT0 = now; BgmPreview.PlaySE(FxSEList(key, atk)); }
            var row = EditorGUILayout.GetControlRect(false, 76); var r = new Rect(row.x + EditorGUIUtility.labelWidth, row.y + 2, 72, 72);
            EditorGUI.DrawRect(r, new Color(0.11f, 0.14f, 0.25f));
            if (GUI.Button(new Rect(r.xMax + 8, r.y + 24, 60, 24), "▶ 試聴")) { fxT0 = now; BgmPreview.PlaySE(FxSEList(key, atk)); }
            string k = key == "" && atk ? "slash" : key, x = k.Replace("x:", ""); float z = 72 / 120f, TY = 50, BY = 118;
            RpgEngine.FXT.TryGetValue(x, out var ft); var tex = FxTex(RpgEngine.FxFile(x));
            if (tex == null) { GUI.Label(r, k == "" ? "自動" : k == "none" ? "なし" : "ドット", new GUIStyle(EditorStyles.centeredGreyMiniLabel) { alignment = TextAnchor.MiddleCenter }); return; }
            double len = ft != null ? ft.n / (double)ft.fps + (ft.scene ? 0 : 0.4) : tex.width != tex.height ? 1.0 : 0.9, ms = (now - fxT0) % (len + 0.3) * 1000;
            void Cell(Texture2D tx, int fr, int cols, float dx, float dy, float d)
            {
                float cw = 1f / cols, chh = (float)tx.width / cols / tx.height; int rows = Mathf.RoundToInt(1 / chh); if (fr / cols >= rows) return;
                var dr = new Rect(r.x + dx * z, r.y + dy * z, d * z, d * z); var cl = Rect.MinMaxRect(Mathf.Max(dr.xMin, r.xMin), Mathf.Max(dr.yMin, r.yMin), Mathf.Min(dr.xMax, r.xMax), Mathf.Min(dr.yMax, r.yMax)); if (cl.width <= 0 || cl.height <= 0) return;
                var uv = new Rect((fr % cols) * cw, 1 - (fr / cols + 1) * chh, cw, chh);
                var uv2 = new Rect(uv.x + (cl.xMin - dr.xMin) / dr.width * uv.width, uv.y + (dr.yMax - cl.yMax) / dr.height * uv.height, cl.width / dr.width * uv.width, cl.height / dr.height * uv.height);
                GUI.DrawTextureWithTexCoords(cl, tx, uv2);
            }
            if (ft != null)
            {
                int i = (int)(ms / 1000 * ft.fps);
                if (ft.scene) { if (i < ft.n) { float s = Mathf.Clamp((BY - TY) / (540f - ft.iy), 0.15f, 0.5f); Cell(tex, i, 8, 60 + (ft.box[0] - 480) * s, TY + (ft.box[1] - ft.iy) * s, ft.box[2] * s); } }
                else
                {
                    double hm = ft.hit * 1000.0 / ft.fps; var hi = FxTex("hit3");
                    if (hi != null && ms >= hm && ms < hm + 600) Cell(hi, (int)((ms - hm) / 600 * 16), 4, 40, TY - 20, 40);
                    if (i < ft.n && ft.path != null)
                    {
                        int np = ft.path.Length / 2, pi = Math.Min(i, np - 1), hj = Math.Min(ft.hit, np - 1); float d = ft.sz * 0.22f, px = ft.path[pi * 2], py = ft.path[pi * 2 + 1], phy = ft.path[hj * 2 + 1];
                        Cell(tex, i, 8, 60 + (px - 480) * 0.11f - d / 2, BY - (540 - py) / Math.Max(1, 540 - phy) * (BY - TY) - d / 2, d);
                    }
                }
            }
            else { bool wd = tex.width != tex.height; int nf = wd ? 48 : 16, fr = (int)(ms / (wd ? 1000 : 900) * nf); if (fr < nf) Cell(tex, fr, wd ? 8 : 4, 18, TY - 38, 84); }
            Repaint();
        }
        void PopupJV(string label, JV o, string k, IList<(JV v, string n)> opts)
        {
            string cur = o[k].S; int idx = -1;
            for (int i = 0; i < opts.Count; i++) if (opts[i].v.S == cur) { idx = i; break; }
            var names = opts.Select(x => x.n).ToArray();
            if (idx < 0) { names = names.Concat(new[] { cur == "" ? "(選択してください)" : "? " + cur }).ToArray(); idx = names.Length - 1; }
            int ni = label != null ? EditorGUILayout.Popup(label, idx, names) : EditorGUILayout.Popup(idx, names);
            if (ni != idx && ni < opts.Count) Set(o, k, opts[ni].v.Clone());
        }
        static List<(JV v, string n)> Pairs(JV arr) => arr.Items.Select(x => (x[0], x[1].S)).ToList();
        List<(JV v, string n)> IdList(string key, string none = null)
        {
            var r = new List<(JV, string)>(); if (none != null) r.Add(("", none));
            foreach (var x in P[key].Items) r.Add((x["id"], x["name"].S)); return r;
        }
        List<(JV v, string n)> VarList(string none = "(なし)")
        {
            var r = new List<(JV, string)> { (0, none) };
            int n = System.Math.Max(50, GameData.VarN(P)); for (int i = 1; i <= n; i++) r.Add((i, $"{i}: {P["varNames"][i.ToString()].Or("変数" + i)}")); return r;
        }
        // あたらしい スイッチ: 名前の ない いちばん 小さい ばんごう (なければ 1つ ふやす)。名前は 設定タブで かえられる
        int NewSwitch()
        {
            int n = 1, max = GameData.SwN(P); while (n <= max && P["swNames"][n.ToString()].S != "") n++;
            if (n > max) P["swN"] = n; if (!P["swNames"].IsObj) P["swNames"] = JV.Obj(); P["swNames"][n.ToString()] = "スイッチ" + n + " (新規)"; dirty = true;
            ShowNotification(new GUIContent($"スイッチ {n} を作成しました (名前は設定タブで)")); return n;
        }
        int NewVar()
        {
            if (!P["varNames"].IsObj) P["varNames"] = JV.Obj();
            int n = 1, max = GameData.VarN(P); while (n <= max && P["varNames"][n.ToString()].S != "") n++;
            if (n > max) P["varN"] = n; P["varNames"][n.ToString()] = "変数" + n + " (新規)"; dirty = true;
            ShowNotification(new GUIContent($"変数 {n} を作成しました")); return n;
        }
        /// <summary>スイッチ・変数の 名前を その場で かえる 欄</summary>
        void NameEdit(string tbl, int n)
        {
            if (!P[tbl].IsObj) P[tbl] = JV.Obj(); var k = n.ToString(); string cur = P[tbl][k].S;
            EditorGUI.indentLevel++; var nv = EditorGUILayout.DelayedTextField("✏️ 名前", cur); EditorGUI.indentLevel--;
            if (nv != cur) Do(() => { if (nv.Trim() == "") P[tbl].Remove(k); else P[tbl][k] = nv.Trim(); });
        }
        /// <summary>スイッチの えらぶ欄 (「＋ あたらしい スイッチ」を えらぶと つくる。下で 名前も かえられる)</summary>
        void SwPopup(string label, JV o, string k, string none = "(なし)") { if (o[k].I == -1) o[k] = NewSwitch(); PopupJV(label, o, k, SwList(none)); if (o[k].I > 0) NameEdit("swNames", o[k].I); }
        List<(JV v, string n)> SwList(string none = "(なし)")
        {
            var r = new List<(JV, string)> { (0, none) };
            int n = Math.Max(50, GameData.SwN(P)); for (int i = 1; i <= n; i++) r.Add((i, $"{i}: {P["swNames"][i.ToString()].Or("スイッチ" + i)}"));
            r.Add((-1, "＋ 新しいスイッチを作成")); return r;
        }
        void IntF(string label, JV o, string k, int min = int.MinValue, int max = int.MaxValue)
        {
            int cur = o[k].I, nv = Mathf.Clamp(EditorGUILayout.IntField(label, cur), min, max);
            if (nv != cur || o[k].IsNull) { if (nv != cur) Set(o, k, nv); }
        }
        // からっぽ に できる 数の 欄 (魔力・魔力防御: からで こうげき・ぼうぎょと おなじ)
        void OptIntF(string label, JV o, string k)
        {
            string cur = o[k].IsNull ? "" : o[k].S, nv = EditorGUILayout.TextField(label, cur).Trim();
            if (nv == cur) return; if (nv == "") Do(() => { o.Remove(k); dirty = true; }); else if (int.TryParse(nv, out var n)) Set(o, k, Mathf.Clamp(n, 0, 9999));
        }
        void TextF(string label, JV o, string k, bool area = false)
        {
            string cur = o[k].S, nv;
            if (area) { EditorGUILayout.LabelField(label); nv = EditorGUILayout.TextArea(cur, new GUIStyle(EditorStyles.textArea) { wordWrap = true }, GUILayout.MinHeight(52)); }
            else nv = EditorGUILayout.TextField(label, cur);
            if (nv != cur) Set(o, k, nv);
        }
        void BoolF(string label, JV o, string k) { bool cur = o[k].B, nv = EditorGUILayout.Toggle(label, cur); if (nv != cur) Set(o, k, nv); }
        /// <summary>id の リスト (敵・アイテム・わざ)</summary>
        void MultiF(string label, JV o, string k, string listKey, int max = 99)
        {
            if (!o[k].IsArr) Set(o, k, JV.Arr());
            EditorGUILayout.LabelField(label);
            var arr = o[k];
            for (int i = 0; i < arr.Count; i++)
            {
                EditorGUILayout.BeginHorizontal(); GUILayout.Space(16);
                EditorGUILayout.LabelField("・" + NameOf(P[listKey], arr[i].S));
                int ii = i; if (GUILayout.Button("✕", GUILayout.Width(24))) Do(() => arr.RemoveAt(ii));
                EditorGUILayout.EndHorizontal();
            }
            if (arr.Count < max)
            {
                EditorGUILayout.BeginHorizontal(); GUILayout.Space(16);
                var opts = new[] { "＋ 追加" }.Concat(P[listKey].Items.Select(x => x["name"].S)).ToArray();
                int sel = EditorGUILayout.Popup(0, opts);
                if (sel > 0) { var id = P[listKey][sel - 1]["id"]; Do(() => { if (!o[k].IsArr) o[k] = JV.Arr(); o[k].Add(id.Clone()); }); }
                EditorGUILayout.EndHorizontal();
            }
        }

        // ---------- 絵の小窓 ----------
        void SpritePreview(string spr, float size)
        {
            var r = GUILayoutUtility.GetRect(size, size, GUILayout.Width(size), GUILayout.Height(size));
            EditorGUI.DrawRect(r, new Color(0.15f, 0.15f, 0.18f));
            DrawSpriteIn(r, spr, 0);
        }
        void DrawSpriteIn(Rect r, string spr, int dir)
        {
            if (string.IsNullOrEmpty(spr) || spr == "none" || G == null) return;
            if (spr.StartsWith("pc:"))
            {
                var t = G.PC(spr.Substring(3)); if (t == null) return; float k = Mathf.Min(r.width / 96f, r.height / 128f);
                var rr = new Rect(r.x + (r.width - 96 * k) / 2, r.y + (r.height - 128 * k) / 2, 96 * k, 128 * k);
                GUI.DrawTextureWithTexCoords(rr, t, new Rect(96f / 288, 1 - (dir + 1) * 128f / 512, 96f / 288, 128f / 512));
                return;
            }
            var s = G.Sprite(spr); if (s != null) GUI.DrawTextureWithTexCoords(r, s, new Rect(0, 1 - (dir + 1) * 16f / 64, 0.5f, 16f / 64));
        }
        void FacePreview(string face, int ex, float size)
        {
            var r = GUILayoutUtility.GetRect(size, size, GUILayout.Width(size), GUILayout.Height(size));
            EditorGUI.DrawRect(r, new Color(0.15f, 0.15f, 0.18f));
            var t = G.Face(face, ex); if (t != null) GUI.DrawTexture(r, t, ScaleMode.ScaleToFit);
        }
        /// <summary>アイテム・わざの アイコン (128こ から 絵で えらぶ)</summary>
        void IconField(JV o)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PrefixLabel("アイコン");
            var r = GUILayoutUtility.GetRect(32, 32, GUILayout.Width(32), GUILayout.Height(32));
            EditorGUI.DrawRect(r, new Color(0.15f, 0.15f, 0.18f));
            var t = G.Icon(o["icon"].S); if (t != null) GUI.DrawTexture(r, t, ScaleMode.ScaleToFit);
            string nm = "なし"; foreach (var (k, n) in GameData.ICONS) if (k == o["icon"].S) nm = n;
            if (GUILayout.Button(nm + " (選択)", GUILayout.Height(32)))
            {
                var g = G; var items = new List<PickWindow.Item> { new PickWindow.Item { label = "なし", value = "" } };
                foreach (var (k, n) in GameData.ICONS) { var kk = k; items.Add(new PickWindow.Item { label = n, value = kk, tex = () => g.Icon(kk) }); }
                PickWindow.Open("アイコンを選択", items, o["icon"].S, v => Set(o, "icon", v), null, 64);
            }
            EditorGUILayout.EndHorizontal();
        }
        /// <summary>敵の 見た目を 絵で えらぶ (モンスターの イラスト / ドット絵)</summary>
        void OpenArtPicker(JV e)
        {
            var g = G; var items = new List<PickWindow.Item>();
            foreach (var x in L("mons").Items) { var nm = x[0].S; items.Add(new PickWindow.Item { label = x[1].S, value = "pc:" + nm, group = "モンスター (イラスト)", tex = () => g.PC(nm + "_b") }); }
            for (int i = 0; i < EnemyArt.Keys.Length; i++) { var k = EnemyArt.Keys[i]; var tmp = JV.Obj(); tmp["art"] = k; tmp["col"] = e["col"].Or("#4ab0e0"); items.Add(new PickWindow.Item { label = EnemyArt.Names[i], value = k, group = "ドット絵 (色を変更できる)", tex = () => g.Enemy(tmp) }); }
            PickWindow.Open("敵のグラフィック", items, e["art"].S, v => Set(e, "art", v), null, 88);
        }
        static string ArtName(string art)
        {
            if (art.StartsWith("pc:")) { foreach (var x in L("mons").Items) if ("pc:" + x[0].S == art) return x[1].S; return art; }
            int i = Array.IndexOf(EnemyArt.Keys, art); return i >= 0 ? EnemyArt.Names[i] : art;
        }
        /// <summary>まだ いない モンスターを 敵の リストに 足す (わざは ある ものだけ)</summary>
        int AddMonEnemies()
        {
            int n = 0; var list = P["enemies"];
            foreach (var m in L("monEnemies").Items)
            {
                var art = "pc:" + m[0].S; if (list.Items.Any(e => e["art"].S == art)) continue;
                var o = JV.Obj(); o["id"] = "e" + Uid(); o["name"] = m[1].S; o["art"] = art; o["col"] = "#4ab0e0";
                string[] ks = { "hp", "mp", "atk", "def", "spd", "exp", "gold" }; for (int i = 0; i < ks.Length; i++) o[ks[i]] = m[2 + i].I;
                o["drop"] = ""; o["rate"] = 0; var sk = JV.Arr(); foreach (var s in m[9].Items) if (P["skills"].Items.Any(x => x["id"].S == s.S)) sk.Add(s.S); o["skills"] = sk;
                o["lv"] = 1; o["gr"] = "normal"; if (m[10].I == 1) o["big"] = true; o["jr"] = m[10].I == 1 ? 0 : m[7].I <= 10 ? 20 : m[7].I <= 30 ? 12 : m[7].I <= 70 ? 6 : 3;
                var ma = L("monAil")[m[0].S]; if (ma.IsArr) { o["ail"] = ma[0].S; o["ailP"] = ma[1].I; }
                var me = L("monEl")[m[0].S]; if (me.IsArr) { if (me[0].S != "") o["weak"] = me[0].S; if (me[1].S != "") o["res"] = me[1].S; }
                list.Add(o); n++;
            }
            return n;
        }
        static string SprName(string spr)
        {
            if (string.IsNullOrEmpty(spr) || spr == "none") return "なし (透明)";
            if (spr.StartsWith("pc:") && spr.IndexOf('#') > 0) { var nm0 = SprName(spr.Substring(0, spr.IndexOf('#'))); int.TryParse(spr.Substring(spr.IndexOf('#') + 1), out var ei); var en = L("ex"); return ei > 0 && ei < en.Count ? nm0 + " (" + en[ei].S + ")" : nm0; }
            foreach (var g in new[] { "chars", "objs" }) foreach (var x in L(g).Items) if (x[0].S == spr) return x[1].S;
            if (spr.StartsWith("pc:")) foreach (var g in new[] { "pcChars", "pcFace", "mons" }) foreach (var x in L(g).Items) if ("pc:" + x[0].S == spr) return x[1].S;
            return spr;
        }
        void SpriteField(string label, JV o, string k)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PrefixLabel(label);
            SpritePreview(o[k].S, 40);
            if (GUILayout.Button(SprName(o[k].S) + " ▾", GUILayout.Height(22))) OpenSpritePicker(o, k);
            EditorGUILayout.EndHorizontal();
        }
        void OpenSpritePicker(JV o, string k)
        {
            var g = G; var items = new List<PickWindow.Item>();
            var pcUV = new Rect(96f / 288, 1 - 128f / 512, 96f / 288, 128f / 512); var dotUV = new Rect(0, 1 - 16f / 64, 0.5f, 16f / 64);
            items.Add(new PickWindow.Item { label = "なし (透明)", value = "none", group = "" });
            foreach (var key in P["images"].Pairs.Select(p => p.Key).Where(x => x.StartsWith("s"))) { var v = "img:" + key; items.Add(new PickWindow.Item { label = key, value = v, group = "オリジナル画像", tex = () => g.Sprite(v), uv = dotUV }); }
            foreach (var x in L("pcChars").Items) { var nm = x[0].S; if (nm == "officeladyu") continue; items.Add(new PickWindow.Item { label = x[1].S, value = "pc:" + nm, group = "イラストのキャラ", tex = () => g.PC(nm), uv = pcUV }); }
            foreach (var x in L("monw").Items) { var nm = x[0].S; items.Add(new PickWindow.Item { label = x[1].S, value = "pc:" + nm, group = "モンスター", tex = () => g.PC(nm), uv = pcUV }); }
            foreach (var x in L("chars").Items) { var v = x[0].S; items.Add(new PickWindow.Item { label = x[1].S, value = v, group = "ドットのキャラ", tex = () => g.Sprite(v), uv = dotUV }); }
            foreach (var x in L("objs").Items) { var v = x[0].S; items.Add(new PickWindow.Item { label = x[1].S, value = v, group = "オブジェクト", tex = () => g.Sprite(v), uv = dotUV }); }
            PickWindow.Open("グラフィックを選択", items, o[k].S, v => Set(o, k, v),
                new List<(string, Action)> { ("＋ 写真から作成…", () => Do(() => { var key = AddImage("s"); if (key != null) o[k] = "img:" + key; })) }, 72);
        }
        /// <summary>顔 (auto: "" = 自動 を出す)</summary>
        void FaceField(string label, JV o, string k, bool auto, int ex = 0)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PrefixLabel(label);
            FacePreview(o[k].S, ex, 48);
            string cur = o[k].S, nm = cur == "" ? (auto ? "(自動)" : "(なし)") : cur == "-" ? "(なし)" : cur.StartsWith("pc:") ? SprName(cur) : "オリジナル画像 " + cur;
            if (GUILayout.Button(nm + " ▾", GUILayout.Height(22))) OpenFacePicker(o, k, auto);
            EditorGUILayout.EndHorizontal();
        }
        void OpenFacePicker(JV o, string k, bool auto)
        {
            string cur = o[k].S; var g = G;
            var items = new List<PickWindow.Item>();
            if (auto) { items.Add(new PickWindow.Item { label = "(自動)", value = "", group = "" }); items.Add(new PickWindow.Item { label = "(なし)", value = "-", group = "" }); }
            else items.Add(new PickWindow.Item { label = "(なし)", value = "", group = "" });
            foreach (var key in P["images"].Pairs.Select(p => p.Key).Where(s => s.StartsWith("f"))) { var kk = key; items.Add(new PickWindow.Item { label = key, value = key, group = "オリジナル画像", tex = () => g.Face(kk, 0) }); }
            foreach (var gname in new[] { "pcChars", "pcFace" }) foreach (var x in L(gname).Items) { var v = "pc:" + x[0].S; if (x[0].S == "officeladyu") continue; items.Add(new PickWindow.Item { label = x[1].S, value = v, group = "イラストのキャラ", tex = () => g.Face(v, 0) }); }
            // 会話の 顔: イラストの キャラを えらぶと、表情の 絵が 出て そこから えらべる (Web版と おなじ)
            void PickEx(string v)
            {
                // 服を えらべる キャラは、服ごとに 表情を ならべる (値は "キャラ|表情")
                var names = L("ex").Items.Select(x => x.S).ToList(); var key = v.Substring(3);
                var vks = key == "officelady" ? new[] { "officelady", "officeladyu" } : new[] { key };
                var ex = new List<PickWindow.Item>();
                foreach (var vk in vks) { var vv = "pc:" + vk; foreach (var i in Enumerable.Range(0, names.Count).Where(i => i == 0 || g.PC(vk + "_e" + i) != null)) { int ii = i; ex.Add(new PickWindow.Item { label = names[ii], value = vk + "|" + ii, group = SprName(vv) + " の表情", tex = () => g.Face(vv, ii) }); } }
                if (ex.Count <= 1) { Set(o, k, v); return; }
                if (auto) PickWindow.Open("表情を選択", ex, o[k].S.StartsWith("pc:") ? o[k].S.Substring(3) + "|" + o["ex"].I : key + "|0", e => Do(() => { var q = e.Split('|'); o[k] = "pc:" + q[0]; o["ex"] = int.Parse(q[1]); dirty = true; }));
                else PickWindow.Open("表情を選択", ex, key + "|0", e => Do(() => { var q = e.Split('|'); int ei = int.Parse(q[1]); o[k] = ei > 0 ? "pc:" + q[0] + "#" + ei : "pc:" + q[0]; dirty = true; }));
            }
            PickWindow.Open("顔を選択", items, cur, v => { if (v.StartsWith("pc:")) PickEx(v); else Set(o, k, v); },
                new List<(string, Action)> { ("＋ 画像ファイルから追加…", () => Do(() => { var key = AddImage("f"); if (key != null) o[k] = key; })) });
        }
        /// <summary>表情を 顔の絵で えらぶ</summary>
        void ExField(string label, JV c, string k)
        {
            string face = c["face"].S; var names = L("ex").Items.Select(x => x.S).ToList();
            if (!face.StartsWith("pc:")) { PopupJV(label, c, k, names.Select((x, i) => ((JV)i, x)).ToList()); return; }
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PrefixLabel(label);
            EditorGUILayout.BeginVertical();
            const float sz = 44; int cols = 4;
            // 絵の ない 表情は だささない
            var idx = Enumerable.Range(0, names.Count).Where(i => i == 0 || G.PC(face.Substring(3) + "_e" + i) != null).ToList();
            for (int row = 0; row * cols < idx.Count; row++)
            {
                EditorGUILayout.BeginHorizontal();
                for (int j = row * cols; j < Math.Min(idx.Count, row * cols + cols); j++)
                {
                    int i = idx[j];
                    var r = GUILayoutUtility.GetRect(sz + 6, sz + 16, GUILayout.Width(sz + 6), GUILayout.Height(sz + 16));
                    bool on = c[k].I == i;
                    if (Event.current.type == EventType.Repaint)
                    {
                        EditorGUI.DrawRect(r, on ? new Color(0.24f, 0.4f, 0.7f) : new Color(0.17f, 0.17f, 0.2f));
                        var t = G.Face(face, i); if (t != null) GUI.DrawTexture(new Rect(r.x + 3, r.y + 2, sz, sz), t, ScaleMode.ScaleToFit);
                        GUI.Label(new Rect(r.x, r.y + sz + 1, r.width, 14), names[i], new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.MiddleCenter });
                    }
                    if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition)) { int ii = i; Set(c, k, ii); Event.current.Use(); }
                }
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();
        }
        void ImageField(string label, JV o, string k, string prefix)
        {
            EditorGUILayout.BeginHorizontal();
            var keys = new List<(JV, string)> { ("", "(なし)") };
            foreach (var kv in P["images"].Pairs) keys.Add((kv.Key, kv.Key));
            PopupJV(label, o, k, keys);
            if (GUILayout.Button("追加…", GUILayout.Width(56))) Do(() => { var key = AddImage(prefix); if (key != null) o[k] = key; });
            EditorGUILayout.EndHorizontal();
            var t = G.Image(o[k].S); if (t != null) { var r = GUILayoutUtility.GetRect(120, 80, GUILayout.Width(120), GUILayout.Height(80)); GUI.DrawTexture(r, t, ScaleMode.ScaleToFit); }
        }

        // ---------- コマンド ----------
        JV selCmd;
        static readonly Regex WHEN_EQ = new Regex(@"^c\.(\w+)\s*(===|!==)\s*'([^']*)'$");
        static bool When(string w, JV c)
        {
            if (string.IsNullOrEmpty(w)) return true;
            foreach (var raw in w.Split(new[] { "||" }, StringSplitOptions.None))
            {
                // && で つないだ 条件は ぜんぶ みたす とき だけ
                bool all = true;
                foreach (var t0 in raw.Split(new[] { "&&" }, StringSplitOptions.None))
                {
                    var term = t0.Trim();
                    if (term.StartsWith("!c.")) { if (c[term.Substring(3)].B) all = false; continue; }
                    var m = WHEN_EQ.Match(term);
                    if (!m.Success) { if (term.StartsWith("c.") && !term.Contains(" ") && !c[term.Substring(2)].B) all = false; continue; }
                    bool eq = c[m.Groups[1].Value].S == m.Groups[3].Value;
                    if (!(m.Groups[2].Value == "===" ? eq : !eq)) all = false;
                }
                if (all) return true;
            }
            return false;
        }
        List<string> BrLabels(JV c)
        {
            switch (c["c"].S)
            {
                case "choice": return c["opts"].Items.Select(o => $"「{o.S}」のとき").ToList();
                case "if": return new List<string> { "条件を満たすとき", "それ以外のとき" };
                case "loop": return new List<string> { "くり返す内容" };
            }
            return new List<string>();
        }
        string Summary(JV c, JV spec)
        {
            string k = c["c"].S;
            if (k == "msg") return (c["name"].B ? c["name"].S + "「" : "「") + Short(c["text"].S, 26) + "」";
            if (k == "choice") return "[" + string.Join(" / ", c["opts"].Items.Select(x => x.S)) + "]";
            if (k == "move") return $"{NameOf(P["maps"], c["map"].S)} ({c["x"].I}, {c["y"].I})";
            if (k == "battle") return string.Join("・", c["en"].Items.Select(x => NameOf(P["enemies"], x.S))) + (c["boss"].B ? " (ボス)" : "");
            if (k == "shop") return string.Join("・", c["items"].Items.Select(x => NameOf(P["items"], x.S)));
            if (k == "route") return string.Concat(c["steps"].Items.Select(s => L("rstep").Items.FirstOrDefault(r => r[0].S == s.S)?[1].S ?? "?"));
            var parts = new List<string>();
            foreach (var f in spec["f"].Items)
            {
                if (!When(f["when"].S, c)) continue; var v = c[f["k"].S]; string t = f["t"].S, s;
                switch (t)
                {
                    case "item": s = NameOf(P["items"], v.S); break;
                    case "actor": s = v.S == "" ? "全員" : NameOf(P["actors"], v.S); break;
                    case "member": s = v.S.StartsWith("@") ? NameOf(P["enemies"], v.S.Substring(1)) : NameOf(P["actors"], v.S); break;
                    case "var": s = "変数" + v.I + (P["varNames"][v.S].B ? ":" + P["varNames"][v.S].S : ""); break;
                    case "sw": s = "スイッチ" + v.I + (P["swNames"][v.S].B ? ":" + P["swNames"][v.S].S : ""); break;
                    case "bool": s = v.B ? "✓" + Short(f["l"].S, 8) : null; break;
                    case "sel": case "fxsel": case "bbgsel": case "bgmsel":
                        s = v.S; if (f["opts"].IsArr) foreach (var o in f["opts"].Items) if (o[0].S == v.S) s = o[1].S;
                        if (k == "common") s = NameOf(P["commons"], v.S);
                        if (f["opts"].S == "DYN" && f["k"].S == "a") s = v.S == "" ? "全員" : NameOf(P["actors"], v.S);
                        if (f["opts"].S == "DYN" && f["k"].S == "cls") s = v.S == "" ? "職業なし" : NameOf(P["classes"], v.S); break;
                    case "area": case "text": s = Short(v.S, 20); break;
                    default: s = v.IsArr || v.IsObj ? null : v.S; break;
                }
                if (!string.IsNullOrEmpty(s)) parts.Add(s);
            }
            return string.Join("  ", parts);
        }
        static string Short(string s, int n) { s = (s ?? "").Replace("\n", " "); return s.Length > n ? s.Substring(0, n) + "…" : s; }

        static GUIStyle rowStyle, rowSel, brStyle;
        static void Styles()
        {
            if (rowStyle != null) return;
            rowStyle = new GUIStyle(EditorStyles.helpBox) { alignment = TextAnchor.MiddleLeft, fontSize = 12, richText = false, padding = new RectOffset(6, 6, 3, 3), wordWrap = false };
            rowSel = new GUIStyle(rowStyle); rowSel.normal.background = Solid(new Color(0.24f, 0.4f, 0.7f, 0.85f)); rowSel.normal.textColor = Color.white;
            brStyle = new GUIStyle(EditorStyles.miniBoldLabel); brStyle.normal.textColor = new Color(0.95f, 0.8f, 0.4f);
        }
        static Texture2D Solid(Color c) { var t = new Texture2D(1, 1); t.SetPixel(0, 0, c); t.Apply(); t.hideFlags = HideFlags.HideAndDontSave; return t; }

        /// <summary>コマンドの 一覧 (中の 分かれ道も)</summary>
        void CmdList(JV list, int depth, JV mapForRoute)
        {
            Styles();
            for (int i = 0; i < list.Count; i++)
            {
                var c = list[i]; var spec = Defs["cmds"][c["c"].S]; if (spec.IsNull) continue;
                bool sel = ReferenceEquals(selCmd, c); int ii = i;
                EditorGUILayout.BeginHorizontal(); GUILayout.Space(depth * 16);
                if (GUILayout.Button($"{spec["i"].S} {spec["n"].S}   {Summary(c, spec)}", sel ? rowSel : rowStyle, GUILayout.MinWidth(120))) Do(() => selCmd = sel ? null : c);
                if (GUILayout.Button("↑", GUILayout.Width(22)) && i > 0) Do(() => { var t = list[ii - 1]; list[ii - 1] = list[ii]; list[ii] = t; });
                if (GUILayout.Button("↓", GUILayout.Width(22)) && i < list.Count - 1) Do(() => { var t = list[ii + 1]; list[ii + 1] = list[ii]; list[ii] = t; });
                if (GUILayout.Button("⧉", GUILayout.Width(22))) Do(() => list.Items.Insert(ii + 1, c.Clone()));
                if (GUILayout.Button("✕", GUILayout.Width(22))) Do(() => { list.RemoveAt(ii); if (ReferenceEquals(selCmd, c)) selCmd = null; });
                EditorGUILayout.EndHorizontal();
                if (sel)
                {
                    EditorGUILayout.BeginHorizontal(); GUILayout.Space(depth * 16 + 12);
                    EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                    CmdFields(c, spec, mapForRoute);
                    if (spec["note"].B) EditorGUILayout.HelpBox(spec["note"].S, MessageType.None);
                    EditorGUILayout.EndVertical(); EditorGUILayout.EndHorizontal();
                }
                if (spec["br"].B)
                {
                    var labels = BrLabels(c);
                    if (!c["br"].IsArr || c["br"].Count < labels.Count) { Do(() => { if (!c["br"].IsArr) c["br"] = JV.Arr(); while (c["br"].Count < labels.Count) c["br"].Add(JV.Arr()); }); continue; }
                    for (int j = 0; j < labels.Count; j++)
                    {
                        EditorGUILayout.BeginHorizontal(); GUILayout.Space(depth * 16 + 8); GUILayout.Label("▸ " + labels[j], brStyle); EditorGUILayout.EndHorizontal();
                        CmdList(c["br"][j], depth + 1, mapForRoute);
                    }
                    EditorGUILayout.BeginHorizontal(); GUILayout.Space(depth * 16 + 8); GUILayout.Label("◂ ここまで", brStyle); EditorGUILayout.EndHorizontal();
                }
            }
            EditorGUILayout.BeginHorizontal(); GUILayout.Space(depth * 16);
            if (GUILayout.Button(depth > 0 ? "＋ ここにコマンドを追加" : "＋ コマンドを追加", EditorStyles.miniButton, GUILayout.Width(150))) CmdMenu(list);
            EditorGUILayout.EndHorizontal();
        }
        /// <summary>移動ルートの 入力 (ボタンで 1歩ずつ 足す)</summary>
        void RouteField(string l, JV c, string k)
        {
            if (!c[k].IsArr) { Set(c, k, JV.Arr()); return; }
            var arr = c[k];
            EditorGUILayout.LabelField(l, string.Concat(arr.Items.Select(s => L("rstep").Items.FirstOrDefault(r => r[0].S == s.S)?[1].S ?? "?")), EditorStyles.wordWrappedLabel);
            int n = 0; EditorGUILayout.BeginHorizontal();
            foreach (var r in L("rstep").Items)
            {
                var code = r[0].S;
                if (GUILayout.Button(new GUIContent(r[1].S, r[2].S), GUILayout.Width(34))) Do(() => arr.Add(code));
                if (++n % 6 == 0) { EditorGUILayout.EndHorizontal(); EditorGUILayout.BeginHorizontal(); }
            }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("1つ削除", GUILayout.Width(80)) && arr.Count > 0) Do(() => arr.RemoveAt(arr.Count - 1));
            if (GUILayout.Button("すべて消去", GUILayout.Width(80))) Do(() => c[k] = JV.Arr());
            EditorGUILayout.EndHorizontal();
        }
        void CmdMenu(JV list)
        {
            var m = new GenericMenu();
            foreach (var g in Defs["groups"].Items)
                foreach (var k in g[1].Items)
                {
                    var spec = Defs["cmds"][k.S]; if (spec.IsNull) continue; var key = k.S;
                    m.AddItem(new GUIContent($"{g[0].S}/{spec["i"].S} {spec["n"].S}"), false, () => Do(() => { var c = NewCmd(key); list.Add(c); selCmd = c; }));
                }
            m.ShowAsContext();
        }
        JV NewCmd(string key)
        {
            var c = JV.Obj(); c["c"] = key;
            foreach (var kv in Defs["cmds"][key]["d"].Pairs) c[kv.Key] = kv.Value.Clone();
            FixIds(c); return c;
        }
        // サンプルの id が このゲームに ないときは 先頭のものに かえる
        void FixIds(JV c)
        {
            string First(string list) => P[list].Count > 0 ? P[list][0]["id"].S : "";
            bool Has(string list, string id) => P[list].Items.Any(x => x["id"].S == id);
            switch (c["c"].S)
            {
                case "item": if (!Has("items", c["id"].S)) c["id"] = First("items"); break;
                case "join": case "leave": if (c["a"].B && !Has("actors", c["a"].S)) c["a"] = First("actors"); break;
                case "move": if (!Has("maps", c["map"].S)) c["map"] = CurMap != null ? CurMap["id"].S : First("maps"); break;
                case "common": if (!Has("commons", c["id"].S)) c["id"] = First("commons"); break;
                case "battle": c["en"] = JV.Arr(c["en"].Items.Where(x => Has("enemies", x.S)).Select(x => x.Clone())); if (c["en"].Count == 0 && P["enemies"].Count > 0) c["en"].Add(First("enemies")); break;
                case "shop": c["items"] = JV.Arr(c["items"].Items.Where(x => Has("items", x.S)).Select(x => x.Clone())); break;
            }
            foreach (var b in c["br"].Items) foreach (var x in b.Items) FixIds(x);
        }

        void CmdFields(JV c, JV spec, JV mapForRoute)
        {
            foreach (var f in spec["f"].Items)
            {
                if (!When(f["when"].S, c)) continue;
                string k = f["k"].S, t = f["t"].S, l = f["l"].S;
                switch (t)
                {
                    case "text": TextF(l, c, k); break;
                    case "area":
                        TextF(l, c, k, true);
                        if (f["ic"].I == 1 && GUILayout.Button("🖼 アイコンを挿入 (末尾に追加)", GUILayout.Width(220)))
                        {
                            var g = G; var cc = c; var kk = k; var items = new List<PickWindow.Item>();
                            foreach (var (ik, n) in GameData.ICONS) { var ik2 = ik; items.Add(new PickWindow.Item { label = n, value = ik2, tex = () => g.Icon(ik2) }); }
                            PickWindow.Open("アイコンを挿入", items, "", v => { if (!string.IsNullOrEmpty(v)) Set(cc, kk, cc[kk].S + "{アイコン:" + v + "}"); }, null, 64);
                        }
                        break;
                    case "num": IntF(l, c, k, f["min"].IsNull ? int.MinValue : f["min"].I, f["max"].IsNull ? int.MaxValue : f["max"].I); break;
                    case "bool": BoolF(l, c, k); break;
                    case "var": PopupJV(l, c, k, VarList()); break;
                    case "sw": SwPopup(l, c, k, ("(選択)")); break;
                    case "item": PopupJV(l, c, k, IdList("items")); break;
                    case "actor": PopupJV(l, c, k, IdList("actors", "(未選択)")); break;
                    case "member":
                        {
                            var ml = IdList("actors"); foreach (var e in P["enemies"].Items) ml.Add(("@" + e["id"].S, "モンスター: " + (e["jn"].S != "" ? e["jn"].S : e["name"].S)));
                            PopupJV(l, c, k, ml); break;
                        }
                    case "enemies": MultiF(l, c, k, "enemies", 6); break;
                    case "itemsM": MultiF(l, c, k, "items"); break;
                    case "itemn": ItemNField(l, c, k, "", 10, 999); break;
                    case "checks":
                        if (k == "rs") ChecksF(l, c, k, P["reqs"].Items.Select(r => (r["id"].S, r["name"].S)).ToList(), "「データ」→「📜 依頼」で依頼を作成すると選択できます");
                        if (k == "ids") ChecksF(l, c, k, P["recipes"].Items.Select(r => (r["id"].S, r["name"].S != "" ? r["name"].S : NameOf(P["items"], r["out"].S))).ToList(), "「データ」→「合成」でレシピを作成すると選択できます");
                        break;
                    case "msgFace": FaceField(l, c, k, true, c["ex"].I); break;
                    case "face": FaceField(l, c, k, false); break;
                    case "spr": SpriteField(l, c, k); break;
                    case "skillsM": MultiF(l, c, k, "skills"); break;
                    case "hdr": EditorGUILayout.Space(4); EditorGUILayout.LabelField(l, EditorStyles.boldLabel); break;
                    case "msgEx":
                        if (c["face"].S.StartsWith("pc:") || c["face"].S == "") ExField(l, c, k);
                        break;
                    case "pic": ImageField(l, c, k, "p"); break;
                    case "sel":
                        if (f["opts"].S == "DYN")
                        {
                            if (k == "id") PopupJV(l, c, k, IdList("commons"));
                            else if (k == "a") { var o0 = new List<(JV, string)> { ("", "全員") }; foreach (var a0 in P["actors"].Items) o0.Add((a0["id"].S, a0["name"].S)); PopupJV(l, c, k, o0); }
                            else if (k == "cls") PopupJV(l, c, k, ClsOpts());
                            else if (k == "tocls") { var oc = new List<(JV, string)> { ("", "そのまま") }; foreach (var x in P["classes"].Items) oc.Add((x["id"].S, x["name"].S)); PopupJV(l, c, k, oc); }
                            else if (k == "who")
                            {
                                var o = new List<(JV, string)> { ("this", "このイベント"), ("player", "主人公") };
                                if (mapForRoute != null) foreach (var ev in mapForRoute["events"].Items) o.Add(("ev:" + ev["id"].S, "イベント: " + ev["name"].Or("?")));
                                PopupJV(l, c, k, o);
                            }
                        }
                        else PopupJV(l, c, k, Pairs(f["opts"]));
                        break;
                    case "fxsel": PopupJV(l, c, k, Pairs(f["opts"])); FxPreview(c[k].S, false, c); break;
                    case "bbgsel": BbgField(l, c, k, Pairs(f["opts"])); break;
                    case "bgmsel": BgmField(l, c, k, Pairs(f["opts"]), f["def"].S); break;
                    case "opts":
                        {
                            EditorGUILayout.LabelField(l); var arr = c[k];
                            for (int i = 0; i < arr.Count; i++)
                            {
                                EditorGUILayout.BeginHorizontal(); GUILayout.Space(16); int ii = i;
                                var nv = EditorGUILayout.TextField(arr[i].S); if (nv != arr[i].S) Do(() => arr[ii] = nv);
                                if (arr.Count > 1 && GUILayout.Button("✕", GUILayout.Width(24))) Do(() => { arr.RemoveAt(ii); if (c["br"].IsArr) c["br"].RemoveAt(ii); });
                                EditorGUILayout.EndHorizontal();
                            }
                            if (arr.Count < 6) { EditorGUILayout.BeginHorizontal(); GUILayout.Space(16); if (GUILayout.Button("＋ 選択肢を追加", GUILayout.Width(160))) Do(() => { arr.Add("新しい選択肢"); if (!c["br"].IsArr) c["br"] = JV.Arr(); c["br"].Add(JV.Arr()); }); EditorGUILayout.EndHorizontal(); }
                            break;
                        }
                    case "pos":
                        {
                            PopupJV("マップ", c, "map", IdList("maps"));
                            EditorGUILayout.BeginHorizontal();
                            IntF("X", c, "x", 0); IntF("Y", c, "y", 0);
                            if (GUILayout.Button("🎯 マップで指定", GUILayout.Width(130))) Do(() => StartPick(c));
                            EditorGUILayout.EndHorizontal();
                            break;
                        }
                    case "route": RouteField(l, c, k); break;
                    default: EditorGUILayout.LabelField(l, c[k].S); break;
                }
            }
        }
    }
}
