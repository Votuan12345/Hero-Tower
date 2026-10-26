# Level Power Balancer — Summary 34 (2026-10-26, Level 30: nén P1 + bậc thang P2/P3)

Đọc **34 → 33 → 29 → 17**. Nhánh `relic-system`. Chưa commit (user tự commit). Bản sao lưu 3 config trước khi ghi nằm trong scratchpad của phiên, thư mục `bak30/`.

## 1. Hiện trạng

- Người chơi ra khỏi P1 với khoảng 3,8k, Start Power = 10. Dùng cùng cách nén log như Level 25, với hệ số **0.62**. Boss chỉnh tay. P1 có nhiều Buff lớn nên nén cả Buff lẫn enemy.
- P2 có 2 tường trước EndRoom: N17 (nằm ngay sau N16, cạnh điểm xuất phát) và N18 (sau N8).
- P3 là loại Normal. EndRoom N11 chỉ tới được qua tường N12.

## 2. Số đã ghi

**P1**

| Loại | Giá trị (cũ → mới) |
|---|---|
| Enemy | 60 / 80 / 120 / 200 / 220 / 300 / 400 → 30 / 36 / 47 / 64 / 68 / 82 / 98 |
| **Boss N23** | 1,400 → **500** |
| Buff | 100 / 185 / 200 / 250 / 400 → 42 / 61 / 64 / 74 / 98 |
| RV N6 | → 64 |
| DeBuff N4 | → 27 |
| Ambush N16 | → 36 |
| Range N7 / N22 | → 8 / 10 |
| Bomber N2 / N11 | giữ 5 |

**P2**

| Vai trò | Giá trị mới |
|---|---|
| Mồi | N2 700 |
| Cổng | N16 1,200 · N10 1,500 · N5 1,600 · N11 1,800 · N6 2,200 · N13 2,500 · N7 2,800 · N15 3,000 · N8 3,500 |
| **Tường** | N17 / N18 → **17,000** |
| Buff | N4 / N9 / N20 → 300 / 250 / 300 |
| DeBuff | N3 → 200 · N14 → 400 |
| Ambush | N12 → 500 |

**P3**

| Vai trò | Giá trị mới |
|---|---|
| Mồi | N3 20k · N18 22k |
| Cổng | N4 35k · N19 32k · N14 40k · N17 45k · N15 50k |
| **Tường** | N12: 110,000 → **260,000** |
| Buff | N2 5k · N6 / N9 6k · N13 8k |
| Reward | N8 (Add) 10k |
| DeBuff | N5 / N7 8k |

## 3. Kết quả (Check trên asset)

- Baseline thắng 100%. Relic 3 / Relic 4 thắng 89% / 86%.
- Power cuối phase: **1,2k / 47k / 560k**.
- **Validate không vi phạm.**
- Lượt chạy kém nhất tới đúng sát ngưỡng ở cả 3 mốc:
  - Boss P1: 501.
  - Tường P2: 17,013.
  - Tường P3: 260,004.
- Đã xoá `ZZ_LevelCheck.cs`, recompile sạch.

## 4. Ghi chú

- Cổng P3 hơi lỏng: khoảng 50–66% Power khi tới sớm nhất. Nếu muốn chặt hơn thì đặt N4 = 42k, N19 = 40k; tổng P3 sẽ lên khoảng 590k.
- Tiếp theo: Level 35 → 80.
