# Brief: Chrono Knight flying trail

> **Ghi chú cho bạn (user):** đưa file này cho Codex/ChatGPT, kèm `ref_chrono_atlas.png` và `ref_ingame_floor.png` trong cùng thư mục. Yêu cầu **chỉ vẽ PNG nền trong suốt, không sửa project (prefab, material, code)**. Giao vào `Assets/_Game/Texture/VFX/Hero/ChronoKnight/` đúng tên file, rồi báo Claude thay vào trail (`Hero_ChronoKnight.prefab` → `ChronoTrail`).

---

## 1. Context

Chrono Knight is a winged hero who **flies** between rooms instead of walking. Our default hero leaves cartoon dust puffs on the floor when it runs. Chrono must not leave dust; it should leave a **trail of "time"** behind its back while it moves.

The trail is spawned in **world space** while the hero moves: about 7 small particles per world unit travelled, plus an occasional larger glyph. Each particle lives about 0.5–0.8 s, drifts down very slowly and fades out. Nothing is emitted while the hero stands still.

The hero is about 5 world units tall on screen. The camera looks down at roughly 35–40° on a warm grey-brown stone floor (`ref_ingame_floor.png`), so the trail must also be readable on that **light, busy background**.

Style: crisp cartoon like `ref_chrono_atlas.png`, with a bright core, a darker rim and a thin dark outline. No soft blurry glow blobs: on our bright floors they read as dirty smudges.

## 2. Deliverables

### 2.1 `chrono_trail_mote_2x2.png`: time sand motes (**priority 1, COLOR**)
- 512×512, a 2×2 grid with one element per 256 px cell, centred, at about 60% of the cell, and 8 px of clear margin.
- Four variants of small **"time sand"** pieces:
  - a 4-point sparkle star;
  - a tiny hexagonal crystal;
  - a small hourglass-sand grain cluster (3–4 grains);
  - a tiny clock-hand / tick-mark shard.
- White-cyan core, cyan body, deep blue rim, thin outline `#141A4A`. Gold accent on at most one variant.

### 2.2 `chrono_trail_glyph.png`: fading clock rune (**priority 1, GREY**)
- 512×512, **greyscale** (we tint it cyan in the shader): white means bright, black or transparent means invisible.
- A **broken clock ring**: an outer ring with tick marks, about 30% of the ring missing in 2–3 gaps, and a few Roman-numeral-like strokes. **No clock hands, no solid fill in the middle.** It must read as a "rune left in the air", not as a UI clock icon.
- Line weight bold enough to survive being shown at about 60–90 px on screen.

### 2.3 `chrono_trail_streak.png`: motion streak (**priority 2, GREY**)
- 512×128, greyscale, transparent background.
- A **horizontal tapered streak**, thick and bright on the right (the head), thinning to a sharp point on the left (the tail), with 2–3 thin parallel speed lines.
- Crisp edges (2–4 px falloff), no blur. We stretch it along the movement direction.

## 3. Palette

| Use | Hex |
|---|---|
| Energy core → mid → rim | `#F2FFFF` → `#5FE8FF` → `#1C8FE0` |
| Deep accent | `#2A4BD8` → `#14307E` |
| Gold accent (sparingly) | `#FFD25A` |
| Outline | `#141A4A` |

Preview every file on beige `#C8B49C` (close to our floor) **and** on navy `#2A2E3A`, and send that preview strip with the PNGs.

## 4. Rules

- Transparent PNG, power-of-two sizes exactly as listed, and exact file names.
- **Only draw the PNGs.** Do not create or edit prefabs, materials, scripts or any other project file.
