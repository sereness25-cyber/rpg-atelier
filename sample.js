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
