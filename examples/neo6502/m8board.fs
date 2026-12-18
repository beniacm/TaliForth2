\ m8board.fs - mode 8 on the board: 80x60 text from the video RAM in two
\ windows, a label and three objects of 16 colours over it.
\   fload neo-min.fs  fload layers.fs  fload m8board.fs  m8
\ Any key ends; then status, lines with objects left out, and (timing
\ build of the firmware) late lines, the longest line and the mean.
marker -m8
decimal
create buf 80 allot
create cells4  0 c, 1 c, 2 c, 3 c,
variable t8
: paper! ( c n -- )   obj 11 + c! ;
: text-rows ( -- )
  60 0 do
    80 0 do  i j + 96 mod 32 +  buf i + c!  loop
    buf  i 80 *  80 >vram drop
    80 0 do  j i 8 / + 15 mod 1+  j 20 / 16 * +  buf i + c!  loop
    buf  i 80 * $1400 +  80 >vram drop
  loop ;
: glyphs4 ( -- )
  4 0 do
    32 0 do  i 4 / j + 7 mod 1+ 17 *  buf i + c!  loop
    buf  i 32 * $4000 +  32 >gfx drop
  loop
  255 60 60 65 palette!  255 160 40 66 palette!  255 240 90 67 palette!
  90 230 90 68 palette!  80 200 255 69 palette!  120 120 255 70 palette!
  230 110 230 71 palette! ;
: scene ( -- )
  hires8  text-rows  glyphs4
  0 2 $1400 2 0 text
  0 2 $1400 2 1 text   400 split!
  s" NEO6502  MODE 8" dup >r drop 0 r> 1 0 obj-shape!
  $10 15 $FF 0 obj-look!  4 0 paper!  260 20 0 obj-xy!
  4 1 do  cells4 0 2 2 i obj-shape!  1 64 $28 i obj-look!  loop
  4 objects  hr-flip hr-wait ;
: move8 ( -- )
  1 t8 +!
  t8 @ 2* 600 mod  100  1 obj-xy!
  600 t8 @ 3 * 600 mod -  220  2 obj-xy!
  t8 @ 600 mod  340 t8 @ 4 / 31 and +  3 obj-xy!
  0  t8 @ 2/ 127 and  1 scroll! ;
: m8 ( -- )
  scene  begin  hr-wait move8 hr-flip  key? until  key drop
  hr 2 + c@  hr 3 + c@  hr 24 + @  hr 26 + @  hr 28 + @
  layers-off  ." mean " . ." longest " . ." late " . ." dropped " . ." status " . ;
