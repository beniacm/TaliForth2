#!/usr/bin/env python3

# Wrap a raw 65C02 binary in a Neo6502 ".neo" executable so it can be
# loaded and started directly from the Neo6502 / Neo6502kbd firmware,
# like the taliforth.neo published by Olimex.
#
# The .neo format is a header followed by one or more load blocks:
#
#   $03 'N' 'E' 'O'       magic
#   major, minor          minimum firmware version (0, 0)
#   exec address          16-bit little endian
#   control               bit 7 set if another load block follows
#   load address          16-bit little endian
#   size                  16-bit little endian
#   comment               ASCIIZ string
#   data                  <size> bytes
#
# This tool writes a single load block whose load and exec address are the
# same.  The address is given with --addr, or taken from the kernel_init
# label in the VICE label map that 64tass writes (--labels).
#
# Usage:
#   python3 tools/bin2neo.py --labels platform/neo6502/neo6502-labelmap.txt \
#       taliforth-neo6502.bin taliforth-neo6502.neo
#   python3 tools/bin2neo.py --addr 0x8000 taliforth-neo6502.bin taliforth.neo

import argparse
import os
import struct
import sys


def label_address(labelmap, label):
    """Find a label in a VICE label file ("al 8000 .kernel_init")."""
    with open(labelmap) as f:
        for line in f:
            parts = line.split()
            if len(parts) == 3 and parts[0] == 'al' and parts[2] == '.' + label:
                return int(parts[1], 16)
    sys.exit(f"bin2neo: label {label} not found in {labelmap}")


def main():
    parser = argparse.ArgumentParser(description='Wrap a binary as a Neo6502 .neo executable')
    parser.add_argument('input', help='raw binary from 64tass --nostart')
    parser.add_argument('output', help='.neo file to write')
    where = parser.add_mutually_exclusive_group(required=True)
    where.add_argument('-a', '--addr', type=lambda s: int(s, 0),
                       help='load and exec address, e.g. 0x8000')
    where.add_argument('-l', '--labels',
                       help='VICE label map to take the kernel_init address from')
    parser.add_argument('-c', '--comment',
                        help='comment stored in the header (default: input file name)')
    args = parser.parse_args()

    addr = args.addr if args.labels is None else label_address(args.labels, 'kernel_init')
    with open(args.input, 'rb') as f:
        data = f.read()
    if not 0 <= addr <= 0xffff or addr + len(data) > 0x10000:
        sys.exit(f"bin2neo: {len(data)} bytes at ${addr:04X} does not fit in 64K")

    comment = args.comment if args.comment is not None else os.path.basename(args.input)
    header = b'\x03NEO' + bytes([0, 0])
    header += struct.pack('<HB', addr, 0)
    header += struct.pack('<HH', addr, len(data))
    header += comment.encode('ascii') + b'\0'

    with open(args.output, 'wb') as f:
        f.write(header + data)
    print(f"{args.output}: {len(data)} bytes, load/exec ${addr:04X}")


if __name__ == '__main__':
    main()
