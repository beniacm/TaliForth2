\ wifi.fs - WiFi for the Neo6502 through an ESP32 running ESP-AT
\
\ The ESP32 board is plugged into the Neo6502's USB port (it needs the
\ Neo6502 firmware with USB serial support and ESP-AT with its command
\ port on UART0, at 115200 baud).  Load:  fload wifi.fs
\
\   wifi-init                     check the ESP32, station mode
\   s" ssid" s" password" wifi-join .     -1 = connected (ESP-AT
\                                 remembers it and reconnects at power-on)
\   wifi-state .  wifi-ip
\   s" http://example.com/" http-get .    prints the page
\ Files:  fetch life.fs   downloads from the file server and saves it under
\         the same name.  The server is this repository on GitHub, or your
\         PC running serve.py:  server: http://192.168.1.10:8000/  (kept in
\         server.txt);  files  lists what serve.py offers;  get <url>
\ The rarer words are in wifi-more.fs: wifi-scan, wifi-quit, wifi-forget,
\ ping, at:, esp-reset, wload, tcp-open, tcp-poll, tcp-close and telnet.
\
\ Loading it connects by itself: ESP-AT keeps the last network joined in
\ the ESP32's flash and reconnects at power-on.
\
\ Remove it again with:   -wifi

marker -wifi
decimal
\ The receiving words are in assembler (code.fs: with neo-min.fs an
\ overlay, taken out again at the end of this file), the rest is Forth
\ compiled with calls only (NC-LIMIT 0).  With neo-min.fs the words used
\ only in this file have no names once it is loaded ( entry  equ  bytes:
\ of code.fs), and wifi-init ... wifi-start are an overlay (wifi-up.fs).
parse-name tools find-name 0<>  char | parse overlay code| rot and  evaluate
parse-name code find-name 0=  char | parse fload code.fs| rot and  evaluate
\ (Text to evaluate is PARSEd: an interpreted S" would stay in the memory.
\ A file loaded from it may use the line: one command at the end then.)
nc-limit @ equ wifi-nc   0 nc-limit !

\ ---- Commands and answers: one buffer ------------------------------------
\ A command is built in it and sent before its answer comes in: the lines
\ received go to the same 256 bytes ( cmd0  forgets a line begun).
256 bytes: line   variable line#
2 bytes: cmd#
2 bytes: dl                     \ the deadline
256 bytes: rxbuf                \ bytes from the firmware, 256 at a time:
2 bytes: rxc                    \ byte by byte is slower than the ESP32
1 bytes: rxp                    \ sends (115200 baud, no flow control)
: cmd0 ( -- )   0 cmd# !  0 line# ! ;
routines
entry pc                                 \ A to the command, if there is room
  cmd# ldy  255 cpy.#  cc if,  line sta.y  cmd# inc  then,  rts
entry str                                \ ( c-addr u -- c-addr u' ) $24: c-addr,
  2 lda.zx  $24 sta.z  3 lda.zx  $25 sta.z    \ u' at most 255
  1 lda.zx  ne if,  $FF lda.#  0 sta.zx  then,  rts
entry str+                               \ the next byte at $24
  $24 inc.z  eq if, $25 inc.z then,  0 dec.zx  rts
end-routines
code +c ( c -- )   0 lda.zx  pc jsr  inx inx  end-code
code +cmd ( c-addr u -- )
  str jsr  begin,  0 lda.zx  ne while,  $24 lda.zi  pc jsr  str+ jsr  repeat,
  inx inx inx inx  end-code
: +d ( d -- )   base @ >r decimal  <# #s #> +cmd  r> base ! ;   \ also in HEX
: +n ( u -- )   0 +d ;
code +q ( c-addr u -- )         \ a quoted string, with \ before " , \
  34 lda.#  pc jsr  str jsr
  begin,  0 lda.zx  ne while,
    $24 lda.zi  34 cmp.#  ne if,  44 cmp.#  ne if,  92 cmp.#  then,  then,
    eq if,  92 lda.#  pc jsr  $24 lda.zi  then,
    pc jsr  str+ jsr
  repeat,
  inx inx inx inx  34 lda.#  pc jsr  end-code
: send-cmd ( -- )   line cmd# @ usb-type drop  13 usb-emit 10 usb-emit ;
: timeout! ( cs -- )   ticks drop + dl ! ;
code out-char ( c -- )          \ print received text on the console
  0 lda.zx  10 cmp.#  eq if,  inx inx  ' cr jmp  then,
  9 cmp.#  eq if,  32 lda.#  0 sta.zx  then,
  32 cmp.#  cc if,  inx inx  rts  then,    \ other control characters and
  127 cmp.#  cs if,  inx inx  rts  then,   \ bytes above 126: not printed
  ' emit jmp  end-code
variable data-sink   ' out-char data-sink !   \ ( c -- ) for data bytes
variable data-block  0 data-block !  \ ( addr u -- ) the same, faster; or 0
variable net-sink   0 net-sink !    \ ( c -- ) for the bytes of a connection
s" +HTTPCLIENT:" drop  equ s-http       \ (an interpreted S" stays where it
s" +IPD," drop  equ s-ipd                \ is, in the dictionary)

routines
entry pt   dex dex  $FF lda.#  0 sta.zx  1 sta.zx  rts        \ ( -- true )
entry pf   dex dex  0 stz.zx  1 stz.zx  rts                    \ ( -- false )
entry rxq                                \ C=1: a received byte is there
  rxc lda  rxc 1+ ora  eq if,
    dex dex dex dex  rxbuf >lo lda.#  2 sta.zx  rxbuf >hi lda.#  3 sta.zx
    0 stz.zx  1 lda.#  1 sta.zx  ' usb-read jsr
    0 lda.zx  rxc sta  1 lda.zx  rxc 1+ sta  inx inx  rxp stz
    rxc lda  rxc 1+ ora
  then,  clc  ne if, sec then,  rts
entry rxg                                \ A: the next one (Y changed, C kept)
  rxp ldy  rxbuf lda.y  rxp inc
  rxc ldy  eq if, rxc 1+ dec then,  rxc dec  rts
entry tmo                                \ C=1: the deadline has passed
  ' ticks jsr  sec  2 lda.zx  dl sbc  3 lda.zx  dl 1+ sbc
  inx inx inx inx  $80 eor.#  asl.a  rts
entry getc                               \ C=1 and A: a byte; C=0: too late
  begin,  rxq jsr  cs if, rxg jmp then,  tmo jsr  cs until,  clc rts
entry num                                \ ( -- u ) the digits at line+Y
  dex dex  0 stz.zx  1 stz.zx
  begin,  line lda.y  sec  48 sbc.#  10 cmp.#  cc while,
    pha  0 asl.zx  1 rol.zx  0 lda.zx  $24 sta.z  1 lda.zx  $25 sta.z
    0 asl.zx  1 rol.zx  0 asl.zx  1 rol.zx
    clc  0 lda.zx  $24 adc.z  0 sta.zx  1 lda.zx  $25 adc.z  1 sta.zx
    pla  clc  0 adc.zx  0 sta.zx  cs if, 1 inc.zx then,  iny
  repeat,  rts
entry pre                                \ Z=1: the line starts with the A
  tay                                    \ bytes at $24 (in the buffer: no
  begin,  dey  pl while,                 \ shorter line can match, as  ,
    $24 lda.ziy  line cmp.y  ne if, rts then,    \ and  : are not in them)
  repeat,  0 lda.#  rts
entry rx?f   rxq jsr  cs if, pt jmp then,  pf jmp       \ ( -- f )
entry tmo?f  tmo jsr  cs if, pt jmp then,  pf jmp       \ ( -- f )
entry wait-prompt                        \ ( cs -- f ) the > of CIPSEND
  ' timeout! jsr  begin,  getc jsr  cs while,  62 cmp.#  eq if, pt jmp then,
  repeat,  pf jmp
end-routines
entry raw  :noname ( n -- )      \ n data bytes to the data sink
  300 timeout!
  begin ?dup while
    rx?f 0= if tmo?f if drop exit then else
      rxc @ over min  rxbuf rxp c@ + over   ( n k addr k )
      data-block @ ?dup if execute
      else 0 ?do dup i + c@ data-sink @ execute loop drop then
      dup rxp c@ + rxp c!  dup negate rxc +!  -  300 timeout!
    then
  repeat ; drop
entry net-raw  :noname ( n -- )  \ (+IPD) to net-sink, when it is not 0
  net-sink @ ?dup 0= if raw exit then
  data-sink @ >r  data-block @ >r  data-sink !  0 data-block !
  raw  r> data-block !  r> data-sink ! ; drop
routines
entry tk                                 \ take A into the line; C=1: complete
  10 cmp.#  eq if, sec rts then,
  13 cmp.#  eq if, clc rts then,
  line# ldy  255 cpy.#  cc if, line sta.y  line# inc then,
  44 cmp.#  eq if,                       \ , after +HTTPCLIENT:<n>  data
    s-http >lo lda.#  $24 sta.z  s-http >hi lda.#  $25 sta.z  12 lda.#  pre jsr
    eq if,  12 ldy.#  num jsr  raw jsr  line# stz  then,  clc rts
  then,
  58 cmp.#  eq if,                       \ : after +IPD,<n>  data
    s-ipd >lo lda.#  $24 sta.z  s-ipd >hi lda.#  $25 sta.z  5 lda.#  pre jsr
    eq if,  5 ldy.#  num jsr  net-raw jsr  line# stz  then,
  then,  clc rts
end-routines
code get-line ( -- f )          \ the next line in line$; false: timeout
  line# stz
  begin,  getc jsr  cs while,  tk jsr  cs if, pt jmp then,  repeat,
  pf jsr  end-code
code poll-line ( -- f )         \ the same without waiting; call again
  begin,  rxq jsr  cs while,  rxg jsr  tk jsr  cs if, pt jmp then,  repeat,
  pf jsr  end-code
code rx-clear ( -- )   rxc stz  rxc 1+ stz  rxp stz  ' usb-clear jsr  end-code
: line$ ( -- c-addr u )   line line# @ ;
: is? ( c-addr u -- f )   line$ compare 0= ;

: print-line ( -- )
  line# @ if line$ 0 ?do dup i + c@ out-char loop drop cr then ;
: wf-quiet ( -- ) ;              \ ignore other lines
variable 'show   ' print-line 'show !     \ what to do with other lines

entry result?  :noname ( -- n )  \ 1 done, -1 failed, 0 neither
  s" OK" is? s" SEND OK" is? or if 1 exit then
  s" ERROR" is? s" FAIL" is? or s" SEND FAIL" is? or if -1 exit then 0 ; drop
: at-wait ( cs -- f )           \ wait up to cs/100 s for OK or ERROR
  timeout!
  begin get-line while
    result? ?dup if 0> exit then  'show @ execute
  repeat false ;
: at ( c-addr u -- f )   cmd0 +cmd send-cmd 300 at-wait ;
\ ---- Sending on a connection (the rest of TCP is in wifi-more.fs) --------


: tcp-send ( c-addr u -- f )
  cmd0 s" AT+CIPSEND=" +cmd dup +n send-cmd
  300 wait-prompt 0= if 2drop false exit then
  usb-type drop 500 at-wait ;

\ ---- Joining, the state, the start: wifi-up.fs -------------------------
\ With neo-min.fs they are an overlay: each of these words brings it in,
\ runs the word and takes it out again (not from a word in an overlay or
\ tools: those would be overwritten).  up: ( "name" -- ) makes a word that
\ runs its namesake there through up-in ( c-addr u -- ), only with
\ neo-min.fs (they need -tools).
parse-name tools find-name 0<>  char | parse : up-in s" overlay wifi-up" evaluate s" %wifi-up" find-name 0= if 2drop -tools 1 abort" No room for the WiFi words" then find-name name>int execute -tools ;| rot and evaluate
parse-name tools find-name 0<>  char | parse : up: create does> 3 - int>name name>string up-in ;| rot and evaluate
parse-name tools find-name 0<>             \ (PARSE and EVALUATE on one line)
char | parse up: wifi-init  up: wifi-join  up: wifi-state  up: wifi-wait  up: wifi-ip  up: wifi-start| rot and evaluate
wifi-nc nc-limit !
\ Downloads ( fetch  and the like, fetch.fs): now, or with neo-min.fs as an
\ overlay when they are used
parse-name tools find-name 0=  char | parse fload wifi-up.fs| rot and  evaluate
parse-name tools find-name 0=  char | parse fload fetch.fs| rot and  evaluate
parse-name tools find-name 0<>  char | parse -tools| rot and  evaluate
parse-name tools find-name 0<>  char | parse need wifi-up| rot and  evaluate   \ code.fs
wifi-start                               \ and the labels out; wifi-up.ovl made
