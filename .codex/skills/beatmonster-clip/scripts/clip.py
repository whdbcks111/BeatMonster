"""CLIP STUDIO PAINT의 단일 작화 타임라인을 새 파일에 만들거나 읽는다."""
import argparse
import json
import os
from pathlib import Path
import shutil
import struct
import subprocess
import sys
import tempfile

HOME = Path(__file__).resolve().parent
CACHE = Path(os.environ.get("CLIP_SKILL_CACHE", Path.home() / ".codex/cache/clip-studio-files"))
sys.path.insert(0, str(CACHE / "lib"))


def compiler():
    cargo = shutil.which("cargo") or Path.home() / ".cargo/bin" / ("cargo.exe" if os.name == "nt" else "cargo")
    target = CACHE / "target"
    subprocess.run([cargo, "build", "--locked", "--release", "--manifest-path", HOME / "Cargo.toml",
                    "--target-dir", target, "-j", "4"], check=True)
    return target / "release" / ("clip-cels.exe" if os.name == "nt" else "clip-cels")


def need(condition, message):
    if not condition:
        raise ValueError(message)


def check_references(path):
    import clipparse
    # Windows용 clipparse 0.2.0은 한글 경로에서 읽기에 실패한다. 검사 전용 복사본만 쓴다.
    if os.name == "nt" and not str(path).isascii():
        with tempfile.TemporaryDirectory(prefix="clipcheck-") as temp:
            local = Path(temp) / "source.clip"
            shutil.copyfile(path, local)
            before = Path.cwd()
            try:
                os.chdir(temp)
                errors = clipparse.validate(local.name)
            finally:
                os.chdir(before)
    else:
        errors = clipparse.validate(str(path))
    need(not errors, f"{path.name} 참조 검사 실패 {str(errors)[:500]}")


def inspect_clip(path, verify=False, layers=False, expected=None):
    import csp_format as csp
    path = Path(path).resolve(strict=True)
    if verify:
        check_references(path)
    with csp.read_clip(path) as f:
        db = f.database
        names = {layer.main_id: layer.name for layer in f.iter_layers()}
        canvas = f.canvas
        result = dict(file=path.name, width=canvas.width_px, height=canvas.height_px,
                      layer_count=len(names), timelines=[])
        if layers:
            result["layers"] = [{"id": p.main_id, "name": p.name, "kind": p.kind,
                                 "opacity": p.opacity, "visible": p.visible} for p in f.iter_layers()]
        if verify:
            need(db.execute("pragma quick_check").fetchone()[0] == "ok", "데이터베이스 검사 실패")
        animation = csp.read_animation(f) if f.has_table("TimeLine") else None
        for i, tl in enumerate(animation.timelines if animation else []):
            step = db.execute("SELECT GuidelineFrameRate FROM TimeLine WHERE MainId=?", (tl.main_id,)).fetchone()[0]
            item = dict(name=tl.name, fps=tl.frame_rate, start=tl.start_frame, end=tl.end_frame,
                        guideline=step, tracks=[dict(layer=names.get(t.layer_id), kind=t.kind) for t in tl.tracks])
            result["timelines"].append(item)
            if verify:
                need(step and step > 0 and tl.frame_rate > 0 and tl.end_frame > tl.start_frame,
                     f"{path.name} 타임라인의 속도, 눈금, 범위를 확인하세요.")
            if 0 < tl.end_frame - tl.start_frame <= 240:
                item["exposures"] = [{names.get(k,str(k)):names.get(v)
                                     for k,v in animation.frame_state(f,i,j).cels.items()}
                                     for j in range(int(tl.start_frame),int(tl.end_frame))]
            if expected:
                need(tl.name == expected["title"] and tl.frame_rate == expected["fps"]
                     and tl.start_frame == 0 and tl.end_frame == expected["frames"]
                     and tl.current_frame == 0 and len(tl.tracks) == 2, path.name+" 재생 범위가 다릅니다.")
                need([names.get(t.layer_id) for t in tl.tracks] == ["밑그림", "덧그리기"],
                     path.name+" 트랙 순서가 다릅니다.")
                for j, frame in enumerate(item["exposures"]):
                    idx = next(key for at,key in reversed(expected["keys"]) if at <= j)
                    label = expected["cels"][idx][0]
                    need(frame == {"밑그림":label, "덧그리기":label}, f"{path.name} {j+1}번째 프레임이 다릅니다.")
                for track in tl.tracks:
                    need(track.kind == 2000, "애니메이션 폴더가 아닙니다.")
                    row = db.execute("SELECT * FROM Track WHERE MainId=?", (track.main_id,)).fetchone()
                    for col,version in (("TrackActionMixer","0100"),("TrackActionMixer2","0110")):
                        data = csp.animation.unpack_chunk(f.container.external(row[col].decode()))
                        need(len(data) == row[col+"Size"] and csp.animation.parse_document(data)[0] == version,
                             path.name+" 재생 데이터가 일치하지 않습니다.")
                guide, draw = (f.layer_row(t.layer_id) for t in tl.tracks)
                current = db.execute("SELECT CanvasCurrentLayer FROM Canvas").fetchone()[0]
                cells = next(p for p in f.iter_layers() if p.main_id == draw["MainId"]).children
                need([p.name for p in cells] == [entry[0] for entry in expected["cels"]],
                     path.name+" 작화 셀의 순서가 다릅니다.")
                for cell in cells:
                    need(cell.kind == "folder" and [p.name for p in cell.children] == ["밑색","그림자","선화"]
                         and all(p.kind=="raster" and p.visible and not p.locked and p.opacity==1.0
                                 for p in cell.children), f"{path.name} {cell.name}의 작화 레이어가 다릅니다.")
                need(guide["DraftLayer"] == 1 and 0 < guide["LayerOpacity"] < 256
                     and draw["LayerOpacity"] == 256 and current == cells[0].children[-1].main_id
                     and f.layer_row(current)["LayerSelect"] == 1,
                     path.name+" 첫 셀 선택 또는 밑그림 속성이 다릅니다.")
        if expected:
            need(len(result["timelines"]) == 1 and bool(f.preview_png()),path.name+" 타임라인 또는 미리 보기 누락")
            need([result["width"],result["height"]] == expected["size"], path.name+" 캔버스 크기가 다릅니다.")
        return result


def pngs(paths, title, fps):
    cels = []
    size = None
    for path in paths:
        with path.open("rb") as stream:
            header = stream.read(24)
        need(header[:8] == b"\x89PNG\r\n\x1a\n", "PNG가 아닙니다. "+path.name)
        dim = struct.unpack(">II",header[16:24])
        need(not size or size == dim, "같은 크기의 PNG가 필요합니다. "+path.name)
        size = dim
        cels.append(dict(name=path.stem,file=str(path.resolve())))
    return dict(width=size[0],height=size[1],title=title,fps=fps,frames=len(cels),cels=cels,
                keys=[[i,i] for i in range(len(cels))])


def paint_group(cell):
    """원화에서 복사한 그림자 이름과 파츠마다 세 레이어가 있는 셀을 읽는다."""
    def paint_layers(node):
        layers = node.children
        return (node.kind == "folder" and len(layers) == 3
                and all(layer.kind == "raster" for layer in layers)
                and layers[0].name == "밑색" and layers[2].name == "선화"
                and (layers[1].name == "그림자" or layers[1].name.startswith("그림자 복사")))

    return paint_layers(cell) or (cell.kind == "folder" and bool(cell.children)
                                  and all(paint_layers(part) for part in cell.children))


def extract_cells(src, folder, out):
    """작화 폴더는 세 레이어를 합성하고 기존 단일 셀은 원본 픽셀을 그대로 내보낸다."""
    import csp_format as csp
    need(not out.exists(), "PNG를 담을 새 폴더를 지정하세요.")
    with csp.read_clip(src) as f:
        animation = csp.read_animation(f)
        need(animation is not None and len(animation.timelines)==1, "단일 타임라인을 지정하세요.")
        tl = animation.timelines[0]
        tracks = {t.layer_id for t in tl.tracks if t.kind == 2000}
        groups = [p for p in f.iter_layers() if p.main_id in tracks and p.name == folder]
        need(len(groups)==1, "애니메이션 폴더의 이름을 확인하세요.")
        group = groups[0]
        layered = any(p.kind=="folder" for p in group.children)
        seen = set()
        for p in group.children:
            if layered:
                need(paint_group(p),
                     f"{p.name}의 레이어 구성이 달라졌습니다. 앱에서 합성 결과를 확인하세요.")
            else:
                need(p.kind=="raster" and not p.mask_mipmap and p.blend==0 and not p.clipping and p.opacity==1.0,
                     f"{p.name}은 단일 표준 래스터 셀이 아닙니다. 앱에서 합성 결과를 확인하세요.")
            name = p.name
            need(0 < len(name) <= 120 and all(c.isalnum() or c in ' _()-' for c in name)
                 and name == name.strip() and not getattr(os.path, "isreserved", lambda _: False)(name+".png")
                 and name.casefold() not in seen, "파일명으로 쓰기 어려운 셀이 있습니다. "+name)
            seen.add(name.casefold())
        written = 0
        with tempfile.TemporaryDirectory(prefix="cel-png-") as temp:
            if layered:
                subprocess.run([compiler(),"--folders",src,str(group.main_id),temp],check=True)
            box = (0,0,f.canvas.width_px,f.canvas.height_px)
            for p in group.children:
                if layered:
                    png = Path(temp)/f"{p.main_id}.png"
                    if not png.exists():
                        continue
                    data = png.read_bytes()
                else:
                    image = f.layer_pixels_in_box(p,box)
                    if not any(image.rgba[3::4]):
                        continue
                    data = image.to_png()
                if not written:
                    out.mkdir(parents=True,exist_ok=False)
                with (out/(p.name+".png")).open("xb") as fp:
                    fp.write(data)
                written += 1
        print(f"{written}장 저장, 빈 셀 {len(group.children)-written}장 제외")
        if written:
            print(out)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    sub = parser.add_subparsers(dest="command", required=True)
    read = sub.add_parser("inspect",help="캔버스, 트랙, 프레임 확인")
    read.add_argument("file", type=Path)
    read.add_argument("--layers",action="store_true")
    read.add_argument("--check",action="store_true")
    export = sub.add_parser("extract",help="작화 셀마다 PNG 한 장 저장")
    export.add_argument("file",type=Path)
    export.add_argument("--track",default="덧그리기")
    export.add_argument("--out",required=True,type=Path)
    for cmd in ("pngs","make","retime"):
        p = sub.add_parser(cmd)
        if cmd == "pngs":
            p.add_argument("png",nargs="+",type=Path)
            p.add_argument("--title",default="작화")
        else:
            p.add_argument("file",type=Path)
        if cmd != "make":
            p.add_argument("--fps",required=True,type=float)
        p.add_argument("--out",required=True,type=Path)
    args = parser.parse_args()
    if args.command == "inspect":
        print(json.dumps(inspect_clip(args.file,args.check,args.layers),ensure_ascii=False,indent=2))
        return
    if args.command == "extract":
        extract_cells(args.file,args.track,args.out)
        return
    need(args.out.suffix == ".clip" and not args.out.exists(), "다른 이름의 새 .clip 파일을 지정하세요.")
    args.out.parent.mkdir(exist_ok=True,parents=True)
    binary = compiler()
    with tempfile.TemporaryDirectory(prefix="cels-") as temp:
        if args.command == "pngs":
            spec = Path(temp)/"scene.json"
            spec.write_text(json.dumps(pngs(args.png,args.title,args.fps)),encoding="utf-8")
            subprocess.run([binary,spec,args.out],check=True)
        elif args.command == "make":
            subprocess.run([binary,args.file,args.out],check=True)
        else:
            need(args.file.suffix.lower()==".clip", "원본 .clip 경로를 지정하세요.")
            subprocess.run([binary,args.file,args.out,str(args.fps)],check=True)
    print(args.out)


if __name__ == "__main__":
    try:
        main()
    except (ValueError,OSError,subprocess.CalledProcessError,ImportError) as exc:
        sys.exit(str(exc))
