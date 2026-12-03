// Blink and talk overlays for a live hero, drawn on top of one body picture (no credits, and
// the hero never drifts between frames because the body is always the same image).
//
//   node face.js <character dir>        e.g. node face.js ../../Design/Characters/aisha
//
// The dir holds body.png (the cut, upscaled hero) and face.json:
//   { "line": "#32251d",                         lash / lid colour
//     "eyes":  [{ "box": [x,y,w,h], "lid": [[x,y],[cx,cy],[x,y]], "flick": [[x,y],[x,y]] }, ...],
//     "mouth": { "box": [x,y,w,h], "colors": { "line", "inside", "tongue" },
//                "closed": "<svg path d>", "mid": "<svg path d>", "tongue": [cx,cy,rx,ry],
//                "open": "<svg path d>", "tongueOpen": [cx,cy,rx,ry] } }   (open: optional)
// Boxes are in body pixels. Each box is erased with LaMa (skin of the same texture), and the
// lids / mouths are painted on that clean skin. Writes into <dir>/rig/:
//   eyes_closed.png, mouth_closed.png, mouth_mid.png, [mouth_open.png when "open" is given — for a
//   hero painted with a closed mouth], rig.json (rects in body pixels,
//   top-left origin; the open mouth is the body itself) and preview.png.
const fs = require('fs');
const path = require('path');
const sharp = require('sharp');
const { eraseBox } = require('./erase');

const union = boxes => {
  const x0 = Math.min(...boxes.map(b => b[0])), y0 = Math.min(...boxes.map(b => b[1]));
  const x1 = Math.max(...boxes.map(b => b[0] + b[2])), y1 = Math.max(...boxes.map(b => b[1] + b[3]));
  return [x0, y0, x1 - x0, y1 - y0];
};

// A patch of the clean (erased) skin over `rect`, visible inside soft ellipses (one per box).
async function skinPatch(clean, W, H, rect, boxes) {
  const [rx, ry, rw, rh] = rect;
  const ell = boxes.map(([x, y, w, h]) =>
    `<ellipse cx="${x - rx + w / 2}" cy="${y - ry + h / 2}" rx="${w / 2}" ry="${h / 2}" fill="#fff"/>`).join('');
  const mask = await sharp(Buffer.from(`<svg width="${rw}" height="${rh}" xmlns="http://www.w3.org/2000/svg">${ell}</svg>`))
    .blur(2.5).extractChannel(0).raw().toBuffer();
  const rgb = await sharp(clean, { raw: { width: W, height: H, channels: 3 } })
    .extract({ left: rx, top: ry, width: rw, height: rh }).raw().toBuffer();
  return sharp(rgb, { raw: { width: rw, height: rh, channels: 3 } }).joinChannel(mask, { raw: { width: rw, height: rh, channels: 1 } });
}

async function overlay(patch, rect, svgBody, file) {
  const [rx, ry, rw, rh] = rect;
  const svg = `<svg width="${rw}" height="${rh}" xmlns="http://www.w3.org/2000/svg"><g transform="translate(${-rx},${-ry})">${svgBody}</g></svg>`;
  await sharp(await patch.png().toBuffer()).composite([{ input: Buffer.from(svg) }]).png().toFile(file);
}

async function build(dir) {
  const cfg = JSON.parse(fs.readFileSync(path.join(dir, 'face.json'), 'utf8'));
  const bodyFile = path.join(dir, cfg.body ?? 'body.png');
  const { data, info } = await sharp(bodyFile).removeAlpha().raw().toBuffer({ resolveWithObject: true });
  const W = info.width, H = info.height;
  const out = path.join(dir, 'rig');
  fs.mkdirSync(out, { recursive: true });

  const clean = Buffer.from(data);
  for (const e of cfg.eyes) await eraseBox(clean, W, H, e.box);
  await eraseBox(clean, W, H, cfg.mouth.box);

  // Eyes closed: clean skin + a lid curve + a lash flick at the outer corner.
  const pad = 6;
  const grow = ([x, y, w, h]) => [x - pad, y - pad, w + 2 * pad, h + 2 * pad];
  const eyeRect = grow(union(cfg.eyes.map(e => e.box)));
  const lw = cfg.lineWidth ?? 8;
  const lids = cfg.eyes.map(({ lid: [a, c, b], flick }) =>
    `<path d="M${a} Q${c} ${b}" fill="none" stroke="${cfg.line}" stroke-width="${lw}" stroke-linecap="round"/>` +
    (flick && flick.length ? `<path d="M${flick[0]} L${flick[1]}" fill="none" stroke="${cfg.line}" stroke-width="${lw * 0.7}" stroke-linecap="round"/>` : '')
  ).join('');
  await overlay(await skinPatch(clean, W, H, eyeRect, cfg.eyes.map(e => e.box)), eyeRect, lids, path.join(out, 'eyes_closed.png'));

  // Mouths: closed smile and half-open; the wide-open mouth is the body itself.
  const m = cfg.mouth, col = m.colors;
  const mouthRect = grow(m.box);
  const mouthPatch = () => skinPatch(clean, W, H, mouthRect, [m.box]);
  await overlay(await mouthPatch(), mouthRect,
    `<path d="${m.closed}" fill="none" stroke="${col.line}" stroke-width="${m.lineWidth ?? 7}" stroke-linecap="round"/>`,
    path.join(out, 'mouth_closed.png'));
  const [tx, ty, trx, try_] = m.tongue;
  await overlay(await mouthPatch(), mouthRect,
    `<defs><clipPath id="m"><path d="${m.mid}"/></clipPath></defs>` +
    `<path d="${m.mid}" fill="${col.inside}"/>` +
    `<ellipse cx="${tx}" cy="${ty}" rx="${trx}" ry="${try_}" fill="${col.tongue}" clip-path="url(#m)"/>` +
    `<path d="${m.mid}" fill="none" stroke="${col.line}" stroke-width="4" stroke-linejoin="round"/>`,
    path.join(out, 'mouth_mid.png'));

  // A wide-open mouth, for heroes painted with a closed one.
  if (m.open) {
    const [ox, oy, orx, ory] = m.tongueOpen ?? m.tongue;
    await overlay(await mouthPatch(), mouthRect,
      `<defs><clipPath id="o"><path d="${m.open}"/></clipPath></defs>` +
      `<path d="${m.open}" fill="${col.inside}"/>` +
      `<ellipse cx="${ox}" cy="${oy}" rx="${orx}" ry="${ory}" fill="${col.tongue}" clip-path="url(#o)"/>` +
      `<path d="${m.open}" fill="none" stroke="${col.line}" stroke-width="4" stroke-linejoin="round"/>`,
      path.join(out, 'mouth_open.png'));
  }

  const rig = {
    body: [W, H],
    eyesClosed: eyeRect,
    mouthClosed: mouthRect,
    mouthMid: mouthRect,
    ...(m.open ? { mouthOpen: mouthRect } : {}),
    // Points for code (body pixels): where the face is, for a speech bubble or a tap target.
    face: union([...cfg.eyes.map(e => e.box), m.box]),
  };
  fs.writeFileSync(path.join(out, 'rig.json'), JSON.stringify(rig, null, 2));

  // Preview: open | blink | closed mouth | mid mouth, face crop, 2x.
  const face = grow(grow(grow(union([eyeRect, mouthRect]))));
  const states = [[], ['eyes_closed'], ['mouth_closed'], ['eyes_closed', 'mouth_mid'], ...(m.open ? [['mouth_open']] : [])];
  const rects = { eyes_closed: eyeRect, mouth_closed: mouthRect, mouth_mid: mouthRect, mouth_open: mouthRect };
  const fw = face[2], fh = face[3];
  const tiles = [];
  for (const s of states) {
    const full = await sharp(bodyFile).composite(s.map(n => ({ input: path.join(out, n + '.png'), left: rects[n][0], top: rects[n][1] })))
      .png().toBuffer();
    tiles.push(await sharp(full).extract({ left: face[0], top: face[1], width: fw, height: fh })
      .flatten({ background: '#f4efe6' }).png().toBuffer());
  }
  await sharp({ create: { width: fw * states.length + 8 * (states.length - 1), height: fh, channels: 3, background: '#000' } })
    .composite(tiles.map((t, i) => ({ input: t, left: i * (fw + 8), top: 0 }))).png().toFile(path.join(out, 'preview.png'));
  return out;
}

if (require.main === module) {
  const dir = process.argv[2];
  if (!dir) { console.error('usage: node face.js <character dir>'); process.exit(1); }
  build(dir).then(o => console.log('ok', o)).catch(e => { console.error(e.stack); process.exit(1); });
}
