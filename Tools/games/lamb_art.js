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
 await mudLayer();
 await s('Design/StyleGuide/approved/bg_steppe.jpg').jpeg({quality:90}).toFile(OUT+'steppe.jpg');
 for(const f of fs.readdirSync(OUT).filter(f=>/\.(png|jpg)$/.test(f))){const m=await s(OUT+f).metadata();console.log(f,m.width,m.height,(m.width/m.height).toFixed(3));}
})().catch(e=>{console.error(e);process.exit(1)});

// The mud as its own layer, exactly over the clean lamb: Nano Banana 3 edited the clean picture (flow_v2/lamb_dirty_2,
// «add mud, change nothing else»), so the two differ only where the mud is. Those pixels of the dirty picture, inside the
// clean lamb's outline, cropped like lamb.png → mud_layer.png. In the game the brush rubs this layer off (scrub + erase).
async function mudLayer(){
 const CLEAN=FLOW+PICK.lamb+'.png', CUT=FLOW+PICK.lamb+'_cut.png', DIRTY='Design/Games/wash/art_lamb/flow_v2/lamb_dirty_2.png';
 // the cut is a crop of the picture: rect = [x, y, w, h] in the picture (from cutout.js)
 const [rx,ry,rw,rh]=JSON.parse(fs.readFileSync(FLOW+PICK.lamb+'_cut.json','utf8')).rect;
 const W=rw,H=rh,n=W*H;
 const a=await s(CLEAN).removeAlpha().extract({left:rx,top:ry,width:W,height:H}).raw().toBuffer();
 const b=await s(DIRTY).resize(1024,1024).removeAlpha().extract({left:rx,top:ry,width:W,height:H}).raw().toBuffer();
 const cut=await s(CUT).ensureAlpha().extractChannel(3).raw().toBuffer();
 const one=async(buf,sigma)=>s(buf,{raw:{width:W,height:H,channels:1}}).blur(sigma).extractChannel(0).raw().toBuffer();
 const m=Buffer.alloc(n);
 for(let i=0;i<n;i++){const d=Math.abs(a[i*3]-b[i*3])+Math.abs(a[i*3+1]-b[i*3+1])+Math.abs(a[i*3+2]-b[i*3+2]);m[i]=d>55?255:0;}
 // the pencil-texture noise goes (blur + threshold), the mud keeps a soft edge
 const m1=await one(m,2.5);
 for(let i=0;i<n;i++)m1[i]=m1[i]>110?255:0;
 const m2=await one(m1,1.2);
 const rgba=Buffer.alloc(n*4);
 for(let i=0;i<n;i++){rgba[i*4]=b[i*3];rgba[i*4+1]=b[i*3+1];rgba[i*4+2]=b[i*3+2];rgba[i*4+3]=Math.round(m2[i]*cut[i]/255);}
 // the same crop as lamb.png (trimmed from the cut)
 const tr=await s(CUT).trim({threshold:1}).toBuffer({resolveWithObject:true});
 const left=-tr.info.trimOffsetLeft, top=-tr.info.trimOffsetTop;
 await s(rgba,{raw:{width:W,height:H,channels:4}}).extract({left,top,width:tr.info.width,height:tr.info.height}).png().toFile(FIN+'mud_layer.png');
 fs.copyFileSync(FIN+'mud_layer.png',OUT+'mud_layer.png');
}
