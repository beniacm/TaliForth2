\ gradient.fs - what the Neo6502 palette can do, for Tali Forth 2.
\ Every pixel is a byte that picks one of 256 palette entries, and each
\ entry can be any colour.  Changing an entry recolours every pixel that
\ uses it at once, so whole pictures move without drawing anything.
\
\   fload gradient.fs
\   gradient     240 lines in 240 colours, a rainbow scrolling through
\   swatches     all 256 entries at once: red across, green down,
\                blue fading in and out
\ Any key stops each one; the normal palette comes back afterwards.
\ Remove it again with:  -gradient
\ Needs only the words built into the .neo.

marker -gradient
decimal

\ ---- Rainbow table ---------------------------------------------------------
\ 240 hues, 3 bytes each: six ramps of 40 steps, red-yellow-green-cyan-
\ blue-magenta and back to red.

240 constant hues
create rainbow hues 3 * allot
: rgb! ( r g b n -- )   3 * rainbow +  tuck 2 + c!  tuck 1+ c!  c! ;
: hue>rgb ( h -- r g b )
  40 /mod swap 255 40 */            ( seg up )
  255 over -  swap rot              ( down up seg )
  case
    0 of nip 255 swap 0 endof       \ red    -> yellow
    1 of drop 255 0 endof           \ yellow -> green
    2 of nip 0 255 rot endof        \ green  -> cyan
    3 of drop 0 swap 255 endof      \ cyan   -> blue
    4 of nip 0 255 endof            \ blue   -> magenta
    5 of drop 255 0 rot endof       \ magenta -> red
  endcase ;
: make-rainbow ( -- )   hues 0 do i hue>rgb i rgb! loop ;

\ ---- Helpers ---------------------------------------------------------------

: next-frame ( -- )   frames drop begin frames drop over <> until drop ;
: done ( -- )   key drop  0 solid  palette-reset  page ;

\ ---- gradient --------------------------------------------------------------
\ Screen line y is drawn once, in colour 16+y.  Then only the palette
\ changes: entry 16+y gets rainbow colour (y+offset) mod 240.

: lines ( -- )   240 0 do  i 16 + colour  0 i 319 i draw-line  loop ;
: rainbow-at ( offset -- )
  hues 0 do
    dup i + hues mod 3 * rainbow +       ( offset addr )
    dup c@ over 1+ c@ rot 2 + c@  i 16 + palette!
  loop drop ;
: gradient ( -- )
  make-rainbow  page  lines
  0 begin  dup rainbow-at  next-frame  2 + hues mod  key? until
  drop done ;

\ ---- swatches --------------------------------------------------------------
\ A 16x16 grid of 20x15 boxes, box (x,y) in colour 16y+x.  Its palette
\ entry gets red x*17, green y*17 and a blue that rises and falls.

: boxes ( -- )
  1 solid
  16 0 do 16 0 do
    j 16 * i + colour
    i 20 *  j 15 *  over 19 +  over 14 +  rect
  loop loop ;
: blue-at ( b -- )
  256 0 do  i 15 and 17 *  i 4 rshift 17 *  2 pick  i palette!  loop drop ;
: swatches ( -- )
  page  boxes
  0 begin  dup 255 and  over 256 and if 255 swap - then  blue-at
           next-frame  4 +  key? until
  drop done ;

cr .( Gradient loaded: type  gradient  or  swatches) cr
