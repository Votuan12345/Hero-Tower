# TapJoy / Normal Segmentation — Summary 4 (Công cụ QA)

Chat 2026-10-12, nhánh `main`. Nối tiếp `TapJoyLevelSet_Summary_3.md` (mục 6 "công cụ QA" — đã làm xong phương án A + Debug Info theo yêu cầu GD). Phương án B (giả lập cài từ TJ) **không làm**.

**Trạng thái:** code **chưa commit**. Phần A: EditMode **70/70** pass cả khi không có và có `QA_SEGMENT`, user đã test OK. Phần Debug Info: **chưa chạy được EditMode** (Unity kẹt compile vì Editor không focus), nhưng user đã build và chạy trên máy được (ảnh chụp khung debug hoạt động).

---

## 1. Cách bật
- Scripting Define Symbol **`QA_SEGMENT`** (Player Settings → Android). Chỉ thêm ở bản test nội bộ; **xoá trước khi build release**. `ProjectSettings` hiện **không** có define này.
- **Không cần Development Build** (code không phụ thuộc `isDebugBuild`; build thường sát thời gian thực tế hơn).
- Không có define → logic giữ nguyên như trước (hook đều trong `#if QA_SEGMENT`; `ResolveCheckpoint` không override = logic cũ).
- Overlay tự tạo (`RuntimeInitializeOnLoadMethod` + `DontDestroyOnLoad`), không sửa scene/prefab. IMGUI không chặn chạm xuống UI game (chưa xử lý).

## 2. Phương án A — Ép bộ + config ads (nút "QA" góc trái trên)
- **Ép bộ Normal / TapJoy / Tự động:** PlayerPrefs `LevelSet_QaOverride`, giữ qua các lần mở game, **không đụng khoá thật** `LevelSet_Saved`. Áp ở **lần load level kế tiếp, kể cả Restart** (luồng thật không đổi bộ khi Restart). "Tự động" → lần load kế tiếp về khoá thật / Normal.
- Restart khi đổi bộ: `LevelLoader` chỉ giữ map khi cùng `mapGraphSO` + `mapType`; khác → huỷ map cũ, load prefab mới (logic sẵn có).
- **Config ads QA:** PlayerPrefs `AdsSegment_QaConfig`, **thắng Remote Config** (RC vẫn lưu config thật bên dưới, không bắn `ConfigChanged` khi QA đang bật). Nút "Mặc định Normal", "Mẫu TJ" (45/45, backup bật). Apply có hiệu lực ngay.

## 3. Debug Info cho GD (khung "TAPJOY DEBUG" luôn hiện, góc phải trên)
- 6 dòng realtime: AF Attribution (Resolved/Unresolved), AF callback thô (`af_status`, `media_source`, `campaign`), Firebase `Campaign_Name` game đã set (sau cắt 36), RC `level_set` + `fresh/status/usableForLock`, Level Set Current/Locked, Lock Status.
- Timeline có mốc giây (tối đa 60 dòng; thu gọn hiện 8 dòng cuối; nút Timeline / "-"). Sự kiện: Startup, RC fetch start/done/EXCEPTION, AF callback / INVALID / EMPTY / FAIL, No valid campaign, Campaign action, Firebase set Campaign_Name (saved / from AF callback), Attribution RESOLVED, LOCKED (source, campaign, rc), Load level N: set=....
- Dòng đỏ cảnh báo khi đang ép bộ hoặc dùng config QA.
- Ẩn khi mở panel QA.
- Firebase không cho đọc lại user property → dòng `Campaign_Name` là giá trị game **đã gửi**; xác nhận phía Firebase bằng DebugView.

## 4. File đã đổi (chưa commit)
| File | Thay đổi |
|---|---|
| `Scripts/QA/QaSegmentOverlay.cs` (mới) | `#if QA_SEGMENT`; panel QA + khung Debug Info |
| `Scripts/QA/QaSegmentDebugLog.cs` (mới) | `#if QA_SEGMENT \|\| UNITY_EDITOR`; state + timeline, `DescribeConversion`, `Clear` |
| `Scripts/GamePlay/Level/LevelSetSelector.cs` | `ResolveCheckpoint(active, locked, qaOverride, forceApply, lastLoaded, progressId)` (không trong `#if`) |
| `Scripts/GamePlay/Level/LevelSetService.cs` | `ApplyAtCheckpoint` dùng `ResolveCheckpoint`; `#if QA_SEGMENT`: `QaOverride`, `SetQaOverride`, log Startup / Attribution / FAIL / LOCKED / Load level |
| `Ads/AdsSegmentService.cs` | `Current` = QA config ?? `RemoteCurrent`; `ApplyFromRemoteConfig` so với `RemoteCurrent`; `#if QA_SEGMENT`: `QaConfig`, `SetQaConfig`, `RemoteConfigValue`, log AF/Firebase/RC |
| `ToolEditor/Editor/Tests/LevelSet/LevelSetSelectorTests.cs` | +3 test `ResolveCheckpoint` |
| `ToolEditor/Editor/Tests/AdsSegment/QaSegmentDebugLogTests.cs` (mới) | 5 test (thứ tự + mốc giây, capacity, DescribeConversion, trường thiếu, Clear) |

`ManagerAds.cs`, `AppsFlyerManager.cs` không bị đụng. Line ending LF (giữ như file gốc trong working tree).

## 5. Kết quả test thiết bị đầu tiên (từ khung debug)
AF trả `Non-organic`, `campaign=TJ_CPE_DR_com.count.conquer.hero.power_AND` → game set `Campaign_Name=TJ_CPE_DR_com.count.conquer.hero.pow` → RC fetch (`fresh=True`, `attribution=done`) trả `level_set=normal`, `Success` → `LOCKED Normal (source=remote)`. **Không lock sớm**; phía client đúng flow. Lỗi nằm ở Console: condition `SEGMENT_TJ_ADS_ON` không khớp (cần MKT kiểm tra custom definition `Campaign_Name`, rule **contains "TJ"**, gắn `level_set=tapjoy`, thứ tự condition, Publish). Máy test đã khoá Normal vĩnh viễn → gỡ app rồi test lại.

## 6. Việc còn lại
1. Focus Unity → chạy EditMode (kỳ vọng 75/75) cả không và có `QA_SEGMENT`, rồi gỡ define. Xác nhận test `QaSegmentDebugLogTests` bắt được lỗi (chưa thấy RED do Unity mất kết nối lúc viết).
2. MKT sửa condition trên Console → test lại flow TJ trên máy.
3. Tuỳ chọn (đã đề xuất, chờ user): thêm dòng "AF Segment: TJ campaign / Organic / Non-TJ campaign" và "Locked (final)" để GD đỡ đọc nhầm "Resolved" = TJ.
4. Các mục còn lại của Summary 3 §7 (Console, test thiết bị B1–B10, minor đã hoãn).
