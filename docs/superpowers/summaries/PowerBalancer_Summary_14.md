# Level Power Balancer — Summary 14 (2026-10-22, Level_80)

Đọc theo thứ tự **14 → 13 → 12**. Nhánh `relic-system`. Chưa commit gì (user tự commit).

## 1. Khôi phục Node_13 của Level_80_P1

- `Level_80_P1.asset` chưa từng được commit, nên git không có bản gốc của file này. Bản gốc lấy từ `Configs/Levels/Level_80.asset`, là file đã có trên git và P1 được copy từ nó.
- Node_13 bị đổi nhầm thành Door_PhaseExit. Mình trả về `Trap_Goblin_I_Ambush` (Power 100).
- Node_33 đổi từ TeleportGate_1 thành Door_PhaseExit là user cố ý (node cửa thêm vào), nên giữ nguyên.

## 2. Cân Level_80

Cấu hình: P1 Normal/Easy · P2 Boss/Normal · P3 Normal (có công chúa)/Hard · Start Power 100.

**Đã xoá node thừa** (user xác nhận P1 tối đa Node_33, P2 tối đa Node_13, P3 tối đa Node_21). Tất cả node bị xoá đều nằm trong danh sách "không có trên Map Controller", nên xoá an toàn.

**Còn hỏi user, chưa trả lời:** Lever1 ở P3 (Node_6) không mở gì. Fog 2 (Node_8, 14, 20, 21) và cửa Node_17 đều do Lever2 (Node_16) mở.

**Đổi Multiplier → Add Power:**
- P2 Node_12: ×2 → +2,000.
- P3 Node_7: ×106 (gõ nhầm) → +8,000.
- P3 Node_11: ×2 → +8,000.

**Số đã ghi:**

| Phase | Nội dung |
|---|---|
| P1 | Enemy 40 → 400: N6 = 40, N2 = 60, N9 = 80, N4 = 90, N5 = 120, N10 = 150, N11 = 200, N17 = 200, N29 = 180, N28 = 250, N23 = 300, N24 = 400 |
| P1 | **Enemy chắn EndRoom N19 / N26: 4,000 → 1,400** |
| P1 | Buff N8 / N3 / N15 / N22 / N18 = 30 / 40 / 80 / 120 / 150; DeBuff-bom N14 / N21 = 60 / 100; Ambush N13 = 40 |
| P1 | Reward N20 (Add): 1,500 → 200; BuffRV N27 / N31: 2,500 → 400 |
| P2 | Enemy mở đầu N3 = 1,600; Enemy N5 / N9 / N11 = 2,800 / 3,500 / 2,500 |
| P2 | Buff N4 / N6 = 1,200 / 1,000; Buff N12 = 2,000; BuffRV N10 = 1,500 |
| P2 | **Boss N8: 555 → 15,000 (85%)** |
| P3 | Enemy mở đầu N4 = 16,000; Enemy N2 / N19 / N12 / N13 / N21 = 18,000 / 22,000 / 22,000 / 26,000 / 28,000 |
| P3 | Range N1 / N10 = 20,000 / 21,000 (sát thương 3,000); Bomber N5 = 25,000 |
| P3 | Buff N3 / N20 = 4,000 / 8,000; Buff N7 / N11 = 8,000; DeBuff-bom N9 = 6,000 |
| P3 | **Boss N15 (kèm công chúa): 2,999 → 185,000 (90%)** |

**Kết quả (Check trên asset):**
- Baseline thắng 100%. Relic 3 / Relic 4 thắng 83% / 80%.
- Power cuối phase trung bình: 3,9k / 33k / 390k.
- Validate không vi phạm. Hướng nhờ relic: 7.

**Còn lệch:**
- P3 có 6 hướng, Hard cần 3.
- Cảnh báo RV P2 N10 vẫn còn dù đã hạ giá trị, do vị trí node sát Boss.
- DominantRoute P2: một hướng chiếm 61%.
