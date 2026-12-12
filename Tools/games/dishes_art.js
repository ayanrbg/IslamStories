// Stand-in art for «Моем: посуда после баурсаков» → Assets/Resources/Play/dishes/art/.
// Cook sprites (plates, bowl) + a tap, water, sponge, rag, leftovers drawn here as stand-ins.
// Final sprites go to Design/Games/wash/art_dishes/ under the same names and replace these (a file there wins);
// pickFlow() fills that folder from the chosen Flow (Nano Banana 3) results in art_dishes/flow_v1/.
const s=require(process.cwd()+'/Tools/art/node_modules/sharp');
const fs=require('fs');
const C='Assets/Resources/Play/cook/art/', T='Assets/Resources/Games/tahara/art/', OUT='Assets/Resources/Play/dishes/art/', FIN='Design/Games/wash/art_dishes/';
fs.mkdirSync(OUT,{recursive:true});
const svg=(w,h,b)=>Buffer.from(`<svg xmlns="http://www.w3.org/2000/svg" width="${w}" height="${h}">${b}</svg>`);
const rnd=(seed)=>{let a=seed;return()=>(a=(a*9301+49297)%233280)/233280};
const INK='#3a2a22';
// a wall tap: flange, pipe, spout down, a lever on top (closed: flat; open: raised)
const tap=(open)=>{const pipe='M 60 120 L 300 120 Q 340 120 340 160 L 340 250';
 return svg(400,300,`<circle cx="60" cy="120" r="46" fill="#c9d3da" stroke="${INK}" stroke-width="8"/>`+
 `<path d="${pipe}" fill="none" stroke="${INK}" stroke-width="50" stroke-linecap="round" stroke-linejoin="round"/>`+
 `<path d="${pipe}" fill="none" stroke="#dfe7ec" stroke-width="34" stroke-linecap="round" stroke-linejoin="round"/>`+
 `<path d="M 80 112 L 290 112" stroke="#fff" stroke-width="7" stroke-linecap="round" opacity=".9"/>`+
 `<rect x="318" y="248" width="44" height="26" rx="8" fill="#b7c3cb" stroke="${INK}" stroke-width="7"/>`+
 `<rect x="170" y="70" width="34" height="40" rx="8" fill="#c9d3da" stroke="${INK}" stroke-width="7"/>`+
 `<g transform="rotate(${open?-32:0} 187 66)"><rect x="110" y="46" width="154" height="36" rx="18" fill="#e2574c" stroke="${INK}" stroke-width="8"/><rect x="124" y="54" width="70" height="9" rx="4" fill="#ff9a8f"/></g>`)};
// running water: a light column with lines, transparent edges
const water=svg(80,300,`<defs><linearGradient id="g" x1="0" x2="1"><stop offset="0" stop-color="#7cc8ff" stop-opacity=".55"/><stop offset=".5" stop-color="#bfe6ff" stop-opacity=".9"/><stop offset="1" stop-color="#7cc8ff" stop-opacity=".55"/></linearGradient></defs>`+
 `<path d="M 22 0 L 58 0 L 62 300 L 18 300 Z" fill="url(#g)"/><path d="M 34 10 L 33 290" stroke="#fff" stroke-width="5" stroke-linecap="round" stroke-dasharray="40 30" opacity=".9"/><path d="M 48 40 L 49 280" stroke="#fff" stroke-width="3" stroke-linecap="round" stroke-dasharray="26 40" opacity=".8"/>`);
const sponge=svg(260,170,`<rect x="12" y="34" width="236" height="122" rx="32" fill="#ffd94a" stroke="${INK}" stroke-width="9"/><path d="M 12 74 L 12 66 Q 12 34 44 34 L 216 34 Q 248 34 248 66 L 248 74 Z" fill="#58b85a" stroke="${INK}" stroke-width="8"/>`+
 [[70,110,9],[120,128,7],[170,104,10],[205,132,6],[95,138,5]].map(([x,y,r])=>`<circle cx="${x}" cy="${y}" r="${r}" fill="#e3b52c"/>`).join(''));
const blob=(cx,cy,r,n,seed,jit=.3,sq=.6)=>{const q=rnd(seed),pts=[];for(let i=0;i<n;i++){const a=i/n*Math.PI*2,rr=r*(1-jit/2+q()*jit);pts.push([cx+Math.cos(a)*rr,cy+Math.sin(a)*rr*sq])}
 let d=`M ${(pts[0][0]+pts[n-1][0])/2} ${(pts[0][1]+pts[n-1][1])/2}`;for(let i=0;i<n;i++){const p=pts[i],nx=pts[(i+1)%n];d+=` Q ${p[0]} ${p[1]} ${(p[0]+nx[0])/2} ${(p[1]+nx[1])/2}`}return d+' Z'};
// leftovers on a plate: an oily smear with sugar crumbs; crumbs alone; burnt crust on the kazan (brown: shows on dark iron)
const smear=(seed)=>{const q=rnd(seed);let b=`<path d="${blob(130,60,110,9,seed)}" fill="#d99a48" stroke="#a86a2a" stroke-width="5" opacity=".95"/>`;
 for(let i=0;i<6;i++)b+=`<circle cx="${50+q()*160}" cy="${35+q()*50}" r="${6+q()*7}" fill="${i%2?'#fff6dc':'#b97a34'}" stroke="#8a5a28" stroke-width="2.5"/>`;return svg(260,120,b)};
const crumbs=(seed)=>{const q=rnd(seed);let b='';for(let i=0;i<11;i++){const x=30+q()*200,y=25+q()*60,r=8+q()*10;b+=`<circle cx="${x}" cy="${y}" r="${r}" fill="${i%3?'#d79a4a':'#fff6dc'}" stroke="#9a6430" stroke-width="3"/>`}return svg(260,110,b)};
const soot=(seed)=>{const q=rnd(seed);let b=`<path d="${blob(110,80,85,9,seed,.35,.75)}" fill="#8a5a30" stroke="#4a2e18" stroke-width="6"/>`;for(let i=0;i<4;i++){const a=q()*6.28;b+=`<circle cx="${110+Math.cos(a)*95}" cy="${80+Math.sin(a)*65}" r="${8+q()*8}" fill="#8a5a30" stroke="#4a2e18" stroke-width="4"/>`}return svg(220,160,b)};
// the sticker: a smiling drop
const drop=svg(360,420,`<path d="M 180 20 C 250 130 320 210 320 280 A 140 140 0 0 1 40 280 C 40 210 110 130 180 20 Z" fill="#6fc3ea" stroke="#2a78a8" stroke-width="12"/><path d="M 100 270 Q 100 210 140 160" stroke="#fff" stroke-width="18" fill="none" stroke-linecap="round" opacity=".85"/>`+
 `<circle cx="140" cy="300" r="14" fill="${INK}"/><circle cx="220" cy="300" r="14" fill="${INK}"/><path d="M 150 340 Q 180 366 210 340" stroke="${INK}" stroke-width="10" fill="none" stroke-linecap="round"/><circle cx="118" cy="330" r="14" fill="#ff9ab0" opacity=".7"/><circle cx="242" cy="330" r="14" fill="#ff9ab0" opacity=".7"/>`);
// The chosen Flow variants → final names. The tap's two looks share one canvas (only the lever moves).
const FLOW=FIN+'flow_v1/';
const PICK={'sponge.png':'sponge_1_cut.png','kazan_empty.png':'kazan_empty_1_cut.png','smear1.png':'smear_1_cut.png','smear2.png':'smear_2_cut.png',
 'crumbs1.png':'crumbs_1_cut.png','crumbs2.png':'crumbs_2_cut.png','soot1.png':'soot_1_cut.png','soot2.png':'soot_2_cut.png','st_drop.png':'st_drop_1_cut.png'};
async function pickFlow(){
 fs.mkdirSync(FIN,{recursive:true});
 for(const [name,src] of Object.entries(PICK))if(fs.existsSync(FLOW+src))fs.copyFileSync(FLOW+src,FIN+name);
 if(fs.existsSync(FLOW+'soot_1_cut.png'))await s(FLOW+'soot_1_cut.png').flop().toFile(FIN+'soot3.png');
 // The kazan's right handle keeps a speck of the white sheet inside its loop: clear near-white there.
 {const {data,info}=await s(FIN+'kazan_empty.png').ensureAlpha().raw().toBuffer({resolveWithObject:true});
  for(let y=0;y<info.height*.45;y++)for(let x=Math.floor(info.width*.85);x<info.width;x++){const i=(y*info.width+x)*4;if(data[i]>225&&data[i+1]>225&&data[i+2]>225)data[i+3]=0;}
  await s(data,{raw:info}).png().toFile(FIN+'kazan_empty.tmp.png');fs.renameSync(FIN+'kazan_empty.tmp.png',FIN+'kazan_empty.png');}
 const basin='Design/Games/wash/art/flow_v1/basin_1_cut.png';if(fs.existsSync(basin))fs.copyFileSync(basin,FIN+'basin.png');
 // v2 (user, 2026-12-12: the old cook bowl stood out of the style; a sink instead of the basin): a sink unit, a piala and
 // the plate of the fruit level — one blue-ornament set. Trimmed: the contact point is the picture's bottom.
 for(const [src,name] of [[FIN+'flow_v2/sink_cabinet_1_cut.png','sink.png'],[FIN+'flow_v2/piala_1_cut.png','piala.png'],['Design/Games/wash/art_fruits/flow_v1/fruit_plate_2_cut.png','plate.png']])
  if(fs.existsSync(src))await s(src).trim({threshold:1}).png().toFile(FIN+name);
 const a=JSON.parse(fs.readFileSync(FLOW+'tap_1_cut.json','utf8')).rect,b=JSON.parse(fs.readFileSync(FLOW+'tap_open_1_cut.json','utf8')).rect;
 const x0=Math.min(a[0],b[0]),y0=Math.min(a[1],b[1]),x1=Math.max(a[0]+a[2],b[0]+b[2]),y1=Math.max(a[1]+a[3],b[1]+b[3]);
 for(const [r,src,out] of [[a,'tap_1_cut.png','tap.png'],[b,'tap_open_1_cut.png','tap_open.png']])
  await s({create:{width:x1-x0,height:y1-y0,channels:4,background:{r:0,g:0,b:0,alpha:0}}}).composite([{input:FLOW+src,left:r[0]-x0,top:r[1]-y0}]).png().toFile(FIN+out);
 // v3: the dirt as layers exactly over the clean dishes (Tools/art/dirt_layer.js) from Nano Banana 3 edits of the same
 // pictures (flow_v3): the sponge and the rag rub them off where they go (scrub + erase).
 const {dirtLayer}=require(process.cwd()+'/Tools/art/dirt_layer.js');
 const PL='Design/Games/wash/art_fruits/flow_v1/fruit_plate_2', V3=FIN+'flow_v3/';
 for(const [clean,dirty,sprite,out] of [[PL,'plate_dirty_1','plate.png','dirt_plate1.png'],[PL,'plate_dirty_2','plate.png','dirt_plate2.png'],
   [FIN+'flow_v2/piala_1','piala_dirty_2','piala.png','dirt_piala.png'],[FLOW+'kazan_empty_1','kazan_dirty_2','kazan_empty.png','dirt_kazan.png']])
  if(fs.existsSync(V3+dirty+'.png'))await dirtLayer({clean:clean+'.png',cut:clean+'_cut.png',dirty:V3+dirty+'.png',sprite:FIN+sprite,out:FIN+out});
}
(async()=>{
 await pickFlow();
 for(const f of fs.readdirSync(OUT))if(/^rack.png/.test(f))fs.unlinkSync(OUT+f);
 const put=async(name,make)=>{const fin=FIN+name;if(fs.existsSync(fin)){fs.copyFileSync(fin,OUT+name);return}await make(OUT+name)};
 await put('tap.png',o=>s(tap(false)).png().toFile(o));
 await put('tap_open.png',o=>s(tap(true)).png().toFile(o));
 await put('water.png',o=>s(water).png().toFile(o));
 await put('sponge.png',o=>s(sponge).png().toFile(o));
 for(const [i,seed] of [[1,7],[2,19]])await put(`smear${i}.png`,o=>s(smear(seed)).png().toFile(o));
 for(const [i,seed] of [[1,5],[2,29]])await put(`crumbs${i}.png`,o=>s(crumbs(seed)).png().toFile(o));
 for(const [i,seed] of [[1,13],[2,31],[3,43]])await put(`soot${i}.png`,o=>s(soot(seed)).png().toFile(o));
 await put('st_drop.png',o=>s(drop).png().toFile(o));
 await put('basin.png',o=>s(T+'basin.png').toFile(o));
 for(const n of ['sink.png','piala.png','plate.png','dirt_plate1.png','dirt_plate2.png','dirt_piala.png','dirt_kazan.png'])if(fs.existsSync(FIN+n))fs.copyFileSync(FIN+n,OUT+n);
 await put('rag.png',o=>s(T+'towel.png').toFile(o));
 // the kazan, emptied: the oil (warm yellow) becomes the dark iron inside
 await put('kazan_empty.png',async o=>{const {data,info}=await s(C+'kazan.png').ensureAlpha().raw().toBuffer({resolveWithObject:true});
  for(let i=0;i<data.length;i+=4){const r=data[i],g=data[i+1],b=data[i+2];const top=(i/4/info.width)<info.height*.4;if(top&&r>140&&g>100&&g>=b+15&&r-b>35){const l=(r+g)/2;const v=Math.round(40+(l-150)*0.25);data[i]=v;data[i+1]=v;data[i+2]=v+4;}}
  await s(data,{raw:info}).png().toFile(o)});
 console.log(fs.readdirSync(OUT).filter(f=>!f.endsWith('.meta')).join(' '));
})().catch(e=>{console.error(e);process.exit(1)});
