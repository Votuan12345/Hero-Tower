# Brief: VFX textures for the hero's bow "charge" effect

> **Ghi chú cho bạn (user):** đưa nguyên file này + toàn bộ `ref_*.png` trong `docs/superpowers/vfx-briefs/bow_charge/` cho ChatGPT/Codex. Vẽ xong bỏ PNG vào `Assets/_Game/Texture/VFX/Weapon/Bow/` đúng tên file, báo Claude dựng lại 3 prefab tụ lực (`IceAArrowFlash`, `FireAccumulation`, `EnergyAccumulation`) bằng texture mới. Có thể chia lượt theo mục 5.

---

## 1. Context

Same game and same pipeline as the pet texture sets you already made for us. **We loved those**, see `ref_approved_style_reaper.png` and `ref_approved_style_batch2.png`. This set must belong to the **same family**: chunky readable shapes, bright core, clearly darker rim, used in Unity particle systems (many small copies, tinted, rotated, scaled, faded).

The hero shoots with a bow. Right before each shot, an energy ball **charges at the tip of the bow**, then the arrow is released. Today this charge is built from generic soft blobs (`ref_current_textures.png`). In game it reads as **a tiny glowing dot**, so the shot has no build-up and no punch.

We want it to feel like `ref_target_style.png`: a **big, bright, crackling energy orb** with **electric tendrils** whipping out of it. `ref_spine_cung4_atlas.png` is another reference our 2D artist made (wind swirl + crackle + burst). Learn from its shapes, but don't copy it.

The same texture set is used for **3 bow tiers**, tinted in Unity:

| Tier | Tint | Mood |
|---|---|---|
| Bow 1 – Ice | cyan → white | cold, crackling, electric |
| Bow 2 – Fire | orange → red, yellow core | hot, flickering (adds flame tongues, file 6) |
| Bow 3 – Light | gold → white | holy, radiant |

## 2. Style rules (same as before)

1. Transparent PNG, exact power-of-two sizes listed, ~8% padding, nothing touching the borders.
2. **Greyscale** (R=G=B) so we can tint. Value structure: white core → light-grey body → **darker grey rim (8–12% of shape width)** → crisp edge with a short soft falloff. The dark rim matters: the game has light beige floors, and pure white glow vanishes on them.
3. Sprite sheets `_2x2`: 4 variants, one per 256×256 cell, centered, evenly spaced.
4. Preview each file tinted cyan `#5CCBFF`, orange `#F18C31` and gold `#FBBF42`, on light beige `#E8E0C8` **and** dark navy `#2A2E3A`. It must read on both. Please send a preview strip like last time.
5. Bonus (very helpful): a short mock GIF or a 6-frame strip of the whole charge sequence (section 3), so we can match your intent when we assemble it.

`ref_layout_guide.png` has rough sketches (layout and value order only) plus the **in-game timeline**. Make the real art much nicer.

## 3. How the effect plays (what we will build from your textures)

The charge sits on the bow tip. Target size in game: **about 1/3 of the hero's height in diameter** at peak. Today it is only a small dot.

Timeline (see bottom of `ref_layout_guide.png`):

- **Normal shot:** charge starts at 0.40 s, arrow released at 0.83 s, effect gone by 1.07 s. That is **only ~0.45 s of charge**.
- **Burst attack:** charge 0.40 → 0.93 s, then 4 rapid arrows. A second, **bigger charge (×1.4)** from 1.73 → 2.20 s for the final power shot.

Because the window is so short, the effect must **read instantly**:

| Phase | Time | Layers (file numbers from section 4) |
|---|---|---|
| Ignite | first 0.1 s | core (1) pops in at ~60% size, shell (2) spins in |
| Charge | until release | core pulses and grows to 100%; shell rotates fast; streaks (4) are **sucked inward** into the core; bolts (3) snap out randomly 2–4 times (Fire: flame tongues (6) lick around instead) |
| Release | at the arrow release | core collapses into the starburst flash (5), 0.1–0.15 s, then gone. Our existing shockwave ring plays at the same moment. |

## 4. Deliverables

### 4.1 `bowcharge_core.png`: energy orb core (**priority 1**)
- 256×256, greyscale. A **round glowing orb**: hot white center, light body, a crisp darker rim ring, then a soft short outer glow.
- Give the body a little inner structure (faint swirl / plasma veins) so it doesn't look like a flat disc when it is big. Keep it subtle, because Unity will rotate it.

### 4.2 `bowcharge_shell_2x2.png`: crackling energy shell (**priority 1**)
- 512×512, 2×2, greyscale. **Broken rings** drawn around the orb, transparent in the middle:
  1. a ring made of 3–4 curved energy arcs with gaps (spins),
  2. a jagged electric ring (zig-zag outline, like the orb edge in `ref_target_style.png`),
  3. a swirl / vortex ring (2 comma-shaped arcs chasing each other),
  4. a thin double ring with small sparks on it.
- The ring sits at ~75–85% of the cell. All 4 must fit around the same core.

### 4.3 `bowcharge_bolt_2x2.png`: electric tendrils (**priority 2**)
- 512×512, 2×2, greyscale. **Jagged lightning tendrils** starting at the left edge of the cell (that end sits on the orb) and reaching right. 1 main branch + 1–2 small forks, tapering to sharp tips. Bright core line, dark rim.
- 4 different shapes: short / long / curling / forked. They match the whippy tendrils in `ref_target_style.png`.

### 4.4 `bowcharge_streak_2x2.png`: inward suction streaks (**priority 2**)
- 512×512, 2×2, greyscale. **Comet-like streaks**: a small bright head on the right, a tail tapering to the left. Unity will fly them *toward* the core, head first. Variants: thin, thick, double, wavy.

### 4.5 `bowcharge_flash.png`: release starburst (**priority 3**)
- 256×256, greyscale. A **sharp starburst**: 4 long rays + 4 shorter diagonal rays, white center, dark thin outline on the rays. Chunky cartoon, not photographic.

### 4.6 `bowcharge_flametongue_2x2.png`: flame tongues for the Fire tier (**priority 3**)
- 512×512, 2×2, greyscale. Small **curling flame tongues** that will lick out from the orb (base at the bottom of the cell, tip curling up/sideways), 2–3 tips each. Same family as the dragon flames you drew for us, but thinner and whippier.

## 5. Priority order (if you do it in rounds)

1. `bowcharge_core`, `bowcharge_shell_2x2`
2. `bowcharge_bolt_2x2`, `bowcharge_streak_2x2`
3. `bowcharge_flash`, `bowcharge_flametongue_2x2`

(Shockwave ring and tiny sparkles reuse our existing `pet_ring` and `pet_sparkle_2x2`. No new file needed.)

## 6. Checklist

- [ ] Names and sizes exactly as listed, transparent background.
- [ ] All files greyscale (R=G=B).
- [ ] Dark rim on everything; still readable at 48 px.
- [ ] Previewed tinted cyan / orange / gold on `#E8E0C8` and `#2A2E3A`.
- [ ] Same family look as the approved pet sets.
- [ ] (Bonus) mock GIF or 6-frame strip of the charge sequence.

## 7. Reference files

| File | What it shows |
|---|---|
| `ref_target_style.png` | The feeling we want: big crackling orb + electric tendrils |
| `ref_spine_cung4_atlas.png` | Our 2D artist's charge/burst frames (wind swirl, crackles, rings): shape ideas |
| `ref_current_textures.png` | What we use now: generic soft blobs, reads as a tiny dot |
| `ref_layout_guide.png` | Rough value sketches of the 6 files + in-game timeline and size |
| `ref_approved_style_reaper.png`, `ref_approved_style_batch2.png` | Your previous sets we approved: keep the same family |

---

## 8. Ghi chú kỹ thuật cho Claude (khi texture về)

- Prefab cần dựng lại: `Prefabs/Particle/Combat/Player/Bow/Ice/IceAArrowFlash.prefab`, `Fire/FireAccumulation.prefab`, `Light/EnergyAccumulation.prefab`. Giữ tên/GUID để `Weapon_Bow_1..3` không phải đổi ref. Hiện dùng `Glow1`/`Aura16`/`Flare*`/`Gradient17bd2` (Hovl) với shader `VfxParticleBlend`.
- Gắn ở `BowVfxAnchor` (BoneFollower bone `charge_point`, world scale 0.7). Event: delay 0.4, autoDisableAfter 0.53 (đòn A) / 0.667 (đòn B); phát cuối đòn A: delay 1.73, scale 1.4, autoDisableAfter 0.47. `arrow_release` trong `hero.json`: bow_attacks_1 = 0.833; bow_attacks_3 = 0.933 / 1.1 / 1.267 / 1.4 / 2.2.
- Particle phải đạt đỉnh đúng lúc release; nhịp loé (flash) đặt ở cuối vòng đời và tự tắt trong autoDisableAfter.
- Test bằng scene `Scenes/Test/WeaponSpineVfxTest.unity` (bench chạy Weapon_Bow_1 gốc), sau đó Play test trong level.
