# 3b-2 GameplayHudGate Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Bỏ mọi lời gọi Gameplay → `InGameUI` về khoá HUD/booster; trạng thái khoá có một chủ (`GameplayHudGate`), khoá theo lý do, UI chỉ đọc và vẽ.

**Architecture:** `GameplayHudGate` (C# thuần, namespace `HeroTower.Level`) do GameManager sở hữu, gom lý do khoá dạng `[Flags]`, tính `GameplayHudState` và raise `GameplayHudStateChangedEvent` khi state đổi. Phần Gameplay phải await (enter tween) đi qua `IGameplayHudPresenter` do InGameUI implement và UIManager đăng ký. InGameUI áp State khi OnEnable rồi nghe event.

**Tech Stack:** Unity, C#, UniTask, DOTween, `EventBus<T>` (HeroTower.Core), NUnit EditMode.

**Spec:** `docs/superpowers/specs/2026-11-04-gamemanager-3b-2-hud-gate-design.md`

## Global Constraints

- Hướng phụ thuộc: sau plan này **không** còn `InGameUI` trong `Manager/GameManager.cs`, `Manager/RelicManager.cs`, `Manager/Tutorial/*.cs`, `Gameplay/**/*.cs` (trừ `CurrentRelicsPanel`/`GetBoosterSlot` đã ghi "để 3d": `BoosterTutorialManager.GetBoosterSlot`, `LevelTransitionFlow` gọi `UIManager.ShowGameplay`).
- Không `git add` / `git commit` (user tự commit). Bước "Commit" của template → thay bằng ghi file vào danh sách "Báo file".
- Comment tối thiểu; chỉ comment hợp đồng ngầm (vd. "Unlock lặp vô hại", hợp đồng enter tween của presenter).
- Không sửa YAML scene; plan này không cần đổi scene (InGameUI đã nằm dưới UIManager).
- Unity CLI (project path `G:\Project Unity\Hero Tower`): file mới → `unity command eval_file --file <scratch>/Refresh.cs` (gọi `AssetDatabase.Refresh()`), rồi `unity recompile --project-path ...`; test `unity command run_tests --mode EditMode --timeout 600 --project-path ...` (chạy nền; timeout → nhờ user focus cửa sổ Unity).
- Baseline EditMode: 479/479.

## Review Focus

1. **Home/Restart giữa intro hoặc giữa load** (flow token bị huỷ, `CompleteIntroForGameplay` không chạy) → lần load sau HUD phải mở đúng; dựa vào `ResetAll()` đầu `LoadLevelFlowAsync` và trong `GoHomeFlowAsync`. Test: `ResetAll_ClearsEveryReason` (Task 1).
2. **Tutorial kết thúc sau khi level đã thua/thắng** → HUD vẫn khoá. Test: `UnlockTutorial_WhileLevelEnd_StaysLocked` (Task 1).
3. **Relic Sword kết thúc giữa lúc hết giờ** → booster bar vẫn khoá. Test: `UnlockRelicSword_WhileTimeUp_BoosterStaysLocked` (Task 1).
4. **InGameUI đang tắt (Home) khi state đổi** → bật lên phải đúng state; kiểm bằng Play (InGameUI.OnEnable đọc `HudGate.State`).
5. **Skip intro trong lúc enter tween / Restart trong lúc enter tween** → canvas không kẹt ở trạng thái chặn input: `KillEnterTween` phải gọi lại `RefreshHudInput`. Kiểm bằng Play.

---

### Task 1: GameplayHudGate + kiểu dữ liệu + event (TDD)

**Files:**
- Create: `Assets/_Game/Scripts/Gameplay/Level/HudLockReason.cs`
- Create: `Assets/_Game/Scripts/Gameplay/Level/GameplayHudState.cs`
- Create: `Assets/_Game/Scripts/Gameplay/Level/IGameplayHudPresenter.cs`
- Create: `Assets/_Game/Scripts/Gameplay/Level/GameplayHudGate.cs`
- Modify: `Assets/_Game/Scripts/GamePlay/GameEvents.cs` (cạnh `LevelTimerChangedEvent`, dòng ~121)
- Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/Level/GameplayHudGateTests.cs`

**Interfaces:**
- Produces (namespace `HeroTower.Level`):
  - `[Flags] enum HudLockReason { None=0, LevelLoading=1<<0, GameplayNotReady=1<<1, PreGameplay=1<<2, Tutorial=1<<3, LevelEnd=1<<4, TimeUp=1<<5, RelicSword=1<<6 }`
  - `readonly struct GameplayHudState : IEquatable<GameplayHudState>` — ctor `(bool hudInputEnabled, bool relicTabInteractable, bool boosterBarEnabled, bool swordAvailable, bool godBlessingAvailable)`, property cùng tên PascalCase.
  - `interface IGameplayHudPresenter { void ShowHiddenLayout(); void ShowIntroLayout(); UniTask ShowGameplayLayoutAsync(bool animate, CancellationToken token); }`
  - `sealed class GameplayHudGate`: `GameplayHudState State { get; }`, `HudLockReason ActiveLocks { get; }`, `void Lock(HudLockReason)`, `void Unlock(HudLockReason)`, `void ResetAll()`, `void SetBoosterAvailability(bool sword, bool godBlessing)`, `void SetPresenter(IGameplayHudPresenter)`, `void ClearPresenter(IGameplayHudPresenter)`, `void ShowHiddenLayout()`, `void ShowIntroLayout()`, `UniTask ShowGameplayLayoutAsync(bool animate, CancellationToken token)`.
  - Namespace `HeroTower.Events`: `struct GameplayHudStateChangedEvent { public GameplayHudState State; }`, `struct LeverCameraFocusChangedEvent { public bool Active; }`.

Quy tắc tính State (đúng bảng spec §4.3):
- `HudInputEnabled = (locks & (LevelLoading|PreGameplay|Tutorial|LevelEnd)) == 0`
- `RelicTabInteractable = (locks & GameplayNotReady) == 0`
- `BoosterBarEnabled = (locks & (TimeUp|RelicSword)) == 0`
- `SwordAvailable / GodBlessingAvailable` = giá trị thô từ `SetBoosterAvailability` (mặc định true; `ResetAll` đặt lại true). UI tự AND với `BoosterBarEnabled`.
- Mọi hàm ghi: tính State mới, so với State cũ, khác thì raise `GameplayHudStateChangedEvent`.
- Presenter null → `ShowHiddenLayout/ShowIntroLayout` không làm gì, `ShowGameplayLayoutAsync` trả `UniTask.CompletedTask`. `ClearPresenter(p)` chỉ xoá khi `p` đúng instance đang giữ.

- [ ] **Step 1: Viết test fail** — `GameplayHudGateTests` theo khuôn `LevelTimerTests` (subscribe `GameplayHudStateChangedEvent` ở SetUp, đếm + lưu event cuối, unsubscribe ở TearDown). Fake presenter nội bộ đếm số lần gọi từng hàm.

```csharp
[Test] public void Default_AllOpen()
{ var g = new GameplayHudGate(); var s = g.State;
  Assert.IsTrue(s.HudInputEnabled && s.RelicTabInteractable && s.BoosterBarEnabled && s.SwordAvailable && s.GodBlessingAvailable); }

[TestCase(HudLockReason.LevelLoading)] [TestCase(HudLockReason.PreGameplay)]
[TestCase(HudLockReason.Tutorial)] [TestCase(HudLockReason.LevelEnd)]
public void HudInputReasons_LockOnlyHudInput(HudLockReason r)
{ var g = new GameplayHudGate(); g.Lock(r);
  Assert.IsFalse(g.State.HudInputEnabled); Assert.IsTrue(g.State.RelicTabInteractable); Assert.IsTrue(g.State.BoosterBarEnabled); }

[Test] public void GameplayNotReady_LocksOnlyRelicTab()   // HudInput true, RelicTab false, Booster true
[TestCase(HudLockReason.TimeUp)] [TestCase(HudLockReason.RelicSword)]
public void BoosterReasons_LockOnlyBoosterBar(HudLockReason r) // HudInput true, RelicTab true, Booster false

[Test] public void UnlockTutorial_WhileLevelEnd_StaysLocked()
{ var g = new GameplayHudGate(); g.Lock(HudLockReason.LevelEnd); g.Lock(HudLockReason.Tutorial);
  g.Unlock(HudLockReason.Tutorial); Assert.IsFalse(g.State.HudInputEnabled);
  g.Unlock(HudLockReason.LevelEnd); Assert.IsTrue(g.State.HudInputEnabled); }

[Test] public void UnlockRelicSword_WhileTimeUp_BoosterStaysLocked()  // tương tự với TimeUp + RelicSword
[Test] public void Unlock_NotLocked_NoEventNoChange()      // Unlock(Tutorial) trên gate mới → _count == 0, State mở
[Test] public void Lock_Twice_RaisesOnce()                 // Lock(LevelEnd) ×2 → _count == 1
[Test] public void Lock_CombinedFlags_UnlockPartial()      // Lock(LevelLoading|GameplayNotReady); Unlock(LevelLoading) → HudInput true, RelicTab false
[Test] public void ResetAll_ClearsEveryReason()            // Lock tất cả + SetBoosterAvailability(false,false); ResetAll → mọi field true, ActiveLocks == None
[Test] public void SetBoosterAvailability_RaisesWithValues() // (false,true) → event cuối SwordAvailable false, GodBlessingAvailable true; gọi lại (false,true) → không raise thêm
[Test] public void BoosterAvailability_IndependentOfBoosterLock() // Lock(TimeUp) → SwordAvailable vẫn true, BoosterBarEnabled false
[Test] public void NoPresenter_LayoutCallsAreSafe()        // ShowHiddenLayout/ShowIntroLayout/ShowGameplayLayoutAsync(true, default) không throw; task IsCompleted
[Test] public void Presenter_ForwardsCalls()               // SetPresenter(fake) → 3 hàm đều tới fake, animate truyền đúng
[Test] public void ClearPresenter_OtherInstance_Keeps()    // SetPresenter(a); ClearPresenter(b); ShowIntroLayout → a nhận; ClearPresenter(a); ShowIntroLayout → a không nhận thêm
```

- [ ] **Step 2: Refresh + chạy test, xác nhận fail compile** (`GameplayHudGate` chưa tồn tại).
- [ ] **Step 3: Tạo 4 file + 2 event** theo Interfaces ở trên. Comment duy nhất trong gate: lý do dùng flags (Unlock lặp vô hại vì nhiều `finally` chạy khi chưa khoá). Comment trên `ShowGameplayLayoutAsync` của interface: "Hoàn thành khi enter tween xong; trong lúc tween UI tự chặn input rồi áp lại State."
- [ ] **Step 4: Refresh + recompile + chạy toàn bộ EditMode** → kỳ vọng 479 + số test mới, 0 fail.
- [ ] **Step 5: Ghi file vào "Báo file".**

---

### Task 2: InGameUI implement presenter + render State; UIManager đăng ký

**Files:**
- Modify: `Assets/_Game/Scripts/UI/InGameUI.cs` (OnEnable/OnDisable ~77-95; SetIntroMode/SetIntroFadeMode/PlayEnterTween ~168-241; SetHudInputEnabled ~337; KillEnterTween ~457)
- Modify: `Assets/_Game/Scripts/Manager/UIManager.cs` (Awake ~65-75; ShowHome:155; ShowGameplay:170; thêm OnDestroy)

**Interfaces:**
- Consumes: Task 1 (`IGameplayHudPresenter`, `GameplayHudState`, `GameplayHudStateChangedEvent`, `LeverCameraFocusChangedEvent`, `GameManager.HudGate` — **thêm property này ngay trong Task 2**: `public GameplayHudGate HudGate => _hudGate;` với field `private readonly GameplayHudGate _hudGate = new();` cạnh `_levelTimer` dòng 58 GameManager).
- Produces: `InGameUI : IGameplayHudPresenter` (implement tường minh như `FadeUI`); `public void ShowGameplayLayoutImmediate()` cho UIManager.

Thay đổi InGameUI:
- Field `GameplayHudState _hudState` (khởi tạo mở hết).
- `OnEnable`: nếu `GameManager.Instance != null` → `ApplyHudState(GameManager.Instance.HudGate.State)`; subscribe `GameplayHudStateChangedEvent` → `ApplyHudState(evt.State)`, `LeverCameraFocusChangedEvent` → `skipLeverFocusButton.SetActive(evt.Active)`. `OnDisable` unsubscribe cả hai.
- `ApplyHudState(s)`: lưu `_hudState`; `RefreshHudInput()`; `currentRelicsPanel?.SetTabInteractable(s.RelicTabInteractable)`; `boosterBar?.SetAllInteractable(s.BoosterBarEnabled)` rồi slot `DivineSwordDataSO.ID` → `BoosterBarEnabled && SwordAvailable`, slot `GodBlessingDataSO.ID` → `BoosterBarEnabled && GodBlessingAvailable` (qua `GetBoosterSlot(...)?.SetExternalInteractable`).
- `RefreshHudInput()`: `SetHudInputEnabled(_hudState.HudInputEnabled && _enterSequence == null)`.
- Explicit `IGameplayHudPresenter.ShowHiddenLayout()` = thân `SetIntroFadeMode` cũ nhưng `SetHudInputEnabled(false)` → `RefreshHudInput()`.
- Explicit `ShowIntroLayout()` = nhánh `active` của `SetIntroMode` cũ, thay `SetHudInputEnabled(true)` → `RefreshHudInput()`.
- Explicit `ShowGameplayLayoutAsync(animate, token)`: ẩn skip intro; `animate` → `PlayEnterTween()` (private, bỏ tham số; bỏ `SetHudInputEnabled(false)` đầu hàm, thay bằng `RefreshHudInput()` **sau** khi gán `_enterSequence` → input tắt suốt tween; OnComplete: `_enterSequence = null; SetGameplayControlsImmediate(true); RefreshHudInput();`) rồi `await tween.ToUniTask(TweenCancelBehaviour.CancelAwait, cancellationToken: token)`; không animate → `ShowGameplayLayoutImmediate()`.
- `ShowGameplayLayoutImmediate()`: ẩn skip intro, `KillEnterTween()`, `SetGameplayControlsImmediate(true)`, `RefreshHudInput()`.
- `KillEnterTween()`: sau khi null `_enterSequence` gọi `RefreshHudInput()` (Review Focus 5) — chỉ khi `_layoutCached` để không động vào canvas trước CacheLayout.
- Giữ tạm các public cũ (`SetIntroMode`, `SetIntroFadeMode`, `SetGameplayHudInputEnabled`, `SetBoosterBarInteractable`, `SetInteractableSword/GodBlessingBooster`, `SetLeverCameraSkipVisible`) để project còn compile; Task 5 xoá.

UIManager: `Awake` thêm `GameManager.Instance?.HudGate.SetPresenter(gameplayUI);` sau dòng `SetScreenFader`. Thêm `OnDestroy` → `GameManager.Instance?.HudGate.ClearPresenter(gameplayUI)`. `ShowHome`/`ShowGameplay`: `gameplayUI.SetIntroMode(false)` → `gameplayUI.ShowGameplayLayoutImmediate()`.

- [ ] **Step 1: Sửa GameManager (field + property HudGate), InGameUI, UIManager như trên.**
- [ ] **Step 2: Recompile** → 0 lỗi.
- [ ] **Step 3: Chạy toàn bộ EditMode** → không giảm so với Task 1.
- [ ] **Step 4: Ghi file vào "Báo file".**

---

### Task 3: GameManager + LevelIntroFlow + LevelTransitionFlow dùng gate

**Files:**
- Modify: `Assets/_Game/Scripts/Manager/GameManager.cs` (143-144, 207, 354-357, 414, 436, 509, 545-546, 688, 751, 776, 803, 808-836, 894, 918, 1006)
- Modify: `Assets/_Game/Scripts/Gameplay/Level/LevelIntroFlow.cs` (34, 47, 55, 161-201, 215-243, 269-279)
- Modify: `Assets/_Game/Scripts/Gameplay/Level/LevelTransitionFlow.cs` (22, 161-173)

**Interfaces:**
- Consumes: `GameplayHudGate` (Task 1), `GameManager.HudGate` (Task 2).
- Produces: `LevelIntroFlow.Initialize(CameraController, PlayerController, GameplayHudGate)`, `LevelTransitionFlow.Initialize(CameraController, PlayerController, GameplayHudGate)`; xoá `LevelIntroFlow.SetRelicTabInteractable` (static).

GameManager (theo bảng spec §5):
- 143-144: truyền `_hudGate` vào hai `Initialize`.
- `LoadLevelFlowAsync` dòng đầu (trước Cancel CTS): `_hudGate.ResetAll();`.
- `ApplyPhaseState` 354-357: `_hudGate.Unlock(HudLockReason.TimeUp); RefreshBoosterAvailability();`.
- `GoHomeFlowAsync`: 414 → `_hudGate.ResetAll();`; xoá 436.
- 509 → `_hudGate.Unlock(HudLockReason.LevelEnd);`. 545-546 → `_hudGate.Unlock(HudLockReason.TimeUp | HudLockReason.LevelEnd);`.
- 688 và 1006 → `_hudGate.Lock(HudLockReason.LevelEnd);`.
- 751 → `Lock(TimeUp)`; 776, 803 → `Unlock(TimeUp)`.
- Booster availability: thay `RefreshSwordBoosterInteractable` + `RefreshGodBlessingBooster` bằng `private void RefreshBoosterAvailability() => _hudGate.SetBoosterAvailability(BoosterManager.Instance != null && BoosterManager.Instance.HasAvailableDivineSwordTarget(), true);`; `HandleIdleStateEntered` gọi hàm này; `HandleMovementStarted` → `_hudGate.SetBoosterAvailability(false, false);`.
- Xoá 894.
- 918 → `_hudGate.Lock(HudLockReason.LevelLoading);`.

LevelIntroFlow:
- Field `GameplayHudGate _hud`, gán trong `Initialize`.
- `PlayIntroAsync`: 47 → `_hud.Unlock(HudLockReason.LevelLoading); _hud.Lock(HudLockReason.GameplayNotReady); _hud.ShowIntroLayout();`; xoá 55.
- `CompleteIntroWithTutorialsAsync`: bỏ biến `inGameUI`; 169-179 → `_hud.Unlock(HudLockReason.LevelLoading); _hud.Lock(HudLockReason.PreGameplay); await _hud.ShowGameplayLayoutAsync(playEnterTween, token);`; 194, 198 → `_hud.Unlock(HudLockReason.PreGameplay);`; 201 → `_hud.Unlock(HudLockReason.GameplayNotReady);`.
- `EnableGameplayInputAfterIntroAsync`: lấy `token` lên đầu; `_hud.Unlock(LevelLoading)`; nếu `playPhaseBanner` → `_hud.Lock(PreGameplay)`; `var enterTask = _hud.ShowGameplayLayoutAsync(playEnterTween, token);` giữ nguyên khối `EnableGameplayInput()` / khoá player-camera; trong `try`: `await enterTask;` thay cho await tween; 243 → `_hud.Unlock(HudLockReason.PreGameplay);`.
- `EnableGameplayInput` (274 cũ): `SetRelicTabInteractable(true)` → `_hud.Unlock(HudLockReason.GameplayNotReady)`. Xoá hàm static `SetRelicTabInteractable` + comment của nó.

LevelTransitionFlow:
- Field `_hud`, gán trong `Initialize`.
- `PrepareLevelTransition`: thay 2 dòng relic tab + `SetIntroFadeMode` → `_hud.Lock(HudLockReason.LevelLoading | HudLockReason.GameplayNotReady); _hud.ShowHiddenLayout();`.
- `ShowGameplayForLevelLoad` bỏ `static`; `SetIntroFadeMode` → `_hud.ShowHiddenLayout();` (giữ `UIManager.Instance?.ShowGameplay(hideLoading: false)` — để 3d).

- [ ] **Step 1: Sửa 3 file.**
- [ ] **Step 2: Grep xác nhận** `InGameUI` không còn trong `Gameplay/Level/LevelIntroFlow.cs`, `Gameplay/Level/LevelTransitionFlow.cs`; trong `GameManager.cs` chỉ còn dòng 1142 (Task 4 xử lý).
- [ ] **Step 3: Recompile + toàn bộ EditMode** → 0 lỗi, không giảm test.
- [ ] **Step 4: Ghi file vào "Báo file".**

---

### Task 4: Tutorial, RelicManager, PlayerInteractionHandler, QA

**Files:**
- Modify: `Assets/_Game/Scripts/Manager/Tutorial/{Ambush,Booster,Gameplay,Lever,PhaseDoor,Teleport,WeaponTrap}TutorialManager.cs`
- Modify: `Assets/_Game/Scripts/Manager/RelicManager.cs:542-563`
- Modify: `Assets/_Game/Scripts/Gameplay/Player/PlayerInteractionHandler.cs:450,463`
- Modify: `Assets/_Game/Scripts/QA/QaToolController.cs:47`, `Assets/_Game/Scripts/Manager/GameManager.cs:1142`

**Interfaces:**
- Consumes: `GameManager.Instance?.HudGate` (Task 2), `HudLockReason` (Task 1), `LeverCameraFocusChangedEvent` (Task 1).

Thay đổi (thêm `using HeroTower.Level;` nơi cần):
- Mọi `UIManager.Instance?.InGameUI?.SetGameplayHudInputEnabled(false)` trong tutorial → `GameManager.Instance?.HudGate.Lock(HudLockReason.Tutorial)`; mọi `(true)` → `GameManager.Instance?.HudGate.Unlock(HudLockReason.Tutorial)`.
- `GameplayTutorialManager.TryPlayTutorialAsync` finally (~68) và `BoosterTutorialManager.TryPlayUnlockTutorialAsync` finally (~82): thêm `GameManager.Instance?.HudGate.Unlock(HudLockReason.Tutorial);`.
- RelicManager: xoá biến `inGameUI`; 543 → `GameManager.Instance?.HudGate.Lock(HudLockReason.RelicSword);`; 563 → `Unlock(HudLockReason.RelicSword)`.
- PlayerInteractionHandler 450 → `EventBus<LeverCameraFocusChangedEvent>.Raise(new LeverCameraFocusChangedEvent { Active = true });`; 463 → `Active = false`.
- GameManager 1142: xoá dòng. QaToolController: `SkipLevel()` → gọi `UIManager.Instance?.InGameUI?.ResetHiddenWhenLoadLevel();` rồi `GameManager.Instance?.QaSkipLevel();` (thêm `using HeroTower.UI;` nếu cần). Khác biệt nhỏ: clean mode reset cả khi chưa có level — chấp nhận (tool QA).

- [ ] **Step 1: Sửa các file trên.**
- [ ] **Step 2: Grep** `InGameUI` trong `Manager/Tutorial`, `Manager/RelicManager.cs`, `Manager/GameManager.cs`, `Gameplay/` → chỉ còn `BoosterTutorialManager` dòng ~49-50 (`GetBoosterSlot`, để 3d).
- [ ] **Step 3: Recompile + toàn bộ EditMode** → 0 lỗi.
- [ ] **Step 4: Ghi file vào "Báo file".**

---

### Task 5: Xoá API cũ của InGameUI + xác nhận cuối

**Files:**
- Modify: `Assets/_Game/Scripts/UI/InGameUI.cs`

- [ ] **Step 1: Xoá** `SetIntroMode`, `SetIntroFadeMode`, `SetGameplayHudInputEnabled`, `SetBoosterBarInteractable`, `SetInteractableSwordBooster`, `SetInteractableGodBlessingBooster`, `SetLeverCameraSkipVisible`; `PlayEnterTween` → private. Giữ `ResetHiddenWhenLoadLevel`, `GetBoosterSlot`.
- [ ] **Step 2: Grep toàn `Assets`** (kể cả `Assets/_Game/Ads`, `Plugins`) các tên trên → 0 kết quả ngoài InGameUI; grep `.unity`/`.prefab` cho tên method (UnityEvent) → 0.
- [ ] **Step 3: Recompile + toàn bộ EditMode** → 479 + test Task 1, 0 fail. Báo kết quả trung thực.
- [ ] **Step 4: Báo file + checklist Play** (spec §7) cho user; cập nhật `docs/superpowers/summaries/ArchitectureRefactor_Summary_1.md` mục 3b-2 và memory `architecture-refactor-progress`.
