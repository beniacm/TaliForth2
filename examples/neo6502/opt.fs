\ opt.fs - an optimizing compiler for Tali Forth 2 on the Neo6502.
\
\ Write and try a word with  :  as usual.  When it works and has to be
\ fast, change  :  to  opt:  and load it again: the same text becomes
\ 65C02 code that works on the variables and constants themselves
\ instead of pushing everything on the stack first.
\
\   variable n   create seen 256 allot
\   opt: count ( c -- )   seen + dup c@ 1+ swap c!  1 n +! ;
\
\ What it does: numbers, constants and the addresses of variables are
\ kept back until they are used, so  x @ 5 + y !  is seven instructions
\ with no stack at all,  1 x +!  is INC, a comparison before IF WHILE
\ UNTIL is a compare and a branch, and bytes ( c@ c! ) are worked on as
\ bytes.  Words it knows:
\   + - and or xor invert negate 1+ 1- 2* 2/ cells cell+ char+
\   = <> < > u< u> 0= 0<> 0<   @ c@ ! c! +!   dup drop swap over
\   if else then begin while repeat until again   true false [char]
\   n for ... next  with  i  a byte, 0 up to n-1 (see below)
\ Every other word is called (or copied inline) as Tali does it, after
\ what was kept back has been put on the stack, so all of Forth can be
\ used inside  opt:  - it is only not faster there.
\
\ Tables and records.  A byte in memory can be the index into a table:
\   i c@ table + c@     is   LDY i  LDA table,Y     ( @ ! c! +! as well)
\ so a loop over records keeps its counter in a byte and the fields in
\ rows of their own (see game.fs: the actors).  A word that is nothing
\ but a number and + , like   : a-time ( n -- a ) [ actors 448 + ] literal + ;
\ counts as that number and + , so the rows can have names.  A cell in
\ the zero page can be a pointer:   p @ c@   is  LDA (p) , and
\ p @ 9 + c@   LDY #9  LDA (p),Y .  literal  after  [ ... ]  is a number.
\ It takes for granted that the index byte is not in the table it is the
\ index of, and that what is stored through a table or a pointer is not
\ an index byte that is still in use.
\
\ It is a tool (neo-min.fs): it sits at the top of the memory, 11.4 KB of
\ it, and  -tools  takes it out again; what it has compiled stays and
\ needs nothing of it.  As an overlay it is there in a second:
\   overlay opt    ...the words with opt:...   -tools
\ ( overlay opt  on a line of its own; the first time it compiles this
\ file and writes opt.ovl.  Then  opt:  alone brings it in as well.)
\ Inside an  opt:  word there are no stack underflow checks, other words
\ of up to  opt-limit  bytes (24) are copied inline, and a VALUE is read
\ with a call.  opt-bench.fs times the same words both ways.
\ Needs the Tali kernel of this branch (the one with the compile hook)
\ and neo-min.fs.

decimal
11500 tools
variable %nc   nc-limit @ %nc !   0 nc-limit !

\ All names here begin with % so that none hides a word of yours.

\ ---- Is the hook there? ---------------------------------------------------
useraddr @ 44 + constant %hk          \ the kernel's compile hook
variable %seen   false %seen !
: %probe ( x what -- )                \ compiles the one thing as Tali would
  true %seen !  0 %hk !  1 = if name>int execute else postpone literal then ;
%hk @   ' %probe %hk !   : %p 1 ;   %hk !
: %need ( -- )
  %seen @ 0= if cr ." opt.fs needs a Tali kernel with the compile hook" cr abort then ;
%need

\ ---- What is kept back ----------------------------------------------------
\ Up to four items above the real stack, 8 bytes each:
\   +0 kind  +1 operation  +2 value, or left operand  +4 its kind
\   +5 kind of the right operand  +6 right operand
0 constant %k                         \ a number
1 constant %m                         \ the cell at an address
2 constant %b                         \ the byte at an address
3 constant %e                         \ left operation right, not worked out yet
4 constant %t                         \ (operands only) the top of the real stack
5 constant %n                         \ and the one under it
create %vs 32 allot   variable %vn
create %val 8 allot
variable %lk  variable %lv  variable %rk  variable %rv  variable %op
variable %dk  variable %dv            \ where a result goes
variable %bias                        \ added to stack offsets: after INX
variable %abs?                        \ a JMP was compiled: never inline
\ Kinds 6 and 7: the cell and the byte that a pointer in the zero page
\ points to; the value is the pointer's address + 256 * what is added.
\ A number + a byte in memory is an index: kinds from 128, even the cell
\ there and odd the byte; (kind - 128) / 2 says which byte, of these:
create %ix 16 allot   variable %nix
variable %yv                          \ what Y holds now: the address of
                                      \ an index, $FF00 + a number, or 0
: %r? ( kind -- f )   4 6 within ;     \ on the real stack?
: %bk? ( kind -- f )                  \ a byte: its high byte is 0
  dup %b = over 7 = or  swap dup 127 > swap 1 and 0<> and or ;
variable opt-limit   24 opt-limit !    \ words up to this size are copied inline
: %c, ( xt -- )                       \ compile a word as Tali does it, but
  nc-limit @ >r  strip-underflow @ >r   \ inline and without stack checks
  0 %yv !
  opt-limit @ nc-limit !  true strip-underflow !
  compile,  r> strip-underflow !  r> nc-limit ! ;
: %L ( -- kind val )   %lk @ %lv @ ;
: %R ( -- kind val )   %rk @ %rv @ ;
: %D ( -- kind val )   %dk @ %dv @ ;
: %top ( -- item )   %vn @ 1- 8 * %vs + ;
: %2nd ( -- item )   %vn @ 2 - 8 * %vs + ;
: %e? ( item -- f )   c@ %e = ;
: %byte? ( kind val -- f )            \ is its high byte zero for sure?
  over %bk? if 2drop true exit then  256 u< swap %k = and ;
: %same? ( -- f )                     \ the result goes where L is
  %lk @ %dk @ =  %lv @ %dv @ = and  %lk @ 0<> and  %dk @ 6 < and ;
: %same8? ( -- f )                    \ the same for a byte in memory
  %dk @ %m =  %lk @ %m = %lk @ %b = or and  %lv @ %dv @ = and ;
: %reals ( -- n )                     \ operands that are on the real stack
  %lk @ %r? 1 and  %rk @ %r? 1 and + ;

\ ---- Instructions ---------------------------------------------------------
: %fwd ( addr -- )   here over 1+ - swap c!  0 %yv ! ;   \ a short branch to here
: %pops ( n -- )   2* 0 ?do $E8 c, loop ;           \ inx inx for each
: %real ( kind which -- offset )
  swap %t = if 0 else 2 then + %bias @ + 255 and ;
: %kbyte ( val which -- b )   if 8 rshift then 255 and ;
: %ldy ( kind -- )                    \ its index into Y, if it is not there
  $7E and %ix + @  dup %yv @ = if drop exit then
  dup %yv !  dup 256 u< if $A4 c, c, else $AC c, , then ;
: %wr ( kind val which -- kind val which )   \ written: was it Y's index?
  2 pick 3 < if 2dup + %yv @ = if 0 %yv ! then then ;
: %alu ( kind val which base -- )     \ ora and eor adc sta lda cmp sbc
  >r
  2 pick %k = if %kbyte nip  r> 9 + c, c, exit then
  2 pick %bk? over and if drop 2drop  r> 9 + c, 0 c, exit then
  2 pick %r? if nip %real  r> $15 + c, c, exit then
  2 pick 127 > if rot %ldy  +  r> $19 + c, , exit then
  2 pick 5 > if                       \ through a pointer: (zp) or (zp),y
    over 8 rshift +  rot drop          ( val n )
    ?dup 0= if r> $12 + c, c, exit then
    $FF00 or  dup %yv @ = if drop else
      dup 1- %yv @ = if $C8 c, else $A0 c, dup c, then  %yv ! then
    r> $11 + c, c, exit then
  + nip  dup 256 u< if r> 5 + c, c, else r> $0D + c, , then ;
: %lda ( kind val which -- )   $A0 %alu ;
: %sta ( kind val which -- )   %wr $80 %alu ;
: %stz ( kind val which -- )
  %wr  2 pick %r? if nip %real $74 c, c, exit then
  2 pick 5 > if $A9 c, 0 c, $80 %alu exit then
  + nip  dup 256 u< if $64 c, c, else $9C c, , then ;
: %rmw ( kind val which base -- )     \ inc $E6 dec $C6 asl $06 rol $26
  >r  %wr  2 pick %r? if nip %real r> $10 + c, c, exit then
  + nip  dup 256 u< if r> c, c, else r> 8 + c, , then ;

\ ---- Working out an expression into D -------------------------------------
\ operations: 1 + 2 - 3 and 4 or 5 xor 6 2* 7 2/
\             8 = 9 <> 10 u< 11 < 12 u>= 13 >=
create %bases 0 c, $60 c, $E0 c, $20 c, $00 c, $40 c,
: %base ( -- base )   %bases %op @ + c@ ;
: %lo ( -- )
  %op @ 3 <  %rk @ %k = and  %rv @ 255 and 0= and
  %lk @ %dk @ = and  %lv @ %dv @ = and if          \ x + $nn00 into x: the
    %op @ 1 = if $18 else $38 then c, exit then    \ low byte stays
  %op @ 1 = if $18 c, then  %op @ 2 = if $38 c, then
  %L 0 %lda  %R 0 %base %alu  %D 0 %sta ;
: %hi ( -- )
  %op @ 3 < if
    %same? %rk @ %k = and %rv @ 256 u< and if      \ x + byte into x
      %op @ 1 = if $90 c, here 0 c, %D 1 $E6 %rmw
      else $B0 c, here 0 c, %D 1 $C6 %rmw then %fwd exit then
  else
    %L %byte? %R %byte?
    %op @ 3 = if or
    else 2dup and if 2drop true
         else nip if %same? 0= if %L 1 %lda %D 1 %sta then exit then false
         then
    then
    if %D 1 %stz exit then
  then
  %L 1 %lda  %R 1 %base %alu  %D 1 %sta ;
: %cmp1 ( -- bcc )                    \ compare L with R; the branch taken when true
  %op @ 10 < if
    %rk @ %k = %rv @ 0= and if
      %L 0 %lda  %L %byte? 0= if %L 1 $00 %alu then
    else
      %L 0 %lda  %R 0 $C0 %alu
      %L %byte? %R %byte? and 0= if
        $D0 c, here 0 c,  %L 1 %lda  %R 1 $C0 %alu  %fwd then
    then
    %op @ 8 = if $F0 else $D0 then exit then
  %op @ 11 = %rk @ %k = and %rv @ 0= and if %L 1 %lda $30 exit then
  %L 0 %lda  %R 0 $C0 %alu
  %L %byte? %R %byte? and if $90 exit then
  %L 1 %lda  %R 1 $E0 %alu
  %op @ 10 = if $90 exit then
  $50 c, 2 c,  $49 c, $80 c,  $30 ;
: %cmp ( -- bcc )
  %op @ 11 > if -2 %op +! %cmp1 $20 xor  2 %op +! else %cmp1 then ;
: %compute ( -- )                     \ both bytes
  %op @ 7 > if                        \ a comparison: -1 or 0
    %cmp c, 4 c,  $A9 c, 0 c,  $80 c, 2 c,  $A9 c, $FF c,
    %D 0 %sta  %D 1 %sta exit then
  %op @ 6 = if
    %same? if %D 0 $06 %rmw  %D 1 $26 %rmw exit then
    %L 0 %lda $0A c, %D 0 %sta  %L 1 %lda $2A c, %D 1 %sta exit then
  %op @ 7 = if
    %L 1 %lda  $C9 c, $80 c,  $6A c,  %D 1 %sta
    %L 0 %lda  $6A c,  %D 0 %sta exit then
  %same? %rk @ %k = and %rv @ 1 = and if           \ x + 1, x - 1 into x
    %op @ 1 = if %D 0 $E6 %rmw  $D0 c, here 0 c,  %D 1 $E6 %rmw  %fwd
    else %D 0 %lda  $D0 c, here 0 c,  %D 1 $C6 %rmw  %fwd  %D 0 $C6 %rmw then
    exit then
  %lo %hi ;
: %compute8 ( -- )                    \ the low byte only: operations 1 to 6
  %op @ 6 = if
    %same8? if %D 0 $06 %rmw else %L 0 %lda $0A c, %D 0 %sta then exit then
  %same8? %rk @ %k = and %rv @ 1 = and %op @ 3 < and if
    %D 0  %op @ 1 = if $E6 else $C6 then %rmw exit then
  %lo ;

\ ---- From kept back to the real stack -------------------------------------
: %>E ( item -- )
  dup 1+ c@ %op !  dup 2 + @ %lv !  dup 4 + c@ %lk !
  dup 5 + c@ %rk !  6 + @ %rv ! ;
: %real! ( item -- )                  \ the code that pushes it
  dup %e? if
    %>E  %t %dk !  0 %dv !
    %reals 0= if $CA c, $CA c, then
    %reals 2 = if %n %dk ! then
    %compute
    %reals 2 = if 1 %pops then exit then
  $CA c, $CA c,
  dup c@ %k = if
    2 + @  dup 255 and  swap 8 rshift               ( lo hi )
    over if over $A9 c, c, $95 c, 0 c, else $74 c, 0 c, then
    dup if 2dup <> if dup $A9 c, c, then $95 c, 1 c, else $74 c, 1 c, then
    2drop exit then
  dup c@ swap 2 + @                                  ( kind addr )
  2dup 0 %lda  $95 c, 0 c,
  over %bk? if 2drop $74 c, 1 c, else 1 %lda $95 c, 1 c, then ;
: %flush1 ( -- )                      \ the lowest item
  %vs %real!  %vs 8 + %vs 24 move  -1 %vn +! ;
: %flush ( -- )   begin %vn @ while %flush1 repeat ;
: %item ( -- item )   %vn @ 4 = if %flush1 then  %vn @ 8 * %vs +  1 %vn +! ;
: %simple ( kind val -- )   %item tuck 2 + !  c! ;
: %konst ( n -- )   %k swap %simple ;
: %pop ( -- item )   -1 %vn +!  %vn @ 8 * %vs + ;
: %expr ( op -- )                     \ L op R is the new top item
  %op !  %item  %e over c!  %op @ over 1+ c!  %lv @ over 2 + !
  %lk @ over 4 + c!  %rk @ over 5 + c!  %rv @ swap 6 + ! ;

\ ---- Operands -------------------------------------------------------------
: %solid ( -- )                       \ an expression on top becomes real
  %vn @ if %top %e? if %flush then then ;
: %op1 ( -- )                         \ the top operand in L; R is 0
  %solid
  %vn @ if %pop dup c@ %lk ! 2 + @ %lv ! else %t %lk ! 0 %lv ! then
  %k %rk !  0 %rv ! ;
: %op2 ( -- )                         \ the two top operands in L and R
  %solid
  %vn @ 0= if %n %lk !  %t %rk !  0 %lv !  0 %rv ! exit then
  %pop dup c@ swap 2 + @                             ( rk rv )
  %vn @ if %top %e? if %flush then then              \ L an expression: real
  %rv ! %rk !
  %vn @ if %pop dup c@ %lk ! 2 + @ %lv ! else %t %lk ! 0 %lv ! then ;
: %swapLR ( -- )   %lk @ %rk @ %lk ! %rk !  %lv @ %rv @ %lv ! %rv ! ;
: %u>= ( a b -- f )   u< 0= ;
: %>= ( a b -- f )   < 0= ;
create %folds  ' + ,  ' - ,  ' and ,  ' or ,  ' xor ,  0 ,  0 ,
               ' = ,  ' <> ,  ' u< ,  ' < ,  ' %u>= ,  ' %>= ,
: %made ( op -- )                     \ L op R: now, when both are numbers
  %lk @ %k = %rk @ %k = and if
    %lv @ %rv @ rot 1- cells %folds + @ execute %konst exit then
  %expr ;
: %bin ( op -- )   %op2 %made ;
: %rbin ( op -- )   %op2 %swapLR %made ;

\ ---- The words it knows ---------------------------------------------------
: %g+   1 %bin ;      : %g-   2 %bin ;      : %gand 3 %bin ;
: %gor  4 %bin ;      : %gxor 5 %bin ;
: %g=   8 %bin ;      : %g<>  9 %bin ;      : %gu< 10 %bin ;
: %g<  11 %bin ;      : %g>  11 %rbin ;     : %gu> 10 %rbin ;
: %g1+   1 %konst 1 %bin ;       : %g1-   1 %konst 2 %bin ;
: %gcell+   2 %konst 1 %bin ;    : %ginvert   -1 %konst 5 %bin ;
: %g0<>   0 %konst 9 %bin ;      : %g0<   0 %konst 11 %bin ;
create %inv 9 c, 8 c, 12 c, 13 c, 10 c, 11 c,
: %g0= ( -- )                         \ after a comparison: the opposite one
  %vn @ if %top %e? if %top 1+ c@ 7 > if
    %top 1+ dup c@ 8 - %inv + c@ swap c! exit then then then
  0 %konst 8 %bin ;
: %gnegate ( -- )
  %op1  %lk @ %k = if %lv @ negate %konst exit then  %swapLR 2 %expr ;
: %g2* ( -- )   %op1  %lk @ %k = if %lv @ 2* %konst else 6 %expr then ;
: %g2/ ( -- )   %op1  %lk @ %k = if %lv @ 2/ %konst else 7 %expr then ;
: %gtrue   -1 %konst ;     : %gfalse   0 %konst ;
: %g[char]   parse-name drop c@ %konst ;
: %glit ( n -- )   %konst ;            \ [ ... ] literal

: %move ( kind val which -- )         \ a byte of a simple item to D
  >r  over %bk? r@ and if 2drop %D r> %stz exit then
  over %k = if dup r@ %kbyte 0= if 2drop %D r> %stz exit then then
  r@ %lda  %D r> %sta ;
$23 constant %w                       \ Tali's tmp1: a pointer for a moment
: %addr ( -- n )                      \ the address in %val into W; n: how many
  %m %dk !  %w %dv !                  \ cells of the real stack it was made of
  %val %e? if %val %>E %compute %reals exit then
  %val c@ %val 2 + @  2dup 0 %move  1 %move  0 ;
: %addr? ( -- f )                     \ is the top an address to work out?
  %vn @ if %top %e? if %top 1+ c@ 7 < else %top c@ %k <> then else false then ;
: %fetch ( wide? -- )
  >r  %pop %val 8 move  %flush  %addr              ( n )
  dup 0= if $CA c, $CA c, then  2 = if 1 %pops then
  $B2 c, %w c,  $95 c, 0 c,                        \ lda (w)  sta 0,x
  r> if $A0 c, 1 c,  $B1 c, %w c,  $95 c, 1 c,     \ ldy #1  lda (w),y  sta 1,x
    0 %yv !
  else $74 c, 1 c, then ;
: %slot ( addr -- n true | false )    \ which index byte it is: 8 at most
  %nix @ 0 ?do dup %ix i cells + @ = if drop i true unloop exit then loop
  %nix @ 8 = if drop false exit then
  %ix %nix @ cells + !  %nix @ true  1 %nix +! ;
: %index ( byte? -- f )               \ number + byte on top: the cell or
  %vn @ 0= if drop false exit then    \ the byte there, with Y
  %top %e? 0= if drop false exit then
  %top %>E  %op @ 1 <> if drop false exit then
  %lk @ %k = if %swapLR then
  %lk @ %b =  %rk @ %k = and 0= if drop false exit then
  %lv @ %slot 0= if drop false exit then             ( byte? n )
  2* 128 +  swap 1 and +  %top c!  %rv @ %top 2 + !  true ;
: %ptr ( byte? -- f )                 \ a pointer in the zero page on top,
  %vn @ 0= if drop false exit then    \ or that + a small number: the cell
  %top c@ %m = if                     \ or the byte it points to
    %top 2 + @ 256 u< if 1 and 6 + %top c!  true exit then
    drop false exit then
  %top %e? 0= if drop false exit then
  %top %>E  %op @ 1 <> if drop false exit then
  %lk @ %k = if %swapLR then
  %lk @ %m =  %rk @ %k = and  %lv @ 256 u< and  %rv @ 255 u< and
  0= if drop false exit then
  1 and 6 +  %top c!  %rv @ 8 lshift %lv @ +  %top 2 + !  true ;
: %at ( byte? -- f )   dup %index if drop true exit then  %ptr ;
: %g@ ( -- )
  %vn @ if %top c@ %k = if %m %top c! exit then then
  false %at if exit then
  %addr? if true %fetch else %flush ['] @ %c, then ;
: %gc@ ( -- )
  %vn @ if %top c@ %k = if %b %top c! exit then then
  true %at if exit then
  %addr? if false %fetch else %flush ['] c@ %c, then ;
: %take ( -- f )                      \ the value to store: in %val, and what is
  %vn @ 0= if true exit then          \ under it real (it may read what is
  %pop %val 8 move  %flush  false ;   \ written now); f: it is the real top
: %store ( kind val wide? -- )        \ to the cell or the byte there
  >r 2>r  %take  2r> %dv ! %dk !
  if
    %t 0 0 %lda  %D 0 %sta  r> if %t 0 1 %lda  %D 1 %sta then  1 %pops exit then
  %val %e? if
    %val %>E  r> if %compute else %compute8 then  %reals %pops exit then
  %val c@ %val 2 + @  2dup 0 %move  r> if 1 %move else 2drop then ;
: %dest? ( -- kind val true | false )   \ the address on top: a number,
  %vn @ 0= if false exit then           \ or a number + a byte
  %top c@ %k = if %pop 2 + @ %m swap true exit then
  false %at if %pop dup c@ swap 2 + @ true exit then  false ;
: %poke ( wide? -- )                  \ store through an address worked out
  >r  %pop %val 8 move
  %vn @ if %top %e? if %flush then then            \ the value: simple, or real
  %vn @ if %pop dup c@ swap 2 + @ else %t 0 then   ( kind val )
  %flush  2>r  %addr  2r> rot                      ( kind val n )
  dup 2* %bias !  >r                               \ the value lies under them
  2dup 0 %lda  $92 c, %w c,                        \ sta (w)
  2r@ drop if 2dup 1 %lda  $A0 c, 1 c,  $91 c, %w c, then   \ ldy #1  sta (w),y
  drop  0 %bias !  0 %yv !
  %r? if 1 else 0 then  r> + %pops  r> drop ;
: %g! ( -- )
  %dest? if true %store exit then
  %addr? if true %poke else %flush ['] ! %c, then ;
: %gc! ( -- )
  %vn @ 1 > if %2nd %e? if %2nd 1+ c@ 6 > if %flush then then then
  %dest? if false %store exit then
  %addr? if false %poke else %flush ['] c! %c, then ;
: %g+! ( -- )
  %dest? 0= if %flush ['] +! %c, exit then           ( kind val )
  %solid
  %vn @ if %pop dup c@ swap 2 + @  %flush  %rv ! %rk !
  else %t %rk !  0 %rv ! then
  2dup %lv ! %lk !  %dv ! %dk !  1 %op !  %compute  %reals %pops ;

: %gdup ( -- )
  %vn @ if %top %e? 0= if %top c@ %top 2 + @ %simple exit then then
  %flush ['] dup %c, ;
: %gdrop ( -- )
  %vn @ if %top %e? if %top %>E %reals %pops then  -1 %vn +! exit then
  1 %pops ;
: %gswap ( -- )
  %vn @ 1 > if %top %e? %2nd %e? or 0= if
    %top %val 8 move  %2nd %top 8 move  %val %2nd 8 move exit then then
  %flush ['] swap %c, ;
: %gover ( -- )
  %vn @ 1 > if %2nd %e? 0= if %2nd c@ %2nd 2 + @ %simple exit then then
  %flush ['] over %c, ;

\ ---- Conditions and branches ----------------------------------------------
: %cond ( -- bcc )                    \ the comparison in L op R: flags only
  %reals dup %pops  -2 * %bias !  %cmp  0 %bias ! ;
: %bits ( -- bcc )                    \ and or xor: is the result not zero?
  %reals dup %pops  -2 * %bias !
  %L 0 %lda  %R 0 %base %alu
  %L %byte? %R %byte?  %op @ 3 = if or else and then 0= if
    $D0 c, here 0 c,  %L 1 %lda  %R 1 %base %alu  %fwd then
  0 %bias !  $D0 ;
: %test ( -- bcc )                    \ the flag on top; taken when it is true
  %vn @ if %top %e? if
    %top 1+ c@ dup 7 > swap 3 6 within or if
      %pop %val 8 move  %flush  %val %>E
      %op @ 7 > if %cond else %bits then exit then then then
  %solid
  %vn @ if %pop %val 8 move  %flush  %val c@ %lk !  %val 2 + @ %lv !
  else %t %lk !  0 %lv ! then
  %k %rk !  0 %rv !  9 %op !  %cond ;
: %jmp, ( -- orig )   $4C c, here 0 ,  true %abs? ! ;
: %back ( dest bcc|0 -- )             \ back to dest: on bcc, or always
  over here 2 + - -129 > if
    ?dup 0= if $80 then c,  here 1+ - c, exit then
  ?dup if $20 xor c, 3 c, then  $4C c, ,  true %abs? ! ;
: %gif ( -- orig )   %test c, 3 c, %jmp, ;
: %gthen ( orig -- )   %flush  here swap !  0 %yv ! ;
: %gelse ( orig -- orig' )   %flush  %jmp, swap  here swap !  0 %yv ! ;
: %gbegin ( -- dest )   %flush  0 %yv !  here ;
: %guntil ( dest -- )   %test $20 xor %back ;
: %gagain ( dest -- )   %flush 0 %back ;
: %gwhile ( dest -- orig dest )   %gif swap ;
: %grepeat ( orig dest -- )   %flush 0 %back  here swap !  0 %yv ! ;
\ ---- for ... next ---------------------------------------------------------
\ n for ... next  runs n times (n a number 0-256, or worked out: 0-255),
\ and  i  in it is 0, 1, ... n-1: a byte, so  i table + c@  is  LDY  LDA ,Y.
\ The counter and the limit are two bytes in the code, after a BRA; NEXT
\ is  INC LDA CMP BNE  (15 cycles).  0 times: the loop is jumped over.
: for ( -- )   true abort" for ... next: in opt: words only" ; immediate
: next ( -- )   true abort" for ... next: in opt: words only" ; immediate
create %fs 4 4 * cells allot   variable %fn
: %f ( i -- a )   4 * cells %fs + ;   \ the counter, the loop's start,
                                      \ the limit (-1: in the code), the jump
: %gfor ( -- )                        \ over it for 0 times (or 0)
  %fn @ 4 = abort" for: 4 loops in each other at most"
  %fn @ %f  1 %fn +!                                 ( fr )
  $80 c, 2 c,  here over !  0 c, 0 c,  true %abs? !
  %vn @ if %top c@ %k = else false then if
    %pop 2 + @  dup 256 u> abort" for: 0 to 256 times"
    dup 0= if %flush %jmp, else 0 then  2 pick 3 cells + !
    255 and over 2 cells + !
  else
    %vn @ if %top %e? 0=  %top c@ %r? 0= and else false then if
      %pop %val 8 move  %flush  %val c@ %val 2 + @ 0 %lda
    else %flush  $E8 c, $E8 c,  $B5 c, $FE c, then   \ inx inx  lda -2,x
    dup @ 1+ $8D c, ,                                \ sta limit
    $D0 c, 3 c,  %jmp, over 3 cells + !              \ 0: jump over the loop
    -1 over 2 cells + !
  then
  %flush  dup @ $9C c, ,                             \ stz counter
  0 %yv !  here swap cell+ ! ;
: %gnext ( -- )
  %fn @ 0= abort" next without for"
  %flush  -1 %fn +!  %fn @ %f                         ( fr )
  dup @ $EE c, dup ,  $AD c, ,                        \ inc counter  lda counter
  dup 2 cells + @ dup 0< if drop dup @ 1+ $CD c, , else $C9 c, c, then
  dup cell+ @ $D0 %back
  3 cells + @ ?dup if here swap ! then  0 %yv ! ;
: %gi ( -- )                          \ in a for: its counter, 0 up
  %fn @ if %b %fn @ 1- %f @ %simple exit then  %flush ['] i %c, ;

: %g; ( -- )                          \ with a JMP in it the word must not be
  %fn @ abort" for without next"
  %flush  0 %hk !                     \ moved or copied: Tali's "allow native"
  %abs? @ if state 2 + dup c@ $EF and swap c! then   \ bit in STATUS off
  [ ' ; ] literal execute ;

create %table
  ' + , ' %g+ ,            ' - , ' %g- ,            ' @ , ' %g@ ,
  ' ! , ' %g! ,            ' c@ , ' %gc@ ,          ' c! , ' %gc! ,
  ' dup , ' %gdup ,        ' drop , ' %gdrop ,      ' swap , ' %gswap ,
  ' over , ' %gover ,      ' if , ' %gif ,          ' then , ' %gthen ,
  ' else , ' %gelse ,      ' = , ' %g= ,            ' < , ' %g< ,
  ' 1+ , ' %g1+ ,          ' 1- , ' %g1- ,          ' and , ' %gand ,
  ' +! , ' %g+! ,          ' 0= , ' %g0= ,          ' ; , ' %g; ,
  ' begin , ' %gbegin ,    ' until , ' %guntil ,    ' while , ' %gwhile ,
  ' repeat , ' %grepeat ,  ' again , ' %gagain ,    ' or , ' %gor ,
  ' xor , ' %gxor ,        ' <> , ' %g<> ,          ' > , ' %g> ,
  ' u< , ' %gu< ,          ' u> , ' %gu> ,          ' 0<> , ' %g0<> ,
  ' 0< , ' %g0< ,          ' 2* , ' %g2* ,          ' 2/ , ' %g2/ ,
  ' cells , ' %g2* ,       ' cell+ , ' %gcell+ ,    ' char+ , ' %g1+ ,
  ' invert , ' %ginvert ,  ' negate , ' %gnegate ,  ' true , ' %gtrue ,
  ' false , ' %gfalse ,    ' [char] , ' %g[char] ,  ' literal , ' %glit ,
  ' for , ' %gfor ,        ' next , ' %gnext ,      ' i , ' %gi ,
  0 ,

\ ---- Constants and variables: found by the code they are made of ----------
: %s1 1000 ;   : %s2 7 ;   create %s3
' %s1 1+ @ constant %litw             \ jsr to these, then the number, then rts
' %s2 1+ @ constant %litb
' %s3 1+ @ constant %dovar
: %lit? ( xt -- n after true | false )  \ a number first: it, and what follows
  dup c@ $A9 = if dup 2 + @ $CACA = if dup 1+ c@ swap 8 + true exit then then
  dup c@ $A0 = if dup 2 + c@ $A9 = if
    dup 3 + c@ over 1+ c@ 8 lshift or  swap 10 + true exit then then
  dup c@ $20 = if
    dup 1+ @ %litb = if dup 3 + c@ swap 4 + true exit then
    dup 1+ @ %litw = if dup 3 + @ swap 5 + true exit then
  then drop false ;
: %plus? ( addr -- f )                \ a call of + and the end?
  dup c@ $20 =  over 1+ @ ['] + - 4 u< and  swap 3 + c@ $60 = and ;

\ ---- The hook -------------------------------------------------------------
: %word ( nt -- )
  dup name>int                                       ( nt xt )
  %table begin dup @ while
    2dup @ = if 2 + @ nip nip execute exit then  4 +
  repeat drop
  over c@ 16 and if nip %flush 0 %yv ! execute exit then   \ immediate: it does it
  dup c@ $20 = if dup 1+ @ %dovar = if nip 3 + %konst exit then then
  swap c@ 64 and 0= if                               \ ( xt ) not a VALUE
    dup %lit? if                                     ( xt n after )
      dup c@ $60 = if drop nip %konst exit then      \ a constant
      %plus? if nip %konst %g+ exit then  drop       \ number + : a field
    then then
  %flush %c, ;
: %hook ( x what -- )
  ?dup 0= if %konst exit then
  1 = if %word exit then
  %flush  [ ' 2literal ] literal execute ;
: opt: ( "name" -- )
  0 %vn !  0 %bias !  false %abs? !  0 %nix !  0 %yv !  0 %fn !
  ['] %hook %hk !  : ;

tools-end opt-words
%nc @ nc-limit !
