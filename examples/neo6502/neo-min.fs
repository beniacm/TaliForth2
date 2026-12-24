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
\ A program that takes the whole screen in another mode (layers.fs) sets
\ this; when Forth then writes something (an error, the prompt) the
\ console takes the screen back first.
variable away   0 away !

\ ---- Tools: words that are needed only while files load -----------------
\   1200 tools  ...definitions...  tools-end name
\ compiles what is between to the top of the free memory, where 1200
\ bytes are kept for it ( name  is a word that marks the place).  -tools
\ takes all such words out of the dictionary and gives the memory back;
\ what was made with them stays.  room  is the free memory below them:
\ use it instead of  unused .  All of it is for the Forth word list.
variable tool0   0 tool0 !               \ where they start; 0: none
variable tool-top   variable tool-h
create tooling 0 c,                     \ they are being compiled
variable stay   0 stay !                 \ where tools start that are in use:
  \ their names go, their memory is kept until this is 0 (the editor)
here unused + constant mem-end           \ the end of all memory for words
useraddr @ 10 + constant newest          \ here Tali has the newest word
: here! ( addr -- )   [ ' here 3 + c@ ] literal ! ;   \ ALLOT moves it by
  \ less than 32768 only
: room ( -- u )   tool0 @ ?dup if here - else unused then ;
: tools ( n -- )
  tool0 @ ?dup 0= if mem-end then  dup tool-top !
  swap - dup tool0 !  here tool-h !  here!  1 tooling c! ;
: tools-end ( "name" -- )
  here tool-top @ u> if
    ." Tools: " here tool0 @ - u. ." bytes are needed" cr abort then
  tool-h @ here!  0 tooling c!  create ;
: tool? ( nt -- f )   dup tool0 @ u< 0=  swap mem-end u<  and ;
\ The walks over the word list are in code ($26 $27: the word; Tali's
\ temporary cells): before, -tools and an overlay's check take a few
\ milliseconds for a list of 1000 words, not a tenth of a second.
assembler-wordlist >order
100 tools
variable lt
: t! ( -- )   here lt ! ;   : t@ ( -- a )   lt @ ;
: >w ( -- a )   here 1- ;   : w> ( a -- )   here over 1+ - swap c! ;
tools-end walk-tools
create m-end mem-end ,                  \ (a cell: save-app sees no number)
: (bef) ( -- )                           \ the word before the one in $26
  [ $26 lda.zi  1 and.#  0 beq >w
      2 ldy.#  $26 lda.ziy  pha  iny  $26 lda.ziy  $27 sta.z  pla  $26 sta.z
      0 bra >w
    swap w>
    2 ldy.#  $26 lda.ziy  $26 cmp.z  $26 sta.z  0 bcc >w  $27 dec.z  w>
    w> ] ;  never-native
: (tool?) ( -- )                         \ A: 1 if the word in $26 is a tool
  [ sec  $26 lda.z  tool0 sbc  $27 lda.z  tool0 1+ sbc  0 bcc >w
    sec  $26 lda.z  m-end sbc  $27 lda.z  m-end 1+ sbc  0 bcs >w
    1 lda.#  0 bra >w
    rot w> swap w>  0 lda.#
    w> ] ;  never-native
: before ( nt -- nt' )                   \ the word before it in its list
  [ 0 lda.zx  $26 sta.z  1 lda.zx  $27 sta.z  ' (bef) jsr
    $26 lda.z  0 sta.zx  $27 lda.z  1 sta.zx ] ;  never-native
: (seek) ( nt1 nt -- f )                 \ nt1 is nt or a word before it
  [ 0 lda.zx  $26 sta.z  1 lda.zx  $27 sta.z  inx inx
    t!
    $26 lda.z  0 cmp.zx  0 bne >w  $27 lda.z  1 cmp.zx  0 bne >w
      $FF lda.#  0 sta.zx  1 sta.zx  0 bra >w
    rot w> swap w>
    $26 lda.z  $27 ora.z  0 bne >w
      0 stz.zx  1 stz.zx  0 bra >w
    swap w>
    ' (bef) jsr  t@ jmp
    w> w> ] ;  never-native
: (untool) ( nt -- )                     \ the tools out of the list below nt
  [ 0 lda.zx  $24 sta.z  1 lda.zx  $25 sta.z  inx inx
    t!
    $24 lda.z  $25 ora.z  0 beq >w
    sec  $24 lda.z  m-end sbc  $25 lda.z  m-end 1+ sbc
    0 bcs >w
    $24 lda.z  $26 sta.z  $25 lda.z  $27 sta.z  ' (bef) jsr  ' (tool?) jsr
    0 bne >w
      $26 lda.z  $24 sta.z  $27 lda.z  $25 sta.z  t@ jmp
    w>
    here  ' (bef) jsr  ' (tool?) jsr  0 beq >w  swap jmp  w>
    2 ldy.#  $26 lda.z  $24 sta.ziy  iny  $27 lda.z  $24 sta.ziy  t@ jmp
    w> w> ] ;  never-native
previous
\ The kernel's name cache must hear of words taken out of the middle of a
\ word list (an older kernel has none).
s" rehash" find-name 0=  s" : rehash ( -- ) ;" rot and  evaluate
: -tools ( -- )
  tooling c@ if tool-h @ here! then  0 tooling c!    \ left in the middle
  tool0 @ 0= if exit then
  newest @ begin dup tool? while before repeat  dup newest !
  (untool)  stay @ tool0 !  rehash ;
\ What MARKER keeps of the word list must not have tools in it: they go.
: marker ( "name" -- )   -tools postpone marker ;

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
\ one tool set, and its name has up to 16 letters.  With too little memory left for an overlay
\ it says so and the word stays unknown.
\ From kernel-id to frame-irq: the overlay words; save-app never follows
\ them from a number (keep the two names at the ends)
: kernel-id ( -- u )   ['] cold ['] abort + ;
create o-name 18 allot   variable o-src
: +ext ( c-addr1 u1 c-addr2 u2 -- pad u3 )   \ one after the other, at PAD
  2swap >r pad r@ move  tuck pad r@ + swap move  pad swap r> + ;
: o-name! ( c-addr u -- )               \ (in lower case, as the files are)
  2dup + 1- c@ [char] : = +  16 min  dup o-name c!  o-name 1+ swap move
  o-name count over + swap ?do
    i c@ [char] A [char] Z 1+ within if i c@ 32 + i c! then  loop ;
: o-src! ( -- )                          \ what an overlay must fit
  o-name count s" .fs" +ext file-stat >r 2drop r> if drop 0 then
  kernel-id + o-src ! ;
\ The file: a mark ( o-src and where the file goes), the first and last
\ word of the tools, the word that was the last one below them, then the
\ tools.
: (ovl) ( -- n )   \ name.ovl in: -1 done, 0 no such file, 1 no fit, 2 no
  stay @ if 3 exit then                  \ room, 3 the room is in use
  o-name count s" .ovl" +ext file-stat
  if drop 2drop 0 exit then
  drop  over 9 u< or  if drop 0 exit then
  o-src!  -tools  dup 300 + unused u> if drop 2 exit then
  mem-end swap - >r
  o-name count s" .ovl" +ext r@ file-load
  r@ @  o-src @ r@ +  <> or 0= if
    r@ 6 + @  newest @ (seek) if
      newest @  r@ 2 + @ 2 + !  r@ 4 + @ newest !
      r> 8 + tool0 !  -1 exit
    then
  then  r> drop 1 ;
: make ( n -- )     \ the files use this line's buffer: kept in a file
  dup 3 = if drop exit then              \ (the memory is all for the
  2 = if ." No room for " o-name count type        \ overlay),
    s" -wifi" find-name if ." : -wifi first" then cr exit then
  \ for kernels before 23 December 2026: newer ones read it again
  source s" ovl.tmp" file-save drop  s" fload ovlmake.fs" evaluate
  s" ovl.tmp" source drop file-load drop ;
: overlay ( "name" -- )
  parse-name o-name!  (ovl) dup 0< if drop else make then ;
: need ( "name" -- )                     \ makes name.ovl if there is none
  parse-name o-name!  o-name count s" .ovl" +ext file-stat >r 2drop drop r>
  if (ovl) dup 0< if drop else make then  -tools then ;
: opt? ( c-addr u -- f )   4 =  swap dup @ $706F =  swap 2 + @ $3A74 =  and and ;
: missing ( c-addr u -- c-addr u false | true )   \ Tali asks this
  over c@ [char] A u< if  over c@ [char] + <>          \ a number (but
    2 pick 1+ c@ [char] A u< or  if false exit then  then  \ +field )
  tooling c@ if false exit then                        \ tools being made
  s" -ovlmake" find-name if false exit then            \ or an overlay
  2dup o-name!  (ovl) dup 0= if exit then  dup 0> if make else drop then
  2dup find-name ?dup 0= if
    2dup opt? if 2drop : true exit then  \ no optimizer now: as  :  then
    false exit then
  nip nip name>int execute  state @ 0= if -tools then  true ;
' missing newest 36 + !

\ ---- The file in work: for  run  and the editor (edit.fs) ---------------
\   run stars.fs     loads the file, after its old program went out of the
\                    memory: the word -stars is run, if the file made it
\                    with  marker  the last time
\   run              the last file again
create work 72 allot   s" fload " work 1+ swap move  6 work c!
variable work-line                       \ the editor's line in it
: work$ ( -- c-addr u )   work count 6 /string ;      \ its name
: work! ( c-addr u -- )   64 min  dup 6 + work c!  work 7 + swap move ;
: stem ( c-addr u -- c-addr u' )         \ without what follows a .
  dup 0 ?do  over i + c@ [char] . = if drop i leave then  loop ;
: run ( "name" -- )
  parse-name ?dup if work!  0 work-line ! else drop then
  work$ nip 0= if ." run name.fs" cr exit then
  -tools
  [char] - pad c!  work$ stem 31 min  dup >r  pad 1+ swap move
  pad r> 1+ find-name ?dup if
    dup work u> if name>int execute else drop then  then
  work count evaluate  -tools ;

\ ---- Stopping what runs, and a full memory ------------------------------
\ Ctrl+C stops a program that calls  ?break  in its loop:  frame  of game.fs
\ does, so every game can be stopped.  And  :  looks at the memory first:
\ with less than 1 KB left it says so instead of compiling over the end
\ (Tali itself looks only when ALLOT is used).
\ The watch does both for everything, a loop like  begin again  too:
\     true watch          false watch  switches it off again
\ The firmware then interrupts the 6502 at every frame, 60 times a second.
\ The handler asks for the keys Ctrl and C and compares HERE with the end
\ of the memory, or with the tools above it.  When Ctrl+C is down, or
\ when HERE has gone up and less than 1 KB is left, what was running is
\ given up and Forth says why (for a full memory once, until there is
\ room again: remove something then).  It costs a hundredth of the time.
\ A program with an interrupt handler of its own (hrsplit.fs) gives the
\ vector back when it has done.
1 12 api: frame-irq ( f -- )   0 b, ;in ;api
variable why   variable old-irq
create w-held 0 c,   create w-told 0 c,   create w-key 0 c,
variable w-here   0 w-here !
: stopped ( -- )                         \ the handler jumps here
  s" stop-song" find-name ?dup if name>int execute then
  -tools  why @ 1 = if cr ." Break" abort then
  cr  why @ 2 = if ." Memory full" else ." Tools: more room needed" then
  abort ;
1 2 api: key-state ( keycode -- state modifiers )   0 b, ;in 0 b, 1 b, ;api
: break? ( -- f )   6 key-state $11 and 0<>  swap 0<> and ;   \ Ctrl+C is down
: ?break ( -- )   break? if 1 why ! stopped then ;
: : ( "name" -- )   room 1024 u<  tooling c@ 0= and if 2 why ! stopped then  : ;
  \ (tools: tools-end looks; at their start  room  is 0)
assembler-wordlist >order
: x@ ( -- x )   [ txa  dex dex  0 sta.zx  1 stz.zx ] ;
400 tools
create labs 16 allot                     \ places in the handler, by number
: l! ( n -- )   here swap cells labs + ! ;
: l@ ( n -- a )   cells labs + @ ;
: >f ( -- a )   here 1- ;                \ a branch forward: its offset
: f> ( a -- )   here over 1+ - swap c! ;
tools-end watch-tools
6 l!  why sta  $ff00 stz  cld  cli       \ go, the reason in A: to Forth
      x@ depth 1- 2* + ldx.#  ' stopped jmp
0 l!  w-told stz                         \ fine
1 l!  $ff00 stz  ply  plx  pla  rti      \ out: the interrupt is answered
5 l!  w-told ldx  0 beq >f  1 l@ jmp  f>     \ trouble: said already?
      w-told sta  6 l@ jmp
create watch-irq
  pha  phx  phy
  tsx  $104 lda.x  $10 and.#  0 beq >f   \ a BRK goes where it went before
    ply  plx  pla  old-irq jmp.i
  f>
  10 ldx.#  2 l!  $ff01 lda.x  pha  dex  2 l@ <b bpl      \ the API's cells, kept
  6 lda.#  $ff04 sta  2 lda.#  $ff01 sta  1 lda.#  $ff00 sta    \ the key C
  3 l!  $ff00 lda  3 l@ <b bne
  $ff04 lda  0 beq >f  $ff05 lda  $11 and.#  f>  w-key sta      \ with Ctrl
  0 ldx.#  4 l!  pla  $ff01 sta.x  inx  11 cpx.#  4 l@ <b bne
  w-key lda  0 bne >f  w-held stz  f>
  w-key lda  0 beq >f  w-held lda  0 bne >f      \ down, and not before:
    w-held inc  1 lda.#  6 l@ jmp                \ a break
  f> f>
  w-here lda  0 cmp.z  w-here 1+ lda  1 sbc.z      \ has HERE gone up?
  0 lda.z  w-here sta  1 lda.z  w-here 1+ sta
  0 bcc >f  1 l@ jmp  f>                         \ no: nothing to ask
  tool0 lda  tool0 1+ ora  0 beq >f              \ are there tools?
    tooling lda  0 beq >f                        \ being made: in their room?
      tool-top lda  0 cmp.z  tool-top 1+ lda  1 sbc.z
      0 bcc >f  0 l@ jmp  f>
      3 lda.#  5 l@ jmp
    f>
    sec  tool0 lda  0 sbc.z  tool0 1+ lda  1 sbc.z  0 bra >f   \ up to them
  swap f>
  sec  mem-end 255 and lda.#  0 sbc.z  mem-end 8 rshift lda.#  1 sbc.z
  f>                                             \ what is left: 1024 bytes?
  0 bcc >f  4 cmp.#  0 bcc >f  0 l@ jmp  f> f>
  2 lda.#  5 l@ jmp
previous
-tools
$fffe @ old-irq !
: watch ( f -- )                         \ on or off
  [ ' here 2 + c@ $A5 <>  ' here 3 + c@ 0<> or ] literal if drop exit then   \ (another Tali)
  if watch-irq $fffe !  1 frame-irq  [ assembler-wordlist >order cli previous ]
  else [ assembler-wordlist >order sei previous ]  0 frame-irq  old-irq @ $fffe ! then ;
: -neo-min ( -- )   0 newest 36 + !  false watch  -neo-min ;
more-nc @ nc-limit !
cr .( Neo6502 game API words loaded; remove with -neo-min) cr
