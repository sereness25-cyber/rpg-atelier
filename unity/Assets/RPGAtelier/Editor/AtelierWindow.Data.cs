// RPGスタジオ for Unity — エディタ: データ (仲間・敵・アイテム・わざ)・コモンイベント・ゲームの設定
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace RPGAtelier.Tools
{
    public partial class AtelierWindow
    {
        int dseg; int dsel; int csel;
        static readonly string[] DSEG = { "🧑 仲間", "🎓 職業", "🤺 構え", "👾 敵", "✨ スキル", "💫 状態", "🎁 アイテム", "🧩 セット", "⚒️ 合成", "🏆 実績", "📜 依頼" };
        // 編集の タブ (データの しゅるいごとに さいごに えらんだ タブを おぼえる)
        readonly Dictionary<string, int> tabMem = new Dictionary<string, int>();
        int TabBar(string key, string[] names)
        {
            tabMem.TryGetValue(key, out int t); t = Mathf.Clamp(t, 0, names.Length - 1);
            int n = GUILayout.Toolbar(t, names, GUILayout.Height(24)); if (n != t) { tabMem[key] = n; GUI.FocusControl(null); }
            EditorGUILayout.Space(4); return n;
        }
        static readonly string[] DKEY = { "actors", "classes", "stances", "enemies", "skills", "ails", "items", "sets", "recipes", "achs", "reqs" };
        // 属性・状態異常の えらび (自分で つくった ものも)
        List<(JV v, string n)> PL(string key)
        {
            var r = Pairs(L(key));
            if (key == "els" || key == "skillEl") foreach (var e in P["els"].Items) r.Add((e["id"].S, e["name"].S));
            if (key == "ails" || key == "accGuard") foreach (var e in P["ails"].Items) r.Add((e["id"].S, (e["good"].B ? "⬆ " : "") + e["name"].S));
            return r;
        }
        List<(JV, string)> RaceOpts() { var r = new List<(JV, string)> { ("", "なし") }; foreach (var e in P["races"].Items) r.Add((e["id"].S, e["name"].S)); return r; }
        List<(JV, string)> ClsOpts() { var r = new List<(JV, string)> { ("", "なし") }; foreach (var e in P["classes"].Items) r.Add((e["id"].S, e["name"].S)); return r; }
        List<(string, string)> CatOpts() => P["ecats"].Items.Select(c => (c["id"].S, c["name"].S)).ToList();
        static readonly string[] GK = { "hp", "mp", "atk", "def", "spd", "mat", "mdf" };
        static readonly string[] GN = { "HP", "MP", "攻撃力", "防御力", "素早さ", "魔力", "魔力防御" };

        JV NewData(string key)
        {
            var o = JV.Obj();
            switch (key)
            {
                case "actors": o["id"] = "a" + Uid(); o["name"] = "新しい仲間"; o["lv"] = 1; o["hp"] = 30; o["mp"] = 5; o["atk"] = 8; o["def"] = 6; o["spd"] = 6; o["skills"] = JV.Arr(); o["spr"] = "pc:squire"; o["face"] = ""; o["g"] = JV.Obj(); o["g"]["type"] = "normal"; break;
                case "enemies": o["id"] = "e" + Uid(); o["name"] = "新しい敵"; o["art"] = "slime"; o["col"] = "#4ab0e0"; o["hp"] = 20; o["mp"] = 0; o["atk"] = 8; o["def"] = 4; o["spd"] = 5; o["exp"] = 5; o["gold"] = 5; o["drop"] = ""; o["rate"] = 0; o["skills"] = JV.Arr(); o["lv"] = 1; o["gr"] = "normal"; break;
                case "items": o["id"] = "i" + Uid(); o["name"] = "新しいアイテム"; o["kind"] = "heal"; o["val"] = 30; o["price"] = 10; o["desc"] = ""; break;
                case "classes": o["id"] = "j" + Uid(); o["name"] = "新しい職業"; o["skills"] = JV.Arr(); break;
                case "sets": o["id"] = "q" + Uid(); o["name"] = "新しいセット"; o["items"] = JV.Arr(); break;
                case "recipes": o["id"] = "r" + Uid(); o["out"] = P["items"].Count > 0 ? P["items"][0]["id"].S : ""; o["outN"] = 1; o["mats"] = JV.Arr(); o["gold"] = 0; break;
                case "stances": o["id"] = "k" + Uid(); o["name"] = "新しい構え"; o["s_atk"] = 100; o["s_def"] = 100; o["s_spd"] = 100; break;
                case "reqs": o["id"] = "w" + Uid(); o["name"] = "新しい依頼"; o["desc"] = ""; o["c"] = "item"; o["it"] = P["items"].Count > 0 ? P["items"][0]["id"].S : ""; o["en"] = P["enemies"].Count > 0 ? P["enemies"][0]["id"].S : ""; o["n"] = 3; o["take"] = true; o["gold"] = 100; o["exp"] = 0; break;
                case "achs": o["id"] = "h" + Uid(); o["name"] = "新しい実績"; o["desc"] = ""; o["c"] = "wins"; o["v"] = 10; break;
                case "ails": o["id"] = "al" + Uid(); o["name"] = "新しい状態"; o["col"] = "#ff8a4a"; o["type"] = "none"; o["t"] = 3; o["sm_atk"] = 120; break;
                default: o["id"] = "s" + Uid(); o["name"] = "新しいスキル"; o["kind"] = "atk"; o["mp"] = 3; o["power"] = 15; o["desc"] = ""; break;
            }
            return o;
        }

        void DataTab()
        {
            int ns = GUILayout.SelectionGrid(dseg, DSEG, 5, GUILayout.Height(44)); if (ns != dseg) Do(() => { dseg = ns; dsel = 0; });
            var key = DKEY[dseg]; if (!P[key].IsArr) P[key] = JV.Arr(); var list = P[key];
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.BeginVertical(GUILayout.Width(240));
            sc0 = EditorGUILayout.BeginScrollView(sc0);
            for (int i = 0; i < list.Count; i++) { int ii = i; if (GUILayout.Toggle(i == dsel, list[i]["name"].S, EditorStyles.miniButton) && i != dsel) Do(() => dsel = ii); }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("＋ 新規作成")) Do(() => { list.Add(NewData(key)); dsel = list.Count - 1; });
            if (key == "enemies" && L("mons").Items.Any(m => !list.Items.Any(e => e["art"].S == "pc:" + m[0].S)) && GUILayout.Button("🐉 モンスター")) Do(() => { int n = AddMonEnemies(); dsel = list.Count - 1; ShowNotification(new GUIContent(n + "体のモンスターを追加しました")); });
            GUI.enabled = list.Count > 0;
            if (GUILayout.Button("⧉ コピー")) Do(() => { var c = list[dsel].Clone(); c["id"] = key.Substring(0, 1) + Uid(); c["name"] = c["name"].S + "2"; list.Items.Insert(dsel + 1, c); dsel++; });
            if (GUILayout.Button("🗑 削除")) Do(() => { if (EditorUtility.DisplayDialog("RPGスタジオ", $"「{list[dsel]["name"].S}」を削除しますか？\n(イベントで使用している場合、正しく動かなくなります)", "削除", "キャンセル")) { list.RemoveAt(dsel); dsel = Mathf.Max(0, dsel - 1); } });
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
                    case "classes": ClassForm(o); break;
                    case "sets": SetForm(o); break;
                    case "ails": AilForm(o); break;
                    case "recipes": RecipeForm(o); break;
                    case "achs": AchForm(o); break;
                    case "reqs": ReqForm(o); break;
                    case "stances": StanceForm(o); break;
                    default: SkillForm(o); break;
                }
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();
        }

        void ActorForm(JV a)
        {
            int tb = TabBar("actors", new[] { "🧑 基本", "📈 成長", "✨ スキル・構え", "⚔ 戦闘コマンド", "🛡 装備", "💎 特殊効果" });
            if (tb == 0)
            {
                FaceField("顔", a, "face", false);
                TextF("名前", a, "name");
                IntF("初期レベル", a, "lv", 1, 99);
                SpriteField("歩行グラフィック", a, "spr");
                { string vk = a["spr"].S.StartsWith("pc:") ? a["spr"].S.Substring(3).Split('#')[0] : ""; if (vk == "officelady" || vk == "officeladyu") { var vo = new[] { ("officelady", "スーツ"), ("officeladyu", "下着") }; int vi = Math.Max(0, Array.FindIndex(vo, q => q.Item1 == vk)), vn = EditorGUILayout.Popup("服", vi, vo.Select(q => q.Item2).ToArray()); if (vn != vi) { Set(a, "spr", "pc:" + vo[vn].Item1); } } }
                { string bk = a["spr"].S.StartsWith("pc:") ? a["spr"].S.Substring(3).Split('#')[0] : ""; if (bk == "karategirl") { var bo = new[] { ("", "空手着"), ("karategirl_bt2", "制服") }; int bi = Math.Max(0, Array.FindIndex(bo, q => q.Item1 == a["btv"].S)), bn = EditorGUILayout.Popup("戦闘の絵 (サイドビュー)", bi, bo.Select(q => q.Item2).ToArray()); if (bn != bi) { Set(a, "btv", bo[bn].Item1); } } }
                PopupJV("初期の作戦", a, "tac", Pairs(L("tacs")));
                EditorGUILayout.Space(6);
                EditorGUILayout.LabelField("加入条件スイッチ", EditorStyles.boldLabel);
                SwPopup("このスイッチが ON のときだけ仲間にできます", a, "jsw", ("(常に)"));
                SwPopup("加入時に ON にするスイッチ", a, "onsw", ("(なし)"));
                EditorGUILayout.Space(6);
                PopupJV("初期職業 (「データ」→「職業」で作成)", a, "cls", ClsOpts());
            }
            if (tb == 1)
            {
                EditorGUILayout.LabelField("レベル1 の能力値", EditorStyles.boldLabel);
                for (int i = 0; i < 5; i++) IntF(GN[i] + " (レベル1)", a, GK[i], 0, 99999); OptIntF("魔力 (レベル1) 空欄なら攻撃力と同じ", a, "mat"); OptIntF("魔力防御 (レベル1) 空欄なら防御力と同じ", a, "mdf");
                EditorGUILayout.Space(6);
                EditorGUILayout.LabelField("成長曲線", EditorStyles.boldLabel);
                GrowPart(a);
            }
            if (tb == 2)
            {
                SkillsPart(a, "skills");
                EditorGUILayout.Space(6);
                ChecksF("🤺 使える構え (戦闘の「かまえ」で選択)", a, "stc", P["stances"].Items.Select(s => (s["id"].S, s["name"].S)).ToList(), "「構え」で構えを作成すると選択できます");
            }
            if (tb == 3) BcmdPart(a);
            if (tb == 4)
            {
                EditorGUILayout.LabelField("装備欄", EditorStyles.boldLabel);
                ChecksF("このキャラのカテゴリ (女性・剣士 など。装備制限に使用)", a, "cats", P["ecats"].Items.Select(c => (c["id"].S, c["name"].S)).ToList(), "「設定」でカテゴリを作成すると選択できます");
                ChecksF("装備できる武器タイプ (未選択なら、どの武器タイプも装備できます)", a, "wts", WtOpts(), "武器タイプがまだありません"); WtypeAdder(a, "wts", true);
                BoolF("このキャラだけ装備欄を変更する (チェックなしなら共通の装備欄)", a, "slotOn");
                if (a["slotOn"].B) SlotsField(a, "slots");
                BoolF("⚔ 二刀流 (盾の欄にも武器を装備できる。2つ持つと攻撃が2回に)", a, "dual");
            }
            if (tb == 5)
            {
                EditorGUILayout.LabelField("特殊効果 (このキャラのみ)", EditorStyles.boldLabel);
                BoolF("✨ 特殊効果を追加", a, "trOn");
                if (a["trOn"].B) TraitFields(a);
            }
        }

        // いくつでも えらべる チェック (id の 配列)
        // 武器タイプを その場で 作る (装備・キャラ・職業の 画面から。editor.js の addWtype と 同じ)
        string wtNew = "";
        List<(string id, string name)> WtOpts() => P["wtypes"].Items.Select(w => (w["id"].S, w["name"].S)).ToList();
        void WtypeAdder(JV o, string k, bool multi)
        {
            EditorGUILayout.BeginHorizontal(); wtNew = EditorGUILayout.TextField("新しい武器タイプ", wtNew);
            if (GUILayout.Button("＋ 作成", GUILayout.Width(70)) && wtNew.Trim() != "")
            {
                var nm = wtNew.Trim(); wtNew = ""; GUI.FocusControl(null);
                Do(() =>
                {
                    if (!P["wtypes"].IsArr) P["wtypes"] = JV.Arr();
                    var ex = P["wtypes"].Items.FirstOrDefault(w => w["name"].S == nm); string id;
                    if (ex != null) id = ex["id"].S; else { id = "wt" + Uid(); var q = JV.Obj(); q["id"] = id; q["name"] = nm; P["wtypes"].Add(q); }
                    if (multi) { if (!o[k].IsArr) o[k] = JV.Arr(); if (!o[k].Items.Any(x => x.S == id)) o[k].Add(id); } else o[k] = id;
                    dirty = true;
                });
            }
            EditorGUILayout.EndHorizontal();
        }
        void ChecksF(string label, JV o, string k, List<(string id, string name)> opts, string empty)
        {
            EditorGUILayout.LabelField(label, EditorStyles.miniBoldLabel);
            if (opts.Count == 0) { if (empty != "") EditorGUILayout.HelpBox(empty, MessageType.None); return; }
            if (!o[k].IsArr) o[k] = JV.Arr(); var cur = o[k];
            EditorGUILayout.BeginHorizontal(); int col = 0;
            foreach (var (id, name) in opts)
            {
                bool on = cur.Items.Any(x => x.S == id), nv = GUILayout.Toggle(on, name, GUILayout.Width(110));
                if (nv != on) { var id2 = id; Do(() => { if (nv) cur.Add(id2); else { int i = cur.Items.FindIndex(x => x.S == id2); cur.RemoveAt(i); } dirty = true; }); }
                if (++col % 4 == 0) { EditorGUILayout.EndHorizontal(); EditorGUILayout.BeginHorizontal(); }
            }
            EditorGUILayout.EndHorizontal();
        }
        // 効果 (装備・パッシブスキル・キャラの 特殊効果で おなじ。Web 版 TR_F)
        void TraitFields(JV o)
        {
            EditorGUI.indentLevel++;
            IntF("最大HP + (マイナスも可)", o, "p_hp", -9999, 9999); IntF("最大MP +", o, "p_mp", -999, 999);
            IntF("攻撃力 +", o, "p_atk", -999, 999); IntF("防御力 +", o, "p_def", -999, 999); IntF("素早さ +", o, "p_spd", -999, 999); IntF("魔力 +", o, "p_mat", -999, 999); IntF("魔力防御 +", o, "p_mdf", -999, 999);
            IntF("会心率 + (%)", o, "crit", 0, 100); IntF("攻撃されたら反撃 (%)", o, "cnt", 0, 100); IntF("仲間をかばう (%)", o, "cover", 0, 100); BoolF("通常攻撃が2回になる", o, "dbl");
            IntF("🥊 素手 (武器なし) のとき攻撃力 + (%)", o, "bareA", -90, 1000); IntF("🥊 素手のとき会心率 + (%)", o, "bareC", 0, 100); BoolF("🥊 素手のとき通常攻撃が2回になる", o, "bareDbl");
            PopupJV("通常攻撃の属性", o, "elw", PL("els"));
            AddsField("通常攻撃の追加効果 (状態・バフ・デバフ)", o);
            PopupJV("特攻 (この種族に強い)", o, "slay", RaceOpts()); if (o["slay"].S != "") IntF("特攻のダメージ (%) 空欄なら200", o, "slayM", 0, 1000);
            PopupJV("通常攻撃で付与する状態異常", o, "ailA", PL("ails")); if (o["ailA"].S != "") IntF("付与する確率(%)", o, "ailAP", 1, 100);
            PopupJV("防ぐ状態異常", o, "guard", PL("accGuard")); PopupJV("耐性属性 (ダメージ半減)", o, "elr", PL("els"));
            IntF("毎ターンHP回復 (最大HPの %)", o, "regen", 0, 100); IntF("毎ターンMP回復", o, "mpr", 0, 999); IntF("消費MP減少 (%)", o, "mpc", 0, 90);
            IntF("獲得経験値 + (%)", o, "expUp", 0, 999); IntF("獲得ゴールド + (%)", o, "goldUp", 0, 999);
            EditorGUI.indentLevel--;
        }
        // 装備の 欄 (名前 と しゅるい。おなじ しゅるいを ふやすと 2こ そうびできる)
        void SlotsField(JV o, string k)
        {
            if (!o[k].IsArr || o[k].Count == 0) { var arr = JV.Arr(); foreach (var s in GameData.Slots(P, null)) { var q = JV.Obj(); q["n"] = s.n; q["t"] = s.t; arr.Add(q); } o[k] = arr; dirty = true; }
            var L2 = o[k]; var ET = GameData.ETypes(P); var names = ET.Select(t => t.name).ToArray();
            for (int i = 0; i < L2.Count; i++)
            {
                var q = L2[i]; int ii = i; EditorGUILayout.BeginHorizontal();
                var nn = EditorGUILayout.TextField(q["n"].S); if (nn != q["n"].S) Set(q, "n", nn);
                int cur = Mathf.Max(0, ET.FindIndex(t => t.id == q["t"].S)), ni = EditorGUILayout.Popup(cur, names, GUILayout.Width(110));
                if (ni != cur) { var old = cur < ET.Count ? ET[cur].name : ""; var t2 = ET[ni]; Do(() => { if (q["n"].S == "" || q["n"].S == old) q["n"] = t2.name; q["t"] = t2.id; dirty = true; }); }
                GUI.enabled = i > 0; if (GUILayout.Button("↑", GUILayout.Width(24))) Do(() => { var x = L2[ii]; L2.RemoveAt(ii); L2.Insert(ii - 1, x); dirty = true; }); GUI.enabled = true;
                GUI.enabled = L2.Count > 1; if (GUILayout.Button("✕", GUILayout.Width(24))) Do(() => { L2.RemoveAt(ii); dirty = true; }); GUI.enabled = true;
                EditorGUILayout.EndHorizontal();
            }
            GUI.enabled = L2.Count < 8; if (GUILayout.Button("＋ 欄を追加", GUILayout.Width(140))) Do(() => { var t = ET[ET.Count - 1]; var q = JV.Obj(); q["n"] = t.name; q["t"] = t.id; L2.Add(q); dirty = true; }); GUI.enabled = true;
        }
        // ダメージ・かいふくの 計算式 (ためしの 数を 下に 出す)
        void FormulaField(string label, JV o, string k)
        {
            TextF(label, o, k); string f = o[k].S.Trim();
            if (f == "") { EditorGUILayout.HelpBox("空欄 = 標準の計算式。例: a.atk * 4 - b.def * 2", MessageType.None); return; }
            var A0 = new Dictionary<string, double> { { "atk", 30 }, { "def", 15 }, { "spd", 10 }, { "mat", 25 }, { "mdf", 12 }, { "hp", 80 }, { "mhp", 100 }, { "mp", 20 }, { "mmp", 30 }, { "lv", 10 } };
            var B0 = new Dictionary<string, double> { { "atk", 20 }, { "def", 12 }, { "spd", 8 }, { "mat", 15 }, { "mdf", 10 }, { "hp", 60 }, { "mhp", 60 }, { "mp", 0 }, { "mmp", 0 }, { "lv", 8 } };
            double r = GameData.CalcF(f, A0, B0, null);
            EditorGUILayout.HelpBox(double.IsNaN(r) ? "⚠️ 計算式に誤りがあります (標準の計算式を使います)" : $"試算: 攻撃力30 の使用者 → 防御力12 の相手 = {System.Math.Floor(r + 0.5)}\na = 使用者、b = 対象  .atk .def .spd .hp .mhp .mp .mmp .lv  v[1] = 変数1\n+ - * / % ( )  min max rand(x,y) abs floor round", double.IsNaN(r) ? MessageType.Warning : MessageType.None);
        }

        // 成長曲線と おぼえる わざ (仲間と、仲間に なる 敵で つかう)
        void GrowPart(JV a)
        {
            if (!a["g"].IsObj) { Do(() => a["g"] = JV.Obj()); return; }
            var g = a["g"];
            PopupJV("全体の伸び方", g, "type", Pairs(L("gtypes")));
            PopupJV("レベルの上がりやすさ", g, "exp", Pairs(L("etypes")));
            if (g["exp"].S == "custom") { IntF("レベル2に必要な経験値 (0で14)", g, "e1", 0, 99999); IntF("増え方 (100 = 一定・200 = 急上昇。0で188)", g, "ep", 0, 400); }
            EditorGUILayout.LabelField("レベル99 の能力値 (空欄 = 自動)", EditorStyles.miniLabel);
            for (int i = 0; i < GK.Length; i++)
            {
                string k = GK[i]; EditorGUILayout.BeginHorizontal();
                string cur = g[k].IsNull ? "" : g[k].S;
                string nv = EditorGUILayout.TextField(GN[i] + " Lv99", cur);
                GUILayout.Label("自動: " + GameData.GrowAuto(a, k), EditorStyles.miniLabel, GUILayout.Width(80));
                var to = new List<(JV, string)> { ("", "全体と同じ") }; to.AddRange(Pairs(L("gtypes"))); PopupJV(null, g, "t_" + k, to);
                if (nv != cur) { var kk = k; if (nv.Trim() == "") Do(() => g.Remove(kk)); else if (int.TryParse(nv, out var n)) Set(g, k, n); }
                EditorGUILayout.EndHorizontal();
                if (GameData.GType(a, k) == "custom")
                {
                    if (!g["c_" + k].IsArr || g["c_" + k].Count != 9) { var kk2 = k; var pts = GameData.GPts(a, k); Do(() => { var arr = JV.Arr(); foreach (var v in pts) arr.Add((int)v); g["c_" + kk2] = arr; }); }
                    else
                    {
                        EditorGUILayout.BeginHorizontal(); GUILayout.Label("  Lv10〜90 (%)", EditorStyles.miniLabel, GUILayout.Width(80));
                        var c = g["c_" + k]; for (int j = 0; j < 9; j++) { int ov = c[j].I, nv2 = EditorGUILayout.IntField(ov, GUILayout.Width(34)); if (nv2 != ov) { int jj = j; int v2 = Mathf.Clamp(nv2, 0, 100); Do(() => { c[jj] = v2; dirty = true; }); } }
                        if (GUILayout.Button("↺", GUILayout.Width(24))) { var kk3 = k; Do(() => g.Remove("c_" + kk3)); }
                        EditorGUILayout.EndHorizontal();
                    }
                }
            }
            // つよさの 表
            var lvs = new[] { 1, 10, 20, 30, 50, 70, 99 };
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.BeginHorizontal(); GUILayout.Label("レベル", GUILayout.Width(70)); foreach (var lv in lvs) GUILayout.Label(lv.ToString(), GUILayout.Width(48)); EditorGUILayout.EndHorizontal();
            for (int i = 0; i < GK.Length; i++) { EditorGUILayout.BeginHorizontal(); GUILayout.Label(GN[i], GUILayout.Width(70)); foreach (var lv in lvs) GUILayout.Label(GameData.GrowVal(a, GK[i], lv).ToString(), GUILayout.Width(48)); EditorGUILayout.EndHorizontal(); }
            EditorGUILayout.BeginHorizontal(); GUILayout.Label("経験値", GUILayout.Width(70)); foreach (var lv in lvs) GUILayout.Label(GameData.ExpNeed(a, lv).ToString(), GUILayout.Width(48)); EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
            GrowGraph(a);
        }
        // 成長の グラフ (レベル1 → 99 の のび方。5つの つよさを かさねて 出す)
        void GrowGraph(JV a)
        {
            var r = GUILayoutUtility.GetRect(200, 110, GUILayout.ExpandWidth(true)); if (Event.current.type != EventType.Repaint) return;
            EditorGUI.DrawRect(r, new Color(0.12f, 0.13f, 0.18f)); var cols = new[] { "#5ad06a", "#4aa8ff", "#ff6a5a", "#ffc23a", "#c07aff", "#ff7ad0", "#4ad8c8" };
            for (int i = 0; i < GK.Length; i++)
            {
                var pts = new Vector3[50]; for (int j = 0; j < 50; j++) { int lv = 1 + j * 2; pts[j] = new Vector3(r.x + 4 + (r.width - 8) * (lv - 1) / 98f, r.yMax - 4 - (r.height - 8) * (float)GameData.GrowFrac(a, GK[i], lv)); }
                Handles.color = Gfx.Hex(cols[i]); Handles.DrawAAPolyLine(2f, pts);
            }
            Handles.color = Color.white;
        }
        void SkillsPart(JV a, string skKey)
        {
            EditorGUILayout.LabelField("習得するスキル", EditorStyles.boldLabel);
            if (!a[skKey].IsArr) { Do(() => a[skKey] = JV.Arr()); return; }
            var sk = a[skKey];
            for (int i = 0; i < sk.Count; i++)
            {
                int ii = i; EditorGUILayout.BeginHorizontal();
                IntF("レベル", sk[i], "lv", 1, 99); PopupJV(null, sk[i], "s", IdList("skills"));
                if (GUILayout.Button("✕", GUILayout.Width(24))) Do(() => sk.RemoveAt(ii));
                EditorGUILayout.EndHorizontal();
            }
            if (GUILayout.Button("＋ スキルを追加", GUILayout.Width(120)) && P["skills"].Count > 0) Do(() => { var s = JV.Obj(); s["lv"] = 1; s["s"] = P["skills"][0]["id"]; sk.Add(s); });
        }

        int btN = 1, btLv = 1;
        // 戦闘テストの パーティを 自由に くむ (Web版と おなじ P.btParty に おぼえる)
        void BtPartyGUI()
        {
            var acts = P["actors"].Items; if (acts.Count == 0) return;
            int pmax = Mathf.Clamp(P["pmax"].I > 0 ? P["pmax"].I : 4, 1, 6);
            if (!P["btParty"].IsArr) { Do(() => { var l = JV.Arr(); int lv0 = 1; foreach (var a in acts) if (P["party"].Items.Any(x => x.S == a["id"].S)) lv0 = Mathf.Max(lv0, a["lv"].I); foreach (var id in P["party"].Items.Take(pmax)) { var q = JV.Obj(); q["a"] = id.S; q["lv"] = lv0; l.Add(q); } if (l.Count == 0) { var q = JV.Obj(); q["a"] = acts[0]["id"].S; q["lv"] = 1; l.Add(q); } P["btParty"] = l; dirty = true; }); return; }
            var pt = P["btParty"].Items; var names = acts.Select(a => a["name"].S).ToArray();
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label($"パーティ ({pt.Count}/{pmax}人)", EditorStyles.miniBoldLabel); GUILayout.FlexibleSpace();
                    GUILayout.Label("全員の Lv", GUILayout.Width(60)); btLv = Mathf.Clamp(EditorGUILayout.IntField(btLv, GUILayout.Width(36)), 1, 99);
                    if (GUILayout.Button("そろえる", GUILayout.Width(64))) { int v = btLv; Do(() => { foreach (var q in pt) q["lv"] = v; dirty = true; }); }
                }
                for (int i = 0; i < pt.Count; i++)
                {
                    var q = pt[i]; int ci = acts.FindIndex(a => a["id"].S == q["a"].S); int idx = i;
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        int ni = EditorGUILayout.Popup(Mathf.Max(0, ci), names);
                        if (ni != ci) { var nid = acts[ni]["id"].S; if (pt.Any(z => z != q && z["a"].S == nid)) ShowNotification(new GUIContent("その仲間はすでにいます")); else Set(q, "a", nid); }
                        GUILayout.Label("Lv", GUILayout.Width(18)); int lv = Mathf.Clamp(EditorGUILayout.IntField(Mathf.Max(1, q["lv"].I), GUILayout.Width(36)), 1, 99); if (lv != q["lv"].I) Set(q, "lv", lv);
                        int neq = q["eq"].Items.Count(z => z.B); bool op = btEqOpen.Contains(i); if (GUILayout.Button("🛡" + (neq > 0 ? neq.ToString() : ""), GUILayout.Width(34))) { if (op) btEqOpen.Remove(i); else btEqOpen.Add(i); }
                        if (i > 0 && GUILayout.Button("▲", GUILayout.Width(24))) Do(() => { var t = pt[idx - 1]; pt[idx - 1] = pt[idx]; pt[idx] = t; dirty = true; });
                        if (pt.Count > 1 && GUILayout.Button("✕", GUILayout.Width(24))) Do(() => { pt.RemoveAt(idx); dirty = true; });
                    }
                    if (btEqOpen.Contains(i) && ci >= 0)
                    {   // そうび (その なかまが そうびできる ものだけ)
                        var ac = acts[ci]; var cl = P["classes"].Items.FirstOrDefault(c => c["id"].S == ac["cls"].S); var cats = JV.Obj(); var ca = JV.Arr(); foreach (var c in ac["cats"].Items) ca.Add(c.S); if (cl != null) foreach (var c in cl["cats"].Items) ca.Add(c.S); cats["cats"] = ca; var cw = JV.Arr(); foreach (var c in ac["wts"].Items) cw.Add(c.S); if (cl != null) foreach (var c in cl["wts"].Items) cw.Add(c.S); cats["wts"] = cw;
                        var S = GameData.Slots(P, ac); EditorGUI.indentLevel++;
                        for (int j = 0; j < S.Count; j++)
                        {
                            var L = P["items"].Items.Where(it => it["kind"].S == S[j].t && GameData.CanEquip(cats, ac["id"].S, it)).ToList();
                            string cur = j < q["eq"].Count ? q["eq"].Items[j].S : ""; int si = L.FindIndex(it => it["id"].S == cur) + 1;
                            int nsi = EditorGUILayout.Popup(string.IsNullOrEmpty(S[j].n) ? S[j].t : S[j].n, si, new[] { "なし" }.Concat(L.Select(it => it["name"].S)).ToArray());
                            if (nsi != si) { string nid = nsi == 0 ? "" : L[nsi - 1]["id"].S; int jj = j, ns = S.Count; Do(() => { if (!q["eq"].IsArr) q["eq"] = JV.Arr(); while (q["eq"].Count < ns) q["eq"].Add(""); q["eq"].Items[jj] = nid; dirty = true; }); }
                        }
                        EditorGUI.indentLevel--;
                    }
                }
                var free = acts.FirstOrDefault(a => !pt.Any(z => z["a"].S == a["id"].S));
                if (pt.Count < pmax && free != null && GUILayout.Button("＋ 仲間を追加")) { var fid = free["id"].S; int lv = pt.Count > 0 ? pt[pt.Count - 1]["lv"].I : 1; Do(() => { var q = JV.Obj(); q["a"] = fid; q["lv"] = lv; pt.Add(q); dirty = true; }); }
            }
            BtItemsGUI();
        }
        readonly HashSet<int> btEqOpen = new HashSet<int>();
        // 戦闘テストの もちもの (Web版と おなじ P.btItems)
        void BtItemsGUI()
        {
            if (!P["btItems"].IsObj) { Do(() => { P["btItems"] = JV.Obj(); dirty = true; }); return; }
            var T = P["btItems"]; var items = P["items"].Items; if (items.Count == 0) return;
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label("所持品", EditorStyles.miniBoldLabel); GUILayout.FlexibleSpace();
                    if (GUILayout.Button("消耗品をすべて ×5", GUILayout.Width(150))) Do(() => { foreach (var it in items) if (!GameData.IsEquip(P, it) && it["kind"].S != "key") T[it["id"].S] = 5; dirty = true; });
                }
                var names = items.Select(it => it["name"].S).ToArray();
                foreach (var kv in T.Pairs.ToList())
                {
                    int ci = items.FindIndex(it => it["id"].S == kv.Key); if (ci < 0) { string dk = kv.Key; Do(() => { T.Remove(dk); dirty = true; }); continue; }
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        string key = kv.Key; int ni = EditorGUILayout.Popup(ci, names);
                        if (ni != ci) { string nid = items[ni]["id"].S; if (T.Has(nid)) ShowNotification(new GUIContent("すでにあります")); else { int v = kv.Value.I; Do(() => { T.Remove(key); T[nid] = v; dirty = true; }); } }
                        GUILayout.Label("×", GUILayout.Width(12)); int n = Mathf.Clamp(EditorGUILayout.IntField(Mathf.Max(1, kv.Value.I), GUILayout.Width(36)), 1, 99); if (n != kv.Value.I) Set(T, key, n);
                        if (GUILayout.Button("✕", GUILayout.Width(24))) Do(() => { T.Remove(key); dirty = true; });
                    }
                }
                var free = items.FirstOrDefault(it => !T.Has(it["id"].S) && !GameData.IsEquip(P, it)) ?? items.FirstOrDefault(it => !T.Has(it["id"].S));
                if (free != null && GUILayout.Button("＋ アイテムを追加")) { string fid = free["id"].S; Do(() => { T[fid] = 3; dirty = true; }); }
            }
        }
        int simN = 100; string simTac = "";
        void EnemyForm(JV e)
        {
            TextF("名前", e, "name");
            using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
            {
                GUILayout.Label("⚔ 戦闘テスト", EditorStyles.boldLabel, GUILayout.Width(120));
                GUILayout.Label("数", GUILayout.Width(18)); btN = EditorGUILayout.IntPopup(btN, new[] { "1", "2", "3" }, new[] { 1, 2, 3 }, GUILayout.Width(40));
                if (GUILayout.Button("▶ 戦闘開始", GUILayout.Width(90))) { var id = e["id"].S; int n = e["big"].B ? 1 : btN, lv = btLv; Do(() => TestPlayAt($"battle:{id},{n},{lv}")); }
            }
            using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
            {
                GUILayout.Label(new GUIContent("📊 バランスを調べる", "自動で何回も戦闘して、勝率を調べます"), EditorStyles.boldLabel, GUILayout.Width(140));
                simN = EditorGUILayout.IntPopup(simN, new[] { "30回", "100回", "300回" }, new[] { 30, 100, 300 }, GUILayout.Width(60));
                var tl = L("tacs").Items.Where(x => x[0].S != "manual").ToList(); var tn = new[] { "仲間の作戦" }.Concat(tl.Select(x => x[1].S)).ToArray();
                int ti = Mathf.Max(0, tl.FindIndex(x => x[0].S == simTac) + 1); ti = EditorGUILayout.Popup(ti, tn, GUILayout.Width(110)); simTac = ti == 0 ? "" : tl[ti - 1][0].S;
                if (GUILayout.Button("▶ 調べる", GUILayout.Width(80))) { var id = e["id"].S; int n = e["big"].B ? 1 : btN, lv = btLv, c = simN; string t = simTac; Do(() => TestPlayAt($"sim:{id}|{n}|{t},{c},{lv}")); }
            }
            BtPartyGUI();
            int tb = TabBar("enemies", new[] { "👾 基本", "⚔ 戦闘", "🔥 属性", "🎁 ドロップ", "🤝 仲間になる" });
            if (tb == 0)
            {
                EditorGUILayout.BeginHorizontal();
                var r = GUILayoutUtility.GetRect(96, 96, GUILayout.Width(96), GUILayout.Height(96));
                EditorGUI.DrawRect(r, new Color(0.2f, 0.3f, 0.2f)); var tex = G.Enemy(e); if (tex != null) GUI.DrawTexture(r, tex, ScaleMode.ScaleToFit);
                EditorGUILayout.BeginVertical();
                bool own = e["img"].B;
                int mode = GUILayout.Toolbar(own ? 1 : 0, new[] { "プリセット画像", "オリジナル画像" });
                if (mode == 1 && !own) Do(() => { var k = AddImage("e"); if (k != null) e["img"] = k; });
                if (mode == 0 && own) Set(e, "img", "");
                if (!own)
                {
                    EditorGUILayout.BeginHorizontal(); EditorGUILayout.PrefixLabel("グラフィック");
                    if (GUILayout.Button(ArtName(e["art"].Or("slime")) + "  ▼ 選択")) { var ee = e; Do(() => OpenArtPicker(ee)); }
                    EditorGUILayout.EndHorizontal();
                    if (!e["art"].S.StartsWith("pc:"))
                    {
                        var col = Gfx.Hex(e["col"].Or("#4ab0e0")); var nc = EditorGUILayout.ColorField("色", col);
                        if (nc != col) Set(e, "col", "#" + ColorUtility.ToHtmlStringRGB(nc).ToLower());
                    }
                }
                else ImageField("画像", e, "img", "e");
                BoolF("大きく表示 (ボス用)", e, "big");
                EditorGUILayout.EndVertical();
                EditorGUILayout.EndHorizontal();
                foreach (var (k, n, max) in new[] { ("hp", "HP", 99999), ("mp", "MP", 999), ("atk", "攻撃力", 9999), ("def", "防御力", 9999), ("spd", "素早さ", 999), ("exp", "経験値", 99999), ("gold", "ゴールド", 99999) }) IntF(n, e, k, 0, max);
                OptIntF("魔力 (空欄なら攻撃力と同じ)", e, "mat"); OptIntF("魔力防御 (空欄なら防御力と同じ)", e, "mdf");
                EditorGUILayout.Space(6);
                EditorGUILayout.LabelField("レベルとバランス", EditorStyles.boldLabel);
                IntF("この敵のレベル", e, "lv", 1, 99);
                PopupJV("レベルによる伸び方", e, "gr", Pairs(L("egr")));
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.BeginHorizontal(); GUILayout.Label("レベル", GUILayout.Width(60)); foreach (var n in new[] { "HP", "攻撃力", "防御力", "経験値" }) GUILayout.Label(n, GUILayout.Width(64)); EditorGUILayout.EndHorizontal();
                foreach (var lv in new[] { 1, 5, 10, 20, 30, 50, 99 })
                {
                    var x = GameData.EnemyAt(e, lv, P["diff"].S); EditorGUILayout.BeginHorizontal(); GUILayout.Label(lv.ToString(), GUILayout.Width(60));
                    foreach (var k in new[] { "hp", "atk", "def", "exp" }) GUILayout.Label(x[k].I.ToString(), GUILayout.Width(64)); EditorGUILayout.EndHorizontal();
                }
                EditorGUILayout.EndVertical();
            }
            if (tb == 1)
            {
                IntF("攻撃されたら反撃 (%)", e, "cnt", 0, 100);
                MultiF("使用スキル", e, "skills", "skills");
                EActsField(e);
                AddsField("攻撃の追加効果 (状態・バフ・デバフ)", e);
                PopupJV("攻撃で付与する状態異常", e, "ail", PL("ails")); if (e["ail"].S != "") IntF("付与する確率 (%)", e, "ailP", 1, 100);
                EditorGUILayout.Space(4); GUILayout.Label("👹 第2形態 (ボスの変身)", EditorStyles.boldLabel);
                PopupJV("第2形態 (この敵に変化する)", e, "f2", PL("enemies"));
                if (e["f2"].S != "") { IntF("変化するタイミング: HPがこの % 以下になったとき (0で撃破時)", e, "f2hp", 0, 99); TextF("変化するときのメッセージ ({name}は敵の名前。空欄なら「〜の様子がおかしい…！」)", e, "f2msg"); }
            }
            if (tb == 2)
            {
                PopupJV("弱点 (ダメージ2倍)", e, "weak", PL("els")); PopupJV("耐性属性 (ダメージ半減)", e, "res", PL("els"));
                PopupJV("無効属性 (ダメージ0)", e, "nul", PL("els")); IntF("ブレイク: 弱点をこの回数突くと崩れる (0でなし)", e, "brk", 0, 9); PopupJV("種族 (特攻に使用。「設定」で作成)", e, "race", RaceOpts());
            }
            if (tb == 3)
            {
                PopupJV("ドロップアイテム", e, "drop", IdList("items", "(なし)"));
                if (e["drop"].B) IntF("ドロップ率 (%)", e, "rate", 0, 100);
                ItemNField("その他のドロップアイテム", e, "drops", "%", 50, 100);
                PopupJV("盗めるアイテム", e, "steal", IdList("items", "(なし)")); if (e["steal"].B) IntF("盗める確率 (%) 空欄なら50", e, "stealP", 0, 100);
            }
            if (tb == 4)
            {
                EditorGUILayout.Space(6);
                EditorGUILayout.LabelField("仲間になる", EditorStyles.boldLabel);
                IntF("撃破後に仲間になりたがる確率 (%)", e, "jr", 0, 100);
                if (e["jr"].I <= 0) BoolF("イベントの「仲間の加入」で仲間にする", e, "jev");
                if (e["jr"].I > 0) IntF("同じ敵が仲間になれる数", e, "jmax", 1, 9);
                SwPopup("このスイッチが ON のときだけ仲間にできる (戦闘・イベントとも)", e, "jsw", ("(常に)"));
                SwPopup("加入時に ON にするスイッチ", e, "onsw", ("(なし)"));
                if (e["jr"].I > 0 || e["jsw"].I > 0 || e["onsw"].I > 0 || e["jev"].B)
                {
                    if (e["jr"].I > 0) TextF("起き上がったときのメッセージ (空欄なら標準)", e, "jmsg");
                    TextF("仲間になったときの名前 (空欄なら敵の名前)", e, "jn");
                    IntF("仲間になったときのレベル", e, "jlv", 1, 99);
                    PopupJV("仲間になったときの作戦", e, "jtac", Pairs(L("tacs")));
                    EditorGUILayout.LabelField("仲間になった後の成長 (レベル1 = この敵の能力値)", EditorStyles.miniBoldLabel);
                    GrowPart(e); SkillsPart(e, "jsk");
                    EditorGUILayout.LabelField("(習得スキルが空欄なら「使用スキル」をレベル1から)", EditorStyles.miniLabel);
                    SpriteField("歩行グラフィック (先頭にしたとき)", e, "jspr");
                }
            }
        }
        void ItemForm(JV o)
        {
            TextF("名前", o, "name");
            IconField(o);
            var kinds = Pairs(L("itemKinds")).Where(x => x.v.S != "weapon" && x.v.S != "armor" && x.v.S != "acc").ToList(); kinds.AddRange(GameData.ETypes(P).Select(t => ((JV)t.id, t.name + " (装備)")));
            PopupJV("種類", o, "kind", kinds);
            var vl = new Dictionary<string, string> { ["heal"] = "HP回復量", ["mp"] = "MP回復量", ["revive"] = "蘇生時のHP(%)", ["weapon"] = "攻撃力 +", ["armor"] = "防御力 +", ["shield"] = "防御力 +", ["head"] = "防御力 +", ["foot"] = "防御力 +", ["key"] = "(使わない)", ["cure"] = "(使わない)" };
            string kd = o["kind"].S; bool eq = GameData.IsEquip(P, o), dt = System.Array.IndexOf(GameData.DEF_TYPES, kd) >= 0, other = eq && kd != "weapon" && !dt;
            int tb = eq ? TabBar("items", new[] { "🎁 基本", "🧑 装備できるキャラ", "🎓 職業・スキル", "✨ エフェクト", "💎 特殊効果" }) : 0;
            if (tb == 0 && (kd == "heal" || kd == "mp" || kd == "revive" || kd == "cure"))
            {
                PopupJV("使用できる場面", o, "iwhere", new List<(JV, string)> { ("", "自動 (回復はどこでも・状態異常は戦闘中のみ)"), ("both", "戦闘・マップ両方"), ("battle", "戦闘中のみ"), ("field", "マップ (メニュー) のみ") });
                PopupJV("効果範囲", o, "iscope", new List<(JV, string)> { ("", "自動 (仲間1人)"), ("one", "仲間1人を選ぶ"), ("all", "仲間全員") });
            }
            if (tb == 0)
            {
                if (dt) { var so = new List<(JV, string)> { ("", "防御力") }; so.AddRange(Pairs(L("accSt")).Where(x => x.v.S != "")); PopupJV("上昇する能力値 (空欄なら防御力)", o, "st", so); if (o["st"].S != "") other = true; }
                if (other) PopupJV("上昇する能力値", o, "st", Pairs(L("accSt")));
                if (!other || o["st"].S != "") IntF(vl.TryGetValue(kd, out var lab) ? lab : other ? "上昇値 (マイナスも可)" : "値", o, "val", -999, 99999);
                if (kd == "learn") { PopupJV("習得するスキル", o, "lsk", IdList("skills", "(選択)")); ChecksF("使えるキャラ (未選択なら誰でも)", o, "lskA", P["actors"].Items.Select(c => (c["id"].S, c["name"].S)).ToList(), ""); if (P["classes"].Count > 0) ChecksF("使える職業 (未選択ならどの職業でも)", o, "lskC", P["classes"].Items.Select(c => (c["id"].S, c["name"].S)).ToList(), ""); }
                if (!eq && kd != "key") BoolF("♻️ 使ってもなくならない (何度でも使える)", o, "keep");
                IntF("料金", o, "price", 0, 999999);
                TextF("説明", o, "desc");
            }
            if (tb == 1)
            {
                if (eq)
                {
                    ChecksF("装備できるカテゴリ (未選択なら誰でも)", o, "ecat", P["ecats"].Items.Select(c => (c["id"].S, c["name"].S)).ToList(), "「設定」でカテゴリ (女性・剣士 など) を作成すると選択できます");
                    ChecksF("キャラ専用 (選んだキャラはカテゴリに関係なく装備できる)", o, "onlyA", P["actors"].Items.Select(c => (c["id"].S, c["name"].S)).ToList(), "");
                }
                if (eq) { var wo = new List<(JV, string)> { ("", "なし") }; foreach (var w in P["wtypes"].Items) wo.Add((w["id"].S, w["name"].S)); PopupJV("武器タイプ (剣・弓・杖 など。キャラ・職業の「装備できる武器タイプ」とスキルの条件に使用)", o, "wtype", wo); WtypeAdder(o, "wtype", false); }
                if (eq) BoolF("💀 呪われている (装備すると外せない。イベントの「呪いを解く」で解除)", o, "curse");
            }
            if (tb == 2)
            {
                var co = new List<(JV, string)> { ("", "変化なし") }; foreach (var c in P["classes"].Items) co.Add((c["id"].S, c["name"].S));
                PopupJV("🎓 装備中はこの職業になる", o, "cls", co);
                ChecksF("✨ 装備中に使えるスキル", o, "gsk", P["skills"].Items.Select(z => (z["id"].S, z["name"].S)).ToList(), "スキルがまだありません");
            }
            if (tb == 3)
            {
                var fo = L("skillFx").Items.Select(x => ((JV)x[0].S, x[0].S == "" ? "標準 (斬撃)" : x[1].S)).ToList();
                PopupJV("攻撃エフェクト", o, "fx", fo); FxPreview(o["fx"].S, true, o);
                EditorGUILayout.HelpBox("通常攻撃で表示されるエフェクト。武器にない場合は他の装備のエフェクトを使います。", MessageType.None);
            }
            if (tb == 4) { EditorGUILayout.LabelField("💎 装備中の効果 (2回攻撃・属性・会心 など)", EditorStyles.boldLabel); TraitFields(o); }
        }
        static readonly (string v, string n)[] BCMD_C = { ("b_fight", "たたかう"), ("b_skill", "スキル (すべて)"), ("b_item", "どうぐ"), ("b_guard", "防御力"), ("b_run", "にげる"), ("b_stance", "かまえ"), ("sk", "単一スキル"), ("sg", "スキルグループ") };
        /// <summary>キャラごとの 戦闘コマンド (actor.bcmd = [{ c, n, s, ss }])</summary>
        void BcmdPart(JV a)
        {
            EditorGUILayout.LabelField("戦闘コマンド (並び順・名前・スキルのコマンド化)", EditorStyles.boldLabel);
            if (!a["bcmd"].IsArr) a["bcmd"] = JV.Arr(); var L = a["bcmd"];
            var SO = P["skills"].Items.Where(x => x["kind"].S != "passive").ToList();
            if (L.Count == 0)
            {
                EditorGUILayout.HelpBox("現在は標準のコマンド (たたかう・スキル・アイテム・防御・逃げる・構え) です。", MessageType.None);
                if (GUILayout.Button("✏️ カスタマイズ")) Do(() => { foreach (var c in new[] { "b_fight", "b_skill", "b_item", "b_guard", "b_run", "b_stance" }) { var q = JV.Obj(); q["c"] = c; L.Add(q); } dirty = true; });
            }
            for (int i = 0; i < L.Count; i++)
            {
                var q = L[i]; int ii = i;
                EditorGUILayout.BeginHorizontal();
                int ci = Mathf.Max(0, System.Array.FindIndex(BCMD_C, x => x.v == q["c"].S)), cn = EditorGUILayout.Popup(ci, BCMD_C.Select(x => x.n).ToArray(), GUILayout.Width(120));
                if (cn != ci || q["c"].S == "") { q["c"] = BCMD_C[cn].v; if (q["c"].S == "sk" && q["s"].S == "" && SO.Count > 0) q["s"] = SO[0]["id"].S; if (q["c"].S == "sg" && !q["ss"].IsArr) q["ss"] = JV.Arr(); dirty = true; }
                var nn = EditorGUILayout.TextField(q["n"].S); if (nn != q["n"].S) { q["n"] = nn; dirty = true; }
                if (q["c"].S == "sk") { int si = Mathf.Max(0, SO.FindIndex(x => x["id"].S == q["s"].S)), sn = EditorGUILayout.Popup(si, SO.Select(x => x["name"].S).ToArray(), GUILayout.Width(120)); if (SO.Count > 0 && (sn != si || q["s"].S == "")) { q["s"] = SO[sn]["id"].S; dirty = true; } }
                GUI.enabled = i > 0; if (GUILayout.Button("▲", GUILayout.Width(24))) Do(() => { var x = L[ii]; L.RemoveAt(ii); L.Insert(ii - 1, x); dirty = true; }); GUI.enabled = true;
                if (GUILayout.Button("✕", GUILayout.Width(24))) Do(() => { L.RemoveAt(ii); dirty = true; });
                EditorGUILayout.EndHorizontal();
                if (q["c"].S == "sg")
                {
                    if (!q["ss"].IsArr) q["ss"] = JV.Arr(); EditorGUI.indentLevel++;
                    foreach (var sk in SO) { bool on = q["ss"].Items.Any(x => x.S == sk["id"].S), nv = EditorGUILayout.ToggleLeft(sk["name"].S, on); if (nv != on) { if (nv) q["ss"].Add(sk["id"].S); else q["ss"].Items.RemoveAll(x => x.S == sk["id"].S); dirty = true; } }
                    EditorGUI.indentLevel--;
                }
            }
            if (L.Count > 0)
            {
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("＋ コマンドを追加") && L.Count < 10) Do(() => { var q = JV.Obj(); q["c"] = "sk"; q["s"] = SO.Count > 0 ? SO[0]["id"].S : ""; L.Add(q); dirty = true; });
                if (GUILayout.Button("↩ 標準に戻す")) Do(() => { L.Items.Clear(); dirty = true; });
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.HelpBox("・単一スキル: そのスキルをそのままコマンドにします (例: 盗む・祈る)\n・スキルグループ: 選んだスキルだけをまとめて表示します (例: 魔法 / 特技)。ここで使ったスキルは「スキル」コマンドには表示されません\n・名前が空欄なら標準の名前になります。覚えていないスキルのコマンドは表示されません\n・キャラの設定 → 職業の設定 → 標準 の優先順で使われます", MessageType.None);
        }
        void SkillForm(JV o)
        {
            TextF("名前", o, "name");
            IconField(o);
            PopupJV("種類", o, "kind", Pairs(L("skillKinds")));
            string kd = o["kind"].S; bool atk = kd == "atk" || kd == "all";
            int tb = TabBar("skills", new[] { "✨ 基本", "⚡ 効果", "📚 習得・条件" });
            if (tb == 2)
            {
                if (kd == "passive") { ChecksF("この武器タイプを装備しているときだけ有効", o, "needW", P["wtypes"].Items.Select(w => (w["id"].S, w["name"].S)).ToList(), ""); EditorGUILayout.HelpBox("パッシブ: 覚えているだけで常に効果があります (戦闘で選択することはありません)", MessageType.None); TraitFields(o); TextF("説明", o, "desc"); return; }
                PopupJV("連携スキル: この仲間と一緒のときだけ", o, "with", IdList("actors", "(使わない)")); if (o["with"].S != "") BoolF("相手も同じMPを消費する", o, "wmp");
                IntF("スキルポイントで習得 (消費 SP・0で通常習得)", o, "sp", 0, 99);
                if (o["sp"].I > 0) PopupJV("前提スキル (スキルツリー)", o, "req", IdList("skills", "(なし)").Where(x => x.Item1.S != o["id"].S).ToList());
                ChecksF("この武器タイプを装備しているときだけ使える (未選択なら常に)", o, "needW", P["wtypes"].Items.Select(w => (w["id"].S, w["name"].S)).ToList(), "「設定」で武器タイプ (剣・弓 など) を作成すると選択できます");
            }
            if (tb == 0)
            {
                if (kd != "passive") PopupJV("使用できる場面", o, "where", new List<(JV, string)> { ("", "自動 (種類で決まる)"), ("both", "戦闘・マップ両方"), ("battle", "戦闘中のみ"), ("field", "マップ (メニュー) のみ") });
                if (new[] { "atk", "all", "heal", "healall", "cure", "revive", "mpheal", "buff", "buffall", "debuff", "debuffall", "steal" }.Contains(kd)) PopupJV("効果範囲", o, "scope", new List<(JV, string)> { ("", "自動 (種類で決まる)"), ("one", "単体 (1人・1体を選ぶ)"), ("all", "全体"), ("self", "自分のみ"), ("rand", "ランダムな1体") });
                IntF("消費MP", o, "mp", 0, 999); IntF("消費HP (0でなし)", o, "hpc", 0, 9999);
            }
            if (tb == 1)
            {
                if (kd == "summon") { PopupJV("召喚するモンスター (「敵」から選択)", o, "sum", IdList("enemies", "(選択してください)")); IntF("共闘するターン数 (0で3)", o, "sumT", 0, 9); }
            }
            if (kd == "trans")
            {
                if (tb == 1)
                {
                    TextF("変化後の名前 (空欄ならそのまま)", o, "tname"); FaceField("変化したときの顔", o, "tface", false); SpriteField("変化したときのグラフィック", o, "tspr"); IntF("持続ターン (0で戦闘終了まで)", o, "tt", 0, 99);
                    IntF("攻撃力 (%) 空欄なら100", o, "tm_atk", 0, 1000); IntF("防御力 (%) 空欄なら100", o, "tm_def", 0, 1000); IntF("素早さ (%) 空欄なら100", o, "tm_spd", 0, 1000);
                    IntF("変化したときのHP回復 (%)", o, "thp", 0, 100); IntF("HPがこの % 以下のときだけ使える (0で常に)", o, "hpU", 0, 100); IntF("HPがこの % 以下になったら自動で変身 (0でしない)", o, "autoHp", 0, 100); BoolF("1回の戦闘で1回のみ", o, "once");
                    EditorGUILayout.LabelField("変化している間の効果", EditorStyles.miniBoldLabel); TraitFields(o);
                }
                if (tb == 0) { PopupJV("エフェクト", o, "fx", L("skillFx").Items.Select(x => ((JV)x[0].S, x[1].S)).ToList()); TextF("説明", o, "desc"); }
                return;
            }
            if (tb == 1)
            {
                if (kd.Contains("buff"))
                {
                    var so = new List<(JV, string)> { ("", "使わない (通常の能力アップ・ダウン)") }; foreach (var q in P["ails"].Items) so.Add((q["id"].S, (q["good"].B ? "⬆ " : "⬇ ") + q["name"].S));
                    PopupJV("付与する状態 (「データ」→「状態」で作成したもの)", o, "sta", so);
                    if (o["sta"].S != "") { if (kd.StartsWith("debuff")) IntF("付与する確率(%)", o, "ailP", 1, 100); }
                    else {
                    PopupJV("変化する能力値", o, "bst", new List<(JV, string)> { ("atk", "攻撃力"), ("def", "防御力"), ("spd", "素早さ"), ("mat", "魔力"), ("mdf", "魔力防御") });
                    PopupJV("変化の大きさ", o, "bn", new List<(JV, string)> { (1, "1段階 (25%)"), (2, "2段階 (50%)") });
                    IntF("能力アップ・ダウンの持続ターン (空欄なら4)", o, "bt", 1, 99);
                    }
                }
                else if (kd != "cure") IntF(kd == "revive" ? "蘇生時のHP(%)" : kd == "mpheal" ? "MP回復量" : kd.Contains("heal") ? "回復力" : "威力", o, "power", 0, 99999);
                if (atk && o["f"].S == "") BoolF("攻撃力でダメージが変わる (剣技)", o, "phys");
                if (atk || kd == "heal" || kd == "healall" || kd == "mpheal") { FormulaField(kd.Contains("heal") ? "回復の計算式" : "ダメージの計算式", o, "f"); if (o["f"].S != "") IntF("分散度 (%)  空欄なら10", o, "fv", 0, 50); }
                if (atk) { IntF("攻撃回数 (0か1で1)", o, "hits", 0, 9); IntF("与えたダメージの % をHPとして吸収", o, "drain", 0, 100); BoolF("相手の防御力を無視する", o, "pierce"); }
                if (kd == "heal" || kd == "healall") BoolF("状態異常も回復する", o, "cure");
                if (atk) { PopupJV("特攻 (この種族に強い)", o, "slay", RaceOpts()); if (o["slay"].S != "") IntF("特攻のダメージ (%) 空欄なら200", o, "slayM", 0, 1000); }
                if (atk || kd == "heal" || kd == "healall") AddsField("スキルの追加効果 (状態・バフ・デバフ)", o);
                if (atk) { PopupJV("状態異常を付与する", o, "ail", PL("ails")); if (o["ail"].S != "") IntF("付与する確率(%)", o, "ailP", 1, 100); }
                if (o["sta"].S != "" || o["ail"].S != "" || o["adds"].Count > 0) IntF("付与した状態の持続ターン (0で状態の設定どおり)", o, "dur", 0, 99);
            }
            if (tb == 0)
            {
                PopupJV("エフェクト", o, "fx", L("skillFx").Items.Select(x => ((JV)x[0].S, x[1].S)).ToList()); FxPreview(o["fx"].S, false, o);
                if (atk) PopupJV("属性", o, "el", PL("skillEl"));
                TextF("説明", o, "desc");
            }
        }

        // ---------- 職業・セット・状態 ----------
        static readonly string[] AILT = { "none", "dot", "regen", "stop", "half", "seal" };
        static readonly string[] AILTN = { "能力値の変化のみ (バフ・デバフ)", "毎ターンダメージ (毒など)", "毎ターン回復", "行動不能 (睡眠など)", "ときどき行動不能 (麻痺など)", "スキル使用不可" };
        void ClassForm(JV o)
        {
            int tb = TabBar("classes", new[] { "🎓 基本", "✨ スキル・構え", "⚔ 戦闘コマンド", "🛡 装備", "💎 特殊効果" });
            if (tb == 0)
            {
                TextF("名前", o, "name"); TextF("説明", o, "desc");
                EditorGUILayout.LabelField("能力値の補正 (%)  100 = 変化なし (0も変化なし)", EditorStyles.boldLabel);
                for (int i = 0; i < GK.Length; i++) IntF(GN[i] + " (%)", o, "cm_" + GK[i], 0, 500);
            }
            if (tb == 1)
            {
                EditorGUILayout.LabelField("この職業で覚えるスキル (キャラのスキルに追加されます)", EditorStyles.boldLabel);
                SkillsPart(o, "skills");
                ChecksF("🤺 この職業で使える構え", o, "stc", P["stances"].Items.Select(s => (s["id"].S, s["name"].S)).ToList(), "「構え」で構えを作成すると選択できます");
            }
            if (tb == 2) BcmdPart(o);
            if (tb == 3)
            {
                ChecksF("この職業のカテゴリ (キャラのカテゴリに追加されます)", o, "cats", CatOpts(), "「設定」→「装備」でカテゴリを作成すると選択できます");
                ChecksF("装備できる武器タイプ (キャラの設定に追加されます。キャラと職業の両方が未選択なら、どれでも装備できます)", o, "wts", WtOpts(), "武器タイプがまだありません"); WtypeAdder(o, "wts", true);
                BoolF("⚔ 二刀流 (この職業は武器を2つ持てる)", o, "dual");
            }
            if (tb == 4)
            {
                BoolF("✨ この職業の特殊効果を追加", o, "trOn"); if (o["trOn"].B) TraitFields(o);
            }
        }
        void SetForm(JV o)
        {
            TextF("セット名", o, "name");
            ChecksF("セットの装備", o, "items", P["items"].Items.Where(it => GameData.IsEquip(P, it)).Select(it => (it["id"].S, it["name"].S)).ToList(), "装備アイテムがまだありません");
            IntF("効果が出る装備数 (0ですべて)", o, "need", 0, 20); TextF("説明", o, "desc");
            EditorGUILayout.LabelField("そろったときの効果", EditorStyles.boldLabel); TraitFields(o);
        }
        void AilForm(JV o)
        {
            TextF("名前", o, "name"); TextF("色 (#rrggbb)", o, "col");
            BoolF("⬆ よい効果 (バフ)。「状態回復」スキルで消えず、耐性装備でも防がれません", o, "good");
            int ti = System.Array.IndexOf(AILT, o["type"].Or("none")); if (ti < 0) ti = 0;
            int nt = EditorGUILayout.Popup("状態の種類", ti, AILTN); if (nt != ti) Set(o, "type", AILT[nt]);
            IntF("持続ターン (0で戦闘終了まで)", o, "t", 0, 99);
            string ty = AILT[nt]; if (ty == "dot" || ty == "regen") IntF(ty == "regen" ? "毎ターンの回復量 (最大HPの %)" : "毎ターンのダメージ (最大HPの %)", o, "p", 1, 100);
            if (ty == "stop") BoolF("攻撃を受けると解除されることがある", o, "wake");
            EditorGUILayout.LabelField("能力値の変化 (%)  100 = 変化なし。120 で1.2倍、70 で0.7倍", EditorStyles.boldLabel);
            IntF("攻撃力 (%)", o, "sm_atk", 0, 500); IntF("防御力 (%)", o, "sm_def", 0, 500); IntF("素早さ (%)", o, "sm_spd", 0, 500);
            TextF("かかったときのメッセージ ({名前} はキャラの名前になります)", o, "msg");
        }
        // 追加効果 (状態・バフ・デバフを いくつでも。Web 版 adds)
        // アイテム と 数 の ならび (ドロップ・ざいりょう)
        void ItemNField(string label, JV o, string key, string unit, int def, int max)
        {
            EditorGUILayout.LabelField(label, EditorStyles.miniBoldLabel);
            if (!o[key].IsArr) o[key] = JV.Arr(); var L = o[key]; var IL = P["items"].Items.Select(x => (x["id"].S, x["name"].S)).ToList();
            for (int i = 0; i < L.Count; i++)
            {
                var q = L[i]; int ii = i; EditorGUILayout.BeginHorizontal(); GUILayout.Space(16);
                int si = System.Math.Max(0, IL.FindIndex(x => x.Item1 == q["id"].S)); if (IL.Count > 0) { int ns = EditorGUILayout.Popup(si, IL.Select(x => x.Item2).ToArray(), GUILayout.MaxWidth(180)); if (ns != si || q["id"].S == "") Set(q, "id", IL[ns].Item1); }
                int nv0 = q["n"].I > 0 ? q["n"].I : def, nv = EditorGUILayout.IntField(nv0, GUILayout.Width(50)); if (nv != nv0) Set(q, "n", System.Math.Max(1, System.Math.Min(max, nv))); GUILayout.Label(unit, GUILayout.Width(24));
                if (GUILayout.Button("✕", GUILayout.Width(24))) Do(() => { L.RemoveAt(ii); dirty = true; });
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.BeginHorizontal(); GUILayout.Space(16);
            if (IL.Count > 0 && L.Count < 8 && GUILayout.Button("＋ 追加", GUILayout.Width(100))) Do(() => { var q = JV.Obj(); q["id"] = IL[0].Item1; q["n"] = def; L.Add(q); dirty = true; });
            EditorGUILayout.EndHorizontal();
        }
        static readonly (string, string)[] EACT_C = { ("always", "常に"), ("hp", "HPが ○% 以下"), ("every", "○ターンごと"), ("turn", "○ターン目"), ("first", "最初のターン") };
        static readonly (string, string)[] ACH_C = { ("sw", "スイッチが ON"), ("var", "変数が ○ 以上"), ("kills", "敵の撃破数"), ("wins", "戦闘の勝利回数"), ("gold", "ゴールドが ○ 以上"), ("item", "アイテムを入手した"), ("lv", "誰かのレベルが ○ 以上"), ("steps", "歩いた歩数"), ("book", "モンスター図鑑の登録数") };
        // 敵の 行動パターン: 上から しらべて、あてはまったら その こうどう
        void EActsField(JV e)
        {
            EditorGUILayout.LabelField("行動パターン (上から順に判定。該当なしならランダム)", EditorStyles.miniBoldLabel);
            if (!e["acts"].IsArr) e["acts"] = JV.Arr(); var L = e["acts"];
            var SO = new List<(string, string)> { ("atk", "通常攻撃") }; foreach (var s in P["skills"].Items) SO.Add((s["id"].S, s["name"].S));
            for (int i = 0; i < L.Count; i++)
            {
                var q = L[i]; int ii = i; EditorGUILayout.BeginHorizontal(); GUILayout.Space(16);
                int ci = System.Math.Max(0, System.Array.FindIndex(EACT_C, x => x.Item1 == q["c"].S)); int nc = EditorGUILayout.Popup(ci, EACT_C.Select(x => x.Item2).ToArray(), GUILayout.Width(120)); if (nc != ci || q["c"].S == "") Set(q, "c", EACT_C[nc].Item1);
                string c = q["c"].S; if (c == "hp" || c == "every" || c == "turn") { int v0 = q["v"].I, v = EditorGUILayout.IntField(v0, GUILayout.Width(40)); if (v != v0) Set(q, "v", System.Math.Max(0, v)); }
                int si = System.Math.Max(0, SO.FindIndex(x => x.Item1 == (q["s"].S == "" ? "atk" : q["s"].S))); int ns = EditorGUILayout.Popup(si, SO.Select(x => x.Item2).ToArray(), GUILayout.MaxWidth(160)); if (ns != si) Set(q, "s", SO[ns].Item1);
                int p0 = q["p"].I > 0 ? q["p"].I : 100, np = EditorGUILayout.IntField(p0, GUILayout.Width(40)); if (np != p0) Set(q, "p", System.Math.Max(1, System.Math.Min(100, np))); GUILayout.Label("%", GUILayout.Width(16));
                if (GUILayout.Button("✕", GUILayout.Width(24))) Do(() => { L.RemoveAt(ii); dirty = true; });
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.BeginHorizontal(); GUILayout.Space(16);
            if (L.Count < 10 && GUILayout.Button("＋ パターンを追加", GUILayout.Width(160))) Do(() => { var q = JV.Obj(); q["c"] = "hp"; q["v"] = 50; q["s"] = "atk"; q["p"] = 100; L.Add(q); dirty = true; });
            EditorGUILayout.EndHorizontal();
        }
        void RecipeForm(JV o)
        {
            TextF("名前 (空欄なら完成品の名前)", o, "name");
            PopupJV("完成品", o, "out", IdList("items")); IntF("完成数", o, "outN", 1, 99);
            ItemNField("素材", o, "mats", "個", 1, 99);
            IntF("費用", o, "gold", 0, 999999);
            EditorGUILayout.HelpBox("イベントコマンド「合成」で合成画面を開きます。", MessageType.None);
        }
        void StanceForm(JV o)
        {
            int tb = TabBar("stances", new[] { "🤺 基本", "💎 特殊効果" });
            if (tb == 0)
            {
                TextF("名前 (「〇〇の かまえ」の 〇〇)", o, "name"); TextF("説明 (空欄なら自動)", o, "desc");
                EditorGUILayout.LabelField("能力値の補正 (%)  100 = 変化なし", EditorStyles.boldLabel);
                IntF("攻撃力 (%)", o, "s_atk", 10, 500); IntF("防御力 (%)", o, "s_def", 10, 500); IntF("素早さ (%)", o, "s_spd", 10, 500);
            }
            if (tb == 1)
            {
                EditorGUILayout.LabelField("構えている間の特殊効果", EditorStyles.boldLabel); TraitFields(o);
                EditorGUILayout.HelpBox("この構えを使えるキャラ・職業は、仲間 / 職業の設定で選択します", MessageType.None);
            }
        }
        static readonly (string, string)[] REQ_C = { ("item", "アイテムを集めて届ける"), ("kill", "モンスターを倒す"), ("sw", "スイッチが ON になる"), ("none", "イベントで決める (「クエスト」コマンドで達成)") };
        void ReqForm(JV o)
        {
            TextF("依頼名", o, "name"); TextF("説明 (依頼主など)", o, "desc");
            PopupJV("達成条件", o, "c", REQ_C.Select(x => ((JV)x.Item1, x.Item2)).ToList());
            string c = o["c"].S;
            if (c == "item") { PopupJV("集めるアイテム", o, "it", IdList("items")); IntF("個数", o, "n", 1, 999); BoolF("報告時にアイテムを渡す (なくなる)", o, "take"); }
            else if (c == "kill")
            {
                PopupJV("倒すモンスター", o, "en", IdList("enemies")); IntF("個数", o, "n", 1, 999);
                BoolF("🎯 手配書にする (WANTED の張り紙。受注するとそのマップに出現)", o, "wanted");
                if (o["wanted"].B)
                {
                    var mo = new List<(JV, string)> { ("", "どこでも (敵が出現するマップ)") }; foreach (var mp in P["maps"].Items) mo.Add((mp["id"].S, mp["name"].S)); PopupJV("出現するマップ", o, "wmap", mo);
                    IntF("出現率 (戦闘の何%がこの敵になるか。空欄なら25)", o, "wp", 0, 100); BoolF("逃走不可", o, "wnoesc"); BoolF("👁 マップ上にシンボルとして表示 (接触すると戦闘)", o, "wsym");
                }
            }
            else if (c == "sw") SwPopup("スイッチ", o, "sw", "(選択)");
            EditorGUILayout.Space(4); EditorGUILayout.LabelField("報酬", EditorStyles.boldLabel);
            IntF("ゴールド", o, "gold", 0, 9999999); IntF("経験値 (仲間全員に)", o, "exp", 0, 9999999);
            PopupJV("アイテム", o, "rid", IdList("items", "なし")); if (o["rid"].S != "") IntF("アイテムの個数 (空欄なら1)", o, "rn", 1, 99);
            SwPopup("報告したら ON にするスイッチ", o, "rsw", "(なし)");
            BoolF("くり返し受注できる", o, "again");
            EditorGUILayout.HelpBox("町に置くには、イベントコマンド「📋 依頼の掲示板」を使います", MessageType.Info);
        }
        void AchForm(JV o)
        {
            TextF("名前", o, "name"); TextF("説明", o, "desc");
            PopupJV("達成条件", o, "c", ACH_C.Select(x => ((JV)x.Item1, x.Item2)).ToList());
            string c = o["c"].S;
            if (c == "sw") SwPopup("スイッチ", o, "n", "(選択)");
            else if (c == "var") { PopupJV("変数", o, "n", VarList()); IntF("この値以上", o, "v", -999999, 999999); }
            else if (c == "item") PopupJV("アイテム", o, "it", IdList("items"));
            else IntF("この値以上", o, "v", 0, 9999999);
            BoolF("隠し実績 (達成するまで名前を隠す)", o, "hide");
            SwPopup("達成したら ON にするスイッチ", o, "rsw", "(なし)");
        }
        void AddsField(string label, JV o)
        {
            EditorGUILayout.LabelField(label, EditorStyles.miniBoldLabel);
            var AO = PL("ails").Where(x => x.v.S != "").ToList();
            if (!o["adds"].IsArr) o["adds"] = JV.Arr(); var L = o["adds"];
            for (int i = 0; i < L.Count; i++)
            {
                var q = L[i]; int ii = i; EditorGUILayout.BeginHorizontal(); GUILayout.Space(16);
                int si = System.Math.Max(0, AO.FindIndex(x => x.v.S == q["k"].S)); int ns = EditorGUILayout.Popup(si, AO.Select(x => x.n).ToArray(), GUILayout.MaxWidth(180)); if (ns != si || q["k"].S == "") Set(q, "k", AO[ns].v.S);
                int pc = q["p"].I > 0 ? q["p"].I : 100, np = EditorGUILayout.IntField(pc, GUILayout.Width(50)); if (np != pc) Set(q, "p", System.Math.Max(1, System.Math.Min(100, np))); GUILayout.Label("%", GUILayout.Width(16));
                int ti = q["to"].S == "me" ? 1 : 0, nt = EditorGUILayout.Popup(ti, new[] { "対象に", "自分に" }, GUILayout.Width(80)); if (nt != ti) Set(q, "to", nt == 1 ? "me" : "foe");
                if (GUILayout.Button("✕", GUILayout.Width(24))) Do(() => { L.RemoveAt(ii); dirty = true; });
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.BeginHorizontal(); GUILayout.Space(16);
            if (L.Count < 8 && GUILayout.Button("＋ 効果を追加", GUILayout.Width(140))) Do(() => { var q = JV.Obj(); q["k"] = AO[0].v.S; q["p"] = 100; q["to"] = "foe"; L.Add(q); dirty = true; });
            EditorGUILayout.EndHorizontal();
        }
        // 名前だけの リスト (種族・属性)
        void NameListF(string label, string key, string pre, string addL, string[] refs)
        {
            EditorGUILayout.LabelField(label, EditorStyles.miniBoldLabel);
            if (!P[key].IsArr) P[key] = JV.Arr();
            for (int i = 0; i < P[key].Count; i++)
            {
                var ec = P[key][i]; int ii = i; EditorGUILayout.BeginHorizontal(); var nn = EditorGUILayout.TextField(ec["name"].S, GUILayout.MaxWidth(300)); if (nn != ec["name"].S) Set(ec, "name", nn);
                if (GUILayout.Button("✕", GUILayout.Width(24)) && EditorUtility.DisplayDialog("RPGスタジオ", $"「{ec["name"].S}」を削除しますか？", "削除", "キャンセル"))
                {
                    var cid = ec["id"].S; Do(() => { P[key].RemoveAt(ii); foreach (var k0 in new[] { "enemies", "items", "skills", "actors", "classes", "sets" }) foreach (var o2 in P[k0].Items) foreach (var r in refs) if (o2[r].S == cid) o2[r] = ""; if (key == "wtypes") foreach (var k0 in new[] { "actors", "classes", "skills" }) foreach (var o2 in P[k0].Items) foreach (var ak in new[] { "wts", "needW" }) if (o2[ak].IsArr) { var keep = JV.Arr(); foreach (var x in o2[ak].Items) if (x.S != cid) keep.Add(x.S); o2[ak] = keep; } dirty = true; });
                }
                EditorGUILayout.EndHorizontal();
            }
            if (GUILayout.Button(addL, GUILayout.Width(300))) Do(() => { var q = JV.Obj(); q["id"] = pre + Uid(); q["name"] = "新しい名前"; P[key].Add(q); dirty = true; });
        }

        // ---------- コモンイベント ----------
        void CommonTab()
        {
            var list = P["commons"];
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.BeginVertical(GUILayout.Width(240));
            EditorGUILayout.HelpBox("何度も使う処理を1つにまとめて、イベントの「コモンイベント」コマンドで呼び出せます。", MessageType.None);
            for (int i = 0; i < list.Count; i++) { int ii = i; if (GUILayout.Toggle(i == csel, list[i]["name"].S, EditorStyles.miniButton) && i != csel) Do(() => { csel = ii; selCmd = null; }); }
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("＋ 新規作成")) Do(() => { var c = JV.Obj(); c["id"] = "c" + Uid(); c["name"] = "コモン" + (list.Count + 1); c["cmds"] = JV.Arr(); list.Add(c); csel = list.Count - 1; });
            GUI.enabled = list.Count > 0;
            if (GUILayout.Button("🗑 削除")) Do(() => { if (EditorUtility.DisplayDialog("RPGスタジオ", "削除しますか？", "削除", "キャンセル")) { list.RemoveAt(csel); csel = Mathf.Max(0, csel - 1); } });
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
            int stab = TabBar("settings", new[] { "🎮 ゲーム", "⚔ システム", "🛡 装備・属性", "🎨 外観・名前", "🔢 スイッチ・変数" });
            if (stab == 0)
            {
                EditorGUILayout.LabelField("📱 画面の向き", EditorStyles.boldLabel);
                PopupJV("この作品の画面の向き", P, "orient", new List<(JV, string)> { ("", "自動 (画面に合わせる)"), ("port", "📱 縦向き"), ("land", "🖥 横向き") });
                BoolF("🎮 スマホの画面にパッドを表示 (オフ = タッチ操作)", P, "vpad");
                { bool ct = !P["noCtrl"].B; bool nc = EditorGUILayout.Toggle("🕹 コントローラーに対応", ct); if (nc != ct) Do(() => P["noCtrl"] = !nc); }
                if (P["vpad"].B) { int pt = P["padType"].S == "dpad" ? 1 : 0; int np = EditorGUILayout.Popup("🎮 パッドの種類", pt, new[] { "フリースティック (タッチした場所に表示)", "十字キーと A・B" }); if (np != pt) Do(() => { if (np == 1) P["padType"] = "dpad"; else P.Remove("padType"); }); }
                if (P["vpad"].B && P["padType"].S != "dpad") { if (!P.Has("stickBtn") && P["stickA"].B) Do(() => { P["stickBtn"] = "a"; P.Remove("stickA"); }); PopupJV("🅰 スティック時のボタン", P, "stickBtn", new List<(JV, string)> { ("", "なし (タッチで決定)"), ("a", "A のみ"), ("ab", "A と B") }); }
                PopupJV("🎮 パッド・スティックの大きさ (スマホ)", P, "padS", new List<(JV, string)> { ("", "普通"), ("s", "小さめ"), ("l", "大きめ") });
                if (P["vpad"].B && (P["padType"].S == "dpad" || P["stickBtn"].B)) PopupJV("🅰 ボタンの大きさ", P, "btnS", new List<(JV, string)> { ("", "パッドと同じ"), ("s", "小さめ"), ("m", "普通"), ("l", "大きめ"), ("xl", "特大") });
                AppIconGUI();
                { int pa = P.Has("padA") && !P["padA"].IsNull ? P["padA"].I : 55; int na = EditorGUILayout.IntSlider("🎮 パッドの不透明度 (%)", pa, 15, 100); if (na != pa) Do(() => P["padA"] = na); }
                EditorGUILayout.LabelField("タイトル画面", EditorStyles.boldLabel);
                var t = P["title"];
                TextF("ゲームの名前", t, "name"); TextF("サブタイトル", t, "sub");
                BgmField("タイトル曲", t, "bgm", Pairs(L("bgms")));
                string bg0 = t["bg"].S; BbgField("背景", t, "bg", Pairs(L("bbgs")));
                // 背景を えらびなおしたら、タイトルの 絵 (写真) は はずす (絵が あると 背景が かくれるので)
                if (t["bg"].S != bg0 && t["img"].S != "") Set(t, "img", "");
                ImageField("タイトル画像 (設定すると背景より優先)", t, "img", "t");
                // 戦闘の 曲: マップの 設定や イベントで きめた 曲が あれば そちらが さき (engine.js と おなじ)
                EditorGUILayout.LabelField("🎵 戦闘BGM", EditorStyles.boldLabel);
                { var bo = new List<(JV, string)> { ("", "戦闘 (初期設定の曲)") }; bo.AddRange(Pairs(L("bgms"))); BgmField("通常戦闘", P, "bbgm", bo, "battle"); }
                { var bo = new List<(JV, string)> { ("", "ボス (初期設定の曲)") }; bo.AddRange(Pairs(L("bgms"))); BgmField("ボス戦", P, "bossBgm", bo, "boss"); }
                { var bo = new List<(JV, string)> { ("", "勝利のファンファーレ (初期設定)"), ("none", "鳴らさない") }; bo.AddRange(Pairs(L("bgms")).Where(b => b.Item1.S != "victory")); BgmField("勝利のファンファーレ", P, "winBgm", bo, "victory"); }
                EditorGUILayout.HelpBox("マップの設定で戦闘BGMを指定したマップでは、そちらが流れます。勝利のファンファーレは、戦闘に勝ったときに流れる曲です。", MessageType.None);
                TextF("ファイル名 (一覧用)", P, "name");
                EditorGUILayout.LabelField("ゲーム開始", EditorStyles.boldLabel);
                var s = P["start"];
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField("スタート地点", $"{NameOf(P["maps"], s["map"].S)} ({s["x"].I}, {s["y"].I})");
                if (GUILayout.Button("🎯 マップで指定", GUILayout.Width(130))) Do(() => StartPick(s));
                EditorGUILayout.EndHorizontal();
                int pm = P["pmax"].I > 0 ? Mathf.Min(6, P["pmax"].I) : 4, pm2 = EditorGUILayout.IntSlider("パーティの人数", pm, 1, 6); if (pm2 != pm) Set(P, "pmax", pm2);
                int rm = P["rmax"].IsNull ? 99 : P["rmax"].I, rm2 = EditorGUILayout.IntSlider("酒場に預けられる人数 (0でなし)", rm, 0, 99); if (rm2 != rm) Set(P, "rmax", rm2);
                MultiF($"初期パーティ ({pm2}人まで)", P, "party", "actors", pm2);
                IntF("初期ゴールド", P, "gold", 0, 9999999);
                PopupJV("難易度", P, "diff", Pairs(L("diffs")));
                PopupJV("戦闘画面の表示", P, "bview", new List<(JV v, string n)> { ((JV)"", "フロントビュー (敵のみ表示)"), ((JV)"side", "サイドビュー (仲間が右に並び、時間ゲージで行動)") });
            }
            if (stab == 1)
            {
                EditorGUILayout.LabelField("ゲームシステム (スキルポイント・ワープ・セーブ・戦闘)", EditorStyles.boldLabel);
                IntF("レベルが1上がるごとにもらえるスキルポイント", P, "spLv", 0, 99); BoolF("メニューの「きろく」からワープできる", P, "warpMenu"); BoolF("🧭 ミニマップを右上に表示", P, "mini");
                FormulaField("通常攻撃のダメージ計算式 (味方・敵共通)", P, "atkF");
            }
            if (stab == 2)
            {
                EditorGUILayout.LabelField("装備 (全員共通。キャラごとの変更は「仲間」で)", EditorStyles.boldLabel);
                if (!P["etypes"].IsArr || P["etypes"].Count == 0) { var ea = JV.Arr(); foreach (var et0 in GameData.ETYPES_DEF) { var q = JV.Obj(); q["id"] = et0.id; q["name"] = et0.name; ea.Add(q); } P["etypes"] = ea; dirty = true; }
                EditorGUILayout.LabelField("装備の種類 (武器 = 攻撃力、防具 = 防御力、それ以外は選んだ能力値が上がる)", EditorStyles.wordWrappedMiniLabel);
                for (int i = 0; i < P["etypes"].Count; i++)
                {
                    var et1 = P["etypes"][i]; int ii = i; bool def = et1["id"].S == "weapon" || et1["id"].S == "armor" || et1["id"].S == "acc";
                    EditorGUILayout.BeginHorizontal(); var nn = EditorGUILayout.TextField(et1["name"].S, GUILayout.MaxWidth(300)); if (nn != et1["name"].S) Set(et1, "name", nn);
                    GUI.enabled = !def; if (GUILayout.Button("✕", GUILayout.Width(24)) && EditorUtility.DisplayDialog("RPGスタジオ", "この装備の種類を削除しますか？ (この種類のアイテムは「大事なもの」になります)", "削除", "キャンセル")) { var id = et1["id"].S; Do(() => { foreach (var it in P["items"].Items) if (it["kind"].S == id) it["kind"] = "key"; P["etypes"].RemoveAt(ii); dirty = true; }); }
                    GUI.enabled = true; EditorGUILayout.EndHorizontal();
                }
                if (GUILayout.Button("＋ 装備の種類を追加 (例: 盾・兜)", GUILayout.Width(300))) Do(() => { var q = JV.Obj(); q["id"] = "et" + Uid(); q["name"] = "新しい種類"; P["etypes"].Add(q); dirty = true; });
                EditorGUILayout.LabelField("装備のカテゴリ (女性用・剣士用 など。キャラに設定し、装備側で選択)", EditorStyles.miniBoldLabel);
                if (!P["ecats"].IsArr) P["ecats"] = JV.Arr();
                for (int i = 0; i < P["ecats"].Count; i++)
                {
                    var ec = P["ecats"][i]; int ii = i; EditorGUILayout.BeginHorizontal(); var nn2 = EditorGUILayout.TextField(ec["name"].S, GUILayout.MaxWidth(300)); if (nn2 != ec["name"].S) Set(ec, "name", nn2);
                    if (GUILayout.Button("✕", GUILayout.Width(24)) && EditorUtility.DisplayDialog("RPGスタジオ", $"カテゴリ「{ec["name"].S}」を削除しますか？", "削除", "キャンセル")) { var cid = ec["id"].S; Do(() => { P["ecats"].RemoveAt(ii); foreach (var o2 in P["actors"].Items.Concat(P["items"].Items)) foreach (var k2 in new[] { "cats", "ecat" }) if (o2[k2].IsArr) o2[k2] = JV.Arr(o2[k2].Items.Where(x => x.S != cid)); dirty = true; }); }
                    EditorGUILayout.EndHorizontal();
                }
                if (GUILayout.Button("＋ カテゴリを作成 (例: 女性・剣士)", GUILayout.Width(300))) Do(() => { var q = JV.Obj(); q["id"] = "ec" + Uid(); q["name"] = "新しいカテゴリ"; P["ecats"].Add(q); dirty = true; });
                NameListF("敵の種族 (ドラゴン・アンデッド など)。装備やスキルの「特攻」で、その種族に強くできます", "races", "rc", "＋ 種族を作成", new[] { "race", "slay" });
                NameListF("武器タイプ (剣・弓・杖 など)。装備に設定し、キャラ・職業の「装備できる武器タイプ」やスキルの「この武器タイプのときだけ」に使います", "wtypes", "wt", "＋ 武器タイプを作成", new[] { "wtype" });
                NameListF("オリジナルの属性 (炎・氷・雷 のほかに)", "els", "el", "＋ 属性を作成", new[] { "el", "weak", "res", "nul", "elw", "elr" });
                EditorGUILayout.LabelField("共通の装備欄 (並び順・数)", EditorStyles.miniBoldLabel);
                SlotsField(P, "slots");
                if (GUILayout.Button("＋ 盾・頭・体・足の欄をまとめて追加", GUILayout.Width(300))) Do(() =>
                {
                    if (!P["slots"].IsArr || P["slots"].Count == 0) { var arr = JV.Arr(); foreach (var s0 in GameData.Slots(P, null)) { var q = JV.Obj(); q["n"] = s0.n; q["t"] = s0.t; arr.Add(q); } P["slots"] = arr; }
                    foreach (var (n, t) in new[] { ("盾", "shield"), ("頭", "head"), ("体", "armor"), ("足", "foot") })
                        if (!P["slots"].Items.Any(s0 => s0["t"].S == t) && GameData.ETypes(P).Any(e => e.id == t)) { int i = P["slots"].Items.FindIndex(s0 => s0["t"].S == "acc"); var q = JV.Obj(); q["n"] = n; q["t"] = t; P["slots"].Insert(i < 0 ? P["slots"].Count : i, q); }
                    dirty = true;
                });
            }
            if (stab == 3)
            {
                EditorGUILayout.LabelField("ウィンドウのデザイン (戦闘・メニュー・会話)", EditorStyles.miniBoldLabel);
                PopupJV("ウィンドウの色", P, "winTheme", new List<(JV, string)> { ("", "紺 (標準)"), ("black", "黒"), ("wood", "木"), ("pink", "ピンク"), ("green", "緑"), ("sky", "空色"), ("gold", "金の縁取り") });
                IntF("ウィンドウの不透明度 (%)  0で標準", P, "winA", 0, 100); BoolF("ウィンドウの角を四角にする", P, "winSq"); BoolF("💾 マップ移動時にオートセーブ", P, "autoSave"); BoolF("⏩ 早送り (C キー・R ボタン) を使わない", P, "noFast"); BoolF("💾 クイックセーブ (Q キー / L キーでロード) を使わない", P, "noQuick"); BoolF("AUTO (オート戦闘。Tab キー) を使わない", P, "noAuto");
                BoolF("MSG 会話のオート送り (M キー) を使わない", P, "noAmsg"); BoolF("LOG 会話ログ (H キー) を使わない", P, "noLog"); BoolF("メニューの「オプション」を使わない", P, "noOpt"); BoolF("ダッシュを使わない", P, "noDash");
                BoolF("メニューの「まとめて回復」を使わない", P, "noHealAll"); BoolF("そうびの「さいきょう そうび」を使わない", P, "noBest"); BoolF("どうぐの「ならびかえ」を使わない", P, "noSort"); BoolF("ショップのまとめ買い・まとめ売りを使わない", P, "noBulk");
                BoolF("戦闘で見つけた弱点を表示しない", P, "noWeak"); BoolF("戦闘で敵の HP バーを表示しない (いちど倒した敵だけ出ます)", P, "noEhp"); BoolF("戦闘で行動の順番を表示しない", P, "noOrder"); BoolF("レベルアップの くわしい能力の上がり方を表示しない", P, "noLvDetail"); BoolF("戦闘のカーソル記憶を使わない", P, "noCurMem"); BoolF("メニューに宝箱ののこりを表示しない", P, "noChest"); BoolF("💾 セーブの確認を省く (「セーブしますか？」と上書き確認)", P, "saveFast");
                BoolF("メニューの「ちず」(マップの全体図) を使わない", P, "noMapView"); BoolF("メニューの「プレイデータ」を使わない", P, "noStats"); BoolF("オプションの「むずかしさ」を使わない", P, "noDiff"); BoolF("全滅したときの「やりなおす」を使わない", P, "noRetry");
                BoolF("新しい どうぐの NEW を表示しない", P, "noNew"); BoolF("よんだ会話のスキップ (Ctrl キー・MSG 長押し) を使わない", P, "noSkip"); BoolF("ショップの「いらないものを うる」を使わない", P, "noJunk"); BoolF("🏆 勝利時のリザルト画面を使わない (メッセージで表示)", P, "noResult");
                EditorGUILayout.LabelField("ステータス名 (空欄なら標準の名前)", EditorStyles.miniBoldLabel);
                if (!P["terms"].IsObj) P["terms"] = JV.Obj();
                foreach (var (tk, tn) in new[] { ("hp", "HP"), ("mp", "MP"), ("atk", "攻撃力"), ("def", "防御力"), ("spd", "素早さ"), ("mat", "魔力"), ("mdf", "魔力防御"), ("lv", "レベル"), ("exp", "経験値"), ("gold", "通貨の単位 (G)") }) TextF(tn, P["terms"], tk);
                EditorGUILayout.LabelField("コマンド名 (空欄なら標準の名前)", EditorStyles.miniBoldLabel);
                if (!P["cmdN"].IsObj) P["cmdN"] = JV.Obj();
                foreach (var (ck, cn) in new[] { ("b_fight", "戦闘: たたかう"), ("b_skill", "戦闘: わざ"), ("b_item", "戦闘: どうぐ"), ("b_guard", "戦闘: ぼうぎょ"), ("b_run", "戦闘: にげる"), ("m_item", "メニュー: どうぐ"), ("m_skill", "メニュー: わざ"), ("m_equip", "メニュー: そうび"), ("m_status", "メニュー: つよさ"), ("m_order", "メニュー: ならびかえ"), ("m_tac", "メニュー: さくせん"), ("m_quest", "メニュー: クエスト"), ("m_rec", "メニュー: きろく"), ("m_save", "メニュー: セーブ"), ("m_title", "メニュー: タイトルへ"), ("t_new", "タイトル: はじめから"), ("t_cont", "タイトル: つづきから") }) TextF(cn, P["cmdN"], ck);
            }
            if (stab == 4)
            {
                svKind = GUILayout.Toolbar(svKind, new[] { "🔘 スイッチ", "🔢 変数" }, GUILayout.Height(22));
                if (svKind == 0) { if (!P["swNames"].IsObj) P["swNames"] = JV.Obj(); NameTable(P["swNames"], "スイッチ"); }
                else { if (!P["varNames"].IsObj) P["varNames"] = JV.Obj(); NameTable(P["varNames"], "変数"); }
            }
            EditorGUILayout.EndScrollView();
        }
        int svKind; readonly int[] svPage = new int[2], svFilt = new int[2]; readonly string[] svQ = { "", "" };
        /// <summary>スイッチ・変数の 名前: さがす・しぼりこみ・20こずつの ページ</summary>
        void NameTable(JV names, string def)
        {
            bool sw = def == "スイッチ"; int ki = sw ? 0 : 1, all = sw ? GameData.SwN(P) : GameData.VarN(P);
            var used = new HashSet<int>();
            void Scan(IEnumerable<JV> L) { foreach (var c in L) { if (sw && (c["c"].S == "sw" || (c["c"].S == "if" && c["k"].S == "sw")) && c["n"].I > 0) used.Add(c["n"].I); if (!sw && c["vn"].I > 0) used.Add(c["vn"].I); Scan(c["br"].Items.SelectMany(b => b.IsArr ? b.Items : new List<JV> { b })); } }
            foreach (var m in P["maps"].Items) foreach (var e in m["events"].Items.Concat(m["mevs"].Items)) foreach (var pg in e["pages"].Items) { Scan(pg["cmds"].Items); var cd = pg["cond"]; if (sw) { if (cd["sw"].I > 0) used.Add(cd["sw"].I); if (cd["sw2"].I > 0) used.Add(cd["sw2"].I); } else if (cd["v"].I > 0) used.Add(cd["v"].I); }
            foreach (var c in P["commons"].Items) Scan(c["cmds"].Items);
            EditorGUILayout.BeginHorizontal();
            var q = EditorGUILayout.TextField("🔍 検索", svQ[ki]); if (q != svQ[ki]) { svQ[ki] = q; svPage[ki] = 0; }
            int f = EditorGUILayout.Popup(svFilt[ki], new[] { "すべて", "名前あり", "使用中" }, GUILayout.Width(110)); if (f != svFilt[ki]) { svFilt[ki] = f; svPage[ki] = 0; }
            EditorGUILayout.EndHorizontal();
            string ql = svQ[ki].Trim().ToLowerInvariant();
            var ids = Enumerable.Range(1, all).Where(i => (svFilt[ki] == 0 || (svFilt[ki] == 1 ? names[i.ToString()].S != "" : used.Contains(i))) && (ql == "" || i.ToString() == ql || names[i.ToString()].S.ToLowerInvariant().Contains(ql))).ToList();
            const int PS = 20; int pages = Mathf.Max(1, (ids.Count + PS - 1) / PS); svPage[ki] = Mathf.Clamp(svPage[ki], 0, pages - 1);
            foreach (var i in ids.Skip(svPage[ki] * PS).Take(PS)) { var k = i.ToString(); string cur = names[k].S, nv = EditorGUILayout.TextField(used.Contains(i) ? $"● {i}" : $"{i}", cur, GUILayout.MaxWidth(420)); if (nv != cur) { if (nv == "") names.Remove(k); else Set(names, k, nv); dirty = true; } }
            if (ids.Count == 0) EditorGUILayout.HelpBox("該当するものがありません", MessageType.None);
            EditorGUILayout.BeginHorizontal();
            if (pages > 1)
            {
                GUI.enabled = svPage[ki] > 0; if (GUILayout.Button("◀", GUILayout.Width(28))) svPage[ki]--; GUI.enabled = true;
                var labs = Enumerable.Range(0, pages).Select(p => $"{ids[p * PS]} 〜 {ids[Mathf.Min(ids.Count, p * PS + PS) - 1]}").ToArray(); svPage[ki] = EditorGUILayout.Popup(svPage[ki], labs, GUILayout.Width(120));
                GUI.enabled = svPage[ki] < pages - 1; if (GUILayout.Button("▶", GUILayout.Width(28))) svPage[ki]++; GUI.enabled = true;
            }
            GUILayout.FlexibleSpace();
            if (GUILayout.Button($"＋ 10個追加 (現在 {all}件)", GUILayout.Width(180))) { int nn = System.Math.Min(500, all + 10); Do(() => { P[sw ? "swN" : "varN"] = nn; svFilt[ki] = 0; svQ[ki] = ""; svPage[ki] = (nn - 1) / PS; dirty = true; }); }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.LabelField("● = イベントで使用中", EditorStyles.miniLabel);
        }
    }
}
