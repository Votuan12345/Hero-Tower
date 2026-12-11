# Brief: Shadow Prince — ghost wisp texture for tier 2/3 gear

> **Ghi chú cho bạn (user):**
> - Đưa file này cùng các ảnh `ref_*.png` trong thư mục này cho ChatGPT/Codex.
> - Chỉ cần **vẽ PNG**, không sửa project (prefab, code, material).
> - Vẽ xong lưu vào `Assets/_Game/Texture/VFX/Hero/ShadowPrince/Tiers/shadow_ghost_wisp_2x2.png`, rồi báo mình.
> - Trong lúc chờ, mình làm phần đổi màu VFX trước; có texture thì mình nối vào.

## 1. What this is for

Mobile casual game (Unity 2D, portrait, chibi stylized art). Hero **Shadow Prince** is a Halloween-themed dark prince.

New tier 2/3 gear:
- **Scythe** with a white skull head, emerald-green gems and gold trim (`ref_scythe_tier2_3.png`). Its slash VFX will be recolored to green soul fire.
- **Ghost orb**: a purple crystal ball with small cartoon ghosts inside (`ref_orb_weapon.png`). Its projectile and explosion will be recolored to violet/cold blue.

We need **one small accent texture**: little cartoon ghosts that fly out of the scythe slash, the orb projectile trail and the orb explosion. The existing painted slash style is `ref_existing_slash_style.png`.

The texture is tinted in game by the particle color (green for the scythe, violet-blue for the orb), so paint it **almost colorless**:
- bright white / pale-grey body;
- slightly darker grey shading and tail;
- eyes and mouth as dark holes (`#2A2E3A`), so they stay readable after tinting;
- thin dark outline `#2A2E3A` at ~60% opacity.

## 2. Texture to paint

### `shadow_ghost_wisp_2x2.png`, 512×512, PNG, transparent background, straight alpha
- 2×2 grid = 4 variants, each centered in its 256×256 cell, ~70% of the cell, nothing touches the cell edges.
- Same cute style as the ghosts inside `ref_orb_weapon.png`: round head, two simple eyes, small mouth (one grinning, one "boo" open mouth, one surprised, one cheeky tongue).
- Each ghost has a **wavy wispy tail** that thins to a point, the tail trailing **to the left** (the game rotates the sprite along its flight direction, head = right).
- Variants differ slightly in tail curve (straight, S-curve, curled up, curled down).

## 3. Style

- Hand-painted cartoon, bold simple shapes, soft cel shading, like the hero art. No photo-realism.
- Must read on bright beige maps (`#E8E0C8`) and dark navy (`#2A2E3A`). Check both before delivering.
- No text, no background, no big glow haze (the game adds its own glow).

## 4. In game

- Each ghost is ~30–60 px on a phone screen, visible for ~0.5 s while it flies and fades.
- Prefer a bold silhouette and big eyes over fine detail.
