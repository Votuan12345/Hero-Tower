> **ĐÃ THAY bằng `BRIEF_orb_projectile_v3.md` (bảng màu tím sáng + cam vàng).**

# Brief v2: Shadow Prince — magic orb projectile + impact (thay `BRIEF_purple_orb.md`)

> **Ghi chú cho bạn (user):**
> - Brief cũ `BRIEF_purple_orb.md` **bỏ** (chưa vẽ, palette cũ hồng + cam). Dùng bản này.
> - Đưa cho ChatGPT file này kèm 4 ảnh:
>   - `projectile_compare.png` (hàng 1 = đạn hiện tại);
>   - `orb_hit_compare.png` (hàng 1–2 = hit hiện tại);
>   - `ref_hero_icon.png`;
>   - `ref_book.png`.
> - Vẽ xong lưu vào `Assets/_Game/Texture/VFX/Hero/ShadowPrince/`, đúng tên file, rồi báo mình.
> - Mình sẽ thay texture mượn của quái Nấm (`nam_arcane_orb`, `nam_arcane_wisps`, CFXR spikes) trong `Shadow_OrbProjectile` / `Shadow_OrbBurstAir`. Giữ nguyên kỹ thuật các lớp hiện tại.

## 1. What this is for

Mobile casual game (Unity 2D, portrait, chibi hand-painted style). The hero **Shadow Prince** is a dark prince with a glowing jack-o'-lantern face and a floating spell book (`ref_hero_icon.png`, `ref_book.png`).

His ranged attack shoots a **magic orb from the book**:
- the orb flies straight to the enemy in ~0.35 s with a long smoky trail;
- it then **bursts as a sphere at the enemy's chest**, not on the ground.

The current in-game version (row 1 of `projectile_compare.png`, rows 1–2 of `orb_hit_compare.png`) already has the right layout:
- spinning core, crescent wisps orbiting it, soft halo;
- smoke trail;
- spherical burst: flash, spike star, ring, smoke.

It borrows an enemy's textures, so it looks too **pink** and too much like the enemy's orb. We need the hero's own textures in a darker **"shadow magic"** look.

**Palette:**
- deep indigo-violet `#7A3CFF` (main);
- dark ink-purple `#2A0A52` (shadow / outline / smoke);
- lavender-white `#E6D6FF` (highlights);
- small hot pumpkin-orange accent `#FFB040`, only at the very heart of the core (ties to his face).

**Avoid** pink / magenta (`#FF40FF`): that belongs to an enemy.

## 2. Textures to paint (PNG, transparent background, straight alpha, colored)

### `shadow_orb_core.png`, 256×256
- A round magic orb: dark ink-purple swirling vortex (spiral arms, counter-clockwise), lavender-white rim light on the upper-left;
- a tiny glowing orange-gold spark in the center.
- Fills ~75% of the canvas, centered; nothing touches the edges.
- It spins in game, so it must look good from any angle.
- Thin dark outline `#2A0A52` so it reads on beige maps.

### `shadow_orb_wisps.png`, 256×256
- A ring of **4 crescent ghost-flame wisps** curling the same way (pinwheel, counter-clockwise), violet with lavender tips.
- Center (~55% of the diameter) **empty**. It sits behind the core at 1.5× size and spins.

### `shadow_orb_trail_2x2.png`, 512×512 (2×2 = 4 variants, each in a 256×256 cell)
- Soft smoke puffs for the trail: ink-purple body, violet edge, a few lavender wisps.
- Each puff blob-shaped, different silhouettes, centered in its cell, fading to transparent at the edges.
- They are emitted every few pixels along the path and overlap into one continuous trail.

### `shadow_orb_impact_star.png`, 512×512
- Main burst shape seen at the enemy's chest for ~0.2 s:
  - an **8–10 point jagged energy star / splash**, violet with a lavender-white hot center;
  - thin `#2A0A52` outline;
  - a few separated droplets around it.
- Centered, ~85% of the canvas.
- In game it scales up from 0.6× to 1× and dissolves, so bold solid shapes work best.

## 3. Style

- Hand-painted cartoon magic, bold clean shapes, soft cel shading. Matches the chibi characters in the reference images.
- Readable on bright beige maps (`#E8E0C8`) **and** dark navy (`#2A2E3A`): use the dark ink-purple outline / underside.
- No text, no background, no glow haze (the game adds glow layers), no photo-realism.

## 4. Size in game

- Orb ~90–120 px on a phone, trail ~3–4 orb lengths, burst ~220 px.
- Prefer fewer, bigger, bolder shapes over fine detail.
