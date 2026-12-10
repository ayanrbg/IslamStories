// Stand-in backgrounds for the simple games' lab (plan §2.16) from the existing kitchen picture, until the
// real backgrounds are drawn (stage 2): the wall (window, shelf) for the wide shot, the same wall softly
// blurred and quieter for close-ups (depth of field: the background is there but does not compete with the
// thing in the child's hands), and the table cut out of it. Left and right edges fade out, so the pieces of
// neighbouring shots blend while the camera travels between them instead of showing a hard seam.
//   node Tools/games/playbg.js
const fs = require('fs');
const path = require('path');
const sharp = require(path.join(__dirname, '../art/node_modules/sharp'));
const SRC = path.join(__dirname, '../../Assets/Resources/Games/dastarkhan/art/kitchen.jpg');
const OUT = path.join(__dirname, '../../Assets/Resources/Play/art');

/** RGB → RGBA with the alpha fading to 0 over `fade` of the width at both sides. */
async function fadeEdges(img, file, fade = 0.12) {
  const { data, info } = await img.removeAlpha().raw().toBuffer({ resolveWithObject: true });
  const { width: w, height: h } = info;
  const out = Buffer.alloc(w * h * 4);
  const f = Math.round(w * fade);
  for (let y = 0; y < h; y++)
    for (let x = 0; x < w; x++) {
      const i = y * w + x;
      const e = Math.min(x, w - 1 - x);
      const a = e >= f ? 1 : (e / f) * (e / f) * (3 - 2 * (e / f));
      out[i * 4] = data[i * 3]; out[i * 4 + 1] = data[i * 3 + 1]; out[i * 4 + 2] = data[i * 3 + 2];
      out[i * 4 + 3] = Math.round(a * 255);
    }
  await sharp(out, { raw: { width: w, height: h, channels: 4 } }).png().toFile(path.join(OUT, file));
}

(async () => {
  for (const f of ['kitchen_wall.jpg', 'kitchen_wall_soft.jpg', 'kitchen_table.jpg']) {
    const p = path.join(OUT, f);
    if (fs.existsSync(p)) fs.unlinkSync(p);
    if (fs.existsSync(p + '.meta')) fs.unlinkSync(p + '.meta');
  }
  const wall = () => sharp(SRC).extract({ left: 0, top: 0, width: 2048, height: 760 });
  await fadeEdges(wall(), 'kitchen_wall.png');
  await fadeEdges(wall().blur(9).modulate({ brightness: 1.04, saturation: 0.82 }), 'kitchen_wall_soft.png');
  await fadeEdges(sharp(SRC).extract({ left: 120, top: 845, width: 1860, height: 307 }), 'kitchen_table.png', 0.08);
  console.log('wrote kitchen_wall, kitchen_wall_soft, kitchen_table (png, soft side edges)');
})();
