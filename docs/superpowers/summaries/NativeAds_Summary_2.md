# Native Ads — Summary 2 (2026-10-23, tổng kết chat + việc phải làm lại cho Normal / TapJoy)

Nhánh `relic-system`. Chưa commit (user tự commit). Chi tiết từng dòng đã sửa: `NativeAds_Summary_1.md` (mục 2.5–2.7). **Đọc file này trước.**

## 0. ĐÃ ĐỔI HỆ THỐNG QUẢNG CÁO (quan trọng cho các chat sau)

User đã viết lại hệ thống ads (thay đổi chưa commit, không phải mình làm):

| Trước (commit `537c3633`, `8defbf25`) | Bây giờ |
|---|---|
| AOA Native (`NativeAppOpenObject/Bridge`), fallback MAX | AOA = Google Mobile Ads `AppOpenAd` (`adAppOpenId`) |
| Inter Native (`NativeInterstitialObject/Bridge`) | Inter MAX + fallback Inter Native qua plugin CSCMobi `InterNativeAd` (`Assets/CSCMobiPlugin/NativeAd/`, `adInterId`). User đang comment MAX trong `ShowInterside` để test Native |
| Native Banner (`NativeBannerObject/Bridge/Position`) | Banner MAX (`bannerAdUnitId`, BottomCenter, adaptive) |
| — | MREC MAX (`mrecAdUnitId`), hiện ở màn Loading level (`LoadingLevelTween`) |
| EndCard Native (`AdsEndCardFlow`, `[EndCard]`) | **Đã comment toàn bộ** (trong `ManagerAds` và `AdsEndCardFlow.cs`) |
| AppsFlyer (`AppsFlyerManager.cs`) → `AdsSegmentService.OnConversionData` → `LevelSetService` | **Đã xoá AppsFlyerManager.** Có file mới `AdjustManager.cs` (chưa track), chỉ log attribution/campaign. `OnConversionData` bị comment hết bên trong |

Các file Native cũ đã bị xoá: `NativeAppOpenBridge/Object`, `NativeBannerBridge/Object/Position`, `NativeInterstitialBridge/Object`.

## 1. Mình đã làm trong chat này

1. **So sánh** ManagerAds với `NativeAdSampleController` (demo) và `InterNativeAdBase` (bản dùng thật của plugin).
2. **Inter Native:** preload, load lại sau khi đóng hoặc show lỗi, retry 2^n giây (tối đa 64 giây), nghe cả `OnCloseClick` và `Closed` (chỉ xử lý một lần), `isAdsShowing`, ẩn/hiện banner, revenue qua `SendRevenueAdmob(adValue, "native_inter")`. `CanShowInter()` = MAX ready hoặc Native ready.
3. **AOA:** `isAdsShowing` khi show/đóng/lỗi, `_appOpenClosedAt` (chặn AOA hiện 2 lần), retry khi load lỗi, cờ `_appOpenLoading` (không load chồng), revenue `ad_format = "app_open"`.
4. **MAX Inter / Rewarded Hidden:** thêm lại `isAdsShowing = false` (bị mất cùng code EndCard), Inter thêm `ShowBanner()`.
5. **MREC:** bỏ comment `InitializeMRecAds()`; sửa vị trí (MAX đã tính toạ độ từ safe area, code cộng inset 2 lần → MREC tụt xuống bằng chiều cao notch). Giờ căn giữa, mép dưới cách đáy safe area 100 dp. Retry khi load lỗi: Destroy rồi tạo lại sau 2^n giây (tối đa 3 lần), giữ trạng thái hiện/ẩn (`_mrecShowing`). `LoadingLevelTween` dùng `ManagerAds.ins?.`. Demo vị trí: `docs/superpowers/testing/Mrec_Position_Demo.html`.
6. **Banner không hiện:** banner chỉ được tạo sau khi MAX init xong, và sau đó code luôn `HideBannerMax()`, `LoadAds()` sau CMP cũng Hide → `ShowBanner` ở `GameManager.Start` bị mất. Sửa: `_bannerCreated` + `_bannerWanted` + `ApplyBannerState()`.
7. **User chốt về `isAdsShowing`:** biến này để các ad toàn màn (AOA / Inter / Reward) không đè nhau; **banner không phụ thuộc biến này** → đã bỏ kiểm tra `isAdsShowing` khỏi banner.
8. Bạn có lần lưu đè từ IDE làm mất phần sửa vị trí MREC; mình đã áp lại. Trước khi sửa tiếp: reload `ManagerAds.cs` trong IDE.

Compile sạch (`unity recompile` 0 lỗi). **Chưa test trên thiết bị.**

## 2. Việc cần làm ở các chat sau: sửa lại logic ads Normal / TapJoy

Logic chia Normal / TapJoy (TapJoyLevelSet_Summary_1..6, spec `2026-10-09-tapjoy-segmentation-v4-design.md`) **không còn chạy đủ** sau khi đổi hệ thống ads:

| # | Luật cũ | Hiện trạng | Cần làm |
|---|---|---|---|
| 1 | **Xác định TapJoy**: campaign AppsFlyer chứa `"TJ"` → khoá TapJoy, còn lại → Normal (`LevelSetService.NotifyAttributionSuccess/Failed`) | AppsFlyer đã xoá, `OnConversionData` comment hết → **level set không bao giờ khoá**, mọi user ở Normal tạm (Unresolved) | Nối `AdjustManager.AttributionChangedCallback` (campaign Adjust) vào `AdsSegmentService` / `LevelSetService` (lưu campaign, `Campaign_Name` cắt 36 ký tự, refetch RC, khoá level set). Hỏi MKT: tên campaign TJ trên Adjust có còn chứa `TJ` không, organic trả gì |
| 2 | AOA lần mở đầu: Normal bỏ, TapJoy hiện (`AdsScenario.SkipAppOpenOnFirstOpen`) | User bỏ gate → **lần mở đầu luôn bỏ AOA** (cả TapJoy) | Hỏi user có giữ luật cũ không |
| 3 | `ads_enabled=false` tắt AOA (`AdsSegmentService.CanShowAppOpen`) | User bỏ gate trong `ShowAppOpen` | Hỏi user / MKT |
| 4 | MREC theo `CanShowBanner` (ads_enabled) | User đổi thành `IsRemoveAds` | Hỏi có cần gate `ads_enabled` lại không |
| 5 | EndCard Native chỉ cho TapJoy (`AdsScenario.AllowsEndCard`, `AdsEndCardFlow`) | Comment toàn bộ; các class Native cũ mà EndCard dùng (`NativeInterstitialObject`) đã bị xoá | Hỏi có làm lại EndCard bằng plugin CSCMobi không |
| 6 | Inter: Normal win/lose + Home/Replay, chặn L1; TapJoy win/lose + Backup (node tap) khi `ads_backup_inter_enabled` (`AllowsInterAtLevel`, `AllowsBackupInter`, `AllowsInterOnHomeReplay`) | `AllowsInterAtLevel` / `AllowsBackupInter` vẫn dùng trong `GameManager`; `AllowsInterOnHomeReplay` không còn chỗ nào gọi | Kiểm tra lại luồng Home/Replay của Normal |
| 7 | `Inter_Rewarded_Cooldown_Bonus`: Normal = RC, TapJoy = 0 (`AdsCounDownManager:275`) | Vẫn còn | Giữ |
| 8 | Offers (IAP L5 / VideoMeter L3) theo scenario (`AdsOfferManager`) | Vẫn còn | Giữ, test lại |
| 9 | Inter MAX → Native: nhớ mở lại khối MAX trong `ShowInterside` trước khi build | Đang comment để test | Mở lại |

**Chưa làm, đang chờ user:** thêm `if (isAdsShowing) return;` vào `ShowInterside` và `ShowRewarded` (Rewarded gọi `callback(false)` trước khi return) để Inter/Reward không đè lên AOA.

## 3. Trước khi build store

- Scene `Loading.unity` đang dùng **ID test**: AOA `ca-app-pub-3940256099942544/1033173712`, Inter Native `.../2247696110` → đổi lại ID thật. Unit Inter Native thật phải là loại **Native Advanced**.
- Mở lại MAX trong `ShowInterside`.
- Test trên Android: checklist mục 3 trong `NativeAds_Summary_1.md` (Inter Native, AOA, Banner hiện khi vào game, MREC trên máy có notch).

## 4. Bước tiếp theo

Chat mới về ads: đọc file này → `NativeAds_Summary_1.md` → `TapJoyLevelSet_Summary_6.md` (luật Normal/TapJoy cũ). Bắt đầu từ mục 2 (#1 là quan trọng nhất: chưa có nguồn xác định TapJoy), hỏi user từng điểm trước khi code.
