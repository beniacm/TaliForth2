\ overlays.fs - makes the overlays of the tools that come from files when
\ their words are used (see Overlays in neo-min.fs), where there is none
\ yet: the start-up file loads this before anything else is loaded, so
\ that they fit whatever comes after.  A minute and a half the first
\ time.  After another Tali or another neo-min.fs or con80.fs delete
\ the .ovl files: they are made again at the next start.
need see
need load-image
need save-image
need opt
need edit
overlay edit  ide-need  -tools    \ the editor's image ide.img (edit.fs)
need pixels        \ the picture editor of edit (Esc P)
need new
need save-app      \ save-app, in two parts (12.4 KB and 8.4 KB): made here,
need sa-write      \ while there is room for them
need app           \ app name: starts name.neo from Forth
need app-basic     \ app-basic name: name.neo ends in BASIC
need help          \ help name: help.txt and help.idx, read from the storage
need locate        \ locate name, where name: in the .fs files here
need where
need bt            \ bt: the backtrace of the last error
need break-at      \ break-at name: the program stops there (loads brk.fs)
need timeit        \ timeit name, n profile name: how long it takes
need profile
need debug         \ debug name: a step at a time
need begin-structure  \ structures: begin-structure field: cfield: +field
need end-structure
need field
need cfield
need +field
need [if]          \ [if] [else] [then]
need [else]
need [then]
