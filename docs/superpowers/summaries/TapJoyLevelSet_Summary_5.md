# TapJoy / Normal Segmentation — Summary 5 (Rule TJ trực tiếp, Native EndCard, sửa AOA show 2 lần)

Chat 2026-10-12 → 2026-10-13, nhánh `main`. Nối tiếp `TapJoyLevelSet_Summary_4.md` (công cụ QA + Debug Info).

**Trạng thái:**
- Phần 1 (rule TJ) + Phần 2 (EndCard) + công cụ QA của Summary 4: **đã commit** trong `537c3633` "Add EndNative ads, Add Google Update" (user commit 2026-10-12 18:08).
- Phần 3 (AOA show 2 lần): **chưa commit**, **chưa compile / chạy test** được (Unity MCP mất kết nối liên tục khi reload) — mở Unity kiểm tra Console.
- User tự đổi mặc định `ads_start_delay_sec` / `ads_interstitial_interval_sec` từ 90/120 → **45/45** (chưa commit) → `AdsSegmentConfigTests` đang assert 90/120 sẽ **fail** (dòng 18–19, 69–74), cần sửa số trong test (hoặc đổi test sang dùng `AdsSegmentConfig.DefaultStartDelaySec` / `DefaultIntervalSec`).
- Chưa test thiết bị cho cả 3 phần.

---

## 1. Phân nhóm user: bỏ RC `level_set`, dùng campaign AppsFlyer trực tiếp

Yêu cầu GD: không dùng Firebase condition để xác định nhóm nữa; AF trả attribution → đọc `campaign` → check rule → khoá MKT (TapJoy) / Normal.

**Đã chốt:**
- Rule: `campaign` **chứa `"TJ"`** (phân biệt hoa thường, giống condition Console) → **TapJoy**; campaign khác / Organic / rỗng → **Normal**.
- Rule check trên **giá trị `Campaign_Name` đã cắt 36 ký tự** (`AdsSegmentService.ToUserPropertyValue`) → game và condition ads trên Console luôn nhìn cùng một chuỗi.
- AF chưa trả / lỗi → tạm Normal, **chưa khoá**, mở lại vẫn chờ; đổi bộ ở checkpoint kế tiếp (giữ nguyên V4). GD xác nhận "vẫn cho chơi bình thường, đợi AF trả rồi mới lock".
- Mở game có campaign đã lưu mà chưa khoá → khoá ngay lúc khởi động.
- Khoá vĩnh viễn như cũ. V4 **chưa phát hành** (chỉ máy test) → không cần migrate.
- **Ads giữ nguyên RC:** vẫn set `Campaign_Name` + refetch; condition `SEGMENT_TJ_ADS_ON` vẫn quyết thông số ads (MO muốn quản lý `ads_enabled`, `ads_rewarded_enabled`, `ads_interstitial_interval_sec`… riêng cho TJ/Normal trên Firebase). Kịch bản ads (AOA lần đầu, Home/Replay, Backup, Video Meter) vẫn theo bộ level.
- Hệ quả cần biết: nếu Console condition sai → user TJ vẫn được **bộ level TJ + kịch bản TJ** nhưng **thông số ads Normal**.
- Key `level_set` trên Console giờ thừa (xoá hay để đều được).

**Code:**
| File | Thay đổi |
|---|---|
| `GamePlay/Level/LevelSetSelector.cs` | `TapJoyCampaignMarker = "TJ"`, `IsTapJoyCampaign(campaign)`, `TryResolve(attributionDone, campaign, out set)`. Bỏ `RemoteKey`, `IsRemoteFresh`, `IsFetchUsableForLock`. |
| `GamePlay/Level/LevelSetService.cs` | Bỏ `ApplyRemote`; `_campaign` thay `_hasCampaign/_freshRemote*`; `EnsureInit` gọi `TryLock("saved campaign")`. |
| `Ads/AdsSegmentService.cs` | Bỏ default `level_set`, logic "fresh", lời gọi `ApplyRemote`; `ApplyFromRemoteConfig()` không tham số. |
| `QA/QaSegmentOverlay.cs` | Dòng "RC level_set" → `Rule "TJ": MATCH → TapJoy / không khớp → Normal` + `RC (ads): status=… interval=…s`. |
| `QA/QaSegmentDebugLog.cs` | Bỏ `RemoteLevelSet` (giữ `RemoteFetchInfo` = status). |
| Tests | `LevelSetSelectorTests` (rule TJ: khớp, chữ thường, "TJ" sau ký tự 36…), `LevelSetServiceTests` (TJ/khác/campaign đã lưu/khoá vĩnh viễn), `QaSegmentDebugLogTests`. |

EditMode **77/77** cả khi có và không có `QA_SEGMENT` (define đã gỡ lại, ProjectSettings không đổi).

## 2. Native EndCard (chỉ user TapJoy)

**Khái niệm:** EndCard **không phải định dạng mới** — là Native fullscreen giống hệt Native Inter (cùng `fullscreennative-release.aar` / `NativeAdManager`, cùng class `NativeInterstitialObject`), chỉ khác **Ad Unit ID riêng** (tách báo cáo) và **thời điểm show**: ngay sau khi Inter / Reward đóng.
```
Inter (Max hoặc Native)  → đóng → Native EndCard Inter  → đóng → về game
Reward (Max)             → đóng → Native EndCard Reward → đóng → về game
```

**Đã chốt với user:**
- Điều kiện: **TapJoy** + `ads_enabled` (không có key RC riêng) + **không** Remove Ads (quyết định của mình) + endcard đã load. Normal không bao giờ có endcard, **không cần màn đen**.
- Màn đen: object user tự tạo, kéo vào Inspector; **bật ngay trước** khi show quảng cáo chính (chỉ khi chắc chắn có endcard), **tắt** khi endcard đóng / show lỗi / quảng cáo chính lỗi / **3s** sau khi quảng cáo chính đóng mà endcard chưa mở.
- Reward đóng sớm (không nhận thưởng) → vẫn show endcard. Callback thưởng **không đổi** (vẫn chạy lúc nhận thưởng).
- `isAdsShowing` giữ `true` suốt chuỗi quảng cáo chính + endcard (chặn AOA đè). Banner ẩn suốt chuỗi, hiện lại khi xong.
- Nút đóng endcard: `closeDelay` mặc định 3s. Placement: `endcard_inter` / `endcard_reward`. Firebase event: `SHOW_ENDCARD_INTER` / `SHOW_ENDCARD_REWARD`.
- AAR: `NativeAdManager` chỉ có field instance (không static) → 3 object (Native Inter + 2 EndCard) độc lập; là **overlay** trên Activity Unity (không mở Activity riêng).

**Code:**
| File | Thay đổi |
|---|---|
| `Ads/AdsEndCardFlow.cs` (mới) | `Arm(type, removeAds)` / `TryShowAfterMainAd(type)` / `Cancel()` / `onFinished`; màn đen; timeout `OpenTimeoutSec = 3f`. Đầu file mô tả luồng. |
| `Ads/AdsScenario.cs` | `AllowsEndCard(type, adsEnabled, removeAds)`. |
| `Ads/ManagerAds.cs` | Tag `// [EndCard]` (dòng sửa có `was: ...`): 3 Header Inspector (**Native EndCard Inter**, **Native EndCard Reward** — object + Ad Unit ID; **EndCard Black Screen**), `_endCardFlow`, `InitializeNativeEndCard()`, `ApplyConfig` (`rocket_native_config`); Max Inter (`Arm` trong `ShowInterstitialMax`, show trong `OnInterstitialHiddenEvent`, `Cancel` khi display fail); Native Inter (`ShowNativeInterstitial`: Arm / show trong `onAdClosed` / Cancel khi lỗi); Reward (`Arm` trong `ShowRewarded`, show trong `OnRewardedAdHiddenEvent`, `Cancel` khi display fail). |
| `Tests/AdsSegment/AdsScenarioTests.cs` | +1 test `EndCard_OnlyTapJoyWithAdsOnAndNoRemoveAds`. |

EditMode **78/78**.

**Setup Inspector (user làm):** 2 GameObject mới gắn `NativeInterstitialObject` (**tên không trùng** — bridge gửi callback theo tên GameObject) + 2 Ad Unit ID; màn đen để **tắt sẵn**, nằm **dưới ManagerAds** (không mất khi đổi scene), Canvas Overlay sort order cao, Image đen full + Raycast Target.

**Load:** cả 2 endcard load ngay khi ManagerAds init native (mọi user, kể cả Normal); lỗi → retry 5s; đóng → load lại 5s; TJ mà chưa load lúc Arm → `LoadAd()` cho lần sau.

## 3. Lỗi AOA show 2 lần (Max AOA rồi Native AOA)

**Triệu chứng (TJ, vào lại app từ nền):** đóng Max AOA xong lại hiện một Native (trông như inter).

**Debug:** thêm tạm `[AdsLog]` vào mọi chỗ show/đóng Max + Native → log cho thấy `ShowAppOpen called` → `AOA pick (maxReady=false)` → `Native AOA show result=true` trong khi thực tế Max AOA vẫn hiện → `ShowAppOpen` bị gọi **2 lần**: lần 1 show Max; đóng Max AOA app nhận thêm Foreground → lần 2 Max vừa dùng (chưa ready) → fallback Native AOA.

**Nguyên nhân gốc:** Inter/Reward bật `isAdsShowing = true` nên Foreground lúc chúng đóng bị chặn; **AOA (Max + Native) không bật** → không có gì chặn lần 2.

**Sửa (`ManagerAds.cs`, tag `// [AdsSegment]`, chưa commit):**
- Field `_appOpenClosedAt`, `AppOpenReshowBlockSec = 2f`.
- `OnAppStateChanged`: bỏ qua Foreground nếu AOA vừa đóng < 2s (Foreground có thể tới **sau** callback đóng, lúc `isAdsShowing` đã về false).
- `ShowAppOpenAdMax`: `isAdsShowing = true` trước `MaxSdk.ShowAppOpenAd`; `OnAppOpenDismissedEvent`: `false` + ghi thời điểm; `OnAppOpenDisplayFailedEvent`: `false`.
- `ShowNativeAppOpen`: `true` trước show; `onAdClosed`: `false` + ghi thời điểm; show lỗi: `false`.
- **Đã xoá toàn bộ `[AdsLog]`** (hàm + 19 dòng).

Thứ tự AOA do user tự sửa: **Max trước, Native fallback** (đã xoá dòng `ShowAppOpenAdMax` thừa trước khối "Ưu tiên MAX"). Banner / Inter cũng đã đổi ưu tiên Max > Native (user).

## 4. Thông tin tham khảo đã giải thích
- `ads_start_delay_sec` / `ads_interstitial_interval_sec`: lấy từ RC (TJ theo condition `SEGMENT_TJ_ADS_ON`, còn lại = default của key trên Console). Mặc định trong code (`AdsSegmentConfig.DefaultStartDelaySec / DefaultIntervalSec`) dùng khi chưa fetch được / key thiếu / sai kiểu (không phải số nguyên). Kiểm tra: log `[AdsSegment] Config: {...}`, `Invalid int for ...`; bản QA xem dòng `RC (ads)`.
- AOA flow: chỉ Foreground (không Loading, không đang có ads, không trong 2s sau AOA đóng) → 0.35s → `ShowAppOpen` → first open (Normal bỏ, TJ show) → `ads_enabled` → Max ready ? Max : load Max + Native AOA.

## 5. Việc còn lại
1. Mở Unity: kiểm tra Console sạch, sửa `AdsSegmentConfigTests` theo mặc định 45/45, chạy EditMode (kỳ vọng 78/78).
2. Test thiết bị: vào/ra app chỉ 1 AOA; EndCard Inter (Max + Native / Native + Native) và EndCard Reward cho TJ, không giật (màn đen), log `[EndCard] Armed / Showing / Finish / Cancel`; Normal không bao giờ có màn đen / endcard; rule TJ trên khung debug (`Rule "TJ": MATCH`).
3. Câu hỏi đang treo: **chỉ load endcard khi user là TapJoy** (tránh Normal load mà không show → show rate thấp trên AdMob) hay giữ load cho mọi user như hiện tại?
4. Cập nhật `docs/superpowers/testing/TapJoy_Normal_TestGuide.md` — còn nhắc RC `level_set` (dòng ~31, 133, 185); thêm mục EndCard + AOA.
5. MKT: kiểm tra condition `SEGMENT_TJ_ADS_ON` (Campaign_Name contains "TJ") để thông số ads TJ đúng; key `level_set` có thể xoá.
6. Còn lại từ Summary 3 §7 / Summary 4 §6 (device test B1–B10, minor đã hoãn).
