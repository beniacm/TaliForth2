; platform_blocks.asm for the Neo6502 / Neo6502kbd
; Included AFTER taliforth.asm (these routines need no dictionary headers,
; and TALI_OPTIONAL_WORDS is only defined from there on).

neo_install_blocks:
        ; Called from kernel_init, before COLD.
.if "block" in TALI_OPTIONAL_WORDS
        ; Store blocks in files on the USB stick / SD card: point the
        ; startup values of BLOCK-READ-VECTOR and BLOCK-WRITE-VECTOR,
        ; which COLD copies into the user variables, at our routines.
        ; (The whole image is in RAM, so the table can be patched.)
                lda #<fblock_read
                sta cold_user_table+blockread_offset
                lda #>fblock_read
                sta cold_user_table+blockread_offset+1
                lda #<fblock_write
                sta cold_user_table+blockwrite_offset
                lda #>fblock_write
                sta cold_user_table+blockwrite_offset+1
.endif
                rts

.if "block" in TALI_OPTIONAL_WORDS
; ---------------------------------------------------------------------
; Block storage: block n is the file blkNNNNN.fb (five decimal digits,
; e.g. blk00001.fb) on the USB stick / SD card, one file per block.
; A block without a file reads as 1024 spaces.  kernel_init installs
; these routines in BLOCK-READ-VECTOR and BLOCK-WRITE-VECTOR, so the
; standard block words (BLOCK, LIST, LOAD, THRU, FLUSH) and the block
; editor (EDITOR-WORDLIST) work with them.  Channel 2 is used for reads;
; writes use Store File, which opens and closes its own channel.

fblock_read:
        ; ( addr u -- )  read block u into the buffer at addr
                jsr fblock_name         ; ( addr )
                lda 0,x                 ; fill the buffer with spaces first
                sta tmp1
                lda 1,x
                sta tmp1+1
                phx
                ldx #4                  ; 4 pages of 256 bytes
                ldy #0
                lda #AscSP
-
                sta (tmp1),y
                iny
                bne -
                inc tmp1+1
                dex
                bne -
                plx

                jsr fload_wait          ; File Open: channel 2, read only
                lda #2
                sta neo_params
                lda #<fblock_nm
                sta neo_params+1
                lda #>fblock_nm
                sta neo_params+2
                stz neo_params+3
                lda #4
                jsr fload_call
                bne _blank              ; no file: leave the block blank

                lda #2                  ; File Read: channel 2, 1024 bytes
                sta neo_params
                lda 0,x
                sta neo_params+1
                lda 1,x
                sta neo_params+2
                stz neo_params+3
                lda #4
                sta neo_params+4
                lda #8
                jsr fload_call
                ldy #2                  ; File Close: channel 2
                jsr fload_close
_blank:
                inx                     ; drop addr
                inx
                rts

fblock_write:
        ; ( addr u -- )  write the buffer at addr to block u
                jsr fblock_name         ; ( addr )
                jsr fload_wait          ; Store File: name, addr, 1024 bytes
                lda #<fblock_nm
                sta neo_params
                lda #>fblock_nm
                sta neo_params+1
                lda 0,x
                sta neo_params+2
                lda 1,x
                sta neo_params+3
                stz neo_params+4
                lda #4
                sta neo_params+5
                lda #3
                jsr fload_call
                bne _failed
                inx                     ; drop addr
                inx
                rts
_failed:
                lda #<s_write_failed
                sta tmp3
                lda #>s_write_failed
                sta tmp3+1
                jsr print_shift_string
                jmp w_abort

fblock_name:
        ; ( u -- )  put block number u as five decimal digits in fblock_nm
                lda 0,x
                sta tmp2
                lda 1,x
                sta tmp2+1
                inx
                inx
                phx
                ldx #0
_digit:
                lda #'0'
                sta fblock_nm+4,x
_subtract:
                lda tmp2                ; tmp2 - 10^(4-x), done when it borrows
                sec
                sbc _powers_lo,x
                tay
                lda tmp2+1
                sbc _powers_hi,x
                bcc _next
                sta tmp2+1
                sty tmp2
                inc fblock_nm+4,x
                bra _subtract
_next:
                inx
                cpx #5
                bne _digit
                plx
                rts
_powers_lo:     .byte <10000, <1000, <100, <10, <1
_powers_hi:     .byte >10000, >1000, >100, >10, >1

fblock_nm:      .byte 11                ; counted file name, digits filled in
                .text "blk00000.fb"
s_write_failed: .shift "block write failed"
.endif
