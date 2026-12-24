// RPGアトリエ for Unity — 装備の 欄・効果 (装備 / パッシブスキル / キャラの 特殊効果)・ダメージの 計算式 (Web 版 engine.js と おなじ)
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace RPGAtelier
{
    public partial class RpgEngine
    {
        // 装備: m.eq は 欄 (GameData.Slots) と おなじ ならび。ふるい wpn / arm / acc は うつす
        JV EqOf(JV m)
        {
            var S = GameData.Slots(P, A(m["a"].S));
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
        List<JV> GearOf(JV m) => EqOf(m).Items.Select(x => IT(x.S)).Where(x => GameData.IsEquip(P, x)).ToList();
        List<JV> SkillsAll(JV m)
        {
            var a = A(m["a"].S); var r = new List<JV>(); if (a == null) return r;
            foreach (var s in a["skills"].Items) if (s["lv"].I <= m["lv"].I) { var k = SK(s["s"].S); if (k != null) r.Add(k); }
            return r;
        }
        List<JV> SkillsOf(JV m) => SkillsAll(m).Where(s => s["kind"].S != "passive").ToList();
        List<JV> PassOf(JV m) => SkillsAll(m).Where(s => s["kind"].S == "passive").ToList();
        List<JV> TraitsOf(JV m)
        {
            var L = GearOf(m); L.AddRange(PassOf(m)); var a = A(m["a"].S);
            if (a != null && a["trOn"].B) { var t = JV.Obj(); t["name"] = a["name"].S + "の ちから"; foreach (var k in GameData.TRK) if (a[k].B) t[k] = a[k]; L.Add(t); }
            return L;
        }
        double TSum(JV m, string k) => TraitsOf(m).Sum(t => t[k].D);
        int MpCost(JV m, JV sk) => Math.Max(0, (int)Math.Ceiling(sk["mp"].I * (1 - Math.Min(90, TSum(m, "mpc")) / 100)));
        bool CanUse(JV m, JV sk) => m["mp"].I >= MpCost(m, sk) && !(sk["hpc"].I > 0 && m["hp"].I <= sk["hpc"].I);

        // 計算式の ための つよさ (a. / b.)
        Dictionary<string, double> FcM(JV m)
        {
            var s = StatOf(m);
            return new Dictionary<string, double> { { "atk", s.atk * Bm(m, "atk") }, { "def", s.def * Bm(m, "def") }, { "spd", s.spd * Bm(m, "spd") }, { "hp", m["hp"].I }, { "mhp", s.hp }, { "mp", m["mp"].I }, { "mmp", s.mp }, { "lv", m["lv"].I } };
        }
        Dictionary<string, double> FcE(BEn b, bool pierce = false) => new Dictionary<string, double> { { "atk", b.e["atk"].D * Bm(b, "atk") }, { "def", pierce ? 0 : b.e["def"].D * Bm(b, "def") }, { "spd", b.e["spd"].D * Bm(b, "spd") }, { "hp", b.hp }, { "mhp", b.e["hp"].D }, { "mp", b.mp }, { "mmp", b.e["mp"].D }, { "lv", Math.Max(1, b.e["lv"].I) } };
        double Fdmg(string f, JV fv, Dictionary<string, double> a, Dictionary<string, double> b)
        {
            double r = GameData.CalcF(f, a, b, V()); if (double.IsNaN(r)) return double.NaN;
            double w = Math.Min(50, fv.IsNull || fv.S == "" ? 10 : fv.I) / 100.0; return r * Rnd(1 - w, 1 + w);
        }
        // かいふくの 大きさ (計算式 か いりょく)
        int SkVal(JV sk, JV m, JV tm)
        {
            double v = sk["f"].S != "" ? Fdmg(sk["f"].S, sk["fv"], FcM(m), FcM(tm)) : double.NaN;
            if (double.IsNaN(v)) v = sk["kind"].S == "mpheal" ? sk["power"].D : sk["power"].D * (1 + 0.05 * (m["lv"].I - 1));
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
