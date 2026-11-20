# Brief: VFX textures for the "Red Phoenix" pet

> **Ghi chú cho bạn (user):** đưa nguyên file này + toàn bộ `ref_*.png` trong `docs/superpowers/vfx-briefs/phoenix/` cho ChatGPT. Vẽ xong bỏ PNG vào `Assets/_Game/Texture/VFX/Pet/Phoenix/` đúng tên file, báo Claude gắn. Chia lượt theo ưu tiên ở mục 5.

---

## 1. Context

Same game and pipeline as the three texture sets you already made for us (Mini Reaper; Common/Frost Fox/Slime/Mushroom; Dominance Dragon) — **we loved all of them**: see `ref_approved_style_reaper.png`, `ref_approved_style_batch2.png`, `ref_approved_style_dragon.png`. This set must look like the **same family**: chibi cartoon shapes, bright core, clearly darker rim, readable at 40–48 px, used in Unity particle systems (tinted, rotated, scaled, faded).

The last pet is **Red Phoenix** (`ref_phoenix_art.png`): a chibi fire bird in sun-gold, orange and crimson, with a pink gem on the forehead and a cyan gem on the chest. It is the **most premium pet** ($8.99). Its skill is **"Rebirth"**: once per level, when the hero dies, the phoenix spreads its glowing wings, rains fire feathers on the hero, a pillar of golden light rises, a giant fire-wing shape blazes behind the hero, and the hero **floats up and stands again**. This is the most emotional moment of the game: it should feel **holy, warm and powerful**, not violent.

See `ref_storyboard.png` and `ref_palette.png`.

(Fire flames and embers will reuse `dragon_flame_2x2` and `dragon_ember_2x2` tinted gold; rings and sparkles reuse `pet_ring` / `pet_sparkle_2x2`. No new file needed for those.)

## 2. Style rules (same as before)

1. Transparent PNG, exact power-of-two sizes listed, ~8% padding, nothing touching borders.
2. **Greyscale unless marked COLOR** (R=G=B). White core → light-grey body → **darker grey rim (8–12% of shape width)** → crisp edge, short soft falloff.
3. Sheets `_2x2`: 4 variants, one per 256×256 cell, centered.
4. Preview each file tinted (greyscale ones with gold `#FFB52E` and orange `#FF7A1A`) on beige `#E8E0C8` **and** navy `#2A2E3A`; readable on both. Please send a preview strip like last time.

`ref_layout_guide.png` = rough layout sketches only. Make the real art much nicer.

## 3. How each texture is used

| Effect | When | What the player should feel |
|---|---|---|
| Fire feathers | rain down on the dead hero; drift around the phoenix (aura) and behind it (trail) | "magical, warm, the phoenix is giving its power" |
| Fire wings | huge, behind the hero at the rebirth moment, then fade | "the hero is reborn as a phoenix — WOW" |
| Light pillar | rises from the hero's body to the sky | "holy rebirth" |
| Sunburst | spins slowly behind the hero during rebirth | "glory, a second chance" |
| Rebirth crest | pops above the hero together with the "+Power" number | "revived!" — clear symbol |

## 4. Deliverables

### 4.1 `phoenix_feather_2x2.png` — fire feathers — **priority 1**
- 512×512, 2×2, greyscale. Chibi **flame-feathers**: a plump leaf-shaped feather whose tip curls into 1–2 small flame tongues; central shaft line; soft inner barbs. 4 variants (different curl/flame tip/tilt). Like the feathers on the phoenix's own wings in `ref_phoenix_art.png`, simplified.

### 4.2 `phoenix_wings.png` — giant fire wings — **priority 1**
- 1024×512, greyscale. **A pair of spread wings seen from the front**, symmetric, joined at the bottom-center (where the hero's back is), spanning the full width; each wing has 5–7 big layered feathers whose tips become flame tongues.
- Center (bottom-middle, where the hero stands) left **empty/transparent** ~160 px wide so the hero is not covered.
- Bright inner feathers, darker outer rim. It is drawn semi-transparent and huge behind the hero, so keep it clean and iconic.

### 4.3 `phoenix_pillar.png` — light pillar — **priority 2**
- 256×512, greyscale, vertical. A soft column of light: white bright center line, light body, darker soft rim on the left/right edges, small flame-wisps flickering up along both edges, top fading out to transparent, bottom slightly rounded.

### 4.4 `phoenix_sunburst.png` — sunburst — **priority 2**
- 512×512, greyscale. A round sun-burst: 12–16 rays alternating long/short (rounded tips), small round core, each ray with a darker rim. Symmetric enough to rotate slowly.

### 4.5 `phoenix_crest.png` — rebirth crest — **priority 3, COLOR**
- 256×256, **COLOR**, phoenix palette. A **heart shape made of two small flame-wings** (or a heart with a flame crown), crimson-to-orange gradient body, gold rim `#FFB52E`, a small pink gem `#E8317A` in the center, dark outline `#A3150F`. Shiny highlight top-left. Must read clearly at 64 px on both backgrounds.

## 5. Priority order

1. `phoenix_feather_2x2`, `phoenix_wings`
2. `phoenix_pillar`, `phoenix_sunburst`
3. `phoenix_crest`

## 6. Checklist

- [ ] Names and sizes exactly as listed, transparent background.
- [ ] Greyscale files really greyscale; only `phoenix_crest` in color.
- [ ] Dark rim on everything; feathers readable at 48 px.
- [ ] Wings: hero area in the bottom-center left empty.
- [ ] Previewed tinted on `#E8E0C8` and `#2A2E3A`.
- [ ] Same family look as the approved Reaper, batch-2 and Dragon sets.

## 7. Reference files

| File | What it shows |
|---|---|
| `ref_approved_style_reaper.png`, `ref_approved_style_batch2.png`, `ref_approved_style_dragon.png` | your previous sets — **the style to match** |
| `ref_phoenix_art.png` | phoenix sprite atlas |
| `ref_palette.png` | phoenix colors |
| `ref_storyboard.png` | the rebirth moment, step by step |
| `ref_layout_guide.png` | rough layout sketch of every requested file (not final art) |
