\ code.fs - CODE ... END-CODE: Forth words in 65C02 assembler, written
\ with Tali's assembler (its mnemonics: lda.# sta.z lda.zx jsr rts ...)
\ and with branches by name, not by number:
\   code 2+ ( n -- n+2 )   clc  0 lda.zx  2 adc.#  0 sta.zx
\     cs if,  1 inc.zx  then,  end-code
\ CODE starts the word, END-CODE ends it with an RTS (as ; does); an
\ rts  before that returns early.  A code word is never copied inline.
\ Forth's data stack is on the zero page, indexed by X: the top cell is
\ 0,x (low byte) and 1,x (high), the next one 2,x and 3,x;  inx inx
\ drops a cell,  dex dex  makes room for one.  X must be right at the
\ end; A and Y are free, and the cells $24 to $27 until a Forth word is
\ called.  A Forth word is called with  ' name jsr  (it takes and leaves
\ its cells on the stack).  >lo  and  >hi  are the bytes of a number:
\ buf >lo lda.#  .
\ Branches: a condition, then  if, ... then,  or  if, ... else, ... then,
\ and the loops  begin, ... cond until,   begin, ... again,
\ begin, ... cond while, ... repeat, .  The conditions are the flags the
\ last instruction left:  eq ne (zero or not), cs cc (carry set or
\ clear), mi pl (negative or not), vs vc (overflow).  A branch reaches
\ 127 bytes; a longer one is refused while it is compiled.  again,  (and
\ so  repeat, ) is a jmp: it reaches anywhere.
\ Names that cost nothing once the file is loaded (with neo-min.fs they
\ are tools, which  -tools  takes out; the code and data stay):
\   entry name      names this place: a routine for  name jsr , a place
\                   for  name jmp  or data ( name lda ).  In a definition
\                   the name compiles a call to it.
\   x equ name      names a number:  $FF00 equ api  (in a definition it is
\                   compiled as a number); for a place in the code take
\                   HERE first:  obuf sta  here 2 - equ at
\   u bytes: name  u bytes of data, named as by equ (not between routines)
\ routines ... end-routines  is assembler without a Forth word, for code
\ with entries.  An entry is not made inside a code word or a
\ definition; it can name a Forth routine without a header:
\ entry t2*  :noname 2* ; drop   and then  : x t2* ;
\ Without neo-min.fs the names are Forth words with their headers in the
\ code: between routines a BRA jumps over each (so a routine may run on
\ into the next entry).
\ With neo-min.fs this file is an overlay: a file of code words starts
\ with  overlay code  (made the first time), and  -tools  at its end
\ takes code.fs out of the memory again.  Without neo-min.fs:
\ fload code.fs , and it stays (1.8 KB), its names as Forth words.
\ The conditions' short names hide words of the same names while code.fs
\ is in.

decimal
create %in 0 c,                         \ 1 in a code word, 2 in routines
: eq ( -- op )   $D0 ;   : ne ( -- op )   $F0 ;  \ each: the branch that
: cs ( -- op )   $90 ;   : cc ( -- op )   $B0 ;  \ jumps when it does
: mi ( -- op )   $10 ;   : pl ( -- op )   $30 ;  \ not hold
: vs ( -- op )   $50 ;   : vc ( -- op )   $70 ;
: >lo ( x -- b )   255 and ;              \ for lda.# and the like
: >hi ( x -- b )   8 rshift 255 and ;
: %far ( n -- n )   dup -128 128 within if exit then
  ." code: a branch over " abs . ." bytes" cr abort ;
: if, ( op -- a )   c, 0 c, here ;
: then, ( a -- )   here over - %far  swap 1- c! ;
: else, ( a -- a' )   $80 if,  swap then, ;
: begin, ( -- a )   here ;
: until, ( a op -- )   c,  here 1+ - %far c, ;
: again, ( a -- )   $4C c, , ;
: while, ( a op -- a' a )   if, swap ;
: repeat, ( a' a -- )   again, then, ;
: %lab ( a "name" -- )                  \ a label: its address, or a call
  create , immediate  does> @  state @ if $20 c, , then ;
: %equ ( x "name" -- )                  \ a number, or one compiled
  create , immediate  does> @  state @ if postpone literal then ;
\ With neo-min.fs labels go below the tools, in a room of their own
variable %lh   variable %llo   1 %llo !         \ (1: none yet)
\ Without it a label's header goes between the routines: a BRA over it
variable %br   0 %br !
: %nm ( c-addr u -- x | 0 )   find-name dup if name>int execute then ;
s" tool0" %nm constant %t0   s" mem-end" %nm constant %me   \ or 0
: %here! ( addr -- )   [ ' here 3 + c@ ] literal ! ;
: %{ ( -- here | 0 )                     \ HERE to the label room
  %in c@ 1 = state @ or if ." entry: not in a definition" cr abort then
  %t0 ?dup 0= if  %in c@ 2 = if $80 if, %br ! then  0 exit  then
  dup @ %llo @ <> if                     \ a room below the tools
    dup @ ?dup 0= if %me then  600 -
    2dup swap !  dup %llo !  %lh !
  then drop
  here  %lh @ %here! ;
: %} ( here | 0 -- )                \ and back
  ?dup if  here %lh ! %here!
    %lh @ %llo @ 600 + u> if ." code: too many labels" cr abort then
  exit then  %br @ ?dup if then, 0 %br ! then ;
: %at ( here | 0 -- )         \ without neo-min.fs: HERE after the header
  0= if here latestxt >body ! then ;
: entry ( "name" -- )   here %{ dup >r swap %lab %}  r> %at ;
: bytes: ( u "name" -- )       \ u bytes; not between routines
  here %{ dup >r swap %equ %}  r> %at  allot ;
: equ ( x "name" -- )   %{ swap %equ %} ;
: code ( "name" -- )   :  postpone [  assembler-wordlist >order  1 %in c! ;
: routines ( -- )   assembler-wordlist >order  2 %in c! ;
: end-routines ( -- )   previous  0 %in c! ;
: end-code ( -- )
  %in c@ 1 <> if ." end-code: no code word" cr abort then
  previous  0 %in c!  postpone ;  never-native ;
