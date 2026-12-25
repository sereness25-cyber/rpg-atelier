// RPGアトリエ for Unity — エディタ: 自動バックアップ・はじめてガイド (Web 版 Backup / Guide と おなじ)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace RPGAtelier.Tools
{
    public partial class AtelierWindow
    {
        // ================= 自動バックアップ =================
        // 保存のたびに (10分に 1回まで) と、あぶない そうさの まえに 写しを とる。ゲームごとに 20こまで。
        // ばしょは プロジェクトの RPGAtelierBackups/ (Assets の そと なので ビルドには 入らない)
        const int BK_KEEP = 20; const double BK_GAP = 10 * 60;
        static readonly Dictionary<string, string> BK_WHY = new Dictionary<string, string> { ["auto"] = "🕘 じどう", ["open"] = "📂 ひらいたとき", ["before"] = "⚠️ そうさの まえ", ["restore"] = "↩️ もどす まえ" };
        string BkDir => P == null ? null : Path.Combine(Path.GetFullPath(Path.Combine(Application.dataPath, "..")), "RPGAtelierBackups", P["id"].Or(Path.GetFileName(G.dir)));
        List<string> BkList() { var d = BkDir; if (d == null || !Directory.Exists(d)) return new List<string>(); return Directory.GetFiles(d, "*.json").OrderByDescending(f => Path.GetFileName(f)).ToList(); }
        void Backup(string why, string note = "")
        {
            if (P == null) return;
            try
            {
                var d = BkDir; Directory.CreateDirectory(d); var now = DateTime.Now;
                if (why == "auto" || why == "open") { var last = BkList().FirstOrDefault(); if (last != null && (now - File.GetLastWriteTime(last)).TotalSeconds < BK_GAP) return; }
                string safe = new string((note ?? "").Where(c => !Path.GetInvalidFileNameChars().Contains(c)).Take(20).ToArray());
                File.WriteAllText(Path.Combine(d, $"{now:yyyyMMdd_HHmmss}_{why}{(safe != "" ? "_" + safe : "")}.json"), P.ToJson());
                foreach (var f in BkList().Skip(BK_KEEP)) File.Delete(f);
            }
            catch (Exception e) { Debug.LogWarning("RPGアトリエ: バックアップ " + e.Message); }
        }
        static string BkLabel(string f)
        {
            var n = Path.GetFileNameWithoutExtension(f).Split(new[] { '_' }, 4);
            if (n.Length < 3 || n[0].Length != 8 || n[1].Length != 6) return n[0];
            string t = $"{int.Parse(n[0].Substring(4, 2))}/{int.Parse(n[0].Substring(6, 2))} {n[1].Substring(0, 2)}:{n[1].Substring(2, 2)}";
            return $"{t}  {(BK_WHY.TryGetValue(n[2], out var w) ? w : n[2])}{(n.Length > 3 ? "・" + n[3] : "")}";
        }
        void BackupMenu(GenericMenu m)
        {
            var L = BkList();
            if (L.Count == 0) { m.AddDisabledItem(new GUIContent("バックアップから もどす/(まだ ありません)")); return; }
            foreach (var f in L)
            {
                var ff = f; string lab = BkLabel(f).Replace("/", "∕");
                m.AddItem(new GUIContent("バックアップから もどす/" + lab), false, () => Do(() =>
                {
                    if (!EditorUtility.DisplayDialog("RPGアトリエ", $"{BkLabel(ff)} の じょうたいに もどしますか？\nいまの じょうたいも バックアップに のこします。", "もどす", "やめる")) return;
                    Backup("restore"); var q = JV.Parse(File.ReadAllText(ff)); q["id"] = P["id"]; File.WriteAllText(Path.Combine(G.dir, "game.json"), q.ToJson());
                    AssetDatabase.Refresh(); LoadGame(gi); ShowNotification(new GUIContent("もどしました"));
                }));
            }
            m.AddItem(new GUIContent("バックアップから もどす/📁 バックアップの フォルダを ひらく"), false, () => EditorUtility.RevealInFinder(L[0]));
        }

        // ================= はじめてガイド =================
        bool showGuide; string guideFor; string gSig;
        static readonly (string k, string n, string h)[] G_TASKS =
        {
            ("paint", "地面を かく", "🗺 マップ の タブで タイルを えらんで、マップを クリック・ドラッグ"),
            ("event", "人や 宝箱を おく", "「⭐ イベント」に して マップを クリック → かんたん イベント から 村人・宝箱 など"),
            ("test", "テストで 遊ぶ", "上の ▶ テスト (または マップを 右クリック →「ここから テスト」)"),
            ("actor", "主人公を じぶんの キャラに する", "📖 データ → 仲間 で 名前や 見た目を かえる"),
            ("title", "タイトルを きめる", "⚙ 設定 → タイトル画面 で ゲームの 名前を かえる"),
            ("map", "マップを ふやす", "マップ一覧の「＋ 新しく」。🎲 自動で つくる も べんり"),
            ("data", "アイテムや 敵を ふやす", "📖 データ で アイテム・敵・わざ を ふやす"),
            ("export", "書き出して だれかに 遊んでもらう", "File → Build Settings で ビルド、または「ゲーム ▾ → Webアプリ用に書き出す」"),
        };
        static readonly string[] G_SCREEN =
        {
            "🗺 マップ: 左の 一覧で マップを えらび、右で タイルを かく。「⭐ イベント」で 人・宝箱・扉 などを おく。🔍 さがす・🩺 健康診断・🗺 ワールドの地図 も ここ。",
            "📖 データ: 仲間・敵・アイテム・わざ など、ゲームの なかみ。敵の ページで ⚔ 戦闘テスト と 📊 バランスしらべ。",
            "⚙ コモン: どこからでも よびだせる イベント。   ⚙ 設定: タイトル・はじまりの 場所・音・そうさ方法。",
            "▶ テスト で いつでも 遊べる。Ctrl/⌘ + S で 保存 (保存の たびに じどうで バックアップ)。",
        };
        static HashSet<string> GDone() => new HashSet<string>(EditorPrefs.GetString("RPGAtelier.guideDone", "").Split(',').Where(s => s != ""));
        void GMark(string k) { var d = GDone(); if (!d.Add(k)) return; EditorPrefs.SetString("RPGAtelier.guideDone", string.Join(",", d)); var t = G_TASKS.FirstOrDefault(x => x.k == k); if (t.n != null) ShowNotification(new GUIContent($"✅ できた！「{t.n}」 ({d.Count(x => G_TASKS.Any(y => y.k == x))}/{G_TASKS.Length})")); }
        string GSig()
        {
            long paint = 0; foreach (var m in P["maps"].Items) { foreach (var v in m["L0"].Items) paint = paint * 31 + v.I * 7; foreach (var v in m["L1"].Items) paint = paint * 31 + v.I; }
            return string.Join("|", paint, P["maps"].Items.Sum(m => m["events"].Count), P["maps"].Count, P["title"]["name"].S, string.Join(",", P["actors"].Items.Select(a => a["name"].S + a["spr"].S + a["face"].S)), P["items"].Count + "," + P["enemies"].Count + "," + P["skills"].Count);
        }
        // へんしゅうの ようすを 見て チェックリストを すすめる (保存の たびに)
        void GuideWatch()
        {
            if (P == null) return; var s = GSig(); if (guideFor != P["id"].S || gSig == null) { guideFor = P["id"].S; gSig = s; return; }
            var a = gSig.Split('|'); var b = s.Split('|'); gSig = s;
            if (a[0] != b[0]) GMark("paint"); if (int.Parse(b[1]) > int.Parse(a[1])) GMark("event"); if (int.Parse(b[2]) > int.Parse(a[2])) GMark("map");
            if (a[3] != b[3]) GMark("title"); if (a[4] != b[4]) GMark("actor"); if (a[5] != b[5]) GMark("data");
        }
        void GuideFirst()
        {
            if (P == null || EditorPrefs.GetBool("RPGAtelier.guideSeen", false)) return;
            EditorPrefs.SetBool("RPGAtelier.guideSeen", true); showGuide = true;
        }
        Vector2 scG;
        void GuidePanel()
        {
            if (!showGuide || P == null) return;
            var d = GDone(); int n = G_TASKS.Count(t => d.Contains(t.k));
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.BeginHorizontal();
                GUILayout.Label($"❓ はじめてガイド — はじめての ゲームづくり {n} / {G_TASKS.Length}", EditorStyles.boldLabel);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("↺ さいしょから", EditorStyles.miniButton, GUILayout.Width(90))) EditorPrefs.SetString("RPGAtelier.guideDone", "");
                if (GUILayout.Button("✕ とじる", EditorStyles.miniButton, GUILayout.Width(70))) showGuide = false;
                EditorGUILayout.EndHorizontal();
                var r = GUILayoutUtility.GetRect(10, 6, GUILayout.ExpandWidth(true)); EditorGUI.DrawRect(r, new Color(0.3f, 0.3f, 0.3f)); EditorGUI.DrawRect(new Rect(r.x, r.y, r.width * n / G_TASKS.Length, r.height), new Color(0.41f, 0.86f, 0.49f));
                scG = EditorGUILayout.BeginScrollView(scG, GUILayout.MaxHeight(190));
                foreach (var line in G_SCREEN) EditorGUILayout.LabelField(line, EditorStyles.wordWrappedMiniLabel);
                EditorGUILayout.Space(4);
                foreach (var t in G_TASKS) EditorGUILayout.LabelField($"{(d.Contains(t.k) ? "✅" : "⬜")} {t.n} — {t.h}", EditorStyles.wordWrappedMiniLabel);
                EditorGUILayout.EndScrollView();
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("🩺 健康診断", EditorStyles.miniButton)) Do(() => { tab = 0; showHealth = true; hcList = null; showFind = false; showWorld = false; });
                if (GUILayout.Button("🕘 バックアップ", EditorStyles.miniButton)) { var m = new GenericMenu(); BackupMenu(m); m.ShowAsContext(); }
                EditorGUILayout.EndHorizontal();
            }
        }
    }
}
