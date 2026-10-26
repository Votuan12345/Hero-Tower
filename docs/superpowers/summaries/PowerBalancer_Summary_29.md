# Level Power Balancer — Summary 29 (2026-10-26, Level 5: cân lại P2 + P3 theo kiểu bậc thang)

Đọc **29 → 28 → 17**. Nhánh `relic-system`. Chưa commit (user tự commit). Bản sao lưu 3 config trước khi ghi: scratchpad của phiên, thư mục `bak5/`.

## 1. Vấn đề user báo

- Qua P1, người chơi đã mạnh hơn mọi enemy P2 trừ enemy cuối. P3 cũng vậy. Chọn node nào cũng thắng, nên người chơi không phải suy nghĩ.
- Nguyên nhân là luật cũ "enemy mở đầu phase sau > mốc phase trước". Mốc này so với **Power của Boss P1 (280)**, trong khi người chơi ra khỏi P1 với **722**. Kết quả: P2 có 13 enemy 250–380 cộng một bức tường 3,500. P3 có enemy 3,8k–8k cộng Boss 60k.

## 2. Cách GD xếp số ở level thường (đọc 12 level: 5, 8, 12, 16, 20, 25, 30, 40, 50, 60, 70, 80)

- **70–100% enemy mạnh hơn Power lúc bắt đầu.** Enemy xếp thành bậc thang: vài con mồi nhỏ, sau đó tăng dần.
- Enemy mạnh nhất vào khoảng 40–100% Power lúc tới, thường quanh 80%.
- Trap nhỏ: DeBuff 10–500, Ambush 10–50, tức khoảng 5–15% Power lúc đó.
- Mồi nhỏ đứng sau enemy lớn là chuyện bình thường. Vì vậy cảnh báo **PaceDrop / "sàn nhịp" của tool bỏ qua** đối với kiểu bậc thang.

## 3. Hướng A (user chọn): bậc thang + enemy "cổng"

- Mỗi phase:
  - Vài con **mồi** nhỏ hơn Power lúc vào phase.
  - **Cổng** khoảng 75–95% Power **khi tới sớm nhất**, đặt ở ngã ba để buộc người chơi chọn ăn mồi bên nào trước.
  - **Enemy cuối / Boss** khoảng 76–85% Power khi ăn hết map, và khoảng 100% ở lượt chạy kém nhất.
- Đổi lại tổng cao hơn. User chấp nhận P2 ~32k (không ép xuống 20k được) và P3 ~520k (không ép xuống 400k được). Lý do: Power cộng dồn khi giết enemy; nếu ép tổng xuống thì enemy sâu trong map nhỏ lại, quay về tình trạng cũ.
- Độ khó phase trong EditorPrefs đã đặt lại Easy / Normal / Hard (trước đó bị lệch thành Easy, Easy, Normal).

## 4. Số đã ghi

**P2 (vào phase với 722):**

| Vai trò | Node: cũ → mới |
|---|---|
| Mồi đầu | N3 300 → 400 · N11 300 |
| Cổng 1 | N4 250 → 1,000 · N10 250 → 1,100 |
| Mồi sau cổng | N5 → 700 · N12 → 700 · N14 → 1,000 · N15 → 1,500 |
| Cổng 2 | N9 → 1,500 · N13 → 1,600 · N7 → 1,800 |
| Cổng vào đường đích | N18 → 2,400 · N16 → 3,000 |
| Enemy cuối | N17 3,500 → **14,000** |
| RV | N22 300 → 500 · N20 600 → 800 · N23 600 → 800 |

**P3 (vào phase với khoảng 28–32k):**

| Vai trò | Node: cũ → mới |
|---|---|
| Mồi đầu | N3 3,800 → 15,000 · N8 3,800 → 16,000 |
| Cổng 1 | N4 → 35,000 · N7 → 35,000 |
| Mồi | N9 / N13 / N21 / N23 → 10,000 · N19 → 14,000 · N18 → 16,000 · N14 → 18,000 |
| Enemy chắn Boss | N12 8,000 → 55,000 |
| Boss | N20 60,000 → **250,000** |
| Buff | N2 → 2,000 · N10 → 4,000 · N15 → 4,000 · N16 → 3,000 |
| Reward / RV | Reward N5 (Add) 1,500 → 6,000 · RV N6, N22 3,000 → 6,000 |
| Ambush | N11 2,000 → 8,000 |

P1 giữ nguyên.

## 5. Kết quả (Check trên asset)

- Baseline thắng 100%. Relic 3 / Relic 4 thắng 84% / 79%.
- Power cuối phase: **722 / 31,9k / 522k**.
- Lượt chạy kém nhất tới enemy cuối P2 với 14,022 và tới Boss P3 với 250,122, tức chỉ vừa đủ: bỏ sót nhiều nhánh là thua.
- Validate chỉ còn PaceDrop ở các mồi (chấp nhận theo §2), cùng cảnh báo RV do người chơi tới muộn (do cấu trúc map).
- Đã xoá `ZZ_LevelCheck.cs`, recompile sạch.

## 6. Việc còn mở

- Nếu user thấy Level 5 chơi hợp, áp dụng cùng kiểu cho các level 3 phase khác. Các level đó cũng đang bị phẳng như Level 5 cũ, do cùng luật mốc. Khi đó cần chấp nhận Power cuối P3 khoảng 500k.
- Có thể đổi vài Buff ở P2 sang DeBuff nhỏ để có trap (P2 chưa có trap). User chưa quyết.
- Nên sửa luật tool: mốc của phase sau nên lấy Power người chơi ra khỏi phase, và tắt PaceDrop với mồi. Chưa làm.
