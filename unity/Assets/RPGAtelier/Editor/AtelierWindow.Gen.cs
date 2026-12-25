// RPGアトリエ for Unity — エディタ: ゲームの 健康診断・マップ自動生成・マップの 大きさ (Web 版 healthCheck / genMap と おなじ)
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace RPGAtelier.Tools
{
    public partial class AtelierWindow
    {
        // ================= 健康診断 =================
        bool showHealth; string hcOnly = ""; Vector2 scH; List<HC> hcList;
        class HC { public string lv, cat, t; public JV map, ev, ce; }

        bool PassAt(JV m, int x, int y)
        {
            int w = m["w"].I, h = m["h"].I; if (x < 0 || y < 0 || x >= w || y >= h) return false;
            int a = m["L0"][y * w + x].I, b = m["L1"][y * w + x].I;
            if (!G.tileInfo.TryGetValue(a, out var ta) || !ta.pass) return false;
            return !(b != 0 && G.tileInfo.TryGetValue(b, out var tb) && !tb.pass);
        }

        List<HC> HealthCheck()
        {
            var o = new List<HC>();
            void Add(string lv, string cat, string t, JV map = null, JV ev = null, JV ce = null) => o.Add(new HC { lv = lv, cat = cat, t = t, map = map, ev = ev, ce = ce });
            var M = P["maps"].Items.ToDictionary(m => m["id"].S, m => m);
            string Where(Hit x) => x.ce != null ? $"⚙️ コモン「{x.ce["name"].S}」" : $"{x.map["name"].S} ({x.ev["x"].I}, {x.ev["y"].I}) {x.ev["name"].Or("イベント")}";
            var ids = new Func<string, HashSet<string>>(k => new HashSet<string>(P[k].Items.Select(i => i["id"].S)));
            var IT = ids("items"); var EN = ids("enemies"); var AC = ids("actors"); var CE = ids("commons");
            var swSet = new Dictionary<int, Hit>(); var swUse = new Dictionary<int, Hit>(); var vSet = new Dictionary<int, Hit>(); var vUse = new Dictionary<int, Hit>(); var swN = new Dictionary<int, int>(); var vN = new Dictionary<int, int>();
            EachField(x =>
            {
                var v = x.o[x.k]; var c = x.c ?? JV.Obj(); string cc = c["c"].S;
                if (x.t == "pos" && cc == "move")
                {
                    if (!M.TryGetValue(c["map"].S, out var m)) Add("err", "🚪 場所移動", "行き先の マップが ありません — " + Where(x), x.map, x.ev, x.ce);
                    else if (c["x"].I < 0 || c["y"].I < 0 || c["x"].I >= m["w"].I || c["y"].I >= m["h"].I) Add("err", "🚪 場所移動", $"行き先が マップの そとです ({m["name"].S} {c["x"].I}, {c["y"].I}) — " + Where(x), x.map, x.ev, x.ce);
                    else if (!PassAt(m, c["x"].I, c["y"].I) && !m["events"].Items.Any(e => e["x"].I == c["x"].I && e["y"].I == c["y"].I)) Add("warn", "🚪 場所移動", $"行き先が 通れない マスです ({m["name"].S} {c["x"].I}, {c["y"].I}) — " + Where(x), x.map, x.ev, x.ce);
                }
                if (x.t == "sw" && v.I > 0) { if (!x.cond && cc == "sw") swSet[v.I] = x; else { if (!swUse.ContainsKey(v.I)) swUse[v.I] = x; swN[v.I] = (swN.TryGetValue(v.I, out var q) ? q : 0) + 1; } }
                if (x.t == "var" && v.I > 0) { if (!x.cond && cc == "var" && x.k == "n") vSet[v.I] = x; else { if (!vUse.ContainsKey(v.I)) vUse[v.I] = x; vN[v.I] = (vN.TryGetValue(v.I, out var q) ? q : 0) + 1; } }
                if ((x.t == "item" || x.t == "itemn") && v.IsStr && v.S != "" && !IT.Contains(v.S)) Add("err", "🎁 アイテム", "けされた アイテムを つかっています — " + Where(x), x.map, x.ev, x.ce);
                if (x.t == "enemies" && v.IsArr && v.Items.Any(i => !EN.Contains(i.S))) Add("err", "👾 敵", "けされた 敵が でてきます — " + Where(x), x.map, x.ev, x.ce);
                if (x.t == "enemies" && v.IsArr && cc == "battle" && v.Count == 0) Add("warn", "⚔️ 戦闘", "でてくる 敵が えらばれて いません — " + Where(x), x.map, x.ev, x.ce);
                if (x.t == "actor" && v.IsStr && v.S != "" && !AC.Contains(v.S)) Add("err", "👤 仲間", "けされた 仲間を つかっています — " + Where(x), x.map, x.ev, x.ce);
                if (cc == "common" && x.k == "id" && (v.S == "" || !CE.Contains(v.S))) Add("err", "⚙️ コモン", "よびだす コモンイベントが ありません — " + Where(x), x.map, x.ev, x.ce);
                if (cc == "msg" && x.k == "text" && v.S.Trim() == "") Add("warn", "💬 会話", "せりふが からっぽです — " + Where(x), x.map, x.ev, x.ce);
                if (x.t == "pic" && v.IsStr && v.S != "" && !P["images"].Has(v.S)) Add("err", "🖼 画像", "けされた 画像を つかっています — " + Where(x), x.map, x.ev, x.ce);
            });
            string SwN(int n) => $"[{n}] {P["swNames"][n.ToString()].Or("スイッチ" + n)}"; string VN(int n) => $"[{n}] {P["varNames"][n.ToString()].Or("変数" + n)}";
            foreach (var kv in swUse) if (!swSet.ContainsKey(kv.Key)) Add("warn", "🔘 スイッチ", $"「{SwN(kv.Key)}」は どこでも ONに ならないので、この 条件は ずっと みたされません ({swN[kv.Key]}か所)", kv.Value.map, kv.Value.ev, kv.Value.ce);
            foreach (var kv in swSet) if (!swUse.ContainsKey(kv.Key)) Add("tip", "🔘 スイッチ", $"「{SwN(kv.Key)}」は ONに するだけで、どこにも つかわれて いません", kv.Value.map, kv.Value.ev, kv.Value.ce);
            foreach (var kv in vUse) if (!vSet.ContainsKey(kv.Key)) Add("tip", "🔢 変数", $"「{VN(kv.Key)}」は どこでも かわりません ({vN[kv.Key]}か所で つかっています)", kv.Value.map, kv.Value.ev, kv.Value.ce);
            foreach (var kv in vSet) if (!vUse.ContainsKey(kv.Key)) Add("tip", "🔢 変数", $"「{VN(kv.Key)}」は かえるだけで、どこにも つかわれて いません", kv.Value.map, kv.Value.ev, kv.Value.ce);
            // はじまり
            M.TryGetValue(P["start"]["map"].S, out var sm);
            if (sm == null) Add("err", "🏁 はじまり", "スタートの マップが ありません");
            else if (!PassAt(sm, P["start"]["x"].I, P["start"]["y"].I)) Add("warn", "🏁 はじまり", $"スタート地点が 通れない マスです ({sm["name"].S} {P["start"]["x"].I}, {P["start"]["y"].I})", sm);
            if (P["party"].Count == 0) Add("err", "🏁 はじまり", "さいしょの 仲間が いません");
            // 行けない マップ
            if (sm != null && P["maps"].Count > 1)
            {
                var adj = P["maps"].Items.Select(_ => new HashSet<int>()).ToList(); foreach (var (a, b) in MapLinks()) adj[a].Add(b);
                int s0 = P["maps"].Items.IndexOf(sm); var seen = new HashSet<int> { s0 }; var q = new Queue<int>(); q.Enqueue(s0);
                while (q.Count > 0) { int a = q.Dequeue(); foreach (var b in adj[a]) if (seen.Add(b)) q.Enqueue(b); }
                for (int i = 0; i < P["maps"].Count; i++) if (!seen.Contains(i)) Add("warn", "🗺 マップ", $"「{P["maps"][i]["name"].S}」へは どこからも 場所移動で 行けません", P["maps"][i]);
            }
            // イベント
            foreach (var m in P["maps"].Items) foreach (var ev in m["events"].Items)
                {
                    var pgs = ev["pages"].Items; if (pgs.Count == 0) continue;
                    if (pgs.All(pg => pg["cmds"].Count == 0) && pgs.Any(pg => pg["trig"].Or("talk") == "talk" && pg["spr"].S != "" && pg["spr"].S != "none")) Add("tip", "🧑 イベント", $"話しかけても なにも おきません — {m["name"].S} ({ev["x"].I}, {ev["y"].I}) {ev["name"].S}", m, ev);
                    if (ev["x"].I >= m["w"].I || ev["y"].I >= m["h"].I) Add("err", "🧑 イベント", $"マップの そとに います — {m["name"].S} {ev["name"].S}", m, ev);
                }
            // 手に はいらない もの・でてこない 敵
            string J = P["maps"].ToJson() + P["commons"].ToJson() + P["enemies"].ToJson() + P["recipes"].ToJson() + P["actors"].ToJson() + P["classes"].ToJson();
            string Lst(List<JV> a) => string.Concat(a.Take(6).Select(x => $"「{x["name"].S}」")) + (a.Count > 6 ? $" ほか{a.Count - 6}こ" : "");
            var noGet = P["items"].Items.Where(it => (GameData.IsEquip(P, it) || it["kind"].S == "key") && !J.Contains($"\"{it["id"].S}\"")).ToList();
            if (noGet.Count > 0) Add("tip", "🎁 アイテム", $"手に はいらない そうび・だいじな もの {noGet.Count}こ: {Lst(noGet)} (お店・宝箱・おとしもの などに ない)");
            string J2 = P["maps"].ToJson() + P["commons"].ToJson();
            var noEn = P["enemies"].Items.Where(e => !J2.Contains($"\"{e["id"].S}\"")).ToList();
            if (noEn.Count > 0) Add("tip", "👾 敵", $"どこにも でてこない 敵 {noEn.Count}たい: {Lst(noEn)}");
            foreach (var m in P["maps"].Items) { var en = m["enc"]; if (en["rate"].D > 0 && !en["groups"].Items.Any(g => g["en"].Count > 0) && en["list"].Count == 0) Add("warn", "👾 エンカウント", $"「{m["name"].S}」は 敵が でる せってい ですが、でてくる 敵が いません", m); }
            return o;
        }

        void HealthView()
        {
            if (hcList == null) hcList = HealthCheck();
            var L = hcList; int N(string k) => L.Count(x => x.lv == k);
            EditorGUILayout.LabelField("🩺 ゲームの 健康診断", EditorStyles.boldLabel);
            EditorGUILayout.LabelField(N("err") == 0 && N("warn") == 0 ? "作品 ぜんぶを しらべました。大きな もんだいは ありません 🎉" : "作品 ぜんぶを しらべました。", EditorStyles.wordWrappedMiniLabel);
            var keys = new[] { "", "err", "warn", "tip" }; var labels = new[] { $"ぜんぶ {L.Count}", $"❌ こまる {N("err")}", $"⚠️ たぶん まちがい {N("warn")}", $"💡 ヒント {N("tip")}" };
            int sel = GUILayout.Toolbar(Array.IndexOf(keys, hcOnly), labels); if (keys[sel] != hcOnly) hcOnly = keys[sel];
            if (GUILayout.Button("🔄 もういちど しらべる", EditorStyles.miniButton, GUILayout.Width(150))) hcList = HealthCheck();
            var ic = new Dictionary<string, string> { ["err"] = "❌", ["warn"] = "⚠️", ["tip"] = "💡" };
            scH = EditorGUILayout.BeginScrollView(scH, GUILayout.ExpandHeight(true));
            foreach (var x in L.Where(x => hcOnly == "" || x.lv == hcOnly).OrderBy(x => Array.IndexOf(keys, x.lv)))
            {
                if (GUILayout.Button($"{ic[x.lv]} {x.cat}\n{x.t}", new GUIStyle(EditorStyles.miniButton) { alignment = TextAnchor.MiddleLeft, fixedHeight = 36, wordWrap = true }))
                {
                    var hx = x;
                    if (hx.ce != null) ShowNotification(new GUIContent("コモンイベントは データの タブで ひらいてね"));
                    else if (hx.ev != null) Do(() => { mi = P["maps"].Items.IndexOf(hx.map); showHealth = false; layer = 2; OpenEvent(hx.map, hx.ev, false); });
                    else if (hx.map != null) Do(() => { mi = P["maps"].Items.IndexOf(hx.map); showHealth = false; });
                }
            }
            EditorGUILayout.EndScrollView();
        }

        // ================= さがす: 仲間・敵・コモン・マップ (さがすだけ) =================
        static readonly string[] FIND_K2 = { "ことば", "スイッチ", "変数", "アイテム", "仲間", "敵", "コモン", "マップ" };
        static readonly string[] FIND_TBL = { null, null, null, "items", "actors", "enemies", "commons", "maps" };
        string FindId(int sel) { var t = P[FIND_TBL[findKind]]; return t.Count > 0 ? t[Mathf.Clamp(sel, 0, t.Count - 1)]["id"].S : ""; }
        bool MatchKind(int kind, Hit x, string q)
        {
            var v = x.o[x.k]; var c = x.c ?? JV.Obj();
            switch (kind)
            {
                case 3: return (x.t == "item" && v.S == q) || (x.t == "itemsM" && v.IsArr && v.Items.Any(z => z.S == q || z["id"].S == q));
                case 4: return (x.t == "actor" || x.t == "member") && v.S == q;
                case 5: return x.t == "enemies" && v.IsArr && v.Items.Any(i => i.S == q);
                case 6: return c["c"].S == "common" && x.k == "id" && v.S == q;
                case 7: return x.t == "pos" && c["map"].S == q;
            }
            return false;
        }
        // データの 中で つかっている ところ
        List<string> DataRefs(string id)
        {
            var r = new List<string>(); if (id == "") return r;
            bool Deep(JV v) => v.IsArr ? v.Items.Any(Deep) : v.IsObj ? v.Pairs.Any(kv => kv.Key != "id" && Deep(kv.Value)) : v.IsStr && v.S == id;
            var K = new (string k, string n)[] { ("actors", "👤 仲間"), ("enemies", "👾 敵"), ("items", "🎁 アイテム"), ("skills", "✨ わざ"), ("classes", "🎓 職業"), ("sets", "🧩 セット"), ("recipes", "⚗ 合成"), ("achs", "🏅 じっせき") };
            foreach (var (k, n) in K) foreach (var o in P[k].Items) if (o["id"].S != id && Deep(o)) r.Add($"{n}「{o["name"].S}」");
            foreach (var m in P["maps"].Items) if (Deep(m["enc"])) r.Add($"🗺 エンカウント「{m["name"].S}」");
            if (Deep(P["party"]) || Deep(P["btParty"])) r.Add("🏁 はじまりの 仲間");
            return r;
        }

        // ================= マップの 大きさ (作品の 向きに あわせる) =================
        int nmSz; int nmW = 20, nmH = 15;
        List<(int w, int h, string n)> SizePresets()
        {
            string o = P["orient"].S; var r = new List<(int, int, string)>();
            if (o != "port") r.AddRange(new[] { (15, 11, "🖥 1画面 (15×11)"), (30, 22, "🖥 たて よこ 2画面 (30×22)"), (45, 33, "🖥 3画面 (45×33)") });
            if (o != "land") r.AddRange(new[] { (15, 24, "📱 1画面 (15×24)"), (30, 24, "📱 よこ 2画面 (30×24)"), (30, 48, "📱 たて よこ 2画面 (30×48)") });
            r.Add((0, 0, "✏ じぶんで きめる")); return r;
        }
        (int w, int h) NewSize(bool gen)
        {
            var ps = SizePresets(); var p = ps[Mathf.Clamp(nmSz, 0, ps.Count - 1)]; int w = p.w > 0 ? p.w : nmW, h = p.w > 0 ? p.h : nmH;
            if (gen && ((w == 15 && (h == 11 || h == 24)) || (p.w == 0 && w * h < 300))) { if (P["orient"].S == "port") { w = 30; h = 48; } else { w = 30; h = 22; } }
            return (Mathf.Clamp(w, 5, 500), Mathf.Clamp(h, 5, 500));
        }
        void NewSizeGUI()
        {
            var ps = SizePresets(); nmSz = EditorGUILayout.Popup("新しい マップの 大きさ", Mathf.Clamp(nmSz, 0, ps.Count - 1), ps.Select(p => p.n).ToArray());
            if (ps[nmSz].w == 0) { EditorGUILayout.BeginHorizontal(); nmW = Mathf.Clamp(EditorGUILayout.IntField("よこ × たて", nmW), 5, 500); nmH = Mathf.Clamp(EditorGUILayout.IntField(nmH, GUILayout.Width(40)), 5, 500); EditorGUILayout.EndHorizontal(); }
        }

        // ================= マップ自動生成 =================
        static readonly (string k, string n)[] MAPGEN = { ("dungeon", "🏰 ダンジョン (へやと 通路)"), ("cave", "🕳 洞くつ"), ("field", "🌳 森と 草原"), ("snow", "❄ 雪の 野原"), ("town", "🏘 町") };
        JV GenEv(string key, int x, int y, string name = null)
        {
            string ek = key == "stairs" ? "door" : key == "npc" ? "talk" : key;
            var tmp = JV.Obj(); tmp["pages"] = JV.Arr(); var o = EzDef(ek, tmp);
            if (key == "stairs") o["look"] = "o:stairs_down"; if (key == "door") o["look"] = "none";
            if (key == "npc") { o["text"] = "こんにちは！\nいい てんきですね。"; o["walk"] = true; }
            if (key == "sign") o["text"] = "ようこそ！";
            var e = JV.Obj(); e["id"] = Uid(); e["x"] = x; e["y"] = y;
            e["name"] = name ?? (key == "chest" ? "宝箱" : key == "shop" ? "お店" : key == "inn" ? "宿屋" : key == "npc" ? "村人" : key == "sign" ? "看板" : "場所移動");
            e["pages"] = EzBuild(o); return e;
        }
        JV GenMap(string type, int w, int h, uint seed)
        {
            uint s = seed == 0 ? 1 : seed;
            double R() { unchecked { s += 0x6D2B79F5; uint t = s; t = (t ^ (t >> 15)) * (1 | t); t = (t + ((t ^ (t >> 7)) * (61 | t))) ^ t; return (t ^ (t >> 14)) / 4294967296.0; } }
            int Ri(int a, int b) => a + (int)Math.Floor(R() * (b - a + 1));
            T Pick<T>(IList<T> a) => a[(int)Math.Floor(R() * a.Count)];
            var m = NewMap("", w, h, 1); var L0 = new int[w * h]; var L1 = new int[w * h]; var evs = new List<JV>();
            int I(int x, int y) => y * w + x; bool Inb(int x, int y) => x >= 0 && y >= 0 && x < w && y < h;
            var D4 = new[] { (1, 0), (-1, 0), (0, 1), (0, -1) };
            bool P1(int id) => G.tileInfo.TryGetValue(id, out var ti) && ti.pass;
            bool Walk(int x, int y) => Inb(x, y) && P1(L0[I(x, y)]) && !(L1[I(x, y)] != 0 && G.tileInfo.TryGetValue(L1[I(x, y)], out var tb) && !tb.pass) && !evs.Any(e => e["x"].I == x && e["y"].I == y);
            Dictionary<int, int> Dist(int sx, int sy)
            {
                var d = new Dictionary<int, int> { [I(sx, sy)] = 0 }; var q = new List<(int, int)> { (sx, sy) };
                for (int i = 0; i < q.Count; i++) { var (x, y) = q[i]; foreach (var (dx, dy) in D4) { int nx = x + dx, ny = y + dy; if (Walk(nx, ny) && !d.ContainsKey(I(nx, ny))) { d[I(nx, ny)] = d[I(x, y)] + 1; q.Add((nx, ny)); } } }
                return d;
            }
            (int, int) Far(int sx, int sy) { int b = I(sx, sy), bd = -1; foreach (var kv in Dist(sx, sy)) if (kv.Value > bd) { bd = kv.Value; b = kv.Key; } return (b % w, b / w); }
            void AddEv(string key, int x, int y, string name = null) => evs.Add(GenEv(key, x, y, name));
            var start = (1, 1);
            for (int i = 0; i < w * h; i++) L0[i] = 1;
            if (type == "dungeon")
            {
                for (int i = 0; i < w * h; i++) L0[i] = 20; m["bgm"] = "dungeon"; m["bbg"] = "castle";
                var rooms = new List<(int x, int y, int w, int h, int cx, int cy)>(); int want = Math.Max(4, w * h / 70);
                for (int t = 0; t < 400 && rooms.Count < want; t++)
                {
                    int rw = Ri(4, Math.Min(9, w - 4)), rh = Ri(3, Math.Min(7, h - 4)), rx = Ri(2, w - rw - 2), ry = Ri(2, h - rh - 2);
                    if (rooms.Any(r => rx < r.x + r.w + 2 && rx + rw + 2 > r.x && ry < r.y + r.h + 2 && ry + rh + 2 > r.y)) continue;
                    rooms.Add((rx, ry, rw, rh, rx + (rw >> 1), ry + (rh >> 1)));
                }
                if (rooms.Count == 0) rooms.Add((2, 2, Math.Max(1, w - 4), Math.Max(1, h - 4), w / 2, h / 2));
                rooms = rooms.OrderBy(r => r.cx).ToList();
                foreach (var r in rooms) for (int y = r.y; y < r.y + r.h; y++) for (int x = r.x; x < r.x + r.w; x++) L0[I(x, y)] = 9;
                void Dig((int x, int y, int w, int h, int cx, int cy) a, (int x, int y, int w, int h, int cx, int cy) b)
                {
                    int x = a.cx, y = a.cy; bool hf = R() < 0.5;
                    void Step(int tx, int ty) { while (x != tx) { x += Math.Sign(tx - x); L0[I(x, y)] = 9; } while (y != ty) { y += Math.Sign(ty - y); L0[I(x, y)] = 9; } }
                    if (hf) { Step(b.cx, y); Step(x, b.cy); } else { Step(x, b.cy); Step(b.cx, y); }
                }
                for (int i = 1; i < rooms.Count; i++) Dig(rooms[i - 1], rooms[i]); if (rooms.Count > 3) Dig(rooms[0], rooms[Ri(2, rooms.Count - 1)]);
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (L0[I(x, y)] == 20) for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if (Inb(x + dx, y + dy) && L0[I(x + dx, y + dy)] == 9) L0[I(x, y)] = 11;
                foreach (var r in rooms)
                {
                    if (R() < 0.6) { var c = Pick(new[] { (r.x, r.y), (r.x + r.w - 1, r.y) }); if (c.Item2 > 0 && L0[I(c.Item1, c.Item2 - 1)] == 11) L1[I(c.Item1, c.Item2)] = 41; }
                    if (R() < 0.4) L1[I(r.x + r.w - 1, r.y + r.h - 1)] = Pick(new[] { 32, 33 });
                }
                start = (rooms[0].cx, rooms[0].cy); var st0 = Far(start.Item1, start.Item2); AddEv("stairs", st0.Item1, st0.Item2, "階段 (行き先を きめてね)");
                foreach (var r in rooms.Skip(1).Where(r => !(st0.Item1 >= r.x && st0.Item1 < r.x + r.w && st0.Item2 >= r.y && st0.Item2 < r.y + r.h)).OrderBy(_ => R()).Take(Math.Min(3, (rooms.Count + 1) / 2)))
                { int x = r.x + Ri(0, r.w - 1), y = r.y; if (Walk(x, y)) AddEv("chest", x, y); }
            }
            else if (type == "cave")
            {
                m["bgm"] = "dungeon"; m["bbg"] = "cave"; var g = new int[w * h];
                for (int tr = 0; tr < 6; tr++)
                {
                    for (int i = 0; i < w * h; i++) { int x = i % w, y = i / w; g[i] = x < 1 || y < 1 || x >= w - 1 || y >= h - 1 || R() < 0.45 ? 1 : 0; }
                    for (int it = 0; it < 5; it++)
                    {
                        var ng = new int[w * h];
                        for (int i = 0; i < w * h; i++) { int x = i % w, y = i / w; if (x < 1 || y < 1 || x >= w - 1 || y >= h - 1) { ng[i] = 1; continue; } int n = 0; for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if (dx != 0 || dy != 0) n += g[I(x + dx, y + dy)]; ng[i] = n >= 5 ? 1 : n <= 3 ? 0 : g[i]; }
                        g = ng;
                    }
                    var seen = Enumerable.Repeat(-1, w * h).ToArray(); int best = -1, bs = 0, id = 0;
                    for (int i = 0; i < w * h; i++) if (g[i] == 0 && seen[i] < 0)
                        {
                            var q = new List<int> { i }; seen[i] = id;
                            for (int k = 0; k < q.Count; k++) { int x = q[k] % w, y = q[k] / w; foreach (var (dx, dy) in D4) { if (!Inb(x + dx, y + dy)) continue; int j = I(x + dx, y + dy); if (g[j] == 0 && seen[j] < 0) { seen[j] = id; q.Add(j); } } }
                            if (q.Count > bs) { bs = q.Count; best = id; }
                            id++;
                        }
                    for (int i = 0; i < w * h; i++) g[i] = g[i] != 0 || seen[i] != best ? 1 : 0; if (bs > w * h * 0.3) break;
                }
                for (int i = 0; i < w * h; i++) L0[i] = g[i] != 0 ? 18 : 17;
                var fl = Enumerable.Range(0, w * h).Where(i => g[i] == 0).OrderBy(i => i % w).ToList();
                if (fl.Count == 0) { fl.Add(I(w / 2, h / 2)); L0[fl[0]] = 17; g[fl[0]] = 0; }
                start = (fl[0] % w, fl[0] / w);
                for (int i = 0; i < w * h; i++) if (g[i] == 0 && R() < 0.03) L1[i] = 31;
                var st0 = Far(start.Item1, start.Item2); AddEv("stairs", st0.Item1, st0.Item2, "出口 (行き先を きめてね)");
                foreach (var i in fl.Where(i => { int x = i % w, y = i / w; return D4.Count(d => Inb(x + d.Item1, y + d.Item2) && g[I(x + d.Item1, y + d.Item2)] != 0) == 3 && Math.Abs(x - start.Item1) + Math.Abs(y - start.Item2) > 6; }).OrderBy(_ => R()).Take(3).ToList())
                    if (Walk(i % w, i / w)) AddEv("chest", i % w, i / w);
            }
            else if (type == "field" || type == "snow")
            {
                bool sn = type == "snow"; int bse = sn ? 16 : 1; for (int i = 0; i < w * h; i++) L0[i] = bse; m["bgm"] = "field"; m["bbg"] = sn ? "night" : "field";
                Func<int, int, double> Noise(double sc)
                {
                    int gw = (int)Math.Ceiling(w / sc) + 2, gh = (int)Math.Ceiling(h / sc) + 2; var Gn = Enumerable.Range(0, gw * gh).Select(_ => R()).ToArray();
                    return (x, y) => { double fx = x / sc, fy = y / sc; int x0 = (int)Math.Floor(fx), y0 = (int)Math.Floor(fy); double tx = fx - x0, ty = fy - y0; double Sm(double t) => t * t * (3 - 2 * t); double a = Gn[y0 * gw + x0], b = Gn[y0 * gw + x0 + 1], c = Gn[(y0 + 1) * gw + x0], d = Gn[(y0 + 1) * gw + x0 + 1]; return (a + (b - a) * Sm(tx)) * (1 - Sm(ty)) + (c + (d - c) * Sm(tx)) * Sm(ty); };
                }
                var nf = Noise(5); var nw = Noise(7);
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                    {
                        int e = Math.Min(Math.Min(x, y), Math.Min(w - 1 - x, h - 1 - y)), i = I(x, y);
                        if (e < 1 || nf(x, y) > 0.66 - (e < 3 ? 0.12 : 0)) L0[i] = 7; else if (nw(x, y) > 0.72) L0[i] = 5; else if (nw(x, y) > 0.66) L0[i] = sn ? 16 : 4; else if (!sn && R() < 0.05) L0[i] = 2;
                    }
                int py = Ri(2, h - 3); var path = new List<(int, int)>();
                for (int x = 0; x < w; x++) { path.Add((x, py)); if (x > 1 && x < w - 2 && R() < 0.35) { int ny = Math.Max(2, Math.Min(h - 3, py + (R() < 0.5 ? -1 : 1))); path.Add((x, ny)); py = ny; } }
                foreach (var (x, y) in path) { int i = I(x, y); L0[i] = L0[i] == 5 ? 15 : 3; L1[i] = 0; }
                for (int i = 0; i < w * h; i++) if ((L0[i] == bse || L0[i] == 2) && L1[i] == 0) { double r = R(); if (r < 0.04) L1[i] = 31; else if (r < 0.06 && !sn) L1[i] = 30; else if (r < 0.075) L1[i] = 42; }
                foreach (var (x, y) in path) L1[I(x, y)] = 0;
                start = (1, path[0].Item2); L0[I(0, path[0].Item2)] = 3;
                var ex = path[path.Count - 1]; AddEv("door", ex.Item1, ex.Item2, "出口 (行き先を きめてね)");
                var cand = Dist(start.Item1, start.Item2).Where(kv => kv.Value > 8 && L0[kv.Key] != 3 && L0[kv.Key] != 15).Select(kv => kv.Key).ToList();
                if (cand.Count > 0) { int k = Pick(cand); AddEv("chest", k % w, k / w); }
            }
            else if (type == "town")
            {
                m["bgm"] = "town"; m["bbg"] = "field";
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (x == 0 || y == 0 || x == w - 1 || y == h - 1) L0[I(x, y)] = 7;
                int ry = h / 2, rx = w / 2; for (int x = 1; x < w - 1; x++) L0[I(x, ry)] = 3; for (int y = 1; y < h; y++) L0[I(rx, y)] = 3; L0[I(rx, h - 1)] = 3;
                bool Road(int x, int y) => L0[I(x, y)] == 3;
                var houses = new List<(int x, int y, int w, int h, int dx, int dy)>();
                for (int t = 0; t < 300 && houses.Count < Math.Max(3, w * h / 90); t++)
                {
                    int hw = Ri(4, 6), hh = Ri(4, 5), x = Ri(2, w - hw - 2), y = Ri(2, h - hh - 3); bool ok = true;
                    for (int yy = y - 1; yy <= y + hh && ok; yy++) for (int xx = x - 1; xx <= x + hw && ok; xx++) if (!Inb(xx, yy) || Road(xx, yy) || L0[I(xx, yy)] != 1) ok = false;
                    if (!ok) continue; int roof = Pick(new[] { 13, 14 }), wall = Pick(new[] { 12, 12, 11 });
                    for (int yy = y; yy < y + hh; yy++) for (int xx = x; xx < x + hw; xx++) L0[I(xx, yy)] = yy < y + hh - 2 ? roof : wall;
                    L1[I(x + 1, y + hh - 2)] = 40; L1[I(x + hw - 2, y + hh - 2)] = 40; houses.Add((x, y, hw, hh, x + (hw >> 1), y + hh - 1));
                }
                void ToRoad(int sx, int sy)
                {
                    if (!Inb(sx, sy) || (L0[I(sx, sy)] != 1 && !Road(sx, sy))) return;
                    var prev = new Dictionary<int, int> { [I(sx, sy)] = -1 }; var q = new List<int> { I(sx, sy) }; int end = -1;
                    for (int k = 0; k < q.Count; k++)
                    {
                        int c = q[k], x = c % w, y = c / w; if (Road(x, y)) { end = c; break; }
                        foreach (var (dx, dy) in D4) { int nx = x + dx, ny = y + dy; if (!Inb(nx, ny)) continue; int j = I(nx, ny); if (!prev.ContainsKey(j) && (L0[j] == 1 || Road(nx, ny)) && L1[j] == 0) { prev[j] = c; q.Add(j); } }
                    }
                    for (int c = end; c >= 0 && prev.ContainsKey(c); c = prev[c]) { if (!Road(c % w, c / w)) L0[c] = 3; if (prev[c] == -1) break; }
                }
                foreach (var hs in houses)
                {
                    AddEv("door", hs.dx, hs.dy, "いえの 入口 (行き先を きめてね)"); ToRoad(hs.dx, hs.dy + 1);
                    if (R() < 0.6) { int bx = hs.x + hs.w, by = hs.dy; if (Inb(bx, by) && L0[I(bx, by)] == 1) L1[I(bx, by)] = Pick(new[] { 32, 33 }); }
                }
                for (int i = 0; i < w * h; i++) if (L0[i] == 1 && L1[i] == 0) { double r = R(); if (r < 0.04) L1[i] = 30; else if (r < 0.06) L1[i] = 42; }
                if (Inb(rx + 1, ry + 1) && L0[I(rx + 1, ry + 1)] == 1) L1[I(rx + 1, ry + 1)] = 38;
                for (int k = 0; k < Math.Min(2, houses.Count); k++) { int x = houses[k].dx + 1, y = houses[k].dy + 1; if (Walk(x, y)) AddEv(k == 1 ? "inn" : "shop", x, y); }
                int npc = 0; for (int t = 0; t < 50 && npc < 2; t++) { int x = Ri(1, w - 2), y = ry; if (Walk(x, y) && Math.Abs(x - rx) > 2) { AddEv("npc", x, y); npc++; } }
                start = (rx, h - 2); if (Walk(rx - 1, h - 3)) AddEv("sign", rx - 1, h - 3);
            }
            // さいごに: スタートから とどかない イベントは けす
            { var d = Dist(start.Item1, start.Item2); evs = evs.Where(e => new[] { (0, 0) }.Concat(D4).Any(q => d.ContainsKey(I(e["x"].I + q.Item1, e["y"].I + q.Item2)))).ToList(); }
            m["L0"] = JV.Arr(L0.Select(v => (JV)v)); m["L1"] = JV.Arr(L1.Select(v => (JV)v)); m["events"] = JV.Arr(evs);
            var gen = JV.Obj(); gen["t"] = type; gen["seed"] = (double)seed; m["gen"] = gen; var en = JV.Obj(); en["x"] = start.Item1; en["y"] = start.Item2; m["entry"] = en;
            return m;
        }
        void AddGenMap(string type)
        {
            var (w, h) = NewSize(true); var maps = P["maps"]; uint seed = (uint)UnityEngine.Random.Range(1, int.MaxValue);
            var m = GenMap(type, w, h, seed); m["name"] = MAPGEN.First(x => x.k == type).n.Split(' ')[1] + (maps.Count + 1);
            maps.Add(m); mi = maps.Count - 1; selEv = null; ShowNotification(new GUIContent($"入口は ({m["entry"]["x"].I}, {m["entry"]["y"].I}) です"));
        }
        void RegenMap(JV map)
        {
            uint seed = (uint)UnityEngine.Random.Range(1, int.MaxValue); var m = GenMap(map["gen"]["t"].S, map["w"].I, map["h"].I, seed);
            foreach (var k in new[] { "L0", "L1", "events", "gen", "entry", "bgm", "bbg" }) map[k] = m[k];
            ShowNotification(new GUIContent($"入口は ({m["entry"]["x"].I}, {m["entry"]["y"].I}) です"));
        }
    }
}
