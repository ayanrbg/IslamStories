// Grey stand-in sticker for a game item whose art is not drawn yet (game.json: "art": false).
// Shows the Arabic word and the English id, so it is never mistaken for real art.
//
//   node placeholder.js <out.png> <arabic> <label>
const sharp = require('../art/node_modules/sharp');

const [out, ar, label] = process.argv.slice(2);
const W = 900, H = 760;
const svg = `<svg xmlns="http://www.w3.org/2000/svg" width="${W}" height="${H}">
  <rect x="30" y="30" width="${W - 60}" height="${H - 60}" rx="150" fill="#d9d6e3"
        stroke="#5b5670" stroke-width="16" stroke-dasharray="44 30"/>
  <text x="${W / 2}" y="370" font-family="Segoe UI, Arial" font-size="230" fill="#2b2547"
        text-anchor="middle" direction="rtl">${ar}</text>
  <text x="${W / 2}" y="560" font-family="Segoe UI, Arial" font-weight="bold" font-size="90" fill="#5b5670"
        text-anchor="middle">${label}</text>
  <text x="${W / 2}" y="650" font-family="Segoe UI, Arial" font-size="56" fill="#7a7590"
        text-anchor="middle">рисунок позже</text>
</svg>`;
sharp(Buffer.from(svg)).png().toFile(out).then(i => console.log(out, i.width + 'x' + i.height));
