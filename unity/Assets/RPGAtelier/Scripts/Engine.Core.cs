// RPGスタジオ for Unity — ゲームを動かすところ (engine.js を C# に うつしたもの)
// 1/4: 待つしくみ・入力・データの計算・マップ・イベントの命令
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UnityEngine;

namespace RPGAtelier
{
    public class QuitException : Exception { }
    public class Mover { public int x, y, dir; public float mv; public bool moving; }
    public class Pl : Mover { public bool noArr; }
    public class Ev : Mover { public JV ev; public int pi = -2; public JV pg; public float wt; public bool gone, paraRun; public int ri, rt; }
    public class UIEl { public Action draw; public int hi = -1; public Func<float, float, int> hit; public Action<int> pick; public float fl; public bool pw; }
    public class Stat { public string name = "?", spr = "", face = ""; public JV mon; public int hp, mp, atk, def, spd, mat, mdf; }

    public partial class RpgEngine : MonoBehaviour
    {
        public const int TS = 16, VW = 15, W = VW * TS, H0 = 11 * TS;
        // 画面の 高さ: よこ向き = 176 / たて向き = 画面に あわせて たて長
        public static int VH = 11, H = H0;
        static int BY => Math.Max(0, (int)Math.Round((H - H0) * 0.55));
        static bool BPort => H - H0 > 60;
        int BFY => BPort ? Math.Max(BY + 118, H - 72) : B != null && SIDE ? H - (int)SideBox().hh - 16 : BY + 118;   // 戦闘の 敵の 足もと
        void UpdateView()
        {
            string o = P["orient"].S; float asp = (Screen.height - PadZone) / Math.Max(1, Screen.width); int h = H0;
            if (o != "land" && asp > (float)H0 / W * 1.08f) h = Mathf.RoundToInt(W * asp); else if (o == "port") h = Mathf.RoundToInt(W * 16f / 9f);
            H = Gfx.H = h; VH = Mathf.CeilToInt(h / (float)TS);
        }
        static readonly int[] DX = { 0, -1, 1, 0 }, DY = { 1, 0, 0, -1 };
        const float SPD = 4.6f;

        public GameData G;
        public Synth AU;
        public Action onQuit;          // ゲームを えらぶ画面に もどる
        JV P, st;
        bool alive, busy;
        string mode = "title";
        JV map; int[] L0, L1;
        List<Ev> evs = new List<Ev>();
        Pl pl;
        List<UIEl> UI = new List<UIEl>();
        float fadeA, flashA, shakeT, t;
        readonly HashSet<string> ranAuto = new HashSet<string>();
        int depth, mapTok;
        readonly float[] tintC = new float[4];
        class Pic { public Texture2D im; public float a; }
        Pic pic;
        double endT; string endText = "";

        static readonly System.Random RNG = new System.Random();
        static double Rand() => RNG.NextDouble();
        static double Rnd(double a, double b) => a + Rand() * (b - a);
        static double Round(double v) => GameData.Rnd(v);
        static double Now => Time.realtimeSinceStartupAsDouble * 1000;

        /* ---------- 待つしくみ ---------- */
        class Waiter { public TaskCompletionSource<string> tcs; public Func<string, bool> accept; }
        readonly List<Waiter> waiters = new List<Waiter>();
        readonly List<KeyValuePair<double, TaskCompletionSource<bool>>> timers = new List<KeyValuePair<double, TaskCompletionSource<bool>>>();
        readonly HashSet<string> held = new HashSet<string>();
        string repKey; double repAt;

        bool SIM;   // 戦闘バランスの しらべ: まちを ぜんぶ とばす
        Task<string> Key()
        {
            if (SIM) return Task.FromResult("a");
            if (!alive) throw new QuitException();
            var w = new Waiter { tcs = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously) };
            waiters.Add(w); return w.tcs.Task;
        }
        // 遊ぶ人の オプション (ゲームごとに PlayerPrefs へ 保存): ダッシュ・文字の はやさ・戦闘の はやさ・音量
        static readonly (string k, int v)[] GO_DEF = { ("dash", 1), ("msg", 1), ("bspd", 1), ("bgm", 10), ("se", 10), ("amsg", 0), ("diff", 0) };
        JV GO = JV.Obj();
        string GoKey => "RPGAtelier.opt." + P["id"].S;
        void GoLoad() { JV o = null; try { o = JV.Parse(PlayerPrefs.GetString(GoKey, "{}")); } catch { } GO = JV.Obj(); foreach (var d in GO_DEF) GO[d.k] = o != null && o.Has(d.k) && o[d.k].IsNum ? o[d.k].I : d.v; GoApply(); }
        void GoReset() { GO = JV.Obj(); foreach (var d in GO_DEF) GO[d.k] = d.v; GoSave(); }
        void GoSave() { PlayerPrefs.SetString(GoKey, GO.ToString()); PlayerPrefs.Save(); GoApply(); }
        void GoApply() { if (AU != null) AU.SetMix(GO["bgm"].I / 10f, GO["se"].I / 10f); }
        // 戦闘中は 「戦闘の はやさ」で 待ち時間を みじかく する
        double SpdMs(double ms) { double b = B != null ? (GO["bspd"].I == 2 ? 2.4 : GO["bspd"].I == 1 ? 1.6 : 1) : 1; return ms / (fast ? 3 : 1) / b; }
        bool Dashing => !P["noDash"].B && (GO["dash"].I != 0) != (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));
        Task Sleep(double ms)
        {
            if (SIM) return Task.CompletedTask;
            if (!alive) throw new QuitException();
            var tc = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            timers.Add(new KeyValuePair<double, TaskCompletionSource<bool>>(Now + SpdMs(ms), tc)); return tc.Task;
        }
        // ms の あいだに おされた キー (a か b)。なければ null
        async Task<string> KeyIn(double ms)
        {
            if (SIM) return null;
            if (!alive) throw new QuitException();
            var w = new Waiter { tcs = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously), accept = k => k == "a" || k == "b" };
            waiters.Add(w); var s = Sleep(ms);
            var done = await Task.WhenAny(w.tcs.Task, s); waiters.Remove(w);
            if (!alive) throw new QuitException();
            return done == w.tcs.Task ? w.tcs.Task.Result : null;
        }
        async Task SleepOrKey(double ms)
        {
            if (SIM) return;
            if (!alive) throw new QuitException();
            var w = new Waiter { tcs = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously), accept = k => k == "a" || k == "b" };
            waiters.Add(w); var s = Sleep(ms);
            await Task.WhenAny(w.tcs.Task, s); waiters.Remove(w);
            if (!alive) throw new QuitException();
        }
        void TickTimers()
        {
            double now = Now; List<TaskCompletionSource<bool>> due = null;
            for (int i = 0; i < timers.Count; i++) if (timers[i].Key <= now) (due ??= new List<TaskCompletionSource<bool>>()).Add(timers[i].Value);
            if (due == null) return;
            timers.RemoveAll(x => x.Key <= now);
            foreach (var d in due) d.TrySetResult(true);
        }
        async void Guard(Task task)
        {
            try { await task; }
            catch (QuitException) { }
            catch (Exception e) { Debug.LogException(e); busy = false; }
        }

        /* ---------- 入力 ---------- */
        void Emit(string k)
        {
            if (logU != null) { LogKey(k); return; }   // 会話ログを ひらいている あいだは ログの 操作だけ
            if (k == "b" && B != null && autoBat) SetAuto(false);   // オート戦闘は B で とめる
            if (waiters.Count > 0) { var w = waiters[0]; if (w.accept == null || w.accept(k)) { waiters.RemoveAt(0); w.tcs.TrySetResult(k); } return; }
            if (mode == "map" && !busy && UI.Count == 0) MapKey(k);
        }
        public void Down(string k)
        {
            if (!alive || held.Contains(k)) return; held.Add(k); Emit(k);
            if (k == "up" || k == "down" || k == "left" || k == "right") { repKey = k; repAt = Now + 360; }
        }
        public void Up(string k) { held.Remove(k); if (repKey == k) repKey = null; }
        public void ReleaseAll() { held.Clear(); repKey = null; }

        /* ---------- データの計算 ---------- */
        static JV Find(JV list, string id) { if (string.IsNullOrEmpty(id)) return null; foreach (var x in list.Items) if (x["id"].S == id) return x; return null; }
        JV A(string id) => id != null && id.StartsWith("@") ? MonActor(id) : Find(P["actors"], id);
        // 仲間に なった モンスター: actor id '@<敵の id>' → 敵の つよさから つくる 仲間 (engine.js の monActor と おなじ)
        JV MonActor(string id)
        {
            var e = EN(id.Substring(1)); if (e == null) return null; string art = e["art"].S;
            var a = JV.Obj(); a["id"] = id; a["name"] = e["jn"].S != "" ? e["jn"].S : e["name"].S; a["mon"] = e;
            a["spr"] = e["jspr"].S != "" && e["jspr"].S != "none" ? e["jspr"].S : art.StartsWith("pc:") && G != null && G.PC(art.Substring(3)) != null ? art : ""; a["face"] = ""; a["lv"] = Math.Max(1, e["jlv"].I);
            foreach (var k in new[] { "hp", "mp", "atk", "def", "spd" }) a[k] = e[k].I; foreach (var k in new[] { "mat", "mdf" }) if (!GameData.NoV(e[k])) a[k] = e[k].I; a["g"] = e["g"].IsObj ? e["g"] : JV.Obj(); a["tac"] = e["jtac"].S;
            if (e["jsk"].IsArr && e["jsk"].Count > 0) { a["skills"] = e["jsk"]; return a; }
            var sk = JV.Arr(); foreach (var s in e["skills"].Items) { var o = JV.Obj(); o["s"] = s.S; o["lv"] = 1; sk.Add(o); } a["skills"] = sk; return a;
        }
        // 仲間を くわえる (いっぱいなら 酒場へ)
        // 「仲間に できる スイッチ」が OFF なら くわわらない / くわわったら「ON に する スイッチ」 (Web 版 canJoin / joinedSw)
        JV JoinData(string aid) => (aid != null && aid.StartsWith("@") ? EN(aid.Substring(1)) : Find(P["actors"], aid)) ?? JV.Obj();
        bool CanJoin(string aid) { var d = JoinData(aid); return !(d["jsw"].I > 0 && !st["sw"][d["jsw"].S].B); }
        async Task AddMember(string aid, int lv, string name)
        {
            if (!CanJoin(aid)) return;
            if (Party.Count < PMax || Res.Count < RMax) { var d = JoinData(aid); if (d["onsw"].I > 0) { st["sw"][d["onsw"].S] = true; Refresh(); } }
            if (Party.Count >= PMax)
            {
                if (Res.Count >= RMax) { await Message("なかまが いっぱいで くわわれなかった…"); return; }
                st["reserve"].Add(NewMember(aid, lv)); AU.SE("lvup"); await Message($"{name}が なかまに くわわった！\n(パーティが いっぱいなので 酒場に あずけた)"); return;
            }
            st["party"].Add(NewMember(aid, lv)); AU.SE("lvup"); await Message($"{name}が なかまに くわわった！");
        }
        JV EN(string id) => Find(P["enemies"], id);
        JV IT(string id) => Find(P["items"], id);
        JV SK(string id) => Find(P["skills"], id);
        List<JV> Party => st["party"].Items;
        // 酒場に あずけた なかま、パーティの 人数 (1〜6)、あずけられる 人数 (0〜99)  (data.js の RES / PMAX / RMAX と おなじ)
        List<JV> Res { get { if (!st["reserve"].IsArr) st["reserve"] = JV.Arr(); return st["reserve"].Items; } }
        int PMax => Math.Max(1, Math.Min(6, P["pmax"].I > 0 ? P["pmax"].I : 4));
        int RMax => P["rmax"].IsNull ? 99 : Math.Max(0, Math.Min(99, P["rmax"].I));
        int ExpFor(int lv, JV m) => GameData.ExpNeed(m != null ? A(m["a"].S) : null, lv);
        Stat StatOf(JV m)
        {
            var a = A(m["a"].S); int lv = m["lv"].I;
            if (a == null) return new Stat { name = "?", hp = 10, mp = 0, atk = 5, def = 5, spd = 5 };
            var st0 = new Stat
            {
                name = a["name"].S, spr = a["spr"].S, face = a["face"].S, mon = a["mon"].IsObj ? a["mon"] : null,
                hp = GameData.GrowVal(a, "hp", lv) + m["bn"]["hp"].I, mp = GameData.GrowVal(a, "mp", lv) + m["bn"]["mp"].I,
                atk = GameData.GrowVal(a, "atk", lv) + m["bn"]["atk"].I, def = GameData.GrowVal(a, "def", lv) + m["bn"]["def"].I, spd = GameData.GrowVal(a, "spd", lv) + m["bn"]["spd"].I,
                mat = GameData.GrowVal(a, "mat", lv) + m["bn"]["mat"].I, mdf = GameData.GrowVal(a, "mdf", lv) + m["bn"]["mdf"].I,
            };
            var cl = ClsOf(m); if (cl != null) { double r(string k) => cl["cm_" + k].D > 0 ? cl["cm_" + k].D / 100 : 1; st0.hp = (int)Round(st0.hp * r("hp")); st0.mp = (int)Round(st0.mp * r("mp")); st0.atk = (int)Round(st0.atk * r("atk")); st0.def = (int)Round(st0.def * r("def")); st0.spd = (int)Round(st0.spd * r("spd")); st0.mat = (int)Round(st0.mat * r("mat")); st0.mdf = (int)Round(st0.mdf * r("mdf")); }
            // 装備・パッシブ・特殊効果: ぶき = こうげき、よろい = ぼうぎょ、ほか = st の つよさ。p_xxx は どれでも のびる
            foreach (var g in TraitsOf(m))
            {
                string kd = g["kind"].S; int v = g["val"].I;
                if (kd == "weapon") st0.atk += v; else if (System.Array.IndexOf(GameData.DEF_TYPES, kd) >= 0 && g["st"].S == "") st0.def += v;
                else if (kd != "passive") switch (g["st"].S) { case "atk": st0.atk += v; break; case "def": st0.def += v; break; case "spd": st0.spd += v; break; case "mat": st0.mat += v; break; case "mdf": st0.mdf += v; break; case "hp": st0.hp += v; break; case "mp": st0.mp += v; break; }
                st0.hp += g["p_hp"].I; st0.mp += g["p_mp"].I; st0.atk += g["p_atk"].I; st0.def += g["p_def"].I; st0.spd += g["p_spd"].I; st0.mat += g["p_mat"].I; st0.mdf += g["p_mdf"].I;
            }
            { var sc = StcOf(m); if (sc != null) { int R(int v, string k) => sc["s_" + k].I > 0 && sc["s_" + k].I != 100 ? (int)Round(v * sc["s_" + k].I / 100.0) : v; st0.atk = R(st0.atk, "atk"); st0.def = R(st0.def, "def"); st0.spd = R(st0.spd, "spd"); } }
            if (IsBare(m)) { double bp = TraitsOf(m).Sum(t => t["bareA"].D); if (bp != 0) st0.atk = (int)Round(st0.atk * (1 + bp / 100)); }
            st0.hp = Math.Max(1, st0.hp); st0.mp = Math.Max(0, st0.mp); st0.atk = Math.Max(0, st0.atk); st0.def = Math.Max(0, st0.def); st0.spd = Math.Max(0, st0.spd); st0.mat = Math.Max(0, st0.mat); st0.mdf = Math.Max(0, st0.mdf);
            var aw = m["aw"]; if (aw.IsObj) { if (aw["name"].S != "") st0.name = aw["name"].S; if (aw["face"].S != "") st0.face = aw["face"].S; if (aw["spr"].S != "") st0.spr = aw["spr"].S; }   // 覚醒した すがた
            var fm = FormOf(m); if (fm != null) { if (fm.sk["tname"].S != "") st0.name = fm.sk["tname"].S; if (fm.sk["tface"].S != "") st0.face = fm.sk["tface"].S; if (fm.sk["tspr"].S != "" && fm.sk["tspr"].S != "none") st0.spr = fm.sk["tspr"].S; }   // 戦闘中の 変身
            return st0;
        }
        JV NewMember(string aid, int lv)
        {
            var a = A(aid); if (a == null) return null;
            var m = JV.Obj(); m["a"] = aid; m["cls"] = a["cls"].S; m["lv"] = lv > 0 ? lv : (int)a["lv"].Or(1); m["lv0"] = m["lv"].I; m["exp"] = 0; m["hp"] = 1; m["mp"] = 0; m["eq"] = JV.Arr(); m["tac"] = a["tac"].S != "" ? a["tac"].S : "manual"; if (a["wpn"].S != "" && IT(a["wpn"].S) != null) { m.Remove("eq"); m["wpn"] = a["wpn"].S; } // さいしょに もっている 武器
            m["exp"] = ExpFor(m["lv"].I, m); var s = StatOf(m); m["hp"] = s.hp; m["mp"] = s.mp; return m;
        }
        // 会話の顔: えらんだ顔 → 名前が おなじ 仲間の顔 → {主人公} なら 先頭の仲間 → 相手が イラストのキャラなら その顔
        Texture2D FaceOf(JV c, Ev e)
        {
            int ex = c["ex"].I; string face = c["face"].S;
            if (face == "-") return null; if (face != "") return G.Face(face, ex);
            string name = c["name"].S; if (name == "") return null;
            Texture2D Af(string f, string spr) => G.Face(f != "" ? f : (spr != null && spr.StartsWith("pc:") ? spr : ""), ex);
            if (name.Contains("{主人公}") && Party.Count > 0) { var s = StatOf(Party[0]); return Af(s.face ?? "", s.spr ?? ""); }
            var nm = Fill(name);
            foreach (var pm in Party.Concat(Res)) { var ps = StatOf(pm); if (ps.name == nm) return Af(ps.face ?? "", ps.spr ?? ""); }
            foreach (var a in P["actors"].Items) if (a["name"].S == nm) return Af(a["face"].S, a["spr"].S);
            var sp = e != null && e.pg != null ? e.pg["spr"].S : "";
            return sp.StartsWith("pc:") ? G.Face(sp, ex) : null;
        }
        string Leader() => Party.Count > 0 ? StatOf(Party[0]).name : "";
        JV V() { if (!st["v"].IsObj) st["v"] = JV.Obj(); return st["v"]; }
        static readonly Regex VAR_RE = new Regex(@"\{変数(\d+)\}");
        string Fill(string s)
        {
            s = VAR_RE.Replace(GameData.IconTok(s), m => V()[int.Parse(m.Groups[1].Value).ToString()].I.ToString());
            return s.Replace("{主人公}", Leader()).Replace("{お金}", st != null ? st["gold"].I.ToString() : "0");
        }

        /* ---------- マップ ---------- */
        string MapId => map["id"].S;
        // セルフスイッチ A〜D (A は むかしの ゲームと おなじ 名前で しまう)
        string SelfKey(Ev e, string k = "A") => MapId + ":" + e.ev["id"].S + (!string.IsNullOrEmpty(k) && k != "A" ? ":" + k : "");
        static bool CmpOk(int x, int y, string cmp) => cmp == "ne" ? x != y : cmp == "ge" ? x >= y : cmp == "le" ? x <= y : cmp == "gt" ? x > y : cmp == "lt" ? x < y : x == y;
        // 自律移動: mt が ないときは むかしの walk / chase を みる
        static string MtOf(JV pg) => !pg["mt"].IsNull ? pg["mt"].S : pg["chase"].B ? "chase" : pg["walk"].B ? "rand" : "";
        static readonly float[] SPDS = { 1.5f, 2.2f, 3, 4.2f, 5.6f }, FQ = { 2.2f, 1.5f, 1, 0.6f, 0.3f };
        static readonly Dictionary<string, float[]> TINTS = new Dictionary<string, float[]>
        {
            ["normal"] = new float[] { 0, 0, 0, 0 }, ["night"] = new float[] { 10, 20, 70, 0.45f }, ["evening"] = new float[] { 255, 120, 40, 0.25f },
            ["sepia"] = new float[] { 112, 66, 20, 0.32f }, ["dark"] = new float[] { 0, 0, 0, 0.6f }, ["red"] = new float[] { 160, 0, 0, 0.3f },
        };
        static int Lv5(JV v) => Math.Max(1, Math.Min(5, v.IsNull ? 3 : v.I)) - 1;
        int PageOf(Ev e)
        {
            var pages = e.ev["pages"];
            for (int i = pages.Count - 1; i >= 0; i--)
            {
                var c = pages[i]["cond"];
                if (c["sw"].B && !st["sw"][c["sw"].S].B) continue;
                if (c["sw2"].B && !st["sw"][c["sw2"].S].B) continue;
                if (c["swc"].Items.Any(q => q["n"].I > 0 && st["sw"][q["n"].S].B != !((!q["on"].IsNull && !q["on"].B)))) continue;
                if (c["vrc"].Items.Any(q => q["n"].I > 0 && !CmpOk(V()[q["n"].S].I, q["ref"].I > 0 ? V()[q["ref"].S].I : q["val"].I, q["cmp"].Or("ge")))) continue;
                if (c["self"].B && !st["self"][SelfKey(e, c["selfK"].S)].B) continue;
                if (c["item"].B && !(st["items"][c["item"].S].D > 0)) continue;
                if (c["v"].B && !CmpOk(V()[c["v"].S].I, c["vv"].I, c["vc"].Or("ge"))) continue;
                if (c["actor"].B && !Party.Any(m => m["a"].S == c["actor"].S)) continue;
                return i;
            }
            return -1;
        }
        void Refresh()
        {
            foreach (var e in evs)
            {
                int i = PageOf(e);
                if (i != e.pi) { e.pi = i; e.pg = i >= 0 ? e.ev["pages"][i] : null; e.dir = e.pg != null ? e.pg["dir"].I : 0; }
            }
        }
        static readonly string[] NOBLOCK = { "o:stairs_down", "o:stairs_up", "o:warp" };
        bool Blocks(Ev e)
        {
            if (e.pg == null || e.gone) return false; var sp = e.pg["spr"].S;
            return e.pg["pri"].Or("same") == "same" && sp != "" && sp != "none" && Array.IndexOf(NOBLOCK, sp) < 0 && !e.pg["through"].B;
        }
        List<Ev> EvAt(int x, int y) => evs.Where(e => e.pg != null && !e.gone && e.x == x && e.y == y).ToList();
        bool Pass(int x, int y, Mover me)
        {
            int w = map["w"].I, h = map["h"].I;
            if (x < 0 || y < 0 || x >= w || y >= h) return false;
            if (!G.tileInfo.TryGetValue(L0[y * w + x], out var a) || !a.pass) return false;
            int b = L1[y * w + x]; if (b != 0 && G.tileInfo.TryGetValue(b, out var bt) && !bt.pass) return false;
            if (evs.Any(e => e != me && Blocks(e) && e.x == x && e.y == y)) return false;
            if (me != null && pl.x == x && pl.y == y) return false;
            if (ShipAt(x, y) || AirAt(x, y)) return false;
            return true;
        }
        // 船 (engine.js と おなじ): st.ship = { map, x, y }、st.riding。水 (5, 6) の上だけ すすめる
        bool ShipOn => st["ship"].IsObj && st["ship"]["map"].S == map["id"].S;
        bool ShipAt(int x, int y) => !st["riding"].B && ShipOn && st["ship"]["x"].I == x && st["ship"]["y"].I == y;
        void SetShip(int x, int y) { var o = JV.Obj(); o["map"] = map["id"].S; o["x"] = x; o["y"] = y; st["ship"] = o; }
        // ひこうせん: st.air = { map, x, y }、st.flying。どこでも とべて、Aで おりる
        bool AirOn => st["air"].IsObj && st["air"]["map"].S == map["id"].S;
        bool AirAt(int x, int y) => !st["flying"].B && AirOn && st["air"]["x"].I == x && st["air"]["y"].I == y;
        void SetAir(int x, int y) { var o = JV.Obj(); o["map"] = map["id"].S; o["x"] = x; o["y"] = y; st["air"] = o; }
        bool IsWater(int x, int y)
        {
            int w = map["w"].I, h = map["h"].I; if (x < 0 || y < 0 || x >= w || y >= h) return false;
            int a = L0[y * w + x], b = L1[y * w + x];
            return (a == 5 || a == 6) && !(b != 0 && G.tileInfo.TryGetValue(b, out var bt) && !bt.pass) && !evs.Any(e => Blocks(e) && e.x == x && e.y == y);
        }
        // ミニマップ: 1マス 1ドットの 絵を つくって、まわりを 2ばいで 右上に かく
        Texture2D miniTex; JV miniFor;
        bool MiniOn() => P["mini"].B && !map["noMini"].B && !st["miniOff"].B && !UI.Any(u => !(u is MsgWin));
        void BuildMini()
        {
            int w = map["w"].I, h = map["h"].I; var px = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                {
                    int i = y * w + x, u = L1[i]; Color32 c;
                    if (u != 0 && G.tileInfo.TryGetValue(u, out var ti)) { c = G.TileAvg(u); if (!ti.pass) c = new Color32((byte)(c.r * 0.65), (byte)(c.g * 0.65), (byte)(c.b * 0.65), 255); }
                    else { int xx = x, yy = y; c = G.TileAvg(L0[i], GameData.Neighbors((X, Y) => L0[Y * w + X], w, h, xx, yy)); }
                    px[(h - 1 - y) * w + x] = c;
                }
            if (miniTex != null) Destroy(miniTex);
            miniTex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; miniTex.SetPixels32(px); miniTex.Apply(false); miniFor = map;
        }
        void DrawMini()
        {
            if (!ReferenceEquals(miniFor, map) || miniTex == null) BuildMini();
            int Z = 2, vw = 30, vh = 22, bw = vw * Z + 4, bh = vh * Z + 4; float x0 = W - bw - 4, y0 = 4; int mw = map["w"].I, mh = map["h"].I;
            int cxT = Math.Max(0, Math.Min(Math.Max(0, mw - vw), pl.x - vw / 2)), cyT = Math.Max(0, Math.Min(Math.Max(0, mh - vh), pl.y - vh / 2));
            Gfx.Rect(x0, y0, bw, bh, "#000000", 0.85f); Gfx.Rect(x0, y0, bw, 1, "#ffffff"); Gfx.Rect(x0, y0 + bh - 1, bw, 1, "#ffffff"); Gfx.Rect(x0, y0, 1, bh, "#ffffff"); Gfx.Rect(x0 + bw - 1, y0, 1, bh, "#ffffff");
            int sw = Math.Min(vw, mw), sh = Math.Min(vh, mh); float ox = x0 + 2 + (vw - sw) * Z / 2f, oy = y0 + 2 + (vh - sh) * Z / 2f;
            Gfx.Img(miniTex, cxT, cyT, sw, sh, ox, oy, sw * Z, sh * Z, 0.9f, false);
            bool InV(int x, int y) => x >= cxT && y >= cyT && x < cxT + sw && y < cyT + sh;
            foreach (var e in evs) { if (e.pg == null || e.gone) continue; var sp = e.pg["spr"].S; if (sp == "" || sp == "none" || sp.StartsWith("o:") || !InV(e.x, e.y)) continue; Gfx.Rect(ox + (e.x - cxT) * Z, oy + (e.y - cyT) * Z, Z, Z, e.ev["id"].S.StartsWith("sym") ? "#ff5a5a" : "#ffe680"); }
            if (ShipOn && !st["riding"].B && InV(st["ship"]["x"].I, st["ship"]["y"].I)) Gfx.Rect(ox + (st["ship"]["x"].I - cxT) * Z, oy + (st["ship"]["y"].I - cyT) * Z, Z, Z, "#8ad0ff");
            if (AirOn && !st["flying"].B && InV(st["air"]["x"].I, st["air"]["y"].I)) Gfx.Rect(ox + (st["air"]["x"].I - cxT) * Z, oy + (st["air"]["y"].I - cyT) * Z, Z, Z, "#ff9ad0");
            Gfx.Rect(ox + (pl.x - cxT) * Z - 1, oy + (pl.y - cyT) * Z - 1, Z + 2, Z + 2, Mathf.FloorToInt(t * 3) % 2 == 1 ? "#ff3a3a" : "#ffffff");
        }
        void LoadMap(string id, int x, int y, int? dir)
        {
            map = Find(P["maps"], id) ?? P["maps"][0];
            st["map"] = map["id"]; st["x"] = x; st["y"] = y; if (dir != null) st["dir"] = dir.Value;
            pl = new Pl { x = x, y = y, dir = st["dir"].I };
            L0 = map["L0"].Items.Select(v => v.I).ToArray(); L1 = map["L1"].Items.Select(v => v.I).ToArray();
            mapTok++; evs = map["events"].Items.Concat(map["mevs"].Items).Select(ev => new Ev { ev = ev, x = ev["mev"].B ? -99 : ev["x"].I, y = ev["mev"].B ? -99 : ev["y"].I, wt = (float)Rnd(1, 3) }).ToList();
            foreach (var e in evs) { if (e.ev["ship"].B) { if (!st["ship"].IsObj) SetShip(e.x, e.y); e.gone = true; } if (e.ev["air"].B) { if (!st["air"].IsObj) SetAir(e.x, e.y); e.gone = true; } }
            if (st["riding"].B) SetShip(x, y);
            if (st["flying"].B) SetAir(x, y);
            SpawnSym(x, y); SpawnWanted(x, y);
            Refresh(); ranAuto.Clear(); AU.BGM(map["bgm"].Or("none"));
        }
        // 見える敵: マップの「出てくる敵」から えらんで マップの 上を 歩かせる (ぶつかると 戦闘、たおすと きえる)
        string nextPre;
        string SymSpr(JV e0) { if (e0 == null) return "en:"; var art = e0["art"].S; var k = art.StartsWith("pc:") ? art.Substring(3) : ""; return k != "" && G.PC(k) != null ? "pc:" + k : "en:" + e0["id"].S; }
        // 敵の 出かた: エリア (マップの 中の 四角)・グループ (出やすさ つき)・スイッチの 条件 (engine.js と おなじ)
        JV EncSrc() { var en = map["enc"]; JV a = null; foreach (var q in en["areas"].Items) if (q["w"].I > 0 && q["h"].I > 0 && pl.x >= q["x"].I && pl.y >= q["y"].I && pl.x < q["x"].I + q["w"].I && pl.y < q["y"].I + q["h"].I) a = q; return a ?? en; }
        bool EncOk(JV q) => (q["sw"].I <= 0 || st["sw"][q["sw"].I.ToString()].B) && !(q["nsw"].I > 0 && st["sw"][q["nsw"].I.ToString()].B);
        static bool EncHas(JV q) => q["groups"].Items.Any(g => g["en"].Count > 0) || q["list"].Count > 0;
        List<string> EncPick(JV q, int n)
        {
            var G = q["groups"].Items.Where(g => g["en"].Count > 0).ToList(); int W0(JV g) => g["w"].I > 0 ? g["w"].I : 3;
            if (G.Count > 0) { double r = Rand() * G.Sum(W0); foreach (var g in G) { r -= W0(g); if (r < 0) return g["en"].Items.Select(x => x.S).ToList(); } return G[0]["en"].Items.Select(x => x.S).ToList(); }
            var L = q["list"]; if (L.Count == 0) return null; return Enumerable.Range(0, n).Select(_ => L[(int)Math.Floor(Rand() * L.Count)].S).ToList();
        }
        void SpawnSym(int x, int y)
        {
            var en = map["enc"]; if (!en["sym"].B || en["rate"].I <= 0 || !EncHas(en) || !EncOk(en)) return;
            int N = Math.Max(1, Math.Min(10, en["symN"].I > 0 ? en["symN"].I : 4)), w = map["w"].I, h = map["h"].I;
            for (int i = 0, tries = 0; i < N && tries < 400; tries++)
            {
                int sx = (int)Math.Floor(Rand() * w), sy = (int)Math.Floor(Rand() * h);
                if (Math.Abs(sx - x) + Math.Abs(sy - y) < 6 || !Pass(sx, sy, null) || evs.Any(e => e.x == sx && e.y == sy)) continue;
                var ids = EncPick(en, 1 + (int)Math.Floor(Rand() * 3)); if (ids == null) return;
                string js = "{\"id\":\"sym" + i + "\",\"x\":" + sx + ",\"y\":" + sy + ",\"pages\":[{\"cond\":{},\"spr\":\"" + SymSpr(EN(ids[0])) + "\",\"trig\":\"evtouch\",\"mt\":\"chase\",\"walk\":true,\"spd\":3,\"freq\":3,\"step\":true,\"cmds\":[{\"c\":\"battle\",\"sym\":true,\"en\":[" + string.Join(",", ids.Select(q => "\"" + q + "\"")) + "]},{\"c\":\"erase\"}]}]}";
                evs.Add(new Ev { ev = JV.Parse(js), x = sx, y = sy, wt = (float)Rnd(1, 3) }); i++;
            }
        }
        // 手配の 敵: マップに 見える すがたで うろうろ する (さわると 戦闘)
        void SpawnWanted(int x, int y)
        {
            int w = map["w"].I, h = map["h"].I;
            foreach (var r in WantedHere().Where(r => r["wsym"].B))
            {
                if (r["wmap"].S == "" && map["enc"]["rate"].I <= 0) continue; if (evs.Any(e => e.ev["wq"].S == r["id"].S && !e.gone)) continue;
                for (int t = 0; t < 400; t++)
                {
                    int sx = (int)Math.Floor(Rand() * w), sy = (int)Math.Floor(Rand() * h);
                    if (Math.Abs(sx - x) + Math.Abs(sy - y) < 5 || !Pass(sx, sy, null) || evs.Any(e => e.x == sx && e.y == sy)) continue;
                    var ev = JV.Parse("{\"id\":\"wq" + r["id"].S + "\",\"wq\":\"" + r["id"].S + "\",\"x\":" + sx + ",\"y\":" + sy + ",\"pages\":[{\"cond\":{},\"spr\":\"" + SymSpr(EN(r["en"].S)) + "\",\"trig\":\"evtouch\",\"mt\":\"random\",\"walk\":true,\"spd\":2,\"freq\":3,\"step\":true,\"cmds\":[{\"c\":\"wantedB\",\"id\":\"" + r["id"].S + "\"}]}]}");
                    evs.Add(new Ev { ev = ev, x = sx, y = sy, wt = (float)Rnd(1, 3) }); break;
                }
            }
        }
        async Task FadeTo(float v, double ms = 260)
        {
            if (SIM) { fadeA = v; return; }
            float s = fadeA; double t0 = Now;
            for (;;) { float k = (float)Math.Min(1, (Now - t0) / ms); fadeA = s + (v - s) * k; if (k >= 1) break; await Sleep(16); }
        }
        async Task Transfer(string id, int x, int y, int dir) { AU.SE("door"); await FadeTo(1); LoadMap(id, x, y, dir); if (P["autoSave"].B) AutoSave(); await Sleep(80); await FadeTo(0); }
        void MapKey(string k)
        {
            if (k == "a" && st["flying"].B)
            {
                int w = map["w"].I, i = pl.y * w + pl.x; bool ok = G.tileInfo.TryGetValue(L0[i], out var ta) && ta.pass && !(L1[i] != 0 && G.tileInfo.TryGetValue(L1[i], out var tb) && !tb.pass) && !evs.Any(e => Blocks(e) && e.x == pl.x && e.y == pl.y);
                if (ok) { st["flying"] = false; SetAir(pl.x, pl.y); AU.SE("door"); } else AU.SE("buzz"); return;
            }
            if (k == "a")
            {
                int fx = pl.x + DX[pl.dir], fy = pl.y + DY[pl.dir];
                var e = EvAt(fx, fy).FirstOrDefault(x => x.pg["trig"].S == "talk") ?? EvAt(pl.x, pl.y).FirstOrDefault(x => x.pg["trig"].S == "talk");
                if (e != null) RunEv(e, true);
            }
            if (k == "b") Guard(Menu());
        }
        void TryMove(int d)
        {
            pl.dir = d; st["dir"] = d; int nx = pl.x + DX[d], ny = pl.y + DY[d];
            var bump = EvAt(nx, ny).FirstOrDefault(e => Blocks(e) && IsTouch(e)); if (bump != null) { if (bump.dir == d && MtOf(bump.pg) != "") nextPre = "p"; RunEv(bump); return; }
            if (st["flying"].B) { if (nx >= 0 && ny >= 0 && nx < map["w"].I && ny < map["h"].I) { pl.x = nx; pl.y = ny; pl.moving = true; pl.mv = 0; SetAir(nx, ny); } return; }
            if (st["riding"].B)
            {
                if (IsWater(nx, ny)) { pl.x = nx; pl.y = ny; pl.moving = true; pl.mv = 0; SetShip(nx, ny); }
                else if (Pass(nx, ny, null)) { st["riding"] = false; SetShip(pl.x, pl.y); AU.SE("door"); pl.x = nx; pl.y = ny; pl.moving = true; pl.mv = 0; }
                return;
            }
            if (AirAt(nx, ny)) { st["flying"] = true; AU.SE("door"); pl.x = nx; pl.y = ny; pl.moving = true; pl.mv = 0; return; }
            if (ShipAt(nx, ny)) { st["riding"] = true; AU.SE("door"); pl.x = nx; pl.y = ny; pl.moving = true; pl.mv = 0; return; }
            if (!dbgThru && !Pass(nx, ny, null)) return;
            if (dbgThru && (nx < 0 || ny < 0 || nx >= map["w"].I || ny >= map["h"].I)) return;
            pl.x = nx; pl.y = ny; pl.moving = true; pl.mv = 0;
        }
        static bool IsTouch(Ev e) { var t = e.pg["trig"].S; return t == "touch" || t == "evtouch"; }
        // 並列処理: ページが かわるか マップを でるまで くりかえす (プレイヤーは うごける)
        void ParaCheck()
        {
            foreach (var e in evs)
            {
                if (e.pg == null || e.gone || e.pg["trig"].S != "para" || e.paraRun) continue;
                e.paraRun = true; Guard(ParaJob(e, mapTok, e.pg));
            }
        }
        async Task ParaJob(Ev e, int tok, JV pg)
        {
            try
            {
                while (alive && tok == mapTok && ReferenceEquals(e.pg, pg) && !e.gone)
                {
                    if (mode == "map") { var r = await Run(pg["cmds"], e); if (r == "stop") break; }
                    await Sleep(16);
                }
            }
            finally { e.paraRun = false; }
        }
        static readonly double[] ENC = { 0, 1 / 42.0, 1 / 26.0, 1 / 15.0 };
        void Arrive()
        {
            st["x"] = pl.x; st["y"] = pl.y; st["steps"] = st["steps"].I + 1;
            if (st["flying"].B) return;
            var e = EvAt(pl.x, pl.y).FirstOrDefault(x => IsTouch(x) && !Blocks(x)); if (e != null) { RunEv(e); return; }
            if (st["riding"].B) return;
            var en = map["enc"]; var q = EncSrc(); int rate = Math.Min(3, q["rate"].I);
            var WT = dbgNoEnc ? new List<JV>() : WantedHere().Where(r => !r["wsym"].B).ToList(); bool norm = !dbgNoEnc && rate > 0 && !(ReferenceEquals(q, en) && en["sym"].B) && EncOk(en) && EncOk(q) && EncHas(q);
            if (!norm && WT.Any(r => r["wmap"].S != "") && Rand() < 1 / 30.0) { Guard(WantedJob(WT.First(r => r["wmap"].S != ""))); return; }
            if (norm && Rand() < ENC[rate])
            {
                var wr = WT.FirstOrDefault(r => Rand() * 100 < (r["wp"].I > 0 ? r["wp"].I : 25)); if (wr != null) { Guard(WantedJob(wr)); return; }
                var ids = EncPick(q, 1 + (int)Math.Floor(Rand() * Math.Min(3, 1 + st["steps"].I % 3)));
                if (ids != null && ids.Count > 0) Guard(EncounterJob(ids));
            }
        }
        async Task EncounterJob(List<string> ids)
        {
            busy = true; var r = await Battle(ids, new BO { esc = true, bg = map["bbg"].S }); busy = false;
            if (r == "lose") await GameOver();
        }
        void RunEv(Ev e, bool talk = false) => Guard(RunEvJob(e, talk));
        async Task RunEvJob(Ev e, bool talk)
        {
            busy = true; int od = e.dir; var sp = e.pg["spr"].S;
            if (talk && (sp.StartsWith("c:") || sp.StartsWith("pc:") || sp.StartsWith("img:")) && !e.pg["fix"].B) e.dir = new[] { 3, 2, 1, 0 }[pl.dir];
            var r = await Run(e.pg["cmds"], e); nextPre = null; busy = false; if (r == "stop") return;
            if (e.pg != null && !e.pg["fix"].B && talk) e.dir = od; Refresh(); AutoCheck();
        }
        void AutoCheck()
        {
            if (busy || mode != "map") return;
            var e = evs.FirstOrDefault(x => x.pg != null && x.pg["trig"].S == "auto" && !x.gone && !ranAuto.Contains(x.ev["id"].S + ":" + x.pi));
            if (e != null) { ranAuto.Add(e.ev["id"].S + ":" + e.pi); RunEv(e); }
        }

        /* ---------- イベントの動き ---------- */
        async Task<string> Run(JV cmds, Ev e)
        {
            var L = cmds.Items.ToList(); int jumps = 0;
            for (int i = 0; i < L.Count; i++)
            {
                var r = await Exec(L[i], e);
                if (r != null && r.StartsWith("jump:"))
                {
                    string nm = r.Substring(5); int j = L.FindIndex(x => x["c"].S == "label" && x["name"].S == nm);
                    if (j < 0) return r; i = j; if (++jumps % 100 == 0) await Sleep(16); continue;
                }
                if (r == "stop" || r == "break" || r == "exit") return r;
            }
            return null;
        }
        // 移動ルートの 1歩
        async Task DoStep(Mover o, string s, bool skip)
        {
            bool isP = o == pl;
            void SetDir(int d) { o.dir = d; if (isP) st["dir"] = d; }
            if (s == "W") { await Sleep(400); return; }
            if (s.Length == 1 && "dlru".IndexOf(s[0]) >= 0) { SetDir("dlru".IndexOf(s[0])); await Sleep(120); return; }
            if (s == "T")
            {
                if (isP) return; int dx = pl.x - o.x, dy = pl.y - o.y;
                SetDir(Math.Abs(dx) > Math.Abs(dy) ? (dx < 0 ? 1 : 2) : (dy < 0 ? 3 : 0)); await Sleep(120); return;
            }
            int dd = s == "F" ? o.dir : s.Length == 1 ? "DLRU".IndexOf(s[0]) : -1; if (dd < 0) return; SetDir(dd);
            int nx = o.x + DX[dd], ny = o.y + DY[dd];
            for (int tries = 0; ; tries++)
            {
                bool ok = isP ? Pass(nx, ny, null) : Pass(nx, ny, o) && !(pl.x == nx && pl.y == ny);
                if (ok) break; if (skip || tries > 120) return; await Sleep(50);
            }
            o.x = nx; o.y = ny; o.moving = true; o.mv = 0; if (isP) pl.noArr = true;
            while (o.moving && alive) await Sleep(16);
        }
        async Task RouteJob(Mover tg, JV steps, bool skip) { foreach (var s in steps.Items.ToList()) await DoStep(tg, s.S, skip); }

        async Task<string> Exec(JV c, Ev e)
        {
            switch (c["c"].S)
            {
                case "var":
                    {
                        var v = V(); int n = c["n"].I; if (n == 0) return null; int a = c["a"].I, b = c["b"].I; string src = c["src"].Or("num");
                        int x = src == "rand" ? (int)Math.Floor(Rnd(Math.Min(a, b), Math.Max(a, b) + 1)) : src == "var" ? v[c["vn"].S].I : src == "gold" ? st["gold"].I
                            : src == "item" ? st["items"][c["id"].S].I : src == "steps" ? st["steps"].I : src == "lv" ? (Party.Count > 0 ? Party[0]["lv"].I : 0) : src == "party" ? Party.Count
                            : src == "px" ? pl.x : src == "py" ? pl.y : src == "timer" ? (st["timer"].IsObj ? (int)Math.Ceiling(st["timer"]["t"].D) : 0) : a;
                        int o = v[n.ToString()].I; string op = c["op"].Or("set");
                        v[n.ToString()] = op == "add" ? o + x : op == "sub" ? o - x : op == "mul" ? o * x : op == "div" ? (x != 0 ? o / x : o) : op == "mod" ? (x != 0 ? o % x : o) : x;
                        Refresh(); return null;
                    }
                case "loop":
                    for (int i = 0; alive; i++)
                    {
                        var r = await Run(c["br"][0], e); if (r == "break") return null; if (r != null) return r;
                        if (i > 200) await Sleep(16); else await Task.Yield();
                    }
                    return null;
                case "break": return "break";
                case "label": case "memo": return null;
                case "jump": return "jump:" + c["name"].S;
                case "num": { int v = await NumInput(Math.Max(1, Math.Min(6, c["d"].IsNull ? 2 : c["d"].I))); if (c["n"].I > 0) V()[c["n"].S] = v; Refresh(); return null; }
                case "hp":
                    {
                        var L = c["a"].B ? Party.Where(m => m["a"].S == c["a"].S).ToList() : Party.ToList(); string k = c["k"].S == "mp" ? "mp" : "hp"; int n = c["n"].I;
                        foreach (var m in L) { var s = StatOf(m); int mx = k == "hp" ? s.hp : s.mp; m[k] = Math.Max(k == "hp" && !c["kill"].B && m["hp"].I > 0 ? 1 : 0, Math.Min(mx, m[k].I + n)); }
                        if (n > 0) { AU.SE("heal"); flashA = 0.3f; } else if (n < 0) { AU.SE("hit"); shakeT = 0.25f; }
                        if (Party.Count > 0 && Party.All(m => m["hp"].I <= 0)) { await GameOver(); return "stop"; }
                        return null;
                    }
                case "stat":
                    {
                        var L = c["a"].B ? Party.Where(m => m["a"].S == c["a"].S).ToList() : Party.ToList(); string k = c["k"].Or("atk"); int n = c["n"].I;
                        var NM = new Dictionary<string, string> { ["hp"] = "さいだい" + TM("hp"), ["mp"] = "さいだい" + TM("mp"), ["atk"] = TM("atk"), ["def"] = TM("def"), ["spd"] = TM("spd"), ["mat"] = TM("mat"), ["mdf"] = TM("mdf") };
                        foreach (var m in L)
                        {
                            if (!m["bn"].IsObj) m["bn"] = JV.Obj();
                            var a = StatOf(m); m["bn"][k] = m["bn"][k].I + n; var b = StatOf(m);
                            if (k == "hp") m["hp"] = Math.Max(m["hp"].I > 0 ? 1 : 0, Math.Min(b.hp, m["hp"].I + b.hp - a.hp));
                            if (k == "mp") m["mp"] = Math.Max(0, Math.Min(b.mp, m["mp"].I + b.mp - a.mp));
                            if (c["show"].NotFalse && n != 0) { AU.SE(n > 0 ? "lvup" : "buzz"); await Message($"{b.name}の {(NM.TryGetValue(k, out var nm) ? nm : k)}が {Math.Abs(n)} {(n > 0 ? "あがった！" : "さがった…")}"); }
                        }
                        return null;
                    }
                case "anim":
                    {
                        string who = c["who"].S;
                        Mover tg = who == "player" ? pl : who.StartsWith("ev:") ? (Mover)evs.FirstOrDefault(x => x.ev["id"].S == who.Substring(3)) : e;
                        if (tg == null || c["fx"].S == "") return null;
                        mapFx.Add(new MapFx { tg = tg, im = G.PC("fx_" + FxFile(c["fx"].S)), t0 = Now, sz = c["big"].B ? 64 : 40 });
                        if (c["snd"].NotFalse) AU.SE(FxSE(c["fx"].S));
                        if (c["wait"].NotFalse) await Sleep(900);
                        return null;
                    }
                case "evpos":
                    {
                        string who = c["who"].S;
                        Mover tg = who == "player" ? pl : who.StartsWith("ev:") ? (Mover)evs.FirstOrDefault(x => x.ev["id"].S == who.Substring(3)) : e;
                        if (tg == null) return null;
                        int x = c["x"].I, y = c["y"].I; if (c["how"].S == "front") { x = pl.x + DX[pl.dir]; y = pl.y + DY[pl.dir]; }
                        if (x < 0 || y < 0 || x >= map["w"].I || y >= map["h"].I) return null;
                        tg.x = x; tg.y = y; tg.moving = false; tg.mv = 0; if (tg == pl) { st["x"] = x; st["y"] = y; }
                        if (!c["dir"].IsNull && c["dir"].S != "") { tg.dir = c["dir"].I; if (tg == pl) st["dir"] = tg.dir; }
                        return null;
                    }
                case "tint": st["tint"] = c["k"].Or("normal"); return null;
                case "weather": st["weather"] = c["k"].Or("none"); return null;
                case "quest":
                    {
                        string n = c["name"].S.Trim(); if (n == "") return null;
                        if (!st["quests"].IsArr) st["quests"] = JV.Arr(); var Q = st["quests"];
                        var q = Q.Items.FirstOrDefault(x => x["n"].S == n); string op = c["op"].Or("add"); bool show = c["show"].NotFalse;
                        if (op == "del") { var nq = JV.Arr(); foreach (var x in Q.Items) if (x["n"].S != n) nq.Add(x); st["quests"] = nq; return null; }
                        if (op == "done")
                        {
                            if (q != null && q["done"].B) return null;
                            if (q == null) { q = JV.Obj(); q["n"] = n; q["d"] = ""; Q.Add(q); }
                            q["done"] = true; if (show) { AU.SE("lvup"); await Message($"🎉 クエスト「{n}」 たっせい！"); } return null;
                        }
                        if (q != null) return null;
                        q = JV.Obj(); q["n"] = n; q["d"] = c["desc"].S; q["done"] = false; if (c["navi"].B && c["map"].S != "") { var to = JV.Obj(); to["map"] = c["map"].S; to["x"] = c["x"].I; to["y"] = c["y"].I; q["to"] = to; if (st["navi"].S == "") st["navi"] = n; } Q.Add(q);
                        if (show) { AU.SE("item"); await Message($"📜 クエスト「{n}」を うけた！"); }
                        return null;
                    }
                case "board":
                    {
                        var L = P["reqs"].Items.Where(r => c["rs"].Count == 0 || c["rs"].Items.Any(x => x.S == r["id"].S)).ToList();
                        if (L.Count == 0) { await Message("いまは 依頼が ない。"); return null; }
                        if (!st["reqs"].IsObj) st["reqs"] = JV.Obj(); var R = st["reqs"]; string ttl = c["title"].S != "" ? c["title"].S : "依頼の けいじばん";
                        for (;;)
                        {
                            int i = await Choose(L.Select(r => { string s0 = ReqSt(r); return new CI { t = (s0 == "ready" ? "❗ " : s0 == "on" ? "・" : s0 == "done" ? "✓ " : "　") + (IsWanted(r) ? "🎯" : "") + r["name"].S, r = s0 == "ready" ? "ほうこく" : s0 == "on" ? ReqProg(r) : s0 == "done" ? "おわり" : IsWanted(r) ? $"{r["gold"].I}{GN()}" : "", h = r["desc"].S != "" ? r["desc"].S : ReqGoal(r) }; }).ToList(), new CO { x = 12, y = 30, w = 216, title = ttl, rows = 6, help = true });
                            if (i < 0) return null;
                            var r1 = L[i]; string s = ReqSt(r1), id = r1["id"].S;
                            if (s == "done") { await Message($"「{r1["name"].S}」は もう おわった 依頼だ。"); continue; }
                            if (s == "on") { await Message($"「{r1["name"].S}」\n{ReqGoal(r1)}  (いま {ReqProg(r1)})"); continue; }
                            if (s == "new")
                            {
                                var pu = IsWanted(r1) ? Poster(r1) : null; if (pu != null) UI.Add(pu);
                                bool yes = await AskYN(pu != null ? $"「{r1["name"].S}」\n{(r1["desc"].S != "" ? r1["desc"].S : ReqGoal(r1))}\nこの 手配書を うけますか？" : $"「{r1["name"].S}」\n{ReqGoal(r1)}\nごほうび: {ReqRw(r1)}");
                                if (pu != null) RmUI(pu); if (!yes) continue;
                                int c0 = R[id].IsObj ? R[id]["c"].I : 0; var o = JV.Obj(); o["s"] = "on"; o["k0"] = st["book"][r1["en"].S].I; o["c"] = c0; R[id] = o;
                                if (!st["quests"].IsArr) st["quests"] = JV.Arr(); var q = st["quests"].Items.FirstOrDefault(x => x["n"].S == r1["name"].S);
                                if (q != null) { q["done"] = false; q["rq"] = id; } else { q = JV.Obj(); q["n"] = r1["name"].S; q["d"] = (r1["desc"].S != "" ? r1["desc"].S + "\n" : "") + ReqGoal(r1); q["done"] = false; q["rq"] = id; st["quests"].Add(q); }
                                if (e != null && map != null) { var fr = JV.Obj(); fr["map"] = map["id"].S; fr["x"] = e.x; fr["y"] = e.y; q["from"] = fr; }
                                AU.SE("item"); await Message($"📜 依頼「{r1["name"].S}」を うけた！"); if (r1["wsym"].B) { SpawnWanted(pl.x, pl.y); Refresh(); } continue;
                            }
                            if (r1["c"].S == "item" && r1["take"].NotFalse) st["items"][r1["it"].S] = Math.Max(0, st["items"][r1["it"].S].I - Math.Max(1, r1["n"].I));
                            R[id]["s"] = "done"; R[id]["c"] = R[id]["c"].I + 1;
                            if (st["quests"].IsArr) { var q2 = st["quests"].Items.FirstOrDefault(x => x["n"].S == r1["name"].S); if (q2 != null) q2["done"] = true; }
                            await ReqGive(r1);
                        }
                    }
                case "timer":
                    if (c["k"].S == "stop") st["timer"] = JV.Null;
                    else { var tm = JV.Obj(); tm["t"] = Math.Max(1, c["t"].I); tm["sw"] = c["sw"].I; st["timer"] = tm; }
                    return null;
                case "exit": return "exit";
                case "common":
                    {
                        var ce = Find(P["commons"], c["id"].S); if (ce == null || depth > 20) return null; depth++;
                        try { var r = await Run(ce["cmds"], e); if (r == "stop") return "stop"; } finally { depth--; }
                        return null;
                    }
                case "fade": await FadeTo(c["k"].S == "in" ? 0 : 1, 500); return null;
                case "pic":
                    {
                        if (c["k"].S == "hide") { var p0 = pic; if (p0 == null) return null; for (float a = 1; a >= 0; a -= 0.1f) { p0.a = a; await Sleep(16); } pic = null; return null; }
                        var im = G.Image(c["img"].S); if (im == null) return null; var p = new Pic { im = im, a = 0 }; pic = p;
                        for (float a = 0; a <= 1.001f; a += 0.1f) { p.a = a; await Sleep(16); }
                        return null;
                    }
                case "route":
                    {
                        string who = c["who"].S;
                        Mover tg = who == "player" ? pl : who.StartsWith("ev:") ? (Mover)evs.FirstOrDefault(x => x.ev["id"].S == who.Substring(3)) : e;
                        if (tg == null) return null;
                        var job = RouteJob(tg, c["steps"], c["skip"].NotFalse);
                        if (c["wait"].NotFalse) await job; else Guard(job);
                        return null;
                    }
                case "lv":
                    {
                        var L = c["a"].B ? Party.Where(m => m["a"].S == c["a"].S).ToList() : Party.ToList();
                        foreach (var m in L)
                        {
                            var a = StatOf(m);
                            for (int i = 0; i < c["n"].Or(1) && m["lv"].I < 99; i++) { m["lv"] = m["lv"].I + 1; m["exp"] = Math.Max(m["exp"].I, ExpFor(m["lv"].I, m)); }
                            var b = StatOf(m); m["hp"] = m["hp"].I + b.hp - a.hp; m["mp"] = m["mp"].I + b.mp - a.mp;
                            AU.SE("lvup"); await Message($"{b.name}は {TM("lv")}{m["lv"].I}に あがった！");
                        }
                        return null;
                    }
                case "msg":
                    {
                        var f = FaceOf(c, e); string em = "";
                        if (c["ex"].I > 0) { var c0 = c.Clone(); c0["ex"] = 0; if (f == null || f == FaceOf(c0, e)) em = EXM[Math.Min(EXM.Length - 1, c["ex"].I)]; }
                        await Message(Fill(c["text"].S), c["name"].B ? Fill(c["name"].S) : "", f, em); return null;
                    }
                case "choice":
                    {
                        var w = c["q"].B ? ShowMsg(Fill(c["q"].S), c["name"].S, true, null) : null;
                        var opts = c["opts"].IsArr ? c["opts"].Items.Select(x => x.S).ToList() : new List<string> { "はい", "いいえ" };
                        int i = await Choose(opts.Select(x => new CI { t = Fill(x) }).ToList(), new CO { cancel = false, x = W - 8, alignR = true, y = H - 60, up = true });
                        if (w != null) RmUI(w);
                        return await Run(c["br"][i], e);
                    }
                case "item":
                    {
                        var it = IT(c["id"].S); if (it == null) return null; int n = (int)c["n"].Or(1);
                        st["items"][c["id"].S] = Math.Max(0, st["items"][c["id"].S].I + n);
                        if (n > 0 && c["show"].NotFalse) { AU.SE("item"); await Message($"{it["name"].S}を {(n > 1 ? n + "こ " : "")}てにいれた！"); }
                        return null;
                    }
                case "gold":
                    {
                        int n = c["n"].I; st["gold"] = Math.Max(0, st["gold"].I + n);
                        if (n > 0 && c["show"].NotFalse) { AU.SE("item"); await Message($"{n}{GN()}を てにいれた！"); }
                        return null;
                    }
                case "move": await Transfer(c["map"].S, c["x"].I, c["y"].I, !c["dir"].IsNull && c["dir"].S != "" ? c["dir"].I : pl.dir); return null;
                case "battle":
                    {
                        var r = await Battle(c["en"].Items.Select(x => x.S).ToList(), new BO { noRetry = c["cont"].B, esc = c["sym"].B || !c["noEsc"].B, boss = c["boss"].B, noJoin = c["noJoin"].B, bg = c["bg"].Or(map["bbg"].S), bgm = c["bgm"].S, lv = c["lv"].I, fixedLv = !c["sym"].B });
                        if (r == "lose")
                        {
                            if (c["cont"].B) { foreach (var m in Party) m["hp"] = Math.Max(1, m["hp"].I); return null; }
                            await GameOver(); return "stop";
                        }
                        return null;
                    }
                case "shop": await Shop(c["items"].Items.Select(x => x.S).ToList()); return null;
                case "inn": await Inn(c["price"].I); return null;
                case "sw": st["sw"][c["n"].S] = c["on"].B; Refresh(); return null;
                case "self": if (e != null) st["self"][SelfKey(e, c["k"].S)] = c["on"].B; Refresh(); return null;
                case "join":
                    {
                        var aid = c["a"].S; var a = A(aid); if (a == null) return null; bool mon = aid.StartsWith("@");
                        int n = Party.Count(m => m["a"].S == aid) + Res.Count(m => m["a"].S == aid);
                        if (mon ? n >= Math.Max(1, a["mon"]["jmax"].I) : n > 0) return null;
                        await AddMember(aid, c["lv"].I > 0 ? c["lv"].I : mon ? a["lv"].I : 0, a["name"].S); return null;
                    }
                case "craft": await Craft(c["ids"]); return null;
                case "mini": st["miniOff"] = !c["on"].B; return null;
                case "cook": await Craft(c["ids"], c); return null;
                case "fish": await Fish(c); return null;
                case "hilo": await HiLo(c); return null;
                case "arena": await Arena(c); return null;
                case "warpreg":
                    {
                        if (!st["warps"].IsArr) st["warps"] = JV.Arr(); string n = c["n"].S != "" ? c["n"].S : map["name"].S; var o = JV.Obj(); o["n"] = n; o["map"] = map["id"].S; o["x"] = st["x"].I; o["y"] = st["y"].I;
                        int wi = st["warps"].Items.FindIndex(w => w["n"].S == n); if (wi >= 0) st["warps"][wi] = o; else st["warps"].Add(o); return null;
                    }
                case "warp": await WarpMenu(); warpFlag = false; return null;
                case "awake":
                    {
                        var inP = new HashSet<JV>(Party);
                        foreach (var m in Party.Concat(Res).Where(m => c["a"].S == "" || m["a"].S == c["a"].S).ToList())
                        {
                            var b0 = StatOf(m);
                            if (c["undo"].B) m.Remove("aw");
                            else
                            {
                                if (!m["aw"].IsObj) m["aw"] = JV.Obj(); var aw = m["aw"];
                                if (c["name"].S != "") aw["name"] = c["name"].S; if (c["face"].S != "") aw["face"] = c["face"].S; if (c["spr"].S != "" && c["spr"].S != "none") aw["spr"] = c["spr"].S;
                                if (c["tocls"].S != "")
                                {
                                    m["cls"] = c["tocls"].S;
                                    var E = EqOf(m); for (int i = 0; i < E.Count; i++) { var it = IT(E[i].S); if (it != null && !it["curse"].B && !GameData.CanEquip(CatsOf(m), m["a"].S, it)) { st["items"][E[i].S] = st["items"][E[i].S].I + 1; E[i] = ""; } }
                                }
                                if (!m["bn"].IsObj) m["bn"] = JV.Obj(); foreach (var k in new[] { "hp", "mp", "atk", "def", "spd", "mat", "mdf" }) if (c[k].I != 0) m["bn"][k] = m["bn"][k].I + c[k].I;
                                if (!m["xsk"].IsArr) m["xsk"] = JV.Arr(); foreach (var x in c["sks"].Items) if (!m["xsk"].Items.Any(y => y.S == x.S)) m["xsk"].Add(x.S);
                            }
                            var s = StatOf(m);
                            if (c["heal"].B) { m["hp"] = s.hp; m["mp"] = s.mp; }
                            else { m["hp"] = Math.Max(m["hp"].I > 0 ? 1 : 0, Math.Min(s.hp, m["hp"].I + Math.Max(0, s.hp - b0.hp))); m["mp"] = Math.Min(s.mp, m["mp"].I + Math.Max(0, s.mp - b0.mp)); }
                            Refresh();
                            if (c["show"].NotFalse && inP.Contains(m))
                            {
                                flashA = 1; AU.SE("lvup"); await Sleep(450);
                                string t = c["text"].S != "" ? c["text"].S : c["undo"].B ? "{まえの名前}は もとの すがたに もどった。" : b0.name == s.name ? "{名前}は 覚醒した！" : "{まえの名前}は {名前}に 覚醒した！";
                                await Message(t.Replace("{まえの名前}", b0.name).Replace("{名前}", s.name));
                            }
                        }
                        Refresh(); return null;
                    }
                case "job":
                    foreach (var m in Party.Concat(Res).Where(m => c["a"].S == "" || m["a"].S == c["a"].S).ToList())
                    {
                        m["cls"] = c["cls"].S; if (c["reset"].B) { m["lv"] = 1; m["exp"] = ExpFor(1, m); }
                        var E = EqOf(m); for (int i = 0; i < E.Count; i++) { var it = IT(E[i].S); if (it != null && !it["curse"].B && !GameData.CanEquip(CatsOf(m), m["a"].S, it)) { st["items"][E[i].S] = st["items"][E[i].S].I + 1; E[i] = ""; } }
                        var s = StatOf(m); m["hp"] = Math.Min(m["hp"].I, s.hp); m["mp"] = Math.Min(m["mp"].I, s.mp);
                    }
                    Refresh(); return null;
                case "uncurse":
                    {
                        int n = 0;
                        foreach (var m in Party.Concat(Res).Where(m => c["a"].S == "" || m["a"].S == c["a"].S).ToList()) { var E = EqOf(m); for (int i = 0; i < E.Count; i++) { var it = IT(E[i].S); if (it != null && it["curse"].B) { if (!c["lose"].B) st["items"][E[i].S] = st["items"][E[i].S].I + 1; E[i] = ""; n++; } } }
                        if (n > 0) AU.SE("heal"); return null;
                    }
                case "leave":
                    {
                        int ri = Res.FindIndex(m => m["a"].S == c["a"].S);
                        if (ri >= 0) { var rn = StatOf(Res[ri]).name; st["reserve"].RemoveAt(ri); await Message($"{rn}が パーティから はなれた"); return null; }
                        int i = Party.FindIndex(m => m["a"].S == c["a"].S);
                        if (i > 0 || (i == 0 && Party.Count > 1)) { var n = StatOf(Party[i]).name; st["party"].RemoveAt(i); await Message($"{n}が パーティから はなれた"); }
                        return null;
                    }
                case "tavern": await Tavern(); return null;
                case "heal": foreach (var m in Party.Concat(Res).ToList()) { var s = StatOf(m); m["hp"] = s.hp; m["mp"] = s.mp; } AU.SE("heal"); flashA = 0.5f; return null;
                case "if":
                    {
                        bool ok; string k = c["k"].S;
                        if (k == "item") ok = st["items"][c["id"].S].D > 0;
                        else if (k == "var")
                        {
                            int x = V()[c["vn"].S].I, y = c["val"].I; string cmp = c["cmp"].Or("eq");
                            ok = cmp == "ne" ? x != y : cmp == "ge" ? x >= y : cmp == "le" ? x <= y : cmp == "gt" ? x > y : cmp == "lt" ? x < y : x == y;
                        }
                        else if (k == "self") ok = (e != null && st["self"][SelfKey(e, c["sk"].S)].B) == c["on"].NotFalse;
                        else if (k == "timer") ok = st["timer"].IsObj;
                        else if (k == "rand") ok = Rand() * 100 < c["pct"].I;
                        else if (k == "dir") ok = pl.dir == c["dir"].I;
                        else if (k == "gold") ok = st["gold"].D >= c["n"].D;
                        else if (k == "party") ok = Party.Any(m => m["a"].S == c["a"].S) || Res.Any(m => m["a"].S == c["a"].S);
                        else if (k == "quest")
                        {
                            var q = st["quests"].IsArr ? st["quests"].Items.FirstOrDefault(x => x["n"].S == c["qn"].S.Trim()) : null; string qs = c["qs"].Or("done");
                            ok = qs == "none" ? q == null : qs == "doing" ? q != null && !q["done"].B : q != null && q["done"].B;
                        }
                        else ok = st["sw"][c["n"].S].B == c["on"].NotFalse;
                        return await Run(c["br"][ok ? 0 : 1], e);
                    }
                case "se": AU.SE(c["s"].S); return null;
                case "bgm": AU.BGM(c["s"].S); return null;
                case "wait": await Sleep(c["t"].Or(1) * 1000); return null;
                case "erase": if (e != null) e.gone = true; return null;
                case "wantedB": { var r = RQ(c["id"].S); if (e != null) e.gone = true; if (r == null || EN(r["en"].S) == null) return null; if (await WFight(r) == "lose") { await GameOver(); return "stop"; } return null; }
                case "face": if (e != null && e.pg != null) e.dir = c["dir"].I; return null;
                case "flash": flashA = 1; AU.SE("magic"); await Sleep(300); return null;
                case "shake": shakeT = 0.5f; AU.SE("crit"); await Sleep(500); return null;
                case "save": if (P["saveFast"].B || await AskYN("セーブしますか？")) await SaveMenu(); return null;
                case "end": await Ending(c["text"].S); return "stop";
                case "gameover": await GameOver(); return "stop";
            }
            return null;
        }
    }
}
