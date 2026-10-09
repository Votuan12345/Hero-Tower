# TapJoy Segmentation V4 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Level 1 chung, bộ level khoá theo install (Unresolved → Normal tạm thời → khoá Normal/TapJoy, đổi ở mốc level), `Campaign_Name` cắt 36 ký tự, và tách kịch bản ads Normal/TapJoy.

**Architecture:** Logic quyết định nằm trong hàm thuần (`LevelSetSelector`, `AdsScenario`, `AdsOfferRule`) có test EditMode; `LevelSetService` (static) giữ trạng thái khoá + bộ đang dùng; `GameManager` gọi mốc level trước khi resolve config. Code bên thứ ba (`ManagerAds`, `AppsFlyerManager`) chỉ thêm hook có tag.

**Tech Stack:** Unity 6000.0.73f1, C#, UniTask, Firebase Analytics/Remote Config, AppsFlyer, NUnit EditMode.

**Spec:** `docs/superpowers/specs/2026-10-09-tapjoy-segmentation-v4-design.md` (S1–S15)

## Global Constraints

- Không `git commit`. Bước cuối mỗi task = báo danh sách file đổi.
- `ManagerAds.cs`, `AppsFlyerManager.cs`: sửa tối thiểu, mỗi dòng đổi có tag `// [AdsSegment]` hoặc `// [LevelSet]`.
- Giữ line ending của file: CRLF cho hầu hết; `AdsSegmentService.cs`, `AppsFlyerManager.cs`, `QaToolController.cs` là LF. File mới: CRLF. Kiểm tra bằng Python `open(..., newline='')`.
- Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/<Nhóm>/`. Chạy qua Unity MCP: `set_active_instance 6400` → `refresh_unity(compile=request)` → `run_tests(mode=EditMode)`. Editor không focus thì Unity hoãn compile — nhờ user click vào Unity.
- Hằng số: `MaxUserPropertyLength = 36`; PlayerPrefs `LevelSet_Saved` (giữ tên), `AdsSegment_Campaign` (giữ); Video Meter Normal min level `5`, TapJoy `3`, threshold inter `3` cả hai; Normal inter từ `progressLevelId >= 1`.
- Default ads (S13): `ads_enabled=true`, `ads_interstitial_enabled=true`, `ads_rewarded_enabled=true`, `ads_start_delay_sec=90`, `ads_interstitial_interval_sec=120`, `ads_backup_inter_enabled=false`.
- Rewarded độc lập `ads_enabled` (S11) — không đổi `AllowsRewarded`.

## Review Focus

1. Scene Loading gọi `ShowAppOpen` trước khi GameManager tồn tại → `LevelSetService.Active` phải đã đọc bộ đã khoá từ PlayerPrefs (khởi tạo lười). Test: Task 2 `LazyInit_ReadsSavedLock`.
2. AppsFlyer gọi lại callback mỗi lần mở game, RC trả khác → đã khoá thì không đổi. Test: Task 2 `Locked_IgnoresLaterRemote`.
3. Khoá xảy ra giữa level → `Active` không đổi tới mốc level kế tiếp; Restart cùng level không đổi. Test: Task 2 `Lock_AppliesOnlyAtNewLevel`.
4. Campaign `null`/khoảng trắng/đúng 36 ký tự/42 ký tự thật. Test: Task 2 `ToUserPropertyValue_*`.
5. Dev đang bật Editor override (EditorPrefs) làm test service sai. Test SetUp/TearDown của Task 2 backup + xoá + khôi phục `LevelSet_EditorOverride`, `LevelSet_Saved`, `AdsSegment_Campaign`.

---

### Task 1: LevelSetSelector — hàm thuần mới

**Files:**
- Modify: `Assets/_Game/Scripts/Gameplay/Level/LevelSetSelector.cs`
- Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/LevelSet/LevelSetSelectorTests.cs` (viết lại)

**Interfaces:**
- Produces (static, `HeroTower.Level.LevelSetSelector`):
  - giữ `RemoteKey`, `NormalValue`, `TapJoyValue`, `LevelSet Parse(string raw)`, `string ToStoredValue(LevelSet set)`
  - `bool IsValid(string raw)` — `normal`/`tapjoy`, trim, không phân biệt hoa thường
  - `bool TryResolve(bool attributionDone, bool hasCampaign, bool freshRemoteReceived, string freshRemoteRaw, out LevelSet set)`
  - `bool IsRemoteFresh(bool campaignPropertySetAtFetchStart, bool attributionDoneAtFetchStart)` — `||`
  - `bool ShouldApplyAtCheckpoint(int lastLoadedProgressId, int progressId)` — `lastLoadedProgressId < 0 || lastLoadedProgressId != progressId`
- Xoá: `ResolveStartup`, `Decide`, `CanPersistRemote`, `IsStartupReady`, `IsRemoteAfterCampaign`.

- [ ] **Step 1: Viết lại test file** (giữ `Parse_TapJoyVariants`, `Parse_InvalidFallsBackToNormal`, `ToStoredValue_RoundTrips`; xoá test của hàm bị xoá; thêm):

```csharp
[Test] public void IsValid_OnlyKnownValues()
{
    Assert.IsTrue(LevelSetSelector.IsValid(" TapJoy "));
    Assert.IsTrue(LevelSetSelector.IsValid("normal"));
    Assert.IsFalse(LevelSetSelector.IsValid(null));
    Assert.IsFalse(LevelSetSelector.IsValid(""));
    Assert.IsFalse(LevelSetSelector.IsValid("tapjoi"));
}
[Test] public void TryResolve_NoAttribution_Unresolved()
{
    Assert.IsFalse(LevelSetSelector.TryResolve(false, false, true, "tapjoy", out _));
    Assert.IsFalse(LevelSetSelector.TryResolve(false, true, true, "tapjoy", out _));
}
[Test] public void TryResolve_Organic_LocksNormalWithoutRemote()
{
    Assert.IsTrue(LevelSetSelector.TryResolve(true, false, false, null, out var s));
    Assert.AreEqual(LevelSet.Normal, s);
}
[Test] public void TryResolve_Campaign_NeedsFreshRemote()
{
    Assert.IsFalse(LevelSetSelector.TryResolve(true, true, false, null, out _));
    Assert.IsTrue(LevelSetSelector.TryResolve(true, true, true, "tapjoy", out var tj));
    Assert.AreEqual(LevelSet.TapJoy, tj);
    Assert.IsTrue(LevelSetSelector.TryResolve(true, true, true, "normal", out var n));
    Assert.AreEqual(LevelSet.Normal, n);
    Assert.IsTrue(LevelSetSelector.TryResolve(true, true, true, "garbage", out var g));
    Assert.AreEqual(LevelSet.Normal, g);
}
[Test] public void IsRemoteFresh_EitherSource()
{
    Assert.IsTrue(LevelSetSelector.IsRemoteFresh(true, false), "property set from saved campaign");
    Assert.IsTrue(LevelSetSelector.IsRemoteFresh(false, true));
    Assert.IsFalse(LevelSetSelector.IsRemoteFresh(false, false), "fetch started before campaign");
}
[Test] public void ShouldApplyAtCheckpoint_NewLevelOrFirstOfSession()
{
    Assert.IsTrue(LevelSetSelector.ShouldApplyAtCheckpoint(-1, 4), "first load of session");
    Assert.IsTrue(LevelSetSelector.ShouldApplyAtCheckpoint(4, 5), "next level after win");
    Assert.IsFalse(LevelSetSelector.ShouldApplyAtCheckpoint(4, 4), "restart / revive");
}
```

- [ ] **Step 2: Chạy test** — compile lỗi (hàm chưa có). Expected: FAIL/compile error ở `LevelSetSelectorTests`.
- [ ] **Step 3: Sửa `LevelSetSelector.cs`** theo Interfaces. Lưu ý: xoá hàm cũ làm `LevelSetService.cs` không compile — Task 2 sửa; để compile được giữa chừng, làm Task 1 và Task 2 liền nhau rồi mới chạy test.
- [ ] **Step 4:** Chạy test sau Task 2 (cùng lần compile). Expected: `LevelSetSelectorTests` PASS.
- [ ] **Step 5: Báo file.**

---

### Task 2: LevelSetService state machine + hook AdsSegment/AppsFlyer + cắt Campaign_Name

**Files:**
- Modify: `Assets/_Game/Scripts/Gameplay/Level/LevelSetService.cs` (viết lại phần thân)
- Modify: `Assets/_Game/Ads/AdsSegmentService.cs` (`FetchAndActivateAsync`, `OnConversionData`, `ApplyFromRemoteConfig`, 2 chỗ `SetUserProperty`)
- Modify: `Assets/_Game/Ads/AppsFlyerManager.cs` (`onConversionDataFail`)
- Modify: `Assets/_Game/Scripts/ToolEditor/LevelSetDebugWindow.cs` (hiển thị trạng thái)
- Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/LevelSet/LevelSetServiceTests.cs` (mới)
- Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/AdsSegment/AdsSegmentCampaignTests.cs` (thêm)

**Interfaces:**
- Consumes: Task 1.
- Produces (`HeroTower.Level.LevelSetService`):
  - `LevelSet Active { get; }`, `bool IsLocked { get; }`, `LevelSet? Locked { get; }`, `bool IsAttributionDone { get; }`
  - `void NotifyAttributionSuccess(string savedCampaign)`
  - `void NotifyAttributionFailed()`
  - `void ApplyRemote(string raw, bool fresh)`
  - `void ApplyAtCheckpoint(int progressId)`
  - giữ `EditorOverrideKey`; thêm `#if UNITY_EDITOR public static void EditorResetForTests()` (xoá toàn bộ state static, lần truy cập sau khởi tạo lại từ PlayerPrefs)
  - Xoá: `InitializeAsync`, `NotifyCampaignResolved`, `IsCampaignResolved`.
- Produces (`AdsSegmentService`): `public const int MaxUserPropertyLength = 36;`, `public static string ToUserPropertyValue(string campaign)` (null/trắng → `""`, trim, cắt 36).

- [ ] **Step 1: Test `AdsSegmentCampaignTests`** thêm:

```csharp
[Test] public void ToUserPropertyValue_TruncatesRealTapJoyCampaign()
{
    var v = AdsSegmentService.ToUserPropertyValue("TJ_CPE_DR_com.count.conquer.hero.power_AND");
    Assert.AreEqual("TJ_CPE_DR_com.count.conquer.hero.pow", v);
    Assert.AreEqual(36, v.Length);
}
[Test] public void ToUserPropertyValue_ShortAndEdge()
{
    Assert.AreEqual("TJ_US_01", AdsSegmentService.ToUserPropertyValue("  TJ_US_01 "));
    Assert.AreEqual("", AdsSegmentService.ToUserPropertyValue(null));
    Assert.AreEqual("", AdsSegmentService.ToUserPropertyValue("   "));
    var exact = new string('A', 36);
    Assert.AreEqual(exact, AdsSegmentService.ToUserPropertyValue(exact));
}
```

- [ ] **Step 2: Test `LevelSetServiceTests`** (namespace `HeroTower.Tests.LevelSetSelection`). SetUp: backup rồi xoá PlayerPrefs `LevelSet_Saved`, `AdsSegment_Campaign`, EditorPrefs `LevelSet_EditorOverride`; `LevelSetService.EditorResetForTests()`. TearDown: khôi phục giá trị backup (xoá nếu trước đó không có) + `EditorResetForTests()`.

```csharp
[Test] public void LazyInit_ReadsSavedLock()
{
    PlayerPrefs.SetString("LevelSet_Saved", "tapjoy");
    LevelSetService.EditorResetForTests();
    Assert.AreEqual(LevelSet.TapJoy, LevelSetService.Active);
    Assert.IsTrue(LevelSetService.IsLocked);
}
[Test] public void Unresolved_PlaysNormal_NotSaved()
{
    Assert.AreEqual(LevelSet.Normal, LevelSetService.Active);
    Assert.IsFalse(LevelSetService.IsLocked);
    LevelSetService.NotifyAttributionFailed();
    Assert.IsFalse(LevelSetService.IsLocked);
    Assert.IsFalse(PlayerPrefs.HasKey("LevelSet_Saved"));
}
[Test] public void Organic_LocksNormal()
{
    LevelSetService.NotifyAttributionSuccess("");
    Assert.AreEqual(LevelSet.Normal, LevelSetService.Locked);
    Assert.AreEqual("normal", PlayerPrefs.GetString("LevelSet_Saved"));
}
[Test] public void Campaign_StaleRemoteIgnored_FreshLocks()
{
    LevelSetService.NotifyAttributionSuccess("TJ_X");
    LevelSetService.ApplyRemote("normal", false);
    Assert.IsFalse(LevelSetService.IsLocked);
    LevelSetService.ApplyRemote("tapjoy", true);
    Assert.AreEqual(LevelSet.TapJoy, LevelSetService.Locked);
}
[Test] public void SavedCampaign_FreshRemoteLocksWithoutCallback()
{
    PlayerPrefs.SetString("AdsSegment_Campaign", "TJ_X");
    LevelSetService.EditorResetForTests();
    LevelSetService.ApplyRemote("tapjoy", true);
    Assert.AreEqual(LevelSet.TapJoy, LevelSetService.Locked);
}
[Test] public void Locked_IgnoresLaterRemote()
{
    PlayerPrefs.SetString("LevelSet_Saved", "tapjoy");
    LevelSetService.EditorResetForTests();
    LevelSetService.NotifyAttributionSuccess("TJ_X");
    LevelSetService.ApplyRemote("normal", true);
    Assert.AreEqual(LevelSet.TapJoy, LevelSetService.Locked);
    Assert.AreEqual("tapjoy", PlayerPrefs.GetString("LevelSet_Saved"));
}
[Test] public void Lock_AppliesOnlyAtNewLevel()
{
    LevelSetService.ApplyAtCheckpoint(1);           // playing level 2 as Normal (tentative)
    LevelSetService.NotifyAttributionSuccess("TJ_X");
    LevelSetService.ApplyRemote("tapjoy", true);    // locked mid-level
    Assert.AreEqual(LevelSet.Normal, LevelSetService.Active);
    LevelSetService.ApplyAtCheckpoint(1);           // restart same level
    Assert.AreEqual(LevelSet.Normal, LevelSetService.Active);
    LevelSetService.ApplyAtCheckpoint(2);           // next level after win
    Assert.AreEqual(LevelSet.TapJoy, LevelSetService.Active);
}
```

- [ ] **Step 3: Chạy test** — Expected: compile error (API chưa có).
- [ ] **Step 4: Viết lại `LevelSetService`** theo spec §4.2:
  - Khởi tạo lười `EnsureInit()` ở mọi getter/method: đọc `LevelSet_Saved` (chỉ nhận khi `IsValid`) → `_locked`, `_active`; `AdsSegmentService.SavedCampaign` khác rỗng → `_attributionDone = _hasCampaign = true`.
  - Editor override: `Active` trả override nếu có; `NotifyAttribution*`/`ApplyRemote` vẫn cập nhật state nhưng **không** `Save` khi override bật.
  - `TryLock()` gọi `LevelSetSelector.TryResolve(...)`; thành công → `_locked`, `Save`, `Debug.Log($"[LevelSet] Locked: {set} ({source})")`.
  - `ApplyRemote`: `raw` không `IsValid` và không rỗng → `Debug.LogWarning("[LevelSet] Invalid level_set ...")`.
  - `ApplyAtCheckpoint`: theo `ShouldApplyAtCheckpoint`; `_active = _locked ?? LevelSet.Normal` khi được phép; log khi đổi; ghi `_lastLoadedProgressId`.
- [ ] **Step 5: Sửa `AdsSegmentService`** (tag `// [LevelSet]` ở các dòng LevelSet):
  - Trong `FetchAndActivateAsync` ngay trước `FetchAsync`: `bool fresh = LevelSetSelector.IsRemoteFresh(!string.IsNullOrEmpty(campaign), LevelSetService.IsAttributionDone);` → `ApplyFromRemoteConfig(fresh)` → `LevelSetService.ApplyRemote(raw, fresh)`.
  - `OnConversionData`: `NotifyCampaignResolved` → `NotifyAttributionSuccess(SavedCampaign)` (vẫn trước refetch).
  - Hai chỗ `FirebaseAnalytics.SetUserProperty(CampaignProperty, x)` → `ToUserPropertyValue(x)`.
- [ ] **Step 6: Sửa `AppsFlyerManager.onConversionDataFail`**: thay dòng `LevelSetService.NotifyCampaignResolved(...)` bằng `LevelSetService.NotifyAttributionFailed(); // [LevelSet] stay unresolved (S8)`.
- [ ] **Step 7: `LevelSetDebugWindow`**: thêm 2 dòng LabelField `Locked` (`LevelSetService.Locked?.ToString() ?? "(chưa khoá)"`) và `Attribution` (`IsAttributionDone`). Không đổi nút.
- [ ] **Step 8:** Task 3 sửa nốt `GameManager` (đang gọi `InitializeAsync`) rồi mới compile được — chạy test sau Task 3.
- [ ] **Step 9: Báo file.**

---

### Task 3: GameManager mốc level + LevelLoader.SetDatabase + validate database

**Files:**
- Modify: `Assets/_Game/Scripts/Gameplay/Level/LevelLoader.cs:16` (+ method)
- Modify: `Assets/_Game/Scripts/Manager/GameManager.cs` (`Awake`, `Start`, `LoadLevelFlowAsync`, `LoadLevelImmediateAsync`, property `LevelDatabase`)
- Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/LevelSet/LevelDatabaseValidationTests.cs` (mới)

**Interfaces:**
- Consumes: Task 2 `LevelSetService.Active`, `ApplyAtCheckpoint(int)`.
- Produces: `LevelLoader.SetDatabase(LevelDatabaseSO database)`.

- [ ] **Step 1: Test `LevelDatabaseValidationTests`** (namespace `HeroTower.Tests.LevelSetSelection`): load qua `AssetDatabase.LoadAssetAtPath<LevelDatabaseSO>` hai path `Assets/_Game/Data/Configs/LevelDatabase_Normal.asset`, `Assets/_Game/Data/Configs/LevelDatabase_TapJoy.asset`. Test `BothDatabases_Have80NonNullLevels`: mỗi database không null, số entry == 80, không entry null. (Đọc tên field list trong `LevelDatabaseSO` trước khi viết; nếu là private dùng accessor public sẵn có, ví dụ `GetConfig(i)` cho `i` 0..79.)
- [ ] **Step 2: `LevelLoader`**: bỏ `readonly` ở `_database`, thêm `public void SetDatabase(LevelDatabaseSO database) => _database = database;`.
- [ ] **Step 3: `GameManager`**:
  - `Awake`: khôi phục `_levelLoader = new LevelLoader(LevelDatabase, player, mapParent, entityRoot);` (vị trí cũ trước `timeUpCutscene.Initialize`).
  - `Start`: xoá `LevelSetService.InitializeAsync().Forget();` và comment đi kèm.
  - `LoadLevelFlowAsync`: xoá `await LevelSetService.InitializeAsync();` và dòng `_levelLoader ??= ...`.
  - `LoadLevelImmediateAsync`: ngay sau `int progressLevelId = Mathf.Max(0, levelId);` thêm `LevelSetService.ApplyAtCheckpoint(progressLevelId);` và (sau khối `if (_levelLoader == null) ...` đưa lên trước) `_levelLoader.SetDatabase(LevelDatabase);` trước `ResolveConfigLevelId`.
  - `LevelDatabase`: `Active == TapJoy` mà `levelDatabaseTapJoy == null` → `GameLogger.LogError("[GameManager] TapJoy LevelDatabase missing, using Normal.")` một lần (field `bool _missingTapJoyDbLogged`) và trả Normal.
- [ ] **Step 4: Compile + chạy toàn bộ EditMode.** Expected: PASS hết, gồm `LevelSetSelectorTests`, `LevelSetServiceTests`, `AdsSegmentCampaignTests`, `LevelDatabaseValidationTests`.
- [ ] **Step 5: Play scene `Main` (Editor):** Level Set Debug → tắt override → Play: log không có `[LevelSet] Startup`/chờ 5s; vào Level 1 ngay. Đặt override TapJoy → Play: level dùng bộ TJ. Ghi kết quả.
- [ ] **Step 6: Báo file.**

---

### Task 4: Kịch bản ads Normal/TapJoy + default Normal

**Files:**
- Create: `Assets/_Game/Ads/AdsScenario.cs`
- Modify: `Assets/_Game/Ads/AdsSegmentConfig.cs:19-21` (default) và `:16-17`
- Modify: `Assets/_Game/Ads/AdsOfferRule.cs`, `Assets/_Game/Ads/AdsOfferManager.cs`
- Modify: `Assets/_Game/Scripts/Manager/DataManager.cs:193-194`
- Modify: `Assets/_Game/Scripts/Manager/GameManager.cs` (`ShowAdsInter`, `ShowBackupAdsInter`)
- Modify: `Assets/_Game/Ads/ManagerAds.cs` (`ShowAppOpen`, khối `isFirstOpen`)
- Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/AdsSegment/AdsScenarioTests.cs` (mới), `AdsOfferRuleTests.cs`, `AdsSegmentConfigTests.cs`

**Interfaces:**
- Consumes: `LevelSetService.Active` (Task 2).
- Produces (global namespace, `using HeroTower.Level;`):
  - `public enum AdsScenarioType { Normal, TapJoy }`
  - `public static class AdsScenario`: `AdsScenarioType From(LevelSet set)`, `AdsScenarioType Current` (= `From(LevelSetService.Active)`), `bool SkipAppOpenOnFirstOpen(AdsScenarioType t)` (Normal → true), `bool AllowsInterAtLevel(AdsScenarioType t, int progressLevelId)` (Normal → `progressLevelId >= 1`; TapJoy → true)
  - `AdsOfferRule.ShouldOfferVideoMeter(AdsScenarioType type, int level, int interCount, bool alreadyShown, bool hasRemoveAds)`; hằng `VideoMeterMinLevelNormal = 5`, `VideoMeterMinLevelTapJoy = 3` (thay `VideoMeterMinLevel`), `VideoMeterInterThreshold = 3`.

- [ ] **Step 1: Test `AdsScenarioTests`**:

```csharp
[Test] public void From_MapsLevelSet()
{
    Assert.AreEqual(AdsScenarioType.TapJoy, AdsScenario.From(LevelSet.TapJoy));
    Assert.AreEqual(AdsScenarioType.Normal, AdsScenario.From(LevelSet.Normal));
}
[Test] public void FirstOpen_SkippedOnlyForNormal()
{
    Assert.IsTrue(AdsScenario.SkipAppOpenOnFirstOpen(AdsScenarioType.Normal));
    Assert.IsFalse(AdsScenario.SkipAppOpenOnFirstOpen(AdsScenarioType.TapJoy));
}
[Test] public void Inter_NormalFromLevel2_TapJoyFromLevel1()
{
    Assert.IsFalse(AdsScenario.AllowsInterAtLevel(AdsScenarioType.Normal, 0));
    Assert.IsTrue(AdsScenario.AllowsInterAtLevel(AdsScenarioType.Normal, 1));
    Assert.IsTrue(AdsScenario.AllowsInterAtLevel(AdsScenarioType.TapJoy, 0));
}
```

- [ ] **Step 2: `AdsOfferRuleTests`**: đổi 2 test Video Meter cũ sang `ShouldOfferVideoMeter(AdsScenarioType.TapJoy, ...)` (giá trị giữ nguyên) và thêm:

```csharp
[Test] public void VideoMeter_Normal_FromLevel5_ThirdInterToday_OncePerDay()
{
    Assert.IsTrue(AdsOfferRule.ShouldOfferVideoMeter(AdsScenarioType.Normal, 5, 3, false, false));
    Assert.IsFalse(AdsOfferRule.ShouldOfferVideoMeter(AdsScenarioType.Normal, 4, 3, false, false), "before level 5");
    Assert.IsFalse(AdsOfferRule.ShouldOfferVideoMeter(AdsScenarioType.Normal, 5, 2, false, false), "second inter today");
    Assert.IsFalse(AdsOfferRule.ShouldOfferVideoMeter(AdsScenarioType.Normal, 5, 3, true, false), "already shown today");
    Assert.IsFalse(AdsOfferRule.ShouldOfferVideoMeter(AdsScenarioType.Normal, 5, 3, false, true), "has remove ads");
}
```

- [ ] **Step 3: `AdsSegmentConfigTests`**: `Default_Values` → `IsTrue(AdsEnabled)`, `IsTrue(InterstitialEnabled)`, `IsTrue(RewardedEnabled)`, `90`, `120`, `IsFalse(BackupInterEnabled)`; `RemoteDefaults_Types` → `true, true, true, 90L, 120L, false`; `Parse_InvalidNumbers_UseDefault` → interval `120` (2 chỗ). `Allows_Rules` giữ nguyên (gán tường minh).
- [ ] **Step 4: Chạy test** — Expected: FAIL (AdsScenario chưa có, default cũ).
- [ ] **Step 5: Code**:
  - `AdsScenario.cs` theo Interfaces (CRLF).
  - `AdsSegmentConfig`: `DefaultAdsEnabled = true`, `DefaultInterstitialEnabled = true`, `DefaultIntervalSec = 120`; sửa comment `BackupInterEnabled` thành "true → thêm inter khi chạm node (inter end level vẫn giữ)".
  - `AdsOfferRule.ShouldOfferVideoMeter` theo Interfaces; comment đầu file cập nhật 2 kịch bản.
  - `DataManager`: mở lại `MarkVideoMeterOfferShownToday()`, sửa comment dòng 193 thành "Video Meter: Normal theo ngày, TapJoy theo session (AdsOfferManager)".
  - `AdsOfferManager.NotifyInterstitialShownCount`: `var type = AdsScenario.Current;` Normal → `ShouldOfferVideoMeter(type, level, newCount, playerData.HasShownVideoMeterOfferToday, playerData.HasRemoveAds)` rồi `dataManager.MarkVideoMeterOfferShownToday()`; TapJoy → `(type, level, _interShownThisSession, _hasShownVideoMeterThisSession, ...)` rồi `_hasShownVideoMeterThisSession = true`. Cả hai set `_hasPendingVideoMeterOffer = true`.
  - `GameManager.ShowAdsInter`: thay khối comment `_currentLevelId <= 0` bằng `if (!AdsScenario.AllowsInterAtLevel(AdsScenario.Current, _currentLevelId)) return;` (đặt đầu hàm). `ShowBackupAdsInter`: thêm cùng dòng sau check `IsBackupInterEnabled`.
  - `ManagerAds.ShowAppOpen`: thay khối comment `isFirstOpen` bằng:

```csharp
        // [AdsSegment] First open: always mark; Normal scenario skips it, TapJoy shows it.
        if (isFirstOpen == 0)
        {
            isFirstOpen = 1;
            PlayerPrefs.SetInt("isFirstOpen", 1);
            PlayerPrefs.Save();
            if (AdsScenario.SkipAppOpenOnFirstOpen(AdsScenario.Current))
                return;
        }
```
  (Đặt đúng chỗ khối comment cũ — sau `IsRemoveAds`/`isMarketing`, trước gate `CanShowAppOpen`.)
- [ ] **Step 6: Compile + chạy toàn bộ EditMode.** Expected: PASS hết.
- [ ] **Step 7: Báo file** (liệt kê dòng có tag trong `ManagerAds.cs`).

---

### Task 5: Review cuối + summary

- [ ] **Step 1:** Grep còn tham chiếu API đã xoá: `InitializeAsync`, `NotifyCampaignResolved`, `IsCampaignResolved`, `Decide(`, `IsStartupReady`, `IsRemoteAfterCampaign`, `VideoMeterMinLevel\b` trong `Assets/_Game` → Expected: 0 kết quả.
- [ ] **Step 2:** Kiểm tra line ending các file đã sửa (không có bare LF trong file CRLF và ngược lại).
- [ ] **Step 3:** Review độc lập toàn bộ diff (1 reviewer, model mạnh nhất) đối chiếu spec S1–S15.
- [ ] **Step 4:** Viết `docs/superpowers/summaries/TapJoyLevelSet_Summary_2.md` (trạng thái, file đổi, test, việc QA §8, Console §9 của spec) và cập nhật ledger.
