// RPGアトリエ for Unity — エディタ: さがす・まとめて置きかえ (Web 版 findSheet と おなじ)
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace RPGAtelier.Tools
{
    public partial class AtelierWindow
    {
        bool showFind; int findKind; string findQ = "", findTo = ""; int findSel = 1, findToSel = 1; Vector2 scF;
        static readonly string[] FIND_K = { "ことば", "スイッチ", "変数", "アイテム" };
        static readonly (string k, string t)[] COND_F = { ("sw", "sw"), ("sw2", "sw"), ("v", "var"), ("item", "item") };

        class Hit { public JV map, ev, ce, o, c; public int pi; public string k, t, s; public bool cond; }

        void EachField(Action<Hit> fn)
        {
            void Walk(JV cmds, Hit at)
            {
                foreach (var c in cmds.Items)
                {
                    if (!c.IsObj) continue;
                    var d = Defs["cmds"][c["c"].S];
                    foreach (var f in d["f"].Items)
                        if (When(f["when"].S, c)) fn(new Hit { map = at.map, ev = at.ev, ce = at.ce, pi = at.pi, o = c, c = c, k = f["k"].S, t = f["t"].S });
                    foreach (var kv in c.Pairs)
                    {
                        if (!kv.Value.IsArr || kv.Key == "opts") continue;
                        foreach (var x in kv.Value.Items) { if (x.IsArr) Walk(x, at); else if (x.IsObj && x.Has("c")) { var one = JV.Arr(); one.Add(x); Walk(one, at); } }
                    }
                }
            }
            foreach (var m in P["maps"].Items) foreach (var ev in m["events"].Items.Concat(m["mevs"].Items))
                for (int pi = 0; pi < ev["pages"].Count; pi++)
                {
                    var pg = ev["pages"][pi]; var at = new Hit { map = m, ev = ev, pi = pi };
                    if (pg["cond"].IsObj) foreach (var (k, t) in COND_F) fn(new Hit { map = m, ev = ev, pi = pi, o = pg["cond"], k = k, t = t, cond = true });
                    foreach (var q in pg["cond"]["swc"].Items) fn(new Hit { map = m, ev = ev, pi = pi, o = q, k = "n", t = "sw", cond = true });
                    foreach (var q in pg["cond"]["vrc"].Items) { fn(new Hit { map = m, ev = ev, pi = pi, o = q, k = "n", t = "var", cond = true }); fn(new Hit { map = m, ev = ev, pi = pi, o = q, k = "ref", t = "var", cond = true }); }
                    Walk(pg["cmds"], at);
                }
            foreach (var ce in P["commons"].Items) Walk(ce["cmds"], new Hit { ce = ce });
        }

        static readonly string[] KIND_T = { "text", "sw", "var", "item" };
        string FindQ => findKind == 0 ? findQ : findKind >= 3 ? FindId(findSel) : findSel.ToString();
        string FindTo => findKind == 0 ? findTo : findKind == 3 ? (P["items"].Count > 0 ? P["items"][Mathf.Clamp(findToSel, 0, P["items"].Count - 1)]["id"].S : "") : findToSel.ToString();

        List<Hit> FindHits(int kind, string q)
        {
            var r = new List<Hit>(); string kt = kind < 4 ? KIND_T[kind] : "";
            EachField(x =>
            {
                var v = x.o[x.k];
                if (kind == 0)
                {
                    if (string.IsNullOrEmpty(q)) return;
                    if ((x.t == "text" || x.t == "area") && v.IsStr && v.S.Contains(q)) { x.s = v.S; r.Add(x); }
                    else if (x.t == "opts" && v.IsArr && v.Items.Any(s => s.S.Contains(q))) { x.s = string.Join(" / ", v.Items.Select(s => s.S)); r.Add(x); }
                }
                else if (kind >= 3) { if (MatchKind(kind, x, q)) r.Add(x); }
                else if (x.t == kt && !v.IsNull && v.S != "" && v.S == q) r.Add(x);
            });
            return r;
        }
        int FindReplace(int kind, string q, string to)
        {
            int n = 0;
            foreach (var x in FindHits(kind, q))
            {
                var v = x.o[x.k];
                if (kind == 0)
                {
                    if (v.IsStr) x.o[x.k] = v.S.Replace(q, to);
                    else { var a = JV.Arr(); foreach (var s in v.Items) a.Add(s.S.Replace(q, to)); x.o[x.k] = a; }
                }
                else x.o[x.k] = kind == 3 ? new JV(to) : new JV(int.Parse(to));
                n++;
            }
            return n;
        }

        bool svList; int svlKind = 1;
        /// <summary>スイッチ・変数の 一覧 (Web 版 svListSheet と おなじ): 番号ごとに かえる 所と しらべる 所を かぞえる</summary>
        void SvListView()
        {
            svlKind = GUILayout.Toolbar(svlKind - 1, new[] { "🔘 スイッチ", "🔢 変数" }) + 1; string t = svlKind == 1 ? "sw" : "var", w = svlKind == 1 ? "スイッチ" : "変数", setW = svlKind == 1 ? "ON/OFF に する" : "かえる";
            var U = new SortedDictionary<int, int[]>();
            EachField(x => { if (x.t != t) return; int n = x.o[x.k].I; if (n <= 0) return; if (!U.TryGetValue(n, out var u)) U[n] = u = new int[2]; if (x.cond || (x.c != null && x.c["c"].S == "if")) u[1]++; else if (x.c != null && (x.c["c"].S == "sw" || x.c["c"].S == "var")) u[0]++; else u[1]++; });
            var tbl = P[svlKind == 1 ? "swNames" : "varNames"]; foreach (var kp in tbl.Pairs) if (int.TryParse(kp.Key, out var n) && n > 0 && kp.Value.S != "" && !U.ContainsKey(n)) U[n] = new int[2];
            EditorGUILayout.LabelField($"名前を クリックすると、つかっている 場所が 見られます。⚠ は「{setW} 所が ない」か「しらべる 所が ない」{w}です。", EditorStyles.wordWrappedMiniLabel);
            scF = EditorGUILayout.BeginScrollView(scF, GUILayout.ExpandHeight(true));
            if (U.Count == 0) EditorGUILayout.LabelField($"まだ {w}を つかっていません。");
            foreach (var kv in U)
            {
                int n = kv.Key; var u = kv.Value; string warn = u[0] == 0 && u[1] == 0 ? "どこでも つかっていません" : u[0] == 0 ? $"{setW} 所が ありません" : u[1] == 0 ? "しらべる 所が ありません" : "";
                if (GUILayout.Button($"{n}: {tbl[n.ToString()].Or(w + n)}\n{setW} {u[0]}か所・しらべる {u[1]}か所" + (warn != "" ? "   ⚠ " + warn : ""), new GUIStyle(EditorStyles.miniButton) { alignment = TextAnchor.MiddleLeft, fixedHeight = 34, wordWrap = true }))
                { int nn = n; Do(() => { svList = false; findKind = svlKind; findSel = findToSel = nn; }); }
            }
            EditorGUILayout.EndScrollView();
        }
        void FindView()
        {
            if (GUILayout.Button(svList ? "← さがす・置きかえ に もどる" : "📋 スイッチ・変数の 一覧")) { svList = !svList; GUIUtility.keyboardControl = 0; }
            if (svList) { SvListView(); return; }
            int nk = GUILayout.SelectionGrid(findKind, FIND_K2, 4); if (nk != findKind) { findKind = nk; findSel = findToSel = kind0(nk); }
            int kind0(int k) => k >= 3 ? 0 : 1;
            string[] Names()
            {
                if (findKind >= 3) return P[FIND_TBL[findKind]].Items.Select(i => i["name"].Or("(なまえ なし)")).ToArray();
                var tbl = P[findKind == 1 ? "swNames" : "varNames"]; string w = findKind == 1 ? "スイッチ" : "変数";
                return Enumerable.Range(0, 51).Select(i => i == 0 ? "-" : $"{i}: {tbl[i.ToString()].Or(w + i)}").ToArray();
            }
            if (findKind == 0) findQ = EditorGUILayout.TextField("さがす ことば", findQ);
            else findSel = EditorGUILayout.Popup("さがす", findSel, Names());
            var hits = FindHits(findKind, FindQ);
            EditorGUILayout.LabelField(findKind == 0 && findQ == "" ? "ことばを 入れてね" : $"{hits.Count}こ 見つかりました (クリックで その イベントを ひらく)", EditorStyles.miniLabel);
            scF = EditorGUILayout.BeginScrollView(scF, GUILayout.ExpandHeight(true));
            foreach (var x in hits)
            {
                string where = x.ce != null ? $"コモン「{x.ce["name"].S}」" : $"{x.map["name"].S} ({x.ev["x"].I}, {x.ev["y"].I}) {x.ev["name"].Or("イベント")}・ページ{x.pi + 1}";
                string what = x.cond ? "ページの 条件" : Defs["cmds"][x.c["c"].S]["n"].Or(x.c["c"].S) + (x.s != null ? "：" + x.s.Replace("\n", " ") : "");
                if (what.Length > 60) what = what.Substring(0, 60) + "…";
                if (GUILayout.Button(where + "\n" + what, new GUIStyle(EditorStyles.miniButton) { alignment = TextAnchor.MiddleLeft, fixedHeight = 34, wordWrap = true }) && x.ce == null)
                {
                    var hx = x; Do(() => { mi = P["maps"].Items.IndexOf(hx.map); showFind = false; layer = 2; OpenEvent(hx.map, hx.ev, false); });
                }
            }
            EditorGUILayout.EndScrollView();
            if (findKind >= 3 && findKind <= 6) { var D = DataRefs(FindQ); if (D.Count > 0) { EditorGUILayout.LabelField("データで つかっている ところ", EditorStyles.boldLabel); foreach (var d in D) EditorGUILayout.LabelField("・" + d, EditorStyles.miniLabel); } }
            if (hits.Count == 0 || findKind >= 4) return;
            EditorGUILayout.LabelField("まとめて 置きかえ", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            if (findKind == 0) findTo = EditorGUILayout.TextField(findTo); else findToSel = EditorGUILayout.Popup(findToSel, Names());
            if (GUILayout.Button($"{hits.Count}こ ぜんぶ 置きかえ", GUILayout.Width(150)))
            {
                string q = FindQ, to = FindTo;
                if (q == to) ShowNotification(new GUIContent("おなじ ものには 置きかえられません"));
                else if (EditorUtility.DisplayDialog("RPGアトリエ", $"{hits.Count}か所 ぜんぶ 置きかえますか？", "置きかえる", "やめる"))
                    Do(() =>
                    {
                        Backup("before", "まとめて置きかえ"); Pushundo(); int n = FindReplace(findKind, q, to); ShowNotification(new GUIContent($"{n}か所 置きかえました"));
                        if (findKind == 0) findQ = to; else findSel = findToSel;
                    });
            }
            EditorGUILayout.EndHorizontal();
        }
    }
}
