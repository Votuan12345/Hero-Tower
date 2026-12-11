# Brief: Chrono Knight — accent textures for tier 2/3 weapons

> **Ghi chú cho bạn (user):**
> - Đưa file này cùng các ảnh `ref_*.png` trong thư mục này cho ChatGPT/Codex.
> - Chỉ cần **vẽ PNG**, không sửa project (prefab, code, material).
> - Vẽ xong lưu vào `Assets/_Game/Texture/VFX/Hero/ChronoKnight/Tiers/` đúng tên file bên dưới, rồi báo mình.
> - Trong lúc chờ, mình làm VFX bằng texture có sẵn; có texture mới thì mình thay vào.

## 1. What this is for

Mobile casual game (Unity 2D, portrait, chibi stylized art). Hero **Chrono Knight** is a time knight: lilac-white armor, gold trims, glowing cyan/purple gems, clockwork wings.

He gets new weapon tiers:
- **Tier 2 sword**: purple crystal sword (`ref_sword2_purple.png`).
- **Tier 3 axe**: ice-blue crystal axe with gold and purple fittings (`ref_axe3_ice.png`).
- **Crossbow**: lilac crossbow with cyan crystal blades, shoots a cyan crystal bolt (`ref_crossbow.png`, `ref_crossbow_bolt.png`).

The slash VFX already exist. These textures are **small extra accents** spawned on hit so each tier looks different. They are tinted in game by the particle color, so paint them **almost colorless**:
- bright white/pale-grey core;
- slightly darker grey rim and facet shading;
- thin dark outline `#2A2E3A` at ~60% opacity.

## 2. Textures to paint (PNG, transparent background, straight alpha, power-of-two)

### `chrono_shard_crystal_2x2.png`, 512×512 (2×2 = 4 variants)
- 4 different faceted gem shards (long diamond, triangle chip, broken prism, small kite).
- Sharp clean facets like the gem on `ref_sword2_purple.png`; 2–3 flat tones per shard + one white highlight edge.
- Each shard centered in its 256×256 cell, ~60% of the cell, nothing touches the cell edges.
- Use: bursts out of the enemy on tier-2 sword hits (tinted magenta/purple).

### `chrono_shard_ice_2x2.png`, 512×512 (2×2 = 4 variants)
- 4 broken ice chunks: chunkier and rounder than the crystals, a few internal crack lines, frosty edge.
- Same layout rules as above.
- Use: ice fragments scattered by tier-3 axe hits and slams (tinted icy cyan).

### `chrono_twinkle.png`, 128×128
- One 4-point twinkle star (long vertical and horizontal spikes, short diagonals), white core.
- Centered, ~80% of the canvas.
- Use: sparkles around crystal shards and the crossbow hit.

### `chrono_clock_rune_ring.png`, 512×512
- Thin circular ring of clock-like runes: 12 tick marks, small Roman-numeral-like glyphs, 2 thin concentric lines, a few gear teeth on the outside.
- Center (~65% of the diameter) **empty**. Line weight ~6–10 px so it still reads when small.
- Flat, seen from the front; the game squashes it into an ellipse for the floor.
- Use: quick ring that flashes on crossbow bolt impact (Chrono = time theme).

### `chrono_bolt_streak.png`, 256×64
- Horizontal energy streak for the flying crossbow bolt trail: bright thin head on the **right**, tapering and fading to the **left**.
- Use: stretched behind the bolt in flight.

## 3. Style

- Match the approved style (`ref_approved_style.png`): hand-painted cartoon, bold simple shapes, soft cel shading, no photo-realism.
- Must read on bright beige maps (`#E8E0C8`) and dark navy (`#2A2E3A`). Check both before delivering.
- No text, no background, no big glow haze (the game adds its own glow).

## 4. In game

- Shards are ~25–50 px on a phone, the rune ring ~120 px, the twinkle ~20–40 px.
- Prefer fewer, bigger, bolder shapes over fine detail.
