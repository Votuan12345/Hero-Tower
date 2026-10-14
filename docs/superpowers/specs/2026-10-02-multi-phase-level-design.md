# Multi-Phase Level — Design Spec

- **Ngày:** 2026-10-05 — **Revision 2** (review: validator Error, guard transition, commit phase index sau load, thứ tự EnterPhase/PhaseStartedEvent, wording Restart + key)
- **Trạng thái:** **Approved / final.** Implementation plan viết sau khi xong Relic Giai đoạn 1. Không còn TBD.
- **Nguồn:** Quyết định brainstorm 2026-10-02 (Part 1–5, user duyệt) > `Hero_War_Multi_Phase_Relic_System_GDD_v2.docx`.
- **Liên quan:** `specs/2026-10-01-relic-system-design.md` (Relic Rev 6 — phase contract trỏ về spec này), `plans/2026-10-02-relic-system-phase1.md`.
- **Code gốc:** `Assets/_Game/Scripts` (Unity 2022.3.62f2, UniTask, DOTween, Odin, EventBus).
- **Thứ tự build (đã chốt):** Relic Core (Giai đoạn 1) → **Multi-Phase (spec này)** → các relic còn lại.

---

## 1. Scope

### Trong scope
- Level gồm 2–3 phase, mỗi phase là 1 map bình thường (`LevelConfigSO` + `MapGraphSO` + prefab riêng), nối tiếp nhau.
- Hoàn thành mục tiêu phase 1/2 → mở Exit Door → player đi vào cửa → Inter Ads → Quick Fade → load phase kế, **giữ trạng thái player**.
- Tách vòng đời **Run** (cả level) và **Phase** (1 map) trong `GameManager`.
- Restart / Revive / Lose / Go Home trong level nhiều phase.
- Nối Relic vào phase (`EnterPhase`, eligibility phase kế, Idle gate).

### Ngoài scope
- Lưu giữa run (kill app / Go Home ở phase 2–3 → chơi lại từ phase 1).
- Analytics riêng cho phase (`Phase_complete_*`) — chỉ thêm khi có yêu cầu.
- `GodGuidesPathfinder` (đang bị remove).
- Phase-exit door mở bằng lever (cửa thoát phase chỉ mở khi xong mục tiêu).

### Tiêu chí thành công
1. Level thường (không có `nextPhases`) chạy y hệt hiện tại — normal level = Run có 1 Phase.
2. Qua phase: Power, Weapon, Skin, God Blessing, số revive, Relic/Energy được giữ; countdown reset theo phase mới.
3. Chỉ phase cuối mới Win (popup, lưu tiến độ, `Level_complete`, AppsFlyer) — đúng 1 lần mỗi run.
4. Restart ở phase bất kỳ → phase 1, reset toàn bộ run state như bắt đầu level — **ngoại trừ** key Reward Room đã nhận (giữ theo behavior hiện tại, §6.6).
5. `PhaseRunState`, scanner, validation test được bằng EditMode.

---

## 2. Quyết định đã chốt

| # | Quyết định |
|---|---|
| M1 | Ba map riêng nối tiếp: phase = 1 level bình thường; xong phase N → load phase N+1 như load level. |
| M2 | Main Target = goal `levelType` sẵn có của map phase đó (Boss / End Room chest / Princess). Goal flow phase 1/2 chạy y như hiện tại; chỉ thay khoảnh khắc Win bằng hoàn thành phase. |
| M3 | Exit Door = `DoorEntity` có sẵn, GD đặt lên node; khóa suốt phase, mở khi goal phase hoàn thành; player chạm cửa đã mở để chuyển phase. |
| M4 | Carry-over: giữ Weapon/Skin, booster (God Blessing state), **reset countdown** theo `timerSeconds` phase mới, **revive count dùng chung cả run**, Coin/Key đã persist sẵn, chơi intro ngắn hướng tới goal mới, tutorial chạy bình thường theo map. |
| M5 | Chuyển phase = Quick Fade + nhãn "Phase x/N" khi fade-in; Inter Ads (`ShowAdsInter`, theo countdown 45s của `AdsCountDownManager`) khi chạm cửa, trước fade. |
| M6 | Data: `LevelConfigSO.nextPhases : List<LevelConfigSO>` chỉ đặt trên config phase 1 (entry của database). Rỗng = level thường. Database và đánh số level không đổi. |
| M7 | Xong goal phase 1/2 → **dừng hẳn countdown** (như Win). |
| M8 | Cửa mở → camera lia tới cửa giống lever (có nút Skip), rồi trả camera, player về Idle. |
| M9 | Không thêm analytics phase. `Level_start` 1 lần/run, `Level_complete` + AppsFlyer chỉ ở phase cuối, `Level_fail` giữ nguyên. |
| M10 | Chết trên đường tới cửa → Revive không bật lại countdown; cửa vẫn mở. |
| M11 | `LevelStartedEvent` chỉ raise 1 lần mỗi run; event mới `PhaseStartedEvent` cho phần làm mới theo map. |
| M12 | Relic Giai đoạn 1 làm trước với 1 phase; Multi-Phase nối `EnterPhase` sau. |

---

## 3. Kiến trúc: Run vs Phase

```
Run  (1 lượt chơi level)                 Phase (1 map)
─────────────────────────                ─────────────────────────────
levelId, rootConfig, PhaseRunState       current LevelConfigSO / MapGraphSO
_reviveCount                             _enemyRemaining, completed/failed flags
LevelStartedEvent, Level_start           countdown (timerSeconds)
BoosterManager.SetLevelContext           PlayerPendingDamageQueue
RelicManager.BeginRun                    PhaseStartedEvent, RelicManager.EnterPhase
_pendingTreasure, key tracker prepare    objective HUD, offscreen indicator cache
Win: save progress, Level_complete       intro camera, tutorials của map
```

Normal level = Run có đúng 1 Phase (`PhaseCount = 1`, `IsLastPhase = true` ngay từ đầu) → mọi nhánh mới đều rơi về hành vi cũ.

### Thành phần

| Thành phần | Loại | Trách nhiệm |
|---|---|---|
| `PhaseRunState` | C# thuần (`Gameplay/Level/Phase/`) | Danh sách phase, index hiện tại, cờ completed/transitioning. Không biết Unity scene. |
| `LevelPhaseValidator` | static C# thuần (`Data/SO/Level/`) | Validate chuỗi phase; dùng cho Odin InfoBox + test. |
| `PhaseContentScanner` | static C# thuần (`Gameplay/Relic/`) | Quét tĩnh `spawnConfigs` của config → `RelicMechanic` (cho Relic eligibility phase kế). |
| `GameManager` | sửa | `StartLevel` (run) / `StartPhase` (map), `CompletePhase`, `TryEnterNextPhase` / `EnterNextPhaseFlowAsync`. |
| `LevelLoader` | sửa | `LoadConfigAsync(config, reuseMapInstance, PlayerSpawnMode, ct)`. |
| `PlayerController` | sửa | `ContinueAtNode(...)` giữ state; `ResumeAfterPhaseGoal()`. |
| `DoorEntity` / `DoorDataSO` | sửa | `isPhaseExit`; chạm được khi đã mở. |
| `InteractionResolver` / `PlayerInteractionHandler` | sửa | Kết quả `PhaseExitReached`; reveal cửa (camera như lever). |
| `PhaseLabelUI` | mới (`UI/`) | Nhãn "Phase x/N" khi fade-in. |

---

## 4. Data

### 4.1 `LevelConfigSO`
```csharp
[Title("Multi-Phase")]
[Tooltip("Chỉ đặt trên config phase 1. Rỗng = level thường.")]
public List<LevelConfigSO> nextPhases = new();
```
- Phase 2/3 là `LevelConfigSO` bình thường, **không** nằm trong `LevelDatabaseSO`.
- Field của phase 2/3 bị bỏ qua: `playerStartPower` (Power mang từ phase trước), `nextPhases`.
- Field dùng theo phase: `levelType`, `mapGraphSO`, `mapType`, `timerSeconds`, `spawnConfigs`, intro camera, `enemyPoolOverride`.
- `relicPoolOverride` chỉ đọc từ config phase 1 (Relic pool theo run).

### 4.2 `DoorDataSO`
```csharp
[Tooltip("Cửa thoát phase: khoá đến khi xong goal phase, không dùng lever.")]
public bool isPhaseExit;
```
- GD tạo asset cửa thoát phase riêng (`isPhaseExit = true`), `requiredTriggerIds` để trống.
- `DoorEntity.IsPhaseExit => GetData<DoorDataSO>()?.isPhaseExit == true`.

### 4.3 Validation (`LevelPhaseValidator`, hiện bằng Odin `InfoBox` trên `LevelConfigSO`)

| Điều kiện | Mức |
|---|---|
| Phase không phải cuối (phase 1 khi có `nextPhases`, phase 2 khi có phase 3) **không** có đúng 1 cửa `isPhaseExit` trong `spawnConfigs` | Error |
| Phase cuối có cửa `isPhaseExit` | **Error** (cửa không bao giờ dùng được; runtime có guard §8.3) |
| Config trong `nextPhases` có `nextPhases` không rỗng (lồng nhau) | Error |
| `nextPhases` chứa null / chứa chính nó / trùng phần tử | Error |
| `nextPhases.Count > 2` | **Error** (GDD tối đa 3 phase; kiến trúc hỗ trợ N — muốn mở rộng chỉ cần hạ về Warning) |
| Cửa `isPhaseExit` có `requiredTriggerIds` | Warning (bị bỏ qua) |

Hàm thuần: `static List<PhaseValidationIssue> Validate(LevelConfigSO root)`; `PhaseValidationIssue { Severity, Message }`. Runtime gặp lỗi (thiếu cửa) → `GameLogger.LogError`, level vẫn chơi được đến goal; không có cửa thì kẹt ở phase đó (lỗi data, không fallback ngầm).

---

## 5. `PhaseRunState`

```csharp
public sealed class PhaseRunState
{
    public PhaseRunState(LevelConfigSO rootConfig);   // phases = [root] + root.nextPhases (bỏ null)
    public LevelConfigSO RootConfig { get; }
    public IReadOnlyList<LevelConfigSO> Phases { get; }
    public int PhaseCount { get; }
    public int CurrentPhaseIndex { get; }
    public LevelConfigSO CurrentConfig { get; }
    public LevelConfigSO NextConfig { get; }          // null ở phase cuối
    public bool IsMultiPhase => PhaseCount > 1;
    public bool IsLastPhase { get; }
    public bool IsPhaseCompleted { get; }
    public bool IsTransitioning { get; }

    public bool TryCompletePhase();     // false nếu đã completed hoặc là phase cuối
    public bool TryBeginTransition();   // cần IsPhaseCompleted && !IsTransitioning && !IsLastPhase
    public void EnterNextPhase();       // index++, IsPhaseCompleted = false, IsTransitioning = false
    public void CancelTransition();     // IsTransitioning = false (flow bị huỷ)
}
```
- `GameManager` sở hữu (`_phaseRun`), tạo mới mỗi `StartLevel` (đầu run).
- Phase cuối: `TryCompletePhase()` trả false → `TriggerLevelComplete` đi nhánh Win cũ.

---

## 6. Luồng GameManager

### 6.1 Tách `StartLevel` / `StartPhase`
```
LoadLevelImmediateAsync(levelId)          // đầu run (LoadLevel / Next / Restart)
  └─ config = LevelLoader.LoadConfigAsync(dbConfig, reuse, FreshRun)
  └─ StartLevel(config, progressLevelId)  // RUN
        _phaseRun = new PhaseRunState(config)
        _reviveCount = 0; _pendingTreasure = HasEnoughKeys()
        _rewardRoomKeyTracker.PrepareForLevel(levelId)
        BoosterManager.SetLevelContext(config, levelId)
        LevelStartedEvent; Firebase Level_start
        RelicManager.BeginRun(levelId, config)      // raise PhaseEnteredEvent(0)
        StartPhase(config)
  
StartPhase(config)                        // PHASE (cả phase 0 lẫn 1..N)
    _currentConfig = config
    _enemyRemaining = CountEnemyTargets(config)
    _levelCompleted = _levelFailed = false
    _movementWasPausedForTimeout = false; _currentLoseReason = EnemyOrTrap
    PlayerPendingDamageQueue.Clear(); player.SetTimeUpLock(false)
    booster bar interactable; RefreshSword/GodBlessing interactable
    StopCountdown()                       // countdown thật bắt đầu sau intro
    ApplyColorTheme(config.mapType)
    if PhaseIndex >= 1: RelicManager.EnterPhase(PhaseIndex, config)   // phase 0 đã vào qua BeginRun
    PhaseStartedEvent { LevelId, PhaseIndex, PhaseCount, Config }       // raise SAU CÙNG
```
- **Thứ tự cố định:** mọi state theo phase (GameManager, Relic) cập nhật xong **trước** khi raise `PhaseStartedEvent` → subscriber nhận event thấy toàn hệ thống đã ở phase mới. Phase 0: `BeginRun` (raise `PhaseEnteredEvent(0)`) chạy trước `StartPhase` → cùng quy tắc.
- `StartLevel(config, progressLevelId)` public giữ nguyên signature (code ngoài vẫn gọi được).
- `StartLevelCountdown`, `EnsureReviveCountdown`, `HandleLevelTimeUp`, time-up cutscene dùng `_currentConfig` = config phase hiện tại → tự đúng theo phase.

### 6.2 `TriggerLevelComplete` rẽ nhánh
```csharp
private void TriggerLevelComplete(LevelResultType resultType)
{
    if (_levelCompleted || _levelFailed) return;
    if (_phaseRun != null && !_phaseRun.IsLastPhase) { CompletePhase(resultType); return; }
    ... // nhánh Win cũ giữ nguyên
}
```
Ba nguồn goal (`HandleBossDefeated`, `HandlePrincessSaved`, `HandleEndRoomRescued`) không đổi.

### 6.3 `CompletePhase(resultType)` (phase 1/2)
1. `_phaseRun.TryCompletePhase()`; false → return.
2. `InGameUI.StopCountdown()` (M7). **Không** `SaveNextLevelProgress`, **không** `LevelCompleteEvent`, không Firebase/AppsFlyer, không WinFlow. `_levelCompleted` **giữ false** (player còn có thể chết trên đường tới cửa).
3. Raise `PhaseGoalCompletedEvent { PhaseIndex, ResultType }`.
4. `PhaseExitRevealFlowAsync(_gameStateFlowCts.Token)`:
   - Chờ goal sequence của player kết thúc trước khi reveal:
     - Princess / End Room: event raise ở cuối `ExecuteAsync` của state → `await UniTask.Yield()` là đủ.
     - Boss: event raise trong `OnDefeated` giữa `PlayerAttackState` → `WaitUntil(player ở PlayerIdleState)` với failsafe giống time-up (`TimeUpIdleFailsafeSeconds`). Trường hợp Boss node có Princess → xem §15.
   - `IsPhaseExitRevealRunning = true`; tìm cửa `isPhaseExit` trên map (`MapController.Current`); không có → `LogError`, bỏ qua bước camera.
   - `door.Open()`; camera như lever: `cameraController.SetInputEnabled(false)` → `FocusWorldPositionAsync(door.position)` song song `door.WaitForOpenAsync()` → `ReturnToFollowAsync` (nút Skip dùng chung `SetLeverCameraSkipVisible` / `SkipLeverCameraFocus` → cancel skip token) → `finally`: `SnapToFollowTarget`, bật lại camera input.
   - `player.ResumeAfterPhaseGoal()`; `IsPhaseExitRevealRunning = false`.
   - Toàn bộ trong `try/catch OperationCanceledException` + `finally` reset cờ.

Logic camera + skip được tách thành helper dùng chung với lever thay vì copy. **Thực tế (implementation 2026-10-06):** helper là `PlayerInteractionHandler.RunCameraFocusAsync(...)` (private, dùng chung `_leverSkipCts` nên nút Skip hoạt động cho cả lever và cửa thoát), không phải file `CameraFocusSequence`; `ActivateLeverAsync` gọi lại helper này (hành vi lever không đổi). Chờ goal sequence xong dùng thêm cờ `_phaseGoalSequenceDone` (Princess / End Room không tự về Idle; Boss node có Princess).

### 6.4 `TryEnterNextPhase()` / `EnterNextPhaseFlowAsync()`
Gọi từ `PlayerInteractionHandler` khi kết quả `PhaseExitReached` (qua `TryEnterNextPhase`, xem guard §8.3).
```
public bool TryEnterNextPhase()            // sync, caller biết ngay có chuyển hay không
    if _phaseRun == null || !_phaseRun.TryBeginTransition() return false
    EnterNextPhaseFlowAsync().Forget(); return true

EnterNextPhaseFlowAsync():
player.SetInputEnabled(false); InGameUI.SetGameplayHudInputEnabled(false)
ShowAdsInter("Phase_Exit")
new flow CTS (_gameStateFlowCts cancel/dispose như LoadLevelFlowAsync)
LevelTransitionFlow.LoadPhaseWithQuickFadeAsync(nextConfig, nextIndex, phaseCount, token,
    load:   LoadPhaseConfigAsync(nextConfig, token)
    reveal: PhaseLabelUI.Show(nextIndex + 1, phaseCount)
    intro:  FinishIntroPhaseAsync(playIntro: true, token)   // intro + StartLevelCountdown
    prepareCamera: _levelIntro.PrepareCameraBeforeReveal(_currentConfig, true))
catch OperationCanceledException → _phaseRun.CancelTransition()   // Restart/Home huỷ giữa chừng

LoadPhaseConfigAsync(nextConfig, token) → bool:
    loaded = await LevelLoader.LoadConfigAsync(nextConfig, reuseMapInstance: true, KeepState, token)
    if loaded == null → LogError, _phaseRun.CancelTransition(), return false
    _phaseRun.EnterNextPhase()              // COMMIT index CHỈ sau khi load thành công
    StartPhase(nextConfig)
    return true
```
- `CurrentPhaseIndex` chỉ đổi khi map phase mới đã load xong → cancel / load lỗi không làm index lệch với map thực tế.
- Load lỗi: `LoadPhaseWithQuickFadeAsync` nhận `false` → xử lý như load level lỗi hiện tại (log + ẩn fade); player ở trạng thái hỏng → người chơi Restart/Home. Không thử khôi phục map cũ (map cũ đã bị destroy).
- Cancel giữa chừng (Restart/Home): index chưa commit → `CancelTransition()`; Restart/Home tự tạo run mới.
- `LoadPhaseWithQuickFadeAsync` = biến thể của `LoadWithQuickFadeAsync` nhận `LevelConfigSO` thay vì `levelId` (phần fade/ShowGameplay/reveal dùng chung, tách private helper).
- `ShowAdsInter` đã tự bỏ qua level 0 và lượt skip từ rewarded — giữ nguyên.

### 6.5 `BoosterManager`
- Không gọi `ResetAll` khi đổi phase (God Blessing giữ, M4).
- Subscribe `PhaseStartedEvent` → `hintPathVisualizer?.HidePath()`, nếu Divine Sword targeting đang active thì `CancelDivineSword()` (không thể xảy ra theo flow, phòng thủ).
- Free booster: tính theo run (`SetLevelContext` chỉ ở `StartLevel`).

### 6.6 Reward Room key tracker
- `Gameplay/Level/RewardRoomKeyTracker.cs`: `HashSet<string>` trong RAM, **không persist**; `PrepareForLevel` chỉ clear khi đổi `levelId` → key đã nhận được giữ qua Restart cùng level (hành vi cũ, giữ nguyên, áp dụng cho mọi phase).
- `BuildKey` đổi từ `"{levelId}:{nodeId}:{rewardIndex}"` → `"{levelId}:{phaseIndex}:{nodeId}:{rewardIndex}"`; `TryClaim` / `HasClaimed` thêm tham số `phaseIndex`. `GameManager.TryClaimRewardRoomKey` / `HasClaimedRewardRoomKey` truyền `_phaseRun?.CurrentPhaseIndex ?? 0` (signature public của GameManager không đổi).

---

## 7. Player

### 7.1 `LevelLoader.LoadConfigAsync`
```csharp
public enum PlayerSpawnMode { FreshRun, KeepState }
public UniTask<LevelConfigSO> LoadConfigAsync(LevelConfigSO config, bool reuseMapInstance,
                                              PlayerSpawnMode spawnMode, CancellationToken ct);
```
- `LoadLevelAsync(levelId, …)` = `_database.GetConfig(levelId)` → `LoadConfigAsync(config, reuse, FreshRun, ct)` (giữ API cũ).
- Phase kế: `reuseMapInstance: true` → map bị destroy vì khác `mapGraphSO`, nhưng **giữ addressable item/pool**; đổi `mapType` thì nhánh `themeChanged` sẵn có tự xử lý.
- `FreshRun` → `player.Initialize(startNode, startPower, faceRight)` như hiện tại. `KeepState` → `player.ContinueAtNode(startNode, faceRight)`.

### 7.2 `PlayerController.ContinueAtNode(MapNode startNode, bool faceRight)`
- Giữ: Power, Weapon (+ weapon VFX), Skin, God Blessing visual, `_isDying = false` guard.
- Reset như `Initialize`: vị trí/node hiện tại, hướng mặt, cancel interaction CTS, hurt reaction, pending move, path visual, time-up lock, `StateMachine → Idle`, sorting, reachable ground rings.
- Plan sẽ đọc `Initialize` và chia thành `ResetRuntimeState()` (dùng chung) + phần reset loadout (chỉ `Initialize`).

### 7.3 `PlayerController.ResumeAfterPhaseGoal()`
- `ResetInteractionCts()`; nếu `!IsState<PlayerDeadState>()` → `StateMachine.ChangeState(IdleState, force: true)`, `SetInputEnabled(true)`, `RefreshReachableGroundRings()`.
- `InGameUI.SetGameplayHudInputEnabled(true)` (do GameManager gọi cùng lúc).
- Công chúa vẫn dance loop trên node của mình; End Room chest giữ trạng thái đã mở.

---

## 8. Exit Door & interaction

### 8.1 `DoorEntity`
```csharp
public bool IsPhaseExit { get; }   // từ DoorDataSO
public override bool DisablesNodeSelection => !(IsPhaseExit && IsOpened);
```
- Cửa thoát: không subscribe lever (bỏ qua `requiredTriggerIds`), chỉ mở bằng `Open()` từ `CompletePhase`.
- `IsBlocked` / `IsHardBlocking` giữ logic cũ (đóng = chặn; mở = đi được).

### 8.2 `InteractionResolver`
- Thêm `InteractionResultType.PhaseExitReached`.
- Node có `DoorEntity { IsPhaseExit: true, IsOpened: true }` → `PhaseExitReached` (ưu tiên trước Empty; node cửa không chứa entity khác — validator cảnh báo nếu có).
- Node cửa thoát **đi ngang qua** giữa path không trigger (chỉ destination, như teleport gate).

### 8.3 `PlayerInteractionHandler`
- `PhaseExitReached` → player dừng tại node cửa, `PlayIdle` → `GameManager.Instance.TryEnterNextPhase()`.
- **Guard phòng thủ:** trả `false` (data sai: cửa thoát ở phase cuối, phase chưa completed, đang transition, `_phaseRun` null) → `GameLogger.LogWarning`, player `ChangeState(Idle)` + `SetInputEnabled(true)` + `RefreshReachableGroundRings()` — **không** để player kẹt với input tắt. Chỉ khi trả `true` thì GameManager mới tắt input (trong flow).
- Không raise `NodeInteractedEvent` / `NodePowerEffectEvent` (không phải node có hiệu ứng Power).

---

## 9. Events (`GameEvents.cs`)

| Event | Raise | Consumer |
|---|---|---|
| `LevelStartedEvent { LevelId }` | `StartLevel` — **1 lần/run** (không đổi) | BoosterManager.ResetAll, BoosterBar tween, InGameUI level text |
| `PhaseStartedEvent { LevelId, PhaseIndex, PhaseCount, LevelConfigSO Config }` | `StartPhase` — mọi phase (gồm phase 0) | InGameUI objective, OffscreenIndicatorController cache, BoosterManager (hint path), RelicManager (không dùng — đi qua `EnterPhase` trực tiếp) |
| `PhaseGoalCompletedEvent { PhaseIndex, LevelResultType ResultType }` | `CompletePhase` | (mở rộng sau: UI, analytics) |
| `LevelCompleteEvent` | chỉ phase cuối (không đổi) | như cũ |

- `InGameUI`: `OnLevelStarted` giữ `UpdateLevelTxt`; objective chuyển sang `OnPhaseStarted` → `UpdateObjective(evt.Config.levelType, evt.LevelId)`.
- `OffscreenIndicatorController`: thêm subscribe `PhaseStartedEvent` → cùng logic mark dirty như `OnLevelStarted`.

---

## 10. UI

- **`PhaseLabelUI`** (child của `InGameUI` hoặc `FadeUI`): `Show(int phaseNumber, int phaseCount)` → text "Phase 2/3", tween hiện ~1s rồi ẩn trong lúc fade-out; `SetUpdate(true)`, kill tween khi disable. Level thường không hiện.
- HUD level text giữ "Level N" suốt run.
- Không có popup giữa phase.

---

## 11. Restart / Revive / Lose / Go Home

| Tình huống | Hành vi |
|---|---|
| Restart (phase bất kỳ) | `LoadLevelFlowAsync(_currentLevelId, QuickFade)` load database config = phase 1 → `StartLevel` tạo `PhaseRunState` mới, `BeginRun` Relic, reset revive/booster/Power/Weapon/Skin — **reset toàn bộ run state, ngoại trừ key Reward Room đã nhận** (giữ theo behavior hiện tại của `RewardRoomKeyTracker`, mọi phase, §6.6). `reuseMapInstance` chỉ reuse khi `mapGraphSO` trùng → không dính map phase 2. |
| Lose ở phase N | Popup Lose như cũ; `Level_fail_{level}` không đổi. |
| Revive ở phase N | Ở lại phase N; giữ Power/Relic/Energy; `_reviveCount` dùng chung run (`maxRevivesPerLevel` cho cả level); `RelicManager.NotifyRevived()`. |
| Chết sau goal phase (trên đường tới cửa) | Revive bình thường; `EnsureReviveCountdown` **bỏ qua khi `_phaseRun.IsPhaseCompleted`** (M10); cửa vẫn mở. Hết giờ không thể xảy ra (countdown đã dừng). |
| Go Home / kill app giữa phase 2–3 | Không lưu giữa run; lần sau chơi lại từ phase 1. `RelicManager.EndRun()`. |
| Đang chuyển phase (`IsTransitioning`) | Input + HUD tắt; flow trên `_gameStateFlowCts` → Restart/Home cancel như hiện tại, `CancelTransition()`. |
| Win popup / Treasure | Chỉ phase cuối; `_pendingTreasure` tính theo run (key thu ở mọi phase). |

---

## 12. Tích hợp Relic

Code từng relic **không đổi**. Thay đổi nằm ở `RelicManager`, `MapContentTracker`, GameManager.

| Thời điểm | Gọi |
|---|---|
| `StartLevel` (run) | `RelicManager.BeginRun(levelId, rootConfig)` → `RunResetEvent` + `PhaseEnteredEvent(0)` (như Relic plan). |
| `StartPhase` n ≥ 1 | `RelicManager.EnterPhase(n, phaseConfig)` → `Run.NotifyPhaseEntered(n)` + `PhaseEnteredEvent(n)`; tính lại `_nextPhaseMechanics`. |
| Revive / Go Home | `NotifyRevived()` / `EndRun()` như cũ. |

- `RelicManager.CurrentPhase` = `GameManager.PhaseRun?.CurrentPhaseIndex ?? 0`.
- Energy, relic sở hữu, reroll budget, pending popup **giữ qua phase**.
- **Eligibility "phase hiện tại hoặc kế":** `MapContentTracker` chỉ đếm map đang mở (không còn `phaseIndex`); phase kế = `PhaseContentScanner.Scan(nextConfig)` tính 1 lần khi `BeginRun`/`EnterPhase`, cache; phase cuối = `None`. `CountEligible` dùng `tracker.GetAvailable() | _nextPhaseMechanics`.
- `PhaseContentScanner` duyệt `config.spawnConfigs` → `EntityEntry.data` + item type hiệu lực (`useItemTypeOverride`) → `RelicMechanicClassifier.Classify(EntityDataSO, ItemType)` (lõi dùng chung với runtime). Nội dung sinh runtime (Ambush) không tính — giống phase hiện tại.
- **Idle gate** thêm: `!PhaseRun.IsTransitioning && !IsPhaseExitRevealRunning`. Sau goal phase 1/2 (`IsLevelEnded` = false) popup vẫn được mở ở Idle trên đường tới cửa. Pending popup còn lúc chạm cửa → mang sang phase mới, mở ở Idle đầu tiên sau intro (Tutorial → Popup).

---

## 13. Điểm móc vào code

| File | Thay đổi |
|---|---|
| `Data/SO/Level/LevelConfigSO.cs` | `nextPhases`; Odin InfoBox gọi `LevelPhaseValidator`. |
| `Data/SO/Level/LevelPhaseValidator.cs` | Mới. |
| `Data/SO/Entity/DoorDataSO.cs` | `isPhaseExit`. |
| `Gameplay/Entity/DoorEntity.cs` | `IsPhaseExit`, `DisablesNodeSelection`, bỏ lever khi là cửa thoát. |
| `Gameplay/Level/Phase/PhaseRunState.cs` | Mới. |
| `Gameplay/Level/LevelLoader.cs` | `LoadConfigAsync`, `PlayerSpawnMode`. |
| `Gameplay/Level/LevelTransitionFlow.cs` | `LoadPhaseWithQuickFadeAsync` + helper fade dùng chung. |
| `Manager/GameManager.cs` | `_phaseRun`, `PhaseRun` getter, `StartLevel`/`StartPhase`, `CompletePhase`, `PhaseExitRevealFlowAsync`, `TryEnterNextPhase` / `EnterNextPhaseFlowAsync`, `IsPhaseExitRevealRunning`, guard `EnsureReviveCountdown`, key tracker theo phase. |
| `Manager/BoosterManager.cs` | Subscribe `PhaseStartedEvent` (hint path / divine sword). |
| `Gameplay/Player/PlayerController.cs` | `ContinueAtNode`, `ResumeAfterPhaseGoal`, tách `ResetRuntimeState`. |
| `Gameplay/Player/InteractionResolver.cs` | `PhaseExitReached`. |
| `Gameplay/Player/PlayerInteractionHandler.cs` | Xử lý `PhaseExitReached`; lever dùng `CameraFocusSequence`. |
| `Gameplay/Player/CameraFocusSequence.cs` | Mới — camera focus + skip dùng chung lever/cửa thoát. |
| `Gameplay/Relic/PhaseContentScanner.cs` | Mới. |
| `Gameplay/Relic/RelicManager.cs` | `EnterPhase`, `CurrentPhase`, `_nextPhaseMechanics`, Idle gate (đã có từ Relic GĐ1, sửa thêm). |
| `UI/InGameUI.cs`, `UI/OffscreenIndicatorController.cs` | Subscribe `PhaseStartedEvent`. |
| `UI/PhaseLabelUI.cs` | Mới. |
| `Core/Events/GameEvents.cs` | `PhaseStartedEvent`, `PhaseGoalCompletedEvent`. |
| `Gameplay/Level/RewardRoomKeyTracker.cs` | Khoá có `phaseIndex`. |

---

## 14. Testing

### 14.1 EditMode (`ToolEditor/Editor/Tests/MultiPhase/`, folder Editor không asmdef)

| Test | Nội dung |
|---|---|
| `PhaseRunStateTests` | Level thường: `PhaseCount = 1`, `IsLastPhase`, `TryCompletePhase` false. 2 `nextPhases` → 3 phase. `TryCompletePhase` → `TryBeginTransition` → `EnterNextPhase` tăng index, reset completed. Không vượt phase cuối. Begin transition 2 lần → lần 2 false. `CancelTransition` cho phép begin lại. Null trong `nextPhases` bị bỏ. |
| `PhaseContentScannerTests` | Bomber → Enemy+Bomb; item Ads không tính Item; Key → None; `useItemTypeOverride` áp dụng; DeBuff → NegativeItem+Item; config null → None. |
| `LevelPhaseValidatorTests` | Thiếu cửa thoát phase 1/2 → Error; phase cuối có cửa → Error; `nextPhases.Count > 2` → Error; lồng nhau → Error; trùng/chứa chính nó → Error; level thường hợp lệ → không có issue. |
| `RewardRoomKeyTrackerTests` | Cùng `nodeId` khác `phaseIndex` → không bị coi là đã nhận. |

### 14.2 Thủ công (Play mode, level test 3 phase: Boss / Princess / End Room)
1. Xong goal phase 1: countdown dừng, cửa mở, camera lia tới cửa (Skip chạy), player về Idle điều khiển được; không Win popup, không lưu tiến độ.
2. Chạm cửa: Inter Ads (đúng countdown 45s) → fade → "Phase 2/3" → intro → countdown mới theo `timerSeconds` phase 2.
3. Giữ Power / Weapon / Skin / God Blessing / số revive; HUD objective đúng phase 2; offscreen indicator đúng.
4. Chết trên đường tới cửa → Revive: countdown không chạy lại. Restart ở phase 2 → phase 1, state sạch.
5. Phase 3 xong goal → Win bình thường, lưu tiến độ, `Level_complete` 1 lần.
6. Level thường (không `nextPhases`): regression — mọi flow như trước (Win, Lose, Revive, Restart, lever door, Reward Room key).
7. Relic (sau Relic Core): Energy + relic giữ qua phase; popup không mở lúc fade / camera lia tới cửa; Power Master / First Blood reset khi sang phase.

---

## 15. Rủi ro & lưu ý

| Rủi ro | Xử lý |
|---|---|
| Boss chết bằng Divine Sword (BoosterManager raise `BossDefeatedEvent` trễ) | `CompletePhase` chờ player Idle (failsafe) trước reveal; Divine Sword flow tự đưa player về Idle. |
| Boss node có Princess (Attack → SaveTheGirl) | Goal là `levelType`; Boss level complete ngay khi Boss chết; SaveTheGirl tiếp tục chạy → reveal chờ Idle/state kết thúc với failsafe. Plan kiểm tra cụ thể. |
| `ContinueAtNode` bỏ sót state của `Initialize` | Tách `ResetRuntimeState()` dùng chung, chỉ loadout là khác. |
| `_gameStateFlowCts` bị cancel giữa transition | `CancelTransition()` + guard; Restart/Home tự load lại sạch. |
| Listener khác của `LevelStartedEvent` cần chạy mỗi phase | Đã rà: BoosterManager, BoosterBar, InGameUI, OffscreenIndicatorController — 2 cái cuối chuyển/sub thêm `PhaseStartedEvent`. Plan grep lại trước khi code. |
| Tutorial gắn với level (`LeverTutorialManager`, …) | Chạy theo map như hiện tại (M4); plan kiểm tra tutorial nào key theo `levelId` để không chạy lặp sai. |
