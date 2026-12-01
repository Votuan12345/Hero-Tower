# Feature Chat — Summary 14 (2026-12-01)

Nhánh `relic-system`. **Chưa commit gì trong chat này** (user tự commit). Tiếp nối `FeatureChat_Summary_13.md` (các việc mở của Summary 13 vẫn còn, xem §9).

Đọc file này trước khi làm tiếp: mây Spine decor, sfx pet/player, VFX tụ lực cung, VFX Boss Nấm.

---

## 1. Mây Spine decor trong tool xếp map ⏳ chưa Play test

User thêm Spine `suong _mu` (user đã đổi thư mục thành `Model_Spine/Fog_Decor/`). Ban đầu tưởng là thay Fog, user đính chính: **chỉ là decor mây trôi, ẩn hiện**. Fog cũ (FogArea, tab Fog) **không đổi**.

| File | Thay đổi |
|---|---|
| `Scripts/Gameplay/Map/SpineMapDecor.cs` (mới) | Chạy anim `max` 1 lượt, nghỉ ngẫu nhiên `hiddenDelayRange` (0.5–2.5s), `speedRange`, bắt đầu lệch nhịp, trôi `drift` (0.5, 0) mỗi lượt; `contentOffset` bù lệch nội dung (tự lật theo Flip X); Edit mode hiện frame `editorPreviewTime` = 1s (setup pose trong suốt). `[ExecuteAlways]`, chỉ là View. |
| `Data/SO/MapBlockDataSO.cs` | `spineData`, `spineSkin`, `spineAnimation` (= "max"), `spineContentOffset`, `HasSpine`. |
| `ToolEditor/LevelAuthoringWindow.cs` | `SpawnTerrainInstance`: block có Spine → `AddSpineDecor`; `SyncLayoutFromSceneRoot` đọc `Renderer` chung (flip của Spine qua `initialFlipX`); `GetTerrainPlacementWorld` vẫn cộng visualOffset khi block không có sprite; cảnh báo "chưa có sprite" bỏ qua block Spine. |
| `ToolEditor/LevelAuthoring/LevelAuthoringWindow.SpineDecor.cs` (mới) | `AddSpineDecor` (SkeletonAnimation + sorting + SpineMapDecor), `IsSpineFlipX`. |
| Data | `Block/Decor Shared/Cloud_Spine_1/2/3.asset` (skin suongmu_1/2/3, Deco, FreePlace, shared mọi theme, contentOffset (-3.6, -0.94)); thêm vào `decoBlocks` của `ThemePalette_1..4`. Script: `docs/superpowers/scripts/cloud_spine_decor_blocks.cs`. |

Còn: Play test (đặt bằng tab Terrain → Deco, Flip/Erase/Sync/Rebuild, Play xem ẩn hiện). Spine mây chưa nằm trong group Addressable nào (Addressable tự kéo theo map, có thể trùng giữa các group Map_Theme → cân nhắc thêm vào `Shared_Assets`).

## 2. Sfx pet ⏳ chưa Play test

- `PetDataSO`: thêm `stepSfx` (phát cùng stepVfx ở `moveStepTimes`, không phát trong anim win) và `winSfx` (phát 1 lần ở `HandleLevelComplete`). Code ở `PetController.UpdateSteps` / `HandleLevelComplete`.
- Gán clip:
  - KnightSlime: `slime_swallow` → `skillFeedback.sfx`, `slime_jump` → `stepSfx`, `slime_win` → `winSfx`.
  - MushroomBuddy: `Mushroom_buff` → `protectFeedback.sfx` (lúc đỡ đạn).
  - RedPhoenix: `phoenix_revive` → `reviveFeedback.sfx` (clip cũ `Red_Phoenxi_Revive` đã mất khỏi project).
  - DominanceDragon: `dragon_win` → `winSfx`; `dragon_roar` vẫn ở skill (user chỉ thay nội dung file).
  - FrostFox: `fox_skill` → **`breathFeedback`** (mới, xem dưới).
- `FrostFoxPetSO`: thêm `breathFeedback` (PetMomentFeedback), phát ở `breathEvent` = `roar_start` trong `onEvent`. **Không đổi hitEvent của skillFeedback** vì `roar_end` còn kích hoạt khiên vỡ + cộng power. `skillFeedback.sfx` để trống.

## 3. Player "Yeah" lúc thắng ⏳ chưa Play test

- `AudioClip/sfx_Player_Yeah.ogg` (0.48s): cắt từ `sfx_Claim_Item.ogg` đoạn 0.13–0.60s, notch các nốt chuông (470/741/929/1108/1478/2529/2988/3288 Hz), lowpass 4.2k ×4, highpass 180, fade, loudnorm -16 LUFS (ffmpeg). File gốc giữ nguyên. Claude không nghe được → user nghe thử.
- `AudioManager.sfxPlayerYeah` (cạnh `sfx_playerDance`); `PlayerController.Win()` phát ngay sau dance; gán trong `Prefabs/Manager/AudioManager.prefab` (Unity tự dọn các field cũ trống `sfxPopup/sfxMove/sfxCombatWin/sfxCombatLose` do user xoá khỏi code, và `sfxWinPopup` cũ trùng `sfxVictory`).

## 4. VFX Spine cho cung/kiếm (bên 2D) → quyết định: KHÔNG thay, chỉ tham khảo

- 2D gửi `Model_Spine/VFX/`: `cung1`, `cung_3`, `cung_4`, `ban_3_mui_ten`, `vet_chem2`, `vet_chem3` (mỗi cái 1 anim `animation`); `vet_chem1` chỉ có png (chưa export).
- User yêu cầu **scene test riêng, không đụng logic gốc** (đã hoàn tác một sửa thử trong `PlayerController.ApplyHeroAsync`).
  - `Scenes/Test/WeaponSpineVfxTest.unity` + `ToolEditor/WeaponSpineVfxBench.cs` (chỉ Editor): dựng hero mặc định (scale 0.7, SlotVFX local 2.86, BowVfxAnchor = BoneFollower `charge_point`), chạy đòn A/B/C/Chest của list weapon giống `PlayerWeaponVFXController` (vfxEvents / releaseVfxEvents / finalReleaseVfxEvents theo `arrow_release`), xem lẻ từng VFX. Không có IK/mũi tên bay/motion.
  - `Gameplay/Player/SpineVfxPlayback.cs`: chạy lại anim Spine mỗi lần bật, tự tắt khi xong (dùng được nếu sau này thay VFX Spine thật).
  - Prefab `Prefabs/Test/SpineVfx/SpineVfx_*.prefab`, weapon copy `Data/Configs/Test/SpineVfx/Weapon_Bow_1_SpineVfx`, `Weapon_Sword_1_SpineVfx`. Script `docs/superpowers/scripts/weapon_spine_vfx_test_setup.cs`.
- Kết luận (user + Claude): test bị lệch; Spine VFX bị chốt cứng thời lượng/quãng bay, sai màu tier → giữ particle hiện tại, dùng Spine làm mẫu nâng cấp. Đánh giá: đẹp nhất `vet_chem1` (chém xanh), `vet_chem2/3` hợp kiếm vàng/đỏ, `cung_3` hợp mũi tên lửa Bow_2; `ban_3_mui_ten` (bay quãng cố định), `cung_4` (1.67s quá dài), `cung1` (đơn giản) không đáng.
- Các file test có thể xoá khi không cần (scene/bench/prefab/weapon copy test).

## 5. VFX tụ lực cung (brief → Codex đã làm) ⏳ chưa Play test, còn 3 điểm mở

- Brief: `docs/superpowers/vfx-briefs/bow_charge/BRIEF_bow_charge_vfx_textures.md` (+ ref_*.png, GIF demo của Codex).
- Codex **không làm theo 6 texture rời** mà làm **flipbook 4×5 (19 frame) tô màu sẵn** mỗi tier, 1 particle, và **tự sửa project**:
  - Thay ruột 3 prefab (giữ tên/GUID): `Bow/Ice/IceAArrowFlash`, `Bow/Fire/FireAccumulation`, `Bow/Light/EnergyAccumulation` (shader `HeroTower/VFX/Particle Blend`, layer VFX, startSize ~10.7).
  - `WeaponDataSO.WeaponAttackVFXEvent`: `fitParticleLifetimeToEvent` + `PrepareParticlePlayback(GameObject)` (đặt startLifetime = autoDisableAfter); `PlayerWeaponVFXController.PlaySequenceVFXAsync` gọi trước SetActive(true); bench cũng gọi.
  - `Weapon_Bow_1..3`: bật flag ở các event tụ lực, `autoDisableAfter` chỉnh để tắt quanh lúc thả tên (vd. đòn B 0.667 → ~0.43).
- Claude đã chuyển (MoveAsset, giữ GUID): texture → `Assets/_Game/Texture/VFX/Weapon/Bow/{Ice,Fire,Light}BowCharge.png`; material → `Assets/_Game/Materials/Particle/Bow/{Ice,Fire,Light}BowCharge_Material.mat`. Android ASTC 8x8, không mipmap.
- **Mở:**
  1. Light (Bow_3) xanh tím gần giống Ice — brief yêu cầu vàng-trắng → nhờ Codex sửa.
  2. Đỉnh to nhất ở giữa thời gian tụ (frame 11/19) rồi co lại lúc thả — brief muốn đỉnh đúng lúc thả → Play test xem có cần sửa.
  3. Kiến trúc: `PrepareParticlePlayback` nằm trong lớp data nhưng sửa ParticleSystem lúc chạy → đề xuất chuyển sang `PlayerWeaponVFXController` (giữ hành vi). **User chưa trả lời.**

## 6. VFX quái Nấm (file tải về) → làm brief Boss Nấm

- Nguồn: `C:\Users\VoTuan\Downloads\drive-download-20261201T064607Z-1-001` (9 PNG nền đen **không alpha**, 3 GIF demo). Chưa đưa gì vào project.
- Quyết định user: **Nam_1 giữ vết chém tím** (đồng bộ với quái theme khác; muốn đổi thì đổi cả loạt). `eff_quai1` để dành nếu sau này nâng cấp chém toàn bộ quái.
- Tham khảo cho sau: `eff2_quai4` (tụ lực Nam_3), `eff_quai2` (chớp nòng Nam_2), `eff_boss2` (Root Lash), `eff_quai4`/vòng xoáy (vùng độc), `eff2_quai3` (Range — user tự làm, không đụng).
- **Boss Nấm:** chọn **tham khảo** (ChatGPT vẽ lại texture rời nền trong) thay vì lấy thẳng. Brief: `docs/superpowers/vfx-briefs/boss_nam_slam/BRIEF_boss_nam_slam_vfx_textures.md` (+ ref: art boss, storyboard, eff_boss2/3/4, style pet đã duyệt). 6 texture: `bossnam_smoke_2x2` (COLOR), `bossnam_rock_2x2` (COLOR), `bossnam_burst` (GREY), `bossnam_groundring` (GREY), `bossnam_leaf_2x2` (COLOR), `bossnam_swirl_2x2` (GREY, tuỳ chọn). Brief dặn ChatGPT **chỉ vẽ PNG, không sửa project**.

## 7. Việc tiếp theo (chat mới)

1. **Khi ChatGPT xong texture Boss Nấm** (bỏ vào `Assets/_Game/Texture/VFX/Enemy/Nam/`): dựng lại `Prefabs/Particle/Combat/Nam/Boss Jump - Nam` (0.3s) và `Boss Slam - Nam` (1.167s = event `quai_nho` + rung `BossSmash`) bằng **script mới**, giữ tên/GUID. ⚠ Không chạy lại `bossnam_vfx_build.cs` (ghi đè chỉnh tay). Material copy từ `M_nam_*`, layer VFX, kiểu CFXR. Test `EnemyAttackPreview` → level thật. Chi tiết: §8 cuối brief.
2. Bow charge: 3 điểm mở ở §5.
3. Play test: mây decor, sfx pet + Fox breath, Yeah lúc thắng, tụ lực cung (cả 3 tier, trong level thật).

## 8. Danh sách file chat này (chưa commit)

- Code mới: `Gameplay/Map/SpineMapDecor.cs`, `Gameplay/Player/SpineVfxPlayback.cs`, `ToolEditor/LevelAuthoring/LevelAuthoringWindow.SpineDecor.cs`, `ToolEditor/WeaponSpineVfxBench.cs`.
- Code sửa: `MapBlockDataSO.cs`, `LevelAuthoringWindow.cs`, `PetDataSO.cs`, `PetController.cs`, `FrostFoxPetSO.cs`, `AudioManager.cs`, `PlayerController.cs` (+ của Codex: `WeaponDataSO.cs`, `PlayerWeaponVFXController.cs`).
  - Lưu ý: `AudioManager.cs`, `UIManager.cs`, `SettingPopup.cs` có sửa song song của user (bỏ `sfxPopup`…) — không phải của Claude.
- Asset: `Cloud_Spine_1..3`, `ThemePalette_1..4`, `Pet_KnightSlime/MushroomBuddy/RedPhoenix/DominanceDragon/FrostFox`, `AudioManager.prefab`, `sfx_Player_Yeah.ogg`, texture/mat bow charge (đã chuyển), 3 prefab tụ lực + `Weapon_Bow_1..3` (Codex), file test Spine VFX (§4).
- Docs/scripts: `cloud_spine_decor_blocks.cs`, `weapon_spine_vfx_test_setup.cs`, `vfx-briefs/bow_charge/`, `vfx-briefs/boss_nam_slam/`.

## 9. Còn mở từ Summary 13

Slime trial `walkSpeed` (đề xuất 5.5, chưa chốt); Play test cooldown Remove Ads; Play test nút Shop → tab Coins; commit `HomePanel.cs`; cập nhật Git for Windows (GCM) nếu Bitbucket lỗi xác thực.

## 10. Mẹo kỹ thuật

- Unity Editor chạy nền → `unity command eval_file` hay báo "Main thread operation timed out after 5000ms" nhưng **script vẫn chạy xong**. Cho script ghi kết quả ra file (`Path.GetTempPath()`), rồi đọc file.
- Tạo prefab/scene tạm: tạo scene additive mới, `SetActiveScene` sang nó trước khi new GameObject → scene Main không bị dirty.
- `git diff/status <path>` với đường dẫn `Gameplay/...` có thể ra rỗng vì index lưu `GamePlay/` (khác hoa thường) → dùng đúng `GamePlay/` khi lọc.
