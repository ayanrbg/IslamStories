// Sample of the explicit video placeholder (plan §2.7.1). node placeholder.js -> video_placeholder.png
const fs = require('fs'), path = require('path'), { execFileSync } = require('child_process');
const ROOT = path.resolve(__dirname, '../../..');
const url = p => 'file:///' + encodeURI(path.resolve(ROOT, p).split(path.sep).join('/'));
const F = n => url(`Assets/Fonts/${n}.ttf`);
const cam = `<svg viewBox="0 0 24 24" width="58" height="58" fill="none" stroke="#2B1F5C" stroke-width="2" stroke-linejoin="round"><rect x="2.5" y="6" width="13.5" height="12" rx="3" fill="#fff"/><path d="M16 10.5l5.5-3.2v9.4L16 13.5z" fill="#fff"/></svg>`;
const html = `<!doctype html><meta charset="utf-8"><style>
${[['Medium', 500], ['Bold', 700], ['ExtraBold', 800]].map(([n, w]) => `@font-face{font-family:TT;font-weight:${w};src:url("${F('TTRoundsNeue-' + n + '-KZ')}")}`).join('')}
@font-face{font-family:Naskh;font-weight:700;src:url("${F('NotoNaskhArabic-Bold')}")}
*{box-sizing:border-box;margin:0}body{width:1266px;height:585px;overflow:hidden;position:relative;font:500 22px/1.25 TT;color:#2B1F5C}
.bg{position:absolute;inset:0;background:url("${url('Design/StyleGuide/ref/sc_steppe.png')}") center 25%/cover}
.round{position:absolute;border-radius:50%;background:#fff;display:flex;align-items:center;justify-content:center;box-shadow:0 5px 14px rgba(43,31,92,.2)}
.pill{position:absolute;display:flex;gap:8px;background:rgba(255,255,255,.92);border-radius:30px;padding:6px;box-shadow:0 5px 14px rgba(43,31,92,.14)}.pill span{height:40px;padding:0 16px;border-radius:22px;font-weight:700;font-size:19px;color:#8A7EAE;display:flex;align-items:center}.pill .on{background:#D94A73;color:#fff}.pill .done{background:#1F9D7A;color:#fff}
.vid{position:absolute;left:836px;top:96px;width:400px;height:300px;border-radius:34px;overflow:hidden;
 background:repeating-linear-gradient(-45deg,#F2B84B 0 26px,#FFF6E0 26px 52px);box-shadow:0 0 0 8px #fff,0 16px 34px rgba(43,31,92,.3)}
.vin{position:absolute;inset:24px;border-radius:24px;background:rgba(255,255,255,.93);display:flex;flex-direction:column;align-items:center;justify-content:center;gap:10px;text-align:center;padding:0 24px}
.tag{background:#2B1F5C;color:#fff;font-weight:800;font-size:26px;letter-spacing:3px;border-radius:14px;padding:6px 18px}
.id{font-weight:800;font-size:26px}.meta{font-size:18px;color:#5A4A7C}.note{font-size:15px;color:#8A7EAE}
.word{position:absolute;left:836px;top:424px;width:400px;height:118px;background:#fff;border-radius:30px;box-shadow:0 10px 26px rgba(43,31,92,.22);display:flex;align-items:center;justify-content:center;gap:28px}
.ar{font:700 62px/1 Naskh;color:#5A3FB0;direction:rtl}.tr b{display:block;font-weight:800;font-size:32px}.tr i{font-size:21px;color:#7A6A8C}
</style><body><div class="bg"></div>
<div class="round" style="left:22px;top:18px;width:58px;height:58px"><svg viewBox="0 0 24 24" width="26" height="26" fill="none" stroke="#4A3A86" stroke-width="2.6" stroke-linecap="round"><path d="M6 6 18 18M18 6 6 18"/></svg></div>
<div class="pill" style="left:420px;top:18px"><span class="done">✓ Выбор</span><span class="on">Слушай</span><span>Повтори</span><span>Найди</span></div>
<div class="vid"><div class="vin">${cam}<div class="tag">ВИДЕО</div><div class="id">V-1.1 · «Бақара»</div><div class="meta">ребёнок говорит слово<br>арабский · 3 с</div><div class="note">одно на все языки · заглушка</div></div></div>
<div class="word"><span class="ar">بَقَرَة</span><span class="tr"><b>Бақара</b><i>корова</i></span></div>
</body>`;
const h = path.join(__dirname, 'placeholder.html'); fs.writeFileSync(h, html);
execFileSync('C:/Program Files/Google/Chrome/Application/chrome.exe', ['--headless=new', '--disable-gpu', '--hide-scrollbars', '--allow-file-access-from-files', '--force-device-scale-factor=2',
  '--window-size=1266,585', '--virtual-time-budget=3000', '--screenshot=' + path.join(__dirname, 'video_placeholder.png'), 'file:///' + encodeURI(h.split(path.sep).join('/'))], { stdio: 'ignore' });
console.log('video_placeholder.png');
