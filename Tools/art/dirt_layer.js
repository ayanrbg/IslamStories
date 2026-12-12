// A dirt layer that sits exactly on a clean sprite, from a Nano Banana 3 edit of that sprite's picture
// («Edit the reference image … only add mud … change nothing else»): the two pictures differ only where the dirt is.
// Those pixels of the dirty picture, inside the clean cut's outline, cropped like the game sprite → <out>.png,
// the same size as the sprite. In the game: a prop with the same x/y/w `on` the clean one; scrub + erase rubs it off,
// water (faucet/pour items) fades it.
//
//   node Tools/art/dirt_layer.js <clean.png> <clean_cut.png> <dirty.png> <game sprite.png> <out.png> [threshold=55]
//
// clean.png — the uncut Flow picture; clean_cut.png — its cutout (with <name>_cut.json: the crop rect from cutout.js);
// game sprite — the file the game draws (the cut, or the cut trimmed).
const s = require(__dirname + '/node_modules/sharp');
const fs = require('fs');

async function dirtLayer({ clean, cut, dirty, sprite, out, threshold = 55 }) {
  const [rx, ry, rw, rh] = JSON.parse(fs.readFileSync(cut.replace(/\.png$/, '.json'), 'utf8')).rect;
  const meta = await s(clean).metadata();
  const W = rw, H = rh, n = W * H;
  const a = await s(clean).removeAlpha().extract({ left: rx, top: ry, width: W, height: H }).raw().toBuffer();
  const b = await s(dirty).resize(meta.width, meta.height).removeAlpha().extract({ left: rx, top: ry, width: W, height: H }).raw().toBuffer();
  const alpha = await s(cut).ensureAlpha().extractChannel(3).raw().toBuffer();
  const one = (buf, sigma) => s(buf, { raw: { width: W, height: H, channels: 1 } }).blur(sigma).extractChannel(0).raw().toBuffer();
  const m = Buffer.alloc(n);
  for (let i = 0; i < n; i++) {
    const d = Math.abs(a[i * 3] - b[i * 3]) + Math.abs(a[i * 3 + 1] - b[i * 3 + 1]) + Math.abs(a[i * 3 + 2] - b[i * 3 + 2]);
    m[i] = d > threshold ? 255 : 0;
  }
  // the pencil-texture noise goes (blur + threshold), the dirt keeps a soft edge
  const m1 = await one(m, 2.5);
  for (let i = 0; i < n; i++) m1[i] = m1[i] > 110 ? 255 : 0;
  const m2 = await one(m1, 1.2);
  const rgba = Buffer.alloc(n * 4);
  let on = 0;
  for (let i = 0; i < n; i++) {
    rgba[i * 4] = b[i * 3]; rgba[i * 4 + 1] = b[i * 3 + 1]; rgba[i * 4 + 2] = b[i * 3 + 2];
    rgba[i * 4 + 3] = Math.round(m2[i] * alpha[i] / 255);
    if (rgba[i * 4 + 3] > 64) on++;
  }
  // the game sprite is the cut itself or the cut trimmed: the same crop
  const sm = await s(sprite).metadata();
  let left = 0, top = 0;
  if (sm.width !== W || sm.height !== H) {
    const tr = await s(cut).trim({ threshold: 1 }).toBuffer({ resolveWithObject: true });
    if (tr.info.width !== sm.width || tr.info.height !== sm.height) throw new Error(`${sprite}: ${sm.width}x${sm.height} is neither the cut nor the trimmed cut`);
    left = -tr.info.trimOffsetLeft; top = -tr.info.trimOffsetTop;
  }
  await s(rgba, { raw: { width: W, height: H, channels: 4 } }).extract({ left, top, width: sm.width, height: sm.height }).png().toFile(out);
  return { out, cover: on / n };
}

module.exports = { dirtLayer };
if (require.main === module) {
  const [clean, cut, dirty, sprite, out, t] = process.argv.slice(2);
  if (!out) { console.log('usage: node dirt_layer.js <clean.png> <clean_cut.png> <dirty.png> <game sprite.png> <out.png> [threshold]'); process.exit(1); }
  dirtLayer({ clean, cut, dirty, sprite, out, threshold: t ? +t : 55 })
    .then(r => console.log(r.out, (r.cover * 100).toFixed(1) + '% covered'))
    .catch(e => { console.error(e.message); process.exit(1); });
}
