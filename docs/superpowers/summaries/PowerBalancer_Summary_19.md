# Level Power Balancer — Summary 19 (2026-10-22, tách Level 15 + prefab Variant)

Đọc **19 → 18 → 17**. Nhánh `relic-system`. Chưa commit (user tự commit). Bản sao lưu trước khi sửa nằm trong scratchpad của phiên (`bak15/`); bản cũ cũng có trong git (HEAD).

## 1. Hiện trạng trước khi sửa

Commit `e073a6f5` (GD, 16/10) gặp đúng lỗi của Level 10:
- **Level 15 thường bị ghi đè bằng bản P1:**
  - `Level_15.asset`: Node_13 (3 enemy) đổi thành PhaseDoor, `nextPhases` để trống.
  - `MapGraph_Layout_15`: dời gần hết node, thêm link 12 ↔ 13.
  - `Map_Level15.prefab`: bị sửa trực tiếp.
- **Level 15 TapJoy hỏng theo:** `Map_Level15_TJ Variant` kế thừa `Map_Level15` (chỉ đổi tên), trong khi graph TJ giữ toạ độ cũ.
- **P2:** `Map_Level_15_P2.prefab` là bản copy rời (22k dòng) của `Map_Level54`.
- **P3:** graph trỏ thẳng `Map_Level85.prefab`, và GD đã sửa thẳng prefab đó. `Map_Level85` được đổi tên từ `Map_Level_85` ở `a357b30c`, chưa có config Level 85 nào dùng.

## 2. Đã làm (user duyệt; P3 làm Variant riêng)

1. **Tạo P1:**
   - `MultiPhase Map/Phase 1/Levels/Level_15_P1.asset` và `Phase 1/MapGraphs/MapGraph_Layout_15_P1.asset` copy từ bản GD.
   - `nextPhases` = `Level_15_P2`, `Level_15_P3` (Theme 2).
2. **Khôi phục Level 15 thường:**
   - `Level_15.asset` và `MapGraph_Layout_15` về `15011927`.
   - `Map_Level15.prefab` về `deb6a1c9` (bản TapJoy).
   - Cả ba trùng khớp bản `e073a6f5^` (trước GD). Đã chạy `git restore --staged`.
3. **Khôi phục `Map_Level85.prefab`** về `a357b30c`, đồng thời gỡ **1 MonoBehaviour rỗng** (`m_Script: {fileID: 0}`, chỉ chứa dữ liệu cell/layerSlot/blockData) trên `Terrain_-12_-18_L2_bg_stone2 (19)`.
   - Lý do: Unity không cho lưu Variant từ một prefab chứa missing script.
   - Bản GD cũng đã xoá object này.
   - Đây là khác biệt duy nhất so với `a357b30c` (16 dòng).
4. **Prefab Variant** (`Prefabs/MultiPhase_Map/`):

   | Prefab | Gốc | Ghi chú | Số dòng |
   |---|---|---|---|
   | `Map_Level_15_P1.prefab` (mới) | `Map_Level15` | | 898 |
   | `Map_Level_15_P2.prefab` | `Map_Level54` | **Giữ GUID** | 22k → 1,5k |
   | `Map_Level_15_P3.prefab` (mới) | `Map_Level85` | | 349 |

   - `Verify` hai chiều với bản GD cho cả 3 prefab: **0 khác biệt**.
   - Bản copy P2 có 2 MonoBehaviour rỗng (`Terrain_-20_-6/-2_L4_MapBlock_cong2.x`), đã gỡ lúc clone.
   - `Repoint` graph P1/P2/P3 sang Variant mới (cả `mapPrefabEditor` lẫn `m_AssetGUID`).
5. **Độ khó** trong EditorPrefs: P1 Easy, P2 Normal, P3 Hard.

## 3. Kiểm tra

- **Level 15 thường và Level 15 TJ:** thắng 100%, Validate không vi phạm. Node_13–26 bị bỏ qua vì không có trên Map Controller; tình trạng này có sẵn từ bản gốc.
- **Bộ 3 phase còn lỗi map (cần user sửa hoặc quyết):**
  1. **P3 không có goal:** `Level_15_P3` có `levelType` Normal nhưng không có EndRoom / Princess. Boss nằm ở Node_26, nên có lẽ phải đổi sang Boss.
  2. **Node thừa** (không có trên Map Controller):
     - P1: graph Node_14–26, spawn Node_14–25.
     - P2: Node_13–18.
     - P3: Node_27–34.

     Cần hỏi số node tối đa của từng phase trước khi xoá.
  3. Số chưa cân (P2 enemy 1–10, P3 Boss 100…). Cân sau khi map ổn.

**Cập nhật cùng ngày (user duyệt):**
- `Level_15_P3` đổi `levelType` từ Normal sang **Boss** (goal là Boss Node_26).
- Xoá node thừa bằng `rmnodes.py`; bản sao lưu ở scratchpad `bak15b/`:
  - P1 giữ Node_1–13 (Node_13 là cửa).
  - P2 giữ Node_1–12 (Node_12 là cửa).
  - P3 giữ Node_1–26 (Node_26 là Boss).
- Check lại:
  - Không còn node nào bị bỏ qua. Baseline thắng 100%, Power cuối phase 936 / 988 / 7,5k.
  - Hướng chính P1 2 / P2 2 / P3 3. Hướng nhờ relic 2.
  - Validate còn nhiều vi phạm, tất cả do **số chưa cân**: P2 enemy 1–10, P3 enemy 2.050 nằm trước Boss 100. Việc tiếp theo là cân bộ 3 phase.

## 4. Script

`docs/superpowers/scripts/ZZ_Split.cs` có thêm:
- `Clean(path)`: gỡ MonoBehaviour rỗng.
- `Build` tự gỡ MonoBehaviour rỗng ở các object được clone.

`Prepare` trong file vẫn là bản viết riêng cho Level 10. Level 15 dùng một script tạm `ZZ_Prep15`, đã xoá: copy GD bản 3 prefab vào `Assets/ZZ_tmp`, copy config/graph sang P1 và đặt `nextPhases`.

## 5. Việc còn mở

- Mục 1 và 2 ở §3.
- Addressables cho `Map_Level_15_P1/P2/P3` (chung việc với các level nhiều phase khác).
- Khi commit nhớ add file mới: `Level_15_P1`, `MapGraph_Layout_15_P1`, `Map_Level_15_P1/P3.prefab` kèm `.meta`.
