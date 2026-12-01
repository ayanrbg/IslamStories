const sharp=require('C:/Users/1/AppData/Roaming/npm/node_modules/sharp');const [,,V,S]=process.argv;
async function go(n,cx,w,y0){const h=Math.round(w*540/800),L=600,U=420;const a=await sharp(V+'/'+n+'.jpg').extend({left:L,right:L,extendWith:'mirror'}).png().toBuffer();
const b=await sharp(a).extend({top:U,extendWith:'copy'}).png().toBuffer();
await sharp(b).extract({left:Math.round(cx-w/2)+L,top:y0+U,width:w,height:h}).resize(1600,1080).png().toFile(S+'/cam_'+n+'.png');}
(async()=>{await go('girl_2',700,2140,-400);await go('boy_3',890,2000,-60);})();
