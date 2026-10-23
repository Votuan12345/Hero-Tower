# Level Power Balancer — Summary 26 (2026-10-23, tách P1 + cân Level 45)

Đọc **26 → 25 → 24 → 17**. Nhánh `relic-system`. Chưa commit (user tự commit). Bản sao lưu nằm trong scratchpad của phiên:
- `bak45/`: graph và prefab Level 45 thường, cùng 3 config và graph P2/P3 trước khi sửa.
- `bak45b/`: 3 config trước khi cân.

## 1. Hiện trạng trước khi sửa

- `Level_45_P1.asset` nằm ở `MultiPhase Map/Phase 1/` (không có thư mục con `Levels/`). Nó **dùng chung `MapGraph_Layout_45` và `Map_Level45` với Level 45 thường**.
- Commit `fe39dfc4` đã thêm cửa P1 là Node_13 vào prefab và graph thường, kèm link Node_11 ↔ Node_13.
- Vì config Level 45 thường vẫn có spawn Node_13 = **Buff Sword_I +200**, nên **Level 45 thường bị thêm một buff +200 cạnh Boss** (trước đây spawn này không hiện, vì map chưa có Node_13).
- P2: `Map_Level45_P2 Variant` (Variant của `Map_Level12`). Đã có cửa Node_17.
- P3: graph trỏ thẳng `Map_Level18`. Prefab này chưa bị sửa, và Level 18 đang dùng chung nó.
- Số cũ: Power cuối phase 198 / 6,3k / 68k. P1 có MultiplierRV ×10, P3 có MultiplierRV **×200**, Boss P3 chỉ 40%.

## 2. Đã làm (cùng cách đã duyệt cho Level 10 / 15 / 35)

1. **P1 có graph và prefab riêng:**
   - `Phase 1/MapGraphs/MapGraph_Layout_45_P1.asset` copy từ graph hiện tại. `Level_45_P1.mapGraphSO` trỏ sang graph này.
   - `Map_Level_45_P1.prefab` là Variant của `Map_Level45`, có Node_13. Verify hai chiều: 0 khác biệt.
2. **Khôi phục Level 45 thường:** `MapGraph_Layout_45` và `Map_Level45` về `15011927` (= `fe39dfc4^`). Level 45 thường và 45 TJ quay lại như cũ: Node_13 bị bỏ qua, thắng 100%.
3. **P3:** `Map_Level_45_P3.prefab` (mới) là Variant của `Map_Level18` (0 khác biệt). Đã trỏ graph P3 sang.
4. **Xoá node thừa:**
   - P1: Node_14–16.
   - P2: Node_18–25.
   - P3: Node_17–25.
5. **Cân tay** (P1 Easy · P2 Normal · P3 Hard, Start Power 2):

   | Phase | Thay đổi chính |
   |---|---|
   | P1 | **MultiplierRV ×10 Node_4 → BuffRV 120** |
   | P1 | Buff 40 / 150; enemy 100–180; DeBuff 60 |
   | P1 | Boss Node_11: 70 → 270 (65%) |
   | P2 | Enemy mở đầu 500 / 550 / 1,200; Node_9 900; Range Node_12 1,400 (bắn 40); Node_10 2,500 |
   | P2 | Mốc Node_14: 2,200 → 4,500 |
   | P2 | Buff Node_5 = 2,000; **MultiplierRV ×2 Node_8 → BuffRV 250**; BuffRV Node_15 = 120; Ambush 200 / 150 |
   | P3 | Enemy 6k–16k; Buff 3–4k |
   | P3 | **MultiplierRV ×200 Node_5 → BuffRV 8,000** |
   | P3 | Boss Node_11: 20,000 → 90,000 (87%) |

**Kết quả (Check trên asset):**
- **ĐIỂM: ĐẠT.** Hướng chính P1 3 / P2 3 / P3 3, hướng nhờ relic 6.
- Baseline thắng 100%. Relic 3 và Relic 4 đều thắng 88%.
- Power cuối phase: **736 / 14k / 192k**.
- Validate không vi phạm.
- Còn cảnh báo RV ở P2 Node_15 và P3 Node_5.

**Test EditMode: 435/436.** Bài fail duy nhất là `LevelSetServiceTests.OrganicConversionJson_LocksNormal` (kỳ vọng `Normal`, nhận `null`). Bài này kiểm `AdsSegmentService.OnConversionData`; file `Assets/_Game/Ads/AdsSegmentService.cs` đang được user sửa dở (đợt đổi AppsFlyer sang Adjust), **không liên quan đến Level 45**. PowerBalancer vẫn đạt toàn bộ.

## 3. Việc còn mở

- Addressables cho `Map_Level_45_P1/P3`.
- Khi commit nhớ add file mới: `MapGraph_Layout_45_P1`, `Map_Level_45_P1.prefab`, `Map_Level_45_P3.prefab` kèm `.meta`, cùng `Map_Level45.prefab` và `MapGraph_Layout_45.asset` (đã khôi phục).
- Bài test Ads fail ở trên: kiểm lại khi xong đợt sửa Ads.
