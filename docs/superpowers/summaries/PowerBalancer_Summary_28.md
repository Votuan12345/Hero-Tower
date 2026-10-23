# Level Power Balancer — Summary 28 (2026-10-23, tách P1 + cân P3 Level 55)

Đọc **28 → 27 → 26 → 17**. Nhánh `relic-system`. Chưa commit (user tự commit). Bản sao lưu nằm trong scratchpad của phiên:
- `bak55/`: graph và prefab Level 55 thường, cùng config và graph 3 phase trước khi sửa.
- `bak55b/`: 3 config trước khi cân.

## 1. Hiện trạng trước khi sửa

- Giống Level 45 / 50: `Level_55_P1.asset` **dùng chung `MapGraph_Layout_55` và `Map_Level55` với Level 55 thường**.
- Commit `fe39dfc4` đã thêm cửa P1 là Node_11, kèm link Node_10 ↔ Node_11.
- Vì config Level 55 thường có spawn **Enemy_Demon_2 (500) ở Node_11**, nên **Level 55 thường bị thêm một enemy 500** cạnh EndRoom.
- P2 (`Map_Level55_P2 Variant`, gốc `Map_Level16`) và P3 (`Map_Level55_P3 Variant`, gốc `Map_Level83`) đã là Variant.
- Số P3 là bộ cũ: Power cuối phase 1,3k / 19k / **590k**, Boss 82% (dưới mức Hard).

## 2. Đã làm

1. **P1 có graph và prefab riêng:**
   - `Phase 1/MapGraphs/MapGraph_Layout_55_P1.asset`.
   - `Map_Level_55_P1.prefab` là Variant của `Map_Level55`, có Node_11. Verify hai chiều: 0 khác biệt.
2. **Khôi phục Level 55 thường:** `MapGraph_Layout_55` và `Map_Level55` về `fe39dfc4^`. Level 55 thường và 55 TJ quay lại như cũ: Node_11 bị bỏ qua, thắng 100%.
3. **Xoá node thừa:**
   - P1: Node_12–26.
   - P2: Node_14–25.
   - P3: Node_22–34.
4. **Cân tay P3** (Hard). P1 và P2 giữ nguyên, vì đã hợp lý và không vi phạm.

   | Node | Cũ → Mới |
   |---|---|
   | Enemy mở đầu Node_2 / Node_4 | 11,000 → 9,000 / 13,000 → 10,000 |
   | Enemy Node_9 / 10 / 5 / 6 | 19k → 12k / 31k → 15k / 19k → 13k / 33k → 17k |
   | Range Node_12 | 58,000 → 22,000, sát thương 5 → 800 |
   | Enemy Node_11 / 17 / 19 | 60k → 25k / 81k → 30k / 83k → 32k |
   | Buff Node_3 / 8 / 15 / 18 | 10–25 → 3,000 |
   | DeBuff Node_14 / 21 | 300 → 4,000 |
   | Ambush Node_13 | 50 → 3,000 |
   | Boss Node_20 | 260,000 → 180,000 (89%) |

**Kết quả (Check trên asset):**
- Baseline thắng 100%. Relic 3 và Relic 4 đều thắng 89%.
- Power cuối phase: **1,3k / 19k / 381k**.
- Validate không vi phạm.
- Hướng chính P1 1 / P2 1 (map tuyến thẳng) / P3 7. Hướng nhờ relic 9. Các mục này lệch do cấu trúc map.
- Test EditMode **435/436**. Bài fail duy nhất vẫn là bài Ads `OrganicConversionJson_LocksNormal` (xem Summary 26).

## 3. Việc còn mở

- Addressables cho `Map_Level_55_P1`.
- Khi commit nhớ add file mới: `MapGraph_Layout_55_P1`, `Map_Level_55_P1.prefab` kèm `.meta`, cùng `Map_Level55.prefab` và `MapGraph_Layout_55.asset` (đã khôi phục).
