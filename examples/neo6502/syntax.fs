\ syntax.fs - colours for Forth in the editor of edit.fs.
\     fload edit.fs  fload syntax.fs
\ Comments after \ are lavender, those in ( ) dark green, text after s" ."
\ and the like yellow, numbers orange, if else then begin do loop and
\ the like blue,  : ; variable constant create  and the like red and the
\ name that is being defined white.  Each row is taken by itself, from its
\ first column on the screen: a comment in brackets that goes over
\ several lines is coloured in its first line only, and so is one that
\ starts left of the screen when the text is moved sideways.
\ Takes 1 KB.  Remove with -syntax (or, with the editor, -edit).

marker -syntax
decimal
variable syn-nc   nc-limit @ syn-nc !   0 nc-limit !
edit-wl >order  edit-wl set-current
assembler-wordlist >order

create tint 80 allot                     \ the colours of the row in  line
create mcol   0 c, 13 c, 10 c,  3 c,     \ in \ ( and " : the colour
create mend   0 c,  0 c, 41 c, 34 c,     \ and the character that ends it
create kcol   6 c,  1 c,  1 c,  2 c,  2 c,       \ kinds of words: the colour
create knext  0 c,  7 c,  0 c, 11 c,  2 c,       \ and that of the next word
create kidx 20 allot   kidx 20 erase     \ where the words of a length start
: k ( kind "word" -- )                   \ a word of that kind; the first of
  parse-name  dup 2* kidx +  dup @ if drop else here swap ! then    \ a length
  rot 16 * over or c,  here over allot swap move ;
create kws                               \ sorted by length
1 k :      2 k ;      4 k '
0 k if     0 k do     0 k of     4 k is     4 k to
0 k ?do    4 k [']
0 k else   0 k then   0 k loop   0 k exit   0 k case   3 k char
0 k begin  0 k while  0 k until  0 k again  0 k +loop  0 k leave
0 k endof  1 k defer  1 k value  2 k does>
0 k repeat   1 k create   1 k marker   3 k [char]
0 k endcase
1 k variable   1 k constant   4 k postpone
1 k 2variable  2 k immediate
0 c,

\ Zero page: $B2 where we are (0 code, 1 after \, 2 in brackets, 3 in a
\ text), $B3 the colour waiting for the next word, $B6 the word's first
\ column and $B4 the one after its last, $BB its length, $B5 its colour,
\ $B7 Forth's X, $B8 the list, $BC the word less one, $BE hex.
: kw? ( -- )                             \ carry: in the list, X its kind
  [ $BB lda.z  10 cmp.#  2 bcc  clc rts
    asl.a  tay  kidx lda.y  $B8 sta.z  kidx 1+ lda.y  $B9 sta.z  2 bne  clc rts
    clc  $B6 lda.z  line 1- 255 and adc.#  $BC sta.z
    line 1- 8 rshift lda.#  0 adc.#  $BD sta.z
    -->                                  ( E )
      0 ldy.#  $B8 lda.ziy  tax  15 and.#  $BB cmp.z  2 beq  clc rts
      $BB ldy.z
      -->                                ( E C )
        $BC lda.ziy  $B8 eor.ziy  $DF and.#  0 bne >fwd   ( E C f )
        dey  swap <b bne                 ( E f )
      txa  lsr.a lsr.a lsr.a lsr.a  tax  sec rts
      fwd>                               ( E )
      $BB lda.z  sec  $B8 adc.z  $B8 sta.z  dup <b bcc
      $B9 inc.z  <b bra ] ;
: num? ( -- )                            \ carry: a number
  [ $BE stz.z  $B6 ldy.z
    line lda.y  45 cmp.#  1 bne  iny
    line lda.y  36 cmp.#  3 bne  $BE inc.z  iny
    $B4 cpy.z  0 bcc >fwd                ( f0 )
    -->  clc rts                         ( f0 FAIL )
    swap fwd>                            ( FAIL )
    -->                                  ( FAIL D )
      line lda.y  48 cmp.#  over <b bcc
      58 cmp.#  0 bcc >fwd               ( FAIL D ok )
      $BE lda.z  2 pick <b beq
      line lda.y  32 ora.#  97 cmp.#  2 pick <b bcc
      103 cmp.#  2 pick <b bcs
      fwd>                               ( FAIL D )
      iny  $B4 cpy.z  <b bcc  drop
    sec ] ;
: kind ( -- )                            \ the word's colour, and what follows
  [ 2 lda.#  $B5 sta.z
    $B3 lda.z  5 beq  $B5 sta.z  $B3 stz.z  rts
    sec  $B4 lda.z  $B6 sbc.z  $BB sta.z
    $B4 ldy.z  dey  line lda.y
    34 cmp.#  0 bne >fwd  $BB ldx.z  2 cpx.#  0 bcc >fwd
      3 lda.#  $B5 sta.z  $B2 sta.z  rts
    fwd> fwd>
    40 cmp.#  0 bne >fwd  $BB ldx.z  3 cpx.#  0 bcs >fwd
      10 lda.#  $B5 sta.z  2 lda.#  $B2 sta.z  rts
    fwd> fwd>
    92 cmp.#  0 bne >fwd  $BB ldx.z  dex  0 bne >fwd
      13 lda.#  $B5 sta.z  1 lda.#  $B2 sta.z  rts
    fwd> fwd>
    ' num? jsr  5 bcc  11 lda.#  $B5 sta.z  rts
    ' kw? jsr  10 bcc  kcol lda.x  $B5 sta.z  knext lda.x  $B3 sta.z ] ;
: word-inks ( -- )                       \ Y: its first column, then its last
  [ $B6 sty.z
    -->  iny  80 cpy.#  0 bcs >fwd  line lda.y  33 cmp.#  swap <b bcs
    fwd>  $B4 sty.z
    ' kind jsr
    $B6 ldy.z  $B5 lda.z
    -->  tint sta.y  iny  $B4 cpy.z  <b bcc
    dey ] ;
: line-inks ( -- )                       \ the colours of  line  to  tint
  [ $B7 stx.z  $B2 stz.z  $B3 stz.z  0 ldy.#
    -->                                  ( L )
      $B2 ldx.z  0 beq >fwd              ( L code )
      mcol lda.x  tint sta.y
      line lda.y  mend cmp.x  0 bne >fwd ( L code next )
      $B2 stz.z  0 bra >fwd              ( L code next next' )
      rot fwd>                           ( L next next' )
      line lda.y  33 cmp.#  0 bcs >fwd   ( L next next' tok )
      2 lda.#  tint sta.y  0 bra >fwd    ( L next next' tok next" )
      swap fwd>                          ( L next next' next" )
      ' word-inks jsr
      fwd> fwd> fwd>                     ( L )
      iny  80 cpy.#  <b bcc
    $B7 ldx.z ] ;
previous
: inks ( row -- )   line-inks  tint swap 80 * $1400 + 80 >scr ;
' inks is row-inks

previous  forth-wordlist set-current
: -syntax ( -- )   [ edit-wl >order ] ['] drop is row-inks [ previous ]
  -syntax ;
syn-nc @ nc-limit !
cr .( Colours loaded for the editor) cr
