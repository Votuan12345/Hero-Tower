# Level Power Balancer — Summary 22 (2026-10-22, sửa + cân lại Level 35)

Đọc **22 → 21 → 20 → 17**. Nhánh `relic-system`. Chưa commit (user tự commit). Bản sao lưu nằm trong scratchpad của phiên: `bak35/` (trước khi sửa) và `bak35b/` (3 config trước khi cân).

## 1. Hiện trạng trước khi sửa

- **Level 35 thường bị ghi đè thành P1:**
  - `ca2249bb` (GD) thêm `nextPhases` = P2, P3 vào `Level_35.asset`.
  - `f40e5537` cho `MapGraph_Layout_35` trỏ sang `Map_Level_35_P1` và thêm link Node_11 ↔ Node_14.
  - Tool báo "cần đúng 1 cửa thoát phase, đang có 0", tức là Level 35 thường chạy sẽ hỏng.
- `Map_Level35.prefab` chỉ đổi 1 dòng `m_SortingOrder` (`4eccb0ab`), giữ nguyên.
- `Map_Level_35_P1/P2/P3` là bản copy rời:
  - P1 copy `Map_Level35`.
  - P2 copy `Map_Level71` (graph P2 lúc tạo trỏ `b69e7681…`).
  - P3 copy một prefab không có trong repo (GUID `a44edac6…`, không có trong git). So tên object, P3 khớp **`Map_Level81`** tới 97,8%.
- Số cũ (cân bằng Suggest, Summary 9) cho Power cuối phase 6,3k / 50k / **683k**. P1 có 2 lỗi tăng đột ngột.

## 2. Đã làm (user duyệt)

1. **Khôi phục Level 35 thường:**
   - `Level_35.asset` về `ca2249bb^`. Bản này giữ fix "giảm độ khó theo Data" của `439bb7b4` (29/09), chỉ bỏ `nextPhases` / `relicPoolOverride`.
   - `MapGraph_Layout_35` về `15011927` (= `f40e5537^`), trỏ lại `Map_Level35`.
   - Kết quả: 1 phase, thắng 100%. Validate có 1 lỗi nhịp Node_8, có sẵn từ bản gốc.
2. **Variant, giữ GUID cả 3:**
   - `Map_Level_35_P1` → gốc `Map_Level35`.
   - `Map_Level_35_P2` → gốc `Map_Level71`.
   - `Map_Level_35_P3` → gốc `Map_Level81`.
   - `Verify` hai chiều: 0 khác biệt. Đã `Repoint` 3 graph.
3. **Xoá node thừa:**
   - P1 giữ Node_1–14: xoá 20 node graph và 12 spawn.
   - P2 giữ Node_1–12.
   - P3 giữ Node_1–20.
4. **Cân tay** (P1 Easy · P2 Normal · P3 Hard, Start Power 10):

   | Phase | Node | Cũ → Mới |
   |---|---|---|
   | P1 | Enemy Node_3 / 8 / 6 | 160 → 130 / 570 → 440 / 1,300 → 1,080 (sửa lỗi tăng đột ngột) |
   | P1 | Range Node_9 | 390, sát thương 5 → 30 |
   | P1 | Boss Node_11 | 2,222 → 2,600 (64%) |
   | P2 | Enemy Node_2 / 3 / 4 / 6 | 4,800 → 3,500 / 4,900 → 4,000 / 5,100 → 4,500 / 9,900 → 6,000 |
   | P2 | Enemy chặn mốc Node_7 | 19,000 → 15,000 |
   | P2 | Buff Node_5 / 9 | 500 → 1,200 / 200 → 1,000 |
   | P2 | BuffRV Node_11 / Reward Node_10 (Add) | 400 → 800 / 200 → 1,500 |
   | P3 | Enemy Node_2 / 4 / 5 / 6 / 7 | 23k → 16k / 19k → 17k / 19k / 25k → 21k / 27k → 23k |
   | P3 | Enemy Node_9 / 13 / 17 / 19 | 120k → 28k / 31k → 25k / 120k → 30k / 22k → 18k |
   | P3 | Buff Node_3 / 8 / 15 / 18 | 4k / 5k / 4k / 4k (trước đó 200–500) |
   | P3 | BuffRV Node_10 | 600 → 8,000 |
   | P3 | DeBuff Node_14 | 200 → 10,000 |
   | P3 | Reward Node_20 (Add) | 1,500 → 6,000 |
   | P3 | Boss Node_12 | 310,000 → 205,000 (91%) |

**Kết quả (Check trên asset):**
- Baseline thắng 100%. Relic 3 và Relic 4 đều thắng 91%.
- Power cuối phase: **6,7k / 43k / 437k**.
- Validate không vi phạm.
- Level 35 TJ thắng 100%, không vi phạm.
- Test EditMode **422/422** (PowerBalancer 235/235).

**Còn lệch, do cấu trúc map:**
- Hướng chính P1 1 / P2 2 / P3 4.
- Cảnh báo RV P2 Node_11: tỉ lệ 0.47, nghiền 91%.
- Cảnh báo RV P3 Node_10: tới muộn.

## 3. Việc còn mở

- Addressables cho `Map_Level_35_P1/P2/P3`.
- Mục chung xem Summary 17 §5.
