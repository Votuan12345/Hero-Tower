# Level Power Balancer — Summary 20 (2026-10-22, cân tay Level_15 P1–P3)

Đọc **20 → 19 → 18 → 17**. Nhánh `relic-system`. Chưa commit (user tự commit). Bản sao lưu 3 config trước khi ghi nằm trong scratchpad của phiên (`bak15c/`).

## 1. Level_15 3 phase (root `MultiPhase Map/Phase 1/Levels/Level_15_P1.asset`)

Cấu hình: P1 Boss/Easy · P2 Normal (EndRoom)/Normal · P3 Boss/Hard · Start Power 20. Map đã sửa ở Summary 19.

**Số đã ghi:**

| Phase | Node | Cũ → Mới |
|---|---|---|
| P1 | Enemy Node_2 / 3 / 4 | 15 (giữ) / 30 → 25 (sửa lỗi tăng đột ngột ở Easy) / 40 (giữ) |
| P1 | Buff Node_8 | 100 → 120 |
| P1 | Enemy Node_9 / Node_11 | 135 → 150 / 200 → 220 |
| P1 | Boss Node_12 | 404 → 390 (66%) |
| P1 | MultiplierRV ×2 Node_6 | giữ nguyên: lấy ở đầu map lúc Power khoảng 65, nên chỉ cộng thêm khoảng 65 |
| P2 | Enemy mở đầu Node_2 | 1 → 600 |
| P2 | Enemy bắt buộc mạnh nhất Node_3 (mốc) | 2 → 1,100 |
| P2 | Enemy Node_4 / 8 / 7 | 3 → 950 / 3 → 950 / 10 → 1,050 |
| P2 | Buff Node_6 / Node_9 | 20 → 800 |
| P2 | Reward Node_11 (Add) | 10 → 600 |
| P3 | Enemy Node_2 / 3 | 10 → 3,000 / 3 → 4,000 |
| P3 | Buff Node_4 | 0 → 2,000 |
| P3 | Nhánh A — Enemy Node_5 / 7 / 8 | 3 → 5,000 / 50 → 6,000 / 2,050 → 7,000 |
| P3 | Nhánh A — Range Node_9 | 200 → 8,000, sát thương 5 → 500 |
| P3 | Nhánh A — Buff Node_11 / BuffRV Node_10 | 150 → 3,000 / 100 → 3,000 |
| P3 | Nhánh A — Reward Node_6 | **×2 → Add 4,000** (`rwm0=1`) |
| P3 | Nhánh B — Enemy Node_15 / 14 / 13 | 350 → 5,000 / 500 → 7,000 / 150 → 7,500 |
| P3 | Nhánh B — BuffRV Node_24 | 0 → 3,000 |
| P3 | Nhánh B — DeBuff-bom Node_16 | 50 → 4,000 |
| P3 | Nhánh B — Enemy Node_17 / 19 / 20 | 3 → 6,500 / 20 → 8,000 / 250 → 10,000 |
| P3 | Nhánh B — Buff Node_18 / BuffRV Node_25 | 200 → 3,000 / 500 → 4,000 |
| P3 | Enemy Node_21 | 1,000 → 10,000 |
| P3 | Range Node_22 (bắt buộc trước Boss) | 1,000 → 12,000, sát thương 5 → 800 |
| P3 | Boss Node_26 | 100 → 88,000 (91%) |

**Kết quả (Check trên asset):**
- Baseline thắng 100%. Relic 3 thắng 93%, Relic 4 thắng 94%.
- Power cuối phase trung bình: **980 / 6,7k / 186k**.
- Validate không vi phạm.

**Còn lệch, đều do cấu trúc map:**
- Hướng chính: P1 có 1 hướng (map gần như tuyến thẳng, Node_9 và Node_11 dẫn chung về Boss), P2 có 2 hướng (map chỉ có 2 nhánh).
- Hướng nhờ relic = 7, tối đa 6.
- Cảnh báo RV P3 Node_10 / 24 / 25: tỉ lệ khoảng 3.2–3.6, do lượt tới muộn. RV đã nhỏ (3–4k).
- DominantRoute ở cả 3 phase.

## 2. Việc còn mở

- Addressables cho `Map_Level_15_P1/P2/P3`.
- Khi commit nhớ add file mới: `Level_15_P1`, `MapGraph_Layout_15_P1`, `Map_Level_15_P1/P3.prefab` kèm `.meta`.
- Các mục còn lại xem Summary 17 §5.
