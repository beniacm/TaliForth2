\ game-bench.fs - the game words under load, without a screen: all 64
\ actors move, and 13 of them are tested against 20 to 36 others, as in
\ a shooter's worst frame.  Needs game.fs:   fload game-bench.fs  game-bench
\ Remove with -game-bench.
marker -game-bench
decimal
variable hits
: crowd ( -- )                           \ 64 actors with boxes, all moving
  actors-off  4711 seed !  0 hits !
  64 0 do  1 i i 1+ spawn if >r
    12 12 2 2 r@ box!  300 rnd 240 rnd r@ at!
    512 rnd 256 -  512 rnd 256 -  r@ speed!  30 rnd 1+ r@ a-time c!
    r> drop then loop ;
: tests ( -- )
  13 1 do i 13 33 hit if drop 1 hits +! then loop
  0 13 49 hit if drop 1 hits +! then ;
: turn ( -- )   actors-step events tests ;
: sum ( -- u )   hits @  64 0 do i at@ + +  i a-time c@ +  i a-kind c@ + loop ;
: timed ( xt n -- )                      \ n times: 1/100 ms each time
  ticks drop >r  0 do dup execute loop drop
  ticks drop r> -  1000 um* 600 um/mod nip  0 <# # # [char] . hold #s #> type ;
: game-bench ( -- )
  crowd  cr ." a frame, ms: all "  ['] turn 600 timed
  ."   moving "  ['] actors-step 600 timed
  ."   box tests "  ['] tests 600 timed
  ."   sum " sum u. cr ;
