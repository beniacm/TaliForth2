\ tlib.fs - the words of the test runner (tests/run.sh, neotest.py); not
\ a part of the system.  Load it after the dev start-up (needs neo-min.fs, con80.fs):
\     log{ ... s" name" }log   what is printed in between, saved as name
\     s" name" snap            the 80 x 60 screen: the characters, the
\                              colours, then the cursor's column and row
\     s" name" mark            an empty file name.ok: a step is done
\     kf                       the keys come from k00.txt k01.txt ..., then
\                              from the keyboard again; in them the bytes
\                              255 name 255  take a snap there
\     f-off                    the keys from the keyboard (before  edit )
\     t{ ... }t                the 65C02 cycles and microseconds between
\ Each of log, snap and mark ends with the file name.ok, written after
\ the file itself, so the PC reads a whole file.
marker -tlib
decimal
unused constant t-free                   \ free before this file
assembler-wordlist >order

\ ---- Names: a file name with .ok after it ----------------------------------
create nbuf 40 allot   variable nb#
: n0 ( -- )   0 nb# ! ;
: n+ ( c-addr u -- )   tuck nbuf nb# @ + swap move  nb# +! ;
: n$ ( -- c-addr u )   nbuf nb# @ ;
: mark ( c-addr u -- )   n0 n+ s" .ok" n+  nbuf 0 n$ file-save drop ;

\ ---- The log: a copy of what is printed ------------------------------------
1200 constant l-size   create lbuf l-size allot   variable l#   0 l# !
variable l-prev   output @ l-prev !
here  l-prev jmp.i  constant >lp
\ The output word gets the character in A and keeps A, Y and $21-$28.
: l-emit-a
  [ >lp jsr  pha phy  tay
    l# 1+ lda  l-size 8 rshift cmp.#  0 bcc here  0 bne here
    l# lda  l-size $FF and cmp.#  0 bcs here   \ the log is full
    rot  here over - swap 1- c!
    $21 lda.z pha  $22 lda.z pha
    l# lda  clc  lbuf $FF and adc.#  $21 sta.z
    l# 1+ lda  lbuf 8 rshift adc.#  $22 sta.z
    tya  $21 sta.zi
    pla $22 sta.z  pla $21 sta.z
    l# inc  3 bne  l# 1+ inc
    here over - swap 1- c!  here over - swap 1- c!
    ply pla ] ;
: log{ ( -- )
  0 l# !  output @ ['] l-emit-a <> if output @ l-prev ! then
  ['] l-emit-a output ! ;
: }log ( c-addr u -- )
  output @ ['] l-emit-a = if l-prev @ output ! then
  2dup 2>r lbuf l# @ 2swap file-save drop  2r> mark ;

\ ---- A snap of the screen, written through channel 6 ----------------------
3  4 api: file-open ( c-addr u mode ch -- ior )   0 b, 3 b, 1 s, ;in ior, ;api
3  5 api: file-close ( ch -- ior )   0 b, ;in ior, ;api
3  9 api: file-write ( addr u ch -- u' ior )   0 b, 3 w, 1 w, ;in 3 w, ior, ;api
create sbuf 160 allot
: s-part ( vaddr -- )   $80 sbuf 0 160 blit drop  sbuf 160 6 file-write 2drop ;
: snap ( c-addr u -- )
  2dup 3 6 file-open if 2drop exit then
  30 0 do i 160 * s-part loop                \ the characters
  30 0 do i 160 * $1400 + s-part loop        \ the colours
  c-x @ sbuf c!  c-y @ sbuf 1+ c!
  sbuf 2 6 file-write 2drop  6 file-close drop  mark ;

\ ---- Keys from a file ---------------------------------------------------------
\ The keys come in pieces of at most 250 bytes, k00.txt k01.txt ...,
\ each loaded when the last is used up (file-load: no channel stays open,
\ so FLOAD and the tools that read files are not disturbed).
create fbuf 256 allot   variable f-a   variable f#   0 f# !   variable f-n
variable f-on   0 f-on !
create f-name 7 allot
variable f-prev   input @ f-prev !
here  f-prev jmp.i  constant >fp
: f-prev-key ( -- c )   [ >fp jsr  dex dex  0 sta.zx  1 stz.zx ] ;
: f-file ( -- c-addr u )                \ k00.txt for f-n 0
  s" k00.txt" f-name swap move
  f-n @ 10 /mod [char] 0 + f-name 1+ c!  [char] 0 + f-name 2 + c!  f-name 7 ;
: f-load ( -- f )                       \ the next piece; false: no more
  f-n @ 99 > if false exit then
  f-file file-stat if drop 2drop false exit then  drop drop
  dup 256 > if drop false exit then  f# !
  f-file fbuf file-load if 0 f# ! false exit then
  fbuf f-a !  1 f-n +!  true ;
: f-c ( -- c true | false )
  f# @ 0= if f-load 0= if false exit then then
  f# @ 0= if false exit then
  f-a @ c@  1 f-a +!  -1 f# +!  true ;
: f-snap ( -- )                         \ 255 name 255
  n0 begin f-c while  dup 255 = if drop n$ snap exit then
    nbuf nb# @ + c!  1 nb# +! repeat ;
: f-key ( -- c )
  begin f-on @ if f-c else false then while
    dup 255 <> if exit then  drop f-snap  repeat
  f-on @ if 0 f-on !  s" kend" mark then       \ the PC may write the next
  f-prev-key ;
\ Forth calls the input word for a key, which it wants in A, with Y and
\ $21-$28 kept (as remote.fs's key-a).
: f-key-a
  [ phy
    $21 lda.z pha  $22 lda.z pha  $23 lda.z pha  $24 lda.z pha
    $25 lda.z pha  $26 lda.z pha  $27 lda.z pha  $28 lda.z pha ]
  f-key
  [ pla $28 sta.z  pla $27 sta.z  pla $26 sta.z  pla $25 sta.z
    pla $24 sta.z  pla $23 sta.z  pla $22 sta.z  pla $21 sta.z
    0 lda.zx  inx inx  ply ] ;
: kf ( -- )
  0 f-n !  0 f# !  true f-on !
  input @ ['] f-key-a <> if input @ f-prev ! ['] f-key-a input ! then ;
\ The editor swaps its image into the memory below its overlay while it
\ waits for keys (with the store), over this file: before  edit  the keys
\ must come from the keyboard again.
: f-off ( -- )
  f-on @ if 0 f-on !  s" kend" mark then
  input @ ['] f-key-a = if f-prev @ input ! then ;
previous

\ ---- Words the checks use -----------------------------------------------------
variable tsave
1 13 api: tc ( -- dcycles dus )   ;in 0 d, 4 d, ;api   \ the cycle counter
create t0 8 allot
: t{ ( -- )   tc t0 4 + 2! t0 2! ;
: }t ( -- )   tc  t0 4 + 2@ d- 2>r  t0 2@ d- ." cycles " d.  2r> ." us " d. ;
: tdown ( -- )   25 0 do cr loop ;
: tlist ( -- )   100 0 do i . cr loop ;
s" tlib" mark
