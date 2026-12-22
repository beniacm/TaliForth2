\ fetch.fs - downloads for wifi.fs: files from a web server to the storage.
\     fetch name.fs           from the file server, saved under that name
\     files                   what the server has
\     server: http://pc:8000/      the file server (pc: its name or address)
\     get http://host/dir/name               any URL, saved as name
\     s" url" s" name" get-as .              the same, as a word
\ wifi.fs loads this file itself when there are no overlays (neo-more.fs).
\ With neo-min.fs it is an overlay instead (  overlay fetch  once makes
\ fetch.ovl ): then  fetch name  brings it in and takes it out again,
\ and 3 KB stay free.  For the other words:  overlay fetch  first.
\ A file that is loaded as an overlay has no marker and no tools of its own.

decimal
variable fetch-nc   nc-limit @ fetch-nc !   0 nc-limit !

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
fetch-nc @ nc-limit !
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
  load-server  server$ urlbuf server# @ move
  urlbuf server# @ + swap dup >r move  urlbuf server# @ r> + ;
: files ( -- )   s" " server+ http-get drop ;
: fetch ( "name" -- )   parse-name 2dup 2>r server+ 2r> get-as drop ;
fetch-nc @ nc-limit !
