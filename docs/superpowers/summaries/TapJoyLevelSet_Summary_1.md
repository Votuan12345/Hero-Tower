# TapJoy Level Set — Summary 1

Tài liệu tổng kết phiên làm việc 2026-10-09 (nhánh `main`, đã merge `Dev_TapJoy`). Tài liệu riêng cho chủ đề chọn bộ level TapJoy, độc lập với chuỗi `ConversationSummary_*` (Relic) và `AdsSegment_Summary_1.md`.

**Trạng thái:** code đã xong và compile sạch, EditMode **42/42** đạt. **Chưa test trên thiết bị** và **chưa commit** (user tự commit). Còn một số việc chờ quyết định (mục 6).

---

## 1. Quy tắc làm việc

- Tiếng Việt, xưng "mình", gọi user "bạn". Hỏi trước khi code khi chưa chắc.
- Quy trình: brainstorm → spec → plan → thực hiện Native (inline) → review độc lập.
- Không `git commit`. Cuối việc báo danh sách file đã đổi.
- `ManagerAds.cs`, `AppsFlyerManager.cs` là code bên thứ ba: sửa tối thiểu, mỗi chỗ có tag (`// [TapJoyEvent]`, `// [LevelSet]`).
- Unity 6000.0.73f1. MCP: `set_active_instance 6400`. Editor không focus thì Unity hoãn compile.
- File C# giữ CRLF. Một số file Ads trên đĩa là LF — kiểm tra bằng .NET trước khi sửa, đừng tin `grep -c $'\r'` trong Bash.

## 2. Bối cảnh và quyết định

- **Một bản game duy nhất**, không build TapJoy riêng. User chia 2 nhóm qua Remote Config theo `Campaign_Name` (AppsFlyer → User Property → RC condition).
- **Nhóm thường:** bộ level hiện đang phát hành (80 level, database `main` trước merge — commit `14bdaa11`).
- **Nhóm TapJoy:** bộ level TJ (`Data/Configs/TapJoy/`).
- **Remote Config** trả về cả ads config lẫn `level_set`. GD xác nhận (2026-10-09):
  - `level_set` (String), mặc định `normal`.
  - Condition `SEGMENT_TJ_ADS_ON` (`Campaign_Name contains "TJ"`) gán thêm `level_set = tapjoy`.
  - Sau khi xác định TJ thì lưu local, lần mở sau dùng lại.
  - Không đổi bộ level giữa chừng trong session. Khi fetch lỗi, dùng giá trị đã lưu. Chỉ dùng `normal` cho user chưa từng được xác định.

Các quyết định đã duyệt (spec `docs/superpowers/specs/2026-10-09-tapjoy-level-set-design.md`):

| # | Quyết định |
|---|---|
| D1 | Key RC `level_set` = `normal` \| `tapjoy`, mặc định `normal`, điều kiện theo `Campaign_Name` |
| D2 | Lần cài đầu chưa có lựa chọn lưu: chờ tối đa **5 giây** để có campaign và RC. Hết giờ → dùng `normal` cho session này |
| D3 | Đã có lựa chọn lưu → dùng ngay lúc khởi động |
| D4 | Đổi bộ giữa chừng: giữ nguyên số level (`CurrentProgressLevelId`) |
| D5 | Event `level_tj_start/complete/fail` chỉ bắn cho nhóm TJ |
| D6 | Event `level_start/complete/fail` chỉ bắn cho nhóm thường, cùng parameter (`level_id`, `duration`) |
| D7 | `rewarded_ad_complete` bắn cho cả hai nhóm (`level_id`, `level_type`, `placement`) |
| D8 | Timeout tính là fail cho cả hai nhóm |
| D9 | Giữ nguyên `Level_*_N` hiện có |

## 3. Code đã làm

**Logic (namespace `HeroTower.Level`):**
- `Scripts/Gameplay/Level/LevelSetSelector.cs` — enum `LevelSet`, hàm thuần `Parse`, `ResolveStartup`, `Decide`, `ToStoredValue`, `CanPersistRemote`, `IsStartupReady`.
- `Scripts/Gameplay/Level/LevelSetService.cs` — static, trạng thái runtime, PlayerPrefs key `LevelSet_Saved`, `InitializeAsync(5f)` (`Preserve()`), `NotifyCampaignResolved(campaign)`, `ApplyRemote(raw)`, snapshot giá trị lưu lúc khởi động, override test trong Editor (EditorPrefs `LevelSet_EditorOverride`).

**Hook:**
- `Ads/AdsSegmentService.cs`: default `level_set` trong `SetDefaultsAsync`; gọi `LevelSetService.ApplyRemote` trong `ApplyFromRemoteConfig` (trước điều kiện return sớm). Có tag `// [LevelSet]`.
- `Ads/AppsFlyerManager.cs`: `LevelSetService.NotifyCampaignResolved(AdsSegmentService.SavedCampaign)` sau `OnConversionData`. Có tag `// [LevelSet]`.

**GameManager (`Scripts/Manager/GameManager.cs`):**
- Hai field `levelDatabaseNormal`, `levelDatabaseTapJoy`. Property `LevelDatabase` chọn theo `LevelSetService.Active`.
- `Start()` gọi `LevelSetService.InitializeAsync().Forget()` sớm để Home và level đầu dùng cùng bộ.
- `LoadLevelFlowAsync` await `InitializeAsync` rồi tạo `LevelLoader` (`??=`).
- Ba helper event theo nhóm: `LogLevelStartEvent`, `LogLevelCompleteEvent`, `LogLevelFailEvent`.
- `GetMapType` có guard null.

**Debug:** `Scripts/ToolEditor/LevelSetDebugWindow.cs` — `Tools → Level Set Debug`, nút Normal / TapJoy / Tắt override. Đã kiểm tra trong Play (scene `Main`): log `[LevelSet] Editor override: TapJoy` / `Normal`.

**Test:** `Scripts/ToolEditor/Editor/Tests/LevelSet/LevelSetSelectorTests.cs`, namespace `HeroTower.Tests.LevelSetSelection` (đổi vì trùng tên enum). 8 test mới cho logic thuần; tổng EditMode 42/42.

## 4. Dữ liệu và editor

- **Database TJ:** `Data/Configs/LevelDatabase_TapJoy.asset` (đổi từ `LevelDatabase.asset`, GUID `a0d1999760b3af740aee3e0fd18b6fb7` giữ nguyên), 80 entry, `loopStartLevel = 3`.
- **Database thường:** `Data/Configs/LevelDatabase_Normal.asset` (GUID `22b2af9ed43ec8b43809ab0ca36e2dc3`), 80 entry đúng thứ tự database `main` trước merge, `loopStartLevel = 3`.
- Số "81 entry / entry lệch" trước đó là lỗi đếm (lệnh tính cả dòng `m_Script`). Database thường thực tế có đúng 80 entry, đều trong `Levels/`. `Level_F51M` không đưa vào database (không dùng).
- **Prefab `GameManager.prefab`:** đã gắn hai database. Unity khi lưu thêm default cho 3 field đã có trong script nhưng chưa có trong prefab: `leverTutorialManager` (null), `offerPopupDelayAfterWinShown` (1.5), `keyRewardPrefab` (null). **Cần user kiểm tra** `keyRewardPrefab` và `leverTutorialManager` có cần gán không.

## 5. Dọn MapGraph TapJoy (đã làm)

So sánh theo nội dung (`nodes`, `connections`, `enemyPool`) với `Maps/MapGraph_Layout_N`:

- **Level 1–30 (theo số file `Level_N_TJ`):** 23 level đã trỏ về MapGraph gốc trong `Maps/` và xoá MapGraph TJ tương ứng: 1, 2, 3, 4, 5, 6, 7, 8, 11, 12, 13, 16, 19, 20, 21, 22, 23, 24, 26, 27, 28, 29, 30. Giữ unique: 9, 10, 14, 15, 17, 18, 25.
  - Level 7, 17, 18 có ref hỏng sẵn từ `HEAD` (GUID không khớp file hiện có). Đã trỏ lại về `MapGraph_Layout_N_TJ` trước khi kiểm tra trùng. Level 7 trùng với `MapGraph_Layout_71`.
- **Level 31–80:** 42 level giống hệt bản thường cùng số đã trỏ sang `Maps/MapGraph_Layout_N` và xoá MapGraph TJ: 31–40, 46–50, 54–80.
  - **8 level giữ nguyên theo quyết định của user (không xoá):** 41, 42, 43, 44, 45, 51, 52, 53. Nội dung khác bản thường.
- Kết quả: còn 15 MapGraph TJ (8 + 7). Không còn tham chiếu nào tới GUID đã xoá. Ref trong các level TJ không còn hỏng.
- **Prefab MapGraph TJ đã xoá** vẫn còn trong project (orphan). Chưa xoá vì user chưa yêu cầu.

## 6. Việc còn mở

1. **Test thủ công trên máy/thiết bị** (Task 6 của plan): cài mới bấm Play nhiều lần khi đang chờ; campaign TJ về sau 5 giây; đã lưu TJ, RC trả `normal`; đổi bộ giữa chừng giữ tiến độ; log `[LevelSet]`, DebugView event.
2. **Database TJ có 6 slot trỏ tới level không tồn tại** (slot 7, 10, 17, 20, 23, 25 trong danh sách TJ; GUID không có trong project và cũng không có trong `HEAD`). Chưa xử lý. Cần user quyết: bỏ các slot này, hay thay bằng level TJ khác.
3. **Prefab variant `Prefabs/Tayjoy/`** (80 cái): mỗi variant kế thừa từ `Map_LevelN` của **bộ thường**, nên apply override vào gốc sẽ đổi luôn bản thường. User đã chọn không làm. Đề xuất (nếu muốn sau này): nhân bản base riêng `Map_LevelN_TJ` rồi apply vào base đó.
4. **Câu hỏi cho GD:** user TJ đã lưu `tapjoy`, sau đó RC trả `normal` → hiện code đổi bộ ở lần mở kế tiếp (không giữa session). GD muốn giữ `tapjoy` cho user đã có tiến độ không?
5. **Firebase Console** (không do code làm): đăng ký `Campaign_Name`, tạo `level_set` (mặc định `normal`), gán `tapjoy` cho `SEGMENT_TJ_ADS_ON`. GD đã xác nhận, còn chờ triển khai. Lưu ý tài liệu MKT (`Unity_Ads_Segment_Campaign_Remote_Config`) ghi default `ads_start_delay_sec = 60`, `ads_interstitial_interval_sec = 120`, còn code mặc định `90` và `45`. Cần thống nhất để tránh lệch khi RC chưa publish.
6. **Ledger chi tiết:** `.superpowers/sdd/2026-10-09-tapjoy-level-set/progress.md`. Gói review: `review-package.diff` cùng thư mục.

## 7. Lưu ý kỹ thuật cho lần sau

- `manage_asset` của Unity MCP báo lỗi khi rename/move nhưng thực tế vẫn thực hiện. Kiểm tra lại trên đĩa.
- `manage_scriptable_object` patch object reference phải dùng `{"guid": "..."}` trực tiếp, không bọc `{"ref": ...}`.
- Chạy PowerShell với nhiều dòng và nhiều dấu nháy qua tool có thể lỗi wrapper. Ghi script ra file `.ps1` rồi chạy `& 'file.ps1'`, hoặc dùng Edit tool.
- Lệnh `grep -rl` / `Select-String` trên toàn `Assets/` mất hơn 120 giây. Chạy nền và đọc output sau.
- Scene `Loading` không có `GameManager`. Test chọn bộ level phải chạy từ scene `Main`.
- Lần đầu chưa có lựa chọn lưu: game chờ tối đa 5 giây. Đây là thời gian chờ thật, không phải lỗi.
