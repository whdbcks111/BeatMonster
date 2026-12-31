"use strict";

// 박에서 발의 진행량을 구한다. 맞대는 동안은 땅과 발이 함께 멈춘다.
function travel() {
  return el("run").checked ? beat-level.start-(mode==="hold"?clamp(beat-startHold,0,endHold-startHold):0) : 0;
}
function landscape(g,w,h,floor,s,zoom) {
  const distance=travel()*90*s;
  const scrolling=el("camera").checked;
  const far=scrolling ? distance : 0;
  g.fillStyle="#aad6ec";g.fillRect(0,0,w,h);
  const tw=Math.max(w,2*h)*(1+zoom);
  const delta=far*.05%tw;
  for(let j=0;j<2;j++) sprite(g,sky,j*tw-delta,(h-tw*.5)*.57,tw,tw*.5);
  g.fillStyle="#d9f6ff4d";g.fillRect(0,0,w,h);
  for(const [speed,step,height,color] of [[.17,245,65,"#89bfc1"],[.32,169,40,"#76ad96"],[.55,52,14,"#55966d"]]) {
    const gap=step*s*(1+zoom), d=far*speed;
    for(let j=Math.floor(d/gap)-2;j<=(w+d)/gap+2;j++) {
      const x=j*gap-d, y=floor-s*height*(1.1+.21*Math.sin(j*6.9))*(1+zoom);
      g.fillStyle=color;
      g.beginPath();g.moveTo(x-gap*1.4,floor);g.bezierCurveTo(x-gap*.35,y,x+gap*.24,y,x+gap*1.4,floor);g.fill();
      if(speed===.32) {
        g.save();g.translate(x,y+height*s*.35);g.scale(s,s);
        paint(g,"M-6 4 L0 -39 L4 4Z",color);
        oval(g,0,-30,10,19,color);
        g.restore();
      }
    }
  }
  g.fillStyle="#8cd78f";g.fillRect(0,floor,w,h-floor);
  for(let j=0;j<2;j++)sprite(g,ground,j*w-distance%w,floor-.041*w,w,w*.5);
  for(let j=0;j<26;j++) {
    const span=51*s;
    const x=j*span-distance%span, y=floor+s*(6+14*Math.sin((j+Math.floor(distance/span))*15)**2);
    line(g,x,y,x+16*s,y,"#389c6275",2*s);
    if(scrolling) {
      const fx=j*span-(distance*1.7)%span;
      oval(g,fx,floor+39*s,32*s,9*s,"#277b54");
      oval(g,fx-5*s,floor+36*s,3*s,3*s,"#f7e787");
    }
  }
}

function stick(g,x,y,floor,s,held,last,age,upcoming,phase=travel()) {
  const running=el("run").checked,impact=el("impact").checked;
  const q=upcoming?upcoming[0]-beat:20;
  let action=running?"Run":"Idle",f=(phase*.5%1+1)%1;
  const poseOf=n=>n[1]==="D"?"Guard":["Slash","Rise","Slash","Cross"][notes.filter(a=>a[1]==="A"&&a[0]<n[0]).length%4];
  const period=60/level.bpm, prep=clamp(.34*period,.085,.146);
  const duration=last?.[1]==="D"?clamp(.67*period,.175,.255):clamp(.69*period,.17,.265);
  const dt=(last?beat-last[2]:age)*period;
  const pivot={Slash:0,Guard:.25,Rise:.2,Cross:.25,Push:0};
  if(held){action="Hold";f=(beat-startHold)*1.5%1;}
  else if(impact&&upcoming&&q*period<prep&&dt>=duration*.63){
    action=poseOf(upcoming);if(action==="Slash")action="Draw";
    f=(1-q*period/prep)*(pivot[action]??1);
  }else if(last&&dt>=0&&dt<duration){
    action=last[2]>last[0]?"Push":poseOf(last);
    f=pivot[action]+(1-pivot[action])*dt/duration;
  }
  g.save();g.translate(x,floor);g.scale(s,s);
  oval(g,-63,0,32,4,"#22543750");
  roughPose(g,action,Math.min(motionFrames[action]-1,Math.floor(clamp(f)*motionFrames[action])));
  g.restore();
}
function diagram() {
  if (!el("shapes").open) return;
  const [g,w,h]=surface("sheet");
  const s=Math.min(w/670,h/285);
  for (let kind=0;kind<3;kind++) {
    const y=h*(kind+.5)/3;
    g.fillStyle=["#d3f3e4","#fff0d8","#dcebf7"][kind];
    g.fillRect(0,kind*h/3,w,h/3+1);
    cuttable(g,kind,w/7,y,s,.5);
    dart(g,kind,3*w/7,y,s);
    const mid=w*5.5/7;
    if(kind===1) greatsword(g,mid-26*s,y,.77*s,0);
    else {
      const nodes=[];
      for(let i=0;i<=4;i++) nodes.push({xx:mid+(i-2)*s*37,yy:y-s*8*Math.sin(i*1.53),i});
      linkedBody(g,kind===2,nodes,4,.86*s,1);
    }
  }
}
