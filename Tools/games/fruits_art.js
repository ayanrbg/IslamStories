// Art for «Моем: фрукты» → Assets/Resources/Play/fruits/art/.
// The chosen Flow (Nano Banana 3) variants in Design/Games/wash/art_fruits/flow_v1/ → Design/Games/wash/art_fruits/<name>.png
// (a hand-made file there wins: delete it from PICK) → the game's folder. Tap, basin, water come from Play/dishes/art.
//   node Tools/games/fruits_art.js
const s=require(process.cwd()+'/Tools/art/node_modules/sharp');
const fs=require('fs');
const FIN='Design/Games/wash/art_fruits/', FLOW=FIN+'flow_v1/', OUT='Assets/Resources/Play/fruits/art/';
const PICK={apple:'apple_red_1',pear:'pear_2',pomegranate:'pomegranate_1',grapes:'grapes_1',colander:'colander_1',basket:'basket_1',dust1:'dust_1',dust2:'dust_2',drops:'drops_1',fruit_plate:'fruit_plate_2'};
const DIRTY={apple:'apple_dirty_1',pear:'pear_dirty_2',pomegranate:'pomegranate_dirty_1',grapes:'grapes_dirty_1'};
module.exports={PICK};
if(require.main===module)(async()=>{
 fs.mkdirSync(OUT,{recursive:true});
 for(const [name,src] of Object.entries(PICK)){
  const from=FLOW+src+'_cut.png';
  if(!fs.existsSync(from)){console.log('missing',from);continue;}
  // trimmed to the drawing: the contact point is the picture's bottom
  await s(from).trim({threshold:1}).png().toFile(FIN+name+'.png');
  fs.copyFileSync(FIN+name+'.png',OUT+name+'.png');
 }
 // the sticker: the pomegranate
 fs.copyFileSync(OUT+'pomegranate.png',OUT+'st_pomegranate.png');
 // v2: the dirt as layers exactly over the clean fruit (Tools/art/dirt_layer.js) from Nano Banana 3 edits of the same
 // pictures (flow_v3, «only make the fruit clearly dirty»); the water washes them away (faucet items fade).
 const {dirtLayer}=require(process.cwd()+'/Tools/art/dirt_layer.js');
 for(const [name,dirty] of Object.entries(DIRTY)){
  const clean=FLOW+PICK[name];
  await dirtLayer({clean:clean+'.png',cut:clean+'_cut.png',dirty:FIN+'flow_v3/'+dirty+'.png',sprite:FIN+name+'.png',out:FIN+'dirt_'+name+'.png',threshold:40});
  fs.copyFileSync(FIN+'dirt_'+name+'.png',OUT+'dirt_'+name+'.png');
 }
 console.log(fs.readdirSync(OUT).filter(f=>f.endsWith('.png')).join(' '));
})().catch(e=>{console.error(e);process.exit(1)});
