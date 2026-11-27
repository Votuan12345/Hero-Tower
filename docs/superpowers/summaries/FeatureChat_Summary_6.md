# Feature Chat Summary 6 — Pet polish (Bước 0, follow, Frost Fox, Knight Slime)

Session 2026-11-19 → 20, nhánh `relic-system`. Nối tiếp `FeatureChat_Summary_4.md` (Pet + Feeling) và `_5` (Hero skin). **Đọc file này trước khi làm tiếp pet.**

Nguyên tắc: `C:\Users\VoTuan\.claude\principles\code-architecture-principles.md`. User tự commit. Toàn bộ chat này đã được user commit ở `b07916d1` ("Pet, Skin, Shop").

## 0. Trạng thái cuối chat

| Phần | Code | Test EditMode | Soi preview | Play test trong level |
|---|---|---|---|---|
| Bước 0: 6 pet thật vào DB | xong | — | — | chưa |
| Follow / sorting / facing pet + player chạy theo speed | xong | Pet OK; full suite **chưa xác nhận** (timeout) | — | user thử "tạm ổn" |
| Frost Fox VFX (trail, roar, khiên gió cuộn, +10) | xong | Pet 63/63 | OK | user thấy "tạm ổn" |
| Knight Slime VFX (gợn nước, hút, viên sáng, ực, win) | xong | Pet 63/63 | OK | chưa |

Mục tiêu (user chốt): làm **từng pet một, thật chỉn chu** (anim + VFX + feeling). Thứ tự còn lại đề xuất: **Mushroom → Mini Reaper → Dominance Dragon → Red Phoenix**. Mô tả GD từng pet: sheet "Pet" trong `C:\Users\VoTuan\Downloads\Count and Conquer_Hero Power-Weup.xlsx` (đọc bằng `python -I` + `sys.stdout.reconfigure(encoding='utf-8')`).

## 1. Bước 0 — dữ liệu 6 pet

- Prefab `Prefabs/Pet/Pet_{KnightSlime,MushroomBuddy,FrostFox,MiniReaper,DominanceDragon,RedPhoenix}.prefab`: root + con `Model` (SkeletonAnimation, **scale 0.7**). Art mặc định quay **trái** (`artFacesRight = false`).
- `PetDatabase` chỉ 6 con; Ice Scorpion / Lucky Cat giữ SO + code nhưng bỏ khỏi list (save cũ trang bị 2 con này → `Find` null → không có pet, không lỗi).
- Tên + skill **tiếng Anh**: Knight Slime/Devour, Mushroom Buddy/Guardian, Frost Fox/Empower, Mini Reaper/Soul Harvest, Dominance Dragon/Scorched Earth, Red Phoenix/Rebirth.
- Tên anim = tên spine (chữ thường). Dragon move = idle (bay tại chỗ), idleExtra `yawn`. Reaper skill = `move` (chưa có Dominance).
- **Gửi art:**
  - thêm event `hit` vào `swallow` (~1.1s), `protect`, `move` (Reaper), `roar`, `revive`;
  - thêm event chạm đất vào `jump_move` (0.8s);
  - gộp win của Dragon/Reaper (đang ở skeleton riêng `*_win`) vào file chính; Phoenix chưa có win; Slime/Mushroom chưa có idle (user đang order);
  - Fox: gộp còn **1** `roar_start` (1 tiếng gầm dài), sửa tên `updrade_skill`.

## 2. Follow / sorting / facing (chung mọi pet)

- `PetDataSO` (ô chỉnh từng con):
  - `followOffset` (x âm = sau lưng, tự lật theo hướng player); Fox −3, Slime −2.7 (user chỉnh);
  - `followSmoothTime` 0.15 (vẫn SmoothDamp — user đồng ý: player nhanh thì pet nhanh theo);
  - `moveAnimSpeed`: tốc độ anim move ở 1× → `timeScale = |v| / moveAnimSpeed`, kẹp `moveAnimTimeScaleRange` (0.6–2.5) trên PetController.
- PetController:
  - quay mặt theo `player.IsFacingRight`, trừ lúc bận skill (giữ hướng skill đặt);
  - sorting = layer của player, order player + 1, cập nhật **mỗi frame** (player đổi sorting theo node).
- Field `followOffset` / `followSmoothTime` cũ trên PetController (scene) đã bỏ.

## 3. Player chạy theo speed (PlayerMovementController)

- Bỏ `moveDuration`, `GetMoveDurationForPath`, `PreparedMove.DurationScale` + phần `rescale/referenceLength` trong `BuildMove`.
- Thời gian = `WorldPathUtility.Length(path) / GetMoveSpeedForPath(nodePath)` (`moveSpeed` 7.75 + tăng tốc đường dài có sẵn), giữ min `minTrimmedMoveDuration`; `MoveToWorldPositionAsync` dùng `distance / moveSpeed`.
- `moveAnimSpeed` 7.75 → `SyncMoveAnim` trong `OnUpdate` 3 tween → `PlayerSpineAnimator.SyncMoveTimeScale` (chỉ đổi `TimeScale` track move hiện tại, bỏ qua track đang pause).
- Thêm `IsFacingRight` (Movement + PlayerController), `PlayerSpineAnimator.MainRenderer`.
- Note cho chat refactor đã đưa user.

## 4. Khung VFX pet (dùng lại cho các con sau)

- `IPetActor` thêm: `PlayAnimAsync(..., onEvent)` (báo mọi event spine của track entry, lỗi callback chỉ log), `GetBonePoint(bone, localOffset)` (theo bone xoay/flip), `HasAnimEvent(role, event)` (log nhắc 1 lần), `PlayFeedback(PetMomentFeedback)`.
- `PetVfx`: `Spawn(..., rotation)`, `FlyAsync(..., sortingReference)`, **`MatchSorting(instance, reference)`**: `sortingOrder` trên prefab = **độ lệch so với renderer player/pet** (âm = vẽ sau lưng). Chỉ gọi 1 lần cho mỗi instance mới.
- `PetDataSO`:
  - Trail: `moveTrailVfx`, `trailOffset` — bật phát hạt khi di chuyển, tắt (StopEmitting) khi đứng / skill / thắng; sorting theo pet.
  - Bước chạm đất: `stepVfx`, `stepOffset`, `moveStepTimes` (giây trong vòng anim move); win: `winStepVfx` (trống = `stepVfx`), `winStepTimes`. Đếm mốc bằng `PetStepClock.CountCrossed` (thuần).
- `PetMotionMath.cs`: `PetStepClock`, `PetArc` (đường cong Bezier + `FlightTime` theo speed có trần). Test `PetMotionMathTests`.
- Logic hình ảnh từng pet đặt trong class thuần dùng chung cho talent và preview: `FrostRoarVfx`, `SlimeSwallowVfx`.
- **Shader:** VFX tự dựng bằng `HeroTower/VFX/Particle Blend` (cộng sáng = SrcAlpha/One, alpha = SrcAlpha/OneMinusSrcAlpha) + texture `Assets/Epic Toon FX/Textures`. Material `Materials/Particle/Pet/M_Frost_*`, `M_Pet_*`.
- **Tỉ lệ:** hero ≈ 4.6 đơn vị (scale 0.7), cáo ≈ 3.2; camera game rất lớn → đặt **Max Particle Size = 5** (mặc định 0.5 = tối đa nửa màn hình, tăng size sẽ "không có tác dụng").
- Emitter Velocity Mode = Transform là đúng (pet di chuyển bằng transform). Trail dùng Rate over **Time** (Rate over Distance sẽ rải vệt khi pet snap).

## 5. Frost Fox

- Luồng: cáo quay về hero → `updrade_skill`:
  - `roar_start`: hơi gió + tuyết phun từ miệng (bone **`fox_head_4`**, offset (0.08, 0.02)) vào hero + quả cầu băng bay sang; lần đầu spawn khiên, lớn dần theo **thời gian** (`FrostShieldScale.Evaluate`, 0.3→1 trong 0.85s) → chạy được với 1 hay 3 event;
  - `roar_end` (= `skillFeedback.hitEvent`, fallback 1.17s): khiên **co vào tâm** hero (`shieldCollapseDuration` 0.25, ease-in, `FrostShieldScale.Collapse`) → `ShieldComplete` vỡ → `burstFeedback` (rung + LightHit) → **+10** + popup (đúng GD: "khiên thu nhỏ dần vào tâm rồi +10").
- Khiên = **gió cuộn** (user chọn thay bông tuyết tròn): 3 vòng gió ellipse (Trails, renderMode None) xen kẽ trước/sau hero, tuyết cuốn, quầng lạnh sau lưng.
- Prefab `Prefabs/Pet/Vfx/FrostFox_{Trail,Breath,SnowFly,ShieldForm,ShieldComplete}` — **user đã chỉnh tay** một số.
- Spec `specs/2026-11-19-frost-fox-feeling-design.md`, plan `plans/2026-11-19-frost-fox-feeling.md` (bản đầu; v2 làm theo trao đổi).

## 6. Knight Slime

- Đi (nhảy): `moveStepTimes = [0.8]` (jump_move chạm đất 0.8/0.9s) → `Slime_Ripple` (gợn nước ellipse dưới đất, giọt bắn — kiểu Columbina). Trail `Slime_Trail` (bong bóng nhẹ).
- Giết quái (`PlayKillReaction`): anim `swallow` + gió hút `Slime_Suck` **bám miệng** (`slime_mouth_2`) + viên sáng vàng `Slime_Orb` bay **cong** (`orbArcHeight` 4, `orbFlySpeed` 14, trần `orbMaxFlyTime` 0.9, so le `orbStagger`) **cùng lúc**; ực ở `fallbackHitDelay` 1.1 (thân phình max 1.07 → co 1.17) → `Slime_Gulp` + popup +N. Bỏ `orbFlyDuration`.
- Thắng: `LevelCompleteEvent` → `CancelKillReactions(flushGains: true)` cắt phản ứng nuốt, popup +N hiện ngay, sang `jump_win`; giết sau khi thắng chỉ popup. `BeginRun` huỷ không flush (hết lỗi popup lọt sang lượt mới).
- Win: `winStepTimes = [0.6, 1.233]` → `Slime_WinLand` (3 vòng gợn xanh/trắng/vàng, giọt, sao vàng bắn cao, lấp lánh).

## 7. Scene preview + script dựng VFX

- `Scenes/PetVfxPreview.unity` + `ToolEditor/PetVfxPreviewer.cs` (#if UNITY_EDITOR): kéo SO pet vào ô `pet` → Play: chạy qua lại (trail, bước) → skill (Fox gầm / Slime nuốt từ `killOffsets`) → win (`winDuration`). `runDistance = 0` = bỏ đoạn chạy; `timeScale` để xem chậm.
- Soi tự động: `unity command editor_focus` → `capture_game_view --result-only` (base64 PNG) → ghép montage bằng PIL. **Game view dọc (aspect 0.5625)**, ảnh 1280×720 bị kéo giãn. Editor ở nền thì Time đứng ở frame 1 → luôn `editor_focus` trước.
- Script dựng (`unity command eval_file`), mỗi script chỉ ghi đè prefab của nó:
  - `docs/superpowers/scripts/frostfox_vfx_build.cs` — 5 prefab FrostFox → **KHÔNG chạy lại** (user đã chỉnh tay);
  - `frostfox_shield_wind_build.cs` — chỉ `FrostFox_ShieldForm`;
  - `slime_vfx_build.cs` — 5 prefab Slime_* + gán SO;
  - `slime_win_vfx_build.cs` — chỉ `Slime_WinLand`.
- Ảnh preview: `docs/superpowers/testing/{frostfox_vfx_preview,frostfox_shield_wind_preview,slime_vfx_preview}.png`.

## 8. Còn mở

1. **Play test trong level:** Fox (miệng, khiên gió, +10 lúc vỡ, trail, sorting qua cửa/tầng); Slime (gợn khi đáp, nuốt nhiều quái, quái xa, win ở EndRoom, Restart giữa lúc nuốt); player chạy theo speed (chỉnh `moveSpeed` trong `Player.prefab`).
2. **Full EditMode suite** chưa xác nhận sau khi sửa PlayerMovementController (run 600s timeout khi Editor ở nền) — chạy lại khi Editor focus.
3. Minor: xoay hơi thở (FromToRotation có thể lật trục Y nếu cáo đứng bên phải hero → Atan2 quanh Z); `GetBonePoint` trong Spine event trễ 1 frame; khiên đang hình thành tắt cụt 1 frame lúc co (che bằng ShieldComplete).
4. Pet tiếp theo theo GD: Mushroom (Protect: phình mũ nấm chặn đạn), Mini Reaper (tia sáng tím, 3 quái thành luồng sáng tím bay về player), Dragon (rống phá thùng nổ + VFX buff player), Phoenix (Revive dang cánh phát sáng, player bay lên đứng dậy).
5. Từ Summary_4 vẫn mở: mua pet (coin / IAP), analytics pet, PowerBalancer có pet.

## 9. Mẹo Unity CLI (bổ sung)

- `unity recompile --project-path <path>` (không nhận path dạng positional). Lệnh hay báo "Main thread operation timed out" / "Network error" khi Editor ở nền nhưng **thường vẫn chạy** → kiểm file trên đĩa, `unity status --until-ready`, `editor_focus` rồi chạy lại.
- `eval_file`: `System.Func` tối đa 16 tham số; Unity null với `??` trên `UnityEngine.Object` không an toàn → dùng `!= null`.
- Mở scene khác chỉ khi scene hiện tại không dirty; trả lại `Main.unity` khi xong.
