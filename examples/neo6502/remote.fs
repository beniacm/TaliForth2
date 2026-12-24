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
\ In assembler where it is fast (code.fs, an overlay with neo-min.fs);
\ the words used only here have no names once it is loaded.
parse-name tools find-name 0<>  char | parse overlay code| rot and  evaluate
parse-name code find-name 0=  char | parse fload code.fs| rot and  evaluate
nc-limit @ equ rem-nc   0 nc-limit !

output @ equ out0   input @ equ in0      \ Forth's own
12 bytes: rv   rv 12 erase       \ the state, all 0 at first
rv equ rem-on   rv 1+ equ r-in   rv 2 + equ r-out   rv 3 + equ pst
rv 4 + equ rem-pad  ( the PC's controller, as joy@ gives )   rv 6 + equ relink
rv 7 + equ tries   rv 8 + equ pc#   rv 10 + equ beat   \ (rv 8 erase: off)
variable relinks   0 relinks !

\ ---- From the PC: a ring of characters ------------------------------------
\ The bytes 30, low, high set the PC's controller.
256 bytes: ring
routines
entry >ring ( c -- )
  0 lda.zx  inx inx  pst ldy  ne if,
    1 cpy.#  eq if,  rem-pad sta  2 lda.#  pst sta  rts  then,
    rem-pad 1+ sta  pst stz  rts
  then,
  30 cmp.#  eq if,  1 lda.#  pst sta  rts  then,
  r-in ldy  ring sta.y  r-in inc  rts
entry rkey ( -- c | 0 )                  \ the next one from the ring
  dex dex  1 stz.zx  0 stz.zx  r-out ldy  r-in cpy  ne if,
    ring lda.y  0 sta.zx  r-out inc
  then,  rts
end-routines

\ ---- The link: UDP, opened again by itself when the ESP32 has restarted
\ or was off the network (it says WIFI GOT IP then), or would not send ----
64 bytes: pc$
entry rem-stop  :noname ( -- )
  rv 8 erase  out0 output !  in0 input !  0 net-sink ! ; drop
entry link-up  :noname ( -- f )         \ nothing is printed meanwhile
  'show @ >r  ['] wf-quiet 'show !
  s" AT+CIPCLOSE" at drop
  s" AT+SLEEP=0" at drop        \ awake: else the access point holds packets
                                \ back, and short presses on the PC's
                                \ controller are lost
  cmd0 s" AT+CIPSTART=" +cmd s" UDP" +q s" ," +cmd pc$ pc# @ +q
  s" ,9000,9000,0" +cmd send-cmd 500 at-wait
  r> 'show ! ; drop
entry again-on  :noname ( -- )
  0 relink c!  0 pst c!  1 relinks +!
  link-up if 0 tries c! exit then
  tries c@ 1+ dup tries c!  2 > if rem-stop ." Remote console lost" cr then ; drop
entry rem-poll  :noname ( -- )          \ take in what the ESP32 has sent
  begin poll-line while
    s" WIFI GOT IP" is? if 1 relink c!  0 tries c! then  0 line# !
  repeat
  relink c@ if again-on then ; drop

\ ---- To the PC: what was written, sent when Forth waits for a key ---------
500 equ o-size
o-size bytes: obuf   obuf o-size + equ o-end
2 bytes: o-seen   2 bytes: o-since
\ Forth calls emit-a and key-a with the character in A, and wants A (for
\ EMIT), Y and its temporary cells ($21 to $28) kept.  emit-a puts the
\ character into obuf after the screen's EMIT; o-at is where (it is the
\ address in the instruction that stores it, and moves on).
routines
entry o-put   obuf sta  here 2 - equ o-at  o-at inc  eq if, o-at 1+ inc then,  rts
entry emit-a
  out0 jsr  pha  rem-on lda  ne if,
    o-at lda  o-end >lo cmp.#  o-at 1+ lda  o-end >hi sbc.#  cc if,
      pla pha  o-put jsr
    then,
  then,  pla  rts
end-routines
entry o#  :noname ( -- n )   o-at @ obuf - ; drop
entry rem-send  :noname ( c-addr u -- f )   \ a packet; nothing is printed
  'show @ >r  ['] wf-quiet 'show !  tcp-send  r> 'show ! ; drop
entry sent  :noname ( f -- )   \ not sent: the link is opened again
  0= if 1 relink c! then  ticks drop beat ! ; drop
entry rem-flush  :noname ( -- )   obuf o# rem-send sent  obuf o-at !  0 o-seen ! ; drop
obuf o-at !
entry heart  :noname ( -- )      \ after 15 s of silence a byte that the PC
  ticks drop beat @ - 1500 u< if exit then      \ ignores: is the link there?
  0 pad c!  pad 1 rem-send sent ; drop
entry idle-flush  :noname ( -- ) \ when nothing more was written for 30 ms
  o# 0= if exit then
  o# o-seen @ <> if o# o-seen !  ticks drop o-since ! exit then
  ticks drop o-since @ - 3 < if exit then
  rem-flush ; drop

\ ---- KEY and EMIT ---------------------------------------------------------
: inkey ( -- c | 0 )            \ the keyboard's, or the PC's
  inkey ?dup if exit then
  rem-on c@ 0= if 0 exit then
  rem-poll rkey ;
: joy ( -- bits )   joy  rem-on c@ if rem-poll rem-pad @ 255 and or then ;
: joy-count ( -- n )   joy-count  rem-on c@ if 1+ then ;
: joy@ ( n -- bits )            \ the PC is the controller after the real ones
  rem-on c@ if dup joy-count = if drop rem-poll rem-pad @ exit then then
  joy@ ;
entry rem-key  :noname ( -- c )
  begin  inkey ?dup 0= while  rem-on c@ if idle-flush heart then  repeat ; drop
routines
entry key-a                              \ KEY: rem-key, with $21-$28 kept
  phy  8 ldy.#  begin,  $20 lda.y  pha  dey  eq until,
  rem-key jsr
  1 ldy.#  begin,  pla  $20 sta.y  iny  9 cpy.#  eq until,
  0 lda.zx  inx inx  ply  rts
end-routines

\ ---- On and off -----------------------------------------------------------
: remote-off ( -- )
  rem-on c@ if rem-stop  ['] wf-quiet 'show !  s" AT+CIPCLOSE" at drop
    ['] print-line 'show ! then ;
: remote-on ( -- )
  remote-off
  pc# @ 0= if ." Name the PC first:  remote: 192.168.1.10" cr exit then
  usb-serial? 0= if exit then
  link-up 0= if ." No remote console: the ESP32 refused" cr exit then
  rv 8 erase  obuf o-at !  0 o-seen !
  [ >ring ] literal net-sink !  1 rem-on c!
  [ emit-a ] literal output !  [ key-a ] literal input !
  ." Remote console on, for " pc$ pc# @ type cr ;
: remote: ( "address" -- )      \ name the PC, remember it, switch on
  parse-name 63 min dup pc# !  pc$ swap move
  pc$ pc# @ s" remote.txt" file-save drop  remote-on ;
: remote-forget ( -- )   remote-off  0 pc# !  s" remote.txt" file-delete drop ;

\ Removing these words while they are in use would stop Forth: the
\ markers before this file switch the remote console off first.
\ Game words that were loaded before this file (game.fs) get the PC's
\ controller through their  pad-extra .
entry rem-bits  :noname ( -- bits )   rem-on c@ if rem-poll rem-pad @ else 0 then ; drop
parse-name pad-extra find-name dup dup 0<>  char | parse name>int execute| rot and evaluate nip
equ pex
entry rem-out  :noname ( -- )   remote-off  pex ?dup if 0 swap ! then ; drop
pex 0<>  char | parse rem-bits pex !| rot and evaluate
: -remote ( -- )   rem-out -remote-words ;
\ The markers below this file: each one switches the remote console off
\ first ( : -x rem-out -x ; ).  Tools: they are not kept.
parse-name tools find-name 0=
char | parse : tools ( n -- ) drop ;  : tools-end ( name -- ) create ;| rot and evaluate
600 tools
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
: load-pc ( -- )
  pad 200 erase  s" remote.txt" pad file-load if exit then
  0 begin dup 63 < while dup pad + c@ bl > while 1+ repeat then
  dup pc# !  pad pc$ rot move ;
tools-end rem-tools
parse-name -remote-words find-name older wrap-all
load-pc
rem-nc nc-limit !
pc# @ 0<>                                \ (kept over -tools: pc# goes)
parse-name -tools find-name 0<>  char | parse -tools| rot and  evaluate   \ code.fs, the labels
char | parse remote-on| rot and  evaluate
