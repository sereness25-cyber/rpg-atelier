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
        static readonly string[] DSEG = { "🧑 仲間", "🎓 職業", "🤺 構え", "👾 敵", "✨ わざ", "💫 状態", "🎁 アイテム", "🧩 セット", "⚒️ 合成", "🏆 じっせき", "📜 依頼" };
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
        static readonly string[] GN = { "HP", "MP", "こうげき", "ぼうぎょ", "すばやさ", "魔力", "魔力防御" };

        JV NewData(string key)
        {
            var o = JV.Obj();
            switch (key)
            {
                case "actors": o["id"] = "a" + Uid(); o["name"] = "あたらしい仲間"; o["lv"] = 1; o["hp"] = 30; o["mp"] = 5; o["atk"] = 8; o["def"] = 6; o["spd"] = 6; o["skills"] = JV.Arr(); o["spr"] = "pc:squire"; o["face"] = ""; o["g"] = JV.Obj(); o["g"]["type"] = "normal"; break;
                case "enemies": o["id"] = "e" + Uid(); o["name"] = "あたらしい敵"; o["art"] = "slime"; o["col"] = "#4ab0e0"; o["hp"] = 20; o["mp"] = 0; o["atk"] = 8; o["def"] = 4; o["spd"] = 5; o["exp"] = 5; o["gold"] = 5; o["drop"] = ""; o["rate"] = 0; o["skills"] = JV.Arr(); o["lv"] = 1; o["gr"] = "normal"; break;
                case "items": o["id"] = "i" + Uid(); o["name"] = "あたらしい アイテム"; o["kind"] = "heal"; o["val"] = 30; o["price"] = 10; o["desc"] = ""; break;
                case "classes": o["id"] = "j" + Uid(); o["name"] = "あたらしい 職業"; o["skills"] = JV.Arr(); break;
                case "sets": o["id"] = "q" + Uid(); o["name"] = "あたらしい セット"; o["items"] = JV.Arr(); break;
                case "recipes": o["id"] = "r" + Uid(); o["out"] = P["items"].Count > 0 ? P["items"][0]["id"].S : ""; o["outN"] = 1; o["mats"] = JV.Arr(); o["gold"] = 0; break;
                case "stances": o["id"] = "k" + Uid(); o["name"] = "あたらしい 構え"; o["s_atk"] = 100; o["s_def"] = 100; o["s_spd"] = 100; break;
                case "reqs": o["id"] = "w" + Uid(); o["name"] = "あたらしい 依頼"; o["desc"] = ""; o["c"] = "item"; o["it"] = P["items"].Count > 0 ? P["items"][0]["id"].S : ""; o["en"] = P["enemies"].Count > 0 ? P["enemies"][0]["id"].S : ""; o["n"] = 3; o["take"] = true; o["gold"] = 100; o["exp"] = 0; break;
                case "achs": o["id"] = "h" + Uid(); o["name"] = "あたらしい じっせき"; o["desc"] = ""; o["c"] = "wins"; o["v"] = 10; break;
                case "ails": o["id"] = "al" + Uid(); o["name"] = "あたらしい 状態"; o["col"] = "#ff8a4a"; o["type"] = "none"; o["t"] = 3; o["sm_atk"] = 120; break;
                default: o["id"] = "s" + Uid(); o["name"] = "あたらしい わざ"; o["kind"] = "atk"; o["mp"] = 3; o["power"] = 15; o["desc"] = ""; break;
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
            int tb = TabBar("actors", new[] { "🧑 きほん", "📈 成長", "✨ わざ・構え", "⚔ 戦闘コマンド", "🛡 装備", "💎 特殊効果" });
            if (tb == 0)
            {
                FaceField("顔", a, "face", false);
                TextF("名前", a, "name");
                IntF("はじめの レベル", a, "lv", 1, 99);
                SpriteField("マップで 歩く すがた", a, "spr");
                PopupJV("はじめの さくせん", a, "tac", Pairs(L("tacs")));
                EditorGUILayout.Space(6);
                EditorGUILayout.LabelField("仲間に なる スイッチ", EditorStyles.boldLabel);
                SwPopup("この スイッチが ON の ときだけ 仲間に できる", a, "jsw", ("(いつでも)"));
                SwPopup("仲間に なったら ON に する スイッチ", a, "onsw", ("(なし)"));
                EditorGUILayout.Space(6);
                PopupJV("はじめの 職業 (「データ」→「職業」で つくる)", a, "cls", ClsOpts());
            }
            if (tb == 1)
            {
                EditorGUILayout.LabelField("レベル1 の つよさ", EditorStyles.boldLabel);
                for (int i = 0; i < 5; i++) IntF(GN[i] + " (レベル1)", a, GK[i], 0, 99999); OptIntF("魔力 (レベル1) からで こうげきと おなじ", a, "mat"); OptIntF("魔力防御 (レベル1) からで ぼうぎょと おなじ", a, "mdf");
                EditorGUILayout.Space(6);
                EditorGUILayout.LabelField("成長曲線", EditorStyles.boldLabel);
                GrowPart(a);
            }
            if (tb == 2)
            {
                SkillsPart(a, "skills");
                EditorGUILayout.Space(6);
                ChecksF("🤺 つかえる 構え (戦闘の「かまえ」で えらぶ)", a, "stc", P["stances"].Items.Select(s => (s["id"].S, s["name"].S)).ToList(), "「構え」で 構えを つくると えらべます");
            }
            if (tb == 3) BcmdPart(a);
            if (tb == 4)
            {
                EditorGUILayout.LabelField("装備の 欄", EditorStyles.boldLabel);
                ChecksF("このキャラの カテゴリ (女性・剣士 など。装備の せいげんに つかう)", a, "cats", P["ecats"].Items.Select(c => (c["id"].S, c["name"].S)).ToList(), "「設定」で カテゴリを つくると えらべます");
                BoolF("このキャラだけ 装備の 欄を かえる (しないと 設定の 共通の 欄)", a, "slotOn");
                if (a["slotOn"].B) SlotsField(a, "slots");
                BoolF("⚔ 二刀流 (盾の 欄に ぶきも そうびできる。2つ もつと こうげきが 2かいに)", a, "dual");
            }
            if (tb == 5)
            {
                EditorGUILayout.LabelField("特殊効果 (このキャラだけ)", EditorStyles.boldLabel);
                BoolF("✨ 特殊効果を つける", a, "trOn");
                if (a["trOn"].B) TraitFields(a);
            }
        }

        // いくつでも えらべる チェック (id の 配列)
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
            IntF("さいだいHP + (マイナスも)", o, "p_hp", -9999, 9999); IntF("さいだいMP +", o, "p_mp", -999, 999);
            IntF("こうげき +", o, "p_atk", -999, 999); IntF("ぼうぎょ +", o, "p_def", -999, 999); IntF("すばやさ +", o, "p_spd", -999, 999); IntF("魔力 +", o, "p_mat", -999, 999); IntF("魔力防御 +", o, "p_mdf", -999, 999);
            IntF("かいしんの 確率 + (%)", o, "crit", 0, 100); IntF("こうげきされたら はんげき (%)", o, "cnt", 0, 100); IntF("なかまを かばう (%)", o, "cover", 0, 100); BoolF("ふつうの こうげきが 2かいに なる", o, "dbl");
            IntF("🥊 素手 (ぶきなし) の とき こうげき + (%)", o, "bareA", -90, 1000); IntF("🥊 素手の とき かいしんの 確率 + (%)", o, "bareC", 0, 100); BoolF("🥊 素手の とき ふつうの こうげきが 2かいに なる", o, "bareDbl");
            PopupJV("ふつうの こうげきの 属性", o, "elw", PL("els"));
            AddsField("ふつうの こうげきの 追加効果 (状態・バフ・デバフ)", o);
            PopupJV("とっこう (この 種族に つよい)", o, "slay", RaceOpts()); if (o["slay"].S != "") IntF("とっこうの ダメージ (%) からで 200", o, "slayM", 0, 1000);
            PopupJV("ふつうの こうげきで つける 状態異常", o, "ailA", PL("ails")); if (o["ailA"].S != "") IntF("かかる 確率(%)", o, "ailAP", 1, 100);
            PopupJV("ふせぐ 状態異常", o, "guard", PL("accGuard")); PopupJV("つよくなる 属性 (ダメージ はんぶん)", o, "elr", PL("els"));
            IntF("まいターン HPが かいふく (さいだいHPの %)", o, "regen", 0, 100); IntF("まいターン MPが かいふく", o, "mpr", 0, 999); IntF("つかう MPが へる (%)", o, "mpc", 0, 90);
            IntF("もらえる けいけんち + (%)", o, "expUp", 0, 999); IntF("もらえる お金 + (%)", o, "goldUp", 0, 999);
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
            GUI.enabled = L2.Count < 8; if (GUILayout.Button("＋ 欄を ふやす", GUILayout.Width(140))) Do(() => { var t = ET[ET.Count - 1]; var q = JV.Obj(); q["n"] = t.name; q["t"] = t.id; L2.Add(q); dirty = true; }); GUI.enabled = true;
        }
        // ダメージ・かいふくの 計算式 (ためしの 数を 下に 出す)
        void FormulaField(string label, JV o, string k)
        {
            TextF(label, o, k); string f = o[k].S.Trim();
            if (f == "") { EditorGUILayout.HelpBox("からっぽ = いつもの 計算。れい: a.atk * 4 - b.def * 2", MessageType.None); return; }
            var A0 = new Dictionary<string, double> { { "atk", 30 }, { "def", 15 }, { "spd", 10 }, { "mat", 25 }, { "mdf", 12 }, { "hp", 80 }, { "mhp", 100 }, { "mp", 20 }, { "mmp", 30 }, { "lv", 10 } };
            var B0 = new Dictionary<string, double> { { "atk", 20 }, { "def", 12 }, { "spd", 8 }, { "mat", 15 }, { "mdf", 10 }, { "hp", 60 }, { "mhp", 60 }, { "mp", 0 }, { "mmp", 0 }, { "lv", 8 } };
            double r = GameData.CalcF(f, A0, B0, null);
            EditorGUILayout.HelpBox(double.IsNaN(r) ? "⚠️ しきが まちがっています (いつもの 計算に なります)" : $"ためし: こうげき30 の 人 → ぼうぎょ12 の あいて = {System.Math.Floor(r + 0.5)}\na = つかう人、b = あいて  .atk .def .spd .hp .mhp .mp .mmp .lv  v[1] = 変数1\n+ - * / % ( )  min max rand(x,y) abs floor round", double.IsNaN(r) ? MessageType.Warning : MessageType.None);
        }

        // 成長曲線と おぼえる わざ (仲間と、仲間に なる 敵で つかう)
        void GrowPart(JV a)
        {
            if (!a["g"].IsObj) { Do(() => a["g"] = JV.Obj()); return; }
            var g = a["g"];
            PopupJV("全体の のび方", g, "type", Pairs(L("gtypes")));
            PopupJV("レベルの あがりやすさ", g, "exp", Pairs(L("etypes")));
            if (g["exp"].S == "custom") { IntF("レベル2に ひつような けいけんち (0で 14)", g, "e1", 0, 99999); IntF("ふえかた (100 = まっすぐ・200 = ぐんぐん。0で 188)", g, "ep", 0, 400); }
            EditorGUILayout.LabelField("レベル99 の つよさ (からっぽ = 自動)", EditorStyles.miniLabel);
            for (int i = 0; i < GK.Length; i++)
            {
                string k = GK[i]; EditorGUILayout.BeginHorizontal();
                string cur = g[k].IsNull ? "" : g[k].S;
                string nv = EditorGUILayout.TextField(GN[i] + " Lv99", cur);
                GUILayout.Label("自動: " + GameData.GrowAuto(a, k), EditorStyles.miniLabel, GUILayout.Width(80));
                var to = new List<(JV, string)> { ("", "全体と おなじ") }; to.AddRange(Pairs(L("gtypes"))); PopupJV(null, g, "t_" + k, to);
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
            EditorGUILayout.BeginHorizontal(); GUILayout.Label("けいけんち", GUILayout.Width(70)); foreach (var lv in lvs) GUILayout.Label(GameData.ExpNeed(a, lv).ToString(), GUILayout.Width(48)); EditorGUILayout.EndHorizontal();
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
                    GUILayout.Label($"なかま ({pt.Count}/{pmax}人)", EditorStyles.miniBoldLabel); GUILayout.FlexibleSpace();
                    GUILayout.Label("みんな Lv", GUILayout.Width(60)); btLv = Mathf.Clamp(EditorGUILayout.IntField(btLv, GUILayout.Width(36)), 1, 99);
                    if (GUILayout.Button("そろえる", GUILayout.Width(64))) { int v = btLv; Do(() => { foreach (var q in pt) q["lv"] = v; dirty = true; }); }
                }
                for (int i = 0; i < pt.Count; i++)
                {
                    var q = pt[i]; int ci = acts.FindIndex(a => a["id"].S == q["a"].S); int idx = i;
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        int ni = EditorGUILayout.Popup(Mathf.Max(0, ci), names);
                        if (ni != ci) { var nid = acts[ni]["id"].S; if (pt.Any(z => z != q && z["a"].S == nid)) ShowNotification(new GUIContent("その なかまは もう いるよ")); else Set(q, "a", nid); }
                        GUILayout.Label("Lv", GUILayout.Width(18)); int lv = Mathf.Clamp(EditorGUILayout.IntField(Mathf.Max(1, q["lv"].I), GUILayout.Width(36)), 1, 99); if (lv != q["lv"].I) Set(q, "lv", lv);
                        int neq = q["eq"].Items.Count(z => z.B); bool op = btEqOpen.Contains(i); if (GUILayout.Button("🛡" + (neq > 0 ? neq.ToString() : ""), GUILayout.Width(34))) { if (op) btEqOpen.Remove(i); else btEqOpen.Add(i); }
                        if (i > 0 && GUILayout.Button("▲", GUILayout.Width(24))) Do(() => { var t = pt[idx - 1]; pt[idx - 1] = pt[idx]; pt[idx] = t; dirty = true; });
                        if (pt.Count > 1 && GUILayout.Button("✕", GUILayout.Width(24))) Do(() => { pt.RemoveAt(idx); dirty = true; });
                    }
                    if (btEqOpen.Contains(i) && ci >= 0)
                    {   // そうび (その なかまが そうびできる ものだけ)
                        var ac = acts[ci]; var cl = P["classes"].Items.FirstOrDefault(c => c["id"].S == ac["cls"].S); var cats = JV.Obj(); var ca = JV.Arr(); foreach (var c in ac["cats"].Items) ca.Add(c.S); if (cl != null) foreach (var c in cl["cats"].Items) ca.Add(c.S); cats["cats"] = ca;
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
                if (pt.Count < pmax && free != null && GUILayout.Button("＋ なかまを くわえる")) { var fid = free["id"].S; int lv = pt.Count > 0 ? pt[pt.Count - 1]["lv"].I : 1; Do(() => { var q = JV.Obj(); q["a"] = fid; q["lv"] = lv; pt.Add(q); dirty = true; }); }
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
                    GUILayout.Label("もちもの", EditorStyles.miniBoldLabel); GUILayout.FlexibleSpace();
                    if (GUILayout.Button("つかう ものを ぜんぶ ×5", GUILayout.Width(150))) Do(() => { foreach (var it in items) if (!GameData.IsEquip(P, it) && it["kind"].S != "key") T[it["id"].S] = 5; dirty = true; });
                }
                var names = items.Select(it => it["name"].S).ToArray();
                foreach (var kv in T.Pairs.ToList())
                {
                    int ci = items.FindIndex(it => it["id"].S == kv.Key); if (ci < 0) { string dk = kv.Key; Do(() => { T.Remove(dk); dirty = true; }); continue; }
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        string key = kv.Key; int ni = EditorGUILayout.Popup(ci, names);
                        if (ni != ci) { string nid = items[ni]["id"].S; if (T.Has(nid)) ShowNotification(new GUIContent("もう あるよ")); else { int v = kv.Value.I; Do(() => { T.Remove(key); T[nid] = v; dirty = true; }); } }
                        GUILayout.Label("×", GUILayout.Width(12)); int n = Mathf.Clamp(EditorGUILayout.IntField(Mathf.Max(1, kv.Value.I), GUILayout.Width(36)), 1, 99); if (n != kv.Value.I) Set(T, key, n);
                        if (GUILayout.Button("✕", GUILayout.Width(24))) Do(() => { T.Remove(key); dirty = true; });
                    }
                }
                var free = items.FirstOrDefault(it => !T.Has(it["id"].S) && !GameData.IsEquip(P, it)) ?? items.FirstOrDefault(it => !T.Has(it["id"].S));
                if (free != null && GUILayout.Button("＋ アイテムを くわえる")) { string fid = free["id"].S; Do(() => { T[fid] = 3; dirty = true; }); }
            }
        }
        int simN = 100; string simTac = "";
        void EnemyForm(JV e)
        {
            TextF("名前", e, "name");
            using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
            {
                GUILayout.Label("⚔ 戦闘だけ テスト", EditorStyles.boldLabel, GUILayout.Width(120));
                GUILayout.Label("数", GUILayout.Width(18)); btN = EditorGUILayout.IntPopup(btN, new[] { "1", "2", "3" }, new[] { 1, 2, 3 }, GUILayout.Width(40));
                if (GUILayout.Button("▶ たたかう", GUILayout.Width(90))) { var id = e["id"].S; int n = e["big"].B ? 1 : btN, lv = btLv; Do(() => TestPlayAt($"battle:{id},{n},{lv}")); }
            }
            using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
            {
                GUILayout.Label(new GUIContent("📊 バランスを しらべる", "自動で 何回も たたかって、かてる わりあいを しらべる"), EditorStyles.boldLabel, GUILayout.Width(140));
                simN = EditorGUILayout.IntPopup(simN, new[] { "30回", "100回", "300回" }, new[] { 30, 100, 300 }, GUILayout.Width(60));
                var tl = L("tacs").Items.Where(x => x[0].S != "manual").ToList(); var tn = new[] { "仲間の さくせん" }.Concat(tl.Select(x => x[1].S)).ToArray();
                int ti = Mathf.Max(0, tl.FindIndex(x => x[0].S == simTac) + 1); ti = EditorGUILayout.Popup(ti, tn, GUILayout.Width(110)); simTac = ti == 0 ? "" : tl[ti - 1][0].S;
                if (GUILayout.Button("▶ しらべる", GUILayout.Width(80))) { var id = e["id"].S; int n = e["big"].B ? 1 : btN, lv = btLv, c = simN; string t = simTac; Do(() => TestPlayAt($"sim:{id}|{n}|{t},{c},{lv}")); }
            }
            BtPartyGUI();
            int tb = TabBar("enemies", new[] { "👾 きほん", "⚔ たたかい", "🔥 属性", "🎁 おとす", "🤝 仲間に なる" });
            if (tb == 0)
            {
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
                OptIntF("魔力 (からで こうげきと おなじ)", e, "mat"); OptIntF("魔力防御 (からで ぼうぎょと おなじ)", e, "mdf");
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
            if (tb == 1)
            {
                IntF("こうげきされたら はんげき (%)", e, "cnt", 0, 100);
                MultiF("つかう わざ", e, "skills", "skills");
                EActsField(e);
                AddsField("こうげきの 追加効果 (状態・バフ・デバフ)", e);
                PopupJV("こうげきに つく 状態異常", e, "ail", PL("ails")); if (e["ail"].S != "") IntF("かかる 確率 (%)", e, "ailP", 1, 100);
                EditorGUILayout.Space(4); GUILayout.Label("👹 第2形態 (ボスが すがたを かえる)", EditorStyles.boldLabel);
                PopupJV("第2形態 (この 敵に すがたを かえる)", e, "f2", PL("enemies"));
                if (e["f2"].S != "") { IntF("かわる タイミング: HPが この % いかに なったら (0で たおした とき)", e, "f2hp", 0, 99); TextF("かわる ときの ことば ({name}で 敵の 名前。からで「〜の ようすが おかしい…！」)", e, "f2msg"); }
            }
            if (tb == 2)
            {
                PopupJV("弱点 (ダメージ 2ばい)", e, "weak", PL("els")); PopupJV("つよい 属性 (ダメージ はんぶん)", e, "res", PL("els"));
                PopupJV("きかない 属性 (ダメージ 0)", e, "nul", PL("els")); IntF("ブレイク: 弱点を この 回数 つくと くずれる (0で なし)", e, "brk", 0, 9); PopupJV("種族 (とっこうに つかう。「設定」で つくる)", e, "race", RaceOpts());
            }
            if (tb == 3)
            {
                PopupJV("おとす アイテム", e, "drop", IdList("items", "(なし)"));
                if (e["drop"].B) IntF("おとす 確率 (%)", e, "rate", 0, 100);
                ItemNField("ほかに おとす アイテム", e, "drops", "%", 50, 100);
                PopupJV("ぬすめる アイテム", e, "steal", IdList("items", "(なし)")); if (e["steal"].B) IntF("ぬすめる 確率 (%) からで 50", e, "stealP", 0, 100);
            }
            if (tb == 4)
            {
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
                    GrowPart(e); SkillsPart(e, "jsk");
                    EditorGUILayout.LabelField("(おぼえる わざが からなら「つかう わざ」を レベル1から)", EditorStyles.miniLabel);
                    SpriteField("マップで 歩く すがた (先頭に したとき)", e, "jspr");
                }
            }
        }
        void ItemForm(JV o)
        {
            TextF("名前", o, "name");
            IconField(o);
            var kinds = Pairs(L("itemKinds")).Where(x => x.v.S != "weapon" && x.v.S != "armor" && x.v.S != "acc").ToList(); kinds.AddRange(GameData.ETypes(P).Select(t => ((JV)t.id, t.name + " (そうび)")));
            PopupJV("しゅるい", o, "kind", kinds);
            var vl = new Dictionary<string, string> { ["heal"] = "かいふくする HP", ["mp"] = "かいふくする MP", ["revive"] = "いきかえった時の HP(%)", ["weapon"] = "こうげき +", ["armor"] = "ぼうぎょ +", ["shield"] = "ぼうぎょ +", ["head"] = "ぼうぎょ +", ["foot"] = "ぼうぎょ +", ["key"] = "(つかわない)", ["cure"] = "(つかわない)" };
            string kd = o["kind"].S; bool eq = GameData.IsEquip(P, o), dt = System.Array.IndexOf(GameData.DEF_TYPES, kd) >= 0, other = eq && kd != "weapon" && !dt;
            int tb = eq ? TabBar("items", new[] { "🎁 きほん", "🧑 だれが そうび", "🎓 職業・わざ", "✨ エフェクト", "💎 特殊効果" }) : 0;
            if (tb == 0 && (kd == "heal" || kd == "mp" || kd == "revive" || kd == "cure"))
            {
                PopupJV("使える 場所", o, "iwhere", new List<(JV, string)> { ("", "おまかせ (かいふくは どこでも・状態異常は 戦闘だけ)"), ("both", "戦闘でも マップでも"), ("battle", "戦闘の ときだけ"), ("field", "マップ (メニュー) の ときだけ") });
                PopupJV("効果の はんい", o, "iscope", new List<(JV, string)> { ("", "おまかせ (仲間1人)"), ("one", "仲間1人を えらぶ"), ("all", "仲間 全員") });
            }
            if (tb == 0)
            {
                if (dt) { var so = new List<(JV, string)> { ("", "ぼうぎょ") }; so.AddRange(Pairs(L("accSt")).Where(x => x.v.S != "")); PopupJV("のびる つよさ (からで ぼうぎょ)", o, "st", so); if (o["st"].S != "") other = true; }
                if (other) PopupJV("のびる つよさ", o, "st", Pairs(L("accSt")));
                if (!other || o["st"].S != "") IntF(vl.TryGetValue(kd, out var lab) ? lab : other ? "のびる 数 (マイナスも できる)" : "あたい", o, "val", -999, 99999);
                if (kd == "learn") { PopupJV("おぼえる わざ", o, "lsk", IdList("skills", "(えらぶ)")); ChecksF("つかえる キャラ (えらばないと だれでも)", o, "lskA", P["actors"].Items.Select(c => (c["id"].S, c["name"].S)).ToList(), ""); }
                if (!eq && kd != "key") BoolF("♻️ つかっても なくならない (なんどでも つかえる)", o, "keep");
                IntF("ねだん", o, "price", 0, 999999);
                TextF("せつめい", o, "desc");
            }
            if (tb == 1)
            {
                if (eq)
                {
                    ChecksF("そうびできる カテゴリ (えらばないと だれでも)", o, "ecat", P["ecats"].Items.Select(c => (c["id"].S, c["name"].S)).ToList(), "「設定」で カテゴリ (女性・剣士 など) を つくると えらべます");
                    ChecksF("キャラ専用 (えらんだ キャラは カテゴリに かかわらず そうびできる)", o, "onlyA", P["actors"].Items.Select(c => (c["id"].S, c["name"].S)).ToList(), "");
                }
                if (eq) { var wo = new List<(JV, string)> { ("", "なし") }; foreach (var w in P["wtypes"].Items) wo.Add((w["id"].S, w["name"].S)); PopupJV("ぶきの しゅるい (わざの じょうけんに つかう)", o, "wtype", wo); }
                if (eq) BoolF("💀 のろわれている (そうびすると はずせない。イベントの「のろいを とく」で とける)", o, "curse");
            }
            if (tb == 2)
            {
                var co = new List<(JV, string)> { ("", "かわらない") }; foreach (var c in P["classes"].Items) co.Add((c["id"].S, c["name"].S));
                PopupJV("🎓 そうびしている あいだ この 職業に なる", o, "cls", co);
                ChecksF("✨ そうびしている あいだ つかえる わざ", o, "gsk", P["skills"].Items.Select(z => (z["id"].S, z["name"].S)).ToList(), "わざが まだ ありません");
            }
            if (tb == 3)
            {
                var fo = L("skillFx").Items.Select(x => ((JV)x[0].S, x[0].S == "" ? "いつもの (きりつけ)" : x[1].S)).ToList();
                PopupJV("こうげきの エフェクト", o, "fx", fo); FxPreview(o["fx"].S, true, o);
                EditorGUILayout.HelpBox("ふつうの こうげきで 出る エフェクト。ぶきに ないときは ほかの 装備の エフェクトを つかいます。", MessageType.None);
            }
            if (tb == 4) { EditorGUILayout.LabelField("💎 そうびしている あいだの 効果 (2かいこうげき・属性・かいしん など)", EditorStyles.boldLabel); TraitFields(o); }
        }
        static readonly (string v, string n)[] BCMD_C = { ("b_fight", "たたかう"), ("b_skill", "わざ (ぜんぶ)"), ("b_item", "どうぐ"), ("b_guard", "ぼうぎょ"), ("b_run", "にげる"), ("b_stance", "かまえ"), ("sk", "ひとつの わざ"), ("sg", "わざの グループ") };
        /// <summary>キャラごとの 戦闘コマンド (actor.bcmd = [{ c, n, s, ss }])</summary>
        void BcmdPart(JV a)
        {
            EditorGUILayout.LabelField("戦闘の コマンド (ならび・名前・わざを コマンドに)", EditorStyles.boldLabel);
            if (!a["bcmd"].IsArr) a["bcmd"] = JV.Arr(); var L = a["bcmd"];
            var SO = P["skills"].Items.Where(x => x["kind"].S != "passive").ToList();
            if (L.Count == 0)
            {
                EditorGUILayout.HelpBox("いまは いつもの コマンド (たたかう・わざ・どうぐ・ぼうぎょ・にげる・かまえ) です。", MessageType.None);
                if (GUILayout.Button("✏️ じぶんで きめる")) Do(() => { foreach (var c in new[] { "b_fight", "b_skill", "b_item", "b_guard", "b_run", "b_stance" }) { var q = JV.Obj(); q["c"] = c; L.Add(q); } dirty = true; });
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
                if (GUILayout.Button("＋ コマンドを ふやす") && L.Count < 10) Do(() => { var q = JV.Obj(); q["c"] = "sk"; q["s"] = SO.Count > 0 ? SO[0]["id"].S : ""; L.Add(q); dirty = true; });
                if (GUILayout.Button("↩ いつもに もどす")) Do(() => { L.Items.Clear(); dirty = true; });
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.HelpBox("・ひとつの わざ: その わざを そのまま コマンドに (れい: ぬすむ・いのる)\n・わざの グループ: えらんだ わざだけを まとめて 出す (れい: まほう / とくぎ)。ここで つかった わざは「わざ」コマンドには 出ません\n・名前が からなら いつもの 名前。おぼえて いない わざの コマンドは 出ません\n・キャラの 設定 → 職業の 設定 → いつもの じゅんに つかいます", MessageType.None);
        }
        void SkillForm(JV o)
        {
            TextF("名前", o, "name");
            IconField(o);
            PopupJV("しゅるい", o, "kind", Pairs(L("skillKinds")));
            string kd = o["kind"].S; bool atk = kd == "atk" || kd == "all";
            int tb = TabBar("skills", new[] { "✨ きほん", "⚡ こうか", "📚 おぼえる・じょうけん" });
            if (tb == 2)
            {
                if (kd == "passive") { ChecksF("この ぶきを そうびしているときだけ 効く", o, "needW", P["wtypes"].Items.Select(w => (w["id"].S, w["name"].S)).ToList(), ""); EditorGUILayout.HelpBox("パッシブ: おぼえているだけで ずっと 効きます (戦闘で えらぶ ことは ありません)", MessageType.None); TraitFields(o); TextF("せつめい", o, "desc"); return; }
                PopupJV("連携わざ: この なかまと いっしょの ときだけ", o, "with", IdList("actors", "(つかわない)")); if (o["with"].S != "") BoolF("あいても おなじ MPを つかう", o, "wmp");
                IntF("スキルポイントで おぼえる (つかう SP・0で ふつうに おぼえる)", o, "sp", 0, 99);
                if (o["sp"].I > 0) PopupJV("さきに おぼえる わざ (スキルツリー)", o, "req", IdList("skills", "(なし)").Where(x => x.Item1.S != o["id"].S).ToList());
                ChecksF("この ぶきを そうびしているときだけ つかえる (えらばないと いつでも)", o, "needW", P["wtypes"].Items.Select(w => (w["id"].S, w["name"].S)).ToList(), "「設定」で ぶきの しゅるい (剣・弓 など) を つくると えらべます");
            }
            if (tb == 0)
            {
                if (kd != "passive") PopupJV("使える 場所", o, "where", new List<(JV, string)> { ("", "おまかせ (しゅるいで きまる)"), ("both", "戦闘でも マップでも"), ("battle", "戦闘の ときだけ"), ("field", "マップ (メニュー) の ときだけ") });
                if (new[] { "atk", "all", "heal", "healall", "cure", "revive", "mpheal", "buff", "buffall", "debuff", "debuffall", "steal" }.Contains(kd)) PopupJV("効果の はんい", o, "scope", new List<(JV, string)> { ("", "おまかせ (しゅるいで きまる)"), ("one", "1人 (1体) を えらぶ"), ("all", "全体 (みんな)"), ("self", "じぶんだけ"), ("rand", "ランダムな 1体") });
                IntF("つかう MP", o, "mp", 0, 999); IntF("つかう HP (0で なし)", o, "hpc", 0, 9999);
            }
            if (tb == 1)
            {
                if (kd == "summon") { PopupJV("よびだす モンスター (「敵」から えらぶ)", o, "sum", IdList("enemies", "(えらんでね)")); IntF("いっしょに たたかう ターン (0で 3)", o, "sumT", 0, 9); }
            }
            if (kd == "trans")
            {
                if (tb == 1)
                {
                    TextF("かわった あとの 名前 (からで そのまま)", o, "tname"); FaceField("かわった ときの 顔", o, "tface", false); SpriteField("かわった ときの 見た目", o, "tspr"); IntF("つづく ターン (0で 戦闘が おわるまで)", o, "tt", 0, 99);
                    IntF("こうげき (%) からで 100", o, "tm_atk", 0, 1000); IntF("ぼうぎょ (%) からで 100", o, "tm_def", 0, 1000); IntF("すばやさ (%) からで 100", o, "tm_spd", 0, 1000);
                    IntF("かわった ときに HPが かいふく (%)", o, "thp", 0, 100); IntF("HPが この % いかの ときだけ つかえる (0で いつでも)", o, "hpU", 0, 100); IntF("HPが この % いかに なったら じどうで 変身 (0で しない)", o, "autoHp", 0, 100); BoolF("1回の 戦闘で 1回だけ", o, "once");
                    EditorGUILayout.LabelField("かわって いる あいだの 効果", EditorStyles.miniBoldLabel); TraitFields(o);
                }
                if (tb == 0) { PopupJV("エフェクト", o, "fx", L("skillFx").Items.Select(x => ((JV)x[0].S, x[1].S)).ToList()); TextF("せつめい", o, "desc"); }
                return;
            }
            if (tb == 1)
            {
                if (kd.Contains("buff"))
                {
                    var so = new List<(JV, string)> { ("", "つかわない (ふつうの アップ・ダウン)") }; foreach (var q in P["ails"].Items) so.Add((q["id"].S, (q["good"].B ? "⬆ " : "⬇ ") + q["name"].S));
                    PopupJV("つける 状態 (「データ」→「状態」で つくった もの)", o, "sta", so);
                    if (o["sta"].S != "") { if (kd.StartsWith("debuff")) IntF("かかる 確率(%)", o, "ailP", 1, 100); }
                    else {
                    PopupJV("かわる つよさ", o, "bst", new List<(JV, string)> { ("atk", "こうげき"), ("def", "ぼうぎょ"), ("spd", "すばやさ"), ("mat", "魔力"), ("mdf", "魔力防御") });
                    PopupJV("かわる 大きさ", o, "bn", new List<(JV, string)> { (1, "1だんかい (25%)"), (2, "2だんかい (50%)") });
                    IntF("アップ・ダウンが つづく ターン (からで 4)", o, "bt", 1, 99);
                    }
                }
                else if (kd != "cure") IntF(kd == "revive" ? "いきかえった時の HP(%)" : kd == "mpheal" ? "かいふくする MP" : kd.Contains("heal") ? "かいふくりょく" : "いりょく", o, "power", 0, 99999);
                if (atk && o["f"].S == "") BoolF("こうげき力で ダメージが かわる (剣わざ)", o, "phys");
                if (atk || kd == "heal" || kd == "healall" || kd == "mpheal") { FormulaField(kd.Contains("heal") ? "かいふくの 計算式" : "ダメージの 計算式", o, "f"); if (o["f"].S != "") IntF("ゆれはば (%)  からで 10", o, "fv", 0, 50); }
                if (atk) { IntF("こうげきする 回数 (0か1で 1)", o, "hits", 0, 9); IntF("あたえた ダメージの %を HPに すいとる", o, "drain", 0, 100); BoolF("あいての ぼうぎょを むしする", o, "pierce"); }
                if (kd == "heal" || kd == "healall") BoolF("状態異常も なおす", o, "cure");
                if (atk) { PopupJV("とっこう (この 種族に つよい)", o, "slay", RaceOpts()); if (o["slay"].S != "") IntF("とっこうの ダメージ (%) からで 200", o, "slayM", 0, 1000); }
                if (atk || kd == "heal" || kd == "healall") AddsField("わざの 追加効果 (状態・バフ・デバフ)", o);
                if (atk) { PopupJV("状態異常を つける", o, "ail", PL("ails")); if (o["ail"].S != "") IntF("かかる 確率(%)", o, "ailP", 1, 100); }
                if (o["sta"].S != "" || o["ail"].S != "" || o["adds"].Count > 0) IntF("つけた 状態が つづく ターン (0で 状態の せってい どおり)", o, "dur", 0, 99);
            }
            if (tb == 0)
            {
                PopupJV("エフェクト", o, "fx", L("skillFx").Items.Select(x => ((JV)x[0].S, x[1].S)).ToList()); FxPreview(o["fx"].S, false, o);
                if (atk) PopupJV("属性", o, "el", PL("skillEl"));
                TextF("せつめい", o, "desc");
            }
        }

        // ---------- 職業・セット・状態 ----------
        static readonly string[] AILT = { "none", "dot", "regen", "stop", "half", "seal" };
        static readonly string[] AILTN = { "つよさが かわるだけ (バフ・デバフ)", "まいターン ダメージ (どく みたい)", "まいターン かいふく", "うごけない (ねむり みたい)", "ときどき うごけない (まひ みたい)", "わざが つかえない" };
        void ClassForm(JV o)
        {
            int tb = TabBar("classes", new[] { "🎓 きほん", "✨ わざ・構え", "⚔ 戦闘コマンド", "🛡 装備", "💎 特殊効果" });
            if (tb == 0)
            {
                TextF("名前", o, "name"); TextF("せつめい", o, "desc");
                EditorGUILayout.LabelField("つよさの 補正 (%)  100 = そのまま (0 も そのまま)", EditorStyles.boldLabel);
                for (int i = 0; i < GK.Length; i++) IntF(GN[i] + " (%)", o, "cm_" + GK[i], 0, 500);
            }
            if (tb == 1)
            {
                EditorGUILayout.LabelField("この 職業で おぼえる わざ (キャラの わざに たされる)", EditorStyles.boldLabel);
                SkillsPart(o, "skills");
                ChecksF("🤺 この 職業で つかえる 構え", o, "stc", P["stances"].Items.Select(s => (s["id"].S, s["name"].S)).ToList(), "「構え」で 構えを つくると えらべます");
            }
            if (tb == 2) BcmdPart(o);
            if (tb == 3)
            {
                ChecksF("この 職業の カテゴリ (キャラの カテゴリに たされる)", o, "cats", CatOpts(), "「設定」→「装備」で カテゴリを つくると えらべます");
                BoolF("⚔ 二刀流 (この 職業は ぶきを 2つ もてる)", o, "dual");
            }
            if (tb == 4)
            {
                BoolF("✨ この 職業の 特殊効果を つける", o, "trOn"); if (o["trOn"].B) TraitFields(o);
            }
        }
        void SetForm(JV o)
        {
            TextF("セットの 名前", o, "name");
            ChecksF("セットの 装備", o, "items", P["items"].Items.Where(it => GameData.IsEquip(P, it)).Select(it => (it["id"].S, it["name"].S)).ToList(), "装備アイテムが まだ ありません");
            IntF("いくつ そろうと 効果が でるか (0で ぜんぶ)", o, "need", 0, 20); TextF("せつめい", o, "desc");
            EditorGUILayout.LabelField("そろったときの 効果", EditorStyles.boldLabel); TraitFields(o);
        }
        void AilForm(JV o)
        {
            TextF("名前", o, "name"); TextF("色 (#rrggbb)", o, "col");
            BoolF("⬆ いい 効果 (バフ)。「なおす」わざで きえない・ふせぐ 装備に とめられない", o, "good");
            int ti = System.Array.IndexOf(AILT, o["type"].Or("none")); if (ti < 0) ti = 0;
            int nt = EditorGUILayout.Popup("どんな 状態", ti, AILTN); if (nt != ti) Set(o, "type", AILT[nt]);
            IntF("つづく ターン (0で 戦闘が おわるまで)", o, "t", 0, 99);
            string ty = AILT[nt]; if (ty == "dot" || ty == "regen") IntF(ty == "regen" ? "まいターンの かいふく (さいだいHPの %)" : "まいターンの ダメージ (さいだいHPの %)", o, "p", 1, 100);
            if (ty == "stop") BoolF("こうげきされると なおることが ある", o, "wake");
            EditorGUILayout.LabelField("つよさの 変化 (%)  100 = そのまま。120 で 1.2倍、70 で 0.7倍", EditorStyles.boldLabel);
            IntF("こうげき (%)", o, "sm_atk", 0, 500); IntF("ぼうぎょ (%)", o, "sm_def", 0, 500); IntF("すばやさ (%)", o, "sm_spd", 0, 500);
            TextF("かかったときの ことば ({名前} が キャラの 名前に なる)", o, "msg");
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
            if (IL.Count > 0 && L.Count < 8 && GUILayout.Button("＋ ふやす", GUILayout.Width(100))) Do(() => { var q = JV.Obj(); q["id"] = IL[0].Item1; q["n"] = def; L.Add(q); dirty = true; });
            EditorGUILayout.EndHorizontal();
        }
        static readonly (string, string)[] EACT_C = { ("always", "いつでも"), ("hp", "HPが ○% いか"), ("every", "○ターン ごと"), ("turn", "○ターンめ"), ("first", "さいしょの ターン") };
        static readonly (string, string)[] ACH_C = { ("sw", "スイッチが ON"), ("var", "変数が ○ いじょう"), ("kills", "敵を たおした 数"), ("wins", "戦闘に かった 回数"), ("gold", "お金が ○ いじょう"), ("item", "アイテムを てにいれた"), ("lv", "だれかの レベルが ○ いじょう"), ("steps", "あるいた 歩数"), ("book", "モンスターずかんの 数") };
        // 敵の 行動パターン: 上から しらべて、あてはまったら その こうどう
        void EActsField(JV e)
        {
            EditorGUILayout.LabelField("行動パターン (上から じゅんに しらべます。なければ ランダム)", EditorStyles.miniBoldLabel);
            if (!e["acts"].IsArr) e["acts"] = JV.Arr(); var L = e["acts"];
            var SO = new List<(string, string)> { ("atk", "ふつうの こうげき") }; foreach (var s in P["skills"].Items) SO.Add((s["id"].S, s["name"].S));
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
            if (L.Count < 10 && GUILayout.Button("＋ パターンを ふやす", GUILayout.Width(160))) Do(() => { var q = JV.Obj(); q["c"] = "hp"; q["v"] = 50; q["s"] = "atk"; q["p"] = 100; L.Add(q); dirty = true; });
            EditorGUILayout.EndHorizontal();
        }
        void RecipeForm(JV o)
        {
            TextF("名前 (からで できる アイテムの 名前)", o, "name");
            PopupJV("できる アイテム", o, "out", IdList("items")); IntF("できる 数", o, "outN", 1, 99);
            ItemNField("ざいりょう", o, "mats", "こ", 1, 99);
            IntF("かかる お金", o, "gold", 0, 999999);
            EditorGUILayout.HelpBox("イベントの コマンド「合成」で 合成の 画面を ひらきます。", MessageType.None);
        }
        void StanceForm(JV o)
        {
            int tb = TabBar("stances", new[] { "🤺 きほん", "💎 特殊効果" });
            if (tb == 0)
            {
                TextF("名前 (「〇〇の かまえ」の 〇〇)", o, "name"); TextF("せつめい (からで じどう)", o, "desc");
                EditorGUILayout.LabelField("つよさの 補正 (%)  100 = そのまま", EditorStyles.boldLabel);
                IntF("こうげき (%)", o, "s_atk", 10, 500); IntF("ぼうぎょ (%)", o, "s_def", 10, 500); IntF("すばやさ (%)", o, "s_spd", 10, 500);
            }
            if (tb == 1)
            {
                EditorGUILayout.LabelField("かまえている あいだの 特殊効果", EditorStyles.boldLabel); TraitFields(o);
                EditorGUILayout.HelpBox("この 構えが つかえる キャラ・職業は、仲間 / 職業の 設定で えらびます", MessageType.None);
            }
        }
        static readonly (string, string)[] REQ_C = { ("item", "アイテムを あつめて とどける"), ("kill", "モンスターを たおす"), ("sw", "スイッチが ONに なる"), ("none", "イベントで きめる (「クエスト」コマンドの たっせい)") };
        void ReqForm(JV o)
        {
            TextF("依頼の 名前", o, "name"); TextF("せつめい (だれからの おねがい など)", o, "desc");
            PopupJV("たっせいの じょうけん", o, "c", REQ_C.Select(x => ((JV)x.Item1, x.Item2)).ToList());
            string c = o["c"].S;
            if (c == "item") { PopupJV("あつめる アイテム", o, "it", IdList("items")); IntF("いくつ", o, "n", 1, 999); BoolF("ほうこくすると アイテムを わたす (なくなる)", o, "take"); }
            else if (c == "kill")
            {
                PopupJV("たおす モンスター", o, "en", IdList("enemies")); IntF("いくつ", o, "n", 1, 999);
                BoolF("🎯 手配書に する (WANTED の はり紙・うけると その マップに あらわれる)", o, "wanted");
                if (o["wanted"].B)
                {
                    var mo = new List<(JV, string)> { ("", "どこでも (敵が でる マップ)") }; foreach (var mp in P["maps"].Items) mo.Add((mp["id"].S, mp["name"].S)); PopupJV("あらわれる マップ", o, "wmap", mo);
                    IntF("出やすさ (戦闘の なんパーセントが この敵に なるか・からで 25)", o, "wp", 0, 100); BoolF("にげられない", o, "wnoesc"); BoolF("👁 マップに 見える すがたで いる (さわると 戦闘)", o, "wsym");
                }
            }
            else if (c == "sw") SwPopup("スイッチ", o, "sw", "(えらぶ)");
            EditorGUILayout.Space(4); EditorGUILayout.LabelField("ごほうび", EditorStyles.boldLabel);
            IntF("お金", o, "gold", 0, 9999999); IntF("経験値 (仲間 みんなに)", o, "exp", 0, 9999999);
            PopupJV("アイテム", o, "rid", IdList("items", "なし")); if (o["rid"].S != "") IntF("アイテムの 数 (からで 1)", o, "rn", 1, 99);
            SwPopup("ほうこくしたら ONに する スイッチ", o, "rsw", "(なし)");
            BoolF("なんども うけられる", o, "again");
            EditorGUILayout.HelpBox("町に おくには イベントの コマンド「📋 依頼の けいじばん」を つかいます", MessageType.Info);
        }
        void AchForm(JV o)
        {
            TextF("名前", o, "name"); TextF("せつめい", o, "desc");
            PopupJV("たっせいの 条件", o, "c", ACH_C.Select(x => ((JV)x.Item1, x.Item2)).ToList());
            string c = o["c"].S;
            if (c == "sw") SwPopup("スイッチ", o, "n", "(えらぶ)");
            else if (c == "var") { PopupJV("変数", o, "n", VarList()); IntF("この 数 いじょう", o, "v", -999999, 999999); }
            else if (c == "item") PopupJV("アイテム", o, "it", IdList("items"));
            else IntF("この 数 いじょう", o, "v", 0, 9999999);
            BoolF("かくし じっせき (たっせいするまで 名前を かくす)", o, "hide");
            SwPopup("たっせいしたら ONに する スイッチ", o, "rsw", "(なし)");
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
                int ti = q["to"].S == "me" ? 1 : 0, nt = EditorGUILayout.Popup(ti, new[] { "あいてに", "じぶんに" }, GUILayout.Width(80)); if (nt != ti) Set(q, "to", nt == 1 ? "me" : "foe");
                if (GUILayout.Button("✕", GUILayout.Width(24))) Do(() => { L.RemoveAt(ii); dirty = true; });
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.BeginHorizontal(); GUILayout.Space(16);
            if (L.Count < 8 && GUILayout.Button("＋ 効果を ふやす", GUILayout.Width(140))) Do(() => { var q = JV.Obj(); q["k"] = AO[0].v.S; q["p"] = 100; q["to"] = "foe"; L.Add(q); dirty = true; });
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
                if (GUILayout.Button("✕", GUILayout.Width(24)) && EditorUtility.DisplayDialog("RPGアトリエ", $"「{ec["name"].S}」を けしますか？", "けす", "やめる"))
                {
                    var cid = ec["id"].S; Do(() => { P[key].RemoveAt(ii); foreach (var k0 in new[] { "enemies", "items", "skills", "actors", "classes", "sets" }) foreach (var o2 in P[k0].Items) foreach (var r in refs) if (o2[r].S == cid) o2[r] = ""; dirty = true; });
                }
                EditorGUILayout.EndHorizontal();
            }
            if (GUILayout.Button(addL, GUILayout.Width(300))) Do(() => { var q = JV.Obj(); q["id"] = pre + Uid(); q["name"] = "あたらしい なまえ"; P[key].Add(q); dirty = true; });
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
            int stab = TabBar("settings", new[] { "🎮 ゲーム", "⚔ しくみ", "🛡 装備・属性", "🎨 見た目・名前", "🔢 スイッチ・変数" });
            if (stab == 0)
            {
                EditorGUILayout.LabelField("📱 画面の 向き", EditorStyles.boldLabel);
                PopupJV("この 作品の 向き", P, "orient", new List<(JV, string)> { ("", "おまかせ (画面に あわせる)"), ("port", "📱 たて向き"), ("land", "🖥 よこ向き") });
                BoolF("🎮 スマホの 画面に パッドを 出す (オフ = さわって あそぶ)", P, "vpad");
                { bool ct = !P["noCtrl"].B; bool nc = EditorGUILayout.Toggle("🕹 コントローラーで あそべる", ct); if (nc != ct) Do(() => P["noCtrl"] = !nc); }
                if (P["vpad"].B) { int pt = P["padType"].S == "dpad" ? 1 : 0; int np = EditorGUILayout.Popup("🎮 パッドの しゅるい", pt, new[] { "どこでも スティック (さわった ところに 出る)", "十字キーと A・B" }); if (np != pt) Do(() => { if (np == 1) P["padType"] = "dpad"; else P.Remove("padType"); }); }
                if (P["vpad"].B && P["padType"].S != "dpad") { if (!P.Has("stickBtn") && P["stickA"].B) Do(() => { P["stickBtn"] = "a"; P.Remove("stickA"); }); PopupJV("🅰 スティックの ときの ボタン", P, "stickBtn", new List<(JV, string)> { ("", "なし (さわって けってい)"), ("a", "A だけ"), ("ab", "A と B") }); }
                PopupJV("🎮 パッド・スティックの 大きさ (スマホ)", P, "padS", new List<(JV, string)> { ("", "ふつう"), ("s", "小さめ"), ("l", "大きめ") });
                if (P["vpad"].B && (P["padType"].S == "dpad" || P["stickBtn"].B)) PopupJV("🅰 ボタンの 大きさ", P, "btnS", new List<(JV, string)> { ("", "パッドと おなじ"), ("s", "小さめ"), ("m", "ふつう"), ("l", "大きめ"), ("xl", "とても 大きい") });
                AppIconGUI();
                { int pa = P.Has("padA") && !P["padA"].IsNull ? P["padA"].I : 55; int na = EditorGUILayout.IntSlider("🎮 パッドの こさ (%)", pa, 15, 100); if (na != pa) Do(() => P["padA"] = na); }
                EditorGUILayout.LabelField("タイトル画面", EditorStyles.boldLabel);
                var t = P["title"];
                TextF("ゲームの 名前", t, "name"); TextF("サブタイトル", t, "sub");
                BgmField("タイトルの 曲", t, "bgm", Pairs(L("bgms")));
                string bg0 = t["bg"].S; BbgField("背景", t, "bg", Pairs(L("bbgs")));
                // 背景を えらびなおしたら、タイトルの 絵 (写真) は はずす (絵が あると 背景が かくれるので)
                if (t["bg"].S != bg0 && t["img"].S != "") Set(t, "img", "");
                ImageField("タイトルの 絵 (あると 背景より こちらが 出る)", t, "img", "t");
                // 戦闘の 曲: マップの 設定や イベントで きめた 曲が あれば そちらが さき (engine.js と おなじ)
                EditorGUILayout.LabelField("🎵 戦闘の 曲", EditorStyles.boldLabel);
                { var bo = new List<(JV, string)> { ("", "たたかい (はじめの 曲)") }; bo.AddRange(Pairs(L("bgms"))); BgmField("ふつうの 戦闘", P, "bbgm", bo, "battle"); }
                { var bo = new List<(JV, string)> { ("", "ボス (はじめの 曲)") }; bo.AddRange(Pairs(L("bgms"))); BgmField("ボス戦", P, "bossBgm", bo, "boss"); }
                EditorGUILayout.HelpBox("マップの 設定で 戦闘の BGM を きめた マップでは、そちらが ながれます。", MessageType.None);
                TextF("ファイルの 名前 (一覧用)", P, "name");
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
                PopupJV("戦闘の 見え方", P, "bview", new List<(JV v, string n)> { ((JV)"", "正面 (敵だけ 見える)"), ((JV)"side", "サイドビュー (仲間が 右に ならび、時間ゲージで 行動)") });
            }
            if (stab == 1)
            {
                EditorGUILayout.LabelField("ゲームの しくみ (スキルポイント・ワープ・セーブ・戦闘)", EditorStyles.boldLabel);
                IntF("レベルが 1 あがるごとに もらえる スキルポイント", P, "spLv", 0, 99); BoolF("メニューの「きろく」から ワープできる", P, "warpMenu"); BoolF("🧭 ミニマップを 右上に 出す", P, "mini");
                FormulaField("ふつうの こうげきの ダメージ 計算式 (みかたも てきも)", P, "atkF");
            }
            if (stab == 2)
            {
                EditorGUILayout.LabelField("装備 (みんな 共通。キャラごとに かえるのは「仲間」で)", EditorStyles.boldLabel);
                if (!P["etypes"].IsArr || P["etypes"].Count == 0) { var ea = JV.Arr(); foreach (var et0 in GameData.ETYPES_DEF) { var q = JV.Obj(); q["id"] = et0.id; q["name"] = et0.name; ea.Add(q); } P["etypes"] = ea; dirty = true; }
                EditorGUILayout.LabelField("装備の しゅるい (ぶき = こうげき、よろい = ぼうぎょ、ほかは えらんだ つよさが のびる)", EditorStyles.wordWrappedMiniLabel);
                for (int i = 0; i < P["etypes"].Count; i++)
                {
                    var et1 = P["etypes"][i]; int ii = i; bool def = et1["id"].S == "weapon" || et1["id"].S == "armor" || et1["id"].S == "acc";
                    EditorGUILayout.BeginHorizontal(); var nn = EditorGUILayout.TextField(et1["name"].S, GUILayout.MaxWidth(300)); if (nn != et1["name"].S) Set(et1, "name", nn);
                    GUI.enabled = !def; if (GUILayout.Button("✕", GUILayout.Width(24)) && EditorUtility.DisplayDialog("RPGアトリエ", "この 装備の しゅるいを けしますか？ (この しゅるいの アイテムは「だいじなもの」に なります)", "けす", "やめる")) { var id = et1["id"].S; Do(() => { foreach (var it in P["items"].Items) if (it["kind"].S == id) it["kind"] = "key"; P["etypes"].RemoveAt(ii); dirty = true; }); }
                    GUI.enabled = true; EditorGUILayout.EndHorizontal();
                }
                if (GUILayout.Button("＋ 装備の しゅるいを ふやす (れい: たて・かぶと)", GUILayout.Width(300))) Do(() => { var q = JV.Obj(); q["id"] = "et" + Uid(); q["name"] = "あたらしい しゅるい"; P["etypes"].Add(q); dirty = true; });
                EditorGUILayout.LabelField("装備の カテゴリ (女性用・剣士用 など。キャラに つけて、装備で えらぶ)", EditorStyles.miniBoldLabel);
                if (!P["ecats"].IsArr) P["ecats"] = JV.Arr();
                for (int i = 0; i < P["ecats"].Count; i++)
                {
                    var ec = P["ecats"][i]; int ii = i; EditorGUILayout.BeginHorizontal(); var nn2 = EditorGUILayout.TextField(ec["name"].S, GUILayout.MaxWidth(300)); if (nn2 != ec["name"].S) Set(ec, "name", nn2);
                    if (GUILayout.Button("✕", GUILayout.Width(24)) && EditorUtility.DisplayDialog("RPGアトリエ", $"カテゴリ「{ec["name"].S}」を けしますか？", "けす", "やめる")) { var cid = ec["id"].S; Do(() => { P["ecats"].RemoveAt(ii); foreach (var o2 in P["actors"].Items.Concat(P["items"].Items)) foreach (var k2 in new[] { "cats", "ecat" }) if (o2[k2].IsArr) o2[k2] = JV.Arr(o2[k2].Items.Where(x => x.S != cid)); dirty = true; }); }
                    EditorGUILayout.EndHorizontal();
                }
                if (GUILayout.Button("＋ カテゴリを つくる (れい: 女性・剣士)", GUILayout.Width(300))) Do(() => { var q = JV.Obj(); q["id"] = "ec" + Uid(); q["name"] = "あたらしい カテゴリ"; P["ecats"].Add(q); dirty = true; });
                NameListF("敵の 種族 (ドラゴン・アンデッド など)。装備や わざの「とっこう」で その 種族に つよく できます", "races", "rc", "＋ 種族を つくる", new[] { "race", "slay" });
                NameListF("ぶきの しゅるい (剣・弓・つえ など)。装備に つけて、わざの「この ぶきの ときだけ」に つかいます", "wtypes", "wt", "＋ ぶきの しゅるいを つくる", new[] { "wtype" });
                NameListF("じぶんで つくる 属性 (ほのお・こおり・いなずま の ほかに)", "els", "el", "＋ 属性を つくる", new[] { "el", "weak", "res", "nul", "elw", "elr" });
                EditorGUILayout.LabelField("共通の 装備の 欄 (ならび・数)", EditorStyles.miniBoldLabel);
                SlotsField(P, "slots");
                if (GUILayout.Button("＋ 盾・頭・体・足の 欄を まとめて たす", GUILayout.Width(300))) Do(() =>
                {
                    if (!P["slots"].IsArr || P["slots"].Count == 0) { var arr = JV.Arr(); foreach (var s0 in GameData.Slots(P, null)) { var q = JV.Obj(); q["n"] = s0.n; q["t"] = s0.t; arr.Add(q); } P["slots"] = arr; }
                    foreach (var (n, t) in new[] { ("盾", "shield"), ("頭", "head"), ("体", "armor"), ("足", "foot") })
                        if (!P["slots"].Items.Any(s0 => s0["t"].S == t) && GameData.ETypes(P).Any(e => e.id == t)) { int i = P["slots"].Items.FindIndex(s0 => s0["t"].S == "acc"); var q = JV.Obj(); q["n"] = n; q["t"] = t; P["slots"].Insert(i < 0 ? P["slots"].Count : i, q); }
                    dirty = true;
                });
            }
            if (stab == 3)
            {
                EditorGUILayout.LabelField("まどの デザイン (戦闘・メニュー・会話)", EditorStyles.miniBoldLabel);
                PopupJV("まどの 色", P, "winTheme", new List<(JV, string)> { ("", "こい青 (いつもの)"), ("black", "くろ"), ("wood", "木"), ("pink", "ピンク"), ("green", "みどり"), ("sky", "そら色"), ("gold", "金の ふち") });
                IntF("まどの こさ (%)  0で いつもの", P, "winA", 0, 100); BoolF("まどの かどを 四角に する", P, "winSq"); BoolF("💾 マップを いどうしたら オートセーブ", P, "autoSave"); BoolF("⏩ 早送り (C キー・R ボタン) を つかわない", P, "noFast"); BoolF("🏆 勝ったときの リザルト画面を つかわない (メッセージで 出す)", P, "noResult");
                EditorGUILayout.LabelField("ステータスの 名前 (からで いつもの 名前)", EditorStyles.miniBoldLabel);
                if (!P["terms"].IsObj) P["terms"] = JV.Obj();
                foreach (var (tk, tn) in new[] { ("hp", "HP"), ("mp", "MP"), ("atk", "こうげき"), ("def", "ぼうぎょ"), ("spd", "すばやさ"), ("mat", "魔力"), ("mdf", "魔力防御"), ("lv", "レベル"), ("exp", "けいけんち"), ("gold", "お金の 単位 (G)") }) TextF(tn, P["terms"], tk);
                EditorGUILayout.LabelField("コマンドの 名前 (からで いつもの 名前)", EditorStyles.miniBoldLabel);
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
            var q = EditorGUILayout.TextField("🔍 さがす", svQ[ki]); if (q != svQ[ki]) { svQ[ki] = q; svPage[ki] = 0; }
            int f = EditorGUILayout.Popup(svFilt[ki], new[] { "ぜんぶ", "名前が ある", "つかっている" }, GUILayout.Width(110)); if (f != svFilt[ki]) { svFilt[ki] = f; svPage[ki] = 0; }
            EditorGUILayout.EndHorizontal();
            string ql = svQ[ki].Trim().ToLowerInvariant();
            var ids = Enumerable.Range(1, all).Where(i => (svFilt[ki] == 0 || (svFilt[ki] == 1 ? names[i.ToString()].S != "" : used.Contains(i))) && (ql == "" || i.ToString() == ql || names[i.ToString()].S.ToLowerInvariant().Contains(ql))).ToList();
            const int PS = 20; int pages = Mathf.Max(1, (ids.Count + PS - 1) / PS); svPage[ki] = Mathf.Clamp(svPage[ki], 0, pages - 1);
            foreach (var i in ids.Skip(svPage[ki] * PS).Take(PS)) { var k = i.ToString(); string cur = names[k].S, nv = EditorGUILayout.TextField(used.Contains(i) ? $"● {i}" : $"{i}", cur, GUILayout.MaxWidth(420)); if (nv != cur) { if (nv == "") names.Remove(k); else Set(names, k, nv); dirty = true; } }
            if (ids.Count == 0) EditorGUILayout.HelpBox("あてはまる ものが ありません", MessageType.None);
            EditorGUILayout.BeginHorizontal();
            if (pages > 1)
            {
                GUI.enabled = svPage[ki] > 0; if (GUILayout.Button("◀", GUILayout.Width(28))) svPage[ki]--; GUI.enabled = true;
                var labs = Enumerable.Range(0, pages).Select(p => $"{ids[p * PS]} 〜 {ids[Mathf.Min(ids.Count, p * PS + PS) - 1]}").ToArray(); svPage[ki] = EditorGUILayout.Popup(svPage[ki], labs, GUILayout.Width(120));
                GUI.enabled = svPage[ki] < pages - 1; if (GUILayout.Button("▶", GUILayout.Width(28))) svPage[ki]++; GUI.enabled = true;
            }
            GUILayout.FlexibleSpace();
            if (GUILayout.Button($"＋ 10こ ふやす (いま {all}こ)", GUILayout.Width(180))) { int nn = System.Math.Min(500, all + 10); Do(() => { P[sw ? "swN" : "varN"] = nn; svFilt[ki] = 0; svQ[ki] = ""; svPage[ki] = (nn - 1) / PS; dirty = true; }); }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.LabelField("● = イベントで つかっています", EditorStyles.miniLabel);
        }
    }
}
