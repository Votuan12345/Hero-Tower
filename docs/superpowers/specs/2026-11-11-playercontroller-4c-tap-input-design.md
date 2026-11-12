# Bước 4c — PlayerController: tách `PlayerTapInput`

Ngày 2026-11-11, branch `relic-system`. Phương án 1 (user chọn): tách phần **nhận input**; lệnh gameplay khi tap hợp lệ ở lại PlayerController. Cờ `_inputEnabled` / `_lockedForTimeUp` giữ nguyên (PlayerInputGate → bước 5). `BoosterManager.Instance` giữ nguyên, chỉ chuyển chỗ.

## 1. Mục đích

PlayerController không còn ôm LeanTouch / raycast / hover; input nằm ở một class C# thuần.

## 2. Hiện trạng

- PlayerController: `OnEnable/OnDisable` subscribe LeanTouch; `HandleFingerDown/Tap/Up`; `IsDivineSwordMode`; `GetNodeAtScreenPos` (`_mainCamera`, `nodeLayerMask`); `BeginHover`/`ClearHover` (`_hoveredNode`, `_hoveredPathIsValid`); `CanRetapCurrentNode`; `ConfirmTapAndClearHover`.
- `PlayerMovementController` gọi `player.ClearHoverFromMovement()` (4 chỗ); `ForceStop` gọi `ClearHover()`.
- `IsInputEnabled` không ai dùng ngoài.

## 3. Hướng phụ thuộc đích

```
LeanTouch ──► PlayerTapInput ──► PlayerController.HandleNodeTapped(node) ──► Movement / InteractionHandler
                  │  └─► đọc: player.CurrentNode, IsInputEnabled, IsTimeUpLocked, StateMachine (Idle)
                  ├─► NodeEffectController (hover / invalid / confirm effect)
                  ├─► MapController.Current (HasValidPath)
                  └─► BoosterManager.Instance (Divine Sword — giữ như cũ)
```

## 4. Thiết kế

File mới `Gameplay/Player/PlayerTapInput.cs`:

```csharp
public sealed class PlayerTapInput
{
    public PlayerTapInput(PlayerController player, UnityEngine.Camera camera, LayerMask nodeLayerMask, NodeEffectController nodeEffects);
    public void Enable();     // LeanTouch += 3 handler
    public void Disable();    // LeanTouch -= 3 handler
    public void ClearHover();
    public void ShowInvalidTap(MapNode node);    // effect invalid + ClearHover
    public void ConfirmTap(MapNode node);        // effect confirm + PlayerTargetSelectedEvent + ClearHover
    public static bool CanRetapNode(MapNode node);
}
```

- Chuyển nguyên văn: 3 handler, `IsDivineSwordMode`, `GetNodeAtScreenPos`, `BeginHover`, `ClearHover`, `CanRetapCurrentNode`, `ConfirmTapAndClearHover`. Điều kiện chặn đọc `!player.IsInputEnabled || player.IsTimeUpLocked`.
- Phần sau dòng `if (_hoveredNode == null) return;` của `HandleFingerTap`: TapInput giữ kiểm tra `isValid` (invalid → `ShowInvalidTap`), còn lại gọi `player.HandleNodeTapped(hoveredNode)`.
- `PlayerController`:
  - MỚI `internal void HandleNodeTapped(MapNode node)` = phần còn lại cũ: tap lại node hiện tại / `FindPath` (null → `_tapInput.ShowInvalidTap`) / `_tapInput.ConfirmTap` / bẫy cung / `StartNormalTapMovement`. Thứ tự gọi giữ y như cũ.
  - `Awake`: `_tapInput = new PlayerTapInput(this, Camera.main, nodeLayerMask, nodeEffectController)` (thay `_mainCamera`).
  - `OnEnable/OnDisable`: `_tapInput.Enable()/Disable()` (Disable vẫn `MovementModule?.CancelMovementPreview()`).
  - `ClearHoverFromMovement`, `ForceStop` → `_tapInput.ClearHover()`.
  - Xoá field `_mainCamera`, `_hoveredNode`, `_hoveredPathIsValid`, `IsDivineSwordMode` và các hàm đã chuyển. `IsInputEnabled` giữ (TapInput dùng).
- Field Inspector `nodeLayerMask`, `nodeEffectController` giữ trên PlayerController → **không đổi scene**.

## 5. Giữ nguyên hành vi — khác biệt có chủ đích

- Không đổi thứ tự kiểm tra / hiệu ứng / event.
- Lưu ý thứ tự khởi tạo: `OnEnable` chạy sau `Awake` trên cùng object → `_tapInput` đã có. Không có khác biệt có chủ đích.

## 6. Kiểm tra

- Compile + toàn bộ EditMode.
- Play test:
  1. Nhấn giữ node: hover xanh (đi được) / đỏ (không đi được); thả tay → hover tắt.
  2. Tap node hợp lệ → đi; tap node không có đường → hiệu ứng invalid.
  3. Tap lại node hiện tại có TeleportGate → teleport; node thường → không phản ứng.
  4. Cung + node có bẫy trên đường → đi tới chỗ bắn bẫy, bắn.
  5. Divine Sword: bật booster, hover/tap node quái → chém; thả tay → hover tắt.
  6. Chạm lên UI (nút booster, pause) không làm player đi; lúc Time Up / đang đánh không nhận tap.
