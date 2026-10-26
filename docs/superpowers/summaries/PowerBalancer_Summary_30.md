# Level Power Balancer — Summary 30 (2026-10-26, Level 10: thu nhỏ P1 + bậc thang P2/P3)

Đọc **30 → 29 → 17**. Nhánh `relic-system`. Chưa commit (user tự commit). Bản sao lưu 3 config trước khi ghi: scratchpad của phiên, thư mục `bak10/`.

## 1. Vì sao phải thu nhỏ P1

- Level 10 cũ cũng bị phẳng như Level 5. P2 có 11 enemy 1,2–1,6k trong khi người chơi vào với 2,3–3,8k, chỉ hai tường N5 8k / N15 10k chặn. P3 có enemy 6–12k trong khi người chơi vào với 25–37k.
- Người chơi ra khỏi P1 với khoảng **3,1k**, gấp khoảng 4 lần Level 5. Nếu xếp bậc thang mà vẫn giữ P1 thì P2 lên khoảng 72k và P3 khoảng 1 triệu.
- **User chọn thu nhỏ P1 khoảng 1/3, kể cả Start Power**, rồi cân P2 + P3 như Level 5.

**Quy tắc chung rút ra:** Power ra khỏi P1 nên vào khoảng **0,7–1,1k**. Khi đó tổng ba phase giữ được ở mức khoảng 1k / 30k / 500k.

## 2. Số đã ghi

**P1** (Start Power **100 → 35**, ghi vào `playerStartPower` của `Level_10_P1`):

| Node | Cũ → Mới |
|---|---|
| N2 / N9 / N11 | 50 / 70 / 70 → 18 / 25 / 25 |
| N17 / N16 | 150 / 200 → 50 / 70 |
| N4 / N7 / N13 | 250 → 85 |
| N5 / N14 / N6 | 300 / 350 / 500 → 100 / 120 / 170 |
| Boss N15 | 1,150 → **400** |
| DeBuff N3 / Buff N10 / Buff N12 / RV N8 | 40 / 80 / 60 / 150 → 15 / 30 / 20 / 50 |

**P2** (vào phase với 800–1,1k):

| Vai trò | Node: cũ → mới |
|---|---|
| Mồi đầu | N2 / N8 / N6 → 450 / 500 / 600 |
| Cổng 1 | N3 / N10 / N18 → 1,100 / 1,100 / 1,200 |
| Mồi | N11 / N17 / N14 → 700 / 800 / 1,200 |
| Cổng 2 | N12 → 2,600 · N13 → 3,200 |
| Hai tường trước EndRoom | N5 / N15 → **12,000 / 12,000** (hai lối ra ngang nhau, tường còn lại là thưởng thêm) |
| Buff | N19 / N9 / N7 → 200 / 200 / 250 |
| RV | N4 / N21 / N22 → 500 / 400 / 800 |

**P3** (vào phase với khoảng 24–37k):

| Vai trò | Node: cũ → mới |
|---|---|
| Mồi đầu | N3 / N6 → 15,000 / 16,000 |
| Cổng | N4 / N7 → 35,000 · N16 → 30,000 |
| Mồi | N21 → 12k · N12 → 14k · N11 → 16k · N14 → 18k |
| Chắn Boss | N10 → 55,000 |
| Boss | N18 100,000 → **240,000** |
| DeBuff | N5 → 3,000 · N20 giữ 4,000 |
| Ambush | N9 5,000 → 8,000 |
| Reward / RV | Reward N8 (Add) 3,000 → 6,000 · RV N22 → 6,000, N19 → 6,000, N13 6,000 |
| Buff | N2 → 2,000 · N17 → 4,000 · N15 4,000 |

## 3. Kết quả (Check trên asset)

- Baseline thắng 100%. Relic 3 / Relic 4 thắng 86% / 81%.
- Power cuối phase: **1,1k / 32,9k / 507k**.
- Lượt chạy kém nhất tới tường P2 với 12,018 và tới Boss P3 với 240,058.
- Còn 6 cảnh báo PaceDrop ở các mồi, chấp nhận theo Summary 29 §2.
- Đã xoá `ZZ_LevelCheck.cs` khỏi Assets, recompile sạch.
- Bản trong `docs/superpowers/scripts/` đã có thêm edit `start=V`: đặt Start Power khi thử số. Lúc ghi asset phải tự set `playerStartPower`, vì Apply của tool không ghi trường này.

## 4. Việc còn mở

- Start Power 35 khác Level 10 thường (100). User đã duyệt.
- DeBuff P3 chỉ khoảng 2–3% Power, trap gần như vô hại. Có thể nâng lên ~10k nếu user muốn.
- Các level 3 phase còn lại (15 → 80) vẫn phẳng. Mỗi level nên kiểm Power ra khỏi P1 trước; nếu vượt khoảng 1,1k thì thu nhỏ P1 như Level 10.
