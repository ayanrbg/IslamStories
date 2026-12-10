// Stand-in backgrounds for the simple games' lab (plan §2.16) from the existing kitchen picture, until the
// real backgrounds are drawn (stage 2): the wall (window, shelf) for the wide shot, the same wall softly
// blurred and quieter for close-ups (depth of field: the background is there but does not compete with the
// thing in the child's hands), and the table cut out of it.
//   node Tools/games/playbg.js
const path = require('path');
const sharp = require(path.join(__dirname, '../art/node_modules/sharp'));
const SRC = path.join(__dirname, '../../Assets/Resources/Games/dastarkhan/art/kitchen.jpg');
const OUT = path.join(__dirname, '../../Assets/Resources/Play/art');

(async () => {
  // The wall down to the counter top (y 0…760 of 1152).
  const wall = sharp(SRC).extract({ left: 0, top: 0, width: 2048, height: 760 });
  await wall.clone().jpeg({ quality: 92 }).toFile(path.join(OUT, 'kitchen_wall.jpg'));
  await sharp(SRC).extract({ left: 0, top: 0, width: 2048, height: 760 })
    .blur(9).modulate({ brightness: 1.04, saturation: 0.82 }).jpeg({ quality: 90 })
    .toFile(path.join(OUT, 'kitchen_wall_soft.jpg'));
  // The table (top and front), inside its rounded ends.
  await sharp(SRC).extract({ left: 120, top: 845, width: 1860, height: 307 }).jpeg({ quality: 92 })
    .toFile(path.join(OUT, 'kitchen_table.jpg'));
  console.log('wrote kitchen_wall, kitchen_wall_soft, kitchen_table');
})();
