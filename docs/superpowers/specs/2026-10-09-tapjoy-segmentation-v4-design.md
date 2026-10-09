# TapJoy Segmentation V4 — Level Set + Kịch bản Ads Normal/TapJoy — Design

Ngày: 2026-10-09 · Nhánh: `main` · Trạng thái: **chờ user duyệt spec** · Không commit (user tự commit)

Thay thế phần luồng khởi động / chọn bộ level của [[2026-10-09-tapjoy-level-set-design]] (D2, D3, sơ đồ §3.3). Phần còn giữ từ spec đó: hai database, D4–D9 (event, giữ số level).
Tài liệu nguồn: `Unity_Ads_Segment_Campaign_Remote_Config .docx` (doc gốc, không đổi) và `UNITY_ADS_SEGMENTATION_LEVELSET_Customize_V4_VI.md.docx` (V4). Doc V3 (`..._Customize.md.docx`) **đã bị V4 thay thế, không áp dụng**.

## 1. Mục tiêu

- Giữ kiến trúc của doc gốc: AppsFlyer campaign → User Property `Campaign_Name` → Remote Config condition `SEGMENT_TJ_ADS_ON` (`Campaign_Name contains "TJ"`) → trả ads config + `level_set`. Client **không** tự phân loại theo tên campaign.
- Level 1 dùng chung; bộ level chỉ cần xác định trước Level 2.
- Tách kịch bản ads theo bộ level: **Normal** và **TapJoy**.
- Không đổi bộ level giữa một level đang chơi; đã xác định thì khoá theo install.

## 2. Quyết định đã chốt

| # | Quyết định |
|---|---|
| S1 | Giữ `Campaign_Name` + condition `contains "TJ"` trên Console. Client không kiểm tra chữ "TJ". |
| S2 | Giá trị gửi `SetUserProperty("Campaign_Name")` **cắt còn 36 ký tự đầu** (giới hạn value của Firebase Analytics; dài hơn bị Firebase bỏ). Local vẫn lưu tên đầy đủ. Ví dụ campaign thật `TJ_CPE_DR_com.count.conquer.hero.power_AND` (42 ký tự) → gửi `TJ_CPE_DR_com.count.conquer.hero.pow`. |
| S3 | Level 1 dùng chung. **Bỏ thời gian chờ 5 giây** trước Level 1. |
| S4 | Chưa xác định (**Unresolved**) → chơi Normal **tạm thời**, không lưu, không khoá. Mở game lần sau vẫn Unresolved cho tới khi xác định được. |
| S5 | Khoá **Normal**: AppsFlyer trả thành công **không có campaign hợp lệ** (organic, hoặc campaign rỗng/none/organic/unknown/null) → khoá ngay, không cần RC. Có campaign hợp lệ → khoá theo `level_set` của RC từ **lần fetch đã mang `Campaign_Name`**: `normal` → khoá Normal. |
| S6 | Khoá **TapJoy**: lần fetch đã mang `Campaign_Name` trả `level_set = tapjoy`. |
| S7 | Đã khoá (Normal hoặc TapJoy) thì **không đổi nữa** trong install đó, kể cả RC trả khác, fetch lỗi, AppsFlyer gọi lại. |
| S8 | AppsFlyer **lỗi** (`onConversionDataFail`) → vẫn Unresolved, **không** khoá Normal. |
| S9 | Bộ đang dùng chỉ đổi ở **mốc level**: load một level có số tiến độ khác level đã load trước đó trong session (level mới sau khi thắng), hoặc level đầu tiên của mỗi lần mở game. **Không** đổi khi chơi lại (Restart) hay Revive cùng level. |
| S10 | User cũ cập nhật bản mới: không xử lý riêng, đi luồng Unresolved như mọi user (GD chọn). User TJ cũ có thể chuyển sang bộ TJ ở mốc level kế tiếp. |
| S11 | Rewarded **độc lập** với `ads_enabled` (giữ như hiện tại, GD xác nhận). |
| S12 | Kịch bản ads chọn theo **bộ đang dùng** (`LevelSetService.Active`): Unresolved = Normal tạm thời. Chi tiết §5. |
| S13 | Default trong app = giá trị Normal: `ads_enabled = true`, `ads_interstitial_enabled = true`, `ads_rewarded_enabled = true`, `ads_start_delay_sec = 90`, `ads_interstitial_interval_sec = 120`. `ads_backup_inter_enabled` giữ default `false`. |
| S14 | `level_set` không hợp lệ (rỗng, sai chính tả, giá trị lạ) → coi như `normal` + `LogWarning`. Thiếu asset database TJ trong `GameManager` → dùng Normal + `LogError`. |
| S15 | Thêm test EditMode kiểm tra 2 database: đủ 80 entry, không slot null. |

## 3. Trạng thái bộ level

```
                ┌──────────────────────────────────────────────┐
 Mở game ──►   có LevelSet_Saved? ── có ──► LOCKED(saved)      │  Active = saved ngay từ đầu
                └─ không ──► UNRESOLVED                         │  Active = Normal (tạm thời)
                                 │
   AppsFlyer success, không có campaign hợp lệ ──► lock Normal (S5)
   AppsFlyer success, có campaign ──► chờ RC từ fetch đã mang Campaign_Name
                                 ├─ level_set = tapjoy ──► lock TapJoy (S6)
                                 └─ level_set khác     ──► lock Normal (S5)
   AppsFlyer fail / chưa về / offline ──► vẫn UNRESOLVED (S8)

 LOCKED: lưu PlayerPrefs `LevelSet_Saved` ngay khi khoá; không bao giờ ghi đè (S7).
 Active chỉ chuyển sang giá trị đã khoá ở mốc level kế tiếp (S9).
```

"Fetch đã mang `Campaign_Name`" = lúc gọi `FetchAsync`, property đã được set: hoặc từ campaign đã lưu (lần mở sau), hoặc AppsFlyer đã báo campaign trước khi fetch bắt đầu. Kết quả của fetch bắt đầu trước khi có campaign là cũ, bỏ qua cho việc khoá (vẫn dùng cho ads config như hiện tại).

## 4. Thay đổi code — Level Set

### 4.1 `LevelSetSelector` (thuần, có test)
- `Parse(raw)`: giữ; giá trị lạ → Normal (log ở service).
- Bỏ `Decide`/`CanPersistRemote`/`ResolveStartup`/`IsStartupReady` cũ, thay bằng:
  - `IsValid(raw)` — chỉ `normal`/`tapjoy` (không phân biệt hoa thường, trim).
  - `TryResolve(bool attributionDone, bool hasCampaign, bool freshRemoteReceived, string remoteRaw, out LevelSet set)` — trả true khi khoá được theo S5/S6.
  - `IsRemoteFresh(bool campaignPropertySetAtFetchStart, bool campaignResolvedAtFetchStart)` — thay `IsRemoteAfterCampaign`.
  - `ShouldApplyAtCheckpoint(int lastLoadedProgressId, int progressId)` — true khi `lastLoadedProgressId < 0` (level đầu của session) hoặc khác `progressId`.

### 4.2 `LevelSetService` (static)
- State: `_locked` (`LevelSet?`), `_active`, `_attributionDone`, `_hasCampaign`, `_freshRemoteReceived`, `_freshRemoteRaw`.
- Khởi tạo lười (lần truy cập đầu): đọc `LevelSet_Saved`; có giá trị hợp lệ → `_locked = _active = saved`; không → Unresolved, `_active = Normal`. Nhờ vậy scene Loading (AOA) cũng thấy đúng bộ đã khoá.
- Đã có campaign lưu từ lần mở trước (`AdsSegmentService.SavedCampaign` khác rỗng) → coi như `_attributionDone = true`, `_hasCampaign = true` ngay khi khởi tạo: chỉ cần một fetch fresh là khoá được, không phải chờ AppsFlyer callback của lần mở này.
- `NotifyAttributionSuccess(string savedCampaign)` (thay `NotifyCampaignResolved`) → `_attributionDone = true`, `_hasCampaign`, thử khoá.
- `NotifyAttributionFailed()` → chỉ log, **không** đổi `_attributionDone` (S8).
- `ApplyRemote(raw, bool fresh)` → nếu `fresh` thì lưu `_freshRemoteRaw`, thử khoá. Không khoá khi đã khoá (S7).
- Thử khoá thành công → `Save` + log `[LevelSet] Locked: X (source)`. **Không đổi `_active` ngay.**
- `ApplyAtCheckpoint(int progressId)` → gọi từ GameManager trước khi resolve config; nếu `ShouldApplyAtCheckpoint` và `_locked` có giá trị khác `_active` → `_active = _locked`, log `[LevelSet] Switched to X at level N`. Ghi `_lastLoadedProgressId = progressId`.
- Bỏ `InitializeAsync` / chờ 5 giây / `_initTask`.
- Editor override (EditorPrefs `LevelSet_EditorOverride`) giữ: có override thì `_active` = override, không khoá, không lưu.
- `level_set` không hợp lệ → `LogWarning`, coi như `normal` (S14).

### 4.3 `AdsSegmentService`
- `campaignPropertySetAtFetchStart = !string.IsNullOrEmpty(SavedCampaign)` (đã set property từ campaign lưu) — tính ngay trước `FetchAsync`, cùng chỗ với `campaignResolvedAtFetchStart` hiện tại. Truyền `fresh = IsRemoteFresh(...)` vào `LevelSetService.ApplyRemote`. (Sửa lỗi: lần mở sau của user Unresolved có campaign lưu, fetch trước khi AppsFlyer callback về vẫn là fresh.)
- Hàm thuần `ToUserPropertyValue(string campaign)` → trim, cắt 36 ký tự. Dùng ở **cả hai** chỗ `SetUserProperty(CampaignProperty, …)`.
- `OnConversionData` → gọi `LevelSetService.NotifyAttributionSuccess(SavedCampaign)` (thay `NotifyCampaignResolved`), vẫn trước khi refetch.
- Default `level_set = normal` trong `SetDefaultsAsync` giữ.

### 4.4 `AppsFlyerManager` (bên thứ ba, tag `// [LevelSet]`)
- `onConversionDataFail` → `LevelSetService.NotifyAttributionFailed()` (thay dòng `NotifyCampaignResolved` mình thêm hôm nay, vì dòng đó sẽ khoá Normal sai theo S8).

### 4.5 `GameManager`
- Bỏ `LevelSetService.InitializeAsync()` ở `Start` và `await` ở `LoadLevelFlowAsync`.
- `LoadLevelImmediateAsync`: trước `ResolveConfigLevelId` gọi `LevelSetService.ApplyAtCheckpoint(progressLevelId)`, rồi `_levelLoader.SetDatabase(LevelDatabase)`.
- `LevelDatabase`: `Active == TapJoy && levelDatabaseTapJoy != null` → TJ; TJ mà asset null → `LogError` một lần + Normal (S14).
- Restart / Revive dùng cùng `progressLevelId` → `ApplyAtCheckpoint` không đổi bộ (S9).

### 4.6 `LevelLoader`
- `_database` bỏ `readonly`; thêm `SetDatabase(LevelDatabaseSO db)`. Không đổi gì khác.

## 5. Kịch bản Ads Normal / TapJoy

| Mục | Normal (cả Unresolved) | TapJoy |
|---|---|---|
| AOA lần mở đầu (first open) | **Không hiện** | Hiện (thực tế lần cài đầu chưa khoá nên theo Normal — đã chấp nhận) |
| AOA mở game lần sau / Resume | Hiện | Hiện |
| Banner | Xuyên suốt | Xuyên suốt |
| Inter đầu tiên | **Không bắn trong/sau Level 1** (từ end Level 2) + chờ `ads_start_delay_sec` | Từ end Level 1 + chờ `ads_start_delay_sec` |
| Inter tiếp | Mỗi `ads_interstitial_interval_sec` (time on screen), end level win/lose | Như Normal |
| Backup Ads | Theo inter (cùng chặn Level 1) | Theo inter |
| IAP Remove Ads | Từ level 5, 1 lần/ngày, inter thứ 2 trong ngày | Như Normal |
| Video Meter | Từ **level 5**, **1 lần/ngày**, inter thứ **3 trong ngày** | Từ level 3, 1 lần/session, inter thứ 3 trong session |
| Rewarded | Không phụ thuộc `ads_enabled` | Như Normal |

Mọi công tắc/thời gian vẫn lấy từ RC (`AdsSegmentConfig`). Kịch bản chỉ quyết định 3 điểm khác nhau.

### 5.1 Code
- **`AdsScenario`** (file mới `Ads/AdsScenario.cs`, thuần, có test): `enum AdsScenarioType { Normal, TapJoy }`, `From(LevelSet)`, và các luật:
  - `SkipAppOpenOnFirstOpen(type)` → Normal: true.
  - `AllowsInterAtLevel(type, int progressLevelId)` → Normal: `progressLevelId >= 1`; TapJoy: luôn true.
- **`AdsOfferRule`**: `ShouldOfferVideoMeter` nhận `AdsScenarioType`; Normal dùng `VideoMeterMinLevelNormal = 5`, số inter **trong ngày**, cờ **đã hiện hôm nay**; TapJoy giữ luật cũ (3, session). Remove Ads không đổi.
- **`AdsOfferManager`**: Normal → truyền `newCount` (trong ngày) + `PlayerData.HasShownVideoMeterOfferToday`, đánh dấu `DataManager.MarkVideoMeterOfferShownToday()`; TapJoy → như hiện tại.
- **`DataManager`**: mở lại `MarkVideoMeterOfferShownToday()` (đang comment ở dòng 194).
- **`GameManager.ShowAdsInter` / `ShowBackupAdsInter`**: chặn khi `!AdsScenario.AllowsInterAtLevel(...)` với `_currentLevelId`.
- **`ManagerAds.ShowAppOpen`** (tag `// [AdsSegment]`): mở lại khối `isFirstOpen` nhưng chỉ `return` khi `SkipAppOpenOnFirstOpen`; cờ `isFirstOpen` luôn được đánh dấu ở lần gọi đầu.
- **`AdsSegmentConfig`**: đổi default theo S13; sửa test `Default_Values`, `RemoteDefaults_Types`, `Parse_InvalidNumbers_UseDefault`.

## 6. Event

Không đổi so với hiện tại: `level_tj_*` cho TapJoy, `level_*` cho Normal, `rewarded_ad_complete` có `level_type = normal|tapjoy` — theo **bộ đang dùng** tại thời điểm bắn (Unresolved = `normal`). Thêm log `[LevelSet]` khi khoá và khi chuyển bộ để QA đối chiếu.

## 7. Test EditMode

- `LevelSetSelectorTests`: viết lại theo §4.1 — `IsValid`; `TryResolve` (organic khoá Normal, campaign + fresh tapjoy/normal, chưa fresh → không khoá, chưa có attribution → không khoá); `IsRemoteFresh`; `ShouldApplyAtCheckpoint` (level đầu session, level mới, cùng level).
- `AdsSegmentCampaignTests`: `ToUserPropertyValue` — campaign thật 42 ký tự → 36 ký tự bắt đầu `TJ_`; chuỗi ngắn giữ nguyên; trim.
- `AdsScenarioTests` (mới): first open, inter theo level cho 2 kịch bản.
- `AdsOfferRuleTests`: thêm case Video Meter Normal (level 4/5, inter ngày 2/3, đã hiện hôm nay).
- `AdsSegmentConfigTests`: cập nhật default.
- `LevelDatabaseValidationTests` (mới): load 2 database qua `AssetDatabase`, đủ 80 entry, không null (S15).

## 8. Test thiết bị (QA)

1. Cài mới, organic → Level 1 vào ngay; log `Locked: Normal`; Level 2 Normal; không AOA lần đầu; không inter sau Level 1.
2. Cài mới từ campaign TJ (tên thật 42 ký tự) → DebugView có `Campaign_Name` = 36 ký tự; log `Locked: TapJoy`; Level 2 là bộ TJ; inter có thể bắn sau Level 1.
3. Campaign TJ về chậm (sau khi đã sang Level 2 Normal tạm thời) → không đổi giữa level; level kế tiếp sau khi thắng chuyển sang TJ.
4. Offline lần đầu → chơi Normal tạm thời; tắt mở lại có mạng → khoá đúng.
5. Đã khoá TapJoy, RC trả `normal` / offline → vẫn TapJoy.
6. Restart / Revive không đổi bộ.
7. User cũ có tiến độ cập nhật bản mới → Unresolved → khoá theo attribution (S10).
8. Normal: Video Meter từ level 5, 1 lần/ngày sau inter thứ 3 trong ngày. TapJoy: level 3, 1 lần/session.

## 9. Firebase Console (MKT)

- Default: `level_set = normal`; ads keys theo giá trị Normal (S13) — để Console và default trong app khớp nhau.
- Condition `SEGMENT_TJ_ADS_ON` (`Campaign_Name contains TJ`): `level_set = tapjoy` + ads TapJoy (ví dụ `ads_start_delay_sec = 45`, `ads_interstitial_interval_sec = 45`).
- Condition NOADS (nếu có) chỉ gán ads keys, **không** gán `level_set`.
- Kiểm tra DebugView có `Campaign_Name` sau khi cài từ campaign TJ.

## 10. Rủi ro đã biết

- Firebase chưa kịp áp `Campaign_Name` vào lần fetch → user TJ có thể bị khoá Normal nhầm (S5, đã chấp nhận).
- Hai campaign khác nhau cùng 36 ký tự đầu sẽ trùng giá trị property. Condition chỉ dùng `contains "TJ"` nên không ảnh hưởng.
- User TJ cũ (S10) bị đổi nội dung giữa tiến độ — GD chấp nhận.
