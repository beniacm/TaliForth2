#!/usr/bin/env python3
"""mkfiles.py - writes files.txt for  update  (update.fs) on the Neo6502.

Each line: a file of this folder that the Neo uses (.fs, help.txt,
help.idx; not autoexec.fs, which is the user's own start-up), then the checksums of its versions, the newest first: the file
as it is here, then every version git has of it.  A checksum is two 16-bit
sums of the bytes (the first adds the bytes, the second adds the first
after each byte), written as 8 hex digits, the first sum in front.

    python3 mkfiles.py            (in examples/neo6502, before a commit)
"""
import os, subprocess

HERE = os.path.dirname(os.path.abspath(__file__))
MAX = 30                                   # versions in a line, at most


def fsum(data):
    a = b = 0
    for c in data:
        a = (a + c) & 0xffff
        b = (b + a) & 0xffff
    return '%04X%04X' % (a, b)


def git(*args):
    return subprocess.run(['git', '-C', HERE] + list(args), check=True,
                          capture_output=True).stdout


def main():
    names = git('ls-files', '.').decode().split()
    names = sorted(n for n in names if '/' not in n and
                   (n.endswith('.fs') or n in ('help.txt', 'help.idx'))
                   and n != 'autoexec.fs')
    lines = []
    for n in names:
        sums = [fsum(open(os.path.join(HERE, n), 'rb').read())]
        for rev in git('log', '--format=%H', '--', n).decode().split():
            try:
                s = fsum(git('show', '%s:./%s' % (rev, n)))
            except subprocess.CalledProcessError:
                continue
            if s not in sums:
                sums.append(s)
        lines.append(' '.join([n] + sums[:MAX]))
    open(os.path.join(HERE, 'files.txt'), 'w').write('\n'.join(lines) + '\n')
    print(len(lines), 'files in files.txt')


if __name__ == '__main__':
    main()
