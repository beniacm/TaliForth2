\ autoexec-dev.fs - a start-up file for making games on the Neo6502:
\ copy it to the storage as autoexec.fs.  The few API words a game needs
\ (with them: tools that come from files when their words are used, as
\ SEE and OPT: ), the console with 80 x 60 characters (take the  con80
\ line out for the Neo's own 53 x 30), WiFi and the remote console.
\ image0  is where images start: after this file
\     load-image dev
\ brings back in a second what was saved with  save-image dev  (the
\ editor and the game words, say: see load-image.fs).
fload neo-min.fs
fload con80.fs
con80
fload wifi.fs
fload remote.fs
create image0
