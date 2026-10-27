# Level Power Balancer — Summary 41 (2026-10-27, Level 60: nén log P1 + bậc thang P2/P3)

Đọc **41 → 40 → 36**. Nhánh `relic-system`. Chưa commit (user tự commit). Sao lưu 3 config trước khi ghi: scratchpad phiên `63cd5b4c…/scratchpad/bak60/`.

## 1. Hiện trạng trước khi cân

- Map P1 / P2 đã bị GD làm lại trong `95b338df` → khác Summary 10 / 18. Số cũ: 2,7–2,9k / 28k / 438–478k.
- **P1** (Normal, Start Power 10, tường N26 trước EndRoom): hai lối xuất phát N2 / N17, nhiều enemy nhỏ; Buff / Reward rất lớn so với enemy (Buff 260 / 480, Reward Add 500 / 300, BuffRV 780).
- **P2** (Boss): N2 Ambush → N3, hoặc N7 Reward → N6; Buff N4 / N5 / N11; hai cổng N8 / N15; nhánh N11 → N12 DeBuff → N13; Boss N10 chỉ tới được qua N9.
- **P3** (SaveTheGirl, Boss N22 kèm công chúa): N3 → N2 → N5, rẽ N6 (→ tp / Reward N17 → N16) hoặc N9 BuffRV → N10 → N11 → DeBuff N12; Boss chỉ qua N21.
- Tool báo node graph thừa không có trên Map Controller: P2 Node_17–25, P3 Node_23–34 (có từ trước, tool bỏ qua, không xoá).

## 2. Số đã ghi (user duyệt)

**P1 (Easy): nén log k = 0.6** `v' = 10 × (v / 10)^0.6`; enemy ≤ 20 giữ nguyên.

| Loại | Cũ → mới |
|---|---|
| Enemy | N13 40 → 23 · N12 50 → 26 · N11 65 → 31 · N8 70 → 32 · N23 80 → 35 · N10 85 → 36 · N9 100 → 40 · N15 120 → 44 · N22 200 → 60 |
| Buff N6 / N21 | 260 / 480 → 70 / 102 (N18 20 giữ) |
| Reward N24 / N28 (Add) | 500 / 300 → 105 / 77 |
| DeBuff N7 / N19 | 160 / 260 → 53 / 70 |
| **BuffRV N20** | 780 → **136** (1,3× Reward thường lớn nhất) |
| **Tường N26** | 800 → **500** (550 / 520 bị PaceSpike Easy) |

**P2 (Normal)**

| Vai trò | Cũ → mới |
|---|---|
| Reward N7 · Ambush N2 | Add 500 → 150 · 600 → 150 |
| Mồi N3 / N6 | 1,200 / 1,100 → 900 / 1,000 |
| Buff N4 / N5 / N11 · DeBuff N12 | 700 / 600 / 700 → 250 / 250 / 300 · 1,200 → 400 |
| **BuffRV N14** | 1,500 → **450** (1,5×) |
| Cổng N8 / N15 / N13 | 1,800 / 2,000 / 3,000 → 2,000 / 2,400 / 3,500 |
| Chắn Boss N9 | 2,600 → 5,000 (Range 150 giữ) |
| **Boss N10** | 12,000 → **14,000** |

**P3 (Hard)**

| Vai trò | Cũ → mới |
|---|---|
| Buff N3 / N15 / N20 | 6k / 12k / 15k → 3k / 8k / 8k (Reward N17 Add 8k giữ) |
| **BuffRV N9 / N18** | 15k / 20k → **11k / 12k** (1,4–1,5×) |
| DeBuff N12 · Ambush N8 | 30k → 12k · 8k → 6k |
| Enemy N2 / N4 / N5 / N6 / N10 / N16 / N11 | 14k / 15k / 18k / 22k / 28k / 30k / 34k → 18k / 20k / 32k / 35k / 38k / 38k / 42k (Range N11 1,500 → 2,000) |
| Bomber N13 / N19 · chắn Boss N21 | 38k / 42k · 46k → 45k / 50k · 50k |
| **Boss N22** | 210k → **260k** |

## 3. Kết quả (Check trên asset, khớp bản nháp)

- Baseline thắng 100%. Relic 3 / Relic 4 thắng **82% / 79%**.
- Power cuối phase: **1,16k / 30k / 559k**.
- Validate không vi phạm.
- ĐIỂM: CHƯA — số hướng (P3 4 so với 3; hướng nhờ relic 9 so với 6).
- Cảnh báo **BossTooEasy P3**: Boss 260k = 84% Power tới trung vị (308k). Không nâng được vì lượt kém nhất tới chỉ 260,023 → user chấp nhận.
- Lượt chạy kém nhất tới: tường P1 501 · Boss P2 14,003 · Boss P3 260,023.
- Đã xoá `ZZ_LevelCheck.cs`, recompile 0 lỗi CS.

## 4. Tiếp theo

- Level 65 → 80. Map 65, 70, 80 đã bị GD sửa trong `95b338df` → Dump lại.
- Git status lúc bắt đầu Level 60 có `Level_55_P1.asset` + `Map_Level_55_P1.prefab` bị sửa — không phải mình (P1 Level 55 giữ nguyên), có lẽ user chỉnh khi chơi thử.
