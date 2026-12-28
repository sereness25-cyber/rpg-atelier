// RPGスタジオ for Unity — 4/4: タイトル・セーブ・描く・毎フレームの動き
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace RPGAtelier
{
    public partial class RpgEngine
    {
        /* ---------- はじめる・おわる ---------- */
        /// <summary>atMap を わたすと タイトルを とばして その場所から はじめる (テストプレイ)</summary>
        public void StartGame(GameData g, string atMap = null, int ax = 0, int ay = 0)
        {
            G = g; icG = g; P = g.P; NormScope(); GoLoad(); autoBat = false; msgLog.Clear(); logU = null; lastE = -1; skipHold = false; ReadLoad(); alive = true; waiters.Clear(); timers.Clear(); held.Clear(); UI.Clear(); B = null; fadeA = 0; flashA = 0; mode = "title"; pic = null;
            battleOnly = false;
            if (Application.isMobilePlatform) Screen.orientation = P["orient"].S == "port" ? ScreenOrientation.Portrait : P["orient"].S == "land" ? ScreenOrientation.LandscapeLeft : ScreenOrientation.AutoRotation;
            if (atMap == "resume") { var rs = PlayerPrefs.GetString("RPGAtelier.resume", ""); int nl = rs.IndexOf('\n'); try { st = JV.Parse(rs.Substring(nl + 1)); } catch { st = NewGame(); } if (!P["maps"].Items.Any(m => m["id"].S == st["map"].S)) { st["map"] = P["start"]["map"].S; st["x"] = P["start"]["x"].I; st["y"] = P["start"]["y"].I; } fadeA = 1; Begin(st["map"].S, st["x"].I, st["y"].I); Guard(FadeTo(0, 300)); }
            else if (atMap != null && atMap.StartsWith("sim:")) { var q = atMap.Substring(4).Split('|'); var en = EN(q[0]); int nn = q.Length > 1 && int.TryParse(q[1], out var t1) ? t1 : 1; battleOnly = true; Guard(SimTest(Enumerable.Repeat(q[0], Math.Max(1, nn)).ToList(), en != null && en["big"].B, ay, ax, q.Length > 2 ? q[2] : "")); }
            else if (atMap != null && atMap.StartsWith("battle:")) { var q = atMap.Substring(7).Split('|'); var en = EN(q[0]); battleOnly = true; Guard(BattleTest(Enumerable.Repeat(q[0], Math.Max(1, ax)).ToList(), en != null && en["big"].B, ay)); }
            else if (atMap != null) { st = NewGame(); fadeA = 1; Begin(atMap, ax, ay); Guard(FadeTo(0, 300)); }
            else Guard(Title());
        }
        bool battleOnly;
        public void StopGame()
        {
            if (Application.isEditor && alive && !battleOnly && st != null && map != null && (mode == "map" || mode == "battle")) { try { var q = st.Clone(); q["map"] = map["id"].S; q["x"] = pl.x; q["y"] = pl.y; q["dir"] = pl.dir; PlayerPrefs.SetString("RPGAtelier.resume", G.dir + "\n" + q.ToJson()); PlayerPrefs.Save(); } catch { } }
            alive = false;
            var w = waiters.ToList(); waiters.Clear(); foreach (var x in w) x.tcs.TrySetException(new QuitException());
            var tm = timers.ToList(); timers.Clear(); foreach (var x in tm) x.Value.TrySetException(new QuitException());
            if (AU != null) AU.Stop(); repKey = null;
        }
        public bool Running => alive;
        void OnApplicationQuit() { if (alive) StopGame(); }

        /* ---------- タイトル・おわり ---------- */
        // セーブは 3つ まで (0ばんは まえからの ファイル = いままでの セーブも そのまま つかえる)
        const int NSLOT = 3;
        string SavePath(int i) => Path.Combine(Application.persistentDataPath, "saves", "rpgatelier-" + GameData.Safe(P["id"].S) + (i > 0 ? "-s" + i : "") + ".json");
        JV ReadSlot(int i) { try { var p = SavePath(i); if (!File.Exists(p)) return null; var d = JV.Parse(File.ReadAllText(p)); return d["party"].IsArr ? d : null; } catch { return null; } }
        void Save(int i)
        {
            st["slot"] = i;
            try { Directory.CreateDirectory(Path.GetDirectoryName(SavePath(i))); File.WriteAllText(SavePath(i), st.ToJson()); }
            catch (Exception e) { Debug.LogWarning("セーブできませんでした: " + e.Message); }
        }
        bool HasSave() { for (int i = 0; i <= NSLOT + 1; i++) if (ReadSlot(i) != null) return true; return false; }
        // クイックセーブ (Q) / クイックロード (L): マップで 自由に うごける ときだけ。5ばんめの ファイル (「クイック」)
        double qsT; string qsMsg = "";
        void QsNote(string s) { qsMsg = s; qsT = Now; }
        void Quick(string kind)
        {
            if (!alive || P == null || P["noQuick"].B) return; if (mode == "battle") { AU.SE("buzz"); return; }   // 戦闘中は クイックセーブ・ロード できない
            bool free = mode == "map" && !busy && UI.Count == 0 && waiters.Count == 0 && pl != null && !pl.moving;
            if (!free) { AU.SE("buzz"); QsNote(kind == "save" ? "いまは クイックセーブ できない" : "いまは クイックロード できない"); return; }
            if (kind == "save") { try { Directory.CreateDirectory(Path.GetDirectoryName(SavePath(4))); File.WriteAllText(SavePath(4), st.ToJson()); } catch (Exception e) { Debug.LogWarning("クイックセーブできませんでした: " + e.Message); } AU.SE("save"); QsNote("💾 クイックセーブ しました"); return; }
            var d = ReadSlot(4); if (d == null) { AU.SE("buzz"); QsNote("クイックセーブが ありません"); return; }
            Guard(QuickLoad(d));
        }
        async Task QuickLoad(JV d)
        {
            busy = true;
            try
            {
                if (!await AskYN("クイックセーブした ところから やりなおしますか？")) return;
                int sl = st["slot"].I; st = d; st["slot"] = sl; foreach (var key in new[] { "items", "sw", "self", "v" }) if (!st[key].IsObj) st[key] = JV.Obj();
                AU.SE("ok"); await FadeTo(1, 300); Begin(st["map"].S, st["x"].I, st["y"].I); await FadeTo(0, 300); QsNote("📂 クイックロード しました");
            }
            finally { busy = false; }
        }
        // オートセーブ (4ばんめの ファイル。「つづきから」だけで えらべる)
        double autoT;
        void AutoSave() { try { Directory.CreateDirectory(Path.GetDirectoryName(SavePath(3))); File.WriteAllText(SavePath(3), st.ToJson()); autoT = Now; } catch (Exception e) { Debug.LogWarning("オートセーブできませんでした: " + e.Message); } }
        bool fast;
        void ToggleFast() { if (P == null || P["noFast"].B) return; fast = !fast; AU.SE("cursor"); }
        static string PtStr(double s) { int n = (int)Math.Floor(s); return $"{n / 3600}:{(n / 60) % 60:00}"; }
        async Task<int> SlotPick(string title, bool load)
        {
            var L = new List<CI>();
            var IX = Enumerable.Range(0, NSLOT).ToList(); if (load && ReadSlot(3) != null) IX.Add(3); if (load && ReadSlot(4) != null) IX.Add(4);
            foreach (int i in IX)
            {
                string nm0 = i == 3 ? "オート" : i == 4 ? "クイック" : (i + 1).ToString();
                var d = ReadSlot(i); if (d == null) { L.Add(new CI { t = $"{nm0}:  ----  からっぽ  ----", dis = load }); continue; }
                var m0 = d["party"].Count > 0 ? d["party"][0] : null; var a = m0 != null ? A(m0["a"].S) : null; var mp = Find(P["maps"], d["map"].S);
                L.Add(new CI { t = $"{nm0}: {(a != null ? a["name"].S : "?")}  L{(m0 != null ? m0["lv"].I : 1)}  {(mp != null ? mp["name"].S : "")}", r = PtStr(d["pt"].D) });
            }
            int sel = st != null ? st["slot"].I : 0; if (load && ReadSlot(sel) == null) sel = Enumerable.Range(0, NSLOT).FirstOrDefault(i => ReadSlot(i) != null);
            int k = await Choose(L, new CO { title = title, x = 12, y = 40, w = W - 24, sel = Math.Max(0, IX.IndexOf(sel)) }); return k < 0 ? k : IX[k];
        }
        async Task SaveMenu()
        {
            for (; ; )
            {
                int i = await SlotPick("どこに セーブする？", false); if (i < 0) return;
                if (ReadSlot(i) != null && !P["saveFast"].B && !await AskYN($"{i + 1}ばんに うわがき しますか？")) continue;
                Save(i); AU.SE("save"); await Message($"{i + 1}ばんに セーブしました。"); return;
            }
        }
        class MapFx { public Mover tg; public Texture2D im; public double t0; public float sz; }
        readonly List<MapFx> mapFx = new List<MapFx>();
        readonly List<Action> fxDraw = new List<Action>();
        JV NewGame()
        {
            var s = JV.Obj();
            s["map"] = P["start"]["map"]; s["x"] = P["start"]["x"].I; s["y"] = P["start"]["y"].I; s["dir"] = 0;
            s["party"] = JV.Arr(P["party"].Items.Take(PMax).Select(id => NewMember(id.S, 0)).Where(m => m != null));
            s["items"] = JV.Obj(); s["gold"] = P["gold"].I; s["sw"] = JV.Obj(); s["self"] = JV.Obj(); s["v"] = JV.Obj(); s["steps"] = 0;
            return s;
        }
        async Task Title()
        {
            mode = "title"; busy = true; UI.Clear(); fadeA = 0; B = null; AU.BGM(P["title"]["bgm"].Or("title"));
            st = JV.Obj(); st["party"] = JV.Arr(); st["gold"] = 0;
            for (;;)
            {
                bool hs = HasSave();
                var TL = new[] { CN("t_new"), CN("t_cont") }; var L = Items(TL); L[1].dis = !hs;
                float tw = Math.Min(W - 8, Math.Max(92, CW(TL, 26))); int k = await Choose(L, new CO { x = W / 2 - tw / 2, y = H - 50, w = tw, cancel = false, sel = hs ? 1 : 0 });
                if (k == 0) { st = NewGame(); break; }
                if (k == 1)
                {
                    int si = await SlotPick("どれから はじめる？", true); var d = si >= 0 ? ReadSlot(si) : null;
                    if (d != null) { st = d; st["slot"] = si >= 3 ? 0 : si; foreach (var key in new[] { "items", "sw", "self", "v" }) if (!st[key].IsObj) st[key] = JV.Obj(); break; }
                }
            }
            await FadeTo(1, 400); Begin(st["map"].S, st["x"].I, st["y"].I); await FadeTo(0, 400);
        }
        void Begin(string id, int x, int y) { FixSeen(); if (!st["seenI"].IsObj) SeeAll(); mode = "map"; busy = false; LoadMap(id, x, y, st["dir"].I); Guard(AutoLater()); }
        async Task AutoLater() { await Sleep(50); AutoCheck(); }
        async Task GameOver()
        {
            mode = "gameover"; busy = true; UI.Clear(); AU.BGM("sad"); await Sleep(600);
            for (;;) { var k = await Key(); if (k == "a" || k == "b") break; }
            await Title();
        }
        async Task Ending(string text)
        {
            await FadeTo(1, 800); mode = "end"; busy = true; UI.Clear(); endT = Now; endText = Fill(string.IsNullOrEmpty(text) ? "おわり" : text); fadeA = 0; AU.BGM("title");
            await Sleep(2500);
            for (;;) { var k = await Key(); if (k == "a" || k == "b") break; }
            await Title();
        }

        /* ---------- 毎フレーム ---------- */
        // コントローラー: おされた・はなされた ボタンを キーボードと おなじに
        readonly HashSet<string> padNow = new HashSet<string>(), padOld = new HashSet<string>();
        void PollPad()
        {
            if (!P["noCtrl"].B) Pad.Read(padNow); ReadQuickBtns(); ReadTouch(padNow); ReadGesture();
            foreach (var k in padNow) if (!padOld.Contains(k)) { if (k == "fast") ToggleFast(); else Down(k); }
            foreach (var k in padOld) if (!padNow.Contains(k) && k != "fast") Up(k);
            padOld.Clear(); padOld.UnionWith(padNow);
        }
        void Update()
        {
            if (!alive) return;
            PollPad();
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            TickTimers();
            if (repKey != null && Now >= repAt) { if (held.Contains(repKey) && waiters.Count > 0) Emit(repKey); repAt = Now + 110; }
            Step(dt);
        }
        void Step(float dt)
        {
            t += dt; if (shakeT > 0) shakeT -= dt;
            if (st != null && mode != "title" && mode != "gameover" && st["party"].IsArr) st["pt"] = st["pt"].D + dt;
            if (flashA > 0) flashA = Mathf.Max(0, flashA - dt * (mode == "battle" ? 2.5f : 2f));
            if (st != null && st["items"].IsObj && (gotT += dt) > 0.5f) { gotT = 0; MarkGot(); if (mode == "map" && !busy) AchCheck(); }
            if (mode != "map" || map == null) return;
            if (pl.moving)
            {
                pl.mv += dt * SPD * (dbgWalk2 ? 2 : 1) * (Dashing && mode == "map" ? 1.8f : 1);
                if (pl.mv >= 1) { pl.moving = false; pl.mv = 0; if (pl.noArr) { pl.noArr = false; st["x"] = pl.x; st["y"] = pl.y; } else Arrive(); }
            }
            if (!pl.moving && !busy && UI.Count == 0 && waiters.Count == 0)
            {
                var ks = new[] { "down", "left", "right", "up" }; int d = Array.FindIndex(ks, k => held.Contains(k));
                if (d >= 0) { tpath.Clear(); tgoal = null; TryMove(d); }
                else if (tpath.Count > 0) { int nd = tpath[0]; tpath.RemoveAt(0); int ox = pl.x, oy = pl.y; TryMove(nd); if (!pl.moving && pl.x == ox && pl.y == oy) { tpath.Clear(); if (!busy) tgoal = null; } }
                else if (tgoal != null) { var g = tgoal.Value; tgoal = null; if (g.z == 1) { for (int i = 0; i < 4; i++) if (pl.x + DX[i] == g.x && pl.y + DY[i] == g.y) { pl.dir = i; st["dir"] = i; } MapKey("a"); } }
            }
            else if (busy || UI.Count > 0) tpath.Clear();
            // 画面の色・タイマー・並列処理
            var tg = TINTS.TryGetValue(st["tint"].S, out var tt) ? tt : TINTS["normal"];
            for (int i = 0; i < 4; i++) tintC[i] += (tg[i] - tintC[i]) * Mathf.Min(1, dt * 4);
            if (tintC[3] < 0.01f && tg[3] > 0) for (int i = 0; i < 3; i++) tintC[i] = tg[i];
            if (st["timer"].IsObj && !busy)
            {
                double left = st["timer"]["t"].D - dt; st["timer"]["t"] = left;
                if (left <= 0) { int sw = st["timer"]["sw"].I; st["timer"] = JV.Null; if (sw > 0) { st["sw"][sw.ToString()] = true; Refresh(); AutoCheck(); } }
            }
            if (!busy && mode == "map") AutoCheck(); // 並列処理などで 条件が かわったら じどうの イベントも うごく
            ParaCheck();
            foreach (var e in evs.ToList())
            {
                var pg = e.pg;
                if (e.moving) { e.mv += dt * SPDS[pg != null ? Lv5(pg["spd"]) : 2]; if (e.mv >= 1) { e.moving = false; e.mv = 0; } continue; }
                if (pg == null || e.gone || busy) continue;
                string m = MtOf(pg); float fq = FQ[Lv5(pg["freq"])]; if (m == "") continue;
                e.wt -= dt; if (e.wt > 0) continue;
                string Go(int d)
                {
                    int nx = e.x + DX[d], ny = e.y + DY[d]; if (!pg["fix"].B || m == "route") e.dir = d;
                    if (pl.x == nx && pl.y == ny) { if ((pg["trig"].S == "evtouch" || (m == "chase" && pg["trig"].S == "touch")) && !pl.moving) { if (pl.dir == d) nextPre = "e"; RunEv(e); } return "pl"; }
                    if (Pass(nx, ny, e)) { e.x = nx; e.y = ny; e.moving = true; e.mv = 0; return "ok"; }
                    return "";
                }
                bool near = Math.Abs(pl.x - e.x) + Math.Abs(pl.y - e.y) <= 8;
                if ((m == "chase" || m == "flee") && near)
                {
                    e.wt = (float)Rnd(0.35, 0.7) * fq; int dx = pl.x - e.x, dy = pl.y - e.y;
                    var ds = (Math.Abs(dx) > Math.Abs(dy) ? new[] { dx < 0 ? 1 : 2, dy < 0 ? 3 : 0 } : new[] { dy < 0 ? 3 : 0, dx < 0 ? 1 : 2 }).ToList();
                    if (m == "flee") { ds = ds.Select(d => 3 - d).ToList(); ds.AddRange(new[] { 0, 1, 2, 3 }); }
                    foreach (var d in ds)
                    {
                        if (m == "chase") { if ((d == 1 || d == 2) && dx == 0) continue; if ((d == 0 || d == 3) && dy == 0) continue; }
                        if (Go(d) != "") break;
                    }
                    continue;
                }
                if (m == "route")
                {
                    var S = pg["mroute"]; if (!S.IsArr || S.Count == 0) continue; e.ri %= S.Count; string sp = S[e.ri].S;
                    e.wt = 0.12f * fq;
                    if (sp == "W") { e.wt = 0.4f * fq; e.ri++; continue; }
                    if (sp.Length == 1 && "dlru".IndexOf(sp[0]) >= 0) { e.dir = "dlru".IndexOf(sp[0]); e.ri++; continue; }
                    if (sp == "T") { int dx = pl.x - e.x, dy = pl.y - e.y; e.dir = Math.Abs(dx) > Math.Abs(dy) ? (dx < 0 ? 1 : 2) : (dy < 0 ? 3 : 0); e.ri++; continue; }
                    int dd0 = sp == "F" ? e.dir : sp.Length == 1 ? "DLRU".IndexOf(sp[0]) : -1; if (dd0 < 0) { e.ri++; continue; }
                    if (Go(dd0) == "ok" || ++e.rt > 20) { e.ri++; e.rt = 0; }
                    continue;
                }
                if (m != "rand" && !pg["walk"].B) continue;
                e.wt = (float)Rnd(1.2, 3.2) * fq;
                int dd = (int)Math.Floor(Rand() * 4), nx2 = e.x + DX[dd], ny2 = e.y + DY[dd];
                if (Math.Abs(nx2 - e.ev["x"].I) > 3 || Math.Abs(ny2 - e.ev["y"].I) > 3) { if (!pg["fix"].B) e.dir = dd; continue; }
                Go(dd);
            }
        }

        /* ---------- キーボード (IMGUI のイベントで受けとる) ---------- */
        static string KeyName(KeyCode k)
        {
            switch (k)
            {
                case KeyCode.UpArrow: case KeyCode.W: case KeyCode.Keypad8: return "up";
                case KeyCode.DownArrow: case KeyCode.S: case KeyCode.Keypad2: return "down";
                case KeyCode.LeftArrow: case KeyCode.A: case KeyCode.Keypad4: return "left";
                case KeyCode.RightArrow: case KeyCode.D: case KeyCode.Keypad6: return "right";
                case KeyCode.Z: case KeyCode.Return: case KeyCode.KeypadEnter: case KeyCode.Space: return "a";
                case KeyCode.X: case KeyCode.Escape: case KeyCode.Backspace: return "b";
            }
            return null;
        }
        void OnApplicationFocus(bool f) { if (!f) ReleaseAll(); }

        /* ---------- 描く ---------- */
        public static readonly Dictionary<string, string[]> BBG = new Dictionary<string, string[]>
        {
            ["field"] = new[] { "#7ec8f0", "#cfeefc", "#5cab3e", "#4c9832" }, ["forest"] = new[] { "#3a7a5a", "#8ac8a0", "#2f7a2a", "#245e20" },
            ["cave"] = new[] { "#1a1410", "#3d322a", "#5a493b", "#3d322a" }, ["castle"] = new[] { "#2a2040", "#5a4a7a", "#8a8090", "#6f6f7c" },
            ["night"] = new[] { "#0a0f2a", "#2a3a6a", "#2a4a3a", "#1a3a2a" }, ["sea"] = new[] { "#6ac0f0", "#d0f0ff", "#3a7bd5", "#2650a0" },
            ["lava"] = new[] { "#3a0a0a", "#8a2a1a", "#5a2a1a", "#d8461c" },
            ["arcade"] = new[] { "#916352", "#e08a50", "#b45839", "#a04e32" }, ["park"] = new[] { "#7ab8e8", "#cfe6f0", "#aa9176", "#9a8266" },
            ["rainst"] = new[] { "#283459", "#3a3a6a", "#333658", "#2a2c4a" }, ["ruinst"] = new[] { "#2b403c", "#3a5550", "#435958", "#354a48" }, ["aqua"] = new[] { "#0f6992", "#125f8d", "#103a6a", "#114879" }, ["sewer"] = new[] { "#473a35", "#576254", "#5f504f", "#635351" }, ["skyclock"] = new[] { "#b38ab0", "#b49598", "#c5a9b2", "#d2b5bc" }, ["ruinpark"] = new[] { "#934c7a", "#5c3c52", "#5b344f", "#6c3e59" }, ["dusktown"] = new[] { "#be7458", "#865e4d", "#694a4c", "#7e5651" }, ["nightst"] = new[] { "#674a61", "#765d67", "#4b4154", "#5a4b59" }, ["crossing"] = new[] { "#5e83b0", "#7d7d8d", "#706d7e", "#636273" }, ["station"] = new[] { "#60a3c5", "#798680", "#c6afa6", "#d6bcac" },
        };
        // 絵の 背景 (chars/bg_<key>.png): 敵の 足もとより 少し 下までを 絵で うめ、その下は 絵の いちばん 下を のばす (engine.js の drawBgImg と おなじ)
        public static readonly HashSet<string> BBGI = new HashSet<string> { "arcade", "park", "rainst", "ruinst", "aqua", "sewer", "skyclock", "ruinpark", "dusktown", "nightst", "crossing", "station" };
        Texture2D BgImg(string k) => k != null && BBGI.Contains(k) ? G.PC("bg_" + k) : null;
        void DrawBgImg(Texture2D im, float R)
        {
            float k = Mathf.Max((float)W / im.width, R / im.height), dw = im.width * k, dh = im.height * k, dx = (W - dw) / 2, dy = R - dh;
            Gfx.Img(im, dx, dy, dw, dh, 1, false); Gfx.Img(im, 0, im.height - 2, im.width, 2, dx, R - 0.5f, dw, H - R + 1, 1, false);
        }
        void OnGUI()
        {
            var ev = Event.current;
            if (alive && (ev.type == EventType.KeyDown || ev.type == EventType.KeyUp) && ev.keyCode != KeyCode.None)
            {
                if (ev.keyCode == KeyCode.F9 && ev.type == EventType.KeyDown) { ev.Use(); OpenDebug(); return; }
                if (ev.keyCode == KeyCode.C) { if (ev.type == EventType.KeyDown) ToggleFast(); ev.Use(); return; }
                if (ev.keyCode == KeyCode.H) { if (ev.type == EventType.KeyDown) ToggleLog(); ev.Use(); return; }
                if (ev.keyCode == KeyCode.M) { if (ev.type == EventType.KeyDown) ToggleAmsg(); ev.Use(); return; }
                if (ev.keyCode == KeyCode.Tab) { if (ev.type == EventType.KeyDown) ToggleAuto(); ev.Use(); return; }
                if (ev.keyCode == KeyCode.Q) { if (ev.type == EventType.KeyDown) Quick("save"); ev.Use(); return; }
                if (ev.keyCode == KeyCode.L) { if (ev.type == EventType.KeyDown) Quick("load"); ev.Use(); return; }
                var k = KeyName(ev.keyCode);
                if (k != null) { if (ev.type == EventType.KeyDown) Down(k); else Up(k); ev.Use(); }
                return;
            }
            if (ev.type != EventType.Repaint || !alive || G == null) return;
            UpdateView(); Gfx.Fit(Screen.width, Mathf.RoundToInt(Screen.height - PadZone)); Gfx.Alpha = 1; Gfx.SetTheme(P["winTheme"].S, P["winA"].I, P["winSq"].B);
            GUI.color = Color.black; GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture); GUI.color = Color.white;
            float bx = Gfx.OX, by = Gfx.OY;
            if (shakeT > 0) { Gfx.OX += Mathf.Round(((float)Rand() - 0.5f) * 6 * Gfx.S); Gfx.OY += Mathf.Round(((float)Rand() - 0.5f) * 4 * Gfx.S); }
            GUI.BeginClip(new Rect(bx, by, W * Gfx.S, H * Gfx.S)); float cx0 = Gfx.OX - bx, cy0 = Gfx.OY - by; Gfx.OX = cx0; Gfx.OY = cy0;
            try
            {
                if (mode == "map" && map != null) { DrawMap(); DrawFx(); }
                Gfx.Blue = mode == "battle" && B != null && SIDE;
                if (mode == "battle" && B != null) { DrawBattle(); if (autoBat) { string s0 = "AUTO (B で とめる)"; float bw = Mw(s0, 8) + 12; Gfx.Box(W - bw - 4, 22, bw, 14); Tx(s0, W - bw / 2 - 4, 25, "#8cff9a", 8, 1); } }
                if (mode == "title") DrawTitle();
                if (mode == "gameover") { Gfx.Rect(0, 0, W, H, Color.black); Tx("GAME OVER", W / 2, H / 2 - 12, "#ff4a4a", 20, 1); }
                if (mode == "end")
                {
                    Gfx.Rect(0, 0, W, H, Color.black); float k = Mathf.Min(1, (float)(Now - endT) / 1500); Gfx.Alpha = k;
                    var L = Wrap(endText, W - 30, 12); for (int i = 0; i < L.Count; i++) Tx(L[i], W / 2, H / 2 - L.Count * 9 + i * 18, "#ffffff", 12, 1);
                    Gfx.Alpha = 1;
                }
                if (pic != null && pic.im != null) { var im = pic.im; float k = Mathf.Min((float)W / im.width, (float)H / im.height); Gfx.Img(im, (W - im.width * k) / 2, (H - im.height * k) / 2, im.width * k, im.height * k, pic.a, false); }
                if (mode == "map" && map != null && st != null && MiniOn()) DrawMini();
                if (mode == "map" && map != null && st != null && st["navi"].S != "" && UI.Count == 0) DrawNavi();
                if (autoT > 0 && Now - autoT < 1400) Tx("💾 オートセーブ", 6, 5, "#ffffff", 8);
                if (qsT > 0 && Now - qsT < 1600) { float bw = Mw(qsMsg, 9) + 14; Gfx.Box((W - bw) / 2, 22, bw, 16); Tx(qsMsg, W / 2, 26, "#ffffff", 9, 1); }
                if (fast) Tx("⏩", 6, H - 14, "#ffe680", 9);
                foreach (var u in UI.ToList()) u.draw?.Invoke();
                if (mode == "battle" && B != null) DrawFxB();
                if (achPopN != null && Now - achPopT < 2600) { Gfx.Box(30, 4, W - 60, 22); Tx("★ じっせき たっせい！ " + achPopN, W / 2, 11, "#ffe680", 9, 1); }
                if (flashA > 0) Gfx.Rect(-10, -10, W + 20, H + 20, new Color(1, 1, 1, flashA));
                if (fadeA > 0) Gfx.Rect(-10, -10, W + 20, H + 20, new Color(0, 0, 0, fadeA));                if (simInfo != null) { Gfx.Rect(0, 0, W, H, new Color(0.06f, 0.07f, 0.12f, 1)); Gfx.Box(30, H / 2 - 14, W - 60, 28); Tx("📊 " + simInfo, W / 2, H / 2 - 5, "#ffffff", 10, 1); }
            }
            finally { GUI.EndClip(); Gfx.OX = bx; Gfx.OY = by; }
            DrawTouchPad(); DrawQuickBtns();
        }
        void DrawMap()
        {
            int fr = Mathf.FloorToInt(t * 2.5f), mw0 = map["w"].I, mh0 = map["h"].I;
            Gfx.Rect(0, 0, W, H, Color.black);
            float rpx = (pl.x - DX[pl.dir] * (pl.moving ? 1 - pl.mv : 0)) * TS, rpy = (pl.y - DY[pl.dir] * (pl.moving ? 1 - pl.mv : 0)) * TS;
            float mw = mw0 * TS, mh = mh0 * TS;
            float camX = mw <= W ? (mw - W) / 2 : Mathf.Max(0, Mathf.Min(mw - W, rpx + 8 - W / 2f));
            float camY = mh <= H ? (mh - H) / 2 : Mathf.Max(0, Mathf.Min(mh - H, rpy + 8 - H / 2f)); camXs = camX; camYs = camY;
            int x0 = Mathf.Max(0, Mathf.FloorToInt(camX / TS)), y0 = Mathf.Max(0, Mathf.FloorToInt(camY / TS)), x1 = Mathf.Min(mw0, x0 + VW + 2), y1 = Mathf.Min(mh0, y0 + VH + 2);
            for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++)
                {
                    float px = Mathf.Round(x * TS - camX), py = Mathf.Round(y * TS - camY);
                    G.DrawTileAuto(L0[y * mw0 + x], G.QF(L0[y * mw0 + x], x, y, fr), px, py, GameData.Neighbors((X, Y) => L0[Y * mw0 + X], mw0, mh0, x, y));
                    int u = L1[y * mw0 + x]; if (u != 0 && G.tileInfo.TryGetValue(u, out var ti) && !ti.over) G.DrawTile(u, G.QF(u, x, y, fr), px, py);
                }
            var ch = new List<(float y, Action f)>();
            foreach (var e in evs)
            {
                if (e.pg == null || e.gone) continue; var sp = e.pg["spr"].S; if (sp == "" || sp == "none") continue;
                float ex = (e.x - DX[e.dir] * (e.moving ? 1 - e.mv : 0)) * TS, ey = (e.y - DY[e.dir] * (e.moving ? 1 - e.mv : 0)) * TS;
                bool obj = sp.StartsWith("o:"); int f = e.moving ? (e.mv < 0.5f ? 1 + (e.x + e.y) % 2 : 0) : obj ? Mathf.FloorToInt(t * 1.5f) : e.pg["step"].B ? new[] { 1, 0, 2, 0 }[Mathf.FloorToInt(t * 5) % 4] : 0; int dir = e.dir;
                ch.Add((ey + (e.pg["pri"].S == "above" ? 1000 : Blocks(e) ? 0 : -100), () => { if (sp.StartsWith("en:")) { var en0 = EN(sp.Substring(3)); if (en0 != null) { Gfx.Rect(ex - camX + 3, ey - camY + 11, 10, 3, "#00000040"); Gfx.Img(G.Enemy(en0), ex - camX, ey - camY - 3 + Mathf.Sin(t * 6 + ex) * 1, 16, 16, 1, false); } } else G.DrawSprite(sp, ex - camX, ey - camY - (obj ? 0 : 2), dir, f); }));
            }
            string lead = Party.Select(m => StatOf(m).spr).FirstOrDefault(x => !string.IsNullOrEmpty(x)) ?? "c:hero";
            int pf = pl.moving ? (pl.mv < 0.5f ? 1 + (pl.x + pl.y) % 2 : 0) : 0;
            int sf = Mathf.FloorToInt(t * 1.5f);
            if (!st["riding"].B && ShipOn) { float sx = st["ship"]["x"].I * TS, sy = st["ship"]["y"].I * TS; ch.Add((sy, () => G.DrawSprite("o:ship", sx - camX, sy - camY, 0, sf))); }
            if (!st["flying"].B && AirOn) { float ax = st["air"]["x"].I * TS, ay = st["air"]["y"].I * TS; ch.Add((ay, () => G.DrawSprite("o:air", ax - camX, ay - camY, 0, sf))); }
            if (st["flying"].B) { }
            else if (st["riding"].B) ch.Add((rpy, () => G.DrawSprite("o:ship", rpx - camX, rpy - camY, pl.dir, sf)));
            else ch.Add((rpy, () => G.DrawSprite(lead, rpx - camX, rpy - camY - 2, pl.dir, pf)));
            foreach (var o in ch.OrderBy(c => c.y)) o.f();
            // 手配の 敵の 目じるし (赤い !)
            foreach (var e in evs)
            {
                if (e.gone || e.pg == null || e.ev["wq"].S == "") continue;
                float ex = Mathf.Round((e.x - DX[e.dir] * (e.moving ? 1 - e.mv : 0)) * TS - camX), ey = Mathf.Round((e.y - DY[e.dir] * (e.moving ? 1 - e.mv : 0)) * TS - camY - 13 - Mathf.Abs(Mathf.Sin(t * 4)) * 2);
                Gfx.Rect(ex + 4, ey, 8, 10, "#5a1a0a"); Gfx.Rect(ex + 5, ey + 1, 6, 8, "#ff4a3a"); Gfx.Rect(ex + 7, ey + 2, 2, 4, "#ffffff"); Gfx.Rect(ex + 7, ey + 7, 2, 1, "#ffffff");
            }
            if (dbgShowEv && Application.isEditor) foreach (var e in evs) { if (e.gone || e.ev["mev"].B) continue; var col = e.pg == null ? new Color(.6f, .6f, .6f, .7f) : (Mathf.FloorToInt(t * 3) % 2 == 1 ? new Color(1, .88f, .29f) : new Color(1, .6f, .16f)); float ex = Mathf.Round(e.x * TS - camX), ey = Mathf.Round(e.y * TS - camY); Gfx.Rect(ex, ey, TS, 1, col); Gfx.Rect(ex, ey + TS - 1, TS, 1, col); Gfx.Rect(ex, ey, 1, TS, col); Gfx.Rect(ex + TS - 1, ey, 1, TS, col); }
            // マップの エフェクト (コマンド「エフェクト」)
            double nw = Now; mapFx.RemoveAll(f => nw - f.t0 >= 900);
            foreach (var f in mapFx) { var g = f.tg; float gx = (g.x - DX[g.dir] * (g.moving ? 1 - g.mv : 0)) * TS, gy = (g.y - DY[g.dir] * (g.moving ? 1 - g.mv : 0)) * TS; fxDraw.Add(() => DrawFxImg(f.im, (float)((nw - f.t0) / 900), gx - camX + 8, gy - camY + 2, f.sz)); }
            for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++)
                {
                    int u = L1[y * mw0 + x]; if (u != 0 && G.tileInfo.TryGetValue(u, out var ti) && ti.over) G.DrawTile(u, G.QF(u, x, y, fr), Mathf.Round(x * TS - camX), Mathf.Round(y * TS - camY));
                }
            if (st["flying"].B) { Gfx.Rect(Mathf.Round(rpx - camX + 3), Mathf.Round(rpy - camY + 12), 10, 3, new Color(0, 0, 0, 0.3f)); G.DrawSprite("o:air", rpx - camX, rpy - camY - 10 - Mathf.Round(Mathf.Sin(t * 3)), pl.dir, Mathf.FloorToInt(t * 3)); }
            foreach (var d in fxDraw) d(); fxDraw.Clear();
        }
        // 天気・画面の色・タイマー
        void DrawFx()
        {
            string wt = st["weather"].Or("none");
            if (wt == "rain" || wt == "storm")
            {
                int n = wt == "storm" ? 140 : 70; var col = new Color(180 / 255f, 200 / 255f, 1, 0.6f);
                for (int i = 0; i < n; i++) { float y = (i * 37 + t * (wt == "storm" ? 300 : 200) + i * 13) % (H + 16) - 8, x = (((i * 53) % W - y * 0.25f + W * 2) % W); Gfx.Rect(x, y, 1, 5, col); }
            }
            if (wt == "snow")
                for (int i = 0; i < 50; i++) { float y = (i * 29 + t * 25 * (1 + (i % 3) * 0.3f)) % (H + 4) - 2, x = (((i * 61 + Mathf.Sin(t + i) * 6) % W) + W) % W; Gfx.Rect(x, y, 2, 2, new Color(1, 1, 1, 0.85f)); }
            if (tintC[3] > 0.005f) Gfx.Rect(-10, -10, W + 20, H + 20, new Color(tintC[0] / 255f, tintC[1] / 255f, tintC[2] / 255f, tintC[3]));
            if (wt == "storm" && Mathf.FloorToInt(t * 0.7f) % 7 == 0 && (t * 0.7f) % 1 < 0.08f) Gfx.Rect(-10, -10, W + 20, H + 20, new Color(1, 1, 1, 0.5f));
            if (st["timer"].IsObj)
            {
                int sec = Math.Max(0, (int)Math.Ceiling(st["timer"]["t"].D));
                Gfx.Box(W - 52, 4, 48, 18); Tx($"{sec / 60}:{sec % 60:00}", W - 28, 8, "#ffffff", 10, 1);
            }
        }
        // 行動の 順番: いま 動く ひとは 黄色、おわった ひとは うすく。ゲージ式では つぎに 動く 順の 予想
        void DrawOrder()
        {
            if (P["noOrder"].B || B.win > 0) return; List<object> O; int oi;
            if (B.ord != null) { O = B.ord; oi = B.ordI; }
            else if (B.atb != null && B.spdOf != null)
            {
                O = B.atb.Keys.Where(x => HpOf(x) > 0 && x != B.atbCur && (x is BEn be ? B.en.Contains(be) : Party.Contains((JV)x))).OrderBy(x => (1 - B.atb[x]) / B.spdOf(x)).ToList();
                if (B.atbCur != null && HpOf(B.atbCur) > 0) O.Insert(0, B.atbCur); oi = B.atbCur != null ? 0 : -1;
            }
            else return;
            if (O.Count == 0) return;
            float lw = Mw("じゅん", 8) + 8; int ml = 5; List<string> L; List<float> sw; float tot;
            do { int mlc = ml; L = O.Select(x => { var s = (x is BEn be ? be.name : StatOf((JV)x).name).Replace(" ", "").Replace("　", ""); return s.Length > mlc ? s.Substring(0, mlc) : s; }).ToList(); sw = L.Select(s => Mw(s, 8) + 9).ToList(); tot = sw.Sum() + lw + 4; } while (tot > W - 8 && --ml > 2);
            float oy2 = (SIDE ? 40 : 46) + (B.sum != null ? 17 : 0), bw = Mathf.Min(W - 8, tot), xx = W - 4 - bw + lw;
            Gfx.Rect(W - 4 - bw, oy2, bw, 13, "#000000", 0.6f); Tx("じゅん", W - bw, oy2 + 2, "#a8b0d8", 8);
            for (int i = 0; i < O.Count; i++)
            {
                if (xx > W - 6) break; bool dead = HpOf(O[i]) <= 0, cur = i == oi;
                string col = cur ? "#ffe680" : (i < oi && B.ord != null) || dead ? "#6a6f8a" : O[i] is BEn ? "#ff9a8a" : "#ffffff";
                if (cur) Gfx.Rect(xx - 2, oy2 + 1, sw[i] - 4, 11, "#ffe680", 0.18f);
                Tx(L[i], xx, oy2 + 2, col, 8); if (i < O.Count - 1) Tx("›", xx + sw[i] - 6, oy2 + 2, "#6a6f8a", 8); xx += sw[i];
            }
        }
        void DrawBattle()
        {
            var g = BBG.TryGetValue(B.bg, out var gg) ? gg : BBG["field"];
            int oy = BY, fy0 = BFY, fy = fy0 - EUP, go = BPort ? Math.Max(oy, fy0 - 150) : oy - (SIDE ? 40 : 0); Gfx.VGrad(0, 0, W, 100 + go, g[0], g[1]); Gfx.Rect(0, 96 + go, W, H - 96 - go, g[2]);
            for (int i = 0; i < 7; i++) Gfx.Rect(0, 99 + go + i * i * 1.6f, W, 1, g[3]);
            if (B.bg == "night") for (int i = 0; i < 30; i++) Gfx.Rect((i * 53) % W, (i * 31) % (90 + go), 1, 1, Color.white);
            { var bim = BgImg(B.bg); if (bim != null) DrawBgImg(bim, BPort ? H : 150 + oy); }
            double now = Now;
            for (int i = 0; i < B.en.Count; i++)
            {
                var b = B.en[i]; var img = G.Enemy(b.e); float w = b.w, h = w, y = fy - h, a = 1, dx = 0;
                float ik = Mathf.Min(1, (float)((now - B.it0) / B.itD));
                if (ik < 1) { a = ik; if (B.boss) { float sc = 0.3f + 0.7f * (1 - Mathf.Pow(1 - ik, 3)); w = b.w * sc; h = w; y = fy - h; } else y -= 8 * (1 - ik); }
                if (b.sh > 0 && now - b.sh < 300) dx = Mathf.Sin((float)(now - b.sh) / 18) * 3 * (1 - (float)(now - b.sh) / 300);
                if (b.rise > 0) { float rk = Mathf.Min(1, (float)(now - b.rise) / 700); a = rk; h = b.w * (0.35f + 0.65f * (1 - (1 - rk) * (1 - rk))); y = fy - h; }
                else if (b.morph > 0 && now - b.morph < 800) { float rk = (float)(now - b.morph) / 800; a = Mathf.Min(1, rk * 2); h = b.w * (0.3f + 0.7f * (1 - (1 - rk) * (1 - rk) * (1 - rk))); y = fy - h; }
                else if (b.dead > 0) { float dk = Mathf.Min(1, (float)(now - b.dead) / 400); a = 1 - dk; if (a <= 0) continue; h = b.w * (1 - dk * 0.6f); y = fy - h; }
                if (b.fl > 0 && now - b.fl < 300 && Math.Floor((now - b.fl) / 50) % 2 == 1) continue;
                float lunge = b.fl < 0 && now + b.fl < 200 ? 4 : 0;
                Gfx.Img(img, b.x - w / 2 + dx, y + lunge + Mathf.Sin(t * 2 + i) * 1.2f, w, h, a, false);
                bool hpb = !P["noEhp"].B && b.hp > 0 && b.dead <= 0 && st["book"][b.e["id"].S].I > 0;   // いちど たおした 敵だけ HP バー
                if (hpb) { float hbw = Mathf.Max(24, Mathf.Min(48, w * 0.8f)), hbx = b.x - hbw / 2 + dx, hby = y - 6, hf = Mathf.Clamp01(b.hp / (float)Math.Max(1, b.e["hp"].I)); Gfx.Rect(hbx - 1, hby - 1, hbw + 2, 5, "#18161f"); Gfx.Rect(hbx, hby, hbw, 3, "#3a2a2a"); Gfx.Rect(hbx, hby, hbw * hf, 3, hf > 0.5f ? "#6ae07a" : hf > 0.2f ? "#ffd040" : "#ff5a4a"); }
                if (B.sel == i)
                {
                    Tx("▼", b.x, y - 10 - (hpb ? 5 : 0) + Mathf.Sin(t * 8) * 1.5f, "#ffe680", 10, 1);
                    var wk = !P["noWeak"].B && st["weak"].IsObj ? st["weak"][b.e["id"].S] : null;
                    if (wk != null && wk.IsArr && wk.Count > 0) { var nm = new List<string>(); for (int wq = 0; wq < wk.Count; wq++) nm.Add(ElName(wk[wq].S)); string ws = "じゃくてん " + string.Join("・", nm); float wbw = Mw(ws, 8) + 8, wbx = Mathf.Max(2, Mathf.Min(W - wbw - 2, b.x - wbw / 2)); Gfx.Rect(wbx, y - 24, wbw, 12, new Color(0, 0, 0, 0.65f)); Tx(ws, wbx + 4, y - 22, "#ffb060", 8); }
                }
                if (b.hp > 0) { var IL = StIcons(b); if (IL.Count > 0) DrawIcons(IL, b.x, fy, 1); }
                if (b.hp > 0 && b.e["brk"].I > 0) { float bx0 = b.x - b.w / 2, by0 = fy - b.w; if (b.brkT > 0) { if (Mathf.FloorToInt(t * 4) % 2 == 1) Tx("BREAK", b.x, by0 - 2, "#ffa040", 9, 1); } else { Gfx.Rect(bx0 - 0.5f, by0 + 1.5f, 13, 11, "#18161f"); Gfx.Rect(bx0, by0 + 2, 12, 10, "#4a8ad8"); Tx(b.bk.ToString(), bx0 + 6, by0 + 3, "#ffffff", 8, 1); } }
            }
            if (SIDE) DrawSide();
            DrawOrder();
            if (B.sum != null) { string sl = $"🔮 {B.sum.name} あと{B.sum.t}ターン"; Gfx.Box(4, 45, Mathf.Min(W - 8, Gfx.Measure(sl, 8) + 16), 15); Tx(sl, 9, 48, "#a0ffa0", 8); }
            if (B.ally >= 0 && SIDE) { var L = SideLay(B.ally, Party.Count); Tx("▶", L.x - L.hh * 0.6f + Mathf.Sin(t * 8) * 1.5f, L.y - L.hh * 0.6f, "#ffe680", 10, 1); }
            else if (B.ally >= 0) { var (w, x0) = PwLay(Party.Count, true); Tx("▲", x0 + B.ally * w + w / 2, 44 + Mathf.Sin(t * 8) * 1.5f, "#ffe680", 10, 1); }
            if (!string.IsNullOrEmpty(B.text) && SIDE) { var L2 = Wrap(B.text, W - 22); int nl = Math.Min(2, L2.Count); Gfx.Box(4, 4, W - 8, 10 + nl * 12); for (int i = 0; i < nl; i++) Tx(L2[i], 12, 9 + i * 12, "#ffffff", 10); }
            else if (!string.IsNullOrEmpty(B.text))
            {
                Gfx.Box(4, H - 50, W - 8, 46); float ox = B.act >= 0 ? (B.cw > 0 ? B.cw : 140) + 10 : 12;
                var L = Wrap(B.text, W - ox - 10); for (int i = 0; i < Math.Min(3, L.Count); i++) Tx(L[i], ox, H - 43 + i * 13, "#ffffff", 10);
            }
            // 仲間の HP・MP の かわりを 数字で 出す
            foreach (var m in Party)
            {
                var mq = MemXY(m); var mx = mq.x;
                if (B.lastHp.TryGetValue(m, out var o)) { if (m["hp"].I != o.hp) { int d = m["hp"].I - o.hp; AddPop(mx, SIDE ? mq.y : 52, d > 0 ? "+" + d : (-d).ToString(), "", d > 0 ? "heal" : "hurt"); } if (m["mp"].I > o.mp) AddPop(mx + 10, 62, "+" + (m["mp"].I - o.mp), "", "mp"); }
                B.lastHp[m] = (m["hp"].I, m["mp"].I);
            }
            B.pop.RemoveAll(p => now - p.t0 >= 950);
            foreach (var p in B.pop)
            {
                double age = now - p.t0; float k = (float)age / 950; bool crit = p.kind == "crit";
                float yo = k < 0.35f ? -Mathf.Sin(k / 0.35f * Mathf.PI) * 12 : k < 0.55f ? -Mathf.Sin((k - 0.35f) / 0.2f * Mathf.PI) * 3 : 0;
                float sz = (crit ? 18 : 13) * (age < 110 ? 1.35f - (float)age / 110 * 0.35f : 1), xo = crit && age < 220 ? (float)(Rand() - 0.5) * 2 : 0;
                string col = POPC.TryGetValue(p.kind ?? "", out var pc) ? pc : p.col, s2 = p.kind == "mp" ? "MP" + p.s : p.s;
                Gfx.Alpha = k > 0.75f ? (1 - k) / 0.25f : 1;
                Gfx.TextOutline(s2, p.x + xo, p.y + yo, col, sz, 1); if (crit) Gfx.TextOutline("かいしん！", p.x, p.y + yo - 9, "#ffb030", 8, 1);
                Gfx.Alpha = 1;
            }
        }
        void DrawTitle()
        {
            var T = P["title"]; var g = BBG.TryGetValue(T["bg"].S, out var gg) ? gg : BBG["night"];
            Gfx.VGrad(0, 0, W, H, g[0], g[1]);
            var im = G.Image(T["img"].S); var bgi = BgImg(T["bg"].S);
            if (im == null && bgi != null) { DrawBgImg(bgi, H); Gfx.Rect(0, 0, W, H, new Color(0, 0, 0, 0.15f)); }
            else if (im != null) { float k = Mathf.Max((float)W / im.width, (float)H / im.height); Gfx.Img(im, (W - im.width * k) / 2, (H - im.height * k) / 2, im.width * k, im.height * k, 1, false); Gfx.Rect(0, 0, W, H, new Color(0, 0, 0, 0.25f)); }
            else
            {
                for (int x = 0; x < W; x += 2) { float h = 30 + Mathf.Sin(x / 23f) * 8 + Mathf.Sin(x / 7f) * 3; Gfx.Rect(x, H - h, 2, h, g[2]); }
                for (int i = 0; i < 40; i++) if ((i * 7 + Mathf.FloorToInt(t * 2)) % 9 != 0) Gfx.Rect((i * 61) % W, (i * 37) % 80, 1, 1, Color.white);
            }
            string ttl = T["name"].Or("RPG"); float sz = Mathf.Min(22, (W - 20f) / Math.Max(1, ttl.Length) * 1.05f);
            Gfx.TextOutline(ttl, W / 2, 40, "#ffe680", sz, 1, "#18161f", 2);
            if (T["sub"].B) Gfx.TextOutline(T["sub"].S, W / 2, 44 + sz + 4, "#ffffff", 10, 1, "#18161f", 1.5f);
        }
    }
}
