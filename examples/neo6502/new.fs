\ new.fs - starts a game:   new ball   writes ball.fs, a small game to
\ change (skel.fs with  marker -ball  as its first line), and makes it
\ the file in work:  edit  opens it, Esc R there (or  run ) builds and
\ runs it.  An overlay (see neo-min.fs): it takes no memory until used.
decimal
variable %wnc   nc-limit @ %wnc !   0 nc-limit !
variable %w#
: %w+ ( c-addr u -- )   tuck  here 400 + %w# @ +  swap move  %w# +! ;
: new ( "name" -- )
  parse-name dup 0= if 2drop ." new name" cr exit then
  s" .fs" +ext 2dup file-stat nip nip nip
  0= if type ."  is there already" cr exit then
  work!  0 work-line !
  s" skel.fs" file-stat if drop 2drop ." skel.fs is needed" cr exit then
  drop  0<>  over 600 + room u> or  if drop ." No room" cr exit then
  0 %w# !  s" marker -" %w+  work$ stem %w+  s"  " %w+  10 here 400 + %w# @ + 1- c!
  s" skel.fs" here 400 + %w# @ + file-load if drop ." Not read" cr exit then
  here 400 + swap %w# @ +  work$ file-save
  if ." Not written" else work$ type ."  is made:  edit  opens it, Esc R there runs it" then cr ;
%wnc @ nc-limit !
