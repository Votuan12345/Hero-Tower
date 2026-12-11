# Chrono Knight — vũ khí/giáp bậc 2, 3 (spec ngắn)

2026-12-11, nhánh `relic-system`. Bỏ luật cũ "Chrono không có bậc".

## Hiện trạng

- Spine export mới (chưa commit) có skin bậc:
  - Giáp/cánh: `clothes/skin_1_swing`, `skin_2_swing`, `skin_3_swing` (thay `clothes/skin_swing` cũ).
  - Kiếm: `weapon/sword_kiem` (1), `weapon/sword_kiem1` (2, kiếm tím), `weapon/sword_axe` (3, rìu băng).
  - Cung: `weapon/gun` (súng) + `weapon/cung_no` (nỏ). Nỏ cầm theo key `hand2/3/4` của anim `bow_attacks_1/3` (anim cung của hero cũ, event `arrow_release`); mũi tên `ten.png`.
- **Đang hỏng:** `Skin_Armor_Chrono.skinName = clothes/skin_swing` (skin không còn) và `Hero_ChronoKnight.prefab` `initialSkinName` bị Unity xoá trống.
- `Hero_ChronoKnight.asset` ghép mọi bậc về 1 asset (Sword 1/2/3 → `Weapon_Sword_Chrono`, Bow 1/2/3 → `Weapon_Gun_Chrono`, Skin 1/2/3 → `Skin_Armor_Chrono`).
- Hệ thống bậc đã có sẵn ở data (bảng `source → hero` trong `HeroDataSO`), locomotion bay khớp theo `ClothesType.Armor` nên mọi bậc cánh đều bay. **Không cần sửa code.**

## User chốt

- Cung 1 = súng; cung 2 + 3 = nỏ (cùng 1 asset).
- VFX bậc mới = nhân bản VFX đã có, đổi màu theo vũ khí + 1 lớp phụ cho lạ.

## Thiết kế

| Nguồn (hero mặc định) | Chrono |
|---|---|
| Sword_1 | `Weapon_Sword_Chrono` (giữ nguyên) |
| Sword_2 | **mới** `Weapon_Sword_Chrono_2`: `sword_kiem1`, map `Chrono_knight_vk2`, VFX tông tím hồng |
| Sword_3 | **mới** `Weapon_Sword_Chrono_3`: `sword_axe`, map `Chrono_knight_vk3`, VFX băng xanh + viền vàng |
| Bow_1 | `Weapon_Gun_Chrono` (giữ nguyên) |
| Bow_2, Bow_3 | **mới** `Weapon_Crossbow_Chrono`: `cung_no`, map `ic_bow`, đòn copy từ `Weapon_Bow_1` của hero mặc định (anim `bow_attacks_1/3`), mũi tên `ten.png` |
| Skin_1 | `Skin_Armor_Chrono` → sửa `clothes/skin_1_swing` |
| Skin_2, Skin_3 | **mới** `Skin_Armor_Chrono_2/_3`: `skin_2_swing` / `skin_3_swing`, map `wing2` / `wing3` |

Item trên map: nhân bản `Sword_/Bow_/Armor_ChronoKnight.prefab` → đổi sprite `Model`.

VFX:
- Công cụ editor `ChronoVfxRecolor` (script eval): deep-copy một bộ prefab + material, đổi màu gradient/startColor/material tint theo bảng màu, nối lại tham chiếu nội bộ. Chạy lại được.
- Kiếm 2 (tím hồng): đổi màu toàn bộ VFX kiếm Chrono (A, B, Boss, rương) + lớp phụ: mảnh pha lê tím lấp lánh bung ra lúc hit.
- Kiếm 3 (rìu băng): đổi màu băng xanh, điểm vàng + lớp phụ: mảnh băng vỡ văng lúc hit / vụn băng ở vết chém đất.
- Nỏ: dựa kỹ thuật cung Ice (`Weapon_Bow_1`) — idle/fly arrow dùng sprite `ten.png`, trail + hit + final hit đổi tông xanh băng/tím Chrono + lớp phụ: vòng rune nhỏ lóe ở hit.
- Cánh bậc 2/3: VFX cánh (`WingVfx_Back`, trail bay) giữ chung, không đổi trong đợt này.

## Hướng phụ thuộc

Không đổi: Data (SO) ← Gameplay đọc. Chỉ thêm asset.

## Bước

1. Data + item prefab (VFX bậc 2/3 tạm dùng VFX bậc 1) → Play được ngay, sửa luôn lỗi `skin_swing`.
2. Kiếm 2 + 3 VFX đổi màu + lớp phụ → render ảnh thử → user Play test.
3. Nỏ: mũi tên + VFX → user Play test.

## Kiểm tra

- EditMode test chạy lại (baseline 5 fail Terrain có sẵn).
- Play: QA Hero Chrono → nhặt Sword 1/2/3, Bow 1/2/3, Skin 1/2/3 → đúng hình Spine, đúng icon map, bay với mọi bậc cánh, đòn A/B/Boss/rương/bẫy đủ VFX; Home vẫn `skin_giap` + `unarmed`.
