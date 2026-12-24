\ store-demo.fs - a game's rooms kept in the firmware's store: eight of
\ 1 KB, made once, and one at a time in Forth's memory, where the game
\ works on it.  Each step says what it found.
\   fload store.fs   fload store-demo.fs   store-demo
\ Remove it again with:  -store-demo
marker -store-demo
decimal
1024 constant r-size   8 constant r-count
create r-buf r-size allot                \ the room in Forth's memory
2variable r-base                         \ room 0 in the store
: r-place ( -- )                         \ the last 8 KB of range 2 (the
  2 store-range 2swap 2drop              \ editor's copy is at its start)
  r-size r-count * 0 d-  r-base 2! ;
: r-at ( n -- d )   r-size um* r-base 2@ d+ ;
: r-fill ( n -- )   r-size 0 do  dup i + r-buf i + c!  loop drop ;
: r-is? ( n -- f )                       \ r-buf holds room n's bytes
  dup r-buf c@ =  swap r-size 1- + 255 and  r-buf r-size 1- + c@ =  and ;
: >room ( n -- )   r-buf swap r-at r-size >store ;
: room> ( n -- )   r-at r-buf r-size store> ;
: right ( f -- )   if ." right" else ." wrong" then cr ;
: store-demo ( -- )
  store? 0= if ." No store in this firmware" cr exit then
  r-place
  r-count 0 do  i r-fill  i >room  loop
  ." Eight rooms in the store from " r-base 2@ d. cr
  5 room>  ." Room 5 read back: "  5 r-is? right
  0 r-fill  r-buf 2 r-at r-size store-swap
  ." Room 0 swapped with room 2: "  2 r-is?  2 room> 0 r-is? and right
  0 r-at 7 r-at r-size store-move  7 room>
  ." Room 0 copied over room 7 in the store: "  0 r-is? right ;
