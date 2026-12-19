\ A game to start from: a ball that goes by itself and turns round at
\ the walls, the arrow keys or the pad send it another way, and the walls
\ it has touched are counted.  Esc ends it.
\ In the editor Esc R builds and runs it (that is  run  with this file's
\ name), and  edit  afterwards is back at the line.  Ctrl+C stops a word
\ that does not end.  The words are those of game.fs.
decimal

\ ---- Pictures and colours: art.fs has the words for them, as tools ------
fload art.fs
$28 0 glyphs                             \ where the pictures go
32 inks: sky-inks                        \ colour 33: behind everything
ink 16 28 70
64 inks: ball-inks                       \ the digits 1 2 3 of the picture
ink 150 30 40                            \ (Esc P in the editor: paint it)
ink 235 70 60
ink 255 200 180
2 2 picture: ball
| .....111111.....
| ...1122222211...
| ..122222222221..
| .12223322222221.
| .12233322222221.
| 1222332222222221
| 1222222222222221
| 1222222222222221
| 1222222222222221
| 1222222222222221
| 1222222222222211
| .12222222222211.
| .12222222222111.
| ..122222221111..
| ...1122221111...
| .....111111.....
-tools

\ ---- The rules ----------------------------------------------------------
variable touches
create touches$ 11 allot   s" WALLS 00000" touches$ swap move

\ Plain Forth is small and fast enough for a game's rules:
variable dx   variable dy                \ how far the ball goes in a frame
: steer ( -- )                           \ the pad sends it another way
  p-up held? if -2 dy ! then  p-down held? if 2 dy ! then
  p-left held? if -2 dx ! then  p-right held? if 2 dx ! then ;
: glide ( -- )   0 at@  dy @ +  swap dx @ +  swap 0 at! ;   \ actor 0 goes on

\ opt:  instead of  :  makes 65C02 code that works on the numbers
\ themselves: for words that run for every actor or every pixel.
variable low   variable high
opt: fence ( n -- n' f )                  \ kept inside low..high; f: it was not
  dup low @ < if drop low @ true else
    dup high @ > if drop high @ true else false then then ;

\ And the 65C02 itself, between [ and ]:
assembler-wordlist >order
: twice ( n -- 2n )   [ 0 asl.zx  1 rol.zx ] ;
previous

: walls ( -- )                           \ the ball turns round at the edges
  0 at@  8 low !  [ 112 twice ] literal high !
  fence dup if dy @ negate dy ! then >r
  swap  0 low !  304 high !
  fence dup if dx @ negate dx ! then r> or >r
  swap 0 at!
  r> if 1 touches +!  touches @ touches$ 6 + 5 digits then ;

\ ---- The game -----------------------------------------------------------
: set-up ( -- )
  ball-inks sky-inks  game-on  33 back!
  1 0 1 spawn if >r                      \ kind 1, actor 0: the ball
    ball r@ shape!  $21 64 $28 r@ look!  14 14 1 1 r@ box!  152 112 r> at!
  then
  2 dx !  1 dy !  0 touches !  touches$ 11 8 4 0 label ;
: play ( -- )
  set-up
  begin  steer glide walls  frame  inkey 27 = until
  game-off ;
play
