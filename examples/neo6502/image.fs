\ image.fs - what has been loaded, saved as it is in memory and back in a
\ second or two instead of minutes of compiling.
\     fload image.fs            \ early: an image holds what comes after it
\     fload edit.fs  fload layers.fs  fload game.fs  ...
\     fload imgsave.fs  save-image dev      \ writes dev.img
\ and after the next start, at the same place:
\     fload image.fs  load-image dev
\ An image fits only where it was made: the same Tali, and the same files
\ loaded before image.fs (put those and image.fs in autoexec.fs).  It is
\ refused otherwise, and when something has been loaded since image.fs.
\ What a file sent to the graphics RAM when it was loaded (the pictures
\ of a game) is not in the image: load such files after it.
\ This file is the loading (0.7 KB); imgsave.fs, the saving, is loaded
\ when it is needed and takes itself out again.
\ Needs neo-min.fs or neo-more.fs.  Remove with -image, which takes
\ everything that was loaded since with it.

marker -image
decimal
variable img-nc   nc-limit @ img-nc !   0 nc-limit !
variable img0                            \ where images start: see the end
create iname 36 allot
: img-name ( "name" -- c-addr u )        \ name.img
  parse-name 31 min  dup >r  iname swap move
  s" .img" iname r@ + swap move  iname r> 4 + ;
: kernel-id ( -- u )   ['] cold ['] abort + ;
\ What MARKER keeps of Tali's user variables: the word lists and the
\ search order, 36 bytes.  An image is the memory from img0 to HERE, then
\ those, then "IM", img0, HERE and the kernel's mark.
: slice ( -- addr )   useraddr @ 8 + ;
: load-image ( "name" -- )
  img-name
  here img0 @ <> if
    2drop ." Too late: load it right after image.fs" cr exit then
  2dup file-stat if drop 2drop 2drop ." No such image" cr exit then
  drop  0<>  over 45 u< or  over unused 300 - u> or
  if drop 2drop ." Not an image, or too large" cr exit then
  >r  img0 @ file-load  r> swap
  if drop ." Not read" cr exit then
  img0 @ + 44 -
  dup 36 + @ $4D49 <>  over 38 + @ img0 @ <> or
  over 42 + @ kernel-id <> or  over dup 40 + @ <> or
  if drop ." This image was made on another start-up" cr exit then
  dup slice 36 move  here - allot
  ." Image loaded: " unused u. ." bytes free" cr ;
img-nc @ nc-limit !
cr .( Images:  load-image name) cr
here img0 !
