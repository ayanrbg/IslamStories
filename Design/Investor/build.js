// Investor screens (Kazakh), 1920x1080. usage: node build.js [ids...]   -> out/NN_name.png
const fs = require('fs'), path = require('path'), { execFileSync } = require('child_process');
const ROOT = path.resolve(__dirname, '../..');
const url = p => 'file:///' + encodeURI(path.resolve(ROOT, p).replace(/\\/g, '/'));
const A = n => url('Assets/UI/Lessons/Art/' + n + '.png');
const L = n => url('Assets/StreamingAssets/BundledLessons/bismillah/media/' + n + '.jpg');
const T = n => url('Assets/StreamingAssets/BundledTales/komar/' + n + '.jpg');
const P = n => url('Design/Investor/photos/' + n + '.png');
const F = n => url('Assets/Fonts/' + n + '.ttf');
const PH = JSON.parse(fs.readFileSync(path.join(__dirname, 'photos.json'), 'utf8'));
const img = (s, st = '') => `<img src="${s}" style="${st}">`;
const at = (x, y, w, h, inner = '', st = '', c = '') =>
  `<div class="${c}" style="position:absolute;left:${x}px;top:${y}px;${w ? `width:${w}px;` : ''}${h ? `height:${h}px;` : ''}${st}">${inner}</div>`;

let uid = 0;
// Mihrab-arch window: our own frame for every photo and camera view.
function arch(src, w, h, o = {}) {
  const id = 'a' + (++uid);
  const d = `M0,${h} L0,${h * .4} C0,${h * .2} ${w * .3},${h * .17} ${w / 2},0 C${w * .7},${h * .17} ${w},${h * .2} ${w},${h * .4} L${w},${h} Z`;
  const z = o.zoom || 1, iw = w * z, ih = h * z, ix = (w - iw) * (o.fx ?? .5), iy = (h - ih) * (o.fy ?? .5);
  return `<svg width="${w + 24}" height="${h + 24}" viewBox="-12 -12 ${w + 24} ${h + 24}" style="overflow:visible;display:block">
<defs><clipPath id="${id}"><path d="${d}"/></clipPath></defs>
<path d="${d}" fill="${o.fill || '#fff'}" stroke="${o.stroke || '#F6C45A'}" stroke-width="18" stroke-linejoin="round"/>
<image href="${src}" x="${ix}" y="${iy}" width="${iw}" height="${ih}" preserveAspectRatio="xMidYMid ${o.fit || 'slice'}" clip-path="url(#${id})"/>
${o.fit ? `<path d="${d}" fill="none" stroke="${o.stroke || '#F6C45A'}" stroke-width="18" stroke-linejoin="round"/>` : ''}
<path d="${d}" fill="none" stroke="#fff" stroke-opacity=".55" stroke-width="3"/></svg>`;
}
const star8 = (c, o) => `url('data:image/svg+xml,${encodeURIComponent(`<svg xmlns="http://www.w3.org/2000/svg" width="160" height="160"><g fill="none" stroke="${c}" stroke-opacity="${o}" stroke-width="2.5"><rect x="45" y="45" width="70" height="70"/><rect x="45" y="45" width="70" height="70" transform="rotate(45 80 80)"/><circle cx="80" cy="80" r="20"/><path d="M0 80H30M130 80H160M80 0V30M80 130V160"/></g></svg>`).replace(/'/g,'%27')}')`;
// background, pattern colour, pattern opacity, headline colour, subtitle colour
const BG = {
  night: ['linear-gradient(120deg,#1B1450 0%,#33248A 55%,#5A3AA8 100%)', '#FFD978', .10, '#fff', '#CFC6FF'],
  dawn: ['linear-gradient(120deg,#FFF3DC 0%,#FFE0C2 60%,#FBC9C4 100%)', '#B4552F', .10, '#2B1F5C', '#6A5588'],
  mint: ['linear-gradient(120deg,#E4F7EC 0%,#C3EBD9 60%,#9BD9D0 100%)', '#0E6B5C', .10, '#123F3F', '#39706A'],
  sand: ['linear-gradient(120deg,#FFEFC4 0%,#FFD98A 60%,#F8B95B 100%)', '#8A4B0F', .10, '#3A1F4F', '#75502F'],
  teal: ['linear-gradient(120deg,#0C3B4A 0%,#12606A 55%,#1F8C86 100%)', '#FFE29A', .10, '#fff', '#BFE9E2'],
};
const head = (h, s, o = {}) => at(o.x ?? 96, o.y ?? 96, o.w ?? 640, 0,
  `<h1 style="font-size:${o.fs || 82}px">${h}</h1><p style="font-size:${o.ps || 36}px">${s}</p>${o.extra || ''}`, o.st || '');
const top = (h, s) => head(h, s, { w: 1728, y: 56, fs: 84, ps: 38, st: 'text-align:center' });
const chip = (ic, t) => `<div class="chip">${ic ? img(A(ic), 'height:46px') : ''}<span>${t}</span></div>`;
const phone = (x, y, w, inner, o = {}) => at(x, y, 0, 0,
  `<div class="bezel"><div class="scr" style="background:${o.bg || '#FDF4E3'}">${inner}</div></div>`,
  `transform-origin:0 0;transform:scale(${w / 1276}) rotate(${o.rot || 0}deg)`);
const bar = n => at(450, 24, 340, 20, [1, 2, 3, 4, 5].map(i => `<i class="${i <= n ? 'on' : ''}"></i>`).join(''), '', 'bar');
const X = at(40, 24, 60, 60, '<svg viewBox="0 0 24 24" width="30"><path d="M5 5 19 19M19 5 5 19" stroke="#4A3A86" stroke-width="3.6" stroke-linecap="round"/></svg>', '', 'round');
const PAT = (c, o) => `<div style="position:absolute;inset:0;background:${star8(c, o)}"></div>`;
const ph = (p, w, h, stroke) => arch(P(p.f), w, h, { stroke, zoom: p.zoom, fx: p.fx, fy: p.fy });
const mask = (p, x0, y0) => img(A(p.mask), `position:absolute;left:${x0 + p.mx}px;top:${y0 + p.my}px;width:${p.mw}px;transform:rotate(${p.mr || 0}deg);filter:drop-shadow(0 6px 8px rgba(30,15,60,.35))`);

const shots = {
  '01_cover': ['night', () =>
    at(960, 50, 0, 0, ph(PH.cover, 860, 1050))
    + at(850, 120, 0, 0, img(A('mask_fanous'), 'width:190px;filter:drop-shadow(0 0 50px #FFC95A)'))
    + at(96, 84, 0, 0, `<div class="logo">${img(A('topic_sleep'), 'height:84px')}<b>Nooria</b></div>`)
    + head('Имандылық<br>балалықтан<br>басталады', '3–8 жастағы балаларға арналған исламдық сабақтар мен ертегілер', { y: 290, fs: 104, w: 760, ps: 40 })
    + at(96, 870, 0, 0, chip('reward_star', 'Күніне бар болғаны 5 минут'))],

  '02_repeat': ['night', () =>
    top('Досымен бірге дауыстап айтады', 'Досын тыңдайды, қайталайды, өз дауысын естиді')
    + phone(310, 290, 1300, PAT('#6B4BC0', .07) + X + bar(2)
      + at(110, 56, 0, 0, ph(PH.boy, 400, 400, '#3FB68B')) + at(680, 56, 0, 0, ph(PH.girl, 400, 400, '#E0577B')) + mask(PH.girl, 692, 68)
      + at(56, 396, 0, 56, '<u style="background:#3FB68B"></u>Жүсіп', '', 'tag') + at(820, 396, 0, 56, '<u style="background:#E0577B"></u>Бұл сен, Айша', '', 'tag')
      + at(1130, 120, 0, 0, ['mask_crown', 'mask_fanous', 'mask_stars'].map(m => `<div class="pick ${m === PH.girl.mask ? 'sel' : ''}">${img(A(m))}</div>`).join(''))
      + at(60, 492, 440, 90, '<b style="font-size:50px;font-weight:800">Бисмиллә</b>', 'text-align:right;line-height:80px')
      + at(742, 494, 420, 90, 'بِسْمِ ٱللَّٰهِ', 'font:700 50px/84px Naskh;color:#6B4BC0')
      + at(550, 426, 140, 140, img(A('icon_mic'), 'height:92px'), '', 'mic'), { bg: '#FFE9B8' })
    + at(0, 975, 1920, 0, chip('', 'Бейне мен дауыс сақталмайды, ешқайда жіберілмейді'), 'display:flex;justify-content:center')],

  '03_steps': ['dawn', () =>
    top('Күніне 5 минут — 5 қадам', 'Оқиғадан бастап нақты игі іске дейін')
    + [['Оқиға', { s: L('deed'), fit: 'meet', zoom: .92, fy: .7 }, '#8B6BE0'], ['Қайталау', PH.girl, '#3FB68B'], ['Сұрақ', { s: A('topic_food'), fit: 'meet', zoom: .78, fy: .6, fill: '#DDF0FC' }, '#3A9BD9'],
      ['Игі іс', PH.mom, '#E0577B'], ['Марапат', { s: A('reward_star'), fit: 'meet', zoom: .8, fy: .6, fill: '#FFEFC4' }, '#F0A52E']]
      .map(([t, o, c], i) => at(86 + i * 354, 330 + (i % 2 ? 70 : 0), 324, 0,
        arch(o.s || P(o.f), 300, 450, { ...o, stroke: c }) + `<div class="step"><em style="background:${c}">${i + 1}</em>${t}</div>`)).join('')],

  '04_life': ['sand', () =>
    at(60, 60, 0, 0, ph(PH.mom, 880, 940, '#fff'))
    + head('Экраннан —<br>өмірге', 'Сабақ дастарқан басында жалғасады: бала үйренгенін анасымен бірге жасайды', { x: 1010, y: 110, w: 830, fs: 104, ps: 40 })
    + at(1010, 600, 820, 0, `<div class="card"><small>АНАМЕН БІРГЕ ТАПСЫРМА</small><h3>Түскі ас алдында бірге «Бисмиллә» деңіздер</h3><div class="done"><svg viewBox="0 0 24 24" width="52"><circle cx="12" cy="12" r="12" fill="#3FB66F"/><path d="M6.5 12.5 10.5 16.5 18 8.5" stroke="#fff" stroke-width="2.8" fill="none" stroke-linecap="round"/></svg><b>Бірге жасадық</b><span>анасы белгіледі</span></div></div>`)],

  '05_tree': ['mint', () =>
    head('Әр игі іс — ағаштағы жапырақ', 'Бала жасаған жақсылығының қалай өсетінін көреді', { y: 150, w: 720, fs: 88, ps: 40 })
    + at(96, 720, 0, 0, [1, 2, 3, 4].map((n, i) => img(A('tree_stage' + n), `height:${90 + i * 50}px;margin-right:26px`)).join(''), 'display:flex;align-items:flex-end;white-space:nowrap')
    + at(960, 70, 0, 0, arch(A('tree_full'), 840, 930, { fit: 'meet', zoom: .82, fy: .88, fill: '#FFF3CF' }))
    + [['leaf_green', 'Бисмиллә дедім', 820, 560], ['leaf_gold', 'Анама көмектестім', 1420, 420], ['leaf_green', 'Ойыншығыммен бөлістім', 1300, 790]]
      .map(([i, t, x, y]) => at(x, y, 0, 0, `<div class="leaf">${img(A(i), 'height:74px')}<b>${t}</b></div>`)).join('')],

  '06_tale': ['teal', () =>
    top('Ертегінің кейіпкері — өз балаңыз', 'Аты мәтінде, бейнесі суретте: әр балаға өз ертегісі')
    + [['girl', 'Айша', 60, 330, -2], ['boy', 'Әли', 990, 300, 2]].map(([g, n, x, y, r]) => phone(x, y, 870,
      img(T('page_8_' + g), 'width:1240px;height:590px;object-fit:cover') + at(34, 22, 0, 64, '9 / 44', '', 'pill')
      + at(110, 424, 1020, 0, `Кешкі ас үстінде <b>${n}</b>: «Анашым, масалар не үшін жаратылған?» — деп сұрады.`, '', 'tale'), { rot: r })).join('')
    + at(0, 815, 1920, 0, ['tale_camel_tear', 'tale_ramadan_moon', 'tale_noah_ark', 'tale_firefly_nur', 'tale_dua_garden'].map((t, i) => img(A(t), `height:210px;margin:0 22px;transform:rotate(${(i - 2) * 3}deg)`)).join(''), 'text-align:center')],

  '07_voice': ['night', () =>
    at(1010, 50, 0, 0, ph(PH.voice, 840, 1050))
    + head('Ұйықтар алдында —<br>ананың дауысы', 'Ата-ана ертегіні бір рет жазып қояды. Бала оны кез келген кеште тыңдайды', { y: 130, w: 860, fs: 88, ps: 40 })
    + at(96, 680, 830, 0, `<div class="card rec"><div class="mic2">${img(A('icon_mic'), 'height:84px')}</div><div><h3>Ата-ана дауысы</h3><svg width="520" height="84">${Array.from({ length: 40 }, (_, i) => { const h = 14 + Math.abs(Math.sin(i * 1.7) * Math.cos(i * .45)) * 66; return `<rect x="${i * 13}" y="${42 - h / 2}" width="7" height="${h}" rx="3.5" fill="${i < 24 ? '#E0577B' : '#D9D0F2'}"/>`; }).join('')}</svg></div></div>`)],

  '08_hands': ['dawn', () =>
    top('Қолымен де үйренеді', 'Саусағымен сызып шығады, өз қолымен бояйды')
    + at(120, 320, 810, 680, `<h3>Сызып шық</h3>${img(A('trace_tile'), 'height:480px')}`, '', 'board')
    + at(990, 320, 810, 680, `<h3>Боямалар</h3>${img(A('coloring_tile'), 'height:420px')}<div class="pal">${['#E0577B', '#F0A52E', '#FFD84D', '#3FB66F', '#3A9BD9', '#8B6BE0'].map(c => `<i style="background:${c}"></i>`).join('')}</div>`, '', 'board')],

  '09_parents': ['teal', () =>
    head('Ата-ана жетістікті көріп отырады', 'Бала не үйренді, не әдетке айналды, бүгін не істеу керек', { y: 190, w: 620, fs: 78, ps: 38, extra: '<div class="dev">Дизайн · әзірленуде</div>' })
    + phone(740, 250, 1130, at(50, 34, 0, 0, '<b style="font-size:48px;font-weight:800">Ата-аналарға</b>')
      + [['3', 'сабақ'], ['13', 'жұлдыз'], ['15', 'жапырақ'], ['5', 'күн қатарынан']].map(([n, t], i) => at(50 + i * 290, 106, 270, 150, `<b>${n}</b>${t}`, '', 'stat')).join('')
      + at(50, 276, 560, 280, '<h4>Әдеттер</h4><p>Бисмиллә <em>әдетке айналды</em></p><p>Сәлемдесу <em>өтілді</em></p><p>Шүкір ету <em>өтілді</em></p>', '', 'list')
      + at(630, 276, 560, 280, '<h4>Белгі күтуде</h4><p style="line-height:1.25">Түскі ас алдында бірге «Бисмиллә» деңіздер</p><div class="btn">Белгілеу</div>', '', 'list'), { bg: '#F4F0FF' })],
};

const css = `
@font-face{font-family:TT;font-weight:500;src:url("${F('TTRoundsNeue-Medium-KZ')}")}
@font-face{font-family:TT;font-weight:700;src:url("${F('TTRoundsNeue-Bold-KZ')}")}
@font-face{font-family:TT;font-weight:800;src:url("${F('TTRoundsNeue-ExtraBold-KZ')}")}
@font-face{font-family:Naskh;font-weight:700;src:url("${F('NotoNaskhArabic-Bold')}")}
*{box-sizing:border-box;margin:0}body{width:1920px;height:1080px;overflow:hidden;position:relative;font-family:TT;font-weight:500}
h1{font-weight:800;line-height:1.08;letter-spacing:-1px;text-wrap:balance}h3{font-weight:800;color:#2B1F5C;font-size:46px;line-height:1.15}
h1+p{margin-top:22px;line-height:1.32;text-wrap:balance}
.chip,.logo,.pill,.tag,.leaf{display:inline-flex;align-items:center;gap:16px;white-space:nowrap}
.chip{background:#fff;color:#2B1F5C;font-weight:700;font-size:34px;border-radius:50px;padding:14px 38px}
.logo{color:#fff;font-size:70px}.logo b{font-weight:800}
.bezel{width:1276px;background:#140E38;padding:18px;border-radius:78px;box-shadow:0 40px 80px rgba(15,8,50,.38)}
.scr{width:1240px;height:590px;border-radius:60px;overflow:hidden;position:relative;color:#2B1F5C}
.round{background:#fff;border-radius:50%;display:flex;align-items:center;justify-content:center}
.bar{display:flex;gap:12px}.bar i{flex:1;background:#fff;border-radius:9px;height:18px}.bar i.on{background:#E0577B}
.btn{color:#fff;font-weight:700;font-size:32px;border-radius:40px;display:flex;align-items:center;justify-content:center;background:#3FB66F;width:240px;height:66px;margin-top:22px}
.pill{background:#fff;border-radius:40px;padding:0 30px;font-weight:700;font-size:30px}
.tag{background:#fff;border-radius:30px;padding:0 24px;font-weight:700;font-size:28px;box-shadow:0 4px 14px rgba(30,15,60,.2)}.tag u{width:16px;height:16px;border-radius:50%}
.pick{width:84px;height:84px;border-radius:50%;background:#fff;display:flex;align-items:center;justify-content:center;margin-bottom:16px}.pick img{max-width:54px;max-height:54px}.sel{box-shadow:0 0 0 6px #E0577B}
.mic{background:#E0577B;border-radius:50%;display:flex;align-items:center;justify-content:center;box-shadow:0 0 0 18px rgba(224,87,123,.25)}
.step{margin:18px 0 0 12px;width:300px;display:flex;align-items:center;justify-content:center;gap:16px;font-weight:800;font-size:44px;color:#2B1F5C}
.step em{font-style:normal;color:#fff;width:62px;height:62px;border-radius:50%;display:flex;align-items:center;justify-content:center;font-size:36px}
.card{background:#fff;border-radius:44px;padding:44px 50px;box-shadow:0 24px 60px rgba(60,30,20,.2)}.card small{color:#D4436A;font-weight:700;font-size:26px}.card h3{margin:12px 0 28px}
.done{background:#E9F8EF;border-radius:28px;padding:20px 28px;display:flex;align-items:center;gap:20px;font-size:34px;color:#2B1F5C}.done span{margin-left:auto;color:#2E8F5B;font-size:28px}
.rec{display:flex;gap:40px;align-items:center}.rec h3{margin:0 0 10px}.mic2{width:160px;height:160px;border-radius:50%;background:#E0577B;display:flex;align-items:center;justify-content:center;flex:none}
.archcard{width:860px;height:940px;background:radial-gradient(circle at 50% 55%,#FFFBE8,#FFF0BF);border-radius:430px 430px 60px 60px;border:14px solid #F6C45A;display:flex;align-items:flex-end;justify-content:center;padding-bottom:30px}
.leaf{background:#fff;border-radius:60px;padding:14px 40px 14px 24px;font-size:36px;color:#123F3F;box-shadow:0 16px 40px rgba(10,60,50,.22)}
.tale{background:#fff;border-radius:34px;padding:24px 40px;text-align:center;font-size:42px;line-height:1.25;color:#2B1F5C}.tale b{color:#D4436A}
.board{background:#fff;border-radius:60px;text-align:center;padding:40px;box-shadow:0 24px 60px rgba(90,40,30,.18)}.board h3{font-size:54px;margin-bottom:24px}
.pal{display:flex;justify-content:center;gap:22px;margin-top:24px}.pal i{width:72px;height:72px;border-radius:50%}
.stat{background:#fff;border-radius:30px;text-align:center;font-size:28px;color:#6A5588;padding-top:18px}.stat b{display:block;font-size:64px;line-height:1.1;color:#6B4BC0}
.list{background:#fff;border-radius:30px;padding:26px 34px;font-size:31px}.list h4{font-size:34px;margin-bottom:14px;font-weight:800}.list p{display:flex;justify-content:space-between;line-height:1.75}.list em{font-style:normal;color:#23874A}
.dev{display:inline-block;margin-top:44px;border:3px solid #FFD978;color:#FFD978;border-radius:40px;padding:12px 32px;font-size:32px;font-weight:700}`;

const want = process.argv.slice(2);
for (const d of ['out', 'html']) fs.mkdirSync(path.join(__dirname, d), { recursive: true });
for (const [n, [bg, f]] of Object.entries(shots)) {
  if (want.length && !want.some(w => n.startsWith(w))) continue;
  const [g, pc, po, hc, sc] = BG[bg], h = path.join(__dirname, 'html', n + '.html');
  fs.writeFileSync(h, `<!doctype html><meta charset="utf-8"><style>${css}body{background:${g}}h1{color:${hc}}h1+p{color:${sc}}</style><body>${PAT(pc, po)}${f()}</body>`);
  execFileSync('C:/Program Files/Google/Chrome/Application/chrome.exe', ['--headless=new', '--disable-gpu', '--hide-scrollbars', '--allow-file-access-from-files',
    '--window-size=1920,1080', '--virtual-time-budget=4000', '--screenshot=' + path.join(__dirname, 'out', n + '.png'), 'file:///' + encodeURI(h.replace(/\\/g, '/'))], { stdio: 'ignore' });
  console.log(n);
}
