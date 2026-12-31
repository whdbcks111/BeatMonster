"use strict";

// 192 × 160. 바닥 (135,148), 칼날의 접점 (135,101). Unity와 시안이 같은 포즈를 쓴다.
const motionFrames = {Run:16, Idle:4, Duel:16, Brace:16, Step:12, Draw:4, Slash:8, Rise:10, Cross:12, Guard:8, Hold:6, Push:6, Recoil:4, Recover:12};

// 러프와 작화용 도형이 똑같은 어깨, 무릎과 손잡이 좌표를 쓴다.
function poseJoints(action,index) {
  if (swordKeys[action]) return swordJoints(action,index);
  const p=index / Math.max(1,motionFrames[action]-1);
  const turn=index*2*Math.PI/motionFrames[action],step=Math.cos(turn);
  const run=action==="Run",idle=action==="Idle";
  const recoil=action==="Recoil";
  const bounce=run?Math.sin(turn)**2*6:idle?Math.sin(turn)*1.6:0;
  const hip=[-63-(recoil?11*(1-p):0),-39-bounce];
  const shoulder=[hip[0]+(idle?4:run?11:9)-(recoil?20*(1-p):0),hip[1]-35];
  const leg=sign=>{
    const dx=sign*(run?step*31:idle?17:27);
    const lift=run?Math.max(0,-sign*Math.sin(turn))*23:0;
    const foot=[-63+dx-lift*.76,-3-lift];
    const bend=run?8+lift*.75:8;
    const knee=[(hip[0]+foot[0])*.5+bend, (hip[1]+foot[1])*.5-lift*.34];
    return [hip,knee,foot];
  };
  let hand=[shoulder[0]+25,shoulder[1]+22],angle=-.46;
  if(run){hand[1]+=step*7;hand[0]-=step*7;angle+=step*.16;}
  if(recoil){hand=[-36-20*(1-p),-39];angle=.49-p*.72;}
  const swing=run?step:0;
  const back=[shoulder,[hip[0]-13+swing*11,hip[1]-22],[hip[0]-22+swing*20,hip[1]-11+swing*9]];
  const front=[shoulder,[(hand[0]+shoulder[0])*.5-3,(hand[1]+shoulder[1])*.5+6],hand];
  return {hip,shoulder,head:[shoulder[0]+3,shoulder[1]-16],yaw:0,
    legs:[leg(-1),leg(1)],arms:[back,front],angle};
}

function roughPose(g, action, index) {
  const pose=poseJoints(action,index);
  if (swordKeys[action]) return swordPose(g,pose);
  const {hip,shoulder,head,legs,arms,angle}=pose;
  const ink="#14263c",rear="#51667a";
  const stroke=(a,b,col,width)=>{g.beginPath();g.moveTo(...a);g.lineTo(...b);g.strokeStyle=col;g.lineWidth=width;g.stroke()};
  const circle=(x,y,r,c)=>{g.beginPath();g.arc(x,y,r,0,Math.PI*2);g.fillStyle=c;g.fill()};
  const limb=(a,b,c,color)=>{stroke(a,b,color,4.6);stroke(b,c,color,4.2)};
  g.save();g.lineCap="round";g.lineJoin="round";
  for (const [i,leg] of legs.entries()) {
    limb(...leg,i?ink:rear);
    const foot=leg[2];
    stroke(foot,[foot[0]+9,foot[1]+1],ink,4);
  }
  limb(...arms[0],rear);
  stroke(hip,shoulder,ink,5);
  circle(...head,13.7,ink);
  circle(...head,10.1,"#fffcf1");
  stroke([shoulder[0]+7,shoulder[1]-17],[shoulder[0]+13,shoulder[1]-17],ink,1.8);
  limb(...arms[1],ink);
  g.translate(...arms[1][2]);g.rotate(angle);
  stroke([-10,0],[50,0],ink,6);stroke([3,0],[49,0],"#fffde7",3);
  stroke([2,-7],[2,7],ink,3.8);
  g.restore();
}

// 칼을 쥔 쪽의 어깨와 엉덩이가 서로 다른 시점에 회전한다.
// 허리 x와 y, 상체 기울기, 어깨 회전, 앞손 x와 y, 칼의 화면 각도와 카메라 쪽 회전을 순서대로 적는다.
// 검이 닿는 장은 칼을 손에서 접점으로 향하게 한다. 양발은 지면에 고정하고 무릎으로 무게를 받는다.
const swordKeys = {
  Draw:[
    [-64,-40, 9, -7,-30,-40,-38,  5],
    [-68,-40, 6,-24,-31,-59,-77,  4],
    [-71,-38, 1,-43,-40,-80,-119,-18],
    [-70,-35,-3,-55,-48,-88,-148,-26]
  ],
  Slash:[
    [-51,-35,18,28,-16,-51,"hit",  7],
    [-49,-34,19,36,-14,-49,"hit", 14],
    [-48,-33,21,44,-12,-44, 23, 25],
    [-47,-31,22,52,-13,-38, 43, 30],
    [-49,-30,21,58,-17,-31, 41, 36],
    [-52,-32,16,54,-20,-30, 36, 28],
    [-57,-35,13,35,-22,-33, 20, 15],
    [-62,-38,10,12,-26,-37, -9,  7]
  ],
  Rise:[
    [-63,-34,10, 34,-28,-32, 34, 13],
    [-58,-28,16, 45,-22,-23, 25, 29],
    [-53,-32,12, 25,-16,-36,"hit",19],
    [-51,-33,10, 11,-14,-38,"hit", 9],
    [-50,-36, 8, -7,-12,-49,-39,  2],
    [-51,-39, 4,-21,-14,-66,-60,-10],
    [-54,-41, 1,-37,-21,-80,-84,-18],
    [-58,-42,-4,-44,-33,-86,-115,-24],
    [-60,-41, 2,-26,-31,-77,-86, -7],
    [-62,-40, 8, -7,-28,-49,-42,  2]
  ],
  Cross:[
    [-61,-40, 7,-19,-39,-54,  -8,-27],
    [-69,-38, 1,-53,-55,-66, -49,-71],
    [-72,-30, 3,-78,-69,-61,-152,-48],
    [-52,-32,17, 18,-14,-49,"hit",-12],
    [-48,-31,17, 39,-12,-50,"hit", 22],
    [-46,-30,17, 60,-13,-52,"hit", 51],
    [-46,-30,20, 78,-18,-52,  19, 76],
    [-47,-29,18, 93,-30,-54, 165, 62],
    [-50,-30,14,105,-44,-57, 171, 41],
    [-54,-32,12,107,-59,-59, 185, 16],
    [-57,-35,10, 79,-49,-54, 169, 60],
    [-60,-38,10, 31,-28,-43,  -9, 26]
  ],
  // 접점을 고정하고 반 박마다 두 팔로 밀린 뒤 뒷발에 체중을 싣고 일어선다.
  Hold:[
    [-61,-34,15, 8,-13,-28,"hit",0],
    [-64,-31,15,11,-16,-26,"hit",0],
    [-66,-29,14,14,-17,-25,"hit",0],
    [-65,-30,15,14,-16,-26,"hit",0],
    [-63,-32,16,11,-14,-27,"hit",0],
    [-61,-33,16, 9,-13,-28,"hit",0]
  ],
  // 맞댄 각도를 유지한 채 두 손으로 밀어낸 뒤 걷어 올린다.
  Push:[
    [-61,-34,16,10,-13,-28,"hit",0],
    [-56,-33,18,17, -5,-35,-53,  5],
    [-51,-32,18,24,  4,-42,-49, 16],
    [-52,-34,18,34,  3,-49,-63, 12],
    [-55,-37,15,21, -6,-50,-70,  3],
    [-59,-39,10, 6,-18,-45,-51,  1]
  ],
  // 복귀는 양발이 땅에서 떨어진다. 마지막 네 수는 뒤꿈치 두 곳의 x, y다.
  Recover:[
    [-69,-38,-13,-20,-46,-45, 29, -6, -92, -3,-39, -3],
    [-65,-38,-17,-28,-43,-46, 36, -9, -83, -7,-26,-13],
    [-62,-40,-20,-31,-39,-50, 11, -4, -70,-10,-20,-24],
    [-60,-42,-23,-26,-39,-53, -2,  7, -60,-15,-15,-34],
    [-59,-43,-22,-17,-40,-54,-17, 12, -52,-17,-16,-40],
    [-60,-43,-17, -9,-37,-54,-25, 16, -56,-15,-18,-35],
    [-63,-41, -9,  0,-32,-56,-15, 14, -66,-11,-21,-23],
    [-66,-40,  2,  8,-28,-55,-24,  9, -79, -6,-28,-11],
    [-67,-39,  9, 14,-25,-48,-14,  5, -89, -4,-34, -4],
    [-69,-21, 22, 19,-23,-25, 19,  7, -95, -3,-35, -3],
    [-67,-28, 17, 15,-23,-31,  4,  6, -94, -3,-37, -3],
    [-64,-38,  9,  8,-28,-48,-20,  2, -87, -3,-40, -3]
  ],
  Guard:[
    [-64,-40, 8,-15,-30,-47,-70,-12],
    [-68,-36,12,-20,-23,-38,-75, -8],
    [-60,-35,14,  7,-11,-27,"hit",0],
    [-63,-31,16, 11,-15,-24,"hit",6],
    [-68,-28,15, 15,-20,-22,"hit",7],
    [-61,-34,16, 27,-10,-31,-62, 3],
    [-54,-38,14, 38, -4,-43,-68, 0],
    [-59,-39, 9, 15,-19,-45,-50, 8]
  ]
};

// 앞발이 바닥을 짚을 때 무릎이 먼저 굽고, 손과 칼끝은 한 장 늦게 따라온다.
// 끝 네 값은 뒷발과 앞발의 x, y다. 축발은 땅에 두고 반대쪽 발만 옮긴다.
function footwork(action,keys) {
  return Array.from({length:motionFrames[action]},(_,i)=>{
    const n=keys.findIndex(row=>row[0]>i);
    const a=keys[n-1],b=keys[n];
    const t=(i-a[0])/(b[0]-a[0]),s=t*t*(3-2*t);
    return a.slice(1).map((v,k)=>v+(b[k+1]-v)*s);
  });
}

swordKeys.Duel=footwork("Duel",[
  [0, -59,-32,12, 14,-22,-42,-18, 11, -91,-3, -32,-3],
  [2, -56,-29,13, 20,-16,-47,-13, 19, -91,-3, -32,-3],
  [5, -61,-38, 8,  3,-25,-48,-32, 10, -91,-3, -32,-3],
  [8, -68,-35, 5,-16,-37,-50,-52,-14, -91,-3, -43,-8],
  [10,-70,-33, 4,-20,-39,-54,-57,-18, -91,-3, -47,-4],
  [12,-68,-37, 6,-11,-34,-53,-41,-11, -91,-3, -47,-3],
  [14,-64,-39, 8,  2,-26,-48,-31,  2, -91,-3, -39,-10],
  [16,-59,-32,12, 14,-22,-42,-18, 11, -91,-3, -32,-3]
]);

swordKeys.Brace=footwork("Brace",[
  [0, -65,-33,12,  3,-24,-36,-51, 3, -96,-3, -34,-3],
  [2, -67,-30,14,  9,-22,-32,-58, 7, -96,-3, -34,-3],
  [5, -64,-36,11, 12,-22,-39,-51, 4, -96,-3, -34,-3],
  [8, -59,-32,13, 19,-16,-38,-38, 8, -96,-3, -34,-3],
  [10,-58,-30,14, 23,-15,-36,-33,14, -96,-3, -34,-3],
  [13,-60,-37,10,  8,-21,-42,-40, 9, -96,-3, -34,-3],
  [16,-65,-33,12,  3,-24,-36,-51, 3, -96,-3, -34,-3]
]);

swordKeys.Step=footwork("Step",[
  [0, -63,-33,13,13,-21,-38,-44, 4, -96,-3,-34,-3],
  [2, -64,-29,16,17,-20,-33,-30, 9, -99,-3,-39,-6],
  [4, -60,-36,13,10,-20,-43,-20, 8,-103,-3,-27,-16],
  [6, -55,-34,13,19,-14,-42,-11,18,-102,-3,-23,-3],
  [7, -54,-29,15,24,-14,-36, -7,21, -97,-9,-25,-3],
  [9, -59,-38,10,11,-20,-46,-24, 8, -85,-9,-29,-3],
  [11,-65,-34,11, 4,-24,-38,-46, 3, -96,-3,-34,-3],
  [12,-65,-33,12, 3,-24,-36,-51, 3, -96,-3,-34,-3]
]);

function swordJoints(action,index) {
  const frame=swordKeys[action][index];
  const [hx,hy,lean,yaw,wx,wy,heading,twist]=frame;
  const rad=Math.PI/180, guard=action==="Guard"||action==="Hold"||action==="Push"||action==="Brace", cross=action==="Cross";
  const hip=[hx,hy,0], spine=[hx+lean,hy-Math.sqrt(Math.max(0,35**2-lean**2)),0];
  const sin=Math.sin,cos=Math.cos;
  const project=([x,y,z=0])=>{
    const k=235/(235-z);
    return [-49+(x+49)*k,-50+(y+50)*k,k];
  };
  const rotate=(p,r,yaw,side)=>[p[0]+side*r*sin(yaw*rad),p[1],side*r*cos(yaw*rad)];
  const joint=(a,b,length,direction)=>{
    const dx=b[0]-a[0],dy=b[1]-a[1],dz=(b[2]-a[2])*.5,span=Math.max(1,Math.hypot(dx,dy));
    const bend=Math.sqrt(Math.max(1.3,length*length-.25*span*span-dz*dz))*direction;
    const m=[a[0]+dx/2+dy*bend/span,a[1]+dy/2-dx*bend/span,(a[2]+b[2])/2];
    return [project(a),project(m),project(b)];
  };
  const step=guard?34:33;
  const leg=side=>{
    const heel=side<0?8:10;
    const foot=frame.length>=12?[frame[heel],frame[heel+1],0]:[-64+side*step,-3,0];
    return joint(rotate(hip,4,yaw*.52,side),foot,26,side>0?1:.46);
  };
  const back=rotate(spine,10,yaw,-1),front=rotate(spine,10,yaw,1);
  const near=cross&&index>=6&&index<11;
  const hand=[wx,wy,near?26:heading==="hit"?0:8];
  const angle=heading==="hit"?Math.atan2(-47-wy,-wx):heading*rad;
  const vec=[cos(angle)*cos(twist*rad),sin(angle)*cos(twist*rad),sin(twist*rad)];
  const fromHand=d=>hand.map((x,i)=>x+d*vec[i]);
  const supporting=guard || action==="Step" && (index<2||index>9) || (cross && (index<3||index>7));
  const other=supporting?fromHand(-8):action==="Recover"&&index<7?
    [spine[0]-18+index*1.6,spine[1]+35,-13]:[hip[0]-21-14*sin(yaw*rad),hy-12-7*cos(yaw*rad),-12];
  const head=project([spine[0]+lean*.29,spine[1]-16,2]);
  return {hip:project(hip),shoulder:project(spine),head,yaw,legs:[leg(-1),leg(1)],
    arms:[joint(back,other,25,supporting?-1:1),joint(front,hand,24,-1)],
    angle,project,fromHand,rad,twist};
}

function swordPose(g,{hip,shoulder,head,yaw,legs,arms,angle,project,fromHand,rad,twist}) {
  const ink="#14263c",rear="#51667a",light="#fffcf1";
  const sin=Math.sin,cos=Math.cos;
  const line=([x,y],[u,v],col,w)=>{
    g.beginPath();g.moveTo(x,y);g.lineTo(u,v);g.strokeStyle=col;g.lineWidth=w;g.stroke();
  };
  const disk=([x,y],r,c)=>{
    g.beginPath();g.arc(x,y,r,0,Math.PI*2);g.fillStyle=c;g.fill();
  };
  const limb=([u,v,w],c)=>{
    line(u,v,c,4.9*(u[2]+v[2])*.5);line(v,w,c,4.3*(v[2]+w[2])*.5);
  };
  g.save();g.lineCap="round";g.lineJoin="round";
  for(const [i,leg] of legs.entries()) {
    limb(leg,i?ink:rear);
    const foot=leg[2];
    line(foot,[foot[0]+11,foot[1]],ink,4);
  }
  limb(arms[0],rear);
  line(hip,shoulder,ink,5.4);
  line(arms[0][0],arms[1][0],ink,4.6);
  disk(head,13.8,ink);disk(head,10.1,light);
  const eyex=head[0]+8-4*Math.abs(sin(yaw*rad));
  line([eyex-3,head[1]-1],[eyex+3.6,head[1]-.1],ink,1.8);
  limb(arms[1],ink);
  const hilt=project(fromHand(-11)),grip=arms[1][2],base=project(fromHand(4));
  const tip=project(fromHand(53)),pommel=project(fromHand(2));
  const depth=Math.max(0,sin(twist*rad));
  line(hilt,grip,ink,6.5);
  const across=(p,d)=>[p[0]-d*sin(angle),p[1]+d*cos(angle)];
  const bw=3.5+Math.pow(depth,5)*4.2;
  const polygon=(poly,c)=>{
    g.beginPath();g.moveTo(...poly[0]);for(const pt of poly.slice(1))g.lineTo(...pt);g.closePath();g.fillStyle=c;g.fill();
  };
  const blade=(w,c,d)=>{
    const notch=project(fromHand(45-d));
    polygon([across(base,-w),across(notch,-w*tip[2]),project(fromHand(53-d)),across(notch,w*tip[2]),across(base,w)],c);
  };
  blade(bw,ink,0);blade(bw-1.85,light,3);
  line(across(pommel,-8),across(pommel,8),ink,4.1);
  disk(grip,3.3*grip[2],ink);
  g.restore();
}

if (typeof module !== "undefined") module.exports={motionFrames,poseJoints,roughPose};
