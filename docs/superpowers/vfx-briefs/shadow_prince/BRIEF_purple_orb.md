> **ĐÃ THAY bằng `BRIEF_orb_projectile_v2.md` (2026-12-09).**

# Brief: Shadow Prince — purple magic orb + purple burst

> **Ghi chú cho bạn (user):**
> - Đưa file này cùng các ảnh `ref_*.png` trong thư mục này cho ChatGPT.
> - Vẽ xong thì lưu vào `Assets/_Game/Texture/VFX/Hero/ShadowPrince/` với đúng tên file bên dưới, rồi báo mình.
> - Mình sẽ dựng particle và thay prefab tạm `Shadow_Orb` / `Shadow_OrbBoom` (hiện đang mượn Epic Toon FX).

## 1. What this is for

Mobile casual game (Unity 2D, portrait, chibi stylized art). The hero **Shadow Prince** is a dark prince with a glowing pumpkin-like face, a scythe and a floating spell book (`ref_hero_icon.png`, `ref_book.png`).

Ranged attack 2: he raises a hand, the book glows purple, he dashes forward a little and **throws a purple magic orb**. The orb flies ~0.35 s to the enemy and **bursts**.

The palette must match his tornado VFX (`ref_tornado_palette.png`):
- glowing magenta-violet `#C040FF` / `#9B30E8`;
- hot orange-gold core `#FFB040`;
- white-pink highlights `#FFD6FF`.

## 2. Textures to paint (all PNG, transparent background, straight alpha)

### `shadow_orb_core.png`, 256×256
- A glowing orb.
- Bright orange-gold heart, wrapped in swirling violet energy, thin white-pink rim highlight.
- Round, centered, fills ~70% of the canvas. Nothing touches the edges.
- It spins in game, so make it look good from any angle.

### `shadow_orb_wisps.png`, 256×256
- Ring of 4–6 purple flame / ghost wisps curling the same way (pinwheel, counter-clockwise).
- Center (~55% diameter) **empty**; it sits behind the core at 1.5× size.

### `shadow_orb_burst_4x4.png`, 1024×1024 flipbook (4×4 = 16 frames, read left→right, top→bottom)
- A purple magic explosion on the enemy, 0.5 s:
  - frames 1–3: bright flash;
  - frames 4–10: violet shock ring + flame petals + small orange sparks expanding;
  - frames 11–16: fading purple smoke wisps.
- Centered in each 256×256 cell. Nothing crosses cell edges.

## 3. Style

- Hand-painted cartoon magic, bold clean shapes, soft cel shading, like the tornado frames.
- Thin dark-violet outline `#3A0A70` on solid shapes, so it reads on bright beige maps (`#E8E0C8`) and dark navy (`#2A2E3A`).
- No text, no background, no photo-realism. The game adds its own glow, so no big glow haze.

## 4. In game

- The orb is ~70–110 px on a phone and the burst ~200 px.
- Prefer fewer, bigger, bolder shapes.
