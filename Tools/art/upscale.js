// Upscale a painted background or a cut-out layer with Real-ESRGAN General x4v3 (BSD-3),
// the Qualcomm AI Hub ONNX build (fixed 128x128 tiles):
// https://qaihub-public-assets.s3.us-west-2.amazonaws.com/qai-hub-models/models/real_esrgan_general_x4v3/releases/v0.68.0/real_esrgan_general_x4v3-onnx-float.zip
// -> unzip; put real_esrgan_general_x4v3.onnx + .data into models/esrgan/.
//
//   node upscale.js <in.png> <out.png> [--width N | --scale K]     (default --scale 2)
//
// The network always makes x4; the result is then resized down to the asked size with
// Lanczos, which keeps brush texture crisp. Layers with alpha: colour goes through the
// network (transparent pixels are first filled with the nearest figure colour, so no old
// background bleeds into the edge), alpha is resized with Lanczos.
const path = require('path');
const sharp = require('sharp');
const ort = require('onnxruntime-node');
const { spread } = require('./cutout');

const T = 128, PAD = 10, X = 4;
let session;

async function x4(rgb, W, H) {
  session ??= await ort.InferenceSession.create(path.join(__dirname, 'models/esrgan/real_esrgan_general_x4v3.onnx'),
    { logSeverityLevel: 3 });
  if (W < T || H < T) throw new Error(`image must be at least ${T}x${T}`);
  const out = Buffer.alloc(W * X * H * X * 3);
  const starts = n => { const s = []; for (let p = 0; ; p += T - 2 * PAD) { s.push(Math.min(p, n - T)); if (p + T >= n) break; } return s; };
  const xs = starts(W), ys = starts(H);
  const inp = new Float32Array(3 * T * T);
  for (const ty of ys) for (const tx of xs) {
    for (let y = 0; y < T; y++) for (let x = 0; x < T; x++) {
      const s = ((ty + y) * W + tx + x) * 3;
      for (let c = 0; c < 3; c++) inp[c * T * T + y * T + x] = rgb[s + c] / 255;
    }
    const res = await session.run({ image: new ort.Tensor('float32', inp, [1, 3, T, T]) });
    const o = res[session.outputNames[0]].data, OT = T * X;
    // Keep the tile's centre; the PAD border is only context (except at the image edge).
    const l = tx === 0 ? 0 : PAD, t = ty === 0 ? 0 : PAD;
    const r = tx + T === W ? T : T - PAD, b = ty + T === H ? T : T - PAD;
    for (let y = t * X; y < b * X; y++) for (let x = l * X; x < r * X; x++) {
      const d = ((ty * X + y) * W * X + tx * X + x) * 3;
      for (let c = 0; c < 3; c++) {
        const v = o[c * OT * OT + y * OT + x] * 255;
        out[d + c] = v < 0 ? 0 : v > 255 ? 255 : Math.round(v);
      }
    }
  }
  return out;
}

async function upscale(src, dst, { width, scale = 2 } = {}) {
  const { data, info } = await sharp(src).ensureAlpha().raw().toBuffer({ resolveWithObject: true });
  const W = info.width, H = info.height;
  const rgb = Buffer.alloc(W * H * 3), alpha = Buffer.alloc(W * H);
  let hasAlpha = false;
  for (let i = 0; i < W * H; i++) {
    rgb[i * 3] = data[i * 4]; rgb[i * 3 + 1] = data[i * 4 + 1]; rgb[i * 3 + 2] = data[i * 4 + 2];
    alpha[i] = data[i * 4 + 3]; if (alpha[i] < 255) hasAlpha = true;
  }
  if (hasAlpha) { // fill see-through pixels with the nearest solid colour
    const seed = alpha.map(a => (a >= 200 ? 1 : 0));
    const { col, known } = spread(rgb, seed, W, H, 24);
    for (let i = 0; i < W * H; i++) if (alpha[i] < 200 && known[i])
      for (let c = 0; c < 3; c++) rgb[i * 3 + c] = Math.round(col[i * 3 + c]);
  }
  const big = await x4(rgb, W, H);
  const outW = width ?? Math.round(W * scale), outH = Math.round(H * outW / W);
  let img = sharp(big, { raw: { width: W * X, height: H * X, channels: 3 } }).resize(outW, outH, { kernel: 'lanczos3' });
  if (hasAlpha) {
    const a = await sharp(alpha, { raw: { width: W, height: H, channels: 1 } })
      .resize(outW, outH, { kernel: 'lanczos3' }).extractChannel(0).raw().toBuffer();
    img = sharp(await img.raw().toBuffer(), { raw: { width: outW, height: outH, channels: 3 } }).joinChannel(a, { raw: { width: outW, height: outH, channels: 1 } });
  }
  await img.png({ compressionLevel: 9 }).toFile(dst);
  return { width: outW, height: outH, hasAlpha };
}

module.exports = { upscale };

if (require.main === module) {
  const args = process.argv.slice(2);
  const opt = n => { const i = args.indexOf(n); return i >= 0 ? Number(args.splice(i, 2)[1]) : undefined; };
  const width = opt('--width'), scale = opt('--scale');
  const [src, dst] = args;
  if (!src || !dst) { console.error('usage: node upscale.js <in.png> <out.png> [--width N | --scale K]'); process.exit(1); }
  const t = Date.now();
  upscale(src, dst, { width, scale })
    .then(r => console.log(`${dst}  ${r.width}x${r.height}${r.hasAlpha ? ' rgba' : ''}  ${((Date.now() - t) / 1000).toFixed(1)}s`))
    .catch(e => { console.error(e.message); process.exit(1); });
}
