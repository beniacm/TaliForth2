\ edit.fs - a small IDE for Tali Forth 2 on the Neo6502 (beniacm firmware,
\ screen mode 8): a full screen editor for a source file, 80 columns,
\ with the Forth console under it.  What you write can be run at once,
\ line by line or a block at a time, while the program stays loaded.
\   fload neo-min.fs  fload edit.fs
\   edit stars.fs          edit   goes back to the last file and line
\ Keys: the arrows, Home, End, Page Up, Page Down, Backspace, Delete,
\ Enter (keeps the indent), Tab (2 spaces), Ctrl+K removes a line,
\ Ctrl+E runs the line the cursor is in and goes to the next, and Esc,
\ then a letter:
\   S save      X save and leave    Q leave
\   E run the line                  B run the block: the lines around the
\                                   cursor up to the empty lines
\   C the console: type Forth there, Esc comes back
\   R save, leave, take the old program out and load the file
\   G go to a line    F find    N find the next
\   W the word under the cursor: where the file first has it (in Forth
\     that is where it is made)
\   P edit the picture at the cursor (needs pixels.fs)
\ What is run is typed into the console for you, so it does what typing
\ it would do.  A program that takes the screen (a game) can be started
\ from the console: it gets the keys it asks for, and the editor is back
\ when it ends.  When a line fails the rest of a block is not run and the
\ cursor is put on that line.  The row between text and console shows
\ the numbers on the stack.
\ The text is not in Forth's memory: it is in the video RAM, after the
\ screen (64000 bytes at most), so a large file can be edited while its
\ program stays loaded.  A program that takes the screen takes the text
\ with it: so the file is saved by itself before anything is run from it
\ (a line, a block, the console, the picture editor), if it has changed,
\ and is read again when the screen comes back.
\ Remove with -edit.

marker -edit
decimal
variable edit-nc   nc-limit @ edit-nc !   0 nc-limit !   \ small code
wordlist constant edit-wl                \ its words are in a list of their
edit-wl set-current  edit-wl >order      \ own: only  edit  is added to Forth

3  4 api: file-open ( c-addr u mode ch -- ior )   0 b, 3 b, 1 s, ;in ior, ;api
3  5 api: file-close ( ch -- ior )   0 b, ;in ior, ;api
3  8 api: file-read ( addr u ch -- u' ior )   0 b, 3 w, 1 w, ;in 3 w, ior, ;api
3  9 api: file-write ( addr u ch -- u' ior )   0 b, 3 w, 1 w, ;in 3 w, ior, ;api
3 16 api: file-stat ( c-addr u -- d attr ior )   0 s, ;in 0 d, 4 b, ior, ;api
5 68 api: scr-set ( regs -- ior )   0 w, ;in ior, ;api

49 constant rows                         \ of text; then a row for news, and
                                         \ the console in those below
variable tend                            \ the end of the text
variable cur    variable top             \ the cursor, the first line shown
variable want   variable left            \ column wanted, columns scrolled
variable dirty  variable line#
variable redo                            \ to draw: 2 all, 1 the cursor's row
create name 66 allot                     \ the file, a counted string
0 name c!
create what 34 allot   0 what c!         \ what F looks for, counted

\ ---- The keyboard and the screen as Forth has them, before the editor
\ puts itself in their place (see the end) ---------------------------------
output @ constant out0   input @ constant in0
assembler-wordlist >order
: emit0 ( c -- )   [ 0 lda.zx  inx inx  out0 jsr ] ;
: key ( -- c )   [ in0 jsr  dex dex  0 sta.zx  1 stz.zx ] ;
previous

: umin ( u1 u2 -- u )   2dup u< if drop else nip then ;
: >fwd ( -- a )   here 1- ;
: fwd> ( a -- )   here over 1+ - swap c! ;

\ ---- The text: in the video RAM, after the screen.  A place in it is an
\ offset: at 0 is a line feed, the text starts at 1 and ends with a line
\ feed.  What is read of it comes through a window of 512 bytes here ------
$2800 constant t0                        \ where it starts in the video RAM
64000 constant tmax                      \ the most it can be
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

\ ---- The cursor -----------------------------------------------------------
: cur! ( addr -- )                       \ counts the lines on its way
  dup cur @ u< if dup cur @ lfs negate else cur @ over lfs then
  line# +!  cur ! ;
: ccol ( -- n )   cur @ dup bol - ;
: crow ( -- n )   top @ cur @ lfs ;      \ its row, if top is above it
: aim ( -- )                             \ the screen follows the cursor
  cur @ top @ u< if cur @ bol top !  2 redo ! then
  crow rows 1- - 0 max 0 ?do top @ eol 1+ top !  2 redo ! loop
  ccol dup left @ <  over left @ 79 + >  or
  if 72 - 0 max left !  2 redo ! else drop then ;

\ ---- The screen: mode 8.  The characters are at 0 of the video RAM, the
\ colours at $1400; a row is made here and sent there.  The cursor is the
\ mode's object 0: the cell it is on, shown in other colours ---------------
create regs 96 allot                     \ the mode's registers
create cobj 16 allot                     \ the object
create line 80 allot   variable line-n   \ a row being made
variable prow   variable pcol            \ where the console writes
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
  line 80 $07 fill  60 rows 1+ do line i 80 * $1400 + 80 >scr loop
  rows 1+ prow !  0 pcol !
  2 regs 32 + c!  $10 cobj 9 + c!  flip ;
: screen-off ( -- )   0 regs c!  0 scr-set drop  page ;
defer row-inks   ' drop is row-inks      \ ( row -- ) colours for the row
: show-row ( addr row -- addr' )         \ a line; the address of the next
  >r fresh
  dup tend @ u< if
    dup eol  over left @ + over umin  2dup - 80 min   ( line end from n )
    line swap text>  nip 1+
  then  r> dup row-inks row! ;
create stk 3 cells allot   variable sdepth       \ the stack, as it was
: +stack ( -- )
  sdepth @ dup 0> 0= if drop exit then
  s"   stack: " +s  dup 3 > if s" .. " +s then
  3 min begin dup while
    1- dup cells stk + @  dup abs 0 <# #s rot sign #> +s  s"  " +s
  repeat drop ;
: show ( -- )   top @  rows 0 do i show-row loop drop ;
: status ( -- )
  fresh  name count +s  dirty @ if s"  *" +s then
  s"    line " +s  line# @ 1+ +n  s" col " +s  ccol 1+ +n
  s"   " +s  tend @ 1- +n  s" bytes, " +s  unused +n
  s" free" +s  +stack  rows row! ;
: place ( -- )
  ccol left @ -  crow  2dup 80 * + cobj 4 + !  8 * cobj 2 + !  8 * cobj !
  flip ;
: screen ( -- )                           \ as little as will do
  aim
  redo @ 2 = if show else
    redo @ if cur @ bol crow show-row drop then  then
  status place ;

\ ---- Changes: what follows the cursor is moved by the blitter ------------
: ins ( c -- )
  tend @ tmax u< 0= if drop exit then
  cur @ dup 1+  tend @ cur @ -  vmove
  dup ch c!  ch cur @ 1 >text
  1 tend +!  1 cur +!  0 wlen !
  10 = if 1 line# +! then  true dirty ! ;
: del ( -- )                             \ the last line feed stays
  cur @ 1+ tend @ u< if
    cur @ tc@ 10 <> if 1 redo ! then
    cur @ 1+  cur @  tend @ cur @ - 1-  vmove
    -1 tend +!  0 wlen !  true dirty !  then ;
: back ( -- )   cur @ tbuf u> if cur @ 1- cur! del then ;
: enter ( -- )                           \ a new line with the same indent
  cur @ bol dup begin dup tc@ bl = while 1+ repeat swap -  ccol min
  10 ins  0 ?do bl ins loop ;
: kill-line ( -- )
  cur @ bol cur!  cur @ eol 1+ tend @ 1- umin  cur @ -  >r
  cur @ r@ +  cur @  tend @ cur @ - r@ -  vmove
  r> negate tend +!  0 wlen !  true dirty ! ;

\ ---- Moves ----------------------------------------------------------------
: left1 ( -- )   cur @ tbuf u> if cur @ 1- cur! then ;
: right1 ( -- )   cur @ 1+ tend @ u< if cur @ 1+ cur! then ;
: col! ( line -- )   dup eol swap want @ + umin cur! ;
: up1 ( -- )   cur @ bol dup tbuf u> if 1- bol col! else drop then ;
: down1 ( -- )   cur @ eol 1+ dup tend @ u< if col! else drop then ;
: line> ( n -- addr )                    \ line n, from 0, or the last
  tbuf swap 0 ?do
    eol 1+ dup tend @ u< 0= if drop tend @ 1- bol leave then
  loop ;

\ ---- The file: read and written 512 bytes at a time, through the window --
: +lf ( -- )   10 ch c!  ch tend @ 1 >text  1 tend +! ;
: text-load ( -- n )                     \ 0 done, 1 too large, 2 not read
  0 wlen !  0 tend !  +lf                \ the line feed before the text
  name count file-stat 0= if             \ else a new file
    drop  0<>  over tmax 2 - u> or if drop 1 exit then  drop
    name count 0 3 file-open if 2 exit then
    begin  win 512 3 file-read 0=  over 0<> and  while
      win swap clean  win tend @ 2 pick >text  tend +!
    repeat drop
    3 file-close drop
  else drop 2drop then
  0 wlen !
  tend @ 1- tc@ 10 <>  tend @ 1 = or if +lf then  0 wlen !  0 ;
: to-top ( -- )
  tbuf dup cur ! top !  0 want !  0 left !  0 line# !  false dirty ! ;
: reload ( -- f )                        \ after a program had the screen:
  text-load if false exit then           \ the same text, the same place
  cur @ tend @ 1- umin cur !  top @ cur @ umin bol top !
  tbuf cur @ lfs line# !  true ;
: save ( -- f )                          \ true: the file has the text
  name count 3 3 file-open ?dup 0= if
    0  tbuf begin dup tend @ u< while      ( ior off )
      dup peek  wend over -  tuck 3 file-write  nip   ( ior off k ior' )
      ?dup if nip nip nip tend @ else + then
    repeat drop
    3 file-close drop
  then
  ?dup if fresh s" Not saved: error " +s +n rows row!  false
  else false dirty !  s" Saved" say  true then ;
: safe ( -- f )   dirty @ if save else true then ;   \ before the text may go

\ ---- Before the file is loaded (Esc R) its old program goes out of the
\ memory: for name.fs the word -name is run, if the file made it with
\ marker  the last time, and if it is newer than the editor ---------------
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
: hunt ( off -- off' true | false )      \ where the text has  what  next
  begin dup what c@ + tend @ u> 0= while
    dup window  win wlen @ what count search if
      drop win - + true exit  then
    2drop  wlen @ what c@ - 1+ +
  repeat drop false ;
: find-next ( -- )   what c@ if cur @ 1+ hunt if cur! then then ;
: seek ( -- )
  s" Find: " ask  dup if 32 min dup what c! what 1+ swap move else 2drop then
  find-next ;
: go ( -- )
  s" Line: " ask  0 0 2swap >number 2drop drop  1- 0 max line> cur! ;
variable leaving                         \ 1 leave, 2 leave and load
variable mode                            \ 0 the text, 2 the console, 3 leaving
variable fp   variable fe                \ what is typed for you: next, end
variable fl   variable fed               \ the line being run, lines so far
variable fstart                          \ a line is about to start
variable fram                            \ what is run is in Forth's memory
: no-pixels ( -- )   s" For pictures: fload pixels.fs" say  key drop ;
defer pixels   ' no-pixels is pixels     \ the picture editor, if loaded
: leave? ( -- )                          \ asks, if there are changes
  dirty @ if
    s" Not saved. Leave without saving? (Y)" say
    key $DF and [char] Y <> if exit then
  then 1 leaving ! ;
: run-lines ( from to -- )   fe ! fp !  0 fed !  true fstart ! ;
: run-line ( -- )   safe if cur @ bol  cur @ eol 1+  0 fram !  run-lines then ;
: empty? ( line -- f )   tc@ 10 = ;
: run-block ( -- )                       \ the lines between empty lines
  cur @ bol dup empty? if drop exit then
  safe 0= if drop exit then
  begin dup tbuf u> if dup 1- bol empty? 0= else false then while 1- bol repeat
  cur @ eol 1+
  begin dup tend @ u< if dup empty? 0= else false then while eol 1+ repeat
  0 fram !  run-lines ;
: token ( -- off u )                     \ the word the cursor is in
  cur @ begin dup 1- tc@ bl > while 1- repeat
  dup begin dup tc@ bl > while 1+ repeat over - ;
: whole? ( off u -- f )   over 1- tc@ bl > 0=  -rot + tc@ bl > 0=  and ;
: where ( -- )                           \ the first place that has it
  token 32 min dup 0= if 2drop exit then  dup what c!  what 1+ swap text>
  tbuf
  begin hunt while
    dup what c@ whole? if cur! exit then  1+
  repeat ;
: menu ( -- )
  s" Save  X save+leave  Quit  Run file  E line  Block  Console  Go  Find  Next  Word  Pic"
  say
  key $DF and
  dup [char] S = if save drop key drop then
  dup [char] X = if save if 1 leaving ! then then
  dup [char] Q = if leave? then
  dup [char] R = if safe if 2 leaving ! then then
  dup [char] E = if run-line then
  dup [char] B = if run-block then
  dup [char] C = if safe if
    2 mode !  s" The console: type Forth; Esc goes back to the text" say then then
  dup [char] G = if go then
  dup [char] F = if seek then
  dup [char] N = if find-next then
  dup [char] W = if where then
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
  dup 8 = over 26 = or if 2 redo ! then   \ (1 when it is inside a line)
  dup 8 = if back then
  dup 26 = if del then
  dup 13 = if enter  2 redo ! then
  dup 9 = if bl ins bl ins  1 redo ! then
  dup 11 = if kill-line  2 redo ! then
  dup 5 = if run-line then
  dup 27 = if menu  2 redo ! then
  dup bl 127 within if dup ins  1 redo ! then
  drop  ccol want ! ;

\ ---- The console: Forth's own, shown under the text.  While the editor
\ is on, what Forth writes comes here (EMIT's vector) and what it reads is
\ asked for here (KEY's vector).  Forth's command loop goes on as ever:
\ when it wants a key it gets the next character of the lines that are
\ being run, or the editor works on the text until there are some.  So an
\ error ends up at the command loop as always, and that asks for a key ----
variable last2                           \ the last two letters written
: pane-nl ( -- )
  0 pcol !  prow @ 59 < if 1 prow +! exit then
  rows 2 + 80 * $80  rows 1+ 80 * $80  58 rows - 80 *  blit drop
  fresh 59 row! ;
: pane-emit ( c -- )
  regs c@ 8 <> if emit0 exit then        \ (the picture editor's screen)
  dup 10 = over 13 = or if drop pane-nl exit then
  dup 8 = if drop pcol @ 1- 0 max pcol ! exit then
  dup bl < if drop exit then
  dup bl > if dup last2 @ 8 lshift + last2 ! then
  ch c!  ch prow @ 80 * pcol @ + 1 >scr
  1 pcol +!  pcol @ 80 = if pane-nl then ;
: ok? ( -- f )   last2 @ dup $6F6B = swap $6564 = or ;    \ "ok", "compiled"
: pane-cursor ( -- )
  pcol @ prow @  2dup 80 * + cobj 4 + !  8 * cobj 2 + !  8 * cobj !  flip ;

variable kdepth   variable sbase   variable cal    \ the stack under a key
variable rbase                           \ the return stack there
variable last-line
assembler-wordlist >order
: rsp ( -- n )   [ dex dex  $B0 stx.z  tsx txa  $B0 ldx.z  0 sta.zx  1 stz.zx ] ;
previous
: snap ( -- )
  depth kdepth @ - dup sdepth !
  3 min 0 max 0 ?do i kdepth @ + pick stk i cells + ! loop ;   \ (under Forth's own)
: fed-done ( -- )                        \ the lines were run: how did it go
  0 fed !  mode @ 3 = if exit then
  ok? if fe @ tend @ 1- umin bol cur! else fl @ cur! then ;
: line-start ( -- )                      \ stop if the last one failed
  0 fstart !
  fed @ if ok? 0= if fp @ fe ! exit then then
  fp @ fl !  1 fed +! ;
: editing ( -- )
  snap  2 redo !
  begin  screen  0 redo !  key edit-key
    leaving @  mode @ or  fp @ fe @ u< or  until ;
variable ran                             \ a line was given to Forth
: lost? ( -- f )                         \ the screen: its frames stand still
  regs 5 + c@  20 ms  regs 5 + c@ = ;    \ when a program took another mode
create runbuf 74 allot
: leave-ide ( -- )
  line# @ last-line !  out0 output !  screen-off ;
: run-file ( -- )                        \ fload name, typed for you
  leave-ide  forget-old
  s" fload " runbuf swap move  name count runbuf 6 + swap move
  10 runbuf 6 + name c@ + c!
  runbuf dup name c@ 7 + + run-lines  true fram !  3 mode !  0 leaving ! ;
: back-on ( -- f )                       \ a program had the screen, and
  screen-on  reload dup if 2 redo ! screen exit then    \ with it the text
  leave-ide  in0 input !  0 fp !  0 fe !
  ." The text of " name count type ."  could not be read again" cr ;
: ide-key ( -- c )
  cal @ if  rsp rbase !  depth sbase @ - kdepth !  0 cal ! then
  rsp rbase @ <> if key exit then        \ a program asks, not the command line
  begin
    ran @ if  0 ran !
      mode @ 3 <> if lost? if back-on 0= if 13 exit then then then  then
    fp @ fe @ u<  fstart @ and if line-start then
    fp @ fe @ u< if
      fp @ fram @ if c@ else tc@ then  1 fp +!
      dup 10 = if drop 13  true fstart !  true ran ! then  exit
    then
    fed @ if fed-done then
    mode @ 3 = if 0 mode !  in0 input !  key exit then
    mode @ 2 = if
      pane-cursor  key dup 27 <> if dup 13 = ran !  exit then  drop 0 mode !
    then
    editing
    leaving @ 1 = if leave-ide  in0 input !  13 exit then
    leaving @ 2 = if run-file then
  again ;
\ EMIT and KEY call their vectors with the character in A, and want A
\ (EMIT), Y and Tali's temporary cells ($21 to $28) kept.
assembler-wordlist >order
: emit-a
  [ dex dex  0 sta.zx  1 stz.zx  pha phy
    $21 lda.z pha  $22 lda.z pha  $23 lda.z pha  $24 lda.z pha
    $25 lda.z pha  $26 lda.z pha  $27 lda.z pha  $28 lda.z pha ]
  pane-emit
  [ pla $28 sta.z  pla $27 sta.z  pla $26 sta.z  pla $25 sta.z
    pla $24 sta.z  pla $23 sta.z  pla $22 sta.z  pla $21 sta.z  ply pla ] ;
: key-a
  [ phy
    $21 lda.z pha  $22 lda.z pha  $23 lda.z pha  $24 lda.z pha
    $25 lda.z pha  $26 lda.z pha  $27 lda.z pha  $28 lda.z pha ]
  ide-key
  [ pla $28 sta.z  pla $27 sta.z  pla $26 sta.z  pla $25 sta.z
    pla $24 sta.z  pla $23 sta.z  pla $22 sta.z  pla $21 sta.z
    0 lda.zx  inx inx  ply ] ;
previous

forth-wordlist set-current
: edit ( "name" -- )                     \ without a name: the last file
  parse-name dup if
    64 min dup name c! name 1+ swap move  0 last-line !
  else 2drop then
  name c@ 0= if ." edit name.fs" exit then
  screen-on  s" Reading" say
  text-load ?dup if
    screen-off  1 = if ." It is too large: 64000 bytes at most"
    else ." It can not be read" then exit then
  to-top  last-line @ line> cur!
  0 leaving !  0 mode !  0 fed !  0 fp !  0 fe !  0 last2 !
  0 ran !  0 fstart !  0 fram !  depth sbase !  true cal !
  ['] emit-a output !  ['] key-a input ! ;
previous

edit-nc @ nc-limit !
cr .( Editor loaded:  edit name.fs   Remove with -edit) cr
