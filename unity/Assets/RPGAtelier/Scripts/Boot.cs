// RPGアトリエ for Unity — 起動 (シーンに 何も置かなくても ▶ を押すだけで動く)
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace RPGAtelier
{
    public class Boot : MonoBehaviour
    {
        /// <summary>false にすると 自動で起動しない (自分のシーンに Boot を置いて使うとき)</summary>
        public static bool AutoStart = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Auto()
        {
            if (!AutoStart || FindAnyBoot() != null) return;
            new GameObject("RPGアトリエ").AddComponent<Boot>();
        }
        static Boot FindAnyBoot()
        {
#if UNITY_2023_1_OR_NEWER
            return FindFirstObjectByType<Boot>();
#else
            return FindObjectOfType<Boot>();
#endif
        }

        RpgEngine eng;
        List<string> games, titles;
        int sel;
        string error;

        void Awake()
        {
            DontDestroyOnLoad(gameObject);
            var cam = Camera.main;
            if (cam == null) { cam = new GameObject("Camera").AddComponent<Camera>(); cam.gameObject.AddComponent<AudioListener>(); DontDestroyOnLoad(cam.gameObject); }
            else if (FindAnyListener() == null) cam.gameObject.AddComponent<AudioListener>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.cullingMask = 0;
            Application.targetFrameRate = 60;
            gameObject.AddComponent<AudioSource>();
            var au = gameObject.AddComponent<Synth>();
            eng = gameObject.AddComponent<RpgEngine>();
            eng.AU = au;
            games = GameData.FindGames(); titles = games.ConvertAll(GameData.PeekTitle);
            // エディタの「テストプレイ」から きたとき
            var tp = PlayerPrefs.GetString("RPGAtelier.play", ""); var at = PlayerPrefs.GetString("RPGAtelier.at", "");
            PlayerPrefs.DeleteKey("RPGAtelier.play"); PlayerPrefs.DeleteKey("RPGAtelier.at");
            if (tp != "" && Directory.Exists(tp)) { Play(tp, at); return; }
            if (games.Count == 1) Play(games[0]);
        }
        static AudioListener FindAnyListener()
        {
#if UNITY_2023_1_OR_NEWER
            return FindFirstObjectByType<AudioListener>();
#else
            return FindObjectOfType<AudioListener>();
#endif
        }

        void Play(string dir, string at = "")
        {
            try
            {
                error = null; var g = GameData.Load(dir); var p = at.Split(',');
                if (at == "resume") eng.StartGame(g, "resume"); else if (p.Length == 3) eng.StartGame(g, p[0], int.Parse(p[1]), int.Parse(p[2])); else eng.StartGame(g);
            }
            catch (System.Exception e) { Debug.LogException(e); error = "読みこめませんでした: " + Path.GetFileName(dir) + "\n" + e.Message; }
        }

        // コントローラーでも えらべるように
        readonly System.Collections.Generic.HashSet<string> padNow = new System.Collections.Generic.HashSet<string>(), padOld = new System.Collections.Generic.HashSet<string>();
        void Update()
        {
            if (eng == null || eng.Running || games == null || games.Count == 0) { padOld.Clear(); return; }
            Pad.Read(padNow);
            if (padNow.Contains("up") && !padOld.Contains("up")) sel = (sel + games.Count - 1) % games.Count;
            if (padNow.Contains("down") && !padOld.Contains("down")) sel = (sel + 1) % games.Count;
            bool go = padNow.Contains("a") && !padOld.Contains("a");
            padOld.Clear(); padOld.UnionWith(padNow);
            if (go) Play(games[sel]);
        }
        // ゲームが いくつかあるときの えらぶ画面
        void OnGUI()
        {
            if (eng.Running) return;
            var ev = Event.current;
            if (ev.type == EventType.KeyDown && games.Count > 0)
            {
                if (ev.keyCode == KeyCode.UpArrow || ev.keyCode == KeyCode.W) sel = (sel + games.Count - 1) % games.Count;
                if (ev.keyCode == KeyCode.DownArrow || ev.keyCode == KeyCode.S) sel = (sel + 1) % games.Count;
                if (ev.keyCode == KeyCode.Z || ev.keyCode == KeyCode.Return || ev.keyCode == KeyCode.Space) Play(games[sel]);
                ev.Use(); return;
            }
            if (ev.type != EventType.Repaint) return;
            Gfx.Fit(Screen.width, Screen.height); Gfx.Alpha = 1;
            GUI.color = Color.black; GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture); GUI.color = Color.white;
            Gfx.VGrad(0, 0, Gfx.W, Gfx.H, "#0a0f2a", "#2a3a6a");
            Gfx.Text("RPGアトリエ for Unity", Gfx.W / 2, 10, "#ffe680", 14, 1);
            if (games.Count == 0)
            {
                Gfx.Box(10, 40, Gfx.W - 20, 100);
                Gfx.Text("ゲームが みつかりません", 20, 50, "#ffffff", 10);
                Gfx.Text("RPGアトリエで「Unity用に書き出す」をして、", 20, 70, "#a8b0d8", 9);
                Gfx.Text("zip の中のフォルダを", 20, 84, "#a8b0d8", 9);
                Gfx.Text("Assets/StreamingAssets/Games/ に入れてね", 20, 98, "#a8b0d8", 9);
                return;
            }
            Gfx.Box(10, 34, Gfx.W - 20, Mathf.Min(games.Count, 9) * 14 + 10);
            int off = Mathf.Max(0, sel - 8);
            for (int i = off; i < Mathf.Min(games.Count, off + 9); i++)
            {
                float y = 39 + (i - off) * 14;
                if (i == sel) Gfx.Text("▶", 16, y, "#ffffff", 9);
                Gfx.Text(titles[i], 28, y, "#ffffff", 10);
            }
            Gfx.Text(error ?? "↑↓で えらんで Z / Enter", Gfx.W / 2, Gfx.H - 16, error != null ? "#ff7a7a" : "#a8b0d8", 9, 1);
        }
    }
}
