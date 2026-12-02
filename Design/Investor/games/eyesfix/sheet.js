// build 2x2 head sheets (1024x1024) + crop info, or paste edited sheets back: node sheet.js build | node sheet.js paste
const sharp = require('C:/Users/1/AppData/Roaming/npm/node_modules/sharp'), fs = require('fs');
const A = 'E:/UnityProjects/Fairy Tales/IslamStories/Assets/UI/Lessons/Art/';
const SH = { s1: ['char_girl', 'char_friend', 'char_mom', 'face_09'], s2: ['char_boy', 'char_dad', 'char_grandma', 'char_grandpa'], s3: ['char_friend', 'face_09', 'char_boy', 'char_grandpa'] };
const C = 512;
(async () => {
  const mode = process.argv[2];
  for (const [sn, list] of Object.entries(SH)) {
    const comps = [], info = [];
    for (let i = 0; i < 4; i++) {
      const n = list[i], m = await sharp(A + n + '.png').metadata(), full = n === 'face_09';
      const s = Math.round(m.width * (full ? 1 : .78)), x = Math.round((m.width - s) / 2), y = full ? 0 : Math.round(m.height * .02), h = Math.min(s, m.height - y);
      info.push({ n, x, y, s, h });
      if (mode === 'build') comps.push({ input: await sharp(A + n + '.png').extract({ left: x, top: y, width: s, height: h }).flatten({ background: '#fff' }).resize(C, Math.round(C * h / s)).extend({ bottom: C - Math.round(C * h / s), background: '#fff' }).toBuffer(), left: (i % 2) * C, top: Math.floor(i / 2) * C });
    }
    if (mode === 'build') { await sharp({ create: { width: 2 * C, height: 2 * C, channels: 3, background: '#fff' } }).composite(comps).png().toFile(sn + '.png'); console.log('built', sn); continue; }
    // paste: edited sheet -> per character, blend the eye band back with a soft elliptical mask
    const ed = await sharp(sn + '_edit.png').resize(2 * C, 2 * C).toBuffer();
    for (let i = 0; i < 4; i++) {
      const { n, x, y, s, h } = info[i], full = n === 'face_09';
      const cell = await sharp(ed).extract({ left: (i % 2) * C, top: Math.floor(i / 2) * C, width: C, height: Math.round(C * h / s) }).resize(s, h).ensureAlpha().raw().toBuffer({ resolveWithObject: true });
      const src = await sharp(A + n + '.png').ensureAlpha().raw().toBuffer({ resolveWithObject: true });
      const W = src.info.width, cy = full ? .56 : .47, rx = .40, ry = full ? .26 : .24;
      for (let yy = 0; yy < h; yy++) for (let xx = 0; xx < s; xx++) {
        const dx = (xx / s - .5) / rx, dy = (yy / h - cy) / ry, d = Math.sqrt(dx * dx + dy * dy), k = d < .75 ? 1 : d > 1 ? 0 : (1 - d) / .25;
        if (!k) continue;
        const si = ((y + yy) * W + x + xx) * 4, ci = (yy * s + xx) * 4;
        if (src.data[si + 3] < 200) continue; // keep transparency of the cut-out
        for (let c = 0; c < 3; c++) src.data[si + c] = Math.round(src.data[si + c] * (1 - k) + cell.data[ci + c] * k);
      }
      fs.mkdirSync('out', { recursive: true });
      await sharp(src.data, { raw: src.info }).png().toFile('out/' + n + '.png'); console.log('pasted', n);
    }
  }
})();
