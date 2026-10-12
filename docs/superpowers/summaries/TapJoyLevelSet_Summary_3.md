# TapJoy / Normal Segmentation — Summary 3

Tổng kết cả chuỗi chat 2026-10-09 → 2026-10-12, nhánh `main`. Đọc file này đầu tiên khi tiếp tục. Chi tiết kỹ thuật V4 xem `TapJoyLevelSet_Summary_2.md`; lịch sử cũ xem `TapJoyLevelSet_Summary_1.md`, `AdsSegment_Summary_1.md`.

**Trạng thái:** code V4 + tách kịch bản ads **xong và đã commit** (`deb6a1c9 Update Logic TapJoy`, user tự commit, đã kiểm `.meta` và GUID database khớp prefab). EditMode **67/67**. **Chưa** Play Editor, **chưa** test thiết bị, **chưa** cấu hình Firebase Console. Việc đang dở: **công cụ QA chuyển Normal/TapJoy trên bản build** (mục 6).

---

## 1. Quy tắc làm việc
- Tiếng Việt, xưng "mình", gọi "bạn". Đọc code trước, hỏi khi chưa chắc. Flow: brainstorm → spec → plan → thực hiện (user hay chọn **Native**) → review độc lập.
- Không `git commit` (user tự commit). Cuối việc báo file đã đổi.
- `ManagerAds.cs`, `AppsFlyerManager.cs` là bên thứ ba: sửa tối thiểu, mỗi dòng có tag `// [AdsSegment]` / `// [LevelSet]`.
- Unity 6000.0.73f1, MCP `set_active_instance 6400`; Editor không focus thì hoãn compile; MCP không Play được khi Editor không focus.
- Line ending: giữ như file gốc. `AdsSegmentService.cs`, `AppsFlyerManager.cs`, `QaToolController.cs` là **LF**; còn lại CRLF. Write tool tạo LF → phải chuyển lại CRLF.
- Folder thật là `Scripts/GamePlay/...` (chữ P hoa).

## 2. Diễn biến chính
1. **Rà soát toàn hệ thống TapJoy** → sửa: `BatchAddSuffixTool` thiếu `#if UNITY_EDITOR` (làm hỏng build); tapjoy không bị hạ về normal; RV đóng sớm làm chết inter cả session + khoá input item RV (coroutine hoàn tất khi đóng sớm); bonus cooldown sau RV nhận 0 (trước ép 20s); cooldown áp lại khi RC về giữa session; không đếm inter khi Remove Ads/Video Meter; `level_type = normal|tapjoy`; `QaToolController` null-case chỉ Editor.
2. **Docs đổi nhiều lần:** V3 (`..._Customize.md.docx`, client tự phân loại) **bị bỏ**; **V4** (`UNITY_ADS_SEGMENTATION_LEVELSET_Customize_V4_VI.md.docx`) giữ kiến trúc gốc. Doc gốc `Unity_Ads_Segment_Campaign_Remote_Config .docx` không đổi.
3. **Spec V4** `docs/superpowers/specs/2026-10-09-tapjoy-segmentation-v4-design.md` (S1–S15) → **plan** `docs/superpowers/plans/2026-10-09-tapjoy-segmentation-v4.md` → thực hiện Native → review Opus (0 Critical) → sửa Important: chỉ khoá khi fetch RC `LastFetchStatus == Success`; JSON AppsFlyer lỗi/rỗng = attribution lỗi (không khoá Normal); thưởng RV về muộn bị bỏ qua + grace 1.5s. Ledger: `.superpowers/sdd/2026-10-09-tapjoy-segmentation-v4/progress.md`.
4. **Chốt điểm bắn inter** theo user (2026-10-09).
5. Viết **hướng dẫn test** `docs/superpowers/testing/TapJoy_Normal_TestGuide.md` (bảng kỳ vọng, A1–A3 Editor, B1–B10 thiết bị, checklist).

## 3. Quyết định đã chốt (tổng hợp)
| Mục | Quyết định |
|---|---|
| Phân loại | `Campaign_Name` → RC condition `SEGMENT_TJ_ADS_ON` (`contains "TJ"`) → `level_set` + ads TJ. Client không kiểm "TJ". |
| `Campaign_Name` | Cắt **36 ký tự** (Firebase bỏ giá trị dài hơn). Campaign thật `TJ_CPE_DR_com.count.conquer.hero.power_AND` (42) → `TJ_CPE_DR_com.count.conquer.hero.pow`. (Lần đầu mình báo nhầm `...hero.po` — cần báo lại GD/MKT.) |
| Level 1 | Dùng chung, vào chơi ngay (bỏ chờ 5s). |
| Unresolved | Chơi Normal tạm thời, không lưu; mở lại vẫn chờ attribution. AppsFlyer lỗi/JSON lỗi → vẫn Unresolved. |
| Khoá | Organic → Normal ngay. Có campaign → theo RC fetch fresh + thành công. Đã khoá thì không bao giờ đổi. |
| Mốc đổi bộ | Level mới sau thắng hoặc level đầu mỗi lần mở game; không khi Restart/Revive. |
| User cũ | Không xử lý riêng (GD chọn b): đi luồng Unresolved, user TJ cũ có thể chuyển bộ ở level kế tiếp. |
| Rewarded | Độc lập `ads_enabled` (GD). |
| Default trong app (= Normal) | `ads_enabled=true`, `ads_interstitial_enabled=true`, `ads_rewarded_enabled=true`, delay 90, interval 120, `ads_backup_inter_enabled=false`. |

### Kịch bản ads
| | Normal (gồm Unresolved) | TapJoy |
|---|---|---|
| AOA lần mở đầu sau cài | Không | Không thực tế (lần cài đầu chưa biết TJ — đã chấp nhận) |
| AOA mở lại / resume | Có | Có |
| Inter Win/Lose/Hết giờ | Có, từ Level 2 | Có, từ Level 1 |
| Inter Home/Replay | **Có**, từ Level 2 | **Không** |
| Inter chọn node (Backup) | **Không** (flag không có tác dụng) | Chỉ khi `ads_backup_inter_enabled = true` |
| Video Meter | Từ L5, 1 lần/ngày, inter thứ 3 trong ngày | Từ L3, 1 lần/session, inter thứ 3 trong session |
| IAP Remove Ads | Từ L5, 1 lần/ngày, inter thứ 2 trong ngày | Như Normal |
| Event | `level_start/complete/fail` | `level_tj_start/complete/fail` |

## 4. Code chính (đã commit)
- `GamePlay/Level/LevelSetSelector.cs` (thuần), `LevelSetService.cs` (state: `Active`, `Locked`, `IsAttributionDone`, `NotifyAttributionSuccess/Failed`, `ApplyRemote(raw, fresh)`, `ApplyAtCheckpoint`, `EditorResetForTests`, Editor override EditorPrefs `LevelSet_EditorOverride`). PlayerPrefs `LevelSet_Saved`.
- `Ads/AdsScenario.cs`: `Current`, `SkipAppOpenOnFirstOpen`, `AllowsInterAtLevel`, `AllowsInterOnHomeReplay`, `AllowsBackupInter`.
- `Ads/AdsSegmentService.cs`: `ToUserPropertyValue` (36), fresh + fetch success, payload lỗi → failed.
- `GameManager`: 2 database, `ApplyAtCheckpoint` + `LevelLoader.SetDatabase` trong `LoadLevelImmediateAsync`, chặn inter theo kịch bản. `InGameUI`: inter Home/Replay chỉ Normal. `AdsOfferRule/Manager`: Video Meter 2 kịch bản. `ManagerAds` (tag): AOA first open, RV đóng sớm / thưởng muộn. `AppsFlyerManager` (tag): fail → `NotifyAttributionFailed`.
- Debug Editor: `Tools → Level Set Debug` (override Normal/TapJoy, hiện Locked/Attribution), `Tools → Ads Segment Debug` (simulate campaign, override config, fetch, clear).
- Tests: `ToolEditor/Editor/Tests/LevelSet/*`, `AdsSegment/*` — 67/67.

## 5. Lưu ý khi test trong Editor
- Simulate campaign TJ trong Editor **vẫn ra Normal**: Firebase Analytics trên Editor không gửi `Campaign_Name` → RC trả `normal` → **khoá Normal** vào PlayerPrefs. Muốn thử lại: `Edit → Clear All PlayerPrefs` (nút Clear của Ads Segment Debug không xoá `LevelSet_Saved`). Simulate lần 2 bị bỏ qua nếu đã có campaign lưu.
- Cách test kịch bản trong Editor hiện tại: Level Set Debug → Dùng bộ TapJoy/Normal + Ads Segment Debug → Override Config (Apply sau khi vào game vài giây). Không test được luồng khoá.
- Đã đề xuất (chưa làm, chờ user): công cụ Editor giả lập RC trả `level_set`, nút xoá khoá, giả lập AppsFlyer organic/lỗi.

## 6. Việc đang dở — công cụ QA chuyển Normal/TapJoy trên bản build
Lý do: muốn chơi TJ trên máy hiện phải phát hành rồi cài từ link TJ. Đề xuất đã gửi, **chờ user chọn A / B / cả hai**:
- **A (mình đề xuất làm trước):** ép bộ trên máy — 3 nút Normal / TapJoy / Tự động, áp từ level kế tiếp, lưu qua các lần mở; kèm nhập giá trị ads test (bật ads/inter/backup, delay, interval) vì máy test không thuộc condition TJ. Không cần Console/AppsFlyer; không test chuỗi thật.
- **B:** "Giả lập cài từ TJ" — xoá dữ liệu segment, giả lập conversion campaign `TJ_QA_TEST`, chạy chuỗi thật Firebase → RC → khoá TapJoy; bỏ qua callback AppsFlyer thật khi bật. Cần Console xong; lẫn dữ liệu test vào Analytics production.
- **Cách bật (đề xuất):** Scripting Define Symbol `QA_SEGMENT` chỉ ở bản test (bản release không có code), nút "QA" nhỏ vẽ bằng IMGUI ở góc màn hình, không phụ thuộc `isMarketing` (QA Panel hiện chỉ bật khi `isMarketing = true` → không có ads).
- Phân loại: bounded → chốt thiết kế ngắn trong chat, user đồng ý rồi code (TDD cho phần logic, ví dụ hook override trong `LevelSetService`).

## 7. Việc còn lại trước khi phát hành
1. **MKT cấu hình Firebase Console:** Default = giá trị Normal (mục 3) + `level_set = normal`; condition `SEGMENT_TJ_ADS_ON` → `level_set = tapjoy` + ads TJ (ví dụ delay 45, interval 45, backup theo ý MKT); NOADS không gán `level_set`.
2. **UA/MKT:** đăng ký máy test AppsFlyer, link campaign `TJ_...` và link không TJ.
3. **Test thiết bị** theo `TapJoy_Normal_TestGuide.md` — quan trọng nhất: B2 (`Campaign_Name` 36 ký tự trên DebugView), B7 (RV đóng sớm), B4 (attribution muộn).
4. **Play Editor** một lần: vào Level 1 ngay, log `[LevelSet] Startup: Unresolved`.
5. Báo GD/MKT tên campaign sau khi cắt: `TJ_CPE_DR_com.count.conquer.hero.pow`.
6. Minor đã hoãn (ledger): cooldown recalc bỏ qua bonus RV (bonus = 0 nên chưa ảnh hưởng); thanh theme Home có thể lệch 1 lần sau khoá giữa level; Editor override đọc live; cờ Video Meter Normal đánh dấu lúc pending; `level_set` rỗng không warning; static state không reset khi tắt domain reload.
7. Không cần làm ngay: prefab MapGraph TJ không dùng, prefab variant `Prefabs/Tayjoy/` kế thừa base Normal (user chọn không xử lý), bundle id iOS là giá trị mẫu (`com.Unity-Technologies.com.unity.template.urp-blank`) nếu có build iOS.

## 8. Bước tiếp theo (chat mới)
Đọc file này → hỏi user chọn **A / B / cả hai** cho công cụ QA (mục 6) và xác nhận cách bật bằng `QA_SEGMENT` → chốt thiết kế ngắn → code. Sau đó hỏi kết quả test thiết bị / cấu hình Console.
