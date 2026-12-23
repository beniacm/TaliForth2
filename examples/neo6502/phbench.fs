\ phbench.fs - the bench loops of the phrase optimizer, timed with ticks
\ (1/100 s): each loop 100 times 1000 passes.  fload phbench.fs
decimal
variable x   variable y   variable z   create tbl 256 allot
10 constant ten   200 constant two-hundred
: b-var     1000 0 do x @ 5 + y ! 1 x +! loop ;
: b-actor   1000 0 do  x @ 3 + dup 300 > if drop 0 then x !
                       y @ 2 - dup 0< if drop 239 then y !
                       z @ 0= if 1 z ! else 0 z ! then loop ;
: b-logic   1000 0 do x @ 15 and 3 or y ! x @ 1+ x ! loop ;
: rep ( xt -- )   ticks drop  100 0 do over execute loop  ticks drop swap - nip ;
: t ( xt -- )   ticks drop  30000 0 do ticks drop over <> if leave then loop drop  rep . ;  \ (a pass limit)
0 x ! 0 y ! 0 z !
cr .( b-var x100: ) ' b-var t
cr .( b-actor x100: ) ' b-actor t
cr .( b-logic x100: ) ' b-logic t
cr .( x y z: ) x @ . y @ . z @ .  .( unused: ) unused .  cr
