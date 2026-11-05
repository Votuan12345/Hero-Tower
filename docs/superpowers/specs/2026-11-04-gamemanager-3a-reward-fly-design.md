# GameManager 3a — Dọn code chết + tách Reward Fly sang UI — Design

Ngày: 2026-11-04 · Branch: `relic-system` · Kích thước: nhỏ. Thuộc chuỗi refactor bước 3 (GameManager), cách A (Gameplay phát event / gọi interface nhỏ do Gameplay định nghĩa; UI tự phản ứng). Quy tắc: `hero-tower-architecture-rules`.

## Mục đích

1. Xoá thành viên không ai dùng trong GameManager.
2. Phần **bay coin/key về HUD** (View thuần: RewardCollector, CurrencyDisplay, KeyDisplay, SFX) đang nằm trong GameManager và lẫn với **logic cộng data** (AddCurrency, AddKeyCollected, CheckAllKeysCollected). Tách: Gameplay cộng data; UI chỉ diễn hoạt.

## Hiện trạng

- `GameManager.PlayCoinRewardFlyAsync / PlayKeyRewardFlyAsync(amount, worldPos, ct)`: vừa `DataManager.AddCurrency/AddKeyCollected` + `CheckAllKeysCollected`, vừa điều khiển RewardCollector / CurrencyDisplay / KeyDisplay / AudioManager. Được await từ `PlayerInteractionHandler` (Reward Room) và `PlayerEndRoomState` (End Room).
- Field Inspector trên GameManager: `rewardCollector`, `coinRewardPrefab`, `keyRewardPrefab`.
- Code chết (đã grep toàn `Assets`, gồm `_Game/Ads` và YAML UnityEvent): `OnRevive`, `GetMapType`, `ContinueMovementAfterReviveAsync`, `SnapCameraToPlayer`, `CanRevive`, `CurrentConfigLevelId` (property), `GetUnlockedItemsAtLevel` + biến `unlockedItems` trong `ShowTreasurePopup`.
- **Giữ** `LogRewardedAdCompleteForLevel` — `ManagerAds.cs:495` đang gọi.

## Hướng phụ thuộc đích

```
PlayerInteractionHandler / PlayerEndRoomState ──await──▶ GameManager.GrantCoinRewardAsync / GrantKeyRewardAsync
GameManager ──cộng data──▶ DataManager ;  GameManager ──await──▶ IRewardFlyPresenter (Gameplay định nghĩa)
RewardFlyPresenter (UI) ──implements──▶ IRewardFlyPresenter ;  ──register OnEnable / unregister OnDisable──▶ GameManager
```

## Thiết kế

### `IRewardFlyPresenter` — `Gameplay/Level/IRewardFlyPresenter.cs`, namespace `HeroTower.Level`
```csharp
UniTask PlayCoinFlyAsync(int startValue, int amount, Vector3 worldPosition, CancellationToken ct);
UniTask PlayKeyFlyAsync(int startValue, int amount, Vector3 worldPosition, CancellationToken ct);
```
Hợp đồng: phần đồng bộ (trước `await` đầu tiên) phải đưa display vào chế độ manual với `startValue`, để việc cộng data ngay sau đó không làm số trên HUD nhảy trước khi coin bay tới.

### GameManager
- Thay 2 hàm cũ bằng `GrantCoinRewardAsync(int amount, Vector3 worldPosition, CancellationToken ct)` và `GrantKeyRewardAsync(...)`:
  1. `amount <= 0` → return.
  2. Ghi `startValue`; nếu có presenter → `var fly = presenter.PlayXFlyAsync(startValue, amount, pos, ct)` (bắt đầu, chưa await).
  3. Cộng data (`AddCurrency` / `AddKeyCollected` + `CheckAllKeysCollected`).
  4. `await fly` (nếu có).
  Không có presenter → chỉ cộng data (giống fallback cũ).
- `public void SetRewardFlyPresenter(IRewardFlyPresenter presenter)` / `ClearRewardFlyPresenter(IRewardFlyPresenter presenter)` (chỉ clear nếu đúng instance).
- Xoá field `rewardCollector`, `coinRewardPrefab`, `keyRewardPrefab`, `WorldToUiPosition`, `_mainCamera` (chỉ dùng cho fly — kiểm tra lại khi code).
- Xoá code chết liệt kê ở trên.

### `RewardFlyPresenter` — `UI/RewardFlyPresenter.cs`, namespace `HeroTower.UI`, MonoBehaviour
- `[SerializeField]` `rewardCollector`, `coinRewardPrefab`, `keyRewardPrefab`, `currencyDisplay`, `keyDisplay`.
- Logic diễn hoạt chuyển nguyên từ GameManager (manual update, running total, SFX `sfxCoinAppear/sfxCoinFly`, key `ShowAsync` + `HideAfterDelayAsync`, `WorldToScreenPoint` qua `Camera.main` cache).
- OnEnable → `GameManager.Instance?.SetRewardFlyPresenter(this)`; OnDisable → `Clear…(this)`.
- Thiếu tham chiếu nào → coi như không có fly cho loại đó (return completed), không lỗi.

### Scene
- Thêm `RewardFlyPresenter` vào GameObject `UIManager` trong `Main.unity`; gán 5 tham chiếu (3 cái lấy từ giá trị cũ trên GameManager, `currencyDisplay` = `UIManager.CurrencyDisplay`, `keyDisplay` = `InGameUI.RewardKeyDisplay`). Làm qua Unity CLI trên Editor đang mở, user Save scene. *(Lưu ý: xoá 3 field trên GameManager trước khi copy sẽ mất giá trị → copy trước, xoá field sau.)*

### Callers
- `PlayerInteractionHandler` (2 chỗ), `PlayerEndRoomState` (2 chỗ) → đổi tên gọi sang `GrantCoinRewardAsync / GrantKeyRewardAsync`.

## Không làm
Không đổi thứ tự key→coin, không đổi điều kiện Treasure, không đụng popup/HUD/fade (3b), không cắt `GameManager.Instance` ở caller (3d).

## Kiểm tra
- EditMode test GameManager-independent: không có (logic diễn hoạt là View). Thêm test cho thứ tự hợp đồng bằng presenter giả? — Không: GameManager là MonoBehaviour singleton, test sẽ nặng; kiểm bằng Play.
- Unity CLI compile + toàn bộ EditMode pass; grep không còn `PlayCoinRewardFlyAsync|PlayKeyRewardFlyAsync|rewardCollector` trong GameManager.
- Play: Reward Room có coin/key → coin bay, số HUD tăng dần theo từng coin (không nhảy trước); đủ 3 key → Treasure sau Win; End Room tương tự; thiếu presenter (disable component) → vẫn cộng đúng, không lỗi.
