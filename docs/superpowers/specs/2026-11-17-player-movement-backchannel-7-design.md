# Bước 7 — Movement sở hữu CurrentNode + event di chuyển (Phương án A)

Ngày 2026-11-17, nhánh `relic-system`. Nối tiếp ArchitectureRefactor_Summary_4 §5 ("6 hàm `internal …FromMovement/FromState`").

## Mục đích

Bỏ kênh gọi ngược Movement/State → PlayerController chỉ để ghi state hộ, và đưa `CurrentNode` về **một nơi ghi duy nhất**. Không đổi hành vi.

## Hiện trạng

- `PlayerController.cs:787-817` có 7 hàm `internal`, 20 chỗ gọi:
  - `SetCurrentNodeFromMovement` (Movement ×7)
  - `NotifyMovementStartedFromMovement` (:250), `NotifyMovementCompletedFromMovement` (:736)
  - `NotifyIdleStateEnteredFromState` (`PlayerIdleState:61`)
  - `CalculateProjectedPowerForMovement` (:259)
  - `ResolveDestinationInteractionFromMovement` (:743); trùng nghĩa với `ResolveCurrentNode(true)`
  - `ClearHoverFromMovement` (×4)
- `CurrentNode` bị ghi ở 2 nơi:
  - `PlayerController.ResetForNode:281` ghi trước.
  - `Movement.ResetForLevelStart:169` ghi lại cùng giá trị, khoảng 20 dòng sau, trong cùng hàm đồng bộ.
  - Mọi lần ghi khác đều do Movement.
- `MovementStarted` / `MovementCompleted` khai báo trên Controller. Event C# chỉ phát được trong class khai báo nó, nên Movement phải gọi hàm hộ.
- Nơi nghe:
  - `CameraController:207-216` nghe Started + Completed.
  - `GameManager:142/159` nghe Started.
  - `IdleStateEntered`: GameManager, RelicManager, 3 tutorial. **Không đổi.**

## Hướng phụ thuộc đích

```
PlayerController ──► PlayerMovementController   (facade gọi xuống, đọc CurrentNode, chuyển tiếp event)
PlayerMovementController ──► PlayerController   (còn: StateMachine, SpineAnimator, projected power, ClearHover, ResolveCurrentNode…)
CameraController / GameManager ──► PlayerController.MovementStarted/Completed   (không đổi)
```

Chiều Movement → Controller vẫn còn, vì Movement là module con dùng facade. Bước này chỉ bỏ các hàm "ghi hộ". Việc trả luồng tới nơi về Controller là phương án B, để sau.

## Thiết kế

**`PlayerMovementController`**
- Thêm `public MapNode CurrentNode { get; private set; }`.
- 7 chỗ `player.SetCurrentNodeFromMovement(x)` thành `CurrentNode = x`.
- Các chỗ đọc `player.CurrentNode` bên trong Movement thành `CurrentNode` (cùng giá trị).
- Thêm `public event Action Started;` và `public event Action Completed;`.
  - :250 `Started?.Invoke();`
  - :736 `Completed?.Invoke();`
- :743 `player.ResolveDestinationInteractionFromMovement()` thành `player.ResolveCurrentNode(true)`. Lúc gọi, `CurrentNode == destination` vì vừa gán ở :731.
- `player.ClearHoverFromMovement()` thành `player.ClearHover()`.
- `player.CalculateProjectedPowerForMovement(...)` thành `player.CalculateProjectedPower(...)`.

**`PlayerController`**
- `public MapNode CurrentNode => movement != null ? movement.CurrentNode : null;`. Có `[RequireComponent(typeof(PlayerMovementController))]` nên `movement` luôn có.
- Xoá `CurrentNode = startNode;` ở `ResetForNode:281`. `ResetForLevelStart` gán ngay sau đó, trong cùng hàm.
- Event chuyển tiếp sang Movement, nơi nghe không phải đổi:
  ```csharp
  public event Action MovementStarted
  {
      add { if (MovementModule != null) MovementModule.Started += value; }
      remove { if (movement != null) movement.Started -= value; }
  }
  ```
  `MovementCompleted` viết tương tự.
  - `add` dùng getter `MovementModule` (lazy GetComponent + Initialize) để an toàn khi bên nghe `OnEnable` trước `PlayerController.Awake`.
  - `remove` dùng field + Unity null check để không gọi GetComponent trên object đã huỷ.
- Xoá 4 hàm: `SetCurrentNodeFromMovement`, `NotifyMovementStartedFromMovement`, `NotifyMovementCompletedFromMovement`, `ResolveDestinationInteractionFromMovement`.
- Đổi tên 3 hàm còn lại, giữ `internal`:
  - `NotifyIdleStateEnteredFromState` thành `NotifyIdleStateEntered`.
  - `CalculateProjectedPowerForMovement` thành `CalculateProjectedPower`.
  - `ClearHoverFromMovement` thành `ClearHover`.

**`PlayerIdleState:61`**: `player.NotifyIdleStateEntered()`.

Kết quả: còn 3 hàm internal (trước là 7), `CurrentNode` chỉ còn Movement ghi.

## Giữ nguyên hành vi

- Thứ tự trong `OnMovementComplete` không đổi: gán node → Completed → sorting → ẩn ring → range chờ → resolve → `onComplete`.
- Thứ tự phát event không đổi. Danh sách delegate giờ nằm trên Movement thay vì Controller; cùng các bên đăng ký, cùng thứ tự.
- **Khác biệt nhỏ có chủ đích:** trong `ResetForNode`, từ dòng 281 tới `ResetForLevelStart`, `CurrentNode` còn giữ node cũ (của level/phase trước).
  - Đã kiểm các hàm chạy trong khoảng đó (`ClearProjectedPower`, `SetStartPower` → `PlayerPowerChangedEvent`, `SetInputEnabled`, appearance, VFX, CTS, `SetTimeUpLock`): không chỗ nào đọc `CurrentNode`.
  - Bên nghe `PlayerPowerChangedEvent` cũng không đọc `CurrentNode`.
- Không đổi scene/prefab. Field serialized giữ nguyên.

## Kiểm tra

- Compile, rồi chạy toàn bộ EditMode. Kỳ vọng 740/745, 5 fail GraphToMap có sẵn.
- Grep: không còn `FromMovement` / `FromState`; không còn chỗ nào ghi `CurrentNode` ngoài Movement.
- Play test:
  1. Vào level, bấm đi nhiều node: camera theo đúng, booster tắt khi bắt đầu đi.
  2. Tới node quái / item / cần gạt / rương: tương tác như cũ.
  3. Bấm lại node hiện tại khi đang đứng điểm bắn cung (đi ra tâm rồi resolve).
  4. Teleport gate (có hiệu ứng) và dịch chuyển tức thời.
  5. Thua → revive → tiếp tục; Time Up → revive.
  6. Sang phase (`ContinueAtNode`), về Home, vào lại level.
  7. Tutorial màn đầu (Gameplay/Lever/Teleport/WeaponTrap) vẫn bắt đúng lúc về Idle.
  8. Hover node khi bắt đầu đi bị xoá như cũ.

## File dự kiến sửa

- `Assets/_Game/Scripts/Gameplay/Player/PlayerController.cs` (BOM + CRLF)
- `Assets/_Game/Scripts/Gameplay/Player/PlayerMovementController.cs` (BOM + CRLF)
- `Assets/_Game/Scripts/Gameplay/State/Player/PlayerIdleState.cs` (CRLF)
