# Architecture Refactor Summary 4 — Hero Tower

Session 2026-11-12 → 2026-11-17, branch `relic-system`. Nối tiếp `ArchitectureRefactor_Summary_3.md` (4a → 5c). **Đọc file này trước khi làm tiếp.** Nguyên tắc: `C:\Users\VoTuan\.claude\principles\code-architecture-principles.md`.

## 0. Quy trình (giữ nguyên)

Phân tích (vị trí → nguyên nhân → hậu quả) → 2–3 phương án → user chọn → spec ngắn (`docs/superpowers/specs/`) → user duyệt → code → compile + toàn bộ EditMode (Unity CLI) → báo file + checklist Play → user Play test → user tự commit. Tiếng Việt, comment tối thiểu, không `git add/commit`. Chat tính năng chạy song song: đọc `FeatureChat_Summary_2.md` / tóm tắt user dán sang trước khi đụng Player/Entity.

## 1. Đã làm

| Bước | Nội dung | Spec | Trạng thái |
|---|---|---|---|
| 5d-1 | `Gameplay/Player/PlayerInputGate.cs`: `[Flags] PlayerInputLock { Busy, TimeUp, LevelFlow, Relic, Tutorial }` + gate (6 test `Tests/Player/PlayerInputGateTests.cs`, namespace `HeroTower.Tests.PlayerInput`). PlayerController: `_inputEnabled`/`_lockedForTimeUp` → `_inputGate`; `SetInputEnabled` = `Busy`, `SetTimeUpLock` = `TimeUp`, `IsInputOpen` | `2026-11-11-player-input-gate-5d-1` | Commit |
| 5d-2a | `PlayerController.LockInput/UnlockInput/IsInputLocked(reason)`. **LevelFlow**: `LevelTransitionFlow.PrepareLevelTransition` khoá (load fail nhả), `LevelIntroFlow` (`EnableGameplayInput` nhả; nhánh tutorial nhả **trước** tutorial; xoá khoá-lại chữa cháy), `GameManager` Home + sang phase khoá. **Relic**: 3 trình tự + popup khoá/nhả, `CancelSequences` nhả. Kiếm Divine/Relic **giữ `Busy`** (mở input giữa luồng để chọn mục tiêu); bỏ enum `Booster` | `2026-11-12-player-input-gate-5d-2a` | Commit |
| 5d-2b | 7 tutorial khoá `Tutorial` suốt lúc chạy, `finally` nhả; `TutorialTargetingUtility` nhả `Tutorial` khi chờ tap; Gameplay/Booster tutorial khoá ngay đầu hàm (sync, không khe hở); intro bỏ `SetInputEnabled(false)` đầu nhánh tutorial; xoá comment chữa cháy PhaseDoor | `2026-11-12-player-input-gate-5d-2b` | Commit |
| 6 | RelicManager hết biết UI: `Gameplay/Relic/RelicCardData.cs` (chuyển từ UI), `RelicPresenters.cs` (`IRelicChoosePresenter`, `IRelicIntroPresenter`). `UIManager` implement choose presenter (explicit, đăng ký ở `Awake`; xoá `ShowRelicChoosePopup/HideRelicChoosePopup` + property `RelicChoosePopup/PhaseStartBanner`). `RelicIntroView` tự đăng ký `OnEnable/OnDisable` (cache RelicManager để không gọi `.Instance` lúc huỷ scene; bỏ `IsPlaying`). `IsIdleGateOpen` dùng `IsInputLocked(LevelFlow)` thay 2 kiểm `IsPlaying` | `2026-11-16-relic-ui-decouple-6` | Commit (655bde2d) |
| Door/Gate | Addressable (C2 + G1): `Data/SO/Entity/IAddressableEntityData.cs`, `addressablePrefab` trên `DoorDataSO`/`TeleportGateDataSO`, `Gameplay/Spawn/LevelEntityAddressableProvider.cs` (preload sau decor, release cùng decor, `levelAddressablePool`), nhánh mới ở `EntitySpawner.ResolvePrefab`, `EntityDataSO.UsesAddressableRuntimePrefab`, `LevelAuditTool`. Group `Entity_Door`, `Entity_TeleGate` (Pack Together, chỉ prefab; deps đi ngầm 1 bundle). 12 data asset: `prefab` → `editorPrefab`, gán ref, `prefab = null` | `2026-11-16-door-gate-addressable` | Commit (655bde2d) |
| Built-in | Logo EP Outline → `Plugins/Easy performant outline/Editor resources/Editor/Resources/…` (editor-only); TMP Settings default font LiberationSans → **Nunito-Black SDF** (cũng là fallback glyph toàn cục); 4 asset LiberationSans → `TextMesh Pro/Fonts/LiberationSans/` (giữ GUID). ≈2.5 MB built-in | — | **Chưa commit**, chờ build lại xác nhận |

EditMode cuối: **740/745** — 5 fail `GraphToMap` (TerrainBlockPlanner ×3, TerrainWriter ×2) có sẵn từ session khác.

## 2. Bản đồ phụ thuộc mới

- **Input player:** mọi khoá đi qua `PlayerInputGate` theo lý do. `Busy` = player tự bận (state, tương tác, di chuyển, sát thương chờ) **+ luồng kiếm** (BoosterManager 325/423/527, `RelicManager.RunLastResortAsync`). `TimeUp` = LevelTimeUpFlow/ReviveFlow/GameManager. `LevelFlow` = transition → intro/banner (nhả trước Gameplay/Booster tutorial). `Relic` = trình tự + popup. `Tutorial` = 7 tutorial. `ResetForNode` chỉ reset `Busy` + `TimeUp`; lý do khác do chủ của nó nhả. TapInput chặn khi `!IsInputOpen`.
- **Relic ↔ UI:** `UIManager → RelicManager.SetChoosePresenter`, `RelicIntroView → Set/ClearIntroPresenter`. RelicManager không còn `using HeroTower.UI`.
- **Door/Gate:** `LevelLoader → LevelEntityAddressableProvider`; `EntitySpawner.ResolvePrefab` nhánh `IAddressableEntityData`. Thiếu Addressable trên máy thật → không spawn + log lỗi (như decor).
- Mục cũ ở Summary_2/3 §2 (HudGate, presenter, PlayerAttackPipeline, PlayerTapInput, Interaction/*, CombatHitFeel) vẫn đúng.

## 3. Addressables Analyze — đã kết luận

- "Check Scene to Addressable Duplicate Dependencies" báo 576 dòng cho `Main.unity`: **gần như toàn báo giả** — rule đi qua field editor-only `EntityDataSO.editorPrefab`, `MapGraphSO.mapPrefabEditor` (`#if UNITY_EDITOR`). Đã xác nhận bằng build report Editor.log: built-in không có spine enemy/boss, map, map block, door/gate, sprite theme.
- Trùng thật ≈1.7 MB: Nunito SDF + ttf (2 font asset lúc chạy), shader TMP_SDF / Spine-Skeleton-URP / Sprite-Unlit-Default / ParticlesUnlit / CFXR, flag Location, `shadow_character`, `glow1`… Chỉ xử lý triệt để bằng đưa `Main.unity` vào Addressable (`LoadingScene.cs:33` → `Addressables.LoadSceneAsync`) — **user chọn chưa làm** (nhỏ).
- Rule "Check Duplicate Bundle Dependencies" chấp nhận `glow1`, `portal_ring_twisty` (dùng chung với VFX built-in).

## 4. Sự cố kỹ thuật / mẹo (bổ sung Summary_3 §4)

- `unity command eval_file` hay báo "Main thread operation timed out" khi Editor ở nền **nhưng lệnh vẫn có thể đã chạy** → script phải idempotent, chạy lại rồi kiểm tra trạng thái thật trên đĩa.
- Kiểm compile: so tên type/field mới bằng reflection, hoặc mốc thời gian `Assembly-CSharp` (`GetLastWriteTime(Assembly.Location)`); sau Refresh chờ `compiling=False` + type mới tồn tại.
- `EntityDataSO.OnValidate` xoá `prefab` khi có addressable ref → luôn copy `prefab` → `editorPrefab` trước.
- Git Bash `sed -i` có thể đổi CRLF → LF (đã gặp ở `TutorialTargetingUtility.cs`) — kiểm `file` sau khi sửa; Python heredoc trong Bash làm hỏng `'\\'` → dùng `chr(92)` hoặc viết script ra file.
- Grep toàn `Assets` từng GUID rất chậm → quét một lượt bằng Python (regex gộp nhiều GUID).
- Pathspec git phân biệt hoa thường: index là `GamePlay/`, đĩa là `Gameplay/`.

## 5. Còn lại / tiếp theo

**Cần user:**
1. Commit phần dọn built-in (TMP Settings, LiberationSans, EP logo) sau khi build lại: "Used Assets" không còn `EP Outline logo.png`, `LiberationSans*`; lướt UI không có ô vuông.
2. Door/Gate: Memory Profiler trước/sau (level không cửa/gate + level có cả hai) nếu muốn số liệu.
3. URP Post Processing (FilmGrain/SMAA ≈3.5 MB built-in): user đang tìm hiểu, chưa đụng.
4. Dọn nhỏ: `Enemy_Goblin_Weakened Boss.asset` còn field `prefab` trỏ GUID không tồn tại (vô hại).

**Refactor ứng viên (chọn ở chat sau):**
- `BoosterTutorialManager.GetBoosterSlot` lấy thẳng `InGameUI` (Gameplay → UI, nhỏ).
- 6 hàm `internal …FromMovement/FromState` trên PlayerController (kênh ngược Movement/State → Controller, vừa).
- `RelicPowerFeedback` (bước 6b): View nằm trong Manager, RelicManager `await` trực tiếp.
- `PlayerTapInput` gọi `BoosterManager.Instance`; `FirebaseAnalytics` gọi thẳng trong `ItemCollectInteraction` (nhỏ).
- Dọn `graphify-out/` trong Scripts, `CameraJitterProbe.cs` (cần user xác nhận xoá).
- Câu hỏi mở: pool trap/decor/door/gate bị clear gần như mỗi lần load level không reuse map.

**Đang làm ở chat khác (chưa commit, đừng đụng khi chưa đọc):** `PlayerData.cs`, `DataManager.cs`, `GameManager.cs`, mới `LevelAttemptRecord.cs`, `LevelAnalytics.cs`, `LevelAttemptRecordTests.cs`.
