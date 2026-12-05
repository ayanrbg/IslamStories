// Home cards of the games that are not made yet (rows «скоро» on the home, plan §2.3): each is
// put together from art we already have — an approved background and approved stickers — so the
// home shows what the app will hold without new generations. Placeholders until the real game.
//
//   node Tools/games/soon.js            every card in LAYOUTS
//   node Tools/games/soon.js fatiha     one card
//
// Writes Assets/Resources/Coming/art/<id>.jpg (880×640, the home tile's 2× size). The rows, titles
// and «what it will be» texts are in Assets/Resources/Coming/coming.json.
const path = require('path');
const sharp = require(path.join(__dirname, '../art/node_modules/sharp'));

const ROOT = path.join(__dirname, '../..');
const W = 880, H = 640;
const A = 'Design/StyleGuide/approved/';
const U = 'Assets/UI/Lessons/Art/';
const G = 'Assets/Resources/Games/';

// bg: a picture (cover-cropped to the card; focus 0..1 picks the part) or a colour.
// stickers: x — centre, y — feet, h — height (parts of the card).
const LAYOUTS = {
  family_words: { bg: A + 'family_scene.jpg', focus: 0.5 },
  memory: { bg: '#CDBFF5', memory: true },
  helping: {
    bg: A + 'bg_steppe.jpg', focus: 0.3,
    stickers: [{ f: U + 'tree_full.png', x: 0.6, y: 0.95, h: 0.9 }, { f: A + 'people/girl.png', x: 0.22, y: 0.95, h: 0.62 }],
  },
  fatiha: { bg: A + 'bg_mosque_night.jpg', focus: 0.5 },
  ikhlas: { bg: A + 'bg_mosque_night.jpg', focus: 0.05, zoom: 1.35 },
  falaq: { bg: A + 'bg_mosque_night.jpg', focus: 0.95, zoom: 1.35 },
  nas: { bg: A + 'bg_mosque_night.jpg', focus: 0.3, zoom: 1.8 },
  kawthar: { bg: A + 'bg_mosque_night.jpg', focus: 0.75, zoom: 1.8 },
  colors: {
    bg: '#FFF4DC',
    stickers: [
      { f: G + 'letters/art/apple.png', x: 0.18, y: 0.78, h: 0.36 },
      { f: A + 'animals/duck.png', x: 0.42, y: 0.8, h: 0.42 },
      { f: G + 'tahara/art/towel.png', x: 0.66, y: 0.8, h: 0.3 },
      { f: U + 'leaf_green.png', x: 0.86, y: 0.78, h: 0.34 },
    ],
  },
  numbers: {
    bg: A + 'bg_steppe.jpg', focus: 0.5,
    stickers: [
      { f: A + 'animals/duck.png', x: 0.2, y: 0.92, h: 0.3 },
      { f: A + 'animals/duck.png', x: 0.4, y: 0.94, h: 0.3 },
      { f: A + 'animals/duck.png', x: 0.6, y: 0.92, h: 0.3 },
      { f: A + 'animals/sheep.png', x: 0.82, y: 0.95, h: 0.36, flip: true },
    ],
  },
  fruits: {
    bg: G + 'dastarkhan/art/kitchen.jpg', focus: 0.5,
    stickers: [
      { f: G + 'dastarkhan/art/dates.png', x: 0.38, y: 0.9, h: 0.34 },
      { f: G + 'dastarkhan/art/apple.png', x: 0.64, y: 0.9, h: 0.32 },
    ],
  },
  greetings: {
    bg: G + 'dastarkhan/art/room.jpg', focus: 0.5,
    stickers: [{ f: A + 'people/mom.png', x: 0.34, y: 0.98, h: 0.82 }, { f: A + 'people/girl.png', x: 0.66, y: 0.98, h: 0.6, flip: true }],
  },
  salam_guests: { bg: U + 'story_salam.jpg', focus: 0.5 },
  bedtime: {
    bg: G + 'letters/art/night.jpg', focus: 0.5,
    stickers: [{ f: A + 'people/girl.png', x: 0.3, y: 0.97, h: 0.6 }],
  },
  sneeze: {
    bg: G + 'dastarkhan/art/room.jpg', focus: 0.5,
    stickers: [{ f: A + 'people/boy.png', x: 0.5, y: 0.97, h: 0.68 }],
  },
  share: { bg: U + 'cover_shukr.jpg', focus: 0.5 },
  kindness_animals: {
    bg: A + 'bg_steppe.jpg', focus: 0.6,
    stickers: [
      { f: A + 'people/girl.png', x: 0.24, y: 0.96, h: 0.62 },
      { f: A + 'animals/cat.png', x: 0.55, y: 0.95, h: 0.3 },
      { f: A + 'animals/duck.png', x: 0.8, y: 0.95, h: 0.3, flip: true },
    ],
  },
  adhan: { bg: A + 'bg_mosque_night.jpg', focus: 0.5, zoom: 1.4 },
  wudu: {
    bg: G + 'tahara/art/bathroom.jpg', focus: 0.5,
    stickers: [
      { f: G + 'tahara/art/basin.png', x: 0.38, y: 0.96, h: 0.2 },
      { f: G + 'tahara/art/kumgan.png', x: 0.38, y: 0.86, h: 0.5 },
      { f: G + 'tahara/art/towel.png', x: 0.72, y: 0.95, h: 0.28 },
    ],
  },
  salah: {
    bg: A + 'bg_mosque_night.jpg', focus: 0.5,
    stickers: [{ f: A + 'people/dad.png', x: 0.36, y: 0.98, h: 0.8 }, { f: A + 'people/boy.png', x: 0.66, y: 0.98, h: 0.56 }],
  },
  ramadan: {
    bg: A + 'bg_mosque_night.jpg', focus: 0.7,
    stickers: [
      { f: G + 'dastarkhan/art/dates.png', x: 0.36, y: 0.92, h: 0.32 },
      { f: G + 'dastarkhan/art/milk.png', x: 0.62, y: 0.92, h: 0.4 },
    ],
  },
  eid_fitr: {
    bg: A + 'family_scene.jpg', focus: 0.9, zoom: 1.3,
  },
  eid_adha: {
    bg: A + 'bg_steppe.jpg', focus: 0.45,
    stickers: [{ f: A + 'people/dad.png', x: 0.3, y: 0.97, h: 0.74 }, { f: A + 'animals/sheep.png', x: 0.66, y: 0.95, h: 0.4, flip: true }],
  },
};

async function background(l) {
  if (l.bg.startsWith('#')) return sharp({ create: { width: W, height: H, channels: 3, background: l.bg } }).png().toBuffer();
  const img = sharp(path.join(ROOT, l.bg));
  const m = await img.metadata();
  // Cover the card, optionally zoomed in; focus slides the window along the long side.
  const scale = Math.max(W / m.width, H / m.height) * (l.zoom || 1);
  const sw = Math.round(m.width * scale), sh = Math.round(m.height * scale);
  const left = Math.round((sw - W) * (l.focus ?? 0.5));
  const top = Math.round((sh - H) * (l.zoom ? 0.6 : 0.5));
  return img.resize(sw, sh).extract({ left, top, width: W, height: H }).png().toBuffer();
}

/** Memory cards: four backs and two open ones with mom and dad. */
async function memory() {
  const cw = 200, ch = 250, gap = 36;
  const x0 = (W - (cw * 3 + gap * 2)) / 2, y0 = (H - (ch * 2 + gap)) / 2;
  const open = { 1: A + 'people/mom.png', 5: A + 'people/dad.png' };
  let svg = `<svg width="${W}" height="${H}" xmlns="http://www.w3.org/2000/svg">`;
  const layers = [];
  for (let i = 0; i < 6; i++) {
    const x = x0 + (i % 3) * (cw + gap), y = y0 + Math.floor(i / 3) * (ch + gap);
    const face = open[i] ? '#FFFFFF' : '#8C79D6';
    svg += `<rect x="${x}" y="${y}" width="${cw}" height="${ch}" rx="30" fill="${face}" stroke="#2E2A4A" stroke-width="8"/>`;
    if (!open[i]) svg += `<circle cx="${x + cw / 2}" cy="${y + ch / 2}" r="46" fill="#B9A3F5"/><text x="${x + cw / 2}" y="${y + ch / 2 + 24}" font-size="70" font-family="Arial" font-weight="bold" fill="#FFFFFF" text-anchor="middle">?</text>`;
    else {
      const b = await sharp(path.join(ROOT, open[i])).trim().resize({ height: ch - 40 }).png().toBuffer();
      const mm = await sharp(b).metadata();
      layers.push({ input: b, left: Math.round(x + (cw - mm.width) / 2), top: Math.round(y + 20) });
    }
  }
  svg += '</svg>';
  return { svg: Buffer.from(svg), layers };
}

async function make(id) {
  const l = LAYOUTS[id];
  const layers = [];
  if (l.memory) {
    const m = await memory();
    layers.push({ input: m.svg, left: 0, top: 0 }, ...m.layers);
  }
  for (const s of l.stickers || []) {
    let img = sharp(path.join(ROOT, s.f)).trim().resize({ height: Math.round(H * s.h) });
    if (s.flip) img = img.flop();
    const buf = await img.png().toBuffer();
    const meta = await sharp(buf).metadata();
    layers.push({ input: buf, left: Math.round(W * s.x - meta.width / 2), top: Math.round(H * s.y - meta.height) });
  }
  const out = path.join(ROOT, 'Assets/Resources/Coming/art', id + '.jpg');
  require('fs').mkdirSync(path.dirname(out), { recursive: true });
  await sharp(await background(l)).composite(layers).jpeg({ quality: 88 }).toFile(out);
  console.log('wrote', path.relative(ROOT, out));
}

(async () => {
  const ids = process.argv.slice(2);
  for (const id of ids.length ? ids : Object.keys(LAYOUTS)) await make(id);
})().catch(e => { console.error(e); process.exit(1); });
