# Bước 9 — Dọn nhỏ (9a code, 9b file tạm)

Ngày 2026-11-17, nhánh `relic-system`. Nối tiếp bước 6b (user Play OK). Không đổi hành vi game.

## 9a — Code

1. **`BowTrapInteraction:108-110`** lặp logic `RangeEnemyEntity.ResolveAttackersOnArrival(trapNode)` → `_player.SetPendingRangeAttackers(...)`.
   - `PlayerController.SetPendingRangeAttackersOnArrival(MapNode)` (bước 7b) đổi từ `private` sang `internal`.
   - BowTrapInteraction gọi `_player.SetPendingRangeAttackersOnArrival(trapNode);`.
   - Comment "Bắn bẫy rồi mới vào node…" giữ nguyên.
   - Hành vi y hệt: cùng hàm, cùng điều kiện `Count > 0`.
2. **`PlayerController.StartMovement`** (public) không có nơi gọi. Đã grep code và scene/prefab (không có UnityEvent) → xoá.
   - `PlayerMovementController.StartMovement` (public) **giữ**, vì `MoveToNodeWithoutInteractionAsync` dùng.

## 9b — File tạm

1. **Xoá `Core/Camera/CameraJitterProbe.cs` (+ `.meta`).**
   - File tự ghi "TEMP DEBUG (xoá sau khi đo xong)".
   - `#if UNITY_EDITOR`, tự chạy mỗi lần Play qua `RuntimeInitializeOnLoadMethod`; ghi `Temp/CameraJitter.csv` 25s, StringBuilder 1 MB.
   - Không scene/prefab/code nào tham chiếu.
   - Xoá bằng `AssetDatabase.DeleteAsset` (Unity cập nhật cache).
2. **`Scripts/graphify-out/`** (28 MB, git track 782 file, Unity import vì nằm trong `Assets`). User chọn:
   - **(i)** Xoá khỏi Assets bằng `AssetDatabase.DeleteAsset`. Cần thì chạy lại `/graphify`.
   - **(ii)** Chuyển ra `G:\Project Unity\Hero Tower\graphify-out\` (ngoài `Assets`, Unity không import):
     - xoá các `.meta`;
     - thêm `graphify-out/` vào `.gitignore` ở gốc.

   Cả hai đều làm git status hiện ~782 file bị xoá; user commit.

## Kiểm tra

- Compile, rồi chạy toàn bộ EditMode. Kỳ vọng 755/760, 5 fail GraphToMap có sẵn.
- Grep:
  - không còn `ResolveAttackersOnArrival` trong `Gameplay/Player/Interaction/`;
  - không còn `PlayerController.StartMovement`;
  - không còn `CameraJitterProbe`.
- Play test:
  1. Cầm cung bắn trap ở node trong tầm Range Enemy → bị bắn như cũ.
  2. Play trong Editor bình thường. Không còn file `Temp/CameraJitter.csv` mới.

## File dự kiến

- Sửa: `Gameplay/Player/PlayerController.cs`, `Gameplay/Player/Interaction/BowTrapInteraction.cs`.
- Xoá: `Core/Camera/CameraJitterProbe.cs(.meta)`; `Scripts/graphify-out/` theo (i) hoặc (ii).
- (ii) thêm: `.gitignore`.
