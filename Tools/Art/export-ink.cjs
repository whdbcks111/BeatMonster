"use strict";
// 런타임 UI Toolkit에서 쓰는 종이와 먹선 원화. 로고와 캐릭터는 저장소의 원본을 그대로 쓴다.
// node Tools/Art/export-ink.cjs [--out 경로] [--write]   Playwright와 CHROME_PATH는 export-rough와 같다.
const fs = require("node:fs"), path = require("node:path");
const {chromium} = require("playwright");
const dest = process.argv.indexOf("--out");
const root = dest < 0 ? "Assets/Resources/BeatArt/UI" : process.argv[dest + 1];

function stationery() {
  const ink="#121523", cream="#fff5d7", blue="#266cdf", red="#fa3647", gold="#ffce44";
  let g, state=130;
  const files = {};
  const jitter = () => ((state=(Math.imul(state,1664525)+1013904223)>>>0)/2147483648)-1;
  function draw(name,w,h,paint,scale=2) {
    const el=document.createElement("canvas");
    el.width=w*scale;el.height=h*scale;
    g=el.getContext("2d");g.scale(scale,scale);
    g.lineCap="round";g.lineJoin="round";
    paint(w,h);
    files[name]=el.toDataURL().split(",")[1];
  }
  function mark(d, fill, width=0, stroke=ink) {
    const p=new Path2D(d);
    if(fill){g.fillStyle=fill;g.fill(p);}
    if(width){g.lineWidth=width;g.strokeStyle=stroke;g.stroke(p);}
    return p;
  }
  function oval(x,y,rx,ry,c,a=0) {
    g.beginPath();g.ellipse(x,y,rx,ry,a,0,Math.PI*2);g.fillStyle=c;g.fill();
  }
  function pop(x,y,r,color) {
    g.save();g.translate(x,y);g.scale(r,r);
    mark("M0 -1 Q.1 -.05 .86 0 Q.08 .11 0 1 Q-.02 .1 -.88 0 Q-.11 -.12 0 -1Z",color);
    g.restore();
  }
  function hatch(x,y,n,len,c=ink,width=1.8) {
    for(let i=0;i<n;i++,x+=5.7)mark("M"+x+" "+(y+jitter())+" l"+(len*.61+jitter()*2)+" "+(-len+jitter()*3),null,width,c);
  }

  // 위에서부터 검, 연필, 조절 손잡이, 메트로놈, 문을 그린다.
  function icon(i) {
    if(i===0){
      mark("M-13 8 L15 -21 L25 -23 L24 -13 L-7 14Z","#fffef7",3);
      mark("M-7 11 L23 -19 L22 -14 L-8 14Z","#aacafb");
      mark("M-12 8 l-10 11 6 5 10 -11Z",red,3);
      mark("M-19 2 L-16 -1 L1 14 L-3 18Z",gold,3);
      pop(-19,-12,9,"#fff");
    } else if(i===1){
      mark("M-20 19 L-16 5 L9 -19 L20 -10 L-5 14Z",gold,3.1);
      mark("M-16 5 L-5 14 L-20 19Z",cream,2.6);
      mark("M-20 19 L-18 11 L-12 16Z",ink);
      mark("M6 -15 l6 -6 11 9 -6 7Z",red,2.9);
      mark("M-9 6 L7 -10",null,2,ink);
    }else if(i===2){
      mark("M-21 -12L22 -11 M-21 0L21 1 M-22 13L20 12",null,3.6);
      for(const [x,y,c] of [[10,-11,blue],[-10,0,red],[3,13,gold]]){
        oval(x,y,6.8,6.6,ink);oval(x-.3,y-.2,4.3,4.3,c);
      }
    }else if(i===3){
      mark("M-17 17 L-5 -20 L7 -20 L19 17Z",blue,3.2);
      mark("M-6 4 L-2 -16 L4 -16 L8 4Z",cream);
      mark("M0 7 L16 -14",null,3.6);
      mark("M8 -10 l8 6 3 -5 -8 -5Z",gold,2.4);
      mark("M-13 10L15 10",null,2.2);
    }else{
      mark("M-18 18 L-18 -18 L4 -18 L5 18Z","#fff",3.1);
      mark("M-18 18 L-18 -18 L-4 -14 L-3 22Z","#ce9265",3.1);
      mark("M1 -4 L12 -4 L12 -10 L24 1 L12 12 L12 6 L1 6Z",red,2.5);
      oval(-9,2,1.8,1.8,ink);
    }
  }
  for(let i=0;i<5;i++){
    draw(["Play","Edit","Settings","Sync","Exit"][i],420,96,(w,h)=>{
      const path="M19 "+(10+jitter()*4)+" Q112 "+(6+jitter()*4)+" 192 7 L314 6 L403 "+(8+jitter()*3)+
        " Q411 28 408 48 L410 74 Q255 "+(84+jitter()*4)+" 163 81 L10 83 Q16 49 15 36Z";
      g.save();g.translate(3.6,5);mark(path,ink,4.2);g.restore();
      const shape=mark(path,i===0?gold:cream,4.2);
      g.save();g.clip(shape);
      mark("M1 25 L151 10 L342 8 L420 12 L1 0Z","#ffffffa0");
      mark("M1 72 Q206 82 424 65 L420 91 L1 99Z",i===0?"#ed8620":"#edcb8e");
      mark("M30 15 Q54 12 108 13",null,3.1,"#fffdf1");
      hatch(369,73,5,13,"#31201aa0",1.4);
      g.restore();
      g.strokeStyle=ink;g.lineWidth=3;g.stroke(shape);
      g.save();g.translate(62,45);
      if(i===0)g.scale(1.19,1.19);
      icon(i);g.restore();
      if(i===0){
        mark("M336 32 L359 44 L335 58 L341 45Z",red,3.5);
        pop(381,26,11,"white");
      }
    });
  }
  // 버튼의 상태가 바뀌어도 테두리는 같은 자리에 둔다.
  for(const [name,face,edge] of [["Slip","#fffcf1","#edd8b9"],["Chosen",gold,"#ed9039"],["Blue",blue,"#1a4183"]]){
    draw(name,320,64,()=>{
      const outline="M8 5 Q101 3 174 5 L312 4 L315 18 L312 57 Q245 58 180 57 L6 58 L5 42Z";
      g.save();g.translate(1,2.4);mark(outline,ink,3.1);g.restore();
      const p=mark(outline,face);
      g.save();g.clip(p);
      mark("M0 49 Q170 56 324 47 L320 60 L0 64Z",edge);
      mark("M11 10 L93 8",null,1.8,"#ffffffab");
      g.restore();g.strokeStyle=ink;g.lineWidth=2.7;g.stroke(p);
    });
  }
  for(const [name,face] of [["Page",cream],["Stamp",gold]]){
    draw(name,72,68,()=>{
      const outline="M9 5 L63 3 L66 58 L7 61 L5 43Z";
      g.save();g.translate(1,3);mark(outline,ink,3.2);g.restore();
      mark(outline,face,3.4);mark("M13 10L42 9",null,2.5,"#fff");
      hatch(48,55,3,6,"#845f42",1.3);
    });
  }
  draw("Sheet",880,690,()=>{
    const outline="M23 14 Q156 6 319 13 L578 10 L772 12 Q810 8 859 13 L858 151 Q862 315 857 442 L862 622 L821 668 L574 669 Q392 664 197 671 L17 668 Q22 548 18 414 L19 203 L15 141Z";
    g.save();g.translate(7,8);mark(outline,ink,7.6);g.restore();
    mark(outline,"#fff5da",6.2);
    mark("M23 20 L851 17 L849 23 L34 32 L27 395Z","#fffef9");
    mark("M21 661 L24 642 Q407 664 820 641 L843 621 Q857 342 850 62 L858 623 L818 666Z","#f0ce91");
    mark("M819 666 L815 619 L859 622Z","#ffe2a8",4.5);
    mark("M37 49 L37 131 M41 36 L192 32 M844 70 L845 182",null,1.9,"#d79c57");
    hatch(28,655,9,16,"#bb875b",1.8);
    hatch(797,35,7,13,"#bb875b",1.8);
    mark("M65 10 L68 60 L82 49 L98 61 L97 10Z",red,4);
    mark("M73 16 L75 42",null,2.5,"#ffb686");
  },1.5);
  draw("Brush",480,72,()=>{
    mark("M6 12 L30 14 Q94 2 215 8 L432 5 L424 8 L476 10 L465 18 L473 27 L464 40 L475 40 L461 53 L469 61 Q285 68 113 64 L16 69 L28 60 L4 61 L13 53 L6 44 L18 39 L5 27 L28 19Z",ink);
    mark("M33 8 L158 5 M246 66 L440 62 M434 17 L451 16",null,2.2,ink);
    hatch(422,60,5,9,"#fff3cc67",1.3);
  });
  draw("Health",900,26,()=>{
    mark("M4 4 Q155 2 346 4 L898 3 L892 22 Q576 24 430 22 L9 23Z",ink,2.5);
    mark("M16 7 L885 6 L882 18 L21 19Z","#4b2630");
  });
  draw("Track",1440,810,(w,h)=>{
    g.fillStyle="#244d81";g.fillRect(0,0,w,h);
    for(let j=0;j<2;j++){
      g.save();g.translate(0,j?565:10);
      for(let i=0;i<5;i++){
        g.translate(0,33);
        mark("M-20 136 Q207 -20 414 41 T823 110 T1480 2",null,3,"#8bc5f04d");
      }
      g.restore();
    }
    for(const [x,y,s] of [[99,220,1.3],[182,150,.9],[1237,687,.72],[1333,632,1.12],[1298,128,.76],[151,722,.88]]){
      g.save();g.translate(x,y);g.rotate(.25);g.scale(s,s);
      oval(0,0,22,16,"#c2dcff84",-.63);
      mark("M14 -5L14 -84Q54 -48 32 -28Q38 -51 21 -56L21 -5Z","#c2dcff84");
      g.restore();
    }
    for(let j=0;j<70;j++)pop(w*(jitter()+1)*.5,h*(jitter()+1)*.5,5+3*jitter(),"#cbe1f873");
  },1);
  // 채운 하트와 다 쓴 하트의 외곽선은 같다. 작은 화면에서도 광택과 갈라진 선으로 구분한다.
  for(const full of [true,false]){
    draw(full ? "Heart" : "HeartEmpty",48,46,()=>{
      const outline="M23.6 40.6 C16 34.3 4 25 4.4 15.3 C4.1 4.3 16 1.1 23.1 10.8 C29.9 0 43.2 3 43.5 14.2 Q45 25.1 23.6 40.6Z";
      g.save();g.translate(.7,1.4);mark(outline,ink,5.1);g.restore();
      mark(outline,cream,4.7,cream);
      mark(outline,full?"#ff414e":"#363142",3.25);
      if(full){
        mark("M7 19 Q10 23.8 15 26.2 Q31 31.3 41.7 14.8 C41.5 23 31 32.1 23.6 38.5 Q11.2 28.8 7 19Z","#c5183a");
        mark("M9.4 15 C10.3 9.7 14.2 9 17 11.6 M28.6 11.3 Q32.1 7.2 36.6 9.4",null,3,"#fff6cd");
        oval(10.7,20,1.2,1.7,"#ffcc96",-.44);
        mark("M18.6 30.6 L21.1 28.3 M22.4 33.7 L25.1 30.5",null,1.55,"#8d1631");
      }else{
        mark("M7 19 C5 6.7 15 3.1 22 12.3 Q10.7 6.1 7 19 M25.3 12.1 C31 2.2 42 6.7 41.6 15.6 Q37.6 5.5 25.3 12.1",ink);
        mark("M23.4 12.7 L27.2 18.6 L20.2 22.5 L24 29.6 L22.9 35.2",null,2.5,"#c1ac9f");
      }
    });
  }
  draw("Checkpoint",64,104,()=>{
    mark("M52 14 L55 99 L49 99 L47 14Z","#e5a454",3);
    mark("M49 3 L56 10 L50 17 L43 11Z",gold,3);
    mark("M47 17 Q32 13 22 19 Q14 22 4 18 L12 31 L4 47 Q15 50 25 45 Q35 41 48 45Z",gold,3.4);
    mark("M9 44 Q18 44 32 38 L46 39 L46 43 Q31 40 22 45 L9 46Z","#f1942f");
    mark("M31 26 C22 17 14 31 31 39 C48 27 38 17 31 26Z",red,2.4);
    mark("M24 28 Q25 25 27 26",null,1.9,cream);
    mark("M41 98 L48 91 L56 92 L61 99Z","#e6ba79",2.8);
    mark("M49 51 L49 60",null,1.4,cream);
  },4);
  return files;
}

(async()=>{
  const browser=await chromium.launch({executablePath:process.env.CHROME_PATH || undefined});
  try{
    const page=await browser.newPage();
    const art=await page.evaluate(stationery);
    fs.mkdirSync(root,{recursive:true});
    for(const [name,bytes] of Object.entries(art)){
      const file=path.join(root,name+".png");
      if(process.argv.includes("--write") || !fs.existsSync(file))fs.writeFileSync(file,Buffer.from(bytes,"base64"));
    }
    console.log(Object.keys(art).length+"장 확인");
  }finally{await browser.close();}
})().catch(error=>{console.error(error);process.exitCode=1;});
