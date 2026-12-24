// RPGアトリエ for Unity — 2/4: 画面のまど・メニュー・お店・宿屋
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace RPGAtelier
{
    public class CI { public string t = "", r, h, id, ic; public bool dis; }
    public class CO { public int cols = 1, rows = 7, sel; public float? x, y, w; public bool alignR, up, cancel = true, help, still; public string title; }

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

        class MsgWin : UIEl { public string name; public Texture2D fi; public List<List<string>> pages; public int pg; public double t0; public bool full, waitless; public Task done; }
        MsgWin ShowMsg(string text, string name, bool waitless, Texture2D face)
        {
            var lines = Wrap(text, face != null ? W - 74 : W - 28); var pages = new List<List<string>>();
            for (int i = 0; i < lines.Count; i += 3) pages.Add(lines.Skip(i).Take(3).ToList());
            var u = new MsgWin { name = name, fi = face, pages = pages, t0 = Now, full = waitless, waitless = waitless };
            u.draw = () =>
            {
                float y = H - 54; Gfx.Box(4, y, W - 8, 50);
                if (!string.IsNullOrEmpty(u.name)) { float w = Gfx.Measure(u.name, 9) + 12; Gfx.Box(8, y - 15, w, 16); Tx(u.name, 14, y - 12, "#ffe680", 9); }
                var p = u.pg < u.pages.Count ? u.pages[u.pg] : new List<string>(); int all = p.Sum(l => l.Length);
                int n = u.full ? 1000000000 : (int)Math.Floor((Now - u.t0) / 28);
                if (n >= all) u.full = true;
                float ox = u.fi != null ? 58 : 12;
                if (u.fi != null) { Gfx.Img(u.fi, 9, y + 4, 42, 42, 1, false); Gfx.Frame(9, y + 4, 42, 42, new Color(1, 1, 1, 0.7f), 1); }
                for (int i = 0; i < p.Count; i++) { var l = p[i]; Tx(l.Substring(0, Math.Max(0, Math.Min(l.Length, n))), ox, y + 7 + i * 13); n -= l.Length; }
                if (u.full && !u.waitless && Mathf.FloorToInt(t * 3) % 2 == 1) Tx("▼", W - 18, y + 38, "#ffffff", 8);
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
        async Task Message(string text, string name = "", Texture2D face = null) { var u = ShowMsg(text, name, false, face); await u.done; RmUI(u); }

        // 選ぶまど
        async Task<int> Choose(List<CI> its, CO o)
        {
            int cols = o.cols, rows = Math.Min((int)Math.Ceiling(its.Count / (double)cols), o.rows);
            var u = new UIEl(); int sel = Math.Min(o.sel, its.Count - 1), off = 0;
            float io = its.Any(x => !string.IsNullOrEmpty(x.ic)) ? 13 : 0;
            float w = Math.Min(W - 8, o.w ?? (its.Count == 0 ? 0 : its.Max(x => Mw(x.t, 10) + (x.r != null ? Mw(x.r, 10) + 16 : 0))) + 26 + io), h = rows * 13 + 10;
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
                        float yy = y0 + 5 + r * 13, xx = x0 + q * cw; string col = it.dis ? "#7a7f99" : "#ffffff";
                        if (io > 0) { var ict = G.Icon(it.ic); if (ict != null) Gfx.Img(ict, xx + 15, yy - 1, 11, 11, it.dis ? 0.5f : 1, false); }
                        Tx(it.t, xx + 16 + io, yy, col); if (it.r != null) Tx(it.r, xx + cw - 6, yy, col, 10, 2);
                        if (idx == sel && (Mathf.FloorToInt(t * 3) % 3 != 0 || o.still)) Tx("▶", xx + 5, yy, "#ffffff", 9);
                    }
                int nr = (int)Math.Ceiling(its.Count / (double)cols);
                if (off > 0) Tx("▲", x0 + w / 2, y0 - 2, "#ffffff", 7, 1);
                if (off + rows < nr) Tx("▼", x0 + w / 2, y0 + h - 7, "#ffffff", 7, 1);
                if (o.help && sel >= 0 && sel < its.Count && !string.IsNullOrEmpty(its[sel].h)) { Gfx.Box(4, H - 26, W - 8, 22); Tx(its[sel].h, 12, H - 20, "#ffffff", 9); }
            };
            UI.Add(u);
            try
            {
                for (;;)
                {
                    var k = await Key(); int n = its.Count, rowsAll = (int)Math.Ceiling(n / (double)cols);
                    if (k == "up") { sel = cols > 1 ? (sel - cols + n * cols) % (rowsAll * cols) : (sel + n - 1) % n; if (sel >= n) sel = n - 1; AU.SE("cursor"); }
                    else if (k == "down") { sel = cols > 1 ? (sel + cols) % (rowsAll * cols) : (sel + 1) % n; if (sel >= n) sel = cols > 1 ? sel % cols : 0; AU.SE("cursor"); }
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
        UIEl GoldWin() => new UIEl { draw = () => { Gfx.Box(W - 84, 4, 80, 20); Tx($"{st["gold"].I} G", W - 12, 9, "#ffe680", 10, 2); } };
        UIEl PartyWin(bool top)
        {
            var o = new UIEl();
            o.draw = () =>
            {
                int n = Party.Count; float w = (W - 8f) / Math.Max(1, n), y0 = top ? 4 : H - 46, hh = top ? 38 : 42, lh = top ? 11 : 12;
                for (int i = 0; i < n; i++)
                {
                    var m = Party[i]; var s = StatOf(m); float x = 4 + i * w;
                    Gfx.Box(x, y0, w - 2, hh);
                    if (i == o.hi) Gfx.Frame(x + 1, y0 + 1, w - 4, hh - 2, Gfx.Hex("#ffe680"), 1.5f);
                    bool dead = m["hp"].I <= 0;
                    bool nar = n > 4; string nm = s.name; int mc = Math.Max(1, (int)((w - 8) / 8)); if (nar && nm.Length > mc) nm = nm.Substring(0, mc);
                    Tx(nm, x + 5, y0 + 4, dead ? "#ff7a7a" : "#ffffff", nar ? 8 : 9);
                    Tx($"HP{m["hp"].I}", x + 5, y0 + 4 + lh, dead ? "#ff7a7a" : m["hp"].I < s.hp / 4.0 ? "#ffd23a" : "#ffffff", 9);
                    Tx($"MP{m["mp"].I}", x + 5, y0 + 4 + lh * 2, "#ffffff", 9);
                    if (!nar) Tx($"L{m["lv"].I}", x + w - 7, y0 + 4, "#a8b0d8", 8, 2);
                    if (B != null && !dead && AilTag(m) is (string, string) an) Tx(an.n, x + w - 7, y0 + 4 + lh * 2, an.col, 8, 2);
                    if (B != null && !dead && bfs.TryGetValue(m, out var bo)) { float bx2 = x + w - 7; foreach (var bk in new[] { "spd", "def", "atk" }) if (bo.TryGetValue(bk, out var bv)) { bool up = bv.n > 0; Tx((bk == "atk" ? "攻" : bk == "def" ? "守" : "速") + (up ? "↑" : "↓"), bx2, y0 + 4 + lh, up ? "#ff9a7a" : "#7ab0ff", 8, 2); bx2 -= 17; } }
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
        async Task<int> PickMember(string title, bool aliveOnly = false, int sel = 0)
        {
            var L = Party.Select(m => { var s = StatOf(m); return new CI { t = s.name, r = $"HP{m["hp"].I}/{s.hp}", dis = aliveOnly && m["hp"].I <= 0 }; }).ToList();
            return await Choose(L, new CO { title = title, x = 4, y = 24, sel = sel });
        }

        /* ---------- メニュー ---------- */
        async Task<bool> UseItem(string id)
        {
            var it = IT(id); if (it == null) return false; string kind = it["kind"].S;
            if (GameData.IsEquip(P, IT(id))) { await Message("「そうび」から そうびしてね。"); return false; }
            if (kind == "key") { await Message(it["desc"].Or("だいじなものだ。")); return false; }
            if (kind == "cure") { AU.SE("buzz"); await Message("戦闘の ときに つかってね。"); return false; }
            if (kind == "warp") { if (!await WarpMenu()) return false; if (!it["keep"].B) st["items"][id] = st["items"][id].I - 1; return true; }
            int i = await PickMember($"{it["name"].S}を だれに？"); if (i < 0) return false;
            var m = Party[i]; var s = StatOf(m);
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
            foreach (var kv in st["items"].Pairs)
            {
                var it = IT(kv.Key); if (kv.Value.I <= 0 || it == null || (filt != null && !filt(it))) continue;
                r.Add(new CI { id = kv.Key, ic = it["icon"].S, t = it["name"].S, r = "×" + kv.Value.I, h = it["desc"].S });
            }
            return r;
        }
        // ならびかえ (engine.js の orderMenu と おなじ): パーティの 2人を いれかえる
        async Task OrderMenu()
        {
            for (;;)
            {
                if (Party.Count < 2) { await Message("ならびかえる なかまが いない。"); return; }
                int a = await Choose(Party.Select((m, i) => new CI { t = $"{i + 1}. {StatOf(m).name}", r = $"L{m["lv"].I}" }).ToList(), new CO { x = 12, y = 30, w = 216, title = "ならびかえ: 1人めを えらぶ" }); if (a < 0) return;
                int b = await Choose(Party.Select((m, i) => new CI { t = (i == a ? "★ " : "") + $"{i + 1}. {StatOf(m).name}", r = $"L{m["lv"].I}" }).ToList(), new CO { x = 12, y = 30, w = 216, title = "だれと いれかえる？" }); if (b < 0 || b == a) continue;
                var t0 = Party[a]; Party[a] = Party[b]; Party[b] = t0; AU.SE("ok");
            }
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
                        int i = await Choose(Res.Select(m => new CI { t = StatOf(m).name, r = $"L{m["lv"].I}" }).ToList(), new CO { x = 12, y = 30, w = 216, title = "だれを くわえる？" }); if (i < 0) continue;
                        var m0 = Res[i]; st["reserve"].RemoveAt(i); st["party"].Add(m0); AU.SE("lvup"); await Message($"{StatOf(m0).name}が パーティに くわわった！");
                    }
                    else
                    {
                        if (Party.Count <= 1 || Res.Count >= RMax) { await Message("これいじょう あずけられない。"); continue; }
                        int i = await Choose(Party.Select(m => new CI { t = StatOf(m).name, r = $"L{m["lv"].I}" }).ToList(), new CO { x = 12, y = 30, w = 216, title = "だれを あずける？" }); if (i < 0) continue;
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
        async Task Craft(JV ids)
        {
            var RC = P["recipes"].Items.Where(r => ids.Count == 0 || ids.Items.Any(x => x.S == r["id"].S)).ToList(); if (RC.Count == 0) { await Message("つくれる ものが ない。"); return; }
            var gw = GoldWin(); UI.Add(gw);
            try
            {
                for (;;)
                {
                    var L = RC.Select(r =>
                    {
                        var it = IT(r["out"].S); bool ok = r["mats"].Items.All(q => st["items"][q["id"].S].I >= Math.Max(1, q["n"].I)) && st["gold"].I >= r["gold"].I;
                        string h = string.Join(" ", r["mats"].Items.Select(q => $"{IT(q["id"].S)?["name"].S ?? "?"}×{Math.Max(1, q["n"].I)}({st["items"][q["id"].S].I})"));
                        return new CI { ic = it?["icon"].S, t = (it != null ? it["name"].S : "?") + (r["outN"].I > 1 ? " ×" + r["outN"].I : ""), r = r["gold"].I > 0 ? r["gold"].I + "G" : "", dis = it == null || !ok, h = h != "" ? h : "ざいりょう なし" };
                    }).ToList();
                    int i = await Choose(L, new CO { x = 4, y = 28, w = 210, help = true, title = "なにを つくる？", rows = 6 }); if (i < 0) break;
                    var r0 = RC[i]; var it0 = IT(r0["out"].S); if (L[i].dis) { AU.SE("buzz"); continue; }
                    foreach (var q in r0["mats"].Items) st["items"][q["id"].S] = st["items"][q["id"].S].I - Math.Max(1, q["n"].I);
                    st["gold"] = st["gold"].I - r0["gold"].I; st["items"][it0["id"].S] = st["items"][it0["id"].S].I + Math.Max(1, r0["outN"].I); AU.SE("item"); await Message($"{it0["name"].S}が できあがった！");
                }
            }
            finally { RmUI(gw); }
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
                var rows = new[] { ("HP", e0["hp"].I.ToString()), ("こうげき", e0["atk"].I.ToString()), ("ぼうぎょ", e0["def"].I.ToString()), ("すばやさ", e0["spd"].I.ToString()), ("けいけんち", e0["exp"].I.ToString()), ("お金", e0["gold"].I + "G"), ("弱点", ElN(e0["weak"].S)), ("つよい 属性", ElN(e0["res"].S)), ("おとす もの", e0["drop"].S != "" && dr != null ? dr["name"].S : "なし"), ("たおした 数", $"{st["book"][e0["id"].S].I}たい") };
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
        // クエスト (engine.js の questMenu と おなじ): すすめている ものを 上に。えらぶと せつめい
        async Task QuestMenu()
        {
            for (;;)
            {
                var Q = st["quests"].IsArr ? st["quests"].Items.OrderBy(q => q["done"].B ? 1 : 0).ToList() : new List<JV>();
                if (Q.Count == 0) { await Message("まだ クエストを うけていない。"); return; }
                int i = await Choose(Q.Select(q => new CI { t = (q["done"].B ? "✓ " : "・") + q["n"].S, r = q["done"].B ? "たっせい" : "すすめている" }).ToList(), new CO { x = 12, y = 30, w = 216, title = "クエスト" });
                if (i < 0) return;
                await Message($"「{Q[i]["n"].S}」\n{(Q[i]["d"].S != "" ? Q[i]["d"].S : Q[i]["done"].B ? "たっせいした！" : "")}");
            }
        }
        // テストの べんり画面 (Unity の エディタで あそぶ ときだけ。F9 で ひらく / engine.js の debugMenu と おなじ)
        bool dbgThru, dbgNoEnc;
        void OpenDebug()
        {
            if (!Application.isEditor || mode != "map" || busy || UI.Count > 0 || waiters.Count > 0) return;
            Guard(DebugJob());
        }
        async Task DebugJob() { busy = true; try { await DebugMenu(); } finally { busy = false; } }
        async Task DebugMenu()
        {
            AU.SE("ok"); int sel = 0;
            for (; ; )
            {
                var L = Items("スイッチ", "変数", $"かべ すりぬけ: {(dbgThru ? "ON" : "OFF")}", $"敵が でない: {(dbgNoEnc ? "ON" : "OFF")}", "お金 +1000", "アイテムを ぜんぶ +10", "ぜんいん 全回復", "ぜんいん レベル +5", "ほかの マップへ");
                int k = await Choose(L, new CO { title = "テストの べんり画面", x = 12, y = 30, w = 190, rows = 9, sel = sel }); if (k < 0) return; sel = k;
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
                if (k == 2) dbgThru = !dbgThru;
                if (k == 3) dbgNoEnc = !dbgNoEnc;
                if (k == 4) { st["gold"] = st["gold"].I + 1000; AU.SE("item"); }
                if (k == 5) { foreach (var it in P["items"].Items) st["items"][it["id"].S] = st["items"][it["id"].S].I + 10; AU.SE("item"); }
                if (k == 6) { foreach (var m in Party.Concat(Res)) { var s = StatOf(m); m["hp"] = s.hp; m["mp"] = s.mp; } AU.SE("heal"); }
                if (k == 7) { foreach (var m in Party) { var a = StatOf(m); m["lv"] = Math.Min(99, m["lv"].I + 5); m["exp"] = Math.Max(m["exp"].I, ExpFor(m["lv"].I, m)); var b = StatOf(m); m["hp"] = m["hp"].I + b.hp - a.hp; m["mp"] = m["mp"].I + b.mp - a.mp; } AU.SE("lvup"); }
                if (k == 8)
                {
                    int i = await Choose(P["maps"].Items.Select(x => new CI { t = x["name"].S }).ToList(), new CO { title = "どの マップへ？", x = 12, y = 30, w = 200, rows = 9 }); if (i < 0) continue;
                    var mm = P["maps"][i]; bool isStart = mm["id"].S == P["start"]["map"].S; int x = isStart ? P["start"]["x"].I : mm["w"].I / 2, y = isStart ? P["start"]["y"].I : mm["h"].I / 2;
                    UI.Clear(); await FadeTo(1, 200); LoadMap(mm["id"].S, x, y, st["dir"].I);
                    if (!Pass(x, y, null)) { bool found = false; for (int r = 1; r < Math.Max(mm["w"].I, mm["h"].I) && !found; r++) for (int yy = y - r; yy <= y + r && !found; yy++) for (int xx = x - r; xx <= x + r; xx++) if (Pass(xx, yy, null)) { pl.x = xx; pl.y = yy; found = true; break; } }
                    st["map"] = mm["id"].S; st["x"] = pl.x; st["y"] = pl.y; await FadeTo(0, 200); return;
                }
            }
        }
        async Task Menu()
        {
            busy = true; AU.SE("ok"); var pw = PartyWin(false); var gw = GoldWin(); UI.Add(pw); UI.Add(gw);
            try
            {
                for (;;)
                {
                    int k0 = await Choose(Items("どうぐ", "わざ", "そうび", "つよさ", "ならびかえ", "さくせん", "クエスト", "きろく", "セーブ", "タイトルへ"), new CO { x = 4, y = 4, w = 82, rows = 10 });
                    if (k0 < 0) break;
                    if (k0 == 4) { await OrderMenu(); continue; }
                    if (k0 == 5) { await TacMenu(); continue; }
                    if (k0 == 6) { await QuestMenu(); continue; }
                    if (k0 == 7) { await RecMenu(); if (warpFlag) { warpFlag = false; break; } continue; }
                    int k = k0 > 7 ? k0 - 4 : k0;
                    if (k == 0)
                    {
                        for (;;)
                        {
                            var L = ItemList(); if (L.Count == 0) { await Message("どうぐを もっていない。"); break; }
                            int i = await Choose(L, new CO { x = 4, y = 4, w = 170, help = true, rows = 6 }); if (i < 0) break;
                            await UseItem(L[i].id); if (warpFlag) break;
                        }
                        if (warpFlag) { warpFlag = false; break; }
                    }
                    if (k == 1)
                    {
                        int mi = await PickMember("だれの わざ？"); if (mi < 0) continue;
                        var m = Party[mi]; var L = SkillsOf(m); int lc = SpCands(m).Count > 0 ? 1 : 0; if (L.Count == 0 && lc == 0) { await Message("つかえる わざが ない。"); continue; }
                        var FK = new[] { "heal", "healall", "revive", "mpheal", "cure" };
                        var CL = new List<CI>(); if (lc == 1) CL.Add(new CI { t = "📘 わざを おぼえる", r = SpOf(m) + "SP", h = "スキルポイントで あたらしい わざを おぼえる" });
                        CL.AddRange(L.Select(s => new CI { ic = s["icon"].S, t = s["name"].S, r = MpCost(m, s) + "MP", dis = !FK.Contains(s["kind"].S) || !CanUse(m, s) || m["hp"].I <= 0, h = WhyNot(m, s) }));
                        int j = await Choose(CL, new CO { x = 4, y = 4, w = 170, help = true });
                        if (j < 0) continue; if (lc == 1 && j == 0) { await LearnMenu(m); continue; } var sk = L[j - lc]; string kd = sk["kind"].S;
                        int tg = kd == "healall" ? 0 : await PickMember($"{sk["name"].S}を だれに？", kd != "revive"); if (tg < 0) continue;
                        m["mp"] = m["mp"].I - MpCost(m, sk); if (sk["hpc"].I > 0) m["hp"] = Math.Max(1, m["hp"].I - sk["hpc"].I);
                        foreach (var x in kd == "healall" ? Party.Where(p => p["hp"].I > 0).ToList() : new List<JV> { Party[tg] })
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
                            var S = GameData.Slots(P, A(m["a"].S)); var E = EqOf(m); var s = StatOf(m);
                            int sl = await Choose(S.Select((x, i) => new CI { t = x.n != "" ? x.n : "?", r = IT(E[i].S) != null ? IT(E[i].S)["name"].S : "なし" }).ToList(), new CO { x = 4, y = 24, w = 170, title = s.name + $" こうげき{s.atk} ぼうぎょ{s.def}", rows = Math.Min(8, S.Count) });
                            if (sl < 0) break;
                            string kind = S[sl].t;
                            var L = new List<CI> { new CI { id = "", t = "はずす" } };
                            foreach (var ci in ItemList(it => it["kind"].S == kind)) { if (!GameData.CanEquip(CatsOf(m), m["a"].S, IT(ci.id))) { ci.dis = true; ci.h = $"{s.name}は そうびできない" + (ci.h != null && ci.h != "" ? "  " + ci.h : ""); } L.Add(ci); }
                            var cur = IT(E[sl].S); if (cur != null && cur["curse"].B) { AU.SE("buzz"); await Message($"{cur["name"].S}は のろわれていて はずせない！"); continue; }
                            int j = await Choose(L, new CO { x = 4, y = 24, w = 170, help = true }); if (j < 0) continue;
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
                            Tx(s.name, 60, 26, "#ffe680", 11); Tx($"レベル {m["lv"].I}", 140, 26);
                            var rl = new List<(string, string)> { ("HP", $"{m["hp"].I} / {s.hp}"), ("MP", $"{m["mp"].I} / {s.mp}"), ("こうげき", s.atk.ToString()), ("ぼうぎょ", s.def.ToString()), ("すばやさ", s.spd.ToString()) };
                            var S2 = GameData.Slots(P, A(m["a"].S)); var E2 = EqOf(m); for (int q = 0; q < S2.Count; q++) { var gi = IT(E2[q].S); rl.Add((S2[q].n != "" ? S2[q].n : "?", gi != null ? gi["name"].S : "なし")); }
                            var cl0 = ClsOf(m); if (cl0 != null) rl.Add(("職業", cl0["name"].S)); if (SpAny()) rl.Add(("SP", SpOf(m).ToString()));
                            foreach (var ps in PassOf(m)) rl.Add(("パッシブ", ps["name"].S)); rl.Add(("つぎのレベルまで", nx.ToString())); var rows = rl.ToArray();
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
                    int k = await Choose(Items("かう", "うる", "やめる"), new CO { x = 4, y = 4 }); if (k < 0 || k == 2) break;
                    if (k == 0)
                    {
                        for (;;)
                        {
                            var L = ids.Select(IT).Where(x => x != null).Select(it => new CI { id = it["id"].S, ic = it["icon"].S, t = it["name"].S, r = it["price"].I + "G", h = it["desc"].S + (st["items"][it["id"].S].I > 0 ? $"(もっている:{st["items"][it["id"].S].I})" : "") }).ToList();
                            int i = await Choose(L, new CO { x = 4, y = 28, w = 200, help = true, title = "なにを かいますか？" }); if (i < 0) break;
                            var it2 = IT(L[i].id); int price = it2["price"].I;
                            if (st["gold"].I < price) { AU.SE("buzz"); await Message("お金が たりないようです。"); continue; }
                            if (!await AskYN($"{it2["name"].S}は {price}ゴールドです。かいますか？")) continue;
                            st["gold"] = st["gold"].I - price; st["items"][it2["id"].S] = st["items"][it2["id"].S].I + 1; AU.SE("item"); await Message("まいど ありがとう！");
                        }
                    }
                    if (k == 1)
                    {
                        for (;;)
                        {
                            var L = ItemList(it => it["kind"].S != "key"); foreach (var x in L) x.r = (IT(x.id)["price"].I / 2) + "G";
                            if (L.Count == 0) { await Message("うれるものを もっていないようです。"); break; }
                            int i = await Choose(L, new CO { x = 4, y = 28, w = 200, help = true, title = "なにを うりますか？" }); if (i < 0) break;
                            var it2 = IT(L[i].id); int pr = it2["price"].I / 2;
                            if (!await AskYN($"{it2["name"].S}なら {pr}ゴールドで かいとります。")) continue;
                            st["items"][it2["id"].S] = st["items"][it2["id"].S].I - 1; st["gold"] = st["gold"].I + pr; AU.SE("item");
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
