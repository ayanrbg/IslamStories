// Storyboard «Моем: посуда после баурсаков»: 9 frames from stand-ins (cook art + drawn sink/sponge/rack), gestures and the 1–3-word voice.
const s=require(process.cwd()+'/Tools/art/node_modules/sharp');
const A='Design/Games/cook/art_v2/', P='Assets/Resources/Play/';
const FW=780,FH=440;
const svg=(w,h,body)=>Buffer.from(`<svg xmlns="http://www.w3.org/2000/svg" width="${w}" height="${h}">${body}</svg>`);
const arrow=(d)=>`<path d="${d}" fill="none" stroke="#3a2a22" stroke-width="15" stroke-linecap="round" stroke-dasharray="1 26"/><path d="${d}" fill="none" stroke="#fff" stroke-width="8" stroke-linecap="round" stroke-dasharray="1 26"/>`;
const head=(x,y,a)=>{const r=a*Math.PI/180,p=(dx,dy)=>`${x+dx*Math.cos(r)-dy*Math.sin(r)},${y+dx*Math.sin(r)+dy*Math.cos(r)}`;return `<polygon points="${p(0,0)} ${p(-30,-17)} ${p(-30,17)}" fill="#fff" stroke="#3a2a22" stroke-width="5" stroke-linejoin="round"/>`};
const rnd=(seed)=>{let a=seed;return()=>(a=(a*9301+49297)%233280)/233280};
// leftovers: sugar crumbs and an oily smear
const crumbs=(x,y,k=1,seed=1)=>{const r=rnd(seed);let o='';for(let i=0;i<7;i++)o+=`<circle cx="${x+(r()-.5)*70*k}" cy="${y+(r()-.5)*26*k}" r="${(4+r()*6)*k}" fill="${i%3?'#d79a4a':'#fff6dc'}" stroke="#9a6430" stroke-width="1.5"/>`;return o};
const smear=(x,y,k=1,seed=2)=>{const r=rnd(seed);let o='';for(let i=0;i<4;i++)o+=`<ellipse cx="${x+(r()-.5)*44*k}" cy="${y+(r()-.5)*18*k}" rx="${(14+r()*10)*k}" ry="${(7+r()*5)*k}" fill="#c98a3a" opacity=".75"/>`;return o};
const soot=(x,y,k=1,seed=3)=>{const r=rnd(seed);let o='';for(let i=0;i<5;i++)o+=`<circle cx="${x+(r()-.5)*40*k}" cy="${y+(r()-.5)*30*k}" r="${(9+r()*9)*k}" fill="#1c1a18" opacity=".7"/>`;return o};
const foam=(x,y,k=1,seed=4)=>{const r=rnd(seed);let o='';for(let i=0;i<9;i++)o+=`<circle cx="${x+(r()-.5)*60*k}" cy="${y+(r()-.5)*36*k}" r="${(9+r()*11)*k}" fill="#fff" stroke="#bfe3f3" stroke-width="2.5"/>`;return o};
const spark=(x,y,k=1)=>`<path d="M ${x} ${y-22*k} L ${x+6*k} ${y-6*k} L ${x+22*k} ${y} L ${x+6*k} ${y+6*k} L ${x} ${y+22*k} L ${x-6*k} ${y+6*k} L ${x-22*k} ${y} L ${x-6*k} ${y-6*k} Z" fill="#ffd76a" stroke="#c8902a" stroke-width="2"/>`;
const circ=(cx,cy,rx,ry)=>arrow(`M ${cx-rx} ${cy} A ${rx} ${ry} 0 1 1 ${cx-rx+1} ${cy+8}`);
// drawn stand-ins: sink in the counter, a tap, a sponge, a drying rack, the toy sound button
const sink=(x,y,k=1)=>`<ellipse cx="${x}" cy="${y}" rx="${150*k}" ry="${42*k}" fill="#b9c6cf" stroke="#3a2a22" stroke-width="5"/><ellipse cx="${x}" cy="${y+6*k}" rx="${126*k}" ry="${30*k}" fill="#8fa2ae"/>`;
const tap=(x,y,k=1,open=0)=>`<path d="M ${x} ${y} L ${x} ${y-90*k} Q ${x} ${y-120*k} ${x+30*k} ${y-120*k} L ${x+62*k} ${y-120*k} L ${x+62*k} ${y-100*k}" fill="none" stroke="#3a2a22" stroke-width="${24*k}" stroke-linecap="round" stroke-linejoin="round"/><path d="M ${x} ${y} L ${x} ${y-90*k} Q ${x} ${y-120*k} ${x+30*k} ${y-120*k} L ${x+62*k} ${y-120*k} L ${x+62*k} ${y-100*k}" fill="none" stroke="#d5dde3" stroke-width="${14*k}" stroke-linecap="round" stroke-linejoin="round"/><g transform="rotate(${open?-40:0} ${x} ${y-62*k})"><rect x="${x-34*k}" y="${y-70*k}" width="${68*k}" height="${16*k}" rx="${8*k}" fill="#e2574c" stroke="#3a2a22" stroke-width="4"/></g>`+(open?`<path d="M ${x+62*k} ${y-96*k} L ${x+62*k} ${y+14*k}" stroke="#7cd0f2" stroke-width="${16*k}" stroke-linecap="round" opacity=".9"/>`:'');
const sponge=(x,y,k=1,rot=0)=>`<g transform="rotate(${rot} ${x} ${y})"><rect x="${x-46*k}" y="${y-28*k}" width="${92*k}" height="${56*k}" rx="${14*k}" fill="#ffd94a" stroke="#3a2a22" stroke-width="5"/><rect x="${x-46*k}" y="${y-28*k}" width="${92*k}" height="${18*k}" rx="${8*k}" fill="#58b85a" stroke="#3a2a22" stroke-width="4"/><circle cx="${x-18*k}" cy="${y+8*k}" r="${4*k}" fill="#e3b52c"/><circle cx="${x+14*k}" cy="${y+14*k}" r="${5*k}" fill="#e3b52c"/></g>`;
const rack=(x,y,k=1)=>{let o=`<rect x="${x-120*k}" y="${y-10*k}" width="${240*k}" height="${18*k}" rx="${8*k}" fill="#c08850" stroke="#3a2a22" stroke-width="4"/>`;for(let i=0;i<7;i++){const px=x-100*k+i*33*k;o+=`<rect x="${px-4*k}" y="${y-90*k}" width="${8*k}" height="${84*k}" rx="${4*k}" fill="#d9a46a" stroke="#3a2a22" stroke-width="3"/>`;}return o};
const button=(x,y)=>`<circle cx="${x}" cy="${y}" r="125" fill="#fff" opacity=".35"/><circle cx="${x}" cy="${y+10}" r="95" fill="#7f62b8"/><circle cx="${x}" cy="${y}" r="95" fill="#b9a3e3" stroke="#3a2a22" stroke-width="5"/><circle cx="${x}" cy="${y}" r="80" fill="#e6dcf7"/>`;
const SPK=[P+'art/ui_speaker.png'];
const PL=A+'plate.png', KZ=A+'kazan.png', BW=A+'bowl.png';
// counter scene (wide): sink with a tap on the right, dishes on the left
const counter=(dirty=1,extra=[])=>({sp:[[PL,150,345,70],[PL,260,350,70],[BW,370,345,80],[KZ,85,350,130]],svg:sink(600,330)+tap(600,300)+(dirty?crumbs(150,315,1,4)+smear(262,320,1,5)+crumbs(370,300,.8,6):'')});
const F=[
 {t:'1. Бисмиллях', bg:'wide', g:'нажать на кнопку', v:'«Начинаем! Бисмиллях!»', ...(()=>{const c=counter();return {sp:c.sp,svg:c.svg+button(390,150)}})(), over:[[SPK[0],390,200,100]], dot:[420,175]},
 {t:'2. Тарелки — в раковину', bg:'wide', g:'перетащить 3 штуки', v:'«В раковину!»', ...(()=>{const c=counter();return {sp:[[PL,150,345,70],[BW,370,345,80],[KZ,85,350,130],[PL,670,325,60],[PL,300,250,70]],svg:sink(600,330)+tap(600,300)+crumbs(150,315,1,4)+crumbs(370,300,.8,6)+crumbs(300,222,.8,9)+arrow('M 340 200 Q 450 150 540 270')+head(540,270,50)}})(), dot:[300,225]},
 {t:'3. Губкой по тарелке', bg:'close', g:'тереть губкой — грязь становится пеной', v:'«Трём!»',
  sp:[[A+'plate_top',390,420,380]], svg:smear(330,250,2,5)+crumbs(450,300,1.8,4)+foam(420,200,1.4,8)+circ(390,250,130,70)+sponge(560,170,1.4,-15), dot:[565,165]},
 {t:'4. Казан', bg:'close', g:'тереть губкой копоть', v:'«Казан!»',
  sp:[[KZ,390,430,380]], svg:soot(320,372,1.2,7)+soot(470,380,1.2,9)+foam(380,395,1.2,10)+circ(390,385,120,38)+sponge(590,330,1.4,10), dot:[590,325]},
 {t:'5. Открой кран', bg:'wide', g:'нажать на кран — вода смывает пену', v:'«Открой кран!»',
  sp:[[PL,690,325,60],[BW,540,322,64]], svg:sink(600,330)+tap(600,300,1,1)+foam(690,300,.8,11)+foam(540,290,.7,12), dot:[600,240]},
 {t:'6. Закрой кран — воду бережём', bg:'wide', g:'нажать на кран', v:'«Закрой кран!»',
  sp:[[PL,690,325,60],[BW,540,322,64]], svg:sink(600,330)+tap(600,300)+spark(700,170,.7)+spark(520,200,.5)+`<path d="M 470 130 q 30 50 0 78 q -30 -28 0 -78" fill="#6fc3ea" stroke="#2f8fc0" stroke-width="4"/>`+`<circle cx="460" cy="178" r="4" fill="#3a2a22"/><circle cx="480" cy="178" r="4" fill="#3a2a22"/><path d="M 461 190 q 9 8 18 0" stroke="#3a2a22" stroke-width="2.5" fill="none"/>`, dot:[600,240]},
 {t:'7. На сушилку', bg:'wide', g:'перетащить тарелки на сушилку', v:'«На сушилку!»',
  sp:[[PL,690,325,60],[KZ,85,350,130]], svg:sink(600,330)+tap(600,300)+rack(330,330)+`<ellipse cx="300" cy="280" rx="18" ry="58" fill="#fff" stroke="#3a2a22" stroke-width="4"/>`+arrow('M 650 270 Q 500 160 380 250')+head(380,250,140), dot:[690,295]},
 {t:'8. Чистые! → Альхамдулиллях', bg:'wide', g:'смотрит; нажать на кнопку', v:'«Чистые!» … «Альхамдулиллях!»',
  sp:[[KZ,85,350,130]], svg:sink(600,330)+tap(600,300)+rack(330,330)+`<ellipse cx="300" cy="280" rx="18" ry="58" fill="#fff" stroke="#3a2a22" stroke-width="4"/><ellipse cx="340" cy="280" rx="18" ry="58" fill="#fff" stroke="#3a2a22" stroke-width="4"/><ellipse cx="380" cy="285" rx="16" ry="50" fill="#9fd0ea" stroke="#3a2a22" stroke-width="4"/>`+spark(160,250,.7)+spark(250,200,.6)+button(390,150), over:[[SPK[0],390,200,100]], dot:[420,175]},
 {t:'9. Наклейка в альбом', bg:'wide', g:'смотрит', v:'«Капелька!»',
  sp:[], svg:`<rect x="250" y="70" width="280" height="300" rx="30" fill="#fff" fill-opacity=".6" stroke="#fff" stroke-width="10"/><path d="M 390 120 q 70 110 0 180 q -70 -70 0 -180" fill="#6fc3ea" stroke="#2f8fc0" stroke-width="7"/><circle cx="370" cy="225" r="7" fill="#3a2a22"/><circle cx="410" cy="225" r="7" fill="#3a2a22"/><path d="M 372 250 q 18 14 36 0" stroke="#3a2a22" stroke-width="5" fill="none"/>`+spark(240,80)+spark(560,90,.8)+arrow('M 540 250 Q 660 250 720 400')+head(720,400,70)},
];
(async()=>{
 const wall=A+'kitchen_wall.png';
 const wide=await s(wall).resize(FW,FH,{fit:'cover'}).toBuffer();
 const wm=await s(wall).metadata();
 const close=await s(wall).extract({left:Math.round(wm.width*.3),top:Math.round(wm.height*.05),width:Math.round(wm.width*.45),height:Math.round(wm.height*.45)}).resize(FW,FH,{fit:'cover'}).toBuffer();
 // a top-down plate for the close-up: the round plate
 const plateTop='Assets/Resources/Games/dastarkhan/art/plate.png';
 const tiles=[];
 for(const f of F){
  const bg=f.bg==='close'?close:wide;
  const L=[];
  for(const [file0,cx,bottom,h,rot,flip] of f.sp){const file=file0===A+'plate_top'?plateTop:file0;let b=await s(file).resize({height:h}).toBuffer();if(flip)b=await s(b).flop().toBuffer();if(rot)b=await s(b).rotate(rot,{background:{r:0,g:0,b:0,alpha:0}}).toBuffer();const m=await s(b).metadata();L.push({input:b,left:Math.round(cx-m.width/2),top:Math.round(bottom-m.height)});}
  if(f.svg)L.push({input:svg(FW,FH,f.svg),left:0,top:0});
  for(const [file,cx,bottom,h] of (f.over||[])){const b=await s(file).resize({height:h}).toBuffer();const m=await s(b).metadata();L.push({input:b,left:Math.round(cx-m.width/2),top:Math.round(bottom-m.height)});}
  if(f.dot)L.push({input:svg(FW,FH,`<circle cx="${f.dot[0]}" cy="${f.dot[1]}" r="40" fill="#fff" fill-opacity=".35"/><circle cx="${f.dot[0]}" cy="${f.dot[1]}" r="24" fill="#fff" stroke="#3a2a22" stroke-width="4" fill-opacity=".95"/>`),left:0,top:0});
  for(const l of L){const m=await s(l.input).metadata();if(l.left<0||l.top<0||l.left+m.width>FW||l.top+m.height>FH){const x0=Math.max(0,-l.left),y0=Math.max(0,-l.top),w=Math.min(m.width-x0,FW-Math.max(0,l.left)),h=Math.min(m.height-y0,FH-Math.max(0,l.top));l.input=await s(l.input).extract({left:x0,top:y0,width:w,height:h}).toBuffer();l.left=Math.max(0,l.left);l.top=Math.max(0,l.top);}}
  tiles.push(await s(bg).composite(L).png().toBuffer());
 }
 const C=3,PAD=40,CAP=120,W=PAD+C*(FW+PAD),rows=Math.ceil(F.length/C),H=130+rows*(FH+CAP+PAD);
 const esc=t=>t.replace(/&/g,'&amp;').replace(/</g,'&lt;');
 const out=[{input:svg(W,120,`<text x="${PAD}" y="62" font-family="Arial" font-size="50" font-weight="bold" fill="#2a4a6a">Моем: посуда после баурсаков. Раскадровка</text><text x="${PAD}" y="104" font-family="Arial" font-size="27" fill="#5a7a8a">Белые точки со стрелкой — путь пальца. Белая точка — подсказка, где коснуться. Голос 1–3 слова. Арт временный (из «Готовим», раковина и губка нарисованы кодом).</text>`),left:0,top:0}];
 F.forEach((f,i)=>{const x=PAD+(i%C)*(FW+PAD),y=130+Math.floor(i/C)*(FH+CAP+PAD);
  out.push({input:tiles[i],left:x,top:y});
  out.push({input:svg(FW,CAP,`<text x="0" y="40" font-family="Arial" font-size="32" font-weight="bold" fill="#3a2a22">${esc(f.t)}</text><text x="0" y="78" font-family="Arial" font-size="25" fill="#555">Палец: ${esc(f.g)}</text><text x="0" y="110" font-family="Arial" font-size="25" fill="#2a6a9a">Голос: ${esc(f.v)}</text>`),left:x,top:y+FH+8});});
 
 await s({create:{width:W,height:H,channels:4,background:'#EEF7FB'}}).composite(out).jpeg({quality:88}).toFile('Design/Games/wash/storyboard_dishes_v1.jpg');console.log(W,H);
})().catch(e=>{console.error(e);process.exit(1)});
