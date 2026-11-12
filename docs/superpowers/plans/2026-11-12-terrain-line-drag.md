# Kéo dòng tường/sàn theo trục iso — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Thêm chế độ "Kéo dòng" + Flip X vào tab Terrain của Level Authoring: kéo một trục iso, bước = `dragStepCells` của khối, chép lệch/flip/sorting từ viên gốc.

**Architecture:** Toán ở `TerrainLineDrag` (C# thuần, test được); `LevelAuthoringWindow` lo input, pick, bóng mờ, ghi layout + spawn. Data thêm 1 field trên `MapBlockDataSO`.

**Tech Stack:** Unity Editor IMGUI / SceneView, NUnit EditMode.

**Spec:** `docs/superpowers/specs/2026-11-12-terrain-line-drag-design.md`

## Global Constraints

- Không `git add`/`commit`. Không asmdef: `TerrainLineDrag.cs` ở `Assets/_Game/Scripts/ToolEditor/LevelAuthoring/`, bọc `#if UNITY_EDITOR`, namespace `HeroTower.Editor`. Test ở `ToolEditor/Editor/Tests/LevelAuthoring/TerrainLineDragTests.cs`, namespace `HeroTower.Tests.LevelAuthoring`.
- Field mới: `public Vector2 dragStepCells = Vector2.one;` trên `MapBlockDataSO` (cho phép lẻ; ép min 1 mỗi trục khi đọc).
- Viên i: `t = sign·i·k` ô; ô = `start + floor(t+0.5)·trục`; lẻ = `t − floor(t+0.5)` → world qua `CellDeltaToWorld` → cộng vào extraOffset.
- `TerrainTool` thêm `Line` ở **cuối**; nhãn toolbar `"Kéo dòng"`. Ô "Flip X" mặc định tắt, EditorPrefs `HeroTower.LevelAuthoring.FlipX`.
- Tie |dx| = |dy| → trục X. Gốc thật: dãy i = 1..n; gốc ảo: i = 0..n. `n = floor(|d_trục| / bước)`.
- sorting viên i = `ComputeTerrainSortingOrder(ô i)` + (sorting thật viên gốc − `ComputeTerrainSortingOrder(ô gốc)`); gốc ảo: delta 0.
- extraOffset viên mới = (vị trí thật viên gốc − vị trí chuẩn viên gốc) / mapScale.
- Gợi ý bước (làm tròn 0.1): Floor/Center/FreePlace `max(1, round1(w / cw))`; LeftEdge/RightEdge/Corner `max(1, round1(w / (cw/2)))`; `w = sprite.bounds.size.x`, `cw` = cellWidth layout (hoặc Spacing Width khi override), không nhân mapScale.
- Một lần thả chuột = một Undo group. Esc / chuột phải khi đang kéo = huỷ.
- Comment tối thiểu. Test runner: `bash .superpowers/sdd/2026-11-06-graph-to-map-step1/ut.sh <filter>`; Editor phải được focus.

## Review Focus

1. Kéo từ viên trên map cũ (không `TerrainCellMarker`, sprite không có trong palette) → vẫn kéo được bằng block đang chọn, không exception.
2. Đổi hướng giữa lúc kéo (X → Y) → bóng mờ cũ biến mất hết, chỉ còn dãy trục mới.
3. Kéo đè lên ô đã có khối cùng slot → thay, không nhân đôi object scene (key `_terrainInstances`).
4. Bỏ chế độ / đổi tab / đóng window giữa lúc kéo → không còn bóng mờ sót, không ghi nửa chừng.
5. `dragStepCells` < 1, 0 hoặc âm trong asset sửa tay → coi như 1. Test ở Task 1.

---

### Task 1: TerrainLineDrag (logic thuần)

**Files:**
- Create: `Assets/_Game/Scripts/ToolEditor/LevelAuthoring/TerrainLineDrag.cs`
- Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/LevelAuthoring/TerrainLineDragTests.cs`

**Interfaces (Produces):**
- `enum LineAxis { X, Y }`
- `static class TerrainLineDrag`:
  - `struct LineStep { public Vector2Int cell; public Vector2 remainder; }`
  - `(LineAxis axis, List<LineStep> steps) Steps(Vector2Int start, Vector2Int mouse, Vector2 step, bool includeStart)`
  - `Vector3 CellDeltaToWorld(Vector2 cells, float cw, float ch)`
  - `int ManualDelta(int actualOrder, int computedAtStart)` / `int SortingFor(int computedAtCell, int manualDelta)`
  - `Vector2 ExtraOffset(Vector3 actualStart, Vector3 standardStart, float mapScale)`
  - `float SuggestStep(float spriteWidth, float cellWidth, EdgeType edge)`

- [ ] **Step 1: Viết test fail**

```csharp
// helper: static List<Vector2Int> C((LineAxis, List<LineStep>) r) => r.Item2.Select(x => x.cell).ToList();
[Test] AxisX_WhenDxLarger: Steps((0,0),(7,2),(3,3),false) → axis X, cells (3,0),(6,0)
[Test] AxisY_Negative: Steps((2,2),(2,-5),(3,3),false) → axis Y, cells (2,-1),(2,-4)
[Test] Tie_PicksX: Steps(0,(2,2),(1,1),false).axis == X
[Test] Shorter_WhenDraggedBack: Steps(0,(4,0),(3,3),false) → 1 step
[Test] BelowStep_RealStartEmpty_VirtualStartOne: Steps(0,(2,0),(3,3),false) → 0; includeStart → [(0,0)]
[Test] StepBelowOne_TreatedAsOne: Steps(0,(3,0),(0.4f,-2),false) → 3 steps
[Test] FractionalStep_RoundsCellKeepsRemainder: Steps(0,(8,0),(2.5f,2.5f),false) → cells (3,0),(5,0),(8,0); remainders (-0.5,0),(0,0),(-0.5,0)
[Test] FractionalStep_AxisY_RemainderOnY: Steps(0,(0,3),(2.5f,2.5f),false) → cell (0,3), remainder (0,-0.5)
[Test] CellDeltaToWorld_IsoFormula: CellDeltaToWorld((1,0),5,2.5) == (2.5,1.25,0); ((0,1)) == (-2.5,1.25,0)
[Test] Sorting_KeepsManualDelta: ManualDelta(1050,1000)==50; SortingFor(1120,50)==1170
[Test] ExtraOffset_DividesByScale: ExtraOffset((11,4,0),(10,4.5,0),5) ≈ (0.2,-0.1) within 1e-4
[Test] SuggestStep_RoundsToTenth: (3.1,1,Center)==3.1; (1.1,1,LeftEdge)==2.2; (0.2,1,Center)==1
```


- [ ] **Step 2: `ut.sh HeroTower.Tests.LevelAuthoring` → FAIL (compile)**
- [ ] **Step 3: Viết `TerrainLineDrag.cs`** (so sánh float bằng `Within(1e-4)`)
- [ ] **Step 4: Chạy lại → LevelAuthoring PASS**

---

### Task 2: Data bước kéo + Flip X + UI bước

**Files:**
- Modify: `Assets/_Game/Scripts/Data/SO/MapBlockDataSO.cs` (thêm field sau `blockHeight`, `[Tooltip("Số ô mỗi bước khi Kéo dòng (X, Y iso)")]`)
- Modify: `Assets/_Game/Scripts/ToolEditor/LevelAuthoringWindow.cs`: field `_flipX` + Load/SaveEditorPrefs; `PaintTerrainCell` ghi `flipX = _flipX`; `SpawnTerrainInstance` gán `sr.flipX/flipY` từ placement; tab Terrain: toggle "Flip X", khi `_selectedBlock != null`: `Vector2Field` "Bước kéo (ô)" ghi vào asset (Undo.RecordObject + SetDirty, min 1) + nút "Đo từ sprite" (`TerrainLineDrag.SuggestStep` cho cả X, Y).
- Test: thêm vào `TerrainLineDragTests.cs`:

```csharp
[Test] public void NewBlockData_DefaultStepOne() { var b = ScriptableObject.CreateInstance<MapBlockDataSO>(); Assert.AreEqual(Vector2.one, b.dragStepCells); Object.DestroyImmediate(b); }
```

- [ ] **Step 1: Thêm test → chạy → FAIL (compile: field chưa có)**
- [ ] **Step 2: Sửa MapBlockDataSO + window như trên**
- [ ] **Step 3: `ut.sh` (full) → PASS (trừ 5 GraphToMap RED có sẵn)**

---

### Task 3: Chế độ Kéo dòng (input, bóng mờ, ghi)

**Files:**
- Modify: `Assets/_Game/Scripts/ToolEditor/LevelAuthoringWindow.cs` (enum `TerrainTool` thêm `Line`; toolbar `"Kéo dòng"`; `HandleTerrainSceneInput` rẽ sang `HandleLineDragInput()` khi `_terrainTool == TerrainTool.Line`; vẽ bóng mờ trong OnSceneGUI)

**Interfaces:** Consumes Task 1 (`Steps`, `CellDeltaToWorld`, `ManualDelta`, `SortingFor`, `ExtraOffset`), Task 2 (`dragStepCells`, `_flipX`, flip ở Spawn).

Trạng thái kéo (private, trong window): `_lineActive`, `_lineStartCell`, `_lineBlock`, `_lineSlot`, `_lineFlipX`, `_lineSortDelta`, `_lineSortingLayer`, `_lineExtraOffset`, `_lineHasRealStart`, `_lineSteps`. extraOffset viên = (`_lineExtraOffset`·mapScale + `CellDeltaToWorld(remainder, cw, ch)`) / mapScale.

- MouseDown trái: pick `HandleUtility.PickGameObject` → SpriteRenderer dưới `_terrainRoot` → viên gốc thật theo spec §4.2 (marker → sprite lookup → block đang chọn; `WorldToCell`; vị trí chuẩn = `GetTerrainPlacementWorld(new MapBlockPlacement{cell, blockData, flipX})` với extraOffset 0). Không có → gốc ảo (ô dưới chuột, `_selectedBlock`, slot hiện tại, `_flipX`, delta = `_terrainSortingOrder`-phần đã có trong Compute → delta 0, offset 0). `e.Use()`.
- MouseDrag: `_lineSteps = Steps(start, WorldToCell(mouse), block.dragStepCells, !hasRealStart).steps`; `SceneView.RepaintAll()`; `e.Use()`.
- Repaint: vẽ mỗi ô một bóng mờ — sprite của block tại `GetTerrainPlacementWorld(...) ` + offset, alpha 0.5, flipX (dùng `Handles` texture quad hoặc preview GO ẩn; tự chọn) + nhãn `n viên`.
- MouseUp trái: `Undo.IncrementCurrentGroup()`; với mỗi ô: placement (spec §4.2) → `_mapLayout.SetPlacement` + `SpawnTerrainInstance`; `Undo.CollapseUndoOperations(group)`; xoá trạng thái.
- KeyDown Esc / MouseDown phải khi `_lineActive` → huỷ. `OnDisable`, đổi tab/đổi tool → huỷ + dọn bóng mờ.

- [ ] **Step 1: Code theo trên**
- [ ] **Step 2: `ut.sh` (full) → compile OK, PASS như Task 2**
- [ ] **Step 3: Play test cùng user (spec §6)**: san_grass + Đo từ sprite; kéo X, Y, ngược; nudge 1 viên rồi kéo từ nó; Flip X; Ctrl+Z; Rebuild giữ flip; map cũ (Level 20 trong scene) kéo tiếp từ viên có sẵn.

---

## Kết thúc
Review cuối (reviewer opus) → sửa Critical/Important bằng TDD → báo user file mới/sửa + checklist; cập nhật `docs/superpowers/summaries/QuickLevel_Summary_1.md` (mục tool 3).
