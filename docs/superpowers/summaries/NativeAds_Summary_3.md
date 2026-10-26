# Native Ads — Summary 3 (2026-10-23 → 10-26, luồng ads chung + level_set Remote + EndCard Max → Native)

Nhánh `relic-system`. Phần code chính user đã commit trong `cd96b38d` ("Update Ads"); package Adjust nằm ở `45810051`. Hai file dọn `QaSegmentDebugLog` (mục 5) **chưa commit**. **Đọc file này trước** khi làm tiếp về ads. Summary 1–2 và TapJoyLevelSet_Summary_1..6 giờ chỉ còn là lịch sử: việc chia Normal / TapJoy theo user **đã bị bỏ**.

Spec: `docs/superpowers/specs/2026-10-23-unified-ads-flow-design.md` (U1–U9). Plan: `docs/superpowers/plans/2026-10-23-unified-ads-flow.md`.

## 1. User đã chốt

| # | Quyết định |
|---|---|
| U1 | Mọi user chạy **một luồng ads chung**, chính là luật Normal cũ (chi tiết ở bảng mục 2). |
| U2 | Remote Config chỉ còn `ads_start_delay_sec`, `ads_interstitial_interval_sec`, `Inter_Rewarded_Cooldown_Bonus`, `Inter_Skip_After_Rewarded_At_EndGame` và key mới **`level_set`** (`normal` / `tapjoy`). |
| U3 | **Bỏ hẳn** `ads_enabled`, `ads_interstitial_enabled`, `ads_rewarded_enabled`, `ads_backup_inter_enabled`. Ads chỉ bị chặn bởi RemoveAds / `isMarketing`. |
| U4 | Bộ level đi theo `level_set`. Remote đổi thì chỉ áp dụng ở **level mới tiếp theo**; chơi lại / hồi sinh giữ bộ cũ. |
| U5 | QA build (`QA_SEGMENT`) chọn được Normal / TapJoy / Tự động (Remote), **đè** lên Remote. |
| U6 | Firebase **bắn chung**: chỉ `level_start` / `level_complete` / `level_fail` (bỏ `level_tj_*`); `rewarded_ad_complete` **bỏ** `level_type`. |
| U7 | EndCard **chỉ cho Inter**: có Max → hiện Max, đóng xong nếu Native sẵn sàng thì hiện tiếp Native. Không có Max → chỉ Native (fallback cũ). Reward giữ nguyên. |
| U8 | Mọi dòng sửa trong `ManagerAds.cs` gắn tag `// [AdsSegment]` hoặc `// [EndCard]` để user tự kiểm tra. |
| U9 | Chọn hướng A: xoá `AdsScenario`, viết thẳng luật Normal ở chỗ gọi; EndCard là lớp riêng `AdsEndCardFlow`. |

Quyết định của Claude, ghi trong spec: bộ level đọc **giá trị Remote thật** (`AdsSegmentService.RemoteLevelSet`), không đọc qua cấu hình QA. Native quá **3 giây** không mở thì `Destroy` rồi kết thúc luồng, để `isAdsShowing` không bị kẹt.

## 2. Đã làm

| Phần | Nội dung |
|---|---|
| `AdsSegmentConfig` | Còn 3 trường: `StartDelaySec` (45), `InterstitialIntervalSec` (45), `LevelSet` (`"normal"`). `level_set` sai hoặc rỗng → `normal` + warning. JSON cũ lưu trong PlayerPrefs vẫn đọc được. |
| `AdsSegmentService` | Bỏ toàn bộ campaign / AppsFlyer / `Campaign_Name` / refetch, bỏ `CanShow*`. Thêm `RemoteLevelSet`. Giữ `Current` (thời gian, QA có thể đè), `ConfigChanged`, QA config. |
| `LevelSetService` / `LevelSetSelector` | Bỏ lock / attribution / luật `"TJ"`. `ApplyAtCheckpoint` dùng `ResolveCheckpoint(active, remote, qaOverride, forceApply, last, progress)`. Giữ override của Editor và QA. |
| Luật ads chung | Xoá `AdsScenario`. `GameManager.ShowAdsInter` chặn level 1 (`_currentLevelId < 1`). Xoá `ShowBackupAdsInter` và 2 dòng gọi trong `PlayerController`. InGameUI Home / Replay luôn gọi Inter. Cooldown bonus sau RV = `ManagerAds.ins.InterRewardedCooldownBonus`. Video Meter: level ≥ 5, mỗi ngày 1 lần (`AdsOfferRule.ShouldOfferVideoMeter(level, interCount, alreadyShown, hasRemoveAds)`). |
| Firebase | `GameManager`: event level bắn chung, `rewarded_ad_complete` chỉ còn `level_id` + `placement`. |
| `AdsEndCardFlow` | Viết lại thành lớp C# thuần: `Arm`, `TryShowAfterMax`, `NotifyNativeOpened`, `NotifyNativeFinished`, `Cancel`, `Tick` (timeout `OpenTimeoutSec = 3`), `Dispose`. |
| ManagerAds | Field `endCardOverlay`; tạo flow ở Awake; `Update` → `Tick`; `Arm` trong `ShowInterstitialMax`; Max Hidden → `TryShowAfterMax` (nếu đang hiện Native thì return, giữ `isAdsShowing`, banner vẫn ẩn); Max FailedToDisplay → `Cancel`; `FinishInterNative` → `NotifyNativeFinished`; nghe `OnAdFullScreenContentOpenedEvent`; `AbortInterNative`; `OnDestroy` → `Dispose`. Bỏ gate `CanShowBanner` / `CanShowInter` / `CanShowRewarded` và `OnAdsSegmentConfigChanged`. **Mở lại khối Max** trong `ShowInterside`. |
| QA / debug | `QaSegmentOverlay` bỏ phần AF / campaign / lock / công tắc ads, hiện Remote `level_set`, chọn bộ, đè 2 biến thời gian. Đã dọn `AdsSegmentDebugWindow` và `LevelSetDebugWindow`. |
| Test | Xoá `AdsScenarioTests`, `AdsSegmentCampaignTests`. Sửa test config / hooks / level set / offer. Thêm `AdsEndCardFlowTests` (9 test). |
| Việc phụ | `LevelTransitionFlow.MinLoadingVisibleTime` 1 → **3 giây** (màn Loading level, nên MREC cũng hiện ít nhất 3 giây). |

**Màn đen EndCard** (user đã hỏi):
- **Bật:** lúc show Max nếu Native đã sẵn sàng; hoặc lúc Max đóng nếu Native vừa sẵn sàng.
- **Tắt:** khi Native **đóng** hoặc show lỗi; khi Max đóng mà không có Native; khi Max hiển thị lỗi; khi quá 3 giây Native không mở.
- Không dùng màn đen cho Native hiện một mình, Reward hay AOA.

## 3. Kiểm tra (2026-10-26)

- `unity recompile`: 0 lỗi, cả có và không có `QA_SEGMENT` (bật tạm bằng `Assets/csc.rsp`, đã xoá sau khi chạy).
- EditMode **411/411 pass**, cả có và không có `QA_SEGMENT`.
- **Chưa test trên thiết bị.**

## 4. Lưu ý khi review

1. **Banner:** ở `cd96b38d`, user đã tự sửa phần banner của ManagerAds:
   - bỏ `_bannerCreated` / `_bannerWanted` / `ApplyBannerState`;
   - `InitEvents` và `LoadAds` (sau CMP) giờ gọi `HideBannerMax()`.

   Đây đúng là lỗi đã sửa ở NativeAds_Summary_1 #6: nếu `GameManager.Start → ShowBanner()` chạy trước khi MAX init xong hoặc trước khi CMP xong, banner sẽ bị ẩn cho tới lần đóng ad tiếp theo. Khi user hỏi "banner không hiện", mình đã kiểm tra: sau khi đóng Reward, code vẫn gọi `MaxSdk.ShowBanner`. Vì vậy nếu sau Reward vẫn không có banner thì nhiều khả năng do unit banner mới `38fc2a042c43a42f` không load được (`OnBannerAdLoadFailedEvent` để trống, không log). User **không muốn thêm log banner** lúc này. Gợi ý cho user: dùng `MaxSdk.ShowMediationDebugger()`.
2. User cũng bỏ các cờ chống chạy 2 lần `_adsInitialized`, `_maxEventsInitialized`, `_firebaseInitStarted`. Hiện mỗi hàm chỉ được gọi một lần nên chưa sao; chú ý nếu sau này gọi thêm.
3. `AbortInterNative` gọi `_inter.Destroy()` rồi `LoadInterNative()` lại trên cùng object (plugin ghi "Muốn dùng lại phải LoadAd"). Cần xác nhận trên máy.

## 5. Chưa commit

- `Assets/_Game/Scripts/QA/QaSegmentDebugLog.cs`: bỏ `AfCallback`, `FirebaseCampaignName`, `DescribeConversion`.
- `Assets/_Game/Scripts/ToolEditor/Editor/Tests/AdsSegment/QaSegmentDebugLogTests.cs`: bỏ test tương ứng.
- File này và spec / plan trong `docs/superpowers` (nếu user chưa add).

## 6. Việc của user / còn mở

- Unity: tạo object màn đen nằm dưới ManagerAds, **để tắt sẵn**, kéo vào `endCardOverlay` (trong `Loading.unity`). Thiếu thì flow vẫn chạy, chỉ không có màn đen.
- MKT tạo key `level_set` trên Console. Không tạo thì mọi user chạy bộ Normal.
- Test thiết bị Android:
  - Max có / không;
  - Native có / không;
  - Native chậm mở (> 3 giây);
  - đóng sớm, mất mạng;
  - AOA không chen vào giữa Max và Native;
  - banner hiện lại sau chuỗi.
- Trước build store: đổi ID test trong `Loading.unity` (AOA `ca-app-pub-3940256099942544/...`, `adInterId` test) sang ID thật; unit Inter Native phải là loại Native Advanced.
- Banner không hiện: xem mục 4.1.
