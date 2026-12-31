"""클립 스튜디오에서 따로 그릴 원본과 작업용 그림을 만든다."""

import argparse
import json
import shutil
from pathlib import Path

from clip_live import PROGRAM, RENDERER
from serve import FONTS, HERE, STATIC

ROOT = HERE.parents[2]


def make_copy(destination):
    destination = destination.resolve()
    if destination.is_relative_to(ROOT / "Assets") or destination.is_relative_to(HERE):
        raise ValueError("Assets와 그림 작업실 도구 폴더 밖에 저장하세요.")
    if destination.exists() and any(destination.iterdir()):
        raise FileExistsError("기존 작업을 보존하려면 빈 폴더를 지정하세요.")
    catalog = (HERE / "data/catalog.js").read_text(encoding="utf-8").strip()
    data = json.loads(catalog.removeprefix("window.BM_ART=").removesuffix(";"))
    for item in data["assets"]:
        path = item["path"]
        source = (ROOT / path).resolve()
        if (Path(path).is_absolute() or not path.startswith("Assets/") or ".." in Path(path).parts
                or not source.is_relative_to(ROOT / "Assets") or source.suffix.lower() != ".png"):
            raise ValueError(path)
        for copy in ("원본", "작업용"):
            target = destination / copy / path
            target.parent.mkdir(exist_ok=True, parents=True)
            shutil.copy2(source, target)
    for name in FONTS:
        path = Path("Assets/Plugins/TextMesh Pro/Fonts") / name
        target = destination / "원본" / path
        target.parent.mkdir(exist_ok=True, parents=True)
        shutil.copy2(ROOT / path, target)
    for name in (*STATIC, "serve.py", "clip_live.py", "실시간 미리보기.cmd"):
        target = destination / name
        target.parent.mkdir(exist_ok=True, parents=True)
        shutil.copy2(HERE / name, target)
    if RENDERER.is_file():
        shutil.copy2(RENDERER, destination / PROGRAM)
    else:
        print("CLIP 미리 보기 도구가 없어 PNG만 연결합니다. README의 빌드 방법을 확인하세요.")
    index = destination / "index.html"
    html = index.read_text(encoding="utf-8").replace('data-original="../../../" data-work="../../../"',
                                                    'data-original="원본/" data-work="작업용/"')
    index.write_text(html, encoding="utf-8")
    css = destination / "workshop.css"
    css.write_text(css.read_text(encoding="utf-8").replace("../../../Assets/", "원본/Assets/"), encoding="utf-8")
    (destination / "시작하기.txt").write_text(
        "실시간 미리보기.cmd를 실행하세요. Python 3.9 이상이 필요합니다. index.html을 직접 열면 PNG만 보입니다.\n\n"
        "CLIP을 그릴 때는 셀 목록.csv가 있는 폴더를 이 폴더 안에 둡니다. 기존 이름으로 저장하면 선화, 그림자, 밑색을 "
        "합친 셀이 보입니다. ‘저장한 셀 보기’로 그 칸을 여세요. 그린 부분을 모두 지우면 작업용 PNG가 다시 보입니다. "
        "원본과 작업용 PNG는 바뀌지 않습니다.\n\n"
        "보스 이름을 누르고 ‘기술별 탄막’을 여세요. 기본 탄, 속공과 기술마다 쓰는 그림을 누르면 그 장면에서 멈춥니다. "
        "화면에서 그림을 눌러 파일 경로를 확인하세요. 클립 스튜디오에서 작업용 폴더 아래의 PNG를 열고 같은 이름으로 내보내세요. "
        "원본 비교를 켜면 이전 그림과 겹쳐 볼 수 있습니다.\n\n"
        "보스 캔버스는 768 × 640px입니다. 탄막은 384, 512, 640px 정사각형이나 1024 × 512px입니다. "
        "‘그림만’에서 격자를 켜면 파란 선이 기존 원화의 범위를 보여 줍니다. 그림을 내보낼 때 여백을 그대로 두세요.\n\n"
        "‘그림만’에서 베기, 방어, 버티기를 눌러 외곽선을 비교합니다. 시트의 투명한 여백이 크면 작업 폴더를 연결하거나 "
        "PNG 바꾸기로 여세요. 버티기를 고른 뒤 검이 닿는 쪽을 바꿔 볼 수 있습니다.\n\n"
        "다른 이름으로 그린 파일은 ‘PNG 바꾸기’로 잠시 확인하세요. 맵 그림을 내보낸 폴더는 작업 폴더 열기로 연결합니다. "
        "이 페이지는 프로젝트 그림이나 실행 파일을 수정하지 않습니다. 게임에 적용할 때는 선택한 맵의 PNG를 교체하거나 "
        "프로젝트에서 같은 경로의 PNG를 바꾼 뒤 빌드하세요. Unity의 .meta는 그대로 둡니다.\n", encoding="utf-8-sig")
    print(index)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("destination", type=Path)
    make_copy(parser.parse_args().destination)
