// centre the heads and add headroom above for the mask
const sharp=require('C:/Users/1/AppData/Roaming/npm/node_modules/sharp');
async function go(n,cx,size,up){const L=200;const b=await sharp('variants/'+n+'.jpg').extend({top:up,left:L,right:L,extendWith:'copy'}).png().toBuffer();
await sharp(b).extract({left:Math.round(cx-size/2)+L,top:0,width:size,height:size}).resize(1100).png().toFile(n+'_sq.png');}
(async()=>{await go('girl_2',809,1500,300);await go('boy_3',684,1440,170);})();
// tall photos: width kept, headroom added on top, cut to the arch's proportions
async function tall(n,up,ratio,x0=0,w0=1){const m=await sharp('variants/'+n+'.jpg').metadata();const b=await sharp('variants/'+n+'.jpg').extend({top:up,extendWith:'copy'}).png().toBuffer();
const w=Math.round(m.width*w0),h=Math.min(Math.round(w/ratio),m.height+up);await sharp(b).extract({left:Math.round(m.width*x0),top:0,width:w,height:h}).png().toFile(n+'_tall.png');console.log(n,m.width,m.height,w,h);}
(async()=>{await tall('hero_2',170,860/1050);await tall('meal_8',260,880/940,0,1);await tall('bed_2',200,840/1050);})();
