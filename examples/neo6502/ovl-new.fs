\ ovl-new.fs - the overlays of overlays.fs deleted.  dev-make.fs loads
\ this, then overlays.fs, when there was a dev.img that did not fit (made
\ on another start-up: another Tali, another neo-min.fs or con80.fs): the
\ overlays were made on that one too, and would each be made again only
\ when it is used (save-app's second part not even then).  Here overlays.fs
\ is read with  need  and  overlay  deleting the file; the second reading
\ (from dev-make.fs, one FLOAD less deep: making an overlay goes 3 deeper)
\ makes them, as at the first start.
marker -ovl-new
: ovl-gone ( "name" -- )   parse-name s" .ovl" +ext file-delete drop ;
: need ( "name" -- )   ovl-gone ;
: overlay ( "name" -- )   ovl-gone ;
: ide-need ( -- ) ;
: -tools ( -- ) ;
fload overlays.fs
-ovl-new
