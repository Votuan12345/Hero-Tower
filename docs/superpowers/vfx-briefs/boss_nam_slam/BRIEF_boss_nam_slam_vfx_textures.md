# Brief: VFX textures for the Mushroom Boss "jump & slam" attack

> **Ghi chú cho bạn (user):** đưa nguyên file này + toàn bộ `ref_*.png` trong `docs/superpowers/vfx-briefs/boss_nam_slam/` cho ChatGPT. Yêu cầu họ **chỉ vẽ texture PNG nền trong suốt** (không sửa prefab/code trong project). Vẽ xong bỏ PNG vào `Assets/_Game/Texture/VFX/Enemy/Nam/` đúng tên file, báo Claude dựng lại `Boss Jump - Nam` và `Boss Slam - Nam`. Có thể chia lượt theo mục 5.

---

## 1. Context

Same game and same pipeline as the texture sets you already made for us (pets, Nấm enemies). **We loved the pet sets**, see `ref_approved_style_reaper.png` and `ref_approved_style_batch2.png`. This set must belong to the **same family**: chunky cartoon shapes, bright core, clearly darker rim. They are used in Unity particle systems (many copies, rotated, scaled, faded).

The boss is the **Mushroom Boss** (`ref_boss_nam_atlas.png`): a big angry goblin face under a red, yellow-spotted mushroom cap, with a body of twisting maroon-purple roots streaked toxic lime-green, and small mushrooms growing out of him.

His attack (`ref_boss_attack_storyboard.png`):
1. He crouches, then **leaps high**: a burst of light and dust from the ground.
2. He **slams down**: big toxic-green impact, purple rock chunks fly, pink spore smoke rolls out, the camera shakes.
3. A thorny root whips across the ground at the hero (that part already exists; it is only optional here, see 4.6).

Our 2D artist made frame-by-frame mock-ups of exactly the look we want: `ref_impact_sequence.png` (the slam) and `ref_elements_sheet.png` (the separate pieces). **We can't use those sheets directly**: they are painted on black with no transparency, and they are baked animations. So we need **the same look redrawn as separate, transparent particle textures**.

> Important lesson from earlier: our team rejected textures that looked "fake / photographic / soft airbrush". Keep these **crisp cartoon**: flat-ish shading, bold shapes, a dark outline or darker rim on every piece, glow only around bright energy parts.

## 2. Style rules

1. **Transparent PNG**, exact power-of-two sizes listed, ~8% padding, nothing touching the borders.
2. Each file is marked **COLOR** (painted in final colors, we use it untinted) or **GREY** (R=G=B, we tint it in Unity).
3. Value structure for GREY files: white core → light-grey body → **darker grey rim (8–12% of shape width)** → crisp edge with a short soft falloff.
4. Sprite sheets `_2x2`: 4 variants, one per 256×256 cell, centered, evenly spaced.
5. Palette (from the boss art):

| Use | Hex |
|---|---|
| Toxic lime glow (core → edge) | `#F4FF9A` → `#B7E02A` → `#4E8A12` |
| Spore smoke pink / mauve | `#F4C6DA` → `#C98BB0` → `#7A4A6E` (shadow) |
| Rock purple | `#B07AA8` light face, `#6E3E66` mid, `#3A1E38` dark side / outline |
| Leaf green | `#C8F05A` → `#6DB52A`, outline `#2F5A12` |
| Outline (all COLOR files) | `#2A1428` |

6. Preview every file on light beige `#E8E0C8` **and** dark navy `#2A2E3A`. GREY files should also be shown tinted lime `#B7E02A`. It must read on both backgrounds (our map floors are light). Please send a preview strip like last time.

## 3. How the effect plays (what we will build from your textures)

The boss is large: about 7–8 world units wide on screen, and the hero is ~4.8 tall. Timeline of the boss attack animation (2.03 s total):

| Time | Moment | Layers we will build (file numbers from section 4) |
|---|---|---|
| 0.30 s | **Take-off** | ground burst (3) small, ground ring (4) small, smoke puffs (1) sideways, a few rocks (2) |
| 0.30 → 1.03 s | in the air | a few leaves (5) and spores drift down |
| **1.167 s** | **Landing, the big moment** (camera shake) | big spiky burst (3) at the feet, ground ring (4) expanding wide, **8–14 rock chunks (2)** flying up and out then falling, **pink smoke (1) rolling outward** low along the ground, leaves (5) spinning out |
| 1.17 → 1.9 s | settle | smoke keeps rolling and fades, rocks bounce once and fade |
| 1.567 s | root lash (optional 4.6) | green swirl energy along the root |

## 4. Deliverables

### 4.1 `bossnam_smoke_2x2.png`: spore smoke puffs (**priority 1, COLOR**)
- 512×512, 2×2. **Cartoon cumulus smoke** in the pink / mauve palette, like the top two rows of `ref_elements_sheet.png`: 3–5 round lobes, light pink top-left, mauve shadow bottom-right, dark outline.
- Variants: big round puff / wide flat rolling puff (for low ground smoke) / tall puff / small cluster of 3 little puffs.
- Inside a puff, keep alpha fully opaque, then a clean outline edge. Unity will fade it.

### 4.2 `bossnam_rock_2x2.png`: purple rock chunks (**priority 1, COLOR**)
- 512×512, 2×2. **Faceted crystal-like rock chunks** like row 3 of `ref_elements_sheet.png`: 2–3 visible faces (light / mid / dark purple), dark outline, one small highlight.
- Variants: big chunk / medium wedge / flat shard / small pebble pair.

### 4.3 `bossnam_burst.png`: spiky impact burst (**priority 1, GREY**)
- 512×512. The **upward spiky explosion** at the landing point, like the bright center of `ref_impact_sequence.png` frames 1–4: a fan of sharp spikes, tallest in the middle, opening upward from a flat base (we see it from the side, slightly above). White-hot core at the base.
- Base sits at ~30% from the bottom of the image (the burst is mostly above ground).

### 4.4 `bossnam_groundring.png`: ground shock ring (**priority 2, GREY**)
- 512×256. A **flat ellipse ring on the ground** (about 2.5 : 1 width : height, seen from our isometric camera), like the glowing ring in `ref_impact_sequence.png` frames 5–9. Thick bright front edge, thinner back edge, a few short broken arc pieces, crisp rim. Transparent center.

### 4.5 `bossnam_leaf_2x2.png`: leaves + spore (**priority 2, COLOR**)
- 512×512, 2×2. From rows 4–5 of `ref_elements_sheet.png`: (1) a broad leaf, (2) a thin curved blade leaf, (3) a small glowing lime spore orb (bright center, darker green rim), (4) a short curved lime energy shard.

### 4.6 `bossnam_swirl_2x2.png`: root energy swirl (**priority 3, GREY**, optional)
- 512×512, 2×2. **Curved energy arcs** like the swirls wrapping the spike in `ref_root_energy.png`: crescent / comma shapes, thick in the middle, sharp tips. Variants: single crescent, double chasing arcs, broken arc, thin fast streak. Used along the root lash and around the slam.

## 5. Priority order (if you do it in rounds)

1. `bossnam_smoke_2x2`, `bossnam_rock_2x2`, `bossnam_burst`
2. `bossnam_groundring`, `bossnam_leaf_2x2`
3. `bossnam_swirl_2x2` (optional)

(Tiny sparkles and generic flashes reuse our existing `pet_sparkle_2x2` / `pet_star`. No new file needed.)

## 6. Checklist

- [ ] Names and sizes exactly as listed, **transparent background** (no black background!).
- [ ] COLOR files in the palette of section 2; GREY files really greyscale.
- [ ] Dark outline / rim on everything; still readable at 48 px.
- [ ] Previewed on `#E8E0C8` and `#2A2E3A` (GREY ones also tinted lime).
- [ ] Crisp cartoon, same family as the approved pet sets, not airbrushed / photographic.

## 7. Reference files

| File | What it shows |
|---|---|
| `ref_boss_nam_atlas.png` | The boss art: palette and shapes to match |
| `ref_boss_attack_storyboard.png` | The whole attack: take-off, air, slam |
| `ref_impact_sequence.png` | Our 2D artist's slam mock-up (on black, not usable directly): the look we want |
| `ref_elements_sheet.png` | The separate pieces from that mock-up: smoke, rocks, leaves, spores |
| `ref_root_energy.png` | Green spike + swirl energy (reference for 4.3 and 4.6) |
| `ref_approved_style_reaper.png`, `ref_approved_style_batch2.png` | Your previous sets we approved: keep the same family |

---

## 8. Ghi chú kỹ thuật cho Claude (khi texture về)

- Dựng lại `Prefabs/Particle/Combat/Nam/Boss Jump - Nam` (delay 0.3) và `Boss Slam - Nam` (delay 1.167, cùng lúc event `quai_nho` + rung camera `BossSmash`). Giữ tên/GUID để `Boss_Nam` và `Enemy_Nam_Weakened Boss` (`attackVFXs`) không phải đổi ref. Hiện Slam dùng chớp vàng, đá nâu, tia lửa cam (chung chung) → đổi sang tông Nấm: nổ xanh độc, đá tím, khói bào tử hồng.
- ⚠ `bossnam_vfx_build.cs` chạy lại sẽ ghi đè chỉnh tay (và phải chạy tiếp `bossnam_hit_split.cs`) → dựng bằng script mới, không chạy lại script cũ.
- Material copy từ `M_nam_*` (Texture/VFX/Enemy/Nam). Mọi particle để sorting layer `VFX`. Ưu tiên kiểu CFXR (2D), không dùng ETFX.
- Root Lash (`Boss Root Lash - Nam`, 1.567) và hit (`Boss Root Hit - Nam`, 1.6) chỉ đổi nếu có `bossnam_swirl_2x2` và user muốn.
- Test trong `EnemyAttackPreview` (Play) → rồi level thật có Boss Nấm (tra LevelDatabase tìm level dùng `Boss_Nam`).
