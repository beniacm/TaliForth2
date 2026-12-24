\ dev-make.fs - compiles the words for games and saves them as the image
\ dev.img, which the start-up file loads from then on (autoexec-dev.fs).
\ After a change to one of these files delete dev.img: it is made again
\ at the next start.  When there was a dev.img (made on another start-up,
\ so it did not fit), the overlays were made there too: ovl-new.fs
\ deletes them, and overlays.fs makes them all again first.
s" dev.img" file-stat nip nip nip 0=  s" fload ovl-new.fs" rot and  evaluate
s" dev.img" file-stat nip nip nip 0=  s" fload overlays.fs" rot and  evaluate
fload layers.fs
fload game.fs
fload sound.fs
save-image dev
