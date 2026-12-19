\ dev-make.fs - compiles the words for games and saves them as the image
\ dev.img, which the start-up file loads from then on (autoexec-dev.fs).
\ After a change to one of these files delete dev.img: it is made again
\ at the next start.
fload layers.fs
fload game.fs
fload sound.fs
save-image dev
