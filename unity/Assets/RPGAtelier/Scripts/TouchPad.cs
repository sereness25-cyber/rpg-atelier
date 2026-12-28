// RPGスタジオ for Unity — スマホの 画面パッド (すけて かさなる 十字キーと A・B)。
// Web版 (app.css の #pad) と おなじ: 大きさ (padS) と こさ (padA) を 設定で かえられる。
using System.Collections.Generic;
using UnityEngine;

namespace RPGAtelier
{
    public partial class RpgEngine
    {
        static bool TouchOn => Application.isMobilePlatform;
        bool VPad => TouchOn && P != null && P["vpad"].B && P["padType"].S == "dpad";   // 十字キーと A・B
        bool Stick => TouchOn && P != null && P["vpad"].B && P["padType"].S != "dpad";
        string StickBtn => P == null ? "" : P.Has("stickBtn") ? P["stickBtn"].S : P["stickA"].B ? "a" : "";   // スティックの ときの ボタン: "" / a / ab
        float BtnScale => P == null ? 1 : P["btnS"].S == "s" ? 0.8f : P["btnS"].S == "l" ? 1.25f : P["btnS"].S == "xl" ? 1.5f : P.Has("btnS") ? 1f : PadScale;   // どこでも スティック (さわった ところに 出る)
        int stkId = -1; Vector2 stkO, stkP; int stkDir = -1; bool stkMv;
        static Texture2D circleTex;
        float PadScale => P == null ? 1 : P["padS"].S == "s" ? 0.8f : P["padS"].S == "l" ? 1.25f : 1f;
        float PadAlpha => P == null || !P.Has("padA") || P["padA"].IsNull ? 0.55f : Mathf.Clamp(P["padA"].I, 15, 100) / 100f;
        float PadU => Mathf.Min(Screen.width, Screen.height) / 390f;
        static bool Portrait => Screen.height > Screen.width;
        // たて向きで パッドが しめる 下の 高さ (この ぶん ゲームを 上に よせる)
        float PadZone => TouchOn && Portrait ? (VPad ? (64 + Mathf.Max(160 * PadScale, 74 * BtnScale + 40) + 10) * PadU : Stick && StickBtn != "" ? (64 + 74 * BtnScale + (StickBtn == "ab" ? 40 : 0) + 10) * PadU : 76 * PadU) : 0;
        Rect DpadR { get { float u = PadU, s = 160 * u * PadScale; return Portrait ? new Rect(18 * u, Screen.height - 64 * u - s, s, s) : new Rect(16 * u, (Screen.height - s) / 2, s, s); } }
        Rect BtnR(bool a)
        {
            float u = PadU, d = 74 * u * BtnScale, gap = 14 * u; bool lift = !(Stick && StickBtn == "a");
            if (Portrait) { float x = Screen.width - 18 * u - d - (a ? 0 : d + gap), y = Screen.height - 64 * u - d - (a && lift ? 40 * u : 0); return new Rect(x, y, d, d); }
            float lx = Screen.width - 16 * u - d - (a ? 0 : 30 * u), ly = Screen.height / 2f + (a ? -d - 9 * u : 9 * u); return new Rect(lx, ly, d, d);
        }
        void ReadTouch(HashSet<string> now)
        {
            if (Stick && stkId >= 0)
            {
                for (int i = 0; i < Input.touchCount; i++) { var t = Input.GetTouch(i); if (t.fingerId == stkId) stkP = new Vector2(t.position.x, Screen.height - t.position.y); }
                var dv = stkP - stkO; float dd = dv.magnitude;
                if (dd > 16 * PadU) { stkDir = Mathf.Abs(dv.x) > Mathf.Abs(dv.y) ? (dv.x < 0 ? 1 : 2) : (dv.y < 0 ? 3 : 0); stkMv = true; tpath.Clear(); tgoal = null; } else if (dd < 8 * PadU) stkDir = -1;
                if (stkDir >= 0) now.Add(new[] { "down", "left", "right", "up" }[stkDir]);
            }
            if (Stick && StickBtn != "")
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    var t = Input.GetTouch(i); if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) continue;
                    var p = new Vector2(t.position.x, Screen.height - t.position.y);
                    if (BtnR(true).Contains(p)) now.Add("a"); else if (StickBtn == "ab" && BtnR(false).Contains(p)) now.Add("b");
                }
            }
            if (!VPad) return;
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
            if (!VPad) { DrawMenuBtn(); if (Stick && stkId >= 0) DrawStick(); if (Stick && StickBtn != "") DrawBtns(StickBtn == "ab"); return; }
            if (circleTex == null) { int n = 64; circleTex = new Texture2D(n, n); for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)); circleTex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(n / 2f - d))); } circleTex.Apply(); }
            float al = PadAlpha; var dp = DpadR; float t3 = dp.width / 3;
            GUI.color = new Color(0.17f, 0.18f, 0.24f, al);
            GUI.DrawTexture(new Rect(dp.x + t3, dp.y, t3, dp.height), Texture2D.whiteTexture); GUI.DrawTexture(new Rect(dp.x, dp.y + t3, dp.width, t3), Texture2D.whiteTexture);
            var st = new GUIStyle { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(t3 * 0.4f) }; st.normal.textColor = new Color(0.54f, 0.55f, 0.67f, al);
            GUI.color = Color.white;
            GUI.Label(new Rect(dp.x + t3, dp.y, t3, t3), "▲", st); GUI.Label(new Rect(dp.x + t3, dp.y + 2 * t3, t3, t3), "▼", st); GUI.Label(new Rect(dp.x, dp.y + t3, t3, t3), "◀", st); GUI.Label(new Rect(dp.x + 2 * t3, dp.y + t3, t3, t3), "▶", st);
            DrawBtns(true);
            GUI.color = Color.white;
        }
    
        // ---------- さわって あそぶ (画面パッドが オフの とき) ----------
        float camXs, camYs; readonly List<int> tpath = new List<int>(); Vector3Int? tgoal;   // z = 1 なら ついたら しらべる
        readonly Dictionary<int, (Vector2 p, float t, bool mv, bool lp)> tch = new Dictionary<int, (Vector2, float, bool, bool)>(); bool tch2;
        Rect MenuBtnR { get { float u = PadU, d = 48 * u; return new Rect(Screen.width - 14 * u - d, Screen.height - 22 * u - d, d, d); } }
        void DrawMenuBtn()
        {
            if (circleTex == null) return; var r = MenuBtnR; GUI.color = new Color(0, 0, 0, 0.55f); GUI.DrawTexture(r, circleTex); GUI.color = Color.white;
            var bs = new GUIStyle { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(r.height * 0.5f) }; bs.normal.textColor = Color.white; GUI.Label(r, "≡", bs);
        }
        void Press(string k) { Down(k); Up(k); }
        void DrawBtns(bool withB)
        {
            if (circleTex == null) MakeCircle();
            foreach (var a in withB ? new[] { true, false } : new[] { true })
            {
                var r = BtnR(a); bool on = held.Contains(a ? "a" : "b"); float al = PadAlpha, k = on ? Mathf.Min(1, al + 0.25f) : al;
                GUI.color = a ? new Color(0.88f, 0.27f, 0.35f, k) : new Color(0.23f, 0.42f, 0.82f, k); GUI.DrawTexture(r, circleTex);
                var bs = new GUIStyle { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(r.height * 0.35f), font = Gfx.Font }; bs.normal.textColor = new Color(1, 1, 1, k);
                GUI.color = Color.white; GUI.Label(r, a ? "A" : "B", bs);
            }
            GUI.color = Color.white;
        }
        void MakeCircle() { int n = 64; circleTex = new Texture2D(n, n); for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)); circleTex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(n / 2f - d))); } circleTex.Apply(); }
        void DrawStick()
        {
            if (circleTex == null) return; float u = PadU * PadScale, R = 55 * u, al = Mathf.Min(1, PadAlpha + 0.3f);
            GUI.color = new Color(1, 1, 1, al * 0.35f); GUI.DrawTexture(new Rect(stkO.x - R, stkO.y - R, R * 2, R * 2), circleTex);
            var dv = stkP - stkO; float lim = 34 * u; if (dv.magnitude > lim) dv = dv.normalized * lim; float r = 24 * u;
            GUI.color = new Color(0.9f, 0.93f, 1f, al); GUI.DrawTexture(new Rect(stkO.x + dv.x - r, stkO.y + dv.y - r, r * 2, r * 2), circleTex); GUI.color = Color.white;
        }
        float pendA = -1;
        // ---------- ⏩ はやおくり・AUTO・SAVE ボタン (Web版と おなじ。キーボードの C / Tab / Q・L でも できる) ----------
        // たて向きは 左下、よこ向きは 右上に ならぶ。SAVE は タップで クイックセーブ、長おしで クイックロード
        static readonly string[] QB = { "fast", "auto", "msg", "log", "save" };
        bool QbOn(int i) => P != null && (i == 2 ? !(P["noAmsg"].B && P["noSkip"].B) : !P[new[] { "noFast", "noAuto", "noAmsg", "noLog", "noQuick" }[i]].B);
        Rect QbR(int i)
        {
            float u = PadU, d = 36 * u, off = (14 + 46 * i) * u;
            return Portrait ? new Rect(off, Screen.height - 26 * u - d, d, d) : new Rect(Screen.width - off - d, 10 * u, d, d);
        }
        int QbAt(Vector2 p) { for (int i = 0; i < QB.Length; i++) if (QbOn(i) && QbR(i).Contains(p)) return i == 4 && mode == "battle" ? -2 : i; return -1; }   // 戦闘中の SAVE は おせない (-2 = さわっても なにも しない)
        int qbDown = -1; float qbT; bool qbLong;
        void ReadQuickBtns()
        {
            var p = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
            if (Input.GetMouseButtonDown(0)) { qbDown = QbAt(p); qbT = Time.unscaledTime; qbLong = false; }
            if (qbDown == 4 && !qbLong && Input.GetMouseButton(0) && Time.unscaledTime - qbT > 0.6f) { qbLong = true; Quick("load"); }
            if (qbDown == 2 && !qbLong && Input.GetMouseButton(0) && Time.unscaledTime - qbT > 0.35f && !P["noSkip"].B) { qbLong = true; skipHold = true; }
            if (skipHold && !Input.GetMouseButton(0)) skipHold = false;
            if (Input.GetMouseButtonUp(0) && qbDown >= 0)
            {
                int i = qbDown; qbDown = -1;
                if (QbAt(p) == i && !qbLong) { if (i == 0) ToggleFast(); else if (i == 1) ToggleAuto(); else if (i == 2) { if (!P["noAmsg"].B) ToggleAmsg(); } else if (i == 3) ToggleLog(); else Quick("save"); }
            }
        }
        void DrawQuickBtns()
        {
            if (P == null || !alive) return; if (circleTex == null) MakeCircle();
            for (int i = 0; i < QB.Length; i++)
            {
                if (!QbOn(i)) continue; var r = QbR(i); bool on = i == 0 ? fast : i == 1 ? autoBat : i == 2 ? AmsgOn || skipHold : i == 3 ? logU != null : qbDown == 4;
                GUI.color = on ? (i == 1 ? new Color(0.55f, 1f, 0.6f, 0.6f) : i == 2 ? new Color(0.55f, 0.85f, 1f, 0.6f) : new Color(1f, 0.9f, 0.5f, 0.55f)) : new Color(1, 1, 1, 0.13f); GUI.DrawTexture(r, circleTex);
                var bs = new GUIStyle { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = Mathf.RoundToInt(r.height * (i == 0 ? 0.36f : 0.25f)) }; if (i > 0) bs.font = Gfx.Font;
                bs.normal.textColor = on ? Color.black : new Color(1, 1, 1, i == 4 && mode == "battle" ? 0.25f : 0.8f); GUI.color = Color.white;
                GUI.Label(r, new[] { "▶▶", "AUTO", "MSG", "LOG", "SAVE" }[i], bs);
            }
            GUI.color = Color.white;
        }
        void ReadGesture()
        {
            if (pendA > 0 && Time.unscaledTime >= pendA) { pendA = -1; Press("a"); }
            if (!TouchOn || VPad) return;
            if (circleTex == null) MakeCircle();
            if (circleTex == null) { int n = 64; circleTex = new Texture2D(n, n); for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)); circleTex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(n / 2f - d))); } circleTex.Apply(); }
            float now = Time.unscaledTime;
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i); var p = new Vector2(t.position.x, Screen.height - t.position.y);
                if (t.phase == TouchPhase.Began)
                {
                    if (QbAt(p) != -1) continue;   // ⏩・AUTO・SAVE ボタンは ReadQuickBtns で
                    if (MenuBtnR.Contains(p)) { Press("b"); continue; }
                    if (Stick && StickBtn != "" && (BtnR(true).Contains(p) || StickBtn == "ab" && BtnR(false).Contains(p))) continue;
                    if (Stick && tch.Count == 0) { stkId = t.fingerId; stkO = stkP = p; stkDir = -1; stkMv = false; }
                    tch[t.fingerId] = (p, now, false, false); if (tch.Count == 2) { tch2 = true; Press("b"); }
                }
                else if (!tch.TryGetValue(t.fingerId, out var s0)) continue;
                else if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary)
                {
                    if (Vector2.Distance(p, s0.p) > 14 * PadU) s0.mv = true;
                    if (!s0.mv && !s0.lp && now - s0.t > 0.55f && tch.Count == 1) { s0.lp = true; Press("b"); }
                    tch[t.fingerId] = s0;
                }
                else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                {
                    if (t.fingerId == stkId) { bool was = stkMv; stkId = -1; stkDir = -1; stkMv = false; if (was) { tch.Remove(t.fingerId); continue; } }
                    tch.Remove(t.fingerId); if (tch2) { if (tch.Count == 0) tch2 = false; continue; } if (s0.lp || t.phase == TouchPhase.Canceled) continue;
                    var dv = p - s0.p;
                    if (dv.magnitude > 24 * PadU) { int d = Mathf.Abs(dv.x) > Mathf.Abs(dv.y) ? (dv.x < 0 ? 1 : 2) : (dv.y < 0 ? 3 : 0); if (mode == "map" && !busy && UI.Count == 0 && waiters.Count == 0) { tpath.Clear(); tpath.Add(d); tgoal = null; } else Press(new[] { "down", "left", "right", "up" }[d]); continue; }
                    TapAt((p.x - Gfx.OX) / Gfx.S, (p.y - Gfx.OY) / Gfx.S);
                }
            }
        }
        void TapAt(float px, float py)
        {
            var top = UI.Count > 0 ? UI[UI.Count - 1] : null;
            if (waiters.Count > 0 || UI.Count > 0 || busy || mode != "map")
            {
                if (top != null && top.hit != null && waiters.Count > 0) { int r = top.hit(px, py); if (r == -3) { Press("right"); return; } if (r == -4) { Press("left"); return; } if (r >= 0) { top.pick?.Invoke(r); top.fl = Time.unscaledTime; pendA = Time.unscaledTime + 0.12f; return; } if (r == -2) { Press("b"); return; } return; }
                Press("a"); return;
            }
            if (map == null) return;
            int tx = Mathf.FloorToInt((px + camXs) / TS), ty = Mathf.FloorToInt((py + camYs) / TS), mw = map["w"].I, mh = map["h"].I;
            if (tx < 0 || ty < 0 || tx >= mw || ty >= mh) return;
            if (tx == pl.x && ty == pl.y) { MapKey("a"); return; }
            bool target = EvAt(tx, ty).Count > 0 || !Pass(tx, ty, null), near = Mathf.Abs(tx - pl.x) + Mathf.Abs(ty - pl.y) == 1;
            if (near && target) { tpath.Clear(); tgoal = new Vector3Int(tx, ty, 1); return; }
            var prev = new Dictionary<int, int> { [pl.y * mw + pl.x] = -1 }; var q = new List<Vector2Int> { new Vector2Int(pl.x, pl.y) }; Vector2Int? end = null;
            bool IsG(int x, int y) => target ? Mathf.Abs(x - tx) + Mathf.Abs(y - ty) == 1 : x == tx && y == ty;
            for (int qi = 0; qi < q.Count && qi < 4000; qi++)
            {
                var c = q[qi]; if (IsG(c.x, c.y)) { end = c; break; }
                for (int d = 0; d < 4; d++) { int nx = c.x + DX[d], ny = c.y + DY[d], k = ny * mw + nx; if (nx < 0 || ny < 0 || nx >= mw || ny >= mh || prev.ContainsKey(k) || !Pass(nx, ny, null)) continue; prev[k] = d; q.Add(new Vector2Int(nx, ny)); }
            }
            if (end == null) { AU.SE("buzz"); return; }
            tpath.Clear(); int ex = end.Value.x, ey = end.Value.y;
            while (!(ex == pl.x && ey == pl.y)) { int d = prev[ey * mw + ex]; tpath.Insert(0, d); ex -= DX[d]; ey -= DY[d]; }
            tgoal = new Vector3Int(tx, ty, target ? 1 : 0);
        }
    }
}
