// BeatMonster 전용 PixelFX 레시피. 칼과 탄이 만나는 자리는 고정하고 날을 따라 열이 번진다.
// PixelFX의 무채색 시트를 쓰고 무기별 색과 반 박의 강세는 BattleHold에서 더한다.
export const meta = {
  name: "검을 맞댄 불씨", desc: "검을 맞대는 동안 날을 타고 튀어 오르는 마찰 불꽃",
  tags: ["hold", "sword", "spark", "guard", "버티기", "롱노트", "마찰"],
  size: [64, 64], origin: [32, 32], fps: 24, duration: 2 / 3, loop: true, bg: "dark", options: {}
};

const white = -1;
const tau = Math.PI * 2;
const point = (d, side) => [.574 * d + .819 * side, -.819 * d + .574 * side];

export function draw(p, t) {
  const phase = t / meta.duration;
  const pressure = .55 + .24 * Math.cos(tau * phase * 3) + .21 * Math.sin(tau * phase * 7);
  const root = point(-8 - 3 * pressure, 0);
  const tip = point(12 + 5 * pressure, 0);
  p.glowLine(...root, ...tip, 6, white, .32 + .12 * pressure);
  p.glow(0, 0, 15, white, .45 + .26 * pressure);
  p.poly([root, point(1, -3), tip, point(0, 3 + pressure)], white);
  // 가까운 두 갈래는 칼등에 붙어 미끄러지다가 끝에서 방향을 바꾼다.
  for (let i = 0; i < 5; i++) {
    const q = (phase * (i % 2 + 1) + i * .381) % 1;
    const side = i % 2 ? -1 : 1;
    const run = (i === 2 ? -14 : 16 + i * 1.4) * q;
    const peel = side * (1.6 + q * q * (5 + i));
    const a = point(run, peel);
    const b = point(run * .57, peel * .48);
    const gain = Math.sin(Math.PI * q);
    p.tri(...a, ...b, ...point(run * .38, peel * .35 + side * (2.4 - q)), white, gain);
    p.glow(...a, 3.5, white, gain * .64);
  }
  for (let i = 0; i < 3; i++) {
    const q = (2 * phase + i / 3) % 1;
    const x = q * (11 + 3 * i);
    const y = (i === 1 ? 5 : -7 + i * 5) * q + 2 * q * q;
    const gain = Math.sin(q * Math.PI);
    p.line(x * .56, y * .56, x, y, white, gain);
    p.glow(x, y, 4, white, gain * .6);
  }
}
