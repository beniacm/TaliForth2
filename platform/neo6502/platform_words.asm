; platform_words.asm for the Neo6502 / Neo6502kbd
; Native words added to the FORTH-WORDLIST for this platform.

; FLOAD ( "name" -- )  load a Forth source file from the Neo6502's
; USB stick / SD card through the firmware's file API (group 3) and
; EVALUATE it line by line, so \ comments work.  LF and CR/LF line
; endings are accepted; lines are cut at 255 characters.  A file that
; cannot be opened prints "can't open".  Loading stops at the first error
; (the next FLOAD typed at the keyboard closes the file).  A file may
; FLOAD others, 6 files deep (on file channels 1-6).  All files share one
; line buffer: FLOAD keeps where each line starts (File Tell, in
; fload_pos), and a nested FLOAD reads the outer file's line again when it
; is done (File Seek), so the rest of that line still runs: several
; FLOADs on a line work.  Forth code that reads lines of the file itself
; ([if].fs) keeps the start there too: 4 bytes, low first, at
; fload_pos - 4 + 4 * channel.
;
; The firmware API: wait until the command byte at $FF00 is zero, store
; the parameters from $FF04 and the function in $FF01, then store the
; group in $FF00; the firmware clears it again when the command is done.

; The line buffer and other state live in free RAM just above the Tali
; image (see fload_buf at the end of platform.asm), not in the dictionary.

neo_command   = $ff00
neo_function  = $ff01
neo_error     = $ff02
neo_params    = $ff04

prev_nt := 0
#nt_header fload, "fload", NN

xt_fload:
w_fload:
                lda insrc               ; typed at the keyboard: no FLOAD is
                ora insrc+1             ; running, so close all files, in case
                bne +                   ; an earlier one stopped on an error
                stz fload_depth
                ldy #$ff
                jsr fload_close
+
                jsr w_parse_name        ; ( addr u )
                lda 2,x                 ; copy the name to neo_strbuf as a
                sta tmp1                ; counted string for File Open (it
                lda 3,x                 ; may be in fload_buf)
                sta tmp1+1
                lda 0,x
                sta neo_strbuf
                tay
                inx                     ; 2drop
                inx
                inx
                inx
_name:
                dey
                cpy #$ff
                beq _open
                lda (tmp1),y
                sta neo_strbuf+1,y
                bra _name
_open:
                lda fload_depth         ; one more file: its channel number
                cmp #6
                bcs _too_deep
                inc fload_depth
                jsr fload_channel       ; File Open: channel, name, mode 0
                lda #<neo_strbuf
                sta neo_params+1
                lda #>neo_strbuf
                sta neo_params+2
                stz neo_params+3
                lda #4
                jsr fload_call
                bne _cant_open
                stz fload_quiet
_line:
                jsr fload_channel       ; File Tell: where the line starts,
                lda #7                  ; kept in fload_pos
                jsr fload_call
                jsr fload_swap
                jsr fload_read
                php                     ; C clear: the end of the file
                jsr fload_evaluate      ; (EVALUATE keeps the return stack)
                plp
                bcs _line
                ldy fload_depth         ; close our channel
                jsr fload_close
                dec fload_depth
                beq _done
                jsr fload_channel       ; inside another FLOAD: File Seek to
                jsr fload_swap          ; the start of its line, and read it
                lda #6                  ; again (fload_buf was used here);
                jsr fload_call          ; the start stays kept, for the next
                jsr fload_swap          ; FLOAD on that line
                jsr fload_read
_done:
                rts

_too_deep:
                lda #<s_too_deep
                bra _message
_cant_open:
                dec fload_depth
                lda fload_quiet         ; autoexec.fs at start-up: if there
                stz fload_quiet         ; is none, say nothing
                bne _quiet
                lda #<s_cant_open
_message:
                sta tmp3
                lda #>s_cant_open       ; both strings are in the same page
                sta tmp3+1
                jmp print_shift_string
_quiet:
                rts

fload_read:
                ; Read a line into fload_buf and fload_len: CR dropped,
                ; cut at 255 characters.  C set: it ended with LF; C
                ; clear: the end of the file (or an error).
                stz fload_len
_char:
                jsr fload_channel       ; File Read: our channel, 1 byte
                lda #<fload_ch
                sta neo_params+1
                lda #>fload_ch
                sta neo_params+2
                lda #1
                sta neo_params+3
                stz neo_params+4
                lda #8
                jsr fload_call
                bne _eof                ; error, or 2 = end of file
                lda neo_params+3
                beq _eof                ; nothing read
                lda fload_ch
                cmp #AscCR
                beq _char               ; drop CR (CR/LF line endings)
                cmp #AscLF
                beq _ret                ; (C set)
                ldy fload_len
                cpy #$ff
                beq _char               ; line too long: drop the rest
                sta fload_buf,y
                inc fload_len
                bra _char
_eof:
                clc
_ret:
                rts

fload_swap:
                ; Swap the parameters 1-4 with the slot of our channel in
                ; fload_pos (4 * channel - 4 to 4 * channel - 1)
                lda fload_depth
                asl
                asl
                tay
                phx
                ldx #4
-               lda neo_params,x
                pha
                lda fload_pos-1,y
                sta neo_params,x
                pla
                sta fload_pos-1,y
                dey
                dex
                bne -
                plx
                rts

fload_evaluate:
                ; EVALUATE the line in fload_buf.  EVALUATE may change the
                ; data stack, so nothing of ours is kept there.
                dex
                dex
                dex
                dex
                lda #<fload_buf
                sta 2,x
                lda #>fload_buf
                sta 3,x
                lda fload_len
                sta 0,x
                stz 1,x
                jmp w_evaluate

fload_close:
                ; File Close: channel in Y ($FF closes all)
                jsr fload_wait
                sty neo_params
                lda #5                  ; fall through

fload_call:
                ; Send function A of group 3 (File I/O), wait for it and
                ; return the error byte in A, with Z set if it is zero.
                sta neo_function
                lda #3
                sta neo_command
fload_wait:
                lda neo_command
                bne fload_wait
                lda neo_error
                rts

fload_channel:
                ; Start a command on the channel of this FLOAD
                jsr fload_wait
                lda fload_depth
                sta neo_params
                rts

s_cant_open:    .shift "can't open"
s_too_deep:     .shift "fload: 6 deep"
.cerror (>s_cant_open) != (>s_too_deep), "FLOAD messages cross a page"

z_fload:

; Words for the firmware API, and the console fixes
.include "platform_neoapi.asm"

