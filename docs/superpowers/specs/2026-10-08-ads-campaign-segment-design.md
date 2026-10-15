# Ads Campaign Segment (TapJoy) — Design Spec

- **Ngày:** 2026-10-08 · **Branch:** `Dev_TapJoy` · **Trạng thái:** Approved; Rev 3 (2026-10-08): key interval theo doc + Backup Ads
- **Nguồn:** `Unity_Ads_Segment_Campaign_Remote_Config.docx` (MKT, v1.0) + các quyết định chốt trong brainstorming.

## 1. Mục tiêu

MKT điều khiển việc hiện Ads theo campaign cài đặt mà **không cần ra bản build mới**:

```
Install → AppsFlyer campaign → Firebase User Property "Campaign_Name"
       → Remote Config condition (vd. Campaign_Name contains "TJ") → Ads config → ManagerAds thực thi
```

Client **không tự đoán segment**: chỉ đọc config và thực thi. Không có campaign / fetch lỗi → dùng config an toàn.

**Thành công khi:**
- User có campaign khớp condition bật ads → thấy AOA/Banner/Inter theo config (chậm nhất từ lần mở thứ 2; thường ngay session đầu sau fetch lại).
- User organic / không khớp → theo default trên Console (MKT dự định: tắt AOA/Banner/Inter).
- Offline, Firebase lỗi, giá trị sai kiểu → game không crash, dùng config đã lưu hoặc default.

## 2. Quyết định đã chốt

| # | Quyết định |
|---|---|
| D1 | Default trong Unity (`SetDefaultsAsync`) theo doc: ads **tắt**, rewarded **bật**. Hành vi thật do Console quyết định (Default value + Conditions, do MKT cấu hình). |
| D2 | `ads_enabled = false` → tắt **App Open (AOA)**, **Banner** (MAX + native + MREC), **Interstitial** (MAX + native). |
| D3 | `ads_interstitial_enabled` là key con: Inter chỉ hiện khi `ads_enabled && ads_interstitial_enabled`. AOA/Banner chỉ phụ thuộc `ads_enabled`. |
| D4 | `ads_rewarded_enabled` (yêu cầu GD), độc lập với `ads_enabled`. `false` → `ShowRewarded` trả `callback(false)` (giống lúc ads chưa load), không ẩn nút. |
| D5 | Thời gian (Rev 2, theo doc): khoảng cách giữa 2 inter dùng key mới `ads_interstitial_interval_sec` (thay `Time_Show_Ads`; bản build cũ trên store vẫn đọc `Time_Show_Ads` → MKT không xoá key cũ). `firstOpenTime` chuyển sang `ads_start_delay_sec`. `ManagerAds.firstOpenTime/timeShowAds/GetTimeShowAds` đã comment; `AdDisplayScheduler.cs` đã xoá (code cũ thừa). |
| D6 | Thời điểm (phương án a): fetch lúc mở game như hiện tại; khi AppsFlyer trả campaign lần đầu → lưu local + set property + **fetch lại bỏ cache**. Lần mở sau set property từ local **trước** khi fetch. |
| D7 | Mọi lần fetch dùng `FetchAsync(TimeSpan.Zero)` (bỏ cache 12h mặc định của `FetchAndActivateAsync()` hiện tại). |
| D8 | Campaign: chỉ lấy khi `af_status = "Non-organic"` và `campaign` hợp lệ; organic → không set property. **Giữ cố định campaign đầu tiên** (yêu cầu MKT): đã lưu thì không bao giờ ghi đè. Chỉ 1 giá trị (không tách Install_/Latest_). |
| D9 | Lưu **config của lần fetch gần nhất** vào PlayerPrefs; giây 0 của mỗi lần mở game dùng config đã lưu (để AOA ở LoadingScene và thời gian chờ inter đầu đúng segment trước khi Firebase sẵn sàng). |
| D10 | Ưu tiên giữ nguyên: `IsRemoveAds` và `isMarketing` chặn trước; segment là lớp chặn thêm. Bản build `isMarketing` vẫn nhận rewarded miễn phí như cũ. |
| D11 | Vẫn preload đủ mọi loại ads như hiện tại; chỉ chặn lúc **show** (để ads bật giữa session sau fetch lại có sẵn quảng cáo). |
| D12 | `ManagerAds.cs` và `AppsFlyerManager.cs` **không phải code của user** → logic nằm ở file mới; 2 file này chỉ thêm móc nối tối thiểu, mỗi chỗ đánh dấu `// [AdsSegment]` và liệt kê khi báo cáo. `AdsCountDownManager.cs` là code của user, sửa bình thường. |

## 3. Remote Config keys

| Key | Kiểu | Default Unity | Dùng cho |
|---|---|---|---|
| `ads_enabled` | bool | `false` | Công tắc tổng AOA + Banner + Inter |
| `ads_interstitial_enabled` | bool | `false` | Inter (cần cả `ads_enabled`) |
| `ads_rewarded_enabled` | bool | `true` | Rewarded |
| `ads_start_delay_sec` | int | `90` | Thời gian chờ inter đầu tiên (thay `firstOpenTime`) |
| `ads_interstitial_interval_sec` | int | `45` | Khoảng cách giữa 2 inter (thay `Time_Show_Ads`) |
| `ads_backup_inter_enabled` | bool | `false` | Backup Ads (Rev 3): `true` → bắn **thêm** inter khi chạm node hợp lệ (inter end level win/lose vẫn giữ, dùng chung thời gian chờ) (không tính node có item Reward ads, chạm sai, chạm Divine Sword); vẫn theo thời gian chờ + gate segment; có đếm cho IAP/Video Meter |

Các key cũ `Inter_Rewarded_Cooldown_Bonus`, `Inter_Skip_After_Rewarded_At_EndGame`, `rocket_native_config` giữ nguyên, `ManagerAds` vẫn tự đọc như hiện tại.

**User Property:** `Campaign_Name` (giá trị = `campaign` của AppsFlyer, đã `Trim()`).

## 4. Kiến trúc

### 4.1 File mới `Assets/_Game/Ads/AdsSegmentService.cs`

Static class (không cần GameObject), global namespace giống các file trong `Ads/`.

- **`AdsSegmentConfig`** (`[Serializable]`, lưu được bằng `JsonUtility`): `AdsEnabled`, `InterstitialEnabled`, `RewardedEnabled`, `StartDelaySec`, `InterstitialIntervalSec`.
  - `static AdsSegmentConfig Default` — giá trị cột "Default Unity" ở §3.
  - `static AdsSegmentConfig Parse(Func<string, string> getRaw)` — **C# thuần**: nhận hàm trả chuỗi thô theo key; tự `TryParse`; lỗi/thiếu → default của key đó (+ `LogWarning`). Không bao giờ throw.
- **Trạng thái:** `Current` (config đang dùng), `SavedCampaign` (PlayerPrefs `AdsSegment_Campaign`).
  - Lần truy cập đầu: `Current` = PlayerPrefs `AdsSegment_Config` (JSON) nếu có và hợp lệ, ngược lại `Default`.
- **Query:**
  - `CanShowAppOpen` = `CanShowBanner` = `Current.AdsEnabled`
  - `CanShowInter` = `Current.AdsEnabled && Current.InterstitialEnabled`
  - `CanShowRewarded` = `Current.RewardedEnabled`
- **`event Action ConfigChanged`** — raise trên main thread sau mỗi lần fetch thành công làm `Current` thay đổi.
- **`Task FetchAndActivateAsync()`** — gọi bởi `ManagerAds.InitRemoteConfig` khi Firebase sẵn sàng:
  1. `SetDefaultsAsync` (5 key ở §3).
  2. Nếu có `SavedCampaign` → `FirebaseAnalytics.SetUserProperty("Campaign_Name", SavedCampaign)`.
  3. `FetchAsync(TimeSpan.Zero)` → `ActivateAsync()`.
  4. Đọc 5 key → `Current`, lưu `AdsSegment_Config`, raise `ConfigChanged`.
  5. Nếu trong lúc đang fetch có campaign mới (cờ `_refetchPending`) → fetch lại ngay sau khi xong.
  - Trả về `Task` để `ContinueWithOnMainThread` cũ trong `ManagerAds` vẫn chạy (cooldown bonus, native config…). Lỗi fetch → task faulted như hành vi cũ; `Current` giữ nguyên.
- **`void OnConversionData(string json)`** — gọi bởi `AppsFlyerManager.onConversionDataSuccess`:
  - Parse bằng `AppsFlyer.CallbackStringToDictionary` (try/catch → log, bỏ qua).
  - `TryExtractCampaign(dict, out campaign)` (**C# thuần**): `af_status == "Non-organic"` (không phân biệt hoa thường) và `campaign` sau `Trim()` không rỗng và không thuộc `none / organic / unknown / null`.
  - Đã có `SavedCampaign` → bỏ qua (D8).
  - Lưu `SavedCampaign`; nếu Firebase đã sẵn sàng → set property + fetch lại (hoặc đánh dấu `_refetchPending` nếu đang fetch); nếu chưa → chỉ lưu, bước 2 của `FetchAndActivateAsync` sẽ set.

### 4.2 Luồng thời gian

```
Giây 0    Current = config đã lưu (hoặc Default)
          → LoadingScene.ShowAppOpen, AdsCountDownManager.Start (thời gian chờ inter đầu) dùng Current

Firebase OK (ManagerAds.InitFbase → InitRemoteConfig)
          → AdsSegmentService.FetchAndActivateAsync(): defaults → property (nếu có) → fetch(0) → activate → Current → ConfigChanged
          → (code cũ) đọc cooldown bonus, native config

AppsFlyer onConversionDataSuccess (≈ giây 3–8)
          → campaign hợp lệ & chưa lưu → lưu → property → fetch lại → Current → ConfigChanged
```

### 4.3 Thay đổi trong `ManagerAds.cs` (code không phải của user — mỗi chỗ `// [AdsSegment]`)

| # | Vị trí | Thay đổi |
|---|---|---|
| M1 | `InitRemoteConfig` | `FirebaseRemoteConfig.DefaultInstance.FetchAndActivateAsync()` → `AdsSegmentService.FetchAndActivateAsync()` (1 dòng). Phần `ContinueWithOnMainThread` giữ nguyên. |
| M2 | `ShowAppOpen` | `if (!AdsSegmentService.CanShowAppOpen) return;` đặt **sau** khối `isFirstOpen` (cờ lần mở đầu vẫn được tiêu thụ như cũ). |
| M3 | `ShowAppOpenAdMax` | Chặn giống M2 (sau `isMarketing`). |
| M4 | `ShowBanner` | `if (!AdsSegmentService.CanShowBanner) return;` sau `isMarketing` (chặn cả các lần banner tự hiện lại sau khi đóng inter/rewarded/AOA). |
| M5 | `ShowMRecAds` | Chặn bằng `CanShowBanner`. |
| M6 | `CanShowInter()` | `=> AdsSegmentService.CanShowInter && (NativeInterReady() \|\| CanShowInterstitialMax())` — để `AdsCountDownManager` không đếm "inter đã show hôm nay" khi inter bị tắt. |
| M7 | `ShowInterside` | `if (!AdsSegmentService.CanShowInter) return;` sau `isMarketing`. |
| M8 | `ShowRewarded` | Sau khối `isMarketing`: `if (!AdsSegmentService.CanShowRewarded) { callback?.Invoke(false); return; }`. |
| M9 | `Awake` / `OnDestroy` + hàm mới `OnAdsSegmentConfigChanged` | Subscribe/unsubscribe `ConfigChanged`. Handler: `!CanShowBanner` → `HideBanner()`; `CanShowBanner && !isAdsShowing && scene != LoadingScene` → `ShowBanner()`. (`isAdsShowing` = đang chiếu inter/rewarded.) |

### 4.4 Thay đổi trong `AppsFlyerManager.cs` (code không phải của user — `// [AdsSegment]`)

| # | Vị trí | Thay đổi |
|---|---|---|
| A1 | `onConversionDataSuccess` | Thêm `AdsSegmentService.OnConversionData(conversionData);`. Log cũ giữ nguyên. |

### 4.5 Thay đổi trong `AdsCountDownManager.cs` (code của user)

- `StartCooldown`: `_remainingTime = isFirstOpenTime ? AdsSegmentService.Current.StartDelaySec : AdsSegmentService.Current.InterstitialIntervalSec;` thay cho `ManagerAds.ins.firstOpenTime / timeShowAds`.
- `ManagerAds.timeShowAds` / `firstOpenTime` không xoá (`AdDisplayScheduler` vẫn đọc `timeShowAds`).

## 5. Xử lý lỗi

| Tình huống | Hành vi |
|---|---|
| Key sai kiểu (vd. `"abc"` cho bool) | Dùng default của key đó + `LogWarning`. Bool nhận `true/false/1/0` (không phân biệt hoa thường). |
| `ads_start_delay_sec < 0` | Default 90. |
| `ads_interstitial_interval_sec <= 0` | 45. |
| Fetch lỗi / offline | `Current` giữ nguyên (đã lưu hoặc Default), không raise `ConfigChanged`, log. |
| Firebase dependency lỗi | `Current` = đã lưu hoặc Default; game chạy bình thường. |
| AppsFlyer JSON hỏng | try/catch, log, bỏ qua. |
| Campaign organic / rỗng / `none` / `unknown` / `null` | Bỏ qua, không lưu, không set property. |
| PlayerPrefs `AdsSegment_Config` hỏng | Dùng Default. |

## 6. Test

**EditMode (C# thuần, NUnit, đặt trong `Assets/_Game/Scripts/ToolEditor/Editor/Tests/AdsSegment/`):**
- `AdsSegmentConfig.Parse`: đủ key hợp lệ; thiếu key → default; bool sai kiểu → default; `"1"/"0"/"TRUE"`; số âm / 0 → default.
- `TryExtractCampaign`: Non-organic + campaign hợp lệ → true; Organic → false; campaign rỗng / `"None"` / `"organic"` → false; có khoảng trắng → trim.
- Query: các tổ hợp `AdsEnabled × InterstitialEnabled`; `RewardedEnabled` độc lập với `AdsEnabled`.
- Quy tắc giữ campaign đầu (nếu tách được thành hàm thuần nhận `saved` hiện tại).

**Trên thiết bị (user / QA, theo doc §10):**
1. Cài mới từ campaign chứa `TJ` → property `Campaign_Name` đúng (DebugView), `ads_enabled = true`.
2. Campaign chứa `NOADS` → không AOA / Banner / Inter; Rewarded vẫn chạy.
3. Organic → theo default Console.
4. Mở lại lần 2 (offline) → dùng config đã lưu, không crash.
5. Remote Config trả sai kiểu → fallback hợp lệ.
6. Nhiều condition cùng khớp → đúng priority trên Console (MKT cấu hình).
7. Ads bật giữa session sau fetch lại → banner hiện, không chen lúc đang chiếu inter/rewarded.
8. Android và iOS riêng (thời điểm callback AppsFlyer khác nhau).

## 7. Ngoài phạm vi

- Không preload có chọn lọc theo format (D11).
- Không ẩn/làm mờ nút rewarded khi `ads_rewarded_enabled = false` (D4).
- Không tách Install/Latest campaign (D8).
- Không đổi `AdDisplayScheduler`.
- Cấu hình Console (Conditions, Default values, priority) do MKT làm theo doc §6.

## 8. Việc MKT / user cần làm trên Firebase Console

- Tạo User Property `Campaign_Name` trong Analytics (Custom definitions) để dùng được trong Condition.
- Tạo 4 key mới (`ads_enabled`, `ads_interstitial_enabled`, `ads_rewarded_enabled`, `ads_start_delay_sec`) + Default value + Conditions theo doc §6.
- **Lưu ý build cũ trên store** không đọc các key mới → không bị ảnh hưởng.
