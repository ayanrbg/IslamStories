// Cut a hero or prop out of a painted scene with BiRefNet (MIT, models/birefnet_lite.onnx).
// Model: https://huggingface.co/onnx-community/BiRefNet_lite-ONNX/resolve/main/onnx/model.onnx -> models/birefnet_lite.onnx; npm i in this folder.
//
//   node cutout.js <scene.png> <out.png> [x,y,w,h]
//
// The optional box (in scene pixels) limits the cut to one figure when the scene holds
// several. Writes <out.png> (RGBA, trimmed to the figure + 8 px), <out>_mask.png and
// <out>_check.png (the cut over dark and light backgrounds, to inspect the edge).
const path = require('path');
const sharp = require('sharp');
const ort = require('onnxruntime-node');

const SIZE = 1024;
const MEAN = [0.485, 0.456, 0.406], STD = [0.229, 0.224, 0.225];
let session;

async function mask(rgbBuf, w, h) {
  session ??= await ort.InferenceSession.create(path.join(__dirname, 'models/birefnet_lite.onnx'),
    { logSeverityLevel: 3 });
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

async function cut(src, out, box) {
  const meta = await sharp(src).metadata();
  const [x, y, w, h] = box ?? [0, 0, meta.width, meta.height];
  const rgb = await sharp(src).extract({ left: x, top: y, width: w, height: h }).removeAlpha().raw().toBuffer();
  const a = await mask(rgb, w, h);
  const rgba = Buffer.alloc(w * h * 4);
  for (let i = 0; i < w * h; i++) {
    rgba[i * 4] = rgb[i * 3]; rgba[i * 4 + 1] = rgb[i * 3 + 1]; rgba[i * 4 + 2] = rgb[i * 3 + 2]; rgba[i * 4 + 3] = a[i];
  }
  // Trim to the figure with a small margin.
  let x0 = w, y0 = h, x1 = -1, y1 = -1;
  for (let yy = 0; yy < h; yy++) for (let xx = 0; xx < w; xx++) if (a[yy * w + xx] > 24) {
    if (xx < x0) x0 = xx; if (xx > x1) x1 = xx; if (yy < y0) y0 = yy; if (yy > y1) y1 = yy;
  }
  if (x1 < 0) throw new Error('nothing found');
  const pad = 8;
  x0 = Math.max(0, x0 - pad); y0 = Math.max(0, y0 - pad); x1 = Math.min(w - 1, x1 + pad); y1 = Math.min(h - 1, y1 + pad);
  const tw = x1 - x0 + 1, th = y1 - y0 + 1;
  const img = sharp(rgba, { raw: { width: w, height: h, channels: 4 } }).extract({ left: x0, top: y0, width: tw, height: th });
  const png = await img.png().toBuffer();
  await sharp(png).toFile(out);
  const base = out.replace(/\.png$/i, '');
  await sharp(a, { raw: { width: w, height: h, channels: 1 } }).png().toFile(base + '_mask.png');
  // Edge check: the cut over dark and over light, side by side.
  const bgs = ['#1d1830', '#f4efe6'];
  const tiles = await Promise.all(bgs.map(bg =>
    sharp({ create: { width: tw, height: th, channels: 4, background: bg } }).composite([{ input: png }]).png().toBuffer()));
  await sharp({ create: { width: tw * 2, height: th, channels: 4, background: '#000' } })
    .composite(tiles.map((t, i) => ({ input: t, left: i * tw, top: 0 }))).png().toFile(base + '_check.png');
  return { out, box: [x + x0, y + y0, tw, th] };
}

module.exports = { cut, mask };

if (require.main === module) {
  const [src, out, box] = process.argv.slice(2);
  if (!src || !out) { console.error('usage: node cutout.js <scene.png> <out.png> [x,y,w,h]'); process.exit(1); }
  const t = Date.now();
  cut(src, out, box ? box.split(',').map(Number) : null)
    .then(r => console.log(r.out, 'box', r.box.join(','), ((Date.now() - t) / 1000).toFixed(1) + 's'))
    .catch(e => { console.error(e.message); process.exit(1); });
}
