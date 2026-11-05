"""Level_NN.svg (1..80) -> 1 file PDF, moi trang 1 level (A4 ngang, vector). Dung Chrome headless de in.
python svg_to_pdf.py <svg_dir> <out.pdf> "<tieu de>" [chrome.exe]"""
import os, re, subprocess, sys, tempfile

src, out, title = sys.argv[1], os.path.abspath(sys.argv[2]), sys.argv[3]
chrome = sys.argv[4] if len(sys.argv) > 4 else r"C:\Program Files\Google\Chrome\Application\chrome.exe"

pages = []
for f in sorted(f for f in os.listdir(src) if re.fullmatch(r"Level_\d+\.svg", f)):
    svg = open(os.path.join(src, f), encoding="utf-8").read()
    svg = re.sub(r'<svg ([^>]*?)width="\d+" height="\d+"', r'<svg \1', svg, count=1)
    pages.append(f'<section>{svg}</section>')

html = f"""<!doctype html><html><head><meta charset="utf-8"><title>{title}</title>
<link href="https://fonts.googleapis.com/css2?family=Chakra+Petch:wght@700&family=IBM+Plex+Mono:wght@400;600&display=block" rel="stylesheet">
<style>@page {{ size: A4 landscape; margin: 8mm; }} html,body {{ margin:0; }}
section {{ width:281mm; height:194mm; page-break-after:always; display:flex; }}
section:last-child {{ page-break-after:auto; }} svg {{ width:100%; height:100%; }}</style></head>
<body>{''.join(pages)}</body></html>"""

tmp = os.path.join(tempfile.gettempdir(), "level_map_print.html")
open(tmp, "w", encoding="utf-8").write(html)
os.makedirs(os.path.dirname(out), exist_ok=True)
subprocess.run([chrome, "--headless=new", "--disable-gpu", "--no-pdf-header-footer", "--virtual-time-budget=10000",
                f"--print-to-pdf={out}", "file:///" + tmp.replace("\\", "/")], check=True)
print(out, len(pages), "pages")
