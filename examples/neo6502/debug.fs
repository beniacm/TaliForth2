\ debug.fs - debug name : runs a word a step at a time and shows where
\ it is and the stack after each step.  An overlay (need debug).
\     3 debug p1
\     p1+0 stack check <1> 3     Space I C Q
\     p1+3 code <1> 3            Space I C Q
\     ...
\     p1+70 call sq+0 <1> 14     Space I C Q
\     p1+76 code <1> 196         Space I C Q
\     Done <1> 197
\ Space does the step, I goes into the call of a word of yours, C runs
\ the rest without stops, Q stops (as an error does).  A step is a call
\ (with its number, text or branch), or the 65C02 code up to the next
\ call, branch or jump: a branch is decided by the step.  So a word that
\ Tali copied in (inlining) or fused (phrases) is code, as is an opt:
\ word that I goes into.  The place is always the word whose code it is,
\ found again at each step (name+offset), $address where no word is.
\ How it works: each piece of code is copied and run, with A, Y and the
\ flags as the last piece left them and a return stack of its own (so
\ >r r> i j work across steps); calls are run whole.  What it can not run
\ by pieces it names when it meets it and then runs on without stops:
\ JMP (abs,X), BRK, RTI, WAI, STP, and a call of the compiler (DOES>).
\ I does not go into kernel words, into words that CREATE or DOES>
\ made (it steps over them) or into words without a name.  Words of
\ your own that read data after their call (as the kernel's literals
\ do, which it knows) can not be stepped: step over them.
\ Needs neo-min.fs.
decimal
variable db-nc   nc-limit @ db-nc !   0 nc-limit !

\ ---- The kernel's routines that have data after their call, found in
\ code compiled for this (as save-app.fs does): 0 a cell, 1 a byte, 2 two
\ cells, 3 three, 4 a byte and a cell, 5 a text, 6 a branch target, 7 an
\ API descriptor, 8 the compiler.
: %s1 1000 ;   : %s2 7 ;   : %s3 100000. ;   : %s5 if then ;
: %s6 do loop ;   : %s7 ?do 1 +loop ;   : %s8 case 1 of endof endcase ;
: %s11 create does> ;   create %s10
' %s3 1+ @ 8 - constant %plit
' %s10 1+ @ constant db-pfa              \ CREATE's run time
' drop 1+ @ constant db-uf               \ the stack checks (20 bytes)
' %s11 6 + dup c@ $20 =  swap 1+ @ and  constant db-does   \ DOES>' run time
: db-api, ( -- )   s" ticks" find-name ?dup if name>int 1+ @ , 7 c, then ;
create db-rts
%plit ,  0 c,   %plit 20 + , 1 c,   %plit 8 + , 2 c,   %plit 12 + , 3 c,
%plit 16 + , 4 c,   %plit 4 + , 5 c,   ' %s5 1+ @ , 6 c,   ' %s6 4 + @ , 6 c,
' %s7 1+ @ , 6 c,   ' %s7 13 + @ , 6 c,   ' %s8 5 + @ , 6 c,
%plit 12 - , 8 c,   %plit 6 - , 8 c,   ' %s11 4 + @ , 8 c,
' %s1 1+ @ , 0 c,   ' %s2 1+ @ , 1 c,
db-api,  0 ,
: db-kind ( target -- kind | -1 )
  db-rts begin dup @ while  2dup @ = if nip 2 + c@ exit then  3 + repeat
  2drop -1 ;
: db-desc ( a -- n )                     \ an API descriptor's length
  dup begin dup c@ dup $FF <> while  $C0 and $40 = if 1+ then 1+ repeat
  drop 1+  begin dup c@ $FF <> while 1+ repeat 1+  swap - ;
create db-dlen  2 c, 1 c, 4 c, 6 c, 3 c, 0 c, 2 c,
: db-data ( a kind -- n )                \ bytes after the call, at a
  dup 5 = if drop @ 2 + exit then  dup 7 = if drop db-desc exit then
  nip db-dlen + c@ ;

\ ---- Instructions --------------------------------------------------------
: db-len ( op -- n )                     \ (as brk.fs)
  dup $20 = if drop 3 exit then
  dup 15 and  dup 0= if drop dup $10 and if drop 2 exit then
    $80 < if 1 else 2 then exit then
  dup 9 = if drop $10 and if 3 else 2 then exit then
  nip  dup 12 < if dup 3 = over 8 = or over 10 = or swap 11 = or
    if 1 else 2 then exit then  drop 3 ;
: db-bb? ( op -- f )   $0F and $0F = ;   \ BBR BBS: op zp offset
: db-br? ( op -- f )   dup $1F and $10 =  over $80 = 0= and  swap db-bb? or ;
: db-bad? ( op -- f )                    \ can not be run by pieces
  dup $7C = over 0= or over $40 = or over $CB = or swap $DB = or ;
: db-end? ( op -- f )                    \ ends a piece of code
  dup $20 = over db-br? or  over $4C = or  over $6C = or  over $80 = or
  over $60 = or  swap db-bad? or ;

\ ---- Running a piece: copied to db-buf, after code that puts back the
\ word's registers and its return stack; the stubs keep them again and
\ set db-flag: 0 went on, 1 the branch was taken, 2 the word ended -----
variable db-s0   variable db-s1   variable db-xs   variable db-flag
variable db-a   variable db-y   variable db-p
create db-buf 128 allot   variable db-n
assembler-wordlist >order
here  db-flag sty  db-xs stx  tsx  db-s1 stx  db-s0 ldx  txs  db-xs ldx  rts
constant db-out
here  php  db-a sta  db-y sty  pla  db-p sta  0 ldy.#  db-out jmp
constant db-o0                           \ went on
here  php  db-a sta  db-y sty  pla  db-p sta  1 ldy.#  db-out jmp
constant db-o1                           \ the branch was taken
here  php  db-a sta  db-y sty  pla  db-p sta  2 ldy.#  db-out jmp
constant db-esc                          \ the word has ended
: db-p! ( -- )   [ php  pla  db-p sta ] ;           \ the flags of now
: db-rsp ( -- s )   [ dex dex  db-xs stx  tsx  txa  db-xs ldx  0 sta.zx  1 stz.zx ] ;
previous
: db, ( c -- )   db-buf db-n @ + c!  1 db-n +! ;
: db2, ( x -- )   dup 255 and db,  8 rshift db, ;
: db-a, ( op a -- )   swap db, db2, ;
25 constant db-in                        \ bytes of what db-start writes:
: db-start ( -- )   0 db-n !             \ STX xs TSX STX s0 LDX s1 TXS
  $8E db-xs db-a,  $BA db,  $8E db-s0 db-a,  $AE db-s1 db-a,  $9A db,
  $AD db-p db-a,  $48 db,  $AE db-xs db-a,  $AD db-a db-a,  $AC db-y db-a,
  $28 db, ;                              \ LDA p PHA LDX xs LDA a LDY y PLP
: db-go ( -- flag )   0 db-flag !  db-buf execute  db-flag c@ ;
: db-copy ( a n -- )   begin dup while over c@ db, 1 /string repeat 2drop ;

\ ---- Where it is --------------------------------------------------------
variable db-pc                           \ the next step
variable db-run                          \ C: no more stops
variable db-at   variable db-nt          \ looking for the word of an address
: db-word? ( nt -- )
  dup name>int  db-at @ swap -  over wordsize u< if db-nt ! else drop then ;
: db-word ( a -- nt | 0 )                \ the word whose code has it
  db-at !  0 db-nt !
  useraddr @ 9 + c@ 0 ?do
    useraddr @ 10 + i 2* + @
    begin ?dup while  dup db-word?  before repeat
  loop  db-nt @ ;
: db-hex ( u -- )   ." $" base @ >r hex 0 <# #s #> type r> base ! ;
: db-place ( a -- )                      \ name+offset
  dup db-word ?dup if  dup name>string type  [char] + emit
    name>int - 0 .r  else db-hex then ;
: db-push ( x -- )                       \ on the word's return stack
  db-s1 c@ $100 +  over 8 rshift over c!  1-  swap 255 and swap c!
  db-s1 c@ 2 - db-s1 c! ;
: db-pop ( -- x )
  db-s1 c@ $101 + dup c@ swap 1+ c@ 8 lshift or  db-s1 c@ 2 + db-s1 c! ;

\ ---- One step -------------------------------------------------------------
variable db-e   variable db-k   variable db-d   variable db-op
: db-sx ( c -- n )   dup 127 > if 256 - then ;
: db-piece ( -- a )                      \ where the code piece ends
  db-pc @ dup  begin dup c@ db-end? 0= while
    dup c@ db-len +  2dup swap - 64 > if nip exit then
  repeat nip ;
: db-code ( -- )                         \ code, maybe with a branch
  db-start  db-pc @ db-piece dup db-e !  over - db-copy
  db-e @ c@ db-br? 0= if  $4C db-o0 db-a,  db-go drop  db-e @ db-pc ! exit then
  db-e @ c@ dup db,  db-bb? if db-e @ 1+ c@ db, 3 else 2 then  ( len )
  3 db,  $4C db-o0 db-a,  $4C db-o1 db-a,             \ taken: to db-o1
  db-e @ + db-k !                        \ after the branch
  db-go if db-k @ dup 1- c@ db-sx + else db-k @ then db-pc ! ;
: db-run-on ( -- )                       \ from here without stops
  db-start  $4C db-pc @ db-a,  db-go drop  2 db-flag ! ;
: db-call ( -- )                         \ a call and its data
  db-pc @ 1+ @  db-start  $20 over db-a,
  db-kind dup db-k !  8 = if
    ." It compiles (DOES>): runs on" cr  db-run-on exit then
  db-k @ 0< if 0 else db-pc @ 3 + db-k @ db-data then db-d !
  db-k @ 6 = if  db-n @ 5 + db-buf + db2,              \ a branch target
    $4C db-o0 db-a,  $4C db-o1 db-a,
    db-go if db-pc @ 3 + @ else db-pc @ 5 + then db-pc ! exit then
  db-pc @ 3 + db-d @ db-copy  $4C db-o0 db-a,
  db-go drop
  db-k @ 5 = if                          \ a text: where it really is
    swap  db-pc @ db-buf - db-in - +  swap  then
  db-pc @ 3 + db-d @ + db-pc ! ;
: db-what ( -- )                         \ what the step is
  db-op @ $20 <> if ."  code" exit then
  db-pc @ 1+ @ dup db-kind  dup 0 5 within if 2drop ."  number" exit then
  dup 5 = if 2drop ."  text" exit then  dup 6 = if 2drop ."  branch" exit then
  7 = if drop ."  firmware call" exit then
  dup db-uf - 20 u< if drop ."  stack check" exit then
  ."  call " db-place ;
: db-show ( -- )   cr db-pc @ db-place db-what space .s ;
: db-into ( -- f )                       \ I: into a word of yours
  db-op @ $20 <> if false exit then
  db-pc @ 1+ @  dup db-kind 0< 0= if drop false exit then
  dup $400 here within 0= if drop ."  (a kernel word: over it)" false exit then
  dup db-word 0= if drop ."  (no name: over it)" false exit then
  dup c@ $20 = if dup 1+ @ dup db-pfa =  over c@ $20 =
    rot 1+ @ db-does = and or if
    drop ."  (made by CREATE or DOES>: over it)" false exit then then
  db-pc @ 2 + db-push  db-pc !  true ;
: db-key ( -- f )                        \ wait, take a key; true: I went in
  db-show  ."    Space I C Q"  key $DF and
  dup [char] Q = if drop cr true abort" Stopped" then
  dup [char] C = if drop true db-run ! false exit then
  [char] I = if db-into exit then  false ;
: db-step ( -- f )                       \ true: the end
  db-pc @ c@ db-op !
  db-op @ $60 = if db-pop 1+ dup db-pc !  db-esc = exit then
  db-op @ $4C = if db-pc @ 1+ @ db-pc ! false exit then
  db-op @ $80 = if db-pc @ 1+ c@ db-sx db-pc @ 2 + + db-pc ! false exit then
  db-op @ $6C = if db-pc @ 1+ @ @ db-pc ! false exit then
  db-run @ 0= if db-key if false exit then then
  db-op @ db-bad? db-run @ or if
    db-run @ 0= if cr db-pc @ db-place ."  can not be stepped: runs on" then
    db-run-on true exit then
  db-op @ $20 = if db-call else db-code then
  db-flag c@ 2 = ;
: debug ( i*x "name" -- j*x )
  ' db-pc !  false db-run !  db-p!  0 db-a !  0 db-y !
  db-rsp 96 - db-s1 !                    \ the word's return stack
  db-esc 1- db-push                      \ its end comes to db-esc
  begin db-step until
  cr ." Done " .s cr ;
db-nc @ nc-limit !
