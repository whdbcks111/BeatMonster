// node Tools/Art/PixelFX/check.mjs
import assert from "node:assert/strict";
import { spawnSync } from "node:child_process";
import { readFileSync, readdirSync } from "node:fs";
import { join, dirname, resolve } from "node:path";
import { fileURLToPath } from "node:url";
import { searchSounds, previewSound } from "./sounds.mjs";
import { render, search } from "./effects.mjs";

const here = dirname(fileURLToPath(import.meta.url));
const demo = resolve(here, "../../../Assets/Editor/SheetSamples");
const lock = resolve(here, "../../../Assets/Resources/BeatArt/PixelFX/blade-lock.sheet.json");
const files = readdirSync(demo).filter(f => f.endsWith(".json")).map(f => join(demo, f));
assert.equal((await search({})).total, 245);
assert.equal((await search({ query: "받아치기" })).results[0].id, "impacts/parry");
assert.equal((await search({ query: "받아치기", loop: true })).total, 0);
assert.deepEqual(await search({ query: "꼬리" }), await search({ query: "trail" }));
assert.ok(files.length >= 8);
for (const file of [...files, lock]) {
  const meta = JSON.parse(readFileSync(file));
  const sheet = await render({ id: meta.meta.pixelfx.id });
  assert.ok(Buffer.from(sheet.png).equals(readFileSync(join(dirname(file), sheet.name + ".png"))), file);
  assert.deepEqual(JSON.parse(JSON.stringify(sheet.json)), meta);
  assert.ok(sheet.info.fits && sheet.info.frames === sheet.json.frames.length);
}
const id = "impacts/parry";
await assert.rejects(render({ id: "../src/core" }));
await assert.rejects(render({ id, fps: -1 }));
await assert.rejects(render({ id, palette: ["#xxx", "white"] }));

const audioPath = resolve(here, "../../../Assets/Resources/BeatCues");
const catalog = JSON.parse(readFileSync(join(audioPath, "catalog.json"))).sounds;
assert.equal(searchSounds().total, 274);
assert.equal(new Set(catalog.map(r => r.id)).size, 274);
assert.equal(searchSounds({ loop: true }).total, 4);
assert.equal(searchSounds({ query: "칼 뽑기" }).results[0].id, "sword-draw");
assert.equal(searchSounds({ query: "swordClash" }).results[0].id, "sword-clash");
assert.ok(searchSounds({ query: "방어" }).results.some(r => r.id === "block"));
for (const entry of catalog) {
  const { info, data } = previewSound(entry);
  assert.ok(entry.ms > 0 && info.peakDb < 0 && info.preset === "sfx/" + entry.id);
  assert.ok(data.equals(readFileSync(join(audioPath, entry.id + ".wav"))));
}
assert.throws(() => previewSound({ id: "../catalog.json" }));
assert.throws(() => searchSounds({ limit: -3 }));

const tool = (seq, name, args) => ({ id: seq, method: "tools/call", params: { name, arguments: args } });
const lines = [
  { id: 1, method: "initialize", params: { protocolVersion: "2025-11-25", clientInfo: { name: "test", version: "1" }, capabilities: {} } },
  { method: "notifications/initialized" },
  { id: 2, method: "tools/list" },
  tool(3, "search_effects", { query: "불티" }),
  tool(4, "preview_effect", { id, seed: 8, flip: true }),
  tool(5, "preview_effect", { id: "../bad" }),
  tool(6, "preview_effect", { id, path: "unexpected" }),
  { id: 7, method: "ping" },
  tool(8, "search_sounds", { query: "쇠사슬" }),
  tool(9, "preview_sound", { id: "sword-clash" }),
  tool(10, "preview_sound", { id: "../demo" }),
  tool(11, "preview_sound", { id: "click", out: "no" })
];
const input = lines.map(q => JSON.stringify({ jsonrpc: "2.0", ...q }) + "\n").join("");
const run = spawnSync(process.execPath, [join(here, "mcp.mjs")], { input, encoding: "utf8", windowsHide: true, timeout: 30000 });
assert.equal(run.status, 0, run.stderr);
const out = run.stdout.trim().split("\n").map(x => JSON.parse(x));
assert.deepEqual(out.map(x => x.id), [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11]);
assert.ok(out[0].result.capabilities.tools);
assert.deepEqual(out[1].result.tools.map(t => t.name), ["search_effects", "preview_effect", "search_sounds", "preview_sound"]);
assert.ok(JSON.parse(out[2].result.content[0].text).results.some(r => r.id === "impacts/hit-spark"));
const img = out[3].result.content[1];
assert.ok(img.mimeType === "image/png" && Buffer.from(img.data, "base64").subarray(0, 8).toString("hex") === "89504e470d0a1a0a");
assert.equal(out[4].result.isError, true);
assert.equal(out[5].error.code, -32602);
assert.deepEqual(out[6].result, {});
assert.equal(JSON.parse(out[7].result.content[0].text).results[0].id, "chains-rattle");
const wave = out[8].result.content[1];
assert.equal(wave.type, "audio");
assert.equal(wave.mimeType, "audio/wav");
assert.ok(Buffer.from(wave.data, "base64").equals(previewSound({ id: "sword-clash" }).data));
assert.equal(out[9].result.isError, true);
assert.equal(out[10].error.code, -32602);
console.log("CC0 효과음 " + catalog.length + "개, PixelFX 예시 " + files.length + "개와 검을 맞댄 불씨 재생성 일치, 검색과 MCP 미리 보기 통과");
