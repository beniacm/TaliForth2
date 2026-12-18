\ m9board.fs - mode 9 on the board, with the firmware that times its lines
\ (mode9_stats.uf2).   fload layers.fs  fload city.fs  fload m9board.fs
\   timing   the city for 5 s, then: late lines, longest and mean line in
\            clocks (of 16000), lines that left objects out, status
\   wild     a map of tile numbers that lead outside the memory: the
\            picture must stay up; status 16 says it was noticed
: timing ( -- )
  set-up  300 0 do frame loop
  hr 24 + @  hr 26 + @  hr 28 + @  dropped  status  layers-off
  cr ." status " .  ." dropped lines " .  ." mean " u.  ." longest " u.  ." late lines " u. ;
: wild ( -- )
  set-up  map 4096 $FF fill  map $9000 4096 >vram drop
  120 0 do frame loop  status  layers-off  cr ." status " . ;
