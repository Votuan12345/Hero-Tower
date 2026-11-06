# Map Từ Graph (bước 2: dựng khối thật) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Thay sàn tạm của bước 1 bằng khối thật (sàn, tường mặt đứng, góc, cầu thang, lan can, tường bao). Ghi ra `MapLayoutSO` + object `GD_Terrain_Root/Terrain_…` trong prefab, đúng định dạng **Level Authoring Tool**, để user mở tool đó là sửa tiếp được ngay.

**Architecture:** `TerrainPlan` (lưới thô, bước 1) đi qua `TerrainBlockPlanner` (C# thuần) để ra danh sách `BlockSpec` theo **ô lưới mịn** của `MapLayoutSO` (vai trò, ô, slot, lật). `TerrainKitSO` gán vai trò → `MapBlockDataSO`. `AuthoringGrid` (C# thuần, chép đúng công thức của `LevelAuthoringWindow`) tính vị trí world và sortingOrder. `TerrainWriter` (Editor) tạo asset layout và object trong prefab qua `GenPrefabExtras.Build` có sẵn.

**Tech Stack:** Unity Editor C# (namespace `HeroTower.Editor.GraphToMap`), NUnit EditMode (`HeroTower.Tests.GraphToMap`).

**Spec:** `docs/superpowers/specs/2026-11-06-graph-to-map-design.md` (§8, §9). Bước 1: `docs/superpowers/plans/2026-11-06-graph-to-map-step1.md`, `docs/superpowers/summaries/GraphToMap_Summary_1.md`.

## Global Constraints

- Code: `Assets/_Game/Scripts/ToolEditor/Editor/GraphToMap/`. Test: `.../Tests/GraphToMap/`. **Không git add / commit.**
- **Không sửa `LevelAuthoringWindow.cs`** (2.8k dòng, user đang dùng). Chép công thức sang `AuthoringGrid` và test bằng số.
- Định dạng Level Authoring Tool (đọc từ code):
  - Lưới mịn: `cellWidth 1`, `cellHeight 0.5`, `mapScale 5`. `CellToWorld(c) = ((c.x − c.y)·halfW, (c.x + c.y)·halfH)` với `halfW = cellWidth·mapScale/2`, `halfH = cellHeight·mapScale/2`.
  - Vị trí khối = `CellToWorld(cell) + pivotToAnchor·mapScale + (block.visualOffset + extraOffset)·mapScale` (`GetTerrainPlacementWorld`).
  - Object: tên `Terrain_{x}_{y}_L{slot+1}_{block.name}`, `localScale = mapScale`, có `SpriteRenderer` (sortingLayer "Default") và `TerrainCellMarker {cell, layerSlot, blockData}`, nằm dưới root `GD_Terrain_Root`.
  - Sorting (mode TopLeft, mặc định): `1000 + slot·6000 + sortingOrderBase − ((x+y)·10 + (x−y)·2)`.
  - **Mỗi cặp (ô, slot) chỉ một khối** (`MapLayoutSO.SetPlacement` ghi đè). Planner không được sinh hai khối trùng cặp; trùng thì giữ khối đầu và ghi một dòng báo cáo.
- Slot theo Level 20: sàn = slot 0 (L1); tường, góc, cầu thang, tường bao = slot 2 (L3); lan can = slot 3 (L4).
- **Độ cao tầng = dời ô** `(+L·f, +L·f)` trên lưới mịn (L = `floorLiftCells`). Không dùng `extraOffset` cho độ cao, vì dời ô vừa giữ đúng 1 khối / (ô, slot) vừa cho sorting đúng (khối cao hơn nằm "sâu" hơn).
- Ô thô `(u,v)` ↔ ô mịn neo `(K·u, K·v)` (K = `fineCellsPerCoarse`).
- Hình học là **một nguồn duy nhất**: `GraphToMapConfigSO` suy ra `PlateStepX = K·halfW`, `PlateStepY = K·halfH`, `FloorHeight = L·2·halfH`. Node, waypoint, sàn tạm và khối thật đều dùng chung.
- Bước 1 vẫn chạy khi chưa có bộ khối (kit = null ⇒ sàn tạm như cũ).
- Chạy test: `bash .superpowers/sdd/2026-11-06-graph-to-map-step1/ut.sh <filter>`. Unity eval chạy quá 5 s thì dùng `unity command eval_file <file>` rồi chờ file kết quả.

## Review Focus

1. Tường hai tầng ở cùng một mép (tầng 2 sát ô trống): hai đoạn tường phải nằm ở hai ô khác nhau (dời ô), không đè nhau. → Task 3 `Plan_TwoFloorDrop_StacksWallsOnDistinctCells`.
2. Lan can ngăn khu tắt/bật đổi đúng số lan can; cạnh có cầu thang không bao giờ có lan can. → Task 3 `Plan_FenceSkipsStairEdge`, `Plan_ZoneFenceToggle`.
3. Theme thiếu khối cho một vai trò (ví dụ chưa có lan can) ⇒ bỏ vai trò đó, ghi báo cáo, không exception. → Task 4 `Write_MissingRoleBlock_SkipsAndReports`.
4. Lưu khi `MapLayout_N.asset` đã tồn tại ⇒ chặn cả 4 file. → Task 4 `Save_ExistingLayout_BlocksAll`.
5. Node / waypoint sau khi đổi hình học vẫn nằm trên mặt sàn khối thật (cùng công thức). → Task 1 `CellCenter_MatchesAuthoringGridOfLiftedAnchor`.

---

### Task 1: Hình học một nguồn + đo lại theo lưới Level Authoring

**Files:**
- Modify: `GraphToMap/GraphToMapConfigSO.cs` (thay 3 field bằng field lưới + property suy ra)
- Create: `GraphToMap/AuthoringGrid.cs`
- Modify: các test bước 1 đang dùng `cfg.plateStepX/plateStepY/floorHeight` ⇒ đổi sang property
- Test: `Tests/GraphToMap/AuthoringGridTests.cs`

**Interfaces:**
- Produces:
  ```csharp
  public class GraphToMapConfigSO : ScriptableObject {
      public float mapScale = 5f; public float cellWidth = 1f; public float cellHeight = 0.5f;
      public int fineCellsPerCoarse = 2; public int floorLiftCells = 2;
      public float PlateStepX { get; } public float PlateStepY { get; } public float FloorHeight { get; } public int FloorRows { get; } // = round(FloorHeight / PlateStepY)
      public Vector2Int FineAnchor(Vector2Int coarse, int floor);   // (K·u + L·f, K·v + L·f)
      public Vector3 CellCenter(Vector2Int coarse, float floor);     // = AuthoringGrid.CellToWorld(K·u + L·f, K·v + L·f), f thực (cầu thang f+0.5)
  }
  public static class AuthoringGrid {
      public static Vector3 CellToWorld(Vector2 cell, float mapScale, float cellWidth = 1f, float cellHeight = 0.5f);
      public static Vector3 PlacementWorld(MapBlockDataSO block, Vector2Int cell, Vector2 extraOffset, float mapScale, float cellWidth = 1f, float cellHeight = 0.5f);
      public static int SortingOrder(Vector2Int cell, int slot, int baseOrder = 0); // TopLeft
  }
  ```
  `GraphToMapPipeline` lấy `FloorRows = cfg.FloorRows` (bỏ phép tính tại chỗ).

- [ ] **Step 1: Đo Level 20 trên lưới mịn** bằng script tạm qua `eval_file`. Mở `Map_Level20.prefab`, với mỗi `TerrainCellMarker` in `cell`, `layerSlot`, `blockData.name`, `transform.position`, `flipX`. So `position` với `AuthoringGrid.CellToWorld(cell)` để biết khối có dùng `extraOffset` không. Từ các cặp sàn hai đầu một `stair5` (cùng cột, khác tầng) suy ra `floorLiftCells` (số ô dời (+n,+n) giữa hai tầng). Từ khoảng cách giữa các sàn `san` kề nhau cùng tầng suy ra `fineCellsPerCoarse`. Từ `flipX` của `stair5` và hướng đi lên suy ra quy ước lật. Ghi kết quả và các ruling vào ledger. Không đo được ⇒ giữ K = 2, L = 2 và ghi ledger.
- [ ] **Step 2: Viết test thất bại**

```csharp
[Test] public void CellToWorld_MatchesAuthoringFormula()   // mapScale 5: (1,0) ⇒ (2.5, 1.25, 0); (0,1) ⇒ (−2.5, 1.25, 0); (2,2) ⇒ (0, 5, 0)
[Test] public void SortingOrder_TopLeftFormula()           // (0,0) slot 0 ⇒ 1000; (1,0) slot 0 ⇒ 1000 − 12; (0,1) slot 2 ⇒ 13000 − 8
[Test] public void PlacementWorld_AddsVisualAndExtraTimesScale() // block test tạo bằng CreateInstance, sprite null ⇒ = CellToWorld; sprite có pivot giữa, anchorOffset (0.5,0) ⇒ dịch pivotToAnchor·scale
[Test] public void Config_DerivedSteps()                    // K 2, L 2, scale 5 ⇒ PlateStepX 5, PlateStepY 2.5, FloorHeight 5, FloorRows 2
[Test] public void CellCenter_MatchesAuthoringGridOfLiftedAnchor() // CellCenter((3,1), 2) == AuthoringGrid.CellToWorld(FineAnchor((3,1),2)); FineAnchor((3,1),2) == (10, 6)
```

- [ ] **Step 3: Chạy, xác nhận FAIL.**
- [ ] **Step 4: Viết `AuthoringGrid` + sửa `GraphToMapConfigSO`, pipeline, saver (`plateStepX` ⇒ `PlateStepX`…), các test bước 1.** Xoá `GraphToMapConfig.asset` cũ rồi tạo lại bằng eval để field mới nhận giá trị đo được.
- [ ] **Step 5: Chạy `ut.sh HeroTower.Tests.GraphToMap`** ⇒ xanh (gồm 59 test bước 1).
- [ ] **Step 6: Liệt kê file.**

---

### Task 2: Bộ khối theo theme (`TerrainKitSO`)

**Files:**
- Create: `GraphToMap/TerrainKitSO.cs`
- Create (asset, bằng eval): `Assets/_Game/Data/Configs/LevelGenerator/TerrainKit_Level20.asset`
- Test: `Tests/GraphToMap/TerrainKitTests.cs`

**Interfaces:**
- Produces:
  ```csharp
  public enum BlockRole { Floor, WallLeft, WallRight, Corner, Stair, FenceLeft, FenceRight, BackWallLeft, BackWallRight }
  [CreateAssetMenu(menuName = "HeroTower/Map/Terrain Kit")]
  public class TerrainKitSO : ScriptableObject {
      [Serializable] public class RoleEntry { public BlockRole role; public MapBlockDataSO block; public int slot; public Vector2 extraOffset; public bool flipX; }
      public List<RoleEntry> roles = new();
      public bool TryGet(BlockRole role, out RoleEntry entry);   // entry.block != null
      public List<string> Validate();                            // thiếu vai trò bắt buộc Floor / WallLeft / WallRight / Stair ⇒ một dòng mỗi vai trò
  }
  ```
- Kit Level 20 (khối thật nằm trong `Data/Configs/Create Map/Block/Theme1|2`): Floor `san_grass` slot 0; WallLeft `brick_wall1_2`, WallRight `brick_wall1_4`, Corner `brick_wall3_0` (hoặc khối góc đo được ở Task 1), Stair `stair5`: slot 2; FenceLeft/FenceRight `wall_3`/`wall_4` (Theme2): slot 3; BackWall `wall_hight`: slot 2. `extraOffset`, `flipX` theo số đo Task 1 Step 1.

- [ ] **Step 1: Viết test thất bại**

```csharp
[Test] public void Validate_MissingRequiredRole_Reports()   // kit chỉ có Floor ⇒ 3 dòng (WallLeft, WallRight, Stair)
[Test] public void TryGet_NullBlock_ReturnsFalse()
[Test] public void Level20Kit_IsValid()                     // AssetDatabase.LoadAssetAtPath<TerrainKitSO>(".../TerrainKit_Level20.asset").Validate() rỗng
```

- [ ] **Step 2: Chạy, xác nhận FAIL.**
- [ ] **Step 3: Viết `TerrainKitSO`, tạo asset Level 20 bằng eval.**
- [ ] **Step 4: Chạy, xác nhận PASS.**
- [ ] **Step 5: Liệt kê file.**

---

### Task 3: Luật đặt khối (`TerrainBlockPlanner`, C# thuần)

**Files:**
- Create: `GraphToMap/TerrainBlockPlanner.cs`
- Test: `Tests/GraphToMap/TerrainBlockPlannerTests.cs`

**Interfaces:**
- Consumes: `TerrainPlan` (bước 1), `GraphToMapConfigSO.FineAnchor`.
- Produces:
  ```csharp
  public readonly struct BlockSpec { public readonly BlockRole Role; public readonly Vector2Int Cell; public readonly bool FlipX; /* ctor */ }
  public sealed class BlockPlanOptions { public bool ZoneFences = true; public bool BackWall = true; }
  public sealed class BlockPlan { public List<BlockSpec> Blocks = new(); public List<string> Report = new(); }
  public static class TerrainBlockPlanner {
      public static BlockPlan Plan(TerrainPlan plan, int fineCellsPerCoarse, int floorLiftCells, Func<BlockRole, int> slotOf, BlockPlanOptions options);
  }
  ```

Luật (spec §8.2; K = fineCellsPerCoarse, L = floorLiftCells; `A(c,f) = (K·u + L·f, K·v + L·f)`):
- **Sàn:** mỗi ô Floor/Node một `Floor` tại `A(c, floor)`.
- **Cầu thang:** ô Stair một `Stair` tại `A(c, floor)`. `FlipX = (StairUp == (0,1))` (ruling Task 1 có thể đảo).
- **Mép trước:** với ô sàn/node `c` tầng `f` và `d ∈ {(−1,0) → WallLeft, (0,−1) → WallRight}`: `g` = tầng ô `c+d` (Stair tính tầng chân; trống ⇒ `g = −1` nghĩa là xuống tận nền). Nếu `g < f` và ô `c+d` không phải cầu thang nối vào `c`: đặt tường cho mỗi tầng `t` từ `max(g+1, 0)` đến `f` (với `g = −1` thì từ 0), dọc mép: K đoạn tại `A(c, t) + d_mép·i` (i = 0..K−1, `d_mép` = trục chạy dọc mép). Riêng mép trống ở tầng 0 (`g = −1`, `f = 0`) chỉ đặt một lớp tường.
- **Góc:** ô có tường ở cả hai mép trước ⇒ `Corner` tại góc trước, mỗi tầng tường một khối.
- **Lan can:**
  - mép có `g < f`, không phải cầu thang nối vào, và `f ≥ 1` ⇒ `FenceLeft`/`FenceRight` dọc mép, K đoạn tại `A(c, f)`;
  - `options.ZoneFences` ⇒ mỗi `plan.FenceEdges` (a, b) thêm lan can ở mép chung, tầng của a.
  - **Không bao giờ** đặt lan can ở mép mà cầu thang đi qua.
- **Tường bao:** `options.BackWall` ⇒ ô thuộc tầng cao nhất, mép sau `(1,0)`/`(0,1)` không có ô ⇒ `BackWallLeft`/`BackWallRight` K đoạn tại `A(c, f)` dịch ra mép sau.
- **Trùng (ô, slot):** giữ khối đầu, `Report` thêm `"Trùng ô {cell} slot {s}: bỏ {role}"`.

- [ ] **Step 1: Viết test thất bại** — dựng `TerrainPlan` nhỏ bằng tay như `TerrainPlanTests` (K = 2, L = 2, slotOf = Floor 0, Fence 3, còn lại 2)

```csharp
[Test] public void Plan_FlatTwoCells_TwoFloorsOnlyAndFrontWalls() // 2 ô tầng 0 kề nhau (0,0),(1,0) ⇒ Floor tại (0,0),(2,0); tường mép trước 1 lớp, không lan can
[Test] public void Plan_StairBetweenFloors_HasStairNoFenceOnStairEdge() // A(0,0) t0 → Stair(1,0) → B(2,0) t1 ⇒ 1 Stair tại (2,0), FlipX false; không Fence ở mép (2,0)|(1,0) của B
[Test] public void Plan_StairUpV_FlipX()                         // StairUp (0,1) ⇒ FlipX true
[Test] public void Plan_TwoFloorDrop_StacksWallsOnDistinctCells() // ô tầng 2 ở (0,0), trống phía trước ⇒ tường đủ 3 lớp (t = 0,1,2), mọi BlockSpec có (Cell, slot) khác nhau
[Test] public void Plan_CornerWhenBothFrontEdgesWalled()
[Test] public void Plan_FenceSkipsStairEdge()
[Test] public void Plan_ZoneFenceToggle()                        // hai khu cùng tầng kề nhau: ZoneFences true ⇒ có Fence ở mép chung; false ⇒ không
[Test] public void Plan_BackWallOnlyOnTopFloor()
[Test] public void Plan_Duplicate_ReportedNotDuplicated()        // ép trùng (hai ô node chồng lift) ⇒ Report có "Trùng ô"
[Test] public void Plan_Sample81_NoDuplicateCellSlot()           // pipeline Level81 ⇒ Plan(...) ⇒ không cặp (Cell, slot) trùng; Floor count == plan.Cells sàn/node
```

- [ ] **Step 2: Chạy, xác nhận FAIL.**
- [ ] **Step 3: Viết `TerrainBlockPlanner.Plan`.**
- [ ] **Step 4: Chạy, xác nhận PASS.**
- [ ] **Step 5: Liệt kê file.**

---

### Task 4: Ghi layout + object Level Authoring (`TerrainWriter`) và nối vào Saver

**Files:**
- Create: `GraphToMap/TerrainWriter.cs`
- Modify: `GraphToMap/GraphToMapSaver.cs` (kit != null ⇒ khối thật; null ⇒ sàn tạm như cũ; Conflicts thêm đường dẫn layout)
- Modify: `GraphToMap/GraphToMapPipeline.cs` (`GraphToMapOptions` thêm `TerrainKitSO Kit`, `bool ZoneFences = true`, `bool BackWall = true`; kết quả thêm `BlockPlan Blocks` khi có kit; `Report` nối `Blocks.Report`)
- Test: `Tests/GraphToMap/TerrainWriterTests.cs`

**Interfaces:**
- Produces:
  ```csharp
  public static class TerrainWriter {
      public const string RootName = "GD_Terrain_Root";
      public static string LayoutPath(int level, string root = "Assets/_Game"); // {root}/Data/Configs/Create Map/Map/MapLayout_{level}.asset
      public static MapLayoutSO BuildLayout(BlockPlan blocks, TerrainKitSO kit, GraphToMapConfigSO cfg, List<string> report); // chưa lưu
      public static Transform BuildObjects(GameObject prefabRoot, MapLayoutSO layout, GraphToMapConfigSO cfg);              // tạo GD_Terrain_Root + con
  }
  ```
  `GraphToMapSaver.Conflicts(level, root)` = `GenSaver.Conflicts` + layout nếu tồn tại.

Chi tiết:
- `BuildLayout`: `MapLayoutSO.cellWidth/cellHeight` = cfg; `placements` theo `BlockSpec`. Khối = `kit.TryGet(role)` (thiếu ⇒ bỏ, `report` thêm `"Theme thiếu khối cho {role}: bỏ N khối"` một lần mỗi vai trò). `layerSlot = entry.slot`, `extraOffset = entry.extraOffset`, `flipX = spec.FlipX ^ entry.flipX`, `sortingOrder = AuthoringGrid.SortingOrder(cell, slot)`, `sortingLayerName = "Default"`.
- `BuildObjects`: mỗi placement một object đúng định dạng ở Global Constraints. Vị trí = `AuthoringGrid.PlacementWorld`, `SpriteRenderer.flipX = placement.flipX`, `TerrainCellMarker` đủ 3 field.
- Saver: kit ⇒ `extras.Build` gọi `BuildObjects` (không tạo `GraphToMap_Floors`); `AssetDatabase.CreateAsset(layout, LayoutPath)` **sau khi** `GenSaver.Save` thành công (để lỗi lưu không để lại layout mồ côi).

- [ ] **Step 1: Viết test thất bại** (root tạm `Assets/_Game/ZZ_G2MTest`, kit Level 20)

```csharp
[Test] public void Save_WithKit_WritesLayoutAndTerrainObjects() // 4 file; prefab có GD_Terrain_Root, số con == layout.placements.Count; không có GraphToMap_Floors
[Test] public void TerrainObjects_FollowAuthoringFormat()      // mọi con: tên khớp ^Terrain_-?\d+_-?\d+_L[1-5]_.+$, có TerrainCellMarker trùng placement, localScale == mapScale, sortingOrder == AuthoringGrid.SortingOrder
[Test] public void Layout_NoDuplicateCellSlot()
[Test] public void Save_ExistingLayout_BlocksAll()             // tạo trước MapLayout_981 ⇒ false, không có Level/MapGraph/prefab
[Test] public void Write_MissingRoleBlock_SkipsAndReports()    // kit copy bỏ Fence ⇒ lưu được, report có "thiếu khối cho FenceLeft"
[Test] public void Save_NoKit_KeepsTempFloors()                // kit null ⇒ hành vi bước 1 (GraphToMap_Floors)
```

- [ ] **Step 2: Chạy, xác nhận FAIL.**
- [ ] **Step 3: Viết `TerrainWriter`, sửa Saver + Pipeline.**
- [ ] **Step 4: Chạy `ut.sh HeroTower.Tests.GraphToMap`** ⇒ xanh.
- [ ] **Step 5: Liệt kê file.**

---

### Task 5: Cửa sổ + kiểm bằng mắt + toàn bộ test

**Files:**
- Modify: `GraphToMap/GraphToMapWindow.cs`
- Test: `Tests/GraphToMap/GraphToMapWindowTests.cs` (thêm)

Nội dung:
- Ô `TerrainKitSO` (mặc định load `TerrainKit_Level20.asset`; để trống = sàn tạm). Bật toggle "Lan can ngăn khu" (bỏ nhãn "bước 2"), thêm toggle "Tường bao". Các giá trị này đưa vào `FormKey` và lưu `EditorPrefs`.
- `PreviewSummary` thêm `· N khối` khi có kit.

- [ ] **Step 1: Viết test thất bại**

```csharp
[Test] public void FormKey_ChangesWithKitAndToggles()
[Test] public void PreviewSummary_WithKit_CountsBlocks() // Run(Level81, kit Level 20) ⇒ chuỗi chứa " khối"
```

- [ ] **Step 2: Chạy, xác nhận FAIL.**
- [ ] **Step 3: Sửa cửa sổ.**
- [ ] **Step 4: Toàn bộ EditMode** — `ut.sh` (không filter) ⇒ Failed 0; ghi tổng số vào ledger.
- [ ] **Step 5: Kiểm bằng mắt:** script tạm (giống demo bước 1) dựng mẫu Level 81 thành level demo chưa có số (ví dụ 998), lưu với kit Level 20, render prefab bằng `PreviewRenderUtility` ra `docs/superpowers/summaries/GraphToMap_Demo_Step2.png`. Render thêm `Map_Level20.prefab` cùng cỡ để so. Ghi nhận xét vào ledger (khối hở, tường lệch, lan can sai mép…). Lỗi hình học do số đo (offset, flip) ⇒ chỉnh `TerrainKit_Level20.asset` / config, không sửa luật, rồi render lại (tối đa 3 vòng).
- [ ] **Step 6: Liệt kê file + checklist chơi thử cho user:**
  1. `HeroTower/Map Từ Graph`, kit Level 20, dựng mẫu Level 81, Lưu.
  2. Mở prefab: sàn / tường / cầu thang / lan can đúng chỗ, không khối đè sai thứ tự.
  3. Mở **Level Authoring Tool**, chọn `MapLayout_N` + Terrain Root của prefab, sửa thử vài khối (tô, xoá): phải hoạt động như map xếp tay.
  4. Play: nhân vật đi trên mặt sàn khối thật, lên xuống đúng cầu thang.
