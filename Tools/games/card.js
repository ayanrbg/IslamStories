// Home card for a word game: the game's scene with its drawn stickers standing in it.
//
//   node Tools/games/card.js animals
//
// Reads Assets/Resources/Games/<id>/game.json and art/, writes
// Assets/UI/Lessons/Art/card_game_<id>.png (880×640, the home tile's 2× size).
// Layout per game below: which stickers, where (fractions of the card), how tall.
const path = require('path');
const sharp = require(path.join(__dirname, '../art/node_modules/sharp'));

const ROOT = path.join(__dirname, '../..');
const W = 880, H = 640;

const LAYOUTS = {
  animals: {
    // Background crop: the left part of the steppe with the yurt and the meadow.
    crop: { left: 380, top: 280, width: 1199, height: 872 },
    stickers: [
      { id: 'elephant', x: 0.26, y: 0.73, h: 0.48 },
      { id: 'cow', x: 0.67, y: 0.83, h: 0.58 },
      { id: 'bee', x: 0.82, y: 0.27, h: 0.24, flip: true },
    ],
  },
  dastarkhan: {
    // The cloth in front of the cushions; food on it.
    crop: { left: 420, top: 350, width: 1100, height: 800 },
    stickers: [
      { id: 'bread', x: 0.24, y: 0.86, h: 0.36 },
      { id: 'dates', x: 0.52, y: 0.92, h: 0.34 },
      { id: 'milk', x: 0.79, y: 0.9, h: 0.42 },
    ],
  },
  aswat: {
    // The steppe; a sheep peeks out from behind the haystack, the horse and the rooster beside it.
    crop: { left: 380, top: 280, width: 1199, height: 872 },
    stickers: [
      { id: "sheep", x: 0.56, y: 0.7, h: 0.32, flip: true },
      { id: "hay", x: 0.5, y: 0.93, h: 0.42 },
      { id: "horse", x: 0.15, y: 0.9, h: 0.56 },
      { id: "rooster", x: 0.84, y: 0.92, h: 0.4, flip: true },
    ],
  },
  tahara: {
    // The tiled wall and the floor; the kumgan in its basin, soap and a towel on the floor.
    crop: { left: 120, top: 330, width: 1100, height: 800 },
    stickers: [
      { id: 'kumgan', x: 0.3, y: 0.8, h: 0.52 },
      { id: 'basin', x: 0.3, y: 0.92, h: 0.24 },
      { id: 'soap', x: 0.6, y: 0.92, h: 0.17 },
      { id: 'towel', x: 0.82, y: 0.92, h: 0.27 },
    ],
  },
  letters: {
    // The mosque and its lit door, the courtyard floor below.
    crop: { left: 420, top: 330, width: 1100, height: 800 },
    stickers: [
      // Right to left, as Arabic is read: ا then ب, the duckling of ب last.
      { id: 'alif', x: 0.8, y: 0.84, h: 0.5 },
      { id: 'ba', x: 0.52, y: 0.9, h: 0.36 },
      { id: 'duck', x: 0.2, y: 0.88, h: 0.42, flip: true },
    ],
  },
};

async function main() {
  const id = process.argv[2] || 'animals';
  const layout = LAYOUTS[id];
  if (!layout) throw new Error('no layout for ' + id);
  const dir = path.join(ROOT, 'Assets/Resources/Games', id, 'art');
  const game = require(path.join(ROOT, 'Assets/Resources/Games', id, 'game.json'));
  const bg = await sharp(path.join(dir, game.scene + '.jpg'))
    .extract(layout.crop).resize(W, H).toBuffer();

  const layers = [];
  for (const s of layout.stickers) {
    let img = sharp(path.join(dir, s.id + '.png')).trim();
    const h = Math.round(H * s.h);
    img = img.resize({ height: h });
    if (s.flip) img = img.flop();
    const buf = await img.png().toBuffer();
    const meta = await sharp(buf).metadata();
    // x is the sticker's centre, y its feet.
    const left = Math.round(W * s.x - meta.width / 2);
    const top = Math.round(H * s.y - meta.height);
    // A soft shadow under the feet keeps the sticker on the ground.
    if (s.y > 0.6) {
      const sw = Math.round(meta.width * 0.8), sh = Math.round(meta.width * 0.12);
      const shadow = Buffer.from(`<svg width="${sw}" height="${sh}"><ellipse cx="${sw / 2}" cy="${sh / 2}" rx="${sw / 2}" ry="${sh / 2}" fill="rgba(40,60,20,0.25)"/></svg>`);
      layers.push({ input: await sharp(shadow).blur(6).png().toBuffer(), left: Math.round(W * s.x - sw / 2), top: Math.round(H * s.y - sh / 2) });
    }
    layers.push({ input: buf, left, top });
  }
  const out = path.join(ROOT, 'Assets/UI/Lessons/Art', `card_game_${id}.png`);
  await sharp(bg).composite(layers).png().toFile(out);
  console.log('wrote', out);
}

main().catch(e => { console.error(e); process.exit(1); });
