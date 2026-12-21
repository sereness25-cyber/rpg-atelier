// RPGアトリエ for Unity — 絵を描く道具 (240x176 の画面に描く)
using System.Collections.Generic;
using UnityEngine;

namespace RPGAtelier
{
    public static class Gfx
    {
        public const int W = 240, H = 176;
        public static float S = 1, OX, OY;     // 画面の拡大と位置
        public static float Alpha = 1;         // 全体の透明度
        static Texture2D white;
        static Font font;
        static GUIStyle style;
        static readonly Dictionary<string, Color> hexCache = new Dictionary<string, Color>();
        static readonly Dictionary<string, Texture2D> gradCache = new Dictionary<string, Texture2D>();
        const int REF = 32;

        public static Font Font
        {
            get
            {
                if (font == null)
                {
                    font = Resources.Load<Font>("DotGothic16-Regular");
                    if (font == null) font = Font.CreateDynamicFontFromOSFont(new[] { "Meiryo", "Hiragino Sans", "MS Gothic", "Arial" }, 16);
                }
                return font;
            }
        }
        static Texture2D White
        {
            get
            {
                if (white == null) { white = new Texture2D(1, 1); white.SetPixel(0, 0, Color.white); white.Apply(); }
                return white;
            }
        }

        public static void Fit(int sw, int sh)
        {
            S = Mathf.Min((float)sw / W, (float)sh / H);
            if (S >= 2) S = Mathf.Floor(S * 2) / 2; // くっきり見えるように 0.5 刻み
            OX = Mathf.Floor((sw - W * S) / 2); OY = Mathf.Floor((sh - H * S) / 2);
        }

        public static Color Hex(string h, float a = 1)
        {
            if (string.IsNullOrEmpty(h)) return new Color(1, 1, 1, a);
            if (!hexCache.TryGetValue(h, out var c)) { if (!ColorUtility.TryParseHtmlString(h, out c)) c = Color.magenta; hexCache[h] = c; }
            c.a *= a; return c;
        }

        // 論理座標 → 画面の四角 (ぴったり つなぎ目なし)
        static Rect Snap(float x, float y, float w, float h)
        {
            float x0 = Mathf.Floor(OX + x * S), y0 = Mathf.Floor(OY + y * S), x1 = Mathf.Floor(OX + (x + w) * S), y1 = Mathf.Floor(OY + (y + h) * S);
            return new Rect(x0, y0, x1 - x0, y1 - y0);
        }
        static Rect Raw(float x, float y, float w, float h) => new Rect(OX + x * S, OY + y * S, w * S, h * S);

        public static void Rect(float x, float y, float w, float h, Color c)
        {
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            c.a *= Alpha; GUI.color = c; GUI.DrawTexture(Snap(x, y, w, h), White); GUI.color = Color.white;
        }
        public static void Rect(float x, float y, float w, float h, string hex, float a = 1) => Rect(x, y, w, h, Hex(hex, a));

        /// <summary>絵の一部 (sx,sy,sw,sh: 左上から) を (x,y,w,h) に描く</summary>
        public static void Img(Texture2D t, float sx, float sy, float sw, float sh, float x, float y, float w, float h, float a = 1, bool snap = true)
        {
            if (t == null || Event.current == null || Event.current.type != EventType.Repaint) return;
            float tw = t.width, th = t.height, e = 0.01f;
            var uv = new Rect((sx + e) / tw, 1 - (sy + sh - e) / th, (sw - 2 * e) / tw, (sh - 2 * e) / th);
            GUI.color = new Color(1, 1, 1, a * Alpha);
            GUI.DrawTextureWithTexCoords(snap ? Snap(x, y, w, h) : Raw(x, y, w, h), t, uv, true);
            GUI.color = Color.white;
        }
        public static void Img(Texture2D t, float x, float y, float w, float h, float a = 1, bool snap = true) { if (t != null) Img(t, 0, 0, t.width, t.height, x, y, w, h, a, snap); }

        /// <summary>文字のはば (論理ピクセル)</summary>
        public static float Measure(string s, float size)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            var f = Font; f.RequestCharactersInTexture(s, REF); float w = 0;
            foreach (var ch in s) { if (f.GetCharacterInfo(ch, out var ci, REF)) w += ci.advance; else w += REF * 0.5f; }
            return w * size / REF;
        }

        /// <summary>al: 0=左 1=まんなか 2=右。y は文字の上</summary>
        public static void Text(string s, float x, float y, Color c, float size = 10, int al = 0)
        {
            if (string.IsNullOrEmpty(s) || Event.current == null || Event.current.type != EventType.Repaint) return;
            if (style == null) style = new GUIStyle { font = Font, wordWrap = false, clipping = TextClipping.Overflow, richText = false, alignment = TextAnchor.UpperLeft, padding = new RectOffset(0, 0, 0, 0), margin = new RectOffset(0, 0, 0, 0) };
            int fs = Mathf.Max(1, Mathf.RoundToInt(size * S));
            style.fontSize = fs;
            float w = Measure(s, size);
            float lx = al == 1 ? x - w / 2 : al == 2 ? x - w : x;
            c.a *= Alpha; style.normal.textColor = c;
            GUI.Label(new Rect(Mathf.Round(OX + lx * S), Mathf.Round(OY + (y - size * 0.08f) * S), w * S + fs, fs * 2), s, style);
        }
        public static void Text(string s, float x, float y, string hex = "#ffffff", float size = 10, int al = 0) => Text(s, x, y, Hex(hex), size, al);

        /// <summary>ふちどり文字</summary>
        public static void TextOutline(string s, float x, float y, string hex, float size, int al, string edge = "#18161f", float r = 1.5f)
        {
            var ec = Hex(edge);
            for (int i = 0; i < 8; i++) { float an = i * Mathf.PI / 4; Text(s, x + Mathf.Cos(an) * r, y + Mathf.Sin(an) * r, ec, size, al); }
            Text(s, x, y, Hex(hex), size, al);
        }

        /// <summary>まど (こい青 + 白いふち)</summary>
        public static void Box(float x, float y, float w, float h)
        {
            var bg = new Color(8 / 255f, 12 / 255f, 40 / 255f, 0.92f);
            Rect(x + 1, y, w - 2, h, bg); Rect(x, y + 1, 1, h - 2, bg); Rect(x + w - 1, y + 1, 1, h - 2, bg);
            Frame(x + 1.5f, y + 1.5f, w - 3, h - 3, Color.white, 1);
        }
        public static void Frame(float x, float y, float w, float h, Color c, float t)
        {
            Rect(x, y, w, t, c); Rect(x, y + h - t, w, t, c); Rect(x, y + t, t, h - 2 * t, c); Rect(x + w - t, y + t, t, h - 2 * t, c);
        }

        /// <summary>たてのグラデーション</summary>
        public static void VGrad(float x, float y, float w, float h, string top, string bottom)
        {
            var k = top + bottom;
            if (!gradCache.TryGetValue(k, out var t))
            {
                t = new Texture2D(1, 64) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                Color a = Hex(top), b = Hex(bottom);
                for (int i = 0; i < 64; i++) t.SetPixel(0, i, Color.Lerp(b, a, i / 63f));
                t.Apply(); gradCache[k] = t;
            }
            Img(t, 0, 0, 1, 64, x, y, w, h);
        }
    }
}
