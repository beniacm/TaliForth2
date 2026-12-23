\ break-at.fs - break-at name : the program stops when it gets to the
\ word (see brk.fs).  An overlay that loads brk.fs, which stays while it
\ is used (1.3 KB, until  -brk ); from then on  break-at  is brk.fs's.
\ Needs neo-min.fs.
: break-at ( "name" -- )
  s" fload brk.fs" evaluate  s" break-at" find-name name>int execute ;
