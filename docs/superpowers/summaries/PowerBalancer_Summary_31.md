# Level Power Balancer — Summary 31 (2026-10-26, Level 15: bậc thang P2/P3)

Đọc **31 → 30 → 29 → 17**. Nhánh `relic-system`. Chưa commit (user tự commit). Bản sao lưu 3 config trước khi ghi nằm trong scratchpad của phiên, thư mục `bak15/`.

## 1. Hiện trạng

- **P1 giữ nguyên.** Power ra khỏi P1 là 980, đã trong mức ~1k, và P1 vốn đã có bậc thang (15 → 25 → 40 → 150 → 220 → Boss 390).
- **P2 map nhỏ**, chỉ 5 enemy và không có tường trước EndRoom: N1 → N2 → N3, rồi rẽ hai nhánh:
  - nhánh trên N4 → N6 → N7 → EndRoom N10;
  - nhánh dưới N8 → N9 → N10.
- **P3** có 14 enemy, 2 Range Enemy (N9, N22) và teleport N23 ↔ N12. Boss N26 chỉ tới được qua N22.

## 2. Số đã ghi

**P2** (vào phase với 980):

| Node | Cũ → Mới |
|---|---|
| N2 (mồi) | 600, giữ nguyên |
| N3 (cổng bắt buộc) | 1,100 → 1,300 |
| N4 | 950 → 2,000 |
| N8 | 950 → **3,000**. Lớn hơn Power khi tới N3, nên phải đi N4 trước. |
| N7 | 1,050 → 4,500 |
| Buff N6 / N9 | 800 → 1,000 / 1,200 |
| Reward N11 (Add) | 600 → 1,500 |

**P3** (vào phase với 9–16k):

| Vai trò | Node: cũ → mới |
|---|---|
| Mồi bắt buộc | N2 3,000 → 6,000 · N3 4,000 → 10,000 |
| Cổng ngã ba N4 | N5 → 20,000 · N15 → 22,000 |
| Cổng tiếp | N7 → 32,000 · N14 → 30,000 |
| Đường vào Boss | N21 → 35,000 · N22 → 45,000 |
| Mồi | N8 14k · N9 15k · N13 10k · N17 8k · N19 10k · N20 12k |
| Boss | N26 88,000 → **265,000** |
| Sát thương Range | N9 500 → 1,000 · N22 800 → 2,000 |
| DeBuff | N16 4,000 → 6,000 |
| Buff | N4 → 3,000 · N11 / N18 → 4,000 |
| Reward (Add) | N6 4,000 → 6,000 |
| RV | N10 / N24 / N25 → 6,000 |

## 3. Kết quả (Check trên asset)

- Baseline thắng 100%. Relic 3 / Relic 4 thắng 86% / 90%.
- Power cuối phase: **980 / 13,8k / 541k**.
- Lượt chạy kém nhất tới Boss với 265,080.
- Cảnh báo còn lại:
  - PaceDrop ở các mồi: chấp nhận theo Summary 29.
  - AboveCeiling ở P2 N4 / N7 / N8: tool lấy N3 làm trần vì P2 không có tường cuối. Bỏ qua.
  - RV tới muộn: do cấu trúc map.
- Đã xoá `ZZ_LevelCheck.cs` khỏi Assets, recompile sạch.

## 4. Ghi chú

- P2 ít enemy nên chỉ kết thúc ở ~14k. Phần tăng Power dồn sang P3.
- Các cổng sâu trong P3 (N21, N22) chỉ khoảng 40–45% Power khi tới. Muốn chặt hơn thì P3 lên ~700k, nên giữ ở mức ~540k.
- Tiếp theo: Level 20 → 80, cùng kiểu.
