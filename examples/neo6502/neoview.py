#!/usr/bin/env python3
"""neoview.py - the Neo6502's screen in a browser on the LAN: the HDMI capture
dongle's picture as an MJPEG stream.

  python3 neoview.py [--bind ADDR:PORT] [--video /dev/video0] [--fps 20] [--neo ADDRESS]

  /            the page with the live picture
  /stream      the picture (multipart JPEG, 1920x1080 as the dongle gives it)
  /frame.jpg   one fresh frame;  /frame.png  the same as PNG (needs Pillow)
  /state       JSON: running, viewers, frames

The capture device is opened only while a page is open or a frame is asked
for, and released 5 s after the last one: other tools can use the dongle at
other times, and tools that want a screenshot while a page is open ask here
instead of opening the device.

With --neo (the Neo6502's address) what is typed on the page goes to the
Forth console of remote.fs, as neowifi.py sends it (UDP port 9000): text,
Enter, Esc, the cursor keys, Ctrl+letter, pasted text.  "Game pad" on the
page turns the arrows and Z X C V Enter Shift into a held game controller.
  POST /key   the bytes to type (needs the header X-Neoview: 1)
  POST /pad   two bytes, the controller's bits
remote.fs has no password, and neither has this: for your own network only.
"""
import argparse, io, json, socket, subprocess, sys, threading, time
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

PAGE = rb"""<!doctype html><html><head><meta charset="utf-8"><title>Neo6502</title>
<style>html,body{margin:0;height:100%;background:#111;color:#9a9;font:14px sans-serif}
#s{display:block;margin:0 auto;height:calc(100vh - 28px);aspect-ratio:4/3;image-rendering:auto;background:#000}
#b{height:28px;line-height:28px;padding:0 10px;white-space:nowrap;overflow:hidden}a{color:#9c9}
label{margin-left:14px}#k{margin-left:14px}.on{color:#6f6}.off{color:#c66}</style></head><body>
<div id="b">Neo6502 &nbsp; <a href="/frame.png" download="neo6502.png">screenshot</a>
<span id="k"></span><label id="gl"><input type="checkbox" id="g"> game pad (arrows, Z X C V, Enter start, Shift select)</label>
<span id="t"></span></div><img id="s" src="/stream" alt="no picture">
<script>
const KEYS=@KEYS@, NAMED={Enter:13,Escape:27,Backspace:8,Tab:9,ArrowLeft:1,ArrowRight:4,ArrowUp:23,ArrowDown:19,
 Home:20,End:7,Delete:26,PageUp:18,PageDown:6};
const PAD={ArrowLeft:1,ArrowRight:2,ArrowUp:4,ArrowDown:8,z:16,x:32,c:64,v:128,Shift:0x1000,Enter:0x2000};
const k=document.getElementById('k'), g=document.getElementById('g'), img=document.getElementById('s');
let q=[], busy=false, bits=0, failed=false;
function show(){k.className=!KEYS||failed?'off':'on';
 k.textContent=!KEYS?'view only (start with --neo ADDRESS to type)':failed?'keys: not sent':
  document.hasFocus()?'keys: on, type here':'keys: click the picture to type'}
async function post(path,bytes){try{let r=await fetch(path,{method:'POST',headers:{'X-Neoview':'1',
 'Content-Type':'application/octet-stream'},body:new Uint8Array(bytes)});failed=!r.ok}catch(e){failed=true}show()}
async function pump(){if(busy)return;busy=true;while(q.length){let b=q;q=[];await post('/key',b)}busy=false}
function type(b){q.push(...b);pump()}
function pad(e,down){let key=e.key.length==1?e.key.toLowerCase():e.key,m=PAD[key];if(!m)return false;
 let n=down?bits|m:bits&~m;if(n!=bits){bits=n;post('/pad',[bits&255,bits>>8])}return true}
if(KEYS){
addEventListener('keydown',e=>{if(e.target==g&&e.key==' ')return;
 if(e.metaKey||e.altKey&&!e.ctrlKey)return;
 if(g.checked&&pad(e,true)){e.preventDefault();return}
 let c=NAMED[e.key];
 if(c===undefined&&e.key.length==1){let u=e.key.charCodeAt(0);
  if(e.ctrlKey&&!e.altKey){let l=e.key.toLowerCase();if(l=='v'||l=='r'&&e.shiftKey)return;
   u=l>='a'&&l<='z'?l.charCodeAt(0)-96:-1}
  if(u>0&&u<256)c=u}
 if(c===undefined)return;e.preventDefault();type([c])});
addEventListener('keyup',e=>{if(g.checked&&pad(e,false))e.preventDefault()});
addEventListener('paste',e=>{let t=(e.clipboardData||window.clipboardData).getData('text');e.preventDefault();
 let b=[];for(let ch of t.replace(/\r\n?|\n/g,'\r')){let u=ch.charCodeAt(0);if(u==13||u==9||u>=32&&u<256)b.push(u)}type(b)});
addEventListener('blur',()=>{if(bits){bits=0;post('/pad',[0,0])}show()});addEventListener('focus',show);
g.addEventListener('change',()=>{g.blur();if(bits){bits=0;post('/pad',[0,0])}});
}else document.getElementById('gl').style.display='none';
show();
img.addEventListener('error',()=>setTimeout(()=>{img.src='/stream?'+Date.now()},2000));
setInterval(async()=>{try{let r=await (await fetch('/state')).json();
document.getElementById('t').textContent=r.running?'':'  (no picture: '+(r.err||'starting')+')'}catch(e){}},2000)</script>
</body></html>"""

class Capture:
    def __init__(self, dev, fps):
        self.dev, self.fps = dev, fps
        self.cv = threading.Condition()
        self.frame, self.seq, self.start_seq = None, 0, 0
        self.proc, self.viewers, self.last_use, self.err = None, 0, 0.0, ""
        threading.Thread(target=self.manage, daemon=True).start()

    def wanted(self):
        return self.viewers > 0 or time.time() - self.last_use < 5.0

    def manage(self):
        while True:
            time.sleep(0.2)
            with self.cv:
                want, running = self.wanted(), self.proc is not None
            if want and not running: self.start()
            elif running and not want: self.stop()

    def start(self):
        argv = ["ffmpeg", "-hide_banner", "-loglevel", "error", "-f", "v4l2", "-input_format", "yuyv422",
                "-video_size", "1920x1080", "-i", self.dev, "-r", str(self.fps),
                "-q:v", "2", "-f", "mjpeg", "-"]
        try:
            p = subprocess.Popen(argv, stdin=subprocess.DEVNULL, stdout=subprocess.PIPE, stderr=subprocess.PIPE)
        except OSError as e:
            self.err = str(e); time.sleep(2); return
        with self.cv:
            self.proc, self.start_seq = p, self.seq
        threading.Thread(target=self.read, args=(p,), daemon=True).start()

    def stop(self):
        with self.cv:
            p, self.proc = self.proc, None
        if p:
            p.terminate()
            try: p.wait(3)
            except subprocess.TimeoutExpired: p.kill()

    def read(self, p):
        buf = b""
        while True:
            chunk = p.stdout.read(65536)
            if not chunk: break
            buf += chunk
            while True:
                a = buf.find(b"\xff\xd8")
                b = buf.find(b"\xff\xd9", a + 2) if a >= 0 else -1
                if b < 0: break
                with self.cv:
                    self.frame = buf[a:b + 2]; self.seq += 1; self.err = ""; self.cv.notify_all()
                buf = buf[b + 2:]
        err = p.stderr.read().decode(errors="replace").strip().splitlines()
        with self.cv:
            if self.proc is p:
                self.proc = None; self.err = err[-1] if err else "the capture ended"
        time.sleep(1)

    def fresh(self, timeout=8.0):
        """a frame captured after this call; the first 15 after a start are stale and skipped"""
        with self.cv:
            self.last_use = time.time(); asked = self.seq
            ok = self.cv.wait_for(lambda: self.proc is not None and self.seq > asked + 1
                                  and self.seq - self.start_seq >= 15, timeout=timeout)
            self.last_use = time.time()
            return self.frame if ok else None

class Handler(BaseHTTPRequestHandler):
    cap = None; neo = None; lock = threading.Lock()
    sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
    def do_POST(self):
        path = self.path.split("?")[0]
        if path not in ("/key", "/pad"): return self.send(404, "text/plain", b"not found")
        if self.headers.get("X-Neoview") != "1":      # a page of another site cannot send this header
            return self.send(403, "text/plain", b"refused")
        if not self.neo: return self.send(409, "text/plain", b"started without --neo")
        n = int(self.headers.get("Content-Length") or 0)
        if n > 65536: return self.send(413, "text/plain", b"too long")
        data = self.rfile.read(n)
        with self.lock:
            if path == "/pad":
                if len(data) == 2: self.sock.sendto(b"\x1e" + data, self.neo)
            else:
                data = data.replace(b"\x1e", b"")       # 30 starts a controller packet
                for i in range(0, len(data), 200):       # the Neo6502 keeps 255 characters
                    self.sock.sendto(data[i:i + 200], self.neo)
                    if i + 200 < len(data): time.sleep(0.3)
        self.send(204, "text/plain", b"")
    def log_message(self, *a): pass
    def send(self, code, ctype, body):
        self.send_response(code); self.send_header("Content-Type", ctype)
        self.send_header("Content-Length", str(len(body))); self.send_header("Cache-Control", "no-store")
        self.end_headers(); self.wfile.write(body)
    def do_GET(self):
        path = self.path.split("?")[0]; cap = self.cap
        if path == "/": return self.send(200, "text/html", PAGE.replace(b"@KEYS@", b"true" if self.neo else b"false"))
        if path == "/state":
            with cap.cv:
                s = {"running": cap.proc is not None, "viewers": cap.viewers, "frames": cap.seq, "err": cap.err}
            return self.send(200, "application/json", json.dumps(s).encode())
        if path in ("/frame.jpg", "/frame.png"):
            f = cap.fresh()
            if f is None: return self.send(503, "application/json", json.dumps({"error": cap.err or "no picture"}).encode())
            if path.endswith(".png"):
                from PIL import Image
                out = io.BytesIO(); Image.open(io.BytesIO(f)).save(out, "PNG"); return self.send(200, "image/png", out.getvalue())
            return self.send(200, "image/jpeg", f)
        if path == "/stream":
            self.send_response(200); self.send_header("Content-Type", "multipart/x-mixed-replace; boundary=f")
            self.send_header("Cache-Control", "no-store"); self.end_headers()
            with cap.cv: cap.viewers += 1
            try:
                seq = 0
                while True:
                    with cap.cv:
                        cap.cv.wait_for(lambda: cap.seq != seq, timeout=5)
                        if cap.seq == seq: continue
                        seq, f = cap.seq, cap.frame
                    self.wfile.write(b"--f\r\nContent-Type: image/jpeg\r\nContent-Length: %d\r\n\r\n" % len(f) + f + b"\r\n")
            except (BrokenPipeError, ConnectionResetError, OSError):
                pass
            finally:
                with cap.cv: cap.viewers -= 1; cap.last_use = time.time()
            return
        self.send(404, "text/plain", b"not found")

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--bind", default="127.0.0.1:8771"); ap.add_argument("--video", default="/dev/video0")
    ap.add_argument("--fps", type=int, default=20)
    ap.add_argument("--neo", help="the Neo6502's address: typing on the page goes to remote.fs")
    a = ap.parse_args()
    host, port = a.bind.rsplit(":", 1)
    Handler.cap = Capture(a.video, a.fps)
    if a.neo: Handler.neo = (a.neo, 9000)
    srv = ThreadingHTTPServer((host, int(port)), Handler); srv.daemon_threads = True
    print("neoview on http://%s:%s/" % (host, port), flush=True)
    srv.serve_forever()

main()
