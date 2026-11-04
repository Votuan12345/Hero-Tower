# LevelTimer Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Đồng hồ level thuộc Gameplay (`LevelTimer`), InGameUI chỉ hiển thị qua EventBus.

**Architecture:** `LevelTimer` C# thuần do GameManager sở hữu và `Tick` trong `Update`; raise `LevelTimerChangedEvent`; InGameUI subscribe để vẽ.

**Tech Stack:** Unity 6000.0, C#, UniTask/DOTween/ZString có sẵn, NUnit EditMode.

**Spec:** `docs/superpowers/specs/2026-11-03-level-timer-design.md`

## Global Constraints
- Gameplay (`Manager/GameManager`, `Manager/RelicManager`, `Gameplay/*`) không gọi API đồng hồ của InGameUI.
- Không comment thừa; không commit (user tự commit) → báo file.
- Revive tối thiểu 30 s (`MinReviveCountdownSeconds`), M10 giữ nguyên.

## Review Focus
- Tick với deltaTime lớn (lag spike) vượt quá Remaining → Remaining = 0, Expired đúng 1 lần (test Task 1).
- Tick khi Paused/Stopped/Expired → không đổi gì, không raise (test Task 1).
- Start lại khi đang chạy (qua phase) → Remaining reset, không Expired cũ (test Task 1).
- InGameUI enable lại giữa level → vẽ đúng state hiện tại (Task 3, Play check).
- Expired → root vẫn hiện 00:00 tới khi Stop (test Task 1 state Expired; Task 3 UI).

---

### Task 1: LevelTimer + event

**Files:** Create `Assets/_Game/Scripts/Gameplay/Level/LevelTimer.cs`; Modify `Assets/_Game/Scripts/Gameplay/GameEvents.cs`; Test `Assets/_Game/Scripts/ToolEditor/Editor/Tests/Level/LevelTimerTests.cs`.

**Produces:**
- `namespace HeroTower.Level`: `public enum LevelTimerState { Stopped, Running, Paused, Expired }`; `public sealed class LevelTimer` với `float Remaining`, `LevelTimerState State`, `bool IsRunning`, `event Action Expired`, `Start(float)`, `Stop()`, `Pause()`, `Resume()`, `EnsureAtLeast(float)`, `Tick(float)`.
- `HeroTower.Events.LevelTimerChangedEvent { float Remaining; LevelTimerState State; }` — raise khi State đổi hoặc `CeilToInt(Remaining)` đổi.

- [ ] Tests (`HeroTower.Tests.Level.LevelTimerTests`): `Start_Running_RemainingSet`; `Start_ZeroOrNegative_Stopped`; `Tick_CountsDown`; `Tick_PastZero_ExpiresOnce` (Tick 100 trên 10 s → Remaining 0, Expired gọi 1 lần, Tick tiếp không gọi lại); `Pause_TickDoesNotCount_ResumeContinues`; `EnsureAtLeast_Stopped_StartsMin`; `EnsureAtLeast_RemainingBelowMin_RestartsMin`; `EnsureAtLeast_RemainingAboveMin_ResumesKeepsRemaining`; `ChangedEvent_OnlyWhenDisplaySecondChanges` (Start 10 → 1 event; Tick 0.3 ×3 → 0 event thêm (ceil vẫn 10); Tick 0.2 → 1 event (ceil 9)).
- [ ] Implement; chạy filter `HeroTower.Tests.Level` → PASS.

### Task 2: GameManager + RelicManager

**Files:** Modify `Manager/GameManager.cs`, `Manager/RelicManager.cs`.
- [ ] GameManager: `private readonly LevelTimer _levelTimer = new();`, `public LevelTimer LevelTimer => _levelTimer;`; Awake `_levelTimer.Expired += HandleLevelTimeUp;`; `private void Update() => _levelTimer.Tick(Time.deltaTime);`; thay StartCountdown→`Start(_currentConfig.timerSeconds)`, StopCountdown ×4→`Stop()`, PauseCountdown→`Pause()`, EnsureCountdownAtLeast→`EnsureAtLeast(MinReviveCountdownSeconds)`.
- [ ] RelicManager 4 lời gọi → `GameManager.Instance?.LevelTimer.Pause()/Resume()`.

### Task 3: InGameUI hiển thị

**Files:** Modify `UI/InGameUI.cs`.
- [ ] Xoá `_levelCountdown`, `StartCountdown/StopCountdown/PauseCountdown/ResumeCountdown/EnsureCountdownAtLeast/IsCountdownPaused`, `_levelCountdown?.Dispose()`; `OnDisable` chỉ tắt blink.
- [ ] Subscribe `LevelTimerChangedEvent` → `RenderTimer(float remaining, LevelTimerState state)`: Stopped ẩn root + tắt blink; khác → hiện root, text MM:SS (ZString), blink theo ngưỡng (logic `HandleCountdownTick` cũ), Paused pause tween / Running play.
- [ ] OnEnable: nếu `GameManager.Instance` có → `RenderTimer` theo `LevelTimer` hiện tại.
- [ ] Grep: không còn `Countdown(` từ Manager/Gameplay tới InGameUI. Unity CLI recompile + EditMode all PASS. Báo file + checklist Play trong spec.
