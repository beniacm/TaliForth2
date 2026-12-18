\ stars.fs - a small shooter, to show the game words: two layers of stars
\ over a sky from the copper, a ship, saucers and darts, shots, explosions.
\   fload neo-min.fs  fload layers.fs  fload game.fs  fload sound.fs
\   fload stars.fs  stars
\ Arrow keys or W A S D move, Z or O fires; Esc ends.  On a USB controller
\ any of the four buttons fires, Start pauses, Select with Start ends.
\ auto on  lets it play by itself,  quiet on  without sound.  Remove with
\ -stars.

marker -stars
decimal
variable stars-nc   nc-limit @ stars-nc !   0 nc-limit !     \ small code

\ ---- Sounds and the music (sound.fs) -------------------------------------
instrument: zap     saw  0 5 0 0 adsr  -1900 sweep  170 loud
instrument: bang    noise  0 8 0 0 adsr  -300 sweep
instrument: crunch  noise  0 10 0 0 adsr  -160 sweep
instrument: lead    pulse  1 6 9 5 adsr  96 width  40 5 swing  5 22 18 vibrato  150 loud
instrument: bass    triangle  0 5 12 3 adsr  200 loud
instrument: minor   pulse  0 8 6 6 adsr  64 width  3 7 22 arp  -50 pan  80 loud
instrument: major   pulse  0 8 6 6 adsr  64 width  4 7 22 arp  -50 pan  80 loud
instrument: kick    triangle  0 5 0 0 adsr  -600 sweep  200 loud
instrument: hat     noise  0 2 0 0 adsr  60 pan  60 loud
song: tune  132 tempo
  lead instr  bass instr  minor instr  major instr  kick instr  hat instr
  0 part  m" i0 o5 l8 q7 { a4 e a >c4< b a  g4 d g b4 a g"
          m" f4 c f a4 g f  e4. e16 f16 g4 e4"
          m" a4 >c e< a4 >c e  d4< b >d g4 d< b"
          m" >c4< a >c f4 e c< b4. b16 >c16 d4< b4 }"
  1 part  m" i1 o2 l8 q6 { [[a >a<]4 [g >g<]4 [f >f<]4 [e >e<]4]2 }"
  2 part  m" o4 l2 { [i2 a&2 i3 g&2 i3 f&2 i2 e&2]2 }"
  3 part  m" l8 { i4 o3 c i5 o8 c c c i4 o3 c i5 o8 c16 c16 c c }"
;song
: snd ( inst note -- )   quiet @ if 2drop else note then ;

\ ---- Pictures: glyphs in the graphics RAM from $4000 ----------------------
$28 0 glyphs
64 inks: ship-inks
ink 20 24 48
ink 60 80 140
ink 110 140 210
ink 190 215 255
ink 255 255 255
ink 80 230 255
ink 230 60 50
ink 255 160 40
ink 255 240 120
2 2 picture: ship
| .......11.......
| ......1451......
| ......1461......
| .....136631.....
| .....136631.....
| ....13444431....
| .1..13444431..1.
| .1.1234444321.1.
| 1712344444432171
| 1312334444332131
| 1322233443322231
| 1221.123321.1221
| .11...1881...11.
| ......1991......
| .......88.......
| ................
1 1 picture: shot
| ...99...
| ..9559..
| ..9559..
| ..9889..
| ..9889..
| ...88...
| ...77...
| ........
80 inks: saucer-inks
ink 40 10 40
ink 130 30 110
ink 210 60 170
ink 255 140 220
ink 255 255 255
ink 120 255 120
ink 255 230 90
2 2 picture: saucer
| ................
| .....111111.....
| ...1123333211...
| ..123344443321..
| .12334555543321.
| .12345566554321.
| 1233456666543321
| 1234444444444321
| 1272272272272271
| .11222222222211.
| ...1112222111...
| .....116611.....
| ......1661......
| .......11.......
| ................
| ................
96 inks: dart-inks
ink 50 15 10
ink 150 30 20
ink 230 60 40
ink 255 150 50
ink 255 235 120
ink 90 230 255
2 2 picture: dart
| 1..............1
| 11............11
| 121..........121
| 1321...11...1231
| 13321.1441.12331
| 1333211451123331
| 1343321441233431
| .13433344333431.
| ..134336633431..
| ...1343663431...
| ....13433431....
| .....134431.....
| ......1441......
| ......1551......
| .......11.......
| ................
1 1 picture: bolt
| ........
| ..1441..
| .145541.
| .455554.
| .455554.
| .145541.
| ..1441..
| ........
: ring ( hole r -- )                     \ a ball of fire, hot in the middle
  dup *  swap dup *  16 0 do 16 0 do
    i 8 - dup *  j 8 - dup * +           ( r2 h2 d2 )
    dup 3 pick <  over 3 pick < 0=  and
    if 4 * 2 pick / 5 swap - else drop 0 then  i j pix!
  loop loop 2drop ;
112 inks: fire-inks
ink 120 20 10
ink 220 50 20
ink 255 140 30
ink 255 220 90
ink 255 255 230
2 2 picture: boom0   0 4 ring pic-end
2 2 picture: boom1   0 7 ring pic-end
2 2 picture: boom2   5 8 ring pic-end

$24 0 glyphs                             \ three stars, tiles of 8 x 8
14 inks: text-inks
ink 255 255 255
48 inks: far-inks
ink 120 120 150
ink 70 80 140
ink 130 110 90
32 inks: near-inks
ink 255 255 255
ink 150 190 255
ink 255 240 170
8 tile: 1
| ........
| ........
| ...1....
| ........
| ........
| ........
| ........
| ........
8 tile: 2
| ........
| ........
| ........
| ........
| ........
| ......2.
| ........
| ........
8 tile: 3
| ........
| ...3....
| ..313...
| ...3....
| ........
| ........
| ........
| ........

\ ---- Colours --------------------------------------------------------------
: paint ( -- )
  ship-inks saucer-inks dart-inks fire-inks near-inks far-inks text-inks ;
create sky                               \ colour 16, down the screen
  16 cu-bank   2 4 24 0 cu-set   36 14 66 120 0 cu-grad
  120 cu-wait  110 36 60 120 0 cu-grad   cu-end

\ ---- The stars: two maps of 64 x 32 cells in the graphics RAM -------------
: scratch ( -- a )   here 1024 + ;       \ 4 KB of the free memory
: field ( stars offset -- )
  scratch 4096 erase
  swap 0 do  3 rnd 1+  64 rnd 32 rnd 64 * + 2* scratch + !  loop
  scratch swap 4096 >gfx drop ;

\ ---- The game: actor 0 the ship, 1-8 its shots, 9-32 enemies, 33-48
\ their bolts, 49-62 explosions, 63 the pilot's feeler -------------------------
variable score   variable ships   variable cool   variable wait
variable safe    variable next    variable ex     variable ey
variable auto    0 auto !
create score$ 12 allot   s" SCORE 000000" score$ swap move
create ships$ 7 allot    s" SHIPS 3" ships$ swap move
: .score ( -- )   score @ score$ 6 + 6 digits ;
: .ships ( -- )   ships @ ships$ 6 + 1 digits ;

: fighter ( -- )
  1 0 1 spawn if >r
    ship r@ shape!  $21 64 $28 r@ look!  10 10 3 3 r@ box!  155 200 r> at!
  then ;
: steer ( -- )
  0 alive? if
    0 at@  p-up held? if 2 - then  p-down held? if 2 + then  24 max 222 min
    swap   p-left held? if 2 - then  p-right held? if 2 + then  3 max 307 min
    swap 0 at!
  then ;
: fire ( -- )
  cool @ ?dup if 1- cool ! exit then
  0 alive?  p-fire held? and if
    2 1 9 spawn if >r
      shot r@ shape!  $21 64 $28 r@ look!  4 8 2 0 r@ box!
      0 at@ 8 - swap 3 + swap r@ at!  0 -1536 r@ speed!  1 r> a-flags c!
      zap 98 snd  8 cool !
  then then ;

: enemy-fire ( n -- )
  at@ ey ! ex !
  5 33 49 spawn if >r
    bolt r@ shape!  $21 96 $28 r@ look!  4 4 2 2 r@ box!  1 r@ a-flags c!
    ex @ 4 +  ey @ 12 +  r@ at!
    0 at@ drop ex @ - 0< if -256 else 256 then  768 r> speed!
  then ;
: saucer-turn ( n -- )                   \ its time has come: the other
  dup a-v1 c@ 1 xor  2dup swap a-v1 c!   \ way, and one in three fires
  if 200 else -200 then  256 2 pick speed!
  32 over a-time c!
  3 rnd 0= if enemy-fire else drop then ;
' saucer-turn 3 on-time
: launch ( -- )                          \ a saucer or a dart at the top
  2 rnd 3 +  9 33 spawn if >r
    280 rnd 12 +  -14 r@ at!  12 12 2 2 r@ box!  1 r@ a-flags c!
    r@ a-kind c@ 3 = if
      saucer r@ shape!  $21 80 $28 r@ look!  0 256 r@ speed!
      2 rnd r@ a-v1 c!  32 rnd 1+ r@ a-time c!
    else
      dart r@ shape!  $21 96 $28 r@ look!
      0 at@ drop  r@ at@ drop  -  2*  640 r@ speed!      \ at the ship
    then  r> drop
  then ;
: waves ( -- )
  next @ ?dup if 1- next ! else
    launch  44 score @ 16 / - 10 max next !  then ;

: boom ( n -- )                          \ where actor n is
  at@ ey ! ex !
  6 49 63 spawn if >r
    boom0 r@ shape!  $21 112 $28 r@ look!  0 0 2 2 r@ box!
    ex @ ey @ r@ at!  0 r@ a-v1 c!  6 r> a-time c!  bang 52 snd
  then ;
: boom-on ( n -- )                       \ its next picture, or the end
  dup a-v1 c@ 1+  2dup swap a-v1 c!
  dup 3 = if drop kill exit then
  1 = if boom1 else boom2 then  4 pick shape!  6 swap a-time c! ;
' boom-on 6 on-time
: shots ( -- )
  9 1 do  i alive? if  i 9 33 hit if
      dup boom kill  i kill  10 score +!  .score
  then then loop ;
: crash ( -- )
  safe @ ?dup if                         \ a new ship blinks, nothing hurts
    1- dup safe !  4 and if 0 aobj obj-hide else 0 aobj obj-show then  exit
  then
  0 alive? if  0 9 49 hit if
      kill  0 boom  0 kill  crunch 45 snd  -1 ships +!  .ships  90 wait !
  then then ;
: revive ( -- )
  wait @ ?dup if  1- dup wait !  0= if
      ships @ if fighter 120 safe ! else 2 obj-show then
  then then ;

: new-game ( -- )
  actors-off  0 score !  3 ships !  .score .ships  2 obj-hide
  0 cool !  0 wait !  120 safe !  30 next !  fighter ;
: again? ( -- )                          \ the game is over: fire starts one
  ships @ 0=  wait @ 0=  and if  p-fire pressed? if new-game then  then ;
variable done
: keys ( -- )                            \ Esc, or Select with Start, ends
  inkey 27 =  p-select held? p-start held? and  or if true done ! then ;
: pause ( -- )                           \ Start on a controller, and again
  p-start pressed? 0= if exit then
  3 obj-show  quiet @ 0= if pause-song then
  begin still keys  p-start pressed?  p-select held? or  done @ or until
  3 obj-hide  quiet @ 0= if resume-song then ;

\ The game plays itself.  Actor 63 is never used: it is a box put above
\ the ship to feel what comes down at it, so that the ship gets out of the
\ way; else the ship goes under an enemy further up, firing.
variable sx
: feel ( x y w h -- n true | false )    \ w h up to 255
  0 0 63 box!  63 at!  63 9 49 hit ;
: pilot ( -- bits )
  ships @ 0= if  t @ 64 and if p-a else 0 then exit  then
  0 at@ swap sx !                        ( y )
  p-a  sx @ 20 -  2 pick 70 -  50 90 feel if
    at@ drop  sx @ <  sx @ 280 < and  sx @ 30 < or    \ away, not into a wall
    if p-right or else p-left or then
  else
    sx @ 127 -  2 pick 270 -  254 200 feel if
      at@ drop  sx @ swap -  dup 3 > if drop p-left or else -3 < if p-right or then then
    then
  then  nip ;

: set-up ( -- )
  90 0 field  50 $1000 field  paint
  game-on  sky copper!  16 back!
  0 1 $56 $24 1 0 tiles   48 0 base!
  $1000 1 $56 $24 1 1 tiles   32 1 base!
  score$ 12 8 4 0 label   ships$ 7 256 4 1 label
  s" GAME OVER - PRESS FIRE" 72 112 2 label
  s" PAUSED" 136 112 3 label  3 obj-hide ;
: stars ( -- )
  auto @ if ['] pilot else ['] pads then is pad-source
  set-up new-game  quiet @ 0= if tune play-song then
  false done !
  begin
    steer fire waves shots crash revive again? pause
    0 t @ 2/ negate 0 scroll!   0 t @ negate 1 scroll!
    frame keys
  done @ until
  stop-song  ['] pads is pad-source  game-off ;

stars-nc @ nc-limit !
cr .( Stars loaded: type  stars   or  auto on stars) cr
