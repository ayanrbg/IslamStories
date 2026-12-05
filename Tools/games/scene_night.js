// STAND-IN background of game 2 «Алиф-Ба»: a mosque courtyard at night with lanterns
// (plan §3, game 2), drawn in code until a generated one (gen.sh bg_*) — no credits left on
// 2026-12-05. Follows STYLE_RULES §3: no outlines, big soft round shapes, a light strip at the
// bottom where the stickers stand, nothing important near the edges.
//
//   node Tools/games/scene_night.js          → Assets/Resources/Games/letters/art/night.jpg
const path = require('path');
const sharp = require(path.join(__dirname, '../art/node_modules/sharp'));

const W = 2048, H = 1152;
const OUT = path.join(__dirname, '../../Assets/Resources/Games/letters/art/night.jpg');

// Seeded random: the same picture every run.
let seed = 7;
const rnd = () => ((seed = (seed * 16807) % 2147483647) / 2147483647);

function sky() {
  let stars = '';
  for (let i = 0; i < 70; i++) {
    const x = rnd() * W, y = rnd() * H * 0.5, r = 1.5 + rnd() * 3.5;
    stars += `<circle cx="${x}" cy="${y}" r="${r}" fill="#FFF6D8" opacity="${0.5 + rnd() * 0.5}"/>`;
  }
  // A few twinkles: soft four-point stars.
  const twinkle = (x, y, s) => `<path d="M${x} ${y - s} Q${x + s * 0.18} ${y - s * 0.18} ${x + s} ${y} Q${x + s * 0.18} ${y + s * 0.18} ${x} ${y + s} Q${x - s * 0.18} ${y + s * 0.18} ${x - s} ${y} Q${x - s * 0.18} ${y - s * 0.18} ${x} ${y - s}Z" fill="#FFF1C2"/>`;
  stars += twinkle(360, 150, 26) + twinkle(1180, 90, 20) + twinkle(1700, 300, 22) + twinkle(620, 380, 16) + twinkle(140, 420, 14);
  return `
  <defs>
    <linearGradient id="sky" x1="0" y1="0" x2="0" y2="1">
      <stop offset="0" stop-color="#25235F"/>
      <stop offset="0.45" stop-color="#3E3585"/>
      <stop offset="0.72" stop-color="#6A55A8"/>
      <stop offset="1" stop-color="#8E72BE"/>
    </linearGradient>
    <radialGradient id="lampGlow"><stop offset="0" stop-color="#FFD27A" stop-opacity="0.5"/><stop offset="1" stop-color="#FFD27A" stop-opacity="0"/></radialGradient>
    <radialGradient id="moonGlow"><stop offset="0" stop-color="#FFF0B8" stop-opacity="0.55"/><stop offset="1" stop-color="#FFF0B8" stop-opacity="0"/></radialGradient>
  </defs>
  <rect width="${W}" height="${H}" fill="url(#sky)"/>
  ${stars}
  <circle cx="1770" cy="420" r="240" fill="url(#moonGlow)"/>
  <mask id="crescent"><rect width="${W}" height="${H}" fill="#000"/><circle cx="1770" cy="420" r="95" fill="#fff"/><circle cx="1815" cy="390" r="85" fill="#000"/></mask>
  <rect width="${W}" height="${H}" fill="#FFE59A" mask="url(#crescent)"/>`;
}

function mosque() {
  // Behind the wall, in the middle: a big dome, two small ones, two minarets. Windows glow.
  const body = '#5B4AA3', far = '#6A58B0', glow = '#FFD27A';
  const minaret = (x, top) => `
    <rect x="${x - 30}" y="${top}" width="60" height="${720 - top}" rx="14" fill="${body}"/>
    <rect x="${x - 44}" y="${top + 110}" width="88" height="26" rx="12" fill="${body}"/>
    <path d="M${x - 30} ${top + 4} Q${x} ${top - 120} ${x + 30} ${top + 4}Z" fill="${body}"/>
    <rect x="${x - 9}" y="${top + 160}" width="18" height="46" rx="9" fill="${glow}" opacity="0.9"/>`;
  const arch = (x, y, w, h) => `<path d="M${x} ${y + h} V${y + w / 2} Q${x} ${y} ${x + w / 2} ${y} Q${x + w} ${y} ${x + w} ${y + w / 2} V${y + h}Z" fill="${glow}" opacity="0.92"/>`;
  return `
  <ellipse cx="760" cy="600" rx="150" ry="140" fill="${far}"/>
  <ellipse cx="1290" cy="600" rx="150" ry="140" fill="${far}"/>
  ${minaret(560, 250)}${minaret(1490, 250)}
  <rect x="700" y="520" width="650" height="220" rx="20" fill="${body}"/>
  <ellipse cx="1025" cy="520" rx="245" ry="230" fill="${body}"/>
  <rect x="1016" y="250" width="18" height="60" rx="9" fill="${body}"/>
  <circle cx="1025" cy="248" r="16" fill="${body}"/>
  ${arch(985, 560, 80, 150)}${arch(800, 590, 60, 110)}${arch(1190, 590, 60, 110)}`;
}

function courtyard() {
  // The low wall with arches, then the floor: the light strip the stickers stand on.
  let arches = '';
  for (let i = 0; i < 9; i++) {
    const x = 40 + i * 230;
    arches += `<path d="M${x + 30} 840 V770 Q${x + 30} 700 ${x + 100} 700 Q${x + 170} 700 ${x + 170} 770 V840Z" fill="#4C3F8E"/>`;
  }
  // Floor: big soft stone slabs, lighter towards the viewer.
  let tiles = '';
  for (const [row, y, h] of [[0, 848, 70], [1, 926, 96], [2, 1030, 130]])
    for (let x = -60, k = 0; x < W; x += 340, k++)
      tiles += `<rect x="${x + (row % 2 ? 170 : 0) + 6}" y="${y}" width="328" height="${h}" rx="22" fill="${k % 2 ? '#BCA9DD' : '#C3B1E2'}"/>`;
  return `
  <rect x="0" y="690" width="${W}" height="170" fill="#7462B4"/>
  ${arches}
  <rect x="0" y="680" width="${W}" height="26" rx="10" fill="#8873C4"/>
  <rect x="0" y="840" width="${W}" height="${H - 840}" fill="#A895CF"/>
  ${tiles}`;
}

function lanterns() {
  // Two garlands sagging across the top, lanterns hanging off them with warm light.
  let out = '';
  const garland = (x0, y0, x1, y1, sag, n, hue) => {
    const mx = (x0 + x1) / 2, my = Math.max(y0, y1) + sag;
    out += `<path d="M${x0} ${y0} Q${mx} ${my} ${x1} ${y1}" stroke="#9C8BDA" stroke-width="5" fill="none" opacity="0.9"/>`;
    for (let i = 1; i < n; i++) {
      const t = i / n;
      const x = (1 - t) * (1 - t) * x0 + 2 * (1 - t) * t * mx + t * t * x1;
      const y = (1 - t) * (1 - t) * y0 + 2 * (1 - t) * t * my + t * t * y1;
      const c = hue[i % hue.length], h = 54 + (i % 2) * 10;
      out += `
      <circle cx="${x}" cy="${y + 20 + h / 2}" r="${h * 1.4}" fill="url(#lampGlow)"/>
      <line x1="${x}" y1="${y}" x2="${x}" y2="${y + 18}" stroke="#9C8BDA" stroke-width="4"/>
      <rect x="${x - 15}" y="${y + 12}" width="30" height="12" rx="5" fill="#E0A63A"/>
      <path d="M${x - 22} ${y + 26} Q${x - 30} ${y + 20 + h / 2} ${x - 20} ${y + 20 + h} L${x + 20} ${y + 20 + h} Q${x + 30} ${y + 20 + h / 2} ${x + 22} ${y + 26}Z" fill="${c}"/>
      <ellipse cx="${x}" cy="${y + 22 + h / 2}" rx="8" ry="${h / 4}" fill="#FFF4CF" opacity="0.9"/>
      <rect x="${x - 12}" y="${y + 18 + h}" width="24" height="10" rx="5" fill="#E0A63A"/>`;
    }
  };
  garland(-40, 40, 1000, 70, 150, 6, ['#FFC34D', '#FF8F6B', '#FFD86B']);
  garland(1060, 70, 2090, 30, 150, 6, ['#FFD86B', '#FFC34D', '#FF8F6B']);
  return out;
}

async function main() {
  const svg = `<svg xmlns="http://www.w3.org/2000/svg" width="${W}" height="${H}">${sky()}${mosque()}${courtyard()}${lanterns()}</svg>`;
  // Soft like the steppe: a little blur, then pencil grain.
  const base = await sharp(Buffer.from(svg)).blur(2.2).raw().toBuffer({ resolveWithObject: true });
  const px = base.data, ch = base.info.channels;
  for (let i = 0; i < W * H; i++) {
    // Grain: short diagonal strokes rather than dots — a crayon texture.
    const x = i % W, y = (i / W) | 0;
    const stroke = Math.sin((x + y) * 0.9 + Math.sin(y * 0.05) * 3) * 0.5 + 0.5;
    const n = (rnd() - 0.5) * 16 + (stroke - 0.5) * 7;
    for (let c = 0; c < 3; c++) px[i * ch + c] = Math.max(0, Math.min(255, px[i * ch + c] + n));
  }
  await sharp(px, { raw: base.info }).removeAlpha().jpeg({ quality: 88 }).toFile(OUT);
  console.log('wrote', OUT);
}

main().catch(e => { console.error(e); process.exit(1); });
