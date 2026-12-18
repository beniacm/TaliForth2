\ neo-more.fs - more Neo6502 firmware API words for Tali Forth 2
\
\ The Neo6502 build of Tali has the common API words built in (console,
\ graphics, sprites, sound, controllers, mouse, files; see README.md).
\ This file adds the rest:  fload neo-more.fs   (remove with -neo-more)
\
\ Every word here is a descriptor run by the built-in API engine:
\   group function api: name   <in-specs> ;in <out-specs> ;api
\ The in-specs say where the stack items go, top of stack first; the
\ out-specs what is pushed afterwards, the first one deepest.  The numbers
\ are parameter offsets ($FF04 + offset):
\   n b,  byte          n w,  cell          n d,  double (32 bits)
\   n s,  in: string ( c-addr u ), passed as a counted string
\   v n k,  in: the constant byte v         n f,  out: flag
\   ior,  out: the error code ( 0 = ok )
\ Example: 10 3 api: gpio@ ( pin -- level )  0 b, ;in 0 b, ;api

marker -neo-more
decimal
\ Compile calls instead of inline copies (NC-LIMIT 0): smaller.  Restored
\ at the end.
variable more-nc   nc-limit @ more-nc !   0 nc-limit !

: api: ( group fn "name" -- )   create swap c, c,  does> api ;
: b, ( n -- )   c, ;              : w, ( n -- )   $80 + c, ;
: d, ( n -- )   $c0 + c, ;        : s, ( n -- )   $20 + c, ;
: f, ( n -- )   $a0 + c, ;        : k, ( v n -- )   $40 + c, c, ;
: ior, ( -- )   $fe c, ;
: ;in ( -- )   $ff c, ;           : ;api ( -- )   $ff c, ;
: api-error ( -- n )   $ff02 c@ ;  \ error code of the last call

\ ---- System (group 1) -----------------------------------------------------
1  3 api: basic ( -- )   ;in ;api                  \ leave for BASIC
1  4 api: credits ( -- )   ;in ;api
1  6 api: locale ( c1 c2 -- )   1 b, 0 b, ;in ;api   \ e.g. char D char E
1  7 api: reboot ( -- )   ;in ;api                 \ resets the machine
1 10 api: debug-emit ( c -- )   0 b, ;in ;api       \ to the debug UART
1 11 api: neo-version ( -- major minor patch )   ;in 0 b, 1 b, 2 b, ;api

\ ---- Console (group 2) ----------------------------------------------------
2  4 api: hotkey ( c-addr u n -- ior )   0 b, 2 s, ;in ior, ;api  \ F1..F10
2  8 api: hotkeys ( -- )   ;in ;api                \ list the F-key texts
2 19 api: cursor-show ( flag -- )   0 b, ;in ;api

\ ---- Files (group 3) ------------------------------------------------------
\ Channels 0..7; FLOAD uses 1, the block words 2.  Modes for file-open:
\ 0 read, 1 write, 2 read+write, 3 create (truncate).
3  4 api: file-open ( c-addr u mode ch -- ior )   0 b, 3 b, 1 s, ;in ior, ;api
3  5 api: file-close ( ch -- ior )   0 b, ;in ior, ;api   \ 255: all
3  6 api: file-seek ( d ch -- ior )   0 b, 1 d, ;in ior, ;api
3  7 api: file-tell ( ch -- d ior )   0 b, ;in 1 d, ior, ;api
3  8 api: file-read ( addr u ch -- u' ior )   0 b, 3 w, 1 w, ;in 3 w, ior, ;api
3  9 api: file-write ( addr u ch -- u' ior )   0 b, 3 w, 1 w, ;in 3 w, ior, ;api
3 10 api: file-size ( ch -- d ior )   0 b, ;in 1 d, ior, ;api
3 11 api: file-size! ( d ch -- ior )   0 b, 1 d, ;in ior, ;api
3 16 api: file-stat ( c-addr u -- d attr ior )   0 s, ;in 0 d, 4 b, ior, ;api
3 20 api: file-copy ( c-addr1 u1 c-addr2 u2 -- ior )   2 s, 0 s, ;in ior, ;api
3 21 api: file-attr! ( c-addr u attr -- ior )   2 b, 0 s, ;in ior, ;api
3 22 api: file-eof? ( ch -- f ior )   0 b, ;in 0 f, ior, ;api
3 23 api: (cwd) ( addr max -- ior )   2 b, 0 w, ;in ior, ;api
: cwd ( -- c-addr u )   pad 120 (cwd) drop pad count ;   \ current directory
3 32 api: dir* ( c-addr u -- )   0 s, ;in ;api   \ s" *.fs" dir*

\ ---- Graphics (group 5) ---------------------------------------------------
5  1 api: gfx-defaults ( and or solid size flip -- )
  4 b, 3 b, 2 b, 1 b, 0 b, ;in ;api
5  8 api: draw-tilemap ( x1 y1 x2 y2 -- ior )   6 w, 4 w, 2 w, 0 w, ;in ior, ;api
5 35 api: tilemap ( addr x y -- )   4 w, 2 w, 0 w, ;in ;api
5 36 api: sprite-pixel@ ( x y -- c )   2 w, 0 w, ;in 0 b, ;api

\ ---- Sound (group 8) ------------------------------------------------------
8  2 api: channel-reset ( ch -- )   0 b, ;in ;api
8  8 api: channels ( -- n )   ;in 0 b, ;api

\ ---- Turtle graphics (group 9) --------------------------------------------
9  1 api: turtle ( sprite -- )   0 b, ;in ;api      \ start, using a sprite
9  2 api: turn ( degrees -- )   0 w, ;in ;api       \ right; negative: left
9  3 api: forward ( n colour pen -- )   3 b, 2 b, 0 w, ;in ;api  \ pen 0: up
9  4 api: turtle-hide ( -- )   ;in ;api
9  5 api: turtle-home ( -- )   ;in ;api
9  6 api: turtle-show ( -- )   ;in ;api

\ ---- UEXT connector (group 10) --------------------------------------------
10  1 api: uext-init ( -- )   ;in ;api
10  2 api: gpio! ( level pin -- )   0 b, 1 b, ;in ;api
10  3 api: gpio@ ( pin -- level )   0 b, ;in 0 b, ;api
10  4 api: gpio-mode ( mode pin -- )   0 b, 1 b, ;in ;api  \ 1 in 2 out 3 analogue
10  5 api: i2c! ( value reg device -- )   0 b, 1 b, 2 b, ;in ;api
10  6 api: i2c@ ( reg device -- value )   0 b, 1 b, ;in 0 b, ;api
10  7 api: analog@ ( pin -- 0..4095 )   0 b, ;in 0 w, ;api
10  8 api: i2c? ( device -- f )   0 b, ;in 0 f, ;api
10  9 api: i2c-read ( addr u device -- )   0 b, 3 w, 1 w, ;in ;api
10 10 api: i2c-write ( addr u device -- )   0 b, 3 w, 1 w, ;in ;api
10 11 api: spi-read ( addr u -- )   3 w, 1 w, ;in ;api
10 12 api: spi-write ( addr u -- )   3 w, 1 w, ;in ;api
10 13 api: uart-read ( addr u -- ior )   3 w, 1 w, ;in ior, ;api
10 14 api: uart-write ( addr u -- )   3 w, 1 w, ;in ;api
10 15 api: uart-baud ( d -- )   0 4 k, 0 d, ;in ;api      \ 8N1
10 16 api: uart-emit ( c -- )   0 b, ;in ;api
10 17 api: uart-key ( -- c )   ;in 0 b, ;api
10 18 api: uart-key? ( -- f )   ;in 0 f, ;api

\ ---- Mouse (group 11) -----------------------------------------------------
11  5 api: mouse-cursor ( n -- ior )   0 b, ;in ior, ;api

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
\ Images of your own: a header, then from offset 256 the 16x16 tiles, the
\ 16x16 sprites and the 32x32 sprites, 4 bits a pixel (left pixel in the
\ high nibble, colour 0 transparent): 128 bytes each, 512 for 32x32.
: gfx-header ( tiles sprites16 sprites32 -- ior )
  pad 3 + c!  pad 2 + c!  pad 1+ c!  1 pad c!  pad 0 4 >gfx ;


\ ---- Where the sound goes (group 8; firmware with HDMI sound) -------------
\ 1 on, 0 off; both give back what is set.  HDMI sound is off at the start.
8 10 api: hdmi-sound ( f -- f' )   0 b, ;in 0 b, ;api
8 11 api: buzzer ( f -- f' )   0 b, ;in 0 b, ;api      \ and the audio socket
: sound>hdmi ( -- )   1 hdmi-sound drop  0 buzzer drop ;
: sound>buzzer ( -- )   0 hdmi-sound drop  1 buzzer drop ;
more-nc @ nc-limit !
cr .( Neo6502 API words loaded; remove with -neo-more) cr
