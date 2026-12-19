\ hrsplit.fs - a split screen in the 80x60 mode (hires.fs), done by a
\ 6502 interrupt at a display line:   fload hires.fs  fload hrsplit.fs
\ split-on gives the lower half of the screen its own colour map.

marker -hrsplit
decimal

1 12 api: frame-irq ( f -- )   0 b, ;in ;api   \ firmware: IRQ on / off

create hr-attr2 4800 allot   hr-attr2 4800 $20 fill   \ black on green

\ The handler: the IRQ comes at line 240 (hr-line) or at the vertical
\ blank (-1), and each sets up the other.  It must write 0 to $ff00.
: l, ( n -- )   255 and c, ;
: h, ( n -- )   8 rshift c, ;
: sta, ( addr -- )   $8d c, , ;
: lda#, ( n -- )   $a9 c, l, ;
create split-irq
  $48 c,  0 lda#,  $ff00 sta,               \ pha, acknowledge
  $ad c, hr-regs 16 + ,  $c9 c, $ff c,       \ lda line, cmp #$ff
  $f0 c, 22 c,                               \ beq: it is the blank
  hr-attr2 lda#,  hr-regs 5 + sta,
  hr-attr2 8 rshift lda#,  hr-regs 6 + sta,
  $ff lda#,  hr-regs 16 + sta,  hr-regs 17 + sta,
  $68 c, $40 c,                              \ pla, rti
  hr-attr lda#,  hr-regs 5 + sta,
  hr-attr 8 rshift lda#,  hr-regs 6 + sta,
  240 lda#,  hr-regs 16 + sta,  0 lda#,  hr-regs 17 + sta,
  $68 c, $40 c,

assembler-wordlist >order
: irqs-on [ cli ] ;
: irqs-off [ sei ] ;
previous
variable old-irq

: split-on ( -- )   $fffe @ old-irq !  split-irq $fffe !
  -1 hr-line  1 frame-irq  irqs-on ;
: split-off ( -- )   0 frame-irq  irqs-off  old-irq @ $fffe !
  -1 hr-line  hr-attr hr-regs 5 + !
  s" true watch"  s" watch" find-name 0<> and  evaluate ;   \ neo-min's again
