// 감자밭의 PixelFX 작업 사본과 버전을 공유한다. 캐시의 records 폴더에는 쓰지 않는다.
import { execFileSync } from "node:child_process";
import { mkdirSync, copyFileSync, readFileSync, writeFileSync } from "node:fs";
import { homedir } from "node:os";
import { join, dirname, resolve } from "node:path";
import { pathToFileURL, fileURLToPath } from "node:url";

export const pin = "5294518ce7c72e48b6100a744596e0acf57f2826";
const root = resolve(process.env.PIXELFX_HOME || join(homedir(), ".codex", "cache", "pixelfx-" + pin.slice(0, 7)));
let cached;
export function loadLibrary() {
  return cached ??= (async () => {
    const git = (...args) => execFileSync("git", ["--no-optional-locks", "-C", root, ...args], { encoding: "utf8", windowsHide: true }).trim();
    if (git("rev-parse", "HEAD") !== pin ||
        git("status", "--porcelain", "--", "src", "tools", "LICENSE", "package.json")) {
      throw Error("수정하지 않은 PixelFX " + pin + " 작업 사본을 PIXELFX_HOME으로 지정하세요.");
    }
    const lib = await import(pathToFileURL(join(root, "tools/lib/fxlib.mjs")));
    const all = new Map();
    for (const id of lib.allIds()) all.set(id, await lib.loadEffect(id));
    const lock = await import("./blade-lock.mjs");
    const id = "beatmonster/blade-lock";
    all.set(id, { id, mod: lock, meta: lock.meta });
    const names = JSON.parse(readFileSync(new URL("names.json", import.meta.url)));
    for (const [id, fx] of all) {
      const [group, key] = id.split("/");
      fx.title = names[group]?.titles[key];
      fx.category = names[group]?.label;
      if (!fx.title || !fx.category) throw Error("효과 이름이 없습니다. " + id);
      const tags = [id, fx.meta.name, fx.meta.desc, ...fx.meta.tags].join(" ").toLowerCase();
      fx.keywords = Object.entries(terms).filter(([, en]) => tags.includes(en)).map(([ko]) => ko);
    }
    return { lib, all, root };
  })();
}

const terms = {
  불꽃: "fire", 불: "fire", 불티: "spark", 섬광: "flash", 폭발: "explosion", 파편: "shard",
  방어: "block", 보호막: "shield", 받아치기: "parry", 패링: "parry", 튕기기: "parry",
  칼: "sword", 검: "sword", 검기: "slash", 베기: "slash", 타격: "hit", 충돌: "impact",
  전기: "lightning", 번개: "lightning", 얼음: "ice", 물: "water", 비: "rain", 횃불: "torch",
  나뭇잎: "leaf", 바람: "wind", 치유: "heal", 회복: "heal", 빛: "light", 마법: "arcane",
  독: "poison", 탄막: "projectile", 눈: "snow", 연기: "smoke", 보상: "pickup", 화면: "transition",
  꼬리: "trail", 잔상: "trail", 궤적: "trail", 화살: "arrow", 파이어볼: "fireball"
};

export async function search({ query = "", loop, limit = 12 } = {}) {
  if (typeof query !== "string" || query.length > 160 || !Number.isInteger(limit) || limit < 1 || limit > 40 ||
      (loop !== undefined && typeof loop !== "boolean")) throw Error("검색어와 결과 수(1~40)를 확인하세요.");
  const { all } = await loadLibrary();
  const words = query.toLowerCase().trim().split(/\s+/).filter(Boolean);
  const rows = [];
  for (const [id, { meta, title, category, keywords }] of all) {
    if (loop !== undefined && loop !== meta.loop) continue;
    const hay = [id, title, category, meta.name, meta.desc, ...meta.tags, ...keywords].join(" ").toLowerCase();
    if (!words.every(w => hay.includes(w))) continue;
    const rank = words.reduce((n, w) => {
      const key = Object.hasOwn(terms, w) ? terms[w] : w;
      return n + (id.endsWith("/" + key) ? 5 : id.includes(key) || title.includes(w) ? 3 : 0);
    }, 0);
    rows.push({ id, rank, title, category, name: meta.name, size: meta.size, loop: meta.loop, seconds: meta.duration, fps: meta.fps });
  }
  rows.sort((a, b) => b.rank - a.rank || a.id.localeCompare(b.id));
  return { total: rows.length, results: rows.slice(0, limit).map(({ rank, ...row }) => row) };
}

// Unity가 받는 4096px, 64칸의 경계와 PixelFX의 격자 계산을 함께 적용한다.
function layout(meta, fps) {
  const [w, h] = meta.size;
  const frames = Math.max(1, Math.round(meta.duration * fps) + (meta.loop ? 0 : 1));
  const columns = Math.min(frames, Math.max(1, Math.ceil(Math.sqrt(frames * h / w))));
  const rows = Math.ceil(frames / columns);
  return { frames, columns, rows, fits: Math.max(columns, rows) <= 64 && Math.max(columns * w, rows * h) <= 4096 };
}

export async function render({ id, seed, flip = false, palette, fps }, previewOnly = false, previewRenderer) {
  const { lib, all } = await loadLibrary();
  const fx = all.get(id);
  if (!fx) throw Error("검색 결과에서 분류를 포함한 정확한 효과 ID를 고르세요.");
  if (typeof flip !== "boolean" || (seed !== undefined && (!Number.isInteger(seed) || seed < 0 || seed > 2147483647)))
    throw Error("좌우 반전 값이나 시드가 올바르지 않습니다.");
  if (palette !== undefined && (!Array.isArray(palette) || palette.length < 2 || palette.length > 16 ||
    !palette.every(c => typeof c === "string" && /^#[0-9a-f]{6}$/i.test(c)))) throw Error("색은 #RRGGBB 형식으로 2~16개를 지정하세요.");
  if (palette && !fx.meta.options.palette) throw Error("이 효과에는 팔레트 옵션이 없습니다.");
  const rate = fps ?? fx.meta.fps;
  if (!Number.isInteger(rate) || rate < 1 || rate > 60) throw Error("초당 1~60칸을 선택하세요.");
  let use = rate;
  while (use > 0 && !layout(fx.meta, use).fits) use--;
  if (!use) throw Error("이 효과는 한 장의 시트로 넣을 수 없습니다.");
  if (fps !== undefined && use !== fps) throw Error("한 장에 담으려면 초당 " + use + "칸 이하로 설정하세요.");
  const [w, h] = fx.meta.size;
  const sample = previewOnly ? Math.min(use, Math.max(1, Math.floor(1600000 / (w * h * fx.meta.duration)))) : use;
  const r = lib.renderFrames(fx, { actor: false, seed, fps: sample, options: { flip, ...(palette ? { palette } : {}) } });
  const preview = previewRenderer ? previewRenderer(lib, r) :
    lib.contactSheet(fx, r, { max: 8, zoom: Math.max(w, h) > 160 ? 1 : 2, width: 1100 });
  const info = { id, pivot: fx.meta.origin, frameSize: fx.meta.size, loop: fx.meta.loop, ...layout(fx.meta, use),
    fps: use, originalFps: fx.meta.fps, previewFps: sample, options: Object.keys(fx.meta.options) };
  if (previewOnly) return { info, preview };
  const name = id.split("/").at(-1);
  const { png, json } = lib.spriteSheet(fx, r, name);
  if (png.length > 16 * 1024 * 1024) throw Error("PNG가 16MB보다 큽니다. 초당 칸 수를 낮추세요.");
  return { info, name, png, json, preview };
}

export function writeNew(folder, { name, png, json, preview }) {
  const path = resolve(folder);
  mkdirSync(dirname(path), { recursive: true });
  mkdirSync(path);
  writeFileSync(join(path, name + ".png"), png, { flag: "wx" });
  writeFileSync(join(path, name + ".json"), JSON.stringify(json, null, 1), { flag: "wx" });
  writeFileSync(join(path, "contact.png"), preview, { flag: "wx" });
  copyFileSync(join(root, "LICENSE"), join(path, "LICENSE.txt"));
  return path;
}

async function run([command, id, dir, settings]) {
  if (command === "list") return search({ query: id });
  if (command === "export" && id && dir) {
    const request = { ...JSON.parse(settings ?? "{}"), id };
    const sheet = await render(request);
    const path = writeNew(dir, sheet);
    writeFileSync(join(path, "recipe.json"), JSON.stringify({ pin, ...request, fps: sheet.info.fps }, null, 2), { flag: "wx" });
    return { ...sheet.info, path };
  }
  throw Error("list [검색어] 또는 export <효과 ID> <새 폴더> [설정 JSON]");
}

if (process.argv[1] && fileURLToPath(import.meta.url) === resolve(process.argv[1])) {
  run(process.argv.slice(2)).then(v => console.log(JSON.stringify(v, null, 2)))
    .catch(e => { console.error(e.message); process.exitCode = 1; });
}
