\ brk.fs - stops a program in a word: it shows the stack there and waits
\ for a key.  break-at.fs (an overlay) loads it the first time  break-at
\ is typed; it stays (1.3 KB) until  -brk  or the program's marker.
\ A marker that takes it out leaves a stop in an older word behind, and
\ that word would then call memory that is gone: unbreak first.
\     break-at walls      the next time walls runs, the program stops:
\         Stop in walls  <2> 152 112
\         C go on  U go on, no more stops  B backtrace  Q quit
\     unbreak             walls as it was (U does that too)
\ One word at a time.  The stop is where the word starts, with the stack
\ it is given; when its first bytes are not a whole number of simple
\ instructions it is at its first call instead (the instructions before
\ that have run).  A word that has neither before a branch can not be
\ stopped in.  Short words that Tali copies into others (inlining, up to
\ nc-limit bytes) stop only where they are called, not where copied.
\ Q quits the program as an error does, so  bt  shows how it got there.
\ Needs neo-min.fs.
marker -brk0
decimal
here constant brk-here                   \ where it starts
variable brk-nc   nc-limit @ brk-nc !   0 nc-limit !
variable brk-nt   variable brk-at        \ the word, where its code changed
create brk-old 3 allot                   \ the 3 bytes that were there
create brk-tr 12 allot                   \ a stop at the start: those
                                         \ instructions, then a jump back
variable brk-to                          \ a stop at a call: what it calls
: unbreak ( -- )                         \ the code as it was
  brk-at @ ?dup if brk-old swap 3 move  0 brk-at ! then ;
: -brk ( -- )   unbreak -brk0 ;           \ out of the memory
assembler-wordlist >order
: brk-rs ( -- )                          \ the return stack, for bt
  [ $B0 stx.z  useraddr @ $80 + stx  tsx  useraddr @ $81 + stx  0 ldy.#
    -->  $101 lda.x  useraddr @ $82 + sta.y  inx iny  64 cpy.#  <b bne
    $B0 ldx.z ] ;
previous
: brk-keys ( -- )
  cr ." Stop in " brk-nt @ name>string type space .s
  cr ." C go on  U go on, no more stops  B backtrace  Q quit" cr
  begin key $DF and
    dup [char] Q = if true abort" Stopped" then
    dup [char] U = if drop unbreak exit then
    dup [char] B = if brk-rs  s" bt" evaluate then
  [char] C = until ;
assembler-wordlist >order
here  pla pla  ' brk-keys jsr  brk-tr jmp  constant brk-b    \ at the start
here  ' brk-keys jsr  brk-to jmp.i  constant brk-a          \ at a call
previous
: brk-len ( op -- n )                    \ a 65C02 instruction's length
  dup $20 = if drop 3 exit then
  dup 15 and  dup 0= if drop dup $10 and if drop 2 exit then
    $80 < if 1 else 2 then exit then
  dup 9 = if drop $10 and if 3 else 2 then exit then
  nip  dup 12 < if dup 3 = over 8 = or over 10 = or swap 11 = or
    if 1 else 2 then exit then  drop 3 ;
: brk-flow? ( op -- f )                  \ goes elsewhere: not copied
  dup 15 and 0= over $10 and 0<> and     \ branches
  over $80 = or  over $40 = or  over $60 = or  over 0= or
  over $4C = or  over $6C = or  over $7C = or  swap 15 and 15 = or ;
: brk-patch ( a target -- )              \ JSR target at a, kept to undo
  over brk-old 3 move  over brk-at !
  over $20 swap c!  swap 1+ ! ;
: break-at ( "name" -- )
  unbreak
  parse-name find-name ?dup 0= if ." No such word" cr exit then
  dup brk-nt !  name>int
  dup brk-here u< if ." (unbreak before -brk or a marker)" cr then
  0                                        ( xt off )
  begin
    2dup + c@                              ( xt off op )
    dup $20 = if drop +  dup 1+ @ brk-to !  brk-a brk-patch exit then
    dup brk-flow? if drop 2drop ." It can not be stopped in" cr exit then
    brk-len +  dup 3 < 0=
  until                                    ( xt n )
  >r  dup brk-tr r@ move                   \ the first instructions,
  dup r@ +  $4C brk-tr r@ + c!  brk-tr r> + 1+ !   \ then JMP back
  brk-b brk-patch ;
brk-nc @ nc-limit !
