#!/usr/bin/env python3
"""Prints 'enabled' or 'disabled' for an accent-blue button in a 1600x1000 screenshot rectangle.

Usage: button-enabled.py PNG x1 y1 x2 y2
"""
import subprocess
import sys

png = sys.argv[1]
x1, y1, x2, y2 = (int(v) for v in sys.argv[2:6])
w = 1600
raw = subprocess.check_output(
    ["ffmpeg", "-nostdin", "-loglevel", "error", "-i", png, "-f", "rawvideo", "-pix_fmt", "rgb24", "-"]
)
blue = 0
for y in range(y1, y2 + 1):
    row = y * w * 3
    for x in range(x1, x2 + 1):
        i = row + x * 3
        r, g, b = raw[i], raw[i + 1], raw[i + 2]
        if b > 140 and r < 40 and g > 70:
            blue += 1
print("enabled" if blue >= 200 else "disabled")
