"""BeatMonster 채보의 입력 간격과 화면에 남는 탄 수를 읽기 전용으로 조사한다."""
import argparse
import json
import math
import re
import sys
import zipfile
from bisect import bisect_left, bisect_right
from collections import Counter, defaultdict
from itertools import groupby, pairwise
from pathlib import Path
from statistics import median

ROOT = Path(__file__).resolve().parents[4]
ASSETS = ROOT / "Assets"
PREFABS = ASSETS / "08.Prefabs"


def read_chart(path):
    # 내장 채보와 편집기에서 저장한 묶음을 같은 기준으로 비교한다. 음악과 PNG는 풀지 않는다.
    if path.suffix.lower() in (".bmstage", ".zip"):
        if path.stat().st_size > 224 * 1024 * 1024:
            raise ValueError("레벨 묶음이 224MB를 넘습니다.")
        with zipfile.ZipFile(path) as archive:
            entries = [item for item in archive.infolist() if item.filename == "level.json"]
            if len(archive.infolist()) > 512 or len(entries) != 1 or not 0 < entries[0].file_size <= 32 * 1024 * 1024:
                raise ValueError("최상위 level.json과 묶음의 파일 수를 확인하세요.")
            if entries[0].flag_bits & 1:
                raise ValueError("암호를 건 묶음은 지원하지 않습니다.")
            data = json.loads(archive.read(entries[0]).decode("utf-8-sig"))
    else:
        data = json.loads(path.read_text(encoding="utf-8-sig"))
    if not isinstance(data, dict):
        raise ValueError("루트는 레벨 객체여야 합니다.")
    for key in ("defaultBpm", "beatsPerMeasure", "baseScrollSpeed"):
        value = data.get(key)
        if type(value) not in (float, int) or not math.isfinite(value) or value <= 0:
            raise ValueError(f"{key} 값은 양수여야 합니다.")
    if type(data["beatsPerMeasure"]) is not int or data["beatsPerMeasure"] > 64:
        raise ValueError("한 마디는 1~64박입니다.")
    if not isinstance(data.get("pattern"), list) or not data["pattern"]:
        raise ValueError("pattern에 노트가 없습니다.")
    notes = []
    for i, n in enumerate(data["pattern"]):
        if not isinstance(n, dict) or n.get("noteType") not in ("Attack", "Defend"):
            raise ValueError(f"pattern[{i}]의 종류는 이 검사기가 지원하지 않습니다.")
        beat = n.get("appearBeat")
        if type(beat) not in (int, float) or not math.isfinite(beat):
            raise ValueError(f"pattern[{i}]의 판정 박을 확인하세요.")
        duration = n.get("durationBeats", 0)
        if not math.isfinite(duration) or duration < 0 or duration and n["noteType"] != "Defend":
            raise ValueError(f"pattern[{i}]의 버티기 길이 또는 동작을 확인하세요.")
        if n.get("mechanic") not in ("Decoration", "Split"):
            notes.append((beat, n["noteType"][0]))
    if not notes:
        raise ValueError("판정 대상이 없습니다.")
    return data, sorted(notes, key=lambda n: n[0])


def field(text, pattern):
    match = re.search(pattern, text, re.MULTILINE)
    if not match:
        raise ValueError(f"Unity 직렬화 필드를 찾지 못했습니다. {pattern}")
    return match.group(1)


def flight(data, aspect):
    # 이전 구현과 비교할 때만 화면비를 바꾼다. 현재 전투의 구형 자동 탄도는 16:9를 고정 기준으로 삼는다.
    scene = (ASSETS / "01.Scenes/GameScene.unity").read_text(encoding="utf-8")
    play = (PREFABS / "GamePlayEssential.prefab").read_text(encoding="utf-8")
    boss = next((p.read_text(encoding="utf-8") for p in (PREFABS / "Boss").rglob("*.prefab")
                 if p.stem == data["bossId"]), None)
    if not boss:
        raise ValueError("현재 분석 모델에 맞는 보스 프리팹이 없습니다.")
    size = float(field(scene, r"^  orthographic size: (\S+)"))

    def point_x(asset, name):
        target = field(asset, rf"^  {name}: \{{fileID: (-?\d+)\}}")
        transform = asset.split(f"--- !u!4 &{target}\n")[-1].split("\n---")[0]
        return float(field(transform, r"^  m_LocalPosition: \{x: ([^,]+),"))

    distance = 2 * size * aspect - 1 + point_x(boss, "shootPoint") - point_x(play, "hitPoint")
    if distance <= 0:
        raise ValueError("해당 화면비에서는 양쪽 지점의 순서가 바뀝니다.")
    return distance / data["baseScrollSpeed"]


def beat_clock(data):
    changes = sorted((e for e in data.get("events", []) if e.get("kind") == "Tempo"),
                     key=lambda e: e["appearBeat"])
    starts, times, periods = [0], [0], [60 / data["defaultBpm"]]
    for event in changes:
        b, bpm = event["appearBeat"], event["value"]
        if not 1 <= bpm <= 1000 or not 0 <= b <= 10_000_000:
            raise ValueError("변속 위치나 BPM을 확인하세요.")
        times.append(times[-1] + (b - starts[-1]) * periods[-1])
        starts.append(b)
        periods.append(60 / bpm)

    def seconds(beat):
        j = max(0, bisect_right(starts, beat) - 1)
        return times[j] + (beat - starts[j]) * periods[j]
    def beat(seconds):
        j = max(0, bisect_right(times, seconds) - 1)
        return starts[j] + (seconds - times[j]) / periods[j]
    seconds.to_beat = beat
    return seconds


def can_gather(note):
    spell = note.get("spell", "None")
    if note.get("durationBeats") and spell not in ("PincerSnap", "GateDrop", "CrownBind", "ThreadPull", "HarpoonLine"):
        return False
    return note.get("mechanic", "Normal") == "Normal" and spell not in (
        "None", "Bolt", "TwinFlame", "Shrapnel", "SporePod", "FryPod", "GlassBreak")


def timing(data, aspect, *, with_seeds=False):
    # 판정용 목록에서는 갈라지기 전의 탄을 뺀다. 화면에 보이는 탄 수를 셀 때만 포함한다.
    # 사슬은 끝박까지 하나로 세고 분열과 갑옷의 후속 탄은 앞 동작부터 세기 시작한다.
    parents = {(n["mechanic"], n["groupId"]): n["appearBeat"] for n in data["pattern"]
               if n.get("groupId") and n.get("mechanic") in ("Split", "Armor")}
    old = None
    seconds = beat_clock(data)
    rows = []
    casts = defaultdict(list)
    for n in sorted(data["pattern"], key=lambda n: n["appearBeat"]):
        if n.get("mechanic") == "Decoration" or (n.get("mechanic") == "Split" and not with_seeds):
            continue
        beat = n["appearBeat"]
        parent_type = {"Fragment":"Split", "Break":"Armor"}.get(n.get("mechanic"))
        start = parents.get((parent_type, n.get("groupId")))
        windup = n.get("windupBeats", .5)
        lead = n.get("leadBeats", 0)
        if start is not None and beat > start:
            lead, windup = beat - start, 0
        elif not lead and data.get("formatVersion", 1) == 1 and n.get("flight", "Auto") == "Auto":
            if old is None:
                old = flight(data, aspect)
            lead = old
        elif not lead and n.get("flight") == "Dart":
            lead = min(64, max(.25, beat - seconds.to_beat(seconds(beat) - .41)))
        elif not lead:
            lead = 3 if n["noteType"] == "Defend" else 2.5
        if not math.isfinite(lead) or not math.isfinite(windup) or lead <= 0 or windup < 0:
            raise ValueError("비행 박과 준비 길이를 확인하세요.")
        if start is None or beat <= start:
            lead = min(64, max(.25, lead))
        spell, group = n.get("spell", "None"), n.get("groupId")
        if group and can_gather(n):
            casts[group, spell].append(len(rows))
        rows.append((beat, beat + n.get("durationBeats", 0), lead, windup))

    # BeatChart의 소환 묶음과 같이 발사 순서로 자른다. 두 번째 탄부터는 대기 시간도 예고에 들어간다.
    for indices in casts.values():
        first = None
        count = 0
        for i in sorted(indices, key=lambda j: rows[j][0] - rows[j][2]):
            beat, end, lead, windup = rows[i]
            release = beat - lead
            if first is None or count == 5 or release - first > 6:
                first, start, count = release, release - windup, 0
            else:
                rows[i] = beat, end, lead, release - start
            count += 1
    yield from rows


def visible(intervals):
    # 같은 박에 하나가 도착하고 다른 하나가 생기면 도착을 먼저 처리한다.
    edges = sorted((b, amount) for start, end in intervals for b, amount in ((start, 1), (end, -1)))
    count = peak = 0
    for _, amount in edges:
        count += amount
        peak = max(peak, count)
    return peak


def grouped_inputs(notes, ends):
    # 긴 방어는 손을 놓은 순간부터 센다. 역할이 바뀌거나 1.5박을 넘게 쉬면 새 구절이다.
    counts = Counter()
    last_kind, last_end, length = None, None, 0
    for (beat, kind), end in zip(notes, ends, strict=True):
        if kind != last_kind or not 0 < beat - last_end <= 1.5:
            length = 0
        length += 1
        if length == 2:
            counts[kind] += 1
            counts["hits"] += 2
        elif length > 2:
            counts["hits"] += 1
        last_kind, last_end = kind, end
    return dict(attack=counts["A"], defend=counts["D"], hits=counts["hits"], single=len(notes) - counts["hits"])


def spell_phrases(required, schedule):
    # 펼치는 시각이 다른 대열은 같은 groupId를 재사용해도 구분한다.
    # 쪼개진 탄은 모두 같은 박에 몸통에서 출발하므로 여러 조각을 한 번으로 센다.
    groups = {}
    for i, (note, (beat, _, lead, ready)) in enumerate(zip(required, schedule, strict=True)):
        spell = note.get("spell", "None")
        if spell in ("None", "Bolt"):
            continue
        key = (spell, note.get("groupId") or i, round(beat - lead - ready, 5))
        phrase = groups.setdefault(key, dict(spell=spell, beats=[], keys="", holds=[]))
        phrase["beats"].append(beat)
        if note.get("durationBeats"):
            phrase["holds"].append([beat, beat + note["durationBeats"]])
        phrase["keys"] += "J" if note["noteType"] == "Attack" else "F"
    first = {}
    counts = Counter()
    for phrase in groups.values():
        spell = phrase["spell"]
        first.setdefault(spell, dict(beats=phrase["beats"], keys=phrase["keys"], holds=phrase["holds"]))
        counts[spell] += 1
    return dict(counts), first


def checkpoint_sections(beats, checkpoints):
    # 복귀한 박의 탄부터 다시 받는다. 경계의 허용 오차는 BattleSession.Seek와 같다.
    first = min(0, beats[0])
    starts = [first, *sorted({b for b in checkpoints if first < b <= beats[-1] + .00025})]
    indices = [bisect_left(beats, b - .00025) for b in starts] + [len(beats)]
    return [dict(startBeat=start, nextCheckpoint=starts[i + 1] if i + 1 < len(starts) else None,
                 notes=indices[i + 1] - indices[i]) for i, start in enumerate(starts)]


def measure(data, notes, aspect):
    seconds = beat_clock(data)
    beats = [b for b, _ in notes]
    bpm = data["defaultBpm"]
    schedule = list(timing(data, 16/9))
    leads = [n[2] for n in schedule]
    travel = [seconds(b) - seconds(b - lead) for b, _, lead, _ in schedule]
    required = sorted((n for n in data["pattern"] if n.get("mechanic") not in ("Split", "Decoration")),
                      key=lambda n: n["appearBeat"])
    darts = [(b, round(1000 * duration, 2),
              round(1000 * (seconds(b - lead) - seconds(b - lead - ready)), 2))
             for n, duration, (b, _, lead, ready) in zip(required, travel, schedule, strict=True)
             if n.get("flight") == "Dart"]
    # 판정 두 박 전까지 대열이 보이는지, 당기는 순간과 발사 순간이 겹치지는 않는지 확인한다.
    # 직접 편집한 채보의 짧은 준비 동작은 보고만 한다. 오류로 처리하거나 수치를 고치지 않는다.
    tells = []
    for note, (beat, _, lead, ready) in zip(required, schedule, strict=True):
        if not (can_gather(note) or note.get("flight") == "Dart" and not note.get("durationBeats")):
            continue
        release = beat - lead
        start = release - ready
        pull = min(release, max(start, beat - 2))
        tells.append(dict(beat=beat, pull=round(pull, 5),
                          prepareMs=round(1000 * (seconds(release) - seconds(start)), 2),
                          noticeMs=round(1000 * (seconds(beat) - seconds(pull)), 2),
                          short=pull - start < .25 or release - pull < .1))
    # 버티는 손과 베는 손을 분리하되 시작과 끝에 겹치는 입력은 허용하지 않는다.
    gaps = []
    braced_cuts = 0
    last_end = previous = float('-inf')
    for i, (note, (beat, end, _, _)) in enumerate(zip(required, schedule, strict=True)):
        cut = previous < beat < last_end and note["noteType"] == "Attack"
        if i:
            gaps.append(round((seconds(beat) - seconds(previous if cut else last_end)) * 1000, 5))
        if cut:
            braced_cuts += 1
        previous, last_end = beat, max(end, last_end)
    visible_shots = list(timing(data, 16/9, with_seeds=True))
    peak = visible((b - lead, end) for b, end, lead, _ in visible_shots)
    full_peak = visible((b - lead - ready, end) for b, end, lead, ready in visible_shots)
    spells = Counter(n["spell"] for n in required if n.get("spell", "None") not in ("None", "Bolt"))
    casts, first_cast = spell_phrases(required, schedule)
    ends = [end for _, end, _, _ in schedule]
    holds = [(b, end) for b, end, _, _ in schedule if end > b]
    last = max(ends)
    cp = [e["appearBeat"] for e in data.get("events", []) if e.get("isCheckpoint") or e.get("kind") == "Checkpoint"]
    collision = sum(any(b <= point <= end for b, end in holds) for point in cp)
    legacy = data.get("formatVersion", 1) == 1
    old_lead = flight(data, aspect) if legacy else None
    # 원본 반복 판별과 동일하게 4분의 1박 눈금으로 비교한다. 버티기 길이도 구분한다.
    quantized = [(round(b * 4), k) for b, k in notes]
    stride = data["beatsPerMeasure"] * 4
    bars = {}
    for (tick, kind), end in zip(quantized, ends):
        bar, pos = divmod(tick, stride)
        bars.setdefault(bar, []).append((pos, kind, round(end * 4) - tick))
    groups = groupby(sorted(bars), key=lambda i: bars[i])
    runs = []
    for _, indices in groups:
        for _, run in groupby(enumerate(indices), key=lambda p: p[1] - p[0]):
            seq = [v for _, v in run]
            runs.append((len(seq), -seq[0]))
    count, negative_index = max(runs)
    first = -negative_index * data["beatsPerMeasure"]
    end = seconds(max(last, data.get("endBeat", 0)))
    result = max(end, seconds(last + 2.8), seconds(last + 1.7) + 1.25)
    return dict(bpm=bpm, notes=len(notes), attack=sum(k == "A" for _, k in notes),
                holds=len(holds), bracedCuts=braced_cuts, lastBeat=last, lastSec=round(seconds(last), 3),
                endSec=round(result, 3), chartSec=round(end, 3),
                hitsPerSecond=round(len(notes) / end, 3) if end > 0 else None,
                runs=grouped_inputs(notes, ends),
                groupCount=sum(casts.values()), casts=casts, firstCast=first_cast,
                spellHits=sum(spells.values()), spellKinds=len(spells), spells=dict(sorted(spells.items())),
                minGapMs=round(min(gaps), 3) if gaps else None,
                under200ms=sum(g < 199.9 for g in gaps),
                sameBeat=sum(a == b for a, b in pairwise(beats)),
                overlapping=sum(g <= .1 for g in gaps), checkpointConflict=collision,
                quarterOrHalf=sum(b - a in (1, 2) for (a, _), (b, _) in pairwise(quantized)),
                repeatBars=count, repeatFrom=first, repeatTo=first + count * data["beatsPerMeasure"],
                leadBeats=round(min(leads), 4), maxLeadBeats=round(max(leads), 4),
                leadSec=round(min(travel), 3), maxLeadSec=round(max(travel), 3),
                medianFlightMs=round(median(travel) * 1000, 2), dartCount=len(darts),
                tellCount=len(tells), shortTells=[t["beat"] for t in tells if t["short"]],
                minPreparationMs=min((t["prepareMs"] for t in tells), default=None),
                minNoticeMs=min((t["noticeMs"] for t in tells), default=None),
                darts=[dict(beat=b, flightMs=t, prepareMs=w) for b, t, w in darts],
                peak=peak, peakWithWindup=full_peak, checkpoints=cp,
                retryOnMiss=data.get("retryOnMiss", True), sections=checkpoint_sections(beats, cp),
                target=math.ceil(len(notes) * data.get("clearHitPercent", 0) / 100),
                previousLead=round(old_lead, 4) if legacy else None)


def parse_aspect(text):
    try:
        w, h = map(float, text.split(":"))
        if min(w, h) > 0 and math.isfinite(w + h):
            return w / h
    except ValueError:
        pass
    raise argparse.ArgumentTypeError("화면비는 16:9 형식으로 입력하세요.")


def journey_paths():
    """선곡 순서를 콘텐츠와 따로 관리하지 않도록 StageCatalog의 참조를 따라간다."""
    def guid_index(folder, suffix):
        return {field(m.read_text(encoding="utf-8-sig"), r"^guid: (\w+)"): m.with_suffix("")
                for m in (ASSETS / folder).glob("*." + suffix + ".meta")}

    def links(file, tag, lookup):
        for guid in re.findall(tag + r":?\s*\{fileID: \d+, guid: (\w+),", file.read_text(encoding="utf-8-sig")):
            if guid not in lookup:
                raise ValueError(f"{file}에서 연결한 파일을 찾지 못했습니다. {guid}")
            yield lookup[guid]

    worlds = guid_index("09.ScriptableObjects/World", "asset")
    charts = guid_index("Resources/Chapters", "json")
    for world in links(ASSETS / "Resources/StageCatalog.asset", "-", worlds):
        yield from links(world, "levelFileAsset", charts)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("levels", nargs="*", type=Path)
    parser.add_argument("--aspect", type=parse_aspect, default="16:9", help="개편 전의 화면비별 자동 노출 길이와 비교")
    scope = parser.add_mutually_exclusive_group()
    scope.add_argument("--all", action="store_true", help="기존 세 곡과 모든 챕터를 포함")
    scope.add_argument("--journey", action="store_true", help="현재 여정만 선곡 순서로 비교")
    parser.add_argument("--json", action="store_true")
    args = parser.parse_args()
    paths = args.levels or sorted((ASSETS / "Resources").glob("Stage*.json"))
    if args.journey:
        if args.levels:
            parser.error("--journey와 개별 파일은 따로 지정하세요.")
        try:
            paths = list(journey_paths())
        except (OSError, ValueError) as exc:
            parser.error(str(exc))
    if args.all:
        paths = list(dict.fromkeys([*paths, *sorted((ASSETS / "Resources/Chapters").glob("*.json"))]))
    if not paths:
        parser.error("확인할 채보를 찾지 못했습니다.")
    results = {}
    for path in paths:
        try:
            data, notes = read_chart(path)
            r = results[str(path)] = measure(data, notes, args.aspect)
        except (OSError, ValueError, KeyError, TypeError, AttributeError, zipfile.BadZipFile, NotImplementedError) as exc:
            parser.error(f"{path} 파일을 확인하세요. {exc}")
        if not args.json:
            print(f"{path.stem} | {r['bpm']} BPM | {r['notes']}타 (공격 {r['attack']}, "
                  f"방어 {r['notes'] - r['attack']}, 버티기 {r['holds']}, 버티며 베기 {r['bracedCuts']}) | 마지막 {r['lastBeat']:g}박, {r['lastSec']}초")
            print(f"  200ms 미만 {r['under200ms']}쌍, 동시 {r['sameBeat']}쌍 | "
                  f"같은 마디 최장 {r['repeatBars']}회 [{r['repeatFrom']}, {r['repeatTo']})")
            print(f"  비행 {r['leadBeats']}~{r['maxLeadBeats']}박 | 최대 {r['peak']}발 "
                  f"(예고 포함 {r['peakWithWindup']}발) | 처치 {r['target']}타 | 충돌 {r['overlapping'] + r['checkpointConflict']}건")
            if r["retryOnMiss"]:
                busiest = max(r["sections"], key=lambda section: section["notes"])
                point = busiest["nextCheckpoint"]
                until = f"{point:g}박 직전" if point is not None else "곡 끝"
                print(f"  하트 3개 | 입력이 가장 많은 구간 {busiest['startBeat']:g}박부터 {until}까지 {busiest['notes']}타")
            else:
                print("  하트 없이 끝까지 연주")
            dart_times = [d["flightMs"] for d in r["darts"]]
            detail = ""
            if dart_times:
                low, high = min(dart_times), max(dart_times)
                detail = f" ({low:g}ms)" if low == high else f" ({low:g}~{high:g}ms)"
            print(f"  비행 중앙값 {r['medianFlightMs']:g}ms | 속공 {r['dartCount']}타{detail}")
            if r["tellCount"]:
                print(f"  당기는 동작 {r['tellCount']}타 | 준비 최소 {r['minPreparationMs']:g}ms | "
                      f"당긴 뒤 판정까지 최소 {r['minNoticeMs']:g}ms | 예고가 짧은 탄 {len(r['shortTells'])}개")
            if r["spellKinds"]:
                print(f"  보스 기술 {r['spellKinds']}종 {r['groupCount']}회 {r['spellHits']}타 | 초당 {r['hitsPerSecond']}타")
                if args.journey:
                    for spell, first in r["firstCast"].items():
                        beats = ", ".join(f"{b:g}" for b in first["beats"])
                        hold = "".join(f", {a:g}~{b:g}박 방어 유지" for a, b in first["holds"])
                        print(f"    {spell} {r['casts'][spell]}회 | 처음 {first['keys']} ({beats}박{hold})")
            runs = r["runs"]
            print(f"  연속 베기 {runs['attack']}구간, 연속 방어 {runs['defend']}구간 | "
                  f"묶인 입력 {runs['hits']}타, 한 번만 치는 입력 {runs['single']}타")
            if r["previousLead"] is not None:
                print(f"  개편 전 화면비 기준 예상 비행 {r['previousLead']}박")
    if args.json:
        print(json.dumps(results, ensure_ascii=False, indent=2))
    return int(any(r["overlapping"] or r["checkpointConflict"] for r in results.values()))


if __name__ == "__main__":
    sys.exit(main())
