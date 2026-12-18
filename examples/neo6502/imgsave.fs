\ imgsave.fs - saves an image (see image.fs):
\     fload imgsave.fs  save-image dev      \ writes dev.img
\ save-image takes this file out of memory before it writes, so that the
\ image does not hold it: load it again for the next one.

marker -imgsave
decimal
64 allot                                 \ the end of the image is written here
variable isv-nc   nc-limit @ isv-nc !   0 nc-limit !
: save-image ( "name" -- )
  img-name
  s" tool0" find-name ?dup if name>int execute @ if
    2drop ." First  -tools : they are not in an image" cr exit then then
  -imgsave                               \ HERE is before this file now
  slice here 36 move
  $4D49 here 36 + !  img0 @ here 38 + !  here here 40 + !
  kernel-id here 42 + !
  2>r  img0 @  here 44 + over -  2r> file-save
  if ." Not saved" else here 44 + img0 @ - u. ." bytes saved" then cr ;
isv-nc @ nc-limit !
cr .( Now:  save-image name) cr
