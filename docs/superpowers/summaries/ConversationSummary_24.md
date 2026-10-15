# Conversation Summary 24 — Hero Tower (Relic Book về Home, save relic riêng, mở khoá theo lựa chọn)

Tiếp nối `ConversationSummary_23.md` (cùng thư mục). Session 2026-10-13 → 10-14, branch `relic-system`. Chỉ ghi hình dạng kỹ thuật để AI tiếp tục.

**Session này:**
- Trả lời các mục còn treo ở summary 23.
- Chuyển Relic Book từ InGame về Home.
- Gom tween HomePanel thành list.
- Làm lại giao diện Relic Book: item, panel chi tiết, New, noti.
- Tách save relic ra file `relicData.json`.
- Thêm tool editor cho save.
- Đổi luật mở khoá Book thành "chỉ mở khi chọn".
- Sửa reset scroll view.

Phần đầu (Book về Home, tween list) user đã commit trong `40e16309`. Phần còn lại **chưa commit**. EditMode **118/118**.

## 0. Quy tắc làm việc (giữ nguyên)

- Tiếng Việt, **xưng "mình", gọi user "bạn"**. Đọc code thật trước khi đề xuất; nhiều lựa chọn thì hỏi; sửa đúng chỗ.
- **Không `git commit`/`git add`**. Cuối việc thì "Báo file".
- Unity MCP: `refresh_unity` (force + compile) → `read_console` lọc error → `run_tests` EditMode. Khi Editor không được focus, refresh có thể không compile. Lúc đó kiểm bằng `execute_code` (codedom, reflection) xem field/method mới đã có chưa.
- Encoding: sửa bằng python `utf-8`, giữ BOM + CRLF của file gốc. Các file có BOM: `HomePanel.cs`, `InGameUI.cs`, `DataManager.cs`, `PlayDataEditorSO.cs`.

## 1. Chốt luật / trả lời mục treo ở summary 23 §6

- MiniBoss `energyTier` = IV (user đã set trên Inspector).
- Power Growth **không reset** theo phase, để giữ quyền lợi người chơi.
- Risk Rebound giữ qua phase. Các mục còn lại giữ như hiện tại.
- Last Resort gọi `ResumeCountdown` trong `finally` khi level đã kết thúc: vô hại. `GameManager` gọi `StopCountdown` → `WorldCounter.Stop()` đặt `isRunning = false`, nên `Resume()` return sớm.
- Huỷ kiếm đỏ khi Restart/Home: user đã test, không có bug.

## 2. Relic Book chuyển về Home (đã commit `40e16309`)

- `HomePanel.relicBookButton`: luôn hiện, đặt tĩnh trong `parentButton`, gọi `UIManager.ShowRelicBook()`.
- `InGameUI`: bỏ nút Book, `OnClickRelicBook`, `SetRelicBookButtonVisible` và subscribe `RelicSystemStateChangedEvent`. Event này vẫn được dùng ở `EnergyRingView`.
- `RelicBookPanel`: bỏ pause game (`timeScale`, input, countdown), bỏ xử lý `RunResetEvent`, bỏ `OnHideComplete → RunIdleQueue`.
- `RelicManager.IsIdleGateOpen()`: bỏ điều kiện "Book đang mở". Đã xoá `UIManager.IsRelicBookOpen`.

## 3. Tween HomePanel gom thành list (đã commit `40e16309`)

- Bỏ 4 ref `avatar`, `setting`, `removeAdsRect`, `videoMeterRect` và 8 float `startXPos*`/`endXPos*`.
- Thêm `[Serializable] private struct SlideItem { RectTransform target; float startX; float endX; }` và `List<SlideItem> slideItems`.
- `StartAnimation`:
  - `AppendInterval(0.35)` → `Append` scale `parentButton` → `Join` `themeProgressBar`.
  - Với mỗi item: bỏ qua nếu `target == null` hoặc `!activeInHierarchy`. Đặt X = `startX` (giữ Y của chính item), rồi `Join(DOAnchorPosX(endX))`.

## 4. Save relic riêng `relicData.json` (chưa commit)

- **File mới `Data/Runtime/RelicSaveData.cs`** (global namespace như `PlayerData`):
  - `List<RelicRecord> relics`, với `RelicRecord { relicId, levelId, phaseIndex, isSeen }`.
  - API: `DiscoveredCount`, `HasUnseen`, `IsDiscovered`, `GetRecord`, `MarkSeen(id)`.
  - `Discover(id, levelId, phaseIndex)`: trả true ở lần đầu, giữ level/phase của lần đầu.
- **`PlayerData`:** bỏ hẳn `discoveredRelicIds` và 3 hàm relic. Không migrate save cũ, vì relic chưa từng lên store.
- **`DataManager`:**
  - Thêm `RelicData`, `_relicFilePath`, `LoadRelicData`, `SaveRelicData`.
  - `SaveAll` lưu cả 2 file. Hai nút Debug Delete/Reload xử lý cả file relic.
  - Helpers: `DiscoveredRelicCount`, `HasUnseenRelic`, `IsRelicDiscovered`, `GetRelicRecord`, `DiscoverRelic(id, levelId, phaseIndex)`, `MarkRelicSeen(id)`.
  - Hai hàm ghi (`DiscoverRelic`, `MarkRelicSeen`) đều save rồi raise `RelicBookSeenChangedEvent { HasUnseen }` (event mới trong `GameEvents.cs`).
- Test `RelicSaveTests` viết lại cho `RelicSaveData` (5 test).

## 5. Luật mở khoá Book: chỉ khi CHỌN relic (chưa commit)

- `RelicManager.SelectRelic`: sau khi `Run.TryAdd` thành công và `ClosePopupIfOpen()`, gọi `DataManager.DiscoverRelic(data.relicId, GameManager.CurrentProgressLevelId, CurrentPhase)`.
- `BuildCardData` chỉ đọc, không ghi save. NEW! trên card = `!IsRelicDiscovered` (relic chưa từng được chọn). Đây là quyết định của AI, user chưa phản đối.
- Relic chỉ xuất hiện trong bộ 3 hoặc reroll mà không được chọn thì vẫn khoá.

## 6. Giao diện Relic Book mới (chưa commit)

- **`RelicDataSO`:** thêm `shortDescription` (TextArea, user tự gõ) và `FormatBookShortDescription()`. Để trống thì dùng mô tả đầy đủ.
- **`RelicBookSlot`:**
  - Ref: `button` (tự AddListener ở `Awake`), `icon`, `nameText`, `descriptionText`, `lockedRoot`, `newRoot`, `outlineRoot`.
  - `Bind(relic, record, unknownIcon, onClick)`:
    - Khoá (`record == null`): icon (?), tên `???`, mô tả `????`, `interactable = false`, ẩn New.
    - Mở khoá: icon và tên thật, mô tả ngắn, hiện New nếu `!isSeen`.
  - Có thêm `SetNew`, `SetSelected`.
- **`RelicBookPanel`:**
  - Ref: `scrollRect`, `slotPrefab`, `slotParent`, `progressText`.
  - Ref Detail: `detailIcon`, `detailName`, `detailDescription`, `detailLevel`, `detailPhase`, `unknownIcon` (dùng chung cho item khoá).
  - Mỗi lần mở: dựng lại danh sách, bỏ chọn. Panel hiện icon (?), `???`, `????`, `Level ?`, `Phase ?`.
  - Nhấn item đã mở khoá: bật outline item mới và tắt item cũ, ẩn New, gọi `MarkRelicSeen`. Panel hiện tên, mô tả đầy đủ, `Level {levelId+1}`, `Phase {phaseIndex+1}`.
- **`HomePanel.relicBookNoti`** (có kiểm null): cập nhật ở `OnEnable` theo `HasUnseenRelic`, và qua `RelicBookSeenChangedEvent`.

## 7. Reset scroll view Book (chưa commit)

- **Bug:**
  - `PopupUI.AnimateShow` đặt `main.localScale = 0` trước khi tween. Reset scroll chạy sau `base.Show` nên tính bounds qua scale 0, làm Content lệch và không về đầu.
  - Code cũ còn set `normalizedPosition` cho cả 2 trục.
- **Sửa:** `RelicBookPanel.Show` không gọi `base.Show` mà tự làm theo thứ tự:
  1. `Rebuild()`
  2. `panel.SetActive(true)`
  3. `main.localScale = _originScale`
  4. `ResetScroll()`
  5. `AnimateShow(callback)`
- **`ResetScroll`:** `LayoutRebuilder.ForceRebuildLayoutImmediate(content)`, `StopMovement`, rồi chỉ set trục đang bật (dọc thì `verticalNormalizedPosition = 1`).
- **Scene:** Scroll View chỉ cuộn dọc. Content (anchor top-stretch, pivot (0,1)) có `GridLayoutGroup` + `ContentSizeFitter`. `scrollRect` đã gán. **User chưa test lại sau bản sửa.**

## 8. Tool editor save (chưa commit)

- `Data/Editor/RelicDataEditorSO.cs` (menu `HeroTower/Edit Tools/Relic Data Editor`): Save/Reload/Delete `relicData.json`.
- `Data/Editor/SaveDataEditorSO.cs` (menu `HeroTower/Edit Tools/Save Data Editor`): 2 tab Player + Relic; SaveAll/ReloadAll/DeleteAll xử lý cả 2 file.
- Chỉ dùng ngoài Play mode, vì trong Play `DataManager` sẽ ghi đè khi save. `PlayDataEditorSO` cũ giữ nguyên.
- User đã tạo 2 asset `RelicDataEditor.asset`, `SaveDataEditor.asset`.

## 9. File code chưa commit

- **File mới:** `Data/Runtime/RelicSaveData.cs`, `Data/Editor/RelicDataEditorSO.cs`, `Data/Editor/SaveDataEditorSO.cs`.
- **File sửa:** `Data/Runtime/PlayerData.cs`, `Data/SO/Relic/RelicDataSO.cs`, `GamePlay/GameEvents.cs`, `Manager/DataManager.cs`, `Manager/RelicManager.cs`, `UI/HomePanel.cs`, `UI/Relic/RelicBookPanel.cs`, `UI/Relic/RelicBookSlot.cs`, `ToolEditor/Editor/Tests/Relic/RelicSaveTests.cs`.
- Kèm theo các asset/prefab/scene user tự sửa.

## 10. Việc user còn phải làm / kiểm

- **Gán ref:**
  - Prefab `RelicBookSlot`: `button`, `newRoot`, `outlineRoot`, `lockedRoot`… Xoá listener gắn tay trên Button slot nếu có.
  - `RelicBookPanel`: các field detail, `unknownIcon`, `scrollRect`.
  - `HomePanel.relicBookNoti`.
- Gõ `shortDescription` cho 14 relic.
- **Test** (xoá save relic bằng tool mới trước):
  1. Chọn 1 trong 3 relic, về Home: noti bật.
  2. Mở Book: chỉ relic đã chọn được mở khoá, có New, Level/Phase đúng nơi chọn.
  3. Nhấn relic đó: outline bật, New tắt, noti tắt.
  4. Reset scroll: cuộn xuống, đóng Book, mở lại → về đầu, Content không lệch.
- **Từ summary 22/23 (chưa xác nhận):** xoá object `RelicTargetingView` bị Missing Script ở `Main.unity`; gỡ các level `Level_MP_*` khỏi `LevelDatabase` trước khi build store.

## 11. Còn treo (chưa làm, user nói chưa cần)

- Dính bẫy bom khi có Boom Master vẫn chạy anim hurt.
- `MapNode` có nhiều entity vẫn nền đỏ khi có trap bom.
- Text item / ô Reward Room hiện giá trị gốc, chưa tính relic.

## 12. Bước tiếp theo

Chat mới về relic: ở branch `relic-system`, đọc file này trước. Hỏi user kết quả test Book và scroll, rồi xử lý phản hồi hoặc việc mới. Không có plan nào đang dở.
