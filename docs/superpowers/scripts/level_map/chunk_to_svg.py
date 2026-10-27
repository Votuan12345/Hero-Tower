"""chunkN.json (tu figma_chunks.py) -> moi level 1 file SVG, keo tha vao Figma de thanh vector sua duoc."""
import json, os, sys
from xml.sax.saxutils import escape

src, outdir = sys.argv[1], sys.argv[2]
os.makedirs(outdir, exist_ok=True)

K = dict(bg="#eef0f3", panel="#ffffff", ink="#1c2230", muted="#667085", line="#c9ced8", edge="#9aa3b2", accent="#b5651d", warn="#c0392b", rv="#c99a06")
COL = {"B": "#8f1d2c", "P": "#d36fb0", "N": "#1f6f8b", "R": "#e07b39", "M": "#6d5bd0", "E": "#d64545", "A": "#c0567d", "$": "#c0567d",
       "x": "#c99a06", "+": "#2f9e5b", "-": "#7a4fb3", "K": "#2a8fbf", "T": "#3aa6a6", "D": "#5b6472", "L": "#5b6472", "": "#d5d9e0"}
GLY = {"B": "B", "P": "♥", "N": "⌂", "R": "R", "M": "Bo", "E": "E", "A": "!", "$": "$", "x": "×", "+": "+", "-": "−", "K": "K", "T": "T", "D": "D", "L": "L", "": ""}
MW, PAD, GAP, HEAD = 560, 20, 16, 64
TITLE = "font-family:'Chakra Petch',sans-serif;font-weight:700"
MONO = "font-family:'IBM Plex Mono',monospace"

for idx, phases in json.load(open(src, encoding="utf-8")):
    cards, x = [], PAD
    for title, info, start, H, nodes, edges, warn in phases:
        ch = H + 72 + (18 if warn else 0)
        cards.append((x, ch, title, info, start, H, nodes, edges, warn))
        x += MW + 24 + GAP
    W = x - GAP + PAD
    TH = HEAD + max(c[1] for c in cards) + 24 + PAD
    s = [f'<svg xmlns="http://www.w3.org/2000/svg" width="{W}" height="{TH}" viewBox="0 0 {W} {TH}">',
         f'<rect width="{W}" height="{TH}" rx="16" fill="{K["bg"]}"/>',
         f'<text x="{PAD}" y="44" font-size="26" fill="{K["ink"]}" style="{TITLE}">Level {idx}{" · %d phase" % len(phases) if len(phases) > 1 else ""}</text>']
    for cx, ch, title, info, start, H, nodes, edges, warn in cards:
        cy = HEAD
        s.append(f'<g id="{escape(title)}"><rect x="{cx}" y="{cy}" width="{MW + 24}" height="{ch + 24}" rx="10" fill="{K["panel"]}" stroke="{K["line"]}"/>')
        s.append(f'<text x="{cx + 12}" y="{cy + 30}" font-size="16" fill="{K["ink"]}" style="{TITLE}">{escape(title)}</text>')
        parts = info.split("  |  ")
        for li, line in enumerate(["  |  ".join(parts[:2]), "  |  ".join(parts[2:])]):
            s.append(f'<text x="{cx + 12}" y="{cy + 50 + li * 13}" font-size="9" fill="{K["muted"]}" style="{MONO}">{escape(line)}</text>')
        my = cy + 72
        if warn:
            s.append(f'<text x="{cx + 12}" y="{cy + 82}" font-size="11" fill="{K["warn"]}">{escape(warn)}</text>')
            my += 18
        ox = cx + 12
        pos = {n[0]: (ox + n[1], my + n[2]) for n in nodes}
        s.append('<g id="Edges">' + "".join(
            f'<line x1="{pos[a][0]}" y1="{pos[a][1]}" x2="{pos[b][0]}" y2="{pos[b][1]}" stroke="{K["edge"]}" stroke-width="2" stroke-linecap="round"/>'
            for a, b in edges if a in pos and b in pos) + "</g>")
        for nid, nx, ny, c, lbl, rv, cnt in nodes:
            x0, y0 = pos[nid]
            r = 7 if c == "" else 15 if c == "B" else 12
            g = [f'<g id="Node_{nid}">']
            if nid == start:
                g.append(f'<circle cx="{x0}" cy="{y0}" r="{r + 6}" fill="none" stroke="{K["accent"]}" stroke-width="2.5" stroke-dasharray="4 3"/>')
            g.append(f'<circle cx="{x0}" cy="{y0}" r="{r}" fill="{COL.get(c, COL[""])}" stroke="{K["panel"]}" stroke-width="1.5"/>')
            if GLY.get(c):
                g.append(f'<text x="{x0}" y="{y0 + 4}" font-size="{12 if c == "B" else 10}" fill="#ffffff" text-anchor="middle" style="{TITLE}">{escape(GLY[c])}</text>')
            if lbl:
                g.append(f'<text x="{x0}" y="{y0 - r - 4}" font-size="11" fill="{K["ink"]}" text-anchor="middle" stroke="{K["panel"]}" stroke-width="3" paint-order="stroke" style="{MONO};font-weight:600">{escape(lbl)}</text>')
            g.append(f'<text x="{x0}" y="{y0 + r + 10}" font-size="8" fill="{K["muted"]}" text-anchor="middle" style="{MONO}">{nid}</text>')
            if rv:
                bx, by = x0 - r * 0.8, y0 - r * 0.8
                g.append(f'<circle cx="{bx}" cy="{by}" r="7" fill="{K["rv"]}" stroke="{K["panel"]}"/><text x="{bx}" y="{by + 2}" font-size="6" fill="{K["ink"]}" text-anchor="middle" style="{TITLE}">RV</text>')
            if cnt > 1:
                bx, by = x0 + r * 0.75, y0 + r * 0.75
                g.append(f'<circle cx="{bx}" cy="{by}" r="6" fill="{K["panel"]}" stroke="{K["edge"]}"/><text x="{bx}" y="{by + 2.5}" font-size="7" fill="{K["ink"]}" text-anchor="middle" style="{MONO}">{cnt}</text>')
            g.append("</g>")
            s.append("".join(g))
        s.append("</g>")
    s.append("</svg>")
    open(os.path.join(outdir, f"Level_{idx:02d}.svg"), "w", encoding="utf-8").write("\n".join(s))
print("ok", outdir)
