// RPGアトリエ for Unity — エディタ: イベントの かんたん作成 (Web 版 editor.js の EASY と おなじ)
// しゅるいを えらんで 項目を うめるだけで イベントの ページを つくる。ev.easy = { k: しゅるい, ...項目 }
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace RPGAtelier.Tools
{
    public partial class AtelierWindow
    {
        static readonly (string k, string i, string n, string d)[] EZK = {
            ("talk", "💬", "話す人", "話しかけると しゃべる"), ("sign", "🪧", "しらべる もの", "看板・本だな など。しらべると 文が 出る"),
            ("chest", "🎁", "宝箱", "あけると アイテムか お金が 手に はいる (1回だけ)"), ("door", "🚪", "場所移動", "ふむと べつの 場所へ いどう"),
            ("shop", "🏪", "お店", "アイテムを 売る"), ("inn", "🛏", "宿屋", "お金を はらうと HP・MPが かいふく"),
            ("ally", "🤝", "仲間に なる人", "話しかけると 仲間に くわわる (1回だけ)"), ("boss", "🐉", "ボス", "話しかけると 戦闘。たおすと きえる"),
            ("save", "📒", "セーブ地点", "しらべると セーブできる") };
        // 置くときの テンプレートと かんたん作成の しゅるい
        static readonly Dictionary<string, string> EZ_OF = new Dictionary<string, string> { ["npc"] = "talk", ["sign"] = "sign", ["chest"] = "chest", ["door"] = "door", ["stairs"] = "door", ["shop"] = "shop", ["inn"] = "inn", ["ally"] = "ally", ["boss"] = "boss", ["save"] = "save" };
        static bool EzOk(JV e) => e["easy"].IsObj && EZK.Any(z => z.k == e["easy"]["k"].S);

        static IEnumerable<JV> EzMsgs(JV p) => p == null ? Enumerable.Empty<JV>() : p["cmds"].Items.Where(c => c["c"].S == "msg");
        static string EzTxt(JV p) => string.Join("\n\n", EzMsgs(p).Select(c => c["text"].S));
        static JV EzCmd(JV p, string c) => p == null ? null : p["cmds"].Items.FirstOrDefault(x => x["c"].S == c);
        static string EzSpr(JV p, string d) => p != null && p["spr"].S != "" && p["spr"].S != "none" ? p["spr"].S : d;
        static List<JV> EzSplit(string t, string who = "")
        {
            var r = new List<JV>();
            foreach (var s0 in Regex.Split(t ?? "", @"\n[ \t\u3000]*\n")) { var s = s0.Trim('\n'); if (s == "") continue; var m = JV.Obj(); m["c"] = "msg"; m["name"] = who ?? ""; m["text"] = s; r.Add(m); }
            return r;
        }
        static JV EzC(string c) { var o = JV.Obj(); o["c"] = c; return o; }
        static JV EzPage(string spr, IEnumerable<JV> cmds, bool self = false, string trig = "talk")
        {
            var p = NewPage(); p["spr"] = spr; p["trig"] = trig; if (self) p["cond"]["self"] = true; foreach (var c in cmds) p["cmds"].Add(c); return p;
        }

        /// <summary>いまの ページから 項目の はじめの 値を つくる</summary>
        JV EzDef(string k, JV e)
        {
            var o = JV.Obj(); o["k"] = k; var pgs = e["pages"].Items; JV p0 = pgs.Count > 0 ? pgs[0] : null, p1 = pgs.Count > 1 ? pgs[1] : null;
            switch (k)
            {
                case "talk": o["spr"] = EzSpr(p0, "c:man"); o["dir"] = p0 != null ? p0["dir"].I : 0; o["walk"] = p0 != null && (p0["mt"].S == "rand" || p0["walk"].B); o["who"] = EzMsgs(p0).Select(c => c["name"].S).FirstOrDefault() ?? "";
                    o["text"] = EzTxt(p0) != "" ? EzTxt(p0) : "こんにちは！"; o["again"] = p1 != null && p1["cond"]["self"].B ? EzTxt(p1) : ""; break;
                case "sign": o["spr"] = EzSpr(p0, "o:sign"); o["text"] = EzTxt(p0) != "" ? EzTxt(p0) : "← はじまりの村"; break;
                case "chest": { var it = EzCmd(p0, "item"); var gd = EzCmd(p0, "gold"); o["what"] = gd != null && it == null ? "gold" : "item"; o["id"] = it != null ? it["id"].S : P["items"].Count > 0 ? P["items"][0]["id"].S : "";
                    o["n"] = it != null && it["n"].I > 0 ? it["n"].I : 1; o["gold"] = gd != null ? gd["n"].I : 100; o["empty"] = p1 != null ? EzTxt(p1) : "からっぽだ。"; break; }
                case "door": { var mv = EzCmd(p0, "move"); o["look"] = p0 != null && (p0["spr"].S == "o:stairs_down" || p0["spr"].S == "o:stairs_up") ? p0["spr"].S : "none";
                    o["map"] = mv != null && mv["map"].S != "" ? mv["map"].S : P["maps"][0]["id"].S; o["x"] = mv != null ? mv["x"].I : 0; o["y"] = mv != null ? mv["y"].I : 0; o["dir"] = mv != null && !mv["dir"].IsNull ? mv["dir"] : (JV)""; break; }
                case "shop": { o["spr"] = EzSpr(p0, "c:merchant"); o["hello"] = EzTxt(p0); var sh = EzCmd(p0, "shop"); o["items"] = sh != null ? sh["items"].Clone() : JV.Arr(P["items"].Items.Where(i => i["kind"].S != "key").Take(5).Select(i => (JV)i["id"].S)); break; }
                case "inn": { o["spr"] = EzSpr(p0, "c:innkeeper"); var inn = EzCmd(p0, "inn"); o["price"] = inn != null ? inn["price"].I : 10; break; }
                case "ally": { var j = EzCmd(p0, "join"); o["a"] = j != null ? j["a"].S : P["actors"].Count > 1 ? P["actors"][1]["id"].S : P["actors"].Count > 0 ? P["actors"][0]["id"].S : ""; o["text"] = EzTxt(p0) != "" ? EzTxt(p0) : "わたしも つれていって！"; o["lv"] = j != null ? j["lv"].I : 0; break; }
                case "boss":
                    {
                        var cs = p0 != null ? p0["cmds"].Items : new List<JV>(); int bi = cs.FindIndex(c => c["c"].S == "battle");
                        string Tx(IEnumerable<JV> L) => string.Join("\n\n", L.Where(c => c["c"].S == "msg").Select(c => c["text"].S));
                        o["spr"] = EzSpr(p0, "o:crystal"); var big = P["enemies"].Items.FirstOrDefault(x => x["big"].B) ?? P["enemies"].Items.LastOrDefault();
                        o["en"] = bi >= 0 && cs[bi]["en"].Count > 0 ? cs[bi]["en"][0].S : big != null ? big["id"].S : "";
                        o["before"] = bi >= 0 ? Tx(cs.Take(bi)) : "グオオオオ…！"; o["after"] = bi >= 0 ? Tx(cs.Skip(bi + 1)) : "ボスを たおした！"; break;
                    }
                case "save": o["spr"] = EzSpr(p0, "o:crystal"); o["heal"] = p0 == null || EzCmd(p0, "heal") != null; break;
            }
            return o;
        }

        /// <summary>項目から ページを つくる</summary>
        JV EzBuild(JV o)
        {
            var r = JV.Arr();
            switch (o["k"].S)
            {
                case "talk":
                    {
                        var ag = EzSplit(o["again"].S, o["who"].S); var c1 = EzSplit(o["text"].S, o["who"].S); if (ag.Count > 0) { var s = EzC("self"); s["on"] = true; c1.Add(s); }
                        JV Base(JV p) { p["dir"] = o["dir"].I; p["mt"] = o["walk"].B ? "rand" : ""; return p; }
                        r.Add(Base(EzPage(o["spr"].Or("c:man"), c1))); if (ag.Count > 0) r.Add(Base(EzPage(o["spr"].Or("c:man"), ag, true))); break;
                    }
                case "sign": r.Add(EzPage(o["spr"].Or("none"), EzSplit(o["text"].S))); break;
                case "chest":
                    {
                        var se = EzC("se"); se["s"] = "chest"; JV g; if (o["what"].S == "gold") { g = EzC("gold"); g["n"] = Mathf.Max(1, o["gold"].I); } else { g = EzC("item"); g["id"] = o["id"].S; g["n"] = Mathf.Max(1, o["n"].I); }
                        var s = EzC("self"); s["on"] = true; r.Add(EzPage("o:chest", new[] { se, g, s })); r.Add(EzPage("o:chest_open", EzSplit(o["empty"].S), true)); break;
                    }
                case "door": { var mv = EzC("move"); mv["map"] = o["map"].S; mv["x"] = o["x"].I; mv["y"] = o["y"].I; mv["dir"] = o["dir"].S == "" ? (JV)"" : o["dir"].I; r.Add(EzPage(o["look"].Or("none"), new[] { mv }, false, "touch")); break; }
                case "shop": { var c = EzSplit(o["hello"].S); var sh = EzC("shop"); sh["items"] = o["items"].IsArr ? o["items"].Clone() : JV.Arr(); c.Add(sh); r.Add(EzPage(o["spr"].Or("c:merchant"), c)); break; }
                case "inn": { var inn = EzC("inn"); inn["price"] = o["price"].I; r.Add(EzPage(o["spr"].Or("c:innkeeper"), new[] { inn })); break; }
                case "ally":
                    {
                        var a = P["actors"].Items.FirstOrDefault(x => x["id"].S == o["a"].S); var c = EzSplit(o["text"].S, a != null ? a["name"].S : "");
                        var j = EzC("join"); j["a"] = o["a"].S; j["lv"] = o["lv"].I; c.Add(j); var s = EzC("self"); s["on"] = true; c.Add(s);
                        r.Add(EzPage(a != null && a["spr"].S != "" ? a["spr"].S : "c:mage", c)); r.Add(EzPage("none", new JV[0], true)); break;
                    }
                case "boss":
                    {
                        var c = EzSplit(o["before"].S); var b = EzC("battle"); b["en"] = o["en"].S != "" ? JV.Arr(new JV[] { o["en"].S }) : JV.Arr(); b["boss"] = true; c.Add(b); c.AddRange(EzSplit(o["after"].S));
                        var s = EzC("self"); s["on"] = true; c.Add(s); r.Add(EzPage(o["spr"].Or("o:crystal"), c)); r.Add(EzPage("none", new JV[0], true)); break;
                    }
                case "save": { var c = new List<JV>(); if (o["heal"].B) c.Add(EzC("heal")); c.Add(EzC("save")); r.Add(EzPage(o["spr"].Or("o:crystal"), c)); break; }
            }
            return r;
        }

        /// <summary>くらべる ための かたち (編集画面が たす いつもの 値を のぞいて、キーを ならべる)</summary>
        static string EzNorm(JV pages)
        {
            var sb = new StringBuilder();
            foreach (var q in pages.Items)
            {
                var o = q.Clone(); var c = o["cond"].IsObj ? o["cond"].Clone() : JV.Obj();
                if (o["spd"].I == 3) o.Remove("spd"); if (o["freq"].I == 3) o.Remove("freq"); if (o["pri"].S == "same") o.Remove("pri"); if (o["mt"].S == "") o.Remove("mt"); o.Remove("walk");
                foreach (var k in new[] { "sw", "sw2", "v", "vc", "vv", "self", "item", "selfK" }) if (!c[k].B) c.Remove(k);
                if (c["swc"].Count == 0) c.Remove("swc"); if (c["vrc"].Count == 0) c.Remove("vrc"); o["cond"] = c; Canon(o, sb); sb.Append('|');
            }
            return sb.ToString();
        }
        static void Canon(JV v, StringBuilder sb)
        {
            if (v.IsObj) { sb.Append('{'); foreach (var kv in v.Pairs.OrderBy(x => x.Key, System.StringComparer.Ordinal)) { sb.Append(kv.Key).Append(':'); Canon(kv.Value, sb); sb.Append(','); } sb.Append('}'); }
            else if (v.IsArr) { sb.Append('['); foreach (var x in v.Items) { Canon(x, sb); sb.Append(','); } sb.Append(']'); }
            else sb.Append(v.ToJson());
        }
        bool EzSame(JV e) => EzOk(e) && EzNorm(EzBuild(e["easy"])) == EzNorm(e["pages"]);

        /// <summary>かんたん作成の 画面</summary>
        void EasyGUI(EventEditWindow w)
        {
            var e = w.ev;
            w.scL = EditorGUILayout.BeginScrollView(w.scL);
            if (!EzOk(e))
            {
                EditorGUILayout.HelpBox("どんな イベントに する？ えらんで 項目を うめるだけで できます。こまかく つくるときは「🛠 イベント作成」へ。", MessageType.None);
                for (int i = 0; i < EZK.Length; i++)
                {
                    var z = EZK[i];
                    if (GUILayout.Button($"{z.i}  {z.n}　— {z.d}", new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleLeft }, GUILayout.Height(28)))
                    {
                        bool used = e["pages"].Items.Any(q => q["cmds"].Count > 0);
                        if (!used || EditorUtility.DisplayDialog("RPGアトリエ", "いまの ページは かんたん作成の 形に 作りなおされます。よいですか？", "つくる", "やめる"))
                        { var k = z.k; var nm = z.n; Do(() => { e["easy"] = EzDef(k, e); var n0 = e["name"].S; if (n0 == "" || n0.StartsWith("イベント") || L("templates").Items.Any(t => t[1].S == n0)) e["name"] = nm; e["pages"] = EzBuild(e["easy"]); dirty = true; }); }
                    }
                }
                EditorGUILayout.EndScrollView(); return;
            }
            var o = e["easy"]; var zk = EZK.First(x => x.k == o["k"].S);
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
            GUILayout.Label($"{zk.i}  {zk.n}", EditorStyles.boldLabel); GUILayout.Label(zk.d, EditorStyles.miniLabel); GUILayout.FlexibleSpace();
            if (GUILayout.Button("しゅるいを かえる", GUILayout.Width(120))) Do(() => e.Remove("easy"));
            EditorGUILayout.EndHorizontal();
            switch (o["k"].S)
            {
                case "talk":
                    SpriteField("見た目", o, "spr"); PopupJV("むき", o, "dir", new List<(JV, string)> { (0, "下"), (1, "左"), (2, "右"), (3, "上") }); BoolF("うろうろ 歩く", o, "walk");
                    TextF("名前 (まどに 出る。からで なし)", o, "who"); TextF("セリフ (からの 行を いれると つぎの まどに なる)", o, "text", true); TextF("2回目からの セリフ (からで いつも おなじ)", o, "again", true); break;
                case "sign": SpriteField("見た目", o, "spr"); TextF("書いてある こと (からの 行で つぎの まど)", o, "text", true); break;
                case "chest":
                    PopupJV("中身", o, "what", new List<(JV, string)> { ("item", "アイテム"), ("gold", "お金") });
                    if (o["what"].S == "gold") IntF("お金", o, "gold", 1, 999999); else { PopupJV("アイテム", o, "id", IdList("items")); IntF("数", o, "n", 1, 99); }
                    TextF("あけた あとに しらべた ときの ことば (からで なにも 出ない)", o, "empty"); break;
                case "door":
                    PopupJV("見た目", o, "look", new List<(JV, string)> { ("none", "なし (見えない)"), ("o:stairs_down", "くだり 階段"), ("o:stairs_up", "のぼり 階段") });
                    EditorGUILayout.BeginHorizontal(); EditorGUILayout.LabelField("行き先", $"{NameOf(P["maps"], o["map"].S)} ({o["x"].I}, {o["y"].I})");
                    if (GUILayout.Button("🎯 マップで えらぶ", GUILayout.Width(130))) { var oo = o; Do(() => StartPick(oo)); } EditorGUILayout.EndHorizontal();
                    PopupJV("ついた ときの むき", o, "dir", new List<(JV, string)> { ("", "そのまま"), (0, "下"), (1, "左"), (2, "右"), (3, "上") }); break;
                case "shop": SpriteField("店の人の 見た目", o, "spr"); TextF("あいさつ (からで なし)", o, "hello"); MultiF("売る もの", o, "items", "items"); break;
                case "inn": SpriteField("宿屋の人の 見た目", o, "spr"); IntF("1泊の ねだん", o, "price", 0, 99999); break;
                case "ally": PopupJV("仲間に なる キャラ", o, "a", IdList("actors")); TextF("ことば (からの 行で つぎの まど)", o, "text", true); IntF("レベル (0で キャラの 設定の まま)", o, "lv", 0, 99); break;
                case "boss": SpriteField("見た目", o, "spr"); PopupJV("たたかう 敵", o, "en", IdList("enemies", "(えらぶ)")); TextF("戦闘の まえの ことば", o, "before", true); TextF("たおした あとの ことば", o, "after", true); break;
                case "save": SpriteField("見た目", o, "spr"); BoolF("HPと MPも かいふく する", o, "heal"); break;
            }
            // 項目が かわったら ページを 作りなおす
            var built = EzBuild(o); if (EzNorm(built) != EzNorm(e["pages"])) { e["pages"] = built; selPage = 0; selCmd = null; dirty = true; }
            EditorGUILayout.HelpBox($"できた ページ: {e["pages"].Count}まい・コマンド {e["pages"].Items.Sum(q => q["cmds"].Count)}こ。くわしく 見る・かえるときは「🛠 イベント作成」へ。", MessageType.None);
            EditorGUILayout.EndScrollView();
        }
    }
}
