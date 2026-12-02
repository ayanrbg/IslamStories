// Adds the four step-by-step Kazakh speech games (S*) to games.js. Run once: node add_kz2.js
const fs = require('fs'), path = require('path');
const f = path.join(__dirname, 'games.js');
let s = fs.readFileSync(f, 'utf8');
if (s.includes("'S1_5_color'")) { console.log('already there'); process.exit(0); }
s = s.replace("\nconst css = `", '\n' + fs.readFileSync(path.join(__dirname, 'kz2_screens.txt'), 'utf8') + "\nconst css = `");
s = s.replace('.say.br:after{right:46px;bottom:-12px}', '.say.br:after{right:46px;bottom:-12px}\n.kl{font-family:TT;font-weight:800;line-height:1;-webkit-text-stroke:calc(var(--d) * .55) #2B1F5C;paint-order:stroke fill;text-shadow:var(--d) var(--d) 0 #2B1F5C}');
fs.writeFileSync(f, s);
console.log('ok');
