# Brief: VFX textures for the "Mini Reaper" pet

> **Ghi chú cho bạn (user):** đưa nguyên file này và cả thư mục `docs/superpowers/vfx-briefs/reaper/` (các ảnh `ref_*.png`) cho Codex. Phần dưới viết tiếng Anh để Codex/AI vẽ hiểu chính xác. Codex vẽ xong → bỏ PNG vào `Assets/_Game/Textures/VFX/Pet/Reaper/` theo đúng tên file ở mục 4, báo Claude để gắn vào material + dựng lại prefab.

---

## 1. What this is for

Mobile casual game (Unity 2D, portrait, chibi stylized art). The player has a small companion pet, **Mini Reaper** — a chibi hooded reaper in deep violet with gold trim and a silver scythe (see `ref_reaper_art.png`, `ref_reaper_ingame.png`). It is a **premium pet bought with real money**, so its effects must look polished and clearly readable.

The textures you make are used **inside Unity particle systems** (not as standalone illustrations): each particle draws one texture (or one cell of a sprite-sheet), tinted by a color, scaled, rotated, faded. So each texture must be a **single clean shape** that still reads well when it is small (≈ 30–80 px on a phone screen) and when many overlap.

**Biggest problem to solve:** levels have **bright, light-colored maps** (beige/cream stone, light grass). Glowy white/additive effects disappear on them (`ref_current_vfx.png`, `ref_current_soul.png` — the soul turned into a white blob in game). Every texture needs a **readable silhouette with a darker rim** around a bright core, so it reads on both dark and light backgrounds.

Quality bar: the Frost Fox pet's effects (`ref_quality_bar_frostfox.png`) — clean shapes, clear silhouettes, consistent style.

## 2. Style rules (all textures)

- Hand-painted stylized 2D, **matching the chibi game art**: soft but defined shapes, clean edges, no photo-realism, no noisy smoke, no text, no drop shadows, no background.
- **PNG, transparent background (RGBA, straight alpha)**, power-of-two size (given per texture), artwork centered with ~8% empty margin so it never touches the edge (otherwise edges get clipped).
- Alpha must fade softly at the edges (no hard cut-out pixels), but the **shape must stay crisp and recognizable**.
- Unless stated "colored", paint in **white/greyscale**: brightness = intensity. Unity tints it violet. Use value contrast: **bright core → mid-grey body → darker grey rim (~35–45% grey, NOT transparent)** so after tinting there is a dark-violet outline that pops on light maps.
- Sprite-sheets: equal cells, no gaps/lines between cells, each cell centered, variants slightly different (shape/flicker), same overall size.
- Theme: "spooky but cute" — will-o'-wisps, ghost fire, souls. Not gory, not scary-realistic.

Palette of the pet (for colored textures, see `ref_palette.png`): deep violet `#300060`, violet `#6000A8`, bright violet `#7800C0`, very dark `#180030`, gold trim `#E0B040`-ish, pale lilac highlight `#E8D0FF`.

## 3. How each texture is used in game (so you know what matters)

| Effect | When | What the player should feel |
|---|---|---|
| Aura | always, 3 wisps orbit the pet | "this is a special magical pet" — little ghost flames circling it |
| Trail | while the pet flies after the hero | a ribbon of soul-smoke and ghost flames streaming behind it (like Qiqi's ghostly trail in Genshin Impact) |
| Soul | enemy dies → its soul rises, gets sucked to the reaper, then flies into the hero | "the reaper stole that enemy's soul" — must show a little ghost face clearly |
| Summon rune | reaper starts its skill | a magic circle flashes under/behind it |
| Teleport puff | reaper vanishes / appears next to an enemy | a quick burst of violet smoke |

## 4. Deliverables

### 4.1 `reaper_ghostfire_2x2.png` — ghost flame (will-o'-wisp) — **priority 1**
- 512×512, sheet **2×2** (4 variants, each cell 256×256). Greyscale.
- A **teardrop flame**, tip pointing up, plump rounded bottom, slight S-curl at the tip; each variant different flicker/curl.
- Value structure: white hot core in the lower-middle → light grey body → **darker grey outer rim band** (clearly visible, ~10% of width) → soft alpha falloff.
- Optional: a tiny hollow "eye-like" darker spot is NOT wanted; keep it a pure flame.
- Used small (0.4–0.9 world units) and many at once; must read at 40 px.

### 4.2 `reaper_soulribbon.png` — soul ribbon strip — **priority 2**
- 512×128. Greyscale. Used as a **stretched trail texture** (u along the ribbon length, v across its width).
- Horizontal band: brightest along the center line, fading to transparent at top/bottom edges; **inside it 2–3 thin twisting wisps/strands** (like smoke threads braided along the length) so the ribbon has movement and detail.
- Left edge (head) slightly brighter/thicker, right edge (tail) thinner and breaking up into small wisps. Must tile poorly-visibly is OK (it is stretched, not tiled).
- Darker rim along top and bottom edges of the band (as in 4.1) for contrast on light maps.

### 4.3 `reaper_soul.png` — the stolen soul — **priority 3, colored**
- 256×256, **colored** (painted in the palette, not greyscale).
- A **chibi ghost head**: round head with a cute-mischievous face (two dark violet eyes, small open "O" or wavy mouth), body tapering into a wispy smoke tail curling down-left.
- Pale lilac/white body (`#E8D0FF` → white center), **solid dark-violet outline** (`#300060`, 4–6 px at 256 size) all around the silhouette, faint violet inner shading.
- Must be clearly readable on BOTH a dark navy background and a light beige background — please preview on both.
- Optional extra: `reaper_soul_glow.png` 256×256 greyscale soft round halo (dark rim version, not a plain white blob) to sit behind it.

### 4.4 `reaper_rune.png` — reaper magic circle — **priority 4**
- 512×512, greyscale, **flat front view** (Unity squashes it for perspective itself).
- Two concentric rings with small runic glyphs between them; inner pattern of a stylized scythe crossed with a tiny chibi skull, or a crescent moon. Clean thin lines, bright, with a slightly darker outline on each line.
- Symmetric enough to look good while slowly rotating.

### 4.5 `reaper_smokepuff_2x2.png` — teleport smoke puff — **priority 5**
- 512×512, sheet 2×2, greyscale.
- Cartoon cumulus puff (3–5 round bumps), **stylized with a defined outline/rim and soft inner shading** — like smoke in chibi mobile games, not realistic smoke. Four variants (different bump arrangements).

## 5. Checklist before handing over

- [ ] File names and sizes exactly as above, transparent background, no stray pixels near edges.
- [ ] Greyscale textures really greyscale (R=G=B), colored ones only where stated.
- [ ] Each shape still recognizable when downscaled to 48 px.
- [ ] Tested by placing the image (tinted violet `#7800C0` for greyscale ones) on a **light beige `#E8E0C8`** background and on a **dark navy `#2A2E3A`** background — readable on both.
- [ ] Sprite-sheet cells evenly spaced, nothing crossing cell borders.

## 6. Reference files in this folder

| File | What it shows |
|---|---|
| `ref_reaper_art.png` | the pet's sprite atlas (colors, line style) |
| `ref_reaper_ingame.png` | the pet in game next to the hero (scale) |
| `ref_palette.png` | main colors of the pet |
| `ref_current_vfx.png` | current effects — too thin / washed out |
| `ref_current_soul.png` | current soul — reads as a white blob on bright maps |
| `ref_current_textures.png` | generic textures we use now (flame drops, orbs) — replace these |
| `ref_quality_bar_frostfox.png` | another pet's effects — the quality level we want |
