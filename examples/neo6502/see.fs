\ see.fs - SEE with a disassembler, for the lean Tali, which has no SEE
\ of its own to save memory.
\     overlay see             \ once, on a line of its own: makes see.ovl
\     see name                \ the word as 65C02 instructions
\ After that  see name  needs nothing loaded: see.ovl comes in for it and
\ goes again (see Overlays in neo-min.fs).  While it is loaded to stay
\ (by  overlay see , until  -tools ) there is also
\     addr u dis              \ any memory
\ A line is: address, operand, instruction in the assembler's notation
\ (which is the kernel's assembler word list, so this needs it), then for
\ a JSR the word that is called and what it takes from the code after it
\ (a number, a text, where a branch goes), and for a branch its target.
\ All in hex.  Needs neo-min.fs.
decimal
variable %dnc   nc-limit @ %dnc !   0 nc-limit !

\ The assembler's word for every opcode: 0 for none
create %ops 512 allot   %ops 512 erase
: %ops! ( -- )
  s" nop" assembler-wordlist search-wordlist drop 1+ @ >r
  useraddr @ 14 + @
  begin dup while
    dup name>int  dup c@ $20 =  over 1+ @ r@ = and
    if 2 + 255 and 2* %ops +  over swap ! else drop then
    before
  repeat drop  r> drop ;
%ops!

create %lens  0 c, 2 c, 2 c, 1 c,  2 c, 2 c, 2 c, 2 c,
              1 c, 0 c, 1 c, 1 c,  3 c, 3 c, 3 c, 3 c,
: %len ( opcode -- n )
  dup 15 and %lens + c@ ?dup if nip exit then
  dup 15 and if 16 and if 3 else 2 then exit then
  dup $20 = if drop 3 exit then
  dup $9F and if drop 2 exit then
  $40 and if 1 else 2 then ;

\ What Tali calls that is no word: found in code compiled for this.
\ After the address: what follows the call in the code (1 a byte, 2 a
\ cell, 4 a double number, 5 a text, 6 an address, 7 data to the end).
: %s1 1000 ;   : %s2 7 ;   : %s3 100000. ;   : %s4 s" a" ;   : %s5 if then ;
: %s6 do loop ;   : %s7 ?do 1 +loop ;   : %s8 case 1 of endof endcase ;
: %s9 create does> ;   create %s10
: %rt, ( addr what "name" -- )
  swap , c,  parse-name dup c,  here swap dup allot move ;
create %rts
' %s2 1+ @   1 %rt, lit
' %s1 1+ @   2 %rt, lit
' %s3 1+ @   4 %rt, 2lit
' %s4 1+ @   5 %rt, s"
' %s5 1+ @   6 %rt, 0branch
' %s6 1+ @   0 %rt, do
' %s6 4 + @  6 %rt, loop
' %s7 1+ @   6 %rt, ?do
' %s7 13 + @ 6 %rt, +loop
' %s8 5 + @  6 %rt, of
' %s9 7 + @  7 %rt, does>
' %s10 1+ @  7 %rt, data
' drop 1+ @  0 %rt, depth1
' + 1+ @     0 %rt, depth2
' rot 1+ @   0 %rt, depth3
' 2swap 1+ @ 0 %rt, depth4
0 ,
: %rt? ( addr -- entry | 0 )
  %rts begin dup @ while
    2dup @ = if nip exit then  dup 3 + c@ + 4 +
  repeat 2drop 0 ;
: %does? ( addr -- f )   dup c@ $20 =  swap 1+ @ [ ' %s9 7 + @ ] literal =  and ;

variable %end
: .h4 ( u -- )   0 <# # # # # #> type ;
: %name ( addr -- )                      \ the word there, if it is one
  dup %rt? ?dup if nip 3 + count type exit then
  dup %does? if drop ." does>" exit then
  dup int>name ?dup 0= if 3 - int>name else nip then
  ?dup if name>string type then ;
: %what ( addr -- what )
  dup %rt? ?dup if nip 2 + c@ exit then  %does? 7 and ;
: %after ( a n what -- a n' )            \ show what follows a call
  >r  over 3 +  space
  r@ 1 = if c@ u. 1+ then
  r@ 2 = r@ 6 = or if @ u. 2 + then
  r@ 4 = if 2@ d. 4 + then
  r@ 5 = if dup @ >r  2 +  r@ 24 min type  r> + 2 + then
  r> 7 = if
    %end @ over - 0 ?do dup i + c@ 0 <# # # #> type space loop
    2drop  %end @ over -
  then ;
: dis ( addr u -- )
  base @ >r hex  over + %end !
  begin dup %end @ u< while
    cr dup .h4 space
    dup c@ >r  r@ %len
    dup 1 = if 5 spaces else
      over 1+ over 3 = if @ else c@ then 5 u.r then
    space  r@ 2* %ops + @ ?dup if name>string type else [char] ? emit then
    r@ $20 = if
      2 spaces  over 1+ @ dup %name  %what ?dup if %after then
    then
    r@ $80 =  r@ $1F and $10 = or if
      over 1+ c@ dup 127 > if 256 - then  2 pick + 2 +  2 spaces .h4
    then
    r> drop +
  repeat drop  r> base ! ;
: see ( "name" -- )
  parse-name find-name ?dup 0= if ." No such word" exit then
  dup name>int swap wordsize  cr dup u. ." bytes" dis ;
%dnc @ nc-limit !
