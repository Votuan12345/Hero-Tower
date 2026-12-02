# Brief: VFX textures for the Chrono Knight "leap & overhead chop" sword attack

> **Ghi chú cho bạn (user):** đưa nguyên file này + toàn bộ `ref_*.png` trong `docs/superpowers/vfx-briefs/chrono_knight/` cho ChatGPT. Yêu cầu họ **chỉ vẽ texture PNG nền trong suốt**, không sửa prefab/code trong project. Vẽ xong bỏ PNG vào `Assets/_Game/Texture/VFX/Hero/ChronoKnight/` đúng tên file, báo Claude thay vào prefab `Chop2_*_Chrono`. Có thể chia lượt theo mục 6.

---

## 1. Context

Mobile 2D game, Unity particle systems. Same pipeline as the texture sets you already made for us (pets, mushroom boss): crisp cartoon shapes, bright core, clearly darker rim, readable on light **and** dark floors.

**Chrono Knight** is a premium hero skin (`ref_chrono_atlas.png`): a chibi mecha knight in lavender-white armor plates, glowing cyan crystal gems, gold trim, a purple visor helmet, and when armored, big cyan crystal wings. His theme is **"time + machine + energy"**. The default hero of the game is a muscular blond boy whose sword effects are earthy (rock crater, dust, a thick painted arc). Chrono must look clearly **different and more premium**: clean light-energy, mechanical precision, a hint of clock / time motifs. No dust, no rocks, no fire.

**Important: this skin has only ONE sword** (no tier 1 / 2 / 3 versions like the default hero, no color variants). Draw **one** final color set only.

## 2. The attack (see `ref_chop_storyboard_full.png` and `ref_chop_storyboard_close.png`)

Bottom row of each storyboard = our current mock-up using placeholder textures. The hero faces **left**. Hero height on screen ≈ 4.8 world units.

| Time | Moment | What we need |
|---|---|---|
| 0.70 → 0.80 s | Hero is high in the air, sword raised overhead | **Charge**: energy gathers on the blade, a small clock-dial glyph spins and shrinks into the blade |
| 0.78 s | He dives straight down | a thin vertical light streak (we can build this from 4.4) |
| **0.80 → 0.95 s** | **Overhead chop**: the blade sweeps from above his head, forward, down to the ground in front of him | **the main slash**, plus 2 faint delayed copies ("time echoes") we make in Unity by replaying the same flipbook 0.06 s and 0.12 s later |
| **0.86 s** | **Blade hits the ground** in front of him | **electric impact**: upward spiky burst + a flat glowing ring with clock tick marks expanding on the ground + crackling sparks |
| 0.95 → 1.30 s | settle | ring fades, sparks fall, a soft dome of energy flickers and dissolves |

`ref_current_slash_flipbook.png` is the slash flipbook we use now (from the skin's original effect pack). Problems: it is a **flat horizontal ellipse**, too thin, and has no character. We rotate it to fake a vertical chop and it looks weak.

## 3. Style rules

1. **Transparent PNG**, exact power-of-two sizes listed, ~8% padding, nothing touching the borders.
2. Each file is marked **COLOR** (final colors, used untinted) or **GREY** (R=G=B, tinted in Unity).
3. Crisp cartoon energy: solid bright core, clean shapes, a **darker rim** (8–12% of shape width) on every piece, glow only around the bright parts. No photographic / airbrush / smoky look (our team rejected that style before).
4. Mechanical details are welcome but must stay readable at small size: segmented edges, thin parallel lines, small notches, hexagon cells, **clock tick marks**. Keep them bold, not hairline.
5. Palette (taken from the hero art):

| Use | Hex |
|---|---|
| Energy core → mid → rim | `#F2FFFF` → `#5FE8FF` → `#1C8FE0` |
| Deep accent (rim shadow, back layers) | `#2A4BD8` → `#22186B` |
| Armor lavender (small accents only) | `#D9CCF2` |
| Gold trim accent (sparingly: tick marks, glints) | `#FFD25A` → `#E39A1E` |
| Outline for COLOR files | `#141A4A` |

6. Preview every file on light beige `#E8E0C8` **and** dark navy `#2A2E3A` (our map floors are often light). GREY files: also show them tinted `#5FE8FF`. Please send a preview strip like last time.

## 4. Deliverables

### 4.1 `chrono_chop_slash_4x4.png`: the overhead chop arc (**priority 1, COLOR, flipbook**)
- 1024×1024, 4×4 = **16 frames**, 256×256 per cell, read left→right, top→bottom.
- A **tall vertical crescent**, drawn for a hero facing **left**: the arc starts high above-right (behind the head), sweeps over the top and comes down on the **left** side, ending at the bottom-left (the ground in front of him). Think a "(" shape, thick in the middle, sharp tips.
- Frames: 1–3 thin leading edge appears at the top; 4–7 full thick arc, brightest; 8–12 the arc thins and breaks into **segments** (like a mechanical blade separating into plates); 13–16 segments fade out.
- Character: a bright white-cyan core band, a cyan body, a dark-blue rim, plus **a row of small notches or tick marks along the outer edge** (clock motif). A few gold glints on the edge at the brightest frames.
- Make it **bold**: at the brightest frame the band should be about 18–22% of the cell width thick.

### 4.2 `chrono_chop_burst.png`: electric ground burst (**priority 1, COLOR**)
- 512×512. An **upward spiky burst** from a flat base (side view, camera slightly above): 7–11 sharp energy spikes, tallest in the middle, with 2–3 small **lightning forks** between them. White-hot core at the base.
- Base at ~30% from the bottom of the image (the burst is mostly above ground).

### 4.3 `chrono_chop_ring.png`: clock-dial ground ring (**priority 1, GREY**)
- 512×256. A **flat ellipse ring on the ground** (about 2.5 : 1 width : height, seen from our slightly-above camera).
- Thick bright front edge, thinner back edge, transparent center.
- **12 short tick marks** around the ring like a clock face (front ticks bigger and brighter), plus 2–3 broken arc pieces outside the ring.

### 4.4 `chrono_spark_2x2.png`: sparks and streaks (**priority 2, COLOR**)
- 512×512, 2×2: (1) a short electric spark with a fork, (2) a long thin light streak (for the dive and flying sparks, drawn horizontally, pointing right), (3) a small 4-point star glint with a gold center, (4) a tiny hexagon chip of light.

### 4.5 `chrono_charge_glyph.png`: charge clock glyph (**priority 2, GREY**)
- 512×512. A **circular clock-dial glyph**: outer ring with 12 ticks, an inner ring of small hexagons or gear teeth, two clock hands. Clean and symmetric, thick lines. We spin it and shrink it into the blade during the charge.

### 4.6 `chrono_dome_2x2.png`: energy dome flicker (**priority 3, COLOR, optional**)
- 512×512, 2×2 frames of a **low half-dome of hexagon energy cells** over the impact point, each frame with different cells lit (we flicker through them).

## 5. Sizes in game (for your reference)

- Slash arc: about 5–6 world units tall on screen (a bit taller than the hero).
- Burst: about 3 units tall. Ring: about 5 units wide.
- Everything is seen briefly (0.2–0.4 s), so **shape and contrast matter more than fine detail**.

## 6. Priority order (if you do it in rounds)

1. `chrono_chop_slash_4x4`, `chrono_chop_burst`, `chrono_chop_ring`
2. `chrono_spark_2x2`, `chrono_charge_glyph`
3. `chrono_dome_2x2` (optional)
