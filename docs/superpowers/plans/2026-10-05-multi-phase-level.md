# Multi-Phase Level Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Cho phép 1 level gồm 2–3 map (phase) nối tiếp: xong goal phase → cửa thoát mở → chạm cửa → Inter Ads + Quick Fade → phase kế, giữ trạng thái player/Relic; chỉ phase cuối mới Win.

**Architecture:** `PhaseRunState` (C# thuần) do `GameManager` sở hữu, tách vòng đời **Run** (`StartLevel`) và **Phase** (`StartPhase`). Level thường = Run 1 phase → mọi nhánh mới rơi về hành vi cũ. `LevelLoader` load theo `LevelConfigSO` với `PlayerSpawnMode` (FreshRun / KeepState). Cửa thoát = `DoorEntity` có `DoorDataSO.isPhaseExit`; resolver trả `PhaseExitReached`.

**Tech Stack:** Unity 2022.3.62f2, C#, UniTask, DOTween, Odin Inspector, `EventBus<T>`, Unity Test Framework (EditMode).

**Spec:** `docs/superpowers/specs/2026-10-02-multi-phase-level-design.md` (Rev 2, approved) — đọc kèm. Relic: `specs/2026-10-01-relic-system-design.md` Rev 6 §10 (Relic Giai đoạn 1 đã code xong).

## Global Constraints

- **Git: không commit.** Bước "Báo file" = liệt kê file tạo/sửa (kèm `.meta`) để user tự commit.
- Test EditMode đặt ở `Assets/_Game/Scripts/ToolEditor/Editor/Tests/MultiPhase/` (folder `Editor`, không asmdef), namespace `HeroTower.Tests.MultiPhase`. Chạy: Unity Test Runner ▸ EditMode, hoặc Unity MCP `run_tests` (EditMode).
- Unity MCP **không chạy được Play mode khi Editor không focus** (đứng frame 2) → bước Play = checklist thủ công cho user.
- Sửa file bằng Edit tool (giữ line ending CRLF/LF của từng file; working copy đa số là CRLF). Không viết lại cả file bằng script.
- Namespace: `PhaseRunState` → `HeroTower.Level`; `LevelPhaseValidator` → `HeroTower.Level`; event mới trong `HeroTower.Events` (`Gameplay/GameEvents.cs`); `PhaseLabelUI` → `HeroTower.UI`.
- Giá trị pin từ spec: tối đa **3 phase** (`nextPhases.Count > 2` = Error); placement Inter Ads `"Phase_Exit"`; nhãn `"Phase {n}/{N}"`; Ads skip level 0 giữ nguyên trong `ShowAdsInter`.
- Không thêm analytics phase (M9). `Level_start` 1 lần/run, `Level_complete` + AppsFlyer chỉ phase cuối.
- Thứ tự cố định trong `StartPhase`: cập nhật state (GameManager + `RelicManager.EnterPhase`) **trước**, raise `PhaseStartedEvent` **sau cùng**.
- `CurrentPhaseIndex` chỉ tăng **sau khi** load map phase kế thành công.

## Review Focus

1. **Level thường (không `nextPhases`) phải chạy y hệt trước** — Win, Lose, Revive (thường + hết giờ), Restart, Home, lever door, Reward Room key, tutorial. Checklist ở Task 5 Step 4 và Task 9 Step 3.
2. **Boss chết bằng Divine Sword ở phase 1/2** — reveal cửa phải chờ player về Idle, không kẹt input. Task 6 Step 5 (b).
3. **Restart / Home trong lúc đang chuyển phase (Ads / fade / load)** — về phase 1 sạch, input không bị khoá. Task 7 Step 5 (d).
4. **Chết trên đường tới cửa → Revive** — countdown không chạy lại, cửa vẫn mở và chạm được. Task 6 Step 5 (c).
5. **Data sai: cửa thoát ở phase cuối / chạm cửa khi transition** — `TryEnterNextPhase` trả false → player về Idle, input bật lại. Test thủ công Task 7 Step 5 (e) + validator Error ở Task 2.

---

## File Structure

| File | Trách nhiệm |
|---|---|
| Create `Gameplay/Level/Phase/PhaseRunState.cs` | Danh sách phase, index, cờ completed/transitioning (thuần C#) |
| Create `Data/SO/Level/LevelPhaseValidator.cs` | Validate chuỗi phase (static thuần) |
| Create `UI/PhaseLabelUI.cs` | Nhãn "Phase x/N" khi fade-in |
| Modify `Data/SO/Level/LevelConfigSO.cs` | `nextPhases` + Odin InfoBox |
| Modify `Data/SO/Entity/DoorDataSO.cs` | `isPhaseExit` |
| Modify `Gameplay/Entity/DoorEntity.cs` | `IsPhaseExit`, chạm được khi mở, bỏ lever |
| Modify `Gameplay/Level/RewardRoomKeyTracker.cs` | Khoá có `phaseIndex` |
| Modify `Gameplay/Level/LevelLoader.cs` | `LoadConfigAsync` + `PlayerSpawnMode` |
| Modify `Gameplay/Level/LevelTransitionFlow.cs` | `LoadPhaseWithQuickFadeAsync` |
| Modify `Gameplay/Player/PlayerController.cs` | `ContinueAtNode`, `RevealPhaseExitAsync`, `ResumeAfterPhaseGoal` |
| Modify `Gameplay/Player/PlayerInteractionHandler.cs` | Tách camera focus dùng chung lever/cửa; xử lý `PhaseExitReached` |
| Modify `Gameplay/Player/InteractionResolver.cs` | `PhaseExitReached` |
| Modify `Gameplay/GameEvents.cs` | `PhaseStartedEvent`, `PhaseGoalCompletedEvent` |
| Modify `Manager/GameManager.cs` | Run/Phase split, `CompletePhase`, `TryEnterNextPhase`, guard revive countdown |
| Modify `Manager/BoosterManager.cs`, `UI/InGameUI.cs`, `UI/OffscreenIndicatorController.cs`, `Manager/UIManager.cs` | Subscriber `PhaseStartedEvent`, `PhaseLabelUI` |
| Modify `Manager/RelicManager.cs` | `CurrentPhase`, `_nextPhaseMechanics`, Idle gate |
| Test `ToolEditor/Editor/Tests/MultiPhase/PhaseRunStateTests.cs`, `LevelPhaseValidatorTests.cs`, `RewardRoomKeyTrackerTests.cs` | EditMode |

---

### Task 1: `PhaseRunState`

**Files:**
- Create: `Assets/_Game/Scripts/Gameplay/Level/Phase/PhaseRunState.cs`
- Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/MultiPhase/PhaseRunStateTests.cs`

**Interfaces:**
- Produces (namespace `HeroTower.Level`, spec §5):
  - `sealed class PhaseRunState(LevelConfigSO rootConfig)` — phases = `[root] + root.nextPhases` (bỏ null; chỉ đọc `nextPhases` của root).
  - `LevelConfigSO RootConfig`, `IReadOnlyList<LevelConfigSO> Phases`, `int PhaseCount`, `int CurrentPhaseIndex`, `LevelConfigSO CurrentConfig`, `LevelConfigSO NextConfig` (null ở phase cuối), `bool IsMultiPhase`, `bool IsLastPhase`, `bool IsPhaseCompleted`, `bool IsTransitioning`.
  - `bool TryCompletePhase()` (false nếu đã completed hoặc là phase cuối), `bool TryBeginTransition()` (cần completed && !transitioning && !last), `void EnterNextPhase()` (index++, reset 2 cờ; no-op nếu đã ở phase cuối), `void CancelTransition()`.

- [ ] **Step 1: Write the failing test**

```csharp
public class PhaseRunStateTests
{
    static LevelConfigSO Cfg(params LevelConfigSO[] next)
    { var c = ScriptableObject.CreateInstance<LevelConfigSO>(); c.nextPhases = new List<LevelConfigSO>(next); return c; }

    [Test] public void NormalLevel_IsSinglePhase()
    {
        var s = new PhaseRunState(Cfg());
        Assert.AreEqual(1, s.PhaseCount); Assert.IsTrue(s.IsLastPhase); Assert.IsFalse(s.IsMultiPhase);
        Assert.IsNull(s.NextConfig); Assert.IsFalse(s.TryCompletePhase());
    }

    [Test] public void TwoNextPhases_MakeThreePhases_NullSkipped()
    {
        var p2 = Cfg(); var p3 = Cfg(); var s = new PhaseRunState(Cfg(p2, null, p3));
        Assert.AreEqual(3, s.PhaseCount); Assert.AreSame(p2, s.NextConfig);
    }

    [Test] public void CompleteBeginEnter_AdvancesAndResetsFlags()
    {
        var p2 = Cfg(); var s = new PhaseRunState(Cfg(p2));
        Assert.IsFalse(s.TryBeginTransition(), "chưa completed");
        Assert.IsTrue(s.TryCompletePhase()); Assert.IsFalse(s.TryCompletePhase());
        Assert.IsTrue(s.TryBeginTransition()); Assert.IsFalse(s.TryBeginTransition(), "đang transition");
        s.EnterNextPhase();
        Assert.AreEqual(1, s.CurrentPhaseIndex); Assert.AreSame(p2, s.CurrentConfig);
        Assert.IsFalse(s.IsPhaseCompleted); Assert.IsFalse(s.IsTransitioning); Assert.IsTrue(s.IsLastPhase);
        s.EnterNextPhase(); Assert.AreEqual(1, s.CurrentPhaseIndex, "không vượt phase cuối");
    }

    [Test] public void CancelTransition_AllowsBeginAgain_IndexUnchanged()
    {
        var s = new PhaseRunState(Cfg(Cfg()));
        s.TryCompletePhase(); s.TryBeginTransition(); s.CancelTransition();
        Assert.AreEqual(0, s.CurrentPhaseIndex); Assert.IsTrue(s.TryBeginTransition());
    }

    [Test] public void OnlyRootNextPhasesRead() // nested bị bỏ qua
    {
        var nested = Cfg(Cfg()); var s = new PhaseRunState(Cfg(nested));
        Assert.AreEqual(2, s.PhaseCount);
    }
}
```
(`LevelConfigSO.nextPhases` thêm ở Task 2 — làm Task 1 và Step 3 của Task 2 phần field trước nếu cần compile; hoặc gộp: thêm field `nextPhases` ngay trong Task 1 Step 3.)

- [ ] **Step 2: Run → FAIL (compile).**
- [ ] **Step 3: Implement** `PhaseRunState` + thêm field `public List<LevelConfigSO> nextPhases = new();` vào `LevelConfigSO` (Odin attribute thêm ở Task 2).
- [ ] **Step 4: Run → 5 PASS.**
- [ ] **Step 5: Báo file.**

---

### Task 2: Data — `isPhaseExit`, `LevelPhaseValidator`, InfoBox

**Files:**
- Create: `Assets/_Game/Scripts/Data/SO/Level/LevelPhaseValidator.cs`
- Modify: `Data/SO/Entity/DoorDataSO.cs`, `Data/SO/Level/LevelConfigSO.cs`
- Test: `ToolEditor/Editor/Tests/MultiPhase/LevelPhaseValidatorTests.cs`

**Interfaces:**
- Produces:
  - `DoorDataSO.isPhaseExit` (`public bool`, tooltip "Cửa thoát phase: khoá đến khi xong goal phase, không dùng lever.").
  - `enum PhaseIssueSeverity { Warning, Error }`; `readonly struct PhaseValidationIssue(PhaseIssueSeverity severity, string message)`.
  - `static class LevelPhaseValidator { static List<PhaseValidationIssue> Validate(LevelConfigSO root); static int CountPhaseExitDoors(LevelConfigSO config); }` — rules spec §4.3 (Rev 2): phase không-cuối không có **đúng 1** cửa thoát → Error; phase cuối có cửa thoát → Error; `nextPhases` chứa null / chính root / trùng → Error; phần tử có `nextPhases` không rỗng → Error; `nextPhases.Count > 2` → Error; cửa thoát có `requiredTriggerIds.Count > 0` → Warning. Level thường (không cửa, không nextPhases) → 0 issue. Message có số phase (1-based) + tên config.
  - `LevelConfigSO`: trên `nextPhases` thêm `[BoxGroup("Multi-Phase")]`, tooltip spec §4.1, và 2 Odin `InfoBox` (Error / Warning) hiển thị khi `Validate(this)` có issue tương ứng (property private `PhaseErrorMessage`, `PhaseWarningMessage` ghép các message; chỉ trong `#if UNITY_EDITOR`).

- [ ] **Step 1: Write the failing test** — helper `Door(bool exit, params int[] triggers)` tạo `DoorDataSO` + `EntityEntry { data, requiredTriggerIds }`; `Cfg(int exitDoors, params LevelConfigSO[] next)` tạo `LevelConfigSO` với `spawnConfigs` chứa số cửa thoát tương ứng.

```csharp
[Test] public void NormalLevel_NoIssues() => Assert.IsEmpty(LevelPhaseValidator.Validate(Cfg(0)));
[Test] public void ValidThreePhases_NoIssues() => Assert.IsEmpty(LevelPhaseValidator.Validate(Cfg(1, Cfg(1), Cfg(0))));
[Test] public void MissingExitOnPhase2_Error() => AssertHasError(LevelPhaseValidator.Validate(Cfg(1, Cfg(0), Cfg(0))));
[Test] public void TwoExitsOnPhase1_Error() => AssertHasError(LevelPhaseValidator.Validate(Cfg(2, Cfg(0))));
[Test] public void ExitOnLastPhase_Error() => AssertHasError(LevelPhaseValidator.Validate(Cfg(1, Cfg(1))));
[Test] public void NestedNextPhases_Error() => AssertHasError(LevelPhaseValidator.Validate(Cfg(1, Cfg(1, Cfg(0)))));
[Test] public void NullOrSelfOrDuplicate_Error() { /* 3 case: next = {null}, {root}, {p,p} → mỗi case có Error */ }
[Test] public void MoreThanThreePhases_Error() => AssertHasError(LevelPhaseValidator.Validate(Cfg(1, Cfg(1), Cfg(1), Cfg(0))));
[Test] public void ExitDoorWithTriggers_Warning() { /* phase 1 có 1 cửa thoát requiredTriggerIds {3} → có Warning, không Error */ }
```

- [ ] **Step 2: Run → FAIL (compile).**
- [ ] **Step 3: Implement** validator + field + InfoBox.
- [ ] **Step 4: Run → PASS** (toàn bộ fixture MultiPhase + Relic vẫn PASS). Mở 1 `LevelConfigSO` cũ: không có InfoBox; thêm 1 phase không có cửa → InfoBox đỏ.
- [ ] **Step 5: Báo file.**

---

### Task 3: `RewardRoomKeyTracker` theo phase

**Files:**
- Modify: `Gameplay/Level/RewardRoomKeyTracker.cs`, `Manager/GameManager.cs` (`TryClaimRewardRoomKey`, `HasClaimedRewardRoomKey`)
- Test: `ToolEditor/Editor/Tests/MultiPhase/RewardRoomKeyTrackerTests.cs`

**Interfaces:**
- Produces: `bool TryClaim(int levelId, int phaseIndex, string nodeId, int rewardIndex)`, `bool HasClaimed(int levelId, int phaseIndex, string nodeId, int rewardIndex)`; key `"{levelId}:{phaseIndex}:{nodeId}:{rewardIndex}"`. GameManager public API **không đổi signature**; truyền `_phaseRun?.CurrentPhaseIndex ?? 0` (field `_phaseRun` thêm ở Task 5 — ở task này dùng tạm `0` nếu Task 5 chưa làm; Task 5 thay bằng `_phaseRun?.CurrentPhaseIndex ?? 0`).

- [ ] **Step 1: Write the failing test**

```csharp
[Test] public void SameNodeDifferentPhase_NotClaimed()
{ var t = new RewardRoomKeyTracker(); t.PrepareForLevel(5);
  Assert.IsTrue(t.TryClaim(5, 0, "n1", 0)); Assert.IsFalse(t.HasClaimed(5, 1, "n1", 0)); Assert.IsTrue(t.TryClaim(5, 1, "n1", 0)); }
[Test] public void ClaimTwiceSamePhase_SecondFalse()
{ var t = new RewardRoomKeyTracker(); t.PrepareForLevel(5);
  Assert.IsTrue(t.TryClaim(5, 0, "n1", 0)); Assert.IsFalse(t.TryClaim(5, 0, "n1", 0)); }
[Test] public void PrepareSameLevel_KeepsClaims_NewLevel_Clears()
{ var t = new RewardRoomKeyTracker(); t.PrepareForLevel(5); t.TryClaim(5, 1, "n1", 0);
  t.PrepareForLevel(5); Assert.IsTrue(t.HasClaimed(5, 1, "n1", 0));
  t.PrepareForLevel(6); Assert.IsFalse(t.HasClaimed(5, 1, "n1", 0)); }
```

- [ ] **Step 2: Run → FAIL.** **Step 3: Implement.** **Step 4: Run → PASS.**
- [ ] **Step 5: Báo file.**

---

### Task 4: `LevelLoader.LoadConfigAsync` + `PlayerController.ContinueAtNode`

**Files:**
- Modify: `Gameplay/Level/LevelLoader.cs`, `Gameplay/Player/PlayerController.cs`

**Interfaces:**
- Produces:
  - `public enum PlayerSpawnMode { FreshRun, KeepState }` (namespace `HeroTower.Level`, trong `LevelLoader.cs`).
  - `UniTask<LevelConfigSO> LevelLoader.LoadConfigAsync(LevelConfigSO config, bool reuseMapInstance, PlayerSpawnMode spawnMode, CancellationToken ct)` — thân = thân hiện tại của `LoadLevelAsync` từ sau `GetConfig`; log dùng `config.name` thay `levelId+1`; cuối: `FreshRun` → `_player.Initialize(startNode, config.playerStartPower, config.isPlayerFaceRight)`, `KeepState` → `_player.ContinueAtNode(startNode, config.isPlayerFaceRight)`.
  - `LoadLevelAsync(int levelId, bool reuseMapInstance, CancellationToken)` giữ signature: null-check database + `GetConfig` → `LoadConfigAsync(config, reuse, FreshRun, ct)`.
  - `PlayerController.ContinueAtNode(MapNode startNode, bool isPlayerFaceRight)`: **giữ** Power, `CurrentWeaponData`, `CurrentSkinData`, `_isGodBlessing`. Tách phần chung của `Initialize` thành `private void ResetForNode(MapNode startNode, bool faceRight)` gồm: `CurrentNode`, `ClearProjectedPower`, `SetTimeScale(1f)`, `_lastAttackWasA = false`, `SetInputEnabled(true)`, pending range attackers/hold, `ResetInteractionCts`, `ResetHurtReaction`, `_isDying = false`, `_lockedForTimeUp = false`, `MovementModule.ResetForLevelStart`, `spineAnimator.ResetForReuse/PlayIdle/ShowIdleArrow(false)`, `vfxDeath` off, **áp lại loadout hiện tại** (`appearanceController.Initialize(CurrentSkinData, CurrentWeaponData)`, `SetWeaponArrowVisual`, `SwapCombatVFX`) **sau** `ResetForReuse`, `ChangeState(Idle, force)`, sorting, ground rings, `CheckInteractableSwordBooster`. `Initialize` = đặt loadout mặc định + `SetStartPower` + `_isGodBlessing = false` rồi gọi `ResetForNode`. Thứ tự lệnh của `Initialize` giữ tương đương bản cũ.

- [ ] **Step 1: Refactor** `LevelLoader` + `PlayerController` theo Interfaces (chưa có caller `KeepState`).
- [ ] **Step 2: Verify compile** — Console sạch; EditMode suite PASS.
- [ ] **Step 3: Verify Play (user)** — level thường: start / Next / Restart / Home → vào lại: player đúng vị trí, hướng, Power khởi đầu, unarmed + skin mặc định, không lỗi Console.
- [ ] **Step 4: Báo file.**

---

### Task 5: GameManager Run/Phase split + `PhaseStartedEvent` subscribers

**Files:**
- Modify: `Gameplay/GameEvents.cs`, `Manager/GameManager.cs`, `Manager/BoosterManager.cs`, `UI/InGameUI.cs`, `UI/OffscreenIndicatorController.cs`

**Interfaces:**
- Produces:
  - Events: `PhaseStartedEvent { int LevelId; int PhaseIndex; int PhaseCount; LevelConfigSO Config; }`, `PhaseGoalCompletedEvent { int PhaseIndex; LevelResultType ResultType; }`.
  - `GameManager`: `private PhaseRunState _phaseRun;`, `public PhaseRunState PhaseRun => _phaseRun;`, `private void StartPhase(LevelConfigSO config)`. `StartLevel(config, progressLevelId)` giữ signature, chia theo spec §6.1: phần **run** (`_phaseRun = new PhaseRunState(config)`, `_reviveCount = 0`, `_pendingTreasure`, `LevelStartedEvent`, Firebase `Level_start`, `RelicManager.BeginRun`) rồi gọi `StartPhase(config)` (phần **phase**: `_currentConfig`, `_enemyRemaining`, cờ completed/failed, timeout flags, lose reason, `PlayerPendingDamageQueue.Clear`, time-up lock, booster bar + interactable refresh, `StopCountdown`, `ApplyColorTheme`, `if (_phaseRun.CurrentPhaseIndex >= 1) RelicManager.Instance?.EnterPhase(index, config)`, raise `PhaseStartedEvent` **cuối cùng**). `_rewardRoomKeyTracker.PrepareForLevel` + `BoosterManager.SetLevelContext` giữ ở `LoadLevelImmediateAsync` (chỉ chạy đầu run). `GoHomeFlowAsync` thêm `_phaseRun = null`.
  - Key tracker: thay `0` tạm của Task 3 bằng `_phaseRun?.CurrentPhaseIndex ?? 0`.
  - `EnsureReviveCountdown()`: return sớm khi `_phaseRun != null && _phaseRun.IsPhaseCompleted` (M10).
  - `InGameUI`: subscribe `PhaseStartedEvent` (OnEnable/OnDisable cùng chỗ `LevelStartedEvent`) → `UpdateObjective(evt.Config.levelType, evt.LevelId)`; `OnLevelStarted` chỉ còn `UpdateLevelTxt`.
  - `OffscreenIndicatorController`: subscribe `PhaseStartedEvent` → cùng body `OnLevelStarted`.
  - `BoosterManager`: subscribe `PhaseStartedEvent` → `hintPathVisualizer?.HidePath(); if (IsDivineSwordActive) CancelDivineSword();` (không `ResetAll`).

- [ ] **Step 1: Thêm event + chia `StartLevel`/`StartPhase` + subscribers.**
- [ ] **Step 2: Verify compile + EditMode suite PASS.**
- [ ] **Step 3: Grep lại listener + tutorial** — `rg "LevelStartedEvent" Assets/_Game/Scripts`: mọi listener khác ngoài BoosterManager/BoosterBar/InGameUI/OffscreenIndicatorController được xem và ghi vào báo cáo task nếu cần chạy mỗi phase. `rg "tutorialLevelId|CurrentProgressLevelId|HasPendingTutorial" Assets/_Game/Scripts/Manager/Tutorial`: tutorial nào kiểm theo `levelId` (giống nhau cho 3 phase) → ghi vào báo cáo; không sửa trong plan này (tutorial chạy theo map, M4) trừ khi gây chạy lặp sai.
- [ ] **Step 4: Verify Play (user, Review Focus 1)** — level thường: objective HUD đúng loại level; offscreen indicator đúng; Win / Lose / Revive thường + hết giờ / Restart / Home như cũ; God Blessing reset khi sang level mới; Relic: Energy reset khi Restart.
- [ ] **Step 5: Báo file.**

---

### Task 6: Hoàn thành phase — `CompletePhase`, mở cửa + camera, player về Idle

**Files:**
- Modify: `Manager/GameManager.cs`, `Gameplay/Player/PlayerController.cs`, `Gameplay/Player/PlayerInteractionHandler.cs`, `Gameplay/Entity/DoorEntity.cs`

**Interfaces:**
- Consumes: `PhaseRunState` (T1), `DoorDataSO.isPhaseExit` (T2), `PhaseGoalCompletedEvent` (T5).
- Produces:
  - `DoorEntity`: `public bool IsPhaseExit { get; private set; }` (gán trong `Initialize` từ `data as DoorDataSO`); `DisablesNodeSelection => !(IsPhaseExit && IsOpened)`; khi `IsPhaseExit` → không tạo `LeverTriggerGroup`, không subscribe `LeverActivatedEvent` (`WouldOpenOnTrigger` trả false).
  - `PlayerInteractionHandler`: tách từ `ActivateLeverAsync` thành `private async UniTask RunCameraFocusAsync(Vector3 worldTarget, Func<CancellationToken, UniTask> waitTask, CancellationToken ct)` (pan + skip token `_leverSkipCts` + `SetLeverCameraSkipVisible` + `ReturnToFollowAsync` + finally snap/bật camera input). `ActivateLeverAsync` gọi lại helper — **hành vi lever không đổi**. Thêm `public async UniTask RevealPhaseExitAsync(DoorEntity door, CancellationToken ct)`: `door.Open()` rồi `RunCameraFocusAsync(door.transform.position, _ => door.WaitForOpenAsync(), ct)`.
  - `PlayerController`: `public UniTask RevealPhaseExitAsync(DoorEntity door, CancellationToken ct)` (delegate handler); `public void ResumeAfterPhaseGoal()` — `ResetInteractionCts()`; nếu không Dead: `SpineAnimator.PlayIdle()`, `ChangeState(IdleState, force: true)`, `SetInputEnabled(true)`, `RefreshReachableGroundRings()`.
  - `GameManager`: `public bool IsPhaseExitRevealRunning { get; private set; }`; trong `TriggerLevelComplete` dòng đầu sau guard: `if (_phaseRun != null && !_phaseRun.IsLastPhase) { CompletePhase(resultType); return; }`; `private void CompletePhase(LevelResultType)` theo spec §6.3 (TryCompletePhase → `StopCountdown` → raise `PhaseGoalCompletedEvent` → `PhaseExitRevealFlowAsync(CurrentFlowToken).Forget()`); `private async UniTaskVoid PhaseExitRevealFlowAsync(CancellationToken)`: set cờ; `await UniTask.Yield`; chờ goal sequence xong: `WhenAny(WaitUntil(player Idle || _phaseGoalSequenceDone), Delay(TimeUpIdleFailsafeSeconds))` — `private bool _phaseGoalSequenceDone` reset trong `StartPhase`, set `true` ở đầu `HandlePrincessSaved` / `HandleEndRoomRescued` (2 state này raise event ở cuối sequence và không tự về Idle). Case Boss node có Princess: Boss chết → `CompletePhase` → player sang SaveTheGirl → `PrincessRescuedEvent` set cờ → reveal chạy; lần gọi `TriggerLevelComplete` thứ 2 bị `TryCompletePhase()` = false chặn; tìm `DoorEntity { IsPhaseExit: true }` trong `MapController.Current.GetAllNodes()` (không có → `LogError`, bỏ camera); `await player.RevealPhaseExitAsync(door, ct)`; `player.ResumeAfterPhaseGoal()`; `InGameUI.SetGameplayHudInputEnabled(true)`; finally reset cờ; catch `OperationCanceledException`.

- [ ] **Step 1: Implement DoorEntity + camera helper (refactor lever) — verify lever không đổi trước khi làm tiếp** (compile; user Play 1 level có lever: pan, Skip, trả camera, player Idle).
- [ ] **Step 2: Implement `CompletePhase` + reveal + `ResumeAfterPhaseGoal`.**
- [ ] **Step 3: Verify compile + EditMode suite PASS.**
- [ ] **Step 4: Tạo data test** (user hoặc MCP): `Level_MP_Test` = 3 config copy từ level có sẵn (Boss / SaveTheGirl / Normal End Room), asset `Door_PhaseExit` (`DoorDataSO`, `isPhaseExit = true`) đặt trên 1 node phase 1 & 2; `nextPhases` của phase 1 = [phase2, phase3]; validator không báo lỗi. Gắn tạm vào database (QA level select) — **không** sửa thứ tự level thật.
- [ ] **Step 5: Verify Play (user)** — (a) xong goal phase 1: countdown dừng, không Win popup, không lưu tiến độ, cửa mở, camera lia tới cửa (Skip chạy), player về Idle điều khiển được; (b) **Review Focus 2**: giết Boss phase 1 bằng Divine Sword → vẫn reveal + Idle, không kẹt; (c) **Review Focus 4**: chết trên đường tới cửa → Revive → countdown không chạy lại, cửa vẫn mở; (d) Princess phase: công chúa vẫn dance, player đi lại được; (e) Boss node có Princess (nếu có data): reveal chỉ chạy sau khi cứu xong, không cắt ngang sequence.
- [ ] **Step 6: Báo file.**

---

### Task 7: Chạm cửa → chuyển phase (Ads, fade, load KeepState, label, intro)

**Files:**
- Create: `Assets/_Game/Scripts/UI/PhaseLabelUI.cs`
- Modify: `Gameplay/Player/InteractionResolver.cs`, `Gameplay/Player/PlayerInteractionHandler.cs`, `Gameplay/Level/LevelTransitionFlow.cs`, `Manager/GameManager.cs`, `Manager/UIManager.cs`

**Interfaces:**
- Consumes: T1, T4 (`LoadConfigAsync`, `KeepState`), T5 (`StartPhase`), T6 (`DoorEntity.IsPhaseExit`).
- Produces:
  - `InteractionResultType.PhaseExitReached`; trong `Resolve`, ngay sau nhánh `!node.IsBlocked` → nếu node có `DoorEntity { IsPhaseExit: true, IsOpened: true }` trả `PhaseExitReached` (kiểm trước nhánh `!IsBlocked`, vì cửa mở thì node không blocked).
  - `PlayerInteractionHandler.ResolveDestinationInteraction`: `case PhaseExitReached` → `_player.SpineAnimator?.PlayIdle()`; `if (!GameManager.Instance.TryEnterNextPhase())` → `GameLogger.LogWarning`, `ChangeState(Idle)`, `SetInputEnabled(true)`, `RefreshReachableGroundRings()`. `CalculateProjectedPower`: `PhaseExitReached` → `startPower`.
  - `PhaseLabelUI : MonoBehaviour` — serialized `CanvasGroup group`, `TextMeshProUGUI label`, `float holdDuration = 0.8f`, `float fadeDuration = 0.2f`; `void Show(int phaseNumber, int phaseCount)` → text `$"Phase {phaseNumber}/{phaseCount}"`, alpha 0→1, giữ, 1→0, `SetUpdate(true)`, kill tween OnDisable, ẩn khi xong. `UIManager`: `[SerializeField] PhaseLabelUI phaseLabel; public PhaseLabelUI PhaseLabel`.
  - `LevelTransitionFlow.LoadPhaseWithQuickFadeAsync(LevelConfigSO config, CancellationToken flowToken, Func<LevelConfigSO, CancellationToken, UniTask<bool>> loadPhaseAsync, Func<bool, CancellationToken, UniTask> finishIntroPhaseAsync, Action prepareCameraForReveal)` — giống `LoadWithQuickFadeAsync` (fade in → `ShowGameplayForLevelLoad` → load → min visible → `FinishTransitionAsync(loaded, playIntro: true, …)`).
  - `GameManager.TryEnterNextPhase()` + `EnterNextPhaseFlowAsync()` + `LoadPhaseConfigAsync(LevelConfigSO, CancellationToken)` theo spec §6.4 (Rev 2): input/HUD off → `ShowAdsInter("Phase_Exit")` → flow CTS mới → transition; `prepareCameraForReveal` = `_levelIntro.PrepareCameraBeforeReveal(_currentConfig, true)` + `UIManager.Instance?.PhaseLabel?.Show(_phaseRun.CurrentPhaseIndex + 1, _phaseRun.PhaseCount)`; load: `LoadConfigAsync(next, true, KeepState)` → null: `LogError` + `CancelTransition` + false; ok: `EnterNextPhase()` → `StartPhase(next)` → true; `catch OperationCanceledException` → `_phaseRun?.CancelTransition()`. `levelBackgroundController.EnsureBackgroundAsync(next.mapType)` gọi sau load như `LoadLevelImmediateAsync`.

- [ ] **Step 1: Implement resolver + handler + guard.**
- [ ] **Step 2: Implement `PhaseLabelUI`, transition flow, GameManager.**
- [ ] **Step 3: Verify compile + EditMode suite PASS.**
- [ ] **Step 4: User dựng `PhaseLabelUI`** trên canvas phía trên `FadeUI` (sorting cao hơn), gán vào `UIManager`.
- [ ] **Step 5: Verify Play (user, level `Level_MP_Test`)** — (a) chạm cửa: Inter Ads (đúng countdown 45s) → fade → "Phase 2/3" → intro → countdown mới theo `timerSeconds` phase 2; (b) giữ Power / Weapon / Skin / God Blessing / số revive; objective HUD đúng phase 2; (c) phase 3 xong goal → Win bình thường, lưu tiến độ, `Level_complete` 1 lần; (d) **Review Focus 3**: Restart/Home ngay khi Ads/fade đang chạy → về phase 1 sạch, input bình thường; (e) **Review Focus 5**: tạm đặt cửa thoát ở phase cuối (bỏ qua Error validator) → chạm cửa: warning log, player về Idle, điều khiển được; (f) đường đi ngang qua node cửa (không phải đích) không chuyển phase.
- [ ] **Step 6: Báo file.**

---

### Task 8: Tích hợp Relic

**Files:**
- Modify: `Manager/RelicManager.cs`

**Interfaces:**
- Consumes: `GameManager.PhaseRun`, `GameManager.IsPhaseExitRevealRunning` (T5/T6), `PhaseContentScanner.Scan` (Relic GĐ1).
- Produces (spec §12, Relic spec Rev 6 §10):
  - `CurrentPhase => GameManager.Instance?.PhaseRun?.CurrentPhaseIndex ?? 0`.
  - `BeginRun`: `_nextPhaseMechanics = PhaseContentScanner.Scan(GameManager.Instance?.PhaseRun?.NextConfig)`.
  - `EnterPhase(phaseIndex, phaseConfig)`: thêm tính lại `_nextPhaseMechanics` từ `PhaseRun.NextConfig`; **không** đổi `_config` (pool override đọc từ config phase 1).
  - `CanOpenPopupNow`: thêm `!(gm.PhaseRun?.IsTransitioning ?? false) && !gm.IsPhaseExitRevealRunning`.

- [ ] **Step 1: Implement.** **Step 2: Compile + EditMode suite PASS.**
- [ ] **Step 3: Verify Play (user, `Level_MP_Test`)** — Energy + relic giữ qua phase; popup không mở lúc fade / camera lia tới cửa; pending popup lúc chạm cửa → mở ở Idle đầu tiên phase mới sau intro; relic `Weapon` có thể xuất hiện ở phase 1 nếu phase 2 có Weapon; Restart → Energy 0, panel relic rỗng.
- [ ] **Step 4: Báo file.**

---

### Task 9: Regression tổng + cập nhật tài liệu

**Files:**
- Modify: `docs/superpowers/specs/2026-10-02-multi-phase-level-design.md` (ghi chú §6.3: camera helper nằm trong `PlayerInteractionHandler.RunCameraFocusAsync` thay vì file `CameraFocusSequence` — cùng hành vi)

- [ ] **Step 1: Chạy toàn bộ EditMode** — Expected: tất cả PASS (Relic + MultiPhase).
- [ ] **Step 2: Cập nhật spec** như trên.
- [ ] **Step 3: Checklist thủ công (user, spec §14.2 + Review Focus 1)** — 3 level thường khác loại (Boss / Princess / End Room) + level có lever + level có Reward Room key: mọi flow như trước; `Level_MP_Test` chạy trọn 3 phase 2 lần liên tiếp (Next level sau Win đúng level kế).
- [ ] **Step 4: Báo file.**
