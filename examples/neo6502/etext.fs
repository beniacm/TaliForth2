\ etext.fs - the text that the editor works on: a file in the video RAM,
\ after the screen, read through a window of 512 bytes here.  ide.fs
\ (the editor, see edit.fs) and pixels.fs (the picture editor, an overlay
\ of its own) load it.
\ Needs neo-min.fs.

3  4 api: file-open ( c-addr u mode ch -- ior )   0 b, 3 b, 1 s, ;in ior, ;api
3  5 api: file-close ( ch -- ior )   0 b, ;in ior, ;api
3  8 api: file-read ( addr u ch -- u' ior )   0 b, 3 w, 1 w, ;in 3 w, ior, ;api
3  9 api: file-write ( addr u ch -- u' ior )   0 b, 3 w, 1 w, ;in 3 w, ior, ;api
variable tend                            \ the end of the text
variable cur                             \ the cursor

: umin ( u1 u2 -- u )   2dup u< if drop else nip then ;
: >fwd ( -- a )   here 1- ;
: fwd> ( a -- )   here over 1+ - swap c! ;

\ ---- The text: in the video RAM, after the screen.  A place in it is an
\ offset: at 0 is a line feed, the text starts at 1 and ends with a line
\ feed.  What is read of it comes through a window of 512 bytes here ------
$2800 constant t0                        \ where it starts in the video RAM
\ Mode 8 writes its fonts and colour tables to the video RAM from 39936
\ on, every frame (the firmware's LAY8Frame): the text must end below.
39936 t0 - value tmax                    \ the most it can be: 29696 bytes
  \ (ide.fs asks the firmware, where it can)
1 constant tbuf                          \ its first character
create win 512 allot   variable wbase   variable wlen
create ch 1 allot                        \ a character on its way
: >v ( off -- addr page )   t0 + dup t0 u< if $81 else $80 then ;
: text> ( off addr u -- )
  ?dup 0= if 2drop exit then  >r >r >v r> 0 r> blit drop ;
: >text ( addr off u -- )   >r 0 swap >v r> blit drop ;
: vmove ( from to u -- )   >r swap >v rot >v r> blit drop ;
: window ( off -- )                      \ what follows it, up to the end
  dup wbase !  tend @ over - 512 umin wlen !  win wlen @ text> ;
: wend ( -- addr )   win wlen @ + ;
: peek ( off -- addr )                   \ where it is here; valid up to wend
  dup wbase @ - dup wlen @ u< if nip win + exit then  drop window win ;
: peek< ( off -- addr )                  \ the same, with what is before it
  dup 1- wbase @ - wlen @ u< 0= if
    dup 512 u< if 0 else dup 512 - then window  then
  wbase @ - win + ;
: tc@ ( off -- c )   peek c@ ;

\ The window is searched in assembler.
assembler-wordlist >order
: lf> ( addr end -- addr' )              \ the first line feed, or end
  [ -->  2 lda.zx  0 cmp.zx  0 bne >fwd
      3 lda.zx  1 cmp.zx  0 beq >fwd
      swap fwd>
      2 lda.zxi  10 cmp.#  0 beq >fwd
      2 inc.zx  2 bne  3 inc.zx
      rot <b bra
    fwd> fwd>  inx inx ] ;
: <lf ( addr start -- addr' )            \ back to after a line feed, or start
  [ -->  2 lda.zx  0 cmp.zx  0 bne >fwd
      3 lda.zx  1 cmp.zx  0 beq >fwd
      swap fwd>
      2 lda.zx  2 bne  3 dec.zx  2 dec.zx
      2 lda.zxi  10 cmp.#  swap <b bne
      2 inc.zx  2 bne  3 inc.zx
    fwd>  inx inx ] ;
: nlf ( addr1 addr2 -- n )               \ line feeds from addr1 to addr2
  [ $B0 stz.z  $B1 stz.z
    -->  2 lda.zx  0 cmp.zx  0 bne >fwd
      3 lda.zx  1 cmp.zx  0 beq >fwd
      swap fwd>
      2 lda.zxi  10 cmp.#  6 bne  $B0 inc.z  2 bne  $B1 inc.z
      2 inc.zx  2 bne  3 inc.zx
      swap <b bra
    fwd>  inx inx  $B0 lda.z  0 sta.zx  $B1 lda.z  1 sta.zx ] ;
: squeeze ( src end dst -- dst' )        \ a copy without carriage returns,
  [ -->  4 lda.zx  2 cmp.zx  0 bne >fwd  \ a blank for a tab
      5 lda.zx  3 cmp.zx  0 beq >fwd
      swap fwd>
      4 lda.zxi  13 cmp.#  0 beq >fwd
      9 cmp.#  2 bne  32 lda.#
      0 sta.zxi  0 inc.zx  2 bne  1 inc.zx
      fwd>
      4 inc.zx  2 bne  5 inc.zx
      swap <b bra
    fwd>  0 lda.zx  4 sta.zx  1 lda.zx  5 sta.zx  inx inx inx inx ] ;
previous
: clean ( addr u -- u' )   over >r  over + over squeeze  r> - ;

: eol ( off -- off' )                    \ the end of its line
  begin
    dup peek dup wend lf>                 ( off a a' )
    dup wend = >r  swap - +  r>
  while dup tend @ u< 0= if exit then repeat ;
: bol ( off -- off' )                    \ the start of its line
  begin
    dup peek< dup win <lf                 ( off a a' )
    dup win = >r  - -  r>
  while dup 0= if exit then repeat ;
variable lim
: lfs ( off1 off2 -- n )                 \ line feeds from off1 to off2
  tend @ umin lim !  0 swap
  begin dup lim @ u< while
    dup peek  lim @ 2 pick -  wend 2 pick -  umin     ( n off a k )
    2dup over + nlf  >r nip + swap r> + swap
  repeat drop ;

: line> ( n -- addr )                    \ line n, from 0, or the last
  tbuf swap 0 ?do
    eol 1+ dup tend @ u< 0= if drop tend @ 1- bol leave then
  loop ;

\ ---- The file: read and written 512 bytes at a time, through the window --
: +lf ( -- )   10 ch c!  ch tend @ 1 >text  1 tend +! ;
: text-load ( -- n )                     \ 0 done, 1 too large, 2 not read
  0 wlen !  0 tend !  +lf                \ the line feed before the text
  work$ file-stat 0= if             \ else a new file
    drop  0<>  over tmax 2 - u> or if drop 1 exit then  drop
    work$ 0 7 file-open if 2 exit then
    begin  win 512 7 file-read 0=  over 0<> and  while
      win swap clean  win tend @ 2 pick >text  tend +!
    repeat drop
    7 file-close drop
  else drop 2drop then
  0 wlen !
  tend @ 1- tc@ 10 <>  tend @ 1 = or if +lf then  0 wlen !  0 ;
: text-save ( -- ior )                   \ the text into the file
  work$ 3 7 file-open ?dup 0= if
    0  tbuf begin dup tend @ u< while      ( ior off )
      dup peek  wend over -  tuck 7 file-write  nip   ( ior off k ior' )
      ?dup if nip nip nip tend @ else + then
    repeat drop
    7 file-close drop
  then ;
