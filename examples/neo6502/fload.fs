\ fload.fs - load Forth source files from the Neo6502's USB stick / SD card
\
\ taliforth-neo6502.neo built from this repository already has FLOAD as a
\ native word (platform/neo6502/platform_words.asm).  For a Tali build
\ without it, type these lines in once after starting Tali (comments can
\ be left out), then use:
\
\     fload life.fs
\
\ The file is read one byte at a time through the Neo6502 firmware's file
\ API (group 3) and each line is passed to EVALUATE, so \ comments work.
\ Lines are cut at 255 characters; LF and CR/LF line endings both work.

hex
: wait ( -- ) begin ff00 c@ 0= until ;
: neo ( fn group -- ) swap ff01 c! ff00 c! wait ;
create lbuf 100 allot  variable ch
: getc ( -- c true | false )
  wait 1 ff04 c! ch ff05 ! 1 ff07 ! 8 3 neo  ff02 c@ 0= ff07 @ and if ch c@ true else false then ;
: getline ( -- u more? )
  0 begin getc while dup 0a = if drop true exit then
  dup 0d = if drop else over 0ff < if over lbuf + c! 1+ else drop then then repeat false ;
: fload ( "name" -- )
  wait 0ff ff04 c! 5 3 neo  parse-name dup lbuf c! lbuf 1+ swap move
  1 ff04 c! lbuf ff05 ! 0 ff07 c! 4 3 neo  ff02 c@ if ." can't open" exit then
  begin getline >r lbuf swap evaluate r> 0= until  wait 1 ff04 c! 5 3 neo ;
decimal
