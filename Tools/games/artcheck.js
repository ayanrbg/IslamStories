// Art check of a simple-game level (plan §2.16): for every picture —
//   • cut off: opaque pixels touching the picture's edge (a kazan without its handles);
//   • outline: how thick the dark outline is in the picture, and how thick it comes out ON SCREEN in the
//     shots that show it (long iPhone 2532×1170). One style = one outline width on screen; the median of
//     the level is the norm, ±25 % is flagged;
//   • size: how many pixels the picture is shown at vs how many it has (shown bigger = soft, pixelated);
//   • squashed: flat ≠ 1 (must be drawn at the right angle instead).
//   node Tools/games/artcheck.js [level=lab_kitchen] [--json]
const fs = require('fs');
const path = require('path');
const sharp = require(path.join(__dirname, '../art/node_modules/sharp'));

const RES = path.join(__dirname, '../../Assets/Resources');
const level = process.argv[2] && !process.argv[2].startsWith('--') ? process.argv[2] : 'lab_kitchen';
const asJson = process.argv.includes('--json');
const SCREEN = { w: 2532, h: 1170 }; // the long iPhone: what most children hold
const CANVAS_H = 1080;

function find(lvl, name) {
  for (const dir of [...lvl.art, '']) {
    for (const ext of ['.png', '.jpg']) {
      const f = path.join(RES, dir, name + ext);
      if (fs.existsSync(f)) return f;
    }
  }
  return null;
}

/** Outline thickness: from every edge of the opaque shape walk inwards, count the dark run. Median of runs. */
async function inspect(file) {
  const { data, info } = await sharp(file).ensureAlpha().raw().toBuffer({ resolveWithObject: true });
  const { width: w, height: h } = info;
  const A = (x, y) => data[(y * w + x) * 4 + 3];
  const dark = (x, y) => {
    const i = (y * w + x) * 4;
    return data[i + 3] > 160 && 0.3 * data[i] + 0.59 * data[i + 1] + 0.11 * data[i + 2] < 85;
  };
  // Cut off: opaque pixels on each border.
  const cut = [];
  const edge = (name, n, at) => { let c = 0; for (let i = 0; i < n; i++) if (at(i) > 200) c++; if (c > Math.max(3, n * 0.005)) cut.push(name); };
  edge('left', h, y => A(0, y)); edge('right', h, y => A(w - 1, y));
  edge('top', w, x => A(x, 0)); edge('bottom', w, x => A(x, h - 1));
  // Outline runs along rows and columns, from both sides, where the shape starts with a dark pixel.
  const runs = [];
  const scan = (len, get) => {
    let i = 0;
    while (i < len && get(i) < 128) i++;
    if (i >= len) return;
    let r = 0;
    while (i + r < len && get(i + r) >= 128 && r < 200 && darkAt(i + r)) r++;
    if (r > 0 && r < 200) runs.push(r);
  };
  let darkAt;
  for (let y = 0; y < h; y += 3) {
    darkAt = i => dark(i, y); scan(w, x => A(x, y));
    darkAt = i => dark(w - 1 - i, y); scan(w, x => A(w - 1 - x, y));
  }
  for (let x = 0; x < w; x += 3) {
    darkAt = i => dark(x, i); scan(h, y => A(x, y));
    darkAt = i => dark(x, h - 1 - i); scan(h, y => A(x, h - 1 - y));
  }
  runs.sort((a, b) => a - b);
  const stroke = runs.length > 20 ? runs[Math.floor(runs.length / 2)] : 0;
  return { w, h, stroke, cut, outlined: runs.length > 20 };
}

(async () => {
  const lvl = JSON.parse(fs.readFileSync(path.join(RES, 'Play/levels', level + '.json'), 'utf8'));
  const viewW = CANVAS_H * SCREEN.w / SCREEN.h;
  const info = {};
  const report = { level, props: [], shots: [] };
  for (const p of lvl.props) {
    if (!p.sprite) continue;
    const file = find(lvl, p.sprite);
    if (!file) { report.props.push({ id: p.id, problems: ['no picture ' + p.sprite] }); continue; }
    info[p.id] = await inspect(file);
  }
  // A backdrop (wall, table, back layer, no shadow) fills the frame on purpose: its edges are not «cut off».
  const backdrop = p => p.layer === 'back' || p.shadow === false;
  const maxUp = {};
  for (const [id, s] of Object.entries(lvl.shots)) {
    let z = CANVAS_H / s.h;
    if (s.minW > 0) z = Math.min(z, viewW / s.minW);
    const seen = [];
    for (const p of lvl.props) {
      const i = info[p.id];
      if (!i) continue;
      const depth = p.layer === 'back' ? 0.85 : p.layer === 'front' ? 1.12 : 1;
      if (Math.abs(p.x - s.x * depth) > viewW / z / 2 + p.w / 2) continue;
      const k = p.w * z * SCREEN.h / CANVAS_H / i.w;
      maxUp[p.id] = Math.max(maxUp[p.id] || 0, k);
      if (i.outlined && !backdrop(p)) seen.push({ id: p.id, sprite: p.sprite, stroke: +(i.stroke * k).toFixed(1) });
    }
    // One style = one outline: in the same shot every outlined thing should have the same line on screen.
    const sorted = seen.map(x => x.stroke).sort((a, b) => a - b);
    const norm = sorted.length ? sorted[Math.floor(sorted.length / 2)] : 0;
    for (const x of seen) x.off = Math.abs(x.stroke / norm - 1) > 0.25;
    report.shots.push({ id, norm, seen });
  }
  for (const p of lvl.props) {
    const i = info[p.id];
    if (!i || maxUp[p.id] === undefined) continue;
    const pr = [];
    if (!backdrop(p) && i.cut.length) pr.push('CUT OFF: ' + i.cut.join(', '));
    if (maxUp[p.id] > 1.15) pr.push(`shown ×${maxUp[p.id].toFixed(2)} bigger than drawn`);
    if (p.flat && p.flat !== 1) pr.push(`squashed ×${p.flat}`);
    report.props.push({ id: p.id, sprite: p.sprite, px: `${i.w}×${i.h}`, problems: pr });
  }
  if (asJson) { console.log(JSON.stringify(report, null, 2)); return; }
  console.log(`${level} — outline on a long iPhone, per shot (±25 % of the shot's median flagged)`);
  for (const sh of report.shots) {
    if (!sh.seen.length) continue;
    console.log(`  ${sh.id} (norm ${sh.norm}px): ` + sh.seen.map(x => `${x.id} ${x.stroke}${x.off ? '!' : ''}`).join(', '));
  }
  console.log('\npictures:');
  for (const r of report.props) console.log(`  ${r.id.padEnd(12)} ${(r.sprite || '').padEnd(18)} ${(r.px || '').padEnd(10)} ${r.problems.length ? '← ' + r.problems.join('; ') : 'ok'}`);
})().catch(e => { console.error(e); process.exit(1); });
