# Brief: Shadow Prince — scythe jump wind trail + blade-tip glow

> **Ghi chú cho bạn (user):**
> - Đưa file này cùng các ảnh `ref_*.png` trong thư mục này cho ChatGPT.
> - Lưu kết quả vào `Assets/_Game/Texture/VFX/Hero/ShadowPrince/` với đúng tên file, rồi báo mình.
> - Mình sẽ dựng particle cho đòn lưỡi hái 1 (nhảy tới đập).

## 1. What this is for

Mobile casual game (Unity 2D, portrait, chibi stylized art). The hero **Shadow Prince** holds a scythe (`ref_scythe.png`, `ref_hero_icon.png`).

Melee attack 1: he **leaps toward the enemy** and slams the scythe down. The GDD asks for:
- a **wind streak left behind during the leap**;
- a **light glinting on the blade tip** as it swings.

Palette from his tornado VFX (`ref_tornado_palette.png`):
- violet `#9B30E8`;
- magenta `#C040FF`;
- orange-gold `#FFB040`;
- white-pink highlight `#FFD6FF`.

## 2. Textures to paint (PNG, transparent background, straight alpha)

### `shadow_leap_streak.png`, 512×128
- Horizontal wind/speed streak, **thick and bright on the right end**, tapering to wispy curls on the left.
- Violet body, white-pink core line, a few small orange sparks.
- Used as a stretched trail behind the jumping hero.

### `shadow_leap_wisp_2x2.png`, 512×512 (2×2 = 4 variants, 256×256 each)
- Small curled purple wind puffs / ghostly wisps left along the leap path.
- Centered per cell, nothing crossing the cell edges.

### `shadow_blade_glint.png`, 256×256
- A sharp 4-point star glint with a short violet crescent swoosh around it.
- Hot white-gold center, magenta/violet edges.
- Placed on the scythe tip at the moment of the swing.

## 3. Style

- Hand-painted cartoon magic, bold clean shapes, soft cel shading, matching the tornado frames.
- Thin dark-violet outline `#3A0A70` where shapes are solid. Must read on beige `#E8E0C8` and navy `#2A2E3A`.
- No text, no background, no photo-realism, no big glow halo (the game adds glow).

## 4. In game

- The hero is ~250 px tall on a phone.
- The streak is ~1.5× hero height long. The glint is ~60–90 px.
