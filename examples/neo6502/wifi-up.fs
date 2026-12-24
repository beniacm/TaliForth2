\ wifi-up.fs - the WiFi words used once or rarely, for wifi.fs:
\   wifi-init                     check the ESP32, station mode
\   s" ssid" s" password" wifi-join .     -1 = connected (ESP-AT
\                                 remembers it and reconnects at power-on)
\   wifi-state .                  0 idle, 1 no IP yet, 2 connected,
\                                 3 connecting, 4 lost
\   10 wifi-wait .                wait up to 10 s until connected
\   wifi-ip                       show the IP address
\   wifi-start                    all that, as when wifi.fs is loaded
\ With neo-min.fs this file is an overlay (wifi-up.ovl, made by wifi.fs):
\ each of these words in wifi.fs brings it in, runs the word in it and
\ takes it out again, so they cost no memory between their uses.
\ Without neo-min.fs wifi.fs loads this file and it stays.
decimal
variable %wup-nc   nc-limit @ %wup-nc !   0 nc-limit !
: %wifi-up ( -- ) ;                    \ (the WiFi words are in)

: wifi-init ( -- f )
  usb-serial? 0= if ." no USB serial adapter" cr false exit then
  rx-clear  ['] wf-quiet 'show !
  s" ATE0" at drop  s" AT+CWMODE=1" at
  ['] print-line 'show !
  dup 0= if ." no answer from ESP-AT" cr then ;
: wifi-join ( c-addr1 u1 c-addr2 u2 -- f )   \ ssid password, remembered
  2>r cmd0 s" AT+CWJAP=" +cmd +q s" ," +cmd 2r> +q send-cmd 2500 at-wait
  dup if s" AT+CWAUTOCONN=1" at drop then ;
variable wstate
: state-line ( -- )
  line$ 9 min s" +CWSTATE:" compare 0= if line$ drop 9 + c@ [char] 0 - wstate ! then ;
: wifi-state ( -- n )   \ 0 idle  1 no IP yet  2 connected  3 connecting  4 lost
  -1 wstate !  ['] state-line 'show !  s" AT+CWSTATE?" at drop
  ['] print-line 'show !  wstate @ ;
: wifi-wait ( seconds -- f )    \ wait until connected
  0 ?do wifi-state 2 = if unloop true exit then 1000 ms loop
  wifi-state 2 = ;
: wifi-ip ( -- )   s" AT+CIPSTA?" at drop ;
: wifi-start ( -- )
  wifi-init 0= if exit then
  10 wifi-wait if ." WiFi connected" cr wifi-ip exit then
  ." Not connected. Join a network with:" cr
  s\" s\" name\" s\" password\" wifi-join ." type cr ;
%wup-nc @ nc-limit !
