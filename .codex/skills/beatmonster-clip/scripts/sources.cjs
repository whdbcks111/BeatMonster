"use strict";
// 프로젝트 루트에서 build.py가 임시 폴더를 전달한다. Unity 파일에는 쓰지 않는다.
const fs = require("node:fs");
const path = require("node:path");
const assert = require("node:assert/strict");
const {readPsd, initializeCanvas} = require("ag-psd");
const {PNG} = require("pngjs");

const work = process.argv[2];
const jobs = [];
const used = new Set();
const catalog = fs.readFileSync("Tools/Art/Preview/data/catalog.js", "utf8");
const {assets, stages} = JSON.parse(catalog.slice(catalog.indexOf("=")+1).trim().replace(/;$/, ""));
initializeCanvas(() => { throw Error("레이어의 픽셀만 사용합니다."); },
    (width,height) => ({width,height,data:new Uint8ClampedArray(width*height*4)}));
let serial = 0;
function unpack(image) {
    const name = "layer" + (++serial) + ".png";
    fs.writeFileSync(path.join(work,name), PNG.sync.write({...image, data:Buffer.from(image.data)}));
    return name;
}
function job(file, title, cels, fps, frames=cels.length, keys=cels.map((_,i)=>[i,i]), width=768, height=640) {
    assert.ok(!jobs.some(j=>j.file===file));
    assert.ok(frames<=24 && keys.length>0);
    const spec = {title,width,height,fps,frames,keys,cels};
    const source = "scene" + jobs.length + ".json";
    fs.writeFileSync(path.join(work,source),JSON.stringify(spec));
    jobs.push({file,source,title,fps,frames,keys,size:[width,height], cels:cels.map(c=>[c.name,c.original])});
}

const animations = {
    Duel:["결투 자세",16,16], Brace:["받치는 자세",16,16], Step:["내딛기",12,21],
    Run:["달리기",16,16], Idle:["대기",4,4], Draw:["검 들기",4,27], Slash:["내려베기",8,30],
    Rise:["올려베기",10,24], Cross:["회전베기",12,29], Guard:["방어",8,20],
    Hold:["버티기",6,24], Push:["밀어내기",6,24], Recoil:["피격",4,16], Recover:["깃발로 복귀",12,14]
};
function part(p) {
    const out = {name:p.name,alpha:p.opacity ?? 1};
    assert.ok(!p.hidden && !p.mask && !p.effects, "숨김, 마스크, 효과가 있는 원화는 수동으로 확인하세요. "+p.name);
    if (p.children) out.layers = p.children.map(part);
    else Object.assign(out,{file:unpack(p.imageData),x:p.left||0,y:p.top||0});
    return out;
}

for (const [action,[title,count,fps]] of Object.entries(animations)) {
    const file = "docs/poses/"+action+".psd";
    const doc = readPsd(fs.readFileSync(file),{useImageData:true,skipThumbnail:true,skipCompositeImageData:true});
    assert.deepEqual([doc.width,doc.height,doc.children.length],[768,640,count]);
    const cels = doc.children.slice().reverse().map((c,i)=>{
        const name = action+String(i).padStart(2,"0");
        assert.equal(c.name,name);
        const under = c.children.find(p=>p.name==="밑그림");
        const body = under.children.find(p=>p.name==="체형");
        assert.ok(body.children.some(p=>p.name==="꼬리"), name);
        // 실제 전투에서 쓰는 러프와 일치하는지 먼저 검사한다.
        const original = "Assets/Resources/BeatArt/Poses/"+name+".png";
        const rough = under.children.find(p=>p.name.startsWith("러프"));
        const png = PNG.sync.read(fs.readFileSync(original));
        assert.deepEqual([png.width,png.height],[768,640]);
        assert.ok(png.data.equals(Buffer.from(rough.imageData.data)), original+" 원화와 PSD가 다릅니다.");
        return {name,layers:under.children.map(part),original};
    });
    job("플레이어/"+action,title,cels,fps);
}
assert.equal(jobs.reduce((a,j)=>a+j.cels.length,0),134);

const index = new Map();
for (const art of assets.filter(a=>a.group==="보스")) {
    index.set(path.basename(art.path,".png"),art);
}
function bossCel(art,name) {
    assert.ok(art, name+" 원화를 찾을 수 없습니다.");
    const original=art.path;
    assert.ok(original.startsWith("Assets/") && !original.includes(".."));
    const image=PNG.sync.read(fs.readFileSync(original));
    assert.deepEqual([image.width,image.height,art.w,art.h],[768,640,768,640],original);
    used.add(original);
    return {name,original,file:path.resolve(original)};
}
const role=["대기","준비","공격","쓰러짐"];
// Unity에서는 박과 상황에 따라 자세를 고른다. 여기서는 같은 셀을 재지정해서 동작 간격을 볼 수 있다.
function cast(file,title,cels) {
    const extra=cels.length===5;
    job(file,title,cels,12,extra?24:18,
        extra?[[0,0],[3,1],[6,2],[8,0],[11,1],[14,3],[18,0],[20,4]]:[[0,0],[4,1],[7,2],[10,0],[13,3]]);
}
assert.equal(stages.length,16);
const rushes=new Set();
for (const [idx,stage] of stages.entries()) {
    const num=(Math.floor(idx/4)+1)+"-"+(idx%4+1);
    const art=stage.poses.map(id=>assets[id]);
    assert.equal(art.length,4);
    const cels=art.map((a,i)=>bossCel(a,role[i]));
    const rush=assets.filter(a=>a.group==="보스" && a.roles?.some(([id,r])=>id===stage.id && r==="버티기") && !art.includes(a));
    assert.ok(rush.length<=1,stage.id);
    if (rush.length) {
        const a=rush[0];
        rushes.add(a.path);
        cels.splice(3,0,bossCel(a,a.name.includes("급강하")?"급강하":a.name.includes("밀치기")?"밀치기":"돌진"));
    }
    cast("보스/"+num+" "+stage.title, stage.title,cels);
}
assert.equal(rushes.size,7);
function sequence(group,title,names,labels,keys,frames) {
    job(group+"/"+title,title,names.map((k,i)=>bossCel(index.get(k),labels[i])),12,frames,keys);
}
sequence("지원 병력","궁수",["BowReady","BowDraw","BowLoose"],["대기","당기기","쏘기"],[[0,0],[3,1],[7,2],[9,0]],12);
sequence("지원 병력","기사",["KnightRest","KnightAim","KnightCharge","KnightThrust","KnightFall"],
    ["대기","준비","돌진","찌르기","쓰러짐"],[[0,0],[4,1],[8,2],[11,3],[14,4]],18);
for(const [k,title] of [["Horn","뿔 기사"],["Wing","날개 기사"]]) {
    sequence("지원 병력",title,[k+"Aim",k+"Charge",k+"Thrust"],["준비","돌진","찌르기"],
        [[0,0],[4,1],[7,0],[11,2]],14);
}
sequence("지원 병력","왕관 기사",["ShieldKnight","CrackedKing","FallenKing"],
    ["방패","금이 간 갑옷","쓰러짐"],[[0,0],[5,1],[9,2]],14);
for (const [id,title] of [["GuardianOfGrassLand","초원의 수호자"],["Mushboom","버섯"],["Slime","슬라임"]]) {
    sequence("이전 원화",title,[id+"_Display",id,id+"_Dead"],["선택 화면","전투","쓰러짐"],[[0,0],[4,1],[9,2]],14);
}
// 교체 전 그림은 정식 맵 원화와 섞지 않는다.
for (const [id,title] of [["FlowerHare","꽃토끼"],["LakeKoi","연못의 잉어"],["MirrorJester","거울 광대"],
    ...stages.map(s=>[s.boss,s.title])]) {
    const parts=["Ready","Windup","Strike","Down"].map(k=>id+"_"+k);
    const group=parts.map(k=>index.get(k)??{path:"Assets/03.Graphics/Boss/Cast/"+id+"/"+k+".png",w:768,h:640});
    if (group.every(a=>used.has(a.path))) continue;
    cast("이전 원화/"+title,title,group.map((a,i)=>bossCel(a,role[i])));
}
// 화로, 방패 등 인물이 아닌 배경과 장비를 제외하고 빠진 원화가 없는지 확인한다.
const props=["BrokenBell","CoalPan","HearthAsh","HearthEmber","Lookout","Rack","TallGlass","Ward","WardCrack","WardHit"];
assert.deepEqual([...index.keys()].filter(k=>!used.has(index.get(k).path)).sort(),props.sort());

const sample=JSON.parse(fs.readFileSync(path.join(work,"hare.json"),"utf8"));
const prefix="Assets/StreamingAssets/StageExamples/Hare.bmstage#";
const base=sample.slice(0,4).map((a,i)=>({name:role[i],file:a.png,original:prefix+a.fileName}));
job("예제 맵/꽃잎 토끼","꽃잎 토끼",base,12,18,[[0,0],[4,1],[7,2],[10,0],[13,3]],616,576);
const hide=sample[4];
const sheet=PNG.sync.read(fs.readFileSync(path.join(work,hide.png)));
const w=sheet.width/hide.columns,h=sheet.height/hide.rows;
assert.deepEqual([hide.frames,hide.framesPerSecond,w,h],[72,30,112,104]);
for(let offset=0;offset<hide.frames;offset+=24) {
    const cels=[];
    for(let i=offset;i<offset+24;i++){
        const tile=new PNG({width:w,height:h});
        PNG.bitblt(sheet,tile,i%hide.columns*w,Math.floor(i/hide.columns)*h,w,h,0,0);
        const name="Hide"+String(i).padStart(2,"0");
        cels.push({name,file:unpack(tile),original:prefix+hide.fileName+"#"+i});
    }
    const title="나뭇잎으로 숨기 "+(offset/24+1);
    job("예제 맵/"+title,title,cels,30,cels.length,undefined,w,h);
}
fs.writeFileSync(path.join(work,"jobs.json"),JSON.stringify(jobs,null,2));
console.log("원화 파일 "+used.size+"개와 플레이어 134셀, 예제 맵 76셀을 확인했습니다.");
