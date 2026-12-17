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

   The file loads near the top of memory (at `$AB00` for the current
   build) and starts by itself, leaving about 40 KB for your Forth words.

3. Load the game:

   ```
   fload life.fs
   ```

   It prints `Life loaded: type  life  or  life-asm`.

   `fload` is a native word in `taliforth-neo6502.neo` built from this
   repository (see `platform/neo6502/platform_words.asm`, about 210 bytes).
   If your Tali build says `fload` is undefined (an older or other build),
   type in the loader from `fload.fs` first. The comment lines can be left
   out; the rest is:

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
