// RPGスタジオ for Unity — 装備の 欄・効果 (装備 / パッシブスキル / キャラの 特殊効果)・ダメージの 計算式 (Web 版 engine.js と おなじ)
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace RPGAtelier
{
    public partial class RpgEngine
    {
        // 装備: m.eq は 欄 (GameData.Slots) と おなじ ならび。ふるい wpn / arm / acc は うつす
        // 二刀流: キャラか 職業に dual が あると、盾の 欄に ぶきも そうびできる (盾の 欄が ないときは「ひだり手」を ふやす)
        bool DualOf(JV m) { var a = A(m["a"].S); var cl = ClsOf(m); return (a != null && a["dual"].B) || (cl != null && cl["dual"].B); }
        List<(string n, string t)> SlotsM(JV m) { var S = GameData.Slots(P, A(m["a"].S)); if (!DualOf(m) || S.Any(x => x.t == "shield")) return S; var L = S.ToList(); L.Add(("ひだり手", "shield")); return L; }
        bool SlotFits(JV m, string kind, JV it) => it["kind"].S == kind || (kind == "shield" && it["kind"].S == "weapon" && DualOf(m));
        JV EqOf(JV m)
        {
            var S = SlotsM(m);
            if (!m["eq"].IsArr)
            {
                var eq = JV.Arr(); foreach (var _ in S) eq.Add("");
                var leg = new Dictionary<string, string> { { "weapon", m["wpn"].S }, { "armor", m["arm"].S }, { "acc", m["acc"].S } };
                for (int i = 0; i < S.Count; i++) if (leg.TryGetValue(S[i].t, out var id) && id != "") { eq[i] = id; leg[S[i].t] = ""; }
                if (st != null) foreach (var id in leg.Values) if (id != "") st["items"][id] = st["items"][id].I + 1;
                m.Remove("wpn"); m.Remove("arm"); m.Remove("acc"); m["eq"] = eq;
            }
            var E = m["eq"];
            if (E.Count != S.Count)
            {
                if (st != null) for (int i = S.Count; i < E.Count; i++) if (E[i].S != "") st["items"][E[i].S] = st["items"][E[i].S].I + 1;
                var n = JV.Arr(); for (int i = 0; i < S.Count; i++) n.Add(i < E.Count ? E[i].S : ""); m["eq"] = n;
            }
            return m["eq"];
        }
        // 職業 (P.classes)
        /// <summary>そうびしている あいだの 職業 (装備の cls が さき)</summary>
        string ClsId(JV m) { foreach (var e in m["eq"].Items) { var it = e.S != "" ? IT(e.S) : null; if (it != null && it["cls"].S != "" && P["classes"].Items.Any(c => c["id"].S == it["cls"].S)) return it["cls"].S; } return m["cls"].S; }
        JV ClsOf(JV m) { var id = ClsId(m); return id == "" ? null : P["classes"].Items.FirstOrDefault(c => c["id"].S == id); }
        JV CatsOf(JV m) { var r = JV.Arr(); var a = A(m["a"].S); if (a != null) foreach (var c in a["cats"].Items) r.Add(c); var cl = ClsOf(m); if (cl != null) foreach (var c in cl["cats"].Items) r.Add(c); var o = JV.Obj(); o["cats"] = r; var w = JV.Arr(); if (a != null) foreach (var c in a["wts"].Items) w.Add(c); if (cl != null) foreach (var c in cl["wts"].Items) w.Add(c); o["wts"] = w; return o; }
        static JV TrOf(JV o, string name) { var t = JV.Obj(); t["name"] = name; foreach (var k in GameData.TRK) if (o[k].B) t[k] = o[k]; return t; }
        // へんしん・かくせい (戦闘の あいだ)
        class Form { public JV sk; public int t; }
        readonly Dictionary<object, Form> forms = new Dictionary<object, Form>();
        readonly HashSet<string> transUsed = new HashSet<string>();
        Form FormOf(object x) => B != null && forms.TryGetValue(x, out var f) ? f : null;
        async Task FormTick(Func<string, double, Task> say)
        {
            foreach (var kv in forms.ToList()) if (kv.Value.t > 0 && --kv.Value.t <= 0) { forms.Remove(kv.Key); if (HpOf(kv.Key) > 0) await say($"{(kv.Key is BEn be ? be.name : StatOf((JV)kv.Key).name)}の {kv.Value.sk["name"].S}が とけた。", 500); }
        }
        // とっこう: 装備・パッシブ・わざの slay (種族) が あいての 種族と おなじなら slayM% (からで 200)
        double SlayMul(JV m, BEn b, JV sk)
        {
            string r = b.e["race"].S; if (r == "") return 1; double x = 1;
            var L = m != null ? TraitsOf(m) : new List<JV>(); if (sk != null) L.Add(sk);
            foreach (var t in L) if (t["slay"].S == r) x = Math.Max(x, (t["slayM"].D > 0 ? t["slayM"].D : 200) / 100); return x;
        }
        // 状態異常 (自分で つくった ものも)
        // 自分で つくった 状態 (バフ・デバフも) は いくつでも かかる。どく・ねむり・まひ は GetAil (1つだけ)
        class St { public string k; public int t; }
        readonly Dictionary<object, List<St>> sts = new Dictionary<object, List<St>>();
        JV AilDef(string k) => k == null ? null : P["ails"].Items.FirstOrDefault(a => a["id"].S == k);
        List<St> StsOf(object x) => B != null && sts.TryGetValue(x, out var l) ? l : new List<St>();
        bool Sealed(object x) => StsOf(x).Any(s => AilDef(s.k)?["type"].S == "seal");
        bool BadOf(object x) => GetAil(x) != null || StsOf(x).Any(s => { var d = AilDef(s.k); return d != null && !d["good"].B; });
        void CureX(object x) { SetAil(x, null); if (sts.TryGetValue(x, out var l)) l.RemoveAll(s => { var d = AilDef(s.k); return d == null || !d["good"].B; }); }
        // 状態の アイコン
        List<(string n, string col)> StIcons(object x)
        {
            var o = new List<(string n, string col)>(); if (x is JV xm) { var sc = StcOf(xm); if (sc != null) o.Add((sc["name"].S, "#d08a30")); } var a = B != null ? GetAil(x) : null; if (a != null && AILN.TryGetValue(a.k, out var an)) o.Add(an);
            foreach (var s in StsOf(x)) if (AILN.TryGetValue(s.k, out var bn) && !o.Contains(bn)) o.Add(bn);
            return o;
        }
        void DrawIcons(List<(string n, string col)> L, float x, float y, int al)
        {
            int n = Math.Min(L.Count, 5); float wd = n * 10 - 1, xx = al == 2 ? x - wd : al == 1 ? x - wd / 2 : x;
            for (int i = 0; i < n; i++) { Gfx.Rect(xx - 0.5f, y - 0.5f, 10, 10, "#18161f"); Gfx.Rect(xx, y, 9, 9, string.IsNullOrEmpty(L[i].col) ? "#ff8a8a" : L[i].col); Gfx.Text(L[i].n.Length > 0 ? L[i].n.Substring(0, 1) : "?", xx + 4.5f, y + 1, "#ffffff", 7, 1); xx += 10; }
        }
        (string n, string col)? AilTag(object x)
        {
            var a = GetAil(x); if (a != null && AILN.TryGetValue(a.k, out var an)) return an;
            var s = StsOf(x).FirstOrDefault(); if (s != null && AILN.TryGetValue(s.k, out var bn)) return bn; return null;
        }
        List<JV> GearOf(JV m) => EqOf(m).Items.Select(x => IT(x.S)).Where(x => GameData.IsEquip(P, x)).ToList();
        List<JV> SkillsAll(JV m)
        {
            var a = A(m["a"].S); var r = new List<JV>(); if (a == null) return r; var cl = ClsOf(m);
            foreach (var s in a["skills"].Items.Concat(cl != null ? cl["skills"].Items : new List<JV>())) if (s["lv"].I <= m["lv"].I) { var k = SK(s["s"].S); if (k != null && !r.Contains(k) && (k["sp"].I <= 0 || m["learned"].Items.Any(x => x.S == k["id"].S))) r.Add(k); }
            foreach (var x in m["xsk"].Items) { var k = SK(x.S); if (k != null && !r.Contains(k)) r.Add(k); }
            foreach (var e in m["eq"].Items) { var it = e.S != "" ? IT(e.S) : null; if (it != null && GameData.IsEquip(P, it)) foreach (var x in it["gsk"].Items) { var k = SK(x.S); if (k != null && !r.Contains(k)) r.Add(k); } }
            return r;
        }
        List<JV> SkillsOf(JV m) => SkillsAll(m).Where(s => s["kind"].S != "passive").ToList();
        // ぶきの しゅるいが いる わざ (needW)
        bool WOk(JV m, JV sk) => sk["needW"].Count == 0 || GearOf(m).Any(g => sk["needW"].Items.Any(x => x.S == g["wtype"].S && x.S != ""));
        string WNeed(JV sk) => string.Join("・", sk["needW"].Items.Select(id => P["wtypes"].Items.FirstOrDefault(w => w["id"].S == id.S)?["name"].S ?? "?"));
        List<JV> PassOf(JV m) => SkillsAll(m).Where(s => s["kind"].S == "passive" && WOk(m, s)).ToList();
        // 構え: キャラ・職業の stc で つかえる 構えを きめ、戦闘中だけ m.stance の 構えが きく (つよさの % と 特殊効果)
        JV STC(string id) => id == "" ? null : P["stances"].Items.FirstOrDefault(s => s["id"].S == id);
        JV StcOf(JV m) => B != null && m["stance"].S != "" ? STC(m["stance"].S) : null;
        List<JV> StcList(JV m) { var cl = ClsOf(m); var a = A(m["a"].S); var ids = (a != null ? a["stc"].Items : new List<JV>()).Concat(cl != null ? cl["stc"].Items : new List<JV>()).Select(x => x.S).Distinct(); return ids.Select(STC).Where(x => x != null).ToList(); }
        string StcTxt(JV o) { if (o["desc"].S != "") return o["desc"].S; return string.Join(" ", new[] { ("s_atk", TM("atk")), ("s_def", TM("def")), ("s_spd", TM("spd")) }.Where(q => o[q.Item1].I > 0 && o[q.Item1].I != 100).Select(q => q.Item2 + o[q.Item1].I + "%")); }
        List<JV> TraitsOf(JV m)
        {
            var L = GearOf(m); L.AddRange(PassOf(m)); var a = A(m["a"].S);
            var sc0 = StcOf(m); if (sc0 != null) L.Add(TrOf(sc0, sc0["name"].S + "の かまえ"));
            if (a != null && a["trOn"].B) L.Add(TrOf(a, a["name"].S + "の ちから"));
            var cl = ClsOf(m); if (cl != null && cl["trOn"].B) L.Add(TrOf(cl, cl["name"].S));
            var has = new HashSet<string>(EqOf(m).Items.Select(x => x.S).Where(x => x != ""));
            foreach (var S in P["sets"].Items) { int need = S["need"].I > 0 ? S["need"].I : S["items"].Count; if (need > 0 && S["items"].Items.Count(x => has.Contains(x.S)) >= need) L.Add(TrOf(S, S["name"].S)); }
            var fm = FormOf(m); if (fm != null) L.Add(TrOf(fm.sk, fm.sk["name"].S));
            return L;
        }
        // 素手: ぶき (しゅるい weapon) を ひとつも そうびして いない
        bool IsBare(JV m) => !EqOf(m).Items.Any(id => { var it = IT(id.S); return it != null && it["kind"].S == "weapon"; });
        double TSum(JV m, string k) => TraitsOf(m).Sum(t => t[k].D);
        int MpCost(JV m, JV sk) => Math.Max(0, (int)Math.Ceiling(sk["mp"].I * (1 - Math.Min(90, TSum(m, "mpc")) / 100)));
        // 連携わざ (with): その キャラが パーティに いて たおれて いない ときだけ。wmp で あいても MPを つかう
        JV Partner(JV m, JV sk) => sk["with"].S == "" ? null : Party.FirstOrDefault(x => x != m && x["a"].S == sk["with"].S && x["hp"].I > 0 && (!sk["wmp"].B || x["mp"].I >= sk["mp"].I));
        string WhyNot(JV m, JV s) => !WhereOk(s["where"].S) ? (s["where"].S == "battle" ? "戦闘の ときだけ つかえる" : "マップで メニューから つかう") : !WOk(m, s) ? WNeed(s) + "を そうびすると つかえる" : s["with"].S != "" && Partner(m, s) == null ? (A(s["with"].S)?["name"].S ?? "?") + "と いっしょの ときだけ" : s["desc"].S;
        // スキルポイント: sp の ある わざは SPを つかって おぼえる (req = さきに おぼえる わざ)
        int SpLv() => P["spLv"].IsNull ? 1 : P["spLv"].I;
        bool SpAny() => P["skills"].Items.Any(s => s["sp"].I > 0);
        int SpOf(JV m) => Math.Max(0, (m["lv"].I - (m["lv0"].I > 0 ? m["lv0"].I : 1)) * SpLv() + m["spB"].I - m["spU"].I);
        List<(JV sk, int lv)> SpCands(JV m)
        {
            var o = new List<(JV, int)>(); var a = A(m["a"].S); var cl = ClsOf(m);
            foreach (var q in (a != null ? a["skills"].Items : new List<JV>()).Concat(cl != null ? cl["skills"].Items : new List<JV>())) { var s = SK(q["s"].S); if (s != null && s["sp"].I > 0 && !o.Any(x => x.Item1 == s)) o.Add((s, q["lv"].I)); }
            return o;
        }
        // 使える 場所 (where / iwhere)
        bool WhereOk(string w) => w == "" || w == "both" || (B != null ? w == "battle" : w == "field");
        bool ItWhereOk(JV it) => WhereOk(it["iwhere"].S != "" ? it["iwhere"].S : it["kind"].S == "cure" ? "battle" : "both");
        // 効果の はんい: わざの しゅるい (1体 ⇔ 全体) を なおして、じぶんだけ・ランダム の しるしを つける
        void NormScope()
        {
            var PAIR = new Dictionary<string, string> { ["atk"] = "all", ["heal"] = "healall", ["buff"] = "buffall", ["debuff"] = "debuffall" };
            var REV = PAIR.ToDictionary(kv => kv.Value, kv => kv.Key);
            foreach (var s in P["skills"].Items)
            {
                string sc = s["scope"].S, k = s["kind"].S; if (sc == "") continue;
                if (sc == "all" && PAIR.ContainsKey(k)) s["kind"] = PAIR[k]; else if (sc != "all" && REV.ContainsKey(k)) s["kind"] = REV[k];
                k = s["kind"].S;
                s["allP"] = sc == "all" && (k == "cure" || k == "mpheal" || k == "revive");
                s["self"] = sc == "self" && (k == "heal" || k == "cure" || k == "mpheal" || k == "buff");
                s["rand"] = sc == "rand" && (k == "atk" || k == "debuff" || k == "steal");
            }
        }
        bool CanUse(JV m, JV sk)
        {
            if (!WhereOk(sk["where"].S)) return false;
            if (m["mp"].I < MpCost(m, sk) || (sk["hpc"].I > 0 && m["hp"].I <= sk["hpc"].I) || !WOk(m, sk) || (sk["with"].S != "" && Partner(m, sk) == null)) return false;
            if (sk["kind"].S == "trans") { if (B == null || FormOf(m) != null) return false; if (sk["hpU"].D > 0 && m["hp"].I > StatOf(m).hp * sk["hpU"].D / 100) return false; if (sk["once"].B && transUsed.Contains(m["a"].S + ":" + sk["id"].S)) return false; }
            return true;
        }

        // 計算式の ための つよさ (a. / b.)
        Dictionary<string, double> FcM(JV m)
        {
            var s = StatOf(m);
            return new Dictionary<string, double> { { "atk", s.atk * Bm(m, "atk") }, { "def", s.def * Bm(m, "def") }, { "spd", s.spd * Bm(m, "spd") }, { "mat", s.mat * Bm(m, "mat") }, { "mdf", s.mdf * Bm(m, "mdf") }, { "hp", m["hp"].I }, { "mhp", s.hp }, { "mp", m["mp"].I }, { "mmp", s.mp }, { "lv", m["lv"].I } };
        }
        Dictionary<string, double> FcE(BEn b, bool pierce = false) => new Dictionary<string, double> { { "atk", b.e["atk"].D * Bm(b, "atk") }, { "def", pierce ? 0 : b.e["def"].D * Bm(b, "def") }, { "spd", b.e["spd"].D * Bm(b, "spd") }, { "mat", GameData.EMat(b.e) * Bm(b, "mat") }, { "mdf", pierce ? 0 : GameData.EMdf(b.e) * Bm(b, "mdf") }, { "hp", b.hp }, { "mhp", b.e["hp"].D }, { "mp", b.mp }, { "mmp", b.e["mp"].D }, { "lv", Math.Max(1, b.e["lv"].I) } };
        double Fdmg(string f, JV fv, Dictionary<string, double> a, Dictionary<string, double> b)
        {
            double r = GameData.CalcF(f, a, b, V()); if (double.IsNaN(r)) return double.NaN;
            double w = Math.Min(50, fv.IsNull || fv.S == "" ? 10 : fv.I) / 100.0; return r * Rnd(1 - w, 1 + w);
        }
        // かいふくの 大きさ (計算式 か いりょく)
        int SkVal(JV sk, JV m, JV tm)
        {
            double v = sk["f"].S != "" ? Fdmg(sk["f"].S, sk["fv"], FcM(m), FcM(tm)) : double.NaN;
            if (double.IsNaN(v)) v = sk["kind"].S == "mpheal" ? sk["power"].D : sk["power"].D * (1 + 0.05 * (m["lv"].I - 1)) + (sk["mp"].I > 0 && m["a"].S != "" ? StatOf(m).mat * Bm(m, "mat") * 0.1 : 0);
            return Math.Max(0, (int)Round(v));
        }
        // ターンの おわり: 毎ターン かいふく
        async Task RegenTick(Func<string, double, Task> say)
        {
            foreach (var m in Party.ToList())
            {
                if (m["hp"].I <= 0) continue; var s = StatOf(m); double r = TSum(m, "regen"), mr = TSum(m, "mpr");
                if (r > 0 && m["hp"].I < s.hp) { int v = Math.Max(1, (int)Round(s.hp * r / 100)); m["hp"] = Math.Min(s.hp, m["hp"].I + v); await say($"{s.name}の HPが {v} かいふくした。", 400); }
                if (mr > 0 && m["mp"].I < s.mp) m["mp"] = Math.Min(s.mp, m["mp"].I + (int)mr);
            }
        }
    }
}
