\ game.fs - words for games in mode 9 for Tali Forth 2 on the Neo6502:
\ a frame loop, the pad, 64 actors moved and compared in assembler,
\ pictures drawn in the source text, numbers and text on the screen.
\   fload neo-min.fs  fload layers.fs  fload game.fs
\ Remove with -game.  An example: stars.fs
\
\ An actor is one object (sprite) of mode 9 with a position in the game's
\ world, a speed, a box that others can touch, a kind (0: free) and a
\ time.  Once a frame  frame  moves them all, puts them on the screen
\ where the camera sees them, shows the result and reads the pad:
\   begin  ( the game's rules )  frame  again
\ Forth is too slow to visit every actor in every frame (a word takes
\ about 6 microseconds, a frame has 16000).  So an actor flies on by
\ itself, and when its time has run out the word of its kind is called
\ ( on-time ) to turn it, make it fire, show its next picture and set the
\ next time; or the actor just ends then, or when it leaves the screen.
\ Actor 0 is in front of the others, and on a line that is too full the
\ last ones are left out.  Objects 0-3 are not actors: text and numbers.

marker -game
decimal
\ Calls instead of inline copies (NC-LIMIT 0): half the size.  A game's
\ rules can do the same; what has to be fast is in assembler here.
variable game-nc   nc-limit @ game-nc !   0 nc-limit !

\ ---- Random numbers -------------------------------------------------------
variable seed   ticks drop 1 or seed !   \ never 0; rnd16, rnd: below

\ ---- The pad: keyboard or a USB controller --------------------------------
1 constant p-left    2 constant p-right   4 constant p-up   8 constant p-down
16 constant p-a      32 constant p-b      64 constant p-x   128 constant p-y
$1000 constant p-select   $2000 constant p-start  \ (controllers only)
$f0 constant p-fire                      \ any of A B X Y
variable pad-now   variable pad-new
: pads ( -- bits )                       \ keyboard and all controllers; above
  joy  joy-count 0 ?do i 1+ joy@ $ff00 and or loop ;   \ bit 7 what a
defer pad-source   ' pads is pad-source  \ controller's driver gives besides.
                                         \ Another word may play: see stars.fs
: pad-read ( -- )   pad-source dup pad-now @ invert and pad-new !  pad-now ! ;
: held? ( bits -- f )   pad-now @ and 0<> ;      \ down now
: pressed? ( bits -- f )   pad-new @ and 0<> ;   \ down since this frame

\ ---- Actors ---------------------------------------------------------------
\ 19 bytes each, kept as 19 rows of 64 so that the assembler reaches them
\ with an index.  Positions and speeds are 16.8 and 8.8 numbers: a speed
\ of 256 is one pixel a frame.
64 constant #actors
4 constant obj0                          \ actor n is object n + 4
create actors  #actors 19 * allot
: a-kind ( n -- a )   actors + ;                 \ 0: free
: a-xf ( n -- a )   [ actors 64 + ] literal + ;  \ x: part of a pixel,
: a-xl ( n -- a )   [ actors 128 + ] literal + ; \ low byte,
: a-xh ( n -- a )   [ actors 192 + ] literal + ; \ high byte
: a-yf ( n -- a )   [ actors 256 + ] literal + ;
: a-yl ( n -- a )   [ actors 320 + ] literal + ;
: a-yh ( n -- a )   [ actors 384 + ] literal + ;
: a-vxl ( n -- a )   [ actors 448 + ] literal + ;
: a-vxh ( n -- a )   [ actors 512 + ] literal + ;
: a-vyl ( n -- a )   [ actors 576 + ] literal + ;
: a-vyh ( n -- a )   [ actors 640 + ] literal + ;
: a-w ( n -- a )   [ actors 704 + ] literal + ;  \ the box, in pixels: at
: a-h ( n -- a )   [ actors 768 + ] literal + ;  \ x y, this wide and high
: a-ox ( n -- a )   [ actors 832 + ] literal + ; \ the picture starts this
: a-oy ( n -- a )   [ actors 896 + ] literal + ; \ far left of and above it
: a-time ( n -- a )   [ actors 960 + ] literal + ;   \ frames to its time, 0: none
: a-flags ( n -- a )   [ actors 1024 + ] literal + ; \ 1: ends off the screen,
                                         \ 2: ends when its time has come
: a-v1 ( n -- a )   [ actors 1088 + ] literal + ;    \ the game's own
: a-v2 ( n -- a )   [ actors 1152 + ] literal + ;

variable camx   variable camy            \ the world's point at the top left
create due #actors allot   variable #due \ those whose time has come
: aobj ( n -- object )   obj0 + ;

\ ---- The assembler part ---------------------------------------------------
: lo ( u -- c )   255 and ;              : hi ( u -- c )   8 rshift ;
: >fwd ( -- a )   here 1- ;              \ after "0 bxx": its operand
: fwd> ( a -- )   here over 1+ - swap c! ;   \ it branches to here
: ^ ( "name" -- a )   0 ' execute ;      \ where an actors' row starts
0 value m1   0 value m2   0 value m3   0 value m4
hex  a0 constant zo   a2 constant zt   a4 constant zu   a6 constant zsx
a7 constant zd   a8 constant zn   a9 constant zlo   aa constant zhi
ab constant zr   decimal

assembler-wordlist >order

\ What is used all the time, in assembler: Tali's stack is in the zero
\ page at X, the top cell at 0 and 1.
: rnd16 ( -- u )                         \ xorshift 7 9 8
  [ seed 1+ lda  lsr.a  seed lda  ror.a  seed 1+ eor  seed 1+ sta
    ror.a  seed eor  seed sta  seed 1+ eor  seed 1+ sta
    dex dex  seed lda  0 sta.zx  seed 1+ lda  1 sta.zx ] ;
: at@ ( n -- x y )
  [ 0 ldy.zx  ^ a-xl lda.y  0 sta.zx  ^ a-xh lda.y  1 sta.zx
    dex dex  ^ a-yl lda.y  0 sta.zx  ^ a-yh lda.y  1 sta.zx ] ;
: at! ( x y n -- )
  [ 0 ldy.zx  2 lda.zx  ^ a-yl sta.y  3 lda.zx  ^ a-yh sta.y
    4 lda.zx  ^ a-xl sta.y  5 lda.zx  ^ a-xh sta.y
    inx inx inx inx inx inx ] ;
: speed! ( vx vy n -- )
  [ 0 ldy.zx  2 lda.zx  ^ a-vyl sta.y  3 lda.zx  ^ a-vyh sta.y
    4 lda.zx  ^ a-vxl sta.y  5 lda.zx  ^ a-vxh sta.y
    inx inx inx inx inx inx ] ;
: alive? ( n -- f )
  [ 0 ldy.zx  ^ a-kind lda.y  2 beq  $FF lda.#  0 sta.zx  1 sta.zx ] ;

\ Macros: the same code for x and for y.  The assembler's words act at
\ once, also in a definition, so a macro is text for  evaluate.
: move, ( f v -- )                       \ position + speed
  to m2 to m1
  s" 0 ldy.#  m2 64 + lda.x  1 bpl  dey" evaluate
  s" clc  m1 lda.x  m2 adc.x  m1 sta.x" evaluate
  s" m1 64 + lda.x  m2 64 + adc.x  m1 64 + sta.x" evaluate
  s" tya  m1 128 + adc.x  m1 128 + sta.x" evaluate ;
: screen, ( l cam off zp -- )            \ zp: position - camera - offset
  to m4 to m3 to m2 to m1
  s" sec  m1 lda.x  m2 sbc  tay" evaluate
  s" m1 64 + lda.x  m2 1+ sbc  m4 1+ sta.z" evaluate
  s" sec  tya  m3 sbc.x  m4 sta.z  2 bcs  m4 1+ dec.z" evaluate ;
: inside, ( zp limit -- )                \ on the screen or within 64 pixels
  to m2 to m1                            \ of it: goes on; else returns 1
  s" clc  m1 lda.z  64 adc.#  tay  m1 1+ lda.z  0 adc.#" evaluate
  s" 0 beq >fwd  1 cmp.#  3 beq  1 lda.# rts" evaluate
  s" m2 cpy.#  3 bcc  1 lda.# rts  fwd>" evaluate ;
: axis, ( l size -- )                    \ returns with carry clear if the
  to m2 to m1                            \ boxes of X and Y are apart here
  s" sec  m1 lda.x  m1 sbc.y  zd sta.z" evaluate
  s" m1 64 + lda.x  m1 64 + sbc.y  0 bmi >fwd" evaluate
  s" 2 beq  clc rts   zd lda.z  m2 cmp.y  2 bcc  clc rts" evaluate
  s" 0 bra >fwd  swap fwd>" evaluate
  s" $FF cmp.#  2 beq  clc rts   zd lda.z  2 bne  clc rts" evaluate
  s" $FF eor.#  inc.a  m2 cmp.x  2 bcc  clc rts  fwd>" evaluate ;

: (kill) ( X: actor, zo: its object )
  [ ^ a-kind stz.x  9 ldy.#  zo lda.ziy  $80 ora.#  zo sta.ziy ] ;
: (off?) ( zt zu: where it shows -- A, zero flag: 0 if it is near )
  [ zt $C0 inside,  zu $70 inside,  0 lda.# ] ;
: (actor) ( X: actor, zo: its object )
  [ ^ a-xf ^ a-vxl move,   ^ a-yf ^ a-vyl move,
    ^ a-time lda.x  0 beq >fwd  ^ a-time dec.x  0 bne >fwd
      ^ a-flags lda.x  2 and.#  3 beq  ' (kill) jmp
      #due ldy  txa  due sta.y  #due inc
    fwd> fwd>
    ^ a-xl camx ^ a-ox zt screen,   ^ a-yl camy ^ a-oy zu screen,
    0 ldy.#  zt lda.z  zo sta.ziy  iny  zt 1+ lda.z  zo sta.ziy
    iny  zu lda.z  zo sta.ziy  iny  zu 1+ lda.z  zo sta.ziy
    ^ a-flags lda.x  1 and.#  1 bne  rts
    ' (off?) jsr  3 beq  ' (kill) jmp ] ;
: actors-step ( -- )                     \ move all, and where they show
  [ zsx stx.z  objs obj0 16 * + dup lo lda.#  zo sta.z  hi lda.#  zo 1+ sta.z
    #due stz  0 ldx.#
    -->  ^ a-kind lda.x  3 beq  ' (actor) jsr
      clc  zo lda.z  16 adc.#  zo sta.z  2 bcc  zo 1+ inc.z
      inx  #actors cpx.#  <b bne
    zsx ldx.z ] ;

: (box?) ( X Y: actors -- carry set: their boxes touch )
  [ ^ a-xl ^ a-w axis,   ^ a-yl ^ a-h axis,  sec ] ;
: (hit) ( zn: actor, zlo zhi: others -- zr: one that touches it, or 255 )
  [ zsx stx.z  zn ldx.z  zlo ldy.z
    -->  zhi cpy.z  0 bcs >fwd
      ^ a-kind lda.y  0 beq >fwd
      ' (box?) jsr  0 bcs >fwd
      swap fwd>  iny  rot <b bra
    swap fwd>  255 ldy.#
    fwd>  zr sty.z  zsx ldx.z ] ;
: (free) ( zlo zhi: actors -- zr: the first free one, or 255 )
  [ zlo ldy.z
    -->  zhi cpy.z  0 bcs >fwd
      ^ a-kind lda.y  0 beq >fwd
      iny  rot <b bra
    swap fwd>  255 ldy.#
    fwd>  zr sty.z ] ;

previous

: rnd ( n -- 0..n-1 )   rnd16 um* nip ;
: box! ( w h ox oy n -- )
  >r  r@ a-oy c!  r@ a-ox c!  r@ a-h c!  r> a-w c! ;
: shape! ( map bank w h n -- )   aobj obj-shape! ;   \ as obj-shape!
: look! ( flags colour set n -- )   aobj obj-look! ; \ as obj-look!
: kill ( n -- )   0 over a-kind c!  aobj obj-hide ;
: spawn ( kind lo hi -- n true | false )   \ the first free one of lo..hi-1
  zhi c!  zlo c!  (free)  zr c@ dup 255 = if 2drop false exit then
  >r  r@ a-kind c!  0 r@ a-xf c!  0 r@ a-yf c!  0 0 r@ speed!
  0 r@ a-time c!  0 r@ a-flags c!  r@ aobj obj-show  r> true ;
create kinds 16 cells allot   kinds 16 cells erase
: on-time ( xt kind -- )   cells kinds + ! ;     \ kinds 1-15: xt ( n -- )
: events ( -- )                          \ for the actors whose time has come
  #due c@ 0 ?do
    due i + c@  dup a-kind c@ 15 and cells kinds + @  ?dup if execute else drop then
  loop ;
: actors-off ( -- )
  actors #actors 19 * erase  #actors 0 do i aobj obj-hide loop
  0 camx !  0 camy ! ;
: hit ( n lo hi -- m true | false )      \ the first of lo..hi-1 that n
  zhi c!  zlo c!  zn c!  (hit)           \ touches (n itself too, if it is
  zr c@ dup 255 = if drop false else true then ;    \ one of them).  n may
  \ be a free actor: a box put somewhere to see what is there

\ ---- The frame ------------------------------------------------------------
variable t                               \ frames since game-on
variable slow                            \ frames the game was too slow for
variable spare                           \ time left in the last frame: the
variable frame#                          \ turns of the loop that waits
: frame ( -- )
  actors-step  events  hr-flip
  0 begin 1+ hr 1+ c@ 0= until spare !
  hr 5 + c@ dup frame# @ - 255 and 1- slow +!  frame# !
  pad-read  1 t +! ;
: still ( -- )                           \ a frame in which nothing moves:
  hr-flip  begin hr 1+ c@ 0= until        \ for a pause
  hr 5 + c@ frame# !  pad-read ;
: game-on ( -- )                         \ mode 9, nothing on the screen
  lores9  objs #objs 16 * erase  obj0 #actors + objects  actors-off
  obj0 0 do i obj-hide loop
  0 t !  0 pad-now !  0 pad-new !  hr-flip hr-wait  hr 5 + c@ frame# !  0 slow ! ;
: game-off ( -- )   layers-off ;

\ ---- Sound effects that can be turned off:  quiet on -----------------------
variable quiet   0 quiet !
: fx ( effect channel -- )   quiet @ if 2drop else sfx then ;
: on ( a -- )   true swap ! ;            : off ( a -- )   false swap ! ;

\ ---- Text and numbers: objects 0-3, in front of all ------------------------
\ The text is shown from where it is, so it has to stay: a string in a
\ colon definition or a buffer, not one typed at the keyboard.
: label ( c-addr u x y n -- )
  >r  r@ obj-xy!  0 swap 1 r@ obj-shape!  $60 15 $FF r@ obj-look!  r> obj-show ;
: digits ( u addr n -- )                 \ u as n digits at addr
  tuck + swap 0 ?do  1- >r  0 10 um/mod swap [char] 0 + r@ c!  r>  loop 2drop ;

\ ---- Memory for tiles and glyphs ------------------------------------------
\ A set is 2048 bytes of the graphics RAM ($20-$2F) or the video RAM
\ ($40-$64); glyphs and tiles are numbered from the start of their set.
variable set#   variable glyph#
: >far ( addr u offset bank -- ior )     \ bank 1 graphics RAM, 2 3 video
  dup 1 = if drop $90 else $7E + then  rot >r  0 -rot r> blit ;
: set-far ( n size -- offset bank )      \ item n of this size in the set
  *  set# @ 31 and 2048 * +  set# @ 32 / ;
: glyphs ( set first -- )   glyph# !  set# ! ;   \ where pictures go

\ ---- Colours in the source ------------------------------------------------
\   64 inks: ship-colours     for pictures that are shown with colour 64
\   ink 20 24 48              a picture's 1 (colour 65): red green blue
\   ink 60 80 140             its 2 ..
\ ship-colours  then sets them.  The editor's picture editor (pixels.fs)
\ shows a picture in the colours that are above it in the file.
variable inks^
: inks: ( colour "name" -- )
  create  here inks^ !  1+ c, 0 c,
  does> ( -- )   dup c@ swap 1+ count 0 ?do
    dup c@ over 1+ c@ 2 pick 2 + c@  4 pick i + palette!  3 +
  loop 2drop ;
: ink ( "r g b" -- )
  3 0 do parse-name evaluate c, loop  inks^ @ 1+ dup c@ 1+ swap c! ;

\ ---- Pictures in the source -----------------------------------------------
\ 16 colours: a row is a word of the digits 0-9 a-f, . or 0 for a hole,
\ after a | each.    $28 0 glyphs
\   2 2 picture: ball            a word  ball ( -- map 0 w h )  for shape!
\   | ....3333........           16 rows of 16
\ 16 tile: 5  or  8 tile: 5      tile 5 of the set, 16 or 8 rows follow
\ They are sent to their set as the file loads: to the graphics RAM, as
\ the video RAM is the screen until game-on.  A program may draw instead:
\   2 2 picture: ball  ( n x row ) pix! ..  pic-end
variable pic^                            \ up to 32 x 32 pixels, in the free
: pic ( -- a )   pic^ @ ;                \ memory: 512 bytes while one is made
variable pic-w   variable pic-h   variable pic-row   variable pic-do
variable pic-n
: pic-start ( w h xt -- )
  pic-do !  pic-h !  pic-w !  0 pic-row !  here 512 + pic^ !  pic 512 erase ;
: nibble ( char -- n )
  dup [char] . = if drop 0 exit then
  dup [char] a < if [char] 0 - else [char] a - 10 + then  15 and ;
: pix! ( n x row -- )
  pic-w @ 2/ * over 2/ + pic + >r
  1 and if r@ c@ $F0 and or else 16 * r@ c@ $0F and or then  r> c! ;
: pic-end ( -- )   pic-do @ execute ;       \ after drawing with pix!
: | ( "row" -- )
  parse-name pic-w @ min 0 ?do  dup i + c@ nibble  i pic-row @ pix!  loop drop
  1 pic-row +!  pic-row @ pic-h @ = if pic-end then ;
create gbuf 32 allot
: glyph> ( cx cy -- )                    \ a cell of the picture to the set
  8 0 do
    2dup 8 * i + pic-w @ 2/ * swap 4 * + pic +  gbuf i 4 * +  4 move
  loop 2drop
  gbuf 32  glyph# @ 32 set-far >far drop  1 glyph# +! ;
: pic-glyphs ( -- )
  pic-h @ 8 / 0 do  pic-w @ 8 / 0 do  i j glyph>  loop loop ;
: picture: ( w h "name" -- )             \ w x h cells of 8 x 8
  create  2dup swap c, c,  2dup * 0 ?do glyph# @ i + c, loop
  swap 8 * swap 8 *  ['] pic-glyphs pic-start
  does> ( -- map 0 w h )   dup 2 + 0 rot dup c@ swap 1+ c@ ;
: pic-tile ( -- )
  pic  pic-w @ dup * 2/  pic-n @ over set-far >far drop ;
: tile: ( size "n" -- )                  \ size 8 or 16
  parse-name evaluate pic-n !  dup ['] pic-tile pic-start ;

game-nc @ nc-limit !
cr .( Game words loaded; remove with -game) cr
