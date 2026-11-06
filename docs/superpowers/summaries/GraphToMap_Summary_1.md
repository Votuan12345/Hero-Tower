# Map Từ Graph — Summary 1 (2026-11-06, bước 1 đã code xong, chờ chơi thử)

Phiên sau đọc file này trước. Spec: `docs/superpowers/specs/2026-11-06-graph-to-map-design.md`. Plan bước 1: `docs/superpowers/plans/2026-11-06-graph-to-map-step1.md`. Ledger (mọi ruling): `.superpowers/sdd/2026-11-06-graph-to-map-step1/progress.md` (git-ignored).

## 1. Đã làm

- **Chưa commit gì.** User tự commit.
- Menu `HeroTower/Map Từ Graph`. Dán text node + đường (spec §4), bấm Dựng thử để xem bố cục, rồi Lưu ra `Level_N` + `MapGraph_Layout_N` (có waypoint theo dải ô) + `Map_LevelN.prefab` (node + sàn tạm tô màu theo tầng).
- Code: `Assets/_Game/Scripts/ToolEditor/Editor/GraphToMap/` (9 file). Test: `Tests/GraphToMap/` (7 file, 59 test). Config: `Assets/_Game/Data/Configs/LevelGenerator/GraphToMapConfig.asset`.
- Level Generator chỉ thêm tham số tuỳ chọn: `GenAssetFactory.Create(..., position)` và `GenSaver.Save(..., GenPrefabExtras)`. Test Level Generator 50/50.
- Toàn bộ EditMode **577/577**.

| File | Vai trò |
|---|---|
| `GraphSpecParser` / `GraphSpec` | Đọc text; báo lỗi theo dòng |
| `FloorAssigner` | Gán tầng: Start 0, đích tầng cao nhất, cạnh lệch ≤ 2; cảnh báo quái tầng trên yếu hơn |
| `TerrainPlan` | Lưới thô (u,v), khu, lan can, lấp sàn, `Validate` (bước theo trục, cầu thang đi lên về phía sau, không trùng chỗ trên màn hình…) |
| `GridLayouter` | Đặt node theo sơ đồ (tầng → dải sâu), Dijkstra vạch đường + cầu thang, thử nhiều seed, chọn điểm thấp nhất |
| `GraphToMapPipeline` | Text → `GenMap` + vị trí + waypoint |
| `GraphToMapSaver` | Lưu qua GenSaver + sàn tạm |
| `GraphToMapWindow` | Form, xem trước, bảng node, báo cáo, Lưu |

## 2. Ruling quan trọng

1. **Số đo Level 20** (ước lượng, map đặt khối tự do): plateStepX 6, plateStepY 3, floorHeight 6. Chỉnh trong `GraphToMapConfig.asset` nếu chơi thử thấy lệch.
2. Hai đường **không dùng chung ô**, kể cả cùng khu (chặt hơn spec).
3. Giới hạn 4 giây / 12 bố cục đạt cho mỗi lần dựng. Máy chậm có thể làm cùng seed ra bố cục khác.
4. Node ghim giữ ô của lần đặt đầu tiên. Không node nào được nằm sâu hơn đích.
5. Node có hơn 4 đường nối chiếm phòng 2×2. Vị trí node là tâm phòng.
6. Theme map ≠ theme quái. Dòng `enemy skeleton|goblin|demon`; mặc định Theme1 → Goblin, 2 → Demon, 3 → Skeleton.

## 3. Lỗi nhỏ để sau

- Parser: NBSP/U+2028, `S - B1`, `@5, 4`, `@ 5,4!`; một node lỗi kéo theo lỗi "id không có" ở các cạnh của nó.
- `goal S` được chấp nhận.
- K3,3 không ra thông báo "không phẳng" (cận 3V−6).
- `FloorAssigner` bỏ sót vài cảnh báo yếu hơn.
- Đích ghim + lượt thử gap 4 hay trả null (phí lượt thử).
- Lưu lỗi giữa chừng có thể để lại MapGraph mồ côi, chặn các lần lưu sau.

## 4. Việc tiếp

1. User chơi thử theo checklist: dựng mẫu Level 81, Lưu, mở prefab, thêm vào LevelDatabase, Play.
2. Chốt luật / số đo rồi viết plan **bước 2**: dựng khối thật (sàn, tường `brick_wall`, cầu thang `stair5`, lan can `wall_3/4/5`, cột `wall_00`) theo định dạng Level Authoring Tool (spec §8).
3. Script chạy test: `.superpowers/sdd/2026-11-06-graph-to-map-step1/ut.sh <filter>`.
