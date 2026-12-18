\ wifi-more.fs - the rarer WiFi words, for after wifi.fs:
\   fload wifi.fs  fload wifi-more.fs
\   wifi-scan  wifi-quit  wifi-forget (no reconnecting at power-on)
\   s" example.com" ping
\   at: AT+GMR                    any AT command, prints the answer
\   esp-reset                     restart the ESP32 (RTS line)
\   wload life.fs                 downloads a Forth file and compiles it,
\                                 unsaved
\   s" host" 23 telnet            a terminal; Esc leaves
\ TCP:  s" host" port tcp-open .  s" data" tcp-send .  100 tcp-poll
\       tcp-close   (received data is printed, or see data-sink)
\ While the remote console (remote.fs) is on, the ESP32's one connection is
\ taken: telnet and tcp-open do not work then; wload does.
\ Remove with -wifi-more.

marker -wifi-more
\ wload uses the download words: with overlays (neo-min.fs) they are not
\ in memory to stay, so they are compiled here, with these words
s" -tools" 2dup find-name 0<> and  evaluate
s" download" find-name 0=  s" fload fetch.fs" rot and  evaluate
decimal
variable wm-nc   nc-limit @ wm-nc !   0 nc-limit !       \ small code

: at: ( "command" -- )          \ e.g.  at: AT+CWLAP
  0 parse cmd0 +cmd send-cmd 1500 at-wait
  if ." OK" else ." failed" then cr ;

: wifi-forget ( -- )            \ no reconnecting at power-on
  s" AT+CWAUTOCONN=0" at drop  s" AT+CWQAP" at drop ;
: wifi-quit ( -- )   s" AT+CWQAP" at drop ;
: wifi-scan ( -- )   s" AT+CWLAP" cmd0 +cmd send-cmd 1500 at-wait drop ;
: ping ( c-addr u -- )   cmd0 s" AT+PING=" +cmd +q send-cmd 1500 at-wait drop ;

: esp-reset ( -- )              \ RTS resets the ESP32; wait for ready
  2 usb-lines drop 5 ms 0 usb-lines drop
  300 timeout! begin get-line while s" ready" is? if exit then repeat ;

\ wload: download a Forth source file and compile it, without saving it.
\ The text is moved to the top of free memory, and compiled line by line
\ while the dictionary grows towards it.
variable wl-ptr   variable wl-left   variable wloading
: line-len ( addr u -- n )      \ the characters before the first LF
  dup >r 0 ?do dup i + c@ 10 = if drop i unloop r> drop exit then loop
  drop r> ;
: wl-line ( -- addr n )         \ the next line, without CR LF
  wl-ptr @ dup wl-left @ line-len           ( addr n )
  dup 1+ wl-left @ min  dup wl-ptr +!  negate wl-left +!
  dup if 2dup + 1- c@ 13 = if 1- then then ;
: evaluate-lines ( addr u -- )
  wl-left ! wl-ptr !
  begin wl-left @ while
    wl-line  here 512 + 2 pick u< 0= if 2drop ." wload: out of memory" cr exit then
    evaluate
  repeat ;
: wload ( "name" -- )           \ a file on the server, or a URL
  source-id 0= if false wloading ! then       \ an earlier one may have failed
  parse-name  wloading @ if 2drop ." wload: can't be nested" cr exit then
  2dup s" ://" search nip nip 0= if server+ then
  download 0= if 2drop ." download failed" cr exit then
  dup >r dl-end @ over - dup >r swap move   \ to the top of free memory
  true wloading !  r> r> evaluate-lines  false wloading ! ;

\ ---- TCP ------------------------------------------------------------------

: tcp-open ( c-addr u port -- f )
  >r cmd0 s" AT+CIPSTART=" +cmd s" TCP" +q s" ," +cmd +q
  s" ," +cmd r> +n send-cmd 1500 at-wait ;
: tcp-poll ( cs -- )            \ take in what arrives for cs/100 s
  timeout! begin get-line while 'show @ execute repeat ;
: tcp-close ( -- )   s" AT+CIPCLOSE" at drop ;

: key>tcp ( c -- )                \ send a key; Enter as CR LF
  dup 13 = if pad c! 10 pad 1+ c! pad 2 else pad c! pad 1 then
  tcp-send drop ;
variable closed
: watch-line ( -- )   s" CLOSED" is? if true closed ! then ;
: telnet ( c-addr u port -- )   \ a terminal on a TCP connection
  s" AT+CIPMODE=0" at drop  tcp-open 0= if ." can't connect" cr exit then
  ." connected, Esc leaves" cr
  false closed !  ['] watch-line 'show !  0 line# !
  begin
    poll-line if watch-line 0 line# ! then
    key? if key dup 27 = if drop tcp-close true closed ! else key>tcp then then
  closed @ until
  ['] print-line 'show !  cr ." closed" cr ;


wm-nc @ nc-limit !
cr .( More WiFi words loaded; remove with -wifi-more) cr
