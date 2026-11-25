# Brief: VFX textures for the "Mushroom Gunner" enemy cannon shot

> **Ghi chú cho bạn (user):** đưa nguyên file này kèm ảnh `ref_nam_gunner_atlas.png` (atlas spine của Nấm súng) cho ChatGPT. Nên chụp thêm 1 ảnh Nấm súng trong game đặt tên `ref_ingame.png` cho ChatGPT dễ bắt style. Vẽ xong → bỏ PNG vào `Assets/_Game/Texture/VFX/Enemy/Nam/` đúng tên file ở mục 4, báo Claude để gắn vào material + prefab. Không cần vẽ hết: mục 4.1 là quan trọng nhất, các mục sau làm nếu muốn đẹp hơn.

---

## 1. What this is for

Mobile casual game (Unity 2D, portrait, chibi stylized art). Theme 5 enemies are **mushroom goblins**. This one, the **Mushroom Gunner**, carries a **big brass hand-cannon / blunderbuss** (see `ref_nam_gunner_atlas.png`: purple mushroom cap with goggles, green goblin skin, brass cannon with an orange muzzle).

When it attacks it fires **a cannonball**: muzzle flash + smoke at the barrel, a heavy ball flies straight at the hero leaving a short smoke trail, then a **cartoon cannon explosion** on the hero.

The textures are used **inside Unity particle systems / sprites**, seen small on a phone (≈ 40–120 px). Each texture must be a **single clean, bold shape** that reads at small size.

**Light maps problem:** levels use bright beige/cream stone and light grass. Pure white/glowy effects vanish on them. Every texture needs a **readable silhouette with a darker outline/rim**, like the game's character art (dark brown/black outline).

## 2. Style rules (all textures)

- Hand-painted stylized 2D cartoon, **matching the chibi character art**: bold shapes, clean dark outline, soft cel shading, no photo-realism, no noisy realistic smoke, no text, no background.
- **PNG, transparent background (RGBA, straight alpha)**, power-of-two size (given per texture), artwork centered with ~8% empty margin.
- Sprite-sheets: equal cells, no gaps or lines between cells, each cell centered, variants slightly different, same overall size.
- "Colored" = paint final colors. "Greyscale" = paint white/grey only (Unity tints it); keep a **darker grey rim (~35–45% grey, not transparent)** so it still outlines on light maps.

## 3. How each texture is used

| Effect | When | Feel |
|---|---|---|
| Cannonball | flying from barrel to hero (~0.2–0.4 s), spins slowly | "heavy iron ball, dangerous" |
| Muzzle flash | 1–2 frames at the barrel when firing | punchy "BOOM" burst |
| Smoke puff | at the barrel after firing, behind the ball as a trail, and after the explosion | chunky cartoon smoke clouds |
| Explosion fireball | on hit | big cartoon blast, orange/yellow fire |

## 4. Deliverables

### 4.1 `nam_cannonball.png` — 256×256, **colored** — priority 1
- A round **iron cannonball**, dark gunmetal (`#2B2F36` → `#4A5260`), strong **dark outline**, one soft rim highlight on the top-left, a small specular dot.
- Optional: very thin hot-orange glow on the back edge (`#FF9A2A`), as if just fired. No flame tail (the trail is separate particles).
- Must read as a ball at 40 px.

### 4.2 `nam_muzzle_flash_2x2.png` — 512×512 (4 cells of 256), **colored**
- Cartoon muzzle-flash star bursts pointing **to the right** (the gun barrel points along +X): a jagged star/cone, white-yellow core `#FFF6C0` → yellow `#FFD23A` → orange `#FF8A1F` → thin red-brown outline `#8A2A10`.
- 4 variants (different spike count/shape), same size.

### 4.3 `nam_smoke_puff_2x2.png` — 512×512 (4 cells of 256), **greyscale**
- Chunky cartoon smoke clouds (3–5 round bumps per puff), soft cel shading: light core, mid grey body, darker grey rim/outline.
- Used both light (muzzle smoke, tinted warm white) and dark (explosion smoke, tinted brown-grey), so keep it greyscale.

### 4.4 `nam_explosion_2x2.png` — 512×512 (4 cells of 256), **colored**
- Cartoon explosion fireball frames: round billowing fire blob, white-yellow core → orange → red, dark red/brown outline; frame 1 small & bright, frame 4 large & breaking up into smoke edges.
- Must not be photo-real; same look as classic mobile cartoon explosions.

## 5. Checklist before sending back
- Transparent background, correct size, correct file names.
- Shapes centered with margin, not touching edges.
- Dark outline visible on a light beige background (test by placing on `#EADBC0`).
