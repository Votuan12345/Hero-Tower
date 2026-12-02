# Brief v2: Chrono Knight overhead chop — slash material + 2.5D ground crack

> **Ghi chú cho bạn (user):** đưa file này + các `ref_*.png` trong `docs/superpowers/vfx-briefs/chrono_knight/` cho ChatGPT. Yêu cầu **chỉ vẽ PNG nền trong suốt**, không sửa project. Giao vào `Assets/_Game/Texture/VFX/Hero/ChronoKnight/` đúng tên file, báo Claude dựng lại. Thứ tự ưu tiên ở mục 5.

---

## 1. Context

Thank you for the first Chrono set, the style is right. This is round 2 for the **same attack** (hero leaps, then drives the sword down into the ground). Same rules as before: crisp cartoon, bright core + darker rim, readable on light **and** dark floors, Chrono palette (see section 4).

Two things are still weak in game:

1. **The slash arc** still looks like our default hero's slash, because it uses the same two generic textures: `ref_current_slash_mask.png` (a soft smoke blob used as the alpha mask) and `ref_current_slash_emission.png` (glowing crater veins used as the color). Result: soft, smoky, organic edges. We need **Chrono's own material**: sharp, clean energy with a mechanical / time feel.
2. **The ground impact.** Our game is **2D drawn as fake 3D**: the floor is seen from above at roughly 35–40° (see `ref_ingame_floor.png`: stone floor tiles drawn in perspective). Anything lying on the floor must be drawn **flattened in that perspective** (a circle on the floor becomes an ellipse about 2 : 1). Our current impact (upright spikes) does not sit on the floor, so it looks pasted on.

Style target: `ref_style_video_slash.png` and `ref_style_video_slam.png` (a red heavy-slash effect our team likes). Note how the slash is a **solid, sharp-edged band** that is white-hot for a moment and then cools to a deep saturated color, and how the slam leaves **cracks, rubble and low dust on the floor**.

## 2. How the slash material works (important for 2.1 and 2.2)

The slash is a **ring-shaped mesh**. Unity maps a texture onto it as a **long horizontal strip**:

- Texture **X (left → right) runs along the arc**, from the tail of the swing to the leading edge. The texture **must tile horizontally** (left edge continues seamlessly into right edge), because the shader scrolls it along the arc.
- Texture **Y runs across the thickness of the arc**: **top = outer edge** (the cutting edge, sharpest and brightest), **bottom = inner edge** (softer, breaks apart).
- A noise texture then dissolves the band from the tail, so the band fades with a ragged edge. You don't need to draw the fading.

## 3. Deliverables

### 3.1 `chrono_slash_mask.png`: slash alpha mask (**priority 1, GREY**)
- 1024×256, **tileable horizontally**, R=G=B (white = opaque, black = transparent; the alpha channel can be fully opaque, we read the grey value).
- Replaces the smoky blob. Draw **long, crisp horizontal blade strokes**: a thick solid band along the **top 40%** (the cutting edge, clean sharp top edge), then 3–5 thinner parallel strokes below it that end in **sharp tapered tips** (like the trailing streaks of a fast cut). Bottom 15% mostly empty.
- Edges must be **crisp** (2–4 px soft falloff), no smoke, no blur, no noise texture.

### 3.2 `chrono_slash_emission.png`: slash color (**priority 1, COLOR**)
- 1024×256, **tileable horizontally**, same layout as 3.1 (top = cutting edge).
- Fully opaque image (no transparency needed; the mask cuts the shape). Background color = deep cobalt `#14307E`.
- Content, from top to bottom: a **white-cyan hot edge line** (`#F2FFFF` → `#5FE8FF`) along the top; under it a band of **cyan energy filaments** running horizontally, with a **row of small bright tick marks** (clock motif, evenly spaced, every ~64 px) just under the edge; lower part **deep blue** with a few faint **hexagon cell outlines** and thin parallel circuit lines.
- Bold and readable when shrunk: the screen-space thickness of the slash is only ~60–90 px.

### 3.3 `chrono_ground_crack.png`: floor crack decal (**priority 1, COLOR**)
- 1024×512, transparent background, drawn **in the floor perspective** (ellipse about 2 : 1, as if a round crater were seen from our camera).
- A **shallow impact dent** in the center (slightly darker, a few broken tile edges lifted), **cracks radiating outward**, longer to the left and right than up and down (perspective). Crack lines dark charcoal-blue `#1A2238` with a thin lighter rim on one side (bevel). No glow in this file.
- The cracks must **look carved into a stone floor** like `ref_ingame_floor.png` (warm grey-brown stone), but the file itself only contains the crack/dent, not the floor.
- Center of the impact at the exact image center.

### 3.4 `chrono_ground_crack_glow.png`: crack glow layer (**priority 1, GREY**)
- 1024×512, **exactly the same crack layout as 3.3**, but only the **energy glowing inside the cracks**: bright white core lines with a soft falloff of 6–10 px. Black/transparent elsewhere. We tint it cyan and fade it out over 0.5 s, leaving the dark cracks behind.

### 3.5 `chrono_debris_2x2.png`: floor rubble (**priority 2, COLOR**)
- 512×512, 2×2 (one chunk per 256 cell): **broken floor stone chunks** in the warm grey-brown of the map floor (`#8C7A6A` light face, `#5E4E44` mid, `#2E2622` dark side and outline), each with a **thin cyan glowing broken edge** on one side. Variants: big flat slab / wedge / small pebble pair / thin shard.

### 3.6 `chrono_ground_arc_2x2.png`: crawling ground sparks (**priority 2, COLOR**)
- 512×512, 2×2: **small electric arcs lying flat on the floor** (flattened in perspective, wider than tall), jagged, white core, cyan body, dark blue rim. Used crawling along the cracks for ~0.3 s.

### 3.7 `chrono_dust_2x2.png`: low floor dust (**priority 3, COLOR**, optional)
- 512×512, 2×2: **cartoon dust puffs, wide and low** (rolling along the floor), cool grey-blue (`#C2CCDA` top, `#7D8AA0` shadow, outline `#3E4658`), round lobes, crisp outline. We use them in an expanding ring around the impact.

## 4. Palette (same as round 1)

| Use | Hex |
|---|---|
| Energy core → mid → rim | `#F2FFFF` → `#5FE8FF` → `#1C8FE0` |
| Deep accent | `#2A4BD8` → `#14307E` → `#22186B` |
| Gold accent (sparingly) | `#FFD25A` → `#E39A1E` |
| Outline | `#141A4A` |

Preview every file on beige `#C8B49C` (close to our floor) **and** navy `#2A2E3A`, please send a preview strip. For 3.1 and 3.2 please also show **3 copies side by side** to prove the horizontal tiling is seamless.

## 5. Priority

1. `chrono_slash_mask`, `chrono_slash_emission`, `chrono_ground_crack`, `chrono_ground_crack_glow`
2. `chrono_debris_2x2`, `chrono_ground_arc_2x2`
3. `chrono_dust_2x2` (optional)
