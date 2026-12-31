"use strict";

// 전투 그림과 아래 비교표는 같은 그리기 함수를 쓴다. 단위는 폭 950인 전투 화면의 픽셀이다.
function paint(g,d,fill,stroke=null,width=1.6) {
  const path = new Path2D(d);
  if (fill) { g.fillStyle=fill; g.fill(path); }
  if (stroke) { g.lineWidth=width; g.strokeStyle=stroke; g.stroke(path); }
}
function oval(g,x,y,rx,ry,color,tilt=0) {
  g.fillStyle=color;
  g.beginPath();g.ellipse(x,y,rx,ry,tilt,0,Math.PI*2);g.fill();
}

// Unity의 알파 경계 조명을 Canvas에서 근사한다. 원본 스프라이트 위에 색을 입혀
// file://로 문서를 열어도 픽셀을 읽거나 새 그림을 내려받을 필요가 없다.
const spriteFrames={
  SlimeBall:[.285,.28,.44,.43], SlimeArrow:[.06,.164,.621,.65],
  MiniMushroomWarrior:[.315,0,.61,.88], MushroomPoison:[.195,.27,.68,.46],
  Stone:[.134,.154,.731,.702], Flower:[.08,.1,.84,.8]
};
const spriteCache=new Map();
function inkLayer(name,role) {
  const key=name+"/"+role;
  if(spriteCache.has(key))return spriteCache.get(key);
  const img=picture("Note/"+name);
  if(!img.naturalWidth)return;
  const full=role==="blade";
  const [x,y,w,h]=full?[0,0,1,1]:spriteFrames[name];
  const width=full?200:role==="cut"?36:role==="knot"?35:48;
  const height=width*img.naturalHeight*h/(w*img.naturalWidth),pad=17,res=3;
  function layer() {
    const c=document.createElement("canvas");
    c.width=Math.ceil((width+2*pad)*res);c.height=Math.ceil((height+2*pad)*res);
    const ctx=c.getContext("2d");
    ctx.scale(res,res);ctx.translate(pad,pad);
    return ctx;
  }
  const base=layer(),edge=layer(),light=layer(),body=layer();
  base.drawImage(img,x*img.naturalWidth,(1-y-h)*img.naturalHeight,w*img.naturalWidth,h*img.naturalHeight,0,0,width,height);
  const warm=role==="cut",color=warm?"#ff8a28":"#53edff",r=warm?1.65:role==="knot"?2.28:3.58;
  const stamp=(dst,src,a=0,b=0)=>dst.drawImage(src.canvas,-pad+a,-pad+b,src.canvas.width/res,src.canvas.height/res);
  function flood(ctx,c) {
    ctx.globalCompositeOperation="source-in";ctx.fillStyle=c;
    ctx.fillRect(-pad,-pad,width+pad*2,height+pad*2);ctx.globalCompositeOperation="source-over";
  }
  function ring(ctx,d) {
    for(let i=0;i<16;i++)stamp(ctx,base,d*Math.cos(i*Math.PI/8),d*Math.sin(i*Math.PI/8));
  }
  if(role!=="back") {
    ring(edge,r*1.82);flood(edge,"rgba(11,32,51,.69)");
    ring(light,r);flood(light,color);stamp(edge,light);
    edge.globalCompositeOperation="destination-out";stamp(edge,base);edge.globalCompositeOperation="source-over";
  }
  stamp(body,base);
  if(!warm&&role!=="back"){
    body.globalCompositeOperation="source-atop";body.fillStyle="rgba(81,215,248,.19)";body.fillRect(0,0,width,height);
    body.globalCompositeOperation="source-over";
  }
  const out={base:base.canvas,body:body.canvas,edge:edge.canvas,pad,width,height,color,res};
  spriteCache.set(key,out);return out;
}
function ink(g,name,role,phase,cut=0) {
  const layer=inkLayer(name,role);if(!layer)return;
  const {base,body,edge,pad,width,height,color,res}=layer;
  const a=-width/2-pad,b=-height/2-pad,w=base.width/res,h=base.height/res;
  const glow=el("shine").checked&&role!=="back";
  const draw=(img)=>g.drawImage(img,a,b,w,h);
  if(!glow) {draw(base);return;}
  g.save();
  g.shadowBlur=role==="cut"?8:12;g.shadowColor=color;draw(edge);
  g.shadowBlur=0;draw(body);g.restore();
  const fx=layer.shine??=document.createElement("canvas");
  if(fx.width!==base.width||fx.height!==base.height){fx.width=base.width;fx.height=base.height;}
  const ctx=fx.getContext("2d");
  ctx.globalCompositeOperation="copy";ctx.drawImage(base,0,0);ctx.globalCompositeOperation="source-in";
  const hold=role==="blade"||role==="knot";
  const t=(phase*(role==="cut"?.71:-1)%1+1)%1;
  const x=(.18+t*.66)*fx.width;
  const d=hold?fx.width*.19:fx.width*.36;
  const band=ctx.createLinearGradient(x-d,fx.height*.83,x+d,fx.height*.17);
  for(const stop of hold?[0,.25,.5,.75,1]:[0,.5,1]){
    if(stop===.5||hold&&stop>0&&stop<1){
      band.addColorStop(stop-.09,"#ffffff00");band.addColorStop(stop,role==="cut"?"#ffe39cc4":"#b7f7ffab");
      band.addColorStop(stop+.09,"#ffffff00");
    } else band.addColorStop(stop,"#ffffff00");
  }
  ctx.fillStyle=band;ctx.fillRect(0,0,fx.width,fx.height);draw(fx);
}
function cuttable(g,kind,x,y,s,clock,cut=0) {
  const swell=1+.038*Math.cos(clock*2*Math.PI);
  g.save();g.translate(x,y);g.scale(s*swell,s/swell);
  if(!cut)ink(g,art[kind][1],"cut",clock);
  else for(const side of [-1,1]) {
    g.save();g.rotate(-.65);g.translate(0,side*cut*26);g.rotate(cut*side*.6);
    g.beginPath();g.rect(-60,side===1?0:-60,120,60);g.clip();
    g.rotate(.65);ink(g,art[kind][1],"cut",clock);
    g.rotate(-.65);line(g,-14,0,14,0,"#fffde0",2);g.restore();
  }
  g.restore();
}

function dart(g,kind,x,y,s,tilt=0,reflected=false) {
  g.save();g.translate(x,y);g.scale(reflected?-s:s,s);g.rotate(tilt);
  const same=el("sameSkin").checked;
  ink(g,art[kind][same?1:2],reflected?"back":"guard",beat);
  g.restore();
}

function greatsword(g,x,y,s,progress,tilt=0) {
  g.save();g.translate(x,y);g.rotate(tilt);g.scale(s,s);
  g.save();g.translate(48*.39,-6*.39);ink(g,"MiniMushroomWarrior","blade",beat);g.restore();
  g.scale(.39,.39);g.translate(-208,-134);
  line(g,171,38,251,177,"#fffde2",5);
  for (const [j,[px,py,rx,ry,a]] of [[294,84,19,12,-.47],[376,40,15,9,0],[414,86,16,11,.42]].entries()) {
    const left=clamp((1-progress)*3-j);
    oval(g,px,py,rx+2,ry+2,"#172737",a);
    if (left>0) oval(g,px,py,rx*left,ry*left,"#ffdb5b",a);
  }
  g.restore();
}

function linkedBody(g,stone,segments,count,s,clock) {
  const knot=stone?"Stone":"SlimeBall";
  g.save();g.lineCap="round";
  for(let i=1;i<segments.length;i++) {
    const a=segments[i-1], b=segments[i];
    line(g,a.xx,a.yy,b.xx,b.yy,stone?"#403625":"#173626",s*(stone?14:29));
    line(g,a.xx,a.yy,b.xx,b.yy,stone?"#bf9860":"#62c786",s*(stone?8:24));
    if (!stone) line(g,a.xx,a.yy-6*s,b.xx,b.yy-6*s,"#acfab9",3*s);
  }
  for (const {xx,yy,i} of segments) {
    const size=(i===count?1.25:i<0?.86:1);
    g.save();g.translate(xx,yy);g.scale(s,s);g.rotate(Math.sin(i*2+clock)*.38);
    g.scale(size,size);ink(g,knot,"knot",clock);
    if (i===count) {
      if(stone) {
        paint(g,"M-17 -16 Q-8 -24 2 -24 L12 20 L-5 23Z","#d6a451","#312717",2.2);
        line(g,-10,-18,0,21,"#ffdc7a",3);
        oval(g,-1,2,3,3,"#835120");
      } else {
        oval(g,0,-2,9,10,"#e5ff9a");
        oval(g,-4,-7,4,3,"#fffde2");
      }
    }
    g.restore();
  }
  g.restore();
}
