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
\ Compile calls instead of copying small words inline (NC-LIMIT 0): this
\ file then takes about 7 KB instead of 11 KB.  Restored at the end.
variable wifi-nc   nc-limit @ wifi-nc !   0 nc-limit !

\ ---- Commands -------------------------------------------------------------

create cmd 256 allot   variable cmd#
: cmd0 ( -- )   0 cmd# ! ;
: +c ( c -- )   cmd# @ 255 < if cmd cmd# @ + c!  1 cmd# +! else drop then ;
: +cmd ( c-addr u -- )   0 ?do dup i + c@ +c loop drop ;
: +d ( d -- )   <# #s #> +cmd ;
: +n ( u -- )   0 +d ;
: +q ( c-addr u -- )            \ a quoted string, with \ before " , \
  [char] " +c
  0 ?do dup i + c@
    dup [char] " = over [char] , = or over [char] \ = or
    if [char] \ +c then +c
  loop drop  [char] " +c ;
: send-cmd ( -- )   cmd cmd# @ usb-type drop  13 usb-emit 10 usb-emit ;

\ ---- Answers --------------------------------------------------------------

variable deadline
: timeout! ( cs -- )   ticks drop + deadline ! ;
: timeout? ( -- f )   ticks drop deadline @ - 0< 0= ;

\ Received bytes are read from the firmware 256 at a time: byte by byte
\ is slower than the ESP32 sends (115200 baud, no flow control).  The
\ receiving words are compiled with the usual inlining, for speed.
wifi-nc @ nc-limit !
create rxbuf 256 allot   variable rx#   variable rxp
: rx-clear ( -- )   0 rx# !  0 rxp !  usb-clear ;
: rx? ( -- f )                  \ a received byte waiting? (reads a block)
  rxp @ rx# @ < if true exit then
  rxbuf 256 usb-read rx# !  0 rxp !  rx# @ 0<> ;
: rx@ ( -- c )   rxbuf rxp @ + c@  1 rxp +! ;
: getc ( -- c true | false )
  begin rx? if rx@ true exit then timeout? until false ;

: out-char ( c -- )             \ print received text on the console
  dup 10 = if drop cr exit then
  dup 9 = if drop bl then
  dup bl < over 126 > or if drop exit then emit ;
variable data-sink   ' out-char data-sink !   \ ( c -- ) for data bytes
variable data-block  0 data-block !  \ ( addr u -- ) the same, faster; or 0

create line 256 allot   variable line#
: line$ ( -- c-addr u )   line line# @ ;
: is? ( c-addr u -- f )   line$ compare 0= ;
: starts? ( c-addr u -- f )
  dup line# @ > if 2drop false exit then line over compare 0= ;
: number@ ( c-addr u -- u )   0 0 2swap >number 2drop drop ;
: raw ( n -- )                  \ n data bytes to the data sink
  300 timeout!
  begin ?dup while
    rx? 0= if timeout? if exit then else
      rx# @ rxp @ - over min  rxbuf rxp @ + over   ( n k addr k )
      data-block @ ?dup if execute
      else 0 ?do dup i + c@ data-sink @ execute loop drop then
      dup rxp +!  -  300 timeout!
    then
  repeat ;
variable net-sink   0 net-sink !    \ ( c -- ) for the bytes of a connection
: net-raw ( n -- )              \ (+IPD) alone, when it is not 0: remote.fs
  net-sink @ ?dup 0= if raw exit then
  data-sink @ >r  data-block @ >r  data-sink !  0 data-block !
  raw  r> data-block !  r> data-sink ! ;
: header? ( c -- f )            \ a data header complete? then read the data
  dup [char] , = s" +HTTPCLIENT:" starts? and
  if drop line 12 + line# @ 13 - number@ raw true exit then
  [char] : = s" +IPD," starts? and
  if line 5 + line# @ 6 - number@ net-raw true exit then
  false ;
: take ( c -- f )               \ add a character; true: line$ complete
  dup 10 = if drop true exit then
  dup 13 = if drop false exit then
  line# @ 255 < if dup line line# @ + c!  1 line# +! then
  header? if 0 line# ! then false ;
: get-line ( -- f )             \ the next line in line$; false: timeout
  0 line# !  begin getc while take if true exit then repeat false ;
: poll-line ( -- f )            \ the same without waiting; call again
  begin rx? while rx@ take if true exit then repeat false ;

0 nc-limit !

: print-line ( -- )
  line# @ if line$ 0 ?do dup i + c@ out-char loop drop cr then ;
: quiet ( -- ) ;
variable 'show   ' print-line 'show !     \ what to do with other lines

: result? ( -- n )              \ 1 done, -1 failed, 0 neither
  s" OK" is? s" SEND OK" is? or if 1 exit then
  s" ERROR" is? s" FAIL" is? or s" SEND FAIL" is? or if -1 exit then 0 ;
: at-wait ( cs -- f )           \ wait up to cs/100 s for OK or ERROR
  timeout!
  begin get-line while
    result? ?dup if 0> exit then  'show @ execute
  repeat false ;
: wait-prompt ( cs -- f )       \ wait for the > of CIPSEND
  timeout! begin getc while [char] > = if true exit then repeat false ;
: at ( c-addr u -- f )   cmd0 +cmd send-cmd 300 at-wait ;
\ ---- WiFi -----------------------------------------------------------------

: wifi-init ( -- f )
  usb-serial? 0= if ." no USB serial adapter" cr false exit then
  rx-clear  ['] quiet 'show !
  s" ATE0" at drop  s" AT+CWMODE=1" at
  ['] print-line 'show !
  dup 0= if ." no answer from ESP-AT" cr then ;
: wifi-join ( c-addr1 u1 c-addr2 u2 -- f )   \ ssid password, remembered
  2>r cmd0 s" AT+CWJAP=" +cmd +q s" ," +cmd 2r> +q send-cmd 2500 at-wait
  dup if s" AT+CWAUTOCONN=1" at drop then ;
variable wstate
: state-line ( -- )
  s" +CWSTATE:" starts? if line 9 + c@ [char] 0 - wstate ! then ;
: wifi-state ( -- n )   \ 0 idle  1 no IP yet  2 connected  3 connecting  4 lost
  -1 wstate !  ['] state-line 'show !  s" AT+CWSTATE?" at drop
  ['] print-line 'show !  wstate @ ;
: wifi-wait ( seconds -- f )    \ wait until connected
  0 ?do wifi-state 2 = if unloop true exit then 1000 ms loop
  wifi-state 2 = ;
: wifi-ip ( -- )   s" AT+CIPSTA?" at drop ;
\ ---- HTTP -----------------------------------------------------------------

variable dl-p   0 dl-p !          \ not 0: ask for a piece of so many bytes
2variable dl-off                  \ (and one more) from here in the file
: http-get ( c-addr u -- f )    \ print the page; http:// or https://
  over 5 s" https" compare 0= if 2 else 1 then >r
  cmd0 s" AT+HTTPCLIENT=2,0," +cmd +q s" ,,," +cmd r> +n
  dl-p @ ?dup if
    s\" ,\"Range: bytes=" +cmd  dl-off 2@ 2dup +d  [char] - +c
    rot 0 d+ +d  [char] " +c
  then send-cmd  3000 at-wait ;

\ ---- Downloads ------------------------------------------------------------
\ A download goes into the free RAM above HERE.  FETCH and GET ask the
\ server for as much of the file as fits there, write that to fetch.tmp,
\ ask for the next piece and so on: a file may be larger than the free
\ memory.  fetch.tmp takes the file's name when all of it has come, so a
\ download that fails leaves the old file as it was.

variable dl-ptr   variable dl-end   variable dl-full
: dl-start ( -- addr )   here 512 + ;
: dl-top ( -- addr )            \ the end of the free RAM: below the tools
  s" tool0" find-name ?dup if name>int execute @ ?dup if exit then then
  here unused + ;               \ of neo-min.fs, when there are any
wifi-nc @ nc-limit !
: >dl ( c -- )
  dl-ptr @ dl-end @ u< if dl-ptr @ c!  1 dl-ptr +! else drop true dl-full ! then ;
: >dl-block ( addr u -- )
  dl-end @ dl-ptr @ - over u< if 2drop true dl-full ! exit then
  dl-ptr @ swap dup dl-ptr +! move ;
0 nc-limit !
: download ( c-addr u -- addr len f )   \ f: complete
  dl-start dl-ptr !  false dl-full !
  dl-p @ ?dup if dl-start + 1+ else dl-top 256 - then dl-end !
  ['] >dl data-sink !  ['] >dl-block data-block !  http-get
  ['] out-char data-sink !  0 data-block !
  dl-start dl-ptr @ over -  rot dl-full @ 0= and ;

\ The file is written through channel 4 (API group 3: open, write, close)
create f-api   3 c, 4 c,  0 c, 3 c, $21 c, $ff c,  $fe c, $ff c,
               3 c, 9 c,  0 c, $83 c, $81 c, $ff c,  $83 c, $fe c, $ff c,
               3 c, 5 c,  0 c, $ff c,  $fe c, $ff c,
: tmp$ ( -- c-addr u )   s" fetch.tmp" ;
: tmp-write ( addr u -- f )     \ f: not written
  tuck 4 f-api 8 + api  0<> >r  <> r> or ;
: pieces ( c-addr u -- f )      \ the file at this URL into fetch.tmp
  begin
    2dup download 0= if 2drop 2drop false exit then    ( url u addr len )
    dup dl-p @ u> >r  dl-p @ min
    dup 0 dl-off 2@ d+ 2dup dl-off 2!           \ 1 MB is the end: a server
    nip 15 > if r> drop 2drop 2drop false exit then   \ that sends no pieces
    tmp-write if r> drop 2drop false exit then
  r> 0= until  2drop true ;
: get-as ( c-addr1 u1 c-addr2 u2 -- f )   \ download URL 1 to file 2
  2>r  0 0 dl-off 2!
  dl-top dl-start - 258 -  dup 255 >
  if 16384 min dl-p !  tmp$ 3 4 f-api api 0= else drop false then
  if pieces  4 f-api 17 + api drop else 2drop false then  0 dl-p !
  dup if drop  2r@ file-delete drop  tmp$ 2r@ file-rename 0= then
  2r> 2drop
  dup if dl-off 2@ d. ." bytes saved" else tmp$ file-delete drop ." download failed" then
  cr ;
: url-name ( c-addr u -- c-addr' u' )   \ the part after the last /
  2dup begin dup while 2dup + 1- c@ [char] / <> while 1- repeat then
  nip /string ;
: get ( "url" -- )   parse-name 2dup url-name get-as drop ;

create server$ 128 allot   variable server#
: server! ( c-addr u -- )   99 min dup server# ! server$ swap move ;
: server: ( "url" -- )          \ set the file server, remember it
  parse-name server!  server$ server# @ s" server.txt" file-save drop ;
: server? ( -- )   server$ server# @ type cr ;
s" https://raw.githubusercontent.com/beniacm/TaliForth2/neo6502-neo-executable/examples/neo6502/"
server!
create urlbuf 200 allot
: load-server ( -- )            \ server.txt overrides the default
  urlbuf 200 erase  s" server.txt" urlbuf file-load if exit then
  0 begin dup 99 < while dup urlbuf + c@ bl > while 1+ repeat then
  ?dup if urlbuf swap server! then ;
load-server
: server+ ( c-addr u -- c-addr' u' )     \ the server URL followed by a name
  server$ urlbuf server# @ move
  urlbuf server# @ + swap dup >r move  urlbuf server# @ r> + ;
: files ( -- )   s" " server+ http-get drop ;
: fetch ( "name" -- )   parse-name 2dup 2>r server+ 2r> get-as drop ;

\ ---- Sending on a connection (the rest of TCP is in wifi-more.fs) --------

: tcp-send ( c-addr u -- f )
  cmd0 s" AT+CIPSEND=" +cmd dup +n send-cmd
  300 wait-prompt 0= if 2drop false exit then
  usb-type drop 500 at-wait ;

\ ---- Start ----------------------------------------------------------------

: wifi-start ( -- )
  wifi-init 0= if exit then
  10 wifi-wait if ." WiFi connected" cr wifi-ip exit then
  ." Not connected. Join a network with:" cr
  s\" s\" name\" s\" password\" wifi-join ." type cr ;
wifi-nc @ nc-limit !
wifi-start
