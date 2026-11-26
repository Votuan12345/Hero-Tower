# Brief: background for the Mushroom theme (Theme 4)

> **Ghi chú cho bạn (user):** đưa nguyên file này cùng các ảnh `ref_*.png` trong thư mục này cho ChatGPT. Vẽ xong lưu vào `Assets/_Game/Sprites/Map/Bg/Bg_Theme4.png` rồi báo mình. Mình sẽ:
> - chỉnh import giống `Bg_Theme1–3`;
> - tạo `BackgroundTheme4.prefab` và gắn vào entry Map4 của `MapTypeVisualConfig` (hiện đang mượn background Map1);
> - đặt `backgroundColor` của Map4 khớp màu đáy ảnh.
>
> Nếu ChatGPT không xuất đúng 1536×1024, cứ gửi ảnh cùng tỉ lệ 3:2, mình resize.

---

## 1. What this is for

Mobile casual tower-climbing game (Unity 2D, chibi stylized art). Each level is an **isometric floating island** of rock and stone floors in the middle of the screen. Behind it there is one big **static background painting**. The camera pans and zooms over the island, so the background is seen mostly as a soft, atmospheric backdrop.

There are 3 themes already (see `ref_existing_bg_all.png`, also `ref_existing_bg_theme1..3.png`):
1. **Theme 1:** bright blue sky with white cumulus clouds.
2. **Theme 2 (Demon):** dusky purple sky with silhouettes of ruined towers and floating rocks.
3. **Theme 3 (Skeleton):** teal cavern with hanging stalactite silhouettes.

They all share **one layout** (see `ref_layout_guide.png`):
- **Top ~40%:** the theme's identity, shown as soft painted silhouettes (clouds, ruins, stalactites). Medium detail, low contrast, slightly darker than the rest.
- **Middle:** the details dissolve into mist or haze.
- **Bottom ~40%:** a **smooth, almost flat gradient** with **no objects**. The game fills the area outside the picture with one solid color that matches this bottom color, so it must blend seamlessly.

## 2. Theme 4 = Mushroom forest

The new world is a **giant mushroom forest**:
- The terrain (`ref_theme4_terrain_a.png`, `ref_theme4_terrain_b.png`) is **violet-purple rock cliffs** with **lime-yellow moss** dripping down, plus brown-red brick floors.
- The enemies are goblins wearing **red mushroom caps with cream spots** (`ref_mushroom_enemy.png`).

**What to paint:** a **misty, spore-filled mushroom forest sky**.
- **Top ~40%:** silhouettes of **huge mushroom caps and stems** (very tall, like trees seen from below or far away), some **floating mushroom islands**, and **hanging vines or moss strands**.
  - Soft painted look, same brush style as Theme 2/3: atmospheric, **no hard outlines**, low contrast.
  - Silhouettes in a **darker moss-olive** with a few subtle muted red-pink caps (desaturated, not bright red).
- **Floating spores:** a scattering of **small softly glowing spore dots** (pale yellow-green), denser near the top and thinning out toward the middle. Keep them small and few so they don't look like noise.
- **Middle:** everything fades into a **yellow-green spore mist**.
- **Bottom ~40%:** smooth gradient ending in a **flat `#9DB27A`** (soft sage green) across the last ~20% of the height. **No objects at all.**

**Why green:** Theme 2 is already purple, Theme 3 teal, Theme 1 blue. The Theme 4 rock is **purple**, so a **sage / olive-green** background gives it the strongest contrast (complementary colors) while staying calm.

## 3. Palette

| Zone | Color |
|---|---|
| Top silhouettes (darkest) | `#2F3B22` to `#46583A` (moss olive) |
| Muted mushroom caps in the silhouettes | `#8A4F55` (dusty red, low saturation) |
| Upper sky between silhouettes | `#5F7A47` |
| Mist (middle) | `#8CA56C` |
| **Bottom (flat, must match exactly)** | **`#9DB27A`** |
| Spores | `#E8F3A0` soft glow, small |

**Readability rules:**
- The background must stay **calmer and less saturated than the terrain**: no bright highlights, no strong contrast, nothing that competes with the island or the characters.
- Do not use purple or violet anywhere. The rock is purple and must stand out against the background.

## 4. Format

- **1536 × 1024 px** PNG, **opaque** (no transparency), landscape. Same size as the existing backgrounds.
- No text, no characters, no UI, no isometric ground or rock platform. The island is drawn by the game.
- No vignette, no border. Edges must not have dark frames (the game scales the picture up a lot).
- Painted, stylized and soft, matching `ref_existing_bg_theme2.png` / `ref_existing_bg_theme3.png`. No photorealism.

## 5. Checklist before sending back

- Top reads clearly as a **giant mushroom forest** (cap shapes recognizable) but stays soft and in the background.
- Middle fades to spore mist; bottom 40% has no objects and ends in a flat `#9DB27A`.
- Places the purple terrain from `ref_theme4_terrain_*.png` on top in your head: the rock must stand out clearly.
- 1536×1024, opaque PNG, named `Bg_Theme4.png`.
