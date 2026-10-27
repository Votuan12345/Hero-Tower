# Level Power Balancer — Summary 42 (2026-10-27, Level 65: P1 ×0.5 + bậc thang P2/P3)

Đọc **42 → 41 → 36**. Nhánh `relic-system`. Chưa commit (user tự commit). Sao lưu 3 config trước khi ghi: scratchpad phiên `63cd5b4c…/scratchpad/bak65/`.

## 1. Hiện trạng trước khi cân

- Map 65 P1 / P2 đã bị GD sửa trong `95b338df`. Số cũ: 2,19k / 11,7–17k / 353–357k. Start Power 50.
- **P1** (SaveTheGirl): đường thẳng N2 → N3 → N4 → N6 → N7 → N9 → Boss N10, nhánh cụt Buff N5 / Reward N8, BuffRV N11 800 cạnh Boss.
- **P2** (Boss): N2 Buff → N3 DeBuff → rẽ Bomber N10 (→ N6, cần gạt N13 → cửa N14 → Reward N5 **×2**) hoặc N9 (→ BuffRV N4, Bomber N8 → N7 / N12) → Boss N11.
- **P3** (Boss): N2 → N3 → rẽ N4 (Range; Buff N6 / N7, BuffRV N5, tp về N8) hoặc N8 hub → Buff N14 → N15 → DeBuff N16 → N10 → N11 → Boss N12.
- Tool báo node graph thừa không có trên Map Controller: P1 Node_13–24, P3 Node_17–25 (có từ trước, bỏ qua).

## 2. Số đã ghi (user duyệt)

| Phase | Thay đổi |
|---|---|
| P1 | **Nhân 0.5, Start Power 50 → 25** (set `playerStartPower` bằng eval): enemy N3 / N4 / N6 / N7 / N9 → 20 / 35 / 75 / 120 / 250, Buff N2 / N5 → 15 / 30, Reward N8 Add 200 → 100 |
| P1 | **BuffRV N11 800 → 150** · **Boss N10 850 → 520** |
| P2 | Buff N2 600 → 150 · DeBuff N3 400 → 100 · mồi N9 1,400 → 900 · Bomber N10 1,200 → 800 · Bomber N8 2,200 → 1,800 · N6 3,000 → 2,200 |
| P2 | **Reward N5: Multiply ×2 → Add 400** (override Reward Room, `!rwm1=1;!rw1=400`) · **BuffRV N4 2,000 → 600** |
| P2 | N7 2,400 → 2,500 · N12 2,600 → 3,200 · **Boss N11 5,500 → 9,800** |
| P3 | Mồi N2 6k → 12k · cổng N3 9k → 26k · N4 14k → 30k (Range 1k → 2k) · N8 20k → 45k |
| P3 | Buff N6 / N7 / N14 → 4k / 4k / 5k · DeBuff N16 12k → 10k · **BuffRV N5 20k → 7,5k** |
| P3 | N15 20k → 40k · N10 40k → 60k · N11 65k → 70k · **Boss N12 165k → 260k** |

## 3. Kết quả (Check trên asset, khớp bản nháp)

- Baseline thắng 100%. Relic 3 / Relic 4 thắng **77% / 77%** (thua tập trung ở P3 N2 / N11; hạ N2 14k → 12k không đổi).
- Power cuối phase: **1,17k / 20k / 552k**.
- Validate không vi phạm.
- ĐIỂM: CHƯA — map gần như thẳng (P1 1, P2 2, P3 1 hướng; hướng nhờ relic 11).
- Lượt chạy kém nhất tới: Boss P1 540 · Boss P2 10,310 · cổng P3 N3 30,110 · Boss P3 260,140.
- Đã xoá `ZZ_LevelCheck.cs`, recompile 0 lỗi CS.

## 4. Tiếp theo

- Level 70, 75, 80. Map 70, 80 đã bị GD sửa trong `95b338df` → Dump lại.
- Cú pháp mới dùng được: `p:Node_x!rwmK=1` đổi powerMode reward thứ K (`RewardRoomPowerMode`: None 0 / Add 1 / Multiply 2).
