#!/usr/bin/env python3
# Waits until column 0 in the Columns layout shows at least <min_rows> rendered row bands on $DISPLAY.
# Exits 1 and prints FAIL loudly if the timeout expires before enough rows are drawn.
#
# Usage: wait-for-column-rows.py <min_rows> [timeout_seconds]
import importlib.util
import os
import subprocess
import sys
import tempfile
import time

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
spec = importlib.util.spec_from_file_location("check_column_rows", os.path.join(SCRIPT_DIR, "check-column-rows.py"))
ccr = importlib.util.module_from_spec(spec)
spec.loader.exec_module(ccr)


def main():
    if len(sys.argv) < 2:
        print("usage: wait-for-column-rows.py <min_rows> [timeout_seconds]", file=sys.stderr)
        sys.exit(2)

    min_rows = int(sys.argv[1])
    timeout = float(sys.argv[2]) if len(sys.argv) >= 3 else 15.0
    display = os.environ.get("DISPLAY")
    if not display:
        print("FAIL: wait-for-column-rows.py: DISPLAY is not set")
        sys.exit(1)

    size = os.environ.get("XVFB_SIZE", "1600x1000")
    deadline = time.monotonic() + timeout
    last_count = 0
    last_divs = []
    last_error = None

    with tempfile.TemporaryDirectory(prefix="lf-wait-rows-") as tmpdir:
        frame_path = os.path.join(tmpdir, "frame.png")
        while time.monotonic() < deadline:
            res = subprocess.run(
                ["ffmpeg", "-nostdin", "-loglevel", "error", "-y", "-f", "x11grab", "-video_size", size, "-i", display, "-frames:v", "1", frame_path],
                capture_output=True,
                text=True,
            )
            if res.returncode != 0:
                last_error = res.stderr.strip() or f"ffmpeg exit {res.returncode}"
                time.sleep(0.2)
                continue

            try:
                _, _, ch, rows = ccr.read_png(frame_path)
                divs = ccr.find_dividers(rows, ch)
                last_divs = divs
                if divs and divs[0] > 280:
                    bands = ccr.detect_row_bands(rows, ch, 260, divs[0])
                    last_count = len(bands)
                    if last_count >= min_rows:
                        print(f"ok: col 0 drew {last_count} row(s) (needed >= {min_rows}, divs={divs})")
                        return
                else:
                    last_count = 0
            except Exception as ex:
                last_error = str(ex)

            time.sleep(0.2)

    print(f"FAIL: timed out after {timeout:.1f}s waiting for >= {min_rows} row(s) in col 0 (last count={last_count}, divs={last_divs}, error={last_error})")
    sys.exit(1)


if __name__ == "__main__":
    main()
