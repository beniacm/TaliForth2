#!/usr/bin/env python3
"""mkhelp.py - makes the help files for help.fs (Tali Forth 2 on the Neo6502).

  python3 mkhelp.py [--kernel K.bin --labels L.txt]

Writes, next to this script:
  help.txt    the entries, plain text
  help.idx    the index: 24 bytes an entry, sorted by name: the name (18
              bytes, filled with 0), the topic (1 byte), where the entry
              starts in help.txt (3 bytes) and its length (2 bytes)
  help-kernel.txt   the words of the kernel (kept, so that the files can be
              made again without a built kernel)

Where the text comes from:
  - the words of Tali itself: Tali's glossary, docs/ch_glossary.adoc
    (Tali Forth 2 is in the public domain, see COPYING.txt), only for the
    words the kernel has (--kernel: walks the dictionary of a built kernel
    image, e.g. taliforth-neo6502-lean.bin and its labelmap; else the list
    in help-kernel.txt);
  - the Neo6502 words of the kernel: the table "The Neo6502 API from
    Forth" in README.md and platform/neo6502/platform_neoapi.asm;
  - the words of the .fs files: their own comments.  An entry is the
    definition's name and stack effect, its comment, and the comment just
    above it; for an overlay (a tool that comes from a file when its word
    is used) the head of the file.
"""
import argparse, os, re, struct

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, '..', '..'))

# topic number, name, file, which words ('all', or a list for overlays and
# files whose other words are inner workings), how the words get loaded
TOPICS = [
    (0, 'kernel', None, None, ''),
    (1, 'neo', None, None, ''),
    (2, 'neo-min', 'neo-min.fs', 'all', 'fload neo-min.fs (in the start-up file)'),
    (3, 'con80', 'con80.fs', 'all', 'fload con80.fs (in the start-up file)'),
    (4, 'layers', 'layers.fs', 'all', 'fload layers.fs (in dev.img)'),
    (5, 'game', 'game.fs', 'all', 'fload game.fs (in dev.img)'),
    (6, 'sound', 'sound.fs', 'all', 'fload sound.fs (in dev.img)'),
    (7, 'art', 'art.fs', 'all', 'fload art.fs (a tool, while a file with pictures loads)'),
    (8, 'wifi', 'wifi.fs', 'all', 'fload wifi.fs (in the start-up file)'),
    (8, 'wifi', 'wifi-up.fs', 'all', 'wifi.fs: with neo-min.fs an overlay that its words bring in'),
    (9, 'remote', 'remote.fs', 'all', 'fload remote.fs (in the start-up file)'),
    (10, 'fetch', 'fetch.fs', ['fetch', 'files', 'get', 'get-as', 'server:', 'server?'],
     'an overlay, it comes in when used'),
    (11, 'edit', 'edit.fs', ['edit'], 'an overlay, it comes in when used'),
    (11, 'edit', 'pixels.fs', ['pixels'], 'an overlay, the editor\'s Esc P'),
    (12, 'see', 'see.fs', ['see'], 'an overlay, it comes in when used'),
    (13, 'opt', 'opt.fs', ['opt:'], 'an overlay, it comes in when used'),
    (14, 'image', 'save-image.fs', ['save-image'], 'an overlay, it comes in when used'),
    (14, 'image', 'load-image.fs', ['load-image'], 'an overlay, it comes in when used'),
    (15, 'new', 'new.fs', ['new'], 'an overlay, it comes in when used'),
    (16, 'save-app', 'save-app.fs', ['save-app'], 'an overlay, it comes in when used'),
    (16, 'save-app', 'sa-write.fs', ['sa-write'], 'an overlay, save-app loads it'),
    (17, 'app', 'app.fs', ['app'], 'an overlay, it comes in when used'),
    (18, 'help', 'help.fs', ['help', 'topic', 'apropos'], 'an overlay, it comes in when used'),
    (19, 'neo-more', 'neo-more.fs', 'all', 'fload neo-more.fs (instead of neo-min.fs)'),
    (20, 'wifi-more', 'wifi-more.fs', 'all', 'fload wifi-more.fs (after wifi.fs)'),
    (21, 'hires', 'hires.fs', 'all', 'fload hires.fs'),
    (22, 'app-basic', 'app-basic.fs', ['app-basic'], 'an overlay, it comes in when used'),
    (23, 'update', 'update.fs', ['update'], 'an overlay, it comes in when used'),
    (24, 'locate', 'locate.fs', ['locate', 'where'], 'an overlay, it comes in when used'),
    (25, 'debug', 'bt.fs', ['bt'], 'an overlay, it comes in when used'),
    (25, 'debug', 'break-at.fs', ['break-at'], 'an overlay, it loads brk.fs'),
    (25, 'debug', 'brk.fs', ['unbreak', '-brk'], 'loaded by break-at'),
    (25, 'debug', 'timeit.fs', ['timeit', 'profile'], 'an overlay, it comes in when used'),
    (25, 'debug', 'debug.fs', ['debug'], 'an overlay, it comes in when used'),
    (26, 'struct', 'struct.fs', ['begin-structure', 'end-structure', '+field', 'field:', 'cfield:'], 'an overlay, it comes in when used'),
    (26, 'struct', '[if].fs', ['[if]', '[else]', '[then]'], 'an overlay, it comes in when used'),
    (27, 'store', 'store.fs', 'all', 'fload store.fs (needs neo-min.fs)'),
    (28, 'code', 'code.fs', 'all', 'overlay code (with neo-min.fs), or fload code.fs'),
]
# full-kernel words that the lean one left out later: their entries stay
FULL_ONLY = ['environment?', 'hexstore', 'execute-parsing', 'evaluate*', 'havekey',
             'root-wordlist', 'bell', 'sliteral']
NAMELEN = 18
MAXTEXT = 14            # comment lines taken for a word


# ---- the kernel -------------------------------------------------------------

def kernel_words(binf, labf):
    img = open(binf, 'rb').read()
    lab = {}
    for line in open(labf):
        w = line.split()
        if len(w) == 3 and w[0] == 'al':
            lab[w[2].lstrip('.')] = int(w[1], 16)
    base = lab.get('kernel_init')                    # where the image starts (bin2neo)
    if base is None:
        base = 0x10000 - ((len(img) + 0xFFF) & ~0xFFF)
    if 'xt_cold' in lab and not base <= lab['xt_cold'] < base + len(img):
        raise SystemExit('kernel image and labels do not match')

    def rd(a):
        return img[a - base] | img[a - base + 1] << 8

    def walk(nt):
        out = []
        while nt:
            f = img[nt - base]; n = img[nt - base + 1] & 31
            hl = 4 + 2 * ((f >> 2) & 1) + ((f >> 1) & 1) + (f & 1)
            out.append(img[nt - base + hl:nt - base + hl + n].decode('latin-1'))
            if f & 1:
                nt = rd(nt + 2)
            else:
                lo = img[nt - base + 2]
                p = (nt & 0xff00) | lo
                if lo >= (nt & 0xff):
                    p -= 256
                nt = p
        return out
    return walk(lab['dictionary_start']) + walk(lab['root_dictionary_start'])


def glossary():
    text = open(os.path.join(ROOT, 'docs', 'ch_glossary.adoc'), encoding='utf-8').read()
    entries = {}
    for m in re.finditer(r'^`(.+?)`:: *(.*?)$\n(.*?)(?=^`.+?`::|\Z)', text, re.M | re.S):
        name, head, body = m.group(1).lower(), m.group(2), m.group(3)
        hm = re.match(r'_(.*?)_ *(\(.*?\))? *"?(.*?)"*$', head)
        src, stack, short = (hm.group(1), hm.group(2) or '', hm.group(3)) if hm else ('', '', head)
        lines = []
        for l in body.split('\n'):
            l = l.strip()
            if not l or l.startswith('http') or l.startswith('[') or l.startswith('----'):
                continue
            lines.append(re.sub(r'`([^`]*)`', r'\1', l))
        entries[name] = (stack, short.strip(), src.strip(), lines)
    return entries


def neo_api():
    out = {}
    text = open(os.path.join(HERE, 'README.md'), encoding='utf-8').read()
    sec = text[text.index('## The Neo6502 API from Forth'):]
    sec = sec[:sec.index('\n## ', 5)]
    for area, cell in re.findall(r'^\| ([^|]+?) \| (.+) \|$', sec, re.M):
        if area.strip() in ('Area', '------'):
            continue
        cell = cell.replace('\\|', '|')
        for m in re.finditer(r'`([^ `]+)( \([^`]*\))?`([^`]*?)(?=, `|$)', cell):
            name, stack, rest = m.group(1), (m.group(2) or '').strip(), m.group(3).strip(' ,')
            out.setdefault(name, (stack, rest, area.strip()))
    asm = open(os.path.join(ROOT, 'platform', 'neo6502', 'platform_neoapi.asm')).read()
    for m in re.finditer(r'#neo_word \w+, "([^"]+)", (\d+), (\d+),[^\n;]*(?:;([^\n]*))?\n'
                         r'(?:\s+;\s*(\([^\n]*\)))?', asm):
        name, g, f, c1, c2 = m.groups()
        c1 = (c1 or '').strip()
        st = c1 if c1.startswith('(') else (c2 or '').strip()
        sm = re.match(r'(\([^)]*\))\s*(.*)', st)
        old = out.get(name)
        stack = old[0] if old and old[0] else (sm.group(1) if sm else '')
        txt = old[1] if old and old[1] else (sm.group(2) if sm else '')
        area = old[2] if old else 'Neo6502'
        out[name] = (stack, txt, '%s; API group %s function %s' % (area, g, f))
    return out


# ---- the .fs files ----------------------------------------------------------

STR = re.compile(r'(?:s|c|\.|abort)" [^"]*"')
TOOLS = re.compile(r'(?:^|\s)\d+ tools(?:\s|$)')
DEF = re.compile(r'(?:^|\s)(:|code|opt:|variable|2variable|constant|2constant|value|create|defer|'
                 r'api:|buffer:|marker|picture:|inks:|instrument:|song:|tile:)\s+(\S+)'
                 r'(\s+\([^)]*\))?')


def head_of(lines):
    out = []
    for l in lines:
        if not l.startswith('\\'):
            break
        out.append(l[2:] if l.startswith('\\ ') else l[1:])
    while out and not out[-1].strip():
        out.pop()
    return out


def fs_words(fname, which):
    path = os.path.join(HERE, fname)
    if not os.path.exists(path):
        return {}
    lines = [l.replace('\t', ' ').rstrip() for l in open(path, encoding='latin-1')]
    out = {}
    if which != 'all':
        head = head_of(lines)
        for l in lines:
            for m in DEF.finditer(l.split(' \\ ')[0]):
                if m.group(2) in which and m.group(2) not in out:
                    out[m.group(2)] = ((m.group(3) or '').strip(), head[:30], True)
        for w in which:
            out.setdefault(w, ('', head[:30], True))
        return out
    above = []
    intools = False
    for i, l in enumerate(lines):
        s = l.lstrip()
        if not s:
            above = []
            continue
        if s.startswith('\\'):
            if s.startswith('\\ ----'):
                t = s.strip('\\ -')
                above = ['\x01(' + t + ')'] if t else []
            else:
                t = s[1:].strip()
                above.append(('\x01' + t) if not above or above[-1].startswith('\x01(') else t)
            continue
        code, com = (l.split(' \\ ', 1) + [''])[:2]
        code = STR.sub(' ', code)
        if fname in ('neo-min.fs', 'remote.fs') and TOOLS.search(code):   # tools
            intools = True                   # that are gone when the file is done
        if code.split()[:1] == ['tools-end']:
            intools = False
            above = []
            continue
        if intools:
            above = []
            continue
        cont = []
        if com:
            col = l.index(' \\ ')
            j = i + 1
            while j < len(lines) and lines[j].startswith(' ' * col + ' \\ ') \
                    and not DEF.search(lines[j].split(' \\ ')[0]):
                cont.append(lines[j][col + 3:].strip())
                j += 1
        if code.split()[:1] in (['parse-name'], ['char']):
            above = []                       # words made only in one case
            continue
        found = False
        start = -1                           # a definition open on the line
        for m in DEF.finditer(code):
            kind, name, stack = m.group(1), m.group(2), (m.group(3) or '').strip()
            if start >= 0 and not re.search(r'(^|\s)(;|end-code)(\s|$)', code[start:m.start() + 1]):
                continue                     # inside it: not a word of the file
            start = m.end() if kind in (':', 'code', 'opt:') else -1
            if kind == 'marker' or name.startswith('%') or name in (',', 'does>'):
                continue
            found = True
            text = (['\x01' + com.strip()] if com else []) + cont + [a for a in above if a]
            if name not in out:
                out[name] = (stack, text[:MAXTEXT], False)
        if not found and not s.startswith('|'):
            above = []
    return out


# ---- writing ----------------------------------------------------------------

def wrap(paras):
    """Lines that go on are joined into paragraphs: help.fs wraps them at
    the width of the screen.  A line that starts with \\x01 starts a new
    paragraph; indented lines (examples, tables) and empty ones stay."""
    out = []
    for p in paras:
        new = p.startswith('\x01')
        p = p.lstrip('\x01')
        if new or p.startswith('  ') or not p.strip() or not out or not out[-1] \
                or out[-1].startswith('  '):
            out.append(p.rstrip())
        else:
            out[-1] += ' ' + p.strip()
    return out


def build(kernel=None, labels=None):
    kfile = os.path.join(HERE, 'help-kernel.txt')
    if kernel:
        open(kfile, 'w').write('\n'.join(kernel_words(kernel, labels)) + '\n')
    kw = [w for w in open(kfile).read().split('\n') if w]
    gl = glossary()
    api = neo_api()
    entries = []
    for w in sorted(set(kw) | set(FULL_ONLY)):
        if w in api:
            stack, txt, area = api[w]
            body = ['Neo6502, in the kernel (%s).' % area]
            if txt:
                body.append('\x01' + txt[0].upper() + txt[1:] + ('' if txt.endswith('.') else '.'))
            entries.append((w, 1, '%s  %s' % (w, stack), body))
        elif w in gl:
            stack, short, src, lines = gl[w]
            where = 'in the full kernel, not in the lean one' if w in FULL_ONLY and w not in kw \
                else 'in the kernel'
            body = ['%s.  (%s, %s)' % (short.rstrip('.'), src, where)] + \
                (['\x01' + lines[0]] + lines[1:] if lines else [])
            entries.append((w, 0, '%s  %s' % (w, stack), body))
        else:
            entries.append((w, 0, w, ['In the kernel (no text in the glossary).']))
    for num, tname, fname, which, how in TOPICS:
        if not fname:
            continue
        for name, (stack, text, ovl) in fs_words(fname, which).items():
            body = list(text) if text else ['(no comment in %s)' % fname]
            body.append('\x01From %s: %s.' % (fname, how))
            entries.append((name, num, ('%s  %s' % (name, stack)) if stack else name, body))
    head = ("Help for Tali Forth 2 on the Neo6502, made by mkhelp.py from the sources.  The "
            "words of Tali itself: from Tali's glossary (docs/ch_glossary.adoc); Tali Forth 2 "
            "is in the public domain.\n\n").encode()
    data = bytearray(head)
    idx = []
    for name, topic, first, body in entries:
        txt = (first + '\n' + '\n'.join(wrap(body)) + '\n').encode('latin-1', 'replace')[:4000]
        idx.append((name.encode('latin-1')[:NAMELEN], topic, len(data), len(txt)))
        data += txt + b'\n'
    idx.sort(key=lambda e: (e[0], e[1]))
    open(os.path.join(HERE, 'help.txt'), 'wb').write(data)
    with open(os.path.join(HERE, 'help.idx'), 'wb') as f:
        for n, t, o, l in idx:
            f.write(n.ljust(NAMELEN, b'\0') + bytes([t]) + struct.pack('<I', o)[:3]
                    + struct.pack('<H', l))
    return entries, idx, data


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--kernel'); ap.add_argument('--labels')
    a = ap.parse_args()
    entries, idx, data = build(a.kernel, a.labels)
    print('%d entries, help.txt %d bytes, help.idx %d bytes' % (len(idx), len(data), 24 * len(idx)))


if __name__ == '__main__':
    main()
