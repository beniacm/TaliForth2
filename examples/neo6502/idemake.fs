\ idemake.fs - makes ide.img, the image of the editor (see edit.fs, which
\ compiles this file when it needs it and forgets it again): ide.fs is
\ compiled twice, the first time to see how large it is, then for its
\ place below edit.fs.  Needs edit.fs loaded.
decimal
create %wls 36 allot
: %wl! ( -- )   %wls newest 2 - 36 move ;
: (ide-make) ( -- f )
  here >r  newest 2 - %wls 36 move
  s" fload ide.fs" evaluate
  here r@ -  %wl!  r@ here!                ( n )
  e-end swap - 8 - 336 - 4 - 32 - -4 and   ( start: 32 to spare )
  dup here 300 + u< if drop r> drop ." No room to make ide.img" cr false exit then
  dup e-base !  e-end swap - e-len !
  e-scr here!  336 allot  1 tooling c!
  s" fload ide.fs" evaluate  0 tooling c!
  here e-end 4 - u> if  here e-end 4 - -  %wl!  r> here!
    ." ide.fs is larger the second time, by " . cr false exit then
  s" ide-tab" find-name name>int >body  e-base @ 4 + !
  e-stamp @ e-base @ !  e-len @ e-base @ 2 + !  e-magic e-base @ 6 + !
  $A55A e-can !  e-magic e-end 2 - !  e-sum e-end 4 - !
  %wl!  r> here!
  e-base @ e-len @ s" ide.img" file-save
  if ." Not written: ide.img" cr false else true then ;
