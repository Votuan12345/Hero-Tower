# Shadow Prince bậc 2/3 — đổi màu texture VFX (giữ V = max(rgb) nên độ sáng/alpha luma không đổi).
# Lưỡi hái: T2 = lửa hồn xanh lục ngọc (tím/hồng/đỏ → ngọc, cam/vàng → lục chanh); T3 = ngọc + vàng kim (cam/đỏ/vàng → vàng).
# Quả cầu (dùng chung T2/T3): tím → tím lam, cam/đỏ/vàng → lam lạnh. Chạy từ gốc project; chạy lại được.
import os
import numpy as np
from PIL import Image

SCY_SRC = "Assets/_Game/Model_Spine/Character/Shadow Prince/Particle Systems/"
SCY_DST = SCY_SRC + "Tiers/"
ORB_SRC = "Assets/_Game/Texture/VFX/Hero/ShadowPrince/"
ORB_DST = ORB_SRC + "Tiers/"


def to_hsv(rgb):
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    mx = rgb.max(-1); mn = rgb.min(-1); d = mx - mn
    h = np.zeros_like(mx)
    m = d > 1e-6
    rm = m & (mx == r); gm = m & (mx == g) & ~rm; bm = m & ~rm & ~gm
    h[rm] = ((g - b)[rm] / d[rm]) % 6
    h[gm] = (b - r)[gm] / d[gm] + 2
    h[bm] = (r - g)[bm] / d[bm] + 4
    return h * 60.0, np.where(mx > 1e-6, d / np.maximum(mx, 1e-6), 0), mx


def to_rgb(h, s, v):
    h = (h % 360) / 60.0
    i = np.floor(h).astype(int) % 6; f = h - np.floor(h)
    p = v * (1 - s); q = v * (1 - s * f); t = v * (1 - s * (1 - f))
    out = np.zeros(h.shape + (3,))
    for k, (a, b_, c) in enumerate([(v, t, p), (q, v, p), (p, v, t), (p, q, v), (t, p, v), (v, p, q)]):
        sel = i == k
        out[sel, 0] = a[sel]; out[sel, 1] = b_[sel]; out[sel, 2] = c[sel]
    return out


def signed(h, c):
    return ((h - c + 180) % 360) - 180


def warm(h):  # đỏ → cam → vàng (−15..80)
    return (h >= 345) | (h < 80)


def scythe_t2(h, s, v):
    nh = np.where(warm(h) & (h < 345) & (h >= 15), 100 + signed(h, 40) * 0.3, 150 + signed(h, 290) * 0.2)
    return nh, np.where(warm(h), s * 0.9, s), v


def scythe_t3(h, s, v):
    nh = np.where(warm(h), 44 + signed(h, 40) * 0.35, 150 + signed(h, 290) * 0.2)
    return nh, s, v


# vòng chém Boss vốn gần toàn cam-vàng → T3 chia đôi: cam/đỏ → ngọc, vàng → vàng kim (không thì trông như bậc 1)
def ring_t3(h, s, v):
    gold = (h >= 38) & (h < 80)
    return np.where(gold, 46 + signed(h, 50) * 0.3, 150 + signed(h, 290) * 0.2), s, v


def orb_ghost(h, s, v):
    nh = np.where(warm(h) | ((h >= 80) & (h < 200)), 195 + signed(h, 40) * 0.2, 268 + signed(h, 285) * 0.5)
    return nh, s, v


def recolor(src, dst, fn):
    im = Image.open(src)
    has_a = im.mode == "RGBA"
    arr = np.asarray(im.convert("RGBA")).astype(np.float64) / 255.0
    nh, ns, nv = fn(*to_hsv(arr[..., :3]))
    rgb = to_rgb(nh, np.clip(ns, 0, 1), nv)
    out = np.concatenate([rgb, arr[..., 3:4]], -1) if has_a else rgb
    os.makedirs(os.path.dirname(dst), exist_ok=True)
    Image.fromarray((np.clip(out, 0, 1) * 255 + 0.5).astype(np.uint8), "RGBA" if has_a else "RGB").save(dst)
    print("saved", dst)


for rel, t3 in [("Scythe/shadow_scythe_slash.png", scythe_t3), ("vfx_attack2_Flipbook.png", scythe_t3), ("vfx_attack3_Flipbook.png", ring_t3)]:
    base = os.path.splitext(os.path.basename(rel))[0]
    recolor(SCY_SRC + rel, SCY_DST + base + "_T2.png", scythe_t2)
    recolor(SCY_SRC + rel, SCY_DST + base + "_T3.png", t3)

for name in ["shadow_orb_core", "shadow_orb_wisps", "shadow_orb_trail_2x2", "shadow_orb_impact_star", "shadow_book_charge_4x4", "shadow_orb_burst_4x4"]:
    recolor(ORB_SRC + name + ".png", ORB_DST + name + "_ghost.png", orb_ghost)
