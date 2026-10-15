# Ads Segment Summary 1 — Hero Tower (TapJoy / Campaign Segment + Monetization sheet)

Tài liệu riêng cho hệ thống Ads Segment, **độc lập** với chuỗi `ConversationSummary_*` (Relic / Multi-Phase). Session 2026-10-08, branch **`Dev_TapJoy`** (= `main`, KHÔNG có code Relic; Relic nằm ở branch `relic-system`). Chỉ ghi hình dạng kỹ thuật để AI tiếp tục.

**Trạng thái:** code xong, compile sạch, **EditMode 34/34**. **Chưa commit** (user tự commit). Chưa test trên thiết bị.

## 0. Quy tắc làm việc (riêng phần Ads)

- Tiếng Việt, xưng "mình", gọi user "bạn". Đọc code trước khi đề xuất, hỏi khi chưa chắc; flow brainstorm → spec → plan → code (TDD cho C# thuần). Không `git commit` — cuối việc "Báo file".
- **`ManagerAds.cs` và `AppsFlyerManager.cs` KHÔNG phải code của user** → sửa tối thiểu, logic để ở file riêng, mỗi chỗ sửa có tag `// [AdsSegment]` và liệt kê theo dòng khi báo cáo. `AdsCounDownManager.cs`, `AdsOfferManager.cs`, `GameManager`, `InGameUI`, `PlayerController`, `DataManager` là code của user.
- `ManagerAds.isAdsShowing` = đang chiếu inter hoặc rewarded (AOA không được hiện lúc đó).
- User sửa `ManagerAds` song song: AOA / Inter / Banner ưu tiên **native AdMob, backfill MAX**; AOA hiện cả lần mở đầu (comment khối `isFirstOpen`); `ShowInterside` chỉ log `SHOW_INTER` khi MAX thật sự show.
- Unity **6000.0.73f1**. MCP: nếu báo "No Unity Editor instances" → `set_active_instance 6400`. Editor không focus thì Unity hoãn compile assembly Editor → nhờ user click vào Unity.
- File mới tạo bằng Write/heredoc là LF → convert CRLF. Python sửa file: `open(..., newline='')` để giữ CRLF.

## 1. Tài liệu

- Doc gốc MKT: `C:\Users\VoTuan\Downloads\Unity_Ads_Segment_Campaign_Remote_Config (1).docx` + sheet "C. Monetization" (dán trong chat).
- Spec: `docs/superpowers/specs/2026-10-08-ads-campaign-segment-design.md` (**Rev 3**, D1–D12).
- Plan: `docs/superpowers/plans/2026-10-08-ads-campaign-segment.md` (3 task, đã chạy Native).
- Ledger: `.superpowers/sdd/2026-10-08-ads-campaign-segment/progress.md` (mọi ruling + thay đổi ngoài plan).

## 2. Kiến trúc

```
AppsFlyer onConversionDataSuccess ─► AdsSegmentService.OnConversionData
   (af_status=Non-organic, campaign hợp lệ, CHƯA lưu) → lưu PlayerPrefs → SetUserProperty("Campaign_Name") → fetch lại
Firebase sẵn sàng (ManagerAds.InitRemoteConfig) ─► AdsSegmentService.FetchAndActivateAsync
   SetDefaults → set Campaign_Name đã lưu → FetchAsync(TimeSpan.Zero) → Activate → Parse → Current → lưu → ConfigChanged
Firebase server: Condition (vd Campaign_Name contains "TJ") quyết định giá trị trả về — client KHÔNG check "TJ".
```

- Giây 0 mỗi lần mở game: `Current` = config đã lưu (`AdsSegment_Config`) hoặc default → AOA ở Loading + thời gian chờ inter đầu dùng ngay.
- **Lần cài đầu:** chưa có config lưu → AOA First Open bị chặn (user chấp nhận). Banner/inter/AOA Resume bật giữa session sau fetch lại. Lần mở 2 đúng (trường hợp hiếm Firebase chưa áp condition → lần 3).
- Campaign: **giữ cố định campaign đầu tiên** (MKT), bỏ qua `none/organic/unknown/null`, organic không set property.

## 3. Remote Config keys (`AdsSegmentConfig`)

| Key | Kiểu | Default | Ý nghĩa |
|---|---|---|---|
| `ads_enabled` | bool | false | Công tắc AOA + Banner (MAX/native/MREC) + Inter |
| `ads_interstitial_enabled` | bool | false | Inter (cần cả `ads_enabled`) |
| `ads_rewarded_enabled` | bool | true | Rewarded (độc lập). false → `ShowRewarded` trả `callback(false)` |
| `ads_start_delay_sec` | int | 90 | Chờ inter đầu (thay `ManagerAds.firstOpenTime`) |
| `ads_interstitial_interval_sec` | int | 45 | Khoảng cách 2 inter (user đổi từ `Time_Show_Ads` theo doc) |
| `ads_backup_inter_enabled` | bool | false | Backup Ads: true → **thêm** inter khi chạm node (inter win/lose vẫn giữ, chung cooldown) |

Parse đọc chuỗi + `TryParse` (bool nhận true/false/1/0), lỗi → default + `LogWarning`, không throw. Số âm → default (delay ≥ 0, interval ≥ 1). User Property: `Campaign_Name`. PlayerPrefs: `AdsSegment_Campaign`, `AdsSegment_Config`.

Ưu tiên chặn: `IsRemoveAds` (gồm Video Meter đang chạy) → `isMarketing` → segment. Vẫn preload mọi loại ads, chỉ chặn lúc show.

## 4. File

**Mới:**
- `Assets/_Game/Ads/AdsSegmentConfig.cs` — config + parse + `Allows*` + JSON + `ToRemoteDefaults`.
- `Assets/_Game/Ads/AdsSegmentService.cs` — static: `Current`, `SavedCampaign`, `CanShowAppOpen/Banner/Inter/Rewarded`, `IsBackupInterEnabled`, `ConfigChanged`, `FetchAndActivateAsync`, `OnConversionData`, thuần `TryExtractCampaign` / `DecideCampaignAction` (Ignore/SaveOnly/SaveSetAndRefetch/SaveSetAndMarkRefetch); `IsFirebaseReady/IsFetchInProgress/IsRefetchPending`; `#if UNITY_EDITOR` hooks `EditorOverrideConfig/EditorReloadSaved/EditorClearSaved/EditorBuildConversionJson`. Refetch = `async void RefetchAsync` bọc try/catch (ruling).
- `Assets/_Game/Ads/AdsOfferRule.cs` — điều kiện offer (theo mẫu `RatePopupRule`).
- `Assets/_Game/Scripts/ToolEditor/AdsSegmentDebugWindow.cs` — **Tools → Ads Segment Debug**: state live, Simulate campaign, Override config (không lưu), Fetch now (Play), Reload / Clear saved.
- Tests `Assets/_Game/Scripts/ToolEditor/Editor/Tests/AdsSegment/`: `AdsSegmentConfigTests` (10), `AdsSegmentCampaignTests` (8), `AdsSegmentEditorHooksTests` (2), `AdsOfferRuleTests` (4).

**Sửa — `ManagerAds.cs` (tag `// [AdsSegment]`, dòng tại thời điểm viết):** 36 comment `firstOpenTime`/`timeShowAds`; 79 subscribe `ConfigChanged`; 411 `ShowBanner` gate; 478 `ShowInterside` gate; 514 `CanShowInter()` thêm gate (sửa dòng có sẵn); 529 `ShowRewarded` → `callback(false)`; 734 `ShowAppOpen` gate (sau khối isFirstOpen đã bị user comment); 845 `ShowAppOpenAdMax` gate; 908 fetch qua service; 916 + 930 comment `timeShowAds = GetTimeShowAds()` và hàm `GetTimeShowAds`; 1054 `ShowMRecAds` gate; 1180 unsubscribe trong `OnDestroy` (khối `{}`); 1187 `#region AdsSegment` `OnAdsSegmentConfigChanged` (tắt → HideBanner; bật & `!isAdsShowing` & không ở scene Loading → ShowBanner).

**Sửa — `AppsFlyerManager.cs`:** 68 `AdsSegmentService.OnConversionData(conversionData);`.

**Sửa — code của user:**
- `AdsCounDownManager.StartCooldown`: thời gian từ `AdsSegmentService.Current.StartDelaySec / InterstitialIntervalSec`.
- `AdsOfferManager`: dùng `AdsOfferRule`; đếm inter theo session (`_interShownThisSession`, `_hasShownVideoMeterThisSession`); level = `CurrentProgressLevelId + 1`.
- `DataManager`: comment `MarkVideoMeterOfferShownToday` (PlayerData field giữ để tương thích save).
- `GameManager.ShowAdsInter`: comment chặn `_currentLevelId <= 0`; hàm mới `ShowBackupAdsInter(MapNode)` + `HasRewardedAdItem`.
- `InGameUI`: comment inter `GoHome_Level` / `Replay_Level`.
- `PlayerController.HandleFingerTap`: `GameManager.Instance?.ShowBackupAdsInter(hoveredNode)` sau 2 chỗ `ConfirmTapAndClearHover`.

**Xoá:** `Ads/AdDisplayScheduler.cs` (+ .meta) — code cũ thừa, không scene/prefab nào dùng; bản lưu ở scratchpad session, git còn bản cũ.

**Không phải mình sửa (đang modified trong git):** `Scenes/Loading.unity`, `Scenes/Main.unity`, `PlayDataEditor.asset`, `vHierarchy Data.asset`, `ProjectSettings.asset`; `Assets/Firebase/` untracked từ trước.

## 5. Kịch bản Monetization (sheet) — đã chốt

- **Inter:** chỉ ở end level **win/lose** (bỏ Home/Replay), kể cả level 1; chặn bởi `ads_start_delay_sec` (lần đầu) + interval 45s, time on screen (`isIgnoreTimeScale = 1`).
- **Backup Ads:** `ads_backup_inter_enabled=true` → thêm inter khi chạm node hợp lệ (không tính chạm sai, Divine Sword, node có item `RequireRewardedAd`), placement `Backup_NodeTap`, chung cooldown, có đếm cho offer.
- **IAP Remove Ads:** từ **Win level 5** (level = `_currentLevelId + 1`; `_currentLevelId` KHÔNG tăng lúc win, chỉ data lưu tăng), 1 lần/ngày, từ inter thứ 2 trong ngày trở đi (`>=`).
- **Video Meter:** từ **level 3**, **1 lần/session**, từ inter thứ 3 trong session trở đi. Cùng đủ điều kiện → IAP hiện trước, Video Meter giữ chờ, tự hiện Win popup kế tiếp.
- Đã đúng sẵn: AOA Resume, Banner bottom, Revive 1 lần/level (scene ghi đè `maxRevivesPerLevel = 1`), Booster RV/coin, Win x2–x5, Treasure, Video Meter 3 RV/3 phút tối đa 12 phút, nút Video Meter ở Home.

## 6. Việc còn lại

- **User / QA:** test thiết bị Android + iOS theo spec §6 (TJ, NOADS, organic, offline, sai kiểu, backup inter); log prefix `[AdsSegment]`.
- **MKT trên Firebase Console:** đăng ký `Campaign_Name` (Analytics → Custom definitions); tạo 6 key ở §3 + Default + Conditions/priority; **không xoá `Time_Show_Ads`** (build cũ trên store còn đọc).
- Deferred minor: `FetchAsync(TimeSpan.Zero)` mỗi lần mở game có thể bị Firebase throttle nếu user mở rất nhiều lần/giờ (khi đó dùng config đã lưu — an toàn).
- Chưa kiểm nút IAP ở Home.

## 7. Bước tiếp theo

Chat mới: đọc file này + ledger → hỏi user kết quả test thiết bị / yêu cầu mới. Không có plan nào đang dở.
