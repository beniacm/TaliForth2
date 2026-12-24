\ tsuite.fs - runs Tali's own test suite (the repository's tests/) on a
\ plain kernel, for neotest.py: it is the start-up file (autoexec.fs) of a
\ storage that has the kernel and suite.txt (tester.fs and the test files,
\ as tests/talitest.py puts them together).  The keys come from suite.txt,
\ all that is printed goes to suite.out and not to the screen, and
\ suite.ok is written at the end.  Only kernel words are used here.
decimal
assembler-wordlist >order
: api: ( group fn "name" -- )   create swap c, c,  does> api ;
: b, ( n -- )   c, ;   : w, ( n -- )   $80 + c, ;   : s, ( n -- )   $20 + c, ;
: ior, ( -- )   $fe c, ;   : ;in ( -- )   $ff c, ;   : ;api ( -- )   $ff c, ;
3 4 api: ts-open ( c-addr u mode ch -- ior )   0 b, 3 b, 1 s, ;in ior, ;api
3 5 api: ts-close ( ch -- ior )   0 b, ;in ior, ;api
3 8 api: ts-read ( addr u ch -- u' ior )   0 b, 3 w, 1 w, ;in 3 w, ior, ;api
3 9 api: ts-write ( addr u ch -- u' ior )   0 b, 3 w, 1 w, ;in 3 w, ior, ;api

\ ---- The output: to suite.out (channel 6), before each key is read -------
create ts-ob 128 allot   variable ts-o#   0 ts-o# !
: ts-flush ( -- )   ts-ob ts-o# @ 6 ts-write 2drop  0 ts-o# ! ;
: ts-put ( c -- )   ts-ob ts-o# @ + c!  1 ts-o# +!  ts-o# @ 128 = if ts-flush then ;
\ The output word gets the character in A and keeps A, Y and $21-$28.
: ts-emit-a
  [ dex dex  0 sta.zx  1 stz.zx  pha phy
    $21 lda.z pha  $22 lda.z pha  $23 lda.z pha  $24 lda.z pha
    $25 lda.z pha  $26 lda.z pha  $27 lda.z pha  $28 lda.z pha ]
  ts-put
  [ pla $28 sta.z  pla $27 sta.z  pla $26 sta.z  pla $25 sta.z
    pla $24 sta.z  pla $23 sta.z  pla $22 sta.z  pla $21 sta.z
    ply pla ] ;

\ ---- The keys: from suite.txt (channel 5), opened at the first key -------
create ts-ib 256 allot   variable ts-a   variable ts-i#   0 ts-i# !
variable ts-open?   0 ts-open? !
variable ts-in   input @ ts-in !   variable ts-out   output @ ts-out !
here  ts-in jmp.i  constant >ts-in
: ts-kbd ( -- c )   [ >ts-in jsr  dex dex  0 sta.zx  1 stz.zx ] ;
: ts-end ( -- )                          \ all read: the files closed
  ts-flush  6 ts-close drop  5 ts-close drop
  ts-in @ input !  ts-out @ output !
  here 0 s" suite.ok" file-save drop ;
: ts-key ( -- c )
  ts-open? @ 0= if  s" suite.txt" 0 5 ts-open drop
    s" suite.out" 3 6 ts-open drop  true ts-open? !  then
  ts-o# @ if ts-flush then                \ all up to a hang is in the file
  ts-i# @ 0= if  ts-ib 256 5 ts-read  if drop 0 then
    dup 0= if drop ts-end ts-kbd exit then  ts-i# !  ts-ib ts-a !  then
  ts-a @ c@  1 ts-a +!  -1 ts-i# +! ;
\ Forth calls the input word for a key, which it wants in A, with Y and
\ $21-$28 kept.
: ts-key-a
  [ phy
    $21 lda.z pha  $22 lda.z pha  $23 lda.z pha  $24 lda.z pha
    $25 lda.z pha  $26 lda.z pha  $27 lda.z pha  $28 lda.z pha ]
  ts-key
  [ pla $28 sta.z  pla $27 sta.z  pla $26 sta.z  pla $25 sta.z
    pla $24 sta.z  pla $23 sta.z  pla $22 sta.z  pla $21 sta.z
    0 lda.zx  inx inx  ply ] ;
previous
' ts-emit-a output !  ' ts-key-a input !
