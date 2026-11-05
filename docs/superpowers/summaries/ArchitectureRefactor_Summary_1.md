# Architecture Refactor Summary 1 — Hero Tower

Session 2026-11-03 → 2026-11-04, branch `relic-system`. Chuỗi refactor kiến trúc PlayerController / GameManager theo bộ nguyên tắc mới. Đọc file này trước khi tiếp tục refactor.

**Chưa commit:** toàn bộ nội dung dưới đây (user tự commit). Nguyên tắc chung (mọi dự án): `C:\Users\VoTuan\.claude\principles\code-architecture-principles.md`.

## 0. Quy tắc làm việc (giữ nguyên)

- Tiếng Việt, xưng "mình", gọi user "bạn". Đọc code thật trước khi đề xuất; có nhiều lựa chọn thì đưa phương án + trade-off để user chọn.
- Không `git commit`/`git add`. Cuối việc "Báo file".
- **Comment tối thiểu**: code đơn giản không comment; chỉ comment chỗ phức tạp / hợp đồng ngầm không đọc ra được.
- Quy trình mỗi bước: phân tích (vị trí → nguyên nhân → hậu quả) → phương án → user chọn → spec ngắn → plan → code → compile + EditMode qua Unity CLI → báo file + checklist Play.

## 1. Nguyên tắc kiến trúc áp dụng cho dự án

1. **Một chiều**: UI được biết Gameplay; Gameplay **không bao giờ** biết UI. Việc Gameplay phải `await` UI (fade, bay coin) → interface nhỏ do **Gameplay định nghĩa**, UI implement và **tự đăng ký** vào GameManager (`SetXxx` / `ClearXxx`).
2. **Data / Logic / View**; MonoBehaviour mỏng, thuật toán ở class C# thuần (test được).
3. **4 loại data**: Config (SO, bất biến) · Runtime (tạo mới mỗi lượt) · Save (DTO riêng) · Shared (single writer).
4. **Data có chủ**: không public setter; chỉ getter + hàm có ý nghĩa (`AddCurrency`, `CompleteTutorial`). Chỉ DataManager được sửa PlayerData.
5. **Hạn chế Singleton**: giữ các cái đang có, không lan thêm `.Instance`; ưu tiên SerializeField / Initialize / constructor. **Không dùng DI container**.
6. **Event** chỉ cho giao tiếp có bản chất sự kiện; luôn cặp Subscribe/Unsubscribe (OnEnable/OnDisable).
7. Không thêm interface/class máy móc — phải có lý do thật. Không refactor chỉ để đổi cách viết.
8. Vẽ hướng phụ thuộc trước khi code; kiến trúc theo quy mô dự án, không theo số lớp trừu tượng.

## 2. Phân tích ban đầu (graphify + grep)

- Graph: `Assets/_Game/Scripts/graphify-out/` (382 file .cs, 6255 node, 212 community; **nằm trong Assets** → nên dời ra ngoài / thêm `.gitignore`). God nodes: MapNode, PlayerController (cầu nối ~35 community), GameManager.
- Class lớn: PlayerInteractionHandler 1402, GameManager 1348, PlayerController 1316, BoosterManager 898.
- Singleton `.Instance`: AudioManager 152 lần/32 file, UIManager 91/16, GameManager 86/24, DataManager 85/27, RelicManager 33/11, BoosterManager 22/5.
- **Thứ tự refactor đã chốt**: 1) PlayerData write access → 2) LevelTimer → 3) GameManager (3a, 3b-1, 3b-2, 3c, 3d) → 4) PlayerController → 5) PlayerInteractionHandler. RelicManager tạm để nguyên (hệ thống mới).

## 3. Đã làm

### Bước 1 — PlayerData write access (DONE, EditMode 466/466)
- `Data/Runtime/TutorialId.cs` (enum: Gameplay, Teleport, WeaponTrap, Ambush, Lever, PhaseDoor).
- PlayerData: bỏ mọi public setter; `IsTutorialDone(id)` / `CompleteTutorial(id)` map vào 6 field bool cũ (save cũ đọc đúng); `SetSoundVolume/SetMusicVolume/SetVibrate/MarkFirstTreasurePopupDone`; xoá `SetCurrency`.
- DataManager: `IsTutorialDone`, `CompleteTutorial` (save ngay), `SetSoundVolume/SetMusicVolume/SetVibrate` (save khi mất focus như cũ).
- 6 tutorial manager, SettingPopup, AudioManager (bỏ field `AudioData`) gọi qua DataManager.
- Test: `ToolEditor/Editor/Tests/Data/PlayerDataTests.cs`. Spec/plan `2026-11-03-playerdata-write-access*`.
- Hoãn: ẩn `DataManager.PlayerData` (21 file đang đọc).

### Bước 2 — LevelTimer (DONE, EditMode 477/477)
- `Gameplay/Level/LevelTimer.cs` (C# thuần, state Stopped/Running/Paused/Expired, `Start/Stop/Pause/Resume/EnsureAtLeast/Tick`, event `Expired` 1 lần, raise `LevelTimerChangedEvent { Remaining, State }` khi state hoặc số giây hiển thị đổi).
- GameManager sở hữu + `Update → Tick(Time.deltaTime)` (scaled → popup timeScale 0 tự đứng); RelicManager pause/resume qua `GameManager.Instance?.LevelTimer`.
- InGameUI chỉ `RenderTimer` (MM:SS, nhấp nháy ≤ ngưỡng); bỏ toàn bộ API countdown + field `countdownTickInterval`.
- Test: `Tests/Level/LevelTimerTests.cs` (11). Spec/plan `2026-11-03-level-timer*`.

### Bước 3 — GameManager: chia 3a / 3b-1 / 3b-2 / 3c / 3d; cách A (event + interface nhỏ cho await)

**3a — Reward fly + code chết (DONE, EditMode 479/479)**
- `Gameplay/Level/IRewardFlyPresenter.cs` (hợp đồng: phần đồng bộ phải khoá HUD ở startValue trước khi caller cộng data).
- `UI/RewardFlyPresenter.cs` (trên GameObject UIManager; tự đăng ký). `GameManager.GrantCoinRewardAsync / GrantKeyRewardAsync`: bắt đầu fly → cộng data (+ CheckAllKeysCollected) → await.
- Xoá: `OnRevive, GetMapType, ContinueMovementAfterReviveAsync, SnapCameraToPlayer, CanRevive, CurrentConfigLevelId, GetUnlockedItemsAtLevel`, 3 field fly, `_mainCamera`. **Giữ** `LogRewardedAdCompleteForLevel` (ManagerAds.cs:495 gọi — nằm ngoài Scripts, lần grep đầu sót).
- Spec/plan `2026-11-04-gamemanager-3a-reward-fly*`.

**3b-1 — Màn kết quả + Fade/Home/Loading, chỉ GameManager (DONE, EditMode 479/479)**
- Event mới (GameEvents.cs): `LevelWonEvent { NextLevelId, CoinEarned, HasTreasure }`, `LevelLostEvent { CanRevive }`, `HomeEnteredEvent`, `LevelLoadCanceledEvent`.
- `Gameplay/Level/IScreenFader.cs`; `FadeUI` implement tường minh; `UIManager.Awake` đăng ký fader; UIManager nghe Home → `ShowHome`, LoadCanceled → `HideLoadingLevel`.
- `UI/LevelResultPresenter.cs` (trên UIManager): mở Win/Lose/Treasure, giữ chuỗi Offer/Rate sau Win, nút gọi `GameManager.NextLevel / RestartLevel / Revive()` (`Revive()` mới, chọn luồng theo lý do thua). Huỷ hẹn Offer/Rate khi Win đóng, x2, LevelStarted, HomeEntered.
- GameManager xoá `ShowWinPopup/ShowLosePopup/ShowTreasurePopup`, chuỗi popup sau Win, `offerPopupDelayAfterWinShown`, `_pendingPopupsAfterWinCts`. Sau 3b-1 GameManager chỉ còn gọi UI nhóm 3 (khoá HUD/booster).
- Spec `2026-11-04-gamemanager-3b-ui-events-design.md`, plan `2026-11-04-gamemanager-3b-1-ui-events.md`.

**3b-2 — GameplayHudGate (DONE 2026-11-04, EditMode 499/499, phương án C)**
- `Gameplay/Level/HudLockReason.cs` ([Flags]: LevelLoading, GameplayNotReady, PreGameplay, Tutorial, LevelEnd, TimeUp, RelicSword), `GameplayHudState.cs`, `IGameplayHudPresenter.cs`, `GameplayHudGate.cs` (GameManager sở hữu, `GameManager.HudGate`; truyền vào `LevelIntroFlow/LevelTransitionFlow.Initialize`). Event `GameplayHudStateChangedEvent`, `LeverCameraFocusChangedEvent`.
- HudInput khoá bởi LevelLoading/PreGameplay/Tutorial/LevelEnd; RelicTab bởi GameplayNotReady; BoosterBar bởi TimeUp/RelicSword; Sword/GodBlessing availability riêng (UI AND với BoosterBar).
- InGameUI implement presenter (UIManager.Awake đăng ký), OnEnable đọc State rồi subscribe; `BoosterBar.SlotsRebuilt` để áp lại sau `Slot.Setup` reset cờ. Xoá public `SetIntroMode/SetIntroFadeMode/SetGameplayHudInputEnabled/SetBoosterBarInteractable/SetInteractableSword|GodBlessingBooster/SetLeverCameraSkipVisible`; xoá `LevelIntroFlow.SetRelicTabInteractable`.
- `ResetAll()` đầu `LoadLevelFlowAsync` + `GoHomeFlowAsync`. QA SkipLevel reset clean mode ở `QaToolController`.
- Khác biệt có chủ đích (user duyệt): tutorial finally không mở HUD khi Win/Lose/đang load; Relic Sword không mở booster khi hết giờ; mở booster bar không ghi đè Sword/GodBlessing không khả dụng; HUD bật lại đúng State.
- Còn Gameplay→UI để 3d: `BoosterTutorialManager.GetBoosterSlot`, `LevelTransitionFlow` gọi `UIManager.ShowGameplay`, `LevelIntroFlow` lấy `PhaseStartBanner`.
- Spec/plan `2026-11-04-gamemanager-3b-2-hud-gate*`.

**3c-1 — LevelRunState (CODED 2026-11-04, phương án B)**
- `Gameplay/Level/LevelRunState.cs` (+ enum `LevelOutcome`, `LevelLoseReason`): run (revive count/max, pending treasure, play start) + phase (outcome, lose reason, goal done, movement paused for timeout); `TryWin/TryLose/TryBeginRevive`, `Consume*`, `MarkPlayStarted(now)/GetPlayDurationSec(now)` (Math.Round ToEven = Mathf.RoundToInt cũ).
- GameManager: `_run` thay 8 field + enum `LoseReason`; `IsPlaying` thay 9 guard; xoá `_enemyRemaining`, `CountEnemyTargets`, `HandleEnemyDefeated`. 1131 → 1061 dòng.
- Khác biệt (user duyệt): revive chỉ khi đang Lost (bấm đúp không revive 2 lần); hết giờ không ghi đè kết quả đã có.
- Test `Tests/Level/LevelRunStateTests.cs` (19). EditMode 516/518: 2 fail `PowerBalancer.BalanceApplyTests` (Undo, "SerializedObject target has been destroyed") — không liên quan code đổi, trước đó pass; nghi do cửa sổ/Inspector đang mở → chạy lại khi Editor sạch.
- Spec/plan `2026-11-04-gamemanager-3c-1-level-run-state*`. User Play test OK.

**3c-2 — Flows (CODED 2026-11-05, EditMode 518/518)**
- `Gameplay/Level/ReviveFlow.cs` (gộp 2 revive `async void` → `UniTask`, bắt OCE; `IsReviveInProgress => _reviveFlow.IsRunning`), `LevelTimeUpFlow.cs` (trình diễn hết giờ, trả `bool`; GameManager giữ TryLose/event/analytics/ads), `PhaseExitRevealFlow.cs` (+ `FindPhaseExitDoor`; `IsPhaseExitRevealRunning => IsRunning`). Flow không gọi GameManager/Relic/UI/ads/analytics.
- `RestartFlowCts()` thay 6 chỗ Cancel/Dispose/new. Win/Lose và EnterNextPhase **giữ ở GameManager** (user duyệt). GameManager 1061 → 882 dòng.
- Khác biệt: Home/Restart trong lúc revive không còn log OCE chưa bắt.
- Sự cố Unity: `ReviveFlow.cs` import hỏng (MonoScript có nhưng không vào sourceFiles của Assembly-CSharp, clean build vẫn lỗi) → sửa bằng `AssetDatabase.DeleteAsset` rồi chép lại file + Refresh. 2 test PowerBalancer fail ở 3c-1 nay pass → đúng là do trạng thái Editor.
- Spec/plan `2026-11-04-gamemanager-3c-2-flows*`.

**3d-1 — UI presenters + tiêm tutorial (CODED 2026-11-05, EditMode 518/518, phương án B của 3d)**
- `Gameplay/Level/ILevelLoadingPresenter.cs` (UIManager implement tường minh → ShowLoadingLevel/HideLoadingLevel/ShowGameplay(false)), `IPhaseBannerPresenter.cs` (PhaseStartBannerUI implement), `LevelIntroTutorials.cs` (struct 5 tutorial + `NotifyGameplayReady`).
- UIManager.Awake đăng ký `SetLevelLoadingPresenter(this)`, `SetPhaseBannerPresenter(phaseStartBanner)`; GameManager chuyển tiếp fader/loading → LevelTransitionFlow, banner → LevelIntroFlow.
- LevelTransitionFlow + LevelIntroFlow không còn `UIManager` / `HeroTower.UI`. Xoá 6 getter tutorial khỏi GameManager (field giữ, scene không đổi). GameManager 891 dòng.
- Spec `2026-11-05-gamemanager-3d-1-ui-presenters-design.md` (không viết plan riêng — thay đổi nhỏ, user bảo làm luôn). Tiếp: 3d-2.

**3d-2 — Rung camera bằng event, feel/camera về Player (CODED 2026-11-05, EditMode 518/518)**
- `CameraShakeRequestedEvent { Type }` (GameEvents); CameraController subscribe trong OnEnable/OnDisable (giữ `PlayShake` public cho nút debug). 8 chỗ / 6 file (BombHazard, TrapEntity, cutscene hết giờ, PlayerInteractionHandler, PlayerAttackState, BoosterManager) raise event.
- PlayerController thêm `[SerializeField]` playerAttackFeelDatabase, enemyAttackFeelDatabase, nodeEffectController, cameraController + getter; PIH / AttackState / MovementController / BoosterManager đọc qua player.
- GameManager xoá `PlayShake`, property NodeEffectController/CameraController/2 feel DB, 3 field (giữ field `cameraController`). 879 dòng.
- Scene `Main.unity`: copy ref qua CLI (CombatFeel_Player, CombatFeel_Enemy, MapSpawner, CameraController) → user Save → mới xoá field. YAML GameManager.prefab còn giá trị cũ, Unity tự bỏ khi lưu lại prefab.
- Lưu ý: `BombHazard.cs` không phải UTF-8 → sửa ở mức byte. Spec `2026-11-05-gamemanager-3d-2-feel-camera-design.md`.
- **Hết chuỗi GameManager (bước 3).** Tiếp theo theo thứ tự đã chốt: 4) PlayerController, 5) PlayerInteractionHandler.

### Scene (Main.unity) — làm qua Unity CLI, **user cần Save scene**
- UIManager GO: thêm `RewardFlyPresenter` (5 ref copy từ GameManager/UIManager/InGameUI) và `LevelResultPresenter` (delay 1.5 copy từ GameManager) — copy **trước** khi xoá field cũ.

## 4. Còn lại / tiếp theo

- **Play test** (chưa làm): bước 1 (save cũ không hiện lại tutorial; volume/rung giữ), bước 2 (đồng hồ, pause khi popup relic/kiếm đỏ, hết giờ, revive ≥30 s, qua phase, Restart/Home), 3a (coin/key HUD tăng dần, Treasure khi đủ key, tắt presenter vẫn cộng), 3b-1 (Win/Offer/Rate/Treasure, x2, Revive 2 luồng, Home fade, Restart giữa load).
- **3b-2**: DONE (xem mục 3). Play test pending: intro có/không camera, Skip intro (cả giữa enter tween), tutorial Gameplay+Booster, Lever/Teleport/WeaponTrap/Ambush/PhaseDoor, banner + chuyển phase, hết giờ → revive/thua, Relic Sword (cả khi hết giờ giữa chừng), Win/Lose → Restart/Next, Home giữa intro, Restart giữa load, lever focus + Skip, QA SkipLevel + clean mode.
- **3c**: tách flow thành class C# thuần (khuôn `LevelIntroFlow`): `ReviveFlow` (gộp 2 luồng), `LevelEndFlow` (Win/Lose/Time-up), `PhaseFlow`. Mục tiêu GameManager < 400 dòng.
- **3d**: bớt service-locator (`PlayShake`, `CameraController`, 6 tutorial manager, feel DB, `NodeEffectController`) → SerializeField/Initialize. Fade/loading trong `LevelTransitionFlow`/`LevelIntroFlow` dùng lại `IScreenFader`.
- Sau đó: PlayerController (input, power, pipeline tấn công ~400 dòng, hurt/die), rồi PlayerInteractionHandler.
- Điểm nghi bug Relic (đã nêu, chưa xác minh): Divine Sword ≥2 enemy + Kill Combo/Lucky Step preview cùng state → x2 cả 2 enemy; RelicManager subscribe `IdleStateEntered` ở OnEnable phụ thuộc player có sẵn; Lucky Step có thể đếm 2 lần/node (`RaiseNodePowerEffect` dòng ~698 trong flow có kill).
- Dọn: `graphify-out/` trong Assets; `CameraJitterProbe.cs` (temp, từ summary 27).

## 5. Unity CLI (thay Unity MCP — MCP hay mất kết nối)

- `unity status --until-ready --project-path "G:\Project Unity\Hero Tower"`
- File mới cần `AssetDatabase.Refresh()` trước (chạy qua `unity command eval_file --file <scratch>.cs`), rồi `unity recompile --project-path ...` (báo lỗi compile).
- Test: `unity command run_tests --mode EditMode --timeout 600 --project-path ...` (chạy nền). **Editor ở nền → main thread bị throttle → timeout**: nhờ user bấm vào cửa sổ Unity rồi chạy lại.
- C# eval: dùng `eval_file` (inline `--code` trong PowerShell bị mất dấu `"`). Lỗi "Main thread operation timed out after 5000ms" có thể vẫn đã thực thi → chạy script kiểm tra read-only trước khi chạy lại.
- Sửa scene: `SerializedObject` + `Undo.AddComponent` + `MarkSceneDirty`; không tự Save scene (user có thay đổi chưa lưu khác).
