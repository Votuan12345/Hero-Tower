# Phase Door Tutorial Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans (Native, user đã chọn "code đi"). Steps dùng checkbox.

**Goal:** Tutorial chỉ tay vào cửa thoát phase ở phase 1 của 1 level cố định, chạy 1 lần.

**Architecture:** `PhaseDoorTutorialManager` (khuôn `TeleportTutorialManager`) được `GameManager.PhaseExitRevealFlowAsync` gọi trực tiếp thay cho camera reveal khi pending → giữ `IsPhaseExitRevealRunning` suốt tutorial.

**Tech Stack:** Unity, UniTask, `TutorialTargetingUtility`, `TutorialOverlay`.

**Spec:** `docs/superpowers/specs/2026-10-28-phase-door-tutorial-design.md`

## Global Constraints
- Không commit (user tự commit). Sửa đúng chỗ, giữ style file.
- Không EditMode test (luồng UI/camera/scene, Unity MCP mất kết nối) → kiểm bằng Play test.

## Review Focus
- Restart/Home giữa tutorial → overlay ẩn, input mở lại, cờ KHÔNG lưu.
- `ResumeAfterPhaseGoal` bật input player → tutorial phải khoá lại ngay trước khi focus.
- Player chạm node khác ngoài cửa (overlay blocksRaycasts) → không được lọt.
- Level không phải `tutorialLevelId` / phase ≠ 0 / đã done → luồng cũ y nguyên.

---

### Task 1: Cờ save
**Files:** Modify `Data/Runtime/PlayerData.cs`
- [ ] Thêm `isPhaseDoorTutorialDone` (field sau `isLeverTutorialDone`), property `IsPhaseDoorTutorialDone`, reset `false` trong khối reset.

### Task 2: PhaseDoorTutorialManager
**Files:** Create `Manager/Tutorial/PhaseDoorTutorialManager.cs`
**Produces:** `bool HasPendingTutorial(int phaseIndex)`, `UniTask PlayAsync(DoorEntity door, CancellationToken token)`.
- [ ] Fields: `tutorialLevelId = 5`, overlay, worldCamera, cameraController, player, `focusDuration = 0.25f`, `highlightPadding = (70,70)`.
- [ ] `PlayAsync`: khoá HUD/player/camera → `WhenAll(Focus camera, door.WaitForOpenAsync())` → `FocusHighlightWaitSelectionAsync` (focusDuration 0 vì đã focus) chờ `NodeId == door.OccupiedNode.NodeId` → lưu cờ; finally Hide + mở input.

### Task 3: GameManager
**Files:** Modify `Manager/GameManager.cs`
- [ ] Field `phaseDoorTutorialManager` + property.
- [ ] Trong `PhaseExitRevealFlowAsync`: pending → `door.Open()`, `player.ResumeAfterPhaseGoal()`, `await PlayAsync`; ngược lại luồng cũ.
- [ ] Play test: level 5 phase 1 (tutorial), phase 2 (không), chơi lại level 5 (không), Restart giữa tutorial.
