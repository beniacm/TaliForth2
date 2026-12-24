# Tali Forth 2 on the Neo6502

Tali Forth 2 for the Olimex Neo6502 and Neo6502kbd, as a `.neo` program
loaded from BASIC. Besides Forth itself this build has `fload` for
source files, blocks stored as files, words for the Neo6502 firmware API
(graphics, sprites, sound, files, ...) and WiFi through an ESP32 on the
USB port. The examples:

| File        | What it is                                                   |
|-------------|--------------------------------------------------------------|
| `life.fs`   | Conway's Game of Life: `life` (all Forth) and `life-asm`     |
| `wifi.fs`   | WiFi with an ESP32 (see below)                               |
| `wifi-up.fs` | its words for joining and starting: an overlay with `neo-min.fs` |
| `fetch.fs`  | its downloads: `fetch`, `get`, `files`, `http-get`           |
| `wifi-more.fs` | its rarer words: scan, ping, `wload`, TCP and telnet     |
| `neo-more.fs` | the less common firmware API words (see below)           |
| `bounce.fs` | bouncing balls: sprites drawn in Forth (needs `neo-more.fs`)  |
| `store.fs`, `store-demo.fs` | the firmware's store (128 KB beside the 6502's 64 KB) from Forth, and an example |
| `gradient.fs` | palette demos: a scrolling rainbow and all 256 colours at once |
| `layers.fs` | tile layers, objects and a copper list: screen mode 9 (see "Making a game") |
| `game.fs`   | game words: actors (moved by words made with `opt:`), pad, pictures in the source |
| `sound.fs`  | notes and songs on the eight voices                           |
| `art.fs`    | the words that pictures, colours, instruments and songs are written with: an art file loads them and drops them again |
| `stars.fs`  | a shooter made with them: stages, big ones, capsules, music (its rules) |
| `stars-art.fs`, `stars-big.fs` | its sounds, tunes, pictures and colours; its big ones |
| `stars-pilot.fs` | a pilot for it: the shooter plays itself               |
| `quarry.fs`, `quarry-art.fs` | falling stones for one or two players: endless, stages, a duel |
| `city.fs`   | a night city: two scrolling layers, 48 objects, a copper sky |
| `hires.fs`  | 80x60 text at 640x480: screen mode 7                         |
| `hrsplit.fs` | a split screen in mode 7, with the raster interrupt         |
| `m8board.fs`, `m9board.fs` | test screens for modes 8 and 9 on the board    |
| `edit.fs`   | a small IDE: a full screen editor (80 columns, screen mode 8) with the Forth console under it; an overlay that brings in the editor's image `ide.img` |
| `ide.fs`    | the editor itself, compiled into `ide.img` by `idemake.fs` (both are used by `edit.fs`) |
| `pixels.fs` | its picture editor, for the pictures in a source file: an overlay of its own (Esc P) |
| `etext.fs`  | the text in the video RAM, read, written and saved: a part of `edit.fs` and `pixels.fs` |
| `struct.fs`, `[if].fs` | Forth 2012 structures (`begin-structure field: cfield: +field end-structure`) and `[if] [else] [then]`, as overlays (see "Structures and [if]") |
| `bt.fs`, `break-at.fs`, `brk.fs`, `timeit.fs`, `profile.fs`, `debug.fs` | debugging: the backtrace of the last error, a stop in a word, how long a word takes, a word a step at a time (see "Debugging") |
| `syntax.fs` | colours for Forth in the editor                              |
| `opt.fs`    | `opt:` instead of `:` compiles a word to fast 65C02 code: an optimizing compiler as a load-time tool |
| `code.fs`   | `code ... end-code`: words in 65C02 assembler, with branches by name; an overlay with `neo-min.fs` (see "Code words") |
| `opt-bench.fs` | the same words compiled by `:` and by `opt:`, timed            |
| `game-bench.fs`, `stars-bench.fs`, `quarry-bench.fs` | what a frame of the game words and of the two games costs |
| `neo-min.fs` | the few API words of `neo-more.fs` that a game needs, tools and overlays |
| `ovlmake.fs`, `overlays.fs` | make an overlay; make those that are missing (see "Overlays") |
| `new.fs`, `skel.fs` | `new name` writes `name.fs`, a small game to start from |
| `dev-make.fs` | compiles the game words and saves them as the image `dev.img` |
| `ovl-new.fs` | (from `dev-make.fs`) the overlays deleted and made again when `dev.img` was made on another start-up |
| `see.fs`    | `see` with a disassembler, written in Forth, as an overlay   |
| `load-image.fs`, `save-image.fs` | save what is compiled as a file and load it again in a moment |
| `con80.fs`  | Forth's console with 80 x 60 characters: 400 characters in 0.09 s on the board, with the remote console on |
| `fs2blk.fs` | `fs>blocks`: copies a source file into blocks (see below)     |
| `fload.fs`  | `fload` to type in, for Tali builds without it built in     |
| `serve.py`  | a file server for your PC, for `fetch` in `wifi.fs`          |
| `remote.fs` | the Forth console from a PC over WiFi; `neowifi.py` is the PC's side |
| `neoview.py` | the Neo6502's screen in a browser, from an HDMI capture stick, with typing through `remote.fs` |
| `padtest.fs` | shows what the Neo6502 sees of USB game controllers         |
| `ESP32-WIFI.md` | setting up an ESP32 board as the WiFi adapter          |
| `autoexec.fs` | an example start-up file: loads `wifi.fs`, `remote.fs` and `neo-more.fs` |
| `save-app.fs`, `app.fs`, `app-basic.fs` | a program as a standalone `.neo` app; start one from Forth; make one end in BASIC (see "Making a standalone app") |
| `help.fs`, `help.txt`, `help.idx` | `help name`: the words' help, read from the storage (see "Help on the Neo6502") |
| `mkhelp.py`, `helpcheck.py` | make `help.txt` and `help.idx` on the PC; check them against the words on a Neo |
| `neokernel.py` | makes `neo-kernel.bin` for `app-basic` from the firmware's sources |
| `update.fs`, `files.txt`, `mkfiles.py` | `update`: fetches the files that have a newer version (see "Keeping the files up to date"); `files.txt` lists the checksums of every version, `mkfiles.py` makes it |
| `autoexec-dev.fs` | a start-up file for making a game: `neo-min.fs`, `con80.fs`, the overlays, the game words, `wifi.fs`, `remote.fs` |
| `tests/` | the regression run on the PC: `tests/run.sh` builds both kernels and checks the Forth side on the emulator (see "Testing on the PC") |

## What you need

- A Neo6502 or Neo6502kbd with a USB stick (or SD card) for storage.
- Tali Forth 2 as a `.neo` executable: `taliforth-neo6502.neo` from the
  [releases](https://github.com/beniacm/TaliForth2/releases), or build it
  from the top of this repository (needs Python 3, GNU make and 64tass):

  ```
  make taliforth-neo6502.neo
  ```
  For a game with its tools in memory there is a lean build,
  `taliforth-neo6502-lean.neo` (`make taliforth-neo6502-lean.neo
  VARIANT=lean`): without the line editor `ed`, the block words, the
  disassembler, `see`, `environment?` and seven rarely used words
  (`hexstore` `execute-parsing` `evaluate*` `havekey` `root-wordlist`
  `bell` `sliteral`) it leaves 5.4 KB more for your program (42.8 KB
  instead of 37.4 KB at the start). Everything in "Making a game" runs
  on it, and `see` comes back from a file when it is used (`see.fs`);
  `fs2blk.fs` and the block words below need the full build.
  Both kernels remember where `find-name` last found a name (64 names),
  which makes compiling faster. On the board, with WiFi and the remote
  on, the shooter's three files load in 11.8 to 11.9 s (17.1 to 17.4 s
  without it); a restart until the remote answers takes about 155 s on
  an empty stick, where it makes `dev.img` and the 27 overlays (193 s
  without it), and about 19 s with them there (21 s).
- For WiFi only: an ESP32 board and the Neo6502 firmware with USB serial
  support, also in the releases (see "WiFi" below).

## Starting up by itself

**`autoexec.fs`**: when Tali starts, it loads the file `autoexec.fs` from
the storage if there is one, so you can put your start-up words there,
e.g. `fload wifi.fs`. If there is no such file, nothing happens. To
make one on the Neo6502:

```
s" fload wifi.fs" s" autoexec.fs" file-save .
```

**`autoexec.neo`**: with the Neo6502 firmware from the
[releases](https://github.com/beniacm/TaliForth2/releases), the Neo6502
runs `autoexec.neo` from the storage at power-on or reset, instead of
going straight to BASIC. Copy `taliforth-neo6502.neo` to `autoexec.neo`
and the Neo6502 starts in Tali Forth (and `autoexec.fs`). Hold **Esc**
during reset to start BASIC instead; `bye` in Tali also starts BASIC.
This firmware also leaves out the beep at start-up.

## Game of Life

Conway's Game of Life in Forth, with an optional 65C02 assembler core.
The world fills the text screen (52 x 29 cells on the default 53 x 30
console) and wraps around at the edges.

### Running it

1. Copy `taliforth-neo6502.neo` and `life.fs` to the root of the USB stick
   and plug it into the Neo6502.

2. At the Neo6502 BASIC prompt, start Tali Forth:

   ```
   load "taliforth-neo6502.neo"
   ```

   The file loads near the top of memory (at `$A100` for the current
   build) and starts by itself, leaving about 38 KB for your Forth words.

3. Load the game:

   ```
   fload life.fs
   ```

   It prints `Life loaded: type  life  or  life-asm`.

   `fload` is a native word in `taliforth-neo6502.neo` built from this
   repository (see `platform/neo6502/platform_words.asm`, about 330 bytes).
   `life.fs` needs this build, because it also uses the built-in API
   words (see below). For your own files on another Tali build without
   `fload`, you can type in the loader from `fload.fs`. The comment lines
   can be left out; the rest is:

   ```
   hex
   : wait ( -- ) begin ff00 c@ 0= until ;
   : neo ( fn group -- ) swap ff01 c! ff00 c! wait ;
   create lbuf 100 allot  variable ch
   : getc ( -- c true | false )
     wait 1 ff04 c! ch ff05 ! 1 ff07 ! 8 3 neo  ff02 c@ 0= ff07 @ and if ch c@ true else false then ;
   : getline ( -- u more? )
     0 begin getc while dup 0a = if drop true exit then
     dup 0d = if drop else over 0ff < if over lbuf + c! 1+ else drop then then repeat false ;
   : fload ( "name" -- )
     wait 0ff ff04 c! 5 3 neo  parse-name dup lbuf c! lbuf 1+ swap move
     1 ff04 c! lbuf ff05 ! 0 ff07 c! 4 3 neo  ff02 c@ if ." can't open" exit then
     begin getline >r lbuf swap evaluate r> 0= until  wait 1 ff04 c! 5 3 neo ;
   decimal
   ```

   Each line should answer `compiled` or `ok`.

4. Start it:

   ```
   life
   ```

   or the much faster version whose generation step is written in
   assembler:

   ```
   life-asm
   ```

### Trying it in the emulator

The Neo6502 emulator from
[neo6502-firmware](https://github.com/paulscottrobson/neo6502-firmware)
runs it the same way. Put `taliforth-neo6502.neo` and `life.fs` in a
folder, e.g. `storage`, and start Tali directly:

```
neo storage/taliforth-neo6502.neo path:storage keys
```

`path:` makes that folder the emulated USB stick. Without `keys` the
emulator closes when you press Esc; with it, Esc goes to the Neo6502 and
Ctrl+Esc closes the emulator. Then continue with step 3 above.

### Keys

| Key | Action                                  |
|-----|-----------------------------------------|
| R   | new random soup (about 30% alive)       |
| G   | Gosper glider gun                       |
| A   | acorn                                   |
| P   | R-pentomino                             |
| C   | clear the world                         |
| Q or Esc | quit back to the Forth prompt      |

The generation counter is on the bottom line. After quitting, type `life`
to start again with a new soup, or set up a world of your own and animate
it with `run`. Patterns are placed row by row, `O` for a live cell; for
example a glider at column 10, row 5:

```
clear-world  10 5 at-pattern  s" .O." row  s" ..O" row  s" OOO" row  run
```

## Writing code on the Neo6502: blocks

`taliforth-neo6502.neo` from this repository stores Forth blocks (1 KB
screens of 16 lines x 64 characters) as files on the USB stick, one file
per block: block 1 is `blk00001.fb`, block 1234 is `blk01234.fb`. A block
without a file reads as blank. All of Tali's block words and its block
editor work with them, and the blocks survive a power-off:

```
editor-wordlist >order       \ the editor words: o l el enter-screen erase-screen
1 list                       \ show block 1 and make it current
0 o                          \ overwrite line 0; type the new text at the prompt
l                            \ list the current block again
flush                        \ write changed blocks to the USB stick
1 load                       \ compile block 1  (2 5 thru  loads blocks 2-5)
```

To copy a source file into blocks, use `fs2blk.fs`:

```
fload fs2blk.fs
1 fs>blocks life.fs          \ prints: blocks 1 to 16   load with:  1 16 thru
-fs2blk                      \ forget the converter again
```

After that, `1 16 thru` loads Life from blocks, without `life.fs`. Each
source line becomes one block line (blank lines are skipped). Lines are
limited to 63 characters, because a block line has no line ending: long
comment lines are cut, long code lines lose their trailing `\` comment,
and a code line that is still too long is wrapped at a space and
reported, so check that it didn't split a string or a `( comment )`.

Block 0 can't be loaded; use it for comments. Block lines are 64
characters, so on the 53-column screen `list` wraps each line. The code
is in `platform/neo6502/platform_blocks.asm` (about 260 bytes).

## The Neo6502 API from Forth

This build of Tali has words for the Neo6502 firmware API built in. In
it, the standard words `at-xy`, `page` and `key?` work, and `ms` waits
using the firmware's 100 Hz timer (to the next 1/100 s). Strings are
Forth strings (`s" name.fs"`); `ior` is the firmware's error code, 0 when
all went well. Colours are palette numbers 0-15.

| Area | Words |
|------|-------|
| System | `ticks ( -- d )` 1/100 s since power-on, `frames ( -- d )`, `ms ( u -- )`, `key-down? ( keycode -- f )`, `mos ( c-addr u -- ior )` runs a `*` command |
| Console | `inkey ( -- char \| 0 )`, `cursor! ( x y -- )`, `cursor@ ( -- x y )`, `screen-size ( -- w h )`, `colours ( ink paper -- )`, `colours@ ( -- ink paper )`, `clear-region ( x1 y1 x2 y2 -- )`, `defchar ( row0 .. row6 char -- )` (char 192-255, leftmost pixel in bit 7) |
| Files | `dir`, `cd`, `mkdir`, `file-delete ( c-addr u -- ior )`, `file-rename ( c-addr1 u1 c-addr2 u2 -- ior )`, `file-load ( c-addr u addr -- ior )`, `file-save ( addr len c-addr u -- ior )` |
| Graphics (320x240) | `colour ( c -- )`, `solid ( f -- )`, `draw-size ( n -- )`, `draw-flip ( bits -- )`, `plot ( x y -- )`, `draw-line`, `rect`, `ellipse ( x1 y1 x2 y2 -- )`, `draw-text ( x y c-addr u -- )`, `image ( x y id -- )`, `pixel! ( c x y -- )`, `pixel@ ( x y -- c )`, `palette! ( r g b c -- )`, `palette@ ( c -- r g b )`, `palette-reset` |
| Sprites | `sprite ( x y image n -- )`, `sprite-set ( x y image flip anchor n -- )`, `sprite-hide ( n -- )`, `sprite@ ( n -- x y )`, `sprite-hit? ( n1 n2 distance -- f )`, `sprites-reset` |
| Input | `joy ( -- bits )` (keyboard or pad: Y X B A down up right left), `joy@ ( n -- bits )`, `joy-count`, `mouse ( -- x y buttons wheel )`, `mouse?`, `mouse-show ( f -- )`, `mouse-move ( x y -- )` |
| USB serial | `usb-serial? ( -- f )` adapter plugged in, `usb-id ( -- vid pid )`, `usb-emit ( c -- )`, `usb-key ( -- c )`, `usb-key? ( -- u )` bytes waiting, `usb-read ( addr u -- u' )` without waiting, `usb-type ( c-addr u -- ior )`, `usb-baud ( ud -- ior )`, `usb-lines ( bits -- ior )` (1 DTR, 2 RTS), `usb-clear` (needs the firmware from the releases) |
| Sound | `beep`, `tone ( Hz time channel -- )` (time in 1/100 s), `sound ( Hz time slide type volume channel -- )` (type 0 square, 1 noise; volume 0-100), `sfx ( effect channel -- )`, `sound? ( channel -- notes )`, `sound-reset` |
| Voices and songs | with `sound.fs`: `instrument:`, `note ( inst note -- )`, `voice-play`, `voice-off`, `voice!`, `song:`, `m"`, `play-song`, `stop-song`, `song-marker`, `sound-volume ( n -- n' )` (128 at the start, 255 asks); see "Making a game" |
| Where the sound goes | with `neo-min.fs` or `neo-more.fs` and the firmware that has HDMI sound: `hdmi-sound ( f -- f' )` (1 on, 0 off; off at the start, because a DVI-only monitor may lose the picture), `buzzer ( f -- f' )` (the board's own sound and the audio socket), `sound>hdmi` (the monitor only), `sound>buzzer` (as at the start) |
| Any call | `api ( i*x desc -- j*x )` runs a descriptor; see `neo-more.fs` |

For example:

```
page  3 colour  0 0 319 239 draw-line  1 solid  6 colour  100 60 220 180 ellipse
: wait-key ( -- c )   begin inkey ?dup until ;
440 50 0 tone   880 50 0 tone          \ two notes on channel 0
```

`fload neo-more.fs` adds the rest of the API: file channels
(`file-open`, `file-read`, `file-write`, `file-seek`, `file-close`, ...),
`cwd`, `file-copy`, `file-stat`, turtle graphics (`turtle`, `turn`,
`forward`), the UEXT connector (`gpio!`, `gpio@`, `gpio-mode`, `analog@`,
`i2c!`, `i2c@`, `spi-read`, `uart-baud`, `uart-emit`, `uart-key`, ...), the
blitter (`blit`, `blit-rect`, `blit-image`), the graphics RAM (`>gfx`,
`gfx>`, `gfx-header`), tilemaps, hotkeys and more,
each with its stack effect in the file. It also shows how to wrap any
other call with `api:`.

The words in the image are each a call of a small engine with a
descriptor of the parameters (about 15-20 bytes per word); all of it adds
about 1.7 KB to Tali. The code is in `platform/neo6502/platform_neoapi.asm`.

## WiFi: an ESP32 on the USB port

An ESP32 board (NodeMCU, DevKitC, ...) running Espressif's
[ESP-AT](https://github.com/espressif/esp-at) firmware is a WiFi modem
that takes text commands. Plugged into a USB port of the Neo6502 it
gives Tali WiFi, HTTP(S) and TCP, while UEXT stays free. `wifi.fs` does
the talking.

### Setting it up (once)

Step by step, with flashing from the browser, checking the ESP32 from a
PC and troubleshooting: [ESP32-WIFI.md](ESP32-WIFI.md). In short:

1. **Neo6502 firmware with USB serial support.** The standard firmware
   ignores USB serial adapters. Flash `neo6502-firmware-usbserial-usb.uf2`
   (storage on a USB stick) or `...-sd.uf2` (SD card) from the
   [releases](https://github.com/beniacm/TaliForth2/releases): hold the
   RP2040's BOOT button while connecting the Neo6502 to a PC by USB, so
   it shows up as a drive named `RPI-RP2`, and copy the `.uf2` file onto
   it. It is the upstream firmware plus USB serial adapters (CP210x,
   CH34x, FTDI, PL2303, CDC ACM), API group 14 and `autoexec.neo` (see
   "Starting up by itself"); the source is in
   [beniacm/neo6502-firmware](https://github.com/beniacm/neo6502-firmware/tree/usb-serial).
   To go back, flash an official firmware the same way.

2. **ESP-AT on the ESP32**, with its command port moved to the board's
   USB connection (UART0, 115200 baud). For an ESP32 with 4 MB of flash
   (ESP32-WROOM-32, ESP32-D0WD), the release has a ready image,
   `esp-at-v4.1.1.0-esp32-uart0.bin`. On a PC with Python:

   ```
   pip install esptool
   esptool --chip esp32 read-flash 0 0x400000 my-esp32-backup.bin
   esptool --chip esp32 write-flash 0x0 esp-at-v4.1.1.0-esp32-uart0.bin
   ```

   (Older esptool versions are run as `esptool.py`, with `read_flash` and
   `write_flash`.
   Some boards need BOOT held while esptool connects.) The first command
   keeps a copy of the old firmware; flash it back the same way at
   `0x0`. To make the image yourself, take `factory_WROOM-32.bin` from the
   ESP-AT v4.1.1.0 ESP32-WROOM-32 release and run ESP-AT's `at.py`:

   ```
   python at.py modify_bin --uart_num 0 --tx_pin 1 --rx_pin 3 \
     --cts_pin -1 --rts_pin -1 --baud 115200 \
     -in factory_WROOM-32.bin -o esp-at-v4.1.1.0-esp32-uart0.bin
   ```

3. Plug the ESP32 into the Neo6502's USB port. It takes its power from
   there; if it resets when joining a network, use a powered USB hub.

### Using it

```
fload wifi.fs                         \ connects, if it was joined before
s" my-network" s" password" wifi-join .   \ -1 = connected; remembered
s" http://example.com/" http-get .    \ prints the page; https works too
fetch life.fs                         \ downloads a file to the USB stick
```

The ESP32 keeps the network it last joined in its own flash and
reconnects at power-on, so after the first `wifi-join`, `fload wifi.fs`
connects by itself and prints the IP address. The words of `wifi.fs`:

| Word | What it does |
|------|--------------|
| `wifi-init ( -- f )` | checks the ESP32, station mode (done on loading) |
| `wifi-join ( c-addr1 u1 c-addr2 u2 -- f )` | joins network 1 with password 2, and remembers it |
| `wifi-state ( -- n )` | 0 idle, 1 no IP yet, 2 connected, 3 connecting, 4 lost |
| `wifi-wait ( seconds -- f )` | waits until connected |
| `wifi-ip` | shows the IP address |
| `tcp-send ( c-addr u -- f )` | sends on an open connection |

and the downloads, which are in `fetch.fs` (`wifi.fs` loads it):

| Word | What it does |
|------|--------------|
| `http-get ( c-addr u -- f )` | prints a web page; `data-sink` can send it elsewhere |
| `fetch <name>` | downloads a file from the file server, saves it under that name |
| `get <url>` | downloads any URL, saves it under the last part of the path |
| `server: <url>`, `server?` | sets (and keeps in `server.txt`) or shows the file server |
| `files` | lists the files that `serve.py` offers |

and the rarer ones, after `fload wifi-more.fs`:

| Word | What it does |
|------|--------------|
| `wifi-scan`, `wifi-quit` | lists networks, disconnects |
| `wifi-forget` | disconnects and no longer reconnects at power-on |
| `ping ( c-addr u -- )` | pings a host name or IP address |
| `wload <name>` or `wload <url>` | downloads a Forth source file and compiles it, without saving it |
| `telnet ( c-addr u port -- )` | a terminal on a TCP connection; Esc leaves |
| `tcp-open ( c-addr u port -- f )`, `tcp-poll ( cs -- )`, `tcp-close` | TCP from your own code; received data goes to `data-sink` (printed by default) |
| `at: <command>` | any AT command, e.g. `at: AT+GMR`, prints the answer |
| `esp-reset` | restarts the ESP32 (through RTS) |

`fetch` works with the memory that is free (1 KB is enough): it asks the
server for as much of the file as fits there, writes that to `fetch.tmp`
on the storage, asks for the next piece and so on. So a file can be
larger than the Neo6502's memory (up to 1 MB), and text and binary files
both work. `fetch.tmp` takes the file's name when all of it has come: a
download that fails leaves the old file as it was. The server has to
answer `Range` requests for this, as GitHub and `serve.py` do; from
another one only a file that fits the free memory comes.
The file server is preset to this repository's examples on GitHub, so
`fetch life.fs` or `fetch neo-more.fs` work anywhere. To fetch your own
files, run `serve.py` on your PC with them in a `files` folder next to
it, and point `wifi.fs` at it once:

```
python3 serve.py                      # on the PC: port 8000
server: http://192.168.1.10:8000/     \ on the Neo6502: your PC's address
files                                 \ what is there
fetch mygame.fs
```

To try `wifi.fs` in the emulator, connect the ESP32 to the PC and start
the emulator built from beniacm/neo6502-firmware with
`usbserial:/dev/ttyUSB0` (Linux or macOS).

There is no flow control from the Neo6502 to the ESP32: the firmware
buffers 2 KB, so a large page printed slowly can lose data, while
`fetch` keeps up. What takes and reads the bytes, and the remote
console's paths, are 65C02 code (`code ... end-code`, see "Code words").
With `neo-min.fs` loaded before it (as in `autoexec-dev.fs`) `wifi.fs`
keeps 2.4 KB in memory, its buffers included (one line of 256 bytes for
the commands and the answers, and 256 for what came from the ESP32),
and `remote.fs` 2.7 KB (with its 256 bytes for what the PC typed and 500
for what goes back): 5.0 KB for both, instead of 8.7 KB before. Their
inner words have no names then, and what is seldom used is an overlay:
`fetch.fs` (`fetch name` brings it in and takes it out again, see
"Overlays"; `overlay fetch` makes it and is also what `files`, `get`,
`server:` and `http-get` need before them) and `wifi-up.fs` (`wifi-init
wifi-join wifi-state wifi-wait wifi-ip wifi-start`: each brings it in,
runs and takes it out; so they are not for a word in an overlay or among
tools). With less than 0.8 KB free they say "No room". Without
`neo-min.fs` `wifi.fs` loads `code.fs`, `wifi-up.fs` and `fetch.fs` and
keeps them, about 7 KB with `remote.fs` and 0.7 KB more than before (the
assembler's names stay). `wifi-more.fs` takes 1.5 KB; `-wifi` and
`-wifi-more` remove them.

`wload` works like `fload`, but the file comes from the file server (or
any URL, when the name contains `://`) and is not saved. The file is
held at the top of free memory while it is compiled, so it can be up to
half or so of the free memory, depending on how much it compiles to; if
the dictionary grows into it, `wload` stops with "out of memory". A
file loaded with `wload` can `fload` others, but not `wload` them.

### The console from your PC

`remote.fs` lets a PC type on the Neo6502 and read what Forth writes,
over WiFi: useful when the Neo6502 is not next to you, or its USB port is
taken by a game controller. Load it after `wifi.fs` and name the PC once
(it is kept in `remote.txt`; from then on loading the file switches the
remote console on):

```
fload wifi.fs  fload remote.fs
remote: 192.168.1.10                  \ the PC that may control this Neo6502
```

On the PC, `neowifi.py` types a line and prints the answer:

```
python3 neowifi.py --ip 192.168.1.20 type "1 2 + ."     # the Neo6502's address
python3 neowifi.py run "fload life.fs"                   # waits for Forth's ok
python3 neowifi.py key esc
python3 neowifi.py pad "left a" 1                        # a game controller
```

The Neo6502's address is remembered after the first answer. The PC is
also one more game controller, the last one: `pad "left a" 1` holds left
and A for a second, `pad start` taps Start (names: `left right up down a
b x y 5 6 7 8 select start 11 12`, and `none`).

The keyboard works as before. Text reaches the PC when Forth waits for a
key (of a long text without a key wait, the first 500 characters). A
program that reads keys with `inkey`, or the controllers with `joy`,
`joy-count` and `joy@`, gets the PC's too, if it is loaded after
`remote.fs`. It is UDP, port 9000 on both sides, and only the PC
named is listened to; there is no password and nothing is encrypted, so
use it on your own network only. `remote-off` and `remote-on` switch it,
`remote-forget` deletes `remote.txt`. While it is on, `telnet` and
`tcp-open` do not work (the ESP32's connection is taken); `fetch`, `files`
and `wload` do. In `autoexec.fs` put WiFi and the remote console before
the rest, so that removing the rest (`-neo-more`) leaves them.

The link is opened again by itself when the ESP32 has restarted or was
off the network: the Neo6502 notices when the ESP32 says so, when a
text cannot be sent, or at the latest after 15 seconds at a key wait
(it sends the PC one zero byte then, which `neowifi.py` ignores).
`relinks @ .` shows how often that has happened.

**The screen in a browser.** With an HDMI capture stick on the PC (the
Neo6502's picture through an HDMI splitter, or the stick in place of the
monitor), `neoview.py` shows the screen on a web page, and what you type
on the page goes to the Forth console:

```
python3 neoview.py --bind 192.168.1.10:8771 --neo 192.168.1.20
```

Then open `http://192.168.1.10:8771/`. Text, Enter, Esc, the cursor
keys, Ctrl with a letter and pasted text are sent as `neowifi.py` sends
them; "game pad" on the page makes the arrows, Z X C V, Enter and Shift
a held game controller. It needs `ffmpeg` (and Pillow for the PNG
screenshot), opens the capture stick only while a page is open, and has
no password, like `remote.fs`: your own network only.

## Sprites and the graphics RAM

The firmware keeps sprite, tile and image graphics in a 32 KB graphics
RAM, normally loaded from a `.gfx` file. `neo-more.fs` can also fill it
from Forth, so a program can draw its own images:

```
fload neo-more.fs  fload bounce.fs  bounce     \ any key stops it
```

`bounce.fs` draws a ball in six colours, sets the header with
`gfx-header ( tiles sprites16 sprites32 -- ior )` and copies the images
with `>gfx ( addr offset u -- ior )`; then 12 sprites bounce around the
screen, moved once a frame. The layout: a 256-byte header, then the 16x16
tiles, the 16x16 sprites and the 32x32 sprites, 4 bits a pixel (left
pixel in the high nibble, colour 0 transparent), 128 bytes per 16x16
image and 512 per 32x32. Sprite image numbers count the 16x16 sprites
from 0, and the 32x32 ones from 64.

## The firmware's store

A firmware with the store (the fork's, from December 2026; API group 12,
functions 7 to 10) has 128 KB beside the 6502's 64 KB, which stays whole:
the video RAM (store addresses 0 to 76799), the graphics RAM (76800 to
109567) and 21504 bytes after them that only these calls reach (109568
up). `store.fs` has the words for it (`help topic store`):

```
fload store.fs
store?  .                     \ -1: the firmware has it
2 store-range d. d.           \ 131072 109568: the always free part
pad 125000. 64 >store         \ 64 bytes from PAD into the store
125000. pad 64 store>         \ and back
pad 125000. 64 store-swap     \ exchanged
125000. 126000. 64 store-move \ inside the store (the blitter)
```

| word | |
|---|---|
| `store? ( -- f )` | the firmware has the store |
| `store-range ( n -- d-start d-end )` | 0 all of it, 1 what is free after the loaded `.gfx`, 2 always free, 3 the video RAM the screen mode leaves |
| `>store ( addr d u -- )` | u bytes from addr to the store at d |
| `store> ( d addr u -- )` | u bytes from the store at d to addr |
| `store-swap ( addr d u -- )` | u bytes exchanged |
| `store-move ( d-from d-to u -- )` | inside the store; the two parts must not overlap |

Store addresses are double numbers. A range that leaves the store or the
6502's memory, or meets the firmware's control block ($FF00 up), is
refused with an abort and nothing changes. With an older firmware
`store?` is false and every other word aborts with "No store in this
firmware". The editor keeps its copy at the start of range 2: the size of
`ide.img` and 2 bytes more, about 17.1 KB of the 21 KB (109568 to about
126700), so about 4.3 KB at the end of range 2 are free beside it. A
program that writes over the editor's copy costs the next `edit` a load
from `ide.img`, nothing else, so use range 2 from its end. What is in the
store stays while the Neo runs, not through power off.

`store-demo.fs` keeps a game's four rooms of 1 KB in the last 4 KB of
range 2, beside the editor's copy, and has one at a time in Forth's
memory. When the editor's copy would reach the rooms (a larger
`ide.img`), it says so and writes nothing:

```
fload store.fs  fload store-demo.fs  store-demo
```

## Colours and the palette

Each screen pixel is a byte that picks one of 256 palette entries, and
`palette! ( r g b index -- )` sets an entry to any colour (stored as
RGB565, so 65536 possible). Normally the low 4 bits are the drawing
colour and the high 4 bits the sprite layer; `colour` writes all 8 bits,
so a program that uses no sprites can use all 256 entries. `gradient.fs`
shows it (any key stops each, and the normal palette comes back):

```
fload gradient.fs
gradient     \ 240 lines in 240 colours; only the palette changes after
swatches     \ a 16x16 grid of all 256 entries, the blue fading in and out
```

When no sprites, tiles or images are used, the graphics RAM is also a
32 KB store outside Tali's memory, for buffers or tables: `>gfx` copies
from RAM to it and `gfx> ( offset addr u -- ior )` back (offsets 0-32767;
a copy past the end gives an error instead).

## Making a game on the Neo6502

With the beniacm firmware that has the screen modes 7, 8 and 9, a game
can be written, drawn, built and played on the Neo6502 itself.

Copy `autoexec-dev.fs` to the storage as `autoexec.fs` (and the lean
Tali as `autoexec.neo`). The first start takes two minutes: it compiles
the tools into overlays and the game words into an image. Every later
start takes a minute, with WiFi. Then:

```
new ball                     \ writes ball.fs: a ball that bounces, the pad steers it
edit                         \ the editor, on that file
                             \ Esc R there: saves, builds and runs it
edit                         \ after the game: back at the line
run                          \ or build and run it again without the editor
```

`run name.fs` loads a file after it has taken the program out that the
same file left the last time (the word `-name`, when the file begins
with `marker -name`), and `run` alone does it for the last file. Three
things keep a mistake from being the end of the session:

- When Forth writes something while a game has the screen (an error,
  the prompt), the console takes the screen back first.
- Ctrl+C stops a game: `frame` asks for it. Your own loop can do the
  same with `?break`.
- `:` looks at the memory first, and says "Memory full" with less than
  1 KB left, instead of compiling over the end.

`true watch` does the last two for everything, a `begin again` too: the
firmware then interrupts the 6502 at every frame, and the handler looks
for Ctrl+C and at the memory. `false watch` switches it off.

The shooter:

```
fload stars-art.fs  fload stars-big.fs   \ how it looks and sounds
run stars.fs
stars
fload stars-pilot.fs  auto on stars      \ it plays itself
```

What fits: Tali has 37.4 KB for all of it, the lean build 42.8 KB. After
the start-up of `autoexec-dev.fs` 23.9 KB are free (in the emulator):
`neo-min.fs` and the 80 column console take 5.0 KB, `layers.fs`,
`game.fs` and `sound.fs` 7.9 KB, WiFi and the remote console 5.0 KB
(8.7 KB before they were written in code). `-wifi` gives those back (the
two come last for that), so without them 29.0 KB are free. The
shooter takes 8.8 KB and 1 KB while it runs. The editor is not in that
sum: it is in memory only while it is on the screen, so a program is
built and run with all the memory, and with a firmware that has the
store a program that is to stay loaded beside the editor (to run single
lines of it) has all but 2.4 KB (an older firmware: all but 21 KB).
`see`, `fetch`, saving and loading an image, `new` and the optimizing
compiler come from their files in the same way (see
"Overlays").

**Words that are needed only while a file loads do not stay.** The
compiler that the fast words of `game.fs` are made with (11.4 KB) and
the words that pictures, colours, instruments and songs are written
with (`art.fs`, 3 KB) are
*tools*: they are compiled at the top of the free memory and taken out
of the word list again, while what was made with them stays. An art
file does that itself (`fload art.fs` after its marker, `-tools` at its
end), and so can any file:

```
1000 tools                   \ up to 1000 bytes of tools follow
: helper ... ;
tools-end my-tools           \ back to the usual place; says if 1000 was too few
...                          \ what is made with them
-tools                       \ all tools gone
```

`room ( -- u )` is the free memory below the tools, where `unused`
would count them too.

**Overlays: tools that are already compiled.** Compiling a tool from its
text each time takes long (the optimizing compiler 13 seconds), so
`neo-min.fs` can keep a tool as it is in memory, in a file, and bring
it back in under a second:

```
overlay see                  \ on a line of its own. The first time: compiles
                             \ see.fs as tools and writes see.ovl
see my-word                  \ ... it is loaded now, until -tools
```

And a word that Forth does not know is looked for as such a file before
it is called an error: `see my-word` with nothing loaded brings in
`see.ovl`, runs `see` and takes it out again; `opt: name ... ;` brings in
`opt.ovl`, which stays until `-tools`, as a definition has begun. So
`see`, `fetch name`, `load-image name`, `save-image name`, `opt:`,
`edit` and `new` are there when they are typed and cost no memory
otherwise. `need name` makes `name.ovl` if there is none:
`overlays.fs` is a list of such lines, and the start-up file loads it
(a minute and a half the first time, the editor being most of it).

What to know:

- An overlay is made from `name.fs`: a file of words and nothing else
  (no marker), or one tool set. The name has up to 16 letters (looked for in lower case).
- There is one place for it, the top of the memory: bringing one in
  takes out the tools that are there, so an overlay cannot use another
  one, and what is compiled with one must not call its words later
  (as with all tools). `-tools` takes it out.
- Only a word typed or in a file outside a definition brings its file
  in; inside a definition the word has to be there already (`overlay
  name` before it). The other words of the file (`dis` in `see.fs`,
  `files` in `fetch.fs`) also need `overlay name` first.
- It fits the Tali and the words below it that it was made with, and the
  text it was made from: after another Tali, other start-up files or a
  changed `name.fs` it is made again by itself, which needs `ovlmake.fs`
  on the storage. One made at `image0`, as the start-up file does, fits
  whatever is loaded later. After another Tali or a change to
  `neo-min.fs` or `con80.fs` the start finds `dev.img` "made on another
  start-up" and makes it again, and all overlays with it (`ovl-new.fs`):
  nothing to delete by hand.
- With too little memory left it says "No room for name" and the word
  stays unknown. The editor keeps the place while it is on the screen:
  no other overlay comes in then. In both cases `opt:` compiles as `:`
  does, so a file still loads, with slower words.
- `marker` takes the tools out before it makes its word: what a marker
  keeps of the word list must not have tools in it.
- The files are looked for in the current directory (as `fload` does):
  after `cd` into another one the overlays there are used, or none.

**Fast words without assembler** (`opt.fs`): write and try a word with
`:` as usual; when it works and has to be fast, change `:` to `opt:` and
load it again. The same text is then compiled by an optimizing compiler
that is itself written in Forth:

```
overlay opt                  \ a tool: 11.4 KB at the top of the memory
variable n   create seen 256 allot
opt: count ( c -- )   seen + dup c@ 1+ swap c!  1 n +! ;
-tools                       \ the compiler is gone, count stays
```

Tali compiles a word as a row of calls, each working on the stack.
`opt:` keeps numbers, constants and the addresses of variables back
until they are used, and then works on the memory itself:
`x @ 5 + y !` becomes seven instructions that never touch the stack,
`1 x +!` an `INC`, `buf c@ 7 and if` a load, an `AND` and a branch, and
a comparison before `if`, `while` or `until` a compare and a branch
without a flag in between. Bytes (`c@`, `c!`) are worked on as bytes. On
the board, 20000 times round a loop, in hundredths of a second
(`opt-bench.fs`):

| | `:` as calls (`0 nc-limit !`) | `:` with Tali's inlining | `opt:` |
|---|---|---|---|
| `x @ 3 + 7 and y !  1 x +!` | 346 | 142 | 18 |
| a byte in a table, one more | 352 | 175 | 42 |
| a word of five words, called in `do` ... `loop` | 148 | 72 | 38 |
| two comparisons with `if` ... `else` | 454 | 186 | 21 |

It knows `+ - and or xor invert negate 1+ 1- 2* 2/ cells cell+ char+`,
`= <> < > u< u> 0= 0<> 0<`, `@ c@ ! c! +!`, `dup drop swap over`,
`if else then begin while repeat until again`, `for next i` (below),
numbers, constants, variables and `create`d names. Every other word (`do`, `loop`, `*`, your
own words, strings) is compiled as Tali does it, copied inline up to
`opt-limit` bytes (24) and without stack checks, so all of Forth can be
used inside `opt:` and only that part is not faster. A word compiled by
`opt:` is called like any other and needs nothing of `opt.fs` afterwards.
What to know: there are no stack underflow checks inside such a word,
and a `value` is read with a call (use a variable where it counts).

Tables and records: a byte in memory can be the index into a table, so
`i c@ table + c@` is `LDY i` `LDA table,Y` (and so for `@ ! c! +!`). A
loop over records is fast when its counter is a byte and each field has
a row of its own; a word that is nothing but a number and `+`, like
`: a-time ( n -- a ) [ actors 448 + ] literal + ;`, counts as that, so
the rows can have names. A cell in the zero page can be a pointer:
`p @ c@` is `LDA (p)` and `p @ 9 + c@` is `LDY #9` `LDA (p),Y`. This
way the actors of `game.fs` are moved and tested against each other by
Forth words, where they had been assembler: a frame with 48 actors that
all move, and 8 shots tested against 40 others, takes 8 ms of the 16.7
there are (`game-bench.fs`), as it did in assembler. And `fits?` of `quarry.fs`, the word that asks whether a
stone has room, is five times as fast as it was with `:`.

**Counted loops with a byte index**: `n for ... next` runs n times, and
`i` in it counts 0, 1, ... n-1. The counter is a byte, so `i` can be an
index: `i table + c@` is `LDY counter` `LDA table,Y`, as with a byte
variable above. n is a number from 0 to 256, or worked out while the
word runs (then 0 to 255: its low byte); 0 runs the loop no times. The
loop needs no stack and no return stack (`exit` inside it is fine) and
`next` costs 15 cycles (`INC LDA CMP BNE`). Loops nest, 4 deep; `i` is
always the innermost one's (don't mix with `do` ... `loop` in one word).
`for` and `next` work only inside `opt:` words (with `:` they stop with
a message); a word of your own named `next`, made after `opt.fs` was
loaded, hides this one. On the c65 simulator, the same 1000 passes in
`opt:` words (cycles, bytes):

| | `do` ... `loop` | `4 for 250 for` ... `next next` |
|---|---|---|
| `x @ 5 + y !  1 x +!` | 42220, 79 | 46127, 59 |
| `i tbl + c@ 1+ i tbl + c!` (with `do`: `i 255 and`) | 182205, 156 | 32943, 46 |
| six lines of an actor's move | 202845, 206 | 208894, 192 |

So `for` pays where the index is used as one, five times as fast there,
and is about as fast as Tali's own `do` ... `loop` otherwise (Tali's loop
is already inlined).

`opt.fs` needs the Tali kernel of this branch (it hooks into the
compiler's loop) and `neo-min.fs`. It takes 13 seconds to compile,
which `overlay opt` does once; a file that wants it says `overlay opt`
before its `opt:` words and `-tools` after them. It needs 11.7 KB of
free memory while it is used, so with the editor in memory a file is
compiled with `:` instead when it says, as `quarry.fs` does,

```
overlay opt
s" opt:" find-name 0=  s" : opt: : ;" rot and evaluate    \ without it: plain
```

On the board with WiFi loaded (20.9 KB free after the start, before WiFi was in code) the
shooter of `stars.fs` still compiles with it: its art and big pictures,
then `overlay opt`, then `stars.fs` leave 0.5 KB to spare at the
tightest point (tried on the emulator with the same free memory).

**What the kernel's compiler does by itself** (kernels from 22 December
2026). A number in a word compiled as calls (`0 nc-limit !`, as the game
files do) is a call of a short routine that only fetches it, about 60
cycles where Tali's general one took about 220: the shooter's words are
a fifth faster, at the same size. With Tali's inlining (`nc-limit` 10 or
more, the default 20) `:` looks back at what it has just compiled: a
number, a constant, a variable or a `create`d name followed by one of
`@ ! c@ c! +! + - and or xor =` becomes one piece of code that works on
the memory or the number itself, as `opt:` does for these:

```
: tick  x @ 5 + y !  1 x +! ;       \ 2.8 times as fast as before, 20 % shorter
```

In the c65 simulator, 1000 times round a loop (cycles, bytes of the word):

| loop body | before | now |
|---|---|---|
| `x @ 5 + y !  1 x +!` | 324207, 144 | 117208, 120 |
| `i 255 and tbl + c@ 1+  i 255 and tbl + c!` | 458207, 217 | 248207, 175 |
| `x @ 15 and 3 or y !  x @ 1+ x !` | 441223, 197 | 156227, 137 |
| a game actor: 3 variables moved and tested | 853834, 393 | 465834, 315 |
| the same with `0 nc-limit !` | 1857565, 136 | 1440950, 136 |

`opt:` still does much more (comparisons with `if`, bytes, tables). The
compiler forgets the number when an immediate word runs between it and
the operator (`5 [ ... ] +` stays as it was), and it does nothing while
a compile hook is set (`opt:`). Constants and variables count only when
they were defined with `nc-limit` 10 or more.

**Saving what is compiled** (`save-image`, `load-image`): compiling the
game words from their text takes 13 seconds, loading them as an image 3.

```
create image0                \ in autoexec.fs, after what is always loaded
fload layers.fs  fload game.fs  fload sound.fs
save-image dev               \ writes dev.img
load-image dev               \ after the next start, instead of the floads
```

`autoexec-dev.fs` does this by itself: it loads `dev.img`, and when
there is none it loads `dev-make.fs`, which compiles the three files
and saves the image. After a change to one of them delete `dev.img`.

An image is the memory from `image0` to `here`, with the heads of the
word lists. It fits only the same Tali with the same words before
`image0` and nothing loaded after it yet, and `load-image` says so when
it does not; make it again then. What a file put into the graphics RAM
is not in it, so the art files of a game are loaded after it, as text.
The two words are overlays (`load-image.fs`, `save-image.fs`).

**The shooter** (`stars.fs`) is the example for all of it. A stage is a
number of waves of saucers, darts and (from stage 2) bombers that cross
the screen; then a warning, another tune, and a big one of 64x64 pixels
with a line that shows what it still takes. Each stage is faster and its
big one tougher. One enemy in eight leaves a capsule: **W** a better gun
(two shots, then three), **S** a shield for one hit, **B** a bomb that
clears the screen, **+** a ship. Arrow keys or W A S D move, Z or X fire,
C or V set off a bomb, Esc ends; on a controller A or B fire, X or Y is
the bomb, Start pauses and Select with Start ends. It is in three files
so that each can be fetched, edited and loaded again by itself on the
board: `stars-art.fs` (instruments, tunes, pictures, colours),
`stars-big.fs` (the big ones) and `stars.fs` (the rules, under 300
lines). `-stars` takes out the rules only. Loaded, the three take 8.8 KB
of Tali's memory, and the game needs 1 KB more while it runs.

**Quarry** (`quarry.fs`) is a second example, a game of falling stones
that uses a tile layer as its playing field: a well is 10 x 20 cells of
a map in the graphics RAM, kept as a copy in Tali's memory (a row of it
goes to the screen with one `>gfx`), and the stone that falls is one
object of 4 x 4 cells whose 16 tile numbers are in Tali's memory. A
player is a record, so the same words play one well or two.

```
fload quarry-art.fs  fload quarry.fs
quarry                       \ up, down and fire choose:
```

| | |
|---|---|
| ENDLESS | faster with every ten rows |
| QUARRY | the well starts with rubble that has gold in it; when every row with gold is broken, a deeper stage comes |
| DUEL | two wells; two rows or more at once send rubble to the other well |

Left and right move the stone, down lets it fall faster, up or A turns
it, B turns it back, X or Y drops it (keyboard: arrows, Z X, C V).
Start pauses, Esc ends. In a duel the left well has the keyboard (and
the first controller when there are two), the right well the last
controller, which is the PC when the remote console is on.

**Mode 9** (`layers.fs`) is 320x240 in 256 colours, built line by line by
the video core: up to 4 scrolling tile layers (8x8 or 16x16 tiles of 16 or
256 colours, in the graphics RAM or the video RAM), up to 128 objects
(sprites made of 8x8 cells, any size; `layers.fs` keeps a table for 72
of them, `#objs`, to save memory), and a copper list that changes
colours and registers from line to line. Nothing of it is in Tali's
memory but a block of 96 registers and the object table. A line has a
fixed time; what does not fit is left out on that line (objects from the
end of the table) and `status` tells. The words are described at the top
of `layers.fs`; `city.fs` is a short example.

**The game words** (`game.fs`): Forth with calls instead of inline code
needs about 6 microseconds a word, and a frame has 16000. So what happens
for every actor in every frame is in assembler, and Forth is called for
events.

| | |
|---|---|
| Frame | `game-on`, `game-off`, `frame` (move all, show, wait for the frame, read the pad), `t` frames so far, `slow` frames missed, `spare` idle time of the last frame (417 = all of it) |
| Pad | `held? ( bits -- f )`, `pressed? ( bits -- f )` with `p-left p-right p-up p-down p-a p-b p-x p-y`, `p-fire` (any of the four); arrow keys or WASD, Z X C V or O P K L, or a USB controller. `p-select`, `p-start` where the controller's driver gives them (the pad 0079:0006). `still` is a frame in which nothing moves, for a pause. `padtest.fs` shows what a controller sends |
| Actors | 64, actor n is object n+4. `spawn ( kind lo hi -- n true \| false )` takes the first free one of a range, `kill ( n -- )`, `alive?`, `at! ( x y n -- )`, `at@`, `speed! ( vx vy n -- )` (256 = a pixel a frame), `box! ( w h ox oy n -- )`, `shape!`, `look!` (as `obj-shape!`, `obj-look!`), `a-time` frames until its time has come, `a-flags` (1: ends off the screen, 2: ends when its time has come), `a-v1 a-v2` for the game |
| Events | `' word 3 on-time`: `word ( n -- )` is called when the time of an actor of kind 3 has come |
| Touching | `hit ( n lo hi -- m true \| false )`: the first actor of a range whose box touches n's |
| Camera | `camx`, `camy`: the point of the world at the top left of the screen |
| Screen text | `label ( c-addr u x y n -- )` shows a string as object 0-3, `digits ( u addr n -- )` writes a number into it |
| Random | `rnd ( n -- 0..n-1 )`, `rnd16` |

**Sound and music** (`sound.fs`): the firmware has eight voices in stereo.
A voice is a pulse wave of any width, a triangle, a sawtooth, noise or
8 bit samples, with an envelope as the SID has it (attack, decay, sustain,
release), vibrato, an arpeggio, a pitch sweep and a moving pulse width.
Instruments and music are text in the source too:

```
instrument: zap    saw  0 5 0 0 adsr  -1900 sweep       \ a shot
instrument: lead   pulse  1 6 9 5 adsr  96 width  5 22 18 vibrato
instrument: bass   triangle  0 5 12 3 adsr
zap 98 note                  \ note 98 on a free voice (60 is middle C)
song: tune  132 tempo
  lead instr  bass instr     \ instruments 0 and 1
  0 part  m" i0 o5 l8 { a4 e a >c4< b a  g4 d g b4 a g }"
  1 part  m" i1 o2 l8 { [a >a<]4 [g >g<]4 }"
;song
tune play-song               \ and: stop-song
```

The firmware plays the song by itself, also while the program waits for
a file, and slows the 6502 by about 3 % for four voices. A voice of the
song that a program plays a sound on is given back when the sound has
ended. `song-marker` reads the last `!n` the song passed, to keep a game
in step with its music. All words and the letters of `m"` are described
at the top of `sound.fs`; the firmware's sound functions 12 to 16 are
under them, and the old sound words (`beep`, `sound`, `sfx`) still work,
on the first four voices.

**Pictures and colours are part of the source**, so that a game is text
that can be read, changed and kept:

```
$28 0 glyphs                 \ where pictures go: set $28, from glyph 0
64 inks: ship-inks           \ the colours of pictures shown with colour 64
ink 20 24 48                 \ a picture's 1: red green blue
ink 110 140 210              \ its 2 ...
2 2 picture: ship            \ 2 x 2 cells: 16 rows of 16, . is a hole
| .......11.......
| ......1221......
...
```

`ship 0 shape!` then gives actor 0 that picture, and `ship-inks` sets the
colours. `16 tile: 5` (or `8 tile: 5`) is the same for tile 5 of a layer.

**The editor** (`edit.fs`) is a small IDE: `edit name.fs` shows the
file in the upper 49 rows of an 80x60 screen (screen mode 8: the screen
is in the video RAM) and Forth's console in the 10 rows below. `edit`
alone goes back to the last file and line. It is an overlay: it comes
into the top of the memory when `edit` is typed (under a second) and
leaves it when the editor is left; see "How the editor uses the memory"
below for what it costs. The arrows, Home, End, Page Up and Down,
Backspace, Delete, Enter (keeps the indent) and Tab do what they say; Ctrl+K takes a line out (more Ctrl+K add the next lines to it)
and Ctrl+U puts them back before the cursor's line, so lines can be
moved. What you write can be run without leaving:

| Key | |
|---|---|
| Ctrl+E or Esc E | runs the line the cursor is in, and goes to the next |
| Esc B | runs the block: the lines around the cursor up to the empty lines (a definition, a table) |
| Esc C | the console: type Forth there; Esc comes back to the text |
| Esc R | saves, leaves, takes the old program out and loads the file: it types `run` for you |
| Esc W | goes to where the file first has the word under the cursor (where it is made) |
| Esc H | help for the word under the cursor (`help`, see Help below); a key comes back |
| Esc L | where the word under the cursor is defined, in all the `.fs` files (`locate`, see Finding a word below); 1-9 opens the editor there |
| Esc ? | the keys (`help edit`) |
| Esc A | runs the file, saves it as an app and starts the app (`run`, `save-app`, `app`): it asks first; the app starts with the first word of the last line (`play` in files made by `new`) |
| Esc S, X, Q | save; save and leave; leave |
| Esc G, F, N | go to a line; find; find the next |
| Esc P | the picture editor (its own overlay, `pixels.ovl`) |
| Esc T | the backtrace of the last error (`bt`, see Debugging); a key goes back |

After Esc the editor stays at its command level until `i` or an arrow
key goes back to typing (the last row lists the commands), and the
commands are vi's where vi has them, with a count before them if wanted:

| vi command | |
|---|---|
| `dd`, `3dd` | takes the line (3 lines) out, as Ctrl+K |
| `yy`, `5yy` | copies the line (5 lines) |
| `p` | puts them after the cursor's line (Ctrl+U: before it) |
| `x`, `4x` | deletes the character (4 characters) under the cursor |
| `u` | undoes the last change to a line, or the last `dd` or `p` (one step) |
| `/text`, `n` | finds text; finds it again |
| `G`, `12G`, `:12` | goes to a line (`G` alone asks; Enter there: the end) |
| `:w`, `:q`, `:q!`, `:wq`, `:x` | save; leave (asks if not saved); leave without saving; save and leave |
| `:e name` | edits another file (asks to save this one first) |
| `:ls` or `:e` | lists the `.fs` files in the console |
| `:s/old/new/`, `:%s/old/new/` | replaces in the line; in the whole file (it says how many) |

Where vi has another meaning for a letter the editor already used, the
editor's stays: P is the picture editor, X saves and leaves, S saves, R
runs, C is the console, A makes the app; lower case letters vi does not
use here are the same as capitals (so `e`, `b`, `w` run the line, run the
block and find the word, not vi's word moves). Visual mode, registers,
marks and word moves are not there.

The lines that are run are typed into the console for you, so they do
what typing them would do, with the program in the memory: change a
word, run its definition again, try it in the console. When a line
fails, the rest of a block is not run and the cursor is put on that
line. After Esc R the editor comes back at the line that failed, if a
line failed (`edit` after the run: "Stopped here: an error in this
line"), and the status row shows the last error until a run goes well.
The row between text and console shows the top of the stack. A
program that takes the screen (a game) can be started from the console:
it gets the keys it asks for, and the editor is back when it ends.

The text is not in Tali's memory: it is in the video RAM, after the
screen, read through a window of 512 bytes and moved by the blitter. A
file can be up to 29694 bytes, whatever is loaded (mode 8 keeps its fonts
and colour tables in the video RAM from 39936 on and writes them every
frame, so the text must end below that; larger files, such as `edit.fs`
and `save-app.fs` themselves, are refused with "It is too large"), and
the editor itself
takes 2.4 KB while it is on, with a firmware that has the store (see
"How the editor uses the memory" below; with the shooter of `stars.fs`
and WiFi loaded, 9.2 KB stay free beside it on the board), and 21 KB with an older
one (there the shooter and the editor with WiFi do not fit at once, and
`edit` says so). A program that takes the screen takes the video RAM, and the text with it. So the file is saved
by itself, if it has changed, before anything is run from it (a line, a
block, the console, the picture editor), and is read again when the
editor's screen comes back: half a second for 23 KB. Let a program
start with `marker -name` (for `name.fs`): Esc R then takes the old
program out before it loads the file, and the file is built with the
editor out of the memory. The status row shows the size of the text and
what is left of Tali's memory beside the editor.

**How the editor uses the memory.** The editor itself (`ide.fs` with
`etext.fs` and `syntax.fs`) is compiled once into the image `ide.img`,
17 KB, by `idemake.fs`; `edit.fs` is the small overlay that `edit`
brings in, 3.8 KB. With a firmware that has the store (API group 12,
functions 7 to 10: the part of the Neo's memory that only those
functions reach), the first `edit` after the start copies `ide.img`
into the store, and from then on the image is in Forth's memory only
while the editor's own code runs: KEY and EMIT go to the overlay, which swaps the
17 KB below itself with the store's copy (one firmware call, 0.33 ms
on the board), lets the
editor work until it has a line for Forth, and swaps them back. So the
memory below is yours while Forth runs a line, and words, variables and
a frame handler of yours can be there. The overlay's start words (1.5
KB) are given back when the editor is on, so it costs 2.4 KB. While the
image is in, the interrupts are off: `watch`'s Ctrl+C and the frame
handler wait until it is out again (the editor waits for keys with the
image in, so a frame counter of yours stands still while you type).

The store's copy is checked before each swap (a head and a tail with a
mark of the kernel and of the sources it was made from, its size and
"ED"), and when the editor starts from off also its sum; if it does not
fit (a program wrote into the store), `edit` loads it from `ide.img`
again, or makes it again if the sources changed, and while the editor
is on it stops with "edit: its copy was overwritten". HERE is moved
into a room of 336 bytes in the image while it is in (for PAD and the
numbers it prints); the last two bytes of that room are checked at each
swap ("(edit: HERE's room overran)"). An error in the editor's own code
is shown in the console and the next key takes the image out first,
with HERE as it was.

This editor is made for the firmware with the store. Without the store
(the firmware before it) the image is loaded below the overlay and stays
there while the editor is on: about 21 KB while it is open, so it may not
fit beside a large program (the shooter without WiFi leaves too little),
and `edit` then says "No room for edit: no store in the firmware" and how
many bytes are missing.

**Colours** (`syntax.fs`, a part of the editor's image, 1 KB): comments are
lavender or, in brackets, dark green, texts yellow, numbers orange,
`if else then begin do loop` and the like blue, `: ; variable constant
create` and the like red, and the name that is being defined white. A
row is taken by itself: a bracket comment that runs over several lines
is coloured in its first line only. Colouring takes about a
thousandth of a second for a row.

**The picture editor** (`pixels.fs`, an overlay of its own, 5.6 KB):
with the cursor in or above a picture, Esc P saves the text, leaves the
editor, and the picture editor comes in its place and shows the picture
large, in the colours of the `inks:` above it,
with its real size beside it. The arrows move, `0`-`9` `a`-`f` paint and
go right, `.` makes a hole, Space paints the last colour again, Tab takes
the colour under the cursor, Esc saves the picture into the file and
the editor comes back at that line. It needs 8 KB of free memory (its
overlay and 2.4 KB for the picture); `pixels` alone does the same for
the line of the file in work.

## Making a standalone app

A game that is done can be saved as one `.neo` file that runs by
itself: the firmware loads it like any other program, and as
`autoexec.neo` it starts with the Neo. The file holds the machine code
of the game and of the kernel words it uses, its data and its pictures,
and nothing else: no names, no word lists, no text interpreter, no
compiler, no console, no Ctrl+C.

```
run ball.fs                  \ the game as it is to be; Esc ends it
save-app ball play           \ writes ball.neo, which starts with  play
```

save-app says what is in the file:

```
ball.neo: 10531 bytes.  Kernel 2804 bytes, program 6127 bytes, start 418, graphics RAM 256
Kernel words: 53 program words: 85
Cut: errors abort stack checks ?break - the kernel's own: page inkey
```

More words may follow the start word: `?` lists the kernel words and
the program's words that are in the app, `+name` keeps a word that
save-app cannot see (below), `-name` leaves a word out (in the app it
does nothing), `no-art` leaves the graphics RAM out, `hdmi` makes the
app send its sound to the monitor (HDMI) instead of the buzzer: the
firmware starts with HDMI sound off, and an app has no console to switch
it on (`sound>hdmi` in the Forth system). save-app takes all the rest of its line: a
word there that is none of these (or a `+name`/`-name` of no word) is
refused before anything is made ("What is 7? Nothing was made."), so
put what comes after save-app on the next line.

```
save-app stars stars hdmi    \ the shooter, its music over HDMI
```

Graphics RAM that a program fills when it starts is left out when the
program has not run before `save-app`, and the app makes it again (the
shooter's two star maps, 8 KB: 22 KB instead of 30).

**How an app ends.** When the start word ends (Esc in the ball), or at
an error, `abort` or `quit`, the app ends in one of three ways:

| how | what happens | started with `app name` | as `autoexec.neo` |
|---|---|---|---|
| `reboot` (the default) | the Neo is reset, as by the reset button (API 1 7) | the Forth system comes back, with WiFi and the remote | the app starts again |
| `restart` (a word after the start word) | the start word runs again, with empty stacks | the app starts again | the app starts again |
| `app-basic name` afterwards | NeoBASIC, as after other `.neo` programs | BASIC | BASIC |

```
save-app ball play           \ ball.neo: Esc resets the Neo
app-basic ball               \ now Esc in ball.neo goes to BASIC
```

`app-basic` (an overlay, `app-basic.fs`, 2.9 KB, in memory only while
it works) rewrites `name.neo`: BASIC calls the Neo's own 1 KB kernel at
$FC00, where Tali is, so the app gets a copy of it and 83 bytes of code
in a gap of the Forth kernel that the app does not use (one more load
block), and two small blocks after it make the end of the app jump
there: 1130 bytes more. At the end that code switches the screen mode
off (the 80 column console, a game's mode), resets the sprites, the
sound and the palette, has the firmware load BASIC (API 1 3), copies
the kernel back to $FC00 and jumps through $0000, as the firmware does.
Sound over HDMI stays as the app had it. The copy comes from
`neo-kernel.bin` in the storage: it cannot be read from the running
Neo, because Tali's kernel is at $FC00-$FFFF then. `neokernel.py` makes
it on the PC from the Neo6502 firmware's sources (MIT licence, Paul
Robson and others; the C array the firmware is built with, so the same
1024 bytes as in the flash), and it is not kept in this repository:

```
python3 neokernel.py path/to/neo6502-firmware    \ writes neo-kernel.bin
```

Then copy it to the stick, or serve it with `serve.py` and `fetch
neo-kernel.bin` with `server:` set to your PC. The new
file is written as `app-basic.tmp` and then takes the app's name; on an
error ("Not a .neo", "Not an app made by save-app for this kernel", "It
ends in BASIC already") the app stays as it was.

To start an app from the Forth prompt:

```
app stars                    \ loads stars.neo and starts it
```

The Forth system is gone then; when the app ends (`reboot`) or the
reset button is pressed it comes back, since `autoexec.neo` stays the
Tali kernel. `app` is an
overlay (`app.fs`, made at the start by `overlays.fs`). It does not use
`file-load`, which must never be given a `.neo` file: the firmware
loads the blocks over the kernel and the dictionary, and `file-load`
returns into them. `app` puts 88 bytes of 65C02 code in the middle of
the 6502 stack page ($0126-$0197, where no app loads and the stacks do
not reach), and that code asks the firmware for the load and jumps to
the app's start; only when nothing was loaded does it come back ("No
file", "Not an app": a file that is not a `.neo` goes into the graphics
RAM and is not started). Just before the app starts the screen mode
(the 80 column console, a game's mode) is switched off. An app can also
be the start-up program: copy it to the storage as `autoexec.neo` (then
only a PC or another stick gets Forth back).

**How it works.** Tali compiles to 65C02 code, so save-app follows the
code from the start word: every JSR, JMP and branch, the data behind a
kernel call that takes some (a number, a text, a branch target, an API
descriptor), the variables and tables that instructions name, and the
words whose addresses are in them (an xt in a variable, `['] word`, a
deferred word). It writes what it found as load blocks at the addresses
where it is now, so nothing is moved. What is changed:

- the stack checks do nothing (as in `opt:` words), and `?break` does
  nothing;
- an error, `abort`, `abort"` and `quit` end the app as the start word
  does when it ends: a reset, or the start again with `restart`, or
  BASIC after `app-basic` (above);
- the 80 column console's `page`, `at-xy` ... and the remote console's
  `inkey`, `joy` ... are the ones below them again (the kernel's, or
  game.fs's); `pad-extra`, `tool0` and `stay` are 0.

A program that needs the Forth system (`evaluate`, `'`, `find-name`,
`:`, `create` ...) cannot be an app: save-app says which word needs it
and writes no file:

```
Not in an app: evaluate (main3)
No app: the words above need the Forth system
```

save-app also keeps a word whose xt it finds as a number (in a table, a
`['] word`, a cell of data). Such a number can be an xt by chance, as the
memory is laid out at the time. When the word that needs the Forth
system was reached only that way, the refusal says so, and how to leave
the word out:

```
Not in an app: evaluate (sfe), reached only through a number in sft.
  If sfe is not really used there: -sfe after the start word
```

The start-up's own overlay words (in `neo-min.fs`, from `kernel-id` to
`frame-irq`: `make`, `need`, `o-name` ...) are never followed from a
number. One that a number named is left out, does nothing in the app,
and is named after the file's line:

```
Left out, maybe used: make
  (the start-up's overlay words: in the app they do nothing)
```

The app starts with the variables as they are when save-app runs: run
the game once first, and leave it as it should start (most games set
themselves up anyway). The pages of the graphics RAM that are not 0
(pictures, tiles) go with it: they are loaded above the program, and
the start copies them; when they do not fit there, the file loads the
graphics RAM itself. Not saved: the palette, the video RAM and the
sound settings - a game sets them when it starts (`inks:` words,
`game-on`, `set-up`).

**Memory.** save-app comes in two overlays, one after the other:
`save-app.ovl` (13.9 KB, from `save-app.fs`) follows the program, then
`sa-write.ovl` (8.7 KB, from `sa-write.fs`) comes in its place and
writes the file; `sa-core.fs` is the part they share. `overlays.fs`
makes both at the start, while there is room. Their tables need some
KB more, above HERE and in the 1 KB of the console's line history,
which is empty afterwards; at the end save-app says how much it had to
spare in each part, and when it runs out, in which part, what was left
and what it needed. Whatever way it ends, it leaves nothing behind, and
the next save-app in the same session makes the same file from the
same program. In the emulator, without WiFi (the start-up file without
`wifi.fs`, `fetch` and `remote.fs`: 28993 bytes free), the shooter
loads and save-app makes stars.neo with 2453 bytes to spare while it
follows the program and 7881 while it writes the file (the regression
command fails below 2 KB). With WiFi loaded (23941 bytes free at the
start; 20310 before WiFi was written in code) the first part does not
fit beside the shooter, by about 0.7 KB: save-app says so and names
`-wifi` (5 KB back); start with it, then load the game and save it:

```
-wifi
fload stars-art.fs  fload stars-big.fs  fload stars.fs
save-app stars stars hdmi    \ stars.neo: 22041 bytes (30231 after a run)
```

**Limits.** Code that is only in a CREATEd body (an interrupt handler
made with the assembler) is kept as data, and the words it calls are not
seen: name them with `+name`. A kernel word that is only called
through an address in a variable needs `+name` too, and so does an xt
in a table that does not start on the cell grid of its data (`create t
1 c, ' w ,`): data is read as cells from its start, so that the bytes of
pictures and songs are not taken for addresses, and a number in the
kernel's own code or an xt of the development console is never taken
for one of the program's words. A jump table
(`JMP (table,X)`) is kept, and the program's words in it are followed
(save-app says so). Near pieces of memory go into one block when the
gap is at most 4 bytes, so no header comes along. A table of xts run
with `execute`, a deferred word, `case`, a `create does>` word, `+loop`
and `s"` need nothing (tested on the board).

**Sizes and speed**, measured on the board (save-app run there, without
WiFi, with the kernel of 18644 bytes, after a run of the game; saved
without a run, the shooter is 22372 bytes, see above):

| | file | kernel | program | start | art | RAM of the app |
|---|---|---|---|---|---|---|
| ball (`new ball`) | 10377 | 2723 | 6084 | 418 | 256 | 9.3 KB |
| the shooter, `hdmi` | 30589 | 3238 | 12883 | 544 | 12032 | 16.7 KB + art |

In the emulator with this version (two-part save-app, the lean kernel
of 18891 bytes, with the name cache): `ball.neo` 10077 bytes after a run;
the shooter 22037 bytes plain, 22071 with `hdmi`, 30261 with `hdmi`
after a run.

The art is loaded above the program and copied to the graphics RAM at
the start; after that its room is free for the game. In the Forth
system the same games take the lean kernel (18644 bytes) plus the
dictionary up to the game's end: 32.2 KB of 6502 memory for the ball,
39.4 KB for the shooter, and the storage needs the kernel, `dev.img`
(7901 bytes), the overlays and the source files.

An app runs the same code, so a game runs at the same 60 frames a
second. Plain Forth words are a little faster, as the stack checks are
gone: a loop of colon words (300 x 100 calls of a small word) takes
2.99 s in the Forth system and 2.81 s as an app (6 % less).

The more a program is `opt:` or 65C02 code, the fewer kernel words it
calls: a small loop over a table, the same words written three ways,
made a file of 2275 bytes with `:` (12 kernel words, 904 bytes of
them), 1986 with `opt:` (9 words, 828 bytes) and 1879 with the inner
loop in 65C02 code (measured in the emulator).

## Help on the Neo6502

`help` shows the help of a word on the Neo itself, from two files in
the storage: no PC and no network are needed once they are there.

```
help                  what help does, and the topics
help dup              dup  ( u -- u u )  Duplicate TOS.  (ANS core, in the kernel)
help sprite-set       every entry of that name, with the file it is in
help topic game       the words of a topic: kernel, neo, a file's name
help apropos sound    the words with "sound" in their names
```

An entry has the word's stack effect, what it does, an example where
the source has one, and where the word comes from: the kernel (and its
glossary section), the Neo6502 API (group and function), or the file
and how it is loaded (`fload game.fs (in dev.img)`, `an overlay, it
comes in when used`). A word of a file that is not loaded now still has
its entry, and says "(Not in memory now.)". Long text is wrapped at the
screen's width (53 or 80 columns); when the screen is full it waits:
any key goes on, `q` stops. In the editor, Esc H shows the help of the
word under the cursor and a key goes back to the text.

To get the files onto the stick with WiFi (`fetch.fs`'s server is this
repository on GitHub, so this works anywhere with the internet):

```
fetch help.txt  fetch help.idx  fetch help.fs
```

`help.fs` is an overlay (3.5 KB, in memory only while it prints, so it
costs no memory when it is not used): `overlays.fs` makes `help.ovl` at
the start. `help.idx` has 24 bytes per entry (the name, its topic, where
the text is in `help.txt`, how long), sorted by name: `help` finds a
word by a binary search with seeks, and reads only that entry's text,
never the whole file. A lookup takes about half a second on the board
(`help dup` 0.49 s, 1.07 s before the word list walks were 65C02 code:
the overlay coming in, a dozen reads of the index, the entry's text).

The files are made on the PC by `mkhelp.py` (`python3 mkhelp.py`, in
this directory; they are committed, so `fetch` gets them): 872 entries,
help.txt 170 KB, help.idx 20 KB. Its sources:

- the kernel words: Tali's glossary, `docs/ch_glossary.adoc`, in its
  own words (Tali Forth 2 is in the public domain, see `COPYING.txt`),
  only for the words that are in the lean kernel (`help-kernel.txt`,
  the list, comes from the kernel binary: `python3 mkhelp.py --kernel
  ../../taliforth-neo6502-lean.bin --labels
  ../../platform/neo6502/neo6502-lean-labelmap.txt`), and for
  `environment?`, which the lean kernel no longer has (`FULL_ONLY` in
  `mkhelp.py`: its entry says so);
- the Neo6502 API words: the table in this README and the comments of
  `platform/neo6502/platform_neoapi.asm`;
- the words of the `.fs` files: their stack comments, the comment
  beside the definition and the comments above it, the head of the file
  for overlays. Names made inside a definition, by a line that is
  evaluated in one case only, or without a header (`entry`, `equ`,
  `bytes:` with `neo-min.fs`) get no entry.

`helpcheck.py words.txt` compares the words of a running Neo (WORDS,
captured over the remote console) with the index, both ways: on the
board with the development start-up all 697 words but `image0` (made by
the start-up file) and `watch-tools` (a marker) have an entry, and
every entry of what the start-up loads is a word there.

## Finding a word in the files

```
locate frame        the lines of the .fs files here that define  frame
where shield        the lines that use  shield  (comments left out)
```

Both read every `.fs` file in the current directory of the storage and
list the lines with file and line number:

```
1) game.fs 182: : frame ( -- )
2) city.fs 101: : frame ( -- )
1-2: open it in the editor, other key: no
```

A key `1`-`9` then opens the editor at that line (`edit` is put on the
console line for you), any other key goes back. A definition is a line
where the name follows `:`, `variable`, `constant`, `create`, `value`,
`defer`, `2variable`, `2constant`, `2value`, `marker` or any defining
word whose name ends in a colon (`opt:`, `inks:`, `api:`).
Names are matched as they are written in the files (lower case; what
you type is made lower case), as whole words, and not inside `\`
comments. A long list waits when the screen is full: any key goes on,
`q` stops. In the editor, Esc L does `locate` for the word under the
cursor.

`locate.fs` is an overlay, like `help`: `locate.ovl` and `where.ovl`
(from `where.fs`, which loads `locate.fs`) are 3.4 KB each and are in
memory only while they run; they need 1.5 KB more for their buffers
above HERE (2 KB free in all, or they say so). They are made once with
`need locate  need where` (the start-up's `overlays.fs` has these lines;
on a stick with an older `overlays.fs`, type them once). The files are read
1 KB at a time and scanned by a few bytes of 65C02 code (13 cycles a
byte; SEARCH would take ten times as long): a name that is nowhere in
the 56 files (340 KB) of the development set takes 1.5 s on the
emulator.

## Debugging

```
bt                  the words that were running at the last error
break-at walls      the next time walls runs, the program stops there
timeit walls        how long walls takes: 65C02 cycles and microseconds
100 profile frame   100 runs of frame: all of them and a run
3 debug p1          runs p1 a step at a time
```

**`bt`** (the backtrace) lists the calls that were under the last
error, the innermost first, as `name+offset` (the offset of the call in
the word, in bytes):

```
1 2 outer
Stopped
bt
The calls, the innermost first:
mid+25 outer+8 $F733 abort+81
5 cells were on the stack
```

The kernel keeps a copy of the return stack for it: every error (an
`abort"`, an unknown word, a stack underflow) ends in ABORT, which copies
64 bytes of the return stack and the depth of the data stack into the
user page before it clears them (`TALI_OPTION_BACKTRACE`, 22 bytes of
code, on in the Neo6502 builds; it costs no free memory). `bt.fs`
reads that copy: two bytes that point just after a JSR are a call, and
the word whose code has that JSR is looked for in every word list. What
else is on the return stack (`>r`, loop indexes) is left out; a word
without a name (`:noname`, tools that are gone) shows as its address in
hex. Words that Tali copies into others (inlining) are not calls: in the
example `inner` is in `mid`. `bt.ovl` is 1 KB, in memory only while it
prints. In the editor, Esc T shows it (after Esc R stopped on an error)
and a key goes back to the text.

**`break-at name`** stops the program when it gets to that word: it
shows the stack and waits for a key.

```
break-at sq
3 sq .
Stop in sq  <1> 3
C go on  U go on, no more stops  B backtrace  Q quit
```

C runs on (and stops there again the next time), U runs on and takes
the stop out, B shows how the program got there (`bt` of this moment),
Q stops the program as an error does. `unbreak` takes the stop out;
one word has a stop at a time. The stop is a JSR written over the
word's first bytes, which are moved aside and run from there, so the
word runs as fast as before up to the stop. When its first bytes are
not whole instructions of three bytes or more, the stop is at the
word's first call instead (what is before it has already run); a word
with neither before its first branch can not be stopped in, and
`break-at` says so. A word that Tali copied into others (inlining)
stops only where it is called, not in the copies. `break-at.fs` is a
small overlay that loads `brk.fs` the first time; `brk.fs` stays in
memory (1.3 KB) until `-brk`. It is loaded after the program, so a
marker of the program takes it out too: `unbreak` before that, or a
word with a stop calls memory that is gone (`break-at` reminds you when
the word is older than `brk.fs`).

**`timeit name`** runs a word once and prints the 65C02 cycles it took
and the microseconds. The cycles come from the firmware (API group 1,
function 13): they do not count the time the 65C02 is held while the
firmware does a call, the microseconds do. The time that reading the
clock takes is taken off. **`n profile name`** runs a word n times and
prints the totals and the cost of a run (with about 130 cycles of its
own loop in each); the word must leave the stack as it found it. Both are one overlay (0.8 KB, `timeit.ovl`, and
`profile.ovl` that loads the same file). An empty `do loop` of 1000
passes takes 10227 cycles, 1573 microseconds on the emulator.

**`debug name`** runs a word a step at a time, with what it takes on
the stack before it, and shows where it is and the stack before each
step:

```
3 debug p1
p1+0 stack check <1> 3     Space I C Q
p1+3 code <1> 3            Space I C Q
...
p1+70 call sq+0 <1> 14     Space I C Q
p1+73 stack check <1> 196  Space I C Q
p1+76 code <1> 196         Space I C Q
Done <1> 197
```

Space does the step, I goes into the call of a word of yours (and
comes back after its end), C runs the rest without stops, Q stops as an
error does. A step is a call (a number, a text, a branch or loop is
said as such), or the 65C02 code up to the next call, branch or jump,
whose branch the step decides. So what Tali copied into the word
(inlining) or fused (phrases) is code, and so is an `opt:` word that I
goes into; over it, it is one step. The place is the word whose code it
really is, looked up at each step (`name+offset`; `$address` where
there is no word). Each piece of code is copied and run with the A and
Y registers and the flags as the piece before left them, and with a
return stack of its own, so `>r`, `r>`, `i` and `j` work across steps;
calls run whole and at full speed. What can not be run in pieces is
named when it comes, and the rest of the word then runs without stops:
`JMP (abs,X)`, BRK, RTI, WAI, STP, a call of the compiler (`does>`). I
does not go into kernel words, into words made by `create` or `does>`,
or into words without a name: it steps over them and says so. A word of
your own that reads data placed after its call (as the kernel's
literals do, which `debug` knows) can not be stepped through. An error
in a step ends `debug` as any error does. `debug.ovl` is 4.3 KB, in
memory only while it runs.

`overlays.fs` makes `bt.ovl`, `break-at.ovl`, `timeit.ovl`,
`profile.ovl` and `debug.ovl` at the start (or `need bt` and so on,
once).

## Code words: CODE ... END-CODE

```
fload code.fs                 \ (with neo-min.fs:  overlay code )
code 2+ ( n -- n+2 )   clc  0 lda.zx  2 adc.#  0 sta.zx
  cs if,  1 inc.zx  then,  end-code
5 2+ .                        \ 7
```

`code.fs` writes Forth words in 65C02 assembler, with Tali's assembler
(`lda.#`, `sta.z`, `lda.zx`, `jsr`, ...) and branches by name: a
condition (`eq ne cs cc mi pl vs vc`: the flags the last instruction
left), then `if, ... then,` or `if, ... else, ... then,`, and
`begin, ... until,`, `begin, ... again,`, `begin, ... while, ...
repeat,`. A branch further than 127 bytes is refused while it is
compiled. Forth's data stack is on the zero page, indexed by X (the top
cell at `0,x` and `1,x`); A, Y and the bytes $24 to $27 are free until
a Forth word is called, which `' name jsr` does. `>lo` and `>hi` give a
number's bytes (`buf >lo lda.#`).

Routines without a Forth word go between `routines` and `end-routines`;
`entry name` names a place there (`name jsr` calls it, `name jmp` and
`name lda` work too, and in a definition the name compiles a call),
`x equ name` a number and `u bytes: name` u bytes of data. A Forth
routine without a header gets an entry too: `entry t2* :noname 2* ;
drop`. With `neo-min.fs` these names cost nothing: `code.fs` is an
overlay (`code.ovl`, 1.8 KB on the storage), the names go below the
tools, and `-tools` at the end of a file takes all of them out again,
leaving the code and the data. Without it `code.fs` stays in (1.9 KB)
and the names are words, each in the code with a `bra` over it.
`wifi.fs` and `remote.fs` are written with it.

## Structures and [if]

```
begin-structure actor     \ actor: the size of one
  field:  a-x               \ a cell at offset 0
  field:  a-y               \ 2
  cfield: a-kind            \ a byte: 4
  8 +field a-name           \ 8 bytes: 5
end-structure               \ actor is 13
create hero actor allot   5 hero a-y !
```

These are the structures of Forth 2012 (`struct.fs`). A field is an
ordinary word, `: a-y 2 + ;`, so Tali copies it into the words that use
it and the phrase optimizer makes it an add of a number; in an `opt:`
word it is folded into the address. The size is a constant. The five
words are overlays (`begin-structure.ovl` and the others, 0.5 KB, all
from `struct.fs`): they come in when they are used and cost nothing
while the program runs.

```
s" pixels" find-name 0= [if] .( no pixels here) [else] pixels [then]
```

`[if] [else] [then]` (`[if].fs`, Forth 2012) load a part of the source
or not, as the flag says: a false `[if]` skips words, over lines too, up
to its `[else]` or `[then]`, with other `[if]`s inside it counted; upper
or lower case. They are overlays as well (0.8 KB, in memory only while
they skip). In a definition they are met while compiling, when no overlay
is looked for, so load them first there: `overlay [if]` (and `-tools`
after). `overlays.fs` makes all eight at the start. Overlay names are
looked for in lower case now, and with up to 16 letters, so
`begin-structure` and `+FIELD` find theirs too.

## Keeping the files up to date

`update` (in `update.fs`, an overlay that has the words of `fetch.fs` in
it) brings the files on the stick up to the versions of the file server
(this repository on GitHub, or `serve.py` on a PC):

```
fetch update.fs  need update      \ once
update
```

It fetches `files.txt`: each file of this folder that the Neo uses (the
`.fs` files, `help.txt`, `help.idx`; not `autoexec.fs`) with a checksum
of each version it has had in git. Then for each file:

- not on the stick: it is fetched (`new: life.fs 10288 bytes saved`);
- the newest version: left alone;
- an older version: kept as `name.old` (`edit.fs.old`) and fetched; when
  the download fails the old file takes its name again;
- none of the versions (changed on the Neo): left as it is,
  `kept, changed here`.

Files that are not in the list (your own) are not looked at. The
overlay of a `.fs` file that was fetched is made again when it is next
used; if the new file has the same size as the old one, which the
overlay would not notice, the `.ovl` is deleted and `need name` makes it
again (`update` says so: until then the overlay's words are unknown). When a file of the words in `dev.img` is (`neo-min.fs`, `con80.fs`,
`layers.fs`, `game.fs`, `sound.fs`, `dev-make.fs`), `dev.img` and all
overlays but `update.ovl` go and are made again at the next start. A start-up file (`neo-min.fs`, `wifi.fs`
...) counts from the next start: `name.old` is the way back. Summing the
files takes most of the time (help.txt is 155 KB).

`files.txt` is made on the PC with `python3 mkfiles.py` (in this folder),
before a commit, so that the newest checksums are those of the commit.

## Testing on the PC

`tests/run.sh` is the regression run of the Forth side: it builds both
kernels in the repository's root, then runs the checks below on the
emulator, unattended, in an X display of its own (an Xvfb). Each check
prints PASS or FAIL with a reason, the run ends with a summary, and it
exits with 1 when one failed. A full run takes about 30 minutes.

```
NEO_EMU=path/to/neo TASS=path/to/64tass tests/run.sh      all checks
tests/run.sh editor tools                                 only these
tests/run.sh -l                                           their names
```

The emulator must be the firmware fork's (branch `usb-serial`): the
checks use its `usbserial:` (a fake ESP32 on a pseudo-terminal,
`tests/fake_esp.py`) and `exitonreset`. The other settings are in the
head of `run.sh` (Python with python-xlib, the display, the UDP port, and
`NEO_EMU_OLD`, an emulator of a firmware without the store, for the
store check's refusal; without it that half is left out and the check
says so).

| check | what it does |
|---|---|
| build | `make` of both kernels |
| plain-full, plain-lean | each kernel alone: the prompt answers, a file is written |
| files.txt | `files.txt` has the checksum of every file as it is now |
| suite-full, suite-lean | Tali's own test suite (`tests/` in the repository root) on each kernel alone, against the results of the kernels before the search changes (`tests/expect/suite-*.txt`) |
| dev-scratch | `autoexec-dev.fs` on an empty storage: `dev.img` and the overlays are made, WiFi and the remote come up; the 65C02 time of the start-up |
| dev-image | the same storage again: the start-up loads the image |
| dev-stale | a `dev.img` made on another start-up (another kernel-id in it): the start makes it again, and all overlays of `overlays.fs` with it |
| picture | the screen of `tests/scr.fs` is the expected one (characters, colours, cursor) |
| backspace | backspace over wrapped lines, in the middle and at the bottom of the screen |
| editor | `edit`, a line changed, `:w`, `:q`, the file as expected |
| tools | `help`, `locate`, `where`, `bt`, `break-at`, `debug`, `timeit` |
| opt | `opt-bench.fs`: `opt:` words give the results of the `:` words |
| padtest | held keys (the keyboard as a controller) are shown |
| remote | a line sent over UDP to the fake ESP32 is run, the answer comes back |
| fetch, update | against the fake ESP32: a file fetched; an old file renewed, a missing one fetched, a changed one kept; `sa-core.fs` fetched: both parts of save-app made again; `sound.fs` renewed: `dev.img` and all overlays but `update.ovl` deleted |
| fload | FLOAD's cases: a nested FLOAD in the middle of a line (the rest of the line runs after it), CR LF, a line cut at 255 characters, a last line without a line end, `[if]` over lines; after an error the file stands just after the line that failed (the editor shows that line), and the next FLOAD works |
| cache | the kernel's name cache (FIND-NAME remembers where it found a name, in 64 slots): words made again, an old word inside a new one, case, markers, 150 names (more than slots) made again, a word list with its own `dup`, the search order, tools taken out of the middle of the list (`rehash`) |
| store | `store.fs` and `store-demo.fs` on a plain lean kernel: the four ranges, the demo's rooms, the demo beside an editor's copy (17136 bytes as on the board: all of it and the gap after it as they were) and its refusal when the copy is larger, a write past the store, a move past its end and a read into the control block refused; with `NEO_EMU_OLD` set (an emulator without the store) also the clean refusal there |
| load-time | `stars-art.fs`, `stars-big.fs` and `stars.fs` loaded: the 65C02 time it takes |
| save-app | `new ball` (run, then Esc) made into `ball.neo`, in the start-up without WiFi |
| save-app-hdmi, save-app-wifi, save-app-stars, save-app-run | the shooter made into `stars.neo` in a start of its own: with `hdmi`, with WiFi loaded (where it may refuse, naming `-wifi`), plain (it fails with less than 2 KB to spare in either part of save-app), and with `hdmi` after a run of the game; what save-app said, and the memory it had to spare |
| save-app-40 | the shooter made into `stars.neo` without con80 in the start-up |
| save-again | save-app five times in one session (the ball twice, the shooter twice, the ball again): the same files, HERE and the newest word as before, nothing left above HERE |
| save-fail | save-app when it cannot: its second part missing, or made above words that are gone (it is deleted, never made again in the middle of save-app), a word after the start word that is no option (refused before anything is made), too little memory, its two parts from different `sa-core.fs`; the message, and nothing left behind |
| app-ball, app-stars | each app alone as `autoexec.neo`: it draws, the picture moves, Esc resets the Neo |

The keys come from a file: `tests/tlib.fs` (loaded after the start-up)
makes `kf` read the keys from files (`k00.txt` ...) as if they were typed, and writes what is
printed (`log{ ... }log`) and the screen (`snap`) back to the storage
folder, where `tests/neotest.py` compares them; the expected screens are
in `tests/expect/`. After a change that alters a screen on purpose, look
at the screen and run with `NEO_BLESS=1` to write the new one.

The test suite runs as `tests/talitest.py` runs it on py65: `tester.fs`
and the test files one after the other as typed keys (`tests/tsuite.fs`
is the start-up file: it reads them from `suite.txt` and writes all that
is printed to `suite.out`). Every line with an error in it is compared
with the reference; a line that is new is a failure. Left out:
`cycles.fs` (it reads py65's cycle counter), `ed.fs` (it writes to the
fixed address 10000, inside the dictionary on the Neo) and, on the lean
kernel, `block.fs` (no block words); there `see` and `disasm` are
stand-ins that do nothing, so that the tests that use them inside
`capture-output` fail on their own and do not take the output along.

## Notes

- `fload` can be nested 6 files deep (kernels before 19 December 2026:
  3), which the start-up file needs while it makes the editor's overlay.
  All the files share one line buffer: `fload` keeps where each file's
  line starts (File Tell) and, when a file it loaded from a line is done,
  reads that line again (File Seek), so the rest of the line still runs.
  Kernels before 23 December 2026 skipped the rest of such a line in a
  file: `fload a.fs  fload b.fs` there loaded only `a.fs`, and said
  nothing. `[if].fs`, which reads lines of the file itself, keeps their
  start in the same place (4 bytes, low first, at FLOAD's buffer + 260 +
  4 * the file's channel). It looks first whether the kernel keeps them:
  on an older kernel it says so when it is made ("a kernel older than 23
  December 2026") and leaves those bytes alone.
- Known limit, not fixed: the block words of the full kernel read a block
  on file channel 2, which is also the channel of a file that `fload`
  loads 2 deep (and closes channel 2 afterwards). A block read (`block`,
  `list`, `load`) from such a file can end that file early or read the
  block as blank.
- `remote.fs` defines every marker that is older than itself again, so
  that it switches the remote console off before the words go: `-game`
  typed with WiFi loaded after the game words takes WiFi and the remote
  console out too, and says nothing more to the PC.

- The kernel asks before it calls a word unknown: when the cell at
  `useraddr @ 46 +` holds the xt of a word `( c-addr u -- c-addr u false
  | true )`, the text interpreter hands it every name that is not in the
  word lists, before it tries it as a number (not while compiling).
  True means that the word has been dealt with. `neo-min.fs` loads
  overlays with it.
- The kernel's phrase optimizer keeps what it needs in the user page
  after the two hooks: where the last number compiled starts
  (`useraddr @ 48 +`), its value (50) and where it ends (52).
- The kernel has a compile hook for `opt.fs`: when the cell at
  `useraddr @ 44 +` holds the xt of a word `( x what -- )`, the compiler's
  loop hands every number (what 0), double number (2) and word (1, with
  its nt) to it instead of compiling it; `quit` sets it back to 0.
- Tali kernels up to release v1.4 crash on a stack underflow (a
  lone `.`, say) when the console's output goes through a Forth word, as
  with `remote.fs` or in the editor's console: garbage on the screen,
  then nothing. The kernels built from this branch print the message.
- Tali kernels before 18 December 2026 (releases up to v1.4) have a bug
  that shows with `0 nc-limit !` (code compiled as calls, as `game.fs`
  and `edit.fs` do to stay small): in a word of 256 bytes or more, a
  `do` ... `loop` runs only once and may crash. Keep such words shorter,
  or use the newer kernel.
- When typing a line, **Up** and **Down** recall the last 8 input lines
  (as Ctrl-P and Ctrl-N do), and the line can then be edited with
  Backspace; Left, Right and other control keys are ignored.
- `fload` reads the file one byte at a time through the firmware's file
  API and passes each line to `EVALUATE`, so `\` comments and both LF and
  CR/LF line endings work; lines are cut at 255 characters. It can load
  any Forth source file, not only this one. If a line has an error,
  loading stops at that line. A file can `fload` other files, up to 6
  files deep (`autoexec.fs` loading `wifi.fs`, for example), and a line
  can hold several: `fload a.fs  fload b.fs` loads both, in a file too.
- Cells are drawn with user-definable character 192 (a rounded block).
  If you prefer plain characters, type `char O to live-char` before
  `life`.
- Opening a tool (an overlay: `help`, `locate`, `bt`, `debug` ...) and
  closing it again walk the word list: the overlay's check that the word
  below it is still there, and `-tools`. In `neo-min.fs` these walks are
  in code since 24 December 2026; in the dev session (about 440 words)
  an overlay comes in in 5 ms of 65C02 time (74 ms before) and goes out
  in 10 to 17 ms (156 to 172 ms), and `help dup` takes 66 ms of 65C02
  time (286 ms). On the board `help dup` takes 0.49 s now (1.07 s
  before); the rest of it is the firmware's file calls, `help.ovl`'s
  File Load (0.22 s) and the reads in `help.idx` and `help.txt`.
- WiFi and the remote console in code (24 December 2026), with
  `neo-min.fs`, in the emulator: `wifi.fs` keeps 2361 bytes (4738
  before), `remote.fs` 2679 (3945), and 23903 bytes are free after the
  development start-up (20260). 65C02 code takes the bytes from the
  firmware 256 at a time and sorts them into lines and the data of
  `+IPD` and `+HTTPCLIENT`, and makes the commands; the remote console's
  EMIT and KEY, its output buffer and its ring are code too. The
  commands and the answers share one 256-byte line: a command is sent
  whole before its answer is read. What it costs is time at the start,
  for the assembler: `wifi.fs` takes 3.0 s of 65C02 time instead of 1.5
  s (about 1 s of it the ESP32's answers), `remote.fs` 2.1 s (2.0), the
  start from `dev.img` 10.8 s (7.4). Without `neo-min.fs` (the plain
  `autoexec.fs`) `code.fs` stays in and the three files take 0.7 KB more
  than before (full kernel: 23937 bytes free instead of 24621).
- Tried and left out: loading the resident part of `wifi.fs` and
  `remote.fs` at the start as a ready binary, to save those seconds. The
  code holds the addresses of the kernel's words, of `neo-min.fs` and of
  its own data, so such a file fits one kernel and one start-up only; it
  would need the check and the making again that `dev.img` has, for 2 to
  3 s.
- Tried and left out: keeping the tools' overlays in the firmware's store
  after their first use, so that they come from there and not from the
  stick. Only the File Load (0.22 s on the board for `help.ovl`) would
  go, the code would be in every start-up (about 200 bytes for one copy,
  the last tool used; about 400 for all of them), and beside the
  editor's 17 KB in the store's free part there are 4.4 KB, room for one
  of them.
- Speed, random soup in the Neo6502 emulator (6.5 MHz 65C02):

  | Word       | Generations/s | CPU cycles per generation    |
  |------------|---------------|------------------------------|
  | `life`     | about 2.4     | about 2.7 million            |
  | `life-asm` | about 35      | about 190,000 (plus drawing) |

  Only the cells that change are redrawn.
- `life-asm` shows Forth and assembler mixed in one file. Tali's built-in
  assembler is used inside colon definitions between `[` and `]`
  (`evolve-asm` and `plot-asm`). It counts the neighbours, applies the
  rules and draws the changed cells through the firmware API itself;
  everything else is shared with `life`. It uses zero page `$80`-`$92`,
  which Tali leaves free.
- To remove the game from the dictionary, type `-life`.
