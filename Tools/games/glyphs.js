// White icon glyphs for the kids' buttons (tinted in Unity like the Shapes icons): no words
// on child screens (plan §2.14).   node glyphs.js
const sharp = require('../art/node_modules/sharp');
const path = require('path');
const OUT = path.join(__dirname, '../../Assets/UI/Lessons/Art');
const S = 256;
const glyphs = {
  // light bulb: the hint
  bulb: `<circle cx="128" cy="104" r="70"/><rect x="92" y="160" width="72" height="34" rx="8"/>
         <rect x="98" y="200" width="60" height="18" rx="8"/><rect x="110" y="222" width="36" height="16" rx="8"/>`,
  // eye: show the answer
  eye: `<path fill-rule="evenodd" d="M16 128 C60 50 196 50 240 128 C196 206 60 206 16 128 Z
         M128 84 a44 44 0 1 0 0.1 0 Z"/><circle cx="128" cy="128" r="22"/>`,
  // circular arrow: once more
  retry: `<path d="M128 62 A78 78 0 1 0 206 140" fill="none" stroke="#fff" stroke-width="32" stroke-linecap="round"/>
          <polygon points="122,20 176,62 122,104"/>`,
};
(async () => {
  for (const [name, body] of Object.entries(glyphs)) {
    const svg = `<svg xmlns="http://www.w3.org/2000/svg" width="${S}" height="${S}" viewBox="0 0 ${S} ${S}"><g fill="#fff">${body}</g></svg>`;
    const out = path.join(OUT, `glyph_${name}.png`);
    await sharp(Buffer.from(svg)).png().toFile(out);
    console.log(out);
  }
})();
