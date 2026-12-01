# Feature Chat Summary 16 — Hero skin Chrono Knight (logic)

Session 2026-12-01 (tối), nhánh `relic-system`. Tiếp `FeatureChat_Summary_15.md`. Khung hero: `FeatureChat_Summary_5.md`. Spec: `specs/2026-12-01-chrono-knight-skin.md`. Nguồn thiết kế: sheet `Hero` trong `Hero Tower/Count and Conquer_Hero Power-Weup.xlsx`.

## Trạng thái

Logic + data Chrono Knight xong, **chưa Play test, chưa commit**. EditMode 938/943 (5 fail GraphToMap có sẵn). VFX Spine (`Model_Spine/Character/Chrono Knight/Vfx`) chưa gắn — bước sau.

## User đã chốt

- Làm Chrono Knight trước Divine Simian.
- Súng thay cung: thường + bẫy = `anim_vk_moi/ban_sung1` (B trống → rơi về A), Boss = `ban_sung3` (3 phát, phát cuối = final shot). `ban_sung2` chưa dùng.
- Có giáp (cánh) = `clothes/skin_swing`; Normal = `clothes/skin_giap`.
- Giữ event `stard_gun`, ghi đè tên event theo prefab hero.
- Có cánh: di chuyển = bay (`anim_vk_moi/fly`), tới mục tiêu hạ xuống đánh như thường.

## Code

- `PlayerSpineAnimator`: field `releaseEventName` (mặc định `arrow_release`) + `ReleaseEventName`; dùng cho thả đạn, `NextArrowEventName`. `PlayerAttackPipeline.CountArrowReleases` đếm theo `ReleaseEventName`.

## Data / asset (script `docs/superpowers/scripts/chrono_build.cs`, `chrono_muzzle.cs`, idempotent)

- Prefab `Prefabs/Character/Heroes/Hero_ChronoKnight.prefab` (copy Hero_Default), SkeletonData Chrono, `releaseEventName = stard_gun`, `arrowLaunchPoint = GunMuzzle/Tip` (BoneFollower `bone2` + Tip ở đầu nòng gun_0, local x=3.63). Addressable `Hero_Models` / `Hero_ChronoKnight`. Scale 1 (cao ≈ hero mặc định).
- `Data/Configs/Hero/ChronoKnight/`: `Weapon_Sword_1..3_Chrono` (`weapon/sword_kiem`, đòn kiếm cũ), `Weapon_Gun_1..3_Chrono` (`weapon/gun`, không idle arrow, đạn tạm = Ice/Fire/Light projectile của Bow 1/2/3, vfxEvents xoá, audio dời về lúc bắn), `Skin_Original_Chrono`, `Skin_Armor_1..3_Chrono` (`equipAnimation = anim_vk_moi/xoe_canh`), `Hero_ChronoKnight.asset` (id `Chrono_knight`, 3.99, locomotion Armor → move fly, God trống). Tay không dùng thẳng `Weapon_Unarmed`.
- `HeroDatabase.asset` thêm Chrono. `hero_Chrono_knight_SkeletonData.asset`: mix `fly → *` 0.3s.
- Snapshot kiểm tra: `chrono_snapshot.cs`.

## Play test checklist

QA mở Chrono → chọn ở Home → vào trận: tay không; kiếm 1/2/3 (đổi hình kiếm, đòn kiếm cũ); súng: quái thường (ban_sung1, ra đạn từ nòng), thùng nổ/bẫy (ban_sung1), Boss (ban_sung3, 3 phát, phát cuối to); quái rương; nhặt giáp → xoè cánh → đi = bay, tới nơi hạ xuống đánh; God; teleport; revive; win; restart / về Home đổi lại hero mặc định.

## Còn mở

1. VFX Spine Chrono (eff_attack1/2, vet_no, phan_luc_canh, eff_combo_sword_attacks, eff_sword_attacks_3) + đạn súng riêng + VFX cánh/kiếm idle.
2. `mapSprite` item súng/kiếm/giáp theo Chrono (chưa có art).
3. God của Chrono (chưa có skin God trong Spine → giữ đồ, chỉ VFX God).
4. Divine Simian (thiếu `idle` gốc, gậy, mây) — sau Chrono.
5. Vẫn nhớ xoá `Hero_Test` khỏi `HeroDatabase` trước build (hiện Hero_Test không có entry Addressable).
