'use strict';
/* ピコピコ音(効果音とBGM)。音はアプリの中で作る */
const AU = (() => {
  let rvb = null, rvOn = false;
  let ac = null, master = null, cur = 'none', timer = null, parts = [], loopLen = 0, t0 = 0, sched = 0, vol = 0.22;
  const ctx = () => {
    if (!ac) { const A = window.AudioContext || window.webkitAudioContext; if (!A) return null; ac = new A(); master = ac.createGain(); master.gain.value = vol; master.connect(ac.destination);
      // 32ビット風の 曲の ひびき: 2びょうの 雑音を だんだん 小さく した 残響
      try { rvb = ac.createConvolver(); const n = Math.floor(ac.sampleRate * 2), ir = ac.createBuffer(2, n, ac.sampleRate); for (let c = 0; c < 2; c++) { const a = ir.getChannelData(c); for (let i = 0; i < n; i++) a[i] = (Math.random() * 2 - 1) * Math.pow(1 - i / n, 3); } rvb.buffer = ir; const wg = ac.createGain(); wg.gain.value = 0.28; rvb.connect(wg); wg.connect(master); } catch (e) { rvb = null; } }
    if (ac.state === 'suspended') ac.resume(); return ac;
  };
  const tone = (f, t, d, type = 'square', v = 0.25, slide = 0) => {
    const o = ac.createOscillator(), g = ac.createGain(); o.type = type; o.frequency.setValueAtTime(f, t);
    if (slide) o.frequency.exponentialRampToValueAtTime(Math.max(20, f * slide), t + d);
    g.gain.setValueAtTime(0.0001, t); g.gain.linearRampToValueAtTime(v, t + 0.005); g.gain.setValueAtTime(v, t + Math.max(0.006, d * 0.6)); g.gain.exponentialRampToValueAtTime(0.0001, t + d);
    o.connect(g); g.connect(master); o.start(t); o.stop(t + d + 0.03);
  };
  let nb = null;
  const noise = (t, d, v = 0.3, hp = 800) => {
    if (!nb) { nb = ac.createBuffer(1, ac.sampleRate * 0.5, ac.sampleRate); const a = nb.getChannelData(0); for (let i = 0; i < a.length; i++) a[i] = Math.random() * 2 - 1; }
    const s = ac.createBufferSource(), g = ac.createGain(), f = ac.createBiquadFilter(); f.type = 'highpass'; f.frequency.value = hp; s.buffer = nb;
    g.gain.setValueAtTime(v, t); g.gain.exponentialRampToValueAtTime(0.0001, t + d); s.connect(f); f.connect(g); g.connect(master); s.start(t); s.stop(t + d + 0.02);
  };
  const N = m => 440 * Math.pow(2, (m - 69) / 12);
  // ---------- 32ビット風の 音色 (Synth.cs の INST と おなじ) ----------
  // w: 波の 形 / m: 高さの 倍率 / v: 音量 / atk: 立ちあがり / dec: へっていく はやさ (0 で のばす) / lp: こもらせる (Hz) / vib: ビブラート
  const INST = {
    ep: [{ w: 'sine', m: 1, v: 1, atk: 0.004, dec: 1.1 }, { w: 'sine', m: 2, v: 0.25, atk: 0.004, dec: 0.35 }, { w: 'sine', m: 3, v: 0.08, atk: 0.002, dec: 0.12 }],
    str: [{ w: 'sawtooth', m: 1.004, v: 0.5, atk: 0.14, lp: 2200 }, { w: 'sawtooth', m: 0.996, v: 0.5, atk: 0.14, lp: 2200 }],
    pad: [{ w: 'triangle', m: 1, v: 0.6, atk: 0.3 }, { w: 'triangle', m: 1.006, v: 0.6, atk: 0.3 }, { w: 'sine', m: 0.5, v: 0.3, atk: 0.3 }],
    fl: [{ w: 'sine', m: 1, v: 1, atk: 0.06, vib: 0.005 }, { w: 'triangle', m: 2, v: 0.06, atk: 0.06 }],
    bell: [{ w: 'sine', m: 1, v: 1, atk: 0.002, dec: 1.2 }, { w: 'sine', m: 2.76, v: 0.35, atk: 0.002, dec: 0.4 }, { w: 'sine', m: 5.4, v: 0.12, atk: 0.002, dec: 0.2 }],
    bass: [{ w: 'triangle', m: 1, v: 1, atk: 0.008 }, { w: 'sine', m: 1, v: 0.6, atk: 0.008 }],
    pl: [{ w: 'triangle', m: 1, v: 1, atk: 0.003, dec: 0.5 }, { w: 'sine', m: 2, v: 0.3, atk: 0.003, dec: 0.25 }],
    brass: [{ w: 'sawtooth', m: 1, v: 0.7, atk: 0.04, lp: 1700 }, { w: 'square', m: 1.003, v: 0.2, atk: 0.04, lp: 1700 }],
  };
  const voice = (o, f, t, d, v) => {
    const os = ac.createOscillator(), g = ac.createGain(); os.type = o.w; os.frequency.setValueAtTime(f * o.m, t); let tail = os;
    if (o.vib) { const l = ac.createOscillator(), lg = ac.createGain(); l.frequency.value = 5; lg.gain.value = f * o.m * o.vib; l.connect(lg); lg.connect(os.frequency); l.start(t); l.stop(t + d + 0.3); }
    if (o.lp) { const fl = ac.createBiquadFilter(); fl.type = 'lowpass'; fl.frequency.value = o.lp; fl.Q.value = 0.5; os.connect(fl); tail = fl; }
    const vv = v * o.v, atk = Math.min(o.atk, d * 0.5); let end;
    g.gain.setValueAtTime(0.0001, t); g.gain.linearRampToValueAtTime(vv, t + atk);
    if (o.dec) { g.gain.setTargetAtTime(0.0001, t + atk, o.dec); end = t + Math.min(d + 0.8, o.dec * 4); g.gain.setTargetAtTime(0.0001, Math.max(t + atk, t + d), 0.08); end = Math.min(end, t + d + 0.4); }
    else { g.gain.setValueAtTime(vv, t + Math.max(atk, d)); g.gain.exponentialRampToValueAtTime(0.0001, t + d + 0.18); end = t + d + 0.2; }
    tail.connect(g); g.connect(master); if (rvOn && rvb) g.connect(rvb); os.start(t); os.stop(end + 0.02);
  };
  // ドラム: C2 = バスドラ, D2 = スネア, F#2 = ハイハット, A#2 = オープンハイハット
  const drum = (m, t, v) => {
    if (m === 36) { const os = ac.createOscillator(), g = ac.createGain(); os.type = 'sine'; os.frequency.setValueAtTime(150, t); os.frequency.exponentialRampToValueAtTime(45, t + 0.15); g.gain.setValueAtTime(v, t); g.gain.exponentialRampToValueAtTime(0.0001, t + 0.18); os.connect(g); g.connect(master); os.start(t); os.stop(t + 0.2); }
    else if (m === 38) { noise(t, 0.14, v * 0.6, 1200); tone(200, t, 0.08, 'triangle', v * 0.4, 0.6); }
    else if (m === 42) noise(t, 0.035, v, 7000);
    else if (m === 46) noise(t, 0.2, v * 0.8, 6000);
  };
  const play = (type, m, t, d, v) => { if (type === 'dr') return drum(m, t, v); const I = INST[type]; if (I) I.forEach(o => voice(o, N(m), t, d, v)); else tone(N(m), t, d, type, v); };
  const arp = (t, notes, step, type = 'square', v = 0.2, len) => notes.forEach((m, i) => tone(N(m), t + i * step, len || step * 1.1, type, v));
  const SE = {
    cursor: t => tone(1320, t, 0.04, 'square', 0.12),
    ok: t => { tone(880, t, 0.05, 'square', 0.15); tone(1320, t + 0.05, 0.07, 'square', 0.15); },
    cancel: t => tone(440, t, 0.08, 'square', 0.15, 0.7),
    buzz: t => tone(110, t, 0.2, 'sawtooth', 0.2),
    hit: t => { noise(t, 0.12, 0.35, 600); tone(180, t, 0.1, 'square', 0.15, 0.5); },
    crit: t => { noise(t, 0.2, 0.45, 300); tone(320, t, 0.18, 'sawtooth', 0.2, 0.3); },
    damage: t => { tone(220, t, 0.18, 'sawtooth', 0.2, 0.4); noise(t, 0.15, 0.25, 1500); },
    miss: t => tone(600, t, 0.12, 'triangle', 0.15, 1.6),
    magic: t => { for (let i = 0; i < 6; i++) tone(600 + i * 180, t + i * 0.03, 0.08, 'square', 0.1); noise(t + 0.15, 0.25, 0.2, 2000); },
    heal: t => arp(t, [72, 76, 79, 84], 0.07, 'triangle', 0.25),
    lvup: t => { arp(t, [67, 71, 74, 79], 0.09, 'square', 0.16); tone(N(83), t + 0.36, 0.4, 'square', 0.16); },
    chest: t => arp(t, [76, 79, 84, 88], 0.08, 'square', 0.16),
    item: t => arp(t, [79, 84], 0.09, 'square', 0.16),
    door: t => { noise(t, 0.08, 0.3, 300); tone(150, t, 0.12, 'square', 0.15, 0.6); },
    enc: t => { for (let i = 0; i < 8; i++) tone(900 - i * 80, t + i * 0.04, 0.05, 'square', 0.14); },
    run: t => { for (let i = 0; i < 4; i++) tone(400 + i * 120, t + i * 0.05, 0.05, 'square', 0.12); },
    win: t => { arp(t, [72, 72, 72, 72, 68, 70, 72], 0.11, 'square', 0.18); arp(t, [60, 60, 60, 60, 56, 58, 60], 0.11, 'triangle', 0.25); tone(N(76), t + 0.8, 0.5, 'square', 0.18); },
    lose: t => arp(t, [67, 63, 60, 55], 0.22, 'triangle', 0.25, 0.3),
    inn: t => { arp(t, [72, 76, 79, 76, 72, 79, 84], 0.16, 'triangle', 0.25); },
    save: t => arp(t, [79, 84, 88], 0.07, 'triangle', 0.22),
    step: t => noise(t, 0.03, 0.05, 2000),
  };
  // 曲: "C5:2 E5:2 -:4" (長さは8分音符の数)
  const NM = { C: 0, D: 2, E: 4, F: 5, G: 7, A: 9, B: 11 };
  const parse = s => s.trim().split(/\s+/).map(tk => { const [n, l] = tk.split(':'); if (n === '-') return [0, +l]; const m = n.match(/^([A-G])([#b]?)(\d)$/); return [12 * (+m[3] + 1) + NM[m[1]] + (m[2] === '#' ? 1 : m[2] === 'b' ? -1 : 0), +l]; });
  const SONGS = {
    title: { bpm: 96, p: [['square', 0.11, 'E5:2 G5:2 C6:4 B5:2 G5:2 A5:4 F5:2 A5:2 D6:4 C6:2 B5:2 C6:8 E5:2 G5:2 C6:4 D6:2 E6:2 F6:4 E6:2 D6:2 C6:2 A5:2 B5:2 G5:2 C6:8'], ['triangle', 0.22, 'C3:8 A2:8 F2:8 G2:8 C3:8 D3:4 F3:4 F2:4 G2:4 C3:8 C3:8']] },
    town: { bpm: 92, p: [['square', 0.09, 'F5:2 A5:2 C6:2 A5:2 G5:4 E5:4 F5:2 G5:2 A5:2 F5:2 D5:8 Bb5:2 A5:2 G5:2 F5:2 E5:4 G5:4 A5:2 G5:2 F5:2 E5:2 F5:8'], ['triangle', 0.22, 'F3:4 C3:4 C3:4 C3:4 F3:4 D3:4 Bb2:8 Bb2:4 C3:4 C3:8 F3:4 C3:4 F3:8']] },
    field: { bpm: 132, p: [['square', 0.1, 'D5:2 G5:2 B5:3 A5:1 G5:2 D5:2 E5:4 C5:2 E5:2 G5:3 F#5:1 E5:2 C5:2 D5:4 D5:2 G5:2 B5:3 A5:1 G5:2 B5:2 D6:4 C6:2 B5:2 A5:2 F#5:2 G5:8'], ['triangle', 0.22, 'G2:2 D3:2 G2:2 D3:2 C3:2 G3:2 C3:2 G3:2 A2:2 E3:2 A2:2 E3:2 D3:2 A3:2 D3:2 A3:2 G2:2 D3:2 G2:2 D3:2 E3:2 B3:2 E3:2 B3:2 C3:2 G3:2 D3:2 A3:2 G2:2 D3:2 G2:4']] },
    dungeon: { bpm: 76, p: [['square', 0.07, 'A4:4 C5:4 B4:4 E4:4 F4:4 E4:2 D4:2 E4:8 A4:4 C5:4 D5:4 E5:4 F5:4 E5:2 D5:2 E5:8'], ['triangle', 0.24, 'A2:8 E2:8 F2:8 E2:8 A2:8 D3:8 F2:8 E2:8']] },
    castle: { bpm: 108, p: [['square', 0.1, 'C5:2 C5:1 C5:1 G5:4 E5:2 F5:2 G5:4 A5:2 G5:2 F5:2 E5:2 D5:8 C5:2 C5:1 C5:1 G5:4 A5:2 B5:2 C6:4 D6:2 C6:2 B5:2 D6:2 C6:8'], ['triangle', 0.22, 'C3:4 G2:4 C3:4 E3:4 F3:4 C3:4 G2:8 C3:4 G2:4 F3:4 A3:4 F3:4 G3:4 C3:8']] },
    battle: { bpm: 168, p: [['square', 0.1, 'D5:1 D5:1 F5:1 D5:1 A5:2 G5:2 F5:1 E5:1 D5:1 E5:1 F5:2 E5:2 D5:1 D5:1 F5:1 D5:1 Bb5:2 A5:2 G5:1 F5:1 E5:1 F5:1 A5:4 D6:2 C6:2 Bb5:2 A5:2 G5:2 F5:2 E5:2 C#5:2 D5:2 F5:2 A5:2 D6:2 C#6:8'], ['triangle', 0.24, 'D3:1 D3:1 D4:1 D3:1 D3:1 D3:1 D4:1 D3:1 D3:1 D3:1 D4:1 D3:1 D3:1 D3:1 D4:1 D3:1 Bb2:1 Bb2:1 Bb3:1 Bb2:1 Bb2:1 Bb2:1 Bb3:1 Bb2:1 A2:1 A2:1 A3:1 A2:1 A2:1 A2:1 A3:1 A2:1 G2:2 G3:2 G2:2 G3:2 A2:2 A3:2 A2:2 A3:2 D3:2 D4:2 D3:2 D4:2 A2:2 A3:2 A2:2 A3:2']] },
    boss: { bpm: 176, p: [['sawtooth', 0.07, 'E5:1 E5:1 G5:1 E5:1 B5:2 A5:2 G5:1 F#5:1 E5:1 F#5:1 G5:2 F#5:2 E5:1 E5:1 G5:1 E5:1 C6:2 B5:2 A5:1 G5:1 F#5:1 G5:1 B5:4 E6:2 D6:2 C6:2 B5:2 A5:2 G5:2 F#5:2 D#5:2 E5:4 B5:4 E6:8'], ['triangle', 0.26, 'E2:1 E3:1 E2:1 E3:1 E2:1 E3:1 E2:1 E3:1 E2:1 E3:1 E2:1 E3:1 E2:1 E3:1 E2:1 E3:1 C3:1 C4:1 C3:1 C4:1 C3:1 C4:1 C3:1 C4:1 B2:1 B3:1 B2:1 B3:1 B2:1 B3:1 B2:1 B3:1 A2:2 A3:2 A2:2 A3:2 B2:2 B3:2 B2:2 B3:2 E2:2 E3:2 E2:2 E3:2 E2:2 E3:2 E2:2 E3:2']] },
    sad: { bpm: 70, p: [['triangle', 0.22, 'A4:4 C5:2 E5:2 D5:4 C5:2 B4:2 A4:4 G4:2 B4:2 A4:8 F4:4 A4:2 C5:2 B4:4 A4:2 G#4:2 A4:8 -:8'], ['triangle', 0.18, 'A2:8 F2:8 C3:8 E2:8 D3:8 E2:8 A2:8 E2:8']] },
    village: { bpm: 100, p: [['square', 0.09, 'G5:2 B5:2 D6:2 B5:2 C6:2 A5:2 G5:4 E5:2 G5:2 A5:2 G5:2 F#5:2 A5:2 D5:4 G5:2 B5:2 D6:2 E6:2 D6:2 B5:2 C6:4 A5:2 F#5:2 D5:2 F#5:2 G5:8'], ['triangle', 0.22, 'G3:4 D3:4 C3:4 G3:4 C3:4 G2:4 D3:8 G3:4 D3:4 C3:4 A2:4 D3:4 D3:4 G2:8']] },
    shop: { bpm: 120, p: [['square', 0.09, 'C6:1 B5:1 A5:1 G5:1 E5:2 G5:2 A5:2 G5:2 E5:4 D5:1 E5:1 F5:1 G5:1 A5:2 F5:2 E5:2 D5:2 G5:4 C6:1 B5:1 A5:1 G5:1 E5:2 G5:2 A5:2 C6:2 D6:4 C6:2 G5:2 E5:2 D5:2 C5:8'], ['triangle', 0.22, 'C3:2 G3:2 C3:2 G3:2 A2:2 E3:2 A2:2 E3:2 F2:2 C3:2 F2:2 C3:2 G2:2 D3:2 G2:2 D3:2 C3:2 G3:2 C3:2 G3:2 F2:2 C3:2 G2:2 D3:2 F2:2 G2:2 A2:2 B2:2 C3:8']] },
    night: { bpm: 72, p: [['triangle', 0.22, 'E5:4 D5:2 B4:2 C5:4 A4:4 B4:2 C5:2 D5:2 E5:2 B4:8 A4:4 C5:2 E5:2 D5:4 B4:4 C5:2 B4:2 A4:2 G#4:2 A4:8'], ['triangle', 0.18, 'A2:8 F2:8 G2:8 E2:8 A2:8 D3:8 E2:8 A2:8']] },
    sea: { bpm: 112, p: [['square', 0.09, 'D5:3 F#5:1 A5:2 D6:2 C#6:2 A5:2 B5:4 G5:3 B5:1 D6:2 B5:2 A5:2 F#5:2 E5:4 D5:3 F#5:1 A5:2 D6:2 E6:2 D6:2 C#6:4 B5:2 A5:2 G5:2 E5:2 D5:8'], ['triangle', 0.22, 'D3:4 A2:4 G2:4 D3:4 G2:4 D3:4 A2:4 A2:4 D3:4 A2:4 G2:4 A2:4 G2:4 A2:4 D3:8']] },
    snow: { bpm: 84, p: [['square', 0.07, 'E6:2 B5:2 G5:2 B5:2 A5:4 F#5:4 G5:2 A5:2 B5:2 G5:2 E5:8 C6:2 B5:2 A5:2 G5:2 F#5:4 D5:4 E5:2 F#5:2 G5:2 F#5:2 E5:8'], ['triangle', 0.22, 'E3:8 D3:8 C3:8 B2:8 A2:8 B2:8 C3:4 B2:4 E3:8']] },
    forest: { bpm: 104, p: [['square', 0.08, 'E5:2 G5:2 A5:2 B5:2 A5:2 G5:2 E5:4 D5:2 E5:2 G5:2 A5:2 G5:4 E5:4 E5:2 G5:2 A5:2 B5:2 D6:2 B5:2 A5:4 G5:2 A5:2 B5:2 G5:2 E5:8'], ['triangle', 0.22, 'E3:4 B2:4 C3:4 D3:4 E3:4 B2:4 C3:4 B2:4 E3:4 B2:4 C3:4 D3:4 C3:4 D3:4 E3:8']] },
    mystery: { bpm: 66, p: [['triangle', 0.22, 'D5:4 Eb5:4 D5:4 A4:4 Bb4:4 A4:4 F#4:8 D5:4 Eb5:4 F5:4 G5:4 F#5:4 Eb5:4 D5:8'], ['square', 0.05, 'D3:8 D3:8 G2:8 D3:8 D3:8 C3:8 Bb2:8 A2:8']] },
    festival: { bpm: 150, p: [['square', 0.1, 'A5:1 A5:1 C6:2 A5:2 G5:2 E5:2 G5:2 A5:4 C6:1 C6:1 D6:2 C6:2 A5:2 G5:2 E5:2 D5:4 A5:1 A5:1 C6:2 A5:2 G5:2 E5:2 G5:2 A5:2 C6:2 D6:2 C6:2 A5:2 G5:2 A5:8'], ['triangle', 0.22, 'A2:2 E3:2 A2:2 E3:2 A2:2 E3:2 A2:2 E3:2 D3:2 A3:2 D3:2 A3:2 E3:2 B3:2 E3:2 B3:2 A2:2 E3:2 A2:2 E3:2 C3:2 G3:2 C3:2 G3:2 D3:2 A3:2 E3:2 B3:2 A2:8']] },
    // ---- 32ビット風 (なめらかな 音色・ドラム・ひびき) ----
    title32: { bpm: 84, rv: 1, p: [['fl', 0.13, 'G5:4 E5:2 C6:2 B5:4 G5:4 A5:2 C6:2 E6:4 F6:4 C6:4 E6:3 D6:1 C6:4 D6:2 B5:2 G5:4 A5:2 C6:2 F6:4 D6:8'], ['pad', 0.039, 'C4:8 G4:8 A4:8 F4:8 C4:8 G4:8 F4:8 G4:8'], ['pad', 0.039, 'E4:8 B4:8 C5:8 A4:8 E4:8 B4:8 A4:8 B4:8'], ['pad', 0.039, 'G4:8 D5:8 E5:8 C5:8 G4:8 D5:8 C5:8 D5:8'], ['bass', 0.13, 'C2:8 G2:8 A2:8 F2:8 C2:8 G2:8 F2:8 G2:8'], ['pl', 0.065, 'C4:1 E4:1 G4:1 C5:1 G4:1 E4:1 C5:1 G4:1 G4:1 B4:1 D5:1 G5:1 D5:1 B4:1 G5:1 D5:1 A4:1 C5:1 E5:1 A5:1 E5:1 C5:1 A5:1 E5:1 F4:1 A4:1 C5:1 F5:1 C5:1 A4:1 F5:1 C5:1 C4:1 E4:1 G4:1 C5:1 G4:1 E4:1 C5:1 G4:1 G4:1 B4:1 D5:1 G5:1 D5:1 B4:1 G5:1 D5:1 F4:1 A4:1 C5:1 F5:1 C5:1 A4:1 F5:1 C5:1 G4:1 B4:1 D5:1 G5:1 D5:1 B4:1 G5:1 D5:1']] },
    town32: { bpm: 96, rv: 1, p: [['ep', 0.156, 'C6:3 A5:1 F5:2 A5:2 G5:3 E5:1 C5:4 D5:2 F5:2 A5:2 D6:2 C6:4 A5:2 E5:2 F5:2 Bb5:2 D6:2 C6:2 A5:3 G5:1 F5:4 G5:2 Bb5:2 E5:2 G5:2 F5:8'], ['str', 0.033, 'F4:8 C4:8 D4:8 A4:8 Bb4:8 F4:8 C4:8 F4:8'], ['str', 0.033, 'A4:8 E4:8 F4:8 C5:8 D5:8 A4:8 E4:8 A4:8'], ['str', 0.033, 'C5:8 G4:8 A4:8 E5:8 F5:8 C5:8 G4:8 C5:8'], ['bass', 0.13, 'F2:2 C3:2 F3:2 C3:2 C2:2 G2:2 C3:2 G2:2 D2:2 A2:2 D3:2 A2:2 A2:2 E3:2 A3:2 E3:2 Bb2:2 F3:2 Bb3:2 F3:2 F2:2 C3:2 F3:2 C3:2 C2:2 G2:2 C3:2 G2:2 F2:2 C3:2 F3:2 C3:2'], ['dr', 0.26, 'C2:4 D2:4 C2:4 D2:4 C2:4 D2:4 C2:4 D2:4 C2:4 D2:4 C2:4 D2:4 C2:4 D2:4 C2:4 D2:4'], ['dr', 0.046, 'F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2']] },
    field32: { bpm: 128, rv: 1, p: [['brass', 0.085, 'F#5:2 A5:2 D6:3 C#6:1 B5:2 A5:2 E5:4 F#5:2 B5:2 D6:2 F#6:2 E6:3 D6:1 B5:4 A5:2 F#5:2 A5:2 D6:2 B5:2 D6:2 G6:2 F#6:2 E6:2 D6:2 B5:2 G5:2 A5:4 C#6:2 E6:2'], ['str', 0.033, 'D4:8 A4:8 B4:8 G4:8 D4:8 G4:8 E4:8 A4:8'], ['str', 0.033, 'F#4:8 C#5:8 D5:8 B4:8 F#4:8 B4:8 G4:8 C#5:8'], ['str', 0.033, 'A4:8 E5:8 F#5:8 D5:8 A4:8 D5:8 B4:8 E5:8'], ['bass', 0.13, 'D2:1 D2:1 D2:1 D2:1 D2:1 D2:1 D2:1 D2:1 A2:1 A2:1 A2:1 A2:1 A2:1 A2:1 A2:1 A2:1 B2:1 B2:1 B2:1 B2:1 B2:1 B2:1 B2:1 B2:1 G2:1 G2:1 G2:1 G2:1 G2:1 G2:1 G2:1 G2:1 D2:1 D2:1 D2:1 D2:1 D2:1 D2:1 D2:1 D2:1 G2:1 G2:1 G2:1 G2:1 G2:1 G2:1 G2:1 G2:1 E2:1 E2:1 E2:1 E2:1 E2:1 E2:1 E2:1 E2:1 A2:1 A2:1 A2:1 A2:1 A2:1 A2:1 A2:1 A2:1'], ['dr', 0.293, 'C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2 C2:1 C2:1 D2:2'], ['dr', 0.052, 'F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 A#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 A#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 A#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 A#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 A#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 A#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 A#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 A#2:1']] },
    battle32: { bpm: 160, rv: 1, p: [['brass', 0.091, 'D5:1 F5:1 A5:2 G5:1 F5:1 E5:1 F5:1 D5:2 Bb5:2 A5:2 F5:2 G5:1 A5:1 Bb5:2 C6:2 E5:2 F5:4 A5:4 D6:2 C6:1 Bb5:1 A5:2 F5:2 Bb5:2 D6:2 F6:2 D6:2 C6:2 E6:2 G6:2 E6:2 C#6:4 A5:4'], ['str', 0.033, 'D4:8 Bb4:8 C4:8 D4:8 D4:8 Bb4:8 C4:8 A4:8'], ['str', 0.033, 'F4:8 D5:8 E4:8 F4:8 F4:8 D5:8 E4:8 C#5:8'], ['str', 0.033, 'A4:8 F5:8 G4:8 A4:8 A4:8 F5:8 G4:8 E5:8'], ['bass', 0.13, 'D2:1 D3:1 D2:1 D3:1 D2:1 D3:1 D2:1 D3:1 Bb2:1 Bb3:1 Bb2:1 Bb3:1 Bb2:1 Bb3:1 Bb2:1 Bb3:1 C2:1 C3:1 C2:1 C3:1 C2:1 C3:1 C2:1 C3:1 D2:1 D3:1 D2:1 D3:1 D2:1 D3:1 D2:1 D3:1 D2:1 D3:1 D2:1 D3:1 D2:1 D3:1 D2:1 D3:1 Bb2:1 Bb3:1 Bb2:1 Bb3:1 Bb2:1 Bb3:1 Bb2:1 Bb3:1 C2:1 C3:1 C2:1 C3:1 C2:1 C3:1 C2:1 C3:1 A2:1 A3:1 A2:1 A3:1 A2:1 A3:1 A2:1 A3:1'], ['dr', 0.293, 'C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1'], ['dr', 0.052, 'F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1']] },
    boss32: { bpm: 168, rv: 1, p: [['brass', 0.085, 'E5:1 G5:1 B5:2 A5:1 G5:1 F#5:2 E5:2 G5:2 C6:4 D6:2 C6:1 B5:1 A5:2 F#5:2 D#5:4 F#5:4 E6:2 D6:1 B5:1 G5:2 E5:2 G5:2 C6:2 E6:4 E6:2 C6:2 A5:2 E5:2 D#6:4 B5:4'], ['str', 0.039, 'E4:8 C4:8 D4:8 B4:8 E4:8 C4:8 A4:8 B4:8'], ['str', 0.039, 'G4:8 E4:8 F#4:8 Eb5:8 G4:8 E4:8 C5:8 Eb5:8'], ['str', 0.039, 'B4:8 G4:8 A4:8 F#5:8 B4:8 G4:8 E5:8 F#5:8'], ['bass', 0.143, 'E2:1 E2:1 E2:1 E2:1 E2:1 E2:1 E2:1 E2:1 C2:1 C2:1 C2:1 C2:1 C2:1 C2:1 C2:1 C2:1 D2:1 D2:1 D2:1 D2:1 D2:1 D2:1 D2:1 D2:1 B2:1 B2:1 B2:1 B2:1 B2:1 B2:1 B2:1 B2:1 E2:1 E2:1 E2:1 E2:1 E2:1 E2:1 E2:1 E2:1 C2:1 C2:1 C2:1 C2:1 C2:1 C2:1 C2:1 C2:1 A2:1 A2:1 A2:1 A2:1 A2:1 A2:1 A2:1 A2:1 B2:1 B2:1 B2:1 B2:1 B2:1 B2:1 B2:1 B2:1'], ['dr', 0.325, 'C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1 C2:1 C2:1 D2:1 C2:1 C2:1 C2:1 D2:1 D2:1'], ['dr', 0.058, 'F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1 F#2:1']] },
    dungeon32: { bpm: 72, rv: 1, p: [['bell', 0.098, 'E5:2 A5:2 C6:4 A5:4 F5:4 D5:2 F5:2 A5:4 G#5:8 C6:2 B5:2 A5:4 F5:4 A5:4 B5:2 G#5:2 E5:4 A5:8'], ['pad', 0.046, 'A4:8 F4:8 D4:8 E4:8 A4:8 F4:8 E4:8 A4:8'], ['pad', 0.046, 'C5:8 A4:8 F4:8 G#4:8 C5:8 A4:8 G#4:8 C5:8'], ['pad', 0.046, 'E5:8 C5:8 A4:8 B4:8 E5:8 C5:8 B4:8 E5:8'], ['bass', 0.143, 'A2:8 F2:8 D2:8 E2:8 A2:8 F2:8 E2:8 A2:8']] },
    castle32: { bpm: 100, rv: 1, p: [['brass', 0.091, 'C5:2 E5:1 G5:1 C6:4 A5:2 C6:2 F6:4 D6:2 B5:2 G5:2 D6:2 C6:8 E6:2 C6:2 A5:2 E6:2 F6:2 A5:2 C6:2 F6:2 G6:2 F6:2 E6:2 D6:2 C6:8'], ['str', 0.033, 'C4:8 F4:8 G4:8 C4:8 A4:8 F4:8 G4:8 C4:8'], ['str', 0.033, 'E4:8 A4:8 B4:8 E4:8 C5:8 A4:8 B4:8 E4:8'], ['str', 0.033, 'G4:8 C5:8 D5:8 G4:8 E5:8 C5:8 D5:8 G4:8'], ['bass', 0.13, 'C2:4 G2:4 F2:4 C3:4 G2:4 D3:4 C2:4 G2:4 A2:4 E3:4 F2:4 C3:4 G2:4 D3:4 C2:4 G2:4'], ['dr', 0.26, 'C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1 C2:2 D2:1 D2:1'], ['dr', 0.039, 'F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2 F#2:2']] },
    sad32: { bpm: 66, rv: 1, p: [['ep', 0.156, 'E5:4 C5:2 A4:2 B4:4 G4:4 A4:2 C5:2 F5:4 E5:6 G4:2 F5:4 D5:2 A4:2 C5:4 E5:4 D5:2 B4:2 G#4:4 A4:8'], ['str', 0.033, 'A4:8 E4:8 F4:8 C4:8 D4:8 A4:8 E4:8 A4:8'], ['str', 0.033, 'C5:8 G4:8 A4:8 E4:8 F4:8 C5:8 G#4:8 C5:8'], ['str', 0.033, 'E5:8 B4:8 C5:8 G4:8 A4:8 E5:8 B4:8 E5:8'], ['bass', 0.117, 'A2:8 E2:8 F2:8 C2:8 D2:8 A2:8 E2:8 A2:8']] },
    victory: { bpm: 140, p: [['square', 0.1, 'G5:2 C6:2 E6:2 G6:2 E6:2 C6:2 D6:4 F5:2 B5:2 D6:2 F6:2 D6:2 B5:2 C6:8'], ['triangle', 0.22, 'C3:4 E3:4 C3:4 G2:4 G2:4 B2:4 C3:8']] },
  };
  const tick = () => {
    if (!ac || !parts.length) return;
    const now = ac.currentTime, end = now + 0.25;
    while (sched < end) {
      parts.forEach(pt => { while (pt.t < sched + 0.06 && pt.t < end) { const [m, l] = pt.notes[pt.i]; const d = l * pt.step; if (m) play(pt.type, m, pt.t, Math.max(0.05, d * 0.92), pt.v); pt.t += d; pt.i++; if (pt.i >= pt.notes.length) { pt.i = 0; pt.loops++; pt.t = t0 + pt.loops * loopLen; } } });
      sched += 0.05;
    }
  };
  const bgm = name => {
    if (name === cur) return; cur = name || 'none'; parts = []; clearInterval(timer);
    const s = SONGS[cur]; rvOn = !!(s && s.rv); if (!s || !ctx()) return;
    const step = 60 / s.bpm / 2; parts = s.p.map(([type, v, str]) => ({ type, v, notes: parse(str), step, i: 0, t: 0, loops: 0 }));
    loopLen = Math.max(...parts.map(p => p.notes.reduce((a, n) => a + n[1], 0) * step));
    t0 = ac.currentTime + 0.08; sched = t0; parts.forEach(p => (p.t = t0)); timer = setInterval(tick, 50); tick();
  };
  // 録音した 効果音 (se/<ファイル>.wav)。読みこめるまでは ピコピコ音で
  const WAVK = { ok: 'ok', cancel: 'back', heal: 'heal', lvup: 'level', chest: 'chest', hit: 'strike', crit: 'slash', slash: 'slash', fire: 'fire', ice: 'ice', bolt: 'bolt', void: 'void', shield: 'shield' };
  const WAVB = {}, WAVF = { fire: 'magic', ice: 'magic', bolt: 'magic', void: 'magic', shield: 'item', slash: 'crit' }; let wavLoad = false;
  const loadWav = () => { if (wavLoad || !ac) return; wavLoad = true; [...new Set(Object.values(WAVK))].forEach(f => fetch((window.PC_BASE || '') + 'se/' + f + '.wav').then(r => r.ok ? r.arrayBuffer() : Promise.reject()).then(b => new Promise((ok, ng) => ac.decodeAudioData(b, ok, ng))).then(buf => { WAVB[f] = buf; }).catch(() => {})); };
  return {
    se: n => { if (!ctx()) return; loadWav(); const b = WAVB[WAVK[n]]; if (b) { const src = ac.createBufferSource(), g = ac.createGain(); g.gain.value = 0.55; src.buffer = b; src.connect(g); g.connect(master); src.start(); return; } const m = SE[n] ? n : WAVF[n]; if (m && SE[m]) SE[m](ac.currentTime + 0.01); },
    bgm, stop: () => bgm('none'), cur: () => cur, unlock: () => { ctx(); loadWav(); },
    setVol: v => { vol = v; if (master) master.gain.value = v; },
  };
})();
