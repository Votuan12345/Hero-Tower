# Bước 8 — Tap override cho Divine Sword (1c) + ItemAnalytics (2a)

Ngày 2026-11-17, nhánh `relic-system`. Nối tiếp bước 7b (user Play OK). Mục 3 (`BoosterTutorialManager` → `UIManager.Instance`) user chọn bỏ qua.

## 8a — `IPlayerTapOverride`

### Hiện trạng

`PlayerTapInput` gọi `BoosterManager.Instance` ở 4 chỗ:
- :28 `IsDivineSwordMode`;
- :90 `OnDivineSwordHover`;
- :117 `OnDivineSwordTap`;
- :140 `OnDivineSwordHoverEnd`.

`BoosterManager` đã giữ `[SerializeField] PlayerController player`, nên Player ↔ BoosterManager phụ thuộc vòng. `IsDivineSwordActive` được ghi ở 4 chỗ:
- bật: :285 `ActivateDivineSword`, :307 `RunRelicSwordAsync`;
- tắt: :517 `finally` của Execute, :551 `CancelDivineSword`.

### Hướng phụ thuộc đích

```
BoosterManager ──► PlayerController.SetTapOverride / ClearTapOverride
BoosterManager ──implements──► IPlayerTapOverride (HeroTower.Player)
PlayerTapInput ──► PlayerController.TapOverride   (không còn biết BoosterManager)
```

### Thiết kế

- File mới `Gameplay/Player/IPlayerTapOverride.cs`, namespace `HeroTower.Player`:
  ```csharp
  public interface IPlayerTapOverride
  {
      bool OnHover(MapNode node);
      void OnTap(MapNode node);
      void OnHoverEnd();
  }
  ```
- `PlayerController`:
  - `internal IPlayerTapOverride TapOverride { get; private set; }`;
  - `public void SetTapOverride(IPlayerTapOverride o)`;
  - `public void ClearTapOverride(IPlayerTapOverride o)`: chỉ xoá nếu đúng instance.
- `PlayerTapInput`:
  - `IsDivineSwordMode` thành `private IPlayerTapOverride Override => _player.TapOverride;`.
  - Kiểm `Override != null`.
  - Gọi `Override.OnHover / OnTap / OnHoverEnd`.
  - Bỏ `BoosterManager.Instance`.
- `BoosterManager`:
  - Implement `IPlayerTapOverride` **explicit**, mỗi hàm 1 dòng gọi sang `OnDivineSwordHover / OnDivineSwordTap / OnDivineSwordHoverEnd` (giữ API public cũ).
  - Thêm `private void SetDivineSwordActive(bool active)`: gán `IsDivineSwordActive`, rồi `player?.SetTapOverride(this)` hoặc `player?.ClearTapOverride(this)`.
  - Thay 4 chỗ gán `IsDivineSwordActive = …` bằng hàm này.
- `RelicManager:383` vẫn đọc `BoosterManager.Instance.IsDivineSwordActive`. Đây là Manager ↔ Manager, ngoài phạm vi.

### Giữ nguyên hành vi

- Override tồn tại đúng khi `IsDivineSwordActive == true`, vì cùng 4 điểm ghi. Nhánh TapInput chạy y như cũ.
- Các kiểm tra `if (!IsDivineSwordActive) return;` bên trong BoosterManager giữ nguyên.
- Không đổi scene/prefab. `player` đã được gán sẵn.

## 8b — `ItemAnalytics`

### Hiện trạng

`ItemCollectInteraction.LogItemCollect` (:254-274) gọi thẳng `FirebaseAnalytics.LogEvent("item_collect", …)`. Nó parse `displayName` bằng `Split(' ')` rồi lấy `parts[1]`:
- tên không có dấu cách → `IndexOutOfRangeException` giữa luồng nhặt item;
- `displayName` null → NRE.

Data hiện tại an toàn: Buff đều có tên dạng "Sword I", "Armor II"; chưa có asset Multiplier.

### Thiết kế

- File mới `Manager/ItemAnalytics.cs`. Là static class global, giống `LevelAnalytics`; đặt file riêng, không đụng file của chat khác:
  - `public static bool TryParse(string displayName, out string itemName, out string itemType, out int itemTier)`:
    - Hàm thuần.
    - null/rỗng → `false`.
    - Thiếu phần cấp hoặc số La Mã lạ → `itemTier = 0`.
    - `itemName` / `itemType` tính như cũ.
  - `public static void LogItemCollect(ItemDataSO itemData)`: `TryParse` OK thì `FirebaseAnalytics.LogEvent("item_collect", …)`, cùng tên event và tham số như cũ.
- `ItemCollectInteraction`:
  - :77 gọi `ItemAnalytics.LogItemCollect(itemData)`.
  - Xoá hàm `LogItemCollect` và `using Firebase.Analytics` (nếu không còn dùng).
- Test `ToolEditor/Editor/Tests/Data/ItemAnalyticsTests.cs`, namespace `HeroTower.Tests.Analytics`:

  | Input | itemName | itemType | itemTier |
  |---|---|---|---|
  | `"Sword II"` | `sword_ii` | `sword` | 2 |
  | `"Armor V"` | `armor_v` | `armor` | 5 |
  | `"Boom"` | `boom` | `boom` | 0 |
  | `"Sword X"` | `sword_x` | `sword` | 0 |

  `null` / `""` → `TryParse` trả `false`.

### Khác biệt nhỏ có chủ đích

- Tên thiếu dấu cách: trước ném exception, nay log với `item_tier = 0`.
- Tên null/rỗng: trước NRE, nay bỏ qua không log.
- Data hiện tại không có trường hợp nào kể trên, nên event Firebase giữ nguyên.

## Kiểm tra

- Compile, rồi chạy toàn bộ EditMode. Kỳ vọng 754 + 6 test mới, 5 fail GraphToMap có sẵn.
- Grep: `Gameplay/` không còn `BoosterManager.Instance`, không còn `FirebaseAnalytics`.
- Play test:
  1. Divine Sword: bật booster → kéo hover quái (kiếm bay tới) / hover chỗ không hợp lệ (kiếm về) → thả tay → tap quái → chém; huỷ giữa chừng.
  2. Last Resort (kiếm đỏ relic): chọn mục tiêu như cũ.
  3. Sau khi kiếm xong/huỷ: tap node đi bình thường.
  4. Nhặt item Buff (Sword/Bow/Armor): chơi bình thường. Nếu có DebugView Firebase thì thấy `item_collect` đúng tham số.

## File dự kiến

- Mới: `Gameplay/Player/IPlayerTapOverride.cs`, `Manager/ItemAnalytics.cs`, `ToolEditor/Editor/Tests/Data/ItemAnalyticsTests.cs` (+ `.meta` do Unity tạo).
- Sửa: `Gameplay/Player/PlayerController.cs`, `Gameplay/Player/PlayerTapInput.cs`, `Manager/BoosterManager.cs`, `Gameplay/Player/Interaction/ItemCollectInteraction.cs`.
