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
        int mi, layer, tool, curTile = 1; float zoom = 2; bool grid = true;
        JV selEv; int selPage;
        Vector2Int? dragStart; Vector2Int dragCur; bool dragging, movingEv;
        readonly List<string> undo = new List<string>();
        // 場所えらび
        JV pickTarget; int pickBackTab, pickBackMap;
        static readonly string[] LAYERS = { "下の層 (地面)", "上の層 (木・家)", "イベント" };
        static readonly string[] TOOLS = { "✏️ ペン", "▭ 四角", "🪣 ぬる", "💧 スポイト" };
        static readonly string[] ENC = { "でない", "すこし", "ふつう", "おおい" };

        JV CurMap => P == null || P["maps"].Count == 0 ? null : P["maps"][Mathf.Clamp(mi, 0, P["maps"].Count - 1)];

        void StartPick(JV target)
        {
            pickTarget = target; pickBackTab = tab; pickBackMap = mi; tab = 0;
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
            EditorGUILayout.BeginHorizontal();
            // ---- 左: マップ・道具・パレット ----
            EditorGUILayout.BeginVertical(GUILayout.Width(250));
            sc0 = EditorGUILayout.BeginScrollView(sc0);
            MapList(); MapSettings(map);
            EditorGUILayout.Space(4);
            int nl = GUILayout.SelectionGrid(layer, LAYERS, 1); if (nl != layer) Do(() => { layer = nl; if (layer == 1 && curTile != 0 && !(G.tileInfo.TryGetValue(curTile, out var ti) && ti.id >= 30)) curTile = 0; if (layer == 0 && curTile < 1) curTile = 1; });
            if (layer < 2) { int nt = GUILayout.SelectionGrid(tool, TOOLS, 2); if (nt != tool) Do(() => tool = nt); Palette(); }
            else EditorGUILayout.HelpBox("マップを クリック: えらぶ\nドラッグ: うごかす\nダブルクリック / 右クリック: 作る", MessageType.None);
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("大きさ", GUILayout.Width(40)); zoom = GUILayout.HorizontalSlider(zoom, 1, 4); grid = GUILayout.Toggle(grid, "線", GUILayout.Width(36));
            EditorGUILayout.EndHorizontal();
            GUI.enabled = undo.Count > 0; if (GUILayout.Button($"↶ もどす ({undo.Count})")) Do(Undo); GUI.enabled = true;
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
            MapCanvas(map);
            EditorGUILayout.EndVertical();
            // ---- 右: イベント ----
            if (layer == 2 && pickTarget == null)
            {
                EditorGUILayout.BeginVertical(GUILayout.Width(400));
                sc1 = EditorGUILayout.BeginScrollView(sc1);
                EventPanel(map);
                EditorGUILayout.EndScrollView();
                EditorGUILayout.EndVertical();
            }
            EditorGUILayout.EndHorizontal();
        }
        void EndPick() { pickTarget = null; tab = pickBackTab; mi = pickBackMap; }

        void MapList()
        {
            EditorGUILayout.LabelField("マップ", EditorStyles.boldLabel);
            var maps = P["maps"];
            for (int i = 0; i < maps.Count; i++)
            {
                int ii = i; var st = new GUIStyle(EditorStyles.miniButton) { alignment = TextAnchor.MiddleLeft, fontStyle = i == mi ? FontStyle.Bold : FontStyle.Normal };
                if (GUILayout.Toggle(i == mi, $"{(P["start"]["map"].S == maps[i]["id"].S ? "🏁 " : "")}{maps[i]["name"].S}  ({maps[i]["w"].I}×{maps[i]["h"].I})", st) && i != mi) Do(() => { mi = ii; selEv = null; selCmd = null; });
            }
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("＋ 新しく"))
            {
                var gm = new GenericMenu();
                foreach (var (fill, nm) in new[] { (1, "草"), (4, "砂"), (16, "雪"), (9, "石の床"), (10, "木の床"), (17, "洞くつの床"), (5, "水"), (20, "やみ") })
                    gm.AddItem(new GUIContent("はじめの地面/" + nm), false, () => Do(() =>
                    {
                        var m = NewMap("マップ" + (maps.Count + 1), 20, 15, fill);
                        if (fill == 17) { m["bgm"] = "dungeon"; m["bbg"] = "cave"; }
                        if (fill == 9 || fill == 10) m["bgm"] = "town";
                        maps.Add(m); mi = maps.Count - 1; selEv = null;
                    }));
                gm.ShowAsContext();
            }
            if (GUILayout.Button("⧉ コピー")) Do(() => { var m = CurMap.Clone(); m["id"] = Uid(); m["name"] = m["name"].S + " のコピー"; foreach (var e in m["events"].Items) e["id"] = Uid(); maps.Items.Insert(mi + 1, m); mi++; });
            GUI.enabled = maps.Count > 1;
            if (GUILayout.Button("🗑 けす")) Do(() => { if (EditorUtility.DisplayDialog("RPGアトリエ", $"「{CurMap["name"].S}」を けしますか？", "けす", "やめる")) { maps.RemoveAt(mi); mi = Mathf.Max(0, mi - 1); selEv = null; } });
            GUI.enabled = true;
            EditorGUILayout.EndHorizontal();
        }
        int newW, newH; string sizeFor;
        void MapSettings(JV map)
        {
            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("このマップの 設定", EditorStyles.boldLabel);
            TextF("名前", map, "name");
            if (sizeFor != map["id"].S) { sizeFor = map["id"].S; newW = map["w"].I; newH = map["h"].I; }
            EditorGUILayout.BeginHorizontal();
            newW = Mathf.Clamp(EditorGUILayout.IntField("よこ × たて", newW), 5, 500); newH = Mathf.Clamp(EditorGUILayout.IntField(newH, GUILayout.Width(40)), 5, 500);
            GUI.enabled = newW != map["w"].I || newH != map["h"].I;
            if (GUILayout.Button("変える", GUILayout.Width(50))) { int w = newW, h = newH; Do(() => { Pushundo(); Resize(map, w, h); }); }
            GUI.enabled = true;
            EditorGUILayout.EndHorizontal();
            PopupJV("BGM", map, "bgm", Pairs(L("bgms")));
            PopupJV("戦闘の背景", map, "bbg", Pairs(L("bbgs")));
            var enc = map["enc"];
            PopupJV("敵が でる", enc, "rate", ENC.Select((s, i) => ((JV)i, s)).ToList());
            if (enc["rate"].I > 0) { MultiF("でてくる敵", enc, "list", "enemies"); IntF("敵の レベル (0=そのまま)", enc, "lv", 0, 99); }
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

        void Palette()
        {
            EditorGUILayout.LabelField(layer == 0 ? "地面の タイル" : "上に のせる タイル", EditorStyles.boldLabel);
            var list = G.tileInfo.Values.Where(t => layer == 0 ? t.id < 30 : t.id >= 30).OrderBy(t => t.id).ToList();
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
                if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition)) { int sel = id; Do(() => { curTile = sel; if (tool == 3) tool = 0; }); Event.current.Use(); }
            }
            string nm = curTile == 0 ? "なし (けす)" : G.tileInfo.TryGetValue(curTile, out var t2) ? t2.name + (t2.pass ? "" : " (とおれない)") : "?";
            GUI.Label(new Rect(area.x, area.yMax - 16, area.width, 16), "えらんでいる: " + nm, EditorStyles.miniLabel);
        }

        // ---------- マップの絵と マウス ----------
        void MapCanvas(JV map)
        {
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
                            GUI.color = layer == 0 && lk == "L1" ? new Color(1, 1, 1, 0.5f) : Color.white;
                            GUI.DrawTextureWithTexCoords(r, G.tiles, new Rect(0.01f / tw, 1 - (ti.row + 1) * 16f / th + 0.01f / th, 15.98f / tw, 15.98f / th));
                        }
                GUI.color = Color.white;
                // イベント
                foreach (var ev in map["events"].Items)
                {
                    var r = new Rect(area.x + ev["x"].I * ts, area.y + ev["y"].I * ts, ts, ts); var pg = ev["pages"][0]; string spr = pg["spr"].S;
                    if (spr != "" && spr != "none") { var rr = spr.StartsWith("pc:") ? new Rect(r.x - ts * 0.2f, r.y - ts * 0.75f, ts * 1.4f, ts * 1.75f) : r; DrawSpriteIn(rr, spr, pg["dir"].I); }
                    else EditorGUI.DrawRect(new Rect(r.x + 2, r.y + 2, ts - 4, ts - 4), new Color(1, 0.9f, 0.5f, layer == 2 ? 0.55f : 0.3f));
                    if (layer == 2) Frame(r, ReferenceEquals(ev, selEv) ? Color.yellow : new Color(1, 1, 1, 0.5f), ReferenceEquals(ev, selEv) ? 2 : 1);
                }
                // スタート地点
                if (P["start"]["map"].S == map["id"].S) { var r = new Rect(area.x + P["start"]["x"].I * ts, area.y + P["start"]["y"].I * ts, ts, ts); Frame(r, new Color(0.3f, 1, 0.4f), 2); GUI.Label(r, "S", new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(0.3f, 1, 0.4f) } }); }
                if (pickTarget != null && pickTarget["map"].S == map["id"].S) Frame(new Rect(area.x + pickTarget["x"].I * ts, area.y + pickTarget["y"].I * ts, ts, ts), Color.cyan, 2);
                if (grid && zoom >= 1.5f) { var gc = new Color(1, 1, 1, 0.08f); for (int x = x0; x <= x1; x++) EditorGUI.DrawRect(new Rect(area.x + x * ts, area.y + y0 * ts, 1, (y1 - y0) * ts), gc); for (int y = y0; y <= y1; y++) EditorGUI.DrawRect(new Rect(area.x + x0 * ts, area.y + y * ts, (x1 - x0) * ts, 1), gc); }
                if (dragging && tool == 1 && dragStart != null && layer < 2) { var a = dragStart.Value; Frame(new Rect(area.x + Mathf.Min(a.x, dragCur.x) * ts, area.y + Mathf.Min(a.y, dragCur.y) * ts, (Mathf.Abs(a.x - dragCur.x) + 1) * ts, (Mathf.Abs(a.y - dragCur.y) + 1) * ts), Color.yellow, 2); }
                if (area.Contains(e.mousePosition)) { var c = Cell(e.mousePosition); Frame(new Rect(area.x + c.x * ts, area.y + c.y * ts, ts, ts), new Color(1, 1, 1, 0.9f), 1); }
            }
            if (area.Contains(e.mousePosition) || dragging)
            {
                var c = Cell(e.mousePosition);
                if (e.type == EventType.MouseDown && e.button == 1) { CellMenu(map, c); e.Use(); }
                else if (e.type == EventType.MouseDown && e.button == 0)
                {
                    if (pickTarget != null) { var t = pickTarget; t["map"] = map["id"]; t["x"] = c.x; t["y"] = c.y; dirty = true; Do(EndPick); }
                    else if (layer == 2)
                    {
                        var ev = EventAt(map, c);
                        if (e.clickCount == 2 && ev == null) TemplateMenu(map, c);
                        else { Do(() => { if (!ReferenceEquals(selEv, ev)) { selEv = ev; selPage = 0; selCmd = null; } }); if (ev != null) { Pushundo(); movingEv = true; dragging = true; } }
                    }
                    else
                    {
                        Pushundo(); dragging = true; dragStart = c; dragCur = c;
                        if (tool == 0) Paint(map, c.x, c.y); if (tool == 2) Flood(map, c.x, c.y); if (tool == 3) Pick(map, c);
                    }
                    e.Use();
                }
                else if (e.type == EventType.MouseDrag && dragging)
                {
                    if (movingEv && selEv != null) { if ((selEv["x"].I != c.x || selEv["y"].I != c.y) && EventAt(map, c) == null) { selEv["x"] = c.x; selEv["y"] = c.y; dirty = true; } }
                    else { if (tool == 0) Paint(map, c.x, c.y); dragCur = c; }
                    e.Use(); Repaint();
                }
                else if (e.type == EventType.MouseUp && dragging)
                {
                    if (!movingEv && tool == 1 && dragStart != null) { var a = dragStart.Value; for (int y = Mathf.Min(a.y, c.y); y <= Mathf.Max(a.y, c.y); y++) for (int x = Mathf.Min(a.x, c.x); x <= Mathf.Max(a.x, c.x); x++) Paint(map, x, y); }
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
            foreach (var t in L("templates").Items) { var tt = t; m.AddItem(new GUIContent("ここに イベントを作る/" + t[1].S), false, () => Do(() => AddEvent(map, c, tt[2]))); }
            var ev = EventAt(map, c);
            if (ev != null) { m.AddSeparator(""); m.AddItem(new GUIContent("この イベントを けす"), false, () => Do(() => { Pushundo(); map["events"].Items.Remove(ev); if (ReferenceEquals(selEv, ev)) selEv = null; })); }
            m.ShowAsContext();
        }
        void TemplateMenu(JV map, Vector2Int c)
        {
            var m = new GenericMenu();
            foreach (var t in L("templates").Items) { var tt = t; m.AddItem(new GUIContent(t[1].S), false, () => Do(() => AddEvent(map, c, tt[2]))); }
            m.ShowAsContext();
        }
        void AddEvent(JV map, Vector2Int c, JV tmpl)
        {
            Pushundo();
            var ev = tmpl.Clone(); ev["id"] = Uid(); ev["x"] = c.x; ev["y"] = c.y;
            foreach (var pg in ev["pages"].Items) foreach (var cmd in pg["cmds"].Items) FixIds(cmd);
            // 仲間テンプレートは このゲームの 仲間に あわせる
            foreach (var pg in ev["pages"].Items) foreach (var cmd in pg["cmds"].Items) if (cmd["c"].S == "join") { var a = P["actors"].Items.FirstOrDefault(x => x["id"].S == cmd["a"].S); if (a != null && pg["spr"].S != "none") pg["spr"] = a["spr"].Or(pg["spr"].S); }
            map["events"].Add(ev); selEv = ev; selPage = 0; selCmd = null; layer = 2;
        }

        // ---------- イベントの 中身 ----------
        void EventPanel(JV map)
        {
            if (selEv == null || !map["events"].Items.Contains(selEv))
            {
                EditorGUILayout.HelpBox("イベントを クリックして えらんでね。\n空いている マスを ダブルクリックすると 新しく 作れます。", MessageType.Info);
                EditorGUILayout.LabelField($"このマップの イベント: {map["events"].Count}こ", EditorStyles.boldLabel);
                foreach (var ev in map["events"].Items) { var e2 = ev; if (GUILayout.Button($"{ev["name"].Or("?")}  ({ev["x"].I}, {ev["y"].I})", EditorStyles.miniButton)) Do(() => { selEv = e2; selPage = 0; selCmd = null; }); }
                return;
            }
            var e = selEv;
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("イベント", EditorStyles.boldLabel);
            if (GUILayout.Button("⧉ コピー", GUILayout.Width(70))) Do(() => { Pushundo(); var c = e.Clone(); c["id"] = Uid(); c["x"] = Mathf.Min(map["w"].I - 1, e["x"].I + 1); map["events"].Add(c); selEv = c; });
            if (GUILayout.Button("🗑 けす", GUILayout.Width(60))) Do(() => { Pushundo(); map["events"].Items.Remove(e); selEv = null; selCmd = null; });
            EditorGUILayout.EndHorizontal();
            TextF("名前", e, "name");
            EditorGUILayout.LabelField("場所", $"({e["x"].I}, {e["y"].I})  ドラッグで うごかせます");
            if (!e["pages"].IsArr || e["pages"].Count == 0) { Do(() => { e["pages"] = JV.Arr(); e["pages"].Add(NewPage()); }); return; }
            selPage = Mathf.Clamp(selPage, 0, e["pages"].Count - 1);
            EditorGUILayout.Space(4);
            EditorGUILayout.BeginHorizontal();
            var labels = Enumerable.Range(1, e["pages"].Count).Select(i => "ページ" + i).ToArray();
            int np = GUILayout.Toolbar(selPage, labels); if (np != selPage) Do(() => { selPage = np; selCmd = null; });
            if (GUILayout.Button("＋", GUILayout.Width(24))) Do(() => { var pg = e["pages"][selPage].Clone(); pg["cmds"] = JV.Arr(); e["pages"].Add(pg); selPage = e["pages"].Count - 1; });
            GUI.enabled = e["pages"].Count > 1; if (GUILayout.Button("−", GUILayout.Width(24))) Do(() => { e["pages"].RemoveAt(selPage); selPage = Mathf.Max(0, selPage - 1); }); GUI.enabled = true;
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.HelpBox("いちばん 右の ページから じゅんに しらべて、条件に あう ページが うごきます。", MessageType.None);
            var p = e["pages"][selPage];
            PageForm(p);
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("うごき (コマンド)", EditorStyles.boldLabel);
            if (!p["cmds"].IsArr) { Do(() => p["cmds"] = JV.Arr()); return; }
            CmdList(p["cmds"], 0, map);
        }
        static JV NewPage()
        {
            var p = JV.Obj(); var c = JV.Obj(); c["sw"] = 0; c["self"] = false; c["item"] = ""; p["cond"] = c;
            p["spr"] = "c:man"; p["trig"] = "talk"; p["walk"] = false; p["dir"] = 0; p["cmds"] = JV.Arr(); return p;
        }
        void PageForm(JV p)
        {
            SpriteField("見た目", p, "spr");
            PopupJV("はじまり方", p, "trig", Pairs(L("trig")));
            PopupJV("むき", p, "dir", new List<(JV, string)> { (0, "下"), (1, "左"), (2, "右"), (3, "上") });
            BoolF("うろうろ 歩く", p, "walk");
            BoolF("主人公を おいかける", p, "chase");
            BoolF("すりぬけられる", p, "through");
            BoolF("むきを かえない", p, "fix");
            if (!p["cond"].IsObj) { Do(() => p["cond"] = JV.Obj()); return; }
            var c = p["cond"];
            EditorGUILayout.LabelField("このページの 条件", EditorStyles.miniBoldLabel);
            EditorGUI.indentLevel++;
            PopupJV("スイッチが ON", c, "sw", SwList());
            BoolF("セルフスイッチが ON", c, "self");
            PopupJV("アイテムを もっている", c, "item", IdList("items", "(なし)"));
            EditorGUILayout.BeginHorizontal(); PopupJV("変数が", c, "v", VarList()); if (c["v"].I > 0) { GUILayout.Label("が", GUILayout.Width(16)); IntF("", c, "vv"); GUILayout.Label("以上", GUILayout.Width(30)); } EditorGUILayout.EndHorizontal();
            PopupJV("仲間に いる", c, "actor", IdList("actors", "(なし)"));
            EditorGUI.indentLevel--;
        }
    }
}
