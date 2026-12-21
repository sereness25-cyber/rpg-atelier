// RPGアトリエ for Unity — 写真を ゲーム用の絵にする (Webアプリの pixelize / faceFromImg と おなじ)
using System;
using System.Collections.Generic;
using UnityEngine;

namespace RPGAtelier.Tools
{
    public static class ImageTools
    {
        // 上から下の じゅんの ピクセル
        static Color32[] TopDown(Texture2D t)
        {
            var p = t.GetPixels32(); int w = t.width, h = t.height; var r = new Color32[p.Length];
            for (int y = 0; y < h; y++) Array.Copy(p, (h - 1 - y) * w, r, y * w, w); return r;
        }
        static Texture2D FromTopDown(Color32[] p, int w, int h, FilterMode fm)
        {
            var r = new Color32[p.Length]; for (int y = 0; y < h; y++) Array.Copy(p, y * w, r, (h - 1 - y) * w, w);
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = fm, wrapMode = TextureWrapMode.Clamp }; t.SetPixels32(r); t.Apply(); return t;
        }
        /// <summary>(sx,sy,sw,sh) を ow×oh に なめらかに 縮める (上から下)</summary>
        static Color32[] Resample(Color32[] src, int w, int h, double sx, double sy, double sw, double sh, int ow, int oh)
        {
            var o = new Color32[ow * oh];
            for (int y = 0; y < oh; y++) for (int x = 0; x < ow; x++)
                {
                    int x0 = (int)(sx + x * sw / ow), x1 = Math.Max(x0 + 1, (int)(sx + (x + 1) * sw / ow)), y0 = (int)(sy + y * sh / oh), y1 = Math.Max(y0 + 1, (int)(sy + (y + 1) * sh / oh));
                    double r = 0, g = 0, b = 0, a = 0; int n = 0;
                    for (int yy = y0; yy < Math.Min(h, y1); yy++) for (int xx = x0; xx < Math.Min(w, x1); xx++) { var c = src[yy * w + xx]; r += c.r * c.a; g += c.g * c.a; b += c.b * c.a; a += c.a; n++; }
                    o[y * ow + x] = a > 0 ? new Color32((byte)(r / a), (byte)(g / a), (byte)(b / a), (byte)(a / Math.Max(1, n))) : new Color32(0, 0, 0, 0);
                }
            return o;
        }
        /// <summary>写真 → ドット絵 (まんなかを正方形に切って size×size。cut=背景を消す)</summary>
        public static Texture2D Pixelize(Texture2D img, int size, bool cut)
        {
            var src = TopDown(img); int w = img.width, h = img.height, s = Math.Min(w, h);
            var p = Resample(src, w, h, (w - s) / 2.0, (h - s) / 2.0, s, s, size, size);
            for (int i = 0; i < p.Length; i++) { var c = p[i]; p[i] = new Color32(Q(c.r), Q(c.g), Q(c.b), c.a); }
            if (cut)
            {
                int W = size; var seen = new bool[W * W]; var st = new Stack<int>(new[] { 0, W - 1, W * W - 1, W * (W - 1) });
                var bas = new List<Color32> { p[0], p[W - 1], p[W * W - 1], p[W * (W - 1)] };
                bool Near(int i) { foreach (var b in bas) if (Math.Abs(p[i].r - b.r) + Math.Abs(p[i].g - b.g) + Math.Abs(p[i].b - b.b) < 90) return true; return false; }
                while (st.Count > 0)
                {
                    int i = st.Pop(); if (seen[i] || !Near(i)) continue; seen[i] = true; p[i].a = 0; int X = i % W, Y = i / W;
                    if (X > 0) st.Push(i - 1); if (X < W - 1) st.Push(i + 1); if (Y > 0) st.Push(i - W); if (Y < W - 1) st.Push(i + W);
                }
                Outline(p, W, W);
            }
            return FromTopDown(p, size, size, FilterMode.Point);
        }
        static byte Q(byte v) => (byte)Math.Min(255, Math.Round(v / 36.0, MidpointRounding.AwayFromZero) * 36);
        static void Outline(Color32[] p, int w, int h)
        {
            var add = new List<int>(); bool A(int i) => p[i].a > 40; var col = new Color32(0x18, 0x16, 0x1f, 255);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                {
                    int i = y * w + x; if (A(i)) continue;
                    if ((x > 0 && A(i - 1)) || (x < w - 1 && A(i + 1)) || (y > 0 && A(i - w)) || (y < h - 1 && A(i + w))) add.Add(i);
                }
            foreach (var i in add) p[i] = col;
        }
        /// <summary>敵の絵: イラストのまま 256×256 (下 そろえ)。cut=まわりの 背景を けす</summary>
        public static Texture2D Illust(Texture2D img, bool cut, int S = 256)
        {
            int iw = img.width, ih = img.height; double k0 = Math.Min(1, 512.0 / Math.Max(iw, ih)); int w = Math.Max(1, (int)Math.Round(iw * k0)), h = Math.Max(1, (int)Math.Round(ih * k0));
            var p = Resample(TopDown(img), iw, ih, 0, 0, iw, ih, w, h);
            if (cut)
            {
                var seen = new bool[w * h]; var st = new Stack<int>(new[] { 0, w - 1, w * h - 1, w * (h - 1) });
                var bas = new List<Color32> { p[0], p[w - 1], p[w * h - 1], p[w * (h - 1)] };
                bool Near(int i) { if (p[i].a < 20) return true; foreach (var b in bas) if (Math.Abs(p[i].r - b.r) + Math.Abs(p[i].g - b.g) + Math.Abs(p[i].b - b.b) < 60) return true; return false; }
                while (st.Count > 0)
                {
                    int i = st.Pop(); if (seen[i] || !Near(i)) continue; seen[i] = true; p[i].a = 0; int X = i % w, Y = i / w;
                    if (X > 0) st.Push(i - 1); if (X < w - 1) st.Push(i + 1); if (Y > 0) st.Push(i - w); if (Y < h - 1) st.Push(i + w);
                }
            }
            int l = w, t = h, r = -1, bt = -1;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (p[y * w + x].a > 20) { if (x < l) l = x; if (x > r) r = x; if (y < t) t = y; if (y > bt) bt = y; }
            if (r < 0) { l = 0; t = 0; r = w - 1; bt = h - 1; }
            int cw = r - l + 1, ch = bt - t + 1; double k = (S - 12.0) / Math.Max(cw, ch); int ow = Math.Max(1, (int)Math.Round(cw * k)), oh = Math.Max(1, (int)Math.Round(ch * k));
            var part = Resample(p, w, h, l, t, cw, ch, ow, oh); var o = new Color32[S * S]; int ox = (S - ow) / 2, oy = S - 6 - oh;
            for (int y = 0; y < oh; y++) Array.Copy(part, y * ow, o, (oy + y) * S + ox, ow);
            return FromTopDown(o, S, S, FilterMode.Bilinear);
        }
        /// <summary>顔: まんなかを正方形に切って 160×160</summary>
        public static Texture2D Face(Texture2D img)
        {
            var src = TopDown(img); int w = img.width, h = img.height, s = Math.Min(w, h);
            return FromTopDown(Resample(src, w, h, (w - s) / 2.0, (h - s) / 2.0, s, s, 160, 160), 160, 160, FilterMode.Bilinear);
        }
        /// <summary>ピクチャ: 長い辺を 480 までに</summary>
        public static Texture2D Picture(Texture2D img)
        {
            int w = img.width, h = img.height; double k = Math.Min(1, 480.0 / Math.Max(w, h)); if (k >= 1) return img;
            int ow = (int)Math.Round(w * k), oh = (int)Math.Round(h * k);
            return FromTopDown(Resample(TopDown(img), w, h, 0, 0, w, h, ow, oh), ow, oh, FilterMode.Bilinear);
        }
    }
}
