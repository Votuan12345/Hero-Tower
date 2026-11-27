# Theme4 (Nấm + Map4) cho Level 31–40 — đã CHỐT lâu dài (2026-11-26)

Normal + TapJoy, kể cả 3 phase của Level 35/40. **Sửa trực tiếp** config + MapGraph gốc; map dùng **prefab riêng** `Assets/_Game/Prefabs/Maps/Theme4/*_T4.prefab` (Addressable group `Map_Theme4`, address = tên prefab).

## Vì sao map phải là prefab riêng
`Map_Level31–40` (MapNormal) là **gốc của nhiều prefab variant** đang dùng: L10 P3 (←36), L75 P2/P3 (←32/38), L80 P2/P3 (←31/34), L35/L40 P1 (←35/40), 10 variant TJ. Phase 2/3 của 35/40 là variant của Map_Level71/79/81/82. Sửa prefab gốc sẽ lây sang các level đó → **không sửa prefab gốc**. Prefab `_T4` được unpack hết tầng variant (prefab lồng Power/lửa/`Map_block_level_39 1` vẫn giữ link), sprite ThemePalette_1 → ThemePalette_4. Giữ đuôi `_T4` vì address `Map_LevelXX` đã thuộc prefab gốc trong `Map_Theme1`.

## Đã sửa
- Config: `Normal/Levels/Level_31..34,36..39`, `TapJoy/Levels/Level_31..34,36..39_TJ`, `MultiPhase Map/.../Level_35_P1..P3`, `Level_40_P1..P3` (P1 dùng chung Normal+TJ). Quái → Nấm (EnemyThemeConversionMap), trap phục kích → `Trap_Nam_I_Ambush`, `rewardRoomAmbushEnemyDataOverride` → Nấm, `enemyTheme=Nam`, `mapType=Map4`.
- MapGraph gốc tương ứng (14): `mapPrefabReference` + `mapPrefabEditor` → prefab `_T4`.
- Mới: `Data/Configs/Items/Reward/LevelReward/ChestTrap/Trap_Nam_I_Ambush.asset` (ambush = Enemy_Nam_1), 14 prefab `Prefabs/Maps/Theme4/`.
- `MapTypeVisualConfig`: Map4 = `MapBlocks/BackgroundTheme4.prefab` (sprite `Sprites/Map/Bg/Bg_Theme4.png`, Addressable `Map_Theme4`), màu nền `#9DB27A`.
- `Map_Theme4` group: +14 prefab.
- Còn hình theme1: cửa `Door_Theme1`/`Door_PhaseExit_Theme1`, cổng `cong1.x/2.x`, cỏ/cây/đầu lâu trang trí.

Scripts (`docs/superpowers/scripts/`): `theme4_levels_31_40_copy.cs` (tạo prefab _T4), `_copy_tj.cs`, `_ambush.cs`, `_inplace.cs` (chốt sửa trực tiếp). Hai script copy tạo SO tạm ở `Data/Theme4Test` — đã xoá, **không chạy lại**.

## Lấy lại bản cũ
Bản theme1 cũ nằm trong git (commit trước khi commit thay đổi này): `git restore --source=<commit> -- <file>` cho các config/graph trên. Prefab `MapNormal/Map_Level31–40` vẫn nguyên vẹn.
