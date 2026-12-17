\ fs2blk.fs - copy a Forth source file into blocks, on the Neo6502
\
\   fload fs2blk.fs
\   1 fs>blocks life.fs        \ write it to blocks 1, 2, ... (blk00001.fb ...)
\
\ It prints the blocks used and the THRU command that loads them, e.g.
\ "blocks 1 to 15   load with:  1 15 thru".
\
\ Each source line becomes one 64-character block line, 16 per block, and
\ blank lines are skipped.  At most 63 characters are stored per line:
\ block lines have no line ending, so the last column stays blank to keep
\ the last word of a line apart from the first word of the next.  A longer
\ line is shortened: a comment line (starting with \) is cut, a code line loses its
\ trailing \ comment.  A code line that is still too long is wrapped at a
\ space and reported; check those lines, because a string or a ( comment )
\ must not be split.  A ( comment ) must also not continue from one block
\ into the next.
\
\ Needs the block storage of taliforth-neo6502.neo from this repository.
\ Uses file channel 3.  Remove it again with:   -fs2blk

marker -fs2blk
decimal

: fwait ( -- )   begin $ff00 c@ 0= until ;
: fcall ( fn -- err )   $ff01 c! 3 $ff00 c! fwait $ff02 c@ ;   \ file API
create fbuf 256 allot  variable fch
: fgetc ( -- c true | false )
  fwait 3 $ff04 c! fch $ff05 ! 1 $ff07 ! 8 fcall 0= $ff07 @ and
  if fch c@ true else false then ;
: fgetline ( -- addr u more? )
  0 begin fgetc while dup 10 = if drop fbuf swap true exit then
  dup 13 = if drop else over 255 < if over fbuf + c! 1+ else drop then then
  repeat fbuf swap false ;

variable blk#  variable line#  variable src#
: put ( addr u -- )             \ store as the next block line
  line# @ 0= if blk# @ buffer 1024 blank then
  blk# @ block line# @ 64 * + swap move update
  1 line# +!  line# @ 16 = if 0 line# !  1 blk# +! then ;
: -comment ( addr u -- addr u' )   \ cut a trailing " \ " comment
  2dup s"  \ " search if nip - else 2drop then -trailing ;
: break ( addr u -- n )         \ length up to the last space in 63 chars
  drop dup 63 + begin 1- 2dup = over c@ bl = or until
  2dup = if 2drop 63 else swap - then ;
: wrap ( addr u -- )            \ store a long line in pieces
  ." wrapped line " src# @ . cr
  begin dup 63 > while
    2dup break >r  over r@ put  r> /string -leading
  repeat  dup if put else 2drop then ;
: store-line ( addr u -- )
  -trailing dup 0= if 2drop exit then
  dup 63 > if
    over c@ [char] \ = if 63 min -trailing put exit then
    -comment dup 0= if 2drop exit then
    dup 63 > if wrap exit then
  then put ;

: fs>blocks ( first "name" -- )
  dup 1 < if drop ." start at block 1 or higher" cr exit then
  dup blk# !  0 line# !  0 src# !
  fwait 3 $ff04 c! 5 fcall drop                  \ close channel 3
  parse-name dup fbuf c! fbuf 1+ swap move
  3 $ff04 c! fbuf $ff05 ! 0 $ff07 c! 4 fcall     \ open it, read only
  if drop ." can't open" cr exit then
  begin 1 src# +! fgetline >r store-line r> 0= until
  fwait 3 $ff04 c! 5 fcall drop
  line# @ 0= if -1 blk# +! then  flush
  cr ." blocks " dup . ." to " blk# @ .
  ."   load with:  " . blk# @ . ." thru" cr ;
