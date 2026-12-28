'use strict';
/* RPGスタジオ: ゲームを動かすところ */
const ENG = (() => {
  const VW = 15, W = VW * TS, H0 = 11 * TS;
  // たて長の 画面: FH = 画面ぜんたいの 高さ / H = まどや 文字を おく 高さ (パッドより 上)
  let VH = 11, H = H0, FH = H0; const BY = () => Math.max(0, Math.round((H - H0) * 0.55));
  const DX = [0, -1, 1, 0], DY = [1, 0, 0, -1], SPD = 4.6;
  const QUIT = { quit: 1 };
  const K = 4; let mapFx = []; const cam = [0, 0]; let pic = null, depth = 0; let P = null, st = null, cv, cx, buf, bx, S = 1, raf = 0, alive = false, opts = {}, last = 0, t = 0;
  let mode = 'title', busy = false, map = null, evs = [], pl = null, UI = [], fadeA = 0, flashA = 0, shakeT = 0, B = null, ranAuto = new Set(), mapTok = 0, tintC = [0, 0, 0, 0];
  const held = new Set(); let waiters = [], rep = null;

  /* ---------- 入力 ---------- */
  const emit = k => { if (logU) { logKey(k); return; }   // 会話ログを ひらいている あいだは ログの 操作だけ
    if (k === 'b' && B && autoBat) setAuto(false);  // オート戦闘は B で とめる
    if (waiters.length) { waiters.shift()[0](k); return; } if (mode === 'map' && !busy && !UI.length) mapKey(k); };
  const down = k => { AU.unlock(); if (held.has(k)) return; held.add(k); emit(k); if (['up', 'down', 'left', 'right'].includes(k)) { clearTimeout(rep); rep = setTimeout(function r() { if (held.has(k) && waiters.length) emit(k); rep = setTimeout(r, 110); }, 360); } };
  const up = k => { held.delete(k); };
  // タッチ操作: さわった ところへ あるく / まどの 行を えらぶ / スワイプで 1マス / 2本指・ながおしで B
  let tpath = [], tgoal = null;
  const press = k => { down(k); setTimeout(() => up(k), 60); };
  const releaseAll = () => { held.clear(); clearTimeout(rep); if (typeof stk !== 'undefined' && stk) { stk = null; const el = document.getElementById('stick'); if (el) el.classList.remove('on'); } if (typeof tch !== 'undefined') tch.clear(); };
  window.addEventListener('blur', () => releaseAll()); document.addEventListener('visibilitychange', () => { if (document.hidden) releaseAll(); });
  const walkTo = (tx, ty) => {
    if (tx === pl.x && ty === pl.y) { mapKey('a'); return; }
    const near = Math.abs(tx - pl.x) + Math.abs(ty - pl.y) === 1, target = evAt(tx, ty).length > 0 || !pass(tx, ty, null);
    if (near && target) { tgoal = { x: tx, y: ty, act: true }; tpath = []; return; }
    // さがす (はばゆうせん)
    const Wm = map.w, prev = new Map(), q = [[pl.x, pl.y]], goals = target ? [0, 1, 2, 3].map(i => [tx - DX[i], ty - DY[i]]) : [[tx, ty]], isG = (x, y) => goals.some(g => g[0] === x && g[1] === y); prev.set(pl.y * Wm + pl.x, -1); let end = null;
    for (let qi = 0; qi < q.length && qi < 4000; qi++) { const [cx0, cy0] = q[qi]; if (isG(cx0, cy0) && !(cx0 === pl.x && cy0 === pl.y && !target)) { end = [cx0, cy0]; break; } for (let d = 0; d < 4; d++) { const nx = cx0 + DX[d], ny = cy0 + DY[d], k = ny * Wm + nx; if (prev.has(k) || !(dbg.thru ? nx >= 0 && ny >= 0 && nx < map.w && ny < Wm * 0 + map.h : pass(nx, ny, null))) continue; prev.set(k, d); q.push([nx, ny]); } }
    if (!end) { AU.se('buzz'); return; }
    const path = []; let [ex, ey] = end; while (!(ex === pl.x && ey === pl.y)) { const d = prev.get(ey * Wm + ex); path.unshift(d); ex -= DX[d]; ey -= DY[d]; }
    tpath = path; tgoal = { x: tx, y: ty, act: target };
  };
  const tapAt = (px, py) => {
    AU.unlock();
    const top = UI[UI.length - 1];
    if (waiters.length || UI.length || busy || mode !== 'map') {
      if (top && top.hit && waiters.length) { const r = top.hit(px, py); if (r === -3) { press('right'); return; } if (r === -4) { press('left'); return; } if (r >= 0) { top.sel = r; top.fl = performance.now(); setTimeout(() => press('a'), 120); return; } if (r === -2) { press('b'); return; } return; }
      press('a'); return;
    }
    if (mode === 'map' && map) { const tx = Math.floor((px + cam[0]) / TS), ty = Math.floor((py + cam[1]) / TS); if (tx >= 0 && ty >= 0 && tx < map.w && ty < map.h) walkTo(tx, ty); }
  };
  let tch = new Map(), tch2 = false, lpT = 0, stk = null;
  const stickOn = () => P && P.vpad && (P.padType || 'stick') === 'stick';
  const stickEl = () => document.getElementById('stick');
  const stickDir = d => { const ks = ['down', 'left', 'right', 'up']; if (stk.dir === d) return; if (stk.dir != null) up(ks[stk.dir]); stk.dir = d; if (d != null) { tpath = []; tgoal = null; down(ks[d]); } };
  const tPos = e => { const r = cv.getBoundingClientRect(); return [(e.clientX - r.left) / r.width * W, (e.clientY - r.top) / r.height * FH]; };
  const onTDown = e => { if (e.target.closest && e.target.closest('button,#pad')) return; e.preventDefault(); try { e.currentTarget.setPointerCapture(e.pointerId); } catch (_) {} if (stickOn() && !tch.size) { stk = { id: e.pointerId, x: e.clientX, y: e.clientY, dir: null }; const el = stickEl(); if (el) { const r = el.parentElement.getBoundingClientRect(); el.style.left = (e.clientX - r.left) + 'px'; el.style.top = (e.clientY - r.top) + 'px'; el.firstChild.style.transform = ''; el.classList.add('on'); } } tch.set(e.pointerId, { x: e.clientX, y: e.clientY, t: performance.now() }); if (tch.size === 2) { tch2 = true; press('b'); } clearTimeout(lpT); if (tch.size === 1) lpT = setTimeout(() => { const s0 = tch.get(e.pointerId); if (s0 && !s0.mv) { s0.lp = true; press('b'); } }, 550); };
  const onTMove = e => { if (stk && stk.id === e.pointerId) { const dx = e.clientX - stk.x, dy = e.clientY - stk.y, dd = Math.hypot(dx, dy), el = stickEl(), R = 34 * (({ s: 0.8, l: 1.25 })[P.padS] || 1); if (el) { const k = Math.min(1, R / Math.max(1, dd)); el.firstChild.style.transform = `translate(${dx * k}px, ${dy * k}px)`; } if (dd > 16) stickDir(Math.abs(dx) > Math.abs(dy) ? (dx < 0 ? 1 : 2) : (dy < 0 ? 3 : 0)); else if (dd < 8) stickDir(null); } const s0 = tch.get(e.pointerId); if (s0 && Math.hypot(e.clientX - s0.x, e.clientY - s0.y) > 14) { s0.mv = true; clearTimeout(lpT); } };
  const onTUp = e => {
    if (stk && stk.id === e.pointerId) { const was = stk.dir != null; stickDir(null); stk = null; const el = stickEl(); if (el) el.classList.remove('on'); if (was) { tch.delete(e.pointerId); clearTimeout(lpT); return; } }
    const s0 = tch.get(e.pointerId); tch.delete(e.pointerId); clearTimeout(lpT); if (!s0) return; if (tch2) { if (!tch.size) tch2 = false; return; } if (s0.lp) return;
    const dx = e.clientX - s0.x, dy = e.clientY - s0.y;
    if (Math.hypot(dx, dy) > 24) { const d = Math.abs(dx) > Math.abs(dy) ? (dx < 0 ? 1 : 2) : (dy < 0 ? 3 : 0); if (mode === 'map' && !busy && !UI.length && !waiters.length) { tpath = [d]; tgoal = null; } else press(['down', 'left', 'right', 'up'][d]); return; }
    const [px, py] = tPos(e); tapAt(px, py);
  };
  let SIM = false;   // 戦闘バランスの しらべ: まちを ぜんぶ とばす
  const key = () => new Promise((ok, ng) => { if (SIM) return ok('a'); if (!alive) return ng(QUIT); waiters.push([ok, ng]); });
  let fast = false;
  // 遊ぶ人の オプション (ゲームごとに ブラウザへ 保存): ダッシュ・文字の はやさ・戦闘の はやさ・音量
  const GO_DEF = { dash: 1, msg: 1, bspd: 1, bgm: 10, se: 10, amsg: 0, diff: 0 }; let GO = { ...GO_DEF };
  const goKey = () => 'rpgOpt:' + ((P && P.id) || 'x');
  const goLoad = () => { try { GO = { ...GO_DEF, ...JSON.parse(localStorage.getItem(goKey()) || '{}') }; } catch { GO = { ...GO_DEF }; } goApply(); };
  const goSave = () => { try { localStorage.setItem(goKey(), JSON.stringify(GO)); } catch {} goApply(); };
  const goApply = () => { if (AU.setMix) AU.setMix(GO.bgm / 10, GO.se / 10); };
  // 戦闘中は 「戦闘の はやさ」で 待ち時間を みじかく する
  const spdMs = ms => ms / (fast ? 3 : 1) / (B ? [1, 1.6, 2.4][GO.bspd] || 1 : 1);
  let shiftK = false;   // Shift を おして いる あいだは ダッシュを 反対に する
  const dashing = () => !P.noDash && !!GO.dash !== shiftK;
  const sleep = ms => new Promise((ok, ng) => { if (SIM) return ok(); if (!alive) return ng(QUIT); setTimeout(() => (alive ? ok() : ng(QUIT)), spdMs(ms)); });
  // ms の あいだに おされた キー (a か b)。なければ null
  const keyIn = ms => new Promise((ok, ng) => { if (SIM) return ok(null); if (!alive) return ng(QUIT); let w; const tm = setTimeout(() => { waiters = waiters.filter(x => x !== w); alive ? ok(null) : ng(QUIT); }, ms); w = [k => { if (k === 'a' || k === 'b') { clearTimeout(tm); ok(k); } else waiters.unshift(w); }, e => { clearTimeout(tm); ng(e); }]; waiters.push(w); });
  const sleepOrKey = ms => new Promise((ok, ng) => { if (SIM) return ok(); if (!alive) return ng(QUIT); let w; const tm = setTimeout(() => { waiters = waiters.filter(x => x !== w); alive ? ok() : ng(QUIT); }, spdMs(ms)); w = [k => { if (k === 'a' || k === 'b') { clearTimeout(tm); ok(); } else waiters.unshift(w); }, e => { clearTimeout(tm); ng(e); }]; waiters.push(w); });
  const onKey = e => {
    if (!alive) return; shiftK = !!e.shiftKey; if (e.key === 'F9' && e.type === 'keydown') { e.preventDefault(); debug(); return; }
    if ((e.key === 'c' || e.key === 'C') && e.type === 'keydown' && !e.repeat) { toggleFast(); return; }
    if ((e.key === 'a' || e.key === 'A') && e.type === 'keydown' && !e.repeat) { toggleAuto(); return; }
    if (e.key === 'Control') { skipK = e.type === 'keydown'; return; }
    if ((e.key === 'h' || e.key === 'H') && e.type === 'keydown' && !e.repeat) { if (logU) logKey('b'); else openLog(); return; }
    if ((e.key === 'm' || e.key === 'M') && e.type === 'keydown' && !e.repeat) { toggleAmsg(); return; }
    // クイックセーブ (Q) / クイックロード (L)
    if ((e.key === 'q' || e.key === 'Q') && e.type === 'keydown' && !e.repeat) { quick('save'); return; }
    if ((e.key === 'l' || e.key === 'L') && e.type === 'keydown' && !e.repeat) { quick('load'); return; }
    const m = { ArrowUp: 'up', ArrowDown: 'down', ArrowLeft: 'left', ArrowRight: 'right', z: 'a', Z: 'a', Enter: 'a', ' ': 'a', x: 'b', X: 'b', Escape: 'b' }[e.key];
    if (!m) return; e.preventDefault(); if (e.type === 'keydown') { if (!e.repeat) down(m); } else up(m);
  };

  /* ---------- データの計算 ---------- */
  // 仲間に なった モンスター: actor id '@<敵の id>' → 敵の つよさから つくる 仲間 (レベル1 = 敵の つよさ)
  const monActor = id => { const e = EN(id.slice(1)); if (!e) return null; const k = (e.art || '').startsWith('pc:') ? e.art.slice(3) : ''; return { id, name: e.jn || e.name, mon: e, spr: e.jspr && e.jspr !== 'none' ? e.jspr : MONW.some(a => a[0] === k) ? e.art : '', face: '', lv: e.jlv || 1, hp: e.hp, mp: e.mp || 0, atk: e.atk, def: e.def, spd: e.spd, mat: e.mat, mdf: e.mdf, tac: e.jtac || 'manual', g: e.g || {}, skills: e.jsk && e.jsk.length ? e.jsk : (e.skills || []).map(s => ({ s, lv: 1 })) }; };
  const A = id => id && id[0] === '@' ? monActor(id) : P.actors.find(a => a.id === id), EN = id => P.enemies.find(e => e.id === id), IT = id => P.items.find(i => i.id === id), SK = id => P.skills.find(s => s.id === id);
  const expFor = (lv, m) => expNeed(m && A(m.a), lv);
  const RES = () => st.reserve || (st.reserve = []);
  // 装備: m.eq は 欄 (slotsOf) と おなじ ならび。ふるい wpn / arm / acc は うつす
  // 二刀流: キャラか 職業に dual が あると、盾の 欄に ぶきも そうびできる (盾の 欄が ないときは「ひだり手」を ふやす)
  // そうびしている あいだの 職業 (装備の cls が さき)
  const clsId = m => { for (const id of (m.eq || [])) { const it = id && IT(id); if (it && it.cls && (P.classes || []).some(c => c.id === it.cls)) return it.cls; } return m.cls; };
  const dualOf = m => !!((A(m.a) || {}).dual || ((P.classes || []).find(c => c.id === clsId(m)) || {}).dual);
  const slotsM = m => { const S = slotsOf(P, A(m.a)); return !dualOf(m) || S.some(s => s.t === 'shield') ? S : [...S, { n: 'ひだり手', t: 'shield' }]; };
  const slotFits = (m, kind, it) => it.kind === kind || (kind === 'shield' && it.kind === 'weapon' && dualOf(m));
  const eqOf = m => { const S = slotsM(m);
    if (!Array.isArray(m.eq)) { m.eq = S.map(() => ''); const leg = { weapon: m.wpn, armor: m.arm, acc: m.acc }; S.forEach((s, i) => { if (leg[s.t]) { m.eq[i] = leg[s.t]; leg[s.t] = ''; } }); if (st) Object.values(leg).forEach(id => { if (id) st.items[id] = (st.items[id] || 0) + 1; }); delete m.wpn; delete m.arm; delete m.acc; }
    if (m.eq.length !== S.length) { if (st) m.eq.slice(S.length).forEach(id => { if (id) st.items[id] = (st.items[id] || 0) + 1; }); m.eq = S.map((_, i) => m.eq[i] || ''); }
    return m.eq; };
  const CL = id => ((P.classes || []).find(c => c.id === id)), clsOf = m => CL(clsId(m));
  const catsOf = m => [...((A(m.a) || {}).cats || []), ...((clsOf(m) || {}).cats || [])];
  const wtsOf = m => [...((A(m.a) || {}).wts || []), ...((clsOf(m) || {}).wts || [])];
  const trOf = (o, name) => { const t = { name }; TRK.forEach(k => { if (o[k]) t[k] = o[k]; }); return t; };
  const gearOf = m => eqOf(m).map(IT).filter(x => isEquip(P, x));
  // ぶきの しゅるいが いる わざ (needW): その しゅるいの 装備を して いるときだけ
  const wOk = (m, sk) => !(sk.needW && sk.needW.length) || gearOf(m).some(g => sk.needW.includes(g.wtype));
  const wNeed = sk => (sk.needW || []).map(id => ((P.wtypes || []).find(w => w.id === id) || { name: '?' }).name).join('・');
  const passOf = m => skillsAll(m).filter(s => s.kind === 'passive' && wOk(m, s));
  // 効果の もと: 装備 + パッシブスキル + キャラの 特殊効果
  // 構え: キャラ・職業の stc で つかえる 構えを きめ、戦闘中だけ m.stance の 構えが きく (つよさの % と 特殊効果)
  const STC = id => (P.stances || []).find(s => s.id === id), stcOf = m => (B && m.stance ? STC(m.stance) : null);
  const stcList = m => { const L = [...((A(m.a) || {}).stc || []), ...(((P.classes || []).find(c => c.id === clsId(m)) || {}).stc || [])].map(STC).filter(Boolean); return L.filter((s, i) => L.indexOf(s) === i); };
  const stcTxt = o => o.desc || [['s_atk', TM('atk')], ['s_def', TM('def')], ['s_spd', TM('spd')]].filter(([k]) => o[k] && o[k] !== 100).map(([k, n]) => `${n}${o[k]}%`).join(' ');
  const traitsOf = m => { const a = A(m.a) || {}, L = [...gearOf(m), ...passOf(m)]; { const sc = stcOf(m); if (sc) L.push(trOf(sc, sc.name + 'の かまえ')); } if (a.trOn) L.push(trOf(a, a.name + 'の ちから'));
    const c = clsOf(m); if (c && c.trOn) L.push(trOf(c, c.name));
    const has = new Set(eqOf(m).filter(Boolean)); (P.sets || []).forEach(S => { const its = S.items || [], need = S.need || its.length; if (need > 0 && its.filter(id => has.has(id)).length >= need) L.push(trOf(S, S.name)); });
    const fm = B && B.form && B.form.get(m); if (fm) L.push(trOf(fm.sk, fm.sk.name));
    return L; };
  // 素手: ぶき (しゅるい weapon) を ひとつも そうびして いない
  // 効果の はんい: わざの しゅるい (1体 ⇔ 全体) を なおして、じぶんだけ・ランダム の しるしを つける
  const normScope = () => { const PAIR = { atk: 'all', heal: 'healall', buff: 'buffall', debuff: 'debuffall' }, REV = { all: 'atk', healall: 'heal', buffall: 'buff', debuffall: 'debuff' };
    (P.skills || []).forEach(s => { const sc = s.scope; if (!sc) return; if (sc === 'all' && PAIR[s.kind]) s.kind = PAIR[s.kind]; else if (sc !== 'all' && REV[s.kind]) s.kind = REV[s.kind];
      s.allP = sc === 'all' && ['cure', 'mpheal', 'revive'].includes(s.kind); s.self = sc === 'self' && ['heal', 'cure', 'mpheal', 'buff'].includes(s.kind); s.rand = sc === 'rand' && ['atk', 'debuff', 'steal'].includes(s.kind); }); };
  const isBare = m => !eqOf(m).some(id => { const it = IT(id); return it && it.kind === 'weapon'; });
  const tsum = (m, k) => traitsOf(m).reduce((n, t) => n + (+t[k] || 0), 0);
  const stat = m => {
    const a = A(m.a) || { hp: 10, mp: 0, atk: 5, def: 5, spd: 5, name: '?' };
    const bn = m.bn || {};
    const s = { name: a.name, spr: a.spr, face: a.face, mon: a.mon, hp: growVal(a, 'hp', m.lv) + (bn.hp | 0), mp: growVal(a, 'mp', m.lv) + (bn.mp | 0), atk: growVal(a, 'atk', m.lv) + (bn.atk | 0), def: growVal(a, 'def', m.lv) + (bn.def | 0), spd: growVal(a, 'spd', m.lv) + (bn.spd | 0), mat: growVal(a, 'mat', m.lv) + (bn.mat | 0), mdf: growVal(a, 'mdf', m.lv) + (bn.mdf | 0) };
    const cl = clsOf(m); if (cl) TR_ST.forEach(k => { const r = cl['cm_' + k]; if (r && r !== 100) s[k] = Math.round(s[k] * r / 100); });
    traitsOf(m).forEach(g => { if (g.kind === 'weapon') s.atk += g.val | 0; else if (DEF_TYPES.includes(g.kind) && !g.st) s.def += g.val | 0; else if (g.kind !== 'passive' && g.st && s[g.st] != null) s[g.st] += g.val | 0; TR_ST.forEach(k => { if (g['p_' + k]) s[k] += g['p_' + k] | 0; }); });
    { const sc = stcOf(m); if (sc) ['atk', 'def', 'spd'].forEach(k => { const r = sc['s_' + k]; if (r && r !== 100) s[k] = Math.round(s[k] * r / 100); }); }
    if (isBare(m)) { const bp = traitsOf(m).reduce((n, t) => n + (+t.bareA || 0), 0); if (bp) s.atk = Math.round(s.atk * (1 + bp / 100)); }
    TR_ST.forEach(k => { s[k] = Math.max(k === 'hp' ? 1 : 0, s[k]); });
    if (m.aw) { if (m.aw.name) s.name = m.aw.name; if (m.aw.face) s.face = m.aw.face; if (m.aw.spr) s.spr = m.aw.spr; }   // 覚醒した すがた
    const fm = B && B.form && B.form.get(m); if (fm) { if (fm.sk.tname) s.name = fm.sk.tname; if (fm.sk.tface) s.face = fm.sk.tface; if (fm.sk.tspr && fm.sk.tspr !== 'none') s.spr = fm.sk.tspr; }   // 戦闘中の 変身
    return s;
  };
  const mpCost = (m, sk) => Math.max(0, Math.ceil((sk.mp | 0) * (1 - Math.min(90, tsum(m, 'mpc')) / 100)));
  // 連携わざ (with): その キャラが パーティに いて、たおれて いない ときだけ。wmp で あいても MPを つかう
  const partner = (m, sk) => sk.with ? st.party.find(x => x !== m && x.a === sk.with && x.hp > 0 && (!sk.wmp || x.mp >= (sk.mp | 0))) : null;
  const whyNot = (m, s) => !whereOk(s) ? (s.where === 'battle' ? '戦闘の ときだけ つかえる' : 'マップで メニューから つかう') : !wOk(m, s) ? `${wNeed(s)}を そうびすると つかえる` : s.with && !partner(m, s) ? `${(A(s.with) || { name: '?' }).name}と いっしょの ときだけ` : s.desc;
  const whereOk = (sk, w = sk.where) => !w || w === 'both' || (B ? w === 'battle' : w === 'field');
  const itWhereOk = it => { const w = it.iwhere || (it.kind === 'cure' ? 'battle' : 'both'); return w === 'both' || (B ? w === 'battle' : w === 'field'); };
  const canUse = (m, sk) => { if (!whereOk(sk)) return false; if (m.mp < mpCost(m, sk) || (sk.hpc && m.hp <= sk.hpc) || !wOk(m, sk) || (sk.with && !partner(m, sk))) return false;
    if (sk.kind === 'trans') { if (!B || (B.form && B.form.has(m))) return false; if (sk.hpU && m.hp > stat(m).hp * sk.hpU / 100) return false; if (sk.once && B.used && B.used.has(m.a + ':' + sk.id)) return false; }
    return true; };
  const skillsAll = m => { const L = [...((A(m.a) || {}).skills || []), ...((clsOf(m) || {}).skills || [])].filter(s => s.lv <= m.lv).map(s => SK(s.s)).filter(s => s && (!(s.sp > 0) || (m.learned || []).includes(s.id))); (m.xsk || []).forEach(id => { const s = SK(id); if (s) L.push(s); }); (m.eq || []).forEach(id => { const it = id && IT(id); if (it && isEquip(P, it)) (it.gsk || []).forEach(k => { const s = SK(k); if (s) L.push(s); }); }); return L.filter((s, i) => L.indexOf(s) === i); };
  // スキルポイント: sp の ある わざは レベルで おぼえず、SPを つかって おぼえる (req = さきに おぼえる わざ)
  const spLv = () => (P.spLv == null ? 1 : P.spLv | 0), spAny = () => P.skills.some(s => s.sp > 0);
  const spOf = m => Math.max(0, (m.lv - (m.lv0 || 1)) * spLv() + (m.spB | 0) - (m.spU | 0));
  const spCands = m => { const o = []; [...((A(m.a) || {}).skills || []), ...((clsOf(m) || {}).skills || [])].forEach(q => { const s = SK(q.s); if (s && s.sp > 0 && !o.some(x => x.sk === s)) o.push({ sk: s, lv: q.lv | 0 }); }); return o; };
  const skillsOf = m => skillsAll(m).filter(s => s.kind !== 'passive');
  // 仲間を くわえる (いっぱいなら 酒場へ)
  const joinData = aid => (aid && aid[0] === '@' ? EN(aid.slice(1)) : P.actors.find(a => a.id === aid)) || {};
  const canJoin = aid => { const d = joinData(aid); return !(d.jsw && !st.sw[d.jsw]); };
  const joinedSw = aid => { const d = joinData(aid); if (d.onsw) { st.sw[d.onsw] = true; refresh(); } };
  const addMember = async (aid, lv, name) => { if (!canJoin(aid)) return; if ((st.party.length < PMAX(P) || RES().length < RMAX(P))) joinedSw(aid); if (st.party.length >= PMAX(P)) { if (RES().length >= RMAX(P)) return message('なかまが いっぱいで くわわれなかった…'); RES().push(newMember(aid, lv)); AU.se('lvup'); return message(`${name}が なかまに くわわった！\n(パーティが いっぱいなので 酒場に あずけた)`); } st.party.push(newMember(aid, lv)); AU.se('lvup'); await message(`${name}が なかまに くわわった！`); };
  const newMember = (aid, lv) => { const a = A(aid); if (!a) return null; const m = { a: aid, cls: a.cls || '', lv: lv || a.lv || 1, lv0: lv || a.lv || 1, exp: 0, hp: 1, mp: 0, eq: [], tac: a.tac || 'manual' }; if (a.wpn && IT(a.wpn)) { delete m.eq; m.wpn = a.wpn; } m.exp = expFor(m.lv, m); const s = stat(m); m.hp = s.hp; m.mp = s.mp; return m; };
  // 会話の顔: えらんだ顔 → 名前が おなじ 仲間の顔 → {主人公} なら 先頭の仲間の顔
  // → 話しかけた相手が イラストのキャラなら その顔
  const faceOf = (c, e) => {
    const img = k => faceImg(k, P, c.ex | 0);
    if (c.face === '-') return null; if (c.face) return img(c.face);
    if (!c.name) return null;
    const af = a => img(a.face || (a.spr && a.spr.startsWith('pc:') ? a.spr : ''));
    if (/\{主人公\}/.test(c.name) && st.party[0]) return af(stat(st.party[0]));
    const nm = fill(c.name), mm = [...st.party, ...RES()].find(m => stat(m).name === nm); if (mm) return af(stat(mm));
    const a = P.actors.find(a => a.name === nm); if (a) return af(a);
    const sp = e && e.pg && e.pg.spr; return sp && sp.startsWith('pc:') ? img(sp) : null;
  };
  const leader = () => st.party[0] ? stat(st.party[0]).name : '';
  const V = () => st.v || (st.v = {});
  const fill = s => iconTok(s).replace(/\{変数(\d+)\}/g, (_, n) => V()[n] | 0).replace(/\{主人公\}/g, leader()).replace(/\{お金\}/g, st ? st.gold : 0);
  const rnd = (a, b) => a + Math.random() * (b - a);

  /* ---------- マップ ---------- */
  const tileAt = (L, x, y) => map[L][y * map.w + x];
  // セルフスイッチ A〜D (A は むかしの ゲームと おなじ 名前で しまう)
  const skey = (e, k) => map.id + ':' + e.ev.id + (k && k !== 'A' ? ':' + k : '');
  const cmpOk = (x, y, cmp) => ({ eq: x === y, ne: x !== y, ge: x >= y, le: x <= y, gt: x > y, lt: x < y })[cmp || 'eq'];
  const pageOf = e => { for (let i = e.ev.pages.length - 1; i >= 0; i--) { const c = e.ev.pages[i].cond || {}; if (c.sw && !st.sw[c.sw]) continue; if (c.swc && c.swc.some(q => q && q.n && !!st.sw[q.n] !== (q.on !== false))) continue; if (c.vrc && c.vrc.some(q => q && q.n && !cmpOk(V()[q.n] | 0, q.ref ? V()[q.ref] | 0 : q.val | 0, q.cmp || 'ge'))) continue; if (c.sw2 && !st.sw[c.sw2]) continue; if (c.self && !st.self[skey(e, c.selfK)]) continue; if (c.item && !(st.items[c.item] > 0)) continue; if (c.v && !cmpOk(V()[c.v] | 0, c.vv | 0, c.vc || 'ge')) continue; if (c.actor && !st.party.some(m => m.a === c.actor)) continue; return i; } return -1; };
  // 自律移動: mt が ないときは むかしの walk / chase を みる
  const mtOf = pg => pg.mt != null ? pg.mt : pg.chase ? 'chase' : pg.walk ? 'rand' : '';
  const SPDS = [1.5, 2.2, 3, 4.2, 5.6], FQ = [2.2, 1.5, 1, 0.6, 0.3];
  const TINTS = { normal: [0, 0, 0, 0], night: [10, 20, 70, 0.45], evening: [255, 120, 40, 0.25], sepia: [112, 66, 20, 0.32], dark: [0, 0, 0, 0.6], red: [160, 0, 0, 0.3] };
  const refresh = () => evs.forEach(e => { const i = pageOf(e); if (i !== e.pi) { e.pi = i; e.pg = i >= 0 ? e.ev.pages[i] : null; e.dir = (e.pg && e.pg.dir) || 0; } });
  const blocks = e => e.pg && !e.gone && (e.pg.pri || 'same') === 'same' && e.pg.spr && e.pg.spr !== 'none' && !['o:stairs_down', 'o:stairs_up', 'o:warp'].includes(e.pg.spr) && !e.pg.through;
  const evAt = (x, y) => evs.filter(e => e.pg && !e.gone && e.x === x && e.y === y);
  const pass = (x, y, me) => {
    if (x < 0 || y < 0 || x >= map.w || y >= map.h) return false;
    const a = TILES[tileAt('L0', x, y)], b = tileAt('L1', x, y);
    if (!a || !a.p) return false; if (b && TILES[b] && !TILES[b].p) return false;
    if (evs.some(e => e !== me && blocks(e) && e.x === x && e.y === y)) return false;
    if (me && pl.x === x && pl.y === y) return false;
    if (shipAt(x, y) || airAt(x, y)) return false;
    return true;
  };
  // 船: st.ship = { map, x, y }、st.riding = のっている。水 (5, 6) の上だけ すすめる
  // ひこうせん: st.air = { map, x, y }、st.flying = のっている。どこでも とべて、Aで おりる
  const airAt = (x, y) => !!(st.air && !st.flying && st.air.map === map.id && st.air.x === x && st.air.y === y);
  const shipAt = (x, y) => !!(st.ship && !st.riding && st.ship.map === map.id && st.ship.x === x && st.ship.y === y);
  const isWater = (x, y) => { if (x < 0 || y < 0 || x >= map.w || y >= map.h) return false; const a = tileAt('L0', x, y), b = tileAt('L1', x, y); return (a === 5 || a === 6) && !(b && TILES[b] && !TILES[b].p) && !evs.some(e => blocks(e) && e.x === x && e.y === y); };
  const loadMap = (id, x, y, dir) => {
    map = P.maps.find(m => m.id === id) || P.maps[0]; st.map = map.id; st.x = x; st.y = y; if (dir != null) st.dir = dir;
    pl = { x, y, dir: st.dir || 0, mv: 0, moving: false };
    mapTok++; evs = [...map.events, ...(map.mevs || [])].map(ev => ({ ev, x: ev.mev ? -99 : ev.x, y: ev.mev ? -99 : ev.y, dir: 0, pi: -2, pg: null, mv: 0, moving: false, wt: rnd(1, 3), gone: false, ri: 0, rt: 0 }));
    evs.forEach(e => { if (e.ev.ship) { if (!st.ship) st.ship = { map: map.id, x: e.x, y: e.y }; e.gone = true; } if (e.ev.air) { if (!st.air) st.air = { map: map.id, x: e.x, y: e.y }; e.gone = true; } });
    if (st.riding) st.ship = { map: map.id, x, y };
    if (st.flying) st.air = { map: map.id, x, y };
    spawnSym(x, y); spawnWanted(x, y);
    refresh(); ranAuto = new Set(); AU.bgm(map.bgm || 'none');
  };
  // 見える敵: マップの「出てくる敵」から えらんで マップの 上を 歩かせる (ぶつかると 戦闘、たおすと きえる)
  const symSpr = e0 => { const k = e0 && (e0.art || '').startsWith('pc:') ? e0.art.slice(3) : ''; return MONW.some(a => a[0] === k) ? 'pc:' + k : 'en:' + (e0 ? e0.id : ''); };
  // 敵の 出かた: エリア (マップの 中の 四角) ・ グループ (出やすさ つき) ・ スイッチの 条件
  const encSrc = () => { const en = map.enc || {}; let a = null; (en.areas || []).forEach(q => { if (q.w > 0 && q.h > 0 && pl.x >= q.x && pl.y >= q.y && pl.x < q.x + q.w && pl.y < q.y + q.h) a = q; }); return a || en; };
  const encOk = q => !!q && (!q.sw || !!st.sw[q.sw]) && !(q.nsw && st.sw[q.nsw]);
  const encHas = q => (q.groups || []).some(g => g.en && g.en.length) || (q.list || []).length > 0;
  const encPick = (q, n) => { const G = (q.groups || []).filter(g => g.en && g.en.length); if (G.length) { let r = Math.random() * G.reduce((a, g) => a + (g.w || 3), 0); for (const g of G) { r -= g.w || 3; if (r < 0) return g.en.slice(); } return G[0].en.slice(); } const L = q.list || []; return L.length ? Array.from({ length: n }, () => L[Math.floor(Math.random() * L.length)]) : null; };
  const spawnSym = (x, y) => {
    const en = map.enc || {}; if (!en.sym || !(en.rate > 0) || !encHas(en) || !encOk(en)) return;
    const N = Math.max(1, Math.min(10, en.symN || 4));
    for (let i = 0, tries = 0; i < N && tries < 400; tries++) {
      const sx = Math.floor(Math.random() * map.w), sy = Math.floor(Math.random() * map.h);
      if (Math.abs(sx - x) + Math.abs(sy - y) < 6 || !pass(sx, sy, null) || evs.some(e => e.x === sx && e.y === sy)) continue;
      const ids = encPick(en, 1 + Math.floor(Math.random() * 3)); if (!ids) return;
      const ev = { id: 'sym' + i, x: sx, y: sy, pages: [{ cond: {}, spr: symSpr(EN(ids[0])), trig: 'evtouch', mt: 'chase', walk: true, spd: 3, freq: 3, step: true, cmds: [{ c: 'battle', en: ids, sym: true }, { c: 'erase' }] }] };
      evs.push({ ev, x: sx, y: sy, dir: 0, pi: -2, pg: null, mv: 0, moving: false, wt: rnd(1, 3), gone: false, ri: 0, rt: 0 }); i++;
    }
  };
  // 手配の 敵: マップに 見える すがたで うろうろ する (さわると 戦闘)
  const spawnWanted = (x, y) => {
    for (const r of wantedHere().filter(r => r.wsym)) {
      if (!r.wmap && !(map.enc && map.enc.rate > 0)) continue; if (evs.some(e => e.ev.wq === r.id && !e.gone)) continue;
      for (let t = 0; t < 400; t++) { const sx = Math.floor(Math.random() * map.w), sy = Math.floor(Math.random() * map.h);
        if (Math.abs(sx - x) + Math.abs(sy - y) < 5 || !pass(sx, sy, null) || evs.some(e => e.x === sx && e.y === sy)) continue;
        const ev = { id: 'wq' + r.id, wq: r.id, x: sx, y: sy, pages: [{ cond: {}, spr: symSpr(EN(r.en)), trig: 'evtouch', mt: 'random', walk: true, spd: 2, freq: 3, step: true, cmds: [{ c: 'wantedB', id: r.id }] }] };
        evs.push({ ev, x: sx, y: sy, dir: 0, pi: -2, pg: null, mv: 0, moving: false, wt: rnd(1, 3), gone: false, ri: 0, rt: 0 }); break; } } };
  // うしろから ぶつかると 先制 ('p')、うしろから ぶつかられると 不意打ち ('e')
  let nextPre = null;
  const fadeTo = async (v, ms = 260) => { if (SIM) { fadeA = v; return; } const s = fadeA, t0 = performance.now(); for (;;) { const k = Math.min(1, (performance.now() - t0) / ms); fadeA = s + (v - s) * k; if (k >= 1) break; await sleep(16); } };
  const transfer = async (id, x, y, dir) => { AU.se('door'); await fadeTo(1); loadMap(id, x, y, dir); if (P.autoSave) autoSave(); await sleep(80); await fadeTo(0); };
  let autoT = 0;
  const autoSave = () => { try { const o = { ...st, at: Date.now() }; localStorage.setItem(SAVE(3), JSON.stringify(o)); autoT = performance.now(); } catch {} };
  const mapKey = k => {
    if (k === 'a' && st.flying) { const a = TILES[tileAt('L0', pl.x, pl.y)], b = tileAt('L1', pl.x, pl.y); if (a && a.p && !(b && TILES[b] && !TILES[b].p) && !evs.some(e => blocks(e) && e.x === pl.x && e.y === pl.y)) { st.flying = false; st.air = { map: map.id, x: pl.x, y: pl.y }; AU.se('door'); } else AU.se('buzz'); return; }
    if (k === 'a') { const fx = pl.x + DX[pl.dir], fy = pl.y + DY[pl.dir]; const e = evAt(fx, fy).find(e => e.pg.trig === 'talk') || evAt(pl.x, pl.y).find(e => e.pg.trig === 'talk'); if (e) runEv(e, true); }
    if (k === 'b') guard(menu());
  };
  // テストの べんり画面 (テストプレイの ときだけ。🛠 ボタン か F9)
  const dbg = { thru: false, noenc: false, god: false, win: false, run: false, walk2: false, showEv: false }; let dbgAfter = null, dbgSnap = null;
  const debug = () => { if (!opts.test || mode !== 'map' || busy || UI.length || waiters.length) return; guard((async () => { busy = true; dbgAfter = null; try { await debugMenu(); } finally { busy = false; } const f = dbgAfter; dbgAfter = null; if (f) f(); })()); };
  const debugMenu = async () => {
    AU.se('ok'); const OF = b => (b ? 'ON' : 'OFF'), box = { x: 12, y: 30, w: 210, rows: 9 };
    // ワープ: マップと 場所を えらぶ
    const warpTo = async (m, x, y) => {
      UI = []; await fadeTo(1, 200); loadMap(m.id, x, y, st.dir);
      if (!pass(x, y, null)) { let best = null; for (let r = 1; r < Math.max(m.w, m.h) && !best; r++) for (let yy = y - r; yy <= y + r && !best; yy++) for (let xx = x - r; xx <= x + r; xx++) if (pass(xx, yy, null)) { best = [xx, yy]; break; } if (best) { pl.x = best[0]; pl.y = best[1]; } }
      st.map = m.id; st.x = pl.x; st.y = pl.y; await fadeTo(0, 200);
    };
    const warp = async () => {
      const i = await choose(P.maps.map(m => m.name), { ...box, title: 'どの マップへ？' }); if (i < 0) return false; const m = P.maps[i];
      const L = [{ t: 'まんなか', x: m.w >> 1, y: m.h >> 1 }]; if (P.start.map === m.id) L.unshift({ t: '🚩 スタート地点', x: P.start.x, y: P.start.y });
      (m.events || []).forEach(e => L.push({ t: (e.name || 'イベント') + ` (${e.x},${e.y})`, x: e.x, y: e.y + 1 }));
      const j = await choose(L.map(q => q.t), { ...box, w: W - 24, title: `${m.name} の どこへ？` }); if (j < 0) return false;
      await warpTo(m, L[j].x, L[j].y); return true;
    };
    const sub = {
      move: async () => { let s = 0; for (;;) { const k = await choose(['ほかの マップ・場所へ', `かべ すりぬけ: ${OF(dbg.thru)}`, `歩く はやさ 2ばい: ${OF(dbg.walk2)}`, `イベントの 場所を 光らせる: ${OF(dbg.showEv)}`, 'イベントを うごかす'], { ...box, title: '🗺 いどう・マップ', sel: s }); if (k < 0) return; s = k;
        if (k === 0 && (await warp())) return 'close'; if (k === 1) dbg.thru = !dbg.thru; if (k === 2) dbg.walk2 = !dbg.walk2; if (k === 3) dbg.showEv = !dbg.showEv;
        if (k === 4) { const L = evs.filter(e => e.pg && !e.gone && (e.pg.cmds || []).length); if (!L.length) { AU.se('buzz'); continue; } const j = await choose(L.map(e => ({ t: `${e.ev.name || 'イベント'}`, r: e.ev.mev ? '🎬' : `${e.x},${e.y}` })), { ...box, w: W - 24, title: 'どの イベントを うごかす？' }); if (j < 0) continue; dbgAfter = () => runEv(L[j], false); return 'close'; } } },
      battle: async () => { let s = 0; for (;;) { const k = await choose(['敵と たたかう', `敵が でない: ${OF(dbg.noenc)}`, `負けない (HPが 0に ならない): ${OF(dbg.god)}`, `すぐ かつ (敵を ぜんぶ たおす): ${OF(dbg.win)}`, `ぜったい にげられる: ${OF(dbg.run)}`], { ...box, w: 240, title: '⚔ 戦闘', sel: s }); if (k < 0) return; s = k;
        if (k === 0) { if (!P.enemies.length) { AU.se('buzz'); continue; }
          const j = await choose(P.enemies.map(e => ({ t: e.name, r: e.big ? 'ボス' : '' })), { ...box, w: W - 24, title: 'どの 敵と たたかう？' }); if (j < 0) continue; const e0 = P.enemies[j];
          const nn = e0.big ? 0 : await choose(['1たい', '2たい', '3たい'], { x: W - 100, y: 60, w: 86, title: 'なんたい？' }); if (nn < 0) continue; const q = { en: Array(nn + 1).fill(e0.id), boss: !!e0.big }; dbgAfter = () => guard((async () => { busy = true; await battle(q.en, { esc: true, boss: q.boss }); busy = false; })()); return 'close'; }
        if (k === 1) dbg.noenc = !dbg.noenc; if (k === 2) dbg.god = !dbg.god; if (k === 3) dbg.win = !dbg.win; if (k === 4) dbg.run = !dbg.run; } },
      party: async () => { let s = 0; for (;;) { const k = await choose(['ぜんいん 全回復', 'ぜんいん レベル +5', '仲間を いれかえる', 'お金 +1000', 'アイテムを ぜんぶ +10'], { ...box, title: '🧑 なかま・もちもの', sel: s }); if (k < 0) return; s = k;
        if (k === 0) { [...st.party, ...RES()].forEach(m => { const t2 = stat(m); m.hp = t2.hp; m.mp = t2.mp; m.ail = null; }); AU.se('heal'); }
        if (k === 1) { for (const m of st.party) { const a = stat(m); m.lv = Math.min(99, m.lv + 5); m.exp = Math.max(m.exp, expFor(m.lv, m)); const b = stat(m); m.hp += b.hp - a.hp; m.mp += b.mp - a.mp; } AU.se('lvup'); }
        if (k === 2) { let s2 = 0; for (;;) { const inP = id => st.party.find(m => m.a === id); const j = await choose(P.actors.map(a => ({ t: a.name, r: inP(a.id) ? '✓ なかま' : '' })), { ...box, w: W - 24, title: 'Aで くわえる / はずす', sel: s2 }); if (j < 0) break; s2 = j; const a = P.actors[j], m = inP(a.id);
            if (m) { if (st.party.length <= 1) { AU.se('buzz'); continue; } st.party.splice(st.party.indexOf(m), 1); AU.se('cancel'); }
            else { if (st.party.length >= PMAX(P)) { AU.se('buzz'); continue; } const r = RES().find(x => x.a === a.id); if (r) { RES().splice(RES().indexOf(r), 1); st.party.push(r); } else { const nm = newMember(a.id); if (nm) st.party.push(nm); } AU.se('ok'); } } }
        if (k === 3) { st.gold += 1000; AU.se('item'); }
        if (k === 4) { P.items.forEach(it => { st.items[it.id] = (st.items[it.id] || 0) + 10; }); AU.se('item'); } } },
      flags: async () => { let s = 0; for (;;) { const k = await choose(['スイッチ', '変数', 'いまの じょうたいを 見る'], { ...box, title: '🔍 スイッチ・変数', sel: s }); if (k < 0) return; s = k;
        if (k === 0) { let s0 = 0; for (;;) { const i = await choose(Array.from({ length: SWN(P) }, (_, j) => ({ t: `${j + 1}: ${(P.swNames || {})[j + 1] || 'スイッチ' + (j + 1)}`, r: st.sw[j + 1] ? 'ON' : 'OFF' })), { title: 'スイッチ (Aで きりかえ)', x: 12, y: 30, w: W - 24, rows: 9, sel: s0 }); if (i < 0) break; s0 = i; st.sw[i + 1] = !st.sw[i + 1]; AU.se('ok'); refresh(); } }
        if (k === 1) { let s0 = 0; for (;;) { const i = await choose(Array.from({ length: VARN(P) }, (_, j) => ({ t: `${j + 1}: ${(P.varNames || {})[j + 1] || '変数' + (j + 1)}`, r: String(st.v[j + 1] | 0) })), { title: '変数', x: 12, y: 30, w: W - 24, rows: 9, sel: s0 }); if (i < 0) break; s0 = i; let s1 = 0; for (;;) { const d = await choose(['+1', '-1', '+10', '-10', '0に する'], { title: `変数${i + 1} = ${st.v[i + 1] | 0}`, x: W - 110, y: 60, w: 96, sel: s1 }); if (d < 0) break; s1 = d; st.v[i + 1] = d === 4 ? 0 : (st.v[i + 1] | 0) + [1, -1, 10, -10][d]; AU.se('ok'); refresh(); } } }
        if (k === 2) { const L = [];
          Object.keys(st.sw).filter(n => st.sw[n]).forEach(n => L.push({ t: `🔘 ${n}: ${(P.swNames || {})[n] || 'スイッチ' + n}`, r: 'ON' }));
          Object.keys(st.v).filter(n => st.v[n] | 0).forEach(n => L.push({ t: `🔢 ${n}: ${(P.varNames || {})[n] || '変数' + n}`, r: String(st.v[n] | 0) }));
          Object.keys(st.self).filter(n => st.self[n]).forEach(n => { const [mid, eid, kk] = n.split(':'); const m = P.maps.find(x => x.id === mid), e = m && [...(m.events || []), ...(m.mevs || [])].find(x => x.id === eid); L.push({ t: `🔑 ${m ? m.name : '?'} ${e ? e.name || 'イベント' : '?'}`, r: kk || 'A' }); });
          if (!L.length) L.push({ t: 'ON の ものは ありません', dis: true });
          await choose(L, { title: `いまの じょうたい (${L.length})`, x: 12, y: 30, w: W - 24, rows: 9 }); } } },
      save: async () => { for (;;) { const k = await choose([{ t: 'いまの じょうたいを おぼえる', r: dbgSnap ? '✓' : '' }, { t: 'おぼえた ところから やりなおす', dis: !dbgSnap }], { ...box, w: 240, title: '💾 テストセーブ' }); if (k < 0) return;
        if (k === 0) { st.map = map.id; st.x = pl.x; st.y = pl.y; st.dir = pl.dir; dbgSnap = JSON.stringify(st); try { sessionStorage.setItem('rpgDbgSnap:' + P.id, dbgSnap); } catch (e) { } AU.se('save'); await message('いまの じょうたいを おぼえました。'); }
        if (k === 1 && dbgSnap) { st = JSON.parse(dbgSnap); const m = P.maps.find(x => x.id === st.map) || P.maps[0]; UI = []; await fadeTo(1, 200); ranAuto.clear(); loadMap(m.id, st.x, st.y, st.dir); await fadeTo(0, 200); return 'close'; } } },
    };
    let sel = 0;
    for (;;) {
      const k = await choose(['🗺 いどう・マップ', '⚔ 戦闘', '🧑 なかま・もちもの', '🔍 スイッチ・変数', '💾 テストセーブ'], { ...box, title: '🛠 テストの べんり画面', sel }); if (k < 0) return; sel = k;
      const r = await sub[['move', 'battle', 'party', 'flags', 'save'][k]](); if (r === 'close') return;
    }
  };
  const tryMove = d => {
    pl.dir = d; st.dir = d; const nx = pl.x + DX[d], ny = pl.y + DY[d];
    const bump = evAt(nx, ny).find(e => blocks(e) && (e.pg.trig === 'touch' || e.pg.trig === 'evtouch')); if (bump) { if (bump.dir === d && mtOf(bump.pg)) nextPre = 'p'; return runEv(bump); }
    if (st.flying) { if (nx >= 0 && ny >= 0 && nx < map.w && ny < map.h) { pl.x = nx; pl.y = ny; pl.moving = true; pl.mv = 0; st.air.x = nx; st.air.y = ny; } return; }
    if (st.riding) {
      if (isWater(nx, ny)) { pl.x = nx; pl.y = ny; pl.moving = true; pl.mv = 0; st.ship.x = nx; st.ship.y = ny; }
      else if (pass(nx, ny, null)) { st.riding = false; st.ship = { map: map.id, x: pl.x, y: pl.y }; AU.se('door'); pl.x = nx; pl.y = ny; pl.moving = true; pl.mv = 0; }
      return;
    }
    if (airAt(nx, ny)) { st.flying = true; AU.se('door'); pl.x = nx; pl.y = ny; pl.moving = true; pl.mv = 0; return; }
    if (shipAt(nx, ny)) { st.riding = true; AU.se('door'); pl.x = nx; pl.y = ny; pl.moving = true; pl.mv = 0; return; }
    if (!dbg.thru && !pass(nx, ny, null)) return;
    if (dbg.thru && (nx < 0 || ny < 0 || nx >= map.w || ny >= map.h)) return;
    pl.x = nx; pl.y = ny; pl.moving = true; pl.mv = 0;
  };
  const arrive = () => {
    st.x = pl.x; st.y = pl.y; st.steps = (st.steps || 0) + 1;
    if (st.flying) return;
    const e = evAt(pl.x, pl.y).find(e => (e.pg.trig === 'touch' || e.pg.trig === 'evtouch') && !blocks(e)); if (e) return runEv(e);
    if (st.riding) return;
    const en = map.enc || {}, q = encSrc(), WT = dbg.noenc ? [] : wantedHere().filter(r => !r.wsym), norm = !dbg.noenc && q.rate > 0 && !(q === en && en.sym) && encOk(en) && encOk(q) && encHas(q);
    const wBattle = r => guard((async () => { busy = true; const res = await wFight(r, q.bbg || map.bbg); busy = false; if (res === 'lose') await gameOver(); })());
    const wPick = () => WT.find(r => Math.random() * 100 < (r.wp > 0 ? r.wp : 25));
    if (!norm && WT.some(r => r.wmap) && Math.random() < 1 / 30) wBattle(WT.find(r => r.wmap));
    else if (norm && Math.random() < [0, 1 / 42, 1 / 26, 1 / 15][q.rate]) {
      const wr = wPick(); if (wr) { wBattle(wr); return; }
      const ids = encPick(q, 1 + Math.floor(Math.random() * Math.min(3, 1 + (st.steps % 3))));
      if (ids && ids.length) guard((async () => { busy = true; const r = await battle(ids, { esc: true, bg: q.bbg || map.bbg }); busy = false; if (r === 'lose') await gameOver(); })());
    }
  };
  const runEv = (e, talk) => guard((async () => {
    busy = true; const od = e.dir; if (talk && e.pg.spr && /^(c|pc|img):/.test(e.pg.spr) && !e.pg.fix) e.dir = [3, 2, 1, 0][pl.dir];
    const r = await run(e.pg.cmds || [], e); nextPre = null; busy = false; if (r === 'stop') return;
    if (e.pg && !e.pg.fix && talk) e.dir = od; refresh(); autoCheck();
  })());
  const autoCheck = () => { if (busy || mode !== 'map') return; const e = evs.find(e => e.pg && e.pg.trig === 'auto' && !e.gone && !ranAuto.has(e.ev.id + ':' + e.pi)); if (e) { ranAuto.add(e.ev.id + ':' + e.pi); runEv(e); } };
  const guard = p => p.catch(e => { if (e !== QUIT) { console.error(e); busy = false; if (opts.test && typeof toast === 'function') toast('⚠ エラー: ' + ((e && e.message) || e)); } });
  // 並列処理: ページが かわるか マップを でるまで くりかえす (プレイヤーは うごける)
  const paraCheck = () => evs.forEach(e => {
    if (!e.pg || e.gone || e.pg.trig !== 'para' || e.paraRun) return;
    e.paraRun = true; const tok = mapTok, pg = e.pg;
    guard((async () => { try { while (alive && tok === mapTok && e.pg === pg && !e.gone) { if (mode === 'map') { const r = await run(pg.cmds || [], e); if (r === 'stop') break; } await sleep(16); } } finally { e.paraRun = false; } })());
  });

  /* ---------- イベントの動き ---------- */
  const run = async (cmds, e) => {
    cmds = cmds || []; let jumps = 0;
    for (let i = 0; i < cmds.length; i++) {
      const c = cmds[i], f = CMD[c.c]; if (!f) continue; const r = await f(c, e);
      if (typeof r === 'string' && r.startsWith('jump:')) { const j = cmds.findIndex(x => x.c === 'label' && (x.name || '') === r.slice(5)); if (j < 0) return r; i = j; if (++jumps % 100 === 0) await sleep(16); continue; }
      if (r === 'stop' || r === 'break' || r === 'exit') return r;
    }
  };
  // 移動ルートの 1歩
  const doStep = async (tg, s, skip) => {
    const o = tg === 'pl' ? pl : tg, isP = tg === 'pl', mv = { D: 0, L: 1, R: 2, U: 3 }, tn = { d: 0, l: 1, r: 2, u: 3 };
    const setDir = d => { o.dir = d; if (isP) st.dir = d; };
    if (s === 'W') return sleep(400);
    if (s in tn) { setDir(tn[s]); return sleep(120); }
    if (s === 'T') { if (isP) return; const dx = pl.x - o.x, dy = pl.y - o.y; setDir(Math.abs(dx) > Math.abs(dy) ? (dx < 0 ? 1 : 2) : (dy < 0 ? 3 : 0)); return sleep(120); }
    const d = s === 'F' ? o.dir : mv[s]; if (d == null) return; setDir(d);
    const nx = o.x + DX[d], ny = o.y + DY[d];
    for (let tries = 0; ; tries++) {
      const ok = isP ? pass(nx, ny, null) : pass(nx, ny, o) && !(pl.x === nx && pl.y === ny);
      if (ok) break; if (skip || tries > 120) return; await sleep(50);
    }
    o.x = nx; o.y = ny; o.moving = true; o.mv = 0; if (isP) pl.noArr = true;
    while (o.moving && alive) await sleep(16);
  };
  const CMD = {
    var: c => { const v = V(), n = c.n | 0; if (!n) return; const a = c.a | 0, b = c.b | 0, src = c.src || 'num';
      const x = src === 'rand' ? Math.floor(rnd(Math.min(a, b), Math.max(a, b) + 1)) : src === 'var' ? (v[c.vn] | 0) : src === 'gold' ? st.gold : src === 'item' ? (st.items[c.id] | 0) : src === 'steps' ? (st.steps | 0) : src === 'lv' ? (st.party[0] ? st.party[0].lv : 0) : src === 'party' ? st.party.length : src === 'px' ? pl.x : src === 'py' ? pl.y : src === 'timer' ? (st.timer ? Math.ceil(st.timer.t) : 0) : a;
      const o = v[n] | 0; v[n] = { set: x, add: o + x, sub: o - x, mul: o * x, div: x ? Math.trunc(o / x) : o, mod: x ? o % x : o }[c.op || 'set']; refresh(); },
    loop: async (c, e) => { for (let i = 0; alive; i++) { const r = await run((c.br || [])[0], e); if (r === 'break') return; if (r) return r; await sleep(i > 200 ? 16 : 0); } },
    label: () => {},
    jump: c => 'jump:' + (c.name || ''),
    memo: () => {},
    break: () => 'break',
    exit: () => 'exit',
    common: async (c, e) => { const ce = (P.commons || []).find(x => x.id === c.id); if (!ce || depth > 20) return; depth++; try { const r = await run(ce.cmds, e); if (r === 'stop') return 'stop'; } finally { depth--; } },
    num: async c => { const v = await numInput(Math.max(1, Math.min(6, c.d || 2))); if (c.n) V()[c.n] = v; refresh(); },
    fade: c => fadeTo(c.k === 'in' ? 0 : 1, 500),
    pic: async c => { if (c.k === 'hide') { if (!pic) return; for (let a = 1; a >= 0; a -= 0.1) { pic.a = a; await sleep(16); } pic = null; return; } const im = P.images[c.img] && IMGS.get(P.images[c.img]); if (!im) return; pic = { im, a: 0 }; for (let a = 0; a <= 1.001; a += 0.1) { pic.a = a; await sleep(16); } },
    route: async (c, e) => { const tg = c.who === 'player' ? 'pl' : c.who && c.who.startsWith('ev:') ? evs.find(x => x.ev.id === c.who.slice(3)) : e; if (!tg) return; const job = (async () => { for (const s of c.steps || []) await doStep(tg, s, c.skip !== false); })(); if (c.wait !== false) await job; },
    lv: async c => { const L = c.a ? st.party.filter(m => m.a === c.a) : st.party; for (const m of L) { const a = stat(m); for (let i = 0; i < (c.n || 1) && m.lv < 99; i++) { m.lv++; m.exp = Math.max(m.exp, expFor(m.lv, m)); } const b = stat(m); m.hp += b.hp - a.hp; m.mp += b.mp - a.mp; AU.se('lvup'); await message(`${b.name}は ${TM('lv')}${m.lv}に あがった！`); } },
    msg: async (c, e) => { let f = faceOf(c, e); if (!f) { const w = [...PCI.values()].filter(im => !im.complete); if (w.length) { await Promise.race([Promise.all(w.map(im => new Promise(ok => { im.addEventListener('load', ok, { once: true }); im.addEventListener('error', ok, { once: true }); }))), new Promise(ok => setTimeout(ok, 3000))]); f = faceOf(c, e); } } const em = c.ex > 0 && (!f || f === faceOf({ ...c, ex: 0 }, e)) ? EXM[c.ex | 0] : ''; return message(fill(c.text), c.name ? fill(c.name) : '', f, em); },
    choice: async (c, e) => { const w = c.q ? showMsg(fill(c.q), c.name || '', true) : null; const i = await choose((c.opts || ['はい', 'いいえ']).map(fill), { cancel: false, x: W - 8, alignR: true, y: H - 60, up: true }); if (w) rmUI(w); return run((c.br || [])[i], e); },
    item: async c => { const it = IT(c.id); if (!it) return; st.items[c.id] = Math.max(0, (st.items[c.id] || 0) + (c.n || 1)); if ((c.n || 1) > 0 && c.show !== false) { AU.se('item'); await message(`${it.name}を ${(c.n || 1) > 1 ? c.n + 'こ ' : ''}てにいれた！`); } },
    gold: async c => { st.gold = Math.max(0, st.gold + (c.n || 0)); if (c.n > 0 && c.show !== false) { AU.se('item'); await message(`${c.n}${GN()}を てにいれた！`); } },
    move: c => transfer(c.map, c.x, c.y, c.dir != null && c.dir !== '' ? +c.dir : pl.dir),
    battle: async c => { const r = await battle(c.en || [], { noRetry: !!c.cont, esc: c.sym || !c.noEsc, boss: c.boss, noJoin: c.noJoin, bg: c.bg || map.bbg, bgm: c.bgm, lv: c.lv | 0, fixed: !c.sym }); if (r === 'lose') { if (c.cont) { st.party.forEach(m => (m.hp = Math.max(1, m.hp))); return; } await gameOver(); return 'stop'; } },
    shop: c => shop(c.items || []),
    inn: c => inn(c.price || 0),
    tavern: () => tavern(),
    sw: c => { st.sw[c.n] = !!c.on; refresh(); },
    self: (c, e) => { if (e) st.self[skey(e, c.k)] = !!c.on; refresh(); },
    hp: async c => { const L = c.a ? st.party.filter(m => m.a === c.a) : st.party, k = c.k === 'mp' ? 'mp' : 'hp', n = c.n | 0; for (const m of L) { const s = stat(m); m[k] = Math.max(k === 'hp' && !c.kill && m.hp > 0 ? 1 : 0, Math.min(s[k], m[k] + n)); } if (n > 0) { AU.se('heal'); flashA = 0.3; } else if (n < 0) { AU.se('hit'); shakeT = 0.25; } if (st.party.length && st.party.every(m => m.hp <= 0)) { await gameOver(); return 'stop'; } },
    stat: async c => { const L = c.a ? st.party.filter(m => m.a === c.a) : st.party, k = c.k || 'atk', n = c.n | 0, NM = { hp: 'さいだい' + TM('hp'), mp: 'さいだい' + TM('mp'), atk: TM('atk'), def: TM('def'), spd: TM('spd'), mat: TM('mat'), mdf: TM('mdf') }; for (const m of L) { m.bn = m.bn || {}; const a = stat(m); m.bn[k] = (m.bn[k] | 0) + n; const b = stat(m); if (k === 'hp' || k === 'mp') m[k] = Math.max(k === 'hp' && m.hp > 0 ? 1 : 0, Math.min(b[k], m[k] + b[k] - a[k])); if (c.show !== false && n) { AU.se(n > 0 ? 'lvup' : 'buzz'); await message(`${b.name}の ${NM[k]}が ${Math.abs(n)} ${n > 0 ? 'あがった！' : 'さがった…'}`); } } },
    anim: async (c, e) => { const tg = c.who === 'player' ? pl : c.who && c.who.startsWith('ev:') ? evs.find(x => x.ev.id === c.who.slice(3)) : e; if (!tg || !c.fx) return; const im = fxImg(c.fx); if (!im.complete) await new Promise(ok => { im.addEventListener('load', ok, { once: true }); im.addEventListener('error', ok, { once: true }); setTimeout(ok, 2000); }); mapFx.push({ tg, im, t0: performance.now(), sz: c.big ? 64 : 40 }); if (c.snd !== false) AU.se(fxSE(c.fx)); if (c.wait !== false) await sleep(900); },
    evpos: (c, e) => { const tg = c.who === 'player' ? pl : c.who && c.who.startsWith('ev:') ? evs.find(x => x.ev.id === c.who.slice(3)) : e; if (!tg) return; let x = c.x | 0, y = c.y | 0; if (c.how === 'front') { x = pl.x + DX[pl.dir]; y = pl.y + DY[pl.dir]; } if (x < 0 || y < 0 || x >= map.w || y >= map.h) return; tg.x = x; tg.y = y; tg.moving = false; tg.mv = 0; if (tg === pl) { st.x = x; st.y = y; } if (c.dir !== '' && c.dir != null) { tg.dir = +c.dir; if (tg === pl) st.dir = +c.dir; } },
    tint: c => { st.tint = c.k || 'normal'; },
    weather: c => { st.weather = c.k || 'none'; },
    board: async (c, e) => {
      const L = (P.reqs || []).filter(r => !(c.rs || []).length || c.rs.includes(r.id)); if (!L.length) { await message('いまは 依頼が ない。'); return; }
      const R = st.reqs || (st.reqs = {}), ttl = c.title || '依頼の けいじばん';
      for (;;) {
        const i = await choose(L.map(r => { const s = reqSt(r); return { t: { ready: '❗ ', on: '・', done: '✓ ', new: '　' }[s] + (isWanted(r) ? '🎯' : '') + r.name, r: s === 'ready' ? 'ほうこく' : s === 'on' ? reqProg(r) : s === 'done' ? 'おわり' : isWanted(r) ? `${r.gold | 0}${GN()}` : '', h: r.desc || reqGoal(r) }; }), { x: 12, y: 30, w: 216, title: ttl, rows: 6, help: true }); if (i < 0) return;
        const r = L[i], s = reqSt(r);
        if (s === 'done') { await message(`「${r.name}」は もう おわった 依頼だ。`); continue; }
        if (s === 'on') { await message(`「${r.name}」\n${reqGoal(r)}  (いま ${reqProg(r)})`); continue; }
        if (s === 'new') { const pu = isWanted(r) ? poster(r) : null; if (pu) UI.push(pu); const yes = await askYN(pu ? `「${r.name}」\n${r.desc || reqGoal(r)}\nこの 手配書を うけますか？` : `「${r.name}」\n${reqGoal(r)}\nごほうび: ${reqRw(r)}`); if (pu) rmUI(pu); if (!yes) continue;
          R[r.id] = { s: 'on', k0: (st.book || {})[r.en] | 0, c: R[r.id] ? R[r.id].c | 0 : 0 }; const Q = st.quests || (st.quests = []); let q = Q.find(x => x.n === r.name);
          if (q) { q.done = false; q.rq = r.id; } else Q.push(q = { n: r.name, d: (r.desc ? r.desc + '\n' : '') + reqGoal(r), done: false, rq: r.id }); if (e && map) q.from = { map: map.id, x: e.x, y: e.y }; AU.se('item'); await message(`📜 依頼「${r.name}」を うけた！`); if (r.wsym) { spawnWanted(pl.x, pl.y); refresh(); } continue; }
        // ほうこく
        if (r.c === 'item' && r.take !== false) st.items[r.it] = Math.max(0, (st.items[r.it] | 0) - Math.max(1, r.n | 0));
        R[r.id].s = 'done'; R[r.id].c = (R[r.id].c | 0) + 1; const q = (st.quests || []).find(x => x.n === r.name); if (q) q.done = true;
        await reqGive(r);
      }
    },
    quest: async c => {
      const n = (c.name || '').trim(); if (!n) return; const Q = st.quests || (st.quests = []); let q = Q.find(x => x.n === n);
      if (c.op === 'del') { st.quests = Q.filter(x => x.n !== n); return; }
      if (c.op === 'done') { if (q && q.done) return; if (!q) Q.push(q = { n, d: '' }); q.done = true; if (c.show !== false) { AU.se('lvup'); await message(`🎉 クエスト「${n}」 たっせい！`); } return; }
      if (q) return; Q.push({ n, d: c.desc || '', done: false, ...(c.navi && c.map ? { to: { map: c.map, x: c.x | 0, y: c.y | 0 } } : {}) }); if (c.navi && c.map && !st.navi) st.navi = n; if (c.show !== false) { AU.se('item'); await message(`📜 クエスト「${n}」を うけた！`); }
    },
    timer: c => { st.timer = c.k === 'stop' ? null : { t: Math.max(1, c.t | 0), sw: c.sw | 0 }; },
    join: async c => { const a = A(c.a); if (!a) return; const n = [...st.party, ...RES()].filter(m => m.a === c.a).length;
      if (c.a[0] === '@' ? n >= Math.max(1, a.mon.jmax | 0) : n > 0) return; await addMember(c.a, c.lv || (c.a[0] === '@' ? a.lv : 0), a.name); },
    craft: async c => craft(c.ids),
    mini: async c => { st.miniOff = !c.on; },
    cook: async c => craft(c.ids, c),
    fish: async c => fish(c),
    hilo: async c => hilo(c),
    arena: async c => arena(c),
    warpreg: async c => { const W0 = st.warps || (st.warps = []), n = c.n || map.name, o = { n, map: map.id, x: st.x, y: st.y }, i = W0.findIndex(w => w.n === n); if (i >= 0) W0[i] = o; else W0.push(o); },
    warp: async c => { await warpMenu(); warpFlag = false; },
    awake: async c => { const L = [...st.party, ...RES()].filter(m => !c.a || m.a === c.a), inP = new Set(st.party);
      for (const m of L) { const b0 = stat(m);
        if (c.undo) delete m.aw;
        else { m.aw = { ...(m.aw || {}) }; if (c.name) m.aw.name = c.name; if (c.face) m.aw.face = c.face; if (c.spr && c.spr !== 'none') m.aw.spr = c.spr;
          if (c.tocls) { m.cls = c.tocls; eqOf(m).forEach((id, i) => { const it = IT(id); if (it && !it.curse && !canEquip(P, { cats: catsOf(m), wts: wtsOf(m) }, m.a, it)) { st.items[id] = (st.items[id] || 0) + 1; m.eq[i] = ''; } }); }
          m.bn = m.bn || {}; ['hp', 'mp', 'atk', 'def', 'spd', 'mat', 'mdf'].forEach(k => { if (c[k]) m.bn[k] = (m.bn[k] | 0) + (c[k] | 0); });
          (c.sks || []).forEach(id => { if (!(m.xsk || []).includes(id)) m.xsk = [...(m.xsk || []), id]; }); }
        const s = stat(m); if (c.heal) { m.hp = s.hp; m.mp = s.mp; } else { m.hp = Math.max(m.hp > 0 ? 1 : 0, Math.min(s.hp, m.hp + Math.max(0, s.hp - b0.hp))); m.mp = Math.min(s.mp, m.mp + Math.max(0, s.mp - b0.mp)); }
        refresh();
        if (c.show !== false && inP.has(m)) { flashA = 1; AU.se('lvup'); await sleep(450); const t = c.text || (c.undo ? '{まえの名前}は もとの すがたに もどった。' : b0.name === s.name ? '{名前}は 覚醒した！' : '{まえの名前}は {名前}に 覚醒した！'); await message(t.replace(/\{まえの名前\}/g, b0.name).replace(/\{名前\}/g, s.name)); }
      } refresh(); },
    job: async c => { const L = [...st.party, ...RES()].filter(m => !c.a || m.a === c.a); for (const m of L) { m.cls = c.cls || ''; if (c.reset) { m.lv = 1; m.exp = expFor(1, m); }
        eqOf(m).forEach((id, i) => { const it = IT(id); if (it && !it.curse && !canEquip(P, { cats: catsOf(m), wts: wtsOf(m) }, m.a, it)) { st.items[id] = (st.items[id] || 0) + 1; m.eq[i] = ''; } }); const s = stat(m); m.hp = Math.min(m.hp, s.hp); m.mp = Math.min(m.mp, s.mp); } refresh(); },
    uncurse: async c => { let n = 0; for (const m of [...st.party, ...RES()].filter(m => !c.a || m.a === c.a)) eqOf(m).forEach((id, i) => { const it = IT(id); if (it && it.curse) { if (!c.lose) st.items[id] = (st.items[id] || 0) + 1; m.eq[i] = ''; n++; } }); if (n) AU.se('heal'); },
    leave: async c => { const ri = RES().findIndex(m => m.a === c.a); if (ri >= 0) { const n = stat(RES()[ri]).name; RES().splice(ri, 1); return message(`${n}が パーティから はなれた`); } const i = st.party.findIndex(m => m.a === c.a); if (i > 0 || (i === 0 && st.party.length > 1)) { const n = stat(st.party[i]).name; st.party.splice(i, 1); await message(`${n}が パーティから はなれた`); } },
    heal: async () => { [...st.party, ...RES()].forEach(m => { const s = stat(m); m.hp = s.hp; m.mp = s.mp; }); AU.se('heal'); flashA = 0.5; },
    if: async (c, e) => { let ok = false; if (c.k === 'item') ok = (st.items[c.id] || 0) > 0; else if (c.k === 'var') { const x = V()[c.vn] | 0, y = c.val | 0; ok = { eq: x === y, ne: x !== y, ge: x >= y, le: x <= y, gt: x > y, lt: x < y }[c.cmp || 'eq']; } else if (c.k === 'self') ok = !!(e && st.self[skey(e, c.sk)]) === (c.on !== false); else if (c.k === 'timer') ok = !!st.timer; else if (c.k === 'rand') ok = Math.random() * 100 < (c.pct | 0); else if (c.k === 'dir') ok = pl.dir === (c.dir | 0); else if (c.k === 'gold') ok = st.gold >= (c.n || 0); else if (c.k === 'party') ok = st.party.some(m => m.a === c.a) || RES().some(m => m.a === c.a); else if (c.k === 'quest') { const q = (st.quests || []).find(x => x.n === (c.qn || '').trim()); ok = c.qs === 'none' ? !q : c.qs === 'doing' ? !!q && !q.done : !!q && !!q.done; } else ok = !!st.sw[c.n] === (c.on !== false); return run((c.br || [])[ok ? 0 : 1], e); },
    se: c => AU.se(c.s),
    bgm: c => AU.bgm(c.s),
    wait: c => sleep((c.t || 1) * 1000),
    erase: (c, e) => { if (e) e.gone = true; },
    wantedB: async (c, e) => { const r = RQ(c.id); if (e) e.gone = true; if (!r || !EN(r.en)) return; if ((await wFight(r, (map.enc || {}).bbg || map.bbg)) === 'lose') { await gameOver(); return 'stop'; } },
    face: (c, e) => { if (e && e.pg) e.dir = +c.dir; },
    flash: async () => { flashA = 1; AU.se('magic'); await sleep(300); },
    shake: async () => { shakeT = 0.5; AU.se('crit'); await sleep(500); },
    save: async () => { if (P.saveFast || (await askYN('セーブしますか？'))) await saveMenu(); },
    end: async c => { await ending(c.text); return 'stop'; },
    gameover: async () => { await gameOver(); return 'stop'; },
  };

  /* ---------- 画面のまど ---------- */
  const rmUI = u => { const i = UI.indexOf(u); if (i >= 0) UI.splice(i, 1); };
  const FONT = s => `${s}px "DotGothic16", "Hiragino Maru Gothic ProN", monospace`;
  // サイドビュー戦闘の まど: 青い グラデーションと 白い ふち
  const blueBox = (c, x, y, w, h) => { const g = c.createLinearGradient(0, y, 0, y + h); g.addColorStop(0, 'rgba(52,76,196,.96)'); g.addColorStop(1, 'rgba(14,20,92,.96)'); c.fillStyle = g; rr(c, x, y, w, h, 3); c.fill(); c.strokeStyle = '#f0f0ff'; c.lineWidth = 1.4; rr(c, x + 1.2, y + 1.2, w - 2.4, h - 2.4, 2.4); c.stroke(); c.strokeStyle = 'rgba(150,170,255,.55)'; c.lineWidth = 0.8; rr(c, x + 3, y + 3, w - 6, h - 6, 1.6); c.stroke(); };
  const winBox = (c, x, y, w, h) => { if (mode === 'battle' && B && SIDE()) return blueBox(c, x, y, w, h); const th = WTC[P.winTheme] || WTC.blue, a = P.winA > 0 ? Math.min(100, P.winA) / 100 : 0.92, sq = !!P.winSq; c.fillStyle = `rgba(${th[0]},${a})`; rr(c, x, y, w, h, sq ? 0.01 : 3); c.fill(); c.strokeStyle = th[1]; c.lineWidth = 1.1; rr(c, x + 1.2, y + 1.2, w - 2.4, h - 2.4, sq ? 0.01 : 2.4); c.stroke(); if (P.winTheme === 'gold' || P.winTheme === 'wood') { c.globalAlpha *= 0.5; c.lineWidth = 0.8; rr(c, x + 3.2, y + 3.2, w - 6.4, h - 6.4, sq ? 0.01 : 1.6); c.stroke(); c.globalAlpha /= 0.5; } };
  const rr = (c, x, y, w, h, r) => { c.beginPath(); c.moveTo(x + r, y); c.arcTo(x + w, y, x + w, y + h, r); c.arcTo(x + w, y + h, x, y + h, r); c.arcTo(x, y + h, x, y, r); c.arcTo(x, y, x + w, y, r); c.closePath(); };
  const tx0 = (c, s, x, y, col = '#ffffff', size = 10, al = 'left') => { c.font = FONT(size); c.fillStyle = col; c.textAlign = al; c.textBaseline = 'top'; c.fillText(s, x, y); };
  // アイコン入りの 文字: アイコンは 文字の 高さ +1 の 四角で 描く
  const hasIc = s => /[\uE000-\uE0FF]/.test(s);
  const mw = (s, size = 10) => { s = String(s); if (!hasIc(s)) { cx.font = FONT(size); return cx.measureText(s).width; } let w = 0, buf = ''; cx.font = FONT(size); for (const ch of s) { if (icOf(ch)) { w += cx.measureText(buf).width + size + 2; buf = ''; } else buf += ch; } return w + cx.measureText(buf).width; };
  const tx = (c, s, x, y, col = '#ffffff', size = 10, al = 'left') => {
    s = String(s); if (!hasIc(s)) return tx0(c, s, x, y, col, size, al);
    let xx = al === 'right' ? x - mw(s, size) : al === 'center' ? x - mw(s, size) / 2 : x, buf = '';
    const flush = () => { if (!buf) return; tx0(c, buf, xx, y, col, size); c.font = FONT(size); xx += c.measureText(buf).width; buf = ''; };
    for (const ch of s) { const k = icOf(ch); if (!k) { buf += ch; continue; } flush(); const im = iconImg(k, P); if (im) { const sm = c.imageSmoothingEnabled; c.imageSmoothingEnabled = true; c.drawImage(im, xx + 0.5, y - 1, size + 1, size + 1); c.imageSmoothingEnabled = sm; } xx += size + 2; }
    flush();
  };
  const wrap = (s, maxW, size = 10) => { cx.font = FONT(size); const out = []; String(s).split('\n').forEach(par => { let line = ''; for (const ch of par) { if (mw(line + ch, size) > maxW && line && !'、。，．！？!?」』）)ー…っゃゅょぁぃぅぇぉ'.includes(ch)) { out.push(line); line = ch; } else line += ch; } out.push(line); }); return out; };
  // 表情の マーク (表情の 絵が ない 顔や、顔なしの とき)
  const drawEmote = (c, k, x, y) => {
    if (!k) return; const b = Math.round(Math.sin(t * 6) * 1.2); y += b;
    const R2 = (xx, yy, w, h, col) => { c.fillStyle = col; c.fillRect(x + xx * 2, y + yy * 2, w * 2, h * 2); };
    if (k === 'anger') { const L = [[0, 0], [7, 0], [0, 7], [7, 7]]; for (const [ax, ay] of L) { R2(ax + (ax ? 0 : 2), ay + 2, 3, 1, '#ff3a3a'); R2(ax + (ax ? 0 : 2), ay + (ay ? 0 : 2), 1, 3, '#ff3a3a'); } return; }
    if (k === 'tear' || k === 'sweat') { const col = k === 'tear' ? '#4aa8ff' : '#9ad8ff'; R2(2, 0, 1, 1, col); R2(1, 1, 3, 2, col); R2(0, 3, 5, 3, col); R2(1, 6, 3, 1, col); R2(1, 3, 1, 2, '#ffffff'); if (k === 'sweat') { R2(7, 4, 1, 1, col); R2(6, 5, 3, 2, col); } return; }
    if (k === 'blush') { for (const ox of [0, 8]) { R2(ox, 2, 5, 2, '#ff8ab0'); R2(ox + 1, 1, 3, 4, '#ff8ab0'); } return; }
    tx(c, k, x + 8, y - 2, k === '！' ? '#ffe680' : '#ffffff', 15, 'center');
  };
  const showMsg = (text, name, waitless, face, emote) => {
    const fi = face || null, lines = wrap(text, fi ? W - 74 : W - 28), pages = []; for (let i = 0; i < lines.length; i += 3) pages.push(lines.slice(i, i + 3));
    const u = { type: 'msg', name, fi, pages, pg: 0, t0: performance.now(), full: !!waitless, waitless: !!waitless, emote };
    u.read = !P.noSkip && !!text && readSet.has(hashT(String(text)));
    if (!P.noLog && text) { const lt = String(text), last = msgLog[msgLog.length - 1]; if (!last || last.t !== lt || last.n !== (name || '')) { msgLog.push({ n: name || '', t: lt }); if (msgLog.length > 100) msgLog.shift(); } }
    u.draw = c => {
      const y = H - 54; winBox(c, 4, y, W - 8, 50);
      if (u.name) { c.font = FONT(9); const w = c.measureText(u.name).width + 12; winBox(c, 8, y - 15, w, 16); tx(c, u.name, 14, y - 12, '#ffe680', 9); }
      const p = u.pages[u.pg] || [], all = [...p.join('')]; let n = u.full ? 1e9 : (GO.msg === 3 ? 1e9 : Math.floor((performance.now() - u.t0) / (fast ? 7 : [48, 28, 12][GO.msg] || 28)));
      if (n >= all.length) u.full = true;
      if (u.emote) { if (u.fi) drawEmote(c, u.emote, 36, y - 6); else drawEmote(c, u.emote, W - 34, y - 20); }
      const ox = u.fi ? 58 : 12; if (u.fi) { c.save(); c.imageSmoothingEnabled = true; c.drawImage(u.fi, 9, y + 4, 42, 42); c.restore(); c.strokeStyle = 'rgba(255,255,255,.7)'; c.lineWidth = 1; c.strokeRect(9.5, y + 4.5, 41, 41); }
      p.forEach((l, i) => { const s = [...l].slice(0, Math.max(0, n)).join(''); n -= [...l].length; tx(c, s, ox, y + 7 + i * 13); });
      if (u.full && !u.waitless && Math.floor(t * 3) % 2) tx(c, '▼', W - 18, y + 38, '#ffffff', 8);
      // 会話の オート送り: 文字が でおわって すこし まったら つぎへ
      if (skipOn() && u.read && !u.waitless && !logU && UI[UI.length - 1] === u && waiters.length) { const now = performance.now(); u.full = true; if (now - (u.skT || 0) > 70) { u.skT = now; waiters.shift()[0]('a'); } }
      else if (amsgOn() && u.full && !u.waitless && !logU && UI[UI.length - 1] === u && waiters.length) { const now = performance.now(); if (!u.fullT) u.fullT = now; else if (now - u.fullT > spdMs(900 + all.length * 45)) { u.fullT = 0; waiters.shift()[0]('a'); } } else if (!u.full) u.fullT = 0;
    };
    UI.push(u);
    u.done = waitless ? Promise.resolve() : (async () => { for (;;) { const k = await key(); if (k !== 'a' && k !== 'b') continue; if (!u.full) { u.full = true; continue; } if (u.pg < u.pages.length - 1) { u.pg++; u.full = false; u.t0 = performance.now(); AU.se('cursor'); continue; } return; } })();
    return u;
  };
  const message = async (text, name, face, emote) => { const u = showMsg(text, name, false, face, emote); await u.done; rmUI(u); readAdd(text); };
  // 選ぶまど
  const choose = async (items, o = {}) => {
    const its = items.map(x => (typeof x === 'string' ? { t: x } : x)), cols = o.cols || 1, base = o.rows || 7;
    // たて長の 画面では 行を 高く・文字を 大きく (指で さわりやすく)
    const RH = o.compact ? (H > H0 ? 15 : 12) : H > H0 ? 18 : 13, FS = o.compact ? 10 : H > H0 ? 11 : 10, PADY = (RH - 13) / 2;
    // たて長の 画面では、上から ひらく リストの 行を ふやして 一度に たくさん 見せる
    let mr = base; if (H > H0 && !o.up && Math.ceil(its.length / cols) > base) { const y0 = o.y != null ? o.y : 4; mr = Math.max(base, Math.min(24, Math.floor((H - y0 - (o.help ? 32 : 8) - (o.resv | 0) - 10) / RH))); }
    const rows = Math.min(Math.ceil(its.length / cols), mr);
    const u = { type: 'choose', sel: Math.min(o.sel || 0, its.length - 1), off: 0 };
    cx.font = FONT(FS); const io = its.some(x => x.ic) ? 13 : 0, w = Math.min(W - 8, o.w || Math.max(...its.map(x => mw(x.t) + (x.r ? mw(x.r) + 16 : 0))) + 26 + io), h = rows * RH + 10;
    const x = o.alignR ? (o.x != null ? o.x : W - 4) - w : (o.x != null ? o.x : 4), y = o.up ? (o.y != null ? o.y : H - 4) - h : (o.y != null ? o.y : 4);
    u.draw = c => {
      if (o.title) { winBox(c, x, y - 17, w, 17); tx(c, o.title, x + 8, y - 13, '#ffe680', 9); }
      winBox(c, x, y, w, h);
      const sr = Math.floor(u.sel / cols); if (sr < u.off) u.off = sr; if (sr >= u.off + rows) u.off = sr - rows + 1;
      const cw = (w - 4) / cols;
      for (let r = 0; r < rows; r++) for (let q = 0; q < cols; q++) { const idx = (u.off + r) * cols + q, it = its[idx]; if (!it) break; const yy = y + 5 + r * RH + PADY, xx = x + q * cw; if (u.fl && idx === u.sel && performance.now() - u.fl < 260) { c.fillStyle = 'rgba(255,230,120,0.35)'; c.fillRect(xx + 3, y + 4 + r * RH, cw - 2, RH); } const col = it.dis ? '#7a7f99' : '#ffffff'; const im = io && iconImg(it.ic, P); if (im) { const sm = c.imageSmoothingEnabled; c.imageSmoothingEnabled = true; c.globalAlpha = it.dis ? 0.5 : 1; c.drawImage(im, xx + 15, yy - 1, 11, 11); c.globalAlpha = 1; c.imageSmoothingEnabled = sm; } tx(c, it.t, xx + 16 + io, yy, col, FS); if (it.r) tx(c, it.r, xx + cw - 6, yy, col, FS, 'right'); if (idx === u.sel && (Math.floor(t * 3) % 3 || o.still)) tx(c, '▶', xx + 5, yy, '#ffffff', 9); }
      const nr = Math.ceil(its.length / cols); if (u.off > 0) tx(c, '▲', x + w / 2, y - 2, '#ffffff', 7, 'center'); if (u.off + rows < nr) tx(c, '▼', x + w / 2, y + h - 7, '#ffffff', 7, 'center');
      if (o.help && its[u.sel] && its[u.sel].h) { winBox(c, 4, H - 26, W - 8, 22); tx(c, its[u.sel].h, 12, H - 20, '#ffffff', 9); }
      if (o.panel) o.panel(c, u.sel, x + w + 4, y, y + h);   // y = リストの 上 / y + h = リストの 下   // えらんで いる ものの くわしい 情報 (リストの 右に)
    };
    // タッチ: どの 行を さわったか (-2 = まどの そと)
    u.hit = (px, py) => { if (o.panelHit && o.panelHit(px, py)) return -3; if (px < x || px > x + w || py < y || py > y + h) return -2; const r = Math.floor((py - y - 4) / RH), q = Math.floor((px - x - 2) / ((w - 4) / cols)); if (r < 0 || r >= rows) return -1; const idx = (u.off + r) * cols + Math.max(0, Math.min(cols - 1, q)); return idx < its.length ? idx : -1; };
    UI.push(u);
    try {
      for (;;) {
        const k = await key();
        if (k === 'up') { u.sel = cols > 1 ? (u.sel - cols + its.length * cols) % (Math.ceil(its.length / cols) * cols) : (u.sel + its.length - 1) % its.length; if (u.sel >= its.length) u.sel = its.length - 1; AU.se('cursor'); }
        else if (k === 'down') { u.sel = cols > 1 ? (u.sel + cols) % (Math.ceil(its.length / cols) * cols) : (u.sel + 1) % its.length; if (u.sel >= its.length) u.sel = cols > 1 ? u.sel % cols : 0; AU.se('cursor'); }
        else if (o.onLR && (k === 'left' || k === 'right')) { o.onLR(k === 'left' ? -1 : 1, u.sel); AU.se('cursor'); }
        else if (cols > 1 && (k === 'left' || k === 'right')) { u.sel = k === 'left' ? (u.sel + its.length - 1) % its.length : (u.sel + 1) % its.length; AU.se('cursor'); }
        else if (k === 'a') { if (its[u.sel].dis) { AU.se('buzz'); continue; } AU.se('ok'); return u.sel; }
        else if (k === 'b' && o.cancel !== false) { AU.se('cancel'); return -1; }
      }
    } finally { rmUI(u); }
  };
  // 数を 入れる まど: 上下で 数字・左右で けた・決定で おわり
  const numInput = async d => {
    const digs = Array(d).fill(0), u = { sel: d - 1 }, w = d * 14 + 20, x = (W - w) / 2, y = H - 92;
    u.draw = c => { winBox(c, x, y, w, 30); digs.forEach((n, i) => { const xx = x + 10 + i * 14; tx(c, String(n), xx + 7, y + 10, '#ffffff', 12, 'center'); if (i === u.sel) { tx(c, '▲', xx + 7, y + 1, '#ffe680', 7, 'center'); tx(c, '▼', xx + 7, y + 23, '#ffe680', 7, 'center'); } }); };
    UI.push(u);
    try { for (;;) { const k = await key(); if (k === 'up') digs[u.sel] = (digs[u.sel] + 1) % 10; else if (k === 'down') digs[u.sel] = (digs[u.sel] + 9) % 10; else if (k === 'left') u.sel = Math.max(0, u.sel - 1); else if (k === 'right') u.sel = Math.min(d - 1, u.sel + 1); else if (k === 'a') { AU.se('ok'); break; } else continue; AU.se('cursor'); } }
    finally { rmUI(u); }
    return parseInt(digs.join(''), 10) || 0;
  };
  const askYN = async q => { const w = showMsg(q, '', true); const i = await choose(['はい', 'いいえ'], { alignR: true, x: W - 8, up: true, y: H - 58 }); rmUI(w); return i === 0; };
  // ステータスの 名前: TM('atk') → 「こうげき」 (「設定」で かえた 名前)。TS1 は 1文字の みじかい 名前
  const TDEF = Object.fromEntries(TERMS), TM = k => String((P.terms || {})[k] || '').trim() || TDEF[k];
  const TS1 = k => { const c = String((P.terms || {})[k] || '').trim(); return c ? [...c][0] : { atk: '攻', def: '守', spd: '速', mat: '魔', mdf: '魔守', lv: 'L' }[k]; };
  const CDEF = Object.fromEntries(CMDN), CN = k => String((P.cmdN || {})[k] || '').trim() || CDEF[k];
  const GN = () => String((P.terms || {}).gold || '').trim() || 'ゴールド';
  const goldWin = () => { const o = { y: 4 }; o.draw = c => { winBox(c, W - 84, o.y, 80, 20); tx(c, `${st.gold} ${TM('gold')}`, W - 12, o.y + 5, '#ffe680', 10, 'right'); }; return o; };
  // 戦闘の 仲間の まど: 1人の ときは せまくして まんなかに おく。ひろい ときは 顔も のせる
  const pwLay = (n, top) => top && n === 1 ? { w: Math.min(W - 8, 150), x0: (W - Math.min(W - 8, 150)) / 2 } : { w: (W - 8) / Math.max(1, n), x0: 4 };
  const partyWin = (top) => { const o = { hi: -1, pw: 1 }; o.draw = c => { if (top && B && SIDE()) return drawSideStat(c, o.hi); const n = st.party.length, { w, x0 } = pwLay(n, top), y0 = top ? 4 : H - 46, hh = top ? 38 : 42, lh = top ? 11 : 12; st.party.forEach((m, i) => { const s = stat(m), xb = x0 + i * w;
    const fi = top ? (s.mon ? enemyCv(s.mon, P) : faceImg(s.face || (s.spr && s.spr.startsWith('pc:') ? s.spr : ''), P)) : null, fbg = !!fi && w < 50, fw = !fi ? 0 : fbg || w >= 96 ? hh - 8 : w >= 70 ? 24 : 18, sh = fi && !fbg ? fw + 3 : 0, x = xb + sh, wf = w - sh; winBox(c, xb, y0, w - 2, hh); if (i === o.hi) { c.strokeStyle = '#ffe680'; c.lineWidth = 1.5; rr(c, xb + 1, y0 + 1, w - 4, hh - 2, 2); c.stroke(); } if (fi && fbg) { c.save(); c.imageSmoothingEnabled = true; c.globalAlpha = m.hp <= 0 ? 0.15 : 0.35; c.drawImage(fi, xb + w - 5 - fw, y0 + 4, fw, fw); c.restore(); } else if (fi) { c.save(); c.imageSmoothingEnabled = true; if (m.hp <= 0) c.globalAlpha = 0.4; c.drawImage(fi, xb + 4, y0 + 4, fw, fw); c.restore(); c.strokeStyle = 'rgba(255,255,255,.5)'; c.lineWidth = 1; c.strokeRect(xb + 4, y0 + 4, fw, fw); } const dead = m.hp <= 0, nar = n > 4; c.save(); c.beginPath(); c.rect(x + 2, y0, wf - 6, hh); c.clip(); tx(c, s.name, x + 5, y0 + 4, dead ? '#ff7a7a' : '#ffffff', nar ? 8 : 9); c.restore(); tx(c, `${TM('hp')}${m.hp}`, x + 5, y0 + 4 + lh, dead ? '#ff7a7a' : m.hp < s.hp / 4 ? '#ffd23a' : '#ffffff', 9); tx(c, `${TM('mp')}${m.mp}`, x + 5, y0 + 4 + lh * 2, '#ffffff', 9); if (!nar && wf >= 48) tx(c, `${TS1('lv')}${m.lv}`, x + wf - 7, y0 + 4, '#a8b0d8', 8, 'right'); if (m.hp > 0) { const L = B ? stIcons(m) : m.ail ? [allAils(P).find(z => z[0] === m.ail.k)].filter(Boolean) : []; if (L.length) drawIcons(c, L, x + wf - 6, y0 + 3 + lh * 2, 'right'); } const bo = B && B.bf && B.bf.get(m); if (bo && m.hp > 0) { let bx2 = x + wf - 7; for (const k of ['spd', 'mdf', 'mat', 'def', 'atk']) if (bo[k]) { const up = bo[k].n > 0, t2 = TS1(k) + (up ? '↑' : '↓'); tx(c, t2, bx2, y0 + 4 + lh, up ? '#ff9a7a' : '#7ab0ff', 8, 'right'); bx2 -= 17; } } }); }; return o; };

  const pickMember = async (title, o = {}) => { const i = await choose(st.party.map(m => { const s = stat(m); return { t: s.name, r: o.rf ? o.rf(m) : `${TM('hp')}${m.hp}/${s.hp}`, dis: o.alive && m.hp <= 0 }; }), { title, x: 4, y: 24, sel: o.sel, w: o.rf ? 196 : undefined }); return i; };

  /* ---------- メニュー ---------- */
  // ならびかえ: パーティの 2人を えらんで いれかえる
  // ならびかえ: パーティの じゅんばんを かえる。あずけている なかま (酒場) とも いれかえ・くわえる・あずける が できる
  const orderMenu = async () => {
    for (;;) {
      const R = RES(), all = [...st.party, ...R], np = st.party.length;
      if (all.length < 2) { await message('ならびかえる なかまが いない。'); return; }
      // 右に 能力・装備・技 (左右 / タップで きりかえ)。「控」は あずけている なかま
      const lab = (m, i) => i < np ? `${i + 1}. ${stat(m).name}` : `控 ${stat(m).name}`;
      const a = await pickWithStat(all, R.length ? 'ならびかえ: 1人め (控 = ひかえ)' : 'ならびかえ: 1人めを えらぶ', { labels: all.map(lab) }); if (a < 0) return;
      const ex = a >= np ? (np < PMAX(P) ? 'パーティに くわえる' : '') : (np > 1 && R.length < RMAX(P) ? 'ひかえに まわす' : '');
      const L2 = all.map((m, i) => (i === a ? '★' : '') + lab(m, i));
      const b = await pickWithStat(all, 'だれと いれかえる？', { labels: L2, extra: ex ? ['➜ ' + ex] : [], sel: a }); if (b < 0 || b === a) continue;
      if (b === all.length) { if (a >= np) st.party.push(R.splice(a - np, 1)[0]); else R.push(st.party.splice(a, 1)[0]); AU.se('ok'); continue; }
      const at = i => i < np ? [st.party, i] : [R, i - np], [la, ia] = at(a), [lb, ib] = at(b); [la[ia], lb[ib]] = [lb[ib], la[ia]]; AU.se('ok');
    }
  };
  // なかまの 能力・装備・おぼえた 技を 小さな まどに 出す (酒場で えらぶ とき。左右 / タップで ページを かえる)
  const PANEL_PG = ['能力', '装備', '技'];
  const memPanel = (c, m, x, y, w, pg = 0) => {
    if (!m) return; const s = stat(m), cl = clsOf(m), lh = 10, ROWS = Math.max(8, Math.min(11, Math.floor((H - y - 6 - 42) / lh)));
    let R, cols = 1;
    if (pg === 1) { const E = eqOf(m); R = slotsM(m).map((sl, i) => [sl.n || '?', IT(E[i]) ? IT(E[i]).name : 'なし']); }
    else if (pg === 2) { const K = skillsOf(m); R = K.length ? K.map(k => [k.name, k.mp ? `${k.mp}${TM('mp')}` : '']) : [['おぼえた 技は ない', '']]; if (R.length > ROWS) { cols = 2; R = R.map(r => [r[0], '']); } }
    else R = [[TM('lv'), m.lv], ...(cl ? [['職業', cl.name]] : []), [TM('hp'), `${m.hp} / ${s.hp}`], [TM('mp'), `${m.mp} / ${s.mp}`], [TM('atk'), s.atk], [TM('def'), s.def], [TM('mat'), s.mat], [TM('mdf'), s.mdf], [TM('spd'), s.spd]];
    const per = ROWS * cols, more = R.length - per; if (more > 0) { R = R.slice(0, per - 1); R.push([`ほか ${more + 1}個`, '']); }
    const h = 30 + ROWS * lh + 12; winBox(c, x, y, w, h);
    const fi = s.mon ? enemyCv(s.mon, P) : faceImg(s.face || (s.spr && s.spr.startsWith('pc:') ? s.spr : ''), P);
    if (fi) { c.save(); c.imageSmoothingEnabled = true; c.drawImage(fi, x + 6, y + 4, 20, 20); c.restore(); c.strokeStyle = '#ffffff'; c.lineWidth = 1; c.strokeRect(x + 6, y + 4, 20, 20); } else drawSprite(c, s.spr, x + 8, y + 6, 0, 0, P);
    tx(c, s.name, x + 30, y + 10, '#ffe680', 10);
    const cw = (w - 12) / cols;
    R.forEach(([a, b], i) => { const col = Math.floor(i / ROWS), row = i % ROWS, xx = x + 8 + col * cw, yy = y + 30 + row * lh; const lab = pg ? '#ffffff' : '#a8b0d8'; if (pg === 1) { tx(c, a, xx, yy, '#a8b0d8', 8); tx(c, String(b), x + w - 8, yy, '#ffffff', 8, 'right'); } else { tx(c, String(a), xx, yy, lab, 8); if (b !== '') tx(c, String(b), x + w - 8, yy, pg ? '#a8b0d8' : '#ffffff', 8, 'right'); } });
    // ページの 見出し: ◀ 能力 ・ 装備 ・ 技 ▶
    const fy = y + h - 11; tx(c, '◀', x + 6, fy, '#ffe680', 8); tx(c, '▶', x + w - 6, fy, '#ffe680', 8, 'right');
    const seg = (w - 28) / PANEL_PG.length; PANEL_PG.forEach((n, i) => tx(c, n, x + 14 + seg * i + seg / 2, fy, i === pg ? '#ffe680' : '#7a7f99', 8, 'center'));
    return h;
  };
  // なかまを えらぶ リスト + 右に 能力 (左右で 装備・技に きりかえ)
  // o.labels: リストの 文字 (なければ 名前) / o.extra: 下に 足す 項目 / o.sel: はじめの カーソル
  let panelPg = 0;
  const pickWithStat = async (L, title, o = {}) => {
    const lab = o.labels || L.map(m => stat(m).name), its = [...lab, ...(o.extra || [])];
    cx.font = FONT(10); const lw = Math.max(84, Math.min(130, Math.max(...its.map(t => mw(t))) + 26)); let pg = panelPg, box = null;
    // 下の 仲間の まどは 重なるので、えらぶ あいだ かくす
    const hid = UI.map((u, i) => [u, i]).filter(([u]) => u.pw); hid.forEach(([u]) => rmUI(u));
    try { return await choose(its.map(t => ({ t })), { x: 8, y: 30, w: lw, title, sel: o.sel,
      panel: (c, i, px) => { if (!L[i]) { box = null; return; } const pw = W - px - 6, ph = memPanel(c, L[i], px, 30, pw, pg); box = [px, 30, pw, ph]; },
      panelHit: (qx, qy) => box && qx >= box[0] && qx <= box[0] + box[2] && qy >= box[1] && qy <= box[1] + box[3],
      onLR: d => { pg = panelPg = (pg + d + PANEL_PG.length) % PANEL_PG.length; } }); }
    finally { hid.forEach(([u, i]) => UI.splice(Math.min(i, UI.length), 0, u)); }
  };
  // なかまの 酒場: あずけた なかま (st.reserve) を くわえる / あずける
  const tavern = async () => {
    const pw = partyWin(); UI.push(pw);
    try {
      for (;;) {
        const k = await choose(['なかまを くわえる', 'なかまを あずける', 'やめる'], { x: 12, y: 30, w: 150, title: 'なかまの 酒場' }); if (k < 0 || k === 2) break;
        if (k === 0) {
          if (!RES().length) { await message('あずけている なかまは いない。'); continue; }
          if (st.party.length >= PMAX(P)) { await message('パーティが いっぱいです。\nさきに だれかを あずけてね。'); continue; }
          rmUI(pw); const i = await pickWithStat(RES(), 'だれを くわえる？'); UI.push(pw); if (i < 0) continue;
          const m = RES().splice(i, 1)[0]; st.party.push(m); AU.se('lvup'); await message(`${stat(m).name}が パーティに くわわった！`);
        } else {
          if (st.party.length <= 1 || RES().length >= RMAX(P)) { await message('これいじょう あずけられない。'); continue; }
          rmUI(pw); const i = await pickWithStat(st.party, 'だれを あずける？'); UI.push(pw); if (i < 0) continue;
          const m = st.party.splice(i, 1)[0]; RES().push(m); AU.se('ok'); await message(`${stat(m).name}を 酒場に あずけた。`);
        }
      }
    } finally { rmUI(pw); }
  };
  // きろく: ずかん・じっせき・ワープ
  let warpFlag = false, achPop = null, gotT = 0;
  const recMenu = async () => { for (;;) { const L = [['mon', 'モンスターずかん'], ['item', 'アイテムずかん'], ...((P.achs || []).length ? [['ach', 'じっせき']] : []), ...(P.warpMenu ? [['warp', 'ワープ']] : [])];
      const i = await choose(L.map(x => x[1]), { x: 12, y: 30, w: 150, title: 'きろく' }); if (i < 0) return; const k = L[i][0];
      if (k === 'mon') await bookMenu(); if (k === 'item') await itemBook(); if (k === 'ach') await achMenu(); if (k === 'warp' && (await warpMenu())) return; } };
  const itemBook = async () => { const G = st.gotI || {}, L = P.items; let sel = 0;
    for (;;) { const n = L.filter(i => G[i.id]).length; const i = await choose(L.map((it, j) => ({ ic: G[it.id] ? it.icon : '', t: `${String(j + 1).padStart(2, '0')} ` + (G[it.id] ? it.name : '？？？'), dis: !G[it.id], h: G[it.id] ? it.desc || '' : 'まだ てにいれていない' })), { x: 12, y: 30, w: 216, title: `アイテムずかん  ${n} / ${L.length}`, rows: 6, sel, help: true }); if (i < 0) return; sel = i; } };
  const markGot = () => { const G = st.gotI || (st.gotI = {}); for (const k in st.items) if (st.items[k] > 0) G[k] = 1; for (const m of [...st.party, ...RES()]) for (const id of m.eq || []) if (id) G[id] = 1; };
  // じっせき
  const achOk = a => { const v = a.v | 0, all = [...st.party, ...RES()]; switch (a.c) { case 'sw': return !!st.sw[a.n | 0]; case 'var': return (st.v[a.n | 0] | 0) >= v; case 'kills': return Object.values(st.book || {}).reduce((x, y) => x + y, 0) >= v; case 'wins': return (st.wins | 0) >= v;
    case 'gold': return st.gold >= v; case 'item': return !!(a.it && (st.gotI || {})[a.it]); case 'lv': return all.some(m => m.lv >= v); case 'steps': return (st.steps | 0) >= v; case 'book': return Object.keys(st.seen || {}).length >= v; } return false; };
  const achCheck = () => { if (!st || !(P.achs || []).length) return; const D = st.ach || (st.ach = {}); for (const a of P.achs) if (!D[a.id] && achOk(a)) { D[a.id] = Date.now(); if (a.rsw) st.sw[a.rsw] = true; achPop = { n: a.name, t: performance.now() }; AU.se('lvup'); refresh(); return; } };
  const achMenu = async () => { const D = st.ach || {}, L = P.achs || []; const n = L.filter(a => D[a.id]).length;
    await choose(L.map(a => ({ t: (D[a.id] ? '★ ' : '・') + (D[a.id] || !a.hide ? a.name : '？？？'), r: D[a.id] ? 'たっせい' : '', h: D[a.id] || !a.hide ? a.desc || '' : 'かくし じっせき' })), { x: 12, y: 30, w: 216, title: `じっせき  ${n} / ${L.length}`, rows: 6, help: true }); };
  // ワープ: st.warps に とうろくした 場所へ
  const warpMenu = async () => { const L = (st.warps || []).filter(w => P.maps.some(m => m.id === w.map)); if (!L.length) { await message('まだ ワープできる 場所が ない。'); return false; }
    if (st.riding || st.flying) { await message('のりものに のっている あいだは ワープできない。'); return false; }
    const i = await choose(L.map(w => ({ t: w.n })), { x: 12, y: 30, w: 180, title: 'どこへ ワープする？', rows: 6 }); if (i < 0) return false; const w = L[i];
    AU.se('magic'); await transfer(w.map, w.x, w.y, 0); warpFlag = true; return true; };
  // 合成
  /* ---------- ミニゲーム ---------- */
  const setV = (n, v) => { if (n > 0) st.v[n] = v; };
  const pickW = L => { const tot = L.reduce((a, q) => a + Math.max(1, q.n | 0), 0); let r = Math.random() * tot; for (const q of L) { r -= Math.max(1, q.n | 0); if (r < 0) return q; } return L[L.length - 1]; };
  // 釣り: A で なげる → 「！」で すぐ A → ゲージの みどりで A
  const fish = async c => {
    const L = (c.list || []).filter(q => IT(q.id)); if (!L.length) return message('ここでは なにも つれそうにない。');
    const hard = Math.max(1, Math.min(3, c.hard | 0 || 1)), react = [0, 900, 650, 450][hard], zw = [0, 0.3, 0.2, 0.13][hard];
    const u = { ph: 'ready', t0: performance.now(), g: 0, zx: 0.5 };
    u.draw = cc => {
      const x0 = 20, y0 = 20, w = W - 40, h = 120; winBox(cc, x0, y0, w, h);
      cc.fillStyle = '#1d4f8a'; cc.fillRect(x0 + 6, y0 + 50, w - 12, h - 56); cc.fillStyle = 'rgba(255,255,255,.25)'; for (let i = 0; i < 6; i++) cc.fillRect(x0 + 14 + ((i * 47 + t * 12) % (w - 40)), y0 + 60 + (i * 13) % 50, 14, 1);
      const bx = W / 2, by = y0 + 82 + (u.ph === 'bite' ? 5 : Math.sin(t * 3) * 1.5);
      if (u.ph !== 'ready') { cc.strokeStyle = 'rgba(255,255,255,.6)'; cc.lineWidth = 0.7; cc.beginPath(); cc.moveTo(x0 + 12, y0 + 12); cc.lineTo(bx, by - 3); cc.stroke(); cc.fillStyle = '#ff4a4a'; cc.beginPath(); cc.arc(bx, by, 3, 0, Math.PI * 2); cc.fill(); cc.fillStyle = '#fff'; cc.fillRect(bx - 3, by - 1, 6, 1); }
      if (u.ph === 'bite') tx(cc, '！', bx, by - 22, '#ffe680', 16, 'center');
      const msg = { ready: 'A で なげる (B で やめる)', wait: 'まっている…', bite: 'いまだ！ A！', reel: 'みどりの ところで A！' }[u.ph] || '';
      tx(cc, '🎣 釣り', x0 + 8, y0 + 6, '#ffe680', 10); tx(cc, msg, W / 2, y0 + 26, '#ffffff', 10, 'center');
      if (u.ph === 'reel') { const gx = x0 + 20, gw = w - 40, gy = y0 + 40; cc.fillStyle = '#333'; cc.fillRect(gx, gy, gw, 8); cc.fillStyle = '#3ecf5a'; cc.fillRect(gx + (u.zx - zw / 2) * gw, gy, zw * gw, 8); const p = (Math.sin((performance.now() - u.t0) / 1000 * (2 + hard) ) + 1) / 2; u.g = p; cc.fillStyle = '#fff'; cc.fillRect(gx + p * gw - 1, gy - 3, 2, 14); }
    };
    UI.push(u); let got = 0;
    try {
      for (;;) {
        u.ph = 'ready'; const k = await keyIn(600000); if (k !== 'a') break;
        AU.se('cursor'); u.ph = 'wait'; let ok = false;
        const early = await keyIn(1200 + Math.random() * 2800);
        if (early === 'b') break;
        if (early) { AU.se('buzz'); rmUI(u); await message('はやすぎた！ さかなが にげてしまった…'); UI.push(u); }
        else {
          u.ph = 'bite'; AU.se('ok'); const k2 = await keyIn(react);
          if (k2 !== 'a') { AU.se('miss'); rmUI(u); await message('にげられた…'); UI.push(u); }
          else {
            u.ph = 'reel'; u.zx = 0.2 + Math.random() * 0.6; u.t0 = performance.now(); const k3 = await keyIn(6000);
            ok = k3 === 'a' && Math.abs(u.g - u.zx) <= zw / 2;
            rmUI(u);
            if (ok) { const q = pickW(L), it = IT(q.id); st.items[it.id] = (st.items[it.id] || 0) + 1; got++; AU.se('item'); await message(`${it.name}を つりあげた！`); }
            else { AU.se('miss'); await message('いとが きれてしまった…'); }
            UI.push(u);
          }
        }
        if (c.once) break;
      }
    } finally { rmUI(u); }
    setV(c.v | 0, got);
  };
  // ハイ＆ロー: つぎの カードが 大きいか 小きいかを あてる。あたるたびに 2ばい
  const CARDN = n => ['', 'A', '2', '3', '4', '5', '6', '7', '8', '9', '10', 'J', 'Q', 'K'][n];
  const drawCard = (cc, x, y, cd, open = true) => {
    winBox(cc, x, y, 44, 60); cc.fillStyle = open ? '#fbf7ec' : '#7a3fd0'; rr(cc, x + 3, y + 3, 38, 54, 3); cc.fill();
    if (!open) { cc.strokeStyle = '#ffe680'; cc.lineWidth = 1; rr(cc, x + 7, y + 7, 30, 46, 2); cc.stroke(); return; }
    const red = cd.s === 1 || cd.s === 2, col = red ? '#d23a3a' : '#222'; const S = ['♠', '♥', '♦', '♣'][cd.s];
    tx(cc, CARDN(cd.n), x + 7, y + 6, col, 10); tx(cc, S, x + 22, y + 22, col, 16, 'center'); tx(cc, CARDN(cd.n), x + 37, y + 44, col, 10, 'right');
  };
  const hilo = async c => {
    const card = () => ({ n: 1 + Math.floor(Math.random() * 13), s: Math.floor(Math.random() * 4) });
    const gw = goldWin(), u = { a: null, b: null, pot: 0, win: 0 }; UI.push(gw);
    u.draw = cc => {
      winBox(cc, 20, 26, W - 40, 88); tx(cc, '🃏 ハイ＆ロー', 28, 32, '#ffe680', 10);
      if (u.a) drawCard(cc, W / 2 - 60, 46, u.a); drawCard(cc, W / 2 + 16, 46, u.b || {}, !!u.b);
      if (u.pot) tx(cc, `${u.pot} ${TM('gold')} (${u.win}れんしょう)`, W - 28, 33, "#ffffff", 8, "right");
    };
    let net = 0;
    try {
      for (;;) {
        const BETS = (c.bets && c.bets.length ? c.bets : [10, 50, 100, 500]).map(x => x | 0).filter(x => x > 0);
        const bi = await choose(BETS.map(b => ({ t: `${b} ${TM('gold')} かける`, dis: st.gold < b })).concat([{ t: 'やめる' }]), { title: 'いくら かける？', x: 4, y: 28 });
        if (bi < 0 || bi >= BETS.length) break;
        const bet = BETS[bi]; st.gold -= bet; net -= bet; u.pot = bet; u.win = 0; u.a = card(); u.b = null; UI.push(u);
        for (;;) {
          const g = await choose(['⬆ 大きい', '⬇ 小さい'], { alignR: true, x: W - 8, up: true, y: H - 4, cancel: false, title: `つぎは ${CARDN(u.a.n)} より…` });
          let nb = card(); while (nb.n === u.a.n && Math.random() < 0.5) nb = card(); u.b = nb; AU.se('cursor'); await sleep(450);
          if (nb.n === u.a.n) { await message('おなじ 数！ もう いちど。'); u.a = nb; u.b = null; continue; }
          if ((g === 0) === (nb.n > u.a.n)) {
            u.pot *= 2; u.win++; AU.se('item');
            if (u.win >= Math.max(1, c.max | 0 || 5)) { await message(`${u.win}れんしょう！ これで おしまい。`); break; }
            const go = await choose([`つづける (${u.pot * 2} ${TM('gold')} を ねらう)`, `やめて ${u.pot} ${TM('gold')} もらう`], { alignR: true, x: W - 8, up: true, y: H - 4, cancel: false, title: 'あたり！' });
            if (go === 1) break; u.a = nb; u.b = null;
          } else { AU.se('miss'); await message('はずれ…'); u.pot = 0; break; }
        }
        if (u.pot) { st.gold += u.pot; net += u.pot; AU.se('lvup'); await message(`${u.pot} ${TM('gold')} を てにいれた！`); }
        rmUI(u); u.a = null; u.pot = 0;
        if (c.once) break;
      }
    } finally { rmUI(u); rmUI(gw); }
    setV(c.v | 0, net);
  };
  // 闘技場: 2ひきの モンスターの どちらが かつかに お金を かける
  const arena = async c => {
    const L = (c.en || []).map(id => EN(id)).filter(Boolean); if (L.length < 2) return message('きょうは しあいが ないようだ。');
    const pw = e => Math.max(1, (e.hp | 0) * Math.max(1, (e.atk | 0) - (e.def | 0) * 0.3) * Math.sqrt(Math.max(1, e.spd | 0)));
    const gw = goldWin(); UI.push(gw); let wins = 0;
    try {
      for (;;) {
        const i1 = Math.floor(Math.random() * L.length); let i2 = Math.floor(Math.random() * (L.length - 1)); if (i2 >= i1) i2++;
        const F = [L[i1], L[i2]].map(e => ({ e, hp: e.hp | 0, mx: Math.max(1, e.hp | 0), fl: 0 })), p0 = pw(F[0].e) / (pw(F[0].e) + pw(F[1].e));
        const odds = [p0, 1 - p0].map(p => Math.max(1.1, Math.round(0.95 / p * 10) / 10));
        const u = { txt: '' };
        u.draw = cc => {
          winBox(cc, 12, 24, W - 24, 128); tx(cc, '🏟 モンスター闘技場', 20, 30, '#ffe680', 10);
          F.forEach((f, k) => { const x = k ? W - 112 : 22, img = enemyCv(f.e, P); if (img && f.hp > 0 || (img && Math.floor(t * 8) % 2)) { cc.save(); cc.imageSmoothingEnabled = img.width > 64; cc.globalAlpha = f.hp > 0 ? 1 : 0.35; cc.drawImage(img, x + 10 + (performance.now() < f.fl ? (Math.random() - 0.5) * 4 : 0), 46, 64, 64); cc.restore(); }
            tx(cc, f.e.name, x + 42, 112, '#ffffff', 9, 'center'); cc.fillStyle = '#333'; cc.fillRect(x + 6, 124, 72, 4); cc.fillStyle = f.hp / f.mx > 0.3 ? '#3ecf5a' : '#ff5a5a'; cc.fillRect(x + 6, 124, 72 * Math.max(0, f.hp) / f.mx, 4); tx(cc, `×${odds[k]}`, x + 42, 132, '#ffe680', 9, 'center'); });
          tx(cc, 'VS', W / 2, 74, '#ff8a4a', 14, 'center'); if (u.txt) tx(cc, u.txt, W / 2, 140, '#ffffff', 9, 'center');
        };
        UI.push(u);
        const who = await choose([`${F[0].e.name} (×${odds[0]})`, `${F[1].e.name} (×${odds[1]})`, 'やめる'], { title: 'どちらが かつ？', alignR: true, x: W - 8, up: true, y: H - 4 });
        if (who < 0 || who > 1) { rmUI(u); break; }
        const BETS = (c.bets && c.bets.length ? c.bets : [10, 50, 100, 500]).map(x => x | 0).filter(x => x > 0);
        const bi = await choose(BETS.map(b => ({ t: `${b} ${TM('gold')}`, dis: st.gold < b })), { title: 'いくら かける？', alignR: true, x: W - 8, up: true, y: H - 4 });
        if (bi < 0) { rmUI(u); continue; }
        const bet = BETS[bi]; st.gold -= bet; AU.se('ok');
        let turn = F[0].e.spd * rnd(0.7, 1.3) >= F[1].e.spd * rnd(0.7, 1.3) ? 0 : 1;
        for (let r = 0; r < 60 && F[0].hp > 0 && F[1].hp > 0; r++) {
          const A = F[turn], D = F[1 - turn]; const d = Math.max(1, Math.round((A.e.atk - D.e.def * 0.5) * rnd(0.8, 1.2) * (Math.random() < 0.08 ? 2 : 1)));
          D.hp -= d; D.fl = performance.now() + 250; u.txt = `${A.e.name}の こうげき！ ${d}の ダメージ`; AU.se('hit'); await sleep(520); turn = 1 - turn;
        }
        const wi = F[0].hp > 0 && (F[1].hp <= 0 || F[0].hp / F[0].mx >= F[1].hp / F[1].mx) ? 0 : 1; u.txt = `${F[wi].e.name}の かち！`; await sleep(500);
        if (wi === who) { const g = Math.floor(bet * odds[who]); st.gold += g; wins++; AU.se('lvup'); await message(`あたり！ ${g} ${TM('gold')} を てにいれた！`); }
        else { AU.se('miss'); await message('はずれ…'); }
        rmUI(u);
        if (c.once) break;
      }
    } finally { rmUI(gw); }
    setV(c.v | 0, wins);
  };
  // 料理: 火かげんの ゲージが うごくので、みどりで A を 3かい。あたった 数で できばえが きまる
  const cookGame = async (name, hard) => {
    const zw = [0, 0.3, 0.2, 0.13][hard], u = { n: 0, hit: 0, t0: performance.now(), g: 0, zx: 0.5, res: [] };
    u.draw = cc => {
      const x0 = 30, y0 = 30, w = W - 60; winBox(cc, x0, y0, w, 92); tx(cc, `🍳 ${name}`, x0 + 8, y0 + 6, '#ffe680', 10);
      tx(cc, 'みどりの ところで A！', W / 2, y0 + 22, '#ffffff', 9, 'center');
      const gx = x0 + 16, gw = w - 32, gy = y0 + 40; cc.fillStyle = '#333'; cc.fillRect(gx, gy, gw, 10); cc.fillStyle = '#3ecf5a'; cc.fillRect(gx + (u.zx - zw / 2) * gw, gy, zw * gw, 10);
      const p = (Math.sin((performance.now() - u.t0) / 1000 * (2.4 + hard + u.n * 0.6)) + 1) / 2; u.g = p; cc.fillStyle = '#ff8a4a'; cc.fillRect(gx + p * gw - 1, gy - 3, 2, 16);
      for (let i = 0; i < 3; i++) tx(cc, u.res[i] == null ? '・' : u.res[i] ? '◎' : '×', W / 2 - 24 + i * 24, y0 + 64, u.res[i] ? '#3ecf5a' : u.res[i] == null ? '#7a7f99' : '#ff5a5a', 12, 'center');
      for (let i = 0; i < 5; i++) { const fx = W / 2 - 20 + i * 10, fh = 4 + Math.abs(Math.sin(t * 9 + i)) * 4; cc.fillStyle = i % 2 ? '#ffb84a' : '#ff5a3a'; cc.fillRect(fx, y0 + 86 - fh, 4, fh); }
    };
    UI.push(u);
    try { for (; u.n < 3; u.n++) { u.zx = 0.2 + Math.random() * 0.6; u.t0 = performance.now(); const k = await keyIn(8000); const ok = k === 'a' && Math.abs(u.g - u.zx) <= zw / 2; u.res.push(ok); if (ok) u.hit++; AU.se(ok ? 'ok' : 'miss'); await sleep(350); } await sleep(300); }
    finally { rmUI(u); }
    return u.hit;
  };
  const craft = async (ids, ck) => { const RC = (P.recipes || []).filter(r => !ids || !ids.length || ids.includes(r.id)); if (!RC.length) return message(ck ? 'りょうりできる ものが ない。' : 'つくれる ものが ない。'); const gw = goldWin(); UI.push(gw);
    try { for (;;) { const L = RC.map(r => { const it = IT(r.out), ok = (r.mats || []).every(q => (st.items[q.id] | 0) >= (q.n || 1)) && st.gold >= (r.gold | 0);
          return { ic: it && it.icon, t: (it ? it.name : '?') + ((r.outN | 0) > 1 ? ' ×' + r.outN : ''), r: (r.gold | 0) ? r.gold + TM('gold') : '', dis: !it || !ok, h: (r.mats || []).map(q => `${(IT(q.id) || { name: '?' }).name}×${q.n || 1}(${st.items[q.id] | 0})`).join(' ') || 'ざいりょう なし' }; });
        const i = await choose(L, { x: 4, y: 28, w: 210, help: true, title: ck ? 'なにを りょうりする？' : 'なにを つくる？', rows: 6 }); if (i < 0) break; const r = RC[i], it = IT(r.out); if (L[i].dis) { AU.se('buzz'); continue; }
        (r.mats || []).forEach(q => { st.items[q.id] -= q.n || 1; }); st.gold -= r.gold | 0; let n = Math.max(1, r.outN | 0);
        if (ck) { rmUI(gw); const sc = await cookGame(it.name, Math.max(1, Math.min(3, ck.hard | 0 || 1))); UI.push(gw); setV(ck.v | 0, sc); if (sc === 0) { AU.se('miss'); await message('こげてしまった…'); continue; } if (sc === 3) { n *= 2; AU.se('lvup'); await message(`だいせいこう！ ${it.name}が ${n}こ できた！`); st.items[it.id] = (st.items[it.id] || 0) + n; continue; } }
        st.items[it.id] = (st.items[it.id] || 0) + n; AU.se('item'); await message(`${it.name}が できあがった！`); } } finally { rmUI(gw); } };
  // わざを おぼえる (スキルポイント)
  const learnMenu = async m => { for (;;) { const C = spCands(m), sp = spOf(m); if (!C.length) { await message('おぼえられる わざが ない。'); return; }
      const j = await choose(C.map(({ sk, lv }) => { const has = (m.learned || []).includes(sk.id), rq = sk.req && SK(sk.req), rqOk = !rq || skillsAll(m).some(x => x.id === sk.req);
        return { ic: sk.icon, t: (has ? '✓ ' : '') + sk.name, r: has ? 'おぼえた' : sk.sp + 'SP', dis: has || m.lv < lv || sp < sk.sp || !rqOk, h: has ? sk.desc || '' : m.lv < lv ? `レベル${lv}から` : !rqOk ? `さきに ${rq.name}を おぼえる` : sp < sk.sp ? 'SPが たりない' : sk.desc || '' }; }), { x: 4, y: 4, w: 210, help: true, title: `${stat(m).name}  のこり ${sp}SP`, rows: 6 }); if (j < 0) return;
      const sk = C[j].sk; if (!(await askYN(`${sk.name}を おぼえますか？ (${sk.sp}SP)`))) continue; m.learned = [...(m.learned || []), sk.id]; m.spU = (m.spU | 0) + (sk.sp | 0); AU.se('lvup'); await message(`${stat(m).name}は ${sk.name}を おぼえた！`); } };
  // モンスター図鑑: 出会った 敵は 名前、たおした 数。えらぶと 絵と つよさ
  const bookMenu = async () => {
    const L = P.enemies, SEEN = st.seen || {}, BK = st.book || {}; let sel = 0;
    for (;;) {
      const n = L.filter(e => SEEN[e.id]).length;
      const i = await choose(L.map((e, j) => ({ t: `${String(j + 1).padStart(2, '0')} ` + (SEEN[e.id] ? e.name : '？？？'), r: SEEN[e.id] ? `${BK[e.id] || 0}たい` : '', dis: !SEEN[e.id] })), { x: 12, y: 30, w: 216, title: `モンスターずかん  ${n} / ${L.length}`, rows: 6, sel }); if (i < 0) return; sel = i;
      const e = L[i]; if (!SEEN[e.id]) { AU.se('buzz'); continue; }
      const elN = k => (allEls(P).find(x => x[0] === k) || [0, 'なし'])[1], ailN = (allAils(P).find(x => x[0] === e.ail) || [0, ''])[1];
      const u = { draw: c => { winBox(c, 12, 10, W - 24, H - 20); const img = enemyCv(e, P); if (img) { c.save(); c.imageSmoothingEnabled = img.width > 64; c.drawImage(img, 20, 30, 84, 84); c.restore(); } tx(c, e.name, 20, 16, '#ffe680', 11);
        [[TM('hp'), e.hp], [TM('atk'), e.atk], [TM('def'), e.def], [TM('mat'), eMat(e)], [TM('mdf'), eMdf(e)], [TM('spd'), e.spd], [TM('exp'), e.exp], ['お金', (e.gold || 0) + TM('gold')], ['弱点', elN(e.weak)], ['つよい 属性', elN(e.res)], ['おとす もの', e.drop && IT(e.drop) ? IT(e.drop).name : 'なし'], ['たおした 数', `${BK[e.id] || 0}たい`]].forEach(([a, b], j) => { tx(c, a, 112, 32 + j * 12, '#a8b0d8', 9); tx(c, String(b), W - 22, 32 + j * 12, '#ffffff', 9, 'right'); });
        if (ailN) tx(c, `こうげきで ${ailN}に する`, 20, 120, '#c8b0ff', 9); } };
      UI.push(u); AU.se('ok'); for (;;) { const kk = await key(); if (kk === 'a' || kk === 'b') break; } rmUI(u); AU.se('cancel');
    }
  };
  // 依頼 (データ「依頼」と コマンド「依頼の けいじばん」)
  const RQ = id => (P.reqs || []).find(r => r.id === id);
  const reqNeed = r => r.c === 'item' || r.c === 'kill' ? Math.max(1, r.n | 0) : 1;
  const reqHave = r => { const q = (st.reqs || {})[r.id] || {}; return r.c === 'item' ? st.items[r.it] | 0 : r.c === 'kill' ? Math.max(0, ((st.book || {})[r.en] | 0) - (q.k0 | 0)) : r.c === 'sw' ? (st.sw[r.sw] ? 1 : 0) : (st.quests || []).some(x => x.n === r.name && x.done) ? 1 : 0; };
  const reqProg = r => r.c === 'item' || r.c === 'kill' ? `${Math.min(reqNeed(r), reqHave(r))} / ${reqNeed(r)}` : reqHave(r) ? 'できた' : 'まだ';
  const reqSt = r => { const q = (st.reqs || {})[r.id]; if (!q) return 'new'; if (q.s === 'done') return r.again ? 'new' : 'done'; return reqHave(r) >= reqNeed(r) ? 'ready' : 'on'; };
  const reqGoal = r => r.c === 'item' ? `${(IT(r.it) || { name: '？' }).name}を ${reqNeed(r)}こ とどける` : r.c === 'kill' ? `${(EN(r.en) || { name: '？' }).name}を ${reqNeed(r)}たい たおす` : r.desc || 'おねがいを はたす';
  const reqRw = r => [r.gold > 0 && `${r.gold}${GN()}`, r.exp > 0 && `${TM('exp')} ${r.exp}`, IT(r.rid) && IT(r.rid).name + ((r.rn | 0) > 1 ? '×' + r.rn : '')].filter(Boolean).join('、') || 'なし';
  const isWanted = r => r.c === 'kill' && r.wanted && EN(r.en);
  const wantedHere = () => (P.reqs || []).filter(r => isWanted(r) && reqSt(r) === 'on' && (!r.wmap || r.wmap === st.map));
  const poster = r => { const e = EN(r.en), mp = r.wmap && P.maps.find(m => m.id === r.wmap); return { draw: c => {
    const w = Math.min(W - 40, 130), x0 = Math.round((W - w) / 2), h = Math.min(H - 66, Math.round(w * 1.4)), y0 = Math.max(4, Math.round((H - 62 - h) / 2)); c.fillStyle = '#5a3a1a'; c.fillRect(x0 - 2, y0 - 2, w + 4, h + 4); c.fillStyle = '#ead6a4'; c.fillRect(x0, y0, w, h);
    c.fillStyle = '#d8bf86'; for (let i = 0; i < 9; i++) c.fillRect(x0 + ((i * 37) % (w - 6)), y0 + ((i * 53) % (h - 6)), 3, 2);
    tx(c, 'WANTED', W / 2, y0 + 4, '#5a2a0a', 15, 'center'); c.fillStyle = '#5a2a0a'; c.fillRect(x0 + 10, y0 + 22, w - 20, 1);
    const img = e && enemyCv(e, P), S = Math.max(40, Math.min(w - 24, h - (mp ? 80 : 68))); if (img) { c.save(); c.imageSmoothingEnabled = img.width > 64; c.drawImage(img, W / 2 - S / 2, y0 + 27, S, S); c.restore(); }
    tx(c, e ? e.name : '？', W / 2, y0 + 30 + S, '#2a1a0a', 10, 'center'); tx(c, `賞金 ${r.gold | 0} ${GN()}`, W / 2, y0 + 43 + S, '#a01a0a', 11, 'center');
    if (mp) tx(c, `${mp.name} に あらわれる`, W / 2, h - 10 + y0, '#5a3a1a', 8, 'center'); } }; };
  const wFight = async (r, bg) => { AU.se('buzz'); flashA = 0.5; await message(`⚠ 手配中の ${EN(r.en).name}が あらわれた！`); const res = await battle([r.en], { esc: !r.wnoesc, boss: true, bg });
    if (res !== 'lose' && reqSt(r) === 'ready') { AU.se('item'); await message(`🎯 ${EN(r.en).name}を たおした！\nけいじばんで ほうこくしよう。`); } return res; };
  const reqGive = async r => {
    const g = r.gold | 0, x = r.exp | 0, it = IT(r.rid), rn = Math.max(1, r.rn | 0), lv = [];
    if (g) st.gold += g; if (it) st.items[it.id] = (st.items[it.id] || 0) + rn; if (r.rsw) st.sw[r.rsw] = true;
    if (x) for (const m of st.party) { if (m.hp <= 0) continue; const s0 = skillsAll(m).map(s => s.id), l0 = m.lv; m.exp += x;
      while (m.exp >= expFor(m.lv + 1, m) && m.lv < 99) { const a = stat(m); m.lv++; const b = stat(m); m.hp += b.hp - a.hp; m.mp += b.mp - a.mp; }
      if (m.lv > l0) lv.push(`${stat(m).name}は ${TM('lv')}${m.lv}に あがった！`); for (const s of skillsAll(m)) if (!s0.includes(s.id)) lv.push(`${stat(m).name}は ${s.name}を おぼえた！`); }
    refresh(); AU.se('lvup'); await message(`🎉 依頼「${r.name}」 たっせい！` + (g || x || it ? `\nごほうび: ${reqRw(r)}` : ''));
    for (const t of lv) { AU.se('lvup'); await message(t); }
  };
  // クエスト: すすめている ものを 上に。えらぶと せつめい
  const questMenu = async () => {
    for (;;) {
      const Q = (st.quests || []).slice().sort((a, b) => (a.done ? 1 : 0) - (b.done ? 1 : 0)); if (!Q.length) { await message('まだ クエストを うけていない。'); return; }
      const qs = q => { const r = q.rq && RQ(q.rq); return !r ? (q.done ? 'たっせい' : 'すすめている') : (st.reqs || {})[r.id] && st.reqs[r.id].s === 'done' ? 'ほうこくずみ' : reqHave(r) >= reqNeed(r) ? 'ほうこく できる' : reqProg(r); };
      const i = await choose(Q.map(q => ({ t: (q.done ? '✓ ' : st.navi === q.n && naviDest(q) ? '📍' : '・') + q.n, r: qs(q) })), { x: 12, y: 30, w: 216, title: 'クエスト' }); if (i < 0) return;
      const q = Q[i], dd = naviDest(q), on = st.navi === q.n;
      if (!dd) { await message(`「${q.n}」\n${q.d || (q.done ? 'たっせいした！' : '')}`); continue; }
      const w = showMsg(`「${q.n}」\n${q.d || ''}`, '', true); const j = await choose([on ? 'ナビを やめる' : '📍 ナビする', 'もどる'], { alignR: true, x: W - 8, up: true, y: H - 58 }); rmUI(w);
      if (j === 0) { st.navi = on ? null : q.n; AU.se('ok'); }
    }
  };
  const IT_USE = ['heal', 'mp', 'revive', 'cure'];
  const useItem = async (id, inBattle) => {
    const it = IT(id); if (!it) return false;
    if (isEquip(P, it)) { await message('「そうび」から そうびしてね。'); return false; }
    if (it.kind === 'key') { await message(it.desc || 'だいじなものだ。'); return false; }
    if (IT_USE.includes(it.kind) && !itWhereOk(it)) { AU.se('buzz'); await message('戦闘の ときに つかってね。'); return false; }
    if (IT_USE.includes(it.kind) && it.iscope === 'all') { const L = st.party.filter(x => it.kind === 'revive' ? x.hp <= 0 : x.hp > 0); let ok = false;
      for (const m of L) { const s = stat(m); if (it.kind === 'revive') { m.hp = Math.max(1, Math.round(s.hp * (it.val || 50) / 100)); ok = true; } else if (it.kind === 'cure') { if (m.ail) { m.ail = null; ok = true; } } else if (it.kind === 'mp') { if (m.mp < s.mp) ok = true; m.mp = Math.min(s.mp, m.mp + it.val); } else { if (m.hp < s.hp) ok = true; m.hp = Math.min(s.hp, m.hp + it.val); } }
      if (!ok) { AU.se('buzz'); await message('なにも おこらなかった。'); return false; } if (!it.keep) st.items[id]--; AU.se('heal'); await message(`みんなに ${it.name}を つかった！`); return true; }
    if (it.kind === 'warp') { if (!(await warpMenu())) return false; if (!it.keep) st.items[id]--; return true; }
    const bookOk = m => (!(it.lskA || []).length || it.lskA.includes(m.a)) && (!(it.lskC || []).length || it.lskC.includes(clsId(m)));
    const i = await pickMember(`${it.name}を だれに？`, it.kind === 'learn' && SK(it.lsk) ? { rf: m => (!bookOk(m) ? 'つかえない' : skillsAll(m).includes(SK(it.lsk)) ? 'おぼえている' : '✨ おぼえられる') } : {}); if (i < 0) return false;
    const m = st.party[i], s = stat(m);
    if (it.kind === 'learn') { const sk = SK(it.lsk); if (!sk) { AU.se('buzz'); await message('なにも おこらなかった。'); return false; }
      if (!bookOk(m)) { AU.se('buzz'); await message(`${s.name}には つかえない。`); return false; }
      if (skillsAll(m).includes(sk)) { AU.se('buzz'); await message(`${s.name}は もう ${sk.name}を おぼえている。`); return false; }
      m.xsk = [...(m.xsk || []), sk.id]; if (!it.keep) st.items[id]--; AU.se('lvup'); await message(`${s.name}は ${sk.name}を おぼえた！`); return true; }
    if (it.kind === 'cure') { if (!m.ail) { AU.se('buzz'); await message('なにも おこらなかった。'); return false; } m.ail = null; }
    else if (it.kind === 'revive') { if (m.hp > 0) { AU.se('buzz'); await message('なにも おこらなかった。'); return false; } m.hp = Math.max(1, Math.round(s.hp * (it.val || 50) / 100)); }
    else { if (m.hp <= 0) { AU.se('buzz'); await message(`${s.name}は たおれている。`); return false; } if (it.kind === 'mp') m.mp = Math.min(s.mp, m.mp + it.val); else m.hp = Math.min(s.hp, m.hp + it.val); }
    if (!it.keep) st.items[id]--; AU.se('heal'); await message(`${s.name}は ${it.name}を つかった！`); return true;
  };
  // どうぐの ならび: get = 手に入れた じゅん / kind = 種類じゅん (データの じゅん) / name = 名前じゅん
  const ISORT = [['get', '手に入れた順'], ['kind', '種類順'], ['name', '名前順']], IK_ORD = ['heal', 'mp', 'revive', 'cure', 'warp', 'learn', 'weapon', 'shield', 'armor', 'acc', 'key'];
  const itemList = filt => { const L = Object.entries(st.items).filter(([id, n]) => n > 0 && IT(id) && (!filt || filt(IT(id)))), so = st.isort || 'get';
    if (so === 'kind') { const ix = id => P.items.findIndex(q => q.id === id), ko = it => { const k = IK_ORD.indexOf(it.kind); return k < 0 ? 99 : k; }; L.sort((a, b) => ko(IT(a[0])) - ko(IT(b[0])) || ix(a[0]) - ix(b[0])); }
    else if (so === 'name') L.sort((a, b) => IT(a[0]).name.localeCompare(IT(b[0]).name, 'ja'));
    if (!st.seenI) seeAll();
    return L.map(([id, n]) => ({ id, ic: IT(id).icon, t: IT(id).name, r: (!P.noNew && !st.seenI[id] ? 'NEW ' : '') + '×' + n, h: IT(id).desc })); };
  // むかしの セーブで 敵ずかん (st.seen) に まざった どうぐの id を とりのぞく
  const fixSeen = () => { const S = st.seen; if (!S) return; const en = new Set((P.enemies || []).map(e => e.id)); (P.items || []).forEach(it => { if (!en.has(it.id) && S[it.id]) delete S[it.id]; }); };
  const seeAll = () => { const S = st.seenI || (st.seenI = {}); Object.keys(st.items).forEach(k => { if (st.items[k] > 0) S[k] = 1; }); };
  // さいきょう そうび: 欄ごとに 能力の 合計が いちばん 高く なる ものに かえる (のろいは さわらない)
  const eqScore = x => { const s = stat(x); return s.atk + s.def + s.mat + s.mdf + s.spd + (s.hp + s.mp) / 5; };
  const bestEquip = m => { const S = slotsM(m), E = eqOf(m); let ch = 0;
    S.forEach((sl, i) => { const cur = IT(E[i]); if (cur && cur.curse) return;
      const C = Object.keys(st.items).filter(id => id !== E[i] && st.items[id] > 0 && IT(id) && !IT(id).curse && slotFits(m, sl.t, IT(id)) && canEquip(P, { cats: catsOf(m), wts: wtsOf(m) }, m.a, IT(id)));
      let best = E[i], bs = eqScore(m) + 1e-6;
      for (const id of C) { const m2 = { ...m, eq: [...E] }; m2.eq[i] = id; const v = eqScore(m2); if (v > bs) { bs = v; best = id; } }
      if (best !== E[i]) { if (E[i]) st.items[E[i]] = (st.items[E[i]] || 0) + 1; st.items[best]--; E[i] = best; ch++; } });
    return ch; };
  // まとめて 回復: 回復わざ (MPの こうりつ順) → 回復の どうぐ の じゅんに 自動で つかう
  const healAll = async () => {
    const miss = () => st.party.filter(x => x.hp > 0 && x.hp < stat(x).hp); if (!miss().length) { await message('みんな げんきだ！'); return; }
    let mpU = 0; const used = {};
    for (let g = 0; g < 300 && miss().length; g++) {
      const L = miss().sort((a, b) => a.hp / stat(a).hp - b.hp / stat(b).hp), tg = L[0], need = stat(tg).hp - tg.hp; let best = null;
      for (const m of st.party) { if (m.hp <= 0) continue; for (const s of skillsOf(m)) { if (!['heal', 'healall'].includes(s.kind) || s.hpc || !whereOk(s) || !canUse(m, s)) continue; const c = mpCost(m, s); if (m.mp < c) continue;
        const all = s.kind === 'healall' || s.allP, T = all ? L : [tg], got = T.reduce((a, x) => a + Math.min(skVal(s, m, x), stat(x).hp - x.hp), 0); if (got <= 0) continue; const sc = got / (c + 0.5); if (!best || sc > best.sc) best = { m, s, c, T, sc }; } }
      if (best) { best.m.mp -= best.c; mpU += best.c; for (const x of best.T) { x.hp = Math.min(stat(x).hp, x.hp + skVal(best.s, best.m, x)); if (best.s.cure) x.ail = null; } continue; }
      const IL = Object.keys(st.items).filter(id => st.items[id] > 0 && IT(id) && IT(id).kind === 'heal' && itWhereOk(IT(id)) && (IT(id).val | 0) > 0).map(IT).sort((a, b) => a.val - b.val); if (!IL.length) break;
      const it = IL.find(q => q.val >= need) || IL[IL.length - 1]; for (const x of it.iscope === 'all' ? L : [tg]) x.hp = Math.min(stat(x).hp, x.hp + it.val); if (!it.keep) st.items[it.id]--; used[it.name] = (used[it.name] || 0) + 1;
    }
    const U = [mpU ? `${TM('mp')} ${mpU}` : '', ...Object.entries(used).map(([n, c]) => `${n}×${c}`)].filter(Boolean);
    if (!U.length) { AU.se('buzz'); await message('かいふく できる わざも どうぐも ない。'); return; }
    AU.se('heal'); await message(`みんなの ${TM('hp')}を かいふくした！\nつかったもの: ${U.join('・')}` + (miss().length ? '\n(まだ かいふく しきれて いない なかまが いる)' : ''));
  };
  // さくせん: 仲間ごとに 戦闘での うごき方を きめる
  const tacMenu = async () => {
    for (;;) {
      const i = await choose(st.party.map(m => ({ t: stat(m).name, r: (TACS.find(x => x[0] === (m.tac || 'manual')) || TACS[0])[1] })), { title: 'だれの さくせん？', x: 12, y: 30, w: 216 }); if (i < 0) return;
      const m = st.party[i], cur = Math.max(0, TACS.findIndex(x => x[0] === (m.tac || 'manual')));
      const j = await choose(TACS.map(x => ({ t: x[1], h: x[2] })), { title: `${stat(m).name}の さくせん`, x: 12, y: 30, w: 130, sel: cur, help: true }); if (j < 0) continue;
      m.tac = TACS[j][0]; AU.se('ok');
    }
  };
  // オプション: 左右 / 決定で 値を かえる
  // 会話ログ: よみおわった 会話を あとから 見かえす (H キー・LOG ボタン)
  let msgLog = [], logU = null;
  const openLog = () => {
    if (P.noLog || logU || !alive || mode === 'title') return; const R = [];
    msgLog.forEach(q => { if (q.n) R.push({ s: q.n, c: '#ffe680' }); wrap(q.t, W - 30).forEach(l => R.push({ s: l, c: '#ffffff' })); R.push({ s: '', c: '' }); });
    if (!R.length) R.push({ s: 'まだ 会話は ありません。', c: '#aab' });
    const rows = Math.max(3, Math.floor((H - 34) / 13)), u = { type: 'log', R, rows, off: 0, wasBusy: busy };
    u.draw = c => { c.fillStyle = 'rgba(0,0,0,.55)'; c.fillRect(0, 0, W, H); winBox(c, 4, 4, W - 8, H - 8); tx(c, '会話ログ', 12, 9, '#8cd8ff', 9); tx(c, '↑↓ スクロール  A・B とじる', W - 12, 9, '#aab', 8, 'right');
      const end = Math.max(0, R.length - u.off), beg = Math.max(0, end - rows); R.slice(beg, end).forEach((r, i) => tx(c, r.s, 14, 24 + i * 13, r.c, 10));
      if (beg > 0) tx(c, '▲', W / 2, 18, '#fff', 8, 'center'); if (u.off > 0) tx(c, '▼', W / 2, H - 14, '#fff', 8, 'center'); };
    u.hit = () => -2;   // タップで とじる
    logU = u; busy = true; UI.push(u); AU.se('ok');
  };
  const logKey = k => { const u = logU, mx = Math.max(0, u.R.length - u.rows);
    if (k === 'up') u.off = Math.min(mx, u.off + 1); else if (k === 'down') u.off = Math.max(0, u.off - 1); else if (k === 'left') u.off = Math.min(mx, u.off + u.rows); else if (k === 'right') u.off = Math.max(0, u.off - u.rows);
    else if (k === 'a' || k === 'b') { rmUI(u); logU = null; busy = u.wasBusy; AU.se('cancel'); } };
  // 会話の オート送り (M キー・MSG ボタン。オプションでも かえられる)
  const amsgOn = () => !P.noAmsg && !!GO.amsg;
  const toggleAmsg = () => { if (P.noAmsg) return; GO.amsg = GO.amsg ? 0 : 1; goSave(); AU.se(GO.amsg ? 'ok' : 'cancel'); if (opts.onAmsg) opts.onAmsg(!!GO.amsg); };
  // まとめ買い・まとめ売り: 左右で 1こ、上下で 10こ
  const askNum = async (title, max, unit, verb) => {
    let n = 1; const bw = Math.min(W - 16, 210), bx = (W - bw) / 2, by = H / 2 - 34;
    const u = { draw: c => { winBox(c, bx, by, bw, 60); tx(c, title, bx + 10, by + 6, '#ffffff', 10); tx(c, '◀', bx + 30, by + 22, '#fff', 12, 'center'); tx(c, `${n} こ`, bx + bw / 2, by + 22, '#ffe680', 12, 'center'); tx(c, '▶', bx + bw - 30, by + 22, '#fff', 12, 'center'); tx(c, `${verb} ${n * unit} ${TM('gold')}`, bx + bw - 10, by + 42, '#ffffff', 9, 'right'); tx(c, `(さいだい ${max})`, bx + 10, by + 42, '#aab', 8); } };
    u.hit = (px, py) => (py < by || py > by + 60 || px < bx || px > bx + bw ? -2 : px < bx + bw / 3 ? -4 : px > bx + bw * 2 / 3 ? -3 : 0);
    UI.push(u);
    try { for (;;) { const k = await key(); const d = k === 'right' ? 1 : k === 'left' ? -1 : k === 'up' ? 10 : k === 'down' ? -10 : 0;
      if (d) { n = Math.abs(d) === 1 ? ((n - 1 + d + max) % max) + 1 : Math.max(1, Math.min(max, n + d)); AU.se('cursor'); continue; }
      if (k === 'a') { AU.se('ok'); return n; } if (k === 'b') { AU.se('cancel'); return 0; } } } finally { rmUI(u); }
  };
  // マップの 宝箱: まだ あけていない かず
  const chestLeft = () => evs.filter(e => e.pg && /(^|:)chest$/.test(e.pg.spr || '')).length;
  // むずかしさ: 遊ぶ人が オプションで えらぶ (0 = 作者の おすすめ)
  const effDiff = () => (!P.noDiff && GO.diff > 0 ? ['easy', 'normal', 'hard'][GO.diff - 1] : P.diff);
  // マップの 全体図 (メニューの「ちず」)
  const mapView = async () => {
    if (miniFor !== map) buildMini(); const z = Math.max(0.5, Math.min(8, (W - 16) / map.w, (H - 44) / map.h)), mw0 = map.w * z, mh0 = map.h * z, x0 = Math.round((W - mw0) / 2), y0 = Math.round(26 + (H - 34 - mh0) / 2);
    const u = { draw: c => { c.fillStyle = 'rgba(0,0,0,.8)'; c.fillRect(0, 0, W, H); winBox(c, 4, 4, W - 8, 18); tx(c, '🗺 ' + (map.name || ''), 12, 8, '#ffffff', 9); tx(c, 'A・B とじる', W - 12, 8, '#aab', 8, 'right');
      c.save(); c.imageSmoothingEnabled = false; c.drawImage(miniCv, 0, 0, map.w, map.h, x0, y0, mw0, mh0); c.strokeStyle = '#fff'; c.strokeRect(x0 - 0.5, y0 - 0.5, mw0 + 1, mh0 + 1); const d = Math.max(2, z);
      evs.forEach(e => { if (!e.pg || e.gone || !e.pg.spr || e.pg.spr === 'none') return; const ch = /(^|:)chest$/.test(e.pg.spr), dr = /door|stairs|warp/.test(e.pg.spr) || (e.pg.cmds || []).some(q => q && q.c === 'move'); if (!ch && !dr && e.pg.spr.startsWith('o:')) return; c.fillStyle = ch ? '#ffb040' : dr ? '#8cd8ff' : String(e.ev.id).startsWith('sym') ? '#ff5a5a' : '#ffe680'; c.fillRect(x0 + e.x * z + (z - d) / 2, y0 + e.y * z + (z - d) / 2, d, d); });
      c.fillStyle = Math.floor(t * 3) % 2 ? '#ff3a3a' : '#ffffff'; c.fillRect(x0 + pl.x * z + z / 2 - d / 2 - 1, y0 + pl.y * z + z / 2 - d / 2 - 1, d + 2, d + 2); c.restore();
      const LG = [['じぶん', '#ff3a3a'], ['でぐち', '#8cd8ff'], ['たからばこ', '#ffb040'], ['ひと', '#ffe680']]; c.font = FONT(8); let lx = W / 2 - LG.reduce((a, q) => a + mw(q[0]) + 16, 0) / 2; LG.forEach(([s, col]) => { c.fillStyle = col; c.fillRect(lx, H - 10, 6, 6); tx(c, s, lx + 8, H - 12, '#ccd', 8); lx += mw(s) + 16; }); } };
    u.hit = () => -2; UI.push(u); AU.se('ok'); try { for (;;) { const k = await key(); if (k === 'a' || k === 'b') break; } } finally { rmUI(u); }
  };
  // プレイデータ (メニュー): あそんだ 時間・歩数・戦闘の きろく
  const PS = () => st.ps || (st.ps = { bat: 0, win: 0, run: 0, kill: 0, gold: 0 });
  const playRec = async () => {
    const p = PS(), BKn = Object.keys(st.book || {}).length, R0 = [['あそんだ 時間', ptStr(st.pt)], ['あるいた 歩数', `${st.steps | 0} 歩`], ['たたかった 回数', `${p.bat} 回`], ['かった 回数', `${p.win} 回`], ['にげた 回数', `${p.run} 回`], ['たおした 敵', `${p.kill} 体`], ['見つけた 敵の しゅるい', `${BKn} しゅ`], ['戦闘で 手に入れた お金', `${p.gold} ${TM('gold')}`], ['いまの お金', `${st.gold} ${TM('gold')}`]];
    const bw = Math.min(W - 16, 220), bh = R0.length * 14 + 30, bx = (W - bw) / 2, by = Math.max(4, (H - bh) / 2 - 20);
    const u = { draw: c => { winBox(c, bx, by, bw, bh); tx(c, '📊 プレイデータ', bx + 10, by + 6, '#8cd8ff', 10); R0.forEach(([a, v], i) => { tx(c, a, bx + 12, by + 24 + i * 14, '#ffffff', 10); tx(c, v, bx + bw - 12, by + 24 + i * 14, '#ffe680', 10, 'right'); }); } };
    u.hit = () => -2; UI.push(u); AU.se('ok'); try { for (;;) { const k = await key(); if (k === 'a' || k === 'b') break; } } finally { rmUI(u); }
  };
  // いちど よんだ 会話: Ctrl・MSG ボタン ながおしの あいだ とばす
  let readSet = new Set(), skipK = false;
  const hashT = s => { let h = 5381; for (let i = 0; i < s.length; i++) h = ((h << 5) + h + s.charCodeAt(i)) | 0; return (h >>> 0).toString(36); };
  const readLoad = () => { try { readSet = new Set(JSON.parse(localStorage.getItem('rpgRead:' + P.id) || '[]')); } catch { readSet = new Set(); } };
  const readAdd = text => { if (P.noSkip || !text) return; const h = hashT(String(text)); if (readSet.has(h)) return; readSet.add(h); if (readSet.size > 5000) readSet = new Set([...readSet].slice(-4000)); try { localStorage.setItem('rpgRead:' + P.id, JSON.stringify([...readSet])); } catch {} };
  const skipOn = () => skipK && !P.noSkip;
  // ショップ: だれも そうび できない ものを まとめて うる
  const junkList = () => { const mem = [...st.party, ...RES()]; return itemList(it => isEquip(P, it) && !it.curse && (it.price | 0) > 0 && !mem.some(m => canEquip(P, { cats: catsOf(m), wts: wtsOf(m) }, m.a, it))); };
  const sellJunk = async () => { const L = junkList(); if (!L.length) { await message('いらない ものは ないようです。'); return; }
    const tot = L.reduce((a, x) => a + Math.floor(IT(x.id).price / 2) * (st.items[x.id] || 0), 0), nm = L.slice(0, 4).map(x => `${IT(x.id).name}${st.items[x.id] > 1 ? '×' + st.items[x.id] : ''}`).join('、') + (L.length > 4 ? ` ほか${L.length - 4}しゅるい` : '');
    if (!(await askYN(`だれも そうび できない ものを ぜんぶ ${tot}ゴールドで かいとります。\n(${nm})`))) return; L.forEach(x => { st.items[x.id] = 0; }); st.gold += tot; AU.se('item'); await message('まいど ありがとう！'); };
  const optMenu = async () => {
    const R = [...(P.noDash ? [] : [['dash', 'ダッシュ', ['オフ', 'オン'], 'オンで 速く 歩く (Shift を おす あいだは 反対)']]), ['msg', '文字の はやさ', ['おそい', 'ふつう', 'はやい', 'いっしゅん']], ...(P.noAmsg ? [] : [['amsg', '会話の オート送り', ['オフ', 'オン'], 'オンで 会話が 自動で すすむ (M キー・MSG ボタンでも かえられる)']]), ['bspd', '戦闘の はやさ', ['ふつう', 'はやい', 'とても はやい']], ...(P.noDiff ? [] : [['diff', 'むずかしさ', ['おすすめ', 'かんたん', 'ふつう', 'むずかしい'], `敵の 強さ (おすすめ = ${(DIFFS[P.diff] || DIFFS.normal).n})`]]), ['bgm', 'BGM', null], ['se', '効果音', null]];
    const lab = r => { const v = GO[r[0]]; return r[2] ? r[2][v] : `${'■'.repeat(v)}${'□'.repeat(10 - v)} ${v}`; };
    const its = [...R.map(r => ({ t: r[1], r: lab(r), h: r[3] || '左右で かえる' })), { t: 'はじめに もどす', h: 'オプションを さいしょの 設定に もどす' }, { t: 'とじる' }];
    const set = (i, d) => { const r = R[i]; if (!r) return; const n = r[2] ? r[2].length : 11; GO[r[0]] = ((GO[r[0]] | 0) + d + n) % n; its[i].r = lab(r); goSave(); if (r[0] === 'se') AU.se('ok'); if (r[0] === 'amsg' && opts.onAmsg) opts.onAmsg(!!GO.amsg); };
    let sel = 0;
    for (;;) {
      const i = await choose(its, { x: 8, y: 30, w: Math.min(W - 16, 232), title: 'オプション', sel, help: true, onLR: (d, q) => set(q, d) }); if (i < 0 || i === its.length - 1) break; sel = i;
      if (i === R.length) { GO = { ...GO_DEF }; R.forEach((r, j) => { its[j].r = lab(r); }); goSave(); if (opts.onAmsg) opts.onAmsg(!!GO.amsg); continue; }
      set(i, 1);
    }
  };
  const menu = async () => {
    busy = true; AU.se('ok'); const pw = partyWin(), gw = goldWin(); UI.push(pw, gw); let msel = 0;
    try {
      for (;;) {
        const MF = ['m_item', 'm_skill', 'm_equip', 'm_status', 'm_order', 'm_tac', 'm_quest', 'm_rec', 'm_opt', 'm_heal', 'm_save', 'title'], MK = [...MF.slice(0, 8), 'm_map', 'm_play', ...MF.slice(8)].filter(q => !(q === 'm_opt' && P.noOpt) && !(q === 'm_heal' && P.noHealAll) && !(q === 'm_map' && P.noMapView) && !(q === 'm_play' && P.noStats));
        const ML = MK.map(q => (q === 'title' ? (opts.test ? 'テストをおわる' : CN('m_title')) : CN(q)));
        const cl = P.noChest ? -1 : chestLeft(), cu = cl > 0 ? { draw: c => { const s = `🎁 このマップの 宝箱 のこり ${cl}`; c.font = FONT(9); const bw = mw(s) + 14; winBox(c, W - bw - 4, H - 66, bw, 16); tx(c, s, W - 11, H - 62, '#ffffff', 9, 'right'); } } : null; if (cu) UI.push(cu);
        // 2れつの メニュー (たて長に ならない ように)。お金の まどは メニューの 下に ずらす
        cx.font = FONT(10); const mW = Math.min(W - 8, Math.max(132, ...ML.map(s => (mw(s) + 18) * 2))); gw.y = mW > W - 92 ? 4 + Math.ceil(ML.length / 2) * (H > H0 ? 15 : 12) + 10 + 4 : 4;
        const k0r = await choose(ML, { x: 4, y: 4, w: mW, cols: 2, rows: Math.ceil(ML.length / 2), compact: true, sel: Math.min(msel, ML.length - 1) }); if (k0r >= 0) msel = k0r; if (cu) rmUI(cu); gw.y = 4;
        if (MK[k0r] === 'm_map') { await mapView(); continue; } if (MK[k0r] === 'm_play') { await playRec(); continue; }
        const k0 = k0r < 0 ? -1 : MF.indexOf(MK[k0r]);
        if (k0 === 4) { await orderMenu(); continue; }
        if (k0 === 5) { await tacMenu(); continue; }
        if (k0 === 6) { await questMenu(); continue; }
        if (k0 === 7) { await recMenu(); if (warpFlag) { warpFlag = false; break; } continue; }
        if (k0 === 8) { await optMenu(); continue; }
        if (k0 === 9) { await healAll(); continue; }
        const k = k0 > 9 ? k0 - 6 : k0;
        if (k < 0) break;
        if (k === 0) { let isel = P.noSort ? 0 : 1; for (;;) { const L0 = itemList(); if (!L0.length) { await message('どうぐを もっていない。'); break; } const so = ISORT.find(q => q[0] === (st.isort || 'get')) || ISORT[0], ns = P.noSort ? 0 : 1, L = [...(ns ? [{ t: '⇅ ならびかえ', r: so[1] }] : []), ...L0]; cx.font = FONT(H > H0 ? 11 : 10); const i = await choose(L, { x: 4, y: 4, w: Math.min(W - 8, Math.max(170, ...L.map(x => mw(x.t) + mw(x.r || '') + 42 + (x.ic ? 13 : 0)))), rows: 7, resv: 74, sel: Math.min(isel, L.length - 1), panel: (c, q, px, py, pb) => L[q] && L[q].id && itInfo(c, IT(L[q].id), 4, pb, Math.min(W - 8, 236), true) }); if (i < 0) break; isel = i; if (ns && i === 0) { st.isort = ISORT[(ISORT.indexOf(so) + 1) % ISORT.length][0]; continue; } await useItem(L[i].id); if (warpFlag) break; } seeAll(); if (warpFlag) { warpFlag = false; break; } }
        if (k === 1) { const mi = await pickMember('だれの わざ？'); if (mi < 0) continue; const m = st.party[mi], L = skillsOf(m), lc = spCands(m).length ? 1 : 0; if (!L.length && !lc) { await message('つかえる わざが ない。'); continue; }
          const FK = ['heal', 'healall', 'revive', 'mpheal', 'cure'];
          const j0 = await choose([...(lc ? [{ t: '📘 わざを おぼえる', r: spOf(m) + 'SP', h: 'スキルポイントで あたらしい わざを おぼえる' }] : []), ...L.map(s => ({ ic: s.icon, t: s.name, r: mpCost(m, s) + 'MP', dis: !FK.includes(s.kind) || !canUse(m, s) || m.hp <= 0 }))], { x: 4, y: 4, w: 170, help: true, resv: 74, panel: (c, q, px, py, pb) => { const s = L[q - lc]; if (s) skInfo(c, m, s, 4, pb, Math.min(W - 8, 236), true); } }); if (j0 < 0) continue; if (lc && j0 === 0) { await learnMenu(m); continue; } const s = L[j0 - lc];
          const tg = s.kind === 'healall' || s.allP ? 0 : s.self ? st.party.indexOf(m) : await pickMember(`${s.name}を だれに？`, { alive: s.kind !== 'revive' }); if (tg < 0) continue;
          m.mp -= mpCost(m, s); if (s.hpc) m.hp = Math.max(1, m.hp - s.hpc);
          for (const x of s.kind === 'healall' ? st.party.filter(x => x.hp > 0) : s.allP ? st.party.filter(x => s.kind === 'revive' ? x.hp <= 0 : x.hp > 0) : [st.party[tg]]) { const xs = stat(x), v = skVal(s, m, x);
            if (s.kind === 'revive') { if (x.hp <= 0) x.hp = Math.max(1, Math.round(xs.hp * (s.power || 50) / 100)); }
            else if (s.kind === 'mpheal') x.mp = Math.min(xs.mp, x.mp + v);
            else if (s.kind === 'cure') x.ail = null;
            else { x.hp = Math.min(xs.hp, x.hp + v); if (s.cure) x.ail = null; } }
          AU.se('heal'); await message(`${stat(m).name}は ${s.name}を となえた！`); }
        if (k === 2) { const mi = await pickMember('だれの そうび？'); if (mi < 0) continue; const m = st.party[mi]; for (;;) { const S = slotsM(m), E = eqOf(m), s0 = stat(m);
          const sl = await choose([...S.map((x, i) => ({ t: x.n || '?', r: IT(E[i]) ? IT(E[i]).name : 'なし' })), ...(P.noBest ? [] : [{ t: '⭐ さいきょう そうび', h: '能力が いちばん 高く なる ように 自動で そうびする' }])], { x: 4, y: 24, w: 170, title: s0.name + ` ${TM('atk')}${s0.atk} ${TM('def')}${s0.def}`, rows: Math.min(9, S.length + 1), help: true }); if (sl < 0) break;
          if (sl === S.length) { const n = bestEquip(m); AU.se(n ? 'item' : 'buzz'); await message(n ? `${s0.name}は いちばん つよい そうびに かえた！` : 'いまの そうびが いちばん つよい。'); continue; }
          const kind = S[sl].t, L = [{ id: '', t: 'はずす' }, ...itemList(it => slotFits(m, kind, it)).map(x => canEquip(P, { cats: catsOf(m), wts: wtsOf(m) }, m.a, IT(x.id)) ? x : { ...x, dis: true, h: `${s0.name}は そうびできない` + (IT(x.id).desc ? '　' + IT(x.id).desc : '') })]; if (IT(E[sl]) && IT(E[sl]).curse) { AU.se('buzz'); await message(`${IT(E[sl]).name}は のろわれていて はずせない！`); continue; }
          const ew = Math.min(170, W - 96), j = await choose(L, { x: 4, y: 24, w: ew, help: true, sel: Math.max(0, L.findIndex(q => q.id && q.id === E[sl])), panel: (c, q, px) => L[q] && eqPanel(c, m, sl, L[q].id, px, 24, W - px - 4, L[q].dis) }); if (j < 0) continue;
          if (E[sl]) st.items[E[sl]] = (st.items[E[sl]] || 0) + 1; E[sl] = L[j].id; if (L[j].id) st.items[L[j].id]--; if (IT(L[j].id) && IT(L[j].id).curse) { AU.se('buzz'); await message(`${s0.name}は ${IT(L[j].id).name}に のろわれてしまった！`); } else AU.se('item'); } }
        if (k === 3) { const mi = await pickMember('だれの つよさ？'); if (mi < 0) continue; const m = st.party[mi], s = stat(m), nx = expFor(m.lv + 1, m) - m.exp; const u = { draw: c => { winBox(c, 20, 14, W - 40, H - 66); const fi = s.mon ? enemyCv(s.mon, P) : faceImg(s.face || (s.spr && s.spr.startsWith('pc:') ? s.spr : ''), P); if (fi) { c.save(); c.imageSmoothingEnabled = true; c.drawImage(fi, 28, 18, 26, 26); c.restore(); c.strokeStyle = '#ffffff'; c.lineWidth = 1; c.strokeRect(28, 18, 26, 26); } else drawSprite(c, s.spr, 33, 23, 0, Math.floor(t * 2), P); tx(c, s.name, 60, 26, '#ffe680', 11); tx(c, `${TM('lv')} ${m.lv}`, 140, 26); [[TM('hp'), `${m.hp} / ${s.hp}`], [TM('mp'), `${m.mp} / ${s.mp}`], [TM('atk'), s.atk], [TM('def'), s.def], [TM('mat'), s.mat], [TM('mdf'), s.mdf], [TM('spd'), s.spd], ...slotsM(m).map((x, i) => [x.n || '?', IT(eqOf(m)[i]) ? IT(eqOf(m)[i]).name : 'なし']), ...(clsOf(m) ? [['職業', clsOf(m).name]] : []), ...(spAny() ? [['SP', String(spOf(m))]] : []), ...passOf(m).map(x => ['パッシブ', x.name]), [`つぎの${TM('lv')}まで`, nx]].forEach(([a, b], i, R) => { const lh = Math.min(8.8, (H - 66 - 34) / R.length), fs = lh < 8 ? 7 : 9; tx(c, a, 30, 44 + i * lh, '#a8b0d8', fs); tx(c, String(b), W - 30, 44 + i * lh, '#ffffff', fs, 'right'); }); } }; UI.push(u); for (;;) { const kk = await key(); if (kk === 'a' || kk === 'b') break; } rmUI(u); AU.se('cancel'); }
        if (k === 4) { await saveMenu(); }
        if (k === 5) { if (await askYN(opts.test ? 'テストプレイを おわりますか？' : 'タイトルに もどりますか？')) { rmUI(pw); rmUI(gw); busy = false; if (opts.test && opts.onQuit) return opts.onQuit(); return title(); } }
      }
    } finally { rmUI(pw); rmUI(gw); }
    busy = false; autoCheck();
  };

  /* ---------- お店・宿屋 ---------- */
  // ショップ: この 装備を つけたら どう かわるか (仲間ごと)。つけられない 人は 「×」
  const eqCmp = (m, it) => {
    const S = slotsM(m), E = eqOf(m), fit = S.map((s, i) => i).filter(i => slotFits(m, S[i].t, it)); if (!fit.length) return null;
    if (!canEquip(P, { cats: catsOf(m), wts: wtsOf(m) }, m.a, it)) return { no: true };
    if (fit.some(i => E[i] === it.id)) return { now: true };
    const i = fit.find(q => !E[q]) ?? fit[0], m2 = { ...m, eq: [...E] }; m2.eq[i] = it.id; const a = stat(m), b = stat(m2);
    return { d: TR_ST.map(k => [k, b[k] - a[k]]).filter(([, v]) => v) };
  };
  const shopPanel = (c, it, x, y, w) => {
    if (!it || !['weapon', 'armor', 'shield', 'acc'].includes(it.kind) && !st.party.some(m => slotsM(m).some(s => slotFits(m, s.t, it)))) return;
    const R = st.party.map(m => [m, eqCmp(m, it)]).filter(([, r]) => r); if (!R.length) return;
    const lh = Math.min(20, Math.max(14, (H - y - 34) / R.length)), h = R.length * lh + 8; winBox(c, x, y, w, h);
    R.forEach(([m, r], i) => { const s = stat(m), yy = y + 5 + i * lh;
      const fi = s.mon ? enemyCv(s.mon, P) : faceImg(s.face || (s.spr && s.spr.startsWith('pc:') ? s.spr : ''), P), fs = lh >= 18 ? 12 : 10;
      if (fi) { c.save(); c.imageSmoothingEnabled = true; c.drawImage(fi, x + 4, yy, fs, fs); c.restore(); } else drawSprite(c, s.spr, x + 2, yy - 2, 0, 0, P);
      tx(c, s.name, x + 6 + fs, yy + 1, r.no ? '#7a7f99' : '#ffffff', 8);
      const y2 = lh >= 18 ? yy + 10 : yy + 1, x2 = lh >= 18 ? x + 6 + fs : x + w - 6, al = lh >= 18 ? 'left' : 'right';
      if (r.no) tx(c, '× 装備できない', x2, y2, '#7a7f99', 8, al);
      else if (r.now) tx(c, 'E 装備中', x2, y2, '#ffe680', 8, al);
      else if (!r.d.length) tx(c, '= かわらない', x2, y2, '#a8b0d8', 8, al);
      else { const t = r.d.slice(0, 3).map(([k, v]) => `${k === 'hp' || k === 'mp' ? TM(k) : TS1(k)}${v > 0 ? '▲' : '▼'}${Math.abs(v)}`).join(' '); tx(c, t, x2, y2, r.d.some(([, v]) => v > 0) ? '#8cff9a' : '#ff8c8c', 8, al); }
    });
  };
  // そうび画面: えらんで いる 装備に かえたら 能力が どう なるか (いま → あと)
  const eqPanel = (c, m, sl, id, x, y, w, no) => {
    const E = eqOf(m), m2 = { ...m, eq: [...E] }; m2.eq[sl] = id; const a = stat(m), b = stat(m2), lh = 11, ks = ['atk', 'def', 'mat', 'mdf', 'spd', 'hp', 'mp'];
    const h = 8 + 13 + ks.length * lh; winBox(c, x, y, w, h);
    tx(c, no ? '× 装備できない' : E[sl] === id ? 'E 装備中' : 'そうびすると', x + 6, y + 5, no ? '#7a7f99' : '#ffe680', 8);
    ks.forEach((k, i) => { const yy = y + 18 + i * lh, d = b[k] - a[k], col = no || !d ? '#ffffff' : d > 0 ? '#8cff9a' : '#ff8c8c';
      tx(c, k === 'hp' || k === 'mp' ? TM(k) : TS1(k), x + 6, yy, '#a8b0d8', 8); tx(c, String(a[k]), x + w - 34, yy, '#ffffff', 8, 'right');
      if (!no) { tx(c, '→', x + w - 30, yy, '#a8b0d8', 8); tx(c, String(b[k]), x + w - 6, yy, col, 8, 'right'); } });
  };
  const shop = async ids => {
    const gw = goldWin(); UI.push(gw);
    try {
      await message('いらっしゃい！ なんの ごようですか？');
      for (;;) {
        const SL = ['かう', 'うる', ...(P.noJunk ? [] : ['いらないものを うる']), 'やめる'], k = await choose(SL, { x: 4, y: 4 }); if (k < 0 || k === SL.length - 1) break;
        if (k === 2) { await sellJunk(); continue; }
        if (k === 0) { for (;;) { const L = ids.map(IT).filter(Boolean).map(it => ({ id: it.id, ic: it.icon, t: it.name, r: it.price + TM('gold'), h: it.desc + (st.items[it.id] ? `(もっている:${st.items[it.id]})` : '') })); const hasEq = L.some(q => { const it = IT(q.id); return st.party.some(m => eqCmp(m, it)); }), lw = hasEq ? (cx.font = FONT(10), Math.min(200, W - 92, Math.max(120, ...L.map(q => mw(q.t) + mw(q.r) + 16 + 26 + (q.ic ? 13 : 0))))) : 200; const i = await choose(L, { x: 4, y: 28, w: lw, help: true, title: 'なにを かいますか？', panel: hasEq ? (c, j, px) => shopPanel(c, IT(L[j] && L[j].id), px, 28, W - px - 4) : null }); if (i < 0) break; const it = IT(L[i].id); if (st.gold < it.price) { AU.se('buzz'); await message('お金が たりないようです。'); continue; } const mxB = Math.max(1, Math.min(99 - (st.items[it.id] || 0), it.price > 0 ? Math.floor(st.gold / it.price) : 99)); const nb = P.noBulk || mxB <= 1 ? ((await askYN(`${it.name}は ${it.price}ゴールドです。かいますか？`)) ? 1 : 0) : await askNum(`${it.name}を いくつ かいますか？`, mxB, it.price, 'ごうけい'); if (!nb) continue; st.gold -= it.price * nb; st.items[it.id] = (st.items[it.id] || 0) + nb; AU.se('item'); await message('まいど ありがとう！'); } }
        if (k === 1) { for (;;) { const L = itemList(it => it.kind !== 'key').map(x => ({ ...x, r: Math.floor(IT(x.id).price / 2) + TM('gold') })); if (!L.length) { await message('うれるものを もっていないようです。'); break; } const i = await choose(L, { x: 4, y: 28, w: 200, resv: 74, title: 'なにを うりますか？', panel: (c, q, px, py, pb) => L[q] && itInfo(c, IT(L[q].id), 4, pb, Math.min(W - 8, 236), true) }); if (i < 0) break; const it = IT(L[i].id), pr = Math.floor(it.price / 2), mxS = st.items[it.id] || 0; const ns = P.noBulk || mxS <= 1 ? ((await askYN(`${it.name}なら ${pr}ゴールドで かいとります。`)) ? 1 : 0) : await askNum(`${it.name}を いくつ うりますか？`, mxS, pr, 'うりね'); if (!ns) continue; st.items[it.id] -= ns; st.gold += pr * ns; AU.se('item'); } }
      }
      await message('また どうぞ！');
    } finally { rmUI(gw); }
  };
  const inn = async price => {
    const gw = goldWin(); UI.push(gw);
    try {
      if (!(await askYN(`たびの やどやへ ようこそ。ひとばん ${price}ゴールドです。とまりますか？`))) return message('また どうぞ。');
      if (st.gold < price) { AU.se('buzz'); return message('お金が たりないようです…'); }
      st.gold -= price; await fadeTo(1, 500); AU.se('inn'); [...st.party, ...RES()].forEach(m => { const s = stat(m); m.hp = s.hp; m.mp = s.mp; }); await sleep(1600); await fadeTo(0, 500); await message('おはようございます。いってらっしゃい！');
    } finally { rmUI(gw); }
  };

  /* ---------- たたかい ---------- */

  // 時間ゲージ (サイドビュー): すばやさで ゲージが たまり、たまった 人から 行動する。コマンドを えらぶ あいだと 行動中は とまる
  const ATB_SEC = 2.2; // ふつうの すばやさで たまるまでの 秒
  const atbLoop = async (pw, say, canRun) => {
    const G = B.atb = new Map(), all = () => [...st.party.filter(m => m.hp > 0), ...B.en.filter(b => b.hp > 0)], isE = x => B.en.includes(x);
    const spdOf = x => Math.max(1, isE(x) ? (x.e.spd || 1) * bm(x, 'spd') : stat(x).spd * bm(x, 'spd'));
    B.spdOf = spdOf; B.atbCur = null;
    st.party.forEach(m => G.set(m, B.pre === 'p' ? 1 : B.pre === 'e' ? 0 : 0.2 + Math.random() * 0.5));
    B.en.forEach(b => G.set(b, B.pre === 'e' ? 1 : B.pre === 'p' ? 0 : Math.random() * 0.4));
    B.turn = 1; let acts = 0;
    for (;;) {
      if (dbg.win) { B.en.forEach(b => { b.hp = 0; }); await say('🛠 テスト: 敵を ぜんぶ たおした！', 500); return 'win'; }
      if (SIM && B.turn > 60) return 'draw';
      let L = all(); if (!L.length) return 'lose';
      const avg = L.reduce((a, x) => a + spdOf(x), 0) / L.length, rate = x => spdOf(x) / avg / ATB_SEC;
      let ready = L.find(x => (G.get(x) || 0) >= 1);
      if (!ready) {
        if (SIM) { const need = Math.min(...L.map(x => (1 - (G.get(x) || 0)) / rate(x))); L.forEach(x => G.set(x, Math.min(1, (G.get(x) || 0) + need * rate(x)))); ready = L.reduce((a, x) => ((1 - (G.get(x) || 0)) < (1 - (G.get(a) || 0)) ? x : a)); }
        else { B.text = ''; let last = performance.now(); while (!ready) { await sleep(30); const now = performance.now(), dt = Math.min(0.1, (now - last) / 1000) * (fast ? 3 : 1); last = now; L = all(); L.forEach(x => G.set(x, Math.min(1, (G.get(x) || 0) + dt * rate(x)))); ready = L.find(x => G.get(x) >= 1); } }
      }
      G.set(ready, 0); B.atbCur = ready;
      if (!isE(ready)) {
        const m = ready, i = st.party.indexOf(m); m.guard = false; let a;
        if (autoBat || (m.tac && m.tac !== 'manual')) a = { t: 'auto' };
        else { AU.se('cursor'); B.act = i; pw.hi = i; B.text = `${stat(m).name}は どうする？`; do a = await partyCmd(m, canRun); while (a === 'back'); B.act = -1; pw.hi = -1; }
        if (a.t === 'run') { await say(`${leader()}たちは にげだした！`, 500); if (dbg.run || Math.random() < 0.6) { AU.se('run'); await say('うまく にげきれた！', 700); return 'run'; } await say('しかし まわりこまれてしまった！', 800); }
        else { if (a.t === 'guard') m.guard = true; B.doer = m; if (await ailBefore(m, say)) await doAct(m, a, say); B.doer = null; }
        await ailAfter(m, say);
      } else {
        const b = ready; if (b.brkT) await say(`${b.name}は くずれて うごけない！`, 450); else if (await ailBefore(b, say)) await enemyAct(b, say);
        await ailAfter(b, say);
      }
      B.atbCur = null; await autoTrans(say);
      if (B.en.every(b => b.hp <= 0)) return 'win';
      if (dbg.god) st.party.forEach(m => { if (m.hp <= 0) m.hp = 1; });
      if (st.party.every(m => m.hp <= 0)) { if (B.sum) await endSum(say); if (st.party.every(m => m.hp <= 0)) return 'lose'; }
      // 生きている 人数ぶん 行動したら 1ターン (まほうの ききめ などが すすむ)
      if (++acts >= all().length) {
        acts = 0;
        if (B.sum && B.turn > B.sum.tn && --B.sum.t <= 0) await endSum(say);
        for (const b of B.en) if (b.brkT && B.turn >= b.brkT && b.hp > 0) { b.brkT = 0; b.bk = b.e.brk | 0; await say(`${b.name}は たちなおった。`, 450); }
        await buffTick(say); await regenTick(say); await formTick(say); B.turn++;
      }
    }
  };
  const battle = async (ids, o = {}) => {
    const lvOf = e => o.lv > 0 ? o.lv : (map && map.enc && map.enc.lv > 0 && !o.fixed ? map.enc.lv : e.lv || 1);
    const prev = AU.cur(); AU.se('enc');
    const snap = !P.noRetry && !SIM && !o.noRetry ? JSON.stringify(st) : null; let retry = false; if (!SIM) PS().bat++;
    for (let i = 0; i < 6; i++) { flashA = i % 2 ? 0 : 0.8; await sleep(70); } flashA = 0;
    const cnt = {}; ids.forEach(id => (cnt[id] = (cnt[id] || 0) + 1)); const seen = {};
    st.party.forEach(m => { m.stance = ""; }); B = { form: new Map(), used: new Set(), sts: new Map(), join: !o.boss && !o.noJoin, en: ids.map(id => EN(id)).filter(Boolean).map(e0 => { const e = enemyAt(e0, lvOf(e0), effDiff()); seen[e.id] = (seen[e.id] || 0) + 1; return { e, hp: e.hp, mp: e.mp || 0, name: e.name + (cnt[e.id] > 1 ? 'ABCDEF'[seen[e.id] - 1] : ''), x: 0, fl: 0, dead: 0, def: false }; }), pop: [], fx: [], text: '', bg: o.bg || 'field', act: -1, sel: -1, hurt: -1, it0: performance.now(), itD: o.boss ? 900 : 350, boss: !!o.boss };
    if (!B.en.length) { B = null; return 'win'; } B.lvOf = lvOf;
    const SEEN = st.seen || (st.seen = {}); B.en.forEach(b => { SEEN[b.e.id] = 1; b.bk = b.e.brk | 0; });
    B.pre = o.pre || nextPre; nextPre = null;
    layoutEn();
    mode = 'battle'; if (opts.onBattle) opts.onBattle(true); AU.bgm(o.bgm || (o.boss ? P.bossBgm || 'boss' : (map && map.bbgm) || P.bbgm || 'battle'));
    const pw = partyWin(true); UI.push(pw);
    const say = async (s, ms = 700) => { B.text = s; await sleepOrKey(ms); };
    let res = null;
    try {
      await sleep(B.itD); if (B.boss) { flashA = 0.8; shakeT = 0.5; AU.se('crit'); await sleep(250); }
      await say(B.en.length > 1 ? `${B.en[0].name}たちが あらわれた！` : `${B.en[0].name}が あらわれた！`, 1000);
      if (B.pre === 'p') { AU.se('ok'); await say('うしろを とった！ せんせい こうげきの チャンス！', 900); } else if (B.pre === 'e') { AU.se('damage'); shakeT = 0.3; await say('うしろから おそわれた！ ふいうちだ！', 900); }
      { const EL = allEls(P).map(a => [a[1], envMul(a[0])]), up = EL.filter(x => x[1] > 1).map(x => x[0]), dn = EL.filter(x => x[1] < 1).map(x => x[0]);
        if (up.length || dn.length) await say(`この ばしょでは ${[up.length ? up.join('・') + 'が つよく' : '', dn.length ? dn.join('・') + 'が よわく' : ''].filter(Boolean).join('、')} なる！`, 900); }
      if (SIDE()) res = await atbLoop(pw, say, o.esc !== false && !o.boss);
      while (!res) {
        // コマンドをえらぶ
        if (dbg.win) { B.en.forEach(b => { b.hp = 0; }); await say('🛠 テスト: 敵を ぜんぶ たおした！', 500); res = 'win'; break; }
        const acts = []; let i = 0, ran = false; const amb = B.pre === 'e' && !B.turn;
        while (!amb && i < st.party.length) {
          const m = st.party[i]; if (m.hp <= 0) { acts[i] = null; i++; continue; }
          if (autoBat || (m.tac && m.tac !== 'manual')) { acts[i] = { t: 'auto' }; i++; continue; }
          B.act = i; pw.hi = i; B.text = `${stat(m).name}は どうする？`;
          const a = await partyCmd(m, o.esc !== false && !o.boss);
          if (a === 'back') { let j = i - 1; while (j >= 0 && (st.party[j].hp <= 0 || (st.party[j].tac && st.party[j].tac !== 'manual'))) j--; if (j >= 0) i = j; continue; }
          if (a.t === 'run') { B.act = -1; await say(`${leader()}たちは にげだした！`, 500); if (dbg.run || Math.random() < 0.6) { AU.se('run'); await say('うまく にげきれた！', 700); res = 'run'; } else await say('しかし まわりこまれてしまった！', 800); ran = true; break; }
          acts[i] = a; i++;
        }
        B.ord = null; B.act = -1; pw.hi = -1; if (res) break;
        B.turn = (B.turn || 0) + 1; if (SIM && B.turn > 60) { res = 'draw'; break; }
        // じゅんばん
        const order = [];
        if (!ran) st.party.forEach((m, k) => { if (acts[k]) order.push({ who: 'p', k, m, a: acts[k], sp: stat(m).spd * bm(m, 'spd') * rnd(0.8, 1.2) }); });
        if (!(B.pre === 'p' && B.turn === 1)) B.en.forEach((b, k) => { if (b.hp > 0) order.push({ who: 'e', k, sp: b.e.spd * bm(b, 'spd') * rnd(0.8, 1.2) }); });
        order.sort((a, b) => b.sp - a.sp); B.ord = P.noOrder ? null : order.map(x => x.who === 'p' ? { p: 1, o: x.m } : { o: B.en[x.k] }); B.ordI = 0;
        st.party.forEach(m => (m.guard = false)); order.forEach(x => { if (x.who === 'p' && x.a.t === 'guard') st.party[x.k].guard = true; });
        for (const x of order) {
          if (B.ord) B.ordI = order.indexOf(x);
          const who = x.who === 'p' ? x.m : B.en[x.k]; if (who.hp <= 0 || (x.who === 'p' && !st.party.includes(who))) continue;
          if (x.who === 'e' && who.brkT) { await say(`${who.name}は くずれて うごけない！`, 450); continue; }
          if (await ailBefore(who, say)) { if (x.who === 'p') await doAct(who, x.a, say); else await enemyAct(who, say); }
          await ailAfter(who, say); await autoTrans(say);
          if (B.en.every(b => b.hp <= 0)) { res = 'win'; break; }
          if (dbg.god) st.party.forEach(m => { if (m.hp <= 0) m.hp = 1; });
          if (st.party.every(m => m.hp <= 0)) { if (B.sum) await endSum(say); if (st.party.every(m => m.hp <= 0)) { res = 'lose'; break; } }
        }
        if (!res && B.sum && B.turn > B.sum.tn && --B.sum.t <= 0) await endSum(say);
        if (!res) for (const b of B.en) if (b.brkT && B.turn >= b.brkT && b.hp > 0) { b.brkT = 0; b.bk = b.e.brk | 0; await say(`${b.name}は たちなおった。`, 450); }
        if (!res) await buffTick(say);
        if (!res) await regenTick(say);
        if (!res) await formTick(say);
      }
      if (res === 'win') { if (B.sum) await endSum(say); if (SIDE()) { B.win = performance.now(); B.text = ''; B.act = -1; await sleep(1000); } await victory(); }
      if (res === 'lose') { AU.bgm('none'); AU.se('lose'); await say(`${leader()}たちは ぜんめつ してしまった…`, 1800);
        // バトルリトライ: この たたかいの はじめから やりなおせる
        if (snap) { const k = await choose(['🔄 たたかいの はじめから やりなおす', 'あきらめる'], { x: 8, y: (H >> 1) - 30, w: W - 16, cancel: false }); retry = k === 0; } }
      if (res === 'run' && !SIM) PS().run++;
    } finally { rmUI(pw); if (B && B.sum) { st.party = B.sum.saved; B.sum = null; } }
    st.party.forEach(m => { m.guard = false; delete m.ail; });
    lastTurns = B ? B.turn | 0 : 0; B = null; mode = 'map'; if (opts.onBattle) opts.onBattle(false); if (res !== 'lose') AU.bgm(prev === 'battle' || prev === 'boss' ? map.bgm : prev);
    if (retry) { st = JSON.parse(snap); st.ps = st.ps || {}; AU.bgm(prev); return battle(ids, o); }
    return res;
  };
  const partyCmd = async (m, canRun) => {
    for (;;) { if (autoBat) return { t: 'auto' };
      const SL = stcList(m), SKS = skillsOf(m), RAW0 = ((A(m.a) || {}).bcmd || []).filter(q => q && q.c), RAW = RAW0.length ? RAW0 : ((((P.classes || []).find(c => c.id === clsId(m)) || {}).bcmd) || []).filter(q => q && q.c), E = (RAW.length ? RAW : BCMD_DEF.map(c => ({ c }))).filter(q => (q.c !== 'b_stance' || SL.length) && (q.c !== 'sk' || SKS.some(s => s.id === q.s)) && (q.c !== 'sg' || SKS.some(s => (q.ss || []).includes(s.id))));
      const cov = new Set(); E.forEach(q => { if (q.c === 'sk') cov.add(q.s); if (q.c === 'sg') (q.ss || []).forEach(x => cov.add(x)); });
      const BL = E.map(q => String(q.n || '').trim() || (q.c === 'sk' ? SKS.find(s => s.id === q.s).name : q.c === 'sg' ? 'わざ' : CN(q.c)));
      if (!E.length) return { t: 'guard' };
      B.cw = Math.min(W - 70, Math.max(140, ...BL.map(s => (mw(s) + 24) * 2)));
      if (SIDE()) B.cw = Math.max(sideBox().xr - 6, ...BL.map(s => mw(s) + 26));
      const CM = P.noCurMem ? null : (m.cur || (m.cur = {})), cs0 = CM ? Math.max(0, E.findIndex(q => q.c === CM.c && (q.s || '') === (CM.s0 || ''))) : 0;
      const k0 = await choose(E.map((q, i) => ({ t: BL[i], dis: q.c === 'b_run' && !canRun })), SIDE() ? { x: 4, up: true, y: H - 4, w: B.cw, cancel: true, sel: cs0 } : { x: 4, up: true, y: H - 4, w: B.cw, cols: 2, cancel: true, sel: cs0 });
      if (CM && k0 >= 0) { CM.c = E[k0].c; CM.s0 = E[k0].s || ''; }
      if (k0 === -1) return autoBat ? { t: 'auto' } : 'back';   // AUTO ボタンで オートに なったら その 人から 自動
      const C = E[k0].c, k = { b_fight: 0, b_skill: 1, b_item: 2, b_guard: 3, b_run: 4, b_stance: 5 }[C] ?? 1;
      // わざを えらんだ あとの あいて えらび
      const skAct = async s => { if (s.rand) return { t: 'skill', s, tg: -2 }; if (s.self) return { t: 'skill', s, tg: st.party.indexOf(m) }; if (s.allP) return { t: 'skill', s, tg: -1 }; if (s.kind === 'atk' || s.kind === 'debuff' || s.kind === 'steal') { const tg = await pickEnemy(); return tg >= 0 ? { t: 'skill', s, tg } : null; } if (['heal', 'cure', 'buff', 'revive', 'mpheal'].includes(s.kind)) { const tg = await pickAlly(); return tg >= 0 ? { t: 'skill', s, tg } : null; } return { t: 'skill', s, tg: -1 }; };
      if (C === 'sk') { const s = SKS.find(z => z.id === E[k0].s); if (sealed(m) || !canUse(m, s)) { AU.se('buzz'); await say(sealed(m) ? `${stat(m).name}は わざを ふうじられている！` : (whyNot(m, s) || 'いまは つかえない！'), 500); continue; } const r = await skAct(s); if (r) return r; continue; }
      if (k === 5) { const cur = m.stance && SL.some(s => s.id === m.stance) ? m.stance : ''; const j = await choose([{ t: 'かまえない', r: cur ? '' : '✓', h: 'ふつうの じょうたいに もどる' }, ...SL.map(sc => ({ ic: sc.icon, t: sc.name, r: cur === sc.id ? '✓' : '', h: stcTxt(sc) }))], { x: 4, up: true, y: H - 4, w: 170, rows: 5, help: true });
        if (j < 0) continue; m.stance = j ? SL[j - 1].id : ''; AU.se('shield'); const nm0 = stat(m).name; B.text = j ? `${nm0}は ${SL[j - 1].name}の かまえを とった！` : `${nm0}は かまえを といた。`; if (j) fx('x:up1', ...memXY(m)); await sleep(700); B.text = `${nm0}は どうする？`; continue; }
      if (k === 0) { const tg = await pickEnemy(); if (tg >= 0) return { t: 'atk', tg }; }
      if (k === 1) {
        const L = C === 'sg' ? SKS.filter(s => (E[k0].ss || []).includes(s.id)) : SKS.filter(s => !cov.has(s.id)); if (!L.length || sealed(m)) { AU.se('buzz'); if (sealed(m)) await say(`${stat(m).name}は わざを ふうじられている！`, 500); continue; }
        const j = await choose(L.map(s => ({ ic: s.icon, t: s.name, r: mpCost(m, s) + 'MP', dis: !canUse(m, s), h: whyNot(m, s) })), { x: 4, up: true, y: H - 4, w: 182, rows: 4, sel: CM ? Math.max(0, L.findIndex(s => s.id === CM.sk)) : 0, panel: (c, q, px, py) => skInfo(c, m, L[q], 4, py, Math.min(W - 8, 236)) }); if (j < 0) continue;
        if (CM) CM.sk = L[j].id; const r = await skAct(L[j]); if (r) return r; continue;
      }
      if (k === 2) { const L = itemList(it => ['heal', 'mp', 'revive', 'cure'].includes(it.kind) && itWhereOk(it)); if (!L.length) { AU.se('buzz'); continue; } const j = await choose(L, { x: 4, up: true, y: H - 4, w: 170, rows: 4, sel: CM ? Math.max(0, L.findIndex(x => x.id === CM.it)) : 0, panel: (c, q, px, py) => L[q] && itInfo(c, IT(L[q].id), 4, py, Math.min(W - 8, 236)) }); if (j < 0) continue; if (CM) CM.it = L[j].id; const tg = IT(L[j].id).iscope === 'all' ? -1 : await pickAlly(true); if (tg >= 0) return { t: 'item', id: L[j].id, tg }; continue; }
      if (k === 3) return { t: 'guard' };
      if (k === 4) return { t: 'run' };
    }
  };
  // 戦闘の わざ・どうぐ: えらんで いる ものの 効果を リストの 上に 出す
  const SKK_N = { atk: '敵1体', all: '敵全体', heal: '仲間1人 回復', healall: '仲間全員 回復', cure: '状態異常を なおす', revive: '仲間1人 蘇生', mpheal: '仲間1人 MP回復', buff: '仲間1人', buffall: '仲間全員', debuff: '敵1体', debuffall: '敵全体', trans: '変身', steal: '敵1体から 盗む', summon: '召喚' };
  const SCP_N = { one: '単体', all: '全体', self: '自分', rand: 'ランダム1体' };
  const ITK_N = { heal: 'HP回復', mp: 'MP回復', revive: '蘇生', cure: '状態異常を なおす', warp: 'ワープ', learn: 'わざを おぼえる', weapon: '武器', armor: '防具', shield: '盾', acc: 'アクセサリー', key: '大事なもの' };
  // down: リストの 下に 出す (マップの メニュー)。ふつうは リストの 上
  const infoBox = (c, x, y, w, head, right, line2, desc, down) => {
    const h = desc ? 40 : 28, yy = down ? y + 2 : y - h - 2; winBox(c, x, yy, w, h);
    tx(c, head, x + 8, yy + 5, '#ffe680', 9); if (right) tx(c, right, x + w - 8, yy + 5, '#a8b0d8', 8, 'right');
    tx(c, line2, x + 8, yy + 17, '#8cd8ff', 8); if (desc) tx(c, desc, x + 8, yy + 28, '#ffffff', 8);
  };
  const skInfo = (c, m, s, x, y, w, down) => { if (!s) return;
    const el = elOf(s), elN = el ? (allEls(P).find(q => q[0] === el) || [0, el])[1] : '', bs = s.bst ? (s.bn < 0 || /debuff/.test(s.kind) ? `${TM(s.bst)}ダウン` : `${TM(s.bst)}アップ`) : '';
    const L2 = [SKK_N[s.kind] || '', s.scope && SCP_N[s.scope] ? SCP_N[s.scope] : '', s.power ? `威力 ${s.power}` : '', (s.hits | 0) > 1 ? `${s.hits}回` : '', elN, s.kind === 'buff' || s.kind === 'buffall' || /debuff/.test(s.kind) ? bs : ''].filter(Boolean).join(' ・ ');
    const cost = [mpCost(m, s) ? `${mpCost(m, s)}${TM('mp')}` : '', s.hpc ? `HP${s.hpc}` : ''].filter(Boolean).join(' ');
    infoBox(c, x, y, w, s.name, cost ? `消費 ${cost}` : '', L2, canUse(m, s) ? s.desc || '' : whyNot(m, s), down); };
  const itInfo = (c, it, x, y, w, down) => { if (!it) return;
    const v = it.val | 0, use = ['heal', 'mp', 'revive', 'cure'].includes(it.kind), eqk = ['weapon', 'armor', 'shield', 'acc'].includes(it.kind);
    const L2 = [use ? (it.iscope === 'all' ? '仲間全員' : '仲間1人') : '', it.kind === 'heal' && v ? `HP ${v} 回復` : it.kind === 'mp' && v ? `MP ${v} 回復` : it.kind === 'learn' && SK(it.lsk) ? `「${SK(it.lsk).name}」を おぼえる` : ITK_N[it.kind] || '', eqk && v ? `${TM(it.st || (it.kind === 'weapon' ? 'atk' : it.kind === 'acc' ? 'spd' : 'def'))}+${v}` : '', it.wtype ? ((P.wtypes || []).find(q => q.id === it.wtype) || {}).name || '' : ''].filter(Boolean).join(' ・ ');
    infoBox(c, x, y, w, it.name, `のこり ${st.items[it.id] || 0}`, L2, it.desc || '', down); };
  const pickEnemy = async () => {
    const al = () => B.en.map((b, i) => (b.hp > 0 ? i : -1)).filter(i => i >= 0); let L = al(); B.sel = !P.noCurMem && L.includes(B.lastE) ? B.lastE : L[0];
    try { for (;;) { const k = await key(); L = al(); let p = L.indexOf(B.sel); if (k === 'left' || k === 'up') { B.sel = L[(p + L.length - 1) % L.length]; AU.se('cursor'); } if (k === 'right' || k === 'down') { B.sel = L[(p + 1) % L.length]; AU.se('cursor'); } if (k === 'a') { AU.se('ok'); B.lastE = B.sel; return B.sel; } if (k === 'b') { AU.se('cancel'); return -1; } } } finally { B.sel = -1; }
  };
  const pickAlly = async (any) => {
    let i = Math.max(0, B.act); B.ally = i;
    try { for (;;) { const k = await key(); if (k === 'left' || k === 'up') { i = (i + st.party.length - 1) % st.party.length; AU.se('cursor'); } if (k === 'right' || k === 'down') { i = (i + 1) % st.party.length; AU.se('cursor'); } B.ally = i; if (k === 'a') { AU.se('ok'); return i; } if (k === 'b') { AU.se('cancel'); return -1; } } } finally { B.ally = -1; }
  };
  const pop = (x, y, s, col = '#ffffff', kind) => B.pop.push({ x, y, s, col, kind: kind || (col === '#ffe040' ? 'crit' : col === '#7aff9a' ? 'heal' : col === '#c07aff' ? 'dot' : 'dmg'), t0: performance.now() });
  const POPC = { dmg: '#ffffff', crit: '#ffe040', heal: '#6aff8a', mp: '#6ac8ff', hurt: '#ff9a8a', dot: '#c07aff' };
  // 戦闘エフェクト: slash claw fire ice thunder burst heal (Unity の Engine.Battle.cs と おなじ)
  // 属性: わざの el (なければ エフェクトから)。敵の weak は 2ばい、res は はんぶん
  const elOf = sk => { if (sk.el === 'none') return ''; if (sk.el) return sk.el; const f = fxOf(sk); return f.startsWith('x:') ? fxEl(f.slice(2)) : ['fire', 'ice', 'thunder'].includes(f) ? f : ''; };
  // 天気と 地形: 雨・あらしは いなずま↑ ほのお↓、雪は こおり↑ ほのお↓、マップの elUp は 1.3ばい / elDn は 0.7ばい
  const envMul = el => { if (!el || el === 'none') return 1; let k = 1; const w = st.weather; if (w === 'rain' || w === 'storm') k *= el === 'thunder' ? 1.3 : el === 'fire' ? 0.8 : 1; if (w === 'snow') k *= el === 'ice' ? 1.3 : el === 'fire' ? 0.8 : 1; if (map && map.elUp === el) k *= 1.3; if (map && map.elDn === el) k *= 0.7; return k; };
  // 弱点: いちど 2ばいが きいた 属性を おぼえて、敵を えらぶ ときに 出す
  const noteWeak = (b, el, em) => { if (em !== 2 || !el || P.noWeak || !b.e || !b.e.id) return 0; const w = st.weak || (st.weak = {}), L = w[b.e.id] || (w[b.e.id] = []); if (!L.includes(el)) L.push(el); return 0; };
  const elMul = (e, el) => !el ? 1 : e.nul === el ? 0 : e.weak === el ? 2 : e.res === el ? 0.5 : 1;
  // とっこう: 装備・パッシブ・わざの slay (種族) が あいての 種族と おなじなら slayM% (からで 200)
  const slayMul = (m, b, sk) => { const r = b.e.race; if (!r) return 1; let x = 1; [...(m ? traitsOf(m) : []), ...(sk ? [sk] : [])].forEach(t => { if (t.slay === r) x = Math.max(x, (t.slayM || 200) / 100); }); return x; };
  const FXD = { slash: 320, claw: 320, fire: 520, ice: 480, thunder: 450, burst: 500, heal: 600 };
  const fxOf = sk => sk.fx && sk.fx !== 'auto' ? sk.fx : sk.kind === 'heal' || sk.kind === 'healall' ? 'heal' : sk.phys ? 'slash' : /ファイア|ほのお|炎|火|フレイム|メラ/.test(sk.name || '') ? 'fire' : /サンダー|いなずま|雷|かみなり|ライトニング/.test(sk.name || '') ? 'thunder' : /ブリザ|こおり|氷|アイス|ふぶき/.test(sk.name || '') ? 'ice' : 'burst';
  // つよさ アップ・ダウン (戦闘の あいだだけ。1だんかい = 25%、±2だんかいまで)
  const BSN = new Proxy({}, { get: (_, k) => TM(k) }), BSI = { atk: 1, def: 2, spd: 3 };
  const bm = (x, k) => { const o = B && B.bf && B.bf.get(x), f = B && B.form && B.form.get(x); let r = (1 + 0.25 * (o && o[k] ? o[k].n : 0)) * (f && f.sk['tm_' + k] ? f.sk['tm_' + k] / 100 : 1);
    stsOf(x).forEach(s => { const D = stDef(s.k), v = D && D['sm_' + k]; if (v) r *= v / 100; }); return r; };
  // へんしん・かくせいが とける
  const formTick = async say => { if (!B || !B.form) return; for (const [x, f] of [...B.form]) { if (f.t > 0 && --f.t <= 0) { B.form.delete(x); if (x.hp > 0) await say(`${x.e ? x.name : stat(x).name}の ${f.sk.name}が とけた。`, 500); } } };
  const addBuff = async (x, k, d, turns, say) => {
    if (x.hp <= 0) return; if (!B.bf) B.bf = new Map(); let o = B.bf.get(x); if (!o) B.bf.set(x, o = {});
    const c = o[k] || { n: 0, t: 0 }, nn = Math.max(-2, Math.min(2, c.n + d));
    if (nn === c.n) { AU.se('buzz'); return say(`${nmOf(x)}の ${BSN[k]}は これいじょう ${d > 0 ? 'あがらない' : 'さがらない'}！`, 550); }
    if (nn === 0) delete o[k]; else o[k] = { n: nn, t: turns || 4 };
    await say(`${nmOf(x)}の ${BSN[k]}が ${d > 0 ? 'あがった！' : 'さがった！'}`, 600);
  };
  const buffTick = async say => { if (!B.bf) return; for (const [x, o] of B.bf) for (const k of Object.keys(o)) { if (x.hp <= 0) { delete o[k]; continue; } if (--o[k].t <= 0) { delete o[k]; await say(`${nmOf(x)}の ${BSN[k]}が もとに もどった。`, 500); } } };
  const isBuff = sk => /^(de)?buff/.test(sk.kind || '');
  // わざの エフェクト: えらんだ もの / じどうなら 絵の エフェクト
  const fxKey = sk => { if (isBuff(sk) && !(sk.fx && sk.fx !== 'auto')) return 'x:' + (sk.kind.startsWith('de') ? 'down' : 'up') + (sk.sta ? 1 : BSI[sk.bst] || 1); const f = fxOf(sk); return sk.fx && sk.fx !== 'auto' ? f : FX_AUTO[f] ? 'x:' + FX_AUTO[f] : f; };
  // なげる エフェクト (ブーメランなど): あたるまでの 時間 (ミリ秒)
  const fxLead = k => { const t = k && k.startsWith('x:') && FXT[k.slice(2)]; return t ? t.hit * 1000 / t.fps : 0; };
  // 敵全体を よこぎる なげる エフェクト: 敵の 列に あわせて 道すじを のばし、それぞれの 敵に あたる 時間 (ミリ秒) を かえす
  const fxAll = (k, tgs) => {
    const t0 = FXT[k.slice(2)];
    if (!t0.multi) AU.se('throw');
    if (t0.multi) return tgs.map((b, j) => { const off = j * 90, ms = off + t0.hit * 1000 / t0.fps; setTimeout(() => { if (B) B.fx.push({ k, im: fxImg(k.slice(2)), thr: t0, x: b.x, y: b.cy, t0: performance.now(), d: t0.n * 1000 / t0.fps }); }, off); setTimeout(() => { if (B) fx('x:hit3', b.x, b.cy, 40); }, ms); return ms; });
    const t = t0, L = tgs[0].x, Rx = tgs[tgs.length - 1].x, [a, z] = t.sweep, xa = t.path[a][0], xz = t.path[z][0], pm = (xa + xz) / 2, sxa = Math.max(W * 0.9 / 960, (Rx - L + 40) / (xz - xa)), cx = (L + Rx) / 2, ty = tgs.reduce((q, b) => q + b.cy, 0) / tgs.length;
    B.fx.push({ k, im: fxImg(k.slice(2)), thr: t, all: { cx, pm, sxa }, x: cx, y: ty, t0: performance.now(), d: t.n * 1000 / t.fps });
    return tgs.map(b => { let bi = a; for (let i = a; i <= z; i++) if (Math.abs(cx + (t.path[i][0] - pm) * sxa - b.x) < Math.abs(cx + (t.path[bi][0] - pm) * sxa - b.x)) bi = i; const ms = bi * 1000 / t.fps; setTimeout(() => { if (B) fx('x:hit3', b.x, b.cy, 40); }, ms); return ms; });
  };
  const fx = (k, x, y, sz) => {
    // 銃: うつ コマで 音を ならす
    if (k && k.startsWith('x:') && FXT[k.slice(2)] && FXT[k.slice(2)].scene && B && SIDE() && st.party.includes(B.doer)) { sideGun(k.slice(2), x, y); return; }
    if (k && k.startsWith('x:') && FXT[k.slice(2)] && FXT[k.slice(2)].scene && B) { const t = FXT[k.slice(2)]; B.fx.push({ k, im: fxImg(k.slice(2)), scene: t, x, y, t0: performance.now(), d: t.n * 1000 / t.fps }); (t.shots || [0]).forEach(fr => setTimeout(() => { if (B) AU.se(t.se); }, fr * 1000 / t.fps)); return; }
    if (k && k.startsWith('x:') && FXT[k.slice(2)] && B) { const t = FXT[k.slice(2)]; AU.se('throw'); B.fx.push({ k, im: fxImg(k.slice(2)), thr: t, x, y, t0: performance.now(), d: t.n * 1000 / t.fps }); setTimeout(() => { if (B) fx('x:hit3', x, y, 40); }, fxLead(k)); return; }
    if (k && k.startsWith('x:')) { const im = fxImg(k.slice(2)); B.fx.push({ k, im, x, y, sz: sz || (y < 40 ? 46 : 70), t0: performance.now(), d: 900 }); return; } if (!k || k === 'none' || !FXD[k]) return; B.fx.push({ k, x, y, t0: performance.now() }); if (k === 'thunder') flashA = 0.5; };
  // サイドビューの 銃: うつ 仲間の 手もとで 光って、弾が よこに とび、敵の ところで 火花が はじける
  // (1発めが 敵に とどく 時間を もとの 絵の あたる コマに あわせる。マシンガンは 上下に ばらけ、ショットガンは 5つぶ ひろがる)
  const GUN_T = 90, GUN_DY = [0, -4, 3, -2, 4, -3], GUN_SP = [-10, -5, 0, 5, 10];
  const sideGun = (g, x, y) => {
    const t = FXT[g], n = st.party.length, L = sideLay(st.party.indexOf(B.doer), n), k = L.hh / 28, hitMs = t.hit * 1000 / t.fps, T = Math.min(GUN_T, hitMs), off = hitMs - T;
    const ts = (t.shots || [0]).map(fr => off + fr * 1000 / t.fps); ts.forEach(ms => setTimeout(() => { if (B) AU.se(t.se); }, ms));
    B.fx.push({ k: 'x:' + g, sgun: { g, ts, T, k, mx: L.x - 16 - L.hh * 0.5, my: L.y - L.hh * 0.6 }, x, y, t0: performance.now(), d: ts[ts.length - 1] + T + 300 });
  };
  const sq = (c, x, y, s, col, a) => { c.globalAlpha = a; c.fillStyle = col; c.fillRect(x - s / 2, y - s / 2, s, s); };
  const drawSideGun = (c, f, now) => {
    const G = f.sgun, k = G.k, T = G.T; c.save();
    G.ts.forEach((t0, j) => {
      const el = now - f.t0 - t0; if (el < 0) return;
      const pel = G.g === 'gunshot' ? GUN_SP : [G.g === 'gunmach' ? GUN_DY[j % 6] : 0];
      // 銃口の 光
      if (el < 80) { const a = 1 - el / 80, big = G.g === 'gunshot' ? 1.5 : 1; for (let i = 0; i < 9 * big; i++) { sq(c, G.mx - i * k, G.my, (4 - i * 0.35 / big) * k, i < 2 ? '#ffffff' : '#ffd040', a); } for (let i = 1; i < 4; i++) { sq(c, G.mx, G.my - i * k, (2.4 - i * 0.5) * k, '#ffe070', a); sq(c, G.mx, G.my + i * k, (2.4 - i * 0.5) * k, '#ffe070', a); sq(c, G.mx + i * k, G.my, (2 - i * 0.4) * k, '#ffe070', a); } sq(c, G.mx, G.my, 6 * k * big, '#fff0a0', a * 0.35); }
      pel.forEach((dy, pi) => {
        const ex = f.x + (G.g === 'gunshot' ? (pi % 2 ? 4 : -2) * k : 0), ey = f.y + dy * k;
        // 弾の すじ
        if (el < T) { const q = el / T, q0 = Math.max(0, q - 0.4), N = 10; for (let i = 0; i <= N; i++) { const u = q0 + (q - q0) * i / N, px = G.mx + (ex - G.mx) * u, py = G.my + (ey - G.my) * u; sq(c, px, py, 3.2 * k, '#ff9a30', 0.25 * i / N); sq(c, px, py, (i === N ? 2.2 : 1.4) * k, i === N ? '#ffffff' : '#ffe680', 0.4 + 0.6 * i / N); } }
        // 火花
        else if (el < T + 280) { const q = (el - T) / 280, a = 1 - q; if (q < 0.25) sq(c, ex, ey, (7 - q * 12) * k, '#ffffff', (1 - q * 4) * 0.9); sq(c, ex, ey, (5 + q * 6) * k, '#ff8a20', a * 0.3);
          for (let r = 0; r < 8; r++) { const an = r * Math.PI / 4 + j, len = (3 + q * 11) * k; for (let i = 0; i < 4; i++) { const u = len * (0.4 + i * 0.2); sq(c, ex + Math.cos(an) * u, ey + Math.sin(an) * u, (1.8 - i * 0.3) * k, i < 2 ? '#fff3a0' : '#ff9a30', a); } } }
      });
    });
    c.restore();
  };
  // サイドビュー: 仲間を 右に ななめに ならべる (i = パーティの 何番め)。y = 足もと、hh = 絵の 高さ
  const SIDE = () => P.bview === 'side';
  const sideLay = (i, n) => { const pt = BPORT(), hh = pt ? 42 : 28, sp = pt ? 19 : 14, fy = BFY(); return { x: Math.round(W * 0.8 + i * 5 - (n - 1) * 2), y: Math.round(fy + 2 - (n - 1 - i) * sp), hh }; };
  // ポーズ: 0 待機 1 こうげき 2 まほう 3 ダメージ 4 たおれ 5 勝ち (6コマめ)
  const pose = (m, p, ms) => { if (!B) return; (B.pose || (B.pose = new Map())).set(m, { p, t: performance.now() + ms }); };
  const drawSide = c => {
    const n = st.party.length, now = performance.now();
    st.party.forEach((m, i) => {
      const a = A(m.a) || {}, k = (a.spr || '').startsWith('pc:') ? a.spr.slice(3).split('#')[0] : '', L = sideLay(i, n), ps = B.pose && B.pose.get(m);
      let p = m.hp <= 0 ? 4 : ps && ps.t > now ? ps.p : 0, x = L.x, y = L.y; if (B.win && m.hp > 0) { p = -1; y -= Math.abs(Math.sin((now - B.win) / 160)) * 5; } else if (p > 0 && p < 3 || B.act === i || B.doer === m) x -= 16; if (p === 3) x += Math.sin(now / 25) * 2;
      const bt = k && PBT.has(k) ? pcImg(a.btv && (PBTV[k] || []).some(v => v[0] === a.btv) ? a.btv : k + '_bt', P) : null; c.save(); c.imageSmoothingEnabled = true; c.imageSmoothingQuality = 'high';
      // p = -1 は 勝ちポーズ: 6コマめが あれば それ、なければ まほうの ポーズ
      if (p < 0) p = bt && bt.width >= 960 ? 5 : 2;
      if (bt) { const hh = L.hh * 1.25; c.drawImage(bt, p * 160, 0, 160, 160, x - hh / 2, y - hh, hh, hh); }
      else if (k && pcImg(k, P)) { const hh = L.hh * 0.9, ww = hh * 0.75; if (p === 4) { c.translate(x, y - ww * 0.3); c.rotate(-Math.PI / 2); c.drawImage(pcImg(k, P), 96, 128, 96, 128, -hh / 2, -ww / 2, hh * 0.75, hh); } else c.drawImage(pcImg(k, P), 96, 128, 96, 128, x - ww / 2, y - hh, ww, hh); }
      c.restore();
    });
  };
  // サイドビューの 下の まど: 左に 敵の 名前、右に 仲間の 名前・HP・MP の 一覧
  const sideBox = () => { const n = st.party.length, lh = 10, hh = Math.max(46, n * lh + 8), xr = Math.round(W * 0.4); return { lh, hh, y0: H - hh - 4, xr, wr: W - 4 - xr }; };
  const drawSideStat = (c, hi) => {
    const { lh, hh, y0, xr, wr } = sideBox(), cnt = new Map();
    B.en.forEach(b => { if (b.hp > 0 && !b.dead) cnt.set(b.name, (cnt.get(b.name) || 0) + 1); });
    if (B.act < 0) winBox(c, 4, y0, xr - 6, hh); (B.act >= 0 ? [] : [...cnt]).slice(0, Math.floor((hh - 6) / lh)).forEach(([nm, k], i) => { c.save(); c.beginPath(); c.rect(8, y0, xr - 30, hh); c.clip(); tx(c, nm, 10, y0 + 5 + i * lh, '#ffffff', 9); c.restore(); if (k > 1) tx(c, '×' + k, xr - 8, y0 + 5 + i * lh, '#ffffff', 9, 'right'); });
    winBox(c, xr, y0, wr, hh);
    st.party.forEach((m, i) => { const s = stat(m), y = y0 + 5 + i * lh, dead = m.hp <= 0, col = dead ? '#ff7a7a' : m.hp < s.hp / 4 ? '#ffd23a' : '#ffffff';
      if (i === hi || B.act === i) { c.fillStyle = 'rgba(255,230,128,.22)'; c.fillRect(xr + 3, y - 1, wr - 6, lh); }
      c.save(); c.beginPath(); c.rect(xr + 4, y0, wr * 0.36, hh); c.clip(); tx(c, s.name, xr + 6, y, col, 9); c.restore();
      tx(c, `${m.hp}/${s.hp}`, xr + wr * 0.6, y, col, 9, 'right'); tx(c, String(m.mp), xr + wr * 0.71, y, '#a8d8ff', 9, 'right');
      const g = B.atb ? Math.min(1, B.atb.get(m) || 0) : 0, gx = xr + wr * 0.74, gw = wr * 0.26 - 7; c.fillStyle = '#0c0c20'; c.fillRect(gx, y + 2, gw, 5); c.fillStyle = m.hp <= 0 ? '#555' : g >= 1 ? '#ffe680' : '#58b8ff'; c.fillRect(gx + 0.5, y + 2.5, (gw - 1) * g, 4); c.strokeStyle = 'rgba(255,255,255,.6)'; c.lineWidth = 0.6; c.strokeRect(gx, y + 2, gw, 5);
      if (m.hp > 0) { const L = stIcons(m); if (L.length) drawIcons(c, L, xr + wr * 0.37, y - 1, 'left'); } });
  };
  const memXY = m => { if (SIDE() && B) { const n = st.party.length, L = sideLay(st.party.indexOf(m), n); return [L.x, L.y - L.hh * 0.7]; } const n = st.party.length, { w, x0 } = pwLay(n, true), i = st.party.indexOf(m); return [x0 + i * w + w / 2, 23]; };
  const dotLine = (c, x0, y0, x1, y1, k, col, sz = 2) => { const n = Math.max(1, Math.ceil(Math.hypot(x1 - x0, y1 - y0) / 1.5)); c.fillStyle = col; for (let i = 0; i <= n * k; i++) { const q = i / n; c.fillRect(x0 + (x1 - x0) * q - sz / 2, y0 + (y1 - y0) * q - sz / 2, sz, sz); } };
  // 絵の エフェクト: ふつうは 4×4 の 16コマ。たて よこが ちがう 絵は 8れつ×6だんの 48コマ (なげる エフェクト)
  const drawFxImg = (c, im, p, x, y, sz) => { if (!im.complete || !im.naturalWidth) return; const wide = im.naturalWidth !== im.naturalHeight, cols = wide ? 8 : 4, nf = wide ? 48 : 16, fr = Math.min(nf - 1, Math.floor(p * nf)), w = im.naturalWidth / cols; c.save(); c.imageSmoothingEnabled = true; c.drawImage(im, (fr % cols) * w, Math.floor(fr / cols) * w, w, w, x - sz / 2, y - sz / 2, sz, sz); c.restore(); };
  // なげる エフェクト: もとの 画面の 道すじを、下 (なげる 人) から 敵 (f.x, f.y) を とおる ように のばして えがく
  // 銃: 下 (うつ ところ) から 敵 (f.x, f.y) まで とどく ように 大きさを きめて、もとの 絵の はじける 高さを 敵に あわせる
  const drawScene = (c, f, now) => {
    const t = f.scene, im = f.im; if (!im.complete || !im.naturalWidth) return; const i = Math.min(t.n - 1, Math.floor((now - f.t0) / 1000 * t.fps)), cw = im.naturalWidth / 8;
    const by = Math.min(H - 8, BFY() + 30), s = Math.max(0.15, Math.min(0.5, (by - f.y) / (540 - t.iy))), [x0, y0, L] = t.box;
    c.save(); c.imageSmoothingEnabled = true; c.drawImage(im, (i % 8) * cw, Math.floor(i / 8) * cw, cw, cw, f.x + (x0 - 480) * s, f.y + (y0 - t.iy) * s, L * s, L * s); c.restore();
  };
  const drawThr = (c, f, now) => {
    const t = f.thr, im = f.im; if (!im.complete || !im.naturalWidth) return; const i = Math.min(t.n - 1, Math.floor((now - f.t0) / 1000 * t.fps)), [px, py] = t.path[i], h = t.hit;
    const w = t.stay && i >= h ? 1 : i <= h ? Math.sin(Math.PI / 2 * i / h) : Math.sin(Math.PI / 2 * (t.n - 1 - i) / (t.n - 1 - h)), by = Math.min(H - 8, BFY() + 30), sx = W / 960;
    const x = f.all ? f.all.cx + (px - f.all.pm) * f.all.sxa : W / 2 + (px - 480) * sx * 0.9 + (f.x - W / 2) * w, y = by + (py - t.path[0][1]) * (by - f.y) / (t.path[0][1] - t.path[h][1]);
    const cw = im.naturalWidth / 8, sz = Math.max(14, (t.sz || cw * 0.8) * sx); c.save(); c.imageSmoothingEnabled = true; c.drawImage(im, (i % 8) * cw, Math.floor(i / 8) * cw, cw, cw, x - sz / 2, y - sz / 2, sz, sz); c.restore();
  };
  const drawFxB = c => {
    const now = performance.now(); B.fx = B.fx.filter(f => now - f.t0 < (f.d || FXD[f.k]));
    for (const f of B.fx) {
      if (f.sgun) { drawSideGun(c, f, now); continue; }
      if (f.scene) { drawScene(c, f, now); continue; }
      if (f.thr) { drawThr(c, f, now); continue; }
      if (f.im) { drawFxImg(c, f.im, (now - f.t0) / f.d, f.x, f.y, f.sz); continue; }
      dotFx(c, f.k, f.x, f.y, (now - f.t0) / FXD[f.k]);
    }
  };
  // ドットの エフェクト (p = 0〜1)。エディタの 見本でも つかう
  const dotFx = (c, fk, x, y, p) => { const f = { k: fk }; c.save(); c.globalAlpha = p < 0.5 ? 1 : (1 - p) * 2;
      if (f.k === 'slash' || f.k === 'claw') { const cl = f.k === 'claw', k = Math.min(1, p * 2.5); for (let i = 0; i < 3; i++) { const o = (i - 1) * 7; if (cl) dotLine(c, x + 10 + o, y - 12, x - 8 + o, y + 12, k, '#ff5a5a', 2); else dotLine(c, x - 14 + o, y - 14, x + 12 + o, y + 14, k, i === 1 ? '#ffffff' : '#bfe8ff', i === 1 ? 3 : 2); } }
      if (f.k === 'fire') for (let i = 0; i < 14; i++) { const a = i * 2.4, r = p * 18, z = 4 * (1 - p) + 1; c.fillStyle = ['#ffe040', '#ff8a2a', '#e03a1a'][i % 3]; c.fillRect(x + Math.cos(a) * r * 0.8 - z / 2, y + 8 - p * 26 - Math.sin(a) * r * 0.4 - (i % 4) * 2 - z / 2, z, z); }
      if (f.k === 'ice') for (let i = 0; i < 12; i++) { const a = i * Math.PI / 6 + 0.3; c.fillStyle = i % 2 ? '#6ac8ff' : '#e8fbff'; c.fillRect(x + Math.cos(a) * p * 24 - 1, y + Math.sin(a) * p * 18 - 2, 2, 4); c.fillRect(x + Math.cos(a) * p * 12 - 1, y + Math.sin(a) * p * 9 - 1, 2, 2); }
      if (f.k === 'thunder' && Math.floor(p * 10) % 3 !== 2) { let px = x, py = 0; for (let k = 1; k <= 8; k++) { const nx = x + ((k * 37) % 7 - 3) * 3 * (k % 2 ? 1 : -1), ny = y * k / 8; dotLine(c, px, py, nx, ny, 1, k % 2 ? '#fff6a0' : '#ffe040', 3); px = nx; py = ny; } }
      if (f.k === 'burst') for (let i = 0; i < 16; i++) { const a = i * Math.PI / 8, r = 4 + p * 24; c.fillStyle = i % 2 ? '#e0a0ff' : '#ffffff'; c.fillRect(x + Math.cos(a) * r - 1.5, y + Math.sin(a) * r * 0.8 - 1.5, 3, 3); }
      if (f.k === 'heal') for (let i = 0; i < 12; i++) { const px = x + ((i * 13) % 24) - 12, py = y + 10 - p * 22 - (i % 4) * 3; c.fillStyle = i % 3 ? '#a0ffa0' : '#ffffff'; c.fillRect(px - 1, py - 3, 2, 6); c.fillRect(px - 3, py - 1, 6, 2); }
      c.restore();
  };
  // ブレイク: 弱点で 敵の 回数を へらし、0に なると つぎの ターンまで うごけず ダメージ 1.5ばい
  const brkHit = async (b, say) => { if (!(b.e.brk > 0) || b.brkT || b.hp <= 0) return; b.bk = Math.max(0, (b.bk | 0) - 1); if (b.bk > 0) return; b.brkT = (B.turn || 1) + 1; flashA = 0.5; shakeT = 0.3; AU.se('crit'); pop(b.x, b.cy - 18, 'BREAK!', '#ffa040', 'crit'); await say(`${b.name}は くずれた！ ブレイク！`, 750); };
  // たて長の 画面では 敵の 足もとを コマンドの まどの すこし 上まで さげて、敵を 大きく する (画面の 下はんぶんも つかう)
  const BPORT = () => H - H0 > 60, BFY = () => (BPORT() ? Math.max(BY() + 118, H - 72) : B && SIDE() ? H - sideBox().hh - 16 : BY() + 118);
  // サイドビューの 敵は コマンドの まどに かくれないよう 少し 上に 立つ
  const EUP = () => (B && SIDE() ? 30 : 0);
  const layoutEn = () => { const AW = SIDE() ? Math.round(W * (BPORT() ? 0.56 : 0.6)) : W, n = B.en.length, ek = BPORT() ? 1.4 : 1, sz0 = b => (b.e.big ? 80 : n > 3 ? 48 : 64) * ek * (SIDE() ? 0.62 : 1), tw0 = B.en.reduce((a, b) => a + sz0(b), 0) + (n - 1) * 4, fit = Math.min(1, (AW - 8) / tw0), sz = b => Math.round(sz0(b) * fit), totalW = B.en.reduce((a, b) => a + sz(b), 0) + (n - 1) * 4, fy = BFY() - EUP(); let xx = (AW - totalW) / 2; B.en.forEach(b => { const w = sz(b); b.x = xx + w / 2; b.w = w; b.cy = fy - w / 2; xx += w + 4; }); };
  // ボスの 第2形態: HPが へったら (0%なら たおしたら) べつの 敵に すがたを かえる。おなじ 敵には 1回だけ
  const formChg = async (b, say) => {
    const e = b.e; if (!e.f2 || b.hp > (e.f2hp > 0 ? e.hp * e.f2hp / 100 : 0)) return false;
    const e0 = EN(e.f2), F = b.forms || (b.forms = [e.id]); if (!e0 || F.includes(e0.id)) return false; F.push(e0.id);
    b.dead = 0; b.fl = performance.now(); AU.se('magic'); flashA = 0.8; shakeT = 0.5;
    await say(e.f2msg ? e.f2msg.replace(/\{name\}/g, b.name) : `${b.name}の ようすが おかしい…！`, 900);
    const ne = enemyAt(e0, B.lvOf ? B.lvOf(e0) : e0.lv || 1, effDiff()); b.px = (b.px || 0) + (e.exp || 0); b.pg = (b.pg || 0) + (e.gold || 0);
    b.e = ne; b.hp = ne.hp; b.mp = ne.mp || 0; b.bk = ne.brk | 0; b.brkT = 0; b.name = ne.name; b.morph = performance.now(); (st.seen || (st.seen = {}))[ne.id] = 1; layoutEn();
    AU.se('enc'); flashA = 1; shakeT = 0.8; await say(`${b.name}が すがたを あらわした！`, 900); return true;
  };
  const hitEnemy = async (b, dmg, say, crit) => { if (b.brkT) dmg = Math.round(dmg * 1.5); b.hp = Math.max(0, b.hp - dmg); b.fl = b.sh = performance.now(); AU.se(crit ? 'crit' : 'hit'); if (crit) { flashA = 0.5; shakeT = 0.25; } pop(b.x, b.cy - 6, String(dmg), crit ? '#ffe040' : '#ffffff'); await say(`${b.name}に ${dmg}の ダメージ！`, 650); await wakeHit(b, say); if (await formChg(b, say)) return; if (b.hp <= 0) { b.dead = performance.now(); AU.se('cancel'); await say(`${b.name}を やっつけた！`, 600); } };
  const hitMember = async (m, dmg, say) => { if (m.guard) dmg = Math.max(1, Math.round(dmg / 2)); m.hp = Math.max(dbg.god ? 1 : 0, m.hp - dmg); pose(m, 3, 450); shakeT = 0.3; AU.se('damage'); B.hurt = st.party.indexOf(m); setTimeout(() => B && (B.hurt = -1), 300); await say(`${stat(m).name}は ${dmg}の ダメージを うけた！`, 650); await wakeHit(m, say); if (m.hp <= 0) await say(`${stat(m).name}は たおれた…`, 700); };
  // 状態異常 (Unity の Engine.Battle.cs と おなじ)
  // どく・ねむり・まひ は x.ail (1つだけ)。自分で つくった 状態 (バフ・デバフも) は B.sts に いくつでも
  const AILN = new Proxy({}, { get: (_, k) => allAils(P).find(a => a[0] === k) }), nmOf = x => (x.e ? x.name : stat(x).name);
  const stsOf = x => (B && B.sts && B.sts.get(x)) || [], stDef = k => AILN[k] && AILN[k][3];
  const stDel = (x, s) => { const L = stsOf(x), i = L.indexOf(s); if (i >= 0) L.splice(i, 1); };
  const sealed = x => stsOf(x).some(s => stDef(s.k) && stDef(s.k).type === 'seal');
  const badOf = x => !!x.ail || stsOf(x).some(s => stDef(s.k) && !stDef(s.k).good);
  const cureX = x => { x.ail = null; if (B && B.sts && B.sts.has(x)) B.sts.set(x, stsOf(x).filter(s => stDef(s.k) && stDef(s.k).good)); };
  // 状態の アイコン: [名前, 色] の ならび
  const stIcons = x => { const o = []; if (!x.e) { const sc = stcOf(x); if (sc) o.push(['', sc.name, '#d08a30']); } if (x.ail && AILN[x.ail.k]) o.push(AILN[x.ail.k]); stsOf(x).forEach(s => { const d = AILN[s.k]; if (d && !o.includes(d)) o.push(d); }); return o; };
  const drawIcons = (c, L, x, y, al) => { const n = Math.min(L.length, 5), wd = n * 10 - 1; let xx = al === 'right' ? x - wd : al === 'center' ? x - wd / 2 : x; for (let i = 0; i < n; i++) { const [, nm, col] = L[i]; c.fillStyle = '#18161f'; rr(c, xx - 0.5, y - 0.5, 10, 10, 2); c.fill(); c.fillStyle = col || '#ff8a8a'; rr(c, xx, y, 9, 9, 2); c.fill(); tx(c, [...String(nm)][0] || '?', xx + 4.5, y + 1, '#ffffff', 7, 'center'); xx += 10; } };
  const ailTag = x => { if (x.ail && AILN[x.ail.k]) return AILN[x.ail.k]; const s = stsOf(x)[0]; return s && AILN[s.k]; };
  // dur: わざで きめた つづく ターン (0 / からで 状態の せってい)
  const addAil = async (x, k, pc, say, dur) => { dur = Math.max(0, dur | 0);
    const D = stDef(k);
    if (!AILN[k] || x.hp <= 0 || (!D && x.ail) || Math.random() * 100 >= (pc || 50)) return;
    const g = x.e || (D && D.good) ? null : traitsOf(x).find(t => t.guard === k || t.guard === 'all'); if (g) { await say(`${nmOf(x)}は ${g.name}で ${AILN[k][1]}を ふせいだ！`, 550); return; }
    if (D) { if (!B) return; if (!B.sts.has(x)) B.sts.set(x, []); const L = B.sts.get(x), o = L.find(s => s.k === k), tt = dur || D.t | 0; if (o) o.t = tt; else L.push({ k, t: tt }); AU.se(D.good ? 'lvup' : 'magic');
      return say(D.msg ? D.msg.replace(/\{名前\}/g, nmOf(x)) : D.good ? `${nmOf(x)}は ${D.name}に なった！` : `${nmOf(x)}は ${D.name}に なった！`, 600); }
    x.ail = { k, t: dur || (k === 'sleep' ? 2 + Math.floor(Math.random() * 3) : k === 'para' ? 2 + Math.floor(Math.random() * 2) : 0) }; AU.se('magic');
    if (B) { if (x.e) fx('x:' + k, x.x, x.cy); else fx('x:' + k, ...memXY(x)); }
    await say(`${nmOf(x)}は ${{ poison: 'どくに おかされた！', sleep: 'ねむってしまった！', para: 'からだが しびれた！' }[k]}`, 600);
  };
  const wakeHit = async (x, say) => { if (x.hp <= 0) return;
    if (x.ail && x.ail.k === 'sleep' && Math.random() < 0.5) { x.ail = null; await say(`${nmOf(x)}は めをさました！`, 450); }
    for (const s of [...stsOf(x)]) { const D = stDef(s.k); if (D && D.type === 'stop' && D.wake && Math.random() < 0.5) { stDel(x, s); await say(`${nmOf(x)}の ${D.name}が なおった！`, 450); } } };
  // 行動の まえ: うごけるか
  const ailBefore = async (x, say) => {
    for (const s of stsOf(x)) { const D = stDef(s.k); if (!D) continue;
      if (D.type === 'stop') { await say(`${nmOf(x)}は ${D.name}で うごけない！`, 500); return false; }
      if (D.type === 'half' && Math.random() < 0.5) { await say(`${nmOf(x)}は ${D.name}で うごけない！`, 550); return false; } }
    const a = x.ail; if (!a) return true;
    if (a.k === 'sleep') { if (--a.t <= 0) { x.ail = null; await say(`${nmOf(x)}は めをさました！`, 500); return true; } await say(`${nmOf(x)}は ねむっている。`, 500); return false; }
    if (a.k === 'para') { const stop = Math.random() < 0.5; if (--a.t <= 0) x.ail = null; if (stop) { await say(`${nmOf(x)}は からだが しびれて うごけない！`, 550); if (!x.ail) await say(`${nmOf(x)}の しびれが とれた。`, 450); return false; } if (!x.ail) await say(`${nmOf(x)}の しびれが とれた。`, 450); }
    return true;
  };
  const ended = () => B.en.every(b => b.hp <= 0) || st.party.every(m => m.hp <= 0);
  const hpTick = async (x, d, name, say) => { const mh = x.e ? x.e.hp : stat(x).hp;
    if (d < 0) { const v = Math.min(-d, mh - x.hp); if (v <= 0) return; x.hp += v; AU.se('heal'); if (x.e) pop(x.x, x.cy - 6, String(v), '#7aff9a'); return say(`${nmOf(x)}は ${name}で HPが ${v} かいふく！`, 500); }
    x.hp = Math.max(0, x.hp - d); AU.se('damage');
    if (x.e) { x.fl = x.sh = performance.now(); pop(x.x, x.cy - 6, String(d), '#c07aff'); } else shakeT = 0.15;
    await say(`${nmOf(x)}は ${name}で ${d}の ダメージ！`, 550);
    if (x.e && await formChg(x, say)) return;
    if (x.hp <= 0) { if (x.e) { x.dead = performance.now(); AU.se('cancel'); await say(`${x.name}を やっつけた！`, 600); } else await say(`${nmOf(x)}は たおれた…`, 700); } };
  // 行動の あと: どく・自分で つくった 状態の ダメージ / かいふく と のこり ターン
  const ailAfter = async (x, say) => {
    if (x.ail && x.ail.k === 'poison' && x.hp > 0 && !ended()) { await hpTick(x, Math.max(1, Math.floor((x.e ? x.e.hp : stat(x).hp) / 10)), 'どく', say); if (x.ail && x.ail.t > 0 && --x.ail.t <= 0 && x.hp > 0) { x.ail = null; await say(`${nmOf(x)}の どくが きえた。`, 450); } }
    for (const s of [...stsOf(x)]) { const D = stDef(s.k); if (!D) { stDel(x, s); continue; } if (x.hp <= 0 || ended()) return;
      if (D.type === 'dot' || D.type === 'regen') { const d = Math.max(1, Math.floor((x.e ? x.e.hp : stat(x).hp) * (D.p || 10) / 100)); await hpTick(x, D.type === 'regen' ? -d : d, D.name, say); if (x.hp <= 0) return; }
      if (s.t > 0 && --s.t <= 0) { stDel(x, s); await say(`${nmOf(x)}の ${D.name}が ${D.good ? 'きれた' : 'なおった'}。`, 450); } }
  };
  // 追加効果 (adds: [{ k: 状態, p: 確率%, to: 'foe' あいて / 'me' じぶん }])。いくつでも つけられる
  const addsHit = async (L, x, say, dur) => { for (const q of L || []) if (q && q.k && q.to !== 'me' && x && x.hp > 0) await addAil(x, q.k, q.p || 100, say, dur); };
  const addsMe = async (L, x, say, dur) => { for (const q of L || []) if (q && q.k && q.to === 'me' && x && x.hp > 0) await addAil(x, q.k, q.p || 100, say, dur); };
  const coverOf = async (m, say) => { const c = st.party.find(x => x !== m && x.hp > 0 && tsum(x, 'cover') > 0 && Math.random() * 100 < tsum(x, 'cover')); if (!c) return m; AU.se('shield'); await say(`${stat(c).name}は ${stat(m).name}を かばった！`, 450); return c; };
  // ふつうの こうげきの エフェクト: その手の ぶき → ほかの ぶき → ほかの 装備 → きりつけ
  const atkFx = (m, w) => (w && w.fx) || (gearOf(m).filter(g => g.kind === 'weapon').find(g => g.fx) || gearOf(m).find(g => g.fx) || {}).fx || 'slash';
  const counterM = async (m, b, say) => { const p = tsum(m, 'cnt'); if (!p || m.hp <= 0 || b.hp <= 0 || Math.random() * 100 >= p) return; const s = stat(m); await say(`${s.name}の はんげき！`, 400); { const se = atkSE(atkFx(m)); if (se) AU.se(se); } fx(atkFx(m), b.x, b.cy); await sleep(150 + fxLead(atkFx(m)));
    await hitEnemy(b, Math.max(1, Math.round((s.atk * bm(m, 'atk') - b.e.def * bm(b, 'def') * 0.5) * rnd(0.85, 1.15))), say, false); };
  const counterE = async (b, m, say) => { const p = b.e.cnt | 0; if (!p || m.hp <= 0 || b.hp <= 0 || Math.random() * 100 >= p) return; await say(`${b.name}の はんげき！`, 400); fx('claw', ...memXY(m)); await sleep(150);
    await hitMember(m, Math.max(1, Math.round((b.e.atk * bm(b, 'atk') - stat(m).def * bm(m, 'def') * 0.5) * rnd(0.85, 1.15))), say); };
  const alive1 = (L, i) => (L[i] && L[i].hp > 0 ? L[i] : L.filter(x => x.hp > 0)[Math.floor(Math.random() * L.filter(x => x.hp > 0).length)]);
  // さくせんで うごく 仲間の こうどうを きめる
  const aiAct = m => {
    const tac = m.tac && m.tac !== 'manual' ? m.tac : 'balance', s = stat(m), ens = B.en.map((b, i) => [b, i]).filter(([b]) => b.hp > 0); if (!ens.length) return { t: 'guard' };
    const L = tac === 'save' || sealed(m) ? [] : skillsOf(m).filter(k => canUse(m, k)), al = st.party.filter(x => x.hp > 0), hurt = th => al.filter(x => x.hp < stat(x).hp * th);
    const weak = ens.reduce((a, b) => (b[0].hp < a[0].hp ? b : a))[1], rndE = ens[Math.floor(Math.random() * ens.length)][1];
    if (tac === 'heal' || tac === 'balance') {
      const rv = L.find(k => k.kind === 'revive'), dd = st.party.find(x => x.hp <= 0); if (rv && dd) return { t: 'skill', s: rv, tg: st.party.indexOf(dd) };
      const th = tac === 'heal' ? 0.6 : 0.35, H2 = hurt(th), ha = L.find(k => k.kind === 'healall'), h1 = L.filter(k => k.kind === 'heal').sort((a, b) => b.power - a.power)[0];
      if (H2.length >= 2 && ha) return { t: 'skill', s: ha, tg: -1 };
      if (H2.length && (h1 || ha)) { const x = H2.reduce((a, b) => (a.hp / stat(a).hp < b.hp / stat(b).hp ? a : b)); return h1 ? { t: 'skill', s: h1, tg: st.party.indexOf(x) } : { t: 'skill', s: ha, tg: -1 }; }
      const cu = L.find(k => k.kind === 'cure'), sick = al.find(x => badOf(x)); if (cu && sick && (tac === 'heal' || Math.random() < 0.6)) return { t: 'skill', s: cu, tg: st.party.indexOf(sick) };
    }
    const tf = L.find(k => k.kind === 'trans'); if (tf && tac !== 'heal' && Math.random() < 0.5) return { t: 'skill', s: tf, tg: -1 };
    const atks = L.filter(k => k.kind === 'atk' || k.kind === 'all').sort((a, b) => (b.power | 0) * (b.kind === 'all' ? ens.length : 1) - (a.power | 0) * (a.kind === 'all' ? ens.length : 1));
    const bufs = L.filter(k => /buff/.test(k.kind || ''));
    if (tac === 'balance' && bufs.length && Math.random() < 0.15) { const k = bufs[Math.floor(Math.random() * bufs.length)]; return { t: 'skill', s: k, tg: k.kind === 'buff' ? st.party.indexOf(m) : k.kind === 'debuff' ? rndE : -1 }; }
    const pAtk = tac === 'attack' ? 0.75 : tac === 'balance' ? 0.35 : 0;
    if (atks.length && Math.random() < pAtk) { const k = atks[0]; return { t: 'skill', s: k, tg: k.kind === 'all' ? -1 : weak }; }
    return { t: 'atk', tg: tac === 'attack' ? weak : rndE };
  };
  // HPが へったら じどうで 変身 (わざの autoHp)。1回の 戦闘で 1回
  const autoTrans = async say => { if (!B || !B.form) return;
    for (const m of st.party) { if (m.hp <= 0 || B.form.has(m)) continue; const s0 = stat(m);
      const sk = skillsAll(m).find(k => k.kind === 'trans' && (k.autoHp | 0) > 0 && m.hp <= s0.hp * k.autoHp / 100 && !B.used.has(m.a + ':' + k.id)); if (!sk) continue;
      B.form.set(m, { sk, t: sk.tt | 0 }); B.used.add(m.a + ':' + sk.id); const fk = fxKey(sk); fx(fk === 'none' ? 'x:up1' : fk, ...memXY(m)); AU.se('lvup'); flashA = 0.6;
      if (sk.thp) { const s2 = stat(m); m.hp = Math.min(s2.hp, m.hp + Math.round(s2.hp * sk.thp / 100)); }
      await say(sk.tname ? `${s0.name}は ${sk.tname}に へんしんした！` : `${s0.name}の ちからが めざめた！`, 900); } };
  const doAct = async (m, a, say) => {
    if (a.t === 'auto') a = aiAct(m);
    const s = stat(m);
    if (a.t === 'guard') { fx('x:guard1', ...memXY(m)); AU.se('shield'); await say(`${s.name}は みをまもっている。`, 500); return; }
    if (a.t === 'atk') {
      await say(`${s.name}の こうげき！`, 380); const bare = isBare(m), ws = gearOf(m).filter(g => g.kind === 'weapon'), dw = dualOf(m) && ws.length >= 2, wsum = ws.reduce((q, g) => q + (g.val | 0), 0), n = dw || traitsOf(m).some(t => t.dbl || (t.bareDbl && bare)) ? 2 : 1, elw = (traitsOf(m).find(t => t.elw) || {}).elw, ailT = traitsOf(m).find(t => t.ailA), gA = traitsOf(m).flatMap(t => t.adds || []);
      for (let h = 0; h < n; h++) {
        // 敵全体を よこぎる 武器 (ブーメラン 全体): 1かい なげて、とおった 敵 みんなに 0.7ばいの ダメージ
        pose(m, 1, 700); const K = atkFx(m, dw ? ws[h] : null), TA = K.startsWith('x:') && FXT[K.slice(2)];
        if (TA && TA.all) {
          const tgs = B.en.filter(x => x.hp > 0).sort((p, q) => p.x - q.x); if (!tgs.length) return; if (h) await say(dw ? `${s.name}の ひだり手の こうげき！` : `${s.name}の 2かいめの こうげき！`, 300);
          const ld = fxAll(K, tgs); await sleep(Math.max(...ld) + 150);
          for (const b of tgs) {
            if (b.hp <= 0) continue; if (Math.random() < 0.05) { AU.se('miss'); await say(`ミス！ ${b.name}は ひらりと かわした！`, 500); continue; }
            const crit = Math.random() < 1 / 14 + (tsum(m, 'crit') + (bare ? tsum(m, 'bareC') : 0)) / 100, em = elMul(b.e, elw); noteWeak(b, elw, em); const sa = (dw && ws[h] ? s.atk - wsum + (ws[h].val | 0) : s.atk) * bm(m, 'atk');
            let d = P.atkF ? fdmg(P.atkF, 10, fcM(m), fcE(b)) : NaN; if (isNaN(d)) d = (sa - b.e.def * bm(b, 'def') * 0.5) * rnd(0.85, 1.15);
            if (em === 0) { await say(`${b.name}には きかない！`, 450); continue; } const sm = slayMul(m, b);
            d = Math.max(1, Math.round(d * em * sm * envMul(elw) * 0.7)); if (crit) d = Math.max(d, Math.round(sa * rnd(1.4, 1.7) * em * sm * 0.7));
            await hitEnemy(b, d, say, crit); if (em > 1) await brkHit(b, say); if (ailT && b.hp > 0) await addAil(b, ailT.ailA, ailT.ailAP || 30, say); await addsHit(gA, b, say); await counterE(b, m, say); if (m.hp <= 0) return;
          }
          continue;
        }
        const b = alive1(B.en, a.tg); if (!b) return; if (h) await say(dw ? `${s.name}の ひだり手の こうげき！` : `${s.name}の 2かいめの こうげき！`, 300);
        if (Math.random() < 0.05) { AU.se('miss'); await say(`ミス！ ${b.name}は ひらりと かわした！`, 600); continue; }
        const crit = Math.random() < 1 / 14 + (tsum(m, 'crit') + (bare ? tsum(m, 'bareC') : 0)) / 100, em = elMul(b.e, elw); noteWeak(b, elw, em); const sa = (dw && ws[h] ? s.atk - wsum + (ws[h].val | 0) : s.atk) * bm(m, 'atk');
        let d = P.atkF ? fdmg(P.atkF, 10, fcM(m), fcE(b)) : NaN; if (isNaN(d)) d = (sa - b.e.def * bm(b, 'def') * 0.5) * rnd(0.85, 1.15);
        if (em === 0) { fx(atkFx(m, dw ? ws[h] : null), b.x, b.cy); await say(`${b.name}には きかない！`, 450); continue; } const sm = slayMul(m, b);
        d = Math.max(1, Math.round(d * em * sm * envMul(elw))); if (crit) { d = Math.max(d, Math.round(sa * rnd(1.4, 1.7) * em * sm)); await say('かいしんの いちげき！', 400); }
        { const ak = atkFx(m, dw ? ws[h] : null), se = atkSE(ak); if (se) AU.se(se); fx(ak, b.x, b.cy); await sleep(200 + fxLead(ak)); }
        if (em > 1) await say('こうかは ばつぐんだ！', 400); else if (em < 1) await say(`${b.name}には あまり きかない…`, 400);
        await hitEnemy(b, d, say, crit); if (em > 1) await brkHit(b, say); if (ailT && b.hp > 0) await addAil(b, ailT.ailA, ailT.ailAP || 30, say); await addsHit(gA, b, say); await counterE(b, m, say); if (m.hp <= 0) return;
      }
      await addsMe(gA, m, say);
      return;
    }
    if (a.t === 'item') { const it = IT(a.id); if (!it || !(st.items[a.id] > 0)) return; if (!it.keep) st.items[a.id]--; await say(`${s.name}は ${it.name}を つかった！`, 450);
      if (it.iscope === 'all') { const L = st.party.filter(x => it.kind === 'revive' ? x.hp <= 0 : x.hp > 0 && (it.kind !== 'cure' || badOf(x))); if (!L.length) return say('なにも おこらなかった。', 500); for (const tm of L) await itemOn(it, tm, say); return; }
      return itemOn(it, st.party[a.tg], say); }
  const itemOn = async (it, tm, say) => { { const ts = stat(tm); if (it.kind === 'revive') { if (tm.hp > 0) return say('なにも おこらなかった。', 500); tm.hp = Math.max(1, Math.round(ts.hp * (it.val || 50) / 100)); AU.se('heal'); fx('x:light2', ...memXY(tm)); return say(`${ts.name}は いきかえった！`, 700); } if (tm.hp <= 0) return say('なにも おこらなかった。', 500); if (it.kind === 'cure') { if (!badOf(tm)) return say('なにも おこらなかった。', 500); cureX(tm); AU.se('heal'); fx('x:loot3', ...memXY(tm)); return say(`${ts.name}の 状態異常が なおった！`, 650); } if (it.kind === 'mp') { tm.mp = Math.min(ts.mp, tm.mp + it.val); AU.se('heal'); fx('x:heal3', ...memXY(tm)); return say(`${ts.name}の MPが かいふくした！`, 650); } tm.hp = Math.min(ts.hp, tm.hp + it.val); AU.se('heal'); fx('x:heal1', ...memXY(tm)); return say(`${ts.name}の HPが ${it.val} かいふくした！`, 650); } };
    if (a.t === 'skill') {
      if (sealed(m)) return say(`${s.name}は わざを ふうじられている！`, 500);
      const sk = a.s; if (sk.rand || a.tg === -2) { const al = B.en.map((b, i) => (b.hp > 0 ? i : -1)).filter(i => i >= 0); a.tg = al.length ? al[Math.floor(Math.random() * al.length)] : 0; }
      const mc = mpCost(m, sk); if (m.mp < mc) return say(`${s.name}は MPが たりない！`, 500); if (sk.hpc && m.hp <= sk.hpc) return say(`${s.name}は HPが たりない！`, 500); m.mp -= mc; if (sk.hpc) m.hp -= sk.hpc;
      const pt = partner(m, sk); if (pt && sk.wmp) pt.mp = Math.max(0, pt.mp - (sk.mp | 0));
      await say(pt ? `${s.name}と ${stat(pt).name}の ${sk.name}！` : `${s.name}は ${sk.name}を となえた！`, 450); const fk = fxKey(sk); pose(m, sk.phys ? 1 : 2, 900); AU.se(sk.phys ? 'crit' : fxSE(fk)); flashA = sk.phys ? 0 : 0.35;
      if (sk.kind === 'trans') { if (B.form.has(m)) return say('しかし なにも おこらなかった。', 500); B.form.set(m, { sk, t: sk.tt | 0 }); B.used.add(m.a + ':' + sk.id); fx(fk === 'none' ? 'x:up1' : fk, ...memXY(m)); AU.se('lvup'); if (sk.thp) { const s2 = stat(m); m.hp = Math.min(s2.hp, m.hp + Math.round(s2.hp * sk.thp / 100)); } return say(sk.tname ? `${s.name}は ${sk.tname}に なった！` : `${s.name}の ちからが みなぎった！`, 800); }
      if (sk.kind === 'summon') { const e0 = EN(sk.sum), sm = !B.sum && e0 && newMember('@' + e0.id, Math.max(e0.lv || 1, m.lv)); if (!sm) return say('しかし なにも おこらなかった。', 500); sm.tac = 'manual';
        B.sum = { tn: B.turn, t: Math.max(1, sk.sumT || 3), name: stat(sm).name, saved: st.party, m: sm }; fx(fk === 'none' ? 'x:light2' : fk, W / 2, 60); AU.se('lvup'); flashA = 0.6; await say(`${s.name}は ${B.sum.name}を よびだした！`, 700);
        st.party = [sm]; return say(`なかまは うしろに さがった。\n${B.sum.name}が ${B.sum.t}ターン たたかう！`, 1000); }
      if (sk.kind === 'steal') { const b = alive1(B.en, a.tg); if (!b) return; if (fk !== 'none') fx(fk, b.x, b.cy); await sleep(200); const it = IT(b.e.steal);
        if (!it || b.stolen) return say(`${b.name}は なにも もっていない。`, 500);
        if (Math.random() * 100 < (b.e.stealP || 50) + (sk.power | 0)) { b.stolen = true; st.items[it.id] = (st.items[it.id] || 0) + 1; AU.se('item'); return say(`${b.name}から ${it.name}を ぬすんだ！`, 600); }
        AU.se('miss'); return say('ぬすめなかった…', 500); }
      if (sk.kind === 'atk' || sk.kind === 'all') { const L = sk.kind === 'all' ? B.en.filter(b => b.hp > 0) : [alive1(B.en, a.tg)].filter(Boolean); L.forEach(b => fx(fk, b.x, b.cy)); if (L.length && fk !== 'none') await sleep(260);
        const el = elOf(sk), hits = Math.max(1, Math.min(9, sk.hits | 0 || 1)); let got = 0;
        for (let h = 0; h < hits; h++) for (const b0 of L) { const b = h && sk.kind === 'atk' ? alive1(B.en, a.tg) : b0; if (!b || b.hp <= 0) continue; if (h) { fx(fk, b.x, b.cy); await sleep(160); }
          const em = elMul(b.e, el), _nw = noteWeak(b, el, em), sa = sk.phys ? s.atk * bm(m, 'atk') : s.mat * bm(m, 'mat'), bd = sk.pierce ? 0 : sk.phys ? b.e.def * bm(b, 'def') : eMdf(b.e) * bm(b, 'mdf');
          let d = sk.f ? fdmg(sk.f, sk.fv, fcM(m), fcE(b, sk.pierce)) : NaN; if (isNaN(d)) d = sk.phys ? (sa + sk.power - bd * 0.5) * rnd(0.9, 1.1) : (sk.power * (1 + 0.05 * (m.lv - 1)) + sa * 0.15 - bd * 0.25) * rnd(0.9, 1.1);
          if (em === 0) { await say(`${b.name}には きかない！`, 450); continue; } d = Math.max(1, Math.round(d * em * slayMul(m, b, sk) * envMul(el)));
          if (sk.power > 0 || sk.f) { if (em > 1) await say('こうかは ばつぐんだ！', 450); else if (em < 1) await say(`${b.name}には あまり きかない…`, 450); await hitEnemy(b, d, say, em > 1); got += d; if (em > 1) await brkHit(b, say); }
          if (sk.ail) await addAil(b, sk.ail, sk.ailP, say, sk.dur); await addsHit(sk.adds, b, say, sk.dur); }
        await addsMe(sk.adds, m, say, sk.dur);
        if (sk.drain && got > 0 && m.hp > 0) { const hv = Math.round(got * sk.drain / 100); m.hp = Math.min(s.hp, m.hp + hv); AU.se('heal'); await say(`${s.name}は HPを ${hv} すいとった！`, 550); }
        return; }
      if (isBuff(sk)) { const de = sk.kind.startsWith('de'), L = sk.kind === 'buff' ? [st.party[a.tg] || m] : sk.kind === 'buffall' ? st.party.filter(x => x.hp > 0) : sk.kind === 'debuff' ? [alive1(B.en, a.tg)].filter(Boolean) : B.en.filter(b => b.hp > 0); L.forEach(x => x.hp > 0 && fx(fk, ...(x.e ? [x.x, x.cy] : memXY(x)))); if (L.length) await sleep(300); for (const x of L) { if (sk.sta && stDef(sk.sta)) await addAil(x, sk.sta, de ? (sk.ailP || 100) : 100, say, sk.dur); else await addBuff(x, sk.bst || 'atk', (de ? -1 : 1) * (sk.bn || 1), sk.bt, say); } return; }
      if (sk.allP) { const L = sk.kind === 'revive' ? st.party.filter(x => x.hp <= 0) : st.party.filter(x => x.hp > 0); L.forEach(tm => fx(fk, ...memXY(tm))); if (!L.length) return say('なにも おこらなかった。', 500); await sleep(250);
        for (const tm of L) { const n0 = stat(tm).name; if (sk.kind === 'revive') { tm.hp = Math.max(1, Math.round(stat(tm).hp * (sk.power || 50) / 100)); tm.ail = null; B.sts.delete(tm); await say(`${n0}は いきかえった！`, 500); } else if (sk.kind === 'cure') { if (badOf(tm)) { cureX(tm); await say(`${n0}の 状態異常が なおった！`, 450); } } else { const v = skVal(sk, m, tm); tm.mp = Math.min(stat(tm).mp, tm.mp + v); await say(`${n0}の MPが ${v} かいふくした！`, 450); } }
        AU.se('heal'); return; }
      if (sk.kind === 'cure') { const tm = st.party[a.tg] || m; fx(fk, ...memXY(tm)); if (tm.hp <= 0 || !badOf(tm)) return say('なにも おこらなかった。', 500); cureX(tm); AU.se('heal'); return say(`${stat(tm).name}の 状態異常が なおった！`, 600); }
      if (sk.kind === 'revive') { const tm = st.party[a.tg] || m; fx(fk, ...memXY(tm)); if (tm.hp > 0) return say('なにも おこらなかった。', 500); tm.hp = Math.max(1, Math.round(stat(tm).hp * (sk.power || 50) / 100)); tm.ail = null; B.sts.delete(tm); AU.se('heal'); return say(`${stat(tm).name}は いきかえった！`, 700); }
      if (sk.kind === 'mpheal') { const tm = st.party[a.tg] || m; fx(fk, ...memXY(tm)); if (tm.hp <= 0) return say('なにも おこらなかった。', 500); const v = skVal(sk, m, tm); tm.mp = Math.min(stat(tm).mp, tm.mp + v); AU.se('heal'); return say(`${stat(tm).name}の MPが ${v} かいふくした！`, 600); }
      const L = sk.kind === 'healall' ? st.party.filter(x => x.hp > 0) : [st.party[a.tg]]; L.forEach(tm => tm.hp > 0 && fx(fk, ...memXY(tm))); for (const tm of L) { if (tm.hp <= 0) continue; const v = skVal(sk, m, tm); tm.hp = Math.min(stat(tm).hp, tm.hp + v); if (sk.cure) cureX(tm); AU.se('heal'); await say(`${stat(tm).name}の HPが ${v} かいふくした！`, 600); await addsHit(sk.adds, tm, say, sk.dur); } await addsMe(sk.adds, m, say, sk.dur);
    }
  };
  // 計算式の ための つよさ (a. / b.)
  const fcM = m => { const s = stat(m); return { atk: s.atk * bm(m, 'atk'), def: s.def * bm(m, 'def'), spd: s.spd * bm(m, 'spd'), mat: s.mat * bm(m, 'mat'), mdf: s.mdf * bm(m, 'mdf'), hp: m.hp, mhp: s.hp, mp: m.mp, mmp: s.mp, lv: m.lv }; };
  const fcE = (b, pierce) => ({ atk: b.e.atk * bm(b, 'atk'), def: pierce ? 0 : b.e.def * bm(b, 'def'), spd: b.e.spd * bm(b, 'spd'), mat: eMat(b.e) * bm(b, 'mat'), mdf: pierce ? 0 : eMdf(b.e) * bm(b, 'mdf'), hp: b.hp, mhp: b.e.hp, mp: b.mp | 0, mmp: b.e.mp | 0, lv: b.e.lv || 1 });
  const fdmg = (f, fv, A, Bc) => { const r = calcF(f, A, Bc, V()); if (isNaN(r)) return NaN; const w = Math.min(50, fv == null || fv === '' ? 10 : fv | 0) / 100; return r * rnd(1 - w, 1 + w); };
  // かいふくの 大きさ (計算式 か いりょく)
  const skVal = (sk, m, tm) => { let v = sk.f ? fdmg(sk.f, sk.fv, fcM(m), fcM(tm)) : NaN; if (isNaN(v)) v = sk.kind === 'mpheal' ? sk.power : sk.power * (1 + 0.05 * (m.lv - 1)) + (sk.mp > 0 && m.a ? stat(m).mat * bm(m, 'mat') * 0.1 : 0); return Math.max(0, Math.round(v)); };
  // ターンの おわり: 毎ターン かいふく
  const regenTick = async say => { for (const m of st.party) { if (m.hp <= 0) continue; const s = stat(m), r = tsum(m, 'regen'), mr = tsum(m, 'mpr'); if (r > 0 && m.hp < s.hp) { const v = Math.max(1, Math.round(s.hp * r / 100)); m.hp = Math.min(s.hp, m.hp + v); await say(`${s.name}の HPが ${v} かいふくした。`, 400); } if (mr > 0 && m.mp < s.mp) m.mp = Math.min(s.mp, m.mp + mr); } };
  const enemyAct = async (b, say) => {
    const e = b.e, deadE = B.en.filter(x => x !== b && x.hp <= 0 && !x.rise), sks = (e.skills || []).map(SK).filter(s => s && s.kind !== 'passive' && s.kind !== 'steal' && s.kind !== 'summon' && b.mp >= (s.mp | 0) && !(s.kind === 'revive' && !deadE.length) && !(s.kind === 'trans' && (B.form.has(b) || (s.hpU && b.hp > b.e.hp * s.hpU / 100) || (s.once && B.used.has(b.name + ':' + s.id)))));
    if (sealed(b)) sks.length = 0;
    // 行動パターン: 上から しらべて あてはまった ものを する
    const RL = (e.acts || []).find(r => { const T = B.turn || 1, v = r.v | 0, ok = r.c === 'hp' ? b.hp <= e.hp * (v || 50) / 100 : r.c === 'every' ? T % Math.max(1, v || 2) === 0 : r.c === 'turn' ? T === v : r.c === 'first' ? T === 1 : true;
      if (!ok || Math.random() * 100 >= (r.p || 100)) return false; if (!r.s || r.s === 'atk') return true; const s = SK(r.s); return !!(s && s.kind !== 'passive' && s.kind !== 'steal' && b.mp >= (s.mp | 0) && !sealed(b)); });
    const forced = RL && RL.s && RL.s !== 'atk' ? SK(RL.s) : null;
    if (forced || (!RL && sks.length && Math.random() < 0.33)) {
      const sk = forced || sks[Math.floor(Math.random() * sks.length)]; b.mp -= sk.mp | 0; await say(`${b.name}は ${sk.name}を はなった！`, 500); const fk = fxKey(sk); AU.se(fxSE(fk)); flashA = 0.4;
      if (isBuff(sk)) { const de = sk.kind.startsWith('de'), alive = st.party.filter(m => m.hp > 0), L = sk.kind === 'buff' ? [b] : sk.kind === 'buffall' ? B.en.filter(x => x.hp > 0) : sk.kind === 'debuff' ? [alive[Math.floor(Math.random() * alive.length)]].filter(Boolean) : alive; L.forEach(x => fx(fk, ...(x.e ? [x.x, x.cy] : memXY(x)))); if (L.length) await sleep(300); for (const x of L) { if (sk.sta && stDef(sk.sta)) await addAil(x, sk.sta, de ? (sk.ailP || 100) : 100, say, sk.dur); else await addBuff(x, sk.bst || 'atk', (de ? -1 : 1) * (sk.bn || 1), sk.bt, say); } return; }
      if (sk.kind === 'cure') { fx(fk, b.x, b.cy); cureX(b); AU.se('heal'); return say(`${b.name}の 状態異常が なおった！`, 600); }
      if (sk.kind === 'trans') { B.form.set(b, { sk, t: sk.tt | 0 }); B.used.add(b.name + ':' + sk.id); fx(fk === 'none' ? 'x:up1' : fk, b.x, b.cy); AU.se('lvup'); if (sk.thp) b.hp = Math.min(e.hp, b.hp + Math.round(e.hp * sk.thp / 100)); return say(sk.tname ? `${b.name}は ${sk.tname}に なった！` : `${b.name}の ちからが みなぎった！`, 800); }
      if (sk.kind === 'revive') { const x = deadE[0]; x.hp = Math.max(1, Math.round(x.e.hp * (sk.power || 50) / 100)); x.dead = 0; x.ail = null; B.sts.delete(x); fx(fk, x.x, x.cy); AU.se('heal'); return say(`${x.name}が いきかえった！`, 650); }
      if (sk.kind === 'mpheal') { fx(fk, b.x, b.cy); b.mp = Math.min(e.mp | 0, (b.mp | 0) + (sk.power | 0)); AU.se('heal'); return say(`${b.name}の MPが かいふくした！`, 600); }
      if (sk.kind === 'heal' || sk.kind === 'healall') { const L = sk.kind === 'healall' ? B.en.filter(x => x.hp > 0) : [b]; for (const x of L) { fx(fk, x.x, x.cy); let v = sk.f ? fdmg(sk.f, sk.fv, fcE(b), fcE(x)) : NaN; if (isNaN(v)) v = sk.power; x.hp = Math.min(x.e.hp, x.hp + Math.max(0, Math.round(v))); if (sk.cure) x.ail = null; } AU.se('heal'); return say(sk.kind === 'healall' ? 'まものたちの きずが ふさがった！' : `${b.name}の きずが ふさがった！`, 600); }
      const L = sk.kind === 'all' ? st.party.filter(m => m.hp > 0) : [alive1(st.party, Math.floor(Math.random() * st.party.length))].filter(Boolean); if (sk.kind !== 'all' && L[0]) L[0] = await coverOf(L[0], say);
      L.forEach(m => m.hp > 0 && fx(fk === 'slash' ? 'claw' : fk === 'x:slash1' ? 'x:hit4' : fk, ...memXY(m))); if (L.length && fk !== 'none') await sleep(260);
      const el = elOf(sk), hits = Math.max(1, Math.min(9, sk.hits | 0 || 1)); let got = 0;
      for (let h = 0; h < hits; h++) for (const m0 of L) { const m = h && sk.kind !== 'all' ? alive1(st.party, st.party.indexOf(m0)) : m0; if (!m || m.hp <= 0) continue;
        const em = el && traitsOf(m).some(t => t.elr === el) ? 0.5 : 1;
        if (sk.power > 0 || sk.f) { let d = sk.f ? fdmg(sk.f, sk.fv, fcE(b), { ...fcM(m), def: sk.pierce ? 0 : fcM(m).def }) : NaN; if (isNaN(d)) d = (sk.power + (sk.phys ? e.atk * bm(b, 'atk') : eMat(e) * bm(b, 'mat')) * 0.3 - (sk.pierce ? 0 : sk.phys ? stat(m).def * bm(m, 'def') : stat(m).mdf * bm(m, 'mdf')) * 0.25) * rnd(0.9, 1.1);
          d = Math.max(1, Math.round(d * em * envMul(el))); if (em < 1) await say(`${stat(m).name}には あまり きかない…`, 450); await hitMember(m, d, say); got += d; }
        if (sk.ail) await addAil(m, sk.ail, sk.ailP, say, sk.dur); await addsHit(sk.adds, m, say, sk.dur); }
      await addsMe(sk.adds, b, say, sk.dur);
      if (sk.drain && got > 0) { b.hp = Math.min(e.hp, b.hp + Math.round(got * sk.drain / 100)); await say(`${b.name}は HPを すいとった！`, 500); }
      return;
    }
    let m = alive1(st.party, Math.floor(Math.random() * st.party.length)); if (!m) return;
    b.fl = -performance.now(); await say(`${b.name}の こうげき！`, 380); m = await coverOf(m, say);
    if (Math.random() < 0.06) { AU.se('miss'); return say(`${stat(m).name}は ひらりと かわした！`, 550); }
    fx('claw', ...memXY(m)); await sleep(180);
    let d = P.atkF ? fdmg(P.atkF, 10, fcE(b), fcM(m)) : NaN; if (isNaN(d)) d = (e.atk * bm(b, 'atk') - stat(m).def * bm(m, 'def') * 0.5) * rnd(0.85, 1.15);
    await hitMember(m, Math.max(1, Math.round(d)), say); if (e.ail) await addAil(m, e.ail, e.ailP, say); await addsHit(e.adds, m, say); await addsMe(e.adds, b, say); await counterM(m, b, say);
  };
  // 召喚が おわる: よびだした モンスターは きえて、さがっていた なかまが そのままの 状態で もどる
  const endSum = async say => { const S = B && B.sum; if (!S) return; st.party = S.saved; B.sum = null; B.sts.delete(S.m); B.form.delete(S.m); AU.se('door'); await say(`${S.name}は かえっていった。\nなかまが もどってきた！`, 900); };
  // 勝ったとき: けいけんち・お金・おとした アイテムを くばり、リザルト画面に まとめて 出す (P.noResult で むかしの メッセージ)
  const expFrac = m => { if (m.lv >= 99) return 1; const a = expFor(m.lv, m), b = expFor(m.lv + 1, m); return Math.max(0, Math.min(1, (m.exp - a) / Math.max(1, b - a))); };
  // レベルアップの くわしい 能力の まど: まえ → あと (+ふえた ぶん)
  const LVK = () => [['hp', TM('hp')], ['mp', TM('mp')], ['atk', TSN('atk')], ['def', TSN('def')], ['mat', TSN('mat')], ['mdf', TSN('mdf')], ['spd', TSN('spd')]];
  const TSN = k => String((P.terms || {})[k] || '').trim() || { atk: 'こうげき', def: 'ぼうぎょ', mat: 'まりょく', mdf: 'まほうぼうぎょ', spd: 'すばやさ' }[k];
  const lvDetail = async r => {
    const K = LVK(), s = r.sb, bw = Math.min(W - 16, 220), bh = 36 + K.length * 13 + 6, bx = (W - bw) / 2, by = Math.max(4, (H - bh) / 2 - 10), t0 = performance.now(); AU.se('lvup');
    const u = { type: 'res', draw: c => {
      c.fillStyle = 'rgba(0,0,0,.45)'; c.fillRect(-10, -10, W + 20, FH + 20); winBox(c, bx, by, bw, bh);
      tx(c, `${s.name}`, bx + 10, by + 6, '#ffffff', 10); tx(c, `${TM('lv')} ${r.lv0} → ${r.m.lv}`, bx + bw - 10, by + 6, '#ffe680', 10, 'right');
      c.fillStyle = 'rgba(255,255,255,.25)'; c.fillRect(bx + 8, by + 21, bw - 16, 1);
      K.forEach(([k, n], i) => { const yy = by + 27 + i * 13, d = s[k] - r.sa[k], show = performance.now() - t0 > 120 + i * 70; tx(c, n, bx + 12, yy, '#a8b0d8', 9); tx(c, String(r.sa[k]), bx + bw - 92, yy, '#ffffff', 9, 'right'); tx(c, '→', bx + bw - 80, yy, '#a8b0d8', 9, 'center');
        if (show) { tx(c, String(s[k]), bx + bw - 46, yy, d > 0 ? '#ffe680' : '#ffffff', 9, 'right'); if (d) tx(c, (d > 0 ? '+' : '') + d, bx + bw - 10, yy, d > 0 ? '#8cff9a' : '#ff8a8a', 9, 'right'); } });
    } };
    UI.push(u); await sleep(300); for (;;) { const kk = await key(); if (kk === 'a' || kk === 'b') break; } rmUI(u); AU.se('ok');
  };
  const victory = async () => {
    AU.bgm(P.winBgm || 'victory'); B.text = ''; const BK = st.book || (st.book = {}); B.en.forEach(b => { BK[b.e.id] = (BK[b.e.id] || 0) + 1; });
    const up = k => 1 + Math.max(0, ...st.party.filter(m => m.hp > 0).map(m => tsum(m, k))) / 100;
    const exp = Math.round(B.en.reduce((a, b) => a + (b.e.exp || 0) + (b.px || 0), 0) * up('expUp')), gold = Math.round(B.en.reduce((a, b) => a + (b.e.gold || 0) + (b.pg || 0), 0) * up('goldUp'));
    st.gold += gold; if (!SIM) { const p = PS(); p.win++; p.kill += B.en.length; p.gold += gold; }
    const got = [], addI = (it, who) => { st.items[it.id] = (st.items[it.id] || 0) + 1; got.push({ it, who }); };
    for (const b of B.en) if (b.e.drop && Math.random() * 100 < (b.e.rate || 0)) { const it = IT(b.e.drop); if (it) addI(it, b.name); }
    for (const b of B.en) for (const d of b.e.drops || []) { const it = IT(d.id); if (it && Math.random() * 100 < (d.n || 0)) addI(it, b.name); }
    const rows = [], learn = [];
    for (const m of st.party) {
      const r = { m, lv0: m.lv, f0: expFrac(m), up: '', dead: m.hp <= 0 }; rows.push(r); if (r.dead) { r.f1 = r.f0; continue; }
      m.exp += exp; const s0 = skillsAll(m).map(s => s.id), a = stat(m);
      while (m.exp >= expFor(m.lv + 1, m) && m.lv < 99) { const x = stat(m); m.lv++; const y = stat(m); m.hp += y.hp - x.hp; m.mp += y.mp - x.mp; }
      const b = stat(m); r.sa = a; r.sb = b; if (m.lv > r.lv0) r.up = `${TM('hp')}+${b.hp - a.hp} ${TS1('atk')}+${b.atk - a.atk} ${TS1('def')}+${b.def - a.def}`; r.f1 = expFrac(m);
      for (const s of skillsAll(m)) if (!s0.includes(s.id)) { s0.push(s.id); learn.push(`${b.name}は ${s.name}を おぼえた！`); }
    }
    if (P.noResult) {
      await message(`まものたちを やっつけた！\n${exp}ポイントの ${TM('exp')}を かくとく。\n${gold}${GN()}を てにいれた！`);
      for (const r of rows) if (r.up) { AU.se('lvup'); await message(`${stat(r.m).name}は ${TM('lv')}${r.m.lv}に あがった！\n${P.noLvDetail ? r.up : LVK().map(([k, n]) => `${n}+${r.sb[k] - r.sa[k]}`).join(' ')}`); }
      for (const l of learn) await message(l);
      for (const g of got) { AU.se('item'); await message(`${g.who}は ${g.it.name}を おとしていった！`); }
    } else {
      const t0 = performance.now(), cnt = {}; got.forEach(g => { cnt[g.it.name] = (cnt[g.it.name] || 0) + 1; }); const iL = Object.entries(cnt).map(([k, v]) => k + (v > 1 ? '×' + v : ''));
      if (rows.some(r => r.up)) setTimeout(() => AU.se('lvup'), 650); else if (got.length) setTimeout(() => AU.se('item'), 400);
      const u = { type: 'res', draw: c => {
        const k = Math.min(1, (performance.now() - t0) / 700), n = rows.length, rh = n > 4 ? 14 : 18, x0 = 12, ww = W - 24, hh = 44 + (iL.length ? 12 : 0) + n * rh + 14, y0 = Math.max(4, (H - hh) / 2 - 6);
        c.fillStyle = 'rgba(0,0,0,.5)'; c.fillRect(-10, -10, W + 20, FH + 20); winBox(c, x0, y0, ww, hh); tx(c, '🏆 しょうり！', W / 2, y0 + 5, '#ffe680', 12, 'center');
        tx(c, `${TM('exp')} +${exp}`, x0 + 10, y0 + 24, '#ffffff', 9); tx(c, `+${gold} ${TM('gold')}`, x0 + ww - 10, y0 + 24, '#ffe680', 9, 'right');
        let y = y0 + 37; if (iL.length) { c.save(); c.beginPath(); c.rect(x0 + 4, y - 2, ww - 8, 12); c.clip(); tx(c, '🎁 ' + iL.join('、'), x0 + 10, y, '#a0ffa0', 8); c.restore(); y += 12; }
        c.fillStyle = 'rgba(255,255,255,.25)'; c.fillRect(x0 + 8, y, ww - 16, 1); y += 4;
        rows.forEach((r, i) => {
          const yy = y + i * rh, s = stat(r.m), done = k >= 0.6 || !r.up;
          tx(c, s.name, x0 + 10, yy, r.dead ? '#ff7a7a' : '#ffffff', n > 4 ? 8 : 9);
          tx(c, r.up && k >= 0.6 ? `${TM('lv')} ${r.lv0} → ${r.m.lv}` : `${TM('lv')} ${r.lv0}`, x0 + 88, yy, r.up && k >= 0.6 ? '#ffe680' : '#a8b0d8', 8);
          const f = r.up ? (k < 0.6 ? r.f0 + (1 - r.f0) * k / 0.6 : r.f1 * (k - 0.6) / 0.4) : r.f0 + (r.f1 - r.f0) * k, bx = x0 + 10, by = yy + (n > 4 ? 10 : 11), bw = 70;
          c.fillStyle = '#18161f'; c.fillRect(bx - 1, by - 1, bw + 2, 5); c.fillStyle = '#3a3f6a'; c.fillRect(bx, by, bw, 3); c.fillStyle = r.dead ? '#806060' : '#6ac8ff'; c.fillRect(bx, by, bw * f, 3);
          if (r.up && done) { if (Math.floor(t * 3) % 3) tx(c, 'LEVEL UP!', x0 + ww - 10, yy, '#ffe680', 8, 'right'); if (n <= 4 && P.noLvDetail) tx(c, r.up, x0 + ww - 10, yy + 9, '#a0ffa0', 7, 'right'); }
        });
        if (k >= 1 && Math.floor(t * 2) % 2) tx(c, 'A ▶', x0 + ww - 10, y0 + hh - 11, '#a8b0d8', 7, 'right');
      } };
      UI.push(u); await sleep(350); for (;;) { const kk = await key(); if (kk === 'a' || kk === 'b') break; } rmUI(u); AU.se('ok');
      if (!P.noLvDetail) for (const r of rows) if (r.up) await lvDetail(r);
      for (const l of learn) await message(l);
    }
    st.wins = (st.wins | 0) + 1;
    await recruit();
  };
  // 敵が 仲間に なりたがる (敵の「仲間に なる 確率」。1回の 戦闘で 1体まで、おなじ しゅるいは jmax 体まで、jsw の スイッチが ON のときだけ)
  const recruit = async () => {
    if (!B.join) return; const cnt = id => [...st.party, ...RES()].filter(m => m.a === '@' + id).length, done = new Set();
    for (const b of B.en) {
      const e = b.e; if (done.has(e.id) || !(e.jr > 0) || cnt(e.id) >= Math.max(1, e.jmax | 0) || !canJoin('@' + e.id)) continue; done.add(e.id); if (Math.random() * 100 >= e.jr) continue;
      b.rise = performance.now(); AU.se('heal'); await sleep(700); await message(`${e.name}は ゆっくり おきあがると、\n${e.jmsg ? fill(e.jmsg) : 'なにか いいたそうに こちらを みている…'}`);
      const w = showMsg(`${e.name}を なかまに しますか？`, '', true), i = await choose(['はい', 'いいえ'], { cancel: false, x: W - 8, alignR: true, y: H - 60, up: true }); rmUI(w);
      if (i === 0) await addMember('@' + e.id, e.jlv || 1, e.jn || e.name); else { b.rise = 0; b.dead = performance.now(); await message(`${e.name}は すこし さみしそうに さっていった。`); }
      return;
    }
  };

  /* ---------- タイトル・おわり ---------- */
  // セーブは 3つ まで (0ばんは まえからの 場所 = いままでの セーブも そのまま つかえる)
  const NSLOT = 3, SAVE = i => 'rpgatelier-save:' + P.id + (opts.test ? ':test' : '') + (i ? ':s' + i : '');
  const readSlot = i => { try { const d = JSON.parse(localStorage.getItem(SAVE(i))); return d && d.party ? d : null; } catch { return null; } };
  // クイックセーブ: マップで 自由に うごける ときだけ。スロット 4 (「クイック」)
  let qsT = 0, qsMsg = '';
  const qsNote = s => { qsMsg = s; qsT = performance.now(); };
  const quick = kind => {
    if (!alive || P.noQuick) return; const free = mode === 'map' && !busy && !UI.length && !waiters.length && pl && !pl.moving;
    if (mode === 'battle') { AU.se('buzz'); return; }   // 戦闘中は クイックセーブ・ロード できない
    if (!free) { AU.se('buzz'); qsNote(kind === 'save' ? 'いまは クイックセーブ できない' : 'いまは クイックロード できない'); return; }
    if (kind === 'save') { try { localStorage.setItem(SAVE(4), JSON.stringify({ ...st, at: Date.now() })); } catch {} AU.se('save'); qsNote('💾 クイックセーブ しました'); return; }
    const d = readSlot(4); if (!d) { AU.se('buzz'); qsNote('クイックセーブが ありません'); return; }
    guard((async () => { busy = true; try { if (!(await askYN('クイックセーブした ところから やりなおしますか？'))) return; const sl = st.slot | 0; st = d; st.slot = sl; AU.se('ok'); await fadeTo(1, 300); start(st.map, st.x, st.y); await fadeTo(0, 300); qsNote('📂 クイックロード しました'); } finally { busy = false; } })());
  };
  const save = i => { st.slot = i; st.at = Date.now(); try { localStorage.setItem(SAVE(i), JSON.stringify(st)); } catch {} };
  const hasSave = () => [0, 1, 2, 3, 4].some(i => readSlot(i));
  const ptStr = s => { s = Math.floor(s || 0); return `${Math.floor(s / 3600)}:${String(Math.floor(s / 60) % 60).padStart(2, '0')}`; };
  const slotPick = async (title, load) => {
    const IX = [...Array(NSLOT).keys(), ...(load && readSlot(3) ? [3] : []), ...(load && readSlot(4) ? [4] : [])];
    const L = IX.map(i => { const d = readSlot(i), nm0 = i === 3 ? 'オート' : i === 4 ? 'クイック' : String(i + 1); if (!d) return { t: `${nm0}:  ----  からっぽ  ----`, dis: load }; const m0 = d.party[0], a = m0 && A(m0.a), mp = P.maps.find(m => m.id === d.map); return { t: `${nm0}: ${a ? a.name : '?'}  L${m0 ? m0.lv : 1}  ${mp ? mp.name : ''}`, r: ptStr(d.pt) }; });
    const fs = readSlot(st && st.slot | 0) ? (st.slot | 0) : 0;
    const k = await choose(L, { title, x: 12, y: 40, w: W - 24, sel: load ? Math.max(0, IX.findIndex(i => readSlot(i) && i === fs)) : (st && st.slot) | 0 }); return k < 0 ? k : IX[k];
  };
  const saveMenu = async () => { for (;;) { const i = await slotPick('どこに セーブする？'); if (i < 0) return false; if (readSlot(i) && !P.saveFast && !(await askYN(`${i + 1}ばんに うわがき しますか？`))) continue; save(i); AU.se('save'); await message(`${i + 1}ばんに セーブしました。`); return true; } };
  const newGame = () => ({ map: P.start.map, x: P.start.x, y: P.start.y, dir: 0, party: (P.party || []).slice(0, PMAX(P)).map(id => newMember(id)).filter(Boolean), items: {}, gold: P.gold || 0, sw: {}, self: {}, v: {}, steps: 0 });
  const title = async () => {
    mode = 'title'; busy = true; UI = []; fadeA = 0; B = null; AU.bgm(P.title.bgm || 'title');
    for (;;) {
      const TL = [CN('t_new'), CN('t_cont')], tw = Math.min(W - 8, Math.max(92, ...TL.map(s => mw(s) + 26)));
      const k = await choose([TL[0], { t: TL[1], dis: !hasSave() }], { x: W / 2 - tw / 2, y: H - 50, w: tw, cancel: false, sel: hasSave() ? 1 : 0 });
      if (k === 0) { st = newGame(); break; }
      if (k === 1) { const i = await slotPick('どれから はじめる？', true); const d = i >= 0 && readSlot(i); if (d) { st = d; st.slot = i >= 3 ? 0 : i; break; } }
    }
    await fadeTo(1, 400); start(st.map, st.x, st.y); await fadeTo(0, 400);
  };
  // 戦闘だけの テスト (データの 敵から)
  let lastTurns = 0;
  // 戦闘バランスの しらべ: おなじ くみあわせで n回 自動で たたかう
  const simTest = async bt => {
    const n = Math.max(1, Math.min(500, bt.n | 0 || 100)), R = { n: 0, win: 0, lose: 0, draw: 0, turns: [], hp: [], down: [], wturns: [] }, se = AU.se, bg = AU.bgm; AU.se = () => {}; AU.bgm = () => {}; SIM = true;
    try {
      for (let i = 0; i < n && alive; i++) {
        btSetup(bt); st.party.forEach(m => { const t2 = stat(m); m.hp = t2.hp; m.mp = t2.mp; m.ail = null; m.tac = bt.tac || (m.tac && m.tac !== 'manual' ? m.tac : 'balance'); });
        if (!i) loadMap(st.map, st.x, st.y, st.dir); UI = [];
        const r = await battle(bt.en, { esc: false, noJoin: true, boss: bt.boss, bg: bt.bg || (map && map.bbg) }); UI = [];
        const mx = st.party.reduce((a, m) => a + stat(m).hp, 0) || 1, now = st.party.reduce((a, m) => a + Math.max(0, m.hp), 0);
        R.n++; R[r === 'win' ? 'win' : r === 'lose' ? 'lose' : 'draw']++; R.turns.push(lastTurns); if (r === 'win') { R.hp.push(now / mx); R.wturns.push(lastTurns); } R.down.push(st.party.filter(m => m.hp <= 0).length);
        if (i % 5 === 4) { opts.onSim && opts.onSim(R, false); await new Promise(ok => setTimeout(ok, 0)); }
      }
    } finally { SIM = false; AU.se = se; AU.bgm = bg; }
    opts.onSim && opts.onSim(R, true);
  };
  const btSetup = bt => {
    st = newGame();
    if (bt.party && bt.party.length) { const pt = bt.party.map(q => { const m = newMember(q.a, Math.max(1, Math.min(99, q.lv | 0 || 1))); if (m && Array.isArray(q.eq)) m.eq = slotsM(m).map((x, i) => (q.eq[i] && IT(q.eq[i]) ? q.eq[i] : '')); return m; }).filter(Boolean); if (pt.length) st.party = pt; }   // 自由に くんだ パーティ (装備も)
    else if (bt.lv) st.party.forEach(m => { m.lv = Math.max(1, Math.min(99, bt.lv | 0)); m.exp = expFor(m.lv, m); });
    if (bt.items) st.items = Object.fromEntries(Object.entries(bt.items).filter(([id, n]) => IT(id) && n > 0));
  };
  const battleTest = async bt => {
    btSetup(bt);
    const full = () => st.party.forEach(m => { const t2 = stat(m); m.hp = t2.hp; m.mp = t2.mp; m.ail = null; });
    loadMap(st.map, st.x, st.y, st.dir); mode = 'map'; busy = true;
    for (;;) {
      full(); if (bt.items) st.items = Object.fromEntries(Object.entries(bt.items).filter(([id, n]) => IT(id) && n > 0)); const r = await battle(bt.en, { noRetry: true, esc: true, boss: bt.boss, bg: bt.bg || map.bbg }); mode = 'map'; busy = true; UI = [];
      const k = await choose(['もういちど たたかう', 'テストを おわる'], { title: r === 'win' ? '🏆 かった！' : r === 'lose' ? '💀 まけた…' : '🏃 にげた', x: (W >> 1) - 80, y: (H >> 1) - 30, w: 160 });
      if (k !== 0) return opts.onQuit && opts.onQuit();
    }
  };
  const start = (id, x, y) => { fixSeen(); if (!st.seenI) seeAll(); mode = 'map'; busy = false; loadMap(id, x, y, st.dir); setTimeout(autoCheck, 50); };
  const gameOver = async () => { mode = 'gameover'; busy = true; UI = []; AU.bgm('sad'); await sleep(600); for (;;) { const k = await key(); if (k === 'a' || k === 'b') break; } return opts.test && opts.onQuit ? opts.onQuit() : title(); };
  const ending = async text => { await fadeTo(1, 800); mode = 'end'; busy = true; UI = []; endT = performance.now(); endText = fill(text || 'おわり'); fadeA = 0; AU.bgm('title'); await sleep(2500); for (;;) { const k = await key(); if (k === 'a' || k === 'b') break; } return opts.test && opts.onQuit ? opts.onQuit() : title(); };
  let endT = 0, endText = '';

  /* ---------- 描く ---------- */
  const BBG = {
    field: ['#7ec8f0', '#cfeefc', '#5cab3e', '#4c9832'], forest: ['#3a7a5a', '#8ac8a0', '#2f7a2a', '#245e20'], cave: ['#1a1410', '#3d322a', '#5a493b', '#3d322a'], castle: ['#2a2040', '#5a4a7a', '#8a8090', '#6f6f7c'],
    night: ['#0a0f2a', '#2a3a6a', '#2a4a3a', '#1a3a2a'], sea: ['#6ac0f0', '#d0f0ff', '#3a7bd5', '#2650a0'], lava: ['#3a0a0a', '#8a2a1a', '#5a2a1a', '#d8461c'],
    arcade: ['#916352', '#e08a50', '#b45839', '#a04e32'], park: ['#7ab8e8', '#cfe6f0', '#aa9176', '#9a8266'], rainst: ['#283459', '#3a3a6a', '#333658', '#2a2c4a'], ruinst: ['#2b403c', '#3a5550', '#435958', '#354a48'], aqua: ['#0f6992', '#125f8d', '#103a6a', '#114879'], sewer: ['#473a35', '#576254', '#5f504f', '#635351'], skyclock: ['#b38ab0', '#b49598', '#c5a9b2', '#d2b5bc'], ruinpark: ['#934c7a', '#5c3c52', '#5b344f', '#6c3e59'], dusktown: ['#be7458', '#865e4d', '#694a4c', '#7e5651'], nightst: ['#674a61', '#765d67', '#4b4154', '#5a4b59'], crossing: ['#5e83b0', '#7d7d8d', '#706d7e', '#636273'], station: ['#60a3c5', '#798680', '#c6afa6', '#d6bcac'],
  };
  // 絵の 背景: 敵の 足もとより 少し 下までを 絵で うめ、その下は 絵の いちばん 下の 色を のばす
  const drawBgImg = (c, im, R) => { const k = Math.max(W / im.width, R / im.height), dw = im.width * k, dh = im.height * k, dx = (W - dw) / 2, dy = R - dh; c.imageSmoothingEnabled = true; c.drawImage(im, dx, dy, dw, dh); c.drawImage(im, 0, im.height - 2, im.width, 2, dx, R - 0.5, dw, FH - R + 1); };
  const drawBattle = c => { drawBattle0(c); if (B && autoBat) { const s = 'AUTO (B で とめる)'; c.font = FONT(8); const bw = mw(s) + 12; winBox(c, W - bw - 4, 22, bw, 14); tx(c, s, W - bw / 2 - 4, 25, '#8cff9a', 8, 'center'); } };
  const drawBattle0 = c => {
    const oy = BY(), fy0 = BFY(), fy = fy0 - EUP(), go = BPORT() ? Math.max(oy, fy0 - 150) : oy - (SIDE() ? 40 : 0), g = BBG[B.bg] || BBG.field, gr = c.createLinearGradient(0, 0, 0, 110 + go); gr.addColorStop(0, g[0]); gr.addColorStop(1, g[1]); c.fillStyle = gr; c.fillRect(0, 0, W, 110 + go);
    const gr2 = c.createLinearGradient(0, 0, 0, 110 + go); gr2.addColorStop(0, g[0]); gr2.addColorStop(1, g[1]); c.fillStyle = gr2; c.fillRect(0, 0, W, 100 + go); c.fillStyle = g[2]; c.fillRect(0, 96 + go, W, FH - 96 - go); c.fillStyle = g[3]; for (let i = 0; i < 7; i++) c.fillRect(0, 99 + go + i * i * 1.6, W, 1);
    if (B.bg === 'night') { c.fillStyle = '#fff'; for (let i = 0; i < 30; i++) c.fillRect((i * 53) % W, (i * 31) % (90 + go), 1, 1); }
    { const im = bgImg(B.bg, P); if (im) drawBgImg(c, im, BPORT() ? FH : 150 + oy); }
    const now = performance.now();
    B.en.forEach((b, i) => {
      const img = enemyCv(b.e, P); let w = b.w, h = w, y = fy - h, a = 1, dx = 0;
      const ik = Math.min(1, (now - B.it0) / B.itD); if (ik < 1) { a = ik; if (B.boss) { const sc = 0.3 + 0.7 * (1 - (1 - ik) ** 3); w = b.w * sc; h = w; y = fy - h; } else y -= 8 * (1 - ik); }
      if (b.sh && now - b.sh < 300) dx = Math.sin((now - b.sh) / 18) * 3 * (1 - (now - b.sh) / 300);
      if (b.rise) { const rk = Math.min(1, (now - b.rise) / 700); a = rk; h = b.w * (0.35 + 0.65 * (1 - (1 - rk) ** 2)); y = fy - h; }
      else if (b.morph && now - b.morph < 800) { const rk = (now - b.morph) / 800; a = Math.min(1, rk * 2); h = b.w * (0.3 + 0.7 * (1 - (1 - rk) ** 3)); y = fy - h; }
      else if (b.dead) { const dk = Math.min(1, (now - b.dead) / 400); a = 1 - dk; if (a <= 0) return; h = b.w * (1 - dk * 0.6); y = fy - h; }
      if (b.fl > 0 && now - b.fl < 300 && Math.floor((now - b.fl) / 50) % 2) return;
      const lunge = b.fl < 0 && now + b.fl < 200 ? 4 : 0;
      c.save(); c.globalAlpha = a; c.imageSmoothingEnabled = img.width > 64; c.imageSmoothingQuality = 'high'; c.drawImage(img, b.x - w / 2 + dx, y + lunge + Math.sin(t * 2 + i) * 1.2, w, h); if (b.dead && !b.rise) { c.globalCompositeOperation = 'source-atop'; c.fillStyle = 'rgba(255,255,255,.5)'; c.fillRect(b.x - w / 2 + dx, y, w, h); } c.restore();
      const hpb = !P.noEhp && b.hp > 0 && !b.dead && ((st.book || {})[b.e.id] | 0) > 0;
      if (hpb) { const bw = Math.max(24, Math.min(48, w * 0.8)), bx = b.x - bw / 2 + dx, by = y - 6, f = Math.max(0, Math.min(1, b.hp / Math.max(1, b.e.hp))); c.fillStyle = '#18161f'; c.fillRect(bx - 1, by - 1, bw + 2, 5); c.fillStyle = '#3a2a2a'; c.fillRect(bx, by, bw, 3); c.fillStyle = f > 0.5 ? '#6ae07a' : f > 0.2 ? '#ffd040' : '#ff5a4a'; c.fillRect(bx, by, bw * f, 3); }
      if (B.sel === i) { tx(c, '▼', b.x, y - 10 - (hpb ? 5 : 0) + Math.sin(t * 8) * 1.5, '#ffe680', 10, 'center'); const wk = !P.noWeak && st.weak && st.weak[b.e.id]; if (wk && wk.length) { const s = 'じゃくてん ' + wk.map(q => (allEls(P).find(x => x[0] === q) || [0, q])[1]).join('・'); c.font = FONT(8); const bw = mw(s) + 8, bx = Math.max(2, Math.min(W - bw - 2, b.x - bw / 2)); c.fillStyle = 'rgba(0,0,0,.65)'; c.fillRect(bx, y - 24, bw, 12); tx(c, s, bx + 4, y - 22, '#ffb060', 8); } }
      if (b.hp > 0) { const L = stIcons(b); if (L.length) drawIcons(c, L, b.x, fy, 'center'); }
      if (b.hp > 0 && b.e.brk > 0) { const bx0 = b.x - b.w / 2, by0 = fy - b.w; if (b.brkT) { if (Math.floor(t * 4) % 2) tx(c, 'BREAK', b.x, by0 - 2, '#ffa040', 9, 'center'); } else { c.fillStyle = '#18161f'; rr(c, bx0 - 0.5, by0 + 1.5, 13, 11, 3); c.fill(); c.fillStyle = '#4a8ad8'; rr(c, bx0, by0 + 2, 12, 10, 3); c.fill(); tx(c, String(b.bk), bx0 + 6, by0 + 3, '#ffffff', 8, 'center'); } }
    });
    if (SIDE()) drawSide(c);
    // 行動の 順番: いま 動く ひとは 黄色、おわった ひとは うすく。ゲージ式の 戦闘では つぎに 動く 順の 予想
    const ORD = P.noOrder || B.win ? null : B.ord ? B.ord : B.atb && B.spdOf ? (() => { const L = [...B.atb.keys()].filter(x => x.hp > 0 && x !== B.atbCur && (B.en.includes(x) || st.party.includes(x))).sort((a, b) => (1 - B.atb.get(a)) / B.spdOf(a) - (1 - B.atb.get(b)) / B.spdOf(b)); if (B.atbCur && B.atbCur.hp > 0) L.unshift(B.atbCur); return L.map(x => ({ p: st.party.includes(x) ? 1 : 0, o: x })); })() : null, ORI = B.ord ? B.ordI : B.atbCur ? 0 : -1;
    if (ORD && ORD.length) {
      c.font = FONT(8); const lw = mw('じゅん') + 8; let ml = 5, L, sw, tot; do { L = ORD.map(q => [...(q.p ? stat(q.o).name : q.o.name).replace(/\s+/g, '')].slice(0, ml).join('')); sw = L.map(s => mw(s) + 9); tot = sw.reduce((a, b) => a + b, 0) + lw + 4; } while (tot > W - 8 && --ml > 2);
      const oy2 = (SIDE() ? 40 : 46) + (B.sum ? 17 : 0), bw = Math.min(W - 8, tot); let xx = W - 4 - bw + lw; c.fillStyle = 'rgba(0,0,0,.6)'; c.fillRect(W - 4 - bw, oy2, bw, 13); tx(c, 'じゅん', W - bw, oy2 + 2, '#a8b0d8', 8);
      c.save(); c.beginPath(); c.rect(W - 4 - bw, oy2, bw, 13); c.clip();
      ORD.forEach((q, i) => { const dead = q.o.hp <= 0, cur = i === ORI, col = cur ? '#ffe680' : i < ORI && B.ord || dead ? '#6a6f8a' : q.p ? '#ffffff' : '#ff9a8a'; if (cur) { c.fillStyle = 'rgba(255,230,128,.18)'; c.fillRect(xx - 2, oy2 + 1, sw[i] - 4, 11); } tx(c, L[i], xx, oy2 + 2, col, 8); if (i < L.length - 1) tx(c, '›', xx + sw[i] - 6, oy2 + 2, '#6a6f8a', 8); xx += sw[i]; });
      c.restore();
    }
    if (B.sum) { const sl = `🔮 ${B.sum.name} あと${B.sum.t}ターン`; c.font = FONT(8); winBox(c, 4, 45, Math.min(W - 8, c.measureText(sl).width + 16), 15); tx(c, sl, 9, 48, '#a0ffa0', 8); }
    if (B.ally != null && B.ally >= 0 && SIDE()) { const m = st.party[B.ally]; if (m) { const L = sideLay(B.ally, st.party.length); tx(c, '▶', L.x - L.hh * 0.6 + Math.sin(t * 8) * 1.5, L.y - L.hh * 0.6, '#ffe680', 10, 'center'); } }
    else if (B.ally != null && B.ally >= 0) { const { w, x0 } = pwLay(st.party.length, true); tx(c, '▲', x0 + B.ally * w + w / 2, 44 + Math.sin(t * 8) * 1.5, '#ffe680', 10, 'center'); }
    if (B.text && SIDE()) { const TL = wrap(B.text, W - 22).slice(0, 2); winBox(c, 4, 4, W - 8, 10 + TL.length * 12); TL.forEach((l, i) => tx(c, l, 12, 9 + i * 12, '#ffffff', 10)); }
    else if (B.text) { winBox(c, 4, H - 50, W - 8, 46); const ox = B.act >= 0 ? (B.cw || 140) + 10 : 12; wrap(B.text, W - ox - 10).slice(0, 3).forEach((l, i) => tx(c, l, ox, H - 43 + i * 13, '#ffffff', 10)); }
    // 仲間の HP・MP の かわりを 数字で 出す
    const LH = B.lastHp || (B.lastHp = new Map()); st.party.forEach(m => { const o = LH.get(m); if (o) { const [mx, my] = memXY(m); if (m.hp !== o.hp) { const d = m.hp - o.hp; pop(mx, SIDE() ? my : 52, d > 0 ? '+' + d : String(-d), '', d > 0 ? 'heal' : 'hurt'); } if (m.mp > o.mp) pop(mx + 10, 62, '+' + (m.mp - o.mp), '', 'mp'); } LH.set(m, { hp: m.hp, mp: m.mp }); });
    B.pop = B.pop.filter(p => now - p.t0 < 950); B.pop.forEach(p => {
      const age = now - p.t0, k = age / 950, crit = p.kind === 'crit';
      const yo = k < 0.35 ? -Math.sin(k / 0.35 * Math.PI) * 12 : k < 0.55 ? -Math.sin((k - 0.35) / 0.2 * Math.PI) * 3 : 0;
      const sz = (crit ? 18 : 13) * (age < 110 ? 1.35 - age / 110 * 0.35 : 1), xo = crit && age < 220 ? (Math.random() - 0.5) * 2 : 0, col = POPC[p.kind] || p.col;
      c.save(); c.globalAlpha = k > 0.75 ? (1 - k) / 0.25 : 1; c.font = FONT(sz); c.lineWidth = 3; c.lineJoin = 'round'; c.strokeStyle = '#18161f'; c.textAlign = 'center'; c.textBaseline = 'top';
      const s2 = p.kind === 'mp' ? 'MP' + p.s : p.s; c.strokeText(s2, p.x + xo, p.y + yo); tx(c, s2, p.x + xo, p.y + yo, col, sz, 'center');
      if (crit) { c.font = FONT(8); c.strokeText('かいしん！', p.x, p.y + yo - 9); tx(c, 'かいしん！', p.x, p.y + yo - 9, '#ffb030', 8, 'center'); }
      c.restore(); });
  };
  const drawTitle = c => {
    const g = BBG[P.title.bg] || BBG.night, gr = c.createLinearGradient(0, 0, 0, FH); gr.addColorStop(0, g[0]); gr.addColorStop(1, g[1]); c.fillStyle = gr; c.fillRect(0, 0, W, FH);
    const bgi = bgImg(P.title.bg, P);
    if (!P.title.img && bgi) { drawBgImg(c, bgi, FH); c.fillStyle = 'rgba(0,0,0,.15)'; c.fillRect(0, 0, W, FH); }
    else if (P.title.img && P.images && IMGS.get(P.images[P.title.img])) { const im = IMGS.get(P.images[P.title.img]); const k = Math.max(W / im.width, FH / im.height); c.drawImage(im, (W - im.width * k) / 2, (FH - im.height * k) / 2, im.width * k, im.height * k); c.fillStyle = 'rgba(0,0,0,.25)'; c.fillRect(0, 0, W, FH); }
    else { c.fillStyle = g[2]; for (let x = 0; x < W; x += 2) { const h = 30 + Math.sin(x / 23) * 8 + Math.sin(x / 7) * 3; c.fillRect(x, H - h, 2, h + FH - H); } c.fillStyle = '#fff'; for (let i = 0; i < 40; i++) if ((i * 7 + Math.floor(t * 2)) % 9) c.fillRect((i * 61) % W, (i * 37) % 80, 1, 1); }
    const ttl = P.title.name || 'RPG', sz = Math.min(22, (W - 20) / Math.max(1, [...ttl].length) * 1.05);
    c.font = FONT(sz); c.textAlign = 'center'; c.textBaseline = 'top'; c.lineWidth = 4; c.strokeStyle = '#18161f'; c.strokeText(ttl, W / 2, 40); tx(c, ttl, W / 2, 40, '#ffe680', sz, 'center');
    if (P.title.sub) { c.font = FONT(10); c.lineWidth = 3; c.strokeText(P.title.sub, W / 2, 44 + sz + 4); tx(c, P.title.sub, W / 2, 44 + sz + 4, '#ffffff', 10, 'center'); }
  };
  // 天気・画面の色・タイマー
  const drawFx = c => {
    const wt = st.weather || 'none';
    if (wt === 'rain' || wt === 'storm') { const n = wt === 'storm' ? 140 : 70; c.fillStyle = 'rgba(180,200,255,.6)'; for (let i = 0; i < n; i++) { const y = (i * 37 + t * (wt === 'storm' ? 300 : 200) + i * 13) % (FH + 16) - 8, x = ((i * 53) % W - y * 0.25 + W * 2) % W; c.fillRect(x, y, 1, 5); } }
    if (wt === 'snow') { c.fillStyle = 'rgba(255,255,255,.85)'; for (let i = 0; i < 50; i++) { const y = (i * 29 + t * 25 * (1 + (i % 3) * 0.3)) % (FH + 4) - 2, x = ((i * 61 + Math.sin(t + i) * 6) % W + W) % W; c.fillRect(x, y, 2, 2); } }
    if (tintC[3] > 0.005) { c.fillStyle = `rgba(${tintC[0] | 0},${tintC[1] | 0},${tintC[2] | 0},${tintC[3]})`; c.fillRect(-10, -10, W + 20, FH + 20); }
    if (wt === 'storm' && Math.floor(t * 0.7) % 7 === 0 && (t * 0.7) % 1 < 0.08) { c.fillStyle = 'rgba(255,255,255,.5)'; c.fillRect(-10, -10, W + 20, FH + 20); }
    if (st.timer) { const s = Math.max(0, Math.ceil(st.timer.t)), txt = `${Math.floor(s / 60)}:${String(s % 60).padStart(2, '0')}`; winBox(c, W - 52, 4, 48, 18); tx(c, txt, W - 28, 8, '#ffffff', 10, 'center'); }
  };
  // ミニマップ: タイルの 平均の 色で 1マス 1ドットの 絵を つくり、まわりを 2ばいで 右上に かく
  const tAvg = new Map(); let miniCv = null, miniFor = null;
  const avgOf = cvT => { if (!cvT) return '#000'; const k = cvT; if (tAvg.has(k)) return tAvg.get(k); const o = document.createElement('canvas'); o.width = o.height = 1; const g = o.getContext('2d'); g.imageSmoothingEnabled = true; g.imageSmoothingQuality = 'high'; g.drawImage(cvT, 0, 0, 1, 1); const d = g.getImageData(0, 0, 1, 1).data; const col = `rgb(${d[0]},${d[1]},${d[2]})`; tAvg.set(k, col); return col; };
  const buildMini = () => {
    const o = document.createElement('canvas'); o.width = map.w; o.height = map.h; const g = o.getContext('2d');
    for (let y = 0; y < map.h; y++) for (let x = 0; x < map.w; x++) { const u = map.L1[y * map.w + x]; const top = u && TILES[u] ? tileCv(u, 0) : tileAt0(map, x, y, 0); g.fillStyle = avgOf(top); g.fillRect(x, y, 1, 1); if (u && TILES[u] && !TILES[u].p) { g.fillStyle = 'rgba(0,0,0,.35)'; g.fillRect(x, y, 1, 1); } }
    miniCv = o; miniFor = map;
  };
  const miniOn = () => P.mini && !map.noMini && !st.miniOff && !UI.some(u => u.type !== 'msg');
  // 目的地ナビ: 選んだ クエストの 行き先を 矢印で しめす (ちがう マップなら そこへ 行く 出口を さがす)
  const naviDest = q => { if (!q || q.done) return null; if (q.rq) { const r = RQ(q.rq); if (r && q.from && (st.reqs || {})[r.id] && st.reqs[r.id].s === 'on' && reqHave(r) >= reqNeed(r)) return { ...q.from, rep: true }; } return q.to || null; };
  const drawNavi = c => {
    const q = (st.quests || []).find(x => x.n === st.navi), d = naviDest(q); if (!d) return;
    let tg = null, far = '';
    if (d.map === map.id) tg = d; else { const e = evs.find(e => e.pg && !e.gone && (e.pg.cmds || []).some(k => k.c === 'move' && k.map === d.map)); if (e) tg = { x: e.x, y: e.y }; const mp = P.maps.find(m => m.id === d.map); far = mp ? mp.name : '?'; }
    const lab = `📍 ${q.n}` + (d.rep ? ' (ほうこく)' : '') + (far ? ` → ${far}` : tg ? `  あと ${Math.abs(tg.x - pl.x) + Math.abs(tg.y - pl.y)}歩` : '');
    c.font = FONT(8); const bw = Math.min(W - 60, mw(lab) + 14); c.globalAlpha = 0.85; winBox(c, (W - bw) / 2, 4, bw, 14); c.globalAlpha = 1; tx(c, lab, W / 2, 7, '#ffe680', 8, 'center');
    if (!tg) return;
    const sx = tg.x * TS - cam[0] + TS / 2, sy = tg.y * TS - cam[1] + TS / 2, bob = Math.sin(t * 6) * 2;
    if (sx >= 0 && sx <= W && sy >= 0 && sy <= FH) { tx(c, '▼', sx, sy - TS - 4 + bob, '#ffe680', 10, 'center'); return; }
    const px = pl.x * TS - cam[0] + TS / 2, py = pl.y * TS - cam[1] + TS / 2, a = Math.atan2(sy - py, sx - px), m = 14;
    const k = Math.min(Math.abs((Math.cos(a) > 0 ? W - m - px : px - m) / (Math.cos(a) || 1e-6)), Math.abs((Math.sin(a) > 0 ? FH - m - 30 - py : py - m - 16) / (Math.sin(a) || 1e-6)));
    const ax = px + Math.cos(a) * k, ay = py + Math.sin(a) * k; c.save(); c.translate(ax, ay); c.rotate(a); c.fillStyle = '#ffe680'; c.strokeStyle = '#3a2a00'; c.lineWidth = 1.5;
    c.beginPath(); c.moveTo(8 + bob, 0); c.lineTo(-5 + bob, -6); c.lineTo(-2 + bob, 0); c.lineTo(-5 + bob, 6); c.closePath(); c.stroke(); c.fill(); c.restore();
  };
  const drawMini = c => {
    if (miniFor !== map) buildMini();
    const Z = 2, vw = 30, vh = 22, bw = vw * Z + 4, bh = vh * Z + 4, x0 = W - bw - 4, y0 = 4;
    const cxT = Math.max(0, Math.min(Math.max(0, map.w - vw), pl.x - (vw >> 1))), cyT = Math.max(0, Math.min(Math.max(0, map.h - vh), pl.y - (vh >> 1)));
    c.save(); c.globalAlpha = 0.85; c.fillStyle = '#000'; c.fillRect(x0, y0, bw, bh); c.strokeStyle = '#fff'; c.lineWidth = 1; c.strokeRect(x0 + 0.5, y0 + 0.5, bw - 1, bh - 1);
    const sw = Math.min(vw, map.w), sh = Math.min(vh, map.h), ox = x0 + 2 + (vw - sw) * Z / 2, oy = y0 + 2 + (vh - sh) * Z / 2;
    c.imageSmoothingEnabled = false; c.drawImage(miniCv, cxT, cyT, sw, sh, ox, oy, sw * Z, sh * Z); c.globalAlpha = 1;
    const inV = (x, y) => x >= cxT && y >= cyT && x < cxT + sw && y < cyT + sh;
    evs.forEach(e => { if (!e.pg || e.gone || !e.pg.spr || e.pg.spr === 'none' || e.pg.spr.startsWith('o:') || !inV(e.x, e.y)) return; c.fillStyle = String(e.ev.id).startsWith('sym') ? '#ff5a5a' : '#ffe680'; c.fillRect(ox + (e.x - cxT) * Z, oy + (e.y - cyT) * Z, Z, Z); });
    for (const [o2, col] of [[st.ship, '#8ad0ff'], [st.air, '#ff9ad0']]) if (o2 && o2.map === map.id && inV(o2.x, o2.y) && !(o2 === st.ship && st.riding) && !(o2 === st.air && st.flying)) { c.fillStyle = col; c.fillRect(ox + (o2.x - cxT) * Z, oy + (o2.y - cyT) * Z, Z, Z); }
    { c.fillStyle = Math.floor(t * 3) % 2 ? '#ff3a3a' : '#ffffff'; c.fillRect(ox + (pl.x - cxT) * Z - 1, oy + (pl.y - cyT) * Z - 1, Z + 2, Z + 2); }
    c.restore();
  };
  const drawEnSpr = (b, id, x, y) => { const e = EN(id); if (!e) return; const im = enemyCv(e, P); b.save(); b.fillStyle = 'rgba(0,0,0,.25)'; b.fillRect(Math.round(x + 3), Math.round(y + 11), 10, 3); b.imageSmoothingEnabled = im.width > 32; b.drawImage(im, Math.round(x), Math.round(y - 3 + Math.sin(t * 6 + x) * 1), 16, 16); b.restore(); };
  const render = () => {
    const c = cx; c.setTransform(1, 0, 0, 1, 0, 0); c.imageSmoothingEnabled = false; c.fillStyle = '#000'; c.fillRect(0, 0, cv.width, cv.height);
    const sx = shakeT > 0 ? (Math.random() - 0.5) * 6 : 0, sy = shakeT > 0 ? (Math.random() - 0.5) * 4 : 0;
    if (mode === 'map' && map) {
      const fr = Math.floor(t * 2.5), b = bx; b.setTransform(K, 0, 0, K, 0, 0); b.imageSmoothingEnabled = false; b.fillStyle = '#000'; b.fillRect(0, 0, W, FH);
      const rpx = (pl.x - DX[pl.dir] * (pl.moving ? 1 - pl.mv : 0)) * TS, rpy = (pl.y - DY[pl.dir] * (pl.moving ? 1 - pl.mv : 0)) * TS;
      const mw = map.w * TS, mh = map.h * TS, camX = cam[0] = mw <= W ? (mw - W) / 2 : Math.max(0, Math.min(mw - W, rpx + 8 - W / 2)), camY = cam[1] = mh <= H ? (mh - H) / 2 : Math.max(0, Math.min(mh - H, rpy + 8 - H / 2));
      const x0 = Math.max(0, Math.floor(camX / TS)), y0 = Math.max(0, Math.floor(camY / TS)), x1 = Math.min(map.w, x0 + VW + 2), y1 = Math.min(map.h, y0 + Math.ceil(FH / TS) + 2);
      for (let y = y0; y < y1; y++) for (let x = x0; x < x1; x++) { const a = tileAt0(map, x, y, fr); if (a) b.drawImage(a, Math.round(x * TS - camX), Math.round(y * TS - camY), TS, TS); const u = map.L1[y * map.w + x]; if (u && TILES[u] && !TILES[u].over) b.drawImage(tileXY(u, x, y, fr), Math.round(x * TS - camX), Math.round(y * TS - camY), TS, TS); }
      const ch = evs.filter(e => e.pg && !e.gone && e.pg.spr && e.pg.spr !== 'none').map(e => { const ex = (e.x - DX[e.dir] * (e.moving ? 1 - e.mv : 0)) * TS, ey = (e.y - DY[e.dir] * (e.moving ? 1 - e.mv : 0)) * TS, ob = e.pg.spr.startsWith('o:'); return { y: ey + (e.pg.pri === 'above' ? 1000 : blocks(e) ? 0 : -100), f: () => e.pg.spr.startsWith('en:') ? drawEnSpr(b, e.pg.spr.slice(3), ex - camX, ey - camY) : drawSprite(b, e.pg.spr, ex - camX, ey - camY - (ob ? 0 : 2), e.dir, e.moving ? (e.mv < 0.5 ? 1 + (e.x + e.y) % 2 : 0) : ob ? Math.floor(t * 1.5) : e.pg.step ? [1, 0, 2, 0][Math.floor(t * 5) % 4] : 0, P) }; });
      const lead = st.party.map(m => stat(m).spr).find(Boolean) || 'c:hero';
      if (st.ship && !st.riding && st.ship.map === map.id) ch.push({ y: st.ship.y * TS, f: () => drawSprite(b, 'o:ship', st.ship.x * TS - camX, st.ship.y * TS - camY, 0, Math.floor(t * 1.5), P) });
      if (st.air && !st.flying && st.air.map === map.id) ch.push({ y: st.air.y * TS, f: () => drawSprite(b, 'o:air', st.air.x * TS - camX, st.air.y * TS - camY, 0, Math.floor(t * 1.5), P) });
      if (st.flying) { /* 上に かく */ } else if (st.riding) ch.push({ y: rpy, f: () => drawSprite(b, 'o:ship', rpx - camX, rpy - camY, pl.dir, Math.floor(t * 1.5), P) });
      else if (!st.flying) ch.push({ y: rpy, f: () => drawSprite(b, lead, rpx - camX, rpy - camY - 2, pl.dir, pl.moving ? (pl.mv < 0.5 ? 1 + (pl.x + pl.y) % 2 : 0) : 0, P) });
      ch.sort((a, b2) => a.y - b2.y).forEach(o => o.f());
      // 手配の 敵の 目じるし (赤い !)
      evs.forEach(e => { if (!e.ev.wq || e.gone || !e.pg) return; const ex = Math.round((e.x - DX[e.dir] * (e.moving ? 1 - e.mv : 0)) * TS - camX), ey = Math.round((e.y - DY[e.dir] * (e.moving ? 1 - e.mv : 0)) * TS - camY - 13 - Math.abs(Math.sin(t * 4)) * 2); b.fillStyle = '#5a1a0a'; b.fillRect(ex + 4, ey, 8, 10); b.fillStyle = '#ff4a3a'; b.fillRect(ex + 5, ey + 1, 6, 8); b.fillStyle = '#ffffff'; b.fillRect(ex + 7, ey + 2, 2, 4); b.fillRect(ex + 7, ey + 7, 2, 1); });
      if (dbg.showEv && opts.test) { b.save(); b.lineWidth = 1; evs.forEach(e => { if (e.gone || e.ev.mev) return; const on = !!e.pg; b.strokeStyle = on ? (Math.floor(t * 3) % 2 ? '#ffe14a' : '#ff9a2a') : 'rgba(160,160,160,.7)'; b.strokeRect(Math.round(e.x * TS - camX) + 0.5, Math.round(e.y * TS - camY) + 0.5, TS - 1, TS - 1); }); b.restore(); }
      for (let y = y0; y < y1; y++) for (let x = x0; x < x1; x++) { const u = map.L1[y * map.w + x]; if (u && TILES[u] && TILES[u].over) b.drawImage(tileXY(u, x, y, fr), Math.round(x * TS - camX), Math.round(y * TS - camY), TS, TS); }
      if (st.flying) { b.fillStyle = 'rgba(0,0,0,0.3)'; b.fillRect(Math.round(rpx - camX + 3), Math.round(rpy - camY + 12), 10, 3); drawSprite(b, 'o:air', rpx - camX, rpy - camY - 10 - Math.round(Math.sin(t * 3)), pl.dir, Math.floor(t * 3), P); }
      c.drawImage(buf, 0, 0, W * K, FH * K, sx * S, sy * S, W * S, FH * S);
    }
    c.setTransform(S, 0, 0, S, sx * S, sy * S);
    if (mode === 'map' && map && tgoal && (tpath.length || tgoal.act)) { const gx = tgoal.x * TS - cam[0], gy = tgoal.y * TS - cam[1], k = (Math.sin(t * 8) + 1) / 2; c.strokeStyle = `rgba(255,230,120,${0.5 + k * 0.4})`; c.lineWidth = 1.5; c.strokeRect(gx + 1.5, gy + 1.5, TS - 3, TS - 3); }
    if (mode === 'map' && map) { const nw = performance.now(); mapFx = mapFx.filter(f => nw - f.t0 < 900); for (const f of mapFx) { const g = f.tg, gx = (g.x - DX[g.dir] * (g.moving ? 1 - g.mv : 0)) * TS, gy = (g.y - DY[g.dir] * (g.moving ? 1 - g.mv : 0)) * TS; drawFxImg(c, f.im, (nw - f.t0) / 900, gx - cam[0] + 8, gy - cam[1] + 2, f.sz); } drawFx(c); }
    if (mode === 'battle' && B) drawBattle(c);
    if (mode === 'title') drawTitle(c);
    if (mode === 'gameover') { c.fillStyle = '#000'; c.fillRect(0, 0, W, FH); tx(c, 'GAME OVER', W / 2, H / 2 - 12, '#ff4a4a', 20, 'center'); }
    if (mode === 'end') { c.fillStyle = '#000'; c.fillRect(0, 0, W, FH); const k = Math.min(1, (performance.now() - endT) / 1500); c.globalAlpha = k; const L = wrap(endText, W - 30, 12); L.forEach((l, i) => tx(c, l, W / 2, H / 2 - L.length * 9 + i * 18, '#ffffff', 12, 'center')); c.globalAlpha = 1; }
    if (pic && pic.im) { const im = pic.im, k = Math.min(W / im.width, H / im.height); c.save(); c.globalAlpha = pic.a; c.imageSmoothingEnabled = true; c.drawImage(im, (W - im.width * k) / 2, (H - im.height * k) / 2, im.width * k, im.height * k); c.restore(); }
    if (mode === 'map' && map && st && miniOn()) drawMini(c);
    if (mode === 'map' && map && st && st.navi && !UI.length) drawNavi(c);
    if (autoT && performance.now() - autoT < 1400) tx(c, '💾 オートセーブ', 6, 5, '#ffffff', 8);
    if (qsT && performance.now() - qsT < 1600) { c.font = FONT(9); const bw = mw(qsMsg) + 14; winBox(c, (W - bw) / 2, 22, bw, 16); tx(c, qsMsg, W / 2, 26, '#ffffff', 9, 'center'); }
    if (fast) tx(c, '⏩', 6, H - 14, '#ffe680', 9);
    UI.forEach(u => u.draw && u.draw(c));
    if (mode === 'battle' && B) drawFxB(c);
    if (achPop && performance.now() - achPop.t < 2600) { winBox(c, 30, 4, W - 60, 22); tx(c, '★ じっせき たっせい！ ' + achPop.n, W / 2, 11, '#ffe680', 9, 'center'); }
    if (flashA > 0) { c.fillStyle = `rgba(255,255,255,${flashA})`; c.fillRect(-10, -10, W + 20, FH + 20); }
    if (fadeA > 0) { c.fillStyle = `rgba(0,0,0,${fadeA})`; c.fillRect(-10, -10, W + 20, FH + 20); }
  };
  const update = dt => {
    if (st && mode !== 'title' && mode !== 'gameover') st.pt = (st.pt || 0) + dt;
    t += dt; if (shakeT > 0) shakeT -= dt; if (flashA > 0 && mode !== 'battle') flashA = Math.max(0, flashA - dt * 2); else if (flashA > 0) flashA = Math.max(0, flashA - dt * 2.5);
    if (st && st.items && (gotT += dt) > 0.5) { gotT = 0; markGot(); if (mode === 'map' && !busy) achCheck(); }
    if (mode !== 'map' || !map) return;
    if (pl.moving) { pl.mv += dt * SPD * (dbg.walk2 ? 2 : 1) * (dashing() && mode === 'map' ? 1.8 : 1); if (pl.mv >= 1) { pl.moving = false; pl.mv = 0; if (pl.noArr) { pl.noArr = false; st.x = pl.x; st.y = pl.y; } else arrive(); } }
    if (!pl.moving && !busy && !UI.length && !waiters.length) { const d = ['down', 'left', 'right', 'up'].findIndex(k => held.has(k)); if (d >= 0) { tpath = []; tgoal = null; tryMove(d); }
      else if (tpath.length) { const nd = tpath.shift(), ox = pl.x, oy = pl.y; tryMove(nd); if (!pl.moving && pl.x === ox && pl.y === oy) { tpath = []; if (!busy) tgoal = null; } }
      else if (tgoal) { const g = tgoal; tgoal = null; if (g.act) { const dd = DX.findIndex((dx, i) => pl.x + dx === g.x && pl.y + DY[i] === g.y); if (dd >= 0) { pl.dir = dd; st.dir = dd; } mapKey('a'); } } }
    else if (busy || UI.length) { tpath = []; }
    // 画面の色・タイマー・並列処理
    const tg = TINTS[st.tint] || TINTS.normal; for (let i = 0; i < 4; i++) tintC[i] += (tg[i] - tintC[i]) * Math.min(1, dt * 4);
    if (tintC[3] < 0.01 && tg[3] > 0) for (let i = 0; i < 3; i++) tintC[i] = tg[i];
    if (!busy && mode === 'map' && evs.some(e => e.pg && e.pg.trig === 'auto' && !e.gone && !ranAuto.has(e.ev.id + ':' + e.pi))) autoCheck();
    if (st.timer && !busy) { st.timer.t -= dt; if (st.timer.t <= 0) { const sw = st.timer.sw; st.timer = null; if (sw) { st.sw[sw] = true; refresh(); autoCheck(); } } }
    paraCheck();
    evs.forEach(e => {
      const pg = e.pg;
      if (e.moving) { e.mv += dt * SPDS[((pg && pg.spd) || 3) - 1]; if (e.mv >= 1) { e.moving = false; e.mv = 0; } return; }
      if (!pg || e.gone || busy) return;
      const m = mtOf(pg), fq = FQ[(pg.freq || 3) - 1]; if (!m) return;
      e.wt -= dt; if (e.wt > 0) return;
      const go = d => { const nx = e.x + DX[d], ny = e.y + DY[d]; if (!pg.fix || m === 'route') e.dir = d; if (pl.x === nx && pl.y === ny) { if ((pg.trig === 'evtouch' || (m === 'chase' && pg.trig === 'touch')) && !pl.moving) { if (pl.dir === d) nextPre = 'e'; runEv(e); } return 'pl'; } if (pass(nx, ny, e)) { e.x = nx; e.y = ny; e.moving = true; e.mv = 0; return 'ok'; } return ''; };
      const near = Math.abs(pl.x - e.x) + Math.abs(pl.y - e.y) <= 8;
      if ((m === 'chase' || m === 'flee') && near) {
        e.wt = rnd(0.35, 0.7) * fq; const dx = pl.x - e.x, dy = pl.y - e.y;
        let ds = Math.abs(dx) > Math.abs(dy) ? [dx < 0 ? 1 : 2, dy < 0 ? 3 : 0] : [dy < 0 ? 3 : 0, dx < 0 ? 1 : 2];
        if (m === 'flee') ds = ds.map(d => 3 - d).concat([0, 1, 2, 3]);
        for (const d of ds) { if (m === 'chase') { if ((d === 1 || d === 2) && !dx) continue; if ((d === 0 || d === 3) && !dy) continue; } if (go(d)) return; }
        return;
      }
      if (m === 'route') {
        const S = pg.mroute || []; if (!S.length) return; e.ri = (e.ri || 0) % S.length; const sp = S[e.ri], mv = { D: 0, L: 1, R: 2, U: 3 }, tn = { d: 0, l: 1, r: 2, u: 3 };
        e.wt = 0.12 * fq;
        if (sp === 'W') { e.wt = 0.4 * fq; e.ri++; return; }
        if (sp in tn) { e.dir = tn[sp]; e.ri++; return; }
        if (sp === 'T') { const dx = pl.x - e.x, dy = pl.y - e.y; e.dir = Math.abs(dx) > Math.abs(dy) ? (dx < 0 ? 1 : 2) : (dy < 0 ? 3 : 0); e.ri++; return; }
        const d = sp === 'F' ? e.dir : mv[sp]; if (d == null) { e.ri++; return; }
        if (go(d) === 'ok' || ++e.rt > 20) { e.ri++; e.rt = 0; }
        return;
      }
      if (m !== 'rand' && !pg.walk) return;
      e.wt = rnd(1.2, 3.2) * fq;
      const d = Math.floor(Math.random() * 4), nx = e.x + DX[d], ny = e.y + DY[d];
      if (Math.abs(nx - e.ev.x) > 3 || Math.abs(ny - e.ev.y) > 3) { if (!pg.fix) e.dir = d; return; }
      go(d);
    });
  };
  // コントローラー (Gamepad API の きまった ならび): A=けってい / B・X・Y・スタート=キャンセル・メニュー / 十字キー・左スティック=いどう
  // オート戦闘: AUTO ボタン (A キー) で オン・オフ。オンの あいだは 全員 自動で たたかう
  let autoBat = false;
  const setAuto = f => { autoBat = !!f; AU.se(f ? 'ok' : 'cancel'); if (opts.onAuto) opts.onAuto(autoBat);
    // コマンドを えらんで いる とちゅうなら、その 人から 自動に する
    if (autoBat && B && mode === 'battle' && waiters.length && UI.some(u => u.type === 'choose')) waiters.shift()[0]('b'); };
  const toggleAuto = () => { if (P.noAuto) return; setAuto(!autoBat); };
  const toggleFast = () => { if (P.noFast) return; fast = !fast; AU.se('cursor'); if (opts.onFast) opts.onFast(fast); };
  let padFast = false;
  const padOld = new Set();
  const padPoll = () => {
    if (P && P.noCtrl) return;
    const gs = navigator.getGamepads ? [...navigator.getGamepads()].filter(Boolean) : []; if (!gs.length && !padOld.size) return;
    const now = new Set(), P2 = (g, i) => g.buttons[i] && g.buttons[i].pressed;
    for (const g of gs) { const ax = g.axes || []; if (P2(g, 12) || ax[1] < -0.5) now.add('up'); if (P2(g, 13) || ax[1] > 0.5) now.add('down'); if (P2(g, 14) || ax[0] < -0.5) now.add('left'); if (P2(g, 15) || ax[0] > 0.5) now.add('right'); if (P2(g, 0)) now.add('a'); if (P2(g, 1) || P2(g, 2) || P2(g, 3) || P2(g, 8) || P2(g, 9)) now.add('b'); }
    const pf = gs.some(g => P2(g, 5)); if (pf && !padFast) toggleFast(); padFast = pf;
    for (const k of now) if (!padOld.has(k)) down(k); for (const k of padOld) if (!now.has(k)) up(k); padOld.clear(); now.forEach(k => padOld.add(k));
  };
  let loopErr = 0;
  const loop = now => { if (!alive) return; const dt = Math.min(0.05, (now - last) / 1000 || 0); last = now; try { padPoll(); update(dt); render(); } catch (e) { console.error(e); if (!loopErr++ && opts.test && typeof toast === 'function') toast('⚠ エラー: ' + ((e && e.message) || e)); } raf = requestAnimationFrame(loop); };
  const fit = () => {
    const box = cv.parentElement.getBoundingClientRect(), dpr = Math.min(3, window.devicePixelRatio || 1); let w = box.width, h = w * H0 / W, fh = H0, uh = H0;
    // たて長なら 画面いっぱいに ひろげて、パッドの ぶんだけ まどを 上に よせる
    const ori = (P && P.orient) || '';
    if (ori === 'port' && box.height <= h * 1.08) { fh = uh = Math.round(W * 16 / 9); h = box.height; w = h * W / fh; }   // たて向きの 作品を よこ長の 画面で: たて長の まま まんなかに
    else if (box.height > h * 1.08 && ori !== 'land' && opts.tall !== false) { const sc = w / W; fh = Math.floor(box.height / sc); const pad = document.getElementById('pad'), pr = pad && pad.getBoundingClientRect(), mb = document.getElementById('playMenu'), mr = mb && mb.getBoundingClientRect(); const ba = document.getElementById('bA'), bar = ba && ba.getBoundingClientRect(), ptop = pr && pr.height ? Math.min(pr.top, bar && bar.height ? bar.top - 6 : 1e9) : 0; const pc = pr && pr.height ? Math.max(0, box.bottom - ptop) : mr && mr.height ? Math.max(0, box.bottom - mr.top + 8) : 0; uh = Math.max(H0, Math.min(fh, Math.round(fh - pc / sc))); h = fh * sc; }
    else if (h > box.height) { h = box.height; w = h * W / H0; }
    if (fh !== FH || uh !== H) { FH = fh; H = uh; VH = Math.ceil(FH / TS); buf = mkc(W * K, FH * K); bx = buf.getContext('2d'); bx.imageSmoothingEnabled = false; }
    cv.style.width = w + 'px'; cv.style.height = h + 'px'; cv.width = Math.round(w * dpr); cv.height = Math.round(h * dpr); S = cv.width / W;
  };

  return {
    W, H, FXD, dotFx,
    start: async (proj, el, o = {}) => {
      P = proj; normScope(); goLoad(); opts = o; alive = true; fast = false; autoBat = false; if (o.onAuto) o.onAuto(false); msgLog = []; logU = null; skipK = false; readLoad(); if (o.onAmsg) o.onAmsg(!P.noAmsg && !!GO.amsg); waiters = []; held.clear(); UI = []; B = null; fadeA = 0; flashA = 0; mode = 'title';
      cv = el.querySelector('canvas'); cx = cv.getContext('2d'); FH = H = H0;
      // 前に あそんだ ときの さいごの 画面が、絵を よみこむ あいだ 見えないように まっくろに する
      cx.setTransform(1, 0, 0, 1, 0, 0); cx.fillStyle = '#000'; cx.fillRect(0, 0, cv.width, cv.height); buf = mkc(W * K, FH * K); bx = buf.getContext('2d'); bx.imageSmoothingEnabled = false;
      SC.clear(); EC.clear(); await loadImgs(P); try { await Promise.race([document.fonts.load('10px "DotGothic16"', 'あア'), new Promise(ok => setTimeout(ok, 2500))]); } catch {}
      fit(); addEventListener('resize', fit); addEventListener('keydown', onKey); addEventListener('keyup', onKey);
      tch.clear(); tpath = []; tgoal = null; held.clear(); const gb = cv.parentElement; gb.onpointerdown = onTDown; gb.onpointermove = onTMove; gb.onpointerup = gb.onpointercancel = gb.onlostpointercapture = onTUp;
      last = performance.now(); raf = requestAnimationFrame(loop);
      if (o.resume) { try { st = JSON.parse(o.resume); } catch (e) { st = newGame(); } if (!P.maps.find(m => m.id === st.map)) { st.map = P.start.map; st.x = P.start.x; st.y = P.start.y; } guard((async () => { fadeA = 1; start(st.map, st.x, st.y); await fadeTo(0, 300); })()); }
      else if (o.sim) guard(simTest(o.sim));
      else if (o.battle) guard(battleTest(o.battle));
      else if (o.at) { st = newGame(); st.map = o.at.map; st.x = o.at.x; st.y = o.at.y; guard((async () => { fadeA = 1; start(st.map, st.x, st.y); await fadeTo(0, 300); })()); }
      else guard(title());
    },
    stop: () => { if (opts.test && !opts.battle && st && map && ['map', 'battle'].includes(mode)) { try { const q = { ...st, map: map.id, x: pl.x, y: pl.y, dir: pl.dir }; sessionStorage.setItem('rpgResume:' + P.id, JSON.stringify(q)); } catch (e) { } } alive = false; cancelAnimationFrame(raf); removeEventListener('resize', fit); removeEventListener('keydown', onKey); removeEventListener('keyup', onKey); const w = waiters; waiters = []; w.forEach(([, ng]) => ng(QUIT)); AU.stop(); clearTimeout(rep); },
    down, up, fit, debug,
    fast: () => toggleFast(), isFast: () => fast, auto: () => toggleAuto(), log: () => (logU ? logKey('b') : openLog()), amsg: () => toggleAmsg(), skip: f => { skipK = !!f; }, quick: k => quick(k),
    _bbg: BBG, release: () => releaseAll(),
    _cam: () => [cam[0], cam[1], FH, H], _pl: () => pl, _mode: () => mode, _ui: () => UI.length, _top: () => { const u = UI[UI.length - 1]; return u && { sel: u.sel, n: u.items && u.items.length }; },
    _run: (cmds, ev) => guard((async () => { busy = true; await run(cmds, ev ? evs.find(e => e.ev.name === ev) : null); busy = false; })()), _st: () => st, _evs: () => evs, _stat: m => stat(m), _sp: m => spOf(m), _canUse: (m, s) => canUse(m, s), _skills: m => skillsAll(m).map(s => s.id), _cls: m => clsId(m), _use: id => useItem(id), _calc: calcF, _mode: () => mode, _map: () => map, _pl: () => pl, _evs: () => evs, _B: () => B, _UI: () => UI,
  };
})();
