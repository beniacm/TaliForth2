\ sa-core.fs - what the two parts of save-app have in common (save-app.fs
\ follows the program, sa-write.fs writes the file): the kernel's places,
\ the memory for the work and the state that the first part hands to the
\ second.  Each part loads this file first; it is no tool by itself.
decimal
\ ---- The kernel's own places: found in code compiled for this ----------
: %s1 1000 ;   : %s2 7 ;   : %s3 100000. ;   : %s4 s" a" ;   : %s5 if then ;
: %s6 do loop ;   : %s7 ?do 1 +loop ;   : %s8 case 1 of endof endcase ;
: %s9 abort" a" ;   : %s11 create does> ;   create %s10
' %s3 1+ @ 8 - constant %plit             \ push_inline_literal (2literal - 8)
' cold constant %cold
: %chk ( f -- )   if ." save-app does not know this Tali" cr abort then ;
: %c? ( addr c -- )   swap c@ <> %chk ;
: %sx ( c -- n )   dup 127 > if 256 - then ;      \ a branch offset
%cold $D8 %c?   %cold 16 + $B9 %c?   %cold 25 + $A0 %c?
%cold 5 + c@ constant %dsp0               \ the empty data stack: X
%cold 9 + c@ constant %out                \ the vector of EMIT, in the zero page
%cold 15 + c@ 1+ constant %zpn            \ zero page cells set by COLD
%cold 17 + @ constant %zpt                \ and their values
%cold 26 + c@ 1+ constant %upn            \ bytes of the user page
%zpt %out + @ constant %putc              \ the kernel's EMIT routine
' drop 1+ @ constant %uf1                 \ the stack checks
%uf1 3 + c@ %sx %uf1 4 + + constant %uferr
%uferr $A9 %c?   %uferr 2 + $48 %c?
%uferr 2 + constant %error                \ prints an error, aborts
' abort constant %abort   ' quit constant %quit   \ (abort may keep a
%quit 2 - $A2 %c?                         \ backtrace first: LDX #dsp0 QUIT)
' %s9 7 + @ constant %aq                  \ abort" at run time
%aq $B5 %c?
' %s6 1+ @ 1+ c@ constant %lctl           \ LOOPCTRL (do_runtime: LDY loopctrl)
' ticks 1+ @ constant %api                \ neo_call: a descriptor follows
%putc $48 %c?   %putc 1+ $AD %c?
%putc 2 + @ constant %ansi                \ neo_putc's state
%ansi $102 - constant %k1                 \ the end of the kernel image
mem-end $400 + constant %k0               \ its start
%k0 $9C %c?
$400 constant %u0                         \ where the dictionary starts

\ Calls with data behind them: the routine, then what follows
\ 0 a cell (a number)  1 a byte  2 two cells  3 three cells  4 a byte and a
\ cell  5 a text  6 a branch target  7 an API descriptor  8 the compiler
create %rts
%plit ,  0 c,   %plit 20 + , 1 c,   %plit 8 + , 2 c,   %plit 12 + , 3 c,
%plit 16 + , 4 c,   %plit 4 + , 5 c,   ' %s5 1+ @ , 6 c,   ' %s6 4 + @ , 6 c,
' %s7 1+ @ , 6 c,   ' %s7 13 + @ , 6 c,   ' %s8 5 + @ , 6 c,   %api , 7 c,
%plit 12 - , 8 c,   %plit 6 - , 8 c,   ' %s11 4 + @ , 8 c,
' %s1 1+ @ , 0 c,   ' %s2 1+ @ , 1 c,   0 ,   \ the kernel's fast literals
' %s10 1+ @ constant %pfa                 \ CREATE's run time: data follows
%plit 4 + ' %s4 1+ @ <> %chk
: %rt ( addr -- kind | -1 )
  %rts begin dup @ while  2dup @ = if nip 2 + c@ exit then  3 + repeat
  2drop -1 ;

\ ---- The state: at HERE+320, where neither part is ------------------------
\ The first part leaves here what the second needs, and the second takes
\ it out (it is erased when save-app ends, however it ends).  The tables
\ follow it.  %stamp: the size of this file when the part was compiled:
\ the two parts must have been made from the same one.
s" sa-core.fs" file-stat 2drop drop constant %stamp
320 constant %svn                        \ its size
: %sv ( -- a )   here 320 + ;
: %magic ( -- a )   %sv ;          : %vstamp ( -- a )   %sv 2 + ;
: %vhere ( -- a )   %sv 4 + ;      : %cr ( -- a )   %sv 6 + ;
: %h ( -- a )   %sv 8 + ;          : %cn ( -- a )   %sv 10 + ;
: %on ( -- a )   %sv 12 + ;        : %sxt ( -- a )   %sv 14 + ;
: %hdmi ( -- a )   %sv 16 + ;      : %art ( -- a )   %sv 18 + ;
: %ending ( -- a )   %sv 20 + ;    : %low ( -- a )   %sv 22 + ;
: %low2 ( -- a )   %sv 24 + ;      : %late ( -- a )   %sv 26 + ;
: %gb ( -- a )   %sv 28 + ;        : %pt ( -- a )   %sv 30 + ;
: %dr ( -- a )   %sv 32 + ;        : %wk ( -- a )   %sv 34 + ;
: %zpc ( -- a )   %sv 36 + ;       \ the zero page and the user page as
                                   \ they were in the first part
: %cmd ( -- a )   %sv 38 + ;       \ 8 bytes: "sa-write", evaluated
: %fname ( -- a )   %sv 46 + ;     \ 16 bytes: the app's name, counted
: %ovs ( -- a )   %sv 62 + ;       \ 16 bytes: cells the app gets changed
: %cuts ( -- a )   %sv 78 + ;      \ 40 x 6 bytes: what is cut (save-app.fs)
$5A17 constant %magic#             \ in %magic: the state is there
\ ---- Memory for the work: above HERE, below the overlay -----------------
\ save-app keeps its tables above HERE (after the state), and the first
\ part also in the 1 KB of the console's line history (mem-end on), which
\ it empties before the second part comes.  The three that grow while the
\ program is followed lie one after the other, each made 16 entries
\ longer when it is full (what lies after it moves up), so that all of the
\ free memory is for whichever needs it.  %low, %low2: the least memory
\ that was left over in each part.
: %umax ( u1 u2 -- u )   2dup u< if swap then drop ;
: %umin ( u1 u2 -- u )   2dup u> if swap then drop ;
: %top ( -- a )   tool0 @ ?dup if else mem-end then 64 - ;
: %hist0 ( -- )   mem-end 1024 erase ;   \ the history is empty again
: %end ( -- )                 \ and the state and the tables go: the free
  %hist0  %top %sv u> if  %sv %top over - erase  then ;    \ memory is 0
: %fail ( -- )   %end  -tools abort ;   \ (its code stays there until then)
: %phase ( -- )   %late @ if ." writes the file" else ." follows the program" then ;
: %nomem ( n room -- )
  ." Not enough memory for save-app: while it " %phase ." , "
  u. ." bytes were left, it needed " u. ." (" 
  %top %sv - %svn - u. ." in all for its tables)" cr
  s" -wifi" find-name if ."   -wifi  first gives 5 KB back" cr
  else ."   Load less before the program, or leave words out with -name" cr then
  %fail ;
: %need ( n -- )                         \ n bytes more are taken
  %top %h @ -  2dup u> if %nomem then  swap -
  %late @ if %low2 else %low then  2dup @ u< if ! else 2drop then ;
: %alloc ( n -- a )   dup %need  %h @ tuck + %h ! ;

\ Sorted lists of ranges [start,end): a count, room, then 4 bytes each
: %ent ( list i -- a )   2* 2* + 4 + ;
: %rl ( n -- list )   dup 4 * 4 + %alloc  tuck 2 + !  0 over ! ;
: %more ( list -- )                      \ %cr or %dr: 16 entries more
  64 %need
  dup dup 2 + @ 2* 2* 4 + +              ( list src )
  dup 64 + over %h @ swap - move  64 %h +!
  16 over 2 + +!
  %late @ if drop 64 %gb +!  64 %pt +!  64 %zpc +! exit then
  %cr @ = if 64 %dr +! then  64 %wk +! ;
variable %k
: %pos ( a list -- i )                   \ the first range starting above a
  swap %k !  0 over @                    ( list lo hi )
  begin 2dup < while
    2dup + 2/  3 pick over %ent @ %k @ u> if nip else rot drop 1+ swap then
  repeat drop nip ;
: %in? ( a list -- f )
  2dup %pos ?dup 0= if 2drop false exit then  1- %ent 2 + @ u< ;
variable %rs  variable %re  variable %ri  variable %rq
: %del ( -- )
  %rq @ %ri @ 1+ %ent  %rq @ %ri @ %ent  %rq @ @ %ri @ - 1- 4 * move
  -1 %rq @ +! ;
: %add ( s e list -- )                   \ merged with the ranges it touches
  %rq !  %re !  %rs !  %rs @ %rq @ %pos %ri !
  %ri @ if  %rq @ %ri @ 1- %ent 2 + @ %rs @ u< 0= if
    -1 %ri +!  %rq @ %ri @ %ent dup @ %rs !  2 + @ %re @ %umax %re !  %del
  then then
  begin  %ri @ %rq @ @ < if %rq @ %ri @ %ent @ %re @ u> 0= else false then
  while  %rq @ %ri @ %ent 2 + @ %re @ %umax %re !  %del  repeat
  %rq @ dup @ swap 2 + @ < 0= if %rq @ %more then
  %rq @ %ri @ %ent dup 4 +  %rq @ @ %ri @ - 4 * move
  %rs @ %rq @ %ri @ %ent !  %re @ %rq @ %ri @ %ent 2 + !  1 %rq @ +! ;

: %ce ( i -- a )   6 * %cuts + ;
3 4 api: %open ( c-addr u mode ch -- ior )   0 b, 3 b, 1 s, ;in ior, ;api
3 5 api: %close ( ch -- ior )   0 b, ;in ior, ;api
3 8 api: %read ( addr u ch -- u' ior )   0 b, 3 w, 1 w, ;in 3 w, ior, ;api
