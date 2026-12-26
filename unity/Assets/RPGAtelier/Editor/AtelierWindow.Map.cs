// RPGアトリエ for Unity — エディタ: マップとイベント
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace RPGAtelier.Tools
{
    public partial class AtelierWindow
    {
        int mi, layer, tool, curTile = 1; float zoom = 2; bool grid = true, showView; Vector2Int? viewC;
        JV selEv; int selPage; Vector2Int? selCell; bool movePushed;
        EventEditWindow editWin; static JV evClip, pageClip;
        Vector2Int? dragStart; Vector2Int dragCur; bool dragging, movingEv;
        readonly List<string> undo = new List<string>();
        // 場所えらび
        JV pickTarget; int pickBackTab, pickBackMap;
        static readonly string[] LAYERS = { "下の層 (地面)", "上の層 (木・家)", "🎭 イベント" };
        static readonly string[] TOOLS = { "✏️ ペン", "▭ 四角", "🪣 ぬる", "💧 スポイト", "✂️ えらぶ" };
        // えらぶ: はんいの コピー・切り取り・はりつけ (Web 版 Editor.mclip と おなじ。mclip = { w, h, L0, L1, ev })
        RectInt? selR; JV mclip; bool pasting; Vector2Int? pasteHover;
        static readonly string[] ENC = { "でない", "すこし", "ふつう", "おおい" };

        JV CurMap => P == null || P["maps"].Count == 0 ? null : P["maps"][Mathf.Clamp(mi, 0, P["maps"].Count - 1)];

        void StartPick(JV target)
        {
            pickTarget = target; pickBackTab = tab; pickBackMap = mi; tab = 0; Focus();
            int idx = P["maps"].Items.FindIndex(m => m["id"].S == target["map"].S); if (idx >= 0) mi = idx;
        }
        void Pushundo() { var m = CurMap; if (m == null) return; undo.Add(m.ToJson()); if (undo.Count > 40) undo.RemoveAt(0); }
        void Undo()
        {
            if (undo.Count == 0) return; var s = JV.Parse(undo[undo.Count - 1]); undo.RemoveAt(undo.Count - 1);
            var m = P["maps"].Items.FirstOrDefault(x => x["id"].S == s["id"].S); if (m == null) return;
            foreach (var kv in s.Pairs) m[kv.Key] = kv.Value; selEv = null; selCmd = null; dirty = true;
        }

        void MapTab()
        {
            var map = CurMap; if (map == null) return;
            bool evMode = layer == 2;
            EditorGUILayout.BeginHorizontal();
            // ---- 左: マップ・道具・パレット / イベントの 一覧 ----
            EditorGUILayout.BeginVertical(GUILayout.Width(250));
            sc0 = EditorGUILayout.BeginScrollView(sc0);
            MapList(); if (!evMode) MapSettings(map);
            EditorGUILayout.Space(4);
            int nl = GUILayout.SelectionGrid(layer, LAYERS, 1); if (nl != layer) Do(() => { layer = nl; if (layer == 1 && curTile != 0 && !(G.tileInfo.TryGetValue(curTile, out var ti) && ti.id >= 30)) curTile = 0; if (layer == 0 && curTile < 1) curTile = 1; });
            if (!evMode) { int nt = GUILayout.SelectionGrid(tool, TOOLS, 2); if (nt != tool) Do(() => { tool = nt; pasting = false; selR = null; }); if (tool == 4) SelPanel(); Palette(); }
            else EventListPanel(map);
            ZoomRow();
            GUI.enabled = undo.Count > 0; if (GUILayout.Button($"↶ もどす ({undo.Count})")) Do(Undo); GUI.enabled = true;
            if (!evMode) EditorGUILayout.HelpBox("人・宝箱・とびら などは 「🎭 イベント」を えらんで マップを ダブルクリック。", MessageType.None);
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
            // ---- まんなか: マップ ----
            EditorGUILayout.BeginVertical();
            if (pickTarget != null)
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.HelpBox("🎯 いく場所を クリックしてね (ほかの マップは 左で えらぶ)", MessageType.Info);
                if (GUILayout.Button("やめる", GUILayout.Width(60), GUILayout.Height(38))) Do(EndPick);
                EditorGUILayout.EndHorizontal();
            }
            else if (evMode)
            {
                string info = selEv != null ? $"えらんでいる: {selEv["name"].Or("?")}  ({selEv["x"].I}, {selEv["y"].I})  — ダブルクリック / Enter で ひらく" : selCell != null ? $"マス ({selCell.Value.x}, {selCell.Value.y})  ダブルクリックで イベントを 作る" : "マスを ダブルクリックして イベントを 作ろう";
                EditorGUILayout.LabelField(info, EditorStyles.miniBoldLabel);
            }
            MapCanvas(map, evMode);
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();
            if (evMode) EventKeys(map);
        }
        void ZoomRow()
        {
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("大きさ", GUILayout.Width(40)); zoom = GUILayout.HorizontalSlider(zoom, 1, 4); grid = GUILayout.Toggle(grid, "線", GUILayout.Width(36)); showView = GUILayout.Toggle(showView, new GUIContent("📐", "ゲームで 見える はんい (クリックした ところが まんなか)"), GUILayout.Width(40));
            EditorGUILayout.EndHorizontal();
        }
        void EndPick() { pickTarget = null; tab = pickBackTab; mi = pickBackMap; if (editWin != null) editWin.Focus(); }

        void MapList()
        {
            EditorGUILayout.LabelField("マップ", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal(); bool sw = GUILayout.Toggle(showWorld, "🗺 ワールドの地図", EditorStyles.miniButton); if (sw != showWorld) Do(() => { showWorld = sw; if (sw) { showFind = false; showHealth = false; } });
            bool sf = GUILayout.Toggle(showFind, "🔍 さがす・置きかえ", EditorStyles.miniButton); if (sf != showFind) Do(() => { showFind = sf; if (sf) { showWorld = false; showHealth = false; } });
            bool sh = GUILayout.Toggle(showHealth, "🩺 健康診断", EditorStyles.miniButton); if (sh != showHealth) Do(() => { showHealth = sh; hcList = null; if (sh) { showWorld = false; showFind = false; } }); EditorGUILayout.EndHorizontal();
            var maps = P["maps"];
            for (int i = 0; i < maps.Count; i++)
            {
                int ii = i; var st = new GUIStyle(EditorStyles.miniButton) { alignment = TextAnchor.MiddleLeft, fontStyle = i == mi ? FontStyle.Bold : FontStyle.Normal };
                if (GUILayout.Toggle(i == mi, $"{(P["start"]["map"].S == maps[i]["id"].S ? "🏁 " : "")}{maps[i]["name"].S}  ({maps[i]["w"].I}×{maps[i]["h"].I})", st) && i != mi) Do(() => { mi = ii; selEv = null; selCmd = null; selCell = null; });
            }
            NewSizeGUI();
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("＋ 新しく"))
            {
                var gm = new GenericMenu();
                foreach (var (gk, gn) in MAPGEN) { var gk2 = gk; gm.AddItem(new GUIContent("🎲 自動で つくる/" + gn), false, () => Do(() => AddGenMap(gk2))); }
                foreach (var (fill, nm) in new[] { (1, "草"), (4, "砂"), (16, "雪"), (9, "石の床"), (10, "木の床"), (17, "洞くつの床"), (5, "水"), (20, "やみ") })
                    gm.AddItem(new GUIContent("はじめの地面/" + nm), false, () => Do(() =>
                    {
                        var (nw, nh) = NewSize(false); var m = NewMap("マップ" + (maps.Count + 1), nw, nh, fill);
                        if (fill == 17) { m["bgm"] = "dungeon"; m["bbg"] = "cave"; }
                        if (fill == 9 || fill == 10) m["bgm"] = "town";
                        maps.Add(m); mi = maps.Count - 1; selEv = null;
                    }));
                gm.ShowAsContext();
            }
            if (GUILayout.Button("⧉ コピー")) Do(() => { var m = CurMap.Clone(); m["id"] = Uid(); m["name"] = m["name"].S + " のコピー"; foreach (var e in m["events"].Items) e["id"] = Uid(); maps.Items.Insert(mi + 1, m); mi++; });
            GUI.enabled = maps.Count > 1;
            if (GUILayout.Button("🗑 けす")) Do(() => { if (EditorUtility.DisplayDialog("RPGアトリエ", $"「{CurMap["name"].S}」を けしますか？", "けす", "やめる")) { Backup("before", "マップを けす"); maps.RemoveAt(mi); mi = Mathf.Max(0, mi - 1); selEv = null; } });
            GUI.enabled = true;
            EditorGUILayout.EndHorizontal();
            if (CurMap != null && CurMap["gen"].IsObj && GUILayout.Button("🎲 べつの かたちに する (自動で つくった マップ)")) Do(() => { Pushundo(); RegenMap(CurMap); });
        }
        int newW, newH; string sizeFor;
        void MapSettings(JV map)
        {
            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("このマップの 設定", EditorStyles.boldLabel);
            int mtb = TabBar("mapset", new[] { "🗺 きほん", "🎵 音・背景", "👾 敵・属性", "📍 エリア" });
            if (mtb == 0)
            {
                TextF("名前", map, "name");
                if (sizeFor != map["id"].S) { sizeFor = map["id"].S; newW = map["w"].I; newH = map["h"].I; }
                EditorGUILayout.BeginHorizontal();
                newW = Mathf.Clamp(EditorGUILayout.IntField("よこ × たて", newW), 5, 500); newH = Mathf.Clamp(EditorGUILayout.IntField(newH, GUILayout.Width(40)), 5, 500);
                GUI.enabled = newW != map["w"].I || newH != map["h"].I;
                if (GUILayout.Button("変える", GUILayout.Width(50))) { int w = newW, h = newH; Do(() => { Pushundo(); Resize(map, w, h); }); }
                GUI.enabled = true;
                EditorGUILayout.EndHorizontal();
                BoolF("このマップでは ミニマップを 出さない", map, "noMini");
            }
            if (mtb == 1)
            {
                BgmField("BGM", map, "bgm", Pairs(L("bgms")));
                BbgField("戦闘の背景", map, "bbg", Pairs(L("bbgs")));
                { var bo = new List<(JV, string)> { ("", "設定の 戦闘曲 (いつもの)") }; bo.AddRange(Pairs(L("bgms"))); BgmField("戦闘の BGM", map, "bbgm", bo, "battle"); }
            }
            if (mtb == 2)
            {
                PopupJV("この ばしょで つよく なる 属性 (1.3ばい)", map, "elUp", PL("els")); PopupJV("この ばしょで よわく なる 属性 (0.7ばい)", map, "elDn", PL("els"));
                var enc = map["enc"];
                PopupJV("敵が でる", enc, "rate", ENC.Select((s, i) => ((JV)i, s)).ToList());
                if (enc["rate"].I > 0 || enc["areas"].Count > 0) { SwPopup("この スイッチが ON の あいだだけ 敵が出る", enc, "sw", "(いつも)"); SwPopup("この スイッチが ON の あいだは 敵が出ない", enc, "nsw", "(なし)"); }
                if (enc["rate"].I > 0) { MultiF("でてくる敵", enc, "list", "enemies"); GroupsF(enc); IntF("敵の レベル (0=そのまま)", enc, "lv", 0, 99);
                    BoolF("👾 敵を マップの 上に 歩かせる (うしろから ぶつかると 先制)", enc, "sym"); if (enc["sym"].B) IntF("歩く 敵の 数 (0で 4)", enc, "symN", 0, 10);
                    var bal = GameData.MapBal(P, enc);
                    EditorGUILayout.HelpBox(bal is GameData.Bal b ? $"⚖ バランスの 目安 (はじめの 仲間で 敵2体と 戦うとして)\nおすすめ レベル: Lv{b.lv}{(b.lv >= 99 ? "+" : "")}\n1回の けいけんち {b.exp} / お金 {b.gold}\nLv1から おすすめまで 約{b.from1}回、つぎの レベルまで 約{b.next}回" : "敵を えらぶと バランスの 目安が 出ます", MessageType.None); }
            }
            if (mtb == 3) AreasGUI(map);
        }
        // 敵の グループ: [{ en: [id], w: 1-5 }]
        static readonly string[] EG_W = { "★ めったに 出ない", "★★ すこし", "★★★ ふつう", "★★★★ よく", "★★★★★ とても よく" };
        void GroupsF(JV o)
        {
            if (!o["groups"].IsArr) o["groups"] = JV.Arr(); var G = o["groups"]; int tot = G.Items.Where(g => g["en"].Count > 0).Sum(g => g["w"].I > 0 ? g["w"].I : 3);
            EditorGUILayout.LabelField("敵の グループ (あれば「でてくる敵」の かわりに こちらから えらぶ)", EditorStyles.miniBoldLabel);
            for (int i = 0; i < G.Count; i++)
            {
                var g = G[i]; if (!g["en"].IsArr) g["en"] = JV.Arr(); int ii = i;
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    MultiF($"グループ {i + 1}", g, "en", "enemies");
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        int w0 = g["w"].I > 0 ? g["w"].I : 3, nw = EditorGUILayout.Popup("出やすさ", w0 - 1, EG_W) + 1; if (nw != w0) { g["w"] = nw; dirty = true; }
                        GUILayout.Label(g["en"].Count > 0 && tot > 0 ? $"{Mathf.RoundToInt(w0 * 100f / tot)}%" : "", GUILayout.Width(36));
                        if (GUILayout.Button("✕", GUILayout.Width(24))) Do(() => { G.RemoveAt(ii); dirty = true; });
                    }
                }
            }
            if (G.Count < 8 && GUILayout.Button("＋ グループを ふやす")) Do(() => { var g = JV.Obj(); g["en"] = JV.Arr(); g["w"] = 3; G.Add(g); dirty = true; });
        }
        // 敵の エリア: [{ name, x, y, w, h, rate, list, groups, sw, nsw }]
        JV areaPick;
        void AreasGUI(JV map)
        {
            var enc = map["enc"]; if (!enc["areas"].IsArr) enc["areas"] = JV.Arr(); var A = enc["areas"];
            EditorGUILayout.HelpBox("マップの 中の 四角い 場所ごとに、出る敵を かえられます (草むらだけ・おくの へやだけ など)。かさなったら あとの エリアが 優先。エリアの 外は「👾 敵・属性」の 設定に なります。", MessageType.None);
            if (areaPick != null) EditorGUILayout.HelpBox("📍 マップを ドラッグして エリアを えらんでね", MessageType.Warning);
            for (int i = 0; i < A.Count; i++)
            {
                var a = A[i]; int ii = i;
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        GUILayout.Label($"📍 {a["name"].Or("エリア" + (i + 1))}", EditorStyles.boldLabel);
                        if (GUILayout.Button(ReferenceEquals(areaPick, a) ? "ドラッグしてね…" : "📍 マップで えらぶ", GUILayout.Width(130))) Do(() => areaPick = ReferenceEquals(areaPick, a) ? null : a);
                        if (GUILayout.Button("✕", GUILayout.Width(24))) Do(() => { A.RemoveAt(ii); if (ReferenceEquals(areaPick, a)) areaPick = null; dirty = true; });
                    }
                    TextF("エリアの 名前", a, "name");
                    using (new EditorGUILayout.HorizontalScope()) { IntF("x", a, "x", 0, 499); IntF("y", a, "y", 0, 499); }
                    using (new EditorGUILayout.HorizontalScope()) { IntF("よこ", a, "w", 0, 500); IntF("たて", a, "h", 0, 500); }
                    PopupJV("この エリアで 敵が出る", a, "rate", new List<(JV, string)> { (0, "出ない (安全な 場所)"), (1, "すこし"), (2, "ふつう"), (3, "たくさん") });
                    if (a["rate"].I > 0) { MultiF("でてくる敵", a, "list", "enemies"); GroupsF(a); SwPopup("この スイッチが ON の あいだだけ 出る", a, "sw", "(いつも)"); SwPopup("この スイッチが ON の あいだは 出ない", a, "nsw", "(なし)"); }
                }
            }
            if (A.Count < 12 && GUILayout.Button("＋ エリアを ふやす")) Do(() => { var a = JV.Obj(); a["name"] = "エリア" + (A.Count + 1); a["x"] = 0; a["y"] = 0; a["w"] = 0; a["h"] = 0; a["rate"] = 2; a["list"] = JV.Arr(); a["groups"] = JV.Arr(); A.Add(a); areaPick = a; dirty = true; });
        }
        static void Resize(JV map, int w, int h)
        {
            int ow = map["w"].I, oh = map["h"].I; var a = map["L0"]; var b = map["L1"];
            var n0 = JV.Arr(); var n1 = JV.Arr();
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                {
                    bool inside = x < ow && y < oh;
                    n0.Add(inside ? a[y * ow + x] : (JV)a[Math.Min(y, oh - 1) * ow + Math.Min(x, ow - 1)].I);
                    n1.Add(inside ? b[y * ow + x] : (JV)0);
                }
            map["w"] = w; map["h"] = h; map["L0"] = n0; map["L1"] = n1;
            map["events"] = JV.Arr(map["events"].Items.Where(e => e["x"].I < w && e["y"].I < h));
        }

        // パーツの しゅるい (Web 版 TCATS と おなじ)
        static readonly (string k, string n, int[] ids)[] TCATS = {
            ("n", "🌿 しぜん", new[] { 1, 2, 3, 4, 7, 8, 16, 24, 30, 31, 39, 42 }), ("w", "💧 水・きけん", new[] { 5, 6, 15, 21, 22 }), ("b", "🏠 たてもの", new[] { 9, 10, 11, 12, 13, 14, 19, 23, 40 }),
            ("c", "🕳 どうくつ", new[] { 17, 18, 20 }), ("f", "🧱 もようの 床・かべ", new[] { 470, 471, 472, 473, 474, 475, 476, 477, 478, 479, 480, 481, 482, 483, 484, 485 }), ("o", "🪑 もの", new[] { 32, 33, 34, 35, 36, 37, 38, 41 }),
            ("t", "🌳 木・花・広場", new[] { 100, 101, 102, 103, 104, 105, 106, 107, 108, 109, 110, 111, 112, 113, 114, 115, 116, 117, 118, 119, 120, 121, 122, 123, 124, 125, 126, 127, 128, 129, 130, 131, 132, 133, 134, 135, 136, 400, 401, 402, 403, 404, 405, 406, 407, 408, 409, 410, 411, 412, 413, 414, 415 }), ("d", "💀 ダンジョン", new[] { 137, 138, 139, 140, 141, 142, 143, 144, 145, 146, 147, 148, 149, 150, 151, 152, 153, 154, 155, 156, 157, 158, 159, 160, 161, 162, 163, 164, 165, 166, 167, 168, 169, 170, 171, 172, 173, 174, 175, 176, 177, 178, 179, 180, 181, 182, 183, 184, 185, 186, 187, 188, 189, 190, 191, 192, 193, 416, 417, 418, 419, 420, 421, 422, 423, 424, 425, 426, 427, 428, 429, 430, 431, 432, 433, 434, 435, 436, 437, 438, 439, 440, 441, 442, 443, 444, 445, 446, 447 }), ("h", "🏘 町の 建物", new[] { 194, 195, 196, 197, 198, 199, 200, 201, 202, 203, 204, 205, 206, 207, 208, 209, 210, 211, 212, 213, 214, 215, 216, 217, 218, 219, 220, 221, 222, 223, 224, 225, 226, 227, 228, 229, 230, 231, 232, 233, 234, 235, 236, 237, 238, 239, 240, 241, 242, 243, 244, 245, 246, 247, 248, 249, 250, 251, 252, 253, 254, 255, 256, 257, 258, 259, 260, 261, 262, 263, 264, 265, 266, 267, 268, 269, 270, 271, 272, 273, 274, 275, 276, 277, 278, 279, 280, 281, 282, 283, 284, 285, 286, 287, 288, 289, 290, 291, 292, 293, 294, 295, 296, 297, 298, 299, 300, 301, 302, 303, 304, 305, 306, 307, 308, 309, 310, 311, 312, 313, 314, 315, 316, 317, 318, 319, 320, 321, 322, 323, 324, 325, 326, 327, 328, 329, 330, 331, 332, 333, 334, 335, 336, 337, 338, 339, 340, 341, 342, 343, 344, 345, 346, 347, 348, 349, 350, 351, 352, 353, 354, 355, 356, 357, 358, 359, 360, 361, 362, 363, 364, 365, 366, 367, 368, 369, 370, 371, 372, 373, 374, 375, 376, 377, 378, 379, 380, 381, 382, 383, 384, 385, 386, 387, 388, 389, 390, 391, 392, 393, 394, 395, 396, 397, 398, 399, 448, 449, 450, 451, 452, 453, 454, 455, 456, 457, 458, 459, 460, 461, 462, 463 }) };
        readonly Dictionary<int, string> pcat = new Dictionary<int, string>(); readonly List<int> recentTiles = new List<int>();
        void Palette()
        {
            EditorGUILayout.LabelField(layer == 0 ? "地面の タイル" : "上に のせる タイル", EditorStyles.boldLabel);
            var all = G.tileInfo.Values.Where(t => layer == 0 ? t.id < 30 : t.id >= 30).OrderBy(t => t.id).ToList();
            var cats = new List<(string k, string n)> { ("", "すべて") }; foreach (var c in TCATS) if (all.Any(t => c.ids.Contains(t.id))) cats.Add((c.k, c.n));
            var rc = recentTiles.Where(id => all.Any(t => t.id == id)).ToList(); if (rc.Count > 0) cats.Add(("r", "🕘 さいきん"));
            if (!pcat.TryGetValue(layer, out var ck) || !cats.Any(c => c.k == ck)) ck = "";
            int ci = cats.FindIndex(c => c.k == ck), nci = GUILayout.SelectionGrid(ci, cats.Select(c => c.n).ToArray(), 3, EditorStyles.miniButton); if (nci != ci) { pcat[layer] = cats[nci].k; ck = cats[nci].k; }
            // 絵の タイル: 大きな もの (木・建物) は まとめて おける (Web 版と おなじ)
            if ((ck == "t" || ck == "d" || ck == "h") && P["_tgrp"].IsObj)
            {
                int nm0 = GUILayout.Toolbar(texMode, new[] { "🧱 まとめて おく", "📦 1マスに ちぢめる", "🔍 1マスずつ" }, EditorStyles.miniButton); if (nm0 != texMode) { texMode = nm0; curStamp = null; }
                if (texMode == 1)
                {
                    var GL = P["_tgrp"].Pairs.Where(q => q.Value["cat"].S == ck && G.tileInfo.ContainsKey(q.Value["mini"].I)).ToList(); int gc = 5, gs = 42;
                    var ga = GUILayoutUtility.GetRect(gc * gs, Mathf.Ceil(GL.Count / (float)gc) * gs + 18);
                    for (int i = 0; i < GL.Count; i++)
                    {
                        int id = GL[i].Value["mini"].I; var ti = G.tileInfo[id]; var r = new Rect(ga.x + (i % gc) * gs, ga.y + (i / gc) * gs, gs - 4, gs - 4); EditorGUI.DrawRect(r, new Color(0.12f, 0.12f, 0.14f));
                        GUI.DrawTextureWithTexCoords(r, G.tiles, new Rect(0, 1 - (ti.row + 1) * 16f / G.tiles.height, 16f / G.tiles.width, 16f / G.tiles.height));
                        if (id == curTile && curStamp == null) Frame(r, Color.yellow, 2);
                        if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition)) { Do(() => { curStamp = null; curTile = id; if (tool != 0) tool = 0; }); Event.current.Use(); }
                    }
                    GUI.Label(new Rect(ga.x, ga.yMax - 16, ga.width, 16), G.tileInfo.TryGetValue(curTile, out var tm) ? "えらんでいる: " + tm.name : "えらんでね", EditorStyles.miniLabel);
                    return;
                }
                if (texMode == 0)
                {
                    var GL = P["_tgrp"].Pairs.Where(q => q.Value["cat"].S == ck).ToList(); int gc = 4, gs = 52;
                    var ga = GUILayoutUtility.GetRect(gc * gs, Mathf.Ceil(GL.Count / (float)gc) * gs + 18);
                    for (int i = 0; i < GL.Count; i++)
                    {
                        var g = GL[i].Value; var r = new Rect(ga.x + (i % gc) * gs, ga.y + (i / gc) * gs, gs - 4, gs - 4); EditorGUI.DrawRect(r, new Color(0.12f, 0.12f, 0.14f));
                        int gw = g["w"].I, gh = g["h"].I; float z = (gs - 6) / (float)Mathf.Max(gw, gh), ox = r.x + 1 + ((gs - 6) - gw * z) / 2, oy = r.y + 1 + (gs - 6) - gh * z;
                        for (int gy = 0; gy < gh; gy++) for (int gx = 0; gx < gw; gx++) { int id = g["ids"][gy][gx].I; if (id > 0 && G.tileInfo.TryGetValue(id, out var ti)) GUI.DrawTextureWithTexCoords(new Rect(ox + gx * z, oy + gy * z, z, z), G.tiles, new Rect(0, 1 - (ti.row + 1) * 16f / G.tiles.height, 16f / G.tiles.width, 16f / G.tiles.height)); }
                        if (curStamp == GL[i].Key) Frame(r, Color.yellow, 2);
                        if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition)) { string k = GL[i].Key; Do(() => { curStamp = k; if (tool != 0) tool = 0; }); Event.current.Use(); }
                    }
                    GUI.Label(new Rect(ga.x, ga.yMax - 16, ga.width, 16), curStamp != null && P["_tgrp"][curStamp].IsObj ? $"えらんでいる: {P["_tgrp"][curStamp]["n"].S} (クリックした マスを 左上に まとめて おく)" : "大きな ものを えらんでね", EditorStyles.miniLabel);
                    return;
                }
            }
            var list = ck == "" ? all : ck == "r" ? rc.Select(id => all.First(t => t.id == id)).ToList() : all.Where(t => TCATS.First(c => c.k == ck).ids.Contains(t.id) && !((ck == "t" || ck == "d" || ck == "h") && t.id >= 400)).ToList();
            int cols = 5, size = 42, n = list.Count + (layer == 1 ? 1 : 0);
            var area = GUILayoutUtility.GetRect(cols * size, Mathf.Ceil(n / (float)cols) * size + 18);
            for (int i = 0; i < n; i++)
            {
                var r = new Rect(area.x + (i % cols) * size, area.y + (i / cols) * size, size - 4, size - 4);
                int id = layer == 1 ? (i == 0 ? 0 : list[i - 1].id) : list[i].id;
                EditorGUI.DrawRect(r, new Color(0.12f, 0.12f, 0.14f));
                if (id == 0) GUI.Label(r, "なし\n(けす)", new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.MiddleCenter });
                else { var ti = G.tileInfo[id]; GUI.DrawTextureWithTexCoords(r, G.tiles, new Rect(0, 1 - (ti.row + 1) * 16f / G.tiles.height, 16f / G.tiles.width, 16f / G.tiles.height)); }
                if (id == curTile) { var c = Color.yellow; EditorGUI.DrawRect(new Rect(r.x, r.y, r.width, 2), c); EditorGUI.DrawRect(new Rect(r.x, r.yMax - 2, r.width, 2), c); EditorGUI.DrawRect(new Rect(r.x, r.y, 2, r.height), c); EditorGUI.DrawRect(new Rect(r.xMax - 2, r.y, 2, r.height), c); }
                if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition)) { int sel = id; Do(() => { curStamp = null; curTile = sel; if (tool == 3) tool = 0; if (sel != 0) { recentTiles.Remove(sel); recentTiles.Insert(0, sel); if (recentTiles.Count > 12) recentTiles.RemoveAt(12); } }); Event.current.Use(); }
            }
            string nm = curTile == 0 ? "なし (けす)" : G.tileInfo.TryGetValue(curTile, out var t2) ? t2.name + (t2.pass ? "" : " (とおれない)") : "?";
            GUI.Label(new Rect(area.x, area.yMax - 16, area.width, 16), "えらんでいる: " + nm, EditorStyles.miniLabel);
        }

        // ---------- マップの絵と マウス ----------
        // ---------- ワールドの地図 (Web 版の worldMap と おなじ ならべ方) ----------
        bool showWorld; Vector2 scW;
        List<(int a, int b)> MapLinks()
        {
            var idx = new Dictionary<string, int>(); for (int i = 0; i < P["maps"].Count; i++) idx[P["maps"][i]["id"].S] = i;
            var set = new HashSet<(int, int)>();
            void Walk(JV v, int from)
            {
                if (v == null) return;
                if (v.IsArr) { foreach (var x in v.Items) Walk(x, from); return; }
                if (!v.IsObj) return;
                if (v["c"].S == "move" && idx.TryGetValue(v["map"].S, out var to) && to != from) set.Add((from, to));
                foreach (var kv in v.Pairs) if (kv.Value.IsArr) Walk(kv.Value, from);
            }
            for (int i = 0; i < P["maps"].Count; i++) foreach (var e in P["maps"][i]["events"].Items.Concat(P["maps"][i]["mevs"].Items)) foreach (var pg in e["pages"].Items) Walk(pg["cmds"], i);
            return set.ToList();
        }
        void WorldView()
        {
            var maps = P["maps"]; int n = maps.Count; var links = MapLinks(); var adj = Enumerable.Range(0, n).Select(_ => new HashSet<int>()).ToList();
            foreach (var (a, b) in links) { adj[a].Add(b); adj[b].Add(a); }
            int s0 = Mathf.Max(0, maps.Items.FindIndex(m => m["id"].S == P["start"]["map"].S)); var dep = Enumerable.Repeat(-1, n).ToArray(); dep[s0] = 0; var q = new Queue<int>(); q.Enqueue(s0);
            while (q.Count > 0) { int a = q.Dequeue(); foreach (var b in adj[a]) if (dep[b] < 0) { dep[b] = dep[a] + 1; q.Enqueue(b); } }
            int md = Mathf.Max(0, dep.Max()); var rows = new Dictionary<int, int>(); var pos = new Vector2Int[n];
            for (int i = 0; i < n; i++) { int col = dep[i] < 0 ? md + 1 : dep[i]; rows.TryGetValue(col, out var r); pos[i] = new Vector2Int(col, r); rows[col] = r + 1; }
            const float BW = 150, BH = 70, GX = 70, GY = 24; int cols = rows.Keys.Max() + 1, rmax = rows.Values.Max();
            EditorGUILayout.HelpBox("マップを クリックすると ひらきます。線は「場所移動」の つながり (きいろ = いききできる)。", MessageType.None);
            scW = EditorGUILayout.BeginScrollView(scW, GUILayout.ExpandHeight(true));
            var area = GUILayoutUtility.GetRect(cols * (BW + GX) + 20, rmax * (BH + GY) + 20);
            Rect Box(int i) => new Rect(area.x + 10 + pos[i].x * (BW + GX), area.y + 10 + pos[i].y * (BH + GY), BW, BH);
            if (Event.current.type == EventType.Repaint)
            {
                EditorGUI.DrawRect(area, new Color(0.11f, 0.11f, 0.17f));
                foreach (var (a, b) in links)
                {
                    bool both = links.Contains((b, a)); if (both && a > b) continue;
                    var A = Box(a).center; var B = Box(b).center; Handles.color = both ? new Color(1f, 0.82f, 0.4f) : new Color(0.48f, 0.85f, 1f);
                    Handles.DrawAAPolyLine(3, A, B); var d = (B - A).normalized; var tip = B - d * 50; var nn = new Vector2(-d.y, d.x);
                    Handles.DrawAAConvexPolygon(tip, tip - d * 10 + nn * 5, tip - d * 10 - nn * 5);
                    if (both) { var tip2 = A + d * 50; Handles.DrawAAConvexPolygon(tip2, tip2 + d * 10 + nn * 5, tip2 + d * 10 - nn * 5); }
                }
            }
            for (int i = 0; i < n; i++)
            {
                var m = maps[i]; var r = Box(i); bool st = m["id"].S == P["start"]["map"].S;
                if (GUI.Button(r, $"{(st ? "🏁 " : "")}{m["name"].S}\n{m["w"].I}×{m["h"].I}・イベント {m["events"].Count}{(GameData.MapBal(P, m["enc"]) is GameData.Bal bb ? $"\n目安 Lv{bb.lv}" : "")}")) { int ii = i; Do(() => { mi = ii; selEv = null; showWorld = false; }); }
            }
            EditorGUILayout.EndScrollView();
        }
        void MapCanvas(JV map, bool evMode)
        {
            if (showWorld) { WorldView(); return; }
            if (showFind) { FindView(); return; }
            if (showHealth) { HealthView(); return; }
            int w = map["w"].I, h = map["h"].I; float ts = 16 * zoom;
            sc2 = EditorGUILayout.BeginScrollView(sc2, GUILayout.ExpandHeight(true));
            var area = GUILayoutUtility.GetRect(w * ts, h * ts, GUILayout.Width(w * ts), GUILayout.Height(h * ts));
            var e = Event.current;
            Vector2Int Cell(Vector2 p) => new Vector2Int(Mathf.Clamp((int)((p.x - area.x) / ts), 0, w - 1), Mathf.Clamp((int)((p.y - area.y) / ts), 0, h - 1));
            if (e.type == EventType.Repaint)
            {
                EditorGUI.DrawRect(area, Color.black);
                float th = G.tiles.height, tw = G.tiles.width;
                int x0 = Mathf.Max(0, (int)(sc2.x / ts)), y0 = Mathf.Max(0, (int)(sc2.y / ts)), x1 = Mathf.Min(w, x0 + (int)(position.width / ts) + 2), y1 = Mathf.Min(h, y0 + (int)(position.height / ts) + 2);
                for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++)
                        foreach (var lk in new[] { "L0", "L1" })
                        {
                            int id = map[lk][y * w + x].I; if (id == 0 || !G.tileInfo.TryGetValue(id, out var ti)) continue;
                            var r = new Rect(area.x + x * ts, area.y + y * ts, ts, ts);
                            GUI.color = !evMode && layer == 0 && lk == "L1" ? new Color(1, 1, 1, 0.5f) : Color.white;
                            var at = lk == "L0" ? G.TileAuto(id, 0, GameData.Neighbors((X, Y) => map["L0"][Y * w + X].I, w, h, x, y)) : null;
                            if (at != null) GUI.DrawTexture(r, at); else GUI.DrawTextureWithTexCoords(r, G.tiles, new Rect((ti.quad ? ((x & 1) + (y & 1) * 2) * 16f : 0) / tw + 0.01f / tw, 1 - (ti.row + 1) * 16f / th + 0.01f / th, 15.98f / tw, 15.98f / th));
                        }
                GUI.color = Color.white;
                // イベント
                foreach (var ev in map["events"].Items)
                {
                    var r = new Rect(area.x + ev["x"].I * ts, area.y + ev["y"].I * ts, ts, ts); var pg = ev["pages"][0]; string spr = pg["spr"].S;
                    if (spr != "" && spr != "none") { var rr = spr.StartsWith("pc:") ? new Rect(r.x - ts * 0.2f, r.y - ts * 0.75f, ts * 1.4f, ts * 1.75f) : r; DrawSpriteIn(rr, spr, pg["dir"].I); }
                    else EditorGUI.DrawRect(new Rect(r.x + 2, r.y + 2, ts - 4, ts - 4), new Color(1, 0.9f, 0.5f, evMode ? 0.55f : 0.3f));
                    if (evMode) Frame(r, ReferenceEquals(ev, selEv) ? Color.yellow : new Color(1, 1, 1, 0.5f), ReferenceEquals(ev, selEv) ? 2 : 1);
                }
                // 敵の エリア
                foreach (var a in map["enc"]["areas"].Items) { if (a["w"].I <= 0 || a["h"].I <= 0) continue; var col = a["rate"].I > 0 ? new Color(1, 0.35f, 0.35f, 0.9f) : new Color(0.47f, 0.86f, 0.55f, 0.9f); var r = new Rect(area.x + a["x"].I * ts, area.y + a["y"].I * ts, a["w"].I * ts, a["h"].I * ts); EditorGUI.DrawRect(r, new Color(col.r, col.g, col.b, 0.08f)); Frame(r, col, 1); GUI.Label(new Rect(r.x + 2, r.y, r.width, 16), (a["rate"].I > 0 ? "👾 " : "🛡 ") + a["name"].S, new GUIStyle(EditorStyles.miniBoldLabel) { normal = { textColor = col } }); }
                if (showView)
                {   // ゲームで 見える はんい (よこ 15×11 / たて 15×24)
                    string o = P["orient"].S; var vc = viewC ?? (P["start"]["map"].S == map["id"].S ? new Vector2Int(P["start"]["x"].I, P["start"]["y"].I) : new Vector2Int(w / 2, h / 2));
                    foreach (var (k, vw, vh, col, lb) in new[] { ("land", 15, 11, new Color(0.35f, 0.78f, 1f), "🖥 よこ向き"), ("port", 15, 24, new Color(1f, 0.78f, 0.27f), "📱 たて向き") })
                    {
                        if (o != "" && o != k) continue;
                        int vx = Mathf.Max(0, Mathf.Min(Mathf.Max(0, w - vw), vc.x - vw / 2)), vy = Mathf.Max(0, Mathf.Min(Mathf.Max(0, h - vh), vc.y - vh / 2));
                        var r = new Rect(area.x + vx * ts, area.y + vy * ts, vw * ts, vh * ts); Frame(r, col, 2); GUI.Label(new Rect(r.x + 3, r.y + 1, 120, 16), lb, new GUIStyle(EditorStyles.miniBoldLabel) { normal = { textColor = col } });
                    }
                }
                if (areaPick != null && dragging && dragStart != null) { var a = dragStart.Value; Frame(new Rect(area.x + Mathf.Min(a.x, dragCur.x) * ts, area.y + Mathf.Min(a.y, dragCur.y) * ts, (Mathf.Abs(a.x - dragCur.x) + 1) * ts, (Mathf.Abs(a.y - dragCur.y) + 1) * ts), Color.yellow, 2); }
                // スタート地点
                if (P["start"]["map"].S == map["id"].S) { var r = new Rect(area.x + P["start"]["x"].I * ts, area.y + P["start"]["y"].I * ts, ts, ts); Frame(r, new Color(0.3f, 1, 0.4f), 2); GUI.Label(r, "S", new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(0.3f, 1, 0.4f) } }); }
                if (pickTarget != null && pickTarget["map"].S == map["id"].S) Frame(new Rect(area.x + pickTarget["x"].I * ts, area.y + pickTarget["y"].I * ts, ts, ts), Color.cyan, 2);
                if (evMode && selCell != null) Frame(new Rect(area.x + selCell.Value.x * ts, area.y + selCell.Value.y * ts, ts, ts), new Color(0.4f, 0.8f, 1f), 2);
                if ((grid || evMode) && zoom >= 1.5f) { var gc = new Color(1, 1, 1, 0.08f); for (int x = x0; x <= x1; x++) EditorGUI.DrawRect(new Rect(area.x + x * ts, area.y + y0 * ts, 1, (y1 - y0) * ts), gc); for (int y = y0; y <= y1; y++) EditorGUI.DrawRect(new Rect(area.x + x0 * ts, area.y + y * ts, (x1 - x0) * ts, 1), gc); }
                if (!evMode && tool == 4 && !pasting && dragging && dragStart != null) { var a = dragStart.Value; Frame(new Rect(area.x + Mathf.Min(a.x, dragCur.x) * ts, area.y + Mathf.Min(a.y, dragCur.y) * ts, (Mathf.Abs(a.x - dragCur.x) + 1) * ts, (Mathf.Abs(a.y - dragCur.y) + 1) * ts), new Color(0.35f, 0.78f, 1f), 2); }
                if (!evMode && tool == 4 && !pasting && selR != null) { var r = selR.Value; var rr = new Rect(area.x + r.x * ts, area.y + r.y * ts, r.width * ts, r.height * ts); EditorGUI.DrawRect(rr, new Color(0.35f, 0.78f, 1f, 0.18f)); Frame(rr, new Color(0.35f, 0.78f, 1f), 2); }
                if (!evMode && tool == 4 && pasting && mclip != null && area.Contains(e.mousePosition)) { var o = PasteOrg(Cell(e.mousePosition)); var rr = new Rect(area.x + o.x * ts, area.y + o.y * ts, mclip["w"].I * ts, mclip["h"].I * ts); EditorGUI.DrawRect(rr, new Color(0.5f, 1f, 0.63f, 0.2f)); Frame(rr, new Color(0.5f, 1f, 0.63f), 2); }
                if (dragging && tool == 1 && dragStart != null && !evMode) { var a = dragStart.Value; Frame(new Rect(area.x + Mathf.Min(a.x, dragCur.x) * ts, area.y + Mathf.Min(a.y, dragCur.y) * ts, (Mathf.Abs(a.x - dragCur.x) + 1) * ts, (Mathf.Abs(a.y - dragCur.y) + 1) * ts), Color.yellow, 2); }
                if (area.Contains(e.mousePosition)) { var c = Cell(e.mousePosition); Frame(new Rect(area.x + c.x * ts, area.y + c.y * ts, ts, ts), new Color(1, 1, 1, 0.9f), 1); }
            }
            if (area.Contains(e.mousePosition) || dragging)
            {
                var c = Cell(e.mousePosition);
                if (showView && e.type == EventType.MouseDown && e.button == 0) viewC = new Vector2Int(c.x, c.y);
                if (e.type == EventType.MouseDown && e.button == 1 && pickTarget == null) { if (evMode) { selCell = c; selEv = EventAt(map, c); EventMenu(map, c); } else CellMenu(map, c); e.Use(); }
                else if (e.type == EventType.MouseDown && e.button == 0)
                {
                    if (areaPick != null) { dragging = true; dragStart = c; dragCur = c; }
                    else if (pickTarget != null) { var t = pickTarget; t["map"] = map["id"]; t["x"] = c.x; t["y"] = c.y; dirty = true; Do(EndPick); }
                    else if (evMode)
                    {
                        var ev = EventAt(map, c); selCell = c; GUIUtility.keyboardControl = 0;
                        if (e.clickCount == 2) { if (ev == null) Do(() => NewEventAt(map, c, null)); else Do(() => OpenEvent(map, ev, false)); }
                        else { Do(() => { if (!ReferenceEquals(selEv, ev)) { selEv = ev; selPage = 0; selCmd = null; } }); if (ev != null) { movingEv = true; movePushed = false; dragging = true; } }
                    }
                    else if (tool == 4)
                    {
                        if (pasting && mclip != null) PasteClip(map, PasteOrg(c)); else { selR = null; dragging = true; dragStart = c; dragCur = c; }
                    }
                    else
                    {
                        Pushundo(); dragging = true; dragStart = c; dragCur = c;
                        if (tool == 0) { if (curStamp != null && layer == 1) StampAt(map, c.x, c.y); else Paint(map, c.x, c.y); } if (tool == 2) Flood(map, c.x, c.y); if (tool == 3) Pick(map, c);
                    }
                    e.Use();
                }
                else if (e.type == EventType.MouseDrag && dragging)
                {
                    if (movingEv && selEv != null) { if ((selEv["x"].I != c.x || selEv["y"].I != c.y) && EventAt(map, c) == null) { if (!movePushed) { Pushundo(); movePushed = true; } selEv["x"] = c.x; selEv["y"] = c.y; selCell = c; dirty = true; } }
                    else if (areaPick != null) dragCur = c;
                    else if (!movingEv) { if (tool == 0 && (curStamp == null || layer != 1)) Paint(map, c.x, c.y); dragCur = c; }
                    e.Use(); Repaint();
                }
                else if (e.type == EventType.MouseUp && dragging)
                {
                    if (areaPick != null && dragStart != null) { var a = dragStart.Value; int w0 = map["w"].I, h0 = map["h"].I, ax = Mathf.Clamp(Mathf.Min(a.x, c.x), 0, w0 - 1), ay = Mathf.Clamp(Mathf.Min(a.y, c.y), 0, h0 - 1), bx = Mathf.Clamp(Mathf.Max(a.x, c.x), 0, w0 - 1), by = Mathf.Clamp(Mathf.Max(a.y, c.y), 0, h0 - 1); Pushundo(); areaPick["x"] = ax; areaPick["y"] = ay; areaPick["w"] = bx - ax + 1; areaPick["h"] = by - ay + 1; areaPick = null; dirty = true; }
                    else if (!movingEv && !evMode && tool == 4 && dragStart != null) { var a = dragStart.Value; int w0 = map["w"].I, h0 = map["h"].I, ax = Mathf.Clamp(Mathf.Min(a.x, c.x), 0, w0 - 1), ay = Mathf.Clamp(Mathf.Min(a.y, c.y), 0, h0 - 1), bx = Mathf.Clamp(Mathf.Max(a.x, c.x), 0, w0 - 1), by = Mathf.Clamp(Mathf.Max(a.y, c.y), 0, h0 - 1); selR = new RectInt(ax, ay, bx - ax + 1, by - ay + 1); SelMenu(map); }
                    else if (!movingEv && !evMode && tool == 1 && dragStart != null) { var a = dragStart.Value; for (int y = Mathf.Min(a.y, c.y); y <= Mathf.Max(a.y, c.y); y++) for (int x = Mathf.Min(a.x, c.x); x <= Mathf.Max(a.x, c.x); x++) Paint(map, x, y); }
                    dragging = false; movingEv = false; dragStart = null; e.Use(); Repaint();
                }
                if (e.type == EventType.MouseMove) Repaint();
            }
            EditorGUILayout.EndScrollView();
            if (e.type == EventType.KeyDown && (e.control || e.command) && e.keyCode == KeyCode.Z) { Do(Undo); e.Use(); }
        }
        static void Frame(Rect r, Color c, float t)
        {
            EditorGUI.DrawRect(new Rect(r.x, r.y, r.width, t), c); EditorGUI.DrawRect(new Rect(r.x, r.yMax - t, r.width, t), c);
            EditorGUI.DrawRect(new Rect(r.x, r.y, t, r.height), c); EditorGUI.DrawRect(new Rect(r.xMax - t, r.y, t, r.height), c);
        }
        string LayerKey => layer == 1 ? "L1" : "L0";
        bool SelEvOn { get => EditorPrefs.GetBool("RPGAtelier.selEv", true); set => EditorPrefs.SetBool("RPGAtelier.selEv", value); }
        Vector2Int PasteOrg(Vector2Int c) => new Vector2Int(c.x - (mclip["w"].I >> 1), c.y - (mclip["h"].I >> 1));   // マウスが はんいの まんなかに くる
        static bool SelIn(RectInt r, JV e) => e["x"].I >= r.x && e["y"].I >= r.y && e["x"].I < r.x + r.width && e["y"].I < r.y + r.height;
        void SelPanel()
        {
            EditorGUILayout.HelpBox(pasting ? "📋 クリックした 場所に はりつけ (ほかの マップでも OK)" : "ドラッグで はんいを えらぶ → コピー・切り取り・けす", MessageType.None);
            if (mclip != null && GUILayout.Button(pasting ? "はりつけを やめる" : $"📋 はりつける ({mclip["w"].I}×{mclip["h"].I})")) Do(() => { pasting = !pasting; selR = null; });
        }
        void SelMenu(JV map)
        {
            var r = selR.Value; int ne = map["events"].Items.Count(e => SelIn(r, e)); bool we = ne > 0 && SelEvOn;
            var m = new GenericMenu();
            m.AddDisabledItem(new GUIContent($"{r.width}×{r.height} マス" + (ne > 0 ? $" (イベント {ne}こ)" : "")));
            if (ne > 0) m.AddItem(new GUIContent("イベントも いっしょに"), SelEvOn, () => { SelEvOn = !SelEvOn; SelMenu(map); });
            m.AddSeparator("");
            m.AddItem(new GUIContent("⧉ コピー"), false, () => Do(() => { SelCopy(map, r, we); pasting = true; selR = null; ShowNotification(new GUIContent("コピーしました。はりつけたい 場所を クリック")); }));
            m.AddItem(new GUIContent("✂️ 切り取り"), false, () => Do(() => { SelCopy(map, r, we); Pushundo(); SelClear(map, r, we); pasting = true; selR = null; ShowNotification(new GUIContent("切り取りました。はりつけたい 場所を クリック")); }));
            m.AddItem(new GUIContent("🧽 けす"), false, () => Do(() => { Pushundo(); SelClear(map, r, we); selR = null; }));
            if (mclip != null) m.AddItem(new GUIContent($"📋 まえに コピーした ものを はりつける ({mclip["w"].I}×{mclip["h"].I})"), false, () => Do(() => { pasting = true; selR = null; }));
            m.ShowAsContext();
        }
        void SelCopy(JV map, RectInt r, bool withEv)
        {
            int w = map["w"].I; var K = JV.Obj(); K["w"] = r.width; K["h"] = r.height; K["L0"] = JV.Arr(); K["L1"] = JV.Arr(); K["ev"] = JV.Arr();
            for (int y = 0; y < r.height; y++) for (int x = 0; x < r.width; x++) { int i = (r.y + y) * w + r.x + x; K["L0"].Add(map["L0"][i].I); K["L1"].Add(map["L1"][i].I); }
            if (withEv) foreach (var e in map["events"].Items.Where(e => SelIn(r, e))) { var c = e.Clone(); c["x"] = e["x"].I - r.x; c["y"] = e["y"].I - r.y; K["ev"].Add(c); }
            mclip = K;
        }
        void SelClear(JV map, RectInt r, bool withEv)
        {
            int w = map["w"].I;
            for (int y = r.y; y < r.y + r.height; y++) for (int x = r.x; x < r.x + r.width; x++) { map["L0"][y * w + x] = 1; map["L1"][y * w + x] = 0; }
            if (withEv) foreach (var e in map["events"].Items.Where(e => SelIn(r, e)).ToList()) map["events"].Items.Remove(e);
            dirty = true;
        }
        void PasteClip(JV map, Vector2Int q)
        {
            if (mclip == null) return; Pushundo(); int w = map["w"].I, h = map["h"].I, kw = mclip["w"].I, kh = mclip["h"].I;
            for (int y = 0; y < kh; y++) for (int x = 0; x < kw; x++) { int X = q.x + x, Y = q.y + y; if (X < 0 || Y < 0 || X >= w || Y >= h) continue; map["L0"][Y * w + X] = mclip["L0"][y * kw + x].I; map["L1"][Y * w + X] = mclip["L1"][y * kw + x].I; }
            if (mclip["ev"].Count > 0)
            {
                var r = new RectInt(q.x, q.y, kw, kh); foreach (var e in map["events"].Items.Where(e => SelIn(r, e)).ToList()) map["events"].Items.Remove(e);
                foreach (var e0 in mclip["ev"].Items) { int X = q.x + e0["x"].I, Y = q.y + e0["y"].I; if (X < 0 || Y < 0 || X >= w || Y >= h) continue; var e = e0.Clone(); e["id"] = Uid(); e["x"] = X; e["y"] = Y; map["events"].Add(e); }
            }
            dirty = true; ShowNotification(new GUIContent($"はりつけました ({kw}×{kh})"));
        }
        string curStamp; int texMode;
        void StampAt(JV map, int x, int y)
        {
            var g = P["_tgrp"][curStamp]; if (!g.IsObj) return; int w = map["w"].I, h = map["h"].I; var a = map["L1"];
            for (int gy = 0; gy < g["h"].I; gy++) for (int gx = 0; gx < g["w"].I; gx++) { int id = g["ids"][gy][gx].I, X = x + gx, Y = y + gy; if (id > 0 && X < w && Y < h) a[Y * w + X] = id; }
            dirty = true;
        }
        void Paint(JV map, int x, int y) { int w = map["w"].I; var a = map[LayerKey]; if (a[y * w + x].I != curTile) { a[y * w + x] = curTile; dirty = true; } }
        void Flood(JV map, int x, int y)
        {
            int w = map["w"].I, h = map["h"].I; var a = map[LayerKey]; int from = a[y * w + x].I; if (from == curTile) return;
            var q = new Queue<int>(); q.Enqueue(y * w + x); a[y * w + x] = curTile;
            while (q.Count > 0)
            {
                int i = q.Dequeue(), cx = i % w, cy = i / w;
                foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int nx = cx + dx, ny = cy + dy; if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                    int j = ny * w + nx; if (a[j].I != from) continue; a[j] = curTile; q.Enqueue(j);
                }
            }
            dirty = true;
        }
        void Pick(JV map, Vector2Int c) { int w = map["w"].I; int id = map[LayerKey][c.y * w + c.x].I; Do(() => { curTile = id; tool = 0; }); }
        static JV EventAt(JV map, Vector2Int c) => map["events"].Items.LastOrDefault(e => e["x"].I == c.x && e["y"].I == c.y);

        void CellMenu(JV map, Vector2Int c)
        {
            var m = new GenericMenu();
            m.AddItem(new GUIContent("ここを スタート地点に"), false, () => Do(() => { var s = JV.Obj(); s["map"] = map["id"]; s["x"] = c.x; s["y"] = c.y; P["start"] = s; }));
            m.AddItem(new GUIContent("ここから テストプレイ"), false, () => Do(() => TestPlay(map["id"].S, c.x, c.y)));
            m.AddSeparator("");
            var ev = EventAt(map, c);
            if (ev != null) m.AddItem(new GUIContent("この イベントを ひらく"), false, () => Do(() => { layer = 2; selCell = c; OpenEvent(map, ev, false); }));
            else m.AddItem(new GUIContent("ここに イベントを作る"), false, () => Do(() => { layer = 2; NewEventAt(map, c, null); }));
            m.ShowAsContext();
        }
        // ---------- イベント (マップの 🎭 イベント 層) ----------
        void EventListPanel(JV map)
        {
            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField($"このマップの イベント ({map["events"].Count}こ)", EditorStyles.boldLabel);
            foreach (var ev in map["events"].Items)
            {
                var e2 = ev; bool on = ReferenceEquals(ev, selEv);
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Toggle(on, $"{ev["name"].Or("?")}  ({ev["x"].I}, {ev["y"].I})", EditorStyles.miniButtonLeft) && !on) Do(() => { selEv = e2; selCell = new Vector2Int(e2["x"].I, e2["y"].I); });
                if (GUILayout.Button("ひらく", EditorStyles.miniButtonRight, GUILayout.Width(48))) Do(() => OpenEvent(map, e2, false));
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField($"🎬 マップのイベント ({map["mevs"].Count}こ)", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("人や 物では ない、マップ そのものの イベント (マップに 入ったら じどうで / 並列処理)", EditorStyles.wordWrappedMiniLabel);
            foreach (var ev in map["mevs"].Items)
            {
                var e3 = ev; EditorGUILayout.BeginHorizontal();
                GUILayout.Label("🎬 " + ev["name"].Or("マップのイベント"), EditorStyles.miniButtonLeft);
                if (GUILayout.Button("ひらく", EditorStyles.miniButtonRight, GUILayout.Width(48))) Do(() => OpenEvent(map, e3, false));
                EditorGUILayout.EndHorizontal();
            }
            if (GUILayout.Button("＋ マップの イベントを つくる")) Do(() =>
            {
                Pushundo(); if (!map["mevs"].IsArr) map["mevs"] = JV.Arr();
                var ne = JV.Obj(); ne["id"] = Uid(); ne["name"] = "マップのイベント"; ne["mev"] = 1; ne["x"] = -1; ne["y"] = -1;
                var pg = NewPage(); pg["spr"] = "none"; pg["trig"] = "auto"; pg["through"] = true; ne["pages"] = JV.Arr(); ne["pages"].Add(pg);
                map["mevs"].Add(ne); OpenEvent(map, ne, true);
            });
            EditorGUILayout.HelpBox("マップの マスを\n・ダブルクリック: イベントを 作る / ひらく\n・クリック: えらぶ  ・ドラッグ: うごかす\n・右クリック: メニュー (コピー・はりつけ・けす…)\n\nキー: Enter ひらく / Delete けす\nCtrl+C コピー / Ctrl+V はりつけ", MessageType.None);
        }
        void EventKeys(JV map)
        {
            var e = Event.current;
            if (e.type != EventType.KeyDown || GUIUtility.keyboardControl != 0 || pickTarget != null) return;
            bool ctl = e.control || e.command;
            if ((e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) && selEv != null) { var ev = selEv; Do(() => OpenEvent(map, ev, false)); e.Use(); }
            else if ((e.keyCode == KeyCode.Delete || e.keyCode == KeyCode.Backspace) && selEv != null) { var ev = selEv; Do(() => DeleteEvent(map, ev)); e.Use(); }
            else if (ctl && e.keyCode == KeyCode.C && selEv != null) { evClip = selEv.Clone(); ShowNotification(new GUIContent("コピーしました")); e.Use(); }
            else if (ctl && e.keyCode == KeyCode.V && evClip != null && selCell != null) { var c = selCell.Value; Do(() => PasteEvent(map, c)); e.Use(); }
        }

        void EventMenu(JV map, Vector2Int c)
        {
            var m = new GenericMenu(); var ev = EventAt(map, c);
            if (ev == null) { m.AddItem(new GUIContent("🛠 イベント作成 (からっぽから)…"), false, () => Do(() => NewEventAt(map, c, null))); }
            else m.AddItem(new GUIContent("ひらく (編集)…"), false, () => Do(() => OpenEvent(map, ev, false)));
            if (ev == null) foreach (var t in L("templates").Items.Where(x => x[0].S != "blank"))
                {
                    var tt = t;
                    if (t[0].S == "enemy") { foreach (var en in P["enemies"].Items) { var ee = en; m.AddItem(new GUIContent("かんたん作成/" + t[1].S + "/" + ee["name"].S + (MonWalk(ee) == "" ? " (歩く絵なし)" : "")), false, () => Do(() => NewEventAt(map, c, SymbolEvent(ee)))); } continue; }
                    m.AddItem(new GUIContent("かんたん作成/" + t[1].S), false, () => Do(() => NewEventAt(map, c, tt[2], tt[0].S)));
                }
            // 部品箱 (Web 版と おなじ P.parts = [{ id, name, ev }])
            if (ev == null && P["parts"].IsArr) foreach (var q in P["parts"].Items) { var qq = q; m.AddItem(new GUIContent("部品箱/" + q["name"].S), false, () => Do(() => { var ne = AddEvent(map, c, qq["ev"]); ne["name"] = qq["ev"]["name"].S; })); }
            if (ev != null) m.AddItem(new GUIContent("部品箱に いれる"), false, () => Do(() => AddPart(ev)));
            if (P["parts"].IsArr && P["parts"].Count > 0) foreach (var q in P["parts"].Items) { var qq = q; m.AddItem(new GUIContent("部品箱から けす/" + q["name"].S), false, () => Do(() => P["parts"].Items.Remove(qq))); }
            m.AddSeparator("");
            if (ev != null) m.AddItem(new GUIContent("コピー"), false, () => { evClip = ev.Clone(); ShowNotification(new GUIContent("コピーしました")); });
            else m.AddDisabledItem(new GUIContent("コピー"));
            if (evClip != null && ev == null) m.AddItem(new GUIContent("はりつけ"), false, () => Do(() => PasteEvent(map, c)));
            else m.AddDisabledItem(new GUIContent("はりつけ"));
            if (ev != null) m.AddItem(new GUIContent("けす"), false, () => Do(() => DeleteEvent(map, ev)));
            else m.AddDisabledItem(new GUIContent("けす"));
            m.AddSeparator("");
            m.AddItem(new GUIContent("ここを スタート地点に"), false, () => Do(() => { var s = JV.Obj(); s["map"] = map["id"]; s["x"] = c.x; s["y"] = c.y; P["start"] = s; }));
            m.AddItem(new GUIContent("ここから テストプレイ"), false, () => Do(() => TestPlay(map["id"].S, c.x, c.y)));
            m.ShowAsContext();
        }

        JV AddEvent(JV map, Vector2Int c, JV tmpl)
        {
            Pushundo();
            var ev = tmpl.Clone(); ev["id"] = Uid(); ev["x"] = c.x; ev["y"] = c.y;
            foreach (var pg in ev["pages"].Items) foreach (var cmd in pg["cmds"].Items) FixIds(cmd);
            // 仲間テンプレートは このゲームの 仲間に あわせる
            foreach (var pg in ev["pages"].Items) foreach (var cmd in pg["cmds"].Items) if (cmd["c"].S == "join") { var a = P["actors"].Items.FirstOrDefault(x => x["id"].S == cmd["a"].S); if (a != null && pg["spr"].S != "none") pg["spr"] = a["spr"].Or(pg["spr"].S); }
            map["events"].Add(ev); selEv = ev; selCell = c; selPage = 0; selCmd = null; dirty = true;
            return ev;
        }
        /// <summary>マスに イベントを 作って すぐ ひらく (tmpl が null なら からっぽ)</summary>
        void NewEventAt(JV map, Vector2Int c, JV tmpl, string tk = null)
        {
            if (EventAt(map, c) != null) return;
            bool blank = tmpl == null;
            if (blank) { var pg = NewPage(); pg["spr"] = "none"; tmpl = JV.Obj(); tmpl["name"] = "イベント" + (map["events"].Count + 1); tmpl["pages"] = JV.Arr(); tmpl["pages"].Add(pg); }
            var ev = AddEvent(map, c, tmpl);
            if (tk != null && EZ_OF.TryGetValue(tk, out var ek)) { ev["easy"] = EzDef(ek, ev); ev["pages"] = EzBuild(ev["easy"]); }
            OpenEvent(map, ev, true);
        }
        void AddPart(JV ev)
        {
            if (!P["parts"].IsArr) P["parts"] = JV.Arr();
            var q = JV.Obj(); q["id"] = Uid(); q["name"] = ev["name"].S != "" ? ev["name"].S : "イベント";
            var dup = ev.Clone(); dup["x"] = 0; dup["y"] = 0; q["ev"] = dup; P["parts"].Add(q);
            ShowNotification(new GUIContent("部品箱に いれました"));
        }
        void PasteEvent(JV map, Vector2Int c)
        {
            if (evClip == null || EventAt(map, c) != null) return;
            var ev = AddEvent(map, c, evClip); ev["name"] = evClip["name"].S;
        }
        void DeleteEvent(JV map, JV ev)
        {
            if (!EditorUtility.DisplayDialog("RPGアトリエ", $"「{ev["name"].Or("?")}」を けしますか？", "けす", "やめる")) return;
            Pushundo(); map["events"].Items.Remove(ev); map["mevs"].Items.Remove(ev); if (ReferenceEquals(selEv, ev)) selEv = null;
            if (editWin != null && ReferenceEquals(editWin.ev, ev)) { editWin.ev = null; editWin.Close(); }
        }

        // ---------- イベントの 編集ウィンドウ ----------
        void OpenEvent(JV map, JV ev, bool isNew)
        {
            if (editWin != null) { if (ReferenceEquals(editWin.ev, ev)) { editWin.Focus(); return; } editWin.Close(); }
            if (!isNew) Pushundo();
            selEv = ev; selCell = new Vector2Int(ev["x"].I, ev["y"].I); selPage = 0; selCmd = null;
            var w = CreateInstance<EventEditWindow>();
            w.owner = this; w.map = map; w.ev = ev; w.backup = ev.ToJson(); w.isNew = isNew;
            w.titleContent = new GUIContent("イベントの 編集");
            w.minSize = new Vector2(760, 480);
            w.position = new Rect(position.x + 120, position.y + 60, 980, 640);
            editWin = w; w.ShowUtility();
        }
        internal void EditClosed(EventEditWindow w) { if (ReferenceEquals(editWin, w)) { editWin = null; Repaint(); } }
        void CancelEdit(EventEditWindow w)
        {
            var list = (w.ev["mev"].B ? w.map["mevs"] : w.map["events"]).Items; int i = list.FindIndex(x => ReferenceEquals(x, w.ev));
            if (i >= 0)
            {
                if (w.isNew) { list.RemoveAt(i); selEv = null; }
                else { var b = JV.Parse(w.backup); list[i] = b; selEv = b; }
            }
            dirty = true; w.ev = null; w.Close();
        }

        internal void EventEditorGUI(EventEditWindow w)
        {
            var map = w.map; var e = w.ev;
            if (P == null || !map["events"].Items.Concat(map["mevs"].Items).Any(x => ReferenceEquals(x, e))) { w.ev = null; w.Close(); return; }
            bool mev = e["mev"].B;
            if (!e["pages"].IsArr || e["pages"].Count == 0) { e["pages"] = JV.Arr(); e["pages"].Add(NewPage()); }
            if (!ReferenceEquals(selEv, e)) { selEv = e; selPage = 0; selCmd = null; }
            selPage = Mathf.Clamp(selPage, 0, e["pages"].Count - 1);
            if (w.ezMode < 0 && !mev && !EzOk(e) && e["pages"].Items.Any(q => q["cmds"].Count > 0))
                foreach (var z in EZK) { var d = EzDef(z.k, e); if (EzNorm(EzBuild(d)) == EzNorm(e["pages"])) { e["easy"] = d; break; } }
            if (w.ezMode < 0) w.ezMode = !mev && EzOk(e) ? 1 : 0; bool easy = w.ezMode == 1 && !mev;

            // ---- 上: 名前・ページ ----
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("名前", GUILayout.Width(32));
            var nn = EditorGUILayout.TextField(e["name"].S, GUILayout.Width(220)); if (nn != e["name"].S) { e["name"] = nn; dirty = true; }
            GUILayout.Space(12);
            EditorGUILayout.LabelField(mev ? "🎬 マップのイベント (場所なし)" : $"場所 ({e["x"].I}, {e["y"].I})", GUILayout.Width(mev ? 200 : 110));
            GUILayout.FlexibleSpace();
            if (!easy)
            {
            if (GUILayout.Button("新しいページ", EditorStyles.miniButtonLeft)) Do(() => { var pg = NewPage(); pg["spr"] = e["pages"][selPage]["spr"]; e["pages"].Add(pg); selPage = e["pages"].Count - 1; selCmd = null; });
            if (GUILayout.Button("ページを コピー", EditorStyles.miniButtonMid)) { pageClip = e["pages"][selPage].Clone(); ShowNotification(new GUIContent("ページを コピーしました")); }
            GUI.enabled = pageClip != null;
            if (GUILayout.Button("はりつけ", EditorStyles.miniButtonMid)) Do(() => { var pg = pageClip.Clone(); foreach (var c in pg["cmds"].Items) FixIds(c); e["pages"].Add(pg); selPage = e["pages"].Count - 1; selCmd = null; });
            GUI.enabled = e["pages"].Count > 1;
            if (GUILayout.Button("ページを けす", EditorStyles.miniButtonMid)) Do(() => { e["pages"].RemoveAt(selPage); selPage = Mathf.Max(0, selPage - 1); selCmd = null; });
            GUI.enabled = true;
            if (GUILayout.Button("ページを クリア", EditorStyles.miniButtonRight)) Do(() => { if (EditorUtility.DisplayDialog("RPGアトリエ", "このページを まっさらに しますか？", "クリア", "やめる")) { e["pages"][selPage] = NewPage(); selCmd = null; } });
            }
            EditorGUILayout.EndHorizontal();
            if (!mev)
            {
                int mi0 = easy ? 0 : 1, mi1 = GUILayout.Toolbar(mi0, new[] { "✨ かんたん作成", "🛠 イベント作成" }, GUILayout.Height(24));
                if (mi1 != mi0)
                {
                    if (mi1 == 1) Do(() => w.ezMode = 0);
                    else if (!EzOk(e) || EzSame(e) || EditorUtility.DisplayDialog("RPGアトリエ", "「イベント作成」で かえた ところは なくなり、かんたん作成の 形に もどります。よいですか？", "もどす", "やめる"))
                        Do(() => { w.ezMode = 1; if (EzOk(e)) { e["pages"] = EzBuild(e["easy"]); selPage = 0; selCmd = null; dirty = true; } });
                    GUI.FocusControl(null);
                }
            }
            if (easy) EasyGUI(w);
            else
            {
            var labels = Enumerable.Range(1, e["pages"].Count).Select(i => " " + i + " ").ToArray();
            int np = GUILayout.Toolbar(selPage, labels, GUILayout.Height(22)); if (np != selPage) Do(() => { selPage = np; selCmd = null; });
            var p = e["pages"][selPage];
            if (!p["cond"].IsObj) p["cond"] = JV.Obj();
            if (!p["cmds"].IsArr) p["cmds"] = JV.Arr();

            // ---- まんなか: 左に 設定 / 右に 実行内容 ----
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.BeginVertical(GUILayout.Width(330));
            w.scL = EditorGUILayout.BeginScrollView(w.scL);
            var c0 = p["cond"];
            if (p["mt"].IsNull) p["mt"] = p["chase"].B ? "chase" : p["walk"].B ? "rand" : "";
            if (p["spd"].IsNull) p["spd"] = 3; if (p["freq"].IsNull) p["freq"] = 3; if (p["pri"].IsNull) p["pri"] = "same";
            int etb = TabBar("evleft", new[] { "🧍 見た目・うごき・はじまり方", "🔑 でる条件" }); if (mev) etb = etb == 1 ? 1 : 0;
            if (etb == 1) Group("出現条件", () =>
            {
                // スイッチは いくつでも (ON / OFF)。ふるい sw / sw2 は swc に うつす
                if (!c0["swc"].IsArr) c0["swc"] = JV.Arr();
                foreach (var k0 in new[] { "sw", "sw2" }) if (c0[k0].I > 0) { var q0 = JV.Obj(); q0["n"] = c0[k0].I; q0["on"] = true; c0["swc"].Add(q0); c0.Remove(k0); }
                EditorGUILayout.LabelField("スイッチ (ぜんぶ あうと でる)", EditorStyles.miniBoldLabel);
                for (int qi = 0; qi < c0["swc"].Count; qi++)
                {
                    var q = c0["swc"][qi]; int qq = qi;
                    EditorGUILayout.BeginHorizontal();
                    if (q["n"].I == -1) q["n"] = NewSwitch();
                    var sl = SwList("(えらぶ)"); int cur = Mathf.Max(0, sl.FindIndex(x => x.v.I == q["n"].I));
                    int ni = EditorGUILayout.Popup(cur, sl.Select(x => x.n).ToArray()); if (ni != cur) { var nv = sl[ni].v.I; Do(() => q["n"] = nv); }
                    int on = (!q["on"].IsNull && !q["on"].B) ? 1 : 0, non = EditorGUILayout.Popup(on, new[] { "が ON", "が OFF" }, GUILayout.Width(70)); if (non != on) Do(() => q["on"] = non == 0);
                    if (GUILayout.Button("✕", GUILayout.Width(24))) Do(() => c0["swc"].RemoveAt(qq));
                    EditorGUILayout.EndHorizontal();
                    if (q["n"].I > 0) NameEdit("swNames", q["n"].I);
                }
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("＋ スイッチの 条件を ふやす", EditorStyles.miniButtonLeft)) Do(() => { var nq = JV.Obj(); nq["n"] = 0; nq["on"] = true; c0["swc"].Add(nq); });
                if (GUILayout.Button("＋ あたらしい スイッチで", EditorStyles.miniButtonRight)) Do(() => { var nq = JV.Obj(); nq["n"] = NewSwitch(); nq["on"] = true; c0["swc"].Add(nq); });
                EditorGUILayout.EndHorizontal();
                // 変数も いくつでも (数か ほかの 変数と くらべる)。ふるい v / vc / vv は vrc に うつす
                if (!c0["vrc"].IsArr) c0["vrc"] = JV.Arr();
                if (c0["v"].I > 0) { var v0 = JV.Obj(); v0["n"] = c0["v"].I; v0["cmp"] = c0["vc"].Or("ge"); v0["val"] = c0["vv"].I; c0["vrc"].Add(v0); }
                c0.Remove("v"); c0.Remove("vc"); c0.Remove("vv");
                EditorGUILayout.LabelField("変数 (ぜんぶ あうと でる)", EditorStyles.miniBoldLabel);
                var vl = VarList("(えらぶ)"); var cmps = Pairs(L("vcmp")); var refs = new List<(JV v, string n)> { (0, "数") }; refs.AddRange(VarList().Skip(1).Select(x => (x.v, "変数 " + x.n)));
                for (int qi = 0; qi < c0["vrc"].Count; qi++)
                {
                    var q = c0["vrc"][qi]; int qq = qi;
                    EditorGUILayout.BeginHorizontal();
                    int c1 = Mathf.Max(0, vl.FindIndex(x => x.v.I == q["n"].I)), n1 = EditorGUILayout.Popup(c1, vl.Select(x => x.n).ToArray()); if (n1 != c1) { var nv = vl[n1].v.I; Do(() => q["n"] = nv); }
                    if (GUILayout.Button("✕", GUILayout.Width(24))) Do(() => c0["vrc"].RemoveAt(qq));
                    EditorGUILayout.EndHorizontal();
                    if (q["n"].I > 0) NameEdit("varNames", q["n"].I);
                    EditorGUILayout.BeginHorizontal();
                    string cm = q["cmp"].Or("ge"); int c2 = Mathf.Max(0, cmps.FindIndex(x => x.v.S == cm)), n2 = EditorGUILayout.Popup(c2, cmps.Select(x => x.n).ToArray(), GUILayout.Width(100)); if (n2 != c2) { var nv = cmps[n2].v.S; Do(() => q["cmp"] = nv); }
                    int c3 = Mathf.Max(0, refs.FindIndex(x => x.v.I == q["ref"].I)), n3 = EditorGUILayout.Popup(c3, refs.Select(x => x.n).ToArray(), GUILayout.Width(120)); if (n3 != c3) { var nv = refs[n3].v.I; Do(() => q["ref"] = nv); }
                    if (q["ref"].I <= 0) { int cv = q["val"].I, nv2 = EditorGUILayout.IntField(cv, GUILayout.Width(60)); if (nv2 != cv) Do(() => q["val"] = nv2); }
                    EditorGUILayout.EndHorizontal();
                }
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("＋ 変数の 条件を ふやす", EditorStyles.miniButtonLeft)) Do(() => { var nq = JV.Obj(); nq["n"] = 0; nq["cmp"] = "ge"; nq["val"] = 0; c0["vrc"].Add(nq); });
                if (GUILayout.Button("＋ あたらしい 変数で", EditorStyles.miniButtonRight)) Do(() => { var nq = JV.Obj(); nq["n"] = NewVar(); nq["cmp"] = "ge"; nq["val"] = 0; c0["vrc"].Add(nq); });
                EditorGUILayout.EndHorizontal();
                BoolF("セルフスイッチが ON", c0, "self");
                if (c0["self"].B) { EditorGUI.indentLevel++; PopupJV("どの セルフスイッチ", c0, "selfK", Pairs(L("selfk"))); if (c0["selfK"].IsNull) c0["selfK"] = "A"; EditorGUI.indentLevel--; }
                PopupJV("アイテムを もっている", c0, "item", IdList("items", "(なし)"));
                PopupJV("仲間に いる", c0, "actor", IdList("actors", "(なし)"));
            });
            if (mev)
            {
                if (etb == 0)
                {
                p["spr"] = "none"; p["through"] = true; if (p["trig"].S != "auto" && p["trig"].S != "para") p["trig"] = "auto";
                Group("トリガー (はじまり方)", () => PopupJV("はじまり方", p, "trig", new List<(JV, string)> { ("auto", "マップに 入ったら じどうで (1回)"), ("para", "並列処理 (マップに いる あいだ ずっと)") }));
                EditorGUILayout.HelpBox("「じどうで」は マップに 入ったとき (と、条件が かわって この ページに なったとき) に 1回 うごきます。", MessageType.None);
                }
            }
            else if (etb == 0) {
            Group("画像", () =>
            {
                SpriteField("見た目", p, "spr");
                var r = GUILayoutUtility.GetRect(96, 96, GUILayout.Width(96), GUILayout.Height(96));
                EditorGUI.DrawRect(r, new Color(0.15f, 0.15f, 0.18f)); DrawSpriteIn(r, p["spr"].S, p["dir"].I);
                PopupJV("むき", p, "dir", new List<(JV, string)> { (0, "下"), (1, "左"), (2, "右"), (3, "上") });
            });
            Group("自律移動 (うごき方)", () =>
            {
                PopupJV("うごき方", p, "mt", Pairs(L("mtypes")));
                string mt = p["mt"].S;
                if (mt == "route") RouteField("くりかえす ルート", p, "mroute");
                if (mt != "")
                {
                    PopupJV("はやさ", p, "spd", Pairs(L("lv5")));
                    PopupJV("うごく 回数", p, "freq", Pairs(L("fq5")));
                }
                if (mt == "chase" || mt == "flee") BoolF("とおくに いる時は うろうろ", p, "walk");
            });
            Group("オプション", () =>
            {
                PopupJV("主人公との かさなり", p, "pri", Pairs(L("pris")));
                BoolF("とまっていても 足ぶみ する", p, "step");
                BoolF("むきを かえない (ふりむかない)", p, "fix");
                BoolF("すりぬけられる", p, "through");
            });
            Group("トリガー (はじまり方)", () => PopupJV("はじまり方", p, "trig", Pairs(L("trig"))));
            }
            EditorGUILayout.HelpBox("ページは うしろ (右) ほど 強い。条件に あう いちばん うしろの ページが つかわれます。", MessageType.None);
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("実行内容 (すること)", EditorStyles.boldLabel);
            w.scR = EditorGUILayout.BeginScrollView(w.scR);
            CmdList(p["cmds"], 0, map);
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();
            }

            // ---- 下: OK / キャンセル ----
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("▶ ここから テストプレイ", GUILayout.Width(170), GUILayout.Height(26))) { int x = e["x"].I, y = Math.Min(map["h"].I - 1, e["y"].I + 1); Do(() => TestPlay(map["id"].S, x, y)); }
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("OK", GUILayout.Width(90), GUILayout.Height(26))) Do(() => { if (EzOk(e) && !EzSame(e)) e.Remove("easy"); dirty = true; w.Close(); });
            if (GUILayout.Button("キャンセル", GUILayout.Width(90), GUILayout.Height(26))) Do(() => CancelEdit(w));
            if (GUILayout.Button("適用", GUILayout.Width(70), GUILayout.Height(26))) Do(() => { w.backup = e.ToJson(); w.isNew = false; dirty = true; ShowNotification(new GUIContent("適用しました")); });
            EditorGUILayout.EndHorizontal();

            Flush();
        }
        static void Group(string title, Action body)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
            body();
            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(2);
        }
        /// <summary>歩くモンスター: 近づくと 追いかけてきて、ふれると 戦闘。勝つと きえる (editor.js の symbolEvent と おなじ)</summary>
        static string MonWalk(JV e) { var art = e["art"].S; if (!art.StartsWith("pc:")) return ""; var k = art.Substring(3); return L("monw").Items.Any(x => x[0].S == k) ? art : ""; }
        static JV SymbolEvent(JV e)
        {
            var pg = NewPage(); var w = MonWalk(e); pg["spr"] = w != "" ? w : "c:ghostc"; pg["trig"] = "evtouch"; pg["mt"] = "chase"; pg["walk"] = true; pg["spd"] = 3; pg["freq"] = 3; pg["step"] = true;
            var b = JV.Obj(); b["c"] = "battle"; b["en"] = JV.Arr(); b["en"].Add(e["id"].S); pg["cmds"].Add(b);
            var er = JV.Obj(); er["c"] = "erase"; pg["cmds"].Add(er);
            var ev = JV.Obj(); ev["name"] = e["name"].Or("モンスター"); ev["pages"] = JV.Arr(); ev["pages"].Add(pg); return ev;
        }
        static JV NewPage()
        {
            var p = JV.Obj(); var c = JV.Obj(); c["sw"] = 0; c["self"] = false; c["item"] = ""; p["cond"] = c;
            p["spr"] = "c:man"; p["trig"] = "talk"; p["walk"] = false; p["dir"] = 0; p["cmds"] = JV.Arr(); return p;
        }
    }
}
