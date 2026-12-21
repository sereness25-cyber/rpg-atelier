// RPGアトリエ for Unity — 敵のドット絵を 色つきで作る (data.js の ENEMY_ART と おなじ絵)
using System;
using UnityEngine;

namespace RPGAtelier
{
    public static class EnemyArt
    {
        public static readonly string[] Keys = { "slime", "bat", "ghost", "snake", "goblin", "skeleton", "wolf", "golem", "mage", "dragon", "plant", "eye" };
        public static readonly string[] Names = { "スライム", "コウモリ", "おばけ", "ヘビ", "ゴブリン", "ほね戦士", "オオカミ", "ゴーレム", "やみの魔法使い", "ドラゴン", "人くい草", "目玉" };
        const int N = 32;

        class Cv
        {
            public Color32[] px = new Color32[N * N];
            public void R(double x, double y, double w, double h, string col)
            {
                var c = Hex(col);
                int x0 = (int)Math.Round(x), y0 = (int)Math.Round(y), x1 = (int)Math.Round(x + w), y1 = (int)Math.Round(y + h);
                for (int yy = Math.Max(0, y0); yy < Math.Min(N, y1); yy++) for (int xx = Math.Max(0, x0); xx < Math.Min(N, x1); xx++) px[yy * N + xx] = c;
            }
            public void Disc(double cx, double cy, double r, string col, double sy = 1)
            {
                for (int y = (int)Math.Floor(cy - r * sy); y <= cy + r * sy; y++)
                    for (int x = (int)Math.Floor(cx - r); x <= cx + r; x++)
                    {
                        double dx = x + 0.5 - cx, dy = (y + 0.5 - cy) / sy;
                        if (dx * dx + dy * dy <= r * r) R(x, y, 1, 1, col);
                    }
            }
            public void Eyes(int x1, int x2, int y, string col = "#ffffff", string p = "#18161f")
            { R(x1, y, 3, 3, col); R(x2, y, 3, 3, col); R(x1 + 1, y + 1, 2, 2, p); R(x2 + 1, y + 1, 2, 2, p); }
            public void Outline(string col = "#18161f")
            {
                var c = Hex(col); var add = new System.Collections.Generic.List<int>();
                bool A(int i) => px[i].a > 40;
                for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                    {
                        int i = y * N + x; if (A(i)) continue;
                        if ((x > 0 && A(i - 1)) || (x < N - 1 && A(i + 1)) || (y > 0 && A(i - N)) || (y < N - 1 && A(i + N))) add.Add(i);
                    }
                foreach (var i in add) px[i] = c;
            }
        }
        static Color32 Hex(string h)
        {
            h = h.TrimStart('#'); if (h.Length == 3) h = string.Concat(h[0], h[0], h[1], h[1], h[2], h[2]);
            int n = Convert.ToInt32(h, 16); return new Color32((byte)(n >> 16), (byte)((n >> 8) & 255), (byte)(n & 255), 255);
        }
        public static string Shade(string hex, double k)
        {
            int n = Convert.ToInt32(hex.TrimStart('#'), 16);
            int F(int v) => (int)Math.Max(0, Math.Min(255, Math.Floor(v * k + 0.5)));
            return "#" + F(n >> 16).ToString("x2") + F((n >> 8) & 255).ToString("x2") + F(n & 255).ToString("x2");
        }

        /// <summary>32x32 の絵 (上下は Unity むき)</summary>
        public static Texture2D Make(string art, string col)
        {
            var px = Pixels(art, col);
            var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var flip = new Color32[N * N];
            for (int y = 0; y < N; y++) Array.Copy(px, y * N, flip, (N - 1 - y) * N, N);
            t.SetPixels32(flip); t.Apply(); return t;
        }
        /// <summary>32x32 の 色 (上から下へ)</summary>
        public static Color32[] Pixels(string art, string col)
        {
            if (string.IsNullOrEmpty(col) || col[0] != '#' || col.Length != 7) col = "#4ab0e0";
            var c = new Cv(); string k = col;
            switch (art)
            {
                default:
                    c.Disc(16, 21, 11, k, 0.75); c.Disc(16, 14, 5, k); c.R(15, 6, 2, 4, k); c.Disc(11, 17, 2.5, Shade(k, 1.35)); c.Eyes(10, 19, 18); c.R(13, 24, 6, 1, "#18161f"); break;
                case "bat":
                    for (int i = 0; i < 12; i++) { c.R(4 + i, 10 + Math.Abs(i - 6) / 2, 1, (int)(10 - i / 2.0), k); c.R(27 - i, 10 + Math.Abs(i - 6) / 2, 1, (int)(10 - i / 2.0), k); }
                    c.Disc(16, 15, 6, Shade(k, 0.8)); c.R(11, 7, 2, 4, Shade(k, 0.8)); c.R(19, 7, 2, 4, Shade(k, 0.8)); c.Eyes(12, 17, 13, "#ffe040", "#c02020"); c.R(14, 19, 1, 2, "#ffffff"); c.R(17, 19, 1, 2, "#ffffff"); break;
                case "ghost":
                    c.Disc(16, 13, 10, k); c.R(6, 13, 20, 12, k); for (int i = 0; i < 4; i++) c.Disc(8.5 + i * 5, 25, 2.5, k);
                    c.R(11, 11, 3, 5, "#18161f"); c.R(18, 11, 3, 5, "#18161f"); c.Disc(16, 20, 2, "#18161f"); c.Disc(10, 8, 2, Shade(k, 1.2)); break;
                case "snake":
                    for (int i = 0; i < 20; i++) c.Disc(6 + i, 24 - Math.Sin(i / 3.0) * 4, 3, i % 4 < 2 ? k : Shade(k, 0.8));
                    c.Disc(24, 10, 6, k); c.R(21, 8, 2, 2, "#ffe040"); c.R(26, 8, 2, 2, "#ffe040"); c.R(24, 15, 1, 4, "#e03050"); break;
                case "goblin":
                    c.R(10, 18, 12, 9, "#7a5a3a"); c.R(11, 27, 3, 4, k); c.R(18, 27, 3, 4, k); c.Disc(16, 12, 7, k); c.R(6, 9, 4, 3, k); c.R(22, 9, 4, 3, k);
                    c.Eyes(11, 18, 10, "#ffe040", "#18161f"); c.R(13, 16, 6, 1, "#18161f"); c.R(14, 16, 1, 2, "#ffffff"); c.R(23, 14, 2, 14, "#8a6a42"); c.R(22, 13, 4, 3, "#a0a0a8"); c.R(8, 19, 2, 6, k); break;
                case "skeleton":
                    c.Disc(16, 9, 6, "#ececec"); c.R(12, 7, 3, 3, "#18161f"); c.R(17, 7, 3, 3, "#18161f"); c.R(13, 13, 6, 2, "#ececec"); c.R(15, 15, 2, 10, "#ececec");
                    for (int y = 16; y < 23; y += 2) c.R(11, y, 10, 1, "#ececec");
                    c.R(12, 25, 2, 6, "#ececec"); c.R(18, 25, 2, 6, "#ececec"); c.R(24, 6, 2, 18, k); c.R(22, 20, 6, 2, "#8a6a42"); break;
                case "wolf":
                    c.Disc(14, 19, 8, k, 0.7); c.Disc(23, 13, 5, k); c.R(21, 6, 2, 4, k); c.R(25, 6, 2, 4, k); c.R(26, 14, 4, 3, k); c.R(8, 22, 3, 8, k); c.R(18, 22, 3, 8, k); c.R(3, 14, 6, 2, k);
                    c.R(22, 11, 2, 2, "#ffe040"); c.R(28, 16, 2, 1, "#18161f"); c.Disc(13, 17, 3, Shade(k, 1.25), 0.6); break;
                case "golem":
                    c.R(8, 10, 16, 14, k); c.R(11, 3, 10, 8, Shade(k, 1.15)); c.R(3, 11, 5, 12, k); c.R(24, 11, 5, 12, k); c.R(9, 24, 5, 7, Shade(k, 0.85)); c.R(18, 24, 5, 7, Shade(k, 0.85));
                    c.R(13, 6, 2, 2, "#ff5050"); c.R(17, 6, 2, 2, "#ff5050"); c.R(12, 14, 8, 1, Shade(k, 0.7)); c.R(15, 17, 1, 5, Shade(k, 0.7)); break;
                case "mage":
                    c.R(9, 13, 14, 16, k); c.R(7, 24, 18, 6, k); c.Disc(16, 10, 5, "#18161f"); c.R(13, 9, 2, 2, "#ff4040"); c.R(17, 9, 2, 2, "#ff4040"); c.R(8, 1, 16, 7, k); c.R(11, -1, 10, 3, k);
                    c.R(25, 6, 2, 22, "#8a6a42"); c.Disc(26, 5, 3, "#c060ff"); break;
                case "dragon":
                    c.Disc(14, 20, 9, k, 0.8); c.R(18, 6, 6, 14, k); c.Disc(24, 7, 5, k); c.R(27, 8, 4, 3, k); c.R(22, 1, 2, 4, "#eeeeee"); c.R(26, 1, 2, 4, "#eeeeee"); c.R(25, 5, 2, 2, "#ffe040");
                    for (int i = 0; i < 9; i++) c.R(1 + i, 4 + i, 1, 12 - i, Shade(k, 0.75));
                    c.R(6, 26, 3, 5, k); c.R(17, 26, 3, 5, k); c.Disc(12, 22, 4, Shade(k, 1.3), 0.7); for (int i = 0; i < 6; i++) c.R(2 + i, 22 + i / 2, 2, 2, k); break;
                case "plant":
                    c.R(15, 18, 2, 12, "#3a8a2a"); c.Disc(10, 25, 4, "#3a8a2a", 0.5); c.Disc(22, 25, 4, "#3a8a2a", 0.5); c.Disc(16, 11, 9, k); c.Disc(16, 13, 6, "#18161f", 0.6);
                    for (int i = 0; i < 5; i++) c.R(12 + i * 2, 9, 1, 2, "#ffffff"); c.Disc(11, 6, 2, Shade(k, 1.3)); break;
                case "eye":
                    c.Disc(16, 16, 11, "#f4f0f0"); c.Disc(16, 16, 6, k); c.Disc(16, 16, 3, "#18161f"); c.R(13, 13, 2, 2, "#ffffff"); for (int i = 0; i < 4; i++) c.R(4 + i * 7, 27, 2, 5, Shade(k, 0.8)); break;
            }
            c.Outline();
            return c.px;
        }
    }
}
