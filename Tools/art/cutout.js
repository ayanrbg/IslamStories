// Cut a hero or prop out of a painted scene with BiRefNet (MIT, models/birefnet_lite.onnx).
// Model: https://huggingface.co/onnx-community/BiRefNet_lite-ONNX/resolve/main/onnx/model.onnx -> models/birefnet_lite.onnx; npm i in this folder.
//
//   node cutout.js <scene.png> <out.png> [x,y,w,h]            one figure (optionally inside a box)
//   node cutout.js <scene.png> <outDir> name=x,y,w,h ...      several figures, one file per name
//   name=x,y,w,h-other                                        ... minus the pixels of figure "other"
//   flags: --raw    skip the mask clean-up (to compare)
//          --paper  drawings on a white sheet: keep white inside closed outlines (a white coat
//                   patch), which the network alone may drop
//
// Boxes are in scene pixels. For each figure writes <name>.png (RGBA, trimmed to the
// figure + 8 px), <name>.json (where the layer sits in the scene, for re-assembly in Unity),
// <name>_mask.png and <name>_check.png (the cut over dark and light, to inspect the edge).
//
// Clean-up after the network mask:
//  1. Edge colours. Inside a thin band around the edge, the figure colour F is taken from the
//     solid interior and the background colour B from the clear outside. A band pixel that
//     looks like B and not like F (carpet stuck to hair) becomes transparent; half-transparent
//     pixels get B taken out of their colour, so no fringe of the old background remains.
//  2. Islands. Loose bits smaller than 2 % of the main figure are dropped; small holes are filled.
const fs = require('fs');
const path = require('path');
const sharp = require('sharp');
const ort = require('onnxruntime-node');

const SIZE = 1024;
const MEAN = [0.485, 0.456, 0.406], STD = [0.229, 0.224, 0.225];
let session;

async function netMask(rgbBuf, w, h) {
  session ??= await ort.InferenceSession.create(path.join(__dirname, 'models/birefnet_lite.onnx'),
    { logSeverityLevel: 3, enableCpuMemArena: false, enableMemPattern: false });
  const px = await sharp(rgbBuf, { raw: { width: w, height: h, channels: 3 } })
    .resize(SIZE, SIZE, { fit: 'fill', kernel: 'lanczos3' }).raw().toBuffer();
  const data = new Float32Array(3 * SIZE * SIZE);
  for (let i = 0; i < SIZE * SIZE; i++)
    for (let c = 0; c < 3; c++) data[c * SIZE * SIZE + i] = (px[i * 3 + c] / 255 - MEAN[c]) / STD[c];
  const out = await session.run({ [session.inputNames[0]]: new ort.Tensor('float32', data, [1, 3, SIZE, SIZE]) });
  const logits = out[session.outputNames[0]].data;
  const m = Buffer.alloc(SIZE * SIZE);
  for (let i = 0; i < m.length; i++) m[i] = Math.round(255 / (1 + Math.exp(-logits[i])));
  // Back to the crop size, then tighten the soft edge: a 2–3 px ramp, no halo.
  const big = await sharp(m, { raw: { width: SIZE, height: SIZE, channels: 1 } })
    .resize(w, h, { fit: 'fill', kernel: 'lanczos3' }).extractChannel(0).raw().toBuffer();
  for (let i = 0; i < big.length; i++) {
    const v = (big[i] - 128) * 3 + 128;
    big[i] = v < 0 ? 0 : v > 255 ? 255 : v;
  }
  return big;
}

// ---------- mask clean-up ----------

const N8 = [[-1, -1], [0, -1], [1, -1], [-1, 0], [1, 0], [-1, 1], [0, 1], [1, 1]];

// Chamfer distance (in px) from every pixel to the nearest pixel where src is false.
function distance(src, w, h) {
  const INF = 1e9, d = new Float32Array(w * h);
  for (let i = 0; i < d.length; i++) d[i] = src[i] ? INF : 0;
  const A = 1, D = Math.SQRT2;
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
    const i = y * w + x; if (!d[i]) continue;
    let v = d[i];
    if (x > 0) v = Math.min(v, d[i - 1] + A);
    if (y > 0) {
      v = Math.min(v, d[i - w] + A);
      if (x > 0) v = Math.min(v, d[i - w - 1] + D);
      if (x < w - 1) v = Math.min(v, d[i - w + 1] + D);
    }
    d[i] = v;
  }
  for (let y = h - 1; y >= 0; y--) for (let x = w - 1; x >= 0; x--) {
    const i = y * w + x; if (!d[i]) continue;
    let v = d[i];
    if (x < w - 1) v = Math.min(v, d[i + 1] + A);
    if (y < h - 1) {
      v = Math.min(v, d[i + w] + A);
      if (x < w - 1) v = Math.min(v, d[i + w + 1] + D);
      if (x > 0) v = Math.min(v, d[i + w - 1] + D);
    }
    d[i] = v;
  }
  return d;
}

// Spread the colours of seed pixels outward, wave by wave; each new pixel takes the mean of
// its already-coloured neighbours. Returns Float32 RGB for every pixel reached.
function spread(rgb, seed, w, h, maxSteps) {
  const col = new Float32Array(w * h * 3), known = new Uint8Array(w * h);
  let front = [];
  for (let i = 0; i < w * h; i++) if (seed[i]) {
    known[i] = 1; col[i * 3] = rgb[i * 3]; col[i * 3 + 1] = rgb[i * 3 + 1]; col[i * 3 + 2] = rgb[i * 3 + 2];
    front.push(i);
  }
  for (let step = 0; step < maxSteps && front.length; step++) {
    const next = [];
    for (const i of front) {
      const x = i % w, y = (i / w) | 0;
      for (const [dx, dy] of N8) {
        const nx = x + dx, ny = y + dy;
        if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
        const j = ny * w + nx; if (known[j]) continue;
        known[j] = 2; next.push(j);
      }
    }
    for (const j of next) {
      const x = j % w, y = (j / w) | 0;
      let r = 0, g = 0, b = 0, n = 0;
      for (const [dx, dy] of N8) {
        const nx = x + dx, ny = y + dy;
        if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
        const k = ny * w + nx; if (known[k] !== 1) continue;
        r += col[k * 3]; g += col[k * 3 + 1]; b += col[k * 3 + 2]; n++;
      }
      col[j * 3] = r / n; col[j * 3 + 1] = g / n; col[j * 3 + 2] = b / n;
    }
    for (const j of next) known[j] = 1;
    front = next;
  }
  return { col, known };
}

// Label 4-connected regions where on[i] is true. Returns labels and region sizes.
function regions(on, w, h) {
  const lab = new Int32Array(w * h).fill(-1), sizes = [], touches = [];
  const stack = [];
  for (let s = 0; s < w * h; s++) {
    if (!on[s] || lab[s] >= 0) continue;
    const id = sizes.length; let n = 0, edge = false;
    lab[s] = id; stack.push(s);
    while (stack.length) {
      const i = stack.pop(); n++;
      const x = i % w, y = (i / w) | 0;
      if (x === 0 || y === 0 || x === w - 1 || y === h - 1) edge = true;
      if (x > 0 && on[i - 1] && lab[i - 1] < 0) { lab[i - 1] = id; stack.push(i - 1); }
      if (x < w - 1 && on[i + 1] && lab[i + 1] < 0) { lab[i + 1] = id; stack.push(i + 1); }
      if (y > 0 && on[i - w] && lab[i - w] < 0) { lab[i - w] = id; stack.push(i - w); }
      if (y < h - 1 && on[i + w] && lab[i + w] < 0) { lab[i + w] = id; stack.push(i + w); }
    }
    sizes.push(n); touches.push(edge);
  }
  return { lab, sizes, touches };
}

// Clean alpha a (Uint8, edited in place) and the colours rgb (Uint8 RGB, edited in place).
function clean(rgb, a, w, h) {
  const band = Math.max(3, Math.round(2 * Math.max(w, h) / SIZE)) + 1;
  const inside = new Uint8Array(w * h), outside = new Uint8Array(w * h);
  for (let i = 0; i < w * h; i++) { inside[i] = a[i] >= 128; outside[i] = a[i] < 128; }
  const dIn = distance(inside, w, h), dOut = distance(outside, w, h);
  const fSeed = new Uint8Array(w * h), bSeed = new Uint8Array(w * h);
  for (let i = 0; i < w * h; i++) {
    fSeed[i] = dIn[i] > band && a[i] >= 250;
    bSeed[i] = dOut[i] > band && a[i] <= 5;
  }
  const F = spread(rgb, fSeed, w, h, band * 3), B = spread(rgb, bSeed, w, h, band * 3);
  // Thin bits: what a morphological opening (radius band-1) removes. A smooth outline survives
  // the opening, a strip of carpet stuck to the hair does not.
  const r = band - 1, eroded = new Uint8Array(w * h);
  for (let i = 0; i < w * h; i++) eroded[i] = !(dIn[i] > r);
  const dEro = distance(eroded, w, h);
  const thin = new Uint8Array(w * h);
  for (let i = 0; i < w * h; i++) thin[i] = inside[i] && dEro[i] > r;
  const dist = (p, q) => Math.hypot(p[0] - q[0], p[1] - q[1], p[2] - q[2]);
  const px = (buf, i) => [buf[i * 3], buf[i * 3 + 1], buf[i * 3 + 2]];
  // Decide per thin bit, not per pixel: a bit mostly the colour of the background goes whole.
  const tb = regions(thin, w, h);
  const votes = tb.sizes.map(() => [0, 0]);
  for (let i = 0; i < w * h; i++) {
    const id = tb.lab[i]; if (id < 0 || !F.known[i] || !B.known[i]) continue;
    const c = px(rgb, i), f = px(F.col, i), b = px(B.col, i);
    if (dist(f, b) < 40) continue;
    votes[id][0]++; if (dist(c, b) < dist(c, f)) votes[id][1]++;
  }
  const killed = new Uint8Array(w * h);
  let gone = 0;
  for (let i = 0; i < w * h; i++) {
    const id = tb.lab[i];
    if (id >= 0 && votes[id][0] >= 4 && votes[id][1] > votes[id][0] * 0.5) { killed[i] = 1; a[i] = 0; gone++; }
  }
  if (gone) { // and the soft fringe around what went
    const dK = distance(killed.map(v => 1 - v), w, h);
    for (let i = 0; i < w * h; i++) if (dK[i] <= 2 && a[i] < 160) a[i] = 0;
  }
  for (let i = 0; i < w * h; i++) {
    if (dIn[i] > band || dOut[i] > band || a[i] === 0) continue; // not in the edge band
    if (!F.known[i] || !B.known[i]) continue;
    const c = px(rgb, i), f = px(F.col, i), b = px(B.col, i);
    if (dist(f, b) < 40) continue; // figure and background look alike here: trust the network
    // Take the old background out of half-transparent pixels: C = aF + (1-a)B.
    const al = a[i] / 255;
    if (al > 0 && al < 0.98) {
      for (let k = 0; k < 3; k++) {
        let v = al > 0.3 ? (c[k] - (1 - al) * b[k]) / al : f[k];
        v = Math.min(Math.max(v, Math.min(c[k], f[k]) - 20), Math.max(c[k], f[k]) + 20);
        rgb[i * 3 + k] = v < 0 ? 0 : v > 255 ? 255 : Math.round(v);
      }
    }
  }
  // Islands: drop loose bits; fill small holes.
  const solid = new Uint8Array(w * h);
  for (let i = 0; i < w * h; i++) solid[i] = a[i] >= 128;
  const fg = regions(solid, w, h);
  const main = fg.sizes.reduce((m, s) => Math.max(m, s), 0);
  let islands = 0;
  if (main) {
    const dropId = fg.sizes.map(s => s < main * 0.02);
    for (let i = 0; i < w * h; i++) if (fg.lab[i] >= 0 && dropId[fg.lab[i]]) solid[i] = 0;
    islands = dropId.filter(Boolean).length;
    // Faint specks (alpha < 128) far from any kept pixel go too.
    const dSolid = distance(solid.map(v => 1 - v), w, h);
    for (let i = 0; i < w * h; i++) if (!solid[i] && dSolid[i] > band) a[i] = 0;
    for (let i = 0; i < w * h; i++) if (fg.lab[i] >= 0 && dropId[fg.lab[i]]) a[i] = 0;
  }
  const holes = regions(solid.map(v => 1 - v), w, h);
  let filled = 0;
  for (let i = 0; i < w * h; i++) {
    const id = holes.lab[i];
    if (id >= 0 && !holes.touches[id] && holes.sizes[id] < main * 0.001) {
      if (a[i] < 255) { a[i] = 255; filled++; }
    }
  }
  return { gone, islands, filled, band };
}

// ---------- cutting ----------

// Run the network (and clean-up) on one box of the scene.
async function maskBox(src, box, opts = {}) {
  const meta = await sharp(src).metadata();
  const [x, y, w, h] = box ?? [0, 0, meta.width, meta.height];
  const rgb = await sharp(src).extract({ left: x, top: y, width: w, height: h }).removeAlpha().raw().toBuffer();
  const a = await netMask(rgb, w, h);
  if (opts.paper) paperFill(rgb, a, w, h);
  const stats = opts.raw ? null : clean(rgb, a, w, h);
  return { src, meta, x, y, w, h, rgb, a, stats };
}

// Drawings on a white sheet: the background is the paper reachable from the edge of the box
// without crossing the drawn outline. White inside a closed outline (a white patch of a cow's
// coat) is part of the figure even when the network calls it background.
function paperFill(rgb, a, w, h) {
  const paper = i => { const r = rgb[i * 3], g = rgb[i * 3 + 1], b = rgb[i * 3 + 2];
    return r > 222 && g > 222 && b > 215 && Math.max(r, g, b) - Math.min(r, g, b) < 28; };
  const seen = new Uint8Array(w * h), stack = [];
  const push = i => { if (!seen[i] && paper(i)) { seen[i] = 1; stack.push(i); } };
  for (let x = 0; x < w; x++) { push(x); push((h - 1) * w + x); }
  for (let y = 0; y < h; y++) { push(y * w); push(y * w + w - 1); }
  while (stack.length) {
    const i = stack.pop(), x = i % w, y = (i / w) | 0;
    if (x > 0) push(i - 1); if (x < w - 1) push(i + 1); if (y > 0) push(i - w); if (y < h - 1) push(i + w);
  }
  // Not reachable paper = figure. Only fill where the network already sees the figure nearby,
  // so other drawings cut by the box edge are not pulled in.
  let added = 0;
  for (let i = 0; i < w * h; i++) if (!seen[i] && a[i] < 255) {
    const x = i % w, y = (i / w) | 0;
    let near = false;
    for (let d = 6; d <= 30 && !near; d += 8)
      for (const [dx, dy] of [[d, 0], [-d, 0], [0, d], [0, -d]]) {
        const xx = x + dx, yy = y + dy;
        if (xx >= 0 && yy >= 0 && xx < w && yy < h && a[yy * w + xx] > 200) { near = true; break; }
      }
    if (near || a[i] > 40) { a[i] = 255; added++; }
  }
  return added;
}

// Take another figure's pixels out of this one (the hand touching the cow belongs to Aisha).
function subtract(m, other) {
  for (let yy = 0; yy < m.h; yy++) {
    const oy = m.y + yy - other.y; if (oy < 0 || oy >= other.h) continue;
    for (let xx = 0; xx < m.w; xx++) {
      const ox = m.x + xx - other.x; if (ox < 0 || ox >= other.w) continue;
      const i = yy * m.w + xx;
      m.a[i] = Math.round(m.a[i] * (1 - other.a[oy * other.w + ox] / 255));
    }
  }
}

// Write the layer, its mask, placement json and the edge check.
async function save(m, out) {
  const { w, h, a, rgb, x, y, meta } = m;
  const rgba = Buffer.alloc(w * h * 4);
  for (let i = 0; i < w * h; i++) {
    rgba[i * 4] = rgb[i * 3]; rgba[i * 4 + 1] = rgb[i * 3 + 1]; rgba[i * 4 + 2] = rgb[i * 3 + 2]; rgba[i * 4 + 3] = a[i];
  }
  // Trim to the figure with a small margin.
  let x0 = w, y0 = h, x1 = -1, y1 = -1;
  for (let yy = 0; yy < h; yy++) for (let xx = 0; xx < w; xx++) if (a[yy * w + xx] > 24) {
    if (xx < x0) x0 = xx; if (xx > x1) x1 = xx; if (yy < y0) y0 = yy; if (yy > y1) y1 = yy;
  }
  if (x1 < 0) throw new Error('nothing found in ' + [x, y, w, h].join(','));
  const pad = 8;
  x0 = Math.max(0, x0 - pad); y0 = Math.max(0, y0 - pad); x1 = Math.min(w - 1, x1 + pad); y1 = Math.min(h - 1, y1 + pad);
  const tw = x1 - x0 + 1, th = y1 - y0 + 1;
  const png = await sharp(rgba, { raw: { width: w, height: h, channels: 4 } })
    .extract({ left: x0, top: y0, width: tw, height: th }).png().toBuffer();
  fs.mkdirSync(path.dirname(path.resolve(out)), { recursive: true });
  await sharp(png).toFile(out);
  const base = out.replace(/\.png$/i, '');
  await sharp(a, { raw: { width: w, height: h, channels: 1 } }).png().toFile(base + '_mask.png');
  // Where the layer sits in the scene (top-left origin, pixels) — for re-assembly.
  const rect = [x + x0, y + y0, tw, th];
  fs.writeFileSync(base + '.json', JSON.stringify({
    scene: path.basename(m.src), sceneSize: [meta.width, meta.height], rect,
    center01: [(rect[0] + tw / 2) / meta.width, 1 - (rect[1] + th / 2) / meta.height],
  }, null, 2));
  // Edge check: the cut over dark and over light, side by side.
  const bgs = ['#1d1830', '#f4efe6'];
  const tiles = await Promise.all(bgs.map(bg =>
    sharp({ create: { width: tw, height: th, channels: 4, background: bg } }).composite([{ input: png }]).png().toBuffer()));
  await sharp({ create: { width: tw * 2, height: th, channels: 4, background: '#000' } })
    .composite(tiles.map((t, i) => ({ input: t, left: i * tw, top: 0 }))).png().toFile(base + '_check.png');
  return { out, rect, stats: m.stats };
}

async function cut(src, out, box, opts = {}) {
  return save(await maskBox(src, box, opts), out);
}

module.exports = { cut, maskBox, subtract, save, netMask, clean, spread, regions };

if (require.main === module) {
  const args = process.argv.slice(2);
  const raw = args.includes('--raw'), paper = args.includes('--paper');
  const [src, dest, ...rest] = args.filter(s => !s.startsWith('--'));
  if (!src || !dest) {
    console.error('usage: node cutout.js <scene.png> <out.png> [x,y,w,h]\n' +
                  '       node cutout.js <scene.png> <outDir> name=x,y,w,h[-other...] ...   [--raw]');
    process.exit(1);
  }
  const box = s => s.split(',').map(Number);
  // name=x,y,w,h-aisha-plate  -> box, minus the figures named after the dashes
  const jobs = rest.some(s => s.includes('='))
    ? rest.map(s => {
        const [n, spec] = s.split('='); const [b, ...minus] = spec.split('-');
        return { name: n, out: path.join(dest, n + '.png'), box: box(b), minus };
      })
    : [{ name: 'figure', out: dest, box: rest[0] ? box(rest[0]) : null, minus: [] }];
  (async () => {
    const masks = {};
    for (const j of jobs) {
      const t = Date.now();
      masks[j.name] = await maskBox(src, j.box, { raw, paper });
      j.secs = (Date.now() - t) / 1000;
    }
    for (const j of jobs) {
      for (const o of j.minus) {
        if (!masks[o]) throw new Error(`${j.name}: no figure named "${o}" to subtract`);
        subtract(masks[j.name], masks[o]);
      }
      const r = await save(masks[j.name], j.out);
      const s = r.stats ? ` · edge −${r.stats.gone} px, islands −${r.stats.islands}, holes +${r.stats.filled}` : '';
      const m = j.minus.length ? ` · minus ${j.minus.join(', ')}` : '';
      console.log(`${r.out}  rect ${r.rect.join(',')}  ${j.secs.toFixed(1)}s${s}${m}`);
    }
  })().catch(e => { console.error(e.message); process.exit(1); });
}
