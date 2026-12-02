// Four mini-game mockups (words, Arabic letters, dastarkhan, wudu), Kazakh UI.
// 1266x585 @2x = 2532x1170.  usage: node games.js [ids...]  -> screens/NN_name.png
const fs = require('fs'), path = require('path'), { execFileSync } = require('child_process');
const ROOT = path.resolve(__dirname, '../../..');
const url = p => 'file:///' + encodeURI(path.resolve(ROOT, p).replace(/\\/g, '/'));
// our characters with redrawn eyes (eyesfix/out) replace the originals
// STYLE=book: dinner-scene picture-book characters and backgrounds
const BOOK = process.env.STYLE === 'book' ? { char_girl: 'bookK_01', char_friend: 'bookK_02', char_mom: 'bookF_mom', char_dad: 'bookM_01', char_grandma: 'bookF_gma', char_grandpa: 'bookM_02', face_09: 'bookK_face' } : {};
const BOOKBG = process.env.STYLE === 'book' ? { bg_steppe: 'bgb_steppe', bg_room: 'bgb_room', bg_wash: 'bgb_wash' } : {};
const EYEFIX = n => fs.existsSync(path.join(__dirname, 'eyesfix/out', n + '.png'));
const A = n => BOOK[n] ? url(`Design/Investor/games/cut/${BOOK[n]}.png`) : CH && n === 'char_girl' ? url(`Design/Investor/games/cut/kids${CH}_01.png`) : CH && n === 'char_friend' ? url(`Design/Investor/games/cut/kids${CH}_02.png`) : EYEFIX(n) ? url(`Design/Investor/games/eyesfix/out/${n}.png`) : url(`Assets/UI/Lessons/Art/${n}.png`), G = n => url(`Design/Investor/games/cut/${n}.png`), R = n => url(`Design/Investor/games/raw/${BOOKBG[n] || n}.png`);
// character set: CH=A|B swaps Aisha/Ali for the new-eyes versions
const CH = process.env.CH || '', OUT = process.env.OUT || 'screens';
const F = n => url(`Assets/Fonts/${n}.ttf`), V = n => url(`Design/Investor/photos/variants/${n}.jpg`), P = n => url(`Design/Investor/photos/${n}.png`);

const M = { girlA: [P('girl_2_sq'), 1, .525, .62], boyA: [P('boy_3_sq'), 1, .51, .70],
  kzG: [P('kz_girl'), 1, .5, .45], kzB: [P('kz_boy'), 1, .52, .42], mom: [V('momp_1'), 1, .455, .37], dad: [V('dadp_1'), 1, .385, .37], apa: [V('apa_1'), 1, .468, .37], ata: [V('ata_1'), 1, .452, .40] };
const at = (x, y, w, h, inner = '', st = '', c = '') => `<div class="${c}" style="position:absolute;left:${x}px;top:${y}px;${w ? `width:${w}px;` : ''}${h ? `height:${h}px;` : ''}${st}">${inner}</div>`;
const pic = (src, x, y, h, st = '') => `<img src="${src}" style="position:absolute;left:${x}px;top:${y}px;height:${h}px;${st}">`;
const place = (who, w, h, k, fx, fy) => { const [s, r, cx, cy] = M[who], W = w * k, H = W * r; return { s, W, H, x: Math.min(0, Math.max(w - W, w * fx - cx * W)), y: Math.min(0, Math.max(h - H, h * fy - cy * H)) }; };
let uid = 0;
const path0 = (w, h) => `M0,${h - 18} Q0,${h} 18,${h} L${w - 18},${h} Q${w},${h} ${w},${h - 18} L${w},${h * .4} C${w},${h * .2} ${w * .7},${h * .17} ${w / 2},0 C${w * .3},${h * .17} 0,${h * .2} 0,${h * .4} Z`;
function arch(who, w, h, k = 1.2, fx = .5, fy = .55, col = '#F2B84B') {
  const id = 'c' + (++uid), d = path0(w, h), p = place(who, w, h, k, fx, fy);
  return `<svg width="${w}" height="${h}" style="overflow:visible;display:block;filter:drop-shadow(0 10px 18px rgba(43,31,92,.22))"><clipPath id="${id}"><path d="${d}"/></clipPath><path d="${d}" fill="#FFF6E0"/>
<g clip-path="url(#${id})"><image href="${p.s}" x="${p.x}" y="${p.y}" width="${p.W}" height="${p.H}" preserveAspectRatio="none"/></g><path d="${d}" fill="none" stroke="${col}" stroke-width="7" stroke-linejoin="round"/></svg>`;
}
const ic = { x: 'M6 6 18 18M18 6 6 18', next: 'M9.5 5 16 12l-6.5 7', check: 'M6 12.5 10.5 17 18.5 8', sound: 'M4 9.5v5h3.5L12 18.5v-13L7.5 9.5ZM15.5 9a4.2 4.2 0 0 1 0 6M18 6.5a7.8 7.8 0 0 1 0 11', arrowL: 'M19 12H5M11 6l-6 6 6 6' };
const svg = (n, s = 26, c = '#4A3A86', w = 2.4) => `<svg viewBox="0 0 24 24" width="${s}" height="${s}" fill="none" stroke="${c}" stroke-width="${w}" stroke-linecap="round" stroke-linejoin="round"><path d="${ic[n]}"/></svg>`;
const MIC = s => `<svg viewBox="0 0 24 24" width="${s}" height="${s}" fill="none" stroke="#fff" stroke-width="2" stroke-linecap="round"><rect x="9" y="3" width="6" height="11" rx="3" fill="#fff"/><path d="M5.5 11.5a6.5 6.5 0 0 0 13 0M12 18v3"/></svg>`;
const close = () => at(28, 22, 58, 58, svg('x', 28), '', 'round');
const stars = (n, of) => at(1266 - 28 - (of * 40 + 36), 24, 0, 54, Array.from({ length: of }, (_, i) => `<img src="${A('reward_star')}" style="height:38px;${i < n ? '' : 'filter:grayscale(1) brightness(1.6);opacity:.55'}">`).join(''), '', 'stars');
const steps = (labels, cur) => at(0, 26, 1266, 0, `<div class="steps">${labels.map((t, i) => `<span class="${i < cur ? 'done' : i === cur ? 'on' : ''}">${i < cur ? svg('check', 18, '#fff', 3.4) : ''}${t}</span>`).join('')}</div>`, 'display:flex;justify-content:center');
// voice prompt bubble: speaker + text, tail toward the speaker character
const say = (x, y, t, tail = 'bl', st = '') => at(x, y, 0, 0, `<div class="say ${tail}"><span class="spk">${svg('sound', 26, '#fff', 2.4)}</span><span>${t}</span></div>`, st);
const AR = (t, fs, c = '#5A3FB0', st = '') => `<span style="font:700 ${fs}px/1.45 Naskh;color:${c};direction:rtl;display:inline-block;${st}">${t}</span>`;
const spark = (x, y, s = 30, c = '#FFE27A', r = 0) => at(x, y, s, s, `<svg viewBox="0 0 24 24" width="${s}" height="${s}"><path d="M12 0C13 8 16 11 24 12 16 13 13 16 12 24 11 16 8 13 0 12 8 11 11 8 12 0Z" fill="${c}"/></svg>`, `transform:rotate(${r}deg)`);
const sparks = (list, c) => list.map(([x, y, s]) => spark(x, y, s, c)).join('');
const confetti = (n, skip = () => false) => Array.from({ length: n }, (_, i) => { const x = (i * 271 + 40) % 1250, y = (i * 163 + i * i * 7) % 570; return skip(x, y) ? '' : at(x, y, 9, 17, '', `background:${['#D94A73', '#1F9D7A', '#5A3FB0', '#3A9BD9', '#F2B84B'][i % 5]};border-radius:3px;transform:rotate(${i * 37}deg)`); }).join('');
// star trail along a quadratic curve (motion)
const trail = (x0, y0, cx, cy, x1, y1, n = 9) => { let s = `<svg width="1266" height="585" style="position:absolute;left:0;top:0;overflow:visible"><path d="M${x0} ${y0}Q${cx} ${cy} ${x1} ${y1}" fill="none" stroke="#fff" stroke-width="4" stroke-dasharray="2 13" stroke-linecap="round" opacity=".9"/></svg>`;
  for (let i = 1; i < n; i++) { const t = i / n, x = (1 - t) ** 2 * x0 + 2 * (1 - t) * t * cx + t * t * x1, y = (1 - t) ** 2 * y0 + 2 * (1 - t) * t * cy + t * t * y1, sz = 14 + 18 * t; s += spark(x - sz / 2 + (i % 2 ? 10 : -10), y - sz / 2, sz, i % 3 ? '#FFE27A' : '#fff', i * 20); } return s; };
const hand = (x, y, h = 92, r = -15) => pic(A('icon_hand'), x, y, h, `transform:rotate(${r}deg);filter:drop-shadow(0 6px 8px rgba(30,15,60,.3))`);
const veil = (bg, a = .45, c = '255,249,236') => at(0, 0, 1266, 585, '', `background:linear-gradient(rgba(${c},${a}),rgba(${c},${a})),url('${bg}') center/cover`);
const scene = (bg, pos = 'center') => at(0, 0, 1266, 585, '', `background:url('${bg}') ${pos}/cover`);
const btn = (t, x, y, w, c = '', h = 62) => at(x, y, w, h, t, '', 'btn ' + c);
const pill = (t, x, y, st = '') => at(x, y, 0, 0, `<div class="pill">${t}</div>`, st);
const wave = (n, on, w = 7, g = 5, H = 54, c = '#1F9D7A') => `<svg width="${n * (w + g)}" height="${H}">${Array.from({ length: n }, (_, i) => { const h = 10 + Math.abs(Math.sin(i * 1.7) * Math.cos(i * .45)) * (H - 10); return `<rect x="${i * (w + g)}" y="${(H - h) / 2}" width="${w}" height="${h}" rx="${w / 2}" fill="${i < on ? c : '#E3DAF5'}"/>`; }).join('')}</svg>`;
// crayon grain for drawn SVG shapes
const GRAIN = `<svg width="0" height="0" style="position:absolute"><filter id="grain"><feTurbulence type="fractalNoise" baseFrequency=".9" numOctaves="2" result="n"/><feColorMatrix in="n" type="matrix" values="0 0 0 0 0  0 0 0 0 0  0 0 0 0 0  0 0 0 -1.4 1.25" result="m"/><feComposite in="SourceGraphic" in2="m" operator="in"/></filter></svg>`;

// ---------- game 1: words (cow) ----------
const STEER = ['Сөз', 'Қайтала', 'Тап', 'Боя', 'Сыз'];
const cowW = 1024, cowH = 839;
const animalCard = (src, t, bg, x, y, sel, h = 190) => at(x, y, 250, 286, `<div class="apic" style="background:${bg}"><img src="${src}" style="max-height:${h}px;max-width:210px"></div><b>${t}</b>`, sel ? 'transform:rotate(-3deg) scale(1.08);box-shadow:0 0 0 7px #D94A73,0 16px 30px rgba(43,31,92,.3)' : '', 'acard');
const trace = {};

// ---------- game 2: letters ----------
const LET = [['ا', 'Әлиф', '#F2A33A'], ['ب', 'Би', '#E5527D'], ['ت', 'Ти', '#2FB08A'], ['ث', 'Си', '#4A8FE0']];
const glyph = (ch, fs, c, st = '') => `<span class="gl" style="font-size:${fs}px;color:${c};--d:${Math.round(fs * .045)}px;${st}">${ch}</span>`;
const B = 'M902 268 C 908 318 884 342 818 342 L 486 342 C 404 342 356 318 350 220';  // the letter ب drawn right → left
const bTrace = (done, arrow = true) => `<svg width="1266" height="585" style="position:absolute;left:0;top:0"><g fill="none" stroke-linecap="round" stroke-linejoin="round">
<path d="${B}" stroke="#2B1F5C" stroke-width="104" opacity=".9"/><path d="${B}" stroke="#fff" stroke-width="90"/>
<path d="${B}" stroke="#B9A9F0" stroke-width="7" stroke-dasharray="1 22"/>
<path d="${B}" pathLength="100" stroke="#2FB08A" stroke-width="90" stroke-dasharray="${done} 200" filter="url(#grain)"/>
<circle cx="636" cy="452" r="${done >= 100 ? 40 : 44}" fill="${done >= 100 ? '#2FB08A' : '#fff'}" stroke="#2B1F5C" stroke-width="7"/>${done < 100 ? '<circle cx="636" cy="452" r="8" fill="#B9A9F0"/>' : ''}</g>
${arrow ? `<g id="tipg"><circle r="36" fill="#9B59D0" stroke="#fff" stroke-width="6"/><path d="M14 0H-14M-3-11-14 0-3 11" stroke="#fff" stroke-width="6" fill="none" stroke-linecap="round" stroke-linejoin="round"/></g>` : ''}</svg>
${arrow ? `<script>const p=document.createElementNS('http://www.w3.org/2000/svg','path');p.setAttribute('d','${B}');const L=p.getTotalLength(),q=p.getPointAtLength(L*${done / 100});document.getElementById('tipg').setAttribute('transform','translate('+q.x+','+q.y+')')</script>` : ''}`;

// ---------- game 3: dastarkhan ----------
const FOOD = [['food_01', 'Құрма'], ['food_02', 'Бауырсақ'], ['food_05', 'Алма'], ['food_04', 'Сүт']];
const table = () => `<svg width="1266" height="585" style="position:absolute;left:0;top:0"><defs><pattern id="orn" width="56" height="30" patternUnits="userSpaceOnUse"><path d="M0 15 Q14 0 28 15 T56 15" fill="none" stroke="#F6C553" stroke-width="5"/><circle cx="28" cy="15" r="4" fill="#fff"/></pattern></defs>
<path d="M40 470 Q633 380 1226 470 L1266 585 L0 585Z" fill="#B8323F"/><path d="M40 470 Q633 380 1226 470 L1266 585 L0 585Z" fill="#D2495A" filter="url(#grain)"/>
<path d="M30 492 Q633 400 1236 492" fill="none" stroke="url(#orn)" stroke-width="30"/><path d="M40 470 Q633 380 1226 470" fill="none" stroke="#2B1F5C" stroke-width="6"/></svg>`;
const ali = (x = 452, y = 70, h = 560) => pic(A('char_friend'), x, y, h);
const plate = (x = 520, y = 440, h = 120) => pic(G('food_07'), x, y, h);

// ---------- game 4: wudu ----------
const WUDU = ['Ниет', 'Қол', 'Ауыз', 'Мұрын', 'Бет', 'Білек', 'Бас', 'Аяқ'];
const dirt = (x, y) => `<svg width="300" height="300" style="position:absolute;left:${x}px;top:${y}px" filter="url(#grain)">${[[90, 120, 34, 26], [170, 90, 22, 18], [140, 190, 40, 24], [205, 160, 18, 14], [70, 60, 16, 12]].map(([cx, cy, rx, ry], i) => `<ellipse cx="${cx}" cy="${cy}" rx="${rx}" ry="${ry}" transform="rotate(${i * 33} ${cx} ${cy})" fill="#8A5A2E" opacity=".75"/>`).join('')}</svg>`;
const bubbles = (x, y, n = 18, r = 30) => Array.from({ length: n }, (_, i) => { const a = i * 2.4, d = Math.sqrt(i) * r * .9, s = r * (.55 + (i * 37 % 10) / 14); return at(x + Math.cos(a) * d - s / 2, y + Math.sin(a) * d - s / 2, s, s, '', `border-radius:50%;background:radial-gradient(circle at 35% 30%,#fff 0 18%,rgba(244,196,236,.85) 19%,rgba(214,170,240,.75));border:2px solid rgba(160,110,200,.5)`); }).join('');
const drops = (list) => list.map(([x, y, s]) => at(x, y, s, s * 1.35, `<svg viewBox="0 0 20 27" width="${s}" height="${s * 1.35}"><path d="M10 0C14 8 20 13 20 18A10 9 0 0 1 0 18C0 13 6 8 10 0Z" fill="#7CCBF5" stroke="#2F7FB8" stroke-width="1.6"/><ellipse cx="6.5" cy="17" rx="2.2" ry="3.4" fill="#fff" opacity=".85"/></svg>`)).join('');

const screens = {
  // ===== 1. Сөз үйрен: сиыр =====
  '1_1_pick': () => scene(R('bg_steppe')) + close() + stars(0, 4)
    + say(366, 92, 'Кімнің атын үйренеміз?', 'bl') + pic(A('char_girl'), 60, 230, 340)
    + animalCard(A('topic_animals'), 'Түйе', '#FCE6C9', 330, 200, 0) + animalCard(G('cow_01'), 'Сиыр', '#DDF1D6', 616, 188, 1, 175) + animalCard(G('animals_02'), 'Қозы', '#E4E9FB', 902, 200, 0)
    + hand(800, 390) + sparks([[592, 170, 34], [876, 214, 24], [846, 440, 26]], '#FFE27A'),

  '1_2_video': () => veil(R('bg_steppe'), .62) + close() + steps(STEER, 0) + stars(0, 4)
    + at(690, 92, 0, 0, arch('boyA', 400, 380, 1.0, .5, .6, '#1F9D7A')) + at(708, 108, 0, 40, '<u style="background:#1F9D7A"></u>Жүсіп айтады', '', 'tag')
    + at(150, 112, 440, 340, '', `background:radial-gradient(closest-side,#fff 60%,rgba(255,255,255,0));`) + pic(G('cow_01'), 168, 104, 360, 'filter:drop-shadow(0 10px 12px rgba(43,31,92,.18))')
    + at(186, 470, 410, 86, `<span style="font-size:58px;font-weight:800">Сиыр</span><span class="syl">Си · ыр</span>`, 'display:flex;align-items:center;justify-content:center;gap:22px', 'card')
    + at(712, 490, 356, 14, '<i style="width:58%"></i>', '', 'bar') + confetti(26, (x, y) => (x > 140 && x < 610 && y > 90) || (x > 680 && x < 1100 && y > 80 && y < 520)),

  '1_3_you': () => veil(R('bg_steppe'), .62) + close() + steps(STEER, 1) + stars(1, 4)
    + at(150, 92, 0, 0, arch('girlA', 400, 380, 1.0, .5, .63, '#D94A73')) + at(168, 108, 0, 40, '<u style="background:#D94A73"></u>Бұл сен, Айша', '', 'tag')
    + at(186, 486, 120, 0, '', '') + at(176, 488, 350, 70, `<div class="micb">${MIC(30)}</div>${wave(20, 20)}`, 'display:flex;align-items:center;gap:16px;padding:0 18px', 'card')
    + pic(G('cow_01'), 690, 150, 300, 'transform:rotate(-4deg)') + at(704, 92, 0, 0, `<div class="bubble">«Сиыр!»</div>`)
    + pic(A('reward_star'), 980, 330, 120, 'transform:rotate(14deg);filter:drop-shadow(0 8px 10px rgba(120,60,0,.3))') + sparks([[960, 300, 30], [1100, 320, 24], [1080, 450, 34], [950, 450, 20]])
    + at(690, 470, 0, 0, '<div class="ok">Жарайсың, Айша!</div>') + confetti(30, (x, y) => (x < 600 && y > 80) || (x > 660 && x < 1120 && y > 80)),

  '1_4_find': () => { const cows = [[96, 330, 210], [858, 310, 230]];
    return scene(R('bg_steppe')) + close() + steps(STEER, 2) + stars(2, 4)
      + pic(A('topic_animals'), 380, 300, 230) + pic(G('animals_02'), 660, 350, 190)
      + cows.map(([x, y, h], i) => pic(G('cow_01'), x, y, h, i ? 'transform:scaleX(-1)' : '')).join('')
      + at(838, 300, 300, 270, '', 'border-radius:50%;box-shadow:0 0 0 7px rgba(255,255,255,.9),0 0 40px 16px rgba(255,226,122,.75)')
      + trail(990, 330, 880, 40, 640, 120) + pic(A('char_girl'), 540, 70, 230, 'transform:rotate(-14deg);filter:drop-shadow(0 12px 10px rgba(43,31,92,.25))')
      + pic(A('char_girl'), 600, 100, 210, 'transform:rotate(-8deg);opacity:.18') + hand(1040, 470, 86, -10)
      + say(70, 104, 'Сиырды тап!', 'tl'); },

  '1_5_color': () => { const x0 = 300, y0 = 80, h = 470, w = h * cowW / cowH;
    return veil(R('bg_steppe'), .55) + close() + steps(STEER, 3) + stars(3, 4)
      + pic(G('cow_grey'), x0, y0, h) + pic(G('cow_01'), x0, y0, h, `clip-path:polygon(0 0,52% 0,57% 12%,50% 26%,58% 40%,51% 55%,59% 70%,52% 85%,56% 100%,0 100%)`)
      + pic(A('icon_crayon'), x0 + w * .5, y0 + h * .36, 170, 'transform:rotate(6deg);filter:drop-shadow(0 10px 10px rgba(30,15,60,.3))')
      + sparks([[x0 + w * .5, y0 + h * .3, 30], [x0 + w * .62, y0 + h * .62, 22], [x0 + w * .46, y0 + h * .78, 26]], '#fff')
      + at(1106, 130, 96, 0, ['#8A5A2E', '#F6B4C2', '#F2C14E', '#3A9BD9', '#2FA84F'].map((c, i) => `<i style="background:${c};${i ? '' : 'box-shadow:0 0 0 5px #fff,0 0 0 9px #2B1F5C'}"></i>`).join(''), '', 'pal')
      + say(64, 104, 'Сиырды боя!', 'tl'); },

  '1_6_trace': () => { const x0 = 330, y0 = 96, h = 440, w = cowW * h / cowH, pts = trace.pts, n = Math.round(pts.length * .62);
    const d = pts.map(([u, v], i) => `${i ? 'L' : 'M'}${(x0 + u * w).toFixed(1)} ${(y0 + v * h).toFixed(1)}`).join('') + 'Z', d1 = pts.slice(0, n + 1).map(([u, v], i) => `${i ? 'L' : 'M'}${(x0 + u * w).toFixed(1)} ${(y0 + v * h).toFixed(1)}`).join('');
    const [ex, ey] = [x0 + pts[n][0] * w, y0 + pts[n][1] * h];
    return veil(R('bg_steppe'), .62) + close() + steps(STEER, 4) + stars(4, 4) + pic(G('cow_01'), x0, y0, h, 'opacity:.13')
      + `<svg width="1266" height="585" style="position:absolute;left:0;top:0"><g fill="none" stroke-linecap="round" stroke-linejoin="round"><path d="${d}" stroke="#fff" stroke-width="22" opacity=".85"/><path d="${d}" stroke="#2B1F5C" stroke-width="7" stroke-dasharray="0.1 17"/>
<path d="${d1}" stroke="#2B1F5C" stroke-width="12"/><path d="${d1}" stroke="#D94A73" stroke-width="5" opacity=".0"/></g></svg>`
      + at(ex - 30, ey - 30, 60, 60, '', 'border-radius:50%;background:#D94A73;box-shadow:0 0 0 6px #fff,0 6px 14px rgba(30,15,60,.35)') + hand(ex - 2, ey + 6, 90, -18)
      + sparks([[ex - 70, ey - 50, 24], [ex - 40, ey - 90, 16], [ex - 110, ey - 20, 14]], '#F2B84B')
      + say(64, 104, 'Сиырды сызып шық!', 'tl'); },

  '1_7_fact': () => scene(R('bg_steppe')) + close() + stars(4, 4) + pic(G('cow_01'), 76, 220, 300)
    + pic(A('char_girl'), 440, 240, 300) + pic(A('char_friend'), 560, 232, 310)
    + at(746, 96, 470, 0, `<small class="lab">БІЛЕСІҢ БЕ?</small><h2 style="font-size:31px;margin:12px 0 10px">Құрандағы ең ұзын сүре — «Бақара».</h2><p style="font-size:24px">Бұл сөз <b class="nm">«Сиыр»</b> деген мағына береді.</p><div style="margin-top:8px">${AR('سُورَةُ الْبَقَرَة', 38)}</div>`, 'padding:30px 34px', 'card')
    + btn(`Келесі ${svg('next', 26, '#fff', 3)}`, 960, 470, 240) + pill(`<img src="${A('reward_star')}" style="height:34px">+4 жұлдыз`, 756, 474)
    + confetti(24, (x, y) => x > 720 || y > 200),

  // ===== 2. Әліппе: араб әріптері =====
  '2_1_letters': () => scene(R('bg_night')) + close() + stars(0, 3)
    + at(0, 34, 1266, 0, '<h2 style="font-size:40px;color:#fff">Әріпті таңда</h2><p style="color:#CFC6FF;font-size:22px;margin-top:6px">Араб әліпбиі · оңнан солға оқимыз</p>', 'text-align:center')
    + [...LET].reverse().map(([ch, n, c], i) => { const sel = ch === 'ب'; return at(150 + i * 250, 170, 220, 270, `<div class="lt">${glyph(ch, 150, c)}</div><b>${n}</b>`, sel ? 'transform:translateY(-14px) rotate(-3deg) scale(1.06);box-shadow:0 0 0 7px #F2B84B,0 0 46px 10px rgba(242,184,75,.55)' : '', 'ltile'); }).join('')
    + hand(812, 390) + pic(A('mask_fanous'), 40, 380, 150, 'transform:rotate(-6deg)') + pic(A('mask_fanous'), 1100, 396, 130, 'transform:rotate(7deg)')
    + sparks([[396, 150, 30], [640, 440, 22], [120, 200, 18], [1150, 190, 22]], '#FFE27A'),

  '2_2_find': () => { const bub = (ch, c, x, y, s, hit) => at(x, y, s, s, glyph(ch, s * .62, c), `border-radius:50%;display:flex;align-items:center;justify-content:center;background:radial-gradient(circle,rgba(255,240,200,.32),rgba(255,240,200,.06) 70%);box-shadow:inset 0 0 0 3px rgba(255,255,255,.35)${hit ? ',0 0 0 7px #F2B84B,0 0 50px 14px rgba(255,214,110,.7)' : ''}`);
    return scene(R('bg_night')) + close() + stars(1, 3)
      + bub('ت', '#2FB08A', 120, 250, 170) + bub('ب', '#E5527D', 330, 110, 190, 1) + bub('ا', '#F2A33A', 600, 260, 160) + bub('ث', '#4A8FE0', 840, 150, 170) + bub('ب', '#E5527D', 1010, 300, 170) + bub('ت', '#2FB08A', 760, 380, 130)
      + trail(430, 200, 520, -40, 690, 90) + pic(A('char_girl'), 640, 40, 200, 'transform:rotate(16deg);filter:drop-shadow(0 12px 10px rgba(0,0,30,.35))') + hand(450, 250, 86, -12)
      + say(56, 100, 'Би әрпін тап! &nbsp;' + AR('ب', 34, '#E5527D', 'line-height:0'), 'tl'); },

  '2_3_trace': () => scene(R('bg_night')) + close() + stars(2, 3) + GRAIN + bTrace(58)
    + at(0, 36, 1266, 0, '<h2 style="font-size:36px;color:#fff">Әріпті сызып шық</h2>', 'text-align:center')
    + pill(`${svg('arrowL', 26, '#5A3FB0', 2.8)} Оңнан солға`, 1010, 120) + at(70, 120, 150, 150, glyph('ب', 110, '#E5527D'), 'display:flex;align-items:center;justify-content:center', 'mini'),

  '2_4_done': () => scene(R('bg_night')) + at(133, -340, 1000, 1000, '', 'border-radius:50%;background:repeating-conic-gradient(rgba(255,233,160,.22) 0 9deg,transparent 9deg 22deg);-webkit-mask:radial-gradient(closest-side,#000 40%,transparent)')
    + close() + stars(3, 3) + GRAIN + bTrace(100, false) + pic(A('char_girl'), 1010, 250, 300, 'transform:rotate(6deg)')
    + sparks([[350, 160, 40], [900, 150, 34], [610, 120, 26], [300, 330, 22], [960, 330, 28], [700, 500, 20]], '#FFE27A')
    + at(0, 36, 1266, 0, `<div class="ok" style="font-size:30px">Машаллаһ! Бұл — Би ${AR('ب', 34, '#fff', 'line-height:0')}</div>`, 'text-align:center') + confetti(30, (x, y) => (x > 320 && x < 960 && y > 180 && y < 500)),

  '2_5_word': () => scene(R('bg_night')) + close() + stars(3, 3)
    + at(80, 110, 380, 380, '', 'border-radius:50%;background:radial-gradient(closest-side,rgba(255,240,200,.55),rgba(255,240,200,0))') + pic(G('words_02'), 130, 120, 360)
    + at(500, 110, 410, 330, `<div>${AR('<span style="color:#E5527D">بَـ</span>طَّة', 108, '#2B1F5C')}</div><h2 style="font-size:46px;margin-top:-6px">Үйрек</h2><p class="mut" style="font-size:23px;margin-top:6px">«Батта» · <b style="color:#E5527D">Би</b> әрпінен басталады</p>`, 'text-align:center;padding-top:22px', 'card')
    + at(950, 96, 0, 0, arch('boyA', 250, 260, 1.05, .5, .6, '#1F9D7A')) + at(940, 380, 270, 0, '<h3 style="color:#fff;font-size:24px;text-align:center">Жүсіппен бірге айт</h3>')
    + at(1020, 440, 110, 110, MIC(54), '', 'mic') + at(500, 470, 410, 70, `${svg('sound', 34, '#5A3FB0', 2.4)}<b style="font-size:26px">Тыңдау</b>`, 'display:flex;align-items:center;justify-content:center;gap:14px', 'card'),

  // ===== 3. Дастарқан =====
  '3_1_table': () => scene(R('bg_room')) + GRAIN + ali() + table() + plate()
    + close() + stars(0, 3) + say(780, 110, 'Қарным ашты!<br>Маған не бересің?', 'bl2'),

  '3_2_choose': () => scene(R('bg_room')) + GRAIN + ali() + table() + plate() + at(0, 0, 1266, 585, '', 'background:rgba(43,31,92,.42)')
    + close() + stars(0, 3) + at(0, 40, 1266, 0, '<h2 style="font-size:38px;color:#fff">Әлиге не береміз?</h2>', 'text-align:center')
    + FOOD.map(([f, t], i) => at(118 + i * 262, 124, 240, 290, `<div class="apic" style="background:${['#F8E3CF', '#FFF0C9', '#FDE1E1', '#E6F1FB'][i]}"><img src="${G(f)}" style="max-height:170px;max-width:200px"></div><b>${t}</b>${i ? '' : `<div class="tick">${svg('check', 30, '#fff', 3.4)}</div>`}`, i ? '' : 'transform:rotate(-3deg) scale(1.06);box-shadow:0 0 0 7px #1F9D7A,0 16px 30px rgba(0,0,0,.3)', 'acard')).join('')
    + hand(300, 360),

  '3_3_bismillah': () => scene(R('bg_room')) + GRAIN + ali() + table() + plate()
    + `<svg width="1266" height="585" style="position:absolute;left:0;top:0"><path d="M230 300 Q 400 140 600 410" fill="none" stroke="#fff" stroke-width="5" stroke-dasharray="3 14" stroke-linecap="round"/></svg>`
    + pic(G('food_01'), 170, 250, 120, 'opacity:.22') + pic(G('food_01'), 300, 210, 125, 'opacity:.45') + pic(G('food_01'), 440, 250, 135, 'filter:drop-shadow(0 12px 12px rgba(43,31,92,.3))') + hand(520, 330, 92, -24)
    + close() + stars(1, 3) + say(780, 100, `<span>${AR('بِسْمِ ٱللَّٰهِ', 40, '#5A3FB0', 'line-height:1.1')}<br>Бисмиллаһ!</span>`, 'bl2')
    + pill('Ас алдында «Бисмиллаһ» дейміз', 66, 112),

  '3_4_eat': () => scene(R('bg_room')) + GRAIN + ali() + table() + plate() + pic(G('food_01'), 548, 404, 110) + pic(G('food_02'), 250, 430, 104) + pic(G('food_04'), 900, 380, 140)
    + close() + stars(3, 3) + say(780, 100, 'Әлхамдулиллаһ!<br>Рахмет, Айша!', 'bl2')
    + at(56, 112, 360, 0, `<small class="lab" style="margin-bottom:12px">ДАСТАРҚАН ӘДЕБІ</small>${['«Бисмиллаһ» деді', 'Оң қолмен жеді', '«Әлхамдулиллаһ» деді'].map(t => `<div class="chk"><span>${svg('check', 22, '#fff', 3.4)}</span>${t}</div>`).join('')}`, 'padding:24px 26px', 'card')
    + sparks([[700, 60, 30], [1120, 260, 26], [460, 120, 22]], '#FFE27A') + confetti(22, (x, y) => (x < 440 && y < 360) || (x > 760 && y < 260) || y > 380),

  // ===== 4. Дәрет =====
  '4_1_start': () => scene(R('bg_wash')) + close() + steps(WUDU, 0)
    + pic(A('char_friend'), 120, 130, 440) + pic(G('wash_items_02'), 860, 300, 200) + pic(G('towel'), 1040, 400, 100)
    + say(420, 150, 'Дәрет алайық!<br>Алдымен ниет етіп,<br>«Бисмиллаһ» дейміз.', 'bl') + btn(`Бастау ${svg('next', 26, '#fff', 3)}`, 470, 420, 250),

  '4_2_soap': () => veil(R('bg_wash'), .0) + close() + steps(WUDU, 1) + GRAIN
    + pic(G('hands_01'), 190, 170, 420) + pic(G('hands_02'), 690, 165, 425) + dirt(230, 270) + dirt(760, 260)
    + bubbles(400, 330, 16, 34) + bubbles(860, 320, 6, 26) + pic(G('wash_items_01'), 600, 230, 120, 'transform:rotate(-18deg);filter:drop-shadow(0 10px 10px rgba(30,60,90,.3))')
    + pic(G('wash_items_01'), 660, 190, 110, 'transform:rotate(-12deg);opacity:.25')
    + say(70, 104, 'Қолыңды сабынмен жу!', 'tl'),

  '4_3_water': () => scene(R('bg_wash')) + close() + steps(WUDU, 1)
    + pic(G('hands_01'), 190, 170, 420) + pic(G('hands_02'), 690, 165, 425) + bubbles(300, 330, 7, 24)
    + `<svg width="1266" height="585" style="position:absolute;left:0;top:0"><path d="M1004 262 C 996 300 950 340 915 400" fill="none" stroke="#9BD8F7" stroke-width="22" stroke-linecap="round" opacity=".92"/><path d="M1000 272 C 992 304 952 340 922 392" fill="none" stroke="#fff" stroke-width="5" stroke-linecap="round" opacity=".8"/></svg>`
    + pic(G('wash_items_02'), 990, 60, 210, 'transform:scaleX(-1) rotate(100deg)') + drops([[860, 420, 22], [960, 400, 18], [880, 480, 24], [990, 460, 16], [800, 470, 18], [930, 520, 20]])
    + pill('Оң қолдан бастаймыз', 820, 520) + at(70, 110, 0, 0, `<div class="cnt">${[1, 1, 0].map(o => `<i class="${o ? 'on' : ''}"></i>`).join('')}<b>2 / 3</b></div>`)
    + say(70, 190, 'Қолды үш рет жуамыз', 'tl'),

  '4_4_face': () => scene(R('bg_wash')) + close() + steps(WUDU, 4)
    + pic(A('face_09'), 383, 96, 470, 'filter:drop-shadow(0 12px 16px rgba(30,60,90,.25))') + drops([[420, 330, 22], [852, 340, 20], [600, 548, 22], [660, 556, 16], [540, 530, 14], [880, 410, 16]])
    + `<svg width="1266" height="585" style="position:absolute;left:0;top:0"><g fill="none" stroke="#7CCBF5" stroke-width="7" stroke-linecap="round" opacity=".9"><path d="M440 250 q-30 40 -14 90"/><path d="M836 250 q30 40 14 90"/><path d="M560 520 q50 26 110 0"/></g></svg>`
    + sparks([[420, 150, 30], [860, 180, 26], [880, 400, 22]], '#fff') + pic(G('wash_items_02'), 980, 300, 220, 'transform:rotate(-12deg)')
    + at(70, 110, 0, 0, `<div class="cnt">${[1, 0, 0].map(o => `<i class="${o ? 'on' : ''}"></i>`).join('')}<b>1 / 3</b></div>`) + say(70, 190, 'Енді бетіңді жу', 'tl'),

  '4_5_done': () => scene(R('bg_wash')) + at(-100, -300, 800, 800, '', 'border-radius:50%;background:repeating-conic-gradient(rgba(255,240,190,.45) 0 9deg,transparent 9deg 22deg);-webkit-mask:radial-gradient(closest-side,#000 35%,transparent)') + close() + steps(WUDU, 8)
    + pic(A('char_friend'), 170, 120, 450, 'filter:drop-shadow(0 0 26px rgba(255,236,170,.95))') + sparks([[150, 160, 34], [400, 190, 28], [130, 420, 24], [420, 400, 30], [300, 110, 20]], '#FFE27A')
    + at(560, 120, 600, 0, `<h1 style="font-size:52px">Машаллаһ, Әли!</h1><p style="font-size:27px;margin:14px 0 22px">Дәрет алдың. Енді намазға дайынсың!</p><div style="display:flex;gap:14px"><div class="pill"><img src="${A('reward_star')}" style="height:34px">+8 жұлдыз</div><div class="pill"><img src="${A('leaf_green')}" style="height:34px">+1 жапырақ</div></div>`, 'padding:34px 40px', 'card')
    + btn(`Келесі ${svg('next', 26, '#fff', 3)}`, 600, 420, 250) + confetti(26, (x, y) => x > 540 || (x > 120 && x < 470 && y > 100)),
};

// ---------- games 5–8 ----------
const face = (who, d, k = 2, ring = '#fff', b = 4) => { const p = place(who, d, d, k, .5, .52); return `<div style="width:${d}px;height:${d}px;border-radius:50%;flex:none;box-shadow:0 0 0 ${b}px ${ring},0 4px 12px rgba(43,31,92,.2);background:url('${p.s}') ${p.x}px ${p.y}px/${p.W}px ${p.H}px no-repeat"></div>`; };
const words = (list, hi, fs, st = '') => `<div class="ayah" style="font-size:${fs}px;${st}">${list.map((w, i) => `<span class="${hi[i] || ''}">${w}</span>`).join('')}</div>`;
const A1 = ['بِسْمِ', 'اللَّهِ', 'الرَّحْمَٰنِ', 'الرَّحِيمِ'], A2 = ['الْحَمْدُ', 'لِلَّهِ', 'رَبِّ', 'الْعَالَمِينَ'];
const SURA = ['Тыңда', 'Қайтала', 'Құрастыр', 'Жатта'], FAM = ['Таны', 'Қайтала', 'Тап', 'Көмектес'], NIGHT = ['Тіс', 'Дұға', 'Шам'];
const dim = (bg, k = .5) => at(0, 0, 1266, 585, '', `background:url('${bg}') center/cover;filter:brightness(${k}) saturate(.8)`);
const BLANKET = 'polygon(559px 339px,593px 299px,680px 280px,803px 271px,1063px 314px,1080px 481px,606px 440px)';
const bed = (k = 1) => { const f = k < 1 ? `filter:brightness(${k}) saturate(.8)` : '';
  return at(0, 0, 1266, 585, '', `background:url('${R('bg_bedroom')}') center/cover;${f}`) + pic(A('face_09'), 528, 178, 150, `transform:rotate(-72deg);${f}`)
    + at(0, 0, 1266, 585, '', `background:url('${R('bg_bedroom')}') center/cover;clip-path:${BLANKET};${f}`); };
Object.assign(screens, {
  // ===== 5. Сүре жаттайық =====
  '5_1_pick': () => scene(R('bg_mosque')) + close() + stars(0, 3)
    + at(0, 30, 1266, 0, '<div class="title">Сүре жаттайық</div>', 'text-align:center')
    + [['الفَاتِحَة', 'Фатиха', 7, '#FCE6C9'], ['الإِخْلَاص', 'Ықылас', 4, '#DDF1D6'], ['الفَلَق', 'Фәләқ', 5, '#E4E9FB'], ['النَّاس', 'Нас', 6, '#FBE3EC']].map(([ar, kz, n, bg], i) =>
      at(118 + i * 262, 130, 240, 300, `<div class="apic" style="background:${bg};height:180px">${AR(ar, 56, '#2B1F5C')}</div><b>${kz}</b><small class="mut" style="font-size:20px;margin-top:4px">${n} аят</small>`, i ? '' : 'transform:rotate(-3deg) scale(1.07);box-shadow:0 0 0 7px #F2B84B,0 16px 30px rgba(43,31,92,.3)', 'acard')).join('')
    + hand(300, 380) + sparks([[96, 140, 28], [356, 112, 22], [1150, 400, 24]], '#F2B84B'),

  '5_2_listen': () => veil(R('bg_mosque'), .6) + close() + steps(SURA, 0) + stars(0, 3)
    + at(70, 100, 0, 0, arch('boyA', 330, 350, 1.05, .5, .6, '#1F9D7A')) + at(88, 116, 0, 40, '<u style="background:#1F9D7A"></u>Жүсіп оқиды', '', 'tag')
    + at(96, 470, 280, 14, '<i style="width:46%"></i>', '', 'bar')
    + at(440, 100, 770, 440, `<small class="lab">ФАТИХА · 1-АЯТ</small>${words(A1, ['hi', 'hi'], 64, 'margin:26px 0 18px')}<p style="font-size:30px;font-weight:800"><span style="color:#C93D67">Бисмилләһир</span>-рахманир-рахим</p><p class="mut" style="font-size:22px;margin-top:12px">Аса қамқор, ерекше мейірімді Алланың атымен</p>`, 'text-align:center;padding:30px 30px', 'card')
    + at(1120, 470, 64, 64, svg('sound', 30, '#fff', 2.4), 'background:#D94A73', 'round'),

  '5_3_repeat': () => veil(R('bg_mosque'), .6) + close() + steps(SURA, 1) + stars(1, 3)
    + at(70, 100, 0, 0, arch('girlA', 330, 350, 1.05, .5, .63, '#D94A73')) + at(88, 116, 0, 40, '<u style="background:#D94A73"></u>Бұл сен, Айша', '', 'tag')
    + at(80, 470, 310, 70, `<div class="micb">${MIC(30)}</div>${wave(16, 16)}`, 'display:flex;align-items:center;gap:16px;padding:0 18px', 'card')
    + at(440, 100, 770, 330, `<small class="lab">ФАТИХА · 1-АЯТ</small>${words(A1, ['gd', 'gd', 'gd', 'gd'], 60, 'margin:26px 0 16px')}<p style="font-size:30px;font-weight:800">Бисмилләһир-рахманир-рахим</p>`, 'text-align:center;padding:30px', 'card')
    + at(620, 462, 0, 0, '<div class="ok">Машаллаһ, дұрыс айттың!</div>') + pic(A('reward_star'), 1080, 420, 110, 'transform:rotate(12deg)') + sparks([[1060, 400, 26], [1190, 430, 20], [1170, 520, 24]]),

  '5_4_build': () => veil(R('bg_mosque'), .6) + close() + steps(SURA, 2) + stars(2, 3) + say(70, 100, 'Сөздерді ретімен қой', 'tl')
    + at(0, 184, 1266, 0, `<div class="slots">${A2.map((w, i) => `<span class="${i < 2 ? 'fill' : ''}">${i < 2 ? w : ''}</span>`).join('')}</div>`, 'display:flex;justify-content:center')
    + at(0, 462, 1266, 0, '<p style="font-size:28px;font-weight:800;text-align:center">Әлхамду лилләһи раббил-аләмин</p><p class="mut" style="font-size:22px;text-align:center;margin-top:6px">Барлық мақтау — әлемдердің Раббы Аллаһқа</p>')
    + at(880, 320, 0, 0, `<div class="wtile">${AR(A2[3], 46, '#2B1F5C')}</div>`) + at(700, 330, 0, 0, `<div class="wtile" style="opacity:.25">${AR(A2[2], 46, '#2B1F5C')}</div>`)
    + trail(740, 350, 660, 300, 560, 330, 6) + at(470, 290, 0, 0, `<div class="wtile lift">${AR(A2[2], 46, '#2B1F5C')}</div>`) + hand(540, 348, 88, -14),

  '5_5_done': () => scene(R('bg_mosque')) + close() + stars(3, 3)
    + at(70, 100, 640, 0, `<div class="path">${[1, 2, 3, 4, 5, 6, 7].map(n => `<i class="${n <= 2 ? 'on' : ''}">${n}</i>`).join('<b></b>')}</div>`)
    + pic(A('char_girl'), 150, 220, 340) + pic(A('mask_fanous'), 410, 330, 200)
    + at(700, 110, 500, 0, `<small class="lab">ФАТИХА СҮРЕСІ</small><h2 style="font-size:38px;margin:12px 0 16px">2 аятты жаттадың!</h2><p style="font-size:24px">Ертең тағы бір аят үйренеміз, ин шә Аллаһ.</p>`, 'padding:32px 36px', 'card')
    + btn(`${svg('sound', 28, '#fff', 2.4)} Анама тыңдатамын`, 720, 420, 380) + confetti(26, (x, y) => (x > 680 && y > 90) || (x < 640 && y > 200)),

  // ===== 6. Отбасым =====
  '6_1_family': () => veil(R('bg_room'), .25) + close() + stars(0, 4)
    + [['mom', 'Анам', '#D94A73'], ['dad', 'Әкем', '#3A9BD9'], ['apa', 'Әжем', '#F2B84B'], ['ata', 'Атам', '#1F9D7A']].map(([w, t, c], i) =>
      at(250 + i * 240, 120 + (i % 2) * 18, 0, 0, arch(w, 200, 240, 1.25, .5, .5, c) + `<div class="ptag">${t}</div>`, i === 2 ? 'transform:scale(1.08);filter:drop-shadow(0 0 22px rgba(255,214,110,.95))' : '')).join('')
    + pic(A('char_girl'), 40, 250, 320) + say(70, 104, 'Бұл кім?', 'tl') + hand(900, 250, 90, -10),

  '6_2_repeat': () => veil(R('bg_room'), .55) + close() + steps(FAM, 1) + stars(1, 4)
    + at(80, 92, 0, 0, arch('apa', 380, 400, 1.2, .5, .5, '#F2B84B')) + at(98, 108, 0, 40, '<u style="background:#F2B84B"></u>Әжем', '', 'tag')
    + at(520, 120, 380, 190, '<span style="font-size:78px;font-weight:800">Әже</span><span class="syl">Ә · же</span>', 'display:flex;align-items:center;justify-content:center;gap:22px', 'card')
    + at(960, 110, 0, 0, face('girlA', 220, 1.2, '#D94A73', 7)) + at(938, 344, 270, 0, '<h3 style="text-align:center;font-size:24px">Сен айт!</h3>')
    + at(520, 350, 380, 80, `<div class="micb">${MIC(30)}</div>${wave(20, 14)}`, 'display:flex;align-items:center;gap:16px;padding:0 20px', 'card')
    + at(1010, 410, 120, 120, MIC(58), '', 'mic'),

  '6_3_find': () => scene(R('bg_room')) + close() + steps(FAM, 2) + stars(2, 4)
    + pic(A('char_mom'), 300, 210, 360) + pic(A('char_dad'), 470, 200, 370) + pic(A('char_grandpa'), 650, 236, 330)
    + at(840, 218, 220, 360, '', 'border-radius:50%;box-shadow:0 0 0 7px rgba(255,255,255,.9),0 0 46px 16px rgba(255,214,110,.85)') + pic(A('char_grandma'), 872, 244, 320) + hand(1010, 450, 86, -10)
    + trail(950, 250, 820, -10, 640, 120) + pic(A('char_girl'), 500, 30, 200, 'transform:rotate(-14deg);filter:drop-shadow(0 12px 10px rgba(43,31,92,.25))')
    + say(56, 104, 'Әжеңді тап!', 'tl'),

  '6_4_help': () => scene(R('bg_room')) + close() + steps(FAM, 3) + stars(3, 4)
    + pic(A('char_grandma'), 900, 200, 370) + say(620, 110, 'Рахмет, қызым!<br>Аллаһ разы болсын!', 'br')
    + pic(G('bedtime_05'), 560, 330, 90, 'opacity:.22') + pic(G('bedtime_05'), 660, 300, 96, 'opacity:.45') + pic(G('bedtime_05'), 770, 280, 104, 'filter:drop-shadow(0 10px 10px rgba(43,31,92,.3))') + hand(820, 350, 86, -20)
    + at(56, 180, 470, 0, `<small class="lab">ҮЛКЕНДІ СЫЙЛА</small><h2 style="font-size:34px;margin:12px 0 22px">Әжеңе бір стақан су апар</h2>
<div class="done"><span class="box">${svg('check', 28, '#fff', 3.4)}</span><b>Шынымен жасадым</b><span class="by">${face('mom', 44, 2, '#fff', 2)}анасы белгіледі</span></div>`, 'padding:30px 32px', 'card'),

  '6_5_tree': () => at(0, 0, 1266, 585, '', 'background:linear-gradient(160deg,#F1FAF0,#D3EEDF)') + close() + stars(4, 4)
    + pic(A('tree_full'), 150, 60, 500) + pic(A('leaf_gold'), 400, 170, 80, 'transform:rotate(-20deg);filter:drop-shadow(0 0 18px rgba(255,200,60,.95))') + sparks([[380, 140, 30], [480, 200, 24], [370, 260, 20]], '#F2B84B')
    + at(700, 120, 500, 0, `<small class="lab">ИГІ ІСТЕР АҒАШЫ</small><h2 style="font-size:40px;margin:12px 0 16px">Жаңа алтын жапырақ!</h2><p style="font-size:24px;display:flex;align-items:center;gap:14px">${face('apa', 56, 1.3, '#F2B84B', 3)} Әжеңе су апардың</p>`, 'padding:32px 36px', 'card')
    + btn(`Келесі ${svg('next', 26, '#fff', 3)}`, 720, 420, 250) + confetti(20, (x, y) => x > 680 || (x > 120 && x < 660 && y > 40)),

  // ===== 7. Ұйқы алдында =====
  '7_1_teeth': () => dim(R('bg_bedroom'), .55) + close() + steps(NIGHT, 0) + stars(0, 3)
    + pic(G('bedtime_03'), 400, 100, 440) + at(400, 100, 0, 0, bubbles(160, 250, 22, 30).replace(/244,196,236/g, '255,255,255').replace(/214,170,240/g, '225,240,255'))
    + pic(G('bedtime_01'), 640, 70, 360, 'transform:rotate(58deg);filter:drop-shadow(0 10px 10px rgba(0,0,30,.35))') + pic(G('bedtime_01'), 610, 110, 360, 'transform:rotate(66deg);opacity:.2')
    + sparks([[480, 150, 26], [560, 470, 20]], '#fff') + pic(G('bedtime_04'), 1000, 330, 200, 'transform:rotate(-8deg)') + pic(G('bedtime_05'), 1100, 400, 130)
    + say(70, 104, 'Тісіңді тазала!', 'tl') + at(70, 190, 0, 0, `<div class="cnt">${[1, 1, 0, 0].map(o => `<i class="${o ? 'on' : ''}" style="border-radius:8px;height:26px"></i>`).join('')}<b>50%</b></div>`),

  '7_2_clean': () => dim(R('bg_bedroom'), .55) + close() + steps(NIGHT, 1) + stars(1, 3)
    + at(240, 60, 460, 460, '', 'border-radius:50%;background:radial-gradient(closest-side,rgba(255,250,220,.6),transparent)') + pic(G('bedtime_02'), 290, 100, 420)
    + sparks([[300, 110, 40], [640, 150, 30], [620, 420, 34], [300, 420, 24]], '#fff')
    + at(740, 130, 450, 0, `<h2 style="font-size:42px">Жарқырап тұр!</h2><p style="font-size:24px;margin:14px 0 0">Пайғамбарымыз (с.ғ.с.) тіс тазалауды жақсы көретін.</p>`, 'padding:32px 36px', 'card') + btn(`Келесі ${svg('next', 26, '#fff', 3)}`, 760, 410, 250),

  '7_3_dua': () => bed() + close() + steps(NIGHT, 1) + stars(1, 3)
    + at(40, 352, 720, 0, `<small class="lab">ҰЙЫҚТАР АЛДЫНДАҒЫ ДҰҒА</small><div style="margin:14px 0 4px">${AR('بِاسْمِكَ اللَّهُمَّ أَمُوتُ وَأَحْيَا', 46, '#5A3FB0')}</div><p style="font-size:27px;font-weight:800">Бисмикә Аллаһуммә әмуту уә ахйа</p><p class="mut" style="font-size:21px;margin-top:8px">Аллаһым, Сенің атыңмен ұйықтап, Сенің атыңмен оянамын</p>`, 'padding:22px 30px', 'card')
    + at(800, 470, 0, 0, `<div class="pill" style="height:64px;font-size:24px"><span class="micb" style="width:46px;height:46px">${MIC(26)}</span>Бірге айт</div>`),

  '7_4_night': () => bed(.38) + close() + steps(NIGHT, 3) + stars(3, 3)
    + at(118, 240, 100, 70, '', 'background:radial-gradient(closest-side,rgba(10,10,40,.55),transparent)') + hand(176, 270, 90, -22)
    + at(700, 110, 0, 0, '<span style="font:800 58px TT;color:#FFE9A8;letter-spacing:4px">z z Z</span>', 'transform:rotate(-12deg)')
    + sparks([[160, 90, 22], [420, 60, 16], [520, 130, 20], [700, 70, 14]], '#FFE9A8')
    + at(0, 470, 1266, 0, '<div class="ok" style="background:#5A3FB0;box-shadow:0 6px 0 #3E2A85">Тыныш түн, Әли!</div>', 'text-align:center'),

  // ===== 8. Сәлем бер =====
  '8_1_guests': () => scene(A('bg_day').replace('.png', '.jpg')) + close() + stars(0, 3)
    + pic(A('char_grandpa'), 860, 220, 330) + pic(A('char_grandma'), 1040, 236, 320) + pic(A('char_girl'), 120, 230, 330)
    + say(330, 120, 'Қонақтар келді!<br>Не дейміз?', 'bl'),

  '8_2_choose': () => scene(A('bg_day').replace('.png', '.jpg')) + at(0, 0, 1266, 585, '', 'background:rgba(43,31,92,.42)') + close() + stars(0, 3)
    + at(0, 40, 1266, 0, '<h2 style="font-size:38px;color:#fff">Атаңа не дейсің?</h2>', 'text-align:center')
    + [['Ассаламу алейкум!', 'السَّلَامُ عَلَيْكُمْ', 1], ['Қайырлы түн!', '', 0], ['Рахмет!', '', 0]].map(([t, ar, ok], i) =>
      at(130 + i * 345, 150, 315, 250, `${ar ? AR(ar, 40, '#5A3FB0') : `<div style="height:58px"></div>`}<b style="font-size:30px;display:block;margin-top:14px">${t}</b>${ok ? `<div class="tick">${svg('check', 30, '#fff', 3.4)}</div>` : ''}`, `display:flex;flex-direction:column;justify-content:center;text-align:center;${ok ? 'box-shadow:0 0 0 7px #1F9D7A,0 16px 30px rgba(0,0,0,.3);transform:rotate(-2deg) scale(1.05)' : ''}`, 'card')).join('')
    + hand(330, 340),

  '8_3_repeat': () => veil(A('bg_day').replace('.png', '.jpg'), .6) + close() + stars(1, 3)
    + at(80, 80, 0, 0, arch('boyA', 330, 330, 1.05, .5, .6, '#1F9D7A')) + at(856, 80, 0, 0, arch('girlA', 330, 330, 1.05, .5, .63, '#D94A73'))
    + at(98, 96, 0, 40, '<u style="background:#1F9D7A"></u>Жүсіп', '', 'tag') + at(874, 96, 0, 40, '<u style="background:#D94A73"></u>Бұл сен', '', 'tag')
    + at(440, 110, 386, 280, `<small class="lab">БІРГЕ АЙТ!</small><div style="margin-top:20px">${AR('السَّلَامُ عَلَيْكُمْ', 50)}</div><h2 style="font-size:36px">Ассаламу алейкум</h2>`, 'text-align:center;padding-top:30px', 'card')
    + at(578, 440, 110, 110, MIC(54), '', 'mic') + at(80, 460, 330, 70, wave(24, 24), 'display:flex;align-items:center;justify-content:center', 'card'),

  '8_4_reply': () => scene(A('bg_day').replace('.png', '.jpg')) + close() + stars(3, 3)
    + pic(A('char_grandpa'), 860, 220, 330) + pic(A('char_grandma'), 1040, 236, 320) + pic(A('char_girl'), 620, 240, 320)
    + say(700, 100, 'Уа алейкум ассалам,<br>балапаным!', 'br')
    + at(56, 150, 500, 0, `<small class="lab">БІЛЕСІҢ БЕ?</small><h2 style="font-size:32px;margin:12px 0 12px">Пайғамбарымыз (с.ғ.с.): «Араларыңда сәлемді таратыңдар», — деген.</h2>`, 'padding:30px 34px', 'card')
    + pill(`<img src="${A('reward_star')}" style="height:34px">+3 жұлдыз`, 70, 460) + confetti(22, (x, y) => (x < 580 && y > 130) || x > 600 && y > 90),
});

Object.assign(screens, {
  // ===== style test: painterly picture book =====
  '9_1_dinner': () => at(0, 0, 1266, 585, '', `background:url('${R('paint_dinner')}') center 25%/cover`) + at(0, 0, 1266, 585, '', 'background:linear-gradient(180deg,rgba(40,20,10,.25),transparent 30%)') + close() + stars(0, 3)
    + at(110, 96, 0, 0, `<div class="talk"><b>Бисмиллаһ деп алыңдар,<br>балапандарым!</b><i>Скажите «Бисмиллях» и берите, мои птенчики!</i></div>`)
    + at(28, 470, 0, 0, `<div class="pill" style="height:66px;font-size:24px"><span class="micb" style="width:48px;height:48px">${MIC(26)}</span>Немерелер не дейді? Қайтала!</div>`),
});
Object.assign(screens, {
  // ===== dinner-style scenes: the picture is the whole screen, UI on top =====
  'T_1_table': () => scene(R('sc_table'), 'center 15%') + close() + stars(0, 3) + say(700, 150, 'Қарным ашты!<br>Маған не бересің?', 'bl2')
    + at(690, 330, 0, 0, `<div style="display:flex;gap:14px">${FOOD.map(([f, t], i) => `<div class="mini2${i ? '' : ' sel'}"><img src="${G(f)}"><b>${t}</b></div>`).join('')}</div>`) + hand(780, 440),
  'T_2_steppe': () => scene(R('sc_steppe'), 'center 25%') + close() + stars(4, 4)
    + at(836, 250, 400, 0, `<small class="lab">БІЛЕСІҢ БЕ?</small><h2 style="font-size:30px;margin:10px 0 8px">Құрандағы ең ұзын сүре — «Бақара».</h2><p style="font-size:22px">Бұл сөз <b class="nm">«Сиыр»</b> деген мағына береді.</p><div style="margin-top:4px">${AR('سُورَةُ الْبَقَرَة', 34)}</div>`, 'padding:24px 30px', 'card')
    + say(836, 120, 'Сиыр! Қайтала!', 'tl'),
  'T_3_wash': () => scene(R('sc_wash'), 'center 20%') + close() + steps(WUDU, 1)
    + at(700, 130, 0, 0, `<div class="cnt">${[1, 1, 0].map(o => `<i class="${o ? 'on' : ''}"></i>`).join('')}<b>2 / 3</b></div>`)
    + say(700, 210, 'Қолды үш рет жуамыз', 'tl') + pill('Оң қолдан бастаймыз', 700, 300),
});
// ===== Kazakh speech / language app (no religious content), render: OUT=logoped node games.js K =====
const crop = (src, rx, ry, rw, rh, w, h, st = '') => `<div style="width:${w}px;height:${h}px;border-radius:22px;background:url('${src}') ${(-rx * w / rw).toFixed(1)}px ${(-ry * h / rh).toFixed(1)}px/${(2048 * w / rw).toFixed(1)}px ${(1152 * h / rh).toFixed(1)}px no-repeat;${st}"></div>`;
const kcard = (inner, t, sub, x, y, sel, w = 230) => at(x, y, w, 0, `${inner}<b>${t}</b>${sub ? `<small class="mut" style="font-size:17px">${sub}</small>` : ''}`, sel ? 'transform:rotate(-3deg) scale(1.06);box-shadow:0 0 0 7px #D94A73,0 16px 30px rgba(43,31,92,.3)' : '', 'acard');
const balloon = (x, y, c, t, r = 52, pop) => at(x, y, r * 2, r * 2.9, `<svg width="${r * 2}" height="${r * 2.9}" viewBox="0 0 100 145"><path d="M50 100 Q 46 120 54 145" stroke="#7A6A8C" stroke-width="2" fill="none"/><ellipse cx="50" cy="50" rx="46" ry="52" fill="${c}" stroke="rgba(43,31,92,.35)" stroke-width="2"/><path d="M45 101 L55 101 L50 94Z" fill="${c}"/><ellipse cx="34" cy="30" rx="9" ry="14" fill="#fff" opacity=".45"/></svg><span style="position:absolute;left:0;right:0;top:${r * .62}px;text-align:center;font:800 ${r * .62}px TT;color:#fff;text-shadow:0 2px 4px rgba(0,0,0,.25)">${t}</span>`, pop ? 'filter:drop-shadow(0 0 18px rgba(255,230,120,.95))' : '');
const tr = t => `<i class="ru">${t}</i>`;
const KS = ['Тыңда', 'Қайтала', 'Тап', 'Жеңіс'];
Object.assign(screens, {
  'K0_home': () => at(0, 0, 1266, 585, '', 'background:linear-gradient(160deg,#FFF6E6,#FFE7C6)') + at(40, 26, 0, 0, face('kzG', 74, 1.5, '#F2B84B', 4)) + at(132, 30, 0, 0, '<small class="mut">Сәлем,</small><h2 style="font-size:34px">Айым!</h2>')
    + at(700, 36, 0, 0, `<div style="display:flex;gap:12px"><div class="pill"><img src="${A('reward_star')}" style="height:32px">36</div><div class="pill">5 күн қатарынан</div><div class="pill">Ата-анаға</div></div>`)
    + [['k_hug', 40, 260, 900, 506, 'Сөздер', 'Жануарлар, тағам, үй'], ['k_crow', 250, 120, 900, 506, 'Дыбыстар', 'Қ, Ғ, Ң, Р…'], ['k_dinner', 20, 300, 1300, 731, 'Әжемен сөйлесейік', 'Күнделікті сөйлеу'], ['k_wash', 300, 80, 900, 506, 'Күн тәртібі', 'Жуыну, тамақ, ұйқы'], ['k_family', 300, 300, 1300, 731, 'Отбасым', 'Ана, әке, әже, ата'], ['k_mirror', 0, 0, 1100, 619, 'Тіл жаттығуы', 'Артикуляция']].map(([n, rx, ry, rw, rh, t, sub], i) =>
      at(40 + (i % 3) * 400, 126 + Math.floor(i / 3) * 228, 380, 212, crop(R(n), rx, ry, rw, rh, 380, 212, 'border-radius:28px') + `<div class="tcap"><b>${t}</b><span>${sub}</span></div>`, 'border-radius:28px;overflow:hidden;box-shadow:0 10px 24px rgba(60,30,10,.22)')).join(''),

  'K1_1_pick': () => scene(R('k_pick'), 'center 30%') + close() + stars(0, 4) + say(250, 90, 'Кімнің атын айтамыз?', 'bl')
    + kcard(crop(R('k_find'), 40, 360, 470, 403, 206, 176), 'Сиыр', 'корова', 430, 200, 1) + kcard(crop(R('k_find'), 640, 330, 380, 326, 206, 176), 'Жылқы', 'лошадь', 690, 210, 0) + kcard(crop(R('k_find'), 180, 730, 260, 223, 206, 176), 'Ешкі', 'коза', 950, 210, 0)
    + hand(600, 420),
  'K1_2_video': () => veil(R('k_hug'), .55) + close() + steps(KS, 0) + stars(0, 4)
    + at(80, 96, 0, 0, arch('kzB', 380, 380, 1.15, .5, .55, '#1F9D7A')) + at(98, 112, 0, 40, '<u style="background:#1F9D7A"></u>Ерлан айтады', '', 'tag') + at(100, 494, 340, 14, '<i style="width:58%"></i>', '', 'bar')
    + at(540, 96, 0, 0, crop(R('k_hug'), 800, 150, 600, 600, 360, 360, 'border-radius:34px;box-shadow:0 0 0 7px #fff,0 12px 28px rgba(43,31,92,.25)'))
    + at(940, 170, 290, 0, `<h1 style="font-size:66px">Сиыр</h1><div style="margin:10px 0 12px"><span class="syl">Си · ыр</span></div>${tr('корова')}`, 'text-align:center;padding:26px 0', 'card')
    + at(1030, 420, 110, 110, svg('sound', 50, '#fff', 2.2), 'border-radius:50%;background:#D94A73;display:flex;align-items:center;justify-content:center;box-shadow:0 0 0 12px rgba(217,74,115,.2)'),
  'K1_3_repeat': () => veil(R('k_hug'), .55) + close() + steps(KS, 1) + stars(1, 4)
    + at(80, 96, 0, 0, arch('kzG', 380, 380, 1.15, .5, .6, '#D94A73')) + at(98, 112, 0, 40, '<u style="background:#D94A73"></u>Бұл сен, Айым', '', 'tag')
    + at(96, 494, 350, 66, `<div class="micb">${MIC(28)}</div>${wave(20, 20)}`, 'display:flex;align-items:center;gap:16px;padding:0 18px', 'card')
    + at(560, 96, 0, 0, crop(R('k_hug'), 800, 150, 600, 600, 340, 340, 'border-radius:34px;box-shadow:0 0 0 7px #fff,0 12px 28px rgba(43,31,92,.25)')) + at(600, 70, 0, 0, '<div class="bubble">«Сиыр!»</div>')
    + at(930, 150, 0, 0, '<div class="ok">Жарайсың, Айым!</div>') + pic(A('reward_star'), 1010, 230, 140, 'transform:rotate(12deg);filter:drop-shadow(0 8px 10px rgba(120,60,0,.3))') + sparks([[990, 230, 30], [1170, 260, 24], [1150, 380, 30]])
    + at(930, 420, 300, 0, '<p style="font-size:22px;text-align:center;font-weight:700">Дыбыстау: <b style="color:#1F9D7A">өте жақсы</b></p>') + confetti(24, (x, y) => y > 60),
  'K1_4_find': () => scene(R('k_find'), 'center 30%') + close() + steps(KS, 2) + stars(2, 4) + say(500, 96, 'Сиырды тап!', 'tl')
    + at(28, 196, 290, 230, '', 'border-radius:50%;box-shadow:0 0 0 7px rgba(255,255,255,.9),0 0 46px 16px rgba(255,226,122,.85)') + hand(200, 330, 88, -12) + sparks([[30, 190, 28], [290, 200, 22], [260, 410, 24]], '#FFE27A'),
  'K1_5_win': () => scene(R('k_hug'), 'center 30%') + close() + stars(4, 4)
    + at(720, 110, 500, 0, `<small class="lab">ЖАҢА СӨЗ!</small><h1 style="font-size:48px;margin:10px 0 6px">Сиыр</h1>${tr('корова')}<div style="display:flex;gap:12px;margin-top:22px"><div class="pill"><img src="${A('reward_star')}" style="height:32px">+4</div><div class="pill">Сөздігің: 24 сөз</div></div>`, 'padding:30px 36px', 'card')
    + btn(`Келесі ${svg('next', 26, '#fff', 3)}`, 740, 420, 250) + confetti(28, (x, y) => (x > 700 && y > 90) || x < 640),

  'K2_1_gym': () => scene(R('k_mirror'), 'center 25%') + close() + stars(1, 4) + at(0, 26, 1266, 0, '<div class="title" style="font-size:28px">Тіл жаттығуы</div>', 'text-align:center')
    + at(760, 110, 0, 0, face('kzB', 190, 1.25, '#D94A73', 7)) + at(728, 312, 260, 0, '<div class="tag" style="height:40px"><u style="background:#D94A73"></u>Бұл сен, Ерлан</div>', 'text-align:center')
    + at(990, 110, 240, 230, `<svg width="120" height="120" viewBox="0 0 120 120"><circle cx="60" cy="60" r="50" stroke="#EEE8FA" stroke-width="12" fill="none"/><circle cx="60" cy="60" r="50" stroke="#1F9D7A" stroke-width="12" fill="none" stroke-dasharray="314" stroke-dashoffset="105" stroke-linecap="round" transform="rotate(-90 60 60)"/><text x="60" y="72" text-anchor="middle" font-family="TT" font-weight="800" font-size="34" fill="#2B1F5C">3</text></svg><b style="display:block;font-size:24px;margin-top:6px">«Шар»</b><small class="mut">Ұртыңды шардай үрле</small>`, 'text-align:center;padding:16px', 'card')
    + at(700, 380, 540, 0, `<div class="exl">${[['Шар', 1], ['Күрек', 0], ['Сағат', 0], ['Ат тұяғы', 0]].map(([t], i) => `<span class="${i === 0 ? 'on' : ''}">${i === 0 ? svg('check', 18, '#fff', 3.4) : ''}${t}</span>`).join('')}</div>`)
    + say(700, 460, 'Мұғаліммен бірге қайтала!', 'tl'),
  'K2_2_sound': () => scene(R('k_crow'), 'center 30%') + close() + stars(2, 4) + say(70, 96, 'Қарға сияқты айтшы!', 'tl')
    + at(800, 100, 420, 0, `<div style="display:flex;align-items:center;gap:22px"><div class="bigL">Қ</div><div><h2 style="font-size:36px">Қарға</h2>${tr('ворона')}<p style="font-size:24px;font-weight:800;margin-top:8px;color:#C93D67">«Қарқ-қарқ!»</p></div></div><div class="sylrow">${['Қа', 'Қо', 'Құ', 'Қы'].map((t, i) => `<span class="${i ? '' : 'on'}">${t}</span>`).join('')}</div>`, 'padding:26px 30px', 'card')
    + at(950, 430, 110, 110, MIC(54), '', 'mic'),
  'K2_3_balloons': () => scene(R('k_balloons'), 'center 70%') + close() + stars(3, 4) + say(70, 96, '«Ба» буынын тап!', 'tl')
    + balloon(430, 60, '#F2766B', 'па') + balloon(620, 120, '#7CC4F0', 'ба', 56, 1) + balloon(800, 50, '#9FD67A', 'ма') + balloon(980, 110, '#F6C553', 'та') + balloon(1120, 40, '#C9A2F0', 'ба')
    + sparks([[600, 100, 34], [740, 130, 26], [700, 270, 22]], '#FFE27A') + hand(700, 230, 86, -12),

  'K3_1_grandma': () => scene(R('k_dinner'), 'center 25%') + close() + stars(0, 3) + at(0, 22, 1266, 0, '<div class="title" style="font-size:24px">Әже тек қазақша сөйлейді</div>', 'text-align:center')
    + at(560, 90, 0, 0, `<div class="talk"><b>Тағы бауырсақ аласың ба,<br>күнім?</b>${tr('Хочешь ещё баурсаков, солнышко?')}</div>`),
  'K3_2_answer': () => scene(R('k_dinner'), 'center 25%') + at(0, 0, 1266, 585, '', 'background:rgba(43,31,92,.45)') + close() + stars(0, 3)
    + at(0, 40, 1266, 0, '<h2 style="font-size:36px;color:#fff">Әжеге не дейсің?</h2>', 'text-align:center')
    + [['Иә, рахмет, әже!', 'Да, спасибо, бабушка!', 1], ['Жоқ, тоқпын', 'Нет, я наелась', 0], ['Сәлеметсіз бе!', 'Здравствуйте!', 0]].map(([t, r, ok], i) =>
      at(120 + i * 350, 150, 320, 220, `<b style="font-size:30px;display:block">${t}</b>${tr(r)}${ok ? `<div class="tick">${svg('check', 30, '#fff', 3.4)}</div>` : ''}`, `display:flex;flex-direction:column;justify-content:center;text-align:center;gap:10px;padding:20px;${ok ? 'box-shadow:0 0 0 7px #1F9D7A,0 16px 30px rgba(0,0,0,.3);transform:rotate(-2deg) scale(1.05)' : ''}`, 'card')).join('') + hand(330, 330),
  'K3_3_say': () => scene(R('k_dinner'), 'center 25%') + close() + stars(3, 3)
    + at(600, 90, 0, 0, `<div class="talk"><b>Бәрекелді, күнім!</b>${tr('Умница, солнышко!')}</div>`)
    + at(40, 420, 0, 0, `<div class="card" style="display:flex;align-items:center;gap:18px;padding:14px 24px 14px 14px">${face('kzG', 86, 1.4, '#D94A73', 5)}<div><b style="font-size:28px">«Иә, рахмет, әже!»</b><div style="margin-top:6px">${wave(22, 22, 6, 4, 34)}</div></div></div>`) + confetti(20, (x, y) => x > 560 || y > 380),

  'K4_1_wash': () => scene(R('k_wash'), 'center 30%') + close() + stars(1, 3) + say(680, 100, 'Қолыңды жу! Не керек?', 'tl')
    + at(680, 220, 0, 0, `<div style="display:flex;gap:14px">${[['Сабын', 'мыло', 1], ['Су', 'вода', 1], ['Сүлгі', 'полотенце', 0], ['Қасық', 'ложка', 0]].map(([t, r, ok]) => `<div class="wchip ${ok ? 'yes' : ''}"><b>${t}</b>${tr(r)}</div>`).join('')}</div>`) + hand(980, 300, 86, -12),
  'K4_2_teeth': () => scene(R('k_teeth'), 'center 30%') + close() + stars(2, 3) + say(700, 100, 'Тісіңді тазала!', 'tl')
    + at(700, 200, 380, 0, `<b style="font-size:54px">1:20</b><div class="bar" style="height:16px;margin:14px 0"><i style="width:60%"></i></div><p style="font-size:22px">Жоғары — төмен, оң — сол</p>`, 'padding:24px 30px;text-align:center', 'card'),
  'K4_3_night': () => scene(R('k_bed'), 'center 30%') + close() + stars(3, 3)
    + at(680, 110, 0, 0, `<div class="talk"><b>Қайырлы түн, Айым!</b>${tr('Спокойной ночи, Айым!')}</div>`)
    + at(680, 300, 0, 0, `<div class="pill" style="height:66px;font-size:24px"><span class="micb" style="width:48px;height:48px">${MIC(26)}</span>Анаңа жауап бер</div>`),

  'K5_family': () => scene(R('k_family'), 'center 30%') + close() + stars(2, 4) + say(56, 96, 'Ата қайда?', 'tl')
    + [['Әже', 150, 290], ['Ата', 450, 340, 1], ['Ана', 625, 255], ['Әке', 830, 250], ['Айым', 190, 480]].map(([t, x, y, hi]) => at(x - 50, y, 100, 0, `<div class="ftag ${hi ? 'hi' : ''}">${t}</div>`)).join('') + hand(480, 370, 80, -14),

  'K6_parent': () => at(0, 0, 1266, 585, '', 'background:#F6F2FB') + at(40, 28, 0, 0, `<div style="display:flex;align-items:center;gap:16px">${face('kzG', 64, 1.5, '#fff', 3)}<div><h2 style="font-size:30px">Айымның аптасы</h2><small class="mut">5 жас · Ата-анаға есеп</small></div></div>`)
    + at(40, 120, 380, 200, `<small class="lab">СӨЗДІК ҚОРЫ</small><h1 style="font-size:64px;margin:8px 0">124</h1><p style="font-size:22px;color:#1F9D7A;font-weight:800">+18 осы аптада</p>`, 'padding:24px 28px', 'card')
    + at(440, 120, 380, 200, `<small class="lab">КҮН САЙЫН</small><div class="chart">${[12, 15, 9, 18, 14, 20, 16].map(v => `<i style="height:${v * 5}px"></i>`).join('')}</div><p class="mut" style="font-size:18px;margin-top:6px">орташа 15 минут</p>`, 'padding:24px 28px', 'card')
    + at(840, 120, 386, 420, `<small class="lab">ДЫБЫСТАР</small>${[['Қ', 82], ['Ғ', 46], ['Ң', 35], ['Р', 64], ['Ө', 90]].map(([l, p]) => `<div class="snd"><b>${l}</b><div class="bar" style="height:14px;flex:1"><i style="width:${p}%"></i></div><span>${p}%</span></div>`).join('')}`, 'padding:24px 28px', 'card')
    + at(40, 340, 780, 200, `<small class="lab">КЕЛЕСІ ҚАДАМ</small><h2 style="font-size:30px;margin:10px 0 8px">«Ғ» дыбысы: «Ғарыш», «Ағаш», «Бағбан»</h2><p style="font-size:21px" class="mut">Күніне 5 минут тіл жаттығуы және 3 жаңа сөз</p>`, 'padding:24px 28px', 'card'),
});

// ===== Kazakh speech app: the four step-by-step games (S*), render: OUT=logoped_games node games.js S =====
const kl = (ch, fs, c, st = '') => `<span class="kl" style="font-size:${fs}px;color:${c};--d:${Math.round(fs * .045)}px;${st}">${ch}</span>`;
const KLET = [['Ә', '#F2A33A'], ['Қ', '#E5527D'], ['Ғ', '#2FB08A'], ['Ң', '#4A8FE0'], ['Ө', '#9B59D0'], ['Ұ', '#F2766B']];
const QSTR = [['M520 150 L520 440', 100], ['M780 150 L540 300', 55], ['M560 290 L800 440 L800 500', 0]]; // Қ: stem, upper arm, lower arm + tail
const qTrace = (done) => `<svg width="1266" height="585" style="position:absolute;left:0;top:0"><g fill="none" stroke-linecap="round" stroke-linejoin="round">
${QSTR.map(([d]) => `<path d="${d}" stroke="#2B1F5C" stroke-width="96" opacity=".9"/><path d="${d}" stroke="#fff" stroke-width="82"/>`).join('')}
${QSTR.map(([d]) => `<path d="${d}" stroke="#B9A9F0" stroke-width="7" stroke-dasharray="1 22"/>`).join('')}
${QSTR.map(([d, p]) => p ? `<path d="${d}" pathLength="100" stroke="#E5527D" stroke-width="82" stroke-dasharray="${p} 200"/>` : '').join('')}</g>
${done ? '' : `<g transform="translate(652,227)"><circle r="34" fill="#9B59D0" stroke="#fff" stroke-width="6"/><path d="M12 -8 L-12 8 M-12 -4 L-12 8 L0 8" stroke="#fff" stroke-width="6" fill="none" stroke-linecap="round" stroke-linejoin="round"/></g>`}
${[[470, 150, 1], [800, 128, 2], [600, 318, 3]].map(([x, y, n]) => `<g transform="translate(${x},${y})"><circle r="22" fill="${n < 3 ? '#1F9D7A' : '#fff'}" stroke="#2B1F5C" stroke-width="4"/><text y="8" text-anchor="middle" font-family="TT" font-weight="800" font-size="22" fill="${n < 3 ? '#fff' : '#2B1F5C'}">${n}</text></g>`).join('')}</svg>`;
const SW = ['Тыңда', 'Қайтала', 'Тап', 'Боя', 'Сыз'];
const fcard = (img, t, r, x, y, sel, bg = '#FFF6E6') => at(x, y, 230, 0, `<div class="apic" style="background:${bg};height:170px"><img src="${img}" style="max-height:150px;max-width:190px"></div><b>${t}</b>${tr(r)}${sel ? `<div class="tick">${svg('check', 30, '#fff', 3.4)}</div>` : ''}`, sel ? 'transform:rotate(-3deg) scale(1.06);box-shadow:0 0 0 7px #1F9D7A,0 16px 30px rgba(0,0,0,.3)' : '', 'acard');
Object.assign(screens, {
  // --- 1. Сөздер: colouring and tracing (the other steps are K1_*) ---
  'S1_5_color': () => { const x0 = 320, y0 = 100, h = 450, w = h * 1470 / 1256;
    return veil(R('k_pick'), .88) + close() + steps(SW, 3) + stars(3, 4)
      + pic(G('kcow_grey'), x0, y0, h) + pic(G('kcow_01'), x0, y0, h, 'clip-path:polygon(0 0,50% 0,56% 14%,49% 28%,57% 42%,50% 57%,58% 72%,51% 86%,55% 100%,0 100%)')
      + pic(A('icon_crayon'), x0 + w * .5, y0 + h * .34, 160, 'transform:rotate(6deg);filter:drop-shadow(0 10px 10px rgba(30,15,60,.3))')
      + sparks([[x0 + w * .48, y0 + h * .28, 30], [x0 + w * .6, y0 + h * .6, 22], [x0 + w * .45, y0 + h * .8, 26]], '#fff')
      + at(1110, 120, 96, 0, ['#8A5A2E', '#F6B4C2', '#F2C14E', '#3A9BD9', '#2FA84F'].map((c, i) => `<i style="background:${c};${i ? '' : 'box-shadow:0 0 0 5px #fff,0 0 0 9px #2B1F5C'}"></i>`).join(''), '', 'pal')
      + say(56, 104, 'Сиырды боя!', 'tl'); },
  'S1_6_trace': () => { const x0 = 330, y0 = 110, h = 430, w = h * 1470 / 1256, pts = JSON.parse(fs.readFileSync(path.join(__dirname, 'cut/kcow_contour.json'), 'utf8')), n = Math.round(pts.length * .6);
    const P = (a) => a.map(([u, v], i) => `${i ? 'L' : 'M'}${(x0 + u * w).toFixed(1)} ${(y0 + v * h).toFixed(1)}`).join(''), [ex, ey] = [x0 + pts[n][0] * w, y0 + pts[n][1] * h];
    return veil(R('k_pick'), .88) + close() + steps(SW, 4) + stars(4, 4) + pic(G('kcow_01'), x0, y0, h, 'opacity:.14')
      + `<svg width="1266" height="585" style="position:absolute;left:0;top:0"><g fill="none" stroke-linecap="round" stroke-linejoin="round"><path d="${P(pts)}Z" stroke="#fff" stroke-width="22" opacity=".85"/><path d="${P(pts)}Z" stroke="#2B1F5C" stroke-width="7" stroke-dasharray="0.1 17"/><path d="${P(pts.slice(0, n + 1))}" stroke="#2B1F5C" stroke-width="12"/></g></svg>`
      + at(ex - 30, ey - 30, 60, 60, '', 'border-radius:50%;background:#D94A73;box-shadow:0 0 0 6px #fff,0 6px 14px rgba(30,15,60,.35)') + hand(ex - 2, ey + 6, 90, -18)
      + say(56, 104, 'Сиырды сызып шық!', 'tl'); },

  // --- 2. Әріптер: Kazakh letters ---
  'S2_1_letters': () => scene(R('kbg_sky'), 'center 40%') + close() + stars(0, 3) + at(0, 30, 1266, 0, '<div class="title">Әріпті таңда</div>', 'text-align:center')
    + KLET.map(([ch, c], i) => at(83 + i * 186, 170, 170, 220, `<div class="lt" style="height:160px;padding:0">${kl(ch, 120, c)}</div>`, ch === 'Қ' ? 'transform:translateY(-14px) rotate(-3deg) scale(1.06);box-shadow:0 0 0 7px #F2B84B,0 0 46px 10px rgba(242,184,75,.55)' : '', 'ltile')).join('')
    + hand(400, 370) + sparks([[250, 150, 28], [560, 420, 20], [1100, 160, 22]], '#FFE27A'),
  'S2_2_find': () => { const bub = (ch, c, x, y, s, hit) => at(x, y, s, s, kl(ch, s * .6, c), `border-radius:50%;display:flex;align-items:center;justify-content:center;background:radial-gradient(circle,rgba(255,255,255,.55),rgba(255,255,255,.12) 70%);box-shadow:inset 0 0 0 3px rgba(255,255,255,.6)${hit ? ',0 0 0 7px #F2B84B,0 0 50px 14px rgba(255,214,110,.8)' : ''}`);
    return scene(R('kbg_sky'), 'center 40%') + close() + stars(1, 3) + say(56, 100, 'Қ әрпін тап!', 'tl')
      + bub('Ғ', '#2FB08A', 120, 250, 160) + bub('Қ', '#E5527D', 360, 110, 180, 1) + bub('Ә', '#F2A33A', 600, 260, 160) + bub('Ң', '#4A8FE0', 840, 140, 170) + bub('Қ', '#E5527D', 1010, 300, 160) + bub('Ө', '#9B59D0', 760, 380, 130)
      + hand(470, 240, 86, -12) + sparks([[350, 100, 30], [530, 120, 22], [520, 290, 20]], '#FFE27A'); },
  'S2_3_trace': () => veil(R('kbg_sky'), .35, '40,20,80') + close() + stars(2, 3) + qTrace(false)
    + at(0, 30, 1266, 0, '<div class="title">Әріпті сызып шық</div>', 'text-align:center')
    + at(70, 120, 150, 150, kl('Қ', 110, '#E5527D'), 'display:flex;align-items:center;justify-content:center', 'mini'),
  'S2_4_word': () => scene(R('k_rabbit'), 'center 40%') + close() + stars(3, 3)
    + at(720, 90, 480, 0, `<div style="font:800 84px/1 TT;letter-spacing:2px"><span style="color:#E5527D">Қ</span>оян</div>${tr('заяц')}<div class="sylrow"><span class="on">Қо</span><span>ян</span></div>`, 'padding:30px 36px;text-align:center', 'card')
    + at(750, 380, 0, 0, `<div class="pill" style="height:70px;font-size:24px"><span class="micb" style="width:50px;height:50px">${MIC(28)}</span>«Қоян» деп айт</div>`) + at(1090, 382, 66, 66, svg('sound', 30, '#fff', 2.4), 'background:#D94A73', 'round'),
  'S2_5_done': () => scene(R('k_rabbit'), 'center 40%') + close() + stars(3, 3)
    + at(720, 110, 480, 0, `<div style="display:flex;align-items:center;gap:22px"><div class="bigL">Қ</div><div><small class="lab">ЖАҢА ӘРІП!</small><h2 style="font-size:36px;margin-top:6px">Жарайсың, Айым!</h2></div></div><p style="font-size:23px;margin-top:16px">Қоян, қарға, қасық — бәрі <b style="color:#C93D67">Қ</b> әрпінен басталады</p>`, 'padding:28px 32px', 'card')
    + btn(`Келесі ${svg('next', 26, '#fff', 3)}`, 740, 430, 250) + confetti(28, (x, y) => (x > 700 && y > 90) || (x < 420 && y > 200)),

  // --- 3. Тамақ: feed Ерлан ---
  'S3_1_hungry': () => scene(R('k_table_boy'), 'center 30%') + close() + stars(0, 3) + say(700, 120, 'Қарным ашты!<br>Маған не бересің?', 'bl2'),
  'S3_2_choose': () => scene(R('k_table_boy'), 'center 30%') + at(0, 0, 1266, 585, '', 'background:rgba(43,31,92,.45)') + close() + stars(0, 3)
    + at(0, 40, 1266, 0, '<h2 style="font-size:36px;color:#fff">Ерланға не береміз?</h2>', 'text-align:center')
    + fcard(G('kfood_01'), 'Алма', 'яблоко', 250, 130, 1) + fcard(G('kfood_03'), 'Бауырсақ', 'баурсак', 520, 140, 0) + fcard(G('kfood_milk'), 'Сүт', 'молоко', 790, 140, 0, '#fff') + hand(420, 400),
  'S3_3_feed': () => scene(R('k_table_boy'), 'center 30%') + close() + stars(1, 3)
    + `<svg width="1266" height="585" style="position:absolute;left:0;top:0"><path d="M1000 330 Q 760 120 520 470" fill="none" stroke="#fff" stroke-width="5" stroke-dasharray="3 14" stroke-linecap="round"/></svg>`
    + pic(G('kfood_01'), 930, 260, 120, 'opacity:.22') + pic(G('kfood_01'), 790, 200, 130, 'opacity:.45') + pic(G('kfood_01'), 640, 250, 140, 'filter:drop-shadow(0 12px 12px rgba(60,30,10,.35))') + hand(720, 340, 92, -24)
    + say(700, 96, '«Алма» деп айт!', 'tl') + at(1060, 100, 70, 70, MIC(32), '', 'mic'),
  'S3_4_yum': () => scene(R('k_table_eat'), 'center 30%') + close() + stars(3, 3) + say(700, 110, 'Рахмет! Өте дәмді!', 'bl2')
    + at(700, 240, 460, 0, `<small class="lab">ЖАҢА СӨЗДЕР</small><div style="display:flex;gap:12px;margin-top:12px">${[['Алма', 'яблоко'], ['Рахмет', 'спасибо'], ['Дәмді', 'вкусно']].map(([t, r]) => `<div class="wchip yes" style="flex:1"><b>${t}</b>${tr(r)}</div>`).join('')}</div>`, 'padding:24px 28px', 'card')
    + confetti(22, (x, y) => (x > 660 && y > 90) || x < 640),

  // --- 4. Тазалық: wash hands ---
  'S4_1_muddy': () => scene(R('k_muddy'), 'center 30%') + close() + stars(0, 3) + say(640, 120, 'Қолым кір болды!<br>Не істейміз?', 'bl2')
    + btn(`Қол жуамыз! ${svg('next', 26, '#fff', 3)}`, 660, 300, 330),
  'S4_2_soap': () => scene(R('k_wash'), 'center 30%') + close() + stars(1, 3) + say(680, 100, 'Сабынмен ысқыла!', 'tl')
    + at(330, 440, 0, 0, bubbles(0, 0, 18, 26).replace(/244,196,236/g, '255,255,255').replace(/214,170,240/g, '225,240,255'))
    + at(680, 200, 380, 0, `<b style="font-size:52px">12 / 20</b><div class="bar" style="height:16px;margin:14px 0"><i style="width:60%"></i></div><p style="font-size:22px">Алақан, саусақ, білек</p>`, 'padding:24px 30px;text-align:center', 'card')
    + at(680, 430, 0, 0, `<div class="pill" style="height:66px;font-size:24px"><span class="micb" style="width:48px;height:48px">${MIC(26)}</span>«Сабын» деп айт</div>`),
  'S4_3_towel': () => scene(R('k_towel'), 'center 30%') + close() + stars(3, 3)
    + at(560, 110, 560, 0, `<small class="lab">ТАП-ТАЗА!</small><h2 style="font-size:40px;margin:10px 0 16px">Жарайсың, Ерлан!</h2><div style="display:flex;gap:12px">${[['Сабын', 'мыло'], ['Су', 'вода'], ['Сүлгі', 'полотенце']].map(([t, r]) => `<div class="wchip yes" style="flex:1"><b>${t}</b>${tr(r)}</div>`).join('')}</div>`, 'padding:28px 32px', 'card')
    + btn(`Келесі ${svg('next', 26, '#fff', 3)}`, 580, 430, 250) + confetti(26, (x, y) => (x > 540 && y > 90) || x < 300),
});

const css = `
${[['Medium', 500], ['Bold', 700], ['ExtraBold', 800]].map(([n, w]) => `@font-face{font-family:TT;font-weight:${w};src:url("${F(`TTRoundsNeue-${n}-KZ`)}")}`).join('')}
@font-face{font-family:Naskh;font-weight:700;src:url("${F('NotoNaskhArabic-Bold')}")}
*{box-sizing:border-box;margin:0}body{width:1266px;height:585px;overflow:hidden;position:relative;font:500 22px/1.25 TT;color:#2B1F5C;background:#BFE3F7}
h1,h2,h3{font-weight:800;line-height:1.12;text-wrap:balance}b{font-weight:700}small{display:block;font-size:19px}.mut{color:#6A5A8C}.lab{color:#C93D67;font-weight:800;font-size:18px;letter-spacing:.5px}.nm{color:#C93D67;font-weight:800}
.round{border-radius:50%;background:#fff;display:flex;align-items:center;justify-content:center;box-shadow:0 5px 14px rgba(43,31,92,.2)}
.stars{display:flex;align-items:center;gap:2px;background:rgba(255,255,255,.92);border-radius:30px;padding:0 14px;box-shadow:0 5px 14px rgba(43,31,92,.16)}
.steps{display:flex;gap:8px;background:rgba(255,255,255,.9);border-radius:30px;padding:6px;box-shadow:0 5px 14px rgba(43,31,92,.14)}.steps span{display:flex;align-items:center;gap:6px;height:42px;padding:0 16px;border-radius:22px;font-weight:700;font-size:19px;color:#8A7EAE}
.steps span.done{background:#1F9D7A;color:#fff}.steps span.on{background:#D94A73;color:#fff}
.say{position:relative;display:inline-flex;align-items:center;gap:16px;background:#fff;border-radius:30px;padding:14px 26px 14px 14px;font-weight:800;font-size:28px;line-height:1.18;box-shadow:0 10px 24px rgba(43,31,92,.22);white-space:nowrap}
.say:after{content:'';position:absolute;width:30px;height:30px;background:#fff;transform:rotate(45deg);border-radius:4px}.say.bl:after{left:40px;bottom:-12px}.say.tl:after{display:none}.say.bl2:after{left:-10px;bottom:34px}
.spk{width:52px;height:52px;border-radius:50%;background:#D94A73;display:flex;align-items:center;justify-content:center;flex:none;box-shadow:0 0 0 7px rgba(217,74,115,.18)}
.acard{background:#fff;border-radius:34px;padding:12px;text-align:center;font-size:28px;box-shadow:0 12px 26px rgba(43,31,92,.2)}.acard b{font-weight:800;display:block;margin-top:10px}
.apic{height:210px;border-radius:24px;display:flex;align-items:center;justify-content:center}
.tick{position:absolute;right:-14px;top:-14px;width:56px;height:56px;border-radius:50%;background:#1F9D7A;display:flex;align-items:center;justify-content:center;box-shadow:0 0 0 4px #fff}
.tag{display:inline-flex;align-items:center;gap:10px;background:#fff;border-radius:22px;padding:0 18px;font-weight:700;font-size:21px;box-shadow:0 4px 12px rgba(30,15,60,.2);white-space:nowrap}.tag u{width:12px;height:12px;border-radius:50%}
.card{background:#fff;border-radius:34px;box-shadow:0 12px 32px rgba(43,31,92,.18)}
.syl{background:#FDEBD0;border-radius:20px;padding:6px 16px;font-weight:700;font-size:26px;color:#B4752F}
.bar{background:rgba(255,255,255,.8);border-radius:8px;overflow:hidden}.bar i{display:block;height:100%;background:#1F9D7A;border-radius:8px}
.micb{width:50px;height:50px;border-radius:50%;background:#D94A73;display:flex;align-items:center;justify-content:center;flex:none;box-shadow:0 0 0 8px rgba(217,74,115,.2)}
.mic{background:#D94A73;border-radius:50%;display:flex;align-items:center;justify-content:center;box-shadow:0 0 0 12px rgba(217,74,115,.25)}
.bubble{background:#fff;border-radius:26px;padding:10px 24px;font-weight:800;font-size:34px;box-shadow:0 8px 18px rgba(43,31,92,.2)}
.ok{display:inline-block;background:#1F9D7A;color:#fff;font-weight:800;font-size:28px;border-radius:34px;padding:14px 32px;box-shadow:0 6px 0 #14745A}
.btn{display:flex;align-items:center;justify-content:center;gap:12px;background:#D94A73;color:#fff;font-weight:800;font-size:27px;border-radius:34px;box-shadow:0 6px 0 #A92F55;white-space:nowrap}
.pill{display:inline-flex;align-items:center;gap:10px;background:#fff;border-radius:30px;height:54px;padding:0 22px;font-weight:800;font-size:22px;box-shadow:0 5px 14px rgba(43,31,92,.16);white-space:nowrap}
.pal{display:flex;flex-direction:column;gap:22px;background:#fff;border-radius:48px;padding:22px 18px;align-items:center;box-shadow:0 10px 24px rgba(43,31,92,.18)}.pal i{width:58px;height:58px;border-radius:50%;box-shadow:inset 0 0 0 2px rgba(43,31,92,.15)}
.gl{font-family:Naskh;font-weight:700;line-height:1;direction:rtl;-webkit-text-stroke:calc(var(--d) * .55) #2B1F5C;paint-order:stroke fill;text-shadow:var(--d) var(--d) 0 #2B1F5C}
.ltile{background:#FFF7E6;border-radius:36px;padding:12px;text-align:center;font-size:28px;color:#fff;box-shadow:0 14px 30px rgba(0,0,40,.4)}.ltile b{display:block;color:#2B1F5C;font-weight:800;margin-top:8px}
.lt{height:194px;border-radius:26px;background:#fff;display:flex;align-items:center;justify-content:center;padding-bottom:30px}
.mini{background:rgba(255,255,255,.95);border-radius:30px;padding-bottom:20px;box-shadow:0 10px 24px rgba(0,0,40,.35)}
.chk{display:flex;align-items:center;gap:14px;font-weight:700;font-size:24px;margin-top:12px;white-space:nowrap}.chk span{width:38px;height:38px;border-radius:12px;background:#1F9D7A;display:flex;align-items:center;justify-content:center;flex:none}
.cnt{display:flex;align-items:center;gap:10px;background:#fff;border-radius:30px;padding:10px 20px;box-shadow:0 6px 16px rgba(30,60,90,.18)}.cnt i{width:26px;height:34px;border-radius:50% 50% 50% 50%/60% 60% 40% 40%;background:#E3EEF5}.cnt i.on{background:#3FA8E8}.cnt b{font-size:24px;margin-left:6px}
.title{display:inline-block;background:#fff;border-radius:30px;padding:10px 34px;font-weight:800;font-size:36px;box-shadow:0 8px 20px rgba(43,31,92,.2)}
.ayah{display:flex;flex-direction:row-reverse;justify-content:center;gap:14px;font-family:Naskh;font-weight:700;line-height:1.5;color:#2B1F5C}.ayah span{padding:0 12px;border-radius:18px}.ayah .hi{background:#FFE7A3;color:#8A4B00}.ayah .gd{background:#DDF3E8;color:#14745A}
.slots{display:flex;flex-direction:row-reverse;gap:16px}.slots span{min-width:190px;height:92px;border-radius:24px;border:4px dashed rgba(90,63,176,.45);background:rgba(255,255,255,.6);display:flex;align-items:center;justify-content:center;font:700 46px/1 Naskh;color:#14745A}.slots span.fill{border:4px solid #1F9D7A;background:#E7F6EE}
.wtile{background:#fff;border-radius:24px;padding:4px 26px;box-shadow:0 8px 0 #D9D0F0,0 12px 24px rgba(43,31,92,.2)}.wtile.lift{transform:rotate(-6deg) scale(1.08);box-shadow:0 0 0 5px #F2B84B,0 18px 30px rgba(43,31,92,.3)}
.path{display:flex;align-items:center;background:rgba(255,255,255,.92);border-radius:40px;padding:12px 18px;box-shadow:0 8px 20px rgba(43,31,92,.18)}.path i{width:52px;height:52px;border-radius:50%;background:#EEE8FA;color:#8A7EAE;font:800 24px/52px TT;text-align:center;font-style:normal;flex:none}.path i.on{background:#F2B84B;color:#fff;box-shadow:0 0 16px 4px rgba(242,184,75,.6)}.path b{flex:1;height:6px;background:#EEE8FA;margin:0 4px;border-radius:3px}
.ptag{margin-top:12px;text-align:center;font-weight:800;font-size:26px;background:#fff;border-radius:20px;padding:4px 0;box-shadow:0 5px 12px rgba(43,31,92,.18)}
.say.br:after{right:46px;bottom:-12px}
.kl{font-family:TT;font-weight:800;line-height:1;-webkit-text-stroke:calc(var(--d) * .55) #2B1F5C;paint-order:stroke fill;text-shadow:var(--d) var(--d) 0 #2B1F5C}
.ru{display:block;font-style:italic;font-size:19px;color:#7A6A8C;margin-top:4px;font-weight:500}
.tcap{position:absolute;left:0;right:0;bottom:0;padding:40px 20px 14px;background:linear-gradient(transparent,rgba(30,15,50,.75));color:#fff}.tcap b{display:block;font-weight:800;font-size:25px}.tcap span{font-size:17px;opacity:.9}
.exl{display:flex;gap:10px}.exl span{display:flex;align-items:center;gap:6px;background:#fff;border-radius:22px;padding:10px 18px;font-weight:800;font-size:20px;box-shadow:0 5px 14px rgba(43,31,92,.15)}.exl span.on{background:#1F9D7A;color:#fff}
.bigL{width:120px;height:120px;border-radius:30px;background:#FDE7EE;color:#C93D67;font:800 86px/120px TT;text-align:center;flex:none}
.sylrow{display:flex;gap:12px;margin-top:18px}.sylrow span{flex:1;text-align:center;background:#F3EEFB;border-radius:18px;padding:10px 0;font-weight:800;font-size:28px}.sylrow span.on{background:#D94A73;color:#fff}
.wchip{background:#fff;border-radius:22px;padding:12px 18px;text-align:center;box-shadow:0 8px 18px rgba(30,60,90,.2)}.wchip b{font-size:24px;font-weight:800}.wchip.yes{box-shadow:0 0 0 5px #1F9D7A,0 8px 18px rgba(30,60,90,.2)}
.ftag{display:inline-block;background:#fff;border-radius:20px;padding:6px 16px;font-weight:800;font-size:21px;box-shadow:0 5px 12px rgba(40,20,10,.3)}.ftag.hi{background:#D94A73;color:#fff;box-shadow:0 0 0 5px #fff,0 0 30px 10px rgba(255,214,110,.9)}
.chart{display:flex;align-items:flex-end;gap:12px;height:104px;margin-top:10px}.chart i{flex:1;background:#8F7BE0;border-radius:8px 8px 3px 3px}
.snd{display:flex;align-items:center;gap:14px;margin-top:18px}.snd b{width:40px;font-size:30px;font-weight:800}.snd span{width:50px;text-align:right;font-weight:800;font-size:19px}
.mini2{width:120px;background:#fff;border-radius:22px;padding:8px;text-align:center;box-shadow:0 8px 18px rgba(60,30,10,.25)}.mini2 img{height:72px;max-width:100px;object-fit:contain}.mini2 b{display:block;font-size:17px;font-weight:800}.mini2.sel{box-shadow:0 0 0 5px #1F9D7A,0 8px 18px rgba(60,30,10,.25);transform:rotate(-3deg)}
.talk{position:relative;background:#FFFDF7;border-radius:30px;padding:20px 30px;box-shadow:0 10px 26px rgba(60,30,10,.28);white-space:nowrap}.talk b{display:block;font-weight:800;font-size:31px;line-height:1.2}.talk i{display:block;margin-top:8px;font-size:21px;color:#7A6A8C}.talk:after{content:'';position:absolute;right:-12px;top:46px;width:32px;height:32px;background:#FFFDF7;transform:rotate(45deg);border-radius:4px}
.done{background:#E7F6EE;border-radius:24px;padding:14px 18px;display:flex;align-items:center;gap:14px;font-size:23px;white-space:nowrap}.done .box{width:44px;height:44px;border-radius:14px;background:#1F9D7A;display:flex;align-items:center;justify-content:center;flex:none}.by{margin-left:auto;display:flex;align-items:center;gap:8px;font-size:18px;color:#1B6B50}`;

(async () => {
  trace.pts = JSON.parse(fs.readFileSync(path.join(__dirname, 'cut/cow_contour.json'), 'utf8'));
  const want = process.argv.slice(2), out = path.join(__dirname, OUT), hd = path.join(__dirname, 'html');
  for (const d of [out, hd]) fs.mkdirSync(d, { recursive: true });
  for (const [n, f] of Object.entries(screens)) {
    if (want.length && !want.some(w => n.startsWith(w))) continue;
    const h = path.join(hd, n + '.html');
    fs.writeFileSync(h, `<!doctype html><meta charset="utf-8"><style>${css}</style><body>${GRAIN}${f()}</body>`);
    execFileSync('C:/Program Files/Google/Chrome/Application/chrome.exe', ['--headless=new', '--disable-gpu', '--hide-scrollbars', '--allow-file-access-from-files', '--force-device-scale-factor=2',
      '--window-size=1266,585', '--virtual-time-budget=4000', '--screenshot=' + path.join(out, n + '.png'), 'file:///' + encodeURI(h.replace(/\\/g, '/'))], { stdio: 'ignore' });
    console.log(n);
  }
})();
