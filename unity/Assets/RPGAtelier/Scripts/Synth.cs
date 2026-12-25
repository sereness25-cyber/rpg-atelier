// RPGアトリエ for Unity — ピコピコ音 (効果音とBGM)。音は その場で作る (audio.js と おなじ)
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

namespace RPGAtelier
{
    [RequireComponent(typeof(AudioSource))]
    public class Synth : MonoBehaviour
    {
        class Voice { public int type; public double f, slide, t, d, v; public double hp, prevIn, prevOut; public double phase; public double end, atk, dec, vib, lp, lpY, bp, bpL, bpB, gl = 1, gr = 1; public bool rich; public int rv; }
        // type: 0=square 1=triangle 2=sawtooth 3=noise
        readonly List<Voice> voices = new List<Voice>();
        readonly List<Voice> pending = new List<Voice>();
        readonly object lk = new object();
        double rate = 48000, clock;     // clock: 音の時計 (秒)
        public float volume = 0.22f;
        System.Random rng = new System.Random(1);

        string cur = "none";
        class Part { public int type; public string inst; public double v, pan; public bool hasPan; public List<int[]> notes; public double step, t; public int i, loops; }
        int rvLv;
        List<Part> parts = new List<Part>();
        double loopLen, t0, sched;

        void Awake()
        {
            rate = AudioSettings.outputSampleRate;
            var src = GetComponent<AudioSource>();
            src.clip = AudioClip.Create("silence", 1024, 1, (int)rate, false);
            src.loop = true; src.playOnAwake = false; src.spatialBlend = 0; src.Play();
            clock = 0;
        }

        double Now { get { lock (lk) return clock; } }

        void Tone(double f, double t, double d, int type = 0, double v = 0.25, double slide = 0)
            => Add(new Voice { type = type, f = f, t = t, d = d, v = v, slide = slide });
        void Noise(double t, double d, double v = 0.3, double hp = 800)
            => Add(new Voice { type = 3, t = t, d = d, v = v, hp = hp });
        void Add(Voice x) { if (x.end == 0) x.end = x.t + x.d + 0.03; lock (lk) pending.Add(x); }
        // ---------- 32ビット風の 音色 (audio.js の INST と おなじ) ----------
        // w: 0=矩形 1=三角 2=のこぎり 4=サイン / m: 高さの 倍率 / v: 音量 / atk: 立ちあがり / dec: へる はやさ (0 で のばす) / lp: こもらせる (Hz) / vib: ビブラート
        const int SIN = 4;
        static readonly Dictionary<string, (int w, double m, double v, double atk, double dec, double lp, double vib, double bp)[]> INST = new Dictionary<string, (int, double, double, double, double, double, double, double)[]>
        {
            ["ep"] = new[] { (SIN, 1.0, 1.0, 0.004, 1.1, 0.0, 0.0, 0.0), (SIN, 2.0, 0.25, 0.004, 0.35, 0.0, 0.0, 0.0), (SIN, 3.0, 0.08, 0.002, 0.12, 0.0, 0.0, 0.0) },
            ["str"] = new[] { (SAW, 1.004, 0.5, 0.14, 0.0, 2200.0, 0.0, 0.0), (SAW, 0.996, 0.5, 0.14, 0.0, 2200.0, 0.0, 0.0) },
            ["pad"] = new[] { (TRI, 1.0, 0.6, 0.3, 0.0, 0.0, 0.0, 0.0), (TRI, 1.006, 0.6, 0.3, 0.0, 0.0, 0.0, 0.0), (SIN, 0.5, 0.3, 0.3, 0.0, 0.0, 0.0, 0.0) },
            ["fl"] = new[] { (SIN, 1.0, 1.0, 0.06, 0.0, 0.0, 0.005, 0.0), (TRI, 2.0, 0.06, 0.06, 0.0, 0.0, 0.0, 0.0) },
            ["bell"] = new[] { (SIN, 1.0, 1.0, 0.002, 1.2, 0.0, 0.0, 0.0), (SIN, 2.76, 0.35, 0.002, 0.4, 0.0, 0.0, 0.0), (SIN, 5.4, 0.12, 0.002, 0.2, 0.0, 0.0, 0.0) },
            ["bass"] = new[] { (TRI, 1.0, 1.0, 0.008, 0.0, 0.0, 0.0, 0.0), (SIN, 1.0, 0.6, 0.008, 0.0, 0.0, 0.0, 0.0) },
            ["pl"] = new[] { (TRI, 1.0, 1.0, 0.003, 0.5, 0.0, 0.0, 0.0), (SIN, 2.0, 0.3, 0.003, 0.25, 0.0, 0.0, 0.0) },
            ["brass"] = new[] { (SAW, 1.0, 0.7, 0.04, 0.0, 1700.0, 0.0, 0.0), (SQ, 1.003, 0.2, 0.04, 0.0, 1700.0, 0.0, 0.0) },
            // ---- 64ビット風 (bp: 声の ように 一部の 高さだけ とおす) ----
            ["piano"] = new[] { (SIN, 1.0, 1.0, 0.002, 0.9, 0.0, 0.0, 0.0), (TRI, 2.0, 0.3, 0.002, 0.4, 0.0, 0.0, 0.0), (SIN, 3.0, 0.1, 0.002, 0.15, 0.0, 0.0, 0.0), (SIN, 4.01, 0.05, 0.002, 0.1, 0.0, 0.0, 0.0) },
            ["ens"] = new[] { (SAW, 1.006, 0.35, 0.25, 0.0, 2600.0, 0.0, 0.0), (SAW, 0.994, 0.35, 0.25, 0.0, 2600.0, 0.0, 0.0), (SAW, 1.0, 0.3, 0.25, 0.0, 1800.0, 0.003, 0.0) },
            ["horn"] = new[] { (SAW, 1.0, 0.6, 0.06, 0.0, 1200.0, 0.003, 0.0), (TRI, 1.0, 0.5, 0.05, 0.0, 0.0, 0.0, 0.0), (SIN, 2.0, 0.1, 0.05, 0.0, 0.0, 0.0, 0.0) },
            ["choir"] = new[] { (SAW, 1.0, 0.5, 0.35, 0.0, 0.0, 0.004, 800.0), (SAW, 1.007, 0.4, 0.35, 0.0, 0.0, 0.0, 1150.0), (TRI, 0.995, 0.3, 0.35, 0.0, 0.0, 0.0, 0.0) },
            ["harp"] = new[] { (TRI, 1.0, 1.0, 0.002, 0.6, 0.0, 0.0, 0.0), (SIN, 2.0, 0.4, 0.002, 0.25, 0.0, 0.0, 0.0), (SIN, 3.0, 0.1, 0.002, 0.1, 0.0, 0.0, 0.0) },
            ["mar"] = new[] { (SIN, 1.0, 1.0, 0.001, 0.25, 0.0, 0.0, 0.0), (SIN, 4.0, 0.3, 0.001, 0.05, 0.0, 0.0, 0.0), (SIN, 10.0, 0.05, 0.001, 0.02, 0.0, 0.0, 0.0) },
            ["timp"] = new[] { (SIN, 1.0, 1.0, 0.003, 0.5, 0.0, 0.0, 0.0), (TRI, 1.5, 0.3, 0.003, 0.2, 0.0, 0.0, 0.0) },
            ["abass"] = new[] { (TRI, 1.0, 0.8, 0.006, 0.7, 0.0, 0.0, 0.0), (SIN, 1.0, 0.7, 0.006, 1.2, 0.0, 0.0, 0.0), (SAW, 1.0, 0.15, 0.005, 0.15, 900.0, 0.0, 0.0) },
        };
        void Play(string inst, int m, double t, double d, double v, bool hasPan = false, double pan = 0)
        {
            if (inst == "dr" || inst == "dk") { Drum(m, t, v); return; }
            // 左右: Web の StereoPanner と おなじ 計算 (まん中で 0.707 ずつ)
            double gl = 1, gr = 1; if (hasPan) { double x = (pan + 1) / 2 * Math.PI / 2; gl = Math.Cos(x); gr = Math.Sin(x); }
            if (!INST.TryGetValue(inst, out var I)) return;
            foreach (var o in I)
            {
                double end = o.dec > 0 ? t + Math.Min(Math.Min(d + 0.8, o.dec * 4), d + 0.4) : t + d + 0.2;
                Add(new Voice { rich = true, type = o.w, f = N(m) * o.m, t = t, d = d, v = v * o.v, atk = Math.Min(o.atk, d * 0.5), dec = o.dec, lp = o.lp, vib = o.vib, bp = o.bp, rv = rvLv, gl = gl, gr = gr, end = end });
            }
        }
        // ドラム: C2 = バスドラ, D2 = スネア, F#2 = ハイハット, A#2 = オープンハイハット
        void Drum(int m, double t, double v)
        {
            if (m == 36) Add(new Voice { rich = true, type = SIN, f = 150, slide = 0.3, t = t, d = 0.15, v = v, atk = 0.001, dec = 0.06, end = t + 0.2 });
            else if (m == 38) { Noise(t, 0.14, v * 0.6, 1200); Tone(200, t, 0.08, TRI, v * 0.4, 0.6); }
            else if (m == 42) Noise(t, 0.035, v, 7000);
            else if (m == 46) Noise(t, 0.2, v * 0.8, 6000);
            else if (m == 49) Noise(t, 1.2, v * 0.5, 5000); // シンバル
            else if (m == 45) Tone(140, t, 0.3, SIN, v * 0.8, 0.6); // タム (ひくい)
            else if (m == 48) Tone(220, t, 0.25, SIN, v * 0.8, 0.65); // タム (たかい)
        }
        // ひびき (かんたんな リバーブ: くし形 4つ + オールパス 2つ)。sp で 左右を ずらし、fb で 長さを かえる
        class Rev
        {
            readonly float[][] cb, apb; readonly int[] cbi = new int[4], api = new int[2]; readonly double[] cbf = new double[4]; readonly double fb;
            public Rev(double rate, int sp, double fb)
            {
                double k = rate / 44100.0; int[] cl = { 1116, 1188, 1277, 1356 }, al = { 556, 441 }; this.fb = fb;
                cb = cl.Select(n => new float[(int)((n + sp) * k)]).ToArray(); apb = al.Select(n => new float[(int)((n + sp) * k)]).ToArray();
            }
            public double P(double x)
            {
                double o = 0;
                for (int i = 0; i < 4; i++) { var b = cb[i]; double y = b[cbi[i]]; cbf[i] = y * 0.8 + cbf[i] * 0.2; b[cbi[i]] = (float)(x + cbf[i] * fb); cbi[i] = (cbi[i] + 1) % b.Length; o += y; }
                o *= 0.25;
                for (int i = 0; i < 2; i++) { var b = apb[i]; double bo = b[api[i]]; double y = -o + bo; b[api[i]] = (float)(o + bo * 0.5); api[i] = (api[i] + 1) % b.Length; o = y; }
                return o;
            }
        }
        Rev rev1, rev2L, rev2R; double revRate;
        static double N(int m) => 440 * Math.Pow(2, (m - 69) / 12.0);
        void Arp(double t, int[] notes, double step, int type = 0, double v = 0.2, double len = 0)
        { for (int i = 0; i < notes.Length; i++) Tone(N(notes[i]), t + i * step, len > 0 ? len : step * 1.1, type, v); }

        const int SQ = 0, TRI = 1, SAW = 2;
        // 録音した 効果音 (StreamingAssets/Games/rpg_sample/se/*.wav)。なければ ピコピコ音 (audio.js と おなじ)
        static readonly Dictionary<string, string> WAVK = new Dictionary<string, string> { { "ok", "ok" }, { "cancel", "back" }, { "heal", "heal" }, { "lvup", "level" }, { "chest", "chest" }, { "hit", "strike" }, { "crit", "slash" }, { "slash", "slash" }, { "fire", "fire" }, { "ice", "ice" }, { "bolt", "bolt" }, { "void", "void" }, { "shield", "shield" } };
        static readonly Dictionary<string, string> WAVF = new Dictionary<string, string> { { "fire", "magic" }, { "ice", "magic" }, { "bolt", "magic" }, { "void", "magic" }, { "shield", "item" }, { "slash", "crit" } };
        Dictionary<string, AudioClip> wav; AudioSource oneShot;
        AudioClip Wav(string f)
        {
            if (wav == null) wav = new Dictionary<string, AudioClip>();
            if (wav.TryGetValue(f, out var c)) return c;
            c = null;
            try
            {
                var path = System.IO.Path.Combine(Application.streamingAssetsPath, "Games", "rpg_sample", "se", f + ".wav");
                if (System.IO.File.Exists(path)) c = ParseWav(f, System.IO.File.ReadAllBytes(path));
            }
            catch (Exception ex) { Debug.LogWarning("RPGアトリエ: 効果音 " + f + " を よめません: " + ex.Message); }
            wav[f] = c; return c;
        }
        // 16bit PCM の wav を AudioClip に
        static AudioClip ParseWav(string name, byte[] b)
        {
            int ch = 1, rate = 44100, bits = 16, p = 12;
            while (p + 8 <= b.Length)
            {
                string id = System.Text.Encoding.ASCII.GetString(b, p, 4); int sz = BitConverter.ToInt32(b, p + 4);
                if (id == "fmt ") { ch = BitConverter.ToInt16(b, p + 10); rate = BitConverter.ToInt32(b, p + 12); bits = BitConverter.ToInt16(b, p + 22); }
                if (id == "data")
                {
                    if (bits != 16) return null;
                    int n = Math.Min(sz, b.Length - p - 8) / 2; var d = new float[n];
                    for (int i = 0; i < n; i++) d[i] = BitConverter.ToInt16(b, p + 8 + i * 2) / 32768f;
                    var clip = AudioClip.Create(name, n / ch, ch, rate, false); clip.SetData(d, 0); return clip;
                }
                p += 8 + sz + (sz & 1);
            }
            return null;
        }
        public bool mute;   // 戦闘バランスの しらべ ちゅうは ならさない
        public void SE(string n)
        {
            if (mute) return;
            if (WAVK.TryGetValue(n, out var wf))
            {
                var clip = Wav(wf);
                if (clip != null) { if (oneShot == null) { oneShot = gameObject.AddComponent<AudioSource>(); oneShot.playOnAwake = false; oneShot.spatialBlend = 0; } oneShot.PlayOneShot(clip, volume * 0.55f); return; }
                if (WAVF.TryGetValue(n, out var fb)) n = fb;
            }
            SE0(n);
        }
        void SE0(string n)
        {
            double t = Now + 0.03;
            switch (n)
            {
                case "cursor": Tone(1320, t, 0.04, SQ, 0.12); break;
                case "ok": Tone(880, t, 0.05, SQ, 0.15); Tone(1320, t + 0.05, 0.07, SQ, 0.15); break;
                case "cancel": Tone(440, t, 0.08, SQ, 0.15, 0.7); break;
                case "buzz": Tone(110, t, 0.2, SAW, 0.2); break;
                case "hit": Noise(t, 0.12, 0.35, 600); Tone(180, t, 0.1, SQ, 0.15, 0.5); break;
                case "crit": Noise(t, 0.2, 0.45, 300); Tone(320, t, 0.18, SAW, 0.2, 0.3); break;
                case "damage": Tone(220, t, 0.18, SAW, 0.2, 0.4); Noise(t, 0.15, 0.25, 1500); break;
                case "miss": Tone(600, t, 0.12, TRI, 0.15, 1.6); break;
                case "magic": for (int i = 0; i < 6; i++) Tone(600 + i * 180, t + i * 0.03, 0.08, SQ, 0.1); Noise(t + 0.15, 0.25, 0.2, 2000); break;
                case "heal": Arp(t, new[] { 72, 76, 79, 84 }, 0.07, TRI, 0.25); break;
                case "lvup": Arp(t, new[] { 67, 71, 74, 79 }, 0.09, SQ, 0.16); Tone(N(83), t + 0.36, 0.4, SQ, 0.16); break;
                case "chest": Arp(t, new[] { 76, 79, 84, 88 }, 0.08, SQ, 0.16); break;
                case "item": Arp(t, new[] { 79, 84 }, 0.09, SQ, 0.16); break;
                case "door": Noise(t, 0.08, 0.3, 300); Tone(150, t, 0.12, SQ, 0.15, 0.6); break;
                case "enc": for (int i = 0; i < 8; i++) Tone(900 - i * 80, t + i * 0.04, 0.05, SQ, 0.14); break;
                case "run": for (int i = 0; i < 4; i++) Tone(400 + i * 120, t + i * 0.05, 0.05, SQ, 0.12); break;
                case "win": Arp(t, new[] { 72, 72, 72, 72, 68, 70, 72 }, 0.11, SQ, 0.18); Arp(t, new[] { 60, 60, 60, 60, 56, 58, 60 }, 0.11, TRI, 0.25); Tone(N(76), t + 0.8, 0.5, SQ, 0.18); break;
                case "lose": Arp(t, new[] { 67, 63, 60, 55 }, 0.22, TRI, 0.25, 0.3); break;
                case "inn": Arp(t, new[] { 72, 76, 79, 76, 72, 79, 84 }, 0.16, TRI, 0.25); break;
                case "save": Arp(t, new[] { 79, 84, 88 }, 0.07, TRI, 0.22); break;
                case "step": Noise(t, 0.03, 0.05, 2000); break;
            }
        }

        // 64ビット風の 曲 (オーケストラの 音色・左右の ひろがり・ホールの ひびき。audio.js と おなじ)
        static readonly Dictionary<string, (int bpm, (string inst, double v, string s, double pan)[] p)> SONGS64 = new Dictionary<string, (int, (string, double, string, double)[])>
        {
            ["title64"] = (76, new[] { ("horn", 0.174, "E5:4 G5:4 A5:6 G5:2 F5:4 A5:2 C6:2 B5:6 G5:2 C6:4 E6:4 B5:6 G5:2 A5:3 G5:1 F5:2 A5:2 G5:8 C6:4 B5:2 A5:2 A5:4 F5:4 G5:4 E5:2 G5:2 D6:8 E6:4 D6:2 C6:2 F6:4 D6:4 C6:3 A5:1 F5:2 A5:2 B5:4 D6:4", 0.1), ("ens", 0.065, "C4:8 A4:8 F4:8 G4:8 C4:8 E4:8 F4:8 G4:8 A4:8 F4:8 C4:8 G4:8 A4:8 D4:8 F4:8 G4:8", -0.45), ("ens", 0.065, "E4:8 C5:8 A4:8 B4:8 E4:8 G4:8 A4:8 B4:8 C5:8 A4:8 E4:8 B4:8 C5:8 F4:8 A4:8 B4:8", 0.05), ("ens", 0.065, "G4:8 E5:8 C5:8 D5:8 G4:8 B4:8 C5:8 D5:8 E5:8 C5:8 G4:8 D5:8 E5:8 A4:8 C5:8 D5:8", 0.45), ("choir", 0.058, "-:8 -:8 -:8 -:8 -:8 -:8 -:8 -:8 A4:8 F4:8 C4:8 G4:8 A4:8 D4:8 F4:8 G4:8", -0.3), ("choir", 0.058, "-:8 -:8 -:8 -:8 -:8 -:8 -:8 -:8 C5:8 A4:8 E4:8 B4:8 C5:8 F4:8 A4:8 B4:8", 0.3), ("abass", 0.29, "C2:8 A2:8 F2:8 G2:8 C2:8 E2:8 F2:8 G2:8 A2:8 F2:8 C2:8 G2:8 A2:8 D2:8 F2:8 G2:8", 0), ("harp", 0.131, "C4:1 E4:1 G4:1 C5:1 E5:1 G4:1 E4:1 C5:1 A4:1 C5:1 E5:1 A5:1 C6:1 E5:1 C5:1 A5:1 F4:1 A4:1 C5:1 F5:1 A5:1 C5:1 A4:1 F5:1 G4:1 B4:1 D5:1 G5:1 B5:1 D5:1 B4:1 G5:1 C4:1 E4:1 G4:1 C5:1 E5:1 G4:1 E4:1 C5:1 E4:1 G4:1 B4:1 E5:1 G5:1 B4:1 G4:1 E5:1 F4:1 A4:1 C5:1 F5:1 A5:1 C5:1 A4:1 F5:1 G4:1 B4:1 D5:1 G5:1 B5:1 D5:1 B4:1 G5:1 A4:1 C5:1 E5:1 A5:1 C6:1 E5:1 C5:1 A5:1 F4:1 A4:1 C5:1 F5:1 A5:1 C5:1 A4:1 F5:1 C4:1 E4:1 G4:1 C5:1 E5:1 G4:1 E4:1 C5:1 G4:1 B4:1 D5:1 G5:1 B5:1 D5:1 B4:1 G5:1 A4:1 C5:1 E5:1 A5:1 C6:1 E5:1 C5:1 A5:1 D4:1 F4:1 A4:1 D5:1 F5:1 A4:1 F4:1 D5:1 F4:1 A4:1 C5:1 F5:1 A5:1 C5:1 A4:1 F5:1 G4:1 B4:1 D5:1 G5:1 B5:1 D5:1 B4:1 G5:1", 0.35), ("timp", 0.435, "C3:8 -:8 -:8 G3:1 G3:1 G3:6 C3:8 -:8 -:8 G3:1 G3:1 G3:6 A3:8 -:8 -:8 G3:1 G3:1 G3:6 A3:8 -:8 -:8 G3:1 G3:1 G3:6", -0.2) }),
            ["town64"] = (100, new[] { ("piano", 0.192, "B5:2 D6:2 G6:2 D6:2 E6:3 D6:1 B5:4 C6:2 E6:2 G6:2 E6:2 D6:6 A5:2 B5:2 G5:2 B5:2 D6:2 F#6:3 E6:1 D6:4 E6:2 C6:2 A5:2 C6:2 D6:8 G6:3 F#6:1 E6:4 E6:2 D6:2 C6:4 B5:2 D6:2 G6:4 F#6:4 A6:4 G6:2 E6:2 C6:2 E6:2 F#6:2 D6:2 A5:2 F#6:2 G6:8 G6:4 -:4", -0.1), ("ens", 0.042, "G4:8 E4:8 C4:8 D4:8 G4:8 B4:8 C4:8 D4:8 E4:8 C4:8 G4:8 D4:8 C4:8 D4:8 G4:8 G4:8", -0.45), ("ens", 0.042, "B4:8 G4:8 E4:8 F#4:8 B4:8 D5:8 E4:8 F#4:8 G4:8 E4:8 B4:8 F#4:8 E4:8 F#4:8 B4:8 B4:8", 0.05), ("ens", 0.042, "D5:8 B4:8 G4:8 A4:8 D5:8 F#5:8 G4:8 A4:8 B4:8 G4:8 D5:8 A4:8 G4:8 A4:8 D5:8 D5:8", 0.45), ("abass", 0.24, "G2:2 D3:2 G3:2 D3:2 E2:2 B2:2 E3:2 B2:2 C2:2 G2:2 C3:2 G2:2 D2:2 A2:2 D3:2 A2:2 G2:2 D3:2 G3:2 D3:2 B2:2 F#3:2 B3:2 F#3:2 C2:2 G2:2 C3:2 G2:2 D2:2 A2:2 D3:2 A2:2 E2:2 B2:2 E3:2 B2:2 C2:2 G2:2 C3:2 G2:2 G2:2 D3:2 G3:2 D3:2 D2:2 A2:2 D3:2 A2:2 C2:2 G2:2 C3:2 G2:2 D2:2 A2:2 D3:2 A2:2 G2:2 D3:2 G3:2 D3:2 G2:2 D3:2 G3:2 D3:2", 0), ("mar", 0.12, "G4:1 D5:1 B5:1 D5:1 G5:1 D5:1 B5:1 D5:1 E4:1 B4:1 G5:1 B4:1 E5:1 B4:1 G5:1 B4:1 C4:1 G4:1 E5:1 G4:1 C5:1 G4:1 E5:1 G4:1 D4:1 A4:1 F#5:1 A4:1 D5:1 A4:1 F#5:1 A4:1 G4:1 D5:1 B5:1 D5:1 G5:1 D5:1 B5:1 D5:1 B4:1 F#5:1 D6:1 F#5:1 B5:1 F#5:1 D6:1 F#5:1 C4:1 G4:1 E5:1 G4:1 C5:1 G4:1 E5:1 G4:1 D4:1 A4:1 F#5:1 A4:1 D5:1 A4:1 F#5:1 A4:1 E4:1 B4:1 G5:1 B4:1 E5:1 B4:1 G5:1 B4:1 C4:1 G4:1 E5:1 G4:1 C5:1 G4:1 E5:1 G4:1 G4:1 D5:1 B5:1 D5:1 G5:1 D5:1 B5:1 D5:1 D4:1 A4:1 F#5:1 A4:1 D5:1 A4:1 F#5:1 A4:1 C4:1 G4:1 E5:1 G4:1 C5:1 G4:1 E5:1 G4:1 D4:1 A4:1 F#5:1 A4:1 D5:1 A4:1 F#5:1 A4:1 G4:1 D5:1 B5:1 D5:1 G5:1 D5:1 B5:1 D5:1 G4:1 D5:1 B5:1 D5:1 G5:1 D5:1 B5:1 D5:1", 0.4), ("dk", 0.384, "C2:4 D2:4 C2:4 D2:4 C2:4 D2:4 C2:4 D2:4 C2:4 D2:4 C2:4 D2:4 C2:4 D2:4 C2:4 D2:4 C2:2 D2:2 C2:2 D2:2 C2:2 D2:2 C2:2 D2:2 C2:2 D2:2 C2:2 D2:2 C2:2 D2:2 C2:2 D2:2 C2:2 D2:2 C2:2 D2:2 C2:2 D2:2 C2:2 D2:2 C2:2 D2:2 C2:2 D2:2 D2:1 D2:1 C3:1 C3:1 A2:1 A2:1 D2:1 D2:1", 0), ("dk", 0.072, "C#3:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 C#3:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1", 0.3) }),
            ["field64"] = (120, new[] { ("horn", 0.143, "A5:4 D6:2 E6:2 F#6:4 E6:2 C#6:2 D6:3 C#6:1 B5:4 C#6:4 A5:4 B5:2 D6:2 G6:3 F#6:1 F#6:4 D6:4 E6:2 G6:2 B5:2 E6:2 C#6:4 E6:4 D6:2 B5:2 G5:2 B5:2 C#6:2 A5:2 E5:2 A5:2 F#5:2 A5:2 C#6:2 F#6:2 F#6:3 E6:1 D6:4 B5:2 D6:2 G6:4 A6:3 G6:1 E6:4 F#6:6 E6:2 D6:8", 0), ("ens", 0.05, "D4:8 A4:8 B4:8 F#4:8 G4:8 D4:8 E4:8 A4:8 G4:8 A4:8 F#4:8 B4:8 G4:8 A4:8 D4:8 D4:8", -0.45), ("ens", 0.05, "F#4:8 C#5:8 D5:8 A4:8 B4:8 F#4:8 G4:8 C#5:8 B4:8 C#5:8 A4:8 D5:8 B4:8 C#5:8 F#4:8 F#4:8", 0.05), ("ens", 0.05, "A4:8 E5:8 F#5:8 C#5:8 D5:8 A4:8 B4:8 E5:8 D5:8 E5:8 C#5:8 F#5:8 D5:8 E5:8 A4:8 A4:8", 0.45), ("choir", 0.044, "-:8 -:8 -:8 -:8 -:8 -:8 -:8 -:8 G4:8 A4:8 F#4:8 B4:8 G4:8 A4:8 D4:8 D4:8", -0.3), ("choir", 0.044, "-:8 -:8 -:8 -:8 -:8 -:8 -:8 -:8 B4:8 C#5:8 A4:8 D5:8 B4:8 C#5:8 F#4:8 F#4:8", 0.3), ("abass", 0.22, "D2:3 D2:1 A2:2 D3:2 A2:3 A2:1 E3:2 A3:2 B2:3 B2:1 F#3:2 B3:2 F#2:3 F#2:1 C#3:2 F#3:2 G2:3 G2:1 D3:2 G3:2 D2:3 D2:1 A2:2 D3:2 E2:3 E2:1 B2:2 E3:2 A2:3 A2:1 E3:2 A3:2 G2:3 G2:1 D3:2 G3:2 A2:3 A2:1 E3:2 A3:2 F#2:3 F#2:1 C#3:2 F#3:2 B2:3 B2:1 F#3:2 B3:2 G2:3 G2:1 D3:2 G3:2 A2:3 A2:1 E3:2 A3:2 D2:3 D2:1 A2:2 D3:2 D2:3 D2:1 A2:2 D3:2", 0), ("harp", 0.077, "D4:1 F#4:1 A4:1 D5:1 F#5:1 A4:1 F#4:1 D5:1 A4:1 C#5:1 E5:1 A5:1 C#6:1 E5:1 C#5:1 A5:1 B4:1 D5:1 F#5:1 B5:1 D6:1 F#5:1 D5:1 B5:1 F#4:1 A4:1 C#5:1 F#5:1 A5:1 C#5:1 A4:1 F#5:1 G4:1 B4:1 D5:1 G5:1 B5:1 D5:1 B4:1 G5:1 D4:1 F#4:1 A4:1 D5:1 F#5:1 A4:1 F#4:1 D5:1 E4:1 G4:1 B4:1 E5:1 G5:1 B4:1 G4:1 E5:1 A4:1 C#5:1 E5:1 A5:1 C#6:1 E5:1 C#5:1 A5:1 G4:1 B4:1 D5:1 G5:1 B5:1 D5:1 B4:1 G5:1 A4:1 C#5:1 E5:1 A5:1 C#6:1 E5:1 C#5:1 A5:1 F#4:1 A4:1 C#5:1 F#5:1 A5:1 C#5:1 A4:1 F#5:1 B4:1 D5:1 F#5:1 B5:1 D6:1 F#5:1 D5:1 B5:1 G4:1 B4:1 D5:1 G5:1 B5:1 D5:1 B4:1 G5:1 A4:1 C#5:1 E5:1 A5:1 C#6:1 E5:1 C#5:1 A5:1 D4:1 F#4:1 A4:1 D5:1 F#5:1 A4:1 F#4:1 D5:1 D4:1 F#4:1 A4:1 D5:1 F#5:1 A4:1 F#4:1 D5:1", -0.35), ("dk", 0.418, "C2:2 D2:2 C2:2 D2:2 C2:2 D2:2 C2:2 D2:2 C2:2 D2:2 C2:2 D2:2 C2:2 D2:2 C2:2 D2:2 C2:2 D2:2 C2:2 D2:2 C2:2 D2:2 C2:2 D2:2 C2:2 D2:2 C2:2 D2:2 C2:2 D2:2 C2:2 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 D2:1 D2:1 C3:1 C3:1 A2:1 A2:1 D2:1 D2:1", 0), ("dk", 0.066, "C#3:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 C#3:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 A#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 A#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 A#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 A#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 A#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 A#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 A#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 A#2:1", 0.3), ("timp", 0.242, "D3:8 -:8 -:8 F#3:1 F#3:1 F#3:6 G3:8 -:8 -:8 A3:1 A3:1 A3:6 G3:8 -:8 -:8 B3:1 B3:1 B3:6 G3:8 -:8 -:8 D3:1 D3:1 D3:6", -0.2) }),
            ["battle64"] = (156, new[] { ("horn", 0.14, "C5:1 Eb5:1 G5:2 F5:1 Eb5:1 D5:1 Eb5:1 C5:2 Ab5:2 G5:2 Eb5:2 F5:1 G5:1 Ab5:2 Bb5:2 D5:2 Eb5:4 G5:4 C6:2 Bb5:1 Ab5:1 G5:2 Eb5:2 Ab5:2 C6:2 Eb6:2 C6:2 F6:2 Eb6:1 D6:1 C6:2 Ab5:2 B5:4 D6:4 Eb6:2 C6:2 Ab5:2 C6:2 D6:2 Bb5:2 F5:2 Bb5:2 G5:2 Bb5:2 D6:2 G6:2 G6:3 F6:1 Eb6:4 C6:2 Eb6:2 Ab6:4 Bb6:3 Ab6:1 F6:4 G6:2 F6:2 D6:2 B5:2 G5:4 B5:4", 0), ("ens", 0.05, "C4:8 G#4:8 Bb4:8 C4:8 C4:8 G#4:8 F4:8 G4:8 G#4:8 Bb4:8 G4:8 C4:8 G#4:8 Bb4:8 G4:8 G4:8", -0.45), ("ens", 0.05, "Eb4:8 C5:8 D5:8 Eb4:8 Eb4:8 C5:8 G#4:8 B4:8 C5:8 D5:8 Bb4:8 Eb4:8 C5:8 D5:8 B4:8 B4:8", 0.05), ("ens", 0.05, "G4:8 Eb5:8 F5:8 G4:8 G4:8 Eb5:8 C5:8 D5:8 Eb5:8 F5:8 D5:8 G4:8 Eb5:8 F5:8 D5:8 D5:8", 0.45), ("choir", 0.035, "-:8 -:8 -:8 -:8 -:8 -:8 -:8 -:8 G#4:8 Bb4:8 G4:8 C4:8 G#4:8 Bb4:8 G4:8 G4:8", -0.3), ("choir", 0.035, "-:8 -:8 -:8 -:8 -:8 -:8 -:8 -:8 C5:8 D5:8 Bb4:8 Eb4:8 C5:8 D5:8 B4:8 B4:8", 0.3), ("abass", 0.2, "C2:1 C3:1 C2:1 C3:1 C2:1 C3:1 C2:1 C3:1 G#2:1 G#3:1 G#2:1 G#3:1 G#2:1 G#3:1 G#2:1 G#3:1 Bb2:1 Bb3:1 Bb2:1 Bb3:1 Bb2:1 Bb3:1 Bb2:1 Bb3:1 C2:1 C3:1 C2:1 C3:1 C2:1 C3:1 C2:1 C3:1 C2:1 C3:1 C2:1 C3:1 C2:1 C3:1 C2:1 C3:1 G#2:1 G#3:1 G#2:1 G#3:1 G#2:1 G#3:1 G#2:1 G#3:1 F2:1 F3:1 F2:1 F3:1 F2:1 F3:1 F2:1 F3:1 G2:1 G3:1 G2:1 G3:1 G2:1 G3:1 G2:1 G3:1 G#2:1 G#3:1 G#2:1 G#3:1 G#2:1 G#3:1 G#2:1 G#3:1 Bb2:1 Bb3:1 Bb2:1 Bb3:1 Bb2:1 Bb3:1 Bb2:1 Bb3:1 G2:1 G3:1 G2:1 G3:1 G2:1 G3:1 G2:1 G3:1 C2:1 C3:1 C2:1 C3:1 C2:1 C3:1 C2:1 C3:1 G#2:1 G#3:1 G#2:1 G#3:1 G#2:1 G#3:1 G#2:1 G#3:1 Bb2:1 Bb3:1 Bb2:1 Bb3:1 Bb2:1 Bb3:1 Bb2:1 Bb3:1 G2:1 G3:1 G2:1 G3:1 G2:1 G3:1 G2:1 G3:1 G2:1 G3:1 G2:1 G3:1 G2:1 G3:1 G2:1 G3:1", 0), ("dk", 0.4, "C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 D2:1 D2:1 C3:1 C3:1 A2:1 A2:1 D2:1 D2:1", 0), ("dk", 0.06, "C#3:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 C#3:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 A#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 A#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 A#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 A#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 A#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 A#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 A#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 A#2:1", 0.3), ("timp", 0.25, "C3:8 -:8 -:8 C3:1 C3:1 C3:6 C3:8 -:8 -:8 G3:1 G3:1 G3:6 G#3:8 -:8 -:8 C3:1 C3:1 C3:6 G#3:8 -:8 -:8 G3:1 G3:1 G3:6", -0.2) }),
            ["boss64"] = (164, new[] { ("horn", 0.117, "D5:2 A5:2 F5:2 D5:2 Bb5:3 A5:1 F5:4 G5:2 Bb5:2 D6:2 G5:2 C#6:4 E6:4 F6:2 E6:1 D6:1 A5:2 F5:2 Bb5:2 D6:2 F6:4 E6:2 C6:2 G5:2 E6:2 C#6:8 D6:2 F6:2 Bb6:4 G6:2 E6:2 C6:4 A5:2 C6:2 E6:4 F6:3 E6:1 D6:4 G6:2 Bb6:2 D6:2 G6:2 F6:2 D6:2 Bb5:4 A5:2 C#6:2 E6:2 G6:2 A6:8", 0), ("ens", 0.05, "D4:8 Bb4:8 G4:8 A4:8 D4:8 Bb4:8 C4:8 A4:8 Bb4:8 C4:8 A4:8 D4:8 G4:8 Bb4:8 A4:8 A4:8", -0.45), ("ens", 0.05, "F4:8 D5:8 Bb4:8 C#5:8 F4:8 D5:8 E4:8 C#5:8 D5:8 E4:8 C5:8 F4:8 Bb4:8 D5:8 C#5:8 C#5:8", 0.05), ("ens", 0.05, "A4:8 F5:8 D5:8 E5:8 A4:8 F5:8 G4:8 E5:8 F5:8 G4:8 E5:8 A4:8 D5:8 F5:8 E5:8 E5:8", 0.45), ("choir", 0.041, "-:8 -:8 -:8 -:8 -:8 -:8 -:8 -:8 Bb4:8 C4:8 A4:8 D4:8 G4:8 Bb4:8 A4:8 A4:8", -0.3), ("choir", 0.041, "-:8 -:8 -:8 -:8 -:8 -:8 -:8 -:8 D5:8 E4:8 C5:8 F4:8 Bb4:8 D5:8 C#5:8 C#5:8", 0.3), ("abass", 0.189, "D2:1 D2:1 D2:1 D2:1 D2:1 D2:1 D2:1 D2:1 Bb2:1 Bb2:1 Bb2:1 Bb2:1 Bb2:1 Bb2:1 Bb2:1 Bb2:1 G2:1 G2:1 G2:1 G2:1 G2:1 G2:1 G2:1 G2:1 A2:1 A2:1 A2:1 A2:1 A2:1 A2:1 A2:1 A2:1 D2:1 D2:1 D2:1 D2:1 D2:1 D2:1 D2:1 D2:1 Bb2:1 Bb2:1 Bb2:1 Bb2:1 Bb2:1 Bb2:1 Bb2:1 Bb2:1 C2:1 C2:1 C2:1 C2:1 C2:1 C2:1 C2:1 C2:1 A2:1 A2:1 A2:1 A2:1 A2:1 A2:1 A2:1 A2:1 Bb2:1 Bb2:1 Bb2:1 Bb2:1 Bb2:1 Bb2:1 Bb2:1 Bb2:1 C2:1 C2:1 C2:1 C2:1 C2:1 C2:1 C2:1 C2:1 A2:1 A2:1 A2:1 A2:1 A2:1 A2:1 A2:1 A2:1 D2:1 D2:1 D2:1 D2:1 D2:1 D2:1 D2:1 D2:1 G2:1 G2:1 G2:1 G2:1 G2:1 G2:1 G2:1 G2:1 Bb2:1 Bb2:1 Bb2:1 Bb2:1 Bb2:1 Bb2:1 Bb2:1 Bb2:1 A2:1 A2:1 A2:1 A2:1 A2:1 A2:1 A2:1 A2:1 A2:1 A2:1 A2:1 A2:1 A2:1 A2:1 A2:1 A2:1", 0), ("dk", 0.378, "C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 D2:1 D2:1 C3:1 C3:1 A2:1 A2:1 D2:1 D2:1", 0), ("dk", 0.063, "C#3:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 C#3:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 A#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 A#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 A#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 A#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 A#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 A#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 A#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 A#2:1", 0.3), ("timp", 0.27, "D3:8 -:8 -:8 A3:1 A3:1 A3:6 D3:8 -:8 -:8 A3:1 A3:1 A3:6 Bb3:8 -:8 -:8 D3:1 D3:1 D3:6 G3:8 -:8 -:8 A3:1 A3:1 A3:6", -0.2) }),
            ["dungeon64"] = (66, new[] { ("mar", 0.304, "B5:4 G5:4 E6:4 C6:4 A5:2 C6:2 E6:4 D#6:8 B5:2 E6:2 G6:4 G6:3 E6:1 C6:4 D6:2 F#6:2 A6:4 F#6:8 A6:4 E6:4 G6:4 B5:4 C6:2 E6:2 G6:4 F#6:8 E6:2 C6:2 A5:4 G5:2 C6:2 E6:4 D#6:4 F#6:4 B5:8", 0.15), ("ens", 0.076, "E4:8 C4:8 A4:8 B4:8 E4:8 C4:8 D4:8 B4:8 A4:8 E4:8 C4:8 B4:8 A4:8 C4:8 B4:8 B4:8", -0.45), ("ens", 0.076, "G4:8 E4:8 C5:8 Eb5:8 G4:8 E4:8 F#4:8 Eb5:8 C5:8 G4:8 E4:8 Eb5:8 C5:8 E4:8 Eb5:8 Eb5:8", 0.05), ("ens", 0.076, "B4:8 G4:8 E5:8 F#5:8 B4:8 G4:8 A4:8 F#5:8 E5:8 B4:8 G4:8 F#5:8 E5:8 G4:8 F#5:8 F#5:8", 0.45), ("choir", 0.095, "-:8 -:8 -:8 -:8 -:8 -:8 -:8 -:8 A4:8 E4:8 C4:8 B4:8 A4:8 C4:8 B4:8 B4:8", -0.3), ("choir", 0.095, "-:8 -:8 -:8 -:8 -:8 -:8 -:8 -:8 C5:8 G4:8 E4:8 Eb5:8 C5:8 E4:8 Eb5:8 Eb5:8", 0.3), ("abass", 0.38, "E2:8 C2:8 A2:8 B2:8 E2:8 C2:8 D2:8 B2:8 A2:8 E2:8 C2:8 B2:8 A2:8 C2:8 B2:8 B2:8", 0), ("harp", 0.114, "E4:1 B4:1 G5:1 B4:1 E5:1 B4:1 G5:1 B4:1 C4:1 G4:1 E5:1 G4:1 C5:1 G4:1 E5:1 G4:1 A4:1 E5:1 C6:1 E5:1 A5:1 E5:1 C6:1 E5:1 B4:1 F#5:1 Eb6:1 F#5:1 B5:1 F#5:1 Eb6:1 F#5:1 E4:1 B4:1 G5:1 B4:1 E5:1 B4:1 G5:1 B4:1 C4:1 G4:1 E5:1 G4:1 C5:1 G4:1 E5:1 G4:1 D4:1 A4:1 F#5:1 A4:1 D5:1 A4:1 F#5:1 A4:1 B4:1 F#5:1 Eb6:1 F#5:1 B5:1 F#5:1 Eb6:1 F#5:1 A4:1 E5:1 C6:1 E5:1 A5:1 E5:1 C6:1 E5:1 E4:1 B4:1 G5:1 B4:1 E5:1 B4:1 G5:1 B4:1 C4:1 G4:1 E5:1 G4:1 C5:1 G4:1 E5:1 G4:1 B4:1 F#5:1 Eb6:1 F#5:1 B5:1 F#5:1 Eb6:1 F#5:1 A4:1 E5:1 C6:1 E5:1 A5:1 E5:1 C6:1 E5:1 C4:1 G4:1 E5:1 G4:1 C5:1 G4:1 E5:1 G4:1 B4:1 F#5:1 Eb6:1 F#5:1 B5:1 F#5:1 Eb6:1 F#5:1 B4:1 F#5:1 Eb6:1 F#5:1 B5:1 F#5:1 Eb6:1 F#5:1", -0.4), ("timp", 0.342, "E3:8 -:8 -:8 B3:1 B3:1 B3:6 E3:8 -:8 -:8 B3:1 B3:1 B3:6 A3:8 -:8 -:8 B3:1 B3:1 B3:6 A3:8 -:8 -:8 B3:1 B3:1 B3:6", -0.2) }),
            ["castle64"] = (92, new[] { ("horn", 0.182, "Bb4:2 D5:1 F5:1 Bb5:4 G5:2 Bb5:2 Eb6:4 C6:2 A5:2 F5:2 C6:2 Bb5:8 D6:2 Bb5:2 G5:2 D6:2 Eb6:2 G5:2 Bb5:2 Eb6:2 F6:2 Eb6:2 D6:2 C6:2 Bb5:8 G5:2 Bb5:2 Eb6:4 F6:4 C6:4 D6:2 F6:2 A5:4 Bb5:3 A5:1 G5:4 Eb6:2 G6:2 Bb5:4 C6:2 Eb6:2 G6:4 F6:6 Eb6:2 C6:4 A5:4", 0), ("ens", 0.058, "Bb4:8 Eb4:8 F4:8 Bb4:8 G4:8 Eb4:8 F4:8 Bb4:8 Eb4:8 F4:8 D4:8 G4:8 Eb4:8 C4:8 F4:8 F4:8", -0.45), ("ens", 0.058, "D5:8 G4:8 A4:8 D5:8 Bb4:8 G4:8 A4:8 D5:8 G4:8 A4:8 F4:8 Bb4:8 G4:8 Eb4:8 A4:8 A4:8", 0.05), ("ens", 0.058, "F5:8 Bb4:8 C5:8 F5:8 D5:8 Bb4:8 C5:8 F5:8 Bb4:8 C5:8 A4:8 D5:8 Bb4:8 G4:8 C5:8 C5:8", 0.45), ("choir", 0.046, "-:8 -:8 -:8 -:8 -:8 -:8 -:8 -:8 Eb4:8 F4:8 D4:8 G4:8 Eb4:8 C4:8 F4:8 F4:8", -0.3), ("choir", 0.046, "-:8 -:8 -:8 -:8 -:8 -:8 -:8 -:8 G4:8 A4:8 F4:8 Bb4:8 G4:8 Eb4:8 A4:8 A4:8", 0.3), ("abass", 0.26, "Bb2:4 F3:4 Eb2:4 Bb2:4 F2:4 C3:4 Bb2:4 F3:4 G2:4 D3:4 Eb2:4 Bb2:4 F2:4 C3:4 Bb2:4 F3:4 Eb2:4 Bb2:4 F2:4 C3:4 D2:4 A2:4 G2:4 D3:4 Eb2:4 Bb2:4 C2:4 G2:4 F2:4 C3:4 F2:4 C3:4", 0), ("dk", 0.416, "C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 D2:1 D2:1 C3:1 C3:1 A2:1 A2:1 D2:1 D2:1", 0), ("dk", 0.065, "C#3:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 C#3:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1", 0.3), ("timp", 0.39, "Bb3:8 -:8 -:8 Bb3:1 Bb3:1 Bb3:6 G3:8 -:8 -:8 Bb3:1 Bb3:1 Bb3:6 Eb3:8 -:8 -:8 G3:1 G3:1 G3:6 Eb3:8 -:8 -:8 F3:1 F3:1 F3:6", -0.2) }),
            ["ending64"] = (72, new[] { ("piano", 0.298, "A5:4 C6:4 G5:4 E5:4 F5:2 A5:2 D6:4 D6:4 C6:2 Bb5:2 A5:2 F5:2 C6:4 G5:6 C6:2 Bb5:2 D6:2 F6:4 E6:6 C6:2 F6:4 D6:2 A5:2 E6:4 C6:4 D6:2 F6:2 Bb5:4 C6:4 A5:4 Bb5:2 D6:2 G6:4 E6:2 G6:2 C6:4 F6:8 F6:4 -:4", -0.1), ("ens", 0.07, "F4:8 C4:8 D4:8 Bb4:8 F4:8 C4:8 Bb4:8 C4:8 D4:8 A4:8 Bb4:8 F4:8 G4:8 C4:8 F4:8 F4:8", -0.45), ("ens", 0.07, "A4:8 E4:8 F4:8 D5:8 A4:8 E4:8 D5:8 E4:8 F4:8 C5:8 D5:8 A4:8 Bb4:8 E4:8 A4:8 A4:8", 0.05), ("ens", 0.07, "C5:8 G4:8 A4:8 F5:8 C5:8 G4:8 F5:8 G4:8 A4:8 E5:8 F5:8 C5:8 D5:8 G4:8 C5:8 C5:8", 0.45), ("choir", 0.079, "-:8 -:8 -:8 -:8 -:8 -:8 -:8 -:8 D4:8 A4:8 Bb4:8 F4:8 G4:8 C4:8 F4:8 F4:8", -0.3), ("choir", 0.079, "-:8 -:8 -:8 -:8 -:8 -:8 -:8 -:8 F4:8 C5:8 D5:8 A4:8 Bb4:8 E4:8 A4:8 A4:8", 0.3), ("abass", 0.315, "F2:8 C2:8 D2:8 Bb2:8 F2:8 C2:8 Bb2:8 C2:8 D2:8 A2:8 Bb2:8 F2:8 G2:8 C2:8 F2:8 F2:8", 0), ("harp", 0.14, "F4:1 A4:1 C5:1 F5:1 A5:1 C5:1 A4:1 F5:1 C4:1 E4:1 G4:1 C5:1 E5:1 G4:1 E4:1 C5:1 D4:1 F4:1 A4:1 D5:1 F5:1 A4:1 F4:1 D5:1 Bb4:1 D5:1 F5:1 Bb5:1 D6:1 F5:1 D5:1 Bb5:1 F4:1 A4:1 C5:1 F5:1 A5:1 C5:1 A4:1 F5:1 C4:1 E4:1 G4:1 C5:1 E5:1 G4:1 E4:1 C5:1 Bb4:1 D5:1 F5:1 Bb5:1 D6:1 F5:1 D5:1 Bb5:1 C4:1 E4:1 G4:1 C5:1 E5:1 G4:1 E4:1 C5:1 D4:1 F4:1 A4:1 D5:1 F5:1 A4:1 F4:1 D5:1 A4:1 C5:1 E5:1 A5:1 C6:1 E5:1 C5:1 A5:1 Bb4:1 D5:1 F5:1 Bb5:1 D6:1 F5:1 D5:1 Bb5:1 F4:1 A4:1 C5:1 F5:1 A5:1 C5:1 A4:1 F5:1 G4:1 Bb4:1 D5:1 G5:1 Bb5:1 D5:1 Bb4:1 G5:1 C4:1 E4:1 G4:1 C5:1 E5:1 G4:1 E4:1 C5:1 F4:1 A4:1 C5:1 F5:1 A5:1 C5:1 A4:1 F5:1 F4:1 A4:1 C5:1 F5:1 A5:1 C5:1 A4:1 F5:1", 0.4) }),
        };
        // 32ビット風の 曲 (なめらかな 音色・ドラム・ひびき。audio.js と おなじ)
        static readonly Dictionary<string, (int bpm, (string inst, double v, string s)[] p)> SONGS32 = new Dictionary<string, (int, (string, double, string)[])>
        {
            ["title32"] = (84, new[] { ("fl", 0.13, "G5:4 E5:2 C6:2 B5:4 G5:4 A5:2 C6:2 E6:4 F6:4 C6:4 E6:3 D6:1 C6:4 D6:2 B5:2 G5:4 A5:2 C6:2 F6:4 D6:8"), ("pad", 0.039, "C4:8 G4:8 A4:8 F4:8 C4:8 G4:8 F4:8 G4:8"), ("pad", 0.039, "E4:8 B4:8 C5:8 A4:8 E4:8 B4:8 A4:8 B4:8"), ("pad", 0.039, "G4:8 D5:8 E5:8 C5:8 G4:8 D5:8 C5:8 D5:8"), ("bass", 0.13, "C2:8 G2:8 A2:8 F2:8 C2:8 G2:8 F2:8 G2:8"), ("pl", 0.065, "C4:1 E4:1 G4:1 C5:1 G4:1 E4:1 C5:1 G4:1 G4:1 B4:1 D5:1 G5:1 D5:1 B4:1 G5:1 D5:1 A4:1 C5:1 E5:1 A5:1 E5:1 C5:1 A5:1 E5:1 F4:1 A4:1 C5:1 F5:1 C5:1 A4:1 F5:1 C5:1 C4:1 E4:1 G4:1 C5:1 G4:1 E4:1 C5:1 G4:1 G4:1 B4:1 D5:1 G5:1 D5:1 B4:1 G5:1 D5:1 F4:1 A4:1 C5:1 F5:1 C5:1 A4:1 F5:1 C5:1 G4:1 B4:1 D5:1 G5:1 D5:1 B4:1 G5:1 D5:1") }),
            ["town32"] = (96, new[] { ("ep", 0.156, "C6:3 A5:1 F5:2 A5:2 G5:3 E5:1 C5:4 D5:2 F5:2 A5:2 D6:2 C6:4 A5:2 E5:2 F5:2 Bb5:2 D6:2 C6:2 A5:3 G5:1 F5:4 G5:2 Bb5:2 E5:2 G5:2 F5:8"), ("str", 0.033, "F4:8 C4:8 D4:8 A4:8 Bb4:8 F4:8 C4:8 F4:8"), ("str", 0.033, "A4:8 E4:8 F4:8 C5:8 D5:8 A4:8 E4:8 A4:8"), ("str", 0.033, "C5:8 G4:8 A4:8 E5:8 F5:8 C5:8 G4:8 C5:8"), ("bass", 0.13, "F2:2 C3:2 F3:2 C3:2 C2:2 G2:2 C3:2 G2:2 D2:2 A2:2 D3:2 A2:2 A2:2 E3:2 A3:2 E3:2 Bb2:2 F3:2 Bb3:2 F3:2 F2:2 C3:2 F3:2 C3:2 C2:2 G2:2 C3:2 G2:2 F2:2 C3:2 F3:2 C3:2"), ("dr", 0.26, "C2:4 D2:4 C2:4 D2:4 C2:4 D2:4 C2:4 D2:4 C2:4 D2:4 C2:4 D2:4 C2:4 D2:4 C2:4 D2:4"), ("dr", 0.046, "F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2") }),
            ["field32"] = (128, new[] { ("brass", 0.085, "F#5:2 A5:2 D6:3 C#6:1 B5:2 A5:2 E5:4 F#5:2 B5:2 D6:2 F#6:2 E6:3 D6:1 B5:4 A5:2 F#5:2 A5:2 D6:2 B5:2 D6:2 G6:2 F#6:2 E6:2 D6:2 B5:2 G5:2 A5:4 C#6:2 E6:2"), ("str", 0.033, "D4:8 A4:8 B4:8 G4:8 D4:8 G4:8 E4:8 A4:8"), ("str", 0.033, "F#4:8 C#5:8 D5:8 B4:8 F#4:8 B4:8 G4:8 C#5:8"), ("str", 0.033, "A4:8 E5:8 F#5:8 D5:8 A4:8 D5:8 B4:8 E5:8"), ("bass", 0.13, "D2:1 D2:1 D2:1 D2:1 D2:1 D2:1 D2:1 D2:1 A2:1 A2:1 A2:1 A2:1 A2:1 A2:1 A2:1 A2:1 B2:1 B2:1 B2:1 B2:1 B2:1 B2:1 B2:1 B2:1 G2:1 G2:1 G2:1 G2:1 G2:1 G2:1 G2:1 G2:1 D2:1 D2:1 D2:1 D2:1 D2:1 D2:1 D2:1 D2:1 G2:1 G2:1 G2:1 G2:1 G2:1 G2:1 G2:1 G2:1 E2:1 E2:1 E2:1 E2:1 E2:1 E2:1 E2:1 E2:1 A2:1 A2:1 A2:1 A2:1 A2:1 A2:1 A2:1 A2:1"), ("dr", 0.293, "C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2"), ("dr", 0.052, "F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 A#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 A#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 A#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 A#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 A#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 A#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 A#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 A#2:1") }),
            ["battle32"] = (160, new[] { ("brass", 0.091, "D5:1 F5:1 A5:2 G5:1 F5:1 E5:1 F5:1 D5:2 Bb5:2 A5:2 F5:2 G5:1 A5:1 Bb5:2 C6:2 E5:2 F5:4 A5:4 D6:2 C6:1 Bb5:1 A5:2 F5:2 Bb5:2 D6:2 F6:2 D6:2 C6:2 E6:2 G6:2 E6:2 C#6:4 A5:4"), ("str", 0.033, "D4:8 Bb4:8 C4:8 D4:8 D4:8 Bb4:8 C4:8 A4:8"), ("str", 0.033, "F4:8 D5:8 E4:8 F4:8 F4:8 D5:8 E4:8 C#5:8"), ("str", 0.033, "A4:8 F5:8 G4:8 A4:8 A4:8 F5:8 G4:8 E5:8"), ("bass", 0.13, "D2:1 D3:1 D2:1 D3:1 D2:1 D3:1 D2:1 D3:1 Bb2:1 Bb3:1 Bb2:1 Bb3:1 Bb2:1 Bb3:1 Bb2:1 Bb3:1 C2:1 C3:1 C2:1 C3:1 C2:1 C3:1 C2:1 C3:1 D2:1 D3:1 D2:1 D3:1 D2:1 D3:1 D2:1 D3:1 D2:1 D3:1 D2:1 D3:1 D2:1 D3:1 D2:1 D3:1 Bb2:1 Bb3:1 Bb2:1 Bb3:1 Bb2:1 Bb3:1 Bb2:1 Bb3:1 C2:1 C3:1 C2:1 C3:1 C2:1 C3:1 C2:1 C3:1 A2:1 A3:1 A2:1 A3:1 A2:1 A3:1 A2:1 A3:1"), ("dr", 0.293, "C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1"), ("dr", 0.052, "F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1") }),
            ["boss32"] = (168, new[] { ("brass", 0.085, "E5:1 G5:1 B5:2 A5:1 G5:1 F#5:2 E5:2 G5:2 C6:4 D6:2 C6:1 B5:1 A5:2 F#5:2 D#5:4 F#5:4 E6:2 D6:1 B5:1 G5:2 E5:2 G5:2 C6:2 E6:4 E6:2 C6:2 A5:2 E5:2 D#6:4 B5:4"), ("str", 0.039, "E4:8 C4:8 D4:8 B4:8 E4:8 C4:8 A4:8 B4:8"), ("str", 0.039, "G4:8 E4:8 F#4:8 Eb5:8 G4:8 E4:8 C5:8 Eb5:8"), ("str", 0.039, "B4:8 G4:8 A4:8 F#5:8 B4:8 G4:8 E5:8 F#5:8"), ("bass", 0.143, "E2:1 E2:1 E2:1 E2:1 E2:1 E2:1 E2:1 E2:1 C2:1 C2:1 C2:1 C2:1 C2:1 C2:1 C2:1 C2:1 D2:1 D2:1 D2:1 D2:1 D2:1 D2:1 D2:1 D2:1 B2:1 B2:1 B2:1 B2:1 B2:1 B2:1 B2:1 B2:1 E2:1 E2:1 E2:1 E2:1 E2:1 E2:1 E2:1 E2:1 C2:1 C2:1 C2:1 C2:1 C2:1 C2:1 C2:1 C2:1 A2:1 A2:1 A2:1 A2:1 A2:1 A2:1 A2:1 A2:1 B2:1 B2:1 B2:1 B2:1 B2:1 B2:1 B2:1 B2:1"), ("dr", 0.325, "C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1"), ("dr", 0.058, "F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1") }),
            ["dungeon32"] = (72, new[] { ("bell", 0.098, "E5:2 A5:2 C6:4 A5:4 F5:4 D5:2 F5:2 A5:4 G#5:8 C6:2 B5:2 A5:4 F5:4 A5:4 B5:2 G#5:2 E5:4 A5:8"), ("pad", 0.046, "A4:8 F4:8 D4:8 E4:8 A4:8 F4:8 E4:8 A4:8"), ("pad", 0.046, "C5:8 A4:8 F4:8 G#4:8 C5:8 A4:8 G#4:8 C5:8"), ("pad", 0.046, "E5:8 C5:8 A4:8 B4:8 E5:8 C5:8 B4:8 E5:8"), ("bass", 0.143, "A2:8 F2:8 D2:8 E2:8 A2:8 F2:8 E2:8 A2:8") }),
            ["castle32"] = (100, new[] { ("brass", 0.091, "C5:2 E5:1 G5:1 C6:4 A5:2 C6:2 F6:4 D6:2 B5:2 G5:2 D6:2 C6:8 E6:2 C6:2 A5:2 E6:2 F6:2 A5:2 C6:2 F6:2 G6:2 F6:2 E6:2 D6:2 C6:8"), ("str", 0.033, "C4:8 F4:8 G4:8 C4:8 A4:8 F4:8 G4:8 C4:8"), ("str", 0.033, "E4:8 A4:8 B4:8 E4:8 C5:8 A4:8 B4:8 E4:8"), ("str", 0.033, "G4:8 C5:8 D5:8 G4:8 E5:8 C5:8 D5:8 G4:8"), ("bass", 0.13, "C2:4 G2:4 F2:4 C3:4 G2:4 D3:4 C2:4 G2:4 A2:4 E3:4 F2:4 C3:4 G2:4 D3:4 C2:4 G2:4"), ("dr", 0.26, "C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1"), ("dr", 0.039, "F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2") }),
            ["sad32"] = (66, new[] { ("ep", 0.156, "E5:4 C5:2 A4:2 B4:4 G4:4 A4:2 C5:2 F5:4 E5:6 G4:2 F5:4 D5:2 A4:2 C5:4 E5:4 D5:2 B4:2 G#4:4 A4:8"), ("str", 0.033, "A4:8 E4:8 F4:8 C4:8 D4:8 A4:8 E4:8 A4:8"), ("str", 0.033, "C5:8 G4:8 A4:8 E4:8 F4:8 C5:8 G#4:8 C5:8"), ("str", 0.033, "E5:8 B4:8 C5:8 G4:8 A4:8 E5:8 B4:8 E5:8"), ("bass", 0.117, "A2:8 E2:8 F2:8 C2:8 D2:8 A2:8 E2:8 A2:8") }),
        };
        // 曲: "C5:2 E5:2 -:4" (長さは 8分音符の数)
        static readonly Dictionary<string, (int bpm, (int type, double v, string s)[] p)> SONGS = new Dictionary<string, (int, (int, double, string)[])>
        {
            ["title"] = (96, new[] { (SQ, 0.11, "E5:2 G5:2 C6:4 B5:2 G5:2 A5:4 F5:2 A5:2 D6:4 C6:2 B5:2 C6:8 E5:2 G5:2 C6:4 D6:2 E6:2 F6:4 E6:2 D6:2 C6:2 A5:2 B5:2 G5:2 C6:8"), (TRI, 0.22, "C3:8 A2:8 F2:8 G2:8 C3:8 D3:4 F3:4 F2:4 G2:4 C3:8 C3:8") }),
            ["town"] = (92, new[] { (SQ, 0.09, "F5:2 A5:2 C6:2 A5:2 G5:4 E5:4 F5:2 G5:2 A5:2 F5:2 D5:8 Bb5:2 A5:2 G5:2 F5:2 E5:4 G5:4 A5:2 G5:2 F5:2 E5:2 F5:8"), (TRI, 0.22, "F3:4 C3:4 C3:4 C3:4 F3:4 D3:4 Bb2:8 Bb2:4 C3:4 C3:8 F3:4 C3:4 F3:8") }),
            ["field"] = (132, new[] { (SQ, 0.1, "D5:2 G5:2 B5:3 A5:1 G5:2 D5:2 E5:4 C5:2 E5:2 G5:3 F#5:1 E5:2 C5:2 D5:4 D5:2 G5:2 B5:3 A5:1 G5:2 B5:2 D6:4 C6:2 B5:2 A5:2 F#5:2 G5:8"), (TRI, 0.22, "G2:2 D3:2 G2:2 D3:2 C3:2 G3:2 C3:2 G3:2 A2:2 E3:2 A2:2 E3:2 D3:2 A3:2 D3:2 A3:2 G2:2 D3:2 G2:2 D3:2 E3:2 B3:2 E3:2 B3:2 C3:2 G3:2 D3:2 A3:2 G2:2 D3:2 G2:4") }),
            ["dungeon"] = (76, new[] { (SQ, 0.07, "A4:4 C5:4 B4:4 E4:4 F4:4 E4:2 D4:2 E4:8 A4:4 C5:4 D5:4 E5:4 F5:4 E5:2 D5:2 E5:8"), (TRI, 0.24, "A2:8 E2:8 F2:8 E2:8 A2:8 D3:8 F2:8 E2:8") }),
            ["castle"] = (108, new[] { (SQ, 0.1, "C5:2 C5:1 C5:1 G5:4 E5:2 F5:2 G5:4 A5:2 G5:2 F5:2 E5:2 D5:8 C5:2 C5:1 C5:1 G5:4 A5:2 B5:2 C6:4 D6:2 C6:2 B5:2 D6:2 C6:8"), (TRI, 0.22, "C3:4 G2:4 C3:4 E3:4 F3:4 C3:4 G2:8 C3:4 G2:4 F3:4 A3:4 F3:4 G3:4 C3:8") }),
            ["battle"] = (168, new[] { (SQ, 0.1, "D5:1 D5:1 F5:1 D5:1 A5:2 G5:2 F5:1 E5:1 D5:1 E5:1 F5:2 E5:2 D5:1 D5:1 F5:1 D5:1 Bb5:2 A5:2 G5:1 F5:1 E5:1 F5:1 A5:4 D6:2 C6:2 Bb5:2 A5:2 G5:2 F5:2 E5:2 C#5:2 D5:2 F5:2 A5:2 D6:2 C#6:8"), (TRI, 0.24, "D3:1 D3:1 D4:1 D3:1 D3:1 D3:1 D4:1 D3:1 D3:1 D3:1 D4:1 D3:1 D3:1 D3:1 D4:1 D3:1 Bb2:1 Bb2:1 Bb3:1 Bb2:1 Bb2:1 Bb2:1 Bb3:1 Bb2:1 A2:1 A2:1 A3:1 A2:1 A2:1 A2:1 A3:1 A2:1 G2:2 G3:2 G2:2 G3:2 A2:2 A3:2 A2:2 A3:2 D3:2 D4:2 D3:2 D4:2 A2:2 A3:2 A2:2 A3:2") }),
            ["boss"] = (176, new[] { (SAW, 0.07, "E5:1 E5:1 G5:1 E5:1 B5:2 A5:2 G5:1 F#5:1 E5:1 F#5:1 G5:2 F#5:2 E5:1 E5:1 G5:1 E5:1 C6:2 B5:2 A5:1 G5:1 F#5:1 G5:1 B5:4 E6:2 D6:2 C6:2 B5:2 A5:2 G5:2 F#5:2 D#5:2 E5:4 B5:4 E6:8"), (TRI, 0.26, "E2:1 E3:1 E2:1 E3:1 E2:1 E3:1 E2:1 E3:1 E2:1 E3:1 E2:1 E3:1 E2:1 E3:1 E2:1 E3:1 C3:1 C4:1 C3:1 C4:1 C3:1 C4:1 C3:1 C4:1 B2:1 B3:1 B2:1 B3:1 B2:1 B3:1 B2:1 B3:1 A2:2 A3:2 A2:2 A3:2 B2:2 B3:2 B2:2 B3:2 E2:2 E3:2 E2:2 E3:2 E2:2 E3:2 E2:2 E3:2") }),
            ["sad"] = (70, new[] { (TRI, 0.22, "A4:4 C5:2 E5:2 D5:4 C5:2 B4:2 A4:4 G4:2 B4:2 A4:8 F4:4 A4:2 C5:2 B4:4 A4:2 G#4:2 A4:8 -:8"), (TRI, 0.18, "A2:8 F2:8 C3:8 E2:8 D3:8 E2:8 A2:8 E2:8") }),
            ["village"] = (100, new[] { (SQ, 0.09, "G5:2 B5:2 D6:2 B5:2 C6:2 A5:2 G5:4 E5:2 G5:2 A5:2 G5:2 F#5:2 A5:2 D5:4 G5:2 B5:2 D6:2 E6:2 D6:2 B5:2 C6:4 A5:2 F#5:2 D5:2 F#5:2 G5:8"), (TRI, 0.22, "G3:4 D3:4 C3:4 G3:4 C3:4 G2:4 D3:8 G3:4 D3:4 C3:4 A2:4 D3:4 D3:4 G2:8") }),
            ["shop"] = (120, new[] { (SQ, 0.09, "C6:1 B5:1 A5:1 G5:1 E5:2 G5:2 A5:2 G5:2 E5:4 D5:1 E5:1 F5:1 G5:1 A5:2 F5:2 E5:2 D5:2 G5:4 C6:1 B5:1 A5:1 G5:1 E5:2 G5:2 A5:2 C6:2 D6:4 C6:2 G5:2 E5:2 D5:2 C5:8"), (TRI, 0.22, "C3:2 G3:2 C3:2 G3:2 A2:2 E3:2 A2:2 E3:2 F2:2 C3:2 F2:2 C3:2 G2:2 D3:2 G2:2 D3:2 C3:2 G3:2 C3:2 G3:2 F2:2 C3:2 G2:2 D3:2 F2:2 G2:2 A2:2 B2:2 C3:8") }),
            ["night"] = (72, new[] { (TRI, 0.22, "E5:4 D5:2 B4:2 C5:4 A4:4 B4:2 C5:2 D5:2 E5:2 B4:8 A4:4 C5:2 E5:2 D5:4 B4:4 C5:2 B4:2 A4:2 G#4:2 A4:8"), (TRI, 0.18, "A2:8 F2:8 G2:8 E2:8 A2:8 D3:8 E2:8 A2:8") }),
            ["sea"] = (112, new[] { (SQ, 0.09, "D5:3 F#5:1 A5:2 D6:2 C#6:2 A5:2 B5:4 G5:3 B5:1 D6:2 B5:2 A5:2 F#5:2 E5:4 D5:3 F#5:1 A5:2 D6:2 E6:2 D6:2 C#6:4 B5:2 A5:2 G5:2 E5:2 D5:8"), (TRI, 0.22, "D3:4 A2:4 G2:4 D3:4 G2:4 D3:4 A2:4 A2:4 D3:4 A2:4 G2:4 A2:4 G2:4 A2:4 D3:8") }),
            ["snow"] = (84, new[] { (SQ, 0.07, "E6:2 B5:2 G5:2 B5:2 A5:4 F#5:4 G5:2 A5:2 B5:2 G5:2 E5:8 C6:2 B5:2 A5:2 G5:2 F#5:4 D5:4 E5:2 F#5:2 G5:2 F#5:2 E5:8"), (TRI, 0.22, "E3:8 D3:8 C3:8 B2:8 A2:8 B2:8 C3:4 B2:4 E3:8") }),
            ["forest"] = (104, new[] { (SQ, 0.08, "E5:2 G5:2 A5:2 B5:2 A5:2 G5:2 E5:4 D5:2 E5:2 G5:2 A5:2 G5:4 E5:4 E5:2 G5:2 A5:2 B5:2 D6:2 B5:2 A5:4 G5:2 A5:2 B5:2 G5:2 E5:8"), (TRI, 0.22, "E3:4 B2:4 C3:4 D3:4 E3:4 B2:4 C3:4 B2:4 E3:4 B2:4 C3:4 D3:4 C3:4 D3:4 E3:8") }),
            ["mystery"] = (66, new[] { (TRI, 0.22, "D5:4 Eb5:4 D5:4 A4:4 Bb4:4 A4:4 F#4:8 D5:4 Eb5:4 F5:4 G5:4 F#5:4 Eb5:4 D5:8"), (SQ, 0.05, "D3:8 D3:8 G2:8 D3:8 D3:8 C3:8 Bb2:8 A2:8") }),
            ["festival"] = (150, new[] { (SQ, 0.1, "A5:1 A5:1 C6:2 A5:2 G5:2 E5:2 G5:2 A5:4 C6:1 C6:1 D6:2 C6:2 A5:2 G5:2 E5:2 D5:4 A5:1 A5:1 C6:2 A5:2 G5:2 E5:2 G5:2 A5:2 C6:2 D6:2 C6:2 A5:2 G5:2 A5:8"), (TRI, 0.22, "A2:2 E3:2 A2:2 E3:2 A2:2 E3:2 A2:2 E3:2 D3:2 A3:2 D3:2 A3:2 E3:2 B3:2 E3:2 B3:2 A2:2 E3:2 A2:2 E3:2 C3:2 G3:2 C3:2 G3:2 D3:2 A3:2 E3:2 B3:2 A2:8") }),
            ["victory"] = (140, new[] { (SQ, 0.1, "G5:2 C6:2 E6:2 G6:2 E6:2 C6:2 D6:4 F5:2 B5:2 D6:2 F6:2 D6:2 B5:2 C6:8"), (TRI, 0.22, "C3:4 E3:4 C3:4 G2:4 G2:4 B2:4 C3:8") }),
        };
        static readonly Regex NOTE = new Regex(@"^([A-G])([#b]?)(\d)$");
        static List<int[]> Parse(string s)
        {
            var r = new List<int[]>();
            foreach (var tk in s.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var p = tk.Split(':'); int len = int.Parse(p[1]);
                if (p[0] == "-") { r.Add(new[] { 0, len }); continue; }
                var m = NOTE.Match(p[0]); int b = "C D EF G A B".IndexOf(m.Groups[1].Value[0]);
                r.Add(new[] { 12 * (int.Parse(m.Groups[3].Value) + 1) + b + (m.Groups[2].Value == "#" ? 1 : m.Groups[2].Value == "b" ? -1 : 0), len });
            }
            return r;
        }

        public string Cur => cur;
        public void BGM(string name)
        {
            if (mute) return;
            name = string.IsNullOrEmpty(name) ? "none" : name;
            if (name == cur) return; cur = name; parts = new List<Part>();
            lock (lk) { voices.RemoveAll(v => v.t > clock); pending.RemoveAll(v => v.t > clock + 0.02); }
            rvLv = 0;
            if (SONGS64.TryGetValue(cur, out var s64)) { rvLv = 2; double st = 60.0 / s64.bpm / 2; foreach (var (inst, v, str, pan) in s64.p) parts.Add(new Part { inst = inst, v = v, pan = pan, hasPan = true, notes = Parse(str), step = st }); }
            else if (SONGS32.TryGetValue(cur, out var s32)) { rvLv = 1; double st = 60.0 / s32.bpm / 2; foreach (var (inst, v, str) in s32.p) parts.Add(new Part { inst = inst, v = v, notes = Parse(str), step = st }); }
            else
            {
            if (!SONGS.TryGetValue(cur, out var s)) return;
            double step = 60.0 / s.bpm / 2;
            foreach (var (type, v, str) in s.p) parts.Add(new Part { type = type, v = v, notes = Parse(str), step = step });
            }
            loopLen = 0; foreach (var p in parts) { double l = 0; foreach (var n in p.notes) l += n[1] * p.step; loopLen = Math.Max(loopLen, l); }
            t0 = Now + 0.08; sched = t0; foreach (var p in parts) p.t = t0;
        }
        public void Stop() => BGM("none");
        /// <summary>エディタの 試聴よう: 曲を sec びょうぶん 音に する (モノラル)</summary>
        public float[] RenderPreview(string name, float sec, int sr)
        {
            rate = sr; lock (lk) { clock = 0; voices.Clear(); pending.Clear(); } cur = "none"; parts = new List<Part>(); bool m = mute; mute = false;
            BGM(name); mute = m;
            int n = (int)(sec * sr); var outp = new float[n]; var buf = new float[1024];
            for (int i = 0; i < n; i += buf.Length) { Update(); Array.Clear(buf, 0, buf.Length); OnAudioFilterRead(buf, 1); Array.Copy(buf, 0, outp, i, Math.Min(buf.Length, n - i)); }
            return outp;
        }

        void Update()
        {
            if (parts.Count == 0) return;
            double end = Now + 0.25;
            while (sched < end)
            {
                foreach (var pt in parts)
                    while (pt.t < sched + 0.06 && pt.t < end)
                    {
                        var nt = pt.notes[pt.i]; double d = nt[1] * pt.step;
                        if (nt[0] != 0) { if (pt.inst != null) Play(pt.inst, nt[0], pt.t, Math.Max(0.05, d * 0.92), pt.v, pt.hasPan, pt.pan); else Tone(N(nt[0]), pt.t, Math.Max(0.05, d * 0.92), pt.type, pt.v); }
                        pt.t += d; pt.i++;
                        if (pt.i >= pt.notes.Count) { pt.i = 0; pt.loops++; pt.t = t0 + pt.loops * loopLen; }
                    }
                sched += 0.05;
            }
        }

        // ---------- 音を まぜる (音のスレッド) ----------
        void OnAudioFilterRead(float[] data, int ch)
        {
            lock (lk)
            {
            if (pending.Count > 0) { voices.AddRange(pending); pending.Clear(); }
            var vs = voices;
            int frames = data.Length / ch; double dt = 1.0 / rate, c0 = clock;
            for (int i = 0; i < frames; i++)
            {
                double t = c0 + i * dt, sum = 0, sumL = 0, sumR = 0, wet = 0, wet2 = 0;
                for (int k = 0; k < vs.Count; k++)
                {
                    var v = vs[k]; if (t < v.t || t > v.end) continue;
                    double lt = t - v.t, g = Env(v, lt), smp;
                    if (v.rich) { smp = Rich(v, lt, dt); sumL += smp * v.gl; sumR += smp * v.gr; if (v.rv == 1) wet += smp; else if (v.rv == 2) wet2 += smp; continue; }
                    if (v.type == 3)
                    {
                        double x = rng.NextDouble() * 2 - 1, rc = 1 / (2 * Math.PI * v.hp), al = rc / (rc + dt);
                        double y = al * (v.prevOut + x - v.prevIn); v.prevIn = x; v.prevOut = y; smp = y;
                    }
                    else
                    {
                        double f = v.slide > 0 ? v.f * Math.Pow(Math.Max(20, v.f * v.slide) / v.f, Math.Min(1, lt / v.d)) : v.f;
                        v.phase += f * dt; v.phase -= Math.Floor(v.phase); double p = v.phase;
                        smp = v.type == SQ ? (p < 0.5 ? 1 : -1) : v.type == TRI ? (p < 0.5 ? 4 * p - 1 : 3 - 4 * p) : 2 * p - 1;
                    }
                    sum += smp * g;
                }
                if (rev1 == null || revRate != rate) { revRate = rate; rev1 = new Rev(rate, 0, 0.84); rev2L = new Rev(rate, 0, 0.88); rev2R = new Rev(rate, 23, 0.88); }
                if (rvLv == 1 || wet != 0) sum += rev1.P(wet) * 0.28;
                if (rvLv == 2 || wet2 != 0) { sumL += rev2L.P(wet2) * 0.32; sumR += rev2R.P(wet2) * 0.32; }
                float oL = (float)Math.Max(-1, Math.Min(1, (sum + sumL) * volume)), oR = (float)Math.Max(-1, Math.Min(1, (sum + sumR) * volume));
                if (ch == 1) data[i] = (oL + oR) * 0.5f;
                else for (int c = 0; c < ch; c++) data[i * ch + c] = c == 0 ? oL : c == 1 ? oR : (oL + oR) * 0.5f;
            }
            clock = c0 + frames * dt; double now = clock; voices.RemoveAll(v => now > v.end + 0.02);
            }
        }
        // 32ビット風の 音: 波の 形・ビブラート・こもらせ・音量の 形 を こみで 1サンプル
        static double Rich(Voice v, double lt, double dt)
        {
            double f = v.slide > 0 ? v.f * Math.Pow(Math.Max(20, v.f * v.slide) / v.f, Math.Min(1, lt / v.d)) : v.f;
            if (v.vib > 0) f *= 1 + v.vib * Math.Sin(2 * Math.PI * 5 * lt);
            v.phase += f * dt; v.phase -= Math.Floor(v.phase); double p = v.phase;
            double x = v.type == SIN ? Math.Sin(2 * Math.PI * p) : v.type == SQ ? (p < 0.5 ? 1 : -1) : v.type == TRI ? (p < 0.5 ? 4 * p - 1 : 3 - 4 * p) : 2 * p - 1;
            if (v.lp > 0) { double rc = 1 / (2 * Math.PI * v.lp), a = dt / (rc + dt); v.lpY += a * (x - v.lpY); x = v.lpY; }
            if (v.bp > 0) { double f1 = 2 * Math.Sin(Math.PI * v.bp * dt), q = 1 / 3.0; v.bpL += f1 * v.bpB; double hi = x - v.bpL - q * v.bpB; v.bpB += f1 * hi; x = v.bpB * q; }
            double g = lt < v.atk ? v.v * lt / Math.Max(1e-4, v.atk) : v.v;
            if (v.dec > 0) { g *= Math.Exp(-Math.Max(0, lt - v.atk) / v.dec); if (lt > v.d) g *= Math.Exp(-(lt - v.d) / 0.08); }
            else if (lt > v.d) g *= Math.Pow(0.0001 / Math.Max(1e-4, v.v), Math.Min(1, (lt - v.d) / 0.18));
            return x * g;
        }
        static double Env(Voice v, double lt)
        {
            if (v.type == 3) return lt > v.d ? 0 : v.v * Math.Pow(0.0001 / v.v, lt / v.d);
            const double atk = 0.005; double hold = Math.Max(0.006, v.d * 0.6);
            if (lt < atk) return 0.0001 + (v.v - 0.0001) * lt / atk;
            if (lt < hold) return v.v;
            if (lt > v.d) return 0;
            return v.v * Math.Pow(0.0001 / v.v, (lt - hold) / (v.d - hold));
        }
    }
}
