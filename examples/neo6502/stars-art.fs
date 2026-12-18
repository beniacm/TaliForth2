\ stars-art.fs - what the shooter in stars.fs looks and sounds like: its
\ instruments and tunes, its pictures and colours, its two maps of stars.
\   fload neo-min.fs  fload layers.fs  fload game.fs  fload sound.fs
\   fload stars-art.fs  fload stars-big.fs  fload stars.fs  stars
\ In three files so that each can be fetched, worked on and loaded again
\ on the board with the tools in memory.  Remove with -stars-art (the
\ other two go with it).

marker -stars-art
fload art.fs                             \ the words this is written with
decimal
variable art-nc   nc-limit @ art-nc !   0 nc-limit !         \ small code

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
instrument: ding    pulse  0 7 0 0 adsr  64 width  4 7 14 arp  140 loud
instrument: clank   pulse  0 3 0 0 adsr  40 width  -700 sweep  120 loud
instrument: siren   saw  0 10 0 0 adsr  200 sweep  6 28 0 vibrato  150 loud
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
song: boss-tune  160 tempo                   \ when the big one is there
  lead instr  bass instr  kick instr  hat instr
  0 part  m" i0 o4 l16 q6 { [e e >e< e g e >e< e]2 [d d >d< d f d >d< d]2 }"
  1 part  m" i1 o2 l8 q6 { [e >e<]4 [d >d<]4 }"
  3 part  m" l8 { i2 o3 c i3 o8 c i2 o3 c i3 o8 c16 c16 }"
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
: fireball ( hole r -- )                 \ a ball of fire, hot in the middle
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
2 2 picture: boom0   0 4 fireball pic-end
2 2 picture: boom1   0 7 fireball pic-end
2 2 picture: boom2   5 8 fireball pic-end

\ ---- Capsules, and a third enemy --------------------------------------------
176 inks: caps-inks
ink 20 20 40
ink 220 60 50
ink 50 110 240
ink 240 190 40
ink 50 190 90
ink 255 255 255
ink 255 255 255
2 2 picture: cap-w
| ................
| ................
| ..111112211111..
| .12222222222221.
| .12227222722221.
| 1222272227222221
| 1222272227222221
| 1222272727222221
| 1222272727222221
| 1222277277222221
| 1222272227222221
| .12222222222221.
| .12222222222221.
| ..111112211111..
| ................
| ................
2 2 picture: cap-s
| ................
| ................
| ..111113311111..
| .13333333333331.
| .13333777333331.
| 1333373337333331
| 1333373333333331
| 1333337773333331
| 1333333337333331
| 1333373337333331
| 1333337773333331
| .13333333333331.
| .13333333333331.
| ..111113311111..
| ................
| ................
2 2 picture: cap-b
| ................
| ................
| ..111114411111..
| .14444444444441.
| .14447777444441.
| 1444474447444441
| 1444474447444441
| 1444477774444441
| 1444474447444441
| 1444474447444441
| 1444477774444441
| .14444444444441.
| .14444444444441.
| ..111114411111..
| ................
| ................
2 2 picture: cap-1
| ................
| ................
| ..111115511111..
| .15555555555551.
| .15555555555551.
| 1555555755555551
| 1555555755555551
| 1555577777555551
| 1555555755555551
| 1555555755555551
| 1555555555555551
| .15555555555551.
| .15555555555551.
| ..111115511111..
| ................
| ................
224 inks: bomber-inks
ink 20 30 20
ink 60 110 50
ink 110 170 70
ink 170 225 110
ink 255 200 60
ink 120 230 255
2 2 picture: bomber
| ................
| ................
| ....11166111....
| ..133316613331..
| .13344166144331.
| .33444166144433.
| 1334444444444331
| .33444444444433.
| .13344444444331.
| ..131335533131..
| ..131135531131..
| ..131..55..131..
| ..131......131..
| ..151......151..
| ................
| ................
192 inks: shield-inks                    \ the ship with its shield
ink 80 230 255
ink 60 80 140
ink 110 140 210
ink 190 215 255
ink 255 255 255
ink 80 230 255
ink 230 60 50
ink 255 160 40
ink 255 240 120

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
  ship-inks saucer-inks dart-inks fire-inks near-inks far-inks text-inks
  caps-inks bomber-inks shield-inks ;
create sky                               \ colour 16, down the screen
  16 cu-bank   2 4 24 0 cu-set   36 14 66 120 0 cu-grad
  120 cu-wait  110 36 60 120 0 cu-grad   cu-end

\ ---- The stars: two maps of 64 x 32 cells in the graphics RAM -------------
: scratch ( -- a )   here 300 + ;        \ 512 bytes of the free memory
: field ( stars offset -- )              \ a map, made in 8 parts
  8 0 do
    scratch 512 erase
    over 8 / 0 do  3 rnd 1+  256 rnd 2* scratch + !  loop
    scratch over 512 >gfx drop  512 +
  loop 2drop ;

-tools                                   \ and out again
art-nc @ nc-limit !
cr .( The art of the stars is loaded; next:  fload stars-big.fs) cr
