# Level Power Balancer — Summary 43 (2026-10-27, Level 70: P1 ×0.15 + bậc thang P2/P3)

Đọc **43 → 42 → 36**. Nhánh `relic-system`. Chưa commit (user tự commit). Sao lưu 3 config trước khi ghi: scratchpad phiên `63cd5b4c…/scratchpad/bak70/`.

## 1. Hiện trạng trước khi cân

- Map 70 P1 / P2 đã bị GD sửa trong `95b338df`. Số cũ: 3,1–4,3k / 12–23k / 329–333k. Start Power 100.
- **P1** (Normal): không có tường riêng — EndRoom N20 chỉ tới được qua **một trong ba** enemy N12 / N13 / N14 (600 / 600 / 650) → coi là **ba lối ra**.
- **P2** (Normal): hub N3 → N2 / Reward N8 / Buff N6 / Buff N12; nhánh N6 → N7 → Buff N9 → N15; N12 → N11; tường N14 trước EndRoom N16.
- **P3** (Boss): hai Bomber mở đầu N2 / N11; hub N7 (Range); nhánh tp2 N9 → N19; N15 → Ambush N16 → N17 → Buff N20 → chắn Boss N22 (Range) → Boss N23.

## 2. Số đã ghi (user duyệt)

| Phase | Thay đổi |
|---|---|
| P1 | **Nhân 0.15, Start Power 100 → 15** (set `playerStartPower` bằng eval): enemy N21 6 · N4 9 · N2 / N6 15 · N5 18 · N11 / N17 30 · N8 45 · N16 52 · N19 60; Buff N3 / N9 / N18 → 9 / 22 / 22; DeBuff N23 12; Reward N15 Add 30 |
| P1 | **Ba lối ra N12 / N13 / N14 → 290 / 290 / 380** (360 bị PaceSpike vì lượt kém nhất tới với 366) |
| P2 | Mồi N3 1,100 → 450 · cổng N2 1,600 → 1,200 · N11 2,200 giữ · N7 2,000 → 2,500 · N15 3,500 → 4,000 |
| P2 | Buff N4 / N6 / N12 / N9 → 200 / 200 / 200 / 300 · Reward N8 Add 900 → 250 · DeBuff N10 1,000 → 250 |
| P2 | **Tường N14 5,000 → 10,500** |
| P3 | Bomber N2 / N11 6k → 13k · mồi N5 7k → 16k · N14 8k → 18k · **cổng N7 12k → 32k** (Range 1k → 2k) |
| P3 | N9 16k → 40k · N19 25k → 45k · N17 15k → 45k · chắn Boss N22 50k → 60k (Range 2k → 3k) |
| P3 | Buff N3 3k · N12 3k · N15 4k · N21 15k → 6k · N20 12k → 6k · **BuffRV N6 8k → 9k** · Ambush N16 6k → 4k · DeBuff N4 2,5k giữ |
| P3 | **Boss N23 155k → 262k** |

## 3. Kết quả (Check trên asset, khớp bản nháp)

- Baseline thắng 100%. Relic 3 / Relic 4 thắng **80% / 72%** (thấp nhất tới giờ; thua "Kẹt" chủ yếu ở P3).
- Power cuối phase: **1,0k / 22,8k / 546k**. Power ra khỏi P1 dao động **0,58–1,3k** (hạ một lối ra rồi đi luôn).
- Validate không vi phạm. ĐIỂM: CHƯA — số hướng (P3 4 so với 3; hướng nhờ relic 10).
- Bài học: mồi P2 phải < Power ra P1 **thấp nhất** (581). Bản 600 → baseline kẹt 6% ở đầu P2 → hạ 450.
- Lượt chạy kém nhất tới: tường P2 10,626 · Boss P3 264k.
- Đã xoá `ZZ_LevelCheck.cs`, recompile 0 lỗi CS.

## 4. Tiếp theo

- Level 75, 80 (map 80 đã bị GD sửa trong `95b338df` → Dump lại).
- Nếu muốn kéo Relic 4 lên: hạ cổng N7 hoặc nhánh N17 / N19 ở P3.
