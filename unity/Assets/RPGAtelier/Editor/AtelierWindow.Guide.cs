// RPGスタジオ for Unity — エディタ: 自動バックアップ・はじめてガイド (Web 版 Backup / Guide と おなじ)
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
        static readonly Dictionary<string, string> BK_WHY = new Dictionary<string, string> { ["auto"] = "🕘 自動", ["open"] = "📂 開いたとき", ["before"] = "⚠️ 操作の前", ["restore"] = "↩️ 復元の前" };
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
            catch (Exception e) { Debug.LogWarning("RPGスタジオ: バックアップ " + e.Message); }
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
            if (L.Count == 0) { m.AddDisabledItem(new GUIContent("バックアップから復元/(まだありません)")); return; }
            foreach (var f in L)
            {
                var ff = f; string lab = BkLabel(f).Replace("/", "∕");
                m.AddItem(new GUIContent("バックアップから復元/" + lab), false, () => Do(() =>
                {
                    if (!EditorUtility.DisplayDialog("RPGスタジオ", $"{BkLabel(ff)} の状態に戻しますか？\n現在の状態もバックアップに残ります。", "復元", "キャンセル")) return;
                    Backup("restore"); var q = JV.Parse(File.ReadAllText(ff)); q["id"] = P["id"]; File.WriteAllText(Path.Combine(G.dir, "game.json"), q.ToJson());
                    AssetDatabase.Refresh(); LoadGame(gi); ShowNotification(new GUIContent("復元しました"));
                }));
            }
            m.AddItem(new GUIContent("バックアップから復元/📁 バックアップのフォルダを開く"), false, () => EditorUtility.RevealInFinder(L[0]));
        }

        // ================= はじめてガイド =================
        bool showGuide; string guideFor; string gSig;
        static readonly (string k, string n, string h)[] G_TASKS =
        {
            ("paint", "地面を描く", "🗺 マップ タブでタイルを選び、マップをクリック・ドラッグ"),
            ("event", "人や宝箱を配置する", "「⭐ イベント」に切り替えてマップをクリック → かんたんイベントから村人・宝箱など"),
            ("test", "テストプレイする", "上の ▶ テスト (またはマップを右クリック →「ここからテスト」)"),
            ("actor", "主人公を自分のキャラにする", "📖 データ → 仲間 で名前やグラフィックを変更"),
            ("title", "タイトルを決める", "⚙ 設定 → タイトル画面 でゲームの名前を変更"),
            ("map", "マップを増やす", "マップ一覧の「＋ 新規作成」。🎲 自動生成も便利です"),
            ("data", "アイテムや敵を増やす", "📖 データ でアイテム・敵・スキルを追加"),
            ("export", "書き出して誰かに遊んでもらう", "File → Build Settings でビルド、または「ゲーム ▾ → Webアプリ用に書き出す」"),
        };
        static readonly string[] G_SCREEN =
        {
            "🗺 マップ: 左の一覧でマップを選び、右でタイルを描きます。「⭐ イベント」で人・宝箱・扉などを配置。🔍 検索・🩺 診断・🗺 ワールドマップもここにあります。",
            "📖 データ: 仲間・敵・アイテム・スキルなど、ゲームの中身。敵のページで ⚔ 戦闘テストと 📊 バランス調査ができます。",
            "⚙ コモン: どこからでも呼び出せるイベント。   ⚙ 設定: タイトル・開始地点・サウンド・操作方法。",
            "▶ テストでいつでも遊べます。Ctrl/⌘ + S で保存 (保存のたびに自動でバックアップ)。",
        };
        static HashSet<string> GDone() => new HashSet<string>(EditorPrefs.GetString("RPGAtelier.guideDone", "").Split(',').Where(s => s != ""));
        void GMark(string k) { var d = GDone(); if (!d.Add(k)) return; EditorPrefs.SetString("RPGAtelier.guideDone", string.Join(",", d)); var t = G_TASKS.FirstOrDefault(x => x.k == k); if (t.n != null) ShowNotification(new GUIContent($"✅ 完了！「{t.n}」 ({d.Count(x => G_TASKS.Any(y => y.k == x))}/{G_TASKS.Length})")); }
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
                GUILayout.Label($"❓ はじめてのガイド — はじめてのゲーム作り {n} / {G_TASKS.Length}", EditorStyles.boldLabel);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("↺ 最初から", EditorStyles.miniButton, GUILayout.Width(90))) EditorPrefs.SetString("RPGAtelier.guideDone", "");
                if (GUILayout.Button("✕ 閉じる", EditorStyles.miniButton, GUILayout.Width(70))) showGuide = false;
                EditorGUILayout.EndHorizontal();
                var r = GUILayoutUtility.GetRect(10, 6, GUILayout.ExpandWidth(true)); EditorGUI.DrawRect(r, new Color(0.3f, 0.3f, 0.3f)); EditorGUI.DrawRect(new Rect(r.x, r.y, r.width * n / G_TASKS.Length, r.height), new Color(0.41f, 0.86f, 0.49f));
                scG = EditorGUILayout.BeginScrollView(scG, GUILayout.MaxHeight(190));
                foreach (var line in G_SCREEN) EditorGUILayout.LabelField(line, EditorStyles.wordWrappedMiniLabel);
                EditorGUILayout.Space(4);
                foreach (var t in G_TASKS) EditorGUILayout.LabelField($"{(d.Contains(t.k) ? "✅" : "⬜")} {t.n} — {t.h}", EditorStyles.wordWrappedMiniLabel);
                EditorGUILayout.EndScrollView();
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("🩺 診断", EditorStyles.miniButton)) Do(() => { tab = 0; showHealth = true; hcList = null; showFind = false; showWorld = false; });
                if (GUILayout.Button("🕘 バックアップ", EditorStyles.miniButton)) { var m = new GenericMenu(); BackupMenu(m); m.ShowAsContext(); }
                EditorGUILayout.EndHorizontal();
            }
        }
    }
}
