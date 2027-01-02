#!/usr/bin/env python3
# Inspects visible item row bands inside a column of a Columns layout screenshot.
# Reuses the same pure-Python PNG reader approach as check-rows-selected.py.
#
# Usage:
#   check-column-rows.py count <shot.png> [--col N] [--expect K]
#     Finds 1px vertical blade dividers in the lower empty area of the list and
#     counts horizontal row bands inside column N (0-based; default 1 = second column).
#     Exits 1 and prints FAIL if the column is missing or count != K.
#
#   check-column-rows.py diff-ink <shotA.png> <shotB.png> [--col N] [--min-diff P]
#     Compares dark ink pixels (text/icon strokes relative to each row's background)
#     in the row area of column N between two screenshots, ignoring selection shading.
#     Exits 1 and prints FAIL if fewer than P pixels differ.
import argparse
import struct
import sys
import zlib


def read_png(path):
    data = open(path, "rb").read()
    assert data[:8] == b"\x89PNG\r\n\x1a\n", f"not a PNG: {path}"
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


def find_dividers(rows, ch, x_start=260, x_end=1200, y_start=550, y_end=740):
    xs = []
    step = 4
    needed = ((y_end - y_start) // step) * 0.9
    for x in range(x_start, min(x_end, len(rows[0]) // ch)):
        hits = 0
        for y in range(y_start, y_end, step):
            r, g, b = rows[y][x * ch:x * ch + 3]
            if r < 236 and abs(r - b) < 5:
                hits += 1
        if hits >= needed:
            xs.append(x)
    return xs


def column_span(rows, ch, col_index):
    divs = find_dividers(rows, ch)
    if col_index < 1 or col_index > len(divs):
        return None, divs
    if col_index == 1:
        x0 = divs[0] + 1
        x1 = divs[1] if len(divs) >= 2 else None
    else:
        x0 = divs[col_index - 1] + 1
        x1 = divs[col_index] if col_index < len(divs) else None
    return (x0, x1), divs


def detect_row_bands(rows, ch, x0, x1, y0=148, y1=740):
    bg = rows[700][min(x0 + 20, x1 - 1) * ch:min(x0 + 20, x1 - 1) * ch + 3]
    bands = []
    cur = None
    for y in range(y0, y1):
        diff = 0
        for x in range(x0 + 6, x1 - 6):
            r, g, b = rows[y][x * ch:x * ch + 3]
            if max(abs(r - bg[0]), abs(g - bg[1]), abs(b - bg[2])) > 25:
                diff += 1
        if diff >= 8:
            if cur is None:
                cur = [y, y]
            else:
                cur[1] = y
        elif cur is not None and y > cur[1] + 6:
            if cur[1] - cur[0] >= 5:
                bands.append(tuple(cur))
            cur = None
    if cur is not None and cur[1] - cur[0] >= 5:
        bands.append(tuple(cur))
    return bands


def ink_mask(rows, ch, x0, x1, y0=148, y1=420):
    # Text strokes are much darker than both normal and selected row backgrounds.
    mask = set()
    for y in range(y0, y1):
        for x in range(x0 + 6, x1 - 6):
            r, g, b = rows[y][x * ch:x * ch + 3]
            # Exclude bright backgrounds and selection focus borders near the edge.
            if r < 140 and g < 140 and b < 140:
                mask.add((x - x0, y))
    return mask


def main():
    parser = argparse.ArgumentParser()
    sub = parser.add_subparsers(dest="cmd", required=True)

    p_count = sub.add_parser("count")
    p_count.add_argument("shot")
    p_count.add_argument("--col", type=int, default=1)
    p_count.add_argument("--expect", type=int, default=None)

    p_diff = sub.add_parser("diff-ink")
    p_diff.add_argument("shot_a")
    p_diff.add_argument("shot_b")
    p_diff.add_argument("--col", type=int, default=1)
    p_diff.add_argument("--min-diff", type=int, default=20)

    args = parser.parse_args()

    if args.cmd == "count":
        _, _, ch, rows = read_png(args.shot)
        span, divs = column_span(rows, ch, args.col)
        if span is None or span[1] is None:
            print(f"FAIL: column {args.col} not found in {args.shot} (dividers={divs})")
            sys.exit(1)
        x0, x1 = span
        bands = detect_row_bands(rows, ch, x0, x1)
        print(f"shot={args.shot} col={args.col} x=[{x0},{x1}] count={len(bands)} bands={bands}")
        if args.expect is not None and len(bands) != args.expect:
            print(f"FAIL: {args.shot} col {args.col} shows {len(bands)} row(s), expected {args.expect} (bands={bands})")
            sys.exit(1)
    elif args.cmd == "diff-ink":
        _, _, ch_a, rows_a = read_png(args.shot_a)
        _, _, ch_b, rows_b = read_png(args.shot_b)
        span_a, divs_a = column_span(rows_a, ch_a, args.col)
        span_b, divs_b = column_span(rows_b, ch_b, args.col)
        if span_a is None or span_a[1] is None:
            print(f"FAIL: column {args.col} not found in {args.shot_a} (dividers={divs_a})")
            sys.exit(1)
        if span_b is None or span_b[1] is None:
            print(f"FAIL: column {args.col} not found in {args.shot_b} (dividers={divs_b})")
            sys.exit(1)
        width = min(span_a[1] - span_a[0], span_b[1] - span_b[0])
        m_a = ink_mask(rows_a, ch_a, span_a[0], span_a[0] + width)
        m_b = ink_mask(rows_b, ch_b, span_b[0], span_b[0] + width)
        diff = len(m_a ^ m_b)
        print(f"col={args.col} ink_a={len(m_a)} ink_b={len(m_b)} diff={diff}")
        if diff < args.min_diff:
            print(f"FAIL: {args.shot_a} and {args.shot_b} col {args.col} ink looks unchanged (diff={diff} < {args.min_diff})")
            sys.exit(1)


if __name__ == "__main__":
    main()
