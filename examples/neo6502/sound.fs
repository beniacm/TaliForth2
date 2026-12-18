\ sound.fs - instruments, notes and songs for the Neo6502's eight voices
\ (firmware with sound functions 12 to 16).  Needs neo-min.fs or
\ neo-more.fs.  Remove with -sound.
\
\ An instrument:
\   instrument: lead   pulse  2 4 10 6 adsr  96 width  6 22 20 vibrato
\ Waves: pulse noise triangle saw, and samples (see below).  Then
\   a d s r adsr         attack, decay, sustain level, release, 0..15 each,
\                        as on the SID (attack 0 is 2 ms, 9 is 250 ms;
\                        decay and release take three times as long)
\   n width              pulse width, 1..255 (128: a square wave)
\   depth rate swing     the width moves by depth, rate in 1/16 Hz
\   depth rate delay vibrato   1/16 semitone, 1/4 Hz, 10 ms
\   n1 n2 ms arp         arpeggio: note, n1 and n2 semitones above, ms each
\   n sweep              the pitch moves n/16 semitone a second (signed)
\   n pan                -128 left .. 0 .. 127 right
\   n loud               1..255
\   offset bank u loop rate samples   signed bytes at offset in a bank
\                        (0 this memory, $90 graphics RAM, $80 screen,
\                        $A0.. flash), u of them, loop: where to go on
\                        from at the end (-1: play once), rate: samples a
\                        second that sound as note 60
\ A sound:   lead 69 note        note 69 (440 Hz; 60 is middle C) on a free voice
\ and  inst pan loudness pitch voice voice-play  for all of it: pitch is
\ note * 256, voice 0..7 or 255 for a free one; it gives the voice back.
\   voice voice-off      lets the note go (255: all)
\   value what voice voice!   changes it: what is 0 pitch, 1 loudness, 2 pan
\
\ A song, played by the firmware while the program does other things:
\   song: tune   150 tempo
\     lead instr  bass instr              \ instruments 0 and 1
\     0 part  m" i0 o4 l8 { [c e g e]2 >c4 <b4 }"
\     1 part  m" i1 o2 l4 { c c g g }"
\   ;song
\   tune play-song      stop-song      song-marker ( -- n )
\ In m" ... ":  c d e f g a b  notes, with # or + (sharp), - (flat) and a
\ length (4 a quarter note, 8, 16, 2, 1; a dot adds half);  r  a rest;
\ &4  the note goes on for that long;  l8  the length of what follows;
\ o4  octave (o4 c is note 60), > and < one up and down;  i0  instrument;
\ v100  loudness, 0..127;  p  pan, 0 left .. 64 .. 127 right;  q6  each
\ note is let go after 6/8 of its length (q8: never);  [ ... ]3  three
\ times;  { ... }  again and again for ever;  !5  marker 5.
\ A part may be written in several m" lines.  A voice a program plays a
\ sound on is silent in the song until that sound has ended.

marker -sound
decimal
variable snd-nc   nc-limit @ snd-nc !   0 nc-limit !

8 12 api: voice-play ( inst pan loudness pitch voice -- voice' )
  0 b, 1 w, 3 b, 4 b, 5 w, 0 7 k, ;in 0 b, ;api
8 13 api: voice-off ( voice -- )   0 b, ;in ;api
8 14 api: voice! ( value what voice -- )   0 b, 1 b, 2 w, ;in ;api
8 15 api: song-do ( addr cmd -- marker ticks state )
  0 b, 1 w, 0 3 k, ;in 3 b, 1 w, 0 b, ;api
8 16 api: sound-volume ( n -- n' )   0 b, ;in 0 b, ;api   \ 128 at the start; 255 asks
: note ( inst note -- )   8 lshift >r  0 127 r> 255 voice-play drop ;
: play-song ( addr -- )   1 song-do drop 2drop ;
: stop-song ( -- )   0 0 song-do drop 2drop ;
: pause-song ( -- )   0 2 song-do drop 2drop ;
: resume-song ( -- )   0 3 song-do drop 2drop ;
: song-marker ( -- n )   0 9 song-do 2drop ;
: song? ( -- f )   0 9 song-do nip nip 0<> ;

\ ---- Instruments ---------------------------------------------------------
variable an-ins                          \ the instrument being written
: i! ( n offset -- )   an-ins @ + c! ;
: instrument: ( "name" -- )
  create  here an-ins !  here 16 erase  16 allot  $f0 2 i!  255 14 i! ;
: pulse ( -- )   0 0 i! ;         : noise ( -- )   1 0 i! ;
: triangle ( -- )   2 0 i! ;      : saw ( -- )   3 0 i! ;
: adsr ( a d s r -- )   swap 16 * + 2 i!  swap 16 * + 1 i! ;
: width ( n -- )   3 i! ;
: swing ( depth rate -- )   5 i! 4 i! ;
: vibrato ( depth rate delay -- )   8 i! 7 i! 6 i! ;
: arp ( n1 n2 ms -- )   10 i!  swap 16 * + 9 i! ;
: sweep ( n -- )   an-ins @ 11 + ! ;
: pan ( n -- )   13 i! ;
: loud ( n -- )   14 i! ;
: samples ( offset bank u loop rate -- )
  4 0 i!  here 12 erase  12 allot  an-ins @ 16 + >r
  r@ 9 + !  dup r@ 6 + !  -1 = r@ 8 + c!  r@ 3 + !  r@ 2 + c!  r> ! ;

\ ---- Songs ---------------------------------------------------------------
variable sg       \ the song being written
variable sg-open  \ a part is being written
variable mp   variable me            \ the text
variable oct   variable len   variable len-now   variable lp
create semi   9 c, 11 c, 0 c, 2 c, 4 c, 5 c, 7 c,      \ a b c d e f g
: song: ( "name" -- )
  create here sg !  0 sg-open !  here 40 erase
  [char] N c, [char] S c, 1 c, 0 c, 2880 , 24 ,  32 allot ;
: tempo ( n -- )   24 * sg @ 4 + ! ;     \ quarter notes a minute
: instr ( inst -- )
  here sg @ -  sg @ 3 + c@ 2* sg @ + 24 + !  1 sg @ 3 + +!
  dup c@ 4 = if 28 else 16 then  here over allot swap move ;
: part-end ( -- )   sg-open @ if $ff c, then  0 sg-open ! ;
: part ( voice -- )
  part-end  true sg-open !  here sg @ - swap 2* sg @ + 8 + !
  -1 len-now !  4 oct !  24 len !  0 lp ! ;
: ;song ( -- )   part-end ;
: mc ( -- c )   mp @ me @ u< if mp @ c@ else 0 then ;
: m+ ( -- )   1 mp +! ;
: m# ( -- n )
  0 begin mc [char] 0 - dup 10 u< while swap 10 * + m+ repeat drop ;
: mlen ( -- n )   \ a length, or the one set by l
  m# ?dup if 96 swap / else len @ then
  mc [char] . = if m+ dup 2/ + then ;
: len, ( n -- )
  dup len-now @ = if drop exit then  dup len-now !
  dup 65 < if 127 + c, else $c2 c, c, then ;
: note, ( semitone -- )
  mc dup [char] # = swap [char] + = or if 1+ m+ then
  mc [char] - = if 1- m+ then
  oct @ 1+ 12 * +  mlen len,  c, ;
: mml ( addr u -- )
  over + me ! mp !
  begin mc ?dup while m+
    dup [char] a - 7 u< if [char] a - semi + c@ note, else
    case
      [char] r of mlen len, $c0 c, endof
      [char] & of mlen len, $c1 c, endof
      [char] l of mlen len ! endof
      [char] o of m# oct ! endof
      [char] > of 1 oct +! endof
      [char] < of -1 oct +! endof
      [char] i of $c3 c, m# c, endof
      [char] v of $c4 c, m# c, endof
      [char] p of $c5 c, m# 64 - 2* c, endof
      [char] q of $cd c, m# c, endof
      [char] ! of $ce c, m# c, endof
      [char] [ of $c6 c, here 0 c, -1 len-now ! endof
      [char] ] of m# swap c! $c7 c, endof
      [char] { of here sg @ - lp ! -1 len-now ! endof
      [char] } of $c8 c, lp @ , endof
    endcase then
  repeat ;
: m" ( "text" -- )   [char] " parse mml ;

snd-nc @ nc-limit !
cr .( Sound words loaded; remove with -sound) cr
