import math, os
from PIL import Image, ImageDraw, ImageFont

ROOT = r"G:\Project Unity\Hero Tower"
OUT = os.path.join(ROOT, r"docs\superpowers\vfx-briefs\dragon")
os.makedirs(OUT, exist_ok=True)
F = lambda s: ImageFont.truetype(r"C:\Windows\Fonts\arialbd.ttf", s)
NAVY, BG, WHITE, MUTED = (42, 46, 58), (24, 26, 34), (240, 236, 250), (170, 170, 190)
RIM, BODY, CORE = (90, 90, 90, 255), (190, 190, 190, 255), (250, 250, 250, 255)
SPINE = os.path.join(ROOT, r"Assets\_Game\Model_Spine\Pet")

# ---------- pet art ----------
a = Image.open(os.path.join(SPINE, "dragon_1.png")).convert("RGBA")
w = Image.open(os.path.join(SPINE, "dragon_win.png")).convert("RGBA")
a = a.resize((int(a.width * 0.8), int(a.height * 0.8)), Image.LANCZOS)
w = w.resize((int(w.width * 0.7), int(w.height * 0.7)), Image.LANCZOS)
c = Image.new("RGBA", (max(a.width + 40 + 0, w.width + 40), a.height + w.height + 140), NAVY + (255,))
d = ImageDraw.Draw(c)
d.text((20, 14), "Dominance Dragon - main skeleton (idle / roar / yawn heads)", font=F(20), fill=WHITE)
c.alpha_composite(a, (20, 50))
d.text((20, a.height + 64), "Victory skeleton: rock-star dragon with sunglasses + lightning guitar", font=F(20), fill=WHITE)
c.alpha_composite(w, (20, a.height + 100))
c.convert("RGB").save(os.path.join(OUT, "ref_dragon_art.png"))

# ---------- palette ----------
pal = ["#FEE96C", "#FBBF42", "#F18C31", "#F03226", "#DC1915", "#991811", "#54100D"]
c = Image.new("RGB", (40 + len(pal) * 120, 150), BG); d = ImageDraw.Draw(c)
d.text((20, 14), "Dominance Dragon palette (fire red / orange / gold)", font=F(20), fill=WHITE)
for i, h in enumerate(pal):
    col = tuple(int(h[k:k + 2], 16) for k in (1, 3, 5))
    d.rectangle((20 + i * 120, 50, 130 + i * 120, 105), fill=col); d.text((20 + i * 120, 112), h, font=F(14), fill=MUTED)
c.save(os.path.join(OUT, "ref_palette.png"))


# ---------- layout sketches ----------
def canvas(n=256): return Image.new("RGBA", (n, n), (0, 0, 0, 0))


def sheet(cells, w=512, h=512):
    s = Image.new("RGBA", (w, h), (0, 0, 0, 0)); cw, ch = w // 2, h // 2
    for i, im in enumerate(cells):
        s.alpha_composite(im.resize((cw, ch), Image.LANCZOS), ((i % 2) * cw, (i // 2) * ch))
    d = ImageDraw.Draw(s)
    d.line((cw, 0, cw, h), fill=(255, 60, 60, 160), width=2); d.line((0, ch, w, ch), fill=(255, 60, 60, 160), width=2)
    return s


def poly3(pts_fn):
    im = canvas(); d = ImageDraw.Draw(im)
    for col, k in ((RIM, 1.0), (BODY, 0.84), (CORE, 0.5)):
        d.polygon(pts_fn(k), fill=col)
    return im


def flame(tongues, lean):
    def pts(k):
        cx, base = 128, 200
        p = []
        for i in range(41):
            t = i / 40 * math.pi
            p.append((cx + 80 * k * math.cos(t), base + 40 * k * math.sin(t)))
        tips = []
        for j in range(tongues):
            x = cx + (j - (tongues - 1) / 2) * 50 * k + lean * 20
            h = (170 if j == tongues // 2 else 110) * k
            tips.append((x, base - h))
        top = [(cx - 80 * k, base)]
        for j, (x, y) in enumerate(tips):
            top += [(x - 22 * k, (base + y) / 2 + 20), (x, y), (x + 22 * k, (base + y) / 2 + 20)]
        top.append((cx + 80 * k, base))
        return p[::-1] + top[1:]
    return poly3(pts)


def ember(seed):
    import random; r = random.Random(seed)
    def pts(k):
        n = r.randint(5, 6); out = []
        rr = random.Random(seed)
        for i in range(n):
            ang = i * 2 * math.pi / n + rr.uniform(-0.3, 0.3)
            rad = rr.uniform(55, 95) * k
            out.append((128 + rad * math.cos(ang), 128 + rad * math.sin(ang)))
        return out
    return poly3(pts)


def roarwave():
    im = Image.new("RGBA", (512, 256), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    for col, wdt in ((RIM, 46), (BODY, 34), (CORE, 14)):
        d.arc((-300, 18, 470, 238), -40, 40, fill=col, width=wdt)
    for x0 in (330, 380):
        d.line((x0, 40, x0 + 40, 30), fill=BODY, width=6); d.line((x0, 216, x0 + 40, 226), fill=BODY, width=6)
    return im


def arrow(double):
    def pts(k):
        cx = 128
        return [(cx - 30 * k, 40), (cx + 30 * k, 40), (cx + 30 * k, 130), (cx + 75 * k, 130), (cx, 220 * (0.9 + 0.1 * k)), (cx - 75 * k, 130), (cx - 30 * k, 130)]
    im = poly3(pts)
    if double:
        d = ImageDraw.Draw(im); d.line((60, 236, 128, 252), fill=RIM, width=10); d.line((128, 252, 196, 236), fill=RIM, width=10)
    return im


def emblem():
    im = canvas(); d = ImageDraw.Draw(im)
    d.ellipse((20, 20, 236, 236), fill=(120, 40, 10, 255)); d.ellipse((32, 32, 224, 224), fill=(250, 190, 66, 255))
    d.ellipse((50, 50, 206, 206), fill=(220, 40, 30, 255))
    for i in range(3):
        x = 95 + i * 32
        d.line((x, 80, x - 20, 180), fill=(254, 233, 108, 255), width=14)
    d.polygon([(40, 60), (70, 20), (80, 70)], fill=(250, 190, 66, 255)); d.polygon([(216, 60), (186, 20), (176, 70)], fill=(250, 190, 66, 255))
    return im


def note(double):
    im = canvas(); d = ImageDraw.Draw(im)
    for col, k in ((RIM, 1.0), (BODY, 0.8)):
        d.ellipse((60 - 8 * (1 - k), 160, 130, 215), fill=col)
        d.rectangle((118, 50, 130, 190), fill=col)
        if double:
            d.ellipse((150, 140, 220, 195), fill=col); d.rectangle((208, 30, 220, 170), fill=col); d.polygon([(118, 50), (220, 30), (220, 60), (118, 80)], fill=col)
        else:
            d.polygon([(130, 50), (190, 90), (180, 110), (130, 80)], fill=col)
    return im


def bolt():
    return poly3(lambda k: [(150, 20), (70, 140 * (0.95 + 0.05 * k)), (125, 140), (95, 236), (190, 105), (135, 105), (175, 20)][:: 1 if k > 0 else -1])


def star4():
    def pts(k):
        out = []
        for i in range(8):
            r = (100 if i % 2 == 0 else 32) * k
            a = math.radians(-90 + i * 45)
            out.append((128 + r * math.cos(a), 128 + r * math.sin(a)))
        return out
    return poly3(pts)


items = [
    ("dragon_roarwave.png", "512x256, grey", roarwave()),
    ("dragon_flame_2x2.png", "512x512, 2x2, grey", sheet([flame(3, 0), flame(3, 1), flame(2, -1), flame(3, -0.5)])),
    ("dragon_debuff_arrow.png", "256x256, grey", arrow(False)),
    ("dragon_buff_emblem.png", "256x256, COLOR", emblem()),
    ("dragon_ember_2x2.png", "512x512, 2x2, grey", sheet([ember(1), ember(2), ember(3), ember(4)])),
    ("dragon_rock_2x2.png", "512x512, 2x2, grey", sheet([note(False), note(True), bolt(), star4()])),
]
cell = 220
c = Image.new("RGBA", (40 + 3 * (cell + 40), 70 + 2 * (cell + 80)), BG + (255,)); d = ImageDraw.Draw(c)
d.text((20, 14), "LAYOUT GUIDE - rough sketches only (shape, grid, value order dark rim > light body > white core). NOT final art.", font=F(17), fill=WHITE)
for i, (name, spec, im) in enumerate(items):
    x = 20 + (i % 3) * (cell + 40); y = 60 + (i // 3) * (cell + 80)
    d.rectangle((x, y, x + cell, y + cell), fill=NAVY)
    t = im.copy(); t.thumbnail((cell - 16, cell - 16), Image.LANCZOS)
    c.alpha_composite(t, (x + (cell - t.width) // 2, y + (cell - t.height) // 2)); d = ImageDraw.Draw(c)
    d.text((x, y + cell + 6), name, font=F(14), fill=WHITE); d.text((x, y + cell + 26), spec, font=F(12), fill=MUTED)
c.convert("RGB").save(os.path.join(OUT, "ref_layout_guide.png"))

# ---------- storyboard ----------
c = Image.new("RGB", (1200, 330), BG); d = ImageDraw.Draw(c)
d.text((20, 14), "SKILL STORYBOARD (stage start) - what each texture is for", font=F(20), fill=WHITE)
steps = ["1. Wind-up\ndragon crouches,\nembers + heat\ngather at mouth", "2. ROAR\nfire burst at mouth,\n3 roar waves fly\nacross the screen", "3. Waves hit\nbarrels explode,\nred DOWN arrows +\n'-5' over enemies", "4. Hero buff\nfire emblem flashes\nabove hero, flame\nring + embers rise", "5. Victory\nrock-star dragon,\nnotes + lightning\nfly from guitar"]
for i, s in enumerate(steps):
    x = 20 + i * 236
    d.rounded_rectangle((x, 60, x + 220, 300), 14, fill=NAVY)
    d.multiline_text((x + 14, 80), s, font=F(17), fill=WHITE, spacing=8)
c.save(os.path.join(OUT, "ref_storyboard.png"))
print("ok")
