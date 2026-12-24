\ store.fs - the firmware's store from Forth: one block of 128 KB beside
\ the 6502's 64 KB, which stays whole.  It holds the video RAM (store
\ addresses 0 to 76799), the graphics objects (76800 to 109567) and
\ after them 21504 bytes that only these words reach (109568 up).  A
\ firmware without the store (API group 12, functions 7 to 10) gives a
\ clean refusal: each word says so and aborts, and  store?  is false.
\ Store addresses are double numbers (109568. or  2 store-range ).
\   store?          ( -- f )               the firmware has the store
\   store-range     ( n -- d-start d-end ) 0 all of it, 1 free after the
\                                          loaded .gfx, 2 always free (the
\                                          21504 bytes), 3 the video RAM
\                                          the screen mode leaves
\   >store          ( addr d u -- )        u bytes from addr to the store
\   store>          ( d addr u -- )        and back
\   store-swap      ( addr d u -- )        exchanged
\   store-move      ( d-from d-to u -- )   inside the store (the blitter;
\                                          the two parts must not overlap)
\ Ranges that leave the store or the 6502's memory, or meet the firmware's
\ control block ($FF00 up), are refused, and nothing is changed.
\ The editor (edit.fs) keeps its copy at the start of range 2: ide.img's
\ size and 2 bytes (about 17.1 KB), so about 4.3 KB at the end of range 2
\ are free beside it.  Use range 2 from its end; a program that writes
\ over the editor's copy costs the next  edit  a load from the stick.
\ What is in the store stays there while the Neo runs, not after power
\ off.  An example: store-demo.fs.  Needs neo-min.fs (or neo-more.fs).
\ Remove it again with:  -store

marker -store
decimal
12  7 api: %>store ( u d addr -- ior )   0 w, 2 d, 5 w, ;in ior, ;api
12  8 api: %store> ( u d addr -- ior )   0 w, 2 d, 5 w, ;in ior, ;api
12  9 api: %swap ( u d addr -- ior )   0 w, 2 d, 5 w, ;in ior, ;api
12 10 api: %range ( n -- d-start d-end ior )   0 b, ;in 0 d, 4 d, ior, ;api

\ True when the firmware has the store (API group 12, functions 7 to 10).
\ A firmware without it leaves the answer's place as it was: 0.
: store? ( -- f )
  0 $FF08 !  0 $FF0A !  0 %range >r  or  nip nip  0<>  r> 0= and ;
: %ok ( ior -- )
  store? 0= if drop true abort" No store in this firmware" then
  abort" Not in the store (or in the 6502's memory)" ;

\ A part of the store: 0 all of it, 1 what is free after the loaded .gfx,
\ 2 always free (21504 bytes from 109568; the editor keeps its code at its
\ start), 3 the video RAM the screen mode leaves.  Aborts without a store.
: store-range ( n -- d-start d-end )   %range %ok ;

\ Copies u bytes from addr to the store at d.  Refused (an abort) when a
\ range leaves its memory or meets the control block ($FF00 up).
: >store ( addr d u -- )   swap >r swap >r swap r> r> rot  %>store %ok ;

\ Copies u bytes from the store at d to addr.  Refused as >store.
: store> ( d addr u -- )   swap >r -rot r>  %store> %ok ;

\ Exchanges u bytes at addr with those in the store at d.  Refused as
\ >store.
: store-swap ( addr d u -- )   swap >r swap >r swap r> r> rot  %swap %ok ;

\ Copies u bytes inside the store, from d-from to d-to, with the blitter
\ (its pages $82 and $83 are the store from 0); the two parts must not
\ overlap.  Refused as >store.
: store-move ( d-from d-to u -- )
  >r $82 + 2swap $82 + 2swap r> blit %ok ;
