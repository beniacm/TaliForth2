\ autoexec-dev.fs - a start-up file for making games on the Neo6502:
\ copy it to the storage as autoexec.fs.  In this order:
\ - the few API words a game needs,  run , and the tools that come from
\   files when their words are used (edit, see, opt:, new ...)
\ - the console with 80 x 60 characters (take the  con80  line out for the
\   Neo's own 53 x 30)
\ - image0: where images start, and the overlays, made if there are none
\ - the words for games (layers.fs, game.fs, sound.fs) from the image
\   dev.img, in 3 seconds; compiled and saved when there is none
\ - WiFi and the remote console.  They come last:  -wifi  takes them out
\   again (8 KB) and leaves the rest.  Without an ESP32 take the lines out.
fload neo-min.fs
fload con80.fs
con80
create image0
fload overlays.fs
load-image dev
s" game-on" find-name 0=  s" fload dev-make.fs" rot and  evaluate
fload wifi.fs
need fetch
fload remote.fs
