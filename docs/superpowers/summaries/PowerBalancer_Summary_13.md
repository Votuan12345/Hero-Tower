# Level Power Balancer — Summary 13 (2026-10-21, cân tay Level_75)

Đọc theo thứ tự **13 → 12 → 11**. Nhánh `relic-system`. Chưa commit gì (user tự commit).

## 1. Level_75 (root `MultiPhase Map/Phase 1/Levels/Level_75_P1.asset`)

Cấu hình: P1 Boss/Easy · P2 Boss/Normal · P3 SaveTheGirl/Hard · Start Power 500.

**Lỗi map lúc đầu (user đã sửa):**
- `nextPhases` của P1 trống.
- Cửa P2 Node_17 không có trên Map Controller.

**Mình đã làm thêm:**
- Xoá node thừa: P2 Node_18–34, P3 Node_20–34.
- Lỗi của mình: P3 prefab vẫn còn object Node_20 (rỗng), nên mình phải trả Node_20 lại vào graph. **Nếu Node_20 không dùng thì user xoá trong prefab P3 rồi lưu lại graph.**

**Lever ở P2 dùng cho Fog** (lever1 mở fog1: Node_4–7 và Node_15; lever2 mở fog2: Node_9–14).

**Rút kinh nghiệm:** ở map có nhiều nhánh và vòng, người chơi mô phỏng thường dọn hết node trước Boss. Vì vậy:
- Power lúc tới Boss ≈ Power lúc vào phase + tổng enemy + Buff − DeBuff/Ambush.
- Tính số theo **tổng của cả phase**, không theo từng tuyến đi.
- Boss khoảng 55% (Easy) / 80–88% (Normal) / 87–91% (Hard) của tổng đó.

**Đổi chế độ (Multiply → Add, user đã duyệt nguyên tắc này):**
- Reward P1 Node_6: ×2 → +300.
- Reward P3 Node_6: ×2 → +10,000.
- RV P3 Node_18: Multiplier ×2 → BuffRV +15,000.

**Số đã ghi:**

| Phase | Nội dung |
|---|---|
| P1 | Enemy 200 → 600 (N3, N11 = 200; N5 = 250; N7 = 300; N10 = 250; N12 = 350; N13 = 450; N14 = 500; N9 = 400; N15 = 250; N18 = 400; N17 = 600) |
| P1 | Buff N2 / N21 / N20 / N16 = 150 / 100 / 200 / 200; DeBuff-bom N4 = 100; BuffRV N8 = 1,200 |
| P1 | **Boss N19: 20,000 → 3,000 (56%)** |
| P2 | Enemy N2 (mở đầu) / N6 / N10 / N12 = 3,500 / 4,500 / 3,500 / 5,000 |
| P2 | Buff N4 / N9 = 1,500 / 1,200; DeBuff-bom N5 = 1,200; Ambush N11 = 2,000 |
| P2 | **Boss N16: 44 → 19,000 (88%)** |
| P3 | Buff N14 / N9 = 5,000 / 6,000 |
| P3 | Enemy N13 = 20,000; Bomber N15 = 20,000; Bomber N3 = 25,000 |
| P3 | Enemy N2 / N4 / N16 / N10 = 21,000 / 22,000 / 20,000 / 22,000; Enemy N7 = 26,000 |
| P3 | Range N5 = 26,000 (sát thương 3,000) |
| P3 | **Boss N8 (kèm công chúa): 1,300 → 190,000 (91%)** |

**Kết quả (Check trên asset):**
- Baseline thắng 100%. Relic 3 / Relic 4 thắng 82% / 81%.
- Power cuối phase trung bình: 8,1k / 43k / 397k.
- Validate không vi phạm. Hướng nhờ relic: 7 (tối đa 6).

**Còn lệch:**
- Hướng chính: P2 có 2 (map chỉ có 2 nhánh Lever), P3 có 5 (Hard cần 3).
- Cảnh báo RV P3 N18 có tỉ lệ 4.07 (trước đó 1406).
- DominantRoute P1: một hướng chiếm 72%.

## 2. Script

- `ZZ_LevelCheck.cs` thêm edit `p:Node_x!rwmK=M`: đổi powerMode của reward thứ K (0 = None, 1 = Add, 2 = Multiply). Dạng này dùng được trong Check và ghi vào asset qua `ApplyRooms`.
- Dump in thêm thông tin `fogN` / `P` (permanent) cho từng node.
- `docs/superpowers/scripts/rmnodes.py`: xoá node thừa. **Trước khi xoá phải kiểm tra prefab** còn object node đó không; nếu còn thì tool báo lỗi "node của Map Controller không có trong graph".
