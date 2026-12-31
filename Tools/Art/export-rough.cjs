"use strict";
// 저장소 루트에서 node Tools/Art/export-rough.cjs --write 로 생성한다.
// Canvas에서 뼈대와 배경 타일을 직접 그린다. 기존 프레임은 --write 일 때만 교체한다.
const {chromium}=require("playwright");
const fs=require("node:fs"),path=require("node:path");
const output=process.argv.indexOf("--out");
const target=output<0?"Assets/Resources/BeatArt":process.argv[output+1];
async function exportFrames() {
  const browser=await chromium.launch({executablePath:process.env.CHROME_PATH || undefined});
  try {
    const page=await browser.newPage();
    await page.addScriptTag({path:"docs/design/rough-motion.js"});
    const files=await page.evaluate(()=>{
      const files={};
      function draw(name,w,h,paint) {
        const canvas=document.createElement("canvas");
        canvas.width=w;canvas.height=h;
        const g=canvas.getContext("2d");g.fillStyle="#fff";g.strokeStyle="#fff";
        paint(g,w,h);files[name]=canvas.toDataURL("image/png").split(",")[1];
      }
      for(const [name,count] of Object.entries(motionFrames)) for(let i=0;i<count;i++) {
        draw("Poses/"+name+i.toString().padStart(2,"0"),768,640,g=>{
          g.scale(4,4);g.translate(135,148);roughPose(g,name,i);
        });
      }
      function ellipse(g,x,y,rx,ry,a=0) {
        g.beginPath();g.ellipse(x,y,rx,ry,a,0,Math.PI*2);g.fill();
      }
      function polygon(g,points) {
        g.beginPath();for(const p of points)g.lineTo(...p);g.closePath();g.fill();
      }
      draw("Dot",64,64,g=>ellipse(g,32,32,32,32));
      draw("Block",4,4,g=>g.fillRect(0,0,4,4));
      draw("Flare",128,128,g=>{
        const grad=g.createRadialGradient(64,64,0,64,64,64);
        for(const [at,a] of [[0,1],[.24,.69],[.5,.3],[.8,.055],[1,0]])grad.addColorStop(at,"rgba(255,255,255,"+a+")");
        g.fillStyle=grad;g.fillRect(0,0,128,128);
      });
      draw("SlashArc",512,512,g=>{
        g.beginPath();g.moveTo(32,12);g.bezierCurveTo(480,26,562,371,383,502);
        g.bezierCurveTo(466,308,413,94,32,12);g.fill();
        g.globalAlpha=.56;g.beginPath();g.moveTo(199,16);g.quadraticCurveTo(528,94,489,346);
        g.quadraticCurveTo(501,110,199,16);g.fill();
      });
      let state=3988;
      const rand=()=>((state=Math.imul(state,1664525)+1013904223)>>>0)/4294967296;
      function tile(name,h,paint) {
        draw(name,1536,h,(g,w,h)=>{
          const seed=state;
          for(const shift of [-w,0,w]){
            state=seed;g.save();g.translate(shift,0);paint(g,w,h);g.restore();
          }
        });
      }
      tile("Ridge",352,(g,w,h)=>{
        for(let j=0;j<8;j++) {
          const x=j*w/8, y=50+140*rand(), slope=110+200*rand();
          g.beginPath();g.moveTo(x-slope*1.72,h);g.bezierCurveTo(x-.58*slope,h-48,x-.44*slope,y,x,y);
          g.bezierCurveTo(x+.66*slope,y,x+slope,h-22,x+1.55*slope,h);g.fill();
        }
      });
      tile("Woods",246,(g,w,h)=>{
        g.fillRect(0,h-19,w,19);
        for(let i=0;i<21;i++){
          const x=i*w/21, height=60+157*rand(), t=h-height;
          ellipse(g,x,h+7,110,height*.32);
          g.fillRect(x-4,t+19,10,height);
          if(rand()>.45) {
            for(let k=0;k<3;k++){
              const r=(k+1)*10+9;
              polygon(g,[[x,t+height*.14*k],[x-r,t+height*(.48+.13*k)],[x+r,t+height*(.5+.13*k)]]);
            }
          } else {
            ellipse(g,x,t+.34*height,height*.19,height*.34);
            ellipse(g,x+height*.14,t+.48*height,height*.12,height*.2,.3);
            ellipse(g,x-height*.132,t+.43*height,height*.12,height*.2,-.37);
          }
        }
      });
      tile("Leaves",158,(g,w,h)=>{
        g.fillRect(0,h-26,w,26);
        for(let i=0;i<64;i++) {
          const x=i*w/64,y=h-32-43*rand();
          ellipse(g,x,y+52,71,57);
          for(let k=0;k<3;k++)ellipse(g,x+14*k-13,y+2,9+7*rand(),16+34*rand(),1.6*rand()-.8);
        }
      });
      function line(g,p,q,width,color) {
        g.lineWidth=width;g.strokeStyle=color;g.beginPath();g.moveTo(...p);g.lineTo(...q);g.stroke();
      }
      function grad(g,w,h,colors) {
        const sky=g.createLinearGradient(0,0,0,h);
        for(const [pos,color] of colors)sky.addColorStop(pos,color);
        g.fillStyle=sky;g.fillRect(0,0,w,h);
      }
      draw("SkyFade",8,512,(g,w,h)=>grad(g,w,h,[[0,"#fff"],[1,"rgba(255,255,255,0)"]]));
      draw("Wheel",512,512,g=>{
        g.translate(256,256);
        for(const r of [58,182,202]) {
          g.lineWidth=r===182?5:12;g.beginPath();g.arc(0,0,r,0,Math.PI*2);g.stroke();
        }
        for(let i=0;i<12;i++){
          g.rotate(Math.PI/6);
          line(g,[0,0],[0,204],6,"white");
          line(g,[0,180],[99,177],5,"white");
          g.fillStyle="#fff";ellipse(g,0,214,17,21);
        }
        ellipse(g,0,0,32,32);
      });
      draw("Gear",512,512,g=>{
        g.translate(256,256);
        for(let i=0;i<18;i++) {
          g.rotate(Math.PI/9);
          polygon(g,[[-21,204],[-17,248],[17,248],[21,204]]);
          if(i%3===0)polygon(g,[[-21,10],[-12,195],[12,195],[21,10]]);
        }
        for(const [r,size] of [[190,50],[42,44],[160,4]]){
          g.lineWidth=size;g.beginPath();g.arc(0,0,r,0,Math.PI*2);g.stroke();
        }
      });
      tile("Carnival",390,(g,w,h)=>{
        const colors=["#c76267","#ecc186","#68a4a3","#db816b"];
        for(let i=0;i<10;i++){
          const x=i*w/10,top=65+rand()*143,wide=77+rand()*48;
          const base=top+116,c=colors[i%4];
          g.fillStyle="#785269";g.fillRect(x-2,top-50,4,74);
          g.fillStyle=c;polygon(g,[[x-1,top-50],[x+57,top-42],[x,top-24]]);
          g.fillStyle="#fbdeb0";g.fillRect(x-wide*.86,base,wide*1.72,h-base);
          g.fillStyle="#594964";polygon(g,[[x,base-8],[x-wide*.41,h],[x+wide*.41,h]]);
          g.fillStyle="#75405266";g.fillRect(x-wide*.86,base,wide*1.72,21);
          for(let j=0;j<6;j++) {
            const l=x-wide+j*wide/3,r=l+wide/3;
            g.fillStyle=j%2===0?c:"#fff1c4";
            g.beginPath();g.moveTo(x,top);g.quadraticCurveTo(x+(l-x)*.58,top+93,l,base);
            g.quadraticCurveTo(l+wide/6,base+28,r,base);
            g.quadraticCurveTo(x+(r-x)*.58,top+93,x,top);g.fill();
          }
        }
      });
      tile("Pennants",204,(g,w,h)=>{
        for(let j=0;j<2;j++) {
          const y=x=>16+Math.sin(x*Math.PI/768)*112;
          for(let x=0;x<768;x+=48) {
            const off=j*768+x;
            line(g,[off,y(x)],[off+48,y(x+48)],4,"#684661");
            g.fillStyle=["#ee7664","#ffdb73","#6ec0bc","#fff1c7"][(x/48+j)%4];
            polygon(g,[[off+6,y(x+6)],[off+34,y(x+24)+44],[off+42,y(x+42)]]);
          }
        }
      });
      tile("Daisies",158,(g,w,h)=>{
        for(let i=0;i<61;i++) {
          const x=rand()*w,y=13+rand()*117,r=3+rand()*5;
          line(g,[x,y],[x-9,h],4,"#37664e");
          g.fillStyle=i%4?"#fff6cf":"#f8a191";
          for(let j=0;j<5;j++)ellipse(g,x+Math.cos(j*1.257)*r,y+Math.sin(j*1.257)*r,r*.65,r*.73);
          g.fillStyle="#efa540";ellipse(g,x,y,r*.62,r*.62);
        }
      });
      tile("Furnace",480,(g,w,h)=>{
        for(let j=0;j<3;j++){
          const x=j*512;
          for(let i=0;i<3;i++){
            const top=52+rand()*130,px=x+i*63;
            g.fillStyle="#613d51";g.fillRect(px-20,top,41,h);
            g.fillStyle="#432c48";g.fillRect(px-24,top,49,12);
            g.fillStyle="#ca765e";for(let k=0;k<3;k++)g.fillRect(px-20,top+26+k*30,41,13);
          }
          g.strokeStyle="#714450";g.lineWidth=19;g.beginPath();g.moveTo(x+60,330);
          g.bezierCurveTo(x+56,134,x+247,117,x+328,340);g.stroke();
          for(let i=0;i<4;i++) {
            const y=280+rand()*70,px=x-16+i*128;
            g.fillStyle=i%2?"#63344b":"#50324b";
            polygon(g,[[px,y],[px+128,y-85],[px+128,h],[px,h]]);
            for(let k=0;k<6;k++){
              g.fillStyle=k%3===2?"#a85955":"#ffb666";
              g.fillRect(px+15+k*17,y+17,10,26);g.fillRect(px+15+k*17,y+51,10,18);
            }
          }
        }
      });
      tile("Bridge",154,(g,w,h)=>{
        g.fillStyle="#3b2d42";g.fillRect(0,20,w,24);g.fillRect(0,46,w,10);
        g.fillStyle="#ae7756";g.fillRect(0,20,w,4);
        for(let x=0;x<w;x+=96){
          g.fillStyle="#372940";g.fillRect(x-9,13,18,142);
          line(g,[x,47],[x+96,146],12,"#372940");
          line(g,[x,146],[x+96,47],12,"#372940");
          g.fillStyle="#d4945a";ellipse(g,x,29,4,4);
        }
      });
      tile("Road",242,(g,w,h)=>{
        grad(g,w,h,[[0,"#9a8d99"],[.4,"#635369"],[1,"#423f53"]]);
        for(let j=0;j<4;j++)for(let i=0;i<12;i++) {
          const x=i*128+j%2*64,y=12+j*56;
          g.fillStyle="#32293860";g.fillRect(x,y+4,126,55);
          g.fillStyle="rgba(219,201,193,"+(.24+rand()*.2)+")";g.fillRect(x,y,125,50);
          g.fillStyle="#ffe4bc65";g.fillRect(x+2,y+1,118,3);
          for(let k=0;k<4;k++)g.fillRect(x+8+rand()*75,y+12+rand()*31,7+rand()*28,2);
        }
        g.fillStyle="#40334b";g.fillRect(0,0,w,10);
        g.fillStyle="#ffd393";g.fillRect(0,3,w,5);
      });
      tile("Turrets",560,(g,w,h)=>{
        for(let i=0;i<15;i++){
          const x=i*w/15,y=h-(97+Math.sin(i*2.7)*66+rand()*142),r=50+rand()*28;
          g.fillStyle="#393359";g.fillRect(x-r,y,2*r+4,h-y);
          g.fillStyle="#31294c";
          const tip=y-r*(1+rand()*1.2);
          polygon(g,[[x-r-7,y+5],[x,tip],[x+r+7,y+5]]);
          g.fillRect(x-2,tip-35,4,47);
          g.fillStyle="#a57068";polygon(g,[[x-r-7,y+5],[x,tip],[x-r*.74,y+5]]);
          for(let j=-1;j<=1;j++) {
            g.fillStyle=rand()<.44?"#ffc37a":"#231e41";
            const px=x+r*.54*j;
            g.fillRect(px-6,y+30,12,32);ellipse(g,px,y+30,6,12);
            g.fillRect(px-6,y+98,12,28);
          }
        }
      });
      draw("ClockFace",512,512,g=>{
        g.translate(256,256);
        for(const [r,c] of [[254,"#251b3f"],[242,"#eac17c"],[233,"#815265"],[217,"#392646"],[202,"#f7cc93"],
                           [158,"#86516a"],[153,"#ffc978"],[126,"#eca16b"]]){
          g.fillStyle=c;ellipse(g,0,0,r,r);
        }
        for(let i=0;i<60;i++) {
          g.rotate(Math.PI/30);
          g.fillStyle="#52344c";g.fillRect(-4,-197,8,i%5?13:36);
          if(i%5===0) {ellipse(g,0,-144,5,5);line(g,[0,-116],[60,-104],5,"#ffdd9d");}
        }
      });
      tile("Shimmer",220,(g,w,h)=>{
        for(let i=0;i<108;i++){
          g.fillStyle="rgba(255,255,255,"+(.06+rand()*.35)+")";
          ellipse(g,w*rand(),rand()*h,8+rand()*92,1+rand()*2.6);
        }
      });
      tile("Stars",640,(g,w,h)=>{
        for(let i=0;i<167;i++){
          const x=w*rand(),y=h*rand(),r=1+rand()*2;
          g.fillStyle="rgba(255,255,255,"+(.22+rand()*.69)+")";
          ellipse(g,x,y,r,r);
          if(i%16===0){ellipse(g,x,y,r*.35,r*4);ellipse(g,x,y,r*3.9,r*.39);}
        }
      });
      return files;
    });
    for(const [name,data] of Object.entries(files)){
      const file=path.join(target,name+".png");
      if(!process.argv.includes("--write")&&fs.existsSync(file))continue;
      fs.mkdirSync(path.dirname(file),{recursive:true});fs.writeFileSync(file,Buffer.from(data,"base64"));
    }
    console.log(Object.keys(files).length+" textures");
  } finally { await browser.close(); }
}
exportFrames().catch(e=>{console.error(e);process.exitCode=1});
