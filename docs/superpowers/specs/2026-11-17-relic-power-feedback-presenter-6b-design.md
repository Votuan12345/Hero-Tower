# Bước 6b — RelicPowerFeedback thành presenter tự đăng ký (Phương án A)

Ngày 2026-11-17, nhánh `relic-system`. Nối tiếp bước 6 (`2026-11-16-relic-ui-decouple-6-design.md`) và ArchitectureRefactor_Summary_5 §4.

## Mục đích

RelicManager không còn giữ class View cụ thể `RelicPowerFeedback`. View này dùng `HeroTower.UI.DamagePopupView`. Cách làm giống `IRelicIntroPresenter` / `IRelicChoosePresenter`. View hết dùng `GameManager.Instance`. Không đổi hành vi.

## Hiện trạng

- `Manager/RelicPowerFeedback.cs`: MonoBehaviour, namespace global, gắn **cùng GameObject** với RelicManager trong `Main.unity` (đã đọc YAML: GO 350060048).
  - `PlayPlayerLossAsync(amount, ct)` tự lấy player qua `GameManager.Instance.Player`.
  - `PlayEnemyLossAsync(enemy, amount, ct)`.
- `RelicManager`:
  - `[SerializeField] RelicPowerFeedback feedback` + property public `Feedback` (fallback `GetComponent`). Không file nào khác dùng `Feedback`.
  - 3 chỗ gọi:
    - `ApplyIdleSettledAsync` :415 — `await PlayPlayerLossAsync`;
    - `RunAcquireLossSequenceAsync` :466-488 — `WhenAll` player + quái;
    - Last Resort :566 — `.Forget()`.
  - Thiếu feedback → bỏ qua hiển thị.

## Hướng phụ thuộc đích

```
RelicPowerFeedback (HeroTower.UI) ──► RelicManager.Set/ClearPowerFeedbackPresenter
RelicPowerFeedback ──implements──► IRelicPowerFeedbackPresenter (HeroTower.Relic)
RelicManager ──► IRelicPowerFeedbackPresenter   (không biết View, không biết HeroTower.UI)
```

## Thiết kế

**`Gameplay/Relic/RelicPresenters.cs`**: thêm
```csharp
public interface IRelicPowerFeedbackPresenter
{
    UniTask PlayPlayerLossAsync(PlayerController player, int amount, CancellationToken ct);
    UniTask PlayEnemyLossAsync(EnemyEntity enemy, int amount, CancellationToken ct);
}
```
Thêm `using HeroTower.Entities;`.

**`RelicManager`**
- Xoá `[SerializeField] RelicPowerFeedback feedback` (kèm Tooltip) và property `Feedback`.
- Thêm field `private IRelicPowerFeedbackPresenter _powerFeedbackPresenter;`.
- Thêm `SetPowerFeedbackPresenter(p)` và `ClearPowerFeedbackPresenter(p)`; Clear chỉ xoá khi đúng instance. Viết giống cặp Intro/Choose.
- 3 chỗ gọi đổi `Feedback` → `_powerFeedbackPresenter`, truyền `currentPlayer` vào `PlayPlayerLossAsync`.

**`RelicPowerFeedback`**
- Chuyển bằng `AssetDatabase.MoveAsset` sang `UI/Relic/RelicPowerFeedback.cs`. GUID giữ nguyên, scene không phải sửa.
- Đặt namespace `HeroTower.UI`, như các view trong `UI/Relic/`. Scene tham chiếu script theo GUID, nên đổi namespace không làm mất component.
- Implement `IRelicPowerFeedbackPresenter`.
- `PlayPlayerLossAsync(PlayerController player, int amount, CancellationToken ct)`: dùng `player` truyền vào, bỏ `GameManager.Instance`.
- Tự đăng ký:
  - `Awake`: `_relicManager = GetComponent<RelicManager>()` (cùng GameObject; không dùng `.Instance`).
  - `OnEnable`: `_relicManager?.SetPowerFeedbackPresenter(this)`.
  - `OnDisable`: `_relicManager?.ClearPowerFeedbackPresenter(this)`.
  - Dùng Unity null check (`if (_relicManager != null)`).

## Giữ nguyên hành vi

- Cùng VFX, popup, thời lượng `effectDuration`, pool.
- Cùng player: `GameManager.Player` và `RelicManager.GetPlayer()` đều là player của scene.
- Không có presenter thì bỏ qua hiển thị, giống lúc thiếu component trước đây.
- Thứ tự Awake/OnEnable: Set chỉ gán field. RelicManager không reset field này ở Awake nên thứ tự component không ảnh hưởng.
- Field serialized `feedback` cũ còn trong YAML `Main.unity`: vô hại, Unity bỏ ở lần Save scene sau. Mình không tự Save scene.

## Kiểm tra

- Compile, rồi chạy toàn bộ EditMode. Kỳ vọng 755/760, 5 fail GraphToMap có sẵn.
- Grep:
  - `RelicManager` không còn `RelicPowerFeedback`, `Feedback`;
  - `RelicPowerFeedback` không còn `GameManager.Instance`;
  - không còn file nào ở `Manager/RelicPowerFeedback.cs`.
- Kiểm trong Editor (eval): component `RelicPowerFeedback` vẫn có trên GameObject của RelicManager trong `Main.unity`, không hiện "Missing script".
- Play test:
  1. Relic có Cost khi nhận (Sacrifice): player trừ Power có VFX debuff + "−số"; quái trong vòng sáng giảm Power có VFX + popup; khoá input tới khi xong.
  2. Debt Forbidden trừ ở Idle: VFX + popup player, khoá input tới khi xong.
  3. Last Resort: trừ Power có VFX/popup, kiếm đỏ chạy như cũ.
  4. Restart/Home giữa trình tự: không kẹt input.

## File dự kiến

- Sửa: `Gameplay/Relic/RelicPresenters.cs`, `Manager/RelicManager.cs`.
- Chuyển + sửa: `Manager/RelicPowerFeedback.cs` → `UI/Relic/RelicPowerFeedback.cs` (+ `.meta` đi kèm).
