#!/usr/bin/env python3
"""neotest.py - the regression run of the Forth side on the Neo6502 emulator.

run.sh starts it (with the X display ready); see run.sh for the settings.
    neotest.py [check ...]      all checks, or only those named (and what
                                they need first); -l lists them
NEO_BLESS=1 writes the expected screens (expect/*.txt) instead of
comparing them: only after the screens were looked at and found right.

The emulator gets its keys through XTEST in an X display of its own.
The Forth side of the run is tlib.fs: a check writes its keys (k00.txt ...) into the
storage folder and types  kf : the keys come from the file, so they come
at once and in order; what a check prints or shows is written back into
the storage folder (log{ }log, snap, mark), read here and compared.
"""
import hashlib, os, re, shutil, signal, socket, subprocess, sys, time

HERE = os.path.dirname(os.path.abspath(__file__))       # tests/
EX = os.path.dirname(HERE)                               # examples/neo6502
REPO = os.path.dirname(os.path.dirname(EX))
EMU = os.environ.get("NEO_EMU", "neo")
EMU_OLD = os.environ.get("NEO_EMU_OLD", "")               # a firmware without the store
DISP = os.environ.get("NEO_DISPLAY", ":93")
WORK = os.path.abspath(os.environ.get("NEO_WORK", os.path.join(HERE, "work")))
PORT = int(os.environ.get("NEO_TEST_PORT", "9100"))     # the remote's UDP port
BLESS = os.environ.get("NEO_BLESS") == "1"
LEAN = os.path.join(REPO, "taliforth-neo6502-lean.neo")
FULL = os.path.join(REPO, "taliforth-neo6502.neo")
sys.path.insert(0, EX)
from mkfiles import fsum                                 # noqa: E402

results = []                                             # (name, ok, reason)
t_start = time.time()


def say(*a):
    print(*a, flush=True)


def result(name, ok, reason):
    results.append((name, ok, reason))
    say("%s %-14s %s" % ("PASS" if ok else "FAIL", name, reason))


class Fail(Exception):
    pass


# ---- Keys through XTEST ------------------------------------------------------
from Xlib import X, XK, display                          # noqa: E402
from Xlib.ext import xtest                               # noqa: E402

xd = display.Display(DISP)
SH = {'!': '1', '@': '2', '#': '3', '$': '4', '%': '5', '^': '6', '&': '7',
      '*': '8', '(': '9', ')': '0', '_': 'minus', '+': 'equal', '{': 'bracketleft',
      '}': 'bracketright', '|': 'backslash', ':': 'semicolon', '"': 'apostrophe',
      '<': 'comma', '>': 'period', '?': 'slash', '~': 'grave'}
UN = {';': 'semicolon', '/': 'slash', ',': 'comma', "'": 'apostrophe',
      '[': 'bracketleft', ']': 'bracketright', '\\': 'backslash', '`': 'grave',
      '-': 'minus', '=': 'equal', '.': 'period', ' ': 'space', '\n': 'Return'}


def xkey(name, shift=False, hold=0.04):
    kc = xd.keysym_to_keycode(XK.string_to_keysym(name))
    s = xd.keysym_to_keycode(XK.string_to_keysym('Shift_L'))
    if shift:
        xtest.fake_input(xd, X.KeyPress, s)
    xtest.fake_input(xd, X.KeyPress, kc); xd.sync(); time.sleep(hold)
    xtest.fake_input(xd, X.KeyRelease, kc)
    if shift:
        xtest.fake_input(xd, X.KeyRelease, s)
    xd.sync(); time.sleep(0.06)


def xpress(name, down):
    kc = xd.keysym_to_keycode(XK.string_to_keysym(name))
    xtest.fake_input(xd, X.KeyPress if down else X.KeyRelease, kc); xd.sync()


def xtype(text):
    xd.screen().root.warp_pointer(640, 500); xd.sync()
    for ch in text:
        if ch in SH:
            xkey(SH[ch], True)
        elif ch in UN:
            xkey(UN[ch])
        elif ch.isupper():
            xkey(ch.lower(), True)
        else:
            xkey(ch)


def screen_colours():
    """How many colours the window's picture has (a picture or a blank)."""
    r = xd.screen().root
    g = r.get_geometry()
    img = r.get_image(0, 0, g.width, g.height, X.ZPixmap, 0xffffffff).data
    return len(set(img[i:i + 3] for i in range(0, len(img), 4 * 7)))


def shot(name):
    """The display as work/<name>.ppm (for a check that failed)."""
    r = xd.screen().root
    g = r.get_geometry()
    img = r.get_image(0, 0, g.width, g.height, X.ZPixmap, 0xffffffff).data
    rgb = bytearray(g.width * g.height * 3)
    rgb[0::3], rgb[1::3], rgb[2::3] = img[2::4], img[1::4], img[0::4]
    path = os.path.join(WORK, name + ".ppm")
    with open(path, "wb") as f:
        f.write(b"P6 %d %d 255\n" % (g.width, g.height) + bytes(rgb))
    return os.path.relpath(path, HERE)


# ---- The emulator and the fake ESP32 -----------------------------------------
running = []                                     # stopped at the end, whatever happens


class Emu:
    def __init__(self, store, esp=False, extra=(), cwd=None, tag="emu", emu=None):
        running.append(self)
        self.store, self.esp = store, None
        self.log = os.path.join(WORK, tag + ".log")
        args = [emu or EMU, "path:" + store, "keys"]
        if esp:
            link = os.path.join(WORK, "esp.pty")
            if os.path.lexists(link):
                os.remove(link)
            env = dict(os.environ, FILES=EX, PORT=str(PORT))
            self.esp = subprocess.Popen([sys.executable, os.path.join(HERE, "fake_esp.py"), link],
                                        env=env, stdout=subprocess.DEVNULL, stderr=subprocess.STDOUT)
            for _ in range(50):
                if os.path.lexists(link):
                    break
                time.sleep(0.1)
            self.esplog = link + ".log"
            args.append("usbserial:" + link)
        args += list(extra)
        self.p = subprocess.Popen(args, cwd=cwd or WORK, env=dict(os.environ, DISPLAY=DISP),
                                  stdout=open(self.log, "w"), stderr=subprocess.STDOUT)
        self.t0 = time.time()

    def alive(self):
        return self.p.poll() is None

    def stop(self):
        for p in (self.p, self.esp):
            if p and p.poll() is None:
                p.terminate()
                try:
                    p.wait(5)
                except subprocess.TimeoutExpired:
                    p.kill(); p.wait()


def spath(emu, name):
    return os.path.join(emu.store, name)


def wait_file(emu, name, timeout):
    end = time.time() + timeout
    while time.time() < end:
        if os.path.exists(spath(emu, name)):
            return True
        if not emu.alive():
            return False
        time.sleep(0.1)
    return False


def gone(emu, *names):
    for n in names:
        for f in (n, n + ".ok"):
            if os.path.exists(spath(emu, f)):
                os.remove(spath(emu, f))


ESC, BS, ENTER = b"\x1b", b"\x08", b"\r"
UP, DOWN, LEFT, RIGHT, HOME, END = b"\x17", b"\x13", b"\x01", b"\x04", b"\x14", b"\x07"


def snap(name):
    return b"\xff" + name.encode() + b"\xff"


def k(*parts):
    """The keys from parts: str (a newline is Enter) or bytes."""
    out = b""
    for p in parts:
        out += p.replace("\n", "\r").encode() if isinstance(p, str) else p
    return out


def put_keys(emu, keys):
    """The keys for kf, in pieces k00.txt k01.txt ... of 250 bytes, when
    the last keys are used up (kend.ok: written when the next key after
    them is asked for)."""
    if getattr(emu, "feeding", False):
        wait_file(emu, "kend.ok", 30)
    gone(emu, "kend")
    emu.feeding = True
    for n in os.listdir(emu.store):
        if re.match(r"k\d\d\.txt$", n):
            os.remove(spath(emu, n))
    if len(keys) > 100 * 250:
        raise Fail("too many keys")
    for i in range(0, len(keys), 250):
        open(spath(emu, "k%02d.txt" % (i // 250)), "wb").write(keys[i:i + 250])


def feed(emu, keys, ok, timeout, outs=()):
    """Write the keys, type kf, wait for ok.ok; False on a time-out."""
    gone(emu, ok, *outs)
    put_keys(emu, keys)
    time.sleep(0.3)
    xtype("kf\n")
    if wait_file(emu, ok + ".ok", timeout):
        return True
    state["shot"] = shot("fail-" + ok)
    return False


def read(emu, name):
    return open(spath(emu, name), "rb").read()


def text(emu, name):
    return read(emu, name).decode("latin-1")


def scr(emu, name):
    """A snap as text: 60 rows, the colours' checksum, the cursor."""
    d = read(emu, name)
    rows = []
    for r in range(60):
        row = d[r * 80:r * 80 + 80]
        rows.append("".join(chr(c) if 32 <= c < 127 else "." for c in row).rstrip())
    while rows and rows[-1] == "":
        rows.pop()
    col = hashlib.md5(d[4800:9600]).hexdigest()[:12]
    return "\n".join(rows) + "\n-- colours %s cursor %d %d\n" % (col, d[9600], d[9601])


def same_screen(emu, name, expect):
    """Compare a snap with expect/<expect>.txt; the first row that differs."""
    got = scr(emu, name)
    path = os.path.join(HERE, "expect", expect + ".txt")
    if BLESS:
        open(path, "w").write(got)
        return True, "written"
    if not os.path.exists(path):
        return False, "no expect/%s.txt (NEO_BLESS=1 makes it)" % expect
    want = open(path).read()
    if got == want:
        return True, ""
    g, w = got.split("\n"), want.split("\n")
    for i in range(max(len(g), len(w))):
        a = g[i] if i < len(g) else "<none>"
        b = w[i] if i < len(w) else "<none>"
        if a != b:
            return False, "%s row %d: %r, wanted %r" % (expect, i, a[:50], b[:50])
    return False, "differs"


# ---- The storage folders -------------------------------------------------------
def git_files():
    out = subprocess.run(["git", "-C", EX, "ls-files", "."], check=True,
                         capture_output=True, text=True).stdout.split()
    return [n for n in out if "/" not in n]


# The last line of the test's start-up: the firmware's cycle counter
# (API 1 13) straight from its registers into boot.cyc, with no word
# defined, so the free memory stays as the start-up leaves it.  (The
# emulator answers at once; the board would need a wait.)
BOOT_TIME = ('13 $FF01 c! 1 $FF00 c!  $FF00 c@ drop  '
             '$FF04 pad 8 move  pad 8 s" boot.cyc" file-save drop\n')


def boot_time(emu):
    """The start-up's 65C02 time, from boot.cyc: (seconds, cycles)."""
    try:
        d = read(emu, "boot.cyc")
    except OSError:
        return None
    cyc = int.from_bytes(d[0:4], "little")
    us = int.from_bytes(d[4:8], "little")
    return us / 1e6, cyc


def make_store(name, kernel, dev=True):
    d = os.path.join(WORK, name)
    if os.path.exists(d):
        shutil.rmtree(d)
    os.makedirs(d)
    shutil.copy(kernel, os.path.join(d, "autoexec.neo"))
    if dev:
        for n in git_files():
            if n.endswith((".fs", ".txt", ".idx")):
                shutil.copy(os.path.join(EX, n), d)
        # the start-up as it is, and a last line that writes the 65C02
        # cycles and microseconds since the reset (the time it took)
        open(os.path.join(d, "autoexec.fs"), "w").write(
            open(os.path.join(EX, "autoexec-dev.fs")).read() + BOOT_TIME)
        for n in ("tlib.fs", "scr.fs"):
            shutil.copy(os.path.join(HERE, n), d)
        open(os.path.join(d, "remote.txt"), "w").write("127.0.0.1")
        open(os.path.join(d, "server.txt"), "w").write("http://127.0.0.1:8000/")
    return d


def quiet_for(emu, secs):
    """No file in the storage and no ESP traffic changed for secs."""
    now = time.time()
    paths = [spath(emu, n) for n in os.listdir(emu.store)]
    if emu.esp:
        paths.append(emu.esplog)
    newest = max([os.path.getmtime(p) for p in paths if os.path.exists(p)] + [emu.t0])
    return now - newest >= secs


def ready(emu, timeout, need=()):
    """Wait for the start-up to end, then load tlib.fs (tried again if the
    keys were not taken).  The seconds it took."""
    end = time.time() + timeout
    while time.time() < end:
        if not emu.alive():
            raise Fail("the emulator ended")
        if all(os.path.exists(spath(emu, n)) for n in need) and quiet_for(emu, 6):
            gone(emu, "tlib")
            xtype("fload tlib.fs\n")
            if wait_file(emu, "tlib.ok", 25):
                return time.time() - emu.t0
        time.sleep(1)
    state["shot"] = shot("fail-ready")
    raise Fail("not ready after %d s" % timeout)


# ---- The checks ------------------------------------------------------------------
def check_build():
    tass = shutil.which("64tass")
    if not tass:
        raise Fail("64tass is not on the PATH (TASS in run.sh)")
    for target, extra, path in (("taliforth-neo6502.neo", [], FULL),
                                ("taliforth-neo6502-lean.neo", ["VARIANT=lean"], LEAN)):
        for f in (path, path[:-4] + ".bin"):            # assembled again
            if os.path.exists(f):
                os.remove(f)
        r = subprocess.run(["make", "-C", REPO, target] + extra, capture_output=True, text=True)
        if r.returncode or not os.path.exists(path):
            raise Fail("%s: %s" % (target, (r.stdout + r.stderr).strip().split("\n")[-1]))
    return "full %d B, lean %d B" % (os.path.getsize(FULL), os.path.getsize(LEAN))


def check_plain(kernel, tag):
    d = make_store(tag, kernel, dev=False)
    emu = Emu(d, tag=tag)
    try:
        time.sleep(4)
        xtype('1 2 + 40 * pad ! unused pad 2 + ! pad 4 s" plain.out" file-save .\n')
        if not wait_file(emu, "plain.out", 30):
            raise Fail("no answer at the prompt")
        time.sleep(0.5)
        v = read(emu, "plain.out")
        if len(v) != 4 or v[0] | v[1] << 8 != 120:
            raise Fail("1 2 + 40 * gave %r" % v)
        return "the prompt answers; unused %d" % (v[2] | v[3] << 8)
    finally:
        emu.stop()



# store.fs and store-demo.fs on a plain lean kernel: the start-up file
# loads them, then each case is a typed line (an abort, the refusal,
# ends only its line) and the next line keeps -1 for "it aborted", 0 for
# "it ran through"; the results go into the file sres.  With the store:
# the ranges, the demo's rooms, a write that leaves the store, a move
# past its end, a read into the control block: the three refused.  Without
# it (NEO_EMU_OLD): store? false, the demo says so and ends, every word
# refuses.
STORE_T = """fload neo-min.fs  fload store.fs  fload store-demo.fs
create sr 80 allot  sr 80 erase  variable sr#  0 sr# !
variable sf   variable sok  0 sok !  variable sed  0 sed !  variable sbig  0 sbig !
: sv, ( x -- )   sr sr# @ + !  2 sr# +! ;
: try ( xt -- )   -1 sf !  execute  0 sf ! ;
: t-ranges ( -- )   4 0 do i store-range sv, sv, sv, sv, loop ;
: t-rooms ( -- )   1 room> 1 r-is?  2 room> 0 r-is? and  3 room> 0 r-is? and  sok ! ;
: t-out ( -- )   here 131070. 4 >store ;
: t-far ( -- )   0. 140000. 4 store-move ;
: t-cb ( -- )   109568. $FFF8 16 store> ;
\\ An editor's copy as on the board (ide.img 17136 bytes): a pattern over it
\\ and the gap after it up to the rooms (17 KB from 109568), checked after
\\ the demo; then a larger ide.img: no room, nothing written
create pb 1024 allot   create pb2 1024 allot
: p-fill ( k -- )   1024 0 do  i 7 *  over 13 * +  pb i + c!  loop drop ;
: p-at ( k -- d )   1024 um* 109568. d+ ;
: t-ed ( -- )   here 17136 s" ide.img" file-save drop
  17 0 do  i p-fill  pb i p-at 1024 >store  loop ;
: t-edok ( -- )   true  17 0 do  i p-fill  i p-at pb2 1024 store>
  pb 1024 pb2 1024 compare 0= and  loop  sed ! ;
: t-big ( -- )   here 18000 s" ide.img" file-save drop
  r-place 0= sbig !  s" ide.img" file-delete drop ;
store? sv,
"""
STORE_CASES = ["t-ed", "store-demo", "t-rooms", "t-edok", "t-big", "t-out", "t-far",
               "t-cb", "t-ranges"]


def store_run(emu_bin, tag):
    d = make_store(tag, LEAN, dev=False)
    for n in ("neo-min.fs", "store.fs", "store-demo.fs"):
        shutil.copy(os.path.join(EX, n), d)
    open(os.path.join(d, "autoexec.fs"), "w").write(STORE_T)
    emu = Emu(d, tag=tag, emu=emu_bin)
    try:
        time.sleep(6)
        for c in STORE_CASES:
            xtype("' %s try\n" % c)
            xtype("sf @ sv,\n")
        xtype('sok @ sv,  sed @ sv,  sbig @ sv,  sr sr# @ s" sres" file-save drop\n')
        if not wait_file(emu, "sres", 30):
            state["shot"] = shot("fail-" + tag)
            raise Fail("%s: no results" % tag)
        time.sleep(0.5)
        shot(tag + "-end")
        r = read(emu, "sres")
    finally:
        emu.stop()
    v = [r[i] | r[i + 1] << 8 for i in range(0, len(r) - 1, 2)]
    return [x - 65536 if x > 32767 else x for x in v]


def check_store():
    v = store_run(EMU, "store")
    # store?, then per case 0 (ran) or -1 (aborted); t-ranges' 16 numbers
    # come before its own; then the flags: the rooms, the editor's copy
    # whole, the refusal beside a larger copy
    names = ["store?"] + STORE_CASES[:8]
    want = [-1, 0, 0, 0, 0, 0, -1, -1, -1]
    if v[:9] != want or len(v) != 9 + 16 + 4 or v[25] != 0 or v[26:] != [-1, -1, -1]:
        raise Fail("with the store: %s (%s), wanted %s, then 16 numbers, 0, -1 -1 -1" %
                   (v, " ".join(names), want))
    w = [x & 0xFFFF for x in v[9:25]]
    ends = [(w[4 * i + 2] << 16 | w[4 * i + 3], w[4 * i] << 16 | w[4 * i + 1]) for i in range(4)]
    if ends[0] != (0, 131072) or ends[2] != (109568, 131072) or ends[3][1] > 76800:
        raise Fail("the ranges: %s" % ends)
    out = ("with the store: the demo's rooms right, beside an editor's copy of "
           "17136 B that stays whole, no room beside a larger one, 3 refusals, ranges %s" %
           " ".join("%d-%d" % x for x in ends))
    if not EMU_OLD:
        return out + "; no NEO_EMU_OLD: the old firmware not tried"
    v = store_run(EMU_OLD, "store-old")
    want = [0, -1, 0, -1, -1, -1, -1, -1, -1, -1, 0, 0, 0]
    if v != want:
        raise Fail("without the store: %s, wanted %s" % (v, want))
    return out + "; without it (NEO_EMU_OLD): store? false, the demo ends, all refuse"


# ---- Tali's own test suite (the repository's tests/) ------------------------
# Run on each kernel alone, as tests/talitest.py does it on py65: tester.fs
# and the test files one after the other, as typed keys (tsuite.fs, the
# start-up file, takes them from suite.txt and writes what is printed to
# suite.out).  Left out, and why:
#   cycles.fs  reads the cycle counter of py65mon at $F006-$F00B
#   ed.fs      writes its texts to the fixed address 10000, which on the Neo
#              is in the dictionary by then (and ed is not in the lean kernel)
#   block.fs   on the full kernel only: the lean one has no block words
# On the lean kernel SEE, DISASM and BELL are not there; tools.fs, asm.fs
# and tali.fs use them between CAPTURE-OUTPUT and RESTORE-OUTPUT, and after the error the
# output would stay in the capture buffer (2 KB, overrun later).  Stand-ins
# that do nothing come first: those tests fail, the rest of the files run.
LEAN_PRELUDE = ("\\ the lean kernel: SEE, DISASM and BELL do nothing (neotest.py)\n"
                ": see parse-name 2drop ;  : disasm 2drop ;  : bell ;\n")
#   benchmarks.fs  is not a test (talitest.py leaves it out too)
SUITE = ["core_a", "core_b", "core_c", "string", "double", "facility",
         "search", "tools", "user", "asm", "tali"]
SUITE_ERRORS = ("INCORRECT RESULT", "WRONG NUMBER OF RESULTS", "Undefined word",
                "Stack underflow", "ALLOT out of range", "Interpreting a compile-only word",
                "DEFERed word not defined yet", "Division by zero", "Not in interpret mode",
                "Parsing failure", "No such xt found", "Digit larger than base",
                "Already in compile mode", "Return stack", "Data stack")


def suite_lines(out):
    """The lines of the output with an error in them, each once, in order,
    with the file that it came from in front."""
    seen, lines, test = set(), [], "tester"
    for ln in out.replace("\r", "\n").split("\n"):
        m = re.search(r"\( Running test '(\w+)'", ln)
        if m:
            test = m.group(1)
        if any(e in ln for e in SUITE_ERRORS):
            key = "%s: %s" % (test, " ".join(ln.split()))
            if key not in seen:
                seen.add(key)
                lines.append(key)
    return lines


def check_suite(kernel, tag, files, prelude=""):
    d = make_store(tag, kernel, dev=False)
    shutil.copy(os.path.join(HERE, "tsuite.fs"), os.path.join(d, "autoexec.fs"))
    tdir = os.path.join(REPO, "tests")
    text = prelude + open(os.path.join(tdir, "tester.fs")).read()
    for t in files:
        text += "\n ( Running test '%s' from file '%s.fs' )\n" % (t, t)
        text += open(os.path.join(tdir, t + ".fs")).read()
    text += "\n ( Running test 'end' )\n"
    open(os.path.join(d, "suite.txt"), "w").write(text)
    emu = Emu(d, tag=tag)
    try:
        t0 = time.time()
        if not wait_file(emu, "suite.ok", 900):
            state["shot"] = shot("fail-" + tag)
            raise Fail("the suite did not end (%d s)" % (time.time() - t0))
        out = read(emu, "suite.out").decode("latin-1")
    finally:
        emu.stop()
    open(os.path.join(WORK, tag + ".out"), "w").write(out)
    got = suite_lines(out)
    ran = len(re.findall(r"\( Running test '\w+'", out))
    if ran != len(files) + 1:
        raise Fail("only %d of %d files ran (work/%s.out)" % (ran - 1, len(files), tag))
    path = os.path.join(HERE, "expect", tag + ".txt")
    if BLESS:
        open(path, "w").write("".join(x + "\n" for x in got))
        return "%d files, %d lines with an error, written as the reference" % (len(files), len(got))
    ref = [x.rstrip("\n") for x in open(path)] if os.path.exists(path) else None
    if ref is None:
        raise Fail("no reference expect/%s.txt (NEO_BLESS=1 on a tree that is right)" % tag)
    new = [x for x in got if x not in ref]
    fixed = [x for x in ref if x not in got]
    open(os.path.join(WORK, tag + ".diff"), "w").write(
        "".join("+ " + x + "\n" for x in new) + "".join("- " + x + "\n" for x in fixed))
    if new:
        raise Fail("%d new: %s (all in work/%s.diff)" % (len(new), new[0][:120], tag))
    return "%d files as in the reference: %d known lines with an error%s" % (
        len(files), len(got), ", %d gone (work/%s.diff)" % (len(fixed), tag) if fixed else "")

DEVFILES = ("dev.img", "ide.img", "edit.ovl", "opt.ovl", "load-image.ovl", "save-image.ovl")
state = {}


def check_dev_scratch():
    d = make_store("dev", LEAN)
    emu = Emu(d, esp=True, tag="dev-scratch")
    try:
        t = ready(emu, 400, need=("dev.img",))
        missing = [n for n in DEVFILES if not os.path.exists(spath(emu, n))]
        if missing:
            raise Fail("not made: " + " ".join(missing))
        if not feed(emu, k('log{ t-free . unused . s" free" }log\n'), "free", 10, ["free"]):
            raise Fail("no answer after the start")
        state["dev.img"] = os.path.getmtime(spath(emu, "dev.img"))
        bt = boot_time(emu)
        return "ready in %.0f s (65C02 %s), the image and the overlays made, free %s" % (
            t, "%.1f s, %d cycles" % bt if bt else "?", free(emu))
    finally:
        emu.stop()


session = {}


def free(emu):
    a = text(emu, "free").split()
    return "%s (%s with tlib.fs)" % tuple(a[:2]) if len(a) >= 2 else repr(a)


def dev_session():
    """The dev start-up from the image, kept for the next checks."""
    emu = session.get("emu")
    if emu and emu.alive() and not session.get("broken"):
        return emu
    if emu:
        emu.stop()
    d = os.path.join(WORK, "dev")
    if not os.path.exists(os.path.join(d, "dev.img")):
        raise Fail("no dev.img (dev-scratch failed)")
    emu = Emu(d, esp=True, tag="dev-image")
    session.update(emu=emu, broken=False)
    session["ready"] = ready(emu, 180)
    return emu


def check_dev_image():
    emu = dev_session()
    if state.get("dev.img") and os.path.getmtime(spath(emu, "dev.img")) != state["dev.img"]:
        raise Fail("dev.img was made again")
    if not feed(emu, k('log{ t-free . unused . s" free" }log\n'), "free", 10, ["free"]):
        raise Fail("no answer after the start")
    bt = boot_time(emu)
    return "ready in %.0f s (65C02 %s; with WiFi and the remote), free %s" % (
        session["ready"], "%.1f s, %d cycles" % bt if bt else "?", free(emu))


def check_dev_stale():
    """A dev.img made on another start-up (here: another kernel-id in it):
    the start-up makes it again, and all overlays of overlays.fs with it."""
    src = os.path.join(WORK, "dev")
    if not os.path.exists(os.path.join(src, "dev.img")):
        raise Fail("no dev.img (dev-scratch failed)")
    emu = session.get("emu")
    if emu:
        emu.stop()
        session.pop("emu")
    d = os.path.join(WORK, "stale")
    if os.path.exists(d):
        shutil.rmtree(d)
    shutil.copytree(src, d)
    img = bytearray(open(os.path.join(d, "dev.img"), "rb").read())
    img[-2] ^= 0xFF                                     # its kernel-id
    open(os.path.join(d, "dev.img"), "wb").write(img)
    names = []
    for l in open(os.path.join(EX, "overlays.fs")):
        w = l.split()
        if len(w) > 1 and w[0] in ("need", "overlay"):
            names.append(w[1] + ".ovl")
    t0 = time.time()
    time.sleep(1.1)
    emu = Emu(d, esp=True, tag="stale")
    session.update(emu=emu, broken=True)
    try:
        img = os.path.join(d, "dev.img")            # (it is there all along:
        end = time.time() + 600                       # wait until it is new)
        while time.time() < end and os.path.getmtime(img) < t0:
            if not emu.alive():
                raise Fail("the emulator ended")
            time.sleep(2)
        secs = ready(emu, 300)
        old = [n for n in names if not os.path.exists(os.path.join(d, n))
               or os.path.getmtime(os.path.join(d, n)) < t0]
        if os.path.getmtime(os.path.join(d, "dev.img")) < t0:
            raise Fail("dev.img not made again")
        if old:
            raise Fail("not made again: " + " ".join(old))
    finally:
        emu.stop()
        session.pop("emu", None)
    return "dev.img and the %d overlays made again; ready in %.0f s" % (len(set(names)), secs)


def in_session(fn):
    def run():
        emu = dev_session()
        try:
            return fn(emu)
        except Fail:
            session["broken"] = True
            raise
    run.__name__ = fn.__name__
    return run


@in_session
def check_picture(emu):
    keys = k("c-ink @ tsave !\n", "page fload scr.fs\n", "scr\n", snap("pic"),
             "tsave @ c-ink ! page\n")
    if not feed(emu, keys, "pic", 30, ["pic"]):
        raise Fail("no snap")
    ok, why = same_screen(emu, "pic", "picture")
    if not ok:
        raise Fail(why)
    return "the screen of scr.fs as expected " + why


@in_session
def check_backspace(emu):
    P = "1234567890" * 10
    Q = "( " + "b" * 165 + " ) 1 2 + ."
    keys = k("page tdown\n", P, snap("bs1"), BS * 100, snap("bs2"), BS * 3, snap("bs3"),
             Q, snap("bs4"), BS * 180, snap("bs5"), "1 2 + .\n", snap("bs6"),
             "page tlist\n", P, snap("bs7"), BS * 100, snap("bs8"), Q, snap("bs9"),
             BS * 15, " 3 4 + .", snap("bs10"), "\n", snap("bs11"))
    if not feed(emu, keys, "bs11", 60, ["bs%d" % i for i in range(1, 12)]):
        raise Fail("not all snaps came")
    bad = []
    for i in range(1, 12):
        ok, why = same_screen(emu, "bs%d" % i, "bs%d" % i)
        if not ok:
            bad.append(why)
    if bad:
        raise Fail("; ".join(bad[:2]))
    return "11 screens: in the middle, at the bottom, over two wraps, an empty line"


@in_session
def check_padtest(emu):
    gone(emu, "pad")
    put_keys(emu, k("page fload padtest.fs\n", "padtest\n", snap("pad"), "-padtest\n"))
    time.sleep(0.3)
    xtype("kf\n")
    time.sleep(6)
    xpress("Left", True); time.sleep(0.5)                # Left and Z (A) held
    xpress("z", True); time.sleep(0.8)
    xkey("Escape")                                       # still held: the last
    ok = wait_file(emu, "pad.ok", 20)                    # pass drew them
    xpress("z", False); xpress("Left", False)
    if not ok:
        state["shot"] = shot("fail-padtest")
        raise Fail("padtest did not end with Esc")
    s = scr(emu, "pad")
    open(os.path.join(WORK, "pad.txt"), "w").write(s)
    row = [l for l in s.split("\n") if l.startswith("As a game reads them")]
    if not row or not re.search(r"L \. \. \. A \. \. \.\s+\$0011", row[0]):
        raise Fail("Left and A held, the row says %r (work/pad.txt)" % (row[:1] or "nothing"))
    return "Left and A held are shown as a game reads them ($0011)"


FL_FILES = {
    # nested on a line (the rest of the line runs after), a line cut at 255
    # (the rest must not run), [if] reading the file itself, the last line
    # without a line end
    "fl-a.fs": ("variable fa1  variable fa2  variable fa3  variable fa4\n"
                "1 fa1 !  fload fl-b.fs  2 fa2 !\n"
                + ("4 fa4 !" + " " * 248 + "fl-not-cut\n")
                + "\\ " + "x" * 400 + "\n"
                "3 fa3 !\n"
                ": fl-last 42 ;"),
    "fl-b.fs": "variable fb1\r\n\r\n5 fb1 !\r\n",       # CR LF
    "fl-c.fs": ("variable fc1\n"
                "0 [if]\n"
                "  fl-not-skipped\n"
                "[else] 7 fc1 !\n"
                "[then]\n"),
    "fl-e.fs": ("variable fe1\n"                      # 13 bytes
                "fl-undefined 1 fe1 !\n"              # 21: it stops here
                "2 fe1 !\n"),
}


@in_session
def check_fload(emu):
    """FLOAD's cases: a nested FLOAD in the middle of a line, CR LF, a
    line longer than 255 characters, a last line without a line end, [if]
    over lines; an error in a file: the file stands just after the line
    that failed (the editor's Esc R finds the line so), and the next FLOAD
    works."""
    for n, t in FL_FILES.items():
        open(spath(emu, n), "wb").write(t.encode())
    res = ('fa1 @ pad !  fa2 @ pad 2 + !  fa3 @ pad 4 + !  fa4 @ pad 6 + !  fb1 @ pad 8 + ! '
           ' fc1 @ pad 10 + !  fl-last pad 12 + !  pad 14 s" %s" file-save drop  s" %s" mark\n')
    want = [1, 2, 3, 4, 5, 7, 42]
    why = []

    def vals(name):
        d = read(emu, name)
        return [d[i] | d[i + 1] << 8 for i in range(0, 14, 2)]
    tell = "3 7 api: fl-tell ( ch -- d ior )   0 b, ;in 1 d, ior, ;api\n"   # (as ide.fs)
    if not feed(emu, k("marker -fltest\n", tell, "fload fl-a.fs\n", "fload fl-c.fs\n",
                       res % ("flres", "fl1")), "fl1", 60):
        raise Fail("the files did not load")
    if vals("flres") != want:
        why.append("got %s, want %s" % (vals("flres"), want))
    if not feed(emu, k("fload fl-e.fs\n",
                       '1 fl-tell  pad 4 + !  pad 2 + !  pad !  pad 6 s" flpos" file-save drop'
                       '  s" fl2" mark\n'), "fl2", 30):
        raise Fail("no answer after the error in fl-e.fs")
    d = read(emu, "flpos")
    pos, ior = d[0] | d[1] << 8 | d[2] << 16 | d[3] << 24, d[4] | d[5] << 8
    if ior or pos != 34:
        why.append("after the error the file stood at %d (ior %d), not 34" % (pos, ior))
    if not feed(emu, k("-fltest marker -fltest\n", tell, "fload fl-a.fs\n", "fload fl-c.fs\n",
                       res % ("flres2", "fl3"), "-fltest\n", 's" fl4" mark\n'), "fl4", 60):
        raise Fail("no answer to the second load")
    if vals("flres2") != want:
        why.append("after the error, got %s" % vals("flres2"))
    if why:
        raise Fail("; ".join(why))
    return "nested on a line, CR LF, a line cut at 255, no last line end, [if]; " \
           "after an error the file stands after its line, the next load works"


def cache_file():
    """cache-t.fs: the cases of FIND-NAME's name cache, one result byte
    each ($FF right) in the file cres."""
    L = ["marker -ct",
         "create ct-r 64 allot  ct-r 64 erase  variable ct-n  0 ct-n !",
         ": ct ( f -- )   0<> ct-r ct-n @ + c!  1 ct-n +! ;",
         # 1-4: a word made again is found, the old one inside the new one, the case
         ": ct-a 1 ;  ct-a 1 = ct",
         ": ct-a 2 ;  ct-a 2 = ct",
         ": ct-b 10 ;  ct-b drop  : ct-b ct-b 1+ ;  ct-b 11 = ct",
         "CT-A 2 = ct",
         # 5-6: a marker takes the words, the same name made again after it
         "marker -cm  : ct-c 5 ;  ct-c drop  -cm  s\" ct-c\" find-name 0= ct",
         "marker -cm  : ct-c 6 ;  ct-c drop  -cm  : ct-c 7 ;  ct-c 7 = ct"]
    n = 150                                       # more names than slots
    L += [": cw%d %d ;" % (i, i) for i in range(n)]
    calls = ["cw%d +" % i for i in range(n)]
    for rep in (0, 100):
        if rep:
            L += [": cw%d %d ;" % (i, i + rep) for i in range(n)]
        L.append("0")
        L += [" ".join(calls[i:i + 10]) for i in range(0, n, 10)]
        L.append("%d = ct" % (sum(range(n)) + n * rep))
    L += [  # word lists and the search order; the same name in two lists
         "1 dup + 2 = ct",
         "wordlist constant ct-wl  ct-wl >order  ct-wl set-current",
         ": ct-d 8 ;  : dup ( x -- x 99 ) 99 ;",
         "forth-wordlist set-current",
         "ct-d 8 = ct  1 dup 99 = ct drop",
         "previous  s\" ct-d\" find-name 0= ct  1 dup + 2 = ct",
         "ct-wl >order  ct-d 8 = ct  previous",
         # tools: words in the middle of the list taken out
         "200 tools  : ct-g 5 ;  tools-end ct-tset",
         ": ct-h 6 ;  ct-g 5 = ct  ct-h 6 = ct",
         "-tools  s\" ct-g\" find-name 0= ct  ct-h 6 = ct",
         "ct-r ct-n @ s\" cres\" file-save drop",
         "-ct"]
    return "\n".join(L) + "\n"


@in_session
def check_cache(emu):
    """FIND-NAME's name cache (the kernel remembers where it found a name):
    words made again, markers, more names than slots, word lists and the
    search order, tools taken out of the middle of the list."""
    open(spath(emu, "cache-t.fs"), "w").write(cache_file())
    if not feed(emu, k("fload cache-t.fs\n", 's" ct1" mark\n'), "ct1", 60, ["cres"]):
        raise Fail("cache-t.fs did not end")
    if not os.path.exists(spath(emu, "cres")):
        raise Fail("no results (an error in cache-t.fs?)")
    r = read(emu, "cres")
    bad = [str(i + 1) for i, b in enumerate(r) if b != 0xFF]
    if len(r) != 18 or bad:
        raise Fail("%d results, wrong: %s" % (len(r), " ".join(bad) or "-"))
    return "18 cases right: words made again, markers, 150 names, word lists, tools"


T_ED = (": t-ed1 ( -- n )   1 ;\n"
        ": t-ed2 ( -- n )   2 ;\n"
        ": t-ed3 ( -- n )   3 ;\n")


@in_session
def check_editor(emu):
    """The editor's keys are typed (XTEST): while it waits for a key its
    image is in the memory where tlib.fs is, so kf can not give them."""
    path = spath(emu, "t-ed.fs")
    open(path, "w").write("\\ t-ed.fs - for the editor check\n" + T_ED)
    t0 = os.path.getmtime(path)
    if not feed(emu, k('s" ed0" mark f-off edit t-ed.fs\n'), "ed0", 10):
        raise Fail("no edit line")
    time.sleep(3)
    xkey("Down"); xkey("Down"); xkey("End")
    xtype("  \\ changed"); xkey("Escape"); xtype(":w\n")
    end = time.time() + 15
    while os.path.getmtime(path) == t0 and time.time() < end:
        time.sleep(0.2)
    if os.path.getmtime(path) == t0:
        state["shot"] = shot("fail-editor")
        raise Fail(":w did not save the file")
    time.sleep(0.5)
    want = "\\ t-ed.fs - for the editor check\n" + T_ED.replace("2 ;\n", "2 ;  \\ changed\n")
    got = open(path).read()
    if got != want:
        raise Fail("t-ed.fs after :w: %r" % got[:120])
    # the console under the text: a line longer than a row, rubbed out
    # back over the wrap, goes on in the row above
    long = "\\ " + "q" * 83
    xtype("C"); time.sleep(0.5)
    xtype(long); time.sleep(0.5)
    for _ in range(6):
        xkey("BackSpace")
    xtype("Z\n"); time.sleep(0.5)
    gone(emu, "ed2")
    xtype('s" ed2" snap\n')
    if not wait_file(emu, "ed2.ok", 15):
        state["shot"] = shot("fail-editor")
        raise Fail("no snap from the editor's console")
    rows = scr(emu, "ed2").split("\n")
    want = "\\ " + "q" * 77 + "Z"
    at = [i for i, r in enumerate(rows) if r.startswith("\\ qqq")]
    if not at or rows[at[-1]] != want or rows[at[-1] + 1].startswith("Z"):
        state["shot"] = shot("fail-editor")
        raise Fail("back over the console's wrap: %r" % rows[at[-1]:at[-1] + 2] if at else "no line")
    xkey("Escape"); time.sleep(0.5)                # (back in the text, typing)
    xkey("Escape"); time.sleep(0.3)
    xtype(":q\n")
    time.sleep(2)
    gone(emu, "ed1")
    xtype('s" ed1" snap\n')
    if not wait_file(emu, "ed1.ok", 15):
        state["shot"] = shot("fail-editor")
        raise Fail(":q did not give the console back")
    if ": t-ed2" in scr(emu, "ed1"):
        raise Fail("the file is still on the screen after :q")
    return "opened, a line changed, :w saved it, back over the console's wrap, :q closed it"


def logged(emu, name, keys, timeout=30):
    if not feed(emu, keys, name, timeout, [name]):
        raise Fail("no log (an error or a key wait?)")
    return text(emu, name)


TOOL_DEFS = (": tsq ( n -- n' ) dup * 1+ ;\n"
             ": tw1 ( -- n ) 3 4 + ;\n"
             ": tw2 ( -- ) tw1 drop ;\n"
             ": tz ( -- ) 100 0 do loop ;\n"
             ": tb1 ( -- ) true abort\" tb-error\" ;\n"
             ": tb2 ( -- ) tb1 ;\n")


@in_session
def check_tools(emu):
    def defs(emu):                                   # not copied into each other
        if not feed(emu, k("marker -ttools nc-limit @ tsave ! 0 nc-limit !\n", TOOL_DEFS,
                           'tsave @ nc-limit ! s" tdefs" mark\n'), "tdefs", 20):
            raise Fail("the test words did not compile")
    defs(emu)
    bad, good = [], []
    cur = [emu]

    def one(name, keys, pattern, timeout=30):
        try:
            out = logged(cur[0], name, keys, timeout)
        except Fail as e:
            bad.append("%s: %s" % (name, e))
            session["broken"] = True                 # start again for the next
            cur[0] = dev_session(); defs(cur[0])
            return
        if re.search(pattern, out, re.S):
            good.append(name)
        else:
            bad.append("%s: %r" % (name, out.strip()[-60:]))
    one("help", k('log{ help dup s" help" }log\n'), r"dup\s+\( u -- u u \)")
    one("locate", k('log{ locate c-emit s" locate" }log\n', "x"), r"con80\.fs")
    one("where", k('log{ where c-emit s" where" }log\n', "x"), r"\.fs")
    one("bt", k("tb2\n", 'log{ bt s" bt" }log\n'), r"tb1.*tb2|tb2.*tb1")
    one("break-at", k("break-at tw1\n", 'log{ tw2 s" break-at" }log\n', "C", "unbreak\n"),
        r"Stop in tw1")
    one("debug", k('log{ 3 debug tsq s" debug" }log\n', " C"), r"Done <1> 10")
    one("timeit", k('log{ timeit tz s" timeit" }log\n'), r"cycles \d+ microseconds \d+")
    feed(cur[0], k("-ttools\n", 's" tend" mark\n'), "tend", 20)
    if bad:
        raise Fail("; ".join(bad))
    return " ".join(good)


@in_session
def check_opt(emu):
    keys = k("page fload opt-bench.fs\n", "-tools\n",             # opt:'s tools out
             ": r! ( a -- ) >r x @ r@ ! y @ r@ 2 + ! z @ r@ 4 + ! "
             "0 256 0 do tbl i + c@ + loop r> 6 + ! ;\n",
             "create r1 8 allot  create r2 8 allot\n",
             ": run1 ( xt a -- ) >r tbl 256 erase 0 x ! 0 y ! 0 z ! execute r> r! ;\n",
             ": same ( xt1 xt2 -- ) r1 run1 r2 run1 r1 8 r2 8 compare 0= 1 and . ;\n",
             "log{ ' a1 ' c1 same ' b1 ' c1 same ' a2 ' c2 same "
             "' b2 ' c2 same ' a4 ' c4 same ' b4 ' c4 same "
             "7 a3s 7 c3s = 1 and . 7 b3s 7 c3s = 1 and . bench s\" opt\" }log\n",
             "-opt-bench\n")
    out = logged(emu, "opt", keys, 120).replace("\r", "\n")
    m = re.match(r"\s*([01 ]+?)\s*\n", out)
    flags = m.group(1).split() if m else []
    if flags != ["1"] * 8:
        raise Fail("opt: and : differ: %r" % out[:40])
    rows = re.findall(r"^([a-z][a-z ]+?)\s+(\d+)\s+(\d+)\s+(\d+)\s*$", out, re.M)
    t = "; ".join("%s/%s/%s" % r[1:] for r in rows)
    return "the same results; 1/100 s for calls/inline/opt: " + t


@in_session
def check_fetch(emu):
    gone(emu, "bounce.fs")
    if not feed(emu, k("fetch bounce.fs\n", 's" fetch" mark\n'), "fetch", 60):
        raise Fail("fetch did not end")
    if not os.path.exists(spath(emu, "bounce.fs")):
        raise Fail("bounce.fs did not come")
    if read(emu, "bounce.fs") != open(os.path.join(EX, "bounce.fs"), "rb").read():
        raise Fail("bounce.fs differs from the server's")
    return "bounce.fs came whole (%d B)" % os.path.getsize(spath(emu, "bounce.fs"))


def old_version(name):
    """An older version of a file that files.txt lists, from git."""
    cur = fsum(open(os.path.join(EX, name), "rb").read())
    revs = subprocess.run(["git", "-C", EX, "log", "--format=%H", "--", name],
                          capture_output=True, text=True).stdout.split()
    for r in revs:
        data = subprocess.run(["git", "-C", EX, "show", "%s:./%s" % (r, name)],
                              capture_output=True).stdout
        if data and fsum(data) != cur:
            return data
    return None


def check_files_txt():
    lines = dict((l.split()[0], l.split()[1:]) for l in open(os.path.join(EX, "files.txt"))
                 if l.strip())
    stale = [n for n, sums in lines.items()
             if os.path.exists(os.path.join(EX, n))
             and fsum(open(os.path.join(EX, n), "rb").read()) != sums[0]]
    if stale:
        raise Fail("not current for: %s (python3 mkfiles.py)" % " ".join(stale[:6]))
    return "%d files, all current" % len(lines)


@in_session
def check_update(emu):
    old = old_version("padtest.fs")
    if old is None:
        raise Fail("no older padtest.fs in git")
    for n in ("padtest.fs", "fload.fs", "life.fs"):
        shutil.copy(os.path.join(EX, n), emu.store)
    gone(emu, "padtest.fs.old", "fload.fs")
    # sa-core.fs fetched: both parts of save-app go, and are made again
    ovls = ("save-app.ovl", "sa-write.ovl")
    for n in ovls:
        if not os.path.exists(spath(emu, n)):
            raise Fail("no %s before update (dev-scratch)" % n)
    # a start-up file renewed (sound.fs is in dev.img): dev.img and the
    # overlays go, but update.ovl.  All put back after: the start-up's ones
    # (those made here sit on the test words)
    old_sound = old_version("sound.fs")
    if old_sound is None:
        raise Fail("no older sound.fs in git")
    keep = {n: read(emu, n) for n in os.listdir(emu.store)
            if n.endswith(".ovl") or n == "dev.img"}
    listed = [l.split()[0][:-3] for l in open(os.path.join(EX, "files.txt"))
              if l.split() and l.split()[0].endswith(".fs")]
    open(spath(emu, "sound.fs"), "wb").write(old_sound)
    gone(emu, "sa-core.fs")
    open(spath(emu, "padtest.fs"), "wb").write(old)
    mine = read(emu, "life.fs") + b"\\ changed here\n"
    open(spath(emu, "life.fs"), "wb").write(mine)
    out = logged(emu, "update", k("need update\n", 'log{ update s" update" }log\n'), 300)
    cur = lambda n: open(os.path.join(EX, n), "rb").read()    # noqa: E731
    why = []
    if read(emu, "padtest.fs") != cur("padtest.fs"):
        why.append("padtest.fs not brought up to date")
    if not os.path.exists(spath(emu, "padtest.fs.old")) or read(emu, "padtest.fs.old") != old:
        why.append("no padtest.fs.old")
    if not os.path.exists(spath(emu, "fload.fs")) or read(emu, "fload.fs") != cur("fload.fs"):
        why.append("fload.fs not fetched")
    if read(emu, "life.fs") != mine or "life.fs kept, changed here" not in out:
        why.append("life.fs not kept")
    if "4 files fetched" not in out:
        why.append("it says: %r" % out.strip()[-40:])
    if not os.path.exists(spath(emu, "sa-core.fs")) or read(emu, "sa-core.fs") != cur("sa-core.fs"):
        why.append("sa-core.fs not fetched")
    if os.path.exists(spath(emu, "dev.img")) or "dev.img and the overlays deleted" not in out:
        why.append("sound.fs renewed, but dev.img not deleted")
    left = [n + ".ovl" for n in listed if n != "update" and os.path.exists(spath(emu, n + ".ovl"))]
    if left:
        why.append("sound.fs renewed, but %s still there" % " ".join(left))
    if not os.path.exists(spath(emu, "update.ovl")):
        why.append("update.ovl deleted")
    left = [n for n in ovls if os.path.exists(spath(emu, n))]
    if left:
        why.append("sa-core.fs fetched, but %s still there" % " ".join(left))
    open(spath(emu, "life.fs"), "wb").write(cur("life.fs"))
    store = emu.store
    if not why:                        # the next start makes them all again
        emu.stop()
        session["broken"] = True
        emu2 = None
        try:
            emu2 = Emu(store, esp=True, tag="update-start")
            ready(emu2, 400, need=["dev.img"] + list(ovls))
            gone_ = [n for n in list(ovls) + ["dev.img"] if not os.path.exists(os.path.join(store, n))]
            if gone_:
                why.append("not made again at the next start: " + " ".join(gone_))
        except Exception as e:                       # (the files go back first)
            why.append("the next start: %s" % e)
        finally:
            if emu2:
                emu2.stop()
    for n, data in keep.items():       # (the session goes on from these)
        open(os.path.join(store, n), "wb").write(data)
    open(os.path.join(store, "sound.fs"), "wb").write(cur("sound.fs"))
    session["broken"] = True
    if why:
        raise Fail("; ".join(why))
    return ("an old file renewed (.old kept), a missing one fetched, a changed one kept; "
            "sa-core.fs fetched: both parts of save-app deleted; "
            "sound.fs renewed: dev.img and the overlays deleted, but update.ovl; "
            "the next start made them again")


@in_session
def check_remote(emu):
    s = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
    s.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
    s.bind(("127.0.0.1", PORT))
    s.settimeout(0.2)
    try:
        while True:                                    # what came before
            try:
                s.recvfrom(4096)
            except socket.timeout:
                break
        s.sendto(b"7 6 * .\r", ("127.0.0.2", PORT))
        got, end = b"", time.time() + 15
        while time.time() < end and b"42" not in got:
            try:
                got += s.recvfrom(4096)[0]
            except socket.timeout:
                pass
    finally:
        s.close()
    if b"42" not in got:
        raise Fail("no answer over UDP: %r" % got[-60:])
    return "a line sent over the fake ESP32 is run, the answer comes back"


def apps_store():
    """A copy of the dev storage with the start-up without WiFi (as on the
    board in PC-link mode): with WiFi and tlib.fs there is no room for the
    shooter."""
    emu = session.get("emu")
    if emu:
        emu.stop()
        session.pop("emu")
    src, d = os.path.join(WORK, "dev"), os.path.join(WORK, "apps")
    if not os.path.exists(os.path.join(src, "dev.img")):
        raise Fail("no dev.img (dev-scratch failed)")
    if os.path.exists(d):
        shutil.rmtree(d)
    shutil.copytree(src, d)
    state["apps"] = True
    # a tool changed in the tree since dev-scratch: its source anew, and its
    # overlay made again by the start-up (overlays.fs); sa-core.fs is in both
    # parts of save-app
    for n in os.listdir(d):
        f = os.path.join(EX, n)
        if n.endswith(".fs") and n != "autoexec.fs" and os.path.exists(f) and \
                open(f, "rb").read() != open(os.path.join(d, n), "rb").read():
            shutil.copy(f, d)
            for o in (["save-app", "sa-write"] if n == "sa-core.fs" else [n[:-3]]):
                if os.path.exists(os.path.join(d, o + ".ovl")):
                    os.remove(os.path.join(d, o + ".ovl"))
    start = open(os.path.join(d, "autoexec.fs")).read().split("\n")
    open(os.path.join(d, "autoexec.fs"), "w").write("\n".join(
        l for l in start if not re.match(r"(fload wifi|need fetch|fload remote)", l)))
    return d


def check_load_time():
    d = apps_store()
    emu = Emu(d, tag="load-time")
    try:
        ready(emu, 120)
        keys = k('log{ t{ fload stars-art.fs fload stars-big.fs fload stars.fs }t s" ltime" }log\n')
        out = logged(emu, "ltime", keys, 120)
        m = re.search(r"cycles (\d+)\s+us (\d+)", out)
        if not m:
            raise Fail("no time: %r" % out[-60:])
        return "stars-art, stars-big, stars.fs: %.2f s of 65C02 time (%d cycles)" % (
            int(m.group(2)) / 1e6, int(m.group(1)))
    finally:
        emu.stop()


def check_save_app():
    d = apps_store()
    emu = Emu(d, tag="apps")
    session.update(emu=emu, broken=False)
    ready(emu, 120)
    for n in ("ball.fs", "ball.neo", "stars.neo", "sa1"):
        gone(emu, n)
    keys = k("new ball\n", "fload ball.fs\n",                   # it runs the ball
             "page save-app ball play\n", 's" sa1" mark\n')
    put_keys(emu, keys)
    time.sleep(0.3)
    xtype("kf\n")
    if not wait_file(emu, "ball.fs", 20):
        raise Fail("new ball made no ball.fs")
    time.sleep(8)
    xkey("Escape", hold=0.2)                            # Esc ends the ball
    if not wait_file(emu, "sa1.ok", 240) or not os.path.exists(spath(emu, "ball.neo")):
        state["shot"] = shot("fail-save-app")
        raise Fail("save-app ball made no ball.neo")
    gone(emu, "sa2")                                    # what it said
    xtype(": sasn 5 0 do  i 160 * $80 here 64 + i 160 * + 0 160 blit drop  loop ;  sasn "
          ' here 64 + 800 s" sa.scr" file-save drop  here 0 s" sa2" file-save drop\n')
    told = ""
    if wait_file(emu, "sa2", 15):
        m = re.search(r"ball\.neo: \d+ bytes\..*?(?=Memory to spare)",
                      screen_text(read(emu, "sa.scr").decode("latin-1")))
        told = ": " + m.group(0).strip() if m else ""
    emu.stop()
    session["broken"] = True                           # memory is full of the game
    return "ball.neo %d B%s" % (os.path.getsize(spath(emu, "ball.neo")), told)


def check_save_again():
    """save-app several times in one session: the ball twice, the shooter
    twice, the ball again.  Each time nothing may stay behind: the same
    HERE and newest word afterwards, HERE+320 on erased; the same input
    gives the same file.  (The lines typed here take no memory: their
    words are defined first.)"""
    src = os.path.join(WORK, "apps")
    if not state.get("apps"):
        src = apps_store()
    d = os.path.join(WORK, "again")
    if os.path.exists(d):
        shutil.rmtree(d)
    shutil.copytree(src, d)
    for n in os.listdir(d):
        if n.endswith(".neo") and n != "autoexec.neo" or n == "ball.fs":
            os.remove(os.path.join(d, n))
    emu = Emu(d, tag="again")
    session.update(emu=emu, broken=True)
    marks = iter(range(26))

    def typed(line, timeout=60, retry=False, word="mk"):
        c = next(marks)
        name = "g" + chr(65 + c)
        gone(emu, name)
        for _ in range(4 if retry else 1):
            xtype("%s %d %s\n" % (line, 65 + c, word))
            if wait_file(emu, name, timeout):
                return
        state["shot"] = shot("fail-again")
        raise Fail("no answer to: " + line)

    def save(name, start, keep):
        gone(emu, name + ".neo")
        xtype("here h0 !  newest @ n0 !  save-app %s %s\n" % (name, start))
        time.sleep(1)
        typed("", 300)
        if not os.path.exists(spath(emu, name + ".neo")):
            state["shot"] = shot("fail-again")
            raise Fail("save-app %s made no %s.neo (%s)" % (name, name, keep))
        typed("mv")
        if any(read(emu, "moved")):
            raise Fail("after save-app %s (%s): HERE or the newest word changed" % (name, keep))
        if any(read(emu, "left.b")):
            raise Fail("after save-app %s (%s): HERE+320 on is not erased" % (name, keep))
        shutil.copy(spath(emu, name + ".neo"), os.path.join(WORK, "again-%s.neo" % keep))
        return read(emu, name + ".neo")
    try:
        for n in ("save-app.ovl", "sa-write.ovl"):
            if not os.path.exists(os.path.join(d, n)):
                wait_file(emu, n, 300)
        end = time.time() + 120
        while not quiet_for(emu, 6) and time.time() < end:
            time.sleep(1)
        gone(emu, "g0")
        for _ in range(4):
            xtype('create mkn 2 allot  : mk ( c -- )  [char] g mkn c!  mkn 1+ c!  '
                  'here 0 mkn 2 file-save drop ;  here 0 s" g0" file-save drop\n')
            if wait_file(emu, "g0", 25):
                break
        else:
            raise Fail("the start-up did not answer")
        typed('variable h0  variable n0  : mv ( -- )  here h0 @ - pad !  newest @ n0 @ - pad 2 + ! '
              ' pad 4 s" moved" file-save drop  h0 @ 320 + 640 s" left.b" file-save drop ;')
        typed("new ball", 20)
        xtype("fload ball.fs\n")                      # it runs the ball
        time.sleep(8)
        xkey("Escape", hold=0.2)
        time.sleep(2)
        typed("", 20, retry=True)
        b1 = save("ball", "play", "ball1")
        b1b = save("ball", "play", "ball1b")
        typed("4660 seed !  fload stars-art.fs")
        typed("fload stars-big.fs")
        typed("fload stars.fs")
        s1 = save("stars", "stars", "stars1")
        s2 = save("stars", "stars", "stars2")
        b2 = save("ball", "play", "ball2")
    finally:
        emu.stop()
        session.pop("emu", None)
    if b1 != b1b:
        raise Fail("the ball saved twice: two different files")
    if s1 != s2:
        raise Fail("the shooter saved twice: two different files")
    return "ball twice the same (%d B), the shooter twice the same (%d B), ball with the shooter's " \
        "art loaded %d B" % (len(b1), len(s1), len(b2))


def check_save_fail():
    """save-app when it cannot: the second part missing or made above words
    that are gone, a word after the start word that is no option, a word
    that only a number names and that needs the system (the refusal says
    -name; -name makes the app), the same called directly, an overlay word
    of the start-up in a cell (left out), too little memory for the first
    part, the two parts made from different sa-core.fs.  A
    message each time, the system still answers, HERE+320 on erased."""
    src = os.path.join(WORK, "apps")
    if not state.get("apps"):
        src = apps_store()
    d = os.path.join(WORK, "safail")
    if os.path.exists(d):
        shutil.rmtree(d)
    shutil.copytree(src, d)
    marks = iter(range(100))
    emu = None

    def start():
        nonlocal emu
        emu = Emu(d, tag="safail")
        session.update(emu=emu, broken=True)
        for n in ("dev.img", "save-app.ovl", "sa-write.ovl"):
            if not os.path.exists(os.path.join(d, n)):
                wait_file(emu, n, 300)
        end = time.time() + 120
        while not quiet_for(emu, 6) and time.time() < end:
            time.sleep(1)
        typed("", 25, retry=True)

    def typed(line, timeout=60, retry=False):
        name = "f%d" % next(marks)
        gone(emu, name)
        for _ in range(4 if retry else 1):
            xtype(line + ' here 0 s" %s" file-save drop\n' % name)
            if wait_file(emu, name, timeout):
                return
        state["shot"] = shot("fail-safail")
        raise Fail("no answer to: " + line)

    def said(n=5):                                   # the top 2n rows
        typed(": sasn %d 0 do  i 160 * $80 here 64 + i 160 * + 0 160 blit drop  loop ;  sasn "
              " here 64 + %d s\" sa.scr\" file-save drop" % (n, n * 160))
        txt = read(emu, "sa.scr").decode("latin-1")
        return screen_text(txt)

    def attempt(what, expect, more=""):
        gone(emu, "ball.neo")
        xtype("page here h0 !  save-app ball play%s\n" % more)
        time.sleep(1)
        typed("", 300)
        typed('h0 @ 320 + 640 s" left.b" file-save drop')    # (said uses that memory)
        out = said()
        if os.path.exists(spath(emu, "ball.neo")):
            raise Fail("%s: ball.neo was made all the same" % what)
        if not re.search(expect, out):
            state["shot"] = shot("fail-safail")
            raise Fail("%s: save-app said: %s" % (what, out[:200]))
        if any(read(emu, "left.b")):
            raise Fail("%s: HERE+320 on is not erased" % what)
        return re.search(expect, out).group(0)
    told = []
    try:
        start()
        typed("new ball", 20)
        typed("variable h0  : play ; ")               # (the ball need not run)
        ovl1 = os.path.getsize(os.path.join(d, "save-app.ovl"))
        os.rename(os.path.join(d, "sa-write.ovl"), os.path.join(d, "sa-write.ovl.x"))
        told.append(attempt("without sa-write.ovl", r"sa-write\.ovl, the second part[^:]*"))
        # one made above words that are gone: it would not fit, and must not
        # be made again in the middle of save-app
        typed("marker -sfx  : sfw ;  need sa-write", 400)
        typed("-sfx")
        told.append(attempt("sa-write.ovl for other words",
                            r"sa-write\.ovl was made for other words[^:]*: deleted"))
        if os.path.exists(os.path.join(d, "sa-write.ovl")):
            raise Fail("the sa-write.ovl that did not fit is still there")
        os.rename(os.path.join(d, "sa-write.ovl.x"), os.path.join(d, "sa-write.ovl"))
        # a word after the start word that is no option: nothing is made
        told.append(attempt("an unknown option", r"What is 7\? Nothing was made\.", " hdmi 7 $ff01 c!"))
        told.append(attempt("an unknown +word", r"What is \+no-such-word\? Nothing was made\.",
                            " +no-such-word"))
        # a word that only a number names (a cell of data) and that needs
        # the system: the refusal names the way out, and -name takes it;
        # called directly: the refusal as ever; one of the start-up's
        # overlay words in a cell: left out, and named after the file
        def made(what, more, expect):
            gone(emu, "ball.neo")
            xtype("page save-app ball play%s\n" % more)
            time.sleep(1)
            typed("", 300)
            out = said(10)
            if not os.path.exists(spath(emu, "ball.neo")):
                raise Fail("%s: no ball.neo; it said: %s" % (what, out[:300]))
            if expect and not re.search(expect, out):
                raise Fail("%s: save-app said: %s" % (what, out[:400]))
            return "%s: made" % what
        typed(': sfe s" 1" evaluate drop ;  create sft \' sfe ,  : play sft @ drop ;')
        told.append(attempt("a word only a cell names", r"Not in an app: evaluate \(sfe\), reached "
                            r"only through a number in sft\. If sfe is not really used there: "
                            r"-sfe after the start word"))
        told.append(made("the same with -sfe", " -sfe", None))
        typed(": play sfe ;")
        r = attempt("a word called directly", r"Not in an app: evaluate \((sfe|play)\)[^,]")
        told.append(r.strip())
        typed("create sfm  ' make ,  : play sfm @ drop ;")
        told.append(made("make in a cell", "", r"Left out, maybe used: make \(the start-up's "
                                                  r"overlay words: in the app they do nothing\)")
                    + ", make left out")
        typed(": play ;")
        typed("unused %d - allot" % (ovl1 + 300 + 900))
        told.append(attempt("with little memory", r"Not enough memory for save-app: while it "
                                                  r"follows the program, \d+ bytes were left, it needed \d+"))
        emu.stop()
        # the second part made from another sa-core.fs than the first
        open(os.path.join(d, "sa-core.fs"), "a").write("\\ (another one)\n")
        os.remove(os.path.join(d, "sa-write.ovl"))
        start()
        typed("variable h0  : play ; ")
        told.append(attempt("parts of two sa-core.fs", r"made from another sa-core\.fs"))
    finally:
        if emu:
            emu.stop()
        session.pop("emu", None)
    return "; ".join(told)


def screen_text(txt):
    """Rows of 80 characters as one text: a full row goes on in the next."""
    out = ""
    for i in range(0, len(txt), 80):
        r = txt[i:i + 80].rstrip()
        out += r + ("" if len(r) == 80 else " ")
    return " ".join(out.split())


def nocon80_store():
    """The start-up without WiFi and without the 80-column console (the
    dev image made again at its first start)."""
    src = os.path.join(WORK, "apps")
    if not state.get("apps"):
        src = apps_store()
    d = os.path.join(WORK, "apps40")
    if os.path.exists(d):
        shutil.rmtree(d)
    shutil.copytree(src, d)
    a = open(os.path.join(d, "autoexec.fs")).read().replace("fload con80.fs\ncon80\n", "")
    open(os.path.join(d, "autoexec.fs"), "w").write(a)
    for n in os.listdir(d):
        if n.endswith((".ovl", ".img", ".neo")) and n != "autoexec.neo":
            os.remove(os.path.join(d, n))
    return d


SPARE_FLOOR = 2048     # save-app-stars fails when either part had less to spare


def stars_app(wifi=False, extra="", run=False, store=None, floor=0, may_refuse=None):
    """The shooter made into stars.neo in a start of its own, without
    tlib.fs: typed, and waited for by the files it writes.  With WiFi: the
    dev start-up as it is (the fake ESP32), else the one without WiFi."""
    if store:
        d = store()
    elif wifi:
        d = os.path.join(WORK, "dev")
        if not os.path.exists(os.path.join(d, "dev.img")):
            raise Fail("no dev.img (dev-scratch failed)")
    else:
        d = os.path.join(WORK, "apps")
        if not state.get("apps"):                      # made once in a run
            d = apps_store()
    emu = session.get("emu")
    if emu:
        emu.stop()
        session.pop("emu")
    emu = Emu(d, esp=wifi, tag="stars")
    session.update(emu=emu, broken=True)

    def typed(line, name, timeout, retry=False):
        gone(emu, name)
        for _ in range(4 if retry else 1):
            xtype(line + ' here 0 s" %s" file-save drop\n' % name)
            if wait_file(emu, name, timeout):
                return
        state["shot"] = shot("fail-stars-%s%s" % (extra, "wifi" if wifi else ""))
        raise Fail("no answer to: " + line)
    try:
        gone(emu, "stars.neo")
        for n in ("dev.img", "save-app.ovl", "sa-write.ovl"):   # made at the start
            if not os.path.exists(os.path.join(d, n)):
                wait_file(emu, n, 400)
        end = time.time() + 120
        while not quiet_for(emu, 6) and time.time() < end:
            time.sleep(1)
        typed("", "m0", 25, retry=True)
        typed("unused pad ! pad 2 s\" free0\" file-save drop", "m1", 15)
        free = read(emu, "free0"); free = free[0] | free[1] << 8
        typed("fload stars-art.fs", "m2", 60)
        typed("fload stars-big.fs", "m3", 60)
        typed("fload stars.fs", "m4", 60)
        # save-app takes the rest of its line, and the lean kernel has no
        # CATCH: the mark is typed ahead on a line of its own (an abort
        # leaves the keys that wait)
        if run:                                        # its star maps made
            xtype("4660 seed ! stars\n")
            time.sleep(10)
            xkey("Escape", hold=0.2)
            time.sleep(3)
            typed("", "m7", 20, retry=True)
        xtype("page 4660 seed ! save-app stars stars %s\n" % extra)
        time.sleep(1)
        typed("", "m5", 300)
        # the 80 x 60 characters of the screen, for what save-app said
        # (in pieces, and only the top 10 rows: little is free above HERE)
        typed(": sasn 5 0 do  i 160 * $80 here 64 + i 160 * + 0 160 blit drop  loop ;  sasn "
              " here 64 + 800 s\" sa.scr\" file-save drop", "m6", 15)
        txt = read(emu, "sa.scr").decode("latin-1")
        said = screen_text(txt)
        if not os.path.exists(spath(emu, "stars.neo")):
            state["shot"] = shot("fail-stars-%s%s" % (extra, "wifi" if wifi else ""))
            m = re.search(r"^\s*(.*?)\s*here 0 s\" m5", said)        # (page cleared the line)
            if may_refuse and m and re.search(may_refuse, m.group(1)):
                state.pop("shot", None)
                return "no stars.neo (%d free at the start), it said: %s" % (free, m.group(1)[:160])
            raise Fail("save-app made no stars.neo (%d free at the start): %s" % (
                free, m.group(1)[:160] if m else "?"))
        m = re.search(r"Memory to spare: (\d+) bytes while it followed the program, (\d+)", said)
        spare = "%s/%s" % m.groups() if m else None
        if floor and (not m or min(int(x) for x in m.groups()) < floor):
            raise Fail("stars.neo made, but with %s bytes to spare (following/writing): "
                       "under %d" % (spare, floor))
        key = ("40" if store else "") + ("wifi" if wifi else "") + extra + ("run" if run else "")
        shutil.copy(spath(emu, "stars.neo"), os.path.join(WORK, "stars-%s.neo" % (key or "plain")))
        m = re.search(r"stars\.neo: \d+ bytes\. +Kernel \d+ bytes, program \d+ bytes, start \d+ ?,?"
                      r"(?: graphics RAM \d+)?", said)
        return "stars.neo %d B (%d free at the start), %s bytes to spare (following/writing); %s" % (
            os.path.getsize(spath(emu, "stars.neo")), free, spare, m.group(0) if m else "")
    finally:
        emu.stop()
        session.pop("emu", None)


def screen_bytes():
    r = xd.screen().root
    g = r.get_geometry()
    return r.get_image(0, 0, g.width, g.height, X.ZPixmap, 0xffffffff).data


def run_app(name, secs=6):
    """The app alone, as autoexec.neo: it draws, its picture moves, and
    Esc ends it with a reset (the emulator's exitonreset)."""
    src = os.path.join(WORK, "apps")
    app = os.path.join(src, name + ".neo")
    if not os.path.exists(app):
        raise Fail("no %s.neo (save-app failed)" % name)
    d = os.path.join(WORK, "app-" + name)
    if os.path.exists(d):
        shutil.rmtree(d)
    os.makedirs(d)
    shutil.copy(app, os.path.join(d, "autoexec.neo"))
    emu = Emu(d, extra=["exitonreset"], cwd=d, tag="app-" + name)
    try:
        time.sleep(secs)
        if not emu.alive():
            raise Fail("the emulator ended by itself")
        cols = screen_colours()
        a = screen_bytes(); time.sleep(1); b = screen_bytes()
        moved = sum(1 for i in range(0, len(a), 4 * 13) if a[i:i + 3] != b[i:i + 3])
        state["shot"] = shot("app-" + name)
        xkey("Escape", hold=0.2)
        try:
            emu.p.wait(15)
        except subprocess.TimeoutExpired:
            raise Fail("Esc did not end the app (no reset)")
        state.pop("shot")
        if cols < 4:
            raise Fail("the screen has %d colours" % cols)
        if moved == 0:
            raise Fail("the picture did not move in a second")
        return "%d colours on the screen, it moves (%d samples), Esc reset the Neo" % (
            cols, moved)
    finally:
        emu.stop()


CHECKS = [
    ("build", check_build),
    ("plain-full", lambda: check_plain(FULL, "plain-full")),
    ("plain-lean", lambda: check_plain(LEAN, "plain-lean")),
    ("files.txt", check_files_txt),
    ("suite-full", lambda: check_suite(FULL, "suite-full", SUITE + ["block"])),
    ("suite-lean", lambda: check_suite(LEAN, "suite-lean", SUITE, LEAN_PRELUDE)),
    ("store", check_store),             # (an emulator of its own: before the session)
    ("dev-scratch", check_dev_scratch),
    ("dev-image", check_dev_image),
    ("dev-stale", check_dev_stale),
    ("picture", check_picture),
    ("backspace", check_backspace),
    ("editor", check_editor),
    ("tools", check_tools),
    ("fload", check_fload),
    ("cache", check_cache),
    ("opt", check_opt),
    ("padtest", check_padtest),
    ("remote", check_remote),
    ("fetch", check_fetch),
    ("update", check_update),
    ("load-time", check_load_time),
    ("save-app", check_save_app),
    ("save-app-hdmi", lambda: stars_app(extra="hdmi")),
    ("save-app-wifi", lambda: stars_app(wifi=True, may_refuse=r"-wifi")),
    ("save-app-stars", lambda: stars_app(floor=SPARE_FLOOR)),
    ("save-app-run", lambda: stars_app(extra="hdmi", run=True)),
    ("save-app-40", lambda: stars_app(store=nocon80_store)),
    ("save-again", check_save_again),
    ("save-fail", check_save_fail),
    ("app-ball", lambda: run_app("ball")),
    ("app-stars", lambda: run_app("stars")),
]


def main():
    names = [n for n, _ in CHECKS]
    want = sys.argv[1:]
    if want == ["-l"]:
        print(" ".join(names)); return 0
    for w in want:
        if w not in names:
            sys.exit("no check %s; there are: %s" % (w, " ".join(names)))
    os.makedirs(WORK, exist_ok=True)
    lock = os.path.join(WORK, "run.pid")
    if os.path.exists(lock):
        try:
            os.kill(int(open(lock).read()), 0)
            sys.exit("another run is going (%s)" % lock)
        except (ProcessLookupError, ValueError):
            pass
    open(lock, "w").write(str(os.getpid()))
    signal.signal(signal.SIGTERM, lambda *a: sys.exit(3))
    signal.signal(signal.SIGINT, lambda *a: sys.exit(3))
    try:
        for n, fn in CHECKS:
            if want and n not in want:
                continue
            t = time.time()
            try:
                why = fn()
                result(n, True, "%s (%.0f s)" % (why, time.time() - t))
            except Fail as e:
                pic = state.pop("shot", None)
                result(n, False, "%s (%.0f s)%s" % (e, time.time() - t,
                                                     ", screen in " + pic if pic else ""))
            except Exception as e:                       # a bug here, or a file missing
                result(n, False, "%s: %s" % (type(e).__name__, e))
                session["broken"] = True
    finally:
        for e in running:
            e.stop()
        os.remove(lock)
    bad = [r for r in results if not r[1]]
    say("---- %d checks, %d passed, %d failed, %.0f s" % (
        len(results), len(results) - len(bad), len(bad), time.time() - t_start))
    for r in bad:
        say("FAIL", r[0])
    return 1 if bad else 0


if __name__ == "__main__":
    sys.exit(main())
