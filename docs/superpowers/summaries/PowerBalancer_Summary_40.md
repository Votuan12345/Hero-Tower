# Level Power Balancer — Summary 40 (2026-10-27, Level 55: bậc thang P2/P3, P1 giữ)

Đọc **40 → 39 → 36**. Nhánh `relic-system`. Chưa commit (user tự commit; Level 35–50 đã vào `b3527c08`). Sao lưu 3 config trước khi ghi: scratchpad phiên `63cd5b4c…/scratchpad/bak55/`.

## 1. Hiện trạng trước khi cân

- Map P2 đã bị GD sửa trong `95b338df` → khác lúc cân ở Summary 28. Số cũ: 1,13–1,36k / 22,6k / 365–387k.
- **P1** (Normal, Start Power 100): gần như đường thẳng — Buff N2 300 → N5 / N6 230 → Reward Add 100 → DeBuff 160 → tường N9 560 → EndRoom. Power ra 1,13–1,36k, đã trong mục tiêu → **giữ nguyên**.
- **P2** (Boss): N2 → Buff N3 → N4, rồi rẽ N5 → Boss N8, hoặc N9 → Buff N10 → tp → N7 → Boss. Buff N3 / N10 cũ chỉ 20 / 10.
- **P3** (Boss): hai lối xuất phát N2 / N4, hub Buff N3 / N8; ba nhánh cụt N10, N6 → N12 (Range), N15 → N11; hai lối vào Boss N20 qua N17 hoặc N19.
- Level không có BuffRV.

## 2. Số đã ghi (user duyệt)

| Phase | Thay đổi |
|---|---|
| P2 | Mồi N2 820 → 800 · cổng N4 1,300 → 1,600 · N5 3,100 → 2,800 · N9 1,900 → 2,500 · N7 7,100 → 4,500 |
| P2 | Buff N3 20 → 200 · N10 10 → 300 · Ambush N6 34 → 300 |
| P2 | **Boss N8 7,200 → 12,500** (phải ăn hết map; lượt kém nhất tới với 13,530) |
| P3 | Mồi N2 9k → 14k · N4 10k → 16k · cổng N9 12k → 25k · N5 13k → 28k |
| P3 | Nhánh cụt N10 15k → 22k · N6 17k → 30k · N12 22k → 32k (Range 800 → 1,500) · N11 25k → 35k |
| P3 | Chắn Boss N17 30k → 40k · N19 32k → 45k · **Boss N20 180k → 265k** |
| P3 | Giữ: Buff N3 / N8 / N15 / N18 3k, DeBuff N14 / N21 4k, Ambush N13 3k |

## 3. Kết quả (Check trên asset, khớp bản nháp)

- Baseline thắng 100%. Relic 3 / Relic 4 thắng **87% / 87%**.
- Power cuối phase: **1,35k / 26k / 553k**.
- Validate không vi phạm.
- ĐIỂM: CHƯA — chỉ vì số hướng (P1 1, P2 2, P3 7; hướng nhờ relic 8). Lệch do cấu trúc map.
- Lượt chạy kém nhất tới: tường P1 570 · Boss P2 13,530 · Boss P3 265,560.
- Đã xoá `ZZ_LevelCheck.cs`, recompile 0 lỗi CS.

## 4. Tiếp theo

- Level 60 → 80. Map 60, 65, 70, 80 đã bị GD sửa trong `95b338df` → Dump lại, không tin số Summary cũ.
