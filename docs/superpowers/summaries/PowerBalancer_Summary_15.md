# Level Power Balancer — Summary 15 (2026-10-22, Lever map 34/80 + Level 5)

Đọc theo thứ tự **15 → 14 → 13**. Nhánh `relic-system`. Chưa commit gì (user tự commit).

## 1. Fog/Lever Map_Level34 (dùng chung cho Level_34, Level_34_TJ, Level_80_P3)

- User đổi `Fog_Lever_2` (trigger 2) thành **`Fog_Lever_1` (trigger 1)** trong **prefab gốc** `Map_Level34`.
- Cả 3 config có lever giống nhau: Node_6 = lever 1, Node_16 = lever 2, cửa Node_17 cần trigger 2. Giờ Lever1 mở Fog, Lever2 mở cửa.
- Kết quả mô phỏng:
  - Level_80 vẫn thắng 100%, Boss P3 90%.
  - Level_34 và Level_34_TJ thắng 97%, bằng đúng bản cũ (3% thua do Range Enemy có từ trước).
- Lưu ý: vì sửa ở prefab gốc nên Level_34 và Level_34_TJ cũng đổi cách chơi theo.

## 2. Level 5

**Tình trạng lúc kiểm tra:**
- Từ 16/10, GD sửa thẳng vào Level 5 thường (bản `LevelDatabase_Normal` dùng) qua các commit `f455d431`, `a4a46f7f`, `ca2249bb`, `f7cb40fa`:
  - Đổi layout trong MapGraph_Layout_5.
  - Node_12 đổi thành cửa phase.
  - Đổi Power một số node.
  - Gán relicPoolOverride.
  - Sửa Map_Level5.prefab, khiến Map Controller có node null.
- Tool báo lỗi khi đọc Level 5 thường.

**Đã sửa (user duyệt cả 4 mục):**
1. Khôi phục `Level_5.asset`, `MapGraph_Layout_5.asset`, `Map_Level5.prefab` về commit **`15011927` (30/09)**. Sau khi checkout đã chạy `git restore --staged` để chỉ để lại thay đổi trong working tree.
2. Xoá node thừa của Level 5 thường: Node_12–16. Prefab gốc chỉ có Node_1–11, nên Level 5 thường chỉ còn Node_1–11.
   - Kết quả: thắng 100%, không vi phạm, Boss 78%.
3. **`Map_Level_5_P1` giữ là prefab riêng, không chuyển sang Variant.** Lý do: layout P1 khác bản gốc ở 12/16 node, làm Variant không có lợi. Graph P1 cũng là bản riêng.
4. Dọn bộ 3 phase: P1 xoá Node_13–16 (chỉ còn đến Node_12), P3 xoá Node_24–34 (chỉ còn đến Node_23). Đặt độ khó Easy / Normal / Hard và cân số.

**Số Level_5_P1 → P3:**

| Phase | Nội dung |
|---|---|
| P1 | Giữ số của GD. Chỉ sửa N4: 30 → 25 (tăng đột ngột) và BuffRV N11: 100 → 40. Boss 280 (63%) |
| P2 | Enemy mở đầu N3 / N11 = 300; Enemy khác 250–380 |
| P2 | **Enemy mốc N17 = 3,500 (69%)** |
| P2 | Buff N2 / N21 = 150; Reward N6: ×2 → Add 400 |
| P2 | BuffRV N8 / N20 / N22 / N23 = 800 / 600 / 300 / 600 |
| P3 | Enemy mở đầu N8 / N3 = 3,800; Enemy khác 4,000–5,500; Enemy chắn Boss N12 = 8,000 |
| P3 | Buff N2 / N10 / N15 / N16 = 800 / 1,000 / 1,200 / 1,000; Reward N5 (Add) = 1,500; Ambush N11 = 2,000 |
| P3 | BuffRV N22 = 3,000; RV N6: Multiplier ×2 → Buff 3,000 |
| P3 | **Boss N20 (kèm công chúa): 410 → 60,000 (92%)** |

**Kết quả:**
- Baseline thắng 100%. Relic 3 / Relic 4 thắng 87% / 80%.
- Power cuối phase: 722 / 8,6k / 126k.
- Validate không vi phạm.
- Còn cảnh báo RV ở P2 (do quá nhiều enemy yếu) và ở P3 N6 / N22.

Bản sao lưu trước khi sửa nằm ở scratchpad của phiên (`backup_l5`).
