// Storyboard «Моем: фрукты»: 8 frames from the Flow sprites (Design/Games/wash/art_fruits/flow_v1, picks in PICK) and the dishes art.
// Gestures as dotted paths, the touch hint as a white dot, the 1–3-word voice under each frame.
const s=require(process.cwd()+'/Tools/art/node_modules/sharp');
const FL='Design/Games/wash/art_fruits/flow_v1/', D='Assets/Resources/Play/dishes/art/', W8='Assets/Resources/Play/wash/art/', P='Assets/Resources/Play/';
const PICK=Object.assign({apple:'apple_red_1',pear:'pear_2',pomegranate:'pomegranate_1',grapes:'grapes_1',colander:'colander_1',basket:'basket_1',dust:'dust_1',drops:'drops_1',plate:'fruit_plate_2'},JSON.parse(process.argv[2]||'{}'));
const img=k=>FL+PICK[k]+'_cut.png';
const FW=780,FH=440,K=1.3;
const svg=(w,h,body)=>Buffer.from(`<svg xmlns="http://www.w3.org/2000/svg" width="${w}" height="${h}">${body}</svg>`);
const arrow=(d)=>`<path d="${d}" fill="none" stroke="#3a2a22" stroke-width="15" stroke-linecap="round" stroke-dasharray="1 26"/><path d="${d}" fill="none" stroke="#fff" stroke-width="8" stroke-linecap="round" stroke-dasharray="1 26"/>`;
const head=(x,y,a)=>{const r=a*Math.PI/180,p=(dx,dy)=>`${x+dx*Math.cos(r)-dy*Math.sin(r)},${y+dx*Math.sin(r)+dy*Math.cos(r)}`;return `<polygon points="${p(0,0)} ${p(-30,-17)} ${p(-30,17)}" fill="#fff" stroke="#3a2a22" stroke-width="5" stroke-linejoin="round"/>`};
const spark=(x,y,k=1)=>`<path d="M ${x} ${y-22*k} L ${x+6*k} ${y-6*k} L ${x+22*k} ${y} L ${x+6*k} ${y+6*k} L ${x} ${y+22*k} L ${x-6*k} ${y+6*k} L ${x-22*k} ${y} L ${x-6*k} ${y-6*k} Z" fill="#ffd76a" stroke="#c8902a" stroke-width="2"/>`;
const button=(x,y)=>`<circle cx="${x}" cy="${y}" r="125" fill="#fff" opacity=".35"/><circle cx="${x}" cy="${y+10}" r="95" fill="#7f62b8"/><circle cx="${x}" cy="${y}" r="95" fill="#b9a3e3" stroke="#3a2a22" stroke-width="5"/><circle cx="${x}" cy="${y}" r="80" fill="#e6dcf7"/>`;
const stream=(x,y0,y1)=>`<path d="M ${x} ${y0} L ${x} ${y1}" stroke="#7cd0f2" stroke-width="16" stroke-linecap="round" opacity=".9"/>`;
const fall=(x,y)=>[0,1,2,3].map(i=>`<path d="M ${x+(i%2?14:-12)} ${y+i*26} q 7 12 0 18 q -7 -6 0 -18" fill="#7cd0f2" stroke="#2f8fc0" stroke-width="2"/>`).join('');
// layers: [key or file, centre x, bottom y, height, {rot, flip, alpha}]
const wide=(o={})=>{
 const L=[[D+'tap'+(o.open?'_open':'')+'.png',530,245,150],[D+'sink.png',600,480,175]];
 if(!o.noColander)L.push(['colander',o.cx||600,o.cy||350,95,{rot:o.crot||0}]);
 L.push(['basket',150,395,90],['plate',372,402,80]);
 return L;};
const fruitsIn=(dust,drops,dx=0,dy0=0)=>{const dy=dy0-22;const a=[['apple',570+dx,330+dy,48],['pomegranate',612+dx,328+dy,50],['pear',592+dx,312+dy,58],['grapes',640+dx,322+dy,56]];return a.concat(dust?[['dust',570+dx,315+dy,18],['dust',615+dx,312+dy,18],['dust',597+dx,290+dy,16]]:[]).concat(drops?[['drops',575+dx,318+dy,22],['drops',612+dx,315+dy,22],['drops',640+dx,300+dy,20]]:[]);};
const inBasket=(dust=1)=>[['apple',115,350,50],['pear',160,345,60],['pomegranate',200,352,52],['grapes',140,320,55]].concat(dust?[['dust',115,335,18],['dust',200,336,18],['dust',160,315,16]]:[]);
const plateFruits=(n,ghost)=>{const all=[['apple',346,386,48],['pomegranate',400,386,50],['pear',373,362,56],['grapes',373,318,50]];return all.slice(0,n).concat(ghost&&n<4?[[all[n][0],...all[n].slice(1,4),{alpha:.7,white:1}]]:[]);};
const F=[
 {t:'1. Бисмиллях', g:'нажать на кнопку', v:'«Начинаем! Бисмиллях!»', sp:[...wide(),...inBasket()], svg:button(390,150), over:[[P+'art/ui_speaker.png',390,200,100]], dot:[420,175]},
 {t:'2. Фрукты — под кран', g:'перетащить 4 фрукта в дуршлаг', v:'«Под кран!»', sp:[...wide(),['apple',115,350,50],['pomegranate',200,352,52],['grapes',140,320,55],['pear',330,215,60],['apple',590,335,48]], svg:arrow('M 190 290 Q 260 170 320 200')+head(320,200,20)+arrow('M 350 190 Q 480 120 570 270')+head(570,270,60), dot:[330,190]},
 {t:'3. Открой кран', g:'нажать на кран — вода смывает пыль', v:'«Открой кран!»', close:1, sp:[[D+'tap_open.png',530,245,150],[D+'sink.png',600,480,175],['colander',600,350,95],...fruitsIn(1,0)], svg:stream(599,250,310)+spark(700,250,.5), dot:[547,108]},
 {t:'4. Закрой кран — воду бережём', g:'нажать на кран', v:'«Закрой кран!»', close:1, sp:[[D+'tap.png',530,245,150],[D+'sink.png',600,480,175],['colander',600,350,95],...fruitsIn(0,1)], svg:spark(500,260,.6)+spark(690,255,.5), dot:[547,108]},
 {t:'5. Стряхни воду', g:'взять дуршлаг и потрясти', v:'«Трясём!»', close:1, sp:[[D+'tap.png',530,245,150],[D+'sink.png',600,480,175],['colander',600,300,95,{rot:-6}],...fruitsIn(0,1,0,-50)], svg:fall(600,308)+arrow('M 470 200 L 540 180 L 620 200 L 700 180')+head(700,180,-15), dot:[520,300]},
 {t:'6. На тарелку — по порядку', g:'перетащить; бледный фрукт показывает, куда', v:'«Ставим по порядку!»', sp:[...wide(),['pear',588,304,56],['grapes',622,304,50],...plateFruits(2,1)], svg:arrow('M 580 250 Q 480 170 390 300')+head(390,300,110), dot:[588,290]},
 {t:'7. Чистые! → Альхамдулиллях', g:'смотрит; нажать на кнопку', v:'«Чистые!» … «Альхамдулиллях!»', sp:[...wide(),...plateFruits(4)], svg:spark(300,280,.7)+spark(450,250,.6)+button(600,140), over:[[P+'art/ui_speaker.png',600,190,100]], dot:[630,165]},
 {t:'8. Наклейка в альбом', g:'смотрит', v:'«Гранат!»', sp:[['pomegranate',390,330,200]], svg:`<rect x="250" y="70" width="280" height="300" rx="30" fill="#fff" fill-opacity=".6" stroke="#fff" stroke-width="10"/>`+spark(240,80)+spark(560,90,.8)+arrow('M 540 250 Q 660 250 720 400')+head(720,400,70), under:1},
];
(async()=>{
 const wall=P+'cook/art/kitchen.png';
 const wm=await s(wall).metadata();
 const wideBg=await s(wall).resize(FW,FH,{fit:'cover'}).toBuffer();
 // the close-up background = the same wall, the wide frame's region x 300–900, y 70–408 (cover crop maths)
 const sc=Math.max(FW/wm.width,FH/wm.height),ox=(wm.width*sc-FW)/2,oy=(wm.height*sc-FH)/2;
 const wx=x=>Math.max(0,Math.min(wm.width,(x+ox)/sc)),wy=y=>Math.max(0,Math.min(wm.height,(y+oy)/sc));
 const x0=wx(600-390/K),x1=wx(600+390/K),y0=wy(85-20/K),y1=wy(85+420/K);
 const closeBg=await s(wall).extract({left:Math.round(x0),top:Math.round(y0),width:Math.round(x1-x0),height:Math.round(y1-y0)}).resize(FW,FH,{fit:'fill'}).toBuffer();
 const tiles=[];
 const place=async(L,[k,cx,bottom,h,o={}])=>{const file=PICK[k]?img(k):k;let b=await s(file).trim({threshold:1}).resize({height:Math.round(h)}).toBuffer();
   if(o.white){const {data,info}=await s(b).ensureAlpha().raw().toBuffer({resolveWithObject:true});for(let i=0;i<data.length;i+=4){data[i]=255-(255-data[i])*.45;data[i+1]=255-(255-data[i+1])*.45;data[i+2]=255-(255-data[i+2])*.45;data[i+3]=Math.round(data[i+3]*(o.alpha||1));}b=await s(data,{raw:info}).png().toBuffer();}
   else if(o.alpha){b=await s(b).ensureAlpha(o.alpha).toBuffer();}
   if(o.rot)b=await s(b).rotate(o.rot,{background:{r:0,g:0,b:0,alpha:0}}).toBuffer();
   const m=await s(b).metadata();L.push({input:b,left:Math.round(cx-m.width/2),top:Math.round(bottom-m.height)});};
 for(const f of F){
  // close-ups: the sink part of the wide frame, ×K: (x,y) → (390+(x-600)K, 20+(y-85)K)
  const L=[];
  if(f.under&&f.svg)L.push({input:svg(FW,FH,f.svg),left:0,top:0});
  for(const l of f.sp){const q=[...l];if(f.close){q[1]=390+(q[1]-600)*K;q[2]=20+(q[2]-85)*K;q[3]*=K;}await place(L,q);}
  if(f.svg&&!f.under){let body=f.svg;if(f.close)body=`<g transform="translate(${390-600*K} ${20-85*K}) scale(${K})">${body}</g>`;L.push({input:svg(FW,FH,body),left:0,top:0});}
  for(const [file,cx,bottom,h] of (f.over||[]))await place(L,[file,cx,bottom,h]);
  if(f.dot){let [x,y]=f.dot;if(f.close){x=390+(x-600)*K;y=20+(y-85)*K;}L.push({input:svg(FW,FH,`<circle cx="${x}" cy="${y}" r="40" fill="#fff" fill-opacity=".35"/><circle cx="${x}" cy="${y}" r="24" fill="#fff" stroke="#3a2a22" stroke-width="4" fill-opacity=".95"/>`),left:0,top:0});}
  for(const l of L){const m=await s(l.input).metadata();if(l.left<0||l.top<0||l.left+m.width>FW||l.top+m.height>FH){const x0=Math.max(0,-l.left),y0=Math.max(0,-l.top),w=Math.min(m.width-x0,FW-Math.max(0,l.left)),h=Math.min(m.height-y0,FH-Math.max(0,l.top));if(w<=0||h<=0){l.skip=1;continue;}l.input=await s(l.input).extract({left:x0,top:y0,width:w,height:h}).toBuffer();l.left=Math.max(0,l.left);l.top=Math.max(0,l.top);}}
  tiles.push(await s(f.close?closeBg:wideBg).composite(L.filter(l=>!l.skip)).png().toBuffer());
 }
 const C=4,PAD=40,CAP=120,W=PAD+C*(FW+PAD),rows=Math.ceil(F.length/C),H=130+rows*(FH+CAP+PAD);
 const esc=t=>t.replace(/&/g,'&amp;').replace(/</g,'&lt;');
 const out=[{input:svg(W,120,`<text x="${PAD}" y="62" font-family="Arial" font-size="50" font-weight="bold" fill="#2a4a6a">Моем: фрукты. Раскадровка</text><text x="${PAD}" y="104" font-family="Arial" font-size="27" fill="#5a7a8a">Белые точки со стрелкой — путь пальца. Белая точка — подсказка, где коснуться. Голос 1–3 слова. Фрукты, дуршлаг, корзинка, тарелка — уже из Flow; кран и раковина — из уровня «Посуда».</text>`),left:0,top:0}];
 F.forEach((f,i)=>{const x=PAD+(i%C)*(FW+PAD),y=130+Math.floor(i/C)*(FH+CAP+PAD);
  out.push({input:tiles[i],left:x,top:y});
  out.push({input:svg(FW,CAP,`<text x="0" y="40" font-family="Arial" font-size="32" font-weight="bold" fill="#3a2a22">${esc(f.t)}</text><text x="0" y="78" font-family="Arial" font-size="25" fill="#555">Палец: ${esc(f.g)}</text><text x="0" y="110" font-family="Arial" font-size="25" fill="#2a6a9a">Голос: ${esc(f.v)}</text>`),left:x,top:y+FH+8});});
 await s({create:{width:W,height:H,channels:4,background:'#EEF7FB'}}).composite(out).jpeg({quality:88}).toFile('Design/Games/wash/storyboard_fruits_v1.jpg');console.log(W,H);
})().catch(e=>{console.error(e);process.exit(1)});
