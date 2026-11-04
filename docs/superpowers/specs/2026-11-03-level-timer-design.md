# LevelTimer — Design (Refactor bước 2)

Ngày: 2026-11-03 · Branch: `relic-system` · Kích thước: thay đổi nhỏ–vừa. Quy tắc: `hero-tower-architecture-rules` (UI biết Gameplay, Gameplay không biết UI; MonoBehaviour mỏng).

## Mục đích

Đồng hồ giới hạn thời gian của level là **luật chơi** nhưng đang thuộc sở hữu của View (`InGameUI._levelCountdown`). Chuyển quyền sở hữu sang Gameplay; UI chỉ hiển thị.

## Hiện trạng

- `InGameUI` giữ `WorldCounter` (vừa đếm thời gian vừa ghi `TMP_Text`), gọi callback `GameManager.HandleLevelTimeUp` khi hết giờ; `OnDisable` dừng luôn đồng hồ.
- 11 lời gọi từ Gameplay vào UI: GameManager `StartCountdown` (StartLevelCountdown), `StopCountdown` ×4 (ApplyPhaseState, GoHome, CompletePhase, TriggerLevelComplete), `PauseCountdown` (HandleLevelFailed), `EnsureCountdownAtLeast` (EnsureReviveCountdown); RelicManager `PauseCountdown/ResumeCountdown` ×2 cặp (Last Resort, popup relic).

## Phương án (đã chọn A)

| | Cách | Trade-off |
|---|---|---|
| **A ✔** | `LevelTimer` C# thuần, GameManager gọi `Tick(Time.deltaTime)`; UI nghe EventBus | Test được, hết giờ chính xác theo frame; thêm 1 class + 1 event |
| B | Chuyển `WorldCounter` sang MonoBehaviour gameplay, text = null | Ít code nhưng vẫn async loop gắn `Time.time`, khó test, dùng lách |
| C | Interface `ILevelTimerView` | View vẫn sở hữu thời gian — loại |

## Thiết kế

### `LevelTimer` — `Gameplay/Level/LevelTimer.cs`, namespace `HeroTower.Level`, C# thuần
- State: `Remaining` (float), `State` (`LevelTimerState { Stopped, Running, Paused, Expired }`), `IsRunning` (Running hoặc Paused).
- `Start(float seconds)`: `seconds <= 0` → `Stop()`; ngược lại Remaining = seconds, State = Running.
- `Stop()`: State = Stopped.
- `Pause()` / `Resume()`: chỉ đổi khi đang Running / Paused (cờ bật-tắt, không đếm lồng — giữ như hiện tại).
- `EnsureAtLeast(float minSeconds)`: chưa chạy (Stopped/Expired) hoặc `Remaining < minSeconds` → `Start(minSeconds)`; ngược lại `Resume()`.
- `Tick(float deltaTime)`: chỉ khi Running; trừ Remaining; chạm 0 → Remaining = 0, State = Expired, gọi `event Action Expired` đúng 1 lần.
- Mỗi lần State đổi hoặc **số giây hiển thị** (`Mathf.CeilToInt(Remaining)`) đổi → raise `LevelTimerChangedEvent`.

### `LevelTimerChangedEvent` — thêm vào `Gameplay/GameEvents.cs`
`{ float Remaining; LevelTimerState State; }`

### GameManager
- Field `_levelTimer = new LevelTimer()`, public getter `LevelTimer`; đăng ký `Expired += HandleLevelTimeUp` trong Awake.
- `Update()` → `_levelTimer.Tick(Time.deltaTime)` (scaled time như `WorldCounter` cũ → popup relic `timeScale 0` tự đứng).
- Thay 7 lời gọi UI bằng `_levelTimer.Start/Stop/Pause/EnsureAtLeast`.

### RelicManager
- `PauseCountdown/ResumeCountdown` → `GameManager.Instance?.LevelTimer.Pause()/Resume()` (singleton giữ tạm, cắt ở bước 3).

### InGameUI (chỉ hiển thị)
- Bỏ `_levelCountdown` và các hàm public `StartCountdown/StopCountdown/PauseCountdown/ResumeCountdown/EnsureCountdownAtLeast/IsCountdownPaused`.
- Subscribe `LevelTimerChangedEvent` (OnEnable/OnDisable):
  - Stopped → ẩn `countdownRoot`, tắt blink.
  - Running/Paused/Expired → hiện root, ghi text MM:SS từ `CeilToInt(Remaining)` (ZString như WorldCounter), blink khi `0 < giây ≤ countdownWarningThreshold`; Paused → pause tween blink, Running → play.
- Khi enable lại giữa level: đọc state hiện tại từ `GameManager.Instance.LevelTimer` một lần để vẽ đúng (UI được phép biết Gameplay).

### Giữ nguyên hành vi
Revive ≥ 30 s; phase đã xong không bật lại (M10); mỗi phase Stop rồi Start theo `timerSeconds` của phase; `WorldCounter` giữ nguyên cho BombHazard/Test.

## Không làm
Không đổi luồng time-up (`HandleLevelTimeUpFlowAsync`), không đổi `WorldCounter`, không cắt singleton (bước 3).

## Kiểm tra
- EditMode test `LevelTimer`: đếm xuống, Expired 1 lần, Pause không trừ, Resume, EnsureAtLeast (3 nhánh), Start(0) = Stopped, event chỉ raise khi giây hiển thị đổi.
- Unity CLI compile + toàn bộ EditMode pass; grep không còn `Countdown(` gọi từ Manager/Gameplay sang InGameUI.
- Play: đồng hồ chạy/nhấp nháy ≤10 s; popup relic dừng giờ; hết giờ → cutscene thua; revive bật ≥30 s; qua phase reset đúng; Restart/Home ẩn đồng hồ.
