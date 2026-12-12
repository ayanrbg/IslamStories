// Art for «Моем: руки перед едой» → Assets/Resources/Play/wash/art/.
// Old «Чистота» sprites + mud, foam, bubble drawn here. Final sprites (user, Google Flow) go to Design/Games/wash/art/
// under the same names and replace these (a file there wins).
const s=require(process.cwd()+'/Tools/art/node_modules/sharp');
const fs=require('fs');
const T='Assets/Resources/Games/tahara/art/', OUT='Assets/Resources/Play/wash/art/', FIN='Design/Games/wash/art/';
fs.mkdirSync(OUT,{recursive:true});
const svg=(w,h,b)=>Buffer.from(`<svg xmlns="http://www.w3.org/2000/svg" width="${w}" height="${h}">${b}</svg>`);
const rnd=(seed)=>{let a=seed;return()=>(a=(a*9301+49297)%233280)/233280};
const blob=(cx,cy,r,n,seed,jit=.28)=>{const q=rnd(seed),pts=[];for(let i=0;i<n;i++){const a=i/n*Math.PI*2,rr=r*(1-jit/2+q()*jit);pts.push([cx+Math.cos(a)*rr,cy+Math.sin(a)*rr*.8])}
 let d=`M ${(pts[0][0]+pts[n-1][0])/2} ${(pts[0][1]+pts[n-1][1])/2}`;for(let i=0;i<n;i++){const p=pts[i],nx=pts[(i+1)%n];d+=` Q ${p[0]} ${p[1]} ${(p[0]+nx[0])/2} ${(p[1]+nx[1])/2}`}return d+' Z'};
const mud=(seed)=>{const q=rnd(seed);let b=`<path d="${blob(110,90,70,9,seed)}" fill="#8a5a38" stroke="#6b4228" stroke-width="5"/>`;
 for(let i=0;i<4;i++)b+=`<circle cx="${70+q()*80}" cy="${60+q()*60}" r="${6+q()*10}" fill="#a2704a" opacity=".8"/>`;
 for(let i=0;i<3;i++){const a=q()*6.28;b+=`<circle cx="${110+Math.cos(a)*95}" cy="${90+Math.sin(a)*72}" r="${7+q()*6}" fill="#8a5a38" stroke="#6b4228" stroke-width="3"/>`}return svg(220,180,b)};
const foam=(seed,n)=>{const q=rnd(seed);let b='';const c=[];for(let i=0;i<n;i++)c.push([150+(q()-.5)*170,115+(q()-.5)*90,26+q()*30]);
 c.sort((a,b)=>a[1]-b[1]);for(const [x,y,r] of c)b+=`<circle cx="${x}" cy="${y}" r="${r}" fill="#ffffff" stroke="#9fd4ec" stroke-width="5"/><circle cx="${x-r*.35}" cy="${y-r*.35}" r="${r*.18}" fill="#e3f5ff"/>`;return svg(300,230,b)};
const bubble=svg(220,220,`<circle cx="110" cy="110" r="96" fill="#dff4ff" fill-opacity=".45" stroke="#6fc0e6" stroke-width="9"/><path d="M 52 92 A 62 62 0 0 1 96 48" stroke="#fff" stroke-width="14" fill="none" stroke-linecap="round"/><circle cx="150" cy="156" r="9" fill="#fff" opacity=".9"/>`);
// The Flow (Nano Banana 3) set, chosen variants → Design/Games/wash/art/<name> (trimmed: the contact point is the bottom).
const FLOW=FIN+'flow_v1/';
const PICK={'hand_r.png':'palm_right_1','hand_l.png':'palm_left_1','basin.png':'basin_1','kumgan.png':'kumgan_1','soap.png':'soap_1',
 'towel.png':'towel_1','foam1.png':'foam_1','foam2.png':'foam_2','bubble.png':'bubble_1'};
// The dirt on the palms: Nano Banana 3 edits of the same pictures (flow_v2) → layers exactly over the hands (Tools/art/dirt_layer.js);
// the soap rubs them off where it goes (scrub + erase).
const DIRTY={'hand_r.png':'palm_right_dirty_1','hand_l.png':'palm_left_dirty_1'};
async function pickFlow(){
 for(const [name,src] of Object.entries(PICK))if(fs.existsSync(FLOW+src+'_cut.png'))await s(FLOW+src+'_cut.png').trim({threshold:1}).png().toFile(FIN+name);
 if(fs.existsSync(FLOW+'bathroom_wall_2k.png'))await s(FLOW+'bathroom_wall_2k.png').jpeg({quality:90}).toFile(FIN+'bath_wall.jpg');
 const drops='Design/Games/wash/art_fruits/flow_v1/drops_1_cut.png';if(fs.existsSync(drops))await s(drops).trim({threshold:1}).png().toFile(FIN+'drop.png');
 const {dirtLayer}=require(process.cwd()+'/Tools/art/dirt_layer.js');
 for(const [name,dirty] of Object.entries(DIRTY)){const src=FLOW+PICK[name],d=FIN+'flow_v2/'+dirty+'.png';
  if(fs.existsSync(d))await dirtLayer({clean:src+'.png',cut:src+'_cut.png',dirty:d,sprite:FIN+name,out:FIN+'dirt_'+name,threshold:45});}
}
(async()=>{
 await pickFlow();
 for(const n of ['dirt_hand_r.png','dirt_hand_l.png'])if(fs.existsSync(FIN+n))fs.copyFileSync(FIN+n,OUT+n);
 const put=async(name,make)=>{const fin=FIN+name;if(fs.existsSync(fin)){fs.copyFileSync(fin,OUT+name);return}await make(OUT+name)};
 await put('hand_r.png',o=>s(T+'hand.png').toFile(o));
 await put('hand_l.png',o=>s(T+'hand.png').flop().toFile(o));
 for(const n of ['basin','kumgan','soap','towel'])await put(n+'.png',o=>s(T+n+'.png').toFile(o));
 await put('drop.png',o=>s(T+'water.png').resize({height:160}).toFile(o));
 for(const [i,seed] of [[1,11],[2,23],[3,37]])await put(`mud${i}.png`,o=>s(mud(seed)).png().toFile(o));
 for(const [i,seed,n] of [[1,5,9],[2,9,8]])await put(`foam${i}.png`,o=>s(foam(seed,n)).png().toFile(o));
 await put('bubble.png',o=>s(bubble).png().toFile(o));
 // a plain tiled wall: the bathroom without the window, the sink and the floor
 await put('bath_wall.jpg',o=>s(T+'bathroom.jpg').extract({left:120,top:0,width:1180,height:990}).jpeg({quality:90}).toFile(o));
 console.log(fs.readdirSync(OUT).filter(f=>!f.endsWith('.meta')).join(' '));
})().catch(e=>{console.error(e);process.exit(1)});
