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
        static int MissingChars() => L("pcFiles").Items.Count(f => !File.Exists(Path.Combine(GameData.CharsRoot, f.S + ".png")));
        static void DownloadChars(bool all)
        {
            Directory.CreateDirectory(GameData.CharsRoot);
            var need = L("pcFiles").Items.Select(x => x.S).Where(f => all || !File.Exists(Path.Combine(GameData.CharsRoot, f + ".png"))).ToList();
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
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("RPGアトリエ", ok == need.Count ? "ダウンロードできました！" : $"{ok}/{need.Count} こ ダウンロードできました。インターネットを たしかめて、メニュー「RPGアトリエ → イラストのキャラを ダウンロード」で もういちど。", "OK");
        }
        void AskChars()
        {
            if (SessionState.GetBool("RPGAtelier.askedChars", false)) return;
            SessionState.SetBool("RPGAtelier.askedChars", true);
            int miss = MissingChars(); if (miss == 0) return;
            if (EditorUtility.DisplayDialog("RPGアトリエ", $"イラストのキャラ ({miss}まい・やく18MB) が まだ ありません。\nいま ダウンロードしますか？ (はじめに 1回だけ)", "ダウンロード", "あとで")) DownloadChars(false);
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
        void OnDisable() { if (dirty && P != null && EditorUtility.DisplayDialog("RPGアトリエ", "保存していない変更があります。保存しますか？", "保存する", "保存しない")) Save(); }

        void RefreshGames() { games = GameData.FindGames(); titles = games.Select(GameData.PeekTitle).ToArray(); }
        void LoadGame(int i)
        {
            if (i < 0 || i >= games.Count) return;
            try { G = GameData.Load(games[i]); P = G.P; gi = i; dirty = false; mi = 0; selEv = null; selCmd = null; undo.Clear(); Fix(); }
            catch (Exception e) { Debug.LogException(e); EditorUtility.DisplayDialog("RPGアトリエ", "読みこめませんでした:\n" + e.Message, "OK"); }
        }
        // たりない項目を 足しておく
        void Fix()
        {
            foreach (var k in new[] { "maps", "actors", "enemies", "items", "skills", "commons", "party" }) if (!P[k].IsArr) P[k] = JV.Arr();
            foreach (var k in new[] { "images", "swNames", "varNames", "title", "start" }) if (!P[k].IsObj) P[k] = JV.Obj();
            if (P["maps"].Count == 0) P["maps"].Add(NewMap("マップ1", 20, 15, 1));
            foreach (var m in P["maps"].Items) { if (!m["enc"].IsObj) { m["enc"] = JV.Obj(); m["enc"]["rate"] = 0; m["enc"]["list"] = JV.Arr(); } if (!m["events"].IsArr) m["events"] = JV.Arr(); }
        }
        void Save()
        {
            if (P == null) return;
            P["updated"] = (double)DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            File.WriteAllText(Path.Combine(G.dir, "game.json"), P.ToJson());
            dirty = false; ShowNotification(new GUIContent("保存しました"));
        }
        void Do(Action a) => pending.Add(a);
        void Set(JV o, string k, JV v) => pending.Add(() => { o[k] = v; dirty = true; });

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
            if (pending.Count > 0) { var p = pending.ToList(); pending.Clear(); foreach (var a in p) a(); dirty = true; Repaint(); }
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
            GUI.enabled = true;
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("ゲーム ▾", EditorStyles.toolbarDropDown, GUILayout.Width(80)))
            {
                var m = new GenericMenu();
                if (P != null) { m.AddItem(new GUIContent("新しいゲームを作る"), false, () => Do(NewGame)); m.AddItem(new GUIContent("このゲームを コピー"), false, () => Do(DupGame)); m.AddSeparator(""); }
                m.AddItem(new GUIContent("Webの .rpg.json を読みこむ…"), false, () => Do(ImportWeb));
                if (P != null) m.AddItem(new GUIContent("Webアプリ用に書き出す (.rpg.json)…"), false, () => Do(ExportWeb));
                m.AddSeparator("");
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
            PlayerPrefs.SetString("RPGAtelier.play", G.dir); PlayerPrefs.SetString("RPGAtelier.at", map != null ? $"{map},{x},{y}" : ""); PlayerPrefs.Save();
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
            if (dirty) Save();
            var path = EditorUtility.SaveFilePanel("Webアプリ用に書き出す", "", P["name"].Or("game") + ".rpg.json", "json"); if (string.IsNullOrEmpty(path)) return;
            var q = P.Clone(); q.Remove("_tiles"); q.Remove("_export"); var im = JV.Obj();
            foreach (var kv in P["images"].Pairs) { var f = Path.Combine(G.dir, "images", kv.Value.S + ".png"); if (File.Exists(f)) im[kv.Key] = "data:image/png;base64," + Convert.ToBase64String(File.ReadAllBytes(f)); }
            q["images"] = im; File.WriteAllText(path, q.ToJson()); EditorUtility.RevealInFinder(path);
        }
        void ImportWeb()
        {
            var path = EditorUtility.OpenFilePanel("Webの .rpg.json を読みこむ", "", "json"); if (string.IsNullOrEmpty(path)) return;
            if (G == null) { EditorUtility.DisplayDialog("RPGアトリエ", "さきに おためしゲーム (rpg_sample) を Games フォルダに 入れてください。タイルの絵を そこから使います。", "OK"); return; }
            JV q; try { q = JV.Parse(File.ReadAllText(path)); } catch (Exception e) { EditorUtility.DisplayDialog("RPGアトリエ", "読みこめませんでした: " + e.Message, "OK"); return; }
            var dir = NewFolder(out var id); Directory.CreateDirectory(dir);
            File.Copy(Path.Combine(G.dir, "tiles.png"), Path.Combine(dir, "tiles.png"), true);
            if (Directory.Exists(Path.Combine(G.dir, "sprites"))) CopyDir(Path.Combine(G.dir, "sprites"), Path.Combine(dir, "sprites"), false);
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
            q["images"] = im; q.Remove("pcData"); q["_tiles"] = P["_tiles"].Clone(); q["id"] = id;
            Finish(dir, q);
        }

        // 画像を ゲームに 追加 (prefix: f=顔 p=ピクチャ t=タイトル e=敵)
        string AddImage(string prefix)
        {
            var path = EditorUtility.OpenFilePanel("画像を えらぶ", "", "png,jpg,jpeg"); if (string.IsNullOrEmpty(path)) return null;
            var bytes = File.ReadAllBytes(path);
            if (!path.ToLower().EndsWith(".png")) { var t = new Texture2D(2, 2); t.LoadImage(bytes); bytes = t.EncodeToPNG(); DestroyImmediate(t); }
            var key = prefix + Uid(); Directory.CreateDirectory(Path.Combine(G.dir, "images"));
            var f = Path.Combine(G.dir, "images", key + ".png"); File.WriteAllBytes(f, bytes);
            P["images"][key] = key; G.images[key] = GameData.Tex(f, FilterMode.Point); dirty = true; return key;
        }
    }
}
