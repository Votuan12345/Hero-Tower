# Bước 4a — PlayerController: dọn phụ thuộc + API trùng

Ngày 2026-11-10, branch `relic-system`. Thuộc bước 4 (phương án B: 4a dọn → 4b `PlayerAttackPipeline` → 4c `PlayerTapInput`).
**Không đụng khối tấn công** (dòng ~701–1131) — vùng đang có thay đổi bow/spine chưa commit; để 4b.

## 1. Mục đích

Bỏ phụ thuộc Gameplay → UI, bỏ side-effect ẩn trong getter, bỏ lời gọi singleton thừa và API trùng. Không tách class.

## 2. Hiện trạng (vị trí → nguyên nhân → hậu quả)

| # | Vị trí | Nguyên nhân | Hậu quả |
|---|---|---|---|
| 1 | `PlayerController.MovementModule` (getter) | Mỗi lần truy cập gọi `movement.Initialize(this)` → `ResolvePlayer` + `StopRunningSfx()` | Bất kỳ ai đọc `IsMovingAlongPath` / `PendingMoveDestination` / `PathVisualizer` / `FaceTarget`… lúc đang chạy đều tắt tiếng chạy. Hiện các chỗ đã gặp (TimeUp, PendingDamageQueue, ResumePendingMovement) đều pause/resume ngay sau nên chưa nghe ra lỗi, nhưng là bẫy cho code mới (vd. knockback / FaceTarget giữa đường). |
| 2 | `SetRelicIntroHidden` gọi `HeroTower.UI.EnergyRingView.SetIntroHidden` | Gameplay biết UI (RelicManager → Player → UI) | Vi phạm hướng phụ thuộc. |
| 3 | `ResetForNode` gọi `GameManager.Instance.CheckInteractableSwordBooster()` | Gọi tay thứ đã có event | `ChangeState(Idle, force)` → `EnterIdleCore` → `IdleStateEntered` → `GameManager.HandleIdleStateEntered` (cùng hàm). Mỗi lần vào level chạy 2 lần; Player phụ thuộc ngầm GameManager. (`ResetForNode` đã xoá `_pendingRangeAttackers` / `_rangeAttackHoldActive` trước `ChangeState` nên event chắc chắn phát.) |
| 4 | `IsLockedForTimeUp` + `IsTimeUpLocked` | 2 property cùng giá trị | `IsLockedForTimeUp` không ai dùng. |
| 5 | `ResolveDestinationInteraction(bool)`, `CalculateProjectedPower(...)` private | Wrapper 1 dòng gọi `_interactionHandler` | Chỉ thêm tầng chuyển tiếp. |

## 3. Hướng phụ thuộc đích

```
RelicManager ──► PlayerController ──(raise RelicIntroVisibilityChangedEvent)──► EventBus
RelicIntroView (UI) ──► PlayerController                                       ▲
EnergyRingView (UI) ─────────────────────────────── subscribe ─────────────────┘
PlayerIdleState ──► PlayerController.IdleStateEntered ──► GameManager (đã có, không đổi)
```
PlayerController không còn `using HeroTower.UI`, không còn gọi `GameManager.Instance`.

## 4. Thiết kế

1. **MovementModule** — chỉ Initialize 1 lần:
   ```csharp
   private bool _movementInitialized;
   private PlayerMovementController MovementModule
   {
       get
       {
           if (movement == null) movement = GetComponent<PlayerMovementController>();
           if (movement != null && !_movementInitialized)
           {
               movement.Initialize(this);
               _movementInitialized = true;
           }
           return movement;
       }
   }
   ```
   `Awake` vẫn `_ = MovementModule;` nên Initialize chạy ở Awake như cũ.
2. **Event** `RelicIntroVisibilityChangedEvent { public bool Hidden; }` trong `Gameplay/GameEvents.cs` (cạnh các event Relic).
   - `PlayerController.SetRelicIntroHidden(hidden)`: `powerDisplay?.SetRenderersVisible(!hidden)` + raise event. Xoá `_energyRing`, `_energyRingCached`.
   - `EnergyRingView`: subscribe/unsubscribe trong `OnEnable/OnDisable`, handler gọi logic `SetIntroHidden` cũ; `SetIntroHidden` chuyển thành private (không còn ai gọi từ ngoài).
   - Caller (`RelicManager` ×3, `RelicIntroView` ×2) giữ nguyên.
3. Xoá dòng `GameManager.Instance.CheckInteractableSwordBooster();` trong `ResetForNode`. **Giữ** method ở GameManager (LevelIntroFlow còn gọi 2 lần).
4. Xoá `IsLockedForTimeUp`.
5. Inline 2 wrapper private: chỗ gọi dùng thẳng `_interactionHandler.ResolveDestinationInteraction(...)` / `_interactionHandler.CalculateProjectedPower(...)`. Các hàm `internal ...FromMovement/FromState` giữ nguyên (xử lý ở 4c / bước 5).

## 5. Giữ nguyên hành vi — khác biệt có chủ đích

- `HandleIdleStateEntered` (refresh booster + `PlayerPendingDamageQueue.ProcessPendingAsync`) lúc vào level chạy **1 lần thay vì 2** (lần 2 trước đây gần như no-op: queue có cờ `_isProcessing`).
- Tiếng chạy không còn bị tắt khi có code chỉ *đọc* trạng thái movement.
- Rủi ro cần soi: nếu `EnergyRingView` bị **tắt GameObject** lúc raise event thì sẽ lỡ trạng thái (trước đây gọi trực tiếp nên vẫn nhận). Hiện view ẩn bằng renderer, GO luôn bật → không ảnh hưởng.

## 6. Kiểm tra

- Compile + toàn bộ EditMode (Unity CLI).
- Play test:
  1. Vào level mới: nút booster Divine Sword sáng/tắt đúng như trước.
  2. Chạy dài qua nhiều node: tiếng chạy liên tục, tắt khi dừng; bị bắn (RangeEnemy) giữa đường → tiếng chạy dừng/chạy lại như cũ.
  3. Time Up khi đang chạy → dừng, tiếng chạy tắt; revive → đi tiếp, tiếng chạy có lại.
  4. Level có Relic Intro (≥ 2 phase): lúc ngôi sao bay, Power + vòng Energy ẩn; xong intro hiện lại. Vào phase 2/3: vòng Energy hiện bình thường.
  5. Level < 2 phase: vòng Energy vẫn ẩn.
