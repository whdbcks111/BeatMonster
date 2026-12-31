// 스킬과 MCP는 게임에 실린 WAV를 그대로 들려준다. 원작자의 합성기는 재제작할 때만 필요하다.
import { readFileSync, mkdirSync, writeFileSync, copyFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const audio = fileURLToPath(new URL('../../../Assets/Resources/BeatCues/', import.meta.url));
const rows = JSON.parse(readFileSync(join(audio, 'catalog.json'))).sounds;
const source = 'https://github.com/maximilianfeix/plinkfx/tree/7e5f6a477037679a29df9c5141e9853b1267e7d8';
const normalize = text => text.normalize('NFC').toLowerCase().replace(/[-_ ]/g, '');
const entries = rows.map(({ id, title, group, keys = '', loop = false, ms }) => ({
  id, title, group, loop, ms, keys: normalize([title, group, id, keys].join(' '))
}));

export function searchSounds({ query = '', limit = 12, loop } = {}) {
  if (typeof query !== 'string' || query.length > 160 || !Number.isInteger(limit) || limit < 1 || limit > 40 ||
      (loop !== undefined && typeof loop !== 'boolean')) throw Error('검색어와 결과 수(1~40), 반복 여부를 확인하세요.');
  const words = query.trim().split(/\s+/).map(normalize);
  const found = entries.filter(x => (loop === undefined || x.loop === loop) && words.every(w => x.keys.includes(w)));
  const priority = x => [x.title, x.id].some(n => normalize(n) === normalize(query.trim())) ? 0 : 1;
  found.sort((a,b) => priority(a) - priority(b));
  return { total: found.length, results: found.slice(0, limit).map(({ keys, ...row }) => row) };
}

export function previewSound({ id } = {}) {
  const item = entries.find(x => x.id === id);
  if (!item || !/^[a-z0-9-]+$/.test(id)) throw Error('검색 결과의 효과음 ID를 선택하세요.');
  const data = readFileSync(join(audio, id + '.wav'));
  if (data.subarray(0,4).toString() !== 'RIFF' || data.subarray(8,12).toString() !== 'WAVE' ||
      data.readUInt16LE(20) !== 1 || data.readUInt16LE(22) !== 1 || data.readUInt32LE(24) !== 48000 ||
      data.readUInt16LE(34) !== 16 || data.readUInt32LE(40) !== data.length - 44 ||
      Math.round((data.length - 44) / 96) !== item.ms) throw Error('WAV 형식과 길이를 확인하세요. ' + id);
  let max = 0;
  for (let i = 44; i < data.length; i += 2) max = Math.max(max, Math.abs(data.readInt16LE(i)));
  if (!max || max >= 32767) throw Error('무음 또는 클리핑을 확인하세요. ' + id);
  const { keys, ...info } = item;
  return { data, info: { ...info, hz: 48000, peakDb: Number((20 * Math.log10(max/32768)).toFixed(2)),
    preset: 'sfx/' + id, license: 'CC0-1.0', source } };
}

if (process.argv[1] && pathToFileURL(resolve(process.argv[1])).href === import.meta.url) {
  const [, , task, id, directory] = process.argv;
  try {
    if (task === 'list') console.log(JSON.stringify(searchSounds({ query: process.argv.slice(3).join(' '), limit: 40 }), null, 2));
    else if (task === 'export' && directory && process.argv.length === 5) {
      const { data, info } = previewSound({ id });
      const dest = resolve(directory);
      mkdirSync(dest);
      writeFileSync(join(dest, id + '.wav'), data, { flag: 'wx' });
      writeFileSync(join(dest, 'sound.json'), JSON.stringify(info, null, 2) + '\n', { flag: 'wx' });
      copyFileSync(new URL('./LICENSE-SOUNDS.txt', import.meta.url), join(dest, 'LICENSE-SOUNDS.txt'));
      console.log(info.title + '   ' + info.ms + 'ms   ' + info.peakDb + 'dBFS   ' + dest);
    } else throw Error('list [검색어] 또는 export <ID> <새 폴더>를 사용하세요.');
  } catch (e) {
    console.error(e.message);
    process.exitCode = 1;
  }
}
