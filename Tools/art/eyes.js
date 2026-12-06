// Real eyes for crayon characters. The generator draws dot eyes in this style whatever the
// prompt says, so every character gets the SAME eye drawn by code — one eye design for the
// whole app (Design/StyleGuide/STYLE_RULES.md, «Глаза»).
//
//   node eyes.js <in.png> <out.png> [--female x0-x1,x0-x1] [--look -0.15] [--size 0.78] [--big]
//
// Default: Nooria eyes (dark-brown two-tone oval, two shines, lashes for girls); --style sb: the
// Speech Blubs eye (small black oval + one shine). --big: the old eye
// with a white and a brown iris (rejected 2026-12-06 as bulging; kept for comparison).
//
// Finds dot eyes (round dark blobs), erases them with LaMa, draws: white of the eye with a
// thin outline, brown iris, dark pupil, two highlights, a thicker upper lid; lashes for
// girls and women (characters whose eyes lie inside the given x ranges). --look shifts the
// iris sideways (−1…1 of the eye width) so a character can look at something.
// Writes <out>.png and <out>_check.png (before | after, eye areas).
const sharp = require('sharp');
const { eraseMask } = require('./erase');

const LINE = '#2a211c', IRIS = '#7a4a2a', IRIS_RIM = '#3e2716', PUPIL = '#1d130e';

function findDots(rgb, W, H) {
  const on = new Uint8Array(W * H);
  for (let i = 0; i < W * H; i++) { const r = rgb[i * 3], g = rgb[i * 3 + 1], b = rgb[i * 3 + 2]; on[i] = r < 80 && g < 70 && b < 70 ? 1 : 0; }
  const lab = new Int32Array(W * H).fill(-1), out = [];
  for (let s = 0; s < W * H; s++) {
    if (!on[s] || lab[s] >= 0) continue;
    const st = [s]; let n = 0, x0 = 1e9, y0 = 1e9, x1 = -1, y1 = -1; lab[s] = 1;
    while (st.length) {
      const i = st.pop(); n++; const x = i % W, y = (i / W) | 0;
      if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y;
      for (const j of [i - 1, i + 1, i - W, i + W]) if (j >= 0 && j < W * H && on[j] && lab[j] < 0) { lab[j] = 1; st.push(j); }
    }
    const w = x1 - x0 + 1, h = y1 - y0 + 1;
    // Round, solid, eye-sized (lashes make a girl's dot a little wider than tall).
    if (n > 300 && n < 6000 && w < 110 && h < 110 && Math.abs(w - h) < 0.35 * Math.max(w, h) && n / (w * h) > 0.55)
      out.push({ x0, y0, w, h, cx: x0 + w / 2, cy: y0 + h / 2, s: Math.min(w, h) });
  }
  return out;
}

function eyeSvg(e, female, outerLeft, look) {
  const s = e.s, cx = e.cx, cy = e.cy + s * 0.04;
  const rx = s * 0.66, ry = s * 0.8, ix = cx + look * rx * 0.6, iy = cy + s * 0.14;
  const id = `c${Math.round(cx)}_${Math.round(cy)}`;
  // Upper lid: a thick arc along the top of the white, a little past both corners.
  const lid = `M${cx - rx * 1.04},${cy + ry * 0.05} A${rx * 1.04},${ry * 1.02} 0 0 1 ${cx + rx * 1.04},${cy + ry * 0.05}`;
  const o = outerLeft ? -1 : 1, ex = cx + o * rx * 0.98, ey = cy - ry * 0.25;
  const lashes = female
    ? `<path d="M${ex},${ey} l${o * s * 0.3},${-s * 0.14} M${ex - o * s * 0.14},${ey - s * 0.3} l${o * s * 0.27},${-s * 0.2}" stroke="${LINE}" stroke-width="${s * 0.1}" stroke-linecap="round" fill="none"/>`
    : '';
  return `<defs><clipPath id="${id}"><ellipse cx="${cx}" cy="${cy}" rx="${rx}" ry="${ry}"/></clipPath></defs>
    <ellipse cx="${cx}" cy="${cy}" rx="${rx}" ry="${ry}" fill="#fffdf8"/>
    <g clip-path="url(#${id})">
      <circle cx="${ix}" cy="${iy}" r="${s * 0.44}" fill="${IRIS}"/>
      <circle cx="${ix}" cy="${iy}" r="${s * 0.25}" fill="${PUPIL}"/>
      <circle cx="${ix - s * 0.16}" cy="${iy - s * 0.17}" r="${s * 0.13}" fill="#fff"/>
      <circle cx="${ix + s * 0.14}" cy="${iy + s * 0.16}" r="${s * 0.055}" fill="#fff"/>
    </g>
    <ellipse cx="${cx}" cy="${cy}" rx="${rx}" ry="${ry}" fill="none" stroke="${LINE}" stroke-width="${s * 0.06}"/>
    <path d="${lid}" fill="none" stroke="${LINE}" stroke-width="${s * 0.15}" stroke-linecap="round"/>
    ${lashes}`;
}

/**
 * Speech Blubs eyes (the default since 2026-12-06 — the big whites with irises looked bulging
 * and creepy to the user): a small black oval, a white shine at the top towards the outer side,
 * two short lashes on the outer top for girls and women. `size` scales the oval against the
 * generator's dot (the dots come out a little too big and too far apart for this look).
 */
function sbEyeSvg(e, female, outerLeft, look, size) {
  const s = e.s * size, cx = e.cx + look * s * 0.2, cy = e.cy + e.s * 0.05;
  const rx = s * 0.4, ry = s * 0.5, o = outerLeft ? -1 : 1;
  const hx = cx + o * rx * 0.3, hy = cy - ry * 0.42;
  // Lashes: two short flicks at the outer corner, pointing outwards (not up like feelers).
  const l1x = cx + o * rx * 0.92, l1y = cy - ry * 0.3, l2x = cx + o * rx * 0.62, l2y = cy - ry * 0.78;
  const lashes = female
    ? `<path d="M${l1x},${l1y} l${o * s * 0.2},${-s * 0.06} M${l2x},${l2y} l${o * s * 0.16},${-s * 0.13}" stroke="${LINE}" stroke-width="${s * 0.085}" stroke-linecap="round" fill="none"/>`
    : '';
  return `<ellipse cx="${cx}" cy="${cy}" rx="${rx}" ry="${ry}" fill="${PUPIL}"/>
    <circle cx="${hx}" cy="${hy}" r="${s * 0.13}" fill="#fff"/>
    ${lashes}`;
}

/**
 * Nooria eyes (2026-12-06, «своя стилистика … красивые»): a warm dark-brown oval with a lighter
 * crescent at the bottom (flat two-tone, no gradient), a big shine and a small sparkle — both
 * eyes lit from the same side — and two short outer lashes for girls and women. Mid-sized: not
 * the bulging whites of --big, not the empty dots of the generator.
 */
function nooriaEyeSvg(e, female, outerLeft, look, size) {
  const s = e.s * size, cx = e.cx + look * s * 0.2, cy = e.cy + e.s * 0.04;
  const rx = s * 0.44, ry = s * 0.54, o = outerLeft ? -1 : 1;
  const id = `n${Math.round(cx)}_${Math.round(cy)}`;
  const l1x = cx + o * rx * 0.94, l1y = cy - ry * 0.32, l2x = cx + o * rx * 0.66, l2y = cy - ry * 0.8;
  const lashes = female
    ? `<path d="M${l1x},${l1y} l${o * s * 0.2},${-s * 0.07} M${l2x},${l2y} l${o * s * 0.15},${-s * 0.14}" stroke="${LINE}" stroke-width="${s * 0.085}" stroke-linecap="round" fill="none"/>`
    : '';
  return `<defs><clipPath id="${id}"><ellipse cx="${cx}" cy="${cy}" rx="${rx}" ry="${ry}"/></clipPath></defs>
    <ellipse cx="${cx}" cy="${cy}" rx="${rx}" ry="${ry}" fill="#2a1912"/>
    <ellipse cx="${cx}" cy="${cy + ry * 0.62}" rx="${rx * 0.78}" ry="${ry * 0.5}" fill="#7a4a2c" clip-path="url(#${id})"/>
    <ellipse cx="${cx}" cy="${cy}" rx="${rx * 0.46}" ry="${ry * 0.5}" fill="#2a1912"/>
    <circle cx="${cx - rx * 0.34}" cy="${cy - ry * 0.36}" r="${s * 0.15}" fill="#fff"/>
    <circle cx="${cx + rx * 0.38}" cy="${cy + ry * 0.3}" r="${s * 0.065}" fill="#fff"/>
    ${lashes}`;
}

async function eyes(src, dst, { female = [], look = 0, big = false, size = 0.95, style = 'nooria' } = {}) {
  const img = sharp(src);
  const { data, info } = await img.flatten({ background: '#ffffff' }).raw().toBuffer({ resolveWithObject: true });
  const W = info.width, H = info.height, rgb = Buffer.from(data);
  // Eyes come in pairs: a lone round blob (a fence knob, a button) is left alone.
  const dots = findDots(rgb, W, H).filter((d, _, all) =>
    all.some(o => o !== d && Math.abs(o.cy - d.cy) < d.s && Math.abs(o.cx - d.cx) < d.s * 6 && Math.abs(o.s - d.s) < d.s * 0.5));
  // Pair eyes: neighbours at the same height; the left one of a pair looks out to the left.
  dots.sort((a, b) => a.cx - b.cx);
  const mask = new Uint8Array(W * H);
  for (const d of dots) {
    const g = Math.round(d.s * 0.35);
    for (let y = Math.max(0, d.y0 - g); y < Math.min(H, d.y0 + d.h + g); y++)
      for (let x = Math.max(0, d.x0 - g); x < Math.min(W, d.x0 + d.w + g); x++) mask[y * W + x] = 1;
  }
  await eraseMask(rgb, W, H, mask);
  let svg = `<svg width="${W}" height="${H}" xmlns="http://www.w3.org/2000/svg">`;
  for (const d of dots) {
    const mate = dots.find(o => o !== d && Math.abs(o.cy - d.cy) < d.s && Math.abs(o.cx - d.cx) < d.s * 5);
    const outerLeft = mate ? d.cx < mate.cx : true;
    const fem = female.some(([a, b]) => d.cx >= a && d.cx <= b);
    svg += big ? eyeSvg(d, fem, outerLeft, look) : style === 'sb' ? sbEyeSvg(d, fem, outerLeft, look, size) : nooriaEyeSvg(d, fem, outerLeft, look, size);
  }
  svg += '</svg>';
  const meta = await sharp(src).metadata();
  let out = sharp(rgb, { raw: { width: W, height: H, channels: 3 } }).composite([{ input: Buffer.from(svg) }]);
  if (meta.hasAlpha) {
    const a = await sharp(src).extractChannel(3).raw().toBuffer();
    out = sharp(await out.removeAlpha().raw().toBuffer(), { raw: { width: W, height: H, channels: 3 } }).joinChannel(a, { raw: { width: W, height: H, channels: 1 } });
  }
  await (/\.jpe?g$/i.test(dst) ? out.jpeg({ quality: 92 }) : out.png()).toFile(dst);
  return dots;
}

module.exports = { eyes, findDots };

if (require.main === module) {
  const args = process.argv.slice(2);
  const opt = n => { const i = args.indexOf(n); return i >= 0 ? args.splice(i, 2)[1] : undefined; };
  const fem = opt('--female'), look = Number(opt('--look') ?? 0), size = Number(opt('--size') ?? 0.95), style = opt('--style') ?? 'nooria';
  const big = args.includes('--big'); if (big) args.splice(args.indexOf('--big'), 1);
  const [src, dst] = args;
  if (!src || !dst) { console.error('usage: node eyes.js <in.png> <out.png> [--female x0-x1,x0-x1] [--look -0.15]'); process.exit(1); }
  const female = fem ? fem.split(',').map(r => r.split('-').map(Number)) : [];
  eyes(src, dst, { female, look, big, size, style }).then(d => console.log(dst, d.length, 'eyes')).catch(e => { console.error(e.stack); process.exit(1); });
}
