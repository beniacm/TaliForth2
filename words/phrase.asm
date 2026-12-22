; Phrase optimizer and fast literals (neo6502 fork)
; Tali Forth 2 for the 65c02
;
; TALI_OPTION_FASTLIT: a number in a word compiled as calls (NC-LIMIT
; below 10, "small code") is  jsr lit_word .word n  or  jsr lit_byte
; .byte n.  These two do only that, in about 60 cycles; the general
; PUSH_INLINE_LITERAL they replace takes about 220.
;
; TALI_OPTION_PHRASE: with NC-LIMIT 10 or more (a number is inline code
; then) COMPILE, looks back at what it has just compiled: when that was a
; number, or a word that only pushes one (a constant, a variable, a word
; made by CREATE without DOES>, all defined with NC-LIMIT 10 or more), and
; the word now is one of
;
;     @  !  c@  c!  +!  +  -  and  or  xor  =
;
; the two become one piece of code that works on the number itself; it
; never goes on the stack:
;
;   x @     dex dex  lda x  sta 0,x  lda x+1  sta 1,x
;   x !     lda 0,x  sta x  lda 1,x  sta x+1  inx inx
;   5 +     clc  lda 0,x  adc #5  sta 0,x  lda 1,x  adc #0  sta 1,x
;
; What it remembers is in the user page (ph_*_offset): where the last
; number (or word that pushes one) starts, its value, and where it ends.
; That is good only while CP is still at its end.  INTERPRET forgets it
; whenever it runs a word (when compiling, an immediate word: BEGIN or THEN
; take the address after a number).  With a compile hook (opt.fs) it does
; nothing: the hook does its own work.

.if TALI_OPTION_FASTLIT

lit_byte:
        ; """jsr lit_byte  .byte n  ( -- n )"""
                pla
                sta tmp1
                pla
                sta tmp1+1
                dex
                dex
                ldy #1
                lda (tmp1),y
                sta 0,x
                stz 1,x
                tya                             ; one byte to skip
                bra lit_return

lit_word:
        ; """jsr lit_word  .word n  ( -- n )"""
                pla
                sta tmp1
                pla
                sta tmp1+1
                dex
                dex
                ldy #2
                lda (tmp1),y
                sta 1,x
                dey
                lda (tmp1),y
                sta 0,x
                lda #2                          ; two bytes to skip
lit_return:
                sec                             ; the return address is the
                adc tmp1                        ; last byte of the JSR
                sta tmp1
                bcc +
                inc tmp1+1
+
                jmp (tmp1)
.endif


.if TALI_OPTION_PHRASE

ph_compile:
        ; """( xt nt -- ) COMPILE, with the phrase optimizer"""
                ldy #compile_hook_offset+1      ; an optimizer of its own?
                lda (up),y
                bne _call
                ldy #nc_limit_offset+1          ; numbers inline?
                lda (up),y
                bne +
                dey
                lda (up),y
                cmp #template_push_word_tos_size
                bcc _call
+
                ldy #ph_end_offset              ; was the last thing a number?
                jsr ph_at_cp
                bne _plain

                ldy #0                          ; is the word in ph_table?
_find:
                lda ph_table+1,y
                beq _plain                      ; the end of the table
                cmp 3,x
                bne _next
                lda ph_table,y
                cmp 2,x
                beq _found
_next:
                iny
                iny
                iny
                bra _find

_plain:
                ; As Tali does it.  A word that only pushes a number is
                ; remembered as a number afterwards.
                jsr ph_const                    ; C=1: Y/A is its number
                bcc _call
                phy                             ; the number
                pha
                lda cp+1                        ; where its code starts
                pha
                lda cp
                pha
                jsr compile_comma_common
                ldy #ph_start_offset            ; start, value
-
                pla
                sta (up),y
                iny
                cpy #ph_start_offset+4
                bne -
                .cerror ph_end_offset != ph_start_offset+4
                bra ph_end_here_y
_call:
                jmp compile_comma_common

_found:
                lda ph_table+2,y                ; the template
                pha
                inx                             ; drop xt and nt
                inx
                inx
                inx
                ldy #ph_start_offset            ; CP back to the number
                lda (up),y
                sta cp
                iny
                lda (up),y
                sta cp+1
                iny
                lda (up),y                      ; ph_val_offset
                sta tmp2
                iny
                lda (up),y
                sta tmp2+1                      ; tmp2: the number
                ply
_byte:
                lda ph_templates,y
                cmp #$FB
                bcc _code
                beq ph_forget                   ; $FB: the end
                phy
                cmp #$FE
                bcs _imm
                ; $FC: the number as an address, $FD: the number + 1
                and #1
                clc
                adc tmp2
                pha
                lda tmp2+1
                adc #0
                tay
                pla
                jsr cmpl_word_ya
                bra _done
_imm:
                bne _hi                         ; $FE: its LSB, $FF: its MSB
                lda tmp2
                .byte $2C                       ; bit abs: skip the next lda
_hi:
                lda tmp2+1
                jsr cmpl_a
_done:
                ply
                bra _again
_code:
                jsr cmpl_a                      ; (keeps Y)
_again:
                iny
                bra _byte


ph_forget:
        ; """Forget the number"""
                ldy #ph_end_offset+1
                lda #0
                sta (up),y
                rts


ph_at_cp:
        ; """Z=1 if the cell at user page offset Y is CP"""
                lda (up),y
                cmp cp
                bne +
                iny
                lda (up),y
                cmp cp+1
+
                rts


ph_lit_start:
        ; """( n -- n ) LITERAL starts to compile n here"""
                ldy #ph_start_offset
                lda cp
                sta (up),y
                iny
                lda cp+1
                sta (up),y
                iny
                lda 0,x                         ; ph_val_offset
                sta (up),y
                iny
                lda 1,x
                sta (up),y
                rts


ph_end_here:
        ; """The number ends at CP"""
                ldy #ph_end_offset
ph_end_here_y:
                lda cp
                sta (up),y
                iny
                lda cp+1
                sta (up),y
                rts


ph_const:
        ; """( xt nt -- xt nt ) C=1 and A = LSB, Y = MSB if the word only
        ; pushes a number.  Its code is then one of
        ;       ldy #MSB  lda #LSB  dex dex  sta 0,x  sty 1,x  rts
        ;       lda #LSB  dex dex  sta 0,x  stz 1,x  rts
        ;       jsr push_pfa    (CREATE: the number is the address after it)
        ; and, for the first two, it is not NN (VALUE)"""
                lda 2,x
                sta tmp1
                lda 3,x
                sta tmp1+1
                lda (tmp1)
                cmp #OpJSR
                beq _jsr
                tay
                lda (0,x)                       ; VALUE: NN, and TO changes it
                and #NN
                bne _no
                cpy #$A0
                beq _word
                cpy #$A9
                beq _byte
                bra _no
_jsr:
                ldy #1
                lda (tmp1),y
                cmp #<push_pfa
                bne _no
                iny
                lda (tmp1),y
                cmp #>push_pfa
                bne _no
                lda tmp1                        ; the address after the JSR
                clc
                adc #3
                pha
                lda tmp1+1
                adc #0
                tay
                pla
                sec
                rts
_word:
                ldy #template_push_word_tos_size
                lda (tmp1),y
                cmp #OpRTS
                bne _no
                ldy #2
                lda (tmp1),y
                cmp #$A9
                bne _no
                iny                             ; the LSB at 3
                lda (tmp1),y
                pha
                ldy #1                          ; the MSB at 1
                lda (tmp1),y
                tay
                pla
                sec
                rts
_byte:
                ldy #template_push_byte_tos_size
                lda (tmp1),y
                cmp #OpRTS
                bne _no
                ldy #2
                lda (tmp1),y
                cmp #$CA
                bne _no
                dey
                lda (tmp1),y
                ldy #0
                sec
                rts
_no:
                clc
                rts


; The words it knows: xt, template
ph_table:
                .word xt_fetch
                .byte ph_t_fetch-ph_templates
                .word xt_store
                .byte ph_t_store-ph_templates
                .word xt_c_fetch
                .byte ph_t_cfetch-ph_templates
                .word xt_c_store
                .byte ph_t_cstore-ph_templates
                .word xt_plus_store
                .byte ph_t_plusstore-ph_templates
                .word xt_plus
                .byte ph_t_plus-ph_templates
                .word xt_minus
                .byte ph_t_minus-ph_templates
                .word xt_and
                .byte ph_t_and-ph_templates
                .word xt_or
                .byte ph_t_or-ph_templates
                .word xt_xor
                .byte ph_t_xor-ph_templates
                .word xt_equal
                .byte ph_t_equal-ph_templates
                .byte 0, 0                      ; the end (no xt is below 256)

; The templates: code, where $FC is the number as an address (2 bytes),
; $FD the number + 1 as one, $FE its LSB, $FF its MSB, and $FB the end
ph_templates:
ph_t_fetch:     .byte $CA, $CA, $AD, $FC, $95, $00, $AD, $FD, $95, $01, $FB
ph_t_store:     .byte $B5, $00, $8D, $FC, $B5, $01, $8D, $FD, $E8, $E8, $FB
ph_t_cfetch:    .byte $CA, $CA, $AD, $FC, $95, $00, $74, $01, $FB
ph_t_cstore:    .byte $B5, $00, $8D, $FC, $E8, $E8, $FB
ph_t_plusstore: .byte $18, $B5, $00, $6D, $FC, $8D, $FC, $B5, $01, $6D, $FD, $8D, $FD, $E8, $E8, $FB
ph_t_plus:      .byte $18, $B5, $00, $69, $FE, $95, $00, $B5, $01, $69, $FF, $95, $01, $FB
ph_t_minus:     .byte $38, $B5, $00, $E9, $FE, $95, $00, $B5, $01, $E9, $FF, $95, $01, $FB
ph_t_and:       .byte $B5, $00, $29, $FE, $95, $00, $B5, $01, $29, $FF, $95, $01, $FB
ph_t_or:        .byte $B5, $00, $09, $FE, $95, $00, $B5, $01, $09, $FF, $95, $01, $FB
ph_t_xor:       .byte $B5, $00, $49, $FE, $95, $00, $B5, $01, $49, $FF, $95, $01, $FB
                ; ldy #0  lda 0,x  cmp #LSB  bne +  lda 1,x  cmp #MSB  bne +
                ; dey  +  sty 0,x  sty 1,x
ph_t_equal:     .byte $A0, $00, $B5, $00, $C9, $FE, $D0, $07, $B5, $01, $C9, $FF, $D0, $01, $88, $94, $00, $94, $01, $FB
                .cerror * - ph_templates > 255
.endif
