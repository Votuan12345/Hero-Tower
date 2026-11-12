# Feature Chat Summary 1 — Hero Tower

Session 2026-11-09 → 2026-11-11, nhánh `relic-system`. Chat "thêm tính năng" (song song với chat refactor kiến trúc). Nguyên tắc: `C:\Users\VoTuan\.claude\principles\code-architecture-principles.md`. **Đọc file này trước khi tiếp tục chat feature.**

## 1. Đã làm

| Việc | Trạng thái |
|---|---|
| Win/Lose: level cứu công chúa → hero + công chúa cùng nhảy/khóc; level thường → chỉ hero, hero dời sang mốc giữa | **Đã commit** (ef3c3a02), user Play test OK |
| Cung bắn xa (phần A của spec `2026-11-10-bow-range-and-power-drain-design.md`), qua nhiều vòng sửa | **Chưa commit**, EditMode 13/13 test cung pass (user chạy Test Runner), Play test "ổn, chưa hoàn hảo" |
| VFX bục teleport | Session riêng [VFX vòng xoáy + hạt bay] — xem memory `teleport-pad-vfx` |
| Rà VFX theo anim player mới (cung, event bắn, boss attackC) | Session riêng — xem memory `hero-spine-timing` |

### 1.1 Win/Lose (đã commit)
- `PhaseRunState.IsRescueLevel` (có phase `SaveTheGirl` bất kỳ). `LevelLostEvent` / `LevelWonEvent` có `IsRescueLevel`; `WinData.ShowPrincess`; `UIManager.ShowLosePopup(..., showPrincess)`; `LevelResultPresenter` truyền.
- `LosePopup`: `heroRoot`, `heroSoloAnchor`, `heroWithPrincessAnchor`, `princessRoot`. `WinPopup`: `playerSoloAnchor`, `playerWithPrincessAnchor` (giữ random anim dance của user).

### 1.2 Cung bắn xa — thiết kế cuối (khác spec A ban đầu)
- **Điều kiện bắn xa:** cầm Bow + node đích có quái + dự đoán thắng (`PlayerInteractionHandler.PredictsCombatWin` → `InteractionResolver.Resolve`). Thua / không cung → giữ logic cận chiến cũ (`stopOffset` của entity, **bỏ** phần cộng 1.5 cũ).
- **Chỗ đứng** (`BowStandPointPlanner.Plan`, C# thuần): điểm **sớm nhất trên đường có sẵn** thỏa
  1. khoảng cách **chim bay** tới node quái ≤ `bowShootDistance` (user để 10) — được bắn xuyên vật cản / khác tầng, nhưng **player chỉ đi trên đường**;
  2. góc bắn so với phương ngang trong giới hạn `SpineAimController.maxUpAngle/maxDownAngle` (55/50) trừ `bowAimAngleMargin`;
  3. quãng đường còn lại ≥ `bowMinShootDistance` (1.5) nếu được; không có → điểm xa ≥1.5 có góc lệch ít nhất (lệch ≤ margin); vẫn không có → đứng gần đúng góc; không bao giờ < `stopOffset`.
- **Bắn xong đứng yên** (đã thử "chạy vào node" — user thấy khó hiểu, đã gỡ; `PlayerAttackState` **không đổi**).
- **Điểm đứng lệch node (hướng B):** `PlayerMovementController` lưu `BowStandContext {Position, Ahead (node quái), Behind (node vừa đi qua), ToAhead, ToBehind}`. Lượt đi sau so 2 đường (qua Ahead / quay về Behind → `FindPath(Behind, đích)`) lấy **đường ngắn hơn**. Bấm lại node hiện tại, bắn bẫy, cứu công chúa → đi theo `ToAhead` (`MoveAlongWorldPathAsync`), không đi thẳng xuyên tường. Context xoá khi teleport / reset level / di chuyển thẳng / lệch vị trí.
- `WorldPathUtility.TrimBacktrack` (mọi kiểu đi): đứng sẵn trên đường mới → bỏ đoạn đi tới node rồi quay lại.
- **Thời gian chạy:** vẫn 1s/bước node, nhân tỉ lệ quãng đường thật / đường node chuẩn (0–2) khi đường bị cắt/đổi; tối thiểu `minTrimmedMoveDuration`.

### 1.3 Field Inspector mới (PlayerMovementController / PlayerController)
`bowShootDistance` (PlayerController, thay `bowStopOffsetBonus` — giá trị cũ không giữ), `backtrackTrimTolerance` 0.15, `minTrimmedMoveDuration` 0.2, `standPointReturnSpeed` 6, `bowAimAngleMargin` 5 (user thử 2), `bowMinShootDistance` 1.5.

## 2. Gửi chat refactor (bước 4-b)

Code chưa commit, tất cả trong `Gameplay/Player`:
- **Mới:** `BowStandPointPlanner.cs` (`Plan`, `CutAtRemaining`, `MapNodePointIndices`, `Split`, `IsAimAngleAllowed`, struct `BowStandSplit`), `WorldPathUtility.cs` (`Length`, `TrimBacktrack`), test `ToolEditor/Editor/Tests/Combat/BowStandPointPlannerTests.cs` (13).
- **PlayerController:** bỏ `bowStopOffsetBonus` / `GetBowStopOffsetBonus`; thêm `[SerializeField] bowShootDistance`, `internal TryGetBowShootDistance(MapNode, out float)`.
- **PlayerInteractionHandler:** thêm `PredictsCombatWin(MapNode, int)`.
- **PlayerSpineAnimator:** thêm `TryGetAimAngleLimits(out up, out down)`. **SpineAimController** (Utilities): getter `MaxUpAngle`, `MaxDownAngle`.
- **PlayerMovementController** (thay đổi lớn nhất):
  - `StartMovement` public giữ nguyên signature (bỏ tham số tạm `preparedDurationScale`), gọi overload **private** nhận `PreparedMove? {NodePath, WorldPath, DurationScale, StandContext}`; `nodePath` có thể bị thay bằng đường từ Behind.
  - `BuildMovementWorldPath` → `BuildMove(nodePath, destination)`; thêm `GetNodeWorldPath`, `GetValidStandContext`, `Concat`, `BuildStandContext`, `MoveAlongWorldPathAsync`.
  - State mới `_standContext` / `_movingStandContext` (commit ở `OnMovementComplete`, xoá ở `ResetForLevelStart`, `TeleportToNode`, `TeleportToNodeWithEffectAsync`, `MoveToWorldPositionAsync`).
  - `GetDestinationStopOffset` thành static, chỉ trả `destination.GetStopOffset()`; nhánh `worldPath.Length <= 1` gọi `FaceTarget`.
  - `MoveToNodeCenterAsync`, `MoveToPrincessInteractionPointAsync` dùng `ToAhead` khi có context.
- Nếu 4-b tách module di chuyển: mang theo `_standContext` + `BuildMove`; `PlayerAttackState` không bị đụng.

## 3. Đang dở / tiếp theo

1. **Commit** phần cung (user tự commit) sau khi Play thêm.
2. **Cung — lỗi còn lại:** vài góc vẫn đứng sát quái (cầu thang dốc > 55° → không thể vừa xa vừa đúng góc; user tạm chấp nhận). Chỉnh `bowAimAngleMargin` / `bowMinShootDistance` khi test. User sẽ test tìm lỗi khác.
3. **Phần B của spec — trừ dần power theo đòn** (cả 2 chiều, chỉ đổi số hiển thị; `PowerDrainSchedule` thuần, `PowerDisplay.PlayDrain`, node nhiều quái, player khi thua). Spec đã duyệt cùng A, **chưa code**. Cần xác nhận: quái hiển thị penalty "-N" không drain; revive hiển thị đúng. Đụng `PlayerAttackState` → báo chat refactor.
4. **Unity CLI test không ổn định** trong session này (domain reload / timeout / HTTP 400) → nhờ user chạy Window › General › Test Runner › EditMode. 5 test `GraphToMap` (TerrainBlockPlanner/TerrainWriter) fail sẵn, của session khác.
