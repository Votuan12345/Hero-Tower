# Level Power Balancer — Summary 10 (2026-10-20, cân Level_60)

Đọc **10 → 9 → 8**. Nhánh `relic-system`. Chưa commit (user tự commit). Asset Level_60 vốn chưa commit/chưa track (P1 + MapGraph P1 là `??`), bản sao lưu trước khi ghi nằm trong scratchpad của phiên, không có trong repo.

## 1. Level_60 (root `MultiPhase Map/Phase 1/Levels/Level_60_P1.asset`, P1 Normal/Easy · P2 Boss/Normal · P3 SaveTheGirl/Hard)

**Lỗi dữ liệu (GD phải sửa map):** `MapGraph_Layout_60_P2`: **Node_16 (PhaseDoor) không có neighbor** → không lượt nào ra khỏi P2 (ban đầu thắng 0%, "Kẹt"). Mình cân P3 với link tạm **Node_10 (Boss) ↔ Node_16** chỉ trong bộ nhớ (`ExtraLinks`), asset map không đổi. GD cần nối Node_16 thật (khả năng sau Boss Node_10); nối chỗ khác thì phải Check lại.

**Phát hiện thêm:** `powerOverride` đặt trên Reward Room / Ambush (vd P3 Node_8 = 2050, P1 Node_28 = 50) **bị runtime và tool bỏ qua** — sức Ambush lấy từ `rewardRoomAmbushPowerOverride` (khi bật override) hoặc từ RewardRoomDataSO. Mình ghi qua override của từng spawn (copy nội dung SO gốc), không sửa SO dùng chung.

**Số đã ghi:**

| Phase | Node | Cũ → Mới |
|---|---|---|
| P1 | Node_2 / Node_4 Enemy | 9 → 8 / 10 → 11 (sửa luật nhịp) |
| P1 | Buff Node_6 / 18 / 21 | 50 → 260 / 50 → 20 / 74 → 480 |
| P1 | DeBuff Node_7 / 19 | 25 → 160 / 100 → 260 |
| P1 | BuffRV Node_20 | 200 → 780 |
| P1 | Reward Node_28 (Item Add) | 50 → 300 |
| P2 | Enemy mở đầu Node_6 / Node_3 | 5 → 1,100 / 7 → 1,200 |
| P2 | Enemy Node_15 / 8 / 13 / 9 | 20 → 5,400 / 25 → 4,500 / 45 → 11,000 / 50 → 9,800 |
| P2 | Boss Node_10 | 5,000 → 30,000 (78%) |
| P2 | Buff Node_4 / 5 / 11, DeBuff Node_12 | 10 → 2,300 / 50 → 1,900 / 30 → 2,200, 10 → 4,200 |
| P2 | Reward Node_7 (Item Add) / Ambush Node_2 | 20 → 800 / 2 → 900 |
| P2 | MultiplierRV Node_14 | giữ ×2 |
| P3 | Enemy Node_2 / 4 / 5 / 6 | 10 → 31,000 / 30 → 36,000 / 200 → 50,000 / 50 → 71,000 |
| P3 | Enemy Node_10 / 11 / 13 / 16 | 100 → 140,000 / 150 → 200,000 / 150 → 250,000 / 300 → 170,000 |
| P3 | Enemy Node_19 / 21 | 300 → 360,000 / 1,000 → 400,000 |
| P3 | Boss Node_22 | 3,000 → 1,100,000 (91%) |
| P3 | Buff Node_3 / 15 / 20, DeBuff Node_12 | 20 → 17,000 / 200 → 60,000 / 100 → 150,000, 50 → 200,000 |
| P3 | BuffRV Node_9 / 18 | 200 → 200,000 / 300 → 380,000 |
| P3 | Ambush Node_8 / Reward Node_17 (Item Add) | 50 → 15,000 / 200 → 20,000 |

**Kết quả (Check trên asset, có link tạm):** baseline thắng 100%, Relic 3 = 93%, Relic 4 = 88%. Validate không vi phạm. Hướng chính P1 5 / P2 4 / P3 4. Hướng nhờ relic 7.

**Còn lệch:**
- P3 có 4 hướng, trong khi Hard cần 3. Hướng thứ 4 chỉ chiếm 5% (đi qua Node_20).
- Hướng nhờ relic là 7, tối đa 6. Thử hạ Node_20 xuống 60k thì kết quả tệ hơn: Boss lên 98%, relic 8.
- Cảnh báo RV ở P3 Node_9 và Node_18 (Power / enemy mạnh nhất khoảng 5). Cảnh báo này vẫn hiện kể cả khi RV chỉ là 200, nên là do cấu trúc map. Thử bật RV OP thì tool đẩy RV lên 760k và 1,1 triệu (to hơn Boss), nên không dùng.
- DominantRoute ở P1 (62%) và P2 (70%), PaceDrop ở P1 Node_13/14 (Easy). Đây là cảnh báo tuỳ ý đồ thiết kế.

**Quy mô số:** Boss P3 khoảng 1,1 triệu, do tỉ lệ item trong Config (Hard buff 25%, debuff 35%) và cơ chế giết enemy cộng thêm Power. Nếu muốn nhỏ hơn thì hạ tỉ lệ item trong Config hoặc hạ Buff P3.

**Cập nhật cùng ngày:** user Analyze trong Editor vẫn thấy 0% vì link tạm chỉ có trong script. Mình đã **nối thật Node_10 ↔ Node_16 trong `MapGraph_Layout_60_P2.asset`** (Node_16 nằm ngay cạnh Boss). Check lại không dùng link tạm: baseline thắng 100%, các số liệu khác giống hệt bên trên.

## 2. Script `docs/superpowers/scripts/ZZ_LevelCheck.cs` (bản mới)

- Thêm `Dump`: in toàn bộ entity (cả Door / PhaseDoor / Reward / Ambush / Teleport), danh sách neighbor và 3 lượt ví dụ.
- Edits thêm dạng `p:Node_x!amb=V` và `p:Node_x!rwK=V`. Dạng này **chỉ có hiệu lực với Check/Tune**. Muốn ghi vào asset phải dùng `ApplyRooms(root, edits)`; `Apply` thường bỏ qua chúng.
- Tune thêm các bước:
  - `ITEMS` hoặc `ITEMS:<phase index>`: gọi SuggestItems, có thể chỉ cho một phase.
  - `RV`: gọi SuggestRv.
  - `OP:<p:Node_x>`: bật RV OP trong bản nháp.
- `ExtraLinks = "p:A-B"`: nối link tạm khi map thiếu cửa phase.
- `powerbalancer_lc.sh` chỉ gọi Check/Tune/Apply. Dump/ApplyRooms gọi bằng `unity command eval` + `--detach` + `job wait`.

## 3. Việc còn mở

1. ~~Nối PhaseDoor Node_16~~: đã nối Node_10 ↔ Node_16. GD nên xem lại trên map prefab xem đường đi có khớp không.
2. Các mục còn mở của Summary 9 §6 vẫn giữ nguyên. Bổ sung thêm: RV OP nhân đôi quá tay trên map lăn cầu tuyết, và luật tỉ lệ RV phát hiện cả các lượt tới muộn.
