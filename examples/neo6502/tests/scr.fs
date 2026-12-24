\ scr.fs - the same screen every time, for the picture check (neotest.py)
: lst ( -- ) 100 0 do i . ." the quick brown fox jumps over the lazy dog" cr loop ;
: scr ( -- ) page lst 200 0 do i 95 mod 32 + emit loop cr ." ab" 8 emit ." X" 3 spaces 1 . cr
  ." colours " 4 c-ink ! ." ink 4 " 2 c-ink ! cr  10 50 at-xy ." at 10 50"  0 52 cursor! ;
