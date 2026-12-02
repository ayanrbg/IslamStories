// Four mini-game mockups (words, Arabic letters, dastarkhan, wudu), Kazakh UI.
// 1266x585 @2x = 2532x1170.  usage: node games.js [ids...]  -> screens/NN_name.png
const fs = require('fs'), path = require('path'), { execFileSync } = require('child_process');
const ROOT = path.resolve(__dirname, '../../..');
const url = p => 'file:///' + encodeURI(path.resolve(ROOT, p).replace(/\\/g, '/'));
const A = n => url(`Assets/UI/Lessons/Art/${n}.png`), G = n => url(`Design/Investor/games/cut/${n}.png`), R = n => url(`Design/Investor/games/raw/${n}.png`);
const F = n => url(`Assets/Fonts/${n}.ttf`), V = n => url(`Design/Investor/photos/variants/${n}.jpg`), P = n => url(`Design/Investor/photos/${n}.png`);

const M = { girlA: [P('girl_2_sq'), 1, .525, .62], boyA: [P('boy_3_sq'), 1, .51, .70] };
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
const scene = bg => at(0, 0, 1266, 585, '', `background:url('${bg}') center/cover`);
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
.cnt{display:flex;align-items:center;gap:10px;background:#fff;border-radius:30px;padding:10px 20px;box-shadow:0 6px 16px rgba(30,60,90,.18)}.cnt i{width:26px;height:34px;border-radius:50% 50% 50% 50%/60% 60% 40% 40%;background:#E3EEF5}.cnt i.on{background:#3FA8E8}.cnt b{font-size:24px;margin-left:6px}`;

(async () => {
  trace.pts = JSON.parse(fs.readFileSync(path.join(__dirname, 'cut/cow_contour.json'), 'utf8'));
  const want = process.argv.slice(2), out = path.join(__dirname, 'screens'), hd = path.join(__dirname, 'html');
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
