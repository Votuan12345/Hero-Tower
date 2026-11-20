# Red Phoenix — feeling "Rebirth" (spec)

2026-11-20. Brief texture: `docs/superpowers/vfx-briefs/phoenix/BRIEF_phoenix_vfx_textures.md` (đặt trước). User chọn: **hero bay lên rồi đáp**, **camera zoom gần + chậm nhẹ**, **~2.5s**.

## 1. Mục đích
Giữ luật: hồi sinh 1 lần/level khi hero chết (`IPetDeathGuard`, `GameManager.HandleLevelFailed` → `ReviveFlow.RunPetReviveAsync`). Thêm cảm giác "được phượng hoàng cứu": thiêng, ấm, mạnh.

## 2. Hiện trạng
- `PetController.PlayReviveAsync`: anim `revive` (0.967s, không event, fallback hit 0.3s) → hit: spawn `reviveVfx` (trống) + `onHit` (ReviveFlow: `player.Revive`, `ShowRevivePowerVFX`, mở HUD, popup +N).
- Spine phoenix: `idle`, `fly`, `revive` (0–0.17 thu người, ~0.2 đổi mặt vui, 0.43→0.97 cánh dang to ×1.3, thân bay lên). Không có win.

## 3. Hướng phụ thuộc
`ReviveFlow` (Gameplay/Level) → `PetController` (IPetActor) + `PlayerController` + `CameraController`. Không chạm UI. Phần hình ảnh gom vào `PhoenixRebirthVfx` (class thường, dùng chung với preview), dữ liệu ở `RedPhoenixPetSO`.

## 4. Thiết kế (~2.5s)
| t | Diễn |
|---|---|
| 0 | Hero vừa ngã (DeadState). Phượng hoàng bay mượt tới trên đầu hero (`hoverOffset` (0, 2.6), 0.35s). Camera lia + zoom gần hero ×0.75 (0.5s, InOutSine). `Time.timeScale` = 0.65. Quầng vàng tụ (`gatherVfx`) quanh phượng hoàng. |
| 0.35 | Anim `revive` (×1, đã bị chậm theo timeScale). Lông lửa rơi lả tả xuống hero (`featherRainVfx`, ~1s). |
| hit (~0.6 anim) | Cột sáng (`pillarVfx`) + sunburst xoay + **đôi cánh lửa lớn** sau lưng hero (`wingsVfx`) loé lên. Hero **được nâng lên** `liftHeight` 1.2 trong `liftDuration` 0.6s (ease out). |
| +0.6 | Ở đỉnh: `Revive` (luật như cũ: power, HUD, popup +N), crest bật trên đầu, flash + vòng sóng (`rebirthBurstVfx`), camera giật ra nhẹ ×1.05. `Time.timeScale` về 1. |
| +0.6 → +0.95 | Hero đáp nhẹ xuống (0.35s, ease in), bụi sáng khi chạm. Camera về follow 1.1s InOutSine + trả zoom. Phượng hoàng bay về chỗ follow. |

- **Nâng hero:** thêm `PlayerController.SetVisualLift(float height)` — dịch riêng phần visual (model) theo trục y, không đụng vị trí logic/node; `Revive`/reset đặt lại 0.
- **TimeScale:** chỉ đặt khi đang 1 và trả về 1 trong `finally` nếu vẫn là giá trị mình đặt (không đè popup đang pause).
- **Huỷ (Restart):** `finally` trả timeScale, lift = 0, camera do `ResetCamera` lo.
- **Aura:** lông lửa nhỏ bay lơ lửng + đốm sáng vàng quanh thân. **Trail (fly):** lửa vàng + lông lửa rơi + tàn lửa (sáng, không khói).

## 5. Data mới `RedPhoenixPetSO`
`hoverOffset`, `hoverFlyDuration`, `liftHeight`, `liftDuration`, `dropDuration`, `slowTimeScale` 0.65, camera (`cameraZoom` 0.75, `cameraZoomDuration`, `cameraBurstZoom` 1.05, `cameraReturnDuration` 1.1, ease), VFX `gatherVfx`, `featherRainVfx`, `pillarVfx`, `wingsVfx`, `rebirthBurstVfx`, `landVfx` (giữ `reviveVfx` cũ = burst).

## 6. Giữ nguyên hành vi
Luật hồi sinh không đổi (1 lần/level, revivePower, không tính thua). Khác: hồi sinh xảy ra muộn hơn ~1s (sau màn diễn) — HUD vẫn khoá tới lúc đó như hiện tại.

## 7. Kiểm tra
- EditMode: logic thuần mới (vd. `PhoenixMath.LiftCurve`) + Pet tests xanh; full test.
- Preview `PetVfxPreview` (hero giả ngã → hồi sinh) + Play test: chết do quái / bẫy / Boss, chết lần 2 (không hồi sinh), Restart giữa lúc diễn, popup mở được sau đó (timeScale đúng).
- VFX dựng tạm bằng texture có sẵn (dragon_flame/ember, pet_ring/sparkle) tới khi có `phoenix_*`.
