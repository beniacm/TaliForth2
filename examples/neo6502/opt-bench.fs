\ opt-bench.fs - the same words compiled by  :  and by  opt:  and timed.
\   fload neo-min.fs  fload opt.fs  fload opt-bench.fs     then:  bench
\ The  :  words are compiled twice: as calls ( 0 nc-limit ! , as game.fs
\ and edit.fs do to stay small) and with Tali's usual inlining.
\ Remove with -opt-bench.

marker -opt-bench
decimal
variable x   variable y   variable z   create tbl 256 allot
variable bnc   nc-limit @ bnc !

0 nc-limit !
: a1   0 x ! begin  x @ 3 + 7 and y !  1 x +!  x @ 20000 = until ;
: a2   0 x ! begin  x @ 255 and tbl + dup c@ 1+ swap c!  1 x +!  x @ 20000 = until ;
: a3s ( n -- n' )   dup 2* swap 3 and + 1+ ;
: a3   0 20000 0 do a3s loop drop ;
: a4   0 z ! 0 x ! begin
    x @ 100 < if 1 z +! else x @ 200 > if 2 z +! then then
    1 x +!  x @ 20000 = until ;
20 nc-limit !
: b1   0 x ! begin  x @ 3 + 7 and y !  1 x +!  x @ 20000 = until ;
: b2   0 x ! begin  x @ 255 and tbl + dup c@ 1+ swap c!  1 x +!  x @ 20000 = until ;
: b3s ( n -- n' )   dup 2* swap 3 and + 1+ ;
: b3   0 20000 0 do b3s loop drop ;
: b4   0 z ! 0 x ! begin
    x @ 100 < if 1 z +! else x @ 200 > if 2 z +! then then
    1 x +!  x @ 20000 = until ;
opt: c1   0 x ! begin  x @ 3 + 7 and y !  1 x +!  x @ 20000 = until ;
opt: c2   0 x ! begin  x @ 255 and tbl + dup c@ 1+ swap c!  1 x +!  x @ 20000 = until ;
opt: c3s ( n -- n' )   dup 2* swap 3 and + 1+ ;
opt: c3   0 20000 0 do c3s loop drop ;
opt: c4   0 z ! 0 x ! begin
    x @ 100 < if 1 z +! else x @ 200 > if 2 z +! then then
    1 x +!  x @ 20000 = until ;
bnc @ nc-limit !

: timed ( xt -- )   ticks drop >r  execute  ticks drop r> -  8 .r ;
: row ( xt1 xt2 xt3 -- )   rot timed  swap timed  timed  cr ;
: bench ( -- )
  cr ." 20000 times, in 1/100 s:  calls  inline    opt:" cr
  ." variables and numbers " ['] a1 ['] b1 ['] c1 row
  ." a byte in a table     " ['] a2 ['] b2 ['] c2 row
  ." a word with a loop    " ['] a3 ['] b3 ['] c3 row
  ." compare and branch    " ['] a4 ['] b4 ['] c4 row ;
cr .( type  bench) cr
