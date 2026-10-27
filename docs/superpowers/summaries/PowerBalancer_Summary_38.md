# Level Power Balancer — Summary 38 (2026-10-27, Level 45: bậc thang P2/P3 + luật BuffRV)

Đọc **38 → 37 → 36**. Nhánh `relic-system`. Chưa commit (user tự commit). Sao lưu 3 config trước khi ghi: scratchpad phiên `af3c4ece…/scratchpad/bak45/`.

## 1. Luật BuffRV (user chốt trong chat này)

- BuffRV (xem ads) phải **cao hơn Buff / Reward thường một chút**, không thấp hơn và cũng không vượt quá xa.
- Ví dụ của user: Buff thường 300 thì RV khoảng **400–500** (~1,2–1,6 lần).
- Level 45: bản nháp P2 có BuffRV 800 so với Buff thường lớn nhất 500, user chê "khá lớn" → ghi **600**. P3 9k → **7k** (Buff thường 5k).
- Baseline không dùng RV, nên đổi RV không làm thay đổi kết quả baseline.

## 2. Hiện trạng trước khi cân

- Số cũ (Summary 26): 736 / 14k / 192k. Start Power 2.
- **P1** (SaveTheGirl): Power ra ~840, đã trong mục tiêu → không nén.
- **P2** (Normal, tường N14 trước EndRoom N7): hai lối từ điểm xuất phát — N2 Buff → N3 Ambush → N4, hoặc N15 BuffRV → N16 Ambush → N6 / N11. Buff N5 = 2,000 cao bất thường.
- **P3** (SaveTheGirl): chuỗi thẳng N3 → N4 → N6 → N7, rồi rẽ N9 / N8 → N12 → N13 tới Boss N11; nhánh RV N5 → tp → N15 → N14 → N10 → N9.

## 3. Số đã ghi

| Phase | Thay đổi |
|---|---|
| P1 | BuffRV N4 120 → 250 · **Boss N11 270 → 340** |
| P2 | Buff N2 150 → 100 · **Buff N5 2,000 → 500** · BuffRV N8 / N15 250 / 120 → **600 / 600** |
| P2 | Enemy N9 900 → 1,200 · N6 1,200 → 1,500 · N12 1,400 → 2,500 · N10 2,500 → 4,000 · **tường N14 4,500 → 10,000** |
| P2 | Giữ: mồi N4 500 / N13 550, Buff N11 150, Ambush N3 200 / N16 150, Range N12 40 |
| P3 | Buff N10 / N12 4k → 5k (N2 giữ 3k) · BuffRV N5 8k → **7k** |
| P3 | Enemy N3 6k → 15k · N4 8k → 30k · N6 10k → 40k · N7 12k → 60k · N9 15k → 50k · N13 16k → 50k · N14 11k → 25k |
| P3 | **Boss N11 90k → 265k** |

## 4. Kết quả (Check trên asset, khớp bản nháp)

- **ĐIỂM: ĐẠT.** Hướng chính 3 / 3 / 3, hướng nhờ relic 6.
- Baseline thắng 100%. Relic 3 / Relic 4 thắng **78% / 79%** — hơi dưới 80%. Đã thử nới tường P2 (9,5k) và chuỗi P3 (N7 55k, N13 46k), không cải thiện → do relic, giữ nguyên.
- Power cuối phase: **843 / 21,7k / 566k**.
- Validate không vi phạm.
- Lượt chạy kém nhất tới: Boss P1 358 · tường P2 10,008 · Boss P3 273k.
- Cảnh báo chấp nhận: PaceDrop P2 N6, RV P3 N5, DominantRoute 67–76%.
- Đã xoá `ZZ_LevelCheck.cs`, recompile 0 lỗi CS.

## 5. Tiếp theo

- User sẽ chơi thử Level 45.
- Level 50 → 80. Map 55, 60, 65, 70, 80 đã bị GD sửa trong `95b338df` → Dump lại, không tin số Summary cũ.
