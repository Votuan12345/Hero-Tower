# Unified Ads Flow + Level Set theo Remote + EndCard Max → Native — Design

Ngày: 2026-10-23. Nhánh `relic-system`. Không commit (user tự commit, chỉ báo file đã đổi).

## 1. Mục đích

Bỏ việc chia user Normal / TapJoy (trước đây dựa vào campaign AppsFlyer; AppsFlyer đã bị xoá, thay bằng Adjust chỉ log). Từ bản này:

- Mọi user chạy **chung một luồng quảng cáo** (= luật Normal cũ).
- **Bộ level** (Normal / TapJoy) vẫn có 2 bộ, nhưng chọn bằng **một biến Remote Config**, không theo loại user.
- **Event Firebase bắn chung**, không phân biệt bộ level.
- **EndCard** dùng lại, nhưng là chuỗi **Max → Native** cho Inter.

Lý do: bỏ phụ thuộc attribution (không còn AppsFlyer), đơn giản hoá ads, vẫn giữ khả năng đổi bộ level từ Console.

## 2. Quyết định (user đã chốt)

| # | Quyết định |
|---|---|
| U1 | Một luồng ads chung = luật Normal cũ: AOA bỏ qua lần mở app đầu tiên (như code hiện tại); không Inter ở level 1 (`progressLevelId >= 1`); Inter khi bấm Home / Replay (InGameUI); **không còn Backup Inter** (chạm node); cooldown bonus sau RV lấy từ Remote; offer RemoveAds như cũ; Video Meter theo luật Normal (level ≥ 5, mỗi ngày 1 lần). |
| U2 | Remote Config chỉ còn: `ads_start_delay_sec`, `ads_interstitial_interval_sec`, `Inter_Rewarded_Cooldown_Bonus`, `Inter_Skip_After_Rewarded_At_EndGame` (giữ như hiện tại), và key mới `level_set`. |
| U3 | **Bỏ hẳn** `ads_enabled`, `ads_interstitial_enabled`, `ads_rewarded_enabled`, `ads_backup_inter_enabled`. Ads chỉ bị chặn bởi RemoveAds / `isMarketing` như code hiện có (Rewarded vẫn xem được khi RemoveAds; marketing vẫn tự trả thưởng). |
| U4 | Bộ level theo Remote `level_set`; khi giá trị đổi, chỉ áp dụng ở **level mới tiếp theo** (chơi lại / hồi sinh không đổi). |
| U5 | QA build (`QA_SEGMENT`) cho chọn bộ Normal / TapJoy, **đè** lên Remote. |
| U6 | Firebase: chỉ `level_start` / `level_complete` / `level_fail` cho cả 2 bộ (bỏ `level_tj_*`); `rewarded_ad_complete` **bỏ** tham số `level_type` (còn `level_id`, `placement`). |
| U7 | EndCard **chỉ cho Inter**, Reward giữ nguyên. Có Max → hiện Max, đóng Max xong nếu Native sẵn sàng thì hiện Native, không có thì thôi. Không có Max → chỉ hiện Native (fallback hiện có). Giữa 2 quảng cáo: banner ẩn, bật lớp phủ đen. |
| U8 | Mọi chỗ sửa trong `ManagerAds.cs` phải gắn tag `// [AdsSegment]` hoặc `// [EndCard]` để user review. |
| U9 | Hướng làm A (user chọn): dọn gọn — xoá `AdsScenario`, viết luật Normal trực tiếp; EndCard là lớp riêng `AdsEndCardFlow`, ManagerAds chỉ có vài dòng hook. |

## 3. Các hướng đã cân nhắc

- **A — Dọn gọn, EndCard tách lớp (CHỌN).** Code còn một luồng, ManagerAds ít dòng sửa, dễ review. Đổi lại đụng nhiều file hơn.
- **B — Sửa ít nhất** (giữ `AdsScenario`, `Current` luôn Normal, key cũ để không dùng). Diff nhỏ nhưng để lại nhiều code chết gây hiểu nhầm.
- **C — Như A nhưng EndCard viết thẳng trong ManagerAds.** ~80–100 dòng rải rác trong ManagerAds, khó review. Loại.

## 4. Thiết kế

### 4.1 Remote config (`AdsSegmentConfig`, `AdsSegmentService`)

- `AdsSegmentConfig` còn 3 trường: `StartDelaySec` (`ads_start_delay_sec`, mặc định 45, min 0), `InterstitialIntervalSec` (`ads_interstitial_interval_sec`, mặc định 45, min 1), `LevelSet` (`level_set`, chuỗi, mặc định `"normal"`).
  - `level_set` hợp lệ: `normal` / `tapjoy` (không phân biệt hoa thường, trim). Giá trị khác / rỗng → `normal` + `Debug.LogWarning` (cùng kiểu với ParseBool/ParseInt hiện có).
  - JSON cũ trong PlayerPrefs `AdsSegment_Config` có thêm trường cũ → `JsonUtility` bỏ qua, không cần migrate.
- `AdsSegmentService`: bỏ toàn bộ campaign (`CampaignProperty`, `SavedCampaign`, `OnConversionData`, code comment `HandleConversionData`, `TryExtractCampaign`, `DecideCampaignAction`, `CampaignAction`, `_refetchPending`/`RefetchAsync`, `ToUserPropertyValue`, `MaxUserPropertyLength`, `EditorBuildConversionJson`); bỏ `CanShowAppOpen/Banner/Inter/Rewarded`, `IsBackupInterEnabled`. Không còn `SetUserProperty(Campaign_Name)`.
  - Giữ: `Current`, `FetchAndActivateAsync` (SetDefaults → `FetchAsync(TimeSpan.Zero)` → Activate → Apply, lưu PlayerPrefs), `ConfigChanged`, QA config override, các hàm Editor còn dùng.
  - Key PlayerPrefs `AdsSegment_Campaign` cũ: không đọc nữa (để nguyên, không xoá — vô hại).
- `Inter_Rewarded_Cooldown_Bonus`, `Inter_Skip_After_Rewarded_At_EndGame`: giữ nguyên như hiện tại trong ManagerAds (không chuyển vào AdsSegmentConfig).

### 4.2 Bộ level (`LevelSetService`, `LevelSetSelector`)

- Nguồn chọn bộ = giá trị **Remote thật** (`RemoteCurrent.LevelSet`, lộ ra qua property mới ví dụ `AdsSegmentService.RemoteLevelSet`) — giá trị đã lưu từ lần fetch gần nhất; lần cài đầu chưa fetch → `normal`. **Không** đọc qua `Current`, vì trong bản QA `Current` trả về cấu hình QA (đè 2 biến thời gian) và sẽ kéo theo `LevelSet` sai. Đè bộ level trong QA chỉ qua `LevelSetService.QaOverride`; phần đè cấu hình ads của QA không ghi/sửa `LevelSet`. *(Quyết định của Claude.)* Level 1 hai bộ giống nhau nên lần mở đầu chạy Normal là chấp nhận được.
- `ApplyAtCheckpoint(progressId)` giữ cơ chế hiện tại: `ResolveCheckpoint(active, remote, qaOverride, forceApply, lastLoadedProgressId, progressId)` — tham số `locked` đổi thành giá trị Remote (`LevelSet`, không nullable). Remote đổi giữa level → áp dụng ở level mới tiếp theo hoặc lần load đầu của session; restart / revive giữ bộ cũ.
- Bỏ: `Locked`, `IsLocked`, `OnLocked`, `IsAttributionDone`, `NotifyAttributionSuccess/Failed`, `TryLock`, key `LevelSet_Saved`, `TapJoyCampaignMarker`, `IsTapJoyCampaign`, `TryResolve`. Key PlayerPrefs `LevelSet_Saved` cũ không đọc nữa.
- Giữ: `Active`, Editor override (`LevelSetDebugWindow`), QA override (`QaOverride`, `SetQaOverride`, áp dụng ở mọi lần load như hiện tại; xoá override → về Remote ở lần load kế).
- `GameManager.LevelDatabase` giữ nguyên (TapJoy DB thiếu → Normal + log).

### 4.3 Luồng ads chung (bỏ `AdsScenario`)

Xoá file `AdsScenario.cs` (+ `.meta`). Các chỗ gọi viết thẳng luật Normal:

| Chỗ | Sau khi sửa |
|---|---|
| `GameManager.ShowAdsInter` | `if (_currentLevelId < 1) return;` (chặn level 1), phần còn lại giữ |
| `GameManager.ShowBackupAdsInter`, `HasRewardedAdItem` | Xoá; xoá 2 dòng gọi trong `PlayerController` (dòng ~397, ~416) |
| `InGameUI.OnClickHome / OnClickReplay` | Luôn gọi `ShowAdsInter(...)` (bỏ điều kiện scenario) |
| `AdsCounDownManager.NotifyRewardedFinished` | `_remainingTime += ManagerAds.ins.InterRewardedCooldownBonus;` |
| `AdsOfferManager.NotifyInterstitialShownCount` | Chỉ nhánh Normal (Video Meter theo ngày); bỏ `_interShownThisSession`, `_hasShownVideoMeterThisSession` |
| `AdsOfferRule` | Bỏ `VideoMeterMinLevelTapJoy`, đổi `VideoMeterMinLevelNormal` → `VideoMeterMinLevel`; `ShouldOfferVideoMeter(level, interCount, alreadyShown, hasRemoveAds)` bỏ tham số type |
| `GameManager` log level | `level_start` / `level_complete` / `level_fail` luôn; `rewarded_ad_complete` bỏ `level_type` |
| Comment `DataManager` (~197), `LevelLoader` (~55) | Sửa cho đúng (không còn TapJoy theo session / chọn theo Remote) |

AOA lần mở đầu: code hiện tại đã luôn bỏ qua (`isFirstOpen`) → giữ nguyên.

### 4.4 ManagerAds — hook có tag

| ID | Sửa | Tag |
|---|---|---|
| M1 | Bỏ đăng ký / huỷ `AdsSegmentService.ConfigChanged` và hàm `OnAdsSegmentConfigChanged` (chỉ phục vụ gate banner) | `[AdsSegment]` |
| M2 | `ShowBanner`: bỏ `if (!AdsSegmentService.CanShowBanner) return;` | `[AdsSegment]` |
| M3 | `ShowInterside`: bỏ gate `CanShowInter`; **mở lại khối Max** (Max trước, Native fallback) | `[AdsSegment]` |
| M4 | `CanShowInter()`: bỏ gate `AdsSegmentService.CanShowInter` | `[AdsSegment]` |
| M5 | `ShowRewarded`: bỏ gate `CanShowRewarded` | `[AdsSegment]` |
| M6 | EndCard hooks (mục 4.5): field overlay, tạo `_endCardFlow`, Arm khi show Max, Hidden → thử Native, FailedToDisplay → Cancel, `FinishInterNative` → báo flow, hàm abort khi timeout (Destroy + Finish), nghe `OnAdFullScreenContentOpenedEvent` của `_inter` → báo flow, `OnDestroy` → Dispose | `[EndCard]` |

Các dòng comment `// [EndCard]` cũ (trỏ API cũ) được thay bằng hook mới; dòng `[TapJoyEvent]` (`_rewardedPlaceId`) giữ vì vẫn dùng cho `placement`.

### 4.5 EndCard Max → Native (`AdsEndCardFlow`)

Viết lại `AdsEndCardFlow.cs` (bỏ toàn bộ code comment cũ). Lớp C# thường do ManagerAds sở hữu (tạo trong `InitBridges` hoặc Awake), nhận:
- `MonoBehaviour host` (chạy coroutine timeout),
- `GameObject overlay` (lớp phủ đen; field mới trên ManagerAds, user tạo object và kéo vào; null → bỏ qua phần overlay, flow vẫn chạy),
- `Func<bool> isNativeReady` (`CanShowInterNative`),
- `Action showNative` (`ShowInterNative`),
- `Action abortNative` (ManagerAds: `_inter.Destroy()` rồi `FinishInterNative()` — gọi khi hết timeout).

**Timeout (quyết định của Claude):** hết 3 s mà Native chưa bắn `Opened` → flow gọi `abortNative`: huỷ ad Native (`Destroy`, để không thể mở muộn chồng lên trạng thái "không có ad"), rồi `FinishInterNative()` như bình thường (`isAdsShowing = false`, load lại Native, hiện banner, tắt overlay). Event close/fail đến muộn sau đó bị bỏ qua nhờ cờ `_interNativeShowing` hiện có.

Luồng:
1. **Arm** (trong `ShowInterstitialMax`, ngay trước `MaxSdk.ShowInterstitial`): đánh dấu đang chờ; nếu Native đã sẵn sàng thì bật overlay luôn (tránh lộ game khi Max đóng).
2. **Max Hidden** → `TryShowAfterMax()`:
   - Native sẵn sàng → bật overlay (nếu chưa), giữ `isAdsShowing = true`, banner vẫn ẩn, gọi `showNative`, chạy timeout 3 s chờ Native mở (nghe `OnAdFullScreenContentOpenedEvent`; hết 3 s không mở → coi như lỗi, kết thúc). Trả `true` → ManagerAds **không** `isAdsShowing = false` / `ShowBanner()` ở bước này.
   - Native chưa sẵn sàng → tắt overlay, trả `false` → ManagerAds kết thúc như hiện tại.
3. **Native đóng / show lỗi** (`FinishInterNative`) → flow tắt overlay, hết trạng thái; ManagerAds như hiện tại: `isAdsShowing = false`, `LoadInterNative()`, `ShowBanner()`.
4. **Max FailedToDisplay** → `Cancel()`: tắt overlay, không hiện Native.
5. **Chỉ có Native** (Max không sẵn sàng) → không qua flow, giữ luồng fallback hiện có (không overlay).

Quy tắc:
- Cặp Max + Native = **1 lần Inter**: cooldown và đếm offer đã tính một lần ở `AdsCountDownManager.ShowInterAds` (trước `ShowInterside`), không đếm thêm.
- `isAdsShowing` giữ `true` suốt chuỗi → AOA không chen vào.
- Không áp dụng cho Reward (U7).
- Revenue Native trong chuỗi vẫn log qua `SendRevenueAdmob(adValue, "native_inter")` như hiện tại; event `SHOW_INTER_NATIVE` vẫn bắn.
- `Dispose()` (OnDestroy): dừng timeout, tắt overlay, bỏ đăng ký event.

### 4.6 QA và công cụ debug

- `QaSegmentOverlay`: bỏ các dòng AF Attribution / campaign / rule TJ / Locked; nút chọn bộ **Normal / TapJoy / Auto (Remote)** giữ; hiển thị `level_set` Remote + bộ đang dùng; phần đè cấu hình ads chỉ còn 2 biến thời gian; bỏ "TapJoy sample".
- `QaSegmentDebugLog`: bỏ `AfCallback`, `FirebaseCampaignName`, `DescribeConversion`; giữ `RemoteFetchInfo` + timeline; log mới: RC `level_set`, bộ dùng khi load level.
- `AdsSegmentDebugWindow` (Editor): bỏ campaign / CanShow* / mô phỏng conversion; giữ xem + override config, fetch, clear.
- `LevelSetDebugWindow` (Editor): bỏ dòng Locked / Attribution, giữ override.

### 4.7 Test EditMode

- Xoá: `AdsScenarioTests`, `AdsSegmentCampaignTests`.
- Sửa: `AdsSegmentConfigTests` (3 trường, parse `level_set`), `AdsOfferRuleTests` (bỏ type), `LevelSetSelectorTests` / `LevelSetServiceTests` (Remote thay lock, QA override, checkpoint), `AdsSegmentEditorHooksTests`, `QaSegmentDebugLogTests`, `AdsCooldownRecalcTests` nếu đụng.
- Thêm: test cho `AdsEndCardFlow` phần logic thuần (Arm/TryShowAfterMax/Cancel/timeout) nếu tách được khỏi plugin; plugin không chạy trong Editor nên luồng thật cần test thiết bị.
- Chạy cả có và không define `QA_SEGMENT`.

## 5. Không làm (non-goals)

- Không nối Adjust attribution vào gì cả (`AdjustManager` để nguyên, chỉ log).
- Không đổi luồng Reward, AOA (ngoài bỏ gate), MREC, Banner position.
- Không thêm ad unit ID mới cho EndCard (dùng chung `adInterId`).
- Không migrate / xoá PlayerPrefs cũ (`LevelSet_Saved`, `AdsSegment_Campaign`).

## 6. Rủi ro / lưu ý

- Native dùng làm EndCard thì phải load lại → lần Inter sau thường chỉ có Max (chấp nhận).
- Trước build store vẫn phải đổi ID test trong `Loading.unity` (NativeAds_Summary_2 §3).
- MKT phải tạo key `level_set` trên Console; không tạo thì mọi user chạy Normal.
- Luồng EndCard không chạy được trong Editor (plugin Android) → cần test thiết bị: Max có / không, Native có / không, đóng sớm, mất mạng.

## 7. Để lại cho người làm

- Thời gian timeout chờ Native mở (đề xuất 3 s, hằng số trong `AdsEndCardFlow`).
- Tên field overlay trên ManagerAds (đề xuất `endCardOverlay`).
- Cách tách logic EndCard để test được trong Editor.
