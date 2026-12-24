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
\ Anything else on the line (a word that is no option, a +name or -name
\ of no word) is refused before anything is made: "What is 7? Nothing
\ was made."  save-app takes all the rest of the line: type what is to
\ come after it on the next line.
\ A word that needs the Forth system and that the program reached only
\ through a number (an xt by chance?) is refused with the way out: "If
\ make is not really used there: -make after the start word".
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
\ said, with the word that needs it, and no file is written.  When the
\ program reached that word only through a number (a cell of data, a
\ literal: maybe an xt by chance, as the memory is laid out), it is said
\ too: "..., reached only through a number in frame-irq.  If make is not
\ really used there: -make after the start word".  The start-up's own
\ overlay words (neo-min.fs, kernel-id to frame-irq) are never followed
\ from a number: in the app they do nothing ("Left out, maybe used:").  The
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
\ Memory: save-app is two overlays.  This one (12.4 KB) follows the program
\ and keeps what it finds above HERE (and in the 1 KB of the console's line
\ history); then sa-write.fs (8.4 KB, see there) comes in its place and
\ writes the file.  What the two have in common is sa-core.fs, compiled
\ into both; overlays.fs makes both .ovl files at the start.  The tables
\ need a few KB more, a bigger game more; at the end it says what
\ it had to spare in each part, and when there was not enough, in which
\ part and how much.  Whatever way it ends, nothing stays behind.  With
\ WiFi and the shooter loaded the first part does not fit:  -wifi  first
\ (8.5 KB back).
decimal
variable %anc   nc-limit @ %anc !   0 nc-limit !

fload sa-core.fs

\ ---- Instructions -------------------------------------------------------
create %lens  0 c, 2 c, 2 c, 1 c,  2 c, 2 c, 2 c, 2 c,
              1 c, 0 c, 1 c, 1 c,  3 c, 3 c, 3 c, 3 c,
: %len ( opcode -- n )
  dup 15 and %lens + c@ ?dup if nip exit then
  dup 15 and if 16 and if 3 else 2 then exit then
  dup $20 = if drop 3 exit then
  dup $9F and if drop 2 exit then
  $40 and if 1 else 2 then ;

variable %hh                             \ the next free byte in the history
: %halloc ( n -- a )                     \ in the history if it fits
  %hh @ over + mem-end 1024 + u> if %alloc exit then  %hh @ tuck + %hh ! ;
variable %wn   variable %wc               \ what is still to follow: how many
variable %list   variable %l3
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

: %ov ( x addr -- )   %on @ 4 < if %on @ 2* 2* %ovs + tuck !  2 + !  1 %on +! else 2drop then ;
: %@ ( addr -- x )                       \ a cell as the app has it
  %on @ 0 ?do  dup i 2* 2* %ovs + @ = if drop i 2* 2* %ovs + 2 + @ unloop exit then
  loop @ ;
: %ovname ( x c-addr u -- )   find-name ?dup if name>int execute %ov else drop then ;

\ ---- Following the code ----------------------------------------------------
variable %from                           \ the instruction that refers to it
variable %guess                          \ true: it is only a number
variable %root   variable %rfrom      \ a word followed that only a
\ number named (0: none), and the number's place
variable %errs   variable %warns
variable %pc   variable %lim   variable %v1   variable %age   variable %codeok
variable %wf                             \ the cell or call that named a word
: %hint ( -- )                           \ after "Calls the tools": what named
  ."   From " %wf @ dup %hex space dup %name     \ it, if no call: data
  c@ $20 <> if ." : a cell or a number, by chance?" then cr
  %from @ %uw dup 0< if drop exit then  %unt
  ."   Not needed?  Add -" name>string type cr ;
: %last ( -- a )   %wn @ 1- 2* 2* %wk @ + ;   \ the last entry
: %push ( t -- )
  %wn @ %wc @ = if  64 %need  64 %h +!  16 %wc +!  then
  %wn @ 2* 2* %wk @ + tuck !  %from @ swap 2 + !  1 %wn +! ;
: %why ( t -- t )   dup %name  ."  (" %from @ %name ." )" ;
: %via ( -- )   %root @ 0= if exit then  \ how it was reached, what to do
  ." , reached only through a number in " %rfrom @ %name ." ." cr
  ."   If " %root @ %name ."  is not really used there: -" %root @ %name
  ."  after the start word" ;
create %regs 8 allot                     \ c0 c1 r0 r1: the development set's
: %ovl? ( t -- f )                       \ console (%regions); the start-up's
  [ ' kernel-id ] literal [ ' frame-irq ] literal within ;  \ overlay words
: %go ( t -- )                           \ code at t is reached
  dup %cut? dup 0< 0= if  dup %ce 4 + c@ 5 = %guess @ 0= and if drop else
    nip %ce dup 5 + 1 swap c!                    \ (an overlay word left
    dup 4 + c@ 4 = if 2 + @ recurse else drop then exit then  \ out, now
  else drop then                                 \ called: an error)
  dup %bad? over %ovl? or if
    %guess @ if  dup %ovl? if 0 over 5 else %abort over 1 then %cut
      dup %cut? %ce 5 + 1 swap c!  dup %ovl? if drop exit then  \ left out
      1 %warns +!  ." Cut, maybe used: " %why drop cr exit then
    1 %errs +!  ." Not in an app: " %why drop %via cr exit then
  dup %u0 here within  over %k0 %k1 within or if
    dup %cr @ %in? if drop else %push then exit then
  dup here %k0 within if 1 %errs +!  ." Calls the tools or free memory: " %why drop %via cr
    %hint exit then
  drop ;
: %dev? ( nt -- f )                      \ in the development set's console
  dup %regs @ %regs 2 + @ within  swap %regs 4 + @ %regs 6 + @ 1+ within or ;
: %guessed ( t -- )                      \ t is only a number that names a word
  true %guess !  %wn @ >r  %go  false %guess !    \ followed: below its
  %root @ 0= r> %wn @ <> and if                   \ entry one with 0
    %last dup @ >r  0 swap !  r> %push  then ;
: %scan ( s e -- )                       \ data: cells that hold a word's xt
  1- swap ?do                            \ (cells from the start of the data:
    i %@ dup %u0 here within if dup %uxt? if    \ bytes of pictures and
      dup %uw %unt %dev? 0= if           \ songs are no cells; the console's
      i %from !  %guessed  0 then then then drop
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
    dup %uxt? if %guessed else %data then exit then
  dup %kxt? if %guessed exit then  drop ;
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
: %follow ( -- )                         \ an entry with 0 under one: that
  begin %wn @ while                      \ one only a number named, and all
    -1 %wn +!  %wn @ 2* 2* %wk @ + dup @ swap 2 + @   \ above it comes
    over 0= if 2drop 0 %root ! else      \ from it
      %root @ 0= %wn @ and if  %last @ 0= if over %root !  dup %rfrom ! then
      then
      %walk then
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

\ ---- What it tells ---------------------------------------------------------
: %cutname ( i -- )                      \ and a space
  %ce @  dup %uf1 - 20 u< if drop
    %l3 @ 0= if ." stack checks " then  true %l3 ! exit then
  dup %error = if drop ." errors " exit then
  dup %aq = if drop ." abort" [char] " emit space exit then  %name space ;
: %cuts? ( i -- reached kind4 )   %ce dup 5 + c@ 0<>  swap 4 + c@ 4 = ;
: %tell-words ( -- )                     \ (told before the file is written)
  0  0 %l3 !  %kn @ 0 ?do  i %kt %at @  dup %l3 @ <>  over %cr @ %in? and if
      %list @ if dup %kname space then  swap 1+ swap  then  %l3 !  loop
  ." Kernel words: " u.
  0 %un @ 0 ?do  i %uxt %cr @ %in?  i %uend %cr @ %in? or if
    %list @ if i %unt name>string type space then 1+ then loop
  ." program words: " u. cr
  ." Cut: "  false %l3 !
  %cn @ 0 ?do  i %cuts? 0= and  i %ce 4 + c@ 5 <> and if i %cutname then loop
  ." - the kernel's own: "
  %cn @ 0 ?do  i %cuts? and if i %ce @ %name space then loop cr ;
: %compact ( -- )   \ then the program's words are not needed: %cr moves
  %ut @ dup mem-end u< 0= if drop exit then       \ down over their table
  %cr @ over u< if drop exit then                 \ (when it is above HERE)
  %cr @ over %h @ %cr @ - move  %h @ %cr @ - over + %h !  %cr ! ;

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
: %ok? ( c-addr u -- f )                 \ an option save-app knows
  2dup s" no-art" compare 0=  >r  2dup s" ?" compare 0=  r> or  >r
  2dup s" hdmi" compare 0=  r> or  >r  2dup s" reboot" compare 0=  r> or  >r
  2dup s" restart" compare 0=  r> or  if 2drop true exit then
  over c@ dup [char] + =  swap [char] - =  or
  if 1 /string dup if find-name 0<> exit then then  2drop false ;
: %opts? ( -- f )   \ all the rest of the line is options; else it says
  >in @ >r                               \ which word is not, before
  begin parse-name ?dup while            \ anything is made
    2dup %ok? 0= if ." What is " type ." ? Nothing was made." cr
      ."   After the start word: +word -word no-art hdmi reboot restart ?" cr
      r> drop  source nip >in !  false exit then  2drop
  repeat  drop  r> >in !  true ;
: %setup ( -- )                          \ the tables, the cut words
  %count %fill
  false %late !  16 %rl %cr !  16 %rl %dr !     \ (%wk last: it grows at the end)
  16 dup %wc !  4 * %alloc %wk !  0 %wn !  0 %root !
  %stand-ins
  0 s" pad-extra" %ovname  0 s" tool0" %ovname  0 s" stay" %ovname
  s" ?break" find-name ?dup if 0 swap name>int 0 %cut then ;
: %linked ( nt -- f )    \ is it in the word list below the tools, as the
  newest @ begin dup tool? while before repeat     \ overlay's link needs?
  begin 2dup <> over 0<> and while before repeat  = ;
variable %p2n
: %part2 ( -- n )   \ can sa-write.ovl come in, as (ovl) of neo-min.fs will
  stay @ if 4 exit then                    \ see it?  0 yes; 1 no file, 2
  s" sa-write" o-name!  o-src!             \ made for another kernel, size
  s" sa-write.ovl" file-stat if 2drop drop 0 else drop drop then  ( size )
  dup 9 u< if drop 1 exit then  dup %p2n !  \ or other words below it, 3 no
  mem-end swap -                           \ room, 4 the editor's memory
  s" sa-write.ovl" 0 7 %open if drop 1 exit then
  pad 8 7 %read 2drop  7 %close drop
  dup o-src @ +  pad @ <> if drop 2 exit then
  pad 6 + @ %linked 0= if drop 2 exit then
  %h @ 64 + u< if 3 exit then  0 ;
: %nopart2 ( n -- )      \ said before anything else is done, so that the
  dup 4 = if ." The editor's memory is in use" cr then  \ overlay mechanism
  dup 1 = if ." sa-write.ovl, the second part of save-app, is not there:" cr
    ."   need sa-write   and save-app again" cr then  \ never makes one here
  dup 2 = if  s" sa-write.ovl" file-delete drop
    ." sa-write.ovl was made for other words below it or another sa-write.fs:" cr
    ." deleted; type   need sa-write   and save-app again" cr then
  3 = if ." Not enough memory for save-app's second part: "
    mem-end %h @ - u. ." bytes were left and it needed " %p2n @ 64 + u. cr
    s" -wifi" find-name if ."   -wifi  first gives 8.5 KB back" cr then then  %end ;
: save-app ( "name" "start-word" "more" -- )
  %top %sv %svn + 64 + u< if
    ." Not enough memory for save-app: " %top here - u. ." bytes are free"
    ."  above HERE, it needs more than 1 KB" cr exit then
  %sv %svn erase  %sv %svn + %h !  mem-end %hh !  -1 %low !  -1 %low2 !
  %part2 ?dup if %nopart2 exit then            \ (the second part fits)
  parse-name dup 0= over 12 > or if 2drop ." save-app name start-word" cr %end exit then
  dup %fname c!  %fname 1+ swap move
  parse-name %word ?dup 0= if %end exit then  %sxt !
  %opts? 0= if %end exit then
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
  %cr @ dup 2 + @ 2* 2* 4 + + %h !             \ only %cr is needed now
  %tell-words  %compact  %hist0
  256 %upn + %alloc dup %zpc !               \ the zero page and the user
  0 swap 256 move  useraddr @ %zpc @ 256 + %upn move    \ page as they are
  %part2 ?dup if %nopart2 exit then
  %magic# %magic !  %stamp %vstamp !  here %vhere !
  s" sa-write" %cmd swap move  %cmd 8
  [ assembler-wordlist >order  ' evaluate jmp  previous ] ;
\ (the second part comes in place of this one: it ends save-app, nothing
\ comes back here)
%anc @ nc-limit !
