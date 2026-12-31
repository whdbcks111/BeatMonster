"use strict";
// 편집기 타임라인용 8열 6행 그림. 게임이 읽는 순서는 EditorMarkers.cs에서 정한다.
// node Tools/Art/timeline-icons.cjs [--out 경로] [--write]   sharp가 필요하다.
const fs = require("node:fs");
const path = require("node:path");
const sharp = require("sharp");
const index = process.argv.indexOf("--out");
const dest = index < 0 ? "Assets/Resources/BeatArt/UI/Markers.png" : process.argv[index + 1];
const dark = "#171b22";
const white = "#ffffff";
const stroke = (d, color, width) =>
    `<path d="${d}" fill="none" stroke="${color}" stroke-width="${width}" stroke-linecap="round" stroke-linejoin="round"/>`;
const cut = (d, width = 2.1) => stroke(d, dark, width);
const line = (d, width = 2.6) => stroke(d, dark, width + 2.8) + stroke(d, white, width);
const fill = d => `<path d="${d}" stroke="${dark}" stroke-width="2.2" stroke-linejoin="round" fill="${white}" fill-rule="evenodd"/>`;
const disc = (x, y, r, style = "") =>
    `<circle cx="${x}" cy="${y}" r="${r}" fill="${white}" stroke="${dark}" stroke-width="2" ${style}/>`;
const rays = "M12 3V5M12 19V21M3 12H5M19 12H21M5.5 5.5L7 7M17 17L18.5 18.5M5.5 18.5L7 17M17 7L18.5 5.5";
const sun = line(rays, 2.3) + disc(12,12,4.7);
const drop = fill("M12 2C8 7 4.5 10 4.5 14A7.5 7.5 0 0 0 19.5 14C19.5 10 16 7 12 2Z");
const ring = disc(12,12,9.4);
const plates = fill("M3 8L12 3L21 8L12 13Z") + line("M4 13L12 17L20 13M4 18L12 22L20 18",2.1);
const symbols = [
    // 먼지, 체크포인트, 도움말, 동작 예고, 보스, 확대, 카메라 이동, 흔들림
    line("M4 9H14C18 9 18 4 14 4H12M3 14H18C21 14 21 18 18 18M6 19H10",2.3),
    line("M5 21V4") + fill("M5 4C11 0 14 8 21 4V14C14 18 11 10 5 14Z"),
    fill("M2 5Q7 3 12 7Q17 3 22 5V19Q17 17 12 21Q7 17 2 19Z") + cut("M12 7V20"),
    fill("M3 9H8L19 3V19L9 14L10 21H6L5 15H3Z") + cut("M9 10V14"),
    fill("M2 6L8 11L12 3L16 11L22 6L19 20H5Z") + cut("M5 16H19"),
    line("M15 15L21 21",3.6) + disc(10,10,7.5) + cut("M6.5 10H13.5M10 6.5V13.5"),
    fill("M2 12L8 6V10H16V6L22 12L16 18V14H8V18Z"),
    fill("M6 7L16 5L18 17L8 19Z") + cut("M11 12H13",3.5) + line("M3 6L5 20M19 4L21 18",1.9),
    // 하늘, 채도, 발광, 눈, 파편, 소리, 탄막, 이동 속도
    disc(12,12,6.2) + line("M3 15H21M7 20H17M12 3V4M4 6L5 7M20 6L19 7",2),
    drop + cut("M8 14Q8 17 11 18"),
    sun,
    line("M12 3V21M4.2 7.5L19.8 16.5M4.2 16.5L19.8 7.5M9 4L12 7L15 4M9 20L12 17L15 20",2.1),
    fill("M12 1L15 8L22 6L18 12L22 18L15 16L12 23L9 16L2 18L6 12L2 6L9 8Z"),
    fill("M2 9H6L12 4V20L6 15H2Z") + line("M15.5 9Q18 12 15.5 15M19 5Q24 12 19 19",2.25),
    line("M4 17L8 13M9 20L15 14M9 9L13 5",3.5) + disc(18,6,3.7),
    fill("M2 5H8L14 12L8 19H2L8 12Z") + fill("M11 5H17L23 12L17 19H11L17 12Z"),
    // 박자, 섬광, 레이어, 화면 조절, 비, 꽃잎, 불씨, 물안개
    fill("M9 3H14L19 21H4Z") + cut("M7 17H16M12 16L17 7") + line("M17 8L20 4",2.1),
    fill("M13 2H20L14 10H21L6 23L10 14H3Z"),
    plates,
    line("M3 6H21M3 12H21M3 18H21",2) + disc(8,6,2.6) + disc(16,12,2.6) + disc(10,18,2.6),
    fill("M5 13C0 13 1 6 6 6C9 0 17 1 18 7C24 7 23 13 19 13Z") + line("M7 16L5 20M13 16L11 20M19 16L17 20",2.1),
    fill("M12 7C9 -1 1 4 6 10C-2 13 4 21 9 16C10 24 19 22 16 15C24 16 24 7 17 9C21 2 13 0 12 7Z") + cut("M11 12H13",4),
    fill("M11 2C13 9 3 8 4 15C5 24 19 24 20 14Q20 9 17 7L15 11Q16 4 11 2Z") + cut("M11 18L13 14",2.9),
    line("M5 6H17M3 12H11M16 12H21M7 18H20",2.6),
    // 이동, 크기, 회전, 불투명도, 물감, 베기, 방어, 잠금
    fill("M12 1L17 6H14V10H18V7L23 12L18 17V14H14V18H17L12 23L7 18H10V14H6V17L1 12L6 7V10H10V6H7Z"),
    line("M4 10V4H10M20 14V20H14M4 4L20 20"),
    line("M19 9A8 8 0 1 0 19 16M14 9H20V3",2.7),
    ring + cut("M12 4V20M16 8V16"),
    fill("M8 14L16 3L21 8L11 17Z") + fill("M9 14Q5 13 2 21Q11 21 12 17Z"),
    fill("M3 19L8 14L5 11L7 9L9 11L17 3L22 2L21 7L13 15L15 17L13 19L10 16L5 21Z"),
    fill("M3 6L12 2L21 6Q21 17 12 22Q3 17 3 6Z") + cut("M12 7V17"),
    line("M7 12V8A5 5 0 0 1 17 8V12") + fill("M4 10H20V21H4Z") + cut("M12 14V17"),
    // 화면 효과 14종, 버티기 끝, 갈라지기
    fill("M3 3H21V21H3Z") + cut("M6 8H12M9 5V11M13 16H18"),
    ring + cut("M12 4V20",2) + cut("M15 6V18M18 9V15",3),
    drop + cut("M12 8V18M15 12V16",2.6),
    ring + cut("M4 12H20M12 4V20") + disc(12,12,3.3),
    fill("M2 4H22V20H2Z") + cut("M6 8H18V16H6Z",3.4),
    fill("M3 3H11V11H3ZM13 3H21V11H13ZM3 13H11V21H3ZM13 13H21V21H13Z"),
    disc(9,12,7) + disc(15,12,7) + cut("M11 8Q14 12 11 16"),
    fill("M12 1Q13 11 23 12Q13 13 12 23Q11 13 1 12Q11 11 12 1Z"),
    disc(9,12,7.7) + line("M17 5V19M21 8V16",2),
    line("M3 5H21M3 10H21M3 15H21M3 20H21",2),
    disc(6,6,3.1)+disc(17,9,3.7)+disc(10,18,3.4),
    line("M3 8Q7 4 12 8T21 8M3 16Q7 12 12 16T21 16",2.5),
    fill("M2 16H8V10H14V4H22V20H2Z"),
    ring + cut("M6 18L18 6M6 9L9 6M15 18L18 15"),
    fill("M12 1L22 12L12 23L2 12Z") + cut("M12 8V16"),
    line("M3 12H9L18 4M9 12L18 20M13 4H19V10M13 20H19V14",2.4)
];

async function save() {
    if (symbols.length !== 48) throw Error("그림 수를 확인하세요.");
    const images = symbols.map((item, i) =>
        `<g transform="translate(${26 * (i % 8) + 1} ${26 * Math.floor(i / 8) + 1})">${item}</g>`);
    const svg = `<svg xmlns="http://www.w3.org/2000/svg" width="416" height="312" viewBox="0 0 208 156">${images.join("")}</svg>`;
    const data = await sharp(Buffer.from(svg)).png().toBuffer();
    fs.writeFileSync(path.resolve(dest), data, { flag: process.argv.includes("--write") ? "w" : "wx" });
}
save().catch(e => { console.error(e.message); process.exitCode = 1; });
