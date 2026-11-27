# Brief: "arcane wisps" ring texture for the Mushroom Mage's magic orb

> **Ghi chú cho bạn (user):** đưa nguyên file này cùng 4 ảnh `ref_*.png` trong thư mục này cho ChatGPT. Vẽ xong thì **ghi đè** file `Assets/_Game/Texture/VFX/Enemy/Nam/nam_arcane_wisps.png` (giữ đúng tên, material `M_nam_arcane_wisps` tự nhận texture mới). Nếu ChatGPT xuất ảnh không phải 256×256 thì resize lại cho đúng trước khi ghi đè.

---

## 1. What this is for

Mobile casual game (Unity 2D, portrait, chibi stylized art). The enemy is a **Mushroom Mage**: a green goblin in a purple mushroom hood and robe, holding a staff topped with a **glowing purple swirl orb** (see `ref_ingame_namrange_fight.png`, `ref_orb_core.png`).

When it attacks, it shoots that **purple orb** at the hero. The flying projectile is built from layers:
- **Core** = `ref_orb_core.png` (already exists, keep it): a purple swirl sphere with a white rim. Drawn **on top**, in the center.
- **Wisps** = **THE TEXTURE TO PAINT**. A ring of **magical purple flame tongues wrapping around the orb**. It sits **behind** the core, is **1.5× the core size**, and **spins continuously** (~1.2 turns per second, counter-clockwise) while the core spins the other way.

`ref_wisps_current_bad.png` is what we use now. It was cut from the staff art: the flames are lopsided (heavy on top, almost nothing at the bottom) and don't wrap the orb, so it looks broken when it spins. **Do not copy that layout.**

## 2. What to paint

**File:** `nam_arcane_wisps.png`, **256×256**, PNG, **transparent background** (RGBA, straight alpha, not premultiplied). **Colored.**

**Layout (see `ref_layout_guide.png`, drawn at 2× scale):**
- **Center must be empty/transparent** inside the blue circle (≈ 56% of the width). The orb core covers it. Anything painted there is hidden or muddies the orb.
- Paint the flames **in the ring between ~56% and ~95% of the width** (between the blue and red circles). Nothing touches the image edges.
- **Rotationally balanced:** 4–6 flame tongues spaced evenly around the ring, all **curling the same way** (a swirl / vortex flow, like a pinwheel spinning counter-clockwise). Each tongue starts thick near the orb and tapers into a sharp curled tip pointing outward-and-around. It must look good from any angle, since it spins.
- Optional: 3–6 small detached flame flecks or sparks between the tongues, for liveliness.

**Look:**
- Hand-painted cartoon magic fire, **matching the orb and the character art**: bold clean shapes, soft cel shading, glossy highlight streak on each tongue, like the curled flames in `ref_wisps_current_bad.png` but arranged as a full even ring.
- Colors: inner part near the orb bright magenta-violet `#E070FF` → main body purple `#9B30E8` → outer edges deep violet `#5A12A8`. White-pink highlight streaks `#FFD6FF`.
- **Thin dark-violet outline** (`#3A0A70`) on every tongue, so it reads on bright beige maps (test on `#E8E0C8`) and on dark navy (`#2A2E3A`).
- No text, no background, no glow haze filling the center, no photo-realism.

## 3. How it is seen in game

- On a phone the whole projectile is about **60–100 px** wide and flies for ~0.3 s, spinning. The silhouette must read as **"swirling purple flame ring around the orb"** at that size, so prefer **fewer, bigger, bolder** tongues over many thin ones.
- The game adds its own soft purple glow and a flame trail behind it, so the texture itself does **not** need a glow halo.

## 4. Checklist before sending back
- 256×256, transparent background, name `nam_arcane_wisps.png`.
- Center (≈ 56% diameter) empty, flames in the outer ring, evenly spread all around (no heavy side).
- All tongues curl in the same rotational direction.
- Dark outline visible on `#E8E0C8` and on `#2A2E3A`.
