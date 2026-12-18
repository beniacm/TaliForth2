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
marker -padtest
decimal
variable mx   variable my                \ where the firmware's lines go
: .hex ( u digits -- )   >r 0 hex <# r> 0 do # loop #> type decimal ;
: .bit ( bits mask char -- bits )
  >r over and if r> else r> drop [char] . then emit space ;
: .pad ( bits -- )
  1 [char] L .bit  2 [char] R .bit  4 [char] U .bit  8 [char] D .bit
  16 [char] A .bit  32 [char] B .bit  64 [char] X .bit  128 [char] Y .bit
  ."  $" 4 .hex ;
: pad-rows ( -- )
  0 2 cursor!  ." Pads with a driver: " joy-count .
  0 4 cursor!  ." As a game reads them  " joy .pad
  0 5 cursor!  ." Keyboard              " 0 joy@ .pad
  5 1 do
    0 5 i + cursor!  ." Pad " i [char] 0 + emit  17 spaces
    i joy-count > if ." not there             " else i joy@ .pad then
  loop ;
create report 22 allot   report 22 erase
: raw@ ( -- )                            \ group 7 function 4, if it is there
  report $ff04 !  4 $ff01 c!  7 $ff00 c!  begin $ff00 c@ 0= until ;
: raw-rows ( -- )
  raw@  0 15 cursor!  ." Last report: "
  report c@ 0= if ." none yet" exit then
  ." pad " report 1+ @ 4 .hex space  report 3 + @ 4 .hex
  ."   count " report 5 + c@ 3 .r
  0 16 cursor!  report c@ 16 min 0 do report 6 + i + c@ 2 .hex space loop ;
create presses 16 allot   presses 16 erase   variable before
: all-pads ( -- bits )
  joy-count 0= if joy exit then
  0  joy-count 0 ?do i 1+ joy@ or loop ;
: count-presses ( -- )
  all-pads dup before @ invert and        ( now new )
  16 0 do
    dup 1 i lshift and if presses i + dup c@ 1+ 255 min swap c! then
  loop drop  before ! ;
: tested-rows ( -- )
  0 12 cursor!  ." L  R  U  D  A  B  X  Y  5  6  7  8  Se St 11 12"
  0 13 cursor!
  16 0 do
    presses i + c@ dup 2 > if drop ." ok " else [char] 0 + emit 2 spaces then
  loop ;
: messages ( -- )   0 20 51 29 clear-region  0 20 cursor! ;
: padtest ( -- )
  page  ." Pad test: press the buttons.  Esc ends."
  0 11 cursor!  ." Pressed 3 times: ok.  R clears the marks."
  0 18 cursor!  ." Keys that count: arrows, Z X C V"
  0 19 cursor!  ." The firmware, when a pad is plugged in:"
  messages  all-pads before !
  begin
    cursor@ dup 27 > if 2drop messages cursor@ then  my ! mx !
    count-presses  pad-rows tested-rows raw-rows  mx @ my @ cursor!
    count-presses
    inkey dup $DF and [char] R = if presses 16 erase then
  27 = until
  0 my @ cursor! ;
cr .( Pad test loaded: type  padtest ) cr
