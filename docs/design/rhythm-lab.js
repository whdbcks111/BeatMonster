"use strict";

// 문서용 자동 시연. 판정 시각과 위치를 현재 음원 시각에서 직접 계산한다.
const el = id => document.getElementById(id);
const music = el("music");
const art = [
  ["Slime/Slime_Display", "SlimeBall", "SlimeArrow", 44, 45],
  ["Mushboom/Mushboom_Display", "MiniMushroomWarrior", "MushroomPoison", 80, 81.5],
  ["GuardianOfGrassland/GuardianOfGrassLand_Display", "Flower", "Stone", 152, 156]
];
const clipPath = "../../Assets/05.Sounds/Clips/";
const colors = {D: "#8bbcff", A: "#ffbf7a", C: "#82e5c2"};
const clicks = Array.from({length: 4}, () => new Audio(clipPath + "SFX/HitSound/Snare.mp3"));
const guidePools = {};
for (const [kind, file] of Object.entries({A:"BaseAttack.ogg", D:"BaseDefend.ogg", C:"Snare.mp3"})) {
  guidePools[kind] = Array.from({length: 4}, () => new Audio(clipPath + "SFX/HitSound/"+file));
}
for(const file of ["Hilt","Stone","Jelly","Counter"]) {
  guidePools[file]=Array.from({length:2},()=>new Audio("../../Assets/Resources/BeatFoley/"+file+".wav"));
}
let guideBeats = [], guideCursor = 0, lastGuideBeat = -Infinity;
function silenceGuides() {
  for (const pool of Object.values(guidePools)) pool.forEach(audio=>audio.pause());
}
function playGuides() {
  if (music.seeking) return;
  if (el("guide").checked) {
    for (const [b,k,volume] of guideBeats) {
      if (b<=lastGuideBeat || b>beat || beat-b>.18) continue;
      const pool = guidePools[k], sound = pool[guideCursor++ % pool.length];
      sound.currentTime = 0;
      sound.volume = volume;
      sound.play().catch(()=>{});
    }
  }
  lastGuideBeat = beat;
}
const modes = Array.from(document.querySelectorAll("[data-mode]"));
const modesText = {
  old: ["판정까지 남은 박 수에 비례해 이동합니다.", "화면비 16:9에서 계산한 기존 수평 이동입니다. 첫 탄 이전과 구간 밖의 탄은 생략했습니다."],
  flight: ["입력은 그대로 두고 비행만 바꿨습니다.", "방어는 3박 동안 높이 떠서 내려옵니다. 공격은 2.5박 동안 움츠렸다 튀어나옵니다. 마지막 1박의 수평 이동은 같습니다."],
  draft: ["첫 마디는 듣고 다음 마디에 답합니다.", "방어로는 적의 공격을 튕겨 보내고, 공격으로는 다가오는 적이나 핵을 베어 없앱니다. 보스가 먼저 보여 준 박을 따라가 보세요."]
};
const holds = [
  ["젤리 창", "늘어난 젤리 창을 검으로 눌러 버팁니다. 마지막 방울이 닿으면 창이 튕겨 나갑니다."],
  ["검 맞대기", "꼬마 기사의 대검을 받아 버팁니다. 갓의 무늬가 하나씩 꺼지고 마지막에 검을 밀어냅니다."],
  ["바위 사슬", "한 줄로 이어진 바위를 검으로 깨뜨립니다. 끝의 금속 띠가 닿으면 남은 돌을 튕겨 냅니다."]
];
const clamp = (n, min = 0, max = 1) => Math.min(max, Math.max(min, n));
const images = {};
let level, boss, startHold, endHold, notes, cues, beat, mode = "draft";
let playing = false, previousTick = -1, ready = false, firstPlay = true;
let raf, tickIndex = 0, cueStart = 0;

function picture(path) {
  if (!images[path]) {
    const img = new Image();
    images[path] = img;
    img.onload = () => { if (level) {render();diagram();} };
    img.src = "../../Assets/03.Graphics/" + path + ".png";
  }
  return images[path];
}
const sky = picture("Background/Sky");
const ground = picture("Ground/Ground");
function seconds(b) { return level.offset + b * 60 / level.bpm; }
function lead(note) { return mode === "old" ? level.lead : note[1] === "D" ? 3 : 2.5; }
function selectMode(next, jump) {
  mode = next;
  const proposed = next === "draft" || next === "hold";
  notes = (proposed ? level.draft : level.original).map(([b, k]) => [b, k, b]);
  cues = proposed ? level.cues : [];
  if (mode === "hold") {
    notes = notes.filter(([b]) => b <= startHold || b > endHold);
    notes.find(([b]) => b === startHold)[2] = endHold;
  }
  // 원본 머쉬-붐은 두 종류의 탄 모두 BaseAttack을 쓴다.
  silenceGuides();
  guideBeats = cues.map(b=>[b,"C",.16]);
  for (const [b,k,end] of notes) {
    if(end>b) {
      const sound=["Jelly","Hilt","Stone"][examples.indexOf(level)];
      guideBeats.push([b,sound,.4]);
      for(let i=b+.5;i<end-.19;i+=.5)guideBeats.push([i,sound,.19]);
      guideBeats.push([end,"Counter",.5]);
    } else guideBeats.push([b, !proposed && level===examples[1] ? "A" : k, .34]);
  }
  lastGuideBeat = beat;
  for (const btn of modes) btn.setAttribute("aria-pressed", btn.dataset.mode === next);
  const hold = holds[examples.indexOf(level)];
  el("summary").textContent = mode === "hold" ? hold[0] + "　" + startHold + " ~ " + endHold + "박" : modesText[mode][0];
  el("caption").textContent = mode === "hold" ?
    hold[1] + ` 방어를 ${Math.round((endHold-startHold)*60000/level.bpm)}ms 동안 유지하면 자동으로 끝납니다.` : modesText[mode][1];
  if (level===examples[1]) el("caption").textContent += proposed ?
    " 베기와 튕기기는 다른 소리로 들립니다." : " 원본처럼 공격과 방어에 같은 타격음을 씁니다.";
  el("info").textContent = `원본 ${level.original.length}타  →  선택 ${notes.length}타`;
  if (mode === "hold" && jump) {
    cueStart = startHold - 3;
    seek(playing ? cueStart : startHold + (endHold - startHold) * .3);
    firstPlay = !playing;
  } else if (firstPlay) cueStart = level.start;
  render();
}

function selectLevel() {
  pause();
  const index = Number(el("level").value);
  level = examples[index];
  modes[3].textContent = holds[index][0];
  const a = art[index];
  boss = picture("Boss/" + a[0]);
  [startHold,endHold] = a.slice(3);
  const possible = level.draft.some(([b,k])=>b===startHold && k==="D");
  modes[3].disabled = !possible;
  if (!possible && mode==="hold") mode="draft";
  el("status").textContent = possible ? "" : "이 구간의 긴 방어 시작 박에 방어 노트가 없습니다.";
  const peaks = level.candidates.slice(0, 2).map(p => p.refined ?? p.bpm);
  el("tick").replaceChildren(new Option("끔", "0"), ...peaks.map(b => new Option(b + " BPM", String(b))));
  el("bpm").textContent = `${level.music.replace(".mp3","")}　기존 채보 ${level.bpm} BPM`;
  el("candidates").textContent = `음원 후보 순위　${peaks.join(" → ")} BPM. 클릭음만 바뀌며 노트 위치와 곡의 속도는 유지됩니다.`;
  firstPlay = true;
  ready = false;
  el("play").disabled = true;
  music.src = clipPath + "BGM/" + level.music;
  music.playbackRate = Number(el("speed").value);
  music.volume = .57;
  cueStart = level.start;
  beat = level.start + 5.25;
  selectMode(mode, mode === "hold");
}

function seek(b) {
  beat = clamp(b, level.start, level.start + 32);
  firstPlay = false;
  if (ready) music.currentTime = seconds(beat);
  previousTick = -1;
  lastGuideBeat = beat - .001;
  silenceGuides();
  render();
}
function pause() {
  cancelAnimationFrame(raf);
  music.pause();
  silenceGuides();
  clicks.forEach(c => c.pause());
  playing = false;
  el("play").textContent = "재생";
}
async function play() {
  if (firstPlay) seek(cueStart);
  if (beat >= level.start + 31.99) seek(level.start);
  try {
    playing = true;
    el("play").textContent = "일시정지";
    await music.play();
    if (playing) frame();
  } catch (e) {
    if (e.name === "AbortError") return;
    pause();
    el("status").textContent = "음원을 재생할 수 없습니다. 저장소 폴더 안에서 이 문서를 열어 주세요.";
  }
}
function frame() {
  if (!playing) return;
  beat = clamp((music.currentTime - level.offset) * level.bpm / 60, level.start, level.start + 32);
  if (beat >= level.start + 32) {
    if (el("loop").checked) seek(level.start);
    else { pause(); render(); return; }
  }
  const bpm = Number(el("tick").value);
  playGuides();
  if (bpm && !music.seeking) {
    const target = (beat - level.start) * bpm / level.bpm;
    const index = Math.floor(target);
    if (index !== previousTick && target - index < .18) {
      const click = clicks[tickIndex++ % clicks.length];
      click.volume = index % 4 === 0 ? .25 : .15;
      click.currentTime = 0;
      click.play().catch(() => {});
    }
    previousTick = index;
  }
  render();
  raf = requestAnimationFrame(frame);
}

function surface(id) {
  const canvas = el(id), w = canvas.clientWidth, h = canvas.clientHeight;
  const d = Math.min(devicePixelRatio || 1, 2);
  if (canvas.width !== Math.round(w*d) || canvas.height !== Math.round(h*d)) {
    canvas.width = Math.round(w*d); canvas.height = Math.round(h*d);
  }
  const ctx = canvas.getContext("2d");
  ctx.setTransform(d,0,0,d,0,0);
  ctx.clearRect(0,0,w,h);
  return [ctx,w,h];
}
function sprite(g, image, x, y, width, height) {
  if (image.naturalWidth) g.drawImage(image,x,y,width,height);
}
function line(g,x1,y1,x2,y2,color,width) {
  g.strokeStyle = color; g.lineWidth = width;
  g.beginPath(); g.moveTo(x1,y1); g.lineTo(x2,y2); g.stroke();
}
function arc(g,x,y,r,color,width,fraction = 1) {
  g.beginPath(); g.arc(x,y,r,-Math.PI/2,Math.PI*(2*fraction-.5));
  g.strokeStyle = color; g.lineWidth = width; g.stroke();
}
function mark(g,k,x,y,r) {
  g.beginPath();
  if (k === "C") { arc(g,x,y,r,colors.C,2); return; }
  const parts = k === "D" ? 8 : 4;
  for (let i = 0; i < parts; i++) {
    const a = i * 2 * Math.PI / parts, l = parts === 8 && i%2 ? r*.46 : r;
    g.lineTo(x+Math.cos(a)*l,y+Math.sin(a)*l);
  }
  g.closePath(); g.fillStyle = colors[k]; g.fill();
}
function drawTimeline() {
  const [g,w,h] = surface("score");
  const left = 43, right = w - 5;
  const x = b => left + (b-level.start)*(right-left)/32;
  const marker = clamp((right-left)/32*.25,2.4,5.7);
  g.font = "12px sans-serif";
  g.fillStyle = "#b6bfce";
  for (const [i,label] of ["강세","원본","선택"].entries()) g.fillText(label,0,53+36*i);
  for (let i = 0; i < 8; i++) {
    const b = level.start + 4*i;
    g.fillStyle = "#b6bfce";
    if (w > 360 || i % 2 === 0) g.fillText(b + "",x(b),18);
    for (let j = 0; j < 4; j++) {
      line(g,x(b+j),26,x(b+j),h-7,j ? "#30343c" : "#505764",1);
    }
    for (let j = 0; j < 8; j++) {
      g.fillStyle="#8495a5";
      g.fillRect(x(b+j*.5),63-level.accents[i][j]*32,Math.max(1,(right-left)/80),level.accents[i][j]*32);
    }
  }
  for (const [b,k] of level.original) mark(g,k,x(b),85,marker);
  for (const b of cues) mark(g,"C",x(b),121,marker);
  for (const [b,k,end] of notes) {
    if (end>b) {line(g,x(b),121,x(end),121,colors.D,marker);arc(g,x(end),121,marker,colors.D,2);}
    mark(g,k,x(b),121,marker);
  }
  line(g,x(beat),23,x(beat),h-4,"#fff",1.6);
}

// 마지막 한 박은 남은 시간과 수평 거리를 같은 비율로 줄인다.
function remaining(q,k) {
  if (mode === "old") return q / level.lead;
  if (q <= 1) return q * .34;
  const t = clamp((q - 1) / (k === "D" ? 2 : 1.5));
  return .34 + .66 * (k === "D" ? t : t + .58*t*t*(1-t) - .22*t*(1-t));
}

function sparks(g,x,y,s,p) {
  g.save();
  g.translate(x,y);
  for (let j=0; j<13; j++) {
    const a = j*2.4, t=(p*2.75+j*.31)%1, r = s*(8+t*(30+10*Math.cos(j*2)));
    g.globalAlpha = 1-t;
    line(g,Math.cos(a)*r*.48,Math.sin(a)*r*.48,Math.cos(a)*r,Math.sin(a)*r,
         j%2 ? "#ffac24" : "#fff6cb",s*(j%3+1));
  }
  g.restore();
  oval(g,x,y,4*s,4*s,"#fffce9");
}

function drawLongAttack(g,position,contactX,contactY,floor,s) {
  const kind=examples.indexOf(level), q=startHold-beat, length=endHold-startHold;
  const progress=clamp(-q/length), done=beat-endHold;
  if(q>3 || done>.78) return;
  const x=position(Math.max(q,0),"D"), jump=clamp(q/3);
  const y=contactY-Math.sin(Math.PI*jump)*62*s;
  const inLock = q<=0 && done<0;
  const push = clamp(done/.78);
  g.save();
  if (done>=0) {
    g.translate(contactX+(position(3,"D")-contactX)*push,contactY-s*118*4*push*(1-push));
    g.rotate(3.8*push);
    g.scale(1-.65*push,1-.65*push);
    g.translate(-contactX,-contactY);
    g.globalAlpha=1-push**4;
  }
  if (kind===1) {
    greatsword(g,x,y,s,progress,inLock ? -.04 * Math.sin(progress*Math.PI*6) : -.16*jump);
  } else {
    const stone=kind===2;
    const count=Math.max(3,Math.ceil(length*5));
    const knot = picture(stone?"Note/Stone":"Note/SlimeBall");
    const segments=[];
    if (inLock && progress>0) segments.push({xx:contactX,yy:contactY,i:-1});
    for (let i=0;i<=count;i++) {
      const dt=q+length*i/count;
      if (dt>3 || (dt<0 && done<0)) continue;
      if (done>=0 && i!==count) continue;
      const u=clamp(dt/3), phase=stone?i*1.27:i*.74;
      const xx=position(Math.max(0,dt),"D");
      const yy=contactY-Math.sin(Math.PI*u)*(62+Math.sin(phase-beat*3)*13)*s;
      segments.push({xx,yy,i});
    }
    linkedBody(g,stone,segments,count,s,beat);
    if(inLock) {
      const t=(progress*count)%1;
      for(let i=0;i<4;i++) {
        const a=(i-.7)*1.11;
        const size = (1-t)*s*(stone?27:44);
        sprite(g,knot,contactX+s*t*60*Math.cos(a),contactY-s*t*64*Math.sin(a)+s*65*t*t,size,size);
      }
    }
  }
  g.restore();
  if (inLock || (done>=0 && done<.25)) sparks(g,contactX,contactY,s,beat-startHold);
}

function drawArena() {
  const [g,w,h] = surface("arena");
  const scale = Math.min(w/950,h/245), floor = h*.84;
  const x0 = .152*w, x1 = .805*w, y = floor-47*scale, size = 21*scale;
  const position = (q,k) => x0+(x1-x0)*remaining(q,k);
  const last = notes.filter(n=>n[0]<=beat).at(-1);
  const age = last ? beat-last[0] : 20;
  const held = notes.find(([b,,end])=>end>b && b<=beat && beat<end);
  const counter = notes.filter(([,k,end])=>k==="D"&&end<=beat).at(-1);
  const sinceParry = counter ? beat-counter[2] : Infinity;
  const pulse = Math.max(0,1-(beat%1)*3);
  const follow = el("camera").checked;
  const zoom = follow ? .04 * Math.sin(Math.PI*clamp((beat-level.start)/4)) +
    .06 * Math.sin(Math.PI*clamp(sinceParry/1.5)) + (mode==="hold" ?
      .12 * Math.sin(Math.PI*clamp((beat-startHold+.5)/(endHold-startHold+1))) : 0) : 0;
  const kind=examples.indexOf(level);
  landscape(g,w,h,floor,scale,zoom);
  if(!held) stick(g,x0,y,floor,scale,held,last,age,notes.find(n=>n[0]>beat));
  const bossHeight = (level === examples[2] ? 185 : 132)*scale;
  const bossWidth = bossHeight * (boss.naturalWidth/(boss.naturalHeight || 1));
  const cueAge = beat - (cues.filter(b=>b<=beat).at(-1) ?? -99);
  const reaction = Math.max(0,1-Math.abs(sinceParry-.83)*4);
  const lift = Math.sin(Math.PI*clamp(cueAge/.65))*21*scale;
  const bx = w*.896 - bossWidth/2 + reaction*9*scale;
  sprite(g,boss,bx,floor-bossHeight-lift+pulse*4*scale,bossWidth,bossHeight-pulse*4*scale);
  if (cueAge < .64) {
    arc(g,w*.89,floor-bossHeight*.58,(42+cueAge*70)*scale,"#197f68",3*scale);
  }
  if (follow && sinceParry < 1.3 && sinceParry>.8) {
    arc(g,w*.86,y,(sinceParry-.8)*95*scale,"#fffbdf",4*scale);
  }
  if (mode === "hold") drawLongAttack(g,position,x0,y,floor,scale);
  if(held) stick(g,x0,y,floor,scale,held,last,age,null);
  let seen = 0;
  for (const n of notes) {
    const [b,k,end] = n;
    const q = b-beat, t = q/lead(n);
    if (q>lead(n) || end<=beat) continue;
    seen++;
    if (end>b) continue;
    const xx = position(q,k);
    const yy = y - Math.sin(Math.PI*clamp(t))*scale*(mode === "old" ? (k==="D"?13:4) : k==="D"?68:14);
    const s=scale*(mode==="old"?.76:1);
    if(k==="A") cuttable(g,kind,xx,yy,s,beat);
    else dart(g,kind,xx,yy,s,mode==="old"?0:.26*Math.cos(t*Math.PI));
  }
  if (el("impact").checked) {
    for (const [b,k,end] of notes) {
      const u = (beat-b)/.8;
      if (u < 0 || u>=1 || end!==b) continue;
      if (k==="D") {
        dart(g,kind,x0+u*(w*.87-x0),y-Math.sin(Math.PI*u)*126*scale,scale*(1-.5*u),.48*Math.cos(Math.PI*u),true);
        if(u<.26) sparks(g,x0,y,scale,u);
      } else if (u<.77) {
        g.save();
        const t=clamp((u-.05)/.72);
        g.globalAlpha=1-t*t;
        cuttable(g,kind,x0+t*48*scale,y-28*scale*Math.sin(t*Math.PI)+scale*31*t*t,scale*(1-t*.25),b,t*1.7);
        if(u<.27) {
          const len=(.6+u*5)*size;
          line(g,x0-len,y+len*.75,x0+len,y-len*.75,"#fff8d0",4*scale);
          sparks(g,x0,y,scale,u);
        }
        g.restore();
      }
    }
  }
  el("badge").textContent = held ? `버티기　${(held[2]-beat).toFixed(2)}박` :
    (cues.length && beat<level.start+4) ? "보스 시범" : `판정 대상 ${seen}개`;
}
function render() {
  el("time").textContent = beat.toFixed(2) + " 박　" + seconds(beat).toFixed(2) + " 초";
  el("position").value = beat - level.start;
  drawArena();drawTimeline();
}
el("play").onclick = () => playing ? pause() : play();
el("rewind").onclick = () => seek(level.start);
el("level").onchange = selectLevel;
el("position").oninput = e => seek(level.start + Number(e.target.value));
el("speed").onchange = e => {music.playbackRate = Number(e.target.value);};
el("tick").onchange = () => { previousTick = -1; };
for (const id of ["camera","impact","run","shine","sameSkin"]) el(id).onchange=()=>{render();diagram()};
el("gray").onchange=()=>document.body.classList.toggle("mono",el("gray").checked);
el("shapes").ontoggle=diagram;
if(location.hash==="#shapes") el("shapes").open=true;
el("guide").onchange = silenceGuides;
function scrub(e) {
  const rect = el("score").getBoundingClientRect();
  seek(level.start + clamp((e.clientX-rect.left-43)/(rect.width-48))*32);
}
el("score").onpointerdown = e => {el("score").setPointerCapture(e.pointerId);scrub(e);};
el("score").onpointermove = e => {if(el("score").hasPointerCapture(e.pointerId))scrub(e);};
for (const btn of modes) btn.onclick = () => selectMode(btn.dataset.mode,true);
music.onloadedmetadata = () => {
  ready = true;
  music.currentTime = seconds(beat);
  el("play").disabled = false;
};
music.onerror = () => { el("status").textContent = "음원을 찾지 못했습니다. 저장소의 Assets 폴더 위치를 확인해 주세요."; };
window.addEventListener("resize", ()=>{render();diagram();});
document.addEventListener("visibilitychange",()=>{if(document.hidden) pause();});
if (location.hash==="#hold") mode="hold";
selectLevel();
