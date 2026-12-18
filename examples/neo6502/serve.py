# serve.py - file server for the Neo6502 (wifi.fs: server:, files, fetch).
# Run:  python3 serve.py [port]   (default 8000) in a folder with a files/
# subfolder holding what the Neo6502 may fetch; "/" lists the files.
# It answers "Range: bytes=a-b" with that part of the file, which is how
# fetch gets a file that is larger than the free memory, piece by piece.
import http.server, io, os, re, socketserver, sys
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "files")
class Handler(http.server.SimpleHTTPRequestHandler):
    def __init__(self, *a, **k): super().__init__(*a, directory=ROOT, **k)
    def list_directory(self, path):
        names = sorted(n for n in os.listdir(path) if os.path.isfile(os.path.join(path, n)))
        body = "".join(f"{n:<28}{os.path.getsize(os.path.join(path, n)):>7}\r\n" for n in names).encode()
        self.send_response(200); self.send_header("Content-Type", "text/plain")
        self.send_header("Content-Length", str(len(body))); self.end_headers()
        return io.BytesIO(body)
    def send_head(self):
        m = re.fullmatch(r"bytes=(\d+)-(\d*)", self.headers.get("Range", "").strip())
        path = self.translate_path(self.path)
        if not m or not os.path.isfile(path): return super().send_head()
        data = open(path, "rb").read()
        a = int(m.group(1)); b = min(int(m.group(2)) if m.group(2) else len(data) - 1, len(data) - 1)
        if a > b:
            self.send_response(416); self.send_header("Content-Range", f"bytes */{len(data)}")
            self.send_header("Content-Length", "0"); self.end_headers(); return None
        self.send_response(206); self.send_header("Content-Type", "application/octet-stream")
        self.send_header("Content-Range", f"bytes {a}-{b}/{len(data)}")
        self.send_header("Content-Length", str(b - a + 1)); self.end_headers()
        return io.BytesIO(data[a:b + 1])
    def log_message(self, fmt, *args):
        sys.stderr.write("%s %s\n" % (self.log_date_time_string(), fmt % args))
socketserver.ThreadingTCPServer.allow_reuse_address = True
with socketserver.ThreadingTCPServer(("0.0.0.0", int(sys.argv[1]) if len(sys.argv) > 1 else 8000), Handler) as s:
    s.serve_forever()
