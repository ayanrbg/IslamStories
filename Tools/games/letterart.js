// Letter stickers of game 2 «Алиф-Ба»: each letter as a sticker in the house style
// (STYLE_RULES §2) — a flat bright fill with coloured-pencil hatching, an even dark outline.
// No faces: these are the letters of the Quran.
//
//   node Tools/games/letterart.js [game]     default: letters
//
// For every item with a "letter" in Assets/Resources/Games/<game>/game.json writes
// art/<item>.png: a square sticker, the glyph centred, the same box for every letter so they
// line up in cards and scenes. Colour by item id below (palette of DesignKit).
const fs = require('fs');
const path = require('path');
const opentype = require(path.join(__dirname, 'node_modules/opentype.js'));
const sharp = require(path.join(__dirname, '../art/node_modules/sharp'));

const ROOT = path.join(__dirname, '../..');
const FONT = path.join(ROOT, 'Assets/Fonts/NotoNaskhArabic-Bold.ttf');
const S = 720;          // the sticker box
const FIT = 0.8;        // the glyph's longer side in the box
const OUTLINE = '#2a211c';
const LINE = 24;        // outline width (half of it shows outside the fill)

// Fill and the two hatching shades (lighter, darker) per letter.
const COLOURS = {
  alif: ['#E8577E', '#F27D9C', '#C93F66'],
  ba: ['#3F95E0', '#6FB2EC', '#2D79C2'],
  ta: ['#2BAE84', '#5CC9A2', '#1F8E6B'],
  tha: ['#F59A30', '#FBB75E', '#D97F1C'],
};
const DEFAULT = ['#8B6BD9', '#A88CE6', '#6E50BD'];

let seed = 11;
const rnd = () => ((seed = (seed * 16807) % 2147483647) / 2147483647);

function hatching(light, dark) {
  // Diagonal pencil strokes over the whole box, slightly uneven, as in the drawn stickers.
  let out = '';
  for (let k = -S; k < S * 2; k += 9) {
    const c = rnd() < 0.55 ? light : dark;
    const w = 2 + rnd() * 3, o = 0.18 + rnd() * 0.22;
    const j = (rnd() - 0.5) * 14;
    out += `<line x1="${k + j}" y1="${-10}" x2="${k - S * 0.7 + j}" y2="${S + 10}" stroke="${c}" stroke-width="${w.toFixed(1)}" opacity="${o.toFixed(2)}" stroke-linecap="round"/>`;
  }
  return out;
}

async function sticker(ch, colours, file) {
  const font = opentype.loadSync(FONT);
  const g = font.charToGlyph(ch);
  const bb = g.getPath(0, 0, 1000).getBoundingBox();
  const w = bb.x2 - bb.x1, h = bb.y2 - bb.y1;
  const k = (S * FIT) / Math.max(w, h);
  const ox = (S - w * k) / 2 - bb.x1 * k, oy = (S - h * k) / 2 - bb.y1 * k;
  const d = g.getPath(ox, oy, 1000 * k).toPathData(2);
  const [fill, light, dark] = colours;
  const svg = `<svg xmlns="http://www.w3.org/2000/svg" width="${S}" height="${S}">
    <defs><clipPath id="g"><path d="${d}"/></clipPath></defs>
    <path d="${d}" fill="${OUTLINE}" stroke="${OUTLINE}" stroke-width="${LINE}" stroke-linejoin="round"/>
    <path d="${d}" fill="${fill}"/>
    <g clip-path="url(#g)">${hatching(light, dark)}</g>
  </svg>`;
  await sharp(Buffer.from(svg)).png().toFile(file);
}

(async () => {
  const id = process.argv[2] || 'letters';
  const dir = path.join(ROOT, 'Assets/Resources/Games', id);
  const game = JSON.parse(fs.readFileSync(path.join(dir, 'game.json'), 'utf8'));
  for (const item of game.items) {
    if (!item.letter) continue;
    const file = path.join(dir, 'art', item.id + '.png');
    await sticker(item.letter, COLOURS[item.id] || DEFAULT, file);
    console.log('wrote', path.relative(ROOT, file));
  }
})().catch(e => { console.error(e); process.exit(1); });
