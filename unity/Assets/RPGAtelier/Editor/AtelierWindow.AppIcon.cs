// RPGアトリエ for Unity — エディタ: アプリの アイコン (Web版の「📲 アプリの アイコン」と おなじ)
// 顔 (pc:キー か 自分の絵) を 色の 背景に のせて、Unity の アプリアイコンに する。
using System.IO;
using UnityEditor;
using UnityEngine;

namespace RPGAtelier.Tools
{
    public partial class AtelierWindow
    {
        Texture2D iconPrev; string iconPrevKey;
        string AppIconFace()
        {
            var ai = P["appIcon"]; if (ai["f"].B) return ai["f"].S;
            string pid = P["party"].Items.Count > 0 ? P["party"].Items[0].S : "";
            foreach (var a in P["actors"].Items) if (a["id"].S == pid) return a["face"].B ? a["face"].S : a["spr"].S.StartsWith("pc:") ? a["spr"].S : "";
            return "";
        }
        static Texture2D MakeIcon(Texture2D face, Color bg, int n)
        {
            var px = new Color[n * n]; var bot = bg * 0.65f; bot.a = 1;
            for (int y = 0; y < n; y++) { var c = Color.Lerp(bot, bg, y / (float)(n - 1)); for (int x = 0; x < n; x++) px[y * n + x] = c; }
            if (face != null)
            {
                int m = Mathf.RoundToInt(n * 0.06f), fs = n - m * 2; var fm = face.filterMode; face.filterMode = face.width > fs ? FilterMode.Bilinear : FilterMode.Point;
                var rt = RenderTexture.GetTemporary(fs, fs, 0, RenderTextureFormat.ARGB32); var old = RenderTexture.active; Graphics.Blit(face, rt); RenderTexture.active = rt;
                var fc = new Texture2D(fs, fs, TextureFormat.RGBA32, false); fc.ReadPixels(new Rect(0, 0, fs, fs), 0, 0); fc.Apply(); RenderTexture.active = old; RenderTexture.ReleaseTemporary(rt); face.filterMode = fm;
                var fp = fc.GetPixels(); for (int y = 0; y < fs; y++) for (int x = 0; x < fs; x++) { var s = fp[y * fs + x]; int i = (y + m) * n + x + m; px[i] = Color.Lerp(px[i], new Color(s.r, s.g, s.b, 1), s.a); }
                DestroyImmediate(fc);
            }
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point }; t.SetPixels(px); t.Apply(); return t;
        }
        void AppIconGUI()
        {
            EditorGUILayout.Space(6); EditorGUILayout.LabelField("📲 アプリの アイコン", EditorStyles.boldLabel);
            if (!P["appIcon"].IsObj) Do(() => { P["appIcon"] = JV.Obj(); dirty = true; });
            var ai = P["appIcon"]; if (!ai.IsObj) return;
            FaceField("アイコンの 顔 (なし = さいしょの 仲間)", ai, "f", false);
            var col = Gfx.Hex(ai["bg"].Or("#4a6cd4")); var nc = EditorGUILayout.ColorField("背景の 色", col);
            if (nc != col) Set(ai, "bg", "#" + ColorUtility.ToHtmlStringRGB(nc).ToLower());
            string key = AppIconFace() + "|" + ai["bg"].Or("#4a6cd4");
            if (iconPrev == null || iconPrevKey != key) { if (iconPrev != null) DestroyImmediate(iconPrev); iconPrev = MakeIcon(G.Face(AppIconFace(), 0), col, 96); iconPrevKey = key; }
            EditorGUILayout.BeginHorizontal(); GUILayout.Label(iconPrev, GUILayout.Width(64), GUILayout.Height(64));
            if (GUILayout.Button("この アイコンと タイトルを\nUnity の アプリに つかう", GUILayout.Height(40))) ApplyAppIcon(col);
            EditorGUILayout.EndHorizontal();
        }
        void ApplyAppIcon(Color bg)
        {
            const string dir = "Assets/RPGAtelier/AppIcon"; Directory.CreateDirectory(dir);
            string path = dir + "/" + P["id"].S + ".png"; var t = MakeIcon(G.Face(AppIconFace(), 0), bg, 512); File.WriteAllBytes(path, t.EncodeToPNG()); DestroyImmediate(t);
            AssetDatabase.ImportAsset(path); var ti = (TextureImporter)AssetImporter.GetAtPath(path); if (ti != null) { ti.filterMode = FilterMode.Point; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.SaveAndReimport(); }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, new[] { tex });
            string nm = P["title"]["name"].Or(P["name"].S); if (!string.IsNullOrEmpty(nm)) PlayerSettings.productName = nm;
            if (P["orient"].S == "port") PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait; else if (P["orient"].S == "land") PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            ShowNotification(new GUIContent("アプリの アイコンと 名前を せっていしました"));
        }
    }
}
