\ bt.fs - the backtrace of the last error: the words that were running
\ when it came, the innermost first, as  name+offset  (the offset of the
\ call in the word, in bytes).  An overlay: it comes in when  bt  is
\ typed (made once with  need bt ).  In the editor: Esc T.
\     bt          walls+40 glide+12 frame+9 play+21 interpret+...
\ The kernel's ABORT (every error ends there) keeps a copy of the return
\ stack (TALI_OPTION_BACKTRACE): this reads that copy, takes the two
\ bytes that are the address after a JSR as a call, and looks for the
\ word that has the JSR in its code.  What else is on the return stack
\ ( >r ) is left out.  Words without a name (:noname, tools that are
\ gone) show as their address in hex.  Needs neo-min.fs.
decimal
variable bt-nc   nc-limit @ bt-nc !   0 nc-limit !
: bt-a ( -- addr )   useraddr @ $80 + ;  \ the kernel's copy
create bt-j 32 cells allot               \ where the calls are
create bt-w 32 cells allot               \ the word of each, or 0
variable bt-n
: bt-len ( -- u )   $FF bt-a 1+ c@ - 64 min ;   \ bytes on the stack
: bt-calls ( -- )                        \ the calls in the copy
  0 bt-n !  0
  begin dup 1+ bt-len u< bt-n @ 32 < and while
    bt-a 2 + over + dup c@ swap 1+ c@ 8 lshift or  2 -      ( i j )
    dup c@ $20 = if
      bt-n @ cells  2dup bt-j + !  bt-w + 0 swap !  1 bt-n +!  drop 2 +
    else drop 1+ then
  repeat drop ;
: bt-word ( nt -- )                      \ is a call in its code?
  dup name>int over wordsize             ( nt xt u )
  bt-n @ 0 ?do
    i cells bt-j + @  2 pick -  over u< if
      i cells bt-w +  dup @ 0= if 3 pick swap ! else drop then
    then
  loop 2drop drop ;
: bt-names ( -- )                        \ every word of every list
  useraddr @ 9 + c@ 0 ?do
    useraddr @ 10 + i 2* + @
    begin ?dup while dup bt-word before repeat
  loop ;
: bt-show ( i -- )
  dup cells bt-w + @ ?dup if
    dup name>string type  [char] + emit
    swap cells bt-j + @  swap name>int -  0 .r
  else cells bt-j + @ ." $" base @ >r hex 0 <# #s #> type r> base ! then
  space ;
: bt ( -- )
  bt-calls  bt-n @ 0= if ." No calls kept" cr exit then
  bt-names
  ." The calls, the innermost first:" cr
  bt-n @ 0 do i bt-show loop cr
  ['] depth 4 + c@ $69 = if
    ['] depth 5 + c@  bt-a c@ - 2/ . ." cells were on the stack" cr
  then ;
bt-nc @ nc-limit !
