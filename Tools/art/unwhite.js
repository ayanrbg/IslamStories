// Turn the white of a drawing on white into transparency — for see-through things (soap bubble,
// glass, steam) where a cutout would keep the white inside the outline.
//
//   node unwhite.js <in.png> <out.png> [--gain 1.6]
//
// alpha = how far the pixel is from white (by its lightest channel's distance), times gain, capped
// at 1; the colour is "un-blended" from white so a pale-blue rim stays pale blue over any background.
// The result is trimmed to the visible pixels + 8 px. Writes <out>_check.png (over dark and magenta).
const sharp = require('sharp');
const path = require('path');

(async () => {
  const args = process.argv.slice(2);
  const [inp, out] = args.filter(a => !a.startsWith('--'));
  const gi = args.indexOf('--gain');
  const gain = gi >= 0 ? +args[gi + 1] : 1.6;
  const { data, info } = await sharp(inp).removeAlpha().raw().toBuffer({ resolveWithObject: true });
  const W = info.width, H = info.height;
  const o = Buffer.alloc(W * H * 4);
  let x0 = W, y0 = H, x1 = -1, y1 = -1;
  for (let i = 0; i < W * H; i++) {
    const r = data[i * 3], g = data[i * 3 + 1], b = data[i * 3 + 2];
    const d = 255 - Math.min(r, g, b);                 // 0 = pure white
    let a = Math.min(1, (d / 255) * gain * 1.0);
    if (d < 6) a = 0;                                  // paper noise
    const un = c => a > 0 ? Math.max(0, Math.min(255, Math.round((c - 255 * (1 - a)) / a))) : 0;
    o[i * 4] = un(r); o[i * 4 + 1] = un(g); o[i * 4 + 2] = un(b); o[i * 4 + 3] = Math.round(a * 255);
    if (a > 0.04) { const x = i % W, y = (i / W) | 0; if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  }
  const pad = 8;
  const left = Math.max(0, x0 - pad), top = Math.max(0, y0 - pad);
  const width = Math.min(W, x1 + pad + 1) - left, height = Math.min(H, y1 + pad + 1) - top;
  const img = sharp(o, { raw: { width: W, height: H, channels: 4 } }).extract({ left, top, width, height });
  await img.clone().png().toFile(out);
  const cut = await img.clone().png().toBuffer();
  await sharp({ create: { width: width * 2, height, channels: 3, background: '#ff00ff' } })
    .composite([
      { input: { create: { width, height, channels: 3, background: '#1d1733' } }, left: 0, top: 0 },
      { input: cut, left: 0, top: 0 }, { input: cut, left: width, top: 0 },
    ]).png().toFile(out.replace(/\.png$/, '_check.png'));
  console.log(`${path.basename(out)}  ${width}x${height}`);
})();
