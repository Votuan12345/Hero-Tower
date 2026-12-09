# Tách alpha 2 flipbook art của Shadow Prince (vẽ trên nền đen, RGB, lưới 4×3) → PNG alpha, lưới 4×4 (12 khung dùng, 4 ô trống).
# alpha = (độ sáng lớn nhất của kênh)^0.65, màu = rgb / alpha (bỏ premultiply) → dùng alpha blend, đọc được trên map sáng.
# Ô nguồn không vuông → ô đích 256×256 bị bóp; particle bù bằng startSize3D (tỉ lệ in ra bên dưới).
# Chạy: python -I docs/superpowers/scripts/shadow_orb_textures.py (từ thư mục project).
import numpy as np
from PIL import Image

SRC = "Assets/_Game/Model_Spine/Character/Shadow Prince/"
DST = "Assets/_Game/Texture/VFX/Hero/ShadowPrince/"
CELL = 256
FEATHER = 10


def convert(src_name, dst_name):
    img = np.asarray(Image.open(SRC + src_name).convert("RGB")).astype(np.float32) / 255.0
    h, w, _ = img.shape
    cw, ch = w / 4.0, h / 3.0
    out = Image.new("RGBA", (CELL * 4, CELL * 4), (0, 0, 0, 0))
    for i in range(12):
        cx, cy = i % 4, i // 4
        x0, y0 = int(round(cx * cw)), int(round(cy * ch))
        x1, y1 = int(round((cx + 1) * cw)), int(round((cy + 1) * ch))
        cell = img[y0:y1, x0:x1]
        a = np.power(np.clip((cell.max(axis=2) - 0.06) / 0.94, 0.0, 1.0), 0.65)  # nền art không đen tuyệt đối → cắt 0.06 cho khỏi mờ thành ô
        # mờ dần sát mép ô để không lộ đường cắt khi glow ô bên cạnh tràn sang
        yy, xx = np.mgrid[0:cell.shape[0], 0:cell.shape[1]]
        edge = np.minimum.reduce([xx, yy, cell.shape[1] - 1 - xx, cell.shape[0] - 1 - yy]).astype(np.float32)
        a *= np.clip(edge / FEATHER, 0.0, 1.0)
        rgb = np.where(a[..., None] > 1e-4, cell / np.maximum(cell.max(axis=2, keepdims=True), 1e-4), 0.0)
        rgba = np.dstack([np.clip(rgb, 0, 1), np.clip(a, 0, 1)])
        tile = Image.fromarray((rgba * 255).astype(np.uint8), "RGBA").resize((CELL, CELL), Image.LANCZOS)
        out.paste(tile, (cx * CELL, cy * CELL))
    out.save(DST + dst_name)
    print(dst_name, "source cell", round(cw, 1), "x", round(ch, 1), "aspect w/h", round(cw / ch, 3))


convert("vfx_book_tu_luc1.png", "shadow_book_charge_4x4.png")
convert("vfx_book_tu_luc_no1.png", "shadow_orb_burst_4x4.png")
