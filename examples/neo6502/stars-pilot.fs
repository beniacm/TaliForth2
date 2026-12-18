\ stars-pilot.fs - the shooter in stars.fs plays itself: a pilot in the
\ place of the controller.  Load it after stars.fs:
\   fload stars-pilot.fs   auto on stars       ( auto off : you play )
\ Remove with -stars-pilot.

marker -stars-pilot
decimal
variable pilot-nc   nc-limit @ pilot-nc !   0 nc-limit !     \ small code

\ Actor 63 is never used by the game: it is a box put above the ship to
\ feel what comes down at it, so that the ship gets out of the way; else
\ the ship goes under an enemy further up, firing.
variable sx
: feel ( x y w h -- n true | false )    \ w h up to 255
  0 0 63 box!  63 at!  63 13 49 hit ;
: fly ( -- bits )
  ships @ 0= if  t @ 64 and if p-a else 0 then exit  then
  0 at@ swap sx !                        ( y )
  p-a  sx @ 20 -  2 pick 70 -  50 90 feel if
    at@ drop  sx @ <  sx @ 280 < and  sx @ 30 < or    \ away, not into a wall
    if p-right or else p-left or then
  else
    sx @ 127 -  2 pick 270 -  254 200 feel if
      at@ drop  sx @ swap -
      dup 3 > if drop p-left or else -3 < if p-right or then then
    then
  then  nip
  phase @ 2 =  t @ 127 and 0=  and if p-x or then ;   \ a bomb for the big one
' fly is pilot
: -stars-pilot ( -- )   ['] pads is pilot  -stars-pilot ;

pilot-nc @ nc-limit !
cr .( The pilot is loaded:  auto on stars) cr
