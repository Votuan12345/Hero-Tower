# Theme4 Summary 1: Nấm = Theme4 / Map4, Level 31–40 chuyển Theme4, trụ theo theme, background

Chat từ 2026-11-26 đến 2026-11-27, nhánh `relic-system`. Đọc file này trước khi làm tiếp Theme4 hay quái Nấm.
- Lịch sử VFX và logic quái Nấm: `FeatureChat_Summary_12.md` (§0 trạng thái, §12 việc mở, §13 mẹo test).
- Nguyên tắc làm việc: `C:/Users/VoTuan/.claude/principles/code-architecture-principles.md`.

## 0. Trạng thái tổng

- **Nấm = Theme4 = `MapType.Map4`.** Chữ "theme5" trong doc cũ chỉ là do spine đặt tên `quai5_*`. Thứ tự theme: Goblin = Map1, Demon = Map2, Skeleton = Map3, Nấm = Map4.
- **Đã commit hết.** Commit `2ce9cb74` "Update Themee new 31-40" của user gồm toàn bộ việc trong chat này: code, data, prefab, script, doc. Trước đó `910a2444` có VFX/boss Nấm, `a9da6382` có Map4 và spine quái Nấm.
- **Chưa commit**, và không thuộc chat này: Hovl materials, `URP-Mobie.asset`, `Data/Editor/*.asset`, font SDF, `vHierarchy Data`, thư mục `ToonyTinyPeople/`.
- **Chưa Play test**: toàn bộ mục 2.3 đến 2.8. User đang tự test.

## 1. Kiến trúc dữ liệu theme (để hiểu nhanh)

`LevelDatabase_Normal` và `LevelDatabase_TapJoy` → `LevelConfigSO` (quái, `enemyTheme`, `mapType`, `nextPhases`) → `MapGraphSO` (`mapPrefabReference` là Addressable, cộng `mapPrefabEditor`) → map prefab.

- Level 3 phase: DB chỉ trỏ phase 1, còn phase 2/3 nằm trong `nextPhases`.
  - `Level_35_P1` và `Level_40_P1` **dùng chung** cho cả DB Normal lẫn TJ.
  - Level 31–34, 36–39 thì TJ có config riêng `Level_XX_TJ`. Các config này khác bản Normal: L34 có `requireRewardedAd`, L37 khác power (1000/1700), L38 khác `isPlayerFaceRight`.
  - Graph và map của 31–40 dùng chung cho Normal và TJ.
- **Bẫy lớn:** `MapNormal/Map_Level31–40` là **prefab gốc của nhiều variant đang dùng**:
  - L10 P3 (từ 36), L75 P2/P3 (từ 32/38), L80 P2/P3 (từ 31/34), L35/L40 P1 (từ 35/40), cùng 10 variant TJ (không dùng);
  - phase 2/3 của 35/40 là variant của Map_Level71/79/81/82.
  
  **Không bao giờ sửa prefab gốc để đổi theme.** Trước khi đụng một map prefab, luôn kiểm tra `m_SourcePrefab` (variant) và mọi LevelDatabase.
- Chuyển theme có 2 công cụ, cùng nằm trong Level Authoring (`LevelAuthoringWindow`, tab đổi theme):
  - **Map:** dùng `ThemeConversionMapSO` (nhóm block theo `ThemeBlockPaletteSO`). Block có `isSharedAcrossThemes` thì bị bỏ qua.
  - **Quái:** dùng `EnemyThemeConversionMap` (nhóm `EnemyDataSO` theo `EnemyTheme`, cộng `rewardRoomGroups`).

## 2. Việc đã làm

### 2.1 EnemyTheme.Nam
- `Gameplay/GameEnums.cs`: thêm `EnemyTheme.Nam` (giá trị 3, nằm cuối nên không lệch serialize). Tên `Nam` khớp quy ước asset `Enemy_Nam_1`, `Boss_Nam`…, nên `LevelGeneratorConfigSO.FillDefaults` tự tìm được.
- `ToolEditor/Editor/GraphToMap/GraphToMapPipeline.cs`: `DefaultEnemyTheme(4)` trả về `Nam`.
- `EnemyThemeConversionMap.asset`: mỗi trong 9 nhóm có thêm biến thể Nấm.
  - Enemy_1/2/3 → `Enemy_Nam_1/2/3`; Bomber → `Enemy_Nam_Bomber`; range → `RangeEnemy_Nam`; Weakened Boss → `Enemy_Nam_Weakened Boss`.
  - Boss → `Boss_Nam`; MiniBoss_2 → `MiniBoss_Nam_2`; MiniBoss_3 → `MiniBoss_Nam_Bom`.
- `TimeUpAmbushDatabase.asset`: Nam → `Enemy_Nam_1`.
- Level Generator vẫn chọn theme ngẫu nhiên bằng `rng.Next(3)`, nên **không** sinh level Nấm. Chỗ này cố ý chưa đổi.

### 2.2 Theme data và icon
- `Data/Configs/Theme/Theme_Nam.asset` (ThemeDataSO) đã được thêm vào `ThemeDatabase.asset`.
- `Sprites/UI/Ingame/icon_nam.png`, 116×124, import giống `icon_demon`.
  - Ảnh gốc 928×992 nằm ở `docs/superpowers/vfx-briefs/theme_icon_nam/icon_nam_raw.png`, kèm brief.
  - Bóng đổ do mình thêm bằng code: badge đen, alpha 64, lệch xuống 5px, khớp 3 icon cũ. Nếu ChatGPT vẽ lại icon thì phải thêm bóng lại.

### 2.3 Level 31–40 chuyển Theme4 (Normal + TJ, sửa trực tiếp, giữ lâu dài)
Doc chi tiết: `docs/superpowers/Theme4Test_31_40.md`.
- Config gốc đã sửa: `Normal/Levels/Level_31..34,36..39`, `TapJoy/Levels/Level_31..34,36..39_TJ`, `MultiPhase Map/.../Level_35_P1..P3` và `Level_40_P1..P3`. Mỗi config:
  - quái đổi sang Nấm;
  - trap phục kích đổi sang `Trap_Nam_I_Ambush`;
  - `rewardRoomAmbushEnemyDataOverride` đổi sang Nấm;
  - `enemyTheme = Nam`, `mapType = Map4`.
- 14 MapGraph gốc trỏ sang **prefab riêng** `Prefabs/Maps/Theme4/*_T4.prefab`.
  - Prefab đã được unpack hết tầng variant. Prefab lồng bên trong (Power, lửa, `Map_block_level_39 1`) vẫn giữ link.
  - Sprite đổi từ ThemePalette_1 sang ThemePalette_4.
  - Prefab nằm trong group Addressable `Map_Theme4`. Tên giữ đuôi `_T4` vì address `Map_LevelXX` đã thuộc prefab gốc trong `Map_Theme1`.
- Lần thử đầu sửa tại chỗ prefab gốc đã làm lây sang các variant. Lần đó đã rollback, rồi làm lại bằng copy, sau đó chốt bằng cách sửa trực tiếp config/graph và giữ prefab riêng.

### 2.4 Rương phục kích trong bảng chuyển theme quái
- Code:
  - `Data/SO/Map/EnemyConversionGroup.cs`: thêm `RewardRoomThemeVariant` và `RewardRoomConversionGroup`.
  - `EnemyThemeConversionMapSO.rewardRoomGroups`.
  - `LevelAuthoringWindow.ConvertEnemyTheme` giờ đổi thêm: rương EnemyAmbush (`HasAmbushEnemy`) và `rewardRoomAmbushEnemyDataOverride`. Thiếu mapping thì báo lỗi trong Console và tính vào `Skipped`.
- Data:
  - Nhóm `Trap_I_Ambush` (ChestTrap, quái lv1) và `Trap_II_Ambush` (PharaolTrap, quái lv2), mỗi nhóm có đủ 4 theme.
  - Asset mới: `ChestTrap/Trap_Nam_I_Ambush` (quái `Enemy_Nam_1`) và `PharaolTrap/Trap_Nam_II_Ambush` (quái `Enemy_Nam_2`).
- Rương `LevelReward/Test.asset` là rương phục kích nhưng không thuộc nhóm nào, nên tool sẽ báo lỗi nếu gặp. Đây là hành vi đúng.

### 2.5 Trụ đá trơn chia theo theme (nhóm "Pillar")
- 4 trụ 84×200, cùng pivot và anchor, gồm:
  - Theme1: `Sprites/Map/Theme1/cong1.1.png`, block `Block/Theme1/MapBlock_cong1.1`;
  - Theme2: `Gate_Entites/cong2.1.png`, block `Block/Theme2/MapBlock_cong2.1` và `Block/Gate/MapBlock_cong2.1`;
  - Theme3: `Sprites/Map/Theme3/cong3.1.png`, block `Block/Theme3/MapBlock_cong3.1`;
  - Theme4: `Gate_Entites/cong4.3.png`, block `Block/Gate/MapBlock_cong4.3`.
- Cả 5 block đã bỏ `isSharedAcrossThemes`. `ThemeConversionMapSO` có thêm nhóm `Pillar`.
- Addressable: `cong2.1` chuyển sang `Sprite_Theme2`, `cong4.3` chuyển sang `Sprite_Theme4` (trước đều ở `Sprites_TeleGate`, address giữ nguyên).
- **Dễ nhầm:** `Gate_Entites/cong3.1.png` là **vòm có xích**, không liên quan đến trụ `Theme3/cong3.1.png`.
- Đã sửa 42 trụ sai theme:
  - `MapNormal/Map_Level4`: 10 trụ sang Theme1 (prefab này là gốc của `Map_Level5_TJ Variant`, variant đó không dùng);
  - Theme4: `Map_Level33_T4` 1, `36` 1, `38` 10, `39` 2, `40_P1` 7, `40_P3` 11 trụ.
- Các mảnh cổng vòm (`cong1.2`, `2.2`, Gate `3.1`, `3.2`, `4.1`, `4.2`) **vẫn shared**, vì hình dáng khác nhau, không đổi 1-1 được.

### 2.6 Background Theme4
- Brief: `docs/superpowers/vfx-briefs/theme4_background/BRIEF_bg_theme4.md`. Nội dung là rừng nấm trong sương bào tử xanh rêu, đáy ảnh phẳng `#9DB27A`.
- `Sprites/Map/Bg/Bg_Theme4.png` (ChatGPT vẽ), import giống `Bg_Theme1`.
- `Prefabs/Maps/MapBlocks/BackgroundTheme4.prefab` (copy của BackgroundTheme1, scale 17.5) nằm trong group Addressable `Map_Theme4`.
- `MapTypeVisualConfig`: entry Map4 trỏ prefab này, `backgroundColor = #9DB27A`.

### 2.7 L40 phase 3: đổi chỗ 2 quái
- `MultiPhase Map/Phase 3/Theme 1/Levels/Level_40_P3.asset`:
  - Node_10 thành `MiniBoss_Nam_Bom` 275000;
  - Node_25 thành `Enemy_Nam_2` 35000, `stopOffsetOverride 5.39`.
- Chỉ đổi data, power và stopOffset. Teleport (Node_25 thuộc pair 1) và offset vẫn giữ ở node.

### 2.8 User tự sửa (đã kiểm tra lại 2026-11-27)
- `Level_20_P3`: config giờ là `enemyTheme = Demon`, `mapType = Map2`, khớp với địa hình Theme2.
- `Map_Level_40_P3_T4`: cổng vòm Theme1 đã được thay, quét lại không còn cổng sai theme.

### 2.9 Level 81/82 → Theme4 (2026-11-27, chưa commit)
- L81/82 vừa lấy từ GD (`TapJoy/Levels/Level_81_TJ`, `Level_82_TJ`, dùng chung cho cả DB Normal và TJ). Mỗi config, graph và prefab chỉ có 1 ref, nên sửa trực tiếp.
- Script `theme4_levels_81_82.cs`:
  - quái đổi sang Nấm (L81: 19 con + `Trap_Demon_I_Ambush` → `Trap_Nam_I_Ambush`; L82: 8 con);
  - Boss_Goblin và Boss_Skeleton đổi sang `Boss_Nam`;
  - `enemyTheme = Nam`, `mapType = Map4`;
  - sprite đổi sang Theme4 (L81: 264, L82: 220);
  - prefab chuyển từ `MapTapJoy/` sang `Prefabs/Maps/Theme4/` và group `Map_Theme4`, giữ GUID, address và tên.
- Còn hình Theme1 vì các block trang trí không có nhóm conversion: L81 có `grass2` và `tree`; L82 có `crystal_blue_1/2`, `totem` và `tree`.
- Level type: L81 là Normal (có EndRoom, Boss_Nam chỉ chắn đường), L82 là Boss. Cả hai đúng.

## 3. Script chạy lại được (`docs/superpowers/scripts/`)

| Script | Việc | Chạy lại? |
|---|---|---|
| `pillar_theme_split.cs` | Bỏ shared 5 block trụ, thêm nhóm Pillar, chuyển Addressable cong2.1/4.3, sửa trụ sai theme ở 7 map | ✔ (idempotent) |
| `nam_reward_room_conversion.cs` | Tạo `Trap_Nam_II_Ambush`, điền `rewardRoomGroups` | ✔ |
| `bg_theme4_setup.cs` | Import Bg_Theme4, tạo BackgroundTheme4 prefab, Addressable, MapTypeVisualConfig Map4 | ✔ |
| `theme4_levels_31_40_inplace.cs` | Chốt sửa trực tiếp config/graph 31–40 | ✘ cần `Data/Theme4Test` (đã xoá) |
| `theme4_levels_31_40_copy.cs`, `_copy_tj.cs`, `_ambush.cs` | Tạo bản copy `_T4` tạm (bước trung gian) | ✘ **không chạy lại**, sẽ tạo lại SO tạm |

Script tạm khác (scratchpad, không cần): khảo sát variant, cổng, rương.

## 4. Việc còn mở / câu hỏi chờ user

1. ~~L20 phase 3 config Map1 nhưng địa hình Theme2~~: user đã tự sửa sang Demon/Map2 (mục 2.8). Chưa Play test.
2. **L10 phase 2 và L72** (quét cổng giờ chỉ còn 2 map này bị gắn cờ): config ghi Map1, nhưng địa hình trộn khoảng 260 block Theme1 với 200 block Theme3, kèm cổng Theme3. Đang để nguyên, cần user xem có cố ý không.
3. **Chưa Play test**: level 31–40 Normal và TJ (map, quái, rương, icon, background, chuyển 30 sang 31 và 40 sang 41); L35/L40 đủ 3 phase; L10, L75, L80 vẫn phải là theme1; TJ L34 vẫn yêu cầu xem quảng cáo; L40 P3 sau khi đổi 2 quái (miniboss ở Node_10 có vừa chỗ không, Nam_2 ở Node_25 cạnh teleport); thử bấm Convert quái thật trong Level Authoring (phần đổi rương mới chỉ test qua reflection).
4. **Còn hình theme1** trong map Theme4: cửa `Door_Theme1` và `Door_PhaseExit_Theme1` (chưa có cửa Theme4, cần art), cổng vòm shared, cỏ, cây, đầu lâu trang trí (block không có nhóm conversion).
5. Từ `FeatureChat_Summary_12.md` §12 vẫn mở: hệ thống hiệu ứng độc; số power/tier cho GD; âm thanh riêng của Nấm; VFX chém của Nam_1; texture `nam_arcane_wisps.png` của Range (user tự làm); nấm lùn của Boss chỉ hiện khi hero thua; có thể xoá vài prefab VFX Nấm cũ (grep GUID trước khi xoá).
6. Level Generator chưa sinh theme Nấm (`GenMechanics` dùng `rng.Next(3)`, `LevelGeneratorConfigSO` chọn `Door_Theme3`/`Door_Theme1`).

## 5. Mẹo / lưu ý

- **Trước khi sửa map prefab**, quét: (a) `m_SourcePrefab` (ai là variant của nó), (b) mọi `LevelDatabase_*` (Normal và TapJoy), (c) `nextPhases`. Quét toàn bộ `Assets` bằng Python mất khoảng 2 phút, nên chạy nền.
- Sửa prefab bằng `PrefabUtility.LoadPrefabContents` / `SaveAsPrefabAsset`. Muốn copy một map độc lập thì: `InstantiatePrefab` trong preview scene, rồi lặp `UnpackPrefabInstance(OutermostRoot)` cho tới khi root không còn là prefab instance, rồi `SaveAsPrefabAsset`.
- Kiểm tra diff prefab sau khi script chạy: kỳ vọng chỉ có dòng `m_Sprite` thay đổi.
- `unity command eval_file` hay báo "Main thread operation timed out after 5000ms" nhưng **vẫn chạy tiếp ở nền**. Vì vậy:
  - cho script ghi log ra file và chờ file xuất hiện (`unity status --until-ready` trong vòng lặp);
  - **đừng chạy lại ngay**, sẽ chạy 2 lần;
  - script nên idempotent hoặc kiểm tra "đã làm chưa".
- Nếu Unity đang chạy test (của session khác) thì lệnh eval sẽ xếp hàng: xem console có `[TestResultCollector] Run finished` chưa.
- Unity hay lưu lại `.asset` chỉ khác kiểu xuống dòng (git báo M nhưng diff rỗng). Kiểm tra bằng `git diff | grep -c '^[+-] '` trước khi `git restore`.
- Bash heredoc với Python chứa `\` (regex, path) dễ hỏng, nên ghi script ra file trong scratchpad rồi chạy.
- EditMode test cuối: **929/934**. 5 test fail `GraphToMap.TerrainBlockPlannerTests` / `TerrainWriterTests` đã fail từ trước.
