# Feature Chat Summary 17 — Chrono Knight: trạng thái gọn để chat sau làm tiếp

Session 2026-12-01 → 02, nhánh `relic-system`. **Đọc file này trước.** Chi tiết lịch sử từng lần thử ở `FeatureChat_Summary_16.md` (dài, nhiều bản đã bỏ). Khung hero: `FeatureChat_Summary_5.md`. Spec: `specs/2026-12-01-chrono-knight-skin.md`. Thiết kế: sheet `Hero` trong `Hero Tower/Count and Conquer_Hero Power-Weup.xlsx`.

Nguyên tắc: `C:\Users\VoTuan\.claude\principles\code-architecture-principles.md`. User tự commit (đã commit một phần giữa chừng — xem `git status`).

## 1. Luật user đã chốt

- Chrono **không chia nấc**: 1 kiếm, 1 súng, 1 giáp, 1 màu. Không chia data/VFX theo tier (áp dụng cho skin cao cấp sau này nếu user không nói khác).
- Súng thay cung: đánh thường luân phiên A = `anim_vk_moi/ban_sung1`, B = `ban_sung2`; bẫy = đòn **Trap** (copy A); Boss = `ban_sung3`.
- Có giáp = `clothes/skin_swing` (cánh) → di chuyển = bay (`anim_vk_moi/fly`), tới nơi hạ xuống đánh; nhặt giáp chạy `anim_vk_moi/xoe_canh`. Normal = `clothes/skin_giap`.
- Event bắn súng `stard_gun` (ghi đè theo prefab).
- VFX làm **từng cái một**: đấm → kiếm → súng (→ cánh). User duyệt bằng Play test; mình gửi ảnh test (nền màu sàn + nền tối, cả hướng lật phải) trước.
- Texture riêng: viết brief tiếng Anh cho ChatGPT Plus (user đưa), giao vào `Assets/_Game/Texture/VFX/Hero/ChronoKnight/`.

## 2. Code (đã/ chưa commit — xem git)

| File | Thay đổi |
|---|---|
| `PlayerSpineAnimator` | `releaseEventName` (mặc định `arrow_release`) + `ReleaseEventName`; `NextArrowEventName` theo nó |
| `PlayerAttackPipeline` | `CountArrowReleases` đếm theo `ReleaseEventName` |
| `WeaponDataSO` | `AttackVariant.Trap` + `attackTrap` (trống → B → A), nút Copy/Paste Trap, SetFeelType gồm Trap |
| `BowTrapInteraction` | bắn bẫy ép `AttackVariant.Trap` |
| `PlayerSpineAnimator.GetDefaultAttackAnim` | Trap coi như B |
| `WeaponSpineVfxBench` | xoay vòng theo số giá trị enum |
| `Gameplay/Hero/SpineAnimationActiveObjects.cs` (mới) | bật nhóm object khi anim track 0 nằm trong danh sách (lửa cánh khi bay) |
| `CombatFeelPresetDatabaseSO` | `CombatFeelSequenceType.HeavySlam` (cuối enum) — **chưa commit** |
| Test `WeaponAttackFallbackTests` | +3 test Trap |

EditMode 941/946 (5 fail GraphToMap có sẵn).

## 3. Data / asset hiện hành

- Prefab `Prefabs/Character/Heroes/Hero_ChronoKnight.prefab` (Addressable `Hero_Models`): `releaseEventName = stard_gun`, `arrowLaunchPoint` + `HeroModelView.bowVfxAnchor` = `GunMuzzle/Tip` (BoneFollower `bone2`, Tip x=3.63 đầu nòng), `WingVfx_Front/Back` (bone `swing`/`swing2`, phan_luc_canh + phan_luc_canh2) bật qua `SpineAnimationActiveObjects` khi `anim_vk_moi/fly`.
- `Data/Configs/Hero/ChronoKnight/`: `Hero_ChronoKnight` (id `Chrono_knight`, 3.99, God trống, locomotion Armor → fly), `Weapon_Unarmed_Chrono`, `Weapon_Sword_Chrono`, `Weapon_Gun_Chrono`, `Skin_Original_Chrono`, `Skin_Armor_Chrono`. Cả 3 nấc item map trỏ về 1 asset.
- `HeroDatabase` có Chrono. SkeletonData Chrono: mix `fly → *` 0.3s.
- `CombatFeel_Player.specialPresets` có **HeavySlam**: shake Skill (0.22s; BossSmash 0.5s quá nặng cho đòn A lặp), hit-stop 0.1, knockback 0.4/0.1, death Crush.

## 4. VFX — trạng thái

| Phần | Trạng thái |
|---|---|
| **Đấm** (`Weapon_Unarmed_Chrono`) | ✅ Xong (VFX hero gốc đổi hue cyan: `Particle System/Unarmed/Punch Hit_Chrono`, `Punch Slash_Chrono`; user tự chỉnh thêm) |
| **Chém bổ** `sword_attacks_1` (đòn A kiếm) | ✅ **Tạm ổn** (user 2026-12-02) — xem dưới |
| Kiếm: chuỗi `sword_attacks_2_*` (B/C/rương) + `sword_attacks_3` | ❌ Chưa làm lại: còn VFX hero gốc + `eff_sword_attacks_3` (scale X -1) từ lần thử đầu |
| **Súng** (A/B/Trap/Boss, đạn, trúng) | ❌ Chưa làm lại: vẫn bản thử đầu (eff_attack1/2 ở nòng, eff_ban_sung3_InGame, vet_no, `Chrono_Bullet`/`_Final`) — user nói "không ổn" |
| **Cánh** (lửa đẩy khi bay) | ❌ Chưa duyệt (phan_luc_canh ở bone cánh, khá mờ) |
| SFX chém bổ | ⚠️ Tạm `AudioClip/Explosive Arrow.ogg` — cần SFX "đập đất nặng" riêng |

### Chém bổ hiện hành (`Weapon_Sword_Chrono`, attackA bước `sword_attacks_1`)

- Anim: nhảy cao (tay ~y12.5 lúc 0.45–0.75), lao thẳng xuống, kiếm cắm đất ≈0.83s (đo bằng `scripts/chrono_sword_tip_probe.cs`).
- VFX events: Shafts gốc (`Shafts Streched DarkBlue Variant`) 0.3 / 0.65 · `Sword/Chop3_Slash_Chrono` **0.85** (off 0.3,1.75, scale -2,2,2 như hero gốc) · `Sword/Chop4_Ground_Chrono` **0.89** @(-2.2,0).
- hitEvent delay **0.89**, feelType **HeavySlam**. Audio Explosive Arrow @**0.29** (tiếng nổ trong file ở 0.6s).
- `Chop3_Slash_Chrono`: mesh `Hovl/Slash3.fbx` (vòng tròn đủ) + shader `HeroTower/VFX/Sword Slash` (dissolve), material `Sword/Materials/M_Chop4_Slash.mat`: `_MainTexture` = `Sword/Textures/chrono_slash_mask_arc.png` (nét chém ChatGPT × vùng phủ Smoke12×20 — bắt buộc vì mesh là vòng đủ), `_EmissionTex` = `chrono_slash_emission` (Repeat), _Opacity 1.2, _Emission 1.35, _Remap (0,1); màu nóng trắng → #3D7BFF → #14307E. Prefab chỉ có particle chính + child "Mask" (không có trail/smoke/debris).
- `Chop4_Ground_Chrono`: Crack (6.2×3.1, đọng 1.3s) + Crack glow additive (0.7s) + Clock ring mờ + Ground arcs + Floor dust (elip) + Debris màu sàn + Contact flash 0.07s + Impact rays (16 tia nửa vòng trên, 0.1s).
- Ảnh: `vfx-briefs/chrono_knight/chop4_with_hero.png`, `chop4_impact_frames.png`.

**Dựng lại nếu cần** (thứ tự, đều idempotent): `chrono_chop5_build.cs` → `chrono_chop6_build.cs` → `chrono_chop_power.cs` → `chrono_chop_speed.cs`. KHÔNG chạy các script cũ: `chrono_build.cs`, `chrono_gun_b_trap.cs`, `chrono_vfx_build.cs`, `chrono_chop_vfx.cs`, `chrono_chop2_build.cs`, `chrono_chop3_build.cs`, `chrono_chop4_build.cs`, `chrono_single_gear.cs`, `chrono_cleanup_tiers.cs` (tên asset cũ / ghi đè bản mới).

## 5. Texture ChatGPT (`Assets/_Game/Texture/VFX/Hero/ChronoKnight/`)

- Đang dùng: `chrono_slash_mask` (nguồn cho mask_arc), `chrono_slash_emission`, `chrono_ground_crack`, `chrono_ground_crack_glow`, `chrono_ground_arc_2x2`, `chrono_debris_2x2`, `chrono_dust_2x2`, `chrono_chop_ring`.
- Vòng 1 chưa dùng lại (có thể dùng cho súng/kiếm khác): `chrono_chop_slash_4x4`, `chrono_chop_burst`, `chrono_spark_2x2`, `chrono_charge_glyph`, `chrono_dome_2x2`.
- Brief: `vfx-briefs/chrono_knight/BRIEF_chrono_chop_vfx_textures.md` (vòng 1), `BRIEF_chrono_chop_v2_textures.md` (vòng 2).

## 6. Rác chờ user cho xoá (không còn tham chiếu — kiểm lại GUID trước khi xoá)

`Sword/Chop2_Charge_Chrono`, `Chop2_Slash_Chrono`, `Chop2_Impact_Chrono`, `Chop3_Ground_Chrono`; `Sword/Textures/Combo_Ground_Burst_Cyan.png` + `M_Combo_Ground_Burst_Cyan`; material `M_chrono_charge_glyph`, `M_chrono_chop_burst`, `M_chrono_chop_slash_4x4`, `M_chrono_dome_2x2`, `M_chrono_spark_2x2` (nếu không dùng cho súng).

## 7. Bài học kỹ thuật (đừng lặp lại)

- **Đặt VFX theo hình kiếm/anim thật của hero mới**, đo bằng Spine (bone + attachment), không copy offset hero gốc.
- Đòn mượt = shader dissolve liên tục (hero gốc), không phải flipbook ít khung. Màu "nóng trắng → nguội đậm", alpha blend tối để đọc trên sàn sáng; tránh chồng nhiều lớp additive (chói).
- Game 2D giả 3D: thứ nằm trên sàn phải vẽ phối cảnh elip ~2:1.
- Renderer particle mới: đặt `maxParticleSize` (mặc định 0.5 màn hình ép nhỏ hạt to).
- Texture mới thả vào chưa có `.meta` → script phải `AssetDatabase.Refresh()` trước.
- Chọn ô sheet 2x2: `frameOverTime = (i+0.5)/4` (startFrame không ăn khi Simulate preview).
- Ảnh test ngoài Play mode: tắt `WingVfx_*` (toggle không chạy).
- `eval_file` hay timeout khi Editor nền → script idempotent, chạy lặp + kiểm file kết quả; `run_tests` chỉ chạy khi Main.unity không dirty.
- Nhịp đòn: user chỉnh bằng mắt trong Play — hỏi "bắt đầu muộn hơn" hay "chạy chậm hơn" trước khi sửa.

## 8. Việc tiếp theo (gợi ý thứ tự)

1. VFX kiếm còn lại: chuỗi `sword_attacks_2_*` (B / Boss / rương) + `sword_attacks_3` — cùng phương pháp chém bổ (shader dissolve + texture Chrono, đặt theo kiếm thật, khớp nhịp, feel).
2. VFX súng: đạn bay, chớp nòng, trúng đích cho ban_sung1/2/3 (làm lại).
3. Lửa cánh khi bay.
4. SFX đập đất riêng; xoá rác mục 6 khi user đồng ý.
5. Sau Chrono: Divine Simian, rồi Shop tab Skin. Nhớ xoá `Hero_Test` khỏi HeroDatabase trước build.
