\ neo-min.fs - the few extra Neo6502 API words a game needs, for when
\ memory matters: the blitter, the flash store, the graphics RAM and where
\ the sound goes.
\ Instead of neo-more.fs, which has these and all the others (about 2 KB):
\   fload neo-min.fs  fload layers.fs  fload game.fs
\ If neo-more.fs was loaded at the start, remove it first: -neo-more
\ Remove with -neo-min.

marker -neo-min
decimal
variable more-nc   nc-limit @ more-nc !   0 nc-limit !

: api: ( group fn "name" -- )   create swap c, c,  does> api ;
: b, ( n -- )   c, ;              : w, ( n -- )   $80 + c, ;
: d, ( n -- )   $c0 + c, ;        : s, ( n -- )   $20 + c, ;
: f, ( n -- )   $a0 + c, ;        : k, ( v n -- )   $40 + c, c, ;
: ior, ( -- )   $fe c, ;
: ;in ( -- )   $ff c, ;           : ;api ( -- )   $ff c, ;
: api-error ( -- n )   $ff02 c@ ;  \ error code of the last call

\ A file's size and attributes (group 3); ior 0: it is there
3 16 api: file-stat ( c-addr u -- d attr ior )   0 s, ;in 0 d, 4 b, ior, ;api

\ ---- Blitter (group 12) ---------------------------------------------------
\ Addresses are a page and a 16 bit address: page 0 is 6502 RAM, $80 and
\ $81 the screen (offset y*320+x, past 65535 in page $81), $90 the 32 KB
\ graphics RAM.
12  1 api: blit-busy? ( -- f )   ;in 0 f, ;api
12  2 api: blit ( src srcpage dst dstpage u -- ior )
  6 w, 3 b, 4 w, 0 b, 1 w, ;in ior, ;api
12  3 api: blit-rect ( action src-desc dst-desc -- ior )   3 w, 1 w, 0 b, ;in ior, ;api
12  4 api: blit-image ( action desc x y format -- )   7 b, 5 w, 3 w, 1 w, 0 b, ;in ;api

\ The flash store: flash the firmware does not use, pages $A0 up, kept
\ without power.  Read it with blit.  flash! writes 4096 bytes to a
\ multiple of 4096; everything stops meanwhile, and a block wears out
\ after about 100000 writes: for installing things, not for scores.
12  5 api: flash! ( src srcpage dst dstpage -- ior )
  3 b, 4 w, 0 b, 1 w, ;in ior, ;api
12  6 api: flash-pages ( -- n )   ;in 0 b, ;api       \ 64 KB each, 0 none

\ Graphics RAM (32 KB, offsets 0-32767) as a store: for your own sprite
\ and tile images, or for data when no sprites, tiles or images use it.
: >gfx ( addr offset u -- ior )   >r 0 swap $90 r> blit ;   \ RAM to gfx
: gfx> ( offset addr u -- ior )   >r >r $90 r> 0 r> blit ;  \ gfx to RAM

\ ---- Where the sound goes (group 8) --------------------------------------
\ Sound over HDMI is off at the start: a monitor that knows only DVI may
\ lose the picture while it is on.  The buzzer is the board's own sound
\ (and the audio socket).  1 on, 0 off; both give back what is set.
8 10 api: hdmi-sound ( f -- f' )   0 b, ;in 0 b, ;api
8 11 api: buzzer ( f -- f' )   0 b, ;in 0 b, ;api
: sound>hdmi ( -- )   1 hdmi-sound drop  0 buzzer drop ;     \ the monitor only
: sound>buzzer ( -- )   0 hdmi-sound drop  1 buzzer drop ;   \ as at the start

\ ---- The screen ----------------------------------------------------------
\ A program that draws on the Neo's own 320x240 screen sets this while it
\ does: con80.fs (the 80 x 60 console) then leaves all text to the Neo.
variable lores?   0 lores? !

\ ---- Tools: words that are needed only while files load -----------------
\   1200 tools  ...definitions...  tools-end name
\ compiles what is between to the top of the free memory, where 1200
\ bytes are kept for it ( name  is a word that marks the place).  -tools
\ takes all such words out of the dictionary and gives the memory back;
\ what was made with them stays.  room  is the free memory below them:
\ use it instead of  unused .  All of it is for the Forth word list.
variable tool0   0 tool0 !               \ where they start; 0: none
variable tool-top   variable tool-h
here unused + constant mem-end           \ the end of all memory for words
useraddr @ 10 + constant newest          \ here Tali has the newest word
: room ( -- u )   tool0 @ ?dup if here - else unused then ;
: tools ( n -- )
  tool0 @ ?dup 0= if mem-end then  dup tool-top !
  swap - dup tool0 !  here tool-h !  here - allot ;
: tools-end ( "name" -- )
  here tool-top @ u> if
    ." Tools: " here tool0 @ - u. ." bytes are needed" cr abort then
  tool-h @ here - allot  create ;
: tool? ( nt -- f )   dup tool0 @ u< 0=  swap mem-end u<  and ;
: before ( nt -- nt' )                   \ the word before it in its list
  dup c@ 1 and if 2 + @ exit then
  dup 2 + c@  over 255 and over > 0= if 256 - then  swap $FF00 and + ;
: -tools ( -- )
  tool0 @ 0= if exit then
  here tool0 @ u< 0= if tool-h @ here - allot then    \ left in the middle
  newest @ begin dup tool? while before repeat  dup newest !
  begin dup mem-end u< over 0<> and while
    dup before dup tool? if
      begin before dup tool? 0= until  over 2 + !
    else nip then
  repeat drop  0 tool0 ! ;

\ ---- Overlays: a tool set that was compiled once ------------------------
\ A word that is not known, typed or in a file (not inside a definition),
\ is looked for as a file: SEE in see.ovl, OPT: in opt.ovl (a : at the end
\ is left out).  That file is see.fs, a tool set, as it was compiled:
\ it comes in in a second in place of the tools that are loaded, the word
\ runs, and it is taken out again, unless the word has started a
\ definition (then -tools does that, as for any tools).
\     overlay see
\ loads it to stay, and makes see.ovl when there is none.  An overlay that
\ does not fit any more (another Tali, other words below it, see.fs of
\ another size) is made again by itself; that is ovlmake.fs, which
\ compiles see.fs.  Such a file is words and nothing else (no marker), or
\ one tool set, and its name has up to 12 letters.  With too little memory left for an overlay
\ it says so and the word stays unknown.
: kernel-id ( -- u )   ['] cold ['] abort + ;
create o-name 14 allot   variable o-src
: +ext ( c-addr1 u1 c-addr2 u2 -- pad u3 )   \ one after the other, at PAD
  2swap >r pad r@ move  tuck pad r@ + swap move  pad swap r> + ;
: o-name! ( c-addr u -- )
  2dup + 1- c@ [char] : = +  12 min  dup o-name c!  o-name 1+ swap move ;
: o-src! ( -- )                          \ what an overlay must fit
  o-name count s" .fs" +ext file-stat >r 2drop r> if drop 0 then
  kernel-id + o-src ! ;
\ The file: a mark ( o-src and where the file goes), the first and last
\ word of the tools, the word that was the last one below them, then the
\ tools.
: (ovl) ( -- n )   \ name.ovl in: -1 done, 0 no such file, 1 no fit, 2 no room
  o-name count s" .ovl" +ext file-stat
  if drop 2drop 0 exit then
  drop  over 9 u< or  if drop 0 exit then
  o-src!  -tools  dup 300 + unused u> if drop 2 exit then
  mem-end swap - >r
  o-name count s" .ovl" +ext r@ file-load
  r@ @  o-src @ r@ +  <> or 0= if
    r@ 6 + @  newest @  begin 2dup <> over 0<> and while before repeat
    = if
      newest @  r@ 2 + @ 2 + !  r@ 4 + @ newest !
      r> 8 + tool0 !  -1 exit
    then
  then  r> drop 1 ;
: make ( n -- )     \ the files use this line's buffer: kept in mid memory
  2 = if ." No room for " o-name count type cr exit then
  source here unused 1 rshift + swap move  s" fload ovlmake.fs" evaluate
  here unused 1 rshift + source move ;
: overlay ( "name" -- )
  parse-name o-name!  (ovl) dup 0< if drop else make then ;
: missing ( c-addr u -- c-addr u false | true )   \ Tali asks this
  over c@ [char] A u< if false exit then               \ a number
  tool0 @ ?dup if here u> 0= if false exit then then   \ tools being made
  s" -ovlmake" find-name if false exit then            \ or an overlay
  2dup o-name!  (ovl) dup 0= if exit then  dup 0> if make else drop then
  2dup find-name ?dup 0= if false exit then
  nip nip name>int execute  state @ 0= if -tools then  true ;
' missing newest 36 + !
: -neo-min ( -- )   0 newest 36 + !  -neo-min ;
more-nc @ nc-limit !
cr .( Neo6502 game API words loaded; remove with -neo-min) cr
