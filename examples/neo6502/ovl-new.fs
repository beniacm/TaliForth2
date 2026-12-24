\ ovl-new.fs - the overlays of overlays.fs deleted when there was a
\ dev.img that did not fit (made on another start-up: another Tali,
\ another neo-min.fs or con80.fs).  dev-make.fs loads this, then
\ overlays.fs, which makes the missing ones, as at the first start: the
\ old ones were made on that other start-up too, and would each be made
\ again only when used (save-app's second part not even then).  Here
\ overlays.fs is read with  need  and  overlay  deleting the file.  (It
\ makes them from dev-make.fs, one FLOAD less deep: making an overlay
\ goes 3 deeper.  No  s"  outside a definition: that would stay in
\ dev.img.)
marker -ovl-new
: ovl-gone ( "name" -- )   parse-name s" .ovl" +ext file-delete drop ;
: need ( "name" -- )   ovl-gone ;
: overlay ( "name" -- )   ovl-gone ;
: ide-need ( -- ) ;
: -tools ( -- ) ;
: ovl-new ( -- )   s" dev.img" file-stat nip nip nip 0=
  if s" fload overlays.fs" evaluate then ;
ovl-new
-ovl-new
