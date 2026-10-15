# TapJoy Level Set Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans (Native) to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Một bản game, hai nhóm user (TapJoy / thường) chọn bộ level qua Remote Config `level_set`, mỗi bộ có một `LevelDatabaseSO` riêng, và event Firebase tách theo nhóm.

**Architecture:** Logic chọn bộ là hàm thuần (`LevelSetSelector`, test được bằng EditMode). Trạng thái runtime và lưu PlayerPrefs nằm trong `LevelSetService` (static, như `AdsSegmentService`). `AdsSegmentService` và `AppsFlyerManager` chỉ gọi thêm hook một dòng. `GameManager` chọn database trước khi tạo `LevelLoader` và chọn event theo `LevelSetService.Active`.

**Tech Stack:** Unity 6000.0.73f1, C#, UniTask, Firebase Remote Config / Analytics, Odin Inspector, Unity Test Framework (EditMode).

**Spec:** `docs/superpowers/specs/2026-10-09-tapjoy-level-set-design.md`

**Làm rõ thêm so với spec (đã được duyệt cùng spec):** Quyết định bộ level ở lần cài đầu cần **cả** `campaign` từ AppsFlyer (`NotifyCampaignResolved`) **và** giá trị RC (`ApplyRemote`), hoặc hết 5 giây. Nếu chỉ chờ RC, người TapJoy có thể bị rơi vào `normal` khi campaign chưa về.

## Global Constraints

- Remote Config key: `level_set`, giá trị `normal` | `tapjoy` (so sánh không phân biệt hoa thường, cắt khoảng trắng). Mặc định `normal`.
- Thời gian chờ lần đầu: `5` giây (`InitializeAsync(timeoutSec: 5f)`).
- PlayerPrefs key: `LevelSet_Saved`, giá trị ghi là `normal` hoặc `tapjoy`.
- Event TapJoy: `level_tj_start`, `level_tj_complete`, `level_tj_fail` (chỉ khi `Active == TapJoy`).
- Event thường: `level_start`, `level_complete`, `level_fail` (chỉ khi `Active == Normal`), cùng parameter.
- Giữ nguyên `Level_start_N`, `Level_complete_N`, `Level_fail_N`, `Level_timeout_N` và `rewarded_ad_complete`.
- Log có tiền tố `[LevelSet]`.
- File C# giữ CRLF (file có sẵn đang là CRLF; file mới cũng dùng CRLF).
- Sửa `ManagerAds.cs` và `AppsFlyerManager.cs` (code bên thứ ba): mỗi chỗ sửa có comment `// [LevelSet]`.
- Không `git commit`. Cuối mỗi task báo danh sách file đã đổi.

## Review Focus

1. Lần cài đầu, campaign về sau 5 giây → session đầu chơi `normal`, lần mở sau đúng bộ TJ. (Task 2, test thủ công)
2. Không có campaign (organic) và RC không trả về → `normal`, lưu `normal`. (Task 1 test `Decide`, Task 2)
3. Đã lưu `tapjoy`, RC về `normal` → session này vẫn TJ, lần mở sau về `normal`. (Task 2, test thủ công)
4. PlayerPrefs có giá trị lạ (`"TJ"`, `"tapjoy "`, rỗng) → không exception, rơi về `normal` hoặc giá trị đã chuẩn hoá. (Task 1 test `Parse`)
5. Hai database có `loopStartLevel` khác nhau → vượt số level vẫn lặp đúng trong từng bộ. (Task 5, kiểm tra Inspector)

---

### Task 1: Logic chọn bộ level (thuần)

**Files:**
- Create: `Assets/_Game/Scripts/Gameplay/Level/LevelSetSelector.cs`
- Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/LevelSet/LevelSetSelectorTests.cs`

**Interfaces:**
- Consumes: không có.
- Produces (namespace `HeroTower.Level`):
  - `public enum LevelSet { Normal, TapJoy }`
  - `public static class LevelSetSelector`
    - `public const string RemoteKey = "level_set";`
    - `public const string NormalValue = "normal";`
    - `public const string TapJoyValue = "tapjoy";`
    - `public static LevelSet Parse(string raw)` — `tapjoy` (không phân biệt hoa thường, đã trim) → `TapJoy`; còn lại (null, rỗng, giá trị lạ) → `Normal`.
    - `public static LevelSet ResolveStartup(string savedRaw)` — có `savedRaw` (không rỗng) → `Parse(savedRaw)`; không có → `Normal`.
    - `public static LevelSet Decide(string savedRaw, string remoteRaw)` — có `remoteRaw` (không rỗng) → `Parse(remoteRaw)`; không → `ResolveStartup(savedRaw)`.
    - `public static string ToStoredValue(LevelSet set)` → `"tapjoy"` hoặc `"normal"`.

- [ ] **Step 1: Viết test (fail trước)**

```csharp
[Test] public void Parse_TapJoyVariants() {
    Assert.AreEqual(LevelSet.TapJoy, LevelSetSelector.Parse("tapjoy"));
    Assert.AreEqual(LevelSet.TapJoy, LevelSetSelector.Parse(" TapJoy "));
}
[Test] public void Parse_InvalidFallsBackToNormal() {
    Assert.AreEqual(LevelSet.Normal, LevelSetSelector.Parse(null));
    Assert.AreEqual(LevelSet.Normal, LevelSetSelector.Parse(""));
    Assert.AreEqual(LevelSet.Normal, LevelSetSelector.Parse("TJ"));
    Assert.AreEqual(LevelSet.Normal, LevelSetSelector.Parse("garbage"));
}
[Test] public void ResolveStartup_NoSaved_IsNormal() {
    Assert.AreEqual(LevelSet.Normal, LevelSetSelector.ResolveStartup(null));
    Assert.AreEqual(LevelSet.TapJoy, LevelSetSelector.ResolveStartup("tapjoy"));
}
[Test] public void Decide_RemoteWins_WhenPresent() {
    Assert.AreEqual(LevelSet.Normal, LevelSetSelector.Decide("tapjoy", "normal"));
    Assert.AreEqual(LevelSet.TapJoy, LevelSetSelector.Decide(null, "tapjoy"));
}
[Test] public void Decide_KeepsSaved_WhenRemoteMissing() {
    Assert.AreEqual(LevelSet.TapJoy, LevelSetSelector.Decide("tapjoy", null));
    Assert.AreEqual(LevelSet.Normal, LevelSetSelector.Decide(null, null));
}
[Test] public void ToStoredValue_RoundTrips() {
    Assert.AreEqual(LevelSet.TapJoy, LevelSetSelector.Parse(LevelSetSelector.ToStoredValue(LevelSet.TapJoy)));
    Assert.AreEqual(LevelSet.Normal, LevelSetSelector.Parse(LevelSetSelector.ToStoredValue(LevelSet.Normal)));
}
```

- [ ] **Step 2: Chạy test, xác nhận fail**

Run: Unity Test Runner (EditMode) hoặc `mcp__unityMCP__run_tests`, lọc `LevelSetSelectorTests`.
Expected: FAIL với lỗi `LevelSetSelector` không tồn tại.

- [ ] **Step 3: Implement `LevelSetSelector` và enum `LevelSet`**

Cùng file. Các hàm là static thuần, không đọc PlayerPrefs, không log. Dùng `string.Equals(..., StringComparison.OrdinalIgnoreCase)` sau khi `Trim()`.

- [ ] **Step 4: Chạy test, xác nhận pass**

Expected: toàn bộ `LevelSetSelectorTests` PASS.

- [ ] **Step 5: Báo file đã đổi** (không commit).

---

### Task 2: Trạng thái runtime và lưu PlayerPrefs

**Files:**
- Create: `Assets/_Game/Scripts/Gameplay/Level/LevelSetService.cs`

**Interfaces:**
- Consumes: `LevelSet`, `LevelSetSelector.*` (Task 1).
- Produces (namespace `HeroTower.Level`, static class `LevelSetService`):
  - `public static LevelSet Active { get; }` — bộ đang dùng cho session này. Mặc định `Normal` trước khi `InitializeAsync` xong.
  - `public static UniTask InitializeAsync(float timeoutSec = 5f)` — gọi một lần đầu game (idempotent: lần sau trả về ngay).
  - `public static void NotifyCampaignResolved()` — gọi khi AppsFlyer trả conversion data (mọi kết quả, kể cả organic).
  - `public static void ApplyRemote(string rawRemote)` — gọi mỗi khi RC activate xong, kể cả khi giá trị không đổi. Cập nhật giá trị lưu, **không** đổi `Active` trong session hiện tại.

Hành vi:
- Lần mở có giá trị lưu (`LevelSet_Saved`): `Active = ResolveStartup(saved)`, trả về ngay, không chờ.
- Lần đầu (không có giá trị lưu): chờ đến khi `_campaignResolved && _remoteReceived` hoặc hết `timeoutSec`. Sau đó `Active = Decide(null, _remoteReceived ? _remoteRaw : null)` và lưu `Active`.
- `ApplyRemote` luôn lưu `Decide(savedRaw, rawRemote)` vào PlayerPrefs.

- [ ] **Step 1: Implement**

Dùng `UniTask.WhenAny(UniTask.WaitUntil(...), UniTask.Delay(TimeSpan.FromSeconds(timeoutSec)))`. Ghi PlayerPrefs bằng `PlayerPrefs.SetString` rồi `PlayerPrefs.Save()`. Log `Debug.Log($"[LevelSet] Active={Active}, saved={saved}, remote={_remoteRaw}, campaignResolved={_campaignResolved}")` tại thời điểm quyết định.

- [ ] **Step 2: Xác nhận không lỗi compile** (không có test EditMode cho phần này: static + PlayerPrefs + timeout. Được kiểm tra thủ công ở Task 6.)

Run: `mcp__unityMCP__refresh_unity` (compile: request), rồi `read_console` (types: error). Expected: không có lỗi mới.

- [ ] **Step 3: Báo file đã đổi** (không commit).

---

### Task 3: Hook vào ads và AppsFlyer

**Files:**
- Modify: `Assets/_Game/Ads/AdsSegmentService.cs` — `FetchAndActivateAsync` (thêm default `level_set`) và `ApplyFromRemoteConfig` (gọi `LevelSetService.ApplyRemote`).
- Modify: `Assets/_Game/Ads/AppsFlyerManager.cs:68` — thêm `LevelSetService.NotifyCampaignResolved(); // [LevelSet]` sau dòng `AdsSegmentService.OnConversionData(conversionData);`.

**Interfaces:**
- Consumes: `LevelSetService.ApplyRemote(string)`, `LevelSetService.NotifyCampaignResolved()` (Task 2), `LevelSetSelector.RemoteKey` (Task 1).

- [ ] **Step 1: Thêm default vào `SetDefaultsAsync`**

Trong `FetchAndActivateAsync`, sau `rc.SetDefaultsAsync(...)`: lấy dictionary từ `AdsSegmentConfig.CreateDefault().ToRemoteDefaults()`, thêm `LevelSetSelector.RemoteKey → LevelSetSelector.NormalValue`, rồi truyền vào `SetDefaultsAsync`.

- [ ] **Step 2: Gọi `ApplyRemote` trong `ApplyFromRemoteConfig`**

Gọi `LevelSetService.ApplyRemote(rc.GetValue(LevelSetSelector.RemoteKey).StringValue);` **trước** dòng `if (json == Current.ToJson()) return;` để không bị bỏ qua khi config ads không đổi.

- [ ] **Step 3: Hook AppsFlyer** (dòng 68, có tag `// [LevelSet]`).

- [ ] **Step 4: Compile và báo file đã đổi** (`refresh_unity` + `read_console` error). Không commit.

---

### Task 4: GameManager chọn database và event

**Files:**
- Modify: `Assets/_Game/Scripts/Manager/GameManager.cs`
  - Dòng 23: thay `levelDatabase` bằng `levelDatabaseNormal` và `levelDatabaseTapJoy` (`[SerializeField] private LevelDatabaseSO`).
  - Dòng 98: `public LevelDatabaseSO LevelDatabase => LevelSetService.Active == LevelSet.TapJoy ? levelDatabaseTapJoy : levelDatabaseNormal;`
  - Dòng 117 (`Awake`): bỏ dòng `_levelLoader = new LevelLoader(levelDatabase, ...)` (sẽ tạo trong `LoadLevelFlowAsync`).
  - `LoadLevelFlowAsync` (đầu hàm, sau khi tạo `flowToken`): `await LevelSetService.InitializeAsync(); _levelLoader ??= new LevelLoader(LevelDatabase, player, mapParent, entityRoot);`
  - Dòng 253: giữ logic tạo lại loader, đổi `levelDatabase` thành `LevelDatabase`.
  - Dòng 385 (`GetMapType`), 1035–1041 (`ResolveConfigLevelId`): đổi `levelDatabase` thành `LevelDatabase`.
  - Dòng 307 (`StartLevel`), 729 (`HandleLevelFailed`), 820 (timeout), 884 (`TriggerLevelComplete`): thay các lời gọi `LogLevelTj*` và log cũ bằng helper theo nhóm (xem bên dưới). Giữ nguyên `Level_*_N`.

**Interfaces:**
- Consumes: `LevelSetService.Active`, `LevelSetService.InitializeAsync()` (Task 2), `LevelSet` (Task 1).
- Produces (private trong `GameManager`):
  - `private void LogLevelStartEvent()`
  - `private void LogLevelCompleteEvent()`
  - `private void LogLevelFailEvent()`

  Mỗi hàm kiểm tra `LevelSetService.Active`:
  - `TapJoy`: gọi `level_tj_start` / `level_tj_complete` / `level_tj_fail`.
  - `Normal`: gọi `level_start` / `level_complete` / `level_fail`.
  - Tất cả đều có `new Parameter("level_id", _currentLevelId + 1)`, và complete/fail có thêm `new Parameter("duration", GetLevelPlayDurationSec())`.
  - Hàm `LogLevelTjComplete` / `LogLevelTjFail` và logic đo thời gian đã có từ trước được đổi tên/gom vào các hàm trên, không đổi cách tính.

- [ ] **Step 1: Đổi trường và property** (`levelDatabaseNormal`, `levelDatabaseTapJoy`, property `LevelDatabase`).

- [ ] **Step 2: Chuyển khởi tạo `LevelLoader` sang `LoadLevelFlowAsync`** (xem Interfaces).

- [ ] **Step 3: Gom event về ba hàm helper** và thay các điểm gọi (307, 729, 820, 884).

- [ ] **Step 4: Compile.** `refresh_unity` + `read_console` (error). Expected: không có lỗi về `levelDatabase` còn sót (đã đổi hết). Chạy `grep -n "levelDatabase\b" GameManager.cs` để xác nhận không còn tham chiếu trường cũ.

- [ ] **Step 5: Báo file đã đổi** (không commit).

---

### Task 5: Dữ liệu và Inspector (bạn làm, mình kiểm tra)

**Files:**
- Đổi tên: `Assets/_Game/Data/Configs/LevelDatabase.asset` → `LevelDatabase_TapJoy.asset` (giữ GUID, vì hiện đang trỏ 80 level TJ).
- Tạo mới: `Assets/_Game/Data/Configs/LevelDatabase_Normal.asset` (menu `HeroTower/Level/Level Database`).
- Sửa prefab: `Assets/_Game/Prefabs/Manager/GameManager.prefab` — gán `levelDatabaseNormal` và `levelDatabaseTapJoy`, bỏ tham chiếu `levelDatabase` cũ.

**Interfaces:**
- Consumes: `LevelDatabaseSO` (serialize list `levels`, `loopStartLevel`).

- [ ] **Step 1 (bạn):** Đổi tên `LevelDatabase.asset` thành `LevelDatabase_TapJoy.asset` trong Unity (không làm bằng tay ngoài Unity để giữ GUID).
- [ ] **Step 2 (bạn):** Tạo `LevelDatabase_Normal.asset`, thêm 80 level thường theo đúng thứ tự `levelId` 0..79 của bộ đang phát hành. Không thêm `Level_F51M`.
- [ ] **Step 3 (bạn):** Set `loopStartLevel` riêng cho từng database.
- [ ] **Step 4 (bạn):** Gắn hai database vào `GameManager` trong `GameManager.prefab`.
- [ ] **Step 5 (mình kiểm tra):** Đếm entry và xác nhận không lẫn file:

```bash
cd "G:/Project Unity/Hero Tower/Assets/_Game/Data/Configs" && grep -c "{fileID: 11400000, guid: " LevelDatabase_Normal.asset && grep -c "{fileID: 11400000, guid: " LevelDatabase_TapJoy.asset && grep -c "$(grep -m1 '^guid' Levels/Level_F51M.asset.meta | sed 's/guid: //')" LevelDatabase_Normal.asset
```

Expected: `80`, `80`, `0`.

- [ ] **Step 6 (mình kiểm tra):** Giải quyết entry lệch trong database `main` (81 entry, 80 khớp `Levels/`) trước khi chốt số 80 của bộ thường (xem spec mục 7).

---

### Task 6: Xác nhận cuối

- [ ] **Step 1:** Chạy toàn bộ EditMode (`mcp__unityMCP__run_tests`). Expected: `LevelSetSelectorTests` PASS, không test cũ nào fail (ví dụ `AdsSegmentConfigTests`, `AdsOfferRuleTests`).
- [ ] **Step 2:** Compile sạch, `read_console` (error) không có lỗi mới.
- [ ] **Step 3:** Test thủ công theo spec mục 5 (bạn làm trên máy/thiết bị, log `[LevelSet]`):
  - User TJ (campaign hợp lệ) → vào bộ TJ, bắn `level_tj_*`.
  - User thường (organic) → bộ thường, bắn `level_*`.
  - Lần cài đầu mạng chậm → sau 5 giây vào bộ thường; lần mở sau đúng bộ.
  - Đã lưu `tapjoy`, RC đổi `normal` → session này vẫn TJ, lần mở sau về `normal`.
  - Đổi bộ giữa chừng → tiến độ giữ nguyên số level.

---

## Self-Review

1. **Spec coverage:** D1 → Task 1, 3. D2 → Task 2 (có thêm điều kiện campaign). D3 → Task 2 (nhánh có giá trị lưu). D4 → không cần code (tiến độ dùng `CurrentProgressLevelId` sẵn có), kiểm tra ở Task 6. D5–D6 → Task 4. D7 → không đổi. D8 → giữ `HandleLevelTimeUp` gọi `LogLevelFailEvent`. D9 → Task 4 giữ `Level_*_N`. Mục 3.1 (hai database) → Task 5.
2. **Placeholder:** không có TBD. Phần Task 5 Step 6 là việc còn mở ghi trong spec (entry lệch), được kiểm tra có chủ đích.
3. **Nhất quán kiểu:** `LevelSet`, `LevelSetSelector.{RemoteKey, NormalValue, TapJoyValue, Parse, ResolveStartup, Decide, ToStoredValue}`, `LevelSetService.{Active, InitializeAsync, NotifyCampaignResolved, ApplyRemote}`, tên event đúng như doc. Đã đối chiếu với Task 2 và Task 4.
4. **Review Focus:** mục 1 và 3 chỉ kiểm tra thủ công (phụ thuộc Firebase/AppsFlyer thật), đã ghi rõ. Mục 2 và 4 có test. Mục 5 kiểm tra ở Task 5.
5. **Tỉ lệ:** plan ngắn hơn spec, không có thân hàm đầy đủ; chỉ ghi chữ ký và test.

---

**Plan xong, lưu tại `docs/superpowers/plans/2026-10-09-tapjoy-level-set.md`. Bạn xem lại plan.**

Chọn cách thực hiện:
- **Native** — mình tự làm từng task trong session này, sau đó một reviewer độc lập kiểm tra toàn bộ nhánh. Nhanh và rẻ hơn. Phù hợp vì các task phụ thuộc nhau qua interface nhỏ và đã mô tả đủ trong plan.
- **Subagent-driven** — mỗi task một subagent và một reviewer riêng. Kỹ hơn nhưng tốn context hơn.

Mình khuyên **Native**, vì có 6 task, phụ thuộc chặt (Task 2 và 4 dùng interface của Task 1), và phần kiểm tra quan trọng nhất (campaign, Firebase, thiết bị) bạn phải làm thủ công dù chọn cách nào. Bạn xem plan và cho mình biết chọn cách nào.

