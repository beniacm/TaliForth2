#!/usr/bin/env python3
"""neokernel.py - writes neo-kernel.bin, the Neo6502's own 1 KB kernel, for
app-basic.fs (an app that ends in NeoBASIC puts it back at $FC00).

    python3 neokernel.py path/to/neo6502-firmware [out.bin]

It is taken from the firmware's sources, the C array that the firmware
itself is built with (core/firmware/common/include/data/kernel_binary.h,
made from core/kernel), so it is the same 1024 bytes as in the flash of
a board built from them.  The Neo6502 firmware is MIT licensed (Paul
Robson and others); the file is not kept in this repository.  It cannot
be read from a running Neo: Tali's kernel is at $FC00-$FFFF then."""
import os, re, sys

if len(sys.argv) < 2:
    sys.exit(__doc__)
src = os.path.join(sys.argv[1], 'core/firmware/common/include/data/kernel_binary.h')
text = open(src).read()
body = text.split('{', 1)[1].split('}', 1)[0]
data = bytes(int(x, 0) for x in re.findall(r'0x[0-9a-fA-F]+|\d+', body))
if len(data) != 1024:
    sys.exit('%s: %d bytes, not 1024' % (src, len(data)))
out = sys.argv[2] if len(sys.argv) > 2 else os.path.join(os.path.dirname(os.path.abspath(__file__)), 'neo-kernel.bin')
open(out, 'wb').write(data)
print('%s: 1024 bytes from %s' % (out, src))
