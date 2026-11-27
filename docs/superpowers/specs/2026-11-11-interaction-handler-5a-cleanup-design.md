# Bước 5a — PlayerInteractionHandler: dọn trước khi tách

Ngày 2026-11-11, branch `relic-system` (gốc `4f76b7e9`). Bước 5 = 5a dọn → 5b tách theo luồng → 5c `CombatHitFeel` → 5d `PlayerInputGate`.

## 1. Mục đích

Gom đoạn "kết thúc flow → về Idle" lặp lại và gom chỗ đọc relic, để 5b chuyển code sang class mới gọn hơn. Không đổi hành vi.

## 2. Hiện trạng

- Đoạn giống hệt nhau ở 5 `finally` (lever `ActivateLeverAsync`, bắn bẫy `FireBowAtTrapAsync`, `CollectRewardRoomAsync`, `CollectRewardRoomAmbushAsync`, `CollectRewardedAdItemAsync`):
  ```csharp
  if (!_player.StateMachine.IsState<PlayerDeadState>())
  {
      _player.SetInputEnabled(true);
      _player.StateMachine.ChangeState(_player.StateMachine.IdleState);
      _player.RefreshReachableGroundRings();
  }
  ```
  (bắn bẫy có thêm `PlayIdle()` đứng trước.)
- Các biến thể **khác thứ tự / thiếu bước** (giữ nguyên ở 5a, xử lý ở 5d): `CollectItemsAsync` finally (không bật input), 3 nhánh "node rỗng" (`CollectItems`, `CollectRewardRoom`, `CollectLever`), case `Empty` và `EnterPhaseExit` (bật input **sau** `ChangeState`), teleport (không đổi state).
- `RelicManager.Instance` truyền vào `InteractionResolver` 5 lần (kiểu tham số là `IRelicModifierView`); 1 lần gọi `PreviewRewardRoomPower` (không có trong interface).
- `using HeroTower.UI;` nghi không còn dùng.

## 3. Thiết kế

1. Helper private trong handler:
   ```csharp
   private void ReturnToIdleIfAlive()
   {
       if (_player.StateMachine.IsState<PlayerDeadState>()) return;
       _player.SetInputEnabled(true);
       _player.StateMachine.ChangeState(_player.StateMachine.IdleState);
       _player.RefreshReachableGroundRings();
   }
   ```
   Thay 5 chỗ trên. Bắn bẫy: `if (!dead) _player.SpineAnimator.PlayIdle();` rồi `ReturnToIdleIfAlive();`.
2. `private static IRelicModifierView Relics => RelicManager.Instance;` — 5 chỗ `InteractionResolver.Resolve/ResolveItem(..., RelicManager.Instance)` → `Relics`. `PreviewRewardRoomPower` giữ `RelicManager.Instance`.
3. Bỏ `using HeroTower.UI;` nếu compile được.

## 4. Giữ nguyên hành vi

Không có khác biệt. Thứ tự lệnh trong 5 chỗ giữ y hệt.

## 5. Kiểm tra

- Compile + toàn bộ EditMode.
- Play test nhanh: kéo lever (có / không camera pan), bắn bẫy bằng cung, mở RewardRoom thường + ambush (thắng / thua), item cần xem quảng cáo (xem / bỏ qua) → mỗi lần xong player về Idle, bấm đi tiếp được.
