\ help.fs - help for the words, read from the storage: no PC, no network.
\     help                  this text and the topics
\     help dup              the entry of a word: stack effect, what it
\                           does, where it comes from (all entries of
\                           that name: a word can be in more than one file)
\     help topic game       the words of a topic (a file, or kernel, neo)
\     help apropos sound    the words whose names have that text in them
\ The entries are in help.txt, found through help.idx (24 bytes a word,
\ sorted): mkhelp.py makes both on the PC from Tali's glossary and the
\ comments of the .fs files.  New ones:  fetch help.txt  fetch help.idx
\ An overlay: it is in memory only while it prints.  Any key goes on
\ when the screen is full, q stops.  Not while the editor is open.
decimal
nc-limit @  0 nc-limit !               \ calls, not copies: smaller
3 4 api: h-open ( c-addr u mode ch -- ior )   0 b, 3 b, 1 s, ;in ior, ;api
3 5 api: h-close ( ch -- ior )   0 b, ;in ior, ;api
3 6 api: h-seek ( d ch -- ior )   0 b, 1 d, ;in ior, ;api
3 8 api: h-read ( addr u ch -- u' ior )   0 b, 3 w, 1 w, ;in 3 w, ior, ;api
5 constant h-tx   6 constant h-ix        \ the file channels
create h-rec 24 allot   create h-key 18 allot   create h-word 41 allot
create h-prev 18 allot
create h-buf 480 allot   variable h-n   variable h-wn   variable h-col
variable h-row   variable h-stop   variable h-w   variable h-h   variable h-kn
: h-shut ( -- )   h-ix h-close drop  h-tx h-close drop ;
: h-files ( -- f )                       \ both open: true
  h-shut  s" help.idx" file-stat >r 2drop r> if drop false exit then
  24 / h-n !
  s" help.idx" 0 h-ix h-open  s" help.txt" 0 h-tx h-open  or 0= ;
: h-rec@ ( i -- )   24 um* h-ix h-seek drop  h-rec 24 h-ix h-read 2drop ;
\ Output: words wrapped at the screen's width, a pause when it is full
: h-nl ( -- )
  cr  0 h-col !  1 h-row +!
  h-row @ h-h @ 2 - < if exit then
  ." -- more: any key, q stops --"  key  [char] q = h-stop !  cr  0 h-row ! ;
: h-flush ( -- )                         \ the word that waits
  h-wn @ 0= if exit then
  h-col @ if h-col @ h-wn @ + h-w @ 1- < 0= if h-nl then then
  h-stop @ if 0 h-wn ! exit then
  h-word h-wn @ type  h-wn @ h-col +!  0 h-wn ! ;
: h-c ( c -- )
  dup 10 = if drop h-flush h-nl exit then
  dup bl = if drop h-flush
    h-col @ if h-col @ h-w @ 1- < if space 1 h-col +! then then exit then
  h-wn @ 40 = if h-flush then  h-word h-wn @ + c!  1 h-wn +! ;
: h-out ( c-addr u -- )
  0 ?do h-stop @ if unloop drop exit then  dup i + c@ h-c loop drop ;
: h-start ( -- )
  screen-size h-h ! h-w !  0 h-col ! 0 h-row ! 0 h-wn ! false h-stop ! ;
\ An entry: from the record in h-rec
: h-entry ( -- )
  h-rec 19 + @  h-rec 21 + c@  h-tx h-seek drop
  h-rec 22 + @
  begin dup 0> h-stop @ 0= and while
    h-buf over 480 min h-tx h-read drop  dup 0= if 2drop exit then
    h-buf over h-out  -
  repeat drop  h-flush ;
: h-name ( -- c-addr u )                 \ the record's name
  h-rec 18  begin dup while 2dup + 1- c@ 0= while 1- repeat then ;
: h-key! ( c-addr u -- )   h-key 18 erase  18 min dup h-kn !  h-key swap move ;
: h-first ( -- i )                       \ the first record not below the key
  0 h-n @  begin 2dup < while
    2dup + 2/ dup h-rec@  h-rec 18 h-key 18 compare 0< if
      1+ rot drop swap else nip then
  repeat drop ;
: h-topics ( -- c-addr u )
  s" kernel neo neo-min con80 layers game sound art wifi remote fetch edit see opt image new save-app app help neo-more wifi-more hires app-basic update locate debug struct store code " ;
: h-next ( c-addr u -- c-addr' u' )      \ past the next space
  begin dup while over c@ bl <> while 1 /string repeat 1 /string then ;
: h-len ( c-addr u -- n )                \ up to the next space
  dup >r 0 ?do dup i + c@ bl = if drop i unloop r> drop exit then loop
  drop r> ;
: h-topic ( n -- c-addr u )              \ the name of topic n
  >r h-topics r> 0 ?do h-next loop  over swap h-len ;
: h-topic# ( c-addr u -- n | -1 )
  29 0 do 2dup i h-topic compare 0= if 2drop i unloop exit then loop 2drop -1 ;
: h-loaded ( -- )                        \ a word of a file that is not in
                                         \ memory now (overlays: 10-18, 22-26)
  h-rec 18 + c@ dup 2 < over 21 > or swap 10 19 within or if exit then
  h-name find-name if exit then  s" (Not in memory now.)" h-out h-flush h-nl ;
: h-word! ( c-addr u -- )                \ lower case, as the index has it
  dup >r h-key! r> 0 ?do h-key i + c@ dup [char] A [char] Z 1+ within
    if 32 + then h-key i + c! loop ;
: h-show ( c-addr u -- )
  2dup h-word! 2drop  h-first  0 swap
  begin dup h-n @ < h-stop @ 0= and while
    dup h-rec@  h-rec 18 h-key 18 compare 0= while
    swap 1+ swap  h-entry h-loaded h-nl  1+
  repeat then drop
  0= if s" No help for " h-out h-key h-kn @ h-out h-flush h-nl then ;
: h-list ( xt -- )                       \ the names of the records for
  >r 0  h-prev 18 erase                  \ which xt says true, once each
  begin dup h-n @ < h-stop @ 0= and while
    dup 20 mod 0= if dup 24 um* h-ix h-seek drop  h-buf 480 h-ix h-read 2drop then
    h-buf over 20 mod 24 * + h-rec 24 move
    r@ execute if h-rec 18 h-prev 18 compare if
      h-name h-out bl h-c  h-rec h-prev 18 move then then  1+
  repeat drop r> drop h-flush h-nl ;
variable h-t
: h-in-topic ( -- f )   h-rec 18 + c@ h-t @ = ;
: h-has ( -- f )   h-name h-key h-kn @ search nip nip ;
: h-about ( -- )
  s" help name: a word. help topic name: the words of a topic. " h-out
  s" help apropos text: the words whose names have the text. " h-out
  s" Topics:" h-out h-flush h-nl
  29 0 do i h-topic h-out bl h-c loop h-flush h-nl ;
: help ( "name" | "topic name" | "apropos text" | -- )
  h-start  h-files 0= if h-shut
    ." No help.txt and help.idx here:  fetch help.txt  fetch help.idx" cr exit then
  parse-name  dup 0= if 2drop h-about h-shut exit then
  2dup s" topic" compare 0= if 2drop parse-name h-topic# dup 0< if drop
      s" No such topic" h-out h-flush h-nl else
      h-t !  0 h-wn !  ['] h-in-topic h-list then  h-shut exit then
  2dup s" apropos" compare 0= if 2drop parse-name h-word!
      ['] h-has h-list  h-shut exit then
  h-show h-shut ;
nc-limit !
