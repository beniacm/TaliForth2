\ edit.fs - a small IDE for Tali Forth 2 on the Neo6502: a full screen
\ editor for a source file, 80 columns, with the Forth console under it.
\ What you write can be run at once, a line or a block at a time.
\   edit stars.fs          edit   goes back to the last file and line
\ It is an overlay (see neo-min.fs): made once with  need edit , it comes
\ into the top of the memory when  edit  is typed (19 KB, with syntax.fs
\ and pixels.fs) and leaves it when the editor is left, so Esc R runs a
\ program with all the memory.  While it is on, no other overlay comes in.
\ Typing: arrows, Home, End, Page Up/Down, Backspace, Delete, Enter (keeps
\ the indent), Tab, Ctrl+K takes lines out, Ctrl+U puts them back before
\ the line, Ctrl+E runs the line.  Esc: the commands (the last row says
\ so) until  i  or an arrow key goes back to typing.  As in vi, with a
\ count before them if wanted (3dd 5yy 12G 4x):
\   dd yy  take out, copy lines   p  put them after the line   x  a char
\   u  undo the last line change, dd or p   /text  find   n  find next
\   G  go to a line (asks; Enter: the end)   :12  go to line 12
\   :w save  :q leave  :q! leave unsaved  :wq :x or X  save and leave
\   :e name  another file (asks to save)   :ls or :e  the .fs files
\   :s/old/new/  in the line   :%s/old/new/  in the whole file
\ And the editor's own (lower case too, where vi has no such key):
\   R save, leave and run it   E run the line   B run the block (the
\     lines up to empty ones)   C the console: Forth there, Esc is back
\   S save  Q leave  F find  N next  W where the file first has the word
\   P paint the picture   H help for the word   ? these keys
\   L where the word under the cursor is defined (locate.fs; 1-9 opens it)
\   A run it, save it as an app and start that (asks first; the app
\     starts with the last line's first word, as  play  in new files)
\ After R  edit  is back at the line, or at the line that failed; the
\ last error is in the status line.

\ What is run is typed into the console for you, so it does what typing
\ it would do.  A program that takes the screen (a game) can be started
\ from the console: it gets the keys it asks for, and the editor is back
\ when it ends.  When a line fails the rest of a block is not run and the
\ cursor is put on that line.  The row between text and console shows
\ the numbers on the stack.
\ The text is not in Forth's memory: it is in the video RAM, after the
\ screen (29696 bytes at most: tmax), so a large file can be edited while its
\ program stays loaded.  A program that takes the screen takes the text
\ with it: so the file is saved by itself before anything is run from it
\ (a line, a block, the console, the picture editor), if it has changed,
\ and is read again when the screen comes back.

decimal
variable edit-nc   nc-limit @ edit-nc !   0 nc-limit !   \ small code
wordlist constant edit-wl                \ its words are in a list of their
edit-wl set-current  edit-wl >order      \ own: only  edit  is added to Forth

3  4 api: file-open ( c-addr u mode ch -- ior )   0 b, 3 b, 1 s, ;in ior, ;api
3  5 api: file-close ( ch -- ior )   0 b, ;in ior, ;api
3  8 api: file-read ( addr u ch -- u' ior )   0 b, 3 w, 1 w, ;in 3 w, ior, ;api
3  9 api: file-write ( addr u ch -- u' ior )   0 b, 3 w, 1 w, ;in 3 w, ior, ;api
5 68 api: scr-set ( regs -- ior )   0 w, ;in ior, ;api
3  7 api: file-tell ( ch -- d ior )   0 b, ;in 1 d, ior, ;api
3 17 api: dir-open ( c-addr u -- ior )   0 s, ;in ior, ;api
3 18 api: dir-read ( buf -- d attr ior )   0 w, ;in 2 d, 6 b, ior, ;api
3 19 api: dir-close ( -- ior )   ;in ior, ;api

49 constant rows                         \ of text; then a row for news, and
                                         \ the console in those below
variable tend                            \ the end of the text
variable cur    variable top             \ the cursor, the first line shown
variable want   variable left            \ column wanted, columns scrolled
variable dirty  variable line#
variable redo                            \ to draw: 2 all, 1 the cursor's row
create what 34 allot   0 what c!         \ what F looks for, counted
create hw 32 allot                       \ a word for help, the start word
create err 64 allot   variable err#      \ the last error, for the status
create kb 256 allot   variable kb#       \ what Ctrl+K took, for Ctrl+U
variable prevk   variable kpre           \ the key before

\ ---- The keyboard and the screen as Forth has them when the editor
\ starts, before it puts itself in their place (see the end): Tali's own,
\ or those of the remote console -------------------------------------------
variable out0   variable in0
assembler-wordlist >order
here  out0 jmp.i  constant >out0
here  in0 jmp.i  constant >in0
: emit0 ( c -- )   [ 0 lda.zx  inx inx  >out0 jsr ] ;
: key ( -- c )   [ >in0 jsr  dex dex  0 sta.zx  1 stz.zx ] ;
previous

: umin ( u1 u2 -- u )   2dup u< if drop else nip then ;
: >fwd ( -- a )   here 1- ;
: fwd> ( a -- )   here over 1+ - swap c! ;

\ ---- The text: in the video RAM, after the screen.  A place in it is an
\ offset: at 0 is a line feed, the text starts at 1 and ends with a line
\ feed.  What is read of it comes through a window of 512 bytes here ------
$2800 constant t0                        \ where it starts in the video RAM
\ Mode 8 writes its fonts and colour tables to the video RAM from 39936
\ on, every frame (the firmware's LAY8Frame): the text must end below.
39936 t0 - constant tmax                 \ the most it can be: 29696 bytes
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
  fresh  work$ +s  dirty @ if s"  *" +s then
  s"    line " +s  line# @ 1+ +n  s" col " +s  ccol 1+ +n
  err# @ if s"   " +s  err err# @ +s  rows row! exit then
  s"   " +s  tend @ 1- +n  s" bytes, " +s  room +n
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
: kill-line ( -- )                      \ the line goes to kb: one Ctrl+K
  cur @ bol cur!  cur @ eol 1+ tend @ 1- umin  cur @ -  >r   \ after the
  kpre @ 11 <> if 0 kb# ! then           \ other adds to it
  cur @  kb kb# @ +  r@ 256 kb# @ - min  dup kb# +!  text>
  cur @ r@ +  cur @  tend @ cur @ - r@ -  vmove
  r> negate tend +!  0 wlen !  true dirty ! ;

\ ---- Moves ----------------------------------------------------------------
: yank ( -- )                           \ Ctrl+U: kb before this line
  cur @ bol cur!  kb# @ 0 ?do kb i + c@ ins loop ;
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
: to-top ( -- )
  tbuf dup cur ! top !  0 want !  0 left !  0 line# !  false dirty ! ;
: reload ( -- f )                        \ after a program had the screen:
  text-load if false exit then           \ the same text, the same place
  cur @ tend @ 1- umin cur !  top @ cur @ umin bol top !
  tbuf cur @ lfs line# !  true ;
: save ( -- f )                          \ true: the file has the text
  work$ 3 7 file-open ?dup 0= if
    0  tbuf begin dup tend @ u< while      ( ior off )
      dup peek  wend over -  tuck 7 file-write  nip   ( ior off k ior' )
      ?dup if nip nip nip tend @ else + then
    repeat drop
    7 file-close drop
  then
  ?dup if fresh s" Not saved: error " +s +n rows row!  false
  else false dirty !  s" Saved" say  true then ;
: safe ( -- f )   dirty @ if save else true then ;   \ before the text may go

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
: go ( -- )                             \ nothing typed: the last line
  s" Line: " ask  dup 0= if 2drop tend @ 1- bol cur! exit then
  0 0 2swap >number 2drop drop  1- 0 max line> cur! ;
variable leaving                         \ 1 leave, 2 leave and load
variable mode                            \ 0 the text, 2 the console, 3 leaving
variable fp   variable fe                \ what is typed for you: next, end
variable fl   variable fed               \ the line being run, lines so far
variable fstart                          \ a line is about to start
variable fram                            \ what is run is in Forth's memory
: no-pixels ( -- )   s" The picture editor is not loaded" say  key drop ;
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
\ ---- Undo: the last line changed, as it was; or what dd or p did ------
create ub 256 allot   variable ub#      \ the line as it was
variable uoff   variable utype   variable un   \ where, what was done, size
: usnap ( -- )                           \ before a change to the line
  cur @ bol  dup uoff @ = utype @ 1 = and if drop exit then
  dup uoff !  1 utype !  dup eol over - 256 min dup ub# !  ub swap text> ;
: undo ( -- )
  utype @ 1 = if  uoff @ cur!  cur @ eol cur @ - 0 ?do del loop
    ub# @ 0 ?do ub i + c@ ins loop  then
  utype @ 2 = if  uoff @ cur!  yank  then
  utype @ 3 = if  uoff @ cur!  un @ 0 ?do del loop  then
  uoff @ cur!  0 utype ! ;

\ ---- vi's commands, after Esc: a count, dd yy p x u / n G and : lines -----
variable cnt
: cnt1 ( -- n )   cnt @ 1 max ;
: dd ( -- )   cur @ bol uoff !  2 utype !  0 kpre !
  cnt1 0 ?do kill-line  11 kpre ! loop ;
: yy ( -- )
  cur @ bol  dup cnt1 0 ?do dup tend @ u< if eol 1+ then loop  over -
  256 min dup kb# !  kb swap text>  0 utype ! ;
: put-after ( -- )   cur @ eol 1+ tend @ umin cur!  cur @ uoff !  kb# @ un !
  3 utype !  yank  uoff @ cur! ;
: ls-fs ( -- )                           \ the .fs files, in the console
  s" ." dir-open drop
  begin 32 hw c!  hw dir-read >r 2drop drop r> 0= while
    hw count  dup 3 > if 2dup + 3 - 3 s" .fs" compare 0= else false then
    if type space else 2drop then
  repeat dir-close drop cr ;
: too-big? ( c-addr u -- f )             \ a file the text can not hold
  file-stat 0= if drop 0<> swap tmax 2 - u> or else drop 2drop false then ;
: open ( c-addr u -- )                   \ :e name
  dirty @ if s" Save the changes first? (Y saves, N drops them)" say
    key $DF and  dup [char] Y = if drop save 0= if 2drop exit then
    else [char] N <> if 2drop exit then then then
  2dup too-big? if 2drop s" Too large for the editor (29694 bytes at most)" say
    key drop exit then
  work!  text-load drop  to-top  0 err# !  0 utype ! ;
variable rn   variable rend               \ :s/old/new/ - how many, where to
: slash ( c-addr u -- n )                \ where the first / is, or u
  tuck 0 ?do  dup i + c@ [char] / = if 2drop i unloop exit then  loop drop ;
: subst ( c-addr u end -- )              \ old/new/ from the cursor to end
  rend !  2dup slash  2dup = over 0= or if drop 2drop s" :s/old/new/" say
    key drop exit then
  >r  over r@ 32 min  dup what c!  what 1+ swap move
  r> 1+ /string  2dup slash nip  0 rn !
  begin  cur @ hunt  if dup rend @ u< dup 0= if nip then else false then
  while
    cur!  usnap  what c@ 0 ?do del loop
    2dup bounds ?do i c@ ins loop
    dup what c@ - rend +!  1 rn +!
  repeat 2drop
  fresh rn @ +n s" replaced" +s rows row!  key drop ;
: colon ( -- )                           \ : and a line, as vi has them
  s" :" ask  dup 0= if 2drop exit then
  31 min tuck hw swap move  0 over hw + c!  hw swap      \ (ask: at PAD)
  over c@ [char] 0 [char] 9 1+ within if
    0 0 2swap >number 2drop drop 1- 0 max line> cur! exit then
  over dup 1+ c@ swap c@                 ( a u c2 c1 )
  case
    [char] w of  >r 2drop r> [char] q =  save and if 1 leaving ! then  endof
    [char] x of  drop 2drop  save if 1 leaving ! then  endof
    [char] q of  >r 2drop r> [char] ! = if 1 leaving ! else leave? then  endof
    [char] l of  drop 2drop ls-fs  endof
    [char] e of  drop  dup 2 < if 2drop ls-fs else 2 /string open then  endof
    [char] s of  drop 2 /string  cur @ bol cur!  cur @ eol subst  endof
    [char] % of  drop 3 /string  tbuf cur!  tend @ subst  endof
    >r drop 2drop s" :w :q :q! :wq :x :e name :ls :s/old/new/ :%s :12" say
    key drop r>
  endcase ;

\ What leaves the editor and is typed for it: run, help, an app.  The
\ editor's memory is free then, so overlays can come in; help comes back
\ to the editor after a key.
create cmd 100 allot   variable cmd#
: c+ ( c-addr u -- )   100 cmd# @ - min  cmd cmd# @ + swap  dup cmd# +!  move ;
: cmd-go ( -- )   10 cmd cmd# @ + c!  1 cmd# +!  2 leaving ! ;
: helpx ( c-addr u -- )                  \ help for it, and back
  safe 0= if 2drop exit then
  0 cmd# !  s" help " c+ c+
  s"  cr .( Any key: back to the editor) key drop edit" c+  cmd-go ;
: help-word ( -- )   token 32 min dup 0= if 2drop exit then
  tuck hw swap text>  hw swap helpx ;
: loc-cmd ( -- )                         \ locate the word under the cursor
  token 32 min dup 0= if 2drop exit then
  tuck hw swap text>  safe 0= if drop exit then
  0 cmd# !  s" locate " c+  hw swap c+  cmd-go ;
: skip-bl ( off -- off' )   begin dup tc@ bl = while 1+ repeat ;
: word-at ( off -- off u )   dup begin dup tc@ bl > while 1+ repeat over - ;
: start-word ( -- off u )                \ the first word of the last line
  tend @ 1- bol                          \ that has one and is no comment
  begin
    dup skip-bl  dup tc@ dup 10 <> swap [char] \ <> and
    if nip word-at exit then  drop
    dup tbuf u> while  1- bol
  repeat 0 ;
: as-app ( -- )                          \ run it, save it as an app, start
  start-word 32 min dup 0= if 2drop s" No start word in the last line" say
    key drop exit then
  tuck hw swap text>  >r
  fresh  s" Y: run " +s  work$ stem +s  s" , then export it as an app (start: " +s
  hw r@ +s  s" ) and start that" +s  rows row!
  key $DF and [char] Y <> if r> drop exit then
  safe 0= if r> drop exit then
  0 cmd# !  s" run " c+  work$ c+  s\"  s\" save-app " c+  work$ stem c+
  s"  " c+  hw r> c+  s\" \" evaluate app " c+  work$ stem c+  cmd-go ;
: d-cmd ( -- )   key [char] d = if dd then ;
: y-cmd ( -- )   key [char] y = if yy then ;
: x-cmd ( -- )   usnap cnt1 0 ?do del loop ;
: g-cmd ( -- )   cnt @ if cnt @ 1- line> cur! else go then ;
: wq-cmd ( -- )   save if 1 leaving ! then ;
: s-cmd ( -- )   save drop ;
: r-cmd ( -- )   safe if 0 cmd# !  s" run" c+  cmd-go then ;
: c-cmd ( -- )   safe if 2 mode !
  s" The console: type Forth; Esc goes back to the text" say then ;
: keys-cmd ( -- )   s" edit" helpx ;
: no-cmd ( -- ) ;
\ The commands: the key, 1 if the command level stays, what it does.
\ First as typed; then as a capital, so  r  is  R  (vi's r w b e ... not).
create cmds
  char d c, 1 c, ' d-cmd ,      char y c, 1 c, ' y-cmd ,
  char p c, 1 c, ' put-after ,  char x c, 1 c, ' x-cmd ,
  char u c, 1 c, ' undo ,       char / c, 1 c, ' seek ,
  char n c, 1 c, ' find-next ,  char : c, 1 c, ' colon ,
  char g c, 1 c, ' g-cmd ,      char G c, 1 c, ' g-cmd ,
  char X c, 0 c, ' wq-cmd ,     char P c, 0 c, ' pixels ,
  char i c, 0 c, ' no-cmd ,     27 c, 1 c, ' no-cmd ,
  char ? c, 0 c, ' keys-cmd ,   char S c, 1 c, ' s-cmd ,
  char Q c, 0 c, ' leave? ,     char R c, 0 c, ' r-cmd ,
  char E c, 0 c, ' run-line ,   char B c, 0 c, ' run-block ,
  char C c, 0 c, ' c-cmd ,      char F c, 1 c, ' seek ,
  char N c, 1 c, ' find-next ,  char W c, 0 c, ' where ,
  char H c, 0 c, ' help-word ,  char A c, 0 c, ' as-app ,
  char L c, 0 c, ' loc-cmd ,    char l c, 1 c, ' no-cmd ,   0 c,
: cmd? ( c -- xt stay true | false )
  cmds begin dup c@ while
    2dup c@ = if nip dup 2 + @ swap 1+ c@ true exit then  4 +
  repeat 2drop false ;
: cmd-key ( c -- stay? )                 \ one command
  dup cmd? if rot drop else $DF and cmd? 0= if false exit then then
  >r execute r> leaving @ 0= and ;
variable kpend                           \ a key the menu did not take
: menu ( -- )
  0 cnt !
  begin
    screen
    s" ? keys  i types  dd yy p x u / n G :w :q :e :s  R run C console H help"
    say  key
    dup [char] 0 [char] 9 1+ within  cnt @ 0<> 2 pick [char] 0 <> or  and if
      [char] 0 -  cnt @ 10 * +  cnt !  true
    else
      dup bl < over 27 <> and if kpend ! false
      else cmd-key  0 cnt !  2 redo ! then
    then
  0= until ;

\ ---- Keys -----------------------------------------------------------------
: page-keys ( c -- )
  dup 18 = if rows 1- 0 do up1 loop then
  6 = if rows 1- 0 do down1 loop then ;
: edit-key ( c -- )
  prevk @ kpre !  dup prevk !
  dup bl 127 within  over 8 = or  over 26 = or  over 13 = or  over 9 = or
  if usnap then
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
  dup 21 = if yank  2 redo ! then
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
create pl 64 allot   variable pl#        \ the console's line, as written
create plast 64 allot   variable plast#  \ and the one before
: pane-nl ( -- )
  pl# @ if pl plast pl# @ move  pl# @ plast# !  0 pl# ! then
  0 pcol !  prow @ 59 < if 1 prow +! exit then
  rows 2 + 80 * $80  rows 1+ 80 * $80  58 rows - 80 *  blit drop
  fresh 59 row! ;
: pane-emit ( c -- )
  regs c@ 8 <> if emit0 exit then        \ (the picture editor's screen)
  dup 10 = over 13 = or if drop pane-nl exit then
  dup 8 = if drop pcol @ 1- 0 max pcol ! exit then
  dup bl < if drop exit then
  dup bl > if dup last2 @ 8 lshift + last2 ! then
  pl# @ 64 < if dup pl pl# @ + c!  1 pl# +! then
  ch c!  ch prow @ 80 * pcol @ + 1 >scr
  1 pcol +!  pcol @ 80 = if pane-nl then ;
: ok? ( -- f )   last2 @ dup $6F6B = swap $6564 = or ;    \ "ok", "compiled"
: pane-cursor ( -- )
  pcol @ prow @  2dup 80 * + cobj 4 + !  8 * cobj 2 + !  8 * cobj !  flip ;

variable kdepth   variable sbase   variable cal    \ the stack under a key
variable rbase                           \ the return stack there
assembler-wordlist >order
: rsp ( -- n )   [ dex dex  $B0 stx.z  tsx txa  $B0 ldx.z  0 sta.zx  1 stz.zx ] ;
previous
: snap ( -- )
  depth kdepth @ - dup sdepth !
  3 min 0 max 0 ?do i kdepth @ + pick stk i cells + ! loop ;   \ (under Forth's own)
: err! ( -- )                           \ the error, for the status line
  pl# @ if pl pl# @ else plast plast# @ then  dup err# !  err swap move ;
: fed-done ( -- )                        \ the lines were run: how did it go
  0 fed !  mode @ 3 = if exit then
  ok? if 0 err# ! else err! then
  ok? if fe @ tend @ 1- umin bol cur! else fl @ cur! then ;
: line-start ( -- )                      \ stop if the last one failed
  0 fstart !
  fed @ if ok? 0= if fp @ fe ! exit then then
  fp @ fl !  1 fed +! ;
: editing ( -- )
  snap  2 redo !
  begin  screen  0 redo !  kpend @ ?dup if 0 kpend ! else key then edit-key
    leaving @  mode @ or  fp @ fe @ u< or  until ;
variable ran                             \ a line was given to Forth
: lost? ( -- f )                         \ the screen: its frames stand still
  regs 5 + c@  20 ms  regs 5 + c@ = ;    \ when a program took another mode
: gone ( -- )   in0 @ input !  0 stay !  -tools ;       \ its memory is free
: leave-ide ( -- )
  line# @ work-line !  out0 @ output !  screen-off ;
: run-file ( -- )                        \ run, typed for you: its last
  leave-ide                              \ letter is the last thing done here
  cmd dup cmd# @ + run-lines  true fram !  3 mode !  0 leaving ! ;
: back-on ( -- f )                       \ a program had the screen, and
  screen-on  reload dup if 2 redo ! screen exit then    \ with it the text
  leave-ide  gone  0 fp !  0 fe !
  ." The text of " work$ type ."  could not be read again" cr ;
: ide-key ( -- c )
  cal @ if  rsp rbase !  depth sbase @ - kdepth !  0 cal ! then
  rsp rbase @ <> if key exit then        \ a program asks, not the command line
  begin
    ran @ if  0 ran !
      mode @ 3 <> if lost? if back-on 0= if 13 exit then then then  then
    fp @ fe @ u<  fstart @ and if line-start then
    fp @ fe @ u< if
      fp @ fram @ if c@ else tc@ then  1 fp +!
      dup 10 = if drop 13  true fstart !  true ran !
        mode @ 3 = if gone then  then  exit
    then
    fed @ if fed-done then
    mode @ 2 = if
      pane-cursor  key dup 27 <> if dup 13 = ran !  exit then  drop 0 mode !
    then
    editing
    leaving @ 1 = if leave-ide  gone  13 exit then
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

' fload 7 + @  ' fload 6 + c@ $9C = and constant fdepth   \ FLOAD's files
: at-error ( -- )                        \ a run that ended with an error:
  fdepth 0= if exit then                 \ its file is still open, just
  fdepth c@ 0= if exit then              \ after the line that failed
  1 file-tell nip if drop exit then
  1- 0 max tbuf +  tend @ 1- umin bol cur!
  fdepth c@ 1 > if s" Stopped here: an error in a file this line loads"
  else s" Stopped here: an error in this line" then  dup err# !  err swap move
  fdepth c@ 1+ 1 do i file-close drop loop  0 fdepth c! ;
forth-wordlist set-current
: edit ( "name" -- )                     \ without a name: the last file
  parse-name dup if
    work!  0 work-line !
  else 2drop then
  work$ nip 0= if ." edit name.fs" exit then
  work$ too-big? if ." It is too large: " tmax 2 - . ." bytes at most" cr exit then
  screen-on  s" Reading" say
  text-load ?dup if
    screen-off  1 = if ." It is too large: " tmax 2 - . ." bytes at most"
    else ." It can not be read" then exit then
  to-top  work-line @ line> cur!  0 err# !  at-error
  0 leaving !  0 mode !  0 fed !  0 fp !  0 fe !  0 last2 !
  0 ran !  0 fstart !  0 fram !  depth sbase !  true cal !
  output @ out0 !  input @ in0 !
  ['] emit-a output !  ['] key-a input !
  tool0 @ stay ! ;                       \ an overlay: it stays while it is on
previous

edit-nc @ nc-limit !
fload syntax.fs
fload pixels.fs
