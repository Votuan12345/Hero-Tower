# Bước 6 — Gỡ RelicManager khỏi UI (A1 + B1 + C1)

Ngày 2026-11-16, branch `relic-system`. Sau chuỗi 5d (PlayerInputGate).

## 1. Mục đích

RelicManager (Gameplay) không còn biết UI: bỏ `using HeroTower.UI`, không gọi `UIManager`, không giữ class View. UI tự đăng ký presenter vào RelicManager.

## 2. Hiện trạng (vị trí → nguyên nhân → hậu quả)

| Vị trí | Phụ thuộc UI |
|---|---|
| `OpenChoosePopup:574-588`, `RerollFromPopupAsync:613`, `ClosePopupIfOpen:771-772` | `UIManager.Instance.ShowRelicChoosePopup / RelicChoosePopup.Refresh / HideRelicChoosePopup` |
| field `introView` (RelicIntroView, GameObject con của RelicManager trong `Main.unity`); `ShouldPlayIntro:64`, `PlayIntroAsync:67`, `IsIdleGateOpen:368` | Gameplay giữ View |
| `IsIdleGateOpen:369-370` | `UIManager.Instance.PhaseStartBanner.IsPlaying` |
| `BuildCardData` | `RelicCardData` khai báo trong `UI/Relic/RelicCard.cs` (namespace `HeroTower.UI`) |

Chỉ RelicManager dùng `UIManager.RelicChoosePopup`, `UIManager.PhaseStartBanner`, `ShowRelicChoosePopup`, `HideRelicChoosePopup` (grep toàn `Assets`, gồm scene/prefab).

## 3. Hướng phụ thuộc đích

```
UIManager ──(Awake: SetChoosePresenter)──► RelicManager ──► IRelicChoosePresenter (Gameplay/Relic)
RelicIntroView ──(OnEnable/OnDisable)────► RelicManager ──► IRelicIntroPresenter (Gameplay/Relic)
RelicManager ──► PlayerController.IsInputLocked(LevelFlow)
UI (RelicCard, RelicChoosePopup, CurrentRelicsPanel) ──► RelicCardData (HeroTower.Relic)
```

Mọi mũi tên một chiều UI → Gameplay.

## 4. Thiết kế

### 4.1 File mới (`Gameplay/Relic/`, namespace `HeroTower.Relic`)
```csharp
public readonly struct RelicCardData { ... }   // chuyển nguyên từ RelicCard.cs

public interface IRelicChoosePresenter
{
    bool Show(IReadOnlyList<RelicCardData> cards, RerollOption reroll, int coinCost, Action<int> onPick, Action onReroll);
    void Refresh(IReadOnlyList<RelicCardData> cards, RerollOption reroll);
    void Hide();
}

public interface IRelicIntroPresenter
{
    bool CanPlay { get; }
    UniTask PlayAsync(PlayerController player, CancellationToken token);
}
```
`RelicCard.cs` xoá khai báo struct (UI đã `using HeroTower.Relic`).

### 4.2 RelicManager
- Bỏ `using HeroTower.UI`, bỏ field `introView`.
- `_choosePresenter`, `_introPresenter` + `SetChoosePresenter / ClearChoosePresenter`, `SetIntroPresenter / ClearIntroPresenter` (Clear chỉ khi đúng instance).
- `ShouldPlayIntro`: `introView != null && introView.CanPlay` → `_introPresenter != null && _introPresenter.CanPlay`. `PlayIntroAsync` gọi `_introPresenter`.
- `IsIdleGateOpen`: bỏ 2 điều kiện `introView.IsPlaying` + `PhaseStartBanner.IsPlaying`, thêm `!currentPlayer.IsInputLocked(PlayerInputLock.LevelFlow)` (đặt cạnh `IsTimeUpLocked`).
- `OpenChoosePopup`: `_choosePresenter == null` → warning như cũ, return. Gọi `_choosePresenter.Show(...)`; trả `false` (popup chưa gán) → warning, return — **trước** khi đặt `_popupOpen` / khoá input / pause timer (giữ hành vi cũ: không popup thì không khoá).
- Reroll: `_choosePresenter?.Refresh(...)`. `ClosePopupIfOpen`: `_choosePresenter?.Hide()`.

### 4.3 PlayerController
- Thêm `public bool IsInputLocked(PlayerInputLock reason) => _inputGate.IsLocked(reason);`.

### 4.4 UI
- `UIManager` implement `IRelicChoosePresenter` (explicit, như `ILevelLoadingPresenter`): `Show` = thân `ShowRelicChoosePopup` cũ (gồm SFX), `Refresh` → `relicChoosePopup?.Refresh`, `Hide` = thân `HideRelicChoosePopup` cũ. Xoá 2 hàm public cũ + 2 property `RelicChoosePopup`, `PhaseStartBanner` (không còn ai dùng). `Awake` thêm `RelicManager.Instance?.SetChoosePresenter(this)`.
- `RelicIntroView` implement `IRelicIntroPresenter`; `OnEnable` → `RelicManager.Instance?.SetIntroPresenter(this)`, `OnDisable` → `ClearIntroPresenter(this)` (giữ code `OnDisable` hiện có). `IsPlaying` giữ nguyên (không ai đọc nữa — xoá nếu chỉ còn ghi).

### 4.5 Scene
Không sửa. Ref `introView` cũ trong YAML của RelicManager thành field thừa, Unity bỏ khi scene được lưu lần sau.

## 5. Hành vi

Giữ nguyên, trừ khác biệt **có chủ đích**:
1. Idle queue relic (Debt trừ ở Idle, mở popup, Last Resort) không chạy trong lúc chuyển level/phase và camera intro — trước đây có thể chạy trong camera intro (lúc đó intro view / banner chưa chạy). `LevelIntroFlow` đã gọi `RunIdleQueue` sau banner (level relic luôn multi-phase → luôn có banner), nên hàng đợi vẫn được chạy.
2. Nhánh tutorial: `LevelFlow` nhả trước Gameplay/Booster tutorial (sau banner) → idle gate mở từ đó, như cũ (trước đó banner đã xong).

## 6. Kiểm tra

- Compile + toàn bộ EditMode.
- Play test level multi-phase:
  - Vào level phase 1: Relic Intro (ngôi sao bay lên tab) + banner chạy đúng; Restart / Skip intro vẫn chạy Relic Intro.
  - Đầy Energy → popup chọn relic mở sau khi số Power chạy xong; chọn card; reroll bằng coin / ads (nút mở khoá lại); chọn card trừ Power (trình tự loss).
  - Debt Forbidden trừ ở Idle; Last Resort (kiếm đỏ).
  - Sang phase 2/3: không có popup / trừ Power giữa lúc fade, banner; sau banner hàng đợi chạy tiếp nếu đủ điều kiện.
  - Restart / Home khi popup đang mở → popup đóng, level sau bình thường.
  - Level 1 phase: không Relic Intro, không popup.
