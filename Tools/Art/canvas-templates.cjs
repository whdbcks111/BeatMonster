"use strict";
// 프로젝트 루트에서 node Tools/Art/canvas-templates.cjs --out "새 폴더" 로 실행한다.
// PSD의 좌표와 레이어를 검사할 때는 같은 명령에 --check를 추가한다.
const assert = require("node:assert/strict");
const fs = require("node:fs");
const path = require("node:path");
const {PNG} = require("pngjs");
const {writePsdBuffer, readPsd, initializeCanvas} = require("ag-psd");

const index = process.argv.indexOf("--out");
if (index === -1 || !process.argv[index+1] || process.argv[index+1].startsWith("-"))
    throw new Error("--out 다음에 작화용 PSD를 저장할 새 폴더를 지정하세요.");
const root = path.resolve(process.argv[index+1]);
const check = process.argv.includes("--check");
const inside = (parent, child) => child === parent || child.startsWith(parent + path.sep);
if (inside(path.resolve("Assets"), root)) throw new Error("PSD는 Assets 바깥에 보관하세요.");
if (!check && fs.existsSync(root) && fs.readdirSync(root).length)
    throw new Error("그리던 PSD를 보호하기 위해 비어 있는 폴더에만 저장합니다.");

initializeCanvas(() => { throw new Error("PNG의 픽셀만 읽습니다."); },
    (width,height) => ({width, height, data:new Uint8ClampedArray(width*height*4)}));

const data = fs.readFileSync(path.join(__dirname,"Preview/data/catalog.js"),"utf8");
const {assets,stages} = JSON.parse(data.slice(data.indexOf("=")+1).trim().replace(/;$/, ""));
const groups = new Map();
const included = new Set();
function add(name,pictures) {
    assert.ok(!groups.has(name),name);
    for (const asset of pictures) {
        assert.ok(asset.guide && !included.has(asset.path),asset.path);
        included.add(asset.path);
    }
    groups.set(name+".psd",pictures);
}
for (const [i,stage] of stages.entries()) {
    const label = stage.title.replace(/[<>:"/\\|?*]/g,"_");
    const number = (Math.floor(i/4)+1)+"-"+(i%4+1);
    add("보스/"+number+" "+label,stage.poses.map(id=>assets[id]));
}
for (const art of assets) {
    if (!art.guide || included.has(art.path)) continue;
    const dir = art.w === 768 ? "보스 동작" : "탄막/"+art.w+"x"+art.h;
    add(dir+"/"+path.basename(art.path,".png"),[art]);
}
const saved = JSON.parse(fs.readFileSync("Assets/Resources/BeatArt/CanvasFrames.json","utf8")).frames;
assert.equal(included.size,saved.length,"그림 작업실 목록을 먼저 갱신하세요.");
const guides = new Map(saved.map(f=>[f.name,f]));
function make(group) {
    const {w:width,h:height,guide} = group[0];
    const empty = {width,height,data:new Uint8ClampedArray(width*height*4)};
    // 맨 처음에는 대기 그림만 켜고 그 위의 빈 레이어를 선택한다.
    const children=[];
    const opacity=102/255;
    const imageData = {width,height,data:new Uint8ClampedArray(width*height*4)};
    for (const [i,art] of group.entries()) {
        const stem = path.basename(art.path,".png");
        const ref = guides.get(stem);
        const x = ref.left, h = ref.placedHeight || ref.height;
        assert.deepEqual(art.guide,[x,height-ref.bottom-h,ref.placedWidth || ref.width,h],art.path);
        assert.deepEqual(art.guide,guide,"한 묶음의 원화 위치가 다릅니다. "+stem);
        const src = PNG.sync.read(fs.readFileSync(art.path));
        assert.deepEqual([src.width,src.height],[width,height],art.path);
        const original={width,height,data:new Uint8ClampedArray(src.data)};
        if (i===0) {
            imageData.data.set(original.data);
            for (let j=3;j<imageData.data.length;j+=4) imageData.data[j]*=opacity;
        }
        const pose = group.length===1 ? art.name : ["대기","준비","공격","쓰러짐"][i];
        children.unshift({name:pose+"  "+stem,hidden:i!==0,opened:i===0, children:[
            {name:"밑그림  "+stem,opacity,imageData:original},
            {name:"덧그리기  "+stem,id:i+1,imageData:empty}
        ]});
    }
    const [x,y,w,h]=guide, axes=[];
    const lines=(direction,length,marks)=>{
        for (const location of new Set(marks))
            if (location>0 && location<length) axes.push({direction,location});
    };
    lines("vertical",width,[x,width/2,x+w]);
    lines("horizontal",height,[y,height===640 && width===768 ? height : height/2,y+h]);
    return {width,height,children,imageData,
        imageResources:{layerSelectionIds:[1],gridAndGuidesInformation:{guides:axes}}};
}

function verify(buffer,model) {
    const actual=readPsd(buffer,{useImageData:true,skipThumbnail:true});
    assert.deepEqual([actual.width,actual.height,actual.children.length],[model.width,model.height,model.children.length]);
    assert.deepEqual(actual.imageResources.layerSelectionIds,[1]);
    const lines=actual.imageResources.gridAndGuidesInformation.guides;
    assert.deepEqual(lines.map(({direction,location})=>({direction,location})),model.imageResources.gridAndGuidesInformation.guides);
    for (const [i,pose] of model.children.entries()) {
        const stored=actual.children[i];
        assert.equal(stored.name,pose.name);
        assert.equal(!!stored.hidden,pose.hidden);
        assert.equal(stored.children.length,2);
        for (const [n,expected] of pose.children.entries()) {
            const layer=stored.children[n];
            assert.equal(layer.name,expected.name);
            assert.equal(layer.opacity,expected.opacity ?? 1);
            if (expected.id) assert.equal(layer.id,expected.id);
            assert.deepEqual([layer.left,layer.top,layer.imageData.width,layer.imageData.height],[0,0,model.width,model.height]);
            assert.ok(Buffer.from(layer.imageData.data).equals(Buffer.from(expected.imageData.data)),layer.name);
        }
    }
}

const rows=[["PSD","그림","PNG","가로 px","세로 px","왼쪽 px","위 px","원화 너비 px","원화 높이 px"]];
for (const [file,group] of groups) {
    const target=path.resolve(root,file);
    assert.ok(inside(root,target));
    const model=make(group);
    if (!check) {
        fs.mkdirSync(path.dirname(target),{recursive:true});
        fs.writeFileSync(target,writePsdBuffer(model),{flag:"wx"});
    }
    verify(fs.readFileSync(target),model);
    for (const a of group) rows.push([file,a.name,a.path,a.w,a.h,...a.guide]);
}
const quote=value=>'"'+String(value).replaceAll('"','""')+'"';
const csv="\ufeff"+rows.map(row=>row.map(quote).join(",")).join("\r\n")+"\r\n";
const list=path.join(root,"그림 목록.csv");
if (!check) fs.writeFileSync(list,csv,{flag:"wx"});
assert.equal(fs.readFileSync(list,"utf8"),csv);
console.log("원화 "+included.size+"장과 PSD "+groups.size+"개의 밑그림, 빈 레이어, 안내선 확인");
