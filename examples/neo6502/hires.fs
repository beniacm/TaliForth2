\ hires.fs - 80x60 text at 640x480 for Tali Forth 2 on the Neo6502.
\ Needs the beniacm firmware with retro screen mode 7 and neo-more.fs:
\   fload neo-more.fs  fload hires.fs  hires
\
\ The HDMI output is 640x480; the Neo's usual display is 320x240, each
\ pixel sent twice.  In mode 7 the video core builds every line at the
\ full resolution from 6502 memory as it is sent: 80x60 characters of
\ 8x8, a colour byte per character (ink low nibble, paper high nibble,
\ palette entries 0-15).  Graphics and sprites are not shown meanwhile.
\ With the console flag on, Tali's prompt, EMIT, PAGE and AT-XY use the
\ 80x60 screen.  lores goes back to 320x240.  Remove with -hires.

marker -hires
decimal

5 68 api: hr-set ( regs -- ior )   0 w, ;in ior, ;api   \ 0: stop

create hr-regs 18 allot   hr-regs 18 erase
create hr-text 4800 allot                \ 80x60 character codes
create hr-attr 4800 allot                \ 80x60 colour bytes

: hr-chars! ( addr -- )   hr-regs 3 + ! ;   \ 256x8 font, 0: built in
: hr-colour ( attr -- )   hr-regs 13 + c! ; \ the console's colours
: hr-fine ( n -- )   hr-regs 14 + c! ;      \ 0-7 lines up
: hr-stride ( n -- )   hr-regs 15 + c! ;    \ row to row, 0: 80
: hr-line ( n -- )   hr-regs 16 + ! ;       \ interrupt line, -1 none

: hires ( -- )
  7 hr-regs c!  hr-text hr-regs 1+ !  0 hr-chars!  hr-attr hr-regs 5 + !
  1 hr-regs 12 + c!  $02 hr-colour  0 hr-fine  0 hr-stride  -1 hr-line
  hr-regs hr-set drop  page ;
: lores ( -- )   0 hr-regs c!  0 hr-set drop  page ;

\ Every character in every colour pair.
: hr-demo ( -- )
  4800 0 do
    i 96 mod 32 +  hr-text i + c!
    i 80 /  i 80 mod 5 / 16 * +  255 and  hr-attr i + c!
  loop ;
