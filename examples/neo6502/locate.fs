\ locate.fs - where a word is defined and where it is used, read from the
\ .fs files on the storage (the current directory):
\     locate name     the lines that define it ( : name  variable name
\                     create name  constant name  value name  opt: name
\                     and any other defining word that ends in a colon)
\     where name      the lines that use it (comments left out)
\ Each line is shown with its file and number; a key 1-9 then opens the
\ editor at that line (typed at the console: the word  edit  is added to
\ the line for you), any other key does not.  In the editor Esc L does
\ locate  for the word under the cursor.
\ An overlay (locate.ovl, and where.ovl from where.fs): in memory only
\ while it runs.  It needs about 1.5 KB free memory above HERE for its
\ buffers.  A name is matched as written in the files (lower case).
decimal
variable loc-nc   nc-limit @ loc-nc !   0 nc-limit !   \ small code
3  4 api: l-open ( c-addr u mode ch -- ior )   0 b, 3 b, 1 s, ;in ior, ;api
3  5 api: l-close ( ch -- ior )   0 b, ;in ior, ;api
3  8 api: l-read ( addr u ch -- u' ior )   0 b, 3 w, 1 w, ;in 3 w, ior, ;api
3 17 api: l-dopen ( c-addr u -- ior )   0 s, ;in ior, ;api
3 18 api: l-dread ( buf -- d attr ior )   0 w, ;in 2 d, 6 b, ior, ;api
3 19 api: l-dclose ( -- ior )   ;in ior, ;api
7 constant l-ch                          \ the file channel (as the editor)
create l-name 34 allot                   \ the name looked for, counted
variable l-defs                          \ true: locate, false: where
variable l-files   variable l-hits   variable l-line#   variable l-row
variable l-pos   variable l-len   variable l-stop
create l-fn 32 allot                     \ the file's name, counted
\ The work memory, above HERE (not kept): the hits, the buffer
: l-mem ( -- a )   here 512 + ;
: l-hit ( i -- a )   34 * l-mem + ;      \ 9 hits: line, name
: l-buf ( -- a )   l-mem 320 + ;         \ 1024 bytes of the file
1024 constant l-bsize

\ ---- l-scan: the first c in a text, 65C02 code (13 cycles a byte, where
\ SEARCH takes about 130): addr' is addr+u when there is none ------------
create l-sc
hex
B5 c, 00 c,  8D c, 0 ,  8D c, 0 ,        \ lda 0,x  sta cmp1+1  sta cmp2+1
B5 c, 04 c,  8D c, 0 ,  8D c, 0 ,        \ lda 4,x  sta ld1+1  sta ld2+1
B5 c, 05 c,  8D c, 0 ,  8D c, 0 ,        \ lda 5,x  sta ld1+2  sta ld2+2
B5 c, 03 c,  8D c, 0 ,  A0 c, 00 c,      \ lda 3,x  sta pages  ldy #0
AD c, 0 ,  F0 c, 15 c,                   \ outer: lda pages  beq last
B9 c, 0 ,  C9 c, 00 c,  F0 c, 21 c,      \ page: ld1: lda abs,y  cmp #c  beq found
C8 c,  D0 c, F6 c,                       \ iny  bne page
EE c, 0 ,  EE c, 0 ,  CE c, 0 ,  80 c, E6 c,   \ next page, pages-1, bra outer
B5 c, 02 c,  F0 c, 0F c,  8D c, 0 ,      \ last: lda 2,x  beq found  sta cpy+1
B9 c, 0 ,  C9 c, 00 c,  F0 c, 05 c,      \ l2: ld2: lda abs,y  cmp #c  beq found
C8 c,  C0 c, 00 c,  D0 c, F4 c,          \ iny  cpy #rest  bne l2
98 c, 18 c,  6D c, 0 ,  95 c, 00 c,      \ found: tya clc adc ld1+1 sta 0,x
AD c, 0 ,  69 c, 00 c,  95 c, 01 c,  60 c,  00 c,   \ lda ld1+2 adc #0 sta 1,x rts; pages
: l-at ( to site -- )   l-sc + swap l-sc + swap ! ;
28 03 l-at  44 06 l-at  25 0B l-at  41 0E l-at  26 13 l-at  42 16 l-at
5B 1B l-at  5B 20 l-at  26 2F l-at  42 32 l-at  5B 35 l-at  49 3E l-at
25 4F l-at  26 54 l-at
decimal
: l-scan ( addr u c -- addr u addr' )   l-sc execute ;
: l-find ( a u -- f )                    \ the name is in a u
  over + >r
  begin  r@ over - l-name 1+ c@ l-scan nip nip
    dup l-name c@ + r@ 1+ u<
  while  dup l-name c@ l-name count compare 0= if r> 2drop true exit then  1+
  repeat  r> 2drop false ;
: l-lower ( c-addr u -- )
  bounds ?do i c@ dup [char] A [char] Z 1+ within if 32 + i c! else drop then
  loop ;

\ ---- The .fs files of the directory ---------------------------------------
: l-fs? ( c-addr u -- f )
  dup 3 > if + 3 - 3 s" .fs" compare 0= else 2drop false then ;
defer l-file
: l-dir ( -- )                           \ l-file for each .fs file
  0 l-files !  s" ." l-dopen drop
  begin 31 l-fn c!  l-fn l-dread >r 2drop drop r> 0=  l-stop @ 0= and while
    l-fn count l-fs? if 1 l-files +!  l-file then
  repeat l-dclose drop ;

\ ---- Pass 1: is the name in the file at all (fast: SEARCH) ----------------
: l-in? ( -- f )                         \ the open file has the name
  0 >r
  begin l-buf r@ +  l-bsize r@ -  l-ch l-read drop  ?dup while
    r> +  l-buf over l-find if drop true exit then
    dup 31 min tuck - l-buf + l-buf 2 pick move  >r
  repeat r> drop false ;

\ ---- Pass 2: line by line ---------------------------------------------------
: l-rest ( -- a u )   l-buf l-pos @ +  l-len @ l-pos @ - ;
: l-fill ( -- )
  l-rest >r l-buf r@ move  r> l-len !  0 l-pos !
  l-buf l-len @ +  l-bsize l-len @ -  l-ch l-read drop  l-len +! ;
: l-eol ( -- a u true | false )          \ a whole line in the buffer
  l-rest 10 l-scan >r  2dup + r@ = if r> drop 2drop false exit then
  drop r> over -  dup 1+ l-pos +!  true ;
: l-next ( -- a u true | false )         \ the next line, without CR LF
  l-eol 0= if l-fill l-eol 0= if
    l-rest dup 0= if 2drop false exit then  l-len @ l-pos !
  then then
  1 l-line# +!  dup if 2dup + 1- c@ 13 = if 1- then then  true ;
: l-bl? ( c -- f )   bl 1+ < ;
: l-whole? ( a u p -- f )                \ the name at p is a word
  dup if >r over r@ + 1- c@ l-bl? 0= if r> 2drop drop false exit then r>
  then  l-name c@ +  tuck > if + c@ l-bl? else 2drop true then ;
: l-cmt? ( a p -- f )                    \ after a \ comment
  0 ?do dup i + c@ [char] \ = if
      i if dup i + 1- c@ l-bl? else true then
      over i + 1+ c@ l-bl? and if drop true unloop exit then
  then loop drop false ;
: l-defl ( -- c-addr u )
  s"  variable constant create value defer 2variable 2constant 2value marker " ;
create l-tok 12 allot
: l-definer ( c-addr u -- f )            \ a defining word
  dup 0= if 2drop false exit then
  2dup + 1- c@ [char] : = if 2drop true exit then
  dup 9 > if 2drop false exit then
  bl l-tok c!  tuck l-tok 1+ swap move  1+ bl over l-tok + c!
  l-defl rot l-tok swap 1+ search nip nip ;
: l-prev ( a p -- c-addr u )             \ the word before p
  begin dup while 2dup + 1- c@ l-bl? while 1- repeat then
  dup >r begin dup while 2dup + 1- c@ l-bl? 0= while 1- repeat then
  r> over - >r + r> ;
: l-def? ( a p -- f )   l-prev l-definer ;

\ ---- Showing a hit ------------------------------------------------------------
: l-cr ( -- )
  cr 1 l-row +!  l-row @ screen-size nip 2 - < if exit then
  ." -- more: any key, q stops --" key [char] q = l-stop !  cr 0 l-row ! ;
: l-show ( a u -- )
  l-hits @ 9 < if
    l-line# @ l-hits @ l-hit !
    l-fn l-hits @ l-hit 2 + 32 move
    l-hits @ 1+ 0 <# # #> type ." ) "
  else ."    " then  1 l-hits +!
  l-fn count type space l-line# @ 0 u.r ." : "
  >r  screen-size drop l-fn c@ - 14 - 10 max r> min  type  l-cr ;
: l-match? ( a u -- f )                  \ this line is a hit
  2dup l-find 0= if 2drop false exit then
  2dup l-name count search 0= if 2drop 2drop false exit then
  begin                                  ( a u a' u' )
    drop 2 pick -                        ( a u p )
    >r over r@ l-cmt? if r> drop 2drop false exit then
    2dup r@ l-whole? if
      over r@ l-def? l-defs @ = if r> drop 2drop true exit then then
    r> 1+  >r over r@ + over r@ - l-name count search
    r> drop
  0= until 2drop 2drop false ;
:noname ( -- )                          \ the hits of file l-fn
  l-fn count 0 l-ch l-open if exit then
  l-in?  l-ch l-close drop  0= if exit then
  l-fn count 0 l-ch l-open if exit then
  0 l-pos !  0 l-len !  0 l-line# !
  begin l-stop @ 0= while l-next while
    2dup l-match? if l-show else 2drop then
  repeat then  l-ch l-close drop ; is l-file

\ ---- Opening the editor there ----------------------------------------------
' source 7 + c@ $A5 =  ' source 8 + c@ and constant l-ciblen  \ (0: not known)
: l-edit ( i -- )                        \ edit  is put after the typed line
  l-hit  dup 2 + count work!  @ 1- work-line !
  l-ciblen 0= source-id or if ." Type  edit  to open it" cr exit then
  source dup 6 + 255 > if 2drop ." Type  edit  to open it" cr exit then
  + s"  edit" rot swap move  5 l-ciblen +! ;
: l-ask ( -- )
  l-hits @ 0= l-stop @ or if exit then
  ." 1-" l-hits @ 9 min 0 u.r ." : open it in the editor, other key: no"
  key [char] 1 - dup l-hits @ 9 min u< if cr l-edit else drop cr then ;

: l-run ( c-addr u -- )
  dup 0= if 2drop ." locate name, where name" cr exit then
  room 1900 < if 2drop ." Not enough memory" cr exit then
  31 min dup l-name c!  l-name 1+ swap move  l-name count l-lower
  cr  0 l-hits !  0 l-row !  false l-stop !  l-dir
  l-hits @ 0= if l-defs @ if ." Not defined in the .fs files here: "
    else ." Not used in the .fs files here: " then l-name count type cr then
  l-hits @ 9 > if l-hits @ 0 u.r ."  lines; the first 9 have numbers" cr then
  l-ask ;
: locate ( "name" -- )   true l-defs !  parse-name l-run ;
: where ( "name" -- )   false l-defs !  parse-name l-run ;
loc-nc @ nc-limit !
