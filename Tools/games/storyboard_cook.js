// Storyboard «Баурсаки»: 10 frames from the art_v2 stand-ins, with gestures and the 1–3-word voice.
const s=require(process.cwd()+'/Tools/art/node_modules/sharp');
const A='Design/Games/cook/art_v2/', P='Design/StyleGuide/approved/people/', G='Assets/Resources/Games/dastarkhan/art/';
const FW=780,FH=440;
const BG={side:A+'kitchen_wall.png', top:'Assets/Resources/Play/art/table_overhead.png', room:G+'room.jpg'};
const svg=(w,h,body)=>Buffer.from(`<svg xmlns="http://www.w3.org/2000/svg" width="${w}" height="${h}">${body}</svg>`);
const arrow=(d)=>`<path d="${d}" fill="none" stroke="#3a2a22" stroke-width="15" stroke-linecap="round" stroke-dasharray="1 26"/><path d="${d}" fill="none" stroke="#fff" stroke-width="8" stroke-linecap="round" stroke-dasharray="1 26"/>`;
const head=(x,y,a)=>{const r=a*Math.PI/180,p=(dx,dy)=>`${x+dx*Math.cos(r)-dy*Math.sin(r)},${y+dx*Math.sin(r)+dy*Math.cos(r)}`;return `<polygon points="${p(0,0)} ${p(-30,-17)} ${p(-30,17)}" fill="#fff" stroke="#3a2a22" stroke-width="5" stroke-linejoin="round"/>`};
const dots=(pts,c='#fff',r=6)=>pts.map(([x,y,rr])=>`<circle cx="${x}" cy="${y}" r="${rr||r}" fill="${c}" stroke="#d8cfc4" stroke-width="1.5"/>`).join('');
const rnd=(n,x0,y0,w,h,seed)=>{let a=seed;const r=()=>(a=(a*9301+49297)%233280)/233280;return Array.from({length:n},()=>[x0+r()*w,y0+r()*h,3+r()*6])};
const bubble=(x,y)=>`<rect x="${x}" y="${y}" width="250" height="150" rx="40" fill="#fff" stroke="#3a2a22" stroke-width="6"/><polygon points="${x+60},${y+146} ${x+100},${y+146} ${x+70},${y+190}" fill="#fff" stroke="#3a2a22" stroke-width="6" stroke-linejoin="round"/><rect x="${x+56}" y="${y+138}" width="50" height="12" fill="#fff"/>`;
// sprite placement: [file, cx, bottom, height, rotate]
const F=[
 {t:'1. Бисмиллях', bg:'side', g:'нажать на пузырь', v:'«Начинаем! Бисмиллях!»',
  sp:[[A+'bowl.png',390,300,120],[A+'flour.png',190,300,140],[A+'milk.png',590,300,160]],
  svg:bubble(265,40), over:[['Assets/Resources/Play/phrases/bismillah.png',390,175,105]], hand:[455,250]},
 {t:'2. Мука в миску', bg:'side', g:'тащить мешок к миске', v:'«В миску!»',
  sp:[[A+'bowl.png',430,330,170],[A+'flour.png',240,250,150,25]], svg:arrow('M 250 120 Q 330 60 400 150')+head(400,150,60)+dots(rnd(14,370,170,130,90,3)), hand:[300,240]},
 {t:'3. Молоко', bg:'side', g:'наклонить кувшин', v:'«Льём молоко!»',
  sp:[[A+'bowl.png',430,330,170],[A+'milk.png',560,215,170,-40]], svg:`<path d="M 470 130 Q 455 170 445 235" stroke="#fffdf6" stroke-width="16" fill="none" stroke-linecap="round"/>`, hand:[610,170]},
 {t:'4. Мнём тесто', bg:'top', g:'тереть пальцем', v:'«Мнём тесто!»',
  sp:[[A+'dough_lumpy.png',300,360,260],[A+'dough_smooth.png',600,330,200]], svg:arrow('M 230 200 Q 300 150 370 200 Q 300 250 230 200')+`<text x="440" y="240" font-family="Arial" font-size="60" fill="#3a2a22">→</text>`, hand:[350,280]},
 {t:'5. Раскатываем', bg:'top', g:'катать скалку туда-сюда', v:'«Раскатай!»',
  sp:[[A+'dough_sheet.png',390,420,380],[A+'rolling_pin.png',390,250,110]], svg:arrow('M 230 300 L 560 300')+head(560,300,0)+head(230,300,180), hand:[470,280]},
 {t:'6. Режем', bg:'top', g:'провести 2 линии пальцем', v:'«Режем!»',
  sp:[[A+'dough_sheet.png',390,420,380],[A+'knife.png',690,330,190,40]], svg:`<line x1="390" y1="55" x2="390" y2="410" stroke="#a07850" stroke-width="7" stroke-dasharray="18 14"/><line x1="230" y1="235" x2="560" y2="235" stroke="#a07850" stroke-width="7" stroke-dasharray="18 14"/>`, hand:[400,150]},
 {t:'7. В казан', bg:'side', g:'тащить кусочки в казан', v:'«В казан!»',
  sp:[[A+'fire.png',200,320,170],[A+'fire.png',460,320,170],[A+'kazan.png',330,320,250],[A+'piece_raw.png',590,300,75],[A+'piece_raw2.png',690,300,75],[A+'piece_raw.png',640,205,75]],
  svg:arrow('M 620 150 Q 520 30 400 95')+head(400,95,170)+dots(rnd(10,250,90,160,40,7),'#fff3c4'), hand:[600,250]},
 {t:'8. Золотые! Прыгают на блюдо', bg:'side', g:'смотрит (сами прыгают)', v:'хлоп-хлоп + «Ура!»',
  sp:[[A+'fire.png',115,320,150],[A+'fire.png',345,320,150],[A+'kazan.png',230,320,225],[A+'platter.png',570,330,110],[A+'baursak.png',540,290,80],[A+'baursak2.png',610,290,80]],
  svg:arrow('M 250 90 Q 400 -10 520 220')+head(520,220,70)+dots(rnd(8,330,20,120,60,11),'#ffd76a',5)},
 {t:'9. Сахарная пудра', bg:'side', g:'трясти сито', v:'«Посыпь!»',
  sp:[[A+'platter.png',390,340,140],[A+'baursak.png',340,300,100],[A+'baursak2.png',440,300,100],[A+'baursak.png',390,265,100],[A+'sieve_nb3.png',400,130,120]],
  svg:dots(rnd(40,300,140,190,140,5),'#fff',5)+`<path d="M 270 70 l -25 0 M 270 95 l -30 0 M 530 70 l 25 0 M 530 95 l 30 0" stroke="#3a2a22" stroke-width="6" stroke-linecap="round"/>`, hand:[530,90]},
 {t:'10. Угощаем старших → Альхамдулиллях', bg:'room', g:'тащить баурсак бабушке, потом дедушке', v:'«Бабушке!» … «Альхамдулиллях!» → наклейка',
  sp:[[P+'grandpa.png',160,400,330],[P+'grandma.png',310,400,300],[A+'platter.png',590,420,120],[A+'baursak.png',560,380,85],[A+'baursak2.png',630,380,85]],
  svg:arrow('M 560 300 Q 470 180 350 230')+head(350,230,170), hand:[600,330]},
];
(async()=>{
 const tiles=[];
 for(const f of F){
  const bg=await s(BG[f.bg]).resize(FW,FH,{fit:'cover'}).toBuffer();
  const L=[];
  for(const [file,cx,bottom,h,rot] of f.sp){let b=await s(file).resize({height:h}).toBuffer();if(rot)b=await s(b).rotate(rot,{background:{r:0,g:0,b:0,alpha:0}}).toBuffer();const m=await s(b).metadata();L.push({input:b,left:Math.round(cx-m.width/2),top:Math.round(bottom-m.height)});}
  if(f.svg)L.push({input:svg(FW,FH,f.svg),left:0,top:0});
  for(const [file,cx,bottom,h] of (f.over||[])){const b=await s(file).resize({height:h}).toBuffer();const m=await s(b).metadata();L.push({input:b,left:Math.round(cx-m.width/2),top:Math.round(bottom-m.height)});}
  if(f.hand)L.push({input:svg(FW,FH,`<circle cx="${f.hand[0]}" cy="${f.hand[1]}" r="40" fill="#fff" fill-opacity=".35"/><circle cx="${f.hand[0]}" cy="${f.hand[1]}" r="24" fill="#fff" stroke="#3a2a22" stroke-width="4" fill-opacity=".95"/>`),left:0,top:0});
  // clamp layers inside the frame
  for(const l of L){const m=await s(l.input).metadata();if(l.left<0||l.top<0||l.left+m.width>FW||l.top+m.height>FH){const x0=Math.max(0,-l.left),y0=Math.max(0,-l.top),w=Math.min(m.width-x0,FW-Math.max(0,l.left)),h=Math.min(m.height-y0,FH-Math.max(0,l.top));l.input=await s(l.input).extract({left:x0,top:y0,width:w,height:h}).toBuffer();l.left=Math.max(0,l.left);l.top=Math.max(0,l.top);}}
  tiles.push(await s(bg).composite(L).png().toBuffer());
 }
 const C=2,PAD=40,CAP=120,W=PAD+C*(FW+PAD),rows=Math.ceil(F.length/C),H=130+rows*(FH+CAP+PAD);
 const esc=t=>t.replace(/&/g,'&amp;').replace(/</g,'&lt;');
 const out=[{input:svg(W,120,`<text x="${PAD}" y="62" font-family="Arial" font-size="50" font-weight="bold" fill="#5a3a2a">Готовим: баурсаки. Раскадровка</text><text x="${PAD}" y="104" font-family="Arial" font-size="27" fill="#8a6a5a">Белые точки со стрелкой — путь пальца. Точка — где ребёнок касается. Голос 1–3 слова. Арт временный (art_v2).</text>`),left:0,top:0}];
 F.forEach((f,i)=>{const x=PAD+(i%C)*(FW+PAD),y=130+Math.floor(i/C)*(FH+CAP+PAD);
  out.push({input:tiles[i],left:x,top:y});
  out.push({input:svg(FW,CAP,`<text x="0" y="40" font-family="Arial" font-size="32" font-weight="bold" fill="#3a2a22">${esc(f.t)}</text><text x="0" y="78" font-family="Arial" font-size="25" fill="#555">✋ ${esc(f.g)}</text><text x="0" y="110" font-family="Arial" font-size="25" fill="#2a6a9a">🔊 ${esc(f.v)}</text>`),left:x,top:y+FH+8});});
 await s({create:{width:W,height:H,channels:4,background:'#FFF6EC'}}).composite(out).jpeg({quality:88}).toFile('Design/Games/cook/storyboard_v1.jpg');console.log(W,H);
})().catch(e=>{console.error(e);process.exit(1)});
