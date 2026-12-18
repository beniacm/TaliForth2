\ stars.fs - a shooter, to show the game words: two layers of stars over a
\ sky from the copper, a ship, saucers, darts and bombers, shots and
\ explosions, things to collect, and at the end of each stage a big one.
\   fload neo-min.fs  fload layers.fs  fload game.fs  fload sound.fs
\   fload stars-art.fs  fload stars-big.fs  fload stars.fs  stars
\ Arrow keys or W A S D move, Z or X fires, C or V sets off a bomb; Esc
\ ends.  On a USB controller: A or B fires, X or Y is the bomb, Start
\ pauses, Select with Start ends.
\ Capsules that fall from what you hit:  W  a better gun (two shots, then
\ three),  S  a shield for one hit,  B  a bomb (it clears the screen),
\ +  a ship.  A ship that is lost takes the gun with it.
\ auto on  lets it play by itself,  quiet on  without sound.  Remove with
\ -stars; the pictures and sounds (stars-art.fs, stars-big.fs) stay.

marker -stars
decimal
variable stars-nc   nc-limit @ stars-nc !   0 nc-limit !     \ small code

\ ---- The game: actor 0 the ship, 1-12 its shots, 13-28 enemies, 29-32 the
\ big one (four quarters), 33-48 bolts, 49-51 capsules, 52-62 explosions, 63
\ the pilot's feeler.  Kinds: 1 ship, 2 shot, 3 saucer, 4 dart, 5 bolt,
\ 6 explosion, 7 big one, 8 capsule, 9 bomber ---------------------------------
variable score   variable ships   variable cool   variable wait
variable safe    variable next    variable ex     variable ey
variable stage   variable kills   variable phase  variable timer
variable gun     variable shield  variable bombs  variable hp
variable flash   variable msg
variable auto    0 auto !
create score$ 12 allot   s" SCORE 000000" score$ swap move
create ships$ 13 allot   s" BOMB 0 SHIP 3" ships$ swap move
create stage$ 7 allot    s" STAGE 1" stage$ swap move
: .score ( -- )   score @ score$ 6 + 6 digits ;
: .ships ( -- )   ships @ ships$ 12 + 1 digits  bombs @ ships$ 5 + 1 digits ;
: +score ( n -- )   score +!  .score ;
: say ( c-addr u -- )   dup 4 * 160 swap - 112 2 label ;     \ in the middle
: tell ( c-addr u frames -- )   msg !  say ;                 \ for a while
: music ( song -- )   quiet @ if drop else play-song then ;
$30 constant p-gun   $c0 constant p-bomb                     \ A B, X Y

: ship-look ( -- )   $21  shield @ if 192 else 64 then  $28 0 look! ;
: fighter ( -- )
  1 0 1 spawn if >r
    ship r@ shape!  10 10 3 3 r@ box!  155 200 r> at!  ship-look
  then ;
: steer ( -- )
  0 alive? if
    0 at@  p-up held? if 2 - then  p-down held? if 2 + then  24 max 222 min
    swap   p-left held? if 2 - then  p-right held? if 2 + then  3 max 307 min
    swap 0 at!
  then ;
: shoot ( dx vx -- )                     \ a shot, dx beside the ship's middle
  2 1 13 spawn if >r
    shot r@ shape!  $21 64 $28 r@ look!  4 8 2 0 r@ box!  1 r@ a-flags c!
    -1536 r@ speed!  0 at@ 8 - swap 3 + rot + swap r> at!
  else 2drop then ;
: fire ( -- )                            \ gun 1: a shot, 2: two, 3: three
  cool @ ?dup if 1- cool ! exit then
  0 alive?  p-gun held? and if
    gun @ 2 = if -4 0 shoot  4 0 shoot else 0 0 shoot then
    gun @ 3 = if -5 -300 shoot  5 300 shoot then
    zap 98 snd  8 cool !
  then ;

: bolt-at ( x y vx vy -- )
  5 33 49 spawn if >r
    r@ speed!  r@ at!  bolt r@ shape!  $21 96 $28 r@ look!
    4 4 2 2 r@ box!  1 r> a-flags c!
  else 2drop 2drop then ;
: aim ( x -- vx )   0 at@ drop swap - 0< if -256 else 256 then ;  \ at the ship
: enemy-fire ( n -- )   at@ swap 4 + swap 12 +  over 4 - aim  768 bolt-at ;
: saucer-turn ( n -- )                   \ its time has come: the other
  dup a-v1 c@ 1 xor  2dup swap a-v1 c!   \ way, and one in three fires
  if 200 else -200 then  256 2 pick speed!
  32 over a-time c!
  3 rnd 0= if enemy-fire else drop then ;
' saucer-turn 3 on-time
: bomber-on ( n -- )   30 over a-time c!  enemy-fire ;
' bomber-on 9 on-time
: launch ( -- )                          \ from stage 2 one in five is a bomber
  stage @ 1 > if 5 rnd 0= else false then if     \ that crosses the screen
    9 13 29 spawn if >r
      bomber r@ shape!  $21 224 $28 r@ look!  12 10 2 2 r@ box!
      1 r@ a-flags c!
      2 rnd if -14 320 else 318 -320 then  0 r@ speed!  40 rnd 30 + r@ at!
      30 rnd 10 + r> a-time c!
    then exit
  then
  2 rnd 3 +  13 29 spawn if >r           \ a saucer or a dart at the top
    280 rnd 12 +  -14 r@ at!  12 12 2 2 r@ box!  1 r@ a-flags c!
    r@ a-kind c@ 3 = if
      saucer r@ shape!  $21 80 $28 r@ look!  0 256 r@ speed!
      2 rnd r@ a-v1 c!  32 rnd 1+ r@ a-time c!
    else
      dart r@ shape!  $21 96 $28 r@ look!
      0 at@ drop  r@ at@ drop  -  2*  640 r@ speed!      \ at the ship
    then  r> drop
  then ;
: waves ( -- )                           \ faster from stage to stage
  next @ ?dup if 1- next ! exit then
  launch  46 stage @ 6 * - 12 max  8 rnd +  next ! ;

: boom-at ( x y -- )
  6 52 63 spawn if >r
    boom0 r@ shape!  $21 112 $28 r@ look!  0 0 2 2 r@ box!
    r@ at!  0 r@ a-v1 c!  6 r> a-time c!  bang 52 snd
  else 2drop then ;
: boom ( n -- )   at@ boom-at ;           \ where actor n is
: boom-on ( n -- )                       \ its next picture, or the end
  dup a-v1 c@ 1+  2dup swap a-v1 c!
  dup 3 = if drop kill exit then
  1 = if boom1 else boom2 then  4 pick shape!  6 swap a-time c! ;
' boom-on 6 on-time

\ Capsules: 0 W, 1 S, 2 B, 3 +
create caps   ' cap-w ,  ' cap-s ,  ' cap-b ,  ' cap-1 ,
: drop-cap ( x y type -- )
  8 49 52 spawn if >r
    dup r@ a-v1 c!  cells caps + @ execute r@ shape!
    $21 176 $28 r@ look!  16 16 0 0 r@ box!  1 r@ a-flags c!
    r@ at!  0 160 r> speed!
  else drop 2drop then ;
: prize ( n -- )                         \ one enemy in eight leaves one
  8 rnd if drop exit then
  at@  10 rnd dup 4 < if drop 0 else dup 7 < if drop 1 else
    9 < if 2 else 3 then then then  drop-cap ;
: collect ( -- )
  0 alive? 0= if exit then
  0 49 52 hit if
    dup a-v1 c@ swap kill  ding 84 snd  50 +score
    dup 0 = if gun @ 1+ 3 min gun ! then
    dup 1 = if shield on  ship-look then
    dup 2 = if bombs @ 1+ 3 min bombs ! then
    3 = if ships @ 1+ 9 min ships ! then
    .ships
  then ;

\ The big one: four actors that fly at the same speed, 29 30 its upper
\ half and 31 32 its lower.  Its time comes for actor 29 only: a turn and
\ a salvo.  Stage by stage the other picture, other colours, more to take
\ and less time between the salvos.
create bigs   ' carrier ,  ' carrier2 ,  ' crab ,  ' crab2 ,
create bar$ 24 allot   bar$ 24 char = fill
: tough ( -- n )   stage @ 40 * 60 + ;   \ how much it takes
: bar ( -- )                             \ what is left of that, as a line
  0 msg !  bar$  hp @ 0 max 23 tough */ 1+  64 16 2 label ;
: boss-look ( -- )                       \ white for a moment when it is hit
  flash @ if 208 else stage @ 3 mod 16 * 128 + then
  33 29 do  $21 i 1 and 0= if 4 + then  over $29 i look!  loop drop ;
: boss-go ( vx vy -- )   33 29 do 2dup i speed! loop 2drop ;
: boss-in ( -- )
  33 29 do
    7 i dup 1+ spawn if drop then
    stage @ 1 and 0= 2 and  i 29 - 2/ +  cells bigs + @ execute i shape!
  loop
  0 flash !  boss-look
  26 28 6 4 29 box!  26 28 0 4 30 box!  24 22 8 0 31 box!  24 22 0 0 32 box!
  134 -62 29 at!  160 -62 30 at!  136 -34 31 at!  160 -34 32 at!
  0 192 boss-go  0 29 a-v1 c!  0 29 a-v2 c!  120 29 a-time c!
  tough hp !  bar ;
: boss-fire ( -- )                       \ three apart, or two aimed, in turn
  29 at@ 50 + ey !  24 + ex !
  29 a-v2 c@ 1+ dup 29 a-v2 c!  1 and if
    ex @ ey @  2dup -160 640 bolt-at  2dup 0 700 bolt-at  2dup 160 640 bolt-at
    stage @ 2 > if 2dup -320 560 bolt-at  2dup 320 560 bolt-at then  2drop
  else
    ex @ 14 - ey @  over aim 2/  800 bolt-at
    ex @ 14 + ey @  over aim 2/  800 bolt-at
  then ;
: boss-on ( n -- )
  drop  phase @ 2 <> if exit then
  29 a-v1 c@  4 rnd 0= if 1 xor then
  29 at@ drop  dup 30 < if 2drop 1 else 238 > if drop 0 then then
  dup 29 a-v1 c!
  160 stage @ 16 * +  swap 0= if negate then  0 boss-go
  40 stage @ 3 * - 20 max 29 a-time c!  boss-fire ;
' boss-on 7 on-time
: boss-hurt ( n -- )
  phase @ 2 <> if drop exit then
  hp @ swap - dup hp !  bar  2 flash !  boss-look  clank 60 snd
  1 < if 3 phase !  120 timer !  0 0 boss-go  0 29 a-time c!  2 obj-hide then ;
: .stage ( -- c-addr u )   stage @ stage$ 6 + 1 digits  stage$ 7 ;
: stage-start ( -- )   0 kills !  0 phase !  60 next !  .stage 120 tell ;
: boss-out ( -- )                        \ it leaves a capsule: a gun first
  29 at@ 24 + swap 18 + swap  gun @ 3 < if 0 else 3 rnd 1+ then  drop-cap
  33 29 do i kill loop  crunch 28 snd  stage @ 500 * +score
  1 stage +!  stage-start  tune music ;
: fight ( -- )                           \ a stage: waves, a warning, the big
  phase @ 0= if                          \ one, its end
    waves  kills @  14 stage @ 6 * +  < if exit then
    1 phase !  150 timer !  s" WARNING" 150 tell  siren 50 snd  boss-tune music
    exit then
  -1 timer +!
  phase @ 1 = if  timer @ 0= if boss-in  2 phase ! then  exit then
  flash @ ?dup if 1- dup flash !  0= if boss-look then then
  phase @ 3 = if
    timer @ 7 and 0= if 29 at@ 44 rnd + swap 44 rnd + swap boom-at then
    timer @ 0= if boss-out then
  then ;

: shots ( -- )
  13 1 do  i alive? if  i 13 33 hit if
      dup a-kind c@ 7 = if drop  i boom  1 boss-hurt
      else dup boom  dup prize  kill  10 +score  1 kills +! then
      i kill
  then then loop ;
: bomb ( -- )                            \ all enemies and bolts go
  p-bomb pressed?  bombs @ 0<> and  0 alive? and  0= if exit then
  -1 bombs +!  .ships  crunch 33 snd
  29 13 do i alive? if i boom  i kill  10 +score  1 kills +! then loop
  49 33 do i alive? if i kill then loop
  20 boss-hurt ;
: crash ( -- )
  safe @ ?dup if                         \ a new ship blinks, nothing hurts
    1- dup safe !  4 and if 0 aobj obj-hide else 0 aobj obj-show then  exit
  then
  0 alive? if  0 13 49 hit if
      dup a-kind c@ 7 = if drop else dup boom kill then
      shield @ if                        \ the shield takes it
        shield off  ship-look  60 safe !  clank 48 snd  exit then
      0 boom  0 kill  crunch 45 snd  -1 ships +!  1 gun !  .ships  90 wait !
  then then ;
: revive ( -- )
  wait @ ?dup if  1- dup wait !  0= if
      ships @ if fighter 120 safe !
      else 0 msg !  s" GAME OVER - PRESS FIRE" say then
  then then ;
: notes ( -- )                           \ what was told goes after its time
  msg @ ?dup if 1- dup msg !  0= if 2 obj-hide then then ;

: new-game ( -- )
  actors-off  0 score !  3 ships !  1 gun !  shield off  1 bombs !  1 stage !
  .score .ships  0 cool !  0 wait !  120 safe !  0 flash !
  stage-start  fighter  tune music ;
: again? ( -- )                          \ the game is over: fire starts one
  ships @ 0=  wait @ 0=  and if  p-gun pressed? if new-game then  then ;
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
  0 0 63 box!  63 at!  63 13 49 hit ;
: pilot ( -- bits )
  ships @ 0= if  t @ 64 and if p-a else 0 then exit  then
  0 at@ swap sx !                        ( y )
  p-a  sx @ 20 -  2 pick 70 -  50 90 feel if
    at@ drop  sx @ <  sx @ 280 < and  sx @ 30 < or    \ away, not into a wall
    if p-right or else p-left or then
  else
    sx @ 127 -  2 pick 270 -  254 200 feel if
      at@ drop  sx @ swap -
      dup 3 > if drop p-left or else -3 < if p-right or then then
    then
  then  nip
  phase @ 2 =  t @ 127 and 0=  and if p-x or then ;   \ a bomb for the big one

: set-up ( -- )
  90 0 field  50 $1000 field  paint big-paint
  game-on  sky copper!  16 back!
  0 1 $56 $24 1 0 tiles   48 0 base!
  $1000 1 $56 $24 1 1 tiles   32 1 base!
  score$ 12 8 4 0 label   ships$ 13 208 4 1 label
  s" PAUSED" 136 112 3 label  3 obj-hide ;
: stars ( -- )
  unused 2048 < if ." No room for the stars: 2 KB are needed" exit then
  auto @ if ['] pilot else ['] pads then is pad-source
  set-up new-game
  false done !
  begin
    steer fire bomb fight shots crash collect revive again? pause notes
    0 t @ 2/ negate 0 scroll!   0 t @ negate 1 scroll!
    frame keys
  done @ until
  stop-song  ['] pads is pad-source  game-off ;

stars-nc @ nc-limit !
cr .( Stars loaded: type  stars   or  auto on stars) cr
