; Programmer  : Sam Colwell
; File        : platform-neo6502.asm
; Date        : 2024-02
; Description : A platform file for the Neo6502 board.
; use "make taliforth-neo6502.bin" from main Tali directory to generate
; binary.  For the simulator (which starts in Neo6502 BASIC) place the
; binary file in the "storage" folder and use the following commands to
; load and start Tali Forth 2.
;
; The Neo6502 has RAM everywhere except its 6502 kernel at $FC00-$FFFF, so
; Tali is placed as high as it fits: its code ends just below $FC00 (leaving
; room for the FLOAD buffer) and the dictionary gets all the RAM below it.
; The start address therefore moves when Tali grows or shrinks; build the
; .neo file with "make taliforth-neo6502.neo", which takes the address from
; the label map, and load it from BASIC with
;
; load "taliforth-neo6502.neo"
;
; simulator commandline:
; neo taliforth-neo6502.neo

        ; 65C02 processor (Tali will not compile on older 6502)
        .cpu "65c02"
        ; No special text encoding (e.g. ASCII)
        .enc "none"

neo_kernel = $fc00               ; the Neo6502's 6502 kernel, top 1 KB
tali_pages = (tali_end - kernel_init + $ff) >> 8
tali_start = neo_kernel - (tali_pages << 8) - $300 ; $300: buffers, see the end
ram_end = tali_start-1          ; RAM for Tali's dictionary etc. ends here
        ; Where to start Tali Forth 2 (it is loaded into RAM)
        * = tali_start

; I/O facilities are handled in these separate kernel files because of their


; OPTIONAL WORDSETS - include all features by default
;TALI_OPTIONAL_WORDS := [ "ed", ... ]
; The lean variant ("make taliforth-neo6502-lean.neo VARIANT=lean") is for
; work that needs the memory, a game with its tools: it leaves out the line
; editor ED, the block words with the block editor and the RAM drive,
; the disassembler with SEE, and ENVIRONMENT? (with its tables, 300 bytes:
; room for the faster name search), and seven words rarely used ("rare":
; hexstore execute-parsing evaluate* havekey root-wordlist bell sliteral,
; room for the name cache).  That is 4.1 KB less code and no 1 KB block
; buffer: 5 KB more for the dictionary.  SEE is in examples/neo6502/see.fs
; instead, written in Forth and loaded from a file when the word is used
; ("nosee" takes the kernel's own, which could only dump, out).
.if VARIANT == "lean"
TALI_OPTIONAL_WORDS := [ "facility", "assembler", "wordlist", "nosee" ]
.endif

; Neo6502 uses CR
TALI_OPTION_CR_EOL := [ "cr" ]

; The cursor keys send ctrl-W (up), ctrl-S (down), ctrl-A (left) and
; ctrl-D (right), which the console obeys: up and down recall the input
; history, the others are ignored, and a recalled line replaces the
; typed one with backspaces (CR is a new line here).
TALI_OPTION_HISTORY_PREV := $17
TALI_OPTION_HISTORY_NEXT := $13
TALI_OPTION_HISTORY_BS := 1
TALI_OPTION_ACCEPT_NO_CTRL := 1

; Put the kernel init first (at tali_start)

kernel_init:
        ; """Initialize the hardware. This is called with a JMP and not
        ; a JSR because we don't have anything set up for that yet.
        ; At the end, we JMP to the label forth to start the Forth system.
        ; """

                stz neo_ansi            ; no ANSI sequence started (neo_putc)
                lda #1                  ; the first FLOAD, of autoexec.fs at
                sta fload_quiet         ; start-up, is silent if there is none
                stz fload_depth         ; no FLOAD running
                ldx #127                ; the name cache is empty
-               stz cache_tab,x
                dex
                bpl -
.if VARIANT != "lean"
                jsr neo_install_blocks  ; blocks in files (platform_blocks.asm)
.endif
                jmp forth               ; (the start-up text: user_words_start)


; Map kernel_getc and kernel_putc to Neo6502 API routines.
ReadCharacter = $ffee
WriteCharacter = $fff1
kernel_getc = ReadCharacter
kernel_putc = neo_putc          ; WriteCharacter, plus ANSI AT-XY and PAGE
kernel_kbhit = neo_kbhit        ; for KEY?

kernel_bye:
                ; Start BASIC. (BRK would reset the Neo6502, which runs
                ; autoexec.neo again if there is one.)
                sei
                cld
                ldx #$ff
                txs
                jsr fload_wait          ; System 3: load BASIC
                lda #3
                sta neo_function
                lda #1
                sta neo_command
                jsr fload_wait
                jmp ($0000)             ; and start it


; Put the guts of Tali Forth 2 here.
; Native words for this platform (FLOAD).  These must be included
; BEFORE taliforth.asm.
.include "platform_words.asm"

.include "../../taliforth.asm" ; zero page variables, definitions

; Block storage in files (needs TALI_OPTIONAL_WORDS, so after taliforth.asm)
.include "platform_blocks.asm"

; Evaluated at the end of COLD: Tali's start-up messages, then the file
; autoexec.fs on the storage, if there is one (see fload_quiet).
user_words_start:
        .text "cr .( Tali Forth 2 for the 65c02 on the Neo6502) "
        .text "cr .( Version 1.1  06. Apr 2024 ) "
        .text "cr .( Copyright 2014-2024 Scot W. Stevenson, Sam Colwell, Patrick Surry) "
        .text "cr .( Tali Forth 2 comes with absolutely NO WARRANTY) "
        .text "cr .( Type 'bye' to exit) cr "
        .text "fload autoexec.fs "
user_words_end:

; (The start-up text is the last thing in the kernel, so the end is easy
; to see in hex dumps.  It also says what other platforms print from
; s_kernel_id in kernel_init: that string is left out here.)
tali_end:

; Buffers in the free RAM just above the Tali image, below the Neo6502
; kernel (nothing is assembled here): FLOAD's line buffer (which also
; holds the file name) and state, the state of neo_putc's ANSI decoder,
; and two 128 byte buffers for strings passed to the firmware API.
fload_buf    = (* + $ff) & $ff00
fload_len    = fload_buf + $100
fload_ch     = fload_buf + $101
neo_ansi     = fload_buf + $102    ; 0, ESC or '[' (in a sequence)
neo_ansi_n   = fload_buf + $103    ; the number being read
neo_ansi_row = fload_buf + $104    ; the first number (row)
neo_ansi_x   = fload_buf + $105    ; a digit
fload_quiet  = fload_buf + $106    ; non-zero: no "can't open" (autoexec.fs)
fload_depth  = fload_buf + $107    ; files being loaded = channel of the last
fload_pos    = fload_buf + $108    ; 6 x 4 bytes: where each file's line starts
cache_tab    = fload_buf + $120    ; FIND-NAME's name cache: 64 nt (cache_sync)
cache_snap   = fload_buf + $1a0    ; the word lists and the search order it knew
cache_snap_n = marker_end_offset - wordlists_offset
.cerror cache_snap + cache_snap_n > fload_buf + $200, "the name cache is too large"
neo_strbuf   = fload_buf + $200
.cerror neo_strbuf + $ff >= neo_kernel, "buffers overlap the Neo6502 kernel"


; END

