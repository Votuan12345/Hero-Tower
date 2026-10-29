"""Gop cac Level_NN.svg thanh 1 file luoi 5 cot (giong bo cuc trang Figma) de keo 1 lan vao Figma."""
import os, re, sys

src, out, first, last = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
GAP, COLS = 60, 5
parts, x, y, row_h, col, width = [], 0, 0, 0, 0, 0
for i in range(first, last + 1):
    svg = open(os.path.join(src, f"Level_{i:02d}.svg"), encoding="utf-8").read()
    w, h = (int(v) for v in re.search(r'width="(\d+)" height="(\d+)"', svg).groups())
    inner = svg.split(">", 1)[1].rsplit("</svg>", 1)[0]
    parts.append(f'<svg id="Level {i}" x="{x}" y="{y}" width="{w}" height="{h}" viewBox="0 0 {w} {h}">{inner}</svg>')
    width, row_h, x, col = max(width, x + w), max(row_h, h), x + w + GAP, col + 1
    if col == COLS:
        x, y, row_h, col = 0, y + row_h + GAP, 0, 0
height = y + row_h
open(out, "w", encoding="utf-8").write(
    f'<svg xmlns="http://www.w3.org/2000/svg" width="{width}" height="{height}" viewBox="0 0 {width} {height}">\n' + "\n".join(parts) + "\n</svg>")
print(out, width, height)
