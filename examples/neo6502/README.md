# Game of Life for Tali Forth 2 on the Neo6502

Conway's Game of Life in Forth, with an optional 65C02 assembler core,
for Tali Forth 2 on the Olimex
Neo6502 and Neo6502kbd. The world fills the text screen (52 x 29 cells on
the default 53 x 30 console) and wraps around at the edges. It drives the
screen, keyboard and timer through the Neo6502 firmware API at `$FF00`.

| File        | What it is                                                   |
|-------------|--------------------------------------------------------------|
| `life.fs`   | the Game of Life: `life` (all Forth) and `life-asm`          |
| `fload.fs`  | `fload` to type in, for Tali builds without it built in     |
| `fs2blk.fs` | `fs>blocks`: copies a source file into blocks (see below)     |
| `neo-more.fs` | the less common firmware API words (see below)           |

## What you need

- A Neo6502 or Neo6502kbd with a USB stick (or SD card) for storage.
- Tali Forth 2 as a `.neo` executable. Build it from the top of this
  repository (needs Python 3, GNU make and 64tass):

  ```
  make taliforth-neo6502.neo
  ```

## Running it

1. Copy `taliforth-neo6502.neo` and `life.fs` to the root of the USB stick
   and plug it into the Neo6502.

2. At the Neo6502 BASIC prompt, start Tali Forth:

   ```
   load "taliforth-neo6502.neo"
   ```

   The file loads near the top of memory (at `$A300` for the current
   build) and starts by itself, leaving about 38 KB for your Forth words.

3. Load the game:

   ```
   fload life.fs
   ```

   It prints `Life loaded: type  life  or  life-asm`.

   `fload` is a native word in `taliforth-neo6502.neo` built from this
   repository (see `platform/neo6502/platform_words.asm`, about 210 bytes).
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

## Trying it in the emulator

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

## Keys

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
| Sound | `beep`, `tone ( Hz time channel -- )` (time in 1/100 s), `sound ( Hz time slide type volume channel -- )` (type 0 square, 1 noise; volume 0-100), `sfx ( effect channel -- )`, `sound? ( channel -- notes )`, `sound-reset` |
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
blitter (`blit`, `blit-rect`, `blit-image`), tilemaps, hotkeys and more,
each with its stack effect in the file. It also shows how to wrap any
other call with `api:`.

The words in the image are each a call of a small engine with a
descriptor of the parameters (about 15-20 bytes per word); all of it adds
about 1.7 KB to Tali. The code is in `platform/neo6502/platform_neoapi.asm`.

## Notes

- `fload` reads the file one byte at a time through the firmware's file
  API and passes each line to `EVALUATE`, so `\` comments and both LF and
  CR/LF line endings work; lines are cut at 255 characters. It can load
  any Forth source file, not only this one. If a line has an error,
  loading stops at that line. `fload` cannot be used inside a file that
  is being loaded with `fload`.
- Cells are drawn with user-definable character 192 (a rounded block).
  If you prefer plain characters, type `char O to live-char` before
  `life`.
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
