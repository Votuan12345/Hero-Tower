# 3c-1 LevelRunState Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Gom state lượt chơi (8 field) của GameManager vào `LevelRunState` (C# thuần, có test), xoá code chết `_enemyRemaining`.

**Architecture:** `LevelRunState` (namespace `HeroTower.Level`) chia state theo run / phase, chỉ đổi qua hàm có ý nghĩa; GameManager sở hữu (`readonly`, single writer) và thay mọi đọc/ghi field theo bảng spec §4.2.

**Tech Stack:** Unity, C#, NUnit EditMode.

**Spec:** `docs/superpowers/specs/2026-11-04-gamemanager-3c-1-level-run-state-design.md`

## Global Constraints

- Không `git add` / `git commit`. Bước commit → ghi "Báo file".
- Comment tối thiểu; `LevelRunState` không dùng `UnityEngine.Time`, `EventBus`, `Mathf` (dùng `System.Math`).
- Giữ API public của GameManager: `IsLevelEnded`, `Revive()`, `maxRevivesPerLevel` (SerializeField).
- Unity CLI: file mới → `eval_file` Refresh; `unity recompile --project-path "G:\Project Unity\Hero Tower"`; `unity command run_tests --mode EditMode --timeout 600 --project-path ...`. Baseline 499/499.

## Review Focus

1. **Revive khi đã hết lượt** → `TryBeginRevive` false, popup Lose không có nút revive (`CanRevive` false). Test: `TryBeginRevive_NoRevivesLeft_False`.
2. **Revive sau khi chuyển phase** → `ReviveCount` giữ qua `BeginPhase`. Test: `BeginPhase_KeepsRunData`.
3. **Treasure raise 2 lần** (Win → x2/Next) → `ConsumePendingTreasure` lần 2 trả false. Test: `ConsumePendingTreasure_ClearsAfterRead`.
4. **Load level mới khi `_currentConfig == null`** → handler coin/key/boss bỏ qua (guard `IsPlaying` phải kiểm config trước). Kiểm bằng đọc diff + Play.
5. **Duration analytics phase 2+** → `MarkPlayStarted` chỉ ghi lần đầu. Test: `MarkPlayStarted_OnlyFirstCall`.

---

### Task 1: LevelRunState + test (TDD)

**Files:**
- Create: `Assets/_Game/Scripts/Gameplay/Level/LevelRunState.cs` (gồm `LevelOutcome`, `LevelLoseReason`)
- Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/Level/LevelRunStateTests.cs`

**Interfaces — Produces:** đúng chữ ký spec §4.1. Thêm: constructor mặc định = trạng thái sau `Clear()` (MaxRevives 0, Playing).

`GetPlayDurationSec(now)`: chưa bắt đầu → 0; ngược lại `(long)Math.Round(now - start, MidpointRounding.AwayFromZero)` (Mathf.RoundToInt cũ làm tròn banker; chênh ≤ 0 khi .5 — chấp nhận, ghi ruling nếu dùng khác).

- [ ] **Step 1: Viết test fail** (khuôn `GameplayHudGateTests`, không cần EventBus):

```csharp
New_IsPlayingNoRevives           // Outcome Playing, IsEnded false, MaxRevives 0, CanRevive false
BeginRun_ResetsRunAndPhase       // TryLose; MarkTreasurePending; MarkPlayStarted(5); BeginRun(3,false) → Playing, ReviveCount 0, MaxRevives 3, !HasPendingTreasure, GetPlayDurationSec(10)==0
BeginRun_TreasureFlag            // BeginRun(3,true) → HasPendingTreasure
TryWin_OnlyOnce                  // true, false; Outcome Won; IsEnded
TryLose_SetsReason               // TryLose(Timeout) true; LoseReason Timeout; Outcome Lost
TryLose_AfterWin_False           // TryWin; TryLose → false, Outcome Won
TryWin_AfterLose_False
TryBeginRevive_WhilePlaying_False
TryBeginRevive_AfterLose_ReturnsToPlaying   // BeginRun(2,false); TryLose → TryBeginRevive true, Playing, ReviveCount 1
TryBeginRevive_NoRevivesLeft_False          // BeginRun(1,..): lose/revive 1 lần; lose lại → CanRevive false, TryBeginRevive false, Outcome Lost
TryBeginRevive_Twice_CountsOnce             // lose; revive true; revive false; ReviveCount 1
BeginPhase_ResetsPhaseData       // TryLose(Timeout); MarkPhaseGoalSequenceDone; SetMovementPausedForTimeout(true); BeginPhase → Playing, EnemyOrTrap, !PhaseGoalSequenceDone, !MovementPausedForTimeout
BeginPhase_KeepsRunData          // BeginRun(3,true); MarkPlayStarted(1); lose+revive; BeginPhase → ReviveCount 1, HasPendingTreasure, GetPlayDurationSec(4)==3
Clear_ResetsAll                  // như BeginRun_ResetsRunAndPhase nhưng Clear → MaxRevives 0
ConsumePendingTreasure_ClearsAfterRead      // MarkTreasurePending → Consume true, Consume false
ConsumeMovementPausedForTimeout_ClearsAfterRead
MarkPlayStarted_OnlyFirstCall    // MarkPlayStarted(2); MarkPlayStarted(8); GetPlayDurationSec(12)==10
GetPlayDurationSec_Rounds        // MarkPlayStarted(0); GetPlayDurationSec(2.6f)==3
```

- [ ] **Step 2: Refresh + recompile → fail compile** (type chưa có).
- [ ] **Step 3: Implement `LevelRunState.cs`.**
- [ ] **Step 4: Refresh + recompile + toàn bộ EditMode → 499 + số test mới, 0 fail.**
- [ ] **Step 5: Báo file.**

---

### Task 2: GameManager dùng LevelRunState + xoá code chết

**Files:** Modify `Assets/_Game/Scripts/Manager/GameManager.cs`

**Interfaces — Consumes:** Task 1.

- [ ] **Step 1: Sửa theo bảng spec §4.2:**
  - Xoá field `_reviveCount, _enemyRemaining, _pendingTreasure, _levelCompleted, _levelFailed, _phaseGoalSequenceDone, _currentLoseReason, _levelPlayStartTime, _movementWasPausedForTimeout`, enum `LoseReason`; thêm `private readonly LevelRunState _run = new();` và `private bool IsPlaying => _currentConfig != null && !_run.IsEnded;`.
  - `IsLevelEnded => _run.IsEnded`.
  - Guard `_currentConfig == null || _levelCompleted || _levelFailed` → `!IsPlaying` (HandleBossDefeated, HandleItemCollected, HandleCoinCollected, HandlePrincessSaved, HandleEndRoomRescued, HandleLevelTimeUp).
  - `HandleLevelFailed`: `if (!_run.TryLose(LevelLoseReason.EnemyOrTrap)) return;` đặt ở đầu (thay guard + 2 dòng gán); giữ thứ tự các lệnh còn lại.
  - `TriggerLevelComplete`: giữ guard `if (_run.IsEnded) return;` trước nhánh phase; sau nhánh phase `_run.TryWin();` thay `_levelCompleted = true`.
  - TimeUp: check sau cutscene-wait (`_levelCompleted || _levelFailed || dead`) → `_run.IsEnded || dead`; gán lose → `if (!_run.TryLose(LevelLoseReason.Timeout)) return;` (spec §5.2).
  - Phần còn lại theo bảng spec.
  - Xoá `HandleEnemyDefeated` + subscribe/unsubscribe `EnemyDefeatedEvent`, `CountEnemyTargets`.
- [ ] **Step 2: Grep** các tên field cũ trong `GameManager.cs` → 0; grep `LoseReason\.` chỉ còn `LevelLoseReason`.
- [ ] **Step 3: Recompile + toàn bộ EditMode** → không giảm so với Task 1.
- [ ] **Step 4: Báo file + checklist Play (spec §6); cập nhật `ArchitectureRefactor_Summary_1.md` + memory.**
