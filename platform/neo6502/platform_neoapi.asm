; platform_neoapi.asm for the Neo6502 / Neo6502kbd  (named so that it sorts after
; platform.asm: the Makefile assembles the first .asm file of the platform)
; Words for the Neo6502 firmware API (the message block at $FF00), plus
; console fixes for Tali: AT-XY and PAGE (ANSI codes) and KEY?.
; Included from platform_words.asm, so BEFORE taliforth.asm.
;
; A call: wait until the command byte $FF00 is 0, store the parameters
; from $FF04 and the function in $FF01, then store the group in $FF00.
; The firmware clears $FF00 when done; $FF02 then holds an error code.
;
; Most words here are a JSR to neo_call followed by a descriptor:
;
;       .byte group, function, in-specs..., $ff, out-specs..., $ff
;
; neo_call pops the inputs into the parameters (TOS first), makes the call,
; pushes the outputs (first spec deepest) and returns behind the
; descriptor.  The same engine runs descriptors in RAM through the word
; API ( i*x desc -- j*x ), which neo-more.fs uses for the rarer calls.
;
; Specs (o = parameter offset 0..31):
;   $00+o   byte (in or out)            $80+o   cell, 16 bits (in or out)
;   $20+o   string ( c-addr u ), in: copied as a counted string (max 127
;           characters) to a buffer whose address goes to parameter o
;   $40+o   in: a constant byte, which follows the spec in the descriptor
;   $A0+o   out: flag (byte non-zero -> true)
;   $C0+o   double, 32 bits (in or out; high cell on top)
;   $FE     out: the error code ( ior, 0 = ok )
;   $FF     end of the in- or out-specs

; (neo_command, neo_function, neo_error, neo_params: see platform_words.asm)

api_b   = $00               ; spec bases, see above
api_s   = $20
api_k   = $40
api_w   = $80
api_f   = $a0
api_d   = $c0
api_ior = $fe

; A word that is just an API call: name, group, function, in- and
; out-specs (lists, possibly empty).
neo_word .segment label, name, group, fn, ins=[], outs=[]
#nt_header \label, \name
xt_\label:
                jsr neo_call
                .byte \group, \fn
                .byte \ins, $ff
                .byte \outs, $ff
z_\label:       rts
.endsegment


; ---------------------------------------------------------------------
; The engine

neo_call:
        ; Called with JSR, the descriptor follows the JSR.
                pla                     ; return address = descriptor-1
                clc
                adc #1
                sta tmp1
                pla
                adc #0
                sta tmp1+1
                jsr neo_run             ; Y = length of the descriptor
                tya
                clc
                adc tmp1
                sta tmp1
                bcc +
                inc tmp1+1
+               jmp (tmp1)              ; continue behind the descriptor

neo_run:
        ; Run the descriptor at tmp1.  Uses tmp2, tmp3, tmptos.
-               lda neo_command         ; wait for the previous command
                bne -
                lda #<neo_strbuf        ; strings go here, 128 bytes each
                sta tmp2
                lda #>neo_strbuf
                sta tmp2+1
                ldy #1
                lda (tmp1),y
                sta neo_function
                lda #2
                sta tmp3                ; tmp3: index into the descriptor
_in:
                jsr neo_spec
                beq _send
                cmp #api_k
                bcc _byte_or_string
                cmp #api_w
                bcc _constant
                jsr neo_check           ; a cell or a double
                cmp #api_d
                bcc _cell
                lda 0,x                 ; double: the high cell is on top
                sta neo_params+2,y
                lda 1,x
                sta neo_params+3,y
                inx
                inx
                jsr neo_check
_cell:
                lda 1,x
                sta neo_params+1,y
_byte:
                lda 0,x
                sta neo_params,y
                inx
                inx
                bra _in
_byte_or_string:
                jsr neo_check
                cmp #api_s
                bcc _byte
                jsr neo_string
                bra _in
_constant:
                phy
                ldy tmp3
                lda (tmp1),y
                inc tmp3
                ply
                sta neo_params,y
                bra _in

_send:
                lda (tmp1)              ; the group starts the command
                sta neo_command
-               lda neo_command
                bne -
_out:
                jsr neo_spec
                beq _done
                dex
                dex
                cmp #api_ior
                beq _error
                cmp #api_d
                bcs _double
                cmp #api_f
                bcs _flag
                lda neo_params,y        ; byte or cell
                sta 0,x
                stz 1,x
                bit tmp3+1
                bpl _out
                lda neo_params+1,y
                sta 1,x
                bra _out
_flag:
                lda neo_params,y
                beq +
                lda #$ff
+               sta 0,x
                sta 1,x
                bra _out
_double:
                lda neo_params,y
                sta 0,x
                lda neo_params+1,y
                sta 1,x
                dex
                dex
                lda neo_params+2,y
                sta 0,x
                lda neo_params+3,y
                sta 1,x
                bra _out
_error:
                lda neo_error
                sta 0,x
                stz 1,x
                bra _out
_done:
                ldy tmp3
                rts

neo_spec:
        ; Next spec: A = spec, also in tmp3+1, Y = its parameter offset.
        ; Z is set at the end marker $FF.
                ldy tmp3
                inc tmp3
                lda (tmp1),y
                sta tmp3+1
                and #$1f
                tay
                lda tmp3+1
                cmp #$ff
                rts

neo_string:
        ; Pop ( c-addr u ), copy it to (tmp2) as a counted string, store
        ; its address in the parameter, and move tmp2 to the next buffer.
                lda 0,x                 ; ( c-addr u ) -> counted string
                cmp #128                ; at most 127 characters
                bcc +
                lda #127
+               ldy 1,x
                beq +
                lda #127
+               sta (tmp2)
                inx
                inx
                jsr neo_check
                lda 0,x
                sta tmptos
                lda 1,x
                sta tmptos+1
                inx
                inx
                lda (tmp2)
                tay
                beq _done
-               dey                     ; copy the characters, last first
                lda (tmptos),y
                iny
                sta (tmp2),y
                dey
                bne -
_done:
                lda tmp3+1              ; the string's address goes to
                and #$1f                ; the parameter
                tay
                lda tmp2
                sta neo_params,y
                lda tmp2+1
                sta neo_params+1,y
                lda tmp2                ; next string 128 bytes further on
                eor #$80
                sta tmp2
                rts

neo_check:
        ; Is there a cell on the data stack?  Keeps A and Y.
                cpx #dsp0-1
                bpl +
                rts
+               jmp underflow_error

neo_wait:
                lda neo_command
                bne neo_wait
                rts

neo_call_a:
        ; Call group 2 (console) function A, with no parameters set.
                pha
                jsr neo_wait
                pla
                sta neo_function
                lda #2
                sta neo_command
                bra neo_wait


; ---------------------------------------------------------------------
; Console fixes: these are Tali's KEY? and EMIT routines

neo_kbhit:
        ; KEY? : A (and Z) non-zero if a key is waiting.  Keeps X and Y.
                lda #2                  ; console status
                jsr neo_call_a
                lda neo_params          ; $FF: a key is waiting
                rts

neo_putc:
        ; EMIT : like the kernel's WriteCharacter, but understands the
        ; ANSI codes that Tali's AT-XY and PAGE send: ESC [ row ; col H
        ; and ESC [ 2 J.  Keeps A, X and Y.
                pha
                lda neo_ansi
                bne _sequence
                pla
                cmp #AscESC
                beq _escape
                jmp WriteCharacter
_escape:
                sta neo_ansi            ; any non-zero: ESC seen
                rts
_sequence:
                phx
                phy
                tsx
                lda $0103,x             ; the character
                ldy neo_ansi
                cpy #'['
                beq _parameters
                cmp #'['                ; ESC must be followed by [
                bne _end
                sta neo_ansi
                stz neo_ansi_n
                stz neo_ansi_row
                bra _keep
_parameters:
                cmp #';'
                bne +
                lda neo_ansi_n          ; the row is done, the column follows
                sta neo_ansi_row
                stz neo_ansi_n
                bra _keep
+               cmp #'0'
                bcc _end
                cmp #'9'+1
                bcs _final
                sbc #'0'-1              ; C=0 here: digit value
                sta neo_ansi_x
                lda neo_ansi_n          ; n = 10 * n + digit
                asl a
                asl a
                adc neo_ansi_n
                asl a
                adc neo_ansi_x
                sta neo_ansi_n
                bra _keep
_final:
                cmp #'H'
                bne _clear
                jsr neo_wait
                lda neo_ansi_n          ; column, 1-based
                beq +
                dec a
+               sta neo_params
                lda neo_ansi_row        ; row, 1-based
                beq +
                dec a
+               sta neo_params+1
                lda #7                  ; set cursor position
                jsr neo_call_a
                bra _end
_clear:
                cmp #'J'
                bne _end
                lda #12                 ; clear screen
                jsr neo_call_a
_end:
                stz neo_ansi
_keep:
                ply
                plx
                pla
                rts


; ---------------------------------------------------------------------
; Native words

#nt_header api, "api"
xt_api:
        ; API ( i*x desc -- j*x )  run the API call described at desc
                jsr underflow_1
w_api:
                lda 0,x
                sta tmp1
                lda 1,x
                sta tmp1+1
                inx
                inx
                jsr neo_run             ; not JMP: API may be compiled inline
z_api:          rts

#nt_header ms, "ms"
xt_ms:
        ; MS ( u -- )  wait at least u milliseconds (100 Hz timer, so up
        ; to 10 ms more)
                jsr underflow_1
w_ms:
                lda 0,x                 ; tmp2 = u/10 rounded up, plus 1
                sta tmp2
                lda 1,x
                sta tmp2+1
                inx
                inx
                ora tmp2
                beq _done               ; 0 ms
                lda #0
                ldy #16
-               asl tmp2
                rol tmp2+1
                rol a
                cmp #10
                bcc +
                sbc #10
                inc tmp2
+               dey
                bne -
                cmp #1                  ; C=1: add 1 more for a remainder
                lda tmp2
                adc #1
                sta tmp2
                bcc +
                inc tmp2+1
+               jsr ms_timer            ; tmp1 = start
                sta tmp1
                sty tmp1+1
-               jsr ms_timer            ; wait until now - start >= tmp2
                sec
                sbc tmp1
                pha
                tya
                sbc tmp1+1
                tay
                pla
                cmp tmp2
                tya
                sbc tmp2+1
                bcc -
_done:
z_ms:           rts

ms_timer:
        ; A, Y = low cell of the 100 Hz timer
                jsr neo_wait
                lda #1
                sta neo_function
                sta neo_command
                jsr neo_wait
                lda neo_params
                ldy neo_params+1
                rts

; System
#neo_word ticks, "ticks", 1, 1, [], [api_d+0]                  ; ( -- d ) 100 Hz
#neo_word key_down, "key-down?", 1, 2, [api_b+0], [api_f+0]   ; ( keycode -- f )
#neo_word mos, "mos", 1, 8, [api_s+0], [api_ior]              ; ( c-addr u -- ior )

; Console
#neo_word inkey, "inkey", 2, 1, [], [api_b+0]                 ; ( -- char | 0 )
#neo_word defchar, "defchar", 2, 5, [api_b+0, api_b+7, api_b+6, api_b+5, api_b+4, api_b+3, api_b+2, api_b+1], []
                                                ; ( row0 .. row6 char -- )
#neo_word cursor_store, "cursor!", 2, 7, [api_b+1, api_b+0], []   ; ( x y -- )  fast AT-XY
#neo_word screen_size, "screen-size", 2, 9, [], [api_b+0, api_b+1] ; ( -- w h )
#neo_word cursor_fetch, "cursor@", 2, 13, [], [api_b+0, api_b+1]   ; ( -- x y )
#neo_word clear_region, "clear-region", 2, 14, [api_b+3, api_b+2, api_b+1, api_b+0], []
                                                ; ( x1 y1 x2 y2 -- )
#neo_word colours, "colours", 2, 15, [api_b+1, api_b+0], []    ; ( ink paper -- )
#neo_word colours_fetch, "colours@", 2, 18, [], [api_b+0, api_b+1] ; ( -- ink paper )

; Files (names are strings: s" name.dat")
#neo_word dir, "dir", 3, 1, [], []                            ; ( -- )
#neo_word file_load, "file-load", 3, 2, [api_w+2, api_s+0], [api_ior]
                                                ; ( c-addr u addr -- ior )
#neo_word file_save, "file-save", 3, 3, [api_s+0, api_w+4, api_w+2], [api_ior]
                                                ; ( addr len c-addr u -- ior )
#neo_word file_rename, "file-rename", 3, 12, [api_s+2, api_s+0], [api_ior]
                                                ; ( c-addr1 u1 c-addr2 u2 -- ior )
#neo_word file_delete, "file-delete", 3, 13, [api_s+0], [api_ior] ; ( c-addr u -- ior )
#neo_word mkdir, "mkdir", 3, 14, [api_s+0], [api_ior]         ; ( c-addr u -- ior )
#neo_word cd, "cd", 3, 15, [api_s+0], [api_ior]               ; ( c-addr u -- ior )

; Graphics (320 x 240; draw with the colour set by COLOUR)
#neo_word draw_line, "draw-line", 5, 2, [api_w+6, api_w+4, api_w+2, api_w+0], []
                                                ; ( x1 y1 x2 y2 -- )
#neo_word rect, "rect", 5, 3, [api_w+6, api_w+4, api_w+2, api_w+0], []
                                                ; ( x1 y1 x2 y2 -- )
#neo_word ellipse, "ellipse", 5, 4, [api_w+6, api_w+4, api_w+2, api_w+0], []
                                                ; ( x1 y1 x2 y2 -- )
#neo_word plot, "plot", 5, 5, [api_w+2, api_w+0], []          ; ( x y -- )
#neo_word draw_text, "draw-text", 5, 6, [api_s+4, api_w+2, api_w+0], []
                                                ; ( x y c-addr u -- )
#neo_word image, "image", 5, 7, [api_b+4, api_w+2, api_w+0], [] ; ( x y id -- )
#neo_word palette_store, "palette!", 5, 32, [api_b+0, api_b+3, api_b+2, api_b+1], []
                                                ; ( r g b index -- )
#neo_word pixel_fetch, "pixel@", 5, 33, [api_w+2, api_w+0], [api_b+0] ; ( x y -- c )
#neo_word palette_reset, "palette-reset", 5, 34, [], []       ; ( -- )
#neo_word frames, "frames", 5, 37, [], [api_d+0]              ; ( -- d ) frame count
#neo_word palette_fetch, "palette@", 5, 38, [api_b+0], [api_b+1, api_b+2, api_b+3]
                                                ; ( index -- r g b )
#neo_word pixel_store, "pixel!", 5, 39, [api_w+2, api_w+0, api_b+4], []
                                                ; ( c x y -- )  also sets COLOUR to c
#neo_word colour, "colour", 5, 64, [api_b+0], []              ; ( c -- )
#neo_word solid, "solid", 5, 65, [api_b+0], []                ; ( flag -- )
#neo_word draw_size, "draw-size", 5, 66, [api_b+0], []        ; ( n -- )
#neo_word draw_flip, "draw-flip", 5, 67, [api_b+0], []        ; ( bits -- )

; Sprites
#neo_word sprites_reset, "sprites-reset", 6, 1, [], []        ; ( -- )
#neo_word sprite, "sprite", 6, 2, [api_b+0, api_b+5, api_w+3, api_w+1, api_k+6, $80, api_k+7, $80], []
                                                ; ( x y image n -- )  image+64: 32x32
#neo_word sprite_set, "sprite-set", 6, 2, [api_b+0, api_b+7, api_b+6, api_b+5, api_w+3, api_w+1], []
                                                ; ( x y image flip anchor n -- )
                                                ; $80 (x, y: $8080) = unchanged
#neo_word sprite_hide, "sprite-hide", 6, 3, [api_b+0], []     ; ( n -- )
#neo_word sprite_hit, "sprite-hit?", 6, 4, [api_b+2, api_b+1, api_b+0], [api_f+0]
                                                ; ( n1 n2 distance -- f )
#neo_word sprite_fetch, "sprite@", 6, 5, [api_b+0], [api_w+1, api_w+3] ; ( n -- x y )

; Controllers and mouse
#neo_word joy, "joy", 7, 1, [], [api_b+0]       ; ( -- bits )  Y X B A down up right left
#neo_word joy_count, "joy-count", 7, 2, [], [api_b+0]         ; ( -- n )
#neo_word joy_fetch, "joy@", 7, 3, [api_b+0], [api_w+0]       ; ( n -- bits )
#neo_word mouse_move, "mouse-move", 11, 1, [api_w+2, api_w+0], [] ; ( x y -- )
#neo_word mouse_show, "mouse-show", 11, 2, [api_b+0], []      ; ( flag -- )
#neo_word mouse, "mouse", 11, 3, [], [api_w+0, api_w+2, api_b+4, api_b+5]
                                                ; ( -- x y buttons wheel )
#neo_word mouse_q, "mouse?", 11, 4, [], [api_f+0]             ; ( -- f )

; Sound (frequency in Hz, duration in 1/100 s)
#neo_word sound_reset, "sound-reset", 8, 1, [], []            ; ( -- )
#neo_word beep, "beep", 8, 3, [], []                          ; ( -- )
#neo_word tone, "tone", 8, 4, [api_b+0, api_w+3, api_w+1, api_k+5, 0, api_k+6, 0], []
                                                ; ( freq time channel -- )
#neo_word sfx, "sfx", 8, 5, [api_b+0, api_b+1], []          ; ( effect channel -- )
#neo_word sound_q, "sound?", 8, 6, [api_b+0], [api_b+0]       ; ( channel -- notes )
#neo_word sound, "sound", 8, 7, [api_b+0, api_b+8, api_b+7, api_w+5, api_w+3, api_w+1], []
                                                ; ( freq time slide type volume channel -- )
                                                ; type 0 square, 1 noise; volume 0..100

; USB serial adapter on the USB host port (group 14; needs the Neo6502
; firmware with USB serial support), e.g. an ESP32 running ESP-AT
#neo_word usb_serial_q, "usb-serial?", 14, 1, [], [api_f+0]    ; ( -- f ) plugged in?
#neo_word usb_id, "usb-id", 14, 1, [], [api_w+1, api_w+3]      ; ( -- vid pid )
#neo_word usb_baud, "usb-baud", 14, 2, [api_d+0, api_k+4, 0], [api_ior] ; ( d -- ior ) 8N1
#neo_word usb_emit, "usb-emit", 14, 3, [api_b+0], []           ; ( c -- )
#neo_word usb_key, "usb-key", 14, 4, [], [api_b+0]             ; ( -- c ) 0: none
#neo_word usb_key_q, "usb-key?", 14, 5, [], [api_w+0]          ; ( -- n ) bytes waiting
#neo_word usb_read, "usb-read", 14, 6, [api_w+2, api_w+0], [api_w+2] ; ( addr u -- u' )
#neo_word usb_type, "usb-type", 14, 7, [api_w+2, api_w+0], [api_ior] ; ( addr u -- ior )
#neo_word usb_lines, "usb-lines", 14, 8, [api_b+0], [api_ior]  ; ( bits -- ior ) 1 DTR 2 RTS
#neo_word usb_clear, "usb-clear", 14, 9, [], []                ; ( -- ) drop input
