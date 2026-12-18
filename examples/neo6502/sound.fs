\ sound.fs - instruments, notes and songs for the Neo6502's eight voices
\ (firmware with sound functions 12 to 16).  Needs neo-min.fs or
\ neo-more.fs.  Remove with -sound.
\ The words that play are here.  Those that instruments and songs are
\ written with (instrument: song: and what is between them) are in art.fs:
\ a file of sounds loads it, and drops it at its end with -tools.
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

snd-nc @ nc-limit !
cr .( Sound words loaded; remove with -sound) cr
