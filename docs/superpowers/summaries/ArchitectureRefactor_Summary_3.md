# Architecture Refactor Summary 3 — Hero Tower

Session 2026-11-10 → 2026-11-11, branch `relic-system`. Nối tiếp `ArchitectureRefactor_Summary_2.md` (bước 1 → 3d). **Đọc file này trước khi tiếp tục refactor.** Nguyên tắc: `C:\Users\VoTuan\.claude\principles\code-architecture-principles.md`.

## 0. Quy trình (giữ nguyên)

Phân tích (vị trí → nguyên nhân → hậu quả) → 2–3 phương án → user chọn → spec ngắn (`docs/superpowers/specs/`) → user duyệt → code → compile + toàn bộ EditMode (Unity CLI) → báo file + checklist Play → user Play test → user tự commit. Tiếng Việt, comment tối thiểu, không `git add/commit`.

Chat tính năng chạy song song (`FeatureChat_Summary_1.md`): khi nó sửa PlayerController / Movement / AttackState, user dán tóm tắt sang chat refactor — đọc lại code trước khi làm tiếp.

## 1. Đã làm

| Bước | Nội dung | Trạng thái |
|---|---|---|
| 4a | PlayerController dọn: `MovementModule` chỉ `Initialize` 1 lần (trước đây mỗi lần đọc getter đều `StopRunningSfx`); `RelicIntroVisibilityChangedEvent` (EnergyRingView tự nghe, Player hết biết UI); bỏ gọi `GameManager.CheckInteractableSwordBooster` trong `ResetForNode` (IdleStateEntered đã lo); xoá `IsLockedForTimeUp`, 2 wrapper | Commit (04609b0c) |
| 4b | `Gameplay/Player/PlayerAttackPipeline.cs` (C# thuần): variant A/B/C, phát đòn bow/cận chiến, lên lịch hit/audio/VFX, `CountUpcomingHitEvents`, static `CountHitEvents` + 9 test. PlayerController giữ `PlayAttackAsync` / `CountUpcomingAttackHitEvents` 1 dòng. Xoá `PlayAttackCoreAsync`, `ForceNextAttackVariant`, `LastAttackWasA`, `AttackState.BuildMergedEnemyHitDelays` | Commit (4f76b7e9) |
| 4c | `Gameplay/Player/PlayerTapInput.cs`: LeanTouch, chặn input, raycast, hover, nhánh Divine Sword. PlayerController giữ lệnh gameplay trong `internal HandleNodeTapped(node)`. Không đổi scene | Commit (4f76b7e9) |
| 5a | InteractionHandler dọn: `ReturnToIdleIfAlive()` thay 5 `finally` giống nhau; `Relics` (IRelicModifierView) thay 6 `RelicManager.Instance`; bỏ `using HeroTower.UI` | Play OK, **chưa commit** |
| 5b | Tách `Gameplay/Player/Interaction/`: `ItemCollectInteraction`, `LeverInteraction`, `BowTrapInteraction`, `RewardRoomInteraction` (internal sealed, ctor `PlayerController`, không biết nhau) + static `PlayerInteractionCommon` (Relics, ReturnToIdleIfAlive, RaiseItemNodeCommitEvents, RaiseNodePowerEffect, sfx). Handler 1427 → **269 dòng** (điều phối, dự đoán, teleport, facade 1 dòng → PlayerController không đổi). Tách bằng script theo khoảng dòng, đối chiếu đủ mọi dòng gốc; giữ tên hàm cũ (`CollectItems`, `CollectLever`, `CollectRewardRoom`) | Play OK, **chưa commit** |
| 5c | `Gameplay/Player/CombatHitFeel.cs` (static): `PlayPlayerStrikeAsync` (hitstop → shake → rung → knockback / văng khi chết), `PlayEnemyStrikeAsync` (knockback → hitstop → shake), `PlayHitStopAsync`; dùng ở `PlayerAttackState` + ambush RewardRoom. User chốt: **D1** ambush theo thứ tự AttackState (lùi ngay khi khựng), **D2** ambush không power drain. `PlayRangedEnemyHitsAsync` không đổi | Play OK, **chưa commit** |
| 5d-1 | `Gameplay/Player/PlayerInputGate.cs` (`[Flags] PlayerInputLock` + gate) + 6 test `Tests/Player/PlayerInputGateTests.cs`. PlayerController: `_inputEnabled`/`_lockedForTimeUp` → `_inputGate` (`Busy`/`TimeUp`), `IsInputEnabled` → `IsInputOpen`; TapInput `IsBlocked => !IsInputOpen`. EditMode 735/740 (5 GraphToMap cũ) | 2026-11-12 Play OK, chưa commit |
| 5d-2a | Spec `2026-11-12-player-input-gate-5d-2a-design.md`. `PlayerController.LockInput/UnlockInput(reason)`; LevelFlow: Transition Prepare/fail, Intro (71, nhánh tutorial nhả trước tutorial, xoá khoá lại + comment chữa cháy, `EnableGameplayInput` nhả), GameManager Home + sang phase; Relic: 3 trình tự + popup + `CancelSequences` nhả; kiếm Divine/Relic giữ `Busy`, bỏ enum `Booster` (Tutorial = 1<<4). EditMode 735/740 | 2026-11-12 Play OK, chưa commit |
| 5d-2b | Spec `2026-11-12-player-input-gate-5d-2b-design.md`. 7 tutorial khoá `Tutorial` (Gameplay/Booster khoá ngay sau `_isRunning = true`, Booster `finally` nhả), `TutorialTargetingUtility` nhả `Tutorial` khi chờ tap, Gameplay `finally` nhả thay vì khoá `Busy`; intro bỏ `SetInputEnabled(false)` đầu nhánh tutorial; xoá comment chữa cháy PhaseDoor. EditMode 735/740 | 2026-11-12 Play OK, chưa commit |
| 6 | Spec `2026-11-16-relic-ui-decouple-6-design.md` (A1 popup presenter qua UIManager, B1 RelicIntroView tự đăng ký, C1 idle gate dùng `LevelFlow`, chuyển `RelicCardData` sang `HeroTower.Relic`). Code: `Gameplay/Relic/{RelicCardData,RelicPresenters}.cs`; RelicManager bỏ UIManager + introView; UIManager implement `IRelicChoosePresenter` (xoá ShowRelicChoosePopup/HideRelicChoosePopup + property RelicChoosePopup/PhaseStartBanner); RelicIntroView tự đăng ký (cache RelicManager, bỏ IsPlaying); `PlayerController.IsInputLocked`. EditMode 740/745 | 2026-11-16 Play OK, chưa commit |

Kết quả: PlayerController 1342 → **907 dòng**; PlayerInteractionHandler 1441 → **269 dòng**. EditMode **697/702** — 5 fail là `GraphToMap` (TerrainBlockPlanner ×3, TerrainWriter ×2) có sẵn từ session khác; `GraphToMapPipelineTests` đôi khi fail ngay sau Refresh, chạy lại thì pass.

Spec: `2026-11-10-playercontroller-4a-cleanup`, `2026-11-11-playercontroller-4b-attack-pipeline`, `…-4c-tap-input`, `2026-11-11-interaction-handler-5a-cleanup`, `…-5b-split-flows`, `2026-11-11-combat-hit-feel-5c`, `2026-11-11-player-input-gate-5d-1` (đều `-design.md`).

## 2. Bản đồ phụ thuộc mới (cần biết khi sửa code)

- **Phát đòn player:** `PlayerController.PlayAttackAsync` → `PlayerAttackPipeline`. Variant reset trong `ResetForNode` (`ResetVariant`).
- **Input chạm:** `PlayerTapInput` (Enable/Disable trong OnEnable/OnDisable của PlayerController). Tap hợp lệ → `PlayerController.HandleNodeTapped`. Movement gọi `ClearHoverFromMovement` → `_tapInput.ClearHover()`.
- **Tương tác node:** `PlayerInteractionHandler.ResolveDestinationInteraction` điều phối → 4 class trong `Interaction/`. Helper chung ở `PlayerInteractionCommon`.
- **Cảm giác đòn:** `CombatHitFeel` (AttackState + ambush). Power drain vẫn ở AttackState (`PlayEnemyPowerDrain`, `PlayPlayerPowerDrain`).
- **Relic intro ẩn vòng Energy:** `PlayerController.SetRelicIntroHidden` raise `RelicIntroVisibilityChangedEvent`.
- Các mục cũ ở Summary_2 §2 (HudGate, LevelRunState, presenter interfaces, CameraShakeRequestedEvent…) vẫn đúng.

## 3. Bước 5d — PlayerInputGate (đang làm)

**Khảo sát:** ~75 lời gọi `SetInputEnabled` / ~25 file cùng ghi 1 bool `_inputEnabled`, cộng cờ riêng `_lockedForTimeUp` (`SetTimeUpLock`). Hai nhóm:
- **Nội bộ (player bận):** các state (Attack/Moving/Dead/EndRoom/SaveTheGirl/RangeAttack khoá khi vào; `PlayerIdleState.EnterIdleCore` mở, trừ khi có range attacker chờ / hold), luồng tương tác (`Interaction/*`, `ReturnToIdleIfAlive`), `PlayerMovementController:762`, `PlayerPendingDamageQueue`, `PlayerController` (`ResetForNode`, `Win`, `ResumeAfterPhaseGoal`), `ReviveFlow:64`.
- **Bên ngoài:** `LevelIntroFlow` (71, 181, 244, 282 `EnablePlayerInputIfIdle`, 289), `LevelTransitionFlow` (136, 156), `GameManager` (390 về Home, 707 sang phase, 330/404 TimeUp), `RelicManager` (336, 394, 440, 450, 540, 588, 776; đọc `IsTimeUpLocked` ở 373), `BoosterManager` (325, 423, 527), tutorial: Ambush, Booster, Gameplay, Lever, PhaseDoor, Teleport, WeaponTrap + `TutorialTargetingUtility:100`.

**Race có bằng chứng** (comment chữa cháy): `LevelIntroFlow.cs:243` ("ResetForNode bật lại input → khoá lại tới khi banner xong"), `PhaseDoorTutorialManager.cs:65` ("ResumeAfterPhaseGoal vừa bật input → khoá lại").

**Phương án A (user chọn):**
- **5d-1 (spec chờ duyệt, không đổi hành vi):** `Gameplay/Player/PlayerInputGate.cs` — `[Flags] PlayerInputLock { Busy, TimeUp, LevelFlow, Relic, Booster, Tutorial }`, `Lock/Unlock/Set/IsLocked/IsOpen` + test `Tests/Player/PlayerInputGateTests.cs`. PlayerController: `SetInputEnabled(bool)` → lý do `Busy` (75 nơi gọi không đổi); `SetTimeUpLock`/`IsTimeUpLocked` → `TimeUp`; `IsInputEnabled` → `IsInputOpen` (TapInput dùng); `ResetForNode` giữ `SetInputEnabled(true)` + `SetTimeUpLock(false)`. Chưa mở gate ra ngoài.
- **5d-2a:** chuyển LevelFlow (Intro/Transition/GameManager Home + phase), Relic, Booster sang lý do riêng (`player.InputGate.Lock/Unlock`). Cố ý đổi hành vi: khoá không còn bị state/luồng khác đè. Xoá comment chữa cháy ở LevelIntroFlow. Cần quyết: `ResetForNode` có reset các lý do ngoài không (Intro khoá trước khi load map).
- **5d-2b:** Tutorial. Điểm khó: Gameplay/Booster tutorial chạy **bên trong** khoá của intro (`CompleteIntroWithTutorialsAsync`) và tự mở input cho bước "tap đúng node" (`TutorialTargetingUtility`, `GameplayTutorialManager:193`, `BoosterTutorialManager:147`) → intro phải nhả `LevelFlow` trước khi chạy tutorial (giống `_hud.Unlock(PreGameplay)` trước booster tutorial ở dòng 205), tutorial dùng `Tutorial` lock + mở tạm khi chờ tap. Lưu ý `GameplayTutorialManager:74` finally **khoá** (không mở) input. Xoá comment chữa cháy ở PhaseDoorTutorial.

## 4. Sự cố kỹ thuật / mẹo

- Unity CLI: Editor ở nền → `eval_file`/`run_tests` timeout "Main thread operation timed out after 5000ms" → nhờ user focus Unity. Sau Refresh có domain reload ~40s → vòng thử lại 15s/lần đến khi `compiling=False`.
- `run_tests` mặc định timeout 30s → luôn `--timeout 600 --result-only`, parse JSON `Summary` / `Results`.
- Kiểm compile bằng `eval_file` (script trong scratchpad): `EditorUtility.scriptCompilationFailed`, `EditorApplication.isCompiling`, `Type.GetType("HeroTower.Player.X, Assembly-CSharp")`. File mới cần `AssetDatabase.Refresh()` trước.
- Tách file lớn: script PowerShell cắt theo khoảng dòng (đọc `UTF8`, tách `"`r`n"`), sau đó đối chiếu mọi dòng gốc còn tồn tại. `Get-Content` mặc định đọc ANSI → mojibake tiếng Việt; dùng `[IO.File]::ReadAllText(path, [Text.Encoding]::UTF8)`.
- Giữ BOM/CRLF: PlayerController BOM+CRLF; PlayerInteractionHandler / AttackState CRLF không BOM. Edit tool giữ CRLF.
- PowerShell: trong chuỗi `"…$n:…"` phải viết `${n}:`.

## 5. Còn lại / tiếp theo

1. 5a + 5b + 5c đã commit (0710f899).
2. 5d-1 đã code (2026-11-12) → user Play test → commit. Số dòng GameManager sau khi có code tool Test nhanh: về Home khoá input **427**, sang phase **744**, TimeUp **367/441** (`#if UNITY_EDITOR` của tool, `FinishLoadAsync` — giữ nguyên khi làm 5d-2a).
3. 5d-2a, 5d-2b (mỗi bước spec riêng, Play test kỹ: intro + banner, tutorial các màn đầu, popup relic, Divine/Relic Sword, Time Up + revive, sang phase, về Home).
4. Để sau (từ Summary_2): RelicManager vẫn gọi UIManager (PhaseStartBanner.IsPlaying, popup relic); `BoosterTutorialManager.GetBoosterSlot`; dọn `graphify-out/` trong Assets, `CameraJitterProbe.cs`. Mới: các hàm `internal …FromMovement/FromState` trên PlayerController (kênh ngược Movement/State → Controller); `BoosterManager.Instance` trong `PlayerTapInput`; `FirebaseAnalytics` gọi thẳng trong `ItemCollectInteraction`; `PlayRangedEnemyHitsAsync` chưa dùng `CombatHitFeel` (không có hitstop).
