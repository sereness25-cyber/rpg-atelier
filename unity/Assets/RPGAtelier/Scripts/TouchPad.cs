// RPGアトリエ for Unity — スマホの 画面パッド (すけて かさなる 十字キーと A・B)。
// Web版 (app.css の #pad) と おなじ: 大きさ (padS) と こさ (padA) を 設定で かえられる。
using System.Collections.Generic;
using UnityEngine;

namespace RPGAtelier
{
    public partial class RpgEngine
    {
        static bool TouchOn => Application.isMobilePlatform;
        static Texture2D circleTex;
        float PadScale => P == null ? 1 : P["padS"].S == "s" ? 0.8f : P["padS"].S == "l" ? 1.25f : 1f;
        float PadAlpha => P == null || !P.Has("padA") || P["padA"].IsNull ? 0.55f : Mathf.Clamp(P["padA"].I, 15, 100) / 100f;
        float PadU => Mathf.Min(Screen.width, Screen.height) / 390f;
        static bool Portrait => Screen.height > Screen.width;
        // たて向きで パッドが しめる 下の 高さ (この ぶん ゲームを 上に よせる)
        float PadZone => TouchOn && Portrait ? (64 + 170 * PadScale) * PadU : 0;
        Rect DpadR { get { float u = PadU, s = 160 * u * PadScale; return Portrait ? new Rect(18 * u, Screen.height - 64 * u - s, s, s) : new Rect(16 * u, (Screen.height - s) / 2, s, s); } }
        Rect BtnR(bool a)
        {
            float u = PadU, d = 74 * u * PadScale, gap = 14 * u;
            if (Portrait) { float x = Screen.width - 18 * u - d - (a ? 0 : d + gap), y = Screen.height - 64 * u - d - (a ? 40 * u : 0); return new Rect(x, y, d, d); }
            float lx = Screen.width - 16 * u - d - (a ? 0 : 30 * u), ly = Screen.height / 2f + (a ? -d - 9 * u : 9 * u); return new Rect(lx, ly, d, d);
        }
        void ReadTouch(HashSet<string> now)
        {
            if (!TouchOn) return;
            var dp = DpadR;
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i); if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) continue;
                var p = new Vector2(t.position.x, Screen.height - t.position.y);
                if (dp.Contains(p)) { var c = p - dp.center; if (c.magnitude < dp.width * 0.12f) continue; now.Add(Mathf.Abs(c.x) > Mathf.Abs(c.y) ? (c.x < 0 ? "left" : "right") : (c.y < 0 ? "up" : "down")); }
                else if (BtnR(true).Contains(p)) now.Add("a");
                else if (BtnR(false).Contains(p)) now.Add("b");
            }
        }
        void DrawTouchPad()
        {
            if (!TouchOn) return;
            if (circleTex == null) { int n = 64; circleTex = new Texture2D(n, n); for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)); circleTex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(n / 2f - d))); } circleTex.Apply(); }
            float al = PadAlpha; var dp = DpadR; float t3 = dp.width / 3;
            GUI.color = new Color(0.17f, 0.18f, 0.24f, al);
            GUI.DrawTexture(new Rect(dp.x + t3, dp.y, t3, dp.height), Texture2D.whiteTexture); GUI.DrawTexture(new Rect(dp.x, dp.y + t3, dp.width, t3), Texture2D.whiteTexture);
            var st = new GUIStyle { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(t3 * 0.4f) }; st.normal.textColor = new Color(0.54f, 0.55f, 0.67f, al);
            GUI.color = Color.white;
            GUI.Label(new Rect(dp.x + t3, dp.y, t3, t3), "▲", st); GUI.Label(new Rect(dp.x + t3, dp.y + 2 * t3, t3, t3), "▼", st); GUI.Label(new Rect(dp.x, dp.y + t3, t3, t3), "◀", st); GUI.Label(new Rect(dp.x + 2 * t3, dp.y + t3, t3, t3), "▶", st);
            foreach (var a in new[] { true, false })
            {
                var r = BtnR(a); bool on = held.Contains(a ? "a" : "b"); float k = on ? Mathf.Min(1, al + 0.25f) : al;
                GUI.color = a ? new Color(0.88f, 0.27f, 0.35f, k) : new Color(0.23f, 0.42f, 0.82f, k); GUI.DrawTexture(r, circleTex);
                var bs = new GUIStyle { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(r.height * 0.35f), font = Gfx.Font }; bs.normal.textColor = new Color(1, 1, 1, k);
                GUI.color = Color.white; GUI.Label(r, a ? "A" : "B", bs);
            }
            GUI.color = Color.white;
        }
    }
}
