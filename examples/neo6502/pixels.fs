\ pixels.fs - the picture editor of edit.fs: pictures that are written in
\ a source file as rows of digits (game.fs: picture: and tile:) are shown
\ large and changed with the keyboard.  An overlay of its own (need
\ pixels): the editor saves the file and leaves, Forth is given
\ pixels edit , and this edits the picture at the editor's line in the
\ file and saves it, while the editor's memory is free.
\ In the editor, with the cursor in or above a picture: Esc P.  Then the
\ arrows move, 0-9 a-f paint that colour and go right, . makes a hole,
\ Space paints the last colour again, Tab takes the colour under the
\ cursor, Enter starts the next row, Esc goes back to the text, where the
\ rows have changed.  The colours are those of the nearest  inks:  above
\ the picture.  The text is saved first, if it has changed: the graphics
\ screen takes the video RAM, where the text is.

decimal
variable px-nc   nc-limit @ px-nc !   0 nc-limit !
fload etext.fs
5 68 api: scr-set ( regs -- ior )   0 w, ;in ior, ;api
create line 80 allot                     \ a line of the text
: back ( -- )   ." Any key: back to the editor" key drop ;

variable pstart   variable plen           \ the picture's rows in the text
variable pw   variable ph   variable pbase   variable zoom
variable px   variable py   variable pink   variable pdirty
create inkv 48 allot   variable #inks    \ its colours: 3 bytes for each ink

\ ---- Finding the picture and its colours, while the text is there --------
: row? ( line -- f )   dup tc@ [char] | =  swap 1+ tc@ bl =  and ;
: find-pic ( -- f )
  cur @ bol
  begin dup row? 0= while
    eol 1+  dup tend @ u< 0= if drop false exit then
  repeat
  begin dup tbuf u> if dup 1- bol row? else false then while 1- bol repeat
  dup pstart !
  dup 2 + dup begin dup tc@ bl > while 1+ repeat swap - pw !
  0 swap begin dup tend @ u< if dup row? else false then while
    eol 1+ swap 1+ swap  repeat  pstart @ - plen !  ph !
  pw @ 1 33 within  ph @ 1 33 within  and  plen @ 1537 u< and ;
\ (find-pic: the rows that start with "| " at or below the cursor's line)
: digits> ( off -- off' n )              \ a decimal number after blanks
  begin dup tc@ bl = while 1+ repeat
  0 swap begin dup tc@ [char] 0 - dup 10 u< while  rot 10 * + swap 1+  repeat
  drop swap ;
: inks-line? ( line -- f )               \ "64 inks: name"
  dup tc@ [char] 0 [char] : within
  swap dup eol over - 80 min  line swap  2dup 2>r  text>
  2r> s" inks:" search nip nip  and ;
: ink-line? ( line -- f )
  dup tc@ [char] i =  over 1+ tc@ [char] n = and
  over 2 + tc@ [char] k = and  swap 3 + tc@ bl = and ;
: use-inks ( line -- )                   \ takes the colours from the text
  dup digits> pbase ! drop
  eol 1+ 1
  begin over tend @ u< if over ink-line? else false then  over 16 < and while
    over 3 + digits> swap digits> swap digits> nip     ( line n r g b )
    3 pick 3 * inkv + >r  r@ 2 + c!  r@ 1+ c!  r> c!
    1+ swap eol 1+ swap
  repeat nip #inks ! ;
: find-inks ( -- )
  0 pbase !  1 #inks !
  pstart @ begin dup tbuf u> while
    1- bol  dup inks-line? if use-inks exit then
  repeat drop ;
: set-inks ( -- )                        \ on the graphics screen
  #inks @ 1 ?do
    i 3 * inkv +  dup c@ over 1+ c@ rot 2 + c@  i pbase @ + palette!
  loop ;

\ ---- The picture's rows: a copy in the free memory while it is edited,
\ as the graphics screen takes the video RAM, and the text with it ---------
: pbuf ( -- addr )   here 512 + ;
: pend ( -- addr )   pbuf plen @ + ;
: >ink ( char -- n )
  dup [char] . = if drop 0 exit then
  dup [char] a < if [char] 0 - else [char] a - 10 + then  15 and ;
: ink> ( n -- char )
  dup 0= if drop [char] . exit then
  dup 10 < if [char] 0 + else 10 - [char] a + then ;
: prow ( y -- addr )   pbuf swap 0 ?do pend lf> 1+ loop 2 + ;
: pix@ ( x y -- n )   prow + c@ >ink ;
: pix! ( n x y -- )   prow + swap ink> swap c!  true pdirty ! ;

\ ---- On the screen: the 320 x 240 graphics --------------------------------
: cell-xy ( x y -- x1 y1 )   zoom @ * 4 + swap zoom @ * 4 + swap ;
: show-cell ( x y -- )
  2dup pix@ >r
  r@ if pbase @ r@ + else 0 then colour  1 solid
  2dup cell-xy  over zoom @ 2 - +  over zoom @ 2 - +  rect
  r@ 0= if                               \ a hole: a dot
    7 colour  2dup cell-xy zoom @ 2/ 1- + swap zoom @ 2/ 1- + swap plot  then
  r> ?dup if pbase @ + else 0 then  -rot  swap 244 + swap 8 +  pixel! ;
: frame-cell ( c -- )                    \ around the cell the cursor is in
  colour  0 solid  px @ py @ cell-xy  swap 1- swap 1-
  over zoom @ +  over zoom @ +  rect ;
: swatch ( n -- )
  dup 8 * 100 + >r
  dup if dup pbase @ + colour 1 solid else 7 colour 0 solid then
  262 r@ 300 r@ 6 + rect
  ink> pad c!  7 colour  250 r> pad 1 draw-text ;
: mark ( c -- )                          \ at the colour that Space paints
  colour  1 solid  240 pink @ 8 * 101 +  246 over 4 +  rect ;
: hint ( -- )                            \ less than a row: the console
  0 29 cursor!  ." x " px @ .  ." y " py @ .     \ must not scroll
  ."  0-9 a-f .  Space  Tab pick  Esc " ;

\ ---- Keys -----------------------------------------------------------------
: step ( -- )   px @ 1+ pw @ 1- min px ! ;
: put ( n -- )   px @ py @ pix!  px @ py @ show-cell  step ;
: down ( -- )   py @ 1+ ph @ 1- min py ! ;
: ink-char? ( c -- f )
  dup [char] 0 [char] : within  swap [char] a [char] g within  or ;
: pixel-key ( c -- )
  dup 1 = if px @ 1- 0 max px ! then
  dup 4 = if step then
  dup 23 = if py @ 1- 0 max py ! then
  dup 19 = if down then
  dup 13 = if 0 px ! down then
  dup 9 = if px @ py @ pix@ pink ! then
  dup bl = if pink @ put then
  dup [char] . = if 0 put then
  dup ink-char? if dup >ink dup pink ! put then
  drop ;
: pixels ( -- )                          \ the picture at the editor's line
  text-load if ." The text can not be read" cr back exit then
  work-line @ line> cur !
  find-pic 0= if ." No picture at the cursor: its rows start with | " cr
    back exit then
  room 2400 u< if ." No room: the picture editor needs 2400 bytes" cr
    back exit then
  find-inks  pstart @ pbuf plen @ text>  false pdirty !
  true lores? !  0 scr-set drop  12 emit  set-inks   \ the Neo's own
                                         \ screen, also under con80.fs
  224 pw @ ph @ max / 14 min zoom !  0 px !  0 py !  1 pink !
  ph @ 0 do  pw @ 0 do  i j show-cell  loop loop
  16 0 do i swatch loop
  begin
    7 frame-cell  7 mark  hint  key  0 frame-cell  0 mark
  dup 27 <> while  pixel-key  repeat drop
  palette-reset  false lores? !  page    \ the console again
  pdirty @ 0= if exit then               \ the screen took the text: read
  text-load if ." The text can not be read again: not saved" cr back exit then
  pbuf pstart @ plen @ >text  0 wlen !
  text-save if ." Not saved" cr back then ;
px-nc @ nc-limit !
