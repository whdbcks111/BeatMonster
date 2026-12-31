"use strict";
// node Tools/Art/import-boss-sheets.cjs --out 별도폴더
// 원화의 RGBA를 그대로 나눈다. 포즈마다 발밑 투명 여백만 일정하게 맞춘다.
const fs = require("node:fs");
const path = require("node:path");
const { PNG } = require("pngjs");
const { encodeFrame } = require("./canvas-frame.cjs");
const roster = [
    "Sparrow", "SlimePrince", "Toadstool", "HillColossus", "StormDrake", "FlowerHare",
    "SteamCrab", "MirrorJester", "LakeKoi", "IronRam", "BellWraith", "MoonOwl"
];
const camp = ["DrumBoar", "SilkWeaver", "BeaconFox", "SiegeTurtle"];
const crossing = ["BriarTree", "RiverSerpent", "MirrorShade"];
const output = process.argv.indexOf("--out");
const root = output > 0 ? process.argv[output + 1] : null;
const inputs = process.env.BM_SHEETS || path.join(__dirname, "BossSheets");

function read(file, count) {
    const sheet = PNG.sync.read(fs.readFileSync(path.join(inputs, file + ".png")));
    const { width:w, height:h, data } = sheet;
    const parts = [], flags = new Int32Array(w*h), queue = new Int32Array(w*h);
    let id = 0;
    for (let at = 0; at < w*h; ++at) {
        if (flags[at] || data[at*4+3]<26) continue;
        const label = ++id;
        let head = 0, tail = 1, x0=w, x1=0, y0=h, y1=0;
        queue[0]=at;
        flags[at]=label;
        while(head < tail) {
            const p = queue[head++], x = p % w, y = (p / w) | 0;
            x0 = Math.min(x0,x); x1 = Math.max(x1,x);
            y0 = Math.min(y0,y); y1 = Math.max(y1,y);
            for (let i = Math.max(0,y-1); i<= Math.min(y+1,h-1); ++i) {
                for (let j = Math.max(0,x-1); j<=Math.min(w-1,x+1); ++j) {
                    const q = i*w+j;
                    if (flags[q] || data[q*4+3]<26) continue;
                    flags[q]=label;
                    queue[tail++]=q;
                }
            }
        }
        if (tail >= 12) parts.push({label, area:tail, x0,x1,y0,y1, x:(x0+x1)/2, y:(y0+y1)/2});
    }
    parts.sort((a,b)=>b.area-a.area);
    if (parts.length !== count*count || parts[parts.length-1].area < 10000)
        throw new Error(file + " 원화의 간격과 프레임 수를 확인하세요.");
    parts.sort((a,b)=>a.y-b.y);
    const rows=[];
    for(let i=0;i<count;i++)
        rows.push(...parts.slice(i*count, (i+1)*count).sort((a,b)=>a.x-b.x));
    return {sheet,parts:rows,flags};
}

function frame(input, part, boss, name, w, h) {
    const {sheet,flags} = input;
    const width = part.x1-part.x0+1, height = part.y1-part.y0+1;
    w = Math.ceil(((w || width)+8)/4)*4;
    h = Math.ceil(((h || height)+8)/4)*4;
    const output = new PNG({width:w, height:h});
    const left = Math.floor((w-width)/2)-part.x0;
    const top = h-4-height-part.y0;
    // 이웃 칸과 사각형이 겹쳐도 다른 포즈의 픽셀이 섞이지 않게 한다.
    for(let y=part.y0-3; y<=part.y1+3; y++) {
        for(let x=part.x0-3;x<=part.x1+3;x++) {
            if (x<0 || y<0 || x>=sheet.width || y>=sheet.height) continue;
            const p = y*sheet.width+x;
            if (flags[p] && flags[p]!==part.label) continue;
            const to = (x+left+(y+top)*w)*4;
            sheet.data.copy(output.data,to,p*4,p*4+4);
        }
    }
    if (!root) return;
    const folder=path.join(root,boss);
    fs.mkdirSync(folder,{recursive:true});
    const dest=path.join(folder,boss+"_"+name+".png");
    const bytes=encodeFrame(boss+"_"+name,output);
    if (fs.existsSync(dest)) {
        if (!fs.readFileSync(dest).equals(bytes)) throw new Error("기존 그림을 유지합니다. 새 폴더를 지정하세요. "+dest);
    } else fs.writeFileSync(dest,bytes,{flag:"wx"});
}

for(const name of [...roster, ...camp, ...crossing]) {
    const input=read(name,2);
    const w=Math.max(...input.parts.map(p=>p.x1-p.x0+1));
    const h=Math.max(...input.parts.map(p=>p.y1-p.y0+1));
    ["Ready","Windup","Strike","Down"].forEach((pose,i)=>frame(input,input.parts[i],name,pose,w,h));
}
for(let i=0;i<4;i++) {
    const input=read("Volley"+i,3);
    input.parts.forEach((part,j)=>frame(input,part,roster[3*i+Math.floor(j/3)],["Cut","Guard","Weapon"][j%3]));
}
// 야영지의 단타는 에디터에서도 같은 그림을 쓰도록 Journey의 탄막에 직접 연결한다.
const heavy = read("Heavy",2);
heavy.parts.forEach((part,i)=>frame(heavy,part,camp[i],"Weapon"));
console.log(root ? "116장 분리 완료" : "보스 19명과 무기 40개 확인. 내보낼 때 --out 폴더를 지정하세요.");
