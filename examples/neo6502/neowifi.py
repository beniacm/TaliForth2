#!/usr/bin/env python3
"""neowifi.py - the Neo6502's Forth console over WiFi (remote.fs on the Neo6502).

usage: neowifi.py type TEXT [-n] [--wait S]   type TEXT and Enter (-n: no Enter);
                                              prints what the Neo6502 writes until
                                              it is quiet for S seconds (default 1.5)
       neowifi.py run TEXT [--wait S]         the same, but waits (up to S seconds,
                                              default 120) for Forth's "ok" or an
                                              error: for words that take long
       neowifi.py key NAME                    esc enter left right up down bs tab
       neowifi.py pad NAMES [SECONDS]         hold the PC's game controller so for
                                              SECONDS (default 0.2; 0: until the
                                              next pad command), e.g. pad "left a" 1
                                              names: left right up down a b x y
                                              5 6 7 8 select start 11 12, none
       neowifi.py listen [SECONDS]            print what arrives
Options: --ip ADDRESS  the Neo6502 (default: the one last heard from)
         --port N      UDP port on both sides (default 9000)
On the Neo6502, once:  remote: <this PC's address>
"""
import json, os, socket, sys, time

STATE = os.path.join(os.path.expanduser("~"), ".neowifi.json")
PAD = {"left": 1, "right": 2, "up": 4, "down": 8, "a": 16, "b": 32, "x": 64, "y": 128,
       "5": 0x100, "6": 0x200, "7": 0x400, "8": 0x800, "select": 0x1000,
       "start": 0x2000, "11": 0x4000, "12": 0x8000, "none": 0}
KEYS = {"esc": 27, "enter": 13, "left": 1, "right": 4, "up": 23, "down": 19,
        "bs": 8, "tab": 9, "home": 20, "end": 7, "del": 26, "pgup": 18, "pgdn": 6}

def opt(args, name, default):
    if name in args:
        i = args.index(name); v = args[i + 1]; del args[i:i + 2]; return v
    return default

def main():
    args = sys.argv[1:]
    state = json.load(open(STATE)) if os.path.exists(STATE) else {}
    only = "--ip" in args and args[args.index("--ip") + 1]   # then hear this one only
    ip = opt(args, "--ip", state.get("ip"))
    port = int(opt(args, "--port", 9000))
    wait = opt(args, "--wait", None)
    enter = "-n" not in args
    if not enter: args.remove("-n")
    if not args or args[0] not in ("type", "run", "key", "pad", "listen"):
        sys.exit(__doc__)
    run = args[0] == "run"
    wait = float(wait) if wait else (120 if run else 1.5)
    cmd = args[0]
    sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
    sock.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
    sock.bind(("0.0.0.0", port))

    def listen(quiet, longest, done=False):
        end = time.time() + longest; last = time.time(); got = b""
        while time.time() < end and time.time() - last < quiet:
            if done and got and time.time() - last > 0.4: break   # Forth is waiting again
            sock.settimeout(0.1)
            try:
                data, addr = sock.recvfrom(2048)
            except socket.timeout:
                continue
            if only and addr[0] != only: continue  # another Neo6502 (or the emulator)
            if state.get("ip") != addr[0]:
                state["ip"] = addr[0]; json.dump(state, open(STATE, "w"))
            data = data.replace(b"\0", b"")        # the Neo6502's sign of life
            if not data: continue
            got += data; last = time.time()
            sys.stdout.write(data.decode("latin-1").replace("\r\n", "\n").replace("\r", "\n")); sys.stdout.flush()
        return got

    if cmd == "listen":
        t = float(args[1]) if len(args) > 1 else 3600
        listen(t, t); return
    if not ip:
        sys.exit("neowifi: no address yet: give --ip, or run 'listen' while remote.fs starts")
    if cmd == "pad":
        bits = 0
        for n in args[1].lower().split(): bits |= PAD[n]
        hold = float(args[2]) if len(args) > 2 else 0.2
        sock.sendto(bytes([30, bits & 255, bits >> 8]), (ip, port))
        if hold > 0:
            time.sleep(hold); sock.sendto(bytes([30, 0, 0]), (ip, port))
        return
    if cmd == "key":
        data = bytes([KEYS[args[1].lower()]])
    else:
        data = " ".join(args[1:]).encode("latin-1") + (b"\r" if enter else b"")
    for i in range(0, len(data), 200):          # the Neo6502 keeps 255 characters
        sock.sendto(data[i:i + 200], (ip, port))
        if i + 200 < len(data): time.sleep(0.3)
    got = listen(wait, wait if run else 60, run)
    if got and not got.endswith(b"\n"): print()
    if not got: sys.stderr.write("neowifi: no answer\n"); sys.exit(1)

main()
