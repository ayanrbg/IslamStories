// Split a hero into a torso and limbs that turn around a joint (cut-out animation), so one
// painted picture gives many poses: wave, arms up, point, clap — no credits, no drift.
//
//   node parts.js <character dir>
//
// <dir>/parts.json:
//   { "body": "body.png",            the cut, upscaled hero
//     "scale": 2,                    the numbers below are in the un-upscaled cut (x scale = body px)
//     "parts": [{ "name": "arm_r",
//                 "poly":  [[x,y],...],   what belongs to the limb (may run out into the background)
//                 "pivot": [x,y],         the joint it turns around
//                 "joint": r,             round joint: a disc of radius r around the pivot
//                 "torso": [[x,y],...] }],the part of the torso hidden behind the limb: repainted
//                                          (LaMa) and kept solid, so a raised arm leaves no hole
//     "front": { "box": [x,y,w,h], "hue": [from,to], "minSat": 0.2, "minVal": 0.25 }
//   }   pixels of that colour inside the box (the hijab over the shoulders) go to front.png,
//       drawn over the limbs: the shoulders tuck under it. Limb pixels of that colour are
//       repainted with the limb's own colour, so nothing purple swings away with an arm.
// Cut edges of a limb get a thin darker line, like the painted outline.
// Writes <dir>/parts/: torso.png (same size as the body), front.png, <name>.png (cropped limb),
// parts.json (rects and pivots in body pixels, top-left origin) and preview.png.
const fs = require('fs');
const path = require('path');
const sharp = require('sharp');
const { eraseMask } = require('./erase');
const { regions } = require('./cutout');

// Chaikin corner cutting: a polygon with rounded corners, so a turned limb has no paper-cut tips.
function smooth(poly, rounds = 2) {
  let p = poly;
  for (let r = 0; r < rounds; r++) {
    const q = [];
    for (let i = 0; i < p.length; i++) {
      const [ax, ay] = p[i], [bx, by] = p[(i + 1) % p.length];
      q.push([ax * 0.75 + bx * 0.25, ay * 0.75 + by * 0.25], [ax * 0.25 + bx * 0.75, ay * 0.25 + by * 0.75]);
    }
    p = q;
  }
  return p;
}

function polyMask(poly, W, H) {
  poly = smooth(poly);
  const svg = `<svg width="${W}" height="${H}" xmlns="http://www.w3.org/2000/svg"><polygon points="${poly.map(p => p.join(',')).join(' ')}" fill="#fff"/></svg>`;
  return sharp(Buffer.from(svg)).extractChannel(0).raw().toBuffer(); // anti-aliased 0..255
}

async function build(dir) {
  const cfg = JSON.parse(fs.readFileSync(path.join(dir, 'parts.json'), 'utf8'));
  const k = cfg.scale ?? 1;
  const sc = pts => pts.map(([x, y]) => [x * k, y * k]);
  const { data, info } = await sharp(path.join(dir, cfg.body ?? 'body.png')).ensureAlpha().raw().toBuffer({ resolveWithObject: true });
  const W = info.width, H = info.height, N = W * H;
  const rgb = Buffer.alloc(N * 3), alpha = Buffer.alloc(N);
  for (let i = 0; i < N; i++) { rgb[i * 3] = data[i * 4]; rgb[i * 3 + 1] = data[i * 4 + 1]; rgb[i * 3 + 2] = data[i * 4 + 2]; alpha[i] = data[i * 4 + 3]; }
  const out = path.join(dir, 'parts');
  fs.mkdirSync(out, { recursive: true });

  // Front layer: the hijab over the shoulders (by colour, inside a box).
  const front = new Uint8Array(N);
  if (cfg.front) {
    const [fx, fy, fw, fh] = cfg.front.box.map(v => v * k), [h0, h1] = cfg.front.hue, ms = cfg.front.minSat ?? 0.2, mv = cfg.front.minVal ?? 0.25;
    for (let y = Math.max(0, fy); y < Math.min(H, fy + fh); y++) for (let x = Math.max(0, fx); x < Math.min(W, fx + fw); x++) {
      const i = y * W + x; if (alpha[i] < 8) continue;
      const r = rgb[i * 3] / 255, g = rgb[i * 3 + 1] / 255, bl = rgb[i * 3 + 2] / 255;
      const mx = Math.max(r, g, bl), mn = Math.min(r, g, bl), d = mx - mn;
      if (!d || d / mx < ms || mx < mv) continue;
      let hue = mx === r ? ((g - bl) / d) % 6 : mx === g ? (bl - r) / d + 2 : (r - g) / d + 4;
      hue = (hue * 60 + 360) % 360;
      if (hue >= h0 && hue <= h1) front[i] = 255;
    }
    // Close tiny gaps, soften the edge.
    const soft = await sharp(Buffer.from(front), { raw: { width: W, height: H, channels: 1 } }).blur(1.2).extractChannel(0).raw().toBuffer();
    for (let i = 0; i < N; i++) front[i] = soft[i] > 100 ? Math.min(255, soft[i] * 1.6) : 0;
  }

  const torsoRgb = Buffer.from(rgb), torsoA = Buffer.from(alpha);
  const meta = { body: [W, H], parts: [] };
  for (const p of cfg.parts) {
    const pm = await polyMask(sc(p.poly), W, H);
    const [px, py] = [p.pivot[0] * k, p.pivot[1] * k], jr = (p.joint ?? 0) * k;
    // Limb region: polygon plus a round joint at the pivot.
    const M = Buffer.alloc(N);
    for (let i = 0; i < N; i++) {
      const x = i % W, y = (i / W) | 0, dd = Math.hypot(x - px, y - py);
      const disc = jr ? Math.max(0, Math.min(255, (jr - dd + 0.5) * 255)) : 0;
      M[i] = Math.max(pm[i], disc);
    }
    const la = Buffer.alloc(N), lrgb = Buffer.from(rgb), under = new Uint8Array(N);
    let x0 = W, y0 = H, x1 = -1, y1 = -1;
    for (let i = 0; i < N; i++) {
      // Under the hijab the limb is solid (it is hidden there at rest, shows when it turns).
      const a = front[i] && M[i] > 128 ? 255 : Math.round(alpha[i] * M[i] / 255);
      la[i] = a;
      if (front[i] && M[i] > 128) under[i] = 1;
      if (a > 8) { const x = i % W, y = (i / W) | 0; if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
      // The torso keeps the joint disc; loses the rest of the limb.
      const disc = jr && Math.hypot(i % W - px, ((i / W) | 0) - py) < jr;
      if (!disc) torsoA[i] = Math.min(torsoA[i], 255 - pm[i]);
    }
    // Repaint hijab-coloured limb pixels with the limb's own colour.
    if (under.some(v => v)) await eraseMask(lrgb, W, H, under);
    // A thin darker line along the cut (where the limb ends but the figure went on).
    const cut = new Uint8Array(N);
    for (let i = 0; i < N; i++) cut[i] = alpha[i] > 200 && !front[i] && M[i] < 128 ? 1 : 0;
    const near = await sharp(Buffer.from(cut.map(v => v * 255)), { raw: { width: W, height: H, channels: 1 } }).blur(1.6).extractChannel(0).raw().toBuffer();
    for (let i = 0; i < N; i++) if (la[i] > 128 && near[i] > 30) {
      const t = Math.min(1, near[i] / 120) * 0.38;
      for (let c = 0; c < 3; c++) lrgb[i * 3 + c] = Math.round(lrgb[i * 3 + c] * (1 - t) + [92, 58, 24][c] * t);
    }
    const pad = 4;
    x0 = Math.max(0, x0 - pad); y0 = Math.max(0, y0 - pad); x1 = Math.min(W - 1, x1 + pad); y1 = Math.min(H - 1, y1 + pad);
    const w = x1 - x0 + 1, h = y1 - y0 + 1, limb = Buffer.alloc(w * h * 4);
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
      const s2 = (y0 + y) * W + x0 + x, d = (y * w + x) * 4;
      limb[d] = lrgb[s2 * 3]; limb[d + 1] = lrgb[s2 * 3 + 1]; limb[d + 2] = lrgb[s2 * 3 + 2]; limb[d + 3] = la[s2];
    }
    await sharp(limb, { raw: { width: w, height: h, channels: 4 } }).png().toFile(path.join(out, p.name + '.png'));
    meta.parts.push({ name: p.name, rect: [x0, y0, w, h], pivot: [px, py] });

    // The torso behind it: repaint and keep solid.
    if (p.torso) {
      const tm = await polyMask(sc(p.torso), W, H);
      await eraseMask(torsoRgb, W, H, tm.map(v => (v > 128 ? 1 : 0)));
      for (let i = 0; i < N; i++) torsoA[i] = Math.max(torsoA[i], tm[i]);
    }
  }
  // Front layer pixels (original colours), cropped.
  if (cfg.front) {
    let x0 = W, y0 = H, x1 = -1, y1 = -1;
    for (let i = 0; i < N; i++) if (front[i]) { const x = i % W, y = (i / W) | 0; if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
    const w = x1 - x0 + 1, h = y1 - y0 + 1, fb = Buffer.alloc(w * h * 4);
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
      const s2 = (y0 + y) * W + x0 + x, d = (y * w + x) * 4;
      fb[d] = rgb[s2 * 3]; fb[d + 1] = rgb[s2 * 3 + 1]; fb[d + 2] = rgb[s2 * 3 + 2]; fb[d + 3] = Math.min(front[s2], alpha[s2]);
    }
    await sharp(fb, { raw: { width: w, height: h, channels: 4 } }).png().toFile(path.join(out, 'front.png'));
    meta.front = [x0, y0, w, h];
  }
  // Crumbs: bits of the limbs' soft edge left on the torso, cut off from it.
  {
    const on = new Uint8Array(N); for (let i = 0; i < N; i++) on[i] = torsoA[i] > 24;
    const rg = regions(on, W, H), main = rg.sizes.reduce((m, v) => Math.max(m, v), 0);
    for (let i = 0; i < N; i++) if (rg.lab[i] >= 0 && rg.sizes[rg.lab[i]] < main * 0.01) torsoA[i] = 0;
    // and faint pixels that no longer touch anything solid
    for (let i = 0; i < N; i++) if (torsoA[i] <= 24) { const x = i % W, y = (i / W) | 0; let near = false;
      for (let dy = -2; dy <= 2 && !near; dy++) for (let dx = -2; dx <= 2; dx++) { const xx = x + dx, yy = y + dy;
        if (xx >= 0 && yy >= 0 && xx < W && yy < H && torsoA[yy * W + xx] > 24) { near = true; break; } }
      if (!near) torsoA[i] = 0; }
  }
  const torso = Buffer.alloc(N * 4);
  for (let i = 0; i < N; i++) {
    torso[i * 4] = torsoRgb[i * 3]; torso[i * 4 + 1] = torsoRgb[i * 3 + 1]; torso[i * 4 + 2] = torsoRgb[i * 3 + 2]; torso[i * 4 + 3] = torsoA[i];
  }
  await sharp(torso, { raw: { width: W, height: H, channels: 4 } }).png().toFile(path.join(out, 'torso.png'));
  fs.writeFileSync(path.join(out, 'parts.json'), JSON.stringify(meta, null, 2));
  await preview(out, meta, cfg.preview ?? []);
  return out;
}

// A limb turned by `deg` (clockwise on screen) around its pivot, placed on the body canvas.
async function turned(file, part, deg) {
  const [rx, ry, rw, rh] = part.rect, [px, py] = part.pivot;
  const R = Math.ceil(Math.hypot(Math.max(px - rx, rx + rw - px), Math.max(py - ry, ry + rh - py))) + 2;
  const sq = await sharp({ create: { width: 2 * R, height: 2 * R, channels: 4, background: { r: 0, g: 0, b: 0, alpha: 0 } } })
    .composite([{ input: file, left: Math.round(R - (px - rx)), top: Math.round(R - (py - ry)) }]).png().toBuffer();
  const rot = await sharp(sq).rotate(deg, { background: { r: 0, g: 0, b: 0, alpha: 0 } }).png().toBuffer();
  const m = await sharp(rot).metadata();
  return { input: rot, left: Math.round(px - m.width / 2), top: Math.round(py - m.height / 2) };
}

async function preview(out, meta, poses) {
  const [W, H] = meta.body;
  const all = [{ name: 'rest', turn: {} }, ...poses];
  const tiles = [];
  for (const pose of all) {
    const layers = [];
    for (const p of meta.parts) {
      const t = await turned(path.join(out, p.name + '.png'), p, pose.turn[p.name] ?? 0);
      layers.push(t);
    }
    // Pad the canvas so limbs swung above the head still fit.
    const padT = Math.round(H * 0.3), padX = Math.round(Math.max(W * 0.3, H * 0.28));
    const canvas = await sharp({ create: { width: W + 2 * padX, height: H + padT, channels: 4, background: '#f4efe6' } })
      .composite([{ input: path.join(out, 'torso.png'), left: padX, top: padT },
        ...layers.map(l => ({ input: l.input, left: l.left + padX, top: l.top + padT })),
        ...(meta.front ? [{ input: path.join(out, 'front.png'), left: meta.front[0] + padX, top: meta.front[1] + padT }] : [])]).png().toBuffer();
    await sharp(canvas).toFile(path.join(out, `pose_${pose.name.replace(/\W+/g, '_')}.png`));
    tiles.push(await sharp(canvas).resize({ height: 700 }).png().toBuffer());
  }
  const ms = await Promise.all(tiles.map(t => sharp(t).metadata()));
  let x = 0; const comp = tiles.map((t, i) => { const c = { input: t, left: x, top: 0 }; x += ms[i].width + 8; return c; });
  await sharp({ create: { width: x, height: 700, channels: 3, background: '#000' } }).composite(comp).png().toFile(path.join(out, 'preview.png'));
}

if (require.main === module) {
  const dir = process.argv[2];
  if (!dir) { console.error('usage: node parts.js <character dir>'); process.exit(1); }
  build(dir).then(o => console.log('ok', o)).catch(e => { console.error(e.stack); process.exit(1); });
}
