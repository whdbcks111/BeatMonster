"""이 PC에서 저장한 작화 셀과 작업용 PNG를 그림 작업실에 보여 준다."""

import argparse
import json
import mimetypes
import shutil
import webbrowser
from http import HTTPStatus
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from urllib.parse import parse_qs, unquote, urlsplit

from clip_live import ClipPreview


HERE = Path(__file__).resolve().parent
STATIC = ("index.html", "workshop.css", "pictures.js", "stage.js", "workshop.js", "data/catalog.js", "data/layouts.js")
FONTS = ("Paperlogy-5Medium.ttf", "Paperlogy-8ExtraBold.ttf")


def files():
    # 디렉터리를 통째로 공개하지 않고 목록에 있는 PNG, 글꼴, 페이지 파일만 제공한다.
    routes = {"/" + key: HERE / key for key in STATIC}
    routes["/"] = routes["/index.html"]
    data = routes["/data/catalog.js"].read_text(encoding="utf-8").strip()
    catalog = json.loads(data.removeprefix("window.BM_ART=").removesuffix(";"))
    bundled = (HERE / "원본").is_dir()
    folders = [("원본/", HERE / "원본"), ("작업용/", HERE / "작업용")] if bundled else [("", HERE.parents[2])]
    watched = {}
    for prefix, folder in folders:
        for image in catalog["assets"]:
            name = image["path"]
            if not name.startswith("Assets/") or not name.endswith(".png") or ".." in name.split("/"):
                raise ValueError(name)
            path = folder / name
            routes["/" + prefix + name] = path
            if prefix != "원본/":
                watched[name] = path
    for filename in FONTS:
        name = "Assets/Plugins/TextMesh Pro/Fonts/" + filename
        routes[("/원본/" if bundled else "/") + name] = (HERE / "원본" if bundled else HERE.parents[2]) / name
    root = HERE if bundled else HERE.parents[2]
    return routes, watched, root


def current(path, overlay):
    """직접 내보낸 PNG가 더 새로우면 해당 셀은 PNG로 보여 준다."""
    stamp = 0
    version = "missing"
    try:
        stat = path.stat()
        stamp = stat.st_mtime_ns
        version = f"{stamp}-{stat.st_size}"
    except OSError:
        pass
    if overlay and overlay[0] >= stamp:
        return overlay[1], overlay
    return version, None


def configure(server, folders=None):
    server.routes, server.watched, server.root = files()
    server.hosts = {f"127.0.0.1:{server.server_port}", f"localhost:{server.server_port}"}
    bundled = (HERE / "원본").is_dir()
    home = HERE if bundled else server.root / "Build/BeatMonster-v21/그림 작업실"
    server.preview = ClipPreview(home, server.watched, folders)
    work = "/작업용/" if bundled else "/"
    server.work = {work + name: name for name in server.watched}
    server.extra = {}
    if server.preview.examples:
        # 맨 뒤에 추가해 기존 전투와 변형 그림의 배열 인덱스를 유지한다.
        extra = json.dumps(list(server.preview.examples.values()), ensure_ascii=False)
        script = server.routes["/data/catalog.js"].read_bytes() + ("\nwindow.BM_EXAMPLES=" + extra + ";").encode()
        server.extra["/data/catalog.js"] = ("text/javascript", script)
        for name, png in server.preview.originals.items():
            server.extra[work + name] = ("image/png", png)
            server.extra[("/원본/" if bundled else "/") + name] = ("image/png", png)
            server.work[work + name] = name


def versions(server):
    images, info = server.preview.snapshot
    data = {}
    active = {}
    for name, path in server.watched.items():
        data[name], overlay = current(path, images.get(name))
        if overlay:
            active[name] = overlay[3]
    for name in server.preview.originals:
        data[name] = images[name][1] if name in images else "guide"
        if name in images:
            active[name] = images[name][3]
    latest = max(active, key=lambda name: images[name][0], default=None)
    data["__clips"] = dict(info, active=active, latest=latest)
    return data


class Handler(BaseHTTPRequestHandler):
    def log_message(self, *args):
        pass

    def headers_for(self, mime, size):
        self.send_response(HTTPStatus.OK)
        self.send_header("Content-Type", mime)
        self.send_header("Content-Length", str(size))
        self.send_header("Cache-Control", "no-store")
        self.send_header("X-Content-Type-Options", "nosniff")
        self.send_header("Cross-Origin-Resource-Policy", "same-origin")
        self.send_header("Content-Security-Policy", "default-src 'self'; img-src 'self' blob: data:; style-src 'self' 'unsafe-inline'; frame-ancestors 'none'; base-uri 'none'")
        self.end_headers()

    def send_bytes(self, mime, data):
        self.headers_for(mime, len(data))
        self.wfile.write(data)

    def do_GET(self):
        try:
            self.serve_asset()
        except ConnectionError:
            # 창을 닫거나 새로 고치면 브라우저가 이전 그림 요청을 취소한다.
            pass

    def serve_asset(self):
        if self.headers.get("Host") not in self.server.hosts:
            return self.send_error(HTTPStatus.FORBIDDEN)
        url = urlsplit(self.path)
        uri = unquote(url.path)
        if uri == "/versions":
            payload = json.dumps(versions(self.server), ensure_ascii=False).encode("utf-8")
            return self.send_bytes("application/json", payload)
        if uri == "/favicon.ico":
            self.send_response(HTTPStatus.NO_CONTENT)
            self.end_headers()
            return
        name = self.server.work.get(uri)
        if name and "original" not in parse_qs(url.query):
            overlay = self.server.preview.snapshot[0].get(name)
            if overlay and name in self.server.watched:
                _, overlay = current(self.server.watched[name], overlay)
            if overlay:
                return self.send_bytes("image/png", overlay[2])
        if uri in self.server.extra:
            return self.send_bytes(*self.server.extra[uri])
        src = self.server.routes.get(uri)
        if not src or not src.resolve().is_relative_to(self.server.root):
            return self.send_error(HTTPStatus.NOT_FOUND)
        try:
            with src.open("rb") as stream:
                mime = {".js":"text/javascript", ".css":"text/css", ".ttf":"font/ttf"}.get(src.suffix)
                self.headers_for(mime or mimetypes.guess_type(src.name)[0] or "application/octet-stream", src.stat().st_size)
                shutil.copyfileobj(stream, self.wfile)
        except (FileNotFoundError, PermissionError):
            self.send_error(HTTPStatus.NOT_FOUND)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--port", type=int, default=0, help="생략하면 빈 포트를 사용합니다.")
    parser.add_argument("--open", action="store_true", help="브라우저로 열기")
    parser.add_argument("--clips", type=Path, action="append", help="셀 목록.csv가 있는 작화 폴더를 지정합니다.")
    args = parser.parse_args()
    with ThreadingHTTPServer(("127.0.0.1", args.port), Handler) as server:
        configure(server, args.clips)
        url = f"http://127.0.0.1:{server.server_port}/"
        print(url, flush=True)
        server.preview.start()
        try:
            if server.preview.jobs:
                print(f"작화 파일 {len(server.preview.jobs)}개의 저장을 감지합니다.")
            print("작업을 마치면 이 창을 닫으세요.")
            if args.open:
                webbrowser.open(url)
            server.serve_forever()
        except KeyboardInterrupt:
            pass
        finally:
            server.preview.close()


if __name__ == "__main__":
    main()
