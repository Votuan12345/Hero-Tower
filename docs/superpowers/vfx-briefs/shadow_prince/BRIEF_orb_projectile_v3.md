# Brief v3: Shadow Prince — magic orb + impact, BRIGHT purple + pumpkin orange (thay v2)

> **Ghi chú cho bạn (user):**
> - Bản này thay `BRIEF_orb_projectile_v2.md`. Cùng 4 file, cùng tên, cùng layout; chỉ đổi sang bảng màu A (tím sáng + cam vàng bí ngô).
> - Đưa cho Codex file này kèm:
>   - `palette_options.png` (hàng 3–4 = hướng màu đã chọn, bản mock đổi màu thô);
>   - `ref_hero_icon.png`, `ref_book.png`;
>   - 4 texture v2 hiện tại (để giữ hình dáng): `Assets/_Game/Texture/VFX/Hero/ShadowPrince/shadow_orb_core.png`, `shadow_orb_wisps.png`, `shadow_orb_trail_2x2.png`, `shadow_orb_impact_star.png`.
> - Bản ChatGPT v2 đã sao lưu ở `docs/superpowers/vfx-briefs/shadow_prince/tex_v2_backup/`.
> - Vẽ xong **ghi đè** đúng 4 file trong `Assets/_Game/Texture/VFX/Hero/ShadowPrince/`, rồi báo mình. Mình chạy lại `shadow_orb_projectile_arcane.cs` là xong.

## 1. What this is for

Mobile casual game (Unity 2D, portrait, chibi hand-painted). Hero **Shadow Prince**: a glowing jack-o'-lantern head, vivid purple outfit with gold trim, a purple spell book with a pumpkin emblem (`ref_hero_icon.png`, `ref_book.png`).

His ranged attack shoots a **magic orb from the book**:
- the orb flies straight to the enemy in ~0.35 s with a smoky trail;
- it then bursts as a sphere at the enemy's chest.

The previous textures had the right shapes but read **too dark** in game. Repaint the same 4 textures in a **brighter, higher-contrast** palette that matches the hero: purple magic charged with pumpkin fire.

**Palette (from the hero):**

| Role | Color |
|---|---|
| main | vivid purple `#B04BFF` |
| mid | purple `#7A22D6` |
| outline only (thin) | ink-purple `#2A0A52` |
| fire accent | pumpkin orange `#FF9A2E` |
| hottest center | pale gold `#FFF2B0` |

- Overall **~60% purple, ~30% orange / gold, ~10% outline**.
- Bright enough to glow on a dark navy map (`#2A2E3A`) and still pop on a beige map (`#E8E0C8`).
- **Avoid pink / magenta** (an enemy uses it) and avoid large dark areas.

## 2. Textures (PNG, transparent background, straight alpha, colored, same size and layout as v2)

### `shadow_orb_core.png`, 256×256
- Round orb, vivid purple swirling vortex (spiral arms, counter-clockwise);
- **glowing orange-gold fire streaks** running along 2–3 spiral arms;
- pale-gold hot center;
- lavender rim light upper-left;
- thin ink-purple outline.
- Fills ~75%, centered. Must look good while spinning.

### `shadow_orb_wisps.png`, 256×256
- Ring of **4 crescent ghost-flame wisps** (pinwheel, counter-clockwise): purple bodies with **orange-gold flaming tips**.
- Center ~55% empty.

### `shadow_orb_trail_2x2.png`, 512×512 (4 variants, one per 256×256 cell)
- Bright purple smoke puffs, lighter than before (no near-black body);
- a few **orange ember sparks / flame licks** on the edges;
- fading to transparent at the edges.
- They overlap into one continuous trail.

### `shadow_orb_impact_star.png`, 512×512
- 8–10 point jagged energy star:
  - vivid purple outer points;
  - **orange → pale-gold blazing center**;
  - thin ink-purple outline;
  - a few purple and orange droplets around.
- ~85% of the canvas. Bold solid shapes; it scales up and dissolves in game.

## 3. Style

- Hand-painted cartoon magic, bold clean shapes, soft cel shading, same look as the hero art.
- No text, no background, no glow haze (the game adds glow), no photo-realism.

## 4. Size in game

- Orb ~150–200 px on a phone, trail ~3–4 orb lengths, burst ~250 px.
- Prefer big readable shapes over fine detail.
