# 3c-2 — Tách flow Revive / Hết giờ / Hiện cửa thoát phase khỏi GameManager

Ngày 2026-11-04, branch `relic-system`. Tiếp nối 3c-1 (`LevelRunState`). Khuôn: class C# thuần như `LevelIntroFlow` (`Initialize(...)` nhận dependency tường minh, GameManager sở hữu `readonly`).

## 1. Mục đích

GameManager (1061 dòng) không còn ôm các luồng async dài; sửa lỗi `async void` ở revive; gom đoạn đổi flow token lặp 6 lần.

## 2. Hiện trạng → quyết định

| Luồng (GameManager) | Dòng | Vấn đề | Quyết định |
|---|---|---|---|
| `ExecuteReviveAsync` + `ExecuteReviveFromTimeoutAsync` | ~75 | 2 hàm `async void` trùng phần đầu/cuối. Bấm Home trong 0.25 s chờ sau fade revive → `OperationCanceledException` không ai bắt, Unity log lỗi | **`ReviveFlow`** (gộp, `UniTask`, bắt OCE) |
| `HandleLevelTimeUpFlowAsync` | ~70 | Khoá player/camera/HUD, chờ Idle, cutscene — trộn với ghi state + ads + analytics | **`LevelTimeUpFlow`** chỉ phần trình diễn, trả `bool` "đã chạy hết → thua"; GameManager giữ phần ghi state/ads/analytics |
| `PhaseExitRevealFlowAsync` + `FindPhaseExitDoor` | ~55 | Tự chứa (player, cửa, tutorial cửa) | **`PhaseExitRevealFlow`** |
| `TriggerLevelComplete` + `WinFlowAsync`, `HandleLevelFailed` + `LoseFlowAsync` | ~50 | Ngắn; phần lớn là ghi state, lưu tiến độ, ads, analytics, raise event — đúng việc của GameManager | **Giữ ở GameManager** (khác đề xuất ban đầu `LevelEndFlow`: tách ra sẽ thành túi callback về GameManager — nguyên tắc 7) |
| `EnterNextPhaseFlowAsync` + `LoadPhaseConfigAsync` | ~60 | Gắn chặt pipeline load (`_levelLoader`, background, `StartPhase`, flow token) như `LoadLevelFlowAsync` | **Giữ ở GameManager** (cạnh luồng load level) |
| Cancel → Dispose → new `_gameStateFlowCts` | 6 chỗ | Lặp | **`RestartFlowCts()`** |

Ước tính GameManager còn ~880–900 dòng (thấp hơn mức 650–700 ước lúc chọn B vì Win/Lose và vào phase được giữ lại có lý do). Phần còn lại giảm tiếp ở 3d.

## 3. Hướng phụ thuộc

```
GameManager ──sở hữu, gọi──▶ ReviveFlow / LevelTimeUpFlow / PhaseExitRevealFlow (HeroTower.Level, C# thuần)
Các flow ──dùng──▶ PlayerController, CameraController, GameplayHudGate, LevelRunState, LevelTimeUpCutsceneController, PhaseDoorTutorialManager, IScreenFader
Các flow ✗ không gọi GameManager.Instance / RelicManager.Instance / UIManager / ads / analytics
```
GameManager vẫn là nơi gọi `RelicManager.NotifyRevived`, ads, analytics, raise event kết quả.

## 4. Thiết kế

### 4.1 `Gameplay/Level/ReviveFlow.cs`
```csharp
public sealed class ReviveFlow
{
    void Initialize(CameraController camera, PlayerController player, GameplayHudGate hud, LevelTimeUpCutsceneController timeUpCutscene);
    bool IsRunning { get; }
    UniTask RunAsync(LevelLoseReason reason, bool resumeMovementAfterTimeout, IScreenFader fader, CancellationToken token);
}
```
- `IsRunning = true` khi bắt đầu, `false` trong `finally`.
- `EnemyOrTrap` = thân `ExecuteReviveAsync` cũ (sau phần đầu chung): Revive(power) → khoá input → VFX → `Unlock(LevelEnd)` → fade out → chờ 0.25 s (token) → `ReleaseRangeAttackHold` → resume / resolve node.
- `Timeout` = thân `ExecuteReviveFromTimeoutAsync` cũ: cleanup cutscene → snap + mở camera → `SetTimeUpLock(false)` → `Unlock(TimeUp | LevelEnd)` → fade out → nếu `resumeMovementAfterTimeout` thì đi tiếp. Không dùng token (giữ như cũ).
- Bắt `OperationCanceledException` (bỏ qua), không ném ra ngoài.

GameManager:
```csharp
public void Revive()
{
    if (!_run.TryBeginRevive()) return;
    RelicManager.Instance?.NotifyRevived();
    EnsureReviveCountdown();
    _reviveFlow.RunAsync(_run.LoseReason, _run.ConsumeMovementPausedForTimeout(), _screenFader, CurrentFlowToken).Forget();
}
public bool IsReviveInProgress => _reviveFlow.IsRunning;
```
Xoá `ExecuteReviveAsync`, `ExecuteReviveFromTimeoutAsync`. Thứ tự `EnsureReviveCountdown` / mở khoá trong nhánh Timeout đổi chỗ nhưng **cùng frame** → không thấy khác.

### 4.2 `Gameplay/Level/LevelTimeUpFlow.cs`
```csharp
public sealed class LevelTimeUpFlow
{
    void Initialize(CameraController camera, PlayerController player, GameplayHudGate hud, LevelRunState run, LevelTimeUpCutsceneController cutscene);
    UniTask<bool> RunAsync(LevelConfigSO config, CancellationToken token); // true = cutscene chạy hết → GameManager xử lý thua
}
```
Thân = `HandleLevelTimeUpFlowAsync` cũ từ `SetTimeUpLock(true)` tới hết delay 0.8 s. Nhánh "đã kết thúc / player chết" và nhánh huỷ (OCE) giữ nguyên phần mở khoá rồi trả `false`. Hằng `IdleFailsafeSeconds = 10f` trong flow.

GameManager:
```csharp
private async UniTaskVoid HandleLevelTimeUpFlowAsync(CancellationToken token)
{
    if (!await _timeUpFlow.RunAsync(_currentConfig, token)) return;
    if (!_run.TryLose(LevelLoseReason.Timeout)) return;
    RestartFlowCts();
    // LevelTimeExpiredEvent, Firebase "Level_timeout_N", LogLevelFailEvent, ShowAdsInter("Lose_Level"), RaiseLevelLost — như cũ
}
```

### 4.3 `Gameplay/Level/PhaseExitRevealFlow.cs`
```csharp
public sealed class PhaseExitRevealFlow
{
    void Initialize(PlayerController player, LevelRunState run, PhaseDoorTutorialManager phaseDoorTutorial);
    bool IsRunning { get; }
    UniTask RunAsync(int phaseIndex, CancellationToken token);
}
```
Thân = `PhaseExitRevealFlowAsync` + `FindPhaseExitDoor` cũ (đọc `run.PhaseGoalSequenceDone`). Giữ comment hợp đồng hiện có (Boss chờ Idle; Princess/EndRoom dùng cờ; tutorial cửa tự mở lại input). `IsRunning` giữ true suốt tutorial cửa (PhaseDoorTutorialManager và RelicManager dựa vào đó).

GameManager: `CompletePhase` gọi `_phaseExitReveal.RunAsync(CurrentPhaseIndex, CurrentFlowToken).Forget();` — `IsPhaseExitRevealRunning => _phaseExitReveal.IsRunning`.

### 4.4 `RestartFlowCts()`
```csharp
private CancellationTokenSource RestartFlowCts()
{
    _gameStateFlowCts?.Cancel();
    _gameStateFlowCts?.Dispose();
    _gameStateFlowCts = new CancellationTokenSource();
    return _gameStateFlowCts;
}
```
Thay 6 chỗ: `LoadLevelFlowAsync`, `GoHomeFlowAsync`, `HandleLevelFailed`, time-up, `EnterNextPhaseFlowAsync`, `TriggerLevelComplete`. Hai chỗ so sánh `_gameStateFlowCts == flowCts` dùng giá trị trả về. `OnDisable` giữ nguyên (gán `null`).

### 4.5 Khởi tạo
`Awake`: `_reviveFlow.Initialize(cameraController, player, _hudGate, timeUpCutscene)`, `_timeUpFlow.Initialize(cameraController, player, _hudGate, _run, timeUpCutscene)`, `_phaseExitReveal.Initialize(player, _run, phaseDoorTutorialManager)`.

## 5. Giữ nguyên hành vi — khác biệt có chủ đích

Giữ nguyên mọi bước, thời lượng, thứ tự trong từng luồng; API public (`Revive`, `IsReviveInProgress`, `IsPhaseExitRevealRunning`, `CurrentFlowToken`).

Khác biệt:
1. Bấm Home / Restart trong lúc revive (sau thua do enemy) không còn log `OperationCanceledException` chưa bắt. Phần còn lại của revive vẫn bị bỏ qua như cũ.

## 6. Kiểm tra

- Các flow phụ thuộc `PlayerController` / `CameraController` (MonoBehaviour, Spine) → không viết EditMode cho flow; logic quyết định đã có test ở `LevelRunState`. Chạy toàn bộ EditMode để chống hồi quy (baseline 516/518, 2 fail PowerBalancer có sẵn).
- Grep: `async void` trong GameManager = 0; `_gameStateFlowCts = new` chỉ còn trong `RestartFlowCts`.
- Play: thua enemy → revive (đang đi dở / đứng yên); bấm Home ngay sau khi bấm Revive (không lỗi Console); hết giờ khi đang đi / đứng / đang đánh → cutscene → Lose → revive tiếp tục đi; hết giờ đúng lúc thắng hoặc chết; Restart giữa cutscene hết giờ; level nhiều phase: Boss / Princess / EndRoom xong goal → camera hiện cửa → đi qua; phase có tutorial cửa; Relic idle queue không chen vào lúc hiện cửa / revive.
