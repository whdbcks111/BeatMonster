"""Unity에서 읽은 배치와 실제 PNG를 대조해서 그림 작업실의 목록과 장면을 만든다."""

import argparse
import json
import math
import re
import struct
from pathlib import Path


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
ART = "Assets/Resources/BeatArt/"
CAST = "Assets/03.Graphics/Boss/Cast/"
CATEGORIES = ["보스", "탄막", "주인공", "배경", "효과", "게임 UI", "에디터", "기타"]
PAGES = ["TitleScene", "Settings", "CalibrationScene", "Pause", "Results", "LevelEditor"]
# 보스의 이름을 몰라도 생김새나 무기로 그림을 찾을 수 있게 한다.
KEYWORDS = dict(Sparrow="참새 닭 병아리 허수아비 짚단", SlimePrince="슬라임 젤리", BriarTree="과수원 사과나무 가시나무 도토리",
                Toadstool="버섯 칼잡이", RiverSerpent="물뱀", HillColossus="돌다리 바위",
                SteamCrab="광산 꽃게 집게 굴착기", StormDrake="비룡 번개", DrumBoar="북잡이 멧돼지",
                SilkWeaver="거미 독침", BeaconFox="여우 봉화", SiegeTurtle="공성 거북이 대포",
                IronRam="문지기 산양 방패", MoonOwl="부엉이 올빼미", MirrorShade="거울 분신 검은 고양이",
                BellWraith="망령 종지기")
POSE = dict(Duel="거리 재기", Brace="검 받치기", Step="내딛기", Run="달리기", Idle="대기", Draw="발도 준비", Slash="내려베기", Rise="올려베기", Cross="가로베기",
            Guard="받아치기", Hold="검 맞대기", Push="밀어내기", Recoil="피격", Recover="깃발로 복귀")
BOSS = dict(Ready="대기", Windup="준비", Strike="공격", Down="쓰러짐", Cut="베기", Guard="방어", Weapon="긴 방어")
OLD = dict(FlowerHare="꽃토끼", LakeKoi="연못의 잉어", MirrorJester="거울 광대", GuardianOfGrassland="초원의 수호자",
           Mushboom="버섯", Slime="슬라임")
LABEL = dict(Blue="파란 버튼", Brush="붓 자국", Checkpoint="체크포인트 깃발", Chosen="선택한 항목", Edit="레벨 에디터",
             Exit="나가기", EditorControls="도구 아이콘", Health="보스 체력", Heart="하트", HeartEmpty="빈 하트",
             Markers="타임라인 아이콘", Page="스테이지 번호", Play="게임 시작", Settings="설정", Sheet="창 배경",
             Slip="메뉴 종이", Stamp="선택한 번호", Sync="박자 보정", Track="보정 화면 배경",
             CalibrationMarker_Empty="박자 표시", CalibrationMarker_Filled="박자 강조", Loading="불러오는 중",
             Logo="게임 로고", VerticalGradient="위아래 그늘", MusicalNote="곡 이름 앞 음표", Star_Empty="빈 별",
             Star_Filled_Normal="별", Star_Filled_Perfect="모두 맞혔을 때의 별", NextStage="다음 스테이지",
             PrevStage="이전 스테이지", AddEvent="이벤트 추가", AddNote="노트 추가", Copy="복사", Delete="삭제",
             Duplicate="복제", EventIcon="이벤트", LeftArrow="왼쪽 화살표", RightArrow="오른쪽 화살표", Open="열기",
             Paste="붙여넣기", PauseBtn="일시정지", PlayBtn="재생", PlayOnGameScene="전투에서 테스트",
             SaveAsBtn="다른 이름으로 저장", SaveBtn="저장", SnapIcon="박자선에 맞추기", StopBtn="정지",
             ZoomInBtn="확대", ZoomOutBtn="축소", Sky="하늘", Ground="풀밭", AtkPoint="베기 위치",
             DefPoint="방어 위치", HitPoint="판정 위치", Flower="꽃", MiniMushroomWarrior="버섯 기사",
             MushroomPoison="독", SlimeArrow="화살", SlimeBall="슬라임", Stone="바위",
             Cog="두 번 베는 톱니바퀴", CogCore="톱니바퀴의 붉은 심")
EFFECT = {"blade-lock": "검을 맞댄 불씨", "crit-hit": "피격 불꽃", "hit-spark": "타격 불꽃", "leaf-storm": "나뭇잎",
          "parry": "쳐내기", "rain-splash": "빗방울", "shield-block": "방패 막기", "sword-slash": "검 휘두르기",
          "torch": "횃불", "zap-hit": "감전"}


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def index():
    maps = [line.split()[0] for line in (HERE / "moments.txt").read_text(encoding="utf-8-sig").splitlines() if line.strip()]
    stages, bosses = [], dict(OLD)
    for key in maps:
        level = read(ROOT / "Assets/Resources/Chapters" / (key + ".json"))
        boss = level["bossId"]
        prefab = (ROOT / "Assets/08.Prefabs/Boss/Cast" / (boss + ".prefab")).read_text(encoding="utf-8-sig")
        name = re.search(r"^  bossName: (.*)$", prefab, re.M)[1].strip()
        bosses[boss] = json.loads(name) if name.startswith('"') else name
        def sprite(field):
            return re.search(r"  " + field + r": \{[^}]*guid: (\w+)", prefab)[1]

        # 프리팹마다 공격과 방어의 순서가 다르다. 렌더러와 노트가 붙은 오브젝트를 확인한다.
        renderers = {}
        notes = {}
        for section in prefab.split("\n--- !u!"):
            obj = re.search(r"\bm_GameObject: \{fileID: (-?\d+)", section)
            if not obj:
                continue
            tex = re.search(r"m_Sprite: \{[^}]*guid: (\w+)", section)
            role = re.search(r"noteType: (Attack|Defend)", section)
            if tex:
                renderers[obj[1]] = tex[1]
            if role:
                notes[role[1]] = obj[1]
        poses = [sprite(k + "Sprite") for k in ("display", "windup", "strike", "dead")]
        refs = [poses[0], renderers[notes["Attack"]], renderers[notes["Defend"]], sprite("weaponSprite")]
        stages.append(dict(id=key, name=level["levelName"], boss=boss, title=bosses[boss], keywords=KEYWORDS.get(boss, ""),
                           bpm=level["defaultBpm"], base=refs, poses=poses))
    script = (ROOT / "Assets/02.Scripts/Level/StageArtwork.cs").read_text(encoding="utf-8-sig")
    labels = {source: (title, group or "배경") for source, title, group in
              re.findall(r'\bArt\("([^"]+)", "([^"]+)"(?:, "([^"]+)")?\)', script)}
    for variant, name in re.findall(r'\bVariant\("[^"]+", "([^"]+)", "([^"]+)"\)', script):
        labels[variant] = (name, "탄막")
    return stages, bosses, labels


def describe(path, bosses, labels):
    stem, key = path.stem, path.relative_to(ROOT).as_posix()
    label = LABEL.get(stem, stem)
    cat, source, seq, grid = "기타", "", "", None
    if key.startswith(ART):
        source = key[len(ART):-4]
        if source.startswith("UI/"):
            cat = "에디터" if stem in ("EditorControls", "Markers") else "게임 UI"
            grid = {"EditorControls": [8, 7, 56, 6], "Markers": [8, 6, 48, 6]}.get(stem)
        elif source.startswith("Poses/"):
            cat = "주인공"
            kind, n = re.fullmatch(r"(.+?)(\d+)", stem).groups()
            seq = "Pose/" + kind
            source = "Pose/" + stem
            label = f"{POSE.get(kind, kind)} {int(n) + 1:02}"
        elif source.startswith("PixelFX/"):
            cat, label = "효과", EFFECT[stem]
            grid = {"blade-lock": [4, 4, 16, 24], "crit-hit": [5, 6, 28, 30]}[stem]
        else:
            label, group = labels.get(source, (label, "탄막" if stem in ("Cog", "CogCore") else "기타"))
            cat = {"배경": "배경", "바닥": "배경", "도형": "효과", "전투": "보스"}.get(group, group)
            if stem in ("SlashArc", "Chime", "Blast", "Shard", "Rake"):
                cat = "효과"
    elif key.startswith(CAST):
        who, pose = stem.split("_", 1)
        cat = "탄막" if pose in ("Cut", "Guard", "Weapon") else "보스"
        role = {"Ready": "Boss", "Down": "Defeat", "Guard": "GuardShot"}.get(pose, pose)
        source = role + "/" + who
        seq = "Boss/" + who if cat == "보스" else ""
        label = bosses.get(who, who) + " " + BOSS.get(pose, pose)
    elif "/Boss/" in key:
        cat = "보스"
        label = bosses.get(path.parent.name, path.parent.name) + (" 쓰러짐" if "_Dead" in stem else " 대기" if "_Display" in stem else "")
    elif "/Player/" in key:
        cat = "주인공"
        kind, n = stem.split("_")
        seq = "Old/" + kind
        label = {"PlayerAttack": "원화 베기", "PlayerIdle": "원화 대기", "PlayerDefend": "방어 물결"}[kind] + f" {int(n):02}"
        if kind == "PlayerDefend":
            source = "Guard/" + stem
    elif "/Note/" in key:
        cat, source = "탄막", "Note/" + stem
    elif "/UI/" in key:
        cat = "에디터" if "/LevelEditor/" in key else "게임 UI"
    elif "/Effect/" in key:
        cat = "효과"
    elif "/SheetSamples/" in key:
        meta = read(path.with_suffix(".json"))["meta"]["pixelfx"]
        cat, label = "효과", EFFECT.get(stem, stem)
        grid = [meta["columns"], math.ceil(meta["frames"] / meta["columns"]), meta["frames"], meta["fps"]]
    elif "/Ground/" in key or "/Background/" in key:
        cat, source = "배경", stem
    with path.open("rb") as stream:
        header = stream.read(24)
        if header[:8] != b"\x89PNG\r\n\x1a\n":
            raise ValueError(key)
        w, h = struct.unpack(">II", header[16:])
    record = dict(path=key, name=label, group=cat, w=w, h=h)
    meta = path.with_suffix(".png.meta").read_text(encoding="utf-8-sig")
    if re.search(r"^  textureType: 8$", meta, re.M):
        record["ppu"] = float(re.search(r"^  spritePixelsToUnits: ([\d.]+)$", meta, re.M).group(1))
    if key.startswith(("Assets/03.Graphics/Ground/", "Assets/03.Graphics/Background/")):
        match = re.search(r"spriteBorder: \{x: [\d.]+, y: ([\d.]+), z: [\d.]+, w: ([\d.]+)", meta)
        if match:
            record["border"] = [float(n) / h for n in match.groups()]
    if source:
        record["src"] = source
    if seq:
        record["seq"] = seq
    if grid:
        if w % grid[0] or h % grid[1]:
            raise ValueError(key + " 시트 크기를 확인하세요.")
        record["grid"] = grid
    return record


def pack_layouts(folder, stages, lookup):
    def number(n):
        if not math.isfinite(n):
            raise ValueError("장면에 유효하지 않은 수가 있습니다.")
        return int(n) if n == int(n) else n

    def sprite(v):
        name, x, y, w, h, a, ink, role, uv, sx, sy, glow, hit, *extra = v
        edge = extra[0] if extra else None
        if len(extra) > 1 or edge is not None and (role != 3 or len(edge) != 4 or edge[2] < 0 or not 0 <= edge[3] <= 1):
            raise ValueError("긴 탄의 외곽선 값을 확인하세요.")
        row = [lookup[name], *map(number, (x, y, w, h)), number(a), "" if ink == "FFFFFFFF" else ink,
               role, None if uv == [0, 0, 1, 1] else uv, number(sx), number(sy), number(glow), number(hit),
               list(map(number, edge)) if edge else None]
        while len(row) > 5 and not row[-1]:
            row.pop()
        return row

    def screen(name):
        raw = read(folder / (name + ".json"))
        for ui in raw["ui"]:
            if ui[6] is not None:
                # 기본 테마에 든 체크 표시는 그림 파일이 아니다.
                ui[6] = None if ui[6].endswith(".tss") else lookup[ui[6]]
        return {"ui": raw["ui"], "scene": [sprite(row) for row in raw["stage"] or []]}

    # 레벨 에디터와 같은 이름으로 기술을 찾을 수 있게 한다.
    code = ROOT / "Assets/02.Scripts"
    level = (code / "Manager/Level.cs").read_text(encoding="utf-8-sig")
    inspector = (code / "UI/EditorInspector.cs").read_text(encoding="utf-8-sig")
    spells = re.search(r"enum BossSpell\s*\{([^}]+)", level)[1]
    names = re.search(r"string\[\] SpellNames\s*=\s*\{([^}]+)", inspector)[1]
    spell_names = dict(zip(re.findall(r"\w+", spells), re.findall(r'"([^"]+)"', names), strict=True))

    pages = {name: screen(name) for name in PAGES}
    # UI Toolkit의 파형과 박자선 위에 다른 그림을 올릴 수 있도록 표식을 분리해 둔다.
    timeline = read(folder / "Timeline.json")
    timeline["marks"] = [sprite(s) for s in timeline["marks"]]
    pages["LevelEditor"]["timeline"] = timeline
    frames = 0
    for stage in stages:
        key = stage["id"]
        pages["select-" + key] = screen("select-" + key)
        pages["hud-" + key] = screen("hud-" + key)
        clips = read(folder / (key + ".json"))
        used = set(stage["base"])
        notes = folder / ("Notes-" + key + ".json")
        # 실제 편집기의 탄 그림을 채보와 대조한다. 기본 탄과 속공 다음에 기술을 등장 순서로 둔다.
        if notes.exists():
            chart = read(ROOT / "Assets/Resources/Chapters" / (key + ".json"))
            shots = {}
            for mark, note in zip(read(notes), chart["pattern"], strict=True):
                if mark["id"] != note["id"] or abs(mark["beat"] - note["appearBeat"]) > .001:
                    raise ValueError(key + " 채보가 달라졌습니다. 그림 작업실 장면을 다시 내보내세요.")
                image = lookup[mark["file"]]
                used.add(image)
                if note.get("durationBeats") or image in shots:
                    continue
                role = {"Split": "분열 전", "Fragment": "분열 후", "Armor": "첫 타", "Break": "둘째 타"}.get(note.get("mechanic"))
                if not role:
                    if note.get("spell") in (None, "Bolt"):
                        role = "속공" if note.get("flight") == "Dart" else "기본"
                    else:
                        role = spell_names[note["spell"]]
                shots[image] = [image, role, "방어" if note["noteType"] == "Defend" else "베기"]
            def order(row):
                if row[1] in ("기본", "속공"):
                    return (row[1] == "속공", row[2] == "방어")
                return (2, 0)

            stage["shots"] = sorted(shots.values(), key=order)
        for clip in clips:
            for frame in clip["frames"]:
                frame[0] = [sprite(s) for s in frame[0]]
                used.update(s[0] for s in frame[0])
                frames += 1
        stage["used"] = sorted(used)
        pages[key] = clips
    print(f"전투 {len(stages)}개, {frames:,}프레임")
    return pages


def generate(layouts):
    stages, names, labels = index()
    image_paths = sorted((p for p in (ROOT / "Assets").rglob("*.png")
                          if not {"plugins", "sample", "samples", "textmesh pro"}.intersection(s.lower() for s in p.parts)),
                         key=lambda p: p.as_posix().casefold())
    assets = [describe(p, names, labels) for p in image_paths]
    frames = read(ROOT / ART / "CanvasFrames.json")["frames"]
    guides = {f["name"]: f for f in frames}
    used = set()
    for png, asset in zip(image_paths, assets):
        f = guides.get(png.stem)
        if not f:
            continue
        if png.stem in used or (asset["w"], asset["h"]) != (f["canvasWidth"], f["canvasHeight"]):
            raise ValueError(f"{png}의 이름과 캔버스 크기를 확인하세요.")
        used.add(png.stem)
        h = f.get("placedHeight", f["height"])
        # 작업실과 클립 스튜디오의 원점은 왼쪽 위다.
        asset["guide"] = [f["left"], asset["h"] - f["bottom"] - h, f.get("placedWidth", f["width"]), h]
    if len(used) != len(frames):
        raise ValueError("원화 위치표와 일치하지 않는 PNG가 있습니다. " + ", ".join(sorted(guides.keys() - used)))
    lookup = {a["path"]: i for i, a in enumerate(assets)}
    variants = []
    palette = ART + "ProjectilePalette.bmcolors"
    for band in read(ROOT / palette)["colors"]:
        alias = band.get("name", band["source"])
        art = lookup[ART + "Journey/" + band["source"] + ".png"]
        if "name" in band:
            # 같은 PNG를 쓰더라도 내보낸 맵에서는 종채 두 개를 따로 그릴 수 있다.
            lookup[palette + "#" + alias] = len(assets) + len(variants)
            source = "Journey/" + alias
            variants.append(dict(parent=art, src=source, name=labels[source][0]))
        else:
            lookup[palette + "#" + alias] = art
    guids = {}
    for i, png in enumerate(image_paths):
        meta = png.with_suffix(".png.meta")
        if meta.exists():
            match = re.search(r"^guid: (\w+)", meta.read_text(encoding="utf-8-sig"), re.M)
            if not match:
                raise ValueError(f"{meta}에서 GUID를 찾을 수 없습니다.")
            guid = match[1]
            if guid in guids:
                other = image_paths[guids[guid]]
                raise ValueError(f"{other}와 {png}의 GUID가 같습니다. 두 그림의 .meta 파일을 확인하세요.")
            guids[guid] = i
    for stage in stages:
        stage["base"] = [guids[g] for g in stage["base"]]
        stage["poses"] = [guids[g] for g in stage["poses"]]
        for i, role, label in zip(stage["poses"], ("Boss", "Windup", "Strike", "Defeat"), ("대기", "준비", "공격", "쓰러짐")):
            src = role + "/" + stage["boss"]
            for asset in assets:
                if asset.get("src") == src:
                    asset.pop("src")
                    asset.pop("seq", None)
                    asset["group"] = "기타"
                    asset["name"] += " 이전 그림"
            assets[i].update(name=stage["title"] + " " + label, src=src, seq="Boss/" + stage["boss"], group="보스")
        for idx, title in zip(stage["base"], ("대기", "베기", "방어", "버티기")):
            assets[idx].setdefault("roles", []).append([stage["id"], title])
    data = pack_layouts(layouts, stages, lookup)
    output = HERE / "data"
    output.mkdir(exist_ok=True)
    payload = dict(assets=assets, variants=variants, stages=stages, categories=CATEGORIES)
    # 직접 연 HTML에서도 파일을 읽을 수 있도록 데이터만 담은 외부 스크립트로 내보낸다.
    def compact(item):
        return json.dumps(item, ensure_ascii=False, separators=(",", ":"), allow_nan=False)

    (output / "catalog.js").write_text("window.BM_ART=" + compact(payload) + ";\n", encoding="utf-8")
    with (output / "layouts.js").open("w", encoding="utf-8", newline="\n") as stream:
        stream.write("window.BM_LAYOUT={};\n")
        for key, scene in data.items():
            stream.write(f"window.BM_LAYOUT[{compact(key)}]={compact(scene)};\n")
    print(f"PNG {len(assets)}장, 시트 {sum('grid' in a for a in assets)}개, {output}")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("layouts", type=Path, help="BeatMonsterArtPreview가 만든 JSON 폴더")
    generate(parser.parse_args().layouts)
