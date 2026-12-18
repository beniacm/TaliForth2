\ art.fs - the words that pictures, colours, instruments and tunes are
\ written with in a source file (stars-art.fs is an example).  They are
\ needed only while such a file loads, so they are tools (neo-min.fs):
\ they sit at the top of the memory and  -tools  takes them out again.
\ What was made with them stays.  A file of pictures and tunes loads
\ art.fs itself, after its marker, and ends with -tools:
\   marker -my-art   fload art.fs   ...   -tools
\ Needs game.fs (and neo-min.fs, layers.fs before it).

decimal
3080 tools
variable artw-nc   nc-limit @ artw-nc !   0 nc-limit !

\ ---- Colours in the source ------------------------------------------------
\   64 inks: ship-colours     for pictures that are shown with colour 64
\   ink 20 24 48              a picture's 1 (colour 65): red green blue
\   ink 60 80 140             its 2 ..
\ ship-colours  then sets them.  The editor's picture editor (pixels.fs)
\ shows a picture in the colours that are above it in the file.
variable inks^
: inks: ( colour "name" -- )
  create  here inks^ !  1+ c, 0 c,  ['] (inks) latestxt 1+ ! ;
: ink ( "r g b" -- )
  3 0 do parse-name evaluate c, loop  inks^ @ 1+ dup c@ 1+ swap c! ;

\ ---- Pictures in the source -----------------------------------------------
\ 16 colours: a row is a word of the digits 0-9 a-f, . or 0 for a hole,
\ after a | each.    $28 0 glyphs
\   2 2 picture: ball            a word  ball ( -- map 0 w h )  for shape!
\   | ....3333........           16 rows of 16
\ 16 tile: 5  or  8 tile: 5      tile 5 of the set, 16 or 8 rows follow
\ They are sent to their set as the file loads: to the graphics RAM, as
\ the video RAM is the screen until game-on.  A program may draw instead:
\   2 2 picture: ball  ( n x row ) pix! ..  pic-end
variable pic^                            \ up to 32 x 32 pixels, in the free
: pic ( -- a )   pic^ @ ;                \ memory: 512 bytes while one is made
variable pic-w   variable pic-h   variable pic-row   variable pic-do
variable pic-n
: pic-start ( w h xt -- )
  pic-do !  pic-h !  pic-w !  0 pic-row !  here 512 + pic^ !  pic 512 erase ;
: nibble ( char -- n )
  dup [char] . = if drop 0 exit then
  dup [char] a < if [char] 0 - else [char] a - 10 + then  15 and ;
: pix! ( n x row -- )
  pic-w @ 2/ * over 2/ + pic + >r
  1 and if r@ c@ $F0 and or else 16 * r@ c@ $0F and or then  r> c! ;
: pic-end ( -- )   pic-do @ execute ;       \ after drawing with pix!
: | ( "row" -- )
  parse-name pic-w @ min 0 ?do  dup i + c@ nibble  i pic-row @ pix!  loop drop
  1 pic-row +!  pic-row @ pic-h @ = if pic-end then ;
create gbuf 32 allot
: glyph> ( cx cy -- )                    \ a cell of the picture to the set
  8 0 do
    2dup 8 * i + pic-w @ 2/ * swap 4 * + pic +  gbuf i 4 * +  4 move
  loop 2drop
  gbuf 32  glyph# @ 32 set-far >far drop  1 glyph# +! ;
: pic-glyphs ( -- )
  pic-h @ 8 / 0 do  pic-w @ 8 / 0 do  i j glyph>  loop loop ;
: picture: ( w h "name" -- )             \ w x h cells of 8 x 8
  create  2dup swap c, c,  2dup * 0 ?do glyph# @ i + c, loop
  ['] (picture) latestxt 1+ !
  swap 8 * swap 8 *  ['] pic-glyphs pic-start ;
: pic-tile ( -- )
  pic  pic-w @ dup * 2/  pic-n @ over set-far >far drop ;
: tile: ( size "n" -- )                  \ size 8 or 16
  parse-name evaluate pic-n !  dup ['] pic-tile pic-start ;

\ ---- Instruments ---------------------------------------------------------
variable an-ins                          \ the instrument being written
: i! ( n offset -- )   an-ins @ + c! ;
: instrument: ( "name" -- )
  create  here an-ins !  here 16 erase  16 allot  $f0 2 i!  255 14 i! ;
: pulse ( -- )   0 0 i! ;         : noise ( -- )   1 0 i! ;
: triangle ( -- )   2 0 i! ;      : saw ( -- )   3 0 i! ;
: adsr ( a d s r -- )   swap 16 * + 2 i!  swap 16 * + 1 i! ;
: width ( n -- )   3 i! ;
: swing ( depth rate -- )   5 i! 4 i! ;
: vibrato ( depth rate delay -- )   8 i! 7 i! 6 i! ;
: arp ( n1 n2 ms -- )   10 i!  swap 16 * + 9 i! ;
: sweep ( n -- )   an-ins @ 11 + ! ;
: pan ( n -- )   13 i! ;
: loud ( n -- )   14 i! ;
: samples ( offset bank u loop rate -- )
  4 0 i!  here 12 erase  12 allot  an-ins @ 16 + >r
  r@ 9 + !  dup r@ 6 + !  -1 = r@ 8 + c!  r@ 3 + !  r@ 2 + c!  r> ! ;

\ ---- Songs ---------------------------------------------------------------
variable sg       \ the song being written
variable sg-open  \ a part is being written
variable mp   variable me            \ the text
variable oct   variable len   variable len-now   variable lp
create semi   9 c, 11 c, 0 c, 2 c, 4 c, 5 c, 7 c,      \ a b c d e f g
: song: ( "name" -- )
  create here sg !  0 sg-open !  here 40 erase
  [char] N c, [char] S c, 1 c, 0 c, 2880 , 24 ,  32 allot ;
: tempo ( n -- )   24 * sg @ 4 + ! ;     \ quarter notes a minute
: instr ( inst -- )
  here sg @ -  sg @ 3 + c@ 2* sg @ + 24 + !  1 sg @ 3 + +!
  dup c@ 4 = if 28 else 16 then  here over allot swap move ;
: part-end ( -- )   sg-open @ if $ff c, then  0 sg-open ! ;
: part ( voice -- )
  part-end  true sg-open !  here sg @ - swap 2* sg @ + 8 + !
  -1 len-now !  4 oct !  24 len !  0 lp ! ;
: ;song ( -- )   part-end ;
: mc ( -- c )   mp @ me @ u< if mp @ c@ else 0 then ;
: m+ ( -- )   1 mp +! ;
: m# ( -- n )
  0 begin mc [char] 0 - dup 10 u< while swap 10 * + m+ repeat drop ;
: mlen ( -- n )   \ a length, or the one set by l
  m# ?dup if 96 swap / else len @ then
  mc [char] . = if m+ dup 2/ + then ;
: len, ( n -- )
  dup len-now @ = if drop exit then  dup len-now !
  dup 65 < if 127 + c, else $c2 c, c, then ;
: note, ( semitone -- )
  mc dup [char] # = swap [char] + = or if 1+ m+ then
  mc [char] - = if 1- m+ then
  oct @ 1+ 12 * +  mlen len,  c, ;
: mml ( addr u -- )
  over + me ! mp !
  begin mc ?dup while m+
    dup [char] a - 7 u< if [char] a - semi + c@ note, else
    case
      [char] r of mlen len, $c0 c, endof
      [char] & of mlen len, $c1 c, endof
      [char] l of mlen len ! endof
      [char] o of m# oct ! endof
      [char] > of 1 oct +! endof
      [char] < of -1 oct +! endof
      [char] i of $c3 c, m# c, endof
      [char] v of $c4 c, m# c, endof
      [char] p of $c5 c, m# 64 - 2* c, endof
      [char] q of $cd c, m# c, endof
      [char] ! of $ce c, m# c, endof
      [char] [ of $c6 c, here 0 c, -1 len-now ! endof
      [char] ] of m# swap c! $c7 c, endof
      [char] { of here sg @ - lp ! -1 len-now ! endof
      [char] } of $c8 c, lp @ , endof
    endcase then
  repeat ;
: m" ( "text" -- )   [char] " parse mml ;

tools-end art-words
artw-nc @ nc-limit !
