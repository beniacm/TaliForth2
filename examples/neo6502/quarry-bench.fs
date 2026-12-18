\ quarry-bench.fs - how long Quarry's words take, in 1/100 s.
\   fload quarry-bench.fs     then:  quarry-bench
\ Remove with -quarry-bench.
marker -quarry-bench
decimal
: timed ( xt -- )   ticks drop >r  execute  ticks drop r> -  6 .r ;
: qb1   2000 0 do fits? drop loop ;                  \ does the stone fit?
: qb2   100 0 do 0 py ! begin down 0= until loop ;   \ let it fall to the floor
: qb3   100 0 do 20 0 do i full? drop loop loop ;    \ is a row full?
: qb4   60 0 do                                      \ 60 stones, straight down
    stone  phase @ 2 = if leave then
    4 rnd 0 ?do 1 spin loop  7 rnd 3 - px +!  fits? 0= if 3 px ! then
    begin down 0= until landed
    phase @ 1 = if broke rise then
  loop ;
: quarry-bench ( -- )
  quiet @  quiet on
  paint  game-on  72 objects  0 mode !  1 stage !
  $1000 1 $56 $24 1 1 tiles
  players who !  15 enter  4321 seed !  stone
  cr ." fits? 2000 times   " ['] qb1 timed
  cr ." 100 falls          " ['] qb2 timed
  cr ." full? 2000 times   " ['] qb3 timed
  cr ." 60 stones dropped  " ['] qb4 timed  ."   rows " lines @ . cr
  game-off  quiet ! ;
