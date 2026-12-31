"use strict";

// 작화용 밑그림이다. 게임이 읽는 PNG와는 별도로 만든다.
const {poseJoints} = require("../../docs/design/rough-motion.js");
const sharp = require("sharp");
const {sin,cos,PI,max,min} = Math;
const rad = PI/180;

// PlayerIdle_0001에서 얼굴 중앙부터 발바닥까지 289px, 볼 너비 132px, 몸통 104px.
// 러프의 같은 높이는 90이다. 팔다리 길이는 관절을 따르고 두께는 원화에서 가져온다.
const unit = 90/289;
const body = ["#227c80","#6dc9bb"];
const front = ["#b34f31","#ffa565"];
const back = ["#4465a7","#87abe3"];
const mix = ([x,y],[u,v],t)=>[x+(u-x)*t,y+(v-y)*t];
const offset = ([x,y],dx,dy)=>[x+dx,y+dy];
const scale = p=>p[2] || 1;

function ellipse([x,y],rx,ry=rx) {
  return '<ellipse cx="'+x+'" cy="'+y+'" rx="'+rx+'" ry="'+ry+'"/>';
}

function form(color, shapes, width=1.03) {
  return '<g stroke="'+color[0]+'" stroke-width="'+width+'" fill="'+color[1]+'" fill-opacity=".44">'+shapes+'</g>';
}

function line(path,width=.69) {
  return '<path d="'+path+'" fill="none" stroke-width="'+width+'"/>';
}

// 관절 사이를 두께가 다른 둥근 통으로 잇는다. 팔을 카메라 쪽으로 내밀 때 손끝이 커진다.
function link(a,b,r,s) {
  const angle=Math.atan2(b[1]-a[1],b[0]-a[0]);
  const edge=(p,t)=>offset(p,t*sin(angle),-t*cos(angle));
  r*=scale(a); s*=scale(b);
  const l=edge(a,r),m=edge(b,s),n=edge(b,-s),p=edge(a,-r);
  return '<path d="M'+l+' L'+m+' A'+s+' '+s+' 0 0 1 '+n+' L'+p+' A'+r+' '+r+' 0 0 1 '+l+'Z"/>';
}

function arm(points,color) {
  const [a,b,c]=points;
  const paw=29*unit*scale(c);
  return form(color, link(a,b,27*unit,23*unit) + link(b,mix(b,c,.83),22*unit,18*unit) +
    ellipse(c,paw,paw*.94));
}

function leg(points,color) {
  const [a,b,c]=points;
  // 복귀할 때 무릎이 땅 가까이 내려오는 프레임도 밑그림은 지면을 넘지 않는다.
  const radius=min(25*unit,(-b[1]-.6)/scale(b));
  const ankle=offset(c,1,-4.1);
  const [x,y]=c;
  const shoe='<path transform="translate('+x+' '+y+')" d="M-6 2.45 Q-7 -6 -3 -8 Q3 -10 7 -5 Q14 -4 13 2.45Z"/>';
  return form(color,link(a,b,30*unit,radius) + link(b,ankle,radius,6.4) + shoe);
}

function trunk({hip,shoulder,yaw}) {
  const middle=mix(shoulder,hip,.7);
  const arc=3.2*sin(yaw*rad);
  const seam=line('M'+offset(middle,-13,arc)+' Q'+offset(middle,0,3)+' '+offset(middle,13,-arc));
  return form(body,link(mix(shoulder,hip,.18),mix(shoulder,hip,.94),47*unit,52*unit)+seam);
}

function face({head,shoulder,hip,yaw}) {
  const tilt=(shoulder[0]-hip[0])*.31, turn=sin(yaw*rad);
  const earNear='<path d="M-18 -7 Q-18 -31 -13 -29 Q-10 -29 -2 -16Z"/>';
  const earFar='<path d="M4 -16 Q26 -26 24 -18 Q23 -13 16 -6Z"/>';
  const axis=7-6*Math.abs(turn);
  const arc=line('M'+axis+' -17 Q'+(axis+8)+' -3 '+axis+' 17 M-20 -1 Q-3 3 20 -1');
  const move='translate('+head[0]+' '+head[1]+') rotate('+tilt+')';
  return '<g transform="'+move+'">'+form(body,earFar+earNear+ellipse([0,0],66*unit,60*unit)+arc)+'</g>';
}

// 꼬리의 뿌리와 끝을 따로 돌린다. 휘두르는 동안 끝이 늦게 따라오고 착지할 때 위로 튄다.
const flick = {
  Duel:[4,7,12,14,11,5,-4,-10,-14,-11,-6,0,5,9,6,2],
  Brace:[2,6,9,9,6,2,-2,-5,-8,-10,-8,-5,0,4,3,1],
  Step:[5,13,18,14,4,-8,-17,-18,-10,-1,6,3],
  Draw:[0,7,12,17],
  Slash:[16,12,3,-10,-17,-14,-7,0],
  Rise:[0,-11,-14,-10,-4,7,16,20,11,0],
  Cross:[0,15,22,17,6,-5,-15,-21,-16,-7,2,3],
  Guard:[4,13,19,24,17,11,3,0],
  Push:[13,10,4,-5,-9,0],
  Recoil:[-16,-14,-7,0],
  Recover:[-10,-13,-16,-19,-26,-31,-24,-16,-7,12,20,6]
};

function tail(hip,action,index) {
  const idle=action==="Idle", run=action==="Run", hold=action==="Hold";
  const rest=[-9,26,68,80,69,39,6,-24];
  const stream=[10,16,22,21,15,4,-10,-15];
  const phase=run?index*PI/4:idle?index*PI/2:index*PI/3;
  const angles=run?stream:rest;
  const turn=flick[action];
  const x=hip[0]-(run?8:11), y=hip[1]-(idle?1:2);
  const pts=[[x,y]];
  for (const [i,a] of angles.entries()) {
    const lag=i/(angles.length-1);
    const delayed=turn?turn[max(0,index-1)]*.7+turn[max(0,index-2)]*.3:0;
    const sway=run?16*sin(phase-3.1*lag):idle?6*sin(phase-1.7*lag):
      hold?13+4*sin(phase-2.1*lag):turn[index]*(1-lag)+delayed*lag;
    const t=(a+sway-(idle && i<3 ? 13 : 0))*rad;
    pts.push(offset(pts.at(-1),-6.7*cos(t),-6.7*sin(t)));
  }
  let d="M"+pts[0];
  for(let n=1;n<pts.length-1;n++)d+=" Q"+pts[n]+" "+mix(pts[n],pts[n+1],.5);
  d+=" L"+pts.at(-1);
  // 자기 자신과 겹쳐도 투명도가 바뀌지 않도록 한 번에 채운 뒤 레이어 전체를 흐리게 한다.
  return '<g fill="none"><path d="'+d+'" stroke="#795399" stroke-width="10.6"/>'+
    '<path d="'+d+'" stroke="#decbef" stroke-width="8.5"/></g>';
}

function shapes(action,index) {
  const pose=poseJoints(action,index);
  return [
    ["꼬리",tail(pose.hip,action,index)],
    ["뒷다리",leg(pose.legs[0],back)],
    ["뒤쪽 팔",arm(pose.arms[0],back)],
    ["몸통",trunk(pose)],
    ["앞다리",leg(pose.legs[1],front)],
    ["머리와 귀",face(pose)],
    ["앞쪽 팔",arm(pose.arms[1],front)]
  ];
}

async function guides(action,index) {
  const layers=[];
  for(const [name,geometry] of shapes(action,index)) {
    const svg='<svg xmlns="http://www.w3.org/2000/svg" width="768" height="640" viewBox="-135 -148 192 160" stroke-linejoin="round" stroke-linecap="round">'+geometry+'</svg>';
    const {data,info}=await sharp(Buffer.from(svg)).trim({threshold:1,lineArt:true})
      .ensureAlpha().raw().toBuffer({resolveWithObject:true});
    const left=-info.trimOffsetLeft,top=-info.trimOffsetTop;
    if(!Number.isFinite(left+top) || info.channels!==4 || left<=0 || left+info.width>=768 || top<=0 || top+info.height>=640)
      throw Error(action+index+" "+name+" 도형이 캔버스를 벗어났습니다.");
    layers.push({name,opacity:(name==="꼬리" ? 163 : 168)/255,left,top,
      imageData:{width:info.width,height:info.height,data:new Uint8ClampedArray(data)}});
  }
  return layers;
}

module.exports={guides};
