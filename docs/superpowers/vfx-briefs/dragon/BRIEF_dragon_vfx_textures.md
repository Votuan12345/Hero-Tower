# Brief: VFX textures for the "Dominance Dragon" pet

> **Ghi chú cho bạn (user):** đưa nguyên file này + toàn bộ `ref_*.png` trong `docs/superpowers/vfx-briefs/dragon/` cho ChatGPT. Vẽ xong bỏ PNG vào `Assets/_Game/Texture/VFX/Pet/Dragon/` đúng tên file, báo Claude gắn. Có thể chia lượt theo thứ tự ưu tiên ở mục 5.

---

## 1. Context

Same game and same pipeline as the two texture sets you already made for us (Mini Reaper, and Common/Frost Fox/Slime/Mushroom) — **we loved both**, see `ref_approved_style_reaper.png` and `ref_approved_style_batch2.png`. This set must look like the **same family**: chibi cartoon shapes, bright core, clearly darker rim, readable at 40–48 px, used in Unity particle systems (many small copies, tinted, rotated, scaled, faded).

The new pet is **Dominance Dragon** (`ref_dragon_art.png`): a chibi red-orange fire dragon with golden horns and bat wings. It is a **premium pet**. Its skill is called **"Scorched Earth"**: at the start of every stage it **roars** — the roar sweeps across the screen, **blows up every bomb barrel** and **lowers every enemy's Power by 5** (bosses too). The hero gets a short "empowered" flash. When the player wins, the dragon turns into a **rock star** with sunglasses and a lightning-bolt electric guitar.

See `ref_storyboard.png` for the moment-by-moment idea, `ref_palette.png` for colors.

## 2. Style rules (same as before)

1. Transparent PNG, exact power-of-two sizes listed, ~8% padding, nothing touching borders.
2. **Greyscale unless marked COLOR** (R=G=B). Value structure: white core → light-grey body → **darker grey rim/outline (8–12% of shape width)** → crisp edge with short soft falloff.
3. Sprite sheets `_2x2`: 4 variants, one per 256×256 cell, centered, evenly spaced.
4. Preview each file tinted (greyscale ones with orange `#F18C31` and red `#F03226`) on light beige `#E8E0C8` **and** dark navy `#2A2E3A`; readable on both. Please send us a preview strip like last time.

`ref_layout_guide.png` = rough sketches (layout and value order only). Make the real art much nicer.

## 3. How each texture is used

| Effect | When | What the player should feel |
|---|---|---|
| Roar waves | dragon roars; 3 waves fly from its mouth across the whole screen | "POWERFUL, the whole level shakes" |
| Fire burst | at the mouth while roaring, and around the dragon | "a real fire dragon" |
| Embers | rise around the dragon (aura), trail behind it while flying, burst when the roar starts | "hot, alive" |
| Debuff arrow | pops over each enemy with the "-5" number, sinks down | "enemies got weaker / scared" |
| Hero buff emblem | flashes above the hero, then fades | "my dragon has my back" |
| Rock notes | victory: notes, lightning bolts and twinkles burst from the guitar | "rock-star celebration, fun" |

## 4. Deliverables

### 4.1 `dragon_roarwave.png` — roar wave — **priority 1**
- 512×256, greyscale. One **thick crescent arc** (like a ")" sound wave seen from the side), opening to the left (the mouth is on the left, the wave travels right).
- Thick in the middle, tapering to sharp points at the top and bottom ends. 2–3 thin speed lines trailing behind (left side), slightly detached.
- Bright core line along the arc, light body, darker rim. Unity scales it up from small to huge (it crosses the whole screen), so keep edges clean.

### 4.2 `dragon_flame_2x2.png` — cartoon fire — **priority 2**
- 512×512, 2×2, greyscale. **Chibi cartoon flames with 2–3 tongues** (a big middle tongue and smaller side tongues), rounded plump base, tips curling. Clearly different from the Reaper's single teardrop ghostfire: this is a lively, spiky campfire-style flame.
- 4 variants with different tongue shapes/lean. White hot core at the base-middle.

### 4.3 `dragon_debuff_arrow.png` — power-down arrow — **priority 3**
- 256×256, greyscale (tinted red in game). A **chunky, rounded down-pointing arrow** (wide head, short thick shaft), slight bevel highlight on the left, dark outline.
- Optional: one small chevron "v" below it, as if it is falling.

### 4.4 `dragon_buff_emblem.png` — hero buff emblem — **priority 4, COLOR**
- 256×256, **COLOR**, painted in the dragon palette.
- A round **badge**: gold rim (`#FBBF42` → `#F18C31`), red center (`#F03226`/`#DC1915`) with **three golden claw-slash marks** (or a tiny dragon-head silhouette with golden horns, your choice), two small golden horns sticking out of the top of the rim. Dark outline `#54100D`. Shiny highlight top-left.
- Must read clearly at 64 px above the hero on both backgrounds.

### 4.5 `dragon_ember_2x2.png` — embers — **priority 5**
- 512×512, 2×2, greyscale. Small **chunky glowing ember pieces**: rounded irregular polygons / tiny cinder rocks with a bright hot center and a dark rim, one variant a tiny 4-point spark. Used tiny (0.1–0.3 units), many at once.

### 4.6 `dragon_rock_2x2.png` — victory rock symbols — **priority 6**
- 512×512, 2×2, greyscale. Cells: **single music note**, **double (beamed) music note**, **lightning bolt** (match the bolt on the guitar in `ref_dragon_art.png`), **4-point twinkle star**. Chunky, bouncy, cartoon, dark outline.

## 5. Priority order (if you do it in rounds)

1. `dragon_roarwave`, `dragon_flame_2x2`
2. `dragon_debuff_arrow`, `dragon_buff_emblem`
3. `dragon_ember_2x2`, `dragon_rock_2x2`

(Smoke/dust will reuse `reaper_smokepuff_2x2`; shockwave rings and generic sparkles reuse `pet_ring` and `pet_sparkle_2x2`. No new file needed.)

## 6. Checklist

- [ ] Names and sizes exactly as listed, transparent background.
- [ ] Greyscale files really greyscale; only `dragon_buff_emblem` in color.
- [ ] Dark rim on everything; still readable at 48 px.
- [ ] Previewed tinted on `#E8E0C8` and `#2A2E3A`.
- [ ] Same family look as the approved Reaper and batch-2 sets.

## 7. Reference files

| File | What it shows |
|---|---|
| `ref_approved_style_reaper.png`, `ref_approved_style_batch2.png` | your previous sets — **the style to match** |
| `ref_dragon_art.png` | dragon sprite atlases: idle / roar / yawn heads, wings, victory rock-star with guitar |
| `ref_palette.png` | dragon colors |
| `ref_storyboard.png` | what happens in the skill, step by step |
| `ref_layout_guide.png` | rough layout sketch of every requested file (not final art) |
