\ autoexec.fs - Tali Forth loads this file at start-up, if it is on the
\ storage (USB stick or SD card).  Put your own start-up words here.
\ WiFi and the remote console come first, so that  -neo-more  (to make
\ room for a game) leaves them.
fload wifi.fs
fload remote.fs
fload neo-more.fs
