\ timeit.fs - how long a word takes, in 65C02 cycles (what the firmware
\ counts, API 1/13: the time the 65C02 is held while the firmware works
\ is not in them) and in microseconds (all of it).  An overlay.
\     timeit walls        cycles 1234 microseconds 197
\     100 profile frame   100 runs: cycles 123400 microseconds 19700 ;
\                         a run: cycles 1234 microseconds 197
\ What the word takes from the stack and leaves is up to it; for profile
\ it must leave the stack as it was.  The cost of reading the time is
\ taken off; a run of profile has about 130 cycles of its own loop in it.
\ Needs neo-min.fs.
decimal
1 13 api: t-cyc ( -- dcycles dmicro )   ;in 0 d, 4 d, ;api
2variable t-c   2variable t-u   2variable t-c0   2variable t-u0
: t-start ( -- )   t-cyc t-u 2! t-c 2! ;
: t-end ( -- dcycles dmicro )            \ since t-start, less the cost
  t-cyc t-u 2@ d- 2>r  t-c 2@ d-  t-c0 2@ d-  2r> t-u0 2@ d- ;
: t-cost ( -- )                          \ what reading the time takes
  0. t-c0 2!  0. t-u0 2!  t-start t-end t-u0 2! t-c0 2! ;
: t. ( dcycles dmicro -- )   2swap ." cycles " d. ." microseconds " d. ;
: timeit ( i*x "name" -- j*x )
  ' t-cost  t-start execute t-end  t. cr ;
: du/ ( ud u -- ud' )   >r 0 r@ um/mod -rot r> um/mod nip swap ;
: profile ( n "name" -- )                \ n runs
  ' swap 1 max  dup >r  t-cost
  t-start 0 do dup execute loop drop t-end
  r@ . ." runs: " 2over 2over t. ." ;" cr
  ." a run: "  2swap r@ du/ 2swap r> du/ t. cr ;
