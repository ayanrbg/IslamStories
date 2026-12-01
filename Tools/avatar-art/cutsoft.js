// Cuts a figure off a light, slightly uneven paper background (grey/cream): flood from the
// borders through light low-saturation pixels, soften the edge, crop to the figure.
// usage: node cutsoft.js in.png out.png [minLight=175] [maxSat=28] [size=512]
const sharp = require('E:/Backends/Backend-Islam-Stories/node_modules/sharp');
const [inp, out, ml, ms, sz] = process.argv.slice(2);
const minL = +(ml || 175), maxS = +(ms || 28), size = +(sz || 512);
(async () => {
  const { data, info } = await sharp(inp).ensureAlpha().raw().toBuffer({ resolveWithObject: true });
  const w = info.width, h = info.height, n = w * h;
  const paper = i => { const r = data[i*4], g = data[i*4+1], b = data[i*4+2]; const mx = Math.max(r,g,b), mn = Math.min(r,g,b); return mn > minL && mx - mn < maxS; };
  const bg = new Uint8Array(n), st = [];
  const push = i => { if (!bg[i] && paper(i)) { bg[i] = 1; st.push(i); } };
  for (let x = 0; x < w; x++) { push(x); push((h-1)*w + x); }
  for (let y = 0; y < h; y++) { push(y*w); push(y*w + w - 1); }
  while (st.length) { const i = st.pop(), x = i % w, y = (i / w) | 0;
    if (x > 0) push(i-1); if (x < w-1) push(i+1); if (y > 0) push(i-w); if (y < h-1) push(i+w); }
  let x0 = w, y0 = h, x1 = 0, y1 = 0;
  for (let i = 0; i < n; i++) {
    if (bg[i]) { // soft edge: background next to the figure keeps a little alpha
      const x = i % w, y = (i / w) | 0; let near = 0;
      for (const j of [i-1, i+1, i-w, i+w]) if (j >= 0 && j < n && !bg[j]) near = 1;
      data[i*4+3] = near ? 90 : 0;
    } else { const x = i % w, y = (i / w) | 0; if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  }
  const pad = 8;
  x0 = Math.max(0, x0 - pad); y0 = Math.max(0, y0 - pad); x1 = Math.min(w-1, x1 + pad); y1 = Math.min(h-1, y1 + pad);
  await sharp(data, { raw: { width: w, height: h, channels: 4 } })
    .extract({ left: x0, top: y0, width: x1 - x0 + 1, height: y1 - y0 + 1 })
    .resize(size, size, { fit: 'contain', background: { r: 0, g: 0, b: 0, alpha: 0 } }).png().toFile(out);
  console.log('ok', out, x0, y0, x1 - x0 + 1, y1 - y0 + 1);
})();
