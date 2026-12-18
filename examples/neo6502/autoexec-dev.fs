\ autoexec-dev.fs - a start-up file for making games on the Neo6502:
\ copy it to the storage as autoexec.fs.  WiFi and the remote console,
\ the few API words a game needs, and images: after it
\     load-image dev
\ brings back in a second what was saved with  save-image dev  (the
\ editor and the game words, say: see image.fs).
fload wifi.fs
fload remote.fs
fload neo-min.fs
fload image.fs
