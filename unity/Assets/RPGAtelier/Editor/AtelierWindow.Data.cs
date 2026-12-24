// RPGアトリエ for Unity — エディタ: データ (仲間・敵・アイテム・わざ)・コモンイベント・ゲームの設定
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace RPGAtelier.Tools
{
    public partial class AtelierWindow
    {
        int dseg; int dsel; int csel;
        static readonly string[] DSEG = { "🧑 仲間", "👾 敵", "🎁 アイテム", "✨ わざ" };
        static readonly string[] DKEY = { "actors", "enemies", "items", "skills" };
        static readonly string[] GK = { "hp", "mp", "atk", "def", "spd" };
        static readonly string[] GN = { "HP", "MP", "こうげき", "ぼうぎょ", "すばやさ" };

        JV NewData(string key)
        {
            var o = JV.Obj();
            switch (key)
            {
                case "actors": o["id"] = "a" + Uid(); o["name"] = "あたらしい仲間"; o["lv"] = 1; o["hp"] = 30; o["mp"] = 5; o["atk"] = 8; o["def"] = 6; o["spd"] = 6; o["skills"] = JV.Arr(); o["spr"] = "pc:squire"; o["face"] = ""; o["g"] = JV.Obj(); o["g"]["type"] = "normal"; break;
                case "enemies": o["id"] = "e" + Uid(); o["name"] = "あたらしい敵"; o["art"] = "slime"; o["col"] = "#4ab0e0"; o["hp"] = 20; o["mp"] = 0; o["atk"] = 8; o["def"] = 4; o["spd"] = 5; o["exp"] = 5; o["gold"] = 5; o["drop"] = ""; o["rate"] = 0; o["skills"] = JV.Arr(); o["lv"] = 1; o["gr"] = "normal"; break;
                case "items": o["id"] = "i" + Uid(); o["name"] = "あたらしい アイテム"; o["kind"] = "heal"; o["val"] = 30; o["price"] = 10; o["desc"] = ""; break;
                default: o["id"] = "s" + Uid(); o["name"] = "あたらしい わざ"; o["kind"] = "atk"; o["mp"] = 3; o["power"] = 15; o["desc"] = ""; break;
            }
            return o;
        }

        void DataTab()
        {
            int ns = GUILayout.Toolbar(dseg, DSEG); if (ns != dseg) Do(() => { dseg = ns; dsel = 0; });
            var key = DKEY[dseg]; var list = P[key];
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.BeginVertical(GUILayout.Width(240));
            sc0 = EditorGUILayout.BeginScrollView(sc0);
            for (int i = 0; i < list.Count; i++) { int ii = i; if (GUILayout.Toggle(i == dsel, list[i]["name"].S, EditorStyles.miniButton) && i != dsel) Do(() => dsel = ii); }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("＋ 新しく")) Do(() => { list.Add(NewData(key)); dsel = list.Count - 1; });
            if (key == "enemies" && L("mons").Items.Any(m => !list.Items.Any(e => e["art"].S == "pc:" + m[0].S)) && GUILayout.Button("🐉 モンスター")) Do(() => { int n = AddMonEnemies(); dsel = list.Count - 1; ShowNotification(new GUIContent(n + "たいの モンスターを 追加しました")); });
            GUI.enabled = list.Count > 0;
            if (GUILayout.Button("⧉ コピー")) Do(() => { var c = list[dsel].Clone(); c["id"] = key.Substring(0, 1) + Uid(); c["name"] = c["name"].S + "2"; list.Items.Insert(dsel + 1, c); dsel++; });
            if (GUILayout.Button("🗑 けす")) Do(() => { if (EditorUtility.DisplayDialog("RPGアトリエ", $"「{list[dsel]["name"].S}」を けしますか？\n(イベントで つかっていると うごかなくなります)", "けす", "やめる")) { list.RemoveAt(dsel); dsel = Mathf.Max(0, dsel - 1); } });
            GUI.enabled = true;
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
            EditorGUILayout.BeginVertical();
            sc1 = EditorGUILayout.BeginScrollView(sc1);
            if (list.Count > 0)
            {
                dsel = Mathf.Clamp(dsel, 0, list.Count - 1); var o = list[dsel];
                switch (key)
                {
                    case "actors": ActorForm(o); break;
                    case "enemies": EnemyForm(o); break;
                    case "items": ItemForm(o); break;
                    default: SkillForm(o); break;
                }
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();
        }

        void ActorForm(JV a)
        {
            FaceField("顔", a, "face", false);
            TextF("名前", a, "name");
            IntF("はじめの レベル", a, "lv", 1, 99);
            for (int i = 0; i < GK.Length; i++) IntF(GN[i] + " (レベル1)", a, GK[i], 0, 99999);
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("成長曲線", EditorStyles.boldLabel);
            GrowSkills(a, "skills");
            EditorGUILayout.Space(6);
            SpriteField("マップで 歩く すがた", a, "spr");
            PopupJV("はじめの さくせん", a, "tac", Pairs(L("tacs")));
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("仲間に なる スイッチ", EditorStyles.boldLabel);
            SwPopup("この スイッチが ON の ときだけ 仲間に できる", a, "jsw", ("(いつでも)"));
            SwPopup("仲間に なったら ON に する スイッチ", a, "onsw", ("(なし)"));
        }

        // 成長曲線と おぼえる わざ (仲間と、仲間に なる 敵で つかう)
        void GrowSkills(JV a, string skKey)
        {
            if (!a["g"].IsObj) { Do(() => a["g"] = JV.Obj()); return; }
            var g = a["g"];
            PopupJV("のび方", g, "type", Pairs(L("gtypes")));
            PopupJV("レベルの あがりやすさ", g, "exp", Pairs(L("etypes")));
            EditorGUILayout.LabelField("レベル99 の つよさ (からっぽ = 自動)", EditorStyles.miniLabel);
            for (int i = 0; i < GK.Length; i++)
            {
                string k = GK[i]; EditorGUILayout.BeginHorizontal();
                string cur = g[k].IsNull ? "" : g[k].S;
                string nv = EditorGUILayout.TextField(GN[i] + " Lv99", cur);
                GUILayout.Label("自動: " + GameData.GrowAuto(a, k), EditorStyles.miniLabel, GUILayout.Width(80));
                if (nv != cur) { var kk = k; if (nv.Trim() == "") Do(() => g.Remove(kk)); else if (int.TryParse(nv, out var n)) Set(g, k, n); }
                EditorGUILayout.EndHorizontal();
            }
            // つよさの 表
            var lvs = new[] { 1, 10, 20, 30, 50, 70, 99 };
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.BeginHorizontal(); GUILayout.Label("レベル", GUILayout.Width(70)); foreach (var lv in lvs) GUILayout.Label(lv.ToString(), GUILayout.Width(48)); EditorGUILayout.EndHorizontal();
            for (int i = 0; i < GK.Length; i++) { EditorGUILayout.BeginHorizontal(); GUILayout.Label(GN[i], GUILayout.Width(70)); foreach (var lv in lvs) GUILayout.Label(GameData.GrowVal(a, GK[i], lv).ToString(), GUILayout.Width(48)); EditorGUILayout.EndHorizontal(); }
            EditorGUILayout.BeginHorizontal(); GUILayout.Label("けいけんち", GUILayout.Width(70)); foreach (var lv in lvs) GUILayout.Label(GameData.ExpNeed(a, lv).ToString(), GUILayout.Width(48)); EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("おぼえる わざ", EditorStyles.boldLabel);
            if (!a[skKey].IsArr) { Do(() => a[skKey] = JV.Arr()); return; }
            var sk = a[skKey];
            for (int i = 0; i < sk.Count; i++)
            {
                int ii = i; EditorGUILayout.BeginHorizontal();
                IntF("レベル", sk[i], "lv", 1, 99); PopupJV(null, sk[i], "s", IdList("skills"));
                if (GUILayout.Button("✕", GUILayout.Width(24))) Do(() => sk.RemoveAt(ii));
                EditorGUILayout.EndHorizontal();
            }
            if (GUILayout.Button("＋ わざを 追加", GUILayout.Width(120)) && P["skills"].Count > 0) Do(() => { var s = JV.Obj(); s["lv"] = 1; s["s"] = P["skills"][0]["id"]; sk.Add(s); });
        }

        void EnemyForm(JV e)
        {
            TextF("名前", e, "name");
            EditorGUILayout.BeginHorizontal();
            var r = GUILayoutUtility.GetRect(96, 96, GUILayout.Width(96), GUILayout.Height(96));
            EditorGUI.DrawRect(r, new Color(0.2f, 0.3f, 0.2f)); var tex = G.Enemy(e); if (tex != null) GUI.DrawTexture(r, tex, ScaleMode.ScaleToFit);
            EditorGUILayout.BeginVertical();
            bool own = e["img"].B;
            int mode = GUILayout.Toolbar(own ? 1 : 0, new[] { "用意された絵", "自分の絵" });
            if (mode == 1 && !own) Do(() => { var k = AddImage("e"); if (k != null) e["img"] = k; });
            if (mode == 0 && own) Set(e, "img", "");
            if (!own)
            {
                EditorGUILayout.BeginHorizontal(); EditorGUILayout.PrefixLabel("見た目");
                if (GUILayout.Button(ArtName(e["art"].Or("slime")) + "  ▼ えらぶ")) { var ee = e; Do(() => OpenArtPicker(ee)); }
                EditorGUILayout.EndHorizontal();
                if (!e["art"].S.StartsWith("pc:"))
                {
                    var col = Gfx.Hex(e["col"].Or("#4ab0e0")); var nc = EditorGUILayout.ColorField("いろ", col);
                    if (nc != col) Set(e, "col", "#" + ColorUtility.ToHtmlStringRGB(nc).ToLower());
                }
            }
            else ImageField("画像", e, "img", "e");
            BoolF("大きく 表示 (ボス用)", e, "big");
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();
            foreach (var (k, n, max) in new[] { ("hp", "HP", 99999), ("mp", "MP", 999), ("atk", "こうげき", 9999), ("def", "ぼうぎょ", 9999), ("spd", "すばやさ", 999), ("exp", "けいけんち", 99999), ("gold", "お金", 99999) }) IntF(n, e, k, 0, max);
            PopupJV("おとす アイテム", e, "drop", IdList("items", "(なし)"));
            if (e["drop"].B) IntF("おとす 確率 (%)", e, "rate", 0, 100);
            MultiF("つかう わざ", e, "skills", "skills");
            PopupJV("弱点 (ダメージ 2ばい)", e, "weak", Pairs(L("els"))); PopupJV("つよい 属性 (ダメージ はんぶん)", e, "res", Pairs(L("els")));
            PopupJV("こうげきに つく 状態異常", e, "ail", Pairs(L("ails"))); if (e["ail"].S != "") IntF("かかる 確率 (%)", e, "ailP", 1, 100);
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("仲間に なる", EditorStyles.boldLabel);
            IntF("たおしたあと 仲間に なりたがる 確率 (%)", e, "jr", 0, 100);
            if (e["jr"].I <= 0) BoolF("イベントの「仲間がふえる」で 仲間に する", e, "jev");
            if (e["jr"].I > 0) IntF("おなじ 敵が 仲間に なれる 数", e, "jmax", 1, 9);
            SwPopup("この スイッチが ON の ときだけ 仲間に できる (戦闘でも イベントでも)", e, "jsw", ("(いつでも)"));
            SwPopup("仲間に なったら ON に する スイッチ", e, "onsw", ("(なし)"));
            if (e["jr"].I > 0 || e["jsw"].I > 0 || e["onsw"].I > 0 || e["jev"].B)
            {
                if (e["jr"].I > 0) TextF("おきあがったときの ことば (からで いつもの)", e, "jmsg");
                TextF("仲間に なったときの 名前 (からで 敵の 名前)", e, "jn");
                IntF("仲間に なったときの レベル", e, "jlv", 1, 99);
                PopupJV("仲間に なったときの さくせん", e, "jtac", Pairs(L("tacs")));
                EditorGUILayout.LabelField("仲間に なったあとの 成長 (レベル1 = この敵の つよさ)", EditorStyles.miniBoldLabel);
                GrowSkills(e, "jsk");
                EditorGUILayout.LabelField("(おぼえる わざが からなら「つかう わざ」を レベル1から)", EditorStyles.miniLabel);
                SpriteField("マップで 歩く すがた (先頭に したとき)", e, "jspr");
            }
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("レベルと バランス", EditorStyles.boldLabel);
            IntF("この敵の レベル", e, "lv", 1, 99);
            PopupJV("レベルでの 伸び方", e, "gr", Pairs(L("egr")));
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.BeginHorizontal(); GUILayout.Label("レベル", GUILayout.Width(60)); foreach (var n in new[] { "HP", "こうげき", "ぼうぎょ", "けいけんち" }) GUILayout.Label(n, GUILayout.Width(64)); EditorGUILayout.EndHorizontal();
            foreach (var lv in new[] { 1, 5, 10, 20, 30, 50, 99 })
            {
                var x = GameData.EnemyAt(e, lv, P["diff"].S); EditorGUILayout.BeginHorizontal(); GUILayout.Label(lv.ToString(), GUILayout.Width(60));
                foreach (var k in new[] { "hp", "atk", "def", "exp" }) GUILayout.Label(x[k].I.ToString(), GUILayout.Width(64)); EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.EndVertical();
        }
        void ItemForm(JV o)
        {
            TextF("名前", o, "name");
            IconField(o);
            PopupJV("しゅるい", o, "kind", Pairs(L("itemKinds")));
            var vl = new Dictionary<string, string> { ["heal"] = "かいふくする HP", ["mp"] = "かいふくする MP", ["revive"] = "いきかえった時の HP(%)", ["weapon"] = "こうげき +", ["armor"] = "ぼうぎょ +", ["key"] = "(つかわない)", ["cure"] = "(つかわない)", ["acc"] = "のびる 数 (マイナスも できる)" };
            bool acc = o["kind"].S == "acc";
            if (acc) PopupJV("のびる つよさ", o, "st", Pairs(L("accSt")));
            if (!acc || o["st"].S != "") IntF(vl.TryGetValue(o["kind"].S, out var lab) ? lab : "あたい", o, "val", -999, 99999);
            if (acc) { PopupJV("ふせぐ 状態異常", o, "guard", Pairs(L("accGuard"))); PopupJV("つよくなる 属性 (ダメージ はんぶん)", o, "elr", Pairs(L("els"))); }
            IntF("ねだん", o, "price", 0, 999999);
            TextF("せつめい", o, "desc");
        }
        void SkillForm(JV o)
        {
            TextF("名前", o, "name");
            IconField(o);
            PopupJV("しゅるい", o, "kind", Pairs(L("skillKinds")));
            IntF("つかう MP", o, "mp", 0, 999);
            if (o["kind"].S.Contains("buff"))
            {
                PopupJV("かわる つよさ", o, "bst", new List<(JV, string)> { ("atk", "こうげき"), ("def", "ぼうぎょ"), ("spd", "すばやさ") });
                PopupJV("かわる 大きさ", o, "bn", new List<(JV, string)> { (1, "1だんかい (25%)"), (2, "2だんかい (50%)") });
                IntF("つづく ターン", o, "bt", 1, 9);
            }
            else IntF("いりょく", o, "power", 0, 99999);
            if (o["kind"].S == "atk" || o["kind"].S == "all") BoolF("こうげき力で ダメージが かわる (剣わざ)", o, "phys");
            if (o["kind"].S == "atk" || o["kind"].S == "all") { PopupJV("状態異常を つける", o, "ail", Pairs(L("ails"))); if (o["ail"].S != "") IntF("かかる 確率(%)", o, "ailP", 1, 100); }
            PopupJV("エフェクト", o, "fx", L("skillFx").Items.Select(x => ((JV)x[0].S, x[1].S)).ToList()); FxPreview(o["fx"].S);
            if (o["kind"].S == "atk" || o["kind"].S == "all") PopupJV("属性", o, "el", Pairs(L("skillEl")));
            TextF("せつめい", o, "desc");
        }

        // ---------- コモンイベント ----------
        void CommonTab()
        {
            var list = P["commons"];
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.BeginVertical(GUILayout.Width(240));
            EditorGUILayout.HelpBox("何回も つかう うごきを 1つに まとめて、イベントの「コモンイベント」コマンドで よびだせます。", MessageType.None);
            for (int i = 0; i < list.Count; i++) { int ii = i; if (GUILayout.Toggle(i == csel, list[i]["name"].S, EditorStyles.miniButton) && i != csel) Do(() => { csel = ii; selCmd = null; }); }
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("＋ 新しく")) Do(() => { var c = JV.Obj(); c["id"] = "c" + Uid(); c["name"] = "コモン" + (list.Count + 1); c["cmds"] = JV.Arr(); list.Add(c); csel = list.Count - 1; });
            GUI.enabled = list.Count > 0;
            if (GUILayout.Button("🗑 けす")) Do(() => { if (EditorUtility.DisplayDialog("RPGアトリエ", "けしますか？", "けす", "やめる")) { list.RemoveAt(csel); csel = Mathf.Max(0, csel - 1); } });
            GUI.enabled = true;
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
            EditorGUILayout.BeginVertical();
            sc3 = EditorGUILayout.BeginScrollView(sc3);
            if (list.Count > 0)
            {
                csel = Mathf.Clamp(csel, 0, list.Count - 1); var c = list[csel];
                TextF("名前", c, "name");
                if (!c["cmds"].IsArr) Do(() => c["cmds"] = JV.Arr()); else CmdList(c["cmds"], 0, CurMap);
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();
        }

        // ---------- ゲームの設定 ----------
        void SettingsTab()
        {
            sc3 = EditorGUILayout.BeginScrollView(sc3);
            EditorGUILayout.LabelField("タイトル画面", EditorStyles.boldLabel);
            var t = P["title"];
            TextF("ゲームの 名前", t, "name"); TextF("サブタイトル", t, "sub");
            PopupJV("タイトルの 曲", t, "bgm", Pairs(L("bgms")));
            PopupJV("背景", t, "bg", Pairs(L("bbgs")));
            ImageField("タイトルの 絵", t, "img", "t");
            TextF("ファイルの 名前 (一覧用)", P, "name");
            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("はじまり", EditorStyles.boldLabel);
            var s = P["start"];
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("スタート地点", $"{NameOf(P["maps"], s["map"].S)} ({s["x"].I}, {s["y"].I})");
            if (GUILayout.Button("🎯 マップで えらぶ", GUILayout.Width(130))) Do(() => StartPick(s));
            EditorGUILayout.EndHorizontal();
            int pm = P["pmax"].I > 0 ? Mathf.Min(6, P["pmax"].I) : 4, pm2 = EditorGUILayout.IntSlider("パーティの 人数", pm, 1, 6); if (pm2 != pm) Set(P, "pmax", pm2);
            int rm = P["rmax"].IsNull ? 99 : P["rmax"].I, rm2 = EditorGUILayout.IntSlider("酒場に あずけられる 人数 (0で なし)", rm, 0, 99); if (rm2 != rm) Set(P, "rmax", rm2);
            MultiF($"はじめの 仲間 ({pm2}人まで)", P, "party", "actors", pm2);
            IntF("はじめの お金", P, "gold", 0, 9999999);
            PopupJV("むずかしさ", P, "diff", Pairs(L("diffs")));
            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("スイッチの 名前", EditorStyles.boldLabel);
            NameTable(P["swNames"], "スイッチ");
            EditorGUILayout.LabelField("変数の 名前", EditorStyles.boldLabel);
            NameTable(P["varNames"], "変数");
            EditorGUILayout.EndScrollView();
        }
        bool showAllNames;
        void NameTable(JV names, string def)
        {
            bool sw = def == "スイッチ"; int all = sw ? System.Math.Max(50, GameData.SwN(P)) : System.Math.Max(50, GameData.VarN(P));
            int n = showAllNames ? all : 10;
            for (int i = 1; i <= n; i++) { var k = i.ToString(); string cur = names[k].S, nv = EditorGUILayout.TextField($"{i}", cur, GUILayout.MaxWidth(420)); if (nv != cur) Set(names, k, nv); }
            if (!showAllNames && GUILayout.Button("ぜんぶ 出す", GUILayout.Width(100))) Do(() => showAllNames = true);
            if (showAllNames && GUILayout.Button($"＋ 10こ ふやす (いま {all}こ)", GUILayout.Width(180))) Do(() => P[sw ? "swN" : "varN"] = System.Math.Min(500, all + 10));
        }
    }
}
