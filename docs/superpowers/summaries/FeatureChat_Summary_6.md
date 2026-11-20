# Feature Chat Summary 6 — Pet polish: Bước 0 + Frost Fox

Session 2026-11-19, nhánh `relic-system`. Nối tiếp `FeatureChat_Summary_4.md` (Pet) / `_5` (Hero skin). User tự commit.

## Bước 0 (xong, chưa play test)
- 6 prefab spine pet: `Prefabs/Pet/Pet_{KnightSlime,MushroomBuddy,FrostFox,MiniReaper,DominanceDragon,RedPhoenix}.prefab` (root + child `Model` SkeletonAnimation).
- 6 SO: gán `visualPrefab`, icon (`Model_Spine/Pet/icon_*.png`), tên anim khớp spine (chữ thường), tên + skill tiếng Anh.
- `PetDatabase` chỉ còn 6 con (Ice Scorpion / Lucky Cat giữ file, bỏ khỏi list).
- Anim trống (chờ art): Slime/Mushroom idle; win của Dragon/Reaper (đang ở skeleton riêng `*_win`) và Phoenix. Dragon move = idle; Reaper skill = `move`.
- Gửi art: event `hit` cho swallow/protect/move(Reaper)/roar/revive; gộp win vào file chính; Fox: gộp còn 1 `roar_start` (tiếng gầm dài), sửa `updrade_skill`.

## Frost Fox feeling (xong, chưa play test)
- Spec `specs/2026-11-19-frost-fox-feeling-design.md`, plan `plans/2026-11-19-frost-fox-feeling.md`.
- `IPetActor`: `PlayAnimAsync(..., onEvent)`, `GetBonePoint(bone, offset)`, `HasAnimEvent(role, event)`. `PetVfx.Spawn` có overload rotation.
- `FrostFoxTalent`: mỗi `roar_start` → hơi phun ở miệng (`fox_head_3` + offset) + tuyết bay vào hero; lần đầu spawn khiên lớn dần theo thời gian (`FrostShieldScale`); `roar_end` (= `skillFeedback.hitEvent`, fallback 1.17s) → khiên vỡ (`ShieldComplete`), +10, popup, rung + LightHit.
- VFX `Prefabs/Pet/Vfx/FrostFox_{Breath,SnowFly,ShieldForm,ShieldComplete}` ghép Epic Toon FX (bỏ Light, sorting 50). Scale/offset chỉnh khi play test.
- Test EditMode Pet 49/49.

## Còn mở
- Play test Frost Fox (spec §Kiểm tra) + chỉnh `mouthOffset`, scale VFX.
- Minor: xoay hơi thở dùng Atan2 nếu cáo đứng phải hero; GetBonePoint trễ 1 frame; khiên form tắt cụt 1 frame.
- Pet tiếp theo: làm từng con theo cùng khung (onEvent + VFX riêng).

## Pet follow / sorting + Player speed (2026-11-19, chưa play test)
- Model 6 prefab pet scale 0.7.
- `PetDataSO` thêm `followOffset` (-1.5,0; tự lật để luôn sau lưng player), `followSmoothTime` 0.15, `moveAnimSpeed` 5. Field follow trên PetController (scene) đã bỏ.
- PetController: vẫn SmoothDamp (user đồng ý: pet đuổi kịp player nhanh); quay mặt theo `player.IsFacingRight` khi không bận skill; anim move `timeScale = |v| / moveAnimSpeed` kẹp `moveAnimTimeScaleRange` (0.6–2.5); sorting = layer player, order player + 1 mỗi frame.
- Player (`PlayerMovementController`): bỏ `moveDuration` + `durationScale`; thời gian = độ dài đường / `GetMoveSpeedForPath` (moveSpeed 7.75 + boost đường dài); DOMove theo `moveSpeed`; `moveAnimSpeed` 7.75 → `PlayerSpineAnimator.SyncMoveTimeScale`. Thêm `IsFacingRight` (Movement + PlayerController), `PlayerSpineAnimator.MainRenderer`.
- Cần gửi note cho chat refactor (đã đưa user).

## Frost Fox VFX v2 + trail (2026-11-19, chưa play test trong level)
- GD: khiên hình tuyết thu nhỏ vào tâm player rồi +10 → `FrostRoarVfx` (dùng chung talent + preview): roar_start → hơi phun + quả cầu băng + khiên lớn dần; roar_end → khiên co vào tâm (`shieldCollapseDuration` 0.25, ease-in, test `FrostShieldCollapse_*`) → burst → `burstFeedback` (rung + LightHit) + +10. `skillFeedback` không rung nữa.
- Trail chung: `PetDataSO.moveTrailVfx` + `trailOffset`; PetController bật/tắt phát hạt khi di chuyển (tắt khi đứng, skill, thắng); sorting theo pet.
- `PetVfx.MatchSorting(instance, reference)`: sortingOrder trên prefab = độ lệch so với renderer player/pet (âm = sau lưng). Khiên (Glow, Snowflake) −1 = sau hero; còn lại +2; trail −1 sau pet.
- VFX tự dựng bằng shader `HeroTower/VFX/Particle Blend` + texture Epic Toon FX: `Materials/Particle/Pet/M_Frost_*`, prefab `Prefabs/Pet/Vfx/FrostFox_{Trail,Breath,SnowFly,ShieldForm,ShieldComplete}`. Script dựng lại: `docs/superpowers/scripts/frostfox_vfx_build.cs` (eval_file; hệ số K = 3.5 theo tỉ lệ hero ~4.6 đv).
- Mouth: bone `fox_head_4` offset (0.08, 0.02) (head_3 là gốc cổ).
- Scene preview `Scenes/PetVfxPreview.unity` + `ToolEditor/PetVfxPreviewer.cs` (Play: cáo chạy + gầm lặp; runDistance 0 = chỉ gầm). Game view dọc (aspect 0.5625).
- 2026-11-19 (sau): ShieldForm đổi sang **gió cuộn** — script riêng `docs/superpowers/scripts/frostfox_shield_wind_build.cs` (chỉ ghi đè ShieldForm): 3 vòng gió ellipse (Trails, renderMode None) xen kẽ trước/sau hero (+2/−1), tuyết cuốn, quầng lạnh −2. User tự chỉnh các prefab VFX khác → KHÔNG chạy lại `frostfox_vfx_build.cs` (ghi đè cả 5 prefab).
- Ring không to thêm khi tăng size: do `Max Particle Size` 0.5 (≤ nửa màn hình) → đã đặt 5 cho mọi renderer 5 prefab FrostFox (chỉ sửa field này).

## Knight Slime VFX (2026-11-19, chưa play test trong level)
- Bước chân chung: `PetDataSO.stepVfx/stepOffset/moveStepTimes` (giây trong vòng anim move); `PetController.UpdateSteps` dùng `PetStepClock.CountCrossed` (test `PetMotionMathTests`). Slime: `moveStepTimes = [0.8]` (jump_move chạm đất 0.8/0.9s) → `Slime_Ripple` (gợn nước ellipse sau lưng −1 + giọt bắn).
- Nuốt: `SlimeSwallowVfx` (KnightSlimePetSO.cs, dùng chung PetController + preview). Đổi thứ tự: anim swallow + gió hút (`Slime_Suck`, bám miệng `slime_mouth_2`) + viên sáng bay CÙNG LÚC; viên sáng bay cong (`PetArc`, `orbArcHeight` 4) theo `orbFlySpeed` 14, tối đa `orbMaxFlyTime` 0.9 (kịp trước lúc nuốt); hit (chưa có event) `fallbackHitDelay` 1.1 (thân phình max 1.07 → co 1.17) → `Slime_Gulp` + popup. `orbFlyDuration` bỏ.
- Trail `Slime_Trail` (bong bóng nhẹ). Script dựng: `docs/superpowers/scripts/slime_vfx_build.cs` (ghi đè 5 prefab Slime_*).
- Preview tổng quát: `PetVfxPreviewer.pet` (PetDataSO; FrostFox → gầm, KnightSlime → nuốt từ `killOffsets`).
- Art: thêm event `hit` vào `swallow` (~1.1s) và `land` vào `jump_move` (0.8s) nếu muốn chính xác.
- Win (2026-11-19): `LevelCompleteEvent` → `PetController.CancelKillReactions(flushGains: true)`: cắt phản ứng nuốt đang chạy (gió/viên sáng huỷ), popup +N hiện ngay, sang anim win; giết quái sau khi thắng chỉ hiện popup. `BeginRun` cũng huỷ (không flush) → hết lỗi popup lọt sang lượt mới. Bước chân chung cho anim win: `winStepVfx` (trống = stepVfx) + `winStepTimes`; slime `[0.6, 1.233]` → `Slime_WinLand` (3 vòng gợn, giọt, sao vàng, lấp lánh) — script `slime_win_vfx_build.cs` (chỉ ghi đè Slime_WinLand). Preview có đoạn win (`winDuration`).
