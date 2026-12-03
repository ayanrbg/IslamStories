// Erase small things from a painted scene (stray people far away, a speck, a prop) with LaMa
// inpainting (Apache-2.0). Free and local — use it instead of paid edits for small areas.
// Model: https://huggingface.co/Carve/LaMa-ONNX/resolve/main/lama_fp32.onnx -> models/lama_fp32.onnx
//
//   node erase.js <in.png> <out.png> x,y,w,h [x,y,w,h ...]
//
// Each box (scene pixels) is painted over from what surrounds it. Works well for things up to
// ~10 % of the frame; a whole hero is too big (the fill goes soft) — generate a clean
// background (kbg_*) instead. Writes <out>_check.png: before | after, boxes outlined.
const path = require('path');
const sharp = require('sharp');
const ort = require('onnxruntime-node');

const S = 512;
let session;

async function eraseBox(img, W, H, [bx, by, bw, bh]) {
  session ??= await ort.InferenceSession.create(path.join(__dirname, 'models/lama_fp32.onnx'),
    { logSeverityLevel: 3, enableCpuMemArena: false });
  // Context: a square around the box, ~3x its size (at least 256 px), kept inside the image.
  const side = Math.min(Math.max(256, Math.round(Math.max(bw, bh) * 3)), W, H);
  const cx = Math.min(Math.max(0, Math.round(bx + bw / 2 - side / 2)), W - side);
  const cy = Math.min(Math.max(0, Math.round(by + bh / 2 - side / 2)), H - side);
  const crop = await sharp(img, { raw: { width: W, height: H, channels: 3 } })
    .extract({ left: cx, top: cy, width: side, height: side }).resize(S, S, { kernel: 'lanczos3' }).raw().toBuffer();
  // Mask in model space, grown by a few px so the fill covers soft edges of the object.
  const k = S / side, grow = 4;
  const mx0 = Math.max(0, Math.floor((bx - cx) * k) - grow), my0 = Math.max(0, Math.floor((by - cy) * k) - grow);
  const mx1 = Math.min(S - 1, Math.ceil((bx + bw - cx) * k) + grow), my1 = Math.min(S - 1, Math.ceil((by + bh - cy) * k) + grow);
  const image = new Float32Array(3 * S * S), mask = new Float32Array(S * S);
  for (let i = 0; i < S * S; i++) for (let c = 0; c < 3; c++) image[c * S * S + i] = crop[i * 3 + c] / 255;
  for (let y = my0; y <= my1; y++) for (let x = mx0; x <= mx1; x++) mask[y * S + x] = 1;
  const out = await session.run({
    image: new ort.Tensor('float32', image, [1, 3, S, S]),
    mask: new ort.Tensor('float32', mask, [1, 1, S, S]),
  });
  const o = out.output.data;
  let peak = 0; for (let i = 0; i < 1000; i++) peak = Math.max(peak, o[i]);
  const scale = peak > 2 ? 1 : 255; // some exports return 0..1, others 0..255
  const fill = Buffer.alloc(S * S * 3);
  for (let i = 0; i < S * S; i++) for (let c = 0; c < 3; c++) {
    const v = o[c * S * S + i] * scale; fill[i * 3 + c] = v < 0 ? 0 : v > 255 ? 255 : Math.round(v);
  }
  const back = await sharp(fill, { raw: { width: S, height: S, channels: 3 } })
    .resize(side, side, { kernel: 'lanczos3' }).raw().toBuffer();
  // Paste back only the box (+ the grow margin), feathered over 3 px so no seam shows.
  const g = Math.ceil(grow / k), f = 3;
  for (let y = Math.max(0, by - g - f); y < Math.min(H, by + bh + g + f); y++)
    for (let x = Math.max(0, bx - g - f); x < Math.min(W, bx + bw + g + f); x++) {
      const dx = Math.max(bx - g - x, x - (bx + bw - 1 + g), 0), dy = Math.max(by - g - y, y - (by + bh - 1 + g), 0);
      const t = 1 - Math.min(1, Math.max(dx, dy) / f);
      const sx = x - cx, sy = y - cy; if (sx < 0 || sy < 0 || sx >= side || sy >= side) continue;
      for (let c = 0; c < 3; c++) {
        const i = (y * W + x) * 3 + c;
        img[i] = Math.round(img[i] * (1 - t) + back[(sy * side + sx) * 3 + c] * t);
      }
    }
}

async function erase(src, out, boxes) {
  const { data, info } = await sharp(src).removeAlpha().raw().toBuffer({ resolveWithObject: true });
  const before = Buffer.from(data);
  for (const b of boxes) await eraseBox(data, info.width, info.height, b);
  await sharp(data, { raw: { width: info.width, height: info.height, channels: 3 } }).png().toFile(out);
  // Check: before | after around the boxes, outlines on "before".
  const x0 = Math.max(0, Math.min(...boxes.map(b => b[0])) - 120), y0 = Math.max(0, Math.min(...boxes.map(b => b[1])) - 120);
  const x1 = Math.min(info.width, Math.max(...boxes.map(b => b[0] + b[2])) + 120);
  const y1 = Math.min(info.height, Math.max(...boxes.map(b => b[1] + b[3])) + 120);
  const r = { left: x0, top: y0, width: x1 - x0, height: y1 - y0 };
  const svg = Buffer.from(`<svg width="${r.width}" height="${r.height}" xmlns="http://www.w3.org/2000/svg">${
    boxes.map(b => `<rect x="${b[0] - x0}" y="${b[1] - y0}" width="${b[2]}" height="${b[3]}" fill="none" stroke="#f0f" stroke-width="2"/>`).join('')}</svg>`);
  const raw = { raw: { width: info.width, height: info.height, channels: 3 } };
  const a = await sharp(await sharp(before, raw).extract(r).png().toBuffer()).composite([{ input: svg }]).png().toBuffer();
  const b = await sharp(data, raw).extract(r).png().toBuffer();
  await sharp({ create: { width: r.width * 2 + 8, height: r.height, channels: 3, background: '#000' } })
    .composite([{ input: a, left: 0, top: 0 }, { input: b, left: r.width + 8, top: 0 }])
    .png().toFile(out.replace(/\.png$/i, '') + '_check.png');
}

module.exports = { erase, eraseBox };

if (require.main === module) {
  const [src, out, ...bs] = process.argv.slice(2);
  if (!src || !out || !bs.length) { console.error('usage: node erase.js <in.png> <out.png> x,y,w,h [...]'); process.exit(1); }
  const t = Date.now();
  erase(src, out, bs.map(s => s.split(',').map(Number)))
    .then(() => console.log(out, ((Date.now() - t) / 1000).toFixed(1) + 's'))
    .catch(e => { console.error(e.message); process.exit(1); });
}
