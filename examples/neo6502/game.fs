\ game.fs - words for games in mode 9 for Tali Forth 2 on the Neo6502:
\ a frame loop, the pad, 64 actors moved and compared by words that the
\ optimizing compiler makes (opt.fs: needed while this file loads, as
\ opt.ovl or opt.fs, with 11 KB free), numbers and text on the screen.
\ Pictures, colours and tunes that are written in a source file need
\ art.fs while that file loads.
\   fload neo-min.fs  fload layers.fs  fload game.fs
\ Remove with -game.  An example: stars.fs
\
\ An actor is one object (sprite) of mode 9 with a position in the game's
\ world, a speed, a box that others can touch, a kind (0: free) and a
\ time.  Once a frame  frame  moves them all, puts them on the screen
\ where the camera sees them, shows the result and reads the pad:
\   begin  ( the game's rules )  frame  again
\ A game's rules are too slow to visit every actor in every frame (a
\ word takes about 6 microseconds, a frame has 16000).  So an actor flies
\ on by itself, and when its time has run out the word of its kind is called
\ ( on-time ) to turn it, make it fire, show its next picture and set the
\ next time; or the actor just ends then, or when it leaves the screen.
\ Actor 0 is in front of the others, and on a line that is too full the
\ last ones are left out.  Objects 0-3 are not actors: text and numbers.

marker -game
decimal
\ Calls instead of inline copies (NC-LIMIT 0): half the size.  A game's
\ rules can do the same; what has to be fast is made with  opt:  here.
variable game-nc   nc-limit @ game-nc !   0 nc-limit !

\ ---- Random numbers -------------------------------------------------------
variable seed   ticks drop 1 or seed !   \ never 0; rnd16, rnd: below

\ ---- The pad: keyboard or a USB controller --------------------------------
1 constant p-left    2 constant p-right   4 constant p-up   8 constant p-down
16 constant p-a      32 constant p-b      64 constant p-x   128 constant p-y
$1000 constant p-select   $2000 constant p-start  \ (controllers only)
$f0 constant p-fire                      \ any of A B X Y
variable pad-now   variable pad-new
variable pad-extra   0 pad-extra !       \ one more pad: a word ( -- bits ),
                                         \ as the remote console's (remote.fs)
: pads ( -- bits )                       \ keyboard and all controllers; above
  joy  joy-count 0 ?do i 1+ joy@ $ff00 and or loop     \ bit 7 what a
  pad-extra @ ?dup if execute or then ;  \ controller's driver gives besides.
defer pad-source   ' pads is pad-source
                                         \ Another word may play: see stars.fs
: pad-read ( -- )   pad-source dup pad-now @ invert and pad-new !  pad-now ! ;
: held? ( bits -- f )   pad-now @ and 0<> ;      \ down now
: pressed? ( bits -- f )   pad-new @ and 0<> ;   \ down since this frame

\ ---- Actors ---------------------------------------------------------------
\ 19 bytes each, kept as rows: 11 rows of 64 bytes, then 4 rows of 64
\ cells.  A row is reached with the actor's number (a byte row) or twice
\ that (a cell row) as an index, which is what the 65C02 is good at.
\ Positions are whole pixels with a fraction of 1/256 beside them, speeds
\ are 8.8 numbers: a speed of 256 is one pixel a frame (127 at most).
64 constant #actors
4 constant obj0                          \ actor n is object n + 4
create actors  #actors 19 * allot
: a-kind ( n -- a )   [ actors ] literal + ;         \ 0: free
: a-xf ( n -- a )   [ actors 64 + ] literal + ;      \ x and y: the part
: a-yf ( n -- a )   [ actors 128 + ] literal + ;     \ of a pixel
: a-w ( n -- a )   [ actors 192 + ] literal + ;  \ the box, in pixels: at
: a-h ( n -- a )   [ actors 256 + ] literal + ;  \ x y, this wide and high
: a-ox ( n -- a )   [ actors 320 + ] literal + ; \ the picture starts this
: a-oy ( n -- a )   [ actors 384 + ] literal + ; \ far left of and above it
: a-time ( n -- a )   [ actors 448 + ] literal + ;   \ frames to its time, 0: none
: a-flags ( n -- a )   [ actors 512 + ] literal + ;  \ 1: ends off the screen,
                                         \ 2: ends when its time has come
: a-v1 ( n -- a )   [ actors 576 + ] literal + ;     \ the game's own
: a-v2 ( n -- a )   [ actors 640 + ] literal + ;
: a-x ( 2n -- a )   [ actors 704 + ] literal + ;     \ the cell rows
: a-y ( 2n -- a )   [ actors 832 + ] literal + ;
: a-vx ( 2n -- a )   [ actors 960 + ] literal + ;
: a-vy ( 2n -- a )   [ actors 1088 + ] literal + ;

variable camx   variable camy            \ the world's point at the top left
create due #actors allot   variable #due \ those whose time has come
: aobj ( n -- object )   obj0 + ;
objs obj0 16 * + constant aobjs          \ the objects of the actors

: rnd16 ( -- u )                         \ xorshift 7 9 8
  seed @  dup 7 lshift xor  dup 9 rshift xor  dup 8 lshift xor  dup seed ! ;
: rnd ( n -- 0..n-1 )   rnd16 um* nip ;

\ ---- What is used all the time: made by the optimizing compiler (opt.fs,
\ here only while this file loads).  It is Forth, written so that the
\ compiler can keep to the 65C02's ways: the actor at work is a byte in
\ the zero page, and  ia c@ a-time c@  becomes  LDY ia  LDA row,Y ---------
overlay opt
hex
a0 constant zo                           \ the object of the actor at work
a2 constant ia   a3 constant ia2         \ its number, and twice that
a4 constant ib   a5 constant ib2         \ another actor
a6 constant zw   a8 constant zv          \ for the moment
aa constant ex0  ac constant ex1  ae constant ey0    \ a box: left, right, top
decimal

opt: at@ ( n -- x y )   2* zw c!  zw c@ a-x @  zw c@ a-y @ ;
opt: at! ( x y n -- )   2* zw c!  zw c@ a-y !  zw c@ a-x ! ;
opt: speed! ( vx vy n -- )   2* zw c!  zw c@ a-vy !  zw c@ a-vx ! ;
opt: alive? ( n -- f )   a-kind c@ 0<> ;

opt: (kill) ( -- )                       \ actor ia with its object zo
  0 ia c@ a-kind c!  zo @ 9 + c@ 128 or  zo @ 9 + c! ;
opt: (actor) ( -- )                      \ a frame of actor ia
  ia c@ a-xf c@  ia2 c@ a-vx @ +  zw !   \ the part of a pixel + the speed:
  zw c@  ia c@ a-xf c!                   \ the new part, and whole pixels
  zw 1+ c@  ia2 c@ a-x +!
  zw 1+ c@ 127 > if -256 ia2 c@ a-x +! then      \ (they were negative)
  ia c@ a-yf c@  ia2 c@ a-vy @ +  zw !
  zw c@  ia c@ a-yf c!
  zw 1+ c@  ia2 c@ a-y +!
  zw 1+ c@ 127 > if -256 ia2 c@ a-y +! then
  ia c@ a-time c@ if
    ia c@ a-time c@ 1-  ia c@ a-time c!
    ia c@ a-time c@ 0= if                \ its time has come
      ia c@ a-flags c@ 2 and if (kill) exit then
      ia c@  #due c@ due + c!  #due c@ 1+ #due c!
    then
  then
  ia2 c@ a-x @ camx @ -  zw !            \ where the camera sees it
  zw @  ia c@ a-ox c@ -  zw !   zw @  zo @ !
  ia2 c@ a-y @ camy @ -  zv !
  zv @  ia c@ a-oy c@ -  zv !   zv @  zo @ 2 + !
  ia c@ a-flags c@ 1 and if              \ it ends 64 pixels off the screen
    zw @ 64 +  zw !   zw @ 448 u< 0= if (kill) exit then
    zv @ 64 +  zv !   zv @ 368 u< 0= if (kill) exit then
  then ;
opt: actors-step ( -- )                  \ move all, and where they show
  aobjs zo !  0 #due !  0 ia c!  0 ia2 c!
  begin
    ia c@ a-kind c@ if (actor) then
    16 zo +!  ia c@ 1+ ia c!  ia2 c@ 2 + ia2 c!
  ia c@ #actors = until ;

opt: hit ( n lo hi -- m true | false )   \ the first of lo..hi-1 whose box
  rot dup ib c!  2* ib2 c!               \ that of n touches (n itself too,
  ib2 c@ a-x @ dup ex0 !  ib c@ a-w c@ +  ex1 !      \ if it is one of
  ib2 c@ a-y @ dup ey0 !  ib c@ a-h c@ +  zv !       \ them).  n may be a
  ia c!  dup ib c!  2* ib2 c!            \ free actor: a box put somewhere
  begin  ib c@ ia c@ u< while            \ to see what is there
    ib c@ a-kind c@ if
      ib2 c@ a-x @ ex1 @ < if
        ib2 c@ a-x @  ib c@ a-w c@ +  zw !   ex0 @ zw @ < if
          ib2 c@ a-y @ zv @ < if
            ib2 c@ a-y @  ib c@ a-h c@ +  zw !   ey0 @ zw @ < if
              ib c@ true exit
      then then then then
    then
    ib c@ 1+ ib c!  ib2 c@ 2 + ib2 c!
  repeat  false ;
opt: (free) ( lo hi -- n | 255 )         \ the first free one of lo..hi-1
  ia c!  ib c!
  begin  ib c@ ia c@ u< while
    ib c@ a-kind c@ 0= if ib c@ exit then
    ib c@ 1+ ib c!
  repeat  255 ;

: box! ( w h ox oy n -- )
  >r  r@ a-oy c!  r@ a-ox c!  r@ a-h c!  r> a-w c! ;
: shape! ( map bank w h n -- )   aobj obj-shape! ;   \ as obj-shape!
: look! ( flags colour set n -- )   aobj obj-look! ; \ as obj-look!
: kill ( n -- )   0 over a-kind c!  aobj obj-hide ;
: spawn ( kind lo hi -- n true | false )   \ the first free one of lo..hi-1
  (free) dup 255 = if 2drop false exit then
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

\ ---- The frame ------------------------------------------------------------
variable t                               \ frames since game-on
variable slow                            \ frames the game was too slow for
variable spare                           \ time left in the last frame: the
variable frame#                          \ turns of the loop that waits
: frame ( -- )
  actors-step  events  hr-flip
  0 begin 1+ hr 1+ c@ 0= until spare !
  hr 5 + c@ dup frame# @ - 255 and 1- slow +!  frame# !
  pad-read  1 t +!  ?break ;             \ Ctrl+C stops any game
: still ( -- )                           \ a frame in which nothing moves:
  hr-flip  begin hr 1+ c@ 0= until        \ for a pause
  hr 5 + c@ frame# !  pad-read  ?break ;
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

\ ---- What colours and pictures do when they are used: they are made by
\ inks:  and  picture:  of art.fs, which need not stay in memory ----------
: (inks) ( -- )                          \ the colours of an  inks:  word
  r> 1+  dup c@ swap 1+ count 0 ?do
    dup c@ over 1+ c@ 2 pick 2 + c@  4 pick i + palette!  3 +
  loop 2drop ;
: (picture) ( -- map 0 w h )   r> 1+  dup 2 + 0 rot dup c@ swap 1+ c@ ;

-tools
game-nc @ nc-limit !
cr .( Game words loaded; remove with -game) cr
