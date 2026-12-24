\ store-demo.fs - a game's rooms kept in the firmware's store: four of
\ 1 KB, made once, and one at a time in Forth's memory, where the game
\ works on it.  Each step says what it found.
\   fload store.fs   fload store-demo.fs   store-demo
\ The rooms are the last 4 KB of range 2.  The editor (edit.fs) keeps its
\ copy at the start of range 2: ide.img's size and 2 bytes more (about
\ 17.1 KB of the 21 KB), so about 4.3 KB after it are free.  When the
\ editor's copy would reach the rooms (a larger ide.img), the demo says so
\ and writes nothing.
\ Remove it again with:  -store-demo
marker -store-demo
decimal
1024 constant r-size   4 constant r-count
create r-buf r-size allot                \ the room in Forth's memory
2variable r-base                         \ room 0 in the store
: r-ed ( -- u )                          \ the editor's copy: its bytes
  s" ide.img" file-stat if drop 2drop 0 exit then  drop drop  2 + ;
: r-place ( -- f )                       \ the last 4 KB of range 2; false:
  2 store-range  r-size r-count * 0 d-  2dup r-base 2!   \ the editor's
  2swap r-ed 0 d+  d- nip 0< 0= ;        \ copy would reach them
: r-at ( n -- d )   r-size um* r-base 2@ d+ ;
: r-fill ( n -- )   r-size 0 do  dup i + r-buf i + c!  loop drop ;
: r-is? ( n -- f )                       \ r-buf holds room n's bytes
  dup r-buf c@ =  swap r-size 1- + 255 and  r-buf r-size 1- + c@ =  and ;
: >room ( n -- )   r-buf swap r-at r-size >store ;
: room> ( n -- )   r-at r-buf r-size store> ;
: right ( f -- )   if ." right" else ." wrong" then cr ;
: store-demo ( -- )
  store? 0= if ." No store in this firmware" cr exit then
  r-place 0= if ." No room: the editor's copy (ide.img) reaches the rooms" cr exit then
  r-count 0 do  i r-fill  i >room  loop
  ." Four rooms in the store from " r-base 2@ d. cr
  3 room>  ." Room 3 read back: "  3 r-is? right
  0 r-fill  r-buf 2 r-at r-size store-swap
  ." Room 0 swapped with room 2: "  2 r-is?  2 room> 0 r-is? and right
  0 r-at 3 r-at r-size store-move  3 room>
  ." Room 0 copied over room 3 in the store: "  0 r-is? right ;
