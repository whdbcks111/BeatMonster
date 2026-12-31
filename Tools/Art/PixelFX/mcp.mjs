// BeatMonster에서만 사용하는 표준 입출력 MCP. 카탈로그 검색과 메모리 내 미리 보기만 제공한다.
import { createInterface } from "node:readline";
import { previewSound, searchSounds } from "./sounds.mjs";
import { render, search } from "./effects.mjs";

const protocol = ["2025-11-25", "2025-06-18", "2025-03-26", "2024-11-05"];
const tools = [
  {
    name: "search_effects",
    description: "로컬 PixelFX 목록에서 한국어나 영어로 검색합니다. 반복 여부와 효과 ID를 확인하세요.",
    inputSchema: { type: "object", properties: {
      query: { type: "string", maxLength: 160 }, loop: { type: "boolean" },
      limit: { type: "integer", minimum: 1, maximum: 40 }
    }, additionalProperties: false }
  },
  {
    name: "preview_effect",
    description: "목록에 있는 효과 ID로 캐릭터 없는 프레임과 기준점, 재생 속도, 시트 칸 수를 확인합니다.",
    inputSchema: { type: "object", properties: {
      id: { type: "string" }, seed: { type: "integer", minimum: 0, maximum: 2147483647 },
      flip: { type: "boolean" }, fps: { type: "integer", minimum: 1, maximum: 60 },
      palette: { type: "array", minItems: 2, maxItems: 16, items: { type: "string", pattern: "^#[0-9a-fA-F]{6}$" } }
    }, required: ["id"], additionalProperties: false }
  },
  {
    name: "search_sounds",
    description: "내장 8비트 효과음을 한국어나 영어로 찾습니다. 이름, 길이(ms), 반복 가능한지 확인합니다.",
    inputSchema: { type: "object", properties: {
      query: { type: "string", maxLength: 160 }, loop: { type: "boolean" },
      limit: { type: "integer", minimum: 1, maximum: 40 }
    }, additionalProperties: false }
  },
  {
    name: "preview_sound",
    description: "효과음 하나를 WAV로 듣고, 채보에서 쓸 이름과 음량, 출처를 확인합니다.",
    inputSchema: { type: "object", properties: {
      id: { type: "string", maxLength: 64 }
    }, required: ["id"], additionalProperties: false }
  }
].map(t => ({ ...t, annotations: { readOnlyHint: true, destructiveHint: false, openWorldHint: false } }));

let ready = false;
async function handle(message) {
  const { id, method, params } = message ?? {};
  const respond = value => JSON.stringify({ jsonrpc: "2.0", id: id ?? null, ...value });
  const error = (code, reason) => respond({ error: { code, message: reason } });
  if (message?.jsonrpc !== "2.0" || typeof method !== "string") return error(-32600, "Invalid Request");
  if (id === undefined) return;
  if (method === "initialize") {
    ready = true;
    return respond({ result: {
      protocolVersion: protocol.includes(params?.protocolVersion) ? params.protocolVersion : protocol[0],
      capabilities: { tools: {} }, serverInfo: { name: "beatmonster-pixelfx", version: "1.1.0" }
    } });
  }
  if (method === "ping") return respond({ result: {} });
  if (!ready) return error(-32600, "Initialize first");
  if (method === "resources/list") return respond({ result: { resources: [] } });
  if (method === "resources/templates/list") return respond({ result: { resourceTemplates: [] } });
  if (method === "tools/list") return respond({ result: { tools } });
  if (method !== "tools/call") return error(-32601, "Method not found");
  const tool = tools.find(t => t.name === params?.name);
  const args = params?.arguments ?? {};
  if (!tool || typeof args !== "object" || Array.isArray(args) ||
      Object.keys(args).some(k => !Object.hasOwn(tool.inputSchema.properties, k)))
    return error(-32602, "Invalid tool or arguments");
  try {
    if (tool.name === "preview_sound") {
      const { info, data } = previewSound(args);
      return respond({ result: { content: [
        { type: "text", text: JSON.stringify(info) },
        { type: "audio", mimeType: "audio/wav", data: data.toString("base64") }
      ] } });
    }
    if (tool.name === "search_effects" || tool.name === "search_sounds") {
      const found = tool.name === "search_sounds" ? searchSounds(args) : await search(args);
      return respond({ result: { content: [{ type: "text", text: JSON.stringify(found) }] } });
    }
    const { info, preview } = await render(args, true);
    return respond({ result: { content: [
      { type: "text", text: JSON.stringify(info) },
      { type: "image", mimeType: "image/png", data: Buffer.from(preview).toString("base64") }
    ] } });
  } catch (e) {
    return respond({ result: { isError: true, content: [{ type: "text", text: e.message }] } });
  }
}

for await (const line of createInterface({ input: process.stdin, crlfDelay: Infinity })) {
  if (!line.trim()) continue;
  try {
    const reply = await handle(JSON.parse(line));
    if (reply) process.stdout.write(reply + "\n");
  } catch {
    process.stdout.write('{"jsonrpc":"2.0","id":null,"error":{"code":-32700,"message":"Parse error"}}\n');
  }
}
