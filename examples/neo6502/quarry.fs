\ quarry.fs - falling stones: a game for one or two, made with the game
\ words.  Stones of four blocks fall into a well; a full row breaks away.
\   fload neo-min.fs  fload layers.fs  fload game.fs  fload sound.fs
\   fload quarry-art.fs  fload quarry.fs  quarry
\ ENDLESS  it gets faster with every ten rows.
\ QUARRY   the well starts with rubble that has gold in it: break every
\          row that has gold, and a deeper stage comes.
\ DUEL     two wells: two rows or more at once send rubble to the other.
\ Left and right move, down lets it fall faster, up or A turns it, B
\ turns it back, X or Y drops it.  Keyboard: arrows, Z X, C V.  Start
\ pauses, Esc ends.  In a duel the left well has the keyboard (and the
\ first controller when there are two), the right the last controller.
\ quiet on  plays without sound.  Remove with -quarry (the sounds and
\ tiles, quarry-art.fs, stay).

marker -quarry
decimal
variable quarry-nc   nc-limit @ quarry-nc !   0 nc-limit !   \ small code

\ ---- A player: a well of 10 x 20 map cells and what falls into it ----------
variable who                             \ the player whose turn it is
: own ( offset size "name" -- offset' )   create over , +  does> @ who @ + ;
0  400 own well                          \ 20 rows of 10 cells, as on the map
2 own px      2 own py                   \ the stone: where (cells),
2 own kind    2 own face                 \ which, turned how
2 own nxt     2 own fall                 \ the next; frames to the next row
2 own das     2 own phase                \ key repeat; 0 falls, 1 breaks, 2 out
2 own anim    2 own full                 \ frames of that; the rows (4 bits)
2 own lines   2 own score                \ rows broken; points / 10
2 own level   2 own pend                 \ speed; rows of rubble to come
2 own wx      2 own bits                 \ the well's column; the pad now
2 own new                                \ and what is pressed since last time
16 own shape  16 own nshape              \ the stone's object, the next one's
10 own tally                             \ points and rows as text
constant /player
create players  /player 2* allot
: second ( -- a )   players /player + ;
: idx ( -- 0|1 )   who @ players <> 1 and ;
: pobj ( -- n )   idx 2* 68 + ;          \ its objects: the stone; +1 the next
variable mode                            \ 0 endless, 1 quarry, 2 duel
variable stage   variable ore   variable deep   variable msg   variable done

\ ---- The screen: the wells are in the map of layer 1, at $1000 -------------
: scratch ( -- a )   here 512 + ;        \ 1 KB of the free memory
variable one
: put ( cell x y -- )   64 * + 2* $1000 +  swap one !  one swap 2 >gfx drop ;
: wipe ( -- )   scratch 1024 erase
  4 0 do scratch i 1024 * $1000 + 1024 >gfx drop loop ;
: dust ( n -- )                          \ layer 0: n specks, in 4 parts
  4 0 do  scratch 1024 erase
    dup 4 / 0 do  3 rnd 7 +  512 rnd 2* scratch + !  loop
    scratch i 1024 * 1024 >gfx drop
  loop drop ;
: at-row ( y -- offset )   6 + 64 * wx @ + 2* $1000 + ;
: row> ( y -- )   dup 20 * well +  swap at-row 20 >gfx drop ;
: rows> ( y n -- )   over + swap do i 20 u< if i row> then loop ;
: well> ( -- )   20 0 do i row> loop ;
: spread ( cell addr n -- )   0 do 2dup ! 2 + loop 2drop ;   \ n cells of it
create glows  20 allot   glow glows 10 spread
: walls ( -- )
  26 6 do  wall wx @ 1- i put  wall wx @ 10 + i put  loop
  12 0 do  wall wx @ 1- i + 26 put  loop ;
: say ( c-addr u -- )   dup 4 * 160 swap - 120 2 label ;
: tell ( c-addr u frames -- )   msg !  say ;
: notes ( -- )   msg @ ?dup if 1- dup msg !  0= if 2 obj-hide then then ;
: .tally ( -- )   score @ tally 5 digits  lines @ tally 7 + 3 digits ;
create lvl$ 8 allot    s" LEVEL 00" lvl$ swap move
create dig$ 17 allot   s" STAGE 00  GOLD 00" dig$ swap move
: .info ( -- )
  mode @ 1 = if  stage @ dig$ 6 + 2 digits  ore @ dig$ 15 + 2 digits
    dig$ 17 92 12 3 label exit then
  mode @ 0= if  level @ lvl$ 6 + 2 digits  lvl$ 8 128 12 3 label then ;

\ ---- The stone ------------------------------------------------------------
\ What is asked many times a frame has no multiplications in it, and the
\ optimizing compiler makes it (opt.fs, if there is room for it: without,
\ it is Forth as it stands and five times slower).
create row20 40 allot                    \ 20 * y, at 2 y
: rows! ( -- )   20 0 do i 20 *  i 2* row20 + ! loop ;   rows!
: spot ( x y -- a )   2* row20 + @  swap 2* +  well + ;
: free? ( x y -- f )
  over 10 u< 0= if 2drop false exit then
  dup 0< if 2drop true exit then
  dup 19 > if 2drop false exit then
  spot @ empty = ;
: form ( kind face -- u )   swap 2* 2* + 2* shapes + @ ;
: piece ( i -- x y )                     \ block i of the stone, in the well
  kind @ face @ form  swap 2* 2* rshift 15 and
  dup 3 and px @ +  swap 2 rshift py @ + ;
overlay opt
s" opt:" find-name 0=  s" : opt: : ;" rot and evaluate    \ without it: plain
opt: fits? ( -- f )                      \ the stone is in the well and on
  kind @ face @ form zw !                \ nothing: its 4 blocks, 4 bits each
  px @ ex0 !  py @ 2* ex1 !  well zv !
  4 ia c!
  begin
    zw c@ 3 and  ex0 @ +  ey0 !          \ x
    ey0 @ 10 u< 0= if false exit then
    zw c@ 2/ 6 and  ex1 @ +  zo !        \ 2 y: above the well all is free
    zo @ 0< 0= if
      zo @ 38 > if false exit then
      zo c@ ib c!
      ib c@ row20 + @  zv @ +  ey0 @ +  ey0 @ +  zo !
      zo @ @ empty <> if false exit then
    then
    zw @ 2/ 2/ 2/ 2/ zw !
    ia c@ 1- ia c!
  ia c@ 0= until  true ;
: mould ( kind face addr -- )            \ its picture: 16 tiles, 1 or none
  dup 16 erase  -rot form
  4 0 do  2dup 15 and + 1 swap c!  4 rshift  loop  2drop ;
: look ( kind n -- )   >r  $21 swap 16 * 64 + $24 r> obj-look! ;
: place ( -- )   px @ wx @ + 8 *  py @ 6 + 8 *  pobj obj-xy! ;
: speed ( -- frames )   50 level @ 4 * - 3 max ;
: out ( -- )   2 phase !  pobj obj-hide  pobj 1+ obj-hide  rumble 40 snd ;
: stone ( -- )                           \ the next one comes
  nxt @ kind !  7 rnd dup kind @ = if drop 7 rnd then nxt !
  0 face !  3 px !  0 py !  0 das !  speed fall !  0 phase !
  kind @ 0 shape mould  kind @ pobj look
  nxt @ 0 nshape mould  nxt @ pobj 1+ look  place
  fits? 0= if out then ;
: shift ( dx -- )
  dup px +!  fits? if drop place tick 96 snd else negate px +! then ;
: spin ( n -- )                          \ 1 a turn, 3 a turn back; near a
  face @ >r  face @ + 3 and face !       \ wall it may step aside
  fits? 0= if 1 px +!  fits? 0= if -2 px +!  fits? 0= if
    1 px +!  r@ face ! then then then
  face @ r> <> if  kind @ face @ shape mould  place  tick 84 snd then ;
: down ( -- f )   1 py +!  fits? if place true else -1 py +! false then ;

\ ---- Rows -----------------------------------------------------------------
opt: full? ( y -- f )
  2* ib c!  well zo !  ib c@ row20 + @ zo +!
  10 ia c!
  begin
    zo @ @ empty = if false exit then
    2 zo +!  ia c@ 1- ia c!
  ia c@ 0= until  true ;
-tools
: crumble ( y -- )                       \ a row goes, those above come down
  10 0 do i over spot @ gold = if -1 ore +! then loop
  well dup 20 +  rot 20 * move
  empty well 10 spread ;
create pay   0 , 4 , 10 , 30 , 120 ,
: rival ( -- a )   idx if players else second then ;
: send ( n -- )                          \ a duel: rubble for the other
  mode @ 2 <> if drop exit then
  dup 4 < if 1- then  ?dup if who @ >r  rival who !  pend +!  r> who ! then ;
: rise ( -- )                            \ rubble comes up from below
  pend @ ?dup 0= if exit then  8 min >r  0 pend !
  well r@ 20 * +  well  20 r@ - 20 *  move
  10 rnd  20 dup r> - do
    10 0 do  dup i = if empty else rubble then  i j spot !  loop
  loop drop  well>  rumble 45 snd ;
: dig ( -- )                             \ a stage of the quarry: rubble with
  empty well 200 spread                  \ two holes a row, gold in it
  stage @ 3 + 12 min deep !
  20 dup deep @ - do
    10 0 do rubble i j spot ! loop
    2 0 do empty 10 rnd j spot ! loop
  loop
  stage @ 2 + 10 min dup ore !  0 do
    begin  10 rnd  deep @ rnd 20 deep @ - +  spot  dup @ rubble <>
    while drop repeat  gold swap !
  loop
  stage @ 1+ 2/ level !  well> ;
: broke ( -- )                           \ the rows that broke are taken out
  0  4 0 do  full @ 1 i lshift and if py @ i + crumble 1+ then  loop
  dup lines +!  dup cells pay + @ level @ * score +!  send
  mode @ 1 = if
    ore @ 0= if  stage @ 5 * score +!  1 stage +!  dig
      s" DEEPER" 90 tell  cheer 60 snd then
  else lines @ 10 / 1+ 12 min level ! then
  well> .tally .info ;
: landed ( -- )                          \ the stone becomes part of the well
  pobj obj-hide  thud 40 snd
  4 0 do i piece dup 0< if 2drop out else
    spot  kind @ 4 + 1024 * 1+  swap ! then loop
  py @ 4 rows>  phase @ 2 = if exit then
  0 full !
  4 0 do  py @ i + dup 20 u< if
      full? if 1 i lshift full @ or full ! then
    else drop then  loop
  full @ if
    4 0 do  full @ 1 i lshift and if
      glows py @ i + at-row 20 >gfx drop then  loop
    full @ 15 = if cheer 72 else chime 72 then snd
    12 anim !  1 phase !
  else rise stone then ;

\ ---- A player's frame -----------------------------------------------------
: whose ( -- bits )                      \ a duel: who has which pad
  idx if joy-count dup if joy@ then
  else 0 joy@  joy-count 1 > if 1 joy@ or then then ;
: read ( -- )
  mode @ 2 = if whose dup bits @ invert and new !  bits !
  else pad-now @ bits !  pad-new @ new ! then ;
: go ( -- )   bits @ 1 and if -1 else 1 then shift ;
: steer ( -- )                           \ at once, then again and again
  bits @ 3 and 0= if 0 das ! exit then
  new @ 3 and if 0 das ! go exit then
  1 das +!  das @ 14 > if 12 das ! go then ;
: turn ( -- )
  phase @ 2 = if exit then
  phase @ if  -1 anim +!  anim @ 0= if broke rise stone then  exit then
  read steer
  new @ 20 and if 1 spin then            \ up or A
  new @ 32 and if 3 spin then            \ B
  new @ 192 and if  begin down 0= until  landed exit then   \ X or Y
  bits @ 8 and if fall @ 3 min fall ! then
  -1 fall +!  fall @ 1 < if  speed fall !  down 0= if landed then then ;

\ ---- A game ---------------------------------------------------------------
: enter ( column -- )                    \ the player  who  gets a well there
  who @ /player erase  wx !
  empty well 200 spread
  s" 000000 000" tally swap move  1 level !  7 rnd nxt !
  shape 0 4 4 pobj obj-shape!  nshape 0 4 4 pobj 1+ obj-shape!
  idx if wx @ 5 - else wx @ 12 + then 8 *  64  pobj 1+ obj-xy!
  walls well>  tally 10 wx @ 8 * 32 idx label ;
: keys ( -- )   inkey 27 = if true done ! then ;
: pause ( -- )
  p-start pressed? 0= if exit then
  s" PAUSED" say  0 msg !  quiet @ 0= if pause-song then
  begin still keys  p-start pressed?  done @ or until
  2 obj-hide  quiet @ 0= if resume-song then ;
: lost? ( -- f )
  players who !  phase @ 2 =  mode @ 2 = if second who ! phase @ 2 = or then ;
: finish ( -- )
  stop-song  0 msg !
  mode @ 2 = if
    players who !  phase @ 2 = if s" THE RIGHT WELL WINS" else
    s" THE LEFT WELL WINS" then
  else s" GAME OVER" then say
  40 0 do frame loop
  begin frame keys  p-fire pressed?  done @ or until ;
: play ( -- )                            \ a game in the mode chosen
  wipe  4 0 do i obj-hide loop  false done !  1 stage !  0 msg !
  mode @ 2 = if
    players who ! 3 enter  second who ! 27 enter  stone  players who ! stone
  else
    second /player erase  players who !  15 enter
    mode @ 1 = if dig then  stone
  then
  .info  worksong music
  begin
    players who ! turn  mode @ 2 = if second who ! turn then
    pause notes  t @ 8 / t @ 16 / 0 scroll!  frame keys
    done @ lost? or
  until
  done @ 0= if finish then
  stop-song  72 68 do i obj-hide loop ;

\ ---- The first screen -----------------------------------------------------
: logo-row ( c-addr u y -- )             \ blocks where the text has a #
  swap 0 do  over i + c@ [char] # = if
    i 5 / 4 + 1024 * 1+  i 5 + 2 pick put then  loop 2drop ;
: logo ( -- )
  s" .##..#..#..##..###..###..#..#" 4 logo-row
  s" #..#.#..#.#..#.#..#.#..#.#..#" 5 logo-row
  s" #..#.#..#.####.###..###...###" 6 logo-row
  s" #.##.#..#.#..#.#.#..#.#.....#" 7 logo-row
  s" .###..##..#..#.#..#.#..#..##." 8 logo-row ;
: menu ( -- mode | -1 )                  \ up and down, then fire; Esc: -1
  wipe logo
  s" ENDLESS" 72 120 0 label  s" QUARRY - DIG OUT THE GOLD" 72 136 1 label
  s" DUEL - FOR TWO" 72 152 2 label  0 msg !
  begin
    s" >" drop 1 56 mode @ 16 * 120 + 3 label
    t @ 8 / t @ 16 / 0 scroll!  frame
    p-up pressed? if mode @ 2 + 3 mod mode ! then
    p-down pressed? if mode @ 1+ 3 mod mode ! then
    inkey 27 = if -1 exit then
  p-fire pressed? until  mode @ ;
: quarry ( -- )
  room 2048 < if ." No room for the quarry: 2 KB are needed" exit then
  paint  game-on  72 objects  dusk copper!  16 back!
  120 dust  0 1 $56 $24 1 0 tiles  32 0 base!
  $1000 1 $56 $24 1 1 tiles  0 1 base!  1 1 opaque-from
  0 mode !
  begin menu 0< 0= while play repeat
  stop-song game-off ;

quarry-nc @ nc-limit !
cr .( Quarry loaded: type  quarry) cr
