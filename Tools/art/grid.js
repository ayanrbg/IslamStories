// A crop with a labelled pixel grid, to read coordinates for parts.json / face.json by eye.
//
//   node grid.js <in.png> <out.png> [x,y,w,h] [--zoom 2] [--step 20]
//
// Lines every `step` px (thicker and labelled every 100), drawn in image pixels, then zoomed.
// Transparent areas are shown dark, so the figure's edge is clear.
const sharp = require('sharp');

async function grid(src, dst, box, zoom = 2, step = 20) {
  const m = await sharp(src).metadata();
  const [L, T, W, H] = box ?? [0, 0, m.width, m.height];
  let g = `<svg width="${W}" height="${H}" xmlns="http://www.w3.org/2000/svg">`;
  const first = v => Math.ceil(v / step) * step;
  for (let x = first(L); x <= L + W; x += step) {
    const big = x % 100 === 0;
    g += `<line x1="${x - L}" y1="0" x2="${x - L}" y2="${H}" stroke="${big ? '#f0f' : '#0bb'}" stroke-width="${big ? 1 : 0.4}"/>`;
    if (big) g += `<text x="${x - L + 2}" y="10" font-size="10" font-family="Arial" fill="#f0f">${x}</text>`;
  }
  for (let y = first(T); y <= T + H; y += step) {
    const big = y % 100 === 0;
    g += `<line x1="0" y1="${y - T}" x2="${W}" y2="${y - T}" stroke="${big ? '#f0f' : '#0bb'}" stroke-width="${big ? 1 : 0.4}"/>`;
    if (big) g += `<text x="2" y="${y - T - 2}" font-size="10" font-family="Arial" fill="#f0f">${y}</text>`;
  }
  g += '</svg>';
  // Composite first, then zoom (sharp resizes before compositing in a single pipeline).
  const c = await sharp(src).extract({ left: L, top: T, width: W, height: H })
    .flatten({ background: '#203040' }).composite([{ input: Buffer.from(g) }]).png().toBuffer();
  await sharp(c).resize(W * zoom, H * zoom, { kernel: 'nearest' }).toFile(dst);
}

module.exports = { grid };

if (require.main === module) {
  const args = process.argv.slice(2);
  const opt = n => { const i = args.indexOf(n); return i >= 0 ? Number(args.splice(i, 2)[1]) : undefined; };
  const zoom = opt('--zoom') ?? 2, step = opt('--step') ?? 20;
  const [src, dst, box] = args;
  if (!src || !dst) { console.error('usage: node grid.js <in.png> <out.png> [x,y,w,h] [--zoom 2] [--step 20]'); process.exit(1); }
  grid(src, dst, box ? box.split(',').map(Number) : null, zoom, step).then(() => console.log(dst)).catch(e => { console.error(e.message); process.exit(1); });
}
