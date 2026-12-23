\ save-app.fs - makes a standalone app: one .neo file that the Neo6502
\ starts by itself, with only the machine code and the data that the
\ program uses.  No names, no word lists, no text interpreter, no
\ compiler, no console, no Ctrl+C: what the program reaches from its
\ start word, the parts of the Tali kernel among it, and a small start.
\     save-app ball play        \ writes ball.neo, which starts  play
\ An overlay (see neo-min.fs): it is in memory only while it works.
\ After the start word more words may follow on the line:
\     +name      keep this word too (a word that the program reaches in
\                a way that cannot be seen, see below)
\     -name      leave this word out: in the app it does nothing
\     no-art     do not take the graphics RAM along
\     hdmi       the app sends its sound to the monitor (HDMI), not to
\                the buzzer (the firmware starts with HDMI sound off)
\     reboot     (the default) when the start word ends, or at an error,
\                abort or quit, the Neo is reset: it starts what
\                autoexec.neo is (the Forth system again, if the app was
\                started with  app ; the app itself, if it is autoexec.neo)
\     restart    the program starts again instead
\     (to end in NeoBASIC instead:  app-basic name  afterwards,
\     app-basic.fs)
\     ?          list the words that are kept
\ How it works.  Tali compiles to 65C02 code, so a program is code that
\ calls code.  The builder follows it from the start word: every JSR,
\ JMP and branch, the data behind the kernel's calls that take some (a
\ number, a text, a branch target, an API descriptor), and the memory
\ that instructions name.  A number that is the address of a word keeps
\ that word (an xt in a table, ['] word, a deferred word's new value),
\ and so does a cell in the program's data that holds one (the data is
\ read as cells from its start: an xt after an odd number of bytes, as
\ in  create t 1 c, ' w ,  is not seen, keep it with +w ).  Words that
\ belong to the text interpreter are not followed:
\     ?break , the stack checks       do nothing in the app
\     abort  quit  abort" , errors    end the app (reboot or restart)
\ and if the program needs EVALUATE, FIND-NAME, : and the like, it is
\ said, with the word that needs it, and no file is written.  The
\ console and the remote console of the development set stand in for
\ some kernel words (page, at-xy, inkey, joy ...): the app gets the
\ kernel's own.  When the start word ends, the app ends the same way.
\ The file: the kept memory as load blocks at their own addresses (gaps
\ of up to 4 bytes joined: a header is longer), the user page, the
\ pages of the graphics RAM that are not 0 (pictures, tiles), and the
\ start, which goes above HERE.  The art waits there too and the start
\ copies it to the graphics RAM; when it does not fit there, the file
\ loads the graphics RAM itself from its start.  The start sets the
\ stacks, the zero page as it is now (EMIT KEY KEY? the kernel's,
\ decimal), the frame interrupt off, the rest of the graphics RAM to 0,
\ and calls the start word.  pad-extra, tool0 and stay are 0 in the app.
\ Not carried: the palette, the video RAM, the sound settings (but see
\ hdmi above) and other firmware state - a game sets them itself when
\ it starts (game.fs, layers.fs and sound.fs do).
\ Limits: code that is only in a CREATEd body (an interrupt handler
\ made with the assembler) is kept as data: name the words it calls
\ with +name.  A kernel word that is only called through an address in
\ a variable needs +name too.  A jump table (JMP (table,X)) is kept as
\ data, and only the program's words in it are followed (it is said).
\ The app starts with the variables as they are now: run the program
\ first only if it needs some of them set by a run.  Graphics RAM that the
\ program fills when it starts need not be in the file: if it has not run,
\ that memory is left out and the app makes it again (the shooter's two
\ star maps, 8 KB).
\ Memory: the overlay is 15.5 KB, and its tables need 3 KB or more above
\ HERE (for a big game more) and the 1 KB of the console's line history,
\ which is empty afterwards.  With WiFi and the shooter loaded that is
\ not there:  -wifi  first gives 8.9 KB back.
decimal
variable %anc   nc-limit @ %anc !   0 nc-limit !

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

\ ---- Instructions -------------------------------------------------------
create %lens  0 c, 2 c, 2 c, 1 c,  2 c, 2 c, 2 c, 2 c,
              1 c, 0 c, 1 c, 1 c,  3 c, 3 c, 3 c, 3 c,
: %len ( opcode -- n )
  dup 15 and %lens + c@ ?dup if nip exit then
  dup 15 and if 16 and if 3 else 2 then exit then
  dup $20 = if drop 3 exit then
  dup $9F and if drop 2 exit then
  $40 and if 1 else 2 then ;

\ ---- Memory for the work: above HERE, below the overlay -----------------
\ save-app keeps its tables above HERE, and in the 1 KB of the console's
\ line history (mem-end on), which it empties when it is done.
variable %h   variable %hh               \ the next free byte, in the history
: %top ( -- a )   tool0 @ ?dup if else mem-end then 64 - ;
: %end ( -- )   mem-end 1024 erase ;     \ the history is empty again
: %fail ( -- )   %end  abort ;
: %alloc ( n -- a )
  %h @ tuck +  dup %top u> if ." Not enough memory for save-app" cr %fail then
  %h ! ;
: %halloc ( n -- a )                     \ in the history if it fits
  %hh @ over + mem-end 1024 + u> if %alloc exit then  %hh @ tuck + %hh ! ;

\ Sorted lists of ranges [start,end): a count, room, then 4 bytes each
: %ent ( list i -- a )   2* 2* + 4 + ;
: %rl ( n -- list )   dup 4 * 4 + %alloc  tuck 2 + !  0 over ! ;
variable %k
: %pos ( a list -- i )                   \ the first range starting above a
  swap %k !  0 over @                    ( list lo hi )
  begin 2dup < while
    2dup + 2/  3 pick over %ent @ %k @ u> if nip else rot drop 1+ swap then
  repeat drop nip ;
: %in? ( a list -- f )
  2dup %pos ?dup 0= if 2drop false exit then  1- %ent 2 + @ u< ;
: %umax ( u1 u2 -- u )   2dup u< if swap then drop ;
: %umin ( u1 u2 -- u )   2dup u> if swap then drop ;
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
  %rq @ dup @ swap 2 + @ < 0= if
    ." Too many pieces for the free memory: -wifi first (8.9 KB)" cr %fail then
  %rq @ %ri @ %ent dup 4 +  %rq @ @ %ri @ - 4 * move
  %rs @ %rq @ %ri @ %ent !  %re @ %rq @ %ri @ %ent 2 + !  1 %rq @ +! ;

\ Shell sort of n cells by a key: the xt in %kf makes it ( x -- key )
variable %sa  variable %sg  variable %kf
: %sk ( i -- u )   2* %sa @ + @ %kf @ execute ;
: %swap ( i j -- )                      \ cells i and j change places
  2* %sa @ +  swap 2* %sa @ +  2dup @ swap @ rot ! swap ! ;
: %sort ( addr n xt -- )
  %kf !  swap %sa !  1 begin 3 * 1+ 2dup < until
  begin 3 / dup %sg !  dup while
    over %sg @ 2dup u> if
      ?do
        i begin dup %sg @ < 0= if dup %sg @ - %sk over %sk u> else false then
        while dup %sg @ - over %swap  %sg @ - repeat drop
      loop
    else 2drop then
  repeat 2drop ;
: %below ( a table n xt -- i | -1 )      \ the last entry whose key <= a
  %kf !  >r %sa ! %k !  0 r>              ( lo hi )
  begin 2dup < while
    2dup + 2/ dup %sk %k @ u> if nip else rot drop 1+ swap then
  repeat drop 1- ;

\ ---- The words: the program's in address order, the kernel's xts -------
variable %ut  variable %un               \ program words: nt, by where they start
variable %kt  variable %kn               \ kernel words: xt
: %wls ( -- n )   useraddr @ 9 + c@ ;
: %wl ( i -- nt )   2* useraddr @ 10 + + @ ;
: %start ( nt -- a )   dup name>int %umin ;
: %id ( x -- x ) ;
: %count ( -- )
  0 %un !  0 %kn !
  %wls 0 ?do  i %wl begin ?dup while
    dup %u0 here within if 1 %un +! then
    dup %k0 %k1 within if 1 %kn +! then  before
  repeat loop ;
: %fill ( -- )
  %kn @ 2* %halloc %kt !  %un @ 2* %halloc %ut !  0 %un !  0 %kn !
  %wls 0 ?do  i %wl begin ?dup while
    dup %u0 here within if dup %un @ 2* %ut @ + !  1 %un +! then
    dup %k0 %k1 within if dup name>int %kn @ 2* %kt @ + !  1 %kn +! then
    before
  repeat loop
  %ut @ %un @ ['] %start %sort  %kt @ %kn @ ['] %id %sort ;
: %at ( i table -- a )   @ swap 2* + ;
: %uw ( a -- i | -1 )   %ut @ %un @ ['] %start %below ;
: %kw ( a -- i | -1 )   %kt @ %kn @ ['] %id %below ;
: %unt ( i -- nt )   %ut %at @ ;
: %ukey ( i -- a )   %unt %start ;
: %unext ( i -- a )   1+ dup %un @ < if %ukey else drop here then ;
: %uxt ( i -- xt )   %unt name>int ;
: %hc? ( i -- f )   %unt c@ $80 and 0<> ;
: %uend ( i -- a )                       \ where its code ends
  dup %hc? if %uxt 3 + exit then  dup %uxt swap %unt wordsize + 1+ ;
: %kxt? ( a -- f )   dup %kw dup 0< if 2drop false exit then  %kt %at @ = ;
: %knext ( a -- a' )                     \ the next kernel word after a
  %kw 1+ dup %kn @ < if %kt %at @ else drop %k1 then ;
: %uxt? ( a -- f )   dup %uw dup 0< if 2drop false exit then  %uxt = ;
: %kname ( xt -- )                       \ a kernel word's name
  %wls 0 ?do  i %wl begin ?dup while
    2dup name>int = if nip name>string type unloop exit then  before
  repeat loop  drop ." ?" ;
: %hex ( a -- )   base @ swap hex 0 <# # # # # [char] $ hold #> type base ! ;
: %name ( a -- )                         \ the word that a is in
  dup %u0 here within if %uw dup 0< if drop ." ?" exit then
    %unt name>string type exit then
  dup %k0 %k1 within if %kw dup 0< if drop ." ?" exit then
    %kt %at @ %kname exit then
  %hex ;

\ ---- What is cut, and what the app has in its place -----------------------
\ 6 bytes each: the address, where to go (kind 4), the kind, reached.
\ Kinds: 0 RTS (does nothing)  1 JMP to the end (abort)  2 abort" (the
\ end when the flag is true)  3 the end: abort, quit
\ 4 JMP to another word (the kernel's own of a word that the console
\ or the remote console stand in for)
create %cuts 240 allot   variable %cn
: %ce ( i -- a )   6 * %cuts + ;
: %cut ( to addr kind -- )
  %cn @ 40 < if  %cn @ %ce >r  r@ 4 + c!  r@ !  r@ 2 + !  0 r> 5 + c!  1 %cn +!
  else 2drop drop then ;
: %cut? ( addr -- i | -1 )
  %cn @ 0 ?do  dup i %ce @ = if drop i unloop exit then  loop drop -1 ;

\ Words of the text interpreter and the compiler: not in an app
create %bad
' evaluate ,  ' find-name ,  ' find ,  ' search-wordlist ,  ' ' ,
' parse-name ,  ' parse ,  ' word ,  ' refill ,  ' : ,  ' ; ,  ' :noname ,
' create ,  ' does> ,  ' compile, ,  ' postpone ,  ' literal ,
' immediate ,  ' marker ,  ' cold ,  ' fload ,  ' words ,
%plit 12 - ,  %plit 6 - ,  ' %s11 4 + @ ,      \ and what they compile with
here %bad - 2/ constant %bn
: %bad? ( t -- f )
  %bn 0 ?do  dup i cells %bad + @  2dup = -rot 3 + = or
    if drop true unloop exit then  loop drop false ;

\ Cells that the app gets with another value: the remote controller's
\ word in pad-extra, the tools.  4 entries: address, value
create %ovs 16 allot   variable %on
: %ov ( x addr -- )   %on @ 4 < if %on @ 2* 2* %ovs + tuck !  2 + !  1 %on +! else 2drop then ;
: %@ ( addr -- x )                       \ a cell as the app has it
  %on @ 0 ?do  dup i 2* 2* %ovs + @ = if drop i 2* 2* %ovs + 2 + @ unloop exit then
  loop @ ;
: %ovname ( x c-addr u -- )   find-name ?dup if name>int execute %ov else drop then ;

\ ---- Following the code ----------------------------------------------------
variable %cr   variable %dr              \ code that was followed, data kept
variable %wk   variable %wn   variable %wc   \ what is still to follow
variable %from                           \ the instruction that refers to it
variable %guess                          \ true: it is only a number
variable %errs   variable %warns
variable %pc   variable %lim   variable %v1   variable %age   variable %codeok
variable %wf                             \ the cell or call that named a word
: %hint ( -- )                           \ after "Calls the tools": what named
  ."   From " %wf @ dup %hex space dup %name     \ it, if no call: data
  c@ $20 <> if ." : a cell or a number, by chance?" then cr
  %from @ %uw dup 0< if drop exit then  %unt
  ."   Not needed?  Add -" name>string type cr ;
: %push ( t -- )
  %wn @ %wc @ = if ." Too much to follow" cr %fail then
  %wn @ 2* 2* %wk @ + tuck !  %from @ swap 2 + !  1 %wn +! ;
: %why ( t -- t )   dup %name  ."  (" %from @ %name ." )" ;
: %go ( t -- )                           \ code at t is reached
  dup %cut? dup 0< 0= if  nip %ce dup 5 + 1 swap c!
    dup 4 + c@ 4 = if 2 + @ recurse else drop then exit then drop
  dup %bad? if
    %guess @ if  %abort over 1 %cut  dup %cut? %ce 5 + 1 swap c!
      1 %warns +!  ." Cut, maybe used: " %why drop cr exit then
    1 %errs +!  ." Not in an app: " %why drop cr exit then
  dup %u0 here within  over %k0 %k1 within or if
    dup %cr @ %in? if drop else %push then exit then
  dup here %k0 within if 1 %errs +!  ." Calls the tools or free memory: " %why drop cr
    %hint exit then
  drop ;
create %regs 8 allot                     \ c0 c1 r0 r1: the development set's
: %dev? ( nt -- f )                      \ console, see %regions below
  dup %regs @ %regs 2 + @ within  swap %regs 4 + @ %regs 6 + @ 1+ within or ;
: %scan ( s e -- )                       \ data: cells that hold a word's xt
  1- swap ?do                            \ (cells from the start of the data:
    i %@ dup %u0 here within if dup %uxt? if    \ bytes of pictures and
      dup %uw %unt %dev? 0= if           \ songs are no cells; the console's
      i %from !  true %guess !  %go  false %guess !  0 then then then drop
  2 +loop ;                              \ words are not the app's)
: %dstart ( i -- a )                     \ where its data starts: after
  dup %uend  swap %unt  2dup u< if name>string + %umax else drop then ;
  \ the code, or after the header that a long word has after its code
: %udata ( a -- )                        \ the program's memory is used
  dup %uw dup 0< if 2drop exit then      ( a i )
  2dup %uxt u< if 2drop exit then        \ its header
  2dup %uend u< if  %codeok @ if nip %uxt %go else 2drop then exit then
  2dup %dstart u< if 2drop exit then     \ the header after a long word
  nip dup %dstart swap %unext            ( s e )
  2dup u< 0= if 2drop exit then
  over %dr @ %in? if 2drop exit then
  2dup %dr @ %add  %scan ;
: %kend ( a -- e )                       \ the end of the kernel's data at a
  dup 36 s" 0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ" compare 0= if 36 + exit then
  %knext ;                               \ else all up to the next word
: %data ( a -- )                         \ an instruction names this memory
  dup %u0 here within if %udata exit then
  dup %k0 %k1 within if
    dup %dr @ %in? if drop exit then  dup %kend %dr @ %add exit then
  drop ;
: %lit ( x -- )                          \ a number: the address of a word?
  false %codeok !
  dup %u0 here within if                 \ (not in the kernel's code)
    %from @ %k0 %k1 within if drop exit then
    dup %uxt? if true %guess ! %go false %guess ! else %data then exit then
  dup %kxt? if true %guess ! %go false %guess ! exit then  drop ;
: %imm ( b -- )                          \ LDA LDX LDY ADC CMP .. #: two make a cell
  %age @ 4 < if  dup 8 lshift %v1 @ or %lit  %v1 @ 8 lshift over or %lit  then
  %v1 !  0 %age ! ;
: %desc ( -- )                           \ behind JSR neo_call: a descriptor
  %pc @ 2 +  begin dup c@ dup $FF <> while  $C0 and $40 = if 1+ then 1+ repeat
  drop 1+  begin dup c@ $FF <> while 1+ repeat 1+  %pc ! ;
: %jsr ( -- f )
  %pc @ 1+ @  dup %go  3 %pc +!
  dup %pfa = if drop true exit then
  %rt  dup 0< if drop false exit then
  dup 0= if drop %pc @ @ %lit  2 %pc +!  false exit then
  dup 1 = if drop 1 %pc +!  false exit then
  dup 2 = if drop %pc @ @ %lit  %pc @ 2 + @ %lit  4 %pc +!  false exit then
  dup 3 = if drop %pc @ @ %lit  %pc @ 2 + @ %lit  %pc @ 4 + @ %lit  6 %pc +!  false exit then
  dup 4 = if drop %pc @ 1+ @ %lit  3 %pc +!  false exit then
  dup 5 = if drop %pc @ @ 2 + %pc +!  false exit then
  dup 6 = if drop %pc @ @ %go  2 %pc +!  false exit then
  dup 7 = if drop %desc  false exit then
  drop true ;
: %ind ( -- )                            \ JMP (addr)
  %pc @ 1+ @
  dup %out %out 6 + within if %zpt + @ %go exit then   \ EMIT KEY KEY?: the kernel's
  dup 256 u< if drop exit then           \ an address worked out: tmp1 ...
  true %codeok !  dup %data  %@ %go ;
: %step ( -- f )                         \ one instruction; true: the end
  %pc @ %lim @ u< 0= if true exit then
  %pc @ %from !  1 %age +!  %pc @ c@
  dup $20 = if drop %jsr exit then
  dup $4C = if drop %pc @ 1+ @ %go  3 %pc +!  true exit then
  dup $6C = if drop %ind  3 %pc +!  true exit then
  dup $7C = %pc @ 1+ @ $FF00 u< and if drop ." A jump table in " %pc @ %name cr
    true %codeok !  %pc @ 1+ @ %data  3 %pc +!  true exit then
  dup $80 = if drop %pc @ 1+ c@ %sx %pc @ 2 + + %go  2 %pc +!  true exit then
  dup $7C = if drop 3 %pc +!  true exit then     \ JMP (a,X): EXECUTE
  dup $40 =  over $60 = or  over $DB = or if drop 1 %pc +!  true exit then
  dup 0= if drop 2 %pc +!  true exit then
  dup $1F and $10 = if drop %pc @ 1+ c@ %sx %pc @ 2 + + %go  2 %pc +!  false exit then
  dup $0F and $0F = if drop %pc @ 2 + c@ %sx %pc @ 3 + + %go  3 %pc +!  false exit then
  dup $1F and 9 =  over $A2 = or  over $A0 = or if drop %pc @ 1+ c@ %imm  2 %pc +!  false exit then
  %len  dup 3 = if %pc @ 1+ @  true %codeok !  %data then  %pc +!  false ;
: %run ( t -- )                          \ follow the code from t
  dup %pc !  dup %cr @ %pos  dup %cr @ @ < if %cr @ swap %ent @ else drop $FFFF then %lim !
  9 %age !  begin %step until  %pc @ %cr @ %add ;
: %hcw ( i -- )                          \ a CREATEd word: JSR, then data
  dup %uxt dup dup 3 + %cr @ %add  dup %from !
  1+ @ %go  %uxt 3 + %udata ;
: %walk ( t from -- )
  over %uxt? if dup %wf ! then  %from !  dup %cr @ %in? if drop exit then
  dup %u0 here within if dup %uw dup 0< 0= if
    2dup %uxt = over %hc? and if nip %hcw exit then then drop then
  %run ;
: %follow ( -- )
  begin %wn @ while
    -1 %wn +!  %wn @ 2* 2* %wk @ + dup @ swap 2 + @ %walk
  repeat ;

\ ---- The console and the remote console of the development set ----------
\ con80.fs (from its first -con80 to image0) and remote.fs (-remote-words
\ to -remote) have their own of these: the app gets the older ones.
: %nt? ( c-addr u -- nt | 0 )   find-name ;
: %same? ( nt1 nt2 -- f )   name>string rot name>string compare 0= ;
: %oldest ( nt -- nt' )                  \ the oldest word of this name
  dup begin before dup while 2dup %same? if nip dup then repeat drop ;
: %regions ( -- )
  %regs 8 erase
  s" -con80" %nt? ?dup if  s" image0" %nt? ?dup if
    swap %oldest %regs !  %regs 2 + ! else drop then then
  s" -remote-words" %nt? ?dup if  s" -remote" %nt? ?dup if
    %regs 6 + !  %regs 4 + ! else drop then then ;
: %older ( nt -- nt' | 0 )               \ the next older one that is no stand-in
  dup begin before dup while
    2dup %same? if dup %dev? 0= if nip exit then then repeat nip ;
: %redirect ( c-addr u -- )
  %nt? begin dup while
    dup %dev? if dup %older ?dup if name>int over name>int 4 %cut then then
    dup begin before dup while 2dup %same? until then nip
  repeat drop ;
: %stand-ins ( -- )
  %regions
  s" page" %redirect  s" cursor!" %redirect  s" at-xy" %redirect
  s" screen-size" %redirect  s" inkey" %redirect  s" joy" %redirect
  s" joy-count" %redirect  s" joy@" %redirect ;

\ ---- What the app writes in place of the cut words ----------------------
variable %pt   variable %pn   variable %pmax   \ bytes to write: address, byte
variable %sxt                            \ the start word
: %p ( c addr -- )                       \ kept in address order
  %pn @ %pmax @ = if ." Too many changes" cr %fail then
  %pt @ %pn @ 4 * +  begin dup %pt @ u> if 2dup 4 - @ u< else false then
  while dup 4 - over 4 move 4 - repeat
  tuck !  2 + c!  1 %pn +! ;
variable %pa
: %p, ( c -- )   %pa @ %p  1 %pa +! ;
: %p2, ( x -- )   dup 255 and %p,  8 rshift %p, ;
variable %ending                         \ 0 reboot, 1 restart
create %rbt  $AD c, $00 c, $FF c,  $D0 c, $FB c,     \ the API free, then
  $A9 c, 7 c,  $8D c, $01 c, $FF c,  $A9 c, 1 c,  $8D c, $00 c, $FF c,
  $80 c, $FE c,                                     \ System Reset (1 7)
: %restart ( -- )                        \ at abort, over quit (17 bytes,
  %abort %pa !                           \ 32 for reboot)
  %ending @ if $A2 %p, %dsp0 %p, else $80 %p, 13 %p, then
  $A2 %p, $FF %p,  $9A %p,  $D8 %p,  $A9 %p, $FC %p,
  $85 %p, %lctl %p,  $A2 %p, %dsp0 %p,  $20 %p, %sxt @ %p2,
  %ending @ if $80 %p, $F1 %p, exit then
  17 0 do  %rbt i + c@ %p,  loop ;
: %stub ( i -- )                         \ what a reached cut word becomes
  dup %ce @ %pa !  dup %ce 4 + c@
  dup 0= if 2drop $60 %p, exit then
  dup 1 = if 2drop $4C %p, %abort %p2, exit then
  dup 2 = if 2drop  $B5 %p, 4 %p,  $15 %p, 5 %p,  $F0 %p, 3 %p,  $4C %p, %abort %p2,
    $8A %p,  $18 %p,  $69 %p, 6 %p,  $AA %p,  $60 %p, exit then
  4 = if $4C %p, %ce 2 + @ %p2, else drop then ;
: %patches ( -- )
  32  %cn @ 0 ?do i %ce 5 + c@ if 14 + then loop  %on @ 2* +   \ at most
  dup %pmax !  4 * %alloc %pt !
  0 %pn !  %restart
  %cn @ 0 ?do i %ce 5 + c@ if i %stub then loop
  %on @ 0 ?do  i 2* 2* %ovs + dup 2 + @ swap @ %pa ! %p2,  loop
  %pn @ 0 ?do  i 2* 2* %pt @ + @ dup 1+ %cr @ %add  loop ;

\ ---- The graphics RAM ----------------------------------------------------
\ Its pages that are not all 0 go into the app.  When they fit in the
\ free memory above HERE, the file loads them there and the start copies
\ them to the graphics RAM (a smaller file).  Else the file loads the
\ graphics RAM itself, from its start up to the last page that is not 0.
variable %gb   variable %gm   variable %gp   variable %gt   variable %g1
variable %art                            \ false: no-art
variable %hdmi                           \ true: sound over HDMI
variable %ga0                            \ where they wait above HERE
create %gr 32 allot   variable %grn      \ up to 8 runs of pages: first, how many
: %zero? ( a u -- f )   0 ?do dup i + c@ if drop false unloop exit then loop drop true ;
: %gpage ( page -- a u )   8 lshift %gb @ 256 gfx> drop  %gb @ 256 ;
: %gpz? ( page -- f )   %gpage %zero? ;
: %gfxn ( -- pages )                     \ up to the last page that is not 0
  128 begin dup while  dup 1- %gpz? 0= if exit then  1- repeat ;
: %gr@ ( i -- first n )   2* 2* %gr + dup @ swap 2 + @ ;
: %gruns ( -- f )                        \ false: more than 8 runs
  0 %grn !  0 %gt !  0 %g1 !
  begin %g1 @ 128 < while
    %g1 @ %gpz? if 1 %g1 +! else
      %grn @ 8 = if false exit then
      %g1 @  begin 1 %g1 +!  %g1 @ 128 < if %g1 @ %gpz? else true then until
      %grn @ 2* 2* %gr +  2dup !  %g1 @ rot - dup %gt +!  swap 2 + !  1 %grn +!
    then
  repeat true ;
: %gplan ( -- )                          \ 0 none, 1 from the start, 2 above HERE
  here %ga0 !  0 %gm !  0 %gt !  %art @ 0= if exit then
  %gruns if  %gt @ 0= if exit then
    %ga0 @ %gt @ 8 lshift + 600 + %k0 u< if 2 %gm ! exit then then
  %gfxn dup %gp !  if 1 %gm ! then ;

\ ---- The start of the app ------------------------------------------------
\ At its address (above HERE): a routine that waits for the API, a byte,
\ the zero page as it is to be, then the code that runs first.
variable %sb   variable %sn   variable %sa0  \ its bytes, how many, where
variable %smax
: %b, ( c -- )
  %sn @ %smax @ = if ." The start is too long" cr %fail then  %sb @ %sn @ + c!  1 %sn +! ;
: %b2, ( x -- )   dup 255 and %b,  8 rshift %b, ;
: %ba ( -- a )   %sa0 @ %sn @ + ;
: %zp ( -- a )   %sb @ 7 + ;
: %wt ( -- )   $20 %b,  %sa0 @ %b2, ;     \ JSR the waiting routine
: %sta ( c addr -- )                     \ LDA # STA addr (STZ for 0)
  over if $A9 %b, swap %b,  $8D %b, %b2, else nip $9C %b, %b2, then ;
variable %list   variable %l3   variable %go2
: %mkstub ( -- )
  0 %sn !  $AD %b, $FF00 %b2,  $D0 %b, $FB %b,  $60 %b,  0 %b,  263 %sn !
  $78 %b,  $D8 %b,  $A2 %b, $FF %b,  $9A %b,
  %wt  0 $FF04 %sta  12 $FF01 %sta  1 $FF00 %sta  %wt    \ no frame interrupt
  %hdmi @ if  1 $FF04 %sta  10 $FF01 %sta  8 $FF00 %sta  %wt   \ HDMI sound on,
    0 $FF04 %sta  11 $FF01 %sta  8 $FF00 %sta  %wt  then      \ the buzzer off
  $A2 %b, 0 %b,  $BD %b, %zp %sb @ - %sa0 @ + %b2,  $95 %b, 0 %b,
  $E8 %b,  $D0 %b, $F8 %b,                     \ the zero page
  %putc %cr @ %in? if $9C %b, %ansi %b2, then  \ EMIT starts with no ESC
  %art @ %gm @ 2 = %gp @ 128 < or and if       \ the rest of the graphics RAM: 0
    $A2 %b, 0 %b,  $9E %b, $0200 %b2,  $E8 %b,  $D0 %b, $FA %b,
    %gm @ 1 = if %gp @ else 0 then %sa0 @ 6 + %sta
    %ba %l3 !  %wt
    0 $FF04 %sta  0 $FF05 %sta  2 $FF06 %sta  $90 $FF07 %sta  0 $FF08 %sta
    $AD %b, %sa0 @ 6 + %b2,  $8D %b, $FF09 %b2,
    0 $FF0A %sta  1 $FF0B %sta  2 $FF01 %sta  12 $FF00 %sta
    $EE %b, %sa0 @ 6 + %b2,  $AD %b, %sa0 @ 6 + %b2,
    $10 %b,  %l3 @ %ba 1+ - 255 and %b,  %wt
  then
  %gm @ 2 = if  0 %go2 !                       \ the pages that wait above HERE
    %grn @ 0 ?do
      0 $FF04 %sta  %ga0 @ %go2 @ + dup 255 and $FF05 %sta  8 rshift $FF06 %sta
      $90 $FF07 %sta  0 $FF08 %sta  i %gr@ $FF0B %sta  $FF09 %sta  0 $FF0A %sta
      2 $FF01 %sta  12 $FF00 %sta  %wt  i %gr@ nip 8 lshift %go2 +!
    loop then
  $4C %b, %abort 2 + %b2, ;

3 4 api: %open ( c-addr u mode ch -- ior )   0 b, 3 b, 1 s, ;in ior, ;api
3 5 api: %close ( ch -- ior )   0 b, ;in ior, ;api
\ ---- The file ---------------------------------------------------------------
3 9 api: %write ( addr u ch -- u' ior )   0 b, 3 w, 1 w, ;in 3 w, ior, ;api
variable %ferr   variable %fsize   create %b1 4 allot
create %fname 16 allot
: %w ( addr u -- )   dup %fsize +!  7 %write nip if true %ferr ! then ;
: %wb ( c -- )   %b1 c!  %b1 1 %w ;
: %ww ( x -- )   %b1 !  %b1 2 %w ;
: %head ( addr u more -- )   if $80 else 0 then %wb  swap %ww %ww  0 %wb ;
variable %pi   variable %ws   variable %we
: %wmem ( s e -- )                       \ memory, with the changed bytes
  %we !  %ws !
  begin %pi @ %pn @ < if %pi @ 2* 2* %pt @ + @ %ws @ u< else false then
  while 1 %pi +! repeat
  begin %ws @ %we @ u< while
    %pi @ %pn @ < if %pi @ 2* 2* %pt @ + else 0 then
    dup if dup @ %we @ u< 0= if drop 0 then then
    ?dup if
      dup @ %ws @ - ?dup if %ws @ swap %w then
      dup 2 + c@ %wb  @ 1+ %ws !  1 %pi +!
    else  %ws @ %we @ over - %w  %we @ %ws !  then
  repeat ;
variable %bi
: %blocks ( -- )                         \ the kept memory, near pieces joined
  0 %bi !
  begin %bi @ %cr @ @ < while
    %cr @ %bi @ %ent dup @ swap 2 + @    ( s e )
    begin %bi @ 1+ %cr @ @ < if %cr @ %bi @ 1+ %ent @ over - 5 < else false then
    while drop  1 %bi +!  %cr @ %bi @ %ent 2 + @ repeat
    2dup over - true %head  %wmem  1 %bi +!
  repeat ;
: %file ( -- )
  0 %fsize !  false %ferr !  0 %pi !
  %fname count s" .neo" +ext 3 7 %open if ." The file cannot be written" cr exit then
  3 %wb  $4E %wb  $45 %wb  $4F %wb  0 %ww  %sa0 @ 263 + %ww
  %blocks
  useraddr @ %upn true %head  useraddr @ %upn %w
  %gm @ 1 = if  $FFFF %gp @ 8 lshift true %head
    %gp @ 0 ?do  i %gpage %w  loop then
  %gm @ 2 = if  %ga0 @ %gt @ 8 lshift true %head
    %grn @ 0 ?do  i %gr@ over + swap ?do  i %gpage %w  loop loop then
  %sa0 @ %sn @ false %head  %sb @ %sn @ %w
  7 %close %ferr @ or if ." Writing failed" cr then ;

\ ---- What it tells ---------------------------------------------------------
: %sum ( lo hi -- u )                    \ bytes kept between lo and hi
  0  %cr @ @ 0 ?do
    %cr @ i %ent dup @ 4 pick %umax  swap 2 + @ 3 pick %umin
    2dup u< if swap - + else 2drop then
  loop nip nip ;
: %cutname ( i -- )                      \ and a space
  %ce @  dup %uf1 - 20 u< if drop
    %l3 @ 0= if ." stack checks " then  true %l3 ! exit then
  dup %error = if drop ." errors " exit then
  dup %aq = if drop ." abort" [char] " emit space exit then  %name space ;
: %cuts? ( i -- reached kind4 )   %ce dup 5 + c@ 0<>  swap 4 + c@ 4 = ;
: %tell ( -- )
  %fname count type ." .neo: " %fsize @ u. ." bytes.  Kernel "
  %k0 %k1 %sum u. ." bytes, program " %u0 here %sum u. ." bytes, start " %sn @ u.
  %gm @ if ." , graphics RAM "  %gm @ 1 = if %gp else %gt then @ 8 lshift u. then cr
  0  0 %l3 !  %kn @ 0 ?do  i %kt %at @  dup %l3 @ <>  over %cr @ %in? and if
      %list @ if dup %kname space then  swap 1+ swap  then  %l3 !  loop
  ." Kernel words: " u.
  0 %un @ 0 ?do  i %uxt %cr @ %in?  i %uend %cr @ %in? or if
    %list @ if i %unt name>string type space then 1+ then loop
  ." program words: " u. cr
  ." Cut: "  false %l3 !
  %cn @ 0 ?do  i %cuts? 0= and if i %cutname then loop
  ." - the kernel's own: "
  %cn @ 0 ?do  i %cuts? and if i %ce @ %name space then loop cr ;

\ ---- save-app ---------------------------------------------------------------
create %roots 16 allot   variable %rn
: %word ( c-addr u -- xt | 0 )
  2dup find-name ?dup if nip nip name>int exit then  ." No word " type cr 0 ;
: %opt ( c-addr u -- )
  2dup s" no-art" compare 0= if 2drop false %art ! exit then
  2dup s" ?" compare 0= if 2drop true %list ! exit then
  2dup s" hdmi" compare 0= if 2drop true %hdmi ! exit then
  2dup s" reboot" compare 0= if 2drop 0 %ending ! exit then
  2dup s" restart" compare 0= if 2drop 1 %ending ! exit then
  over c@ [char] + = if 1 /string %word ?dup if
    %rn @ 8 < if %roots %rn @ cells + !  1 %rn +! else drop then then exit then
  over c@ [char] - = if 1 /string %word ?dup if 0 swap 0 %cut then exit then
  ." What is " type ." ?" cr ;
: %room ( -- n )   %top %h @ - ;
: %setup ( -- )                          \ the tables, the cut words
  %count %fill
  %room  dup 2 5 */ 4 / %rl %cr !  7 20 */ 4 / %rl %dr !
  %room 4 - 4 / dup %wc !  4 * %alloc %wk !  0 %wn !
  %stand-ins
  0 s" pad-extra" %ovname  0 s" tool0" %ovname  0 s" stay" %ovname
  s" ?break" find-name ?dup if 0 swap name>int 0 %cut then ;
: save-app ( "name" "start-word" "more" -- )
  here 320 + %h !  mem-end %hh !            \ PAD stays as it is
  parse-name dup 0= over 12 > or if 2drop ." save-app name start-word" cr exit then
  dup %fname c!  %fname 1+ swap move
  parse-name %word ?dup 0= if exit then  %sxt !
  0 %cn !  0 %on !  0 %rn !  false %list !  true %art !  false %hdmi !  0 %ending !
  0 %errs !  0 %warns !
  %abort %error 1 %cut   0 %abort 3 %cut   0 %abort 2 + 3 %cut   0 %aq 2 %cut
  %quit %abort 2 + <> if  %abort 2 + %quit 4 %cut  then  \ QUIT: the restart
  4 0 do  0 %uf1 i 5 * + 0 %cut  loop
  begin parse-name ?dup while %opt repeat drop
  %setup
  %sxt @ %from !  %sxt @ %go
  %rn @ 0 ?do  %roots i cells + @ dup %from ! %go  loop
  %follow
  %errs @ if ." No app: the words above need the Forth system" cr %end exit then
  %dr @ @ 0 ?do  %dr @ i %ent dup @ swap 2 + @ %cr @ %add  loop
  %dr @ %h !                              \ what follows needs no more
  256 %alloc %gb !  %patches  %gplan  %ga0 @  %gm @ 2 = if %gt @ 8 lshift + then  %sa0 !
  %grn @ 50 * 480 + dup %smax !  %alloc %sb !
  0 %zp 256 move                          \ the zero page as it is now
  %zpt %out + %zp %out + 6 move           \ EMIT KEY KEY? as at the start
  $FC %zp %lctl + c!  10 %zp %out 6 + + !  0 %zp %out 8 + + !
  %mkstub
  %sa0 @ %sn @ + %k0 u> if ." No room for the start above HERE" cr %end exit then
  %file  %tell  %end ;

%anc @ nc-limit !
