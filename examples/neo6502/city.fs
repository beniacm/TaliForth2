\ city.fs - a night city with paper lanterns: two scrolling tile layers,
\ 48 objects, a text line and a copper sky, all made here by the program.
\   fload neo-more.fs  fload layers.fs  fload city.fs  city
\ Any key stops.  Remove with -city.

marker -city
decimal

variable seed   ticks drop 1 or seed !
: rnd ( n -- 0..n-1 )
  seed @ 31421 * 6927 + dup seed !  um* nip ;

\ ---- Tiles, 8x8, 16 colours: a byte is 2 pixels, the left one high ------
create tile 32 allot
variable tile#   0 tile# !
: tile-fill ( c -- )   dup 16 * +  tile 32 rot fill ;
: dot ( c x y -- )
  4 * over 2/ + tile +  swap 1 and if
    dup c@ $F0 and rot or  else  dup c@ $0F and rot 16 * or  then swap c! ;
: box ( c x1 y1 x2 y2 -- )               \ x2 y2 not included
  rot ?do  2dup swap ?do  2 pick i j dot  loop  loop  2drop drop ;
: tile, ( -- )   tile  tile# @ 32 *  32 >vram drop  1 tile# +! ;
: make-tiles ( -- )
  0 tile# !
  0 tile-fill tile,                              \ 0 nothing
  1 tile-fill tile,                              \ 1 wall
  1 tile-fill 2 2 1 6 5 box tile,                \ 2 a lit window
  1 tile-fill 3 2 1 6 5 box tile,                \ 3 a dark window
  0 tile-fill 4 5 2 dot tile,                    \ 4 stars
  0 tile-fill 5 1 6 dot tile,                    \ 5
  1 tile-fill 6 0 0 8 1 box tile, ;              \ 6 the edge of a roof

\ ---- Maps, 64 x 32 cells of 2 bytes --------------------------------------
create map 4096 allot
: cell! ( tile x y -- )   64 * + 2* map + ! ;
: wall ( -- tile )   9 rnd dup 2 < if drop 2 else 4 < if 3 else 1 then then ;
: column ( x top -- )
  2dup 6 -rot cell!
  32 swap 1+ ?do  wall over i cell!  loop  drop ;
variable top
: building ( x w top -- )                \ w columns, no further than 63
  top !  over + 64 min swap ?do  i top @ column  loop ;
: stars ( -- )
  60 0 do  2 rnd 4 +  64 rnd  20 rnd  cell!  loop ;
: far-city ( -- )
  map 4096 erase  stars
  0 begin dup 64 < while  3 6 rnd + 2dup + >r  14 8 rnd + building  r> repeat drop
  map $8000 4096 >vram drop ;
: near-city ( -- )
  map 4096 erase
  0 begin dup 64 < while  4 5 rnd + 2dup + 2 + >r  18 9 rnd + building  r> repeat drop
  map $9000 4096 >vram drop ;

\ ---- A lantern, 16 x 16, 4 glyphs ----------------------------------------
: shade ( x y -- c )                     \ 0 outside, else 1 (edge) to 7
  8 - dup *  swap 8 - dup * 2* +  dup 80 > if drop 0 else 12 / 7 swap - then ;
: glyph ( n -- )
  8 0 do 8 0 do
    i over 1 and 8 * +  j 2 pick 2/ 8 * +  shade  i j dot
  loop loop
  tile swap 32 * $7800 + 32 >gfx drop ;
: make-lantern ( -- )   4 0 do  i glyph  loop ;
create cells4   0 c, 1 c, 2 c, 3 c,

\ ---- Colours -------------------------------------------------------------
: night-colours ( -- )
  52 44 84 33 palette!   255 196 90 34 palette!   30 26 56 35 palette!
  200 210 255 36 palette!   140 150 220 37 palette!   80 70 120 38 palette!
  18 16 34 49 palette!   255 224 130 50 palette!   34 32 58 51 palette!
  44 40 72 54 palette!
  8 0 do                                 \ red, orange and pink lanterns
    120 i 19 * +  20 i 24 * +  10 i 10 * +  64 i + palette!
    130 i 17 * +  60 i 26 * +  10 i 16 * +  80 i + palette!
    110 i 20 * +  20 i 20 * +  60 i 24 * +  96 i + palette!
  loop  255 255 255 15 palette! ;
create sky                               \ colour 32 from line to line
  32 cu-bank   8 10 38 0 cu-set   70 30 92 110 0 cu-grad
  110 cu-wait  226 104 70 70 0 cu-grad   cu-end

\ ---- The show ------------------------------------------------------------
48 constant lanterns
create lx lanterns cells allot   create ly lanterns cells allot
create sway  0 c, 1 c, 3 c, 4 c, 5 c, 4 c, 3 c, 1 c,
variable t
: set-up ( -- )
  make-tiles  far-city  near-city  make-lantern  night-colours
  lores9  sky copper!
  $8000 2 $56 $40 0 0 tiles   32 0 base!
  $9000 2 $56 $40 1 1 tiles   48 1 base!   1 1 opaque-from
  s" NEO6502  2 LAYERS  48 LANTERNS" dup >r drop 0 r> 1 0 obj-shape!
  $60 15 $FF 0 obj-look!   40 8 0 obj-xy!
  lanterns 0 do
    336 rnd lx i cells + !   256 rnd ly i cells + !
    cells4 0 2 2 i 1+ obj-shape!
    i 3 mod if $21 else $01 then  i 3 mod 16 * 64 +  $2F  i 1+ obj-look!
  loop  lanterns 1+ objects ;
: lantern ( n -- )                       \ rises, those in front faster
  >r  lx r@ cells + @  t @ 8 / r@ + 7 and sway + c@ +  16 -
  ly r@ cells + @  r@ 3 mod 1+ 2/ 1+ -  dup 0< if 256 + then
  dup ly r@ cells + !  16 -  r> 1+ obj-xy! ;
: frame ( -- )
  hr-wait  1 t +!
  t @ 2/ 0 0 scroll!   t @ 2* 0 1 scroll!
  lanterns 0 do i lantern loop  hr-flip ;
: city ( -- )   set-up  begin frame key? until  key drop  layers-off ;

cr .( City loaded: type  city) cr
