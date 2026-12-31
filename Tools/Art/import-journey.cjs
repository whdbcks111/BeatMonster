"use strict";
// 원화를 칸 순서로 분리한다. 크기를 맞출 동작은 posesAt에 따로 적는다.
// node Tools/Art/import-journey.cjs --out 새폴더   pngjs와 sharp가 필요하다.
const fs = require("node:fs");
const path = require("node:path");
const { PNG } = require("pngjs");
const { encodeFrame } = require("./canvas-frame.cjs");
const sharp = require("sharp");
const inputs = path.join(__dirname, "JourneySheets");
const index = process.argv.indexOf("--out");
const root = index > 0 && process.argv[index + 1];
const sheets = {
    SkillsPlume: "WingCharge",
    SkillsGlass: "SplitPrism SplitBlade GlassStar CrossShade ScarletPrism WatchingShard Backslash MirrorThrust TwinFlare",
    SkillsDarts: "WingSeed ScaleDart JetDart FlintDart SkimRock CopperDrill RivetDart BoltSpear DashBolt",
    SkillsGuard: "ShieldKnight CrackedKing FallenKing _ WingAim WingThrust HornCharge HornAim HornThrust",
    SkillsSilk: "CrossSting CrossPod BowSting EyePod NeedleFang ThreadHeart WatchCoal FoxMask SwiftFire",
    SkillsSiege: "PulleyBall SawHarpoon ShieldBolt GateClasp GateGem KeyBolt CrownLink ChainEcho _",
    SkillsWater: "RippleStone FoamCurl SurfKnife HighBreaker CapSeed SpringPuff DrawCut MoonReturn StarQuill",
    SkillsGrove: "FanPlume FlashQuill SwiftPad JellyBounce CoilFist DartSlime WingFist ThornVine QuickSlash",
    SkillsQuarry: "RootStone StoneHeart BasaltRidge CopperChunk RivetBall QuartzBurst ShellPlate HotSliver AmberBoulder",
    SkillsStorm: "WindDrill StormHail DiveBolt CloudSpark ThunderCloud DivePlumes DuskPlume DarkMoon MapleFlame",
    SkillsVolley: "MarchVane MarchHammer RallyVane RamBolt BlackFletch TwinPoint EchoFletch TowerBolt CrownArrow",
    journeyP1: "Village Mill Orchard Grove",
    journeyP2: "Jetty Viaduct Mine Pass",
    journeyP3: "Gate Cloister Gallery Throne",
    journeyP4: "Outpost Workshop Beacon Drawbridge",
    Charge: "ShieldDash DrakeDive TuskRush OwlSwoop",
    Company: "BowReady BowDraw BowLoose KnightRest _ _ Rack Lookout TallGlass",
    RoyalGuard: "KnightAim KnightThrust KnightCharge KnightFall",
    Aftermath: "RoundStone BrokenBell HearthAsh HearthEmber",
    Clash: "FistPress MushroomLunge ShieldRam MirrorLunge",
    CampShots: "ScoutArrow HeavyBolt PracticeBall Cocoon SilkTie HookSting Ember FoxFlame FireStream",
    ForcesFlat: "BriarSpike SeedShell Taproot Skipper RiverCrest DoubleWave Torrent BladeWind ShadeEdge",
    Works: "Thunderbolt MoonGust Resonance StoneChunk Crusher OreBit SteelPin CoalPan Clamp",
    Crossings: "River Pier Deck Thicket",
    Battalion: "GlassEdge TwinShard Rake BarbWeb TetherPoint RoyalArrow WallBolt WindCurl SealEcho",
    Maneuvers: "OwlRest OwlWind OwlFlap SpiderRest SpiderWind SpiderSpit Smash Dig SpreadWings",
    camp: "Cymbal Drumstick ClashPair WarDrum Yarn Needle SilkBow Bobbin Lantern Swallow Maple NightLamp RedBolt IronBall RopeKnot Winch",
    magic: "Fire Glob Thorn Magma Tide Spark Spirit Twin Shell",
    weapons: "Arrow Mace Axe Icicle Boulder Shot Sword Moon Hammer",
    links: "Chain Cuff Weight Shaft Grip Pommel Scales Fin Barb",
    siegeArt: "Ward WardHit WardCrack Grenade Bolt Cinder Shard Blast Spike",
    props: "Splash Vine Crag Cloud Wave Barrel Glass SunGate RuneGate",
    weald: "Quill PracticeSpear JellyFist LeafDart Chestnut Carrot Cap Spore Knife",
    summit: "Fry Bubble Surf StoneFist Wheelstone Flint Cog Screw Gale",
    keep: "WardKey NightQuill GlassShard DiamondCard JesterKnife Mallet Helm Bell WraithBlade",
    rigs: "Sling Bud SpringCap Winder Pincer Grille Eclipse Hat Padlock"
};

function read(file, count) {
    const sheet = PNG.sync.read(fs.readFileSync(path.join(inputs, file + ".png")));
    const { width:w, height:h, data } = sheet;
    // 물수제비 뒤의 작은 물방울까지 같은 칸에서 꺼낸다.
    const spray = file === "SkillsWater" || file === "SkillsDarts";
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
        if (tail >= (spray ? 64 : file === "ForcesFlat" ? 5200 : 7000)) parts.push({label, area:tail, x0,x1,y0,y1, x:(x0+x1)/2, y:(y0+y1)/2});
    }
    // 검기와 종소리는 몇 획이 떨어져 있다. 같은 칸의 획을 한 장에 담는다.
    if (spray || file === "ForcesFlat" || file === "Works" || file === "Battalion") {
        const cells = new Map();
        for (const part of parts) {
            const k = Math.floor(part.x*count/w) + count*Math.floor(part.y*count/h);
            const box = cells.get(k);
            if (!box) cells.set(k,part);
            else {
                box.x0 = Math.min(box.x0,part.x0); box.x1 = Math.max(box.x1,part.x1);
                box.y0 = Math.min(box.y0,part.y0); box.y1 = Math.max(box.y1,part.y1);
            }
        }
        if (cells.size !== count*count) throw new Error(file + "의 빈 칸을 확인하세요.");
        return {sheet, parts:Array.from({length:cells.size},(_,i)=>cells.get(i)), flags};
    }
    parts.sort((a,b)=>b.area-a.area);
    if (parts.length !== count*count)
        throw new Error(file + " 원화의 간격과 프레임 수를 확인하세요.");
    parts.sort((a,b)=>a.y-b.y);
    const rows=[];
    for(let i=0;i<count;i++)
        rows.push(...parts.slice(i*count, (i+1)*count).sort((a,b)=>a.x-b.x));
    return {sheet,parts:rows,flags};
}


const poses = [];
// 이전 보스 프레임을 지우지 않고, 같은 크기와 발 위치에 맞춰 교체 자세를 별도로 꺼낸다.
const posesAt = {
    WingCharge:[304,348,339],
    OwlRest:[620,536,432], OwlWind:[620,536,528], OwlFlap:[620,536,413],
    SpiderRest:[640,528,398], SpiderWind:[640,528,501], SpiderSpit:[640,528,347],
    Smash:[636,568,420], Dig:[632,520,406], SpreadWings:[616,524,469]
};
async function pose(key, frame) {
    const [w,h,tall] = posesAt[key];
    const png = await sharp(PNG.sync.write(frame))
        .resize(w - 8, tall, {fit:"inside"}).png().toBuffer();
    const art = PNG.sync.read(png);
    const output = new PNG({width:w, height:h});
    PNG.bitblt(art, output, 0, 0, art.width, art.height, Math.floor((w-art.width)/2), h-art.height-1);
    write(key, output);
}

let frames = 0;
function write(key, frame) {
    ++frames;
    if (!root) return;
    fs.mkdirSync(root, { recursive: true });
    const dest = path.join(root, key + ".png");
    const bytes = encodeFrame(key, frame);
    if (fs.existsSync(dest)) {
        if (!fs.readFileSync(dest).equals(bytes)) throw new Error("기존 파일을 유지합니다. 새 폴더를 지정하세요. " + dest);
    } else fs.writeFileSync(dest, bytes, { flag: "wx" });
}
for (const [file, names] of Object.entries(sheets)) {
    const keys = names.split(" ");
    const { sheet, parts, flags } = read(file, Math.sqrt(keys.length));
    parts.forEach((part, i) => {
        if (keys[i] === "_") return; // 기사의 대체 자세와 따로 던지지 않는 방패는 건너뛴다.
        const border = 4;
        const width = part.x1 - part.x0 + 1 + 2 * border;
        const height = part.y1 - part.y0 + 1 + 2 * border;
        const frame = new PNG({ width, height });
        // 다리 끝이 원화의 경계에 닿아도 바깥 여백은 투명하게 둔다.
        const left = Math.max(0, part.x0 - border), top = Math.max(0, part.y0 - border);
        PNG.bitblt(sheet, frame, left, top, Math.min(sheet.width, part.x1 + border + 1) - left,
            Math.min(sheet.height, part.y1 + border + 1) - top, left - part.x0 + border, top - part.y0 + border);
        // 산양의 뒷발과 분신의 칼끝은 사각형이 겹친다. 다른 칸의 선을 제외한다.
        if (file === "Clash" || file === "RoyalGuard") {
            for (let y=0; y<height; ++y) {
                for (let x=0; x<width; ++x) {
                    const p = part.x0-border+x + (part.y0-border+y)*sheet.width;
                    if (flags[p] && flags[p] !== part.label) frame.data.writeUInt32LE(0, (x+y*width)*4);
                }
            }
        }
        if (file === "Maneuvers" || file === "SkillsPlume") poses.push(pose(keys[i], frame));
        else write(keys[i], frame);
    });
}

const bands = {
    pathsArt: [["Paving", 17, 343], ["Trail", 372, 684], ["Roots", 700, 1024]],
    floorArt: [["Timber", 0, 256], ["Moss", 256, 512], ["Slate", 512, 768], ["Royal", 768, 1024]],
    wallsArt: [["MineWall", 0, 510], ["CastleWall", 512, 1024]]
};
for (const [file, regions] of Object.entries(bands)) {
    const sheet = PNG.sync.read(fs.readFileSync(path.join(inputs, file + ".png")));
    if (sheet.height !== 1024) throw new Error(file + " 원화 높이가 달라졌습니다.");
    for (const [key, y, end] of regions) {
        const frame = new PNG({width: sheet.width, height: end - y});
        PNG.bitblt(sheet, frame, 0, y, sheet.width, end - y, 0, 0);
        write(key, frame);
    }
}
// 첫 타 뒤에 남는 붉은 심은 작은 크기에서도 윤곽이 보이도록 따로 그렸다.
Promise.all([sharp(path.join(inputs, "CogCore.svg")).png().toBuffer(), ...poses]).then(([bytes]) => {
    write("CogCore", PNG.sync.read(bytes));
    console.log((root ? "그림 분리 완료 " : "원화 확인 완료 ") + frames + "장");
}).catch(error => {
    console.error(error.message);
    process.exitCode = 1;
});
