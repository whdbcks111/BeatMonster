// 원작자의 CC0 효과음을 동일하게 재생성한다. 편집 중인 WAV를 덮지 않도록 새 폴더에만 쓴다.
// node Tools/Audio/render-cues.mjs <plinkfx 작업 사본> <새 폴더> (Node 24)
import { execFileSync } from 'node:child_process';
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';

const pin = '7e5f6a477037679a29df9c5141e9853b1267e7d8';
const [, , folder, dest] = process.argv;
if (!folder || !dest) throw Error('plinkfx 원본 경로와 새 출력 폴더를 지정하세요.');
const git = (...args) => execFileSync('git', ['-C', folder, ...args], { encoding: 'utf8', windowsHide: true }).trim();
if (git('rev-parse', 'HEAD') !== pin || git('status', '--porcelain', '--', 'src', 'library'))
  throw Error('수정하지 않은 plinkfx ' + pin + ' 작업 사본이 필요합니다.');
const { render, wav } = await import(pathToFileURL(resolve(folder, 'src/index.ts')));
const { measure } = await import(pathToFileURL(resolve(folder, 'src/meter.ts')));
const defs = JSON.parse(readFileSync(join(folder, 'library/catalog.gen.json')));
const { sounds } = JSON.parse(readFileSync(new URL('../../Assets/Resources/BeatCues/catalog.json', import.meta.url)));
const wanted = new Map(sounds.map(x => [x.id, x]));
if (wanted.size !== defs.sounds.length || wanted.size !== sounds.length) throw Error('효과음 수가 일치하지 않습니다.');
mkdirSync(dest);
let bytes = 0, peak = -Infinity;
for (const { name: id, loop } of defs.sounds) {
  const def = wanted.get(id);
  if (!def || !/^[a-z0-9-]+$/.test(id) || !def.title || !def.group || !!loop !== !!def.loop)
    throw Error('소리 이름과 반복 여부를 확인하세요. ' + id);
  const pcm = render(id, { sampleRate: 48000, seed: 0 });
  const m = measure(pcm, 48000);
  if (!Number.isFinite(m.lufsMax) || !Number.isFinite(m.truePeak) || m.truePeak > 0 || Math.round(pcm.length / 48) !== def.ms)
    throw Error(id + ' 길이와 최대 음량을 확인하세요. ' + pcm.length + ' / ' + m.truePeak);
  const data = wav(pcm, 48000);
  writeFileSync(join(dest, id + '.wav'), data, { flag: 'wx' });
  bytes += data.length;
  peak = Math.max(peak, m.truePeak);
}
console.log(sounds.length + '개  ' + bytes + '바이트  최고 ' + peak.toFixed(2) + ' dBTP');
