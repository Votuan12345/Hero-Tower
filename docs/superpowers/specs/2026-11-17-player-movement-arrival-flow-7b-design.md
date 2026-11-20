# Bước 7b — Trả luồng tới nơi về PlayerController (Phương án B)

Ngày 2026-11-17, nhánh `relic-system`. Nối tiếp bước 7 (`2026-11-17-player-movement-backchannel-7-design.md`, user Play OK).

## Mục đích

`PlayerMovementController` chỉ lo di chuyển. Luật chơi khi bắt đầu đi và khi tới nơi do `PlayerController` điều phối:
- tính projected power;
- ẩn ring;
- đặt quái bắn xa chờ;
- giải quyết tương tác.

Không đổi hành vi.

## Hiện trạng

Movement đang tự gọi các luật chơi sau:

| Chỗ | Việc | Gọi ngược |
|---|---|---|
| `StartMovement` :262-265 | `updateProjectedPower` thì `SetProjectedPower(CalculateProjectedPower(dest, CurrentPower))`, ngược lại `ClearProjectedPower()` | `CalculateProjectedPower` (internal) |
| `OnMovementComplete` :743-750 | `resolveInteraction` thì: ẩn ring → `SetPendingRangeAttackOnArrival` → `ResolveCurrentNode(true)` → `onComplete` | `HideGroundRingsOnNodeAnimated`, `SetPendingRangeAttackers`, `ResolveCurrentNode` |
| `TeleportToNodeWithEffectAsync` :454-458 | Không chết thì: `SetPendingRangeAttackOnArrival` → `ChangeState(Idle, force)` | `SetPendingRangeAttackers` |
| `SetPendingRangeAttackOnArrival` :1163 | `RangeEnemyEntity.ResolveAttackersOnArrival` → `player.SetPendingRangeAttackers` | luật Range Enemy nằm trong Movement |

Cờ `updateProjectedPower` luôn bằng `resolveOnComplete` ở mọi lời gọi thật:
- `StartNormalTapMovementAsync:784` truyền `updateProjectedPower: resolveOnComplete`.
- `MoveToNodeWithoutInteractionAsync` truyền false/false.
- `PlayerController.StartMovement` (public) **không có nơi gọi**.

## Hướng phụ thuộc đích

```
PlayerController ──► PlayerMovementController   (gọi lệnh đi; nghe InteractionMoveStarted / InteractionArrived)
PlayerMovementController ──► PlayerController   (còn: StateMachine, SpineAnimator, Appearance, Camera,
                                                  SetInputEnabled, ClearProjectedPower, ClearHover)
PlayerMovementController ╳ InteractionHandler / ground ring / RangeEnemyEntity
```

## Thiết kế

**`PlayerMovementController`**
- Thêm 2 event, chỉ phát với lượt đi "để tương tác" (`resolveOnComplete == true`):
  - `public event Action<MapNode> InteractionMoveStarted;`: phát đúng chỗ đang set projected power (:262).
  - `public event Action<MapNode> InteractionArrived;`: phát đúng chỗ đang gọi ẩn ring / range / resolve (:745-747).
- `StartMovement`:
  - Bỏ tham số `updateProjectedPower` (gộp vào `resolveOnComplete`).
  - `if (resolveOnComplete) InteractionMoveStarted?.Invoke(destination); else player.ClearProjectedPower();`
- `OnMovementComplete`: nhánh `resolveInteraction` thành `InteractionArrived?.Invoke(destination); onComplete?.Invoke(); return;`.
- `TeleportToNodeWithEffectAsync`: bỏ đoạn cuối "không chết → range chờ → Idle". Hàm kết thúc sau `PlayTeleportInAsync`.
- Xoá `SetPendingRangeAttackOnArrival`.

**`PlayerController`**
- Getter `MovementModule`: sau `movement.Initialize(this)`, đăng ký `InteractionMoveStarted` / `InteractionArrived` một lần (trong guard `_movementInitialized`). `OnDestroy` huỷ đăng ký.
- `HandleInteractionMoveStarted(node)`: `SetProjectedPower(_interactionHandler.CalculateProjectedPower(node, CurrentPower))`.
- `HandleInteractionArrived(node)`: `HideGroundRingsOnNodeAnimated(node)`, rồi `SetPendingRangeAttackersOnArrival(node)`, rồi `ResolveCurrentNode(true)`.
- `private void SetPendingRangeAttackersOnArrival(MapNode node)`: chuyển nguyên từ Movement.
- `TeleportToNodeWithEffectAsync` thành `async UniTask`:
  - `await MovementModule.TeleportToNodeWithEffectAsync(...)`.
  - Sau đó, nếu không ở `PlayerDeadState`: `SetPendingRangeAttackersOnArrival(node)` rồi `StateMachine.ChangeState(IdleState, force: true)`.
  - Bị huỷ (`ct`) thì exception đi ra như cũ, nên không vào Idle như cũ.
- Xoá hàm `internal CalculateProjectedPower` (Movement không cần nữa).
- `StartMovement` (public, chưa ai gọi): bỏ tham số `updateProjectedPower`.

## Giữ nguyên hành vi

- Thứ tự khi bắt đầu đi: Moving state → `Started` → sorting → `PendingDestination` → `MarkVisited` → projected power (nay qua event, cùng vị trí).
- Thứ tự khi tới nơi: `CurrentNode` → `Completed` → sorting → ẩn ring → range chờ → resolve → `onComplete`.
- Teleport hiệu ứng: range chờ được đặt trước khi vào Idle (`EnterIdleCore` đọc `HasPendingRangeAttackers`).
- Projected power chỉ là field thuần, không phát event, nên đổi chỗ gọi không có hiệu ứng phụ.
- Không đổi scene/prefab, không đổi field serialized.

## Ngoài phạm vi (để sau nếu muốn)

- `ClearProjectedPower` / `ClearHover` / `SetInputEnabled` / đổi state vẫn gọi từ Movement. Đây là việc dọn trạng thái khi di chuyển, không phải luật chơi.
- `BowTrapInteraction:108-110` lặp lại logic `ResolveAttackersOnArrival` → `SetPendingRangeAttackers`. Có thể dùng chung hàm mới nếu cho lên `internal`.
- `PlayerController.StartMovement` public không có nơi gọi. Có thể xoá ở bước khác.

## Kiểm tra

- Compile, rồi chạy toàn bộ EditMode (kỳ vọng 749/754, 5 fail GraphToMap có sẵn).
- Grep Movement: không còn `ResolveCurrentNode`, `HideGroundRings`, `SetPendingRangeAttackers`, `CalculateProjectedPower`, `RangeEnemyEntity.ResolveAttackersOnArrival`.
- Play test:
  1. Đi tới node quái thắng/thua, item, rương, cần gạt: tương tác như cũ; số power dự đoán (God Guides) đúng.
  2. Tới node trong tầm Range Enemy: bị bắn sau khi tới như cũ.
  3. Teleport gate có hiệu ứng tới chỗ có Range Enemy: bị bắn sau khi hiện ra.
  4. Teleport khi đang Time Up / chết giữa chừng: không vào Idle sai.
  5. Cung bắn trap (đi tới điểm bắn, `resolveOnComplete: false`): không resolve, không đổi projected power.
  6. Booster di chuyển không tương tác (`MoveToNodeWithoutInteractionAsync`), cứu công chúa.
  7. Ring ẩn đúng node khi tới nơi.

## File dự kiến sửa

- `Assets/_Game/Scripts/Gameplay/Player/PlayerController.cs` (BOM + CRLF)
- `Assets/_Game/Scripts/Gameplay/Player/PlayerMovementController.cs` (BOM + CRLF)
