# Ads Campaign Segment (TapJoy) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** MKT bật/tắt AOA / Banner / Inter / Rewarded theo campaign cài đặt (AppsFlyer → User Property `Campaign_Name` → Firebase Remote Config) mà không cần build mới.

**Architecture:** Logic nằm ở 2 file mới trong `Assets/_Game/Ads/`: `AdsSegmentConfig` (C# thuần: parse + quy tắc cho phép) và `AdsSegmentService` (static: campaign, lưu PlayerPrefs, fetch Remote Config, event). `ManagerAds` / `AppsFlyerManager` (không phải code của user) chỉ thêm móc nối 1–3 dòng có tag `// [AdsSegment]`; `AdsCountDownManager` (code của user) đọc thời gian từ service.

**Tech Stack:** Unity 2022.3, C#, Firebase Analytics + Remote Config (`Firebase.RemoteConfig`, `Firebase.Extensions`), AppsFlyer Unity SDK (`AppsFlyerSDK`), NUnit EditMode (`com.unity.test-framework` 1.6.0).

**Spec:** `docs/superpowers/specs/2026-10-08-ads-campaign-segment-design.md`

## Global Constraints

- Branch `Dev_TapJoy`. **Không `git add` / `git commit`** — cuối mỗi task "Báo file" (user tự commit).
- Mọi dòng thêm/sửa trong `ManagerAds.cs` và `AppsFlyerManager.cs` có comment `// [AdsSegment]`; không đổi format/thứ tự code khác trong 2 file này.
- `IsRemoveAds` và `isMarketing` luôn chặn **trước** các dòng chặn segment (D10).
- Không đổi luồng preload/load ads (D11).
- Global namespace (giống các file trong `Ads/`). File mới tạo bằng Write là LF → convert CRLF như file cũ; encoding UTF-8.
- Remote Config keys (chính xác): `ads_enabled` (bool, default `false`), `ads_interstitial_enabled` (bool, `false`), `ads_rewarded_enabled` (bool, `true`), `ads_start_delay_sec` (int, `90`), `Time_Show_Ads` (int, `45`). User Property: `Campaign_Name`.
- PlayerPrefs keys: `AdsSegment_Campaign`, `AdsSegment_Config`.
- Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/AdsSegment/` (Assembly-CSharp-Editor, không asmdef), namespace `HeroTower.Tests.AdsSegment`.
- Verify qua Unity MCP: `refresh_unity` (force) → `read_console` (error) → `run_tests` EditMode. Không chạy test khi Editor đang Play.

## Review Focus

1. **Campaign về trước khi Firebase sẵn sàng** (mạng Firebase chậm) — chỉ lưu, không gọi `FirebaseAnalytics` trước init; bước set property trong `FetchAndActivateAsync` phải xử lý. (Task 2: test `OnCampaign_BeforeFirebaseReady_OnlySaves` qua hàm thuần `DecideCampaignAction`.)
2. **Campaign về đúng lúc đang fetch lần 1** — không chạy 2 fetch song song; fetch lại sau khi xong. (Task 2: test `OnCampaign_WhileFetching_MarksRefetch`.)
3. **Remote Config trả bool dạng `"TRUE"`, `" 1 "`, `"yes"`** — `"TRUE"`/`" 1 "` hợp lệ, `"yes"` → default. (Task 1: test `Parse_BoolVariants`.)
4. **JSON `AdsSegment_Config` trong PlayerPrefs hỏng / từ phiên bản cũ thiếu field** — dùng Default, không crash. (Task 1: test `FromJson_Invalid_ReturnsDefault`.)
5. **Banner bật lại giữa session khi đang chiếu inter/rewarded hoặc đang ở scene Loading** — không được `ShowBanner()`. (Task 3: kiểm thủ công trên thiết bị, checklist mục 7; code đọc lại khi self-review.)

---

### Task 1: `AdsSegmentConfig` — parse + quy tắc cho phép (C# thuần)

**Files:**
- Create: `Assets/_Game/Ads/AdsSegmentConfig.cs`
- Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/AdsSegment/AdsSegmentConfigTests.cs`

**Interfaces:**
- Produces:
  - `[Serializable] public class AdsSegmentConfig` với public fields `bool AdsEnabled, InterstitialEnabled, RewardedEnabled; int StartDelaySec, InterstitialIntervalSec`.
  - Hằng: `public const string KeyAdsEnabled = "ads_enabled", KeyInterstitialEnabled = "ads_interstitial_enabled", KeyRewardedEnabled = "ads_rewarded_enabled", KeyStartDelaySec = "ads_start_delay_sec", KeyIntervalSec = "Time_Show_Ads";` và `DefaultStartDelaySec = 90`, `DefaultIntervalSec = 45`.
  - `public static AdsSegmentConfig CreateDefault()` — false/false/true/90/45.
  - `public static AdsSegmentConfig Parse(Func<string, string> getRaw)` — không throw; null/rỗng → default của key (không log); không hợp lệ → default + `Debug.LogWarning("[AdsSegment] ...")`. Bool: trim, không phân biệt hoa thường, nhận `true/false/1/0`. Int: `int.TryParse(..., NumberStyles.Integer, CultureInfo.InvariantCulture)`; `StartDelaySec < 0` → 90; `InterstitialIntervalSec <= 0` → 45.
  - `public static AdsSegmentConfig FromJson(string json)` — null/rỗng/hỏng → `CreateDefault()`.
  - `public string ToJson()` (JsonUtility).
  - `public bool AllowsAppOpen => AdsEnabled; AllowsBanner => AdsEnabled; AllowsInter => AdsEnabled && InterstitialEnabled; AllowsRewarded => RewardedEnabled;`
  - `public Dictionary<string, object> ToRemoteDefaults()` — 5 key, bool là `bool`, int là `long` (Firebase yêu cầu).

- [ ] **Step 1: Viết test fail**

```csharp
using System.Collections.Generic;
using NUnit.Framework;

namespace HeroTower.Tests.AdsSegment
{
    public class AdsSegmentConfigTests
    {
        private static AdsSegmentConfig ParseFrom(Dictionary<string, string> raw) =>
            AdsSegmentConfig.Parse(k => raw.TryGetValue(k, out var v) ? v : null);

        [Test] public void Default_Values()
        { var c = AdsSegmentConfig.CreateDefault();
          Assert.IsFalse(c.AdsEnabled); Assert.IsFalse(c.InterstitialEnabled); Assert.IsTrue(c.RewardedEnabled);
          Assert.AreEqual(90, c.StartDelaySec); Assert.AreEqual(45, c.InterstitialIntervalSec); }

        [Test] public void Parse_AllValid()
        { var c = ParseFrom(new() { ["ads_enabled"]="true", ["ads_interstitial_enabled"]="true",
              ["ads_rewarded_enabled"]="false", ["ads_start_delay_sec"]="60", ["Time_Show_Ads"]="120" });
          Assert.IsTrue(c.AdsEnabled); Assert.IsTrue(c.InterstitialEnabled); Assert.IsFalse(c.RewardedEnabled);
          Assert.AreEqual(60, c.StartDelaySec); Assert.AreEqual(120, c.InterstitialIntervalSec); }

        [Test] public void Parse_MissingKeys_UsesDefault()
        { var c = ParseFrom(new()); Assert.AreEqual(AdsSegmentConfig.CreateDefault().ToJson(), c.ToJson()); }

        [Test] public void Parse_BoolVariants()
        { Assert.IsTrue(ParseFrom(new() { ["ads_enabled"]="TRUE" }).AdsEnabled);
          Assert.IsTrue(ParseFrom(new() { ["ads_enabled"]=" 1 " }).AdsEnabled);
          Assert.IsFalse(ParseFrom(new() { ["ads_rewarded_enabled"]="0" }).RewardedEnabled);
          Assert.IsFalse(ParseFrom(new() { ["ads_enabled"]="yes" }).AdsEnabled);          // invalid → default false
          Assert.IsTrue(ParseFrom(new() { ["ads_rewarded_enabled"]="abc" }).RewardedEnabled); } // invalid → default true

        [Test] public void Parse_InvalidNumbers_UseDefault()
        { var c = ParseFrom(new() { ["ads_start_delay_sec"]="-5", ["Time_Show_Ads"]="0" });
          Assert.AreEqual(90, c.StartDelaySec); Assert.AreEqual(45, c.InterstitialIntervalSec);
          c = ParseFrom(new() { ["ads_start_delay_sec"]="abc", ["Time_Show_Ads"]="1.5" });
          Assert.AreEqual(90, c.StartDelaySec); Assert.AreEqual(45, c.InterstitialIntervalSec);
          Assert.AreEqual(0, ParseFrom(new() { ["ads_start_delay_sec"]="0" }).StartDelaySec); }

        [Test] public void Allows_Rules()
        { var c = AdsSegmentConfig.CreateDefault();
          c.AdsEnabled = false; c.InterstitialEnabled = true; c.RewardedEnabled = true;
          Assert.IsFalse(c.AllowsAppOpen); Assert.IsFalse(c.AllowsBanner); Assert.IsFalse(c.AllowsInter); Assert.IsTrue(c.AllowsRewarded);
          c.AdsEnabled = true; c.InterstitialEnabled = false;
          Assert.IsTrue(c.AllowsAppOpen); Assert.IsTrue(c.AllowsBanner); Assert.IsFalse(c.AllowsInter);
          c.InterstitialEnabled = true; c.RewardedEnabled = false;
          Assert.IsTrue(c.AllowsInter); Assert.IsFalse(c.AllowsRewarded); }

        [Test] public void Json_RoundTrip()
        { var c = ParseFrom(new() { ["ads_enabled"]="true", ["ads_start_delay_sec"]="30" });
          Assert.AreEqual(c.ToJson(), AdsSegmentConfig.FromJson(c.ToJson()).ToJson()); }

        [Test] public void FromJson_Invalid_ReturnsDefault()
        { var d = AdsSegmentConfig.CreateDefault().ToJson();
          Assert.AreEqual(d, AdsSegmentConfig.FromJson(null).ToJson());
          Assert.AreEqual(d, AdsSegmentConfig.FromJson("").ToJson());
          Assert.AreEqual(d, AdsSegmentConfig.FromJson("{not json").ToJson()); }

        [Test] public void RemoteDefaults_Types()
        { var d = AdsSegmentConfig.CreateDefault().ToRemoteDefaults();
          Assert.AreEqual(5, d.Count);
          Assert.AreEqual(false, d["ads_enabled"]); Assert.AreEqual(true, d["ads_rewarded_enabled"]);
          Assert.AreEqual(90L, d["ads_start_delay_sec"]); Assert.AreEqual(45L, d["Time_Show_Ads"]); }
    }
}
```

(Lưu ý `FromJson` với JSON hỏng: `JsonUtility.FromJson` throw `ArgumentException` → bắt và trả Default. JSON thiếu field từ bản cũ thì JsonUtility giữ giá trị khởi tạo của field → khởi tạo field bằng default ở khai báo.)

- [ ] **Step 2: Chạy test → fail** — `refresh_unity` → `read_console`: lỗi compile `AdsSegmentConfig` không tồn tại.
- [ ] **Step 3: Implement `AdsSegmentConfig` trong `Assets/_Game/Ads/AdsSegmentConfig.cs`** theo Interfaces ở trên (field khởi tạo bằng default ở khai báo).
- [ ] **Step 4: Chạy test → pass** — `run_tests` EditMode, filter `HeroTower.Tests.AdsSegment.AdsSegmentConfigTests`: 9/9 pass; toàn bộ EditMode không có test mới fail.
- [ ] **Step 5: Báo file** — `Ads/AdsSegmentConfig.cs`, test file (+ .meta).

---

### Task 2: `AdsSegmentService` — campaign, lưu trữ, fetch, event

**Files:**
- Create: `Assets/_Game/Ads/AdsSegmentService.cs`
- Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/AdsSegment/AdsSegmentCampaignTests.cs`

**Interfaces:**
- Consumes: `AdsSegmentConfig` (Task 1).
- Produces (`public static class AdsSegmentService`):
  - `public const string CampaignProperty = "Campaign_Name";`
  - `public static AdsSegmentConfig Current { get; }` — lazy: `AdsSegmentConfig.FromJson(PlayerPrefs.GetString("AdsSegment_Config", null))`.
  - `public static string SavedCampaign { get; }` — `PlayerPrefs.GetString("AdsSegment_Campaign", "")`.
  - `public static bool CanShowAppOpen / CanShowBanner / CanShowInter / CanShowRewarded` → `Current.Allows…`.
  - `public static event Action ConfigChanged;`
  - `public static Task FetchAndActivateAsync()` — gọi khi Firebase sẵn sàng. Đặt `_firebaseReady = true`; `SetDefaultsAsync(AdsSegmentConfig.CreateDefault().ToRemoteDefaults())`; nếu `SavedCampaign` không rỗng → `FirebaseAnalytics.SetUserProperty(CampaignProperty, SavedCampaign)`; `FetchAsync(TimeSpan.Zero)`; `ActivateAsync()`; `ApplyFromRemoteConfig()`. Task **faulted** nếu fetch lỗi (để `ManagerAds` giữ nhánh log cũ). `finally`: `_fetchInProgress = false`; nếu `_refetchPending` → reset cờ và chạy lại `FetchAndActivateAsync()` (fire-and-forget, log exception).
  - `public static void OnConversionData(string json)` — `AppsFlyer.CallbackStringToDictionary(json)` trong try/catch (log warning, return) → `TryExtractCampaign` → `DecideCampaignAction(SavedCampaign, campaign, _firebaseReady, _fetchInProgress)` → thực thi.
  - **Hàm thuần (test được):**
    - `public static bool TryExtractCampaign(IDictionary<string, object> data, out string campaign)` — true khi `af_status` (ToString, trim) bằng `"Non-organic"` không phân biệt hoa thường và `campaign` trim không rỗng và không thuộc {`none`,`organic`,`unknown`,`null`} (không phân biệt hoa thường). `data` null → false.
    - `public enum CampaignAction { Ignore, SaveOnly, SaveSetAndRefetch, SaveSetAndMarkRefetch }`
    - `public static CampaignAction DecideCampaignAction(string saved, string incoming, bool firebaseReady, bool fetchInProgress)` — `incoming` rỗng hoặc `saved` không rỗng → `Ignore` (giữ campaign đầu, D8); `!firebaseReady` → `SaveOnly`; `fetchInProgress` → `SaveSetAndMarkRefetch`; còn lại → `SaveSetAndRefetch`.
  - `private static void ApplyFromRemoteConfig()` — `AdsSegmentConfig.Parse(k => FirebaseRemoteConfig.DefaultInstance.GetValue(k).StringValue)`; nếu `ToJson()` khác `Current.ToJson()` → gán, lưu `AdsSegment_Config` + `PlayerPrefs.Save()`, raise `ConfigChanged`. Log 1 dòng `[AdsSegment] Config: …, campaign=…`.
  - Thực thi action: Save = `PlayerPrefs.SetString("AdsSegment_Campaign", campaign)` + `Save()`; Set = `FirebaseAnalytics.SetUserProperty`; Refetch = `FetchAndActivateAsync()` fire-and-forget (log exception); MarkRefetch = `_refetchPending = true`.
  - Threading: `async Task` + `await` các Task Firebase (Unity SynchronizationContext đưa continuation về main thread; AppsFlyer callback đã ở main thread).

- [ ] **Step 1: Viết test fail**

```csharp
using System.Collections.Generic;
using NUnit.Framework;
using A = AdsSegmentService.CampaignAction;

namespace HeroTower.Tests.AdsSegment
{
    public class AdsSegmentCampaignTests
    {
        private static Dictionary<string, object> Data(string status, string campaign)
        { var d = new Dictionary<string, object>(); if (status != null) d["af_status"] = status; if (campaign != null) d["campaign"] = campaign; return d; }

        [Test] public void Extract_NonOrganic_Valid()
        { Assert.IsTrue(AdsSegmentService.TryExtractCampaign(Data("Non-organic", "  TJ_US_ADREV_01 "), out var c));
          Assert.AreEqual("TJ_US_ADREV_01", c); }

        [Test] public void Extract_StatusCaseInsensitive()
        { Assert.IsTrue(AdsSegmentService.TryExtractCampaign(Data("non-organic", "TJ_01"), out _)); }

        [Test] public void Extract_Rejects()
        { Assert.IsFalse(AdsSegmentService.TryExtractCampaign(Data("Organic", "TJ_01"), out _));
          Assert.IsFalse(AdsSegmentService.TryExtractCampaign(Data("Non-organic", ""), out _));
          Assert.IsFalse(AdsSegmentService.TryExtractCampaign(Data("Non-organic", "None"), out _));
          Assert.IsFalse(AdsSegmentService.TryExtractCampaign(Data("Non-organic", "organic"), out _));
          Assert.IsFalse(AdsSegmentService.TryExtractCampaign(Data("Non-organic", "UNKNOWN"), out _));
          Assert.IsFalse(AdsSegmentService.TryExtractCampaign(Data("Non-organic", "null"), out _));
          Assert.IsFalse(AdsSegmentService.TryExtractCampaign(Data("Non-organic", null), out _));
          Assert.IsFalse(AdsSegmentService.TryExtractCampaign(Data(null, "TJ_01"), out _));
          Assert.IsFalse(AdsSegmentService.TryExtractCampaign(null, out _)); }

        [Test] public void Decide_KeepsFirstCampaign()
        { Assert.AreEqual(A.Ignore, AdsSegmentService.DecideCampaignAction("TJ_01", "HIGHADS_02", true, false)); }

        [Test] public void Decide_EmptyIncoming_Ignore()
        { Assert.AreEqual(A.Ignore, AdsSegmentService.DecideCampaignAction("", "", true, false)); }

        [Test] public void OnCampaign_BeforeFirebaseReady_OnlySaves()
        { Assert.AreEqual(A.SaveOnly, AdsSegmentService.DecideCampaignAction("", "TJ_01", false, false)); }

        [Test] public void OnCampaign_WhileFetching_MarksRefetch()
        { Assert.AreEqual(A.SaveSetAndMarkRefetch, AdsSegmentService.DecideCampaignAction("", "TJ_01", true, true)); }

        [Test] public void OnCampaign_Ready_Refetches()
        { Assert.AreEqual(A.SaveSetAndRefetch, AdsSegmentService.DecideCampaignAction(null, "TJ_01", true, false)); }
    }
}
```

- [ ] **Step 2: Chạy test → fail** — `refresh_unity` → `read_console`: lỗi compile `AdsSegmentService` không tồn tại.
- [ ] **Step 3: Implement `AdsSegmentService`** theo Interfaces ở trên.
- [ ] **Step 4: Chạy test → pass** — `run_tests` EditMode filter `HeroTower.Tests.AdsSegment`: 17/17 pass; console không error.
- [ ] **Step 5: Báo file** — `Ads/AdsSegmentService.cs`, test file (+ .meta).

---

### Task 3: Móc nối vào `ManagerAds`, `AppsFlyerManager`, `AdsCountDownManager`

**Files:**
- Modify: `Assets/_Game/Ads/ManagerAds.cs` (M1–M9, số dòng tại thời điểm viết plan)
- Modify: `Assets/_Game/Ads/AppsFlyerManager.cs:62-68` (A1)
- Modify: `Assets/_Game/Ads/AdsCounDownManager.cs:109-111`

**Interfaces:**
- Consumes: `AdsSegmentService.FetchAndActivateAsync()`, `OnConversionData(string)`, `CanShowAppOpen/CanShowBanner/CanShowInter/CanShowRewarded`, `ConfigChanged`, `Current.StartDelaySec/InterstitialIntervalSec` (Task 2/1).

Mỗi dòng thêm/sửa trong `ManagerAds.cs` / `AppsFlyerManager.cs` kết thúc bằng hoặc đứng sau comment `// [AdsSegment]`.

- [ ] **Step 1: `ManagerAds.cs` — M1 `InitRemoteConfig` (:883)**: thay `FirebaseRemoteConfig.DefaultInstance.FetchAndActivateAsync()` bằng `AdsSegmentService.FetchAndActivateAsync()`; phần `.ContinueWithOnMainThread(...)` giữ nguyên.
- [ ] **Step 2: M2 `ShowAppOpen` (:700)**: thêm `if (!AdsSegmentService.CanShowAppOpen) return;` **ngay sau** khối `if (isFirstOpen == 0) {...}`.
- [ ] **Step 3: M3 `ShowAppOpenAdMax` (:819)**: thêm `if (!AdsSegmentService.CanShowAppOpen) return;` sau `if (isMarketing) return;`.
- [ ] **Step 4: M4 `ShowBanner` (:404)**: thêm `if (!AdsSegmentService.CanShowBanner) return;` sau `if (isMarketing) return;`.
- [ ] **Step 5: M5 `ShowMRecAds` (:1028)**: thêm `if (!AdsSegmentService.CanShowBanner) return;` sau `if (isMarketing) return;`.
- [ ] **Step 6: M6 `CanShowInter` (:501)**: đổi thành `public bool CanShowInter() => AdsSegmentService.CanShowInter && (NativeInterReady() || CanShowInterstitialMax()); // [AdsSegment]`.
- [ ] **Step 7: M7 `ShowInterside` (:469)**: thêm `if (!AdsSegmentService.CanShowInter) return;` sau `if (isMarketing ) return;`.
- [ ] **Step 8: M8 `ShowRewarded` (:508)**: sau khối `if (isMarketing) {...}` thêm `if (!AdsSegmentService.CanShowRewarded) { callback?.Invoke(false); return; }`.
- [ ] **Step 9: M9**: trong `Awake` (:68) sau `ins = this;` thêm `AdsSegmentService.ConfigChanged += OnAdsSegmentConfigChanged;`; trong `OnDestroy` (:1144) trong khối `if (ins == this)` thêm `AdsSegmentService.ConfigChanged -= OnAdsSegmentConfigChanged;`; thêm `private void OnAdsSegmentConfigChanged()` (đặt cạnh `OnDestroy`, trong `#region` riêng `AdsSegment`): `!AdsSegmentService.CanShowBanner` → `HideBanner()`; ngược lại nếu `!isAdsShowing && SceneManager.GetActiveScene().name != LoadingSceneName` → `ShowBanner()`.
- [ ] **Step 10: A1 `AppsFlyerManager.onConversionDataSuccess` (:62)**: thêm `AdsSegmentService.OnConversionData(conversionData); // [AdsSegment]` sau dòng `Debug.LogError` hiện có.
- [ ] **Step 11: `AdsCountDownManager.StartCooldown` (:109)**: `_remainingTime = isFirstOpenTime ? AdsSegmentService.Current.StartDelaySec : AdsSegmentService.Current.InterstitialIntervalSec;` (giữ guard `ManagerAds.ins == null` phía trên).
- [ ] **Step 12: Verify compile + test** — `refresh_unity` → `read_console` không error; `run_tests` EditMode: toàn bộ pass (gồm 17 test AdsSegment). `grep -n "\[AdsSegment\]" Assets/_Game/Ads/ManagerAds.cs Assets/_Game/Ads/AppsFlyerManager.cs` → liệt kê đủ M1–M9, A1.
- [ ] **Step 13: Self-review** đối chiếu spec §4.3–4.5 và Review Focus #5 (banner không hiện khi `isAdsShowing` hoặc scene Loading).
- [ ] **Step 14: Báo file** — liệt kê từng chỗ sửa theo dòng thực tế sau khi sửa (M1–M9, A1, AdsCountDownManager) + checklist test thiết bị (spec §6) + việc MKT trên Console (spec §8).
