\ struct.fs - structures as in Forth 2012: a record's fields are words
\ that add their offset.  Overlays: each word comes in when it is used
\ (made once with  need begin-structure  and so on; overlays.fs does it),
\ so they cost no memory while a program runs.
\     begin-structure actor     \ actor: the size of one
\       field:  a-x               \ a cell: offset 0
\       field:  a-y               \ 2
\       cfield: a-kind            \ a byte: 4
\       8 +field a-name           \ 8 bytes: 5
\     end-structure               \ actor is 13
\     create hero actor allot   5 hero a-y !   hero a-kind c@
\ A field is a word  : a-y 2 + ;  of its own, so Tali copies it into
\ the words that use it and the phrase optimizer makes it an add of a
\ number (opt.fs: part of the address), and the size is a constant.
\ Needs neo-min.fs.
decimal
: begin-structure ( "name" -- struct-sys 0 )   \ name ( -- size )
  $1234 constant  latestxt               \ (a number of two bytes: patched)
  dup c@ $A0 <>  over 2 + c@ $A9 <> or abort" begin-structure: this Tali's constants are not known"
  0 ;
: end-structure ( struct-sys n -- )      \ the size into the constant
  2dup swap 3 + c!  8 rshift swap 1+ c! ;
: +field ( n1 n2 "name" -- n3 )          \ name ( addr -- addr+n1 )
  over >r  :  r> postpone literal  postpone +  postpone ;  + ;
: field: ( n1 "name" -- n2 )   2 +field ;
: cfield: ( n1 "name" -- n2 )   1 +field ;
