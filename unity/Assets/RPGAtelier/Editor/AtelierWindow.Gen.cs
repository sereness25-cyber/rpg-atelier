// RPGスタジオ for Unity — エディタ: ゲームの 健康診断・マップ自動生成・マップの 大きさ (Web 版 healthCheck / genMap と おなじ)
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
                    if (!M.TryGetValue(c["map"].S, out var m)) Add("err", "🚪 場所移動", "行き先のマップがありません — " + Where(x), x.map, x.ev, x.ce);
                    else if (c["x"].I < 0 || c["y"].I < 0 || c["x"].I >= m["w"].I || c["y"].I >= m["h"].I) Add("err", "🚪 場所移動", $"行き先がマップの範囲外です ({m["name"].S} {c["x"].I}, {c["y"].I}) — " + Where(x), x.map, x.ev, x.ce);
                    else if (!PassAt(m, c["x"].I, c["y"].I) && !m["events"].Items.Any(e => e["x"].I == c["x"].I && e["y"].I == c["y"].I)) Add("warn", "🚪 場所移動", $"行き先が通行できないマスです ({m["name"].S} {c["x"].I}, {c["y"].I}) — " + Where(x), x.map, x.ev, x.ce);
                }
                if (x.t == "sw" && v.I > 0) { if (!x.cond && cc == "sw") swSet[v.I] = x; else { if (!swUse.ContainsKey(v.I)) swUse[v.I] = x; swN[v.I] = (swN.TryGetValue(v.I, out var q) ? q : 0) + 1; } }
                if (x.t == "var" && v.I > 0) { if (!x.cond && cc == "var" && x.k == "n") vSet[v.I] = x; else { if (!vUse.ContainsKey(v.I)) vUse[v.I] = x; vN[v.I] = (vN.TryGetValue(v.I, out var q) ? q : 0) + 1; } }
                if ((x.t == "item" || x.t == "itemn") && v.IsStr && v.S != "" && !IT.Contains(v.S)) Add("err", "🎁 アイテム", "削除されたアイテムを使っています — " + Where(x), x.map, x.ev, x.ce);
                if (x.t == "enemies" && v.IsArr && v.Items.Any(i => !EN.Contains(i.S))) Add("err", "👾 敵", "削除された敵が出現します — " + Where(x), x.map, x.ev, x.ce);
                if (x.t == "enemies" && v.IsArr && cc == "battle" && v.Count == 0) Add("warn", "⚔️ 戦闘", "出現する敵が選択されていません — " + Where(x), x.map, x.ev, x.ce);
                if (x.t == "actor" && v.IsStr && v.S != "" && !AC.Contains(v.S)) Add("err", "👤 仲間", "削除された仲間を使っています — " + Where(x), x.map, x.ev, x.ce);
                if (cc == "common" && x.k == "id" && (v.S == "" || !CE.Contains(v.S))) Add("err", "⚙️ コモン", "呼び出すコモンイベントがありません — " + Where(x), x.map, x.ev, x.ce);
                if (cc == "msg" && x.k == "text" && v.S.Trim() == "") Add("warn", "💬 文章", "メッセージが空です — " + Where(x), x.map, x.ev, x.ce);
                if (x.t == "pic" && v.IsStr && v.S != "" && !P["images"].Has(v.S)) Add("err", "🖼 画像", "削除された画像を使っています — " + Where(x), x.map, x.ev, x.ce);
            });
            string SwN(int n) => $"[{n}] {P["swNames"][n.ToString()].Or("スイッチ" + n)}"; string VN(int n) => $"[{n}] {P["varNames"][n.ToString()].Or("変数" + n)}";
            foreach (var kv in swUse) if (!swSet.ContainsKey(kv.Key)) Add("warn", "🔘 スイッチ", $"「{SwN(kv.Key)}」はどこでも ON にならないため、この条件は満たされません ({swN[kv.Key]}か所)", kv.Value.map, kv.Value.ev, kv.Value.ce);
            foreach (var kv in swSet) if (!swUse.ContainsKey(kv.Key)) Add("tip", "🔘 スイッチ", $"「{SwN(kv.Key)}」は ON にするだけで、どこにも使われていません", kv.Value.map, kv.Value.ev, kv.Value.ce);
            foreach (var kv in vUse) if (!vSet.ContainsKey(kv.Key)) Add("tip", "🔢 変数", $"「{VN(kv.Key)}」はどこでも変更されません ({vN[kv.Key]}か所で使用)", kv.Value.map, kv.Value.ev, kv.Value.ce);
            foreach (var kv in vSet) if (!vUse.ContainsKey(kv.Key)) Add("tip", "🔢 変数", $"「{VN(kv.Key)}」は変更するだけで、どこにも使われていません", kv.Value.map, kv.Value.ev, kv.Value.ce);
            // はじまり
            M.TryGetValue(P["start"]["map"].S, out var sm);
            if (sm == null) Add("err", "🏁 ゲーム開始", "スタートのマップがありません");
            else if (!PassAt(sm, P["start"]["x"].I, P["start"]["y"].I)) Add("warn", "🏁 ゲーム開始", $"スタート地点が通行できないマスです ({sm["name"].S} {P["start"]["x"].I}, {P["start"]["y"].I})", sm);
            if (P["party"].Count == 0) Add("err", "🏁 ゲーム開始", "初期パーティがいません");
            // 行けない マップ
            if (sm != null && P["maps"].Count > 1)
            {
                var adj = P["maps"].Items.Select(_ => new HashSet<int>()).ToList(); foreach (var (a, b) in MapLinks()) adj[a].Add(b);
                int s0 = P["maps"].Items.IndexOf(sm); var seen = new HashSet<int> { s0 }; var q = new Queue<int>(); q.Enqueue(s0);
                while (q.Count > 0) { int a = q.Dequeue(); foreach (var b in adj[a]) if (seen.Add(b)) q.Enqueue(b); }
                for (int i = 0; i < P["maps"].Count; i++) if (!seen.Contains(i)) Add("warn", "🗺 マップ", $"「{P["maps"][i]["name"].S}」へはどこからも場所移動で行けません", P["maps"][i]);
            }
            // イベント
            foreach (var m in P["maps"].Items) foreach (var ev in m["events"].Items)
                {
                    var pgs = ev["pages"].Items; if (pgs.Count == 0) continue;
                    if (pgs.All(pg => pg["cmds"].Count == 0) && pgs.Any(pg => pg["trig"].Or("talk") == "talk" && pg["spr"].S != "" && pg["spr"].S != "none")) Add("tip", "🧑 イベント", $"話しかけても何も起きません — {m["name"].S} ({ev["x"].I}, {ev["y"].I}) {ev["name"].S}", m, ev);
                    if (ev["x"].I >= m["w"].I || ev["y"].I >= m["h"].I) Add("err", "🧑 イベント", $"マップの範囲外にいます — {m["name"].S} {ev["name"].S}", m, ev);
                }
            // 手に はいらない もの・でてこない 敵
            string J = P["maps"].ToJson() + P["commons"].ToJson() + P["enemies"].ToJson() + P["recipes"].ToJson() + P["actors"].ToJson() + P["classes"].ToJson();
            string Lst(List<JV> a) => string.Concat(a.Take(6).Select(x => $"「{x["name"].S}」")) + (a.Count > 6 ? $" ほか{a.Count - 6}個" : "");
            var noGet = P["items"].Items.Where(it => (GameData.IsEquip(P, it) || it["kind"].S == "key") && !J.Contains($"\"{it["id"].S}\"")).ToList();
            if (noGet.Count > 0) Add("tip", "🎁 アイテム", $"入手できない装備・大事なもの {noGet.Count}個: {Lst(noGet)} (お店・宝箱・ドロップ などにない)");
            string J2 = P["maps"].ToJson() + P["commons"].ToJson();
            var noEn = P["enemies"].Items.Where(e => !J2.Contains($"\"{e["id"].S}\"")).ToList();
            if (noEn.Count > 0) Add("tip", "👾 敵", $"どこにも出現しない敵 {noEn.Count}体: {Lst(noEn)}");
            foreach (var m in P["maps"].Items) { var en = m["enc"]; if (en["rate"].D > 0 && !en["groups"].Items.Any(g => g["en"].Count > 0) && en["list"].Count == 0) Add("warn", "👾 エンカウント", $"「{m["name"].S}」は敵が出現する設定ですが、出現する敵がいません", m); }
            return o;
        }

        void HealthView()
        {
            if (hcList == null) hcList = HealthCheck();
            var L = hcList; int N(string k) => L.Count(x => x.lv == k);
            EditorGUILayout.LabelField("🩺 ゲームの診断", EditorStyles.boldLabel);
            EditorGUILayout.LabelField(N("err") == 0 && N("warn") == 0 ? "作品全体を調べました。大きな問題はありません 🎉" : "作品全体を調べました。", EditorStyles.wordWrappedMiniLabel);
            var keys = new[] { "", "err", "warn", "tip" }; var labels = new[] { $"すべて {L.Count}", $"❌ エラー {N("err")}", $"⚠️ 設定ミスの可能性 {N("warn")}", $"💡 ヒント {N("tip")}" };
            int sel = GUILayout.Toolbar(Array.IndexOf(keys, hcOnly), labels); if (keys[sel] != hcOnly) hcOnly = keys[sel];
            if (GUILayout.Button("🔄 もう一度調べる", EditorStyles.miniButton, GUILayout.Width(150))) hcList = HealthCheck();
            var ic = new Dictionary<string, string> { ["err"] = "❌", ["warn"] = "⚠️", ["tip"] = "💡" };
            scH = EditorGUILayout.BeginScrollView(scH, GUILayout.ExpandHeight(true));
            foreach (var x in L.Where(x => hcOnly == "" || x.lv == hcOnly).OrderBy(x => Array.IndexOf(keys, x.lv)))
            {
                if (GUILayout.Button($"{ic[x.lv]} {x.cat}\n{x.t}", new GUIStyle(EditorStyles.miniButton) { alignment = TextAnchor.MiddleLeft, fixedHeight = 36, wordWrap = true }))
                {
                    var hx = x;
                    if (hx.ce != null) ShowNotification(new GUIContent("コモンイベントは「データ」タブで開いてください"));
                    else if (hx.ev != null) Do(() => { mi = P["maps"].Items.IndexOf(hx.map); showHealth = false; layer = 2; OpenEvent(hx.map, hx.ev, false); });
                    else if (hx.map != null) Do(() => { mi = P["maps"].Items.IndexOf(hx.map); showHealth = false; });
                }
            }
            EditorGUILayout.EndScrollView();
        }

        // ================= さがす: 仲間・敵・コモン・マップ (さがすだけ) =================
        static readonly string[] FIND_K2 = { "言葉", "スイッチ", "変数", "アイテム", "仲間", "敵", "コモン", "マップ" };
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
            var K = new (string k, string n)[] { ("actors", "👤 仲間"), ("enemies", "👾 敵"), ("items", "🎁 アイテム"), ("skills", "✨ スキル"), ("classes", "🎓 職業"), ("sets", "🧩 セット"), ("recipes", "⚗ 合成"), ("achs", "🏅 実績") };
            foreach (var (k, n) in K) foreach (var o in P[k].Items) if (o["id"].S != id && Deep(o)) r.Add($"{n}「{o["name"].S}」");
            foreach (var m in P["maps"].Items) if (Deep(m["enc"])) r.Add($"🗺 エンカウント「{m["name"].S}」");
            if (Deep(P["party"]) || Deep(P["btParty"])) r.Add("🏁 初期パーティ");
            return r;
        }

        // ================= マップの 大きさ (作品の 向きに あわせる) =================
        int nmSz; int nmW = 20, nmH = 15;
        List<(int w, int h, string n)> SizePresets()
        {
            string o = P["orient"].S; var r = new List<(int, int, string)>();
            if (o != "port") r.AddRange(new[] { (15, 11, "🖥 1画面 (15×11)"), (30, 22, "🖥 縦横2画面 (30×22)"), (45, 33, "🖥 3画面 (45×33)") });
            if (o != "land") r.AddRange(new[] { (15, 24, "📱 1画面 (15×24)"), (30, 24, "📱 横2画面 (30×24)"), (30, 48, "📱 縦横2画面 (30×48)") });
            r.Add((0, 0, "✏ サイズを指定")); return r;
        }
        (int w, int h) NewSize(bool gen)
        {
            var ps = SizePresets(); var p = ps[Mathf.Clamp(nmSz, 0, ps.Count - 1)]; int w = p.w > 0 ? p.w : nmW, h = p.w > 0 ? p.h : nmH;
            if (gen && ((w == 15 && (h == 11 || h == 24)) || (p.w == 0 && w * h < 300))) { if (P["orient"].S == "port") { w = 30; h = 48; } else { w = 30; h = 22; } }
            return (Mathf.Clamp(w, 5, 500), Mathf.Clamp(h, 5, 500));
        }
        void NewSizeGUI()
        {
            var ps = SizePresets(); nmSz = EditorGUILayout.Popup("新しいマップのサイズ", Mathf.Clamp(nmSz, 0, ps.Count - 1), ps.Select(p => p.n).ToArray());
            if (ps[nmSz].w == 0) { EditorGUILayout.BeginHorizontal(); nmW = Mathf.Clamp(EditorGUILayout.IntField("横 × 縦", nmW), 5, 500); nmH = Mathf.Clamp(EditorGUILayout.IntField(nmH, GUILayout.Width(40)), 5, 500); EditorGUILayout.EndHorizontal(); }
        }

        // ================= マップ自動生成 =================
        static readonly (string k, string n)[] MAPGEN = { ("dungeon", "🏰 ダンジョン (部屋と通路)"), ("cave", "🕳 洞くつ"), ("field", "🌳 森と草原"), ("snow", "❄ 雪原"), ("beach", "🏖 砂浜と海"), ("town", "🏘 町"), ("city", "🏙 現代の町"), ("house", "🛏 家の中"), ("shopin", "🏪 お店の中"), ("innin", "🛌 宿屋の中"), ("tavernin", "🍺 酒場の中"), ("school", "🏫 学校の中"), ("castle", "👑 お城の中") };
        JV GenEv(string key, int x, int y, string name = null)
        {
            if (key == "tavern") { var tv = L("templates").Items.First(t => t[0].S == "tavern")[2].Clone(); tv["id"] = Uid(); tv["x"] = x; tv["y"] = y; if (name != null) tv["name"] = name; return tv; }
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
            var D4 = new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }; var D5 = new[] { (0, 0), (1, 0), (-1, 0), (0, 1), (0, -1) };
            bool P1(int id) => G.tileInfo.TryGetValue(id, out var ti) && ti.pass;
            bool EvAt(int x, int y) => evs.Any(e => e["x"].I == x && e["y"].I == y);
            bool Walk(int x, int y) => Inb(x, y) && P1(L0[I(x, y)]) && !(L1[I(x, y)] != 0 && G.tileInfo.TryGetValue(L1[I(x, y)], out var tb) && !tb.pass) && !EvAt(x, y);
            Dictionary<int, int> Dist(int sx, int sy)
            {
                var d = new Dictionary<int, int> { [I(sx, sy)] = 0 }; var q = new List<(int, int)> { (sx, sy) };
                for (int i = 0; i < q.Count; i++) { var (x, y) = q[i]; foreach (var (dx, dy) in D4) { int nx = x + dx, ny = y + dy; if (Walk(nx, ny) && !d.ContainsKey(I(nx, ny))) { d[I(nx, ny)] = d[I(x, y)] + 1; q.Add((nx, ny)); } } }
                return d;
            }
            (int, int) Far(int sx, int sy) { int b = I(sx, sy), bd = -1; foreach (var kv in Dist(sx, sy)) if (kv.Value > bd) { bd = kv.Value; b = kv.Key; } return (b % w, b / w); }
            JV AddEv(string key, int x, int y, string name = null) { var e = GenEv(key, x, y, name); evs.Add(e); return e; }
            Func<int, int, double> Noise(double sc)
            {
                int gw = (int)Math.Ceiling(w / sc) + 2, gh = (int)Math.Ceiling(h / sc) + 2; var Gn = Enumerable.Range(0, gw * gh).Select(_ => R()).ToArray();
                return (x, y) => { double fx = x / sc, fy = y / sc; int x0 = (int)Math.Floor(fx), y0 = (int)Math.Floor(fy); double tx = fx - x0, ty = fy - y0; double Sm(double t) => t * t * (3 - 2 * t); double a = Gn[y0 * gw + x0], b = Gn[y0 * gw + x0 + 1], c = Gn[(y0 + 1) * gw + x0], d = Gn[(y0 + 1) * gw + x0 + 1]; return (a + (b - a) * Sm(tx)) * (1 - Sm(ty)) + (c + (d - c) * Sm(tx)) * Sm(ty); };
            }
            var start = (1, 1); var need = new List<(int, int)>();
            // ---- 絵の パーツ (大きな 木・建物・家具) を おく。おいて 道が ふさがったら やめる (Web 版 genMap と おなじ) ----
            int[][] GR(string k) { var g = P["_tgrp"][k]; if (!g.IsObj || !g["ids"].IsArr) return null; return g["ids"].Items.Select(r => r.Items.Select(v => v.I).ToArray()).ToArray(); }
            bool ReachOk() { var d = Dist(start.Item1, start.Item2); bool Ok(int x, int y) => D5.Any(q => d.ContainsKey(I(x + q.Item1, y + q.Item2)) && Inb(x + q.Item1, y + q.Item2)); return evs.All(e => Ok(e["x"].I, e["y"].I)) && need.All(n => Ok(n.Item1, n.Item2)); }
            JV AddSafe(string key, int x, int y, string name = null) { var e = AddEv(key, x, y, name); if (ReachOk()) return e; evs.RemoveAt(evs.Count - 1); return null; }
            bool Fits(string k, int x, int y, Func<int, bool> ok, int pad)
            {
                var g = GR(k); if (g == null) return false;
                for (int yy = y - pad; yy < y + g.Length + pad; yy++) for (int xx = x - pad; xx < x + g[0].Length + pad; xx++) if (!Inb(xx, yy) || L1[I(xx, yy)] != 0 || !ok(L0[I(xx, yy)]) || EvAt(xx, yy) || (xx == start.Item1 && yy == start.Item2)) return false;
                return true;
            }
            void PutG(int[][] g, int x, int y, bool clear) { for (int gy = 0; gy < g.Length; gy++) for (int gx = 0; gx < g[gy].Length; gx++) if (g[gy][gx] != 0) L1[I(x + gx, y + gy)] = clear ? 0 : g[gy][gx]; }
            bool TryPut(string k, int x, int y, Func<int, bool> ok, int pad = 0)
            {
                if (!Fits(k, x, y, ok, pad)) return false; var g = GR(k); PutG(g, x, y, false);
                if (ReachOk()) return true; PutG(g, x, y, true); return false;
            }
            bool Try1(int id, int x, int y)
            {
                if (!Inb(x, y) || L1[I(x, y)] != 0 || EvAt(x, y) || (x == start.Item1 && y == start.Item2) || !P1(L0[I(x, y)]) || !G.tileInfo.ContainsKey(id)) return false;
                L1[I(x, y)] = id; if (P1(id) || ReachOk()) return true; L1[I(x, y)] = 0; return false;
            }
            // 森 (7) の 2×2 を 大きな 木に かえる
            void BigTrees(string[] ks, int ground, double pr)
            {
                for (int y = 0; y + 1 < h; y += 2) for (int x = (y >> 1) % 2; x + 1 < w; x += 2)
                        if (L0[I(x, y)] == 7 && L0[I(x + 1, y)] == 7 && L0[I(x, y + 1)] == 7 && L0[I(x + 1, y + 1)] == 7 && L1[I(x, y)] == 0 && L1[I(x + 1, y)] == 0 && L1[I(x, y + 1)] == 0 && L1[I(x + 1, y + 1)] == 0 && R() < pr)
                        { var g = GR(Pick(ks)); if (g == null) continue; for (int dy = 0; dy < 2; dy++) for (int dx = 0; dx < 2; dx++) { L0[I(x + dx, y + dy)] = ground; L1[I(x + dx, y + dy)] = g[dy][dx]; } }
            }
            // 建物の 中: かべで かこんだ へやを 区切る (BSP)
            List<(int x, int y, int w, int h, int f)> Rooms(int wall, int[] floors, int x0, int y0, int x1, int y1)
            {
                var outp = new List<(int x, int y, int w, int h, int f)>();
                void Split(int x, int y, int rw, int rh, int dep)
                {
                    bool cv = rw >= 11 && (rw >= rh * 1.2 || rh < 9), chz = rh >= 9;
                    if (dep < 4 && (cv || chz) && !(rw * rh < 70 && R() < 0.5))
                    {
                        if (cv) { int sx = x + Ri(4, rw - 5); for (int yy = y; yy < y + rh; yy++) L0[I(sx, yy)] = wall; int gy = y + Ri(1, rh - 2); L0[I(sx, gy)] = -1; Split(x, y, sx - x, rh, dep + 1); Split(sx + 1, y, x + rw - sx - 1, rh, dep + 1); }
                        else { int sy = y + Ri(4, rh - 5); for (int xx = x; xx < x + rw; xx++) L0[I(xx, sy)] = wall; L0[I(x + Ri(1, rw - 2), sy)] = -1; Split(x, y, rw, sy - y, dep + 1); Split(x, sy + 1, rw, y + rh - sy - 1, dep + 1); }
                        return;
                    }
                    int f = Pick(floors); for (int yy = y; yy < y + rh; yy++) for (int xx = x; xx < x + rw; xx++) L0[I(xx, yy)] = f; outp.Add((x, y, rw, rh, f));
                }
                Split(x0, y0, x1 - x0 + 1, y1 - y0 + 1, 0);
                for (int i = 0; i < w * h; i++) if (L0[i] == -1)
                    {
                        int x = i % w, y = i / w, nb = 0; foreach (var (dx, dy) in D4) { int v = Inb(x + dx, y + dy) ? L0[I(x + dx, y + dy)] : wall; if (v != wall && v != -1) { nb = v; break; } }
                        L0[i] = nb != 0 ? nb : floors[0];
                    }
                return outp;
            }
            // とどかない へやが なくなるまで かべに あなを あける
            void Connect(List<(int x, int y, int w, int h, int f)> rs, int wall)
            {
                bool InR((int x, int y, int w, int h, int f) r, int x, int y) => x >= r.x && x < r.x + r.w && y >= r.y && y < r.y + r.h;
                for (int t = 0; t < rs.Count * 3; t++)
                {
                    var d = Dist(start.Item1, start.Item2);
                    var un = rs.Where(r => { for (int y = r.y; y < r.y + r.h; y++) for (int x = r.x; x < r.x + r.w; x++) if (d.ContainsKey(I(x, y))) return false; return true; }).ToList(); if (un.Count == 0) break;
                    List<(int, int)> Cand((int x, int y, int w, int h, int f) r, Func<int, int, bool> good)
                    {
                        var c = new List<(int, int)>();
                        for (int y = r.y - 1; y <= r.y + r.h; y++) for (int x = r.x - 1; x <= r.x + r.w; x++)
                            {
                                if (x < 1 || y < 2 || x > w - 2 || y > h - 2 || L0[I(x, y)] != wall) continue; if ((x < r.x || x >= r.x + r.w) && (y < r.y || y >= r.y + r.h)) continue;
                                if (D4.Any(q => { int a = x + q.Item1, b2 = y + q.Item2; return Inb(a, b2) && !InR(r, a, b2) && good(a, b2); })) c.Add((x, y));
                            }
                        return c;
                    }
                    var rr = un.FirstOrDefault(q => Cand(q, (a, b2) => d.ContainsKey(I(a, b2))).Count > 0); List<(int, int)> cc;
                    if (rr.w > 0) cc = Cand(rr, (a, b2) => d.ContainsKey(I(a, b2))); else { rr = un[0]; cc = Cand(rr, (a, b2) => L0[I(a, b2)] != wall && L0[I(a, b2)] != 20); }
                    if (cc.Count == 0) break; var p = Pick(cc); L0[I(p.Item1, p.Item2)] = rr.f;
                }
                foreach (var r in rs) need.Add((r.x + (r.w >> 1), r.y + (r.h >> 1)));
            }
            void Furnish((int x, int y, int w, int h, int f) r, int[] top, int[] corner)
            {
                for (int xx = r.x; xx < r.x + r.w; xx++) if (R() < 0.45) Try1(Pick(top), xx, r.y);
                foreach (var (x, y) in new[] { (r.x, r.y + r.h - 1), (r.x + r.w - 1, r.y + r.h - 1) }) if (R() < 0.6) Try1(Pick(corner), x, y);
            }
            void Windows(int wall, int y) { for (int x = 1; x < w - 1; x++) if (L0[I(x, y)] == wall && x % 3 == 1 && Inb(x, y + 1) && L0[I(x, y + 1)] != wall) L1[I(x, y)] = 40; }
            bool OKG(int v) => v == 1;
            for (int i = 0; i < w * h; i++) L0[i] = 1;
            if (type == "dungeon")
            {
                int FL = Pick(new[] { 484, 484, 9 }), WL = 11; for (int i = 0; i < w * h; i++) L0[i] = 20; m["bgm"] = "dungeon"; m["bbg"] = "castle";
                var rs = new List<(int x, int y, int w, int h, int cx, int cy)>(); int want = Math.Max(4, w * h / 70);
                for (int t = 0; t < 400 && rs.Count < want; t++)
                {
                    int rw = Ri(4, Math.Min(9, w - 4)), rh = Ri(3, Math.Min(7, h - 4)), rx = Ri(2, w - rw - 2), ry = Ri(2, h - rh - 2);
                    if (rs.Any(r => rx < r.x + r.w + 2 && rx + rw + 2 > r.x && ry < r.y + r.h + 2 && ry + rh + 2 > r.y)) continue;
                    rs.Add((rx, ry, rw, rh, rx + (rw >> 1), ry + (rh >> 1)));
                }
                if (rs.Count == 0) rs.Add((2, 2, Math.Max(1, w - 4), Math.Max(1, h - 4), w / 2, h / 2));
                rs = rs.OrderBy(r => r.cx).ToList();
                foreach (var r in rs) for (int y = r.y; y < r.y + r.h; y++) for (int x = r.x; x < r.x + r.w; x++) L0[I(x, y)] = FL;
                void Dig((int x, int y, int w, int h, int cx, int cy) a, (int x, int y, int w, int h, int cx, int cy) b)
                {
                    int x = a.cx, y = a.cy; bool hf = R() < 0.5;
                    void Step(int tx, int ty) { while (x != tx) { x += Math.Sign(tx - x); L0[I(x, y)] = FL; } while (y != ty) { y += Math.Sign(ty - y); L0[I(x, y)] = FL; } }
                    if (hf) { Step(b.cx, y); Step(x, b.cy); } else { Step(x, b.cy); Step(b.cx, y); }
                }
                for (int i = 1; i < rs.Count; i++) Dig(rs[i - 1], rs[i]); if (rs.Count > 3) Dig(rs[0], rs[Ri(2, rs.Count - 1)]);
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (L0[I(x, y)] == 20) for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if (Inb(x + dx, y + dy) && L0[I(x + dx, y + dy)] == FL) L0[I(x, y)] = WL;
                start = (rs[0].cx, rs[0].cy); var st0 = Far(start.Item1, start.Item2); AddEv("stairs", st0.Item1, st0.Item2, "階段 (行き先未設定)");
                foreach (var r in rs.Skip(1).Where(r => !(st0.Item1 >= r.x && st0.Item1 < r.x + r.w && st0.Item2 >= r.y && st0.Item2 < r.y + r.h)).OrderBy(_ => R()).Take(Math.Min(3, (rs.Count + 1) / 2)).ToList())
                { int x = r.x + Ri(0, r.w - 1), y = r.y; if (Walk(x, y)) AddSafe("chest", x, y); }
                // かざり: いちばん 大きい へやは さいだんと じゅうたん、柱・たいまつ・ほね・クモの巣・たる
                var bigL = rs.Skip(1).OrderByDescending(r => r.w * r.h).ToList(); bool OKF(int v) => v == FL || v == 482;
                if (bigL.Count > 0 && bigL[0].w >= 5 && bigL[0].h >= 5) { var bg = bigL[0]; for (int y = bg.y + 2; y < bg.y + bg.h; y++) { L0[I(bg.cx - 1, y)] = 482; L0[I(bg.cx, y)] = 482; } TryPut("altar", bg.cx - 1, bg.y, OKF); }
                foreach (var r in rs)
                {
                    foreach (var (x, y) in new[] { (r.x, r.y), (r.x + r.w - 1, r.y) }) if (Inb(x, y - 1) && L0[I(x, y - 1)] == WL && R() < 0.7) Try1(141, x, y);
                    if (r.w >= 7 && r.h >= 5) { TryPut("pillar", r.x + 1, r.y + 1, OKF); TryPut("pillar", r.x + r.w - 2, r.y + 1, OKF); }
                    foreach (var (x, y) in new[] { (r.x, r.y + r.h - 1), (r.x + r.w - 1, r.y + r.h - 1) }) { double q = R(); if (q < 0.25) Try1(150, x, y); else if (q < 0.45) Try1(Pick(new[] { 133, 140 }), x, y); }
                }
                for (int i = 0; i < w * h; i++) if (L0[i] == FL && L1[i] == 0 && R() < 0.03) Try1(Pick(new[] { 149, 149, 147, 145 }), i % w, i / w);
                var mcL = rs.Where(r => (bigL.Count == 0 || !r.Equals(bigL[0])) && !r.Equals(rs[0])).ToList(); if (mcL.Count > 0) Try1(152, mcL[0].cx, mcL[0].cy);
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
                var st0 = Far(start.Item1, start.Item2); AddEv("stairs", st0.Item1, st0.Item2, "出口 (行き先未設定)");
                foreach (var i in fl.Where(i => { int x = i % w, y = i / w; return D4.Count(d => Inb(x + d.Item1, y + d.Item2) && g[I(x + d.Item1, y + d.Item2)] != 0) == 3 && Math.Abs(x - start.Item1) + Math.Abs(y - start.Item2) > 6; }).OrderBy(_ => R()).Take(3).ToList())
                    if (Walk(i % w, i / w)) AddSafe("chest", i % w, i / w);
                if (evs.Count < 2) { var c = Dist(start.Item1, start.Item2).Where(kv => kv.Value > 10).Select(kv => kv.Key).ToList(); for (int t = 0; t < 10 && c.Count > 0; t++) { int k = Pick(c); if (Walk(k % w, k / w) && AddSafe("chest", k % w, k / w) != null) break; } }
                // かざり: かべぞいに 水晶・岩・つらら石、ゆかに ほね
                foreach (var i in fl)
                {
                    int x = i % w, y = i / w; if (L1[i] != 0) continue; bool nw = D4.Any(d => Inb(x + d.Item1, y + d.Item2) && g[I(x + d.Item1, y + d.Item2)] != 0); double q = R();
                    if (nw && q < 0.06) Try1(Pick(new[] { 180, 181, 182, 183, 183 }), x, y); else if (q < 0.012) Try1(149, x, y);
                }
            }
            else if (type == "field" || type == "snow" || type == "beach")
            {
                bool sn = type == "snow", bc = type == "beach"; int bse = sn ? 16 : bc ? 470 : 1; for (int i = 0; i < w * h; i++) L0[i] = bse; m["bgm"] = bc ? "sea" : "field"; m["bbg"] = sn ? "night" : bc ? "sea" : "field";
                var nf = Noise(5); var nw = Noise(7); var cs = Noise(6); int Coast(int x) => (int)Math.Floor(h * 0.55 + (cs(x, 0) - 0.5) * h * 0.35);
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                    {
                        int e = Math.Min(Math.Min(x, y), Math.Min(w - 1 - x, h - 1 - y)), i = I(x, y);
                        if (bc) { int c = Coast(x); if (y >= c + 7) L0[i] = 6; else if (y >= c + 3) L0[i] = 5; else if (y >= c) L0[i] = 473; else if (e < 2 || nf(x, y) > 0.7) L0[i] = 7; else if (nw(x, y) > 0.8) L0[i] = 471; continue; }
                        if (e < 1 || nf(x, y) > 0.66 - (e < 3 ? 0.12 : 0)) L0[i] = 7; else if (nw(x, y) > 0.72) L0[i] = 5; else if (nw(x, y) > 0.66) L0[i] = sn ? 16 : 4; else if (!sn && R() < 0.05) L0[i] = 2;
                    }
                int top = 2; int Bot(int x) => bc ? Math.Max(3, Coast(x) - 2) : h - 3;
                int py = Ri(top, Bot(0)); var path = new List<(int, int)>();
                for (int x = 0; x < w; x++) { py = Math.Min(py, Bot(x)); path.Add((x, py)); if (x > 1 && x < w - 2 && R() < 0.35) { int ny = Math.Max(top, Math.Min(Bot(x), py + (R() < 0.5 ? -1 : 1))); path.Add((x, ny)); py = ny; } }
                int PT = bc ? 472 : 3;
                foreach (var (x, y) in path) { int i = I(x, y); L0[i] = L0[i] == 5 ? 15 : PT; L1[i] = 0; }
                for (int i = 0; i < w * h; i++) if ((L0[i] == bse || L0[i] == 2) && L1[i] == 0) { double r = R(); if (r < 0.04) L1[i] = 31; else if (r < 0.06 && !sn) L1[i] = 30; else if (r < 0.075) L1[i] = 42; }
                foreach (var (x, y) in path) L1[I(x, y)] = 0;
                start = (1, path[0].Item2); L0[I(0, path[0].Item2)] = PT;
                var ex = path[path.Count - 1]; AddEv("door", ex.Item1, ex.Item2, "出口 (行き先未設定)");
                if (bc)
                {   // さんばし と その先の 宝箱
                    int px = Ri((int)Math.Floor(w * 0.3), (int)Math.Floor(w * 0.7)), c = Coast(px); for (int yy = c; yy < Math.Min(h - 1, c + 6); yy++) L0[I(px, yy)] = 15;
                    int ey = Math.Min(h - 2, c + 5); if (Inb(px, ey)) AddSafe("chest", px, ey);
                    for (int x = 1; x < w - 1; x++) { int c2 = Coast(x); for (int yy = c2; yy < c2 + 3; yy++) if (Inb(x, yy) && L0[I(x, yy)] == 473 && R() < 0.05) Try1(Pick(new[] { 182, 182, 133, 134 }), x, yy); }
                }
                else
                {
                    var cand = Dist(start.Item1, start.Item2).Where(kv => kv.Value > 8 && L0[kv.Key] != PT && L0[kv.Key] != 15).Select(kv => kv.Key).ToList();
                    if (cand.Count > 0) { int k = Pick(cand); AddSafe("chest", k % w, k / w); }
                }
                // かざり: 森を 大きな 木に、水べに 岩、道ばたに 花だん、入口に みちしるべ
                BigTrees(sn ? new[] { "tree_pine" } : new[] { "tree_oak", "tree_oak", "tree_apple", "tree_pine", "tree_sakura" }, bse, 0.8);
                for (int i = 0; i < w * h; i++) { int x = i % w, y = i / w; if (L0[i] != bse || L1[i] != 0) continue; if (D4.Any(d => Inb(x + d.Item1, y + d.Item2) && L0[I(x + d.Item1, y + d.Item2)] == 5) && R() < 0.12) Try1(182, x, y); }
                if (!sn) foreach (var (x, y) in path) if (R() < 0.05) TryPut(Pick(new[] { "fbox_red", "fbox_sun" }), x, y - 2, v => v == bse);
                Try1(135, start.Item1 + 1, start.Item2 - 1);
            }
            else if (type == "town")
            {
                m["bgm"] = "town"; m["bbg"] = "field";
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (Math.Min(Math.Min(x, y), Math.Min(w - 1 - x, h - 1 - y)) < 2) L0[I(x, y)] = 7;
                int ry = h >> 1, rx = w >> 1, ST = 484, PZ = 475; bool Road(int v) => v == 3 || v == ST || v == PZ;
                for (int x = 2; x < w - 2; x++) L0[I(x, ry)] = ST; for (int y = 2; y < h; y++) { L0[I(rx, y)] = ST; if (rx + 1 < w) L0[I(rx + 1, y)] = ST; }
                for (int y = ry - 3; y <= ry + 3; y++) for (int x = rx - 3; x <= rx + 4; x++) if (Inb(x, y) && Math.Min(Math.Min(x, y), Math.Min(w - 1 - x, h - 1 - y)) >= 2) L0[I(x, y)] = PZ;
                start = (rx, h - 2);
                var K = new List<string> { "h_shop", "h_inn", "h_tavern" }; K.AddRange(new[] { "h_red", "h_green", "h_bake", "h_smith", "h_church", "h_red", "h_green", "h_bake", "h_red" }.OrderBy(_ => R()));
                var houses = new List<(string k, int x, int y, int dx, int dy)>(); int want = Math.Max(3, w * h / 70);
                foreach (var k in K)
                {
                    if (houses.Count >= want) break;
                    for (int t = 0; t < 120; t++) { int x = Ri(2, w - 6), y = Ri(2, h - 7); if (!Fits(k, x, y, OKG, 1) || !Inb(x + 1, y + 5) || !OKG(L0[I(x + 1, y + 5)])) continue; PutG(GR(k), x, y, false); houses.Add((k, x, y, x + 1, y + 3)); break; }
                }
                void ToRoad(int sx, int sy)
                {
                    if (!Inb(sx, sy)) return;
                    var prev = new Dictionary<int, int> { [I(sx, sy)] = -1 }; var q = new List<int> { I(sx, sy) }; int end = -1;
                    for (int k = 0; k < q.Count; k++)
                    {
                        int c = q[k], x = c % w, y = c / w; if (Road(L0[c])) { end = c; break; }
                        foreach (var (dx, dy) in D4) { int nx = x + dx, ny = y + dy; if (!Inb(nx, ny)) continue; int j = I(nx, ny); if (!prev.ContainsKey(j) && (L0[j] == 1 || Road(L0[j])) && L1[j] == 0) { prev[j] = c; q.Add(j); } }
                    }
                    for (int c = end; c >= 0 && prev.ContainsKey(c); c = prev[c]) { if (!Road(L0[c])) L0[c] = 3; if (prev[c] == -1) break; }
                }
                foreach (var hs in houses) { var gn = P["_tgrp"][hs.k]; AddEv("door", hs.dx, hs.dy, (gn.IsObj ? gn["n"].S : "いえ") + "の入口 (行き先未設定)"); ToRoad(hs.dx, hs.dy + 1); }
                foreach (var hs in houses) { if (hs.k == "h_shop" && Walk(hs.dx + 2, hs.dy + 1)) AddSafe("shop", hs.dx + 2, hs.dy + 1); if (hs.k == "h_inn" && Walk(hs.dx + 2, hs.dy + 1)) AddSafe("inn", hs.dx + 2, hs.dy + 1); if (hs.k == "h_tavern" && Walk(hs.dx + 2, hs.dy + 1)) AddSafe("tavern", hs.dx + 2, hs.dy + 1, "酒場の人"); }
                // 酒場が建たない小さな町では、広場に酒場の人を置く (預けた仲間と入れ替えられるように)
                if (!evs.Any(e => e["name"].S == "酒場の人")) for (int t = 0; t < 60; t++) { int x = Ri(rx - 3, rx + 4), y = Ri(ry - 3, ry + 3); if (Inb(x, y) && L0[I(x, y)] == PZ && Walk(x, y) && Math.Abs(x - rx) > 1 && AddSafe("tavern", x, y, "酒場の人") != null) break; }
                int npc = 0; for (int t = 0; t < 60 && npc < 3; t++) { int x = Ri(2, w - 3), y = ry; if (Walk(x, y) && Math.Abs(x - rx) > 3 && AddSafe("npc", x, y) != null) npc++; }
                if (Walk(rx - 1, h - 3)) AddEv("sign", rx - 1, h - 3);
                // かざり: 広場に ふんすい・ベンチ・像、道ぞいに がいとう、家の まわりに 花だん・たる・ポスト、木
                TryPut("fountain", rx, ry - 2, v => v == PZ); foreach (var (x, y) in new[] { (rx - 3, ry - 3), (rx + 3, ry - 3), (rx - 3, ry + 3), (rx + 3, ry + 3) }) TryPut("bench", x, y, v => v == PZ);
                if (!TryPut("statue2", rx + 4, ry - 3, v => v == PZ)) TryPut("h_well", rx + 3, ry + 1, v => v == PZ);
                for (int x = 3; x < w - 3; x += 4) TryPut("lamp", x, ry - 2, OKG);
                for (int y = 3; y < h - 3; y += 4) TryPut("lamp", rx - 1, y - 1, OKG);
                foreach (var hs in houses) { TryPut(Pick(new[] { "fbox_red", "fbox_sun", "hedge" }), hs.x - 2, hs.y + 3, OKG); if (R() < 0.6) Try1(Pick(new[] { 412, 413, 136 }), hs.x + 4, hs.y + 3); }
                for (int t = 0; t < 40; t++) TryPut(Pick(new[] { "h_stall_r", "h_stall_b", "h_cart" }), Ri(rx - 8, rx + 6), Ri(ry - 6, ry + 4), OKG, 1);
                for (int t = 0; t < 30; t++) TryPut(Pick(new[] { "tree_oak", "tree_apple", "tree_sakura" }), Ri(2, w - 4), Ri(2, h - 4), OKG, 1);
                BigTrees(new[] { "tree_oak", "tree_oak", "tree_pine", "tree_apple" }, 1, 0.9);
                for (int i = 0; i < w * h; i++) if (L0[i] == 1 && L1[i] == 0) { double r = R(); if (r < 0.03) L1[i] = 30; else if (r < 0.04) Try1(404, i % w, i / w); }
            }
            else if (type == "city")
            {
                m["bgm"] = "town"; m["bbg"] = "field"; for (int i = 0; i < w * h; i++) L0[i] = 474; const int RS = 12, SW = 475; bool Rd(int v) => ((v - 1) % RS + RS) % RS < 2;
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (!Rd(x) && !Rd(y)) L0[I(x, y)] = SW;
                var blocks = new List<(int x, int y, int w, int h)>();
                for (int by = 3; by < h; by += RS) for (int bx = 3; bx < w; bx += RS) { int x1 = Math.Min(w - 1, bx + RS - 3), y1 = Math.Min(h - 1, by + RS - 3); if (x1 - bx >= 4 && y1 - by >= 4) blocks.Add((bx + 1, by + 1, x1 - bx - 1, y1 - by - 1)); }
                start = (1, Math.Min(h - 1, 1 + RS * Math.Max(0, (h - 2) / RS / 2))); if (!Rd(start.Item2)) start = (1, 1);
                var parks = new HashSet<int>(); for (int n = 0; n < blocks.Count; n++) if (R() < 0.3 && n > 0) parks.Add(n);
                var doors = new List<(int, int)>();
                for (int n = 0; n < blocks.Count; n++)
                {
                    var b = blocks[n];
                    if (parks.Contains(n)) { for (int y = b.y; y < b.y + b.h; y++) for (int x = b.x; x < b.x + b.w; x++) L0[I(x, y)] = 470; continue; }
                    int wl = Pick(new[] { 476, 476, 12, 11 }); for (int y = b.y; y < b.y + b.h; y++) for (int x = b.x; x < b.x + b.w; x++) L0[I(x, y)] = wl;
                    int rf = Pick(new[] { 13, 14 }); for (int x = b.x; x < b.x + b.w; x++) L0[I(x, b.y)] = rf;
                    for (int y = b.y + 1; y < b.y + b.h - 1; y++) for (int x = b.x; x < b.x + b.w; x++) if ((x - b.x) % 2 == 1 && (y - b.y) % 2 == 1) L1[I(x, y)] = 40;
                    int dx = b.x + (b.w >> 1), dy = b.y + b.h - 1; L1[I(dx, dy)] = 0; AddEv("door", dx, dy, "ビルの入口 (行き先未設定)"); doors.Add((dx, dy));
                }
                if (doors.Count > 0 && Walk(doors[0].Item1 + 1, doors[0].Item2 + 1)) AddSafe("shop", doors[0].Item1 + 1, doors[0].Item2 + 1);
                if (doors.Count > 1 && Walk(doors[1].Item1 + 1, doors[1].Item2 + 1)) AddSafe("inn", doors[1].Item1 + 1, doors[1].Item2 + 1);
                if (doors.Count > 2 && Walk(doors[2].Item1 + 1, doors[2].Item2 + 1)) AddSafe("tavern", doors[2].Item1 + 1, doors[2].Item2 + 1, "酒場の人");
                if (!evs.Any(e => e["name"].S == "酒場の人")) for (int t = 0; t < 80; t++) { int x = Ri(1, w - 2), y = Ri(1, h - 2); if (L0[I(x, y)] == SW && Walk(x, y) && AddSafe("tavern", x, y, "酒場の人") != null) break; }
                for (int t = 0, n = 0; t < 80 && n < 4; t++) { int x = Ri(1, w - 2), y = Ri(1, h - 2); if (L0[I(x, y)] == SW && Walk(x, y) && AddSafe("npc", x, y) != null) n++; }
                // かざり: 公園に 木・ふんすい・ベンチ、歩道に がいとう・ポスト
                foreach (var n in parks)
                {
                    var b = blocks[n]; TryPut("fountain", b.x + (b.w >> 1) - 1, b.y + (b.h >> 1) - 1, v => v == 470);
                    for (int t = 0; t < 12; t++) TryPut(Pick(new[] { "tree_oak", "tree_sakura", "tree_apple" }), Ri(b.x, b.x + b.w - 2), Ri(b.y, b.y + b.h - 2), v => v == 470, 0);
                    for (int t = 0; t < 6; t++) TryPut("bench", Ri(b.x, b.x + b.w - 2), Ri(b.y, b.y + b.h - 1), v => v == 470);
                }
                for (int i = 0; i < w * h; i++) { int x = i % w, y = i / w; if (L0[i] != SW || L1[i] != 0) continue; if (x % 5 == 0 && y % 6 == 2) TryPut("lamp", x, y, v => v == SW); else if (R() < 0.01) Try1(136, x, y); }
            }
            else if (type == "house" || type == "shopin" || type == "innin" || type == "tavernin" || type == "school" || type == "castle")
            {
                int WL = type == "castle" ? 477 : 476; for (int i = 0; i < w * h; i++) L0[i] = WL; m["bgm"] = type == "castle" ? "castle" : type == "shopin" ? "shop" : type == "school" ? "town" : "village"; m["bbg"] = type == "castle" ? "castle" : "field";
                int ex = w >> 1; L0[I(ex, h - 1)] = type == "castle" ? 482 : 478;
                if (type == "castle")
                {   // まんなかに 玉座の 間、左右に へや
                    int cw = Math.Max(6, Math.Min(w - 4, (int)Math.Floor(w * 0.45))) & ~1, x0 = (w - cw) >> 1, cx = x0 + (cw >> 1) - 1;
                    for (int y = 2; y < h - 1; y++) for (int x = x0; x < x0 + cw; x++) L0[I(x, y)] = 481;
                    for (int y = 4; y < h; y++) { L0[I(cx, y)] = 482; L0[I(cx + 1, y)] = 482; } L0[I(ex, h - 1)] = 482;
                    var side = new List<(int x, int y, int w, int h, int f)>();
                    if (x0 - 2 >= 4) side.AddRange(Rooms(WL, new[] { 478, 479, 480, 483 }, 1, 2, x0 - 2, h - 2)); if (w - 2 - (x0 + cw + 1) >= 3) side.AddRange(Rooms(WL, new[] { 478, 479, 480, 483 }, x0 + cw + 1, 2, w - 2, h - 2));
                    start = (ex, h - 2); Connect(side, WL);
                    AddEv("door", ex, h - 1, "出口 (行き先未設定)");
                    if (Walk(cx, 5)) AddSafe("npc", cx, 5, "王さま"); if (side.Count > 0) { var r = Pick(side); if (Walk(r.x + r.w - 1, r.y)) AddSafe("chest", r.x + r.w - 1, r.y); }
                    bool OKH(int v) => v == 481 || v == 482; TryPut("altar", cx, 2, OKH); TryPut("gargoyle", cx - 3, 2, OKH); TryPut("gargoyle", cx + 3, 2, OKH);
                    for (int y = 6; y + 1 < h - 2; y += 3) { TryPut("pillar", cx - 2, y, OKH); TryPut("pillar", cx + 3, y, OKH); }
                    Try1(141, x0, 2); Try1(141, x0 + cw - 1, 2);
                    foreach (var r in side) Furnish(r, new[] { 35, 35, 36, 34, 32 }, new[] { 33, 32, 412, 413 });
                }
                else if (type == "school")
                {   // まんなかに ろうか、上と下に 教室 (1つは 図書室)
                    int HW = 480, hy = Math.Max(4, Math.Min(h - 6, h >> 1)); var all = new List<(int x, int y, int w, int h, int f)>();
                    for (int y = hy; y <= hy + 1; y++) for (int x = 1; x < w - 1; x++) L0[I(x, y)] = HW;
                    void Band(int x0, int x1, int y0, int y1, int dy)
                    {
                        if (y1 - y0 < 1) return; int x = x0;
                        while (x <= x1)
                        {
                            int xe = Math.Min(x1, x + Ri(6, 9) - 1); if (x1 - xe < 4) xe = x1;
                            if (xe - x >= 2) { int f = Pick(new[] { 478, 478, 479 }); for (int y = y0; y <= y1; y++) for (int xx = x; xx <= xe; xx++) L0[I(xx, y)] = f; L0[I(x + ((xe - x) >> 1), dy)] = f; all.Add((x, y0, xe - x + 1, y1 - y0 + 1, f)); }
                            x = xe + 2;
                        }
                    }
                    Band(1, w - 2, 2, hy - 2, hy - 1); Band(1, ex - 2, hy + 3, h - 2, hy + 2); Band(ex + 2, w - 2, hy + 3, h - 2, hy + 2);
                    for (int y = hy + 2; y < h; y++) L0[I(ex, y)] = HW;
                    start = (ex, h - 2); AddEv("door", ex, h - 1, "出口 (行き先未設定)"); Connect(all, WL);
                    int lib = all.Count > 2 ? Ri(0, all.Count - 1) : -1, tc = 0;
                    for (int n = 0; n < all.Count; n++)
                    {
                        var r = all[n];
                        if (n == lib) { for (int y = r.y; y < r.y + r.h - 1; y += 2) for (int x = r.x; x < r.x + r.w; x++) if (x != r.x + (r.w >> 1)) Try1(35, x, y); continue; }
                        int cx = r.x + (r.w >> 1); Try1(34, cx, r.y); if (tc < 2 && Walk(cx, r.y + 1) && AddSafe("npc", cx, r.y + 1, "先生") != null) tc++;
                        for (int y = r.y + 2; y < r.y + r.h - 1; y += 2) for (int x = r.x + 1; x < r.x + r.w - 1; x += 2) Try1(34, x, y);
                        Try1(35, r.x, r.y); Try1(35, r.x + r.w - 1, r.y);
                    }
                    if (all.Count > 0) for (int t = 0, n = 0; t < 40 && n < 3; t++) { var r = Pick(all); int x = Ri(r.x, r.x + r.w - 1), y = Ri(r.y, r.y + r.h - 1); if (Walk(x, y) && AddSafe("npc", x, y, "せいと") != null) n++; }
                    if (lib >= 0) { var r = all[lib]; for (int t = 0; t < 20; t++) { int x = Ri(r.x, r.x + r.w - 1), y = Ri(r.y, r.y + r.h - 1); if (Walk(x, y) && AddSafe("chest", x, y) != null) break; } }
                    for (int x = 2; x < w - 2; x += 5) Try1(Pick(new[] { 404, 33 }), x, hy);
                }
                else
                {
                    var rs = Rooms(WL, type == "shopin" || type == "tavernin" ? new[] { 478, 479 } : type == "innin" ? new[] { 479, 483, 479 } : new[] { 478, 478, 479, 483, 480 }, 1, 2, w - 2, h - 2);
                    start = (ex, h - 2); if (!Walk(ex, h - 2)) L0[I(ex, h - 2)] = 478; AddEv("door", ex, h - 1, "出口 (行き先未設定)");
                    Connect(rs, WL);
                    if (type == "innin")
                    {   // いちばん 大きい へやが ロビー (うけつけ)、ほかは ベッドの ある 客室
                        int ri0 = 0; for (int n = 1; n < rs.Count; n++) if (rs[n].w * rs[n].h > rs[ri0].w * rs[ri0].h) ri0 = n;
                        var r = rs[ri0]; int cy = r.y + Math.Min(2, r.h - 2);
                        for (int y = r.y; y < r.y + r.h; y++) for (int x = r.x; x < r.x + r.w; x++) L0[I(x, y)] = 478; r.f = 478; rs[ri0] = r;
                        if (r.h >= 4)
                        {
                            int cw = Math.Min(r.w - 2, 5); for (int x = r.x; x < r.x + cw; x++) L1[I(x, cy)] = 34; int sx = r.x + (cw >> 1); if (Walk(sx, cy + 1)) AddSafe("inn", sx, cy + 1, "宿屋の人");
                            for (int x = r.x; x < r.x + cw; x++) if (R() < 0.6) Try1(Pick(new[] { 35, 32, 33 }), x, r.y);
                            if (!ReachOk()) for (int x = r.x; x < r.x + r.w; x++) if (L1[I(x, cy)] == 34) { L1[I(x, cy)] = 0; break; }
                        }
                        for (int t = 0; t < 10; t++) { int x = Ri(r.x, r.x + r.w - 1), y = Ri(r.y + 3, r.y + r.h - 1); if (Walk(x, y) && !(x == start.Item1 && y == start.Item2) && AddSafe("npc", x, y, "たびびと") != null) break; }
                        Try1(404, r.x + r.w - 1, r.y + r.h - 1);
                        for (int n = 0; n < rs.Count; n++) { if (n == ri0) continue; var q = rs[n]; for (int x = q.x; x < q.x + q.w; x += 2) Try1(36, x, q.y); Furnish(q, new[] { 33, 34 }, new[] { 32, 33, 404 }); }
                    }
                    else if (type == "shopin")
                    {   // いちばん 大きい へやに カウンターと 店の人
                        var r = rs.OrderByDescending(q => q.w * q.h).First(); int cy = r.y + Math.Min(2, r.h - 2);
                        if (r.h >= 4)
                        {
                            for (int x = r.x; x < r.x + r.w; x++) if (x != r.x + r.w - 1) L1[I(x, cy)] = 34; int sx = r.x + (r.w >> 1); if (Walk(sx, cy + 1)) AddSafe("shop", sx, cy + 1, "お店の人");
                            for (int x = r.x; x < r.x + r.w; x++) if (R() < 0.6) Try1(Pick(new[] { 35, 35, 32, 33 }), x, r.y);
                            if (!ReachOk()) for (int x = r.x; x < r.x + r.w; x++) if (L1[I(x, cy)] == 34) { L1[I(x, cy)] = 0; break; }
                        }
                        foreach (var q in rs.Where(q => !q.Equals(r))) Furnish(q, new[] { 32, 33, 412, 413, 35 }, new[] { 32, 33 });
                    }
                    else if (type == "tavernin")
                    {   // いちばん大きい部屋にカウンターと酒場の人、テーブルと仲間になりそうな旅人 (editor.js と同じ)
                        var r = rs.OrderByDescending(q => q.w * q.h).First(); int cy = r.y + Math.Min(2, r.h - 2);
                        if (r.h >= 4)
                        {
                            for (int x = r.x; x < r.x + r.w; x++) if (x != r.x + r.w - 1) L1[I(x, cy)] = 34; int sx = r.x + (r.w >> 1); if (Walk(sx, cy + 1)) AddSafe("tavern", sx, cy + 1, "酒場の人");
                            for (int x = r.x; x < r.x + r.w; x++) if (R() < 0.7) Try1(Pick(new[] { 412, 412, 35, 33 }), x, r.y);
                            if (!ReachOk()) for (int x = r.x; x < r.x + r.w; x++) if (L1[I(x, cy)] == 34) { L1[I(x, cy)] = 0; break; }
                        }
                        if (!evs.Any(e => e["name"].S == "酒場の人")) for (int t = 0; t < 60; t++) { var q = Pick(rs); int x = Ri(q.x, q.x + q.w - 1), y = Ri(q.y, q.y + q.h - 1); if (Walk(x, y) && !(x == start.Item1 && y == start.Item2) && AddSafe("tavern", x, y, "酒場の人") != null) break; }
                        for (int y = cy + 3; y < r.y + r.h - 1; y += 2) for (int x = r.x + 1; x < r.x + r.w - 1; x += 3) Try1(34, x, y);
                        for (int t = 0, n = 0; t < 30 && n < 2; t++) { int x = Ri(r.x, r.x + r.w - 1), y = Ri(cy + 2, r.y + r.h - 1); if (Walk(x, y) && !(x == start.Item1 && y == start.Item2) && AddSafe("npc", x, y, "旅の戦士") != null) n++; }
                        foreach (var q in rs.Where(q => !q.Equals(r))) Furnish(q, new[] { 412, 413, 33 }, new[] { 412, 413 });
                    }
                    else
                    {
                        foreach (var r in rs) Furnish(r, r.f == 480 ? new[] { 34, 33, 32 } : r.f == 483 ? new[] { 36, 35, 33 } : new[] { 36, 35, 34, 33 }, new[] { 32, 33, 404 });
                        if (rs.Count > 1) { var r = rs[rs.Count - 1]; for (int t = 0; t < 20; t++) { int x = Ri(r.x, r.x + r.w - 1), y = Ri(r.y, r.y + r.h - 1); if (Walk(x, y) && AddSafe("chest", x, y) != null) break; } }
                        if (rs.Count > 0) { var r0 = rs[0]; for (int t = 0; t < 10; t++) { int x = Ri(r0.x, r0.x + r0.w - 1), y = Ri(r0.y, r0.y + r0.h - 1); if (Walk(x, y) && !(x == start.Item1 && y == start.Item2) && AddSafe("npc", x, y) != null) break; } }
                    }
                }
                // かべの 見た目: へやの 上がわ (下に ゆかが ある かべ) だけ かべの 面を 見せ、ほかは 黒い かべの 上に する
                int FACE = type == "castle" ? 11 : 12;
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (L0[I(x, y)] == WL) { int b = y + 1 < h ? L0[I(x, y + 1)] : WL; L0[I(x, y)] = b != WL && b != FACE && b != 20 && P1(b) ? FACE : 20; }
                for (int x = 1; x < w - 1; x++) if (L0[I(x, 1)] == FACE && x % 3 == 1 && L1[I(x, 1)] == 0) L1[I(x, 1)] = 40;
                for (int y = 2; y < h; y++) for (int x = 1; x < w - 1; x++) if (L0[I(x, y)] == FACE && L0[I(x - 1, y)] == FACE && L0[I(x + 1, y)] == FACE && x % 4 == 2 && L1[I(x, y)] == 0 && R() < 0.5) L1[I(x, y)] = 40;
            }
            // さいごに: スタートから とどかない イベントは けす
            { var d = Dist(start.Item1, start.Item2); evs = evs.Where(e => D5.Any(q => d.ContainsKey(I(e["x"].I + q.Item1, e["y"].I + q.Item2)) && Inb(e["x"].I + q.Item1, e["y"].I + q.Item2))).ToList(); }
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
