\ ovlmake.fs - makes an overlay: compiles name.fs as tools and writes
\ them, as they are in memory, to name.ovl (see Overlays in neo-min.fs,
\ which loads this file when it is needed; the name is in o-name ).  A
\ file of words is compiled twice, the first time to see how much room it
\ takes; one that has its own  tools ... tools-end  once.  This file takes
\ itself out of memory again; the tools stay loaded.
-tools                                   \ before the marker: it keeps the word list
marker -ovlmake
decimal
320 allot                                \ PAD, used after this is taken out
variable %mnc   nc-limit @ %mnc !   0 nc-limit !
variable %mh   variable %mn
: %load ( -- )   s" fload " o-name count +ext  s" .fs" +ext evaluate ;
: %make ( -- )
  o-src!  -tools  here %mh !  newest @ %mn !
  %load
  tool0 @ 0= if                          \ a file of words: forget them, and
    here %mh @ -  %mn @ newest !  %mh @ here - allot     \ once more as tools
    ?dup 0= if ." Nothing in " o-name count type ." .fs" cr exit then
    8 + tools  %load  tool-h @ here - allot
  then
  newest @  begin dup tool? 0= while before repeat
  dup begin dup before tool? while before repeat   ( last first )
  -ovlmake                               \ HERE and the words as before this file
  tool0 @ 8 - >r
  o-src @ r@ + r@ !  dup r@ 2 + !  over r@ 4 + !  newest @ r@ 6 + !
  newest @ swap 2 + !  newest !          \ linked in again, as the newest
  r@  mem-end r> -  o-name count s" .ovl" +ext  file-save
  if ." Not written: " else ." Written: " then  o-name count type ." .ovl" cr ;
%mnc @ nc-limit !
%make
