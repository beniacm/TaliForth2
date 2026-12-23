\ [if].fs - [if] [else] [then]: parts of the source that are loaded or
\ not, as the flag before [if] says (Forth 2012).  Overlays: each comes
\ in when it is used (made once with  need [if]  need [else]  need [then];
\ overlays.fs does it), so they cost no memory when they are not used.
\     s" pixels" find-name 0= [if] .( no pixels here) [else] pixels [then]
\ [if] with a false flag skips words (over lines too) to the [else] or
\ [then] that belongs to it, with other [if]s inside counted; in upper
\ or lower case; in a file they skip whole lines.  In a definition they
\ are met while compiling, when no overlay is looked for: load them first,
\     overlay [if]   : t  [ debug? ] [if] .s [then] ... ;
\ ( -tools  takes them out again).  Needs neo-min.fs.
decimal
create [w] 8 allot
3 8 api: [rd] ( addr u ch -- u' ior )   0 b, 3 w, 1 w, ;in 3 w, ior, ;api
3 7 api: [tl] ( ch -- d ior )   0 b, ;in 1 d, ior, ;api
source drop constant [fb]      \ FLOAD's line buffer (this file is FLOADed)
\ Kernels from 23 December 2026 keep where each file's line starts, at
\ [fb] 260 + 4 * channel, and  [line]  does too; older ones keep nothing
\ there, and  [line]  then leaves those bytes alone.  The test: here the
\ file is at the end of this line = the start kept + the line + LF (CR LF).
[fb] 263 + c@  dup [tl] 2drop  swap 4 * [fb] 260 + + @ -  source nip -
1 3 within constant [new]
\ Said once: ovlmake.fs loads this file twice for each of [if] [else] [then]
\ (tooling is set the second time); here only the first time for [if].
[new] 0=  tooling c@ 0= and  s" %make" find-name 0=
o-name count s" [if]" compare 0= or  and  constant [say]
s\" \r[if].fs: a kernel older than 23 December 2026: after\r" [say] and type
s\" an fload in a line that [else] read, that line ends\r" [say] and type
: [lc] ( c-addr u -- c-addr' u )         \ in lower case, at most 7
  7 min  tuck 0 ?do  dup i + c@  dup [char] A [char] Z 1+ within
    if 32 + then  [w] i + c!  loop  drop [w] swap ;
: [set] ( n -- true )   >in 2 - !  0 >in !  true ;   \ the line's length
: [line] ( -- f )              \ the next line of the source: REFILL, or
  source-id 0= if refill exit then            \ in FLOAD the file's next
  source drop [fb] <>  [fb] 263 + c@ 0=  or if false exit then   \ line
  \ where the line starts, kept where FLOAD keeps it (for an fload in it)
  [new] if  [fb] 263 + c@  dup [tl] drop
    rot 4 * [fb] 260 + +  tuck 2 + ! !  then
  0 begin  dup 255 < while
    dup [fb] + 1 [fb] 263 + c@ [rd]  swap 0= or      \ the end of the file
    if  dup if [set] else drop false then exit then
    dup [fb] + c@  dup 10 = if drop [set] exit then
    13 <> if 1+ then  repeat  [set] ;
: [else] ( -- )                          \ skip to the [then] of this one
  1 begin
    begin parse-name dup while  [lc]
      2dup s" [if]" compare 0= if 2drop 1+ else
      2dup s" [else]" compare 0= if 2drop 1- dup if 1+ then else
      s" [then]" compare 0= if 1- then then then
      ?dup 0= if exit then
    repeat 2drop
  [line] 0= until drop ; immediate
: [if] ( f -- )   0= if postpone [else] then ; immediate
: [then] ( -- ) ; immediate
