// Adds the Kazakh speech / language app screens (K*) to games.js. Run once: node add_kz.js
const fs = require('fs'), path = require('path');
const f = path.join(__dirname, 'games.js');
let s = fs.readFileSync(f, 'utf8');
if (s.includes("'K1_1_pick'")) { console.log('already there'); process.exit(0); }
s = s.replace("mom: [V('momp_1'), 1, .455, .37],", "kzG: [P('kz_girl'), 1, .5, .45], kzB: [P('kz_boy'), 1, .52, .42], mom: [V('momp_1'), 1, .455, .37],");
const block = fs.readFileSync(path.join(__dirname, 'kz_screens.txt'), 'utf8');
s = s.replace("\nconst css = `", '\n' + block + "\nconst css = `");
const css = fs.readFileSync(path.join(__dirname, 'kz_css.txt'), 'utf8');
s = s.replace('.say.br:after{right:46px;bottom:-12px}', '.say.br:after{right:46px;bottom:-12px}\n' + css.trim());
fs.writeFileSync(f, s);
console.log('ok');
