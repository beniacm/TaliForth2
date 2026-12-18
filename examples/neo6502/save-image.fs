\ save-image.fs - writes an image (see load-image.fs):
\     save-image dev          \ writes dev.img
\ The image is the memory from  image0  to HERE, then what MARKER keeps of
\ Tali's variables (the word lists and the search order, 36 bytes), then
\ "IM", image0, HERE and the kernel's mark.  Tools are taken out first:
\ they are not in an image.
decimal
variable %snc   nc-limit @ %snc !   0 nc-limit !
variable %i0
: save-image ( "name" -- )
  parse-name s" .img" +ext
  s" image0" find-name ?dup 0= if 2drop ." There is no  image0" cr exit then
  name>int execute %i0 !
  -tools                                 \ this word too: it runs to its end
  newest 2 - here 36 move
  $4D49 here 36 + !  %i0 @ here 38 + !  here here 40 + !
  kernel-id here 42 + !
  2>r  %i0 @  here 44 + over -  2r> file-save
  if ." Not saved" else here 44 + %i0 @ - u. ." bytes saved" then cr ;
%snc @ nc-limit !
