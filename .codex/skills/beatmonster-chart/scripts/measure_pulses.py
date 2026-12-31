"""음원과 MIDI에서 공식 여정의 반 박별 강세를 다시 측정한다. 기본 동작은 읽기 전용이다."""
import argparse
import json
import subprocess
from pathlib import Path

import imageio_ffmpeg
import mido
import numpy as np

from chart_report import ASSETS, journey_paths

PULSES = Path(__file__).with_name("journey-pulses.json")
HZ = 24_000
WINDOW = 768
HOP = 120


def decode(level):
    file = ASSETS / "05.Sounds/Clips/BGM" / (level["authorName"] + " - " + level["musicName"] + ".mp3")
    args = [imageio_ffmpeg.get_ffmpeg_exe(), "-v", "error", "-i", str(file),
            "-ac", "1", "-ar", str(HZ), "-f", "f32le", "pipe:1"]
    return np.frombuffer(subprocess.check_output(args), dtype="<f4")


def melody(address, count):
    source = ASSETS / "Resources/ScoreMaps" / (address + ".bytes")
    if not source.is_file():
        if address.startswith("Hydro"):
            raise FileNotFoundError(source)
        return None
    guide = mido.MidiFile(source)
    strength = np.zeros(count)
    for track in guide.tracks:
        tick = 0
        for event in track:
            tick += event.time
            if event.type != "note_on" or not event.velocity:
                continue
            half = 2 * tick / guide.ticks_per_beat - (5 if address == "HydroMarch" else 0)
            i = round(half)
            if abs(i - half) > .12 or i < 0 or i >= count:
                continue
            if event.channel == 9:
                weight = 1.8 if 35 <= event.note <= 40 else .48
            else:
                weight = 1.5 if event.note >= 56 else .6
            strength[i] += weight * event.velocity / 100
    # MidiGuide.ForSong과 같은 반복 구간을 쓴다. 진군곡은 도입부 두 박 반을 한 번만 연주한다.
    loop = {"HydroSlay": 96, "HydroVaniaFirst": 132, "HydroBattle": 112,
            "HydroMarch": 120, "HydroStrong": 176}.get(address)
    if loop and count > 2 * loop:
        start = 2 * loop
        strength[start:] = np.resize(strength[:start], count - start)
    return strength


def accents(level, beats):
    if any(e.get("kind") == "Tempo" for e in level["events"]):
        raise ValueError("변속 곡은 편집기에서 구간을 나누어 확인하세요.")
    pcm = decode(level)
    ticks = np.arange(round(2 * beats)) * 30 / level["defaultBpm"] + level["startOffset"]
    if ticks[-1] >= len(pcm) / HZ:
        raise ValueError("분석 길이가 음원보다 깁니다.")
    frames = np.lib.stride_tricks.sliding_window_view(pcm, WINDOW)[::HOP]
    taper = np.hanning(WINDOW)
    # 한 번에 약 10초씩 계산하고 경계에서는 앞 묶음의 마지막 프레임을 다시 쓴다.
    parts = []
    for start in range(0, len(frames) - 1, 2048):
        spec = np.log1p(25 * abs(np.fft.rfft(frames[start:start + 2049] * taper, axis=1)))
        parts.append(np.maximum(0, np.diff(spec, axis=0)).sum(axis=1))
    flux = np.concatenate(parts)
    flux = np.minimum(flux, np.quantile(flux, .986))
    scan = np.arange(-.08, .081, .002)
    offsets = scan[(scan >= -.03) & (scan <= .03)]
    frames_at = ((ticks + offsets[:, None]) * HZ - WINDOW / 2) / HOP - .5
    pulse = np.interp(frames_at, np.arange(len(flux)), flux).max(axis=0)
    pulse /= np.quantile(pulse, .95) + .001
    midi = melody(level["musicPath"].removeprefix("$"), len(ticks))
    if midi is not None:
        mix = pulse * .32 + midi * .68 / (np.quantile(midi, .95) + .001)
        if level['musicPath'] == '$HydroMarch':
            # MIDI 한 순환에 없는 마지막 여덟 박은 타악기의 실제 강세를 사용한다.
            for start in (224, 464):
                mix[start:start + 16] = pulse[start:start + 16]
        pulse = mix
    return "".join(str(min(9, int(x * 9 + .5))) for x in pulse)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--out", type=Path, help="새 비교 파일 경로. 기존 파일은 덮어쓰지 않는다.")
    options = parser.parse_args()
    reference = json.loads(PULSES.read_text(encoding="utf-8-sig"))
    scores = {}
    for path in journey_paths():
        data = json.loads(path.read_text(encoding="utf-8-sig"))
        values = accents(data, data["endBeat"])
        scores[path.stem] = values
        old = reference.get(path.stem, "")
        changed = abs(len(values) - len(old)) + sum(a != b for a, b in zip(values, old))
        print(f"{path.stem:16} 반 박 {len(values):3}칸    달라진 칸 {changed}")
    if options.out:
        with options.out.open("x", encoding="utf-8", newline="\n") as target:
            json.dump(scores, target, ensure_ascii=False, indent=2)
            target.write("\n")
    elif reference != scores:
        raise SystemExit("기존 강세와 다른 부분이 있습니다. --out으로 비교본을 만드세요.")


if __name__ == "__main__":
    main()
