#!/usr/bin/env python3
# Lists every visible checked selection checkbox band (y center) in a Details screenshot.
# Usage: check-rows-selected.py shot.png [top bottom [left right]]
import struct
import sys
import zlib


def read_png(path):
    data = open(path, "rb").read()
    assert data[:8] == b"\x89PNG\r\n\x1a\n", "not a PNG"
    pos, chunks = 8, []
    while pos < len(data):
        length, kind = struct.unpack(">I4s", data[pos:pos + 8])
        chunks.append((kind, data[pos + 8:pos + 8 + length]))
        pos += 12 + length
    width, height, depth, color, _, _, interlace = struct.unpack(">IIBBBBB", chunks[0][1])
    assert depth == 8 and color in (2, 6) and interlace == 0, "unsupported PNG"
    channels = 3 if color == 2 else 4
    raw = zlib.decompress(b"".join(c for k, c in chunks if k == b"IDAT"))
    stride = width * channels
    rows, prev = [], bytearray(stride)
    for y in range(height):
        base = y * (stride + 1)
        kind, line = raw[base], bytearray(raw[base + 1:base + 1 + stride])
        for i in range(stride):
            left = line[i - channels] if i >= channels else 0
            up = prev[i]
            upleft = prev[i - channels] if i >= channels else 0
            if kind == 1:
                line[i] = (line[i] + left) & 255
            elif kind == 2:
                line[i] = (line[i] + up) & 255
            elif kind == 3:
                line[i] = (line[i] + (left + up) // 2) & 255
            elif kind == 4:
                p = left + up - upleft
                pa, pb, pc = abs(p - left), abs(p - up), abs(p - upleft)
                pred = left if pa <= pb and pa <= pc else up if pb <= pc else upleft
                line[i] = (line[i] + pred) & 255
        rows.append(line)
        prev = line
    return width, height, channels, rows


def main():
    top = int(sys.argv[2]) if len(sys.argv) > 2 else 188
    bottom = int(sys.argv[3]) if len(sys.argv) > 3 else 757
    left, right = (int(sys.argv[4]), int(sys.argv[5])) if len(sys.argv) > 5 else (283, 302)
    _, height, channels, rows = read_png(sys.argv[1])
    hits = []
    for y in range(top, min(bottom, height)):
        count = 0
        for x in range(left, right):
            r, g, b = rows[y][x * channels:x * channels + 3]
            if r < 40 and 60 < g < 120 and 130 < b < 190:
                count += 1
        if count >= 6:
            hits.append(y)

    # Group contiguous scanlines into individual checkboxes
    bands = []
    for y in hits:
        if bands and y <= bands[-1][1] + 2:
            bands[-1] = (bands[-1][0], y)
        else:
            bands.append((y, y))

    centers = [(a + b) // 2 for a, b in bands]
    gaps = []
    if len(centers) >= 2:
        diffs = sorted(centers[i + 1] - centers[i] for i in range(len(centers) - 1))
        pitch = diffs[len(diffs) // 2]
        for i in range(len(centers) - 1):
            d = centers[i + 1] - centers[i]
            if d > pitch * 1.4:
                gaps.append((centers[i], centers[i + 1], round(d / pitch) - 1))
    print(f"count={len(centers)} ys={centers} gaps={gaps}")


main()
