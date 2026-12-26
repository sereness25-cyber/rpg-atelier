'use strict';
/* RPGアトリエ: サンプルゲーム「ほのおの洞くつ」 */
const sampleProject = () => {
  const P = { id: uid(), name: 'ほのおの洞くつ (サンプル)', updated: Date.now(), title: { name: 'ほのおの洞くつ', sub: '〜 はじめての ぼうけん 〜', bg: 'night', bgm: 'title', img: '' }, party: ['a1'], gold: 60, images: {}, swNames: { 1: '村長の おねがいを きいた', 2: 'ドラゴンを たおした' }, maps: [], ...defaultDB() };
  const mk = (id, name, w, h, fill, bgm, bbg) => { const m = newMap(name, w, h, fill); m.id = id; m.bgm = bgm; m.bbg = bbg; P.maps.push(m); return m; };
  const box = (m, L, x, y, w, h, id) => { for (let j = y; j < y + h; j++) for (let i = x; i < x + w; i++) if (i >= 0 && j >= 0 && i < m.w && j < m.h) m[L][j * m.w + i] = id; };
  const at = (m, L, x, y, id) => box(m, L, x, y, 1, 1, id);
  const border = (m, id, skip = []) => { for (let x = 0; x < m.w; x++) for (const y of [0, m.h - 1]) if (!skip.some(s => s[0] === x && s[1] === y)) at(m, 'L0', x, y, id); for (let y = 0; y < m.h; y++) for (const x of [0, m.w - 1]) if (!skip.some(s => s[0] === x && s[1] === y)) at(m, 'L0', x, y, id); };
  const ev = (m, x, y, name, pages) => m.events.push({ id: uid(), x, y, name, pages });
  const say = (text, name = '') => ({ c: 'msg', name, text });
  const go = (map, x, y, dir) => ({ c: 'move', map, x, y, dir });
  const touch = (o = {}) => pg({ spr: 'none', trig: 'touch', ...o });
  const self = { sw: 0, self: true, item: '' };

  /* ---- 村 ---- */
  const V = mk('mv', 'はじまりの村', 24, 18, 1, 'town', 'field');
  border(V, 7, [[11, 17], [12, 17]]);
  box(V, 'L0', 11, 8, 2, 10, 3); box(V, 'L0', 3, 8, 18, 2, 3);
  box(V, 'L0', 3, 3, 6, 2, 13); box(V, 'L0', 3, 5, 6, 1, 12); at(V, 'L1', 4, 5, 40); at(V, 'L1', 8, 5, 40); box(V, 'L0', 6, 6, 1, 2, 3);
  box(V, 'L0', 15, 3, 6, 2, 14); box(V, 'L0', 15, 5, 6, 1, 12); at(V, 'L1', 16, 5, 40); at(V, 'L1', 19, 5, 40); at(V, 'L1', 17, 5, 40);
  at(V, 'L1', 12, 5, 38); at(V, 'L1', 2, 6, 32); at(V, 'L1', 9, 6, 32); at(V, 'L1', 9, 5, 33);
  box(V, 'L0', 15, 12, 6, 3, 2); box(V, 'L0', 2, 13, 4, 3, 24); box(V, 'L1', 2, 12, 4, 1, 37);
  [[14, 7], [10, 12], [13, 13], [20, 7], [8, 14], [14, 15], [3, 10], [21, 15]].forEach(([x, y]) => at(V, 'L1', x, y, 30));
  [[1, 1], [22, 1], [1, 16], [22, 16]].forEach(([x, y]) => at(V, 'L1', x, y, 39));
  box(V, 'L1', 7, 11, 3, 1, 34);
  ev(V, 6, 5, '宿屋の入口', [pg({ spr: 'o:door', trig: 'touch', cmds: [go('mi', 6, 7, 3)] })]);
  ev(V, 8, 10, 'お店', [pg({ spr: 'pc:cook', cmds: [{ ...say('ぼうけんの じゅんびは できてるかい？', 'しょうにん'), ex: 1 }, { c: 'shop', items: ['i1', 'i2', 'i3', 'i4', 'i6'] }] })]);
  ev(V, 17, 6, '村長', [
    pg({ spr: 'pc:grandpa', cmds: [say('おお、{主人公}。よく きてくれた。', '村長'), { ...say('北の 洞くつに ほのおドラゴンが すみついて、村の みんなが こまっておる。', '村長'), ex: 5 }, say('どうか ドラゴンを たいじして くれんか？', '村長'), { c: 'choice', q: '', opts: ['まかせて！', 'ちょっと まって'], br: [[say('ありがたい！ 宿屋で やすんで、お店で じゅんびを していくのじゃ。', '村長'), { c: 'sw', n: 1, on: true }, { c: 'gold', n: 100 }], [say('そうか…。こころが きまったら また きておくれ。', '村長')]] }] }),
    pg({ cond: { sw: 1, self: false, item: '' }, spr: 'pc:grandpa', cmds: [say('北の 洞くつは 村を 出て、まっすぐ 北じゃ。\n川の はしを わたって いくのじゃぞ。', '村長')] }),
    pg({ cond: { sw: 2, self: false, item: '' }, spr: 'pc:grandpa', cmds: [{ ...say('なんと！ ほのおドラゴンを たおしたのか！', '村長'), ex: 4 }, { c: 'flash' }, say('{主人公}、きみは この村の えいゆうじゃ！ ほんとうに ありがとう！', '村長'), { c: 'end', text: 'こうして 村に へいわが もどった。\n\nほのおの洞くつ\nおしまい\n\nあそんでくれて ありがとう！' }] }),
  ]);
  ev(V, 19, 10, 'ミナ', [
    pg({ spr: 'pc:witch', cmds: [say('北の洞くつから ときどき ほのおが 見えるの…。こわいわ。', 'ミナ')] }),
    pg({ cond: { sw: 1, self: false, item: '' }, spr: 'pc:witch', cmds: [say('ドラゴン たいじに いくの？\nわたしの まほうも きっと やくに たつわ！', 'ミナ'), { c: 'join', a: 'a2', lv: 0 }, { c: 'self', on: true }] }),
    pg({ cond: self, spr: 'none', cmds: [] }),
  ]);
  ev(V, 14, 11, '男の子', [pg({ spr: 'pc:villageboy', walk: true, cmds: [say('Bボタンで メニューが ひらけるよ！\nどうぐや そうびは そこから つかうんだ。', '男の子')] })]);
  ev(V, 4, 10, 'おばあさん', [pg({ spr: 'pc:grandma', walk: true, cmds: [say('やくそうは HPを かいふく してくれるよ。\nいくつか もって おいき。', 'おばあさん')] })]);
  ev(V, 18, 13, '女の子', [pg({ spr: 'pc:florist', walk: true, cmds: [{ ...say('お花、きれいでしょ？', '女の子'), ex: 1 }] })]);
  ev(V, 10, 15, 'へいし', [pg({ spr: 'pc:squire', dir: 2, fix: true, cmds: [{ ...say('村の そとには まものが でるぞ。\nあぶなく なったら 宿屋で やすむんだ。', 'へいし'), ex: 7 }] })]);
  ev(V, 14, 16, '看板', [pg({ spr: 'o:sign', cmds: [say('↓ みなみ: そと (草原)\n↑ きた: 村長の いえ')] })]);
  ev(V, 21, 2, '宝箱', [pg({ spr: 'o:chest', cmds: [{ c: 'se', s: 'chest' }, { c: 'item', id: 'i1', n: 3 }, { c: 'self', on: true }] }), pg({ cond: self, spr: 'o:chest_open', cmds: [say('からっぽだ。')] })]);
  ev(V, 11, 17, '村の出口', [touch({ cmds: [go('mf', 15, 21, 3)] })]);
  ev(V, 12, 17, '村の出口', [touch({ cmds: [go('mf', 15, 21, 3)] })]);

  /* ---- 宿屋 ---- */
  const I = mk('mi', '宿屋', 12, 9, 10, 'town', 'field');
  box(I, 'L0', 0, 0, 12, 2, 12); border(I, 12, [[6, 8]]); box(I, 'L0', 6, 3, 1, 5, 19); at(I, 'L1', 3, 1, 40); at(I, 'L1', 8, 1, 40);
  box(I, 'L1', 4, 4, 2, 1, 34); box(I, 'L1', 7, 4, 2, 1, 34); at(I, 'L1', 9, 2, 36); at(I, 'L1', 10, 2, 36); at(I, 'L1', 9, 5, 36); at(I, 'L1', 10, 5, 36); at(I, 'L1', 1, 2, 35); at(I, 'L1', 2, 2, 35); at(I, 'L1', 1, 7, 33); at(I, 'L1', 10, 7, 32);
  ev(I, 6, 3, '宿屋', [pg({ spr: 'pc:waitress', cmds: [{ c: 'inn', price: 8 }, { c: 'save' }] })]);
  ev(I, 2, 5, 'たびびと', [pg({ spr: 'pc:traveler', walk: true, cmds: [say('洞くつの まものは 草原より つよいぜ。\nレベルを あげて いきな。', 'たびびと')] })]);
  ev(I, 6, 8, '出口', [touch({ cmds: [go('mv', 6, 6, 0)] })]);

  /* ---- 草原 ---- */
  const F = mk('mf', 'みどりの草原', 32, 24, 1, 'field', 'field'); F.enc = { rate: 2, list: ['e1', 'e1', 'e2', 'e3'] };
  border(F, 7); box(F, 'L0', 1, 1, 30, 3, 8); at(F, 'L0', 15, 3, 17);
  box(F, 'L0', 1, 12, 30, 2, 5); box(F, 'L0', 15, 12, 1, 2, 15); box(F, 'L0', 15, 4, 1, 8, 3); box(F, 'L0', 15, 14, 1, 8, 3);
  box(F, 'L0', 4, 6, 6, 4, 5); box(F, 'L0', 5, 7, 4, 2, 6);
  box(F, 'L0', 20, 5, 7, 4, 7); box(F, 'L0', 3, 16, 5, 4, 7); box(F, 'L0', 22, 16, 6, 4, 7); box(F, 'L0', 9, 17, 4, 3, 2);
  [[12, 6], [13, 9], [18, 15], [19, 18], [11, 15], [25, 11], [6, 11], [27, 14], [17, 7], [10, 20]].forEach(([x, y]) => at(F, 'L1', x, y, 31));
  [[19, 10], [11, 5], [24, 21], [6, 21]].forEach(([x, y]) => at(F, 'L1', x, y, 42));
  ev(F, 15, 3, '洞くつの入口', [touch({ cmds: [go('mc', 11, 15, 3)] })]);
  ev(F, 15, 22, '村へ', [touch({ cmds: [go('mv', 11, 16, 3)] })]);
  ev(F, 16, 20, '看板', [pg({ spr: 'o:sign', cmds: [say('↑ きた: ほのおの洞くつ\n↓ みなみ: はじまりの村')] })]);
  ev(F, 28, 5, '宝箱', [pg({ spr: 'o:chest', cmds: [{ c: 'se', s: 'chest' }, { c: 'item', id: 'i3', n: 1 }, { c: 'self', on: true }] }), pg({ cond: self, spr: 'o:chest_open', cmds: [say('からっぽだ。')] })]);
  ev(F, 16, 5, 'ガルド', [
    pg({ spr: 'pc:rogue', dir: 1, cmds: [say('おれは きしの ガルド。\nドラゴンを たおしに きたが、ひとりでは きびしい…。', 'ガルド'), { c: 'choice', q: 'いっしょに いくか？', opts: ['いこう！', 'またこんど'], br: [[say('よし、たのんだぞ！', 'ガルド'), { c: 'join', a: 'a3', lv: 2 }, { c: 'self', on: true }], [say('そうか。きが かわったら こえを かけてくれ。', 'ガルド')]] }] }),
    pg({ cond: self, spr: 'none', cmds: [] }),
  ]);
  ev(F, 24, 13, 'つり人', [pg({ spr: 'pc:farmboy', dir: 0, cmds: [say('この川は さかなが よく つれるんだ。\n…まものも よく でるけどね。', 'つり人')] })]);

  /* ---- 洞くつ ---- */
  const C = mk('mc', 'ほのおの洞くつ', 22, 18, 18, 'dungeon', 'cave'); C.enc = { rate: 2, list: ['e2', 'e4', 'e3', 'e5'] };
  box(C, 'L0', 10, 12, 3, 5, 17); box(C, 'L0', 2, 9, 7, 5, 17); box(C, 'L0', 8, 11, 3, 2, 17); box(C, 'L0', 14, 9, 6, 5, 17); box(C, 'L0', 12, 11, 3, 2, 17); box(C, 'L0', 10, 7, 3, 5, 17); box(C, 'L0', 6, 2, 11, 5, 17);
  [[6, 2], [16, 2], [6, 6], [16, 6], [7, 2], [15, 2]].forEach(([x, y]) => at(C, 'L0', x, y, 22)); box(C, 'L0', 3, 12, 2, 1, 21);
  [[9, 1], [13, 1], [5, 3], [17, 3]].forEach(([x, y]) => at(C, 'L1', x, y, 41)); at(C, 'L1', 2, 9, 33); at(C, 'L1', 19, 13, 32);
  ev(C, 11, 16, '出口', [touch({ cmds: [go('mf', 15, 4, 0)] })]);
  ev(C, 3, 10, '宝箱', [pg({ spr: 'o:chest', cmds: [{ c: 'se', s: 'chest' }, { c: 'item', id: 'i5', n: 1 }, { c: 'self', on: true }] }), pg({ cond: self, spr: 'o:chest_open', cmds: [say('からっぽだ。')] })]);
  ev(C, 19, 10, '宝箱', [pg({ spr: 'o:chest', cmds: [{ c: 'se', s: 'chest' }, { c: 'item', id: 'i7', n: 1 }, { c: 'self', on: true }] }), pg({ cond: self, spr: 'o:chest_open', cmds: [say('からっぽだ。')] })]);
  ev(C, 17, 11, 'ゴーレム', [pg({ spr: 'o:rock', trig: 'talk', cmds: [say('いわが うごきだした！'), { c: 'battle', en: ['e5'] }, { c: 'self', on: true }] }), pg({ cond: self, spr: 'none', cmds: [] })]);
  ev(C, 12, 8, 'ふしぎな光', [pg({ spr: 'o:crystal', cmds: [say('ふしぎな 光が からだを つつみこむ…'), { c: 'heal' }, { c: 'save' }] })]);
  ev(C, 11, 3, 'ほのおドラゴン', [
    pg({ spr: 'o:warp', cmds: [{ c: 'shake' }, say('グオオオオオ…！！'), say('ここまで くるとは…\nまとめて やきつくして くれるわ！', 'ほのおドラゴン'), { c: 'battle', en: ['e6'], boss: true }, { c: 'sw', n: 2, on: true }, say('ほのおドラゴンを たおした！\n村に もどって 村長に ほうこくしよう！'), { c: 'bgm', s: 'dungeon' }] }),
    pg({ cond: { sw: 2, self: false, item: '' }, spr: 'none', cmds: [] }),
  ]);

  P.start = { map: 'mv', x: 12, y: 10 };
  return P;
};

/* ---- 10人の 仲間で はじめる: サンプルゲームの 仲間を 10人に いれかえる (4人で 出発、のこりの 6人は 村で なかまに なる) ---- */
const tenProject = () => {
  const P = sampleProject(); P.name = 'ほのおの洞くつ (サンプル)'; P.title.sub = '〜 20人の なかま 〜'; P.bview = 'side';
  const W = (id, name, val, price, fx, desc) => ({ id, name, kind: 'weapon', val, price, fx, desc });
  P.items.push(W('iw1', '日本刀', 8, 0, 'x:slash2', 'こうげき+8 蓮の 刀'), W('iw2', 'ひかりの ロッド', 3, 0, 'x:light2', 'こうげき+3 美月の つえ'), W('iw3', '二丁拳銃', 10, 0, 'x:gunmach', 'こうげき+10 隼人の 銃 (れんしゃ)'),
    W('iw4', '巨大ハンマー', 12, 0, 'x:hit3', 'こうげき+12 ひまりの ハンマー'), W('iw5', '双剣', 9, 0, 'x:slash1', 'こうげき+9 零の 2本の 剣'), W('iw6', '魔導書', 4, 0, 'x:gate1', 'こうげき+4 琴音の 本'),
    W('iw7', '鞭', 8, 0, 'x:hit4', 'こうげき+8 椿の むち'), W('iw8', '爆弾', 10, 0, 'x:blast1', 'こうげき+10 そらの ばくだん'), W('iw9', 'ナックル', 9, 0, 'x:hit1', 'こうげき+9 大和の こぶし'), W('iw10', '大鎌', 12, 0, 'x:slash3', 'こうげき+12 ルナの かま'));
  P.items.push(W('iw11', 'ナックル', 9, 0, 'x:hit2', 'こうげき+9 莉央の ナックル'), W('iw12', '魔法の 本', 4, 0, 'x:water1', 'こうげき+4 ゆいの 本'), W('iw13', '投げナイフ', 9, 0, 'x:shuriken2', 'こうげき+9 アリサの ナイフ'),
    W('iw14', 'コーヒーカップ', 3, 0, 'x:hit1', 'こうげき+3 雫の カップ'), W('iw15', 'ハンドガン', 11, 0, 'x:gunhand', 'こうげき+11 玲奈の 銃'), W('iw16', 'カクテルシェイカー', 6, 0, 'x:ice1', 'こうげき+6 湊の シェイカー'),
    W('iw17', '妖精の 魔力', 3, 0, 'x:light1', 'こうげき+3 ノエルの 魔力'), W('iw18', '血の 魔法', 8, 0, 'x:void3', 'こうげき+8 ルヴィアの 魔法'), W('iw19', '短剣', 10, 0, 'x:slash4', 'こうげき+10 クロウの 短剣'), W('iw20', '神聖魔法', 6, 0, 'x:light3', 'こうげき+6 セラフィーナの 魔法'));
  P.skills.push({ id: 'sl5', name: '疾風連撃', mp: 4, kind: 'atk', power: 9, hits: 3, phys: true, fx: 'x:wind2', desc: 'てき1体に かぜの 3れんげき' },
    { id: 'sl6', name: '癒やしの祈り', mp: 4, kind: 'heal', power: 45, fx: 'x:water2', desc: '仲間1人の HPを 大きく かいふく' },
    { id: 'sl7', name: 'ゴールデンフラッシュ', mp: 5, kind: 'atk', power: 26, fx: 'x:bolt3', desc: 'てき1体に いなずまの 一げき' },
    { id: 'sl8', name: '安らぎのカフェタイム', mp: 7, kind: 'healall', power: 30, fx: 'x:heal3', desc: '仲間全員の HPを かいふく' },
    { id: 'sl9', name: '精密射撃', mp: 4, kind: 'atk', power: 24, phys: true, fx: 'x:gunhand', desc: 'てき1体を ねらいうつ' },
    { id: 'sl10', name: 'ミッドナイトカクテル', mp: 6, kind: 'buffall', power: 0, bst: 'atk', bn: 1, bt: 4, fx: 'x:up2', desc: '仲間全員の こうげきを あげる' },
    { id: 'sl11', name: '妖精の祝福', mp: 8, kind: 'revive', power: 50, fx: 'x:light4', desc: 'たおれた 仲間を いきかえらせる' },
    { id: 'sl12', name: 'ブラッドムーン', mp: 5, kind: 'atk', power: 20, drain: 50, fx: 'x:void4', desc: 'てき1体を やみで こうげきし HPを すいとる' },
    { id: 'sl13', name: '影分身', mp: 4, kind: 'atk', power: 8, hits: 4, phys: true, fx: 'x:slash4', desc: 'てき1体に 分身で 4れんげき' },
    { id: 'sl14', name: '時の審判', mp: 12, kind: 'all', power: 28, fx: 'x:gate3', desc: 'てき全体に 光と やみの さばき' });
  P.skills.push({ id: 'sl1', name: 'ホーリー', mp: 3, kind: 'atk', power: 18, fx: 'x:light2', desc: 'てき1体に ひかりの こうげき' },
    { id: 'sl2', name: 'ホーリーレイン', mp: 8, kind: 'all', power: 18, fx: 'x:light4', desc: 'てき全体に ひかりの あめ' },
    { id: 'sl3', name: 'だいばくはつ', mp: 6, kind: 'all', power: 16, fx: 'x:blast4', desc: 'てき全体を ばくはつで ふきとばす' },
    { id: 'sl4', name: 'デスサイズ', mp: 5, kind: 'atk', power: 22, fx: 'x:void1', desc: 'てき1体を やみの かまで きりさく' });
  const sk = (...a) => a.map(([s, lv]) => ({ s, lv }));
  const A = (id, k, name, spr, wpn, hp, mp, atk, def, spd, skills, g) => ({ id, name, face: 'pc:' + k, spr: 'pc:' + spr, wpn, lv: 1, hp, mp, atk, def, spd, skills, ...(g ? { g } : {}) });
  P.actors = [
    A('a1', 'ren', '神崎 蓮', 'ren', 'iw1', 34, 6, 13, 8, 10, sk(['s3', 1], ['s10', 4])),
    A('a2', 'mizuki', '白石 美月', 'mizuki', 'iw2', 22, 20, 6, 5, 8, sk(['sl1', 1], ['s2', 1], ['s8', 3], ['sl2', 6], ['s11', 8])),
    A('a3', 'hayato', '桐生 隼人', 'hayato', 'iw3', 30, 4, 12, 7, 11, sk(['s13', 4])),
    A('a4', 'himari', '一ノ瀬 ひまり', 'himari', 'iw4', 40, 0, 15, 10, 5, sk(['s13', 2])),
    A('a5', 'rei', '黒瀬 零', 'rei', 'iw5', 30, 6, 12, 7, 13, sk(['s3', 1], ['s12', 4])),
    A('a6', 'kotone', '結城 琴音', 'kotone', 'iw6', 24, 18, 7, 6, 7, sk(['s1', 1], ['s9', 3], ['s12', 4], ['s4', 7])),
    A('a7', 'tsubaki', '如月 椿', 'tsubaki', 'iw7', 28, 10, 11, 6, 12, sk(['s7', 1], ['s6', 3])),
    A('a8', 'sora', '天宮 そら', 'sora', 'iw8', 26, 8, 12, 5, 9, sk(['sl3', 3])),
    A('a9', 'yamato', '風間 大和', 'yamato', 'iw9', 44, 0, 15, 11, 6, sk(['s10', 1], ['s3', 3])),
    A('a10', 'luna', '月城 ルナ', 'luna', 'iw10', 30, 12, 14, 7, 9, sk(['s6', 1], ['sl4', 4])),
    A('a11', 'ponyschool', '桜庭 莉央', 'ponyschool', 'iw11', 30, 8, 12, 6, 14, sk(['sl5', 1])),
    A('a12', 'bobreader', '小鳥遊 ゆい', 'bobreader', 'iw12', 22, 22, 5, 5, 8, sk(['s2', 1], ['sl6', 3], ['s8', 4], ['s11', 6])),
    A('a13', 'gyaru', '七瀬 アリサ', 'gyaru', 'iw13', 28, 10, 13, 5, 12, sk(['sl7', 1])),
    A('a14', 'cafegirl', '藤宮 雫', 'cafegirl', 'iw14', 28, 20, 5, 7, 6, sk(['s2', 1], ['sl8', 3])),
    A('a15', 'detective', '橘 玲奈', 'detective', 'iw15', 30, 6, 12, 7, 10, sk(['sl9', 1], ['s13', 3])),
    A('a16', 'bartender', '朝比奈 湊', 'bartender', 'iw16', 28, 16, 8, 7, 9, sk(['s9', 1], ['sl10', 2], ['s12', 4])),
    A('a17', 'fairy', 'ノエル', 'fairy', 'iw17', 20, 24, 4, 4, 11, sk(['s2', 1], ['sl11', 3], ['sl1', 5])),
    A('a18', 'rosewitch', 'ルヴィア', 'rosewitch', 'iw18', 30, 18, 11, 6, 9, sk(['sl12', 1], ['s6', 3])),
    A('a19', 'maskman', 'クロウ', 'maskman', 'iw19', 30, 8, 14, 6, 15, sk(['sl13', 2], ['s7', 3])),
    A('a20', 'darkangel', 'セラフィーナ', 'darkangel', 'iw20', 26, 28, 9, 6, 9, sk(['sl1', 1], ['s4', 3], ['sl14', 6])),
  ];
  // 魔力・魔力防御 (レベル1): まほう・回復の 人は 高く、前で たたかう 人は ひくめ
  const MM = { a1: [7, 7], a2: [15, 11], a3: [6, 6], a4: [4, 6], a5: [9, 7], a6: [15, 10], a7: [9, 8], a8: [8, 6], a9: [4, 5], a10: [13, 9], a11: [5, 6], a12: [16, 11], a13: [12, 7], a14: [13, 10], a15: [7, 7], a16: [12, 9], a17: [17, 12], a18: [15, 9], a19: [8, 6], a20: [18, 12] };
  P.actors.forEach(a => { const v = MM[a.id]; if (v) { a.mat = v[0]; a.mdf = v[1]; } });
  P.party = ['a1', 'a2', 'a3', 'a4'];
  // もとの 仲間に なる イベント (ミナ・ガルド) は けして、のこりの 16人を 村に おく
  for (const m of P.maps) m.events = m.events.filter(e => !e.pages.some(p => (p.cmds || []).some(c => c.c === 'join' || (c.br || []).some(b => (b || []).some(x => x.c === 'join')))));
  const V = P.maps.find(m => m.id === 'mv');
  const L = [['a5', 19, 10, 'ひとりで いるほうが 楽だ。…だが、おまえたちとなら 悪くない。'], ['a6', 16, 10, 'ドラゴンの 弱点、本で しらべておいたわ。つれていって！'], ['a7', 6, 10, 'あら、かわいい ぼうけんしゃさんたち。わたしも まぜて くれる？'],
    ['a8', 13, 10, 'ばくだんなら まかせて！ ドカーンと いっちゃうよ！'], ['a9', 9, 13, 'ははは！ 力しごとなら おれに まかせろ！'], ['a10', 17, 16, '……あなたたちの 運命、すこし 見てみたい。'],
    ['a11', 3, 7, 'ねえねえ、冒険 いくの？ わたしも いっしょに 行きたい！'], ['a12', 7, 8, 'あ、あの… わたしでも 役に たてるなら…'], ['a13', 12, 8, 'なにそれ 楽しそう！ アリサも まぜてよ♪'],
    ['a14', 20, 8, 'あらあら、つかれてない？ コーヒー いれてあげるね'], ['a15', 2, 14, 'この あたりで 魔物の 事件が ふえている。協力しよう'], ['a16', 16, 8, '話は きかせてもらったよ。ぼくも 力に なろう'],
    ['a17', 5, 15, 'わあ、人間だ！ ねえ、どこ行くの？ ついてっていい？'], ['a18', 13, 14, 'ふふ… 退屈して いたの。あなたたちに つきあって あげる'], ['a19', 21, 11, '……ドラゴンか。おれの 獲物でも ある'],
    ['a20', 21, 15, '人の子よ… あなたたちの 行く末を 見とどけましょう']];
  for (const [aid, x, y, line] of L) {
    const a = P.actors.find(z => z.id === aid);
    V.events.push({ id: uid(), x, y, name: a.name, pages: [
      pg({ spr: a.spr, cmds: [{ c: 'msg', name: a.name, face: a.face, text: line }, { c: 'choice', q: 'なかまに する？', opts: ['する', 'しない'], br: [[{ c: 'join', a: aid, lv: 0 }, { c: 'self', on: true }], [{ c: 'msg', name: a.name, face: a.face, text: 'そう…。きが かわったら また きて。' }]] }] }),
      pg({ cond: { sw: 0, self: true, item: '' }, spr: 'none', cmds: [] })] });
  }
  return P;
};
