\ app-basic.fs - makes an app end in NeoBASIC: an app made by save-app
\ ends with a reset (reboot, the default) or starts again (restart);
\     app-basic ball     \ ball.neo now goes to the BASIC prompt instead
\ when its start word ends, or at an error, abort or quit.  An overlay:
\ typed, app-basic.ovl comes in (made at the start by overlays.fs).
\ BASIC calls the Neo's own 1 KB kernel at $FC00, where the Tali kernel
\ is, so the app gets a copy of it: neo-kernel.bin must be in the
\ storage (the Neo6502 firmware's own kernel, MIT licence: neokernel.py
\ makes it on the PC from the firmware's sources).  The copy and 83 bytes of code go into a gap of
\ the Forth kernel that the app does not use, as one more load block;
\ two small blocks after it make the end of the app jump there (the
\ blocks load in order, so they go over what is there): 1130 bytes more.
\ At the end the code switches the screen mode off (the 80 column
\ console, a game's mode), resets the sprites, the sound and the
\ palette, has the firmware load BASIC (API 1 3), copies the kernel
\ back to $FC00 and jumps through $0000, as the firmware does.  Sound
\ over HDMI stays as the app had it.  The file is written as
\ app-basic.tmp and then takes the app's name; on any error the app
\ stays as it was.
decimal
nc-limit @  0 nc-limit !               \ calls, not copies: smaller
3 4 api: ab-open ( c-addr u mode ch -- ior )   0 b, 3 b, 1 s, ;in ior, ;api
3 5 api: ab-close ( ch -- ior )   0 b, ;in ior, ;api
3 8 api: ab-read ( addr u ch -- u' ior )   0 b, 3 w, 1 w, ;in 3 w, ior, ;api
3 9 api: ab-write ( addr u ch -- u' ior )   0 b, 3 w, 1 w, ;in 3 w, ior, ;api
: ab-umin ( u1 u2 -- u )   2dup u> if swap then drop ;
: ab-umax ( u1 u2 -- u )   2dup u< if swap then drop ;
' abort constant ab-abort                \ the app's end: save-app's code
mem-end $400 + constant ab-k0            \ the kernel, as save-app finds it
' cold dup 17 + @ swap 9 + c@ + @ 2 + @ $102 - $FC00 ab-umin constant ab-k1
create ab-buf 256 allot   create ab-hd 8 allot   create ab-ab 18 allot
create ab-nm 24 allot                    \ the name, counted
variable ab-err   variable ab-last   variable ab-g   variable ab-found
create ab-rt                             \ the way out; addresses set later
  $78 c, $D8 c, $A2 c, $FF c, $9A c, $A0 c, 0 c,
  $AD c, $FF00 , $D0 c, $FB c,                       \ 7: the calls
  $9C c, $FF04 , $9C c, $FF05 ,
  $B9 c, 0 , $8D c, $FF01 ,                          \ 18: LDA table+1,Y
  $B9 c, 0 , $8D c, $FF00 ,                          \ 24: LDA table,Y
  $AD c, $FF00 , $D0 c, $FB c,
  $C8 c, $C8 c, $C0 c, 10 c, $D0 c, $DE c,  $A0 c, 0 c,
  $B9 c, 0 , $99 c, $FC00 ,  $B9 c, 0 , $99 c, $FD00 ,   \ 43: the kernel
  $B9 c, 0 , $99 c, $FE00 ,  $B9 c, 0 , $99 c, $FF00 ,   \ back to $FC00
  $C8 c, $D0 c, $E5 c,  $6C c, 0 ,                   \ JMP ($0000)
  5 c, 68 c,  6 c, 1 c,  8 c, 1 c,  5 c, 34 c,  1 c, 3 c,   \ 73: the calls
  \ 5 68 screen mode off, 6 1 sprites, 8 1 sound, 5 34 palette, 1 3 BASIC
: ab-in ( addr u -- )   tuck 6 ab-read >r <> r> or if true ab-err ! then ;
: ab-out ( addr u -- )   tuck 7 ab-write >r <> r> or if true ab-err ! then ;
: ab-grab ( a k -- )                     \ the bytes at abort, if here
  18 0 do  ab-abort i + 2 pick -  dup 2 pick u<
    if ab-buf + c@ ab-ab i + c! else drop then  loop 2drop ;
: ab-data ( a n -- )                     \ a block's bytes, copied
  begin dup ab-err @ 0= and while
    dup 256 ab-umin  ab-buf over ab-in  ab-buf over ab-out
    2 pick $FF00 u< if 2 pick over ab-grab then
    rot over + -rot -
  repeat 2drop ;
: ab-see ( s e -- )                     \ a block: is the gap before it?
  ab-found @ if 2drop exit then          \ (save-app writes the kernel's
  over ab-k0 ab-k1 within 0= if 2drop exit then   \ in address order)
  over ab-g @ u< if 2drop ab-k1 ab-g ! exit then  \ if not: no room
  over ab-g @ - 1107 < 0= if 2drop true ab-found ! exit then
  nip ab-g @ ab-umax ab-g ! ;
: ab-blocks ( -- )                       \ all of them, the last with "more"
  ab-k0 ab-g !  false ab-found !  false ab-last !
  begin
    ab-hd 5 ab-in  ab-err @ if exit then
    ab-hd c@ $80 and 0= ab-last !  ab-hd c@ $80 or ab-hd c!  ab-hd 5 ab-out
    begin ab-buf 1 ab-in  ab-buf 1 ab-out  ab-buf c@ 0= ab-err @ or until
    ab-hd 1+ @ ab-hd 3 + @  2dup over + ab-see  ab-data
  ab-last @ ab-err @ or until ;
: ab-head ( addr u more -- )             \ a block's header
  if $80 else 0 then ab-hd c!  swap ab-hd 1+ !  ab-hd 3 + !  0 ab-hd 5 + c!
  ab-hd 6 ab-out ;
: ab-way ( -- )                          \ the routine and the kernel
  ab-g @ 1107 true ab-head
  ab-rt ab-buf 83 move
  ab-g @ 74 + ab-buf 19 + !  ab-g @ 73 + ab-buf 25 + !
  4 0 do  ab-g @ 83 + i 8 lshift +  ab-buf 44 + i 6 * + !  loop
  ab-buf 83 ab-out
  6 ab-close drop  s" neo-kernel.bin" 0 6 ab-open if true ab-err ! exit then
  4 0 do  ab-buf 256 ab-in  ab-buf 256 ab-out  loop
  ab-abort 2 true ab-head  $0D80 ab-buf !  ab-buf 2 ab-out     \ BRA +13
  ab-abort 15 + 3 false ab-head  $4C ab-buf c!  ab-g @ ab-buf 1+ !
  ab-buf 3 ab-out ;                                          \ JMP ab-g
: ab-name ( -- c-addr u )   ab-nm count s" .neo" +ext ;
: ab-fail ( c-addr u -- )                \ the app stays as it was
  6 ab-close drop  7 ab-close drop  s" app-basic.tmp" file-delete drop
  type cr ;
: app-basic ( "name" -- )
  parse-name dup 0= if 2drop ." app-basic name" cr exit then
  dup 19 > if 2drop ." Too long a name" cr exit then
  dup ab-nm c!  ab-nm 1+ swap move  false ab-err !  ab-ab 18 erase
  s" neo-kernel.bin" file-stat >r drop  0= swap 1024 = and  r> 0= and 0= if
    ." No neo-kernel.bin here (neokernel.py makes it on the PC)" cr exit then
  6 ab-close drop  7 ab-close drop
  ab-name 0 6 ab-open if ." No file " ab-name type cr exit then
  s" app-basic.tmp" 3 7 ab-open if s" The file cannot be written" ab-fail exit then
  ab-hd 8 ab-in  ab-hd 8 ab-out
  ab-hd @ $4E03 <> ab-hd 2 + @ $4F45 <> or if s" Not a .neo" ab-fail exit then
  ab-blocks  ab-err @ if s" Reading or writing failed" ab-fail exit then
  ab-ab 2 + @ $FFA2 <> ab-ab 4 + c@ $9A <> or if
    s" Not an app made by save-app for this kernel" ab-fail exit then
  ab-ab 15 + c@ $4C = if s" It ends in BASIC already" ab-fail exit then
  ab-found @ 0= if ab-k1 ab-g @ - 1107 < 0= ab-found ! then
  ab-found @ 0= if s" No room in the kernel for the way out" ab-fail exit then
  ab-way  ab-err @ if s" Reading or writing failed" ab-fail exit then
  6 ab-close drop  7 ab-close drop
  ab-name file-delete drop
  s" app-basic.tmp" ab-name file-rename if ." Not renamed: app-basic.tmp" cr exit then
  ab-name type ." : ends in BASIC now (1130 bytes more)" cr ;
nc-limit !
