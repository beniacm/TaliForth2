; Fast literals (neo6502 fork)
; Tali Forth 2 for the 65c02
;
; TALI_OPTION_FASTLIT: a number in a word compiled as calls (NC-LIMIT
; below 10, "small code") is  jsr lit_word .word n  or  jsr lit_byte
; .byte n.  These two do only that, in about 60 cycles; the general
; PUSH_INLINE_LITERAL they replace takes about 220.
;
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
