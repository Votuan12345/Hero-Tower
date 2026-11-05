# GameManager 3b — Cắt chiều Gameplay → UI — Design

Ngày: 2026-11-04 · Branch: `relic-system` · Cách A (đã chọn): Gameplay phát event; việc phải `await` UI đi qua interface nhỏ do Gameplay định nghĩa, UI tự đăng ký. Quy tắc: `hero-tower-architecture-rules`; chỉ comment chỗ phức tạp.

## Phạm vi — 2 đợt

| Đợt | Nội dung | File |
|---|---|---|
| **3b-1** (spec này, chi tiết) | Nhóm 1 màn kết quả + Nhóm 2 fade/Home/loading — **chỉ GameManager** | GameManager, UIManager, FadeUI, GameEvents, file mới |
| **3b-2** (spec riêng sau) | Nhóm 3 khoá HUD/booster (`SetGameplayHudInputEnabled`, `SetBoosterBarInteractable`, `SetInteractableSword/GodBlessingBooster`, `SetIntroMode`, `ResetHiddenWhenLoadLevel`) — **mọi file Gameplay cùng lúc** | GameManager, 7 tutorial, RelicManager, LevelIntroFlow, LevelTransitionFlow, PlayerInteractionHandler, InGameUI |

Lý do chia: nhóm 3 phải đổi một lần cho mọi file để không có 2 kiểu cùng ghi trạng thái HUD. Sau 3b-1, GameManager chỉ còn lời gọi UI thuộc nhóm 3.

Ngoài phạm vi 3b: fade/loading trong `LevelTransitionFlow` / `LevelIntroFlow` (xử lý khi làm 3c/3d, dùng lại `IScreenFader`).

## 3b-1 — Hiện trạng

- Kết quả: `ShowWinPopup`, `ShowLosePopup`, `ShowTreasurePopup` (GameManager tự mở popup + truyền callback); chuỗi sau Win (`HandleWinPopupShown/Closed`, `ShowPendingOfferAfterWinAsync`, `IsRatePopupDue`, `CancelPendingPopupsAfterWin`, `offerPopupDelayAfterWinShown`) quyết định Offer/Rate/Treasure — đây là luồng meta/monetization của UI.
- Fade: `GoHomeFlowAsync`, `ExecuteReviveAsync`, `ExecuteReviveFromTimeoutAsync` await `UIManager.FadeUI`.
- `ShowHome()`; `HideLoadingLevel()` ×2 (nhánh huỷ load level / load phase).

## Hướng phụ thuộc đích

```
GameManager ──raise──▶ LevelWonEvent / LevelLostEvent / HomeEnteredEvent / LevelLoadCanceledEvent
LevelResultPresenter (UI) ──subscribe──▶ LevelWon/LevelLost ──buttons──▶ GameManager.NextLevel / RestartLevel / Revive
UIManager ──subscribe──▶ HomeEnteredEvent (ShowHome), LevelLoadCanceledEvent (HideLoadingLevel)
GameManager ──await──▶ IScreenFader ◀──implements── FadeUI ; UIManager đăng ký fadeUI vào GameManager
```

## Thiết kế

### Event mới — `Gameplay/GameEvents.cs`
- `LevelWonEvent { int NextLevelId; int CoinEarned; bool HasTreasure; }` — raise trong `WinFlowAsync` đúng chỗ đang gọi `ShowWinPopup` (sau `ShowAdsInter("Win_Level")`). Raise xong GameManager đặt `_pendingTreasure = false` (quyền Treasure chuyển cho lượt hiển thị này).
- `LevelLostEvent { bool CanRevive; }` — raise ở 2 chỗ đang gọi `ShowLosePopup` (LoseFlowAsync, time-up flow).
- `HomeEnteredEvent` (rỗng) — thay `UIManager.ShowHome()` trong GoHome.
- `LevelLoadCanceledEvent` (rỗng) — thay 2 `HideLoadingLevel()` ở nhánh huỷ.
- Giữ nguyên `LevelCompleteEvent`, `LevelFailedEvent`, `LevelTimeExpiredEvent` (ý nghĩa khác).

### `IScreenFader` — `Gameplay/Level/IScreenFader.cs`
`UniTask FadeInAsync(float duration, float delay);` `UniTask FadeOutAsync(float duration, float delay);`
- `FadeUI` implement tường minh, chuyển tiếp sang hàm sẵn có.
- `UIManager.Awake` → `GameManager.Instance?.SetScreenFader(fadeUI)` (đăng ký từ UIManager vì FadeUI có thể đang tắt).
- GameManager: `SetScreenFader(IScreenFader)`, field `_screenFader`; không có fader → bỏ qua fade (flow vẫn chạy).

### GameManager API cho UI gọi ngược
- `public void Revive()` — chọn `ExecuteReviveFromTimeoutAsync` hoặc `ExecuteReviveAsync` theo `_currentLoseReason` (logic đang nằm trong `ShowLosePopup`).
- `NextLevel()`, `RestartLevel()` giữ nguyên.
- Xoá: `ShowWinPopup`, `ShowLosePopup`, `ShowTreasurePopup`, `HandleWinPopupClosed/Shown`, `CancelPendingPopupsAfterWin`, `ShowPendingOfferAfterWinAsync`, `IsRatePopupDue`, `offerPopupDelayAfterWinShown`, `_pendingPopupsAfterWinCts`. `CoinEarned` (200) giữ ở GameManager, gửi qua event.

### `LevelResultPresenter` — `UI/LevelResultPresenter.cs` (MonoBehaviour, gắn trên GameObject UIManager)
- `[SerializeField] float offerPopupDelayAfterWinShown` (copy giá trị hiện tại từ GameManager trong scene).
- OnEnable/OnDisable subscribe `LevelWonEvent`, `LevelLostEvent`, `LevelStartedEvent`, `HomeEnteredEvent` (2 cái sau chỉ để huỷ offer/rate đang chờ).
- Won → `UIManager.ShowWinPopup(WinData{LevelId=NextLevelId, CoinEarned}, onClosed, onShown, onMultiplyClicked: CancelPending)`:
  - onShown → hẹn Offer/Rate (logic chuyển nguyên từ GameManager, `ignoreTimeScale`).
  - onClosed → huỷ hẹn; `HasTreasure` → `ShowTreasurePopup(onClosed: GameManager.NextLevel)`, ngược lại `GameManager.NextLevel()`.
- Lost → `UIManager.ShowLosePopup(onRestart: RestartLevel, onRevive: GameManager.Revive, canRevive)`.
- Dùng `UIManager` trên cùng GameObject (`GetComponent`), không gọi `UIManager.Instance`.

### UIManager
- Subscribe `HomeEnteredEvent` → `ShowHome()`, `LevelLoadCanceledEvent` → `HideLoadingLevel()` (OnEnable/OnDisable).
- Awake đăng ký fader như trên.

### Scene
Thêm `LevelResultPresenter` vào GameObject `UIManager` (Main.unity) + copy `offerPopupDelayAfterWinShown` — qua Unity CLI **trước** khi xoá field trên GameManager. User Save scene.

## Giữ nguyên hành vi
Thứ tự Win: player.Win → delay `winPopupDelay` → Inter → popup; Offer ưu tiên hơn Rate, Rate bị chen thì dời sang level sau; x2 Ads huỷ hẹn; Treasure sau Win; Revive theo lý do thua; GoHome fade 0.3 s / delay 0.12; Revive fade 0.3 / 0.18.

Khác nhỏ có chủ đích: hẹn Offer/Rate trước đây link với flow token của GameManager; giờ huỷ khi Win popup đóng, bấm x2, `LevelStartedEvent` hoặc `HomeEnteredEvent` — mọi đường rời màn Win đều đi qua Win popup đóng nên tương đương.

## Kiểm tra
- Unity CLI compile + EditMode all pass; grep GameManager: chỉ còn `UIManager` ở lời gọi nhóm 3.
- Play: Win → popup, (Offer hoặc Rate đúng lượt), đóng → level sau; đủ key → Treasure → level sau; x2 Ads không bật Offer; thua do enemy/bẫy → Lose → Revive bình thường; hết giờ → Lose → Revive từ timeout; Home từ InGame có fade, về Home đúng; Restart giữa load không kẹt màn loading.
