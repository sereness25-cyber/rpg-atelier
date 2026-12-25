// RPGアトリエ for Unity — Unity の中で ゲームを作る エディタ
// メニュー「RPGアトリエ → エディタを ひらく」
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

namespace RPGAtelier.Tools
{
    public partial class AtelierWindow : EditorWindow
    {
        [MenuItem("RPGアトリエ/エディタを ひらく %#r")]
        public static void Open()
        {
            var w = GetWindow<AtelierWindow>();
            w.titleContent = new GUIContent("RPGアトリエ"); w.minSize = new Vector2(980, 600); w.Show();
        }
        [MenuItem("RPGアトリエ/ゲームの フォルダを ひらく")]
        static void OpenFolder() { Directory.CreateDirectory(GameData.GamesRoot); EditorUtility.RevealInFinder(GameData.GamesRoot); }

        // ---------- イラストのキャラ (はじめに 1回 ダウンロード) ----------
        const string CHARS_URL = "https://sereness25-cyber.github.io/rpg-atelier/chars/";
        [MenuItem("RPGアトリエ/イラストのキャラを ダウンロード")]
        static void DownloadCharsMenu() => DownloadChars(true);
        // 絵が 新しく なったとき (charsVer が かわったとき) は charsUpd の 絵も ダウンロードしなおす
        static string CharsVerFile => Path.Combine(GameData.CharsRoot, "chars_ver.txt");
        static bool CharsOld => (File.Exists(CharsVerFile) ? File.ReadAllText(CharsVerFile).Trim() : "") != L("charsVer").S;
        static List<string> NeedChars(bool all)
        {
            var upd = CharsOld ? new HashSet<string>(L("charsUpd").Items.Select(x => x.S)) : new HashSet<string>();
            return L("pcFiles").Items.Select(x => x.S).Where(f => all || upd.Contains(f) || !File.Exists(Path.Combine(GameData.CharsRoot, f + ".png"))).ToList();
        }
        static int MissingChars() => NeedChars(false).Count;
        static void DownloadChars(bool all)
        {
            Directory.CreateDirectory(GameData.CharsRoot);
            var need = NeedChars(all);
            int ok = 0;
            try
            {
                for (int i = 0; i < need.Count; i++)
                {
                    if (EditorUtility.DisplayCancelableProgressBar("RPGアトリエ", $"イラストのキャラを ダウンロードちゅう… ({i + 1}/{need.Count})", i / (float)need.Count)) break;
                    using (var req = UnityWebRequest.Get(CHARS_URL + need[i] + ".png"))
                    {
                        var op = req.SendWebRequest(); while (!op.isDone) System.Threading.Thread.Sleep(5);
                        if (req.result == UnityWebRequest.Result.Success) { File.WriteAllBytes(Path.Combine(GameData.CharsRoot, need[i] + ".png"), req.downloadHandler.data); ok++; }
                    }
                }
            }
            finally { EditorUtility.ClearProgressBar(); }
            if (ok == need.Count) File.WriteAllText(CharsVerFile, L("charsVer").S);
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("RPGアトリエ", ok == need.Count ? "ダウンロードできました！" : $"{ok}/{need.Count} こ ダウンロードできました。インターネットを たしかめて、メニュー「RPGアトリエ → イラストのキャラを ダウンロード」で もういちど。", "OK");
        }
        void AskChars()
        {
            if (SessionState.GetBool("RPGAtelier.askedChars", false)) return;
            SessionState.SetBool("RPGAtelier.askedChars", true);
            int miss = MissingChars(); if (miss == 0) return;
            if (EditorUtility.DisplayDialog("RPGアトリエ", (CharsOld && Directory.Exists(GameData.CharsRoot) && Directory.GetFiles(GameData.CharsRoot, "*.png").Length > 0 ? $"イラストのキャラの 新しい絵 ({miss}まい) が あります。\nいま ダウンロードしますか？" : $"イラストのキャラ ({miss}まい・やく18MB) が まだ ありません。\nいま ダウンロードしますか？ (はじめに 1回だけ)"), "ダウンロード", "あとで")) DownloadChars(false);
        }

        // ---------- 定義 (Webアプリと おなじ) ----------
        static JV defs;
        static JV Defs
        {
            get
            {
                if (defs != null) return defs;
                var g = AssetDatabase.FindAssets("atelier_defs");
                var path = g.Length > 0 ? AssetDatabase.GUIDToAssetPath(g[0]) : "Assets/RPGAtelier/Editor/atelier_defs.json";
                defs = JV.Parse(File.ReadAllText(path)); return defs;
            }
        }
        static JV L(string k) => Defs["lists"][k];

        // ---------- 状態 ----------
        List<string> games = new List<string>(); string[] titles = new string[0];
        int gi = -1;
        GameData G; JV P;
        bool dirty;
        int tab;
        static readonly string[] TABS = { "🗺 マップ と イベント", "📦 データ", "⚙️ コモンイベント", "🔧 ゲームの設定" };
        readonly List<Action> pending = new List<Action>();
        Vector2 sc0, sc1, sc2, sc3;

        void OnEnable() { RefreshGames(); if (games.Count > 0 && G == null) LoadGame(0); EditorApplication.delayCall += AskChars; }
        void OnDisable() { if (editWin != null) { editWin.ev = null; editWin.Close(); } if (dirty && P != null && EditorUtility.DisplayDialog("RPGアトリエ", "保存していない変更があります。保存しますか？", "保存する", "保存しない")) Save(); }

        void RefreshGames() { games = GameData.FindGames(); titles = games.Select(GameData.PeekTitle).ToArray(); }
        void LoadGame(int i)
        {
            if (i < 0 || i >= games.Count) return;
            try { if (editWin != null) { editWin.ev = null; editWin.Close(); } G = GameData.Load(games[i]); P = G.P; gi = i; dirty = false; mi = 0; selEv = null; selCmd = null; undo.Clear(); Fix(); gSig = null; GuideWatch(); Backup("open"); }
            catch (Exception e) { Debug.LogException(e); EditorUtility.DisplayDialog("RPGアトリエ", "読みこめませんでした:\n" + e.Message, "OK"); }
        }
        // たりない項目を 足しておく
        void Fix()
        {
            foreach (var k in new[] { "maps", "actors", "enemies", "items", "skills", "commons", "party", "classes", "sets", "ails", "recipes", "achs", "reqs", "stances", "races", "els", "ecats", "wtypes" }) if (!P[k].IsArr) P[k] = JV.Arr(); GameData.FixEtypes(P);
            foreach (var k in new[] { "images", "swNames", "varNames", "title", "start" }) if (!P[k].IsObj) P[k] = JV.Obj();
            if (P["maps"].Count == 0) P["maps"].Add(NewMap("マップ1", 20, 15, 1));
            foreach (var m in P["maps"].Items) { if (!m["enc"].IsObj) { m["enc"] = JV.Obj(); m["enc"]["rate"] = 0; m["enc"]["list"] = JV.Arr(); } if (!m["events"].IsArr) m["events"] = JV.Arr(); }
        }
        void Save()
        {
            if (P == null) return;
            P["updated"] = (double)DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            File.WriteAllText(Path.Combine(G.dir, "game.json"), P.ToJson());
            Backup("auto"); GuideWatch();
            dirty = false; ShowNotification(new GUIContent("保存しました"));
        }
        void Do(Action a) { pending.Add(a); Repaint(); if (editWin != null) editWin.Repaint(); }
        void Flush()
        {
            if (pending.Count == 0) return;
            var p = pending.ToList(); pending.Clear(); foreach (var a in p) a(); dirty = true; Repaint(); if (editWin != null) editWin.Repaint();
        }
        void Set(JV o, string k, JV v) => Do(() => { o[k] = v; dirty = true; });

        static string Uid() { const string c = "abcdefghijklmnopqrstuvwxyz0123456789"; var r = new System.Random(); return new string(Enumerable.Range(0, 7).Select(_ => c[r.Next(c.Length)]).ToArray()); }
        static JV NewMap(string name, int w, int h, int fill)
        {
            var m = JV.Obj(); m["id"] = Uid(); m["name"] = name; m["w"] = w; m["h"] = h; m["bgm"] = "field"; m["bbg"] = "field";
            m["L0"] = JV.Arr(Enumerable.Repeat(0, w * h).Select(_ => (JV)fill)); m["L1"] = JV.Arr(Enumerable.Repeat(0, w * h).Select(_ => (JV)0));
            m["events"] = JV.Arr(); m["enc"] = JV.Obj(); m["enc"]["rate"] = 0; m["enc"]["list"] = JV.Arr(); return m;
        }

        // ---------- 画面 ----------
        void OnGUI()
        {
            Toolbar();
            GuideFirst(); GuidePanel();
            if (P == null)
            {
                EditorGUILayout.HelpBox("ゲームが ありません。\nRPGアトリエ (Webアプリ) で「Unity用に書き出す」をして、zip の中のフォルダを Assets/StreamingAssets/Games/ に入れてください。\nまたは 上の「Webの .rpg.json を読みこむ」も使えます。", MessageType.Info);
            }
            else
            {
                tab = GUILayout.Toolbar(tab, TABS, GUILayout.Height(24));
                switch (tab)
                {
                    case 0: MapTab(); break;
                    case 1: DataTab(); break;
                    case 2: CommonTab(); break;
                    case 3: SettingsTab(); break;
                }
            }
            Flush();
            var e = Event.current;
            if (e.type == EventType.KeyDown && (e.control || e.command) && e.keyCode == KeyCode.S) { Save(); e.Use(); }
        }

        void Toolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            int ni = EditorGUILayout.Popup(gi, titles, EditorStyles.toolbarPopup, GUILayout.Width(220));
            if (ni != gi) Do(() => { if (!dirty || EditorUtility.DisplayDialog("RPGアトリエ", "保存していない変更があります。すてて べつのゲームを ひらきますか？", "ひらく", "やめる")) LoadGame(ni); });
            if (GUILayout.Button("↻", EditorStyles.toolbarButton, GUILayout.Width(24))) Do(RefreshGames);
            GUI.enabled = P != null;
            if (GUILayout.Button(dirty ? "💾 保存 *" : "💾 保存", EditorStyles.toolbarButton, GUILayout.Width(70))) Do(Save);
            if (GUILayout.Button("▶ テストプレイ", EditorStyles.toolbarButton, GUILayout.Width(100))) Do(() => TestPlay(null, 0, 0));
            bool canRes = P != null && PlayerPrefs.GetString("RPGAtelier.resume", "").StartsWith(G.dir + "\n");
            using (new EditorGUI.DisabledScope(!canRes)) if (GUILayout.Button(new GUIContent("⏯ つづきから", "さいごに テストを とめた 場所・じょうたいから"), EditorStyles.toolbarButton, GUILayout.Width(90))) Do(() => TestPlayAt("resume"));
            GUI.enabled = true;
            GUILayout.FlexibleSpace();
            if (P != null) showGuide = GUILayout.Toggle(showGuide, new GUIContent("❓ ガイド", "はじめてガイド・チェックリスト"), EditorStyles.toolbarButton, GUILayout.Width(70));
            if (GUILayout.Button("ゲーム ▾", EditorStyles.toolbarDropDown, GUILayout.Width(80)))
            {
                var m = new GenericMenu();
                if (P != null) { m.AddItem(new GUIContent("新しいゲームを作る"), false, () => Do(NewGame)); m.AddItem(new GUIContent("このゲームを コピー"), false, () => Do(DupGame)); m.AddSeparator(""); }
                m.AddItem(new GUIContent("Webの .rpg.json を読みこむ…"), false, () => Do(ImportWeb));
                if (P != null) m.AddItem(new GUIContent("Webアプリ用に書き出す (.rpg.json)…"), false, () => Do(ExportWeb));
                m.AddSeparator("");
                if (P != null) BackupMenu(m);
                m.AddItem(new GUIContent("ゲームの フォルダを ひらく"), false, () => EditorUtility.RevealInFinder(G != null ? Path.Combine(G.dir, "game.json") : GameData.GamesRoot));
                m.ShowAsContext();
            }
            EditorGUILayout.EndHorizontal();
        }

        void TestPlay(string map, int x, int y)
        {
            if (P == null) return;
            if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("RPGアトリエ", "いま 動いています。▶ を押して とめてから もういちど。", "OK"); return; }
            Save();
            TestPlayAt(map != null ? $"{map},{x},{y}" : "");
        }
        void TestPlayAt(string at)
        {
            if (P == null) return;
            GMark("test");
            if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("RPGアトリエ", "いま 動いています。▶ を押して とめてから もういちど。", "OK"); return; }
            Save();
            PlayerPrefs.SetString("RPGAtelier.play", G.dir); PlayerPrefs.SetString("RPGAtelier.at", at); PlayerPrefs.Save();
            EditorApplication.isPlaying = true;
            EditorApplication.ExecuteMenuItem("Window/General/Game");
        }

        // ---------- ゲームを ふやす・やりとり ----------
        static void CopyDir(string src, string dst, bool skipJson)
        {
            Directory.CreateDirectory(dst);
            foreach (var f in Directory.GetFiles(src)) { if (skipJson && Path.GetFileName(f) == "game.json") continue; if (f.EndsWith(".meta")) continue; File.Copy(f, Path.Combine(dst, Path.GetFileName(f)), true); }
            foreach (var d in Directory.GetDirectories(src)) CopyDir(d, Path.Combine(dst, Path.GetFileName(d)), false);
        }
        string NewFolder(out string id) { id = Uid(); return Path.Combine(GameData.GamesRoot, "rpg_" + id); }
        void Finish(string dir, JV q)
        {
            File.WriteAllText(Path.Combine(dir, "game.json"), q.ToJson()); AssetDatabase.Refresh(); RefreshGames();
            LoadGame(games.IndexOf(games.FirstOrDefault(g => Path.GetFullPath(g) == Path.GetFullPath(dir))));
        }
        void NewGame()
        {
            if (dirty) Save();
            var dir = NewFolder(out var id); CopyDir(G.dir, dir, true);
            var q = P.Clone(); q["id"] = id; q["name"] = "あたらしいゲーム"; q["title"]["name"] = "あたらしいゲーム"; q["title"]["sub"] = "";
            var m = NewMap("はじまりの村", 20, 15, 1); q["maps"] = JV.Arr(new[] { m });
            q["start"] = JV.Obj(); q["start"]["map"] = m["id"]; q["start"]["x"] = 10; q["start"]["y"] = 7;
            q["commons"] = JV.Arr(); q["swNames"] = JV.Obj(); q["varNames"] = JV.Obj();
            Finish(dir, q);
        }
        void DupGame()
        {
            if (dirty) Save();
            var dir = NewFolder(out var id); CopyDir(G.dir, dir, true);
            var q = P.Clone(); q["id"] = id; q["name"] = P["name"].S + " のコピー"; Finish(dir, q);
        }
        void ExportWeb()
        {
            GMark("export");
            if (dirty) Save();
            var path = EditorUtility.SaveFilePanel("Webアプリ用に書き出す", "", P["name"].Or("game") + ".rpg.json", "json"); if (string.IsNullOrEmpty(path)) return;
            var q = P.Clone(); q.Remove("_tiles"); q.Remove("_export"); var im = JV.Obj();
            foreach (var kv in P["images"].Pairs) { var f = Path.Combine(G.dir, "images", kv.Value.S + ".png"); if (File.Exists(f)) im[kv.Key] = "data:image/png;base64," + Convert.ToBase64String(File.ReadAllBytes(f)); }
            q["images"] = im; File.WriteAllText(path, q.ToJson()); EditorUtility.RevealInFinder(path);
        }
        // Webアプリの ゲーム (.rpg.json) を 読みこむ。おなじ ゲームが あれば 上書きして 更新できる
        void ImportWeb()
        {
            var path = EditorUtility.OpenFilePanel("Webの .rpg.json を読みこむ", "", "json"); if (string.IsNullOrEmpty(path)) return;
            var tmpl = G != null ? G.dir : games.FirstOrDefault();
            if (tmpl == null) { EditorUtility.DisplayDialog("RPGアトリエ", "さきに おためしゲーム (rpg_sample) を Games フォルダに 入れてください。タイルの絵を そこから使います。", "OK"); return; }
            JV q; try { q = JV.Parse(File.ReadAllText(path)); } catch (Exception e) { EditorUtility.DisplayDialog("RPGアトリエ", "読みこめませんでした: " + e.Message, "OK"); return; }
            if (!q["maps"].IsArr) { EditorUtility.DisplayDialog("RPGアトリエ", "RPGアトリエの ゲームファイルでは ないようです。", "OK"); return; }
            string id = q["id"].S, dir = null;
            // おなじ id の ゲームを さがす
            var same = id == "" ? null : games.FirstOrDefault(g => { try { return JV.Parse(File.ReadAllText(Path.Combine(g, "game.json")))["id"].S == id; } catch { return false; } });
            if (same != null)
            {
                int a = EditorUtility.DisplayDialogComplex("RPGアトリエ", $"「{GameData.PeekTitle(same)}」と おなじ ゲームです。\nUnity の 中身を このファイルで 上書きして 更新しますか？\n(Unity で 変えたところは きえます)", "上書きして 更新", "やめる", "べつの ゲームとして 追加");
                if (a == 1) return;
                if (a == 0) { dir = same; if (G != null && Path.GetFullPath(G.dir) == Path.GetFullPath(same)) dirty = false; }
            }
            if (dir == null) { if (same != null || id == "" || Directory.Exists(Path.Combine(GameData.GamesRoot, "rpg_" + GameData.Safe(id)))) id = Uid(); dir = Path.Combine(GameData.GamesRoot, "rpg_" + GameData.Safe(id)); }
            Directory.CreateDirectory(dir);
            if (Path.GetFullPath(dir) != Path.GetFullPath(tmpl))
            {
                File.Copy(Path.Combine(tmpl, "tiles.png"), Path.Combine(dir, "tiles.png"), true);
                if (Directory.Exists(Path.Combine(tmpl, "sprites"))) CopyDir(Path.Combine(tmpl, "sprites"), Path.Combine(dir, "sprites"), false);
            }
            Directory.CreateDirectory(Path.Combine(dir, "images")); var im = JV.Obj();
            foreach (var kv in q["images"].Pairs)
            {
                var s = kv.Value.S; int c = s.IndexOf(','); if (c < 0) continue;
                try
                {
                    var bytes = Convert.FromBase64String(s.Substring(c + 1)); var key = GameData.Safe(kv.Key);
                    if (!s.StartsWith("data:image/png")) { var t = new Texture2D(2, 2); t.LoadImage(bytes); bytes = t.EncodeToPNG(); DestroyImmediate(t); }
                    File.WriteAllBytes(Path.Combine(dir, "images", key + ".png"), bytes); im[kv.Key] = key;
                }
                catch { }
            }
            var tiles = JV.Parse(File.ReadAllText(Path.Combine(tmpl, "game.json")))["_tiles"];
            q["images"] = im; q.Remove("pcData"); q["_tiles"] = tiles; q["id"] = id;
            Finish(dir, q);
            ShowNotification(new GUIContent(same != null && Path.GetFullPath(dir) == Path.GetFullPath(same) ? "上書きして 更新しました" : "追加しました"));
        }

        // 画像を ゲームに 追加 (prefix: f=顔 p=ピクチャ t=タイトル e=敵 s=歩くすがた) — Webアプリと おなじ 加工をする
        string AddImage(string prefix)
        {
            var path = EditorUtility.OpenFilePanel("画像を えらぶ", "", "png,jpg,jpeg"); if (string.IsNullOrEmpty(path)) return null;
            var src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!src.LoadImage(File.ReadAllBytes(path))) { EditorUtility.DisplayDialog("RPGアトリエ", "画像を よめませんでした", "OK"); return null; }
            Texture2D t;
            switch (prefix)
            {
                case "f": t = ImageTools.Face(src); break;
                case "t": t = ImageTools.Pixelize(src, 176, false); break;
                case "e":
                    {
                        int how = EditorUtility.DisplayDialogComplex("RPGアトリエ", "敵の絵を どう つかいますか？", "イラストのまま", "やめる", "ドット絵にする"); if (how == 1) return null;
                        bool cut = EditorUtility.DisplayDialog("RPGアトリエ", "背景を じどうで けしますか？", "けす", "そのまま");
                        t = how == 0 ? ImageTools.Illust(src, cut) : ImageTools.Pixelize(src, 32, cut); break;
                    }
                case "s": t = ImageTools.Pixelize(src, 16, EditorUtility.DisplayDialog("RPGアトリエ", "背景を じどうで けしますか？", "けす", "そのまま")); break;
                default: t = ImageTools.Picture(src); break;
            }
            var key = prefix + Uid(); Directory.CreateDirectory(Path.Combine(G.dir, "images"));
            var f = Path.Combine(G.dir, "images", key + ".png"); File.WriteAllBytes(f, t.EncodeToPNG());
            if (t != src) DestroyImmediate(src);
            P["images"][key] = key; G.images[key] = GameData.Tex(f, prefix == "f" || prefix == "p" || (prefix == "e" && t.width > 64) ? FilterMode.Bilinear : FilterMode.Point); dirty = true; return key;
        }
    }
}
