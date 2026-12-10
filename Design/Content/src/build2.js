// MVP games list v2 (2026-12-10): simple games, big beautiful sprites, light Islam.
// node build2.js → games2.html → Chrome headless --print-to-pdf.
const fs = require('fs');
const path = require('path');
const F = 'file:///E:/UnityProjects/Fairy%20Tales/IslamStories/Assets/Fonts/';

const MECH = {
  drag: ['✋', 'Перетащить', '#FFE9D2', '#B4610F'],
  rub: ['🧽', 'Потереть', '#DCEEFF', '#2D6CB5'],
  tap: ['👆', 'Нажать', '#ECE3FF', '#6B47C2'],
  pour: ['💧', 'Налить / полить', '#DDF3F7', '#1F7C8C'],
  swipe: ['✂️', 'Провести пальцем', '#FFE1EC', '#B5306A'],
  trace: ['✏️', 'Обвести', '#E2F6E4', '#2E8A43'],
};
const STATUS = {
  have: ['Есть, довести до качества', '#FFF1D6', '#A0620A'],
  new: ['Новая', '#E6EEFF', '#2B55B8'],
  keep: ['Есть, оставить', '#E3F3E6', '#2E7D3E'],
};

const games = [
  { n: 1, name: 'Готовим', ar: 'نَطْبُخ', img: 'card_dastarkhan', status: 'have', mech: ['drag', 'swipe', 'tap'],
    does: 'Перетаскивает продукты в миску, мешает, режет пальцем, бросает в казан, украшает и подаёт.',
    levels: ['Баурсаки (уже есть)', 'Лепёшка в тандыре', 'Фруктовый салат', 'Сладкий чай с финиками', 'Плов'],
    islam: '«Бисмиллях» перед началом. В конце угощаем гостей или соседей.',
    note: 'Первая игра. Доводим её до уровня образца, остальные делаем по ней.' },
  { n: 2, name: 'Моем', ar: 'نَغْسِل', img: 'card_tahara', status: 'have', mech: ['rub', 'pour', 'drag'],
    does: 'Трёт грязь, мылит (поднимается пена), смывает водой и вытирает полотенцем.',
    levels: ['Руки перед едой', 'Посуда после еды', 'Фрукты', 'Барашек', 'Котёнок', 'Велосипед'],
    islam: 'Кумган, начинаем с правой руки. Голос: «Чистота — половина веры».',
    note: 'Вырастает из нынешней «Чистоты». Части тела по-арабски уходят.' },
  { n: 3, name: 'Убираемся', ar: 'نُرَتِّب', emoji: '🧸', status: 'new', mech: ['drag'],
    does: 'Раскладывает вещи по местам: игрушки в коробку, книги на полку, одежду в шкаф, обувь парами.',
    levels: ['Детская', 'Кухня', 'Двор', 'Вечер: всё убрали, свет гаснет, за окном ночь и звёзды'],
    islam: 'Коран кладём на верхнюю полку, молитвенный коврик аккуратно складываем.',
    note: 'Вечерний уровень заменяет отдельную игру «Перед сном».' },
  { n: 4, name: 'Огород', ar: 'البُسْتَان', img: 'apple', status: 'new', mech: ['drag', 'pour', 'tap'],
    does: 'Сажает семечко, поливает из лейки, нажимает на солнышко, растение растёт, урожай собирает в корзину.',
    levels: ['Финиковая пальма', 'Виноград', 'Гранат', 'Инжир', 'Олива'],
    islam: 'Плоды, которые упоминаются в Коране. Голос: «Всё растит Аллах». Часть урожая отдаём соседу.',
    note: '' },
  { n: 5, name: 'Ферма', ar: 'المَزْرَعَة', img: 'card_animals', status: 'have', mech: ['drag', 'rub', 'tap'],
    does: 'Кормит и поит животных, чешет щёткой, собирает яйца, наливает молоко, достаёт мёд.',
    levels: ['Корова', 'Верблюдица', 'Барашек', 'Курица', 'Пчёлы'],
    islam: 'Доброта к животным. Животное «представляется»: «Я ан-Нахль, про меня есть сура». Без «повтори слово».',
    note: 'Заменяет «Животных Корана» и «Звуки животных». Арт животных частично уже есть.' },
  { n: 6, name: 'Наряжаемся', ar: 'نَلْبَس', img: 'girl', status: 'new', mech: ['drag'],
    does: 'Одевает своего героя (с фото-лицом): перетаскивает одежду на неподвижную фигуру.',
    levels: ['На прогулку', 'В дождь', 'В гости', 'На праздник Айт'],
    islam: 'Одеваемся с правой стороны. Праздничный наряд на Айт.',
    note: 'Фигура не двигается, меняется только одежда. Фото-лицо здесь уместно.' },
  { n: 7, name: 'Строим мечеть', ar: 'نَبْنِي المَسْجِد', img: 'mosque', status: 'new', mech: ['drag', 'tap'],
    does: 'Собирает мечеть из крупных деталей (стены, купол, минарет, двери, фонарики), раскрашивает. Ночью нажимает на фонарики, и они загораются.',
    levels: ['Маленькая мечеть', 'Мечеть с минаретом', 'Мечеть в Рамадан с фонариками'],
    islam: 'В конце звучит настоящий азан (живая запись). Слово «масджид».',
    note: '' },
  { n: 8, name: 'Алиф-Ба', ar: 'أَلِف بَاء', img: 'card_letters', status: 'have', mech: ['trace', 'tap'],
    does: 'Обводит букву пальцем справа налево. Обведённая буква превращается в предмет на эту букву: ب — утёнок.',
    levels: ['ا ب ت ث (уже есть)', 'Дальше по одной-две буквы, всего 28'],
    islam: 'Арабские буквы — первый шаг к чтению Корана.',
    note: 'Упростить: убрать лишние шаги, оставить обводку и превращение.' },
  { n: 9, name: 'Раскраски, обводка, сказки', ar: '', img: 'card_coloring', status: 'keep', mech: ['tap', 'trace'],
    does: 'Всё, что уже есть в приложении.',
    levels: ['Раскраски: добавить страницы с героями и предметами из новых игр'],
    islam: 'Сказки об исламе. Пророки — только голосом, без рисунков.',
    note: '' },
];

const esc = s => String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;');
const chip = m => `<span class="chip" style="background:${MECH[m][2]};color:${MECH[m][3]}">${MECH[m][0]} ${MECH[m][1]}</span>`;
const stat = s => `<span class="chip" style="background:${STATUS[s][1]};color:${STATUS[s][2]}">${STATUS[s][0]}</span>`;
const pic = g => g.img ? `<div class="pic"><img src="img/${g.img}.jpg"></div>` : `<div class="pic emoji">${g.emoji}</div>`;

const card = g => `<div class="card">
  <div class="head">${pic(g)}<div class="ttl">
    <div class="nm"><span class="gid">${g.n}</span>${esc(g.name)}</div>
    ${g.ar ? `<div class="ar">${g.ar}</div>` : ''}
    <div class="chips">${g.mech.map(chip).join('')}${stat(g.status)}</div>
  </div></div>
  <table class="kv">
    <tr><td>Что делает ребёнок</td><td>${esc(g.does)}</td></tr>
    <tr><td>Уровни</td><td>${g.levels.map(esc).join(' · ')}</td></tr>
    <tr><td>Ислам (немного)</td><td>${esc(g.islam)}</td></tr>
    ${g.note ? `<tr><td>Заметка</td><td>${esc(g.note)}</td></tr>` : ''}
  </table>
</div>`;

const html = `<!doctype html><html lang="ru"><head><meta charset="utf-8"><title>Nooria — игры MVP</title><style>
@font-face{font-family:Rounds;src:url('${F}TTRoundsNeue-ExtraBold.ttf');font-weight:800}
@font-face{font-family:Rounds;src:url('${F}TTRoundsNeue-Bold.ttf');font-weight:700}
@font-face{font-family:Body;src:url('${F}Gilroy-Medium.ttf');font-weight:400}
@font-face{font-family:Naskh;src:url('${F}NotoNaskhArabic-Bold.ttf')}
@page{size:A4;margin:13mm 12mm}
*{box-sizing:border-box}
body{margin:0;font-family:Body,Naskh,'Segoe UI',sans-serif;font-size:10.6pt;color:#2B2A3A;line-height:1.4}
h1{font-family:Rounds;font-weight:800;font-size:27pt;margin:0 0 2mm;color:#3A2E7A}
h2{font-family:Rounds;font-weight:800;font-size:17pt;margin:0 0 2mm;color:#3A2E7A}
.lead{font-size:11.5pt;color:#555;margin:0 0 5mm}
.box{background:#F6F3FF;border-radius:4mm;padding:4mm 5mm;margin-bottom:4mm}
.box.warm{background:#FFF6E5}
.box b.t{font-family:Rounds;font-weight:700;font-size:12pt;color:#3A2E7A}
.box ul{margin:1.5mm 0 0;padding-left:5mm}.box li{margin:1.2mm 0}
.mech{display:flex;flex-wrap:wrap;gap:2mm;margin-top:2mm}
.list{width:100%;border-collapse:collapse;margin-top:1mm}
.list td{border-top:1px solid #E5E1F3;padding:1.8mm 1.5mm;vertical-align:top}
.list td.n{font-family:Rounds;font-weight:800;color:#7A66D6;width:8mm}
.list td.g{font-family:Rounds;font-weight:700;width:44mm}
.pb{break-before:page}
.card{width:calc(100% - 1.2mm);border:1.5px solid #E2DDF2;border-radius:4mm;padding:4mm;margin-bottom:4mm;break-inside:avoid}
.head{display:flex;gap:4.5mm;align-items:center;margin-bottom:2.5mm}
.pic{width:40mm;height:30mm;border-radius:3mm;overflow:hidden;flex:none;background:#fff;border:1px solid #EEE;display:flex;align-items:center;justify-content:center}
.pic img{max-width:100%;max-height:100%;object-fit:contain}
.pic.emoji{font-size:46pt;background:#F6F3FF;border:none}
.ttl{flex:1;min-width:0}
.nm{font-family:Rounds;font-weight:800;font-size:17pt}
.gid{display:inline-block;background:#3A2E7A;color:#fff;border-radius:2mm;padding:0 2.4mm;margin-right:2.5mm;font-size:13pt}
.ar{font-family:Naskh;font-size:15pt;color:#6B47C2;direction:rtl;text-align:left;unicode-bidi:plaintext;line-height:1.5}
.chip{display:inline-block;border-radius:10px;padding:0.4mm 2.6mm;margin:0.6mm 1mm 0.6mm 0;font-size:9pt;font-weight:600}
.kv{border-collapse:collapse;width:100%}
.kv td{padding:1mm 0;vertical-align:top}
.kv td:first-child{width:41mm;padding-right:3mm;color:#888}
</style></head><body>

<h1>Nooria: игры MVP</h1>
<p class="lead">Несколько простых игр, сделанных очень качественно. Механика простая — перетащить, потереть, нажать. Красиво за счёт крупных хороших картинок и живого отклика на каждое действие. Ислам — лёгкими штрихами, как часть жизни. Ориентир — простые детские игры вроде Sago Mini, Toca Boca, Bimi Boo.</p>

<div class="box"><b class="t">Общие правила</b><ul>
<li><b>Крупно, ярко, мало предметов на экране.</b> Всё понятно без слов: учимся играя, как в Speech Blubs.</li>
<li><b>Каждое действие сразу отвечает:</b> звук, подскок, пена, брызги, искры.</li>
<li><b>Люди не анимируются.</b> Их либо нет, либо они стоят неподвижно. Двигаются только предметы, животные целиком и эффекты.</li>
<li><b>Механик мало, уровней много.</b> Один движок на все игры, поэтому можно вложиться в качество.</li>
<li><b>Ислам — одна-две детали на уровень:</b> большая кнопка «Бисмиллях» в начале (нажал, и голос произносит), «Альхамдулиллях» в конце, финики, кумган, мечеть, азан.</li>
<li><b>Голос и музыка — ИИ.</b> Азан, Коран и дуа — только живые записи.</li>
</ul>
<div class="mech">${Object.keys(MECH).map(chip).join('')}</div>
</div>

<h2 class="pb">Список игр</h2>
<table class="list">${games.map(g => `<tr><td class="n">${g.n}</td><td class="g">${esc(g.name)}</td><td>${esc(g.does)}</td></tr>`).join('')}</table>

<div class="box warm" style="margin-top:5mm"><b class="t">Рамадан</b><br>Не отдельные игры, а уровни внутри готовых: в «Готовим» — стол для ифтара с финиками и водой, в «Строим мечеть» — фонарики Рамадана. Рамадан 2027 начинается около 8 февраля.</div>

<div style="height:4mm"></div>
${games.map(card).join('')}

<div class="box warm" style="break-inside:avoid">
<b class="t">Почему в играх нет сур</b><br>
Наглядно показать суру ребёнку 3–5 лет не получится: аль-Ихлас — об Аллахе, а Его не изображают, а смысл других сур без проверки имамом мы не пересказываем. Поэтому:
<ul>
<li>в разделе для родителей кнопка <b>«Послушать суры»</b>: живой чтец, родители включают её ребёнку сами;</li>
<li>позже, для 6–8 лет и после проверки имамом, — сура-история в картинках, например аль-Филь со слонами и птицами.</li>
</ul></div>

<div class="box" style="break-inside:avoid">
<b class="t">Не делаем</b>
<ul>
<li>Анимацию людей в Unity: чих, ходьба, жесты выглядят криво.</li>
<li>Сценки с семьёй как режим игры.</li>
<li>Шаг «повтори слово» и словарь ради словаря: цифры, цвета, части тела.</li>
<li>Намаз, омовение по шагам и темы, которые нельзя давать без проверки имамом.</li>
</ul></div>

<div class="box" style="break-inside:avoid">
<b class="t">Следующий шаг</b><br>
Довести «Готовим» (баурсаки уже есть) до уровня образца: крупные спрайты, отклик на каждое действие, звук, «Бисмиллях» и угощение в конце. Остальные игры делаем по ней на том же движке.
</div>
</body></html>`;

fs.writeFileSync(path.join(__dirname, 'games2.html'), html);
console.log('games:', games.length);
