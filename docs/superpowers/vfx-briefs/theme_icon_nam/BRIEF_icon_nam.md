# Brief: Mushroom theme icon (round portrait badge)

> **Ghi chú cho bạn (user):** đưa nguyên file này cùng các ảnh `ref_*.png` trong thư mục này cho ChatGPT. Vẽ xong thì lưu ảnh vào `Assets/_Game/Sprites/UI/Ingame/icon_nam_raw.png` (giữ ảnh gốc độ phân giải cao), rồi báo mình. Mình sẽ cắt, resize về đúng 116×124 thành `icon_nam.png` giống 3 icon cũ và gắn vào `Theme_Nam`.

---

## 1. What this is for

Mobile casual game (Unity 2D, portrait, chibi stylized art). Each enemy faction ("theme") has a small **round portrait badge** shown in the level progress bar (current theme / next theme). Three exist already: Goblin, Demon, Skeleton (see `ref_style_existing_icons.png`, upscaled 4×, and the original files `ref_icon_*_original_116x124.png`).

We need the **fourth badge, for the Mushroom faction**, which must look like **the same set**: same frame, same background, same framing of the character, same rendering style.

## 2. The character

`ref_nam_lv1.png` = the Mushroom grunt (in-game render). Keep its design:
- Chibi **yellow-green goblin** face, pointy ears, angry **red eyes**, open mouth with small fangs, pink blush spot on the cheek.
- Big glossy **red mushroom cap** with large **cream/off-white spots** and a **purple-violet underside (gills)**. The cap is the faction's signature, so it must be clearly visible.
- Brown leather straps on the chest, a wooden club in one hand (optional in the icon; only a hint of it at the lower edge, like the goblin's shield and the demon's shoulder pad).

`ref_nam_boss.png` is the Mushroom boss, for color/mood only. **Do not draw the boss.**

(Ignore the green ring at the feet of the render: it is an in-game shadow, not part of the character.)

## 3. What to paint (match the existing badges exactly)

**Frame:**
- Circle badge. **Thick white-to-pale-lavender ring** (`#FFFFFF` → `#D8D8EC`, slightly darker at the bottom), with a **thin black outer outline** (`#000000`, ~2% of the width).
- **Inner disc background = flat vivid purple** `#8E3FD0` → slightly lighter `#A24BE0` toward the top, same as the other three.
- A **soft dark drop shadow under the badge** (offset down, transparent black ~25–40% alpha), like the existing ones. That is why the canvas is taller than it is wide.

**Character framing (copy how the goblin/demon/skeleton are placed):**
- **Head-and-shoulders bust**, turned **3/4 toward the viewer's left**, looking slightly left and down, angry/aggressive expression.
- The face sits a little **right of center**, the shoulder/weapon fills the **lower-left**.
- The character is **clipped by the inner disc**, except the **top of the mushroom cap may slightly overlap the ring at the top**, the way the skeleton's horn does. Do not let anything go past the black outline.
- The face (eyes + mouth) must stay readable when the whole badge is only **~60 px wide** on a phone: big eyes, bold shapes.

**Rendering style:**
- Same as the existing icons: clean bold cartoon, cel shading with soft gradients, glossy highlights, **dark outline around the character**, high saturation.
- The red cap must contrast with the purple background: give it a dark outline and a bright glossy highlight.

**Format:**
- PNG, **transparent background** outside the badge + shadow (RGBA).
- Canvas aspect **116 : 124** (width : height), at least **464 × 496** (4×). Bigger is fine; we downscale.
- The badge ring touches the left/right/top canvas edges like the originals; the shadow takes the bottom ~6%.
- No text, no extra effects, no sparkles around the badge.

## 4. Checklist before sending back
- Looks like a 4th member of `ref_style_existing_icons.png` when placed beside them (same ring, same purple, same shadow, same bust framing).
- Red-spotted mushroom cap + green goblin face clearly readable at 60 px.
- Transparent background, aspect 116:124, ≥ 464×496.
