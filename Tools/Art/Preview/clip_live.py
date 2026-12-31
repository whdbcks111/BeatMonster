"""셀 목록에 있는 CLIP만 읽고 저장이 끝난 작화 셀을 메모리에 보관한다."""

import csv
import hashlib
import json
import os
import subprocess
import threading
import time
from dataclasses import dataclass, field
from pathlib import Path


PROGRAM = "clip-preview.exe" if os.name == "nt" else "clip-preview"
CACHE = Path(os.environ.get("CLIP_SKILL_CACHE", Path.home() / ".codex/cache/clip-studio-files"))
RENDERER = CACHE / "target/release" / PROGRAM
EXAMPLE = "Assets/StreamingAssets/StageExamples/Hare.bmstage#images/"


@dataclass
class Source:
    path: Path
    label: str
    size: tuple
    cells: dict = field(default_factory=dict)
    known: dict = field(default_factory=dict)
    images: dict = field(default_factory=dict)
    saved: tuple = ()
    pending: tuple = ()
    due: float = 0
    failures: int = 0


def sources(folder, paths):
    """같은 셀의 반복 노출은 합친다. CSV 경로를 파일 쓰기나 HTTP 경로로 쓰지 않는다."""
    folder = folder.resolve()
    result = {}
    examples = {}
    with (folder / "셀 목록.csv").open(encoding="utf-8-sig", newline="") as stream:
        for row in csv.DictReader(stream):
            filename, cell, target = row["작화 파일"], row["셀"], row["원본 파일"]
            size = int(row["너비"]), int(row["높이"])
            if filename not in result:
                path = (folder / filename).resolve()
                if not path.is_relative_to(folder) or path.suffix.lower() != ".clip":
                    raise ValueError("작화 폴더 안의 CLIP만 열 수 있습니다.")
                result[filename] = Source(path, folder.name + "/" + path.relative_to(folder).as_posix(), size)
            src = result[filename]
            if target.startswith(EXAMPLE) and filename.startswith("예제 맵/"):
                if not cell.isalnum():
                    raise ValueError("예제 셀 이름을 확인하세요.")
                target = "Assets/CLIP/Hare/" + cell + ".png"
                hide = cell.startswith("Hide")
                examples[target] = dict(path=target, name="꽃잎 토끼 " + ("나뭇잎으로 숨기 " if hide else "") + cell,
                                        group="예제 맵", w=size[0], h=size[1], seq="Hare/Hide" if hide else "Hare/Base",
                                        grid=[1, 1, 1, int(row["초당 프레임"])])
            elif target not in paths:
                raise ValueError(f"{filename}의 원본 PNG가 그림 목록에 없습니다.")
            if not cell or src.size != size or src.cells.setdefault(cell, target) != target:
                raise ValueError(f"{filename}의 셀 이름이나 크기를 확인하세요.")
            src.known[cell] = ""
    return list(result.values()), examples


def render(binary, src, guides=False):
    request = dict(size=src.size, known=src.known, guides=guides)
    reply = subprocess.run([binary, src.path], input=json.dumps(request).encode(),
                           capture_output=True, timeout=20,
                           creationflags=getattr(subprocess, "CREATE_NO_WINDOW", 0))
    if reply.returncode:
        raise ValueError(reply.stderr.decode("utf-8", "replace").strip()[:250] or "CLIP을 열 수 없습니다.")
    header, _, payload = reply.stdout.partition(b"\n")
    changes = {}
    start = 0
    for cell, key, length in json.loads(header):
        png = payload[start:start + length]
        if (cell not in src.cells or length < 0 or len(png) != length
                or png and not png.startswith(b"\x89PNG\r\n\x1a\n")):
            raise ValueError("셀의 그림을 끝까지 읽을 수 없습니다.")
        changes[cell] = key, png
        start += length
    if start != len(payload):
        raise ValueError("셀 목록과 그림 수가 다릅니다.")
    return changes


def stamp(path):
    try:
        info = path.stat()
        return info.st_mtime_ns, info.st_size, info.st_ino
    except FileNotFoundError:
        return (0, 0, 0)


class ClipPreview:
    def __init__(self, home, paths, folders=None, binary=None):
        self.binary = binary or (home / PROGRAM if (home / PROGRAM).is_file() else RENDERER)
        self.jobs = []
        self.originals = {}
        self.examples = {}
        self.errors = {}
        self.snapshot = ({}, {})
        self.stop = threading.Event()
        self.worker = threading.Thread(target=self.watch, daemon=True)
        if folders is None:
            folders = sorted(p.parent for p in home.glob("*/셀 목록.csv"))
        for folder in folders:
            if not self.binary.is_file():
                self.warn(folder, "CLIP 미리 보기 도구를 찾지 못했습니다.")
                break
            try:
                jobs, extras = sources(folder, paths)
            except (OSError, KeyError, ValueError, csv.Error) as exc:
                self.warn(folder, str(exc))
                continue
            for src in jobs:
                self.jobs.append(src)
                # 예제 원화는 일반 그림 목록에 없다. 밑그림은 처음 한 번만 읽는다.
                if any(p in extras and p not in self.originals for p in src.cells.values()):
                    try:
                        for cell, (_, png) in render(self.binary, src, guides=True).items():
                            target = src.cells[cell]
                            self.originals[target] = png
                            self.examples[target] = extras[target]
                    except (OSError, ValueError, subprocess.SubprocessError) as exc:
                        self.warn(src.path, str(exc))
        # 시작하기 전에 그려 둔 최근 파일부터 보여 준다.
        def recent(src):
            try:
                return stamp(src.path)[0]
            except OSError:
                return 0
        self.jobs.sort(key=recent, reverse=True)
        self.publish()

    def warn(self, path, detail):
        if self.errors.get(path) != detail:
            print(f"{path.name}  {detail}", flush=True)
        self.errors[path] = detail

    def publish(self):
        # 여러 작화본이 같은 PNG를 가리켜도 마지막으로 달라진 셀만 우선한다.
        images = {}
        for src in self.jobs:
            for target, value in src.images.items():
                if target not in images or images[target][0] < value[0]:
                    images[target] = value
        info = dict(count=len(self.jobs), error=next((p.name for p in self.errors), ""))
        self.snapshot = images, info

    def update(self, src, current):
        changes = render(self.binary, src) if current[0] else {}
        if self.stop.is_set() or stamp(src.path) != current:
            return
        if not current[0]:
            src.images.clear()
            src.known = dict.fromkeys(src.cells, "")
        for cell, (key, png) in changes.items():
            target = src.cells[cell]
            src.known[cell] = key
            if not png:
                src.images.pop(target, None)
            elif target not in src.images or src.images[target][2] != png:
                version = "clip-" + hashlib.sha256(png).hexdigest()[:20]
                src.images[target] = current[0], version, png, src.label
        src.saved = current
        src.pending = ()
        src.failures = 0
        self.errors.pop(src.path, None)
        self.publish()

    def poll(self, src):
        try:
            current = stamp(src.path)
            now = time.monotonic()
            if current == src.saved:
                src.pending = ()
                if src.failures:
                    src.failures = 0
                    self.errors.pop(src.path, None)
                    self.publish()
                return
            if current != src.pending:
                # 덮어쓰는 중에는 이전 그림을 유지한다. 임시 파일로 교체할 때 잠깐 사라질 수도 있다.
                src.pending = current
                src.failures = 0
                src.due = now + (0.14 if current[0] else 2.0)
                if src.saved:
                    return
            if not src.saved and not current[0]:
                src.saved = current
                return
            if (not src.saved and not src.failures) or now >= src.due:
                self.update(src, current)
        except (OSError, ValueError, subprocess.SubprocessError) as exc:
            src.failures += 1
            src.due = time.monotonic() + min(15, src.failures * 0.7)
            if src.failures >= 2:
                self.warn(src.path, str(exc))
                self.publish()

    def watch(self):
        while not self.stop.is_set():
            for src in self.jobs:
                if self.stop.is_set():
                    return
                self.poll(src)
            self.stop.wait(0.18)

    def start(self):
        if self.jobs:
            self.worker.start()

    def close(self):
        self.stop.set()
        if self.worker.is_alive():
            self.worker.join(timeout=2)
