# Brief: Divine Simian — accent textures for tier 2/3 gear

> **Ghi chú cho bạn (user):**
> - Đưa file này cùng các ảnh `ref_*.png` trong thư mục này cho ChatGPT/Codex.
> - Chỉ cần **vẽ PNG**, không sửa project (prefab, code, material).
> - Vẽ xong lưu vào `Assets/_Game/Texture/VFX/Hero/DivineSimian/Tiers/` đúng tên file bên dưới, rồi báo mình.
> - Trong lúc chờ, mình làm phần đổi màu VFX trước.

## 1. What this is for

Mobile casual game (Unity 2D, portrait, chibi stylized art). Hero **Divine Simian** is a heroic monkey warrior: red-gold armor, golden headband, flowing scarf (`ref_hero_tiers.png`). He fights with a magic staff and rides a flying mount.

New gear tiers:
- **Tier 2 staff**: green bamboo staff (`ref_staff2_bamboo.png`).
- **Tier 3 staff**: ornate golden staff (`ref_staff3_gold.png`).
- **Tier 2 mount**: pink lotus flower (`ref_mount2_lotus.png`).
- **Tier 3 mount**: golden magic gourd (`ref_mount3_gourd.png`).

The main attack VFX already exist (`ref_existing_slash_style.png`, golden painted flipbooks). These textures are **small extra accents** that make each tier look different. They are tinted in game by the particle color, so paint them **almost colorless**:
- bright white/pale-grey core;
- slightly darker grey rim and simple shading;
- thin dark outline `#2A2E3A` at ~60% opacity.

## 2. Textures to paint (PNG, transparent background, straight alpha, power-of-two)

### `simian_lotus_petal_2x2.png`, 512×512 (2×2 = 4 variants)
- 4 single lotus petals in different poses: straight, slightly curled, side view, small folded petal.
- Pointed tip, rounded base, 2–3 soft vein lines; shape like the petals on `ref_mount2_lotus.png`.
- Each petal centered in its 256×256 cell, ~65% of the cell, nothing touches the cell edges.
- Use: petals burst on hits and drift behind the lotus mount while flying (tinted pink).

### `simian_bamboo_leaf_2x2.png`, 512×512 (2×2 = 4 variants)
- 4 bamboo leaves: long slim blade, slightly bent, short leaf, pair of leaves joined at the stem.
- Clear central vein, crisp pointed tip.
- Same layout rules as the petals.
- Use: leaves swirl along the tier-2 staff slash and scatter on hit (tinted jade green).

### `simian_suction_swirl.png`, 512×512
- Spiral vortex seen from the front, 3–4 curved arms winding **inward** to a small empty center, thicker at the outside, thinning to the middle.
- Painted strokes like wind/smoke, soft edges but readable shape.
- Use: the gourd sucks an enemy in (Trap attack); rotated and shrunk in game (tinted gold/amber).

### `simian_auspicious_cloud.png`, 256×256
- One small "auspicious cloud" motif (classic East-Asian curly cloud: round puffs ending in spiral curls), centered, ~80% of the canvas.
- Bold simple shape, 1–2 inner curl lines.
- Use: golden cloud puffs popping out on tier-3 staff hits.

## 3. Style

- Match the existing VFX style (`ref_existing_slash_style.png`) and the hero art: hand-painted cartoon, bold simple shapes, soft cel shading, no photo-realism.
- Must read on bright beige maps (`#E8E0C8`) and dark navy (`#2A2E3A`). Check both before delivering.
- No text, no background, no big glow haze (the game adds its own glow).

## 4. In game

- Petals and leaves are ~25–50 px on a phone, the swirl ~150 px, the cloud motif ~40–60 px.
- Prefer fewer, bigger, bolder shapes over fine detail.
