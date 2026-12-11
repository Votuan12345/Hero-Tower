# Đổi màu flipbook Khỉ cho bậc 2/3. Gậy: T2 xanh ngọc, T3 vàng đậm viền đỏ son. attack4 (đồ cưỡi): T2 hồng sen, T3 vàng đỏ.
# Giữ V và alpha; pixel gần trắng (s thấp) giữ nguyên nên lõi vẫn trắng. Chạy lại = ghi đè.
import numpy as np
from PIL import Image
SRC = "Assets/_Game/Model_Spine/Character/Divine Simian/Particle Systems/"
DST = SRC + "Tiers/"

def to_hsv(rgb):
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    mx = rgb.max(-1); mn = rgb.min(-1); d = mx - mn
    h = np.zeros_like(mx); m = d > 1e-6
    rm = m & (mx == r); gm = m & (mx == g) & ~rm; bm = m & ~rm & ~gm
    h[rm] = ((g - b)[rm] / d[rm]) % 6; h[gm] = (b - r)[gm] / d[gm] + 2; h[bm] = (r - g)[bm] / d[bm] + 4
    return h * 60.0, np.where(mx > 1e-6, d / np.maximum(mx, 1e-6), 0), mx

def to_rgb(h, s, v):
    h = (h % 360) / 60.0
    i = np.floor(h).astype(int) % 6; f = h - np.floor(h)
    p = v * (1 - s); q = v * (1 - s * f); t = v * (1 - s * (1 - f))
    out = np.zeros(h.shape + (3,))
    for k, (a, b_, c) in enumerate([(v, t, p), (q, v, p), (p, v, t), (p, q, v), (t, p, v), (v, p, q)]):
        sel = i == k; out[sel, 0] = a[sel]; out[sel, 1] = b_[sel]; out[sel, 2] = c[sel]
    return out

jade = lambda h, s, v: (h + 112, np.minimum(s * 1.05, 1), v)                      # vàng ~40° → ngọc ~152°
deep_gold = lambda h, s, v: (50 - 72 * (1 - v) ** 0.7 + 0 * h, np.minimum(s * 1.2, 1), v)  # sáng = vàng kim, tối dần đỏ son
lotus = lambda h, s, v: (h - 75, np.minimum(s * 0.9, 1), v)                          # → hồng ~325°

jobs = {
    "vfx_attack1": {"T2": jade, "T3": deep_gold},
    "vfx_attack2.1": {"T2": jade, "T3": deep_gold},
    "vfx_attack2.3": {"T2": jade, "T3": deep_gold},
    "vfx_attack4.0": {"T2": lotus, "T3": deep_gold},
    "vfx_attack4.1": {"T2": lotus, "T3": deep_gold},
}
for name, tiers in jobs.items():
    im = Image.open(SRC + name + "_Flipbook.png")
    has_a = im.mode == "RGBA"
    arr = np.asarray(im.convert("RGBA")).astype(np.float64) / 255.0
    h, s, v = to_hsv(arr[..., :3])
    for tag, fn in tiers.items():
        nh, ns, nv = fn(h, s, v)
        out = np.concatenate([to_rgb(nh, ns, nv), arr[..., 3:4]], -1) if has_a else to_rgb(nh, ns, nv)
        Image.fromarray((np.clip(out, 0, 1) * 255 + 0.5).astype(np.uint8), "RGBA" if has_a else "RGB").save(DST + name + "_" + tag + "_Flipbook.png")
        print("saved", name, tag, im.mode)
