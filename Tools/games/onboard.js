// Pictures of the new onboarding (plan §2.10): the left column of each page, put together from
// art we already have (approved backgrounds and stickers), like the «скоро» cards (soon.js).
// Pages with the child have two variants, _girl and _boy, picked by the child's gender.
//
//   node Tools/games/onboard.js           every picture
//   node Tools/games/onboard.js plan      one (both variants when it has the child)
//
// Writes Assets/Resources/Onboarding/art/<id>.jpg, 1000×1100: the column is taller than wide on
// iPad and nearly square on a long phone, so keep what matters in the middle.
const path = require('path');
const sharp = require(path.join(__dirname, '../art/node_modules/sharp'));

const ROOT = path.join(__dirname, '../..');
const W = 1000, H = 1100;
const A = 'Design/StyleGuide/approved/';
const U = 'Assets/UI/Lessons/Art/';
const G = 'Assets/Resources/Games/';
const KID = '{kid}'; // girl or boy

// bg: picture (cover-cropped; focus 0..1 along the long side, zoom) or colour.
// stickers: x — centre, y — feet, h — height (parts of the picture), flip.
const LAYOUTS = {
  kid: { bg: A + 'bg_steppe.jpg', focus: 0.35, stickers: [
    { f: U + 'tree_full.png', x: 0.72, y: 0.86, h: 0.62 },
    { f: A + 'people/' + KID + '.png', x: 0.4, y: 0.94, h: 0.56 }] },
  knows: { bg: A + 'bg_steppe.jpg', focus: 0.6, stickers: [
    { f: A + 'animals/bee.png', x: 0.7, y: 0.42, h: 0.16 },
    { f: A + 'animals/elephant.png', x: 0.66, y: 0.9, h: 0.36, flip: true },
    { f: A + 'animals/cow.png', x: 0.32, y: 0.94, h: 0.3 }] },
  bismillah: { bg: U + 'cover_bismillah.jpg', focus: 0.3 },
  salam: { bg: U + 'cover_salam.jpg', focus: 0.5 },
  letters: { bg: G + 'letters/art/night.jpg', focus: 0.5, stickers: [
    { f: A + 'letters/alif.png', x: 0.78, y: 0.9, h: 0.36 },
    { f: A + 'letters/ba.png', x: 0.5, y: 0.92, h: 0.26 },
    { f: A + 'letters/ta.png', x: 0.22, y: 0.9, h: 0.26 }] },
  fatiha: { bg: A + 'bg_mosque_night.jpg', focus: 0.5 },
  wudu: { bg: G + 'tahara/art/bathroom.jpg', focus: 0.5, stickers: [
    { f: G + 'tahara/art/basin.png', x: 0.45, y: 0.95, h: 0.16 },
    { f: G + 'tahara/art/kumgan.png', x: 0.45, y: 0.86, h: 0.4 },
    { f: G + 'tahara/art/towel.png', x: 0.8, y: 0.94, h: 0.22 }] },
  prophets: { bg: A + 'bg_steppe.jpg', focus: 0.8, stickers: [
    { f: A + 'animals/camel.png', x: 0.55, y: 0.9, h: 0.5 },
    { f: A + 'animals/sheep.png', x: 0.26, y: 0.95, h: 0.22 }] },
  five_min: { bg: A + 'bg_steppe.jpg', focus: 0.15, stickers: [
    { f: A + 'people/mom.png', x: 0.34, y: 0.95, h: 0.66 },
    { f: A + 'people/' + KID + '.png', x: 0.68, y: 0.96, h: 0.46, flip: true }] },
  goals: { bg: U + 'cover_shukr.jpg', focus: 0.35 },
  minutes: { bg: A + 'bg_steppe.jpg', focus: 0.9, stickers: [
    { f: A + 'animals/rooster.png', x: 0.62, y: 0.92, h: 0.4 },
    { f: A + 'animals/cat.png', x: 0.26, y: 0.95, h: 0.22 }] },
  plan: { bg: A + 'bg_steppe.jpg', focus: 0.5, stickers: [
    { f: U + 'tree_full.png', x: 0.5, y: 0.8, h: 0.7 },
    { f: A + 'people/' + KID + '.png', x: 0.24, y: 0.96, h: 0.44 }] },
  hero: { bg: '#DDF3E6', stickers: [
    { f: A + 'people/mom.png', x: 0.3, y: 0.92, h: 0.62 },
    { f: A + 'people/' + KID + '.png', x: 0.66, y: 0.94, h: 0.5, flip: true }] },
  permissions: { bg: G + 'dastarkhan/art/room.jpg', focus: 0.5, stickers: [
    { f: A + 'people/dad.png', x: 0.32, y: 0.97, h: 0.7 },
    { f: A + 'people/' + KID + '.png', x: 0.68, y: 0.97, h: 0.48, flip: true }] },
  reminders: { bg: G + 'letters/art/night.jpg', focus: 0.3, stickers: [
    { f: A + 'people/' + KID + '.png', x: 0.5, y: 0.95, h: 0.5 }] },
  paywall: { bg: A + 'bg_steppe.jpg', focus: 0.5, stickers: [
    { f: A + 'people/grandpa.png', x: 0.14, y: 0.8, h: 0.4 },
    { f: A + 'people/grandma.png', x: 0.38, y: 0.8, h: 0.38 },
    { f: A + 'people/dad.png', x: 0.62, y: 0.8, h: 0.42 },
    { f: A + 'people/mom.png', x: 0.86, y: 0.8, h: 0.4, flip: true },
    { f: A + 'people/girl.png', x: 0.34, y: 0.97, h: 0.3 },
    { f: A + 'people/boy.png', x: 0.66, y: 0.97, h: 0.3, flip: true }] },
};

async function background(l) {
  if (l.bg.startsWith('#')) return sharp({ create: { width: W, height: H, channels: 3, background: l.bg } }).png().toBuffer();
  const img = sharp(path.join(ROOT, l.bg));
  const m = await img.metadata();
  const scale = Math.max(W / m.width, H / m.height) * (l.zoom || 1);
  const sw = Math.round(m.width * scale), sh = Math.round(m.height * scale);
  const left = Math.round((sw - W) * (l.focus ?? 0.5));
  const top = Math.round((sh - H) * 0.5);
  return img.resize(sw, sh).extract({ left, top, width: W, height: H }).png().toBuffer();
}

async function make(id, kid) {
  const l = LAYOUTS[id];
  const layers = [];
  for (const s of l.stickers || []) {
    let img = sharp(path.join(ROOT, s.f.replace(KID, kid))).trim().resize({ height: Math.round(H * s.h) });
    if (s.flip) img = img.flop();
    const buf = await img.png().toBuffer();
    const meta = await sharp(buf).metadata();
    layers.push({ input: buf, left: Math.round(W * s.x - meta.width / 2), top: Math.round(H * s.y - meta.height) });
  }
  const name = kid ? `${id}_${kid}` : id;
  const out = path.join(ROOT, 'Assets/Resources/Onboarding/art', name + '.jpg');
  await sharp(await background(l)).composite(layers).jpeg({ quality: 86 }).toFile(out);
  console.log('wrote', path.relative(ROOT, out));
}

(async () => {
  const ids = process.argv.slice(2);
  for (const id of ids.length ? ids : Object.keys(LAYOUTS)) {
    const hasKid = (LAYOUTS[id].stickers || []).some(s => s.f.includes(KID));
    if (hasKid) { await make(id, 'girl'); await make(id, 'boy'); } else await make(id, '');
  }
})().catch(e => { console.error(e); process.exit(1); });
