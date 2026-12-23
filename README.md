# Tali Forth 2 for the Neo6502

This fork of [Tali Forth 2](https://github.com/SamCoVT/TaliForth2) runs on
the Olimex **Neo6502** and **Neo6502kbd**. It is a `.neo` program started
from NeoBASIC. With it a game can be written, drawn, built, debugged and
saved as an app on the board itself, without a PC. Each line below links
to its details in [examples/neo6502/README.md](examples/neo6502/README.md).

- [**Editor**](examples/neo6502/README.md#making-a-game-on-the-neo6502): 80 columns, vi commands; runs a line, a block or the whole file (Esc R) without leaving it.
- [**`help name`**](examples/neo6502/README.md#help-on-the-neo6502) on the board, read from the stick: 899 entries for 855 names; Esc H in the editor.
- [**`locate` and `where`**](examples/neo6502/README.md#finding-a-word-in-the-files): the lines of the `.fs` files that define or use a word; a key opens the editor there.
- [**`save-app`**](examples/neo6502/README.md#making-a-standalone-app): a game as one standalone `.neo`, without the Forth system. It ends in a reset, a restart or NeoBASIC; `hdmi` sends its sound to the monitor.
- [**`opt:`**](examples/neo6502/README.md#making-a-game-on-the-neo6502) in place of `:` compiles a word to fast 65C02 code, with `for ... next` on a byte index. The kernel's own `:` now also folds a number or a variable into the operator after it.
- [**Debugging**](examples/neo6502/README.md#debugging): `bt` (the calls at the last error), `break-at`, `debug` (a word a step at a time), `timeit` and `profile`.
- [**WiFi**](examples/neo6502/README.md#wifi-an-esp32-on-the-usb-port) through an ESP32 on the USB port: `fetch` a file, [`update`](examples/neo6502/README.md#keeping-the-files-up-to-date) the stick to this branch's files, [the Forth console from a PC](examples/neo6502/README.md#the-console-from-your-pc).
- [**Two kernels**](examples/neo6502/README.md#what-you-need): the full one, and a lean one without `ed`, blocks and the built-in `see`, which leaves more memory for a game.
- From the first release on: `fload`, blocks stored as files, words for the firmware API (graphics, sprites, sound, files, joystick, mouse), `autoexec.fs`.

The last release has `fload`, blocks, the API words, WiFi with `fetch`
and the remote console, the game words, the shooter and the first
editor. The rest is newer and is in this branch: see
[Getting started](#getting-started).

## Measured

| | figure | where |
|---|---|---|
| lean kernel | 19231 bytes; 42496 bytes free at the start | emulator |
| full kernel | 23038 bytes; 37632 bytes free at the start | emulator |
| free after the game start-up (`autoexec-dev.fs`), with WiFi and the remote console | 20746 bytes (newest lean kernel) | board |
| the same without WiFi | 29420 bytes | emulator |
| `:` words, the kernel before the folding and the lean kernel now, 100 × 1000 passes (`examples/neo6502/phbench.fs`): `x @ 5 + y !  1 x +!` | 4.51 s, 1.63 s | board |
| the same for an actor's move (three variables moved and tested) | 11.88 s, 6.47 s | board |
| the same for `x @ 15 and 3 or y !  x @ 1+ x !` | 6.12 s, 2.17 s | board |
| `opt:` against `:` with Tali's inlining, `opt-bench.fs`, 20000 passes (before the kernel's folding) | 2 to 9 times as fast; `x @ 3 + 7 and y !  1 x +!`: 1.42 s, 0.18 s | board |
| apps made by `save-app` | `ball.neo` 10133 bytes, `stars.neo` (the shooter) 22372 bytes, saved without a run first (30589 after a run: its star maps) | board |
| `timeit` on a small test word | 1280 cycles, 179 µs | board |
| the editor while it is open, with the store firmware | 2.4 KB of Forth's memory | emulator |
| free beside the open editor, with the shooter and WiFi loaded, store firmware | 9.2 KB | board |
| the store of the store firmware | 131072 bytes, as the firmware reports it | board |

## Firmware

The editor, the game words, WiFi and `timeit` need the fork's firmware,
[beniacm/neo6502-firmware, branch usb-serial](https://github.com/beniacm/neo6502-firmware/tree/usb-serial),
which is in the release. It adds USB serial adapters (for WiFi),
`autoexec.neo`, the screen modes 7, 8 and 9 (mode 8: the editor's 80x60
text; mode 9: tile layers, objects and a copper list, for `layers.fs` and
the game words), eight sound voices and HDMI sound, a frame interrupt,
the cycle counter that `timeit` reads, and the
[PC link](https://github.com/beniacm/neo6502-firmware/tree/usb-serial/pclink):
with the USB port plugged into a PC, the PC types keys, takes screenshots,
serves a disk image as the stick and flashes the board.

**The store needs a newer firmware that is not released yet.** The fork's
unified-memory firmware puts the video RAM and the graphics objects in one
128 KB store outside the 6502's 64 KB; on the board it reports a store of
131072 bytes. The editor keeps its 17 KB image there and swaps it in
only while its own code runs. This is proven on the emulator; the first
board figures are in the table, more board measurements are under way.
With the released firmware the editor stays in Forth's memory while it
is open, and it does not fit beside the shooter with WiFi loaded.

## Getting started

The last release is
[neo6502-v1.7](https://github.com/beniacm/TaliForth2/releases/tag/neo6502-v1.7)
(18 December 2026):

| File | What it is |
|------|------------|
| `taliforth-neo6502.neo` | Tali Forth 2, the full kernel of that day |
| `*.fs` | the examples of that day: `life.fs`, `wifi.fs`, `remote.fs`, `neo-more.fs`, `neo-min.fs`, `layers.fs`, `game.fs`, `sound.fs`, `stars.fs`, `city.fs`, the first `edit.fs` and `pixels.fs`, `fs2blk.fs`, `fload.fs`, `autoexec.fs` and more |
| `neo6502-firmware-usbserial-usb.uf2`, `...-sd.uf2` | the fork's firmware described above (USB-stick or SD-card storage) |
| `esp-at-v4.1.1.0-esp32-uart0.bin` | ESP-AT for a 4 MB ESP32 with its commands on the USB port, needed only for WiFi |
| `serve.py`, `neowifi.py` | a file server for your PC, for `fetch`; the PC's side of the remote console |

Copy `taliforth-neo6502.neo` and the `.fs` files to the USB stick, and at
the BASIC prompt type:

```
load "taliforth-neo6502.neo"
```

Then, for example:

```
fload life.fs   life-asm
```

To start Tali at power-on, name it `autoexec.neo` (needs the firmware from
the release; hold Esc during reset for BASIC). Tali itself loads
`autoexec.fs` at start-up, if there is one, e.g. with `fload wifi.fs` in it.

**The newer work is in this branch until a new release is made.** Build
the kernels (Python 3, GNU make, 64tass):

```
make taliforth-neo6502.neo
make taliforth-neo6502-lean.neo VARIANT=lean
```

and copy the files of `examples/neo6502/` to the stick. For making a game,
copy `autoexec-dev.fs` as `autoexec.fs` and the lean kernel as
`autoexec.neo`; the first start takes two minutes, as it compiles the
tools.

The full instructions, the API words and the WiFi words are in
[examples/neo6502/README.md](examples/neo6502/README.md); setting up an ESP32
board (NodeMCU etc.) as the WiFi adapter is in
[examples/neo6502/ESP32-WIFI.md](examples/neo6502/ESP32-WIFI.md). The
Neo6502 code is in `platform/neo6502/`.

The original Tali Forth 2 README follows.

---

# Tali Forth 2 for the 65c02  
Scot W. Stevenson <scot.stevenson@gmail.com>  
Sam Colwell
Patrick Surry
First version: (Tali Forth 1 ) 19. Jan 2014  
This version: (Version 1.1 ) 06. Apr 2024

## Dude, I am the very model of a Salarian scientist, just let me start!

Run `py65mon -m 65c02 -r taliforth-py65mon.bin` from this directory.


## Introduction

Tali Forth 2 is a subroutine threaded code (STC) implementation of an ANS-based
Forth for the 65c02 8-bit MPU. The aim is to provide a modern Forth that is easy
to get started with and can be ported to individial hardware projects,
especially Single Board Computers (SBC), with little effort. It is free --
released in the public domain -- but with absolutely _no warranty_ of any kind.
Use at your own risk! (See `COPYING.txt` for details.) Tali Forth 2 is hosted at
GitHub. You can find the most current version at
[https://github.com/SamCoVT/TaliForth2](https://github.com/SamCoVT/TaliForth2).


## A little more detail please

Tali Forth 2 aims to be, roughly in order of priority: 

- **Easy to try.** Download the source -- or even just the binary
  `taliforth-py65mon.bin` -- and run the emulator with `py65mon -m 65c02 -r
  taliforth-py65mon.bin` to get it running. This lets you experiment with a
  working 8-bit Forth for the 65c02 without any special configuration. This
  includes things like block wordset.

- **Simple**. The simple subroutine-threaded (STC) design and excessively
  commented source code give hobbyists the chance to study a working Forth at
  the lowest level. Separate documentation - including a manual with more than
  100 pages - in the `docs` folder discusses specific topics and offers
  tutorials. The aim is to make it easy to port Tali Forth 2 to various 65c02
  hardware projects. 

- **Specific**. Many Forths available are "general" implementations with a small
  core adapted to the target processor. Tali Forth 2 was written as a "bare
  metal Forth" for the 65c02 8-bit MPU and that MPU only, with its strengths and
  limitations in mind. 

- **Standardized**. Most Forths available for the 65c02 are based on ancient,
  outdated templates such as FIG Forth. Learning Forth with them is like trying
  to learn modern English by reading Chaucer. Tali Forth (mostly) follows the
  current ANS Standard, and ensures this by passing an enhanced test suite.
  
The functional reference for Tali is GNU Forth (Gforth,
[https://www.gnu.org/software/gforth/](https://www.gnu.org/software/gforth/)).
Programs written for Tali should run on Gforth or have a very good reason not
to. Also, may Gforth words were adapted for Tali, especially when they make the
code simpler (like `FIND-NAME` or `BOUNDS`). 

The first Tali Forth was my first Forth ever. It is hosted at
[https://github.com/scotws/TaliForth](https://github.com/scotws/TaliForth) and
is superceded by this version. The second version was strongly influenced by
what I learned writing Liara Forth for the 65816. Liara and Tali 2 share large
parts of their internal logic. 


## Seriously super lots more detail 

See `docs\manual.html` for the Tali Forth manual, which covers the installation,
setup, tutorials, and internal structure. The central discussion forum is
[http://forum.6502.org/viewtopic.php?f=9&t=2926](http://forum.6502.org/viewtopic.php?f=9&t=2926)
at 6502.org.
