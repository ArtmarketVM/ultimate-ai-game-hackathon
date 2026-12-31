"""Check the local Unity Web build and optionally serve it on loopback."""
import argparse
import gzip
import http.server
import pathlib
import urllib.parse

ROOT = pathlib.Path(__file__).resolve().parents[1] / "Builds" / "WebGL"
TYPES = {".wasm": "application/wasm", ".js": "application/javascript",
         ".data": "application/octet-stream"}

def check():
    if not (ROOT / "index.html").is_file():
        raise SystemExit("Missing Builds/WebGL/index.html")
    build = ROOT / "Build"
    for part in ("loader.js", "framework.js", "data", "wasm"):
        files = [p for p in build.iterdir() if p.name.endswith(("."+part, "."+part+".gz"))]
        if len(files) != 1 or not files[0].stat().st_size:
            raise SystemExit(f"Expected one nonempty {part} file, found {files}")
        path = files[0]
        reader = gzip.open if path.suffix == ".gz" else open
        with reader(path, "rb") as stream:
            first = stream.read(4)
            if not first or (part == "wasm" and first != b"\0asm"):
                raise SystemExit(f"Invalid {path.name}")
            while stream.read(1024 * 1024):
                pass
        print(path.name, path.stat().st_size, "bytes")

class Handler(http.server.SimpleHTTPRequestHandler):
    def __init__(self, *args, **kwargs):
        super().__init__(*args, directory=str(ROOT), **kwargs)

    def send_head(self):
        path = pathlib.Path(self.translate_path(self.path)).resolve()
        if not path.is_relative_to(ROOT) or (path.is_dir() and path != ROOT):
            return self.send_error(404)
        return super().send_head()

    def guess_type(self, path):
        suffix = pathlib.Path(path.removesuffix(".gz")).suffix
        return TYPES.get(suffix, super().guess_type(path))

    def end_headers(self):
        if urllib.parse.urlsplit(self.path).path.endswith(".gz") and self.command in ("GET", "HEAD"):
            self.send_header("Content-Encoding", "gzip")
        self.send_header("Cache-Control", "no-store")
        super().end_headers()

if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--serve", action="store_true")
    args = parser.parse_args()
    check()
    if args.serve:
        with http.server.ThreadingHTTPServer(("127.0.0.1", 8787), Handler) as server:
            print("http://127.0.0.1:8787/", flush=True)
            try:
                server.serve_forever()
            except KeyboardInterrupt:
                pass
