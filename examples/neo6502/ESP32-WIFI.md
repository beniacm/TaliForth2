# An ESP32 board as a WiFi adapter for the Neo6502

A cheap ESP32 board (sold as "ESP32 NodeMCU", "ESP32 DevKitC", "ESP-32S
development board", ...) plugged into a USB port of the Neo6502 or
Neo6502kbd gives Tali Forth WiFi: web pages over HTTP and HTTPS, TCP,
and downloading files to the Neo6502. The ESP32 runs Espressif's
[ESP-AT](https://github.com/espressif/esp-at) firmware, which makes it a
WiFi modem driven by text commands; `wifi.fs` sends them. The UEXT
connector stays free.

This page sets up the ESP32 once. Then see "WiFi" in
[README.md](README.md) for the words.

## What you need

- **An ESP32 board** with the original ESP32 chip (ESP32-WROOM-32 or
  ESP32-D0WD, 4 MB of flash, which is almost all of them) and a USB
  connector with a USB-serial chip on the board:

  | USB-serial chip | Works |
  |-----------------|-------|
  | CP2102 / CP2104 (Silicon Labs) | yes, tested (NodeMCU, ESP32-D0WDQ6) |
  | CH340 / CH341 (WCH) | yes, supported (not tried) |
  | CH9102 (WCH) | it is a standard CDC ACM device, supported (not tried) |
  | FTDI, PL2303 | supported (not tried) |

  The ready-made image below is for the original ESP32 only; the
  ESP32-S2, S3, C3 and C6 need their own ESP-AT builds.
- **A USB data cable** (some cables only charge).
- **A PC** (Linux, macOS or Windows) to flash the ESP32 once.
- **The Neo6502 firmware with USB serial support**,
  `neo6502-firmware-usbserial-usb.uf2` (or `-sd.uf2` for SD-card
  storage) from the
  [releases](https://github.com/beniacm/TaliForth2/releases). The
  standard firmware does not talk to USB serial adapters.
- **`esp-at-v4.1.1.0-esp32-uart0.bin`**, also from the releases.

## Why a special ESP-AT image

Espressif's ESP-AT for the ESP32 takes its commands on UART1 (GPIO16 and
GPIO17), while the board's USB-serial chip is wired to UART0 (GPIO1 and
GPIO3), which ESP-AT only uses for log messages. So with the standard
image nothing on the USB connector answers AT commands.
`esp-at-v4.1.1.0-esp32-uart0.bin` is Espressif's ESP32-WROOM-32 factory
image of ESP-AT v4.1.1.0 with only the command port moved to UART0, at
115200 baud without flow control (how to make it yourself is at the
end). The board then takes AT commands over its own USB connector, so
the Neo6502 can use it directly.

## 1. Flash ESP-AT on the ESP32

Connect the ESP32 to the PC. On Windows you may need the driver for its
USB-serial chip (CP210x from Silicon Labs, CH340 from WCH); Linux and
macOS have them built in. The board shows up as a serial port:
`/dev/ttyUSB0` on Linux, `/dev/cu.usbserial-...` or
`/dev/cu.SLAB_USBtoUART` on macOS, `COM3` or so on Windows. On Linux your
user needs to be in the `dialout` group (or use `sudo`).

The image is a complete 4 MB flash image and is written at address
`0x0`. It replaces everything on the ESP32.

### Option A: from the browser

In Chrome or Edge, open Espressif's web flasher
<https://espressif.github.io/esptool-js/>:

1. Baudrate 460800 (or 115200 if that fails), **Connect**, choose the
   ESP32's serial port.
2. Flash Address `0x0`, choose `esp-at-v4.1.1.0-esp32-uart0.bin`.
3. **Program**, and wait until it has written and verified it.
4. **Disconnect**, then press the board's **EN** (reset) button.

### Option B: with esptool

```
pip install esptool
esptool --chip esp32 --port /dev/ttyUSB0 -b 460800 read-flash 0 0x400000 my-esp32-backup.bin
esptool --chip esp32 --port /dev/ttyUSB0 -b 460800 write-flash 0x0 esp-at-v4.1.1.0-esp32-uart0.bin
```

Use your port name. The first command saves what is on the ESP32 now
(a few minutes); keep the file to go back later. Older esptool
versions are run as `esptool.py`, with `read_flash` and `write_flash`.
esptool resets the board into its download mode by itself, and back
afterwards.

**If it can't connect** ("Failed to connect to ESP32: No serial data
received"): hold the **BOOT** button, press and release **EN**, then
release BOOT, and try again. Also try another cable or USB port.

## 2. Check it from the PC (optional)

Open the serial port at 115200 baud with CR LF line endings, for
example with pyserial's terminal (with DTR and RTS off: on these boards
they drive EN and BOOT):

```
python -m serial.tools.miniterm --eol CRLF --dtr 0 --rts 0 /dev/ttyUSB0 115200
```

Press EN on the board: after a few lines of boot messages it prints
`ready`. Then type:

```
AT                  -> OK
AT+GMR              -> AT version:4.1.1.0 ... OK
AT+CWMODE=1         -> OK
AT+CWJAP="my-network","my-password"   -> WIFI CONNECTED, WIFI GOT IP, OK
AT+CIPSTA?          -> +CIPSTA:ip:"192.168.1.20" ...
```

The ESP32 keeps the network in its flash and reconnects at power-on, so
if you join it here the Neo6502 is online straight away. Leave miniterm
with Ctrl+].

## 3. Flash the Neo6502 firmware

Hold the RP2040's **BOOT** button on the Neo6502 while connecting the
Neo6502 to a PC by USB: it shows up as a drive named `RPI-RP2`. Copy
`neo6502-firmware-usbserial-usb.uf2` (or `-sd.uf2`) onto it; the
Neo6502 restarts with the new firmware. It is the standard firmware
v1.3.0 plus USB serial adapters, `autoexec.neo` and no start-up beep;
the source is in
[beniacm/neo6502-firmware](https://github.com/beniacm/neo6502-firmware/tree/usb-serial).
To go back, flash an official firmware the same way.

## 4. Use it on the Neo6502

Plug the ESP32 into a USB port of the Neo6502. Copy
`taliforth-neo6502.neo` and `wifi.fs` to the USB stick, start Tali
(`load "taliforth-neo6502.neo"` in BASIC), and:

```
usb-serial? .                         \ -1: the ESP32 is recognised
usb-id swap hex . . decimal           \ its USB IDs, e.g. 10C4 EA60
fload wifi.fs                         \ "no answer from ESP-AT": see below
s" my-network" s" my-password" wifi-join .   \ -1 = connected, remembered
wifi-ip
s" http://example.com/" http-get .
fetch life.fs
```

After the first `wifi-join`, `fload wifi.fs` connects by itself. To
have it loaded at start-up, put `fload wifi.fs` in a file `autoexec.fs`
on the USB stick; to start Tali at power-on, also copy
`taliforth-neo6502.neo` to `autoexec.neo` (see README.md).

## Troubleshooting

| Symptom | What to check |
|---------|---------------|
| `usb-serial?` gives 0 | The Neo6502 firmware with USB serial support is not flashed; a charge-only cable; or a USB-serial chip it does not know (see the table above; `usb-id` shows the IDs of what it found). |
| "no answer from ESP-AT" | The ESP32 does not run the UART0 image (a standard ESP-AT, or its old firmware); check it from a PC as in step 2. Or it is still starting: try `wifi-init .` again, or `esp-reset` (in `wifi-more.fs`). |
| Resets or drops off when joining WiFi | Not enough power from the USB port: the ESP32 draws up to about 0.5 A in bursts. Use a powered USB hub between the Neo6502 and the ESP32. |
| `wifi-join` gives 0 | Wrong name or password, or a 5 GHz-only network (the ESP32 has 2.4 GHz WiFi only). `wifi-scan` (in `wifi-more.fs`) lists what it sees. |
| `fetch` or `wload` says "download failed" | No connection (`wifi-state .` should give 2), the file is not on the server (`server?` shows which one), or the file does not fit in free memory. |

## Going back

To restore what the ESP32 had before, write your backup the same way:

```
esptool --chip esp32 --port /dev/ttyUSB0 write-flash 0x0 my-esp32-backup.bin
```

or flash any other firmware for it (MicroPython, Arduino sketches, the
standard ESP-AT, ...).

## Making the image yourself

The image was made from Espressif's official files with their `at.py`
tool, changing only the command port:

1. Download the ESP-AT v4.1.1.0 firmware for the ESP32-WROOM-32,
   <https://dl.espressif.com/esp-at/firmwares/esp32/ESP32-WROOM-32/ESP32-WROOM-32-AT-V4.1.1.0.zip>,
   and unzip it; the image is
   `ESP32-WROOM-32-AT-V4.1.1.0/factory/factory_WROOM-32.bin`.
2. Get `at.py` of the same version,
   <https://raw.githubusercontent.com/espressif/esp-at/v4.1.1.0/tools/at.py>.
   It needs Python 3 with `setuptools` (`pip install setuptools`).
3. Move the AT port to UART0 (TX GPIO1, RX GPIO3), without flow control:

   ```
   python at.py modify_bin --uart_num 0 --tx_pin 1 --rx_pin 3 \
     --cts_pin -1 --rts_pin -1 --baud 115200 \
     -in factory_WROOM-32.bin -o esp-at-v4.1.1.0-esp32-uart0.bin
   ```

ESP-AT is licensed under the Apache License 2.0 by Espressif Systems.
