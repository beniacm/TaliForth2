\ quarry-art.fs - how the game in quarry.fs sounds and looks: its
\ instruments and tune, its tiles and colours, the shapes of its stones.
\   fload neo-min.fs  fload layers.fs  fload game.fs  fload sound.fs
\   fload quarry-art.fs  fload quarry.fs  quarry
\ Remove with -quarry-art (quarry.fs goes with it).

marker -quarry-art
fload art.fs                             \ the words this is written with
decimal
variable qart-nc   nc-limit @ qart-nc !   0 nc-limit !       \ small code

\ ---- Sounds and the tune (sound.fs) ---------------------------------------
instrument: tick    pulse  0 2 0 0 adsr  64 width  80 loud
instrument: thud    triangle  0 4 0 0 adsr  -500 sweep  200 loud
instrument: chime   pulse  0 7 0 0 adsr  64 width  4 7 30 arp  140 loud
instrument: cheer   pulse  0 9 0 0 adsr  96 width  5 12 40 arp  170 loud
instrument: rumble  noise  0 9 0 0 adsr  -200 sweep
instrument: lead    pulse  1 6 9 5 adsr  96 width  40 5 swing  5 22 18 vibrato
instrument: bass    triangle  0 5 12 3 adsr  200 loud
instrument: minor   pulse  0 8 6 6 adsr  64 width  3 7 22 arp  -50 pan  70 loud
instrument: major   pulse  0 8 6 6 adsr  64 width  4 7 22 arp  -50 pan  70 loud
instrument: kick    triangle  0 5 0 0 adsr  -600 sweep  200 loud
instrument: hat     noise  0 2 0 0 adsr  60 pan  50 loud
song: worksong  138 tempo
  lead instr  bass instr  minor instr  major instr  kick instr  hat instr
  0 part  m" i0 o4 l8 { e4 a b >c4< b a  g4 e g a2  f4 a >c d4 c< a"
          m" b4 g b >d2<  >e4 d c< b4 a g  a4 >c< a e2"
          m" f4 e d e4 g# b  a2. r4 }"
  1 part  m" i1 o2 l8 q6 { [a >a<]4 [e >e<]4 [f >f<]4 [g >g<]4 [a >a<]8"
          m" [d >d<]2 [e >e<]2 [a >a<]4 }"
  2 part  m" o4 { i2 a1 i2 e1 i3 f1 i3 g1 i2 a1 i2 a1 i2 d2 i3 e2 i2 a1 }"
  3 part  m" l8 { i4 o3 c i5 o8 c i4 o3 c16 c16 i5 o8 c"
          m" i4 o3 c i5 o8 c c c }"
;song
: snd ( inst note -- )   quiet @ if 2drop else note then ;
: music ( song -- )   quiet @ if drop else play-song then ;

\ ---- Tiles: set $24.  0 a hole, 1 a block (in a stone's colours), 2 the
\ well, 3 wall, 4 rubble, 5 gold, 6 a row that breaks, 7-9 dust ------------
$24 0 glyphs
48 inks: rock-inks                       \ tiles 2-6 are shown in these
ink 12 10 18
ink 34 30 46
ink 50 44 52
ink 92 84 92
ink 150 140 140
ink 52 40 34
ink 96 76 60
ink 140 116 92
ink 150 96 20
ink 240 190 40
ink 255 245 150
ink 255 255 255
ink 190 190 210
32 inks: dust-inks
ink 110 96 110
ink 80 70 90
ink 170 150 140
8 tile: 0
| ........
| ........
| ........
| ........
| ........
| ........
| ........
| ........
8 tile: 1
| 33333332
| 32222241
| 32222241
| 32222241
| 32222241
| 32222241
| 24444441
| 21111111
8 tile: 2
| 11111111
| 11111111
| 11111111
| 11111111
| 11111111
| 11111111
| 11111111
| 11111112
8 tile: 3
| 55555554
| 54444443
| 54444443
| 54444443
| 54444443
| 54444443
| 54444443
| 43333333
8 tile: 4
| 67776677
| 78876788
| 78766877
| 66677776
| 77668876
| 78867786
| 77767766
| 66676676
8 tile: 5
| 67776677
| 789aa988
| 79abba97
| 69abbba6
| 79aabba6
| 789aaa86
| 77899766
| 66676676
8 tile: 6
| cccccccc
| cccccccc
| cccccccc
| cccccccc
| cccccccc
| cccccccc
| cccccccc
| dddddddd
8 tile: 7
| ........
| ........
| ...1....
| ........
| ........
| ........
| ........
| ........
8 tile: 8
| ........
| ........
| ........
| ........
| ......2.
| .....2..
| ........
| ........
8 tile: 9
| ........
| ..3.....
| .3.3....
| ..3.....
| ........
| ........
| ........
| ........

\ Map cells: the tile, + 1024 * the colours (48: 3; a stone's: 4-10)
$0c02 constant empty   $0c03 constant wall   $0c04 constant rubble
$0c05 constant gold    $0c06 constant glow

\ The colours of the seven stones, 16 from 64 on each: 1 the edge, 2 the
\ stone, 3 its light side, 4 its dark side
create hues   60 c, 200 c, 200 c,   230 c, 190 c, 70 c,   170 c, 90 c, 210 c,
  80 c, 190 c, 90 c,   215 c, 70 c, 60 c,   70 c, 110 c, 220 c,
  230 c, 130 c, 50 c,
: tint ( a n d -- r g b )                \ its colour * n / d
  2>r  dup c@ 2r@ */  swap 1+ dup c@ 2r@ */  swap 1+ c@ 2r> */ ;
: paint ( -- )
  rock-inks dust-inks  255 240 200 15 palette!
  7 0 do  i 3 * hues +  i 16 * 64 + >r
    dup 1 3 tint r@ 1+ palette!   dup 1 1 tint r@ 2 + palette!
    dup 2 3 tint r@ 4 + palette!
    dup c@ 2/ 127 +  over 1+ c@ 2/ 127 +  rot 2 + c@ 2/ 127 +  r> 3 + palette!
  loop ;
create dusk                              \ colour 16, down the screen
  16 cu-bank   10 14 26 0 cu-set   40 30 40 120 0 cu-grad
  120 cu-wait  96 56 30 120 0 cu-grad   cu-end

\ The seven stones in their four turns: four blocks each in a square of
\ 4 x 4, a digit a block (4 * its row + its column)
create shapes
  $7654 ,  $ea62 ,  $ba98 ,  $d951 ,   \ a bar
  $6521 ,  $6521 ,  $6521 ,  $6521 ,   \ a square
  $6541 ,  $9651 ,  $9654 ,  $9541 ,   \ a tee
  $5421 ,  $a651 ,  $9865 ,  $9540 ,   \ a step
  $6510 ,  $9652 ,  $a954 ,  $8541 ,   \ the other step
  $6540 ,  $9521 ,  $a654 ,  $9851 ,   \ a hook
  $6542 ,  $a951 ,  $8654 ,  $9510 ,   \ the other hook

-tools                                   \ and out again
qart-nc @ nc-limit !
cr .( The art of the quarry is loaded; next:  fload quarry.fs) cr
