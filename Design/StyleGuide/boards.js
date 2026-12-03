// Builds the style guide boards (HTML -> headless Chrome): node boards.js -> style_board.png, cast_board.png
const fs = require('fs'), path = require('path'), { execFileSync } = require('child_process');
const ROOT = path.resolve(__dirname, '../..');
const url = p => 'file:///' + encodeURI(path.resolve(ROOT, p).replace(/\\/g, '/'));
const R = n => url(`Design/StyleGuide/ref/${n}.png`), F = n => url(`Assets/Fonts/${n}.ttf`);
const css = `${[['Medium', 500], ['Bold', 700], ['ExtraBold', 800]].map(([n, w]) => `@font-face{font-family:TT;font-weight:${w};src:url("${F(`TTRoundsNeue-${n}-KZ`)}")}`).join('')}
*{box-sizing:border-box;margin:0}body{font:500 22px/1.3 TT;color:#2B1F5C;background:#FFF8EE;padding:40px}h1{font-weight:800;font-size:44px}h2{font-weight:800;font-size:26px;margin:28px 0 12px}p{color:#6A5A8C}
.grid{display:grid;gap:18px}.img{border-radius:18px;background-size:cover;background-position:center;box-shadow:0 8px 20px rgba(60,30,10,.18)}.cap{font-size:17px;margin-top:6px;color:#6A5A8C}
.sw{display:flex;gap:12px}.sw i{width:120px;height:70px;border-radius:14px;display:flex;align-items:flex-end;padding:6px 8px;font-style:normal;font-size:14px;font-weight:700;color:#fff;text-shadow:0 1px 2px rgba(0,0,0,.4)}
.card{background:#fff;border-radius:22px;padding:14px;box-shadow:0 8px 20px rgba(60,30,10,.14)}.card b{display:block;font-weight:800;font-size:24px;margin-top:10px}.card span{font-size:16px;color:#6A5A8C}`;
const fig = (n, h, c) => `<div><div class="img" style="height:${h}px;background-image:url('${R(n)}')"></div>${c ? `<div class="cap">${c}</div>` : ''}</div>`;
// crops from n_family (2048x1152) and n_kids
const crop = (n, x, y, w, h, H) => { const k = H / h; return `<div class="img" style="height:${H}px;width:${w * k}px;background:url('${R(n)}') ${-x * k}px ${-y * k}px/${2048 * k}px ${1152 * k}px no-repeat"></div>`; };
const boards = {
  style_board: [1900, `<h1>Nooria · книжная гуашь</h1><p>Плоская детская книжная иллюстрация, мягкая гуашь с фактурой кисти, тёплый свет, живые глаза. Каждый экран — целая сцена, интерфейс поверх.</p>
<h2>Сцены (как рисовать)</h2><div class="grid" style="grid-template-columns:repeat(3,1fr)">${fig('paint_dinner', 330, 'Эталон: бабушка угощает внуков')}${fig('sc_table', 330, 'Әли за дастарханом')}${fig('sc_steppe', 330, 'Айша и корова в степи')}${fig('sc_wash', 330, 'Әли моет руки')}${fig('n_kids', 330, 'Айша и Әли крупно')}${fig('n_family', 330, 'Вся семья')}</div>
<h2>Экраны (как накладывать интерфейс)</h2><div class="grid" style="grid-template-columns:repeat(2,1fr)">${fig('screen_dinner', 390, 'Реплика + перевод + кнопка «Қайтала»')}${fig('screen_steppe', 390, 'Подсказка с динамиком + карточка «Білесің бе?»')}</div>
<h2>Цвета интерфейса</h2><div class="sw">${[['#2B1F5C', 'текст'], ['#D94A73', 'главная кнопка'], ['#1F9D7A', 'успех'], ['#F2B84B', 'звёзды, выбор'], ['#5A3FB0', 'арабский'], ['#FFF6E0', 'фон карточки'], ['#FFFFFF', 'карточки']].map(([c, t]) => `<i style="background:${c};${c === '#FFFFFF' || c === '#FFF6E0' ? 'color:#2B1F5C;text-shadow:none;box-shadow:inset 0 0 0 2px #eee' : ''}">${t}<br>${c}</i>`).join('')}</div>`],
  cast_board: [1900, `<h1>Герои Nooria</h1><p>Одни и те же описания в каждом промпте — тогда герои узнаются из сцены в сцену.</p>
<div style="display:flex;gap:18px;margin-top:24px;align-items:flex-end">${[
    ['n_kids', 330, 60, 760, 1000, 'Айша', 'девочка ~6 лет, сиреневый хиджаб (закрывает волосы и шею), длинное жёлтое платье'],
    ['n_kids', 1060, 40, 760, 1000, 'Әли', 'мальчик ~6 лет, чёрные волосы, белая тюбетейка, длинная мятная рубаха'],
  ].map(([n, x, y, w, h, t, d]) => `<div class="card" style="width:430px">${crop(n, x, y, w, h, 400)}<b>${t}</b><span>${d}</span></div>`).join('')}</div>
<div style="display:flex;gap:18px;margin-top:24px">${[
    [60, 250, 380, 700, 'Әже', 'бабушка: белый платок, тёмно-зелёный бархатный жилет, длинное платье'],
    [330, 200, 300, 520, 'Ата', 'дедушка: длинная белая борода, белая тюбетейка, бежевая рубаха'],
    [480, 250, 380, 700, 'Ана', 'мама: нежно-розовый хиджаб, длинное персиковое платье'],
    [1380, 120, 600, 760, 'Әке', 'папа: короткая тёмная борода, белая тюбетейка, длинная серая рубаха'],
  ].map(([x, y, w, h, t, d]) => `<div class="card" style="width:430px">${crop('n_family', x, y, w, h, 300)}<b>${t}</b><span>${d}</span></div>`).join('')}</div>
<h2>Логопед (светская версия)</h2><div style="display:flex;gap:18px">${[['k_crow', 'Айым: косички с красными лентами, жёлтое платье с белым воротником'], ['k_table_boy', 'Ерлан: короткие чёрные волосы, оранжевое худи, джинсы']].map(([n, d]) => `<div class="card" style="width:600px">${fig(n, 300)}<span>${d}</span></div>`).join('')}</div>`],
};
fs.mkdirSync(path.join(__dirname, 'html'), { recursive: true });
for (const [n, [w, body]] of Object.entries(boards)) {
  const h = path.join(__dirname, 'html', n + '.html');
  fs.writeFileSync(h, `<!doctype html><meta charset="utf-8"><style>${css}body{width:${w}px}</style><body>${body}</body>`);
  execFileSync('C:/Program Files/Google/Chrome/Application/chrome.exe', ['--headless=new', '--disable-gpu', '--hide-scrollbars', '--allow-file-access-from-files',
    `--window-size=${w},2200`, '--virtual-time-budget=4000', '--screenshot=' + path.join(__dirname, n + '.png'), 'file:///' + encodeURI(h.replace(/\\/g, '/'))], { stdio: 'ignore' });
  console.log(n);
}
