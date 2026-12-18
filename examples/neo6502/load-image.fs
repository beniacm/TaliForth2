\ load-image.fs - an image: what has been loaded, saved as it is in memory
\ and back in a second or two instead of minutes of compiling.
\     fload edit.fs  fload layers.fs  fload game.fs  ...
\     save-image dev          \ writes dev.img
\ and after the next start:
\     load-image dev
\ Images start at the word  image0 : make it where the words end that are
\ always loaded, with   create image0   as the last line of autoexec.fs.
\ An image fits only where it was made: the same Tali, the same words
\ before image0, and nothing loaded after it yet.  It is refused otherwise.
\ What a file sent to the graphics RAM when it was loaded (the pictures of
\ a game) is not in the image: load such files after it.
\ Both words are overlays (see neo-min.fs): this file and save-image.fs are
\ compiled once (  overlay load-image  and  overlay save-image  ), and
\ take no memory until they are used.
decimal
variable %lnc   nc-limit @ %lnc !   0 nc-limit !
: load-image ( "name" -- )
  parse-name s" .img" +ext
  s" image0" find-name ?dup 0= if 2drop ." There is no  image0" cr exit then
  name>int execute here <> if
    2drop ." Too late: load it before anything else" cr exit then
  2dup file-stat if drop 2drop 2drop ." No such image" cr exit then
  drop  0<>  over 45 u< or  over room 300 - u> or
  if drop 2drop ." Not an image, or too large" cr exit then
  >r  here file-load  r> swap
  if drop ." Not read" cr exit then
  here + 44 -
  dup 36 + @ $4D49 <>  over 38 + @ here <> or
  over 42 + @ kernel-id <> or  over dup 40 + @ <> or
  if drop ." This image was made on another start-up" cr exit then
  dup newest 2 - 36 move  here - allot
  ." Image loaded: " unused u. ." bytes free" cr ;
%lnc @ nc-limit !
