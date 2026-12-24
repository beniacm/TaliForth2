# fake_esp.py - a fake ESP-AT on a pseudo-terminal, for testing wifi.fs,
# fetch.fs, update.fs and remote.fs in the Neo6502 emulator
# (usbserial:<pty>).  Used by neotest.py.
# AT+CIPSTART="UDP","host",port,lport,0 opens a real UDP socket on
# BIND:PORT (BIND default 127.0.0.2; PORT from the environment, else lport)
# with the peer host:PORT; AT+CIPSEND=n takes n bytes after the > and sends
# them; what arrives comes as +IPD,n:data.
# AT+HTTPCLIENT sends the file of that name from the folder FILES (the
# last part of the URL), in +HTTPCLIENT:<n>,<data> pieces, paced as a
# 115200 baud UART.
# usage: FILES=folder [PORT=n] python3 fake_esp.py <link-name>
import os, re, sys, time, tty, select, socket
link = sys.argv[1]
FILES = os.environ["FILES"]
PORT = int(os.environ.get("PORT", 0))
BIND = os.environ.get("BIND", "127.0.0.2")
master, slave = os.openpty()
tty.setraw(slave)
if os.path.lexists(link): os.remove(link)
os.symlink(os.ttyname(slave), link)
log = open(link + ".log", "w", buffering=1)
def send(data):
    for i in range(0, len(data), 64):
        os.write(master, data[i:i+64]); time.sleep(len(data[i:i+64]) / 11520)
udp = None; peer = None; want = 0; buf = b""
# SIGUSR1: the ESP32 restarts (the link is gone, its start-up text comes);
# SIGUSR2: the same without any text
import signal
restart = []
signal.signal(signal.SIGUSR1, lambda *a: restart.append(1))
signal.signal(signal.SIGUSR2, lambda *a: restart.append(2))
while True:
    if restart:
        kind = restart.pop()
        if udp: udp.close()
        udp = None; peer = None; want = 0; buf = b""
        log.write(f"restart {kind}\n")
        if kind == 1:
            send(b"ets Jul 29 2019 12:21:46\r\n\r\nrst:0xc (SW_CPU_RESET),boot:0x13\r\n" + b"load:0x3fff0030,len:1184\r\n" * 6 + b"\r\nready\r\n")
            time.sleep(1.5); send(b"WIFI CONNECTED\r\nWIFI GOT IP\r\n")
    try:
        r, _, _ = select.select([master] + ([udp] if udp else []), [], [], 0.5)
    except InterruptedError:
        continue
    if udp in r:
        data, addr = udp.recvfrom(2048)
        if addr == peer:
            log.write(f"udp in {data!r}\n"); send(b"\r\n+IPD,%d:" % len(data) + data)
        else:
            log.write(f"udp from {addr} dropped\n")
    if master not in r: continue
    buf += os.read(master, 1024)
    while True:
        if want:
            if len(buf) < want: break
            data, buf = buf[:want], buf[want:]; n = want; want = 0
            log.write(f"udp out {data!r}\n")
            if udp: udp.sendto(data, peer)
            send(b"\r\nRecv %d bytes\r\n\r\nSEND OK\r\n" % n); continue
        if b"\r\n" not in buf: break
        line, buf = buf.split(b"\r\n", 1)
        cmd = line.decode(errors="replace")
        log.write(f"{time.strftime('%H:%M:%S')} < {cmd}\n")
        m = re.match(r'AT\+CIPSTART="UDP","([^"]*)",(\d+),(\d+),0', cmd)
        if m:
            if udp: send(b"ALREADY CONNECTED\r\n\r\nERROR\r\n"); continue
            udp = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
            udp.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
            udp.bind((BIND, PORT or int(m.group(3)))); peer = (m.group(1), PORT or int(m.group(2)))
            send(b"CONNECT\r\n\r\nOK\r\n")
        elif cmd.startswith("AT+CIPCLOSE"):
            if udp: udp.close(); udp = None; send(b"CLOSED\r\n\r\nOK\r\n")
            else: send(b"\r\nERROR\r\n")
        elif cmd.startswith("AT+CIPSEND="):
            if not udp: send(b"link is not valid\r\n\r\nERROR\r\n"); continue
            want = int(cmd.split("=")[1]); send(b"\r\nOK\r\n\r\n>")
        elif cmd.startswith("AT+HTTPCLIENT="):
            name = re.search(r'"[^"]*/([^/"]*)"', cmd).group(1)
            path = os.path.join(FILES, name)
            if not os.path.isfile(path): send(b"ERROR\r\n"); continue
            data = open(path, "rb").read()
            m = re.search(r'Range: bytes=(\d+)-(\d+)', cmd)
            if m:
                if int(m.group(1)) >= len(data): send(b"ERROR\r\n"); continue
                data = data[int(m.group(1)):int(m.group(2)) + 1]
            for i in range(0, len(data), 512):
                part = data[i:i+512]; send(b"+HTTPCLIENT:%d," % len(part) + part + b"\r\n")
            send(b"\r\nOK\r\n")
        elif cmd.startswith("AT+CWSTATE?"): send(b'+CWSTATE:2,"test"\r\n\r\nOK\r\n')
        elif cmd.startswith("AT+CIPSTA?"): send(b'+CIPSTA:ip:"10.0.0.2"\r\nOK\r\n')
        elif cmd.startswith("AT"): send(b"OK\r\n")
