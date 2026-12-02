// outer contour of the cow (for the trace screen) -> cut/cow_contour.json, points normalised to the image
const sharp = require('C:/Users/1/AppData/Roaming/npm/node_modules/sharp'), fs = require('fs');
(async () => {
  const W = 360;
  const { data, info } = await sharp('cut/cow_01.png').resize(W).ensureAlpha().raw().toBuffer({ resolveWithObject: true });
  const w = info.width, h = info.height, m = new Uint8Array(w * h);
  for (let i = 0; i < w * h; i++) { const r = data[i * 4], g = data[i * 4 + 1], b = data[i * 4 + 2], a = data[i * 4 + 3], L = .3 * r + .59 * g + .11 * b;
    m[i] = a > 100 && !(b > r + 6 && L > 170) ? 1 : 0; }
  const on = (x, y) => x >= 0 && y >= 0 && x < w && y < h && m[y * w + x];
  let sx = -1, sy = -1; for (let y = 0; y < h && sx < 0; y++) for (let x = 0; x < w; x++) if (on(x, y)) { sx = x; sy = y; break; }
  const D = [[1, 0], [1, 1], [0, 1], [-1, 1], [-1, 0], [-1, -1], [0, -1], [1, -1]];
  const pts = [[sx, sy]]; let x = sx, y = sy, d = 7;
  for (let k = 0; k < 20000; k++) {
    let found = false;
    for (let j = 0; j < 8; j++) { const nd = (d + 6 + j) % 8, nx = x + D[nd][0], ny = y + D[nd][1]; if (on(nx, ny)) { x = nx; y = ny; d = nd; found = true; break; } }
    if (!found || (x === sx && y === sy)) break; pts.push([x, y]);
  }
  const sm = pts.map((_, i) => { let ax = 0, ay = 0; for (let j = -3; j <= 3; j++) { const p = pts[(i + j + pts.length) % pts.length]; ax += p[0]; ay += p[1]; } return [ax / 7 / w, ay / 7 / h]; }).filter((_, i) => i % 3 === 0);
  fs.writeFileSync('cut/cow_contour.json', JSON.stringify(sm.map(p => p.map(v => +v.toFixed(4)))));
  console.log(pts.length, sm.length);
})();
