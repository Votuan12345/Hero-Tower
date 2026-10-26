# Level Power Balancer — Summary 33 (2026-10-26, Level 25: nén P1 + bậc thang P2/P3)

Đọc **33 → 32 → 29 → 17**. Nhánh `relic-system`. Chưa commit (user tự commit). Bản sao lưu 3 config trước khi ghi: scratchpad của phiên, thư mục `bak25/`.

## 1. Hiện trạng và cách nén P1

- Người chơi ra khỏi P1 với **4,4–5k**. Start Power = 10 và các enemy đầu đã rất nhỏ (6, 6, 12), nên **không chia đều** được như Level 10 / 20.
- Dùng cách **nén log**: `v' = 10 × (v / 10)^0.65`, sau đó đặt Boss bằng tay. Số nhỏ gần như giữ nguyên, số lớn thu mạnh, thứ tự bậc thang không đổi. **Start Power giữ 10.**
- Dữ liệu thừa: `Level_25_P1` còn spawn ở **Node_29** (Power 2,880), không có trong graph lẫn trên Map Controller. User tự xử lý.

## 2. Số đã ghi

**P1**

| Loại | Cũ → mới |
|---|---|
| Enemy | 6 / 12 / 25 / 30 / 50 / 60 / 100 / 120 / 150 / 180 / 200 / 350 / 450 / 900 → 7 / 11 / 18 / 20 / 28 / 32 / 45 / 50 / 58 / 65 / 70 / 101 / 119 / 187 |
| **Boss N21** | 1,900 → **500** |
| Buff N5 / N7 / N18 / N22 | → 32 / 58 / 28 / 45 |
| DeBuff N9 / N23 | → 16 / 32 |
| Reward N4 / N13 (phần Add) | 150 / 300 → 58 / 91 |
| Range N15 (sát thương) | 10 → 8 |

**P2** (vào phase với 1,0–1,6k)

| Loại | Node: cũ → mới |
|---|---|
| Mồi | N19 900 |
| Cổng | N15 1,600 · N10 1,800 · N25 2,000 · N12 2,500 · N14 2,800 · N6 3,000 · N4 3,500 |
| **Tường** | N7 / N20 → **16,000** |
| Buff | N3 / N8 300 · N21 300 · N22 250 · N26 400 |
| RV | N2 400 |
| DeBuff | N5 400 · N11 300 |
| Reward | N13 (Add) 200 |

**P3** (vào phase với 32–53k)

| Loại | Node: cũ → mới |
|---|---|
| Mồi | N3 18k |
| Cổng | N2 32k · N7 35k · N11 45k |
| Đường Boss | N15 50k · chắn Boss N14 70k |
| **Boss N16** | 125,000 → **265,000** |
| Buff | N4 8k · N6 6k · N9 8k |
| Reward | N8 (Add) 8k |
| RV | N12 10k |
| DeBuff | N10 10k |

## 3. Kết quả (Check trên asset)

- Baseline thắng **100%**. Relic 3 / Relic 4 thắng 89% / 85%.
- Power cuối phase: **1,35k / 43k / 565k**.
- Lượt chạy kém nhất vẫn vừa đủ thắng:
  - Boss P1: tới với 502.
  - Tường P2: tới với 16,033.
  - Boss P3: tới với 265,010.
- Không có vi phạm nào ngoài PaceDrop (N4 của P2) và cảnh báo RV.
- Đã xoá `ZZ_LevelCheck.cs`, recompile sạch.

## 4. Ghi chú

- Các cổng N15 / N12 / N14 của P2 sát khoảng 100% Power khi tới sớm nhất.
- Quy tắc nén P1 khi Start Power nhỏ: dùng nén log với hệ số 0.65. Chỉnh Boss sao cho lượt chạy kém nhất tới Boss chỉ vừa đủ.
- Tiếp theo: Level 30 → 80.
