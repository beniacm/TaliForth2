\ edit.fs - a full screen editor for source files, 80 x 60 characters,
\ for Tali Forth 2 on the Neo6502 (beniacm firmware, screen mode 8: the
\ screen is in the video RAM and takes nothing of Forth's memory):
\   fload neo-min.fs  fload edit.fs
\   edit stars.fs
\ The file is kept in the free memory.  Load the editor before the program
\ you work on, and let that start with  marker -name  (for name.fs): then
\ the editor takes the old program out of the memory when you edit it.
\ Keys: the arrows, Home, End, Page Up, Page Down, Backspace, Delete,
\ Enter (keeps the indent), Tab (2 spaces), Ctrl+K removes a line, and
\ Esc, then a letter:  S save   X save and leave   Q leave   G go to a
\ line   F find   N find the next   R save, leave and load the file
\ P edit the picture at the cursor (needs pixels.fs).
\ Remove with -edit.

marker -edit
decimal
variable edit-nc   nc-limit @ edit-nc !   0 nc-limit !   \ small code
wordlist constant edit-wl                \ its words are in a list of their
edit-wl set-current  edit-wl >order      \ own: only  edit  is added to Forth

3 16 api: file-stat ( c-addr u -- d attr ior )   0 s, ;in 0 d, 4 b, ior, ;api
5 68 api: scr-set ( regs -- ior )   0 w, ;in ior, ;api

59 constant rows                         \ of text; the last one is for news
variable tbuf   variable tend   variable tmax    \ the text, its end, room
variable cur    variable top             \ the cursor, the first line shown
variable want   variable left            \ column wanted, columns scrolled
variable dirty  variable line#
create name 66 allot                     \ the file, a counted string
create what 34 allot   0 what c!         \ what F looks for, counted

: umin ( u1 u2 -- u )   2dup u< if drop else nip then ;
: >fwd ( -- a )   here 1- ;
: fwd> ( a -- )   here over 1+ - swap c! ;

\ ---- Lines: found in assembler.  A line ends with a line feed; there is
\ one before the text and one at its end ------------------------------------
assembler-wordlist >order
: eol ( addr -- addr' )                  \ the end of its line
  [ -->  0 lda.zxi  10 cmp.#  0 beq >fwd
    0 inc.zx  over <b bne  1 inc.zx  swap <b bra  fwd> ] ;
: bol ( addr -- addr' )                  \ the start of its line
  [ -->  0 lda.zx  2 bne  1 dec.zx  0 dec.zx  0 lda.zxi  10 cmp.#  <b bne
    0 inc.zx  2 bne  1 inc.zx ] ;
: lfs ( addr1 addr2 -- n )               \ line feeds from addr1 to addr2
  [ $B0 stz.z  $B1 stz.z
    -->  2 lda.zx  0 cmp.zx  0 bne >fwd
      3 lda.zx  1 cmp.zx  0 beq >fwd
      swap fwd>
      2 lda.zxi  10 cmp.#  6 bne  $B0 inc.z  2 bne  $B1 inc.z
      2 inc.zx  2 bne  3 inc.zx
      swap <b bra
    fwd>  inx inx  $B0 lda.z  0 sta.zx  $B1 lda.z  1 sta.zx ] ;
previous

\ ---- The cursor -----------------------------------------------------------
: cur! ( addr -- )                       \ counts the lines on its way
  dup cur @ u< if dup cur @ lfs negate else cur @ over lfs then
  line# +!  cur ! ;
: ccol ( -- n )   cur @ dup bol - ;
: crow ( -- n )                          \ its row, if top is above it
  0 top @ begin dup eol cur @ u< while eol 1+ swap 1+ swap repeat drop ;
: aim ( -- )                             \ the screen follows the cursor
  cur @ top @ u< if cur @ bol top ! then
  crow rows 1- - 0 max 0 ?do top @ eol 1+ top ! loop
  ccol dup left @ <  over left @ 79 + >  or
  if 72 - 0 max left ! else drop then ;

\ ---- The screen: mode 8.  The characters are at 0 of the video RAM, the
\ colours at $1400; a row is made here and sent there.  The cursor is the
\ mode's object 0: the cell it is on, shown in other colours ---------------
create regs 96 allot                     \ the mode's registers
create cobj 16 allot                     \ the object
create line 80 allot   variable line-n   \ a row being made
: flip ( -- )   1 regs 1+ c! ;            \ the mode takes what has changed
: >scr ( addr offset u -- )   >r 0 swap $80 r> blit drop ;
: row! ( row -- )   line swap 80 * 80 >scr ;
: fresh ( -- )   line 80 blank  0 line-n ! ;
: +s ( c-addr u -- )
  80 line-n @ - min  line line-n @ + swap  dup line-n +!  move ;
: +n ( u -- )   0 <# #s #> +s  s"  " +s ;
: say ( c-addr u -- )   fresh +s  rows row! ;    \ in the last row
: regs-on ( -- )                         \ mode 8, all black for now
  regs 96 erase  cobj 16 erase
  8 regs c!  -1 regs 6 + !  cobj regs 8 + !  1 regs 10 + c!
  $FF regs 16 + c!  480 regs 19 + !
  2 regs 36 + c!  $FF regs 37 + c!  $1400 regs 44 + !  2 regs 46 + c!
  1 cobj 7 + c!  1 cobj 8 + c!  $10 cobj 9 + c!  2 cobj 11 + c!
  $FF cobj 12 + c!  2 cobj 6 + c!  $80 cobj 9 + c!       \ hidden for now
  regs scr-set drop ;
: screen-on ( -- )                       \ then the text, green on black
  regs-on  fresh  60 0 do i row! loop
  line 80 $02 fill  rows 0 do line i 80 * $1400 + 80 >scr loop
  line 80 $20 fill  line rows 80 * $1400 + 80 >scr
  2 regs 32 + c!  $10 cobj 9 + c!  flip ;
: screen-off ( -- )   0 regs c!  0 scr-set drop  page ;
: show-row ( addr row -- addr' )         \ a line; the address of the next
  >r fresh
  dup tend @ u< if
    dup eol  over left @ + over umin  2dup - 80 min  line swap move  nip 1+
  then  r> row! ;
: show ( -- )   top @  rows 0 do i show-row loop drop ;
: status ( -- )
  fresh  name count +s  dirty @ if s"  *" +s then
  s"    line " +s  line# @ 1+ +n  s" col " +s  ccol 1+ +n
  s"   " +s  tend @ tbuf @ - +n  s" of " +s  tmax @ tbuf @ - +n
  s" bytes    Esc: menu" +s  rows row! ;
: place ( -- )
  ccol left @ -  crow  2dup 80 * + cobj 4 + !  8 * cobj 2 + !  8 * cobj !
  flip ;
: screen ( -- )   aim show status place ;

\ ---- Changes --------------------------------------------------------------
: ins ( c -- )
  tend @ tmax @ u< 0= if drop exit then
  cur @ dup 1+ tend @ cur @ - move  cur @ c!
  1 tend +!  cur @ 1+ cur!  true dirty ! ;
: del ( -- )                             \ the last line feed stays
  cur @ 1+ tend @ u< if
    cur @ 1+ cur @ tend @ cur @ - 1- move  -1 tend +!  true dirty !  then ;
: back ( -- )   cur @ tbuf @ u> if cur @ 1- cur! del then ;
: enter ( -- )                           \ a new line with the same indent
  cur @ bol dup begin dup c@ bl = while 1+ repeat swap -  ccol min
  10 ins  0 ?do bl ins loop ;
: kill-line ( -- )
  cur @ bol cur!  cur @ eol 1+ tend @ 1- umin
  dup cur @ - >r  cur @ tend @ 2 pick - move
  r> negate tend +!  true dirty ! ;

\ ---- Moves ----------------------------------------------------------------
: left1 ( -- )   cur @ tbuf @ u> if cur @ 1- cur! then ;
: right1 ( -- )   cur @ 1+ tend @ u< if cur @ 1+ cur! then ;
: col! ( line -- )   dup eol swap want @ + umin cur! ;
: up1 ( -- )   cur @ bol dup tbuf @ u> if 1- bol col! else drop then ;
: down1 ( -- )   cur @ eol 1+ dup tend @ u< if col! else drop then ;
: line> ( n -- addr )                    \ line n, from 0, or the last
  tbuf @ swap 0 ?do
    eol 1+ dup tend @ u< 0= if drop tend @ 1- bol leave then
  loop ;

\ ---- The file -------------------------------------------------------------
: clean ( -- )                           \ no carriage returns, no tabs
  tbuf @ dup tend @ over - 0 ?do
    dup c@ dup 13 = if drop else
      dup 9 = if drop bl then  2 pick c!  swap 1+ swap  then  1+
  loop drop tend ! ;
: text-load ( -- flag )                  \ false: it does not fit
  here 512 + tbuf !  here unused + 600 - tmax !
  10 tbuf @ 1- c!  tbuf @ tend !
  name count file-stat 0= if             \ else a new file
    drop  0<>  over tmax @ tbuf @ - 2 - u> or if drop false exit then
    name count tbuf @ file-load drop  tbuf @ + tend !  clean
  else drop 2drop then
  tend @ tbuf @ = if 10 else tend @ 1- c@ then
  10 <> if 10 tend @ c!  1 tend +! then
  tbuf @ dup cur ! top !  0 want !  0 left !  0 line# !  false dirty !  true ;
: save ( -- )
  tbuf @ tend @ over - name count file-save
  ?dup if fresh s" Not saved: error " +s +n rows row!
  else false dirty !  s" Saved" say then ;

\ ---- The program that is edited goes out of the memory, to make room:
\ for name.fs the word -name is run, if the file made it with  marker  the
\ last time, and if it is newer than the editor ---------------------------
here constant after-edit
: stem ( c-addr u -- c-addr u' )         \ without what follows a .
  dup 0 ?do  over i + c@ [char] . = if drop i leave then  loop ;
: forget-old ( -- )
  [char] - pad c!
  name count stem 31 min  dup >r  pad 1+ swap move
  pad r> 1+ find-name ?dup if
    dup after-edit u> if name>int execute else drop then  then ;

\ ---- The menu -------------------------------------------------------------
: ask ( c-addr u -- c-addr2 u2 )         \ a question in the last row
  0 >r
  begin
    2dup fresh +s  pad r@ +s  s" _" +s  rows row!
    key dup 13 <> while
    dup 8 = if drop r> 1- 0 max >r else
      dup bl 127 within r@ 32 < and if pad r@ + c!  r> 1+ >r else drop then
    then
  repeat drop 2drop  pad r> ;
: find-next ( -- )
  what c@ if
    cur @ 1+ tend @ over -  what count search if drop cur! else 2drop then
  then ;
: seek ( -- )
  s" Find: " ask  dup if 32 min dup what c! what 1+ swap move else 2drop then
  find-next ;
: go ( -- )
  s" Line: " ask  0 0 2swap >number 2drop drop  1- 0 max line> cur! ;
variable leaving                         \ 1 leave, 2 leave and load
: no-pixels ( -- )   s" For pictures: fload pixels.fs" say  key drop ;
defer pixels   ' no-pixels is pixels     \ the picture editor, if loaded
: leave? ( -- )                          \ asks, if there are changes
  dirty @ if
    s" Not saved. Leave without saving? (Y)" say
    key $DF and [char] Y <> if exit then
  then 1 leaving ! ;
: menu ( -- )
  s" S save  X save, leave  Q leave  R save, run  G line  F find  N next  P picture"
  say
  key $DF and
  dup [char] S = if save key drop then
  dup [char] X = if save 1 leaving ! then
  dup [char] Q = if leave? then
  dup [char] R = if save 2 leaving ! then
  dup [char] G = if go then
  dup [char] F = if seek then
  dup [char] N = if find-next then
  dup [char] P = if pixels then
  drop ;

\ ---- Keys -----------------------------------------------------------------
: page-keys ( c -- )
  dup 18 = if rows 1- 0 do up1 loop then
  6 = if rows 1- 0 do down1 loop then ;
: edit-key ( c -- )
  dup 23 = if drop up1 exit then
  dup 19 = if drop down1 exit then
  dup 18 = over 6 = or if page-keys exit then
  dup 1 = if left1 then
  dup 4 = if right1 then
  dup 20 = if cur @ bol cur! then
  dup 7 = if cur @ eol cur! then
  dup 8 = if back then
  dup 26 = if del then
  dup 13 = if enter then
  dup 9 = if bl ins bl ins then
  dup 11 = if kill-line then
  dup 27 = if menu then
  dup bl 127 within if dup ins then
  drop  ccol want ! ;

\ ---- Edit and run ---------------------------------------------------------
: run ( -- )
  s" fload " pad swap move  name count pad 6 + swap move
  pad name c@ 6 + evaluate ;
forth-wordlist set-current
: edit ( "name" -- )
  parse-name 64 min dup name c! name 1+ swap move  forget-old
  text-load 0= if ." It does not fit in the free memory" exit then
  screen-on
  0 leaving !
  begin  screen  key edit-key  leaving @ until
  screen-off  leaving @ 2 = if run then ;
previous

edit-nc @ nc-limit !
cr .( Editor loaded:  edit name.fs   Remove with -edit) cr
