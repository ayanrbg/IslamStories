// Storyboard «Моем: барашек»: 7 frames from the Flow sprites (Design/Games/wash/art_lamb/flow_v1, picks in PICK) on the approved steppe.
// Gestures as dotted paths, the touch hint as a white dot, the 1–3-word voice under each frame.
//   node Tools/games/storyboard_lamb.js ['{"lamb":"lamb_2"}']
const s=require(process.cwd()+'/Tools/art/node_modules/sharp');
const FL='Design/Games/wash/art_lamb/flow_v1/', A='Design/StyleGuide/approved/', P='Assets/Resources/Play/';
const PICK=Object.assign({lamb:'lamb_1',mud:'mud_1',foam:'foam_1',brush:'brush_1',bucket:'bucket_1',towel:'towel_1',hay:'hay_bundle_1',puddle:'puddle_1',drops:'Design/Games/wash/art_fruits/flow_v1/drops_1_cut.png'},JSON.parse(process.argv[2]||'{}'));
const img=k=>PICK[k].includes('/')?PICK[k]:FL+PICK[k]+'_cut.png';
const FW=780,FH=440,K=1.6;
const svg=(w,h,body)=>Buffer.from(`<svg xmlns="http://www.w3.org/2000/svg" width="${w}" height="${h}">${body}</svg>`);
const arrow=(d)=>`<path d="${d}" fill="none" stroke="#3a2a22" stroke-width="15" stroke-linecap="round" stroke-dasharray="1 26"/><path d="${d}" fill="none" stroke="#fff" stroke-width="8" stroke-linecap="round" stroke-dasharray="1 26"/>`;
const head=(x,y,a)=>{const r=a*Math.PI/180,p=(dx,dy)=>`${x+dx*Math.cos(r)-dy*Math.sin(r)},${y+dx*Math.sin(r)+dy*Math.cos(r)}`;return `<polygon points="${p(0,0)} ${p(-30,-17)} ${p(-30,17)}" fill="#fff" stroke="#3a2a22" stroke-width="5" stroke-linejoin="round"/>`};
const spark=(x,y,k=1)=>`<path d="M ${x} ${y-22*k} L ${x+6*k} ${y-6*k} L ${x+22*k} ${y} L ${x+6*k} ${y+6*k} L ${x} ${y+22*k} L ${x-6*k} ${y+6*k} L ${x-22*k} ${y} L ${x-6*k} ${y-6*k} Z" fill="#ffd76a" stroke="#c8902a" stroke-width="2"/>`;
const button=(x,y)=>`<circle cx="${x}" cy="${y}" r="125" fill="#fff" opacity=".35"/><circle cx="${x}" cy="${y+10}" r="95" fill="#7f62b8"/><circle cx="${x}" cy="${y}" r="95" fill="#b9a3e3" stroke="#3a2a22" stroke-width="5"/><circle cx="${x}" cy="${y}" r="80" fill="#e6dcf7"/>`;
const stream=(x0,y0,x1,y1)=>`<path d="M ${x0} ${y0} Q ${x0-20} ${(y0+y1)/2} ${x1} ${y1}" fill="none" stroke="#7cd0f2" stroke-width="13" stroke-linecap="round" opacity=".9"/>`;
// wide-frame coordinates; layers: [key or file, centre x, bottom y, height, {rot, alpha}]
const LAMB=['lamb',390,420,190];
const spots=['mud','mud','mud'], at=[[335,350,36],[405,338,32],[452,372,28]];
const on=(k)=>at.map(([x,y,h])=>[k,x,y,k=='drops'?h*0.9:h*1.15]);
const mixed=(ks)=>at.map(([x,y,h],i)=>[ks[i],x,y,ks[i]=='foam'?h*1.15:h]);
const ground=(o={})=>[['puddle',150,428,34],...(o.noBrush?[]:[['brush',520,428,38]]),...(o.noBucket?[]:[['bucket',615,425,100]]),...(o.noHay?[]:[['hay',715,428,52]])];
const F=[
 {t:'1. Бисмиллях', g:'нажать на кнопку', v:'«Начинаем! Бисмиллях!»', sp:[...ground(),LAMB,...on('mud')], svg:button(390,130), over:[[P+'art/ui_speaker.png',390,180,100]], dot:[420,155]},
 {t:'2. Щёткой — грязь в пену', g:'тереть щёткой по пятнам', v:'«Щёткой!»', close:1, sp:[...ground({noBrush:1}),LAMB,...mixed(['foam','mud','mud']),['brush',412,322,38,{rot:-12}]], svg:arrow('M 330 300 L 360 330 L 390 300 L 420 330 L 450 300 L 470 330'), dot:[415,312]},
 {t:'3. Польём из ведра', g:'наклонить ведро над барашком', v:'«Польём!»', close:1, sp:[...ground({noBucket:1,noBrush:1}),LAMB,...on('foam'),['bucket',470,250,100,{rot:-40}]], svg:stream(425,212,400,300)+arrow('M 600 330 Q 560 260 500 230')+head(500,230,200), dot:[480,215]},
 {t:'4. Вытрем полотенцем', g:'тереть полотенцем по каплям', v:'«Вытрем!»', close:1, sp:[...ground({noBucket:1,noBrush:1}),LAMB,...on('drops'),['towel',395,318,50]], svg:arrow('M 330 300 L 360 330 L 390 300 L 420 330 L 450 300 L 470 330'), dot:[395,300]},
 {t:'5. Покормим', g:'перетащить сено к барашку', v:'«Покормим!»', sp:[...ground({noHay:1,noBrush:1}),LAMB,['hay',610,330,52]], svg:arrow('M 700 400 Q 690 330 640 320')+arrow('M 590 300 Q 550 290 520 300')+head(520,300,170), dot:[610,305]},
 {t:'6. Чистый! → Альхамдулиллях', g:'смотрит; нажать на кнопку', v:'«Чистый!» … «Альхамдулиллях!»', sp:[...ground({noHay:1,noBrush:1}),['hay',520,428,48],LAMB], svg:spark(300,240,.7)+spark(470,215,.6)+button(640,130), over:[[P+'art/ui_speaker.png',640,180,100]], dot:[670,155]},
 {t:'7. Наклейка в альбом', g:'смотрит', v:'«Барашек!»', sp:[['lamb',390,350,230]], svg:`<rect x="245" y="70" width="290" height="300" rx="30" fill="#fff" fill-opacity=".6" stroke="#fff" stroke-width="10"/>`+spark(235,80)+spark(565,90,.8)+arrow('M 545 250 Q 665 250 725 400')+head(725,400,70), under:1},
];
(async()=>{
 const bg=A+'bg_steppe.jpg';
 const wm=await s(bg).metadata();
 const wideBg=await s(bg).resize(FW,FH,{fit:'cover'}).toBuffer();
 // the close-up background = the same steppe, the wide frame's region around the lamb (cover crop maths)
 const sc=Math.max(FW/wm.width,FH/wm.height),ox=(wm.width*sc-FW)/2,oy=(wm.height*sc-FH)/2;
 const wx=x=>Math.max(0,Math.min(wm.width,(x+ox)/sc)),wy=y=>Math.max(0,Math.min(wm.height,(y+oy)/sc));
 const x0=wx(390-390/K),x1=wx(390+390/K),y0=wy(420-430/K),y1=wy(420+10/K);
 const closeBg=await s(bg).extract({left:Math.round(x0),top:Math.round(y0),width:Math.round(x1-x0),height:Math.round(y1-y0)}).resize(FW,FH,{fit:'fill'}).toBuffer();
 const tiles=[];
 const place=async(L,[k,cx,bottom,h,o={}])=>{const file=PICK[k]?img(k):k;let b=await s(file).trim({threshold:1}).resize({height:Math.round(h)}).toBuffer();
   if(o.alpha){b=await s(b).ensureAlpha(o.alpha).toBuffer();}
   if(o.rot)b=await s(b).rotate(o.rot,{background:{r:0,g:0,b:0,alpha:0}}).toBuffer();
   const m=await s(b).metadata();L.push({input:b,left:Math.round(cx-m.width/2),top:Math.round(bottom-m.height)});};
 // close-ups: the lamb part of the wide frame, ×K: (x,y) → (390+(x-390)K, 430+(y-420)K)
 const cx=x=>390+(x-390)*K, cy=y=>430+(y-420)*K;
 for(const f of F){
  const L=[];
  if(f.under&&f.svg)L.push({input:svg(FW,FH,f.svg),left:0,top:0});
  for(const l of f.sp){const q=[...l];if(f.close){q[1]=cx(q[1]);q[2]=cy(q[2]);q[3]*=K;}await place(L,q);}
  if(f.svg&&!f.under){let body=f.svg;if(f.close)body=`<g transform="translate(${390-390*K} ${430-420*K}) scale(${K})">${body}</g>`;L.push({input:svg(FW,FH,body),left:0,top:0});}
  for(const [file,x,bottom,h] of (f.over||[]))await place(L,[file,x,bottom,h]);
  if(f.dot){let [x,y]=f.dot;if(f.close){x=cx(x);y=cy(y);}L.push({input:svg(FW,FH,`<circle cx="${x}" cy="${y}" r="40" fill="#fff" fill-opacity=".35"/><circle cx="${x}" cy="${y}" r="24" fill="#fff" stroke="#3a2a22" stroke-width="4" fill-opacity=".95"/>`),left:0,top:0});}
  for(const l of L){const m=await s(l.input).metadata();if(l.left<0||l.top<0||l.left+m.width>FW||l.top+m.height>FH){const x0=Math.max(0,-l.left),y0=Math.max(0,-l.top),w=Math.min(m.width-x0,FW-Math.max(0,l.left)),h=Math.min(m.height-y0,FH-Math.max(0,l.top));if(w<=0||h<=0){l.skip=1;continue;}l.input=await s(l.input).extract({left:x0,top:y0,width:w,height:h}).toBuffer();l.left=Math.max(0,l.left);l.top=Math.max(0,l.top);}}
  tiles.push(await s(f.close?closeBg:wideBg).composite(L.filter(l=>!l.skip)).png().toBuffer());
 }
 const C=4,PAD=40,CAP=120,W=PAD+C*(FW+PAD),rows=Math.ceil(F.length/C),H=130+rows*(FH+CAP+PAD);
 const esc=t=>t.replace(/&/g,'&amp;').replace(/</g,'&lt;');
 const out=[{input:svg(W,120,`<text x="${PAD}" y="62" font-family="Arial" font-size="50" font-weight="bold" fill="#2a4a6a">Моем: барашек. Раскадровка</text><text x="${PAD}" y="104" font-family="Arial" font-size="27" fill="#5a7a8a">Белые точки со стрелкой — путь пальца. Белая точка — подсказка, где коснуться. Голос 1–3 слова. Барашек, грязь, пена, щётка, ведро, полотенце, сено — из Flow; степь — утверждённый фон.</text>`),left:0,top:0}];
 F.forEach((f,i)=>{const x=PAD+(i%C)*(FW+PAD),y=130+Math.floor(i/C)*(FH+CAP+PAD);
  out.push({input:tiles[i],left:x,top:y});
  out.push({input:svg(FW,CAP,`<text x="0" y="40" font-family="Arial" font-size="32" font-weight="bold" fill="#3a2a22">${esc(f.t)}</text><text x="0" y="78" font-family="Arial" font-size="25" fill="#555">Палец: ${esc(f.g)}</text><text x="0" y="110" font-family="Arial" font-size="25" fill="#2a6a9a">Голос: ${esc(f.v)}</text>`),left:x,top:y+FH+8});});
 await s({create:{width:W,height:H,channels:4,background:'#EEF7FB'}}).composite(out).jpeg({quality:88}).toFile('Design/Games/wash/storyboard_lamb_v1.jpg');console.log(W,H);
})().catch(e=>{console.error(e);process.exit(1)});
