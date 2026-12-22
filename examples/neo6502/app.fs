\ app.fs - starts a standalone app (a .neo file made by save-app) from
\ the Forth prompt:
\     app stars          \ loads stars.neo and starts it
\ The Forth system is gone then: a reset (or the power) brings it back,
\ as autoexec.neo stays the Tali kernel.  An overlay: typed, app.ovl
\ comes in (made from this file the first time).
\ Why not  file-load : the firmware loads a .neo's blocks to their own
\ addresses, over the kernel and the dictionary, and file-load would
\ then return into them.  Here 88 bytes of 65C02 code in the middle of
\ the 6502 stack page ($0126-$0197: no app loads there, DO loops and the
\ return stack do not reach it) ask the firmware for the load and jump
\ to the app's start; only when nothing was loaded (no such file) do
\ they come back.
\ A file that is not a .neo is loaded into the graphics RAM (load
\ address $FFFF) and not started: "Not an app".  The screen mode (con80,
\ a game's) is switched off just before the app starts.
decimal
$0128 constant app-name                  \ the name, counted: 23 letters
$0126 constant app-go                    \ the start address, from $FF09
$0140 constant app-code                  \ 88 bytes, to $0197
create app-stub
  $78 c,                                 \ sei
  $AD c, $FF00 ,  $D0 c, $FB c,          \ wait for the API
  $A9 c, $28 c,  $8D c, $FF04 ,          \ the name at $0128
  $A9 c, $01 c,  $8D c, $FF05 ,
  $A9 c, $FF c,  $8D c, $FF06 ,  $8D c, $FF07 ,   \ to $FFFF: not a .neo
  $A9 c, 2 c,  $8D c, $FF01 ,  $A9 c, 3 c,  $8D c, $FF00 ,  \ load file
  $AD c, $FF00 ,  $D0 c, $FB c,
  $AD c, $FF02 ,  $D0 c, $2B c,          \ an error: nothing loaded, back
  $AD c, $FF08 ,  $C9 c, $4C c,  $D0 c, $24 c,    \ no JMP there: back
  $AD c, $FF09 ,  $8D c, app-go ,
  $AD c, $FF0A ,  $8D c, app-go 1+ ,
  $9C c, $FF04 ,  $9C c, $FF05 ,         \ the screen mode off (5 68, 0)
  $A9 c, 68 c,  $8D c, $FF01 ,  $A9 c, 5 c,  $8D c, $FF00 ,
  $AD c, $FF00 ,  $D0 c, $FB c,
  $6C c, app-go ,                        \ jmp (app-go): the app
  $60 c,                                 \ rts
here app-stub - constant app-stub#
: app ( "name" -- )
  parse-name dup 0= if 2drop ." app name" cr exit then
  s" .neo" +ext  dup 23 > if 2drop ." Too long a name" cr exit then
  2dup file-stat >r 2drop drop r> if ." No file " type cr exit then
  dup app-name c!  app-name 1+ swap move
  app-stub app-code app-stub# move
  sound-reset  app-code execute
  $FF02 c@ ?dup if ." Not started: error " . cr exit then
  ." Not an app" cr ;
