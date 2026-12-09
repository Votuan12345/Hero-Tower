# Brief: Shadow Prince — giant jack-o'-lantern BURSTS on the enemy

> **Ghi chú cho bạn (user):**
> - Đưa file này cùng các ảnh `ref_pumpkin.png`, `ref_pumpkin_current_ingame.png`, `ref_NOT_this_vet_no.png`, `ref_hero_icon.png`, `ref_tornado_palette.png` cho Codex/ChatGPT.
> - Vẽ xong thì lưu vào `Assets/_Game/Texture/VFX/Hero/ShadowPrince/` với đúng tên file bên dưới, rồi báo mình.
> - Mình sẽ dựng prefab `Shadow_PumpkinBurst` và thay `eff_vet_no` trong `Shadow_PumpkinDrop`.

> **IMPORTANT for the AI artist: only paint the PNG files listed below. Do NOT open, create or modify any Unity file, prefab, script or data in the project.**

## 1. What this is for

Mobile casual game (Unity 2D, portrait, chibi hand-painted art). The hero **Shadow Prince** (`ref_hero_icon.png`) casts a spell from his book: a **giant glowing jack-o'-lantern** (`ref_pumpkin.png`) appears high above the enemy, falls, **crushes the enemy, then bursts apart**.

Today the pumpkin simply vanishes and a small generic hit spark plays at the enemy's feet (`ref_pumpkin_current_ingame.png`, `ref_NOT_this_vet_no.png`). It feels weak. We need a **satisfying pumpkin explosion**: the pumpkin itself must visibly break into pieces, with its inner candle fire blasting out.

The pumpkin on screen is ~1.3× the enemy's size (~300–350 px wide on a phone).

## 2. The effect we will build (for context, ~0.7 s)

| Time | What happens | Texture |
|---|---|---|
| 0.00 | pumpkin squashes on the enemy, face glows brighter (done in code) | — |
| 0.00–0.10 | hot flash + **fire blast from inside** the pumpkin | `pumpkin_burst_fire_4x4` |
| 0.00–0.60 | **shell chunks** fly outward + up, spin, fall to the ground | `pumpkin_shards_4x2` |
| 0.00–0.50 | seeds and pulp splatter | `pumpkin_seeds_pulp_2x2` |
| 0.05–0.35 | flat shock ring expands on the floor | `pumpkin_ground_ring` |
| 0.10–0.70 | purple-ghost smoke rises and fades | `pumpkin_smoke_2x2` |
| 0.00–0.80 | burnt mark on the floor, fades out | `pumpkin_scorch` |

Colors: the pumpkin is orange `#FF7A10` → yellow-hot `#FFE040` inside, dark rind outline `#5A1A00`, green-brown stem `#6B4A1A`. The hero's magic is violet `#9B30E8` / `#C040FF` with white-pink highlights `#FFD6FF` (`ref_tornado_palette.png`). **Fire = pumpkin orange-yellow; smoke and fringes = hero purple.**

## 3. Textures to paint (all PNG, transparent background, straight alpha, not premultiplied)

### `pumpkin_burst_fire_4x4.png` — 1024×1024 flipbook (4×4 = 16 frames, left→right, top→bottom, 256×256 cells)
- The candle fire inside the pumpkin blasting out, seen from the front.
- Frames 1–2: white-yellow hot core flash, round, big.
- Frames 3–8: cartoon fire burst — chunky orange-yellow flame tongues shooting outward and upward, a few purple flame tips at the outer edge.
- Frames 9–16: flames break into curling purple-and-orange wisps that thin out and disappear. Last frame almost empty.
- Centered in each cell, fills ~85% at its biggest. **Nothing crosses cell edges.**

### `pumpkin_shards_4x2.png` — 1024×512 sheet (4×2 = 8 cells of 256×256, each cell = ONE separate piece)
- Broken pieces of **this exact jack-o'-lantern** (`ref_pumpkin.png`): same orange rind, ribs, glossy highlights, dark outline.
- Each chunk shows the curved orange outside, with a jagged broken edge revealing pale yellow-orange flesh and a hot glowing inner rim (the candle light).
- Cell 1: big rind chunk with the **glowing triangle eye** cut-out.
- Cell 2: rind chunk with part of the **glowing jagged mouth/teeth**.
- Cell 3: the **curly stem** with a small piece of top rind attached.
- Cells 4–6: medium rind chunks of different shapes (curved, triangle, long sliver).
- Cells 7–8: small rind chips.
- Each piece centered in its cell, ~50–80% of the cell. Pieces will spin, so any angle should look fine.

### `pumpkin_seeds_pulp_2x2.png` — 512×512 (2×2 cells of 256×256)
- Cell 1: a cluster of 3–4 cream pumpkin seeds.
- Cell 2: a single seed, large and clean.
- Cell 3: a stringy orange pulp blob (wet gooey strands).
- Cell 4: a small orange pulp splat drop.
- Cartoon style, thin dark outline, readable at ~30–60 px.

### `pumpkin_smoke_2x2.png` — 512×512 (2×2 cells of 256×256)
- 4 different soft round smoke puffs, cartoon cel-shaded (2–3 tones), **dusky violet** `#5A3A7A` with lighter lavender top `#B89AD8`.
- Bright-ish core, slightly darker edge so it reads on beige; no hard outline.

### `pumpkin_ground_ring.png` — 512×256
- A flat shockwave ring **lying on the floor**, drawn as an ellipse in 2.5D perspective (width = 2× height).
- Inner edge hot orange-yellow, outer edge fading to violet. Center empty/transparent. Slight broken/streaky texture, not a perfect clean line.

### `pumpkin_scorch.png` — 512×256
- A burnt mark on the floor, also an ellipse (width = 2× height): dark brown-purple soot with a few glowing orange ember cracks and scattered small seeds.
- Soft fading edges. Must read on beige `#E8E0C8` and dark navy `#2A2E3A` floors.

## 4. Style rules

- Hand-painted cartoon, bold clean shapes, soft cel shading — must match the pumpkin art exactly (same rendering, same gloss, same outline thickness).
- Solid pieces (shards, seeds, pulp) get a thin dark outline `#3A0A00`. Fire/smoke: no outline, but a darker rim so they read on a bright beige map.
- Greyscale test: the fire must have a bright core and darker edges.
- No text, no background, no photo-realism, no big soft glow haze (the game adds glow).
- Test every texture on beige `#E8E0C8` and navy `#2A2E3A` before delivering.
- Exact file names and sizes as above (power of two).
