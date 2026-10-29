# Phase Door Tutorial — Design (short)

Ngày: 2026-10-28 · Branch `relic-system` · Kích thước: thay đổi nhỏ.

## Mục đích
Level nhiều phase: người chơi chưa biết phải **tap vào cửa thoát phase** (mở sau khi xong goal phase) để sang phase tiếp. Thêm tutorial chỉ tay vào cửa, chạy 1 lần.

## Phạm vi
- Gắn cứng 1 level (`tutorialLevelId`, Inspector), chỉ **phase 1** (`CurrentPhaseIndex == 0`), chỉ khi `PlayerData.IsPhaseDoorTutorialDone == false`.
- Non-goal: không có text/popup giải thích; không chạy ở phase 2/3; không áp dụng cửa lever thường.
- Anti-goal: camera bị giật (lia tới cửa → lia về → lia lại); popup Relic chen vào giữa tutorial.

## Approaches
- **A (chọn):** tutorial chạy bên trong `GameManager.PhaseExitRevealFlowAsync`, giữ `IsPhaseExitRevealRunning = true` suốt tutorial → hàng chờ Idle của Relic (Debt/Popup/Last Resort) bị chặn sẵn, không race.
- B: tutorial tự nghe `IdleStateEntered` như Teleport — bỏ vì popup relic cuối phase 1 có thể chen vào, phải viết thêm chặn.

## Luồng (Cách A)
Trong `PhaseExitRevealFlowAsync`, sau khi tìm được `door`:
- **Có tutorial pending:** `door.Open()` (không `RunCameraFocusAsync`, không nút Skip) → `player.ResumeAfterPhaseGoal()` (Idle) → `DoorTutorialManager.PlayAsync(door, ct)`:
  1. Khoá HUD / player / camera input.
  2. Camera focus cửa song song với anim mở cửa; chờ cả 2 xong (`door.WaitForOpenAsync()`).
  3. `TutorialTargetingUtility.FocusHighlightWaitSelectionAsync` (khoanh node cửa + bàn tay, `blocksRaycasts`), mở input player, chờ `PlayerTargetSelectedEvent.NodeId == door node`.
  4. Lưu `IsPhaseDoorTutorialDone = true`; finally: Hide overlay, mở lại input camera/player/HUD.
- **Không pending:** giữ nguyên luồng cũ (`RevealPhaseExitAsync` + `ResumeAfterPhaseGoal`).
- `SetGameplayHudInputEnabled(true)` ở cuối flow giữ như cũ.

## Quyết định của mình (bạn kiểm tra)
- `tutorialLevelId` mặc định 5 (level 3 phase đầu tiên) — bạn chỉnh trong Inspector.
- Restart/Home giữa tutorial → huỷ, **không** đánh dấu done (lần sau gặp lại).
- Player chết trước khi tới cửa: flow đã return sớm như cũ → tutorial không chạy.
- Overlay/padding/focus duration là field Inspector giống `TeleportTutorialManager`.
- Cờ save mới `isPhaseDoorTutorialDone` trong `PlayerData` (+ reset cùng các cờ tutorial khác).

## File dự kiến
- Mới: `Manager/Tutorial/PhaseDoorTutorialManager.cs`.
- Sửa: `Data/Runtime/PlayerData.cs`, `Manager/GameManager.cs` (field + property + nhánh trong reveal flow).
- Scene (bạn làm): thêm component vào GO chứa các tutorial manager, gán overlay/camera/player, gán vào `GameManager`.
