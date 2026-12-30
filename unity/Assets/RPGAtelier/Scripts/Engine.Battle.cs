// RPGスタジオ for Unity — 3/4: たたかい
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace RPGAtelier
{
    public class BO { public bool esc = true, boss, fixedLv, noJoin, noRetry; public string bg, bgm, pre; public int lv; }

    public partial class RpgEngine
    {
        class BEn { public JV e; public int hp, mp, bk, brkT, px, pg; public string name; public bool stolen; public float x, w, cy; public double fl, dead, sh, rise, morph; public Ail ail; public List<string> forms; }
        class Ail { public string k; public int t; }
        class Fx { public string k; public float x, y; public double t0, d; public Texture2D im; public float sz; public bool thr, all, scene; public float cx, pm, sxa; public string sg; public double[] ts; public double T; public float gk, mx, my; }
        // なげる エフェクト (data.js の FXT と おなじ): 48コマ・48コマ/びょう (1びょうで もどる)・17コマめで あたる。PATH は 960×540 の 画面での 位置
        public class FxT { public int n, fps, hit, a, z, sz = 90; public bool all, stay, multi, scene; public int iy; public int[] box, shots; public string se; public string img; public int[] path; }
        static readonly int[] BOOMER_PATH = new[] { 460, 487, 411, 459, 356, 443, 288, 411, 230, 398, 143, 378, 98, 326, 84, 314, 81, 284, 145, 263, 196, 253, 219, 220, 270, 218, 294, 224, 329, 216, 355, 221, 383, 198, 445, 197, 472, 213, 499, 206, 532, 213, 558, 207, 615, 209, 647, 237, 668, 235, 706, 238, 727, 236, 775, 224, 833, 222, 855, 185, 885, 167, 886, 182, 894, 191, 898, 235, 865, 262, 863, 273, 856, 310, 841, 332, 831, 370, 781, 394, 753, 385, 731, 411, 682, 429, 647, 449, 584, 473, 541, 455, 526, 473, 491, 488 };
        // all: 敵全体 (a〜z コマの あいだで 敵の 列を 左から 右へ よこぎる。ダメージは 0.7ばい)。img: べつの 名前の 絵を つかう
        static readonly int[] CHAKRAM_PATH = new[] { 463, 485, 416, 467, 354, 444, 285, 418, 217, 390, 155, 364, 107, 340, 77, 318, 83, 284, 137, 259, 205, 239, 230, 232, 260, 226, 292, 220, 326, 215, 361, 211, 396, 208, 432, 206, 466, 205, 500, 205, 534, 208, 570, 214, 605, 220, 640, 226, 674, 232, 705, 237, 734, 239, 767, 237, 823, 211, 864, 179, 887, 171, 889, 183, 889, 201, 885, 225, 878, 252, 868, 281, 855, 310, 838, 338, 818, 362, 794, 381, 762, 398, 724, 415, 682, 430, 638, 444, 594, 457, 554, 469, 518, 479, 490, 487 };
        static readonly int[] SHURIKEN_PATH = new[] { 464, 448, 420, 435, 364, 417, 300, 397, 237, 377, 179, 356, 134, 338, 104, 319, 106, 287, 145, 261, 205, 239, 229, 232, 258, 226, 290, 220, 324, 215, 360, 211, 396, 208, 432, 206, 466, 205, 500, 205, 534, 209, 571, 214, 607, 220, 642, 226, 676, 232, 707, 237, 735, 239, 766, 237, 812, 211, 842, 179, 858, 171, 855, 183, 861, 202, 863, 226, 854, 254, 854, 284, 847, 313, 834, 340, 817, 363, 794, 380, 764, 394, 726, 406, 684, 416, 640, 425, 595, 433, 555, 440, 518, 446, 490, 451 };
        static readonly int[] SHURIKEN2_PATH = new[] { 480, 540, 494, 530, 503, 517, 480, 507, 480, 499, 480, 488, 480, 471, 480, 454, 480, 439, 480, 424, 480, 409, 480, 394, 480, 381, 480, 367, 480, 355, 480, 342, 479, 331, 480, 320, 480, 308, 479, 297, 480, 287, 480, 277, 480, 268, 480, 258, 480, 249, 480, 240, 480, 240, 480, 240, 480, 240, 480, 240, 480, 240, 480, 240, 480, 240 };
        // stay: もどらずに 敵の ところで きえる / multi: 全体は 敵 1体ずつに 時間を ずらして なげる
        public static readonly Dictionary<string, FxT> FXT = new Dictionary<string, FxT>
        {
            ["boomer"] = new FxT { n = 48, fps = 48, hit = 17, path = BOOMER_PATH },
            ["boomerAll"] = new FxT { img = "boomer", all = true, a = 9, z = 29, n = 48, fps = 48, hit = 17, path = BOOMER_PATH },
            ["chakram"] = new FxT { n = 48, fps = 48, hit = 18, path = CHAKRAM_PATH },
            ["chakramAll"] = new FxT { img = "chakram", all = true, a = 8, z = 28, n = 48, fps = 48, hit = 18, path = CHAKRAM_PATH },
            ["shuriken"] = new FxT { n = 48, fps = 48, sz = 110, hit = 18, path = SHURIKEN_PATH },
            ["shurikenAll"] = new FxT { img = "shuriken", all = true, a = 8, z = 28, n = 48, fps = 48, sz = 110, hit = 18, path = SHURIKEN_PATH },
            // scene: 銃 (下で うって、敵の ところで はじける 絵。iy = もとの 絵で はじける 高さ、box = 1コマの はんい [左, 上, 1辺]、shots = うつ コマ)
            ["gunhand"] = new FxT { scene = true, n = 36, fps = 36, hit = 10, iy = 228, box = new[] { 255, 90, 450 }, shots = new[] { 0 }, se = "gun" },
            ["gunmach"] = new FxT { scene = true, n = 43, fps = 40, hit = 6, iy = 228, box = new[] { 275, 130, 410 }, shots = new[] { 0, 5, 9, 14, 18, 23 }, se = "mgun" },
            ["gunshot"] = new FxT { scene = true, n = 34, fps = 34, hit = 9, iy = 228, box = new[] { 260, 100, 440 }, shots = new[] { 0 }, se = "sgun" },
            ["shuriken2"] = new FxT { n = 33, fps = 48, sz = 134, hit = 25, stay = true, path = SHURIKEN2_PATH },
        };
        public static string FxFile(string k) => FXT.TryGetValue(k ?? "", out var t) && t.img != null ? t.img : k;
        static double FxLead(string k) => k != null && k.StartsWith("x:") && FXT.TryGetValue(k.Substring(2), out var t) ? t.hit * 1000.0 / t.fps : 0;
        class Pop { public float x, y; public string s, col, kind; public double t0; }
        static readonly Dictionary<string, string> POPC = new Dictionary<string, string> { ["dmg"] = "#ffffff", ["crit"] = "#ffe040", ["heal"] = "#6aff8a", ["mp"] = "#6ac8ff", ["hurt"] = "#ff9a8a", ["dot"] = "#c07aff" };
        class Summon { public JV m, saved; public int t, tn; public string name; }
        class BattleState { public Func<JV, int> lvOf; public float cw; public string pre; public Summon sum; public Dictionary<JV, (int hp, int mp)> lastHp = new Dictionary<JV, (int, int)>(); public bool join; public int turn; public List<BEn> en = new List<BEn>(); public List<Pop> pop = new List<Pop>(); public string text = "", bg = "field"; public int act = -1, sel = -1, hurt = -1, ally = -1; public List<Fx> fx = new List<Fx>(); public Dictionary<JV, Ail> mAil = new Dictionary<JV, Ail>(); public double it0, itD = 350; public bool boss; public Dictionary<object, double> atb; public object doer; public double win; public List<object> ord; public int ordI; public object atbCur; public Func<object, double> spdOf; }
        BattleState B;
        // つよさ アップ・ダウン (engine.js の bm / addBuff / buffTick と おなじ)
        class Bf { public int n, t; }
        readonly Dictionary<object, Dictionary<string, Bf>> bfs = new Dictionary<object, Dictionary<string, Bf>>();
        Dictionary<string, string> BSN => new Dictionary<string, string> { { "atk", TM("atk") }, { "def", TM("def") }, { "spd", TM("spd") }, { "mat", TM("mat") }, { "mdf", TM("mdf") } };
        static readonly Dictionary<string, int> BSI = new Dictionary<string, int> { { "atk", 1 }, { "def", 2 }, { "spd", 3 }, { "mat", 1 }, { "mdf", 2 } };
        double Bm(object x, string k)
        {
            double r = B != null && bfs.TryGetValue(x, out var o) && o.TryGetValue(k, out var f) ? 1 + 0.25 * f.n : 1;
            var fm = FormOf(x); if (fm != null && fm.sk["tm_" + k].D > 0) r *= fm.sk["tm_" + k].D / 100;
            foreach (var s in StsOf(x)) { var d = AilDef(s.k); if (d != null && d["sm_" + k].D > 0) r *= d["sm_" + k].D / 100; } return r;
        }
        static bool IsBuff(JV sk) => sk["kind"].S.StartsWith("buff") || sk["kind"].S.StartsWith("debuff");
        async Task AddBuff(object x, string k, int d, int turns, Func<string, double, Task> say)
        {
            if (HpOf(x) <= 0) return; if (!bfs.TryGetValue(x, out var o)) bfs[x] = o = new Dictionary<string, Bf>();
            int cn = o.TryGetValue(k, out var c) ? c.n : 0, nn = Math.Max(-2, Math.Min(2, cn + d));
            if (nn == cn) { AU.SE("buzz"); await say($"{NmOf(x)}の {BSN[k]}は これいじょう {(d > 0 ? "あがらない" : "さがらない")}！", 550); return; }
            if (nn == 0) o.Remove(k); else o[k] = new Bf { n = nn, t = turns > 0 ? turns : 4 };
            await say($"{NmOf(x)}の {BSN[k]}が {(d > 0 ? "あがった！" : "さがった！")}", 600);
        }
        async Task BuffTick(Func<string, double, Task> say)
        {
            foreach (var kv in bfs.ToList()) foreach (var k in kv.Value.Keys.ToList())
                {
                    if (HpOf(kv.Key) <= 0) { kv.Value.Remove(k); continue; }
                    if (--kv.Value[k].t <= 0) { kv.Value.Remove(k); await say($"{NmOf(kv.Key)}の {BSN[k]}が もとに もどった。", 500); }
                }
        }
        async Task DoBuff(JV sk, List<object> L, string fk, Func<string, double, Task> say)
        {
            bool de = sk["kind"].S.StartsWith("de"); string k = sk["bst"].Or("atk"); if (!BSN.ContainsKey(k)) k = "atk";
            foreach (var x in L) { if (HpOf(x) <= 0) continue; if (x is BEn be) AddFx(fk, be.x, be.cy); else { var q = MemXY((JV)x); AddFx(fk, q.x, q.y); } }
            if (L.Count > 0) await Sleep(300);
            foreach (var x in L) { if (AilDef(sk["sta"].S) != null) await AddAil(x, sk["sta"].S, de ? (sk["ailP"].D > 0 ? sk["ailP"].D : 100) : 100, say, sk["dur"].I); else await AddBuff(x, k, (de ? -1 : 1) * Math.Max(1, sk["bn"].I), sk["bt"].I, say); }
        }
        class Act { public string t; public int tg = -1; public JV s; public string id; }

        async Task<string> Battle(List<string> ids, BO o)
        {
            int LvOf(JV e) => o.lv > 0 ? o.lv : (map != null && map["enc"]["lv"].I > 0 && !o.fixedLv ? map["enc"]["lv"].I : (int)e["lv"].Or(1));
            string prev = AU.Cur; AU.SE("enc");
            string snap = !P["noRetry"].B && !SIM && !o.noRetry ? st.ToJson() : null; bool retry = false; PsAdd("bat");
            for (int i = 0; i < 6; i++) { flashA = i % 2 == 1 ? 0 : 0.8f; await Sleep(70); }
            flashA = 0;
            var cnt = new Dictionary<string, int>(); foreach (var id in ids) cnt[id] = (cnt.TryGetValue(id, out var c0) ? c0 : 0) + 1;
            var seen = new Dictionary<string, int>();
            bfs.Clear(); forms.Clear(); transUsed.Clear(); sts.Clear(); foreach (var pm0 in Party) pm0["stance"] = ""; B = new BattleState { bg = string.IsNullOrEmpty(o.bg) ? "field" : o.bg, it0 = Now, itD = o.boss ? 900 : 350, boss = o.boss, join = !o.boss && !o.noJoin };
            foreach (var e0 in ids.Select(EN).Where(x => x != null))
            {
                var e = GameData.EnemyAt(e0, LvOf(e0), EffDiff()); string id = e["id"].S;
                seen[id] = (seen.TryGetValue(id, out var s0) ? s0 : 0) + 1;
                B.en.Add(new BEn { e = e, hp = e["hp"].I, mp = e["mp"].I, name = e["name"].S + (cnt.TryGetValue(id, out var cc) && cc > 1 ? "ABCDEF"[Math.Min(5, seen[id] - 1)].ToString() : "") });
            }
            if (B.en.Count == 0) { B = null; return "win"; }
            B.lvOf = LvOf;
            if (!st["seen"].IsObj) st["seen"] = JV.Obj(); foreach (var b in B.en) { st["seen"][b.e["id"].S] = 1; b.bk = b.e["brk"].I; }
            B.pre = o.pre ?? nextPre; nextPre = null;
            LayoutEn();
            mode = "battle"; AU.BGM(!string.IsNullOrEmpty(o.bgm) ? o.bgm : o.boss ? (P["bossBgm"].S != "" ? P["bossBgm"].S : "boss") : map != null && map["bbgm"].S != "" ? map["bbgm"].S : P["bbgm"].S != "" ? P["bbgm"].S : "battle");
            var pw = PartyWin(true); UI.Add(pw);
            async Task Say(string s, double ms = 700) { B.text = s; await SleepOrKey(ms); }
            string res = null;
            try
            {
                B.it0 = Now; await Sleep(B.itD); if (B.boss) { flashA = 0.8f; shakeT = 0.5f; AU.SE("crit"); await Sleep(250); }
                await Say(B.en.Count > 1 ? $"{B.en[0].name}たちが あらわれた！" : $"{B.en[0].name}が あらわれた！", 1000);
                if (B.pre == "p") { AU.SE("ok"); await Say("うしろを とった！ せんせい こうげきの チャンス！", 900); } else if (B.pre == "e") { AU.SE("damage"); shakeT = 0.3f; await Say("うしろから おそわれた！ ふいうちだ！", 900); }
                {
                    var ELs = new[] { ("fire", "ほのお"), ("ice", "こおり"), ("thunder", "いなずま") }.Concat(P["els"].Items.Select(x => (x["id"].S, x["name"].Or("?")))).Select(a => (n: a.Item2, k: EnvMul(a.Item1))).ToList(); var up = ELs.Where(x => x.k > 1).Select(x => x.n).ToList(); var dn = ELs.Where(x => x.k < 1).Select(x => x.n).ToList();
                    if (up.Count > 0 || dn.Count > 0) await Say($"この ばしょでは {string.Join("、", new[] { up.Count > 0 ? string.Join("・", up) + "が つよく" : "", dn.Count > 0 ? string.Join("・", dn) + "が よわく" : "" }.Where(x => x != ""))} なる！", 900);
                }
                if (SIDE) res = await AtbLoop(pw, Say, o.esc && !o.boss);
                while (res == null)
                {
                    // コマンドをえらぶ
                    if (dbgWin) { foreach (var b0 in B.en) b0.hp = 0; await Say("テスト: 敵を ぜんぶ たおした！", 500); res = "win"; break; }
                    var acts = new Act[Party.Count]; int i = 0; bool ran = false, amb = B.pre == "e" && B.turn == 0;
                    while (!amb && i < Party.Count)
                    {
                        var m = Party[i]; if (m["hp"].I <= 0) { acts[i] = null; i++; continue; }
                        if (autoBat || IsAuto(m)) { acts[i] = new Act { t = "auto" }; i++; continue; }
                        B.act = i; pw.hi = i; B.text = $"{StatOf(m).name}は どうする？";
                        var a = await PartyCmd(m, o.esc && !o.boss);
                        if (a == null) { int j = i - 1; while (j >= 0 && (Party[j]["hp"].I <= 0 || IsAuto(Party[j]))) j--; if (j >= 0) i = j; continue; }
                        if (a.t == "run")
                        {
                            B.act = -1; await Say($"{Leader()}たちは にげだした！", 500);
                            if (dbgRun || Rand() < 0.6) { AU.SE("run"); await Say("うまく にげきれた！", 700); res = "run"; }
                            else await Say("しかし まわりこまれてしまった！", 800);
                            ran = true; break;
                        }
                        acts[i] = a; i++;
                    }
                    B.ord = null; B.act = -1; pw.hi = -1; if (res != null) break;
                    B.turn++; if (SIM && B.turn > 60) { res = "draw"; break; }
                    // じゅんばん
                    var order = new List<(bool p, int k, Act a, double sp)>(); var pm = Party.ToList();
                    if (!ran) for (int k = 0; k < Party.Count; k++) if (acts[k] != null) order.Add((true, k, acts[k], StatOf(Party[k]).spd * Bm(Party[k], "spd") * Rnd(0.8, 1.2)));
                    if (!(B.pre == "p" && B.turn == 1)) for (int k = 0; k < B.en.Count; k++) if (B.en[k].hp > 0) order.Add((false, k, null, B.en[k].e["spd"].D * Bm(B.en[k], "spd") * Rnd(0.8, 1.2)));
                    order.Sort((x, y) => y.sp.CompareTo(x.sp)); B.ord = P["noOrder"].B ? null : order.Select(x => x.p ? (object)pm[x.k] : B.en[x.k]).ToList(); B.ordI = 0;
                    foreach (var m in Party) m["guard"] = false;
                    foreach (var x in order) if (x.p && x.a.t == "guard") Party[x.k]["guard"] = true;
                    foreach (var x in order)
                    {
                        if (B.ord != null) B.ordI = order.IndexOf(x);
                        object who = x.p ? (object)pm[x.k] : B.en[x.k]; if (HpOf(who) <= 0 || (x.p && !Party.Contains(pm[x.k]))) continue;
                        if (!x.p && B.en[x.k].brkT > 0) { await Say($"{B.en[x.k].name}は くずれて うごけない！", 450); continue; }
                        if (await AilBefore(who, Say)) { if (x.p) await DoAct(pm[x.k], x.a, Say); else await EnemyAct(B.en[x.k], Say); }
                        await AilAfter(who, Say); await AutoTrans(Say);
                        if (B.en.All(b => b.hp <= 0)) { res = "win"; break; }
                        if (dbgGod) foreach (var m0 in Party) if (m0["hp"].I <= 0) m0["hp"] = 1;
                        if (Party.All(m => m["hp"].I <= 0)) { if (B.sum != null) await EndSum(Say); if (Party.All(m => m["hp"].I <= 0)) { res = "lose"; break; } }
                    }
                    if (res == null && B.sum != null && B.turn > B.sum.tn && --B.sum.t <= 0) await EndSum(Say);
                    if (res == null) foreach (var b in B.en) if (b.brkT > 0 && B.turn >= b.brkT && b.hp > 0) { b.brkT = 0; b.bk = b.e["brk"].I; await Say($"{b.name}は たちなおった。", 450); }
                    if (res == null) await BuffTick(Say);
                    if (res == null) await RegenTick(Say);
                    if (res == null) await FormTick(Say);
                }
                if (res == "win") { if (B.sum != null) await EndSum(Say); if (SIDE) { B.win = Now; B.text = ""; B.act = -1; await Sleep(1000); } await Victory(); }
                if (res == "lose")
                {
                    AU.BGM("none"); AU.SE("lose"); await Say($"{Leader()}たちは ぜんめつ してしまった…", 1800);
                    // バトルリトライ: この たたかいの はじめから やりなおせる
                    if (snap != null) { int rk = await Choose(Items("🔄 たたかいの はじめから やりなおす", "あきらめる"), new CO { x = 8, y = H / 2 - 30, w = W - 16, cancel = false }); retry = rk == 0; }
                }
                if (res == "run") PsAdd("run");
            }
            finally { RmUI(pw); if (B != null && B.sum != null) { st["party"] = B.sum.saved; B.sum = null; } }
            foreach (var m in Party) m["guard"] = false;
            lastTurns = B != null ? B.turn : 0; B = null; mode = "map"; if (res != "lose") AU.BGM(prev == "battle" || prev == "boss" ? map["bgm"].S : prev);
            if (retry) { st = JV.Parse(snap); AU.BGM(prev); return await Battle(ids, o); }
            return res;
        }
        // null = ひとつ前の人に もどる
        /// <summary>わざを えらんだ あとの あいて えらび</summary>
        async Task<Act> SkAct(JV sk, JV curM)
        {
            string kind = sk["kind"].S;
            if (sk["rand"].B) return new Act { t = "skill", s = sk, tg = -2 };
            if (sk["self"].B) return new Act { t = "skill", s = sk, tg = Party.IndexOf(curM) };
            if (sk["allP"].B) return new Act { t = "skill", s = sk, tg = -1 };
            if (kind == "atk" || kind == "debuff" || kind == "steal") { int tg = await PickEnemy(); return tg >= 0 ? new Act { t = "skill", s = sk, tg = tg } : null; }
            if (kind == "heal" || kind == "cure" || kind == "buff" || kind == "revive" || kind == "mpheal") { int tg = await PickAlly(); return tg >= 0 ? new Act { t = "skill", s = sk, tg = tg } : null; }
            return new Act { t = "skill", s = sk, tg = -1 };
        }
        async Task<Act> PartyCmd(JV m, bool canRun)
        {
            for (;;)
            { if (autoBat) return new Act { t = "auto" };
                var SL = StcList(m); var SKS = SkillsOf(m); var RAW = A(m["a"].S)?["bcmd"].Items.Where(q => q["c"].S != "").ToList() ?? new List<JV>();
                if (RAW.Count == 0) { var cl = ClsOf(m); if (cl != null) RAW = cl["bcmd"].Items.Where(q => q["c"].S != "").ToList(); }
                if (RAW.Count == 0) RAW = new[] { "b_fight", "b_skill", "b_item", "b_guard", "b_run", "b_stance" }.Select(c => { var q = JV.Obj(); q["c"] = c; return q; }).ToList();
                var E = RAW.Where(q => (q["c"].S != "b_stance" || SL.Count > 0) && (q["c"].S != "sk" || SKS.Any(s => s["id"].S == q["s"].S)) && (q["c"].S != "sg" || SKS.Any(s => q["ss"].Items.Any(x => x.S == s["id"].S)))).ToList();
                if (E.Count == 0) return new Act { t = "guard" };
                var cov = new HashSet<string>(); foreach (var q in E) { if (q["c"].S == "sk") cov.Add(q["s"].S); if (q["c"].S == "sg") foreach (var x in q["ss"].Items) cov.Add(x.S); }
                var BL = E.Select(q => q["n"].S.Trim() != "" ? q["n"].S.Trim() : q["c"].S == "sk" ? SKS.First(s => s["id"].S == q["s"].S)["name"].S : q["c"].S == "sg" ? "わざ" : CN(q["c"].S)).ToArray();
                var cmds = Items(BL); for (int ci = 0; ci < E.Count; ci++) if (E[ci]["c"].S == "b_run") cmds[ci].dis = !canRun;
                B.cw = Math.Min(W - 70, Math.Max(140, CW(BL, 24) * 2)); if (SIDE) B.cw = Math.Max(SideBox().xr - 6, CW(BL, 26));
                JV CM = null; if (!P["noCurMem"].B) { if (!m["cur"].IsObj) m["cur"] = JV.Obj(); CM = m["cur"]; }
                int cs0 = 0; if (CM != null) for (int cmi = 0; cmi < E.Count; cmi++) if (E[cmi]["c"].S == CM["c"].S && E[cmi]["s"].S == CM["s0"].S) { cs0 = cmi; break; }
                int k0 = await Choose(cmds, SIDE ? new CO { x = 4, up = true, y = H - 4, w = B.cw, cancel = true, sel = cs0 } : new CO { x = 4, up = true, y = H - 4, w = B.cw, cols = 2, cancel = true, sel = cs0 });
                if (CM != null && k0 >= 0) { CM["c"] = E[k0]["c"].S; CM["s0"] = E[k0]["s"].S; }
                if (k0 == -1) return autoBat ? new Act { t = "auto" } : null;   // AUTO で オートに なったら その 人から 自動
                string C = E[k0]["c"].S; int k = C == "b_fight" ? 0 : C == "b_item" ? 2 : C == "b_guard" ? 3 : C == "b_run" ? 4 : C == "b_stance" ? 5 : 1;
                if (C == "sk")
                {
                    var sk = SKS.First(s => s["id"].S == E[k0]["s"].S);
                    if (Sealed(m) || !CanUse(m, sk)) { AU.SE("buzz"); await Message(Sealed(m) ? $"{StatOf(m).name}は わざを ふうじられている！" : (!string.IsNullOrEmpty(WhyNot(m, sk)) ? WhyNot(m, sk) : "いまは つかえない！")); continue; }
                    var r = await SkAct(sk, m); if (r != null) return r; continue;
                }
                if (k == 5)
                {
                    string cur = SL.Any(s => s["id"].S == m["stance"].S) ? m["stance"].S : "";
                    var SI = new List<CI> { new CI { t = "かまえない", r = cur == "" ? "✓" : "", h = "ふつうの じょうたいに もどる" } }; SI.AddRange(SL.Select(sc => new CI { ic = sc["icon"].S, t = sc["name"].S, r = cur == sc["id"].S ? "✓" : "", h = StcTxt(sc) }));
                    int j = await Choose(SI, new CO { x = 4, up = true, y = H - 4, w = 170, rows = 5, help = true }); if (j < 0) continue;
                    m["stance"] = j > 0 ? SL[j - 1]["id"].S : ""; AU.SE("shield"); string nm0 = StatOf(m).name;
                    B.text = j > 0 ? $"{nm0}は {SL[j - 1]["name"].S}の かまえを とった！" : $"{nm0}は かまえを といた。"; if (j > 0) { var q = MemXY(m); AddFx("x:up1", q.x, q.y); } await Sleep(700); B.text = $"{nm0}は どうする？"; continue;
                }
                if (k == 0) { int tg = await PickEnemy(); if (tg >= 0) return new Act { t = "atk", tg = tg }; }
                if (k == 1)
                {
                    var q0 = E[k0]; var L = C == "sg" ? SKS.Where(s => q0["ss"].Items.Any(x => x.S == s["id"].S)).ToList() : SKS.Where(s => !cov.Contains(s["id"].S)).ToList();
                    if (L.Count == 0 || Sealed(m)) { AU.SE("buzz"); if (Sealed(m)) await Message($"{StatOf(m).name}は わざを ふうじられている！"); continue; }
                    int j = await Choose(L.Select(s => new CI { ic = s["icon"].S, t = s["name"].S, r = MpCost(m, s) + "MP", dis = !CanUse(m, s), h = WhyNot(m, s) }).ToList(), new CO { x = 4, up = true, y = H - 4, w = 182, rows = 4, sel = CM != null ? Math.Max(0, L.FindIndex(sq => sq["id"].S == CM["sk"].S)) : 0, panel2 = (q, px, py) => { if (q >= 0 && q < L.Count) SkInfo(m, L[q], 4, py, Math.Min(W - 8, 236)); } });
                    if (j < 0) continue; if (CM != null) CM["sk"] = L[j]["id"].S; var r = await SkAct(L[j], m); if (r != null) return r; continue;
                }
                if (k == 2)
                {
                    var L = ItemList(it => (it["kind"].S == "heal" || it["kind"].S == "mp" || it["kind"].S == "revive" || it["kind"].S == "cure") && ItWhereOk(it)); if (L.Count == 0) { AU.SE("buzz"); continue; }
                    int j = await Choose(L, new CO { x = 4, up = true, y = H - 4, w = 170, rows = 4, sel = CM != null ? Math.Max(0, L.FindIndex(iq => iq.id == CM["it"].S)) : 0, panel2 = (q, px, py) => { if (q >= 0 && q < L.Count) ItInfo(IT(L[q].id), 4, py, Math.Min(W - 8, 236)); } }); if (j < 0) continue;
                    if (CM != null) CM["it"] = L[j].id; int tg = IT(L[j].id)["iscope"].S == "all" ? -1 : await PickAlly(); if (tg >= -1) return new Act { t = "item", id = L[j].id, tg = tg }; continue;
                }
                if (k == 3) return new Act { t = "guard" };
                if (k == 4) return new Act { t = "run" };
            }
        }
        // かばう・はんげき
        async Task<JV> CoverOf(JV m, Func<string, double, Task> say)
        {
            var c = Party.FirstOrDefault(x => x != m && x["hp"].I > 0 && TSum(x, "cover") > 0 && Rand() * 100 < TSum(x, "cover")); if (c == null) return m;
            AU.SE("shield"); await say($"{StatOf(c).name}は {StatOf(m).name}を かばった！", 450); return c;
        }
        /// <summary>ふつうの こうげきの エフェクト: その手の ぶき → ほかの ぶき → ほかの 装備 → きりつけ</summary>
        string AtkFx(JV m, JV w = null)
        {
            if (w != null && w["fx"].S != "") return w["fx"].S; var g = GearOf(m).ToList();
            var q = g.FirstOrDefault(x => x["kind"].S == "weapon" && x["fx"].S != "") ?? g.FirstOrDefault(x => x["fx"].S != ""); return q != null ? q["fx"].S : "slash";
        }
        async Task CounterM(JV m, BEn b, Func<string, double, Task> say)
        {
            double p = TSum(m, "cnt"); if (p <= 0 || m["hp"].I <= 0 || b.hp <= 0 || Rand() * 100 >= p) return; var s = StatOf(m);
            await say($"{s.name}の はんげき！", 400); { var cse = AtkSE(AtkFx(m)); if (cse != null) AU.SE(cse); } AddFx(AtkFx(m), b.x, b.cy); await Sleep(150 + FxLead(AtkFx(m)));
            await HitEnemy(b, Math.Max(1, (int)Round((s.atk * Bm(m, "atk") - b.e["def"].D * Bm(b, "def") * 0.5) * Rnd(0.85, 1.15))), say, false);
        }
        async Task CounterE(BEn b, JV m, Func<string, double, Task> say)
        {
            double p = b.e["cnt"].D; if (p <= 0 || m["hp"].I <= 0 || b.hp <= 0 || Rand() * 100 >= p) return;
            await say($"{b.name}の はんげき！", 400); { var q = MemXY(m); AddFx("claw", q.x, q.y); } await Sleep(150);
            await HitMember(m, Math.Max(1, (int)Round((b.e["atk"].D * Bm(b, "atk") - StatOf(m).def * Bm(m, "def") * 0.5) * Rnd(0.85, 1.15))), say);
        }
        int lastE = -1;
        async Task<int> PickEnemy()
        {
            List<int> Al() => Enumerable.Range(0, B.en.Count).Where(i => B.en[i].hp > 0).ToList();
            var L = Al(); B.sel = L.Count > 0 ? (!P["noCurMem"].B && L.Contains(lastE) ? lastE : L[0]) : -1;
            try
            {
                for (;;)
                {
                    var k = await Key(); L = Al(); int p = L.IndexOf(B.sel); if (L.Count == 0) return -1;
                    if (k == "left" || k == "up") { B.sel = L[(p + L.Count - 1) % L.Count]; AU.SE("cursor"); }
                    if (k == "right" || k == "down") { B.sel = L[(p + 1) % L.Count]; AU.SE("cursor"); }
                    if (k == "a") { AU.SE("ok"); lastE = B.sel; return B.sel; }
                    if (k == "b") { AU.SE("cancel"); return -1; }
                }
            }
            finally { if (B != null) B.sel = -1; }
        }
        async Task<int> PickAlly()
        {
            int i = Math.Max(0, B.act); B.ally = i;
            try
            {
                for (;;)
                {
                    var k = await Key(); int n = Party.Count;
                    if (k == "left" || k == "up") { i = (i + n - 1) % n; AU.SE("cursor"); }
                    if (k == "right" || k == "down") { i = (i + 1) % n; AU.SE("cursor"); }
                    B.ally = i;
                    if (k == "a") { AU.SE("ok"); return i; }
                    if (k == "b") { AU.SE("cancel"); return -1; }
                }
            }
            finally { if (B != null) B.ally = -1; }
        }
        void AddPop(float x, float y, string s, string col = "#ffffff", string kind = null) => B.pop.Add(new Pop { x = x, y = y, s = s, col = col, kind = kind ?? (col == "#ffe040" ? "crit" : col == "#7aff9a" ? "heal" : col == "#c07aff" ? "dot" : "dmg"), t0 = Now });
        // 戦闘エフェクト (engine.js の drawFxB と おなじ)
        static readonly Dictionary<string, double> FXD = new Dictionary<string, double> { { "slash", 320 }, { "claw", 320 }, { "fire", 520 }, { "ice", 480 }, { "thunder", 450 }, { "burst", 500 }, { "heal", 600 } };
        static string FxOf(JV sk)
        {
            string f = sk["fx"].S, k = sk["kind"].S, n = sk["name"].S;
            if (f != "" && f != "auto") return f;
            if (k == "heal" || k == "healall") return "heal";
            if (sk["phys"].B) return "slash";
            if (System.Text.RegularExpressions.Regex.IsMatch(n, "ファイア|ほのお|炎|火|フレイム|メラ")) return "fire";
            if (System.Text.RegularExpressions.Regex.IsMatch(n, "サンダー|いなずま|雷|かみなり|ライトニング")) return "thunder";
            if (System.Text.RegularExpressions.Regex.IsMatch(n, "ブリザ|こおり|氷|アイス|ふぶき")) return "ice";
            return "burst";
        }
        // 属性 (engine.js の elOf / elMul と おなじ)
        // 戦闘の わざ・どうぐ: えらんで いる ものの 効果を リストの 上に 出す (engine.js の skInfo / itInfo と 同じ)
        static readonly Dictionary<string, string> SKK_N = new Dictionary<string, string> { ["atk"] = "敵1体", ["all"] = "敵全体", ["heal"] = "仲間1人 回復", ["healall"] = "仲間全員 回復", ["cure"] = "状態異常を なおす", ["revive"] = "仲間1人 蘇生", ["mpheal"] = "仲間1人 MP回復", ["buff"] = "仲間1人", ["buffall"] = "仲間全員", ["debuff"] = "敵1体", ["debuffall"] = "敵全体", ["trans"] = "変身", ["steal"] = "敵1体から 盗む", ["summon"] = "召喚" };
        static readonly Dictionary<string, string> SCP_N = new Dictionary<string, string> { ["one"] = "単体", ["all"] = "全体", ["self"] = "自分", ["rand"] = "ランダム1体" };
        void InfoBox(float x, float y, float w, string head, string right, string line2, string desc, bool down = false)
        {
            float h = desc != "" ? 40 : 28, yy = down ? y + 2 : y - h - 2; Gfx.Box(x, yy, w, h);
            Tx(head, x + 8, yy + 5, "#ffe680", 9); if (right != "") Tx(right, x + w - 8, yy + 5, "#a8b0d8", 8, 2);
            Tx(line2, x + 8, yy + 17, "#8cd8ff", 8); if (desc != "") Tx(desc, x + 8, yy + 28, "#ffffff", 8);
        }
        void SkInfo(JV m, JV s, float x, float y, float w, bool down = false)
        {
            if (s == null) return; string el = ElOf(s), kind = s["kind"].S, elN = "";
            if (el != "") { var ELs = new[] { ("fire", "ほのお"), ("ice", "こおり"), ("thunder", "いなずま") }.Concat(P["els"].Items.Select(x0 => (x0["id"].S, x0["name"].S))); elN = ELs.Where(q => q.Item1 == el).Select(q => q.Item2).FirstOrDefault() ?? el; }
            bool bd = kind.StartsWith("buff") || kind.StartsWith("debuff"); string bst = s["bst"].S, bs = bst != "" ? $"{TM(bst)}{(s["bn"].I < 0 || kind.StartsWith("debuff") ? "ダウン" : "アップ")}" : "";
            var L2 = new List<string> { SKK_N.TryGetValue(kind, out var kn) ? kn : "", SCP_N.TryGetValue(s["scope"].S, out var sc) ? sc : "", s["power"].I != 0 ? $"威力 {s["power"].I}" : "", s["hits"].I > 1 ? $"{s["hits"].I}回" : "", elN, bd ? bs : "" };
            int mc = MpCost(m, s); var cost = string.Join(" ", new[] { mc > 0 ? $"{mc}{TM("mp")}" : "", s["hpc"].I > 0 ? $"HP{s["hpc"].I}" : "" }.Where(q => q != ""));
            InfoBox(x, y, w, s["name"].S, cost != "" ? $"消費 {cost}" : "", string.Join(" ・ ", L2.Where(q => q != "")), CanUse(m, s) ? s["desc"].S : WhyNot(m, s), down);
        }
        static readonly Dictionary<string, string> ITK_N = new Dictionary<string, string> { ["heal"] = "HP回復", ["mp"] = "MP回復", ["revive"] = "蘇生", ["cure"] = "状態異常を なおす", ["warp"] = "ワープ", ["learn"] = "わざを おぼえる", ["weapon"] = "武器", ["armor"] = "防具", ["shield"] = "盾", ["acc"] = "アクセサリー", ["key"] = "大事なもの" };
        void ItInfo(JV it, float x, float y, float w, bool down = false)
        {
            if (it == null) return; string k = it["kind"].S; int v = it["val"].I;
            bool use = k == "heal" || k == "mp" || k == "revive" || k == "cure", eqk = k == "weapon" || k == "armor" || k == "shield" || k == "acc";
            string eff = k == "heal" && v != 0 ? $"HP {v} 回復" : k == "mp" && v != 0 ? $"MP {v} 回復" : k == "learn" && SK(it["lsk"].S) != null ? $"「{SK(it["lsk"].S)["name"].S}」を おぼえる" : ITK_N.TryGetValue(k, out var kn) ? kn : "";
            string stk = it["st"].S != "" ? it["st"].S : k == "weapon" ? "atk" : k == "acc" ? "spd" : "def";
            string wt = it["wtype"].S != "" ? (P["wtypes"].Items.FirstOrDefault(q => q["id"].S == it["wtype"].S)?["name"].S ?? "") : "";
            var L2 = string.Join(" ・ ", new[] { use ? (it["iscope"].S == "all" ? "仲間全員" : "仲間1人") : "", eff, eqk && v != 0 ? $"{TM(stk)}+{v}" : "", wt }.Where(q => q != ""));
            InfoBox(x, y, w, it["name"].S, $"のこり {st["items"][it["id"].S].I}", L2, it["desc"].S, down);
        }
        static string ElOf(JV sk) { string e = sk["el"].S; if (e == "none") return ""; if (e != "") return e; string f = FxOf(sk); return f.StartsWith("x:") ? FxEl(f.Substring(2)) : f == "fire" || f == "ice" || f == "thunder" ? f : ""; }
        // 絵の エフェクト (data.js の FX_AUTO / fxEl / fxSE と おなじ)
        static readonly Dictionary<string, string> FX_AUTO = new Dictionary<string, string> { { "slash", "slash1" }, { "fire", "fire1" }, { "ice", "ice1" }, { "thunder", "bolt1" }, { "burst", "blast3" }, { "heal", "heal1" } };
        static bool Rx(string k, string pat) => System.Text.RegularExpressions.Regex.IsMatch(k, pat);
        public static string FxEl(string k) => Rx(k, "^(fire|sigil1$|blast1$|blast4$)") ? "fire" : Rx(k, "^(ice|sigil2$|blast2$)") ? "ice" : Rx(k, "^(bolt|sigil3$)") ? "thunder" : "";
        // ふつうの こうげきの 音 (うつ・なげる 武器は エフェクトの ほうで ならすので null。data.js の atkSE と おなじ)
        public static string AtkSE(string k)
        {
            k = (k ?? "").Replace("x:", ""); if (FXT.ContainsKey(k)) return null; if (Rx(k, "^(slash|claw)")) return "swing"; if (Rx(k, "^hit")) return "thud"; if (Rx(k, "^arrow")) return "throw"; var s = FxSE(k); return s == "slash" ? "swing" : s;
        }
        public static string FxSE(string k)
        {
            k = (k ?? "").Replace("x:", ""); if (FXT.TryGetValue(k, out var ft)) return ft.scene ? "hit" : "slash";
            return Rx(k, "^(fire|sigil1|blast1|blast4)") ? "fire" : Rx(k, "^(ice|sigil2|blast2)") ? "ice" : Rx(k, "^(bolt|sigil3|thunder)") ? "bolt" : Rx(k, "^(void|sigil5|blast3|orbit4|poison|sleep|dizzy|down|burst)") ? "void"
                : Rx(k, "^(slash|hit|arrow|claw)") ? "slash" : Rx(k, "^(heal|loot|light)") ? "heal" : Rx(k, "^(guard|up)") ? "shield" : "magic";
        }
        static string FxKey(JV sk) { if (IsBuff(sk) && (sk["fx"].S == "" || sk["fx"].S == "auto")) return "x:" + (sk["kind"].S.StartsWith("de") ? "down" : "up") + (sk["sta"].S != "" ? 1 : BSI.TryGetValue(sk["bst"].S, out var bi) ? bi : 1); string f = FxOf(sk); if (sk["fx"].S != "" && sk["fx"].S != "auto") return f; return FX_AUTO.TryGetValue(f, out var a) ? "x:" + a : f; }
        public static void DrawFxImg(Texture2D im, float p, float x, float y, float sz)
        {
            // ふつうは 4×4 の 16コマ。たて よこが ちがう 絵は 8れつ×6だんの 48コマ (なげる エフェクト)
            if (im == null) return; bool wide = im.width != im.height; int cols = wide ? 8 : 4, nf = wide ? 48 : 16; int fr = Mathf.Min(nf - 1, Mathf.FloorToInt(p * nf)); float w = im.width / (float)cols;
            Gfx.Img(im, (fr % cols) * w, (fr / cols) * w, w, w, x - sz / 2, y - sz / 2, sz, sz, 1, false);
        }
        // 天気と 地形: 雨・あらしは いなずま↑ ほのお↓、雪は こおり↑ ほのお↓、マップの elUp は 1.3ばい / elDn は 0.7ばい
        double EnvMul(string el)
        {
            if (string.IsNullOrEmpty(el) || el == "none") return 1; double k = 1; string w = st["weather"].S;
            if (w == "rain" || w == "storm") k *= el == "thunder" ? 1.3 : el == "fire" ? 0.8 : 1; if (w == "snow") k *= el == "ice" ? 1.3 : el == "fire" ? 0.8 : 1;
            if (map != null && map["elUp"].S == el) k *= 1.3; if (map != null && map["elDn"].S == el) k *= 0.7; return k;
        }
        // ブレイク: 弱点で 敵の 回数を へらし、0に なると つぎの ターンまで うごけず ダメージ 1.5ばい
        async Task BrkHit(BEn b, Func<string, double, Task> say)
        {
            if (b.e["brk"].I <= 0 || b.brkT > 0 || b.hp <= 0) return; b.bk = Math.Max(0, b.bk - 1); if (b.bk > 0) return;
            b.brkT = Math.Max(1, B.turn) + 1; flashA = 0.5f; shakeT = 0.3f; AU.SE("crit"); AddPop(b.x, b.cy - 18, "BREAK!", "#ffa040", "crit"); await say($"{b.name}は くずれた！ ブレイク！", 750);
        }
        // 召喚が おわる: よびだした モンスターは きえて、さがっていた なかまが そのままの 状態で もどる
        async Task EndSum(Func<string, double, Task> say)
        {
            var S = B?.sum; if (S == null) return; st["party"] = S.saved; B.sum = null; sts.Remove(S.m); forms.Remove(S.m); AU.SE("door");
            await say($"{S.name}は かえっていった。\nなかまが もどってきた！", 900);
        }
        // 弱点: いちど 2ばいが きいた 属性を おぼえて、敵を えらぶ ときに 出す
        void NoteWeak(BEn b, string el, double em)
        {
            if (em != 2 || string.IsNullOrEmpty(el) || P["noWeak"].B || b.e == null || b.e["id"].S == "") return;
            if (!st["weak"].IsObj) st["weak"] = JV.Obj(); var w = st["weak"]; if (!w[b.e["id"].S].IsArr) w[b.e["id"].S] = JV.Arr();
            var L = w[b.e["id"].S]; for (int i = 0; i < L.Count; i++) if (L[i].S == el) return; L.Add(el);
        }
        double NoteWeakD(BEn b, string el, double em) { NoteWeak(b, el, em); return 0; }
        static string ElName(string k) => k == "fire" ? "ほのお" : k == "ice" ? "こおり" : k == "thunder" ? "いなずま" : k;
        static double ElMul(JV e, string el) => el == "" ? 1 : e["nul"].S == el ? 0 : e["weak"].S == el ? 2 : e["res"].S == el ? 0.5 : 1;
        void AddFx(string k, float x, float y, float sz = 0)
        {
            if (k != null && k.StartsWith("x:") && FXT.TryGetValue(k.Substring(2), out var tg) && tg.scene && SIDE && B.doer is JV dm && Party.Contains(dm)) { SideGun(k.Substring(2), tg, dm, x, y); return; }
            if (k != null && k.StartsWith("x:") && FXT.TryGetValue(k.Substring(2), out var ts) && ts.scene)
            {   // 銃: うつ コマで 音を ならす
                B.fx.Add(new Fx { k = k, im = G.PC("fx_" + FxFile(k.Substring(2))), x = x, y = y, t0 = Now, d = ts.n * 1000.0 / ts.fps, scene = true });
                var b1 = B; foreach (var fr in ts.shots ?? new[] { 0 }) _ = SeLater(b1, ts.se, fr * 1000.0 / ts.fps); return;
            }
            if (k != null && k.StartsWith("x:") && FXT.TryGetValue(k.Substring(2), out var tt))
            {
                AU.SE("throw");
                B.fx.Add(new Fx { k = k, im = G.PC("fx_" + FxFile(k.Substring(2))), x = x, y = y, t0 = Now, d = tt.n * 1000.0 / tt.fps, thr = true });
                var bb = B; _ = HitLater(bb, x, y, FxLead(k)); return;
            }
            if (k != null && k.StartsWith("x:")) { B.fx.Add(new Fx { k = k, im = G.PC("fx_" + FxFile(k.Substring(2))), x = x, y = y, sz = sz > 0 ? sz : y < 40 ? 46 : 70, t0 = Now, d = 900 }); return; }
            if (string.IsNullOrEmpty(k) || !FXD.ContainsKey(k)) return; B.fx.Add(new Fx { k = k, x = x, y = y, t0 = Now }); if (k == "thunder") flashA = 0.5f;
        }
        async Task ThrLater(object bb, string k, float x, float y, double ms) { await Sleep(ms); if (B != null && ReferenceEquals(B, bb)) { var t = FXT[k.Substring(2)]; B.fx.Add(new Fx { k = k, im = G.PC("fx_" + FxFile(k.Substring(2))), x = x, y = y, t0 = Now, d = t.n * 1000.0 / t.fps, thr = true }); } }
        async Task SeLater(object bb, string se, double ms) { await Sleep(ms); if (B != null && ReferenceEquals(B, bb)) AU.SE(se); }
        // 銃: 下 (うつ ところ) から 敵まで とどく ように 大きさを きめて、もとの 絵の はじける 高さを 敵に あわせる (engine.js の drawScene と おなじ)
        void DrawScene(Fx f, double now)
        {
            if (f.im == null || !FXT.TryGetValue(f.k.Substring(2), out var t)) return; int i = Math.Min(t.n - 1, (int)Math.Floor((now - f.t0) / 1000 * t.fps)); float cw = f.im.width / 8f;
            float by = Math.Min(H - 8, BFY + 30), s = Mathf.Clamp((by - f.y) / (540f - t.iy), 0.15f, 0.5f), x0 = t.box[0], y0 = t.box[1], L = t.box[2];
            Gfx.Img(f.im, (i % 8) * cw, (i / 8) * cw, cw, cw, f.x + (x0 - 480) * s, f.y + (y0 - t.iy) * s, L * s, L * s, 1, false);
        }
        // サイドビューの 銃: うつ 仲間の 手もとで 光って、弾が よこに とび、敵の ところで 火花が はじける (engine.js の sideGun / drawSideGun と おなじ)
        static readonly float[] GUN_DY = { 0, -4, 3, -2, 4, -3 }, GUN_SP = { -10, -5, 0, 5, 10 };
        void SideGun(string g, FxT t, JV m, float x, float y)
        {
            var L = SideLay(Party.IndexOf(m), Party.Count); double hitMs = t.hit * 1000.0 / t.fps, T = Math.Min(90, hitMs), off = hitMs - T;
            var ts = (t.shots ?? new[] { 0 }).Select(fr => off + fr * 1000.0 / t.fps).ToArray(); var b1 = B; foreach (var ms in ts) _ = SeLater(b1, t.se, ms);
            B.fx.Add(new Fx { k = "x:" + g, sg = g, ts = ts, T = T, gk = L.hh / 28f, mx = L.x - 16 - L.hh * 0.5f, my = L.y - L.hh * 0.6f, x = x, y = y, t0 = Now, d = ts[ts.Length - 1] + T + 300 });
        }
        static void Sq(float x, float y, float s, string hex, float a) { if (a > 0) Gfx.Rect(x - s / 2, y - s / 2, s, s, Gfx.Hex(hex, Mathf.Clamp01(a))); }
        void DrawSideGun(Fx f, double now)
        {
            float k = f.gk; double T = f.T;
            for (int j = 0; j < f.ts.Length; j++)
            {
                double el = now - f.t0 - f.ts[j]; if (el < 0) continue;
                if (el < 80) { float a = 1 - (float)el / 80, big = f.sg == "gunshot" ? 1.5f : 1; for (int i = 0; i < 9 * big; i++) Sq(f.mx - i * k, f.my, (4 - i * 0.35f / big) * k, i < 2 ? "#ffffff" : "#ffd040", a); for (int i = 1; i < 4; i++) { Sq(f.mx, f.my - i * k, (2.4f - i * 0.5f) * k, "#ffe070", a); Sq(f.mx, f.my + i * k, (2.4f - i * 0.5f) * k, "#ffe070", a); Sq(f.mx + i * k, f.my, (2 - i * 0.4f) * k, "#ffe070", a); } Sq(f.mx, f.my, 6 * k * big, "#fff0a0", a * 0.35f); }
                var pel = f.sg == "gunshot" ? GUN_SP : new[] { f.sg == "gunmach" ? GUN_DY[j % 6] : 0f };
                for (int pi = 0; pi < pel.Length; pi++)
                {
                    float ex = f.x + (f.sg == "gunshot" ? (pi % 2 == 1 ? 4 : -2) * k : 0), ey = f.y + pel[pi] * k;
                    if (el < T) { float q = (float)(el / T), q0 = Math.Max(0, q - 0.4f); const int N = 10; for (int i = 0; i <= N; i++) { float u = q0 + (q - q0) * i / N, px = f.mx + (ex - f.mx) * u, py = f.my + (ey - f.my) * u; Sq(px, py, 3.2f * k, "#ff9a30", 0.25f * i / N); Sq(px, py, (i == N ? 2.2f : 1.4f) * k, i == N ? "#ffffff" : "#ffe680", 0.4f + 0.6f * i / N); } }
                    else if (el < T + 280)
                    {
                        float q = (float)((el - T) / 280), a = 1 - q; if (q < 0.25f) Sq(ex, ey, (7 - q * 12) * k, "#ffffff", (1 - q * 4) * 0.9f); Sq(ex, ey, (5 + q * 6) * k, "#ff8a20", a * 0.3f);
                        for (int r = 0; r < 8; r++) { float an = r * Mathf.PI / 4 + j, len = (3 + q * 11) * k; for (int i = 0; i < 4; i++) { float u = len * (0.4f + i * 0.2f); Sq(ex + Mathf.Cos(an) * u, ey + Mathf.Sin(an) * u, (1.8f - i * 0.3f) * k, i < 2 ? "#fff3a0" : "#ff9a30", a); } }
                    }
                }
            }
        }
        async Task HitLater(object bb, float x, float y, double ms) { await Sleep(ms); if (B != null && ReferenceEquals(B, bb)) AddFx("x:hit3", x, y, 40); }
        // なげる エフェクト: もとの 画面の 道すじを、下 (なげる 人) から 敵を とおる ように のばして えがく (engine.js の drawThr と おなじ)
        void DrawThr(Fx f, double now)
        {
            if (f.im == null || !FXT.TryGetValue(f.k.Substring(2), out var t)) return; int i = Math.Min(t.n - 1, (int)Math.Floor((now - f.t0) / 1000 * t.fps)), h = t.hit;
            float px = t.path[i * 2], py = t.path[i * 2 + 1], p0 = t.path[1], ph = t.path[h * 2 + 1];
            float w = t.stay && i >= h ? 1 : i <= h ? Mathf.Sin(Mathf.PI / 2 * i / h) : Mathf.Sin(Mathf.PI / 2 * (t.n - 1 - i) / (t.n - 1 - h)), by = Math.Min(H - 8, BFY + 30), sx = W / 960f;
            float x = f.all ? f.cx + (px - f.pm) * f.sxa : W / 2f + (px - 480) * sx * 0.9f + (f.x - W / 2f) * w, y = by + (py - p0) * (by - f.y) / (p0 - ph);
            float cw = f.im.width / 8f, sz = Math.Max(14, t.sz * sx); // sz: 画面 (960×540) での 大きさ
            Gfx.Img(f.im, (i % 8) * cw, (i / 8) * cw, cw, cw, x - sz / 2, y - sz / 2, sz, sz, 1, false);
        }
        // 敵全体を よこぎる なげる エフェクト: 敵の 列に あわせて 道すじを のばし、それぞれの 敵に あたる 時間 (ミリ秒) を かえす (engine.js の fxAll と おなじ)
        List<double> FxAll(string k, List<BEn> tgs)
        {
            var t = FXT[k.Substring(2)];
            if (!t.multi) AU.SE("throw");
            if (t.multi) { var rr = new List<double>(); var b0 = B; int j = 0; foreach (var b in tgs) { double off = j++ * 90, ms = off + t.hit * 1000.0 / t.fps; _ = ThrLater(b0, k, b.x, b.cy, off); _ = HitLater(b0, b.x, b.cy, ms); rr.Add(ms); } return rr; }
            float L = tgs[0].x, Rx = tgs[tgs.Count - 1].x, xa = t.path[t.a * 2], xz = t.path[t.z * 2], pm = (xa + xz) / 2, sxa = Math.Max(W * 0.9f / 960, (Rx - L + 40) / (xz - xa)), cx = (L + Rx) / 2, ty = tgs.Average(b => b.cy);
            B.fx.Add(new Fx { k = k, im = G.PC("fx_" + FxFile(k.Substring(2))), thr = true, all = true, cx = cx, pm = pm, sxa = sxa, x = cx, y = ty, t0 = Now, d = t.n * 1000.0 / t.fps });
            var r = new List<double>(); var bb = B;
            foreach (var b in tgs) { int bi = t.a; for (int i = t.a; i <= t.z; i++) if (Math.Abs(cx + (t.path[i * 2] - pm) * sxa - b.x) < Math.Abs(cx + (t.path[bi * 2] - pm) * sxa - b.x)) bi = i; double ms = bi * 1000.0 / t.fps; _ = HitLater(bb, b.x, b.cy, ms); r.Add(ms); }
            return r;
        }
        // サイドビュー: 仲間を 右に ななめに ならべる (engine.js の sideLay / pose / drawSide と おなじ)
        bool SIDE => P["bview"].S == "side";
        static readonly HashSet<string> PBT = new HashSet<string> { "ren", "mizuki", "hayato", "himari", "rei", "kotone", "tsubaki", "sora", "yamato", "luna", "bartender", "fairy", "rosewitch", "maskman", "darkangel", "ponyschool", "bobreader", "gyaru", "cafegirl", "detective", "violetglass", "redhood", "denimboy", "silvercape", "karategirl", "flowerbell", "elfarcher", "drillojou", "fudaboy", "lockgoggle", "deerhealer", "dragonpost", "demonqueen", "monoclebutler", "sunknight", "daisyarcher", "sparrowpunk", "richmerchant", "clockdoll", "bearshield", "peacockdancer", "sakuragasa", "micsinger", "officelady", "officeladyu", "bobstudent", "glassgunner", "starslime", "flamefox", "chestcrab", "snowowl", "thundersheep", "mushsage", "timedrake", "gearninja", "bubbleaxo", "dreamtapir", "wavespirit", "wavespirit2" };
        // 戦闘の 絵を えらべる キャラ (actor の btv に ファイル名)
        static readonly Dictionary<string, (string f, string n)[]> PBTV = new Dictionary<string, (string, string)[]> { ["karategirl"] = new[] { ("", "空手着"), ("karategirl_bt2", "制服") } };
        (float x, float y, float hh) SideLay(int i, int n) { bool pt = BPort; float hh = pt ? 42 : 28, sp = pt ? 19 : 14; return (Mathf.Round(W * 0.8f + i * 5 - (n - 1) * 2), Mathf.Round(BFY + 2 - (n - 1 - i) * sp), hh); }
        readonly Dictionary<JV, (int p, double t)> poses = new Dictionary<JV, (int, double)>();
        void Pose(JV m, int p, double ms) { if (B != null) poses[m] = (p, Now + ms); }
        void DrawSide()
        {
            int n = Party.Count; double now = Now;
            for (int i = 0; i < n; i++)
            {
                var m = Party[i]; var a = A(m["a"].S); string spr = a != null ? a["spr"].S : "", k = spr.StartsWith("pc:") ? spr.Substring(3).Split('#')[0] : ""; var L = SideLay(i, n);
                int p = m["hp"].I <= 0 ? 4 : poses.TryGetValue(m, out var ps) && ps.t > now ? ps.p : 0; float x = L.x, y = L.y; if (B.win > 0 && m["hp"].I > 0) { p = -1; y -= Mathf.Abs(Mathf.Sin((float)(now - B.win) / 160)) * 5; } else if ((p > 0 && p < 3) || B.act == i || B.doer == (object)m) x -= 16; if (p == 3) x += Mathf.Sin((float)now / 25) * 2;
                var bt = k != "" && PBT.Contains(k) ? G.PC(a["btv"].S != "" && PBTV.TryGetValue(k, out var bvs) && bvs.Any(q => q.f == a["btv"].S) ? a["btv"].S : k + "_bt") : null; var wk = k != "" ? G.PC(k) : null;
                if (p < 0) p = bt != null && bt.width >= 960 ? 5 : 2;   // 勝ちポーズ: 6コマめが あれば それ
                if (bt != null) { float hh = L.hh * 1.25f; Gfx.Img(bt, p * 160, 0, 160, 160, x - hh / 2, y - hh, hh, hh, 1, false); }
                else if (wk != null) { float hh = L.hh * 0.9f, ww = hh * 0.75f; Gfx.Img(wk, 96, 128, 96, 128, x - ww / 2, y - hh, ww, hh, p == 4 ? 0.5f : 1, false); }
            }
        }
        // サイドビューの 下の まど: 左に 敵の 名前、右に 仲間の 名前・HP・MP の 一覧 (engine.js の sideBox / drawSideStat と おなじ)
        (float lh, float hh, float y0, float xr, float wr) SideBox() { int n = Party.Count; float lh = 10, hh = Math.Max(46, n * lh + 8), xr = Mathf.Round(W * 0.4f); return (lh, hh, H - hh - 4, xr, W - 4 - xr); }
        static string Fit(string s, float w, float size) { if (Gfx.Measure(s, size) <= w) return s; while (s.Length > 1 && Gfx.Measure(s + "…", size) > w) s = s.Substring(0, s.Length - 1); return s + "…"; }
        void DrawSideStat(int hi)
        {
            var (lh, hh, y0, xr, wr) = SideBox();
            if (B.act < 0)
            {
                Gfx.Box(4, y0, xr - 6, hh); var cnt = new List<(string n, int k)>();
                foreach (var b in B.en) { if (b.hp <= 0 || b.dead > 0) continue; int j = cnt.FindIndex(z => z.n == b.name); if (j < 0) cnt.Add((b.name, 1)); else cnt[j] = (b.name, cnt[j].k + 1); }
                for (int i = 0; i < cnt.Count && i < (int)((hh - 6) / lh); i++) { Tx(Fit(cnt[i].n, xr - 38, 9), 10, y0 + 5 + i * lh, "#ffffff", 9); if (cnt[i].k > 1) Tx("×" + cnt[i].k, xr - 8, y0 + 5 + i * lh, "#ffffff", 9, 2); }
            }
            Gfx.Box(xr, y0, wr, hh);
            for (int i = 0; i < Party.Count; i++)
            {
                var m = Party[i]; var s = StatOf(m); float y = y0 + 5 + i * lh; bool dead = m["hp"].I <= 0; string col = dead ? "#ff7a7a" : m["hp"].I < s.hp / 4f ? "#ffd23a" : "#ffffff";
                if (i == hi || B.act == i) Gfx.Rect(xr + 3, y - 1, wr - 6, lh, "#ffe680", 0.22f);
                Tx(Fit(s.name, wr * 0.36f, 9), xr + 6, y, col, 9);
                Tx($"{m["hp"].I}/{s.hp}", xr + wr * 0.6f, y, col, 9, 2); Tx(m["mp"].I.ToString(), xr + wr * 0.71f, y, "#a8d8ff", 9, 2);
                { float g = B.atb != null && B.atb.TryGetValue(m, out var gv) ? Mathf.Min(1, (float)gv) : 0, gx = xr + wr * 0.74f, gw = wr * 0.26f - 7; Gfx.Rect(gx, y + 2, gw, 5, "#0c0c20"); Gfx.Rect(gx + 0.5f, y + 2.5f, (gw - 1) * g, 4, dead ? "#555555" : g >= 1 ? "#ffe680" : "#58b8ff"); Gfx.Frame(gx, y + 2, gw, 5, new Color(1, 1, 1, 0.6f), 0.6f); }
                if (!dead) { var IL = StIcons(m); if (IL.Count > 0) DrawIcons(IL, xr + wr * 0.37f, y - 1, 0); }
            }
        }

        // 時間ゲージ (サイドビュー): すばやさで ゲージが たまり、たまった 人から 行動する。コマンドを えらぶ あいだと 行動中は とまる (engine.js の atbLoop と おなじ)
        const double ATB_SEC = 2.2;
        async Task<string> AtbLoop(UIEl pw, Func<string, double, Task> say, bool canRun)
        {
            var G = B.atb = new Dictionary<object, double>();
            List<object> All() { var l = new List<object>(); foreach (var m in Party) if (m["hp"].I > 0) l.Add(m); foreach (var b in B.en) if (b.hp > 0) l.Add(b); return l; }
            double SpdOf(object x) => Math.Max(1, x is BEn be ? Math.Max(1, be.e["spd"].D) * Bm(be, "spd") : StatOf((JV)x).spd * Bm(x, "spd"));
            double Gv(object x) => G.TryGetValue(x, out var v) ? v : 0;
            B.spdOf = SpdOf; B.atbCur = null;
            foreach (var m in Party) G[m] = B.pre == "p" ? 1 : B.pre == "e" ? 0 : 0.2 + Rand() * 0.5;
            foreach (var b in B.en) G[b] = B.pre == "e" ? 1 : B.pre == "p" ? 0 : Rand() * 0.4;
            B.turn = 1; int acts = 0;
            for (;;)
            {
                if (dbgWin) { foreach (var b0 in B.en) b0.hp = 0; await say("テスト: 敵を ぜんぶ たおした！", 500); return "win"; }
                if (SIM && B.turn > 60) return "draw";
                var L = All(); if (L.Count == 0) return "lose";
                double avg = L.Average(SpdOf); double Rate(object x) => SpdOf(x) / avg / ATB_SEC;
                object ready = L.FirstOrDefault(x => Gv(x) >= 1);
                if (ready == null)
                {
                    if (SIM) { double need = L.Min(x => (1 - Gv(x)) / Rate(x)); foreach (var x in L) G[x] = Math.Min(1, Gv(x) + need * Rate(x)); ready = L.OrderBy(x => 1 - Gv(x)).First(); }
                    else
                    {
                        B.text = ""; double last = Now;
                        while (ready == null) { await Sleep(30); double now = Now, dt = Math.Min(0.1, (now - last) / 1000) * (fast ? 3 : 1); last = now; L = All(); foreach (var x in L) G[x] = Math.Min(1, Gv(x) + dt * Rate(x)); ready = L.FirstOrDefault(x => Gv(x) >= 1); }
                    }
                }
                G[ready] = 0; B.atbCur = ready;
                if (ready is JV m)
                {
                    int i = Party.IndexOf(m); m["guard"] = false; Act a;
                    if (autoBat || IsAuto(m)) a = new Act { t = "auto" };
                    else { AU.SE("cursor"); B.act = i; pw.hi = i; B.text = $"{StatOf(m).name}は どうする？"; do a = await PartyCmd(m, canRun); while (a == null); B.act = -1; pw.hi = -1; }
                    if (a.t == "run") { await say($"{Leader()}たちは にげだした！", 500); if (dbgRun || Rand() < 0.6) { AU.SE("run"); await say("うまく にげきれた！", 700); return "run"; } await say("しかし まわりこまれてしまった！", 800); }
                    else { if (a.t == "guard") m["guard"] = true; B.doer = m; if (await AilBefore(m, say)) await DoAct(m, a, say); B.doer = null; }
                    await AilAfter(m, say);
                }
                else
                {
                    var b = (BEn)ready; if (b.brkT > 0) await say($"{b.name}は くずれて うごけない！", 450); else if (await AilBefore(b, say)) await EnemyAct(b, say);
                    await AilAfter(b, say);
                }
                B.atbCur = null; await AutoTrans(say);
                if (B.en.All(b => b.hp <= 0)) return "win";
                if (dbgGod) foreach (var m0 in Party) if (m0["hp"].I <= 0) m0["hp"] = 1;
                if (Party.All(x => x["hp"].I <= 0)) { if (B.sum != null) await EndSum(say); if (Party.All(x => x["hp"].I <= 0)) return "lose"; }
                // 生きている 人数ぶん 行動したら 1ターン
                if (++acts >= All().Count)
                {
                    acts = 0;
                    if (B.sum != null && B.turn > B.sum.tn && --B.sum.t <= 0) await EndSum(say);
                    foreach (var b in B.en) if (b.brkT > 0 && B.turn >= b.brkT && b.hp > 0) { b.brkT = 0; b.bk = b.e["brk"].I; await say($"{b.name}は たちなおった。", 450); }
                    await BuffTick(say); await RegenTick(say); await FormTick(say); B.turn++;
                }
            }
        }
        // サイドビューの 敵は コマンドの まどに かくれないよう 少し 上に 立つ
        int EUP => B != null && SIDE ? 30 : 0;
        Vector2 MemXY(JV m) { if (SIDE && B != null) { var L = SideLay(Party.IndexOf(m), Party.Count); return new Vector2(L.x, L.y - L.hh * 0.7f); } int n = Party.Count; var (w, x0) = PwLay(n, true); int i = Party.IndexOf(m); return new Vector2(x0 + i * w + w / 2, 23); }
        static void DotLine(float x0, float y0, float x1, float y1, float k, string col, float sz = 2)
        {
            int n = Math.Max(1, (int)Math.Ceiling(Mathf.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0)) / 1.5f)); var c = Gfx.Hex(col);
            for (int i = 0; i <= n * k; i++) { float q = (float)i / n; Gfx.Rect(x0 + (x1 - x0) * q - sz / 2, y0 + (y1 - y0) * q - sz / 2, sz, sz, c); }
        }
        void DrawFxB()
        {
            double now = Now; B.fx.RemoveAll(f => now - f.t0 >= (f.d > 0 ? f.d : FXD[f.k]));
            foreach (var f in B.fx)
            {
                if (f.sg != null) { Gfx.Alpha = 1; DrawSideGun(f, now); continue; }
                if (f.scene) { Gfx.Alpha = 1; DrawScene(f, now); continue; }
                if (f.thr) { Gfx.Alpha = 1; DrawThr(f, now); continue; }
                if (f.d > 0) { Gfx.Alpha = 1; DrawFxImg(f.im, (float)((now - f.t0) / f.d), f.x, f.y, f.sz); continue; }
                float p = (float)((now - f.t0) / FXD[f.k]), x = f.x, y = f.y; Gfx.Alpha = p < 0.5f ? 1 : (1 - p) * 2;
                if (f.k == "slash" || f.k == "claw")
                {
                    bool cl = f.k == "claw"; float k = Mathf.Min(1, p * 2.5f);
                    for (int i = 0; i < 3; i++) { float o = (i - 1) * 7; if (cl) DotLine(x + 10 + o, y - 12, x - 8 + o, y + 12, k, "#ff5a5a", 2); else DotLine(x - 14 + o, y - 14, x + 12 + o, y + 14, k, i == 1 ? "#ffffff" : "#bfe8ff", i == 1 ? 3 : 2); }
                }
                if (f.k == "fire") { string[] cs = { "#ffe040", "#ff8a2a", "#e03a1a" }; for (int i = 0; i < 14; i++) { float a = i * 2.4f, r = p * 18, z = 4 * (1 - p) + 1; Gfx.Rect(x + Mathf.Cos(a) * r * 0.8f - z / 2, y + 8 - p * 26 - Mathf.Sin(a) * r * 0.4f - (i % 4) * 2 - z / 2, z, z, Gfx.Hex(cs[i % 3])); } }
                if (f.k == "ice") for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6 + 0.3f; var c = Gfx.Hex(i % 2 == 1 ? "#6ac8ff" : "#e8fbff"); Gfx.Rect(x + Mathf.Cos(a) * p * 24 - 1, y + Mathf.Sin(a) * p * 18 - 2, 2, 4, c); Gfx.Rect(x + Mathf.Cos(a) * p * 12 - 1, y + Mathf.Sin(a) * p * 9 - 1, 2, 2, c); }
                if (f.k == "thunder" && Mathf.FloorToInt(p * 10) % 3 != 2) { float px = x, py = 0; for (int k = 1; k <= 8; k++) { float nx = x + ((k * 37) % 7 - 3) * 3 * (k % 2 == 1 ? 1 : -1), ny = y * k / 8f; DotLine(px, py, nx, ny, 1, k % 2 == 1 ? "#fff6a0" : "#ffe040", 3); px = nx; py = ny; } }
                if (f.k == "burst") for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8, r = 4 + p * 24; Gfx.Rect(x + Mathf.Cos(a) * r - 1.5f, y + Mathf.Sin(a) * r * 0.8f - 1.5f, 3, 3, Gfx.Hex(i % 2 == 1 ? "#e0a0ff" : "#ffffff")); }
                if (f.k == "heal") for (int i = 0; i < 12; i++) { float px = x + ((i * 13) % 24) - 12, py = y + 10 - p * 22 - (i % 4) * 3; var c = Gfx.Hex(i % 3 != 0 ? "#a0ffa0" : "#ffffff"); Gfx.Rect(px - 1, py - 3, 2, 6, c); Gfx.Rect(px - 3, py - 1, 6, 2, c); }
            }
            Gfx.Alpha = 1;
        }
        void LayoutEn()
        {
            // たて長の 画面では 足もとを さげて 敵を 大きく する (engine.js の layoutEn と おなじ)
            float AW = SIDE ? Mathf.Round(W * (BPort ? 0.56f : 0.6f)) : W; int n = B.en.Count; float ek = (BPort ? 1.4f : 1) * (SIDE ? 0.62f : 1); float Sz0(BEn b) => (b.e["big"].B ? 80 : n > 3 ? 48 : 64) * ek;
            float fit = Math.Min(1f, (AW - 8) / (B.en.Sum(Sz0) + (n - 1) * 4)); float Sz(BEn b) => Mathf.Round(Sz0(b) * fit);
            float totalW = B.en.Sum(Sz) + (n - 1) * 4, xx = (AW - totalW) / 2; int fy = BFY - EUP;
            foreach (var b in B.en) { float w = Sz(b); b.x = xx + w / 2; b.w = w; b.cy = fy - w / 2; xx += w + 4; }
        }
        // ボスの 第2形態: HPが へったら (0%なら たおしたら) べつの 敵に すがたを かえる。おなじ 敵には 1回だけ (engine.js の formChg と おなじ)
        async Task<bool> FormChg(BEn b, Func<string, double, Task> say)
        {
            var e = b.e; string f2 = e["f2"].S; if (f2 == "") return false; int th = e["f2hp"].I;
            if (b.hp > (th > 0 ? e["hp"].I * th / 100.0 : 0)) return false;
            var e0 = EN(f2); if (b.forms == null) b.forms = new List<string> { e["id"].S }; if (e0 == null || b.forms.Contains(e0["id"].S)) return false; b.forms.Add(e0["id"].S);
            b.dead = 0; b.fl = Now; AU.SE("magic"); flashA = 0.8f; shakeT = 0.5f;
            await say(e["f2msg"].S != "" ? e["f2msg"].S.Replace("{name}", b.name) : $"{b.name}の ようすが おかしい…！", 900);
            var ne = GameData.EnemyAt(e0, B.lvOf != null ? B.lvOf(e0) : (int)e0["lv"].Or(1), EffDiff()); b.px += e["exp"].I; b.pg += e["gold"].I;
            b.e = ne; b.hp = ne["hp"].I; b.mp = ne["mp"].I; b.bk = ne["brk"].I; b.brkT = 0; b.name = ne["name"].S; b.morph = Now;
            if (!st["seen"].IsObj) st["seen"] = JV.Obj(); st["seen"][ne["id"].S] = 1; LayoutEn();
            AU.SE("enc"); flashA = 1; shakeT = 0.8f; await say($"{b.name}が すがたを あらわした！", 900); return true;
        }
        async Task HitEnemy(BEn b, int dmg, Func<string, double, Task> say, bool crit = false)
        {
            if (b.brkT > 0) dmg = (int)Round(dmg * 1.5); b.hp = Math.Max(0, b.hp - dmg); b.fl = b.sh = Now; AU.SE(crit ? "crit" : "hit"); if (crit) { flashA = 0.5f; shakeT = 0.25f; } AddPop(b.x, b.cy - 6, dmg.ToString(), crit ? "#ffe040" : "#ffffff");
            await say($"{b.name}に {dmg}の ダメージ！", 650); await WakeHit(b, say);
            if (await FormChg(b, say)) return;
            if (b.hp <= 0) { b.dead = Now; AU.SE("cancel"); await say($"{b.name}を やっつけた！", 600); }
        }
        async Task HitMember(JV m, int dmg, Func<string, double, Task> say)
        {
            if (m["guard"].B) dmg = Math.Max(1, (int)Round(dmg / 2.0));
            m["hp"] = Math.Max(dbgGod ? 1 : 0, m["hp"].I - dmg); Pose(m, 3, 450); shakeT = 0.3f; AU.SE("damage"); B.hurt = Party.IndexOf(m); Guard(ClearHurt());
            await say($"{StatOf(m).name}は {dmg}の ダメージを うけた！", 650); await WakeHit(m, say);
            if (m["hp"].I <= 0) await say($"{StatOf(m).name}は たおれた…", 700);
        }
        // 状態異常 (engine.js と おなじ)
        Dictionary<string, (string n, string col)> AILN { get { var d = new Dictionary<string, (string, string)> { { "poison", ("どく", "#c07aff") }, { "sleep", ("ねむり", "#6ab0ff") }, { "para", ("まひ", "#ffd23a") } }; if (P != null) foreach (var a in P["ails"].Items) if (a["id"].S != "") d[a["id"].S] = (a["name"].Or("?"), a["col"].Or("#ff8a8a")); return d; } }
        string NmOf(object x) => x is BEn b ? b.name : StatOf((JV)x).name;
        Ail GetAil(object x) => x is BEn b ? b.ail : (B.mAil.TryGetValue((JV)x, out var a) ? a : null);
        void SetAil(object x, Ail a) { if (x is BEn b) b.ail = a; else if (a == null) B.mAil.Remove((JV)x); else B.mAil[(JV)x] = a; }
        static int HpOf(object x) => x is BEn b ? b.hp : ((JV)x)["hp"].I;
        // 追加効果 (adds: [{ k, p, to: foe / me }])
        async Task AddsHit(JV L, object x, Func<string, double, Task> say, int dur = 0) { foreach (var q in L.Items.ToList()) if (q["k"].S != "" && q["to"].S != "me" && x != null && HpOf(x) > 0) await AddAil(x, q["k"].S, q["p"].D > 0 ? q["p"].D : 100, say, dur); }
        async Task AddsMe(JV L, object x, Func<string, double, Task> say, int dur = 0) { foreach (var q in L.Items.ToList()) if (q["k"].S != "" && q["to"].S == "me" && x != null && HpOf(x) > 0) await AddAil(x, q["k"].S, q["p"].D > 0 ? q["p"].D : 100, say, dur); }
        // dur: わざで きめた つづく ターン (0 で 状態の せってい)
        async Task AddAil(object x, string k, double pc, Func<string, double, Task> say, int dur = 0)
        {
            dur = Math.Max(0, dur);
            var D = AilDef(k);
            if (string.IsNullOrEmpty(k) || !AILN.ContainsKey(k) || HpOf(x) <= 0 || (D == null && GetAil(x) != null) || Rand() * 100 >= (pc > 0 ? pc : 50)) return;
            if (x is JV jm && !(D != null && D["good"].B)) { var g = TraitsOf(jm).FirstOrDefault(t => t["guard"].S == k || t["guard"].S == "all"); if (g != null) { await say($"{NmOf(x)}は {g["name"].S}で {AILN[k].n}を ふせいだ！", 550); return; } }
            if (D != null)
            {
                if (B == null) return; if (!sts.TryGetValue(x, out var l)) sts[x] = l = new List<St>();
                var o = l.FirstOrDefault(q => q.k == k); int tt = dur > 0 ? dur : D["t"].I; if (o != null) o.t = tt; else l.Add(new St { k = k, t = tt }); AU.SE(D["good"].B ? "lvup" : "magic");
                await say(D["msg"].S != "" ? D["msg"].S.Replace("{名前}", NmOf(x)) : $"{NmOf(x)}は {D["name"].S}に なった！", 600); return;
            }
            SetAil(x, new Ail { k = k, t = dur > 0 ? dur : k == "sleep" ? 2 + (int)Math.Floor(Rand() * 3) : k == "para" ? 2 + (int)Math.Floor(Rand() * 2) : 0 }); AU.SE("magic");
            if (B != null) { if (x is BEn be) AddFx("x:" + k, be.x, be.cy); else if (x is JV jm2) { var q = MemXY(jm2); AddFx("x:" + k, q.x, q.y); } }
            await say($"{NmOf(x)}は {(k == "poison" ? "どくに おかされた！" : k == "sleep" ? "ねむってしまった！" : "からだが しびれた！")}", 600);
        }
        async Task WakeHit(object x, Func<string, double, Task> say)
        {
            if (HpOf(x) <= 0) return; var a = GetAil(x);
            if (a != null && a.k == "sleep" && Rand() < 0.5) { SetAil(x, null); await say($"{NmOf(x)}は めをさました！", 450); }
            foreach (var s in StsOf(x).ToList()) { var D = AilDef(s.k); if (D != null && D["type"].S == "stop" && D["wake"].B && Rand() < 0.5) { StsOf(x).Remove(s); await say($"{NmOf(x)}の {D["name"].S}が なおった！", 450); } }
        }
        async Task<bool> AilBefore(object x, Func<string, double, Task> say)
        {
            foreach (var s in StsOf(x).ToList())
            {
                var D = AilDef(s.k); if (D == null) continue;
                if (D["type"].S == "stop") { await say($"{NmOf(x)}は {D["name"].S}で うごけない！", 500); return false; }
                if (D["type"].S == "half" && Rand() < 0.5) { await say($"{NmOf(x)}は {D["name"].S}で うごけない！", 550); return false; }
            }
            var a = GetAil(x); if (a == null) return true;
            if (a.k == "sleep") { if (--a.t <= 0) { SetAil(x, null); await say($"{NmOf(x)}は めをさました！", 500); return true; } await say($"{NmOf(x)}は ねむっている。", 500); return false; }
            if (a.k == "para")
            {
                bool stop = Rand() < 0.5; if (--a.t <= 0) SetAil(x, null);
                if (stop) await say($"{NmOf(x)}は からだが しびれて うごけない！", 550);
                if (GetAil(x) == null) await say($"{NmOf(x)}の しびれが とれた。", 450);
                if (stop) return false;
            }
            return true;
        }
        bool Ended() => B.en.All(q => q.hp <= 0) || Party.All(q => q["hp"].I <= 0);
        int MaxHpOf(object x) => x is BEn b ? b.e["hp"].I : StatOf((JV)x).hp;
        async Task HpTick(object x, int d, string name, Func<string, double, Task> say)
        {
            if (d < 0)
            {
                int v = Math.Min(-d, MaxHpOf(x) - HpOf(x)); if (v <= 0) return; AU.SE("heal");
                if (x is BEn hb) { hb.hp += v; AddPop(hb.x, hb.cy - 6, v.ToString(), "#7aff9a"); } else ((JV)x)["hp"] = HpOf(x) + v;
                await say($"{NmOf(x)}は {name}で HPが {v} かいふく！", 500); return;
            }
            AU.SE("damage");
            if (x is BEn b)
            {
                b.hp = Math.Max(0, b.hp - d); b.fl = b.sh = Now; AddPop(b.x, b.cy - 6, d.ToString(), "#c07aff");
                await say($"{b.name}は {name}で {d}の ダメージ！", 550);
                if (await FormChg(b, say)) return;
                if (b.hp <= 0) { b.dead = Now; AU.SE("cancel"); await say($"{b.name}を やっつけた！", 600); }
            }
            else
            {
                var m = (JV)x; m["hp"] = Math.Max(0, m["hp"].I - d); shakeT = 0.15f;
                await say($"{StatOf(m).name}は {name}で {d}の ダメージ！", 550);
                if (m["hp"].I <= 0) await say($"{StatOf(m).name}は たおれた…", 700);
            }
        }
        async Task AilAfter(object x, Func<string, double, Task> say)
        {
            var a = GetAil(x);
            if (a != null && a.k == "poison" && HpOf(x) > 0 && !Ended()) { await HpTick(x, Math.Max(1, MaxHpOf(x) / 10), "どく", say); if (a.t > 0 && --a.t <= 0 && HpOf(x) > 0) { SetAil(x, null); await say($"{NmOf(x)}の どくが きえた。", 450); } }
            foreach (var s in StsOf(x).ToList())
            {
                var D = AilDef(s.k); if (D == null) { StsOf(x).Remove(s); continue; }
                if (HpOf(x) <= 0 || Ended()) return;
                string ty = D["type"].S;
                if (ty == "dot" || ty == "regen") { int d = Math.Max(1, (int)Math.Floor(MaxHpOf(x) * (D["p"].D > 0 ? D["p"].D : 10) / 100)); await HpTick(x, ty == "regen" ? -d : d, D["name"].S, say); if (HpOf(x) <= 0) return; }
                if (s.t > 0 && --s.t <= 0) { StsOf(x).Remove(s); await say($"{NmOf(x)}の {D["name"].S}が {(D["good"].B ? "きれた" : "なおった")}。", 450); }
            }
        }
        async Task ClearHurt() { await Sleep(300); if (B != null) B.hurt = -1; }
        static T Alive1<T>(List<T> L, int i, Func<T, bool> ok) where T : class
        {
            if (i >= 0 && i < L.Count && ok(L[i])) return L[i];
            var a = L.Where(ok).ToList(); return a.Count > 0 ? a[(int)Math.Floor(Rand() * a.Count)] : null;
        }
        // さくせん (engine.js の TACS / aiAct と おなじ)
        public static readonly string[][] TACS = { new[] { "manual", "めいれいする", "じぶんで コマンドを えらぶ" }, new[] { "attack", "どんどん せめる", "つよい わざで こうげき" }, new[] { "balance", "バランスよく", "こうげきも かいふくも" }, new[] { "heal", "かいふく だいじ", "みんなの HPを まもる" }, new[] { "save", "MPを せつやく", "わざを つかわない" } };
        // オート戦闘: Tab キーで オン・オフ。オンの あいだは 全員 自動で たたかう (B で とめる)
        bool autoBat;
        void SetAuto(bool f)
        {
            autoBat = f; AU.SE(f ? "ok" : "cancel");
            if (f && B != null && mode == "battle" && waiters.Count > 0) { var w = waiters[0]; waiters.RemoveAt(0); w.tcs.TrySetResult("b"); }
        }
        void ToggleAuto() { if (P == null || P["noAuto"].B) return; SetAuto(!autoBat); }
        static bool IsAuto(JV m) => m["tac"].S != "" && m["tac"].S != "manual";
        Act AiAct(JV m)
        {
            string tac = IsAuto(m) ? m["tac"].S : "balance"; var ens = B.en.Select((b, i) => (b, i)).Where(x => x.b.hp > 0).ToList(); if (ens.Count == 0) return new Act { t = "guard" };
            var L = tac == "save" || Sealed(m) ? new List<JV>() : SkillsOf(m).Where(k => CanUse(m, k)).ToList(); var al = Party.Where(x => x["hp"].I > 0).ToList();
            int weak = ens.OrderBy(x => x.b.hp).First().i, rndE = ens[(int)Math.Floor(Rand() * ens.Count)].i;
            if (tac == "heal" || tac == "balance")
            {
                var rv = L.FirstOrDefault(k => k["kind"].S == "revive"); var dd = Party.FirstOrDefault(x => x["hp"].I <= 0); if (rv != null && dd != null) return new Act { t = "skill", s = rv, tg = Party.IndexOf(dd) };
                double th = tac == "heal" ? 0.6 : 0.35; var H2 = al.Where(x => x["hp"].I < StatOf(x).hp * th).ToList();
                var ha = L.FirstOrDefault(k => k["kind"].S == "healall"); var h1 = L.Where(k => k["kind"].S == "heal").OrderByDescending(k => k["power"].I).FirstOrDefault();
                if (H2.Count >= 2 && ha != null) return new Act { t = "skill", s = ha, tg = -1 };
                if (H2.Count > 0 && (h1 != null || ha != null)) { var x = H2.OrderBy(q => (double)q["hp"].I / StatOf(q).hp).First(); return h1 != null ? new Act { t = "skill", s = h1, tg = Party.IndexOf(x) } : new Act { t = "skill", s = ha, tg = -1 }; }
                var cu = L.FirstOrDefault(k => k["kind"].S == "cure"); var sick = al.FirstOrDefault(x => BadOf(x));
                if (cu != null && sick != null && (tac == "heal" || Rand() < 0.6)) return new Act { t = "skill", s = cu, tg = Party.IndexOf(sick) };
            }
            var tf = L.FirstOrDefault(k => k["kind"].S == "trans"); if (tf != null && tac != "heal" && Rand() < 0.5) return new Act { t = "skill", s = tf, tg = -1 };
            var atks = L.Where(k => k["kind"].S == "atk" || k["kind"].S == "all").OrderByDescending(k => k["power"].I * (k["kind"].S == "all" ? ens.Count : 1)).ToList();
            var bufs = L.Where(k => k["kind"].S.Contains("buff")).ToList();
            if (tac == "balance" && bufs.Count > 0 && Rand() < 0.15) { var k = bufs[(int)Math.Floor(Rand() * bufs.Count)]; string kd = k["kind"].S; return new Act { t = "skill", s = k, tg = kd == "buff" ? Party.IndexOf(m) : kd == "debuff" ? rndE : -1 }; }
            double pAtk = tac == "attack" ? 0.75 : tac == "balance" ? 0.35 : 0;
            if (atks.Count > 0 && Rand() < pAtk) { var k = atks[0]; return new Act { t = "skill", s = k, tg = k["kind"].S == "all" ? -1 : weak }; }
            return new Act { t = "atk", tg = tac == "attack" ? weak : rndE };
        }
        // HPが へったら じどうで 変身 (わざの autoHp)。1回の 戦闘で 1回
        async Task AutoTrans(Func<string, double, Task> say)
        {
            if (B == null) return;
            foreach (var m in Party.ToList())
            {
                if (m["hp"].I <= 0 || FormOf(m) != null) continue; var s0 = StatOf(m);
                var sk = SkillsAll(m).FirstOrDefault(k => k["kind"].S == "trans" && k["autoHp"].I > 0 && m["hp"].I <= s0.hp * k["autoHp"].D / 100 && !transUsed.Contains(m["a"].S + ":" + k["id"].S)); if (sk == null) continue;
                forms[m] = new Form { sk = sk, t = sk["tt"].I }; transUsed.Add(m["a"].S + ":" + sk["id"].S); string fk = FxKey(sk); { var q = MemXY(m); AddFx(fk == "none" ? "x:up1" : fk, q.x, q.y); } AU.SE("lvup"); flashA = 0.6f;
                if (sk["thp"].D > 0) { var s2 = StatOf(m); m["hp"] = Math.Min(s2.hp, m["hp"].I + (int)Round(s2.hp * sk["thp"].D / 100)); }
                await say(sk["tname"].S != "" ? $"{s0.name}は {sk["tname"].S}に へんしんした！" : $"{s0.name}の ちからが めざめた！", 900);
            }
        }
        async Task DoAct(JV m, Act a, Func<string, double, Task> say)
        {
            if (a.t == "auto") a = AiAct(m);
            var s = StatOf(m);
            if (a.t == "guard") { { var q = MemXY(m); AddFx("x:guard1", q.x, q.y); } AU.SE("shield"); await say($"{s.name}は みをまもっている。", 500); return; }
            if (a.t == "atk")
            {
                await say($"{s.name}の こうげき！", 380); var TR = TraitsOf(m); bool bare = IsBare(m); var ws = GearOf(m).Where(g => g["kind"].S == "weapon").ToList(); bool dw = DualOf(m) && ws.Count >= 2; int wsum = ws.Sum(g => g["val"].I); int n = dw || TR.Any(t => t["dbl"].B || (t["bareDbl"].B && bare)) ? 2 : 1; string elw = TR.Select(t => t["elw"].S).FirstOrDefault(x => x != "") ?? ""; var ailT = TR.FirstOrDefault(t => t["ailA"].S != ""); var gA = JV.Arr(); foreach (var t in TR) foreach (var q in t["adds"].Items) gA.Add(q);
                for (int h = 0; h < n; h++)
                {
                    // 敵全体を よこぎる 武器 (ブーメラン 全体): 1かい なげて、とおった 敵 みんなに 0.7ばいの ダメージ
                    Pose(m, 1, 700); string K = AtkFx(m, dw && h < ws.Count ? ws[h] : null);
                    if (K != null && K.StartsWith("x:") && FXT.TryGetValue(K.Substring(2), out var TA) && TA.all)
                    {
                        var tgs = B.en.Where(x => x.hp > 0).OrderBy(x => x.x).ToList(); if (tgs.Count == 0) return; if (h > 0) await say(dw ? $"{s.name}の ひだり手の こうげき！" : $"{s.name}の 2かいめの こうげき！", 300);
                        var ld = FxAll(K, tgs); await Sleep(ld.Max() + 150);
                        foreach (var b2 in tgs)
                        {
                            if (b2.hp <= 0) continue; if (Rand() < 0.05) { AU.SE("miss"); await say($"ミス！ {b2.name}は ひらりと かわした！", 500); continue; }
                            bool crit2 = Rand() < 1 / 14.0 + (TSum(m, "crit") + (bare ? TSum(m, "bareC") : 0)) / 100; double em2 = ElMul(b2.e, elw), _nw2 = NoteWeakD(b2, elw, ElMul(b2.e, elw)), sa2 = (dw && h < ws.Count ? s.atk - wsum + ws[h]["val"].I : s.atk) * Bm(m, "atk");
                            double dd2 = P["atkF"].S != "" ? Fdmg(P["atkF"].S, JV.Null, FcM(m), FcE(b2)) : double.NaN; if (double.IsNaN(dd2)) dd2 = (sa2 - b2.e["def"].D * Bm(b2, "def") * 0.5) * Rnd(0.85, 1.15);
                            if (em2 == 0) { await say($"{b2.name}には きかない！", 450); continue; } double sm2 = SlayMul(m, b2, null);
                            int d2 = Math.Max(1, (int)Round(dd2 * em2 * sm2 * EnvMul(elw) * 0.7)); if (crit2) d2 = Math.Max(d2, (int)Round(sa2 * Rnd(1.4, 1.7) * em2 * sm2 * 0.7));
                            await HitEnemy(b2, d2, say, crit2); if (em2 > 1) await BrkHit(b2, say); if (ailT != null && b2.hp > 0) await AddAil(b2, ailT["ailA"].S, ailT["ailAP"].D > 0 ? ailT["ailAP"].D : 30, say); await AddsHit(gA, b2, say); await CounterE(b2, m, say); if (m["hp"].I <= 0) return;
                        }
                        continue;
                    }
                    var b = Alive1(B.en, a.tg, x => x.hp > 0); if (b == null) return; if (h > 0) await say(dw ? $"{s.name}の ひだり手の こうげき！" : $"{s.name}の 2かいめの こうげき！", 300);
                    if (Rand() < 0.05) { AU.SE("miss"); await say($"ミス！ {b.name}は ひらりと かわした！", 600); continue; }
                    bool crit = Rand() < 1 / 14.0 + (TSum(m, "crit") + (bare ? TSum(m, "bareC") : 0)) / 100; double em = ElMul(b.e, elw), _nw = NoteWeakD(b, elw, ElMul(b.e, elw)), sa = (dw && h < ws.Count ? s.atk - wsum + ws[h]["val"].I : s.atk) * Bm(m, "atk");
                    double dd = P["atkF"].S != "" ? Fdmg(P["atkF"].S, JV.Null, FcM(m), FcE(b)) : double.NaN; if (double.IsNaN(dd)) dd = (sa - b.e["def"].D * Bm(b, "def") * 0.5) * Rnd(0.85, 1.15);
                    if (em == 0) { AddFx(AtkFx(m, dw && h < ws.Count ? ws[h] : null), b.x, b.cy); await say($"{b.name}には きかない！", 450); continue; } double sm = SlayMul(m, b, null);
                    int d = Math.Max(1, (int)Round(dd * em * sm * EnvMul(elw))); if (crit) { d = Math.Max(d, (int)Round(sa * Rnd(1.4, 1.7) * em * sm)); await say("かいしんの いちげき！", 400); }
                    { var ak = AtkFx(m, dw && h < ws.Count ? ws[h] : null); var ase = AtkSE(ak); if (ase != null) AU.SE(ase); AddFx(ak, b.x, b.cy); await Sleep(200 + FxLead(ak)); }
                    if (em > 1) await say("こうかは ばつぐんだ！", 400); else if (em < 1) await say($"{b.name}には あまり きかない…", 400);
                    await HitEnemy(b, d, say, crit); if (em > 1) await BrkHit(b, say); if (ailT != null && b.hp > 0) await AddAil(b, ailT["ailA"].S, ailT["ailAP"].D > 0 ? ailT["ailAP"].D : 30, say); await AddsHit(gA, b, say); await CounterE(b, m, say); if (m["hp"].I <= 0) return;
                }
                await AddsMe(gA, m, say);
                return;
            }
            if (a.t == "item")
            {
                var it = IT(a.id); if (it == null || !(st["items"][a.id].I > 0)) return;
                if (!it["keep"].B) st["items"][a.id] = st["items"][a.id].I - 1; await say($"{s.name}は {it["name"].S}を つかった！", 450);
                if (it["iscope"].S == "all")
                {
                    var IL = Party.Where(x => it["kind"].S == "revive" ? x["hp"].I <= 0 : x["hp"].I > 0 && (it["kind"].S != "cure" || BadOf(x))).ToList();
                    if (IL.Count == 0) { await say("なにも おこらなかった。", 500); return; }
                    foreach (var x in IL) await ItemOn(it, x, say); return;
                }
                await ItemOn(it, Party[Math.Max(0, Math.Min(Party.Count - 1, a.tg))], say); return;
            }
            if (a.t == "skill") await SkillDo(m, a, say, s);
        }
        async Task ItemOn(JV it, JV tm, Func<string, double, Task> say)
        {
            {
                var ts = StatOf(tm); string kind = it["kind"].S;
                if (kind == "revive")
                {
                    if (tm["hp"].I > 0) { await say("なにも おこらなかった。", 500); return; }
                    tm["hp"] = Math.Max(1, (int)Round(ts.hp * it["val"].Or(50) / 100)); AU.SE("heal"); { var q = MemXY(tm); AddFx("x:light2", q.x, q.y); } await say($"{ts.name}は いきかえった！", 700); return;
                }
                if (tm["hp"].I <= 0) { await say("なにも おこらなかった。", 500); return; }
                if (kind == "cure") { if (!BadOf(tm)) { await say("なにも おこらなかった。", 500); return; } CureX(tm); AU.SE("heal"); { var q = MemXY(tm); AddFx("x:loot3", q.x, q.y); } await say($"{ts.name}の 状態異常が なおった！", 650); return; }
                if (kind == "mp") { tm["mp"] = Math.Min(ts.mp, tm["mp"].I + it["val"].I); AU.SE("heal"); { var q = MemXY(tm); AddFx("x:heal3", q.x, q.y); } await say($"{ts.name}の MPが かいふくした！", 650); return; }
                tm["hp"] = Math.Min(ts.hp, tm["hp"].I + it["val"].I); AU.SE("heal"); { var q = MemXY(tm); AddFx("x:heal1", q.x, q.y); } await say($"{ts.name}の HPが {it["val"].I} かいふくした！", 650); return;
            }
        }
        async Task SkillDo(JV m, Act a, Func<string, double, Task> say, Stat s)
        {
            {
                if (Sealed(m)) { await say($"{s.name}は わざを ふうじられている！", 500); return; }
                var sk = a.s; if (sk["rand"].B || a.tg == -2) { var al = Enumerable.Range(0, B.en.Count).Where(i => B.en[i].hp > 0).ToList(); a.tg = al.Count > 0 ? al[(int)(Rand() * al.Count) % al.Count] : 0; }
                int mc = MpCost(m, sk); if (m["mp"].I < mc) { await say($"{s.name}は MPが たりない！", 500); return; }
                if (sk["hpc"].I > 0 && m["hp"].I <= sk["hpc"].I) { await say($"{s.name}は HPが たりない！", 500); return; }
                m["mp"] = m["mp"].I - mc; if (sk["hpc"].I > 0) m["hp"] = m["hp"].I - sk["hpc"].I;
                bool phys = sk["phys"].B; string kind = sk["kind"].S; double pw = sk["power"].D; string f = sk["f"].S;
                var pt = Partner(m, sk); if (pt != null && sk["wmp"].B) pt["mp"] = Math.Max(0, pt["mp"].I - sk["mp"].I);
                await say(pt != null ? $"{s.name}と {StatOf(pt).name}の {sk["name"].S}！" : $"{s.name}は {sk["name"].S}を となえた！", 450); string fk = FxKey(sk); Pose(m, phys ? 1 : 2, 900); AU.SE(phys ? "crit" : FxSE(fk)); flashA = phys ? 0 : 0.35f;
                if (kind == "trans")
                {
                    if (FormOf(m) != null) { await say("しかし なにも おこらなかった。", 500); return; }
                    forms[m] = new Form { sk = sk, t = sk["tt"].I }; transUsed.Add(m["a"].S + ":" + sk["id"].S); { var q = MemXY(m); AddFx(fk == "none" ? "x:up1" : fk, q.x, q.y); } AU.SE("lvup");
                    if (sk["thp"].D > 0) { var s2 = StatOf(m); m["hp"] = Math.Min(s2.hp, m["hp"].I + (int)Round(s2.hp * sk["thp"].D / 100)); }
                    await say(sk["tname"].S != "" ? $"{s.name}は {sk["tname"].S}に なった！" : $"{s.name}の ちからが みなぎった！", 800); return;
                }
                if (IsBuff(sk))
                {
                    var L = kind == "buff" ? new List<object> { a.tg >= 0 && a.tg < Party.Count ? Party[a.tg] : m } : kind == "buffall" ? Party.Where(x => x["hp"].I > 0).Cast<object>().ToList()
                        : kind == "debuff" ? new[] { Alive1(B.en, a.tg, x => x.hp > 0) }.Where(x => x != null).Cast<object>().ToList() : B.en.Where(x => x.hp > 0).Cast<object>().ToList();
                    await DoBuff(sk, L, fk, say); return;
                }
                if (kind == "summon")
                {
                    var e0 = EN(sk["sum"].S); var sm = B.sum == null && e0 != null ? NewMember("@" + e0["id"].S, Math.Max((int)e0["lv"].Or(1), m["lv"].I)) : null;
                    if (sm == null) { await say("しかし なにも おこらなかった。", 500); return; }
                    sm["tac"] = "manual"; B.sum = new Summon { tn = B.turn, m = sm, saved = st["party"], t = Math.Max(1, sk["sumT"].I > 0 ? sk["sumT"].I : 3), name = StatOf(sm).name };
                    AddFx(fk == "none" ? "x:light2" : fk, W / 2, 60); AU.SE("lvup"); flashA = 0.6f; await say($"{s.name}は {B.sum.name}を よびだした！", 700);
                    st["party"] = JV.Arr(new[] { sm }); await say($"なかまは うしろに さがった。\n{B.sum.name}が {B.sum.t}ターン たたかう！", 1000); return;
                }
                if (kind == "steal")
                {
                    var sb = Alive1(B.en, a.tg, x => x.hp > 0); if (sb == null) return; if (fk != "none") AddFx(fk, sb.x, sb.cy); await Sleep(200); var sit = IT(sb.e["steal"].S);
                    if (sit == null || sb.stolen) { await say($"{sb.name}は なにも もっていない。", 500); return; }
                    if (Rand() * 100 < (sb.e["stealP"].D > 0 ? sb.e["stealP"].D : 50) + sk["power"].D) { sb.stolen = true; st["items"][sit["id"].S] = st["items"][sit["id"].S].I + 1; AU.SE("item"); await say($"{sb.name}から {sit["name"].S}を ぬすんだ！", 600); return; }
                    AU.SE("miss"); await say("ぬすめなかった…", 500); return;
                }
                if (kind == "atk" || kind == "all")
                {
                    var L = kind == "all" ? B.en.Where(b => b.hp > 0).ToList() : new[] { Alive1(B.en, a.tg, x => x.hp > 0) }.Where(x => x != null).ToList();
                    foreach (var b in L) AddFx(fk, b.x, b.cy); if (L.Count > 0 && fk != "none") await Sleep(260);
                    string el = ElOf(sk); int hits = Math.Max(1, Math.Min(9, sk["hits"].I > 0 ? sk["hits"].I : 1)); bool pierce = sk["pierce"].B; int got = 0;
                    for (int h = 0; h < hits; h++) foreach (var b0 in L)
                    {
                        var b = h > 0 && kind == "atk" ? Alive1(B.en, a.tg, x => x.hp > 0) : b0; if (b == null || b.hp <= 0) continue; if (h > 0) { AddFx(fk, b.x, b.cy); await Sleep(160); }
                        double em = ElMul(b.e, el), _nw = NoteWeakD(b, el, ElMul(b.e, el)), sa = phys ? s.atk * Bm(m, "atk") : s.mat * Bm(m, "mat"), bd = pierce ? 0 : phys ? b.e["def"].D * Bm(b, "def") : GameData.EMdf(b.e) * Bm(b, "mdf");
                        double dd = f != "" ? Fdmg(f, sk["fv"], FcM(m), FcE(b, pierce)) : double.NaN;
                        if (double.IsNaN(dd)) dd = phys ? (sa + pw - bd * 0.5) * Rnd(0.9, 1.1) : (pw * (1 + 0.05 * (m["lv"].I - 1)) + sa * 0.15 - bd * 0.25) * Rnd(0.9, 1.1);
                        if (em == 0) { await say($"{b.name}には きかない！", 450); continue; } int d = Math.Max(1, (int)Round(dd * em * SlayMul(m, b, sk) * EnvMul(el)));
                        if (pw > 0 || f != "") { if (em > 1) await say("こうかは ばつぐんだ！", 450); else if (em < 1) await say($"{b.name}には あまり きかない…", 450); await HitEnemy(b, d, say, em > 1); got += d; if (em > 1) await BrkHit(b, say); }
                        await AddAil(b, sk["ail"].S, sk["ailP"].D, say, sk["dur"].I); await AddsHit(sk["adds"], b, say, sk["dur"].I);
                    }
                    await AddsMe(sk["adds"], m, say, sk["dur"].I);
                    if (sk["drain"].D > 0 && got > 0 && m["hp"].I > 0) { int hv = (int)Round(got * sk["drain"].D / 100); m["hp"] = Math.Min(s.hp, m["hp"].I + hv); AU.SE("heal"); await say($"{s.name}は HPを {hv} すいとった！", 550); }
                    return;
                }
                if (sk["allP"].B)
                {
                    var AL = kind == "revive" ? Party.Where(x => x["hp"].I <= 0).ToList() : Party.Where(x => x["hp"].I > 0).ToList(); foreach (var x in AL) { var q = MemXY(x); AddFx(fk, q.x, q.y); }
                    if (AL.Count == 0) { await say("なにも おこらなかった。", 500); return; } await Sleep(250);
                    foreach (var x in AL)
                    {
                        string n0 = StatOf(x).name;
                        if (kind == "revive") { x["hp"] = Math.Max(1, (int)Round(StatOf(x).hp * sk["power"].Or(50) / 100)); SetAil(x, null); sts.Remove(x); await say($"{n0}は いきかえった！", 500); }
                        else if (kind == "cure") { if (BadOf(x)) { CureX(x); await say($"{n0}の 状態異常が なおった！", 450); } }
                        else { int v = SkVal(sk, m, x); x["mp"] = Math.Min(StatOf(x).mp, x["mp"].I + v); await say($"{n0}の MPが {v} かいふくした！", 450); }
                    }
                    AU.SE("heal"); return;
                }
                var tm0 = a.tg >= 0 && a.tg < Party.Count ? Party[a.tg] : m;
                if (kind == "cure")
                {
                    { var q = MemXY(tm0); AddFx(fk, q.x, q.y); }
                    if (tm0["hp"].I <= 0 || !BadOf(tm0)) { await say("なにも おこらなかった。", 500); return; }
                    CureX(tm0); AU.SE("heal"); await say($"{StatOf(tm0).name}の 状態異常が なおった！", 600); return;
                }
                if (kind == "revive")
                {
                    { var q = MemXY(tm0); AddFx(fk, q.x, q.y); }
                    if (tm0["hp"].I > 0) { await say("なにも おこらなかった。", 500); return; }
                    tm0["hp"] = Math.Max(1, (int)Round(StatOf(tm0).hp * sk["power"].Or(50) / 100)); SetAil(tm0, null); sts.Remove(tm0); AU.SE("heal"); await say($"{StatOf(tm0).name}は いきかえった！", 700); return;
                }
                if (kind == "mpheal")
                {
                    { var q = MemXY(tm0); AddFx(fk, q.x, q.y); }
                    if (tm0["hp"].I <= 0) { await say("なにも おこらなかった。", 500); return; }
                    int mv = SkVal(sk, m, tm0); tm0["mp"] = Math.Min(StatOf(tm0).mp, tm0["mp"].I + mv); AU.SE("heal"); await say($"{StatOf(tm0).name}の MPが {mv} かいふくした！", 600); return;
                }
                var T = kind == "healall" ? Party.Where(x => x["hp"].I > 0).ToList() : new List<JV> { a.tg >= 0 && a.tg < Party.Count ? Party[a.tg] : Party[0] };
                foreach (var tm in T) if (tm["hp"].I > 0) { var q = MemXY(tm); AddFx(fk, q.x, q.y); }
                foreach (var tm in T)
                {
                    if (tm["hp"].I <= 0) continue; int v = SkVal(sk, m, tm);
                    tm["hp"] = Math.Min(StatOf(tm).hp, tm["hp"].I + v); if (sk["cure"].B) CureX(tm); AU.SE("heal"); await say($"{StatOf(tm).name}の HPが {v} かいふくした！", 600); await AddsHit(sk["adds"], tm, say, sk["dur"].I);
                }
                await AddsMe(sk["adds"], m, say, sk["dur"].I);
            }
        }
        async Task EnemyAct(BEn b, Func<string, double, Task> say)
        {
            var e = b.e; var deadE = B.en.Where(x => x != b && x.hp <= 0 && x.rise <= 0).ToList();
            var sks = e["skills"].Items.Select(x => SK(x.S)).Where(s => s != null && s["kind"].S != "passive" && s["kind"].S != "steal" && s["kind"].S != "summon" && b.mp >= s["mp"].I && !(s["kind"].S == "revive" && deadE.Count == 0) && !(s["kind"].S == "trans" && (FormOf(b) != null || (s["hpU"].D > 0 && b.hp > b.e["hp"].D * s["hpU"].D / 100) || (s["once"].B && transUsed.Contains(b.name + ":" + s["id"].S))))).ToList();
            if (Sealed(b)) sks.Clear();
            // 行動パターン: 上から しらべて あてはまった ものを する
            JV RL = null;
            foreach (var r in e["acts"].Items)
            {
                int T = Math.Max(1, B.turn), v = r["v"].I; string c = r["c"].S;
                bool ok = c == "hp" ? b.hp <= e["hp"].D * (v > 0 ? v : 50) / 100 : c == "every" ? T % Math.Max(1, v > 0 ? v : 2) == 0 : c == "turn" ? T == v : c == "first" ? T == 1 : true;
                if (!ok || Rand() * 100 >= (r["p"].D > 0 ? r["p"].D : 100)) continue;
                if (r["s"].S == "" || r["s"].S == "atk") { RL = r; break; }
                var s1 = SK(r["s"].S); if (s1 != null && s1["kind"].S != "passive" && s1["kind"].S != "steal" && b.mp >= s1["mp"].I && !Sealed(b)) { RL = r; break; }
            }
            var forced = RL != null && RL["s"].S != "" && RL["s"].S != "atk" ? SK(RL["s"].S) : null;
            if (forced != null || (RL == null && sks.Count > 0 && Rand() < 0.33))
            {
                var sk = forced ?? sks[(int)Math.Floor(Rand() * sks.Count)]; b.mp -= sk["mp"].I; await say($"{b.name}は {sk["name"].S}を はなった！", 500); string fk = FxKey(sk); AU.SE(FxSE(fk)); flashA = 0.4f;
                string kind = sk["kind"].S, f = sk["f"].S;
                if (IsBuff(sk))
                {
                    var alive = Party.Where(x => x["hp"].I > 0).ToList();
                    var BL = kind == "buff" ? new List<object> { b } : kind == "buffall" ? B.en.Where(x => x.hp > 0).Cast<object>().ToList()
                        : kind == "debuff" ? (alive.Count > 0 ? new List<object> { alive[(int)Math.Floor(Rand() * alive.Count)] } : new List<object>()) : alive.Cast<object>().ToList();
                    await DoBuff(sk, BL, fk, say); return;
                }
                if (kind == "cure") { AddFx(fk, b.x, b.cy); CureX(b); AU.SE("heal"); await say($"{b.name}の 状態異常が なおった！", 600); return; }
                if (kind == "trans") { forms[b] = new Form { sk = sk, t = sk["tt"].I }; transUsed.Add(b.name + ":" + sk["id"].S); AddFx(fk == "none" ? "x:up1" : fk, b.x, b.cy); AU.SE("lvup"); if (sk["thp"].D > 0) b.hp = Math.Min(e["hp"].I, b.hp + (int)Round(e["hp"].D * sk["thp"].D / 100)); await say(sk["tname"].S != "" ? $"{b.name}は {sk["tname"].S}に なった！" : $"{b.name}の ちからが みなぎった！", 800); return; }
                if (kind == "revive") { var x = deadE[0]; x.hp = Math.Max(1, (int)Round(x.e["hp"].D * sk["power"].Or(50) / 100)); x.dead = 0; x.ail = null; sts.Remove(x); AddFx(fk, x.x, x.cy); AU.SE("heal"); await say($"{x.name}が いきかえった！", 650); return; }
                if (kind == "mpheal") { AddFx(fk, b.x, b.cy); b.mp = Math.Min(e["mp"].I, b.mp + sk["power"].I); AU.SE("heal"); await say($"{b.name}の MPが かいふくした！", 600); return; }
                if (kind == "heal" || kind == "healall")
                {
                    var HL = kind == "healall" ? B.en.Where(x => x.hp > 0).ToList() : new List<BEn> { b };
                    foreach (var x in HL) { AddFx(fk, x.x, x.cy); double v = f != "" ? Fdmg(f, sk["fv"], FcE(b), FcE(x)) : double.NaN; if (double.IsNaN(v)) v = sk["power"].D; x.hp = Math.Min(x.e["hp"].I, x.hp + Math.Max(0, (int)Round(v))); if (sk["cure"].B) x.ail = null; }
                    AU.SE("heal"); await say(kind == "healall" ? "まものたちの きずが ふさがった！" : $"{b.name}の きずが ふさがった！", 600); return;
                }
                var L = kind == "all" ? Party.Where(m => m["hp"].I > 0).ToList() : new[] { Alive1(Party, (int)Math.Floor(Rand() * Party.Count), x => x["hp"].I > 0) }.Where(x => x != null).ToList(); if (kind != "all" && L.Count > 0) L[0] = await CoverOf(L[0], say);
                foreach (var m in L) if (m["hp"].I > 0) { var q = MemXY(m); AddFx(fk == "slash" ? "claw" : fk == "x:slash1" ? "x:hit4" : fk, q.x, q.y); } if (L.Count > 0 && fk != "none") await Sleep(260);
                string el = ElOf(sk); int hits = Math.Max(1, Math.Min(9, sk["hits"].I > 0 ? sk["hits"].I : 1)); bool pierce = sk["pierce"].B; int got = 0;
                for (int h = 0; h < hits; h++) foreach (var m0 in L)
                {
                    var m = h > 0 && kind != "all" ? Alive1(Party, Party.IndexOf(m0), x => x["hp"].I > 0) : m0; if (m == null || m["hp"].I <= 0) continue;
                    double em = el != "" && TraitsOf(m).Any(t => t["elr"].S == el) ? 0.5 : 1;
                    if (sk["power"].D > 0 || f != "")
                    {
                        var fm = FcM(m); if (pierce) fm["def"] = 0;
                        double dd = f != "" ? Fdmg(f, sk["fv"], FcE(b), fm) : double.NaN; if (double.IsNaN(dd)) dd = (sk["power"].D + (sk["phys"].B ? e["atk"].D * Bm(b, "atk") : GameData.EMat(e) * Bm(b, "mat")) * 0.3 - (pierce ? 0 : sk["phys"].B ? StatOf(m).def * Bm(m, "def") : StatOf(m).mdf * Bm(m, "mdf")) * 0.25) * Rnd(0.9, 1.1);
                        int d = Math.Max(1, (int)Round(dd * em * EnvMul(el))); if (em < 1) await say($"{StatOf(m).name}には あまり きかない…", 450); await HitMember(m, d, say); got += d;
                    }
                    await AddAil(m, sk["ail"].S, sk["ailP"].D, say, sk["dur"].I); await AddsHit(sk["adds"], m, say, sk["dur"].I);
                }
                await AddsMe(sk["adds"], b, say, sk["dur"].I);
                if (sk["drain"].D > 0 && got > 0) { b.hp = Math.Min(e["hp"].I, b.hp + (int)Round(got * sk["drain"].D / 100)); await say($"{b.name}は HPを すいとった！", 500); }
                return;
            }
            var mm = Alive1(Party, (int)Math.Floor(Rand() * Party.Count), x => x["hp"].I > 0); if (mm == null) return;
            b.fl = -Now; await say($"{b.name}の こうげき！", 380); mm = await CoverOf(mm, say);
            if (Rand() < 0.06) { AU.SE("miss"); await say($"{StatOf(mm).name}は ひらりと かわした！", 550); return; }
            { var q = MemXY(mm); AddFx("claw", q.x, q.y); } await Sleep(180);
            double ed = P["atkF"].S != "" ? Fdmg(P["atkF"].S, JV.Null, FcE(b), FcM(mm)) : double.NaN; if (double.IsNaN(ed)) ed = (e["atk"].D * Bm(b, "atk") - StatOf(mm).def * Bm(mm, "def") * 0.5) * Rnd(0.85, 1.15);
            await HitMember(mm, Math.Max(1, (int)Round(ed)), say); await AddAil(mm, e["ail"].S, e["ailP"].D, say); await AddsHit(e["adds"], mm, say); await AddsMe(e["adds"], b, say); await CounterM(mm, b, say);
        }
        // 敵が 仲間に なりたがる (敵の jr = 確率%。1回の 戦闘で 1体まで、おなじ しゅるいは 1体まで)
        async Task Recruit()
        {
            if (!B.join) return; var done = new HashSet<string>();
            foreach (var b in B.en)
            {
                var e = b.e; string id = e["id"].S, aid = "@" + id;
                if (done.Contains(id) || e["jr"].D <= 0 || Party.Count(m => m["a"].S == aid) + Res.Count(m => m["a"].S == aid) >= Math.Max(1, e["jmax"].I) || !CanJoin(aid)) continue; done.Add(id);
                if (Rand() * 100 >= e["jr"].D) continue;
                b.rise = Now; AU.SE("heal"); await Sleep(700); await Message($"{e["name"].S}は ゆっくり おきあがると、\n" + (e["jmsg"].S != "" ? Fill(e["jmsg"].S) : "なにか いいたそうに こちらを みている…"));
                var w = ShowMsg($"{e["name"].S}を なかまに しますか？", "", true, null);
                int i = await Choose(new List<CI> { new CI { t = "はい" }, new CI { t = "いいえ" } }, new CO { cancel = false, x = W - 8, alignR = true, y = H - 60, up = true }); RmUI(w);
                if (i == 0) await AddMember(aid, Math.Max(1, e["jlv"].I), e["jn"].S != "" ? e["jn"].S : e["name"].S); else { b.rise = 0; b.dead = Now; } if (i != 0) await Message($"{e["name"].S}は すこし さみしそうに さっていった。");
                return;
            }
        }
        // 勝ったとき: けいけんち・お金・おとした アイテムを くばり、リザルト画面に まとめて 出す (P.noResult で むかしの メッセージ)
        double ExpFrac(JV m) { int lv = m["lv"].I; if (lv >= 99) return 1; int a = ExpFor(lv, m), b = ExpFor(lv + 1, m); return Math.Max(0, Math.Min(1, (m["exp"].I - a) / (double)Math.Max(1, b - a))); }
        // レベルアップの くわしい 能力の まど: まえ → あと (+ふえた ぶん)
        (string k, string n)[] LvK() => new[] { ("hp", TM("hp")), ("mp", TM("mp")), ("atk", TSN("atk")), ("def", TSN("def")), ("mat", TSN("mat")), ("mdf", TSN("mdf")), ("spd", TSN("spd")) };
        string TSN(string k) { var c = P["terms"][k].S.Trim(); return c != "" ? c : k == "atk" ? "こうげき" : k == "def" ? "ぼうぎょ" : k == "mat" ? "まりょく" : k == "mdf" ? "まほうぼうぎょ" : "すばやさ"; }
        static int SV(Stat s, string k) => k == "hp" ? s.hp : k == "mp" ? s.mp : k == "atk" ? s.atk : k == "def" ? s.def : k == "mat" ? s.mat : k == "mdf" ? s.mdf : s.spd;
        async Task LvDetail(ResRow r)
        {
            var K = LvK(); var s = r.sb; float bw = Mathf.Min(W - 16, 220), bh = 36 + K.Length * 13 + 6, bx = (W - bw) / 2, by = Mathf.Max(4, (H - bh) / 2 - 10); double t0 = Now; AU.SE("lvup");
            var u = new UIEl
            {
                draw = () =>
                {
                    Gfx.Rect(-10, -10, W + 20, H + 20, "#000000", 0.45f); Gfx.Box(bx, by, bw, bh);
                    Tx(s.name, bx + 10, by + 6, "#ffffff", 10); Tx($"{TM("lv")} {r.lv0} → {r.m["lv"].I}", bx + bw - 10, by + 6, "#ffe680", 10, 2);
                    Gfx.Rect(bx + 8, by + 21, bw - 16, 1, "#ffffff", 0.25f);
                    for (int i = 0; i < K.Length; i++)
                    {
                        float yy = by + 27 + i * 13; int v0 = SV(r.sa, K[i].k), v1 = SV(s, K[i].k), d = v1 - v0; bool show = Now - t0 > 120 + i * 70;
                        Tx(K[i].n, bx + 12, yy, "#a8b0d8", 9); Tx(v0.ToString(), bx + bw - 92, yy, "#ffffff", 9, 2); Tx("→", bx + bw - 80, yy, "#a8b0d8", 9, 1);
                        if (show) { Tx(v1.ToString(), bx + bw - 46, yy, d > 0 ? "#ffe680" : "#ffffff", 9, 2); if (d != 0) Tx((d > 0 ? "+" : "") + d, bx + bw - 10, yy, d > 0 ? "#8cff9a" : "#ff8a8a", 9, 2); }
                    }
                }
            };
            UI.Add(u); await Sleep(300); for (;;) { var kk = await Key(); if (kk == "a" || kk == "b") break; } RmUI(u); AU.SE("ok");
        }
        class ResRow { public JV m; public int lv0; public double f0, f1; public string up = ""; public bool dead; public Stat sa, sb; }
        async Task Victory()
        {
            AU.BGM(P["winBgm"].S != "" ? P["winBgm"].S : "victory"); B.text = "";
            if (!st["book"].IsObj) st["book"] = JV.Obj(); foreach (var b in B.en) st["book"][b.e["id"].S] = st["book"][b.e["id"].S].I + 1;
            Func<string, double> up = k => 1 + Math.Max(0, Party.Where(m => m["hp"].I > 0).Select(m => TSum(m, k)).DefaultIfEmpty(0).Max()) / 100;
            int exp = (int)Round(B.en.Sum(b => b.e["exp"].I + b.px) * up("expUp")), gold = (int)Round(B.en.Sum(b => b.e["gold"].I + b.pg) * up("goldUp"));
            st["gold"] = st["gold"].I + gold; PsAdd("win"); PsAdd("kill", B.en.Count); PsAdd("gold", gold);
            var got = new List<(JV it, string who)>();
            void AddI(JV it, string who) { st["items"][it["id"].S] = st["items"][it["id"].S].I + 1; got.Add((it, who)); }
            foreach (var b in B.en) if (b.e["drop"].B && Rand() * 100 < b.e["rate"].D) { var it = IT(b.e["drop"].S); if (it != null) AddI(it, b.name); }
            foreach (var b in B.en) foreach (var d in b.e["drops"].Items.ToList()) { var it = IT(d["id"].S); if (it != null && Rand() * 100 < d["n"].D) AddI(it, b.name); }
            var rows = new List<ResRow>(); var learn = new List<string>();
            foreach (var m in Party.ToList())
            {
                var r = new ResRow { m = m, lv0 = m["lv"].I, f0 = ExpFrac(m), dead = m["hp"].I <= 0 }; rows.Add(r); if (r.dead) { r.f1 = r.f0; continue; }
                m["exp"] = m["exp"].I + exp; var s0 = SkillsAll(m).Select(s => s["id"].S).ToList(); var a = StatOf(m);
                while (m["exp"].I >= ExpFor(m["lv"].I + 1, m) && m["lv"].I < 99) { var x = StatOf(m); m["lv"] = m["lv"].I + 1; var y = StatOf(m); m["hp"] = m["hp"].I + y.hp - x.hp; m["mp"] = m["mp"].I + y.mp - x.mp; }
                var b2 = StatOf(m); r.sa = a; r.sb = b2; if (m["lv"].I > r.lv0) r.up = $"{TM("hp")}+{b2.hp - a.hp} {TS1("atk")}+{b2.atk - a.atk} {TS1("def")}+{b2.def - a.def}"; r.f1 = ExpFrac(m);
                foreach (var s in SkillsAll(m)) if (!s0.Contains(s["id"].S)) { s0.Add(s["id"].S); learn.Add($"{b2.name}は {s["name"].S}を おぼえた！"); }
            }
            if (P["noResult"].B)
            {
                await Message($"まものたちを やっつけた！\n{exp}ポイントの {TM("exp")}を かくとく。\n{gold}{GN()}を てにいれた！");
                foreach (var r in rows) if (r.up != "") { AU.SE("lvup"); await Message($"{StatOf(r.m).name}は {TM("lv")}{r.m["lv"].I}に あがった！\n{(P["noLvDetail"].B ? r.up : string.Join(" ", LvK().Select(q => $"{q.n}+{SV(r.sb, q.k) - SV(r.sa, q.k)}")))}"); }
                foreach (var l in learn) await Message(l);
                foreach (var g in got) { AU.SE("item"); await Message($"{g.who}は {g.it["name"].S}を おとしていった！"); }
            }
            else
            {
                double t0 = Now; var iL = got.GroupBy(g => g.it["name"].S).Select(gr => gr.Key + (gr.Count() > 1 ? "×" + gr.Count() : "")).ToList();
                bool anyUp = rows.Any(r => r.up != ""); bool played = false;
                var u = new UIEl
                {
                    draw = () =>
                    {
                        float k = Mathf.Min(1, (float)((Now - t0) / 700)); int n = rows.Count; float rh = n > 4 ? 14 : 18, x0 = 12, ww = W - 24, hh = 44 + (iL.Count > 0 ? 12 : 0) + n * rh + 14, y0 = Mathf.Max(4, (H - hh) / 2 - 6);
                        if (!played && k >= 0.6f) { played = true; if (anyUp) AU.SE("lvup"); else if (got.Count > 0) AU.SE("item"); }
                        Gfx.Rect(-10, -10, W + 20, H + 20, Gfx.Hex("#000000", 0.5f)); Gfx.Box(x0, y0, ww, hh); Tx("🏆 しょうり！", W / 2, y0 + 5, "#ffe680", 12, 1);
                        Tx($"{TM("exp")} +{exp}", x0 + 10, y0 + 24, "#ffffff", 9); Tx($"+{gold} {TM("gold")}", x0 + ww - 10, y0 + 24, "#ffe680", 9, 2);
                        float y = y0 + 37; if (iL.Count > 0) { string il = "🎁 " + string.Join("、", iL); while (il.Length > 4 && Gfx.Measure(il, 8) > ww - 20) il = il.Substring(0, il.Length - 2) + "…"; Tx(il, x0 + 10, y, "#a0ffa0", 8); y += 12; }
                        Gfx.Rect(x0 + 8, y, ww - 16, 1, Gfx.Hex("#ffffff", 0.25f)); y += 4;
                        for (int i = 0; i < n; i++)
                        {
                            var r = rows[i]; float yy = y + i * rh; var s = StatOf(r.m); bool hasUp = r.up != "", done = k >= 0.6f || !hasUp;
                            Tx(s.name, x0 + 10, yy, r.dead ? "#ff7a7a" : "#ffffff", n > 4 ? 8 : 9);
                            Tx(hasUp && k >= 0.6f ? $"{TM("lv")} {r.lv0} → {r.m["lv"].I}" : $"{TM("lv")} {r.lv0}", x0 + 88, yy, hasUp && k >= 0.6f ? "#ffe680" : "#a8b0d8", 8);
                            double f = hasUp ? (k < 0.6f ? r.f0 + (1 - r.f0) * k / 0.6 : r.f1 * (k - 0.6) / 0.4) : r.f0 + (r.f1 - r.f0) * k; float bx = x0 + 10, by = yy + (n > 4 ? 10 : 11), bw = 70;
                            Gfx.Rect(bx - 1, by - 1, bw + 2, 5, "#18161f"); Gfx.Rect(bx, by, bw, 3, "#3a3f6a"); Gfx.Rect(bx, by, bw * (float)f, 3, r.dead ? "#806060" : "#6ac8ff");
                            if (hasUp && done) { if (Mathf.FloorToInt(t * 3) % 3 != 0) Tx("LEVEL UP!", x0 + ww - 10, yy, "#ffe680", 8, 2); if (n <= 4 && P["noLvDetail"].B) Tx(r.up, x0 + ww - 10, yy + 9, "#a0ffa0", 7, 2); }
                        }
                        if (k >= 1 && Mathf.FloorToInt(t * 2) % 2 == 1) Tx("A ▶", x0 + ww - 10, y0 + hh - 11, "#a8b0d8", 7, 2);
                    }
                };
                UI.Add(u); await Sleep(350); for (;;) { var kk = await Key(); if (kk == "a" || kk == "b") break; } RmUI(u); AU.SE("ok");
                if (!P["noLvDetail"].B) foreach (var r in rows) if (r.up != "") await LvDetail(r);
                foreach (var l in learn) await Message(l);
            }
            st["wins"] = st["wins"].I + 1;
            await Recruit();
        }
    }
}
