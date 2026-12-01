# Boss Nấm v3 (theo video demo): tạo texture từ sheet demo + texture ChatGPT.
# Chạy: python -I docs/superpowers/scripts/bossnam_v3_textures.py  (từ thư mục project)
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

BRIEF = "docs/superpowers/vfx-briefs/boss_nam_slam/"
OUT = "Assets/_Game/Texture/VFX/Enemy/Nam/"


def unblack(rgb):
    """Nền đen → alpha: alpha = max kênh, màu = rgb / alpha (bỏ halo đen khi alpha blend)."""
    a = rgb.max(axis=2)
    a = np.clip((a - 0.04) / 0.96, 0, 1)
    col = np.where(a[..., None] > 1e-3, np.clip(rgb / np.maximum(rgb.max(axis=2, keepdims=True), 1e-3), 0, 1), 0)
    a = np.clip(a * 1.25, 0, 1) ** 0.9
    return col, a


# 1. Flipbook gai xanh + xoáy: sheet 3 (3 cột × 4 hàng, ô 512×256) → 4×4 ô 512×256 (2048×1024), 12 khung đầu.
src = np.asarray(Image.open(BRIEF + "demo_sheet_3.webp").convert("RGB"), dtype=np.float32) / 255
flip = np.zeros((1024, 2048, 4), dtype=np.float32)
for i in range(12):
    sr, sc = divmod(i, 3)
    cell = src[sr * 256:(sr + 1) * 256, sc * 512:(sc + 1) * 512]
    col, a = unblack(cell)
    dr, dc = divmod(i, 4)
    flip[dr * 256:(dr + 1) * 256, dc * 512:(dc + 1) * 512, :3] = col
    flip[dr * 256:(dr + 1) * 256, dc * 512:(dc + 1) * 512, 3] = a
Image.fromarray((flip * 255).astype(np.uint8), "RGBA").save(OUT + "bossnam_spike_flip_4x4.png")


# 2. Đổi màu bằng gradient map theo độ sáng (giữ alpha): khói hồng → bụi be, đá tím → đá nâu.
def gradient_map(path, out, stops):
    im = np.asarray(Image.open(path).convert("RGBA"), dtype=np.float32) / 255
    lum = im[..., :3] @ np.array([0.299, 0.587, 0.114], dtype=np.float32)
    lo, hi = np.percentile(lum[im[..., 3] > 0.5], [2, 98])
    t = np.clip((lum - lo) / max(hi - lo, 1e-3), 0, 1)
    xs = np.array([s[0] for s in stops], dtype=np.float32)
    res = np.stack([np.interp(t, xs, [s[1][k] / 255 for s in stops]) for k in range(3)], axis=-1)
    o = np.concatenate([res, im[..., 3:]], axis=-1)
    Image.fromarray((o * 255).astype(np.uint8), "RGBA").save(out)


gradient_map(OUT + "bossnam_smoke_2x2.png", OUT + "bossnam_dust_2x2.png",
             [(0.0, (74, 56, 40)), (0.35, (168, 142, 110)), (0.7, (222, 205, 172)), (1.0, (248, 240, 222))])
gradient_map(OUT + "bossnam_rock_2x2.png", OUT + "bossnam_rockbrown_2x2.png",
             [(0.0, (48, 30, 20)), (0.35, (100, 70, 46)), (0.7, (150, 112, 78)), (1.0, (205, 170, 128))])

# 3. Vệt sáng dọc mềm (GREY, 128×512): lõi trắng, mép mờ dần, hai đầu tan. Dùng cho cột sáng lúc bật lên và vệt tốc độ lúc rơi.
W, H = 128, 512
y = np.linspace(-1, 1, H)[:, None]
x = np.linspace(-1, 1, W)[None, :]
width = 0.6 * np.clip(1 - np.abs(y) ** 3, 0, 1) ** 0.5
d = np.abs(x) / np.maximum(width, 1e-3)
ends = np.clip(1 - np.abs(y) ** 2.5, 0, 1)
alpha = np.clip(1 - d, 0, 1) ** 1.4 * ends
val = np.clip(1.05 - 0.5 * d, 0.55, 1.0)
beam = np.dstack([val, val, val, alpha])
Image.fromarray((beam * 255).astype(np.uint8), "RGBA").save(OUT + "bossnam_beam.png")

# 4. Đĩa sáng dưới đất (GREY, 512×256): lòng sáng mờ, viền trắng dày phía trước, mép ngoài xám tối.
W, H = 512, 256
yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
nx = (xx - W / 2) / (W * 0.46)
ny = (yy - H / 2) / (H * 0.42)
r = np.sqrt(nx ** 2 + ny ** 2)
front = np.clip(ny, 0, 1)
rim_w = 0.07 + 0.06 * front
inner = np.clip((1 - r) / 0.02, 0, 1)
alpha = np.where(r < 1 - rim_w, 0.45 + 0.25 * r, 1.0) * inner
val = np.where(r < 1 - rim_w * 2.2, 0.85, np.where(r < 1 - rim_w, 0.95, np.where(r < 1 - rim_w * 0.35, 1.0, 0.5)))
disk = np.dstack([val, val, val, alpha])
img = Image.fromarray((disk * 255).astype(np.uint8), "RGBA").filter(ImageFilter.GaussianBlur(1.2))
img.save(OUT + "bossnam_grounddisk.png")
print("ok")
