\ con80.fs - Forth's console with 80 x 60 characters instead of 53 x 30.
\ The HDMI picture has 640x480 points; the Neo's own console uses them
\ in pairs.  This one is screen mode 8 of the beniacm firmware: 8x8
\ characters at the full resolution, kept in the video RAM, so it takes
\ none of the 6502's memory but the 1.2 KB of these words.  A printable
\ character takes about 270 cycles (40 us), a line scrolled 10000.
\   fload neo-min.fs  fload con80.fs  con80
\ in autoexec.fs, before wifi.fs and remote.fs (they pass on what Forth
\ writes to the screen that was there when they were loaded).
\   con80   the 80 x 60 console         con53   the Neo's own again
\ What Forth writes goes through EMIT's vector, so  type  .  words  and
\ the prompt use it;  page  at-xy  cursor!  and  screen-size  are made
\ anew here for what is loaded after it.  One colour pair for all:
\ c-ink  (ink + 16 * paper), taken at  con80  and  page .
\ A program that draws on the 320x240 screen needs  con53  first (or it
\ sets  lores?  of neo-min.fs while it draws, as pixels.fs does).  One
\ that takes another screen mode (a game, the editor) gives the screen
\ back with  page ; when it stops with an error instead, the console takes
\ the screen back by itself as soon as Forth writes something.
\ Remove with -con80: it takes along what was loaded after it.

marker -con80
decimal
variable con-nc   nc-limit @ con-nc !   0 nc-limit !

5 68 api: c-set ( regs -- ior )   0 w, ;in ior, ;api
create c-regs 96 allot   c-regs 96 erase     \ the mode's registers: one
create c-obj 16 allot    c-obj 16 erase      \ text layer, and object 0,
-1 c-regs 6 + !  c-obj c-regs 8 + !  1 c-regs 10 + c!    \ the cursor
$FF c-regs 16 + c!  480 c-regs 19 + !  2 c-regs 32 + c!
2 c-regs 36 + c!  $FF c-regs 37 + c!  $1400 c-regs 44 + !  2 c-regs 46 + c!
1 c-obj 7 + c!  1 c-obj 8 + c!  2 c-obj 11 + c!  $FF c-obj 12 + c!
2 c-obj 6 + c!  $10 c-obj 9 + c!
create c-row 80 allot                    \ a row, or a character
variable c-x   variable c-y   variable c-o   \ the cursor; its row's offset
variable c-ink   2 c-ink !
create c-cont 60 allot   c-cont 60 erase   \ 1: the row goes on from the
                                         \ one above (a long line wrapped)
output @ constant c-out0

assembler-wordlist >order
: c-pass ( c -- )   [ 0 lda.zx  inx inx  c-out0 jsr ] ;   \ to the Neo's own
previous

: c>scr ( addr offset u -- )   >r 0 swap $80 r> blit drop ;
: c-rows ( c offset n -- )               \ n rows of c from this offset
  rot c-row 80 rot fill  0 ?do c-row over 80 c>scr 80 + loop drop ;
: c-at ( x y -- )                        \ the cursor there
  59 min dup c-y !  dup 80 * c-o !  2* 2* 2* c-obj 2 + !
  79 min dup c-x !  dup c-o @ + c-obj 4 + !  2* 2* 2* c-obj !
  1 c-regs 1+ c! ;
: c-on ( -- )                            \ an empty screen in the mode
  bl 0 60 c-rows  c-ink @ $1400 60 c-rows
  8 c-regs c!  c-regs c-set drop  0 0 c-at  c-cont 60 erase ;
: c-nl ( f -- )                          \ to the next row; f: by a wrap
  c-y @ 59 < if 0 c-y @ 1+ c-at else
    80 $80 0 $80 4720 blit drop  bl 4720 1 c-rows  0 59 c-at
    c-cont 1+ c-cont 59 move  then
  c-cont c-y @ + c! ;
: c-emit ( c -- )
  away @ if                              \ a game had the screen: back
    false away !  palette-reset  c-regs c@ if c-on else 0 c-set drop then
  then
  c-regs c@ 0=  lores? @ or if c-pass exit then
  dup 10 = over 13 = or if drop 0 c-nl exit then
  \ A backspace: back one place; at the start of a row that a long line
  \ wrapped into, to the end of the row above.
  dup 8 = if drop  c-x @ if c-x @ 1- c-y @ c-at exit then
    c-y @ ?dup if c-cont + c@ if 79 c-y @ 1- c-at then then exit then
  dup bl < over 126 > or if drop exit then
  c-row c!  c-row c-o @ c-x @ + 1 c>scr
  c-x @ 79 = if 1 c-nl else c-x @ 1+ c-y @ c-at then ;

\ EMIT calls its vector with the character in A, and wants A, Y and
\ Tali's temporary cells ($21 to $28) kept.
assembler-wordlist >order
: c-emit-s
  [ dex dex  0 sta.zx  1 stz.zx  pha phy
    $21 lda.z pha  $22 lda.z pha  $23 lda.z pha  $24 lda.z pha
    $25 lda.z pha  $26 lda.z pha  $27 lda.z pha  $28 lda.z pha ]
  c-emit
  [ pla $28 sta.z  pla $27 sta.z  pla $26 sta.z  pla $25 sta.z
    pla $24 sta.z  pla $23 sta.z  pla $22 sta.z  pla $21 sta.z  ply pla ] ;
\ The most common case in assembler: a printable character that is not the
\ last of its row, with the console on.  It goes to the screen with one
\ blit, and the cursor moves on by one place; everything else goes to
\ c-emit-s above.  (A branch of 4 jumps over  pla  and the jump.)
: c-emit-a
  [ pha  bl cmp.#  4 bcs  pla ' c-emit-s jmp        \ a control character
    127 cmp.#  4 bcc  pla ' c-emit-s jmp            \ 127 and up
    c-x lda  79 cmp.#  4 bcc  pla ' c-emit-s jmp    \ the end of the row
    away lda  away 1+ ora  4 beq  pla ' c-emit-s jmp
    lores? lda  lores? 1+ ora  4 beq  pla ' c-emit-s jmp
    c-regs lda  4 bne  pla ' c-emit-s jmp           \ the mode is off
    pla pha  c-row sta
    -->  $FF00 lda  <b bne                     \ the API is free
    $FF04 stz  c-row $FF and lda.#  $FF05 sta  c-row 8 rshift lda.#  $FF06 sta
    $80 lda.#  $FF07 sta
    c-o lda  clc  c-x adc  $FF08 sta  c-o 1+ lda  c-x 1+ adc  $FF09 sta
    1 lda.#  $FF0A sta  $FF0B stz
    2 lda.#  $FF01 sta  12 lda.#  $FF00 sta    \ blit 1 byte to the screen
    -->  $FF00 lda  <b bne
    c-x inc                                    \ the cursor one on
    c-obj 4 + inc  3 bne  c-obj 5 + inc
    c-obj lda  clc  8 adc.#  c-obj sta  c-obj 1+ lda  0 adc.#  c-obj 1+ sta
    1 lda.#  c-regs 1+ sta  pla ] ;
previous

: con80 ( -- )   false lores? !  c-on ;
: con53 ( -- )   c-regs c@ if 0 c-regs c!  0 c-set drop  page then ;
: page ( -- )   c-regs c@ if con80 else page then ;
: c80? ( -- f )   c-regs c@ 0<>  lores? @ 0= and ;   \ it has the text
: cursor! ( x y -- )   c80? if c-at else cursor! then ;
: at-xy ( x y -- )   cursor! ;
: screen-size ( -- w h )   c80? if 80 60 else screen-size then ;

' c-emit-a output !
: -con80 ( -- )   con53  c-out0 output !  -con80 ;

con-nc @ nc-limit !
