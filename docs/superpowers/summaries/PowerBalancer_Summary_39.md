# Level Power Balancer — Summary 39 (2026-10-27, Level 50: P1 ×0.1 + bậc thang P2/P3)

Đọc **39 → 38 → 36**. Nhánh `relic-system`. Chưa commit (user tự commit). Sao lưu 3 config trước khi ghi: scratchpad phiên `af3c4ece…/scratchpad/bak50/`.

## 1. Hiện trạng trước khi cân

- Số cũ (Summary 27): Power cuối phase **7,2k / 57k / 406k**, Start Power 50. Phẳng hoàn toàn: mọi enemy P2 (2–3,6k) nhỏ hơn Power vào phase, P3 cũng vậy.
- **P1** (Normal, tường N22 trước EndRoom N24): 14 enemy, BuffRV N20 300.
- **P2** (Normal, tường N11 15k trước EndRoom N21): hai mồi N2 / N16 cạnh điểm xuất phát; cụm trái N3 / N5 / N6 / N7 / N8 / N9 / N10, cụm phải N18 → N17 → N20 → N22 → N24 → N25; N12 / N19 / N13 dẫn vào tường.
- **P3** (SaveTheGirl, Boss N4 kèm công chúa): lối tắt N2 → N6 → N7 → Boss; hai nhánh N14 → N3 → N11 → N12 → N10 và N8 → N5 / N9 → hub N15 → N17 → Boss.

## 2. Số đã ghi (user duyệt)

**P1 (Easy): nhân 0.1, Start Power 50 → 5** (set `playerStartPower` riêng bằng eval)

- Lần thử ×0.2 (Start 10) bị kẹt 2,8% ở P2, vì tường N22 = 260 quá nhỏ nên có lượt ra P1 chỉ với 538.
- Bản ghi: enemy = 0.1 × cũ (N5 3 … N18 / N21 120), Buff 10 → 1, DeBuff 34 / 50, Reward Add 10 / 20.
- **Tường N22: 1,300 → 440** (79% Power tới; 520 bị PaceSpike Easy).
- **BuffRV N20: 300 → 30** (Reward thường lớn nhất 20 → 1,5 lần).

**P2 (Normal)**

| Vai trò | Cũ → mới |
|---|---|
| Mồi N2 / N16 | 2,200 / 2,000 → 650 / 700 |
| Cổng N3 / N10 / N9 / N17 / N15 | 2,500 / 2,400 / 2,600 / 2,600 / 3,400 → 1,050 / 1,250 / 1,400 / 1,250 / 2,450 |
| Enemy sâu N8 / N6 / N19 / N20 / N24 / N12 / N25 / N14 | → 1,550 / 1,750 / 1,750 / 1,750 / 1,800 / 1,950 / 2,100 / 1,600 |
| Buff N5 / N7 / N18 / N22 | 800 / 1,000 / 600 / 1,200 → 200 / 300 / 200 / 350 |
| Reward N4 (Add) · DeBuff N23 | 2,000 → 400 · 1,500 → 500 |
| **Tường N11** | 15,000 → **17,000** |

**P3 (Hard)**

| Vai trò | Cũ → mới |
|---|---|
| Buff N2 / N9 / N11 | 5k → 3k / 4k / 4k |
| DeBuff N6 / N13 | 8k / 10k → 4k / 6k |
| Mồi N14 / N8 | 16k / 17k → 19k / 20k (N14 phải > tường P2 17k) |
| **Cổng lối tắt N7** | 23k → **50k** |
| Enemy N3 / N5 / N10 / N12 / N15 | 18k / 20k / 24k / 21k / 26k → 28k / 32k / 30k / 36k / 40k |
| Reward N17 (Add) | 10k → 8k (N16 giữ 6k) |
| **Boss N4** | 195k → **260k** |

## 3. Kết quả (Check trên asset, khớp bản nháp)

- Baseline thắng 100%. Relic 3 / Relic 4 thắng **79% / 74%**.
- Power cuối phase: **994 / 40k / 547k**.
- Validate không vi phạm.
- ĐIỂM: CHƯA — P3 có 4 hướng (Hard cần 3), hướng nhờ relic 7 (tối đa 6). Lệch do cấu trúc map.
- Lượt chạy kém nhất tới: tường P1 441 · tường P2 17,015 · Boss P3 260,048.
- Đã thử nới tường P1 (520 → 440) và P2 (18k → 17k): Relic chỉ tăng khoảng 2%. Thua khi có Relic đều là "Kẹt", rải ở cả 3 phase.
- Cảnh báo chấp nhận: PaceDrop P2 N14, DominantRoute P1 83%.
- Đã xoá `ZZ_LevelCheck.cs`, recompile 0 lỗi CS.

## 4. Ghi chú

- Git status lúc bắt đầu Level 50 đã có thay đổi ở `Level_40.asset`, `MapGraph_Layout_40*`, `Map_Level40.prefab`, `Map_Level45.prefab`, `Map_Level_40_P1/P2.prefab`, `Test.unity` — không phải mình sửa, có lẽ do user chỉnh khi chơi thử.
- Tiếp theo: Level 55 → 80. Map 55, 60, 65, 70, 80 đã bị GD sửa trong `95b338df` → Dump lại.
