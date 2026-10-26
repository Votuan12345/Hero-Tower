# Level Power Balancer — Summary 32 (2026-10-26, Level 20: thu nhỏ P1 + bậc thang P2/P3)

Đọc **32 → 31 → 30 → 29 → 17**. Nhánh `relic-system`. Chưa commit (user tự commit). Bản sao lưu 3 config trước khi ghi: scratchpad của phiên, thư mục `bak20/`.

## 1. Hiện trạng

- Người chơi ra khỏi P1 với **2,3–3,1k**, cao hơn mức ~1,1k. Vì vậy thu nhỏ P1 khoảng 0,4 lần, kể cả Start Power **100 → 40**, ghi vào `playerStartPower` của `Level_20_P1`.
- **P1:** Boss N17 nằm sát điểm xuất phát N1, đúng như map gốc.
- **P2:** có hai tường trước EndRoom N18 là N17 và N20 (giống Level 10).
- **P3:**
  - Teleport N4 ↔ N5 dẫn tới N11 (Range Enemy).
  - Bomber N15.
  - Boss N8 tới được qua N21 hoặc N28.
  - Reward N17 nằm sau DeBuff N16.

## 2. Số đã ghi

**P1 (×0,4):**
- Enemy: 60 / 90 / 110 / 120 / 140 / 160 / 200 / 210 / 260 / 320 → 25 / 35 / 45 / 50 / 55 / 65 / 80 / 85 / 105 / 130.
- Boss N17: 1,150 → **460**.
- Buff N5 / N9 / N19 → 60 / 25 / 50. RV N18 → 160. Reward N4 → 30.
- DeBuff N11 / N14 → 40 / 25.
- Sát thương Range N6: 20 → 8.

**P2 (vào phase với 890–1,3k):**

| Vai trò | Node → giá trị mới |
|---|---|
| Mồi | N4 500 |
| Cổng đầu | N9 1,300 · N3 1,000 |
| Cổng tiếp | N7 2,000 · N14 3,000 |
| Mồi / cổng giữa | N13 1,500 · N12 2,200 · N15 2,500 · N19 3,200 |
| Tường | N17 / N20 7,000 → **14,000** |
| Buff | N2 200 · N8 400 · N10 300 |
| Reward | N6 (Add) 500 |
| DeBuff | N5 200 · N11 300 · N16 500 |
| Ambush | N21 600 |

**P3 (vào phase với 28–48k):**

| Vai trò | Node → giá trị mới |
|---|---|
| Mồi bắt buộc | N2 18k |
| Cổng hai hướng | N6 30k · N11 30k (Range 2,000) |
| Cổng giữa | N13 30k · Bomber N15 40k |
| Chắn Boss | N21 40k · N28 45k |
| Mồi | N10 12k · N18 16k · N22 18k · N20 20k (Range 2,000) · N25 22k |
| Boss | N8 195,000 → **280,000** |
| DeBuff | N16 10k · N19 10k · N26 12k |
| Reward | N17 (Add) 12k |
| Buff | N7 / N12 5k · N23 8k |
| RV | N9 / N14 8k · N24 / N27 10k |

## 3. Kết quả (Check trên asset)

- Baseline thắng 100%. Relic 3 / Relic 4 thắng 88% / 83%. Bản Relic 4 có 12 lượt thua do Range bắn hết Power.
- Power cuối phase: **1,1k / 39k / 581k**.
- Lượt chạy kém nhất tới tường P2 với 14,024 và tới Boss với 280,064.
- Cảnh báo còn lại: PaceDrop ở các mồi, RV tới muộn. Không có cảnh báo nào khác.
- Đã xoá `ZZ_LevelCheck.cs` khỏi Assets, recompile sạch.

## 4. Ghi chú

- P3 ra 581k, nhỉnh hơn Level 5–15 vì P2 có hai tường. Người chơi đánh cả hai thì vào P3 với 48k.
- Cổng P2 N9 / N7 sát 96–99% Power khi tới sớm nhất.
- Tiếp theo: Level 25 → 80, cùng kiểu.
