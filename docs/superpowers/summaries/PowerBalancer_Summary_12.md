# Level Power Balancer — Summary 12 (2026-10-21, cân tay Level_70)

Đọc theo thứ tự **12 → 11 → 10**. Nhánh `relic-system`. Chưa commit gì (user tự commit). Cách làm giống Level_65 (Summary 11 §1).

## 1. Level_70 (root `MultiPhase Map/Phase 1/Levels/Level_70_P1.asset`)

Cấu hình: P1 Normal/Easy · P2 Normal/Normal · P3 Boss/Hard · Start Power 100. Độ khó từng phase đã được đặt vào EditorPrefs của tool.

**Dọn node thừa (user xác nhận P2 tối đa Node_17, P3 tối đa Node_23):**
- P2: xoá Node_18 (spawn Trap_Goblin_I_Ambush, node graph).
- P3: xoá Node_24–34 (spawn, node graph và connection liên quan).
- Script dùng để xoá: `docs/superpowers/scripts/rmnodes.py <asset> Node_a,Node_b`. Script xoá block node / nodeId / connection và các dòng neighbor tương ứng.

**Đổi loại item ở P3 (theo nguyên tắc user đã duyệt ở Level_65 — item quá mạnh thì đổi sang Add Power):**
- Node_6: MultiplierRV ×2 → BuffRV +8,000.
- Node_21: Multiplier ×2 (item thường) → Buff +15,000.
- Cách ghi: `useItemTypeOverride = 1`, `itemTypeOverride = Buff`.

**Số đã ghi:**

| Phase | Node | Cũ → Mới |
|---|---|---|
| P1 | Enemy N21 / N4 / N2 / N6 / N5 | 10 → 40 / 50 → 60 / 100 / 100 / 200 → 120 |
| P1 | Enemy N17 / N19 / N8 / N11 / N16 | 400 → 200 / 500 → 400 / 300 / 200 / 500 → 350 |
| P1 | Enemy cổng EndRoom N12 / N13 / N14 | 1,600 → 600 / 1,600 → 600 / 2,000 → 650 |
| P1 | Buff N3 / N9 / N18 | 100 → 60 / 300 → 150 / 200 → 150 |
| P1 | DeBuff-bom N23 | 100 → 80 |
| P1 | Reward N15 (Add) | 500 → 200 (Reward N7 chỉ có coin) |
| P2 | Enemy N3 (mở đầu) / N2 / N11 / N7 / N15 | 10 → 1,100 / 20 → 1,600 / 50 → 2,200 / 150 → 2,000 / 300 → 3,500 |
| P2 | Enemy mốc N14 | 400 → 5,000 |
| P2 | Buff N6 / N12 / N4 / N9 | 100 → 800 / 200 → 800 / 100 → 900 / 500 → 1,200 |
| P2 | DeBuff-bom N10 / Reward N8 (Add) | 100 → 1,000 / 200 → 900 |
| P3 | Bomber mở đầu N2 / N11 | 5 → 6,000 / 5 → 6,000 |
| P3 | Buff N3 / N12 / N15 / N20, DeBuff-bom N4 | 3,000 / 3,500 / 4,000 / 12,000, 2,500 |
| P3 | Enemy N5 / N14 / N17 / N9 / N19 | 7,000 / 8,000 / 15,000 / 16,000 / 25,000 |
| P3 | Range N7 / N22 | 12,000 (sát thương 1,000) / 50,000 (sát thương 2,000) |
| P3 | Ambush N16 | 10 → 6,000 |
| P3 | Boss N23 | 999 → 155,000 (87%) |

**Kết quả (Check trên asset):**
- Baseline thắng 100%. Relic 3 thắng 88%, Relic 4 thắng 84%.
- Power cuối phase trung bình: 2,7k / 19k / 331k.
- Validate không vi phạm.

**Còn lệch:**
- Hướng nhờ relic: 0 (mục tiêu 2–6).
- P3 có 5 hướng, Hard cần 3. Do cấu trúc map.
- Cảnh báo RV P3 Node_6 còn tỉ lệ 3.79 (trước đó 274).
- DominantRoute P2: một hướng chiếm 60%.
- Một số enemy P2/P3 chỉ 15–30% Power lúc tới, vì người chơi gặp chúng muộn.

## 2. Script

`ZZ_LevelCheck.cs` thêm edit `p:Node_x!type=N`, đổi ItemType: 0 = Buff, 1 = DeBuff, 2 = Multiplier. Dạng này dùng được trong Check và ghi vào asset qua `ApplyRooms` (ghi `useItemTypeOverride` / `itemTypeOverride`).
