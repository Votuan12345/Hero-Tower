# TapJoy Level Set — Summary 2 (Segmentation V4)

Phiên 2026-10-09, nhánh `main`. Tiếp nối `TapJoyLevelSet_Summary_1.md`. **Trạng thái:** code xong, EditMode **67/67**, review độc lập xong (không Critical, Important đã sửa). **Chưa commit** (user tự commit), **chưa test thiết bị / Play Editor**.

## 1. Tài liệu
- Doc nguồn: `Unity_Ads_Segment_Campaign_Remote_Config .docx` (gốc, không đổi) + `UNITY_ADS_SEGMENTATION_LEVELSET_Customize_V4_VI.md.docx` (V4). Doc V3 (`..._Customize.md.docx`) đã bị V4 thay, **không áp dụng**.
- Spec: `docs/superpowers/specs/2026-10-09-tapjoy-segmentation-v4-design.md` (S1–S15) — thay luồng khởi động của spec TapJoy Level Set cũ.
- Plan: `docs/superpowers/plans/2026-10-09-tapjoy-segmentation-v4.md`. Ledger: `.superpowers/sdd/2026-10-09-tapjoy-segmentation-v4/progress.md` (mọi Ruling + minor hoãn).

## 2. Quyết định chính
- Kiến trúc gốc: `Campaign_Name` → condition `SEGMENT_TJ_ADS_ON` (`contains "TJ"`) → RC trả ads + `level_set`. Client không kiểm tra "TJ".
- `Campaign_Name` cắt **36 ký tự** (Firebase bỏ giá trị dài hơn). Campaign thật `TJ_CPE_DR_com.count.conquer.hero.power_AND` (42) → `TJ_CPE_DR_com.count.conquer.hero.pow`.
- Level 1 chung, bỏ chờ 5s. Unresolved = Normal tạm thời, không lưu. Organic/payload hợp lệ không campaign → khoá Normal ngay. Có campaign → khoá theo RC từ fetch **fresh** (đã mang `Campaign_Name`) và **fetch thành công** (`LastFetchStatus == Success`). AppsFlyer lỗi / JSON lỗi → vẫn Unresolved.
- Đã khoá thì không đổi. Đổi bộ chỉ ở mốc level (level mới sau thắng, hoặc level đầu mỗi lần mở game), không khi Restart/Revive.
- User cũ: không xử lý riêng, đi luồng Unresolved (GD chọn).
- Rewarded độc lập `ads_enabled` (GD).
- Kịch bản ads theo bộ đang dùng: Normal = AOA bỏ lần mở đầu, inter ở win/lose + **Home/Replay**, **không Backup**, không inter ở Level 1, Video Meter từ L5 / 1 lần/ngày / inter thứ 3 trong ngày. TapJoy = AOA cả lần đầu, inter **chỉ win/lose** (+ Backup khi chọn node nếu `ads_backup_inter_enabled = true` — flag chỉ có tác dụng cho TapJoy), inter từ L1, Video Meter L3 / session.
- Default trong app = Normal: `ads_enabled=true`, `ads_interstitial_enabled=true`, `ads_rewarded_enabled=true`, delay 90, interval 120, backup inter false.

## 3. File
**Mới:** `Ads/AdsScenario.cs`; tests `LevelSet/LevelSetServiceTests.cs`, `LevelSet/LevelDatabaseValidationTests.cs`, `AdsSegment/AdsScenarioTests.cs` (+ `AdsCooldownRecalcTests.cs` từ đợt sửa trước).
**Viết lại:** `Gameplay/Level/LevelSetSelector.cs`, `Gameplay/Level/LevelSetService.cs` (API: `Active`, `Locked`, `IsLocked`, `IsAttributionDone`, `NotifyAttributionSuccess`, `NotifyAttributionFailed`, `ApplyRemote(raw, fresh)`, `ApplyAtCheckpoint(progressId)`, `EditorResetForTests`), `LevelSetSelectorTests.cs`.
**Sửa:**
- `GamePlay/Level/LevelLoader.cs`: `SetDatabase`.
- `Manager/GameManager.cs`: tạo LevelLoader trong `Awake`; bỏ `InitializeAsync`; `LoadLevelImmediateAsync` gọi `ApplyAtCheckpoint` + `SetDatabase`; `LevelDatabase` log lỗi khi thiếu DB TJ; chặn inter/backup theo `AdsScenario`.
- `Manager/DataManager.cs`: mở lại `MarkVideoMeterOfferShownToday`.
- `Ads/AdsSegmentService.cs`: `MaxUserPropertyLength`, `ToUserPropertyValue`, fresh + fetch-success, payload lỗi → `NotifyAttributionFailed`.
- `Ads/AdsSegmentConfig.cs`: default Normal. `Ads/AdsOfferRule.cs`, `Ads/AdsOfferManager.cs`: Video Meter 2 kịch bản.
- `Ads/ManagerAds.cs` (tag `// [AdsSegment]`): khối `isFirstOpen` trong `ShowAppOpen`; reward về muộn sau khi đã báo thất bại bị bỏ qua; grace 1.5s.
- `Ads/AppsFlyerManager.cs` (tag `// [LevelSet]`): `using`, `onConversionDataFail` → `NotifyAttributionFailed`.
- `ToolEditor/LevelSetDebugWindow.cs`: hiện Locked / Attribution.
- Đợt sửa trước cùng ngày (vẫn chưa commit): `BatchAddSuffixTool` `#if UNITY_EDITOR`, `QaToolController`, RV đóng sớm, bonus cooldown 0, `AdsCountDownManager` áp lại cooldown + không đếm khi remove ads, `level_type`.

## 4. Việc còn lại
1. **Play Editor (scene Main):** Level Set Debug tắt override → vào Level 1 ngay, log `[LevelSet] Startup: Unresolved`; override TapJoy → bộ TJ.
2. **Test thiết bị:** spec §8 (8 kịch bản) + RV đóng sớm / xem hết + log `[AdsSegment] Rewarded closed without reward`.
3. **Firebase Console (MKT):** spec §9 — default ads = giá trị Normal, `level_set` default `normal`, `SEGMENT_TJ_ADS_ON` gán `level_set = tapjoy` + ads TJ; NOADS không gán `level_set`; xác nhận `Campaign_Name` trên DebugView.
4. Commit kèm mọi `.meta` mới (LevelSet, AdsScenario, tests, 2 database).
5. Minor đã hoãn (ledger): cooldown recalc bỏ qua bonus RV; thanh theme ở Home có thể lệch 1 lần sau khi khoá giữa level; Editor override đọc live; cờ Video Meter Normal tính lúc pending; `level_set` rỗng không warning; static state không có reset khi tắt domain reload.
