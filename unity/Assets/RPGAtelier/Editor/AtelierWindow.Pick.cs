// RPGアトリエ for Unity — エディタ: 背景は 見本の 絵、BGMは ▶ で きいて えらぶ (Web 版 editor.js の bbgsel / bgmsel と おなじ)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace RPGAtelier.Tools
{
    public partial class AtelierWindow
    {
        // ---------- 背景の 見本 ----------
        static readonly Dictionary<string, Texture2D> bbgTex = new Dictionary<string, Texture2D>();
        static Color Hex(string s) => ColorUtility.TryParseHtmlString(s, out var c) ? c : Color.magenta;
        /// <summary>戦闘の 背景の 見本 (色の 背景は RpgEngine.DrawBattle と おなじ 形、絵の 背景は chars/bg_&lt;key&gt;.png)</summary>
        internal static Texture2D BbgTex(string k)
        {
            k = k ?? ""; if (bbgTex.TryGetValue(k, out var t) && t != null) return t;
            t = null;
            if (k != "" && RpgEngine.BBGI.Contains(k))
            {
                var f = Path.Combine(GameData.CharsRoot, "bg_" + k + ".png");
                if (File.Exists(f)) { t = new Texture2D(2, 2) { hideFlags = HideFlags.HideAndDontSave }; t.LoadImage(File.ReadAllBytes(f)); }
            }
            if (t == null && k != "")
            {
                var g = RpgEngine.BBG.TryGetValue(k, out var gg) ? gg : RpgEngine.BBG["field"];
                int W = 96, H = 54, gy = (int)(H * 0.38f); t = new Texture2D(W, H) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Point };
                Color a = Hex(g[0]), b = Hex(g[1]), gd = Hex(g[2]), ln = Hex(g[3]); var px = new Color[W * H];
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                    {
                        int yy = H - 1 - y; Color c = yy < H - gy ? Color.Lerp(a, b, yy / (float)(H - gy)) : gd;   // Texture2D は 下から
                        int gl = yy - (H - gy); if (gl >= 0) for (int i = 0; i < 6; i++) if (gl == (int)(i * i * H / 90f)) c = ln;
                        if (k == "night" && yy < H - gy - 2 && (x * 7 + yy * 13) % 41 == 0) c = Color.white;
                        px[y * W + x] = c;
                    }
                t.SetPixels(px); t.Apply();
            }
            if (t != null) bbgTex[k] = t; return t;
        }
        static string OptName(IList<(JV v, string n)> opts, string k) { foreach (var o in opts) if (o.v.S == k) return o.n.Replace("🖼 ", ""); return k == "" ? "(えらんでね)" : k; }

        /// <summary>背景を 見本の 絵で えらぶ 欄</summary>
        void BbgField(string label, JV o, string k, IList<(JV v, string n)> opts)
        {
            EditorGUILayout.BeginHorizontal(); EditorGUILayout.PrefixLabel(label);
            var r = GUILayoutUtility.GetRect(112, 63, GUILayout.Width(112), GUILayout.Height(63)); string cur = o[k].S;
            var tx = BbgTex(cur); if (tx != null) GUI.DrawTexture(r, tx, ScaleMode.ScaleAndCrop); else { EditorGUI.DrawRect(r, new Color(0.23f, 0.25f, 0.33f)); GUI.Label(r, "マップの 設定", new GUIStyle(EditorStyles.miniBoldLabel) { alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } }); }
            EditorGUILayout.BeginVertical(); GUILayout.Space(8); EditorGUILayout.LabelField(OptName(opts, cur), EditorStyles.boldLabel);
            if (GUILayout.Button("えらぶ…", GUILayout.Width(90))) BbgPickWindow.Open(opts, cur, v => Do(() => { o[k] = v; dirty = true; }));
            EditorGUILayout.EndVertical(); EditorGUILayout.EndHorizontal();
        }
        /// <summary>BGMを ▶ で きいて えらぶ 欄 (def: 「いつもの」の ときに ながす 曲)</summary>
        void BgmField(string label, JV o, string k, IList<(JV v, string n)> opts, string def = "")
        {
            EditorGUILayout.BeginHorizontal();
            PopupJV(label, o, k, opts);
            string song = o[k].S != "" ? o[k].S : def; GUI.enabled = song != "" && song != "none";
            bool on = BgmPreview.Playing == song && song != "";
            if (GUILayout.Button(on ? "⏹" : "▶", GUILayout.Width(32))) { if (on) BgmPreview.Stop(); else BgmPreview.Play(song); }
            GUI.enabled = true; EditorGUILayout.EndHorizontal();
        }
    }

    /// <summary>背景を 絵の ならびから えらぶ まど</summary>
    public class BbgPickWindow : EditorWindow
    {
        IList<(JV v, string n)> opts; string cur; Action<string> done; Vector2 sc;
        public static void Open(IList<(JV v, string n)> opts, string cur, Action<string> done)
        {
            var w = CreateInstance<BbgPickWindow>(); w.titleContent = new GUIContent("🖼 背景を えらぶ"); w.opts = opts; w.cur = cur; w.done = done;
            w.minSize = new Vector2(420, 360); w.ShowUtility();
        }
        void OnGUI()
        {
            if (opts == null) { Close(); return; }
            int cols = Mathf.Max(1, (int)((position.width - 16) / 168)); sc = EditorGUILayout.BeginScrollView(sc);
            for (int i = 0; i < opts.Count; i += cols)
            {
                EditorGUILayout.BeginHorizontal();
                for (int j = i; j < Mathf.Min(i + cols, opts.Count); j++)
                {
                    var (v, n) = opts[j]; EditorGUILayout.BeginVertical(GUILayout.Width(160));
                    var r = GUILayoutUtility.GetRect(160, 90, GUILayout.Width(160), GUILayout.Height(90)); var tx = AtelierWindow.BbgTex(v.S);
                    if (tx != null) GUI.DrawTexture(r, tx, ScaleMode.ScaleAndCrop); else { EditorGUI.DrawRect(r, new Color(0.23f, 0.25f, 0.33f)); GUI.Label(r, n, new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } }); }
                    if (v.S == cur) { var c = new Color(1f, 0.7f, 0.23f); EditorGUI.DrawRect(new Rect(r.x, r.y, r.width, 3), c); EditorGUI.DrawRect(new Rect(r.x, r.yMax - 3, r.width, 3), c); EditorGUI.DrawRect(new Rect(r.x, r.y, 3, r.height), c); EditorGUI.DrawRect(new Rect(r.xMax - 3, r.y, 3, r.height), c); }
                    if (GUI.Button(r, GUIContent.none, GUIStyle.none) || GUILayout.Button(n.Replace("🖼 ", ""), GUILayout.Width(160))) { var d = done; var s = v.S; done = null; Close(); d?.Invoke(s); GUIUtility.ExitGUI(); }
                    EditorGUILayout.EndVertical();
                }
                EditorGUILayout.EndHorizontal(); GUILayout.Space(6);
            }
            EditorGUILayout.EndScrollView();
        }
    }

    /// <summary>エディタで BGMを ためしに ながす (ゲームの Synth で 曲を 音に して、エディタの 試聴で ならす)</summary>
    public static class BgmPreview
    {
        public static string Playing { get; private set; } = "";
        static AudioClip clip;
        static MethodInfo M(string n, params Type[] t) => typeof(Editor).Assembly.GetType("UnityEditor.AudioUtil")?.GetMethod(n, BindingFlags.Static | BindingFlags.Public, null, t, null);
        public static void Play(string song)
        {
            Stop();
            var go = new GameObject("RPGAtelierBgmPreview") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                var syn = go.AddComponent<Synth>(); int sr = 44100; var d = syn.RenderPreview(song, 40f, sr);
                clip = AudioClip.Create("bgm_" + song, d.Length, 1, sr, false); clip.hideFlags = HideFlags.HideAndDontSave; clip.SetData(d, 0);
                var p = M("PlayPreviewClip", typeof(AudioClip), typeof(int), typeof(bool));
                if (p != null) p.Invoke(null, new object[] { clip, 0, true });
                else { var p2 = M("PlayClip", typeof(AudioClip), typeof(int), typeof(bool)); if (p2 != null) p2.Invoke(null, new object[] { clip, 0, true }); else { Debug.LogWarning("RPGアトリエ: この Unity では エディタで 曲を ながせません"); return; } }
                Playing = song;
            }
            catch (Exception ex) { Debug.LogWarning("RPGアトリエ: 曲を ながせません: " + ex.Message); }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }
        /// <summary>エフェクトの 見本の 効果音を 1かい ならす</summary>
        public static void PlaySE(IList<(string n, double at)> list)
        {
            Stop(); if (list.Count == 0) return;
            var go = new GameObject("RPGAtelierSePreview") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                var syn = go.AddComponent<Synth>(); int sr = 44100; var d = syn.RenderSE(list, (float)list.Max(x => x.at) + 1f, sr);
                clip = AudioClip.Create("se_preview", d.Length, 1, sr, false); clip.hideFlags = HideFlags.HideAndDontSave; clip.SetData(d, 0);
                var p = M("PlayPreviewClip", typeof(AudioClip), typeof(int), typeof(bool)) ?? M("PlayClip", typeof(AudioClip), typeof(int), typeof(bool));
                p?.Invoke(null, new object[] { clip, 0, false });
            }
            catch (Exception ex) { Debug.LogWarning("RPGアトリエ: 効果音を ならせません: " + ex.Message); }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }
        public static void Stop()
        {
            var s = M("StopAllPreviewClips") ?? M("StopAllClips"); try { s?.Invoke(null, null); } catch { }
            Playing = "";
        }
    }
}
