"use strict";
// 1채널, 44.1kHz. 멜로디와 겹치지 않는 짧은 타격음과 맞대는 동안의 마찰음.
// node Tools/Audio/export-foley.cjs   기존 파일은 --write를 줄 때만 교체한다.
const fs=require("node:fs"),path=require("node:path");
const target="Assets/Resources/BeatFoley";
const rate=44100,tau=2*Math.PI;
const sin=(t,f)=>Math.sin(t*tau*f);
const decay=(t,k)=>Math.exp(-t*k);
function sample(name,length,body,peak=.77,loop=false) {
  const file=path.join(target,name+".wav");
  if(fs.existsSync(file)&&!process.argv.includes("--write"))return;
  // 한 소리의 길이를 바꿔도 다음 소리의 노이즈가 달라지지 않게 따로 시작한다.
  let seed=15039,low=0,mid=0;
  for (const c of name) seed = (Math.imul(seed, 31) + c.charCodeAt(0)) >>> 0;
  const n=Math.round(rate*length),overlap=loop?Math.round(.04*rate):0;
  const data=new Float32Array(n+overlap);
  let max=0,rms=0;
  for(let i=0;i<data.length;i++) {
    const white=((seed=(Math.imul(seed,1664525)+1013904223)>>>0)/2147483648)-1;
    low+=(white-low)*.069;mid+=(white-mid)*.48;
    const t=i/rate,a=loop?1:Math.min(1,t*1400,(length-t)*70);
    const y=data[i]=body(t,mid-low,low,white-mid)*a;
    if(!loop) {max=Math.max(max,Math.abs(y));rms+=y*y;}
  }
  if(loop) {
    for(let i=0;i<overlap;i++) {
      const blend=i/(overlap-1)*Math.PI*.5;
      data[i]=data[n+i]*Math.cos(blend)+data[i]*Math.sin(blend);
    }
    const bias=data.subarray(0,n).reduce((a,v)=>a+v,0)/n;
    for(let i=0;i<n;i++) {
      data[i]-=bias;
      const y=data[i];
      max=Math.max(max,Math.abs(y));rms+=y*y;
    }
  }
  const buf=Buffer.alloc(44+n*2);
  buf.write("RIFF");buf.writeUInt32LE(36+n*2,4);buf.write("WAVEfmt ",8);
  buf.writeUInt32LE(16,16);buf.writeUInt16LE(1,20);buf.writeUInt16LE(1,22);
  buf.writeUInt32LE(rate,24);buf.writeUInt32LE(rate*2,28);
  buf.writeUInt16LE(2,32);buf.writeUInt16LE(16,34);buf.write("data",36);buf.writeUInt32LE(n*2,40);
  const gain=loop?Math.min(peak/max,.22/Math.sqrt(rms/n)):peak/max;
  for(let i=0;i<n;i++)buf.writeInt16LE(Math.round(data[i]*gain*32767),44+i*2);
  fs.mkdirSync(path.dirname(file),{recursive:true});fs.writeFileSync(file,buf);
  console.log(name,(10*Math.log10(rms*gain*gain/n)).toFixed(2)+" dB RMS");
}
// 전투 소리는 짧은 노이즈로 박을 찍고, 뒤의 파형으로 재질을 구분한다.
// 진동수는 Hz, 위상은 회전 수. 계단형 삼각파, 톱니파와 펄스 폭을 고정한 사각파를 쓴다.
const frac = x => x - Math.floor(x);
const tri = p => Math.round((1 - 4 * Math.abs(frac(p) - .5)) * 15) / 15;
const saw = p => 2 * frac(p) - 1;
const square = (p, duty = .25) => (frac(p) < duty ? 1 : -1) * .5 + (.5 - duty);
const drive = (x, gain = 2.25) => Math.round(Math.tanh(x * gain) * 63) / 63;
const fall = (t, base, bite, speed) => t * base + bite * (1 - decay(t, speed)) / speed;

// 시프트 레지스터로 만든 칩 노이즈. 타격, 쇳소리, 모래 마찰에 서로 다른 클럭을 건다.
const bits = new Int8Array(32767);
for (let i = 0, r = 1; i < bits.length; i++) {
  bits[i] = (r & 1) * 2 - 1;
  r = (r >> 1) | (((r ^ (r >> 1)) & 1) << 14);
}
const hiss = (t, clock, start = 820) => bits[(Math.floor(Math.max(0, t) * clock) + start) % bits.length];
const crack = (t, n, hi) => decay(t, 108) * drive(.74 * hi + .53 * n + .24 * hiss(t, 15100), 2);
const kick = (t, f) => drive(.74 * tri(fall(t, f, 172, 125)) + .24 * saw(t * (f + 4)), 2.7);
const clang = (t, f) => drive(.31 * square(t * f, .45) * square(t * f * 1.43, .5) * 3
  + .33 * tri(t * f * 2.62) + .16 * saw(t * f * 3.29), 2.1);

// 준비음은 타격보다 짧다. 베기 직전에는 두 날이 긁히고, 방어 직전에는 낮게 잠긴다.
sample("CueCut", .119, (t, n, b, hi) =>
  .82 * crack(t, n, hi) + .44 * decay(t, 34) * drive(.46 * saw(t * 473)
    + .29 * square(t * 661, .125) + .51 * n) * (t < .031 ? 1 : .42), .68);
sample("CueGuard", .153, (t, n, b, hi) =>
  .87 * crack(t, n, hi) + .62 * decay(t, 31) * drive(.51 * tri(t * 161)
    + .38 * square(t * 318, .375) + .21 * hiss(t, 2920)) + .22 * decay(t, 29) * clang(t, 717), .66);

sample("Hilt", .255, (t, n, b, hi) =>
  .96 * crack(t, n, hi) + .54 * decay(t, 36) * kick(t, 143)
    + .49 * decay(t, 21) * clang(t, 1215) + .18 * decay(t, 13) * clang(t, 771), .79);

// 검에 힘을 주는 동안만 판정음 아래에 마찰음을 깐다.
// 반복 지점의 앞뒤 40ms를 포개서 잡음도 음량이 꺼지는 틈 없이 이어지게 한다.
function scrape(name, filter, sound) {
  let low = 0;
  sample(name, 1.28, (t, n, b, hi) => {
    low += (sound(t, n, b, hi) - low) * filter;
    return low;
  }, .65, true);
}
scrape("Grind", .58, (t, n, b) => {
  const chatter = tri(21 * t + .12 * tri(7 * t));
  const pitch = 1296 * t + .24 * chatter + .14 * tri(t * 3.2);
  const steel = .28 * tri(pitch) * saw(371 * t) + .21 * square(pitch * 1.43, .37) * tri(782 * t)
    + .09 * tri(pitch * 2.1) + .15 * saw(t * 216) * tri(93 * t);
  const scrape = .12 * hiss(t, 8192) + .28 * n + .63 * b;
  return (.73 + .18 * chatter + .09 * tri(t * 43)) * drive(scrape + steel, 2.4);
});
scrape("ChainRattle", .72, (t, n, b) => {
  const joint = frac(17.4 * t + .11 * tri(2.1 * t));
  const catchLink = decay(joint, 5) * (.71 * clang(t, 739) + .28 * hiss(t, 5870));
  const drag = 1.06 * b + .14 * hiss(t, 2240) + .16 * tri(94 * t) + .14 * saw(132 * t) * tri(57 * t);
  return (.77 + .14 * tri(t * 9)) * drive(drag, 2.35) + catchLink;
});
scrape("ShaftDrag", .29, (t, n, b) => {
  const grooves = tri(36 * t + .23 * tri(t * 4.3));
  const grain = .28 * saw(188 * t + .19 * grooves) * tri(349 * t + .08 * tri(t * 3))
    + .16 * hiss(t, 3570) + .07 * tri(t * 714 + .09 * grooves);
  return (.71 + .21 * grooves + .08 * tri(t * 8)) * drive(.31 * n + .84 * b + grain, 2.12);
});
scrape("ScaleCrackle", .48, (t, n, b) => {
  const arc = tri(26 * t + .21 * tri(4 * t));
  const buzz = square(119 * t + .14 * arc, .31);
  const current = buzz * (.54 * tri(472 * t + .22 * tri(t * 5.2)) + .34 * hiss(t, 4713))
    + .18 * square(682 * t + .32 * arc, .21) * square(864 * t, .42);
  const brush = .18 * n + .37 * b + .18 * hiss(t, 12124) * (.5 + .5 * arc);
  return (.73 + .19 * arc + .08 * tri(56 * t)) * drive(current + brush, 2.53);
});

// 큰 소리를 반복하면 다음 박이 묻힌다. 거칠기는 잡음과 펄스 폭으로, 무게는 저역으로 구분한다.
scrape("StoneRoll", .26, (t, n, b) => {
  const grain = frac(14.1*t + .17 * tri(t * 3.6));
  const rub = .21 * hiss(t, 892) + .51 * b + .097 * tri(78*t + .073 * saw(193*t));
  return drive(rub, 2.1) + decay(grain, 7) * (.57 * saw(117*t) + .49 * hiss(t, 2520) + .7 * n);
});
scrape("RiverRush", .55, (t, n, b) => {
  const surge = .74 + .14 * tri(t * 3.1) + .09 * tri(t * 6.84);
  return surge * drive(.76 * b + .32 * n + .08 * hiss(t, 5760), 1.43)
       + .035 * sin(t, 487) * tri(t * 18);
});
scrape("Furnace", .41, (t, n, b, hi) => {
  const coal = frac(t * 13.7 + .22 * tri(t * 4.2));
  const flame = drive(.8 * b + .1 * square(t * 83, .36) + .12 * hiss(t, 653), 2);
  return (.79 + .14 * tri(t * 8.7)) * flame + decay(coal, 19) * (.72 * hi + .42 * hiss(t, 12000));
});
scrape("Hooves", .26, (t, n, b) => {
  const drag = tri(t * 32 + .26 * tri(t * 6.7));
  return drive(.51 * b + .24 * tri(t * 74 + .17 * drag) + .18 * saw(t * 126) * square(t*46,.4)
         + .16 * hiss(t, 1914) + .1 * n) * (.71 + .21 * drag);
});
scrape("SilkPull", .31, (t, n, b) => {
  const strain = sin(t, 4.7) * .15 + tri(18*t) * .048;
  return drive(.24 * n + .31 * b + .16 * tri(t * 348 + strain) * saw(t * 457)
       + .08 * hiss(t, 3550) + .09 * square(t * 203 + strain, .14));
});
scrape("GelPull", .23, (t, n, b) => {
  const swell = .18 * tri(t * 7.3) + .11 * tri(t * 11.2);
  return drive(.59 * b + .19 * tri(130*t + swell) + .08 * square(226*t + swell * 2,.51)
       + .13 * hiss(t, 521), 1.72);
});
scrape("WingRush", .32, (t, n, b) => {
  const back = Math.pow(.5 + .5 * sin(t, 6), 2);
  return (.47 + .51 * back) * drive(.22 * n + .87 * b + .12 * hiss(t, 3225), 2.2)
    + .08 * saw(t * 157) * tri(t * 71);
});
scrape("BellRing", .45, (t, n, b) => {
  const iron = .25 * tri(t * 156) + .14 * tri(t * 316) + .063 * saw(t * 431) + .073 * tri(t * 622);
  return (.78 + .14 * sin(t, 5.8)) * drive(iron + .38 * b + .19 * n, 1.86);
});

sample("RimTap", .107, (t,n,b,hi) => .63 * crack(t,n,hi) + .62 * decay(t,46) * drive(
   .54 * tri(fall(t,246,83,105)) + .34 * square(417*t,.17) + .12 * hiss(t,4550)), .69);
sample("WarCall", .195, (t,n,b,hi) => .78 * crack(t,n,hi) + .75 * decay(t,19) * kick(t,97)
    + .27 * decay(t,22) * tri(157 * t), .74);
sample("WoodKnock", .17, (t,n,b,hi) => .82 * crack(t,n,hi) + .72 * decay(t,27) *
    drive(.63 * tri(fall(t,128,81,79)) + .43 * saw(275*t) * tri(732*t) + .44 * hiss(t,5832)), .79);
sample("SplashHit", .24, (t,n,b,hi) => .8 * crack(t,n,hi) + .55 * decay(t,33) * kick(t,147)
    + .62 * decay(t,14) * drive(.48*n + 1.12*b + .09 * hiss(t,9493), 1.74), .8);
sample("TollHit", .32, (t,n,b,hi) => .91 * crack(t,n,hi) + .52 * decay(t,24) * kick(t,155)
    + .52 * decay(t,12) * drive(.43 * tri(316*t) + .24 * saw(431*t) + .22 * square(662*t,.38)), .75);

// 첫 타는 마무리 참격과 겹친다. 조금 늦게 종이 갈라지고 바닥에서 갑옷이 두 번 울린다.
sample("BronzeFall", 1.16, (t,n,b,hi) => {
  const bell = .39 * tri(t*158) + .23 * tri(t*377) + .12 * saw(t*689) + .13 * square(t*144,.22);
  let v = decay(t,3.9) * drive(bell + .08*n,1.75);
  for (const [i,start] of [.061,.143,.337,.583,.761].entries()) {
    const dt=t-start;
    if (dt <= 0) continue;
    const ring=drive(.43*tri(dt*(278+112*i)) + .33*saw(dt*(715-32*i)) + .39*hiss(t,8250-430*i),1.95);
    const hit=crack(dt,n,hi)+.63*kick(dt,71-3*i)*decay(dt,26);
    v+=(i===0 || i===3 ? .66 : .38)*(hit+ring*decay(dt,12+2*i));
  }
  return v;
}, .79);

sample("Stone", .23, (t, n, b, hi) =>
  .93 * crack(t, n, hi) + .77 * decay(t, 28) * kick(t, 98)
    + .41 * decay(t, 18) * drive(.6 * hiss(t, 2560) + 1.5 * b + .23 * saw(t * 307))
    * (.53 + .45 * tri(t * 63)), .78);

sample("Jelly", .174, (t, n, b, hi) => {
  const r = Math.max(0, t - .026);
  return .82 * crack(t, n, hi) + .58 * decay(t, 39) * kick(t, 176)
    + (r > 0 ? .33 * decay(r, 35) * drive(.38 * saw(r * 152) + .56 * b
      + .42 * hiss(r, 3300, 1905)) : 0);
}, .79);

sample("Counter", .31, (t, n, b, hi) => {
  const r = Math.max(0, t - .019);
  return .87 * crack(t, n, hi) + .64 * decay(t, 29) * kick(t, 123)
    + .52 * decay(t, 24) * clang(t, 958)
    + .45 * decay(r, 19) * drive(.8 * n + .37 * saw(t * 241)
      + .24 * square(t * 485, .125)) * Math.min(1, r * 101);
}, .8);

sample("Whoosh", .141, (t, n, b, hi) =>
  drive(.58 * n + .81 * b + .22 * hi + .17 * hiss(t, 6400) + .09 * saw(177 * t), 2)
    * Math.min(1, t * 53) * decay(t, 28), .49);

sample("Break", .255, (t, n, b, hi) => {
  const shatter = Math.pow(.5 + .5 * saw(t * 61), 2);
  return .9 * crack(t, n, hi) + .54 * decay(t, 35) * kick(t, 127)
    + .55 * decay(t, 17) * drive(.48 * hiss(t, t < .06 ? 12544 : 5270)
      + .56 * n + .35 * saw(t * 103)) * (.43 + shatter);
}, .78);

// 참격 뒤 파열과 낙하를 나눈다. 충돌의 첫 샘플이 보스 처치 박이다.
sample("Finisher", .93, (t, n, b, hi) => {
  const r = Math.max(0, t - .078), land = Math.max(0, t - .632);
  const rubble = .34 * hiss(r, r < .16 ? 9240 : 4250) + .54 * n + .71 * b;
  const burst = r > 0 ? drive(rubble + .56 * tri(fall(r, 57, 109, 22)) + .24 * saw(r * 118), 3)
    * (.45 + .21 * tri(17 * r) ** 2) * decay(r, 7.7) : 0;
  return .84 * crack(t, n, hi) + .61 * decay(t, 21) * kick(t, 108)
    + .39 * decay(t, 16) * clang(t, 1388) + burst
    + (land > 0 ? .42 * decay(land, 18) * (kick(land, 73) + .46 * n) : 0);
}, .86);

// 두 박마다 별이 찍히도록 한 칸을 150 ms로 잡는다. 단음 글리산도 없이 짧은 화음으로 끝낸다.
sample("Clear", 1.21, (t, n, b, hi) => {
  const i = Math.min(7, Math.floor(t / .15)), r = t - i * .15;
  const note = semitone => 130.81278265 * 2 ** (semitone / 12);
  const lead = note([12, 19, 24, 19, 28, 26, 31, 31][i]);
  const harmony = note([7, 12, 16, 12, 19, 17, 24, 24][i]);
  const bass = note([0, 0, 4, 4, -5, -5, 0, 0][i]);
  const age = i === 7 ? r + .15 : r;
  const gate = Math.min(1, age * 600, Math.max(0, ((i >= 6 ? .3 : i % 2 ? .095 : .139) - age) * 110));
  const brass = .37 * square(age * lead, .375) + .16 * saw(age * harmony);
  const drum = i % 2 === 0 ? .45 * decay(r, 39) * kick(r, 86) : .2 * decay(r, 37) * hiss(r, 8200);
  return .48 * drive(gate * brass * (.52 + .48 * decay(age, 10)) +
    .21 * tri((t % .30) * bass) * Math.min(1, (t % .30) * 310, (.30 - t % .30) * 135)
    + drum, 2.1) * Math.min(1, (1.21 - t) * 7);
}, .55);
// 보정용 클릭은 입력을 잴 때 파일 앞의 무음이 지연에 더해지지 않도록 바로 시작한다.
sample("Measure",.089,(t,n)=>decay(t,75)*(.38*n+.58*sin(t,1740))+
    decay(t,43)*(.58*sin(t,870)+.16*sin(t,2610)),.73);

// 메뉴의 짧은 스위치음. 음을 이어 올리지 않고 펄스 길이, 댐핑, 접점의 수로 나눈다.
function key(t, f, damping, clock = 9000) {
  return t < 0 ? 0 : Math.min(1, t * 3400) * decay(t, damping) * drive(
    .30 * tri(f * t) + .19 * square(f * 2 * t, .125) + .13 * saw(f * 3 * t)
    + .58 * hiss(t, clock) * decay(t, 165), 2.4);
}
const latch = (t,f,clock) => key(t,f,72,clock) + .52 * key(t-.017,f*.5,69,clock*.61);
sample("UI/Hover", .039, (t,n) => .48 * key(t, 839, 141, 6100) + decay(t,172) * n, .30);
sample("UI/Push", .067, (t,n) => latch(t, 339, 11900) + .2 * n * decay(t,49), .48);
sample("UI/Step", .085, (t,n) => key(t, 419, 62) + .47 * key(t-.022,630,87,13200)
    + .16 * n * decay(t,67), .50);
sample("UI/Tick", .033, (t,n) => key(t, 529, 153, 7750) + .21 * n * decay(t,170), .33);
sample("UI/Confirm", .144, (t,n) => .81 * latch(t,390,12400) + .66 * key(t-.045,587,39)
    + .32 * key(t-.045,294,41,4350) + .11 * n * decay(t,61), .56);
sample("UI/Back", .119, (t,n) => .79 * key(t,392,89) + .68 * key(t-.032,196,42,3720)
    + .22 * n * decay(t,48), .54);
sample("UI/Play", .120, (t,n) => .65 * key(t,262,38,6280) + .50 * key(t,393,42,13800)
    + .24 * decay(t,99) * n, .51);
sample("UI/Pause", .099, (t,n) => latch(t,279,6010) + .48 * key(t-.04,279,90,8110)
    + .18 * decay(t,62) * n, .48);
sample("UI/Add", .078, (t,n) => key(t,485,63,14690) + .60 * key(t-.016,725,71)
    + .09 * decay(t,50) * n, .48);
sample("UI/Erase", .097, (t,n) => key(t,233,62,3510) + .48 * key(t-.025,155,58,2800)
    + .4 * decay(t,46) * drive(n * saw(t*62)), .51);
sample("UI/Warn", .154, (t,n) => .56 * key(t,163,48,3320) + .47 * key(t,176,46,4500)
    + .7 * key(t-.065,159,54,4210) + .15 * n * decay(t,51), .54);
