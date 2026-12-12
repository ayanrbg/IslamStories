// Art for «Моем: барашек» → Assets/Resources/Play/lamb/art/.
// The chosen Flow (Nano Banana 3) variants in Design/Games/wash/art_lamb/flow_v1/ → Design/Games/wash/art_lamb/<name>.png
// (a hand-made file there wins: delete it from PICK) → the game's folder. Drops come from Play/fruits/art, the steppe is the approved background.
//   node Tools/games/lamb_art.js
const s=require(process.cwd()+'/Tools/art/node_modules/sharp');
const fs=require('fs');
const FIN='Design/Games/wash/art_lamb/', FLOW=FIN+'flow_v1/', OUT='Assets/Resources/Play/lamb/art/';
const PICK={lamb:'lamb_2',mud:'mud_1',foam:'foam_1',brush:'brush_1',bucket:'bucket_1',towel:'towel_1',hay:'hay_bundle_1',puddle:'puddle_1'};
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
 fs.copyFileSync(OUT+'lamb.png',OUT+'st_lamb.png');
 await s('Design/StyleGuide/approved/bg_steppe.jpg').jpeg({quality:90}).toFile(OUT+'steppe.jpg');
 for(const f of fs.readdirSync(OUT).filter(f=>/\.(png|jpg)$/.test(f))){const m=await s(OUT+f).metadata();console.log(f,m.width,m.height,(m.width/m.height).toFixed(3));}
})().catch(e=>{console.error(e);process.exit(1)});
