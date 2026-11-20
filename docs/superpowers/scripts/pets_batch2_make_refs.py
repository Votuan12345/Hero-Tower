import math, os, sys
from PIL import Image, ImageDraw, ImageFont, ImageChops

ROOT = r"G:\Project Unity\Hero Tower"
OUT = os.path.join(ROOT, r"docs\superpowers\vfx-briefs\pets_batch2")
os.makedirs(OUT, exist_ok=True)
A = lambda *p: os.path.join(ROOT, "Assets", *p)
F = lambda s: ImageFont.truetype(r"C:\Windows\Fonts\arialbd.ttf", s)
BEIGE, NAVY, BG = (232, 224, 200), (42, 46, 58), (24, 26, 34)
WHITE, MUTED = (240, 236, 250), (170, 170, 190)


def hexc(h):
    h = h.lstrip("#"); return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


def tint(img, color, alpha=1.0):
    img = img.convert("RGBA")
    r, g, b, a = img.split()
    lum = img.convert("L")
    col = [lum.point(lambda v, c=c: v * c // 255) for c in color]
    a = a.point(lambda v: int(v * alpha))
    return Image.merge("RGBA", (*col, a))


def paste_blend(bg, img, xy):
    bg.alpha_composite(img, xy)


def paste_add(bg, img, xy):
    # Additive: dst += src.rgb * src.a
    x, y = xy
    region = bg.crop((x, y, x + img.width, y + img.height)).convert("RGB")
    r, g, b, a = img.split()
    pre = Image.merge("RGB", [ImageChops.multiply(c, a) for c in (r, g, b)])
    out = ImageChops.add(region, pre)
    bg.paste(out, (x, y))


def fit(img, size):
    img = img.copy(); img.thumbnail((size, size), Image.LANCZOS); return img


def first_cell(img, n):
    w, h = img.size
    return img.crop((0, 0, w // n, h // n))


def title(d, xy, text, size=26, fill=WHITE):
    d.text(xy, text, font=F(size), fill=fill)


# ---------- 1. pet art ----------
arts = [("Frost Fox", "fox.png"), ("Knight Slime", "slime.png"), ("Mushroom Buddy", "mushroom.png")]
imgs = [Image.open(A("_Game", "Model_Spine", "Pet", f)).convert("RGBA") for _, f in arts]
W = 1200
rows = []
for (name, _), im in zip(arts, imgs):
    s = W / im.width if im.width > W else 1.0
    rows.append((name, im.resize((int(im.width * s), int(im.height * s)), Image.LANCZOS)))
H = sum(r.height + 60 for _, r in rows) + 20
c = Image.new("RGBA", (W + 40, H), NAVY + (255,)); d = ImageDraw.Draw(c); y = 20
for name, r in rows:
    title(d, (20, y), name + "  (sprite atlas: colors + line style)", 24); y += 40
    c.alpha_composite(r, (20, y)); y += r.height + 20
c.convert("RGB").save(os.path.join(OUT, "ref_pet_art.png"))

# ---------- 2. in-game crops ----------
T = os.path.join(ROOT, r"docs\superpowers\testing")
crops = [("ref_ingame_frostfox.png", "frostfox_vfx_preview.png", (960, 270, 1920, 810)),
         ("ref_ingame_slime.png", "slime_vfx_preview.png", (960, 270, 1920, 810)),
         ("ref_ingame_mushroom.png", "mushroom_vfx_preview.png", (540, 480, 1620, 960))]
for out, src, box in crops:
    Image.open(os.path.join(T, src)).convert("RGB").crop(box).save(os.path.join(OUT, out))

# ---------- 3. current problem ----------
ETF = A("Epic Toon FX", "Textures")
cur = [  # file, cells, additive, tint, label
    ("sparkle.png", 1, True, "#C8F0FF", "sparkle (all pets)"),
    ("ring.png", 1, True, "#A6D0F1", "ring (ripple)"),
    ("ring_shockwave.png", 1, True, "#A6D0F1", "shockwave"),
    ("star.png", 1, True, "#FFD860", "star (win)"),
    ("circle_soft.png", 1, True, "#A6D0F1", "glow / fox shield / mist"),
    ("snowflake.png", 1, True, "#A6D0F1", "snowflake (fox)"),
    ("drop_trsp.png", 1, False, "#3BBAFE", "drop (slime)"),
    ("bubble_round2.png", 1, False, "#6CDEFE", "bubble (slime)"),
    ("circle_soft.png", 1, True, "#F0C975", "spore (mushroom)"),
    ("leaf_3x3.png", 3, False, "#7BC23A", "leaf (mushroom)"),
]
cw, ch = 150, 150
c = Image.new("RGBA", (40 + cw * len(cur), 120 + ch * 2 + 40), BG + (255,)); d = ImageDraw.Draw(c)
title(d, (20, 14), "CURRENT generic textures = the problem: additive white glows vanish on light maps, no outline, no style", 22)
for i, (f, n, add, col, label) in enumerate(cur):
    src = Image.open(os.path.join(ETF, f)).convert("RGBA")
    if n > 1: src = first_cell(src, n)
    t = fit(tint(src, hexc(col)), 100)
    x = 20 + i * cw
    for j, bgc in enumerate((BEIGE, NAVY)):
        y = 60 + j * (ch + 10)
        d.rectangle((x, y, x + cw - 10, y + ch), fill=bgc)
        pos = (x + (cw - 10 - t.width) // 2, y + 12 + (110 - t.height) // 2)
        (paste_add if add else paste_blend)(c, t, pos)
        d = ImageDraw.Draw(c)
    d.text((x + 4, 60 + 2 * (ch + 10) - 4), label, font=F(13), fill=MUTED)
    d.text((x + 4, 60 + 2 * (ch + 10) + 14), "additive" if add else "alpha", font=F(12), fill=(230, 120, 120) if add else MUTED)
c.convert("RGB").save(os.path.join(OUT, "ref_current_problem.png"))

# ---------- 4. approved style (Reaper) ----------
RP = A("_Game", "Texture", "VFX", "Pet", "Reaper")
rp = [("reaper_ghostfire_2x2.png", 2), ("reaper_smokepuff_2x2.png", 2), ("reaper_soulribbon.png", 1),
      ("reaper_rune.png", 1), ("reaper_soul.png", 1)]
c = Image.new("RGBA", (40 + 230 * len(rp), 400), BG + (255,)); d = ImageDraw.Draw(c)
title(d, (20, 14), "APPROVED STYLE (Mini Reaper set, already in game) - match this look: bright core, clear darker rim, chibi shapes", 20)
for i, (f, n) in enumerate(rp):
    src = Image.open(os.path.join(RP, f)).convert("RGBA")
    if n > 1: src = first_cell(src, n)
    col = None if f == "reaper_soul.png" else hexc("#7800C0")
    t = fit(src if col is None else tint(src, col), 140)
    x = 20 + i * 230
    for j, bgc in enumerate((BEIGE, NAVY)):
        y = 60 + j * 165
        d.rectangle((x, y, x + 220, y + 155), fill=bgc)
        c.alpha_composite(t, (x + (220 - t.width) // 2, y + (155 - t.height) // 2))
    d = ImageDraw.Draw(c)
    d.text((x, 385 - 12), f, font=F(13), fill=MUTED)
c = c.crop((0, 0, c.width, 400)); c.convert("RGB").save(os.path.join(OUT, "ref_approved_style_reaper.png"))

# ---------- 5. layout guide (rough sketches, NOT final art) ----------
RIM, BODY, CORE = (90, 90, 90, 255), (190, 190, 190, 255), (250, 250, 250, 255)


def canvas(n=256): return Image.new("RGBA", (n, n), (0, 0, 0, 0))


def layered(draw_fn, n=256):
    im = canvas(n); d = ImageDraw.Draw(im)
    draw_fn(d, n, RIM, 1.0); draw_fn(d, n, BODY, 0.86); draw_fn(d, n, CORE, 0.5)
    return im


def star_pts(cx, cy, r_out, r_in, k, rot=-90):
    pts = []
    for i in range(k * 2):
        r = r_out if i % 2 == 0 else r_in
        a = math.radians(rot + i * 180 / k)
        pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    return pts


def sheet(cells):
    s = canvas(512)
    for i, im in enumerate(cells):
        s.alpha_composite(im.resize((256, 256), Image.LANCZOS), ((i % 2) * 256, (i // 2) * 256))
    d = ImageDraw.Draw(s)
    d.line((256, 0, 256, 512), fill=(255, 60, 60, 160), width=2); d.line((0, 256, 512, 256), fill=(255, 60, 60, 160), width=2)
    return s


def sparkle(k, ratio):
    return layered(lambda d, n, c, s: d.polygon(star_pts(n / 2, n / 2, n * 0.42 * s, n * 0.42 * s * ratio, k), fill=c))


def snowflake(arms):
    def f(d, n, c, s):
        w = int(22 * s) + 2
        for i in range(arms):
            a = math.radians(i * 360 / arms - 90)
            ex, ey = n / 2 + n * 0.4 * math.cos(a), n / 2 + n * 0.4 * math.sin(a)
            d.line((n / 2, n / 2, ex, ey), fill=c, width=w)
            for t in (0.55, 0.78):
                mx, my = n / 2 + n * 0.4 * t * math.cos(a), n / 2 + n * 0.4 * t * math.sin(a)
                for side in (-1, 1):
                    b = a + side * math.radians(45)
                    d.line((mx, my, mx + n * 0.1 * math.cos(b), my + n * 0.1 * math.sin(b)), fill=c, width=w)
        d.ellipse((n / 2 - n * 0.09 * s, n / 2 - n * 0.09 * s, n / 2 + n * 0.09 * s, n / 2 + n * 0.09 * s), fill=c)
    return layered(f)


def blob(bumps):
    def f(d, n, c, s):
        for (bx, by, br) in bumps:
            r = n * br * (s if s < 1 else 1) + (0 if s == 1 else -6)
            if c == RIM: r = n * br
            d.ellipse((n * bx - r, n * by - r, n * bx + r, n * by + r), fill=c)
    return layered(f)


def drop(squash):
    def f(d, n, c, s):
        r = n * 0.3 * (1 if c == RIM else (0.86 if c == BODY else 0.5))
        cx, cy = n / 2, n * 0.62
        d.ellipse((cx - r, cy - r * squash, cx + r, cy + r * squash), fill=c)
        d.polygon([(cx - r * 0.75, cy - r * 0.5), (cx, cy - n * 0.42 * (1 if c == RIM else 0.9)), (cx + r * 0.75, cy - r * 0.5)], fill=c)
    im = layered(f); ImageDraw.Draw(im).ellipse((100, 130, 125, 150), fill=(255, 255, 255, 255)); return im


def shard(seed):
    import random; rnd = random.Random(seed)
    pts = [(128 + rnd.randint(-20, 20), 20), (128 + rnd.randint(40, 70), 128 + rnd.randint(-30, 30)),
           (128 + rnd.randint(-15, 15), 236), (128 - rnd.randint(40, 70), 128 + rnd.randint(-30, 30))]
    im = canvas(); d = ImageDraw.Draw(im)
    d.polygon(pts, fill=RIM)
    inner = [((x - 128) * 0.82 + 128, (y - 128) * 0.86 + 128) for x, y in pts]
    d.polygon(inner, fill=BODY)
    d.polygon([inner[0], inner[1], (128, 128)], fill=CORE)
    return im


def leaf(angle):
    im = canvas(); d = ImageDraw.Draw(im)
    green, dark, light = (123, 194, 58, 255), (40, 80, 20, 255), (190, 235, 120, 255)
    d.ellipse((60, 40, 196, 216), fill=dark); d.ellipse((68, 48, 188, 208), fill=green)
    d.ellipse((80, 60, 130, 150), fill=light); d.line((128, 30, 128, 230), fill=dark, width=6)
    return im.rotate(angle, resample=Image.BICUBIC)


def ring(thick):
    im = canvas(512); d = ImageDraw.Draw(im)
    d.ellipse((20, 20, 492, 492), fill=RIM); d.ellipse((28, 28, 484, 484), fill=CORE)
    d.ellipse((28 + thick, 28 + thick, 484 - thick, 484 - thick), fill=RIM)
    d.ellipse((36 + thick, 36 + thick, 476 - thick, 476 - thick), fill=(0, 0, 0, 0))
    return im


def shield():
    im = canvas(512); d = ImageDraw.Draw(im)
    d.ellipse((24, 24, 488, 488), fill=(90, 90, 90, 255)); d.ellipse((40, 40, 472, 472), fill=(200, 200, 200, 120))
    for i in range(6):
        a = math.radians(i * 60 - 90); b = math.radians(i * 60 - 30)
        p1 = (256 + 150 * math.cos(a), 256 + 150 * math.sin(a)); p2 = (256 + 150 * math.cos(b), 256 + 150 * math.sin(b))
        d.line((p1, p2), fill=(240, 240, 240, 230), width=6); d.line(((256, 256), p1), fill=(240, 240, 240, 140), width=3)
        d.line((p1, (256 + 216 * math.cos(a), 256 + 216 * math.sin(a))), fill=(240, 240, 240, 140), width=3)
    d.ellipse((110, 90, 200, 150), fill=(255, 255, 255, 230))
    return im


def bubble():
    im = canvas(); d = ImageDraw.Draw(im)
    d.ellipse((24, 24, 232, 232), fill=RIM); d.ellipse((34, 34, 222, 222), fill=(220, 220, 220, 110))
    d.ellipse((70, 60, 120, 95), fill=CORE); d.ellipse((160, 170, 180, 185), fill=CORE)
    return im


def splash(k):
    im = canvas(); d = ImageDraw.Draw(im)
    for c, s in ((RIM, 1.0), (BODY, 0.85)):
        d.ellipse((128 - 90 * s, 170 - 40 * s, 128 + 90 * s, 170 + 40 * s), fill=c)
        for i in range(k):
            a = math.radians(-160 + i * 140 / (k - 1))
            x, y = 128 + 95 * math.cos(a), 150 + 110 * math.sin(a)
            r = 20 * s
            d.ellipse((x - r, y - r, x + r, y + r), fill=c)
    return im


def spore(n_dots):
    im = layered(lambda d, n, c, s: d.ellipse((n * (0.5 - 0.3 * s), n * (0.5 - 0.3 * s), n * (0.5 + 0.3 * s), n * (0.5 + 0.3 * s)), fill=c))
    d = ImageDraw.Draw(im)
    for i in range(n_dots):
        a = math.radians(i * 360 / n_dots + 20)
        x, y = 128 + 55 * math.cos(a), 128 + 55 * math.sin(a)
        d.ellipse((x - 9, y - 9, x + 9, y + 9), fill=(150, 150, 150, 255))
    return im


items = [
    ("COMMON (all pets)", [
        ("pet_sparkle_2x2.png", "512x512, 2x2, grey", sheet([sparkle(4, 0.28), sparkle(4, 0.2), sparkle(4, 0.38), sparkle(8, 0.45)])),
        ("pet_ring.png", "512x512, grey", ring(46)),
        ("pet_star.png", "256x256, grey", sparkle(5, 0.48)),
    ]),
    ("FROST FOX", [
        ("frost_snowflake_2x2.png", "512x512, 2x2, grey", sheet([snowflake(6), snowflake(6), snowflake(6), snowflake(6)])),
        ("frost_shield.png", "512x512, grey", shield()),
        ("frost_shard_2x2.png", "512x512, 2x2, grey", sheet([shard(1), shard(2), shard(3), shard(4)])),
        ("frost_mist_2x2.png", "512x512, 2x2, grey", Image.open(os.path.join(RP, "reaper_smokepuff_2x2.png")).convert("RGBA")),
    ]),
    ("KNIGHT SLIME", [
        ("slime_drop_2x2.png", "512x512, 2x2, grey", sheet([drop(1.0), drop(0.85), drop(1.1), drop(0.95)])),
        ("slime_bubble.png", "256x256, grey", bubble()),
        ("slime_splash_2x2.png", "512x512, 2x2, grey", sheet([splash(5), splash(4), splash(6), splash(5)])),
    ]),
    ("MUSHROOM BUDDY", [
        ("mushroom_leaf_2x2.png", "512x512, 2x2, COLOR", sheet([leaf(20), leaf(-30), leaf(70), leaf(-80)])),
        ("mushroom_spore_2x2.png", "512x512, 2x2, grey", sheet([spore(3), spore(4), spore(0), spore(5)])),
    ]),
]
cell = 200
cols = max(len(v) for _, v in items)
c = Image.new("RGBA", (40 + cols * (cell + 30), 70 + len(items) * (cell + 110)), BG + (255,)); d = ImageDraw.Draw(c)
title(d, (20, 14), "LAYOUT GUIDE - rough sketches only (shape, cell grid, value order: dark rim > light body > white core). NOT final art.", 19)
y = 60
for group, row in items:
    title(d, (20, y), group, 20, (255, 210, 120)); y += 32
    for i, (name, spec, im) in enumerate(row):
        x = 20 + i * (cell + 30)
        d.rectangle((x, y, x + cell, y + cell), fill=NAVY)
        c.alpha_composite(fit(im, cell - 16), (x + 8, y + 8)); d = ImageDraw.Draw(c)
        d.text((x, y + cell + 6), name, font=F(14), fill=WHITE)
        d.text((x, y + cell + 26), spec, font=F(12), fill=MUTED)
    y += cell + 78
c.convert("RGB").save(os.path.join(OUT, "ref_layout_guide.png"))

# ---------- 6. palettes ----------
pals = [("Frost Fox", ["#FBFAFD", "#F0E0F6", "#A6D0F1", "#788FD7", "#DF95D6", "#8B489A"]),
        ("Knight Slime", ["#92EDFE", "#6CDEFE", "#3BBAFE", "#7FBDD9", "#F0C040", "#84697C"]),
        ("Mushroom Buddy", ["#FEF8EC", "#F0C975", "#FB963F", "#BE331E", "#7BC23A", "#2F5A14"])]
c = Image.new("RGB", (40 + 6 * 130, 40 + len(pals) * 120), BG); d = ImageDraw.Draw(c)
for r, (name, cs) in enumerate(pals):
    y = 20 + r * 120; d.text((20, y), name, font=F(20), fill=WHITE)
    for i, h in enumerate(cs):
        x = 20 + i * 130; d.rectangle((x, y + 30, x + 120, y + 80), fill=hexc(h)); d.text((x, y + 84), h, font=F(14), fill=MUTED)
c.save(os.path.join(OUT, "ref_palettes.png"))
print("ok")
