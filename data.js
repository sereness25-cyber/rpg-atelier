'use strict';
/* RPGアトリエ: ドット絵(タイル・キャラ・敵)をすべてプログラムで描く */
const TS = 16;
const mkc = (w, h) => { const c = document.createElement('canvas'); c.width = w; c.height = h; return c; };
const rndS = s => () => (s = (s * 16807) % 2147483647) / 2147483647;
const R = (c, x, y, w, h, col) => { c.fillStyle = col; c.fillRect(x, y, w, h); };
const speck = (c, cols, n, seed) => { const r = rndS(seed); for (let i = 0; i < n; i++) { c.fillStyle = cols[i % cols.length]; c.fillRect((r() * 16) | 0, (r() * 16) | 0, 1, 1); } };
const disc = (c, cx, cy, r, col, sy = 1) => { c.fillStyle = col; for (let y = Math.floor(cy - r * sy); y <= cy + r * sy; y++) for (let x = Math.floor(cx - r); x <= cx + r; x++) { const dx = x + 0.5 - cx, dy = (y + 0.5 - cy) / sy; if (dx * dx + dy * dy <= r * r) c.fillRect(x, y, 1, 1); } };
const grass = (c, s = 7) => { R(c, 0, 0, 16, 16, '#5cab3e'); speck(c, ['#4c9832', '#72c250', '#4c9832'], 26, s); };
const bricks = (c, base, dark, hi) => { R(c, 0, 0, 16, 16, base); for (let y = 0; y < 16; y += 4) { R(c, 0, y + 3, 16, 1, dark); R(c, 0, y, 16, 1, hi); const o = (y / 4) % 2 ? 4 : 0; for (let x = o; x < 16; x += 8) R(c, x, y, 1, 3, dark); } };
const roof = (c, base, dark) => { R(c, 0, 0, 16, 16, base); for (let y = 2; y < 16; y += 4) { R(c, 0, y + 1, 16, 1, dark); const o = (y / 4) % 2 ? 0 : 4; for (let x = o; x < 16; x += 8) R(c, x, y - 2, 1, 3, dark); } };
const water = (c, f, base, hi) => { R(c, 0, 0, 16, 16, base); for (let y = 2; y < 16; y += 5) { const o = (y * 3 + f * 4) % 16; R(c, o, y, 4, 1, hi); R(c, (o + 9) % 16, y + 2, 3, 1, hi); } };

const TILES = {};
const T = (id, n, p, draw, o = {}) => (TILES[id] = { id, n, p, draw, up: id >= 30, ...o });
T(1, '草', 1, c => grass(c));
T(2, '花畑', 1, c => { grass(c, 3); [[3, 4, '#ff6b8a'], [10, 3, '#ffd84a'], [6, 10, '#ffffff'], [12, 11, '#ff6b8a'], [2, 13, '#ffd84a']].forEach(([x, y, k]) => { R(c, x, y, 2, 2, k); R(c, x, y + 2, 1, 1, '#3e7f2a'); }); });
T(3, '土の道', 1, c => { R(c, 0, 0, 16, 16, '#c89a5a'); speck(c, ['#b3884c', '#d8ad70'], 22, 5); });
T(4, '砂', 1, c => { R(c, 0, 0, 16, 16, '#e8d28e'); speck(c, ['#d6bd76', '#f4e2a6'], 20, 9); });
T(5, '水', 0, (c, f = 0) => water(c, f, '#3a7bd5', '#6ea6ee'), { anim: 4 });
T(6, '深い水', 0, (c, f = 0) => water(c, f, '#2650a0', '#3d6cc0'), { anim: 4 });
T(7, '森', 0, c => { grass(c, 11); R(c, 7, 11, 2, 4, '#6b4423'); disc(c, 8, 7, 6, '#2f7a2a'); disc(c, 7, 6, 3.5, '#45963a'); R(c, 5, 4, 2, 1, '#5cb04a'); });
T(8, '岩山', 0, c => { grass(c, 13); for (let y = 2; y < 16; y++) { const w = Math.round((y - 1) * 0.55); R(c, 8 - w, y, w, 1, '#a6a6ae'); R(c, 8, y, w, 1, '#82828c'); } R(c, 7, 2, 2, 3, '#ffffff'); R(c, 6, 4, 4, 1, '#ffffff'); });
T(9, '石の床', 1, c => { R(c, 0, 0, 16, 16, '#9b9ba6'); R(c, 0, 0, 16, 1, '#85858f'); R(c, 0, 8, 16, 1, '#85858f'); R(c, 0, 0, 1, 8, '#85858f'); R(c, 8, 8, 1, 8, '#85858f'); speck(c, ['#a8a8b2'], 8, 4); });
T(10, '木の床', 1, c => { R(c, 0, 0, 16, 16, '#b47b45'); for (let y = 3; y < 16; y += 4) R(c, 0, y, 16, 1, '#946032'); R(c, 5, 0, 1, 3, '#946032'); R(c, 12, 4, 1, 3, '#946032'); R(c, 3, 8, 1, 3, '#946032'); R(c, 10, 12, 1, 3, '#946032'); });
T(11, '石の壁', 0, c => bricks(c, '#6f6f7c', '#4f4f5a', '#8a8a96'));
T(12, 'レンガの壁', 0, c => bricks(c, '#b25a3c', '#83402a', '#c8704f'));
T(13, '赤い屋根', 0, c => roof(c, '#c23b2e', '#8e2a20'));
T(14, '青い屋根', 0, c => roof(c, '#2f62b0', '#1f4888'));
T(15, '橋', 1, (c, f = 0) => { water(c, f, '#3a7bd5', '#6ea6ee'); R(c, 0, 2, 16, 12, '#a8743e'); for (let x = 3; x < 16; x += 4) R(c, x, 2, 1, 12, '#7e5428'); R(c, 0, 2, 16, 1, '#6a4420'); R(c, 0, 13, 16, 1, '#6a4420'); }, { anim: 4 });
T(16, '雪', 1, c => { R(c, 0, 0, 16, 16, '#eef3f9'); speck(c, ['#d6e2ee', '#ffffff'], 18, 21); });
T(17, '洞くつの床', 1, c => { R(c, 0, 0, 16, 16, '#6b5848'); speck(c, ['#5a493b', '#7c6858'], 24, 17); });
T(18, '洞くつの壁', 0, c => { R(c, 0, 0, 16, 16, '#3d322a'); disc(c, 4, 5, 3, '#54463a'); disc(c, 11, 11, 4, '#54463a'); disc(c, 12, 3, 2, '#4a3d32'); R(c, 3, 3, 2, 1, '#6a5a4a'); R(c, 10, 8, 2, 1, '#6a5a4a'); });
T(19, 'じゅうたん', 1, c => { R(c, 0, 0, 16, 16, '#a52a3c'); R(c, 0, 0, 16, 1, '#e0b84a'); R(c, 0, 15, 16, 1, '#e0b84a'); R(c, 7, 6, 2, 4, '#e0b84a'); R(c, 6, 7, 4, 2, '#e0b84a'); });
T(20, 'やみ', 0, c => R(c, 0, 0, 16, 16, '#000000'));
T(21, '毒の沼', 1, c => { R(c, 0, 0, 16, 16, '#6b3a8c'); speck(c, ['#8a50b0', '#5a2e78'], 22, 31); disc(c, 10, 6, 1.5, '#a070c8'); });
T(22, '溶岩', 0, (c, f = 0) => { R(c, 0, 0, 16, 16, '#d8461c'); disc(c, (4 + f * 3) % 16, 5, 2.5, '#ff9a30'); disc(c, (11 + f * 2) % 16, 11, 2, '#ffc040'); }, { anim: 4 });
T(23, '城の床', 1, c => { R(c, 0, 0, 16, 16, '#c8c0b0'); R(c, 0, 0, 8, 8, '#b0a898'); R(c, 8, 8, 8, 8, '#b0a898'); });
T(24, '畑', 1, c => { R(c, 0, 0, 16, 16, '#8a5a32'); for (let y = 1; y < 16; y += 4) { R(c, 0, y, 16, 1, '#6e4426'); for (let x = 1; x < 16; x += 4) R(c, x, y - 1, 2, 2, '#4caa3a'); } });
// 上の層(すきとおる)
T(30, '花', 1, c => { [[3, 4, '#ff6b8a'], [11, 6, '#ffd84a'], [6, 11, '#ffffff'], [12, 12, '#b48cff']].forEach(([x, y, k]) => { R(c, x - 1, y, 3, 1, k); R(c, x, y - 1, 1, 3, k); R(c, x, y, 1, 1, '#ffe680'); R(c, x, y + 2, 1, 2, '#3e7f2a'); }); });
T(31, '草むら', 1, c => { [[2, 9], [8, 5], [11, 12], [5, 13]].forEach(([x, y]) => { R(c, x, y, 1, 3, '#2f7a2a'); R(c, x + 2, y - 1, 1, 4, '#3e8f32'); R(c, x + 4, y + 1, 1, 2, '#2f7a2a'); }); });
T(32, 'たる', 0, c => { R(c, 3, 2, 10, 13, '#9a6232'); R(c, 2, 4, 12, 9, '#9a6232'); R(c, 2, 5, 12, 1, '#55555f'); R(c, 2, 11, 12, 1, '#55555f'); R(c, 4, 2, 8, 2, '#c0843f'); R(c, 4, 6, 1, 5, '#b8783a'); });
T(33, 'つぼ', 0, c => { disc(c, 8, 10, 5, '#5a7ab8'); R(c, 6, 2, 4, 4, '#5a7ab8'); R(c, 5, 2, 6, 1, '#3f5a90'); R(c, 6, 8, 2, 3, '#8aa8e0'); });
T(34, 'つくえ', 0, c => { R(c, 1, 5, 14, 6, '#a0662e'); R(c, 1, 5, 14, 1, '#c08040'); R(c, 2, 11, 2, 4, '#7a4c22'); R(c, 12, 11, 2, 4, '#7a4c22'); });
T(35, '本だな', 0, c => { R(c, 1, 1, 14, 15, '#7a4c22'); for (let y = 3; y < 15; y += 4) { R(c, 2, y - 1, 12, 3, '#3a2412'); ['#c33', '#36c', '#3a3', '#cc3', '#a3c', '#c63'].forEach((k, i) => R(c, 2 + i * 2, y - 1, 1, 3, k)); } });
T(36, 'ベッド', 0, c => { R(c, 2, 1, 12, 14, '#8a5a2e'); R(c, 3, 2, 10, 4, '#ffffff'); R(c, 3, 6, 10, 8, '#4a7ad0'); R(c, 3, 6, 10, 1, '#6a9af0'); });
T(37, 'さく', 0, c => { R(c, 0, 6, 16, 2, '#c8a070'); R(c, 0, 11, 16, 2, '#c8a070'); for (let x = 1; x < 16; x += 5) R(c, x, 3, 2, 12, '#a07848'); });
T(38, '石ぞう', 0, c => { R(c, 4, 12, 8, 3, '#7c7c88'); disc(c, 8, 5, 3, '#a8a8b4'); R(c, 6, 8, 4, 4, '#a8a8b4'); R(c, 7, 4, 1, 1, '#6c6c78'); });
T(39, '木の上(くぐれる)', 1, c => { disc(c, 8, 8, 7, '#2f7a2a'); disc(c, 6, 6, 4, '#45963a'); }, { over: 1 });
T(40, 'まど', 0, c => { R(c, 3, 3, 10, 9, '#5a3a1c'); R(c, 4, 4, 8, 7, '#9ad0f0'); R(c, 7, 4, 1, 7, '#5a3a1c'); R(c, 4, 7, 8, 1, '#5a3a1c'); });
T(41, 'かがり火', 0, (c, f = 0) => { R(c, 7, 7, 2, 8, '#6b4423'); R(c, 5, 7, 6, 2, '#55555f'); disc(c, 8, 4, 2.5 + (f % 2) * 0.5, '#ff8a20'); disc(c, 8, 4.5, 1.2, '#ffe060'); }, { anim: 4 });
T(42, 'しげみ', 0, c => { disc(c, 8, 9, 6, '#2f7a2a'); disc(c, 6, 7, 3, '#45963a'); });
const TILE_IDS = Object.keys(TILES).map(Number);
// パーツの しゅるい (マップ編集で わけて 見る)
const TCATS = [['n', '🌿 しぜん', [1, 2, 3, 4, 7, 8, 16, 24, 30, 31, 39, 42]], ['w', '💧 水・きけん', [5, 6, 15, 21, 22]], ['b', '🏠 たてもの', [9, 10, 11, 12, 13, 14, 19, 23, 40]], ['c', '🕳 どうくつ', [17, 18, 20]], ['o', '🪑 もの', [32, 33, 34, 35, 36, 37, 38, 41]]];
const TC = new Map();
const tileCv = (id, f = 0) => {
  const t = TILES[id]; if (!t) return null; f = t.anim ? f % t.anim : 0;
  const k = id + ':' + f; let c = TC.get(k); if (c) return c;
  c = mkc(TS, TS); t.draw(c.getContext('2d'), f); TC.set(k, c); return c;
};

// つながる 地形: 水・道・砂などの ふちに となりの 地面を まぜて しぜんに つなげる (地図の データは そのまま、描くときだけ)
// AC = つなげる 地形と 高さ (高い ほうが ひくい ほうに はみだす) / SOFTB = はみだす 地面 (森・岩山は 草)
const AC = { 6: 0, 5: 1, 22: 1, 21: 2, 3: 4, 4: 4, 16: 5 }, SOFTB = { 1: 1, 2: 2, 24: 24, 17: 17, 7: 1, 8: 1 }, FOAM = { 5: 1, 6: 1 };
const acSrc = (self, nb) => nb == null || nb < 0 || nb === self ? 0 : AC[nb] != null ? (AC[nb] > AC[self] ? nb : 0) : (SOFTB[nb] || 0);
const acNoise = (i, s) => 3 + ((i * 5 + s * 7) % 4 === 0 ? 1 : 0) - ((i * 3 + s) % 5 === 0 ? 1 : 0);
// どの ピクセルを どの となりから とるか (-1 = じぶん)。s: 上右下左の となり、d: 右上 右下 左下 左上
const acPick = (x, y, s, d) => {
  const dep = [acNoise(x, 0), acNoise(y, 1), acNoise(x, 2), acNoise(y, 3)], dist = [y, 15 - x, 15 - y, x];
  let best = -1, bv = 99;
  for (let k = 0; k < 4; k++) if (s[k] && dist[k] < dep[k] && dist[k] - dep[k] < bv) { bv = dist[k] - dep[k]; best = k; }
  if (best >= 0) return best;
  const R = 6, C = [[0, 1, 15 - R, R], [1, 2, 15 - R, 15 - R], [2, 3, R, 15 - R], [3, 0, R, R]];   // 2つの ふちが あいている かどは まるく
  for (const [a, b, cx, cy] of C) if (s[a] && s[b]) { const inX = a === 1 || b === 1 ? x > cx : x < cx, inY = a === 2 || b === 2 ? y > cy : y < cy; if (inX && inY && (x - cx) ** 2 + (y - cy) ** 2 > (R - 2.5) ** 2) return dist[a] < dist[b] ? a : b; }
  const D = [[0, 1, 15, 0], [1, 2, 15, 15], [2, 3, 0, 15], [3, 0, 0, 0]];   // かどだけ ちがう ときは 小さく かじる
  for (let k = 0; k < 4; k++) { const [a, b, cx, cy] = D[k]; if (d[k] && !s[a] && !s[b] && (x - cx) ** 2 + (y - cy) ** 2 < 10) return 4 + k; }
  return -1;
};
const ACC = new Map();
// n = となりの タイル [上, 右, 下, 左, 右上, 右下, 左下, 左上] (-1 = 地図の そと)
const tileAuto = (id, f, n) => {
  if (AC[id] == null) return tileCv(id, f);
  const s = [0, 1, 2, 3].map(k => acSrc(id, n[k])), d = [4, 5, 6, 7].map(k => acSrc(id, n[k]));
  if (!s.some(Boolean) && !d.some(Boolean)) return tileCv(id, f);
  const t = TILES[id], ff = t.anim ? f % t.anim : 0, key = id + ':' + ff + ':' + s.join(',') + ':' + d.join(','); let c = ACC.get(key); if (c) return c;
  c = mkc(TS, TS); const x = c.getContext('2d'); x.drawImage(tileCv(id, ff), 0, 0); const im = x.getImageData(0, 0, TS, TS), src = [...s, ...d].map(k => k ? tileCv(k, ff).getContext('2d').getImageData(0, 0, TS, TS).data : null);
  const bs = s.map(Boolean), ds = d.map(Boolean), band = new Uint8Array(256);
  for (let yy = 0; yy < 16; yy++) for (let xx = 0; xx < 16; xx++) { const k = acPick(xx, yy, bs, ds); if (k < 0) continue; band[yy * 16 + xx] = 1; const i = (yy * 16 + xx) * 4, q = src[k]; im.data[i] = q[i]; im.data[i + 1] = q[i + 1]; im.data[i + 2] = q[i + 2]; im.data[i + 3] = 255; }
  if (FOAM[id]) for (let yy = 0; yy < 16; yy++) for (let xx = 0; xx < 16; xx++) { if (band[yy * 16 + xx]) continue; const nb = (xx > 0 && band[yy * 16 + xx - 1]) || (xx < 15 && band[yy * 16 + xx + 1]) || (yy > 0 && band[(yy - 1) * 16 + xx]) || (yy < 15 && band[(yy + 1) * 16 + xx]); if (!nb) continue; const i = (yy * 16 + xx) * 4; im.data[i] = Math.round(im.data[i] * 0.4 + 230 * 0.6); im.data[i + 1] = Math.round(im.data[i + 1] * 0.4 + 244 * 0.6); im.data[i + 2] = Math.round(im.data[i + 2] * 0.4 + 255 * 0.6); }
  x.putImageData(im, 0, 0); ACC.set(key, c); return c;
};
const acNb = (L, w, h, x, y) => [[0, -1], [1, 0], [0, 1], [-1, 0], [1, -1], [1, 1], [-1, 1], [-1, -1]].map(([dx, dy]) => { const X = x + dx, Y = y + dy; return X < 0 || Y < 0 || X >= w || Y >= h ? -1 : L[Y * w + X]; });
const tileAt0 = (m, x, y, f) => { const id = m.L0[y * m.w + x]; return AC[id] == null ? tileCv(id, f) : tileAuto(id, f, acNb(m.L0, m.w, m.h, x, y)); };

/* ---------- キャラ ---------- */
const outline = (c, col = '#18161f') => {
  const x = c.getContext('2d'), d = x.getImageData(0, 0, c.width, c.height), w = c.width, h = c.height, a = i => d.data[i * 4 + 3] > 40;
  const add = [];
  for (let y = 0; y < h; y++) for (let X = 0; X < w; X++) { const i = y * w + X; if (a(i)) continue; if ((X > 0 && a(i - 1)) || (X < w - 1 && a(i + 1)) || (y > 0 && a(i - w)) || (y < h - 1 && a(i + w))) add.push([X, y]); }
  x.fillStyle = col; add.forEach(([X, y]) => x.fillRect(X, y, 1, 1));
};
const human = (c, s, d, f) => {
  const sk = s.skin || '#f2c79a', hr = s.hair || '#5a3a1c', bd = s.body || '#4a7ad0', lg = s.legs || '#3b3b4f', ey = '#222';
  // 足
  if (s.robe) { R(c, 4, 11, 8, 4, bd); R(c, f ? 4 : 9, 15, 3, 1, '#2a2a2a'); R(c, f ? 9 : 4, 14, 3, 1, bd); }
  else if (d === 0 || d === 3) { R(c, 5, 12, 2, f ? 2 : 3, lg); R(c, 9, 12, 2, f ? 3 : 2, lg); R(c, 5, f ? 14 : 15, 2, 1, '#2a2a2a'); R(c, 9, f ? 15 : 14, 2, 1, '#2a2a2a'); }
  else { R(c, f ? 5 : 6, 12, 2, 3, lg); R(c, f ? 9 : 8, 12, 2, 3, lg); R(c, f ? 5 : 6, 15, 2, 1, '#2a2a2a'); R(c, f ? 9 : 8, 15, 2, 1, '#2a2a2a'); }
  // マント(うしろ)
  if (s.cape && d !== 0) R(c, d === 3 ? 3 : 9, 8, d === 3 ? 10 : 4, 6, s.cape);
  // からだ・うで
  R(c, 4, 8, 8, 5, bd); if (s.belt) R(c, 4, 11, 8, 1, s.belt);
  if (d === 0 || d === 3) { R(c, 3, 8, 1, 4, bd); R(c, 12, 8, 1, 4, bd); R(c, 3, 12, 1, 1, sk); R(c, 12, 12, 1, 1, sk); if (s.cape && d === 0) { R(c, 3, 8, 1, 5, s.cape); R(c, 12, 8, 1, 5, s.cape); } }
  else { R(c, 6, 9, 2, 3, s.arm || bd); R(c, 6, 12, 2, 1, sk); }
  // 頭
  if (d === 0) { R(c, 4, 2, 8, 7, sk); R(c, 4, 1, 8, 3, hr); R(c, 3, 2, 1, s.long ? 8 : 4, hr); R(c, 12, 2, 1, s.long ? 8 : 4, hr); R(c, 6, 5, 1, 2, ey); R(c, 9, 5, 1, 2, ey); if (s.beard) R(c, 5, 7, 6, 3, s.beardC || '#e8e8e8'); else R(c, 7, 7, 2, 1, '#d89a7a'); }
  else if (d === 3) { R(c, 4, 1, 8, 8, hr); R(c, 3, 2, 1, s.long ? 8 : 5, hr); R(c, 12, 2, 1, s.long ? 8 : 5, hr); if (s.long) R(c, 4, 9, 8, 2, hr); }
  else { R(c, 4, 2, 8, 7, sk); R(c, 4, 1, 9, 3, hr); R(c, 9, 3, 4, 5, hr); if (s.long) R(c, 10, 3, 3, 8, hr); R(c, 5, 5, 1, 2, ey); if (s.beard) R(c, 4, 7, 5, 3, s.beardC || '#e8e8e8'); }
  // ぼうし
  if (s.hat === 'crown') { R(c, 5, 0, 6, 2, '#ffd23a'); R(c, 5, -1, 1, 1, '#ffd23a'); R(c, 8, -1, 1, 1, '#ffd23a'); R(c, 7, 0, 2, 1, '#e33'); }
  if (s.hat === 'helm') { R(c, 3, 0, 10, 4, s.hatC || '#a0a6b0'); R(c, 3, 4, 1, 3, s.hatC || '#a0a6b0'); R(c, 12, 4, 1, 3, s.hatC || '#a0a6b0'); if (d !== 3) R(c, d === 0 ? 4 : 4, 3, d === 0 ? 8 : 5, 1, '#6a707a'); }
  if (s.hat === 'wizard') { const k = s.hatC || '#5a3a9a'; R(c, 2, 2, 12, 2, k); R(c, 4, 0, 8, 2, k); R(c, 6, -2, 4, 2, k); R(c, 7, -4, 3, 2, k); }
  if (s.hat === 'hood') { const k = s.hatC || '#2a2a34'; R(c, 3, 1, 10, 3, k); R(c, 3, 1, 1, 7, k); R(c, 12, 1, 1, 7, k); if (d === 3) R(c, 4, 1, 8, 8, k); }
  if (s.hat === 'ribbon') { R(c, 9, 0, 4, 2, s.hatC || '#ff4a7a'); R(c, 10, 1, 2, 1, '#ffffff'); }
};
const CHARS = {
  hero: ['ゆうしゃ', { hair: '#6a3d1e', body: '#2f6fd6', legs: '#3a3a50', cape: '#c8352e', belt: '#8a5a2a' }],
  heroine: ['せんし(女)', { hair: '#e8b13a', long: 1, body: '#d6457a', legs: '#5a2a3a', belt: '#ffd23a', hat: 'ribbon' }],
  mage: ['まほうつかい', { hair: '#dddddd', robe: 1, body: '#5a3a9a', hat: 'wizard' }],
  knight: ['きし', { body: '#8a8fa0', legs: '#555560', hat: 'helm', cape: '#2a5ab0' }],
  priest: ['そうりょ', { hair: '#3a6ad0', robe: 1, body: '#eeeef4', belt: '#ffd23a' }],
  thief: ['とうぞく', { hair: '#222222', body: '#3a3a44', legs: '#22222a', hat: 'hood' }],
  man: ['むらびと(男)', { hair: '#3b2a1a', body: '#6aa05a', legs: '#6b4a2a' }],
  woman: ['むらびと(女)', { hair: '#8a4a2a', long: 1, robe: 1, body: '#c8823a' }],
  oldman: ['おじいさん', { hair: '#dddddd', beard: 1, robe: 1, body: '#7a6a5a' }],
  oldwoman: ['おばあさん', { hair: '#cccccc', robe: 1, body: '#8a5a8a' }],
  boy: ['男の子', { hair: '#222222', body: '#e0a020', legs: '#2a4a8a' }],
  girl: ['女の子', { hair: '#c05a2a', long: 1, robe: 1, body: '#ff8ab0', hat: 'ribbon', hatC: '#ffffff' }],
  soldier: ['へいし', { body: '#3a6a9a', legs: '#33333d', hat: 'helm', belt: '#8a5a2a' }],
  king: ['おうさま', { hair: '#dddddd', beard: 1, robe: 1, body: '#a02a3a', hat: 'crown', cape: '#a02a3a' }],
  princess: ['おひめさま', { hair: '#f0c040', long: 1, robe: 1, body: '#f08ab0', hat: 'crown' }],
  merchant: ['しょうにん', { hair: '#55442a', body: '#2e8a5a', legs: '#4a3a2a', belt: '#eeeeee' }],
  innkeeper: ['やどや', { hair: '#7a3a1a', long: 1, robe: 1, body: '#4a8ad0', belt: '#ffffff' }],
  ghostc: ['なぞの人', { hair: '#222222', robe: 1, body: '#2a2a34', hat: 'hood', hatC: '#4a2a5a' }],
};
const OBJS = {
  air: ['ひこうせん', (c, f) => { const y = f ? 1 : 0; R(c, 2, 1 + y, 12, 5, '#d84a3a'); R(c, 3, 0 + y, 10, 1, '#e86a5a'); R(c, 2, 5 + y, 12, 1, '#a8302a'); R(c, 4, 2 + y, 8, 1, '#f08a7a'); R(c, 0, 2 + y, 2, 3, '#ffd23a'); R(c, 14, 2 + y, 2, 3, '#ffd23a');
    R(c, 4, 6 + y, 1, 3, '#6b4423'); R(c, 11, 6 + y, 1, 3, '#6b4423'); R(c, 3, 9 + y, 10, 3, '#a8682a'); R(c, 3, 9 + y, 10, 1, '#c8843a'); R(c, 5, 10 + y, 1, 1, '#7ad8ff'); R(c, 8, 10 + y, 1, 1, '#7ad8ff'); R(c, 11, 10 + y, 1, 1, '#7ad8ff'); R(c, f ? 1 : 13, 10 + y, 2, 1, '#e8e8f0'); }],
  ship: ['ふね', (c, f) => { const y = f ? 1 : 0; R(c, 7, 1 + y, 1, 9, '#6b4423'); R(c, 8, 2 + y, 5, 6, '#f4f4f4'); R(c, 8, 7 + y, 5, 1, '#c8c8d0'); R(c, 3, 3 + y, 4, 5, '#e8e8f0'); R(c, 7, 0 + y, 3, 1, '#e04040'); R(c, 1, 9 + y, 14, 2, '#a8682a'); R(c, 2, 11 + y, 12, 2, '#8a5020'); R(c, 4, 13 + y, 8, 1, '#6b3a14'); R(c, 1, 9 + y, 14, 1, '#c8843a'); R(c, 4, 10 + y, 1, 1, '#ffd23a'); R(c, 8, 10 + y, 1, 1, '#ffd23a'); R(c, 12, 10 + y, 1, 1, '#ffd23a'); R(c, f ? 0 : 2, 14, 3, 1, '#ffffff'); R(c, f ? 13 : 11, 14, 3, 1, '#ffffff'); }],
  chest: ['たからばこ', c => { R(c, 2, 6, 12, 9, '#a8682a'); R(c, 2, 4, 12, 4, '#c8843a'); R(c, 2, 8, 12, 1, '#6a4018'); R(c, 7, 7, 2, 3, '#ffd23a'); R(c, 2, 6, 1, 9, '#ffd23a'); R(c, 13, 6, 1, 9, '#ffd23a'); }],
  chest_open: ['あいた たからばこ', c => { R(c, 2, 8, 12, 7, '#a8682a'); R(c, 2, 3, 12, 4, '#c8843a'); R(c, 3, 7, 10, 2, '#2a1a0a'); R(c, 2, 8, 1, 7, '#ffd23a'); R(c, 13, 8, 1, 7, '#ffd23a'); }],
  door: ['とびら', c => { R(c, 2, 1, 12, 15, '#7a4a20'); R(c, 3, 2, 10, 14, '#a8682a'); R(c, 7, 2, 1, 14, '#7a4a20'); R(c, 10, 9, 1, 2, '#ffd23a'); }],
  stairs_down: ['くだり階段', c => { for (let i = 0; i < 5; i++) R(c, 2 + i, 2 + i * 3, 12 - i * 2, 3, i % 2 ? '#55555f' : '#6f6f7c'); R(c, 6, 14, 4, 2, '#000'); }],
  stairs_up: ['のぼり階段', c => { for (let i = 0; i < 5; i++) R(c, 2, 2 + i * 3, 12, 3, i % 2 ? '#9b9ba6' : '#b8b8c2'); }],
  sign: ['かんばん', c => { R(c, 7, 9, 2, 7, '#6b4423'); R(c, 2, 3, 12, 7, '#c8a070'); R(c, 2, 3, 12, 1, '#a07848'); R(c, 4, 5, 8, 1, '#6b4423'); R(c, 4, 7, 6, 1, '#6b4423'); }],
  crystal: ['ひかる石', (c, f) => { const k = f ? '#7ae0ff' : '#4ab8f0'; R(c, 6, 2, 4, 12, k); R(c, 4, 5, 8, 6, k); R(c, 7, 3, 1, 6, '#ffffff'); R(c, 5, 14, 6, 2, '#55555f'); }],
  grave: ['おはか', c => { R(c, 4, 4, 8, 11, '#8a8a96'); R(c, 5, 3, 6, 1, '#8a8a96'); R(c, 7, 6, 2, 5, '#5a5a66'); R(c, 6, 7, 4, 1, '#5a5a66'); R(c, 2, 14, 12, 2, '#4a7a32'); }],
  warp: ['ひかり', (c, f) => { const k = f ? '#ffffff' : '#ffe680'; R(c, 7, 3, 2, 10, k); R(c, 3, 7, 10, 2, k); R(c, 5, 5, 6, 6, f ? '#ffe680' : '#fff4b0'); }],
  rock: ['いわ', c => { disc(c, 8, 10, 6, '#8a8a92'); disc(c, 6, 8, 3, '#a6a6ae'); }],
};
const SC = new Map();
// スプライト: 'c:hero' 'o:chest' 'img:<id>' 'none'  → 16x16 を 2コマ×4方向(下・左・右・上)
const spriteSheet = (id, P) => {
  let c = SC.get(id); if (c) return c;
  c = mkc(32, 64); const x = c.getContext('2d');
  if (id.startsWith('c:') && CHARS[id.slice(2)]) {
    const s = CHARS[id.slice(2)][1];
    for (const d of [0, 1, 3]) for (const f of [0, 1]) { const t = mkc(16, 16), tx = t.getContext('2d'); human(tx, s, d, f); outline(t); x.drawImage(t, f * 16, (d === 3 ? 3 : d) * 16); }
    for (const f of [0, 1]) { x.save(); x.translate(f * 16 + 16, 32); x.scale(-1, 1); x.drawImage(c, f * 16, 16, 16, 16, 0, 0, 16, 16); x.restore(); }
  } else if (id.startsWith('o:') && OBJS[id.slice(2)]) {
    for (const f of [0, 1]) { const t = mkc(16, 16); OBJS[id.slice(2)][1](t.getContext('2d'), f); outline(t); for (let d = 0; d < 4; d++) x.drawImage(t, f * 16, d * 16); }
  } else if (id.startsWith('img:') && P && P.images && IMGS.get(P.images[id.slice(4)])) {
    const im = IMGS.get(P.images[id.slice(4)]); for (let f = 0; f < 2; f++) for (let d = 0; d < 4; d++) x.drawImage(im, f * 16, d * 16 + (f ? 1 : 0), 16, 16 - (f ? 1 : 0));
  } else return null;
  SC.set(id, c); return c;
};
const IMGS = new Map();   // dataURL → Image
const loadImgs = P => Promise.all([...pcUsed(P).flatMap(pcFiles).map(n => pcLoad(n, P)), ...Object.values((P && P.images) || {}).map(u => IMGS.has(u) ? 0 : new Promise(ok => { const im = new Image(); im.onload = () => { IMGS.set(u, im); ok(); }; im.onerror = ok; im.src = u; }))]);
// イラストのキャラ 'pc:<key>' → chars/<key>.png (96x128 のコマ 3列×4方向 / 列: 一歩・立ち・一歩)
const PCHARS = [["squire", "見習い騎士"], ["traveler", "旅の少女"], ["cookgirl", "コックの女の子"], ["miner", "鉱夫"], ["bookgirl", "本好きの少女"], ["lady", "お嬢さま"], ["waitress", "看板娘"], ["postman", "郵便屋さん"], ["tailor", "仕立て屋"], ["grandpa", "おじいさん"], ["grandma", "おばあさん"], ["florist", "花かんむりの少女"], ["sunny", "ひまわりの女の子"], ["villageboy", "村の少年"], ["farmgirl", "村娘"], ["cook", "コックさん"], ["farmboy", "農家の少年"], ["forestboy", "森の少年"], ["monk", "修行僧"], ["catmaid", "ネコ耳メイド"], ["dancer", "おどり子"], ["pirate", "女海賊"], ["ninja", "くノ一"], ["alchemist", "錬金術師"], ["samurai", "わかざむらい"], ["elf", "エルフ"], ["smith", "かじ屋"], ["queen", "女王さま"], ["baker", "パン屋の娘"], ["sailor", "水兵"], ["witch", "魔女っ子"], ["rogue", "黒の剣士"], ["hero", "勇者"], ["carpenter", "大工"], ["doctor", "博士"], ["fisher", "漁師のおじいさん"], ["darklord", "魔王"], ["priest", "神官"], ["ranger", "狩人"], ["sage", "賢者"], ["nun", "シスター"], ["mayor", "村長さん"], ["wintergirl", "冬服の少女"], ["pinkwitch", "ピンクの魔女"]];
// 顔だけの キャラ
const PFONLY = [["bard", "吟遊詩人"], ["dragoon", "竜騎士"], ["fruit", "くだもの屋さん"], ["merchant", "旅の商人"], ["prince", "王子さま"]];
// モンスター 'pc:m_<key>' → chars/m_<key>.png (歩く絵, 3列×4方向) / chars/m_<key>_b.png (戦闘の絵)  [key, 名前, 歩く絵あり]
const MONS = [["m_flowerslime", "花スライム", 0], ["m_mushroom", "おばけキノコ", 1], ["m_firebat", "ほのおコウモリ", 1], ["m_wolf", "やみオオカミ", 1], ["m_beetle", "こがねカブト", 1], ["m_pumpkin", "パンプキンハット", 1], ["m_mimic", "ひとくいばこ", 1], ["m_orc", "オークせんし", 1], ["m_scorpion", "すいしょうサソリ", 1], ["m_ghostbride", "なげきの はなよめ", 1], ["m_golem", "クリスタルゴーレム", 1], ["m_rosewitch", "バラの魔女", 0], ["m_phoenix", "あおい ふしちょう", 1], ["m_dragon", "レッドドラゴン", 1], ["m_demonqueen", "まかいの じょおう", 1], ["m_radish", "はしりカブ", 0], ["m_caverat", "なきむしネズミ", 0], ["m_hornhare", "つのウサギ", 0], ["m_oaknut", "どんぐりへい", 0], ["m_splashgel", "しぶきスライム", 0], ["m_milkgel", "とろけプリン", 0], ["m_goldbee", "きんいろバチ", 0], ["m_dartfrog", "まだらガエル", 0], ["m_tusklet", "とっしんウリボウ", 0], ["m_venomgel", "どくどくゼリー", 0], ["m_clubgoblin", "こんぼうゴブリン", 0], ["m_jelly", "ぐるぐるクラゲ", 0], ["m_puffer", "トゲトゲフグ", 0], ["m_shellback", "ヤドカリへい", 0], ["m_foxfire", "ひのたまギツネ", 0], ["m_fangflower", "ひとくいバナ", 0], ["m_geodegel", "すいしょうゼリー", 0], ["m_rusthelm", "さびかぶと", 0], ["m_geodecrab", "いわしょうガニ", 0], ["m_redhorn", "ひとつめデビル", 0]];
const MONW = MONS.filter(a => a[2]).map(a => [a[0], a[1]]);
const MONB = new Set(MONS.map(a => a[0]));
const PCN = Object.fromEntries([...PCHARS, ...PFONLY, ...MONS.map(a => [a[0], a[1]])]);
// パーティの 人数 (1〜6) と 酒場に あずけられる 人数 (0〜99)
const PMAX = P => Math.max(1, Math.min(6, (P && P.pmax) || 4));
const SWN = P => Math.max(30, Math.min(500, (P && P.swN) | 0), ...Object.keys((P && P.swNames) || {}).map(Number).filter(n => n > 0 && n <= 500));
const VARN = P => Math.max(30, Math.min(500, (P && P.varN) | 0), ...Object.keys((P && P.varNames) || {}).map(Number).filter(n => n > 0 && n <= 500));
// 装備の しゅるい と 欄 (作品で 共通 / キャラごとに かえられる)
const ETYPES_DEF = [{ id: 'weapon', name: 'ぶき' }, { id: 'shield', name: '盾' }, { id: 'head', name: '頭' }, { id: 'armor', name: '体' }, { id: 'foot', name: '足' }, { id: 'acc', name: 'アクセサリー' }];
// ぼうぐ (ねだんの 数が ぼうぎょに なる 装備の しゅるい)
const DEF_TYPES = ['armor', 'shield', 'head', 'foot'];
// まえの データに 盾・頭・足を たす (1かいだけ)
const fixEtypes = P => { if (P.et2) return; P.et2 = true; if (!Array.isArray(P.etypes) || !P.etypes.length) return; ETYPES_DEF.forEach((d, i) => { if (!P.etypes.some(t => t.id === d.id)) P.etypes.splice(Math.min(i, P.etypes.length), 0, { ...d }); }); const a = P.etypes.find(t => t.id === 'armor'); if (a && a.name === 'よろい') a.name = '体'; };
const etypes = P => (P && Array.isArray(P.etypes) && P.etypes.length ? P.etypes : ETYPES_DEF);
const SLOTS_DEF = [{ n: 'ぶき', t: 'weapon' }, { n: 'よろい', t: 'armor' }, { n: 'アクセサリー', t: 'acc' }];
const slotsOf = (P, a) => (a && a.slotOn && Array.isArray(a.slots) && a.slots.length ? a.slots : P && Array.isArray(P.slots) && P.slots.length ? P.slots : SLOTS_DEF);
// 装備の カテゴリ: P.ecats = [{id, name}] (女性・剣士 など)。キャラの cats、アイテムの ecat (そうびできる カテゴリ) と onlyA (専用キャラ)。どちらも からなら だれでも
const ecats = P => (P && Array.isArray(P.ecats) ? P.ecats : []);
const canEquip = (P, a, aid, it) => { const oa = (it && it.onlyA) || [], oc = (it && it.ecat) || []; if (!oa.length && !oc.length) return true; if (oa.includes(aid)) return true; return ((a && a.cats) || []).some(c => oc.includes(c)); };
const isEquip = (P, it) => !!(it && etypes(P).some(t => t.id === it.kind));
// 効果 (装備・パッシブスキル・キャラの 特殊効果で おなじ): p_atk… のびる数, crit かいしん%, dbl 2かいこうげき, elw こうげき属性, ailA/ailAP こうげきで 状態異常,
// guard ふせぐ 状態異常, elr つよい属性, regen 毎ターン HP%, mpr 毎ターン MP, expUp / goldUp %, mpc しょうひMP へる%
const TR_ST = ['hp', 'mp', 'atk', 'def', 'spd'];
const TRK = ['cnt', 'cover', 'adds', 'slay', 'slayM', 'p_hp', 'p_mp', 'p_atk', 'p_def', 'p_spd', 'crit', 'dbl', 'bareA', 'bareC', 'bareDbl', 'elw', 'ailA', 'ailAP', 'guard', 'elr', 'regen', 'mpr', 'mpc', 'expUp', 'goldUp'];
// ダメージの 計算式: a = つかう人, b = あいて, v[1] = 変数。+ - * / % ( ) と min max rand abs floor round ceil。まちがいは NaN
const calcF = (src, a, b, v) => {
  const s = String(src || ''); let i = 0; const ws = () => { while (i < s.length && /\s/.test(s[i])) i++; }; const fail = () => { throw 0; };
  const id = () => { const m = /^[a-zA-Z_]\w*/.exec(s.slice(i)); if (!m) fail(); i += m[0].length; return m[0]; };
  const prim = () => { ws(); const ch = s[i];
    if (ch === '(') { i++; const x = add(); ws(); if (s[i] !== ')') fail(); i++; return x; }
    if (ch === '-') { i++; return -prim(); } if (ch === '+') { i++; return prim(); }
    const m = /^\d+(\.\d+)?/.exec(s.slice(i)); if (m) { i += m[0].length; return +m[0]; }
    const w = id(); ws();
    if ((w === 'a' || w === 'b') && s[i] === '.') { i++; const k = id(), o = w === 'a' ? a : b, val = o && o[k]; if (typeof val !== 'number') fail(); return val; }
    if (w === 'v' && s[i] === '[') { i++; const n = add(); ws(); if (s[i] !== ']') fail(); i++; return +(v && v[Math.floor(n)]) || 0; }
    const F = { min: Math.min, max: Math.max, abs: Math.abs, floor: Math.floor, round: Math.round, ceil: Math.ceil, rand: (x, y) => Math.floor(x + Math.random() * (y - x + 1)) }[w];
    if (F && s[i] === '(') { i++; const L = []; ws(); if (s[i] !== ')') for (;;) { L.push(add()); ws(); if (s[i] === ',') { i++; continue; } break; } if (s[i] !== ')') fail(); i++; if (!L.length) fail(); return F(...L); }
    fail(); };
  const mul = () => { let x = prim(); for (;;) { ws(); const o = s[i]; if (o !== '*' && o !== '/' && o !== '%') return x; i++; const y = prim(); x = o === '*' ? x * y : o === '/' ? (y ? x / y : 0) : (y ? x % y : 0); } };
  const add = () => { let x = mul(); for (;;) { ws(); const o = s[i]; if (o !== '+' && o !== '-') return x; i++; const y = mul(); x = o === '+' ? x + y : x - y; } };
  try { if (!s.trim()) return NaN; const r = add(); ws(); return i < s.length || !isFinite(r) ? NaN : r; } catch (e) { return NaN; }
};
const RMAX = P => P && P.rmax != null ? Math.max(0, Math.min(99, P.rmax | 0)) : 99;
const PCS = new Set(PCHARS.map(a => a[0]));
// 表情: 0 ふつう(= _face) / 1〜7 は <key>_e1〜7
// ステータスの 名前 (「設定」で かえられる)
const TERMS = [['hp', 'HP'], ['mp', 'MP'], ['atk', 'こうげき'], ['def', 'ぼうぎょ'], ['spd', 'すばやさ'], ['lv', 'レベル'], ['exp', 'けいけんち'], ['gold', 'G']];
// コマンドの 名前 (「設定」で かえられる)
// キャラごとの 戦闘コマンド (actor.bcmd)
const BCMD_DEF = ['b_fight', 'b_skill', 'b_item', 'b_guard', 'b_run', 'b_stance'];
const BCMD_C = [['b_fight', 'たたかう'], ['b_skill', 'わざ (ぜんぶ)'], ['b_item', 'どうぐ'], ['b_guard', 'ぼうぎょ'], ['b_run', 'にげる'], ['b_stance', 'かまえ'], ['sk', 'ひとつの わざ'], ['sg', 'わざの グループ']];
const CMDN = [['b_fight', 'たたかう'], ['b_skill', 'わざ'], ['b_item', 'どうぐ'], ['b_guard', 'ぼうぎょ'], ['b_run', 'にげる'], ['m_item', 'どうぐ'], ['m_skill', 'わざ'], ['m_equip', 'そうび'], ['m_status', 'つよさ'], ['m_order', 'ならびかえ'], ['m_tac', 'さくせん'], ['m_quest', 'クエスト'], ['m_rec', 'きろく'], ['m_save', 'セーブ'], ['m_title', 'タイトルへ'], ['b_stance', 'かまえ'], ['t_new', 'はじめから'], ['t_cont', 'つづきから']];
// まどの デザイン: [なかの 色 (r,g,b), ふちの 色]
const WTHEMES = [['blue', 'こい青 (いつもの)'], ['black', 'くろ'], ['wood', '木'], ['pink', 'ピンク'], ['green', 'みどり'], ['sky', 'そら色'], ['gold', '金の ふち']];
const WTC = { blue: ['8,12,40', '#ffffff'], black: ['12,12,14', '#d8d8d8'], wood: ['72,44,22', '#f0c890'], pink: ['96,32,74', '#ffc8e4'], green: ['14,52,32', '#b8f0c0'], sky: ['22,72,132', '#e6f6ff'], gold: ['22,16,42', '#ffd860'] };
const EXM = ['', '♪', 'anger', 'tear', '！', 'sweat', 'blush', '…'];
const EXN = ['ふつう', 'わらう', 'おこる', 'なく', 'おどろく', 'こまる', 'てれる', 'むっ'];
const PEX = new Set(['alchemist', 'cook', 'bard', 'waitress', 'forestboy', 'carpenter', 'catmaid', 'cookgirl', 'dancer', 'darklord', 'doctor', 'dragoon', 'elf', 'farmboy', 'fisher', 'florist', 'fruit', 'sunny', 'grandma', 'grandpa', 'squire', 'postman', 'monk', 'farmgirl', 'ninja', 'pirate', 'queen', 'bard', 'baker', 'hero', 'witch', 'merchant', 'priest', 'prince', 'ranger', 'sage', 'sailor', 'samurai']);
const hasEx = k => !!k && k.startsWith('pc:') && PEX.has(k.slice(3));
const pcFaceFile = (k, ex) => k + (ex > 0 && PEX.has(k) ? '_e' + ex : '_face');
const pcFiles = k => MONB.has(k) ? [...(MONW.some(a => a[0] === k) ? [k] : []), k + '_b'] : [...(PCS.has(k) ? [k] : []), k + '_face', ...(PEX.has(k) ? [1, 2, 3, 4, 5, 6, 7].map(i => k + '_e' + i) : [])];
const PCI = new Map();
const pcSrc = (k, P) => (P && P.pcData && P.pcData[k]) || (window.PC_BASE || '') + 'chars/' + k + '.png';
const pcImg = (k, P) => { let im = PCI.get(k); if (!im) { im = new Image(); im.src = pcSrc(k, P); PCI.set(k, im); } return im.complete && im.naturalWidth ? im : null; };
const pcLoad = (k, P) => new Promise(ok => { pcImg(k, P); const im = PCI.get(k); if (im.complete && im.naturalWidth) return ok(); im.addEventListener('load', ok, { once: true }); im.addEventListener('error', ok, { once: true }); });
const ICONS = [['sword', 'つるぎ'], ['flamesword', 'ほのおの つるぎ'], ['dagger', 'たんけん'], ['katana', 'かたな'], ['axe', 'おの'], ['hammer', 'ハンマー'], ['spear', 'やり'], ['trident', 'トライデント'], ['bow', 'ゆみ'], ['crossbow', 'ボウガン'], ['quiver', 'やの つつ'], ['shuriken', 'しゅりけん'], ['staff', 'まほうの つえ'], ['wand', 'ほしの ステッキ'], ['mace', 'トゲの こんぼう'], ['scythe', 'おおがま'], ['helm', 'かぶと'], ['wizhat', 'まほうの ぼうし'], ['crown', 'おうかん'], ['hood', 'フード'], ['plate', 'てつの よろい'], ['leather', 'かわの よろい'], ['robe', 'まほうの ローブ'], ['cape', 'マント'], ['woodshield', '木の たて'], ['holyshield', '聖なる たて'], ['gauntlet', 'こて'], ['leatherboots', 'かわの ブーツ'], ['ring', 'ゆびわ'], ['necklace', 'くびかざり'], ['bracelet', 'うでわ'], ['wingcharm', 'つばさの おまもり'], ['potion_r', '赤い くすり'], ['potion_b', '青い くすり'], ['potion_g', '緑の くすり'], ['elixir', '金の くすり'], ['herb', 'やくそう'], ['lavender', 'ラベンダー'], ['mushroom', 'きのこ'], ['rainbowfeather', 'にじいろの はね'], ['bread', 'パン'], ['meat', 'にく'], ['cheese', 'チーズ'], ['apple', 'りんご'], ['fish', 'さかな'], ['berry', 'きのみ'], ['honey', 'はちみつ'], ['soup', 'スープ'], ['key', 'カギ'], ['lock', 'カギ (しまった)'], ['chest', '宝箱'], ['coins', 'コイン'], ['bag', 'リュック'], ['map', '地図'], ['compass', '方位磁石'], ['hourglass', '砂時計'], ['letter', '手紙'], ['scroll', 'まきもの'], ['book', '本'], ['quill', '羽ペン'], ['lantern', 'ランタン'], ['rope', 'ロープ'], ['pickaxe', 'つるはし'], ['tent', 'テント'], ['fire', 'ほのお'], ['ice', 'こおり'], ['thunder', 'かみなり'], ['wind', 'かぜ'], ['water', 'みず'], ['earth', 'つち'], ['moon', 'つき'], ['sun', 'たいよう'], ['heart', 'ハート'], ['heal', 'かいふく'], ['angelwings', '天使の はね'], ['barrier', 'バリア'], ['skull', 'ドクロ'], ['shackle', 'かせ'], ['sleep', 'ねむり'], ['broken', 'われた ハート'], ['swords', '剣が 2本'], ['target', 'まと'], ['boots', 'はやての くつ'], ['fist', 'こぶし'], ['gear', 'はぐるま'], ['house', 'いえ'], ['star', 'ほし'], ['flag', 'はた'], ['stall', 'おみせ'], ['castle', 'おしろ'], ['cave', 'どうくつ'], ['ship', 'ふね'], ['crystal', 'クリスタル'], ['talk', 'ふきだし'], ['trophy', 'トロフィー'], ['purse', 'がまぐち'], ['silver', '銀の かたまり'], ['goldore', '金の 原石'], ['ruby', 'ルビー'], ['amethyst', 'アメジスト'], ['wood', 'まるた'], ['cotton', 'わた'], ['cloth', 'ぬの'], ['fur', 'けがわ'], ['fang', 'きば'], ['scale', 'うろこ'], ['bone', 'ほね'], ['drop', 'しずく'], ['pearl', 'しんじゅ'], ['coral', 'さんご'], ['web', 'くものす'], ['wing', 'つばさ'], ['firesword', 'ほのおの 剣'], ['claw', 'ツメあと'], ['bomb', 'ばくだん'], ['meteor', 'いんせき'], ['up', '上 やじるし'], ['down', '下 やじるし'], ['unlock', 'カギ (あいた)'], ['check', 'チェック'], ['note', '音符'], ['speaker', 'スピーカー'], ['lens', 'むしめがね'], ['pin', '目じるし'], ['bell', 'ベル'], ['vortex', 'うず'], ['grimoire', 'まどうしょ'], ['orb', 'すいしょう玉']];
const ICON_N = () => Object.fromEntries(ICONS);
const DEF_IC = { 'i1:やくそう': 'herb', 'i2:まほうの水': 'potion_b', 'i3:いのちの葉': 'potion_g', 'i4:どうのつるぎ': 'sword', 'i5:はがねのつるぎ': 'katana', 'i6:かわのよろい': 'leather', 'i7:くさりかたびら': 'plate', 'i8:ふるいカギ': 'key', 'i9:なおしぐさ': 'lavender', 'i10:ほしの おまもり': 'star', 'i11:どくよけの ゆびわ': 'ring', 'i12:ほのおの マント': 'cape',
  's1:ファイア': 'fire', 's2:ヒール': 'heal', 's3:つよぎり': 'claw', 's4:サンダー': 'thunder', 's5:ほのおのいき': 'meteor', 's6:ポイズン': 'skull', 's7:スリープ': 'sleep', 's8:リカバー': 'heart', 's9:ブリザド': 'ice', 's10:パワーアップ': 'up', 's11:プロテクト': 'barrier', 's12:スロウ': 'hourglass', 's13:よろいくだき': 'down' };
const defIcons = P => ['items', 'skills'].forEach(k => (P[k] || []).forEach(o => { if (o.icon === undefined) o.icon = DEF_IC[o.id + ':' + o.name] || ''; }));
const ICON_PUA = 0xE000;
const iconTok = s => String(s == null ? '' : s).replace(/\{アイコン[:：]([^}]+)\}/g, (m, k) => { k = k.trim(); const i = ICONS.findIndex(([a, n]) => a === k || n === k); return i < 0 ? m : String.fromCharCode(ICON_PUA + i); });
const icOf = ch => { const i = ch.charCodeAt(0) - ICON_PUA; return i >= 0 && i < ICONS.length ? ICONS[i][0] : null; };
const ICIMG = {};
const iconSrc = (k, P) => (P && P.iconData && P.iconData[k]) || 'icons/' + k + '.png';
const iconImg = (k, P) => { if (!k) return null; let im = ICIMG[k]; if (!im) { im = ICIMG[k] = new Image(); im.src = iconSrc(k, P); } return im.complete && im.naturalWidth ? im : null; };
const iconsUsed = P => { const N = ICON_N(), byName = Object.fromEntries(ICONS.map(([k, n]) => [n, k])), tok = [...JSON.stringify(P.maps || []).concat(JSON.stringify(P.commons || [])).matchAll(/\{アイコン[:：]([^}]+)\}/g)].map(m => { const k = m[1].trim(); return N[k] ? k : byName[k]; }); return [...new Set([...(P.items || []), ...(P.skills || [])].map(x => x.icon).concat(tok).filter(k => k && N[k]))]; };
const pcUsed = P => [...new Set((JSON.stringify(P || {}).match(/pc:[a-z0-9_]+/g) || []).map(s => s.slice(3)))].filter(k => PCN[k]);
// 顔: 'pc:<key>' はプリセット, それ以外は P.images
const faceSrc = (k, P, ex = 0) => !k || k === '-' ? '' : k.startsWith('pc:') ? (PCN[k.slice(3)] ? pcSrc(pcFaceFile(k.slice(3), ex), P) : '') : (P.images && P.images[k]) || '';
const faceImg = (k, P, ex = 0) => !k || k === '-' ? null : k.startsWith('pc:') ? (PCN[k.slice(3)] ? pcImg(pcFaceFile(k.slice(3), ex), P) : null) : (P.images && P.images[k] && IMGS.get(P.images[k])) || null;
const PCW = 22, PCH = PCW * 128 / 96;
// f: 0=立ち 1,2=一歩 (古い 2コマの絵は 1/2 → 1)
const drawSprite = (ctx, id, x, y, dir = 0, f = 0, P) => {
  if (!id || id === 'none') return;
  if (id.startsWith('pc:')) { const im = pcImg(id.slice(3), P); if (!im) return; const col = [1, 0, 2][f % 3]; ctx.save(); ctx.imageSmoothingEnabled = true; ctx.imageSmoothingQuality = 'high'; ctx.drawImage(im, col * 96, (dir % 4) * 128, 96, 128, x + 8 - PCW / 2, y + 18 - PCH, PCW, PCH); ctx.restore(); return; }
  const s = spriteSheet(id, P); if (s) ctx.drawImage(s, (id.startsWith('o:') ? f % 2 : f ? 1 : 0) * 16, (dir % 4) * 16, 16, 16, Math.round(x), Math.round(y), 16, 16);
};
// 小さな四角に収めて描く (えらぶ画面など)
const drawSpriteFit = (ctx, id, w, h, dir = 0, P) => {
  if (id && id.startsWith('pc:')) { const im = pcImg(id.slice(3), P); if (!im) return false; const k = Math.min(w / 96, h / 128) * 1.0; ctx.imageSmoothingEnabled = true; ctx.drawImage(im, 96, dir * 128, 96, 128, (w - 96 * k) / 2, (h - 128 * k) / 2, 96 * k, 128 * k); return true; }
  const s = id && id !== 'none' && spriteSheet(id, P); if (!s) return false; ctx.imageSmoothingEnabled = false; ctx.drawImage(s, 0, dir * 16, 16, 16, 0, 0, w, h); return true;
};
const spriteName = id => id === 'none' ? 'なし(見えない)' : id.startsWith('c:') ? (CHARS[id.slice(2)] || ['?'])[0] : id.startsWith('o:') ? (OBJS[id.slice(2)] || ['?'])[0] : id.startsWith('img:') ? '自分の絵' : id.startsWith('pc:') ? PCN[id.slice(3)] || '?' : '?';

/* ---------- 敵の絵(32x32) ---------- */
const shade = (hex, k) => { const n = parseInt(hex.slice(1), 16), f = v => Math.max(0, Math.min(255, Math.round(v * k))); return '#' + [n >> 16, (n >> 8) & 255, n & 255].map(v => f(v).toString(16).padStart(2, '0')).join(''); };
const eyes = (c, x1, x2, y, col = '#ffffff', p = '#18161f') => { R(c, x1, y, 3, 3, col); R(c, x2, y, 3, 3, col); R(c, x1 + 1, y + 1, 2, 2, p); R(c, x2 + 1, y + 1, 2, 2, p); };
const ENEMY_ART = {
  slime: ['スライム', (c, k) => { disc(c, 16, 21, 11, k, 0.75); disc(c, 16, 14, 5, k); R(c, 15, 6, 2, 4, k); disc(c, 11, 17, 2.5, shade(k, 1.35)); eyes(c, 10, 19, 18); R(c, 13, 24, 6, 1, '#18161f'); }],
  bat: ['コウモリ', (c, k) => { for (let i = 0; i < 12; i++) { R(c, 4 + i, 10 + Math.abs(i - 6) / 2 | 0, 1, 10 - i / 2 | 0, k); R(c, 27 - i, 10 + Math.abs(i - 6) / 2 | 0, 1, 10 - i / 2 | 0, k); } disc(c, 16, 15, 6, shade(k, 0.8)); R(c, 11, 7, 2, 4, shade(k, 0.8)); R(c, 19, 7, 2, 4, shade(k, 0.8)); eyes(c, 12, 17, 13, '#ffe040', '#c02020'); R(c, 14, 19, 1, 2, '#ffffff'); R(c, 17, 19, 1, 2, '#ffffff'); }],
  ghost: ['おばけ', (c, k) => { disc(c, 16, 13, 10, k); R(c, 6, 13, 20, 12, k); for (let i = 0; i < 4; i++) disc(c, 8.5 + i * 5, 25, 2.5, k); R(c, 11, 11, 3, 5, '#18161f'); R(c, 18, 11, 3, 5, '#18161f'); disc(c, 16, 20, 2, '#18161f'); disc(c, 10, 8, 2, shade(k, 1.2)); }],
  snake: ['ヘビ', (c, k) => { for (let i = 0; i < 20; i++) disc(c, 6 + i, 24 - Math.sin(i / 3) * 4, 3, i % 4 < 2 ? k : shade(k, 0.8)); disc(c, 24, 10, 6, k); R(c, 21, 8, 2, 2, '#ffe040'); R(c, 26, 8, 2, 2, '#ffe040'); R(c, 24, 15, 1, 4, '#e03050'); }],
  goblin: ['ゴブリン', (c, k) => { R(c, 10, 18, 12, 9, '#7a5a3a'); R(c, 11, 27, 3, 4, k); R(c, 18, 27, 3, 4, k); disc(c, 16, 12, 7, k); R(c, 6, 9, 4, 3, k); R(c, 22, 9, 4, 3, k); eyes(c, 11, 18, 10, '#ffe040', '#18161f'); R(c, 13, 16, 6, 1, '#18161f'); R(c, 14, 16, 1, 2, '#fff'); R(c, 23, 14, 2, 14, '#8a6a42'); R(c, 22, 13, 4, 3, '#a0a0a8'); R(c, 8, 19, 2, 6, k); }],
  skeleton: ['ほね戦士', (c, k) => { disc(c, 16, 9, 6, '#ececec'); R(c, 12, 7, 3, 3, '#18161f'); R(c, 17, 7, 3, 3, '#18161f'); R(c, 13, 13, 6, 2, '#ececec'); R(c, 15, 15, 2, 10, '#ececec'); for (let y = 16; y < 23; y += 2) R(c, 11, y, 10, 1, '#ececec'); R(c, 12, 25, 2, 6, '#ececec'); R(c, 18, 25, 2, 6, '#ececec'); R(c, 24, 6, 2, 18, k); R(c, 22, 20, 6, 2, '#8a6a42'); }],
  wolf: ['オオカミ', (c, k) => { disc(c, 14, 19, 8, k, 0.7); disc(c, 23, 13, 5, k); R(c, 21, 6, 2, 4, k); R(c, 25, 6, 2, 4, k); R(c, 26, 14, 4, 3, k); R(c, 8, 22, 3, 8, k); R(c, 18, 22, 3, 8, k); R(c, 3, 14, 6, 2, k); R(c, 22, 11, 2, 2, '#ffe040'); R(c, 28, 16, 2, 1, '#18161f'); disc(c, 13, 17, 3, shade(k, 1.25), 0.6); }],
  golem: ['ゴーレム', (c, k) => { R(c, 8, 10, 16, 14, k); R(c, 11, 3, 10, 8, shade(k, 1.15)); R(c, 3, 11, 5, 12, k); R(c, 24, 11, 5, 12, k); R(c, 9, 24, 5, 7, shade(k, 0.85)); R(c, 18, 24, 5, 7, shade(k, 0.85)); R(c, 13, 6, 2, 2, '#ff5050'); R(c, 17, 6, 2, 2, '#ff5050'); R(c, 12, 14, 8, 1, shade(k, 0.7)); R(c, 15, 17, 1, 5, shade(k, 0.7)); }],
  mage: ['やみの魔法使い', (c, k) => { R(c, 9, 13, 14, 16, k); R(c, 7, 24, 18, 6, k); disc(c, 16, 10, 5, '#18161f'); R(c, 13, 9, 2, 2, '#ff4040'); R(c, 17, 9, 2, 2, '#ff4040'); R(c, 8, 1, 16, 7, k); R(c, 11, -1, 10, 3, k); R(c, 25, 6, 2, 22, '#8a6a42'); disc(c, 26, 5, 3, '#c060ff'); }],
  dragon: ['ドラゴン', (c, k) => { disc(c, 14, 20, 9, k, 0.8); R(c, 18, 6, 6, 14, k); disc(c, 24, 7, 5, k); R(c, 27, 8, 4, 3, k); R(c, 22, 1, 2, 4, '#eeeeee'); R(c, 26, 1, 2, 4, '#eeeeee'); R(c, 25, 5, 2, 2, '#ffe040'); for (let i = 0; i < 9; i++) R(c, 1 + i, 4 + i, 1, 12 - i, shade(k, 0.75)); R(c, 6, 26, 3, 5, k); R(c, 17, 26, 3, 5, k); disc(c, 12, 22, 4, shade(k, 1.3), 0.7); for (let i = 0; i < 6; i++) R(c, 2 + i, 22 + i / 2 | 0, 2, 2, k); }],
  plant: ['人くい草', (c, k) => { R(c, 15, 18, 2, 12, '#3a8a2a'); disc(c, 10, 25, 4, '#3a8a2a', 0.5); disc(c, 22, 25, 4, '#3a8a2a', 0.5); disc(c, 16, 11, 9, k); disc(c, 16, 13, 6, '#18161f', 0.6); for (let i = 0; i < 5; i++) R(c, 12 + i * 2, 9, 1, 2, '#ffffff'); disc(c, 11, 6, 2, shade(k, 1.3)); }],
  eye: ['目玉', (c, k) => { disc(c, 16, 16, 11, '#f4f0f0'); disc(c, 16, 16, 6, k); disc(c, 16, 16, 3, '#18161f'); R(c, 13, 13, 2, 2, '#ffffff'); for (let i = 0; i < 4; i++) R(c, 4 + i * 7, 27, 2, 5, shade(k, 0.8)); }],
};
const EC = new Map();
const enemyCv = (e, P) => {
  if (e.img && P && P.images && IMGS.get(P.images[e.img])) return IMGS.get(P.images[e.img]);
  if (!e.img && e.art && e.art.startsWith('pc:')) { const im = pcImg(e.art.slice(3) + '_b', P); if (im) return im; let c = EC.get('-'); if (!c) EC.set('-', c = mkc(32, 32)); return c; }
  const k = (e.art || 'slime') + e.col; let c = EC.get(k); if (c) return c;
  c = mkc(32, 32); (ENEMY_ART[e.art] || ENEMY_ART.slime)[1](c.getContext('2d'), e.col || '#4ab0e0'); outline(c); EC.set(k, c); return c;
};

/* ---------- 写真 → ドット絵 ---------- */
const pixelize = (img, size, cut) => {
  const s = Math.min(img.naturalWidth || img.width, img.naturalHeight || img.height), sx = ((img.naturalWidth || img.width) - s) / 2, sy = ((img.naturalHeight || img.height) - s) / 2;
  const c = mkc(size, size), x = c.getContext('2d'); x.imageSmoothingQuality = 'high'; x.drawImage(img, sx, sy, s, s, 0, 0, size, size);
  const d = x.getImageData(0, 0, size, size), p = d.data;
  // 色を少なくして、ドット絵らしく
  for (let i = 0; i < p.length; i += 4) for (let j = 0; j < 3; j++) p[i + j] = Math.round(p[i + j] / 36) * 36;
  if (cut) {   // まわりとにた色を、すみからたどって消す
    const W = size, seen = new Uint8Array(W * W), st = [0, W - 1, W * W - 1, W * (W - 1)], base = st.map(i => [p[i * 4], p[i * 4 + 1], p[i * 4 + 2]]);
    const near = i => base.some(b => Math.abs(p[i * 4] - b[0]) + Math.abs(p[i * 4 + 1] - b[1]) + Math.abs(p[i * 4 + 2] - b[2]) < 90);
    while (st.length) { const i = st.pop(); if (seen[i] || !near(i)) continue; seen[i] = 1; p[i * 4 + 3] = 0; const X = i % W, Y = (i / W) | 0; if (X > 0) st.push(i - 1); if (X < W - 1) st.push(i + 1); if (Y > 0) st.push(i - W); if (Y < W - 1) st.push(i + W); }
  }
  x.putImageData(d, 0, 0); if (cut) outline(c); return c.toDataURL('image/png');
};

// 写真・イラスト → 敵の絵 (イラストのまま 256×256。cut=まわりの 背景を けす)
const artFromImg = (img, cut, S = 256) => {
  const iw = img.naturalWidth || img.width, ih = img.naturalHeight || img.height, k0 = Math.min(1, 512 / Math.max(iw, ih)), w = Math.max(1, Math.round(iw * k0)), h = Math.max(1, Math.round(ih * k0));
  const c0 = mkc(w, h), x0 = c0.getContext('2d'); x0.imageSmoothingQuality = 'high'; x0.drawImage(img, 0, 0, w, h);
  const d = x0.getImageData(0, 0, w, h), p = d.data;
  if (cut) {   // すみの 色に にた ところを、すみから たどって けす
    const seen = new Uint8Array(w * h), st = [0, w - 1, w * h - 1, w * (h - 1)], base = st.map(i => [p[i * 4], p[i * 4 + 1], p[i * 4 + 2]]);
    const near = i => p[i * 4 + 3] < 20 || base.some(b => Math.abs(p[i * 4] - b[0]) + Math.abs(p[i * 4 + 1] - b[1]) + Math.abs(p[i * 4 + 2] - b[2]) < 60);
    while (st.length) { const i = st.pop(); if (seen[i] || !near(i)) continue; seen[i] = 1; p[i * 4 + 3] = 0; const X = i % w, Y = (i / w) | 0; if (X > 0) st.push(i - 1); if (X < w - 1) st.push(i + 1); if (Y > 0) st.push(i - w); if (Y < h - 1) st.push(i + w); }
    x0.putImageData(d, 0, 0);
  }
  let l = w, t = h, r = -1, b = -1;   // 絵の ある ところだけ
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) if (p[(y * w + x) * 4 + 3] > 20) { if (x < l) l = x; if (x > r) r = x; if (y < t) t = y; if (y > b) b = y; }
  if (r < 0) { l = 0; t = 0; r = w - 1; b = h - 1; }
  const cw = r - l + 1, ch = b - t + 1, k = (S - 12) / Math.max(cw, ch), ow = Math.round(cw * k), oh = Math.round(ch * k);
  const c = mkc(S, S), x = c.getContext('2d'); x.imageSmoothingQuality = 'high'; x.drawImage(c0, l, t, cw, ch, (S - ow) / 2, S - 6 - oh, ow, oh);
  return c.toDataURL('image/png');
};

/* ---------- はじめのデータ ---------- */
// 成長曲線: Lv1 の値(a.hp など) → Lv99 の値(a.g.hp など, なければ じどう)を 成長タイプの カーブで つなぐ
const GSHAPE = { early: 0.55, normal: 1, late: 1.8 };
const GTYPES = [['early', '早熟', 'はやく つよくなる'], ['normal', 'ふつう', 'まっすぐ のびる'], ['late', '晩成', 'あとから ぐんと のびる'], ['mid', '中盤型', 'まんなかで ぐんと のびる'], ['custom', 'じゆう', 'グラフの 点を うごかす']];
// じゆうの 点: レベル 10,20,…,90 で「レベル1 → レベル99 の どこまで のびたか (%)」
const GLV = [1, 10, 20, 30, 40, 50, 60, 70, 80, 90, 99];
const EXPK = { fast: 0.7, normal: 1, slow: 1.4 };
const ETYPES = [['fast', 'はやい'], ['normal', 'ふつう'], ['slow', 'おそい'], ['custom', 'じぶんで きめる']];
const GKEYS = [['hp', 'HP', '#5ad06a'], ['mp', 'MP', '#4aa8ff'], ['atk', 'こうげき', '#ff6a5a'], ['def', 'ぼうぎょ', '#ffc23a'], ['spd', 'すばやさ', '#c07aff']];
const growAuto = (a, k) => { const v = +a[k] || 0, L = 98; return { hp: Math.round(v * (1 + 0.14 * L) + 2 * L), mp: v ? Math.round(v * (1 + 0.12 * L) + L) : 0, atk: Math.round(v * (1 + 0.09 * L) + L), def: Math.round(v * (1 + 0.09 * L) + L * 0.6), spd: Math.round(v * (1 + 0.07 * L) + L * 0.5) }[k]; };
const growMax = (a, k) => { const g = a.g || {}; return g[k] != null && g[k] !== '' ? +g[k] : growAuto(a, k); };
const gShape = (t, x) => t === 'mid' ? x * x * (3 - 2 * x) : x ** (GSHAPE[t] || 1);
const gType = (a, k) => { const g = a.g || {}; return g['t_' + k] || g.type || 'normal'; };
const gPts = (a, k) => { const g = a.g || {}, c = g['c_' + k]; if (Array.isArray(c) && c.length === 9) return c; const t0 = g.type && g.type !== 'custom' ? g.type : 'normal'; return GLV.slice(1, 10).map(l => Math.round(gShape(t0, (l - 1) / 98) * 100)); };
const growFrac = (a, k, lv) => { lv = Math.max(1, Math.min(99, lv)); const t = gType(a, k); if (t !== 'custom') return gShape(t, (lv - 1) / 98); const Q = [0, ...gPts(a, k).map(v => +v || 0), 100]; let i = 0; while (i < 9 && lv > GLV[i + 1]) i++; return (Q[i] + (Q[i + 1] - Q[i]) * (lv - GLV[i]) / (GLV[i + 1] - GLV[i])) / 100; };
const growVal = (a, k, lv) => { const v1 = +a[k] || 0; return Math.max(0, Math.round(v1 + (growMax(a, k) - v1) * growFrac(a, k, lv))); };
const expNeed = (a, lv) => { if (lv <= 1) return 0; const g = (a && a.g) || {}; if (g.exp === 'custom') return Math.round((g.e1 > 0 ? +g.e1 : 14) * (lv - 1) ** ((g.ep > 0 ? +g.ep : 188) / 100)); return Math.round((8 * (lv - 1) ** 2 + 6 * (lv - 1)) * (EXPK[g.exp] || 1)); };
// 敵の レベル: 入力した つよさ = 敵の レベル(e.lv) の ときの つよさ。ほかの レベルでは 伸び方(e.gr)で 増減
const ERATE = { low: 0.05, normal: 0.1, high: 0.18 };
const EGR = [['low', 'ゆっくり'], ['normal', 'ふつう'], ['high', 'ぐんぐん']];
const DIFFS = { easy: { n: 'かんたん', hp: 0.75, atk: 0.8, exp: 1.25, gold: 1.25 }, normal: { n: 'ふつう', hp: 1, atk: 1, exp: 1, gold: 1 }, hard: { n: 'むずかしい', hp: 1.4, atk: 1.25, exp: 1, gold: 1 } };
const enemyAt = (e, lv, diff) => {
  const base = Math.max(1, e.lv || 1), L = Math.max(1, Math.min(99, lv || base)), r = ERATE[e.gr] || 0.1, k = (1 + r * (L - 1)) / (1 + r * (base - 1)), ks = (1 + r * 0.5 * (L - 1)) / (1 + r * 0.5 * (base - 1)), d = DIFFS[diff] || DIFFS.normal;
  return { ...e, lv: L, hp: Math.max(1, Math.round((e.hp || 1) * k * d.hp)), mp: Math.round((e.mp || 0) * k), atk: Math.round((e.atk || 0) * k * d.atk), def: Math.round((e.def || 0) * k), spd: Math.round((e.spd || 0) * ks), exp: Math.round((e.exp || 0) * k * d.exp), gold: Math.round((e.gold || 0) * k * d.gold) };
};
// バランスの 目安: このマップの 敵と 2体ずつ 戦うとして、パーティ (はじめの 仲間・そうびなし) が HPの 35%いかの へりで かてる いちばん ひくい レベル
const mapBal = (P, enc) => {
  if (!enc || !(enc.rate > 0) || !(enc.list || []).length) return null;
  const E0 = enc.list.map(id => P.enemies.find(e => e.id === id)).filter(Boolean); if (!E0.length) return null;
  const A = (P.party && P.party.length ? P.party : P.actors.slice(0, 1).map(a => a.id)).slice(0, PMAX(P)).map(id => P.actors.find(a => a.id === id)).filter(Boolean); if (!A.length) return null;
  const N = 2, ES = E0.map(e => enemyAt(e, enc.lv > 0 ? enc.lv : e.lv || 1, P.diff)), avg = k => ES.reduce((s, e) => s + (e[k] || 0), 0) / ES.length;
  const eh = avg('hp'), ea = avg('atk'), ed = avg('def'), loss = L => {
    const atk = A.map(a => growVal(a, 'atk', L)), def = A.map(a => growVal(a, 'def', L)), hp = A.reduce((s, a) => s + growVal(a, 'hp', L), 0);
    const give = atk.reduce((s, v) => s + Math.max(1, v - ed * 0.5), 0), take = def.reduce((s, v) => s + Math.max(1, ea - v * 0.5), 0) / A.length;
    const rounds = Math.ceil((eh * N) / give); return (rounds * take * (N + 1) / 2) / hp;
  };
  let lv = 1; while (lv < 99 && loss(lv) > 0.35) lv++;
  const exp = Math.round(avg('exp') * N), gold = Math.round(avg('gold') * N), a0 = A[0];
  const fights = (l0, l1) => exp > 0 ? Math.ceil(Math.max(0, expNeed(a0, l1) - expNeed(a0, l0)) / exp) : 0;
  return { lv, exp, gold, from1: fights(1, lv), next: fights(lv, lv + 1), loss1: loss(1) };
};
const uid = () => Math.random().toString(36).slice(2, 9);
const newMap = (name, w = 20, h = 15, fill = 1) => ({ id: uid(), name, w, h, bgm: 'field', bbg: 'field', L0: Array(w * h).fill(fill), L1: Array(w * h).fill(0), events: [], enc: { rate: 0, list: [] } });
// 状態異常 (戦闘の あいだだけ): [key, 名前, 色]
const AILS = [['poison', 'どく', '#c07aff'], ['sleep', 'ねむり', '#6ab0ff'], ['para', 'まひ', '#ffd23a']];
// モンスターの こうげきに つく 状態異常: key → [状態異常, %]
const MON_AIL = { m_mushroom: ['sleep', 25], m_scorpion: ['poison', 30], m_ghostbride: ['para', 20], m_pumpkin: ['sleep', 15], m_beetle: ['para', 15], m_milkgel: ['sleep', 20], m_goldbee: ['para', 20], m_dartfrog: ['poison', 25], m_venomgel: ['poison', 30], m_jelly: ['para', 15], m_fangflower: ['sleep', 15] };
// モンスターの 敵: [key, hp, mp, こうげき, ぼうぎょ, すばやさ, けいけんち, お金, わざ, 大きい]
// 絵の エフェクト: chars/fx_<key>.png (192x... → 96pxの コマ 4×4 = 16コマ)  [key, 名前]
const FXS = [['slash1', 'きりつけ (あお)'], ['slash3', 'きりつけ (むらさき)'], ['slash2', 'じゅうじぎり (あか)'], ['slash4', 'じゅうじぎり (きいろ)'], ['hit1', 'ヒット (オレンジ)'], ['hit2', 'ヒット (こおり)'], ['hit3', 'ヒット (きいろ)'], ['hit4', 'ヒット (あか)'],
  ['arrow1', 'ながれぼし (あか)'], ['arrow2', 'ながれぼし (みずいろ)'], ['arrow3', 'ながれぼし (きいろ)'], ['arrow4', 'ながれぼし (むらさき)'], ['fire1', 'ほのお (あか)'], ['fire4', 'ほのお (きいろ)'], ['fire2', 'あおい ほのお'], ['fire3', 'しろい ほのお'], ['sigil1', 'ほのおの もんしょう'], ['blast1', 'ばくはつ (オレンジ)'], ['blast4', 'ばくはつ (あか)'],
  ['ice1', 'こおりの とげ'], ['ice2', 'こおりの やま'], ['ice3', 'ゆきの けっしょう'], ['ice4', 'こおりの あめ'], ['sigil2', 'こおりの もんしょう'], ['blast2', 'ばくはつ (みずいろ)'],
  ['bolt1', 'いなずま (1本)'], ['bolt2', 'いなずま (2本)'], ['bolt3', 'いなずま (3本)'], ['bolt4', 'いなずま (4本)'], ['sigil3', 'いなずまの もんしょう'],
  ['water1', 'みずの あわ'], ['water3', 'みずの あわ (あお)'], ['water2', 'あわ (ちらばる)'], ['water4', 'あわ (ひろがる)'], ['wind1', 'たつまき (みずいろ)'], ['wind2', 'たつまき (みどり)'], ['wind4', 'たつまき (オレンジ)'], ['wind3', 'かぜの うず'], ['sigil4', 'かぜの もんしょう'],
  ['earth1', 'いわの とげ'], ['earth2', 'いわの やま'], ['earth3', 'いわの あめ'], ['blast3', 'ばくはつ (むらさき)'], ['void1', 'やみの うず'], ['void2', 'やみの わ (ピンク)'], ['void3', 'やみの うず (ピンク)'], ['void4', 'やみの うず (あお)'], ['sigil5', 'やみの もんしょう'],
  ['orbit1', 'まほうの わ (あお)'], ['orbit2', 'まほうの わ (きいろ)'], ['orbit3', 'たいようの わ'], ['orbit4', 'まほうの わ (むらさき)'], ['light1', 'ひかりの はしら (しろ)'], ['light2', 'ひかりの はしら (きいろ)'], ['light3', 'ひかりの はしら (みずいろ)'], ['light4', 'ひかりの はしら (にじ)'],
  ['gate1', 'まほうじん (みずいろ)'], ['gate2', 'まほうじん (ピンク)'], ['gate3', 'まほうじん (むらさき)'], ['gate4', 'まほうじん (きいろ)'], ['heal1', 'かいふく (みどり)'], ['heal2', 'かいふく (エメラルド)'], ['heal3', 'かいふく (あお)'], ['heal4', 'かいふく (きいろ)'],
  ['loot1', 'きらきら (きいろ)'], ['loot2', 'きらきら (みずいろ)'], ['loot3', 'きらきら (みどり)'], ['loot4', 'きらきらの はしら'], ['guard1', 'まもり (あお)'], ['guard2', 'まもり (むらさき)'], ['guard3', 'まもり (みずいろ)'], ['guard4', 'まもり (きいろ)'],
  ['up1', 'アップ (あか)'], ['up2', 'アップ (あお)'], ['up3', 'アップ (みどり)'], ['up4', 'アップ (きいろ)'], ['down1', 'ダウン (あか)'], ['down2', 'ダウン (あお)'], ['down3', 'ダウン (みどり)'], ['down4', 'ダウン (むらさき)'],
  ['poison', 'どく'], ['para', 'まひ'], ['sleep', 'ねむり'], ['dizzy', 'こんらん']];
// わざの じどう エフェクト → 絵の エフェクト
const FX_AUTO = { slash: 'slash1', fire: 'fire1', ice: 'ice1', thunder: 'bolt1', burst: 'blast3', heal: 'heal1' };
const FXI = new Map();
const fxImg = k => { let im = FXI.get(k); if (!im) { im = new Image(); im.src = (window.PC_BASE || '') + 'chars/fx_' + k + '.png'; FXI.set(k, im); } return im; };
// 絵の エフェクトの 属性 (わざの 属性が じどうの とき)
const fxEl = k => /^(fire|sigil1$|blast1$|blast4$)/.test(k) ? 'fire' : /^(ice|sigil2$|blast2$)/.test(k) ? 'ice' : /^(bolt|sigil3$)/.test(k) ? 'thunder' : '';
// エフェクトに あう 効果音
const fxSE = k => { k = (k || '').replace(/^x:/, ''); return /^(fire|sigil1|blast1|blast4)/.test(k) ? 'fire' : /^(ice|sigil2|blast2)/.test(k) ? 'ice' : /^(bolt|sigil3|thunder)/.test(k) ? 'bolt' : /^(void|sigil5|blast3|orbit4|poison|sleep|dizzy|down|burst)/.test(k) ? 'void' : /^(slash|hit|arrow|claw)/.test(k) ? 'slash' : /^(heal|loot|light)/.test(k) ? 'heal' : /^(guard|up)/.test(k) ? 'shield' : 'magic'; };
const ELS = [['fire', 'ほのお', '#ff7a3a'], ['ice', 'こおり', '#7ad8ff'], ['thunder', 'いなずま', '#ffe040']];
// 自分で つくる 属性・状態異常 (P.els / P.ails)。状態異常の 4ばんめは せってい (type: dot / stop / half / seal / weak)
const allEls = P => [...ELS, ...((P && P.els) || []).map(e => [e.id, e.name || '?', e.col || '#ffffff'])];
const allAils = P => [...AILS, ...((P && P.ails) || []).map(a => [a.id, a.name || '?', a.col || '#ff8a8a', a])];
// 敵の 行動パターン の じょうけん / じっせきの じょうけん
const EACT_C = [['always', 'いつでも'], ['hp', 'HPが ○% いか'], ['every', '○ターン ごと'], ['turn', '○ターンめ'], ['first', 'さいしょの ターン']];
const ACH_C = [['sw', 'スイッチが ON'], ['var', '変数が ○ いじょう'], ['kills', '敵を たおした 数'], ['wins', '戦闘に かった 回数'], ['gold', 'お金が ○ いじょう'], ['item', 'アイテムを てにいれた'], ['lv', 'だれかの レベルが ○ いじょう'], ['steps', 'あるいた 歩数'], ['book', 'モンスターずかんの 数']];
const AIL_TYPES = [['none', 'つよさが かわるだけ (バフ・デバフ)'], ['dot', 'まいターン ダメージ (どく みたい)'], ['regen', 'まいターン かいふく'], ['stop', 'うごけない (ねむり みたい)'], ['half', 'ときどき うごけない (まひ みたい)'], ['seal', 'わざが つかえない']];
// モンスターの 弱点 / にがてでない 属性 [weak, res]
const MON_EL = { m_flowerslime: ['fire', ''], m_mushroom: ['fire', ''], m_firebat: ['ice', 'fire'], m_wolf: ['fire', ''], m_beetle: ['thunder', ''], m_pumpkin: ['fire', ''], m_mimic: ['thunder', ''], m_orc: ['ice', ''], m_scorpion: ['ice', ''], m_ghostbride: ['fire', 'ice'], m_golem: ['thunder', 'ice'], m_rosewitch: ['fire', ''], m_phoenix: ['ice', 'fire'], m_dragon: ['ice', 'fire'], m_demonqueen: ['', 'thunder'], m_radish: ['fire', ''], m_caverat: ['fire', ''], m_hornhare: ['fire', ''], m_oaknut: ['fire', ''], m_splashgel: ['thunder', 'fire'], m_milkgel: ['fire', ''], m_goldbee: ['fire', ''], m_dartfrog: ['ice', ''], m_tusklet: ['ice', ''], m_venomgel: ['fire', ''], m_clubgoblin: ['fire', ''], m_jelly: ['thunder', 'fire'], m_puffer: ['thunder', ''], m_shellback: ['thunder', 'fire'], m_foxfire: ['ice', 'fire'], m_fangflower: ['fire', ''], m_geodegel: ['thunder', 'ice'], m_rusthelm: ['thunder', ''], m_geodecrab: ['thunder', 'ice'], m_redhorn: ['ice', ''] };
const monElOf = k => MON_EL[k] ? { ...(MON_EL[k][0] ? { weak: MON_EL[k][0] } : {}), ...(MON_EL[k][1] ? { res: MON_EL[k][1] } : {}) } : {};
const MON_ENEMIES = [['m_flowerslime', 14, 0, 8, 4, 5, 4, 5, []], ['m_mushroom', 20, 0, 9, 6, 3, 6, 7, []], ['m_firebat', 18, 6, 12, 5, 13, 7, 8, ['s1']], ['m_wolf', 30, 0, 15, 7, 12, 12, 10, []], ['m_beetle', 34, 0, 14, 16, 6, 14, 18, []],
  ['m_pumpkin', 28, 12, 13, 8, 8, 13, 15, ['s1']], ['m_mimic', 45, 0, 20, 12, 9, 25, 80, []], ['m_orc', 60, 9, 22, 12, 6, 28, 30, ['s10']], ['m_scorpion', 52, 0, 24, 18, 10, 32, 35, []], ['m_ghostbride', 70, 30, 20, 14, 12, 45, 50, ['s1']],
  ['m_golem', 120, 12, 28, 30, 4, 60, 60, ['s13']], ['m_rosewitch', 90, 40, 24, 16, 14, 70, 90, ['s1', 's4', 's12']], ['m_phoenix', 150, 40, 30, 20, 18, 120, 100, ['s5'], 1], ['m_dragon', 260, 50, 38, 26, 12, 250, 300, ['s5'], 1], ['m_demonqueen', 400, 99, 45, 30, 16, 500, 600, ['s4', 's5'], 1],
  ['m_radish', 12, 0, 7, 3, 12, 3, 4, []], ['m_caverat', 15, 0, 8, 4, 10, 4, 5, []], ['m_hornhare', 18, 0, 10, 4, 14, 5, 6, []], ['m_oaknut', 20, 0, 9, 9, 5, 5, 7, []], ['m_splashgel', 17, 4, 8, 5, 8, 5, 6, []], ['m_milkgel', 22, 0, 8, 6, 4, 6, 9, []], ['m_goldbee', 16, 0, 10, 4, 16, 6, 8, []], ['m_dartfrog', 22, 0, 10, 6, 9, 7, 8, []], ['m_tusklet', 28, 0, 14, 7, 12, 9, 10, []], ['m_venomgel', 26, 0, 11, 8, 6, 9, 10, []], ['m_clubgoblin', 34, 6, 15, 8, 9, 12, 14, ['s10']], ['m_jelly', 30, 10, 12, 8, 8, 12, 12, ['s12']], ['m_puffer', 32, 0, 14, 14, 7, 13, 14, []], ['m_shellback', 38, 8, 15, 18, 5, 15, 16, ['s11']], ['m_foxfire', 36, 12, 16, 9, 15, 16, 18, ['s1']], ['m_fangflower', 46, 0, 19, 10, 6, 20, 20, []], ['m_geodegel', 44, 10, 16, 20, 4, 22, 26, ['s13']], ['m_rusthelm', 52, 0, 20, 22, 7, 26, 28, []], ['m_geodecrab', 58, 0, 23, 24, 6, 30, 34, []], ['m_redhorn', 62, 24, 22, 12, 15, 38, 40, ['s1', 's12']]];
// 仲間に なる 確率の きほん: よわい モンスターほど なりやすい / ボスは ならない
// さくせん: manual = じぶんで えらぶ / ほかは 戦闘で かってに うごく
const TACS = [['manual', 'めいれいする', 'じぶんで コマンドを えらぶ'], ['attack', 'どんどん せめる', 'つよい わざで こうげき'], ['balance', 'バランスよく', 'こうげきも かいふくも'], ['heal', 'かいふく だいじ', 'みんなの HPを まもる'], ['save', 'MPを せつやく', 'わざを つかわない']];
const monJr = (exp, big) => big ? 0 : exp <= 10 ? 20 : exp <= 30 ? 12 : exp <= 70 ? 6 : 3;
// まだ いない モンスターを 敵の リストに 足す (わざは ある ものだけ)
const addMonEnemies = P => { let n = 0; for (const [k, hp, mp, atk, def, spd, exp, gold, skills, big] of MON_ENEMIES) { if (P.enemies.some(e => e.art === 'pc:' + k)) continue; P.enemies.push({ id: 'e' + uid(), name: PCN[k], art: 'pc:' + k, col: '#4ab0e0', hp, mp, atk, def, spd, exp, gold, drop: '', rate: 0, skills: skills.filter(s => P.skills.some(x => x.id === s)), lv: 1, gr: 'normal', ...(big ? { big: 1 } : {}), jr: monJr(exp, big), ...(MON_AIL[k] ? { ail: MON_AIL[k][0], ailP: MON_AIL[k][1] } : {}), ...monElOf(k) }); n++; } return n; };
const defaultDB = () => ({
  actors: [
    { id: 'a1', name: 'アレン', spr: 'pc:hero', lv: 1, hp: 32, mp: 6, atk: 12, def: 8, spd: 9, skills: [{ s: 's3', lv: 3 }, { s: 's10', lv: 4 }, { s: 's1', lv: 5 }] },
    { id: 'a2', name: 'ミナ', spr: 'pc:witch', g: { type: 'late' }, lv: 1, hp: 22, mp: 16, atk: 7, def: 5, spd: 8, skills: [{ s: 's1', lv: 1 }, { s: 's2', lv: 1 }, { s: 's8', lv: 3 }, { s: 's7', lv: 4 }, { s: 's12', lv: 2 }, { s: 's9', lv: 5 }, { s: 's4', lv: 6 }, { s: 's11', lv: 8 }] },
    { id: 'a3', name: 'ガルド', spr: 'pc:rogue', g: { type: 'early', exp: 'fast' }, lv: 1, hp: 40, mp: 0, atk: 14, def: 12, spd: 5, skills: [{ s: 's3', lv: 1 }, { s: 's13', lv: 4 }] },
  ],
  enemies: [
    { id: 'e1', jr: 25, name: 'あおスライム', art: 'slime', col: '#3fa8e8', hp: 10, mp: 0, atk: 7, def: 3, spd: 4, exp: 3, gold: 4, drop: 'i1', rate: 20, skills: [] },
    { id: 'e2', jr: 15, name: 'ちびコウモリ', art: 'bat', col: '#7a4ab0', hp: 13, mp: 0, atk: 9, def: 4, spd: 10, exp: 5, gold: 6, drop: '', rate: 0, skills: [] },
    { id: 'e3', name: 'いたずらゴブリン', art: 'goblin', col: '#6ab04a', hp: 22, mp: 0, atk: 12, def: 6, spd: 6, exp: 9, gold: 12, drop: 'i1', rate: 25, skills: [] },
    { id: 'e4', name: 'さまようおばけ', art: 'ghost', col: '#c8d0f0', hp: 18, mp: 6, atk: 10, def: 8, spd: 7, exp: 8, gold: 10, drop: 'i2', rate: 15, skills: ['s1'], weak: 'fire' },
    { id: 'e5', name: 'いわゴーレム', art: 'golem', col: '#8a8a92', hp: 40, mp: 0, atk: 15, def: 14, spd: 2, exp: 16, gold: 20, drop: '', rate: 0, skills: [], weak: 'thunder' },
    { id: 'e6', name: 'ほのおドラゴン', art: 'dragon', col: '#d84a3a', hp: 160, mp: 40, atk: 20, def: 12, spd: 9, exp: 120, gold: 200, drop: '', rate: 0, skills: ['s5'], big: 1, weak: 'ice', res: 'fire' },
    ...MON_ENEMIES.map(([k, hp, mp, atk, def, spd, exp, gold, skills, big], i) => ({ id: 'e' + (7 + i), name: PCN[k], art: 'pc:' + k, col: '#4ab0e0', hp, mp, atk, def, spd, exp, gold, drop: '', rate: 0, skills, ...(big ? { big: 1 } : {}), jr: monJr(exp, big), ...(MON_AIL[k] ? { ail: MON_AIL[k][0], ailP: MON_AIL[k][1] } : {}), ...monElOf(k) })),
  ],
  items: [
    { id: 'i1', name: 'やくそう', kind: 'heal', val: 30, price: 8, desc: 'HPを30かいふく' },
    { id: 'i2', name: 'まほうの水', kind: 'mp', val: 15, price: 20, desc: 'MPを15かいふく' },
    { id: 'i3', name: 'いのちの葉', kind: 'revive', val: 50, price: 60, desc: 'たおれた仲間をいきかえらせる' },
    { id: 'i4', name: 'どうのつるぎ', kind: 'weapon', val: 6, price: 60, desc: 'こうげき+6' },
    { id: 'i5', name: 'はがねのつるぎ', kind: 'weapon', val: 14, price: 200, desc: 'こうげき+14' },
    { id: 'i6', name: 'かわのよろい', kind: 'armor', val: 5, price: 50, desc: 'ぼうぎょ+5' },
    { id: 'i7', name: 'くさりかたびら', kind: 'armor', val: 11, price: 180, desc: 'ぼうぎょ+11' },
    { id: 'i8', name: 'ふるいカギ', kind: 'key', val: 0, price: 0, desc: 'どこかのとびらのカギ' },
    { id: 'i9', name: 'なおしぐさ', kind: 'cure', val: 0, price: 12, desc: '戦闘中の 状態異常を なおす' },
    { id: 'i10', name: 'ほしの おまもり', kind: 'acc', st: 'spd', val: 4, price: 120, desc: 'すばやさ+4' },
    { id: 'i11', name: 'どくよけの ゆびわ', kind: 'acc', guard: 'poison', val: 0, price: 150, desc: 'どくに ならない' },
    { id: 'i12', name: 'ほのおの マント', kind: 'acc', st: 'def', val: 2, elr: 'fire', price: 220, desc: 'ぼうぎょ+2 ほのおに つよい' },
  ],
  skills: [
    { id: 's1', name: 'ファイア', mp: 3, kind: 'atk', power: 16, desc: 'てき1体に ほのおのこうげき' },
    { id: 's2', name: 'ヒール', mp: 3, kind: 'heal', power: 30, desc: '仲間1人のHPをかいふく' },
    { id: 's3', name: 'つよぎり', mp: 2, kind: 'atk', power: 12, desc: 'ちからをこめて きりつける', phys: 1 },
    { id: 's4', name: 'サンダー', mp: 7, kind: 'all', power: 18, desc: 'てき全体に いなずま' },
    { id: 's5', name: 'ほのおのいき', mp: 5, kind: 'all', power: 14, desc: '全体に ほのおをはく' },
    { id: 's6', name: 'ポイズン', mp: 3, kind: 'atk', power: 6, ail: 'poison', ailP: 70, fx: 'x:void2', desc: 'てき1体を どくに する' },
    { id: 's7', name: 'スリープ', mp: 4, kind: 'atk', power: 0, ail: 'sleep', ailP: 60, fx: 'x:orbit4', desc: 'てき1体を ねむらせる' },
    { id: 's8', name: 'リカバー', mp: 2, kind: 'cure', power: 0, fx: 'x:loot3', desc: '仲間1人の 状態異常を なおす' },
    { id: 's9', name: 'ブリザド', mp: 4, kind: 'atk', power: 20, desc: 'てき1体に こおりの こうげき' },
    { id: 's10', name: 'パワーアップ', mp: 3, kind: 'buff', power: 0, bst: 'atk', bn: 1, bt: 4, desc: '仲間1人の こうげきを あげる' },
    { id: 's11', name: 'プロテクト', mp: 5, kind: 'buffall', power: 0, bst: 'def', bn: 1, bt: 4, desc: '仲間全員の ぼうぎょを あげる' },
    { id: 's12', name: 'スロウ', mp: 3, kind: 'debuff', power: 0, bst: 'spd', bn: 1, bt: 4, desc: 'てき1体の すばやさを さげる' },
    { id: 's13', name: 'よろいくだき', mp: 3, kind: 'debuff', power: 0, bst: 'def', bn: 1, bt: 4, desc: 'てき1体の ぼうぎょを さげる' },
  ],
});
const BGMS = [['title', 'タイトル'], ['town', '町'], ['field', 'フィールド'], ['dungeon', 'ダンジョン'], ['castle', 'お城'], ['battle', 'たたかい'], ['boss', 'ボス戦'], ['sad', 'しんみり'], ['village', '村'], ['shop', 'お店'], ['night', '夜の町'], ['sea', '海'], ['snow', '雪の町'], ['forest', '森'], ['mystery', 'なぞ・神殿'], ['festival', 'おまつり'], ['none', 'なし']];
const BBGS = [['field', '草原'], ['forest', '森'], ['cave', '洞くつ'], ['castle', 'お城'], ['night', '夜'], ['sea', '海'], ['lava', '火山']];
