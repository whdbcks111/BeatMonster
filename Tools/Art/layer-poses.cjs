"use strict";
// Unity에서 실제 읽는 PNG를 원본으로 한다. *.psd를 저장소 밖에 복제해 덧그린다.
// node Tools/Art/layer-poses.cjs [--check] [--out 다른폴더]   의존성은 docs/development.md 참고.
const fs = require("node:fs");
const path = require("node:path");
const assert = require("node:assert/strict");
const {PNG} = require("pngjs");
const {writePsdBuffer, readPsd, initializeCanvas} = require("ag-psd");
const {guides} = require("./pose-volumes.cjs");
const sources = "Assets/Resources/BeatArt/Poses";
const outputArg = process.argv.indexOf("--out");
const destination = outputArg === -1 ? "docs/poses" : process.argv[outputArg + 1];
const checkOnly = process.argv.includes("--check");
const width = 768, height = 640;
// 빈 레이어를 생략하는 가져오기 도구에서도 바로 그릴 수 있도록 캔버스 크기를 준다.
const blank = {width,height,data:new Uint8ClampedArray(width*height*4)};
const axes = [{direction:"vertical", location:540}, {direction:"horizontal", location:404},
  {direction:"horizontal", location:592}];

initializeCanvas(() => { throw new Error("Canvas를 쓰지 않습니다."); },
  (width,height) => ({width, height, data:new Uint8ClampedArray(width*height*4)}));

function read(name) {
  const file = path.join(sources, name + ".png");
  const png = PNG.sync.read(fs.readFileSync(file));
  assert.equal(png.width, width, file);
  assert.equal(png.height, height, file);
  return {width, height, data:new Uint8ClampedArray(png.data)};
}

function composite(parts) {
  // PSD 미리보기와 투명 시트는 같은 원본을 아래부터 겹친다. 레이어 픽셀은 그대로 둔다.
  const rgba = new Uint8ClampedArray(width*height*4);
  for (const {imageData:src,top=0,left=0,opacity=1} of parts) {
    for (let y=0; y<src.height; ++y) for (let x=0; x<src.width; ++x) {
      const i=(y*src.width+x)*4, j=((y+top)*width+x+left)*4;
      const a=src.data[i+3]/255*opacity;
      if (!a) continue;
      const b=rgba[j+3]/255*(1-a);
      for (let c=0; c<3; ++c) rgba[j+c]=(src.data[i+c]*a+rgba[j+c]*b)/(a+b);
      rgba[j+3]=255*(a+b);
    }
  }
  return {width,height,data:rgba};
}

function grid(count) {
  const columns = count === 10 ? 5 : count <= 6 ? count/2 : 4;
  assert.equal(count%columns,0,"시트의 열 개수를 정해 주세요.");
  return {columns,rows:count/columns};
}

async function prepare(action,frames) {
  // ag-psd는 아래 레이어부터 기록한다. 레이어 하나를 숨기면 러프와 도형이 함께 빠진다.
  const children=[];
  const {columns,rows}=grid(frames.length);
  const sheet=new PNG({width:width*columns,height:height*rows});
  let first;
  for (const [i,name] of frames.entries()) {
    const parts=await guides(action,i);
    const ink={name:"러프  "+name,imageData:read(name)};
    const body={name:"체형",opened:false,children:parts};
    const under={name:"밑그림",opened:false,children:[body,ink]};
    const draw={name:"덧그리기  "+name,id:i+1,imageData:blank};
    children.unshift({name,hidden:i!==0,opened:i===0,
      children:[under,draw]});
    const preview=composite([...parts,ink]);
    if (!i) first=preview;
    const tile={width,height,data:Buffer.from(preview.data)};
    PNG.bitblt(tile,sheet,0,0,width,height,i%columns*width,Math.floor(i/columns)*height);
  }
  const model={width,height,imageData:first,children,
    imageResources:{layerSelectionIds:[1],gridAndGuidesInformation:{guides:axes}}};
  return {model,sheet};
}

function verifyLayers(actual,expected,where) {
  assert.equal(actual.length,expected.length,where);
  for (let i=0; i<actual.length; ++i) {
    const a=actual[i],b=expected[i],key=where+"/"+b.name;
    assert.equal(a.name,b.name,key);
    assert.equal(Boolean(a.hidden),Boolean(b.hidden),key);
    assert.equal(a.opacity,b.opacity ?? 1,key);
    if (b.children) {
      assert.equal(a.opened,b.opened,key);
      verifyLayers(a.children,b.children,key);
    } else {
      if (b.id) assert.equal(a.id,b.id,key);
      assert.deepEqual([a.left,a.top,a.imageData.width,a.imageData.height],
        [b.left ?? 0,b.top ?? 0,b.imageData.width,b.imageData.height],key);
      assert.ok(Buffer.from(a.imageData.data).equals(Buffer.from(b.imageData.data)),key);
    }
  }
}

function verify(raw,model,compressed,sheet,action) {
  const data=readPsd(raw,{useImageData:true,skipThumbnail:true});
  assert.equal(data.width,width);
  assert.equal(data.height,height);
  assert.deepEqual(data.imageResources.layerSelectionIds,[1]);
  const saved=data.imageResources.gridAndGuidesInformation.guides;
  assert.deepEqual(saved.map(({direction,location})=>({direction,location})),axes);
  verifyLayers(data.children,model.children,action);
  const actual=PNG.sync.read(compressed);
  assert.deepEqual([actual.width,actual.height],[sheet.width,sheet.height],action);
  assert.ok(actual.data.equals(sheet.data),action+" 시트의 순서나 그림이 다릅니다.");
}

const packs = new Map();
for (const file of fs.readdirSync(sources).sort()) {
  const match = /^([A-Za-z]+)(\d\d)\.png$/.exec(file);
  if (!match) continue;
  if (!packs.has(match[1])) packs.set(match[1], []);
  const pack = packs.get(match[1]);
  assert.equal(Number(match[2]), pack.length, file + " 앞 번호가 비어 있습니다.");
  pack.push(file.slice(0,-4));
}
assert.ok(packs.size);
async function run() {
  const sheets=path.join(destination,"sheets");
  if (!checkOnly) fs.mkdirSync(sheets,{recursive:true});
  for (const [action, frames] of packs) {
    const file=path.join(destination,action+".psd");
    const atlas=path.join(sheets,action+".png");
    const {model,sheet}=await prepare(action,frames);
    if (checkOnly) { assert.ok(fs.existsSync(file),file); assert.ok(fs.existsSync(atlas),atlas); }
    const raw=fs.existsSync(file) ? fs.readFileSync(file) : writePsdBuffer(model);
    const compressed=fs.existsSync(atlas) ? fs.readFileSync(atlas) : PNG.sync.write(sheet);
    verify(raw,model,compressed,sheet,action);
    if (!checkOnly) {
      if (!fs.existsSync(file)) fs.writeFileSync(file,raw,{flag:"wx"});
      if (!fs.existsSync(atlas)) fs.writeFileSync(atlas,compressed,{flag:"wx"});
    }
    console.log("%s   %d장, 체형과 꼬리, 러프, 빈 덧그리기와 시트 일치",action,frames.length);
  }
}
run().catch(error=>{ console.error(error); process.exitCode=1; });
