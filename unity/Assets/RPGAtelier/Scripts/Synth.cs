// RPGアトリエ for Unity — ピコピコ音 (効果音とBGM)。音は その場で作る (audio.js と おなじ)
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace RPGAtelier
{
    [RequireComponent(typeof(AudioSource))]
    public class Synth : MonoBehaviour
    {
        class Voice { public int type; public double f, slide, t, d, v; public double hp, prevIn, prevOut; public double phase; }
        // type: 0=square 1=triangle 2=sawtooth 3=noise
        readonly List<Voice> voices = new List<Voice>();
        readonly List<Voice> pending = new List<Voice>();
        readonly object lk = new object();
        double rate = 48000, clock;     // clock: 音の時計 (秒)
        public float volume = 0.22f;
        System.Random rng = new System.Random(1);

        string cur = "none";
        class Part { public int type; public double v; public List<int[]> notes; public double step, t; public int i, loops; }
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
        void Add(Voice x) { lock (lk) pending.Add(x); }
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
            if (!SONGS.TryGetValue(cur, out var s)) return;
            double step = 60.0 / s.bpm / 2;
            foreach (var (type, v, str) in s.p) parts.Add(new Part { type = type, v = v, notes = Parse(str), step = step });
            loopLen = 0; foreach (var p in parts) { double l = 0; foreach (var n in p.notes) l += n[1] * step; loopLen = Math.Max(loopLen, l); }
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
                        if (nt[0] != 0) Tone(N(nt[0]), pt.t, Math.Max(0.05, d * 0.92), pt.type, pt.v);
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
                double t = c0 + i * dt, sum = 0;
                for (int k = 0; k < vs.Count; k++)
                {
                    var v = vs[k]; if (t < v.t || t > v.t + v.d + 0.03) continue;
                    double lt = t - v.t, g = Env(v, lt), smp;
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
                float o = (float)Math.Max(-1, Math.Min(1, sum * volume));
                for (int c = 0; c < ch; c++) data[i * ch + c] = o;
            }
            clock = c0 + frames * dt; double now = clock; voices.RemoveAll(v => now > v.t + v.d + 0.05);
            }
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
