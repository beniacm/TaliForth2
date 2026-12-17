\ retro.fs - PET and C64 style screens for Tali Forth 2 on the Neo6502.
\ Needs the beniacm firmware with "retro screens" (graphics functions 68
\ and 69) and neo-more.fs:   fload neo-more.fs  fload retro.fs
\
\ The firmware draws a 40x25 screen kept in 6502 memory, once a frame
\ when anything changed, like the PET's screen or the C64's VIC-II:
\   1 PET text                     2 C64 text
\   3 C64 multicolour text         4 C64 extended background colour text
\   5 C64 bitmap (320x200)         6 C64 multicolour bitmap (160x200)
\ The registers below are read every frame, so changing a colour or the
\ mode is just a store.  Colours are palette entries 0-15: c64-palette
\ sets those to the C64's colours.  Remove with -retro.

marker -retro
decimal

5 68 api: retro-screen ( regs -- ior )   0 w, ;in ior, ;api  \ 0: stop
5 69 api: retro-update ( flag -- )   0 b, ;in ;api      \ draw now

create retro-regs 12 allot   retro-regs 12 erase
: retro-mode ( n -- )   retro-regs c! ;
: retro-screen! ( addr -- )   retro-regs 1+ ! ;       \ 1000 codes
: retro-chars! ( addr -- )   retro-regs 3 + ! ;       \ glyphs / bitmap
: retro-colour! ( addr -- )   retro-regs 5 + ! ;      \ 1000 colours
: retro-border ( c -- )   retro-regs 7 + c! ;
: retro-bg ( c n -- )   retro-regs 8 + + c! ;         \ n = 0..3
: retro-on ( mode -- )   retro-mode  retro-regs retro-screen drop ;
: retro-off ( -- )   0 retro-mode  0 retro-screen drop  page ;

\ The C64's colours ("Pepto" values) in palette entries 0-15.
create c64-rgb
  $00 c, $00 c, $00 c,   $ff c, $ff c, $ff c,   $68 c, $37 c, $2b c,
  $70 c, $a4 c, $b2 c,   $6f c, $3d c, $86 c,   $58 c, $8d c, $43 c,
  $35 c, $28 c, $79 c,   $b8 c, $c7 c, $6f c,   $6f c, $4f c, $25 c,
  $43 c, $39 c, $00 c,   $9a c, $67 c, $59 c,   $44 c, $44 c, $44 c,
  $6c c, $6c c, $6c c,   $9a c, $d2 c, $84 c,   $6c c, $5e c, $b5 c,
  $95 c, $95 c, $95 c,
: c64-palette ( -- )
  16 0 do  c64-rgb i 3 * +  dup c@ over 1+ c@ rot 2 + c@  i palette!  loop ;

\ A PET screen at $8000 like the real one, with the PET's character set
\ loaded from petchar.bin (the first 1 KB of the PET character ROM, e.g.
\ characters-2.901447-10.bin from VICE; not included, it is Commodore's).
: pet-screen ( -- )
  $8000 retro-screen!  $7c00 retro-chars!
  s" petchar.bin" $7c00 file-load if ." no petchar.bin" cr exit then
  $8000 1000 bl fill  0 retro-border  0 0 retro-bg  2 1 retro-bg
  1 retro-on ;
: pet-chars ( -- )   256 0 do i  $8000 i +  c! loop ;   \ all 256 codes
\ Try it:  pet-screen pet-chars   and back with  retro-off
\ While a retro screen is on, it covers the console (also error messages).

cr .( Retro screens loaded: see retro.fs) cr
