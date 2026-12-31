"""마을에서 성까지 열여섯 전투를 편곡한다. --out으로 비교본을 먼저 만들고 직접 고친 채보는 유지한다."""
import argparse
import json
import sys
from pathlib import Path
from uuid import UUID, uuid5

sys.dont_write_bytecode = True
from chart_report import ASSETS

TARGET = ASSETS / "Resources/Chapters"
NAMESPACE = UUID("e05949a9-0f3c-4685-8ae1-261565af00dc")
PULSES = json.loads(Path(__file__).with_name("journey-pulses.json").read_text(encoding="utf-8"))
SPELLS = dict(
    feather="FeatherFan",
    slime="SlimeSpring", punch="JellyPunch",
    briar="Briar", sling="SeedSling",
    spore="SporePod", spring="SpringCap", draw="DrawBlade",
    wave="TidalWave", fry="FryPod", skip="WaterSkip",
    rock="Uproot", wheel="WheelRoll", quake="Quake",
    gun="Cannon", shell="Shrapnel", wind="GearWind", claw="PincerSnap",
    bolt="Thunder", gale="WindShear", link="StormLink", dive="StormDive",
    rim="RimCall", roll="DrumRoll", echo="CymbalEcho", march="DrumBreak",
    stitch="CrossStitch", loom="Shuttle", sew="ThreadPull", ribbon="RibbonKnot",
    lamp="LampRelay", wing="PaperFlock", maple="LeafFall", dusk="NightSignal",
    volley="BoltRain", iron="IronRain", tow="HarpoonLine", winch="Counterweight",
    line="Phalanx", ward="Bulwark", drop="GateDrop", key="LockShot",
    moon="MoonOrbit", quill="NightDive", eclipse="Eclipse", talon="Talons",
    mirror="LookingGlass", glass="GlassBreak", card="CardTrick", juggle="Juggle", hat="HatTrick",
    gate="Requiem", toll="Toll", knight="KnightMarch", swing="Pendulum", seal="Seal", bind="CrownBind",
)
SPLITS = {"spore": 2, "fry": 2, "shell": 3, "glass": 2}

STAGES = [
    ("FirstSteps", "Sparrow", "Village", "풍차 마을", "HydroSlay", "Slay The Evil",
     140, .03, "Meadow", "Petal",
     "왕성의 종이 울렸다. 호밀 사범이 발사대에 깃살 세 발을 건다."),
    ("SlimeRush", "SlimePrince", "Mill", "물레방앗간 다리", "HydroVoyage", "Space Adventure",
     140, .03, "Meadow", "Mist",
     "푸딩 왕자가 다리를 막아섰다. 말랑한 두 주먹이 한껏 부풀어 오른다."),
    ("WaltzMeadow", "BriarTree", "Orchard", "가시밭이 된 과수원", "HydroRush", "Rush Point",
     140, .03, "Meadow", "Petal",
     "종소리에 홍옥이 눈을 떴다. 가지가 뒤로 휘면서 단단한 열매 두 알이 흔들린다."),
    ("MushroomDuel", "Toadstool", "Grove", "버섯 숲의 결투", "HydroVaniaFirst", "MonsterVania #1",
     132, .03, "Dusk", "Mist",
     "포자 사이로 표고의 칼이 번뜩인다. 칼집에서 바람이 두 번 일었다."),
    ("StillWater", "RiverSerpent", "Jetty", "산기슭 나루터", "HydroPlanet", "Unknown Planet",
     140, .03, "Frost", "Rain",
     "여울이 나루터 말뚝을 휘감았다. 커다란 물방울 속에 두 줄기 물살이 보인다."),
    ("StoneChain", "HillColossus", "Viaduct", "무너진 돌다리", "HydroBattle", "Boss Battle",
     132, .03, "Meadow", "Mist",
     "모스가 돌다리를 내리쳤다. 바윗덩이가 비탈을 굴러온다."),
    ("GearHeart", "SteamCrab", "Mine", "폐광의 지름길", "HydroDungeon", "Perilous Dungeon",
     128, .03, "Ember", "Embers",
     "폐광에서 볼트의 태엽이 다시 돈다. 포신 안에서 쇳조각들이 달그락거린다."),
    ("StormRelay", "StormDrake", "Pass", "번개 치는 고갯길", "HydroMission", "Last Mission",
     140, .03, "Storm", "Rain",
     "고갯마루에 먹구름이 몰려온다. 바르칸의 뿔에 번개가 모인다."),
    ("WarDrums", "DrumBoar", "Outpost", "북소리 초소", "HydroMarch", "Battle Theme II (full)",
     148, round(.03 + 2.5 * 60 / 148, 7), "Dusk", "Mist",
     "브루노가 북을 치면 화살이 쏟아진다. 고개를 숙이면 돌진할 차례다."),
    ("SilkRoad", "SilkWeaver", "Workshop", "찢어진 군기", "HydroSky", "Traveling the Sky",
     137, .03, "Meadow", "Petal",
     "아라네의 거미줄이 군기를 뒤덮었다. 독침 뒤로 두 매듭이 따라온다."),
    ("BeaconHill", "BeaconFox", "Beacon", "봉화 언덕", "HydroBeacon", "Battle Theme IV (full)",
     138, .03, "Dusk", "Embers",
     "홍련이 마지막 봉화에 불을 붙인다. 불씨 사이로 푸른 여우불이 날아든다."),
    ("SiegeBridge", "SiegeTurtle", "Drawbridge", "해자를 건너서", "HydroEvil", "The Evil One",
     151, .03, "Storm", "Rain",
     "던컨이 성 앞의 다리를 끌어올린다. 쇠구슬을 받아쳐 도르래를 부수자."),
    ("Gatekeeper", "IronRam", "Gate", "굳게 닫힌 성문", "HydroVania", "MonsterVania #2",
     134, .03, "Dusk", "Embers",
     "성문 앞에 발터가 버티고 섰다. 빗장을 뽑자 철창이 떨어진다."),
    ("MoonGarden", "MoonOwl", "Cloister", "달빛 정원", "HydroDarkness", "Infinite Darkness",
     140, .03, "Moon", "Petal",
     "보름달이 가려졌다. 루나가 발톱을 세우고 날개를 접는다."),
    ("MirrorBall", "MirrorShade", "Gallery", "거울 회랑", "HydroJester", "Jester Battle",
     140, .03, "Dusk", "Snow",
     "거울 속 녹스가 나보다 먼저 칼을 뽑았다. 칼끝을 따라 유리가 갈라진다."),
    ("BellThirteen", "BellWraith", "Throne", "왕좌에 깃든 망령", "HydroStrong", "Strong Boss",
     158, .03, "Belfry", "Embers",
     "모르트가 마지막 종을 울린다. 왕좌 앞에 쓰러진 기사들이 일어선다.")
]

# 한 칸은 두 마디다. /로 기술을 나누고, 직접 연주하는 구절은 J와 F로 적는다.
# a는 두 번 베기, h는 반 박 단위의 버티기, !는 끝음 속공이다.
PHRASES = {
    "FirstSteps": """
        feather FF/FF JJ/h4 JJ/FF
        feather/FF FF/JJ JJ/FF/JJ FF/h4
        feather/JJ FF/FF JJ/FF/JJ FF/JJ!
        feather/FF FF/JJ! JJ/h3 FF/JJ/FF
        feather/JJ FF/FF JJ/FF/JJ FF/h4
        feather/FF! JJ/FF/JJ FF/feather JJJ
    """,
    "SlimeRush": """
        JJ/FF JJ/JJ! FF/JJ! slime/FF!
        slime/JJ punch/JJ! JJ/FF/JJ FF/h4
        slime/FF JJ/FF! slime/FF JJ/FF!/h3
        slime/FF slime/FF! JJ/punch/JJ punch/h4
        slime/FF punch/JJ!/punch FF/slime/FF JJ/FF/h4
        JJ/FF/JJ JJ/punch/FF punch/slime/FF slime
    """,
    "WaltzMeadow": """
        JJ/FF sling/JJ! briar/FF/JJ sling/JJJ!
        briar/FF JJ/sling/FF briar/FF! JJ/h4/FF!
        sling/JJ/FF briar/sling JJ/FF/JJ! briar/sling/sling
        briar/FF/JJ briar/FF! sling/JJ/FF JJ/h4/JJ!
        sling/briar sling/JJ!/FF! briar/sling/JJ sling/h3/JJ!
        briar/FF/JJ! sling/JJ
    """,
    "MushroomDuel": """
        JJ JJ/FF spring/FF/JJ JJ/h4
        spring/FF/JJ draw/JJ/spring spore/draw/JJ FF/spring/FF
        spore/spring/JJ draw/h4/FF spring/draw/spring spring/draw/JJJ
        spore/FF/spring draw/JJ/FF! spring/draw/JJ spore/FF/JJJ
        JJ/h4 h8 draw/JJ/FF spring/FF/JJ
        spring/draw/spring spring/draw/JJJ spore/spring/draw FF/spring/FF
        spore/spring/JJ draw/h4/FF spring/draw/spring spring/draw/JJJ
        spring/spore/draw draw/JJ/spring spore/draw/spring FF/spring/FF JJ/draw
    """,
    "StillWater": """
        JJ/FF wave/JJ! wave/JJJ fry/FF/JJ!
        wave/JJ skip/FF! skip/FF/JJ skip/h3/JJ!
        skip/fry wave/FF! wave/skip FF/h3/FF/JJ
        skip/wave skip/fry fry/wave skip/FF/h3
        wave/skip/FF wave/skip h3/fry/FF JJ/FF
    """,
    "StoneChain": """
        JJ/FF rock/JJ/FF rock/a/FF/JJ JJ/h4/FF
        quake/wheel wheel/a/rock/FF rock/JJJ/FF! wheel/h4/FF
        wheel/quake rock/h6 quake/wheel/FF a/wheel/rock
        FF/h4/JJ wheel/FF/rock JJ/FF/JJ!/FF rock/a/FF/JJ
        rock/wheel/FF a/quake/JJ! rock/wheel/FF wheel/h4/FF!
        quake/rock/JJ wheel/FF/a/FF rock/JJJ/FF! rock/h5/JJ!
        wheel/rock/FF/JJ a/wheel/rock/FF! rock/wheel/JJ rock/JJ
    """,
    "GearHeart": """
        gun/JJ gun/wind/FF gun/claw/JJ FF/a/h4
        gun/FF/JJ! claw/gun/JJ! gun/wind/FF gun/h3/FF!
        claw/a/gun shell/gun/JJ! gun/FF/JJ wind/FF!/h4
        gun/claw/JJ! a/gun/FF! gun/wind/FF! shell/h3/FF/JJ
        wind/FF/wind gun/wind/claw claw/gun/wind gun/a/FF!/JJ
        gun/gun/FF shell/wind/FF claw/JJ/gun wind/FF/h3/JJJ!
        gun/wind/FF a/wind/gun gun/FF/wind gun/h3/FF
        claw/shell/wind gun/JJ
    """,
    "StormRelay": """
        link gale/FF link/FF JJ/h4/FF
        link/bolt/FF gale/dive/JJ bolt/gale/FF dive/h4/JJ
        link/bolt/FF gale/bolt/FF link/gale/dive bolt/h3/FF
        gale/bolt/JJ bolt/dive/JJ bolt/link/FF FF/h3/JJ
        link/bolt/FF gale/link/FF! gale/bolt/JJ link/FF
    """,
    "WarDrums": """
        rim rim/rim rim/FF/JJ rim/h4/JJ
        march/roll march/rim rim/roll rim/h4/FF
        rim/march/FF rim/march rim/march/FF rim/h4/JJ
        rim/roll march/echo roll/echo rim/march
        rim/roll rim/FF/JJ rim/h4/FF march/roll
        march/echo rim/roll roll/h4/JJ rim/march/FF
        march/roll rim/march/FF rim/h4/JJ rim/march
        march/echo roll
    """,
    "SilkRoad": """
        stitch loom/loom/JJ stitch/loom/JJ sew/stitch/JJ
        loom/stitch/JJ ribbon/loom/JJ stitch/ribbon/JJ sew/loom/JJJ
        stitch/loom/JJ ribbon/stitch/FF sew/ribbon ribbon/loom/JJ
        loom/stitch/JJ ribbon/stitch sew/loom/JJ stitch/ribbon/JJ
        h10 h8/JJ loom/stitch/JJ sew
    """,
    "BeaconHill": """
        lamp lamp/wing/JJ lamp/lamp/FF wing/lamp/FFF
        dusk/FF/JJ lamp/h3/FF maple/wing/JJ dusk/maple/JJ
        maple/wing/JJ dusk/wing/JJ dusk/FF/JJ wing/h4/FF
        lamp/dusk/JJ maple/dusk lamp/wing/JJ maple/h3/FF
        dusk/maple maple/lamp/FF maple/wing/JJ maple/dusk
        lamp/FF/JJ wing/h4/FF lamp/dusk/JJ lamp/wing
    """,
    "SiegeBridge": """
        volley volley/iron iron/volley iron/volley
        winch/volley winch/volley tow/iron tow/iron
        iron/volley volley/iron tow/winch tow/iron
        iron/volley volley/iron winch/iron tow/volley
        winch/iron tow/iron winch/volley iron/volley
        tow/iron winch/volley volley/iron tow/volley
        iron/winch volley
    """,
    "Gatekeeper": """
        line/JJ line/a/FF drop/line ward/h4/JJ!
        drop/a/key drop/FF/JJ! line/key/FF a/FF/h3/JJJ!
        line/ward/a key/line/JJ drop/key/FF! line/h4/FF
        line/key key/a/drop line/key/FF a/h3/line
        drop/line/JJ line/key/FF line/key/FF ward/JJ
    """,
    "MoonGarden": """
        h5/J J/h5 J/h5 J/h5
        moon/talon/moon/quill moon/talon/moon/quill eclipse/moon/quill moon/talon/moon/quill
        moon/talon/moon/quill eclipse/moon/quill moon/JJ/moon/JJ FF/h4/talon
        moon/talon/moon/quill moon/talon/moon/quill eclipse/moon/quill moon/talon/moon/quill
        moon/talon/moon/quill eclipse/moon/quill moon/talon/moon/quill moon/talon/moon/quill
        moon/JJ/moon/JJ FF/JJ/h6 h6/J JJ
    """,
    "MirrorBall": """
        mirror/JJ juggle/mirror/FF mirror/glass/glass juggle/card/h3
        mirror/glass/card mirror/juggle card/glass/hat mirror/h4/FF
        mirror/juggle mirror/JJ/FF glass/mirror/FF juggle/h4/FF
        mirror/glass/card mirror/glass/juggle mirror/glass/hat mirror/h3/FF
        mirror/juggle mirror/card/FF glass/mirror/hat juggle/h3/FF
        mirror/glass/card mirror/juggle mirror/glass/hat mirror/h3/FF
        mirror/juggle/FF mirror/card/FF glass/mirror/hat mirror
    """,
    "BellThirteen": """
        gate gate/knight gate/toll knight/h4/FF
        toll/a/toll knight/toll knight/knight seal/h5
        gate/knight gate/swing knight/toll/FF knight/h4/FF
        knight/gate knight/gate knight/swing/JJ gate/h5
        seal/knight knight/toll/FF knight/swing/JJ gate/h5
        gate/knight/J knight/J/knight/J gate/FF/toll gate/knight
        gate/knight knight/h4/FF toll/a/toll knight/toll
        gate/knight seal/h5 gate/knight gate/swing
        knight/toll/FF knight/h4/FF knight/gate knight/gate
        knight/swing/JJ gate/h5 seal/knight/J knight/J/toll/FF
        knight/swing/JJ gate/h5 gate/knight/JJ gate
    """
}


# 게임 안에서 보스 기술을 넣을 때도 이 파일의 입력과 간격을 읽는다.
# 북소리 초소는 전투 예비박에 못갖춘마디를 연주한다. 봉화 언덕은 온전한 첫 마디를 비운다.
INTRO = {"BeaconHill": 4}

# 새 조작을 배울 때만 멈춘다. 발사 순서와 궤적은 전투 중에 읽는다.
# 실제로 누르는 첫 박을 적고, 마지막 값으로 직전 입력과 겹치지 않는 예고 길이를 정한다.
LESSONS = {
    'FirstSteps': [('cut', 4, '금빛 깃살을 베세요.', 1.75), ('guard', 11, '파란 깃살을 막으세요.', 1.5)],
    'StillWater': [('hold', 58.5, '물살이 잦아들면 손을 떼세요.', .875)],
    'SilkRoad': [('brace', 24, '막은 채로 매듭을 베세요.', .875)],
}
RHYTHMS = json.loads((ASSETS / 'Resources/ScoreMaps/SpellRhythms.json').read_text(encoding='utf-8'))


def groups(token, rank):
    for part in token.split('/'):
        if part.startswith('h') and part[1:].isdigit():
            yield 'h', 'F', int(part[1:]), False, (0,)
        elif part == 'a':
            yield 'a', 'JJ', 0, False, (0, 2 if rank == 6 else 1)
        elif part in SPELLS:
            rhythm = RHYTHMS[SPELLS[part]]
            keys = rhythm['keys']
            offsets = tuple(round(2 * t) for t in rhythm['beats'])
            assert len(keys) == len(offsets) and offsets[0] == 0
            assert len(keys) == SPLITS.get(part, len(keys))
            yield part, keys, 0, rhythm.get('fastEnd', False), offsets
        else:
            keys = part.rstrip('!')
            assert 1 <= len(keys) <= 5 and set(keys) <= set('JF')
            yield '', keys, 0, part.endswith('!'), None


# 직접 정한 시작 구절, 강박에서 버티는 구간과 쉬는 구간이다. 숫자는 반 박이다.
PINS = {
    (1, 0): (8, 10, 12), (1, 1): (6, 8, 11, 13), (1, 2): (5, 7, 10),
    (2, 3): (0, 2, 4, 8, 12), (2, 4): (0, 2, 4, 8, 12),
    # 후렴의 새 타격은 이미 익힌 두 주먹, 밤송이 두 발, 발도와 돌바퀴로 채운다.
    (2, 17): (0, 1, 6, 8, 12, 13),
    (3, 11): (0, 2, 4, 8, 9, 12, 13),
    (3, 16): (0, 1, 4, 6, 8),
    (4, 0): (8, 12), (4, 3): (0, 4, 8),
    (4, 16): (0, 2, 8), (4, 17): (0,),
    (6, 9): (0, 2, 8),
    (9, 0): (8, 10, 12), (9, 1): (0, 2, 4, 8, 10, 12),
    (10, 16): (0,), (10, 17): (0, 14, 15),
    (7, 3): (0, 2, 4, 5, 8),
    (8, 10): (0, 2, 4, 6, 8, 10, 11, 12, 14),
    (8, 15): (0, 2, 8, 12, 14),
    (14, 0): (8, 15), (14, 1): (0, 8),
    (14, 2): (0, 8), (14, 3): (0, 8),
    (14, 10): (0, 2, 3, 5, 6, 8, 10, 11, 12, 14),
    (14, 20): (0, 2, 3, 5, 6, 8, 10, 11, 12, 14),
    (14, 21): (0, 1, 4, 6, 8), (14, 22): (1, 10), (14, 23): (0, 8),
    (15, 9): (0, 1, 2, 4, 6, 8, 11, 14),
    (15, 13): (0, 1, 2, 4, 7, 8, 10, 11, 12, 13),
    # 기사의 검을 두 번 막고 뒤따르는 기사의 가슴을 벤다. 180박에는 종채 두 개를 먼저 받아친다.
    (16, 20): (0, 2, 4, 6, 8, 10, 12, 13, 14),
    (16, 21): (0, 2, 4, 5, 6, 8, 10, 12, 13, 14),
    (16, 22): (0, 2, 4, 6, 8, 9, 10, 12, 14),
    (16, 38): (0, 2, 4, 6, 8, 10, 12, 13, 14),
    (16, 39): (0, 2, 4, 5, 6, 7, 9, 11, 13, 14),
    (16, 42): (0, 2, 4, 6, 8, 10, 12, 13, 14, 15),
}


def place(rank, index, token, weights, last, before_split):
    parts = list(groups(token, rank))
    if (rank, index) in PINS:
        return PINS[rank, index]
    # 기술 안쪽의 리듬은 잠그고 소절에서 시작할 자리만 찾는다. 같은 음형은 같은 연주를 허용한다.
    best = None
    slow = rank in (1, 2, 12)
    pairs = (2, 3, 4) if slow else (1, 2, 3)

    def search(i, previous, ticks, score):
        nonlocal best
        if i == len(parts):
            rest = 16 - previous
            minimum = 6 if last else 4 if before_split and rank == 4 else 3 if before_split else 2
            if parts[-1][0] in ('sew', 'tow'):
                minimum = max(3 if parts[-1][0] == 'sew' else 4, minimum)
            if parts[-1][0] == 'a':
                minimum = max(3, minimum)
            if rest < minimum or (rest > 8 and not last):
                return
            value = score - 1.1 * abs(rest - (6 if last else 3 if rank < 7 else 2))
            if best is None or value > best[0]:
                best = value, ticks
            return
        key, roles, length, dart, fixed = parts[i]
        space = 4 if key in SPLITS and rank == 4 else 3 if key in SPLITS else 2
        if i and parts[i-1][0] in ('a', 'sew', 'tow'):
            space = max(4 if parts[i-1][0] == 'tow' else 3, space)
        # 달빛 정원의 여섯 음이 이어지는 선율에서만 다음 음형을 바로 받는다.
        if rank == 14 and key in ('moon', 'eclipse') and i:
            space = 1
        if not i:
            first = 7 if index == 0 else 0
            slots = range(first, first + (1 if index > 0 and index % 4 == 0 else 3))
        else:
            slots = range(previous + space, min(previous + 7, 16))
        options = [fixed] if fixed else [(0,)] if len(roles) == 1 else [
            tuple(j * gap for j in range(len(roles))) for gap in pairs]
        for start in slots:
            for rhythm in options:
                end = start + rhythm[-1] + length
                if end >= 16:
                    continue
                at = tuple(start + t for t in rhythm)
                value = sum(weights[t] + (t % 2 == 0) + (t % 4 == 0) * 1.2 -
                            max(0, 3 - weights[t]) * 5 for t in at)
                if length:
                    value += weights[end] * .64 + (end % 2 == 0)
                value += 2 if start % 8 == 0 else 0
                if i and (start - previous >= 3 or start % 8 == 0):
                    value += 1.5
                if not fixed and len(roles) > 1:
                    value -= abs(rhythm[1] - 2) * (2.8 if rank <= 6 else 1)
                search(i + 1, end, ticks + at, score + value)

    search(0, -1, (), 0)
    assert best is not None, (rank, index, token)
    return best[1]


class Score:
    def __init__(self, rank, spec):
        key, boss, landmark, title, music, name, bpm, offset, theme, weather, story = spec
        self.key, self.rank, self.rate = key, rank, bpm / 60
        self.notes, self.events = [], []
        motifs = PHRASES[key].split()
        intro = INTRO.get(key, 0)
        end = intro + len(motifs) * 8
        # 실제 입력이나 버티기 길이가 바뀐 곡만 이전 점수와 분리한다.
        edition = {
            'FirstSteps': 5, 'SlimeRush': 5, 'WaltzMeadow': 5, 'MushroomDuel': 6,
            'StillWater': 3, 'StoneChain': 5, 'GearHeart': 5, 'StormRelay': 4,
            'WarDrums': 1, 'SilkRoad': 1, 'BeaconHill': 1, 'SiegeBridge': 1,
            'Gatekeeper': 4, 'MoonGarden': 3, 'MirrorBall': 4, 'BellThirteen': 5
        }[key]
        movement = {
            'Village': 'Duel', 'Mill': 'Advance', 'Orchard': 'Stand', 'Grove': 'Duel',
            'Jetty': 'Stand', 'Viaduct': 'Advance', 'Mine': 'Pursuit', 'Pass': 'Pursuit',
            'Outpost': 'Stand', 'Workshop': 'Stand', 'Beacon': 'Stand', 'Drawbridge': 'Advance',
            'Gate': 'Stand', 'Cloister': 'Duel', 'Gallery': 'Duel', 'Throne': 'Stand'
        }[landmark]
        self.level = dict(levelUuid=str(uuid5(NAMESPACE, key)), scoreEdition=edition, formatVersion=2, levelName=title,
                          bossId=boss, landmark=landmark, story=story, musicName=name, musicPath='$'+music,
                          authorName='HydroGene', defaultBpm=bpm, beatsPerMeasure=4, startOffset=offset, endBeat=end,
                          baseScrollSpeed=4, chase=movement in ('Advance', 'Pursuit'), movement=movement,
                          theme=theme, backgroundId='Sky', groundId='Ground',
                          retryOnMiss=True, clearHitPercent=[50, 55, 55, 60, 60, 65, 65, 65, 65, 66, 67, 68, 70, 70, 72, 75][rank-1],
                          fadeBeats=3, rimStrength=1, pattern=self.notes, events=self.events)
        pulses = list(map(int, PULSES[key]))
        assert len(pulses) == end * 2, (key, end, len(pulses))
        self.cue(0, 'State', playDustParticle=rank <= 4, text=title)
        self.cue(0, 'Weather', end, preset=weather, value=.19 if rank <= 3 else .34)
        self.previous = -100
        self.seen = set()
        phrases = []
        for index, token in enumerate(motifs):
            start = intro + index * 8
            weights = pulses[int(start*2):int(start*2)+16]
            ticks = place(rank, index, token, weights, index == len(motifs)-1,
                          index+1 < len(motifs) and next(groups(motifs[index+1], rank))[0] in SPLITS)
            beats = iter([start + tick * .5 for tick in ticks])
            for move, roles, length, dart, fixed in groups(token, rank):
                at = [next(beats) for _ in roles]
                if fixed:
                    assert tuple(round(2 * (t - at[0])) for t in at) == fixed
                # 왕의 사슬은 원래 네 박을 그대로 쓰되, 첫 박부터 붙들고 두 번 벤 뒤 마지막에 다시 막는다.
                if move == 'gate' and at[0] in {72, 152, 184, 248, 276, 328, 345}:
                    move, roles = 'bind', RHYTHMS['CrownBind']['keys']
                    assert tuple(t - at[0] for t in at) == tuple(RHYTHMS['CrownBind']['beats'])
                # 채보의 쉼과 타점은 남기되 첫 월드에서는 한 번씩만 누른다.
                # 버티면서 다른 손으로 베는 동작은 거미전에서 처음 가르친다.
                if (rank <= 4 and (length or move in SPLITS)) or (rank <= 8 and move == 'claw'):
                    move, length, dart = '', 0, False
                phrases.append((at, move, roles, length, dart))
            assert next(beats, None) is None
        for i, phrase in enumerate(phrases):
            following = phrases[i+1][0][0] if i+1 < len(phrases) else end
            self.phrase(*phrase, following)
        self.direct(end)
        self.finish(end)

    def cue(self, beat, kind, duration=0, **options):
        item = dict(id=f'{self.key}-e{len(self.events):03}', appearBeat=round(beat, 5), kind=kind)
        if duration > 0:
            item['durationBeats'] = round(duration, 5)
        item.update(options)
        self.events.append(item)

    def flight(self, spell):
        # 에디터의 SpellPreset.FlightBeats와 같은 시간 제한이다.
        return min(1.875, max(.52 * self.rate, min(.81 * self.rate, RHYTHMS[spell]['leadBeats'])))

    def phrase(self, beats, move, roles, length, dart, following):
        group = f'{self.key}-g{len(self.notes):03}'
        spell = SPELLS.get(move, "Bolt")
        if move in SPLITS:
            beats = [beats[0] - round(.46 * self.rate * 2) / 2] + beats
            roles = 'J' + roles
        hold = length > 0
        # 일반 탄은 후반으로 갈수록 조금씩 빨라진다. 연속기는 기술마다 발사부터 타격까지 걸리는 박을 정한다.
        speed = (1, .82, .78, .74, .73, .72, .68, .66, .66, .65, .65, .64, .66, .65, .64, .62)[self.rank-1]
        if move in SPLITS:
            speed = .45
        if hold:
            speed = .98 if self.rank <= 5 else .89
        first = True
        for j, (beat, role) in enumerate(zip(beats, roles)):
            mechanic = ('Split' if j == 0 else 'Fragment') if move in SPLITS else \
                ('Armor' if j == 0 else 'Break') if move == 'a' else 'Normal'
            child = mechanic in ('Fragment', 'Break')
            fast = dart and j == len(beats)-1 and not child and not hold
            # 속공 직후의 다음 탄이 손에서 포개지거나 앞 탄을 추월하지 않게 한다.
            if fast and following - beat < 1:
                fast = False
            lead = round((.415 if fast else speed) * self.rate * 8) / 8
            prepare = .23
            if move in SPELLS and move not in SPLITS and not fast:
                lead = self.flight(spell)
            if child:
                lead = beat - beats[0]
            else:
                # 곡의 빈 박에서만 속공을 쓴다. 같은 기술의 비행 시간을 한 묶음 안에서 줄이지 않는다.
                lead = max(.375, min(lead, beat - self.previous - .125))
                if not hold and .34 <= lead / self.rate <= .5 and mechanic == 'Normal' and not move:
                    fast = True
                if mechanic == 'Split':
                    prepare = .54
                elif move in SPELLS or fast:
                    # 첫 발을 쏘기 약 0.46초 전에 대열을 펼친다. 각 탄은 판정 두 박 전에 따로 당긴다.
                    prepare = max(.46, (2.625 - lead) / self.rate)
                else:
                    prepare = max(.12, min(.46 if move or hold else .23, (beat - lead - self.previous) / self.rate - .083))
                self.previous = beat - lead
            flight = "Dart" if fast else "Arc" if role == 'F' or mechanic == 'Split' else "Rush"
            if not fast and not hold and (self.key == 'BellThirteen' or not move or
                                               move in ('sew', 'loom', 'ribbon', 'stitch', 'volley', 'tow')):
                flight = "Linear"
            n = dict(id=f'{self.key}-n{len(self.notes):03}', appearBeat=beat,
                     noteType='Attack' if role == 'J' else 'Defend',
                     flight=flight, leadBeats=lead, windupBeats=0 if child else round(prepare * self.rate * 8) / 8,
                     size=1.82 if mechanic == "Split" else 1.38 if mechanic == "Armor" else
                     1.04 if hold else 1.08 if role == 'F' else (1.32 if beat % 4 == 0 else 1.23))
            if hold:
                n.update(durationBeats=length / 2)
            else:
                n.update(spell=spell)
            if move and not hold:
                n.update(groupId=group)
                rhythm = RHYTHMS.get(spell, {})
                if j == rhythm.get('holdIndex'):
                    assert role == 'F'
                    n.update(durationBeats=rhythm['holdBeats'], size=1.04)
            if mechanic != "Normal":
                n.update(mechanic=mechanic)
            self.notes.append(n)
            if mechanic == 'Split':
                self.cue(beat, 'Sound', preset='Stone' if move == 'shell' else 'CueCut', value=.35, ownerId=n['id'])
            if hold:
                self.lock(n)
            elif n.get('durationBeats'):
                # 양손 구절에서는 화면을 당기지 않는다. 검을 따라오는 이음새까지 미리 보인다.
                self.cue(beat-.25, 'TravelSpeed', .25, value=0, ownerId=n['id'])
                self.cue(beat+n['durationBeats'], 'TravelSpeed', .375, value=1, easing='Out', ownerId=n['id'])
            if first and move in SPELLS:
                self.entrance(move, beat-lead-n['windupBeats'], beats[-1], n['id'])
            first = False

    def lock(self, n):
        start = n['appearBeat']
        end = start + n['durationBeats']
        owner = n['id']
        # 몸이 검까지 다가오면 두 발이 보이도록 조금 당긴다. 물줄기나 팔은 양 끝을 남겨 둔다.
        contact = {
            'FirstSteps': (.063, .022, 2.1), 'MushroomDuel': (.094, .034, 3.0),
            'WarDrums': (.074, .026, 3.7), 'Gatekeeper': (.08, .027, 3.3),
            'MoonGarden': (.05, .018, 2.6), 'StormRelay': (.055, .02, 3.4),
            'MirrorBall': (.105, .041, 2.4), 'StoneChain': (.061, .02, 3.75),
            'WaltzMeadow': (.07, .025, 2.9)
        }
        zoom, pan, shake = contact.get(self.key, (.028, .008, 1.8))
        self.cue(start - n['leadBeats'], 'BossPose', 1.25, value=1.18, easing='Pulse', ownerId=owner)
        self.cue(start - .5, 'CameraZoom', .5, value=zoom, easing='Out', ownerId=owner)
        self.cue(start - .5, 'CameraPan', .5, value=pan, secondary=.014, ownerId=owner)
        self.cue(start - .25, 'TravelSpeed', .25, value=0, ownerId=owner)
        self.cue(start, 'Bloom', .35, value=1.13, ownerId=owner)
        self.cue(end, 'Shake', .3, value=shake, ownerId=owner, condition='Hit')
        self.cue(end, 'Burst', .68, value=13, preset='Player', seed=5, ownerId=owner, condition='Hit')
        for kind, value in [('CameraZoom', 0), ('CameraPan', 0), ('Bloom', 1), ('TravelSpeed', 1)]:
            self.cue(end, kind, .6, value=value, easing='Out', ownerId=owner)

    def entrance(self, move, start, final, owner):
        # 처음 만난 기술에 한해 발사점 쪽을 더 보여 준다. 검 접촉 직전에는 원래 구도로 돌아온다.
        if move in self.seen:
            return
        self.seen.add(move)
        self.cue(start, 'BossPose', 1.05, value=.82, easing='Pulse', ownerId=owner)
        duration = min(2.4, final-start)
        self.cue(start, 'CameraPan', duration, value=-.035, secondary=.017, easing='Pulse', ownerId=owner)
        if move in ('rock', 'briar', 'quake', 'drop'):
            self.cue(start+.8, 'Shake', .28, value=2.4, ownerId=owner)
        if move in ('bolt', 'moon', 'mirror', 'gate', 'eclipse', 'swing'):
            self.cue(start, 'PostProcess', duration, filter='Vignette', value=.31, easing='Pulse', ownerId=owner)
        if move == 'bolt':
            self.cue(start+.8, 'Flash', .21, value=.073, ownerId=owner)

    def direct(self, end):
        # 구간 첫 소절의 악기가 바뀌는 박을 쓴다. 긴 방어 끝과 겹치면 다음 빈 박을 찾는다.
        breaks = [
            (32, 64, 96, 128, 160), (32, 64, 96, 128, 160), (32, 64, 96, 128),
            (32, 63, 95, 128, 160, 191, 224), (32, 64, 96, 128), (32, 64, 96, 112, 144, 176, 208),
            (32, 64, 96, 128, 160, 192, 224), (32, 64, 96, 128),
            (32, 64, 96, 120, 152, 184, 216), (32, 64, 96, 128),
            (36, 52, 84, 100, 132, 164), (24, 48, 80, 112, 144, 176),
            (32, 64, 96, 128), (32, 64, 96, 128, 160), (32, 64, 112, 144, 176, 208), (32, 64, 112, 144, 176, 208, 240, 272, 304, 336)
        ][self.rank - 1]
        holds = [(n['appearBeat'], n['appearBeat']+n['durationBeats']) for n in self.notes if n.get('durationBeats')]
        for t in breaks:
            while any(a <= t <= b for a, b in holds):
                t += 1
            self.cue(t, "Checkpoint", text=f"{int(t // 4 + 1)}마디")
        weather = [('Petal','Meadow'),('Mist','Frost'),('Petal','Ember'),('Mist','Moon'),
                   ('Rain','Storm'),('Mist','Dusk'),('Embers','Foundry'),('Rain','Dusk'),
                   ('Embers','Ember'),('Mist','Dusk'),('Embers','Moon'),('Rain','Dusk'),
                   ('Embers','Moon'),('Mist','Moon'),('Snow','Belfry'),('Embers','Ember')]
        preset, shade = weather[self.rank-1]
        pivot = 176 if self.key == 'BellThirteen' else 112 if self.key == 'MirrorBall' else breaks[len(breaks)//2]
        self.cue(pivot, 'Palette', 8, preset=shade)
        self.cue(pivot, 'Weather', end - pivot, preset=preset, value=.29 if self.rank < 6 else .55)
        self.cue(pivot, 'PostProcess', 6, filter='Glow' if self.rank in (2, 3, 8) else 'Contrast',
                 value=.11, easing='Pulse')
        if self.key == 'BellThirteen':
            self.cue(176, 'BossPose', 3, value=1.8, easing='Pulse')
            self.cue(176, 'Burst', 1.3, value=24, preset='Boss', seed=14)
            self.cue(320, 'Saturation', 4, value=.77)
        if self.key == 'MirrorBall':
            self.cue(112, 'PostProcess', 3, filter='Fringe', value=.068, easing='Pulse')
        # 몰아치는 구절에서 달리기와 풍경만 빨라졌다 돌아온다.
        # 구간은 박 단위다. 버티기에 들어가기 전에는 원래 발걸음으로 돌아와야 한다.
        runs = {
            'SlimeRush': [(136, 144, 1.12)],
            'WaltzMeadow': [(88, 96, 1.14)],
            'MushroomDuel': [(80, 96, 1.12), (208, 224, 1.15)],
            'StoneChain': [(128, 144, 1.16), (192, 216, 1.19)],
            'GearHeart': [(128, 140, 1.18), (227, 232, 1.22)],
            'StormRelay': [(72, 88, 1.20), (128, 152, 1.24)],
            'WarDrums': [(32, 56, 1.17), (152, 176, 1.23)],
            'SilkRoad': [(32, 55, 1.15), (96, 111, 1.21)],
            'BeaconHill': [(52, 84, 1.18), (132, 164, 1.24)],
            'SiegeBridge': [(16, 47, 1.21), (96, 119, 1.25)],
            'Gatekeeper': [(64, 80, 1.18), (132, 144, 1.24)],
            'MoonGarden': [(32, 48, 1.18), (144, 168, 1.26)],
            'MirrorBall': [(96, 112, 1.21), (192, 216, 1.28)],
            'BellThirteen': [(160, 183.5, 1.34), (304, 327.5, 1.27), (336, 344, 1.38)],
        }
        for begin, stop, peak in runs.get(self.key, []):
            assert not any(a - .25 < stop and b + .6 > begin for a, b in holds), (begin, stop, holds)
            self.cue(begin, 'TravelSpeed', stop - begin, value=peak, easing='Pulse')
        # 긴 방어와 겹치면 카메라를 당길 다음 빈 박을 찾는다.
        for begin in (8, pivot + 8, end - 16):
            for step in range(0, 8, 2):
                t = begin + step
                if not any(a - .5 < t + 3 and b + .6 > t for a, b in holds):
                    self.cue(t, 'CameraZoom', 3, value=.045 + (self.rank - 4 if self.rank > 12 else self.rank) * .0019, easing='Pulse')
                    break

    def finish(self, end):
        self.notes.sort(key=lambda n: n['appearBeat'])
        hits = [n for n in self.notes if n.get('mechanic') != 'Split']
        last = previous = -1
        for n in hits:
            beat = n['appearBeat']
            assert beat > previous and (beat > last or (beat < last and n['noteType'] == 'Attack')), (self.key, last, n)
            previous = beat
            last = max(last, beat + n.get('durationBeats', 0))
            if n.get('spell') in RHYTHMS and n['flight'] != 'Dart' and 'mechanic' not in n:
                assert n['leadBeats'] == self.flight(n['spell']), (self.key, n)
            if n["flight"] == "Dart":
                assert .34 <= n["leadBeats"] / self.rate <= .5 and n["windupBeats"] > 0, n
        assert last + 2.8 <= end, (self.key, last, end)
        self.cue(last + .4, "CameraZoom", 1.5, value=.076, easing="Pulse")
        self.cue(last + 1.7, "Burst", 1.15, value=29, preset="Boss", seed=7, condition="Clear")
        self.cue(last + 1.7, "Flash", .4, value=.1, condition="Clear")
        if self.key == "BellThirteen":
            self.cue(last + 1.7, "Sound", preset="BronzeFall", value=.77, secondary=1, condition="Clear")
        else:
            self.cue(last + 1.7, "Sound", preset="Counter", value=.9, secondary=.83, condition="Clear")
        self.cue(last + 1.7, "Sound", preset="Stone", value=.54, secondary=.6, condition="Defeat")
        # 두 박 전에 들리는 소리는 노트를 옮겨도 같이 따라간다.
        called = set()
        for n in hits:
            if n.get("spell") in ("Requiem", "KnightMarch") and n["groupId"] not in called:
                called.add(n["groupId"])
                self.cue(n["appearBeat"] - 2, "Sound", preset="TollHit", value=.32, ownerId=n["id"])
            if n.get("spell") == "RimCall":
                self.cue(n["appearBeat"] - 2, "Sound", preset="WarCall" if n["noteType"] == "Defend" else "RimTap",
                         value=.42, ownerId=n["id"])
        # 긴 방어를 비출 때에는 짧은 시전 카메라가 먼저 원위치로 돌아오게 한다.
        pans = sorted((e for e in self.events if e["kind"] == "CameraPan"), key=lambda e:e["appearBeat"])
        for index, pan in enumerate(pans):
            if pan.get("easing") != "Pulse":
                continue
            start = pan["appearBeat"]
            stop = start + pan["durationBeats"]
            if index:
                prior = pans[index - 1]
                start = max(start, prior["appearBeat"] + prior["durationBeats"])
            if index + 1 < len(pans):
                stop = min(stop, pans[index + 1]["appearBeat"])
            if stop - start < .8:
                self.events.remove(pan)
            else:
                pan.update(appearBeat=round(start, 5), durationBeats=round(stop-start, 5))
        # 다른 연출에 이미 붙인 ID는 유지하고 추격에서만 쓰는 속도 지시를 끝에서 걷어 낸다.
        if self.level['movement'] != 'Pursuit':
            self.events[:] = [e for e in self.events if e['kind'] != 'TravelSpeed']
        for name, beat, text, lead in LESSONS.get(self.key, []):
            note, = [n for n in hits if n['appearBeat'] == beat]
            assert lead <= note['leadBeats'] and not any(
                beat - lead <= n['appearBeat'] + n.get('durationBeats', 0) < beat for n in hits)
            self.events.append(dict(id='learn-' + name, appearBeat=beat-lead, kind='Tutorial',
                                    ownerId=note['id'], preset=note['noteType'], text=text))
        self.events.sort(key=lambda e: e["appearBeat"])
        print(f"{self.key:16} {len(hits):3}타  {len(hits)*self.rate/end:.2f}타/초  기술 {len(self.seen):2}종  "
              f"긴 방어 {sum('durationBeats' in n for n in hits):2}회  속공 {sum(n['flight']=='Dart' for n in hits):2}회")


def encode(level):
    # 원본과 비교하기 쉽도록 노트와 연출은 한 항목에 한 줄을 쓴다.
    rows = []
    for key, value in level.items():
        if isinstance(value, list):
            body = ",\n".join("    " + json.dumps(item, ensure_ascii=False) for item in value)
            encoded = "[\n" + body + "\n  ]"
        else:
            encoded = json.dumps(value, ensure_ascii=False)
        rows.append(f'  "{key}": {encoded}')
    return "{\n" + ",\n".join(rows) + "\n}\n"


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--write-new", action="store_true", help="없는 파일만 작성")
    parser.add_argument("--out", type=Path, help="비교용으로 다른 폴더에 생성")
    args = parser.parse_args()
    for rank, stage in enumerate(STAGES, 1):
        score = Score(rank, stage)
        path = (args.out or TARGET) / (score.key + ".json")
        body = encode(score.level)
        if path.exists():
            if path.read_text(encoding="utf-8-sig") != body:
                print(f"편집된 사본 유지   {path}")
        elif args.write_new or args.out:
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_text(body, encoding="utf-8", newline="\n")
