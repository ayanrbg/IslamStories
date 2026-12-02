// derived art: cow line-art (trace), cow grey (coloring), towel without the tap
const sharp = require('C:/Users/1/AppData/Roaming/npm/node_modules/sharp');
(async () => {
  const { data, info } = await sharp('cut/cow_01.png').ensureAlpha().raw().toBuffer({ resolveWithObject: true });
  const line = Buffer.alloc(data.length), grey = Buffer.alloc(data.length);
  for (let i = 0; i < data.length; i += 4) {
    const r = data[i], g = data[i + 1], b = data[i + 2], a = data[i + 3], L = .3 * r + .59 * g + .11 * b;
    const dark = L < 95 && a > 120;
    line[i] = line[i + 1] = line[i + 2] = 40; line[i + 3] = dark ? 255 : 0;
    // uncoloured page: white inside, dark lines kept
    const v = dark ? 45 : 250; grey[i] = grey[i + 1] = grey[i + 2] = v; grey[i + 3] = (L > 200 && b > r) ? 0 : a; // drop the bluish shadow
  }
  await sharp(line, { raw: info }).png().toFile('cut/cow_line.png');
  await sharp(grey, { raw: info }).png().toFile('cut/cow_grey.png');
  const m = await sharp('cut/wash_items_04.png').metadata();
  await sharp('cut/wash_items_04.png').extract({ left: 0, top: 0, width: Math.round(m.width * .72), height: m.height }).toFile('cut/towel.png');
  console.log('ok');
})();
