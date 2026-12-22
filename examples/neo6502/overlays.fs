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
need new
need save-app      \ 15 KB: made here, while there is room for it
