# Level Power Balancer — Summary 25 (2026-10-22, dựng P1 + cửa P2 + sửa P3 + cân Level 40)

Đọc **25 → 24 → 23 → 17**. Nhánh `relic-system`. Chưa commit (user tự commit). Bản sao lưu nằm trong scratchpad của phiên:
- `bak40/`: bản copy P3 của GD, cùng config và graph P2/P3.
- `bak40b/`: 3 config trước khi cân.

## 1. Hiện trạng trước khi sửa

- **Chưa có P1.** Level 40 thường (Boss 1500 ở Node_20, enemyTheme 1) không bị GD đụng.
- **P2:**
  - Graph trỏ thẳng `Map_Level79`. Prefab này chưa bị sửa, và Level 79 cùng 79 TJ đang dùng chung nó.
  - Là màn Boss (Boss 14000 ở Node_18) nhưng **không có cửa phase**.
  - Spawn Node_19 (Armor_II) không có trên map.
- **P3:**
  - Graph trỏ `Map_Level82`, nhưng **thiết kế thật nằm trong bản copy `Map_Level_40_P3.prefab`** (không asset nào dùng). Bản copy có thêm Node_24 và Node_25, khớp graph 24/34; còn `Map_Level82` chỉ khớp 19/34.
  - `levelType` để Normal, không có đích.
  - Node_25 là `Enemy_Goblin_Weakened Boss`, nhưng thực ra là **enemy thường**, không phải `BossEntityDataSO`.

## 2. Đã làm (user duyệt)

1. **Tạo P1** (script tạm `ZZ_Make40`):
   - `Level_40_P1` và `MapGraph_Layout_40_P1`. Xoá node thừa Node_24–34.
   - `Map_Level_40_P1.prefab` là Variant của `Map_Level40`.
   - Thêm **Node_24 = cửa `Door_PhaseExit_Theme1`** sau Boss Node_20. Toạ độ: Node_24 (−10.61, 3.85), Node_20 (−6.19, −0.21).
   - `nextPhases` = P2, P3.
2. **P2:**
   - `Map_Level_40_P2.prefab` (mới) là Variant của `Map_Level79`.
   - Xoá spawn thừa Node_19.
   - Thêm **Node_19 = cửa Theme1** sau Boss Node_18 (−38.46, 1.81 → −44.10, −0.23), kèm link.
3. **P3:**
   - `Map_Level_40_P3.prefab` thành Variant của `Map_Level82`, mang thiết kế GD. Giữ GUID, Verify hai chiều 0 khác biệt.
   - Trỏ graph sang prefab này. Đổi `levelType` sang **Boss**. Xoá node thừa Node_26–34.
   - **Đổi chỗ Boss** để chỉ Node_25 là đích, đúng lựa chọn "Boss cuối = Node_25" của user:
     - Node_25 nhận `MiniBoss_Goblin_3` (Boss SO cũ của Node_10).
     - Node_10 thành `Enemy_Goblin_2`.
4. Đã `Repoint` cả 3 graph.
5. **Cân tay** (P1 Easy · P2 Normal · P3 Hard, Start Power 10):

   | Phase | Thay đổi chính |
   |---|---|
   | P1 | Enemy 40–500, Range Node_9 bắn 8, Ambush 60, Reward Node_19 Add 250 |
   | P1 | **MultiplierRV ×2 Node_6 / Node_23 → BuffRV 150 / 400** |
   | P1 | Boss Node_20: 1,500 → 900 (64%) |
   | P2 | Enemy mở đầu 1,100 / 1,200; enemy khác 1,500–2,800; Node_15 (bắt buộc) 4,500 |
   | P2 | **Multiplier ×2 Node_4 / Node_17 → Buff 800 / 2,000**; Reward Node_13 Add 1,000 |
   | P2 | Boss Node_18: 14,000 → 23,000 (80%) |
   | P3 | Bomber mở đầu Node_2 / Node_11 = 24,000 (> mốc P2, net 0); enemy 20k–30k |
   | P3 | Range Node_7 bắn 1,500; Buff / BuffRV 4k; DeBuff 8k; Reward Add 6k |
   | P3 | **Boss Node_25: 218,000 (89%)** |

**Kết quả (Check trên asset):**
- Baseline thắng 100%. Relic 3 thắng 87%, Relic 4 thắng 81%.
- Power cuối phase: **2,2k / 51k / 457k**.
- Validate không vi phạm.
- Level 40 thường và Level 79 không đổi, thắng 100%.
- Test EditMode **422/422**.

**Còn lệch:**
- P2 có 6 hướng (Normal cần tối đa 5), P3 có 6 hướng (Hard cần 3).
- Hướng nhờ relic = 7, tối đa 6.
- Cảnh báo RV P3 Node_6 / Node_21 do tới muộn.

## 3. Việc còn mở

- **User nên mở `Map_Level_40_P1`, `Map_Level_40_P2` để kiểm vị trí 2 cửa mới, và xem P3 Node_25** (giờ là MiniBoss_Goblin_3).
- Addressables cho `Map_Level_40_P1/P2/P3`.
- Khi commit nhớ add file mới: `Level_40_P1`, `MapGraph_Layout_40_P1`, `Map_Level_40_P1.prefab`, `Map_Level_40_P2.prefab` kèm `.meta`.
