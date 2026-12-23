\ padtest.fs - shows what the Neo6502 sees of USB game controllers.
\ It needs nothing but Tali Forth:
\   fload padtest.fs   padtest          Esc ends.  Remove with -padtest.
\ Each direction and button that was pressed three times is marked "ok",
\ and stays so (also when padtest is run again) until R clears the marks:
\ press them all, then read the row.  5 to 12 are the buttons that only
\ some drivers give (shoulders, Se select, St start, the sticks).  Without
\ a controller the keyboard's keys are counted.
\ A game reads  joy  (keyboard and all pads together) or  n joy@  (pad n
\ from 1, 0 is the keyboard); the bits are Left 1, Right 2, Up 4, Down 8,
\ A 16, B 32, X 64, Y 128.  The firmware knows a pad by its maker and
\ model numbers, and writes a line on the screen when one is plugged in:
\ "Gamepad driver found" or "No driver found for", and the two numbers.
\ A pad that gives no line at all is not a USB HID device (Xbox pads).
\ A firmware that has group 7 function 4 also gives the last report of
\ the pad as it came, driver or not: maker, model, and its bytes in hex.
\ The pads are read on every pass, and only what changed is written
\ again (writing is what takes the time, 1 ms a character on the 80
\ column console); the last report at most five times a second.
marker -padtest
decimal
variable mx   variable my                \ where the firmware's lines go
variable drew                            \ true: this pass wrote something
: .hex ( u digits -- )   >r 0 hex <# r> 0 do # loop #> type decimal ;
: .bit ( bits mask char -- bits )
  >r over and if r> else r> drop [char] . then emit space ;
: .pad ( bits -- )
  1 [char] L .bit  2 [char] R .bit  4 [char] U .bit  8 [char] D .bit
  16 [char] A .bit  32 [char] B .bit  64 [char] X .bit  128 [char] Y .bit
  ."  $" 4 .hex ;

\ The pads as read now, and as they are on the screen: a cell each for
\ joy, the keyboard and pads 1 to 4 (0 when not there).
create now 12 allot   create shown 12 allot
variable pads   variable shown-pads
: look ( -- )
  joy-count pads !  joy now !  0 joy@ now 2 + !
  5 1 do  i pads @ > if 0 else i joy@ then  now i 2* 2 + + !  loop ;
: all-pads ( -- bits )
  pads @ 0= if now @ exit then
  0  6 2 do now i 2* + @ or loop ;
: pad-row ( i -- )                       \ 0 joy, 1 keyboard, 2.. pad 1..
  22 over 4 + cursor!  true drew !
  dup 2* now + @  over 2* shown + !
  dup 1- pads @ >  over 1 > and if drop ." not there              " exit then
  2* now + @ .pad ;
: pad-rows ( -- )                        \ the rows that changed
  pads @ shown-pads @ <> if
    pads @ shown-pads !  true drew !
    0 2 cursor!  ." Pads with a driver: " pads @ .
    6 0 do i pad-row loop exit
  then
  6 0 do now i 2* + @  shown i 2* + @ <> if i pad-row then loop ;

create report 22 allot   report 22 erase
: raw@ ( -- )                            \ group 7 function 4, if it is there
  report $ff04 !  4 $ff01 c!  7 $ff00 c!
  5000 0 do $ff00 c@ 0= if leave then loop ;   \ (a pass limit)
variable raw-n   variable raw-t          \ the report drawn, and when
: raw-rows ( -- )
  raw@  report c@ 8 lshift  report 5 + c@ or
  dup raw-n @ = if drop exit then
  ticks drop raw-t @ - 20 u< if drop exit then    \ five times a second
  raw-n !  ticks drop raw-t !  true drew !
  0 15 cursor!  ." Last report: "
  report c@ 0= if ." none yet" exit then
  ." pad " report 1+ @ 4 .hex space  report 3 + @ 4 .hex
  ."   count " report 5 + c@ 3 .r
  0 16 cursor!  report c@ 16 min dup 0 ?do report 6 + i + c@ 2 .hex space loop
  16 swap - 3 * spaces ;

create presses 16 allot   presses 16 erase   variable before
create tshown 16 allot                   \ the marks on the screen
: count-presses ( -- )
  all-pads dup before @ invert and        ( now new )
  16 0 do
    dup 1 i lshift and if presses i + dup c@ 1+ 255 min swap c! then
  loop drop  before ! ;
: tested-rows ( -- )                     \ the marks that changed
  16 0 do
    presses i + c@ 3 min  dup tshown i + c@ = if drop else
      dup tshown i + c!  i 3 * 13 cursor!  true drew !
      dup 2 > if drop ." ok" else [char] 0 + emit space then
    then
  loop ;
: messages ( -- )   0 20 51 29 clear-region  0 20 cursor! ;

\ con80's cursor is its object 0; bit 7 of its flags hides it.  Found by
\ name, so that this file needs no con80.
: c80-cursor ( show? -- )
  s" c-obj" find-name ?dup 0= if drop exit then  name>int execute 9 +
  dup c@ $7F and  rot 0= $80 and or  swap c!
  s" c-regs" find-name ?dup 0= if exit then  name>int execute
  dup c@ if 1+ 1 swap c! else drop then ;

: pass ( -- c )                          \ one look; the key, 0 if none
  cursor@ dup 27 > if 2drop messages cursor@ then  my ! mx !
  false drew !
  look count-presses  pad-rows
  drew @ if look count-presses then  tested-rows  raw-rows
  drew @ if mx @ my @ cursor! then  inkey ;
: padtest ( -- )
  page  false c80-cursor
  ." Pad test: press the buttons.  Esc ends."
  0 4 cursor!  ." As a game reads them"
  0 5 cursor!  ." Keyboard"
  5 1 do 0 5 i + cursor!  ." Pad " i [char] 0 + emit loop
  0 11 cursor!  ." Pressed 3 times: ok.  R clears the marks."
  0 12 cursor!  ." L  R  U  D  A  B  X  Y  5  6  7  8  Se St 11 12"
  0 18 cursor!  ." Keys that count: arrows, Z X C V"
  0 19 cursor!  ." The firmware, when a pad is plugged in:"
  messages  look all-pads before !
  -1 shown-pads !  tshown 16 $FF fill  -1 raw-n !  ticks drop 20 - raw-t !
  begin
    pass  dup $DF and [char] R = if presses 16 erase then
  27 = until
  0 my @ cursor!  true c80-cursor ;
cr .( Pad test loaded: type  padtest ) cr
