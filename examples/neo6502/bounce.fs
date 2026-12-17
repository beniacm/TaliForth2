\ bounce.fs - bouncing balls with hardware sprites, for Tali Forth 2 on
\ the Neo6502.  The ball images are drawn in Forth and copied into the
\ graphics RAM with >gfx, so no .gfx file is needed.
\
\ Needs neo-more.fs (for >gfx and gfx-header):
\   fload neo-more.fs   fload bounce.fs   bounce
\ Any key stops it.  Remove it again with:  -bounce

marker -bounce
decimal

12 constant balls               \ sprites 0-11
6 constant images               \ one ball image a colour
create colours 1 c, 2 c, 4 c, 5 c, 6 c, 3 c,

\ ---- Images ---------------------------------------------------------------
\ A 16x16 sprite image is 128 bytes, 4 bits a pixel, the left pixel in the
\ high nibble; colour 0 is transparent.

create img 128 allot
: pix! ( colour x y -- )        \ set one pixel of img
  8 * over 2/ + img +  swap 1 and
  if dup c@ $f0 and rot or else dup c@ $0f and rot 4 lshift or then
  swap c! ;
: sq ( n -- n*n )   dup * ;
: dist2 ( x y c -- n )          \ squared distance of pixel x y from c,c
  >r 2* 1+ r@ - sq  swap 2* 1+ r> - sq + ;   \ in half pixels
: ball ( colour -- )            \ draw a ball with a highlight into img
  img 128 erase
  16 0 do 16 0 do
    i j 16 dist2 225 < if                    \ radius 7.5 pixels
      i j 11 dist2 20 < if 15 else dup then  i j pix!
    then
  loop loop drop ;
: make-images ( -- )            \ the images go to the graphics RAM
  0 images 0 gfx-header drop              \ 0 tiles, 6 sprites, 0 big
  images 0 do
    colours i + c@ ball
    img  256 i 128 * +  128 >gfx drop      \ sprite images from 256
  loop ;

\ ---- Movement -------------------------------------------------------------

create bx balls cells allot   create by balls cells allot
create vx balls cells allot   create vy balls cells allot
: th ( n addr -- addr' )   swap cells + ;
variable seed
: random ( n -- 0..n-1 )   seed @ 31421 * 6927 + dup seed !  um* nip ;
: either ( n -- +n | -n )   2 random if negate then ;
: launch ( -- )                 \ random places and speeds
  ticks drop seed !
  balls 0 do
    288 random 16 + i bx th !   208 random 16 + i by th !
    4 random 1+ either i vx th !   3 random 1+ either i vy th !
  loop ;
: step ( pos speed-addr low high -- pos' )   \ move, bounce off the edges
  2>r  dup @ rot +                          ( addr pos )
  dup r@ >  over 2r@ drop <  or             \ past high or below low?
  if over dup @ negate swap ! then          \ then turn round
  nip 2r> rot min max ;
: move-ball ( n -- )
  dup bx th @  over vx th  8 311 step  over bx th !
  dup by th @  over vy th  8 231 step  over by th !
  dup bx th @  over by th @  rot dup images mod swap sprite ;
: next-frame ( -- )   frames drop begin frames drop over <> until drop ;

: bounce ( -- )
  page  sprites-reset  make-images  launch
  ." Bouncing sprites - any key stops"
  begin next-frame  balls 0 do i move-ball loop  key? until
  key drop  sprites-reset  page ;

cr .( Bounce loaded: type  bounce) cr
