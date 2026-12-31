"""내장곡의 주기 후보를 구하고 선택한 8마디의 반격 패턴을 JSON으로 출력한다."""
import argparse
import json
import re
import sys
from pathlib import Path

sys.dont_write_bytecode = True
from chart_report import ASSETS, flight, read_chart

try:
    import numpy as np
    import soundfile as sf
except ImportError:
    sys.exit("이 실험은 numpy와 soundfile이 필요합니다. docs/development.md를 확인하세요.")


def music_file(key):
    groups = ASSETS / "Plugins/AddressableAssetsData/AssetGroups"
    for group in groups.glob("*.asset"):
        for entry in group.read_text(encoding="utf-8").split("  - m_GUID: ")[1:]:
            if f"    m_Address: Music/{key}\n" not in entry:
                continue
            guid = entry.splitlines()[0]
            for meta in (ASSETS / "05.Sounds/Clips/BGM").glob("*.meta"):
                if f"guid: {guid}\n" in meta.read_text(encoding="utf-8"):
                    return meta.with_suffix("")
    raise ValueError(f"Music/{key}에 연결된 음원이 없습니다.")


def onset_curve(audio):
    pcm, rate = sf.read(audio, dtype="float32", always_2d=True)
    if rate not in (44100, 48000) or len(pcm) < rate * 8:
        raise ValueError("실험 대상은 44.1 또는 48 kHz, 8초 이상 음원입니다.")
    # 스테레오를 합치고 인접 샘플 두 개를 평균낸다. 전체 STFT를 저장하지 않는다.
    y = pcm[:len(pcm) // 2 * 2].mean(1).reshape(-1, 2).mean(1)
    duration = len(pcm) / rate
    rate //= 2
    size = 1024
    hop = round(rate * .005)
    frames = np.lib.stride_tricks.sliding_window_view(y, size)[::hop]
    times = (np.arange(len(frames)) * hop + size / 2) / rate
    freq = np.fft.rfftfreq(size, 1 / rate)
    bands = [(freq > lo) & (freq < hi) for lo, hi in ((20, 150), (150, 2000), (2000, 9000))]
    curve = np.empty((3, len(frames)))
    window = np.hanning(size)
    previous = np.zeros((1, len(freq)))
    for i in range(0, len(frames), 512):
        spectrum = np.log1p(2 * np.abs(np.fft.rfft(frames[i:i + 512] * window)))
        rise = np.maximum(0, np.diff(spectrum, axis=0, prepend=previous))
        previous = spectrum[-1:]
        for band, mask in enumerate(bands):
            curve[band, i:i + len(rise)] = rise[:, mask].mean(1)
    curve /= np.maximum(np.percentile(curve, 95, axis=1)[:, None], .0001)
    return times, curve, rate / hop, duration


def refine(times, weights, bpm):
    # 프레임 간격 때문에 생기는 BPM 반올림 오차를 곡 전체의 위상 일치도로 줄인다.
    grid = bpm + np.arange(-60, 61) * .01
    phase = np.exp(2j * np.pi * (times[:, None] * grid / 60))
    waves = [(phase ** k * weights[:, None]).sum(0) / weights.sum() for k in (1, 2, 4)]
    strength = (abs(waves[0]) + 2 * abs(waves[1]) + abs(waves[2])) / 4
    i = strength.argmax()
    if strength[i] < .1:
        return {}
    seconds = np.angle(waves[0][i]) / (2 * np.pi) * 60 / grid[i]
    return dict(refined=round(float(grid[i]), 2), phaseMs=round(float(seconds * 1000)),
                phaseStrength=round(float(abs(waves[0][i])), 3))


def candidates(times, curve, fps):
    # 주기 탐색은 기존 레벨 BPM, 시작 오프셋, 채보를 사용하지 않는다.
    env = np.minimum(curve, 2).mean(0)
    env = np.maximum(0, env - np.convolve(env, np.ones(31) / 31, mode="same"))
    fft = np.fft.rfft(env - env.mean(), n=len(env) * 2)
    corr = np.fft.irfft(abs(fft) ** 2)
    if corr[0] < 1e-6:
        return []
    corr /= corr[0]
    bpms = np.arange(65, 211, .05)
    lag = fps * 60 / bpms
    weights = [1, .65, .35, .2]
    score = sum(w * np.interp(lag * m, np.arange(len(corr)), corr)
                for m, w in enumerate(weights, 1)) / sum(weights)
    peaks = np.where((score[1:-1] > score[:-2]) & (score[1:-1] > score[2:]))[0] + 1
    hits = (env > np.percentile(env, 80)) & (env >= np.roll(env, -1)) & (env > np.roll(env, 1))
    if not hits.any():
        return []
    picks = []
    for i in sorted(peaks, key=lambda j: -score[j]):
        if score[i] < .1:
            break
        if all(abs(bpms[i] - other["bpm"]) > 1 for other in picks):
            picks.append(dict(bpm=round(float(bpms[i]), 2), score=round(float(score[i]), 3),
                              **refine(times[hits], env[hits], bpms[i])))
        if len(picks) == 3:
            break
    return picks


PROFILES = {
    "Slime": (["---", "D-A", "D-A", "DD-", "A--", "D-A", "DDA", "A--"], []),
    "MushBoom": (["---", "DDA", "-DA", "DDA", "DD-", "AAA", "DDA", "-A-"], [6]),
    "GuardianOfGrassland": (["---", "DDA", "DDA", "D-A", "AAD", "AAD", "DDA", "--A"], [2, 5, 6]),
}


def draft(times, curve, start, bpm, offset, boss):
    # 결정된 그리드 위에서 8마디의 공통 강세를 찾는다. 각 칸은 반 박.
    beats = start + np.arange(64) / 2
    indices = np.searchsorted(times, offset + beats * 60 / bpm)
    span = round(.038 / (times[1] - times[0]))
    if indices[0] >= len(times) or indices[-1] >= len(times) or offset + start * 60 / bpm < 0:
        raise ValueError("선택 구간이 음원 범위를 벗어납니다.")
    strength = np.array([np.percentile(curve[:, max(0, i - span):i + span + 1], 80, axis=1)
                         for i in indices]).reshape(8, 8, 3)
    accents = np.minimum(strength, 2) @ [.5, .25, .25]
    if accents.mean() < .05:
        raise ValueError("이 구간에서 충분한 강세를 찾지 못했습니다.")
    avg = accents.mean(0)
    # 두 번째와 세 번째 강세 사이를 한 박 이상 띄운다.
    mid, end = max(((i, j) for i in (2, 3, 4) for j in (5, 6, 7) if j - i >= 2),
                   key=lambda ij: avg[ij[0]] + avg[ij[1]])
    motif = [0, mid, end]
    # 각 마디의 역할은 사람이 정한다. 세 칸을 모두 채우지 않고, 끝은 반격 한 번만 둔다.
    roles, fills = PROFILES[boss]
    notes = []
    for bar, role in enumerate(roles):
        for slot, kind in zip(motif, role):
            if kind != "-":
                notes.append([start + bar * 4 + slot / 2, kind])
    for bar in fills:
        accent = max(range(mid + 1, end), key=lambda i: accents[bar, i])
        notes.append([start + bar * 4 + accent / 2, roles[bar][-1]])
    cues = [start + i / 2 for i, k in zip(motif, roles[1]) if k != "-"]
    return dict(motif=[i / 2 for i in motif], cues=cues,
                accents=np.round(accents / accents.max(), 3).tolist(), draft=sorted(notes))


def analyze(path, start):
    data, notes = read_chart(path)
    if data["beatsPerMeasure"] != 4 or not re.fullmatch(r"\$[A-Za-z0-9_/-]+", data.get("musicPath", "")):
        raise ValueError("현재 초안은 내장곡과 마디당 4박을 지원합니다.")
    audio = music_file(data["musicPath"][1:])
    times, curve, fps, duration = onset_curve(audio)
    peaks = candidates(times, curve, fps)
    if not peaks:
        raise ValueError("안정적인 BPM 후보가 없습니다.")
    bpm, origin = data["defaultBpm"], data["startOffset"]
    if not np.isfinite(origin) or not np.isfinite(start) or start < 0 or start % 4:
        raise ValueError("시작은 0 이상의 마디 경계로 지정하고 곡 오프셋을 확인하세요.")
    if origin + (start + 32) * 60 / bpm > duration:
        raise ValueError("8마디가 음원 끝을 넘습니다.")
    section = draft(times, curve, start, bpm, origin, data["bossId"])
    # 구간 경계의 미세한 저장 오차만 줄여 표시한다. 원본 파일은 변경하지 않는다.
    original = [[round(b, 3), k] for b, k in notes if start <= round(b, 3) < start + 32]
    return dict(stage=path.stem, music=audio.name, seconds=round(duration, 3),
                lead=round(flight(data, 16 / 9), 4),
                candidates=peaks, bpm=bpm, offset=origin, start=start, original=original, **section)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("level", type=Path, nargs="?")
    parser.add_argument("--start", type=int, default=64, help="첫 마디의 시작 박")
    parser.add_argument("--examples", action="store_true", help="문서에서 쓰는 세 구간을 JS로 출력")
    args = parser.parse_args()
    try:
        if args.examples and not args.level:
            examples = [analyze(ASSETS / f"Resources/Stage1-{i}.json", beat)
                        for i, beat in enumerate((32, 64, 128), 1)]
            print("// draft.py --examples\nconst examples = [")
            for example in examples:
                print("  " + json.dumps(example, allow_nan=False) + ",")
            print("];")
        elif args.level and not args.examples:
            print(json.dumps(analyze(args.level, args.start), ensure_ascii=False, indent=2, allow_nan=False))
        else:
            parser.error("레벨 하나 또는 --examples를 지정하세요.")
    except (OSError, ValueError, KeyError, RuntimeError, TypeError) as exc:
        parser.error(str(exc))
