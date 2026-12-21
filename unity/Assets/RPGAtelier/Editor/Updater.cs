// RPGアトリエ for Unity — 自動更新 (新しい版が でていたら ダウンロードして 入れかえる)
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

namespace RPGAtelier.Tools
{
    [InitializeOnLoad]
    public static class Updater
    {
        const string BASE = "https://sereness25-cyber.github.io/rpg-atelier/";
        const string VERSION_URL = BASE + "unity/Assets/RPGAtelier/version.txt";
        const string ZIP_URL = BASE + "rpg-atelier-unity.zip";
        const string PREFIX = "RPGAtelier-Unity/Assets/";

        static Updater()
        {
            // Unity を ひらいたとき 1回だけ しらべる
            if (SessionState.GetBool("RPGAtelier.checked", false)) return;
            SessionState.SetBool("RPGAtelier.checked", true);
            EditorApplication.delayCall += () => Check(false);
        }

        static string Local => Path.Combine(Application.dataPath, "RPGAtelier", "version.txt");
        public static string LocalVersion => File.Exists(Local) ? File.ReadAllText(Local).Trim() : "?";

        static string Get(string url, out byte[] data)
        {
            data = null;
            using (var r = UnityWebRequest.Get(url + "?t=" + DateTime.UtcNow.Ticks))
            {
                var op = r.SendWebRequest(); while (!op.isDone) System.Threading.Thread.Sleep(5);
                if (r.result != UnityWebRequest.Result.Success) return r.error;
                data = r.downloadHandler.data; return null;
            }
        }

        [MenuItem("RPGアトリエ/最新に 更新する")]
        static void CheckMenu() => Check(true);

        public static void Check(bool manual)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var err = Get(VERSION_URL, out var vb);
            if (err != null) { if (manual) EditorUtility.DisplayDialog("RPGアトリエ", "しらべられませんでした (インターネットを たしかめてね)\n" + err, "OK"); return; }
            string remote = System.Text.Encoding.UTF8.GetString(vb).Trim(), local = LocalVersion;
            if (remote == local) { if (manual) EditorUtility.DisplayDialog("RPGアトリエ", $"いちばん 新しい版です ({local})", "OK"); return; }
            if (!manual && SessionState.GetString("RPGAtelier.skip", "") == remote) return;
            if (!EditorUtility.DisplayDialog("RPGアトリエ", $"新しい版が あります！\nいま: {local}\n新しい: {remote}\n\n更新しますか？ (作ったゲームは そのまま 残ります)", "更新する", "あとで"))
            { SessionState.SetString("RPGAtelier.skip", remote); return; }
            Install();
        }

        static void Install()
        {
            try
            {
                EditorUtility.DisplayProgressBar("RPGアトリエ", "新しい版を ダウンロードちゅう…", 0.2f);
                var err = Get(ZIP_URL, out var zb);
                if (err != null) { EditorUtility.ClearProgressBar(); EditorUtility.DisplayDialog("RPGアトリエ", "ダウンロードできませんでした\n" + err, "OK"); return; }
                EditorUtility.DisplayProgressBar("RPGアトリエ", "入れかえちゅう…", 0.7f);
                string root = Path.Combine(Application.dataPath, "RPGAtelier"); var keep = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                using (var z = new ZipArchive(new MemoryStream(zb), ZipArchiveMode.Read))
                {
                    foreach (var e in z.Entries)
                    {
                        if (!e.FullName.StartsWith(PREFIX) || e.FullName.EndsWith("/")) continue;
                        var rel = e.FullName.Substring(PREFIX.Length);
                        string dst;
                        if (rel.StartsWith("RPGAtelier/")) dst = Path.Combine(Application.dataPath, rel);
                        // ゲームは 上書きしない (おためしゲームが ないときだけ 入れる)
                        else if (rel.StartsWith("StreamingAssets/Games/rpg_sample/")) { dst = Path.Combine(Application.dataPath, rel); if (File.Exists(dst)) continue; }
                        else continue;
                        dst = Path.GetFullPath(dst);
                        if (!dst.StartsWith(Path.GetFullPath(Application.dataPath))) continue;   // 外に 書かない
                        Directory.CreateDirectory(Path.GetDirectoryName(dst));
                        using (var s = e.Open()) using (var f = File.Create(dst)) s.CopyTo(f);
                        if (dst.StartsWith(Path.GetFullPath(root))) keep.Add(dst);
                    }
                }
                // もう つかわない ファイルを けす (RPGAtelier フォルダの中だけ)
                foreach (var f in Directory.GetFiles(root, "*", SearchOption.AllDirectories))
                {
                    var full = Path.GetFullPath(f); if (full.EndsWith(".meta")) continue;
                    if (!keep.Contains(full)) { File.Delete(full); if (File.Exists(full + ".meta")) File.Delete(full + ".meta"); }
                }
            }
            finally { EditorUtility.ClearProgressBar(); }
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("RPGアトリエ", $"更新しました！ ({LocalVersion})\nすこし まつと 新しい版に なります。", "OK");
        }
    }
}
