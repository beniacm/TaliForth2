\ edit.fs - a small IDE for Tali Forth 2 on the Neo6502: a full screen
\ editor for a source file, 80 columns, with the Forth console under it.
\ What you write can be run at once, a line or a block at a time.
\   edit stars.fs          edit   goes back to the last file and line
\ It is an overlay (see neo-min.fs), made once with  need edit : this
\ file, 3.8 KB at the top of the memory while the editor is on.  The
\ editor itself (ide.fs with etext.fs and syntax.fs, 17 KB) is the image
\ ide.img, made by this file the first time it is needed.  With a
\ firmware that has the store (API group 12, functions 7 to 10) the image
\ is kept in the part of it that only those functions reach, and it is
\ in Forth's memory only while the editor's own code runs: the 17 KB
\ below this file are swapped with it then, and are yours the rest of
\ the time; and the 1.5 KB of this file that only start the editor are
\ given back once it is on, so the editor costs 2.4 KB.  With another
\ firmware the image is loaded below this file and stays there while
\ the editor is on, as an overlay (21 KB).  The picture editor pixels.fs
\ is an overlay of its own.  The editor leaves the memory when it is
\ left, so Esc R runs a program with all of it.  While it is on, no
\ other overlay comes in.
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
\   T the backtrace of the last error: the words it came through (bt.fs)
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


\ How it works.  While the editor is on, KEY and EMIT come here (e-key,
\ e-emit).  A key Forth's command line asks for is one the editor gives:
\ the image comes in (one call of the store's swap, with the interrupts
\ off, HERE moved into the image's own room so that PAD and numbers are
\ made there), the editor works until it has a key or a line for Forth,
\ which comes into a buffer here, and the image goes out again.  What
\ Forth writes waits in a buffer here until a line is full, then the
\ image comes in to show it.  A key that a program asks for (KEY from
\ another place on the return stack) is read as usual, without the image.
\ Before each swap the store's copy is checked (its head and tail), and
\ when the editor starts from off also its sum: if it does not fit, it
\ is loaded from ide.img again, or made again.  An error in the editor's
\ own code: the next key takes the image out first.
\ The image: a head ( a mark of what it fits, its size, its words for
\ this file, "ED" ), 336 bytes of room for HERE (PAD is 255 bytes above
\ it; the last two bytes are checked), the words, a tail ( sum, "ED" ).
\ Needs neo-min.fs.

decimal
variable e-nc   nc-limit @ e-nc !   0 nc-limit !
\ Two tool sets: the words that are needed while the editor is on, at the
\ top, and below them those that start it, which give their memory back
\ when it has started.
: e-full? ( -- )   here tool-top @ u> if ." edit.fs: its first tool set is too small" cr abort then ;
2400 tools
tool0 @ constant e-hot                   \ (where they start)
12  8 api: st-read ( u d addr -- ior )   0 w, 2 d, 5 w, ;in ior, ;api
12  9 api: st-swap ( u d addr -- ior )   0 w, 2 d, 5 w, ;in ior, ;api
5 68 api: e-mode! ( regs -- ior )   0 w, ;in ior, ;api
variable e-mode   \ 0 off, 1 on in its place, 2 on from the store, 3 ending
variable e-in     \ the image is in (from the store)
variable e-off    \ the editor has ended: after the keys it gave
variable e-top    variable e-base   variable e-len    \ the image's place
2variable e-sa    variable e-stamp                     \ in the store; mark
variable e-cp     variable e-p      \ HERE and the flags, while it is in
variable e-rb     variable e-cal    \ the return stack at the command line
variable e-in0    variable e-out0   \ KEY and EMIT as they were
80 constant e-kmax   create e-kb e-kmax allot          \ keys for Forth
variable e-k#   variable e-kp
64 constant e-emax   create e-eb e-emax allot          \ what Forth wrote
variable e-e#
create e-hd 10 allot                                   \ a head and tail
create e-regs 96 allot   create e-cobj 16 allot        \ the editor's mode 8:
  \ here, as the firmware reads them all the time (and writes regs 5)
variable e-tab                     \ the image's words, from its head
$4445 constant e-magic                                 \ "ED"
assembler-wordlist >order
here  e-out0 jmp.i  constant >eo
here  e-in0 jmp.i  constant >ei
: e-emit0 ( c -- )   [ 0 lda.zx  inx inx  >eo jsr ] ;
: e-key0 ( -- c )   [ >ei jsr  dex dex  0 sta.zx  1 stz.zx ] ;
: e-rsp ( -- n )   [ dex dex  $B0 stx.z  tsx txa  $B0 ldx.z  0 sta.zx  1 stz.zx ] ;
: e-p@ ( -- p )   [ php pla  dex dex  0 sta.zx  1 stz.zx ] ;
: e-sei ( -- )   [ sei ] ;
: e-cli ( -- )   [ cli ] ;
previous
: e-end ( -- a )   e-top @ -2 and ;                    \ the image ends here
: e-scr ( -- a )   e-base @ 8 + ;                      \ HERE while it is in
: e-can ( -- a )   e-base @ 342 + ;
: e-room ( -- u )   e-in @ if tool0 @ e-cp @ - else room then ;
: e-sum ( -- u )   0  e-end 4 -  e-base @ 8 +  ?do i @ + 2 +loop ;
: e-xchg ( -- )   e-len @ e-sa 2@ e-base @ st-swap drop ;
: e-xin ( -- )                           \ in: the user's bytes to the store
  e-p@ e-p !  e-sei  here e-cp !  e-xchg  true e-in !  e-scr here! ;
: e-out1 ( -- )                          \ out again, if it is in
  e-in @ 0= if exit then
  e-can @ $A55A <>  $A55A e-can !
  e-xchg  0 e-in !  e-cp @ here!  e-p @ 4 and 0= if e-cli then
  if ." (edit: HERE's room overran)" cr then ;
: e-chk ( head tail -- f )              \ they fit what is wanted
  @ e-magic =  over 6 + @ e-magic = and  over 2 + @ e-len @ = and
  swap @ e-stamp @ = and ;
: e-hd@ ( -- f )                         \ the store's copy: head and tail
  8 e-sa 2@ e-hd st-read  2 e-sa 2@ e-len @ 2 - 0 d+ e-hd 8 + st-read
  or 0=  e-hd e-hd 8 + e-chk and ;
: e-stop ( -- )                          \ off: its memory is free again
  e-in0 @ input !  e-out0 @ output !  0 e-mode !  0 stay !  -tools ;
: e-lost ( -- )                         \ a program wrote over the copy
  0 e-mode! drop  e-stop  page ." edit: its copy was overwritten" cr ;
: e-in1 ( -- f )                         \ the image in; false: it is lost
  e-mode @ 2 = if
    e-in @ if true exit then
    e-hd@ 0= if e-lost false exit then  e-xin
  then  e-mode @ 0<> ;
: e-flush1 ( -- )                        \ what Forth wrote, shown
  e-e# @ if  e-eb e-e# @  0 e-e# !
    bounds ?do i c@ e-tab @ 4 + @ execute loop  then ;
: e-flush ( -- )   e-e# @ if e-in1 if e-flush1 e-out1 then then ;
: e-emit ( c -- )
  e-mode @ 3 = if e-emit0 exit then
  e-in @ e-mode @ 1 = or if e-tab @ 4 + @ execute exit then
  dup e-eb e-e# @ + c!  1 e-e# +!
  dup 10 = swap 13 = or  e-e# @ e-emax = or if e-flush then ;
: e-next ( -- c )                        \ the next of the keys for Forth
  e-kb e-kp @ + c@  1 e-kp +!
  e-mode @ 3 = e-kp @ e-k# @ = and if e-stop then ;     \ the last: off
: e-key ( -- c )
  e-in @ if e-out1 then                  \ after an error in its code
  e-cal @ if e-rsp e-rb ! 0 e-cal ! then
  e-rsp e-rb @ <> if e-flush e-key0 exit then          \ a program asks
  e-kp @ e-k# @ u< if e-next exit then
  e-in1 0= if 13 exit then
  e-flush1  e-tab @ 2 + @ execute        \ ide-keys
  e-off @ if  e-in @ if e-sum e-end 4 - ! then  3 e-mode !  then
  e-out1  e-next ;
\ EMIT and KEY call their vectors with the character in A, and want A
\ (EMIT), Y and Tali's temporary cells ($21 to $28) kept.
assembler-wordlist >order
: e-emit-a
  [ dex dex  0 sta.zx  1 stz.zx  pha phy
    $21 lda.z pha  $22 lda.z pha  $23 lda.z pha  $24 lda.z pha
    $25 lda.z pha  $26 lda.z pha  $27 lda.z pha  $28 lda.z pha ]
  e-emit
  [ pla $28 sta.z  pla $27 sta.z  pla $26 sta.z  pla $25 sta.z
    pla $24 sta.z  pla $23 sta.z  pla $22 sta.z  pla $21 sta.z  ply pla ] ;
: e-key-a
  [ phy
    $21 lda.z pha  $22 lda.z pha  $23 lda.z pha  $24 lda.z pha
    $25 lda.z pha  $26 lda.z pha  $27 lda.z pha  $28 lda.z pha ]
  e-key
  [ pla $28 sta.z  pla $27 sta.z  pla $26 sta.z  pla $25 sta.z
    pla $24 sta.z  pla $23 sta.z  pla $22 sta.z  pla $21 sta.z
    0 lda.zx  inx inx  ply ] ;
previous

e-full?  tool-h @ here!  0 tooling c!   \ (as tools-end does)

1500 tools                               \ the start
12  7 api: st-write ( u d addr -- ior )   0 w, 2 d, 5 w, ;in ior, ;api
12 10 api: st-range ( n -- d-start d-end ior )   0 b, ;in 0 d, 4 d, ior, ;api
: e-fsz ( c-addr u -- u )   file-stat if drop 2drop 0 exit then drop drop ;
: e-stamp! ( -- )                        \ what the image must fit: this
  tool0 @ e-top !  kernel-id  s" ide.fs" e-fsz +  s" etext.fs" e-fsz +     \ file's mark,
  s" syntax.fs" e-fsz +  e-top @ 8 - @ +  e-top @ 2 - @ +   \ the sources
  e-stamp ! ;
: e-place ( -- )                         \ below this file
  s" ide.img" e-fsz  dup e-len !  e-end swap - e-base ! ;
: e-store? ( -- f )                      \ the store has room for a copy
  e-len @ 0= if false exit then
  2 st-range if 2drop 2drop false exit then
  2over d-  if drop else e-len @ 2 + u< if 2drop false exit then then
  2dup e-sa 2!  e-len @ 0 d+ 2dup 2>r    \ and is there: an older firmware
  $A55A e-hd !  2 -rot e-hd st-write drop   \ says nothing to functions it
  0 e-hd !  2 2r> e-hd st-read drop  e-hd @ $A55A = ;   \ does not have
: e-good? ( -- f )                       \ the image in its place is right
  e-base @ e-end 2 - e-chk  dup if drop e-sum e-end 4 - @ = then ;
: e-load ( -- f )                        \ ide.img into its place
  s" ide.img" e-fsz e-len @ <> if false exit then
  s" ide.img" e-base @ file-load if false exit then  e-good? ;
\ ---- Making ide.img: idemake.fs, compiled for it ------------------------
create e-wls 36 allot                    \ Tali's word lists, kept
: ide-make ( -- f )                      \ the files use this line's buffer:
  ." Making ide.img" cr                  \ kept in a file, as  make  does
  source s" ovl.tmp" file-save drop
  here >r  newest 2 - e-wls 36 move
  s" fload idemake.fs" evaluate  s" (ide-make)" find-name
  dup if name>int execute then
  e-wls newest 2 - 36 move  r> here!
  s" ovl.tmp" source drop file-load drop ;
: ide-need ( -- )                        \ ide.img made, if it does not fit
  e-stamp! e-place                       \ (where there is room for it)
  e-len @ if  e-base @ here 300 + u< if exit then  e-load if exit then  then
  ide-make drop ;

\ ---- The start ------------------------------------------------------------
: e-ok ( -- true )                      \ the image is in its place
  e-store? if  e-len @ e-sa 2@ e-base @ st-write drop  2 e-mode !  e-xin  true exit then
  1 e-mode !  e-base @ tool0 !  true ;
: e-get ( -- f )                         \ the image in; f: it is
  e-store? if  2 e-mode !
    e-hd@  e-xin  if e-sum e-end 4 - @ = if true exit then then
    e-load if true exit then  e-out1  0 e-mode !
  then
  e-len @ if
    e-base @ here 300 + u< if ." No room for edit: no store in the firmware, "
      here 300 + e-base @ - . ." bytes short" cr false exit then
    e-load if e-ok exit then
  then
  ide-make 0= if false exit then  e-ok ;
: edit ( "name" -- )                     \ without a name: the last file
  parse-name
  0 e-in !  0 e-off !  0 e-k# !  0 e-kp !  0 e-e# !  0 e-mode !
  input @ e-in0 !  output @ e-out0 !
  e-stamp!  e-place
  e-get 0= if 2drop exit then
  e-base @ 4 + @ e-tab !  true e-cal !
  e-tab @ @ execute                      \ ide-start
  if  e-mode @ 2 = if e-hot else tool0 @ then  stay !   \ -tools takes all
    ['] e-key-a input !  ['] e-emit-a output !  e-out1    \ names out, then
                                       \ from the store the start's memory is free
  else  e-out1  e-stop  then ;
tools-end edit-tools
e-nc @ nc-limit !
