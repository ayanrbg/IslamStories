// Storyboard «Убираемся: детская»: 8 frames from the game art (node Tools/games/room_art.js → Assets/Resources/Play/room/art).
// Gestures as dotted paths, the touch hint as a white dot, the 1–3-word voice under each frame.
//   node Tools/games/storyboard_room.js
const s=require(process.cwd()+'/Tools/art/node_modules/sharp');
const A='Assets/Resources/Play/room/art/', P='Assets/Resources/Play/';
const FW=780,FH=440,K=1.45;
const svg=(w,h,body)=>Buffer.from(`<svg xmlns="http://www.w3.org/2000/svg" width="${w}" height="${h}">${body}</svg>`);
const arrow=(d)=>`<path d="${d}" fill="none" stroke="#3a2a22" stroke-width="15" stroke-linecap="round" stroke-dasharray="1 26"/><path d="${d}" fill="none" stroke="#fff" stroke-width="8" stroke-linecap="round" stroke-dasharray="1 26"/>`;
const head=(x,y,a)=>{const r=a*Math.PI/180,p=(dx,dy)=>`${x+dx*Math.cos(r)-dy*Math.sin(r)},${y+dx*Math.sin(r)+dy*Math.cos(r)}`;return `<polygon points="${p(0,0)} ${p(-30,-17)} ${p(-30,17)}" fill="#fff" stroke="#3a2a22" stroke-width="5" stroke-linejoin="round"/>`};
const spark=(x,y,k=1)=>`<path d="M ${x} ${y-22*k} L ${x+6*k} ${y-6*k} L ${x+22*k} ${y} L ${x+6*k} ${y+6*k} L ${x} ${y+22*k} L ${x-6*k} ${y+6*k} L ${x-22*k} ${y} L ${x-6*k} ${y-6*k} Z" fill="#ffd76a" stroke="#c8902a" stroke-width="2"/>`;
const button=(x,y)=>`<circle cx="${x}" cy="${y}" r="125" fill="#fff" opacity=".35"/><circle cx="${x}" cy="${y+10}" r="95" fill="#7f62b8"/><circle cx="${x}" cy="${y}" r="95" fill="#b9a3e3" stroke="#3a2a22" stroke-width="5"/><circle cx="${x}" cy="${y}" r="80" fill="#e6dcf7"/>`;
// the shelf: centre x, bottom y, height; its boards (from the bottom, × height): bottom .165, middle .41, top .67
const SH={x:590,y:412,h:250};
const board=k=>SH.y-SH.h*k;
const B0=board(.165),B1=board(.41),B2=board(.67);
// layers: [file, centre x, bottom y, height, {rot, alpha, white}]
const shelf=(dust)=>[['shelf',SH.x,SH.y,SH.h],...(dust?[['dust_shelf',SH.x,SH.y,SH.h]]:[])];
const toysFloor=[['blocks',215,440,48],['ball',268,436,50],['teddy',345,428,78],['car',415,440,36]];
const booksFloor=[['book_red',470,440,40,{rot:-78}],['book_blue',505,438,42,{rot:-96}],['book_yellow',540,440,40,{rot:-84}]];
const rugOpen=['rug_open',305,446,112];
const box=['toybox',130,430,96];
const inBox=[['teddy',112,372,58],['ball',150,378,40]];
const quranLow=['quran',480,B0,56];
const booksUp=(n,ghost)=>{const all=[['book_red',540,B1,50],['book_blue',578,B1,52],['book_yellow',618,B1,50]];return all.slice(0,n).concat(ghost&&n<3?[[...all[n],{alpha:.7,white:1}]]:[]);};
const F=[
 {t:'1. Бисмиллях', g:'нажать на кнопку', v:'«Начинаем! Бисмиллях!»', sp:[box,...shelf(1),quranLow,rugOpen,...toysFloor,...booksFloor], svg:button(390,130), over:[[P+'art/ui_speaker.png',390,180,100]], dot:[420,155]},
 {t:'2. Игрушки в ящик', g:'перетащить игрушки в ящик', v:'«Игрушки в ящик!»', sp:[box,...shelf(1),quranLow,rugOpen,['blocks',215,440,48],['teddy',345,428,78],['car',415,440,36],...booksFloor,['ball',200,300,50],['ball',150,378,40,{alpha:.7,white:1}]], svg:arrow('M 268 410 Q 250 300 215 290')+arrow('M 185 290 Q 160 300 152 340')+head(152,345,95), dot:[200,276]},
 {t:'3. Протрём полку', g:'тереть тряпкой по пыли', v:'«Протрём полку!»', close:1, sp:[...shelf(1),quranLow,['cloth',560,B1-2,40]], svg:arrow(`M 470 ${B1-30} L 510 ${B1-6} L 550 ${B1-30} L 590 ${B1-6} L 630 ${B1-30} L 670 ${B1-6}`), dot:[560,B1-22]},
 {t:'4. Книги на полку', g:'перетащить; бледная книга показывает место', v:'«Книги на полку!»', sp:[box,...inBox,['blocks',100,322,34],['car',162,330,28],...shelf(0),quranLow,rugOpen,['book_blue',505,438,42,{rot:-96}],['book_yellow',540,440,40,{rot:-84}],...booksUp(1,1)], svg:arrow('M 505 400 Q 520 330 572 318')+head(572,318,10), dot:[505,415]},
 {t:'5. Коран — наверх', g:'перетащить Коран на верхнюю полку', v:'«Коран — наверх!»', sp:[box,...inBox,['blocks',100,322,34],['car',162,330,28],...shelf(0),...booksUp(3),rugOpen,['quran',590,B2,58,{alpha:.7,white:1}],quranLow], svg:arrow(`M 470 ${B0-70} Q 470 ${B2-20} 560 ${B2-40}`)+head(560,B2-40,0), dot:[480,B0-28]},
 {t:'6. Сложим коврик', g:'провести пальцем по коврику; сложенный — на полку', v:'«Сложим коврик!»', sp:[box,...inBox,['blocks',100,322,34],['car',162,330,28],...shelf(0),...booksUp(3),['quran',590,B2,58],rugOpen], svg:arrow('M 250 400 L 352 400')+head(356,400,0)+arrow(`M 372 360 Q 420 ${B0-40} 472 ${B0-34}`)+head(474,B0-34,10), dot:[250,400]},
 {t:'7. Чисто! → Альхамдулиллях', g:'смотрит; нажать на кнопку', v:'«Чисто!» … «Альхамдулиллях!»', sp:[box,...inBox,['blocks',100,322,34],['car',162,330,28],...shelf(0),...booksUp(3),['quran',590,B2,58],['rug_folded',492,B0,56]], svg:spark(330,300,.7)+spark(700,200,.6)+button(330,130), over:[[P+'art/ui_speaker.png',330,180,100]], dot:[360,155]},
 {t:'8. Наклейка в альбом', g:'смотрит', v:'«Коврик!»', sp:[['rug_folded',390,330,190]], svg:`<rect x="245" y="70" width="290" height="300" rx="30" fill="#fff" fill-opacity=".6" stroke="#fff" stroke-width="10"/>`+spark(235,80)+spark(565,90,.8)+arrow('M 545 250 Q 665 250 725 400')+head(725,400,70), under:1},
];
(async()=>{
 const bg=A+'room.jpg';
 const wm=await s(bg).metadata();
 const wideBg=await s(bg).resize(FW,FH,{fit:'cover'}).toBuffer();
 // close-ups: the shelf part of the wide frame, ×K around the shelf: (x,y) → (390+(x-SH.x)K, 410+(y-SH.y)K)
 const cx=x=>390+(x-SH.x)*K, cy=y=>410+(y-SH.y)*K;
 const sc=Math.max(FW/wm.width,FH/wm.height),ox=(wm.width*sc-FW)/2,oy=(wm.height*sc-FH)/2;
 const wx=x=>Math.max(0,Math.min(wm.width,(x+ox)/sc)),wy=y=>Math.max(0,Math.min(wm.height,(y+oy)/sc));
 const x0=wx(SH.x-390/K),x1=wx(SH.x+390/K),y0=wy(SH.y-410/K),y1=wy(SH.y+30/K);
 const closeBg=await s(bg).extract({left:Math.round(x0),top:Math.round(y0),width:Math.round(x1-x0),height:Math.round(y1-y0)}).resize(FW,FH,{fit:'fill'}).toBuffer();
 const tiles=[];
 const place=async(L,[k,x,bottom,h,o={}])=>{const file=k.includes('/')?k:A+k+'.png';let b=await s(file).resize({height:Math.round(h)}).toBuffer();
   if(o.white){const {data,info}=await s(b).ensureAlpha().raw().toBuffer({resolveWithObject:true});for(let i=0;i<data.length;i+=4){data[i]=255-(255-data[i])*.45;data[i+1]=255-(255-data[i+1])*.45;data[i+2]=255-(255-data[i+2])*.45;data[i+3]=Math.round(data[i+3]*(o.alpha||1));}b=await s(data,{raw:info}).png().toBuffer();}
   else if(o.alpha){b=await s(b).ensureAlpha(o.alpha).toBuffer();}
   if(o.rot)b=await s(b).rotate(o.rot,{background:{r:0,g:0,b:0,alpha:0}}).toBuffer();
   const m=await s(b).metadata();L.push({input:b,left:Math.round(x-m.width/2),top:Math.round(bottom-m.height)});};
 for(const f of F){
  const L=[];
  if(f.under&&f.svg)L.push({input:svg(FW,FH,f.svg),left:0,top:0});
  for(const l of f.sp){const q=[...l];if(f.close){q[1]=cx(q[1]);q[2]=cy(q[2]);q[3]*=K;}await place(L,q);}
  if(f.svg&&!f.under){let body=f.svg;if(f.close)body=`<g transform="translate(${390-SH.x*K} ${410-SH.y*K}) scale(${K})">${body}</g>`;L.push({input:svg(FW,FH,body),left:0,top:0});}
  for(const [file,x,bottom,h] of (f.over||[]))await place(L,[file,x,bottom,h]);
  if(f.dot){let [x,y]=f.dot;if(f.close){x=cx(x);y=cy(y);}L.push({input:svg(FW,FH,`<circle cx="${x}" cy="${y}" r="40" fill="#fff" fill-opacity=".35"/><circle cx="${x}" cy="${y}" r="24" fill="#fff" stroke="#3a2a22" stroke-width="4" fill-opacity=".95"/>`),left:0,top:0});}
  for(const l of L){const m=await s(l.input).metadata();if(l.left<0||l.top<0||l.left+m.width>FW||l.top+m.height>FH){const x0=Math.max(0,-l.left),y0=Math.max(0,-l.top),w=Math.min(m.width-x0,FW-Math.max(0,l.left)),h=Math.min(m.height-y0,FH-Math.max(0,l.top));if(w<=0||h<=0){l.skip=1;continue;}l.input=await s(l.input).extract({left:x0,top:y0,width:w,height:h}).toBuffer();l.left=Math.max(0,l.left);l.top=Math.max(0,l.top);}}
  tiles.push(await s(f.close?closeBg:wideBg).composite(L.filter(l=>!l.skip)).png().toBuffer());
 }
 const C=4,PAD=40,CAP=120,W=PAD+C*(FW+PAD),rows=Math.ceil(F.length/C),H=130+rows*(FH+CAP+PAD);
 const esc=t=>t.replace(/&/g,'&amp;').replace(/</g,'&lt;');
 const out=[{input:svg(W,120,`<text x="${PAD}" y="62" font-family="Arial" font-size="50" font-weight="bold" fill="#2a4a6a">Убираемся: детская. Раскадровка</text><text x="${PAD}" y="104" font-family="Arial" font-size="27" fill="#5a7a8a">Белые точки со стрелкой — путь пальца. Белая точка — подсказка, где коснуться. Бледная копия — куда положить. Голос 1–3 слова. Весь арт — Flow; пыль на полке — правка Nano Banana той же полки.</text>`),left:0,top:0}];
 F.forEach((f,i)=>{const x=PAD+(i%C)*(FW+PAD),y=130+Math.floor(i/C)*(FH+CAP+PAD);
  out.push({input:tiles[i],left:x,top:y});
  out.push({input:svg(FW,CAP,`<text x="0" y="40" font-family="Arial" font-size="32" font-weight="bold" fill="#3a2a22">${esc(f.t)}</text><text x="0" y="78" font-family="Arial" font-size="25" fill="#555">Палец: ${esc(f.g)}</text><text x="0" y="110" font-family="Arial" font-size="25" fill="#2a6a9a">Голос: ${esc(f.v)}</text>`),left:x,top:y+FH+8});});
 require('fs').mkdirSync('Design/Games/tidy',{recursive:true});
 await s({create:{width:W,height:H,channels:4,background:'#EEF7FB'}}).composite(out).jpeg({quality:88}).toFile('Design/Games/tidy/storyboard_room_v1.jpg');console.log(W,H);
})().catch(e=>{console.error(e);process.exit(1)});
