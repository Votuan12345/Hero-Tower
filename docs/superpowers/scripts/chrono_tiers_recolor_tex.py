# Xoay màu flipbook kiếm Chrono cho bậc 2 (tím hồng) và 3 (băng nhạt). Giữ V = max(rgb) nên alpha luma không đổi.
import sys, numpy as np
from PIL import Image
SRC = "Assets/_Game/Model_Spine/Character/Chrono Knight/"
DST = SRC + "Particle System/Sword/Tiers/"

def to_hsv(rgb):
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    mx = rgb.max(-1); mn = rgb.min(-1); d = mx - mn
    h = np.zeros_like(mx)
    m = d > 1e-6
    rm = m & (mx == r); gm = m & (mx == g) & ~rm; bm = m & ~rm & ~gm
    h[rm] = ((g - b)[rm] / d[rm]) % 6
    h[gm] = (b - r)[gm] / d[gm] + 2
    h[bm] = (r - g)[bm] / d[bm] + 4
    h = h * 60.0
    s = np.where(mx > 1e-6, d / np.maximum(mx, 1e-6), 0)
    return h, s, mx

def to_rgb(h, s, v):
    h = (h % 360) / 60.0
    i = np.floor(h).astype(int) % 6; f = h - np.floor(h)
    p = v * (1 - s); q = v * (1 - s * f); t = v * (1 - s * (1 - f))
    out = np.zeros(h.shape + (3,))
    for k, (a, b_, c) in enumerate([(v, t, p), (q, v, p), (p, v, t), (p, q, v), (t, p, v), (v, p, q)]):
        sel = i == k
        out[sel, 0] = a[sel]; out[sel, 1] = b_[sel]; out[sel, 2] = c[sel]
    return out

def tier2(h, s, v): return h + 70, np.minimum(s * 1.05, 1), v
def tier3(h, s, v): return 198 + (((h - 210 + 180) % 360) - 180) * 0.3, s * 0.72, v

for name in ["eff_sword_attacks_1", "eff_sword_attacks_3"]:
    im = Image.open(SRC + name + ".png")
    has_a = im.mode == "RGBA"
    arr = np.asarray(im.convert("RGBA")).astype(np.float64) / 255.0
    h, s, v = to_hsv(arr[..., :3])
    for tag, fn in (("T2", tier2), ("T3", tier3)):
        nh, ns, nv = fn(h, s, v)
        rgb = to_rgb(nh, ns, nv)
        out = np.concatenate([rgb, arr[..., 3:4]], -1) if has_a else rgb
        Image.fromarray((np.clip(out, 0, 1) * 255 + 0.5).astype(np.uint8), "RGBA" if has_a else "RGB").save(DST + name + "_" + tag + ".png")
        print("saved", name, tag)
