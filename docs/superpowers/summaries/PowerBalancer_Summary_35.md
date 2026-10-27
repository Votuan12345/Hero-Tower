# Level Power Balancer — Summary 35 (2026-10-27, Level 35: nén P1 + bậc thang P2/P3)

Đọc **35 → 34 → 33 → 29 → 17**. Nhánh `relic-system`. Chưa commit (user tự commit). Bản sao lưu 3 config trước khi ghi nằm trong scratchpad của phiên, thư mục `bak35/`.

## 1. Hiện trạng

- **P1:** Power ra khỏi P1 tới **6,7k**. P1 chỉ có 5 enemy, Buff N2 = 200 nằm ngay đầu map. Nén log với hệ số **0.6**, Start Power giữ 10. Hạ riêng N3 xuống 35 để không bị PaceSpike (Easy).
- **P2:** gần như một đường thẳng N2 → N3 → N4 → N6 → tường N7 → EndRoom. Nhánh tắt N11 → N10 → N6 không đủ Power nếu đi trước.
- **P3:**
  - Chuỗi chính N4 → N5 → N6 → N7 → N9 → Boss N12.
  - Nhánh N13 → N17 → Boss.
  - Nhánh phụ N11 → N18 → N19 → N20.

## 2. Số đã ghi

**P1**

| Loại | Cũ → mới |
|---|---|
| Enemy N3 / N9 / N8 / N6 / N12 | 130 / 390 / 440 / 1,080 / 1,800 → 35 / 90 / 97 / 166 / 225 |
| **Boss N11** | 2,600 → **500** |
| Buff N2 / N4 / N7 | → 60 / 77 / 40 |
| DeBuff N10 | → 77 |
| Range N9 | → 19 |

**P2**

| Loại | Cũ → mới |
|---|---|
| Enemy N2 / N3 / N4 / N6 | 3,500 / 4,000 / 4,500 / 6,000 → 800 / 1,600 / 2,800 / 5,500 |
| **Tường N7** | 15,000 → **11,500** |
| Buff N9 / N5 | → 500 / 600 |
| RV N11 | → 400 |
| Reward N10 (Add) | 1,500 → 800 |

**P3**

| Loại | Giá trị mới |
|---|---|
| Mồi | N2 15k |
| Cổng | N4 32k · N5 40k |
| Nhánh | N19 25k · N13 30k |
| Chuỗi giữa | N6 33k · N7 38k |
| Chắn Boss | N9 40k · N17 45k |
| **Boss N12** | 205,000 → **280,000** |
| Buff | N3 / N15 / N18 4k · N8 5k |
| Reward N20 (Add) | 8k |
| RV N10 | 8k |
| DeBuff N14 | 10k |

## 3. Kết quả (Check trên asset)

- Baseline thắng 100%. Relic 3 / Relic 4 thắng 83% / 83%.
- Power cuối phase: **1,2k / 25k / 592k**.
- **Validate không vi phạm.** Còn 1 PaceDrop ở P3 N13 (chấp nhận) và cảnh báo RV N10.
- Lượt chạy kém nhất tới các mốc:
  - Boss P1: 538.
  - Tường P2: 12,440.
  - Boss P3: 281,285.
- Đã xoá `ZZ_LevelCheck.cs`, recompile sạch.

## 4. Ghi chú

- P2 ngắn (chỉ ~25k), nên P3 phải tăng Power nhiều hơn → **592k**, cao nhất từ đầu tới giờ.
- Nếu muốn kéo P3 xuống ~550k thì giảm N6 / N7 / N9.
- Tiếp theo: Level 40 → 80.
