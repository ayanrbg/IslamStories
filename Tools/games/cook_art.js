// Builds the «Баурсаки» level art (Resources/Play/cook/art) from the stand-in sheet Design/Games/cook/art_v2
// (the user brings final sprites from Google Flow later — re-run this after replacing files there).
//   node Tools/games/cook_art.js
// Derived pictures: the bowl with flour / with dough (the ball sits inside, the bowl's front wall over it),
// the dough's looks on one shared canvas (so a cross-fade between them never stretches), the sheet with cut
// grooves, baursaks dusted with sugar.
const s = require('../art/node_modules/sharp');
const fs = require('fs');
const A = 'Design/Games/cook/art_v2/', O = 'Assets/Resources/Play/cook/art/', P = 'Design/StyleGuide/approved/people/';
fs.mkdirSync(O, { recursive: true });

const raw = async f => s(f).ensureAlpha().raw().toBuffer({ resolveWithObject: true });
const save = (data, w, h, f) => s(data, { raw: { width: w, height: h, channels: 4 } }).png().toFile(O + f);

(async () => {
  // plain copies
  const copy = { bowl: 'bowl', flour: 'flour', milk: 'milk', piece_raw: 'piece_raw', piece_raw2: 'piece_raw2',
    kazan: 'kazan', fire: 'fire', platter: 'platter', baursak: 'baursak', baursak2: 'baursak2',
    rolling_pin: 'rolling_pin', knife: 'knife', sieve_nb3: 'sieve', hand: 'hand' };
  for (const [from, to] of Object.entries(copy)) await s(A + from + '.png').png().toFile(O + to + '.png');
  await s(A + 'kitchen_wall.png').png().toFile(O + 'kitchen.png');
  for (const p of ['grandma', 'grandpa']) await s(P + p + '.png').png().toFile(O + p + '.png');

  // dough looks on one 1000×1000 canvas, centred: the ball is small, the sheet fills it
  const C = 1000;
  const onCanvas = async (f, maxW, maxH) => { // the ball is drawn as big as the sheet: the level starts it small (scale)
    const b = await s(f).resize({ width: maxW, height: maxH, fit: 'inside' }).toBuffer();
    const m = await s(b).metadata();
    return s({ create: { width: C, height: C, channels: 4, background: { r: 0, g: 0, b: 0, alpha: 0 } } })
      .composite([{ input: b, left: Math.round((C - m.width) / 2), top: Math.round((C - m.height) / 2) }]).png().toBuffer();
  };
  await s(await onCanvas(A + 'dough_lumpy.png', 900, 900)).toFile(O + 'dough_lumpy.png');
  await s(await onCanvas(A + 'dough_smooth.png', 880, 880)).toFile(O + 'dough_smooth.png');
  const sheet = await onCanvas(A + 'dough_sheet.png', 900, 900);
  await s(sheet).toFile(O + 'dough_sheet.png');
  // cut grooves: a darker line with a light lip, only where the sheet is
  const groove = (v, h) => Buffer.from(`<svg xmlns="http://www.w3.org/2000/svg" width="${C}" height="${C}">` +
    (v ? `<line x1="500" y1="0" x2="500" y2="1000" stroke="#C9A36A" stroke-width="22"/><line x1="500" y1="0" x2="500" y2="1000" stroke="#8E6A3E" stroke-width="9"/>` : '') +
    (h ? `<line x1="0" y1="500" x2="1000" y2="500" stroke="#C9A36A" stroke-width="22"/><line x1="0" y1="500" x2="1000" y2="500" stroke="#8E6A3E" stroke-width="9"/>` : '') + `</svg>`);
  const sheetRaw = await s(sheet).raw().toBuffer();
  for (const [name, v, h] of [['dough_cut1', true, false], ['dough_cut2', true, true]]) {
    const lines = await s(groove(v, h)).resize(C, C).ensureAlpha().raw().toBuffer();
    const out = Buffer.from(sheetRaw);
    for (let i = 0; i < C * C; i++) {
      const a = lines[i * 4 + 3] / 255, sa = sheetRaw[i * 4 + 3];
      if (a <= 0 || sa < 250) continue;
      // keep the dark outline of the sheet on top
      const lum = sheetRaw[i * 4] + sheetRaw[i * 4 + 1] + sheetRaw[i * 4 + 2];
      if (lum < 260) continue;
      for (let c = 0; c < 3; c++) out[i * 4 + c] = Math.round(sheetRaw[i * 4 + c] * (1 - a) + lines[i * 4 + c] * a);
    }
    await save(out, C, C, name + '.png');
  }

  // the bowl with something in it: the ball sits in the opening, the bowl's front wall is drawn over it
  const bowl = await raw(A + 'bowl.png');
  const BW = bowl.info.width, BH = bowl.info.height;
  const ecx = 320, ecy = 100, erx = 310, ery = 92; // the opening ellipse, measured on art_v2/bowl.png
  const front = Buffer.alloc(BW * BH * 4);
  for (let y = 0; y < BH; y++) for (let x = 0; x < BW; x++) {
    const dx = (x - ecx) / erx;
    const arc = Math.abs(dx) < 1 ? ecy + ery * Math.sqrt(1 - dx * dx) - 7 : ecy;
    if (y < arc) continue;
    const i = (y * BW + x) * 4;
    bowl.data.copy(front, i, i, i + 4);
  }
  const frontPng = await s(front, { raw: { width: BW, height: BH, channels: 4 } }).png().toBuffer();
  const pad = 130; // room above the bowl for the heap (the dough ball pokes out ~110)
  const inBowl = async (fill, name, w, hgt, sink) => {
    const b = await s(fill).trim().resize({ width: w, height: hgt, fit: 'fill' }).toBuffer();
    const m = await s(b).metadata();
    await s({ create: { width: BW, height: BH + pad, channels: 4, background: { r: 0, g: 0, b: 0, alpha: 0 } } })
      .composite([
        { input: await s(A + 'bowl.png').png().toBuffer(), left: 0, top: pad },
        { input: b, left: Math.round(ecx - m.width / 2), top: Math.round(pad + ecy + sink - m.height) },
        { input: frontPng, left: 0, top: pad },
      ]).png().toFile(O + name + '.png');
  };
  // the empty bowl on the same canvas as the full ones (a cross-fade between looks must never stretch)
  await s({ create: { width: BW, height: BH + pad, channels: 4, background: { r: 0, g: 0, b: 0, alpha: 0 } } })
    .composite([{ input: await s(A + 'bowl.png').png().toBuffer(), left: 0, top: pad }]).png().toFile(O + 'bowl.png');
  // flour: the smooth ball turned white — a soft heap
  const smooth = await raw(A + 'dough_smooth.png');
  const white = Buffer.from(smooth.data);
  for (let i = 0; i < white.length; i += 4) {
    const l = (white[i] + white[i + 1] + white[i + 2]) / 3;
    if (l > 120) { const k = Math.min(255, 175 + l * 0.33); white[i] = k; white[i + 1] = k; white[i + 2] = Math.min(255, k + 2); }
  }
  const flourBall = await s(white, { raw: { width: smooth.info.width, height: smooth.info.height, channels: 4 } }).png().toBuffer();
  await inBowl(flourBall, 'bowl_flour', 470, 230, 150); // a low heap
  await inBowl(A + 'dough_lumpy.png', 'bowl_dough', 480, 400, 190);

  // baursaks dusted with sugar: white flecks inside the outline
  for (const n of ['baursak', 'baursak2']) {
    const b = await raw(A + n + '.png');
    const W = b.info.width, H = b.info.height, d = Buffer.from(b.data);
    let seed = n.length * 977;
    const rnd = () => (seed = (seed * 9301 + 49297) % 233280) / 233280;
    const inside = (x, y) => { const i = (y * W + x) * 4; return d[i + 3] > 250 && d[i] + d[i + 1] + d[i + 2] > 380; };
    for (let k = 0; k < 170; k++) {
      const x = Math.floor(rnd() * W), y = Math.floor(rnd() * H * 0.8);
      if (!inside(x, y)) continue;
      const r = 2.5 + rnd() * 4;
      for (let yy = -r; yy <= r; yy++) for (let xx = -r; xx <= r; xx++) {
        if (xx * xx + yy * yy > r * r) continue;
        const px = Math.round(x + xx), py = Math.round(y + yy);
        if (px < 0 || py < 0 || px >= W || py >= H || !inside(px, py)) continue;
        const i = (py * W + px) * 4; d[i] = 255; d[i + 1] = 253; d[i + 2] = 247;
      }
    }
    await save(d, W, H, n + '_sugar.png');
  }
  console.log(fs.readdirSync(O).filter(f => f.endsWith('.png')).join(' '));
})().catch(e => { console.error(e); process.exit(1); });
