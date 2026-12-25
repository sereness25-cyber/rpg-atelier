'use strict';
/* RPGアトリエ: Unity用に書き出す (zip)
   中身: <id>/game.json, tiles.png, sprites/*.png, pc/*.png, enemies/*.png, images/*.png */
const UnityExport = (() => {
  // --- 小さな zip 作り (圧縮なし) ---
  const CRC = (() => { const t = new Uint32Array(256); for (let n = 0; n < 256; n++) { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; t[n] = c >>> 0; } return t; })();
  const crc32 = u => { let c = 0xffffffff; for (let i = 0; i < u.length; i++) c = CRC[(c ^ u[i]) & 255] ^ (c >>> 8); return (c ^ 0xffffffff) >>> 0; };
  const zip = files => {
    const enc = new TextEncoder(), parts = [], cen = []; let off = 0;
    for (const f of files) {
      const name = enc.encode(f.name), data = f.data, crc = crc32(data);
      const h = new DataView(new ArrayBuffer(30)); h.setUint32(0, 0x04034b50, true); h.setUint16(4, 20, true); h.setUint16(6, 0x0800, true); h.setUint16(8, 0, true); h.setUint32(14, crc, true); h.setUint32(18, data.length, true); h.setUint32(22, data.length, true); h.setUint16(26, name.length, true);
      parts.push(new Uint8Array(h.buffer), name, data);
      const c = new DataView(new ArrayBuffer(46)); c.setUint32(0, 0x02014b50, true); c.setUint16(4, 20, true); c.setUint16(6, 20, true); c.setUint16(8, 0x0800, true); c.setUint32(16, crc, true); c.setUint32(20, data.length, true); c.setUint32(24, data.length, true); c.setUint16(28, name.length, true); c.setUint32(42, off, true);
      cen.push(new Uint8Array(c.buffer), name); off += 30 + name.length + data.length;
    }
    const cl = cen.reduce((a, b) => a + b.length, 0), e = new DataView(new ArrayBuffer(22)); e.setUint32(0, 0x06054b50, true); e.setUint16(8, files.length, true); e.setUint16(10, files.length, true); e.setUint32(12, cl, true); e.setUint32(16, off, true);
    return new Blob([...parts, ...cen, new Uint8Array(e.buffer)], { type: 'application/zip' });
  };
  const png = c => new Promise(ok => c.toBlob(b => b.arrayBuffer().then(a => ok(new Uint8Array(a))), 'image/png'));
  const urlBytes = async u => new Uint8Array(await (await fetch(u)).arrayBuffer());
  const safe = s => String(s).replace(/[^a-zA-Z0-9_-]/g, '_');

  const build = async p => {
    await loadImgs(p);
    const dir = 'rpg_' + safe(p.id) + '/', files = [], add = (n, d) => files.push({ name: dir + n, data: d });
    const q = clone(p); delete q.pcData; delete q.iconData; q.images = {};
    // タイル: 1行 = 1タイル、4コマ
    const ids = TILE_IDS, at = mkc(TS * 4, TS * ids.length), ax = at.getContext('2d');
    q._tiles = ids.map((id, r) => { const t = TILES[id]; for (let f = 0; f < 4; f++) ax.drawImage(tileCv(id, f), f * TS, r * TS, TS, TS); return { id, row: r, p: t.p ? 1 : 0, over: t.over ? 1 : 0, quad: t.quad ? 1 : 0, anim: t.anim || 0, n: t.n }; });
    q._tgrp = TGRP; // 大きな もの (木・建物) を まとめて おく ための ならび
    add('tiles.png', await png(at));
    // ドットのキャラ・もの (32x64: 2コマ x 4方向)
    const sp = new Set([...Object.keys(CHARS).map(k => 'c:' + k), ...Object.keys(OBJS).map(k => 'o:' + k), ...((JSON.stringify(p).match(/img:[a-z0-9_]+/gi)) || [])]);
    for (const id of sp) { const s = spriteSheet(id, p); if (s) add('sprites/' + id.replace(':', '_') + '.png', await png(s)); }
    // イラストのキャラ
    for (const n of iconsUsed(p)) { try { add('icons/' + n + '.png', (p.iconData && p.iconData[n]) ? await urlBytes(p.iconData[n]) : await urlBytes('icons/' + n + '.png')); } catch {} }
    for (const n of bgUsed(p)) { try { add('pc/' + n + '.png', (p.pcData && p.pcData[n]) ? await urlBytes(p.pcData[n]) : await urlBytes(pcSrc(n, p))); } catch {} }
    for (const n of pcUsed(p).flatMap(pcFiles)) { try { add('pc/' + n + '.png', (p.pcData && p.pcData[n]) ? await urlBytes(p.pcData[n]) : await urlBytes(pcSrc(n, p))); } catch {} }
    // 敵
    for (const e of p.enemies) add('enemies/' + safe(e.id) + '.png', await png((() => { const im = enemyCv(e, p); if (im instanceof HTMLCanvasElement) return im; const c = mkc(im.width, im.height); c.getContext('2d').drawImage(im, 0, 0); return c; })()));
    // じぶんの絵 (顔・ピクチャ・タイトル)
    for (const [k, u] of Object.entries(p.images || {})) { try { add('images/' + safe(k) + '.png', await urlBytes(u)); q.images[k] = safe(k); } catch {} }
    q._export = { app: 'RPGアトリエ', v: 1, at: new Date().toISOString() };
    files.unshift({ name: dir + 'game.json', data: new TextEncoder().encode(JSON.stringify(q)) });
    return zip(files);
  };
  return {
    build, zip,
    async run(p) {
      toast('じゅんびちゅう…');
      try { const b = await build(p); shareOrDownload(`${p.title.name || p.name}_unity.zip`, b); }
      catch (e) { console.error(e); toast('書き出しに しっぱいしました'); }
    },
  };
})();
