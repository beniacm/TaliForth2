\ remote.fs - the Neo6502's Forth console from a PC, over WiFi.
\ Needs wifi.fs (the ESP32 with ESP-AT on the USB port).  Load it after
\ wifi.fs and before the rest, so that removing the rest leaves it:
\   fload wifi.fs  fload remote.fs
\   remote: 192.168.1.10       once: the PC that may control this Neo6502
\                              (kept in remote.txt); from then on loading
\                              the file switches the remote console on
\   remote-on   remote-off     remote-forget  deletes remote.txt
\ On the PC:   python3 neowifi.py type "1 2 + ."
\
\ What Forth writes also goes to the PC, and what the PC sends is typed
\ as on the keyboard, which works as before.  It is UDP, port 9000 on
\ both sides: only the PC named, on that port, is listened to; there is no
\ password and nothing is encrypted, so use it on your own network only.
\ A program that asks for keys with  inkey  gets the PC's too, if it is
\ loaded after this file (Esc for a game).  The PC is also one more game
\ controller, the last one, for programs loaded after this file:  joy ,
\ joy-count  and  joy@  know it ( neowifi.py pad "left a" 0.5 ).  Text is sent to the PC when
\ Forth waits for a key; of a long text without a key wait only the first
\ 500 characters arrive.  While it is on, the ESP32's one connection is
\ taken: telnet and tcp-open do not work; fetch, files and wload do.
\ When the ESP32 restarts or loses the network for a while, the link is
\ opened again by itself ( relinks @ .  says how often that was).  While
\ Forth waits for a key and writes nothing, the PC gets one zero byte
\ every 15 seconds: that is how a lost link is noticed.
\
\ -wifi , -remote and (if it is loaded) -neo-more switch it off first.

marker -remote-words
decimal
variable rem-nc   nc-limit @ rem-nc !   0 nc-limit !

output @ constant out0   input @ constant in0    \ Forth's own
variable rem-on   0 rem-on !

\ ---- From the PC: a ring of characters ------------------------------------
create ring 256 allot   variable r-in   variable r-out
variable rem-pad   0 rem-pad !          \ the PC's controller, as joy@ gives
variable pst   0 pst !                  \ the bytes 30, low, high set it
: >ring ( c -- )
  pst @ ?dup if
    1 = if rem-pad @ $ff00 and or rem-pad !  2 pst ! exit then
    8 lshift rem-pad @ $ff and or rem-pad !  0 pst ! exit
  then
  dup 30 = if drop 1 pst ! exit then
  ring r-in @ + c!  r-in @ 1+ 255 and r-in ! ;
: ring? ( -- f )   r-in @ r-out @ <> ;
: ring@ ( -- c )   ring r-out @ + c@  r-out @ 1+ 255 and r-out ! ;

\ ---- The link: UDP, opened again by itself when the ESP32 has restarted
\ or was off the network (it says WIFI GOT IP then), or would not send ----
create pc$ 64 allot   variable pc#   0 pc# !
variable relink   variable tries   variable relinks   0 relinks !
: rem-stop ( -- )
  0 rem-on !  out0 output !  in0 input !  0 net-sink !  0 rem-pad !  0 pst ! ;
: link-up ( -- f )              \ nothing is printed meanwhile
  'show @ >r  ['] wf-quiet 'show !
  s" AT+CIPCLOSE" at drop
  s" AT+SLEEP=0" at drop        \ awake: else the access point holds packets
                                \ back, and short presses on the PC's
                                \ controller are lost
  cmd0 s" AT+CIPSTART=" +cmd s" UDP" +q s" ," +cmd pc$ pc# @ +q
  s" ,9000,9000,0" +cmd send-cmd 500 at-wait
  r> 'show ! ;
: again-on ( -- )
  0 relink !  0 pst !  1 relinks +!
  link-up if 0 tries ! exit then
  1 tries +!  tries @ 2 > if rem-stop ." Remote console lost" cr then ;
: rem-poll ( -- )               \ take in what the ESP32 has sent
  begin poll-line while
    s" WIFI GOT IP" is? if true relink !  0 tries ! then  0 line# !
  repeat
  relink @ if again-on then ;

\ ---- To the PC: what was written, sent when Forth waits for a key ---------
500 constant o-size
create obuf o-size allot   variable o#   variable o-seen   variable o-since
: rem-emit ( c -- )
  rem-on @ if o# @ o-size < if dup obuf o# @ + c!  1 o# +! then then drop ;
: rem-send ( c-addr u -- f )    \ a packet; nothing is printed meanwhile
  'show @ >r  ['] wf-quiet 'show !  tcp-send  r> 'show ! ;
variable beat                   \ when something was last sent
: sent ( f -- )                 \ not sent: the link is opened again
  0= if true relink ! then  ticks drop beat ! ;
: rem-flush ( -- )   obuf o# @ rem-send sent  0 o# !  0 o-seen ! ;
: heart ( -- )                  \ after 15 s of silence a byte that the PC
  ticks drop beat @ - 1500 u< if exit then      \ ignores: is the link there?
  0 pad c!  pad 1 rem-send sent ;
: idle-flush ( -- )             \ when nothing more was written for 30 ms
  o# @ 0= if exit then
  o# @ o-seen @ <> if o# @ o-seen !  ticks drop o-since ! exit then
  ticks drop o-since @ - 3 < if exit then
  rem-flush ;

\ ---- KEY and EMIT ---------------------------------------------------------
: inkey ( -- c | 0 )            \ the keyboard's, or the PC's
  inkey ?dup if exit then
  rem-on @ 0= if 0 exit then
  rem-poll  ring? if ring@ else 0 then ;
: joy ( -- bits )   joy  rem-on @ if rem-poll rem-pad @ 255 and or then ;
: joy-count ( -- n )   joy-count  rem-on @ if 1+ then ;
: joy@ ( n -- bits )            \ the PC is the controller after the real ones
  rem-on @ if dup joy-count = if drop rem-poll rem-pad @ exit then then
  joy@ ;
: rem-key ( -- c )
  begin  inkey ?dup 0= while  rem-on @ if idle-flush heart then  repeat ;
\ Forth calls these two with the character in A, and wants A (for EMIT),
\ Y and its temporary cells ($21 to $28) kept.  emit-a is rem-emit in
\ assembler, after the screen's EMIT.  A forward branch is  0 bxx here
\ and, where it goes to,  here over - swap 1- c!  (while it is compiled).
assembler-wordlist >order
: emit-a
  [ out0 jsr  pha phy  tay                     \ the character in Y
    rem-on lda  rem-on 1+ ora  0 beq here      \ off: nothing
    o# 1+ lda  o-size 8 rshift cmp.#  0 bcc here  0 bne here
    o# lda  o-size $FF and cmp.#  0 bcs here   \ the buffer is full
    rot  here over - swap 1- c!
    $21 lda.z pha  $22 lda.z pha
    o# lda  clc  obuf $FF and adc.#  $21 sta.z
    o# 1+ lda  obuf 8 rshift adc.#  $22 sta.z
    tya  $21 sta.zi                            \ obuf + o#
    pla $22 sta.z  pla $21 sta.z
    o# inc  3 bne  o# 1+ inc
    here over - swap 1- c!  here over - swap 1- c!  here over - swap 1- c!
    ply pla ] ;
: key-a
  [ phy
    $21 lda.z pha  $22 lda.z pha  $23 lda.z pha  $24 lda.z pha
    $25 lda.z pha  $26 lda.z pha  $27 lda.z pha  $28 lda.z pha ]
  rem-key
  [ pla $28 sta.z  pla $27 sta.z  pla $26 sta.z  pla $25 sta.z
    pla $24 sta.z  pla $23 sta.z  pla $22 sta.z  pla $21 sta.z
    0 lda.zx  inx inx  ply ] ;
previous

\ ---- On and off -----------------------------------------------------------
: remote-off ( -- )
  rem-on @ if rem-stop  ['] wf-quiet 'show !  s" AT+CIPCLOSE" at drop
    ['] print-line 'show ! then ;
: remote-on ( -- )
  remote-off
  pc# @ 0= if ." Name the PC first:  remote: 192.168.1.10" cr exit then
  usb-serial? 0= if exit then
  link-up 0= if ." No remote console: the ESP32 refused" cr exit then
  0 r-in !  0 r-out !  0 o# !  0 o-seen !  0 tries !  0 relink !
  0 rem-pad !  0 pst !
  ['] >ring net-sink !  true rem-on !
  ['] emit-a output !  ['] key-a input !
  ." Remote console on, for " pc$ pc# @ type cr ;
: remote: ( "address" -- )      \ name the PC, remember it, switch on
  parse-name 63 min dup pc# !  pc$ swap move
  pc$ pc# @ s" remote.txt" file-save drop  remote-on ;
: remote-forget ( -- )   remote-off  0 pc# !  s" remote.txt" file-delete drop ;
: load-pc ( -- )
  pad 200 erase  s" remote.txt" pad file-load if exit then
  0 begin dup 63 < while dup pad + c@ bl > while 1+ repeat then
  dup pc# !  pad pc$ rot move ;

\ Removing these words while they are in use would stop Forth: the
\ markers before this file switch the remote console off first.
\ Game words that were loaded before this file (game.fs) get the PC's
\ controller through their  pad-extra .
: rem-bits ( -- bits )   rem-on @ if rem-poll rem-pad @ else 0 then ;
: extra ( -- a | 0 )   s" pad-extra" find-name dup if name>int execute then ;
: extra! ( x -- )   extra ?dup if ! else drop then ;
' rem-bits extra!
: rem-out ( -- )   remote-off  0 extra! ;
: -remote ( -- )   rem-out -remote-words ;
variable w#
: +w ( c-addr u -- )   tuck  pad w# @ +  swap move  w# +! ;
: wrap ( c-addr u -- )                   \ : -x rem-out -x ;
  0 w# !  s" : " +w  2dup +w  s"  rem-out " +w  +w  s"  ;" +w
  pad w# @ evaluate ;
: older ( nt -- nt' )                    \ the word before it in the list
  dup c@ 1 and if 2 + @ exit then
  dup 2 + c@  over 255 and over > 0= if 256 - then  swap $FF00 and + ;
: wrap-all ( nt -- )                     \ the markers from this word down
  begin dup 0<>  over here u< and while
    dup name>int  dup c@ $20 =  swap 1+ @ [ ' -remote-words 1+ @ ] literal =  and
    if dup name>string wrap then
    older
  repeat drop ;
s" -remote-words" find-name older wrap-all

rem-nc @ nc-limit !
load-pc
: start ( -- )   pc# @ if remote-on then ;
start
