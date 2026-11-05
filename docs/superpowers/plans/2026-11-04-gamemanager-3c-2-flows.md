# 3c-2 Flows Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Tách `ReviveFlow`, `LevelTimeUpFlow`, `PhaseExitRevealFlow` khỏi GameManager; thêm `RestartFlowCts()`.

**Architecture:** Class C# thuần trong `Gameplay/Level` (namespace `HeroTower.Level`), `Initialize(...)` nhận dependency tường minh; GameManager sở hữu `readonly`, gọi trong `Awake`, giữ ads/analytics/Relic/event.

**Tech Stack:** Unity, C#, UniTask.

**Spec:** `docs/superpowers/specs/2026-11-04-gamemanager-3c-2-flows-design.md`

## Global Constraints

- Không `git add` / `git commit`; bước commit → "Báo file".
- Flow mới không dùng `GameManager.Instance`, `RelicManager.Instance`, `UIManager`, `AdsCountDownManager`, `FirebaseAnalytics`.
- Chép nguyên thân code cũ (thứ tự, thời lượng, comment hợp đồng); chỉ đổi field → state/dependency.
- Không có EditMode test mới (flow phụ thuộc MonoBehaviour — spec §6). Mỗi task: recompile sạch + toàn bộ EditMode (baseline 516/518; 2 fail `PowerBalancer.BalanceApplyTests` có sẵn, không tính là hồi quy).
- Unity CLI: file mới → `eval_file` Refresh; `unity recompile --project-path "G:\Project Unity\Hero Tower"`; `unity command run_tests --mode EditMode --result-only --timeout 600 --project-path ...`.

## Review Focus

1. **Home/Restart trong lúc revive** — `ReviveFlow` bắt OCE, `IsRunning` về false trong `finally` (Relic idle queue không kẹt).
2. **Revive hết giờ khi đang đi** — `ConsumeMovementPausedForTimeout()` phải gọi **trước** `RunAsync` và chỉ một lần.
3. **Hết giờ bị huỷ (Restart giữa cutscene)** — flow cleanup cutscene + mở khoá rồi trả false; GameManager không raise Lose.
4. **Tutorial cửa phase** — `PhaseExitRevealFlow.IsRunning` true suốt `PlayAsync` (đường `return` sớm vẫn qua `finally`).
5. **Load level bị huỷ** — `LevelLoadCanceledEvent` vẫn raise đúng khi `_gameStateFlowCts == flowCts` (dùng CTS trả về từ `RestartFlowCts`).

---

### Task 1: RestartFlowCts

**Files:** Modify `Assets/_Game/Scripts/Manager/GameManager.cs`

- [ ] **Step 1:** Thêm `private CancellationTokenSource RestartFlowCts()` (spec §4.4). Thay 6 chỗ: `LoadLevelFlowAsync` (`var flowCts = RestartFlowCts();`), `GoHomeFlowAsync`, `HandleLevelFailed` (`LoseFlowAsync(RestartFlowCts().Token)`), time-up, `EnterNextPhaseFlowAsync` (`var flowCts = RestartFlowCts();`), `TriggerLevelComplete` (`WinFlowAsync(RestartFlowCts().Token)`).
- [ ] **Step 2:** Grep `_gameStateFlowCts = new` → chỉ trong `RestartFlowCts`.
- [ ] **Step 3:** Recompile + EditMode → 516/518 (2 PowerBalancer).

### Task 2: ReviveFlow

**Files:** Create `Assets/_Game/Scripts/Gameplay/Level/ReviveFlow.cs`; Modify `GameManager.cs` (Awake, `Revive`, `IsReviveInProgress`, xoá `ExecuteReviveAsync` / `ExecuteReviveFromTimeoutAsync`).

**Produces:** `ReviveFlow.Initialize(CameraController, PlayerController, GameplayHudGate, LevelTimeUpCutsceneController)`, `bool IsRunning`, `UniTask RunAsync(LevelLoseReason reason, bool resumeMovementAfterTimeout, IScreenFader fader, CancellationToken token)`. Hằng `FadeDuration = 0.3f`, `FadeDelay = 0.18f`, `PostFadeDelay = 0.25f` chuyển từ GameManager (`FadeReviveDuration/Delay` xoá khỏi GameManager nếu không còn ai dùng).

- [ ] **Step 1:** Tạo `ReviveFlow` theo spec §4.1 (`try { … } catch (OperationCanceledException) { } finally { IsRunning = false; }`).
- [ ] **Step 2:** GameManager: field `private readonly ReviveFlow _reviveFlow = new();`, Initialize trong Awake, `Revive()` + `IsReviveInProgress` theo spec; xoá 2 hàm cũ.
- [ ] **Step 3:** Grep `async void` trong GameManager → 0.
- [ ] **Step 4:** Refresh + recompile + EditMode.

### Task 3: LevelTimeUpFlow

**Files:** Create `Assets/_Game/Scripts/Gameplay/Level/LevelTimeUpFlow.cs`; Modify `GameManager.cs` (Awake, `HandleLevelTimeUpFlowAsync`, xoá `TimeUpIdleFailsafeSeconds` nếu chỉ còn PhaseExitReveal dùng — để Task 4 xoá).

**Produces:** `LevelTimeUpFlow.Initialize(CameraController, PlayerController, GameplayHudGate, LevelRunState, LevelTimeUpCutsceneController)`, `UniTask<bool> RunAsync(LevelConfigSO config, CancellationToken token)`.

- [ ] **Step 1:** Tạo flow theo spec §4.2: thân cũ tới hết `Delay(0.8f)` → `return true`; nhánh ended/dead → mở khoá, `return false`; `catch (OperationCanceledException)` → `cutscene.Cleanup()`, `SetTimeUpLock(false)`, `Unlock(TimeUp)`, mở camera, `return false`.
- [ ] **Step 2:** GameManager `HandleLevelTimeUpFlowAsync` theo spec §4.2 (giữ nguyên thứ tự event/analytics/ads sau `TryLose`).
- [ ] **Step 3:** Refresh + recompile + EditMode.

### Task 4: PhaseExitRevealFlow

**Files:** Create `Assets/_Game/Scripts/Gameplay/Level/PhaseExitRevealFlow.cs`; Modify `GameManager.cs` (Awake, `CompletePhase`, `IsPhaseExitRevealRunning`, xoá `PhaseExitRevealFlowAsync`, `FindPhaseExitDoor`, `TimeUpIdleFailsafeSeconds`).

**Produces:** `PhaseExitRevealFlow.Initialize(PlayerController, LevelRunState, PhaseDoorTutorialManager)`, `bool IsRunning`, `UniTask RunAsync(int phaseIndex, CancellationToken token)`.

- [ ] **Step 1:** Tạo flow theo spec §4.3 (chép thân + comment hợp đồng; log lỗi giữ prefix `[GameManager]` → đổi `[PhaseExitRevealFlow]`).
- [ ] **Step 2:** GameManager wiring; grep `PhaseExitRevealFlowAsync|FindPhaseExitDoor|TimeUpIdleFailsafeSeconds` → 0 trong GameManager.
- [ ] **Step 3:** Refresh + recompile + EditMode.
- [ ] **Step 4:** Báo file (+ `wc -l` GameManager), checklist Play (spec §6); cập nhật `ArchitectureRefactor_Summary_1.md` + memory.
