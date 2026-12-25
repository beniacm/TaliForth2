# Tali Forth 2 for the Neo6502

This fork of [Tali Forth 2](https://github.com/SamCoVT/TaliForth2) runs on
the Olimex **Neo6502** and **Neo6502kbd**. It is a `.neo` program started
from NeoBASIC. With it a game can be written, drawn, built, debugged and
saved as an app on the board itself, without a PC. Each line below links
to its details in [examples/neo6502/README.md](examples/neo6502/README.md).

- [**Editor**](examples/neo6502/README.md#making-a-game-on-the-neo6502): 80 columns, vi commands; runs a line, a block or the whole file (Esc R) without leaving it.
- [**`help name`**](examples/neo6502/README.md#help-on-the-neo6502) on the board, read from the stick: 872 entries for 831 names; Esc H in the editor.
- [**`locate` and `where`**](examples/neo6502/README.md#finding-a-word-in-the-files): the lines of the `.fs` files that define or use a word; a key opens the editor there.
- [**`save-app`**](examples/neo6502/README.md#making-a-standalone-app): a game as one standalone `.neo`, without the Forth system. It ends in a reset, a restart or NeoBASIC; `hdmi` sends its sound to the monitor.
- [**`opt:`**](examples/neo6502/README.md#making-a-game-on-the-neo6502) in place of `:` compiles a word to fast 65C02 code, with `for ... next` on a byte index. The kernel's own `:` now also folds a number or a variable into the operator after it.
- [**`code ... end-code`**](examples/neo6502/README.md#code-words-code--end-code): words in 65C02 assembler with branches by name (`if, else, then, begin, until, while, repeat,`), routines and data whose names cost no memory once the file is loaded (with `neo-min.fs`).
- [**Debugging**](examples/neo6502/README.md#debugging): `bt` (the calls at the last error), `break-at`, `debug` (a word a step at a time), `timeit` and `profile`.
- [**WiFi**](examples/neo6502/README.md#wifi-an-esp32-on-the-usb-port) through an ESP32 on the USB port: `fetch` a file, [`update`](examples/neo6502/README.md#keeping-the-files-up-to-date) the stick to this branch's files, [the Forth console from a PC](examples/neo6502/README.md#the-console-from-your-pc). WiFi and the remote console are 65C02 code now: 5.0 KB in memory instead of 8.7 KB.
- [**Two kernels**](examples/neo6502/README.md#what-you-need): the full one, and a lean one without `ed`, blocks, `environment?` and the built-in `see`, which leaves more memory for a game.
- [**Tests**](examples/neo6502/README.md#testing-on-the-pc): one command, `examples/neo6502/tests/run.sh`, builds both kernels and runs 32 checks on the emulator, unattended, in about 30 minutes: Tali's own test suite on both kernels, the start-up and its image, the editor and the tools, WiFi with a stand-in ESP32, `update`, `save-app` (with the memory it had to spare) and the apps it makes, started and checked on the screen.
- [**Firmware**](#firmware) from the fork: a 128 KB store for video and graphics beside the 6502's full 64 KB, where the editor keeps its code and programs keep data ([`store.fs`](examples/neo6502/README.md#the-firmwares-store)); a start that restarts itself when USB fails and records why.
- From the first release on: `fload`, blocks stored as files, words for the firmware API (graphics, sprites, sound, files, joystick, mouse), `autoexec.fs`.

All of it is in release
[neo6502-v1.8.1](https://github.com/beniacm/TaliForth2/releases/tag/neo6502-v1.8.1),
with both kernels, the files for the stick and the firmware: see
[Getting started](#getting-started).

## Measured

| | figure | where |
|---|---|---|
| lean kernel | 18891 bytes, from $AF00; 42752 bytes free at the start, with the name cache (`find-name` remembers where it found a name) and without seven rarely used words (`hexstore` `execute-parsing` `evaluate*` `havekey` `root-wordlist` `bell` `sliteral`, in the full kernel only); 18953 before (19231 and 42496 before the faster name search) | emulator |
| full kernel | 23311 bytes, from $9E00; 37376 bytes free at the start (23065 and 37632 before the name cache) | emulator |
| free after the game start-up (`autoexec-dev.fs`), with WiFi and the remote console | 23951 bytes with WiFi and the remote console in code (the shooter's three files then load in 11.0 s, a restart until the remote answers takes about 20 s); 20344 bytes before that, with the list walks in code; 20442 bytes with the name cache kernel (20418 after a restart); 20565 bytes with the faster 80-column console (20746 before it); the backspace fix and the assembler scroll take 173 and 135 bytes more, the remote's wrapper about 8 (emulator) | board |
| the same in the emulator, with WiFi and the remote; without WiFi | 23891 bytes with WiFi and the remote in code (`wifi.fs` 2361 bytes resident, `remote.fs` 2679; 4738 and 3945 before); 28993 bytes (20260 before them; 20358 and 29091 before the list walks in code, 29117 before the name cache) | emulator |
| the game start-up's 65C02 time from `dev.img` (WiFi and the remote on) | 11.0 s (7.4 s before WiFi was written in code: the assembler at the start) | emulator |
| compiling: the shooter's three files loaded (`ticks` around the three `fload`s); the dev start-up on an empty stick (it makes `dev.img` and the overlays) | 11.8 to 11.9 s with the name cache (17.1 to 17.4 s before it, 21.6 s before the faster name search); a restart until the remote answers: about 150 s on an empty stick (`dev.img` and all 27 overlays made; 155 s before the list walks in code, 193 s before the name cache), about 19 s with them there (21 s). FLOAD reading 255 bytes and seeking back for each line was tried and dropped: on the board it took 21.4 s and 193 s, as a File Read and a File Seek a line cost more than reading a byte at a time from the firmware's sector buffer | the board, WiFi and the remote on |
| the same in the emulator, 65C02 time: the shooter's three files; the dev start-up on an empty stick | 11.3 s and 89 s with the name cache (16.7 s and 144 s before it) | emulator |
| the 80-column console (`con80.fs`): a character; a new line at the bottom, with the scroll; 100 lines listed; `words` | 275 cycles (6633 before 403fabc); 1853 cycles (was 12889); 216 ms (4791 before 403fabc, 338 before the assembler scroll); 173 ms (3998, 246) | emulator |
| the same with the remote's output wrapper (`remote.fs`): a character; 100 lines listed | 383 cycles (was 812); 258 ms (was 575) | emulator |
| the same with the remote console on: 400 characters; `words` | 0.09 s (was 0.44 s); 0.74 s (0.23 s with the name cache kernel) | board |
| `:` words, the kernel before the folding and the lean kernel now, 100 × 1000 passes (`examples/neo6502/phbench.fs`): `x @ 5 + y !  1 x +!` | 4.51 s, 1.63 s | board |
| the same for an actor's move (three variables moved and tested) | 11.88 s, 6.47 s | board |
| the same for `x @ 15 and 3 or y !  x @ 1+ x !` | 6.12 s, 2.17 s | board |
| `opt:` against `:` with Tali's inlining, `opt-bench.fs`, 20000 passes (before the kernel's folding) | 2 to 9 times as fast; `x @ 3 + 7 and y !  1 x +!`: 1.42 s, 0.18 s | board |
| apps made by `save-app` | `ball.neo` 10133 bytes, `stars.neo` (the shooter) 22372 bytes, saved without a run first (30589 after a run: its star maps) | board |
| the same with the two-part `save-app` of now | `ball.neo` 10077 bytes after a run, `stars.neo` 22037 bytes (22071 with `hdmi`, 30261 with `hdmi` after a run); 2.5 KB and 7.9 KB to spare in its two parts | emulator |
| `timeit` on a small test word | 1280 cycles, 179 µs | board |
| the editor while it is open, with the store firmware | 2400 bytes of Forth's memory | board |
| free beside the open editor, with the shooter and WiFi loaded, store firmware | 9.2 KB | board |
| the store of the store firmware | 131072 bytes, as the firmware reports it | board |
| `store-demo.fs` on the store firmware | four rooms from 126976, all three steps right; `help topic store` and `help store-move` print | board |
| `help dup` | 0.49 s (1.07 s before the word list walks were 65C02 code) | board |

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

**The store is new in v1.8's firmware.** The
[unified-memory firmware](https://github.com/beniacm/neo6502-firmware/tree/usb-serial#readme)
puts the video RAM and the graphics objects in one 128 KB store outside
the 6502's 64 KB and adds calls that copy and swap between the two. On
the board it reports a store of 131072 bytes and passes its store test.
The editor keeps its 17 KB image there and swaps it in only while its
own code runs: 2400 bytes of Forth's memory while it is open, measured
on the board. With the firmware of v1.7 the editor stays in Forth's
memory while it is open, and it does not fit beside the shooter with
WiFi loaded. Releases from v1.8 on have the newer firmware's image.

The same firmware watches its own start. If the USB side fails after a
restart (a game's Esc ending, `reboot`), the board restarts itself and
keeps a record of where it stopped; on the board 36 of 36 soft restarts
in a row came back to Forth with the stick, the keyboard and WiFi. The
firmware's README has the details and what is not yet proven.

## Getting started

The release is
[neo6502-v1.8.1](https://github.com/beniacm/TaliForth2/releases/tag/neo6502-v1.8.1)
(25 December 2026):

| File | What it is |
|------|------------|
| `taliforth-neo6502-lean.neo` | the lean kernel, for making a game |
| `taliforth-neo6502.neo` | the full kernel, with `ed`, blocks and `see` built in |
| `neo6502-firmware-usb.uf2`, `...-usb-trace.uf2` | the fork's firmware described above, for USB-stick storage; the second writes a mark on the boot screen for each step of the start |
| `autoexec-dev.fs` | the start-up for making a game |
| the other `.fs` files, `help.txt`, `help.idx`, `files.txt` | the tools, the editor, the game words and the examples; what `update` keeps current |
| `esp-at-v4.1.1.0-esp32-uart0.bin` | ESP-AT for a 4 MB ESP32 with its commands on the USB port, needed only for WiFi |
| `serve.py`, `neowifi.py` | a file server for your PC, for `fetch`; the PC's side of the remote console |

**To try it:** copy `taliforth-neo6502.neo` and the `.fs` files to the USB
stick, and at the BASIC prompt type:

```
load "taliforth-neo6502.neo"
```

Then, for example:

```
fload life.fs   life-asm
```

**For making a game:** flash the firmware (hold BOOT while connecting the
board to a PC, copy the `.uf2` to the `RPI-RP2` drive), copy all the
files to the stick, the lean kernel as `autoexec.neo` and
`autoexec-dev.fs` as `autoexec.fs`. The first start compiles the tools
and takes several minutes; later starts load them. Hold Esc at the start
for BASIC.

To build the kernels from this branch (Python 3, GNU make, 64tass):

```
make taliforth-neo6502.neo
make taliforth-neo6502-lean.neo VARIANT=lean
```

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
