\ stars-bench.fs - how long a frame of the shooter takes the 6502: the
\ pilot plays 3000 frames as fast as they go, without waiting for the
\ screen, always the same game.
\   fload stars-pilot.fs  fload stars-bench.fs     then:  stars-bench
\ Remove with -stars-bench.
marker -stars-bench
decimal
: lap ( -- )                             \ a frame of  stars  without the wait
  steer fire bomb fight shots crash collect revive again? notes
  0 t @ 2/ negate 0 scroll!   0 t @ negate 1 scroll!
  actors-step events hr-flip pad-read  1 t +! ;
: stars-bench ( -- )
  quiet @  quiet on  ['] pilot is pad-source
  set-up  12345 seed !  new-game
  ticks drop  3000 0 do lap loop  ticks drop swap -      ( quiet 1/100 s )
  ['] pads is pad-source  game-off  swap quiet !
  cr ." 3000 frames: " dup 0 <# # # [char] . hold #s #> type ."  s, "
  10 3 */ 0 <# # # # [char] . hold #s #> type ."  ms a frame; score " score @ u. cr ;
