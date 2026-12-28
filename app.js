'use strict';
/* RPGスタジオ: ホーム・保存・プレイ画面・共通の部品 */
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
  const el = h(`<div class="sheetBg"><div class="sheet ${full ? 'full' : ''}"><div class="shHead"><b>${esc(title)}</b><button class="shX" aria-label="閉じる">✕</button></div><div class="shBody"></div>${foot ? `<div class="shFoot">${foot}</div>` : ''}</div></div>`);
  const b = $('.shBody', el); if (typeof body === 'string') b.innerHTML = body; else b.append(body);
  const close = () => { if (!el.isConnected) return; el.classList.remove('on'); setTimeout(() => el.remove(), 180); onClose && onClose(); };
  $('.shX', el).onclick = close; el.addEventListener('pointerdown', e => { if (e.target === el) el.dataset.down = 1; }); el.addEventListener('click', e => { if (e.target === el && el.dataset.down) close(); delete el.dataset.down; });
  $('#sheets').append(el); requestAnimationFrame(() => el.classList.add('on'));
  el.close = close; el.body = b; return el;
};
const ask = (text, yes = 'はい', no = 'キャンセル', danger) => new Promise(ok => {
  const s = sheet({ title: '', body: `<p class="askT">${esc(text)}</p><div class="row2"><button class="btn" data-v="0">${esc(no)}</button><button class="btn ${danger ? 'danger' : 'pri'}" data-v="1">${esc(yes)}</button></div>`, onClose: () => ok(false) });
  $$('[data-v]', s).forEach(b => (b.onclick = () => { const v = b.dataset.v === '1'; s.onclose = null; ok(v); s.close(); }));
});
const prompt2 = (title, val = '') => new Promise(ok => {
  let done = false; const s = sheet({ title, body: `<input class="inp" id="pIn" value="${esc(val)}"><div class="row2"><button class="btn" data-v="0">キャンセル</button><button class="btn pri" data-v="1">OK</button></div>`, onClose: () => { if (!done) ok(null); } });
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
const ago = t => { const d = (Date.now() - t) / 1000; return d < 60 ? 'たった今' : d < 3600 ? Math.floor(d / 60) + '分前' : d < 86400 ? Math.floor(d / 3600) + '時間前' : Math.floor(d / 86400) + '日前'; };

/* ---------- 保存(IndexedDB) ---------- */
const DB = (() => {
  let dbp = null; const LS = 'rpg-atelier-projects';
  const open = () => dbp || (dbp = new Promise((ok, ng) => { const r = indexedDB.open('rpg-atelier', 2); r.onupgradeneeded = () => { const d = r.result; if (!d.objectStoreNames.contains('p')) d.createObjectStore('p', { keyPath: 'id' }); if (!d.objectStoreNames.contains('b')) d.createObjectStore('b', { keyPath: 'id' }); }; r.onsuccess = () => ok(r.result); r.onerror = () => ng(r.error); }));
  const tx = async (mode, f, st = 'p') => { const db = await open(); return new Promise((ok, ng) => { const t = db.transaction(st, mode), s = t.objectStore(st), r = f(s); t.oncomplete = () => ok(r && r.result); t.onerror = () => ng(t.error); }); };
  const lsAll = () => { try { return JSON.parse(localStorage.getItem(LS) || '{}'); } catch { return {}; } };
  return {
    all: async () => { try { return await tx('readonly', s => s.getAll()); } catch { return Object.values(lsAll()); } },
    get: async id => { try { return await tx('readonly', s => s.get(id)); } catch { return lsAll()[id]; } },
    put: async p => { p.updated = Date.now(); try { await tx('readwrite', s => s.put(p)); } catch { const a = lsAll(); a[p.id] = p; localStorage.setItem(LS, JSON.stringify(a)); } },
    tx,
    del: async id => { try { await tx('readwrite', s => s.delete(id)); } catch { const a = lsAll(); delete a[id]; localStorage.setItem(LS, JSON.stringify(a)); } },
  };
})();
let saveT = 0;
const saveSoon = P => { clearTimeout(saveT); saveT = setTimeout(() => { DB.put(P); Backup.snap(P, 'auto'); if (typeof Guide !== 'undefined') Guide.watch(P); }, 500); };

/* ---------- 自動バックアップ: 10分に 1回 と、あぶない そうさの まえに 写しを とる (ゲームごとに 20こまで) ---------- */
const Backup = {
  KEEP: 20, GAP: 10 * 60 * 1000, last: {},
  WHY: { auto: '🕘 自動', open: '📂 開いたとき', before: '⚠️ 操作の前', restore: '↩️ 復元の前' },
  async list(pid) { try { return (await DB.tx('readonly', s => s.getAll(), 'b')).filter(b => b.pid === pid).sort((a, b) => b.t - a.t); } catch { return []; } },
  async snap(p, why = 'auto', note = '') {
    if (!p || !p.id) return; const now = Date.now();
    if (why === 'auto' || why === 'open') { if (now - (Backup.last[p.id] || 0) < Backup.GAP) return; const L0 = await Backup.list(p.id); if (L0[0] && now - L0[0].t < Backup.GAP) { Backup.last[p.id] = L0[0].t; return; } }
    Backup.last[p.id] = now;
    try {
      const data = JSON.stringify(p); await DB.tx('readwrite', s => s.put({ id: p.id + '@' + now, pid: p.id, t: now, why, note, name: p.name, maps: p.maps.length, size: data.length, data }), 'b');
      const L = await Backup.list(p.id); for (const b of L.slice(Backup.KEEP)) await DB.tx('readwrite', s => s.delete(b.id), 'b');
    } catch (e) { console.warn('backup', e); }
  },
  async sheet(p, after) {
    const L = await Backup.list(p.id), kb = n => n > 1e6 ? (n / 1e6).toFixed(1) + 'MB' : Math.max(1, Math.round(n / 1000)) + 'KB';
    const tm = t => { const d = new Date(t); return `${d.getMonth() + 1}/${d.getDate()} ${d.getHours()}:${String(d.getMinutes()).padStart(2, '0')}`; };
    const s = sheet({ title: '🕘 バックアップから復元', body: `<p class="note">編集中は10分ごとに、また一括置換やマップの削除などの操作の前に、自動でバックアップを作成しています(最新 ${Backup.KEEP}件)。バックアップはこの端末にのみ保存されるため、大切なゲームは「ファイルに書き出す」でも保存してください。</p>
      <div class="flist">${L.map((b, i) => `<div class="frow bkrow"><small>${Backup.WHY[b.why] || b.why}${b.note ? '・' + esc(b.note) : ''}</small><span><b>${tm(b.t)}</b> (${ago(b.t)})・マップ ${b.maps}・${kb(b.size)}</span><div class="bkb"><button class="btn sm pri" data-r="${i}">↩️ この時点に戻す</button><button class="btn sm" data-c="${i}">⧉ 別のゲームとして開く</button></div></div>`).join('') || '<p class="note">バックアップはまだありません。編集すると自動で作成されます。</p>'}</div>` });
    $$('[data-r]', s).forEach(b => b.onclick = async () => {
      const x = L[+b.dataset.r]; if (!(await ask(`${tm(x.t)} の状態に戻しますか？ 現在の状態もバックアップに残ります。`, '元に戻す'))) return;
      clearTimeout(saveT); const cur = (typeof Editor !== 'undefined' && Editor.P && Editor.P.id === p.id) ? Editor.P : (await DB.get(p.id)) || p; await Backup.snap(cur, 'restore');
      const q = fixProject(JSON.parse(x.data)); q.id = p.id; await DB.put(q); s.close(); toast('復元しました'); after && after(q);
    });
    $$('[data-c]', s).forEach(b => b.onclick = async () => { const x = L[+b.dataset.c], q = fixProject(JSON.parse(x.data)); q.id = uid(); q.name = (q.name || 'ゲーム') + ` (${tm(x.t)})`; await DB.put(q); s.close(); toast('別のゲームとして複製しました'); after && after(null); });
  },
};


/* ---------- プロジェクト ---------- */
const blankProject = () => {
  const m = newMap('はじまりの村', 20, 15, 1);
  return { made: Date.now(), id: uid(), name: 'あたらしいゲーム', updated: Date.now(), title: { name: 'あたらしいゲーム', sub: '', bg: 'night', bgm: 'title', img: '' }, start: { map: m.id, x: 10, y: 7 }, party: ['a1'], gold: 50, images: {}, swNames: {}, maps: [m], ...defaultDB() };
};
const fixProject = p => {   // ふるい・こわれたデータでも うごくように
  const d = defaultDB(); ['actors', 'enemies', 'items', 'skills'].forEach(k => (p[k] = Array.isArray(p[k]) ? p[k] : d[k]));
  p.commons = Array.isArray(p.commons) ? p.commons : []; ['classes', 'sets', 'ails', 'races', 'els', 'ecats', 'wtypes', 'recipes', 'achs', 'reqs', 'stances'].forEach(k => { if (!Array.isArray(p[k])) p[k] = []; }); fixEtypes(p); p.varNames = p.varNames || {}; defIcons(p);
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
    box.innerHTML = L.length ? '' : `<div class="empty"><div class="emBig">🗡️</div><p>ゲームがまだありません。<br>「＋ 新規作成」から始めましょう。<br>はじめての方は、サンプルゲームから作るのがおすすめです。</p></div>`;
    for (const p of L) {
      const m = p.maps.find(m => m.id === p.start.map) || p.maps[0];
      const card = h(`<div class="pcard"><canvas class="pthumb" width="120" height="88"></canvas><div class="pinfo"><b>${esc(p.name)}</b><small>マップ ${p.maps.length}・${ago(p.updated)}</small>${Date.now() - (p.savedFile || p.made || 0) > 7 * 864e5 && p.updated - (p.savedFile || 0) > 864e5 ? `<small class="bknote" data-a="save">💾 しばらくファイルに書き出していません(タップで書き出し)</small>` : ''}<div class="pbtns"><button class="btn pri sm" data-a="play">▶ 遊ぶ</button><button class="btn sm" data-a="edit">✏️ 編集</button><button class="btn sm ic" data-a="more">…</button></div></div></div>`);
      Home.thumb($('canvas', card), p, m);
      card.onclick = e => { const a = e.target.closest('[data-a]'); if (!a) return Editor.open(p); if (a.dataset.a === 'play') Play.open(p, {}); if (a.dataset.a === 'edit') Editor.open(p); if (a.dataset.a === 'more') Home.more(p); if (a.dataset.a === 'save') Exporter.json(p); };
      box.append(card);
    }
  },
  thumb(cv, p, m) {
    if (!m) return; const c = cv.getContext('2d'), sx = Math.max(0, Math.min(m.w - 15, p.start.x - 7)), sy = Math.max(0, Math.min(m.h - 11, p.start.y - 5));
    const b = mkc(240, 176), x = b.getContext('2d');
    for (let y = 0; y < 11; y++) for (let xx = 0; xx < 15; xx++) { const X = sx + xx, Y = sy + y; if (X >= m.w || Y >= m.h) continue; const t0 = tileXY(m.L0[Y * m.w + X], X, Y, 0); if (t0) x.drawImage(t0, xx * 16, y * 16); const t1 = m.L1[Y * m.w + X]; if (t1 && TILES[t1]) x.drawImage(tileXY(t1, X, Y, 0), xx * 16, y * 16, 16, 16); }
    c.imageSmoothingEnabled = false; c.drawImage(b, 0, 0, 120, 88);
  },
  newSheet() {
    const s = sheet({ title: '新規作成', body: `<div class="bigChoice"><button class="choice" data-k="sample"><span>🏰</span><b>サンプルゲームから作る</b><small>村・草原・洞くつ・ボス戦まで入った、すぐ遊べるゲームです。仲間20人(4人で出発し、16人は村で仲間になります)、サイドビュー戦闘。改造しながら使い方を覚えられます。</small></button><button class="choice" data-k="old"><span>📜</span><b>以前のサンプル</b><small>3人パーティ・フロントビュー戦闘の、以前のサンプルゲーム</small></button><button class="choice" data-k="blank"><span>📄</span><b>白紙から作る</b><small>草原だけのマップから自由に作成します</small></button><button class="choice" data-k="file"><span>📥</span><b>ファイルを読み込む</b><small>書き出した .rpg.json を開きます</small></button></div>` });
    $$('[data-k]', s).forEach(b => (b.onclick = async () => {
      s.close(); let p;
      if (b.dataset.k === 'sample') p = tenProject();
      if (b.dataset.k === 'old') p = sampleProject();
      if (b.dataset.k === 'blank') p = blankProject();
      if (b.dataset.k === 'file') { p = await Home.importFile(); if (!p) return; }
      await DB.put(p); Editor.open(p);
    }));
  },
  async importFile() {
    const f = await pickFile('.json,application/json,text/plain,.html'); if (!f) return null;
    try { let t = await f.text(); const m = t.match(/<script id="gameData" type="application\/json">([\s\S]*?)<\/script>/); if (m) t = m[1].replace(/<\\\//g, '</'); const p = fixProject(JSON.parse(t)); delete p._tiles; delete p._export; delete p.pcData; const old = p.id ? await DB.get(p.id) : null; let upd = false; if (old) { upd = await ask(`「${old.name}」と同じゲームです。このファイルで上書きして更新しますか？(この端末で変更した内容は失われます)`, '上書きして更新', '別のゲームとして追加'); if (!upd) p.id = uid(); } else if (!p.id) p.id = uid(); toast(upd ? '更新しました' : '読み込みました'); return p; }
    catch (e) { toast('このファイルは読み込めませんでした'); return null; }
  },
  more(p) {
    const s = sheet({ title: p.name, body: `<div class="list"><button class="li" data-k="html">📱 遊べるファイルで書き出す<small>家族のスマホに送れば、ブラウザだけで遊べます</small></button><button class="li" data-k="app">📲 スマホアプリの形で書き出す (.zip)<small>Webに置くと、リンクを開くだけで遊べ、ホーム画面にアイコンを追加できます</small></button><button class="li" data-k="unity">🎮 Unity用に書き出す (.zip)<small>パソコンの Unity で遊べる形式にします</small></button><button class="li" data-k="unitykit">🧰 Unity用キットをダウンロード<small>最初に1回だけ必要です。Unity のプロジェクトに入れて使います</small></button><button class="li" data-k="json">💾 編集データを書き出す (.rpg.json)<small>別の端末の RPGスタジオで続きを編集できます</small></button><button class="li" data-k="dup">📄 複製する</button><button class="li" data-k="ren">✏️ 名前を変更</button><button class="li" data-k="bk">🕘 バックアップから復元<small>自動で作成したバックアップから復元できます</small></button><button class="li danger" data-k="del">🗑 削除</button></div>` });
    $$('[data-k]', s).forEach(b => (b.onclick = async () => {
      s.close(); const k = b.dataset.k;
      if (k === 'html') Exporter.html(p);
      if (k === 'app') Exporter.app(p);
      if (k === 'json') Exporter.json(p);
      if (k === 'unity') UnityExport.run(p);
      if (k === 'unitykit') { const l = document.createElement('a'); l.href = 'rpg-atelier-unity.zip'; l.download = 'rpg-atelier-unity.zip'; document.body.appendChild(l); l.click(); l.remove(); }
      if (k === 'bk') Backup.sheet(p, () => Home.show());
      if (k === 'dup') { const q = clone(p); q.id = uid(); q.name += ' のコピー'; await DB.put(q); Home.show(); }
      if (k === 'ren') { const n = await prompt2('ゲームの名前', p.name); if (n && n.trim()) { p.name = n.trim(); await DB.put(p); Home.show(); } }
      if (k === 'del') { if (await ask(`「${p.name}」を削除しますか？ この操作は元に戻せません。`, '消しゴム', 'キャンセル', true)) { await DB.del(p.id); Home.show(); } }
    }));
  },
};

/* ---------- 書き出し ---------- */
const Exporter = {
  json(p) { p.savedFile = Date.now(); DB.put(p); if (typeof Guide !== 'undefined') Guide.mark('export'); shareOrDownload(`${p.name}.rpg.json`, new Blob([JSON.stringify(p)], { type: 'application/json' })); },
  async html(p) {
    toast('準備中…');
    if (typeof Guide !== 'undefined') Guide.mark('export');
    try { const html = await Exporter.page(p, false); shareOrDownload(`${p.title.name || p.name}.html`, new Blob([html], { type: 'text/html' })); }
    catch (err) { console.error(err); toast('書き出しに失敗しました'); }
  },
  // スマホアプリの形 (PWA): index.html + manifest + sw.js + アイコン
  async app(p) {
    toast('準備中…');
    try {
      const name = p.title.name || p.name, html = await Exporter.page(p, true), enc = new TextEncoder(), png = c => new Promise(ok => c.toBlob(b => b.arrayBuffer().then(a => ok(new Uint8Array(a))), 'image/png'));
      const orient = p.orient === 'port' ? 'portrait' : p.orient === 'land' ? 'landscape' : 'any', bg = (p.appIcon || {}).bg || '#4a6cd4';
      const man = { name, short_name: name.slice(0, 12), start_url: './', scope: './', display: 'fullscreen', orientation: orient, background_color: '#000000', theme_color: bg, icons: [{ src: 'icon-192.png', sizes: '192x192', type: 'image/png' }, { src: 'icon-512.png', sizes: '512x512', type: 'image/png' }, { src: 'icon-512.png', sizes: '512x512', type: 'image/png', purpose: 'maskable' }] };
      const ver = Date.now().toString(36), sw = `const C='game-${ver}';self.addEventListener('install',e=>{self.skipWaiting();e.waitUntil(caches.open(C).then(c=>c.addAll(['./','index.html','manifest.webmanifest','icon-192.png','icon-512.png','icon-180.png'])))});self.addEventListener('activate',e=>e.waitUntil(caches.keys().then(ks=>Promise.all(ks.filter(k=>k!==C).map(k=>caches.delete(k)))).then(()=>self.clients.claim())));self.addEventListener('fetch',e=>{if(e.request.method!=='GET')return;e.respondWith(fetch(e.request).then(r=>{const cp=r.clone();caches.open(C).then(c=>c.put(e.request,cp));return r}).catch(()=>caches.match(e.request,{ignoreSearch:true})))});`;
      const how = `「${name}」をスマホアプリとして遊ぶ方法\n\n1. この zip を展開し、中のファイルをすべて Web サーバーに置きます。\n   例: GitHub Pages / Netlify Drop (https://app.netlify.com/drop にフォルダをドラッグ) など\n2. 公開されたリンク (https://〜/) を家族や友だちに送ります。\n3. スマホでリンクを開くと、すぐに遊べます。\n   ・iPhone: 共有ボタン →「ホーム画面に追加」\n   ・Android: メニュー →「ホーム画面に追加」/「アプリをインストール」\n   ホーム画面のアイコンから開くと、全画面で遊べます。一度開けば、オフラインでも遊べます。\n\n※ index.html をダブルクリックするだけでも遊べますが、ホーム画面に追加するには Web に置く必要があります。\n`;
      await appIconLoad(p);
      const files = [{ name: 'index.html', data: enc.encode(html) }, { name: 'manifest.webmanifest', data: enc.encode(JSON.stringify(man, null, 1)) }, { name: 'sw.js', data: enc.encode(sw) }, { name: 'icon-192.png', data: await png(drawAppIcon(p, 192)) }, { name: 'icon-512.png', data: await png(drawAppIcon(p, 512)) }, { name: 'icon-180.png', data: await png(drawAppIcon(p, 180)) }, { name: '遊び方.txt', data: enc.encode(how) }];
      shareOrDownload(`${name}_app.zip`, UnityExport.zip(files));
    } catch (err) { console.error(err); toast('書き出しに失敗しました'); }
  },
  async page(p, app) {
    {
      const [d, a, e, css] = await Promise.all(['data.js', 'audio.js', 'engine.js', 'app.css'].map(f => fetch(f).then(r => r.text())));
      const q = clone(p); q.pcData = {}; const toURL = b => new Promise(ok => { const r = new FileReader(); r.onload = () => ok(r.result); r.readAsDataURL(b); });
      for (const n of pcUsed(p).flatMap(pcFiles)) { try { q.pcData[n] = await toURL(await (await fetch('chars/' + n + '.png')).blob()); } catch {} }
      for (const n of bgUsed(p)) { try { q.pcData[n] = await toURL(await (await fetch('chars/' + n + '.png')).blob()); } catch {} }
      if (texUsed(p)) { try { q.pcData.tiles_ex = await toURL(await (await fetch('chars/tiles_ex.png')).blob()); } catch {} }
      q.iconData = {}; for (const n of iconsUsed(p)) { try { q.iconData[n] = await toURL(await (await fetch('icons/' + n + '.png')).blob()); } catch {} }
      const data = JSON.stringify(q).replace(/<\//g, '<\\/');
      await appIconLoad(p); const ico = app ? '<link rel="manifest" href="manifest.webmanifest"><link rel="apple-touch-icon" href="icon-180.png"><link rel="icon" href="icon-192.png">' : `<link rel="apple-touch-icon" href="${drawAppIcon(p, 180).toDataURL()}"><link rel="icon" href="${drawAppIcon(p, 64).toDataURL()}">`;
      const html = `<!doctype html><html lang="ja"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1,viewport-fit=cover,user-scalable=no"><meta name="apple-mobile-web-app-capable" content="yes"><meta name="mobile-web-app-capable" content="yes"><meta name="apple-mobile-web-app-status-bar-style" content="black-translucent"><meta name="apple-mobile-web-app-title" content="${esc(p.title.name || p.name)}"><meta name="theme-color" content="#000000">${ico}<title>${esc(p.title.name || p.name)}</title>
<link href="https://fonts.googleapis.com/css2?family=DotGothic16&display=swap" rel="stylesheet"><style>${css}</style></head><body class="solo">
${PLAY_HTML}<div id="sheets"></div><div id="toast"></div>
<script id="gameData" type="application/json">${data}</script>
<script>${d}<\/script><script>${a}<\/script><script>${e}<\/script>
<script>${PLAYER_JS}<\/script>${app ? `<script>if ('serviceWorker' in navigator && location.protocol.startsWith('http')) navigator.serviceWorker.register('sw.js').catch(() => {});<\/script>` : ''}</body></html>`;
      return html;
    }
  },
};

/* ---------- プレイ画面 ---------- */
const PLAY_HTML = `<div id="play" class="scr hide"><div id="gameBox"><canvas></canvas></div>
<div id="pad"><div id="dpad"><div class="dp u">▲</div><div class="dp l">◀</div><div class="dp c"></div><div class="dp r">▶</div><div class="dp d">▼</div></div>
<div id="ab"><button id="bB" class="abtn">B</button><button id="bA" class="abtn">A</button></div></div>
<button id="playX" aria-label="終了">✕</button><button id="playDbg" aria-label="テスト用ツール">🛠</button><button id="playFast" aria-label="早送り">⏩</button><button id="playAuto" aria-label="オート戦闘">AUTO</button><button id="playMsg" aria-label="会話のオート送り">MSG</button><button id="playLog" aria-label="会話ログ">LOG</button><button id="playQS" aria-label="クイックセーブ (長押しでクイックロード)">💾</button><button id="playMenu" aria-label="メニュー・戻る">≡</button><div id="stick"><i></i></div><div id="playHint">A=調べる・決定　B=メニュー・戻る</div></div>`;
// 書き出したファイルでも このコードで うごく
const PLAYER_JS = `(${(() => {
  const showScr = id => document.querySelectorAll('.scr').forEach(s => s.classList.toggle('hide', s.id !== id));
  const Pad = el => {
    const dp = el.querySelector('#dpad'); let cur = null;
    const set = d => { if (d === cur) return; if (cur) ENG.up(cur); cur = d; if (d) { ENG.down(d); if (navigator.vibrate) navigator.vibrate(6); } };
    const at = e => { const r = dp.getBoundingClientRect(), x = e.clientX - r.left - r.width / 2, y = e.clientY - r.top - r.height / 2; if (Math.hypot(x, y) < r.width * 0.12) return null; return Math.abs(x) > Math.abs(y) ? (x < 0 ? 'left' : 'right') : y < 0 ? 'up' : 'down'; };
    dp.addEventListener('pointerdown', e => { e.preventDefault(); dp.setPointerCapture(e.pointerId); set(at(e)); });
    dp.addEventListener('pointermove', e => { if (dp.hasPointerCapture(e.pointerId)) set(at(e)); });
    const end = () => set(null); dp.addEventListener('pointerup', end); dp.addEventListener('pointercancel', end); dp.addEventListener('lostpointercapture', end);
    const offAll = () => { set(null); el.querySelectorAll('#bA, #bB').forEach(b => b.classList.remove('on')); if (ENG.release) ENG.release(); }; window.addEventListener('blur', offAll); document.addEventListener('visibilitychange', () => { if (document.hidden) offAll(); });
    [['#bA', 'a'], ['#bB', 'b']].forEach(([s, k]) => { const b = el.querySelector(s); b.addEventListener('pointerdown', e => { e.preventDefault(); b.classList.add('on'); ENG.down(k); if (navigator.vibrate) navigator.vibrate(8); }); const u = () => { b.classList.remove('on'); ENG.up(k); }; b.addEventListener('pointerup', u); b.addEventListener('pointercancel', u); b.addEventListener('pointerleave', u); });
    { const mb = el.querySelector('#playMenu'); if (mb) { mb.addEventListener('pointerdown', e => { e.preventDefault(); e.stopPropagation(); ENG.down('b'); }); const u2 = () => ENG.up('b'); mb.addEventListener('pointerup', u2); mb.addEventListener('pointercancel', u2); } }
    el.addEventListener('contextmenu', e => e.preventDefault());
  };
  window.Pad = Pad; window.showScr = window.showScr || showScr;
  // 💾 ボタン: タップで クイックセーブ / 長押しで クイックロード
  const qsBtn = (b, P) => { if (!b) return; b.style.display = P && P.noQuick ? 'none' : ''; let tm = null, long = false;
    b.onpointerdown = e => { e.preventDefault(); long = false; clearTimeout(tm); tm = setTimeout(() => { long = true; ENG.quick('load'); }, 600); };
    b.onpointerup = e => { e.preventDefault(); clearTimeout(tm); if (!long) ENG.quick('save'); };
    b.onpointerleave = b.onpointercancel = () => clearTimeout(tm); b.oncontextmenu = e => e.preventDefault(); };
  window.qsBtn = qsBtn;
  // MSG ボタン: タップで オート送り / ながおしの あいだ よんだ 会話を とばす
  const msgBtn = (b, P) => { if (!b) return; b.style.display = P && P.noAmsg && P.noSkip ? 'none' : ''; let tm = null, sk = false;
    b.onclick = null; b.onpointerdown = e => { e.preventDefault(); sk = false; clearTimeout(tm); tm = setTimeout(() => { if (P && P.noSkip) return; sk = true; ENG.skip(true); b.classList.add('skip'); }, 350); };
    b.onpointerup = e => { e.preventDefault(); clearTimeout(tm); if (sk) { ENG.skip(false); b.classList.remove('skip'); } else if (!(P && P.noAmsg)) ENG.amsg(); };
    b.onpointerleave = b.onpointercancel = () => { clearTimeout(tm); if (sk) { ENG.skip(false); b.classList.remove('skip'); sk = false; } }; b.oncontextmenu = e => e.preventDefault(); };
  window.msgBtn = msgBtn;
  const gd = document.getElementById('gameData');
  if (gd) {   // 書き出したファイルのとき
    const P = JSON.parse(gd.textContent), el = document.getElementById('play');
    showScr('play'); el.querySelector('#playX').style.display = 'none'; Pad(el); if (typeof padStyle === 'function') padStyle(el, P);
    const fb = el.querySelector('#playFast'); fb.style.display = P.noFast ? 'none' : ''; fb.onclick = () => ENG.fast(); qsBtn(el.querySelector('#playQS'), P); const ab = el.querySelector('#playAuto'); ab.style.display = P.noAuto ? 'none' : ''; ab.onclick = () => ENG.auto(); const mb = el.querySelector('#playMsg'), lb = el.querySelector('#playLog'); msgBtn(mb, P); lb.style.display = P.noLog ? 'none' : ''; lb.onclick = () => ENG.log();
    const go = () => { ENG.start(P, el.querySelector('#gameBox'), { onFast: f => fb.classList.toggle('on', f), onAuto: f => ab.classList.toggle('on', f), onAmsg: f => mb.classList.toggle('on', f), onBattle: f => el.querySelector('#playQS').classList.toggle('off', f) }); };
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
    $('#playX').onclick = quit; const db = $('#playDbg'); db.style.display = o.test ? '' : 'none'; db.onclick = () => ENG.debug(); const fb = $('#playFast'); fb.classList.remove('on'); fb.style.display = p.noFast ? 'none' : ''; fb.onclick = () => ENG.fast(); qsBtn($('#playQS'), p); $('#playQS').classList.remove('off'); const ab = $('#playAuto'); ab.classList.remove('on'); ab.style.display = p.noAuto ? 'none' : ''; ab.onclick = () => ENG.auto(); const mb = $('#playMsg'), lb = $('#playLog'); msgBtn(mb, p); lb.style.display = p.noLog ? 'none' : ''; lb.onclick = () => ENG.log();
    requestAnimationFrame(() => ENG.start(clone(p), $('#gameBox'), { ...o, onQuit: quit, onFast: f => $('#playFast').classList.toggle('on', f), onAuto: f => $('#playAuto').classList.toggle('on', f), onAmsg: f => $('#playMsg').classList.toggle('on', f), onBattle: f => $('#playQS').classList.toggle('off', f) }));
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
  document.addEventListener('contextmenu', e => { if (e.target.closest('img, canvas, .scell, .exb, #tabMap')) e.preventDefault(); });
  document.addEventListener('selectstart', e => { if (e.target.closest && e.target.closest('#tabMap') && !e.target.closest('input, textarea, select')) e.preventDefault(); });
});

// 左右スワイプで タブを きりかえる: 指を おいた ところに いちばん 近い タブの 列 (入力画面の 小さな タブ・設定の タブ・データの しゅるい) を うごかし、
// はしまで いったら 下の「マップ・データ・設定」へ。マップの 絵・パレット・道具・スライダー・横に スクロールする 列の 上では なにも しない
(() => {
  const STRIP = '.ftabs, #ptabs, #dseg', NOSW = '#mapCv, .gcv, #ppCv, #loupe, input[type=range], textarea, select, #mapWrap, #palette, #tools, #pcats, .ftabs, #ptabs, .etabs, .gchips, .chips, .evchips, .ptabs';
  const vis = el => !!el && el.offsetParent !== null;
  const btns = s => [...s.querySelectorAll('button')].filter(b => vis(b) && !b.classList.contains('add') && !b.disabled);
  // 指の 下から 上の 要素へ たどって、いちばん 近い タブの 列を さがす (おなじ 高さに いくつか あれば 指より 前に ある さいごの 列)
  const stripFor = (t, stop) => { for (let el = t; el && el !== stop.parentElement; el = el.parentElement) { const L = [...el.querySelectorAll(STRIP)].filter(s => vis(s) && btns(s).length > 1 && !s.contains(t)); const pre = L.filter(s => s.compareDocumentPosition(t) & Node.DOCUMENT_POSITION_FOLLOWING); if (pre.length) return pre[pre.length - 1]; if (L.length) return L[0]; if (el === stop) break; } return null; };
  const step = (s, d) => { const B = btns(s), i = B.findIndex(b => b.classList.contains('on')), j = (i < 0 ? 0 : i) + d; if (j < 0 || j >= B.length) return false; B[j].click(); B[j].scrollIntoView({ block: 'nearest', inline: 'nearest' }); return true; };
  let s0 = null;
  document.addEventListener('touchstart', e => { s0 = null; if (e.touches.length !== 1) return; const t = e.target; if (!(t instanceof Element) || t.closest(NOSW) || t.isContentEditable || (t.tagName === 'INPUT' && t.type !== 'checkbox')) return;
    const ed = $('#edit'); if (!ed || ed.classList.contains('hide')) return; const sh = [...document.querySelectorAll('#sheets .sheetBg')].pop(); if (sh ? !sh.contains(t) : !ed.contains(t)) return;
    s0 = { x: e.touches[0].clientX, y: e.touches[0].clientY, t: Date.now(), el: t, sh }; }, { passive: true });
  document.addEventListener('touchend', e => { const s = s0; s0 = null; if (!s || !e.changedTouches.length) return; const dx = e.changedTouches[0].clientX - s.x, dy = e.changedTouches[0].clientY - s.y;
    if (Math.abs(dx) < 60 || Math.abs(dx) < Math.abs(dy) * 1.8 || Date.now() - s.t > 700) return; if (window.getSelection && String(getSelection()).length) return;
    const d = dx < 0 ? 1 : -1;
    if (s.sh) { const st = stripFor(s.el, $('.sheet', s.sh) || s.sh); if (st) step(st, d); return; }
    const sec = s.el.closest('#edit .tab'), st = sec && stripFor(s.el, sec); if (st && step(st, d)) return;
    const main = $('.etabs'); if (main) step(main, d); }, { passive: true });
})();
