# Level Power Balancer — Summary 23 (2026-10-22, dựng P1 + sửa + cân Level 25)

Đọc **23 → 22 → 21 → 17**. Nhánh `relic-system`. Chưa commit (user tự commit). Bản sao lưu nằm trong scratchpad của phiên:
- `bak25/`: P2/P3 config, graph, prefab trước khi sửa, gồm cả bản copy `Map_Level_25_P2.prefab` gốc của GD.
- `bak25b/`: 3 config trước khi cân.

## 1. Hiện trạng trước khi sửa

- **Chưa có P1.** Level 25 thường (SaveTheGirl, Boss 8000 + công chúa ở Node_21) không bị GD đụng.
- **P2:**
  - Graph `MapGraph_Layout_25_P2` trỏ thẳng `Map_Level62`.
  - GD đã thiết kế P2 trong bản copy `Map_Level_25_P2.prefab`: 27/27 node khớp graph, còn `Map_Level62` chỉ khớp 1/27.
  - Cửa Node_23 chưa có link.
  - `allNodes` còn 1 ô null (chỗ của Node_28 đã xoá).
- **P3:** bản copy rời của `Map_Level68` (graph ban đầu ở `a357b30c` trỏ 68). `levelType` để Normal, không có goal; Boss ở Node_16.

## 2. Đã làm (user duyệt)

1. **Tạo P1** bằng script tạm `ZZ_Make25`:
   - Copy `Level_25` thành `Phase 1/Levels/Level_25_P1.asset`, copy graph thành `Phase 1/MapGraphs/MapGraph_Layout_25_P1.asset`.
   - Cấu hình P1:
     - `levelType` = **Boss**.
     - Bỏ công chúa ở Node_21.
     - Thêm **Node_30 = cửa `Door_PhaseExit_Theme3`**: enemyTheme 0 (Skeleton) dùng cửa Theme3, giống Level 65/70.
     - `nextPhases` = P2, P3 (Theme 3).
   - Prefab **`Map_Level_25_P1.prefab`** = Variant của `Map_Level25`:
     - Thêm object Node_30, clone từ Node_21.
     - Đặt Node_30 ở chỗ công chúa cũ: local (54.28, 7.09), cạnh Node_21 (48.11, 6.42).
     - Thêm Node_30 vào `allNodes`.
   - Graph P1 có thêm Node_30 và link Node_21 ↔ Node_30.
   - **Lưu ý:** graph Level 25 (thường và P1) có toạ độ cũ, không khớp prefab (ví dụ Node_21 trong graph là (−25.6, −1.7), trong prefab là (48.11, 6.42)). Runtime đặt node theo prefab nên không ảnh hưởng. Lỗi này có từ trước.
2. **P2:**
   - Dựng `Map_Level_25_P2.prefab` thành Variant của `Map_Level62` mang theo thiết kế của GD từ bản copy. Giữ GUID, Verify 0 khác biệt.
   - Gỡ ô null trong `allNodes`.
   - Xoá node thừa Node_28.
   - User tự nối link **Node_27 (EndRoom) ↔ Node_23 (cửa)**.
3. **P3:**
   - `Map_Level_25_P3.prefab` thành Variant của `Map_Level68`. Giữ GUID, Verify 0 khác biệt.
   - `levelType` = **Boss**.
   - Xoá node thừa Node_17–18.
4. **Cân tay** (P1 Easy · P2 Normal · P3 Hard):

   | Phase | Thay đổi chính |
   |---|---|
   | P1 | Enemy 6 → 900 (Node_11 bắt buộc trước Boss = 900) |
   | P1 | Range Node_15 bắn 10 |
   | P1 | Buff 50–150, DeBuff 20 / 60 |
   | P1 | **Reward Node_4 ×2 → Add 150; Reward Node_13 ×2 → Add 300** (giữ Coin 200) |
   | P1 | **Boss Node_21: 8000 → 1,900 (68%)** |
   | P2 | Enemy mở đầu Node_19 / Node_15 = 2,200 / 2,300; enemy khác 2,500–3,400 |
   | P2 | **Enemy chắn EndRoom Node_20 / Node_7 = 7,000 / 8,000.** Node_4 = 5,800 (≥ 0.8 × Node_20) |
   | P2 | Buff 400–800, DeBuff 500 / 600, Reward Node_13 Add 400 |
   | P2 | **MultiplierRV ×2 Node_2 → BuffRV 800** |
   | P3 | Enemy 9k → 30k (Node_14 bắt buộc trước Boss = 30k) |
   | P3 | Buff 4–5k, BuffRV 6k, DeBuff 6k, Reward Add 4k |
   | P3 | **Boss Node_16: 100 → 125,000 (90%)** |

**Kết quả (Check trên asset):**
- Baseline thắng 100%. Relic 3 thắng 93%, Relic 4 thắng 90%.
- Power cuối phase: **4,7k / 25k / 265k**.
- Validate không vi phạm.
- Level 25 thường và Level 25 TJ không đổi, thắng 100%. Riêng TJ có Validate in ra một dòng trống: đây là lỗi hiển thị của script, không phải vi phạm.
- Test EditMode **422/422**.

**Còn lệch:**
- Hướng nhờ relic = 8, tối đa 6.
- P3 có 4 hướng (Hard cần 3).
- Cảnh báo RV P2 Node_2 (tới muộn khoảng 19k) và P3 Node_12.
- DominantRoute P2 73%.

## 3. Việc còn mở

- **User nên mở `Map_Level_25_P1` kiểm vị trí Node_30** (cửa đặt ở chỗ công chúa cũ).
- Addressables cho `Map_Level_25_P1/P2/P3`.
- Khi commit nhớ add file mới: `Level_25_P1`, `MapGraph_Layout_25_P1`, `Map_Level_25_P1.prefab` kèm `.meta`.
