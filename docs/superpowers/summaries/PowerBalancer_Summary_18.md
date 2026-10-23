# Level Power Balancer — Summary 18 (2026-10-22, cân tay lại Level_60)

Đọc **18 → 17**. Nhánh `relic-system`. Chưa commit (user tự commit). Bản sao lưu 6 asset `*_60_P*` trước khi ghi nằm trong scratchpad của phiên (`bak60/`); bản cũ cũng có trong git (HEAD).

## 1. Level_60 (root `MultiPhase Map/Phase 1/Levels/Level_60_P1.asset`)

Cấu hình: P1 Normal/Easy · P2 Boss/Normal · P3 SaveTheGirl/Hard · Start Power 10. Map không lỗi mới.

Lý do cân lại: bản Summary 10 dùng Suggest, nên Boss P3 lên 1,1 triệu và Power cuối là 2,3 triệu. Lần này mình tự tính số theo quy tắc của Summary 17.

**Số đã ghi:**

| Phase | Node | Cũ → Mới |
|---|---|---|
| P1 | Reward Node_24 (Item ×2) | **Multiply ×2 → Add 500** (`rwm0=1`) |
| P1 | Enemy chặn cửa Node_26 (mốc) | 999 → 800 |
| P1 | Các node khác | giữ nguyên (đã nhỏ) |
| P2 | Ambush Node_2 / Reward Node_7 (Add) | 900 → 600 / 800 → 500 |
| P2 | Enemy mở đầu Node_3 / Node_6 | giữ 1,200 / 1,100 |
| P2 | Enemy Node_15 / 8 / 13 / 9 (Range) | 5,400 → 2,000 / 4,500 → 1,800 / 11,000 → 3,000 / 9,800 → 2,600 |
| P2 | Sát thương Range Node_9 | 5 → 150 |
| P2 | Buff Node_4 / 5 / 11, DeBuff Node_12 | 2,300 → 700 / 1,900 → 600 / 2,200 → 700, 4,200 → 1,200 |
| P2 | RV Node_14 | **Multiplier ×2 → Buff (Add) 1,500** (itemTypeOverride = Buff) |
| P2 | Boss Node_10 | 30,000 → 12,000 (84%) |
| P3 | Buff Node_3 / 15 / 20 | 17,000 → 6,000 / 60,000 → 12,000 / 150,000 → 15,000 |
| P3 | Enemy Node_2 (mở đầu) / Node_4 / 5 / 6 | 31,000 → 14,000 / 36,000 → 15,000 / 50,000 → 18,000 / 71,000 → 22,000 |
| P3 | Enemy Node_10 / 11 (Range) / 16 / 21 | 140,000 → 28,000 / 200,000 → 34,000 / 170,000 → 30,000 / 400,000 → 46,000 |
| P3 | Sát thương Range Node_11 | 5 → 1,500 |
| P3 | Bomber Node_13 / 19 (net 0) | 250,000 → 38,000 / 360,000 → 42,000 |
| P3 | DeBuff Node_12 / Ambush Node_8 | 200,000 → 30,000 / 15,000 → 8,000 |
| P3 | BuffRV Node_9 / 18 | 200,000 → 15,000 / 380,000 → 20,000 |
| P3 | Reward Node_17 (Add) | 20,000 → 8,000 |
| P3 | Boss Node_22 | 1,100,000 → 210,000 (88%) |

**Kết quả (Check trên asset):**
- Baseline thắng 100%. Relic 3 thắng 90%, Relic 4 thắng 86%.
- Power cuối phase trung bình: **2,6k / 26k / 447k** (trước đó 3,2k / 68k / 2,3 triệu).
- Validate không vi phạm.

**Còn lệch, đều do cấu trúc map hoặc đã chấp nhận từ trước:**
- Hướng chính P3 = 4, trong khi Hard cần 3. Hướng thứ 4 đi qua Node_20, chỉ chiếm 5%.
- Hướng nhờ relic = 7, tối đa 6.
- Cảnh báo RV:
  - P3 Node_9 / 18: do lượt tới muộn.
  - P2 Node_14: tỉ lệ 0.42, nhưng 82% enemy còn lại bị nghiền.
  - Nếu muốn RV P2 nhẹ hơn thì hạ xuống khoảng 1,000.
- DominantRoute P1 62%.
- PaceDrop P1 Node_13 / Node_14: giữ số nhỏ để hướng Node_17 → 16 → 14 vào sớm vẫn qua được.

## 2. Việc còn mở

Giữ nguyên như Summary 17 §5. Riêng mục 3 (cân lại Level 60) đã xong.
