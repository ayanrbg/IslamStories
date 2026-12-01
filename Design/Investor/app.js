// Nooria app screens, Kazakh, with real faces. 1266x585 @2x = 2532x1170.
// usage: node app.js [ids...]  -> app-screens/NN_name.png
const fs = require('fs'), path = require('path'), { execFileSync } = require('child_process');
const ROOT = path.resolve(__dirname, '../..');
const url = p => 'file:///' + encodeURI(path.resolve(ROOT, p).replace(/\\/g, '/'));
const A = n => url(`Assets/UI/Lessons/Art/${n}.png`), T = n => url(`Assets/StreamingAssets/BundledTales/komar/${n}.jpg`);
const Q = n => url(`Assets/StreamingAssets/BundledLessons/bismillah/media/${n}.jpg`), F = n => url(`Assets/Fonts/${n}.ttf`);
const V = n => url(`Design/Investor/photos/variants/${n}.jpg`), P = n => url(`Design/Investor/photos/${n}.png`), C = n => url(`Design/Investor/covers/${n}`);

// people: source, height/width, face centre (fractions)
const M = {
  girl: [V('girl_2'), .75, .397, .41], boy: [V('boy_3'), .75, .334, .55], girlA: [P('girl_2_sq'), 1, .525, .62], boyA: [P('boy_3_sq'), 1, .51, .70],
  mom: [V('momp_1'), 1, .455, .37], dad: [V('dadp_1'), 1, .385, .37], apa: [V('apa_1'), 1, .468, .37], ata: [V('ata_1'), 1, .452, .40],
  nw: [V('narrw_1'), 1, .50, .36], nm: [V('narrm_1'), 1, .48, .44], cheer: [V('cheer_1'), 4 / 3, .525, .42], hero: [V('hero_2'), 4 / 3, .545, .25],
  table: [V('table_1'), .5625, .56, .50], bed: [V('bed_2'), 4 / 3, .50, .33],
};
const img = (s, st = '') => `<img src="${s}" style="${st}">`;
const at = (x, y, w, h, inner = '', st = '', c = '') => `<div class="${c}" style="position:absolute;left:${x}px;top:${y}px;${w ? `width:${w}px;` : ''}${h ? `height:${h}px;` : ''}${st}">${inner}</div>`;
const place = (who, w, h, k, fx, fy) => { const [s, r, cx, cy] = M[who], W = w * k, H = W * r; return { s, W, H, x: Math.min(0, Math.max(w - W, w * fx - cx * W)), y: Math.min(0, Math.max(h - H, h * fy - cy * H)) }; };
const face = (who, d, k = 2, ring = '#fff', b = 4) => { const p = place(who, d, d, k, .5, .52); return `<div style="width:${d}px;height:${d}px;border-radius:50%;flex:none;box-shadow:0 0 0 ${b}px ${ring},0 4px 12px rgba(43,31,92,.18);background:url('${p.s}') ${p.x}px ${p.y}px/${p.W}px ${p.H}px no-repeat"></div>`; };
let uid = 0;
const path0 = (w, h) => `M0,${h - 18} Q0,${h} 18,${h} L${w - 18},${h} Q${w},${h} ${w},${h - 18} L${w},${h * .4} C${w},${h * .2} ${w * .7},${h * .17} ${w / 2},0 C${w * .3},${h * .17} 0,${h * .2} 0,${h * .4} Z`;
function arch(who, w, h, k = 1.2, fx = .5, fy = .55, col = '#F2B84B', extra = '') {
  const id = 'c' + (++uid), d = path0(w, h), p = who && place(who, w, h, k, fx, fy);
  return `<svg width="${w}" height="${h}" style="overflow:visible;display:block;filter:drop-shadow(0 10px 18px rgba(43,31,92,.18))"><clipPath id="${id}"><path d="${d}"/></clipPath><path d="${d}" fill="#FFF6E0"/>
<g clip-path="url(#${id})">${p ? `<image href="${p.s}" x="${p.x}" y="${p.y}" width="${p.W}" height="${p.H}" preserveAspectRatio="none"/>` : ''}${extra}</g><path d="${d}" fill="none" stroke="${col}" stroke-width="6" stroke-linejoin="round"/></svg>`;
}
const star8 = (c, o) => `url('data:image/svg+xml,${encodeURIComponent(`<svg xmlns="http://www.w3.org/2000/svg" width="96" height="96"><g fill="none" stroke="${c}" stroke-opacity="${o}" stroke-width="1.4"><rect x="27" y="27" width="42" height="42"/><rect x="27" y="27" width="42" height="42" transform="rotate(45 48 48)"/><circle cx="48" cy="48" r="11"/><path d="M0 48H18M78 48H96M48 0V18M48 78V96"/></g></svg>`).replace(/'/g, '%27')}')`;
const DAY = 'linear-gradient(160deg,#FFF9EC,#FFEBCB)', NIGHT = 'linear-gradient(160deg,#1C1552,#33268A 60%,#4B3399)', MINT = 'linear-gradient(160deg,#F1FAF0,#D3EEDF)';
const ic = { x: 'M6 6 18 18M18 6 6 18', back: 'M14.5 5 8 12l6.5 7', next: 'M9.5 5 16 12l-6.5 7', home: 'M4 11.5 12 5l8 6.5M6.5 10v9h11v-9', menu: 'M5 7h14M5 12h14M5 17h14', sound: 'M4 9.5v5h3.5L12 18.5v-13L7.5 9.5ZM15.5 9a4.2 4.2 0 0 1 0 6M18 6.5a7.8 7.8 0 0 1 0 11', check: 'M6 12.5 10.5 17 18.5 8', undo: 'M9 6 5 10l4 4M5 10h9a5 5 0 0 1 0 10h-3' };
const svg = (n, s = 26, c = '#4A3A86', w = 2.4) => `<svg viewBox="0 0 24 24" width="${s}" height="${s}" fill="none" stroke="${c}" stroke-width="${w}" stroke-linecap="round" stroke-linejoin="round"><path d="${ic[n]}"/></svg>`;
const PLAY = (s, c = '#fff') => `<svg viewBox="0 0 24 24" width="${s}" height="${s}"><path d="M8 5.5v13l11-6.5z" fill="${c}" stroke="${c}" stroke-width="2" stroke-linejoin="round"/></svg>`;
const MIC = s => `<svg viewBox="0 0 24 24" width="${s}" height="${s}" fill="none" stroke="#fff" stroke-width="2" stroke-linecap="round"><rect x="9" y="3" width="6" height="11" rx="3" fill="#fff"/><path d="M5.5 11.5a6.5 6.5 0 0 0 13 0M12 18v3"/></svg>`;
const round = (x, y, n, d = 54) => at(x, y, d, d, svg(n, d * .5), '', 'round');
const steps = n => at(463, 30, 340, 12, [1, 2, 3, 4, 5].map(i => `<i class="${i <= n ? 'on' : ''}"></i>`).join(''), '', 'steps');
const top = n => round(56, 22, 'x') + steps(n) + at(1148, 20, 0, 0, face('girl', 56, 2.3, '#F2B84B', 3));
const stat = (i, t) => `<div class="stat">${img(A(i), 'height:30px')}${t}</div>`;
const btn = (t, x, y, w, c = '', h = 62) => at(x, y, w, h, t, '', 'btn ' + c);
const AR = (t, fs, c = '#5A3FB0') => `<span style="font:700 ${fs}px/1.5 Naskh;color:${c};direction:rtl;display:inline-block">${t}</span>`;
const BSM = 'بِسْمِ ٱللَّٰهِ';
const crown = (x, y, w, r = -2) => img(A('mask_crown'), `position:absolute;left:${x}px;top:${y}px;width:${w}px;transform:rotate(${r}deg);filter:drop-shadow(0 3px 4px rgba(30,15,60,.35))`);
const wave = (n, on, w = 7, g = 5, H = 54) => `<svg width="${n * (w + g)}" height="${H}">${Array.from({ length: n }, (_, i) => { const h = 10 + Math.abs(Math.sin(i * 1.7) * Math.cos(i * .45)) * (H - 10); return `<rect x="${i * (w + g)}" y="${(H - h) / 2}" width="${w}" height="${h}" rx="${w / 2}" fill="${i < on ? '#D94A73' : '#E3DAF5'}"/>`; }).join('')}</svg>`;
// the two video windows shared by 04 and 05
const pair = () => at(150, 76, 0, 0, arch('boyA', 400, 340, 1.0, .5, .6, '#1F9D7A')) + at(716, 76, 0, 0, arch('girlA', 400, 340, 1.0, .5, .63, '#D94A73'))
  + at(128, 100, 0, 40, '<u style="background:#1F9D7A"></u>Жүсіп', '', 'tag') + at(636, 100, 0, 40, '<u style="background:#D94A73"></u>Бұл сен, Айша', '', 'tag');
const tale = (src, t, x, y, w, h) => at(x, y, w, h, t ? `<div class="cap">${t}</div>` : '', `background-image:url('${src}')`, 'cover');

const screens = {
  '01_home': [DAY, '#B4752F', () =>
    at(56, 24, 0, 0, face('girl', 72, 2.2, '#F2B84B', 4)) + at(148, 24, 0, 0, '<small class="mut">Ассалаумағалейкүм,</small><h2 style="font-size:34px">Айша!</h2>')
    + at(580, 32, 0, 0, stat('reward_star', 12) + stat('leaf_green', 7) + stat('icon_flame', '5 күн'), 'display:flex;gap:12px')
    + at(1010, 32, 200, 54, `${face('mom', 38, 2, '#fff', 0)}Ата-анаға`, '', 'pillb')
    + at(56, 122, 0, 0, arch('hero', 400, 430, 1.15, .5, .42))
    + at(490, 130, 320, 420, `<small class="lab">КҮН САБАҒЫ</small><h1 style="font-size:50px;margin:8px 0 4px">Бисмиллә</h1><div style="margin:18px 0 8px">${AR(BSM, 44)}</div><p class="mut" style="font-size:22px">Тамақ алдында айтатын алғашқы сөз</p><p class="mut" style="font-size:20px;margin-top:14px">5 минут · 5 қадам</p>`)
    + btn(`${PLAY(24)} Бастау`, 490, 478, 260)
    + [['Ертегілер', 830, 122, `background:url('${C('luna.png')}') center/cover`], ['Игі істер ағашы', 1026, 122, '', img(A('tree_full'), 'height:124px')], ['Боямалар', 830, 346, 'background:#E3F1FB', img(A('topic_mosque'), 'height:104px')]]
      .map(([t, x, y, st, i]) => at(x, y, 184, 206, `<div class="pic" style="${st || 'background:#E2F4E6'}">${i || ''}</div><b>${t}</b>`, '', 'tile')).join('')
    + at(1026, 346, 184, 206, `<div class="pic" style="background:#F9E3EA"><div style="display:flex;flex-wrap:wrap;gap:10px;width:140px;justify-content:center">${['mom', 'dad', 'apa', 'ata'].map(w => face(w, 56, 2.1, '#fff', 2)).join('')}</div></div><b>Отбасым</b>`, '', 'tile')],

  '02_story': ['#000', null, () => { const p = place('table', 1266, 585, 1, .5, .5); return at(0, 0, 1266, 585, '', `background:linear-gradient(180deg,rgba(28,21,82,.35),transparent 26%,transparent 58%,rgba(28,21,82,.45)),url('${p.s}') 0 ${0}px/1266px auto`)
    + top(1) + at(160, 448, 900, 112, '<span><b>Айша</b> түскі асқа отырды. Анасы күлімсіреп:<br>«Тамақ алдында не айтамыз?» — деді.</span>', '', 'text') + round(72, 472, 'sound', 64) + at(1086, 472, 64, 64, svg('next', 32, '#fff', 3), 'background:#D94A73', 'round'); }],

  '03_friend': [DAY, '#B4752F', () => top(2)
    + at(84, 96, 0, 0, arch('boyA', 330, 390, 1.2, .5, .62, '#1F9D7A')) + at(852, 96, 0, 0, arch('girlA', 330, 390, 1.2, .5, .62, '#D94A73'))
    + at(84, 504, 330, 0, '<h3>Жүсіп</h3>', 'text-align:center') + at(852, 504, 330, 0, '<h3>Айша</h3>', 'text-align:center')
    + at(438, 106, 390, 326, `<small class="lab">МЕНІМЕН БІРГЕ АЙТ!</small><div style="margin-top:34px">${AR(BSM, 66)}</div><h1 style="font-size:50px">Бисмиллә</h1><p class="mut" style="font-size:23px;margin-top:6px">«Алланың атымен»</p>`, 'text-align:center;padding-top:24px', 'card')
    + btn(`${PLAY(24)} Көру`, 523, 456, 220)],

  '04_repeat': [DAY, '#B4752F', () => round(56, 22, 'x') + steps(2) + pair() + crown(846, 66, 138)
    + at(1134, 130, 0, 0, ['mask_crown', 'mask_fanous', 'mask_stars'].map((m, i) => `<div class="pick ${i ? '' : 'sel'}">${img(A(m))}</div>`).join(''))
    + at(150, 424, 400, 0, `<h1 style="font-size:46px">Бисмиллә</h1><div style="margin-top:14px">${AR(BSM, 42)}</div>`, 'text-align:right')
    + at(578, 436, 110, 110, MIC(54), '', 'mic') + at(716, 466, 420, 0, '<h3 style="font-size:30px">Досыңмен бірге айт!</h3>')],

  '05_listen': [DAY, '#B4752F', () => round(56, 22, 'x') + steps(2) + pair() + crown(846, 66, 138)
    + at(190, 444, 620, 112, `<div class="play">${PLAY(34)}</div><div><h3 style="font-size:28px;margin-bottom:4px">Өзіңді тыңда!</h3>${wave(38, 24)}</div>`, 'display:flex;align-items:center;gap:26px;padding:0 28px', 'card')
    + at(846, 468, 0, 0, '<div class="ok">Машаллаһ!</div>') + at(1120, 462, 76, 76, svg('next', 36, '#fff', 3), 'background:#D94A73', 'round')],

  '06_quiz': [DAY, '#B4752F', () => top(3)
    + at(0, 84, 1266, 80, `${face('girl', 72, 2.2, '#F2B84B', 4)}<h2 style="font-size:38px"><b class="nm">Айша</b> тамақ алдында не айтады?</h2>`, 'display:flex;gap:24px;align-items:center;justify-content:center')
    + [['quiz_tv', 'Мультфильм көреді', 0], ['quiz_plate', '«Бисмиллә» дейді', 1], ['quiz_brush', 'Тісін тазалайды', 0]].map(([i, t, ok], k) =>
      at(168 + k * 320, 184, 290, 296, `<div class="qp">${img(Q(i), 'width:100%;height:100%;object-fit:cover;border-radius:20px')}</div><b>${t}</b>${ok ? `<div class="tick">${svg('check', 30, '#fff', 3.4)}</div>` : ''}`, '', 'quiz ' + (ok ? 'good' : ''))).join('')
    + at(0, 502, 1266, 0, '<div class="ok">Машаллаһ, дұрыс!</div>', 'text-align:center')],

  '07_deed': [DAY, '#B4752F', () => top(4) + at(70, 100, 490, 430, '', `border-radius:40px;border:6px solid #F2B84B;background:url('${V('table_1')}') 62% 50%/auto 100%;box-shadow:0 10px 20px rgba(43,31,92,.18)`)
    + at(600, 100, 596, 430, `<small class="lab">АНАМЕН БІРГЕ ТАПСЫРМА</small><h2 style="font-size:38px;margin:14px 0 26px">Түскі ас алдында бірге «Бисмиллә» деңіздер</h2>
<div class="done"><span class="box">${svg('check', 28, '#fff', 3.4)}</span><b>Бірге жасадық</b><span class="by">${face('mom', 44, 2, '#fff', 2)}анасы белгіледі</span></div>`, 'padding:44px 44px', 'card') + btn('Дайын', 644, 418, 260, 'green')],

  '08_reward': ['linear-gradient(160deg,#FFE6A8,#FFC461)', '#A85B0A', () => {
    const conf = Array.from({ length: 46 }, (_, i) => { const x = (i * 271 + 40) % 1250, y = (i * 163 + i * i * 7) % 570; return x > 590 && x < 1225 && y > 90 && y < 490 ? '' : at(x, y, 9, 16, '', `background:${['#D94A73', '#1F9D7A', '#5A3FB0', '#3A9BD9', '#fff'][i % 5]};border-radius:3px;transform:rotate(${i * 37}deg)`); }).join('');
    return conf + at(110, 50, 0, 0, arch('cheer', 430, 490, 1.22, .5, .5, '#fff')) + at(470, 30, 0, 0, img(A('reward_star'), 'width:130px;transform:rotate(10deg);filter:drop-shadow(0 8px 12px rgba(120,60,0,.3))'))
      + at(640, 120, 560, 0, `<h1 style="font-size:62px">Машаллаһ,<br>Айша!</h1><div style="display:flex;gap:16px;margin:26px 0">${stat('reward_star', '+1 жұлдыз')}${stat('leaf_green', '+1 жапырақ')}</div>`) + btn('Ағашты көру', 640, 400, 270) + btn('Басты бетке', 930, 400, 250, 'white'); }],

  '09_tree': [MINT, '#1F7A5C', () => round(56, 22, 'home') + at(136, 28, 0, 0, '<h2 style="font-size:36px">Игі істер ағашы</h2>') + at(830, 24, 0, 0, stat('reward_star', 13) + stat('leaf_green', 8), 'display:flex;gap:12px') + at(1148, 20, 0, 0, face('girl', 56, 2.3, '#F2B84B', 3))
    + at(90, 92, 0, 0, arch(null, 440, 470, 1, 0, 0, '#F2B84B', `<image href="${A('tree_full')}" x="60" y="84" width="320" height="376"/>${[[150, 190], [250, 160], [300, 230], [190, 270], [270, 290], [120, 250]].map(([x, y], i) => `<image href="${A(i % 2 ? 'leaf_gold' : 'leaf_green')}" x="${x}" y="${y}" width="34" height="42" transform="rotate(${i * 25 - 50} ${x + 17} ${y + 21})"/>`).join('')}`))
    + [['mom', 'Бисмиллә', 'жаңа жапырақ', 'leaf_green'], ['mom', 'Анама көмектестім', 'анасы белгіледі', 'leaf_gold'], ['dad', 'Ойыншығыммен бөлістім', 'әкесі белгіледі', 'leaf_gold'], ['apa', 'Әжеме су әкелдім', 'әжесі белгіледі', 'leaf_gold']].map(([w, t, s, l], i) =>
      at(590, 96 + i * 116, 620, 102, `${img(A(l), 'height:52px;width:44px;object-fit:contain')}<div><b>${t}</b><small class="mut">${s}</small></div><span style="margin-left:auto">${face(w, 62, 2, '#E2F4E6', 4)}</span>`, '', 'row')).join('')],

  '10_library': [NIGHT, '#FFD978', () => round(56, 22, 'home') + at(136, 18, 0, 0, '<h2 style="font-size:38px;color:#fff">Айшаға арналған ертегілер</h2><p style="color:#CFC6FF;font-size:21px">Ұйықтар алдында бірге оқимыз</p>') + at(1148, 22, 0, 0, face('girl', 60, 2.3, '#F2B84B', 3))
    + tale(T('page_13_girl'), 'Маса Алланың жаратылысы', 56, 112, 272, 300) + tale(C('noah.png'), 'Нұхтың кемесі', 350, 112, 272, 300) + tale(C('luna.png'), 'Рамазан айы', 644, 112, 272, 300) + tale(C('poezd.png'), 'Сабыр еліне пойыз', 938, 112, 272, 300)
    + ['firefly', 'tepliy', 'camel', 'crescent'].map((n, i) => tale(C(n + '.png'), '', 56 + i * 294, 436, 272, 220)).join('')],

  '11_tale': [NIGHT, '#FFD978', () => round(56, 22, 'back') + at(1148, 22, 0, 0, face('girl', 60, 2.3, '#F2B84B', 3)) + at(90, 100, 560, 400, '', `background-image:url('${T('page_1_girl')}')`, 'cover')
    + at(700, 110, 500, 0, '<small class="lab" style="color:#FFD978">АЙША ТУРАЛЫ ЕРТЕГІ</small><h1 style="font-size:50px;color:#fff;margin:12px 0">Маса Алланың жаратылысы</h1><p style="color:#CFC6FF;font-size:23px">44 бет · Айша — басты кейіпкер</p>') + btn('Оқу', 700, 410, 220) + btn(`${svg('sound', 28, '#2B1F5C')} Тыңдау`, 940, 410, 240, 'white')],

  '12_reading': ['#000', null, () => at(0, 0, 1266, 585, '', `background:url('${T('page_8_girl')}') 50% 35%/cover`) + round(56, 22, 'home') + at(126, 28, 0, 44, '9 / 44', '', 'tag') + round(1070, 22, 'menu') + at(1150, 20, 0, 0, face('girl', 58, 2.3, '#F2B84B', 3))
    + at(160, 448, 946, 112, '<span>Кешкі ас үстінде <b>Айша</b>: «Анашым, масалар<br>не үшін жаратылған?» — деп сұрады.</span>', '', 'text') + round(72, 472, 'back', 64) + at(1130, 472, 64, 64, svg('next', 32, '#fff', 3), 'background:#D94A73', 'round')],

  '13_voices': [NIGHT, '#FFD978', () => round(56, 22, 'back') + at(0, 28, 1266, 0, '<h2 style="font-size:38px;color:#fff">Ертегіні кім оқиды?</h2>', 'text-align:center')
    + [['nm', 'Ер дауысы', 'Диктор', '#8F7BE0', 1.15, .58], ['mom', 'Анамның дауысы', 'Өзі жазып қойған', '#F2B84B', 1.25, .52], ['nw', 'Әйел дауысы', 'Диктор', '#8F7BE0', 1.3, .56]].map(([w, t, s, c, k, fy], i) => { const big = i === 1, W = big ? 320 : 270, H = big ? 360 : 310, x = [130, 473, 866][i], y = big ? 104 : 150;
      return at(x, y, 0, 0, arch(w, W, H, k, .5, fy, c)) + at(x - 20, y + H + 12, W + 40, 0, `<h3 style="color:#fff;font-size:${big ? 32 : 28}px">${t}</h3><p style="color:${big ? '#FFD978' : '#CFC6FF'};font-size:20px">${s}</p>`, 'text-align:center') + (big ? at(x + W / 2 - 34, y + H - 70, 68, 68, PLAY(32), 'background:#D94A73;box-shadow:0 0 0 5px #fff', 'round') : ''); }).join('')],

  '14_coloring': [DAY, '#B4752F', () => round(56, 22, 'back') + at(136, 30, 0, 0, '<h2 style="font-size:34px">Мешітті боя</h2>') + at(1148, 20, 0, 0, face('girl', 56, 2.3, '#F2B84B', 3))
    + at(90, 92, 700, 464, `<div style="width:100%;height:100%;border-radius:22px;background:url('${url('Design/Investor/covers/mosque_paint.png')}') center/cover"></div>`, 'padding:12px', 'card')
    + at(826, 92, 384, 464, `<h3 style="text-align:center;margin-bottom:22px">Түс таңда</h3><div class="pal">${['#E8453C', '#F59A2E', '#FFD83D', '#8FD14F', '#2FA84F', '#5BC3F0', '#3C6FE0', '#9B59D0', '#FF8FBF', '#A0633A', '#FFD2B0', '#fff'].map((c, i) => `<i style="background:${c};${i === 5 ? 'box-shadow:0 0 0 4px #fff,0 0 0 8px #2B1F5C' : ''}"></i>`).join('')}</div>`, 'padding:28px', 'card')],

  '15_trace': [NIGHT, '#FFD978', () => {
    const moon = 'M470 92 A170 170 0 1 0 590 330 A138 138 0 1 1 470 92 Z', st = 'M690 120 L712 168 L764 174 L726 210 L736 262 L690 236 L644 262 L654 210 L616 174 L668 168 Z';
    return round(56, 22, 'back') + at(0, 26, 1266, 0, '<h2 style="font-size:36px;color:#fff">Айды саусағыңмен сызып шық</h2>', 'text-align:center') + at(1148, 22, 0, 0, face('girl', 60, 2.3, '#F2B84B', 3))
      + at(190, 92, 886, 464, `<svg width="886" height="464" viewBox="130 58 720 430" preserveAspectRatio="xMidYMid meet"><g fill="none" stroke-linecap="round" stroke-linejoin="round"><path d="${moon}" fill="#FFF3CF" stroke="#E6DDF5" stroke-width="24"/><path d="${moon}" stroke="#8F7BE0" stroke-width="7" stroke-dasharray="0.1 20"/><path id="ink" d="${moon}" pathLength="100" stroke="#F2B84B" stroke-width="24" stroke-dasharray="43 100"/>
<path d="${st}" fill="#FFF3CF" stroke="#E6DDF5" stroke-width="16"/><path d="${st}" stroke="#8F7BE0" stroke-width="5" stroke-dasharray="0.1 16"/></g><g id="tip"><circle r="21" fill="#D94A73" stroke="#fff" stroke-width="6"/></g></svg><script>const p=document.getElementById('ink'),q=p.getPointAtLength(p.getTotalLength()*.43);document.getElementById('tip').setAttribute('transform','translate('+q.x+','+q.y+')')</script>`, '', 'card'); }],
};

const css = `
${[['Medium', 500], ['Bold', 700], ['ExtraBold', 800]].map(([n, w]) => `@font-face{font-family:TT;font-weight:${w};src:url("${F(`TTRoundsNeue-${n}-KZ`)}")}`).join('')}
@font-face{font-family:Naskh;font-weight:700;src:url("${F('NotoNaskhArabic-Bold')}")}
*{box-sizing:border-box;margin:0}body{width:1266px;height:585px;overflow:hidden;position:relative;font:500 22px/1.25 TT;color:#2B1F5C}
h1,h2,h3{font-weight:800;line-height:1.12;text-wrap:balance}h3{font-size:28px}b{font-weight:700}small{display:block;font-size:19px}.mut{color:#6A5A8C}.lab{color:#C93D67;font-weight:800;font-size:18px;letter-spacing:.5px}.nm{color:#C93D67;font-weight:800}
.round{border-radius:50%;background:#fff;display:flex;align-items:center;justify-content:center;box-shadow:0 5px 14px rgba(43,31,92,.16)}
.steps{display:flex;gap:10px}.steps i{flex:1;border-radius:6px;background:#fff;box-shadow:0 1px 4px rgba(43,31,92,.14)}.steps i.on{background:#D94A73}
.stat{display:flex;align-items:center;gap:10px;background:#fff;border-radius:30px;height:54px;padding:0 22px;font-weight:800;font-size:23px;box-shadow:0 5px 14px rgba(43,31,92,.1);white-space:nowrap}
.pillb{display:flex;align-items:center;gap:12px;background:#fff;border-radius:30px;padding:0 18px 0 8px;font-weight:700;font-size:22px;box-shadow:0 5px 14px rgba(43,31,92,.1);white-space:nowrap}
.btn{display:flex;align-items:center;justify-content:center;gap:12px;background:#D94A73;color:#fff;font-weight:800;font-size:27px;border-radius:34px;box-shadow:0 6px 0 #A92F55;white-space:nowrap}.btn.green{background:#1F9D7A;box-shadow:0 6px 0 #14745A}.btn.white{background:#fff;color:#2B1F5C;box-shadow:0 6px 0 rgba(43,31,92,.2)}
.card{background:#fff;border-radius:34px;box-shadow:0 12px 32px rgba(43,31,92,.14)}
.tile{background:#fff;border-radius:28px;padding:10px;text-align:center;font-size:21px;box-shadow:0 8px 20px rgba(43,31,92,.12)}.tile .pic{height:146px;border-radius:20px;display:flex;align-items:center;justify-content:center;margin-bottom:8px}
.text{background:#fff;border-radius:30px;display:flex;align-items:center;justify-content:center;text-align:center;font-weight:700;font-size:30px;line-height:1.28;box-shadow:0 10px 30px rgba(20,10,50,.3)}.text b{color:#C93D67;font-weight:800}
.tag{display:inline-flex;align-items:center;gap:10px;background:#fff;border-radius:22px;padding:0 18px;font-weight:700;font-size:21px;box-shadow:0 4px 12px rgba(30,15,60,.2);white-space:nowrap}.tag u{width:12px;height:12px;border-radius:50%}
.pick{width:64px;height:64px;border-radius:50%;background:#fff;display:flex;align-items:center;justify-content:center;margin-bottom:16px;box-shadow:0 4px 12px rgba(43,31,92,.14)}.pick img{max-width:40px;max-height:40px}.pick.sel{box-shadow:0 0 0 4px #D94A73}
.mic,.play{background:#D94A73;border-radius:50%;display:flex;align-items:center;justify-content:center}.mic{box-shadow:0 0 0 12px rgba(217,74,115,.2)}.play{width:72px;height:72px;flex:none}
.ok{display:inline-block;background:#1F9D7A;color:#fff;font-weight:800;font-size:27px;border-radius:34px;padding:14px 32px}
.quiz{background:#fff;border-radius:30px;padding:14px;text-align:center;font-size:24px;box-shadow:0 8px 22px rgba(43,31,92,.12)}.quiz.good{box-shadow:0 0 0 6px #1F9D7A,0 10px 24px rgba(31,157,122,.3)}.qp{height:216px;background:#FDF1DC;border-radius:20px;display:flex;align-items:center;justify-content:center;margin-bottom:12px}.tick{position:absolute;right:-14px;top:-14px;width:54px;height:54px;border-radius:50%;background:#1F9D7A;display:flex;align-items:center;justify-content:center;box-shadow:0 0 0 4px #fff}
.done{background:#E7F6EE;border-radius:24px;padding:16px 22px;display:flex;align-items:center;gap:16px;font-size:26px;white-space:nowrap}.done .box{width:46px;height:46px;border-radius:14px;background:#1F9D7A;display:flex;align-items:center;justify-content:center;flex:none}.by{margin-left:auto;display:flex;align-items:center;gap:10px;font-size:19px;color:#1B6B50}
.row{background:#fff;border-radius:28px;display:flex;align-items:center;gap:20px;padding:0 24px;box-shadow:0 6px 18px rgba(20,90,70,.1)}.row b{font-size:26px}
.cover{border-radius:26px;background-size:cover;background-position:center;overflow:hidden;box-shadow:0 12px 28px rgba(5,0,40,.45),inset 0 0 0 4px rgba(255,255,255,.9)}.cap{position:absolute;left:0;right:0;bottom:0;padding:56px 18px 16px;color:#fff;font-weight:800;font-size:25px;line-height:1.12;background:linear-gradient(transparent,rgba(20,12,64,.9))}
.pal{display:grid;grid-template-columns:repeat(3,76px);gap:16px 26px;justify-content:center}.pal i{width:76px;height:76px;border-radius:50%;box-shadow:inset 0 0 0 2px rgba(43,31,92,.14)}`;

const want = process.argv.slice(2), out = path.join(__dirname, 'app-screens');
for (const d of [out, path.join(__dirname, 'html')]) fs.mkdirSync(d, { recursive: true });
for (const [n, [bg, pc, f]] of Object.entries(screens)) {
  if (want.length && !want.some(w => n.startsWith(w))) continue;
  const h = path.join(__dirname, 'html', 'app_' + n + '.html');
  fs.writeFileSync(h, `<!doctype html><meta charset="utf-8"><style>${css}body{background:${bg}}</style><body>${pc ? `<div style="position:absolute;inset:0;background:${star8(pc, .13)}"></div>` : ''}${f()}</body>`);
  execFileSync('C:/Program Files/Google/Chrome/Application/chrome.exe', ['--headless=new', '--disable-gpu', '--hide-scrollbars', '--allow-file-access-from-files', '--force-device-scale-factor=2',
    '--window-size=1266,585', '--virtual-time-budget=4000', '--screenshot=' + path.join(out, n + '.png'), 'file:///' + encodeURI(h.replace(/\\/g, '/'))], { stdio: 'ignore' });
  console.log(n);
}
