# Level Power Balancer — Summary 45 (2026-10-27, Level 80 + TỔNG KẾT đợt cân bậc thang 40–80)

Đọc **45 → 36** (cách cân §2, quy trình §2.5). Chi tiết từng level ở Summary 37–44. Nhánh `relic-system`. Chưa commit Level 55–80 (user tự commit; 35–50 đã vào `b3527c08`).

## 1. Level 80 (sao lưu: scratchpad phiên `63cd5b4c…/scratchpad/bak80/`)

- Số cũ: 3,4–4,8k / 31–33k / 372–390k. Start Power 100. Map P1 / P2 đã bị GD sửa trong `95b338df`.
- **P1** (Normal): EndRoom N30 chỉ qua N19 (cạnh hub N18) hoặc N26 (sau N23 → N24) → **hai lối ra**.
  - **Nhân 0.25, Start Power 100 → 25** (set `playerStartPower` bằng eval). Enemy 10–100, Buff 8–38, Reward N20 Add 50, DeBuff 15 / 25, Ambush N13 10.
  - **BuffRV N27 / N31 400 → 75** (1,5× Reward 50).
  - **Lối ra N19 1,400 → 300, N26 1,400 → 440.** N19 đặt 500 / 440 / 380 đều PaceSpike (người chơi đánh ngay khi vừa đủ), 380 còn làm 9% lượt kẹt ở P2.
- **P2** (Boss, mọi thứ sau cần gạt N2 trong sương mù): mồi N3 1,600 → 550 · Buff N4 / N6 / N12 → 250 / 200 / 300 · cổng N11 2,500 → 1,500 · N5 2,800 → 3,000 · N9 3,500 → 4,000 · **BuffRV N10 1,500 → 450** · **Boss N8 15,000 → 10,000**.
- **P3** (Hard, Boss N15 kèm công chúa): mồi N4 16k → 14k · Bomber N5 25k giữ · N2 / N1 / N19 → 25k / 30k / 35k · N10 / N12 → 30k / 35k · Range N1 / N10 3k → 2k · chắn Boss N13 / N21 → 45k / 50k · Buff N3 3k, N7 / N11 / N20 8k → 5k · DeBuff N9 6k → 4k · **Boss N15 185k → 253k**.
- **Kết quả (Check trên asset, khớp bản nháp):** baseline 100%, Relic 78% / 76%, Validate sạch, **936 / 20,7k / 537k**. ĐIỂM CHƯA (P3 5 hướng, hướng nhờ relic 9). Power ra P1 dao động ~580–1,4k → mồi P2 phải < 580.
- Đã xoá `ZZ_LevelCheck.cs`, recompile 0 lỗi CS.

## 2. Tổng kết đợt cân bậc thang (Level 5 → 80 đã xong hết)

| Level | Power cuối phase (P1 / P2 / P3) | Start Power P1 | Relic 3 / 4 | Summary |
|---|---|---|---|---|
| 35 | 1,2k / 25k / 592k | 10 | 83 / 83 | 35 |
| 40 | 830 / 40k / 577k | 10 | 85 / 82 | 37 |
| 45 | 843 / 21,7k / 566k | 2 | 78 / 79 | 38 |
| 50 | 994 / 40k / 547k | **50 → 5** | 79 / 74 | 39 |
| 55 | 1,35k / 26k / 553k | 100 | 87 / 87 | 40 |
| 60 | 1,16k / 30k / 559k | 10 | 82 / 79 | 41 |
| 65 | 1,17k / 20k / 552k | **50 → 25** | 77 / 77 | 42 |
| 70 | 1,0k / 22,8k / 546k | **100 → 15** | 80 / 72 | 43 |
| 75 | 1,15k / 18k / 497k | **500 → 60** | 79 / 75 | 44 |
| 80 | 936 / 20,7k / 537k | **100 → 25** | 78 / 76 | 45 |

Tất cả: baseline thắng 100%, Validate không vi phạm.

## 3. Bài học thêm trong chat này (bổ sung Summary 36 §2)

- **Luật BuffRV (user chốt):** BuffRV chỉ cao hơn Buff / Reward thường cùng phase **một chút**, ~1,2–1,6 lần (ví dụ thường 300 → RV 400–500). Ưu tiên luật này hơn cảnh báo RV "nghiền enemy".
- **P1 có tường / lối ra trước EndRoom:** đặt tường ≈ 80% Power tới, nếu không lượt kém nhất ra P1 quá yếu và kẹt ở P2. Nhưng tường cạnh hub thường bị PaceSpike (người chơi đánh ngay khi vừa đủ) → phải hạ, và **mồi P2 phải < Power ra P1 thấp nhất**.
- **Start Power lớn (50–500):** nhân cả map kể cả Start Power (×0.1–0.5), user đã duyệt cho 50 / 65 / 70 / 75 / 80. Tool không ghi Start Power → set `playerStartPower` bằng eval.
- **Reward Multiply** đổi sang Add bằng `p:Node_x!rwmK=1;p:Node_x!rwK=V` (RewardRoomPowerMode: None 0 / Add 1 / Multiply 2).
- **Relic 72–80%** ở hầu hết level cân kiểu bậc thang: thua "Kẹt" rải ở P2 / P3, nới cổng chỉ tăng ~2%. Có vẻ là đặc điểm của cách cân chặt, không phải lỗi số.
- **ĐIỂM CHƯA** chủ yếu vì số hướng (map gần như thẳng hoặc nhiều nhánh) — lệch do cấu trúc map, không sửa được bằng số.

## 4. Việc còn mở

1. **Commit Level 55–80** (user tự commit) + Summary 37–45.
2. **Chơi thử trong game** các level đã cân (user đang thử dần).
3. Có thể sửa luật tool cho hợp kiểu bậc thang (Summary 36 §3.5): mốc phase sau theo Power ra phase trước; tắt PaceDrop với mồi; Apply ghi Start Power; PaceSpike không áp cho tường / lối ra cạnh hub.
4. Node graph thừa không có trên Map Controller (Level 60 P2 / P3, 65 P1 / P3) — user tự dọn nếu muốn.
