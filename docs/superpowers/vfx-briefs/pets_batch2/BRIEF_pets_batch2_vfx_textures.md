# Brief: VFX textures, batch 2 — Common + Frost Fox + Knight Slime + Mushroom Buddy

> **Ghi chú cho bạn (user):** đưa nguyên file này + toàn bộ ảnh `ref_*.png` trong thư mục `docs/superpowers/vfx-briefs/pets_batch2/` cho ChatGPT. Có thể chia làm nhiều lượt (mỗi lượt 2–4 file, theo thứ tự ưu tiên ở mục 5). Vẽ xong bỏ PNG vào:
> - `Assets/_Game/Texture/VFX/Pet/Common/` (các file `pet_*`)
> - `Assets/_Game/Texture/VFX/Pet/FrostFox/` (`frost_*`)
> - `Assets/_Game/Texture/VFX/Pet/Slime/` (`slime_*`)
> - `Assets/_Game/Texture/VFX/Pet/Mushroom/` (`mushroom_*`)
>
> đúng tên file, rồi báo Claude gắn vào material.

---

## 1. Context

Mobile casual game (Unity 2D, portrait, chibi stylized art, bright saturated colors, thick clean outlines). The hero has a small companion **pet**; each pet has a skill with particle effects. You already made a texture set for our "Mini Reaper" pet and **we loved it** — see `ref_approved_style_reaper.png`. This batch must look like it belongs to the **same family** as that set.

These textures are used **inside Unity particle systems**: many small copies, tinted by code, rotated/scaled, fading in and out. They are not standalone illustrations.

## 2. The problem we are fixing

See `ref_current_problem.png`. Our current textures are generic soft white glows drawn **additively**. On dark maps (navy) they look OK, but on our **light beige maps they disappear** (white + beige = beige) and they have no style — no outline, no chibi shape. All new textures will be drawn with **normal alpha blending**, so they must carry their own contrast.

## 3. Style rules (apply to every file)

1. **Transparent PNG**, power-of-two size exactly as listed, no stray pixels, nothing touching the image/cell border (keep ~8% padding).
2. **Greyscale unless marked COLOR** (R=G=B). The game tints them, so use the value structure below, not hue.
3. **Value structure (most important):** white/very light **core** → light-grey **body** with soft inner shading → clearly **darker grey rim/outline** (about 8–12% of the shape width, like the Reaper ghostfire and smokepuff) → crisp edge with a short soft falloff. The dark rim is what makes it readable on beige.
4. Chibi / cartoon shapes: rounded, plump, simple silhouettes, readable at **40–48 px**. No realism, no photo smoke, no noise grain.
5. Sprite sheets `_2x2`: 4 variants of the same object, one per 256×256 cell, centered, evenly spaced, nothing crossing cell borders. Variants differ in small ways (rotation, bump arrangement, curl) so a random pick looks natural.
6. COLOR files: painted in the pet's palette (`ref_palettes.png`) with a dark outline of the darkest palette color.
7. Before handing over, preview each file **tinted** (greyscale ones) on light beige `#E8E0C8` **and** dark navy `#2A2E3A` — like the strip at the top of `ref_approved_style_reaper.png`. Must be readable on both.

`ref_layout_guide.png` shows rough sketches of every file: shape, grid and value order. They are **only layout guides** — please make the real art much nicer, in the style of the approved Reaper set.

## 4. Deliverables

### 4.1 COMMON — used by all pets (Fox, Slime, Mushroom, Reaper, and future pets)

| File | Size | Used for | Feel |
|---|---|---|---|
| `pet_sparkle_2x2.png` | 512×512, 2×2, grey | small twinkles everywhere: trails, auras, hits, rewards | "magic, premium" |
| `pet_ring.png` | 512×512, grey | expanding shockwave / ground ripple / ring closing into the hero | a clean pulse |
| `pet_star.png` | 256×256, grey | stars bursting out on victory and on blocked hits | "yay / bonk" |

- **sparkle:** 4-pointed twinkle stars (long thin points, plump center), one variant with 8 points (4 long + 4 short). Bright white core, grey body, dark grey outline.
- **ring:** a single round band, ~9% of the diameter thick, **perfectly centered and round** (it is scaled up from 0 in game). Band: light center line, darker inner and outer edges. Fully transparent inside and outside. Slight soft edge, no glow halo.
- **star:** chubby 5-point cartoon star with rounded tips, slight inner bevel highlight (top-left lighter), dark outline.

### 4.2 FROST FOX — skill: breathes an ice wind at the hero, builds an ice shield around them (+Power)

Look at the fox in `ref_pet_art.png` / `ref_ingame_frostfox.png`: white-lilac fur, icy blue crown/crystal, pink ears. Tint colors: ice blue `#A6D0F1`, deep ice `#788FD7`, white.

| File | Size | Used for | Feel |
|---|---|---|---|
| `frost_snowflake_2x2.png` | 512×512, 2×2, grey | snowflakes in breath, trail, shield | "cute ice magic" |
| `frost_shield.png` | 512×512, grey | the ice shield bubble that grows around the hero, then flashes | "protected by a crystal" |
| `frost_shard_2x2.png` | 512×512, 2×2, grey | shield shatters into ice crystals that melt into the hero; breath sparks | "crisp ice" |
| `frost_mist_2x2.png` | 512×512, 2×2, grey | cold breath cloud from the fox's mouth, trail mist | "frosty puff" |

- **snowflake:** 6-arm chibi snowflakes, thick rounded arms with little branches, each variant a different branch design. Dark rim on every arm.
- **shield:** front view of a round **ice-crystal bubble**: thin dark outer rim, translucent body (alpha ~35–50% in the middle, more opaque toward the edge), faint hexagon/facet lines, one bright glossy highlight top-left, a few tiny frost sparkles on the edge. It sits **over the hero**, so the center must stay see-through.
- **shard:** 4 different ice crystal shards (elongated diamonds / hexagonal prisms), faceted with one light face and one mid face, dark outline.
- **mist:** a soft cartoon frost cloud, same construction as `reaper_smokepuff_2x2` (round bumps, defined rim, inner swirl) but **lighter and airier**, with 2–3 tiny frost crystals or ice specks inside. Four bump arrangements.

### 4.3 KNIGHT SLIME — skill: swells up, swallows/absorbs, splashes down (win: bounces with splashes)

Look at `ref_pet_art.png` / `ref_ingame_slime.png`: glossy cyan jelly with gold crown. Tint colors: cyan `#3BBAFE`, light cyan `#92EDFE`.

| File | Size | Used for | Feel |
|---|---|---|---|
| `slime_drop_2x2.png` | 512×512, 2×2, grey | jelly droplets flying off when it lands / gulps | "squishy, wet, glossy" |
| `slime_bubble.png` | 256×256, grey | small bubbles trailing behind the slime | "bloop" |
| `slime_splash_2x2.png` | 512×512, 2×2, grey | splash crown when the slime lands / win bounce | "SPLAT!" |

- **drop:** chubby jelly droplets (round bottom, short pointed top), each slightly different squash. Glossy: strong white highlight spot top-left + small rim light bottom-right, dark outline. Same glossy language as the slime body.
- **bubble:** round bubble: dark thin rim, mostly transparent middle (alpha ~20–30%), white crescent highlight top-left and a tiny dot bottom-right.
- **splash:** side view of a liquid splash: a flat puddle ellipse at the bottom with a crown of 4–6 droplets/tongues shooting up and out. Thick, cartoon, glossy, dark outline. Bottom edge flat (it sits on the floor).

### 4.4 MUSHROOM BUDDY — skill: jumps in front of the hero, inflates its cap, blocks a projectile (spores, leaves, dust)

Look at `ref_pet_art.png` / `ref_ingame_mushroom.png`: red cap with white spots, cream body, two green leaves on top.

| File | Size | Used for | Feel |
|---|---|---|---|
| `mushroom_leaf_2x2.png` | 512×512, 2×2, **COLOR** | leaves fluttering off when it lands / wins | "forest friend" |
| `mushroom_spore_2x2.png` | 512×512, 2×2, grey | glowing spores floating in its aura and trail | "magic forest spores" |

- **leaf:** **COLOR**, the exact leaf style of the mushroom's own two leaves (bright green `#7BC23A`, light highlight, dark green outline `#2F5A14`, a center vein). 4 leaves at different angles/curl. Must match the pet art, not a realistic leaf.
- **spore:** round fluffy spore balls: bright core, light body, dark rim, with 3–5 tiny dots around/inside (like a dandelion-puff spore). One variant is a simple plain round spore. Tinted golden `#F0C975` in game.
- (Dust for the mushroom will reuse `reaper_smokepuff_2x2` tinted beige — no new file needed.)

## 5. Priority order (if you do it in several rounds)

1. `pet_sparkle_2x2`, `pet_ring` — used by every pet, biggest visual win
2. `frost_shield`, `frost_snowflake_2x2`
3. `slime_drop_2x2`, `slime_splash_2x2`
4. `mushroom_leaf_2x2`, `mushroom_spore_2x2`
5. `pet_star`, `frost_shard_2x2`, `frost_mist_2x2`, `slime_bubble`

## 6. Checklist before handing over

- [ ] File names and sizes exactly as listed, transparent background.
- [ ] Greyscale files are really greyscale; only `mushroom_leaf_2x2` is in color.
- [ ] Every file has the dark rim/outline and still reads at 48 px.
- [ ] Previewed tinted on beige `#E8E0C8` and navy `#2A2E3A` — readable on both.
- [ ] Sheets: 4 cells evenly spaced, nothing crossing cell borders; ring perfectly centered.
- [ ] Same family look as the approved Reaper set.

## 7. Reference files in this folder

| File | What it shows |
|---|---|
| `ref_approved_style_reaper.png` | the Reaper set you made — **the style to match** |
| `ref_current_problem.png` | current generic textures and why they fail on light maps |
| `ref_layout_guide.png` | rough sketch of every requested file (layout only, not final art) |
| `ref_pet_art.png` | sprite atlases of Frost Fox, Knight Slime, Mushroom Buddy |
| `ref_ingame_frostfox.png`, `ref_ingame_slime.png`, `ref_ingame_mushroom.png` | the pets' current effects in game (scale and context) |
| `ref_palettes.png` | main colors of each pet |
