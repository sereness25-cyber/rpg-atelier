'use strict';
/* RPGアトリエ: エディター */
const DIRS = [['', 'そのまま'], [0, '下'], [1, '左'], [2, '右'], [3, '上']];
const SES = [['ok', 'けってい'], ['cancel', 'キャンセル'], ['slash', 'きりつけ'], ['fire', 'ほのお'], ['ice', 'こおり'], ['bolt', 'いなずま'], ['void', 'やみ'], ['shield', 'まもり'], ['chest', '宝箱'], ['item', 'てにいれた'], ['door', 'とびら'], ['hit', 'こうげき'], ['crit', 'つよいこうげき'], ['magic', 'まほう'], ['heal', 'かいふく'], ['lvup', 'レベルアップ'], ['win', 'かち'], ['lose', 'まけ'], ['inn', 'やどや'], ['save', 'セーブ'], ['buzz', 'ブブー'], ['enc', 'てきが出た']];
const ITEM_KINDS = [['heal', 'HPかいふく'], ['mp', 'MPかいふく'], ['revive', 'いきかえる'], ['warp', 'ワープ (とうろくした 場所へ)'], ['learn', 'わざを おぼえる'], ['weapon', 'ぶき'], ['armor', 'よろい'], ['key', 'だいじなもの'], ['cure', '状態異常を なおす'], ['acc', 'アクセサリー']];
const itemKinds = P => [...ITEM_KINDS.filter(k => !['weapon', 'armor', 'acc'].includes(k[0])), ...etypes(P).map(t => [t.id, t.name + ' (そうび)'])];
// 効果 (装備・パッシブスキル・キャラの 特殊効果で おなじ)
// 構えの せつめい (じどう): こうげき150% ぼうぎょ70% など
const stcDesc = o => [['s_atk', 'こうげき'], ['s_def', 'ぼうぎょ'], ['s_spd', 'すばやさ']].filter(([k]) => o[k] && o[k] !== 100).map(([k, n]) => `${n}${o[k]}%`).join(' ') || 'つよさは そのまま';
const TR_F = w => [
  { t: 'hdr', l: '📊 つよさ', when: w },
  { k: 'p_hp', t: 'num', l: 'さいだいHP + (マイナスも)', min: -9999, max: 9999, when: w }, { k: 'p_mp', t: 'num', l: 'さいだいMP +', min: -999, max: 999, when: w },
  { k: 'p_atk', t: 'num', l: 'こうげき +', min: -999, max: 999, when: w }, { k: 'p_def', t: 'num', l: 'ぼうぎょ +', min: -999, max: 999, when: w }, { k: 'p_spd', t: 'num', l: 'すばやさ +', min: -999, max: 999, when: w }, { k: 'p_mat', t: 'num', l: '魔力 +', min: -999, max: 999, when: w }, { k: 'p_mdf', t: 'num', l: '魔力防御 +', min: -999, max: 999, when: w },
  { t: 'hdr', l: '⚔ こうげき', when: w }, { k: 'crit', t: 'num', l: 'かいしんの 確率 + (%)', min: 0, max: 100, when: w }, { k: 'dbl', t: 'bool', l: 'ふつうの こうげきが 2かいに なる', when: w },
  { k: 'bareA', t: 'num', l: '🥊 素手 (ぶきなし) の とき こうげき + (%)', min: -90, max: 1000, when: w }, { k: 'bareC', t: 'num', l: '🥊 素手の とき かいしんの 確率 + (%)', min: 0, max: 100, when: w }, { k: 'bareDbl', t: 'bool', l: '🥊 素手の とき ふつうの こうげきが 2かいに なる', when: w },
  { k: 'elw', t: 'sel', l: 'ふつうの こうげきの 属性', opts: elOpts, when: w },
  { k: 'adds', t: 'adds', l: 'ふつうの こうげきの 追加効果 (状態・バフ・デバフ)', when: w },
  { k: 'cnt', t: 'num', l: 'はんげき (こうげきされたら やりかえす %)', min: 0, max: 100, when: w }, { k: 'cover', t: 'num', l: 'かばう (仲間への こうげきを うける %)', min: 0, max: 100, when: w },
  { k: 'slay', t: 'sel', l: 'とっこう (この 種族に つよい)', opts: raceOpts, when: w }, { k: 'slayM', t: 'num', l: 'とっこうの ダメージ (%) からで 200', min: 100, max: 1000, when: x => w(x) && x.slay },
  { k: 'ailA', t: 'sel', l: 'ふつうの こうげきで つける 状態異常', opts: ailOpts, when: w }, { k: 'ailAP', t: 'num', l: 'かかる 確率(%)', min: 1, max: 100, when: x => w(x) && x.ailA },
  { t: 'hdr', l: '🛡 まもり', when: w }, { k: 'guard', t: 'sel', l: 'ふせぐ 状態異常', opts: guardOpts, when: w },
  { k: 'elr', t: 'sel', l: 'つよくなる 属性 (ダメージ はんぶん)', opts: elOpts, when: w },
  { t: 'hdr', l: '💚 かいふく・その他', when: w }, { k: 'regen', t: 'num', l: 'まいターン HPが かいふく (さいだいHPの %)', min: 0, max: 100, when: w }, { k: 'mpr', t: 'num', l: 'まいターン MPが かいふく', min: 0, max: 999, when: w },
  { k: 'mpc', t: 'num', l: 'つかう MPが へる (%)', min: 0, max: 90, when: w },
  { k: 'expUp', t: 'num', l: 'もらえる けいけんち + (%)', min: 0, max: 999, when: w }, { k: 'goldUp', t: 'num', l: 'もらえる お金 + (%)', min: 0, max: 999, when: w },
];
const ACC_ST = [['', 'なし'], ['atk', 'こうげき'], ['def', 'ぼうぎょ'], ['spd', 'すばやさ'], ['mat', '魔力'], ['mdf', '魔力防御'], ['hp', 'さいだいHP'], ['mp', 'さいだいMP']];
const elOpts = () => [['', 'なし'], ...allEls(Editor.P).map(a => [a[0], a[1]])], ailOpts = () => [['', 'なし'], ...allAils(Editor.P).map(a => [a[0], a[1]])];
const guardOpts = () => [...ailOpts(), ['all', 'すべての 状態異常']], skillElOpts = () => [['', 'じどう (エフェクトで きまる)'], ['none', 'なし'], ...allEls(Editor.P).map(a => [a[0], a[1]])];
const raceOpts = () => [['', 'なし'], ...((Editor.P && Editor.P.races) || []).map(r => [r.id, r.name])], clsOpts = () => [['', 'なし'], ...((Editor.P && Editor.P.classes) || []).map(c => [c.id, c.name])];
const ACC_GUARD = [['', 'なし'], ...AILS.map(a => [a[0], a[1]]), ['all', 'すべての 状態異常']];
const EL_OPTS = [['', 'なし'], ...ELS.map(a => [a[0], a[1]])];
const SKILL_EL = [['', 'じどう (エフェクトで きまる)'], ['none', 'なし'], ...ELS.map(a => [a[0], a[1]])];
const AIL_OPTS = [['', 'なし'], ...AILS.map(a => [a[0], a[1]])];
const SKILL_FX = [['', 'じどう (名前と しゅるいで きまる)'], ...FXS.map(([k, n]) => ['x:' + k, n]), ['slash', 'ドット: きりつけ'], ['fire', 'ドット: ほのお'], ['ice', 'ドット: こおり'], ['thunder', 'ドット: いなずま'], ['burst', 'ドット: まほうの ひかり'], ['heal', 'ドット: かいふくの ひかり'], ['none', 'なし']];
const SKILL_KINDS = [['atk', 'てき1体にこうげき'], ['all', 'てき全体にこうげき'], ['heal', '仲間1人をかいふく'], ['healall', '仲間全員をかいふく'], ['cure', '仲間1人の 状態異常を なおす'], ['revive', '仲間1人を いきかえらせる'], ['mpheal', '仲間1人の MPを かいふく'], ['buff', '仲間1人の つよさを あげる'], ['buffall', '仲間全員の つよさを あげる'], ['debuff', 'てき1体の つよさを さげる'], ['debuffall', 'てき全体の つよさを さげる'], ['passive', 'パッシブ (おぼえているだけで ずっと 効く)'], ['trans', 'へんしん・かくせい (しばらく つよくなる)'], ['steal', 'てき1体から ぬすむ'], ['summon', 'モンスターを よびだす (しょうかん)']];
// 使える 場所 と 効果の はんい (からは しゅるいで きまる)
const WHERE_O = [['', 'おまかせ (しゅるいで きまる)'], ['both', '戦闘でも マップでも'], ['battle', '戦闘の ときだけ'], ['field', 'マップ (メニュー) の ときだけ']];
const SK_SCOPE_O = [['', 'おまかせ (しゅるいで きまる)'], ['one', '1人 (1体) を えらぶ'], ['all', '全体 (みんな)'], ['self', 'じぶんだけ'], ['rand', 'ランダムな 1体']], IT_SCOPE_O = [['', 'おまかせ (仲間1人)'], ['one', '仲間1人を えらぶ'], ['all', '仲間 全員']];
const SCOPE_K = ['atk', 'all', 'heal', 'healall', 'cure', 'revive', 'mpheal', 'buff', 'buffall', 'debuff', 'debuffall', 'steal'], IT_USE_K = ['heal', 'mp', 'revive', 'cure'];
const BUFF_ST = [['atk', 'こうげき'], ['def', 'ぼうぎょ'], ['spd', 'すばやさ'], ['mat', '魔力'], ['mdf', '魔力防御']], BUFF_N = [[1, '1だんかい (25%)'], [2, '2だんかい (50%)']];

/* ---------- 入力フォームの部品 ---------- */
// 編集の 項目を タブに わける: G = [[タブの 名前, [キー や '#見出し'], …]]。書いてない 項目は 1つ前の 項目と おなじ タブ (見出しは つぎの 項目と おなじ)
const TABS = (spec, G) => {
  const T = spec.map(f => G.findIndex(g => g[1].includes(f.t === 'hdr' ? '#' + f.l : f.k)));
  let last = 0; T.forEach((t, i) => { if (spec[i].t === 'hdr') { if (t >= 0) last = t; return; } if (t < 0) T[i] = last; else last = t; });
  for (let i = spec.length - 1, nx = G.length - 1; i >= 0; i--) { if (T[i] < 0) T[i] = nx; else nx = T[i]; }
  const out = []; G.forEach(([l], ti) => { out.push({ t: 'tab', l }); spec.forEach((f, i) => { if (T[i] === ti) out.push(f); }); }); return out;
};
const TABMEM = {}, TABSL = {};
const Form = (o, spec, P, onCh) => {
  const el = h('<div class="form"></div>');
  // タブ (TABS で つくった spec)
  const tabL = spec.filter(f => f.t === 'tab').map(f => f.l), tkey = tabL.join('|'); let ti = -1; spec.forEach(f => { if (f.t === 'tab') ti++; f._tab = ti; });
  const vis = f => (!f.when || f.when(o)) && f.t !== 'tab', tabHas = i => spec.some(f => f._tab === i && f.t !== 'hdr' && vis(f));
  const curT = () => { let c = TABMEM[tkey] | 0; if (!tabHas(c)) c = Math.max(0, tabL.findIndex((_, i) => tabHas(i))); return c; };
  const onT = f => !tabL.length || f._tab === curT();
  const tabBar = () => { const b = h(`<div class="ftabs">${tabL.map((l, i) => tabHas(i) ? `<button data-i="${i}" class="${i === curT() ? 'on' : ''}">${esc(l)}</button>` : '').join('')}</div>`); b.querySelectorAll('button').forEach(x => x.onclick = e => { e.preventDefault(); TABMEM[tkey] = +x.dataset.i; draw(); }); return b; };
  // 入力中に 見える 欄が かわったら、入力中の 欄は そのままで、ほかの 欄だけ 出し入れする (iPhone で キーボードが とじないように)
  let slots = [];
  const ph = () => { const d = document.createElement('div'); d.style.display = 'none'; return d; };
  const live = () => slots.forEach(sl => { const on = vis(sl.f) && onT(sl.f); if (on === sl.on) return; const n = on ? buildRow(sl.f) : ph(); sl.node.replaceWith(n); sl.node = n; sl.on = on; });
  const draw = () => {
    // タブを きりかえても、タブの よこの 位置と 画面の たての 位置を そのままに する
    const ot = $('.ftabs', el); if (ot) TABSL[tkey] = ot.scrollLeft;
    let sp = el.parentElement; while (sp && !(sp.scrollHeight > sp.clientHeight && /auto|scroll/.test(getComputedStyle(sp).overflowY))) sp = sp.parentElement;
    const sy = sp ? sp.scrollTop : 0;
    el.innerHTML = ''; if (tabL.length) el.append(tabBar()); slots = spec.map(f => { const on = vis(f) && onT(f), node = on ? buildRow(f) : ph(); el.append(node); return { f, on, node }; });
    if (sp) sp.scrollTop = sy;
    const nt = $('.ftabs', el); if (nt) { const sl = TABSL[tkey] || 0; nt.scrollLeft = sl; requestAnimationFrame(() => { nt.scrollLeft = sl; const on = $('button.on', nt); if (on) { const L = on.offsetLeft - nt.offsetLeft; if (L < nt.scrollLeft) nt.scrollLeft = L - 8; else if (L + on.offsetWidth > nt.scrollLeft + nt.clientWidth) nt.scrollLeft = L + on.offsetWidth - nt.clientWidth + 8; } }); }
  };
  const buildRow = f => {
    {
      const row = h(`<label class="frow ${f.wide ? 'wide' : ''}"><span class="fl">${esc(typeof f.l === 'function' ? f.l(o) : f.l)}</span></label>`), v = o[f.k];
      let inp;
      const sel = (opts, cur) => h(`<select class="inp">${opts.map(([a, b]) => `<option value="${esc(a)}" ${String(a) === String(cur == null ? '' : cur) ? 'selected' : ''}>${esc(b)}</option>`).join('')}</select>`);
      const set = (val, redraw) => { o[f.k] = val; onCh && onCh(f.k); if (redraw || spec.some(s => s.when)) draw(); };
      switch (f.t) {
        case 'text': inp = h(`<input class="inp" placeholder="${esc(f.ph || '')}">`); inp.value = v || ''; inp.oninput = () => { o[f.k] = inp.value; onCh && onCh(f.k); live(f.k); }; break;
        case 'area': { const ta = h(`<textarea class="inp" rows="${f.rows || 3}" placeholder="${esc(f.ph || '')}"></textarea>`); ta.value = v || ''; ta.oninput = () => { o[f.k] = ta.value; onCh && onCh(f.k); }; row.classList.add('wide');
          if (!f.ic) { inp = ta; break; }
          inp = h('<div class="areaw"></div>'); inp.append(ta); const ib = h('<button class="btn sm icins">🖼 アイコンを 入れる</button>'); inp.append(ib);
          ib.onclick = async e => { e.preventDefault(); const pos = ta.selectionStart ?? ta.value.length, end = ta.selectionEnd ?? pos; const k = await pickIcon(P, null); if (!k) return; const tok = `{アイコン:${k}}`; ta.value = ta.value.slice(0, pos) + tok + ta.value.slice(end); o[f.k] = ta.value; onCh && onCh(f.k); ta.focus(); ta.selectionStart = ta.selectionEnd = pos + tok.length; };
          break; }
        case 'num': inp = h(`<input class="inp num" type="number" inputmode="numeric" min="${f.min != null ? f.min : ''}" max="${f.max != null ? f.max : ''}">`); inp.value = v == null ? '' : v; inp.oninput = () => { let n = parseInt(inp.value, 10); if (isNaN(n) && f.blank) { delete o[f.k]; onCh && onCh(f.k); live(f.k); return; } if (isNaN(n)) n = 0; if (f.min != null) n = Math.max(f.min, n); if (f.max != null) n = Math.min(f.max, n); o[f.k] = n; onCh && onCh(f.k); live(f.k); }; break;
        case 'sel': inp = sel(typeof f.opts === 'function' ? f.opts() : f.opts, v); inp.onchange = () => { const r = inp.value; set(f.numv && r !== '' ? +r : r); }; break;
        case 'bbgsel': { // 背景: 見本の 絵を おして えらぶ
          row.classList.add('wide'); const op = typeof f.opts === 'function' ? f.opts() : f.opts; inp = h(`<button class="pkbtn"><canvas width="160" height="90"></canvas><span class="pkn"></span><i>かえる ›</i></button>`);
          const upd = () => { bbgThumb($('canvas', inp), o[f.k] || '', P); $('.pkn', inp).textContent = bgmName(op, o[f.k] || '').replace(/^🖼 /, ''); }; upd();
          inp.onclick = async e => { e.preventDefault(); const r = await pickBbg(P, op, o[f.k] || ''); if (r == null) return; set(r); upd(); }; break; }
        case 'bgmsel': { // BGM: ▶ で きいて えらぶ
          row.classList.add('wide'); const op = typeof f.opts === 'function' ? f.opts() : f.opts; inp = h(`<div class="pkrow"><button class="pkplay" aria-label="きく">▶</button><button class="pkbtn pkb2"><span class="pkn"></span><i>かえる ›</i></button></div>`);
          const pb = $('.pkplay', inp), upd = () => { $('.pkn', inp).textContent = '🎵 ' + bgmName(op, o[f.k] || ''); const k = o[f.k] || f.def; pb.disabled = !k || k === 'none'; pb.textContent = k && AU.cur() === k ? '⏹' : '▶'; }; upd();
          pb.onclick = e => { e.preventDefault(); AU.unlock(); const k = o[f.k] || f.def; if (!k || k === 'none') return; if (AU.cur() === k) AU.stop(); else AU.bgm(k); upd(); };
          $('.pkb2', inp).onclick = async e => { e.preventDefault(); const r = await pickBgm(op, o[f.k] || '', f.def); if (r == null) return; set(r); upd(); }; break; }
        case 'fxsel': { // エフェクト: 見本が うごく。おすと 音つきで もう いちど。「かえる」で 見ながら えらぶ
          row.classList.add('wide'); const op = typeof f.opts === 'function' ? f.opts() : f.opts, atk = !!f.atk;
          inp = h(`<div class="fxrow"><canvas width="168" height="168" class="fxprev" title="おすと 音つきで もう いちど"></canvas><button class="pkbtn pkb2"><span class="pkn"></span><i>かえる ›</i></button></div>`);
          const cv = $('canvas', inp), cx = cv.getContext('2d'); let t0 = performance.now();
          const cur = () => o[f.k] || '', ek = () => (cur() === '' && atk ? 'slash' : cur()), upd = () => { $('.pkn', inp).textContent = bgmName(op, cur()) || cur(); }; upd();
          cv.onclick = e => { e.preventDefault(); t0 = performance.now(); fxPlaySE(cur(), atk); };
          $('.pkb2', inp).onclick = async e => { e.preventDefault(); const r = await pickFx(op, cur(), atk); if (r == null) return; set(r); upd(); t0 = performance.now(); fxPlaySE(r, atk); };
          const loop = () => { if (!cv.isConnected && performance.now() - t0 > 500) return; const k = ek(); fxPrevDraw(cx, k, (performance.now() - t0) % (fxPrevLen(k) + 300), 168); requestAnimationFrame(loop); };
          requestAnimationFrame(loop); break;
        }
        case 'formula': { row.classList.add('wide'); inp = h('<div class="fml"></div>'); const t = h('<input class="inp" autocapitalize="off" autocorrect="off" autocomplete="off" spellcheck="false">'); t.value = v || ''; t.placeholder = 'れい: a.atk * 4 - b.def * 2'; t.dataset.fk = f.k;
          const pv = h('<p class="note"></p>'), A0 = { atk: 30, def: 15, spd: 10, hp: 80, mhp: 100, mp: 20, mmp: 30, lv: 10 }, B0 = { atk: 20, def: 12, spd: 8, hp: 60, mhp: 60, mp: 0, mmp: 0, lv: 8 };
          const upd = () => { const s = t.value.trim(); if (!s) { pv.textContent = 'からっぽ = いつもの 計算'; pv.style.color = ''; return; } const r = calcF(s, A0, B0, {}); pv.textContent = isNaN(r) ? '⚠️ しきが まちがっています (いつもの 計算に なります)' : `ためし: こうげき30 の 人 → ぼうぎょ12 の あいて = ${Math.round(r)}`; pv.style.color = isNaN(r) ? '#ff8a8a' : ''; };
          t.oninput = () => { o[f.k] = t.value; onCh && onCh(f.k); upd(); live(f.k); }; upd();
          const hp = h(`<details class="fmlh"><summary>つかえる ことば・れい</summary><p>a = つかう人、b = あいて (かいふくは なかま)<br>.atk こうげき　.def ぼうぎょ　.spd すばやさ<br>.mat 魔力　.mdf 魔力防御<br>.hp いまのHP　.mhp さいだいHP　.mp いまのMP　.mmp さいだいMP　.lv レベル<br>v[1] = 変数1 の 数<br>+ - * / % ( )　min(x,y) max(x,y) rand(x,y) abs() floor() round()</p><p>れい<br>a.atk * 4 - b.def * 2　(つよい こうげき)<br>a.atk * 2 + a.lv * 3　(ぼうぎょ むし)<br>(a.mhp - a.hp) / 2 + 10　(HPが へるほど つよい)<br>rand(30, 60)　(30〜60 の どれか)<br>b.hp / 2　(のこりHPの はんぶん)</p></details>`);
          inp.append(t, pv, hp); break; }
        case 'slots': { row.classList.add('wide'); const L = Array.isArray(v) && v.length ? v : (o[f.k] = clone(slotsOf(P))); inp = h('<div class="swc"></div>'); const ET = etypes(P).map(t => [t.id, t.name]);
          L.forEach((q, i) => { const r = h('<div class="swcr"></div>'), n = h('<input class="inp" placeholder="欄の 名前">'), s2 = sel(ET, q.t), up = h('<button class="btn sm">↑</button>'), x = h('<button class="btn sm danger">✕</button>');
            n.value = q.n || ''; n.oninput = () => { q.n = n.value; onCh && onCh(f.k); }; s2.onchange = () => { const old = (ET.find(e => e[0] === q.t) || [])[1]; q.t = s2.value; if (!q.n || q.n === old) q.n = (ET.find(e => e[0] === q.t) || [])[1]; set(L, 1); };
            up.onclick = e => { e.preventDefault(); if (i) { L.splice(i - 1, 0, L.splice(i, 1)[0]); set(L, 1); } }; x.onclick = e => { e.preventDefault(); if (L.length < 2) return toast('1つは のこしてね'); L.splice(i, 1); set(L, 1); };
            r.append(n, s2, up, x); inp.append(r); });
          const ad = h('<button class="btn sm">＋ 欄を ふやす</button>'); ad.onclick = e => { e.preventDefault(); if (L.length >= 8) return toast('8こ までです'); const t = ET[ET.length - 1]; L.push({ n: t[1], t: t[0] }); set(L, 1); }; inp.append(ad, h('<p class="note">しゅるいの おなじ 欄を ふやすと 2こ そうびできます (れい: アクセサリー × 2)</p>')); break; }
        case 'itemn': { row.classList.add('wide'); const L = Array.isArray(v) ? v : (o[f.k] = []); inp = h('<div class="swc"></div>'); const IO = P.items.map(i => [i.id, i.name]);
          L.forEach((q, i) => { const r = h('<div class="swcr"></div>'), s1 = sel(IO, q.id), n = h('<input class="inp" type="number" min="1" style="flex:0 0 64px;width:64px;min-width:0">'), x = h('<button class="btn sm danger">✕</button>');
            n.value = q.n || f.def || 1; s1.onchange = () => { q.id = s1.value; onCh && onCh(f.k); }; n.oninput = () => { q.n = Math.max(1, Math.min(f.max || 999, +n.value || 1)); onCh && onCh(f.k); };
            x.onclick = e => { e.preventDefault(); L.splice(i, 1); set(L, 1); }; r.append(s1, n, h(`<span class="note">${f.unit || 'こ'}</span>`), x); inp.append(r); });
          const ad = h(`<button class="btn sm">＋ ${f.add || 'ふやす'}</button>`); ad.onclick = e => { e.preventDefault(); if (!IO.length) return; if (L.length >= 10) return toast('10こ までです'); L.push({ id: IO[0][0], n: f.def || 1 }); set(L, 1); }; inp.append(ad); break; }
        case 'eacts': { row.classList.add('wide'); const L = Array.isArray(v) ? v : (o[f.k] = []); inp = h('<div class="swc"></div>'); const SO = [['atk', 'ふつうの こうげき'], ...P.skills.filter(s => s.kind !== 'passive' && s.kind !== 'steal').map(s => [s.id, s.name])];
          L.forEach((q, i) => { const r = h('<div class="swcr" style="flex-wrap:wrap"></div>'), c1 = sel(EACT_C, q.c || 'always'), n = h('<input class="inp" type="number" min="0" style="flex:0 0 56px;width:56px;min-width:0">'), s1 = sel(SO, q.s || 'atk'), pc = h('<input class="inp" type="number" min="1" max="100" style="flex:0 0 56px;width:56px;min-width:0">'), x = h('<button class="btn sm danger">✕</button>');
            n.value = q.v || ''; n.placeholder = '数'; pc.value = q.p || 100; n.style.display = ['hp', 'every', 'turn'].includes(q.c) ? '' : 'none';
            c1.onchange = () => { q.c = c1.value; set(L, 1); }; n.oninput = () => { q.v = +n.value || 0; onCh && onCh(f.k); }; s1.onchange = () => { q.s = s1.value; onCh && onCh(f.k); }; pc.oninput = () => { q.p = Math.max(1, Math.min(100, +pc.value || 100)); onCh && onCh(f.k); };
            x.onclick = e => { e.preventDefault(); L.splice(i, 1); set(L, 1); }; r.append(c1, n, h('<span class="note">→</span>'), s1, pc, h('<span class="note">%</span>'), x); inp.append(r); });
          const ad = h('<button class="btn sm">＋ 行動を ふやす</button>'); ad.onclick = e => { e.preventDefault(); if (L.length >= 10) return toast('10こ までです'); L.push({ c: 'hp', v: 50, s: 'atk', p: 100 }); set(L, 1); };
          inp.append(ad, h('<p class="note">上から じゅんに しらべて、あてはまった 行動を します (%は その 行動を する かくりつ)。なにも あてはまらないと いつもどおり</p>')); break; }
        case 'egroups': { // 敵の グループ: [{ en: [id], w: 1-5 }]
          row.classList.add('wide'); const a = Array.isArray(v) ? v : (o[f.k] = []); inp = h('<div class="egs"></div>'); const tot = a.reduce((t, g) => t + ((g.en || []).length ? g.w || 3 : 0), 0);
          a.forEach((g, i) => { g.en = g.en || []; const r = h(`<div class="egrow"><div class="chips"></div><div class="egw"><select class="inp"></select><small>${g.en.length && tot ? Math.round((g.w || 3) / tot * 100) + '%' : ''}</small><button class="ib" title="けす">✕</button></div></div>`), cp = $('.chips', r);
            g.en.forEach((id, j) => { const e = P.enemies.find(e => e.id === id), ch = h('<span class="chip"></span>'), b = h('<b> ✕</b>'); ch.textContent = e ? e.name : '?'; b.onclick = ev => { ev.preventDefault(); g.en.splice(j, 1); set(a, 1); }; ch.append(b); cp.append(ch); });
            if (g.en.length < 4) { const s0 = sel([['', '＋ 敵'], ...P.enemies.map(e => [e.id, e.name])], ''); s0.classList.add('add'); s0.onchange = () => { if (s0.value) { g.en.push(s0.value); set(a, 1); } }; cp.append(s0); }
            const ws = $('.egw select', r); [[1, '★ めったに 出ない'], [2, '★★ すこし'], [3, '★★★ ふつう'], [4, '★★★★ よく'], [5, '★★★★★ とても よく']].forEach(([k, l]) => ws.append(new Option('出やすさ ' + l, k))); ws.value = g.w || 3; ws.onchange = () => { g.w = +ws.value; set(a, 1); };
            $('.ib', r).onclick = e => { e.preventDefault(); a.splice(i, 1); set(a, 1); }; inp.append(r); });
          if (a.length < 8) { const b = h('<button class="btn sm">＋ グループを ふやす</button>'); b.onclick = e => { e.preventDefault(); a.push({ en: [], w: 3 }); set(a, 1); }; inp.append(b); }
          if (a.length) inp.append(h('<p class="note">グループが あるときは「出てくる敵」の かわりに、グループの 組みあわせで 出ます。</p>'));
          break; }
        case 'eareas': { // 敵の エリア: [{ name, x, y, w, h, rate, list, groups, sw, nsw }]
          row.classList.add('wide'); const a = Array.isArray(v) ? v : (o[f.k] = []); inp = h('<div class="eas"></div>');
          a.forEach((ar, i) => { const card = h(`<div class="eacard"><div class="eahd"><b>📍 ${esc(ar.name || 'エリア' + (i + 1))}</b><span class="note">${ar.w > 0 && ar.h > 0 ? `(${ar.x}, ${ar.y}) から よこ${ar.w} × たて${ar.h}` : '⚠ まだ 場所が ありません'}</span><button class="btn sm pri" data-pick>📍 マップで えらぶ</button><button class="ib" data-del title="けす">✕</button></div></div>`);
            $('[data-pick]', card).onclick = e => { e.preventDefault(); f.pick && f.pick(i); };
            $('[data-del]', card).onclick = e => { e.preventDefault(); a.splice(i, 1); set(a, 1); };
            card.append(Form(ar, ENC_AREA_F, P, k => { if (k === 'name' || k === 'rate') set(a, 1); })); inp.append(card); });
          if (a.length < 12) { const b = h('<button class="btn sm">＋ エリアを ふやす</button>'); b.onclick = e => { e.preventDefault(); a.push({ name: 'エリア' + (a.length + 1), x: 0, y: 0, w: 0, h: 0, rate: 2, list: [], groups: [] }); set(a, 1); if (f.pick) f.pick(a.length - 1); }; inp.append(b); }
          break; }
        case 'bcmd': { // 戦闘コマンド: [{ c, n, s, ss }]
          row.classList.add('wide'); const L = Array.isArray(v) ? v : (o[f.k] = []); inp = h('<div class="swc"></div>'); const SO = P.skills.filter(s => s.kind !== 'passive').map(s => [s.id, s.name]);
          if (!L.length) inp.append(h('<p class="note">いまは いつもの コマンド (たたかう・わざ・どうぐ・ぼうぎょ・にげる・かまえ) です。「じぶんで きめる」で かえられます。</p>'));
          L.forEach((q, i) => {
            const r = h('<div class="swcr" style="flex-wrap:wrap"></div>'), c1 = sel(BCMD_C, q.c); c1.style.flex = '0 0 132px'; const nm = h('<input class="inp" style="flex:1 1 90px;min-width:70px">'), up = h('<button class="btn sm">▲</button>'), x = h('<button class="btn sm danger">✕</button>');
            nm.value = q.n || ''; nm.placeholder = q.c === 'sk' ? (P.skills.find(z => z.id === q.s) || {}).name || '名前' : q.c === 'sg' ? 'れい: まほう' : CMDN.find(z => z[0] === q.c) ? (P.cmdN || {})[q.c] || CMDN.find(z => z[0] === q.c)[1] : '名前';
            c1.onchange = () => { q.c = c1.value; if (q.c === 'sk' && !q.s && SO.length) q.s = SO[0][0]; if (q.c === 'sg' && !q.ss) q.ss = []; set(L, 1); }; nm.oninput = () => { q.n = nm.value; onCh && onCh(f.k); };
            up.onclick = e => { e.preventDefault(); if (i) { L.splice(i - 1, 0, L.splice(i, 1)[0]); set(L, 1); } }; x.onclick = e => { e.preventDefault(); L.splice(i, 1); set(L, 1); };
            r.append(c1, nm);
            if (q.c === 'sk') { const s1 = sel(SO, q.s); s1.onchange = () => { q.s = s1.value; set(L, 1); }; r.append(s1); }
            r.append(up, x); inp.append(r);
            if (q.c === 'sg') { const bx = h('<div class="checks" style="margin:-2px 0 8px 12px"></div>'); SO.forEach(([id, n]) => { const c = h(`<label class="chk"><input type="checkbox" ${(q.ss || []).includes(id) ? 'checked' : ''}><span></span></label>`); $('span', c).textContent = n; $('input', c).onchange = e => { q.ss = (q.ss || []).filter(z => z !== id); if (e.target.checked) q.ss.push(id); onCh && onCh(f.k); }; bx.append(c); }); if (!SO.length) bx.append(h('<p class="note">わざが まだ ありません</p>')); inp.append(bx); }
          });
          const ad = h(`<button class="btn sm">${L.length ? '＋ コマンドを ふやす' : '✏️ じぶんで きめる'}</button>`); ad.onclick = e => { e.preventDefault(); if (!L.length) L.push(...BCMD_DEF.map(c => ({ c }))); else if (L.length >= 10) return toast('10こ までです'); else L.push({ c: 'sk', s: SO.length ? SO[0][0] : '' }); set(L, 1); };
          inp.append(ad); if (L.length) { const rs = h('<button class="btn sm">↩ いつもに もどす</button>'); rs.onclick = e => { e.preventDefault(); L.length = 0; set(L, 1); }; inp.append(rs); }
          inp.append(h('<p class="note">・ひとつの わざ: その わざを そのまま コマンドに (れい: ぬすむ・いのる)<br>・わざの グループ: えらんだ わざだけを まとめて 出す (れい: まほう / とくぎ)。ここで つかった わざは「わざ」コマンドには 出ません<br>・名前が からなら いつもの 名前。おぼえて いない わざの コマンドは 出ません<br>・キャラの 設定 → 職業の 設定 → いつもの じゅんに つかいます</p>')); break; }
        case 'adds': { row.classList.add('wide'); const L = Array.isArray(v) ? v : (o[f.k] = []); inp = h('<div class="swc"></div>'); const AO = allAils(P).map(a => [a[0], (a[3] && a[3].good ? '⬆ ' : '') + a[1]]);
          if (!AO.length) { inp.append(h('<p class="note">「データ」→「状態」で 状態を つくると えらべます</p>')); break; }
          L.forEach((q, i) => { const r = h('<div class="swcr"></div>'), s1 = sel(AO, q.k), pc = h('<input class="inp" type="number" min="1" max="100" style="flex:0 0 58px;width:58px;min-width:0">'), s2 = sel([['foe', 'あいてに'], ['me', 'じぶんに']], q.to || 'foe'), x = h('<button class="btn sm danger">✕</button>');
            pc.value = q.p || 100; s1.onchange = () => { q.k = s1.value; onCh && onCh(f.k); }; pc.oninput = () => { q.p = Math.max(1, Math.min(100, +pc.value || 100)); onCh && onCh(f.k); }; s2.onchange = () => { q.to = s2.value; onCh && onCh(f.k); };
            x.onclick = e => { e.preventDefault(); L.splice(i, 1); set(L, 1); }; r.append(s1, pc, h('<span class="note">%</span>'), s2, x); inp.append(r); });
          const ad = h('<button class="btn sm">＋ 効果を ふやす</button>'); ad.onclick = e => { e.preventDefault(); if (L.length >= 8) return toast('8こ までです'); L.push({ k: AO[0][0], p: 100, to: 'foe' }); set(L, 1); };
          inp.append(ad, h('<p class="note">どく・ねむり や 自分で つくった 状態 (バフ・デバフ) を いくつでも。「じぶんに」で つかった 人に かかります</p>')); break; }
        case 'bool': { row.classList.add('chk'); const cb = h(`<input type="checkbox" ${v ? 'checked' : ''}>`); cb.onchange = () => set(cb.checked); row.prepend(cb); inp = null; break; }
        case 'color': inp = h(`<input type="color" class="col" value="${esc(v || '#4ab0e0')}">`); inp.oninput = () => set(inp.value); break;
        case 'item': inp = sel([['', '(えらぶ)'], ...P.items.map(i => [i.id, i.name])], v); inp.onchange = () => set(inp.value); break;
        case 'actor': inp = sel([['', '(えらぶ)'], ...P.actors.map(i => [i.id, i.name])], v); inp.onchange = () => set(inp.value); break;
        case 'member': inp = h(`<select class="inp"><optgroup label="なかま (キャラ)">${P.actors.map(i => `<option value="${esc(i.id)}" ${i.id === v ? 'selected' : ''}>${esc(i.name)}</option>`).join('')}</optgroup><optgroup label="モンスター (敵)">${P.enemies.map(e => `<option value="@${esc(e.id)}" ${'@' + e.id === v ? 'selected' : ''}>${esc(e.jn || e.name)}</option>`).join('')}</optgroup></select>`); inp.onchange = () => set(inp.value); break;
        case 'skill': inp = sel([['', '(えらぶ)'], ...P.skills.map(i => [i.id, i.name])], v); inp.onchange = () => set(inp.value); break;
        case 'var': { const s0 = sel(varOpts(P, f.none || '(えらぶ)'), v || ''); s0.dataset.fk = f.k; s0.onchange = async () => { if (s0.value === 'new') { const n = await newVar(P); set(n || v || 0, 1); return; } set(s0.value ? +s0.value : 0); }; inp = h('<div class="swcr"></div>'); inp.append(s0, svBtn(P, 'var', () => o[f.k], () => set(o[f.k], 1))); break; }
        case 'varconds': { row.classList.add('wide'); const L = Array.isArray(v) ? v : (o[f.k] = []); inp = h('<div class="swc"></div>');
          L.forEach((q, i) => { const r = h('<div class="vrcr"></div>'), s1 = sel(varOpts(P, '(えらぶ)'), q.n || ''), s2 = sel(VCMP, q.cmp || 'ge'), s3 = sel([['', '数'], ...varOpts(P).slice(1, -1).map(([a, b]) => [a, '変数 ' + b])], q.ref || ''), x = h('<button class="btn sm danger">✕</button>');
            const num = h(`<input class="inp num" type="number" inputmode="numeric" value="${q.val | 0}">`); num.style.display = q.ref ? 'none' : '';
            s1.onchange = async () => { if (s1.value === 'new') { const n = await newVar(P); if (n) q.n = n; set(L, 1); return; } q.n = s1.value ? +s1.value : 0; set(L); };
            s2.onchange = () => { q.cmp = s2.value; set(L); }; s3.onchange = () => { q.ref = s3.value ? +s3.value : 0; set(L, 1); }; num.oninput = () => { q.val = parseInt(num.value, 10) || 0; onCh && onCh(f.k); };
            x.onclick = e => { e.preventDefault(); L.splice(i, 1); set(L, 1); };
            const top = h('<div class="swcr"></div>'); top.append(s1, svBtn(P, 'var', () => q.n, () => set(L, 1)), x); const bot = h('<div class="swcr"></div>'); bot.append(s2, s3, num); r.append(top, bot); inp.append(r); });
          const ad = h('<button class="btn sm">＋ 変数の 条件を ふやす</button>'); ad.onclick = e => { e.preventDefault(); L.push({ n: 0, cmp: 'ge', val: 0 }); set(L, 1); };
          const nw = h('<button class="btn sm">＋ あたらしい 変数を つくって 条件に する</button>'); nw.onclick = async e => { e.preventDefault(); const n = await newVar(P); if (n) { L.push({ n, cmp: 'ge', val: 0 }); set(L, 1); } };
          const bb = h('<div class="swcb"></div>'); bb.append(ad, nw); inp.append(bb); break; }
        case 'pic': { inp = h(`<button class="btn picb">${v && P.images[v] ? `<img src="${P.images[v]}" alt="">` : '🖼'} <span>${v ? '画像を かえる' : '画像を えらぶ'}</span></button>`); inp.onclick = async e => { e.preventDefault(); const fl = await pickFile('image/*'); if (!fl) return; try { const im = await readImg(fl), w0 = im.naturalWidth || im.width, h0 = im.naturalHeight || im.height, k = Math.min(1, 480 / Math.max(w0, h0)), c = mkc(Math.round(w0 * k), Math.round(h0 * k)); c.getContext('2d').drawImage(im, 0, 0, c.width, c.height); const id = 'p' + uid(); P.images[id] = c.toDataURL('image/jpeg', 0.85); await loadImgs(P); set(id, 1); } catch { toast('画像を よめませんでした'); } }; break; }
        case 'route': { row.classList.add('wide'); const a = Array.isArray(v) ? v : (o[f.k] = []); inp = h(`<div class="rte"><div class="rlist"></div><div class="rbtns">${Object.entries(RSTEP).map(([k, [ic, n]]) => `<button data-s="${k}"><b>${ic}</b><small>${n}</small></button>`).join('')}</div><div class="row2"><button class="btn sm" data-o="back">↩ 1つ もどす</button><button class="btn sm" data-o="clr">ぜんぶ けす</button></div></div>`);
          const show = () => { const L = inp.querySelector('.rlist'); L.innerHTML = a.length ? a.map(s => `<span>${(RSTEP[s] || ['?'])[0]}</span>`).join('') : '<small class="note">下の ボタンで うごきを 追加</small>'; };
          inp.querySelectorAll('[data-s]').forEach(b => b.onclick = e => { e.preventDefault(); a.push(b.dataset.s); show(); onCh && onCh(f.k); });
          inp.querySelector('[data-o=back]').onclick = e => { e.preventDefault(); a.pop(); show(); };
          inp.querySelector('[data-o=clr]').onclick = e => { e.preventDefault(); a.length = 0; show(); };
          show(); break; }
        case 'sw': { const s0 = sel(swOpts(P, f.none), v || ''); s0.dataset.fk = f.k; s0.onchange = async () => { if (s0.value === 'new') { const n = await newSwitch(P); set(n || v || 0, 1); return; } set(s0.value ? +s0.value : 0); }; inp = h('<div class="swcr"></div>'); inp.append(s0, svBtn(P, 'sw', () => o[f.k], () => set(o[f.k], 1))); break; }
        case 'swconds': { row.classList.add('wide'); const L = Array.isArray(v) ? v : (o[f.k] = []); inp = h('<div class="swc"></div>');
          L.forEach((q, i) => { const r = h(`<div class="swcr"></div>`), s1 = sel(swOpts(P, '(えらぶ)'), q.n || ''), s2 = sel([['1', 'が ON'], ['0', 'が OFF']], q.on === false ? '0' : '1'), x = h('<button class="btn sm danger">✕</button>');
            s1.onchange = async () => { if (s1.value === 'new') { const n = await newSwitch(P); if (n) q.n = n; set(L, 1); return; } q.n = s1.value ? +s1.value : 0; set(L); }; s2.onchange = () => { q.on = s2.value === '1'; set(L); }; x.onclick = e => { e.preventDefault(); L.splice(i, 1); set(L, 1); };
            r.append(s1, s2, svBtn(P, 'sw', () => q.n, () => set(L, 1)), x); inp.append(r); });
          const ad = h('<button class="btn sm">＋ スイッチの 条件を ふやす</button>'); ad.onclick = e => { e.preventDefault(); L.push({ n: 0, on: true }); set(L, 1); };
          const nw = h('<button class="btn sm">＋ あたらしい スイッチを つくって 条件に する</button>'); nw.onclick = async e => { e.preventDefault(); const n = await newSwitch(P); if (n) { L.push({ n, on: true }); set(L, 1); } };
          const bb = h('<div class="swcb"></div>'); bb.append(ad, nw); inp.append(bb, h('<p class="note">✏️ で スイッチの 名前を その場で かえられます</p>')); break; }
        case 'enemies': { row.classList.add('wide'); const a = Array.isArray(v) ? v : (o[f.k] = []); inp = h(`<div class="chips"></div>`); a.forEach((id, i) => { const e = P.enemies.find(e => e.id === id); const ch = h(`<span class="chip">${esc(e ? e.name : '?')} <b>✕</b></span>`); $('b', ch).onclick = ev => { ev.preventDefault(); a.splice(i, 1); set(a, 1); }; inp.append(ch); }); if (a.length < (f.max || 6)) { const s = sel([['', '＋ 追加'], ...P.enemies.map(e => [e.id, e.name])], ''); s.classList.add('add'); s.onchange = () => { if (s.value) { a.push(s.value); set(a, 1); } }; inp.append(s); } break; }
        case 'itemsM': { row.classList.add('wide'); const a = Array.isArray(v) ? v : (o[f.k] = []); inp = h(`<div class="checks"></div>`); P.items.filter(i => i.kind !== 'key').forEach(it => { const c = h(`<label class="ck"><input type="checkbox" ${a.includes(it.id) ? 'checked' : ''}> ${esc(it.name)} <small>${it.price}G</small></label>`); $('input', c).onchange = e => { const i = a.indexOf(it.id); if (e.target.checked && i < 0) a.push(it.id); if (!e.target.checked && i >= 0) a.splice(i, 1); onCh && onCh(f.k); }; inp.append(c); }); break; }
        case 'checks': { row.classList.add('wide'); const O = typeof f.opts === 'function' ? f.opts() : f.opts, a = Array.isArray(v) ? v : (o[f.k] = []); inp = h(`<div class="checks"></div>`); if (!O.length) inp.append(h(`<p class="note">${esc(f.empty || 'まだ ありません')}</p>`));
          O.forEach(([id, nm]) => { const c = h(`<label class="ck"><input type="checkbox" ${a.includes(id) ? 'checked' : ''}> ${esc(nm)}</label>`); $('input', c).onchange = e => { const i = a.indexOf(id); if (e.target.checked && i < 0) a.push(id); if (!e.target.checked && i >= 0) a.splice(i, 1); onCh && onCh(f.k); }; inp.append(c); }); break; }
        case 'skillsM': { row.classList.add('wide'); const a = Array.isArray(v) ? v : (o[f.k] = []); inp = h(`<div class="checks"></div>`); P.skills.forEach(sk => { const c = h(`<label class="ck"><input type="checkbox" ${a.includes(sk.id) ? 'checked' : ''}> ${esc(sk.name)}</label>`); $('input', c).onchange = e => { const i = a.indexOf(sk.id); if (e.target.checked && i < 0) a.push(sk.id); if (!e.target.checked && i >= 0) a.splice(i, 1); onCh && onCh(f.k); }; inp.append(c); }); break; }
        case 'skillLv': { row.classList.add('wide'); const a = Array.isArray(v) ? v : (o[f.k] = []); inp = h(`<div class="skl"></div>`); a.forEach((x, i) => { const r = h(`<div class="sklr"></div>`), s = sel(P.skills.map(s => [s.id, s.name]), x.s), n = h(`<input class="inp num" type="number" min="1" max="99" value="${x.lv}">`), d = h(`<button class="btn sm ic">✕</button>`); s.onchange = () => { x.s = s.value; onCh && onCh(f.k); }; n.oninput = () => { x.lv = Math.max(1, +n.value || 1); onCh && onCh(f.k); }; d.onclick = e => { e.preventDefault(); a.splice(i, 1); set(a, 1); }; r.append(s, h('<span>レベル</span>'), n, h('<span>で</span>'), d); inp.append(r); }); const add = h(`<button class="btn sm">＋ おぼえる わざ</button>`); add.onclick = e => { e.preventDefault(); if (P.skills[0]) { a.push({ s: P.skills[0].id, lv: 1 }); set(a, 1); } }; inp.append(add); break; }
        case 'opts': { row.classList.add('wide'); const a = Array.isArray(v) ? v : (o[f.k] = ['はい', 'いいえ']); inp = h(`<div class="optl"></div>`); a.forEach((x, i) => { const r = h(`<div class="sklr"><input class="inp" value="${esc(x)}"></div>`); $('input', r).oninput = e => { a[i] = e.target.value; onCh && onCh(f.k); }; if (a.length > 2) { const d = h(`<button class="btn sm ic">✕</button>`); d.onclick = e => { e.preventDefault(); a.splice(i, 1); if (o.br) o.br.splice(i, 1); set(a, 1); }; r.append(d); } inp.append(r); }); if (a.length < 4) { const add = h(`<button class="btn sm">＋ せんたくし</button>`); add.onclick = e => { e.preventDefault(); a.push('?'); if (o.br) o.br.push([]); set(a, 1); }; inp.append(add); } break; }
        case 'pos': { row.classList.add('wide'); const m = P.maps.find(m => m.id === o.map); inp = h(`<button class="btn posb">📍 ${esc(m ? m.name : '(えらんでね)')} ${m ? `(${o.x}, ${o.y})` : ''}</button>`); inp.onclick = async e => { e.preventDefault(); const r = await pickPos(P, o.map, o.x, o.y); if (r) { o.map = r.map; o.x = r.x; o.y = r.y; onCh && onCh('pos'); draw(); } }; break; }
        case 'msgFace': { row.classList.add('wide'); const a = !v && o.name && P.actors.find(x => x.name === o.name || (o.name.includes('{主人公}') && x.id === P.party[0])); const key = v === '-' ? '' : v || (a && faceKey(a)) || ''; inp = h(`<button class="btn faceb sm"><span class="fbox s"></span><span class="ftx"><b>${v === '-' ? '顔なし' : v ? 'えらんだ顔' : key ? 'じどう (' + esc(a.name) + 'の顔)' : 'じどう'}</b><small>${v ? 'タップで かえる' : '仲間の名前か イラストのキャラなら 顔が 出ます'}</small></span></button>`); const fb = $('.fbox', inp); if (key) fb.append(h(`<img src="${faceSrc(key, P, o.ex | 0)}" alt="">`)); else fb.append(h('<span class="fnone">なし</span>')); inp.onclick = async e => { e.preventDefault(); const r = await pickFace(P, v === '-' ? '' : v, true); if (r != null) { if (pickFace.ex != null) o.ex = pickFace.ex; set(r, 1); } }; break; }
        case 'msgEx': { row.classList.add('wide'); const a = !o.face && o.name && P.actors.find(x => x.name === o.name || (o.name.includes('{主人公}') && x.id === P.party[0])); const fk = fbase(o.face === '-' ? '' : o.face || (a && faceKey(a)) || ''); const cur = v | 0;
          if (hasEx(fk)) { inp = h('<div class="exg"></div>'); EXN.forEach((n, i) => { if (!exHas(fk.slice(3), i)) return; const b = h(`<button class="exb ${cur === i ? 'on' : ''}"><img src="${faceSrc(fk, P, i)}" alt=""><small>${n}</small></button>`); b.onclick = e => { e.preventDefault(); set(i, 1); }; inp.append(b); }); }
          else { inp = sel(EXN.map((n, i) => [i, n]), cur); inp.onchange = () => set(+inp.value); row.append(h('<small class="note">表情の絵が ある顔だけ かわります</small>')); }
          break; }
        case 'grow': { row.classList.add('wide'); const g = o.g && typeof o.g === 'object' ? o.g : (o.g = {}); let vk = 'hp', lv = 20, gY = null, gTop = 1, drag = -1;
          inp = h(`<div class="grw">
            <div class="gsub">成長タイプ</div><div class="seg gseg" data-x="type">${GTYPES.map(([k, n, d]) => `<button data-v="${k}"><b>${n}</b><small>${d}</small></button>`).join('')}</div>
            <div class="gsub">レベルアップの はやさ</div><div class="seg gseg" data-x="exp">${ETYPES.map(([k, n]) => `<button data-v="${k}"><b>${n}</b></button>`).join('')}</div>
            <div class="gexp"><label><span>レベル2に ひつような けいけんち</span><input class="inp num" type="number" inputmode="numeric" min="1" max="99999" data-e="e1" placeholder="14"></label><label><span>ふえかた (100 = まっすぐ・200 = ぐんぐん)</span><input class="inp num" type="number" inputmode="numeric" min="100" max="400" data-e="ep" placeholder="188"></label></div>
            <div class="gsub">グラフ <small>(タップで かえる)</small></div><div class="gchips">${GKEYS.map(([k, n, c]) => `<button data-k="${k}" style="--c:${c}">${n}</button>`).join('')}</div>
            <div class="gone"><span class="gvn"></span>の のび方 <select class="inp gsel"><option value="">全体と おなじ</option>${GTYPES.map(([k, n]) => `<option value="${k}">${n}</option>`).join('')}</select><button class="btn sm grst">↺ もどす</button></div>
            <canvas class="gcv" width="640" height="320"></canvas>
            <p class="note gnote">「じゆう」は グラフの ●を 上下に ドラッグして、レベル10〜90 の のび方を きめられます</p>
            <div class="glv"><span>レベル</span><input type="range" min="1" max="99" value="${lv}"><b class="glvn"></b></div>
            <div class="gtab"></div>
            <div class="gsub">レベル99 の つよさ <small>(からっぽなら じどう)</small></div><div class="gmax">${GKEYS.map(([k, n]) => `<label><span>${n}</span><input class="inp num" type="number" inputmode="numeric" min="0" max="9999" data-k="${k}"></label>`).join('')}</div></div>`);
          const all = sel2 => Array.from(inp.querySelectorAll(sel2)), one = sel2 => inp.querySelector(sel2), cv = one('.gcv');
          const upd = () => {
            all('.gseg').forEach(sg => Array.from(sg.querySelectorAll('button')).forEach(b => b.classList.toggle('on', b.dataset.v === (g[sg.dataset.x] || 'normal'))));
            all('.gchips button').forEach(b => b.classList.toggle('on', b.dataset.k === vk));
            const cus = gType(o, vk) === 'custom'; one('.gexp').style.display = g.exp === 'custom' ? '' : 'none'; all('.gexp input').forEach(i => { if (document.activeElement !== i) i.value = g[i.dataset.e] || ''; });
            one('.gvn').textContent = GKEYS.find(x => x[0] === vk)[1]; one('.gsel').value = g['t_' + vk] || ''; one('.grst').style.display = cus ? '' : 'none'; one('.gnote').style.display = cus ? '' : 'none';
            all('.gmax input').forEach(i => { i.placeholder = growAuto(o, i.dataset.k); if (document.activeElement !== i) i.value = g[i.dataset.k] != null ? g[i.dataset.k] : ''; });
            one('.glvn').textContent = lv;
            one('.gtab').innerHTML = GKEYS.map(([k, n, c]) => `<span style="--c:${c}"><small>${n}</small><b>${growVal(o, k, lv)}</b></span>`).join('') + `<span class="gx"><small>けいけんち</small><b>${expNeed(o, lv)}</b></span>`;
            const c = cv.getContext('2d'), Wd = cv.width, Ht = cv.height, L = 52, B = 30, T = 14, R2 = 14, col = GKEYS.find(x => x[0] === vk)[2];
            const mx = Math.max(1, ...Array.from({ length: 99 }, (_, i) => growVal(o, vk, i + 1))), top = Math.ceil(mx * 1.08), X = l => L + (Wd - L - R2) * (l - 1) / 98, Y = v => Ht - B - (Ht - B - T) * v / top;
            c.clearRect(0, 0, Wd, Ht); c.font = '18px sans-serif'; c.lineWidth = 1;
            for (let i = 0; i <= 4; i++) { const v = top * i / 4, y = Y(v); c.strokeStyle = 'rgba(255,255,255,.1)'; c.beginPath(); c.moveTo(L, y); c.lineTo(Wd - R2, y); c.stroke(); c.fillStyle = '#8890b0'; c.textAlign = 'right'; c.fillText(Math.round(v), L - 6, y + 6); }
            c.textAlign = 'center'; [1, 25, 50, 75, 99].forEach(l => c.fillText(l, X(l), Ht - 6));
            GTYPES.forEach(([t]) => { if (t === gType(o, vk) || t === 'custom') return; const o2 = { ...o, g: { ...g, ['t_' + vk]: t } }; c.strokeStyle = 'rgba(255,255,255,.2)'; c.setLineDash([6, 6]); c.lineWidth = 2; c.beginPath(); for (let l = 1; l <= 99; l++) { const y = Y(growVal(o2, vk, l)); l === 1 ? c.moveTo(X(l), y) : c.lineTo(X(l), y); } c.stroke(); c.setLineDash([]); });
            c.strokeStyle = col; c.lineWidth = 4; c.beginPath(); for (let l = 1; l <= 99; l++) { const y = Y(growVal(o, vk, l)); l === 1 ? c.moveTo(X(l), y) : c.lineTo(X(l), y); } c.stroke();
            c.strokeStyle = 'rgba(255,255,255,.5)'; c.lineWidth = 1; c.beginPath(); c.moveTo(X(lv), T); c.lineTo(X(lv), Ht - B); c.stroke();
            if (cus) { const v1 = +o[vk] || 0, mx2 = growMax(o, vk); gPts(o, vk).forEach((q, i) => { const px = X(GLV[i + 1]), py = Y(v1 + (mx2 - v1) * q / 100); c.fillStyle = '#fff'; c.beginPath(); c.arc(px, py, 11, 0, 7); c.fill(); c.fillStyle = col; c.beginPath(); c.arc(px, py, 8, 0, 7); c.fill(); }); gY = Y; gTop = top; }
            const vy = Y(growVal(o, vk, lv)); c.fillStyle = '#fff'; c.beginPath(); c.arc(X(lv), vy, 7, 0, 7); c.fill(); c.fillStyle = col; c.beginPath(); c.arc(X(lv), vy, 4.5, 0, 7); c.fill();
          };
          all('.gseg button').forEach(b => b.onclick = e => { e.preventDefault(); g[b.closest('.gseg').dataset.x] = b.dataset.v; if (b.dataset.v === 'custom' && b.closest('.gseg').dataset.x === 'type') GKEYS.forEach(([k]) => { if (!g['t_' + k] && !(Array.isArray(g['c_' + k]) && g['c_' + k].length === 9)) g['c_' + k] = GLV.slice(1, 10).map(l => Math.round((l - 1) / 98 * 100)); }); onCh && onCh('g'); upd(); });
          all('.gchips button').forEach(b => b.onclick = e => { e.preventDefault(); vk = b.dataset.k; upd(); });
          const fixPts = () => { if (!Array.isArray(g['c_' + vk]) || g['c_' + vk].length !== 9) g['c_' + vk] = gPts(o, vk).slice(); };
          one('.gsel').onchange = e => { const v = e.target.value; if (v) g['t_' + vk] = v; else delete g['t_' + vk]; if (gType(o, vk) === 'custom') fixPts(); onCh && onCh('g'); upd(); };
          one('.grst').onclick = e => { e.preventDefault(); delete g['c_' + vk]; onCh && onCh('g'); upd(); };
          all('.gexp input').forEach(i => i.oninput = () => { if (i.value === '') delete g[i.dataset.e]; else g[i.dataset.e] = Math.max(1, parseInt(i.value, 10) || 0); onCh && onCh('g'); upd(); });
          one('input[type=range]').oninput = e => { lv = +e.target.value; upd(); };
          all('.gmax input').forEach(i => i.oninput = () => { if (i.value === '') delete g[i.dataset.k]; else g[i.dataset.k] = Math.max(0, parseInt(i.value, 10) || 0); onCh && onCh('g'); upd(); });
          cv.onpointerup = cv.onpointercancel = () => { drag = -1; };
          cv.addEventListener('pointerdown', e => { drag = -1; if (gType(o, vk) !== 'custom' || !gY) return; const r = cv.getBoundingClientRect(), cx = (e.clientX - r.left) / r.width * cv.width, lv2 = 1 + 98 * (cx - 52) / (cv.width - 66); let bi = -1, bd = 7; GLV.slice(1, 10).forEach((l, i) => { const d = Math.abs(l - lv2); if (d < bd) { bd = d; bi = i; } }); if (bi >= 0) { fixPts(); drag = bi; try { cv.setPointerCapture(e.pointerId); } catch (_) { } } }, true);
          cv.addEventListener('pointermove', e => { if (drag < 0 || !e.buttons) return; e.stopImmediatePropagation(); const r = cv.getBoundingClientRect(), cy = (e.clientY - r.top) / r.height * cv.height, v1 = +o[vk] || 0, mx2 = growMax(o, vk); if (mx2 === v1) return; const val = (cv.height - 30 - cy) / (cv.height - 30 - 14) * gTop; g['c_' + vk][drag] = Math.max(0, Math.min(100, Math.round((val - v1) / (mx2 - v1) * 100))); lv = GLV[drag + 1]; onCh && onCh('g'); upd(); }, true);
          cv.onpointerdown = cv.onpointermove = e => { if (drag >= 0 || (e.type === 'pointermove' && !e.buttons)) return; const r = cv.getBoundingClientRect(); lv = Math.max(1, Math.min(99, Math.round(1 + 98 * ((e.clientX - r.left) / r.width * cv.width - 52) / (cv.width - 66)))); one('input[type=range]').value = lv; upd(); };
          setTimeout(() => { const root = row.parentNode; if (root) root.addEventListener('input', e => { if (!inp.contains(e.target)) upd(); }); upd(); }, 50);
          upd(); break; }
        case 'mbal': { row.classList.add('wide'); const b = mapBal(P, { rate: o.rate, list: o.list, lv: o.elv }); inp = h(`<div class="mbal">${b ? `<div class="mbt">⚖️ バランスの 目安 <small>(はじめの 仲間で 敵2体と 戦うとして)</small></div><div class="gtab etab"><span style="--c:#ffd166"><small>おすすめ レベル</small><b>Lv${b.lv}${b.lv >= 99 ? '+' : ''}</b></span><span style="--c:#4aa8ff"><small>1回の けいけんち</small><b>${b.exp}</b></span><span style="--c:#ffd84a"><small>1回の お金</small><b>${b.gold}</b></span></div><p class="note">Lv1 から おすすめ レベルまで 約 <b>${b.from1}</b>回 戦う。そこから つぎの レベルまで 約 <b>${b.next}</b>回。${b.lv <= 1 ? ' (かなり やさしい マップです)' : ''}</p>` : '<p class="note">敵を えらぶと バランスの 目安が 出ます</p>'}</div>`); break; }
        case 'ebal': { row.classList.add('wide'); let plv = Math.max(1, ...P.party.map(id => (P.actors.find(a => a.id === id) || {}).lv || 1)), elv = 0, lastB = 0;
          inp = h(`<div class="ebal">
            <div class="glv"><span>敵の レベル</span><input type="range" class="er" min="1" max="99"><b class="ern"></b></div>
            <div class="gtab etab"></div>
            <div class="gsub">バランス チェック <small>(仲間の レベルを うごかしてみよう)</small></div>
            <div class="glv"><span>仲間の レベル</span><input type="range" class="pr" min="1" max="99" value="${plv}"><b class="prn"></b></div>
            <div class="bchk"></div></div>`);
          const one = q => inp.querySelector(q);
          const upd = () => {
            const base = Math.max(1, o.lv || 1); if (!elv || base !== lastB) elv = base; lastB = base; const e = enemyAt(o, elv, P.diff);
            one('.er').value = elv; one('.ern').textContent = elv + (elv === base ? '' : ''); one('.prn').textContent = plv;
            one('.etab').innerHTML = [['HP', e.hp, '#5ad06a'], ['こうげき', e.atk, '#ff6a5a'], ['ぼうぎょ', e.def, '#ffc23a'], ['すばやさ', e.spd, '#c07aff'], ['魔力', e.mat, '#ff7ad0'], ['魔力防御', e.mdf, '#4ad8c8'], ['けいけんち', e.exp, '#4aa8ff'], ['お金', e.gold, '#ffd84a']].map(([n, v, c]) => `<span style="--c:${c}"><small>${n}</small><b>${v}</b></span>`).join('');
            const L = (P.party.length ? P.party : P.actors.slice(0, 1).map(a => a.id)).map(id => P.actors.find(a => a.id === id)).filter(Boolean);
            one('.bchk').innerHTML = L.map(a => {
              const atk = growVal(a, 'atk', plv), def = growVal(a, 'def', plv), hp = growVal(a, 'hp', plv), spd = growVal(a, 'spd', plv);
              const give = Math.max(1, Math.round(atk - e.def * 0.5)), take = Math.max(1, Math.round(e.atk - def * 0.5)), nk = Math.ceil(e.hp / give), nd = Math.ceil(hp / take);
              const ratio = nd / nk, [cl, word] = ratio >= 6 ? ['easy', 'らくしょう'] : ratio >= 2.5 ? ['ok', 'ちょうどいい'] : ratio >= 1.2 ? ['hard', 'てごわい'] : ['vhard', 'きけん！'];
              return `<div class="bc ${cl}"><b>${esc(a.name)} <small>Lv${plv}</small></b><span>⚔️ <b>${nk}</b>回で たおせる</span><span>🛡 <b>${nd}</b>回 たえられる</span><span>${spd >= e.spd ? '先に うごく' : 'あとで うごく'}</span><em>${word}</em></div>`;
            }).join('') + `<p class="note">1たいで たたかった時の めやすです。${P.diff && P.diff !== 'normal' ? `むずかしさ「${DIFFS[P.diff].n}」で 計算しています。` : ''}</p>`;
          };
          one('.er').oninput = e => { elv = +e.target.value; upd(); };
          one('.pr').oninput = e => { plv = +e.target.value; upd(); };
          setTimeout(() => { const root = row.parentNode; if (root) root.addEventListener('input', e => { if (!inp.contains(e.target)) upd(); }); root && root.addEventListener('change', () => upd()); upd(); }, 50);
          upd(); break; }
        case 'hdr': row.classList.add('wide', 'hdr'); break;
        case 'icon': { inp = h(`<button class="btn icb">${v ? `<img src="${iconSrc(v, P)}" alt="">` : '<span class="icn">なし</span>'}<small>${v ? esc(ICON_N()[v] || v) : 'えらぶ'}</small></button>`); inp.onclick = async e => { e.preventDefault(); const r = await pickIcon(P, v); if (r != null) set(r, 1); }; break; }
        case 'face': { row.classList.add('wide'); inp = h(`<button class="btn faceb"><span class="fbox"></span><span class="ftx"><b>${v ? '顔を かえる' : '顔を えらぶ'}</b><small>タップして 画像を えらぶ</small></span></button>`); drawFace($('.fbox', inp), o, P); inp.onclick = async e => { e.preventDefault(); const r = await pickFace(P, v); if (r != null) set(r, 1); }; break; }
        case 'spr': { inp = h(`<button class="btn sprb"><canvas width="32" height="32"></canvas><span>${esc(spriteName(v || 'none'))}</span></button>`); drawSpr($('canvas', inp), v); inp.onclick = async e => { e.preventDefault(); const r = await pickSprite(P, v, f.chars); if (r != null) set(r, 1); }; break; }
        case 'art': { row.classList.add('wide'); inp = h(`<button class="btn sprb big"><canvas width="192" height="192"></canvas><span>えらぶ</span></button>`); const c = $('canvas', inp).getContext('2d'); const dA = () => { c.clearRect(0, 0, 192, 192); const im = enemyCv(o, P), big = im.width > 64; c.canvas.style.imageRendering = big ? 'auto' : ''; c.imageSmoothingEnabled = big; c.imageSmoothingQuality = 'high'; c.drawImage(im, 0, 0, 192, 192); }; dA(); if (o.art && o.art.startsWith('pc:')) pcLoad(o.art.slice(3) + '_b', P).then(dA); inp.onclick = async e => { e.preventDefault(); const r = await pickArt(P, o); if (r) { Object.assign(o, r); EC.clear(); onCh && onCh('art'); draw(); dA(); if (o.art && o.art.startsWith('pc:')) pcLoad(o.art.slice(3) + '_b', P).then(dA); } }; break; }
      }
      if (inp) { if (inp.matches && inp.matches('input,textarea,select')) inp.dataset.fk = f.k; row.append(inp); }
      if (f.note) row.append(h(`<small class="note">${esc(f.note)}</small>`));
      return row;
    }
  };
  draw(); el.redraw = draw; return el;
};
const ENC_AREA_F = [
  { k: 'name', t: 'text', l: 'エリアの 名前' },
  { k: 'x', t: 'num', l: 'ひだり (x)', min: 0, max: 99 }, { k: 'y', t: 'num', l: 'うえ (y)', min: 0, max: 99 }, { k: 'w', t: 'num', l: 'よこ', min: 0, max: 100 }, { k: 'h', t: 'num', l: 'たて', min: 0, max: 100 },
  { k: 'rate', t: 'sel', l: 'この エリアで 敵が出る', numv: 1, opts: [[0, '出ない (安全な 場所)'], [1, 'すこし'], [2, 'ふつう'], [3, 'たくさん']] },
  { k: 'list', t: 'enemies', l: '出てくる敵', max: 8, when: x => x.rate > 0 },
  { k: 'groups', t: 'egroups', l: '敵の グループ (出やすさ つき)', when: x => x.rate > 0 },
  { k: 'sw', t: 'sw', l: 'この スイッチが ON の あいだだけ 出る', none: '(いつも)', when: x => x.rate > 0 },
  { k: 'nsw', t: 'sw', l: 'この スイッチが ON の あいだは 出ない', none: '(なし)', when: x => x.rate > 0 },
];
const swOpts = (P, none = '(なし)') => [['', none], ...Array.from({ length: SWN(P) }, (_, i) => [i + 1, `${i + 1}: ${P.swNames[i + 1] || 'スイッチ' + (i + 1)}`]), ['new', '＋ あたらしい スイッチを つくる…']];
// あたらしい スイッチ: 名前の ない いちばん 小さい ばんごう (なければ 1つ ふやす)
const newSwitch = async P => { const name = await prompt2('あたらしい スイッチの 名前', ''); if (name == null) return 0; let n = 1; while (n <= SWN(P) && P.swNames[n]) n++; if (n > SWN(P)) P.swN = n; P.swNames[n] = name || 'スイッチ' + n; Editor.save(); toast(`スイッチ ${n}「${P.swNames[n]}」を つくりました`); return n; };
const drawSpr = (cv, id, P2) => { const PP = P2 || Editor.P; if (id && id.startsWith('pc:') && cv.width < 96) { cv.width = cv.height = 96; cv.style.imageRendering = 'auto'; } const c = cv.getContext('2d'); c.clearRect(0, 0, cv.width, cv.height);
  if (id && id.startsWith('pc:') && !pcImg(id.slice(3), PP)) { PCI.get(id.slice(3)).addEventListener('load', () => drawSpr(cv, id, P2), { once: true }); return; }
  if (!drawSpriteFit(c, id, cv.width, cv.height, 0, PP)) { c.strokeStyle = '#99a'; c.setLineDash([3, 3]); c.strokeRect(2, 2, cv.width - 4, cv.height - 4); } };
// 仲間の顔のキー: えらんだ顔 → イラストのキャラなら その顔
const faceKey = a => a.face || (a.spr && a.spr.startsWith('pc:') ? a.spr : '');

/* ---------- 顔 ---------- */
// 顔の画像があれば それを、なければ 歩くすがたを 大きくして 仮の顔に
const drawFace = (box, a, P) => {
  box.innerHTML = ''; const u = faceSrc(faceKey(a), P);
  if (u) { box.append(h(`<img src="${u}" alt="">`)); return; }
  const c = h('<canvas width="64" height="64" class="fph"></canvas>'), x = c.getContext('2d'); x.imageSmoothingEnabled = false; const s = a.spr && spriteSheet(a.spr, P); if (s) x.drawImage(s, 2, 0, 12, 10, 4, 6, 56, 47); box.append(c);
};
const faceFromImg = im => { const S = 160, c = mkc(S, S), x = c.getContext('2d'), w = im.naturalWidth || im.width, hh = im.naturalHeight || im.height, k = Math.min(w, hh); x.imageSmoothingQuality = 'high'; x.drawImage(im, (w - k) / 2, (hh - k) / 2, k, k, 0, 0, S, S); return c.toDataURL('image/png'); };
const pickIcon = (P, cur) => new Promise(ok => {
  let done = false; const body = h(`<div><div class="icgrid"><button class="iccell ${!cur ? 'on' : ''}" data-ic=""><b>なし</b></button>${ICONS.map(([k, n]) => `<button class="iccell ${k === cur ? 'on' : ''}" data-ic="${k}" title="${esc(n)}"><img src="${iconSrc(k, P)}" alt=""><small>${esc(n)}</small></button>`).join('')}</div></div>`);
  const s = sheet({ title: 'アイコンを えらぶ', body, full: true, onClose: () => { if (!done) ok(null); } });
  body.querySelectorAll('[data-ic]').forEach(b => (b.onclick = () => { done = true; ok(b.dataset.ic); s.close(); }));
  const on = $('.iccell.on', body); if (on) setTimeout(() => on.scrollIntoView({ block: 'center' }), 60);
});
const pickFace = (P, cur, forMsg) => new Promise(ok => {
  pickFace.ex = null;
  let done = false; const body = h(`<div><div class="sgrid fgrid" id="fg"></div><p class="note">画像は まんなかを 正方形に 切りとって つかいます。</p></div>`);
  const s = sheet({ title: '顔をえらぶ', body, full: true, onClose: () => { if (!done) ok(null); } });
  const g = $('#fg', body);
  const add = h(`<button class="scell add"><b>＋</b><small>画像から</small></button>`); g.append(add);
  const none = h(`<button class="scell ${!cur ? 'on' : ''}"><b class="fnone">${forMsg ? 'じどう' : 'なし'}</b><small>${forMsg ? '名前で きまる' : '歩くすがたを つかう'}</small></button>`); none.onclick = () => { done = true; ok(''); s.close(); }; g.append(none);
  if (forMsg) { const nf = h(`<button class="scell"><b class="fnone">顔なし</b><small>顔を 出さない</small></button>`); nf.onclick = () => { done = true; ok('-'); s.close(); }; g.append(nf); }
  Object.keys(P.images).filter(k => k.startsWith('f')).forEach(k => { const b = h(`<button class="scell ${cur === k ? 'on' : ''}"><img src="${P.images[k]}" alt=""><small>顔</small></button>`); b.onclick = () => { done = true; ok(k); s.close(); }; g.append(b); });
  const pg2 = h('<div class="sgrid fgrid"></div>'); body.insertBefore(h('<div class="sgrp">キャラクターの顔</div>'), body.querySelector('.note')); body.insertBefore(pg2, body.querySelector('.note'));
  // 顔を おすと 表情の 絵が 出て、そこから えらべる (会話の 顔のとき)
  const exSheet = (k, n) => { const id = 'pc:' + k, bx = h('<div><p class="note">表情を えらんでね</p><div class="exg exbig"></div></div>'), ss = sheet({ title: `${n} の 表情`, body: bx });
    EXN.forEach((en, i) => { if (!exHas(k, i)) return; const b = h(`<button class="exb"><img src="${faceSrc(id, P, i)}" alt="" draggable="false"><small>${en}</small></button>`); b.onclick = () => { done = true; if (forMsg) { pickFace.ex = i; ok(id); } else ok(i ? id + '#' + i : id); ss.close(); s.close(); }; $('.exg', bx).append(b); }); };
  [...PCHARS, ...PFONLY].forEach(([k, n]) => { const id = 'pc:' + k, b = h(`<button class="scell ${fbase(cur) === id ? 'on' : ''}"><img src="${pcSrc(k + '_face', P)}" alt="" loading="lazy" draggable="false"><small>${esc(n)}</small></button>`); b.onclick = () => { if (hasEx(id)) return exSheet(k, n); done = true; ok(id); s.close(); }; pg2.append(b); });
  add.onclick = async () => { const f = await pickFile('image/*'); if (!f) return; try { const im = await readImg(f), id = 'f' + uid(); P.images[id] = faceFromImg(im); await loadImgs(P); done = true; ok(id); s.close(); } catch { toast('画像を よめませんでした'); } };
});

/* ---------- えらぶ画面 ---------- */
const pickSprite = (P, cur, onlyChars) => new Promise(ok => {
  let done = false; const body = h(`<div><div class="sgrp">キャラクター (イラスト)</div><div class="sgrid pcg" id="sgP"></div><div class="sgrp">モンスター</div><div class="sgrid pcg" id="sgM"></div><div class="sgrp">キャラクター (ドット)</div><div class="sgrid" id="sgC"></div>${onlyChars ? '' : '<div class="sgrp">もの</div><div class="sgrid" id="sgO"></div>'}<div class="sgrp">自分の絵 <small>(写真やイラストから ドット絵に)</small></div><div class="sgrid" id="sgI"></div><label class="ck"><input type="checkbox" id="cutBg" checked> 背景を じどうで けす</label></div>`);
  const s = sheet({ title: '見た目をえらぶ', body, full: true, onClose: () => { if (!done) ok(null); } });
  const cell = (id, box) => { const b = h(`<button class="scell ${id === cur ? 'on' : ''}"><canvas width="32" height="32"></canvas><small>${esc(spriteName(id))}</small></button>`); drawSpr($('canvas', b), id, P); b.onclick = () => { done = true; ok(id); s.close(); }; $(box, body).append(b); };
  PCHARS.forEach(([k]) => cell('pc:' + k, '#sgP'));
  MONW.forEach(([k]) => cell('pc:' + k, '#sgM'));
  Object.keys(CHARS).forEach(k => cell('c:' + k, '#sgC'));
  if (!onlyChars) { Object.keys(OBJS).forEach(k => cell('o:' + k, '#sgO')); cell('none', '#sgO'); }
  Object.keys(P.images).filter(k => k.startsWith('s')).forEach(k => cell('img:' + k, '#sgI'));
  const add = h(`<button class="scell add"><b>＋</b><small>写真から作る</small></button>`); $('#sgI', body).append(add);
  add.onclick = async () => { const f = await pickFile('image/*'); if (!f) return; try { const im = await readImg(f), id = 's' + uid(); P.images[id] = pixelize(im, 16, $('#cutBg', body).checked); await loadImgs(P); SC.delete('img:' + id); done = true; ok('img:' + id); s.close(); } catch { toast('画像を よめませんでした'); } };
});
const pickArt = (P, e) => new Promise(ok => {
  let done = false; const body = h(`<div><div class="sgrp">モンスター (イラスト)</div><div class="sgrid fgrid" id="amon"></div><div class="sgrp">ドット絵 &nbsp; いろ <input type="color" id="artCol" value="${esc(e.col || '#4ab0e0')}"></div><div class="sgrid" id="agrid"></div><div class="sgrp">自分の絵 <small>(写真や イラストを 敵に)</small></div><div class="sgrid" id="aimg"></div><label class="ck"><input type="checkbox" id="cutBg2" checked> 背景を じどうで けす</label></div>`);
  const s = sheet({ title: '敵の見た目', body, full: true, onClose: () => { if (!done) ok(null); } });
  MONS.forEach(([k, n]) => { const b = h(`<button class="scell ${!e.img && e.art === 'pc:' + k ? 'on' : ''}"><img src="${pcSrc(k + '_b', P)}" alt="" loading="lazy"><small>${esc(n)}</small></button>`); b.onclick = () => { done = true; ok({ art: 'pc:' + k, img: '' }); s.close(); }; $('#amon', body).append(b); });
  const fillG = () => { const g = $('#agrid', body); g.innerHTML = ''; const col = $('#artCol', body).value; Object.entries(ENEMY_ART).forEach(([k, [n]]) => { const b = h(`<button class="scell ${!e.img && e.art === k ? 'on' : ''}"><canvas width="48" height="48"></canvas><small>${esc(n)}</small></button>`); const c = $('canvas', b).getContext('2d'); c.imageSmoothingEnabled = false; c.drawImage(enemyCv({ art: k, col }, P), 0, 0, 48, 48); b.onclick = () => { done = true; ok({ art: k, col, img: '' }); s.close(); }; g.append(b); }); };
  $('#artCol', body).oninput = fillG; fillG();
  Object.keys(P.images).filter(k => k.startsWith('e')).forEach(k => { const b = h(`<button class="scell ${e.img === k ? 'on' : ''}"><img src="${P.images[k]}"><small>自分の絵</small></button>`); b.onclick = () => { done = true; ok({ img: k }); s.close(); }; $('#aimg', body).append(b); });
  const addOwn = dot => async () => { const f = await pickFile('image/*'); if (!f) return; try { const im = await readImg(f), id = 'e' + uid(), cut = $('#cutBg2', body).checked; P.images[id] = dot ? pixelize(im, 32, cut) : artFromImg(im, cut); await loadImgs(P); done = true; ok({ img: id }); s.close(); } catch { toast('画像を よめませんでした'); } };
  const add = h(`<button class="scell add"><b>＋</b><small>イラストのまま</small></button>`), add2 = h(`<button class="scell add"><b>＋</b><small>ドット絵にする</small></button>`); $('#aimg', body).append(add, add2);
  add.onclick = addOwn(false); add2.onclick = addOwn(true);
});
// マップの場所をえらぶ
const pickPos = (P, mapId, x, y) => new Promise(ok => {
  let done = false, m = P.maps.find(m => m.id === mapId) || P.maps[0], px = x == null ? Math.floor(m.w / 2) : x, py = y == null ? Math.floor(m.h / 2) : y;
  const body = h(`<div class="pp"><select class="inp" id="ppMap">${P.maps.map(mm => `<option value="${mm.id}" ${mm.id === m.id ? 'selected' : ''}>${esc(mm.name)}</option>`).join('')}</select><p class="note">マップをタップして 場所をえらんでね</p><div class="ppWrap"><canvas id="ppCv"></canvas></div></div>`);
  const s = sheet({ title: '場所をえらぶ', body, full: true, foot: `<span id="ppXY"></span><button class="btn pri" id="ppOk">ここにする</button>`, onClose: () => { if (!done) ok(null); } });
  const cv = $('#ppCv', body), Z = 2;
  const draw = () => { cv.width = m.w * 16; cv.height = m.h * 16; cv.style.width = m.w * 16 * Z / 1.25 + 'px'; const c = cv.getContext('2d'); drawMapTo(c, m, P, { events: true }); c.strokeStyle = '#ff3b6b'; c.lineWidth = 2; c.strokeRect(px * 16 + 1, py * 16 + 1, 14, 14); c.fillStyle = 'rgba(255,59,107,.3)'; c.fillRect(px * 16, py * 16, 16, 16); $('#ppXY', s).textContent = `${m.name} (${px}, ${py})`; };
  cv.onclick = e => { const r = cv.getBoundingClientRect(); px = Math.floor((e.clientX - r.left) / r.width * m.w); py = Math.floor((e.clientY - r.top) / r.height * m.h); draw(); };
  $('#ppMap', body).onchange = e => { m = P.maps.find(mm => mm.id === e.target.value); px = Math.min(px, m.w - 1); py = Math.min(py, m.h - 1); draw(); };
  $('#ppOk', s).onclick = () => { done = true; ok({ map: m.id, x: px, y: py }); s.close(); };
  draw(); setTimeout(() => { const w = $('.ppWrap', body); w.scrollLeft = px * 16 * Z / 1.25 - w.clientWidth / 2; w.scrollTop = py * 16 * Z / 1.25 - w.clientHeight / 2; }, 50);
});
// さがす・まとめて置きかえ: ぜんぶの イベント (と コモンイベント) の ことば・スイッチ・変数・アイテムを さがす
const COND_F = [{ k: 'sw', t: 'sw' }, { k: 'sw2', t: 'sw' }, { k: 'v', t: 'var' }, { k: 'item', t: 'item' }];
const eachField = (P, fn) => {
  const walk = (cmds, at) => (cmds || []).forEach(c => {
    if (!c || typeof c !== 'object') return; const d = CMDS[c.c];
    if (d) d.f.forEach(f => { if (f.when && !f.when(c)) return; fn({ ...at, o: c, k: f.k, t: f.t, c }); });
    for (const [k, v] of Object.entries(c)) if (Array.isArray(v) && k !== 'opts') v.forEach(x => Array.isArray(x) ? walk(x, at) : x && typeof x === 'object' && x.c ? walk([x], at) : 0);
  });
  P.maps.forEach(m => [...(m.events || []), ...(m.mevs || [])].forEach(ev => (ev.pages || []).forEach((pg, pi) => { const at = { m, ev, pi }; if (pg.cond) { COND_F.forEach(f => fn({ ...at, o: pg.cond, k: f.k, t: f.t, cond: 1 })); (pg.cond.swc || []).forEach(q => q && fn({ ...at, o: q, k: 'n', t: 'sw', cond: 1 })); (pg.cond.vrc || []).forEach(q => { if (!q) return; fn({ ...at, o: q, k: 'n', t: 'var', cond: 1 }); fn({ ...at, o: q, k: 'ref', t: 'var', cond: 1 }); }); } walk(pg.cmds, at); })));
  (P.commons || []).forEach(ce => walk(ce.cmds, { ce }));
};
// スイッチ・変数の 一覧: 番号ごとに「かえる (ON/OFF・代入)」と「しらべる (条件・もしも)」の 数を かぞえる
const svUse = P => { const U = { sw: {}, var: {} };
  eachField(P, x => { if (x.t !== 'sw' && x.t !== 'var') return; const n = +x.o[x.k]; if (!(n > 0)) return; const u = U[x.t][n] || (U[x.t][n] = { set: 0, chk: 0 });
    if (x.cond || (x.c && x.c.c === 'if')) u.chk++; else if (x.c && (x.c.c === 'sw' || x.c.c === 'var')) u.set++; else u.chk++; });
  return U; };
const svListSheet = (P, kind0 = 'sw') => {
  let kind = kind0; const body = h('<div></div>'), s = sheet({ title: '📋 スイッチ・変数の 一覧', body, full: true });
  const render = () => {
    const U = svUse(P)[kind], N = kind === 'sw' ? P.swNames || {} : P.varNames || {}, w = kind === 'sw' ? 'スイッチ' : '変数';
    const ids = [...new Set([...Object.keys(U), ...Object.keys(N).filter(k => N[k])].map(Number))].filter(n => n > 0).sort((a, b) => a - b);
    const setW = kind === 'sw' ? 'ON/OFF に する' : 'かえる';
    body.innerHTML = `<div class="evmode"><button data-kd="sw" class="${kind === 'sw' ? 'on' : ''}">🔘 スイッチ</button><button data-kd="var" class="${kind === 'var' ? 'on' : ''}">🔢 変数</button></div>
      <p class="note">名前を おすと、つかっている 場所の 一覧が ひらきます。⚠ は「${setW} 所が ない」か「しらべる 所が ない」${w}です。</p>
      ${ids.length ? `<div class="list">${ids.map(n => { const u = U[n] || { set: 0, chk: 0 }, warn = !u.set && !u.chk ? 'どこでも つかっていません' : !u.set ? `${setW} 所が ありません` : !u.chk ? 'しらべる 所が ありません' : '';
        return `<div class="svrow"><button class="li" data-n="${n}">${n}: ${esc(N[n] || w + n)}<small>${setW} ${u.set}か所・しらべる ${u.chk}か所${warn ? ` <b class="svw">⚠ ${warn}</b>` : ''}</small></button><button class="btn sm" data-rn="${n}" aria-label="名前を かえる">✏️</button></div>`; }).join('')}</div>` : `<p class="note">まだ ${w}を つかっていません。</p>`}`;
    $$('[data-kd]', body).forEach(b => (b.onclick = () => { kind = b.dataset.kd; render(); }));
    $$('[data-n]', body).forEach(b => (b.onclick = () => { s.close(); findSheet(P, { kind, q: +b.dataset.n, to: +b.dataset.n }); }));
    $$('[data-rn]', body).forEach(b => (b.onclick = async () => { if (await renameSV(P, kind, +b.dataset.rn)) { Editor.save(); render(); } }));
  };
  render();
};
const FIND_K = [['text', '💬 ことば'], ['sw', '🔘 スイッチ'], ['var', '🔢 変数'], ['item', '🎁 アイテム'], ['actor', '👤 仲間'], ['enemy', '👾 敵'], ['common', '⚙️ コモン'], ['map', '🗺 マップ']];
const FIND_RO = new Set(['actor', 'enemy', 'common', 'map']);   // さがすだけ (置きかえ なし)
// データの 中で つかっている ところ (敵の おとしもの・合成・職業 など)
const dataRefs = (P, id) => { const r = [], K = { actors: '👤 仲間', enemies: '👾 敵', items: '🎁 アイテム', skills: '✨ わざ', classes: '🎓 職業', sets: '🧩 セット', recipes: '⚗ 合成', achs: '🏅 じっせき', reqs: '📜 依頼' };
  const deep = v => Array.isArray(v) ? v.some(deep) : v && typeof v === 'object' ? Object.values(v).some(deep) : v === id;
  Object.entries(K).forEach(([k, n]) => (P[k] || []).forEach(o => { if (o.id !== id && deep(Object.fromEntries(Object.entries(o).filter(([kk]) => kk !== 'id')))) r.push({ k, n, o }); }));
  P.maps.forEach(m => { if (deep(m.enc || {})) r.push({ map: m, n: '🗺 エンカウント' }); }); if (deep(P.party) || deep(P.btParty || [])) r.push({ set: 1, n: '🏁 はじまりの 仲間' }); return r; };
const findHits = (P, kind, q) => { const r = [];
  eachField(P, x => { const v = x.o[x.k];
    if (kind === 'text') { if (!q) return; if ((x.t === 'text' || x.t === 'area') && typeof v === 'string' && v.includes(q)) r.push({ ...x, s: v }); else if (x.t === 'opts' && Array.isArray(v) && v.some(s => String(s).includes(q))) r.push({ ...x, s: v.join(' / ') }); }
    else if (kind === 'enemy') { if (x.t === 'enemies' && Array.isArray(v) && v.includes(q)) r.push(x); }
    else if (kind === 'actor') { if ((x.t === 'actor' || x.t === 'member') && v === q) r.push(x); }
    else if (kind === 'common') { if (x.c && x.c.c === 'common' && x.k === 'id' && v === q) r.push(x); }
    else if (kind === 'map') { if (x.t === 'pos' && x.c && x.c.map === q) r.push(x); }
    else if (kind === 'item' && x.t === 'itemsM' && Array.isArray(v) && v.some(z => z === q || (z && z.id === q))) r.push(x);
    else if (x.t === kind && v != null && v !== '' && String(v) === String(q)) r.push(x); });
  return r; };
const findReplace = (P, kind, q, to) => { let n = 0;
  eachField(P, x => { const v = x.o[x.k];
    if (kind === 'text') { if (!q) return; if ((x.t === 'text' || x.t === 'area') && typeof v === 'string' && v.includes(q)) { x.o[x.k] = v.split(q).join(to); n++; } else if (x.t === 'opts' && Array.isArray(v) && v.some(s => String(s).includes(q))) { x.o[x.k] = v.map(s => String(s).split(q).join(to)); n++; } }
    else if (x.t === kind && v != null && v !== '' && String(v) === String(q)) { x.o[x.k] = typeof v === 'number' ? Number(to) : to; n++; } });
  return n; };
const findSheet = (P, st = { kind: 'text', q: '', to: '' }) => {
  const body = h('<div class="findv"></div>'), s = sheet({ title: '🔍 さがす・置きかえ', body, full: true }); const again = () => render();
  const render = () => {
  const NS = Math.max(50, ...(() => { const u = []; eachField(P, x => { if ((x.t === 'sw' || x.t === 'var') && +x.o[x.k]) u.push(+x.o[x.k]); }); return u; })());
  const opts = k => k === 'item' ? P.items.map(i => [i.id, i.name]) : k === 'actor' ? P.actors.map(a => [a.id, a.name]) : k === 'enemy' ? P.enemies.map(e => [e.id, e.name]) : k === 'common' ? (P.commons || []).map(c => [c.id, c.name || 'コモン']) : k === 'map' ? P.maps.map(m => [m.id, m.name]) : Array.from({ length: NS }, (_, i) => [i + 1, k === 'sw' ? swName(P, i + 1) : varName(P, i + 1)]);
  const sel = (cls, k, v) => `<select class="inp ${cls}">${opts(k).map(([a, b]) => `<option value="${a}" ${String(a) === String(v) ? 'selected' : ''}>${esc(b)}</option>`).join('')}</select>`;
  if (st.kind !== 'text') { const o = opts(st.kind); if (!o.some(([a]) => String(a) === String(st.q))) st.q = o.length ? o[0][0] : ''; if (!o.some(([a]) => String(a) === String(st.to))) st.to = st.q; }
  const hits = findHits(P, st.kind, st.q);
  const where = x => x.ce ? `⚙️ コモン「${esc(x.ce.name || '')}」` : `${esc(x.m.name)} ${x.ev.mev ? '🎬' : `(${x.ev.x}, ${x.ev.y})`} ${esc(x.ev.name || 'イベント')}・ページ${x.pi + 1}`;
  const what = x => x.cond ? 'ページの 条件' : `${(CMDS[x.c.c] || {}).i || ''} ${esc((CMDS[x.c.c] || {}).n || x.c.c)}${x.s != null ? '：' + esc(String(x.s).replace(/\n/g, ' ').slice(0, 40)) : ''}`;
  body.innerHTML = `
    <div class="seg">${FIND_K.map(([k, n]) => `<button class="${k === st.kind ? 'on' : ''}" data-fk="${k}">${n}</button>`).join('')}</div>
    <label class="note">さがす</label>${st.kind === 'text' ? `<input class="inp fq" placeholder="さがす ことば" value="${esc(st.q)}">` : sel('fq', st.kind, st.q)}
    <p class="note fcount">${st.kind === 'text' && !st.q ? 'ことばを 入れてね' : `<b>${hits.length}</b>こ 見つかりました${hits.length ? ' (タップで その イベントを ひらく)' : ''}`}</p>
    <div class="flist">${hits.map((x, i) => `<button class="frow" data-fi="${i}"><small>${where(x)}</small><span>${what(x)}</span></button>`).join('')}</div>
    ${st.kind !== 'text' && st.kind !== 'sw' && st.kind !== 'var' ? (() => { const D = dataRefs(P, st.q); return D.length ? `<div class="sgrp">データで つかっている ところ</div><div class="flist">${D.map((d, i) => `<button class="frow" data-di="${i}"><small>${d.n}</small><span>${esc(d.o ? d.o.name || '' : d.map ? d.map.name : '')}</span></button>`).join('')}</div>` : ''; })() : ''}
    ${hits.length && !FIND_RO.has(st.kind) ? `<div class="sgrp">まとめて 置きかえ</div><div class="frep">${st.kind === 'text' ? `<input class="inp fto" placeholder="あたらしい ことば" value="${esc(st.to)}">` : sel('fto', st.kind, st.to)}<button class="btn pri sm" id="fGo">${hits.length}こ ぜんぶ 置きかえ</button></div>` : ''}`;
  body.querySelectorAll('[data-fk]').forEach(b => b.onclick = () => { st.kind = b.dataset.fk; st.q = ''; st.to = ''; again(); });
  const fq = $('.fq', body); if (st.kind === 'text') { fq.onchange = () => { st.q = fq.value; again(); }; fq.onkeydown = e => { if (e.key === 'Enter') { st.q = fq.value; again(); } }; } else fq.onchange = () => { st.q = fq.value; st.to = fq.value; again(); };
  const fto = $('.fto', body); if (fto) fto.oninput = fto.onchange = () => { st.to = fto.value; };
  body.querySelectorAll('[data-fi]').forEach(b => b.onclick = () => { const x = hits[+b.dataset.fi]; if (x.ce) return toast('コモンイベントは データの タブで ひらいてね'); s.close(); Editor.m = x.m; Editor.maps(); Editor.fit(true); if (x.ev.mev) mapEvSheet(P, x.m); else Editor.eventAt({ x: x.ev.x, y: x.ev.y }); });
  body.querySelectorAll('[data-di]').forEach(b => b.onclick = () => { const d = dataRefs(P, st.q)[+b.dataset.di]; if (d.o) Editor.editData(d.k, d.o); else if (d.map) { s.close(); Editor.m = d.map; Editor.maps(); Editor.fit(true); } else { s.close(); Editor.setTab('Set'); } });
  const go = $('#fGo', body); if (go) go.onclick = () => {
    if (String(st.to) === String(st.q)) return toast('おなじ ものには 置きかえられません');
    const lab = v => st.kind === 'text' ? `「${v}」` : esc(opts(st.kind).find(([a]) => String(a) === String(v))?.[1] || v);
    ask(`${lab(st.q)} を ${lab(st.to)} に、${hits.length}か所 ぜんぶ 置きかえますか？`, '置きかえる').then(async ok => { if (!ok) return; await Backup.snap(P, 'before', 'まとめて 置きかえ'); Editor.snap(); const n = findReplace(P, st.kind, st.q, st.kind === 'text' ? st.to : (st.kind === 'item' ? st.to : +st.to)); Editor.save(); Editor.draw(); toast(`${n}か所 置きかえました`); st.q = st.to; again(); });
  };
  };
  render(); const f0 = $('.fq', body); if (f0 && f0.tagName === 'INPUT') setTimeout(() => f0.focus(), 50);
};
// ワールドの地図: マップどうしが「場所移動」で どう つながっているかを 1まいの 図に (スタートの マップから じゅんに ならべる)
const mapLinks = P => {
  const L = new Map(), idx = new Map(P.maps.map((m, i) => [m.id, i]));
  const walk = (cmds, from) => (cmds || []).forEach(c => { if (!c || typeof c !== 'object') return; if (c.c === 'move' && idx.has(c.map) && idx.get(c.map) !== from) { const k = from + '>' + idx.get(c.map); L.set(k, (L.get(k) || 0) + 1); } for (const v of Object.values(c)) if (Array.isArray(v)) v.forEach(x => Array.isArray(x) ? walk(x, from) : x && typeof x === 'object' && x.c ? walk([x], from) : 0); });
  P.maps.forEach((m, i) => [...(m.events || []), ...(m.mevs || [])].forEach(e => (e.pages || []).forEach(pg => walk(pg.cmds, i))));
  return [...L.keys()].map(k => k.split('>').map(Number));
};
const worldLayout = P => {
  const n = P.maps.length, links = mapLinks(P), adj = P.maps.map(() => new Set()); links.forEach(([a, b]) => { adj[a].add(b); adj[b].add(a); });
  const s0 = Math.max(0, P.maps.findIndex(m => m.id === P.start.map)), dep = Array(n).fill(-1), q = [s0]; dep[s0] = 0;
  while (q.length) { const a = q.shift(); for (const b of adj[a]) if (dep[b] < 0) { dep[b] = dep[a] + 1; q.push(b); } }
  const md = Math.max(0, ...dep), rows = [], pos = [];
  for (let i = 0; i < n; i++) { const col = dep[i] < 0 ? md + 1 : dep[i]; rows[col] = (rows[col] || 0) + 1; pos[i] = { col, row: rows[col] - 1, lost: dep[i] < 0 }; }
  return { pos, links, cols: rows.length, rmax: Math.max(1, ...rows.filter(Boolean)) };
};
const worldMap = P => {
  const { pos, links, cols, rmax } = worldLayout(P), BW = 150, BH = 120, GX = 70, GY = 34, W0 = cols * (BW + GX) + 20, H0 = rmax * (BH + GY) + 20;
  const body = h(`<div><p class="note">マップを タップすると ひらきます。線は「場所移動」の つながり (→ の むきに いける)。${pos.some(p => p.lost) ? ' いちばん右の 列は どこからも いけない マップです。' : ''}</p><div class="wmap"><div class="wbox"><canvas></canvas></div></div></div>`);
  const cv = $('canvas', body), wl = $('.wbox', body), K = 2; cv.width = W0 * K; cv.height = H0 * K; cv.style.width = W0 + 'px'; cv.style.height = H0 + 'px';
  const c = cv.getContext('2d'); c.scale(K, K); const box = i => ({ x: 10 + pos[i].col * (BW + GX), y: 10 + pos[i].row * (BH + GY) });
  c.fillStyle = '#1b1d2b'; c.fillRect(0, 0, W0, H0);
  const two = new Set(links.map(([a, b]) => a + '>' + b));
  links.forEach(([a, b]) => { if (two.has(b + '>' + a) && a > b) return; const A = box(a), B = box(b), ax = A.x + BW / 2, ay = A.y + BH / 2, bx = B.x + BW / 2, by = B.y + BH / 2, both = two.has(b + '>' + a);
    c.strokeStyle = both ? '#ffd166' : '#7ad8ff'; c.lineWidth = 2; c.beginPath(); c.moveTo(ax, ay); c.lineTo(bx, by); c.stroke();
    const arr = (x0, y0, x1, y1) => { const an = Math.atan2(y1 - y0, x1 - x0), d = Math.hypot(x1 - x0, y1 - y0), t = Math.max(0.5, 1 - 70 / Math.max(1, d)), mx = x0 + (x1 - x0) * t, my = y0 + (y1 - y0) * t; c.fillStyle = c.strokeStyle; c.beginPath(); c.moveTo(mx, my); c.lineTo(mx - 10 * Math.cos(an - 0.45), my - 10 * Math.sin(an - 0.45)); c.lineTo(mx - 10 * Math.cos(an + 0.45), my - 10 * Math.sin(an + 0.45)); c.fill(); };
    arr(ax, ay, bx, by); if (both) arr(bx, by, ax, ay); });
  P.maps.forEach((m, i) => { const { x, y } = box(i), th = mkc(m.w * 16, m.h * 16); drawMapTo(th.getContext('2d'), m, P); const k = Math.min((BW - 12) / th.width, (BH - 34) / th.height), tw = th.width * k, thh = th.height * k;
    c.fillStyle = m === Editor.m ? '#3a3f66' : '#262a40'; c.strokeStyle = m.id === P.start.map ? '#ffd166' : '#5a6090'; c.lineWidth = 2; c.beginPath(); c.roundRect(x, y, BW, BH, 10); c.fill(); c.stroke();
    c.imageSmoothingEnabled = true; c.drawImage(th, x + (BW - tw) / 2, y + 6 + (BH - 34 - thh) / 2, tw, thh);
    wl.append(h(`<div class="wlab" style="left:${x}px;top:${y + BH - 30}px;width:${BW}px"><b>${m.id === P.start.map ? '🏁 ' : ''}${esc(m.name)}</b><small>${m.w}×${m.h}・イベント ${m.events.length}${(() => { const b = mapBal(P, m.enc); return b ? `・目安 Lv${b.lv}` : ''; })()}</small></div>`)); });
  const s = sheet({ title: '🗺 ワールドの地図', body, full: true });
  cv.onclick = e => { const r = cv.getBoundingClientRect(), mx = e.clientX - r.left, my = e.clientY - r.top; const i = P.maps.findIndex((m, j) => { const b = box(j); return mx >= b.x && mx <= b.x + BW && my >= b.y && my <= b.y + BH; }); if (i < 0) return; Editor.m = P.maps[i]; Editor.maps(); Editor.fit(true); s.close(); };
};
// マップのイベント (人や物では ない・場所なし): マップに 入ったら じどうで / 並列処理
const mapEvSheet = (P, m) => {
  m.mevs = m.mevs || [];
  const body = h('<div><p class="note">人や 物では ない、マップ そのものの イベントです。マップに 入ったら じどうで 始まる 会話や 演出、ずっと うごく しかけ などに つかいます。</p><div class="list mevl"></div><button class="btn pri" id="mevAdd">＋ マップの イベントを つくる</button></div>');
  const s = sheet({ title: `🎬 ${m.name} の マップのイベント`, body, full: true });
  const trigN = t => (MTRIGS.find(x => x[0] === t) || ['', ''])[1];
  const list = () => { const L = $('.mevl', body); L.innerHTML = m.mevs.length ? '' : '<p class="note">まだ ありません</p>';
    m.mevs.forEach(ev => { const r = h(`<button class="li"><b>🎬 ${esc(ev.name || 'マップのイベント')}</b><small>${ev.pages.length}ページ・${esc(trigN(ev.pages[0].trig))}・${(ev.pages[0].cmds || []).length}この コマンド</small></button>`);
      r.onclick = () => editEvent(P, m, ev, res => { if (!res) return; Editor.snap(); if (res === 'delete') m.mevs.splice(m.mevs.indexOf(ev), 1); else Object.assign(ev, res); Editor.save(); list(); }); L.append(r); }); };
  $('#mevAdd', body).onclick = () => { const ev = { id: uid(), name: 'マップのイベント', mev: 1, x: -1, y: -1, pages: [pg({ spr: 'none', trig: 'auto', through: true, cmds: [] })] }; Editor.snap(); m.mevs.push(ev); Editor.save(); list(); editEvent(P, m, ev, res => { if (!res) return; if (res === 'delete') m.mevs.splice(m.mevs.indexOf(ev), 1); else Object.assign(ev, res); Editor.save(); list(); }); };
  list();
};
const drawMapTo = (c, m, P, o = {}) => {
  c.imageSmoothingEnabled = false; c.fillStyle = '#111'; c.fillRect(0, 0, m.w * 16, m.h * 16);
  for (let y = 0; y < m.h; y++) for (let x = 0; x < m.w; x++) { const a = tileAt0(m, x, y, 0); if (a) c.drawImage(a, x * 16, y * 16, 16, 16); const b = m.L1[y * m.w + x]; if (b && TILES[b]) c.drawImage(tileXY(b, x, y, 0), x * 16, y * 16, 16, 16); }
  if (o.events) m.events.forEach(ev => { const pg = ev.pages[0]; if (pg && pg.spr && pg.spr !== 'none') drawSprite(c, pg.spr, ev.x * 16, ev.y * 16, pg.dir || 0, 0, P); else { c.fillStyle = 'rgba(255,230,128,.45)'; c.fillRect(ev.x * 16 + 2, ev.y * 16 + 2, 12, 12); } });
};

/* ---------- イベントのコマンド ---------- */
const varOpts = (P, none = '(なし)') => [['', none], ...Array.from({ length: VARN(P) }, (_, i) => [i + 1, `${i + 1}: ${(P.varNames || {})[i + 1] || '変数' + (i + 1)}`]), ['new', '＋ あたらしい 変数を つくる…']];
const renameSV = async (P, kind, n) => { if (!n) { toast(kind === 'sw' ? 'さきに スイッチを えらんでね' : 'さきに 変数を えらんでね'); return false; } const nm = kind === 'sw' ? (P.swNames = P.swNames || {}) : (P.varNames = P.varNames || {}); const def = (kind === 'sw' ? 'スイッチ' : '変数') + n;
  const v = await prompt2(`${kind === 'sw' ? 'スイッチ' : '変数'} ${n} の 名前`, nm[n] || ''); if (v == null) return false; if (v.trim()) nm[n] = v.trim(); else delete nm[n]; Editor.save(); toast(`${n}: ${nm[n] || def} に しました`); return true; };
const svBtn = (P, kind, getN, after) => { const b = h('<button class="btn sm" title="名前を かえる">✏️</button>'); b.onclick = async e => { e.preventDefault(); if (await renameSV(P, kind, getN())) after(); }; return b; };
const newVar = async P => { const name = await prompt2('あたらしい 変数の 名前', ''); if (name == null) return 0; P.varNames = P.varNames || {}; let n = 1; while (n <= VARN(P) && P.varNames[n]) n++; if (n > VARN(P)) P.varN = n; P.varNames[n] = name || '変数' + n; Editor.save(); toast(`変数 ${n}「${P.varNames[n]}」を つくりました`); return n; };
const varName = (P, n) => (n ? `[${n}] ${(P.varNames || {})[n] || '変数' + n}` : '(変数未設定)');
const VAR_OPS = [['set', '= にする'], ['add', '+ たす'], ['sub', '- ひく'], ['mul', '× かける'], ['div', '÷ わる'], ['mod', '% わった あまり']];
const VAR_SRC = [['num', '数字'], ['rand', 'ランダムな数'], ['var', 'ほかの変数'], ['gold', 'お金'], ['item', 'アイテムの数'], ['steps', '歩いた歩数'], ['lv', '先頭の仲間の レベル'], ['party', '仲間の人数'], ['px', '主人公の よこ (X)'], ['py', '主人公の たて (Y)'], ['timer', 'タイマーの のこり秒']];
const SELFK = [['A', 'A'], ['B', 'B'], ['C', 'C'], ['D', 'D']];
const STATK = [['hp', 'さいだいHP'], ['mp', 'さいだいMP'], ['atk', 'こうげき'], ['def', 'ぼうぎょ'], ['spd', 'すばやさ'], ['mat', '魔力'], ['mdf', '魔力防御']];
const TINTK = [['normal', 'ふつう'], ['night', '夜'], ['evening', '夕方'], ['sepia', 'セピア (むかし)'], ['dark', 'くらい'], ['red', '赤い (きけん)']];
const REQ_C = [['item', 'アイテムを あつめて とどける'], ['kill', 'モンスターを たおす'], ['sw', 'スイッチが ONに なる'], ['none', 'イベントで きめる (「クエスト」コマンドの たっせい)']];
const reqTxt = (P, r) => r.wanted && r.c === 'kill' ? `🎯 手配: ${(P.enemies.find(e => e.id === r.en) || { name: '？' }).name} (賞金 ${r.gold | 0})` : r.c === 'item' ? `${(P.items.find(i => i.id === r.it) || { name: '？' }).name}を ${r.n || 1}こ` : r.c === 'kill' ? `${(P.enemies.find(e => e.id === r.en) || { name: '？' }).name}を ${r.n || 1}たい` : (REQ_C.find(c => c[0] === r.c) || ['', ''])[1];
const QOPS = [['add', 'うける'], ['done', 'たっせい'], ['del', 'けす']];
const QSTATE = [['done', 'たっせいした'], ['doing', 'うけていて まだ'], ['none', 'まだ うけていない']];
const WEATHERK = [['none', 'なし'], ['rain', '雨'], ['storm', 'あらし'], ['snow', '雪']];
const MTRIGS = [['auto', 'マップに 入ったら じどうで (1回)'], ['para', '並列処理 (マップに いる あいだ ずっと くりかえす)']];
const TRIGS = [['talk', 'Aボタンで しらべる'], ['touch', '主人公から ふれたら'], ['evtouch', 'イベントから ふれたら'], ['auto', 'マップに 入ったら じどうで'], ['para', '並列処理 (ずっと くりかえす)']];
const MTYPES = [['', 'うごかない'], ['rand', 'うろうろ'], ['chase', '主人公に ちかづく'], ['flee', '主人公から にげる'], ['route', 'きめた ルートを くりかえす']];
const LV5 = [[1, '1 とても おそい'], [2, '2 おそい'], [3, '3 ふつう'], [4, '4 はやい'], [5, '5 とても はやい']];
const FQ5 = [[1, '1 とても すくない'], [2, '2 すくない'], [3, '3 ふつう'], [4, '4 おおい'], [5, '5 とても おおい']];
const PRIS = [['below', '主人公の 下 (ふめる)'], ['same', '主人公と おなじ (ぶつかる)'], ['above', '主人公の 上 (くぐれる)']];
const VCMP = [['ge', '≧ 以上'], ['le', '≦ 以下'], ['eq', '= おなじ'], ['ne', '≠ ちがう'], ['gt', '> より大きい'], ['lt', '< より小さい']];
const RSTEP = { U: ['⬆', 'うえへ'], D: ['⬇', 'したへ'], L: ['⬅', 'ひだりへ'], R: ['➡', 'みぎへ'], F: ['⏫', '1歩まえ'], u: ['△', 'うえを むく'], d: ['▽', 'したを むく'], l: ['◁', 'ひだりを むく'], r: ['▷', 'みぎを むく'], T: ['👀', '主人公を みる'], W: ['💤', 'すこし まつ'] };
const CMD_GROUPS = [['会話・表示', ['msg', 'choice', 'num', 'pic', 'fade', 'tint', 'weather', 'flash', 'shake', 'anim', 'wait', 'se', 'bgm']], ['すすみ方', ['if', 'loop', 'break', 'label', 'jump', 'exit', 'common', 'sw', 'self', 'var', 'timer', 'memo']], ['ゲーム', ['quest', 'board', 'tavern', 'item', 'gold', 'join', 'leave', 'job', 'awake', 'uncurse', 'craft', 'cook', 'mini', 'warpreg', 'warp', 'fish', 'hilo', 'arena', 'heal', 'hp', 'stat', 'lv', 'battle', 'shop', 'inn', 'save']], ['マップ・移動', ['move', 'evpos', 'route', 'face', 'erase']], ['おわり', ['end', 'gameover']]];
const CMDS = {
  var: { n: '変数', i: '🔢', f: [{ k: 'n', t: 'var', l: '変数' }, { k: 'op', t: 'sel', l: 'どうする', opts: VAR_OPS }, { k: 'src', t: 'sel', l: 'なにを', opts: VAR_SRC }, { k: 'a', t: 'num', l: c => c.src === 'rand' ? 'いちばん 小さい数' : '数字', when: c => !c.src || c.src === 'num' || c.src === 'rand' }, { k: 'b', t: 'num', l: 'いちばん 大きい数', when: c => c.src === 'rand' }, { k: 'vn', t: 'var', l: 'ほかの変数', when: c => c.src === 'var' }, { k: 'id', t: 'item', l: 'アイテム', when: c => c.src === 'item' }], note: 'せりふに {変数1} と書くと、変数1の 数が 表示されます。', d: () => ({ n: 1, op: 'set', src: 'num', a: 0 }), s: (c, P) => `${varName(P, c.n)} ${(VAR_OPS.find(x => x[0] === (c.op || 'set')) || ['', '='])[1].split(' ')[0]} ${c.src === 'rand' ? `ランダム(${c.a | 0}〜${c.b | 0})` : c.src === 'var' ? varName(P, c.vn) : c.src === 'item' ? nm(P.items, c.id) + 'の数' : c.src && c.src !== 'num' ? (VAR_SRC.find(x => x[0] === c.src) || ['', ''])[1] : c.a | 0}` },
  loop: { n: 'くりかえし', i: '🔁', f: [], d: () => ({ br: [[]] }), s: () => '「くりかえしを ぬける」まで くりかえす', br: () => ['くりかえす 中身'] },
  break: { n: 'くりかえしを ぬける', i: '⏹', f: [], d: () => ({}), s: () => 'いちばん ちかい くりかえしを おわる' },
  exit: { n: 'イベントを おわる', i: '🛑', f: [], d: () => ({}), s: () => 'ここで このイベントを おしまいにする' },
  common: { n: 'コモンイベント', i: '⚙️', f: [{ k: 'id', t: 'sel', l: 'よびだす コモンイベント', opts: () => [['', '(えらぶ)'], ...(Editor.P.commons || []).map(c => [c.id, c.name])] }], note: 'コモンイベントは 「データ」→「コモン」で 作れます。', d: P => ({ id: ((P.commons || [])[0] || {}).id || '' }), s: (c, P) => nm(P.commons || [], c.id) + ' を よびだす' },
  fade: { n: 'フェード', i: '🌓', f: [{ k: 'k', t: 'sel', l: 'どうする', opts: [['out', 'フェードアウト (くらくする)'], ['in', 'フェードイン (あかるくする)']] }], d: () => ({ k: 'out' }), s: c => c.k === 'in' ? '画面を あかるく もどす' : '画面を くらくする' },
  pic: { n: 'ピクチャ', i: '🖼', f: [{ k: 'k', t: 'sel', l: 'どうする', opts: [['show', '画像を 表示する'], ['hide', '画像を けす']] }, { k: 'img', t: 'pic', l: '画像', when: c => c.k !== 'hide' }], d: () => ({ k: 'show', img: '' }), s: c => c.k === 'hide' ? '画像を けす' : c.img ? '画像を 表示する' : '(画像を えらんでね)' },
  route: { n: '移動ルート', i: '👣', f: [{ k: 'who', t: 'sel', l: 'うごかすのは', opts: () => [['this', 'このイベント'], ['player', '主人公'], ...((Editor.m && Editor.m.events) || []).map(e => ['ev:' + e.id, 'イベント: ' + (e.name || '?')])] }, { k: 'steps', t: 'route', l: 'うごき (タップで 追加)' }, { k: 'wait', t: 'bool', l: 'うごき おわるまで まつ' }, { k: 'skip', t: 'bool', l: 'すすめない時は とばす' }], d: () => ({ who: 'this', steps: [], wait: true, skip: true }), s: c => `${c.who === 'player' ? '主人公' : c.who && c.who.startsWith('ev:') ? 'ほかのイベント' : 'このイベント'}: ${(c.steps || []).map(s => (RSTEP[s] || ['?'])[0]).join('') || '(なし)'}` },
  lv: { n: 'レベルアップ', i: '⬆️', f: [{ k: 'a', t: 'actor', l: '仲間 (えらばないと 全員)' }, { k: 'n', t: 'num', l: 'あげる レベル', min: 1, max: 98 }], d: () => ({ a: '', n: 1 }), s: (c, P) => `${c.a ? nm(P.actors, c.a) : 'みんな'}の レベルを ${c.n || 1} あげる` },
  msg: { n: '会話', i: '💬', f: [{ k: 'face', t: 'msgFace', l: '顔' }, { k: 'ex', t: 'msgEx', l: '表情' }, { k: 'name', t: 'text', l: '話す人の名前', ph: 'なくてもOK' }, { k: 'text', t: 'area', l: 'せりふ', ph: '{主人公} と書くと 主人公の名前になります', rows: 4, ic: 1 }], d: () => ({ name: '', text: '' }), s: c => `${c.face && c.face !== '-' ? '🙂 ' : ''}${c.ex ? '(' + EXN[c.ex] + ') ' : ''}${c.name ? c.name + '「' : '「'}${(c.text || '').replace(/\n/g, ' ').slice(0, 30)}」` },
  choice: { n: 'はい/いいえ', i: '❓', f: [{ k: 'q', t: 'area', l: '問いかけ(なくてもOK)', rows: 2, ic: 1 }, { k: 'opts', t: 'opts', l: 'せんたくし' }], d: () => ({ q: '', opts: ['はい', 'いいえ'], br: [[], []] }), s: c => `${c.q ? c.q.slice(0, 16) + ' ' : ''}[${(c.opts || []).join(' / ')}]`, br: c => (c.opts || []).map(o => `「${o}」のとき`) },
  if: { n: 'もしも…', i: '🔀', f: [{ k: 'k', t: 'sel', l: 'しらべること', opts: [['sw', 'スイッチ'], ['var', '変数'], ['self', 'セルフスイッチ'], ['item', 'アイテムを もっている'], ['gold', 'お金が ある'], ['party', '仲間に いる'], ['rand', '確率 (運だめし)'], ['dir', '主人公の むき'], ['timer', 'タイマーが うごいている'], ['quest', 'クエスト']] }, { k: 'vn', t: 'var', l: '変数', when: c => c.k === 'var' }, { k: 'sk', t: 'sel', l: 'セルフスイッチ', opts: SELFK, when: c => c.k === 'self' }, { k: 'cmp', t: 'sel', l: 'くらべ方', opts: [['eq', '= おなじ'], ['ne', '≠ ちがう'], ['ge', '≧ 以上'], ['le', '≦ 以下'], ['gt', '> より大きい'], ['lt', '< より小さい']], when: c => c.k === 'var' }, { k: 'val', t: 'num', l: 'くらべる数', when: c => c.k === 'var' }, { k: 'pct', t: 'num', l: '何% で そうなる', min: 0, max: 100, when: c => c.k === 'rand' }, { k: 'dir', t: 'sel', l: 'むき', opts: DIRS.slice(1), numv: 1, when: c => c.k === 'dir' }, { k: 'n', t: 'sw', l: 'スイッチ', when: c => c.k === 'sw' }, { k: 'on', t: 'bool', l: 'ONのとき (チェックなしで OFFのとき)', when: c => c.k === 'sw' || c.k === 'self' }, { k: 'id', t: 'item', l: 'アイテム', when: c => c.k === 'item' }, { k: 'n', t: 'num', l: 'いくら以上', min: 0, when: c => c.k === 'gold' }, { k: 'a', t: 'actor', l: '仲間', when: c => c.k === 'party' }, { k: 'qn', t: 'text', l: 'クエストの 名前', when: c => c.k === 'quest' }, { k: 'qs', t: 'sel', l: 'ようす', opts: QSTATE, when: c => c.k === 'quest' }], d: () => ({ k: 'sw', n: 1, on: true, br: [[], []] }), s: (c, P) => c.k === 'var' ? `${varName(P, c.vn)} ${({ eq: '=', ne: '≠', ge: '≧', le: '≦', gt: '>', lt: '<' })[c.cmp || 'eq']} ${c.val | 0}？` : c.k === 'self' ? `セルフスイッチ${c.sk || 'A'}が ${c.on !== false ? 'ON' : 'OFF'}？` : c.k === 'timer' ? 'タイマーが うごいている？' : c.k === 'rand' ? `${c.pct | 0}% の 確率で？` : c.k === 'dir' ? `主人公が ${(DIRS.find(x => +x[0] === (c.dir | 0)) || ['', '?'])[1]} むき？` : c.k === 'item' ? `${nm(P.items, c.id)}を もっている？` : c.k === 'gold' ? `お金が ${c.n}G 以上？` : c.k === 'party' ? `${nm(P.actors, c.a)}が 仲間？` : c.k === 'quest' ? `クエスト「${c.qn || ''}」が ${(QSTATE.find(x => x[0] === (c.qs || 'done')) || QSTATE[0])[1]}？` : `${swName(P, c.n)} が ${c.on !== false ? 'ON' : 'OFF'}？`, br: () => ['そうなら', 'ちがったら'] },
  item: { n: 'アイテム', i: '🎁', f: [{ k: 'id', t: 'item', l: 'アイテム' }, { k: 'n', t: 'num', l: 'かず (マイナスで へらす)' }], d: P => ({ id: (P.items[0] || {}).id, n: 1 }), s: (c, P) => `${nm(P.items, c.id)} ${c.n >= 0 ? '+' : ''}${c.n}` },
  gold: { n: 'お金', i: '💰', f: [{ k: 'n', t: 'num', l: 'ゴールド (マイナスで へらす)' }], d: () => ({ n: 50 }), s: c => `${c.n >= 0 ? '+' : ''}${c.n} G` },
  move: { n: '場所移動', i: '🚪', f: [{ k: 'pos', t: 'pos', l: 'いく場所' }, { k: 'dir', t: 'sel', l: 'むき', opts: DIRS, numv: 1 }], d: P => ({ map: P.maps[0].id, x: 0, y: 0, dir: '' }), s: (c, P) => `${nm(P.maps, c.map)} (${c.x}, ${c.y})` },
  battle: { n: '戦闘', i: '⚔️', f: [{ k: 'en', t: 'enemies', l: 'でてくる敵' }, { k: 'boss', t: 'bool', l: 'ボス戦 (にげられない・ボスの曲)' }, { k: 'noEsc', t: 'bool', l: 'にげられない' }, { k: 'noJoin', t: 'bool', l: '敵が 仲間に ならない' }, { k: 'cont', t: 'bool', l: '負けても ゲームオーバーにしない' }, { k: 'bg', t: 'bbgsel', l: '背景', opts: [['', 'マップの設定'], ...BBGS] }, { k: 'bgm', t: 'bgmsel', l: 'BGM', opts: [['', 'いつもの (マップの設定・ボス戦は ボスの曲)'], ...BGMS] }, { k: 'lv', t: 'num', l: '敵の レベル (0 = 敵の設定のまま)', min: 0, max: 99 }], d: P => ({ en: [(P.enemies[0] || {}).id].filter(Boolean), boss: false }), s: (c, P) => (c.en || []).map(id => nm(P.enemies, id)).join('・') + (c.boss ? ' (ボス)' : '') },
  shop: { n: 'お店', i: '🏪', f: [{ k: 'items', t: 'itemsM', l: '売るもの' }], d: P => ({ items: P.items.filter(i => i.kind !== 'key').slice(0, 4).map(i => i.id) }), s: (c, P) => (c.items || []).map(id => nm(P.items, id)).join('・') },
  inn: { n: '宿屋', i: '🛏', f: [{ k: 'price', t: 'num', l: 'ねだん', min: 0 }], d: () => ({ price: 10 }), s: c => `${c.price}G` },
  sw: { n: 'スイッチ', i: '🔘', f: [{ k: 'n', t: 'sw', l: 'スイッチ', none: '(えらぶ)' }, { k: 'on', t: 'bool', l: 'ONにする (チェックなしで OFF)' }], d: () => ({ n: 1, on: true }), s: (c, P) => `${swName(P, c.n)} を ${c.on ? 'ON' : 'OFF'}`, note: 'スイッチは「イベントのページ」の条件に つかえます。' },
  self: { n: 'セルフスイッチ', i: '🔸', f: [{ k: 'k', t: 'sel', l: 'セルフスイッチ', opts: SELFK }, { k: 'on', t: 'bool', l: 'ONにする' }], note: 'このイベントだけの スイッチです。A〜D の 4つ あります。', d: () => ({ k: 'A', on: true }), s: c => `セルフスイッチ${c.k || 'A'} を ${c.on ? 'ON' : 'OFF'}` },
  label: { n: 'ラベル', i: '🏷', f: [{ k: 'name', t: 'text', l: 'ラベルの 名前' }], note: '「ラベルへ ジャンプ」で ここに とべます。', d: () => ({ name: 'ここ' }), s: c => `🏷 ${c.name || ''}` },
  jump: { n: 'ラベルへ ジャンプ', i: '↪️', f: [{ k: 'name', t: 'text', l: 'とびさきの ラベルの 名前' }], note: 'おなじ ならびの 中に ある ラベルへ とびます。', d: () => ({ name: 'ここ' }), s: c => `「${c.name || ''}」へ とぶ` },
  memo: { n: 'メモ', i: '📝', f: [{ k: 'text', t: 'area', l: 'メモ (ゲームには でません)' }], d: () => ({ text: '' }), s: c => '📝 ' + (c.text || '').replace(/\n/g, ' ').slice(0, 30) },
  timer: { n: 'タイマー', i: '⏱', f: [{ k: 'k', t: 'sel', l: 'どうする', opts: [['start', 'スタート'], ['stop', 'とめる']] }, { k: 't', t: 'num', l: '秒', min: 1, max: 5999, when: c => c.k !== 'stop' }, { k: 'sw', t: 'sw', l: '0に なったら ONにする スイッチ', none: '(なし)', when: c => c.k !== 'stop' }], note: '画面の 右上に のこり時間が でます。', d: () => ({ k: 'start', t: 60, sw: 0 }), s: (c, P) => c.k === 'stop' ? 'タイマーを とめる' : `${c.t | 0}秒 → ${c.sw ? swName(P, c.sw) + ' を ON' : '(なし)'}` },
  num: { n: '数の入力', i: '🔢', f: [{ k: 'n', t: 'var', l: '入れた数を しまう 変数' }, { k: 'd', t: 'num', l: 'けた数', min: 1, max: 6 }], note: 'うえ・した で 数字、ひだり・みぎ で けたを かえて、決定で おわり。', d: () => ({ n: 1, d: 2 }), s: (c, P) => `${c.d || 2}けた → ${varName(P, c.n)}` },
  tint: { n: '画面の色', i: '🎨', f: [{ k: 'k', t: 'sel', l: '色', opts: TINTK }], d: () => ({ k: 'night' }), s: c => (TINTK.find(x => x[0] === c.k) || ['', ''])[1] + ' に する' },
  tavern: { n: 'なかまの 酒場', i: '🍺', note: '5人めからの なかまは ここに あずけられる。くわえる・あずける が できる', f: [], d: () => ({}), s: () => 'なかまを くわえる・あずける' },
  quest: { n: 'クエスト', i: '📜', f: [{ k: 'op', t: 'sel', l: 'すること', opts: QOPS }, { k: 'name', t: 'text', l: 'クエストの 名前' }, { k: 'desc', t: 'area', l: 'せつめい (メニューに 出る)', when: c => c.op === 'add' }, { k: 'show', t: 'bool', l: 'おしらせを 出す', when: c => c.op !== 'del' }], d: () => ({ op: 'add', name: '', desc: '', show: true }), s: c => `${(QOPS.find(x => x[0] === c.op) || QOPS[0])[1]}: ${c.name || '(名前なし)'}` },
  weather: { n: '天気', i: '🌧', f: [{ k: 'k', t: 'sel', l: '天気', opts: WEATHERK }], d: () => ({ k: 'rain' }), s: c => (WEATHERK.find(x => x[0] === c.k) || ['', ''])[1] },
  hp: { n: 'HP・MPを かえる', i: '💗', f: [{ k: 'a', t: 'actor', l: '仲間 (えらばないと 全員)' }, { k: 'k', t: 'sel', l: 'どれ', opts: [['hp', 'HP'], ['mp', 'MP']] }, { k: 'n', t: 'num', l: 'ふやす数 (マイナスで へらす)' }, { k: 'kill', t: 'bool', l: 'HPが 0に なっても いい (たおれる)', when: c => c.k !== 'mp' }], d: () => ({ a: '', k: 'hp', n: -10 }), s: (c, P) => `${c.a ? nm(P.actors, c.a) : 'みんな'}の ${c.k === 'mp' ? 'MP' : 'HP'} ${(c.n | 0) >= 0 ? '+' : ''}${c.n | 0}` },
  stat: { n: 'つよさを かえる', i: '💪', f: [{ k: 'a', t: 'actor', l: '仲間 (えらばないと 全員)' }, { k: 'k', t: 'sel', l: 'どれ', opts: STATK }, { k: 'n', t: 'num', l: 'あげる数 (マイナスで さげる)' }, { k: 'show', t: 'bool', l: 'メッセージを だす' }], d: () => ({ a: '', k: 'atk', n: 5, show: true }), s: (c, P) => `${c.a ? nm(P.actors, c.a) : 'みんな'}の ${(STATK.find(x => x[0] === c.k) || ['', ''])[1]} ${(c.n | 0) >= 0 ? '+' : ''}${c.n | 0}` },
  anim: { n: 'エフェクト', i: '✨', note: 'キャラの 上に エフェクトを 出す', f: [{ k: 'who', t: 'sel', l: 'だれの 上に', opts: () => [['this', 'このイベント'], ['player', '主人公'], ...((Editor.m && Editor.m.events) || []).map(e => ['ev:' + e.id, 'イベント: ' + (e.name || '?')])] }, { k: 'fx', t: 'fxsel', l: 'エフェクト', opts: FXS }, { k: 'big', t: 'bool', l: '大きく 出す' }, { k: 'snd', t: 'bool', l: 'あう 音も ならす' }, { k: 'wait', t: 'bool', l: 'おわるまで まつ' }], d: () => ({ who: 'player', fx: 'loot1', big: false, snd: true, wait: true }), s: c => `${c.who === 'player' ? '主人公' : c.who === 'this' ? 'このイベント' : 'イベント'}に ${(FXS.find(x => x[0] === c.fx) || [0, '?'])[1]}` },
  evpos: { n: 'イベントの 場所', i: '📌', f: [{ k: 'who', t: 'sel', l: 'うごかすのは', opts: () => [['this', 'このイベント'], ['player', '主人公'], ...((Editor.m && Editor.m.events) || []).map(e => ['ev:' + e.id, 'イベント: ' + (e.name || '?')])] }, { k: 'how', t: 'sel', l: 'どこへ', opts: [['xy', 'このマップの 場所'], ['front', '主人公の 目の前']] }, { k: 'x', t: 'num', l: 'X (よこ)', min: 0, when: c => c.how !== 'front' }, { k: 'y', t: 'num', l: 'Y (たて)', min: 0, when: c => c.how !== 'front' }, { k: 'dir', t: 'sel', l: 'むき', opts: DIRS, numv: 1 }], note: 'おなじ マップの 中で すぐに ワープします。場所は マップの マスの 番号です。', d: () => ({ who: 'this', how: 'xy', x: 0, y: 0, dir: '' }), s: c => `${c.who === 'player' ? '主人公' : c.who && c.who.startsWith('ev:') ? 'ほかのイベント' : 'このイベント'} → ${c.how === 'front' ? '主人公の 目の前' : `(${c.x | 0}, ${c.y | 0})`}` },
  join: { n: '仲間がふえる', i: '🤝', f: [{ k: 'a', t: 'member', l: '仲間 (キャラ または モンスター)' }, { k: 'lv', t: 'num', l: 'レベル (0で はじめの レベル)', min: 0, max: 99 }], note: '「仲間に できる スイッチ」が OFF の キャラ・モンスターは くわわりません。', d: P => ({ a: (P.actors[1] || P.actors[0] || {}).id, lv: 0 }), s: (c, P) => `${memName(P, c.a)} が 仲間に` },
  board: { n: '依頼の けいじばん', i: '📋', f: [{ k: 'title', t: 'text', l: 'けいじばんの 名前', ph: '例: ギルドの けいじばん' }, { k: 'rs', t: 'checks', l: 'はりだす 依頼 (えらばないと ぜんぶ)', opts: () => (Editor.P.reqs || []).map(r => [r.id, r.name]), empty: '「データ」→「📜 依頼」で 依頼を つくると えらべます' }], d: () => ({ title: '', rs: [] }), s: (c, P) => (c.title || '依頼の けいじばん') + ' : ' + ((c.rs || []).length ? c.rs.map(id => ((P.reqs || []).find(r => r.id === id) || { name: '？' }).name).join('・') : 'ぜんぶの 依頼') },
  craft: { n: '合成', i: '⚒️', f: [{ k: 'ids', t: 'checks', l: 'つくれる レシピ (えらばないと ぜんぶ)', opts: () => (Editor.P.recipes || []).map(r => [r.id, r.name || nm(Editor.P.items, r.out)]), empty: '「データ」→「合成」で レシピを つくると えらべます' }], d: () => ({ ids: [] }), s: (c, P) => (c.ids || []).length ? c.ids.map(id => { const r = (P.recipes || []).find(x => x.id === id); return r ? r.name || nm(P.items, r.out) : '?'; }).join('・') : 'ぜんぶの レシピ' },
  cook: { n: '料理', i: '🍳', f: [{ k: 'ids', t: 'checks', l: 'つくれる 料理 (合成の レシピから。えらばないと ぜんぶ)', opts: () => (Editor.P.recipes || []).map(r => [r.id, r.name || nm(Editor.P.items, r.out)]), empty: '「データ」→「合成」で レシピを つくると えらべます' }, { k: 'hard', t: 'sel', l: 'むずかしさ', opts: [[1, 'やさしい'], [2, 'ふつう'], [3, 'むずかしい']] }, { k: 'v', t: 'var', l: 'できばえ (0〜3) を しまう 変数 (なくても よい)' }], note: '火かげんの ゲージの みどりで A を 3かい。3かい ぜんぶで だいせいこう (2ばい)、0かいだと こげる。', d: () => ({ ids: [], hard: 1, v: 0 }), s: (c, P) => (c.ids || []).length ? c.ids.map(id => { const r = (P.recipes || []).find(x => x.id === id); return r ? r.name || nm(P.items, r.out) : '?'; }).join('・') : 'ぜんぶの レシピ' },
  mini: { n: 'ミニマップ', i: '🧭', f: [{ k: 'on', t: 'bool', l: 'ミニマップを 出す (チェックを はずすと かくす)' }], note: '「設定」で ミニマップを 出す ように している ときに、とちゅうで 出したり かくしたり します。', d: () => ({ on: true }), s: c => c.on ? '出す' : 'かくす' },
  fish: { n: '釣り', i: '🎣', f: [{ k: 'list', t: 'itemn', l: 'つれる もの (数が 大きいほど つれやすい)', unit: '', def: 10, max: 999, add: 'つれる ものを ふやす' }, { k: 'hard', t: 'sel', l: 'むずかしさ', opts: [[1, 'やさしい'], [2, 'ふつう'], [3, 'むずかしい']] }, { k: 'once', t: 'bool', l: '1かい だけ' }, { k: 'v', t: 'var', l: 'つれた 数を しまう 変数 (なくても よい)' }], note: 'A で なげて、「！」が でたら A、さいごに ゲージの みどりで A。', d: () => ({ list: [], hard: 1, v: 0 }), s: (c, P) => (c.list || []).map(q => nm(P.items, q.id)).join('・') || '(つれる もの なし)' },
  hilo: { n: 'ハイ＆ロー', i: '🃏', f: [{ k: 'max', t: 'num', l: 'なんれんしょうまで (からで 5)', min: 1, max: 10 }, { k: 'once', t: 'bool', l: '1かい だけ' }, { k: 'v', t: 'var', l: 'もうけた お金を しまう 変数 (なくても よい)' }], note: 'お金を かけて、つぎの カードが 大きいか 小さいかを あてる。あたるたびに 2ばい。', d: () => ({ v: 0 }), s: () => 'カードの 数を あてる あそび' },
  arena: { n: 'モンスター闘技場', i: '🏟', f: [{ k: 'en', t: 'enemies', l: 'でてくる モンスター (2ひき いじょう)' }, { k: 'once', t: 'bool', l: '1かい だけ' }, { k: 'v', t: 'var', l: 'あてた 数を しまう 変数 (なくても よい)' }], note: '2ひきの どちらが かつかに お金を かける。つよい ほうは ばいりつが ひくく なります。', d: () => ({ en: [], v: 0 }), s: (c, P) => (c.en || []).map(id => nm(P.enemies, id)).join('・') || '(モンスター なし)' },
  warpreg: { n: 'ワープ地点に とうろく', i: '📍', f: [{ k: 'n', t: 'text', l: '名前 (からで マップの 名前)' }], note: 'いま 主人公が いる 場所を ワープ先に とうろくします', d: () => ({ n: '' }), s: c => c.n || '(マップの 名前)' },
  warp: { n: 'ワープの メニュー', i: '🌀', f: [], d: () => ({}), s: () => 'とうろくした 場所を えらんで ワープ' },
  awake: { n: '覚醒・変身', i: '🌟', note: '名前・顔・歩く すがたが ずっと かわります。からの ところは そのまま。「もとの すがたに もどす」で 名前・顔・すがただけ もどります。',
    f: [{ k: 'a', t: 'sel', l: 'だれが', opts: () => [['', 'みんな'], ...Editor.P.actors.map(a => [a.id, a.name])] }, { k: 'undo', t: 'bool', l: 'もとの すがたに もどす' },
      { k: 'name', t: 'text', l: 'あたらしい 名前 (からで そのまま)', ph: '例: 光の勇者', when: c => !c.undo }, { k: 'face', t: 'face', l: 'あたらしい 顔 (えらばないと そのまま)', when: c => !c.undo }, { k: 'spr', t: 'spr', l: 'あたらしい 歩く すがた (「なし」の ままなら そのまま)', when: c => !c.undo },
      { k: 'tocls', t: 'sel', l: '職業', opts: () => [['', 'そのまま'], ...((Editor.P && Editor.P.classes) || []).map(c => [c.id, c.name])], when: c => !c.undo },
      { t: 'hdr', l: 'つよく なる (ずっと)', when: c => !c.undo }, { k: 'hp', t: 'num', l: 'さいだいHP +', min: -9999, max: 9999, when: c => !c.undo }, { k: 'mp', t: 'num', l: 'さいだいMP +', min: -9999, max: 9999, when: c => !c.undo }, { k: 'atk', t: 'num', l: 'こうげき +', min: -999, max: 999, when: c => !c.undo }, { k: 'def', t: 'num', l: 'ぼうぎょ +', min: -999, max: 999, when: c => !c.undo }, { k: 'spd', t: 'num', l: 'すばやさ +', min: -999, max: 999, when: c => !c.undo },
      { k: 'sks', t: 'skillsM', l: 'おぼえる わざ', when: c => !c.undo }, { k: 'heal', t: 'bool', l: 'HPと MPを 全回復' }, { k: 'show', t: 'bool', l: '光る 演出と メッセージを 出す' }, { k: 'text', t: 'text', l: 'メッセージ ({名前} = あたらしい 名前、{まえの名前})', ph: '{まえの名前}は {名前}に 覚醒した！' }],
    d: P => ({ a: (P.actors[0] || {}).id || '', undo: false, name: '', face: '', spr: '', tocls: '', hp: 0, mp: 0, atk: 0, def: 0, spd: 0, sks: [], heal: true, show: true, text: '' }),
    s: (c, P) => `${c.a ? nm(P.actors, c.a) : 'みんな'} が ${c.undo ? 'もとの すがたに もどる' : (c.name ? `「${c.name}」に ` : '') + '覚醒'}${!c.undo && (c.hp || c.atk || c.def || c.spd || c.mp) ? ' (つよく なる)' : ''}${!c.undo && (c.sks || []).length ? ` わざ${c.sks.length}こ` : ''}` },
  job: { n: '転職', i: '🎓', f: [{ k: 'a', t: 'sel', l: 'だれが', opts: () => [['', 'みんな'], ...Editor.P.actors.map(a => [a.id, a.name])] }, { k: 'cls', t: 'sel', l: 'あたらしい 職業', opts: clsOpts }, { k: 'reset', t: 'bool', l: 'レベルを 1に もどす' }], d: P => ({ a: (P.actors[0] || {}).id, cls: ((P.classes || [])[0] || {}).id || '' }), s: (c, P) => `${c.a ? nm(P.actors, c.a) : 'みんな'} が ${((P.classes || []).find(x => x.id === c.cls) || { name: 'なし' }).name} に 転職${c.reset ? ' (レベル1)' : ''}` },
  uncurse: { n: 'のろいを とく', i: '✨', f: [{ k: 'a', t: 'sel', l: 'だれの', opts: () => [['', 'みんな'], ...Editor.P.actors.map(a => [a.id, a.name])] }, { k: 'lose', t: 'bool', l: 'のろいの 装備は なくなる (しないと もちものに もどる)' }], d: () => ({ a: '' }), s: (c, P) => `${c.a ? nm(P.actors, c.a) : 'みんな'} の のろいを とく${c.lose ? ' (装備は なくなる)' : ''}` },
  leave: { n: '仲間がはなれる', i: '👋', f: [{ k: 'a', t: 'member', l: '仲間 (キャラ または モンスター)' }], d: P => ({ a: (P.actors[1] || {}).id }), s: (c, P) => `${memName(P, c.a)} が はなれる` },
  heal: { n: '全回復', i: '💖', f: [], d: () => ({}), s: () => 'みんなの HP・MP を まんたんに' },
  se: { n: '効果音', i: '🔔', f: [{ k: 's', t: 'sel', l: '音', opts: SES }], d: () => ({ s: 'chest' }), s: c => (SES.find(x => x[0] === c.s) || ['', c.s])[1] },
  bgm: { n: 'BGM', i: '🎵', f: [{ k: 's', t: 'bgmsel', l: '曲', opts: BGMS }], d: () => ({ s: 'town' }), s: c => (BGMS.find(x => x[0] === c.s) || ['', c.s])[1] },
  wait: { n: 'まつ', i: '⏳', f: [{ k: 't', t: 'num', l: '秒', min: 1, max: 30 }], d: () => ({ t: 1 }), s: c => `${c.t}秒` },
  erase: { n: 'きえる', i: '💨', f: [], d: () => ({}), s: () => 'このイベントを けす (マップに 入りなおすと もどる)' },
  face: { n: 'むき', i: '🧭', f: [{ k: 'dir', t: 'sel', l: 'むき', opts: DIRS.slice(1), numv: 1 }], d: () => ({ dir: 0 }), s: c => (DIRS.find(x => x[0] === c.dir) || ['', ''])[1] + 'を むく' },
  flash: { n: 'フラッシュ', i: '✨', f: [], d: () => ({}), s: () => '画面が ひかる' },
  shake: { n: 'ゆれる', i: '💥', f: [], d: () => ({}), s: () => '画面が ゆれる' },
  save: { n: 'セーブ', i: '📒', f: [], d: () => ({}), s: () => 'セーブするか きく' },
  end: { n: 'エンディング', i: '🏁', f: [{ k: 'text', t: 'area', l: 'さいごの ことば', rows: 4, ic: 1 }], d: () => ({ text: 'おしまい\n\nあそんでくれて ありがとう！' }), s: c => (c.text || '').replace(/\n/g, ' ').slice(0, 24) },
  gameover: { n: 'ゲームオーバー', i: '💀', f: [], d: () => ({}), s: () => 'ゲームオーバーにする' },
};
// 敵の「仲間に なったあと」の 欄: 戦闘で 仲間に なる か、イベントで つかっている (スイッチを 決めた) とき
const joinable = x => x.jr > 0 || !!x.jsw || !!x.onsw || !!x.jev;
const memName = (P, id) => (id && id[0] === '@' ? (e => (e ? e.jn || e.name : '(なし)'))(P.enemies.find(e => e.id === id.slice(1))) : nm(P.actors, id));
const nm = (L, id) => (L.find(x => x.id === id) || { name: '(なし)' }).name;
const swName = (P, n) => (n ? `[${n}] ${P.swNames[n] || 'スイッチ' + n}` : '(スイッチ未設定)');

const editCmd = (P, c, isNew) => new Promise(ok => {
  const D = CMDS[c.c]; if (!D.f.length) return ok(true);
  const w = clone(c); let done = false;
  const body = h('<div></div>'); body.append(Form(w, D.f, P)); if (D.note) body.append(h(`<p class="note">${esc(D.note)}</p>`));
  const s = sheet({ title: `${D.i} ${D.n}`, body, foot: `<button class="btn pri wide" id="cOk">OK</button>`, onClose: () => { if (!done) ok(false); } });
  $('#cOk', s).onclick = () => { Object.keys(c).forEach(k => delete c[k]); Object.assign(c, w); done = true; ok(true); s.close(); };
});
const pickCmd = () => new Promise(ok => {
  let done = false; const seen = new Set(CMD_GROUPS.flatMap(g => g[1])), groups = [...CMD_GROUPS, ['そのほか', Object.keys(CMDS).filter(k => !seen.has(k))]].filter(g => g[1].length); const body = h(`<div>${groups.map(([gn, ks]) => `<div class="sgrp">${esc(gn)}</div><div class="cgrid">${ks.filter(k => CMDS[k]).map(k => `<button class="cbtn" data-k="${k}"><span>${CMDS[k].i}</span>${esc(CMDS[k].n)}</button>`).join('')}</div>`).join('')}</div>`);
  const s = sheet({ title: 'なにをする？', body, full: true, onClose: () => { if (!done) ok(null); } });
  $$('[data-k]', body).forEach(b => (b.onclick = () => { done = true; ok(b.dataset.k); s.close(); }));
});
const CmdList = (P, list, onCh) => {
  const el = h('<div class="cmds"></div>');
  const render = (L, box, depth) => {
    L.forEach((c, i) => {
      const D = CMDS[c.c]; if (!D) return;
      const row = h(`<div class="crow" style="--d:${depth}"><span class="ci">${D.i}</span><div class="ct"><b>${esc(D.n)}</b><small>${esc(D.s(c, P))}</small></div><span class="cops"><button data-o="up" aria-label="うえへ">↑</button><button data-o="dn" aria-label="したへ">↓</button><button data-o="cp" aria-label="コピー">⧉</button><button data-o="del" aria-label="けす">✕</button></span></div>`);
      row.onclick = async e => {
        const o = e.target.closest('[data-o]');
        if (o) { e.stopPropagation(); const k = o.dataset.o; if (k === 'up' && i > 0) [L[i - 1], L[i]] = [L[i], L[i - 1]]; if (k === 'dn' && i < L.length - 1) [L[i + 1], L[i]] = [L[i], L[i + 1]]; if (k === 'cp') L.splice(i + 1, 0, clone(c)); if (k === 'del') L.splice(i, 1); redraw(); return; }
        if (await editCmd(P, c)) redraw();
      };
      box.append(row);
      if (D.br) { c.br = c.br || []; D.br(c).forEach((lab, j) => { c.br[j] = c.br[j] || []; box.append(h(`<div class="cbr" style="--d:${depth + 1}">▸ ${esc(lab)}</div>`)); render(c.br[j], box, depth + 1); }); box.append(h(`<div class="cbr end" style="--d:${depth + 1}">◂ ここまで</div>`)); }
    });
    const add = h(`<button class="cadd" style="--d:${depth}">＋ ${depth ? 'ここに' : ''}コマンドを追加</button>`);
    add.onclick = async () => { const k = await pickCmd(); if (!k) return; const c = { c: k, ...CMDS[k].d(P) }; if (CMDS[k].f.length && !(await editCmd(P, c, true))) return; L.push(c); redraw(); };
    box.append(add);
  };
  const redraw = () => { el.innerHTML = ''; render(list, el, 0); onCh && onCh(); };
  redraw(); return el;
};

/* ---------- 背景・BGM を 絵と 音で えらぶ ---------- */
// 戦闘の 背景の 見本を canvas に かく (色の 背景は engine.js の drawBattle と おなじ 形、絵の 背景は 絵を うめる)
const bbgThumb = (cv, k, P) => {
  const c = cv.getContext('2d'), W = cv.width, H = cv.height; c.clearRect(0, 0, W, H);
  if (!k) { c.fillStyle = '#3a3f55'; c.fillRect(0, 0, W, H); c.fillStyle = '#fffc'; c.font = `bold ${Math.round(H / 6)}px ${getComputedStyle(document.body).fontFamily || "sans-serif"}`; c.textAlign = 'center'; c.textBaseline = 'middle'; c.fillText('マップの 設定', W / 2, H / 2); if (document.fonts && !cv._fw) { cv._fw = 1; document.fonts.load(c.font, 'マップの 設定').then(() => bbgThumb(cv, k, P)).catch(() => {}); } return; }
  if (BBGI.some(a => a[0] === k)) { c.fillStyle = '#222'; c.fillRect(0, 0, W, H); const im = new Image(); im.onload = () => { const s = Math.max(W / im.width, H / im.height); c.drawImage(im, (W - im.width * s) / 2, (H - im.height * s) / 2, im.width * s, im.height * s); }; im.src = pcSrc('bg_' + k, P); return; }
  const B = (typeof ENG !== 'undefined' && ENG._bbg) || {}, g = B[k] || B.field || ['#7ec8f0', '#cfeefc', '#5cab3e', '#4c9832'], gy = H * 0.62;
  const gr = c.createLinearGradient(0, 0, 0, gy); gr.addColorStop(0, g[0]); gr.addColorStop(1, g[1]); c.fillStyle = gr; c.fillRect(0, 0, W, gy);
  c.fillStyle = g[2]; c.fillRect(0, gy - 2, W, H - gy + 2); c.fillStyle = g[3]; for (let i = 0; i < 6; i++) c.fillRect(0, gy + i * i * H / 90, W, Math.max(1, H / 90));
  if (k === 'night') { c.fillStyle = '#fff'; for (let i = 0; i < 24; i++) c.fillRect((i * 53) % W, (i * 31) % (gy - 4), 1, 1); }
};
// ---------- エフェクトの 見本 (120×120 の 中で、敵 (60, 50) に むけて えがく) ----------
const FXP_TY = 50, FXP_BY = 118;
const fxPrevLen = k => { const x = (k || '').replace(/^x:/, ''), t = FXT[x]; if (t) return t.n * 1000 / t.fps + (t.scene ? 0 : 400); if (FXS.some(s => s[0] === x)) { const im = fxImg(x); return im.naturalWidth && im.naturalWidth !== im.naturalHeight ? 1000 : 900; } return ENG.FXD[x] || 600; };
const fxPrevDraw = (cx, k, ms, S) => {
  cx.setTransform(1, 0, 0, 1, 0, 0); cx.clearRect(0, 0, S, S); cx.fillStyle = '#1c2340'; cx.fillRect(0, 0, S, S); const z = S / 120; cx.setTransform(z, 0, 0, z, 0, 0); cx.imageSmoothingEnabled = true;
  cx.fillStyle = 'rgba(255,255,255,0.1)'; cx.beginPath(); cx.ellipse(60, FXP_TY + 16, 18, 4, 0, 0, Math.PI * 2); cx.fill(); // 敵の かげ
  const txt = s => { cx.fillStyle = '#8890b0'; cx.font = '13px sans-serif'; cx.textAlign = 'center'; cx.fillText(s, 60, 64); };
  if (!k) return txt('じどう'); if (k === 'none') return txt('なし');
  const x = k.replace(/^x:/, ''), t = FXT[x], cell = (im, fr, cols, dx, dy, d) => { const w = im.naturalWidth / cols; cx.drawImage(im, (fr % cols) * w, Math.floor(fr / cols) * w, w, w, dx, dy, d, d); };
  if (t) {
    const im = fxImg(x); if (!im.complete || !im.naturalWidth) return; const i = Math.floor(ms / 1000 * t.fps);
    if (t.scene) { if (i >= t.n) return; const s = Math.max(0.15, Math.min(0.5, (FXP_BY - FXP_TY) / (540 - t.iy))), [x0, y0, L] = t.box; cell(im, i, 8, 60 + (x0 - 480) * s, FXP_TY + (y0 - t.iy) * s, L * s); return; }
    const hm = t.hit * 1000 / t.fps, hi = fxImg('hit3');
    if (ms >= hm && ms < hm + 600 && hi.complete && hi.naturalWidth) cell(hi, Math.floor((ms - hm) / 600 * 16), 4, 40, FXP_TY - 20, 40);
    if (i < t.n) { const pa = t.path, p = pa[Math.min(i, pa.length - 1)], ph = pa[Math.min(t.hit, pa.length - 1)], d = (t.sz || 90) * 0.22; cell(im, i, 8, 60 + (p[0] - 480) * 0.11 - d / 2, FXP_BY - (540 - p[1]) / Math.max(1, 540 - ph[1]) * (FXP_BY - FXP_TY) - d / 2, d); }
    return;
  }
  if (FXS.some(s => s[0] === x)) { const im = fxImg(x); if (!im.complete || !im.naturalWidth) return; const wd = im.naturalWidth !== im.naturalHeight, nf = wd ? 48 : 16, fr = Math.floor(ms / (wd ? 1000 : 900) * nf); if (fr < nf) cell(im, fr, wd ? 8 : 4, 18, FXP_TY - 38, 84); return; }
  if (ENG.FXD[x]) { const p = ms / ENG.FXD[x]; if (p < 1) { cx.save(); cx.scale(1.4, 1.4); ENG.dotFx(cx, x, 60 / 1.4, (FXP_TY + 4) / 1.4, p); cx.restore(); } return; }
  txt(x);
};
// 見本の 音 (戦闘と おなじ じゅんばん: うつ・なげる・ふる 音 → あたる 音)。atk = ぶきの こうげき
let fxSeT = [];
const fxPlaySE = (k, atk) => {
  fxSeT.forEach(clearTimeout); fxSeT = []; AU.unlock(); const at = (ms, n) => fxSeT.push(setTimeout(() => AU.se(n), ms));
  if (k === 'none') return; const x = (k || '').replace(/^x:/, ''), t = FXT[x];
  if (t) { if (t.scene) (t.shots || [0]).forEach(fr => at(fr * 1000 / t.fps, t.se)); else at(0, 'throw'); at(t.hit * 1000 / t.fps, 'hit'); return; }
  if (atk) { at(0, atkSE(k || 'slash') || 'swing'); at(200, 'hit'); return; }
  at(0, k ? fxSE(k) : 'magic');
};
// エフェクトを 見ながら えらぶ (おすと 音つきで うごく →「これに する」)
const pickFx = (opts, cur, atk) => new Promise(ok => {
  let done = false, sel = String(cur ?? '');
  const body = h(`<div class="fxpick">${opts.map(([k, n]) => `<button class="fxcell ${String(k) === sel ? 'on' : ''}" data-k="${esc(k)}"><canvas width="168" height="168"></canvas><small>${esc(n)}</small></button>`).join('')}</div>`);
  const cells = $$('.fxcell', body).map(b => ({ b, k: b.dataset.k, cx: $('canvas', b).getContext('2d'), t0: performance.now() - Math.random() * 800 }));
  const s = sheet({ title: '✨ エフェクトを えらぶ (おすと 音が でます)', body, full: true, foot: '<button class="btn pri fxok">これに する</button>', onClose: () => { if (!done) { fxSeT.forEach(clearTimeout); ok(null); } } });
  cells.forEach(c => (c.b.onclick = () => { cells.forEach(o => o.b.classList.toggle('on', o === c)); sel = c.k; c.t0 = performance.now(); fxPlaySE(c.k, atk); }));
  $('.fxok', s).onclick = () => { done = true; fxSeT.forEach(clearTimeout); s.close(); ok(sel); };
  const on = cells.find(c => c.b.classList.contains('on')); if (on) setTimeout(() => on.b.scrollIntoView({ block: 'center' }), 50);
  const loop = () => { if (!s.isConnected) return; const now = performance.now(), vh = innerHeight; for (const c of cells) { const r = c.b.getBoundingClientRect(); if (r.bottom < 0 || r.top > vh) continue; const k = c.k === '' && atk ? 'slash' : c.k; fxPrevDraw(c.cx, k, (now - c.t0) % (fxPrevLen(k) + 300), 168); } requestAnimationFrame(loop); };
  requestAnimationFrame(loop);
});
const pickBbg = (P, opts, cur) => new Promise(ok => {
  let done = false; const body = h(`<div class="bbgpick">${opts.map(([k, n]) => `<button class="bbgcell ${String(k) === String(cur ?? '') ? 'on' : ''}" data-k="${esc(k)}"><canvas width="192" height="108"></canvas><small>${esc(n.replace(/^🖼 /, ''))}</small></button>`).join('')}</div>`);
  $$('.bbgcell', body).forEach(b => bbgThumb($('canvas', b), b.dataset.k, P));
  const s = sheet({ title: '🖼 背景を えらぶ', body, full: true, onClose: () => { if (!done) ok(null); } });
  $$('.bbgcell', body).forEach(b => (b.onclick = () => { done = true; s.close(); ok(b.dataset.k); }));
});
const bgmName = (opts, k) => (opts.find(x => String(x[0]) === String(k ?? '')) || ['', k || ''])[1];
const pickBgm = (opts, cur, def) => new Promise(ok => {
  let done = false, playing = null; AU.unlock(); const was = AU.cur();
  const body = h(`<div><p class="note">▶ を おすと 曲が ながれます。曲の 名前を おすと えらびます。</p><div class="bgmpick">${opts.map(([k, n]) => `<div class="bgmrow ${String(k) === String(cur ?? '') ? 'on' : ''}">${(k || def) && k !== 'none' ? `<button class="bgmplay" data-p="${esc(k || def)}" aria-label="きく">▶</button>` : '<span class="bgmplay off">－</span>'}<button class="bgmname" data-k="${esc(k)}">${esc(n)}${String(k) === String(cur ?? '') ? ' <b>✓</b>' : ''}</button></div>`).join('')}</div></div>`);
  const stopAll = () => { $$('.bgmplay', body).forEach(x => x.dataset.p && (x.textContent = '▶')); playing = null; };
  $$('[data-p]', body).forEach(b => (b.onclick = () => { const k = b.dataset.p; if (playing === k) { AU.stop(); stopAll(); return; } stopAll(); AU.bgm(k); playing = k; b.textContent = '⏹'; }));
  const s = sheet({ title: '🎵 曲を えらぶ', body, full: true, onClose: () => { if (playing) { if (was && was !== 'none') AU.bgm(was); else AU.stop(); } if (!done) ok(null); } });
  $$('[data-k]', body).forEach(b => (b.onclick = () => { done = true; s.close(); ok(b.dataset.k); }));
});

/* ---------- イベントのひな形 ---------- */
const pg = (o = {}) => ({ cond: { sw: 0, self: false, item: '' }, spr: 'c:man', trig: 'talk', walk: false, dir: 0, cmds: [], ...o });
// 歩くモンスター: 近づくと 追いかけてきて、ふれると 戦闘。勝つと きえる (マップに 入りなおすと また 出る)
const monWalk = e => { const k = e && e.art && e.art.startsWith('pc:') ? e.art.slice(3) : ''; return MONW.some(a => a[0] === k) ? 'pc:' + k : ''; };
const symbolEvent = e => ({ name: e.name || 'モンスター', pages: [pg({ spr: monWalk(e) || 'c:ghostc', trig: 'evtouch', mt: 'chase', walk: true, spd: 3, freq: 3, step: true, cmds: [{ c: 'battle', en: [e.id].filter(Boolean) }, { c: 'erase' }] })] });
const pickEnemy = P => new Promise(ok => {
  let done = false; const body = h(`<div><p class="note">マップを 歩く 敵を えらんでね。近づくと 追いかけてきて、ふれると 戦闘。勝つと きえる (マップに 入りなおすと また 出てくる)。</p><div class="sgrid" id="pe"></div></div>`);
  const s = sheet({ title: '歩くモンスター', body, full: true, onClose: () => { if (!done) ok(null); } });
  P.enemies.forEach(e => { const b = h(`<button class="scell"><canvas width="96" height="96"></canvas><small>${esc(e.name)}${monWalk(e) ? '' : ' (歩く絵なし)'}</small></button>`); const c = $('canvas', b).getContext('2d'), d = () => { const im = enemyCv(e, P); c.clearRect(0, 0, 96, 96); c.imageSmoothingEnabled = im.width > 64; c.imageSmoothingQuality = 'high'; c.drawImage(im, 0, 0, 96, 96); }; d(); if (!e.img && e.art && e.art.startsWith('pc:')) pcLoad(e.art.slice(3) + '_b', P).then(d); b.onclick = () => { done = true; ok(e); s.close(); }; $('#pe', body).append(b); });
});
const partIcon = ev => { const sp = ((ev.pages || [])[0] || {}).spr || ''; return /chest/.test(sp) ? '🎁' : /door|stairs|warp/.test(sp) ? '🚪' : /^(pc|c):/.test(sp) ? '🧑' : sp && sp !== 'none' ? '📦' : '✨'; };
const TEMPLATES = {
  npc: { n: '村人', i: '🧑', make: () => ({ name: '村人', pages: [pg({ spr: 'c:man', walk: true, cmds: [{ c: 'msg', name: '', text: 'こんにちは！\nいい てんきですね。' }] })] }) },
  sign: { n: '看板', i: '🪧', make: () => ({ name: '看板', pages: [pg({ spr: 'o:sign', cmds: [{ c: 'msg', name: '', text: '← はじまりの村' }] })] }) },
  chest: { n: '宝箱', i: '🎁', make: P => ({ name: '宝箱', pages: [pg({ spr: 'o:chest', cmds: [{ c: 'se', s: 'chest' }, { c: 'item', id: (P.items[0] || {}).id, n: 1 }, { c: 'self', on: true }] }), pg({ spr: 'o:chest_open', cond: { sw: 0, self: true, item: '' }, cmds: [{ c: 'msg', name: '', text: 'からっぽだ。' }] })] }) },
  tavern: { n: '酒場', i: '🍺', make: P => ({ name: '酒場', pages: [pg({ spr: 'pc:waitress', cmds: [{ c: 'msg', name: '', text: 'いらっしゃい！ ここは なかまの 酒場よ。' }, { c: 'tavern' }] })] }) },
  air: { n: 'ひこうせん', i: '🎈', make: P => ({ name: 'ひこうせん', air: 1, pages: [pg({ spr: 'o:air', trig: 'talk', cmds: [] })] }) },
  ship: { n: '船', i: '🚢', make: P => ({ name: '船', ship: 1, pages: [pg({ spr: 'o:ship', trig: 'talk', cmds: [] })] }) },
  door: { n: '出入口', i: '🚪', make: P => ({ name: '出入口', pages: [pg({ spr: 'none', trig: 'touch', cmds: [{ c: 'move', map: P.maps[0].id, x: 0, y: 0, dir: '' }] })] }) },
  stairs: { n: '階段', i: '🪜', make: P => ({ name: '階段', pages: [pg({ spr: 'o:stairs_down', trig: 'touch', cmds: [{ c: 'move', map: P.maps[0].id, x: 0, y: 0, dir: '' }] })] }) },
  shop: { n: 'お店', i: '🏪', make: P => ({ name: 'お店の人', pages: [pg({ spr: 'c:merchant', cmds: [{ c: 'shop', items: P.items.filter(i => i.kind !== 'key').slice(0, 5).map(i => i.id) }] })] }) },
  inn: { n: '宿屋', i: '🛏', make: () => ({ name: '宿屋の人', pages: [pg({ spr: 'c:innkeeper', cmds: [{ c: 'inn', price: 10 }] })] }) },
  enemy: { n: '歩くモンスター', i: '👾', pick: 'enemy', make: (P, e) => symbolEvent(e || P.enemies.find(x => monWalk(x)) || P.enemies[0] || {}) },
  ally: { n: '仲間', i: '🤝', make: P => { const a = P.actors[1] || P.actors[0] || {}; return { name: a.name || '仲間', pages: [pg({ spr: a.spr || 'c:mage', cmds: [{ c: 'msg', name: a.name || '', text: 'わたしも つれていって！' }, { c: 'join', a: a.id, lv: 0 }, { c: 'self', on: true }] }), pg({ spr: 'none', cond: { sw: 0, self: true, item: '' }, cmds: [] })] }; } },
  boss: { n: 'ボス', i: '🐉', make: P => { const e = P.enemies.find(e => e.big) || P.enemies[P.enemies.length - 1] || {}; return { name: 'ボス', pages: [pg({ spr: 'o:crystal', cmds: [{ c: 'msg', name: '', text: 'グオオオオ…！' }, { c: 'battle', en: [e.id].filter(Boolean), boss: true }, { c: 'msg', name: '', text: 'ボスを たおした！' }, { c: 'self', on: true }] }), pg({ spr: 'none', cond: { sw: 0, self: true, item: '' }, cmds: [] })] }; } },
  save: { n: 'セーブ地点', i: '📒', make: () => ({ name: 'セーブ', pages: [pg({ spr: 'o:crystal', cmds: [{ c: 'heal' }, { c: 'save' }] })] }) },
  ending: { n: 'エンディング', i: '🏁', make: () => ({ name: 'エンディング', pages: [pg({ spr: 'c:king', cmds: [{ c: 'msg', name: '王さま', text: 'よくぞ やってくれた！' }, { c: 'end', text: 'おしまい\n\nあそんでくれて ありがとう！' }] })] }) },
  heal: { n: '回復の ひかり', i: '💧', make: () => ({ name: '回復の ひかり', pages: [pg({ spr: 'o:warp', cmds: [{ c: 'se', s: 'heal' }, { c: 'heal' }, { c: 'msg', name: '', text: 'やさしい ひかりに つつまれた。\nHPと MPが ぜんかいした！' }] })] }) },
  church: { n: '教会', i: '⛪', make: () => ({ name: '教会の 人', pages: [pg({ spr: 'c:priest', cmds: [{ c: 'msg', name: 'そうりょ', text: 'よく きましたね。\nのろいを といて、たびの きろくを つけましょう。' }, { c: 'uncurse', a: '' }, { c: 'save' }] })] }) },
  lock: { n: 'カギの とびら', i: '🔐', make: P => { const k = P.items.find(i => i.kind === 'key') || P.items[0] || {}; return { name: 'カギの とびら', pages: [pg({ spr: 'o:door', cmds: [{ c: 'if', k: 'item', id: k.id, br: [[{ c: 'se', s: 'door' }, { c: 'msg', name: '', text: `${k.name || 'カギ'}で とびらを あけた！` }, { c: 'self', on: true }], [{ c: 'msg', name: '', text: 'カギが かかっている。' }]] }] }), pg({ spr: 'none', through: true, cond: { sw: 0, self: true, item: '' }, cmds: [] })] }; } },
  hidden: { n: 'かくしアイテム', i: '✨', make: P => { const it = P.items.find(i => i.kind !== 'key') || P.items[0] || {}; return { name: 'かくしアイテム', pages: [pg({ spr: 'none', cmds: [{ c: 'msg', name: '', text: 'おや？ なにか おちている…' }, { c: 'se', s: 'item' }, { c: 'item', id: it.id, n: 1 }, { c: 'self', on: true }] }), pg({ spr: 'none', cond: { sw: 0, self: true, item: '' }, cmds: [] })] }; } },
  warpp: { n: 'ワープの ひかり', i: '🌀', make: () => ({ name: 'ワープの ひかり', pages: [pg({ spr: 'o:warp', cmds: [{ c: 'warpreg', n: '' }, { c: 'msg', name: '', text: 'ここを ワープ先に とうろくした。' }, { c: 'warp' }] })] }) },
  fishing: { n: '釣り場', i: '🎣', make: P => ({ name: '釣り場', pages: [pg({ spr: 'none', cmds: [{ c: 'msg', name: '', text: 'ここで つりが できそうだ。' }, { c: 'fish', list: P.items.filter(i => i.kind !== 'key').slice(0, 3).map((i, n) => ({ id: i.id, n: [20, 10, 3][n] })), hard: 1, v: 0 }] })] }) },
  quiz: { n: 'なぞなぞの 人', i: '❓', make: () => ({ name: 'なぞなぞの 人', pages: [pg({ spr: 'c:oldman', cmds: [{ c: 'choice', q: 'なぞなぞじゃ。\nパンは パンでも たべられない パンは？', opts: ['フライパン', 'メロンパン'], br: [[{ c: 'se', s: 'lvup' }, { c: 'msg', name: 'おじいさん', text: 'せいかい！ ほうびを やろう。' }, { c: 'gold', n: 100 }, { c: 'self', on: true }], [{ c: 'se', s: 'buzz' }, { c: 'msg', name: 'おじいさん', text: 'ざんねん。 また おいで。' }]] }] }), pg({ spr: 'c:oldman', cond: { sw: 0, self: true, item: '' }, cmds: [{ c: 'msg', name: 'おじいさん', text: 'おぬし なかなか やるのう。' }] })] }) },
  grave: { n: 'おはか', i: '🪦', make: () => ({ name: 'おはか', pages: [pg({ spr: 'o:grave', cmds: [{ c: 'msg', name: '', text: 'ここに ねむる。\n― ゆうかんな たびびと ―' }] })] }) },
  blank: { n: 'からっぽ', i: '⬜', make: () => ({ name: 'イベント', pages: [pg({ spr: 'none' })] }) },
};

/* ---------- かんたん作成 ---------- */
// しゅるいを えらんで 項目を うめるだけで イベントの ページを つくる。w.easy = { k: しゅるい, ...項目 }。項目が かわるたびに ページを 作りなおす
const ezMsgs = p => ((p || {}).cmds || []).filter(c => c.c === 'msg'), ezTxt = p => ezMsgs(p).map(c => c.text || '').join('\n\n'), ezCmd = (p, c) => ((p || {}).cmds || []).find(x => x.c === c);
const ezSplit = (t, who) => String(t || '').split(/\n[ \t\u3000]*\n/).map(s => s.replace(/^\n+|\n+$/g, '')).filter(Boolean).map(text => ({ c: 'msg', name: who || '', text }));
const ezSpr = (p, d) => (p && p.spr && p.spr !== 'none' ? p.spr : d);
const EASY = {
  talk: { n: '話す人', i: '💬', d: '話しかけると しゃべる',
    f: () => [{ k: 'spr', t: 'spr', l: '見た目' }, { k: 'dir', t: 'sel', l: 'むき', opts: DIRS.slice(1), numv: 1 }, { k: 'walk', t: 'bool', l: 'うろうろ 歩く' }, { k: 'who', t: 'text', l: '名前 (まどに 出る。からで なし)' },
      { k: 'text', t: 'area', l: 'セリフ (からの 行を いれると つぎの まどに なる)', rows: 4 }, { k: 'again', t: 'area', l: '2回目からの セリフ (からで いつも おなじ)', rows: 3 }],
    def: (P, e) => { const p0 = e.pages[0] || {}, p1 = e.pages[1]; return { spr: ezSpr(p0, 'c:man'), dir: p0.dir | 0, walk: p0.mt === 'rand' || !!p0.walk, who: (ezMsgs(p0)[0] || {}).name || '', text: ezTxt(p0) || 'こんにちは！', again: p1 && p1.cond && p1.cond.self ? ezTxt(p1) : '' }; },
    build: (P, o) => { const base = { spr: o.spr || 'c:man', dir: o.dir | 0, mt: o.walk ? 'rand' : '' }, ag = ezSplit(o.again, o.who); return [pg({ ...base, cmds: [...ezSplit(o.text, o.who), ...(ag.length ? [{ c: 'self', on: true }] : [])] }), ...(ag.length ? [pg({ ...base, cond: { sw: 0, self: true, item: '' }, cmds: ag })] : [])]; } },
  sign: { n: 'しらべる もの', i: '🪧', d: '看板・本だな など。しらべると 文が 出る',
    f: () => [{ k: 'spr', t: 'spr', l: '見た目' }, { k: 'text', t: 'area', l: '書いてある こと (からの 行で つぎの まど)', rows: 4 }],
    def: (P, e) => ({ spr: ezSpr(e.pages[0], 'o:sign'), text: ezTxt(e.pages[0]) || '← はじまりの村' }),
    build: (P, o) => [pg({ spr: o.spr || 'none', cmds: ezSplit(o.text) })] },
  chest: { n: '宝箱', i: '🎁', d: 'あけると アイテムか お金が 手に はいる (1回だけ)',
    f: () => [{ k: 'what', t: 'sel', l: '中身', opts: [['item', 'アイテム'], ['gold', 'お金']] }, { k: 'id', t: 'item', l: 'アイテム', when: o => o.what !== 'gold' }, { k: 'n', t: 'num', l: '数', min: 1, max: 99, when: o => o.what !== 'gold' }, { k: 'gold', t: 'num', l: 'お金', min: 1, max: 999999, when: o => o.what === 'gold' }, { k: 'empty', t: 'text', l: 'あけた あとに しらべた ときの ことば (からで なにも 出ない)' }],
    def: (P, e) => { const p0 = e.pages[0] || {}, it = ezCmd(p0, 'item'), gd = ezCmd(p0, 'gold'); return { what: gd && !it ? 'gold' : 'item', id: (it || {}).id || (P.items[0] || {}).id || '', n: (it || {}).n || 1, gold: (gd || {}).n || 100, empty: e.pages[1] ? ezTxt(e.pages[1]) : 'からっぽだ。' }; },
    build: (P, o) => [pg({ spr: 'o:chest', cmds: [{ c: 'se', s: 'chest' }, o.what === 'gold' ? { c: 'gold', n: Math.max(1, o.gold | 0) } : { c: 'item', id: o.id, n: Math.max(1, o.n | 0) }, { c: 'self', on: true }] }), pg({ spr: 'o:chest_open', cond: { sw: 0, self: true, item: '' }, cmds: ezSplit(o.empty) })] },
  door: { n: '場所移動', i: '🚪', d: 'ふむと べつの 場所へ いどう',
    f: () => [{ k: 'look', t: 'sel', l: '見た目', opts: [['none', 'なし (見えない)'], ['o:stairs_down', 'くだり 階段'], ['o:stairs_up', 'のぼり 階段']] }, { k: '_pos', t: 'pos', l: '行き先' }, { k: 'dir', t: 'sel', l: 'ついた ときの むき', opts: [['', 'そのまま'], ...DIRS.slice(1)] }],
    def: (P, e) => { const p0 = e.pages[0] || {}, mv = ezCmd(p0, 'move') || {}; return { look: ['o:stairs_down', 'o:stairs_up'].includes(p0.spr) ? p0.spr : 'none', map: mv.map || (P.maps[0] || {}).id, x: mv.x | 0, y: mv.y | 0, dir: mv.dir == null ? '' : mv.dir }; },
    build: (P, o) => [pg({ spr: o.look || 'none', trig: 'touch', cmds: [{ c: 'move', map: o.map, x: o.x | 0, y: o.y | 0, dir: o.dir === '' || o.dir == null ? '' : +o.dir }] })] },
  shop: { n: 'お店', i: '🏪', d: 'アイテムを 売る',
    f: () => [{ k: 'spr', t: 'spr', l: '店の人の 見た目' }, { k: 'hello', t: 'text', l: 'あいさつ (からで なし)' }, { k: 'items', t: 'itemsM', l: '売る もの' }],
    def: (P, e) => { const p0 = e.pages[0] || {}; return { spr: ezSpr(p0, 'c:merchant'), hello: ezTxt(p0), items: ((ezCmd(p0, 'shop') || {}).items || P.items.filter(i => i.kind !== 'key').slice(0, 5).map(i => i.id)).slice() }; },
    build: (P, o) => [pg({ spr: o.spr || 'c:merchant', cmds: [...ezSplit(o.hello), { c: 'shop', items: (o.items || []).slice() }] })] },
  inn: { n: '宿屋', i: '🛏', d: 'お金を はらうと HP・MPが かいふく',
    f: () => [{ k: 'spr', t: 'spr', l: '宿屋の人の 見た目' }, { k: 'price', t: 'num', l: '1泊の ねだん', min: 0, max: 99999 }],
    def: (P, e) => ({ spr: ezSpr(e.pages[0], 'c:innkeeper'), price: (ezCmd(e.pages[0], 'inn') || {}).price ?? 10 }),
    build: (P, o) => [pg({ spr: o.spr || 'c:innkeeper', cmds: [{ c: 'inn', price: o.price | 0 }] })] },
  ally: { n: '仲間に なる人', i: '🤝', d: '話しかけると 仲間に くわわる (1回だけ)',
    f: () => [{ k: 'a', t: 'actor', l: '仲間に なる キャラ' }, { k: 'text', t: 'area', l: 'ことば (からの 行で つぎの まど)', rows: 3 }, { k: 'lv', t: 'num', l: 'レベル (0で キャラの 設定の まま)', min: 0, max: 99 }],
    def: (P, e) => { const p0 = e.pages[0] || {}, j = ezCmd(p0, 'join') || {}; return { a: j.a || (P.actors[1] || P.actors[0] || {}).id || '', text: ezTxt(p0) || 'わたしも つれていって！', lv: j.lv | 0 }; },
    build: (P, o) => { const a = P.actors.find(x => x.id === o.a) || {}; return [pg({ spr: a.spr || 'c:mage', cmds: [...ezSplit(o.text, a.name), { c: 'join', a: o.a, lv: o.lv | 0 }, { c: 'self', on: true }] }), pg({ spr: 'none', cond: { sw: 0, self: true, item: '' }, cmds: [] })]; } },
  boss: { n: 'ボス', i: '🐉', d: '話しかけると 戦闘。たおすと きえる',
    f: P => [{ k: 'spr', t: 'spr', l: '見た目' }, { k: 'en', t: 'sel', l: 'たたかう 敵', opts: [['', '(えらぶ)'], ...P.enemies.map(e => [e.id, e.name])] }, { k: 'before', t: 'area', l: '戦闘の まえの ことば', rows: 2 }, { k: 'after', t: 'area', l: 'たおした あとの ことば', rows: 2 }],
    def: (P, e) => { const p0 = e.pages[0] || {}, cs = p0.cmds || [], bi = cs.findIndex(c => c.c === 'battle'), bt = cs[bi] || {}, txt = L => L.filter(c => c.c === 'msg').map(c => c.text).join('\n\n'); return { spr: ezSpr(p0, 'o:crystal'), en: (bt.en || [])[0] || ((P.enemies.find(x => x.big) || P.enemies[P.enemies.length - 1] || {}).id || ''), before: bi >= 0 ? txt(cs.slice(0, bi)) : 'グオオオオ…！', after: bi >= 0 ? txt(cs.slice(bi + 1)) : 'ボスを たおした！' }; },
    build: (P, o) => [pg({ spr: o.spr || 'o:crystal', cmds: [...ezSplit(o.before), { c: 'battle', en: [o.en].filter(Boolean), boss: true }, ...ezSplit(o.after), { c: 'self', on: true }] }), pg({ spr: 'none', cond: { sw: 0, self: true, item: '' }, cmds: [] })] },
  save: { n: 'セーブ地点', i: '📒', d: 'しらべると セーブできる',
    f: () => [{ k: 'spr', t: 'spr', l: '見た目' }, { k: 'heal', t: 'bool', l: 'HPと MPも かいふく する' }],
    def: (P, e) => ({ spr: ezSpr(e.pages[0], 'o:crystal'), heal: !e.pages[0] || !!ezCmd(e.pages[0], 'heal') }),
    build: (P, o) => [pg({ spr: o.spr || 'o:crystal', cmds: [...(o.heal ? [{ c: 'heal' }] : []), { c: 'save' }] })] },
};
// 置くときの テンプレートと かんたん作成の しゅるい
const EZ_OF = { npc: 'talk', sign: 'sign', chest: 'chest', door: 'door', stairs: 'door', shop: 'shop', inn: 'inn', ally: 'ally', boss: 'boss', save: 'save' };
const ezBuild = (P, w) => { const E = EASY[w.easy.k]; w.pages = E.build(P, w.easy); };
// くらべる ための かたち (編集画面が たす いつもの 値を のぞく)
const ezNorm = pages => JSON.stringify((pages || []).map(q => { const o = { ...q }, c = { ...(o.cond || {}) }; if (o.spd === 3) delete o.spd; if (o.freq === 3) delete o.freq; if (o.pri === 'same') delete o.pri; if (!o.mt) delete o.mt; delete o.walk;
  ['sw', 'sw2', 'v', 'vc', 'vv'].forEach(k => { if (!c[k]) delete c[k]; }); if (!(c.swc || []).length) delete c.swc; if (!(c.vrc || []).length) delete c.vrc; if (!c.self) delete c.self; if (!c.item) delete c.item; if (!c.selfK) delete c.selfK; o.cond = c; return Object.keys(o).sort().map(k => [k, o[k]]); }));

/* ---------- イベントエディター ---------- */
const editEvent = (P, m, ev, onDone) => {
  const w = clone(ev); let pi = 0, done = false;
  const body = h(`<div class="evE"><div class="evTop"><input class="inp" id="evName" placeholder="イベントの名前"><span class="note">${w.mev ? '🎬 マップのイベント (場所なし)' : `場所 (${w.x}, ${w.y})`}</span></div>${w.mev ? '' : '<div class="evmode"><button data-m="easy">✨ かんたん作成</button><button data-m="full">🛠 イベント作成</button></div>'}<div id="ezbody"></div><div class="ptabs" id="ptabs"></div><div id="pbody"></div></div>`);
  const s = sheet({ title: 'イベント', body, full: true, foot: `<button class="btn danger sm" id="evDel">🗑 けす</button><button class="btn sm" id="evCopy">⧉ コピー</button><button class="btn sm" id="evPart">📦 部品に</button><button class="btn pri" id="evOk">OK</button>`, onClose: () => { if (!done) onDone(null); } });
  if (w.mev) ['#evCopy', '#evPart'].forEach(q => { const x = $(q, s); if (x) x.style.display = 'none'; });
  $('#evName', body).value = w.name || ''; $('#evName', body).oninput = e => (w.name = e.target.value);
  const tabs = () => {
    const t = $('#ptabs', body); t.innerHTML = '';
    w.pages.forEach((_, i) => { const b = h(`<button class="ptab ${i === pi ? 'on' : ''}">ページ${i + 1}</button>`); b.onclick = () => { pi = i; tabs(); page(); }; t.append(b); });
    if (w.pages.length < 8) { const a = h(`<button class="ptab add">＋</button>`); a.onclick = () => { w.pages.push(pg({ spr: w.pages[pi].spr })); pi = w.pages.length - 1; tabs(); page(); }; t.append(a); }
  };
  const page = () => {
    const p = w.pages[pi], b = $('#pbody', body); b.innerHTML = '';
    p.cond = p.cond || {}; { const c = p.cond; if (!Array.isArray(c.swc)) c.swc = []; ['sw', 'sw2'].forEach(k => { if (c[k]) c.swc.push({ n: c[k], on: true }); delete c[k]; }); if (!Array.isArray(c.vrc)) c.vrc = []; if (c.v) c.vrc.push({ n: c.v, cmp: c.vc || 'ge', val: c.vv | 0 }); delete c.v; delete c.vc; delete c.vv; } if (p.mt == null) p.mt = p.chase ? 'chase' : p.walk ? 'rand' : ''; p.spd = p.spd || 3; p.freq = p.freq || 3; p.pri = p.pri || 'same';
    const sC = h('<div class="evsec"></div>'), sL = h('<div class="evsec"></div>'), sQ = h('<div class="evsec"></div>');
    sQ.append(h(`<p class="note">ページは うしろほど 強い。条件に あう いちばん うしろの ページが つかわれます。</p>`));
    sQ.append(h(`<div class="sgrp">このページが でる 条件</div>`));
    sQ.append(Form(p.cond, [
      { k: 'swc', t: 'swconds', l: 'スイッチ (ぜんぶ あうと でる)' },
      { k: 'vrc', t: 'varconds', l: '変数 (ぜんぶ あうと でる。数か ほかの 変数と くらべる)' },
      { k: 'self', t: 'bool', l: 'このイベントの セルフスイッチが ON' },
      { k: 'selfK', t: 'sel', l: 'どの セルフスイッチ', opts: SELFK, when: c => c.self },
      { k: 'item', t: 'item', l: 'アイテムを もっている' },
      { k: 'actor', t: 'actor', l: '仲間に いる' },
    ], P));
    if (w.mev) { p.spr = 'none'; p.through = true; if (!MTRIGS.some(t => t[0] === p.trig)) p.trig = 'auto'; sC.append(h(`<div class="sgrp">はじまり方 (トリガー)</div>`)); sC.append(Form(p, [{ k: 'trig', t: 'sel', l: 'はじまり方', opts: MTRIGS, wide: true }], P)); sC.append(h(`<p class="note">「じどうで」は マップに 入ったとき (と、条件が かわって この ページに なったとき) に 1回 うごきます。おわりに スイッチを ON に すると つぎの ページへ すすめます。</p>`)); }
    if (!w.mev) {
    sL.append(h(`<div class="sgrp">見た目</div>`));
    sL.append(Form(p, [
      { k: 'spr', t: 'spr', l: '見た目' },
      { k: 'dir', t: 'sel', l: 'さいしょの むき', opts: DIRS.slice(1), numv: 1 },
    ], P));
    sL.append(h(`<div class="sgrp">うごき方 (自律移動)</div>`));
    sL.append(Form(p, [
      { k: 'mt', t: 'sel', l: 'うごき方', opts: MTYPES, wide: true },
      { k: 'mroute', t: 'route', l: 'くりかえす ルート', when: c => c.mt === 'route' },
      { k: 'spd', t: 'sel', l: 'はやさ', opts: LV5, numv: 1, when: c => !!c.mt },
      { k: 'freq', t: 'sel', l: 'うごく 回数', opts: FQ5, numv: 1, when: c => !!c.mt },
      { k: 'walk', t: 'bool', l: '主人公が とおくに いる時は うろうろ', when: c => c.mt === 'chase' || c.mt === 'flee' },
    ], P));
    sL.append(h(`<div class="sgrp">オプション</div>`));
    sL.append(Form(p, [
      { k: 'pri', t: 'sel', l: '主人公との かさなり', opts: PRIS, wide: true },
      { k: 'step', t: 'bool', l: 'とまっていても 足ぶみ する' },
      { k: 'fix', t: 'bool', l: 'むきを かえない (話しかけても ふりむかない)' },
      { k: 'through', t: 'bool', l: 'すりぬけられる' },
    ], P));
    sC.append(h(`<div class="sgrp">はじまり方 (トリガー)</div>`));
    sC.append(Form(p, [
      { k: 'trig', t: 'sel', l: 'はじまり方', opts: TRIGS, wide: true },
    ], P));
    }
    sC.append(h(`<div class="sgrp">すること</div>`));
    p.cmds = p.cmds || []; sC.append(CmdList(P, p.cmds));
    // ページの 中を タブで わける: すること / 見た目・うごき / でる条件
    { const c = p.cond, nC = (c.swc || []).length + (c.vrc || []).length + (c.self ? 1 : 0) + (c.item ? 1 : 0) + (c.actor ? 1 : 0);
      const T = w.mev ? [['📜 すること', sC], ['🔑 でる条件' + (nC ? ` (${nC})` : ''), sQ]] : [['📜 すること', sC], ['🧍 見た目・うごき', sL], ['🔑 でる条件' + (nC ? ` (${nC})` : ''), sQ]];
      const bar = h(`<div class="ftabs evtabs">${T.map(([l], i) => `<button data-i="${i}">${esc(l)}</button>`).join('')}</div>`);
      const show = () => { const t = Math.min(T.length - 1, Editor.evTab | 0); T.forEach(([, el], i) => { el.style.display = i === t ? '' : 'none'; }); bar.querySelectorAll('button').forEach(x => x.classList.toggle('on', +x.dataset.i === t)); };
      bar.querySelectorAll('button').forEach(x => (x.onclick = () => { Editor.evTab = +x.dataset.i; show(); })); b.append(bar, ...T.map(([, el]) => el)); show(); }
    const pr = h(`<div class="row" style="margin-top:12px;gap:6px;flex-wrap:wrap"></div>`); b.append(pr);
    const pb = (t, f, cls = '') => { const x = h(`<button class="btn sm ${cls}">${t}</button>`); x.onclick = f; pr.append(x); };
    pb('⧉ ページを コピー', () => { Editor.pageClip = clone(p); toast('ページを コピーしました'); page(); });
    if (Editor.pageClip && w.pages.length < 8) pb('📋 ページを はりつけ', () => { w.pages.push(clone(Editor.pageClip)); pi = w.pages.length - 1; tabs(); page(); });
    pb('🧽 ページを クリア', async () => { if (await ask('このページを まっさらに しますか？', 'クリア', 'やめる', true)) { w.pages[pi] = pg({ spr: 'none' }); tabs(); page(); } });
    if (w.pages.length > 1) pb('このページを けす', () => { w.pages.splice(pi, 1); pi = Math.max(0, pi - 1); tabs(); page(); }, 'danger');
  };
  // かんたん作成 / イベント作成
  // まえから ある イベントも、かんたん作成の 形と おなじなら かんたん作成で ひらく
  if (!w.mev && !(w.easy && EASY[w.easy.k]) && (w.pages || []).some(q => (q.cmds || []).length)) for (const k of Object.keys(EASY)) { try { const z = { k, ...EASY[k].def(P, w) }; if (ezNorm(EASY[k].build(P, z)) === ezNorm(w.pages)) { w.easy = z; break; } } catch (e) { } }
  let mode = w._mode && !w.mev ? w._mode : !w.mev && w.easy && EASY[w.easy.k] ? 'easy' : 'full'; delete w._mode; delete ev._mode;
  const ezSame = () => w.easy && EASY[w.easy.k] && ezNorm(EASY[w.easy.k].build(P, w.easy)) === ezNorm(w.pages);
  const easyView = () => {
    const eb = $('#ezbody', body); eb.innerHTML = '';
    if (!w.easy || !EASY[w.easy.k]) {
      eb.append(h('<p class="note">どんな イベントに する？ えらんで 項目を うめるだけで できます。こまかく つくるときは「🛠 イベント作成」へ。</p>'));
      const g = h(`<div class="ezgrid">${Object.entries(EASY).map(([k, E]) => `<button data-k="${k}"><span>${E.i}</span><b>${E.n}</b><small>${E.d}</small></button>`).join('')}</div>`); eb.append(g);
      $$('[data-k]', g).forEach(x => (x.onclick = async () => { const used = w.pages.some(q => (q.cmds || []).length); if (used && !(await ask('いまの ページは かんたん作成の 形に 作りなおされます。よいですか？', 'つくる', 'やめる'))) return; w.easy = { k: x.dataset.k, ...EASY[x.dataset.k].def(P, w) }; if (!w.name || Object.values(TEMPLATES).some(t => t.n === w.name) || w.name === 'イベント') w.name = EASY[x.dataset.k].n; $('#evName', body).value = w.name; ezBuild(P, w); easyView(); }));
      return;
    }
    const E = EASY[w.easy.k];
    const hd = h(`<div class="ezhead"><span>${E.i}</span><b>${E.n}</b><small>${E.d}</small><button class="btn sm">しゅるいを かえる</button></div>`); eb.append(hd);
    $('button', hd).onclick = () => { w.easy = null; easyView(); };
    const nt = h('<p class="note"></p>'), upN = () => { nt.textContent = `できた ページ: ${w.pages.length}まい・コマンド ${w.pages.reduce((a, q) => a + (q.cmds || []).length, 0)}こ。くわしく 見る・かえるときは「🛠 イベント作成」へ。`; };
    eb.append(Form(w.easy, E.f(P), P, () => { ezBuild(P, w); upN(); }), nt); upN();
  };
  const setMode = async m2 => {
    if (m2 === 'easy' && mode === 'full' && w.easy && EASY[w.easy.k] && !ezSame() && !(await ask('「イベント作成」で かえた ところは なくなり、かんたん作成の 形に もどります。よいですか？', 'もどす', 'やめる'))) return;
    mode = m2; if (mode === 'easy' && w.easy && EASY[w.easy.k]) ezBuild(P, w);
    $$('.evmode button', body).forEach(x => x.classList.toggle('on', x.dataset.m === mode));
    $('#ezbody', body).style.display = mode === 'easy' ? '' : 'none'; $('#ptabs', body).style.display = $('#pbody', body).style.display = mode === 'easy' ? 'none' : '';
    if (mode === 'easy') easyView(); else { pi = Math.min(pi, w.pages.length - 1); tabs(); page(); }
  };
  $$('.evmode button', body).forEach(x => (x.onclick = () => setMode(x.dataset.m)));
  setMode(mode);
  $('#evOk', s).onclick = () => { if (w.easy && !ezSame()) w.easy = null; done = true; onDone(w); s.close(); };
  $('#evDel', s).onclick = async () => { if (await ask('このイベントを けしますか？', 'けす', 'やめる', true)) { done = true; onDone('delete'); s.close(); } };
  $('#evPart', s).onclick = async () => { const n = await prompt2('部品の 名前 (部品箱に いれて ほかの 場所でも つかえる)', w.name || 'イベント'); if (n == null) return; const ev = clone(w); delete ev.x; delete ev.y; (P.parts || (P.parts = [])).push({ id: uid(), name: n || 'イベント', ev }); Editor.save(); toast(`「${n}」を 部品箱に いれました`); };
  $('#evCopy', s).onclick = () => { Editor.clip = clone(w); toast('コピーしました。イベントの道具で あいている所を タップすると はりつけられます'); };
};

/* ---------- エディター本体 ---------- */
const Editor = {
  P: null, m: null, tool: 'pen', layer: 0, tile: { 0: 1, 1: 30 }, z: 2, ox: 0, oy: 0, undoS: [], redoS: [], clip: null, cell: null, inited: false, tab: 'Map', dset: 'actors',
  open(P) {
    // 前に ひらいた マップが 一瞬 見えないように、絵を よみこみおわるまで マップを かかない
    Editor.loading = true; if (Editor.cv) { const c0 = Editor.cv.getContext('2d'); c0.setTransform(1, 0, 0, 1, 0, 0); c0.fillStyle = '#2a2b3a'; c0.fillRect(0, 0, Editor.cv.width, Editor.cv.height); }
    Backup.snap(P, 'open'); Editor.P = fixProject(P); Editor.m = P.maps.find(m => m.id === P.start.map) || P.maps[0]; Editor.undoS = []; Editor.redoS = [];
    showScr('edit'); if (!Editor.inited) Editor.init();
    $('#eName').value = P.name; const lp = P; loadImgs(P).then(() => { if (Editor.P !== lp) return; Editor.loading = false; SC.clear(); EC.clear(); Editor.draw(); });
    Editor.setTab('Map'); Editor.maps(); Editor.palette(); Editor.tools(); requestAnimationFrame(() => { Editor.fit(true); });
    Guide.base[P.id] = Guide.sig(Editor.P); Guide.first();
  },
  show() { showScr('edit'); requestAnimationFrame(() => Editor.fit()); },
  save() { saveSoon(Editor.P); if (Editor.tool === 'event') { clearTimeout(Editor._evpT); Editor._evpT = setTimeout(() => Editor.evPanel(), 60); } },
  init() {
    Editor.inited = true;
    $('#eBack').onclick = async () => { clearTimeout(saveT); await DB.put(Editor.P); Home.show(); };
    $('#eName').oninput = e => { Editor.P.name = e.target.value; Editor.save(); };
    $('#eTest').onclick = () => { Guide.mark('test'); Editor.testSheet(); };
    $('#eHelp').onclick = () => Guide.sheet();
    $$('.etabs [data-tab]').forEach(b => (b.onclick = () => Editor.setTab(b.dataset.tab)));
    $('#mapSel').onchange = e => { Editor.m = Editor.P.maps.find(m => m.id === e.target.value); Editor.fit(true); if (Editor.tool === 'event') Editor.evPanel(); };
    $('#mapAdd').onclick = () => Editor.addMap();
    $('#mapSet').onclick = () => Editor.mapSettings();
    $('#mapWorld').onclick = () => worldMap(Editor.P);
    $('#mapFind').onclick = () => findSheet(Editor.P);
    $('#mapCheck').onclick = () => checkSheet(Editor.P);
    $('#mapEv').onclick = () => mapEvSheet(Editor.P, Editor.m);
    // もっと: あまり つかわない ボタンを 名前つきで ならべる
    $('#mapMore').onclick = () => { const body = h(`<div class="list"><button class="li" data-b="mapWorld">🗺 ワールドの 地図<small>マップどうしの つながりを 見る・マップを ひらく</small></button><button class="li" data-b="mapFind">🔍 さがす・置きかえ<small>ことば・スイッチ・アイテムを ぜんぶの イベントから さがす</small></button><button class="li" data-b="svList">📋 スイッチ・変数の 一覧<small>どの 番号を 何か所で つかっているか 見る</small></button><button class="li" data-b="mapCheck">🩺 ゲームの 健康診断<small>まちがいや わすれものを さがす</small></button><button class="li" data-b="mapEv">🎬 マップの イベント<small>マップに 入ったとき・ずっと うごく イベント</small></button></div>`), s = sheet({ title: '⋯ もっと', body }); $$('[data-b]', body).forEach(b => (b.onclick = () => { s.close(); if (b.dataset.b === 'svList') svListSheet(Editor.P); else $('#' + b.dataset.b).click(); })); };
    $('#undo').onclick = () => Editor.undo(); $('#redo').onclick = () => Editor.redo();
    $('#zfull').onclick = () => Editor.setFull(!$('#edit').classList.contains('mapfull')); $('#fUndo').onclick = () => Editor.undo(); $('#fRedo').onclick = () => Editor.redo();
    $('#zin').onclick = () => Editor.zoomAt(1.4); $('#zout').onclick = () => Editor.zoomAt(1 / 1.4);
    $('#zview').onclick = () => { Editor.showView = !Editor.showView; $('#zview').classList.toggle('on', Editor.showView); Editor.draw(); toast(Editor.showView ? '📐 ゲームで 見える はんいを 出します (さわった ところが まんなか)' : '📐 はんいを けしました'); };
    $$('#tools [data-t]').forEach(b => (b.onclick = () => { const t = b.dataset.t; if (t === 'sel' && Editor.tool === 'sel' && Editor.mclip) Editor.pasting = !Editor.pasting; else if (t !== Editor.tool) { Editor.pasting = false; Editor.selR = null; } Editor.tool = t; Editor.tools(); Editor.draw(); }));
    addEventListener('tilesready', () => { if (Editor.m) { Editor.draw(); if (Editor.tool !== 'event') Editor.palette(); } });
    $$('#mmode [data-mm]').forEach(b => (b.onclick = () => { Editor.tool = b.dataset.mm === 'ev' ? 'event' : Editor.lastDraw || 'pen'; Editor.tools(); Editor.draw(); }));
    $$('#layers [data-l]').forEach(b => (b.onclick = () => { Editor.layer = +b.dataset.l; if (['event', 'hand'].includes(Editor.tool)) Editor.tool = 'pen'; Editor.tools(); Editor.palette(); Editor.draw(); }));
    const cv = $('#mapCv'); Editor.cv = cv;
    new ResizeObserver(() => Editor.fit()).observe($('#mapWrap'));
    Editor.pointer(cv);
    cv.addEventListener('wheel', e => { e.preventDefault(); const r = cv.getBoundingClientRect(); Editor.zoomAt(e.deltaY < 0 ? 1.15 : 1 / 1.15, e.clientX - r.left, e.clientY - r.top); }, { passive: false });
    $$('#dseg [data-d]').forEach(b => (b.onclick = () => { Editor.dset = b.dataset.d; Editor.dq = ''; Editor.data(); }));
    setInterval(() => { if (Editor.tab === 'Map' && !$('#edit').classList.contains('hide') && Editor.m && Editor.m.L0.some(t => TILES[t] && TILES[t].anim)) { Editor.fr = (Editor.fr || 0) + 1; Editor.draw(); } }, 500);
  },
  setTab(t) { Editor.tab = t; $$('.etabs [data-tab]').forEach(b => b.classList.toggle('on', b.dataset.tab === t)); $$('#edit .tab').forEach(s => s.classList.toggle('hide', s.id !== 'tab' + t)); if (t === 'Map') requestAnimationFrame(() => Editor.fit()); if (t === 'Data') Editor.data(); if (t === 'Set') Editor.settings(); },
  maps() { const s = $('#mapSel'); s.innerHTML = Editor.P.maps.map(m => `<option value="${m.id}" ${m === Editor.m ? 'selected' : ''}>${esc(m.name)}</option>`).join(''); },
  tools() {
    const evm = Editor.tool === 'event'; if (!evm) Editor.lastDraw = Editor.tool;
    $$('#mmode [data-mm]').forEach(b => b.classList.toggle('on', (b.dataset.mm === 'ev') === evm));
    ['#tools', '#pcats', '#palette'].forEach(q => $(q).classList.toggle('hide', evm)); $('#evpanel').classList.toggle('hide', !evm); if (evm) Editor.evPanel();
    $$('#tools [data-t]').forEach(b => b.classList.toggle('on', b.dataset.t === Editor.tool));
    $$('#layers [data-l]').forEach(b => b.classList.toggle('on', +b.dataset.l === Editor.layer && Editor.tool !== 'event'));
    $('#palette').classList.toggle('dim', Editor.tool === 'event' || Editor.tool === 'hand'); $('#pcats').classList.toggle('dim', Editor.tool === 'event' || Editor.tool === 'hand');
    { const hn = $('#hint'); hn.classList.remove('fade'); clearTimeout(Editor._hintT); Editor._hintT = setTimeout(() => hn.classList.add('fade'), 5000); }
    $('#hint').textContent = { pen: 'なぞって ぬる・2本指で 移動とズーム・2本指で トン で もどす', rect: 'ドラッグで 四角く ぬる', fill: 'タップで おなじ所を ぬりつぶす', erase: 'なぞって けす', pick: 'タップした タイルを えらぶ', event: 'タップで イベントを 作る・ひらく・ドラッグで うごかす', hand: 'ドラッグで 移動・2本指で ズーム', sel: Editor.pasting ? '📋 ゆびを はなした 場所に はりつけ (ほかの マップでも OK)・もういちど「えらぶ」で はりつけを やめる' : 'ドラッグで はんいを えらぶ → コピー・切り取り・けす' + (Editor.mclip ? '・もういちど「えらぶ」で はりつけ' : '') }[Editor.tool];
    $('#palette').classList.toggle('dim', ['event', 'hand', 'sel'].includes(Editor.tool)); $('#pcats').classList.toggle('dim', ['event', 'hand', 'sel'].includes(Editor.tool));
  },
  // 敵の エリアを マップで ドラッグして えらぶ
  pickArea(cb) {
    Editor.areaPick = cb; const host = Editor.cv.parentElement, bar = h('<div class="areabar"><span>📍 マップを <b>ドラッグ</b>して エリアを えらんでね</span><button class="btn sm">やめる</button></div>'); host.append(bar);
    const end = r => { bar.remove(); Editor.areaPick = null; Editor.preview = null; Editor.draw(); cb(r); }; Editor.areaEnd = end; $('button', bar).onclick = () => end(null); Editor.draw();
  },
  // イベントの とき: パーツの かわりに この マップの イベント一覧
  evPanel() {
    const box = $('#evpanel'), m = Editor.m; if (!box || !m) return; const evs = m.events || [];
    box.innerHTML = `<p class="evhint">👆 マップの マスを タップ → <b>あいている マス</b>なら イベントを おく / <b>イベントの マス</b>なら ひらく。ドラッグで うごかせます。</p>`;
    const row = h('<div class="evchips"></div>');
    const mb = h(`<button class="evchip mev"><span>🎬</span>マップのイベント${(m.mevs || []).length ? ` (${m.mevs.length})` : ''}</button>`); mb.onclick = () => mapEvSheet(Editor.P, m); row.append(mb);
    evs.forEach(e => { const b = h(`<button class="evchip"><span>${partIcon(e)}</span></button>`); b.append(document.createTextNode(e.name || 'イベント')); b.append(h(`<small>${e.x},${e.y}</small>`)); b.onclick = () => Editor.eventAt({ x: e.x, y: e.y }); row.append(b); });
    if (!evs.length) row.append(h('<span class="note">まだ イベントが ありません</span>'));
    box.append(h(`<div class="evcnt">この マップの イベント: ${evs.length}こ (タップで ひらく)</div>`), row);
  },
  palette() {
    const box = $('#palette'); box.innerHTML = ''; const L = Editor.layer;
    // しゅるいの ボタン (すべて・しぜん・水…・さいきん)
    const inL = id => (L ? id >= 30 : id < 30), RC = (Editor.recent || (Editor.recent = (() => { try { return JSON.parse(localStorage.getItem('rpgRecentTiles') || '[]'); } catch (_) { return []; } })())).filter(id => TILES[id] && inL(id));
    const cats = [['', 'すべて'], ...TCATS.filter(([, , ids]) => ids.some(id => TILES[id] && (inL(id) || TILES[id].ex))).map(([k, n]) => [k, n]), ...(TILE_IDS.some(id => inL(id) && !TCATS.some(c => c[2].includes(id))) ? [['x', '🧩 その他']] : []), ...(RC.length ? [['r', '🕘 さいきん']] : [])];
    const pc = Editor.pcat || (Editor.pcat = {}); if (!cats.some(c => c[0] === (pc[L] || ''))) pc[L] = '';
    const cb = $('#pcats'); cb.innerHTML = cats.map(([k, n]) => `<button data-c="${k}" class="${(pc[L] || '') === k ? 'on' : ''}">${n}</button>`).join(''); $$('button', cb).forEach(x => (x.onclick = () => { pc[L] = x.dataset.c; Editor.palette(); }));
    const EXC = ['t', 'd', 'h'];
    if (L === 0 && EXC.includes(pc[0] || '')) { pc[1] = pc[0]; pc[0] = ''; Editor.layer = 1; Editor.tools(); return Editor.palette(); }
    const cur = pc[L] || '', okC = id => cur === '' ? true : cur === 'r' ? RC.includes(id) : cur === 'x' ? !TCATS.some(c => c[2].includes(id)) : (TCATS.find(c => c[0] === cur) || [, , []])[2].includes(id);
    if (L === 1) { const b = h(`<button class="pt ${Editor.tile[1] === 0 ? 'on' : ''}" title="なし"><span class="ptNone">なし</span></button>`); b.onclick = () => { Editor.tile[1] = 0; Editor.palette(); Editor.pickTool(); }; box.append(b); }
    // 絵の タイル: 大きな ものは まとめて おける (1マスずつも えらべる)
    if (EXC.includes(cur)) {
      // おきかた: grp まとめて おく / one 1マスずつ / mini 1マスに ちぢめた もの
      const MD = [['grp', '🧱<br>まとめて'], ['mini', '📦<br>1マスに<br>ちぢめる'], ['one', '🔍<br>1マス<br>ずつ']], md = Editor.texMode || 'grp';
      MD.forEach(([k, l]) => { const tg = h(`<button class="pt ptmode ${md === k ? 'on' : ''}" title="おきかた"><span>${l}</span></button>`); tg.onclick = () => { Editor.texMode = k; Editor.stamp = null; Editor.palette(); }; box.append(tg); });
      if (md === 'mini') {
        Object.entries(TGRP).filter(([, g]) => g.cat === cur && TILES[g.mini]).forEach(([k, g]) => { const id = g.mini, T = TILES[id];
          const b = h(`<button class="pt ${Editor.tile[1] === id && !Editor.stamp ? 'on' : ''}" title="${esc(g.n)}"><canvas width="32" height="32"></canvas>${T.p ? '' : '<i class="np">×</i>'}</button>`), c = $('canvas', b).getContext('2d'); c.imageSmoothingEnabled = false; c.drawImage(tileCv(1), 0, 0, 32, 32); c.drawImage(tileCv(id), 0, 0, 32, 32);
          b.onclick = () => { Editor.stamp = null; Editor.tile[1] = id; Editor.layer = 1; $$('.pt', box).forEach(x => x.classList.toggle('on', x === b)); Editor.pickTool(); Editor.tools(); toast(`${g.n} (1マス)${T.p ? '' : '(通れない)'}`); };
          box.append(b); });
        return;
      }
      if (md === 'grp') {
        Object.entries(TGRP).filter(([, g]) => g.cat === cur).forEach(([k, g]) => {
          const b = h(`<button class="pt ${Editor.stamp === k ? 'on' : ''}" title="${esc(g.n)}"><canvas width="40" height="40"></canvas></button>`), c = $('canvas', b).getContext('2d'), z = 40 / Math.max(g.w, g.h), ox = (40 - g.w * z) / 2, oy = 40 - g.h * z; c.imageSmoothingEnabled = false;
          g.ids.forEach((row, gy) => row.forEach((id, gx) => { if (id && TILES[id]) c.drawImage(tileCv(id), ox + gx * z, oy + gy * z, z, z); }));
          b.onclick = () => { Editor.stamp = k; Editor.layer = 1; $$('.pt', box).forEach(x => x.classList.toggle('on', x === b)); Editor.pickTool(); Editor.tools(); toast(`${g.n} (${g.w}×${g.h}マス): タップした マスを 左上に して まとめて おきます`); };
          box.append(b);
        });
        return;
      }
    }
    (cur === 'r' ? RC : TILE_IDS.filter(id => inL(id) && okC(id) && !(EXC.includes(cur) && id >= 400))).forEach(id => {
      const T = TILES[id], b = h(`<button class="pt ${Editor.tile[L] === id && !Editor.stamp ? 'on' : ''}"><canvas width="32" height="32"></canvas>${T.p ? '' : '<i class="np">×</i>'}${T.over ? '<i class="ov">↑</i>' : ''}</button>`);
      const c = $('canvas', b).getContext('2d'); c.imageSmoothingEnabled = false; if (L) c.drawImage(tileCv(1), 0, 0, 32, 32); if (TILES[id].quad) for (let q = 0; q < 4; q++) c.drawImage(tileCv(id, q), (q % 2) * 16, (q >> 1) * 16, 16, 16); else c.drawImage(tileCv(id), 0, 0, 32, 32);
      b.onclick = () => { Editor.stamp = null; Editor.tile[L] = id; Editor.recent = [id, ...(Editor.recent || []).filter(x => x !== id)].slice(0, 12); try { localStorage.setItem('rpgRecentTiles', JSON.stringify(Editor.recent)); } catch (_) { } if (cur !== 'r') Editor.palette(); else $$('.pt', box).forEach(x => x.classList.toggle('on', x === b)); Editor.pickTool(); toast(`${T.n}${T.p ? '' : '(通れない)'}${T.over ? '(キャラの上に出る)' : ''}`); };
      box.append(b);
    });
    const on = $('.pt.on', box); if (on) on.scrollIntoView({ block: 'nearest', inline: 'nearest' });
  },
  pickTool() { if (['event', 'hand', 'pick', 'erase'].includes(Editor.tool)) { Editor.tool = 'pen'; Editor.tools(); Editor.draw(); } },
  /* --- 表示 --- */
  fit(reset) {
    const w = $('#mapWrap'), cv = Editor.cv, r = w.getBoundingClientRect(); if (!r.width) return;
    const dpr = Math.min(3, devicePixelRatio || 1); cv.width = Math.round(r.width * dpr); cv.height = Math.round(r.height * dpr); cv.style.width = r.width + 'px'; cv.style.height = r.height + 'px'; Editor.dpr = dpr; Editor.vw = r.width; Editor.vh = r.height;
    if (reset) { const m = Editor.m; Editor.z = Math.max(matchMedia('(pointer: coarse)').matches ? 1.5 : 1, Math.min(3, Math.min(r.width / (m.w * 16), r.height / (m.h * 16)) * 0.98)); if (m.w * 16 * Editor.z > r.width * 1.05) Editor.z = Math.max(Editor.z, 2); Editor.ox = (r.width - m.w * 16 * Editor.z) / 2; Editor.oy = (r.height - m.h * 16 * Editor.z) / 2; if (Editor.ox < 0) Editor.ox = Math.min(0, r.width / 2 - Editor.P.start.x * 16 * Editor.z); if (Editor.oy < 0) Editor.oy = Math.min(0, r.height / 2 - Editor.P.start.y * 16 * Editor.z); Editor.clamp(); }
    Editor.draw();
  },
  // スマホ: マップを 画面いっぱいに (上の バー・下の タブを かくす)
  setFull(on) { $('#edit').classList.toggle('mapfull', on); $('#zfull').classList.toggle('on', on); $('#zfull').textContent = on ? '✕' : '⛶'; if (on) toast('マップを 大きく しました。✕ で もどります'); requestAnimationFrame(() => Editor.fit()); },
  // ルーペ: 指で かくれる ところを 指の 上に 大きく 見せる
  drawLoupe() {
    let L = $('#loupe'); const o = Editor.loupe;
    if (!o) { if (L) L.classList.add('hide'); return; }
    if (!L) { L = h('<canvas id="loupe" class="hide"></canvas>'); $('#mapWrap').append(L); }
    const S = 132, d = Editor.dpr, z = Editor.z, cv = Editor.cv; if (L.width !== Math.round(S * d)) { L.width = L.height = Math.round(S * d); L.style.width = L.style.height = S + 'px'; }
    const k = L.getContext('2d'); k.imageSmoothingEnabled = false; k.fillStyle = '#2a2b3a'; k.fillRect(0, 0, L.width, L.height);
    const cs = 16 * z * d, cx = (Editor.ox + (o.c.x + .5) * 16 * z) * d, cy = (Editor.oy + (o.c.y + .5) * 16 * z) * d, half = cs * 2.5;
    k.drawImage(cv, cx - half, cy - half, half * 2, half * 2, 0, 0, L.width, L.height);
    const u = L.width / 5; k.lineWidth = 4 * d; k.strokeStyle = '#fff'; k.strokeRect(u * 2, u * 2, u, u); k.lineWidth = 2 * d; k.strokeStyle = '#ff3b6b'; k.strokeRect(u * 2, u * 2, u, u);
    let x = o.q.x - S / 2, y = o.q.y - S - 60; if (y < 4) { y = 4; x = o.q.x < Editor.vw / 2 ? o.q.x + 56 : o.q.x - S - 56; }
    x = Math.max(4, Math.min(Editor.vw - S - 4, x)); L.style.left = x + 'px'; L.style.top = y + 'px'; L.classList.remove('hide');
  },
  clamp() { const m = Editor.m, mw = m.w * 16 * Editor.z, mh = m.h * 16 * Editor.z, pad = 60; Editor.ox = Math.min(Editor.vw - pad, Math.max(pad - mw, Editor.ox)); Editor.oy = Math.min(Editor.vh - pad, Math.max(pad - mh, Editor.oy)); },
  zoomAt(k, x = Editor.vw / 2, y = Editor.vh / 2) { const z0 = Editor.z, z = Math.max(0.5, Math.min(8, z0 * k)); Editor.ox = x - (x - Editor.ox) * z / z0; Editor.oy = y - (y - Editor.oy) * z / z0; Editor.z = z; Editor.clamp(); Editor.draw(); },
  draw() {
    const cv = Editor.cv, m = Editor.m; if (!cv || !m || !cv.width) return; const c = cv.getContext('2d'), d = Editor.dpr, z = Editor.z, fr = Editor.fr || 0;
    c.setTransform(1, 0, 0, 1, 0, 0); c.fillStyle = '#2a2b3a'; c.fillRect(0, 0, cv.width, cv.height);
    if (Editor.loading) { c.fillStyle = '#8890b0'; c.font = `${13 * d}px sans-serif`; c.textAlign = 'center'; c.fillText('よみこみちゅう…', cv.width / 2, cv.height / 2); return; }
    c.setTransform(d * z, 0, 0, d * z, d * Editor.ox, d * Editor.oy); c.imageSmoothingEnabled = false;
    const x0 = Math.max(0, Math.floor(-Editor.ox / z / 16)), y0 = Math.max(0, Math.floor(-Editor.oy / z / 16)), x1 = Math.min(m.w, Math.ceil((Editor.vw - Editor.ox) / z / 16)), y1 = Math.min(m.h, Math.ceil((Editor.vh - Editor.oy) / z / 16));
    const ev = Editor.tool === 'event', up = Editor.layer === 1 && !ev;
    for (let y = y0; y < y1; y++) for (let x = x0; x < x1; x++) { const a = tileAt0(m, x, y, fr); if (a) c.drawImage(a, x * 16, y * 16); else { c.fillStyle = '#000'; c.fillRect(x * 16, y * 16, 16, 16); } }
    if (up) { c.fillStyle = 'rgba(20,20,40,.25)'; c.fillRect(0, 0, m.w * 16, m.h * 16); }
    for (let y = y0; y < y1; y++) for (let x = x0; x < x1; x++) { const b = m.L1[y * m.w + x]; if (b && TILES[b]) c.drawImage(tileXY(b, x, y, fr), x * 16, y * 16, 16, 16); }
    if (Editor.tool === 'sel' && Editor.selR && !Editor.pasting) { const p = Editor.selR; c.save(); c.fillStyle = 'rgba(90,200,255,.18)'; c.fillRect(p.x * 16, p.y * 16, p.w * 16, p.h * 16); c.setLineDash([4 / z, 3 / z]); c.strokeStyle = '#5ac8ff'; c.lineWidth = 2 / z; c.strokeRect(p.x * 16, p.y * 16, p.w * 16, p.h * 16); c.restore(); }
    if (Editor.tool === 'sel' && Editor.pasting && Editor.mclip && Editor.pasteAt) { const K = Editor.mclip, q = Editor.pasteAt; c.save(); c.globalAlpha = 0.7; for (let y = 0; y < K.h; y++) for (let x = 0; x < K.w; x++) { const X = q.x + x, Y = q.y + y; if (X < 0 || Y < 0 || X >= m.w || Y >= m.h) continue; const a = TILES[K.L0[y * K.w + x]], b = K.L1[y * K.w + x]; if (a) c.drawImage(tileXY(K.L0[y * K.w + x], X, Y, fr), X * 16, Y * 16, 16, 16); if (b && TILES[b]) c.drawImage(tileXY(b, X, Y, fr), X * 16, Y * 16, 16, 16); } c.globalAlpha = 1; c.strokeStyle = '#7dffa0'; c.lineWidth = 2 / z; c.strokeRect(q.x * 16, q.y * 16, K.w * 16, K.h * 16); c.restore(); }
    if (Editor.preview) { const p = Editor.preview; c.fillStyle = 'rgba(255,230,128,.35)'; c.fillRect(p.x * 16, p.y * 16, p.w * 16, p.h * 16); c.strokeStyle = '#ffe680'; c.lineWidth = 1 / z * 2; c.strokeRect(p.x * 16, p.y * 16, p.w * 16, p.h * 16); }
    // ゲームで 見える はんい (よこ 15×11 / たて 15×24 = パッドより 上)
    if (Editor.showView) { const P = Editor.P, o = P.orient || '', vc = Editor.vc || (P.start && P.start.map === m.id ? P.start : { x: m.w >> 1, y: m.h >> 1 }); c.save(); c.setLineDash([5 / z, 3 / z]); c.lineWidth = 2 / z; c.font = 'bold 8px sans-serif'; c.textAlign = 'left';
      [['land', 15, 11, 'rgba(90,200,255,.95)', '🖥 よこ向き'], ['port', 15, 24, 'rgba(255,200,70,.95)', '📱 たて向き']].filter(f => !o || o === f[0]).forEach(([, vw, vh, col, lb]) => { const x0 = Math.max(0, Math.min(Math.max(0, m.w - vw), vc.x - (vw >> 1))), y0 = Math.max(0, Math.min(Math.max(0, m.h - vh), vc.y - (vh >> 1))); c.strokeStyle = col; c.strokeRect(x0 * 16, y0 * 16, vw * 16, vh * 16); c.fillStyle = col; c.fillText(lb, x0 * 16 + 3, y0 * 16 + 10); });
      c.restore(); }
    { const A = (m.enc && m.enc.areas) || []; if (A.length) { c.save(); c.setLineDash([4 / z, 3 / z]); c.lineWidth = 1.5 / z; c.font = 'bold 7px sans-serif'; c.textAlign = 'left'; A.forEach((a, i) => { if (!(a.w > 0 && a.h > 0)) return; c.strokeStyle = a.rate > 0 ? 'rgba(255,90,90,.9)' : 'rgba(120,220,140,.9)'; c.fillStyle = a.rate > 0 ? 'rgba(255,90,90,.08)' : 'rgba(120,220,140,.08)'; c.fillRect(a.x * 16, a.y * 16, a.w * 16, a.h * 16); c.strokeRect(a.x * 16, a.y * 16, a.w * 16, a.h * 16); c.fillStyle = c.strokeStyle; c.fillText((a.rate > 0 ? '👾 ' : '🛡 ') + (a.name || 'エリア' + (i + 1)), a.x * 16 + 2, a.y * 16 + 8); }); c.restore(); } }
    m.events.forEach(e => { const p = e.pages[0]; c.globalAlpha = ev ? 1 : 0.85; if (p && p.spr && p.spr !== 'none') drawSprite(c, p.spr, e.x * 16, e.y * 16 - (p.spr.startsWith('o:') ? 0 : 2), p.dir || 0, 0, Editor.P); c.globalAlpha = 1; c.strokeStyle = ev ? '#ffe680' : 'rgba(255,230,128,.55)'; c.lineWidth = 1 / z * (ev ? 2 : 1); c.strokeRect(e.x * 16 + 0.5, e.y * 16 + 0.5, 15, 15); if (!p || p.spr === 'none' || !p.spr) { c.fillStyle = 'rgba(255,230,128,.3)'; c.fillRect(e.x * 16 + 1, e.y * 16 + 1, 14, 14); c.font = '9px sans-serif'; c.fillStyle = '#fff'; c.textAlign = 'center'; c.fillText('★', e.x * 16 + 8, e.y * 16 + 11); } });
    if (Editor.P.start.map === m.id) { const s = Editor.P.start; c.fillStyle = 'rgba(80,200,255,.35)'; c.fillRect(s.x * 16, s.y * 16, 16, 16); c.strokeStyle = '#4ad0ff'; c.lineWidth = 2 / z; c.strokeRect(s.x * 16 + 1, s.y * 16 + 1, 14, 14); c.font = 'bold 8px sans-serif'; c.fillStyle = '#fff'; c.textAlign = 'center'; c.fillText('S', s.x * 16 + 8, s.y * 16 + 6); }
    if (z * d >= 2.5) { c.strokeStyle = 'rgba(255,255,255,.12)'; c.lineWidth = 1 / z / d; c.beginPath(); for (let x = x0; x <= x1; x++) { c.moveTo(x * 16, y0 * 16); c.lineTo(x * 16, y1 * 16); } for (let y = y0; y <= y1; y++) { c.moveTo(x0 * 16, y * 16); c.lineTo(x1 * 16, y * 16); } c.stroke(); }
    if (Editor.cell && Editor.cell.map === m.id) { const q = Editor.cell; c.strokeStyle = '#ff3b6b'; c.lineWidth = 2 / z; c.strokeRect(q.x * 16 + 1, q.y * 16 + 1, 14, 14); }
    c.strokeStyle = 'rgba(255,255,255,.5)'; c.lineWidth = 1 / z; c.strokeRect(0, 0, m.w * 16, m.h * 16);
    Editor.drawLoupe();
  },
  /* --- タッチ --- */
  pointer(cv) {
    const P = new Map(); let mode = null, start = null, pend = null, last = null, g0 = null, moved = false, dragEv = null, touch = false;
    const lp = q => { const on = touch && (['paint', 'stamp', 'area', 'sel', 'paste'].includes(mode) || (mode === 'event' && dragEv)); if (on || Editor.loupe) { Editor.loupe = on ? { q, c: cellOf(q.x, q.y) } : null; Editor.drawLoupe(); } };
    const cellOf = (x, y) => ({ x: Math.floor((x - Editor.ox) / Editor.z / 16), y: Math.floor((y - Editor.oy) / Editor.z / 16) });
    const loc = e => { const r = cv.getBoundingClientRect(); return { x: e.clientX - r.left, y: e.clientY - r.top }; };
    const inMap = q => q.x >= 0 && q.y >= 0 && q.x < Editor.m.w && q.y < Editor.m.h;
    const begin = q => {
      const t = Editor.tool; moved = false; if (Editor.showView) { Editor.vc = cellOf(q.x, q.y); }
      if (Editor.areaPick) { mode = 'area'; start = cellOf(q.x, q.y); Editor.preview = { x: start.x, y: start.y, w: 1, h: 1 }; Editor.draw(); return; }
      if (t === 'hand') { mode = 'pan'; return; }
      if (t === 'sel') { const c = cellOf(q.x, q.y); if (Editor.pasting && Editor.mclip) { mode = 'paste'; Editor.pasteAt = Editor.pasteOrg(c); } else { mode = 'sel'; start = c; Editor.selR = null; Editor.preview = Editor.selClamp(c, c); } Editor.draw(); return; }
      if (t === 'event') { const c = cellOf(q.x, q.y); dragEv = Editor.m.events.find(e => e.x === c.x && e.y === c.y) || null; mode = 'event'; start = c; return; }
      mode = 'paint'; Editor.snap(); start = cellOf(q.x, q.y); last = start;
      if (t === 'pen' && Editor.stamp && Editor.layer === 1 && TGRP[Editor.stamp]) { Editor.stampAt(start); mode = 'stamp'; return; }
      if (t === 'pen' || t === 'erase') Editor.paint(start);
      if (t === 'rect') { Editor.preview = { x: start.x, y: start.y, w: 1, h: 1 }; Editor.draw(); }
    };
    cv.addEventListener('pointerdown', e => {
      cv.setPointerCapture(e.pointerId); const q = loc(e); P.set(e.pointerId, q); touch = e.pointerType !== 'mouse';
      if (P.size === 1) { pend = { q, t: setTimeout(() => { if (pend) { begin(pend.q); lp(pend.q); pend = null; } }, 70) }; g0 = null; }
      else if (P.size === 2) { if (pend) { clearTimeout(pend.t); pend = null; } const wp = !!mode; if (mode === 'paint') { Editor.undo(true); Editor.preview = null; } mode = 'gest'; Editor.loupe = null; const [a, b] = [...P.values()]; g0 = { d: Math.hypot(a.x - b.x, a.y - b.y), cx: (a.x + b.x) / 2, cy: (a.y + b.y) / 2, z: Editor.z, ox: Editor.ox, oy: Editor.oy, t: Date.now(), wp }; Editor.draw(); }
    });
    cv.addEventListener('pointermove', e => {
      if (!P.has(e.pointerId)) return; const q = loc(e), p0 = P.get(e.pointerId); P.set(e.pointerId, q);
      if (pend) { if (Math.hypot(q.x - pend.q.x, q.y - pend.q.y) > 5) { clearTimeout(pend.t); const pq = pend.q; pend = null; begin(pq); } else return; }
      if (mode === 'gest' && P.size >= 2) { const [a, b] = [...P.values()], d = Math.hypot(a.x - b.x, a.y - b.y), cx = (a.x + b.x) / 2, cy = (a.y + b.y) / 2, z = Math.max(0.5, Math.min(8, g0.z * d / g0.d)); Editor.z = z; Editor.ox = cx - (g0.cx - g0.ox) * z / g0.z; Editor.oy = cy - (g0.cy - g0.oy) * z / g0.z; Editor.clamp(); Editor.draw(); return; }
      if (mode === 'pan') { Editor.ox += q.x - p0.x; Editor.oy += q.y - p0.y; Editor.clamp(); Editor.draw(); return; }
      const c = cellOf(q.x, q.y);
      if (mode === 'paint') {
        if (Editor.tool === 'pen' || Editor.tool === 'erase') { const n = Math.max(Math.abs(c.x - last.x), Math.abs(c.y - last.y)); for (let i = 1; i <= n; i++) Editor.paint({ x: Math.round(last.x + (c.x - last.x) * i / n), y: Math.round(last.y + (c.y - last.y) * i / n) }); last = c; }
        if (Editor.tool === 'rect') { Editor.preview = { x: Math.min(start.x, c.x), y: Math.min(start.y, c.y), w: Math.abs(c.x - start.x) + 1, h: Math.abs(c.y - start.y) + 1 }; Editor.draw(); }
      }
      if (mode === 'sel') { Editor.preview = Editor.selClamp(start, c); Editor.draw(); }
      if (mode === 'paste') { Editor.pasteAt = Editor.pasteOrg(c); Editor.draw(); }
      if (mode === 'area') { const m = Editor.m, cl = (v, n) => Math.max(0, Math.min(n - 1, v)), ax = cl(Math.min(start.x, c.x), m.w), ay = cl(Math.min(start.y, c.y), m.h), bx = cl(Math.max(start.x, c.x), m.w), by = cl(Math.max(start.y, c.y), m.h); Editor.preview = { x: ax, y: ay, w: bx - ax + 1, h: by - ay + 1 }; Editor.draw(); }
      if (mode === 'event' && dragEv && (c.x !== start.x || c.y !== start.y) && inMap(c) && !Editor.m.events.some(e => e !== dragEv && e.x === c.x && e.y === c.y)) { if (!moved) Editor.snap(); moved = true; dragEv.x = c.x; dragEv.y = c.y; start = c; Editor.draw(); }
      lp(q);
    });
    const up = e => {
      if (!P.has(e.pointerId)) return; const q = P.get(e.pointerId); P.delete(e.pointerId); Editor.loupe = null;
      if (pend) { clearTimeout(pend.t); const pq = pend.q; pend = null; begin(pq); }
      if (mode === 'gest') { if (g0 && !g0.wp && !g0.done && Date.now() - g0.t < 300 && Math.abs(Editor.z / g0.z - 1) < 0.06 && Math.abs(Editor.ox - g0.ox) < 14 && Math.abs(Editor.oy - g0.oy) < 14) { g0.done = true; Editor.z = g0.z; Editor.ox = g0.ox; Editor.oy = g0.oy; Editor.undo(); toast('↶ もとに もどしました (2本指で トン)'); } if (g0) g0.done = true; if (P.size === 0) mode = null; return; }
      if (P.size) return;
      const c = cellOf(q.x, q.y), t = Editor.tool;
      if (mode === 'paint') {
        if (t === 'rect' && Editor.preview) { const p = Editor.preview; Editor.preview = null; for (let y = p.y; y < p.y + p.h; y++) for (let x = p.x; x < p.x + p.w; x++) Editor.paint({ x, y }, true); Editor.draw(); }
        if (t === 'fill' && inMap(c)) Editor.flood(c);
        if (t === 'pick' && inMap(c)) { const m = Editor.m, i = c.y * m.w + c.x; if (m.L1[i] && Editor.layer === 1) Editor.tile[1] = m.L1[i]; else if (m.L1[i] && Editor.layer === 0) { Editor.layer = 1; Editor.tile[1] = m.L1[i]; } else { Editor.layer = 0; Editor.tile[0] = m.L0[i]; } Editor.tool = 'pen'; Editor.tools(); Editor.palette(); Editor.undoS.pop(); }
        Editor.commit();
      }
      if (mode === 'stamp') Editor.commit();
      if (mode === 'sel') { const r = Editor.preview; Editor.preview = null; mode = null; Editor.selR = r; Editor.draw(); if (r) Editor.selMenu(); return; }
      if (mode === 'paste') { mode = null; Editor.pasteClip(Editor.pasteAt); return; }
      if (mode === 'area') { const r = Editor.preview; mode = null; if (r && Editor.areaEnd) Editor.areaEnd({ x: r.x, y: r.y, w: r.w, h: r.h }); return; }
      if (mode === 'event') { if (moved) Editor.commit(); else if (inMap(c)) Editor.eventAt(c); }
      Editor.cell = inMap(c) ? { map: Editor.m.id, x: c.x, y: c.y } : Editor.cell;
      mode = null; dragEv = null; Editor.draw();
    };
    cv.addEventListener('pointerup', up); cv.addEventListener('pointercancel', up);
  },
  // --- えらぶ: はんいの コピー・切り取り・はりつけ (Editor.mclip = { w, h, L0, L1, ev: [イベント (x, y は はんいの 中の 位置)] }) ---
  selClamp(a, b) { const m = Editor.m, cl = (v, n) => Math.max(0, Math.min(n - 1, v)), ax = cl(Math.min(a.x, b.x), m.w), ay = cl(Math.min(a.y, b.y), m.h), bx = cl(Math.max(a.x, b.x), m.w), by = cl(Math.max(a.y, b.y), m.h); return { x: ax, y: ay, w: bx - ax + 1, h: by - ay + 1 }; },
  pasteOrg(c) { const K = Editor.mclip; return { x: c.x - (K.w >> 1), y: c.y - (K.h >> 1) }; },   // ゆびが はんいの まんなかに くる
  selIn(r, e) { return e.x >= r.x && e.y >= r.y && e.x < r.x + r.w && e.y < r.y + r.h; },
  selCopy(r, withEv) {
    const m = Editor.m, K = { w: r.w, h: r.h, L0: [], L1: [], ev: [] };
    for (let y = 0; y < r.h; y++) for (let x = 0; x < r.w; x++) { const i = (r.y + y) * m.w + r.x + x; K.L0.push(m.L0[i]); K.L1.push(m.L1[i]); }
    if (withEv) K.ev = m.events.filter(e => Editor.selIn(r, e)).map(e => ({ ...clone(e), x: e.x - r.x, y: e.y - r.y }));
    Editor.mclip = K;
  },
  selClear(r, withEv) { const m = Editor.m; for (let y = r.y; y < r.y + r.h; y++) for (let x = r.x; x < r.x + r.w; x++) { m.L0[y * m.w + x] = 1; m.L1[y * m.w + x] = 0; } if (withEv) m.events = m.events.filter(e => !Editor.selIn(r, e)); },
  pasteClip(q) {
    const K = Editor.mclip, m = Editor.m; if (!K || !q) return; Editor.snap(); let n = 0;
    for (let y = 0; y < K.h; y++) for (let x = 0; x < K.w; x++) { const X = q.x + x, Y = q.y + y; if (X < 0 || Y < 0 || X >= m.w || Y >= m.h) continue; m.L0[Y * m.w + X] = K.L0[y * K.w + x]; m.L1[Y * m.w + X] = K.L1[y * K.w + x]; n++; }
    if (K.ev.length) { const r = { x: q.x, y: q.y, w: K.w, h: K.h }; m.events = m.events.filter(e => !Editor.selIn(r, e)); K.ev.forEach(e0 => { const X = q.x + e0.x, Y = q.y + e0.y; if (X < 0 || Y < 0 || X >= m.w || Y >= m.h) return; const e = clone(e0); e.id = uid(); e.x = X; e.y = Y; m.events.push(e); }); }
    Editor.save(); Editor.draw(); toast(n ? `はりつけました (${K.w}×${K.h})` : 'マップの そとです');
  },
  selMenu() {
    const r = Editor.selR, m = Editor.m; if (!r) return; const ne = m.events.filter(e => Editor.selIn(r, e)).length, wk = 'rpgSelEv', we = () => localStorage.getItem(wk) !== '0';
    const body = h(`<div><p class="note">${r.w}×${r.h} マス を えらびました${ne ? ` (イベント ${ne}こ)` : ''}。コピーした ものは ほかの マップにも はりつけられます。</p>
      ${ne ? `<label style="display:flex;gap:8px;align-items:center;margin:6px 0 10px"><input type="checkbox" id="selEv" ${we() ? 'checked' : ''}> イベントも いっしょに</label>` : ''}
      <div class="list"><button class="li" data-a="copy">⧉ コピー<small>はりつけモードに なります</small></button><button class="li" data-a="cut">✂️ 切り取り<small>コピーして、もとの 場所は けす</small></button><button class="li" data-a="del">🧽 けす<small>タイル${ne ? 'と イベント' : ''}を けす</small></button>${Editor.mclip ? `<button class="li" data-a="paste">📋 まえに コピーした ものを はりつける<small>${Editor.mclip.w}×${Editor.mclip.h} マス</small></button>` : ''}</div></div>`);
    const s = sheet({ title: '✂️ えらんだ はんい', body, onClose: () => { if (!Editor.pasting) { Editor.selR = null; Editor.draw(); } } });
    const cb = $('#selEv', body); if (cb) cb.onchange = () => localStorage.setItem(wk, cb.checked ? '1' : '0');
    const withEv = () => !!ne && (cb ? cb.checked : we());
    $$('[data-a]', body).forEach(b => (b.onclick = () => {
      const a = b.dataset.a;
      if (a === 'copy' || a === 'cut') { Editor.selCopy(r, withEv()); if (a === 'cut') { Editor.snap(); Editor.selClear(r, withEv()); Editor.save(); } Editor.pasting = true; toast(a === 'cut' ? '切り取りました。はりつけたい 場所を タップしてね' : 'コピーしました。はりつけたい 場所を タップしてね'); }
      if (a === 'del') { Editor.snap(); Editor.selClear(r, withEv()); Editor.save(); toast('けしました'); }
      if (a === 'paste') Editor.pasting = true;
      Editor.selR = null; Editor.pasteAt = null; s.close(); Editor.tools(); Editor.draw();
    }));
  },
  stampAt(c) {
    const g = TGRP[Editor.stamp], m = Editor.m; if (!g) return;
    g.ids.forEach((row, gy) => row.forEach((id, gx) => { const x = c.x + gx, y = c.y + gy; if (id && x >= 0 && y >= 0 && x < m.w && y < m.h) m.L1[y * m.w + x] = id; }));
    Editor.draw();
  },
  paint(c, nodraw) {
    const m = Editor.m; if (c.x < 0 || c.y < 0 || c.x >= m.w || c.y >= m.h) return; const i = c.y * m.w + c.x;
    if (Editor.tool === 'erase') { if (Editor.layer) m.L1[i] = 0; else { m.L0[i] = 1; m.L1[i] = 0; } }
    else if (Editor.layer) m.L1[i] = Editor.tile[1]; else m.L0[i] = Editor.tile[0];
    if (!nodraw) Editor.draw();
  },
  flood(c) {
    const m = Editor.m, L = Editor.layer ? m.L1 : m.L0, from = L[c.y * m.w + c.x], to = Editor.tile[Editor.layer]; if (from === to) return;
    const st = [c.y * m.w + c.x]; while (st.length) { const i = st.pop(); if (L[i] !== from) continue; L[i] = to; const x = i % m.w, y = (i / m.w) | 0; if (x > 0) st.push(i - 1); if (x < m.w - 1) st.push(i + 1); if (y > 0) st.push(i - m.w); if (y < m.h - 1) st.push(i + m.w); }
    Editor.draw();
  },
  snap() { const m = Editor.m; Editor.undoS.push({ id: m.id, L0: m.L0.slice(), L1: m.L1.slice(), ev: JSON.stringify(m.events), w: m.w, h: m.h }); if (Editor.undoS.length > 40) Editor.undoS.shift(); Editor.redoS = []; },
  commit() { Editor.save(); },
  restore(s) { const m = Editor.P.maps.find(m => m.id === s.id); if (!m) return; const cur = { id: m.id, L0: m.L0.slice(), L1: m.L1.slice(), ev: JSON.stringify(m.events), w: m.w, h: m.h }; m.L0 = s.L0; m.L1 = s.L1; m.events = JSON.parse(s.ev); m.w = s.w; m.h = s.h; if (Editor.m.id !== m.id) { Editor.m = m; Editor.maps(); } return cur; },
  undo(silent) { const s = Editor.undoS.pop(); if (!s) return silent || toast('もどせる ものが ありません'); const cur = Editor.restore(s); if (!silent && cur) Editor.redoS.push(cur); Editor.draw(); Editor.save(); },
  redo() { const s = Editor.redoS.pop(); if (!s) return; const cur = Editor.restore(s); if (cur) Editor.undoS.push(cur); Editor.draw(); Editor.save(); },
  /* --- イベント --- */
  eventAt(c) {
    const m = Editor.m, ev = m.events.find(e => e.x === c.x && e.y === c.y);
    if (ev) return editEvent(Editor.P, m, ev, r => { if (!r) return; Editor.snap(); if (r === 'delete') m.events.splice(m.events.indexOf(ev), 1); else Object.assign(ev, r); Editor.save(); Editor.draw(); });
    const pm = localStorage.getItem('rpgPlaceMode') === 'full' ? 'full' : 'easy', clipB = Editor.clip ? `<button class="cbtn" data-k="paste"><span>📋</span>はりつけ</button>` : '';
    const partsH = (Editor.P.parts || []).length ? `<p class="note">📦 部品箱 (✕で 部品箱から けす)</p><div class="cgrid">${Editor.P.parts.map(q => `<button class="cbtn part" data-p="${q.id}"><span>${partIcon(q.ev)}</span>${esc(q.name)}<i class="pdel" data-pd="${q.id}">✕</i></button>`).join('')}</div>` : '';
    const body = h(`<div class="place"><p class="note">(${c.x}, ${c.y}) に なにを おく？</p>
      <div class="evmode"><button data-m="easy">✨ かんたん作成</button><button data-m="full">🛠 イベント作成</button></div>
      <div data-pane="easy"><p class="note">しゅるいを えらぶと、項目を うめるだけで できます。</p><div class="cgrid">${Object.entries(TEMPLATES).filter(([k]) => k !== 'blank').map(([k, t]) => `<button class="cbtn" data-k="${k}"><span>${t.i}</span>${esc(t.n)}</button>`).join('')}</div></div>
      <div data-pane="full"><p class="note">からっぽの イベントから、ページ・条件・コマンドを じぶんで くみたてます。</p><div class="cgrid"><button class="cbtn" data-k="blank"><span>🛠</span>からっぽから つくる</button>${clipB}<button class="cbtn" data-k="start"><span>🚩</span>スタート地点</button></div>${partsH}</div></div>`);
    const setPM = v => { localStorage.setItem('rpgPlaceMode', v); $$('.evmode button', body).forEach(b => b.classList.toggle('on', b.dataset.m === v)); $$('[data-pane]', body).forEach(d => (d.style.display = d.dataset.pane === v ? '' : 'none')); };
    $$('.evmode button', body).forEach(b => (b.onclick = () => setPM(b.dataset.m))); setPM(pm);
    const s = sheet({ title: 'イベントを おく', body });
    $$('[data-p]', body).forEach(b => (b.onclick = async ev => {
      const pd = ev.target.closest('[data-pd]'); if (pd) { ev.stopPropagation(); const q = Editor.P.parts.find(x => x.id === pd.dataset.pd); if (q && await ask(`「${q.name}」を 部品箱から けしますか？`, 'けす', 'やめる', true)) { Editor.P.parts = Editor.P.parts.filter(x => x !== q); Editor.save(); s.close(); Editor.eventAt(c); } return; }
      s.close(); const q = Editor.P.parts.find(x => x.id === b.dataset.p); if (!q) return; const e = clone(q.ev); e.id = uid(); e.x = c.x; e.y = c.y;
      Editor.snap(); m.events.push(e); Editor.save(); Editor.draw(); toast(`「${q.name}」を おきました`);
    }));
    $$('[data-k]', body).forEach(b => (b.onclick = async () => {
      s.close(); const k = b.dataset.k; let pick;
      if (TEMPLATES[k] && TEMPLATES[k].pick === 'enemy') { if (!Editor.P.enemies.length) return toast('さきに 敵を 作ってね'); pick = await pickEnemy(Editor.P); if (!pick) return; await loadImgs(Editor.P); }
      if (k === 'start') { Editor.P.start = { map: m.id, x: c.x, y: c.y }; Editor.save(); Editor.draw(); toast('スタート地点を ここにしました'); return; }
      const e = k === 'paste' ? clone(Editor.clip) : TEMPLATES[k === 'ezpick' ? 'blank' : k].make(Editor.P, pick); e.id = uid(); e.x = c.x; e.y = c.y; e._mode = k === 'ezpick' ? 'easy' : k === 'blank' ? 'full' : '';
      if (EZ_OF[k] && k !== 'paste') { e.easy = { k: EZ_OF[k], ...EASY[EZ_OF[k]].def(Editor.P, e) }; ezBuild(Editor.P, e); }
      Editor.snap(); m.events.push(e); Editor.save(); Editor.draw();
      editEvent(Editor.P, m, e, r => { if (!r) return; if (r === 'delete') m.events.splice(m.events.indexOf(e), 1); else Object.assign(e, r); Editor.save(); Editor.draw(); });
    }));
  },
  /* --- マップ --- */
  async addMap() {
    const OR = Editor.P.orient || '', SZ = [...(OR !== 'port' ? [['15x11', '🖥 よこ向きの 画面 1まいぶん (15×11)'], ['30x22', '🖥 よこ向き 2×2まいぶん (30×22)'], ['45x33', '🖥 よこ向き 3×3まいぶん (45×33)']] : []), ...(OR !== 'land' ? [['15x24', '📱 たて向きの 画面 1まいぶん (15×24)'], ['30x24', '📱 たて向き よこ2まいぶん (30×24)'], ['30x48', '📱 たて向き 2×2まいぶん (30×48)']] : []), ['', '✏ じぶんで きめる']];
    const body = h('<div></div>'), o = { name: 'マップ' + (Editor.P.maps.length + 1), sz: OR === 'port' ? '15x24' : OR === 'land' ? '15x11' : '', w: OR === 'port' ? 15 : OR === 'land' ? 15 : 20, h: OR === 'port' ? 24 : OR === 'land' ? 11 : 15, fill: 1, gen: '', seed: Date.now() % 100000 };
    const pv = h('<div class="genpv" style="display:none"><canvas></canvas><button class="btn sm">🎲 べつの かたちに する</button><p class="note">あとで 自分で 手なおし できます。「行き先を きめてね」の 出入口は、場所移動の 行き先を えらんでね。</p></div>');
    const redraw = () => { pv.style.display = o.gen ? '' : 'none'; if (!o.gen) return; const g = genMap(Editor.P, o.gen, Math.max(10, Math.min(100, o.w)), Math.max(8, Math.min(100, o.h)), o.seed), c = $('canvas', pv); c.width = g.w * 16; c.height = g.h * 16; drawMapTo(c.getContext('2d'), g, Editor.P, { events: true }); const [sx, sy] = g.genStart, cx = c.getContext('2d'); cx.strokeStyle = '#ffe14a'; cx.lineWidth = 3; cx.strokeRect(sx * 16 + 1, sy * 16 + 1, 14, 14); };
    $('button', pv).onclick = () => { o.seed = (o.seed * 7919 + 13) % 1000003; redraw(); };
    body.append(Form(o, [{ k: 'gen', t: 'sel', l: '🎲 自動で つくる', wide: true, opts: [['', 'つくらない (はじめの地面で うめる)'], ...MAPGEN] }, { k: 'name', t: 'text', l: '名前' }, { k: 'sz', t: 'sel', l: '大きさ' + (OR === 'land' ? ' (よこ向きの 作品)' : OR === 'port' ? ' (たて向きの 作品)' : ''), wide: true, opts: SZ }, { k: 'w', t: 'num', l: 'よこ', min: 10, max: 100, when: o => !o.sz }, { k: 'h', t: 'num', l: 'たて', min: 8, max: 100, when: o => !o.sz }, { k: 'fill', t: 'sel', l: 'はじめの地面', numv: 1, when: o => !o.gen, opts: [[1, '草'], [4, '砂'], [16, '雪'], [9, '石の床'], [10, '木の床'], [17, '洞くつの床'], [5, '水'], [20, 'やみ']] }], Editor.P, k => { if (k === 'gen' && o.gen && (o.sz === '15x11' || o.sz === '15x24' || (!o.sz && o.w === 20 && o.h === 15))) o.sz = OR === 'port' ? '30x48' : '30x22'; if (o.sz) { const [a, b] = o.sz.split('x').map(Number); o.w = a; o.h = b; } redraw(); }), pv);
    const s = sheet({ title: 'あたらしいマップ', body, foot: `<button class="btn pri wide" id="nmOk">作る</button>` });
    $('#nmOk', s).onclick = () => { const m = o.gen ? Object.assign(genMap(Editor.P, o.gen, Math.max(10, Math.min(100, o.w)), Math.max(8, Math.min(100, o.h)), o.seed), { name: o.name || 'マップ' }) : newMap(o.name || 'マップ', Math.max(10, Math.min(100, o.w)), Math.max(8, Math.min(100, o.h)), o.fill); if (o.gen) { toast(`できました！ 入口は (${m.genStart[0]}, ${m.genStart[1]}) です`); m.entry = { x: m.genStart[0], y: m.genStart[1] }; delete m.genStart; } else if (o.fill === 17) { m.bgm = 'dungeon'; m.bbg = 'cave'; } if (o.fill === 9 || o.fill === 10) m.bgm = 'town'; Editor.P.maps.push(m); Editor.m = m; Editor.maps(); Editor.fit(true); Editor.save(); s.close(); };
  },
  mapSettings(o0) {
    const m = Editor.m, o = o0 || { groups: clone(m.enc.groups || []), esw: m.enc.sw || 0, ensw: m.enc.nsw || 0, areas: clone(m.enc.areas || []), name: m.name, w: m.w, h: m.h, bgm: m.bgm, bbg: m.bbg, rate: m.enc.rate || 0, list: m.enc.list.slice(), elv: m.enc.lv || 0, noMini: !!m.noMini, bbgm: m.bbgm || '', sym: !!m.enc.sym, symN: m.enc.symN || 4, elUp: m.elUp || '', elDn: m.elDn || '' };
    const body = h('<div></div>');
    body.append(Form(o, TABS([
      { k: 'name', t: 'text', l: 'マップの名前' }, { k: 'w', t: 'num', l: 'よこ', min: 10, max: 100 }, { k: 'h', t: 'num', l: 'たて', min: 8, max: 100 },
      { k: 'bgm', t: 'bgmsel', l: 'BGM', opts: BGMS }, { k: 'bbg', t: 'bbgsel', l: '戦闘の背景', opts: BBGS },
      { k: 'bbgm', t: 'bgmsel', def: 'battle', l: '戦闘の BGM', opts: [['', '設定の 戦闘曲 (いつもの)'], ...BGMS] },
      { k: 'noMini', t: 'bool', l: 'このマップでは ミニマップを 出さない' },
      { k: 'elUp', t: 'sel', l: 'この ばしょで つよく なる 属性 (1.3ばい)', opts: elOpts }, { k: 'elDn', t: 'sel', l: 'この ばしょで よわく なる 属性 (0.7ばい)', opts: elOpts },
      { k: 'rate', t: 'sel', l: '歩くと 敵が出る', numv: 1, opts: [[0, '出ない'], [1, 'すこし'], [2, 'ふつう'], [3, 'たくさん']] },
      { k: 'list', t: 'enemies', l: '出てくる敵', max: 8, when: x => x.rate > 0 },
      { k: 'groups', t: 'egroups', l: '敵の グループ (出やすさ つき)', when: x => x.rate > 0 },
      { k: 'elv', t: 'num', l: '敵の レベル (0 = 敵の設定のまま)', min: 0, max: 99, when: x => x.rate > 0 },
      { k: 'esw', t: 'sw', l: 'この スイッチが ON の あいだだけ 敵が出る', none: '(いつも)', when: x => x.rate > 0 || x.areas.length },
      { k: 'ensw', t: 'sw', l: 'この スイッチが ON の あいだは 敵が出ない (ボスを たおしたら 出ない など)', none: '(なし)', when: x => x.rate > 0 || x.areas.length },
      { k: 'sym', t: 'bool', l: '👾 敵を マップの 上に 歩かせる (ぶつかると 戦闘。うしろから ぶつかると 先制)', when: x => x.rate > 0 }, { k: 'symN', t: 'num', l: '歩く 敵の 数', min: 1, max: 10, when: x => x.rate > 0 && x.sym },
      { k: '_mb', t: 'mbal', when: x => x.rate > 0 },
      { k: '_ah', t: 'hdr', l: 'マップの 中の 四角い 場所ごとに、出る敵を かえられます (草むらだけ・おくの へやだけ など)。かさなったら あとの エリアが 優先。エリアの 外は「👾 敵・属性」の 設定に なります。' },
      { k: 'areas', t: 'eareas', l: '敵の エリア', pick: i => { s.close(); Editor.pickArea(r => { if (r) Object.assign(o.areas[i], r); Editor.mapSettings(o); }); } },
    ], [['🗺 きほん', ['name', 'w', 'h', 'noMini']], ['🎵 音・背景', ['bgm', 'bbg', 'bbgm']], ['👾 敵・属性', ['elUp', 'elDn', 'rate']], ['📍 エリア', ['_ah', 'areas']]]), Editor.P));
    const s = sheet({ title: 'マップの設定', body, foot: `<button class="btn danger sm" id="msDel">🗑 けす</button><button class="btn sm" id="msDup">⧉ コピー</button><button class="btn pri" id="msOk">OK</button>` });
    $('#msOk', s).onclick = () => {
      Editor.snap(); m.name = o.name || m.name; m.bgm = o.bgm; m.bbg = o.bbg; const okG = g => (g || []).filter(q => q.en && q.en.length); m.enc = { rate: o.rate, list: o.list, lv: o.elv | 0, ...(o.sym ? { sym: true, symN: Math.max(1, Math.min(10, o.symN | 0 || 4)) } : {}), ...(okG(o.groups).length ? { groups: okG(o.groups) } : {}), ...(o.esw ? { sw: o.esw } : {}), ...(o.ensw ? { nsw: o.ensw } : {}), ...(o.areas.length ? { areas: o.areas.map(a => { const r = { name: a.name || '', x: a.x | 0, y: a.y | 0, w: a.w | 0, h: a.h | 0, rate: a.rate | 0, list: a.list || [] }; if (okG(a.groups).length) r.groups = okG(a.groups); if (a.sw) r.sw = a.sw; if (a.nsw) r.nsw = a.nsw; return r; }) } : {}) }; if (o.elUp) m.elUp = o.elUp; else delete m.elUp; if (o.elDn) m.elDn = o.elDn; else delete m.elDn; if (o.noMini) m.noMini = true; else delete m.noMini; if (o.bbgm) m.bbgm = o.bbgm; else delete m.bbgm;
      const W2 = Math.max(10, Math.min(100, o.w)), H2 = Math.max(8, Math.min(100, o.h));
      if (W2 !== m.w || H2 !== m.h) { const L0 = Array(W2 * H2).fill(m.L0[m.L0.length - 1] || 1), L1 = Array(W2 * H2).fill(0); for (let y = 0; y < Math.min(H2, m.h); y++) for (let x = 0; x < Math.min(W2, m.w); x++) { L0[y * W2 + x] = m.L0[y * m.w + x]; L1[y * W2 + x] = m.L1[y * m.w + x]; } m.L0 = L0; m.L1 = L1; m.w = W2; m.h = H2; m.events = m.events.filter(e => e.x < W2 && e.y < H2); }
      Editor.maps(); Editor.fit(true); Editor.save(); s.close();
    };
    $('#msDup', s).onclick = () => { const c = clone(m); c.id = uid(); c.name += ' のコピー'; c.events.forEach(e => (e.id = uid())); Editor.P.maps.push(c); Editor.m = c; Editor.maps(); Editor.fit(true); Editor.save(); s.close(); toast('コピーしました'); };
    $('#msDel', s).onclick = async () => { if (Editor.P.maps.length < 2) return toast('さいごの マップは けせません'); if (!(await ask(`「${m.name}」を けしますか？`, 'けす', 'やめる', true))) return; await Backup.snap(Editor.P, 'before', `マップ「${m.name}」を けす`); const P = Editor.P; P.maps.splice(P.maps.indexOf(m), 1); if (P.start.map === m.id) P.start = { map: P.maps[0].id, x: 0, y: 0 }; Editor.m = P.maps[0]; Editor.undoS = Editor.undoS.filter(u => u.id !== m.id); Editor.maps(); Editor.fit(true); Editor.save(); s.close(); };
  },
  /* --- テスト --- */
  testSheet() {
    const c = Editor.cell && Editor.cell.map === Editor.m.id ? Editor.cell : null;
    let rs = null; try { rs = sessionStorage.getItem('rpgResume:' + Editor.P.id); } catch (e) { }
    const body = h(`<div class="list">${rs ? '<button class="li" data-k="resume">⏯ さっきの つづきから <small>テストを やめた 場所・じょうたいから</small></button>' : ''}<button class="li" data-k="title">🎬 タイトル画面から</button><button class="li" data-k="start">🚩 スタート地点から</button>${c ? `<button class="li" data-k="here">📍 えらんだ場所から <small>${esc(Editor.m.name)} (${c.x}, ${c.y})</small></button>` : `<p class="note">マップを タップしておくと、その場所から テストできます。</p>`}</div>`);
    const s = sheet({ title: 'テストプレイ', body });
    $$('[data-k]', body).forEach(b => (b.onclick = async () => { s.close(); clearTimeout(saveT); await DB.put(Editor.P); const k = b.dataset.k; Play.open(Editor.P, { test: true, resume: k === 'resume' ? rs : null, at: k === 'start' ? Editor.P.start : k === 'here' ? c : null, back: () => Editor.show() }); }));
  },
  /* --- データ --- */
  data() {
    const P = Editor.P, k = Editor.dset, box = $('#dlist'); $$('#dseg [data-d]').forEach(b => b.classList.toggle('on', b.dataset.d === k)); box.innerHTML = '';
    const L = P[k];
    // さがす (6こ より おおいとき)
    if (L.length > 6) { const sq = h('<input class="inp dsearch" type="search" placeholder="🔍 名前で さがす">'); sq.value = Editor.dq || ''; sq.oninput = () => { Editor.dq = sq.value; const q = sq.value.trim().toLowerCase(); $$('.drow', box).forEach(r => (r.style.display = !q || r.dataset.n.includes(q) ? '' : 'none')); }; box.append(sq); setTimeout(() => sq.oninput(), 0); }
    L.forEach((o, i) => {
      const sub = k === 'recipes' ? (o.mats || []).map(q => `${nm(P.items, q.id)}×${q.n || 1}`).join(' + ') + (o.gold ? ` + ${o.gold}G` : '') : k === 'achs' ? ((ACH_C.find(c => c[0] === o.c) || ['', ''])[1]) : k === 'reqs' ? reqTxt(P, o) : k === 'stances' ? stcDesc(o) : k === 'classes' ? `わざ ${(o.skills || []).length}こ` : k === 'sets' ? `装備 ${(o.items || []).length}こ` : k === 'ails' ? (o.good ? '⬆ ' : '⬇ ') + ((AIL_TYPES.find(t => t[0] === (o.type || 'none')) || ['', ''])[1]) + (o.t ? ` ${o.t}ターン` : '') : k === 'commons' ? `${(o.cmds || []).length}この コマンド` : k === 'actors' ? `Lv${o.lv} HP${o.hp} MP${o.mp} こうげき${o.atk} ぼうぎょ${o.def}` : k === 'enemies' ? `HP${o.hp} こうげき${o.atk} けいけんち${o.exp} ${o.gold}G` : k === 'items' ? `${(ITEM_KINDS.find(x => x[0] === o.kind) || ['', ''])[1]}・${o.price}G` : `${(SKILL_KINDS.find(x => x[0] === o.kind) || ['', ''])[1]}・MP${o.mp}`;
      const r = h(`<button class="drow" data-n="${esc(String(o.name || '').toLowerCase())}"><canvas width="40" height="40"></canvas><div><b>${esc(o.name)}</b><small>${esc(sub)}</small></div>${k === 'actors' && P.party.includes(o.id) ? '<span class="tag">さいしょの仲間</span>' : ''}</button>`);
      const c = $('canvas', r).getContext('2d'); c.imageSmoothingEnabled = false;
      if (k === 'actors') { const fk = faceKey(o), fu = faceSrc(fk, P); if (fu) { const im = new Image(); im.onload = () => { c.imageSmoothingEnabled = true; c.drawImage(im, 0, 0, 40, 40); }; im.src = fu; } else drawSpr($('canvas', r), o.spr, P); }
      else if (k === 'enemies') { c.canvas.width = c.canvas.height = 120; c.scale(3, 3); const dE = () => { const im = enemyCv(o, P); c.clearRect(0, 0, 40, 40); c.imageSmoothingEnabled = im.width > 64; c.imageSmoothingQuality = 'high'; c.drawImage(im, 4, 4, 32, 32); }; dE(); if (!o.img && o.art && o.art.startsWith('pc:')) pcLoad(o.art.slice(3) + '_b', P).then(dE); }
      else if (k === 'commons' || k === 'classes' || k === 'sets' || k === 'ails' || k === 'recipes' || k === 'achs' || k === 'reqs' || k === 'stances') { c.font = '24px sans-serif'; c.textAlign = 'center'; c.textBaseline = 'middle'; c.fillText({ commons: '⚙️', classes: '🎓', sets: '🧩', ails: '💫', recipes: '⚒️', achs: '🏆', reqs: '📜', stances: '🤺' }[k], 20, 22); }
      else if (o.icon) { const im = new Image(); im.onload = () => { c.imageSmoothingEnabled = true; c.drawImage(im, 2, 2, 36, 36); }; im.src = iconSrc(o.icon, P); }
      else { c.font = '24px sans-serif'; c.textAlign = 'center'; c.textBaseline = 'middle'; c.fillText(k === 'items' ? { heal: '🌿', mp: '💧', revive: '🍃', weapon: '🗡️', armor: '🛡️', key: '🔑', acc: '💍', cure: '🌱' }[o.kind] || '📦' : { atk: '🔥', all: '⚡', heal: '💚', healall: '💖' }[o.kind] || '✨', 20, 22); }
      r.onclick = () => Editor.editData(k, o);
      box.append(r);
    });
    const add = h(`<button class="btn wide">＋ 追加する</button>`); add.onclick = () => {
      const id = { actors: 'a', enemies: 'e', items: 'i', skills: 's', commons: 'c', classes: 'j', sets: 'q', ails: 'al', recipes: 'r', achs: 'h', reqs: 'w', stances: 'k' }[k] + uid();
      const o = { recipes: { id, name: '', out: (P.items[0] || {}).id, outN: 1, mats: [], gold: 0 }, achs: { id, name: 'あたらしい じっせき', c: 'wins', v: 10 }, reqs: { id, name: 'あたらしい 依頼', desc: '', c: 'item', it: (P.items[0] || {}).id || '', en: (P.enemies[0] || {}).id || '', n: 3, take: true, gold: 100, exp: 0 }, stances: { id, name: 'あたらしい 構え', s_atk: 100, s_def: 100, s_spd: 100 }, classes: { id, name: 'あたらしい 職業', skills: [] }, sets: { id, name: 'あたらしい セット', items: [] }, ails: { id, name: 'あたらしい 状態', col: '#ff8a4a', type: 'none', t: 3, sm_atk: 120 }, commons: { id, name: 'コモンイベント', cmds: [] }, actors: { id, name: 'あたらしい仲間', spr: 'c:boy', lv: 1, hp: 30, mp: 5, atk: 10, def: 8, spd: 8, skills: [] }, enemies: { id, name: 'あたらしい敵', art: 'slime', col: '#e0a03a', hp: 20, mp: 0, atk: 10, def: 5, spd: 5, exp: 5, gold: 5, drop: '', rate: 0, skills: [], lv: 1, gr: 'normal' }, items: { id, name: 'あたらしいアイテム', kind: 'heal', val: 20, price: 10, desc: '' }, skills: { id, name: 'あたらしいわざ', mp: 3, kind: 'atk', power: 15, desc: '' } }[k];
      L.push(o); Editor.save(); Editor.editData(k, o, true);
    };
    box.append(add);
    if (k === 'enemies' && MONS.some(([m]) => !L.some(e => e.art === 'pc:' + m))) { const mb = h(`<button class="btn wide">🐉 モンスターを まとめて 追加</button>`); mb.onclick = () => { const n = addMonEnemies(P); Editor.save(); Editor.data(); toast(`${n}たいの モンスターを 追加しました`); }; box.append(mb); }
  },
  editData(k, o, isNew) {
    const P = Editor.P, w = clone(o); let done = false;
    let spec = {
      actors: [{ k: 'face', t: 'face', l: '顔' }, { k: 'name', t: 'text', l: '名前', wide: true }, { k: 'lv', t: 'num', l: 'はじめのレベル', min: 1, max: 99 }, { k: 'hp', t: 'num', l: 'HP', min: 1, max: 9999 }, { k: 'mp', t: 'num', l: 'MP', min: 0, max: 999 }, { k: 'atk', t: 'num', l: 'こうげき', min: 0, max: 999 }, { k: 'def', t: 'num', l: 'ぼうぎょ', min: 0, max: 999 }, { k: 'spd', t: 'num', l: 'すばやさ', min: 0, max: 999 }, { k: 'mat', t: 'num', l: '魔力 (からで こうげきと おなじ)', min: 0, max: 999, blank: true }, { k: 'mdf', t: 'num', l: '魔力防御 (からで ぼうぎょと おなじ)', min: 0, max: 999, blank: true }, { t: 'hdr', l: '成長曲線' }, { k: 'g', t: 'grow' }, { t: 'hdr', l: 'わざ' }, { k: 'skills', t: 'skillLv', l: 'おぼえる わざ' }, { t: 'hdr', l: 'マップで 歩く すがた' }, { k: 'spr', t: 'spr', l: 'フィールドや 町を 歩くときの すがた', chars: true, wide: true }, { k: 'wpn', t: 'item', l: 'さいしょに もっている 武器 (なかまに なったとき そうびしている)' }, { t: 'hdr', l: 'さくせん' }, { k: 'tac', t: 'sel', l: 'はじめの さくせん (メニューの「さくせん」で かえられる)', opts: TACS.map(x => [x[0], x[1] + ' — ' + x[2]]) }, { t: 'hdr', l: '仲間に なる スイッチ' }, { k: 'jsw', t: 'sw', l: 'この スイッチが ON の ときだけ 仲間に できる', none: '(いつでも)' }, { k: 'onsw', t: 'sw', l: '仲間に なったら ON に する スイッチ', none: '(なし)' }, { t: 'hdr', l: '職業' }, { k: 'cls', t: 'sel', l: 'はじめの 職業 (「データ」→「職業」で つくる)', opts: clsOpts }, { t: 'hdr', l: '装備の 欄' }, { k: 'cats', t: 'checks', l: 'このキャラの カテゴリ (女性・剣士 など。装備の せいげんに つかう)', opts: () => ecats(Editor.P).map(c => [c.id, c.name]), empty: '「設定」→「装備」で カテゴリを つくると えらべます' }, { k: 'slotOn', t: 'bool', l: 'このキャラだけ 装備の 欄を かえる (しないと 設定の 共通の 欄)' }, { k: 'slots', t: 'slots', l: 'このキャラの 装備の 欄', when: x => x.slotOn }, { k: 'dual', t: 'bool', l: '⚔ 二刀流 (盾の 欄に ぶきも そうびできる。2つ もつと こうげきが 2かいに)' }, { k: 'stc', t: 'checks', l: '🤺 つかえる 構え (戦闘の「かまえ」で えらぶ)', opts: () => (Editor.P.stances || []).map(s => [s.id, s.name]), empty: '「データ」→「構え」で 構えを つくると えらべます' }, { k: 'bcmd', t: 'bcmd', l: '戦闘の コマンド (ならび・名前・わざを コマンドに)' }, { t: 'hdr', l: '特殊効果 (このキャラだけ)' }, { k: 'trOn', t: 'bool', l: '✨ 特殊効果を つける' }, ...TR_F(x => x.trOn)],
      recipes: [{ k: 'out', t: 'item', l: 'できる アイテム' }, { k: 'outN', t: 'num', l: 'できる 数', min: 1, max: 99 }, { k: 'mats', t: 'itemn', l: 'ざいりょう', add: 'ざいりょうを ふやす' }, { k: 'gold', t: 'num', l: 'かかる お金', min: 0, max: 999999 }, { k: 'name', t: 'text', l: 'メモ (リストの 名前)' }],
      stances: [{ k: 'name', t: 'text', l: '名前 (「〇〇の かまえ」の 〇〇)' }, { k: 'icon', t: 'icon', l: 'アイコン' }, { k: 'desc', t: 'text', l: 'せつめい (からで じどう)' }, { t: 'hdr', l: 'つよさの 補正 (%)  100 = そのまま' },
        { k: 's_atk', t: 'num', l: 'こうげき (%)', min: 10, max: 500 }, { k: 's_def', t: 'num', l: 'ぼうぎょ (%)', min: 10, max: 500 }, { k: 's_spd', t: 'num', l: 'すばやさ (%)', min: 10, max: 500 },
        { t: 'hdr', l: 'かまえている あいだの 特殊効果' }, ...TR_F(() => true), { t: 'hdr', l: 'この 構えが つかえる キャラ・職業は、仲間 / 職業の 設定で えらびます' }],
      reqs: [{ k: 'name', t: 'text', l: '依頼の 名前' }, { k: 'desc', t: 'text', l: 'せつめい (だれからの おねがい など)' }, { k: 'c', t: 'sel', l: 'たっせいの じょうけん', opts: REQ_C, wide: true },
        { k: 'it', t: 'sel', l: 'あつめる アイテム', opts: () => Editor.P.items.map(i => [i.id, i.name]), when: x => x.c === 'item' }, { k: 'en', t: 'sel', l: 'たおす モンスター', opts: () => Editor.P.enemies.map(e => [e.id, e.name]), when: x => x.c === 'kill' },
        { k: 'wanted', t: 'bool', l: '🎯 手配書に する (WANTED の はり紙・うけると その マップに あらわれる)', wide: true, when: x => x.c === 'kill' }, { k: 'wmap', t: 'sel', l: 'あらわれる マップ', opts: () => [['', 'どこでも (敵が でる マップ)'], ...Editor.P.maps.map(m => [m.id, m.name])], when: x => x.c === 'kill' && x.wanted },
        { k: 'wp', t: 'num', l: '出やすさ (戦闘の なんパーセントが この敵に なるか・からで 25)', min: 1, max: 100, when: x => x.c === 'kill' && x.wanted }, { k: 'wnoesc', t: 'bool', l: 'にげられない', when: x => x.c === 'kill' && x.wanted }, { k: 'wsym', t: 'bool', l: '👁 マップに 見える すがたで いる (さわると 戦闘)', wide: true, when: x => x.c === 'kill' && x.wanted },
        { k: 'n', t: 'num', l: 'いくつ', min: 1, max: 999, when: x => x.c === 'item' || x.c === 'kill' }, { k: 'take', t: 'bool', l: 'ほうこくすると アイテムを わたす (なくなる)', when: x => x.c === 'item' }, { k: 'sw', t: 'sw', l: 'スイッチ', when: x => x.c === 'sw' },
        { t: 'hdr', l: 'ごほうび' }, { k: 'gold', t: 'num', l: 'お金', min: 0, max: 9999999 }, { k: 'exp', t: 'num', l: '経験値 (仲間 みんなに)', min: 0, max: 9999999 },
        { k: 'rid', t: 'sel', l: 'アイテム', opts: () => [['', 'なし'], ...Editor.P.items.map(i => [i.id, i.name])] }, { k: 'rn', t: 'num', l: 'アイテムの 数 (からで 1)', min: 1, max: 99, when: x => !!x.rid }, { k: 'rsw', t: 'sw', l: 'ほうこくしたら ONに する スイッチ' },
        { k: 'again', t: 'bool', l: 'なんども うけられる' }, { t: 'hdr', l: '町に おくには イベントの コマンド「📋 依頼の けいじばん」を つかいます' }],
      achs: [{ k: 'name', t: 'text', l: '名前' }, { k: 'desc', t: 'text', l: 'せつめい' }, { k: 'c', t: 'sel', l: 'たっせいの じょうけん', opts: ACH_C, wide: true }, { k: 'n', t: 'sw', l: 'スイッチ', when: x => x.c === 'sw' }, { k: 'n', t: 'var', l: '変数', when: x => x.c === 'var' }, { k: 'it', t: 'item', l: 'アイテム', when: x => x.c === 'item' },
        { k: 'v', t: 'num', l: 'いくつ', min: 0, max: 9999999, when: x => !['sw', 'item'].includes(x.c) }, { k: 'hide', t: 'bool', l: 'かくし じっせき (たっせいするまで 名前を かくす)' }, { k: 'rsw', t: 'sw', l: 'たっせいしたら ON に する スイッチ (ごほうび用)' }],
      classes: [{ k: 'name', t: 'text', l: '名前' }, { k: 'desc', t: 'text', l: 'せつめい' }, { t: 'hdr', l: 'つよさの 補正 (%)  100 = そのまま' },
        ...[['hp', 'HP'], ['mp', 'MP'], ['atk', 'こうげき'], ['def', 'ぼうぎょ'], ['spd', 'すばやさ'], ['mat', '魔力'], ['mdf', '魔力防御']].map(([k, l]) => ({ k: 'cm_' + k, t: 'num', l: l + ' (%) からで 100', min: 10, max: 500 })),
        { t: 'hdr', l: 'わざ' }, { k: 'skills', t: 'skillLv', l: 'この 職業で おぼえる わざ (キャラの わざに たされる)' },
        { t: 'hdr', l: '装備' }, { k: 'cats', t: 'checks', l: 'この 職業の カテゴリ (キャラの カテゴリに たされる)', opts: () => ecats(Editor.P).map(c => [c.id, c.name]), empty: '「設定」→「装備」で カテゴリを つくると えらべます' },
        { k: 'dual', t: 'bool', l: '⚔ 二刀流 (この 職業は ぶきを 2つ もてる)' }, { k: 'stc', t: 'checks', l: '🤺 この 職業で つかえる 構え', opts: () => (Editor.P.stances || []).map(s => [s.id, s.name]), empty: '「データ」→「構え」で 構えを つくると えらべます' }, { k: 'bcmd', t: 'bcmd', l: '戦闘の コマンド (この 職業の キャラ。キャラに 設定が あれば そちらが 先)' }, { t: 'hdr', l: '特殊効果' }, { k: 'trOn', t: 'bool', l: '✨ この 職業の 特殊効果を つける' }, ...TR_F(x => x.trOn)],
      sets: [{ k: 'name', t: 'text', l: 'セットの 名前' }, { k: 'items', t: 'checks', l: 'セットの 装備', opts: () => Editor.P.items.filter(it => isEquip(Editor.P, it)).map(it => [it.id, it.name]), empty: '装備アイテムが まだ ありません' },
        { k: 'need', t: 'num', l: 'いくつ そろうと 効果が でるか (からで ぜんぶ)', min: 1, max: 20 }, { k: 'desc', t: 'text', l: 'せつめい' }, { t: 'hdr', l: 'そろったときの 効果' }, ...TR_F(() => true)],
      ails: [{ k: 'name', t: 'text', l: '名前' }, { k: 'col', t: 'color', l: '色' }, { k: 'good', t: 'bool', l: '⬆ いい 効果 (バフ)。「なおす」わざで きえない・ふせぐ 装備に とめられない', wide: true }, { k: 'type', t: 'sel', l: 'どんな 状態', opts: AIL_TYPES, wide: true },
        { k: 't', t: 'num', l: 'つづく ターン (0で 戦闘が おわるまで)', min: 0, max: 99 }, { k: 'p', t: 'num', l: x => x.type === 'regen' ? 'まいターンの かいふく (さいだいHPの %)' : 'まいターンの ダメージ (さいだいHPの %)', min: 1, max: 100, when: x => x.type === 'dot' || x.type === 'regen' },
        { t: 'hdr', l: 'つよさの 変化 (%)  100 = そのまま。120 で 1.2倍、70 で 0.7倍' }, ...[['atk', 'こうげき'], ['def', 'ぼうぎょ'], ['spd', 'すばやさ']].map(([k, l]) => ({ k: 'sm_' + k, t: 'num', l: l + ' (%) からで 100', min: 10, max: 500 })),
        { k: 'wake', t: 'bool', l: 'こうげきされると なおることが ある', when: x => x.type === 'stop' }, { k: 'msg', t: 'text', l: 'かかったときの ことば ({名前} が キャラの 名前に なる)', ph: '{名前}は やけどを おった！', wide: true }],
      enemies: [{ k: 'name', t: 'text', l: '名前' }, { k: 'art', t: 'art', l: '見た目' }, { k: 'big', t: 'bool', l: '大きく 表示する (ボス用)' }, { k: 'hp', t: 'num', l: 'HP', min: 1, max: 99999 }, { k: 'mp', t: 'num', l: 'MP', min: 0, max: 999 }, { k: 'atk', t: 'num', l: 'こうげき', min: 0, max: 999 }, { k: 'def', t: 'num', l: 'ぼうぎょ', min: 0, max: 999 }, { k: 'spd', t: 'num', l: 'すばやさ', min: 0, max: 999 }, { k: 'mat', t: 'num', l: '魔力 (からで こうげきと おなじ)', min: 0, max: 999, blank: true }, { k: 'mdf', t: 'num', l: '魔力防御 (からで ぼうぎょと おなじ)', min: 0, max: 999, blank: true }, { k: 'exp', t: 'num', l: 'けいけんち', min: 0, max: 99999 }, { k: 'gold', t: 'num', l: 'お金', min: 0, max: 99999 }, { k: 'drop', t: 'item', l: 'おとすアイテム' }, { k: 'rate', t: 'num', l: 'おとす確率(%)', min: 0, max: 100, when: x => x.drop }, { k: 'drops', t: 'itemn', l: 'ほかに おとす アイテム (数は 確率 %)', unit: '%', def: 10, max: 100, add: 'おとす ものを ふやす' }, { k: 'steal', t: 'item', l: 'ぬすめる アイテム' }, { k: 'stealP', t: 'num', l: 'ぬすめる 確率 (%) からで 50', min: 0, max: 100, when: x => x.steal }, { k: 'cnt', t: 'num', l: 'はんげき (こうげきされたら やりかえす %)', min: 0, max: 100 }, { k: 'f2', t: 'sel', l: '第2形態 (この 敵に すがたを かえる)', opts: () => [['', 'なし'], ...Editor.P.enemies.map(e => [e.id, e.name])] }, { k: 'f2hp', t: 'num', l: 'かわる タイミング: HPが この % いかに なったら (0で たおした とき)', min: 0, max: 99, when: x => x.f2 }, { k: 'f2msg', t: 'text', l: 'かわる ときの ことば ({name}で 敵の 名前。からで「〜の ようすが おかしい…！」)', when: x => x.f2 }, { k: 'acts', t: 'eacts', l: '行動パターン (ボス向け)' }, { k: 'skills', t: 'skillsM', l: 'つかう わざ' }, { k: 'weak', t: 'sel', l: '弱点 (ダメージ 2ばい)', opts: elOpts }, { k: 'res', t: 'sel', l: 'つよい 属性 (ダメージ はんぶん)', opts: elOpts }, { k: 'adds', t: 'adds', l: 'こうげきの 追加効果 (状態・バフ・デバフ)' }, { k: 'nul', t: 'sel', l: 'きかない 属性 (ダメージ 0)', opts: elOpts }, { k: 'brk', t: 'num', l: 'ブレイク: 弱点を この 回数 つくと くずれる (0で なし)', min: 0, max: 9 }, { k: 'race', t: 'sel', l: '種族 (とっこうに つかう。「設定」で つくる)', opts: raceOpts }, { k: 'ail', t: 'sel', l: 'こうげきに つく 状態異常', opts: ailOpts }, { k: 'ailP', t: 'num', l: 'かかる 確率(%)', min: 1, max: 100, when: x => x.ail }, { t: 'hdr', l: 'レベルと バランス' }, { k: 'lv', t: 'num', l: 'この敵の レベル', min: 1, max: 99 }, { k: 'gr', t: 'sel', l: 'レベルでの 伸び方', opts: EGR }, { k: '_b', t: 'ebal' }, { t: 'hdr', l: '仲間に なる' }, { k: 'jr', t: 'num', l: 'たおしたあと 仲間に なりたがる 確率(%) (0で ならない)', min: 0, max: 100 }, { k: 'jev', t: 'bool', l: 'イベントの「仲間がふえる」で 仲間に する', when: x => !(x.jr > 0) }, { k: 'jmax', t: 'num', l: 'おなじ 敵が 仲間に なれる 数 (からで 1)', min: 1, max: 9, when: x => x.jr > 0 }, { k: 'jsw', t: 'sw', l: 'この スイッチが ON の ときだけ 仲間に できる (戦闘でも イベントでも)', none: '(いつでも)' }, { k: 'onsw', t: 'sw', l: '仲間に なったら ON に する スイッチ', none: '(なし)' }, { k: 'jmsg', t: 'text', l: 'おきあがったときの ことば (からで いつもの)', ph: 'なにか いいたそうに こちらを みている…', wide: true, when: x => x.jr > 0 }, { k: 'jn', t: 'text', l: '仲間に なったときの 名前 (からで 敵の 名前)', when: joinable }, { k: 'jlv', t: 'num', l: '仲間に なったときの レベル (からで 1)', min: 1, max: 99, when: joinable }, { k: 'jtac', t: 'sel', l: '仲間に なったときの さくせん', opts: TACS.map(x => [x[0], x[1]]), when: joinable }, { t: 'hdr', l: '仲間に なったあとの 成長 (レベル1 = この敵の つよさ)', when: joinable }, { k: 'g', t: 'grow', when: joinable }, { k: 'jsk', t: 'skillLv', l: 'おぼえる わざ (からで「つかう わざ」を レベル1から)', when: joinable }, { k: 'jspr', t: 'spr', l: 'マップで 歩く すがた (先頭に したとき)', chars: true, wide: true, when: joinable }],
      items: [{ k: 'name', t: 'text', l: '名前' }, { k: 'icon', t: 'icon', l: 'アイコン' }, { k: 'kind', t: 'sel', l: 'しゅるい', opts: () => itemKinds(Editor.P) }, { k: 'iwhere', t: 'sel', l: '使える 場所', opts: [['', 'おまかせ (かいふくは どこでも・状態異常は 戦闘だけ)'], ...WHERE_O.slice(1)], when: x => IT_USE_K.includes(x.kind) }, { k: 'iscope', t: 'sel', l: '効果の はんい', opts: IT_SCOPE_O, when: x => IT_USE_K.includes(x.kind) }, { k: 'st', t: 'sel', l: 'のびる つよさ', opts: ACC_ST.map(o => o[0] ? o : [o[0], o[1] + ' (盾・頭・体・足は ぼうぎょ)']), when: x => isEquip(Editor.P, x) && x.kind !== 'weapon' }, { k: 'val', t: 'num', l: o => ({ heal: 'かいふくする HP', mp: 'かいふくする MP', revive: 'いきかえった時の HP(%)', weapon: 'こうげき +', armor: 'ぼうぎょ +', shield: 'ぼうぎょ +', head: 'ぼうぎょ +', foot: 'ぼうぎょ +', key: '(つかわない)', cure: '(つかわない)', acc: 'のびる 数 (マイナスも できる)' }[o.kind] || (isEquip(Editor.P, o) ? 'のびる 数 (マイナスも できる)' : '(つかわない)')), min: -999, max: 9999, when: x => !isEquip(Editor.P, x) || x.kind === 'weapon' || DEF_TYPES.includes(x.kind) || x.st }, { k: 'ecat', t: 'checks', l: 'そうびできる カテゴリ (えらばないと だれでも)', opts: () => ecats(Editor.P).map(c => [c.id, c.name]), empty: '「設定」→「装備」で カテゴリ (女性・剣士 など) を つくると えらべます', when: x => isEquip(Editor.P, x) }, { k: 'onlyA', t: 'checks', l: 'キャラ専用 (えらんだ キャラは カテゴリに かかわらず そうびできる)', opts: () => Editor.P.actors.map(a => [a.id, a.name]), when: x => isEquip(Editor.P, x) }, { k: 'keep', t: 'bool', l: '♻️ つかっても なくならない (なんどでも つかえる)', when: x => !isEquip(Editor.P, x) && x.kind !== 'key' }, { k: 'wtype', t: 'sel', l: 'ぶきの しゅるい (わざの じょうけんに つかう。「設定」で つくる)', opts: () => [['', 'なし'], ...((Editor.P && Editor.P.wtypes) || []).map(w => [w.id, w.name])], when: x => isEquip(Editor.P, x) }, { k: 'curse', t: 'bool', l: '💀 のろわれている (そうびすると はずせない。イベントの「のろいを とく」で とける)', when: x => isEquip(Editor.P, x) }, { k: 'lsk', t: 'sel', l: 'おぼえる わざ', opts: () => [['', '(えらぶ)'], ...Editor.P.skills.map(z => [z.id, z.name])], when: x => x.kind === 'learn' }, { k: 'lskA', t: 'checks', l: 'つかえる キャラ (えらばないと だれでも)', opts: () => Editor.P.actors.map(a => [a.id, a.name]), when: x => x.kind === 'learn' }, { k: 'cls', t: 'sel', l: '🎓 そうびしている あいだ この 職業に なる', opts: () => [['', 'かわらない'], ...(Editor.P.classes || []).map(c => [c.id, c.name])], when: x => isEquip(Editor.P, x) }, { k: 'gsk', t: 'checks', l: '✨ そうびしている あいだ つかえる わざ', opts: () => Editor.P.skills.map(z => [z.id, z.name]), empty: 'わざが まだ ありません', when: x => isEquip(Editor.P, x) }, { k: 'fx', t: 'fxsel', atk: true, l: 'こうげきの エフェクト (ぶきに ないときは ほかの 装備の を つかう)', opts: () => [['', 'いつもの (きりつけ)'], ...SKILL_FX.slice(1)], when: x => isEquip(Editor.P, x) }, { t: 'hdr', l: '💎 そうびしている あいだの 効果 (2かいこうげき・属性・かいしん など)', when: x => isEquip(Editor.P, x) }, ...TR_F(x => isEquip(Editor.P, x)), { k: 'price', t: 'num', l: 'ねだん', min: 0, max: 99999 }, { k: 'desc', t: 'text', l: 'せつめい' }],
      skills: [{ k: 'name', t: 'text', l: '名前' }, { k: 'icon', t: 'icon', l: 'アイコン' }, { k: 'kind', t: 'sel', l: 'しゅるい', opts: SKILL_KINDS }, { k: 'mp', t: 'num', l: 'つかう MP', min: 0, max: 999, when: x => x.kind !== 'passive' }, { k: 'with', t: 'sel', l: '連携わざ: この キャラと いっしょの ときだけ', opts: () => [['', 'なし (ひとりで つかえる)'], ...Editor.P.actors.map(a => [a.id, a.name])], when: x => x.kind !== 'passive' }, { k: 'wmp', t: 'bool', l: 'いっしょの キャラも おなじ MPを つかう', when: x => x.with && x.kind !== 'passive' },
      { k: 'sp', t: 'num', l: 'おぼえるのに いる SP (0で レベルで じどうに おぼえる)', min: 0, max: 999 }, { k: 'req', t: 'sel', l: 'さきに おぼえる わざ (スキルツリー)', opts: () => [['', 'なし'], ...Editor.P.skills.map(s => [s.id, s.name])], when: x => x.sp > 0 },
      { k: 'needW', t: 'checks', l: 'この ぶきを そうびしているときだけ つかえる (えらばないと いつでも)', opts: () => ((Editor.P && Editor.P.wtypes) || []).map(w => [w.id, w.name]), empty: '「設定」→「種族と 属性」で ぶきの しゅるい (剣・弓 など) を つくると えらべます', wide: true }, { k: 'hpc', t: 'num', l: 'つかう HP (0で なし)', min: 0, max: 9999, when: x => x.kind !== 'passive' }, { k: 'power', t: 'num', l: x => x.kind === 'steal' ? 'ぬすみやすさ + (%)' : x.kind === 'revive' ? 'いきかえった時の HP(%)' : x.kind === 'mpheal' ? 'かいふくする MP' : /heal/.test(x.kind || '') ? 'かいふくりょく' : 'いりょく', min: 0, max: 9999, when: x => !/buff/.test(x.kind || '') && x.kind !== 'passive' && x.kind !== 'cure' && x.kind !== 'trans' }, { k: 'sta', t: 'sel', l: 'つける 状態 (「データ」→「状態」で つくった もの)', opts: () => [['', 'つかわない (ふつうの アップ・ダウン)'], ...((Editor.P && Editor.P.ails) || []).map(a => [a.id, (a.good ? '⬆ ' : '⬇ ') + a.name])], when: x => /buff/.test(x.kind || '') }, { k: 'ailP', t: 'num', l: 'かかる かくりつ (%)', min: 1, max: 100, when: x => /^debuff/.test(x.kind || '') && x.sta }, { k: 'bst', t: 'sel', l: 'かわる つよさ', opts: BUFF_ST, when: x => /buff/.test(x.kind || '') && !x.sta }, { k: 'bn', t: 'sel', l: 'かわる 大きさ', opts: BUFF_N, numv: 1, when: x => /buff/.test(x.kind || '') && !x.sta }, { k: 'bt', t: 'num', l: 'アップ・ダウンが つづく ターン (からで 4)', min: 1, max: 99, when: x => /buff/.test(x.kind || '') && !x.sta }, { k: 'dur', t: 'num', l: 'つけた 状態が つづく ターン (0で 状態の せってい どおり)', min: 0, max: 99, when: x => !!(x.sta || x.ail || (x.adds || []).length) }, { k: 'phys', t: 'bool', l: 'こうげき力で ダメージが かわる (剣わざ)', when: x => (x.kind === 'atk' || x.kind === 'all') && !x.f }, { k: 'f', t: 'formula', l: x => /heal/.test(x.kind || '') ? 'かいふくの 計算式 (からっぽ = いつもの)' : 'ダメージの 計算式 (からっぽ = いつもの)', when: x => ['atk', 'all', 'heal', 'healall', 'mpheal'].includes(x.kind) }, { k: 'fv', t: 'num', l: 'ゆれはば (%)  からで 10', min: 0, max: 50, when: x => x.f }, { k: 'hits', t: 'num', l: 'こうげきする 回数 (からで 1)', min: 1, max: 9, when: x => x.kind === 'atk' || x.kind === 'all' }, { k: 'drain', t: 'num', l: 'あたえた ダメージの %を HPに すいとる', min: 0, max: 100, when: x => x.kind === 'atk' || x.kind === 'all' }, { k: 'pierce', t: 'bool', l: 'あいての ぼうぎょを むしする', when: x => x.kind === 'atk' || x.kind === 'all' }, { k: 'adds', t: 'adds', l: 'わざの 追加効果 (状態・バフ・デバフ)', when: x => ['atk', 'all', 'heal', 'healall'].includes(x.kind) }, { k: 'slay', t: 'sel', l: 'とっこう (この 種族に つよい)', opts: raceOpts, when: x => x.kind === 'atk' || x.kind === 'all' }, { k: 'slayM', t: 'num', l: 'とっこうの ダメージ (%) からで 200', min: 100, max: 1000, when: x => (x.kind === 'atk' || x.kind === 'all') && x.slay }, { k: 'cure', t: 'bool', l: '状態異常も なおす', when: x => x.kind === 'heal' || x.kind === 'healall' }, { k: 'ail', t: 'sel', l: '状態異常を つける', opts: ailOpts, when: x => x.kind === 'atk' || x.kind === 'all' }, { k: 'ailP', t: 'num', l: 'かかる 確率(%)', min: 1, max: 100, when: x => x.ail }, { k: 'fx', t: 'fxsel', l: 'エフェクト', opts: SKILL_FX, when: x => x.kind !== 'passive' }, { k: 'tname', t: 'text', l: 'かわった あとの 名前 (からで そのまま)', ph: 'れい: かくせいアレン', when: x => x.kind === 'trans' }, { k: 'tt', t: 'num', l: 'つづく ターン (0で 戦闘が おわるまで)', min: 0, max: 99, when: x => x.kind === 'trans' }, { k: 'sum', t: 'sel', l: 'よびだす モンスター (「敵」から えらぶ)', opts: () => [['', 'えらんでね'], ...Editor.P.enemies.map(e => [e.id, e.name])], when: x => x.kind === 'summon' }, { k: 'sumT', t: 'num', l: 'いっしょに たたかう ターン (からで 3)', min: 1, max: 9, when: x => x.kind === 'summon' },
      { k: 'where', t: 'sel', l: '使える 場所', opts: WHERE_O, when: x => x.kind !== 'passive' }, { k: 'scope', t: 'sel', l: '効果の はんい', opts: SK_SCOPE_O, when: x => SCOPE_K.includes(x.kind) },
      { k: 'autoHp', t: 'num', l: 'HPが この % いかに なったら じどうで 変身 (0で しない・1回の 戦闘で 1回)', min: 0, max: 100, when: x => x.kind === 'trans' },
      { k: 'tm_atk', t: 'num', l: 'こうげき (%) からで 100', min: 10, max: 1000, when: x => x.kind === 'trans' }, { k: 'tm_def', t: 'num', l: 'ぼうぎょ (%) からで 100', min: 10, max: 1000, when: x => x.kind === 'trans' }, { k: 'tm_spd', t: 'num', l: 'すばやさ (%) からで 100', min: 10, max: 1000, when: x => x.kind === 'trans' },
      { k: 'tface', t: 'face', l: 'かわった ときの 顔 (えらばないと そのまま)', when: x => x.kind === 'trans' }, { k: 'tspr', t: 'spr', l: 'かわった ときの 見た目 (「なし」の ままなら そのまま)', when: x => x.kind === 'trans' }, { k: 'thp', t: 'num', l: 'かわった ときに HPが かいふく (%)', min: 0, max: 100, when: x => x.kind === 'trans' }, { k: 'hpU', t: 'num', l: 'HPが この % いかの ときだけ つかえる (0で いつでも)', min: 0, max: 100, when: x => x.kind === 'trans' }, { k: 'once', t: 'bool', l: '1回の 戦闘で 1回だけ', when: x => x.kind === 'trans' },
      { t: 'hdr', l: 'かわって いる あいだの 効果', when: x => x.kind === 'trans' }, ...TR_F(x => x.kind === 'passive' || x.kind === 'trans'), { k: 'el', t: 'sel', l: '属性', opts: skillElOpts, when: x => x.kind === 'atk' || x.kind === 'all' }, { k: 'desc', t: 'text', l: 'せつめい' }],
    }[k];
    const TG = {
      actors: [['🧑 きほん', ['face', 'name', 'lv', '#マップで 歩く すがた', 'spr', '#さくせん', 'tac', '#仲間に なる スイッチ', 'jsw', 'onsw', '#職業', 'cls']], ['📈 成長', ['hp', 'mp', 'atk', 'def', 'spd', '#成長曲線', 'g']], ['✨ わざ・構え', ['#わざ', 'skills', 'stc']], ['⚔ 戦闘コマンド', ['bcmd']], ['🛡 装備', ['wpn', '#装備の 欄', 'cats', 'slotOn', 'slots', 'dual']], ['💎 特殊効果', ['#特殊効果 (このキャラだけ)', 'trOn']]],
      enemies: [['👾 きほん', ['name', 'art', 'big', 'hp', 'mp', 'atk', 'def', 'spd', 'exp', 'gold', '#レベルと バランス', 'lv', 'gr', '_b']], ['⚔ たたかい', ['cnt', 'acts', 'skills', 'brk', 'adds', 'ail', 'ailP', '#👹 第2形態 (ボスが すがたを かえる)', 'f2', 'f2hp', 'f2msg']], ['🔥 属性・種族', ['weak', 'res', 'nul', 'race']], ['🎁 おとす・ぬすむ', ['drop', 'rate', 'drops', 'steal', 'stealP']], ['🤝 仲間に なる', ['#仲間に なる', 'jr']]],
      items: [['🎁 きほん', ['name', 'icon', 'kind', 'iwhere', 'iscope', 'st', 'val', 'lsk', 'lskA', 'keep', 'price', 'desc']], ['🧑 だれが そうび', ['ecat', 'onlyA', 'wtype', 'curse']], ['🎓 職業・わざ', ['cls', 'gsk']], ['✨ エフェクト', ['fx']], ['💎 特殊効果', ['#💎 そうびしている あいだの 効果 (2かいこうげき・属性・かいしん など)']]],
      skills: [['✨ きほん', ['name', 'icon', 'kind', 'where', 'scope', 'mp', 'hpc', 'power', 'f', 'fx', 'el', 'desc']], ['⚡ こうか', ['sta', 'bst', 'phys', 'fv', 'hits', 'drain', 'pierce', 'adds', 'slay', 'cure', 'ail', 'dur', 'tname', 'tface', 'tspr', 'autoHp', 'sum', '#かわって いる あいだの 効果']], ['📚 おぼえる・じょうけん', ['with', 'wmp', 'sp', 'req', 'needW']]],
      classes: [['🎓 きほん', ['name', 'desc', '#つよさの 補正 (%)  100 = そのまま']], ['✨ わざ・構え', ['#わざ', 'skills', 'stc']], ['⚔ 戦闘コマンド', ['bcmd']], ['🛡 装備', ['#装備', 'cats', 'dual']], ['💎 特殊効果', ['#特殊効果', 'trOn']]],
      stances: [['🤺 きほん', ['name', 'icon', 'desc', '#つよさの 補正 (%)  100 = そのまま']], ['💎 特殊効果', ['#かまえている あいだの 特殊効果']]],
    }[k];
    if (TG) spec = TABS(spec, TG);
    const body = h('<div class="dform"></div>'); if (k === 'commons') { body.append(Form(w, [{ k: 'name', t: 'text', l: '名前', wide: true }], P)); body.append(h('<p class="note">いろいろな イベントから 「コモンイベント」コマンドで よびだせます。おなじ 処理を 何回も 書かなくて すみます。</p>')); body.append(h('<div class="sgrp">すること</div>')); w.cmds = w.cmds || []; body.append(CmdList(P, w.cmds)); } else body.append(Form(w, spec, P));
    if (k === 'actors') { const c = h(`<label class="frow chk"><input type="checkbox" ${P.party.includes(o.id) ? 'checked' : ''}><span class="fl">さいしょから 仲間</span></label>`); $('input', c).onchange = e => { const i = P.party.indexOf(o.id); if (e.target.checked && i < 0 && P.party.length < PMAX(P)) P.party.push(o.id); else if (e.target.checked && i < 0) toast(`はじめの 仲間は ${PMAX(P)}人まで (せってい で かえられる)`); if (!e.target.checked && i >= 0 && P.party.length > 1) P.party.splice(i, 1); e.target.checked = P.party.includes(o.id); }; const fm = body.querySelector('.form'); if (fm && fm.querySelector('.ftabs')) { const upd = () => { const t = fm.querySelector('.ftabs button.on'); c.style.display = !t || t.dataset.i === '0' ? '' : 'none'; }; upd(); new MutationObserver(upd).observe(fm, { childList: true }); } body.append(c); }
    if (['items', 'enemies', 'actors', 'commons'].includes(k) && o.id) { const fb = h('<button class="btn sm wused">🔍 どこで つかってる？</button>'); fb.onclick = () => findSheet(P, { kind: { items: 'item', enemies: 'enemy', actors: 'actor', commons: 'common' }[k], q: o.id, to: o.id }); body.prepend(fb); }
    if (k === 'enemies') { const lv0 = Math.max(1, ...P.party.map(id => ((P.actors.find(a => a.id === id) || {}).lv) | 0 || 1));
      const bt = h(`<div class="btest"><b>⚔ 戦闘だけ テストする</b><label>数 <select class="inp" data-n><option>1</option><option>2</option><option>3</option></select></label><button class="btn pri sm" data-go>▶ たたかう</button><div class="btpt"></div><button class="btn sm btsim" data-sim>📊 バランスを しらべる (自動で 何回も たたかう)</button></div>`); body.prepend(bt);
      // パーティを 自由に くむ (前回の くみあわせを おぼえる)
      const pmax = Math.max(PMAX(P), 1); let pt = (P.btParty || P.party.map(id => ({ a: id, lv: lv0 }))).filter((q, i, l) => P.actors.some(a => a.id === q.a) && l.findIndex(z => z.a === q.a) === i).slice(0, pmax); if (!pt.length && P.actors[0]) pt = [{ a: P.actors[0].id, lv: lv0 }];
      const box2 = $('.btpt', bt), keep = () => { P.btParty = pt.map(q => ({ a: q.a, lv: q.lv, eq: (q.eq || []).some(Boolean) ? q.eq.slice() : undefined })); };
      const drawPt = () => { box2.innerHTML = `<div class="btpth">なかま (${pt.length}/${pmax}人)<button class="btn sm" data-all>Lv を そろえる</button></div>`;
        pt.forEach((q, i) => { const r = h(`<div class="btm"><select class="inp">${P.actors.map(a => `<option value="${esc(a.id)}" ${a.id === q.a ? 'selected' : ''} ${a.id !== q.a && pt.some(z => z.a === a.id) ? 'disabled' : ''}>${esc(a.name)}</option>`).join('')}</select><label>Lv <input class="inp" type="number" min="1" max="99" value="${q.lv}"></label><button class="btn sm" data-eq title="そうび">🛡${(q.eq || []).filter(Boolean).length || ''}</button>${i ? '<button class="btn sm" data-up title="まえへ">▲</button>' : ''}${pt.length > 1 ? '<button class="btn sm danger" data-x>✕</button>' : ''}</div>`);
          $('select', r).onchange = e => { q.a = e.target.value; keep(); drawPt(); }; $('input', r).onchange = e => { q.lv = Math.max(1, Math.min(99, +e.target.value || 1)); e.target.value = q.lv; keep(); };
          const up = $('[data-up]', r); if (up) up.onclick = () => { [pt[i - 1], pt[i]] = [pt[i], pt[i - 1]]; keep(); drawPt(); }; const x = $('[data-x]', r); if (x) x.onclick = () => { pt.splice(i, 1); keep(); drawPt(); };
          $('[data-eq]', r).onclick = () => { q.open = !q.open; drawPt(); };
          box2.append(r);
          if (q.open) { // そうびを えらぶ (その なかまが そうびできる ものだけ)
            const ac = P.actors.find(a => a.id === q.a) || {}, cl = (P.classes || []).find(c => c.id === ac.cls) || {}, cats = [...(ac.cats || []), ...(cl.cats || [])], S = slotsOf(P, ac); q.eq = S.map((_, j) => (q.eq || [])[j] || '');
            const eb = h('<div class="bteq"></div>');
            S.forEach((sl, j) => { const L = P.items.filter(it => it.kind === sl.t && canEquip(P, { cats }, q.a, it)); const r2 = h(`<label>${esc(sl.n || sl.t)} <select class="inp"><option value="">なし</option>${L.map(it => `<option value="${esc(it.id)}" ${it.id === q.eq[j] ? 'selected' : ''}>${esc(it.name)}</option>`).join('')}</select></label>`); $('select', r2).onchange = e => { q.eq[j] = e.target.value; keep(); $('[data-eq]', r).textContent = '🛡' + (q.eq.filter(Boolean).length || ''); }; eb.append(r2); });
            box2.append(eb); } });
        if (pt.length < pmax && P.actors.some(a => !pt.some(q => q.a === a.id))) { const ad = h('<button class="btn sm">＋ なかまを くわえる</button>'); ad.onclick = () => { const nx = P.actors.find(a => !pt.some(q => q.a === a.id)); if (!nx) return; pt.push({ a: nx.id, lv: pt.length ? pt[pt.length - 1].lv : lv0 }); keep(); drawPt(); }; box2.append(ad); }
        $('[data-all]', box2).onclick = async () => { const v = await prompt2('みんなの Lv', String(pt[0] ? pt[0].lv : lv0)); const n2 = Math.max(1, Math.min(99, +v || 0)); if (!n2) return; pt.forEach(q => (q.lv = n2)); keep(); drawPt(); }; };
      drawPt();
      // もちもの (テストの たびに この かずに もどる)
      const bi = h('<div class="btpt btit"></div>'); bt.append(bi); P.btItems = P.btItems || {};
      const drawIt = () => { const T = P.btItems; Object.keys(T).forEach(id => { if (!P.items.some(it => it.id === id)) delete T[id]; });
        bi.innerHTML = `<div class="btpth">もちもの<button class="btn sm" data-fill>つかう ものを ぜんぶ ×5</button></div>`;
        Object.entries(T).forEach(([id, n]) => { const r = h(`<div class="btm"><select class="inp">${P.items.map(it => `<option value="${esc(it.id)}" ${it.id === id ? 'selected' : ''} ${it.id !== id && T[it.id] != null ? 'disabled' : ''}>${esc(it.name)}</option>`).join('')}</select><label>× <input class="inp" type="number" min="1" max="99" value="${n}"></label><button class="btn sm danger">✕</button></div>`);
          $('select', r).onchange = e => { const v = T[id]; delete T[id]; T[e.target.value] = v; drawIt(); }; $('input', r).onchange = e => { T[id] = Math.max(1, Math.min(99, +e.target.value || 1)); e.target.value = T[id]; }; $('button', r).onclick = () => { delete T[id]; drawIt(); }; bi.append(r); });
        const free = P.items.find(it => T[it.id] == null && !isEquip(P, it)) || P.items.find(it => T[it.id] == null);
        if (free) { const ad = h('<button class="btn sm">＋ アイテムを くわえる</button>'); ad.onclick = () => { T[free.id] = 3; drawIt(); }; bi.append(ad); }
        $('[data-fill]', bi).onclick = () => { P.items.filter(it => !isEquip(P, it) && it.kind !== 'key').forEach(it => { T[it.id] = 5; }); drawIt(); }; };
      drawIt();
      $('[data-sim]', bt).onclick = () => { keep(); Object.assign(o, w); const n = +$('[data-n]', bt).value || 1; simSheet(P, { en: Array(n).fill(o.id), boss: !!o.big, party: pt.map(q => ({ a: q.a, lv: q.lv, eq: q.eq })), items: { ...(P.btItems || {}) } }, o.name); };
      $('[data-go]', bt).onclick = () => { keep(); Object.assign(o, w); SC.clear(); EC.clear(); clearTimeout(saveT); DB.put(P).catch(() => {}); done = true; s.close(); const n = +$('[data-n]', bt).value || 1;
        Play.open(P, { test: true, battle: { en: Array(n).fill(o.id), boss: !!o.big, party: pt.map(q => ({ a: q.a, lv: q.lv, eq: q.eq })), items: { ...(P.btItems || {}) } }, back: () => { Editor.show(); Editor.setTab('Data'); } }); }; }
    const s = sheet({ title: { actors: '仲間', enemies: '敵', items: 'アイテム', skills: 'わざ', commons: 'コモンイベント', classes: '職業', sets: 'セット', ails: '状態 (バフ・デバフ・状態異常)', recipes: '合成の レシピ', achs: 'じっせき', reqs: '依頼 (けいじばんの おねがい)', stances: '構え' }[k], body, full: true, foot: `<button class="btn danger sm" id="dDel">🗑 けす</button><button class="btn sm" id="dDup">⧉ コピー</button><button class="btn pri" id="dOk">OK</button>`, onClose: () => { if (!done) Editor.data(); } });
    $('#dOk', s).onclick = () => { Object.assign(o, w); SC.clear(); EC.clear(); Editor.save(); done = true; s.close(); Editor.data(); };
    $('#dDup', s).onclick = () => { const c = clone(w); c.id = o.id[0] + uid(); c.name += '2'; P[k].push(c); Editor.save(); done = true; s.close(); Editor.data(); toast('コピーしました'); };
    $('#dDel', s).onclick = async () => { if (['actors', 'enemies', 'items', 'skills'].includes(k) && P[k].length < 2) return toast('さいごの 1つは けせません'); if (!(await ask(`「${o.name}」を けしますか？`, 'けす', 'やめる', true))) return; await Backup.snap(P, 'before', `「${o.name}」を けす`); P[k].splice(P[k].indexOf(o), 1); if (k === 'actors') { P.party = P.party.filter(id => id !== o.id); if (!P.party.length) P.party = [P.actors[0].id]; } Editor.save(); done = true; s.close(); Editor.data(); };
  },
  /* --- 設定 --- */
  settings() {
    const P = Editor.P, box = $('#setBody'); box.innerHTML = '';
    const prev = h(`<div class="tprev"><canvas width="240" height="176"></canvas></div>`); box.append(prev);
    const drawT = () => { const c = $('canvas', prev).getContext('2d'), g = { field: ['#7ec8f0', '#cfeefc'], forest: ['#3a7a5a', '#8ac8a0'], cave: ['#1a1410', '#3d322a'], castle: ['#2a2040', '#5a4a7a'], night: ['#0a0f2a', '#2a3a6a'], sea: ['#6ac0f0', '#d0f0ff'], lava: ['#3a0a0a', '#8a2a1a'] }[P.title.bg] || ['#0a0f2a', '#2a3a6a']; const gr = c.createLinearGradient(0, 0, 0, 176); gr.addColorStop(0, g[0]); gr.addColorStop(1, g[1]); c.fillStyle = gr; c.fillRect(0, 0, 240, 176); const im = P.title.img && IMGS.get(P.images[P.title.img]), bi = !im && bgImg(P.title.bg, P); if (!im && !bi && BGIM[P.title.bg]) BGIM[P.title.bg].addEventListener('load', drawT, { once: true }); if (bi) { const k = Math.max(240 / bi.naturalWidth, 176 / bi.naturalHeight); c.imageSmoothingEnabled = true; c.drawImage(bi, (240 - bi.naturalWidth * k) / 2, (176 - bi.naturalHeight * k) / 2, bi.naturalWidth * k, bi.naturalHeight * k); c.fillStyle = 'rgba(0,0,0,.15)'; c.fillRect(0, 0, 240, 176); } if (im) { const k = Math.max(240 / im.width, 176 / im.height); c.imageSmoothingEnabled = false; c.drawImage(im, (240 - im.width * k) / 2, (176 - im.height * k) / 2, im.width * k, im.height * k); } c.font = '20px "DotGothic16", monospace'; c.textAlign = 'center'; c.lineWidth = 4; c.strokeStyle = '#18161f'; c.strokeText(P.title.name, 120, 60); c.fillStyle = '#ffe680'; c.fillText(P.title.name, 120, 60); c.font = '10px "DotGothic16", monospace'; c.fillStyle = '#fff'; c.fillText(P.title.sub || '', 120, 80); c.fillText('▶ はじめから', 120, 140); };
    box.append(h('<div class="sgrp">タイトル画面</div>'));
    box.append(Form(P.title, [{ k: 'name', t: 'text', l: 'ゲームの タイトル' }, { k: 'sub', t: 'text', l: 'サブタイトル', ph: 'なくてもOK' }, { k: 'bg', t: 'bbgsel', l: '背景', opts: BBGS }, { k: 'bgm', t: 'bgmsel', l: 'BGM', opts: BGMS }], P, k => { if (k === 'bg' && P.title.img) { delete P.images[P.title.img]; P.title.img = ''; Editor.save(); toast('写真を はずして、えらんだ 背景に しました'); Editor.settings(); return; } drawT(); Editor.save(); }));
    const ib = h(`<div class="row2"><button class="btn sm">🖼 写真を 背景にする</button>${P.title.img ? '<button class="btn sm">写真を はずす</button>' : ''}</div>`); box.append(ib);
    $$('button', ib)[0].onclick = async () => { const f = await pickFile('image/*'); if (!f) return; const im = await readImg(f), id = 't' + uid(); P.images[id] = pixelize(im, 176, false); await loadImgs(P); P.title.img = id; Editor.save(); Editor.settings(); };
    if (P.title.img) $$('button', ib)[1].onclick = () => { delete P.images[P.title.img]; P.title.img = ''; Editor.save(); Editor.settings(); };
    // 戦闘の 曲: ふつうの 戦闘と ボス戦 (マップの 設定や イベントで きめた 曲が あれば そちらが さき)
    box.append(h('<div class="sgrp">🎵 戦闘の 曲</div>'));
    box.append(Form(P, [{ k: 'bbgm', t: 'bgmsel', def: 'battle', l: 'ふつうの 戦闘', opts: [['', 'たたかい (はじめの 曲)'], ...BGMS] }, { k: 'bossBgm', t: 'bgmsel', def: 'boss', l: 'ボス戦', opts: [['', 'ボス (はじめの 曲)'], ...BGMS] }], P, k => { if (!P[k]) delete P[k]; Editor.save(); }));
    box.append(h('<p class="note">マップの 設定で 戦闘の BGM を きめた マップでは、そちらが ながれます。</p>'));

    box.append(h('<div class="sgrp">📲 アプリの アイコン <small>(ホーム画面に おいたときの 絵)</small></div>'));
    { const ai = { f: (P.appIcon || {}).f || '', bg: (P.appIcon || {}).bg || '#4a6cd4' }, pv = h('<div class="aicon"></div>');
      const drawI = () => appIconLoad(P).then(() => { pv.innerHTML = ''; const c = drawAppIcon(P, 96); c.className = 'aiconc'; pv.append(c, h(`<span>${esc(P.title.name || P.name)}</span>`)); });
      box.append(pv, Form(ai, [{ k: 'f', t: 'face', l: 'アイコンの 顔 (えらばないと さいしょの 仲間)' }, { k: 'bg', t: 'color', l: '背景の 色' }], P, () => { P.appIcon = { f: ai.f || undefined, bg: ai.bg }; drawI(); Editor.save(); })); drawI(); }
    box.append(h('<div class="sgrp">はじまり</div>'));
    const st = { pos: 1, map: P.start.map, x: P.start.x, y: P.start.y, gold: P.gold, diff: P.diff || 'normal', pmax: PMAX(P), rmax: RMAX(P) };
    box.append(Form(st, [{ k: 'pos', t: 'pos', l: 'スタート地点' }, { k: 'gold', t: 'num', l: 'はじめの お金', min: 0, max: 999999 }, { k: 'pmax', t: 'num', l: 'パーティの 人数 (1〜6)', min: 1, max: 6 }, { k: 'bview', t: 'sel', l: '戦闘の 見え方', opts: BVIEWS }, { k: 'rmax', t: 'num', l: '酒場に あずけられる 人数 (0で 酒場なし)', min: 0, max: 99 }, { k: 'diff', t: 'sel', l: 'むずかしさ', opts: Object.entries(DIFFS).map(([k, d]) => [k, d.n + (k === 'easy' ? ' (敵が よわい・けいけんち 多め)' : k === 'hard' ? ' (敵が つよい)' : '')]) }], P, k => { if (k === 'pos') P.start = { map: st.map, x: st.x, y: st.y }; P.gold = st.gold; P.diff = st.diff; P.pmax = st.pmax; P.rmax = st.rmax; if (P.party.length > PMAX(P)) P.party = P.party.slice(0, PMAX(P)); Editor.save(); Editor.draw(); }));
    box.append(h(`<p class="note">さいしょの仲間: ${esc(P.party.map(id => nm(P.actors, id)).join('、'))}　(「データ」→「仲間」で かえられます)</p>`));
    box.append(h('<div class="sgrp">装備 <small>(みんな 共通。キャラごとに かえるのは「仲間」で)</small></div>'));
    { const et = h('<div class="swc"></div>'); const drawEt = () => { et.innerHTML = '<p class="note">装備の しゅるい (アイテムの しゅるいに でます)。ぶきは こうげき、よろいは ぼうぎょ、ほかは えらんだ つよさが のびます</p>'; if (!Array.isArray(P.etypes) || !P.etypes.length) P.etypes = clone(ETYPES_DEF);
        P.etypes.forEach((t, i) => { const r = h('<div class="swcr"></div>'), n = h('<input class="inp">'); n.value = t.name; n.oninput = () => { t.name = n.value || t.id; Editor.save(); }; r.append(n);
          if (!['weapon', 'armor', 'acc'].includes(t.id)) { const x = h('<button class="btn sm danger">✕</button>'); x.onclick = async () => { const used = P.items.filter(it => it.kind === t.id).length; if (used && !(await ask(`この しゅるいの アイテムが ${used}こ あります。けしますか？ (アイテムは「だいじなもの」に なります)`, 'けす', 'やめる', true))) return; P.items.forEach(it => { if (it.kind === t.id) it.kind = 'key'; }); P.etypes.splice(i, 1); Editor.save(); drawEt(); drawSl(); }; r.append(x); }
          et.append(r); });
        const ad = h('<button class="btn sm">＋ 装備の しゅるいを ふやす (れい: たて・かぶと)</button>'); ad.onclick = async () => { const nm2 = await prompt2('あたらしい 装備の しゅるい', 'たて'); if (!nm2) return; P.etypes.push({ id: 'et' + uid(), name: nm2 }); Editor.save(); drawEt(); drawSl(); }; et.append(ad); };
      const slw = h('<div></div>'); const drawSl = () => { slw.innerHTML = ''; const o2 = { slots: Array.isArray(P.slots) && P.slots.length ? P.slots : clone(SLOTS_DEF) }; P.slots = o2.slots; slw.append(Form(o2, [{ k: 'slots', t: 'slots', l: '共通の 装備の 欄 (ならび・数)' }], P, () => { P.slots = o2.slots; Editor.save(); }));
        const ad = h('<button class="btn sm">＋ 盾・頭・体・足の 欄を まとめて たす</button>'); ad.onclick = () => { [['盾', 'shield'], ['頭', 'head'], ['体', 'armor'], ['足', 'foot']].forEach(([n, t]) => { if (!P.slots.some(s => s.t === t) && etypes(P).some(e => e.id === t)) { const i = P.slots.findIndex(s => s.t === 'acc'); P.slots.splice(i < 0 ? P.slots.length : i, 0, { n, t }); } }); Editor.save(); drawSl(); toast('欄を たしました'); }; slw.append(ad); };
      const ec = h('<div class="swc"></div>'); const drawEc = () => { ec.innerHTML = '<p class="note">装備の カテゴリ (女性用・剣士用 など)。キャラに カテゴリを つけて、装備に「そうびできる カテゴリ」を えらぶと、その カテゴリの キャラだけ そうびできます</p>'; if (!Array.isArray(P.ecats)) P.ecats = [];
        P.ecats.forEach((c, i) => { const r = h('<div class="swcr"></div>'), n = h('<input class="inp">'), x = h('<button class="btn sm danger">✕</button>'); n.value = c.name; n.oninput = () => { c.name = n.value || '?'; Editor.save(); };
          x.onclick = async () => { if (!(await ask(`カテゴリ「${c.name}」を けしますか？`, 'けす', 'やめる', true))) return; P.ecats.splice(i, 1); [...P.actors, ...P.items].forEach(o => ['cats', 'ecat'].forEach(k => { if (Array.isArray(o[k])) o[k] = o[k].filter(id => id !== c.id); })); Editor.save(); drawEc(); };
          r.append(n, x); ec.append(r); });
        const ad = h('<button class="btn sm">＋ カテゴリを つくる (れい: 女性・剣士・まほうつかい)</button>'); ad.onclick = async () => { const nm2 = await prompt2('あたらしい カテゴリ', '女性'); if (!nm2) return; P.ecats.push({ id: 'ec' + uid(), name: nm2 }); Editor.save(); drawEc(); }; ec.append(ad); };
      const nameList = (key, pre, note, addL, def, refs) => { const w2 = h('<div class="swc"></div>'); const draw = () => { w2.innerHTML = `<p class="note">${note}</p>`; if (!Array.isArray(P[key])) P[key] = [];
          P[key].forEach((c, i) => { const r = h('<div class="swcr"></div>'), n = h('<input class="inp">'), x = h('<button class="btn sm danger">✕</button>'); n.value = c.name; n.oninput = () => { c.name = n.value || '?'; Editor.save(); };
            x.onclick = async () => { if (!(await ask(`「${c.name}」を けしますか？`, 'けす', 'やめる', true))) return; P[key].splice(i, 1); refs(c.id); Editor.save(); draw(); }; r.append(n, x); w2.append(r); });
          const ad = h(`<button class="btn sm">${addL}</button>`); ad.onclick = async () => { const nm2 = await prompt2(addL.replace('＋ ', ''), def); if (!nm2) return; P[key].push({ id: pre + uid(), name: nm2 }); Editor.save(); draw(); }; w2.append(ad); }; draw(); return w2; };
      const clr = (id, keys) => [...P.enemies, ...P.items, ...P.skills, ...P.actors, ...(P.classes || []), ...(P.sets || [])].forEach(o => keys.forEach(k => { if (o[k] === id) o[k] = ''; }));
      drawEt(); drawSl(); drawEc(); box.append(et, slw, ec);
      box.append(h('<div class="sgrp">種族・属性・ぶきの しゅるい</div>'));
      box.append(nameList('races', 'rc', '敵の 種族 (ドラゴン・アンデッド など)。装備や わざの「とっこう」で その 種族に つよく できます', '＋ 種族を つくる', 'ドラゴン', id => clr(id, ['race', 'slay'])));
      box.append(nameList('els', 'el', 'じぶんで つくる 属性 (ほのお・こおり・いなずま の ほかに)。わざ・敵の 弱点・装備で えらべます', '＋ 属性を つくる', 'ひかり', id => clr(id, ['el', 'weak', 'res', 'nul', 'elw', 'elr'])));
      box.append(nameList('wtypes', 'wt', 'ぶきの しゅるい (剣・弓・つえ など)。装備に つけて、わざの「この ぶきの ときだけ」に つかいます', '＋ ぶきの しゅるいを つくる', '剣', id => { [...P.items].forEach(o => { if (o.wtype === id) o.wtype = ''; }); P.skills.forEach(o => { if (o.needW) o.needW = o.needW.filter(x => x !== id); }); }));
      const o5 = { winTheme: P.winTheme || 'blue', winA: P.winA || 92, winSq: !!P.winSq }; const pv = h('<canvas width="240" height="60" style="width:240px;height:60px;image-rendering:pixelated;border-radius:6px;background:#2a6a3a"></canvas>');
      const drawPv = () => { const g = pv.getContext('2d'); g.clearRect(0, 0, 240, 60); g.fillStyle = '#3d8a4a'; g.fillRect(0, 0, 240, 60); const th = WTC[o5.winTheme] || WTC.blue, a = Math.min(100, o5.winA || 92) / 100, r = o5.winSq ? 0 : 4; g.fillStyle = `rgba(${th[0]},${a})`; g.beginPath(); g.roundRect(10, 10, 220, 40, r); g.fill(); g.strokeStyle = th[1]; g.lineWidth = 1.4; g.beginPath(); g.roundRect(12, 12, 216, 36, r); g.stroke(); g.fillStyle = '#fff'; g.font = '13px "DotGothic16", monospace'; g.fillText('まどの みほん', 24, 35); };
      box.append(h('<div class="sgrp">まどの デザイン (戦闘・メニュー・会話)</div>'), Form(o5, [{ k: 'winTheme', t: 'sel', l: '色', opts: WTHEMES }, { k: 'winA', t: 'num', l: 'こさ (%)  40 〜 100', min: 40, max: 100 }, { k: 'winSq', t: 'bool', l: 'かどを 四角に する' }], P, () => { P.winTheme = o5.winTheme === 'blue' ? undefined : o5.winTheme; P.winA = (o5.winA | 0) === 92 ? undefined : Math.max(40, Math.min(100, o5.winA | 0)); P.winSq = !!o5.winSq || undefined; Editor.save(); drawPv(); }), pv); drawPv();
      const o7 = Object.fromEntries(CMDN.map(([k]) => [k, (P.cmdN || {})[k] || '']));
      const CMG = { b: '戦闘', m: 'メニュー', t: 'タイトル' };
      box.append(h('<div class="sgrp">コマンドの 名前 (からで いつもの 名前)</div>'), Form(o7, CMDN.map(([k, d]) => ({ k, t: 'text', l: `${CMG[k[0]]}: ${d}`, ph: d })), P, () => { const o = {}; CMDN.forEach(([k]) => { const v = String(o7[k] || '').trim(); if (v) o[k] = v.slice(0, 10); }); P.cmdN = Object.keys(o).length ? o : undefined; Editor.save(); }));
      const o6 = Object.fromEntries(TERMS.map(([k]) => [k, (P.terms || {})[k] || '']));
      box.append(h('<div class="sgrp">ステータスの 名前 (からで いつもの 名前)</div>'), Form(o6, TERMS.map(([k, d]) => ({ k, t: 'text', l: { hp: 'HP', mp: 'MP', atk: 'こうげき', def: 'ぼうぎょ', spd: 'すばやさ', mat: '魔力', mdf: '魔力防御', lv: 'レベル', exp: 'けいけんち', gold: 'お金の 単位 (G)' }[k], ph: d })), P, () => { const o = {}; TERMS.forEach(([k]) => { const v = String(o6[k] || '').trim(); if (v) o[k] = v.slice(0, 8); }); P.terms = Object.keys(o).length ? o : undefined; Editor.save(); }));
      const oO = { orient: P.orient || '', vpad: !!P.vpad, padType: P.padType || 'stick', stickBtn: P.stickBtn != null ? P.stickBtn : P.stickA ? 'a' : '', btnS: P.btnS || '', ctrl: !P.noCtrl, padS: P.padS || 'm', padA: P.padA == null ? 55 : P.padA }; box.append(h('<div class="sgrp">📱 画面の 向きと パッド</div>'), Form(oO, [{ k: 'orient', t: 'sel', l: 'この 作品の 向き', wide: true, opts: ORIENTS }, { k: 'vpad', t: 'bool', l: '🎮 画面に パッドを 出す (オフ = さわって あそぶ)' }, { k: 'padType', t: 'sel', l: '🎮 パッドの しゅるい', wide: true, opts: PADTYPES, when: o => o.vpad }, { k: 'stickBtn', t: 'sel', l: '🅰 スティックの ときの ボタン', opts: STICKBTNS, when: o => o.vpad && o.padType === 'stick' }, { k: 'btnS', t: 'sel', l: '🅰 ボタンの 大きさ', opts: BTNS, when: o => o.vpad && (o.padType !== 'stick' || o.stickBtn) }, { k: 'ctrl', t: 'bool', l: '🕹 コントローラー (ゲームパッド) で あそべる' }, { k: 'padS', t: 'sel', l: '🎮 パッド・スティックの 大きさ', opts: PADS, when: o => o.vpad }, { k: 'padA', t: 'num', l: '🎮 パッドの こさ (%)', min: 15, max: 100, when: o => o.vpad }], P, () => { P.orient = oO.orient || ''; if (!P.orient) delete P.orient; P.vpad = oO.vpad ? true : undefined; P.padType = oO.padType === 'stick' ? undefined : oO.padType; delete P.stickA; P.stickBtn = oO.stickBtn || undefined; P.btnS = oO.btnS || undefined; P.noCtrl = oO.ctrl ? undefined : true; P.padS = oO.padS === 'm' ? undefined : oO.padS; P.padA = (oO.padA | 0) === 55 ? undefined : Math.max(15, Math.min(100, oO.padA | 0)); Editor.save(); }), h('<p class="note">たて向き = スマホを たてに もって あそぶ 作品 (上下に ひろく 見える)。よこ向き = いつも 15×11マスの 画面。</p>'));
      const o4 = { spLv: P.spLv == null ? 1 : P.spLv, warpMenu: !!P.warpMenu, mini: !!P.mini, autoSave: !!P.autoSave, noFast: !!P.noFast, noResult: !!P.noResult }; box.append(h('<div class="sgrp">ゲームの しくみ (スキルポイント・ワープ・セーブ・戦闘)</div>'), Form(o4, [{ k: 'spLv', t: 'num', l: 'レベルが 1 あがると もらえる SP', min: 0, max: 99 }, { k: 'warpMenu', t: 'bool', l: 'メニューの「きろく」から いつでも ワープできる' }, { k: 'mini', t: 'bool', l: '🧭 ミニマップを 右上に 出す' }, { k: 'autoSave', t: 'bool', l: '💾 マップを いどうしたら オートセーブ (「つづきから」で えらべる)' }, { k: 'noFast', t: 'bool', l: '⏩ 早送りボタンを 出さない' }, { k: 'noResult', t: 'bool', l: '🏆 勝ったときの リザルト画面を つかわない (メッセージで 出す)' }], P, () => { P.noResult = !!o4.noResult; P.spLv = o4.spLv | 0; P.warpMenu = !!o4.warpMenu; P.mini = !!o4.mini; P.autoSave = !!o4.autoSave; P.noFast = !!o4.noFast; Editor.save(); }));
      const o3 = { atkF: P.atkF || '' }; box.append(Form(o3, [{ k: 'atkF', t: 'formula', l: 'ふつうの こうげきの ダメージ 計算式 (みかたも てきも。からっぽ = いつもの)' }], P, () => { P.atkF = o3.atkF.trim(); Editor.save(); })); }
    // スイッチ・変数の 名前: 20こずつの ページ・さがす・しぼりこみ
    { const usedS = new Set(), usedV = new Set(); const scan = L => (L || []).forEach(c => { if ((c.c === 'sw' || (c.c === 'if' && c.k === 'sw')) && c.n) usedS.add(+c.n); if (c.vn) usedV.add(+c.vn); (c.br || []).forEach(scan); (c.cmds || []).forEach(x => scan([x])); });
      P.maps.forEach(m => [...(m.events || []), ...(m.mevs || [])].forEach(e => (e.pages || []).forEach(p => { scan(p.cmds); const cd = p.cond || {}; if (cd.sw) usedS.add(+cd.sw); if (cd.sw2) usedS.add(+cd.sw2); (cd.swc || []).forEach(q => q && q.n && usedS.add(+q.n)); if (cd.v) usedV.add(+cd.v); }))); (P.commons || []).forEach(c => scan(c.cmds));
      const svBox = (kind, title) => {
        const isS = kind === 'sw', nm = isS ? P.swNames : (P.varNames = P.varNames || {}), used = isS ? usedS : usedV, cntK = isS ? 'swN' : 'varN', N = () => (isS ? SWN(P) : VARN(P)), def = i => (isS ? 'スイッチ' : '変数') + i, PS = 20;
        const st = Editor['sv_' + kind] = Editor['sv_' + kind] || { pg: 0, q: '', f: 'all' };
        const wrap = h('<div class="svbox"></div>'), top = h(`<div class="svtop"><input class="inp" type="search" placeholder="🔍 名前・番号で さがす"><select class="inp"><option value="all">ぜんぶ</option><option value="named">名前が ある</option><option value="used">つかっている</option></select></div>`), list = h('<div class="swl svl"></div>'), pager = h('<div class="svpg"></div>');
        const [qi, fs] = [$('input', top), $('select', top)]; qi.value = st.q; fs.value = st.f;
        const ids = () => { const q = st.q.trim().toLowerCase(); return Array.from({ length: N() }, (_, k) => k + 1).filter(i => (st.f === 'all' || (st.f === 'named' ? !!nm[i] : used.has(i))) && (!q || String(i) === q || (nm[i] || '').toLowerCase().includes(q))); };
        const draw = () => {
          const L = ids(), pages = Math.max(1, Math.ceil(L.length / PS)); st.pg = Math.min(st.pg, pages - 1); list.innerHTML = '';
          L.slice(st.pg * PS, st.pg * PS + PS).forEach(i => { const r = h(`<label class="sklr"><span class="swn">${i}</span><input class="inp" placeholder="${def(i)}${used.has(i) ? ' ●' : ''}"></label>`); const ip = $('input', r); ip.value = nm[i] || ''; ip.oninput = () => { if (ip.value) nm[i] = ip.value; else delete nm[i]; Editor.save(); }; if (used.has(i)) r.classList.add('used'); list.append(r); });
          if (!L.length) list.append(h('<p class="note">あてはまる ものが ありません</p>'));
          pager.innerHTML = ''; if (pages > 1) { const pv = h('<button class="btn sm">◀</button>'), nx = h('<button class="btn sm">▶</button>'), sl = h('<select class="inp"></select>'); for (let k = 0; k < pages; k++) { const a = L[k * PS], z = L[Math.min(L.length, k * PS + PS) - 1]; sl.append(h(`<option value="${k}">${a} 〜 ${z}</option>`)); } sl.value = st.pg; pv.disabled = st.pg === 0; nx.disabled = st.pg >= pages - 1; pv.onclick = () => { st.pg--; draw(); }; nx.onclick = () => { st.pg++; draw(); }; sl.onchange = () => { st.pg = +sl.value; draw(); }; pager.append(pv, sl, nx); }
          ad.textContent = `＋ 10こ ふやす (いま ${N()}こ)`;
        };
        qi.oninput = () => { st.q = qi.value; st.pg = 0; draw(); }; fs.onchange = () => { st.f = fs.value; st.pg = 0; draw(); };
        const ad = h('<button class="btn sm"></button>'); ad.onclick = () => { P[cntK] = Math.min(500, Math.max(N(), P[cntK] || 0) + 10); Editor.save(); toast(`${isS ? 'スイッチ' : '変数'}が ${P[cntK]}こに なりました`); st.f = 'all'; fs.value = 'all'; st.q = ''; qi.value = ''; st.pg = Math.ceil(N() / PS) - 1; draw(); };
        const ft = h('<div class="svft"></div>'); ft.append(ad, h('<span class="note">● = イベントで つかっています</span>'));
        wrap.append(top, list, pager, ft); draw(); return wrap;
      };
      box.append(h('<div class="sgrp">スイッチの名前・変数の名前 <small>(わかりやすく メモ)</small></div>'));
      const tg = h('<div class="evmode"><button data-m="sw">🔘 スイッチ</button><button data-m="var">🔢 変数</button></div>'), W = { sw: svBox('sw'), var: svBox('var') };
      const setK = k => { Editor.svK = k; $$('button', tg).forEach(b => b.classList.toggle('on', b.dataset.m === k)); W.sw.style.display = k === 'sw' ? '' : 'none'; W.var.style.display = k === 'var' ? '' : 'none'; };
      $$('button', tg).forEach(b => (b.onclick = () => setK(b.dataset.m))); const holder = h('<div></div>'); holder.append(tg, W.sw, W.var); box.append(holder); setK(Editor.svK || 'sw'); }
    box.append(h('<div class="sgrp">書き出し</div>'));
    const ex = h(`<div class="list"><button class="li" data-k="html">📱 遊べるファイルで 書き出す<small>家族のスマホに送ると、ブラウザだけで 遊べます(ネットにつながっていれば もじも きれい)</small></button><button class="li" data-k="json">💾 作りかけを 書き出す (.rpg.json)<small>べつの端末の RPGアトリエで つづきを作れます</small></button></div>`); box.append(ex);
    $$('[data-k]', ex).forEach(b => (b.onclick = () => (b.dataset.k === 'html' ? Exporter.html(P) : Exporter.json(P))));
    // 設定を タブで わける (見出しの 名前で なかま わけ)
    { const CATS = [['🎮 ゲーム', ['タイトル画面', '🎵 戦闘の 曲', 'はじまり', '📱 画面の']], ['⚔ しくみ', ['ゲームの しくみ']], ['🛡 装備・属性', ['装備', '種族']], ['🎨 見た目・名前', ['まどの', 'コマンドの', 'ステータスの']], ['🔢 スイッチ・変数', ['スイッチの', '変数の']], ['📤 書き出し', ['書き出し']]];
      let cur = 0; const kids = [...box.children].map(el => { if (el.classList.contains('sgrp')) { const t = el.textContent, i = CATS.findIndex(c => c[1].some(x => t.startsWith(x))); if (i >= 0) cur = i; } return [el, cur]; });
      const bar = h(`<div class="ftabs stabs">${CATS.map(([l], i) => `<button data-i="${i}">${l}</button>`).join('')}</div>`);
      const show = () => { const t = Editor.setSub | 0; kids.forEach(([el, c]) => el.classList.toggle('stHide', c !== t)); bar.querySelectorAll('button').forEach(b => b.classList.toggle('on', +b.dataset.i === t)); };
      bar.querySelectorAll('button').forEach(b => (b.onclick = () => { Editor.setSub = +b.dataset.i; show(); bar.scrollIntoView({ block: 'nearest' }); })); box.prepend(bar); show(); }
    document.fonts.load('20px "DotGothic16"').then(drawT, drawT); drawT();
  },
};

// 戦闘バランスの しらべ: 見えない ところで エンジンを うごかし、おなじ 戦闘を 何回も 自動で たたかう
const runSim = (P, bt, onP) => new Promise(ok => {
  const host = h('<div style="position:fixed;left:-9999px;top:0;width:240px;height:176px;overflow:hidden"><div class="simbox"><canvas></canvas></div></div>'); document.body.append(host);
  ENG.start(clone(P), $('.simbox', host), { sim: bt, onSim: (R, done) => { onP && onP(R); if (done) { ENG.stop(); host.remove(); ok(R); } } });
});
const simSheet = (P, bt0, ename) => {
  const st = { n: 100, tac: 'balance', busy: false }, body = h('<div class="simv"></div>'), s = sheet({ title: `📊 戦闘バランス — ${esc(ename || '')}`, body, full: true });
  const avg = a => a.length ? a.reduce((x, y) => x + y, 0) / a.length : 0, pct = v => Math.round(v * 100);
  const verdict = R => { const w = R.win / R.n, hp = avg(R.hp); return w < 0.3 ? ['😱 とても むずかしい', '#ff6b6b', 'レベルを あげるか、敵を よわく しよう'] : w < 0.65 ? ['😣 むずかしい', '#ffa94d', 'ボス なら ちょうど いいかも'] : w < 0.95 ? ['🙂 ちょうど いい', '#69db7c', 'はらはら する 戦い'] : hp > 0.75 && avg(R.wturns) <= 2.5 ? ['😪 かんたん すぎる', '#74c0fc', 'ざこ なら OK。ボスなら もっと つよく'] : ['😊 かんたん', '#8ce99a', 'ふつうの ざこ 向き']; };
  const card = (R, done) => { if (!R || !R.n) return '<p class="note">まだ しらべて いません</p>'; const [vt, vc, vh] = verdict(R);
    return `<div class="simres"><div class="simbar"><i style="width:${pct(R.win / R.n)}%;background:#69db7c"></i><i style="width:${pct(R.draw / R.n)}%;background:#adb5bd"></i><i style="width:${pct(R.lose / R.n)}%;background:#ff6b6b"></i></div>
      <div class="simgrid"><div><small>かった</small><b>${pct(R.win / R.n)}%</b></div><div><small>まけた</small><b>${pct(R.lose / R.n)}%</b></div><div><small>おわらない</small><b>${pct(R.draw / R.n)}%</b></div>
      <div><small>かつまで (平均)</small><b>${avg(R.wturns).toFixed(1)} ターン</b></div><div><small>のこりHP (かったとき)</small><b>${pct(avg(R.hp))}%</b></div><div><small>たおれた なかま</small><b>${avg(R.down).toFixed(1)} 人</b></div></div>
      ${done ? `<p class="simv1" style="color:${vc}"><b>${vt}</b> <small>${vh}</small></p>` : `<p class="note">しらべちゅう… ${R.n}回</p>`}</div>`; };
  let last = null, lvRows = null;
  const render = () => { body.innerHTML = `<p class="note">なかま: ${esc(bt0.party.map(q => `${nm(P.actors, q.a)} Lv${q.lv}`).join('、'))}　敵: ${bt0.en.length}たい</p>
    <div class="row2"><label>回数 <select class="inp" data-n>${[30, 100, 300].map(v => `<option ${v === st.n ? 'selected' : ''}>${v}</option>`).join('')}</select></label>
    <label>なかまの さくせん <select class="inp" data-t>${TACS.filter(t => t[0] !== 'manual').map(t => `<option value="${t[0]}" ${t[0] === st.tac ? 'selected' : ''}>${t[1]}</option>`).join('')}</select></label></div>
    <div class="row2"><button class="btn pri" data-run ${st.busy ? 'disabled' : ''}>▶ しらべる</button><button class="btn" data-lv ${st.busy ? 'disabled' : ''}>📈 Lvごとに しらべる</button></div>
    <div class="simout">${card(last, !st.busy)}</div>
    ${lvRows ? `<div class="sgrp">Lvごとの かつ わりあい</div><table class="simlv">${lvRows.map(r => `<tr><td>Lv${r.lv}${r.base ? ' (いま)' : ''}</td><td><div class="simbar sm"><i style="width:${pct(r.R.win / r.R.n)}%;background:#69db7c"></i><i style="width:${pct(r.R.lose / r.R.n)}%;background:#ff6b6b;margin-left:auto"></i></div></td><td>${pct(r.R.win / r.R.n)}%</td></tr>`).join('')}</table><p class="note">Lvを 上下に ずらして 30回ずつ たたかいました (みんな おなじだけ ずらす)。</p>` : ''}
    <p class="note">※ なかまは えらんだ さくせんで 自動で たたかいます。じっさいに 人が あそぶと すこし かわります。</p>`;
    $('[data-n]', body).onchange = e => { st.n = +e.target.value; }; $('[data-t]', body).onchange = e => { st.tac = e.target.value; };
    $('[data-run]', body).onclick = async () => { st.busy = true; last = null; render(); const R = await runSim(P, { ...bt0, n: st.n, tac: st.tac }, R => { last = R; $('.simout', body).innerHTML = card(R, false); }); last = R; st.busy = false; render(); };
    $('[data-lv]', body).onclick = async () => { st.busy = true; lvRows = []; render(); for (const d of [-3, -2, -1, 0, 1, 2, 3]) { const party = bt0.party.map(q => ({ ...q, lv: Math.max(1, Math.min(99, q.lv + d)) })); if (d && party.every((q, i) => q.lv === bt0.party[i].lv)) continue; const R = await runSim(P, { ...bt0, party, n: 30, tac: st.tac }); lvRows.push({ lv: party[0].lv, base: !d, R }); render(); st.busy = true; } st.busy = false; render(); };
  };
  render();
};

// マップの 自動生成: 通れる 道や へやの ある マップを つくる (そのあと 自分で 手なおし できる)
const MAPGEN = [['dungeon', '🏰 ダンジョン (へやと 通路)'], ['cave', '🕳 洞くつ'], ['field', '🌳 森と 草原'], ['snow', '❄ 雪の 野原'], ['beach', '🏖 砂はまと 海'], ['town', '🏘 町'], ['city', '🏙 げんだいの 町'], ['house', '🛏 いえの 中'], ['shopin', '🏪 お店の 中'], ['innin', '🛌 宿屋の 中'], ['school', '🏫 学校の 中'], ['castle', '👑 お城の 中']];
const genMap = (P, type, w, h, seed) => {
  let s = (seed >>> 0) || 1; const R = () => { s = s + 0x6D2B79F5 | 0; let t = Math.imul(s ^ s >>> 15, 1 | s); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; };
  const ri = (a, b) => a + Math.floor(R() * (b - a + 1)), pick = a => a[Math.floor(R() * a.length)];
  const m = newMap('', w, h, 1), L0 = m.L0, L1 = m.L1, I = (x, y) => y * w + x, inb = (x, y) => x >= 0 && y >= 0 && x < w && y < h, D4 = [[1, 0], [-1, 0], [0, 1], [0, -1]];
  const addEv = (key, x, y, o = {}) => { const ev = { id: uid(), x, y, ...TEMPLATES[key].make(P), ...o }; m.events.push(ev); return ev; };
  const evAt = (x, y) => m.events.some(e => e.x === x && e.y === y);
  const walk = (x, y) => inb(x, y) && TILES[L0[I(x, y)]] && TILES[L0[I(x, y)]].p && !(L1[I(x, y)] && TILES[L1[I(x, y)]] && !TILES[L1[I(x, y)]].p) && !evAt(x, y);
  const dist = (sx, sy) => { const d = new Map([[I(sx, sy), 0]]), q = [[sx, sy]]; for (let i = 0; i < q.length; i++) { const [x, y] = q[i]; for (const [dx, dy] of D4) { const nx = x + dx, ny = y + dy; if (walk(nx, ny) && !d.has(I(nx, ny))) { d.set(I(nx, ny), d.get(I(x, y)) + 1); q.push([nx, ny]); } } } return d; };
  const far = (sx, sy) => { let b = null, bd = -1; dist(sx, sy).forEach((v, k) => { if (v > bd) { bd = v; b = k; } }); return [b % w, Math.floor(b / w)]; };
  const noise = sc => { const gw = Math.ceil(w / sc) + 2, gh = Math.ceil(h / sc) + 2, G = Array.from({ length: gw * gh }, R); return (x, y) => { const fx = x / sc, fy = y / sc, x0 = Math.floor(fx), y0 = Math.floor(fy), tx = fx - x0, ty = fy - y0, sm = t => t * t * (3 - 2 * t), a = G[y0 * gw + x0], b = G[y0 * gw + x0 + 1], c = G[(y0 + 1) * gw + x0], d = G[(y0 + 1) * gw + x0 + 1]; return (a + (b - a) * sm(tx)) * (1 - sm(ty)) + (c + (d - c) * sm(tx)) * sm(ty); }; };
  let start = [1, 1]; const need = [];   // need = とどかないと こまる 場所 (へやの まんなか など)
  // ---- 絵の パーツ (大きな 木・建物・家具) を おく。おいて 道が ふさがったら やめる ----
  const GR = k => TGRP[k] && TGRP[k].ids;
  const reachOk = () => { const d = dist(...start), ok = (x, y) => [[0, 0], ...D4].some(([dx, dy]) => d.has(I(x + dx, y + dy))); return m.events.every(e => ok(e.x, e.y)) && need.every(([x, y]) => ok(x, y)); };
  const fits = (k, x, y, ok, pad) => { const g = GR(k); if (!g) return false; for (let yy = y - pad; yy < y + g.length + pad; yy++) for (let xx = x - pad; xx < x + g[0].length + pad; xx++) if (!inb(xx, yy) || L1[I(xx, yy)] || !ok(L0[I(xx, yy)]) || evAt(xx, yy) || (xx === start[0] && yy === start[1])) return false; return true; };
  const addSafe = (key, x, y, o) => { const ev = addEv(key, x, y, o); if (reachOk()) return ev; m.events.pop(); return null; };
  const tryPut = (k, x, y, ok, pad = 0) => {
    if (!fits(k, x, y, ok, pad)) return false; const g = GR(k); g.forEach((r, gy) => r.forEach((id, gx) => { if (id) L1[I(x + gx, y + gy)] = id; }));
    if (reachOk()) return true; g.forEach((r, gy) => r.forEach((id, gx) => { L1[I(x + gx, y + gy)] = 0; })); return false;
  };
  const try1 = (id, x, y) => {
    if (!inb(x, y) || L1[I(x, y)] || evAt(x, y) || (x === start[0] && y === start[1]) || !TILES[L0[I(x, y)]] || !TILES[L0[I(x, y)]].p) return false;
    L1[I(x, y)] = id; if (TILES[id].p || reachOk()) return true; L1[I(x, y)] = 0; return false;
  };
  // 森 (7) の 2×2 を 大きな 木に かえる
  const bigTrees = (ks, ground, pr) => { for (let y = 0; y + 1 < h; y += 2) for (let x = (y >> 1) % 2; x + 1 < w; x += 2) if (L0[I(x, y)] === 7 && L0[I(x + 1, y)] === 7 && L0[I(x, y + 1)] === 7 && L0[I(x + 1, y + 1)] === 7 && !L1[I(x, y)] && !L1[I(x + 1, y)] && !L1[I(x, y + 1)] && !L1[I(x + 1, y + 1)] && R() < pr) { const g = GR(pick(ks)); if (!g) continue; [[0, 0], [1, 0], [0, 1], [1, 1]].forEach(([dx, dy]) => { L0[I(x + dx, y + dy)] = ground; L1[I(x + dx, y + dy)] = g[dy][dx]; }); } };
  // 建物の 中: かべで かこんだ へやを 区切る (BSP)。へやの リストを かえす
  const rooms = (wall, floors, x0, y0, x1, y1) => {
    const out = []; const split = (x, y, rw, rh, dep) => {
      const cv = rw >= 11 && (rw >= rh * 1.2 || rh < 9), chz = rh >= 9;
      if (dep < 4 && (cv || chz) && !(rw * rh < 70 && R() < 0.5)) {
        if (cv) { const sx = x + ri(4, rw - 5); for (let yy = y; yy < y + rh; yy++) L0[I(sx, yy)] = wall; const gy = y + ri(1, rh - 2); L0[I(sx, gy)] = -1; split(x, y, sx - x, rh, dep + 1); split(sx + 1, y, x + rw - sx - 1, rh, dep + 1); }
        else { const sy = y + ri(4, rh - 5); for (let xx = x; xx < x + rw; xx++) L0[I(xx, sy)] = wall; L0[I(xx0(x, rw), sy)] = -1; split(x, y, rw, sy - y, dep + 1); split(x, sy + 1, rw, y + rh - sy - 1, dep + 1); }
        return;
      }
      const f = pick(floors); for (let yy = y; yy < y + rh; yy++) for (let xx = x; xx < x + rw; xx++) L0[I(xx, yy)] = f; out.push({ x, y, w: rw, h: rh, f });
    };
    const xx0 = (x, rw) => x + ri(1, rw - 2);
    split(x0, y0, x1 - x0 + 1, y1 - y0 + 1, 0);
    for (let i = 0; i < w * h; i++) if (L0[i] === -1) { const x = i % w, y = Math.floor(i / w), nb = [[1, 0], [-1, 0], [0, 1], [0, -1]].map(([dx, dy]) => inb(x + dx, y + dy) ? L0[I(x + dx, y + dy)] : wall).find(v => v !== wall && v !== -1); L0[i] = nb || floors[0]; }
    return out;
  };
  // とどかない へやが なくなるまで かべに あなを あける
  const connect = (rs, wall) => {
    const inR = (r, x, y) => x >= r.x && x < r.x + r.w && y >= r.y && y < r.y + r.h;
    for (let t = 0; t < rs.length * 3; t++) {
      const d = dist(...start), un = rs.filter(r => { for (let y = r.y; y < r.y + r.h; y++) for (let x = r.x; x < r.x + r.w; x++) if (d.has(I(x, y))) return false; return true; }); if (!un.length) break;
      const cand = (r, good) => { const c = []; for (let y = r.y - 1; y <= r.y + r.h; y++) for (let x = r.x - 1; x <= r.x + r.w; x++) { if (x < 1 || y < 2 || x > w - 2 || y > h - 2 || L0[I(x, y)] !== wall) continue; if ((x < r.x || x >= r.x + r.w) && (y < r.y || y >= r.y + r.h)) continue; if ([[x + 1, y], [x - 1, y], [x, y + 1], [x, y - 1]].some(([a, b2]) => inb(a, b2) && !inR(r, a, b2) && good(a, b2))) c.push([x, y]); } return c; };
      let r = un.find(q => cand(q, (a, b2) => d.has(I(a, b2))).length), c;
      if (r) c = cand(r, (a, b2) => d.has(I(a, b2))); else { r = un[0]; c = cand(r, (a, b2) => L0[I(a, b2)] !== wall && L0[I(a, b2)] !== 20); }
      if (!c.length) break; const [x, y] = pick(c); L0[I(x, y)] = r.f;
    }
    rs.forEach(r => need.push([r.x + (r.w >> 1), r.y + (r.h >> 1)]));
  };
  // へやに 家具を ならべる (上の かべぞい → すみ)
  const furnish = (r, top, corner) => { for (let xx = r.x; xx < r.x + r.w; xx++) if (R() < 0.45) try1(pick(top), xx, r.y); [[r.x, r.y + r.h - 1], [r.x + r.w - 1, r.y + r.h - 1]].forEach(([x, y]) => { if (R() < 0.6) try1(pick(corner), x, y); }); };
  const windows = (wall, y) => { for (let x = 1; x < w - 1; x++) if (L0[I(x, y)] === wall && x % 3 === 1 && inb(x, y + 1) && L0[I(x, y + 1)] !== wall) L1[I(x, y)] = 40; };
  const OKG = v => v === 1;
  if (type === 'dungeon') {
    const FL = pick([484, 484, 9]), WL = 11; L0.fill(20); m.bgm = 'dungeon'; m.bbg = 'castle'; const rs = [], want = Math.max(4, Math.floor(w * h / 70));
    for (let t = 0; t < 400 && rs.length < want; t++) { const rw = ri(4, Math.min(9, w - 4)), rh = ri(3, Math.min(7, h - 4)), rx = ri(2, w - rw - 2), ry = ri(2, h - rh - 2); if (rs.some(r => rx < r.x + r.w + 2 && rx + rw + 2 > r.x && ry < r.y + r.h + 2 && ry + rh + 2 > r.y)) continue; rs.push({ x: rx, y: ry, w: rw, h: rh, cx: rx + (rw >> 1), cy: ry + (rh >> 1) }); }
    if (!rs.length) rs.push({ x: 2, y: 2, w: Math.max(1, w - 4), h: Math.max(1, h - 4), cx: w >> 1, cy: h >> 1 });
    rs.sort((a, b) => a.cx - b.cx); rs.forEach(r => { for (let y = r.y; y < r.y + r.h; y++) for (let x = r.x; x < r.x + r.w; x++) L0[I(x, y)] = FL; });
    const dig = (a, b) => { let x = a.cx, y = a.cy; const hf = R() < 0.5; const step = (tx, ty) => { while (x !== tx) { x += Math.sign(tx - x); L0[I(x, y)] = FL; } while (y !== ty) { y += Math.sign(ty - y); L0[I(x, y)] = FL; } }; if (hf) { step(b.cx, y); step(x, b.cy); } else { step(x, b.cy); step(b.cx, y); } };
    for (let i = 1; i < rs.length; i++) dig(rs[i - 1], rs[i]); if (rs.length > 3) dig(rs[0], rs[ri(2, rs.length - 1)]);
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) if (L0[I(x, y)] === 20) for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++) if (inb(x + dx, y + dy) && L0[I(x + dx, y + dy)] === FL) L0[I(x, y)] = WL;
    start = [rs[0].cx, rs[0].cy]; const st0 = far(...start); addEv('stairs', st0[0], st0[1], { name: '階段 (行き先を きめてね)' });
    rs.slice(1).filter(r => !(st0[0] >= r.x && st0[0] < r.x + r.w && st0[1] >= r.y && st0[1] < r.y + r.h)).sort(() => R() - 0.5).slice(0, Math.min(3, Math.ceil(rs.length / 2))).forEach(r => { const x = r.x + ri(0, r.w - 1), y = r.y; if (walk(x, y)) addSafe('chest', x, y); });
    // かざり: いちばん 大きい へやは さいだんと じゅうたん、柱・たいまつ・ほね・クモの巣・たる
    const big = rs.slice(1).sort((a, b) => b.w * b.h - a.w * a.h)[0], OKF = v => v === FL || v === 482;
    if (big && big.w >= 5 && big.h >= 5) { for (let y = big.y + 2; y < big.y + big.h; y++) { L0[I(big.cx - 1, y)] = 482; L0[I(big.cx, y)] = 482; } tryPut('altar', big.cx - 1, big.y, OKF); }
    rs.forEach(r => {
      [[r.x, r.y], [r.x + r.w - 1, r.y]].forEach(([x, y]) => { if (inb(x, y - 1) && L0[I(x, y - 1)] === WL && R() < 0.7) try1(141, x, y); });
      if (r.w >= 7 && r.h >= 5) { tryPut('pillar', r.x + 1, r.y + 1, OKF); tryPut('pillar', r.x + r.w - 2, r.y + 1, OKF); }
      [[r.x, r.y + r.h - 1], [r.x + r.w - 1, r.y + r.h - 1]].forEach(([x, y]) => { const q = R(); if (q < 0.25) try1(150, x, y); else if (q < 0.45) try1(pick([133, 140]), x, y); });
    });
    for (let i = 0; i < w * h; i++) if (L0[i] === FL && !L1[i] && R() < 0.03) try1(pick([149, 149, 147, 145]), i % w, Math.floor(i / w));
    const mc = rs.filter(r => r !== big && r !== rs[0])[0]; if (mc) try1(152, mc.cx, mc.cy);
  } else if (type === 'cave') {
    m.bgm = 'dungeon'; m.bbg = 'cave'; let g;
    for (let tr = 0; tr < 6; tr++) {
      g = Array.from({ length: w * h }, (_, i) => { const x = i % w, y = Math.floor(i / w); return x < 1 || y < 1 || x >= w - 1 || y >= h - 1 || R() < 0.45 ? 1 : 0; });
      for (let it = 0; it < 5; it++) g = g.map((v, i) => { const x = i % w, y = Math.floor(i / w); if (x < 1 || y < 1 || x >= w - 1 || y >= h - 1) return 1; let n = 0; for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++) if (dx || dy) n += g[I(x + dx, y + dy)]; return n >= 5 ? 1 : n <= 3 ? 0 : v; });
      const seen = new Int32Array(w * h).fill(-1); let best = -1, bs = 0, id = 0;
      for (let i = 0; i < w * h; i++) if (!g[i] && seen[i] < 0) { const q = [i]; seen[i] = id; for (let k = 0; k < q.length; k++) { const x = q[k] % w, y = Math.floor(q[k] / w); for (const [dx, dy] of D4) { const j = I(x + dx, y + dy); if (inb(x + dx, y + dy) && !g[j] && seen[j] < 0) { seen[j] = id; q.push(j); } } } if (q.length > bs) { bs = q.length; best = id; } id++; }
      g = g.map((v, i) => (v || seen[i] !== best ? 1 : 0)); if (bs > w * h * 0.3) break;
    }
    g.forEach((v, i) => (L0[i] = v ? 18 : 17));
    const fl = []; for (let i = 0; i < w * h; i++) if (!g[i]) fl.push(i); if (!fl.length) { fl.push(I(w >> 1, h >> 1)); L0[fl[0]] = 17; g[fl[0]] = 0; } fl.sort((a, b) => (a % w) - (b % w)); start = [fl[0] % w, Math.floor(fl[0] / w)];
    for (let i = 0; i < w * h; i++) if (!g[i] && R() < 0.03) L1[i] = 31;
    const st0 = far(...start); addEv('stairs', st0[0], st0[1], { name: '出口 (行き先を きめてね)' });
    const dead = fl.filter(i => { const x = i % w, y = Math.floor(i / w); return D4.filter(([dx, dy]) => inb(x + dx, y + dy) && g[I(x + dx, y + dy)]).length === 3 && Math.abs(x - start[0]) + Math.abs(y - start[1]) > 6; }).sort(() => R() - 0.5).slice(0, 3);
    dead.forEach(i => { if (walk(i % w, Math.floor(i / w))) addSafe('chest', i % w, Math.floor(i / w)); });
    if (m.events.length < 2) { const d = dist(...start), c = []; d.forEach((v, k) => { if (v > 10) c.push(k); }); for (let t = 0; t < 10 && c.length; t++) { const k = pick(c); if (walk(k % w, Math.floor(k / w)) && addSafe('chest', k % w, Math.floor(k / w))) break; } }
    // かざり: かべぞいに 水晶・岩・つらら石、ゆかに ほね
    fl.forEach(i => { const x = i % w, y = Math.floor(i / w); if (L1[i]) return; const nw = D4.some(([dx, dy]) => inb(x + dx, y + dy) && g[I(x + dx, y + dy)]); const q = R(); if (nw && q < 0.06) try1(pick([180, 181, 182, 183, 183]), x, y); else if (q < 0.012) try1(149, x, y); });
  } else if (type === 'field' || type === 'snow' || type === 'beach') {
    const sn = type === 'snow', bc = type === 'beach', base = sn ? 16 : bc ? 470 : 1; L0.fill(base); m.bgm = bc ? 'sea' : 'field'; m.bbg = sn ? 'night' : bc ? 'sea' : 'field';
    const nf = noise(5), nw = noise(7), cs = noise(6), coast = x => Math.floor(h * 0.55 + (cs(x, 0) - 0.5) * h * 0.35);
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
      const e = Math.min(x, y, w - 1 - x, h - 1 - y), i = I(x, y);
      if (bc) { const c = coast(x); if (y >= c + 7) L0[i] = 6; else if (y >= c + 3) L0[i] = 5; else if (y >= c) L0[i] = 473; else if (e < 2 || nf(x, y) > 0.7) L0[i] = 7; else if (nw(x, y) > 0.8) L0[i] = 471; continue; }
      if (e < 1 || nf(x, y) > 0.66 - (e < 3 ? 0.12 : 0)) L0[i] = 7; else if (nw(x, y) > 0.72) L0[i] = 5; else if (nw(x, y) > 0.66) L0[i] = sn ? 16 : 4; else if (!sn && R() < 0.05) L0[i] = 2;
    }
    const top = bc ? 2 : 2, bot = x => bc ? Math.max(3, coast(x) - 2) : h - 3;
    let y = ri(top, bot(0)); const path = []; for (let x = 0; x < w; x++) { y = Math.min(y, bot(x)); path.push([x, y]); if (x > 1 && x < w - 2 && R() < 0.35) { const ny = Math.max(top, Math.min(bot(x), y + (R() < 0.5 ? -1 : 1))); path.push([x, ny]); y = ny; } }
    const PT = bc ? 472 : 3;
    path.forEach(([x, y]) => { const i = I(x, y); L0[i] = L0[i] === 5 ? 15 : PT; L1[i] = 0; });
    for (let i = 0; i < w * h; i++) if ((L0[i] === base || L0[i] === 2) && !L1[i]) { const r = R(); if (r < 0.04) L1[i] = 31; else if (r < 0.06 && !sn) L1[i] = 30; else if (r < 0.075) L1[i] = 42; }
    path.forEach(([x, y]) => (L1[I(x, y)] = 0)); start = [1, path[0][1]]; L0[I(0, path[0][1])] = PT;
    const ex = path[path.length - 1]; addEv('door', ex[0], ex[1], { name: '出口 (行き先を きめてね)' });
    if (bc) {   // さんばし と その先の 宝箱
      const px = ri(Math.floor(w * 0.3), Math.floor(w * 0.7)), c = coast(px); for (let yy = c; yy < Math.min(h - 1, c + 6); yy++) L0[I(px, yy)] = 15;
      const ey = Math.min(h - 2, c + 5); if (inb(px, ey)) addSafe('chest', px, ey);
      for (let x = 1; x < w - 1; x++) { const c2 = coast(x); for (let yy = c2; yy < c2 + 3; yy++) if (inb(x, yy) && L0[I(x, yy)] === 473 && R() < 0.05) try1(pick([182, 182, 133, 134]), x, yy); }
    } else { const d = dist(...start), cand = []; d.forEach((v, k) => { if (v > 8 && L0[k] !== PT && L0[k] !== 15) cand.push(k); }); if (cand.length) { const k = pick(cand); addSafe('chest', k % w, Math.floor(k / w)); } }
    // かざり: 森を 大きな 木に、水べに 岩、道ばたに 花だん、入口に みちしるべ
    bigTrees(sn ? ['tree_pine'] : ['tree_oak', 'tree_oak', 'tree_apple', 'tree_pine', 'tree_sakura'], base, 0.8);
    for (let i = 0; i < w * h; i++) { const x = i % w, y = Math.floor(i / w); if (L0[i] !== base || L1[i]) continue; if (D4.some(([dx, dy]) => inb(x + dx, y + dy) && L0[I(x + dx, y + dy)] === 5) && R() < 0.12) try1(182, x, y); }
    if (!sn) path.forEach(([x, y]) => { if (R() < 0.05) tryPut(pick(['fbox_red', 'fbox_sun']), x, y - 2, v => v === base); });
    try1(135, start[0] + 1, start[1] - 1);
  } else if (type === 'town') {
    L0.fill(1); m.bgm = 'town'; m.bbg = 'field';
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) if (Math.min(x, y, w - 1 - x, h - 1 - y) < 2) L0[I(x, y)] = 7;
    const ry = h >> 1, rx = w >> 1, ST = 484, PZ = 475, road = v => v === 3 || v === ST || v === PZ;
    for (let x = 2; x < w - 2; x++) L0[I(x, ry)] = ST; for (let y = 2; y < h; y++) { L0[I(rx, y)] = ST; L0[I(rx + 1, y)] = ST; }
    for (let y = ry - 3; y <= ry + 3; y++) for (let x = rx - 3; x <= rx + 4; x++) if (inb(x, y) && Math.min(x, y, w - 1 - x, h - 1 - y) >= 2) L0[I(x, y)] = PZ;
    start = [rx, h - 2];
    const houses = [], K = ['h_shop', 'h_inn', ...['h_red', 'h_green', 'h_bake', 'h_tavern', 'h_smith', 'h_church', 'h_red', 'h_green', 'h_bake', 'h_red'].sort(() => R() - 0.5)], want = Math.max(3, Math.floor(w * h / 70));
    for (const k of K) { if (houses.length >= want) break; for (let t = 0; t < 120; t++) { const x = ri(2, w - 6), y = ri(2, h - 7); if (!fits(k, x, y, OKG, 1) || !OKG(L0[I(x + 1, y + 5)])) continue; const g = GR(k); g.forEach((r, gy) => r.forEach((id, gx) => { if (id) L1[I(x + gx, y + gy)] = id; })); houses.push({ k, x, y, dx: x + 1, dy: y + 3 }); break; } }
    const toRoad = (sx, sy) => { if (!inb(sx, sy)) return; const prev = new Map([[I(sx, sy), -1]]), q = [I(sx, sy)]; let end = -1; for (let k = 0; k < q.length; k++) { const c = q[k], x = c % w, y = Math.floor(c / w); if (road(L0[c])) { end = c; break; } for (const [dx, dy] of D4) { const nx = x + dx, ny = y + dy, j = I(nx, ny); if (inb(nx, ny) && !prev.has(j) && (L0[j] === 1 || road(L0[j])) && !L1[j]) { prev.set(j, c); q.push(j); } } } for (let c = end; c >= 0; c = prev.get(c)) { if (!road(L0[c])) L0[c] = 3; if (prev.get(c) === -1) break; } };
    houses.forEach(hs => { addEv('door', hs.dx, hs.dy, { name: (TGRP[hs.k] ? TGRP[hs.k].n : 'いえ') + 'の 入口 (行き先を きめてね)' }); toRoad(hs.dx, hs.dy + 1); });
    houses.forEach(hs => { if (hs.k === 'h_shop' && walk(hs.dx + 2, hs.dy + 1)) addSafe('shop', hs.dx + 2, hs.dy + 1); if (hs.k === 'h_inn' && walk(hs.dx + 2, hs.dy + 1)) addSafe('inn', hs.dx + 2, hs.dy + 1); });
    const npcs = []; for (let t = 0; t < 60 && npcs.length < 3; t++) { const x = ri(2, w - 3), y = ry; if (walk(x, y) && Math.abs(x - rx) > 3) { const e = addSafe('npc', x, y); if (e) npcs.push(e); } }
    if (walk(rx - 1, h - 3)) addEv('sign', rx - 1, h - 3, { pages: [pg({ spr: 'o:sign', cmds: [{ c: 'msg', name: '', text: 'ようこそ！' }] })] });
    // かざり: 広場に ふんすい・ベンチ・像、道ぞいに がいとう、家の まわりに 花だん・たる・ポスト、木
    tryPut('fountain', rx, ry - 2, v => v === PZ); [[rx - 3, ry - 3], [rx + 3, ry - 3], [rx - 3, ry + 3], [rx + 3, ry + 3]].forEach(([x, y]) => tryPut('bench', x, y, v => v === PZ));
    tryPut('statue2', rx + 4, ry - 3, v => v === PZ) || tryPut('h_well', rx + 3, ry + 1, v => v === PZ);
    for (let x = 3; x < w - 3; x += 4) { tryPut('lamp', x, ry - 2, OKG); }
    for (let y = 3; y < h - 3; y += 4) tryPut('lamp', rx - 1, y - 1, OKG);
    houses.forEach(hs => { tryPut(pick(['fbox_red', 'fbox_sun', 'hedge']), hs.x - 2, hs.y + 3, OKG); if (R() < 0.6) try1(pick([412, 413, 136]), hs.x + 4, hs.y + 3); });
    for (let t = 0; t < 40; t++) tryPut(pick(['h_stall_r', 'h_stall_b', 'h_cart']), ri(rx - 8, rx + 6), ri(ry - 6, ry + 4), OKG, 1);
    for (let t = 0; t < 30; t++) tryPut(pick(['tree_oak', 'tree_apple', 'tree_sakura']), ri(2, w - 4), ri(2, h - 4), OKG, 1);
    bigTrees(['tree_oak', 'tree_oak', 'tree_pine', 'tree_apple'], 1, 0.9);
    for (let i = 0; i < w * h; i++) if (L0[i] === 1 && !L1[i]) { const r = R(); if (r < 0.03) L1[i] = 30; else if (r < 0.04) try1(404, i % w, Math.floor(i / w)); }
  } else if (type === 'city') {
    m.bgm = 'town'; m.bbg = 'field'; L0.fill(474); const RS = 12, rd = v => ((v - 1) % RS + RS) % RS < 2, SW = 475;
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) if (!rd(x) && !rd(y)) L0[I(x, y)] = SW;
    const blocks = []; for (let by = 3; by < h; by += RS) for (let bx = 3; bx < w; bx += RS) { const x1 = Math.min(w - 1, bx + RS - 3), y1 = Math.min(h - 1, by + RS - 3); if (x1 - bx >= 4 && y1 - by >= 4) blocks.push({ x: bx + 1, y: by + 1, w: x1 - bx - 1, h: y1 - by - 1 }); }
    start = [1, Math.min(h - 1, 1 + RS * Math.max(0, Math.floor((h - 2) / RS / 2)))]; if (!rd(start[1])) start[1] = 1;
    const parks = new Set(blocks.filter(() => R() < 0.3).map(b => b));
    blocks.forEach((b, n) => {
      if (parks.has(b) && n) { for (let y = b.y; y < b.y + b.h; y++) for (let x = b.x; x < b.x + b.w; x++) L0[I(x, y)] = 470; return; }
      const wl = pick([476, 476, 12, 11]); for (let y = b.y; y < b.y + b.h; y++) for (let x = b.x; x < b.x + b.w; x++) L0[I(x, y)] = wl;
      const rf = pick([13, 14]); for (let x = b.x; x < b.x + b.w; x++) L0[I(x, b.y)] = rf;
      for (let y = b.y + 1; y < b.y + b.h - 1; y++) for (let x = b.x; x < b.x + b.w; x++) if ((x - b.x) % 2 === 1 && (y - b.y) % 2 === 1) L1[I(x, y)] = 40;
      const dx = b.x + (b.w >> 1), dy = b.y + b.h - 1; L1[I(dx, dy)] = 0; addEv('door', dx, dy, { name: 'ビルの 入口 (行き先を きめてね)' }); b.door = [dx, dy];
    });
    const bl = blocks.filter(b => b.door); if (bl[0] && walk(bl[0].door[0] + 1, bl[0].door[1] + 1)) addSafe('shop', bl[0].door[0] + 1, bl[0].door[1] + 1); if (bl[1] && walk(bl[1].door[0] + 1, bl[1].door[1] + 1)) addSafe('inn', bl[1].door[0] + 1, bl[1].door[1] + 1);
    for (let t = 0, n = 0; t < 80 && n < 4; t++) { const x = ri(1, w - 2), y = ri(1, h - 2); if (L0[I(x, y)] === SW && walk(x, y) && addSafe('npc', x, y)) n++; }
    // かざり: 公園に 木・ふんすい・ベンチ、歩道に がいとう・ポスト
    blocks.filter(b => parks.has(b) && !b.door).forEach(b => { tryPut('fountain', b.x + (b.w >> 1) - 1, b.y + (b.h >> 1) - 1, v => v === 470); for (let t = 0; t < 12; t++) tryPut(pick(['tree_oak', 'tree_sakura', 'tree_apple']), ri(b.x, b.x + b.w - 2), ri(b.y, b.y + b.h - 2), v => v === 470, 0); for (let t = 0; t < 6; t++) tryPut('bench', ri(b.x, b.x + b.w - 2), ri(b.y, b.y + b.h - 1), v => v === 470); });
    for (let i = 0; i < w * h; i++) { const x = i % w, y = Math.floor(i / w); if (L0[i] !== SW || L1[i]) continue; if (x % 5 === 0 && y % 6 === 2) tryPut('lamp', x, y, v => v === SW); else if (R() < 0.01) try1(136, x, y); }
  } else if (['house', 'shopin', 'innin', 'school', 'castle'].includes(type)) {
    const WL = type === 'castle' ? 477 : 476; L0.fill(WL); m.bgm = type === 'castle' ? 'castle' : type === 'shopin' ? 'shop' : type === 'school' ? 'town' : 'village'; m.bbg = type === 'castle' ? 'castle' : 'field';
    const ex = w >> 1; L0[I(ex, h - 1)] = type === 'castle' ? 482 : 478;
    let hall = null;
    if (type === 'castle') {   // まんなかに 玉座の 間、左右に へや
      const cw = Math.max(6, Math.min(w - 4, Math.floor(w * 0.45))) & ~1, x0 = (w - cw) >> 1, cx = x0 + (cw >> 1) - 1; hall = { x: x0, y: 2, w: cw, h: h - 3 };
      for (let y = 2; y < h - 1; y++) for (let x = x0; x < x0 + cw; x++) L0[I(x, y)] = 481;
      for (let y = 4; y < h; y++) { L0[I(cx, y)] = 482; L0[I(cx + 1, y)] = 482; } L0[I(ex, h - 1)] = 482;
      const side = [];
      if (x0 - 2 >= 4) side.push(...rooms(WL, [478, 479, 480, 483], 1, 2, x0 - 2, h - 2)); if (w - 2 - (x0 + cw + 1) >= 3) side.push(...rooms(WL, [478, 479, 480, 483], x0 + cw + 1, 2, w - 2, h - 2));
      start = [ex, h - 2]; connect(side, WL);
      addEv('door', ex, h - 1, { name: '出口 (行き先を きめてね)' });
      if (walk(cx, 5)) addSafe('npc', cx, 5, { name: '王さま' }); if (side.length) { const r = pick(side); if (walk(r.x + r.w - 1, r.y)) addSafe('chest', r.x + r.w - 1, r.y); }
      const OKH = v => v === 481 || v === 482; tryPut('altar', cx, 2, OKH); tryPut('gargoyle', cx - 3, 2, OKH); tryPut('gargoyle', cx + 3, 2, OKH);
      for (let y = 6; y + 1 < h - 2; y += 3) { tryPut('pillar', cx - 2, y, OKH); tryPut('pillar', cx + 3, y, OKH); }
      try1(141, x0, 2); try1(141, x0 + cw - 1, 2);
      side.forEach(r => furnish(r, [35, 35, 36, 34, 32], [33, 32, 412, 413]));
    } else if (type === 'school') {   // まんなかに ろうか、上と下に 教室 (1つは 図書室)
      const HW = 480, hy = Math.max(4, Math.min(h - 6, h >> 1)), all = [];
      for (let y = hy; y <= hy + 1; y++) for (let x = 1; x < w - 1; x++) L0[I(x, y)] = HW;
      const band = (x0, x1, y0, y1, dy) => { if (y1 - y0 < 1) return; let x = x0; while (x <= x1) { let xe = Math.min(x1, x + ri(6, 9) - 1); if (x1 - xe < 4) xe = x1; if (xe - x >= 2) { const f = pick([478, 478, 479]); for (let y = y0; y <= y1; y++) for (let xx = x; xx <= xe; xx++) L0[I(xx, y)] = f; L0[I(x + ((xe - x) >> 1), dy)] = f; all.push({ x, y: y0, w: xe - x + 1, h: y1 - y0 + 1, f }); } x = xe + 2; } };
      band(1, w - 2, 2, hy - 2, hy - 1); band(1, ex - 2, hy + 3, h - 2, hy + 2); band(ex + 2, w - 2, hy + 3, h - 2, hy + 2);
      for (let y = hy + 2; y < h; y++) L0[I(ex, y)] = HW;
      start = [ex, h - 2]; addEv('door', ex, h - 1, { name: '出口 (行き先を きめてね)' }); connect(all, WL);
      const lib = all.length > 2 ? pick(all) : null; let tc = 0;
      all.forEach(r => {
        if (r === lib) { for (let y = r.y; y < r.y + r.h - 1; y += 2) for (let x = r.x; x < r.x + r.w; x++) if (x !== r.x + (r.w >> 1)) try1(35, x, y); return; }
        const cx = r.x + (r.w >> 1); try1(34, cx, r.y); if (tc < 2 && walk(cx, r.y + 1) && addSafe('npc', cx, r.y + 1, { name: '先生' })) tc++;
        for (let y = r.y + 2; y < r.y + r.h - 1; y += 2) for (let x = r.x + 1; x < r.x + r.w - 1; x += 2) try1(34, x, y);
        try1(35, r.x, r.y); try1(35, r.x + r.w - 1, r.y);
      });
      for (let t = 0, n = 0; t < 40 && n < 3; t++) { const r = pick(all.length ? all : [{ x: ex, y: hy, w: 1, h: 1 }]), x = ri(r.x, r.x + r.w - 1), y = ri(r.y, r.y + r.h - 1); if (walk(x, y) && addSafe('npc', x, y, { name: 'せいと' })) n++; }
      if (lib) for (let t = 0; t < 20; t++) { const x = ri(lib.x, lib.x + lib.w - 1), y = ri(lib.y, lib.y + lib.h - 1); if (walk(x, y) && addSafe('chest', x, y)) break; }
      for (let x = 2; x < w - 2; x += 5) try1(pick([404, 33]), x, hy);
    } else {
      const rs = rooms(WL, type === 'shopin' ? [478, 479] : type === 'innin' ? [479, 483, 479] : [478, 478, 479, 483, 480], 1, 2, w - 2, h - 2);
      start = [ex, h - 2]; if (!walk(ex, h - 2)) { L0[I(ex, h - 2)] = 478; } addEv('door', ex, h - 1, { name: '出口 (行き先を きめてね)' });
      connect(rs, WL);
      if (type === 'innin') {   // いちばん 大きい へやが ロビー (うけつけ)、ほかは ベッドの ある 客室
        const r = rs.slice().sort((a, b) => b.w * b.h - a.w * a.h)[0], cy = r.y + Math.min(2, r.h - 2);
        for (let y = r.y; y < r.y + r.h; y++) for (let x = r.x; x < r.x + r.w; x++) L0[I(x, y)] = 478; r.f = 478;
        if (r.h >= 4) { const cw = Math.min(r.w - 2, 5); for (let x = r.x; x < r.x + cw; x++) L1[I(x, cy)] = 34; const sx = r.x + (cw >> 1); if (walk(sx, cy + 1)) addSafe('inn', sx, cy + 1, { name: '宿屋の人' }); for (let x = r.x; x < r.x + cw; x++) if (R() < 0.6) try1(pick([35, 32, 33]), x, r.y); if (!reachOk()) for (let x = r.x; x < r.x + r.w; x++) if (L1[I(x, cy)] === 34) { L1[I(x, cy)] = 0; break; } }
        for (let t = 0; t < 10; t++) { const x = ri(r.x, r.x + r.w - 1), y = ri(r.y + 3, r.y + r.h - 1); if (walk(x, y) && !(x === start[0] && y === start[1]) && addSafe('npc', x, y, { name: 'たびびと' })) break; }
        try1(404, r.x + r.w - 1, r.y + r.h - 1);
        rs.filter(q => q !== r).forEach(q => { for (let x = q.x; x < q.x + q.w; x += 2) try1(36, x, q.y); furnish(q, [33, 34], [32, 33, 404]); });
      } else if (type === 'shopin') {   // いちばん 大きい へやに カウンターと 店の人
        const r = rs.slice().sort((a, b) => b.w * b.h - a.w * a.h)[0], cy = r.y + Math.min(2, r.h - 2);
        if (r.h >= 4) { for (let x = r.x; x < r.x + r.w; x++) if (x !== r.x + r.w - 1) L1[I(x, cy)] = 34; const sx = r.x + (r.w >> 1); if (walk(sx, cy + 1)) addSafe('shop', sx, cy + 1, { name: 'お店の人' }); for (let x = r.x; x < r.x + r.w; x++) if (R() < 0.6) try1(pick([35, 35, 32, 33]), x, r.y); if (!reachOk()) for (let x = r.x; x < r.x + r.w; x++) if (L1[I(x, cy)] === 34) { L1[I(x, cy)] = 0; break; } }
        rs.filter(q => q !== r).forEach(q => furnish(q, [32, 33, 412, 413, 35], [32, 33]));
      } else {
        rs.forEach((r, n) => furnish(r, r.f === 480 ? [34, 33, 32] : r.f === 483 ? [36, 35, 33] : [36, 35, 34, 33], [32, 33, 404]));
        if (rs.length > 1) { const r = rs[rs.length - 1]; for (let t = 0; t < 20; t++) { const x = ri(r.x, r.x + r.w - 1), y = ri(r.y, r.y + r.h - 1); if (walk(x, y) && addSafe('chest', x, y)) break; } }
        const r0 = rs[0]; if (r0) for (let t = 0; t < 10; t++) { const x = ri(r0.x, r0.x + r0.w - 1), y = ri(r0.y, r0.y + r0.h - 1); if (walk(x, y) && !(x === start[0] && y === start[1]) && addSafe('npc', x, y)) break; }
      }
    }
    // かべの 見た目: へやの 上がわ (下に ゆかが ある かべ) だけ かべの 面を 見せ、ほかは 黒い かべの 上に する
    const FACE = type === 'castle' ? 11 : 12;
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) if (L0[I(x, y)] === WL) { const b = y + 1 < h ? L0[I(x, y + 1)] : WL; L0[I(x, y)] = b !== WL && b !== FACE && b !== 20 && TILES[b] && TILES[b].p ? FACE : 20; }
    for (let x = 1; x < w - 1; x++) if (L0[I(x, 1)] === FACE && x % 3 === 1 && !L1[I(x, 1)]) L1[I(x, 1)] = 40;
    for (let y = 2; y < h; y++) for (let x = 1; x < w - 1; x++) if (L0[I(x, y)] === FACE && L0[I(x - 1, y)] === FACE && L0[I(x + 1, y)] === FACE && x % 4 === 2 && !L1[I(x, y)] && R() < 0.5) L1[I(x, y)] = 40;
  }
  // さいごに: スタートから とどかない イベントは けす
  { const d = dist(...start), ok = e => [[0, 0], ...D4].some(([dx, dy]) => d.has(I(e.x + dx, e.y + dy))); m.events = m.events.filter(ok); }
  m.genStart = start; return m;
};

// ゲームの 健康診断: 作品 ぜんぶを しらべて、こまりそうな ところを リストに する (タップで その場所へ)
const healthCheck = P => {
  const out = [], add = (lv, cat, t, go) => out.push({ lv, cat, t, go });
  const M = new Map(P.maps.map(m => [m.id, m])), passAt = (m, x, y) => { if (x < 0 || y < 0 || x >= m.w || y >= m.h) return false; const a = TILES[m.L0[y * m.w + x]], b = m.L1[y * m.w + x]; return !!(a && a.p) && !(b && TILES[b] && !TILES[b].p); };
  const where = x => x.ce ? `⚙️ コモン「${x.ce.name || ''}」` : `${x.m.name} ${x.ev.mev ? '🎬' : `(${x.ev.x}, ${x.ev.y})`} ${x.ev.name || 'イベント'}`;
  const swSet = new Map(), swUse = new Map(), vSet = new Map(), vUse = new Map(), push = (mp, k, x) => { if (!mp.has(k)) mp.set(k, []); mp.get(k).push(x); };
  const IDS = { item: new Set(P.items.map(i => i.id)), en: new Set(P.enemies.map(e => e.id)), ac: new Set(P.actors.map(a => a.id)), ce: new Set((P.commons || []).map(c => c.id)) };
  eachField(P, x => { const v = x.o[x.k], c = x.c || {};
    if (x.t === 'pos' && c.c === 'move') { const m = M.get(c.map); if (!m) add('err', '🚪 場所移動', `行き先の マップが ありません — ${where(x)}`, x); else if (c.x < 0 || c.y < 0 || c.x >= m.w || c.y >= m.h) add('err', '🚪 場所移動', `行き先が マップの そとです (${m.name} ${c.x}, ${c.y}) — ${where(x)}`, x); else if (!passAt(m, c.x, c.y) && !(m.events || []).some(e => e.x === c.x && e.y === c.y)) add('warn', '🚪 場所移動', `行き先が 通れない マスです (${m.name} ${c.x}, ${c.y}) — ${where(x)}`, x); }
    if (x.t === 'sw' && +v) { if (!x.cond && c.c === 'sw') push(swSet, +v, x); else push(swUse, +v, x); }
    if (x.t === 'var' && +v) { if (!x.cond && c.c === 'var' && x.k === 'n') push(vSet, +v, x); else push(vUse, +v, x); }
    if ((x.t === 'item' || x.t === 'itemn') && v && !IDS.item.has(v)) add('err', '🎁 アイテム', `けされた アイテムを つかっています — ${where(x)}`, x);
    if (x.t === 'enemies' && Array.isArray(v) && v.some(id => !IDS.en.has(id))) add('err', '👾 敵', `けされた 敵が でてきます — ${where(x)}`, x);
    if (x.t === 'enemies' && Array.isArray(v) && c.c === 'battle' && !v.length) add('warn', '⚔️ 戦闘', `でてくる 敵が えらばれて いません — ${where(x)}`, x);
    if (x.t === 'actor' && v && !IDS.ac.has(v)) add('err', '👤 仲間', `けされた 仲間を つかっています — ${where(x)}`, x);
    if (c.c === 'common' && x.k === 'id' && (!v || !IDS.ce.has(v))) add('err', '⚙️ コモン', `よびだす コモンイベントが ありません — ${where(x)}`, x);
    if (c.c === 'msg' && x.k === 'text' && !String(v || '').trim()) add('warn', '💬 会話', `せりふが からっぽです — ${where(x)}`, x);
    if (x.t === 'pic' && v && !(P.images || {})[v]) add('err', '🖼 画像', `けされた 画像を つかっています — ${where(x)}`, x);
  });
  swUse.forEach((L, n) => { if (!swSet.has(n)) add('warn', '🔘 スイッチ', `「${swName(P, n)}」は どこでも ONに ならないので、この 条件は ずっと みたされません (${L.length}か所)`, L[0]); });
  swSet.forEach((L, n) => { if (!swUse.has(n)) add('tip', '🔘 スイッチ', `「${swName(P, n)}」は ONに するだけで、どこにも つかわれて いません`, L[0]); });
  vUse.forEach((L, n) => { if (!vSet.has(n)) add('tip', '🔢 変数', `「${varName(P, n)}」は どこでも かわりません (${L.length}か所で つかっています)`, L[0]); });
  vSet.forEach((L, n) => { if (!vUse.has(n)) add('tip', '🔢 変数', `「${varName(P, n)}」は かえるだけで、どこにも つかわれて いません`, L[0]); });
  // はじまり
  const sm = M.get(P.start.map); if (!sm) add('err', '🏁 はじまり', 'スタートの マップが ありません', { set: 1 }); else if (!passAt(sm, P.start.x, P.start.y)) add('warn', '🏁 はじまり', `スタート地点が 通れない マスです (${sm.name} ${P.start.x}, ${P.start.y})`, { set: 1 });
  if (!P.party.length) add('err', '🏁 はじまり', 'さいしょの 仲間が いません', { data: 'actors' });
  // 行けない マップ
  if (sm && P.maps.length > 1) { const links = mapLinks(P), adj = P.maps.map(() => new Set()); links.forEach(([a, b]) => adj[a].add(b)); const s0 = P.maps.indexOf(sm), seen = new Set([s0]), q = [s0]; while (q.length) { const a = q.shift(); adj[a].forEach(b => { if (!seen.has(b)) { seen.add(b); q.push(b); } }); }
    P.maps.forEach((m, i) => { if (!seen.has(i)) add('warn', '🗺 マップ', `「${m.name}」へは どこからも 場所移動で 行けません`, { map: m }); }); }
  // イベント
  P.maps.forEach(m => (m.events || []).forEach(ev => { const p0 = (ev.pages || [])[0]; if (!p0) return; if ((ev.pages || []).every(pg => !(pg.cmds || []).length) && (ev.pages || []).some(pg => (pg.trig || 'talk') === 'talk' && pg.spr && pg.spr !== 'none')) add('tip', '🧑 イベント', `話しかけても なにも おきません — ${m.name} (${ev.x}, ${ev.y}) ${ev.name || ''}`, { m, ev, pi: 0 }); if (ev.x >= m.w || ev.y >= m.h) add('err', '🧑 イベント', `マップの そとに います — ${m.name} ${ev.name || ''}`, { m, ev, pi: 0 }); }));
  // 手に はいらない もの・でてこない 敵 (イベント・マップ・敵の おとしもの・合成 などを ぜんぶ さがす)
  const J = JSON.stringify([P.maps, P.commons || [], P.enemies, P.recipes || [], P.actors, P.classes || [], P.btParty ? [] : []]);
  const lst = a => a.slice(0, 6).map(x => `「${x.name}」`).join('') + (a.length > 6 ? ` ほか${a.length - 6}こ` : '');
  const noGet = P.items.filter(it => (isEquip(P, it) || it.kind === 'key') && !J.includes(`"${it.id}"`)); if (noGet.length) add('tip', '🎁 アイテム', `手に はいらない そうび・だいじな もの ${noGet.length}こ: ${lst(noGet)} (お店・宝箱・おとしもの などに ない)`, { data: 'items', o: noGet[0] });
  const J2 = JSON.stringify([P.maps, P.commons || []]);
  const noEn = P.enemies.filter(e => !J2.includes(`"${e.id}"`)); if (noEn.length) add('tip', '👾 敵', `どこにも でてこない 敵 ${noEn.length}たい: ${lst(noEn)}`, { data: 'enemies', o: noEn[0] });
  P.maps.forEach(m => { const en = m.enc || {}; if (en.rate > 0 && !(en.groups || []).some(g => (g.en || []).length) && !(en.list || []).length) add('warn', '👾 エンカウント', `「${m.name}」は 敵が でる せってい ですが、でてくる 敵が いません`, { map: m }); });
  return out;
};
const checkSheet = P => {
  const body = h('<div class="findv"></div>'), s = sheet({ title: '🩺 ゲームの 健康診断', body, full: true }); let only = '';
  const render = () => { const L = healthCheck(P), n = k => L.filter(x => x.lv === k).length, LV = { err: ['❌', 'こまる'], warn: ['⚠️', 'たぶん まちがい'], tip: ['💡', 'ヒント'] };
    const show = L.filter(x => !only || x.lv === only).sort((a, b) => ['err', 'warn', 'tip'].indexOf(a.lv) - ['err', 'warn', 'tip'].indexOf(b.lv));
    body.innerHTML = `<p class="note">作品 ぜんぶを しらべました。${!n('err') && !n('warn') ? '<b>大きな もんだいは ありません 🎉</b>' : ''}</p>
      <div class="seg"><button data-l="" class="${!only ? 'on' : ''}">ぜんぶ ${L.length}</button>${Object.entries(LV).map(([k, [i, t]]) => `<button data-l="${k}" class="${only === k ? 'on' : ''}">${i} ${t} ${n(k)}</button>`).join('')}</div>
      <div class="flist">${show.map((x, i) => `<button class="frow hc-${x.lv}" data-i="${i}"><small>${LV[x.lv][0]} ${esc(x.cat)}</small><span>${esc(x.t)}</span></button>`).join('') || '<p class="note">なにも ありません</p>'}</div>
      <button class="btn sm" data-re>🔄 もういちど しらべる</button>`;
    body.querySelectorAll('[data-l]').forEach(b => b.onclick = () => { only = b.dataset.l; render(); }); $('[data-re]', body).onclick = render;
    body.querySelectorAll('[data-i]').forEach(b => b.onclick = () => { const g = show[+b.dataset.i].go || {};
      if (g.ce) return toast('コモンイベントは データの タブで ひらいてね');
      if (g.ev) { s.close(); Editor.m = g.m; Editor.maps(); Editor.fit(true); if (g.ev.mev) mapEvSheet(P, g.m); else Editor.eventAt({ x: g.ev.x, y: g.ev.y }); return; }
      if (g.map) { s.close(); Editor.m = g.map; Editor.maps(); Editor.fit(true); return; }
      if (g.data && g.o) { Editor.editData(g.data, g.o); return; }
      if (g.data) { s.close(); Editor.setTab('Data'); return; }
      if (g.set) { s.close(); Editor.setTab('Set'); } }); };
  render();
};

// はじめてガイド: 画面の 案内 (スポットライト) と、はじめての ゲームづくり チェックリスト
const Guide = {
  K: 'rpg-atelier-guide',
  st() { try { return JSON.parse(localStorage.getItem(Guide.K) || '{}'); } catch { return {}; } },
  put(o) { localStorage.setItem(Guide.K, JSON.stringify({ ...Guide.st(), ...o })); },
  mark(k) { const s = Guide.st(), d = s.done || {}; if (d[k]) return; d[k] = Date.now(); Guide.put({ done: d }); const t = Guide.TASKS.find(x => x.k === k); if (t && Guide.st().tour) toast(`✅ できた！「${t.n}」 (${Object.keys(d).filter(x => Guide.TASKS.some(y => y.k === x)).length}/${Guide.TASKS.length})`); },
  // へんしゅうの ようすを 見て、チェックリストを すすめる
  base: {},
  sig(P) { let paint = 0; P.maps.forEach(m => { for (let i = 0; i < m.L0.length; i += 1) paint = (paint * 31 + m.L0[i] * 7 + (m.L1[i] || 0)) | 0; }); return { paint, ev: P.maps.reduce((a, m) => a + (m.events || []).length, 0), maps: P.maps.length, title: (P.title || {}).name, act: JSON.stringify(P.actors.map(a => [a.name, a.spr, a.face])), data: JSON.stringify([P.items.length, P.enemies.length, P.skills.length]) }; },
  watch(P) {
    const s = Guide.sig(P), b = Guide.base[P.id]; if (!b) { Guide.base[P.id] = s; return; }
    if (s.paint !== b.paint) Guide.mark('paint'); if (s.ev > b.ev) Guide.mark('event'); if (s.maps > b.maps) Guide.mark('map');
    if (s.title !== b.title) Guide.mark('title'); if (s.act !== b.act) Guide.mark('actor'); if (s.data !== b.data) Guide.mark('data');
    Guide.base[P.id] = s;
  },
  TASKS: [
    { k: 'paint', n: '地面を かく', h: 'したの タイルを えらんで、マップを なぞってみよう', go: () => { Editor.setTab('Map'); Guide.spot(['#palette', '#mapCv']); } },
    { k: 'event', n: '人や 宝箱を おく', h: '「⭐ イベントを おく・なおす」に して、マップを タップ → 村人・宝箱 などを えらぶ', go: () => { Editor.setTab('Map'); Guide.spot(['#mmode [data-mm=ev]']); } },
    { k: 'test', n: 'テストで 遊ぶ', h: '右上の ▶ テストで、いつでも 遊んで ためせる', go: () => Guide.spot(['#eTest']) },
    { k: 'actor', n: '主人公を じぶんの キャラに する', h: 'データ → 仲間 で、名前や 見た目を かえよう', go: () => { Editor.setTab('Data'); Guide.spot(['#dseg [data-d=actors]']); } },
    { k: 'title', n: 'タイトルを きめる', h: '設定 → タイトル画面 で ゲームの 名前を かえよう', go: () => { Editor.setTab('Set'); Guide.spot(['#setBody']); } },
    { k: 'map', n: 'マップを ふやす', h: 'マップの となりの ＋ から。🎲 自動で つくる も べんり', go: () => { Editor.setTab('Map'); Guide.spot(['#mapAdd']); } },
    { k: 'data', n: 'アイテムや 敵を ふやす', h: 'データ の タブで アイテム・敵・わざ を ふやせる', go: () => { Editor.setTab('Data'); Guide.spot(['#dseg']); } },
    { k: 'export', n: '書き出して だれかに 遊んでもらう', h: 'ホームの「…」→ 遊べるファイルで 書き出す。ファイルに のこすと バックアップにも なる', go: () => toast('ホームに もどって、ゲームの「…」から 書き出してね') },
  ],
  STEPS: [
    { s: '#mapCv', t: 'ここが マップ。🖌 の ときは 指で なぞって 地面を かき、2本指で うごかしたり 大きく したり できます。2本指で トン と たたくと 1つ もどります。右の ⛶ で 画面いっぱいに。' },
    { s: '#palette', t: 'ここで 草・水・木・家 などの タイルを えらびます。上の カテゴリで しゅるいを きりかえ。' },
    { s: '#tools', t: 'ペン・四角・ぬる・けす などの 道具。「上」の そうに おくと、木や 家具を 地面の 上に かさねられます。' },
    { s: '#mmode', t: '「⭐ イベントを おく・なおす」に すると、村人・宝箱・扉・お店 などを マップに おけます。' },
    { s: '.mapbar', t: 'マップの きりかえと ＋ (ふやす / 🎲 自動で つくる)。⚙︎ 設定・🗺 地図・🔍 さがす・🩺 健康診断 も ここ。' },
    { s: '.etabs [data-tab=Data]', t: 'データ: 仲間・敵・アイテム・わざ など、ゲームの なかみを つくります。' },
    { s: '.etabs [data-tab=Set]', t: '設定: タイトル画面・はじまりの 場所・音・そうさ方法 など。' },
    { s: '#eTest', t: '▶ テストで いつでも 遊べます。こまったら 右上の ❓ で この ガイドと チェックリストが 見られます。さあ、つくってみよう！' },
  ],
  // スポットライト つきの 案内
  tour(steps = Guide.STEPS, done) {
    Guide.close(); let i = 0; const ov = h('<div id="coach"><div class="cHole"></div><div class="cBub"><p></p><div class="cBtns"><small></small><button class="btn sm" data-x>やめる</button><button class="btn sm pri" data-n>つぎへ</button></div></div></div>');
    document.body.append(ov); const hole = $('.cHole', ov), bub = $('.cBub', ov);
    const show = () => {
      const st = steps[i], el = $(st.s); if (!el || !el.offsetParent) { if (++i < steps.length) return show(); return end(); }
      el.scrollIntoView({ block: 'nearest' }); const r = el.getBoundingClientRect(), pad = 6, vh = innerHeight;
      Object.assign(hole.style, { left: r.left - pad + 'px', top: r.top - pad + 'px', width: r.width + pad * 2 + 'px', height: r.height + pad * 2 + 'px' });
      $('p', bub).textContent = st.t; $('small', bub).textContent = steps.length > 1 ? `${i + 1} / ${steps.length}` : ''; $('[data-n]', bub).textContent = i === steps.length - 1 ? 'はじめる！' : 'つぎへ';
      $('[data-x]', bub).style.display = i === steps.length - 1 ? 'none' : '';
      const below = r.bottom + 12 + 150 < vh || r.top < vh / 2; bub.style.top = below ? Math.min(vh - 160, r.bottom + 12) + 'px' : ''; bub.style.bottom = below ? '' : Math.max(8, vh - r.top + 12) + 'px';
    };
    const end = () => { ov.remove(); removeEventListener('resize', show); done && done(); };
    $('[data-n]', bub).onclick = () => { if (++i >= steps.length) end(); else show(); }; $('[data-x]', bub).onclick = end; addEventListener('resize', show); show();
  },
  spot(sels) { Guide.tour(sels.map(s => ({ s, t: (Guide.TASKS.find(t => t.go && String(t.go).includes(s)) || {}).h || 'ここです' }))); },
  close() { const c = $('#coach'); if (c) c.remove(); },
  first() { const s = Guide.st(); if (s.tour) return; Guide.put({ tour: Date.now() }); setTimeout(() => Guide.tour(Guide.STEPS, () => toast('❓ で チェックリストが 見られます')), 500); },
  sheet() {
    const d = Guide.st().done || {}, n = Guide.TASKS.filter(t => d[t.k]).length;
    const s = sheet({ title: '❓ ヘルプ・はじめてガイド', body: `<div class="gprog"><b>はじめての ゲームづくり ${n} / ${Guide.TASKS.length}</b><div class="simbar"><i style="width:${n / Guide.TASKS.length * 100}%;background:#69db7c"></i></div></div>
      <div class="flist">${Guide.TASKS.map((t, i) => `<button class="frow gtask ${d[t.k] ? 'ok' : ''}" data-g="${i}"><small>${d[t.k] ? '✅ できた' : '⬜ まだ'}</small><span><b>${t.n}</b><br>${t.h}</span></button>`).join('')}</div>
      <div class="sgrp">べんりな ボタン</div><div class="list"><button class="li" data-k="tour">📍 画面の ガイドを もういちど 見る</button><button class="li" data-k="hc">🩺 ゲームの 健康診断<small>まちがいや わすれものを さがす</small></button><button class="li" data-k="bk">🕘 バックアップから もどす<small>じどうで とった 写しから もとに もどす</small></button><button class="li" data-k="reset">↺ チェックリストを さいしょから</button></div>` });
    $$('[data-g]', s).forEach(b => b.onclick = () => { s.close(); Guide.TASKS[+b.dataset.g].go(); });
    $('[data-k=tour]', s).onclick = () => { s.close(); Editor.setTab('Map'); setTimeout(() => Guide.tour(), 200); };
    $('[data-k=hc]', s).onclick = () => { s.close(); checkSheet(Editor.P); };
    $('[data-k=bk]', s).onclick = () => { s.close(); clearTimeout(saveT); DB.put(Editor.P).then(() => Backup.sheet(Editor.P, q => { if (q) Editor.open(q); })); };
    $('[data-k=reset]', s).onclick = () => { Guide.put({ done: {} }); s.close(); Guide.sheet(); };
  },
};
