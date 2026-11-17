# Architecture Refactor Summary 5 — Hero Tower

Session 2026-11-17, nhánh `relic-system`. Nối tiếp `ArchitectureRefactor_Summary_4.md` (5d-1 → 6, Door/Gate Addressable). **Đọc file này trước khi làm tiếp.** Nguyên tắc: `C:\Users\VoTuan\.claude\principles\code-architecture-principles.md`.

## 0. Quy trình (giữ nguyên)

1. Phân tích: vị trí → nguyên nhân → hậu quả.
2. Đưa 2–3 phương án, user chọn.
3. Viết spec ngắn trong `docs/superpowers/specs/`, user duyệt.
4. Code, compile, chạy toàn bộ EditMode bằng Unity CLI.
5. Báo file đã sửa + checklist Play, user Play test.
6. User tự commit.

Tiếng Việt, comment tối thiểu, không `git add/commit`. Trước khi đụng Player/Entity, đọc `FeatureChat_Summary_2.md` hoặc tóm tắt user dán sang.

## 1. Đã làm (user Play OK cả 3 bước)

| Bước | Nội dung | Spec |
|---|---|---|
| 7 | **Movement sở hữu `CurrentNode` + event di chuyển.** `PlayerMovementController.CurrentNode { get; private set; }`, event `Started` / `Completed`. `PlayerController.CurrentNode => movement.CurrentNode`. `MovementStarted/Completed` chuyển tiếp `add/remove` sang Movement: `add` qua getter `MovementModule`, `remove` qua field có Unity null check, nên nơi nghe không đổi. Bỏ lần ghi trùng ở `ResetForNode`. Xoá `SetCurrentNodeFromMovement`, `NotifyMovementStarted/CompletedFromMovement`, `ResolveDestinationInteractionFromMovement` (thay bằng `ResolveCurrentNode(true)`). Đổi tên: `NotifyIdleStateEntered`, `ClearHover` | `2026-11-17-player-movement-backchannel-7-design.md` |
| 7b | **Luồng tới nơi về Controller.** Movement chỉ phát `InteractionMoveStarted(node)` và `InteractionArrived(node)`, chỉ cho lượt đi có `resolveOnComplete`. Controller đăng ký trong getter `MovementModule` (1 lần), huỷ ở `OnDestroy`. `HandleInteractionMoveStarted` tính projected power. `HandleInteractionArrived`: ẩn ring → `SetPendingRangeAttackersOnArrival` → `ResolveCurrentNode(true)`. `TeleportToNodeWithEffectAsync` (Controller, `async`) sau khi Movement xong: không chết → range chờ → Idle. Bỏ tham số `updateProjectedPower` (luôn bằng `resolveOnComplete`). Xoá `CalculateProjectedPower` internal | `2026-11-17-player-movement-arrival-flow-7b-design.md` |
| 8a | **`IPlayerTapOverride`** (`Gameplay/Player/IPlayerTapOverride.cs`: `OnHover`/`OnTap`/`OnHoverEnd`). `PlayerController.TapOverride` (internal), `SetTapOverride`, `ClearTapOverride` (chỉ xoá đúng instance). `BoosterManager` implement explicit; `SetDivineSwordActive(bool)` thay 4 chỗ gán cờ và Set/Clear override. `PlayerTapInput` hết `BoosterManager.Instance` | `2026-11-17-tap-override-item-analytics-8-design.md` |
| 8b | **`Manager/ItemAnalytics.cs`** (static global, giống `LevelAnalytics`): `TryParse(displayName, …)` thuần, có guard (null/rỗng → false, thiếu cấp → tier 0) và `LogItemCollect(ItemDataSO)` (cùng event `item_collect`, cùng tham số). `ItemCollectInteraction` hết Firebase. 6 test `ToolEditor/Editor/Tests/Data/ItemAnalyticsTests.cs` (namespace `HeroTower.Tests.Analytics`) | (như 8a) |
| 3 | `BoosterTutorialManager` → `UIManager.Instance.InGameUI`: **user chọn bỏ qua**. Tutorial vốn là lớp trình bày; sửa sẽ phải đụng `Main.unity` | — |

Kết quả:
- PlayerController chỉ còn 2 hàm `internal` gọi ngược: `NotifyIdleStateEntered`, `ClearHover`. Trước đó có 7.
- Movement không còn biết InteractionHandler, ground ring hay `RangeEnemyEntity`.
- `Gameplay/` không còn `BoosterManager.Instance` và `FirebaseAnalytics`.

EditMode cuối: **755/760**. 5 fail là `GraphToMap` (TerrainBlockPlanner ×3, TerrainWriter ×2), có sẵn.

## 2. Bản đồ phụ thuộc mới

- **Movement ↔ Controller**
  - Controller gọi lệnh đi, đọc `CurrentNode` / `PendingDestination`, nghe `InteractionMoveStarted` / `InteractionArrived`.
  - Movement vẫn gọi Controller cho việc dọn trạng thái khi di chuyển: `StateMachine`, `SpineAnimator`, `AppearanceController`, `CameraController`, `SetInputEnabled`, `ClearProjectedPower`, `ClearHover`.
  - Camera / GameManager nghe `player.MovementStarted/Completed`, không đổi.
- **Thứ tự tới nơi:** `CurrentNode` → `Completed` → sorting → `InteractionArrived` (ring → range → resolve) → `onComplete`.
- **Teleport hiệu ứng:** Movement chỉ di chuyển + anim. Controller đặt range chờ **trước** khi vào Idle, vì `EnterIdleCore` đọc `HasPendingRangeAttackers`.
- **Tap Divine Sword / Last Resort:** `BoosterManager.SetDivineSwordActive(true)` → `player.SetTapOverride(this)`. TapInput thấy `TapOverride != null` thì chuyển hover/tap/up sang override. Tắt cờ → `ClearTapOverride(this)`.
- Các mục ở Summary_2/3/4 §2 (HudGate, presenter, PlayerAttackPipeline, PlayerTapInput, Interaction/*, CombatHitFeel, PlayerInputGate, Relic presenters, Door/Gate Addressable) vẫn đúng.

## 3. Sự cố kỹ thuật / mẹo (bổ sung Summary_4 §4)

- **Thư mục test mới không được compile:** `ToolEditor/Editor/Tests/Analytics/` mới tạo.
  - Triệu chứng: Unity nhận file là `MonoScript`, `GetAssemblyNameFromScriptPath` trả `Assembly-CSharp-Editor.dll`, nhưng `CompilationPipeline.GetAssemblies()` không có file; Refresh / ForceUpdate / `RequestScriptCompilation(CleanBuildCache)` đều không ăn.
  - Cách xử lý: `AssetDatabase.MoveAsset` sang thư mục test có sẵn (`Tests/Data/`), giữ GUID, compile ngay.
  - Chưa rõ nguyên nhân gốc. Lần sau đặt test vào thư mục có sẵn, hoặc kiểm `GetAssemblies()` sau khi tạo.
- **Kiểm nhanh file đã vào compile chưa:**
  - `grep -c TênType Library/ScriptAssemblies/Assembly-CSharp(-Editor).dll`;
  - hoặc `grep TênFile Library/Bee/*-inputdata.json`.
- **Bash + Python, tham chiếu nhóm regex:** `\1` trong heredoc bị biến thành `\x01`, làm hỏng 5 dòng gán node (đã sửa tay). Khi cần backslash, viết script ra file bằng Write tool.
- `git checkout -- <file>` bị chặn bởi auto mode. Sửa lỗi script thì sửa tiếp tại chỗ, không revert.
- Edit tool giữ nguyên CRLF/LF và BOM. `PlayerTapInput.cs` là LF (ASCII), khác các file Player khác.

## 4. Còn lại / tiếp theo

**Cần user:**
1. Commit phần dọn built-in (TMP Settings, LiberationSans, EP logo) sau khi build lại xác nhận. Còn từ Summary_4.
2. URP Post Processing, Memory Profiler Door/Gate: tuỳ user.

**Refactor ứng viên (chọn ở chat sau):**
- `RelicPowerFeedback` (bước 6b): View nằm trong `Manager/`, `RelicManager` `await` trực tiếp. Mức vừa.
- `RelicManager:383` đọc `BoosterManager.Instance.IsDivineSwordActive` (Manager ↔ Manager, nhỏ).
- `BowTrapInteraction:108-110` lặp logic `ResolveAttackersOnArrival` → `SetPendingRangeAttackers`. Có thể dùng chung `PlayerController.SetPendingRangeAttackersOnArrival` (đưa lên `internal`).
- `PlayerController.StartMovement` (public) không có nơi gọi → xoá.
- `PlayRangedEnemyHitsAsync` chưa dùng `CombatHitFeel` (đổi hành vi, cần user đồng ý).
- `BoosterTutorialManager` → `UIManager.Instance` (mục 3, đã bỏ qua; làm khi `Main.unity` sạch).
- Dọn `graphify-out/` trong Scripts, `CameraJitterProbe.cs` (cần user xác nhận xoá).
- Câu hỏi mở: pool trap/decor/door/gate bị clear gần như mỗi lần load level không reuse map.

**Chat khác đang làm (chưa commit lúc viết, đừng đụng khi chưa đọc):** `PlayerData.cs`, `DataManager.cs`, `GameManager.cs`, mới `LevelAttemptRecord.cs`, `LevelAnalytics.cs`, `LevelAttemptRecordTests.cs`.
