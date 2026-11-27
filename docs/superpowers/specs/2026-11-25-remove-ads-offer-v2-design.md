# Remove Ads Offer V2 — điều kiện mới + Remote Config

Ngày 2026-11-25, nhánh `relic-system`. Nguyên tắc: `C:\Users\VoTuan\.claude\principles\code-architecture-principles.md`.

## 1. Mục đích

Remote Config bật/tắt kịch bản mới cho popup gói Remove Ads:
- `false` (mặc định): giữ nguyên kịch bản cũ.
- `true`: dùng kịch bản mới bên dưới.

Popup VideoMeter không đổi.

## 2. Hiện trạng

- `AdsCountDownManager.ShowInterAds` chiếu inter, đếm inter trong ngày (`RegisterInterstitialShownToday`), rồi gọi `AdsOfferManager.NotifyInterstitialShownCount`.
- `AdsOfferRule.ShouldOfferRemoveAds`: level ≥ 5, inter trong ngày ≥ 2, hôm nay chưa hiện → đặt pending.
- `LevelResultPresenter` hiện popup pending, đè lên Win popup.
- Chưa có bộ đếm session, chưa có hook "inter đã đóng" dùng được (`ManagerAds.OnInterstitialClosed` không ai gán).

## 3. Kịch bản mới (Remote = true)

**Mở khoá** — điều kiện nào xảy ra trước thì hiện trước, sau đó bỏ các điều kiện còn lại:

| # | Điều kiện | Hiện ở đâu |
|---|---|---|
| A | Đã thắng level 5 (`CurrentLevelId ≥ 5`), rồi về Home bằng nút Home trong màn chơi (`HomeEnteredEvent`) | Home |
| B | Inter thứ 2 (**mọi** placement: Win/Lose/GoHome/Replay) **trong cùng 1 lần vào game** chiếu xong (sau khi đóng, gồm cả EndCard) | Ngay sau inter |
| C | Mở game lần thứ 2 (cold start, đếm từ bản update này) | Home lúc vào game |

**Sau khi mở khoá:** mỗi lần về Home hoặc mở game đều hiện popup ở Home, không giới hạn số lần.

**Luôn chặn khi:** đã mua Remove Ads, hoặc `isMarketing`.

**AOA:** không chờ (user chốt). AOA toàn màn hình đè lên popup; tắt AOA thì popup vẫn ở đó.

**Không mở chồng:** popup đang mở thì yêu cầu hiện thêm bị bỏ qua (vd. inter GoHome → popup, rồi vào Home).

**Remote = true thì tắt luật Remove Ads cũ:** không còn popup Remove Ads đè lên Win popup. VideoMeter vẫn chạy như cũ.

## 4. Hướng phụ thuộc

```
UIManager (View) ──nghe──▶ RemoveAdsOfferRequestedEvent ◀──phát── AdsOfferManager (điều phối)
AdsOfferManager ──▶ RemoveAdsOfferV2Rule (C# thuần) / DataManager (save) / AdsSegmentService (Remote)
AdsCountDownManager ──▶ AdsOfferManager (báo inter cuối màn đã đóng)
```

Logic không gọi UI; UI chỉ nghe event.

## 5. Thiết kế

| Lớp | Thay đổi |
|---|---|
| `AdsSegmentConfig` | Key `remove_ads_offer_v2_enabled` (bool, default false) + QA overlay toggle |
| `PlayerData` (Save) | Field mới `sessionCount`, `removeAdsOfferUnlocked` (thiếu trong save cũ → 0/false). Hàm `RegisterSession()`, `UnlockRemoveAdsOffer()`. Chỉ getter public |
| `DataManager` | Hàm bọc + save |
| `RemoveAdsOfferV2Rule` (mới, C# thuần) | `ShouldShowOnHome(unlocked, completedLevel, isSessionStart, sessionCount, enteredFromLevel)` và `ShouldShowAfterInter(unlocked, endLevelInterThisSession)` → EditMode test |
| `AdsCountDownManager` | Nhớ flow hiện tại là inter. Khi `NotifyAdFinished` của flow inter → `AdsOfferManager.NotifyInterstitialFinished()` (tag `// [RemoveAdsV2]`) |
| `AdsOfferManager` | Đếm session lúc khởi động. Đếm inter trong session (runtime). Nghe `HomeEnteredEvent` + Home lúc vào game. Quyết định qua Rule → mở khoá (lần đầu) → phát `RemoveAdsOfferRequestedEvent`. V2 bật thì bỏ qua `ShouldOfferRemoveAds` cũ |
| `ManagerAds` | Không sửa |
| `GameEvents` | `RemoveAdsOfferRequestedEvent` |
| `UIManager` | Nghe event → `ShowAdsOfferPopup(AdsOfferType.RemoveAds)` |

## 6. Giữ nguyên hành vi

- Remote = false: chạy y như hiện tại.
- Khác biệt có chủ đích khi Remote = true: popup Remove Ads không còn đè lên Win popup; chỉ hiện ở Home hoặc ngay sau inter cuối màn thứ 2.

## 7. Kiểm tra

- EditMode: `RemoveAdsOfferV2RuleTests` (A/B/C, chỉ điều kiện đầu tiên mở khoá, sau mở khoá luôn hiện ở Home, RemoveAds chặn) + test parse Remote key. Chạy toàn bộ EditMode.
- Play test checklist ở cuối việc code.
