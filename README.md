# Tali Forth 2 for the Neo6502

This fork of [Tali Forth 2](https://github.com/SamCoVT/TaliForth2) runs on
the Olimex **Neo6502** and **Neo6502kbd**. It is a `.neo` program started
from Neo6502 BASIC, and adds:

- **`fload`** to load Forth source files from the USB stick or SD card
- **blocks** stored as files (`blk00001.fb`, ...), with Tali's block editor
- **words for the Neo6502 firmware API**: graphics, sprites, sound,
  files, joystick and mouse, and working `at-xy`, `page`, `key?` and `ms`
- **WiFi** through an ESP32 running ESP-AT on the **USB port** (UEXT stays
  free): web pages, TCP, and `fetch` to download files to the Neo6502
- **start-up files**: the firmware runs `autoexec.neo`, Tali loads `autoexec.fs`
- examples: the **Game of Life** (in Forth, and with a 65C02 assembler
  core), the rest of the firmware API, a converter from files to blocks

Tali is loaded at the top of memory, leaving about 38 KB for your words.

## Getting started

Download from the [releases](https://github.com/beniacm/TaliForth2/releases):

| File | What it is |
|------|------------|
| `taliforth-neo6502.neo` | Tali Forth 2 |
| `*.fs` | the examples: `life.fs`, `wifi.fs`, `neo-more.fs`, `fs2blk.fs`, `fload.fs`, `autoexec.fs` |
| `neo6502-firmware-usbserial-usb.uf2`, `...-sd.uf2` | Neo6502 firmware with USB serial adapters (for WiFi), `autoexec.neo` and no start-up beep (USB-stick or SD-card storage) |
| `esp-at-v4.1.1.0-esp32-uart0.bin` | ESP-AT for a 4 MB ESP32 with its commands on the USB port, needed only for WiFi |
| `serve.py` | a file server for your PC, for `fetch` |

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

The full instructions, the API words and the WiFi words are in
[examples/neo6502/README.md](examples/neo6502/README.md); setting up an ESP32
board (NodeMCU etc.) as the WiFi adapter is in
[examples/neo6502/ESP32-WIFI.md](examples/neo6502/ESP32-WIFI.md). To build it
yourself: `make taliforth-neo6502.neo` (Python 3, GNU make, 64tass). The
Neo6502 code is in `platform/neo6502/`, and the firmware with USB serial
support is at
[beniacm/neo6502-firmware](https://github.com/beniacm/neo6502-firmware/tree/usb-serial).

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
