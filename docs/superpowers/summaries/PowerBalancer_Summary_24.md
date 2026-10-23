# Level Power Balancer — Summary 24 (2026-10-22, dựng P1 + cửa P2 + cân Level 30)

Đọc **24 → 23 → 22 → 17**. Nhánh `relic-system`. Chưa commit (user tự commit). Bản sao lưu nằm trong scratchpad của phiên:
- `bak30/`: `Map_Level66` bản GD, cùng config và graph P2/P3.
- `bak30b/`: 3 config trước khi cân.

## 1. Hiện trạng trước khi sửa

- **Chưa có P1.** Level 30 thường (Boss 999 ở Node_23, enemyTheme 0) không bị GD đụng.
- **P2:**
  - Graph trỏ thẳng `Map_Level64`. Prefab này chưa bị sửa, và Level 64, 64 TJ, 23 TJ đang dùng chung nó.
  - Có EndRoom Node_19 nhưng **không có cửa phase**.
- **P3:**
  - Graph trỏ thẳng `Map_Level66`. **GD đã sửa thẳng prefab này** ở `76458146` (thêm 1.369 dòng mây và terrain), làm đổi theo cả Level 66 và 66 TJ.
  - P3 là kiểu Normal, có EndRoom Node_11, vẫn hợp lệ làm phase cuối.
- Graph của 30 / 64 / 66 đều có toạ độ cũ, không khớp prefab. Runtime đặt node theo prefab nên không ảnh hưởng.

## 2. Đã làm (user duyệt cả 3)

1. **Tạo P1** (script tạm `ZZ_Make30`):
   - `Level_30_P1` và `MapGraph_Layout_30_P1` copy từ Level 30. Xoá node thừa Node_24–34.
   - `Map_Level_30_P1.prefab` là Variant của `Map_Level30`.
   - Thêm **Node_24 = cửa `Door_PhaseExit_Theme3`**, đặt cách Boss Node_23 6 đơn vị theo hướng ngược Node_22. Toạ độ local: Node_24 (95.87, −5.90), Node_23 (89.90, −6.53).
   - Thêm link Node_23 ↔ Node_24. `nextPhases` = P2, P3.
2. **P2:**
   - `Map_Level_30_P2.prefab` (mới) là Variant của `Map_Level64`.
   - Thêm **Node_23 = cửa Theme3** cạnh EndRoom Node_19. Toạ độ: Node_23 (−1.08, 5.76), Node_19 (−2.30, −0.11).
   - Thêm link Node_19 ↔ Node_23.
3. **P3:**
   - `Map_Level66` khôi phục về `76458146^`. Level 66 và 66 TJ quay về bản cũ, thắng 100%.
   - `Map_Level_30_P3.prefab` (mới) là Variant của 66, mang toàn bộ chỉnh sửa của GD. Verify hai chiều: 0 khác biệt.
   - Xoá node thừa Node_20–23.
4. Đã `Repoint` cả 3 graph.
5. **Cân tay** (P1 Easy · P2 Normal · P3 Hard, Start Power 10):

   | Phase | Thay đổi chính |
   |---|---|
   | P1 | Enemy 60–400. Range Node_7 / Node_22 bắn 10 / 15. Ambush Node_16: 10 → 80 |
   | P1 | **Multiplier ×2 Node_21 → Buff +400; MultiplierRV ×2 Node_6 → BuffRV +200** |
   | P1 | Boss Node_23: 999 → 1,400 (58%) |
   | P2 | Enemy mở đầu Node_2 / Node_16 = 1,600 / 1,800; enemy khác 1,800–3,200 |
   | P2 | **Enemy chắn EndRoom Node_17 / Node_18 = 7,000 / 7,500** |
   | P2 | Buff 500–800, DeBuff 500 / 800, Ambush Node_12: 100 → 1,200 |
   | P3 | Enemy 12k–18k |
   | P3 | **Enemy chặn EndRoom Node_12 (bắt buộc, trần phase): 1,199 → 110,000 (85%)** |
   | P3 | Buff 4–6k, DeBuff 5k, Reward Node_8 Add 5k |

**Kết quả (Check trên asset):**
- Baseline thắng 100%. Relic 3 thắng 89%, Relic 4 thắng 87%.
- Power cuối phase: **3,7k / 25k / 244k**.
- Validate không vi phạm, không cảnh báo RV.
- Test EditMode **422/422**.

**Còn lệch:**
- P3 có 5 hướng (Hard cần 3).
- Hướng nhờ relic = 7, tối đa 6.
- DominantRoute P1 73%, P2 65%.

## 3. Việc còn mở

- **User nên mở `Map_Level_30_P1` và `Map_Level_30_P2` để kiểm vị trí 2 cửa mới.**
- Addressables cho `Map_Level_30_P1/P2/P3`.
- Khi commit nhớ add file mới: `Level_30_P1`, `MapGraph_Layout_30_P1`, `Map_Level_30_P1/P2/P3.prefab` kèm `.meta`, và `Map_Level66.prefab` (đã khôi phục).
