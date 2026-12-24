\ sa-write.fs - the second part of save-app (see save-app.fs): it writes
\ the app's file from what the first part found, which waits at HERE+320.
\ An overlay that save-app loads in place of its first part; by itself
\ it does nothing.
decimal
variable %anc   nc-limit @ %anc !   0 nc-limit !
fload sa-core.fs

\ ---- What the app writes in place of the cut words ----------------------
variable %pn   variable %pmax   \ bytes to write: address, byte
variable %pcount                         \ true: they are only counted
: %p ( c addr -- )                       \ kept in address order
  %pcount @ if 2drop  1 %pn +! exit then
  %pn @ %pmax @ = if ." Too many changes" cr %fail then
  %pt @ %pn @ 4 * +  begin dup %pt @ u> if 2dup 4 - @ u< else false then
  while dup 4 - over 4 move 4 - repeat
  tuck !  2 + c!  1 %pn +! ;
variable %pa
: %p, ( c -- )   %pa @ %p  1 %pa +! ;
: %p2, ( x -- )   dup 255 and %p,  8 rshift %p, ;
create %rbt  $AD c, $00 c, $FF c,  $D0 c, $FB c,     \ the API free, then
  $A9 c, 7 c,  $8D c, $01 c, $FF c,  $A9 c, 1 c,  $8D c, $00 c, $FF c,
  $80 c, $FE c,                                     \ System Reset (1 7)
: %restart ( -- )                        \ at abort, over quit (17 bytes,
  %abort %pa !                           \ 32 for reboot)
  %ending @ if $A2 %p, %dsp0 %p, else $80 %p, 13 %p, then
  $A2 %p, $FF %p,  $9A %p,  $D8 %p,  $A9 %p, $FC %p,
  $85 %p, %lctl %p,  $A2 %p, %dsp0 %p,  $20 %p, %sxt @ %p2,
  %ending @ if $80 %p, $F1 %p, exit then
  17 0 do  %rbt i + c@ %p,  loop ;
: %stub ( i -- )                         \ what a reached cut word becomes
  dup %ce @ %pa !  dup %ce 4 + c@
  dup 0= over 5 = or if 2drop $60 %p, exit then      \ (5: left out)
  dup 1 = if 2drop $4C %p, %abort %p2, exit then
  dup 2 = if 2drop  $B5 %p, 4 %p,  $15 %p, 5 %p,  $F0 %p, 3 %p,  $4C %p, %abort %p2,
    $8A %p,  $18 %p,  $69 %p, 6 %p,  $AA %p,  $60 %p, exit then
  4 = if $4C %p, %ce 2 + @ %p2, else drop then ;
: %stubs ( -- )
  %restart  %cn @ 0 ?do i %ce 5 + c@ if i %stub then loop
  %on @ 0 ?do  i 2* 2* %ovs + dup 2 + @ swap @ %pa ! %p2,  loop ;
: %patches ( -- )                        \ counted first: the table as long
  true %pcount !  0 %pn !  %stubs  false %pcount !        \ as it must be
  %pn @ dup %pmax !  4 * %alloc %pt !  0 %pn !  %stubs
  %pn @ 0 ?do  i 2* 2* %pt @ + @ dup 1+ %cr @ %add  loop ;

\ ---- The graphics RAM ----------------------------------------------------
\ Its pages that are not all 0 go into the app.  When they fit in the
\ free memory above HERE, the file loads them there and the start copies
\ them to the graphics RAM (a smaller file).  Else the file loads the
\ graphics RAM itself, from its start up to the last page that is not 0.
variable %gm   variable %gp   variable %gt   variable %g1
variable %ga0                            \ where they wait above HERE
create %gr 32 allot   variable %grn      \ up to 8 runs of pages: first, how many
: %zero? ( a u -- f )   0 ?do dup i + c@ if drop false unloop exit then loop drop true ;
: %gpage ( page -- a u )   8 lshift %gb @ 256 gfx> drop  %gb @ 256 ;
: %gpz? ( page -- f )   %gpage %zero? ;
: %gfxn ( -- pages )                     \ up to the last page that is not 0
  128 begin dup while  dup 1- %gpz? 0= if exit then  1- repeat ;
: %gr@ ( i -- first n )   2* 2* %gr + dup @ swap 2 + @ ;
: %gruns ( -- f )                        \ false: more than 8 runs
  0 %grn !  0 %gt !  0 %g1 !
  begin %g1 @ 128 < while
    %g1 @ %gpz? if 1 %g1 +! else
      %grn @ 8 = if false exit then
      %g1 @  begin 1 %g1 +!  %g1 @ 128 < if %g1 @ %gpz? else true then until
      %grn @ 2* 2* %gr +  2dup !  %g1 @ rot - dup %gt +!  swap 2 + !  1 %grn +!
    then
  repeat true ;
: %gplan ( -- )                          \ 0 none, 1 from the start, 2 above HERE
  here %ga0 !  0 %gm !  0 %gt !  %art @ 0= if exit then
  %gruns if  %gt @ 0= if exit then
    %ga0 @ %gt @ 8 lshift + 600 + %k0 u< if 2 %gm ! exit then then
  %gfxn dup %gp !  if 1 %gm ! then ;

\ ---- The start of the app ------------------------------------------------
\ At its address (above HERE): a routine that waits for the API, a byte,
\ the zero page as it is to be, then the code that runs first.
variable %sb   variable %sn   variable %sa0  \ its bytes, how many, where
variable %smax
: %b, ( c -- )
  %sn @ %smax @ = if ." The start is too long" cr %fail then  %sb @ %sn @ + c!  1 %sn +! ;
: %b2, ( x -- )   dup 255 and %b,  8 rshift %b, ;
: %ba ( -- a )   %sa0 @ %sn @ + ;
: %zp ( -- a )   %sb @ 7 + ;
: %wt ( -- )   $20 %b,  %sa0 @ %b2, ;     \ JSR the waiting routine
: %sta ( c addr -- )                     \ LDA # STA addr (STZ for 0)
  over if $A9 %b, swap %b,  $8D %b, %b2, else nip $9C %b, %b2, then ;
variable %list   variable %l3   variable %go2
: %mkstub ( -- )
  0 %sn !  $AD %b, $FF00 %b2,  $D0 %b, $FB %b,  $60 %b,  0 %b,  263 %sn !
  $78 %b,  $D8 %b,  $A2 %b, $FF %b,  $9A %b,
  %wt  0 $FF04 %sta  12 $FF01 %sta  1 $FF00 %sta  %wt    \ no frame interrupt
  %hdmi @ if  1 $FF04 %sta  10 $FF01 %sta  8 $FF00 %sta  %wt   \ HDMI sound on,
    0 $FF04 %sta  11 $FF01 %sta  8 $FF00 %sta  %wt  then      \ the buzzer off
  $A2 %b, 0 %b,  $BD %b, %zp %sb @ - %sa0 @ + %b2,  $95 %b, 0 %b,
  $E8 %b,  $D0 %b, $F8 %b,                     \ the zero page
  %putc %cr @ %in? if $9C %b, %ansi %b2, then  \ EMIT starts with no ESC
  %art @ %gm @ 2 = %gp @ 128 < or and if       \ the rest of the graphics RAM: 0
    $A2 %b, 0 %b,  $9E %b, $0200 %b2,  $E8 %b,  $D0 %b, $FA %b,
    %gm @ 1 = if %gp @ else 0 then %sa0 @ 6 + %sta
    %ba %l3 !  %wt
    0 $FF04 %sta  0 $FF05 %sta  2 $FF06 %sta  $90 $FF07 %sta  0 $FF08 %sta
    $AD %b, %sa0 @ 6 + %b2,  $8D %b, $FF09 %b2,
    0 $FF0A %sta  1 $FF0B %sta  2 $FF01 %sta  12 $FF00 %sta
    $EE %b, %sa0 @ 6 + %b2,  $AD %b, %sa0 @ 6 + %b2,
    $10 %b,  %l3 @ %ba 1+ - 255 and %b,  %wt
  then
  %gm @ 2 = if  0 %go2 !                       \ the pages that wait above HERE
    %grn @ 0 ?do
      0 $FF04 %sta  %ga0 @ %go2 @ + dup 255 and $FF05 %sta  8 rshift $FF06 %sta
      $90 $FF07 %sta  0 $FF08 %sta  i %gr@ $FF0B %sta  $FF09 %sta  0 $FF0A %sta
      2 $FF01 %sta  12 $FF00 %sta  %wt  i %gr@ nip 8 lshift %go2 +!
    loop then
  $4C %b, %abort 2 + %b2, ;

\ ---- The file ---------------------------------------------------------------
3 9 api: %write ( addr u ch -- u' ior )   0 b, 3 w, 1 w, ;in 3 w, ior, ;api
variable %ferr   variable %fsize   create %b1 4 allot
: %w ( addr u -- )   dup %fsize +!  7 %write nip if true %ferr ! then ;
: %wb ( c -- )   %b1 c!  %b1 1 %w ;
: %ww ( x -- )   %b1 !  %b1 2 %w ;
: %head ( addr u more -- )   if $80 else 0 then %wb  swap %ww %ww  0 %wb ;
variable %pi   variable %ws   variable %we
: %wmem ( s e -- )                       \ memory, with the changed bytes
  %we !  %ws !
  begin %pi @ %pn @ < if %pi @ 2* 2* %pt @ + @ %ws @ u< else false then
  while 1 %pi +! repeat
  begin %ws @ %we @ u< while
    %pi @ %pn @ < if %pi @ 2* 2* %pt @ + else 0 then
    dup if dup @ %we @ u< 0= if drop 0 then then
    ?dup if
      dup @ %ws @ - ?dup if %ws @ swap %w then
      dup 2 + c@ %wb  @ 1+ %ws !  1 %pi +!
    else  %ws @ %we @ over - %w  %we @ %ws !  then
  repeat ;
variable %bi
: %blocks ( -- )                         \ the kept memory, near pieces joined
  0 %bi !
  begin %bi @ %cr @ @ < while
    %cr @ %bi @ %ent dup @ swap 2 + @    ( s e )
    begin %bi @ 1+ %cr @ @ < if %cr @ %bi @ 1+ %ent @ over - 5 < else false then
    while drop  1 %bi +!  %cr @ %bi @ %ent 2 + @ repeat
    2dup over - true %head  %wmem  1 %bi +!
  repeat ;
: %file ( -- )
  0 %fsize !  false %ferr !  0 %pi !
  %fname count s" .neo" +ext 3 7 %open if ." The file cannot be written" cr exit then
  3 %wb  $4E %wb  $45 %wb  $4F %wb  0 %ww  %sa0 @ 263 + %ww
  %blocks
  useraddr @ %upn true %head  %zpc @ 256 + %upn %w     \ as it was in part 1
  %gm @ 1 = if  $FFFF %gp @ 8 lshift true %head
    %gp @ 0 ?do  i %gpage %w  loop then
  %gm @ 2 = if  %ga0 @ %gt @ 8 lshift true %head
    %grn @ 0 ?do  i %gr@ over + swap ?do  i %gpage %w  loop loop then
  %sa0 @ %sn @ false %head  %sb @ %sn @ %w
  7 %close %ferr @ or if ." Writing failed" cr then ;


\ ---- What it tells ---------------------------------------------------------
: %sum ( lo hi -- u )                    \ bytes kept between lo and hi
  0  %cr @ @ 0 ?do
    %cr @ i %ent dup @ 4 pick %umax  swap 2 + @ 3 pick %umin
    2dup u< if swap - + else 2drop then
  loop nip nip ;
: %tell ( -- )
  %fname count type ." .neo: " %fsize @ u. ." bytes.  Kernel "
  %k0 %k1 %sum u. ." bytes, program " %u0 here %sum u. ." bytes, start " %sn @ u.
  %gm @ if ." , graphics RAM "  %gm @ 1 = if %gp else %gt then @ 8 lshift u. then cr
  ." Memory to spare: " %low @ u. ." bytes while it followed the program, "
  %low2 @ u. ." while it wrote the file" cr ;

: %lefts ( -- )             \ the start-up's overlay words a number named
  false  %cn @ 0 ?do  i %ce 4 + c@ 5 = or  loop  0= if exit then
  ." Left out, maybe used: "
  %cn @ 0 ?do  i %ce 4 + c@ 5 = if
    i %ce @ int>name ?dup if name>string type space then  then  loop cr
  ."   (the start-up's overlay words: in the app they do nothing)" cr ;

\ ---- sa-write: save-app's second part ------------------------------------
: sa-write ( -- )
  %magic @ %magic# <>  %vhere @ here <> or if
    ." sa-write is the second part of save-app" cr exit then
  0 %magic !
  %vstamp @ %stamp <> if
    ." save-app.ovl and sa-write.ovl were made from another sa-core.fs:" cr
    ." delete both (the start-up makes them again)" cr %end exit then
  true %late !
  256 %alloc %gb !  %patches  %gplan  %ga0 @  %gm @ 2 = if %gt @ 8 lshift + then  %sa0 !
  %grn @ 50 * 480 + dup %smax !  %alloc %sb !
  %zpc @ %zp 256 move                     \ the zero page as it was, but
  %zp %zpn +  %dsp0 8 + %zpn -  erase     \ Tali's temporaries and stack 0
  %zpt %out + %zp %out + 6 move           \ EMIT KEY KEY? as at the start
  $FC %zp %lctl + c!  10 %zp %out 6 + + !  \ the loops, BASE, STATE and
  0 %zp %out 8 + + !  0 %zp %out 10 + + !   \ the status as COLD sets them
  %mkstub
  %sa0 @ %sn @ + %k0 u> if ." No room for the start above HERE" cr %end exit then
  %file  %tell  %lefts  %end ;
%anc @ nc-limit !
