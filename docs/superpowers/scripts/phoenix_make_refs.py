import math, os, shutil
from PIL import Image, ImageDraw, ImageFont

ROOT = r"G:\Project Unity\Hero Tower"
OUT = os.path.join(ROOT, r"docs\superpowers\vfx-briefs\phoenix")
os.makedirs(OUT, exist_ok=True)
F = lambda s: ImageFont.truetype(r"C:\Windows\Fonts\arialbd.ttf", s)
BEIGE, NAVY, BG, WHITE, MUTED = (232, 224, 200), (42, 46, 58), (24, 26, 34), (240, 236, 250), (170, 170, 190)
RIM, BODY, CORE = (90, 90, 90, 255), (190, 190, 190, 255), (250, 250, 250, 255)
SPINE = os.path.join(ROOT, r"Assets\_Game\Model_Spine\Pet")
DRAGON = os.path.join(ROOT, r"Assets\_Game\Texture\VFX\Pet\Dragon")

for f in ("ref_approved_style_reaper.png", "ref_approved_style_batch2.png"):
    shutil.copy(os.path.join(ROOT, r"docs\superpowers\vfx-briefs\dragon", f), os.path.join(OUT, f))


def tint(img, color):
    img = img.convert("RGBA"); r, g, b, a = img.split(); lum = img.convert("L")
    return Image.merge("RGBA", (*[lum.point(lambda v, c=c: v * c // 255) for c in color], a))


# ---------- approved dragon set ----------
items = [("dragon_flame_2x2.png", (241, 140, 49), 2), ("dragon_ember_2x2.png", (251, 191, 66), 2),
         ("dragon_roarwave.png", (241, 140, 49), 1), ("dragon_debuff_arrow.png", (240, 50, 38), 1), ("dragon_buff_emblem.png", None, 1)]
c = Image.new("RGBA", (40 + 230 * len(items), 400), BG + (255,)); d = ImageDraw.Draw(c)
d.text((20, 14), "APPROVED STYLE (Dominance Dragon set you made) - same family please", font=F(20), fill=WHITE)
for i, (f, col, n) in enumerate(items):
    src = Image.open(os.path.join(DRAGON, f)).convert("RGBA")
    if n > 1: src = src.crop((0, 0, src.width // 2, src.height // 2))
    t = src if col is None else tint(src, col); t.thumbnail((140, 140), Image.LANCZOS)
    x = 20 + i * 230
    for j, bgc in enumerate((BEIGE, NAVY)):
        y = 60 + j * 165
        d.rectangle((x, y, x + 220, y + 155), fill=bgc)
        c.alpha_composite(t, (x + (220 - t.width) // 2, y + (155 - t.height) // 2))
    d = ImageDraw.Draw(c); d.text((x, 380), f, font=F(13), fill=MUTED)
c.convert("RGB").save(os.path.join(OUT, "ref_approved_style_dragon.png"))

# ---------- pet art ----------
a = Image.open(os.path.join(SPINE, "phoenix.png")).convert("RGBA")
c = Image.new("RGBA", (a.width + 40, a.height + 70), NAVY + (255,)); d = ImageDraw.Draw(c)
d.text((20, 14), "Red Phoenix sprite atlas (wings, body, idle + happy heads)", font=F(18), fill=WHITE)
c.alpha_composite(a, (20, 50)); c.convert("RGB").save(os.path.join(OUT, "ref_phoenix_art.png"))

# ---------- palette ----------
pal = ["#FFF6B0", "#FFE14A", "#FFB52E", "#FF7A1A", "#E8361C", "#A3150F", "#E8317A", "#2EC5F0"]
c = Image.new("RGB", (40 + len(pal) * 115, 150), BG); d = ImageDraw.Draw(c)
d.text((20, 14), "Red Phoenix palette (sun gold / orange / crimson; pink + cyan gems)", font=F(18), fill=WHITE)
for i, h in enumerate(pal):
    col = tuple(int(h[k:k + 2], 16) for k in (1, 3, 5))
    d.rectangle((20 + i * 115, 50, 125 + i * 115, 105), fill=col); d.text((20 + i * 115, 112), h, font=F(14), fill=MUTED)
c.save(os.path.join(OUT, "ref_palette.png"))


# ---------- layout sketches ----------
def canvas(w=256, h=256): return Image.new("RGBA", (w, h), (0, 0, 0, 0))


def sheet(cells):
    s = canvas(512, 512)
    for i, im in enumerate(cells):
        s.alpha_composite(im.resize((256, 256), Image.LANCZOS), ((i % 2) * 256, (i // 2) * 256))
    d = ImageDraw.Draw(s)
    d.line((256, 0, 256, 512), fill=(255, 60, 60, 160), width=2); d.line((0, 256, 512, 256), fill=(255, 60, 60, 160), width=2)
    return s


def feather(angle, curl):
    im = canvas(); d = ImageDraw.Draw(im)
    for col, k in ((RIM, 1.0), (BODY, 0.82), (CORE, 0.45)):
        pts = []
        for i in range(21):
            t = i / 20; y = 30 + 200 * t; w = 55 * k * math.sin(math.pi * min(1, t * 1.15)) + 4
            pts.append((128 - w + curl * t * t * 40, y))
        pts2 = [(128 + (128 - x) + 2 * curl * (y - 30) ** 2 / 200 / 200 * 40, y) for x, y in pts]
        d.polygon(pts + pts2[::-1], fill=col)
    d.line((128, 40, 128 + curl * 40, 235), fill=RIM, width=5)
    return im.rotate(angle, resample=Image.BICUBIC)


def wings():
    im = canvas(1024, 512); d = ImageDraw.Draw(im)
    for side in (-1, 1):
        for col, k in ((RIM, 1.0), (BODY, 0.9), (CORE, 0.6)):
            pts = [(512 + side * 40, 300)]
            for j in range(7):
                ang = math.radians(200 - j * 22) if side < 0 else math.radians(-20 + j * 22)
                r = (430 - j * 30) * k
                pts.append((512 + side * 40 + r * math.cos(ang) * (1 if side > 0 else -1) * (-1 if side < 0 else 1), 300 - abs(r * math.sin(ang)) * 0.9 - 20))
            pts.append((512 + side * 60, 380))
            d.polygon(pts, fill=col)
    return im


def pillar():
    im = canvas(256, 512); d = ImageDraw.Draw(im)
    for col, w in ((RIM, 90), (BODY, 70), (CORE, 34)):
        d.rounded_rectangle((128 - w, 20, 128 + w, 500), 40, fill=col)
    for i in range(6):
        y = 60 + i * 75; d.polygon([(128 - 95, y + 30), (128 - 115, y), (128 - 85, y + 10)], fill=RIM); d.polygon([(128 + 95, y + 30), (128 + 115, y), (128 + 85, y + 10)], fill=RIM)
    return im


def sunburst():
    im = canvas(512, 512); d = ImageDraw.Draw(im)
    for col, k in ((RIM, 1.0), (BODY, 0.88)):
        for i in range(16):
            a = math.radians(i * 22.5); a2 = math.radians(i * 22.5 + 7)
            r = (230 if i % 2 == 0 else 170) * k
            d.polygon([(256, 256), (256 + r * math.cos(a), 256 + r * math.sin(a)), (256 + r * math.cos(a2), 256 + r * math.sin(a2))], fill=col)
    d.ellipse((186, 186, 326, 326), fill=CORE)
    return im


def crest():
    im = canvas(); d = ImageDraw.Draw(im)
    d.polygon([(128, 225), (40, 130), (60, 70), (128, 105), (196, 70), (216, 130)], fill=(120, 30, 15, 255))
    d.polygon([(128, 212), (52, 128), (68, 82), (128, 115), (188, 82), (204, 128)], fill=(232, 54, 28, 255))
    d.polygon([(30, 120), (5, 60), (60, 90)], fill=(255, 181, 46, 255)); d.polygon([(226, 120), (251, 60), (196, 90)], fill=(255, 181, 46, 255))
    d.polygon([(128, 20), (110, 70), (146, 70)], fill=(255, 225, 74, 255)); d.ellipse((112, 120, 144, 152), fill=(232, 49, 122, 255))
    return im


items = [
    ("phoenix_feather_2x2.png", "512x512, 2x2, grey", sheet([feather(0, 0), feather(20, 1), feather(-25, -1), feather(10, 0.5)])),
    ("phoenix_wings.png", "1024x512, grey", wings()),
    ("phoenix_pillar.png", "256x512, grey", pillar()),
    ("phoenix_sunburst.png", "512x512, grey", sunburst()),
    ("phoenix_crest.png", "256x256, COLOR", crest()),
]
cell = 220
c = Image.new("RGBA", (1000, 70 + 2 * (cell + 80)), BG + (255,)); d = ImageDraw.Draw(c)
d.text((20, 14), "LAYOUT GUIDE - rough sketches only (shape, grid, value order dark rim > light body > white core). NOT final art.", font=F(15), fill=WHITE)
for i, (name, spec, im) in enumerate(items):
    x = 20 + (i % 4) * (cell + 25); y = 60 + (i // 4) * (cell + 80)
    d.rectangle((x, y, x + cell, y + cell), fill=NAVY)
    t = im.copy(); t.thumbnail((cell - 16, cell - 16), Image.LANCZOS)
    c.alpha_composite(t, (x + (cell - t.width) // 2, y + (cell - t.height) // 2)); d = ImageDraw.Draw(c)
    d.text((x, y + cell + 6), name, font=F(14), fill=WHITE); d.text((x, y + cell + 26), spec, font=F(12), fill=MUTED)
c.convert("RGB").save(os.path.join(OUT, "ref_layout_guide.png"))

# ---------- storyboard ----------
c = Image.new("RGB", (1200, 330), BG); d = ImageDraw.Draw(c)
d.text((20, 14), "REBIRTH STORYBOARD (hero dies -> phoenix revives him once per level)", font=F(20), fill=WHITE)
steps = ["1. Hero falls\nphoenix flies above\nhim, golden glow\ngathers", "2. Wings spread\nphoenix glows,\nfire feathers rain\ndown on the hero", "3. Pillar of light\nsun rays + giant\nfire-wing shape\nbehind the hero", "4. Rebirth\nhero floats up and\nstands, ring burst,\ncrest pops '+N'", "5. Always\naura: glowing\nfeathers drift;\ntrail: fire + feathers"]
for i, s in enumerate(steps):
    x = 20 + i * 236
    d.rounded_rectangle((x, 60, x + 220, 300), 14, fill=NAVY)
    d.multiline_text((x + 14, 80), s, font=F(17), fill=WHITE, spacing=8)
c.save(os.path.join(OUT, "ref_storyboard.png"))
print("ok")
