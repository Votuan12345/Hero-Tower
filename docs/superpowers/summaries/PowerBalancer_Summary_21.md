# Level Power Balancer — Summary 21 (2026-10-22, tách + cân Level 20)

Đọc **21 → 20 → 19 → 17**. Nhánh `relic-system`. Chưa commit (user tự commit). Bản sao lưu nằm trong scratchpad của phiên: `bak20/` (trước khi tách), `bak20b/` (trước khi sửa map), `bak20c/` (trước khi cân).

## 1. Hiện trạng trước khi sửa

- **Level 20 thường bị ghi đè bằng bản P1** qua 2 commit của GD: `e073a6f5` (16/10) và `04425a1d` (19/10).
  - `Level_20.asset`: một entity đổi thành PhaseDoor.
  - `MapGraph_Layout_20`: dời node và trỏ sang `Map_Level_20_P1.prefab`.
- `Map_Level_20_P1.prefab` là bản copy rời của `Map_Level20` (83k dòng). `Map_Level20` gốc không bị đụng.
- `Map_Level_20_P2.prefab` là bản copy rời của `Map_Level58` (53k dòng).
- Graph P3 trỏ thẳng `Map_Level84`. Prefab này còn là gốc của `Map_Level20_TJ  Variant` và được Level 84 dùng. Chưa ai sửa nó.

## 2. Đã làm

1. **Tạo P1:** `Phase 1/Levels/Level_20_P1.asset` và `Phase 1/MapGraphs/MapGraph_Layout_20_P1.asset` copy từ bản GD. `nextPhases` = P2, P3 (Theme 2).
2. **Khôi phục Level 20 thường:** `Level_20.asset` và `MapGraph_Layout_20` về `15011927`, trùng bản `e073a6f5^`. Graph trỏ lại `Map_Level20`.
3. **Prefab Variant** (`Prefabs/MultiPhase_Map/`):

   | Prefab | Gốc | Ghi chú |
   |---|---|---|
   | `Map_Level_20_P1.prefab` | `Map_Level20` | Giữ GUID |
   | `Map_Level_20_P2.prefab` | `Map_Level58` | Giữ GUID |
   | `Map_Level_20_P3.prefab` (mới) | `Map_Level84` | Không override, để GD sửa P3 mà không đụng Level 84 / 20 TJ |

   - `Verify`: 0 khác biệt.
   - `Repoint` cả 3 graph.
4. **Sửa map (user duyệt):**
   - `Level_20_P3` đổi `levelType` từ Normal sang **Boss** (Boss ở Node_8).
   - Xoá node thừa: P1 Node_22–24, P3 Node_29–34. P2 không có node thừa.
   - Xoá entry sót **Node_8 trong neighbor của Node_16** ở graph P1. Hai node này không có cạnh nối và cách xa nhau trên map.
   - Level 20 thường vẫn còn entry sót này từ trước. Mình không sửa vì user muốn giữ nguyên Level 20 thường.
5. **Cân tay (P1 Easy · P2 Normal · P3 Hard, Start Power 100):**
   - **P1:**
     - Enemy 60 → 320, Range Node_6 bắn 20.
     - Buff 60–150, Reward Add 80, DeBuff 60 / 100.
     - **MultiplierRV ×2 Node_18 → BuffRV +400** (người chơi tới lúc Power khoảng 2,8k).
     - Boss Node_17: 999 → 1,150.
   - **P2:**
     - Enemy mở đầu 1,600 / 1,700 / 1,800, các enemy giữa 2,000–2,800.
     - **Enemy chắn EndRoom Node_17 / Node_20 = 7,000.**
     - Buff 600–800, DeBuff 500 / 600 / 1,000.
     - Reward Node_6: ×2 → **Add 1,200**.
     - Ambush Node_21: 50 → 1,500.
   - **P3:**
     - Enemy 12k → 30k, Range Node_11 / Node_20 bắn 1,000, Bomber Node_15 22k.
     - Buff 5–6k, BuffRV 6k / 6k / 8k / 8k, DeBuff 5–8k, Reward Node_17 Add 6k.
     - Boss Node_8: 2,050 → 195,000 (89%).

**Kết quả (Check trên asset):**
- Baseline thắng 100%. Relic 3 thắng 87%, Relic 4 thắng 81%.
- Power cuối phase trung bình: **2,7k / 31k / 415k**.
- Level 20 thường và Level 20 TJ đọc tốt, thắng 100%. Validate báo vài lỗi nhịp; đây là số cũ của bản gốc.

**Còn lệch:**
- **4 vi phạm nhịp ở P1** (Node_16 / 10 / 7 / 20). Đây là do cách tool tính, không phải lỗi số:
  - Boss Node_17 nằm cạnh Node_1, nên `Predecessors` (BFS theo khoảng cách) coi Boss là "enemy liền trước" của Node_16.
  - Vì vậy sàn nhịp của Node_16 bằng 0.8 × Boss, rồi kéo theo Node_7 / Node_10 / Node_20.
  - Nhưng đánh Boss là kết thúc phase, nên thực tế không có đường nào đi từ Boss sang Node_16.
  - Hướng sửa tool: bỏ node goal (Boss của level Boss) khỏi `Predecessors`. Chưa làm, đang chờ user duyệt.
- P1 Boss 89% vì nằm cạnh điểm xuất phát: người chơi đủ Power là đánh ngay. P1 cũng chỉ có 1 hướng chính.
- P3 có 5 hướng (Hard cần 3). Cảnh báo RV P3 là do lượt tới muộn.

## 3. Sửa tool (user duyệt, cùng ngày)

- `BalanceProgression.Predecessors` giờ **bỏ node đích** (`IsGoal`: Boss ở level Boss, EndRoom, Princess), vì đánh đích là hết phase, không đi tiếp được. Chỗ gọi duy nhất là luật nhịp trong `BalanceProgressionConstrain`, dùng cho cả Validate và Suggest.
- Thêm test `BalanceProgressionGraphTests.Predecessors_SkipsGoalNextToStart`. Chạy trước khi sửa code thì fail, trả `a, g`.
- Suite (`unity command run_tests --mode EditMode --detach` + `job status --format json`):
  - **EditMode 422/422**, PowerBalancer 235/235.
  - `unity test` không chạy được khi Editor đang mở. Phải dùng `run_tests` qua Editor.
- Check lại:
  - **Level 20:** 2 vi phạm giả biến mất. 2 vi phạm thật còn lại đã sửa: P1 Node_10 250 → 260 (≥ 0.8 × Node_16) và Node_20 180 → 210 (≥ 0.8 × Node_7).
  - Level 20 giờ **Validate không vi phạm**. Power cuối phase 2,7k / 31k / 415k.
  - Level 15 và Level 60 vẫn không vi phạm.

## 4. Việc còn mở

- Addressables cho `Map_Level_20_P1/P2/P3`.
- Khi commit nhớ add file mới: `Level_20_P1`, `MapGraph_Layout_20_P1`, `Map_Level_20_P3.prefab` kèm `.meta`.
