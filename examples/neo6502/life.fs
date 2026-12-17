\ life.fs - Conway's Game of Life for Tali Forth 2 on the Neo6502 / Neo6502kbd
\
\ The world fills the text screen (52 x 29 cells on the default 53 x 30
\ console) and wraps around at the edges.  Only the cells that change are
\ redrawn each generation.
\
\ Start it with:   life      (a random soup, all in Forth)
\              or:  life-asm  (the same with the generation in assembler)
\ or set up your own world and animate it with:   run
\ Keys while it runs:
\   R  new random soup     G  Gosper glider gun     A  acorn
\   P  R-pentomino         C  clear                 Q  quit back to Forth
\
\ Load it with the fload word from fload.fs:   fload life.fs
\ Remove it again with:   -life

decimal
marker -life

\ ---- Neo6502 firmware API -------------------------------------------------
\ Commands go through the message block at $FF00: wait until the command
\ byte is 0, store the parameters and the function, then store the group
\ in the command byte; the firmware clears it again when it is done.

hex
ff00 constant api-cmd   ff01 constant api-fn
ff04 constant api-par
decimal

: api-wait ( -- )   begin api-cmd c@ 0= until ;
: api ( group fn -- )   api-fn c! api-cmd c! api-wait ;
: par! ( c n -- )   api-par + c! ;
: par@ ( n -- c )   api-par + c@ ;

: at ( x y -- )   api-wait 1 par! 0 par! 2 7 api ;          \ set cursor
: key-poll ( -- c | 0 )   api-wait 2 1 api 0 par@ ;           \ 0 = no key
: ticks ( -- u )   api-wait 1 1 api api-par @ ;               \ 100 Hz timer
: screen-size ( -- w h )   api-wait 2 9 api 0 par@ 1 par@
  2dup max -rot min ;            \ the console is wider than it is tall
: colours@ ( -- ink paper )   api-wait 2 18 api 0 par@ 1 par@ ;
: colours! ( ink paper -- )   api-wait 1 par! 0 par! 2 15 api ;

192 value live-char             \ user-definable character used for a cell
: define-cell ( -- )            \ a rounded 5x6 block in character 192
  api-wait live-char 0 par!     \ 7 rows, leftmost pixel in bit 7 (not bit 0)
  112 1 par!  248 2 par!  248 3 par!  248 4 par!
  248 5 par!  112 6 par!    0 7 par!
  2 5 api ;
: ink ( colour -- )   128 + emit ;   \ 2 green  3 yellow  7 white

\ ---- The world ------------------------------------------------------------
\ Two byte arrays (current and next generation), one byte per cell, with a
\ one-cell border all round.  Before each generation the opposite edges are
\ copied into the border, so the world is a torus.

0 value sw   0 value sh         \ screen size in characters
0 value gw   0 value gh         \ world size in cells
0 value stride   0 value area
0 value cur  0 value nxt
variable gen

: size-world ( -- )
  screen-size to sh to sw
  sw 1- to gw  sh 1- to gh       \ keep the last column free, last row = status
  gw 2 + to stride  gh 2 + stride * to area ;
size-world
here to cur  area allot
here to nxt  area allot

: >cell ( x y -- a )   1+ stride * + 1+ cur + ;
: clear-world ( -- )
  cur area erase  nxt area erase  0 gen ! ;

: wrap ( -- )
  gh 1+ 1 ?do                    \ left and right borders
    cur i stride * +
    dup gw + c@ over c!
    dup 1+ c@ swap gw 1+ + c!
  loop
  cur gh stride * +  cur  stride move                \ top border
  cur stride +  cur gh 1+ stride * +  stride move ;  \ bottom border

: col ( a -- n )                 \ sum of 3 cells in a column
  dup stride - c@ over c@ + swap stride + c@ + ;

\ Next state, indexed by the 3x3 total (cell itself included) + 10 if alive:
\ a dead cell with 3 neighbours is born, a live one with 2 or 3 survives.
create rule   0 c, 0 c, 0 c, 1 c, 0 c, 0 c, 0 c, 0 c, 0 c, 0 c,
              0 c, 0 c, 0 c, 1 c, 1 c, 0 c, 0 c, 0 c, 0 c, 0 c,

\ ---- Display --------------------------------------------------------------

: plot ( alive x y -- )   at if live-char else bl then emit ;
: show-gen ( -- )   7 ink  4 sh 1- at  gen @ 6 u.r  3 ink ;
: status ( -- )
  7 ink  0 sh 1- at ." Gen"  show-gen
  7 ink  ."   R)and G)un A)corn P)ento C)lr Q)uit"  3 ink ;
: redraw ( -- )
  12 emit                        \ clear screen
  gh 0 ?do gw 0 ?do
    i j >cell c@ if 1 i j plot then
  loop loop
  status ;

\ ---- One generation -------------------------------------------------------

\ Each row is scanned keeping the column sums left and middle of the
\ current cell on the stack, so every cell reads only three new bytes.
\ The inner loop index is the cell's address in cur.

0 value delta                    \ nxt - cur
: plot-at ( alive a -- )
  cur - stride /mod 1- swap 1- swap plot ;

: evolve ( -- )                  \ compute nxt from cur, plot every change
  nxt cur - to delta
  gh 1+ 1 ?do
    cur i stride * + 1+          \ a0 = first cell of the row
    dup 1- col  over col  rot    ( left mid a0 )
    dup gw + swap ?do
      i 1+ col                   ( left mid right )
      rot 2 pick + over +        ( mid right total )
      i c@ tuck if 10 + then rule + c@   ( mid right old new )
      dup i delta + c!
      <> if i c@ 0= i plot-at then
    loop 2drop
  loop ;

: step ( -- )
  wrap evolve
  cur nxt to cur to nxt
  1 gen +! show-gen ;

\ ---- life-asm: the same generation in 65C02 assembler -------------------
\ Tali's built-in assembler is mixed into colon definitions between [ and ].
\ Mnemonics are postfix with the addressing mode as a suffix: "zup lda.ziy"
\ is LDA (zup),Y and "rule16 lda.x" is LDA rule16,X.  The assembler only
\ has backward labels ( --> marks one, <b branches and <j jumps back to it),
\ so the one forward branch is patched by hand with >fwd and fwd>, and
\ short skips use a literal offset ("3 beq" skips the 3-byte JSR after it).
\ The pointers and counters live in zero page $80-$92, which Tali leaves
\ free ($00-$7F is Tali's).

hex
80 constant zup   82 constant zmid  84 constant zdown
86 constant zout  88 constant zl    89 constant zm
8a constant zr    8b constant ztot  8c constant zrow
8d constant zrows 8e constant zend  8f constant zstride
90 constant zcur  91 constant zx    92 constant znew
decimal

\ Next state indexed by 16 * alive + 3x3 total (cell itself included).
create rule16  32 allot  rule16 32 erase
1 rule16 3 + c!  1 rule16 19 + c!  1 rule16 20 + c!
create glyph  bl c, 0 c,            \ character for a dead / live cell

: >fwd ( -- a )   here 1- ;                  \ after "0 bxx": its operand
: fwd> ( a -- )   here over 1+ - swap c! ;   \ make it branch to here

assembler-wordlist >order

\ Draw cell Y-1 of row zrow in state A through the firmware.  The cursor is
\ only moved if the last cell drawn was not the one just left of it.
: plot-asm ( -- )
  [ znew sta.z  dey  zcur cpy.z  0 beq >fwd
    -->  api-cmd lda  <b bne                  \ set cursor (2,7)
    api-par sty  zrow lda.z  api-par 1+ sta
    7 lda.#  api-fn sta  2 lda.#  api-cmd sta
    fwd>
    -->  api-cmd lda  <b bne                  \ write character (2,6)
    znew ldx.z  glyph lda.x  api-par sta
    6 lda.#  api-fn sta  2 lda.#  api-cmd sta
    iny  zcur sty.z ] ;

\ One generation: Y walks the columns, the column sums left of and at the
\ current cell are kept in zl and zm.  X is Tali's data stack pointer, so
\ it is saved in zx and restored at the end.
: evolve-asm ( -- )
  [ zx stx.z
    -->                                       \ each row
      255 lda.#  zcur sta.z
      0 ldy.#  zup lda.ziy  clc  zmid adc.ziy
               zdown adc.ziy  zl sta.z
      iny      zup lda.ziy  clc  zmid adc.ziy
               zdown adc.ziy  zm sta.z
      -->                                     \ each cell, Y = column + 1
        iny  zup lda.ziy  clc  zmid adc.ziy  zdown adc.ziy  dey
        zr sta.z  clc  zl adc.z  zm adc.z  ztot sta.z
        zmid lda.ziy  asl.a asl.a asl.a asl.a  ztot adc.z  tax
        rule16 lda.x  zout sta.ziy
        zmid cmp.ziy  3 beq  ' plot-asm jsr
        zm lda.z  zl sta.z  zr lda.z  zm sta.z
        iny  zend cpy.z  <b bne
      6 ldx.#                                 \ move the 4 row pointers on
      -->  clc  zup lda.zx  zstride adc.z  zup sta.zx
           2 bcc  zup 1+ inc.zx  dex dex  <b bpl
      zrow inc.z  zrows dec.z  3 beq  <j jmp
    zx ldx.z ] ;

previous

: setup-asm ( -- )
  cur zup !  cur stride + zmid !
  cur stride 2* + zdown !  nxt stride + zout !
  gw 1+ zend c!  gh zrows c!  0 zrow c!  stride zstride c!
  live-char glyph 1+ c! ;

: step-asm ( -- )
  wrap setup-asm evolve-asm
  cur nxt to cur to nxt
  1 gen +! show-gen ;

\ ---- Patterns -------------------------------------------------------------

variable seed   1 seed !
: rnd ( -- u )                   \ 16-bit xorshift
  seed @ dup 7 lshift xor  dup 9 rshift xor
  dup 8 lshift xor  dup seed ! ;
: soup ( -- )                    \ about 30% of the cells alive
  clear-world  ticks seed +!  seed @ 0= if 1 seed ! then
  gh 0 ?do gw 0 ?do
    rnd 12 rshift 5 < 1 and  i j >cell c!
  loop loop ;

\ A pattern is placed row by row: "O" is a live cell, anything else dead.
variable px  variable py  variable x0
: at-pattern ( x y -- )   py !  dup x0 !  px ! ;
: row ( addr u -- )
  over + swap ?do
    i c@ [char] O = if 1 px @ py @ >cell c! then  1 px +!
  loop  x0 @ px !  1 py +! ;
: centre ( w h -- x y )
  gh swap - 2/  swap gw swap - 2/  swap ;

: gun ( -- )
  clear-world  2 2 at-pattern
  s" ........................O..........." row
  s" ......................O.O..........." row
  s" ............OO......OO............OO" row
  s" ...........O...O....OO............OO" row
  s" OO........O.....O...OO.............." row
  s" OO........O...O.OO....O.O..........." row
  s" ..........O.....O.......O..........." row
  s" ...........O...O...................." row
  s" ............OO......................" row ;

: acorn ( -- )
  clear-world  7 3 centre at-pattern
  s" .O....." row
  s" ...O..." row
  s" OO..OOO" row ;

: pento ( -- )
  clear-world  3 3 centre at-pattern
  s" .OO" row
  s" OO." row
  s" .O." row ;

\ ---- Main loop ------------------------------------------------------------

: lower ( c -- c )
  dup [char] A [char] Z 1+ within if 32 + then ;
: command ( c -- quit? )
  lower case
    [char] r of soup        redraw false endof
    [char] g of gun         redraw false endof
    [char] a of acorn       redraw false endof
    [char] p of pento       redraw false endof
    [char] c of clear-world redraw false endof
    [char] q of true endof
    27       of true endof       \ Escape
    false swap
  endcase ;

variable stepper   ' step stepper !   \ step or step-asm
: run ( -- )                    \ animate the current world until Q
  colours@  define-cell  3 ink                \ yellow cells, white status
  redraw
  begin stepper @ execute key-poll command until
  colours!  12 emit  ." Bye from Life" cr ;
: life ( -- )   ['] step stepper !  soup run ;       \ all Forth
: life-asm ( -- )   ['] step-asm stepper !  soup run ;   \ assembler core

cr .( Life loaded: type  life  or  life-asm) cr
