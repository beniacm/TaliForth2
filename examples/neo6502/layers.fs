\ layers.fs - tile layers and objects for Tali Forth 2 on the Neo6502:
\ mode 9 (320x240, 256 colours) and mode 8 (640x480 text with objects).
\ Needs the beniacm firmware with these modes, and neo-more.fs or (much
\ smaller) neo-min.fs:   fload neo-min.fs  fload layers.fs
\
\ The video core builds every line itself, back to front: up to 4 tile
\ layers, the objects (sprites) after the layer they belong to.  Tiles,
\ maps and glyphs may be in 6502 memory or, better, in the 32 KB graphics
\ RAM or the 75 KB video RAM, which are free in these modes (>gfx, >vram).
\ Nothing changes on the screen until hr-flip: hr-wait, move things,
\ hr-flip, once a frame.  Remove with -layers.
\
\ A line has a fixed time.  What does not fit is left out on that line:
\ objects from the end of the table (object 0 is the last to go), layers
\ from the front; see  status  and  dropped.  Cheapest are 16x16 tiles of
\ 256 colours; a layer with holes costs by the tiles it has on the line.

marker -layers
decimal
variable layers-nc   nc-limit @ layers-nc !   0 nc-limit !   \ small code

5 68 api: hr-set ( regs -- ior )   0 w, ;in ior, ;api   \ 0: off
create hr 96 allot           hr 96 erase         \ the register block
72 constant #objs            \ objects the table has room for: 16 bytes
                             \ each.  The mode takes up to 128: for more,
                             \ change the number here
create objs #objs 16 * allot   objs #objs 16 * erase

\ Far addresses: an address and a bank, 0 6502 memory, 1 graphics RAM,
\ 2 video RAM (3: its last 11 KB).  A set (tiles, glyphs) is given by its
\ far address / 2048: $20-$2F graphics RAM, $40-$64 video RAM, $FF the
\ firmware's font.
: far! ( addr bank a -- )   tuck 2 + c! ! ;
: >vram ( addr offset u -- ior )   >r 0 swap $80 r> blit ;   \ first 64 KB

: layer ( n -- a )   16 * hr 32 + + ;
: obj ( n -- a )   16 * objs + ;

\ The frame
: hr-flip ( -- )   1 hr 1+ c! ;                  \ show all changes
: hr-wait ( -- )   begin hr 1+ c@ 0= until ;     \ until it has been done

\ Objects; flags: 0 1 colour, 1 16 colours, 2 256 colours, +4 flip x,
\ +8 flip y, +32 * the layer (0-3) it is in front of.  Object 0 is in
\ front of the others.
: objects ( n -- )   #objs min hr 10 + c! ;      \ how many are used
: obj-xy! ( x y n -- )   obj tuck 2 + ! ! ;
: obj-shape! ( map bank w h n -- )               \ w x h cells of 8x8
  obj >r  r@ 8 + c!  r@ 7 + c!  r> 4 + far! ;
: obj-look! ( flags colour set n -- )
  obj >r  r@ 12 + c!  r@ 10 + c!  r> 9 + c! ;
: obj-hide ( n -- )   obj 9 + dup c@ $80 or swap c! ;
: obj-show ( n -- )   obj 9 + dup c@ $7F and swap c! ;

\ Layers.  size: $hw, map height and width as powers of 2 ($56: 64 x 32;
\ at least 512 pixels wide); flags: 1 transparent (tile 0 and colour 0
\ are holes), 2 16x16 tiles, 4 256 colours, 8 a scroll table.  A map cell
\ is 2 bytes: the tile, + 1024 * a colour bank (16 colour tiles).  Maps
\ and scroll tables are at even addresses.
: tiles ( map bank size set flags n -- )
  layer >r  r@ 1+ c!  r@ 5 + c!  r@ 7 + c!  r@ 2 + far!  1 r> c! ;
: text ( map bank colours bank n -- )            \ mode 8
  layer >r  r@ 12 + far!  r@ 2 + far!  $FF r@ 5 + c!  2 r> c! ;
: layer-off ( n -- )   layer 0 swap c! ;
: scroll! ( x y n -- )   layer tuck 10 + ! 8 + ! ;
: base! ( colour n -- )   layer 6 + c! ;         \ 16 colour tiles: their
                                                 \ first colour, 0 16 32..
: opaque-from ( tile n -- )   layer 15 + c! ;    \ these have no holes
: back! ( colour -- )   hr 11 + c! ;
: split! ( line -- )   hr 19 + ! ;               \ mode 8: layer 1 from here

\ The copper list: colours and registers changed at a line
: copper! ( list -- )   hr 12 + ! ;              \ 0: none
: cu-wait ( line -- )   1 c, , ;
: cu-skip ( lines -- )   2 c, c, ;
: cu-bank ( colour -- )   4 c, c, ;              \ set and grad: from here
: cu-rgb ( r g b -- )   rot c, swap c, c, ;
: cu-set ( r g b n -- )   $10 or c, cu-rgb ;     \ colour bank + n (0-15)
: cu-grad ( r g b lines n -- )   $20 or c, c, cu-rgb ;  \ to r g b
: cu-reg ( value register -- )   $40 c, c, c, ;
: cu-end ( -- )   0 c, ;

: dropped ( -- lines )   hr 3 + c@ ;             \ lines too full last frame
: status ( -- c )   hr 2 + c@ ;      \ of the last frame: 1 objects left
  \ out, 2 too many objects in all, 8 a layer left out, 16 a tile number
  \ or an address led outside the memory
: layers-on ( mode -- )
  hr 96 erase  hr c!  objs hr 8 + !  $FF hr 16 + c!
  -1 hr 6 + !  480 split!  hr hr-set drop  true away ! ;
: lores9 ( -- )   9 layers-on ;
: hires8 ( -- )   8 layers-on ;
: layers-off ( -- )   0 hr c!  0 hr-set drop  palette-reset  false away !  page ;

layers-nc @ nc-limit !
cr .( Layers loaded; remove with -layers) cr
