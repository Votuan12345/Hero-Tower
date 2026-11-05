# 3d-1 — Bỏ Gameplay→UI còn lại trong LevelTransitionFlow / LevelIntroFlow + tiêm tutorial

Ngày 2026-11-05, branch `relic-system`. Phương án **B** (user chọn): 3d-1 (spec này), 3d-2 (rung camera bằng event, feel DB / NodeEffectController / CameraController về player — spec riêng).

## 1. Mục đích

Sửa hai vi phạm nguyên tắc 1 còn lại (Gameplay gọi thẳng UI) bằng interface nhỏ do Gameplay định nghĩa, UI tự đăng ký (khuôn `IScreenFader` / `IGameplayHudPresenter`). LevelIntroFlow nhận tutorial qua `Initialize`; xoá 6 getter tutorial khỏi GameManager.

## 2. Hiện trạng

| Vị trí | Gọi UI | Hậu quả |
|---|---|---|
| `LevelTransitionFlow` 38-68, 80-100, 112-132 | `UIManager.Instance.FadeUI.FadeIn/OutAsync`, `ShowLoadingLevel(levelId)`, `HideLoadingLevel()`; tham số `FadeUI` trong `FinishTransitionAsync` | Luồng load phụ thuộc kiểu `FadeUI` + `UIManager`; `ui` null → NullReference |
| `LevelTransitionFlow.ShowGameplayForLevelLoad` 173 | `UIManager.Instance?.ShowGameplay(hideLoading: false)` | Gameplay ra lệnh đổi màn hình |
| `LevelIntroFlow.PlayPhaseStartAsync` 288 (static) | `await UIManager.Instance.PhaseStartBanner.PlayAsync(...)` | Gameplay chờ một view cụ thể |
| `LevelIntroFlow` 135-136, 199-201, 245-247 | `GameManager.Instance.Gameplay/Booster/WeaponTrap/Teleport/LeverTutorialManager` | GameManager làm trạm trung chuyển; 6 getter public chỉ phục vụ chỗ này (đã grep Scripts + Ads) |

Ngoài phạm vi: `RelicManager` đọc `UIManager.PhaseStartBanner.IsPlaying` (Relic tạm để nguyên); `BoosterTutorialManager.GetBoosterSlot` (tutorial là luồng trình diễn).

## 3. Hướng phụ thuộc đích

```
UIManager ──implement──▶ ILevelLoadingPresenter (Gameplay/Level)
PhaseStartBannerUI ──implement──▶ IPhaseBannerPresenter (Gameplay/Level)
UIManager.Awake ──▶ GameManager.SetScreenFader / SetLevelLoadingPresenter / SetPhaseBannerPresenter
GameManager ──chuyển tiếp──▶ LevelTransitionFlow.SetPresenters(fader, loading), LevelIntroFlow.SetPhaseBannerPresenter(banner)
LevelTransitionFlow / LevelIntroFlow ✗ không còn using HeroTower.UI / UIManager
```

## 4. Thiết kế

### 4.1 Interface mới (`Gameplay/Level`)
```csharp
public interface ILevelLoadingPresenter
{
    void ShowLoading(int levelId);   // = UIManager.ShowLoadingLevel
    void HideLoading();              // = UIManager.HideLoadingLevel
    void ShowGameplayScreen();       // = UIManager.ShowGameplay(hideLoading: false)
}

public interface IPhaseBannerPresenter
{
    UniTask PlayAsync(int phaseIndex, int phaseCount, CancellationToken token);
}
```
- `UIManager : ILevelLoadingPresenter` (implement tường minh, gọi hàm cũ). `PhaseStartBannerUI : IPhaseBannerPresenter` (chữ ký `PlayAsync` sẵn khớp).
- `UIManager.Awake`: thêm `SetLevelLoadingPresenter(this)`, `SetPhaseBannerPresenter(phaseStartBanner)` cạnh `SetScreenFader(fadeUI)` / `HudGate.SetPresenter`.

### 4.2 GameManager
- `SetScreenFader(f)`: giữ `_screenFader = f` + `_levelTransition.SetScreenFader(f)`.
- Mới: `SetLevelLoadingPresenter(ILevelLoadingPresenter p)` → `_levelTransition.SetLoadingPresenter(p)`; `SetPhaseBannerPresenter(IPhaseBannerPresenter p)` → `_levelIntro.SetPhaseBannerPresenter(p)`.
- `_levelIntro.Initialize(cameraController, player, _hudGate, new LevelIntroTutorials(gameplayTutorialManager, boosterTutorialManager, weaponTrapTutorialManager, teleportTutorialManager, leverTutorialManager))`.
- Xoá 6 property `GameplayTutorialManager`, `BoosterTutorialManager`, `LeverTutorialManager`, `TeleportTutorialManager`, `WeaponTrapTutorialManager`, `PhaseDoorTutorialManager` (field `[SerializeField]` giữ nguyên — scene không đổi). Giữ `IsAnyIdleTutorialRunning` (RelicManager dùng).

### 4.3 `LevelIntroTutorials` (readonly struct, `Gameplay/Level/LevelIntroFlow.cs` hoặc file riêng)
Gom 5 tham chiếu `Gameplay, Booster, WeaponTrap, Teleport, Lever` + hàm `NotifyGameplayReady()` gọi `?.NotifyGameplayReady()` cho WeaponTrap / Teleport / Lever (thay 2 khối lặp 3 dòng).

### 4.4 LevelTransitionFlow
- Field `IScreenFader _fader`, `ILevelLoadingPresenter _loading`; `SetScreenFader`, `SetLoadingPresenter`.
- Thay `ui.FadeUI.FadeInAsync(duration: d)` → `_fader?.FadeInAsync(d, 0f)` (await khi khác null; `delay = 0` = mặc định cũ). Tương tự FadeOut.
- `ui.ShowLoadingLevel(id)` → `_loading?.ShowLoading(id)`; `ui.HideLoadingLevel()` → `_loading?.HideLoading()`; `ShowGameplayForLevelLoad` → `_loading?.ShowGameplayScreen(); _hud.ShowHiddenLayout();`.
- `FinishTransitionAsync` bỏ tham số `FadeUI fadeUI`, dùng `_fader`. Bỏ `using HeroTower.UI`.

### 4.5 LevelIntroFlow
- `PlayPhaseStartAsync` thành instance; banner → `if (_phaseBanner != null) await _phaseBanner.PlayAsync(...)`.
- Tutorial lấy từ `_tutorials` thay `GameManager.Instance.*TutorialManager`. Các `GameManager.Instance` khác (CurrentFlowToken, CurrentProgressLevelId, PhaseRun, CheckInteractableSwordBooster) **giữ** (API hợp lệ / ngoài phạm vi).

## 5. Giữ nguyên hành vi

Mọi bước, thời lượng fade, thứ tự loading/banner/tutorial giữ nguyên. Khác biệt nhỏ: thiếu UIManager / presenter → bỏ qua phần hiển thị thay vì NullReference (trước đây chỉ fade có kiểm null). Không đổi scene.

## 6. Kiểm tra

- Grep: `UIManager` và `HeroTower.UI` không còn trong `LevelTransitionFlow.cs`, `LevelIntroFlow.cs`; các getter tutorial không còn trong toàn bộ `Assets/_Game` (cả Ads) và `.unity/.prefab`.
- Compile + toàn bộ EditMode (baseline 518/518). Không thêm EditMode test (flow phụ thuộc MonoBehaviour; interface chỉ chuyển tiếp).
- Play: vào level từ Home (loading screen, chữ "Level N", thanh theme, ≥2.5 s), Restart (quick fade), Next level, chuyển phase (quick fade + banner phase + Relic Intro phase 1), level có tutorial Gameplay/Booster, tutorial Lever/Teleport/WeaponTrap kích hoạt sau intro, Home giữa loading, load fail (không kẹt màn).

## 7. 3d-2 (spec riêng sau)

`CameraShakeRequestedEvent` thay `GameManager.PlayShake` (6 file); feel DB + `NodeEffectController` thành `[SerializeField]` trên PlayerController / BoosterManager (copy ref scene qua Unity CLI trước khi xoá, user Save scene); `CameraController` vào player tường minh.
