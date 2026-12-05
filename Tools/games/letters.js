// Arabic letters to trace (plan §2.4, step «обведи букву»): the letter's picture and its
// strokes, written right to left, then the dots.
//
//   cd Tools/games && npm install --no-save opentype.js@1.3.4   (once)
//   node letters.js [letters…]          default: every letter in LETTERS
//   PREVIEW=dir node letters.js         also writes <name>_check.png: strokes over the glyph
//
// For each letter: Assets/Resources/Letters/<name>.png (white glyph on transparent, the
// box is S×S) and an entry in Assets/Resources/Letters/letters.json:
//   { name, char, size, strokes: [[x,y,x,y…]…], dots: [[x,y,r]…] }   (pixels in the box, y down)
// Strokes come from the glyph itself: its skeleton, spurs pruned, walked from the start the
// letter is written from. Points are ~STEP px apart, the order is the writing order.
const fs = require('fs');
const path = require('path');
const opentype = require('opentype.js');
const sharp = require('../art/node_modules/sharp');

const ROOT = path.join(__dirname, '../..');
const FONT = path.join(ROOT, 'Assets/Fonts/NotoNaskhArabic-Bold.ttf');
const OUT = path.join(ROOT, 'Assets/Resources/Letters');
const S = 1024;          // the letter box
const FIT = 0.74;        // the glyph's longer side in the box
const STEP = 12;         // path point spacing
const W = 512;           // working raster for the skeleton (S / 2)

// How each letter is written (isolated form). start: where the pen goes down —
// 'right' the rightmost end, 'top' the highest end, 'left' the leftmost (the cap of ج ح خ);
// 'loop' (ف ق و ه…) begins at the
// junction and goes round the head first, upwards.
const LETTERS = {
  alif: { char: 'ا', start: 'top' },
  ba: { char: 'ب', start: 'right' },
  ta: { char: 'ت', start: 'right' },
  tha: { char: 'ث', start: 'right' },
  nun: { char: 'ن', start: 'right' },
  fa: { char: 'ف', start: 'loop' },
  ayn: { char: 'ع', start: 'top' },
  lam: { char: 'ل', start: 'top' },
  kha: { char: 'خ', start: 'left' },
  mim: { char: 'م', start: 'loop' },
  ya: { char: 'ي', start: 'right' },
  waw: { char: 'و', start: 'loop' },
  qaf: { char: 'ق', start: 'loop' },
  ha: { char: 'ح', start: 'left' },
  dal: { char: 'د', start: 'top' },
};

async function glyphMask(ch) {
  const font = opentype.loadSync(FONT);
  const g = font.charToGlyph(ch);
  const p0 = g.getPath(0, 0, 1000);
  const bb = p0.getBoundingBox();
  const w = bb.x2 - bb.x1, h = bb.y2 - bb.y1;
  const k = (S * FIT) / Math.max(w, h);
  // Centred in the box.
  const ox = (S - w * k) / 2 - bb.x1 * k, oy = (S - h * k) / 2 - bb.y1 * k;
  const p = g.getPath(ox, oy, 1000 * k);
  const svg = `<svg xmlns="http://www.w3.org/2000/svg" width="${S}" height="${S}"><path d="${p.toPathData(2)}" fill="#fff"/></svg>`;
  const png = await sharp(Buffer.from(svg)).png().toBuffer();
  const small = await sharp(png).resize(W, W).extractChannel(3).raw().toBuffer();
  const bin = new Uint8Array(W * W);
  for (let i = 0; i < bin.length; i++) bin[i] = small[i] > 127 ? 1 : 0;
  return { png, bin };
}

// ── raster helpers (W×W, y down) ──
const N8 = [[1, 0], [1, 1], [0, 1], [-1, 1], [-1, 0], [-1, -1], [0, -1], [1, -1]];
const at = (a, x, y) => (x < 0 || y < 0 || x >= W || y >= W ? 0 : a[y * W + x]);

function components(bin) {
  const lab = new Int32Array(W * W), comps = [];
  for (let i = 0; i < bin.length; i++) {
    if (!bin[i] || lab[i]) continue;
    const id = comps.length + 1, px = [], stack = [i];
    lab[i] = id;
    while (stack.length) {
      const j = stack.pop(); px.push(j);
      const x = j % W, y = (j / W) | 0;
      for (const [dx, dy] of N8) {
        const nx = x + dx, ny = y + dy, n = ny * W + nx;
        if (at(bin, nx, ny) && !lab[n]) { lab[n] = id; stack.push(n); }
      }
    }
    comps.push(px);
  }
  return comps;
}

// Zhang–Suen thinning.
function thin(bin) {
  const a = Uint8Array.from(bin);
  let changed = true;
  while (changed) {
    changed = false;
    for (const pass of [0, 1]) {
      const del = [];
      for (let y = 1; y < W - 1; y++) for (let x = 1; x < W - 1; x++) {
        if (!a[y * W + x]) continue;
        const p = [at(a, x, y - 1), at(a, x + 1, y - 1), at(a, x + 1, y), at(a, x + 1, y + 1),
          at(a, x, y + 1), at(a, x - 1, y + 1), at(a, x - 1, y), at(a, x - 1, y - 1)];
        const b = p.reduce((s, v) => s + v, 0);
        if (b < 2 || b > 6) continue;
        let t = 0;
        for (let i = 0; i < 8; i++) if (!p[i] && p[(i + 1) % 8]) t++;
        if (t !== 1) continue;
        if (pass === 0 ? (p[0] && p[2] && p[4]) || (p[2] && p[4] && p[6]) : (p[0] && p[2] && p[6]) || (p[0] && p[4] && p[6])) continue;
        del.push(y * W + x);
      }
      for (const i of del) a[i] = 0;
      if (del.length) changed = true;
    }
  }
  return a;
}

const nbrs = (sk, i) => {
  const x = i % W, y = (i / W) | 0, out = [];
  for (const [dx, dy] of N8) if (at(sk, x + dx, y + dy)) out.push((y + dy) * W + x + dx);
  return out;
};

// Removes branches shorter than `len` that end in a free end (font serifs, corners).
function prune(sk, len) {
  for (let round = 0; round < 4; round++) {
    let any = false;
    for (let i = 0; i < sk.length; i++) {
      if (!sk[i] || nbrs(sk, i).length !== 1) continue;
      const chain = [i];
      let prev = -1, cur = i;
      while (chain.length <= len) {
        const n = nbrs(sk, cur).filter(j => j !== prev && !chain.includes(j));
        if (n.length !== 1) break;
        prev = cur; cur = n[0]; chain.push(cur);
        if (nbrs(sk, cur).length > 2) break;
      }
      const end = chain[chain.length - 1];
      if (chain.length <= len && nbrs(sk, end).length > 2) {
        for (const j of chain.slice(0, -1)) sk[j] = 0;
        any = true;
      }
    }
    if (!any) break;
  }
  return sk;
}

// ── the skeleton as a graph: nodes are free ends and forks, edges the pixel runs between ──
function graphOf(sk) {
  const deg = i => nbrs(sk, i).length;
  const node = new Int32Array(W * W).fill(-1), nodes = [];
  // Forks: neighbouring fork pixels are one node.
  for (let i = 0; i < sk.length; i++) {
    if (!sk[i] || node[i] >= 0) continue;
    const d = deg(i);
    if (d === 2) continue;
    const id = nodes.length, px = [i], stack = [i];
    node[i] = id;
    if (d > 2) while (stack.length) {
      const j = stack.pop();
      for (const n of nbrs(sk, j)) if (node[n] < 0 && deg(n) > 2) { node[n] = id; px.push(n); stack.push(n); }
    }
    const c = px.reduce((s, j) => [s[0] + j % W, s[1] + ((j / W) | 0)], [0, 0]);
    nodes.push({ id, end: d === 1, px, x: c[0] / px.length, y: c[1] / px.length, edges: [] });
  }
  const used = new Uint8Array(W * W), edges = [];
  for (const nd of nodes) for (const p of nd.px) for (const first of nbrs(sk, p)) {
    if (node[first] === nd.id || used[first]) continue;
    const run = [p];
    let prev = p, cur = first;
    for (;;) {
      run.push(cur);
      if (node[cur] >= 0) break;
      used[cur] = 1;
      const nx = nbrs(sk, cur).filter(j => j !== prev && !run.includes(j) && (node[j] >= 0 || !used[j]));
      if (!nx.length) break;
      // Prefer a node next door, else the straight (4-) neighbour.
      nx.sort((u, v) => (node[v] >= 0) - (node[u] >= 0) || (Math.abs(u - cur) === 1 || Math.abs(u - cur) === W ? -1 : 1));
      prev = cur; cur = nx[0];
    }
    const to = node[cur];
    if (to < 0 || (to === nd.id && run.length < 6)) continue;
    const e = { a: nd.id, b: to, px: run.map(i => [i % W, (i / W) | 0]) };
    e.len = e.px.length;
    edges.push(e); nd.edges.push(e); if (to !== nd.id) nodes[to].edges.push(e);
  }
  return { nodes, edges };
}

// The longest trail (each edge once) — the letter in one go — from the start the letter is written from.
function trail(g, how) {
  let best = null;
  const score = (t) => {
    const n = g.nodes[t.start];
    const s = how === 'top' ? -n.y : how === 'left' ? -n.x : how === 'loop' ? (n.end ? -1e6 : 0) + (t.firstUp ? 1 : 0) : n.x;
    return t.len * 1000 + s;
  };
  const go = (at, used, len, list, start) => {
    let ext = false;
    for (const e of g.nodes[at].edges) {
      if (used.has(e)) continue;
      ext = true;
      const fwd = e.a === at, to = fwd ? e.b : e.a;
      used.add(e);
      go(to, used, len + e.len, [...list, { e, fwd }], start);
      used.delete(e);
    }
    if (!ext && list.length) {
      const pts = [];
      for (const { e, fwd } of list) { const p = fwd ? e.px : [...e.px].reverse(); pts.push(...(pts.length ? p.slice(1) : p)); }
      const t = { start, len, pts, firstUp: pts.length > 8 && pts[8][1] < pts[0][1] };
      // A loop drawn first: remember where the ring closes, the child may go either way round.
      const l0 = list[0];
      t.ring = l0.e.a === l0.e.b ? l0.e.px.length - 1 : 0;
      if (!best || score(t) > score(best)) best = t;
    }
  };
  for (const n of g.nodes) go(n.id, new Set(), 0, [], n.id);
  return best;
}

function strokeOf(comp, how) {
  const bin = new Uint8Array(W * W);
  for (const i of comp) bin[i] = 1;
  const sk = prune(thin(bin), 14);
  const g = graphOf(sk);
  const t = trail(g, how);
  return { pts: t.pts, ring: t.ring };
}

// Smooth, then resample every STEP px in box coordinates.
function resample(pts) {
  const sm = pts.map((_, i) => {
    let sx = 0, sy = 0, n = 0;
    for (let k = -3; k <= 3; k++) {
      const p = pts[Math.min(pts.length - 1, Math.max(0, i + k))];
      sx += p[0]; sy += p[1]; n++;
    }
    return [(sx / n) * (S / W), (sy / n) * (S / W)];
  });
  sm[0] = [pts[0][0] * S / W, pts[0][1] * S / W];
  const out = [sm[0]];
  let carry = 0;
  for (let i = 1; i < sm.length; i++) {
    let [ax, ay] = sm[i - 1];
    const [bx, by] = sm[i];
    let seg = Math.hypot(bx - ax, by - ay);
    while (carry + seg >= STEP) {
      const t = (STEP - carry) / seg;
      ax += (bx - ax) * t; ay += (by - ay) * t;
      out.push([ax, ay]);
      seg = Math.hypot(bx - ax, by - ay); carry = 0;
    }
    carry += seg;
  }
  const last = sm[sm.length - 1];
  if (Math.hypot(last[0] - out[out.length - 1][0], last[1] - out[out.length - 1][1]) > STEP / 3) out.push(last);
  return out.map(([x, y]) => [Math.round(x), Math.round(y)]);
}

async function build(name, spec) {
  const { png, bin } = await glyphMask(spec.char);
  const comps = components(bin).sort((a, b) => b.length - a.length);
  const big = comps[0].length;
  const strokes = [], dots = [];
  for (const c of comps) {
    let x0 = W, x1 = 0, y0 = W, y1 = 0;
    for (const i of c) { const x = i % W, y = (i / W) | 0; x0 = Math.min(x0, x); x1 = Math.max(x1, x); y0 = Math.min(y0, y); y1 = Math.max(y1, y); }
    const bw = x1 - x0 + 1, bh = y1 - y0 + 1;
    if (Math.max(bw, bh) < W * 0.22 && Math.max(bw, bh) / Math.min(bw, bh) < 1.8) {
      // A dot: centre and size; dots go right to left, top to bottom.
      let sx = 0, sy = 0;
      for (const i of c) { sx += i % W; sy += (i / W) | 0; }
      const r = Math.sqrt(c.length / Math.PI) * (S / W);
      dots.push([Math.round(sx / c.length * S / W), Math.round(sy / c.length * S / W), Math.round(r)]);
    } else {
      const st = strokeOf(c, spec.start);
      const pts = resample(st.pts);
      // Ring length in resampled points: where the path comes back to its start.
      let ring = 0;
      if (st.ring || spec.start === 'loop') for (let k = 8; k < pts.length; k++) if (Math.hypot(pts[k][0] - pts[0][0], pts[k][1] - pts[0][1]) < STEP * 1.5) { ring = k; break; }
      strokes.push({ pts, ring });
    }
  }
  dots.sort((a, b) => b[0] - a[0] || a[1] - b[1]);
  await sharp(png).toFile(path.join(OUT, `${name}.png`));
  if (process.env.PREVIEW) await preview(name, png, strokes.map(s => s.pts), dots);
  return { name, char: spec.char, size: S, strokes: strokes.map(s => ({ p: s.pts.flat(), ring: s.ring })), dots };
}

// The glyph in grey, the strokes as a gradient from green (start) to red (end), dots as rings.
async function preview(name, png, strokes, dots) {
  let marks = '';
  for (const s of strokes) {
    s.forEach(([x, y], i) => {
      const t = i / Math.max(1, s.length - 1);
      marks += `<circle cx="${x}" cy="${y}" r="${i === 0 ? 18 : 6}" fill="rgb(${Math.round(255 * t)},${Math.round(200 * (1 - t))},60)"/>`;
    });
  }
  for (const [x, y, r] of dots) marks += `<circle cx="${x}" cy="${y}" r="${r}" fill="none" stroke="#06f" stroke-width="6"/>`;
  const grey = await sharp(png).linear([0.8, 0.8, 0.8, 0.5], [0, 0, 0, 0]).toBuffer();
  const svg = Buffer.from(`<svg xmlns="http://www.w3.org/2000/svg" width="${S}" height="${S}">${marks}</svg>`);
  await sharp({ create: { width: S, height: S, channels: 4, background: '#ffffff' } })
    .composite([{ input: grey }, { input: svg }])
    .png().toFile(path.join(process.env.PREVIEW, `${name}_check.png`));
}

(async () => {
  fs.mkdirSync(OUT, { recursive: true });
  const want = process.argv.slice(2);
  const file = path.join(OUT, 'letters.json');
  const list = fs.existsSync(file) ? JSON.parse(fs.readFileSync(file, 'utf8')).letters : [];
  for (const [name, spec] of Object.entries(LETTERS)) {
    if (want.length && !want.includes(name)) continue;
    const entry = await build(name, spec);
    const i = list.findIndex(l => l.name === name);
    if (i >= 0) list[i] = entry; else list.push(entry);
    console.log(name, spec.char, 'strokes', entry.strokes.map(s => s.p.length / 2 + (s.ring ? ' ring ' + s.ring : '')), 'dots', entry.dots.length);
  }
  fs.writeFileSync(file, JSON.stringify({ letters: list }));
})().catch(e => { console.error(e); process.exit(1); });
