# Brief: "Love hearts" VFX texture for the Knight Slime trial cutscene

> **Ghi chú cho bạn (user):** đưa file này cho ChatGPT, kèm `docs/superpowers/vfx-briefs/pets_batch2/ref_approved_style_batch2.png` (style đã duyệt) và ảnh Slime nếu có. Vẽ xong bỏ PNG vào `Assets/_Game/Texture/VFX/Pet/Slime/` đúng tên file, báo Claude dựng particle.

---

## 1. Context

Same game and pipeline as the pet texture sets you already made for us (see `ref_approved_style_batch2.png`, which includes the Knight Slime set). Same family: chibi cartoon shapes, bright core, clearly darker rim, readable at 40–48 px, used in Unity particle systems (tinted, rotated, scaled, faded).

Moment: the hero has just beaten a boss. A door opens, the **Knight Slime** pet walks out, runs to the hero and stops next to them, and **a few hearts float up** from the slime: "I like you, let's go together!" The feeling should be **cute, warm and friendly**.

## 2. Style rules (same as before)

1. Transparent PNG, exact power-of-two sizes listed, ~8% padding, nothing touching borders.
2. **Greyscale unless marked COLOR** (R=G=B). White core → light-grey body → **darker grey rim (8–12% of shape width)** → crisp edge, short soft falloff.
3. Sheets `_2x2`: 4 variants, one per 256×256 cell, centered.
4. Preview each file tinted pink `#FF6FA8` and red `#FF3B5C` on beige `#E8E0C8` **and** navy `#2A2E3A`; readable on both. Please send a preview strip.

## 3. Deliverables

### 3.1 `slime_heart_2x2.png` — floating hearts — **priority 1**
- 512×512, 2×2, greyscale. Chibi **plump hearts**, rounded and slightly squishy (like jelly, matching the slime). 4 variants: classic heart, heart tilted left, heart tilted right, heart with a tiny shine sparkle cut-out. Glossy highlight top-left on each.

### 3.2 `slime_heart_big.png` — one big heart pop — **priority 2, COLOR**
- 256×256, **COLOR**. One big jelly heart that pops above the slime once: pink-to-red gradient body `#FF6FA8` → `#FF3B5C`, darker rim `#B3123A`, white glossy highlight top-left, 2–3 tiny white sparkles around. Must read clearly at 64 px on both backgrounds.

## 4. Priority order

1. `slime_heart_2x2`
2. `slime_heart_big`
