# 3b-2 — GameplayHudGate: Gameplay sở hữu trạng thái khoá HUD/booster

Ngày 2026-11-04, branch `relic-system`. Phương án **C** (user chọn). Tiếp nối spec `2026-11-04-gamemanager-3b-ui-events-design.md`.

## 1. Mục đích

Bỏ mọi lời gọi Gameplay → `InGameUI` (41 chỗ / 11 file). Trạng thái khoá HUD có **một chủ** ở Gameplay, khoá theo **lý do**; HUD chỉ mở khi không còn lý do nào. UI chỉ đọc trạng thái và vẽ.

## 2. Hiện trạng và vấn đề

| Vị trí | Nguyên nhân | Hậu quả |
|---|---|---|
| GameManager, 7 tutorial, RelicManager, LevelIntroFlow, LevelTransitionFlow, PlayerInteractionHandler | Gọi thẳng `UIManager.Instance?.InGameUI?.SetXxx` | Gameplay phụ thuộc UI (vi phạm hướng một chiều) |
| Mọi nơi ghi `SetGameplayHudInputEnabled / SetBoosterBarInteractable` | "Lần gọi sau cùng thắng", không biết ai đang khoá | `finally` của tutorial mở lại HUD dù level đã thua/thắng; `finally` Relic Sword mở booster bar giữa lúc hết giờ |
| `BoosterBar.SetAllInteractable` và `SetInteractableSword/GodBlessingBooster` cùng ghi `BoosterSlot._externalInteractable` | Hai nguồn ghi một cờ | Mở lại booster bar làm nút Kiếm đỏ bấm được khi đang di chuyển / không có mục tiêu |
| `InGameUI` bị `SetActive(false)` ở Home | Nếu chỉ dùng event, UI tắt sẽ lỡ event | Cần UI đọc trạng thái hiện tại khi bật |
| `SetIntroMode(false, playEnterTween)` trả `Tween`, LevelIntroFlow `await` | Gameplay phải chờ UI | Cần interface nhỏ (giống `IScreenFader`) |

## 3. Hướng phụ thuộc đích

```
InGameUI ──đọc State + nghe GameplayHudStateChangedEvent──▶ GameplayHudGate (Gameplay, C# thuần)
InGameUI ──implement──▶ IGameplayHudPresenter (Gameplay)  ; UIManager.Awake → GameManager.Instance?.HudGate.SetPresenter(gameplayUI)
GameManager / 7 tutorial / RelicManager / LevelIntroFlow / LevelTransitionFlow ──Lock/Unlock──▶ GameplayHudGate
PlayerInteractionHandler ──Raise LeverCameraFocusChangedEvent──▶ (InGameUI nghe)
QaToolController (QA, biết cả hai) ──▶ InGameUI.ResetHiddenWhenLoadLevel + GameManager.QaSkipLevel
```
Không còn mũi tên Gameplay → UI.

## 4. Thiết kế

### 4.1 `Gameplay/Level/HudLockReason.cs`
```csharp
[Flags] public enum HudLockReason
{
    None = 0,
    LevelLoading     = 1 << 0, // fade/load level hoặc phase → khoá HudInput
    GameplayNotReady = 1 << 1, // từ đầu transition tới khi vào gameplay → chỉ khoá RelicTab (intro vẫn cần nút Skip)
    PreGameplay      = 1 << 2, // chờ banner phase / tutorial đầu level → khoá HudInput
    Tutorial         = 1 << 3, // HudInput
    LevelEnd         = 1 << 4, // Win / Lose (enemy, trap) → HudInput
    TimeUp           = 1 << 5, // BoosterBar
    RelicSword       = 1 << 6, // BoosterBar
}
```
Cờ (flags) chứ không đếm: `Unlock` lặp lại là vô hại (các `finally` hiện tại có thể chạy khi chưa khoá).

### 4.2 `GameplayHudState` (readonly struct)
`HudInputEnabled`, `RelicTabInteractable`, `BoosterBarEnabled`, `SwordAvailable`, `GodBlessingAvailable`.

### 4.3 `Gameplay/Level/GameplayHudGate.cs` (C# thuần, GameManager sở hữu)
- `Lock(HudLockReason)`, `Unlock(HudLockReason)`, `ResetAll()` (xoá mọi lý do, booster availability về mặc định true).
- `SetBoosterAvailability(bool sword, bool godBlessing)` — chỉ GameManager gọi.
- `GameplayHudState State { get; }`; raise `GameplayHudStateChangedEvent { State }` **chỉ khi State đổi**.
- Presenter: `SetPresenter(IGameplayHudPresenter)` / `ClearPresenter(p)` (chỉ clear nếu đúng instance); `ShowHiddenLayout()`, `ShowIntroLayout()`, `UniTask ShowGameplayLayoutAsync(bool animate, CancellationToken)` — không có presenter thì bỏ qua.
- GameManager: `public GameplayHudGate HudGate { get; }`; truyền vào constructor `LevelIntroFlow`, `LevelTransitionFlow`. Tutorial / RelicManager dùng `GameManager.Instance?.HudGate` (giống `LevelTimer` hiện tại; bớt ở 3d).

Bảng ánh xạ lý do → đầu ra:

| Lý do | HudInput | RelicTab | BoosterBar |
|---|---|---|---|
| LevelLoading, PreGameplay, Tutorial, LevelEnd | khoá | (khoá theo canvas) | |
| GameplayNotReady | | khoá | |
| TimeUp, RelicSword | | | khoá |

### 4.4 `Gameplay/Level/IGameplayHudPresenter.cs`
```csharp
void ShowHiddenLayout();   // = SetIntroFadeMode cũ
void ShowIntroLayout();    // = SetIntroMode(true) cũ: ẩn controls, hiện nút Skip
UniTask ShowGameplayLayoutAsync(bool animate, CancellationToken token); // = SetIntroMode(false, animate) cũ, xong khi enter tween xong
```
Hợp đồng: trong lúc enter tween, UI tự chặn input; xong tween → áp lại `State`. Tham số `enableHudInputOnComplete` bị bỏ — thay bằng lý do `PreGameplay`.

### 4.5 InGameUI
- `OnEnable`: áp `GameManager.Instance?.HudGate.State` rồi subscribe `GameplayHudStateChangedEvent`, `LeverCameraFocusChangedEvent`; `OnDisable` unsubscribe.
- Canvas input = `State.HudInputEnabled && !_enterTweenRunning`. Relic tab = `State.RelicTabInteractable`.
- Slot: Kiếm đỏ = `BoosterBarEnabled && SwordAvailable`; God Blessing = `BoosterBarEnabled && GodBlessingAvailable`; slot khác = `BoosterBarEnabled`.
- Xoá public: `SetGameplayHudInputEnabled`, `SetBoosterBarInteractable`, `SetInteractableSword/GodBlessingBooster`, `SetIntroFadeMode`, `SetLeverCameraSkipVisible`, `SetIntroMode` (UIManager.ShowHome/ShowGameplay chuyển sang hàm layout nội bộ UI). Giữ `GetBoosterSlot` (BoosterTutorialManager dùng để highlight — để 3d).

### 4.6 Event mới (GameEvents.cs)
`GameplayHudStateChangedEvent { GameplayHudState State }`, `LeverCameraFocusChangedEvent { bool Active }`.

## 5. Bảng ánh xạ chỗ gọi

| File:dòng (hiện tại) | Cũ | Mới |
|---|---|---|
| GameManager `LoadLevelFlowAsync` (đầu) | — | `HudGate.ResetAll()` |
| GameManager:354 `ApplyPhaseState` | BoosterBar true + Refresh sword/god | `Unlock(TimeUp)` + `SetBoosterAvailability(...)` |
| GameManager:414, 436 `GoHomeFlowAsync` | SetIntroMode(false), BoosterBar true | `HudGate.ResetAll()` |
| GameManager:509 `ExecuteReviveAsync` | HudInput true | `Unlock(LevelEnd)` |
| GameManager:545-546 revive hết giờ | BoosterBar true, HudInput true | `Unlock(TimeUp \| LevelEnd)` |
| GameManager:688 `HandleLevelFailed` | HudInput false | `Lock(LevelEnd)` |
| GameManager:751 / 776 / 803 time-up | BoosterBar false / true / true | `Lock(TimeUp)` / `Unlock(TimeUp)` ×2 |
| GameManager:821-835 Idle/Movement | Set sword/god trực tiếp | `SetBoosterAvailability(sword, god)` |
| GameManager:894 sau reveal cửa phase | HudInput true | **Xoá** (không có ai khoá ở đoạn này) |
| GameManager:918 `EnterNextPhaseFlowAsync` | HudInput false | **Xoá** — `PrepareLevelTransition` ngay sau khoá `LevelLoading` (giữ 1 dòng `Lock(LevelLoading)` ở đây để không hở khoảng `ShowAdsInter`) |
| GameManager:1006 `TriggerLevelComplete` | HudInput false | `Lock(LevelEnd)` |
| GameManager:1142 `QaSkipLevel` | ResetHiddenWhenLoadLevel | Chuyển sang `QaToolController.SkipLevel` |
| LevelTransitionFlow:166 `PrepareLevelTransition` | SetIntroFadeMode + RelicTab false | `Lock(LevelLoading \| GameplayNotReady)` + `ShowHiddenLayout()` |
| LevelTransitionFlow:172 `ShowGameplayForLevelLoad` | SetIntroFadeMode | `ShowHiddenLayout()` (gọi `UIManager.ShowGameplay` để 3d) |
| LevelIntroFlow:47, 55 `PlayIntroAsync` | SetIntroMode(true), RelicTab false | `Unlock(LevelLoading)` + `Lock(GameplayNotReady)` + `ShowIntroLayout()` |
| LevelIntroFlow:169 (có tutorial) | SetIntroMode(false, tween, enable:false) | `Unlock(LevelLoading)` + `Lock(PreGameplay)` + `await ShowGameplayLayoutAsync` |
| LevelIntroFlow:194, 198 | HudInput true | `Unlock(PreGameplay)` |
| LevelIntroFlow:201, 274 | RelicTab true | `Unlock(GameplayNotReady)` |
| LevelIntroFlow:220 (không tutorial) | SetIntroMode(false, tween, enable:!banner) | `Unlock(LevelLoading)`; có banner → `Lock(PreGameplay)`; `await ShowGameplayLayoutAsync` |
| LevelIntroFlow:243 | HudInput true | `Unlock(PreGameplay)` |
| 5 tutorial (Ambush, Lever, Teleport, WeaponTrap, PhaseDoor) | false lúc vào / true trong finally | `Lock(Tutorial)` / `Unlock(Tutorial)` |
| GameplayTutorial:94,129,174; BoosterTutorial:140 | false, không tự mở (LevelIntroFlow mở) | `Lock(Tutorial)`; thêm `Unlock(Tutorial)` ở `finally` của `TryPlay...Async` (HUD vẫn khoá bởi `PreGameplay` tới đúng chỗ cũ) |
| RelicManager:543 / 563 | BoosterBar false / true | `Lock(RelicSword)` / `Unlock(RelicSword)` |
| PlayerInteractionHandler:450 / 463 | SetLeverCameraSkipVisible | Raise `LeverCameraFocusChangedEvent { Active }` |

## 6. Giữ nguyên hành vi — và khác biệt có chủ đích

Giữ nguyên: thời điểm HUD/booster/relic tab khoá–mở trong luồng bình thường (load, intro, skip intro, banner phase, tutorial đầu level, hết giờ, revive 2 luồng, chuyển phase, Home, Restart giữa load). Thua do hết giờ vẫn **không** khoá HUD input (như cũ).

Khác biệt (sửa lỗi, cần user đồng ý):
1. `finally` của tutorial không còn mở HUD nếu level đã Win/Lose hoặc đang load.
2. `finally` Relic Sword không mở booster bar nếu đang hết giờ.
3. Mở lại booster bar không làm nút Kiếm đỏ / God Blessing bấm được khi chúng đang "không khả dụng" (đang di chuyển / không có mục tiêu).
4. HUD bật lại từ Home luôn đúng trạng thái hiện tại (đọc State khi OnEnable).

## 7. Kiểm tra

- EditMode mới `Tests/Level/GameplayHudGateTests.cs`: mask từng lý do; nhiều lý do chồng → chỉ mở khi hết; Unlock lặp vô hại; ResetAll; event chỉ raise khi State đổi; kết hợp booster availability; presenter null không lỗi; ClearPresenter sai instance không xoá.
- Compile + toàn bộ EditMode qua Unity CLI.
- Play: intro có/không camera, Skip intro, level có tutorial Gameplay + Booster, tutorial Lever/Teleport/WeaponTrap/Ambush/PhaseDoor, banner phase, chuyển phase, hết giờ → revive / thua, Relic Sword (cả khi hết giờ giữa chừng), Win/Lose → Restart/Next, Home giữa intro, Restart giữa load, lever camera focus + nút Skip, QA SkipLevel + clean mode.
