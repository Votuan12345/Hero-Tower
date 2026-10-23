# Level Power Balancer — Summary 27 (2026-10-23, tách P1 + cân Level 50)

Đọc **27 → 26 → 25 → 17**. Nhánh `relic-system`. Chưa commit (user tự commit). Bản sao lưu nằm trong scratchpad của phiên:
- `bak50/`: graph và prefab Level 50 thường, cùng config và graph 3 phase trước khi sửa.
- `bak50b/`: 3 config trước khi cân.

## 1. Hiện trạng trước khi sửa

- Giống Level 45: `Level_50_P1.asset` (đặt ở `MultiPhase Map/Phase 1/`) **dùng chung `MapGraph_Layout_50` và `Map_Level50` với Level 50 thường**.
- Commit `fe39dfc4` đã thêm cửa P1 là Node_26, kèm link Node_24 ↔ Node_26. Config thường không có spawn ở Node_26, nên Level 50 thường chỉ bị thêm một node rỗng.
- `Map_Level50` mới có từ `e73e4a2d` (09/10), nên bản để khôi phục là `fe39dfc4^`, không phải `15011927`.
- P2: `Map_Level50_P2 Variant` (Variant của `Map_Level74`). Đã có cửa.
- P3: graph trỏ thẳng `Map_Level73`. Prefab này chưa bị sửa, và Level 73 cùng 73 TJ đang dùng chung nó.
- Số P2/P3 là bộ cũ cân bằng Suggest: Power cuối phase **6k / 650k / 1,74 triệu**, baseline thắng 97%.

## 2. Đã làm

1. **P1 có graph và prefab riêng:**
   - `Phase 1/MapGraphs/MapGraph_Layout_50_P1.asset`.
   - `Map_Level_50_P1.prefab` là Variant của `Map_Level50`, có Node_26. Verify hai chiều: 0 khác biệt.
2. **Khôi phục Level 50 thường:** `MapGraph_Layout_50` và `Map_Level50` về `fe39dfc4^`. Level 50 thường và 50 TJ vẫn thắng 100%.
3. **P3:** `Map_Level_50_P3.prefab` (mới) là Variant của `Map_Level73` (0 khác biệt). Đã trỏ graph P3 sang.
4. **Xoá node thừa:**
   - P1: spawn Node_27.
   - P2: spawn Node_29.
   - P3: graph Node_18.
5. **Cân tay** (P1 Easy · P2 Normal · P3 Hard, Start Power 50):

   | Phase | Thay đổi chính |
   |---|---|
   | P1 | Giữ nguyên số cũ (đã hợp lý: Power cuối khoảng 6k, không vi phạm) |
   | P2 | Enemy 2,000–3,600 (trước đây có node lên tới 61,000) |
   | P2 | Enemy bắt buộc chặn EndRoom Node_11: 67,000 → 15,000 |
   | P2 | Buff 600–1,200, DeBuff 1,500 |
   | P2 | **Reward Node_4 ×2 → Add 2,000** (giữ Coin 200) |
   | P3 | Enemy 16k–26k (trước 99k–150k); Buff 5k; DeBuff 8k / 10k |
   | P3 | Reward Node_16 Add 300 → 6,000; **Reward Node_17 ×2 → Add 10,000** |
   | P3 | Boss Node_4: 160,000 → 195,000 (92%) |

**Kết quả (Check trên asset):**
- Baseline thắng 100%. Relic 3 thắng 84%, Relic 4 thắng 79%.
- Power cuối phase: **6k / 59k / 410k**.
- Validate không vi phạm.
- Hướng chính P1 3 / P2 5 / P3 4. Hướng nhờ relic 5.
- Test EditMode **435/436**. Bài fail duy nhất vẫn là `LevelSetServiceTests.OrganicConversionJson_LocksNormal`, do phần Ads đang sửa dở (xem Summary 26), không liên quan.

## 3. Việc còn mở

- Addressables cho `Map_Level_50_P1/P3`.
- Khi commit nhớ add file mới: `MapGraph_Layout_50_P1`, `Map_Level_50_P1.prefab`, `Map_Level_50_P3.prefab` kèm `.meta`, cùng `Map_Level50.prefab` và `MapGraph_Layout_50.asset` (đã khôi phục).
