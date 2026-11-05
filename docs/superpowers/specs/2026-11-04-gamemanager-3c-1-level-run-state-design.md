# 3c-1 — LevelRunState: gom state lượt chơi khỏi GameManager

Ngày 2026-11-04, branch `relic-system`. Phương án **B** (user chọn): 3c-1 gom state + test, 3c-2 tách flow (spec riêng sau).

## 1. Mục đích

9 field state lượt chơi trong GameManager → một class C# thuần `LevelRunState` (dữ liệu **Runtime**, GameManager là single writer), luật thắng/thua/revive nằm trong hàm có ý nghĩa và có test EditMode. Chuẩn bị cho 3c-2 (flow đọc state này thay vì callback về GameManager). Xoá code chết `_enemyRemaining`.

## 2. Hiện trạng

| Field (GameManager) | Phạm vi | Ghi ở | Đọc ở |
|---|---|---|---|
| `_levelCompleted`, `_levelFailed` | phase | ApplyPhaseState, GoHome, HandleLevelFailed, TimeUp, Revive×2, TriggerLevelComplete | 9 guard `_currentConfig == null \|\| _levelCompleted \|\| _levelFailed`, `IsLevelEnded` (RelicManager) |
| `_currentLoseReason` (enum private) | phase | ApplyPhaseState, HandleLevelFailed, TimeUp | `Revive()` chọn luồng |
| `_reviveCount` + `maxRevivesPerLevel` | run | StartLevel, GoHome, Revive×2 | Revive×2, `RaiseLevelLost` (CanRevive) |
| `_pendingTreasure` | run | StartLevel, GoHome, CheckAllKeysCollected, RaiseLevelWon (xoá sau khi raise) | RaiseLevelWon |
| `_phaseGoalSequenceDone` | phase | ApplyPhaseState, HandlePrincessSaved, HandleEndRoomRescued | PhaseExitRevealFlowAsync |
| `_movementWasPausedForTimeout` | phase | ApplyPhaseState, TimeUp, revive hết giờ | revive hết giờ |
| `_levelPlayStartTime` | run | StartLevel, StartLevelCountdown (chỉ lần đầu) | GetLevelPlayDurationSec |
| `_enemyRemaining` + `CountEnemyTargets` | — | ApplyPhaseState, GoHome, HandleEnemyDefeated, HandleBossDefeated | **không ai đọc** (đã grep cả Tests) |

`_currentConfig` **giữ ở GameManager** (là tham chiếu config, dùng khắp nơi; `null` trong lúc load để các handler bỏ qua).

## 3. Hướng phụ thuộc

```
GameManager ──sở hữu, ghi──▶ LevelRunState (HeroTower.Level, C# thuần, không biết Unity/EventBus)
RelicManager ──đọc──▶ GameManager.IsLevelEnded (giữ nguyên API)
```

## 4. Thiết kế

### 4.1 `Gameplay/Level/LevelRunState.cs`
```csharp
public enum LevelOutcome { Playing, Won, Lost }
public enum LevelLoseReason { EnemyOrTrap, Timeout }   // thay enum private LoseReason

public sealed class LevelRunState
{
    // Run (1 lượt chơi level)
    void BeginRun(int maxRevives, bool hasPendingTreasure); // reviveCount 0, playStart chưa có, + BeginPhase()
    void Clear();                                          // Home: như BeginRun(0, false)
    int ReviveCount { get; }  int MaxRevives { get; }  bool CanRevive { get; } // ReviveCount < MaxRevives
    bool HasPendingTreasure { get; }
    void MarkTreasurePending();
    bool ConsumePendingTreasure();                         // trả giá trị rồi xoá
    void MarkPlayStarted(float now);                       // chỉ ghi lần đầu
    long GetPlayDurationSec(float now);                    // 0 nếu chưa bắt đầu; làm tròn như cũ

    // Phase (reset mỗi phase)
    void BeginPhase();                                     // Playing, EnemyOrTrap, goalDone=false, pausedForTimeout=false
    LevelOutcome Outcome { get; }  bool IsEnded { get; }   // Outcome != Playing
    LevelLoseReason LoseReason { get; }
    bool TryWin();                                         // Playing → Won
    bool TryLose(LevelLoseReason reason);                  // Playing → Lost (+ reason)
    bool TryBeginRevive();                                 // Lost && CanRevive → count++, Playing
    bool PhaseGoalSequenceDone { get; }  void MarkPhaseGoalSequenceDone();
    bool MovementPausedForTimeout { get; }
    void SetMovementPausedForTimeout(bool paused);
    bool ConsumeMovementPausedForTimeout();                // trả giá trị rồi xoá
}
```
Thời gian truyền vào (`now`) để class không phụ thuộc `Time` → test được.

### 4.2 GameManager
- `private readonly LevelRunState _run = new();` bỏ 8 field + enum `LoseReason`; giữ `[SerializeField] maxRevivesPerLevel`, `_currentConfig`.
- `private bool IsPlaying => _currentConfig != null && !_run.IsEnded;` thay 9 guard. `HandleLevelFailed` / `TriggerLevelComplete` dùng `TryLose` / `TryWin` (vốn chỉ kiểm `IsEnded`, không kiểm config — giữ nguyên).
- `IsLevelEnded => _run.IsEnded`.
- Bảng thay:

| Chỗ | Mới |
|---|---|
| StartLevel 311-313 | `_run.BeginRun(maxRevivesPerLevel, DataManager.Instance?.HasEnoughKeys() == true)` |
| ApplyPhaseState 349-354 | `_run.BeginPhase()` |
| GoHome 429-433 | `_run.Clear()` |
| RaiseLevelWon | `HasTreasure = _run.ConsumePendingTreasure()` |
| RaiseLevelLost | `CanRevive = _run.CanRevive` |
| Revive×2 đầu hàm | `if (!_run.TryBeginRevive()) return;` |
| Revive() | `_run.LoseReason == LevelLoseReason.Timeout` |
| CheckAllKeysCollected | `_run.MarkTreasurePending()` |
| HandlePrincessSaved / EndRoomRescued | `_run.MarkPhaseGoalSequenceDone()` |
| TimeUp 752-754 | `_run.SetMovementPausedForTimeout(player != null && player.IsMovingAlongPath)` |
| TimeUp 784-785 | `if (!_run.TryLose(LevelLoseReason.Timeout)) return;` |
| revive hết giờ 551-553 | `if (_run.ConsumeMovementPausedForTimeout())` |
| StartLevelCountdown / GetLevelPlayDurationSec | `_run.MarkPlayStarted(Time.realtimeSinceStartup)` / `_run.GetPlayDurationSec(Time.realtimeSinceStartup)` |
| PhaseExitRevealFlowAsync | `_run.PhaseGoalSequenceDone` |
| `_enemyRemaining`, `CountEnemyTargets`, `HandleEnemyDefeated` (+ subscribe/unsubscribe) | **Xoá** (chỉ giảm biến chết) |

## 5. Giữ nguyên hành vi — khác biệt có chủ đích

Giữ nguyên: mọi luồng Win/Lose/hết giờ/revive/phase/Home/Restart; số lần revive tối đa; Treasure sau Win; duration analytics.

Khác biệt (cần user đồng ý):
1. `TryBeginRevive` yêu cầu đang **Lost**: gọi Revive 2 lần liên tiếp (bấm đúp) không còn tăng đếm 2 lần / chạy 2 luồng revive.
2. Hết giờ: nếu level đã kết thúc trong lúc cutscene hết giờ chạy, không còn ghi đè thành thua và mở popup Lose (trước đây ghi đè). Thực tế gần như không xảy ra vì player bị khoá.

## 6. Kiểm tra

- EditMode `Tests/Level/LevelRunStateTests.cs`: BeginRun reset run + phase; TryWin/TryLose chỉ một lần, không chuyển Won↔Lost; LoseReason; TryBeginRevive chỉ khi Lost và còn lượt, về Playing, đếm đúng, hết lượt → false + CanRevive false; BeginPhase giữ ReviveCount/Treasure/playStart; Clear; ConsumePendingTreasure / ConsumeMovementPausedForTimeout xoá sau đọc; MarkPlayStarted chỉ ghi lần đầu, duration 0 khi chưa bắt đầu, làm tròn.
- Compile + toàn bộ EditMode qua Unity CLI (baseline 499).
- Play: thua do enemy → revive (nhiều lần tới giới hạn, nút revive tắt khi hết lượt); hết giờ đang đi / đứng yên → revive tiếp tục di chuyển; Win có Treasure (đủ key) và không; level nhiều phase: thua ở phase 2 → revive, revive sau khi xong goal phase (đồng hồ không chạy lại); Home / Restart giữa chừng rồi chơi lại; Relic idle queue không chạy khi level đã kết thúc.

## 7. Ngoài phạm vi (3c-2)

`ReviveFlow` (gộp 2 luồng, `UniTask` + bắt `OperationCanceledException`), `LevelEndFlow` (Win/Lose/hết giờ), `PhaseFlow` (reveal cửa + vào phase), `RestartFlowToken()` thay 5 chỗ Cancel/Dispose/new.
