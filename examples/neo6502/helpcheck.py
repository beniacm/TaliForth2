#!/usr/bin/env python3
"""helpcheck.py - the words of a Neo6502 against help.idx, both ways.

    python3 helpcheck.py words.txt [help.idx]

words.txt is what WORDS printed on the Neo (over the remote console:
python3 neowifi.py run "words" --wait 20 > words.txt).  It says which
words have no help entry, and which entries of the topics that the
start-up loads (kernel, neo and its files) are not in the dictionary."""
import sys

TOPICS = ('kernel neo neo-min con80 layers game sound art wifi remote fetch edit see opt '
          'image new save-app app help neo-more wifi-more hires app-basic').split()
LOADED = {'kernel', 'neo', 'neo-min', 'con80', 'layers', 'game', 'sound', 'wifi', 'remote'}


def index(path):
    d = open(path, 'rb').read()
    out = {}
    for i in range(0, len(d), 24):
        name = d[i:i + 18].rstrip(b'\0').decode('latin-1')
        out.setdefault(name, set()).add(TOPICS[d[i + 18]])
    return out


def main():
    words = set()
    for line in open(sys.argv[1], encoding='latin-1'):
        ws = line.split()
        if ws[:1] == ['words']:
            ws = ws[1:]
        if ws[-1:] == ['ok']:
            ws = ws[:-1]
        words.update(w.lower() for w in ws)
    idx = index(sys.argv[2] if len(sys.argv) > 2 else 'help.idx')
    none = [w for w in sorted(words) if w not in idx and not w.startswith(('%', '-'))]
    inner = [w for w in sorted(words) if w not in idx and w.startswith(('%', '-'))]
    gone = [n for n, t in sorted(idx.items()) if t <= LOADED and n not in words]
    print('%d words in the dictionary, %d names in the index' % (len(words), len(idx)))
    print('No entry (%d): %s' % (len(none), ' '.join(none)))
    print('No entry, %%name or -marker (%d, as meant)' % len(inner))
    print('An entry, not in the dictionary (%d): %s' % (len(gone), ' '.join(gone)))


if __name__ == '__main__':
    main()
