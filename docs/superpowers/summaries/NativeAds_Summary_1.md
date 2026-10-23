# Native Ads — Summary 1 (2026-10-23, Inter Native + AOA trong ManagerAds)

Nhánh `relic-system`. Chưa commit (user tự commit). Chỉ sửa 1 file: `Assets/_Game/Ads/ManagerAds.cs` (code của user). Compile sạch (`unity recompile` 0 lỗi / 0 cảnh báo). **Chưa test trên thiết bị.**

## 0. Bối cảnh

- User đang viết lại `ManagerAds` (chưa commit): đã xoá các file `Native*Bridge/Object` cũ; Inter Native dùng plugin CSCMobi `InterNativeAd` (`Assets/CSCMobiPlugin/NativeAd/`), AOA dùng `AppOpenAd` của Google Mobile Ads (không phải native).
- `NativeAdSampleController` chỉ là demo bấm tay (Load → Show → Load lại). Bản tham chiếu để dùng thật là `InterNativeAdBase`.
- So sánh ban đầu: ManagerAds chép nguyên mode Full của Sample, nên thiếu preload, load lại sau khi đóng, retry, xử lý show lỗi, revenue, `isAdsShowing`, banner. Ngoài ra `CanShowInter()` vẫn hỏi MAX và bản sửa AOA hiện 2 lần (13/10) không còn chạy.

## 1. User chốt

| Câu hỏi | Trả lời |
|---|---|
| (a) Thứ tự Inter | MAX trước, Native fallback. User comment MAX chỉ để test Native |
| (b) Revenue Native | Gửi qua `SendRevenueAdmob(AdValue)` giống AOA |
| (c) `Time.timeScale = 0` khi show | Không cần |
| (d) Callback khi inter đóng | Không cần |

## 2. Đã sửa

### 2.1 Inter Native (khối mới "Inter Native (CSCMobi)", thay `AdMode` / `_currentMode` / các hàm log chép từ Sample)

- `InitBridges()` đăng ký: Loaded, FailedToLoad, FullScreenContentFailed, FullScreenContentClosed, **CloseClick**, Paid.
- `LoadInterNative()`:
  - `CancelInvoke` lần retry cũ, rồi bật cờ `_interNativeLoading` trước khi gọi `LoadAd(adInterId)`.
  - Được gọi ngay sau `NativeAdBridge.InitializeSdk()` trong callback `MobileAds.Initialize` (preload).
- `CanShowInterNative()` = `_inter != null && _inter.IsReady()` (tránh lỗi null khi GMA chưa init).
- `ShowInterNative()`: `_interNativeShowing = true`, `isAdsShowing = true`, `HideBanner()`, `ShowAd()`, log Firebase `SHOW_INTER_NATIVE`.
- Load lỗi: thử lại sau 2^n giây (n tối đa 6, tức 64 giây). Load thành công: reset bộ đếm.
- Show lỗi, Closed hoặc CloseClick đều đi vào `FinishInterNative()`:
  - trả `isAdsShowing` về false, load lại ad, `ShowBanner()`;
  - Closed và CloseClick có thể bắn cả hai, nên chỉ xử lý lần đầu (dựa vào cờ `_interNativeShowing`);
  - lý do nghe cả CloseClick: plugin destroy ad khi người chơi bấm close và có thể không bắn Closed.
- `OnInterNativePaid`: đổi sang `AdValue { Value, CurrencyCode, Precision }` rồi gọi `SendRevenueAdmob`.

### 2.2 `ShowInterside` / `CanShowInter` (bản đầu của mình; user đã chỉnh lại để test, xem đầu mục 2.5)

- `ShowInterside`:
  - `!testInterNativeOnly` → thử MAX trước (`ShowInterstitialMax`, log `SHOW_INTER`); MAX chưa sẵn sàng thì `LoadInterstitialMax()`.
  - Sau đó Native sẵn sàng thì `ShowInterNative()`.
  - Native chưa sẵn sàng thì chỉ load khi không có request đang chạy hoặc đang chờ retry (trường hợp ad cũ hết hạn mà không có callback).
- `CanShowInter()` = `AdsSegmentService.CanShowInter && ((!testInterNativeOnly && MAX ready) || Native ready)`. Trước đây chỉ hỏi MAX, nên `AdsCounDownManager` đếm là đã show inter dù Native chưa có.
- Field mới **`testInterNativeOnly`** (Inspector, mặc định false) thay cho việc comment code MAX. **Tắt trước khi build store.**
- Giá trị mặc định của `adInterId`: App ID `~3347511713` → unit Native test `/2247696110`. Scene `Loading.unity` vẫn giữ ID thật `ca-app-pub-9900730300733887/7874763690`.

### 2.3 AOA (GMA `AppOpenAd`)

- `ShowAppOpen`: `isAdsShowing = true` và `HideBanner()` trước `appOpenAd.Show()`.
- Closed và FullScreenContentFailed: `isAdsShowing = false`, `_appOpenClosedAt = Time.realtimeSinceStartup`. Đoạn chặn Foreground trong 2 giây sau khi AOA đóng (tag `[AdsSegment]`) chạy lại được.
- Load lỗi: `Invoke(ReLoadOpenAds, 2^min(6, count+1))`, vẫn giới hạn 11 lần như cũ.
- Load thành công: `countLoadOpenAds = 0`.
- Đầu `LoadAppOpenAd()`: `CancelInvoke(ReLoadOpenAds)` để các lần retry không chồng lên nhau.

### 2.4 Lỗi có sẵn, sửa kèm

- `OnInterstitialHiddenEvent` (MAX): thêm `isAdsShowing = false` và `ShowBanner()`.
- `OnRewardedAdHiddenEvent`: thêm `isAdsShowing = false`.
- Nguyên nhân: dòng gốc bị comment chung với code `[EndCard]`, nên sau lần MAX đầu tiên `isAdsShowing` kẹt ở true và AOA bị chặn suốt phiên chơi.

## 2.5 Danh sách dòng đã sửa trong `ManagerAds.cs` (cập nhật lại 2026-10-23, theo file hiện tại)

**Sau đó user tự chỉnh để test (mình giữ nguyên, không đổi lại):**
- Xoá field `testInterNativeOnly`.
- `ShowInterside` comment lại khối MAX (chỉ còn `LoadInterstitialMax()`), chỉ show Native.
- `CanShowInter()` = `CanShowInter && (MAX ready || Native ready)`.
- Thêm `Debug.LogError("Show AppOpen")` trong `ShowAppOpen`.

| Dòng | Hàm / vị trí | Loại | Sửa gì |
|---|---|---|---|
| 36 | field `adInterId` | Sửa | Mặc định `~3347511713` (App ID) → `/2247696110` (unit Native test). Scene vẫn dùng ID thật |
| 109 | `InitLoadAds` (callback `MobileAds.Initialize`) | Thêm | `LoadInterNative();` ngay sau `NativeAdBridge.InitializeSdk()` để preload |
| 143–226 | khối "Inter Native (CSCMobi)" | Thay | Xoá `enum AdMode`, `_currentMode`, `OnStartLoad/OnLoaded/OnLoadFailed/OnClosed` (chép từ Sample). Thay bằng các mục bên dưới |
| 146–148 | field | Thêm | `retryAttemptInterNative`, `_interNativeShowing`, `_interNativeLoading` |
| 150–159 | `InitBridges()` | Viết lại | Đăng ký Loaded, FailedToLoad, FullScreenContentFailed, FullScreenContentClosed, `OnCloseClickEvent`, Paid |
| 161–167 | `LoadInterNative()` | Thêm | `CancelInvoke` retry cũ → kiểm null / ID rỗng → `_interNativeLoading = true` → `LoadAd(adInterId)` |
| 169 | `CanShowInterNative()` | Thêm | `_inter != null && _inter.IsReady()` |
| 171–178 | `ShowInterNative()` | Thêm | `_interNativeShowing = true`, `isAdsShowing = true` (174), `HideBanner()`, `ShowAd()`, log `SHOW_INTER_NATIVE` |
| 180–184 | `OnInterNativeLoaded` | Thêm | Tắt cờ loading, reset retry |
| 186–194 | `OnInterNativeLoadFailed` | Thêm | Log, tắt cờ loading, retry sau 2^n giây (tối đa 64 giây) |
| 196–200 | `OnInterNativeShowFailed` | Thêm | Log rồi gọi `FinishInterNative()` |
| 203–207 | `OnInterNativeClosed` | Thêm | Chỉ xử lý khi `_interNativeShowing` (Closed và CloseClick không xử lý 2 lần) |
| 209–215 | `FinishInterNative()` | Thêm | `_interNativeShowing = false`, `isAdsShowing = false`, `LoadInterNative()`, `ShowBanner()` |
| 217–226 | `OnInterNativePaid` | Thêm | Tạo `AdValue` từ micros / currency / precision rồi gọi `SendRevenueAdmob` |
| 302, 305 | `OnInterstitialHiddenEvent` (MAX) | Thêm | `isAdsShowing = false;` và `ShowBanner();` |
| 365 | `OnRewardedAdHiddenEvent` | Thêm | `isAdsShowing = false;` |
| 513–520 | `ShowInterside` | Sửa | Native sẵn sàng → `ShowInterNative()`; chưa sẵn sàng thì `LoadInterNative()` chỉ khi không đang load / chờ retry (519–520). Bỏ `Debug.LogError` và `_inter.LoadAd` gọi thẳng |
| 523–524 | `CanShowInter()` | Sửa | Hỏi thêm `CanShowInterNative()` (user đã bỏ phần `testInterNativeOnly`) |
| 594 | `LoadAppOpenAd()` đầu hàm | Thêm | `CancelInvoke(nameof(ReLoadOpenAds));` |
| 617 | `LoadAppOpenAd()` nhánh load lỗi | Thêm | `Invoke(nameof(ReLoadOpenAds), 2^min(6, count+1))` |
| 624 | `LoadAppOpenAd()` nhánh load OK | Thêm | `countLoadOpenAds = 0;` |
| 670–671 | AOA `OnAdFullScreenContentClosed` | Thêm | `isAdsShowing = false;` + `_appOpenClosedAt = Time.realtimeSinceStartup;` |
| 680–681 | AOA `OnAdFullScreenContentFailed` | Thêm | như trên |
| 717–720 | `ShowAppOpen()` | Sửa | Thêm `isAdsShowing = true;`, `HideBanner()` trước `appOpenAd.Show()` |

Ghi chú (không phải mình sửa): trong `OnDestroy()` khối `CancelInvoke()` + gỡ `AppStateChanged` bị lặp 2 lần. Chạy vẫn không sao, có thể xoá bớt 1 khối.

## 2.6 MREC (MAX)

Demo vị trí: `docs/superpowers/testing/Mrec_Position_Demo.html` (đường "nếu sửa" màu xanh lá giờ chính là vị trí hiện tại).

Lần kiểm tra lại: phần sửa `LoadMRecAds` từng bị mất (file quay về code cũ, các phần khác vẫn còn). Mình đã áp lại.

| File : dòng | Sửa gì |
|---|---|
| `ManagerAds.cs:124` (`InitializeMAX`, callback `OnSdkInitializedEvent`) | Bỏ comment `InitializeMRecAds();`. Trước đó MREC không được tạo và không load |
| `ManagerAds.cs:828` (`OnMRecAdLoadedEvent`) | Thêm `countLoadMrecAd = 0;` |
| `ManagerAds.cs:831–839` (`OnMRecAdLoadFailedEvent`) | Retry: thay `LoadMRecAds()` (gọi `CreateMRec` chồng lên MREC cũ, có thể trùng) bằng `Invoke(nameof(ChangeMRrecPosition), 2^n giây)`, tức Destroy rồi tạo lại; vẫn tối đa 3 lần |
| `ManagerAds.cs:862–868` (`LoadMRecAds`) | Xoá `leftInsetDp` / `topInsetDp` và bỏ cộng chúng vào x / y (MAX đã tính từ góc trên-trái safe area). Giờ `x = (safeW − 300) / 2`, `y = safeH − 250 − 100` → mép dưới MREC cách đáy safe area đúng **100 dp** |
| `ManagerAds.cs:874–884` (`ChangeMRrecPosition`) | Thêm `CancelInvoke` retry đang chờ; sau khi tạo lại thì Show/Hide theo `_mrecShowing` để giữ đúng trạng thái trước đó |
| `ManagerAds.cs:886, 893, 900` | Field `_mrecShowing`; `ShowMRecAds()` đặt true (sau các điều kiện chặn), `HideMRecAds()` đặt false |
| `LoadingLevelTween.cs:23`, `:29` | `ManagerAds.ins.` → `ManagerAds.ins?.` cho Show/Hide MREC |

## 2.7 Lượt rà 3 (sau khi user sửa file lúc 14:55): Banner, AOA, MREC

**User đã tự đổi (mình giữ nguyên):**
- `ShowAppOpen` bỏ gate `AdsSegmentService.CanShowAppOpen` và `AdsScenario.SkipAppOpenOnFirstOpen` → lần mở đầu luôn bỏ AOA (cả TapJoy), `ads_enabled=false` không còn tắt AOA.
- `ShowMRecAds` đổi gate `CanShowBanner` → `IsRemoveAds`.
- `InitLoadAds` bỏ cờ `_appStateSubscribed`; `OnDestroy` hết bị lặp.
- Scene `Loading.unity` đang dùng **ID test** cho AOA (`.../1033173712`) và Inter Native (`.../2247696110`).

**Lỗi banner không hiện (đã sửa):** banner chỉ được tạo trong `InitEvents` (sau khi MAX init xong, bất đồng bộ), và ngay sau đó code gọi `HideBannerMax()`; `LoadAds()` (sau CMP) cũng gọi `HideBannerMax()`. Nơi duy nhất bật banner lúc vào game là `GameManager.Start`. Nếu `Start` chạy trước khi banner được tạo hoặc trước khi CMP xong, lệnh Show bị mất hoặc bị Hide đè → banner ẩn tới khi có ad toàn màn đóng.

| Dòng | Sửa gì |
|---|---|
| 132 (`LoadAds`) | `HideBannerMax()` → `ApplyBannerState()` |
| 424–425 (`InitEvents`) | `HideBannerMax()` → `_bannerCreated = true; ApplyBannerState();` |
| 448–472 | Thêm `_bannerCreated`, `_bannerWanted`, `ApplyBannerState()`. `ShowBanner` ghi nhớ `_bannerWanted = true`, gọi MAX khi banner đã tạo. `HideBanner` ghi nhớ false. User yêu cầu banner **không** phụ thuộc `isAdsShowing` (biến đó chỉ để các ad toàn màn không đè nhau) → đã bỏ kiểm tra `isAdsShowing` khỏi banner |

**AOA:**

| Dòng | Sửa gì |
|---|---|
| 601–625 | `_appOpenLoading`: không gửi request mới khi đang load. Trước đây `ShowAppOpen` gọi lúc ad chưa về sẽ gửi thêm request → 2 ad về, ad đầu bị bỏ mà không `Destroy` |
| 662, 219, 1012–1037 | `SendRevenueAdmob(adValue, adFormat)`: Firebase `ad_format` = `app_open` cho AOA, `native_inter` cho Inter Native (trước đây Inter Native cũng bị ghi là `app_open`) |

**MREC:** vị trí đúng (project không đổi resolution, `Screen.safeArea` và density cùng hệ pixel thật). Sửa: dòng 827 `InitializeMRecAds` không còn luôn Hide sau khi tạo, mà áp theo `_mrecShowing` (trước đây nếu Show được gọi trước khi MREC được tạo thì bị Hide đè và `_mrecShowing` bị reset).

## 3. Cần test trên Android

1. Lượt inter đầu tiên show được ngay, không còn mất một lượt để load.
2. Bấm close: có log load lại, lượt sau vẫn show được.
3. Bấm vào ad, ra trình duyệt rồi quay lại game: AOA không đè lên inter.
4. Logcat có `onAdPaid`, revenue lên Adjust và Firebase.
5. Khi mở lại MAX trong `ShowInterside`: MAX show trước; MAX chưa có thì Native thay.
7. MREC ở màn Loading level: căn giữa, cách đáy safe area 100 dp, không đè banner (thử máy có notch).
6. AOA: không hiện 2 lần khi đóng; sau Inter MAX hoặc Rewarded, AOA vẫn hiện được khi quay lại app.

## 4. Còn mở

- Xác nhận unit `.../7874763690` trên AdMob là loại **Native Advanced** (unit Interstitial sẽ báo "no fill").
- Chưa biết plugin có bắn `onAdFullScreenContentClosed` sau `onCloseClick` không. Code đã xử lý cả hai trường hợp, chỉ cần xem log để biết.
- Code `[EndCard]` trong ManagerAds vẫn đang comment (user tự quyết).
