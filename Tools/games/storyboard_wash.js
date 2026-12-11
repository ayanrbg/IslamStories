// Storyboard «Моем: руки перед едой»: 8 frames from stand-ins (old «Чистота» art), gestures and the 1–3-word voice.
const s=require(process.cwd()+'/Tools/art/node_modules/sharp');
const T='Assets/Resources/Games/tahara/art/', A='Design/Games/cook/art_v2/';
const FW=780,FH=440;
const BG={wide:T+'bathroom.jpg', close:'close'};
const svg=(w,h,body)=>Buffer.from(`<svg xmlns="http://www.w3.org/2000/svg" width="${w}" height="${h}">${body}</svg>`);
const arrow=(d)=>`<path d="${d}" fill="none" stroke="#3a2a22" stroke-width="15" stroke-linecap="round" stroke-dasharray="1 26"/><path d="${d}" fill="none" stroke="#fff" stroke-width="8" stroke-linecap="round" stroke-dasharray="1 26"/>`;
const head=(x,y,a)=>{const r=a*Math.PI/180,p=(dx,dy)=>`${x+dx*Math.cos(r)-dy*Math.sin(r)},${y+dx*Math.sin(r)+dy*Math.cos(r)}`;return `<polygon points="${p(0,0)} ${p(-30,-17)} ${p(-30,17)}" fill="#fff" stroke="#3a2a22" stroke-width="5" stroke-linejoin="round"/>`};
const rnd=(seed)=>{let a=seed;return()=>(a=(a*9301+49297)%233280)/233280};
const mud=(x,y,k=1,seed=1)=>{const r=rnd(seed);let o='';for(let i=0;i<5;i++)o+=`<circle cx="${x+(r()-.5)*34*k}" cy="${y+(r()-.5)*24*k}" r="${(9+r()*9)*k}" fill="#8a5c3c" opacity=".88"/>`;return o};
const foam=(x,y,k=1,seed=2)=>{const r=rnd(seed);let o='';for(let i=0;i<9;i++)o+=`<circle cx="${x+(r()-.5)*60*k}" cy="${y+(r()-.5)*40*k}" r="${(10+r()*12)*k}" fill="#fff" stroke="#bfe3f3" stroke-width="2.5"/>`;return o};
const bub=(x,y,r)=>`<circle cx="${x}" cy="${y}" r="${r}" fill="#e9f8ff" fill-opacity=".55" stroke="#7cc7e8" stroke-width="4"/><circle cx="${x-r*.35}" cy="${y-r*.35}" r="${r*.2}" fill="#fff"/>`;
const drops=(x,y,n,seed=3)=>{const r=rnd(seed);let o='';for(let i=0;i<n;i++){const dx=x+(r()-.5)*120,dy=y+r()*80;o+=`<path d="M ${dx} ${dy} q 7 12 0 18 q -7 -6 0 -18" fill="#6fc3ea" stroke="#2f8fc0" stroke-width="2"/>`}return o};
const spark=(x,y,k=1)=>`<path d="M ${x} ${y-22*k} L ${x+6*k} ${y-6*k} L ${x+22*k} ${y} L ${x+6*k} ${y+6*k} L ${x} ${y+22*k} L ${x-6*k} ${y+6*k} L ${x-22*k} ${y} L ${x-6*k} ${y-6*k} Z" fill="#ffd76a" stroke="#c8902a" stroke-width="2"/>`;
const bubble=(x,y)=>`<rect x="${x}" y="${y}" width="250" height="150" rx="40" fill="#fff" stroke="#3a2a22" stroke-width="6"/><polygon points="${x+60},${y+146} ${x+100},${y+146} ${x+70},${y+190}" fill="#fff" stroke="#3a2a22" stroke-width="6" stroke-linejoin="round"/><rect x="${x+56}" y="${y+138}" width="50" height="12" fill="#fff"/>`;
const circ=(cx,cy,rx,ry)=>arrow(`M ${cx-rx} ${cy} A ${rx} ${ry} 0 1 1 ${cx-rx+1} ${cy+8}`);
// both hands, palms up, over the basin (wide): right hand on the right (as the child sees its own hands)
const hands=(cx,bottom,h)=>[[T+'hand.png',cx+h*.5,bottom,h,0,0],[T+'hand.png',cx-h*.5,bottom,h,0,1]];
const R=[[T+'hand.png',430,500,420,0,0]], Lh=[[T+'hand.png',350,500,420,0,1]];
const F=[
 {t:'1. Бисмиллях', bg:'wide', g:'нажать на пузырь', v:'«Начинаем! Бисмиллях!»',
  sp:[[T+'basin.png',390,450,130],...hands(390,400,210),[T+'kumgan.png',110,330,190],[T+'soap.png',680,330,70],[T+'towel.png',680,250,80]],
  svg:mud(300,330,1,4)+mud(480,300,1,5)+mud(500,360,.8,6)+mud(270,280,.8,7)+bubble(265,20), over:[['Assets/Resources/Play/phrases/bismillah.png',390,155,105]], hand:[390,95]},
 {t:'2. Правую руку — мылом', bg:'close', g:'тереть мылом по ладошке', v:'«Правую!»',
  sp:[...R,[T+'soap.png',540,270,90,-15]], svg:mud(400,330,1.4,4)+mud(470,400,1.2,5)+foam(380,250,1.3,8)+foam(470,300,1,9)+circ(430,320,120,70), hand:[545,225]},
 {t:'3. Теперь левую', bg:'close', g:'тереть мылом по ладошке', v:'«Левую!»',
  sp:[...Lh,[T+'soap.png',250,280,90,15]], svg:mud(320,330,1.4,6)+mud(380,400,1.2,7)+foam(370,260,1.2,10)+circ(350,320,120,70), hand:[250,235]},
 {t:'4. Мыльные пузыри', bg:'wide', g:'лопать пальцем (5 штук)', v:'«Лопай!»',
  sp:[[T+'basin.png',390,450,130],...hands(390,400,210)], svg:foam(290,320,1,11)+foam(490,320,1,12)+bub(250,120,40)+bub(390,70,50)+bub(520,130,36)+bub(610,60,30)+bub(170,60,28), hand:[400,90]},
 {t:'5. Смываем из кумгана', bg:'wide', g:'наклонить кумган над руками', v:'«Смываем!»',
  sp:[[T+'basin.png',390,450,130],...hands(390,400,210),[T+'kumgan.png',215,235,170,35]], svg:`<path d="M 330 150 Q 360 200 370 280" stroke="#7cd0f2" stroke-width="18" fill="none" stroke-linecap="round" opacity=".9"/>`+foam(500,320,.8,13)+drops(390,390,8), hand:[200,120]},
 {t:'6. Вытираем полотенцем', bg:'close', g:'тереть полотенцем', v:'«Вытираем!»',
  sp:[...hands(390,500,300),[T+'towel.png',600,230,120,-10]], svg:drops(390,360,5,14)+arrow('M 150 320 L 630 320')+head(630,320,0)+head(150,320,180), hand:[600,180]},
 {t:'7. Чистые! → Альхамдулиллях', bg:'wide', g:'смотрит; нажать на пузырь', v:'«Чистые!» … «Альхамдулиллях!»',
  sp:[[T+'basin.png',390,450,130],...hands(390,400,210)], svg:spark(240,240)+spark(560,220,.8)+spark(470,330,.6)+spark(300,350,.5)+bubble(265,20), over:[['Assets/Resources/Play/phrases/alhamdulillah.png',390,155,105]]},
 {t:'8. Наклейка в альбом', bg:'wide', g:'смотрит', v:'«Кумган!»',
  sp:[[T+'kumgan.png',390,350,250]], svg:`<rect x="250" y="70" width="280" height="300" rx="30" fill="none" stroke="#fff" stroke-width="10" stroke-dasharray="2 0"/>`+spark(240,80)+spark(560,90,.8)+arrow('M 540 250 Q 660 250 720 400')+head(720,400,70)},
];
(async()=>{
 const tiles=[];
 // a close-up wall: plain tiles from the bathroom, enlarged
 const close=await s(BG.wide).extract({left:220,top:60,width:900,height:507}).resize(FW,FH).toBuffer();
 for(const f of F){
  const bg=f.bg==='close'?close:await s(BG[f.bg]).resize(FW,FH,{fit:'cover'}).toBuffer();
  const L=[];
  for(const [file,cx,bottom,h,rot,flip] of f.sp){let b=await s(file).resize({height:h}).toBuffer();if(flip)b=await s(b).flop().toBuffer();if(rot)b=await s(b).rotate(rot,{background:{r:0,g:0,b:0,alpha:0}}).toBuffer();const m=await s(b).metadata();L.push({input:b,left:Math.round(cx-m.width/2),top:Math.round(bottom-m.height)});}
  if(f.svg)L.push({input:svg(FW,FH,f.svg),left:0,top:0});
  for(const [file,cx,bottom,h] of (f.over||[])){const b=await s(file).resize({height:h}).toBuffer();const m=await s(b).metadata();L.push({input:b,left:Math.round(cx-m.width/2),top:Math.round(bottom-m.height)});}
  if(f.hand)L.push({input:svg(FW,FH,`<circle cx="${f.hand[0]}" cy="${f.hand[1]}" r="40" fill="#fff" fill-opacity=".35"/><circle cx="${f.hand[0]}" cy="${f.hand[1]}" r="24" fill="#fff" stroke="#3a2a22" stroke-width="4" fill-opacity=".95"/>`),left:0,top:0});
  for(const l of L){const m=await s(l.input).metadata();if(l.left<0||l.top<0||l.left+m.width>FW||l.top+m.height>FH){const x0=Math.max(0,-l.left),y0=Math.max(0,-l.top),w=Math.min(m.width-x0,FW-Math.max(0,l.left)),h=Math.min(m.height-y0,FH-Math.max(0,l.top));l.input=await s(l.input).extract({left:x0,top:y0,width:w,height:h}).toBuffer();l.left=Math.max(0,l.left);l.top=Math.max(0,l.top);}}
  tiles.push(await s(bg).composite(L).png().toBuffer());
 }
 const C=2,PAD=40,CAP=120,W=PAD+C*(FW+PAD),rows=Math.ceil(F.length/C),H=130+rows*(FH+CAP+PAD);
 const esc=t=>t.replace(/&/g,'&amp;').replace(/</g,'&lt;');
 const out=[{input:svg(W,120,`<text x="${PAD}" y="62" font-family="Arial" font-size="50" font-weight="bold" fill="#2a4a6a">Моем: руки перед едой. Раскадровка</text><text x="${PAD}" y="104" font-family="Arial" font-size="27" fill="#5a7a8a">Белые точки со стрелкой — путь пальца. Точка — где ребёнок касается. Голос 1–3 слова. Арт временный («Чистота»).</text>`),left:0,top:0}];
 F.forEach((f,i)=>{const x=PAD+(i%C)*(FW+PAD),y=130+Math.floor(i/C)*(FH+CAP+PAD);
  out.push({input:tiles[i],left:x,top:y});
  out.push({input:svg(FW,CAP,`<text x="0" y="40" font-family="Arial" font-size="32" font-weight="bold" fill="#3a2a22">${esc(f.t)}</text><text x="0" y="78" font-family="Arial" font-size="25" fill="#555">✋ ${esc(f.g)}</text><text x="0" y="110" font-family="Arial" font-size="25" fill="#2a6a9a">🔊 ${esc(f.v)}</text>`),left:x,top:y+FH+8});});
 await s({create:{width:W,height:H,channels:4,background:'#EEF7FB'}}).composite(out).jpeg({quality:88}).toFile('Design/Games/wash/storyboard_v1.jpg');console.log(W,H);
})().catch(e=>{console.error(e);process.exit(1)});
