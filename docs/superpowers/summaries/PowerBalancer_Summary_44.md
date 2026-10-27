# Level Power Balancer — Summary 44 (2026-10-27, Level 75: P1 ×0.12 + bậc thang P2/P3)

Đọc **44 → 43 → 36**. Nhánh `relic-system`. Chưa commit (user tự commit). Sao lưu 3 config trước khi ghi: scratchpad phiên `63cd5b4c…/scratchpad/bak75/`.

## 1. Hiện trạng trước khi cân

- Số cũ (Summary 15): 6,05k / 38–43k / 396–397k. Start Power 500.
- **P1** (Boss N19 3,000): 12 enemy 200–600, Buff 100–200, Reward Add 300, BuffRV N8 1,200 cạnh Boss. Boss cũ chỉ ~54% Power ăn hết map.
- **P2** (Boss N16): mồi N2 rồi hai nhánh sau sương mù, mỗi nhánh mở bằng cần gạt — trái N3 → Buff N4 → DeBuff N5 → N6 → tp2; phải N8 → Buff N9 → N10 → Ambush N11 → N12 → tp1; cả hai tp dẫn tới Boss.
- **P3** (SaveTheGirl, Boss N8 kèm công chúa): Buff N14 → mồi N13 / Bomber N15; hub Bomber N3; nhánh N2 → tp1 → Reward N6 → N5 (Range); N4 → Buff N9 → N10 → tp2 → N7 → Boss; BuffRV N18.

## 2. Số đã ghi (user duyệt)

| Phase | Thay đổi |
|---|---|
| P1 | **Nhân 0.12, Start Power 500 → 60** (set `playerStartPower` bằng eval): enemy 24–72, Buff 12–24, DeBuff N4 12, Reward N6 Add 36 |
| P1 | **BuffRV N8 1,200 → 54** · **Boss N19 3,000 → 520** |
| P2 | Mồi N2 3,500 → 800 · Buff N4 / N9 → 300 / 250 · DeBuff N5 1,200 → 250 · Ambush N11 2,000 → 300 |
| P2 | N6 4,500 → 2,000 · N10 3,500 → 1,800 · N12 5,000 → 3,500 · **Boss N16 19,000 → 8,800** |
| P3 | Buff N14 5k → 2k · mồi N13 20k → 11k · Bomber N15 20k → 9k · Bomber N3 25k → 12k · N16 20k → 14k · N4 22k giữ |
| P3 | N2 21k → 30k · N10 22k → 40k · N7 26k → 60k · N5 26k → 70k (Range 3k giữ) |
| P3 | Buff N9 6k → 4k · Reward N6 Add 10k → 6k · **BuffRV N18 15k → 9k** · **Boss N8 190k → 234k** |

## 3. Kết quả (Check trên asset, khớp bản nháp)

- Baseline thắng 100%. Relic 3 / Relic 4 thắng **79% / 75%**.
- Power cuối phase: **1,15k / 18k / 497k**. P2 thấp vì chỉ có 4 enemy (giống Level 15).
- Validate không vi phạm. ĐIỂM: CHƯA — số hướng (P2 1, P3 5; hướng nhờ relic 7).
- Lượt chạy kém nhất tới: Boss P1 522 · Boss P2 9,142 · Boss P3 234,080.
- Đã xoá `ZZ_LevelCheck.cs`, recompile 0 lỗi CS.

## 4. Tiếp theo

- Level 80 (map 80 P1 / P2 đã bị GD sửa trong `95b338df` → Dump lại). Đây là level cuối của đợt cân bậc thang.
