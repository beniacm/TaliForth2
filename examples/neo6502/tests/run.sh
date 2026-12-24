#!/bin/bash
# run.sh - the regression run of the Forth side: builds both kernels, then
# runs the checks on the Neo6502 emulator, unattended (about 30 minutes).
# Each check prints PASS or FAIL with a reason; the run ends with a summary
# and exits with 1 when a check failed.
#     tests/run.sh                 all checks
#     tests/run.sh editor tools    only these (after a full run: they use
#                                  the storage folder it made)
#     tests/run.sh -l              the names of the checks
# Settings (environment), with their defaults:
#     NEO_EMU      the emulator, from the firmware with usbserial: and
#                  exitonreset (the fork's usb-serial branch)     neo
#     TASS         64tass, to build the kernels                  64tass
#     PYTHON       a Python 3 with python-xlib                   python3
#     NEO_DISPLAY  the X display for the emulator: an Xvfb is started
#                  there when there is none, and stopped at the end   :93
#     NEO_WORK     the storage folders, logs and screens        tests/work
#     NEO_TEST_PORT  the UDP port of the remote console's check    9100
#     NEO_EMU_OLD  an emulator of a firmware without the store (API 12,
#                  7-10), for the store check's refusal         (none)
#     NEO_BLESS=1  write the expected screens (expect/) instead of
#                  comparing: only when the screens were found right
# Needs: make, git, Xvfb.  The kernels are built in the repository's root.
set -u
here=$(cd "$(dirname "$0")" && pwd)
export NEO_WORK=${NEO_WORK:-$here/work}
export NEO_DISPLAY=${NEO_DISPLAY:-:93}
export NEO_EMU=${NEO_EMU:-neo}
PYTHON=${PYTHON:-python3}
mkdir -p "$NEO_WORK/bin"
if [ -n "${TASS:-}" ]; then
  ln -sf "$TASS" "$NEO_WORK/bin/64tass"
  export PATH="$NEO_WORK/bin:$PATH"
fi
command -v "$NEO_EMU" >/dev/null || { echo "FAIL setup: no emulator $NEO_EMU (NEO_EMU)"; exit 2; }
"$PYTHON" -c "import Xlib" 2>/dev/null || { echo "FAIL setup: $PYTHON has no python-xlib (PYTHON)"; exit 2; }
xpid=
xup() { "$PYTHON" -c "from Xlib import display; display.Display('$NEO_DISPLAY')" 2>/dev/null; }
if ! xup; then
  Xvfb "$NEO_DISPLAY" -screen 0 1280x1024x24 -nolisten tcp >/dev/null 2>&1 &
  xpid=$!
  for i in $(seq 50); do xup && break; sleep 0.2; done
fi
trap '[ -n "$xpid" ] && kill $xpid' EXIT
"$PYTHON" "$here/neotest.py" "$@"
exit $?
