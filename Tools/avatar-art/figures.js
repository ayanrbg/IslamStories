// Whole avatar figures (2026-12-07): every drawn option is one figure, head and body drawn together
// (Nano Banana, Design/Characters2/banana/figures). For each figure writes into Avatar2D:
//   fig_<id>.png   the figure, at most 1000 px tall
//   bust_<id>.png  head and shoulders for the picker circles and the round busts
// and records in parts.json: chin (lowest face row, above the neck) and face width, both
// normalized to the figure / the bust. usage: node figures.js <srcDir> <Avatar2D dir> id=file[:chinY:face] ...
// The automatic face search mistakes skin-like hijabs and shirts for skin; chinY (share of the
// height) and face (share of the width), read off a grid by eye, override it.
const sharp = require('../art/node_modules/sharp');
const fs = require('fs'), path = require('path');
const [srcDir, outDir, ...items] = process.argv.slice(2);
const metaPath = path.join(outDir, 'parts.json');
const meta = JSON.parse(fs.readFileSync(metaPath, 'utf8'));
const isSkin = (r, g, b) => r > 95 && g > 55 && r >= g && g > b + 6 && r - b > 25 && r - b < 140 && r - g < 85;

function face(data, w, h) {
  const maxY = Math.round(h * 0.4), skin = new Uint8Array(w * h), lab = new Int32Array(w * h);
  for (let i = 0; i < w * maxY; i++) if (data[i * 4 + 3] > 200 && isSkin(data[i * 4], data[i * 4 + 1], data[i * 4 + 2])) skin[i] = 1;
  let best = null;
  for (let s = 0; s < w * maxY; s++) {
    if (!skin[s] || lab[s]) continue;
    const q = [s]; lab[s] = s + 1; const c = { id: s + 1, n: 0, minY: h, maxY: 0, minX: w, maxX: 0 };
    while (q.length) { const i = q.pop(), x = i % w, y = (i / w) | 0; c.n++;
      if (y < c.minY) c.minY = y; if (y > c.maxY) c.maxY = y; if (x < c.minX) c.minX = x; if (x > c.maxX) c.maxX = x;
      for (const j of [x > 0 ? i - 1 : -1, x < w - 1 ? i + 1 : -1, y > 0 ? i - w : -1, i + w < w * maxY ? i + w : -1]) if (j >= 0 && skin[j] && !lab[j]) { lab[j] = s + 1; q.push(j); } }
    if (!best || c.n > best.n) best = c;
  }
  const rows = [];
  for (let y = best.minY; y <= best.maxY; y++) { let a = -1, b = -1; for (let x = best.minX; x <= best.maxX; x++) if (lab[y * w + x] === best.id) { if (a < 0) a = x; b = x; } rows.push(a < 0 ? null : [a, b]); }
  let widest = 0, wy = 0; rows.forEach((r, i) => { if (r && r[1] - r[0] > widest) { widest = r[1] - r[0]; wy = i; } });
  // The chin: going down from the widest row, the first row narrower than 55 % of the face (the neck).
  let chin = rows.length - 1;
  for (let i = wy; i < rows.length; i++) if (!rows[i] || rows[i][1] - rows[i][0] < widest * 0.55) { chin = i; break; }
  const r = rows[Math.max(wy, chin - 3)] || rows[wy];
  return { chinX: (r[0] + r[1]) / 2, chinY: best.minY + chin, width: widest + 1, top: best.minY };
}

(async () => {
  for (const item of items) {
    const [id, spec] = item.split('=');
    const [file, chinY, faceW] = spec.split(':');
    const src = sharp(path.join(srcDir, file)).ensureAlpha();
    const m0 = await src.metadata();
    const H = Math.min(1000, m0.height), W = Math.round(m0.width * H / m0.height);
    const fig = await sharp(path.join(srcDir, file)).ensureAlpha().resize(W, H, { kernel: 'lanczos3' }).png().toBuffer();
    fs.writeFileSync(path.join(outDir, `fig_${id}.png`), fig);
    const { data } = await sharp(fig).raw().toBuffer({ resolveWithObject: true });
    const f = chinY ? { chinX: W / 2, chinY: Math.round(+chinY * H), width: Math.round(+faceW * W) } : face(data, W, H);
    meta[`fig_${id}`] = { kind: 'figure', width: W, height: H, chin: [f.chinX / W, f.chinY / H], faceWidth: f.width / W };
    // Bust: a square-ish crop around the head, down to a little below the chin.
    const bw = Math.round(f.width * 1.9), bh = Math.round((f.chinY - 0) + f.width * 0.45);
    const bx = Math.max(0, Math.min(W - bw, Math.round(f.chinX - bw / 2)));
    const bust = await sharp(fig).extract({ left: bx, top: 0, width: Math.min(bw, W - bx), height: Math.min(bh, H) }).png().toBuffer();
    const bm = await sharp(bust).metadata();
    // Fade the bottom edge so the shoulders don't end in a hard line inside the circle.
    const { data: bd, info: bi } = await sharp(bust).raw().toBuffer({ resolveWithObject: true });
    const fade = Math.round(bi.height * 0.12);
    for (let y = bi.height - fade; y < bi.height; y++) { const t = (bi.height - y) / fade; for (let x = 0; x < bi.width; x++) bd[(y * bi.width + x) * 4 + 3] *= t; }
    await sharp(bd, { raw: bi }).png().toFile(path.join(outDir, `bust_${id}.png`));
    meta[`bust_${id}`] = { kind: 'head', width: bm.width, height: bm.height, chin: [(f.chinX - bx) / bm.width, f.chinY / bm.height], faceWidth: f.width / bm.width };
    console.log(id, `${W}x${H}`, 'chin', (f.chinX / W).toFixed(3), (f.chinY / H).toFixed(3), 'face', (f.width / W).toFixed(3));
  }
  fs.writeFileSync(metaPath, JSON.stringify(meta, null, 1) + '\n');
})();
