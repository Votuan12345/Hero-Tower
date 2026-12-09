# Brief: Shadow Prince — scythe overhead slash (attack A), 12-frame flipbook

> **Ghi chú cho bạn (user):**
> - Đưa file này cùng 4 ảnh `ref_*.png` và `scythe_a_placeholder_ingame.png` cho ChatGPT.
> - Ảnh trả về phải **đúng 1446×1087, lưới 4 cột × 3 hàng** (giống ảnh Chrono).
> - Lưu đè vào `Assets/_Game/Model_Spine/Character/Shadow Prince/Particle Systems/Scythe/shadow_scythe_slash.png`. Prefab `Shadow_ScytheSlashA` tự nhận ảnh mới, vị trí và nhịp giữ nguyên.
> - Nếu cần chỉnh thì chạy lại `docs/superpowers/scripts/shadow_scythe_a_build.cs` (script không ghi đè ảnh đã có).
> - Ảnh trả về khác lưới / cỡ thì báo mình cắt lại.

## 1. What this is for

Mobile casual game (Unity 2D, chibi stylized art). The hero **Shadow Prince** has a jack-o'-lantern head, a purple-and-gold robe, a flame-orange cape and a big **scythe** (`ref_hero_icon.png`, `ref_scythe.png`).

Attack A: he swings the scythe from **behind his back, over his head, and slams it down into the ground in front of him** (`ref_scythe_attack1_frames.png`, bottom row). The impact is one fast heavy hit.

This flipbook is the **slash trail** of that swing.

## 2. Layout: copy the Chrono flipbook exactly

`ref_chrono_slash_flipbook_layout.png` is the slash we use for another hero. It works well in game: **keep its layout, frame count, arc position and timing**, only redraw the look.

- **12 frames**, 4 columns × 3 rows, **1446×1087 px total**, read left→right, top→bottom.
- In every cell the arc keeps the **same placement** as the Chrono frames:
  - starts thin at the upper-left;
  - sweeps over the top;
  - comes down on the **right side** to a thin **ground line** at the bottom of the cell.
- Do not move the arc around between cells.
- Timing (the game plays 12 frames in 0.4 s):
  - frames 1–2: the crescent grows from the upper-left;
  - frames 3–4: full crescent hits the ground, brightest;
  - frames 5–9: the crescent thins and fades from the top;
  - frames 10–12: only a thin sliver at the ground remains, then gone.
- `scythe_a_placeholder_ingame.png` shows how it sits on the hero now (we simply recolored the Chrono frames purple). **The shape and size are right; the look is what we want to change.**

## 3. Look: make it a scythe of a pumpkin dark prince, not a sword

- **Crescent body:** a **wide crescent like a scythe blade**, thicker in the middle and sharp at both ends. Sharper and more hooked than the Chrono wave.
- **Colors** (match his tornado VFX, `ref_tornado_palette.png`):
  - inner edge hot white-gold `#FFF2C0` → gold `#FFB040`;
  - body violet `#9B30E8`;
  - outer edge deep purple `#3A0A70`.
  - The leading (outer) edge is the brightest line.
- **Identity details:**
  - a few **small ghostly wisps / soul flames** peel off the trailing edge (replacing Chrono's little blue feathers);
  - tiny orange ember sparks.
  - Keep them small.
- **Ground hit (frames 3–6):** a short bright purple-gold flash line on the ground where the blade lands, with 2–3 small purple flame licks rising. Keep it low and flat.
- Hand-painted cartoon VFX, bold clean shapes, soft cel shading, like the Chrono frames.
- **Pure black background**, like the Chrono file. The game shader turns black into transparency, so dark purple must stay clearly brighter than black (no near-black outlines).
- No text, no character, no photo-realism.

## 4. Checklist before sending back

- 1446×1087, 4×3 grid, 12 frames, same arc placement in every cell as the Chrono reference.
- Purple / gold scythe crescent, ghost wisps, ground flash on frames 3–6.
- Reads at small size: on a phone the whole arc is ~250–350 px tall.
