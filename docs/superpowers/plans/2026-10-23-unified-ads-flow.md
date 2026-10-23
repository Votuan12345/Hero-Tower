# Unified Ads Flow Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Một luồng ads chung (luật Normal), bộ level chọn bằng Remote `level_set`, event Firebase chung, EndCard Inter Max → Native.

**Architecture:** `AdsSegmentConfig` còn 3 trường (2 thời gian + `LevelSet`); `LevelSetService` đọc Remote thật thay cho lock campaign; xoá `AdsScenario`, luật Normal viết thẳng ở chỗ gọi; `AdsEndCardFlow` là lớp C# thuần do ManagerAds sở hữu, ManagerAds chỉ thêm hook có tag.

**Tech Stack:** Unity 6, C#, Firebase Remote Config/Analytics, AppLovin MAX, CSCMobi `InterNativeAd`, NUnit EditMode.

**Spec:** `docs/superpowers/specs/2026-10-23-unified-ads-flow-design.md`

## Global Constraints

- Không commit (user tự commit); báo danh sách file.
- Mọi dòng sửa trong `ManagerAds.cs` gắn `// [AdsSegment]` hoặc `// [EndCard]`.
- Remote keys còn lại: `ads_start_delay_sec` (45, min 0), `ads_interstitial_interval_sec` (45, min 1), `level_set` (`normal`/`tapjoy`, mặc định `normal`), `Inter_Rewarded_Cooldown_Bonus`, `Inter_Skip_After_Rewarded_At_EndGame` (2 key cuối giữ nguyên trong ManagerAds).
- Firebase: `level_start` / `level_complete` / `level_fail`; `rewarded_ad_complete` chỉ `level_id`, `placement`.
- EditMode pass cả có và không define `QA_SEGMENT`.

## Review Focus

- `level_set` sai chính tả / hoa thường / khoảng trắng → Normal, không crash (test Parse).
- QA đè thời gian không kéo theo bộ level (test: QA config có, level set vẫn theo Remote).
- Remote đổi giữa level → restart giữ bộ cũ, level mới đổi (test checkpoint).
- EndCard: Native không mở trong 3 s → abort, overlay tắt, không kẹt `isAdsShowing` (test flow timeout gọi abort).
- Max hiển thị lỗi sau Arm → overlay tắt, Native không hiện (test Cancel).

---

### Task 1: Config + Level set theo Remote

**Files:** Modify `Ads/AdsSegmentConfig.cs`, `Ads/AdsSegmentService.cs`, `Scripts/Gameplay/Level/LevelSetService.cs`, `Scripts/Gameplay/Level/LevelSetSelector.cs`; Tests `AdsSegment/AdsSegmentConfigTests.cs`, `AdsSegment/AdsSegmentEditorHooksTests.cs`, `LevelSet/LevelSetServiceTests.cs`, `LevelSet/LevelSetSelectorTests.cs`; delete `AdsSegment/AdsSegmentCampaignTests.cs`.

**Interfaces — Produces:**
- `AdsSegmentConfig { int StartDelaySec; int InterstitialIntervalSec; string LevelSet; const KeyLevelSet = "level_set"; const DefaultLevelSet = "normal"; }` — Parse normalises `level_set` to `normal`/`tapjoy` (invalid → `normal` + warning).
- `AdsSegmentService.RemoteLevelSet : LevelSet` (đọc `RemoteCurrent`, không qua QA config).
- `LevelSetService.Active`, `ApplyAtCheckpoint(int)`, `EditorResetForTests()`, `EditorRemoteOverride` (Editor-only setter dùng cho test) + QA API giữ nguyên.
- `LevelSetSelector.ResolveCheckpoint(LevelSet active, LevelSet remote, LevelSet? qaOverride, bool forceApply, int lastLoadedProgressId, int progressId)`.

- [ ] Tests: `Parse_LevelSet_NormalisesAndFallsBack` (`" TapJoy "`→`"tapjoy"`, `"TJ"`→`"normal"`), `RemoteChange_AppliesOnlyAtNewLevel`, `QaConfig_DoesNotChangeLevelSet` (QA only), ResolveCheckpoint tests đổi sang `remote`. Xoá test campaign/lock.
- [ ] Implement; run EditMode → pass.

### Task 2: Luồng ads chung + Firebase chung

**Files:** Delete `Ads/AdsScenario.cs(.meta)`, `Tests/AdsSegment/AdsScenarioTests.cs(.meta)`; Modify `Ads/AdsOfferRule.cs`, `Ads/AdsOfferManager.cs`, `Ads/AdsCounDownManager.cs:275`, `Scripts/Manager/GameManager.cs` (ShowAdsInter, xoá ShowBackupAdsInter/HasRewardedAdItem, log events), `Scripts/Gameplay/Player/PlayerController.cs` (~397, ~416), `Scripts/UI/InGameUI.cs` (Home/Replay), comments `DataManager.cs:197`, `LevelLoader.cs:55`; Test `AdsOfferRuleTests.cs`.

**Produces:** `AdsOfferRule.VideoMeterMinLevel = 5`; `ShouldOfferVideoMeter(int level, int interCount, bool alreadyShown, bool hasRemoveAds)`.

- [ ] Update `AdsOfferRuleTests` (level 4 → false, level 5 + 3 inter → true); implement; compile.

### Task 3: EndCard Max → Native

**Files:** Rewrite `Ads/AdsEndCardFlow.cs`; Modify `Ads/ManagerAds.cs` (M1–M6); Test `Tests/AdsSegment/AdsEndCardFlowTests.cs`.

**Produces:** `AdsEndCardFlow(GameObject overlay, Func<bool> isNativeReady, Action showNative, Action abortNative)`; `Arm()`, `bool TryShowAfterMax()`, `NotifyNativeOpened()`, `NotifyNativeFinished()`, `Cancel()`, `Tick(float unscaledDelta)` (timeout 3 s, `OpenTimeoutSec`), `Dispose()`, `IsActive`. ManagerAds gọi `Tick` trong `Update`.

- [ ] Tests: Arm with native ready → overlay on; TryShowAfterMax not ready → false, overlay off; ready → true, showNative called; no Opened after 3 s → abortNative once; Opened then Tick 5 s → no abort; Cancel → overlay off, TryShowAfterMax false.
- [ ] Implement flow + ManagerAds hooks; compile.

### Task 4: QA + debug tools

**Files:** `Scripts/QA/QaSegmentOverlay.cs`, `Scripts/QA/QaSegmentDebugLog.cs`, `Scripts/ToolEditor/AdsSegmentDebugWindow.cs`, `Scripts/ToolEditor/LevelSetDebugWindow.cs`, `Tests/AdsSegment/QaSegmentDebugLogTests.cs`.

- [ ] Bỏ AF/campaign/lock/CanShow*; overlay: nút Normal/TapJoy/Auto, hiển thị Remote `level_set`, đè 2 biến thời gian; compile có/không `QA_SEGMENT`.

### Task 5: Verify

- [ ] `unity recompile` 0 lỗi; EditMode toàn bộ pass (có và không `QA_SEGMENT`); grep không còn `AdsScenario`, `CanShowInter`/`CanShowBanner`/`CanShowRewarded` của AdsSegmentService, `level_tj_`, `NotifyAttribution`.
- [ ] Review toàn bộ diff; viết `docs/superpowers/summaries/NativeAds_Summary_3.md`.
