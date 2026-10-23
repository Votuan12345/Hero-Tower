# Level Power Balancer — Summary 11 (2026-10-21, cân tay Level_65)

Đọc theo thứ tự **11 → 10 → 9**. Nhánh `relic-system`. Chưa commit gì (user tự commit).

## 1. Cách làm mới theo yêu cầu user

User muốn mình **tự tính số** thay vì để tool Suggest, vì tool hay lệch. Yêu cầu cụ thể:
- Phase 1 để số nhỏ, các phase sau tăng dần.
- Phase cuối chỉ ở mức vài trăm nghìn, không lên hàng triệu.
- Cân cả trap (DeBuff bom, Bomber, Range), item, Reward Room và item ads (RV).

Script chỉ dùng để Check / Apply. Khi map thiếu dữ liệu thì **báo user tự sửa**, không vá tạm (xem memory `map-data-issues-ask-user`).

## 2. Level_65 (root `MultiPhase Map/Phase 1/Levels/Level_65_P1.asset`)

Cấu hình: P1 SaveTheGirl/Easy · P2 Boss/Normal · P3 Boss/Hard · Start Power 50.

**Lỗi map lúc đầu (user đã tự sửa):**
- MapGraph 65 P1/P2/P3 trỏ tới prefab gốc thay vì `Map_Level65_pN Variant`.
- Cửa phase (P1 Node_12, P2 Node_15) chưa được nối link.
- Spawn thừa P2 Node_16 (Bow) đã được xoá theo yêu cầu user; P2 tối đa 15 node. Các node graph thừa của P1 (13–24) và P3 (17–25) bị tool bỏ qua.

**Cơ chế cần nhớ khi tính số:**
- Giết enemy: Power += Power của enemy.
- Bomber: giết xong thì nổ, trừ đúng bằng Power của nó, nên net bằng 0.
- Range Enemy: mỗi bước đi trong bán kính (số hop) khi nó còn sống thì bị trừ `rangeAttackDamageOverride`.

**Số đã ghi:**

| Phase | Node | Cũ → Mới |
|---|---|---|
| P1 | Buff N2 / N5 | 50 → 30 / 200 → 60 |
| P1 | Enemy N3 / N4 / N6 / N7 / N9 | 50 → 40 / 100 → 70 / 300 → 150 / 700 → 240 / 1,500 → 500 |
| P1 | Boss N10 (kèm công chúa) | 3,100 → 850 (63%) |
| P1 | BuffRV N11 | 500 → 800 |
| P1 | Reward N8 (+200) | giữ nguyên |
| P2 | Buff N2 / DeBuff-bom N3 | 200 → 600 / 100 → 400 |
| P2 | Bomber N10 / N9 / Bomber N8 | 150 → 1,200 / 200 → 1,400 / 300 → 2,200 |
| P2 | Enemy N12 / N7 / N6 | 500 → 2,600 / 600 → 2,400 / 500 → 3,000 |
| P2 | Boss N11 | 1,399 → 5,500 (81%) |
| P2 | BuffRV N4 | 500 → 2,000 |
| P2 | Reward N5 (Coin 200 + ×2, sau Lever/Door) | giữ nguyên |
| P3 | Enemy N2 / N3 | 10 → 6,000 / 20 → 9,000 |
| P3 | Range N4 | 30 → 14,000, sát thương 5 → 1,000 |
| P3 | Buff N6 / N7 / N14 | 20 → 5,000 / 20 → 5,000 / 20 → 6,000 |
| P3 | Enemy N8 / N15 | 30 → 20,000 / 80 → 20,000 |
| P3 | DeBuff-bom N16 | 50 → 12,000 |
| P3 | Enemy N10 / N11 | 120 → 40,000 / 250 → 65,000 |
| P3 | Boss N12 | 500 → 165,000 (88%) |
| P3 | RV N5 | Multiplier ×2 → **Buff (Add) 20,000** (itemTypeOverride = Buff) |

**Kết quả (Check trên asset):**
- Baseline thắng 100%. Relic 3 / Relic 4 thắng 89%.
- Power cuối phase trung bình: 2,1k / 17k / 353k.
- Validate không vi phạm. Hướng nhờ relic: 4 (mục tiêu 2–6).

**Còn lệch:**
- Hướng chính: P1 có 1 hướng (map gần như tuyến thẳng), P3 có 1 hướng (Hard cần 3). Cả hai do cấu trúc map.
- RV P3 Node_5 vẫn bị cảnh báo vì lượt tới muộn (khoảng 115k), tỉ lệ từ 10.8 giảm còn 3.45. Đây là do cấu trúc map. GD chấp nhận việc P1/P3 ít hướng.

## 3. Script `docs/superpowers/scripts/ZZ_LevelCheck.cs`

- Thêm edit `p:Node_x!rng=V`: đặt sát thương Range Enemy. Dạng này dùng được trong Check và ghi vào asset qua `ApplyRooms`.
- Dump in thêm cờ `ranged` / `bomb` / `weapon` cho từng entity.
- `ev.sh` để gọi eval: tạo trong scratchpad, mẫu lệnh xem trong Summary 9 §5.
