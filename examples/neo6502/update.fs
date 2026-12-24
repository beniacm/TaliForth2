\ update.fs - brings the files of the repository up to date: fetches the
\ list files.txt from the file server (see fetch.fs), with the checksums
\ of all the versions each file has had, and then the files that changed.
\     update
\ It is an overlay (  need update  once makes update.ovl, with the words
\ of fetch.fs in it); with neo-more.fs:  fload update.fs  first.
\ For each file in the list:
\   - a file that is not here yet is fetched
\   - one that is here as an older version is kept as  name.old
\     (help.txt.old) and fetched
\   - one that is here as no version (changed here) stays as it is:
\     "kept, changed here"
\ Files that are not in the list are not looked at.  An overlay of a .fs
\ that changed is made again when it is used next; when the size stayed
\ the same (which the overlay would not see) the .ovl is deleted, and (it
\ says so)  need name  makes it again (both of save-app's when sa-core.fs
\ changed).  A change to the words in dev.img takes dev.img and all
\ overlays but update.ovl (made again at the next start).  neo-min.fs and
\ the other files of the start-up count from the next start: until then
\ name.old  is the way back.
decimal
s" get-as" find-name 0=  s" fload fetch.fs" rot and  evaluate
variable upd-nc   nc-limit @ upd-nc !   0 nc-limit !
3  4 api: u-open ( c-addr u mode ch -- ior )   0 b, 3 b, 1 s, ;in ior, ;api
3  5 api: u-close ( ch -- ior )   0 b, ;in ior, ;api
3  8 api: u-read ( addr u ch -- u' ior )   0 b, 3 w, 1 w, ;in 3 w, ior, ;api
create u-buf 256 allot                   \ a line of files.txt
create u-piece 128 allot                 \ a piece of a file
create u-name 48 allot                   \ the file's name, counted
create u-old 52 allot
: u-cat ( c-addr u -- c-addr' u' )     \ the name and another end
  u-name u-old u-name c@ 1+ move
  u-old count + swap dup >r move  r> u-old c@ + u-old c!  u-old count ;
variable u-dev   variable u-new          \ dev.img goes; how many fetched
: u-add ( a b addr u -- a' b' )   bounds ?do swap i c@ + tuck + loop ;
: u-sum ( c-addr u -- b a true | false ) \ the file's two sums
  0 6 u-open if false exit then
  0 0 begin u-piece 128 6 u-read if drop 0 then  ?dup while
    u-piece swap u-add repeat
  6 u-close drop  swap true ;
: u-line ( -- c-addr u true | false )    \ the next line of files.txt
  0 begin
    u-buf over + 1 5 u-read  swap 1 <> or if
      dup if u-buf swap true else drop false then exit then
    u-buf over + c@ 10 = if u-buf swap true exit then
    1+ 255 min
  again ;
: u-word ( c-addr u -- c-addr' u' c-addr2 u2 )   \ the next word
  begin dup while over c@ bl = while 1 /string repeat then
  2dup  begin dup while over c@ bl <> while 1 /string repeat then
  2swap  2 pick - ;
: u-hex ( c-addr u -- d )   base @ >r hex  0 0 2swap >number 2drop  r> base ! ;
: u-d= ( d1 d2 -- f )   rot = >r = r> and ;
: u-is ( c-addr u -- f )   u-name count compare 0= ;
: u-dev? ( -- )                          \ a file whose words are in dev.img
  s" neo-min.fs" u-is  s" con80.fs" u-is or  s" layers.fs" u-is or
  s" game.fs" u-is or  s" sound.fs" u-is or  s" dev-make.fs" u-is or
  u-dev @ or u-dev ! ;
: u-ovl ( -- f )                         \ name.fs: name.ovl goes; true:
  u-name count  dup 3 > if + 3 - 3 s" .fs" compare 0= else 2drop false then
  if u-name c@ >r  r@ 3 - u-name c!  s" .ovl" u-cat file-delete 0=
    r> u-name c! else false then ;          \ there was one
: u-core ( -- )                          \ sa-core.fs is in both parts of
  s" sa-core.fs" u-is 0= if exit then     \ save-app, which do not see it:
  s" save-app.ovl" file-delete drop  s" sa-write.ovl" file-delete drop ;  \ made again
: u-ovls ( -- )                          \ every name.ovl of files.txt goes
  s" files.txt" 0 5 u-open if exit then   \ (the start-up makes them again),
  begin u-line while                      \ but update.ovl: nothing would
    u-word 46 min dup u-name c!  u-name 1+ swap move  2drop
    s" update.fs" u-is 0= if u-ovl drop then
  repeat  5 u-close drop ;
: u-get ( -- f )                         \ fetch it; true: done
  u-name count type space
  u-name count server+  u-name count get-as
  dup if 1 u-new +!  u-dev?  u-core then ;
: u-size ( c-addr u -- d )   file-stat 2drop ;
: u-file ( c-addr u -- )                 \ one line: name and checksums
  u-word 46 min dup u-name c!  u-name 1+ swap move
  u-name c@ 0= if 2drop exit then
  u-name count u-sum 0= if 2drop ." new: " u-get drop exit then
  2>r  u-word u-hex 2r@ u-d= if 2r> 2drop 2drop exit then  \ the newest
  begin dup while
    u-word u-hex 2r@ u-d= if                     \ an older version
      2r> 2drop 2drop
      s" .old" u-cat 2dup file-delete drop  u-name count 2swap file-rename drop
      u-get 0= if u-old count u-name count file-rename drop exit then
      u-name count u-size  u-old count u-size u-d= 0= if exit then
      u-ovl 0= if exit then                \ (of another size it is made
      u-name count 3 - 2dup type ." .ovl deleted:  need " type  \ again)
      ."  makes it again" cr  exit
    then
  repeat 2drop 2r> 2drop  u-name count type ."  kept, changed here" cr ;
: update ( -- )
  s" files.txt" server+ s" files.txt" get-as 0= if exit then
  s" files.txt" 0 5 u-open if ." No files.txt" cr exit then
  0 u-dev !  0 u-new !
  begin u-line while u-file repeat
  5 u-close drop
  u-dev @ if s" dev.img" file-delete drop  u-ovls
    ." dev.img and the overlays deleted: made again at the next start" cr then
  u-new @ . ." files fetched" cr ;
upd-nc @ nc-limit !
