'use strict';
/* RPGアトリエ: ホーム・保存・プレイ画面・共通の部品 */
const $ = (s, el = document) => el.querySelector(s), $$ = (s, el = document) => [...el.querySelectorAll(s)];
const esc = s => String(s == null ? '' : s).replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
const h = html => { const t = document.createElement('template'); t.innerHTML = html.trim(); return t.content.firstElementChild; };
const clone = o => JSON.parse(JSON.stringify(o));

/* ---------- 画面の高さ(iPhoneのホーム画面アプリ用) ---------- */
const fitH = () => {
  const st = matchMedia('(display-mode: standalone)').matches || navigator.standalone, port = innerHeight > innerWidth;
  let hh = innerHeight; if (st && port && screen.height > innerHeight && screen.height - innerHeight < 160) hh = screen.height;
  document.documentElement.style.setProperty('--H', hh + 'px');
};
addEventListener('resize', fitH); fitH();

/* ---------- 小さな部品 ---------- */
let toastT = 0;
const toast = s => { const t = $('#toast'); t.textContent = s; t.classList.add('on'); clearTimeout(toastT); toastT = setTimeout(() => t.classList.remove('on'), 1800); };
const sheet = ({ title = '', body = '', full = false, onClose, foot = '' }) => {
  const el = h(`<div class="sheetBg"><div class="sheet ${full ? 'full' : ''}"><div class="shHead"><b>${esc(title)}</b><button class="shX" aria-label="とじる">✕</button></div><div class="shBody"></div>${foot ? `<div class="shFoot">${foot}</div>` : ''}</div></div>`);
  const b = $('.shBody', el); if (typeof body === 'string') b.innerHTML = body; else b.append(body);
  const close = () => { if (!el.isConnected) return; el.classList.remove('on'); setTimeout(() => el.remove(), 180); onClose && onClose(); };
  $('.shX', el).onclick = close; el.addEventListener('pointerdown', e => { if (e.target === el) el.dataset.down = 1; }); el.addEventListener('click', e => { if (e.target === el && el.dataset.down) close(); delete el.dataset.down; });
  $('#sheets').append(el); requestAnimationFrame(() => el.classList.add('on'));
  el.close = close; el.body = b; return el;
};
const ask = (text, yes = 'はい', no = 'やめる', danger) => new Promise(ok => {
  const s = sheet({ title: '', body: `<p class="askT">${esc(text)}</p><div class="row2"><button class="btn" data-v="0">${esc(no)}</button><button class="btn ${danger ? 'danger' : 'pri'}" data-v="1">${esc(yes)}</button></div>`, onClose: () => ok(false) });
  $$('[data-v]', s).forEach(b => (b.onclick = () => { const v = b.dataset.v === '1'; s.onclose = null; ok(v); s.close(); }));
});
const prompt2 = (title, val = '') => new Promise(ok => {
  let done = false; const s = sheet({ title, body: `<input class="inp" id="pIn" value="${esc(val)}"><div class="row2"><button class="btn" data-v="0">やめる</button><button class="btn pri" data-v="1">OK</button></div>`, onClose: () => { if (!done) ok(null); } });
  const i = $('#pIn', s); setTimeout(() => i.focus(), 200);
  $$('[data-v]', s).forEach(b => (b.onclick = () => { done = true; ok(b.dataset.v === '1' ? i.value : null); s.close(); }));
});
const pickFile = accept => new Promise(ok => { const i = h(`<input type="file" accept="${accept}" style="display:none">`); i.onchange = () => { ok(i.files[0] || null); i.remove(); }; document.body.append(i); i.click(); });
const readImg = f => new Promise((ok, ng) => { const u = URL.createObjectURL(f), im = new Image(); im.onload = () => { ok(im); setTimeout(() => URL.revokeObjectURL(u), 1000); }; im.onerror = ng; im.src = u; });
const download = (name, blob) => { const a = h(`<a download="${esc(name)}"></a>`); a.href = URL.createObjectURL(blob); document.body.append(a); a.click(); setTimeout(() => { URL.revokeObjectURL(a.href); a.remove(); }, 2000); };
const shareOrDownload = async (name, blob) => {
  const f = new File([blob], name, { type: blob.type });
  if (navigator.canShare && navigator.canShare({ files: [f] })) { try { await navigator.share({ files: [f], title: name }); return; } catch (e) { if (e.name === 'AbortError') return; } }
  download(name, blob);
};
const ago = t => { const d = (Date.now() - t) / 1000; return d < 60 ? 'いま' : d < 3600 ? Math.floor(d / 60) + '分まえ' : d < 86400 ? Math.floor(d / 3600) + '時間まえ' : Math.floor(d / 86400) + '日まえ'; };

/* ---------- 保存(IndexedDB) ---------- */
const DB = (() => {
  let dbp = null; const LS = 'rpg-atelier-projects';
  const open = () => dbp || (dbp = new Promise((ok, ng) => { const r = indexedDB.open('rpg-atelier', 1); r.onupgradeneeded = () => r.result.createObjectStore('p', { keyPath: 'id' }); r.onsuccess = () => ok(r.result); r.onerror = () => ng(r.error); }));
  const tx = async (mode, f) => { const db = await open(); return new Promise((ok, ng) => { const t = db.transaction('p', mode), s = t.objectStore('p'), r = f(s); t.oncomplete = () => ok(r && r.result); t.onerror = () => ng(t.error); }); };
  const lsAll = () => { try { return JSON.parse(localStorage.getItem(LS) || '{}'); } catch { return {}; } };
  return {
    all: async () => { try { return await tx('readonly', s => s.getAll()); } catch { return Object.values(lsAll()); } },
    get: async id => { try { return await tx('readonly', s => s.get(id)); } catch { return lsAll()[id]; } },
    put: async p => { p.updated = Date.now(); try { await tx('readwrite', s => s.put(p)); } catch { const a = lsAll(); a[p.id] = p; localStorage.setItem(LS, JSON.stringify(a)); } },
    del: async id => { try { await tx('readwrite', s => s.delete(id)); } catch { const a = lsAll(); delete a[id]; localStorage.setItem(LS, JSON.stringify(a)); } },
  };
})();
let saveT = 0;
const saveSoon = P => { clearTimeout(saveT); saveT = setTimeout(() => DB.put(P), 500); };

/* ---------- プロジェクト ---------- */
const blankProject = () => {
  const m = newMap('はじまりの村', 20, 15, 1);
  return { id: uid(), name: 'あたらしいゲーム', updated: Date.now(), title: { name: 'あたらしいゲーム', sub: '', bg: 'night', bgm: 'title', img: '' }, start: { map: m.id, x: 10, y: 7 }, party: ['a1'], gold: 50, images: {}, swNames: {}, maps: [m], ...defaultDB() };
};
const fixProject = p => {   // ふるい・こわれたデータでも うごくように
  const d = defaultDB(); ['actors', 'enemies', 'items', 'skills'].forEach(k => (p[k] = Array.isArray(p[k]) ? p[k] : d[k]));
  p.commons = Array.isArray(p.commons) ? p.commons : []; ['classes', 'sets', 'ails', 'races', 'els', 'ecats', 'wtypes', 'recipes', 'achs', 'stances'].forEach(k => { if (!Array.isArray(p[k])) p[k] = []; }); fixEtypes(p); p.varNames = p.varNames || {}; defIcons(p);
  p.title = { name: p.name || 'RPG', sub: '', bg: 'night', bgm: 'title', img: '', ...(p.title || {}) }; p.images = p.images || {}; p.swNames = p.swNames || {};
  if (!Array.isArray(p.maps) || !p.maps.length) p.maps = [newMap('マップ1')];
  p.maps.forEach(m => { m.L0 = m.L0 || Array(m.w * m.h).fill(1); m.L1 = m.L1 || Array(m.w * m.h).fill(0); m.events = m.events || []; m.enc = m.enc || { rate: 0, list: [] }; });
  if (!p.start || !p.maps.some(m => m.id === p.start.map)) p.start = { map: p.maps[0].id, x: 0, y: 0 };
  p.party = (p.party || []).filter(id => p.actors.some(a => a.id === id)); if (!p.party.length && p.actors[0]) p.party = [p.actors[0].id];
  p.enemies.forEach(e => { if (!e.lv) e.lv = 1; if (!e.gr) e.gr = 'normal'; }); if (!p.diff) p.diff = 'normal';
  if (p.gold == null) p.gold = 0; return p;
};

/* ---------- ホーム ---------- */
const Home = {
  async show() {
    showScr('home'); const L = (await DB.all()).sort((a, b) => b.updated - a.updated), box = $('#plist');
    box.innerHTML = L.length ? '' : `<div class="empty"><div class="emBig">🗡️</div><p>まだ ゲームが ありません。<br>「＋ あたらしく作る」から はじめよう！<br>サンプルゲームから 作るのが おすすめです。</p></div>`;
    for (const p of L) {
      const m = p.maps.find(m => m.id === p.start.map) || p.maps[0];
      const card = h(`<div class="pcard"><canvas class="pthumb" width="120" height="88"></canvas><div class="pinfo"><b>${esc(p.name)}</b><small>マップ ${p.maps.length}・${ago(p.updated)}</small><div class="pbtns"><button class="btn pri sm" data-a="play">▶ あそぶ</button><button class="btn sm" data-a="edit">✏️ つくる</button><button class="btn sm ic" data-a="more">…</button></div></div></div>`);
      Home.thumb($('canvas', card), p, m);
      card.onclick = e => { const a = e.target.closest('[data-a]'); if (!a) return Editor.open(p); if (a.dataset.a === 'play') Play.open(p, {}); if (a.dataset.a === 'edit') Editor.open(p); if (a.dataset.a === 'more') Home.more(p); };
      box.append(card);
    }
  },
  thumb(cv, p, m) {
    if (!m) return; const c = cv.getContext('2d'), sx = Math.max(0, Math.min(m.w - 15, p.start.x - 7)), sy = Math.max(0, Math.min(m.h - 11, p.start.y - 5));
    const b = mkc(240, 176), x = b.getContext('2d');
    for (let y = 0; y < 11; y++) for (let xx = 0; xx < 15; xx++) { const X = sx + xx, Y = sy + y; if (X >= m.w || Y >= m.h) continue; const t0 = tileCv(m.L0[Y * m.w + X]); if (t0) x.drawImage(t0, xx * 16, y * 16); const t1 = m.L1[Y * m.w + X]; if (t1 && TILES[t1]) x.drawImage(tileCv(t1), xx * 16, y * 16, 16, 16); }
    c.imageSmoothingEnabled = false; c.drawImage(b, 0, 0, 120, 88);
  },
  newSheet() {
    const s = sheet({ title: 'あたらしく作る', body: `<div class="bigChoice"><button class="choice" data-k="sample"><span>🏰</span><b>サンプルゲームから</b><small>村・草原・洞くつ・ボスまで 入った 遊べるゲーム。いじって おぼえよう</small></button><button class="choice" data-k="blank"><span>📄</span><b>まっさらから</b><small>草原だけの マップから 自由に作る</small></button><button class="choice" data-k="file"><span>📥</span><b>ファイルを読みこむ</b><small>書き出した .rpg.json を ひらく</small></button></div>` });
    $$('[data-k]', s).forEach(b => (b.onclick = async () => {
      s.close(); let p;
      if (b.dataset.k === 'sample') p = sampleProject();
      if (b.dataset.k === 'blank') p = blankProject();
      if (b.dataset.k === 'file') { p = await Home.importFile(); if (!p) return; }
      await DB.put(p); Editor.open(p);
    }));
  },
  async importFile() {
    const f = await pickFile('.json,application/json,text/plain,.html'); if (!f) return null;
    try { let t = await f.text(); const m = t.match(/<script id="gameData" type="application\/json">([\s\S]*?)<\/script>/); if (m) t = m[1].replace(/<\\\//g, '</'); const p = fixProject(JSON.parse(t)); delete p._tiles; delete p._export; delete p.pcData; const old = p.id ? await DB.get(p.id) : null; let upd = false; if (old) { upd = await ask(`「${old.name}」と おなじ ゲームです。このファイルで 上書きして 更新しますか？ (この端末で 変えたところは きえます)`, '上書きして 更新', 'べつに 追加'); if (!upd) p.id = uid(); } else if (!p.id) p.id = uid(); toast(upd ? '更新しました' : '読みこみました'); return p; }
    catch (e) { toast('このファイルは 読みこめませんでした'); return null; }
  },
  more(p) {
    const s = sheet({ title: p.name, body: `<div class="list"><button class="li" data-k="html">📱 遊べるファイルで書き出す<small>家族のスマホに送ると、ブラウザだけで遊べます</small></button><button class="li" data-k="unity">🎮 Unity用に書き出す (.zip)<small>パソコンの Unity で 遊べる形にします</small></button><button class="li" data-k="unitykit">🧰 Unity用セットをダウンロード<small>はじめに 1回だけ。Unity のプロジェクトに入れて使います</small></button><button class="li" data-k="json">💾 作りかけを書き出す (.rpg.json)<small>べつの端末の RPGアトリエで つづきを作れます</small></button><button class="li" data-k="dup">📄 コピーを作る</button><button class="li" data-k="ren">✏️ 名前をかえる</button><button class="li danger" data-k="del">🗑 けす</button></div>` });
    $$('[data-k]', s).forEach(b => (b.onclick = async () => {
      s.close(); const k = b.dataset.k;
      if (k === 'html') Exporter.html(p);
      if (k === 'json') Exporter.json(p);
      if (k === 'unity') UnityExport.run(p);
      if (k === 'unitykit') { const l = document.createElement('a'); l.href = 'rpg-atelier-unity.zip'; l.download = 'rpg-atelier-unity.zip'; document.body.appendChild(l); l.click(); l.remove(); }
      if (k === 'dup') { const q = clone(p); q.id = uid(); q.name += ' のコピー'; await DB.put(q); Home.show(); }
      if (k === 'ren') { const n = await prompt2('ゲームの名前', p.name); if (n && n.trim()) { p.name = n.trim(); await DB.put(p); Home.show(); } }
      if (k === 'del') { if (await ask(`「${p.name}」を けしますか？ もとに もどせません。`, 'けす', 'やめる', true)) { await DB.del(p.id); Home.show(); } }
    }));
  },
};

/* ---------- 書き出し ---------- */
const Exporter = {
  json(p) { shareOrDownload(`${p.name}.rpg.json`, new Blob([JSON.stringify(p)], { type: 'application/json' })); },
  async html(p) {
    toast('じゅんびちゅう…');
    try {
      const [d, a, e, css] = await Promise.all(['data.js', 'audio.js', 'engine.js', 'app.css'].map(f => fetch(f).then(r => r.text())));
      const q = clone(p); q.pcData = {}; const toURL = b => new Promise(ok => { const r = new FileReader(); r.onload = () => ok(r.result); r.readAsDataURL(b); });
      for (const n of pcUsed(p).flatMap(pcFiles)) { try { q.pcData[n] = await toURL(await (await fetch('chars/' + n + '.png')).blob()); } catch {} }
      if (texUsed(p)) { try { q.pcData.tiles_ex = await toURL(await (await fetch('chars/tiles_ex.png')).blob()); } catch {} }
      q.iconData = {}; for (const n of iconsUsed(p)) { try { q.iconData[n] = await toURL(await (await fetch('icons/' + n + '.png')).blob()); } catch {} }
      const data = JSON.stringify(q).replace(/<\//g, '<\\/');
      const html = `<!doctype html><html lang="ja"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1,viewport-fit=cover,user-scalable=no"><meta name="apple-mobile-web-app-capable" content="yes"><title>${esc(p.title.name || p.name)}</title>
<link href="https://fonts.googleapis.com/css2?family=DotGothic16&display=swap" rel="stylesheet"><style>${css}</style></head><body class="solo">
${PLAY_HTML}<div id="sheets"></div><div id="toast"></div>
<script id="gameData" type="application/json">${data}</script>
<script>${d}<\/script><script>${a}<\/script><script>${e}<\/script>
<script>${PLAYER_JS}<\/script></body></html>`;
      shareOrDownload(`${p.title.name || p.name}.html`, new Blob([html], { type: 'text/html' }));
    } catch (err) { console.error(err); toast('書き出しに しっぱいしました'); }
  },
};

/* ---------- プレイ画面 ---------- */
const PLAY_HTML = `<div id="play" class="scr hide"><div id="gameBox"><canvas></canvas></div>
<div id="pad"><div id="dpad"><div class="dp u">▲</div><div class="dp l">◀</div><div class="dp c"></div><div class="dp r">▶</div><div class="dp d">▼</div></div>
<div id="ab"><button id="bB" class="abtn">B</button><button id="bA" class="abtn">A</button></div></div>
<button id="playX" aria-label="おわる">✕</button><button id="playDbg" aria-label="テストの べんり画面">🛠</button><button id="playFast" aria-label="早送り">⏩</button><button id="playMenu" aria-label="メニュー・もどる">≡</button><div id="stick"><i></i></div><div id="playHint">A=しらべる・けってい　B=メニュー・もどる</div></div>`;
// 書き出したファイルでも このコードで うごく
const PLAYER_JS = `(${(() => {
  const showScr = id => document.querySelectorAll('.scr').forEach(s => s.classList.toggle('hide', s.id !== id));
  const Pad = el => {
    const dp = el.querySelector('#dpad'); let cur = null;
    const set = d => { if (d === cur) return; if (cur) ENG.up(cur); cur = d; if (d) { ENG.down(d); if (navigator.vibrate) navigator.vibrate(6); } };
    const at = e => { const r = dp.getBoundingClientRect(), x = e.clientX - r.left - r.width / 2, y = e.clientY - r.top - r.height / 2; if (Math.hypot(x, y) < r.width * 0.12) return null; return Math.abs(x) > Math.abs(y) ? (x < 0 ? 'left' : 'right') : y < 0 ? 'up' : 'down'; };
    dp.addEventListener('pointerdown', e => { e.preventDefault(); dp.setPointerCapture(e.pointerId); set(at(e)); });
    dp.addEventListener('pointermove', e => { if (dp.hasPointerCapture(e.pointerId)) set(at(e)); });
    const end = () => set(null); dp.addEventListener('pointerup', end); dp.addEventListener('pointercancel', end);
    [['#bA', 'a'], ['#bB', 'b']].forEach(([s, k]) => { const b = el.querySelector(s); b.addEventListener('pointerdown', e => { e.preventDefault(); b.classList.add('on'); ENG.down(k); if (navigator.vibrate) navigator.vibrate(8); }); const u = () => { b.classList.remove('on'); ENG.up(k); }; b.addEventListener('pointerup', u); b.addEventListener('pointercancel', u); b.addEventListener('pointerleave', u); });
    { const mb = el.querySelector('#playMenu'); if (mb) { mb.addEventListener('pointerdown', e => { e.preventDefault(); e.stopPropagation(); ENG.down('b'); }); const u2 = () => ENG.up('b'); mb.addEventListener('pointerup', u2); mb.addEventListener('pointercancel', u2); } }
    el.addEventListener('contextmenu', e => e.preventDefault());
  };
  window.Pad = Pad; window.showScr = window.showScr || showScr;
  const gd = document.getElementById('gameData');
  if (gd) {   // 書き出したファイルのとき
    const P = JSON.parse(gd.textContent), el = document.getElementById('play');
    showScr('play'); el.querySelector('#playX').style.display = 'none'; Pad(el); if (typeof padStyle === 'function') padStyle(el, P);
    const fb = el.querySelector('#playFast'); fb.style.display = P.noFast ? 'none' : ''; fb.onclick = () => ENG.fast();
    const go = () => { ENG.start(P, el.querySelector('#gameBox'), { onFast: f => fb.classList.toggle('on', f) }); };
    if (document.readyState === 'complete') go(); else addEventListener('load', go);
    const fh = () => document.documentElement.style.setProperty('--H', innerHeight + 'px'); addEventListener('resize', fh); fh();
  }
}).toString()})();`;
const Play = {
  ready: false,
  open(p, o) {
    const el = $('#play'); if (!Play.ready) { Pad(el); Play.ready = true; }
    showScr('play'); padStyle(el, p); const back = o.back || (() => Home.show());
    const quit = () => { ENG.stop(); back(); };
    $('#playX').onclick = quit; const db = $('#playDbg'); db.style.display = o.test ? '' : 'none'; db.onclick = () => ENG.debug(); const fb = $('#playFast'); fb.classList.remove('on'); fb.style.display = p.noFast ? 'none' : ''; fb.onclick = () => ENG.fast();
    requestAnimationFrame(() => ENG.start(clone(p), $('#gameBox'), { ...o, onQuit: quit, onFast: f => $('#playFast').classList.toggle('on', f) }));
  },
};

/* ---------- 画面のきりかえ ---------- */
const showScr = id => $$('.scr').forEach(s => s.classList.toggle('hide', s.id !== id));

/* ---------- はじまり ---------- */
addEventListener('DOMContentLoaded', () => {
  $('#home').insertAdjacentHTML('afterend', PLAY_HTML);
  (0, eval)(PLAYER_JS);
  $('#newBtn').onclick = () => Home.newSheet();
  Home.show();
  if ('serviceWorker' in navigator && location.protocol !== 'file:') navigator.serviceWorker.register('sw.js').catch(() => {});
  document.addEventListener('gesturestart', e => e.preventDefault());
});
