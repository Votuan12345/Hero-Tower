# Map Từ Graph (bước 1: bố cục) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Cửa sổ Editor `HeroTower/Map Từ Graph`. Đọc file text node + đường nối, gán tầng, sắp lên lưới isometric không cắt nhau, xem trước, rồi lưu `LevelConfigSO` + `MapGraphSO` (kèm waypoint theo dải ô) + prefab có node và sàn phẳng tạm ghi số tầng.

**Architecture:** Thuật toán nằm ở các class C# thuần, nối thành chuỗi: `GraphSpecParser` → `FloorAssigner` → `GridLayouter` → `TerrainPlan`. `GraphToMapPipeline` chuyển kết quả thành `GenMap` rồi dùng lại `GenAssetFactory` + `GenSaver` của Level Generator. Hai class này chỉ được thêm tham số tuỳ chọn, không đổi hành vi cũ. Cửa sổ Editor mỏng, chỉ lo form, xem trước và nút bấm.

**Tech Stack:** Unity Editor C# (namespace `HeroTower.Editor.GraphToMap`), NUnit EditMode (namespace `HeroTower.Tests.GraphToMap`), không asmdef.

**Spec:** `docs/superpowers/specs/2026-11-06-graph-to-map-design.md` (bước 1 = §3–§7, §9, §10; dựng khối thật §8 là plan bước 2).

## Global Constraints

- Code: `Assets/_Game/Scripts/ToolEditor/Editor/GraphToMap/`. Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/GraphToMap/`.
- **Không git add / git commit.** User tự commit. Mỗi task kết thúc bằng bước liệt kê file mới/sửa.
- Hướng phụ thuộc một chiều: `Window → Pipeline → (Parser, FloorAssigner, GridLayouter, TerrainPlan) → LevelGenerator (GenAssetFactory, GenSaver, GenModel)`. Level Generator không biết GraphToMap.
- Level Generator **giữ nguyên hành vi**: test `HeroTower.Tests.LevelGenerator` (50) và toàn bộ EditMode phải xanh sau Task 6.
- Mọi ngẫu nhiên đi qua `System.Random(seed)`. Cùng text + seed ⇒ cùng kết quả.
- Tên node khi lưu: `Node_1…Node_N`, Start = `Node_1` (để trống, không spawn). Nhãn trong file chỉ là nhãn.
- Đường dẫn lưu, chặn trùng: dùng nguyên `GenSaver.Paths` / `GenSaver.Conflicts` (có bất kỳ file nào trong 3 file ⇒ chặn cả 3).
- Số Power lấy nguyên từ text, ghi qua `GenAssetFactory.WriteValues` (ghi `powerOverride` / RewardRoom Add). `trap` ghi số dương.
- Không hỗ trợ: `teleport`, `lever`, `door`, `fog` ⇒ lỗi "chưa hỗ trợ".
- Lưới thô `(u,v)`: "sau" = `u+v` tăng (lên trên màn hình), "ngang" = `u−v`. Đường chỉ đi theo bước `(±1,0)` / `(0,±1)`.
- Comment hạn chế tối đa (chỉ chỗ hợp đồng ngầm). Thông báo lỗi / cảnh báo bằng tiếng Việt.
- Chạy test: `bash .superpowers/sdd/2026-10-28-level-generator-stage1/ut.sh <filter>` (recompile + chạy + tóm tắt; exit 0 = xanh). Editor không focus thì CLI hay timeout: nhờ user focus cửa sổ Unity, hoặc đọc `%USERPROFILE%/AppData/LocalLow/weup/Count and Conquer_ Hero Power/TestResults.xml`. File mới cần `AssetDatabase.Refresh()` (ut.sh recompile đã làm).

## Review Focus

1. File text dán từ Windows/Figma: CRLF, tab, nhiều khoảng trắng, dòng trống, `#` giữa dòng ⇒ đọc bình thường. → test Task 1 `Parse_ToleratesWhitespaceAndCrlf`.
2. Loại viết hoa / thường lẫn lộn (`Boss`, `ENEMY`) ⇒ chấp nhận. Id phân biệt hoa thường. → test Task 1 `Parse_KindIsCaseInsensitive`.
3. Cạnh lặp (`S-E1` hai lần, hoặc `E1-S`) ⇒ gộp, ghi cảnh báo. Cạnh tự nối (`S-S`) ⇒ lỗi. → test Task 1 `Parse_DuplicateEdgeMergedSelfLoopError`.
4. Start nối thẳng đích khi số tầng ép = 4 (lệch 3 > 2) ⇒ lỗi rõ ràng, không treo, không exception. → test Task 2 `Assign_DirectStartGoalTooFarApart_Error`.
5. Node có 5+ đường nối (như `S` trong mẫu) ⇒ được phòng 2×2, mẫu §4 vẫn xếp được. → test Task 4 `Layout_SampleLevel81_Succeeds` + `Layout_HighDegreeNodeGetsRoom`.

---

### Task 1: Đọc file text (`GraphSpecParser`)

**Files:**
- Create: `Assets/_Game/Scripts/ToolEditor/Editor/GraphToMap/GraphSpec.cs`
- Create: `Assets/_Game/Scripts/ToolEditor/Editor/GraphToMap/GraphSpecParser.cs`
- Create: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/GraphToMap/GraphToMapSamples.cs`
- Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/GraphToMap/GraphSpecParserTests.cs`

**Interfaces:**
- Consumes: `GenEntityKind`, `EnemyTheme` (có sẵn, `HeroTower.Editor.LevelGenerator` / `HeroTower.Shared`).
- Produces:
  ```csharp
  public sealed class SpecNode { public string Label; public GenEntityKind Kind; public bool IsStart; public int Value;
      public Vector2? Diagram; public bool Pinned; public int? ForcedFloor; public int Line; }
  public sealed class GraphSpec { public int Level; public int Theme = 1; public int StartPower = 100; public int? Floors;
      public List<SpecNode> Nodes = new(); public List<(string a, string b)> Edges = new(); public string GoalLabel;
      public SpecNode Node(string label); public IEnumerable<string> Neighbors(string label); public SpecNode Start { get; } public SpecNode Goal { get; } }
  public sealed class ParseResult { public GraphSpec Spec; public List<string> Errors = new(); public List<string> Warnings = new(); public bool Ok => Errors.Count == 0; }
  public static class GraphSpecParser { public static ParseResult Parse(string text); }
  ```
  `GraphToMapSamples.Level81` (const string): đúng file mẫu ở spec §4.

Cú pháp (spec §4):
- Dòng khoá: `level N`, `theme N` (1–3, theme **khối map**), `enemy skeleton|goblin|demon` (không bắt buộc), `start N`, `floors N` (2–4), `goal <id>`. `GraphSpec` thêm `public EnemyTheme? Enemy;`. Theme map và theme quái là hai thứ khác nhau (Level 25: enemyTheme 0 = Theme3, 1 = Theme1, 2 = Theme2).
- Dòng node: `<id> <loại> [số] [@ x,y] [!] [floor=N]`. Loại: `start, enemy, range, bomber, boss, buff, buffrv, trap, reward, ambush, endroom, princess` ⇒ `IsStart` / `GenEntityKind.Enemy, Range, Bomber, Boss, Buff, BuffRv, BombTrap, RewardRoom, Ambush, EndRoom, Princess`.
- Dòng cạnh: một hoặc nhiều token `a-b` cách nhau bằng khoảng trắng. Dòng được coi là dòng cạnh khi mọi token đều chứa `-` và không có token nào là loại.
- Đích = `goal <id>` nếu có, nếu không thì node duy nhất có loại boss / endroom / princess.
- Lỗi (kèm `dòng N:`): id trùng, loại lạ, loại chưa hỗ trợ (`teleport/lever/door/fog` ⇒ "chưa hỗ trợ"), số thiếu với loại cần số (mọi loại trừ start/endroom/princess), cạnh tới id không có, cạnh tự nối, số Start ≠ 1, số đích ≠ 1, đồ thị không liên thông, thiếu `level`.

- [ ] **Step 1: Viết test thất bại**

```csharp
[Test] public void Parse_Sample_ReadsAllNodesAndEdges()
{ var r = GraphSpecParser.Parse(GraphToMapSamples.Level81);
  Assert.IsTrue(r.Ok, string.Join("\n", r.Errors));
  Assert.AreEqual(81, r.Spec.Level); Assert.AreEqual(1, r.Spec.Theme); Assert.AreEqual(100, r.Spec.StartPower); Assert.AreEqual(3, r.Spec.Floors);
  Assert.AreEqual(13, r.Spec.Nodes.Count); Assert.AreEqual(19, r.Spec.Edges.Count);
  Assert.AreEqual("S", r.Spec.Start.Label); Assert.AreEqual("BOSS", r.Spec.Goal.Label);
  var boss = r.Spec.Node("BOSS"); Assert.AreEqual(GenEntityKind.Boss, boss.Kind); Assert.AreEqual(28, boss.Value); Assert.IsTrue(boss.Pinned); Assert.AreEqual(new Vector2(5, 4), boss.Diagram);
  Assert.AreEqual(GenEntityKind.BombTrap, r.Spec.Node("X1_2").Kind); Assert.AreEqual(4, r.Spec.Node("X1_2").Value);
  Assert.AreEqual(GenEntityKind.RewardRoom, r.Spec.Node("M1").Kind); Assert.AreEqual(GenEntityKind.Range, r.Spec.Node("X2_3").Kind);
  Assert.AreEqual(5, r.Spec.Neighbors("S").Count()); }

[Test] public void Parse_ForcedFloor() // "E1 enemy 9 floor=1" ⇒ ForcedFloor == 1
[Test] public void Parse_ToleratesWhitespaceAndCrlf() // Level81 với "\n"→"\r\n", thêm tab, dòng trống, "# ..." cuối dòng ⇒ Ok, 13 node, 19 cạnh
[Test] public void Parse_KindIsCaseInsensitive() // "BOSS Boss 28" và "E1 ENEMY 9" ⇒ Ok, Kind đúng
[Test] public void Parse_DuplicateEdgeMergedSelfLoopError() // "S-E1 E1-S" ⇒ 1 cạnh + 1 Warning; "S-S" ⇒ Error chứa "tự nối"
[Test] public void Parse_Errors_ReportLine() // mỗi ca một chuỗi nhỏ, assert Errors có phần tử chứa "dòng N" và từ khoá:
   // id trùng ⇒ "trùng"; "X teleport" ⇒ "chưa hỗ trợ"; "X foo 3" ⇒ "loại"; "E1-ZZ" ⇒ "ZZ"; hai start ⇒ "Start"; không đích ⇒ "đích"; hai thành phần rời ⇒ "liên thông"; "E1 enemy" ⇒ "số"
```

- [ ] **Step 2: Chạy test, xác nhận FAIL** — `bash .superpowers/sdd/2026-10-28-level-generator-stage1/ut.sh HeroTower.Tests.GraphToMap` ⇒ COMPILE FAILED (chưa có type).
- [ ] **Step 3: Viết `GraphSpec.cs` + `GraphSpecParser.Parse(string) -> ParseResult`** — đọc theo dòng, bỏ phần sau `#`, tách token bằng khoảng trắng, so loại bằng `StringComparison.OrdinalIgnoreCase`; kiểm liên thông bằng BFS từ Start.
- [ ] **Step 4: Chạy test, xác nhận PASS** — cùng lệnh ⇒ `Summary ... Failed: 0`.
- [ ] **Step 5: Liệt kê file** (không commit).

---

### Task 2: Gán tầng (`FloorAssigner`)

**Files:**
- Create: `Assets/_Game/Scripts/ToolEditor/Editor/GraphToMap/FloorAssigner.cs`
- Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/GraphToMap/FloorAssignerTests.cs`

**Interfaces:**
- Consumes: `GraphSpec`, `SpecNode` (Task 1).
- Produces:
  ```csharp
  public sealed class FloorResult { public Dictionary<string, int> Floor = new(); public int FloorCount;
      public List<string> Errors = new(); public List<string> Warnings = new(); public bool Ok => Errors.Count == 0; }
  public static class FloorAssigner { public const int MaxStep = 2; public static FloorResult Assign(GraphSpec spec); }
  ```

Luật (spec §6):
- `F` = `spec.Floors` nếu có; không thì 3 nếu số bước ngắn nhất Start→đích ≥ 4, ngược lại 2. Kẹp `[2, 4]`.
- Start = 0, đích = `F−1`. Node khác: `a` = bước ngắn nhất từ Start, `b` = bước ngắn nhất tới đích, tầng = `round((F−1)·a/(a+b))` (`MidpointRounding.AwayFromZero`). Node khác được ở tầng cao nhất (spec §6.4).
- `ForcedFloor` ghi đè (kẹp `[0, F−1]`; ép ngoài khoảng ⇒ lỗi). Start/đích không bị ép được ⇒ lỗi nếu có `floor=` trên chúng.
- Sửa lệch: lặp tới khi không còn cạnh lệch > `MaxStep`, mỗi lượt kéo node **không cố định** (không phải Start/đích/ép) về `neighborFloor ± MaxStep`. Sau 50 lượt còn lệch ⇒ lỗi chỉ tên cạnh, ví dụ `"S–BOSS lệch 3 tầng (tối đa 2)"`.
- Cảnh báo độ khó: quái = Enemy/Range/Bomber/Boss. Với mỗi quái `u`, đi BFS theo cạnh mà tầng không giảm, chỉ xuyên qua node **không phải quái**; gặp quái `v` có `Floor[v] == Floor[u]+1` và `v.Value < u.Value` ⇒ cảnh báo `"{v} (tầng {fv}, {vv}) yếu hơn {u} (tầng {fu}, {uv})"`. Mỗi cặp một lần.

- [ ] **Step 1: Viết test thất bại**

```csharp
[Test] public void Assign_Sample_StartZeroGoalTop()  // Level81: Ok, FloorCount 3, Floor["S"]==0, Floor["BOSS"]==2, mọi cạnh |Δ| ≤ 2
[Test] public void Assign_AutoFloorCount()            // chuỗi S-A-BOSS (2 bước) ⇒ 2; chuỗi S-A-B-C-BOSS (4 bước) ⇒ 3
[Test] public void Assign_ForcedFloorRespected()      // Level81 + "E1 enemy 9 floor=2" ⇒ Floor["E1"]==2
[Test] public void Assign_ForcedFloorOnStart_Error()  // "S start floor=1" ⇒ !Ok
[Test] public void Assign_DirectStartGoalTooFarApart_Error() // floors 4 + cạnh S-BOSS ⇒ !Ok, Errors[0] chứa "S" và "BOSS", không exception
[Test] public void Assign_WeakerEnemyAbove_Warns()     // S-E1(enemy 20)-E2(enemy 10)-BOSS, floors 4, E1 ép 1, E2 ép 2 ⇒ Warnings có "E2" và "E1"
[Test] public void Assign_BuffBetweenEnemies_StillWarns() // E1(20, tầng1)-B(buff, tầng1)-E2(10, tầng2) ⇒ cảnh báo E2/E1
[Test] public void Assign_SameInputSameResult()        // gọi 2 lần ⇒ dictionary bằng nhau
```

- [ ] **Step 2: Chạy, xác nhận FAIL** — `ut.sh HeroTower.Tests.GraphToMap.FloorAssignerTests` ⇒ compile fail.
- [ ] **Step 3: Viết `FloorAssigner.Assign(GraphSpec) -> FloorResult`** theo luật trên.
- [ ] **Step 4: Chạy, xác nhận PASS.**
- [ ] **Step 5: Liệt kê file.**

---

### Task 3: Mô hình lưới + kiểm luật (`TerrainPlan`)

**Files:**
- Create: `Assets/_Game/Scripts/ToolEditor/Editor/GraphToMap/TerrainPlan.cs`
- Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/GraphToMap/TerrainPlanTests.cs`

**Interfaces:**
- Produces:
  ```csharp
  public enum PlanCellKind { Floor, Node, Stair }
  public sealed class PlanCell { public int Floor; public PlanCellKind Kind; public int Zone = -1; public string NodeLabel;
      public Vector2Int StairUp; } // StairUp: hướng đi lên (1,0) hoặc (0,1), chỉ khi Kind == Stair; Floor = tầng chân thang
  public sealed class TerrainPlan {
      public Dictionary<Vector2Int, PlanCell> Cells = new();
      public Dictionary<string, List<Vector2Int>> NodeCells = new();          // 1 ô, hoặc 4 ô (phòng 2×2)
      public Dictionary<(string a, string b), List<Vector2Int>> Routes = new(); // ô nối tiếp từ ô node a tới ô node b, gồm cả hai đầu
      public List<(Vector2Int a, Vector2Int b)> FenceEdges = new();           // cạnh chung giữa hai khu khác nhau cùng tầng
      public static int Depth(Vector2Int c) => c.x + c.y;
      public static int Side(Vector2Int c) => c.x - c.y;
      public void BuildZones();               // gán Zone + điền FenceEdges
      public void FillFloors();               // "Lấp sàn" (spec §7.5)
      public List<string> Validate();         // rỗng = hợp lệ
  }
  ```

Luật `Validate` (mỗi vi phạm một chuỗi tiếng Việt chỉ rõ ô / cạnh):
1. Mỗi route là chuỗi ô kề nhau theo `(±1,0)`/`(0,±1)`, bắt đầu trong `NodeCells[a]`, kết thúc trong `NodeCells[b]`.
2. Bước giữa hai ô liên tiếp của route: cùng tầng; hoặc đi vào ô `Stair` / ra khỏi ô `Stair` đúng hướng: ô Stair tầng `t`, ô trước nó (theo `-StairUp`) tầng `t`, ô sau (theo `+StairUp`) tầng `t+1`. Mọi thay đổi tầng khác ⇒ vi phạm.
3. Một ô không thuộc route của hai khu khác nhau (khu tính bằng `BuildZones`). Ô node chỉ thuộc đúng một node.
4. Luật "sau" (spec §7.1): ô `c` tầng `t`, `d ∈ {(1,0),(0,1)}`, `Cells` có `c+d` với tầng `< t` (ô `Stair` tính tầng chân `t`). Nếu hai ô cùng khu hoặc liên tiếp nhau trên một route ⇒ **vi phạm**. Nếu khác khu ⇒ không phải vi phạm, ghi vào `public List<string> Warnings` của plan (`"Ô (u,v) tầng t che ô phía sau thấp hơn"`).
5. Ô Stair có `StairUp` ∈ {(1,0),(0,1)} (đi lên = về phía sau).

`BuildZones`: hai ô kề nhau cùng tầng, cùng là Floor/Node, và nằm trên route của cùng một cạnh hoặc hai cạnh có chung node cùng tầng ⇒ cùng khu (union-find). Ô Stair là khu riêng. `FenceEdges` = mọi cặp ô kề nhau cùng tầng, khác khu, không phải Stair.

`FillFloors`: lấp ô trống có ≥ 2 cạnh giáp cùng một khu (cùng tầng), lặp tới khi ổn định, **không** lấp ô giáp từ hai khu khác nhau; ô lấp nhận khu và tầng đó. Gọi `BuildZones` lại sau khi lấp.

- [ ] **Step 1: Viết test thất bại** — dựng tay plan nhỏ:

```csharp
[Test] public void Validate_StraightSameFloorRoute_Ok()      // A(0,0) → (1,0) → B(2,0), cùng tầng 0 ⇒ Validate() rỗng
[Test] public void Validate_DiagonalStep_Fails()               // route có bước (1,1) ⇒ 1 vi phạm
[Test] public void Validate_FloorJumpWithoutStair_Fails()      // A tầng 0 (0,0), B tầng 1 (1,0) kề trực tiếp ⇒ vi phạm
[Test] public void Validate_StairUpBackward_Ok()               // A t0 (0,0) → Stair t0 StairUp (1,0) ở (1,0) → B t1 (2,0) ⇒ rỗng
[Test] public void Validate_StairFacingFront_Fails()           // như trên nhưng B ở (-2,0), stair StairUp (-1,0) ⇒ vi phạm
[Test] public void Validate_HigherFloorInFront_Fails()         // ô t1 ở (0,0) và ô t0 ở (1,0) cùng khu nối bằng stair ⇒ vi phạm luật "sau"
[Test] public void Validate_TwoZonesShareCell_Fails()
[Test] public void BuildZones_AdjacentUnlinkedNodes_HaveFence() // A(0,0), B(0,1) cùng tầng, không cạnh ⇒ 2 khu, FenceEdges chứa ((0,0),(0,1))
[Test] public void FillFloors_DoesNotMergeZones()               // hai khu song song cách 1 ô trống ⇒ ô giữa không lấp
```

- [ ] **Step 2: Chạy, xác nhận FAIL.**
- [ ] **Step 3: Viết `TerrainPlan`** theo luật trên.
- [ ] **Step 4: Chạy, xác nhận PASS.**
- [ ] **Step 5: Liệt kê file.**

---

### Task 4: Sắp lên lưới (`GridLayouter`)

**Files:**
- Create: `Assets/_Game/Scripts/ToolEditor/Editor/GraphToMap/GridLayouter.cs`
- Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/GraphToMap/GridLayouterTests.cs`

**Interfaces:**
- Consumes: `GraphSpec` (Task 1), `FloorResult` (Task 2), `TerrainPlan` (Task 3).
- Produces:
  ```csharp
  public sealed class LayoutOptions { public int Seed; public int Attempts = 300; public bool FillFloors = true; }
  public sealed class LayoutResult { public TerrainPlan Plan; public List<string> Errors = new(); public float Score; public bool Ok => Errors.Count == 0 && Plan != null; }
  public static class GridLayouter { public static LayoutResult Layout(GraphSpec spec, FloorResult floors, LayoutOptions options); }
  ```

Cách làm (spec §7; thuật toán cụ thể builder tự quyết, đây là gợi ý đủ để bắt đầu):
- **Đặt node:** độ sâu mục tiêu `Depth` tăng theo tầng (mỗi tầng một dải ~3 ô), trong cùng tầng theo `Diagram.x`; `Side` theo thứ hạng `Diagram.y` trong tầng (y nhỏ = trái màn hình = `Side` âm), giãn cách 2 ô. Node `Pinned` giữ đúng ô suy ra từ `Diagram` (`Depth` = `2·x`, `Side` = `2·(y − yGiữa)`, làm tròn để `Depth`,`Side` cùng chẵn lẻ). Node bậc > 4 ⇒ phòng 2×2.
- **Vạch đường:** sắp cạnh theo độ dài ước lượng tăng dần, mỗi cạnh BFS/A* trên lưới, chỉ đi qua ô trống hoặc ô cùng khu (cùng tầng, đã nối cùng nhóm), chèn đủ ô Stair (`|Δtầng|` cái, `StairUp` theo trục đang đi về phía sau) và có chiếu nghỉ 1 ô giữa hai stair liên tiếp.
- **Thử lại:** kẹt thì xáo nhẹ (dịch 1 node không ghim ±1–2 ô, hoặc đổi thứ tự cạnh) bằng `System.Random(options.Seed)`; tối đa `Attempts` lượt. Mỗi bố cục hợp lệ (`plan.Validate()` rỗng) được chấm `Score` = tổng độ dài route + 2·số chỗ rẽ + 3·tổng độ lệch thứ hạng so với sơ đồ + 0.2·diện tích bao; giữ bố cục điểm **thấp nhất**.
- **Thất bại:** `Errors` = `"Không xếp được cạnh {a}–{b} sau {Attempts} lần thử"` (cạnh kẹt nhiều nhất); nếu `E > 3V − 6` thêm `"Sơ đồ không phẳng: không thể vẽ mà không cắt nhau"`. Không ném exception.
- Cuối cùng: `plan.BuildZones()`, nếu `FillFloors` thì `plan.FillFloors()`.

- [ ] **Step 1: Viết test thất bại**

```csharp
[Test] public void Layout_SampleLevel81_Succeeds()   // parse+assign Level81, Layout(seed 1) ⇒ Ok, plan.Validate() rỗng, 13 node, 19 route
[Test] public void Layout_HighDegreeNodeGetsRoom()     // Level81 ⇒ NodeCells["S"].Count == 4; node bậc ≤ 4 ⇒ 1 ô
[Test] public void Layout_GoalIsDeepest()              // Depth(ô đích) ≥ Depth mọi ô node khác
[Test] public void Layout_PinnedNodeKeepsCell()        // BOSS "@ 5,4 !" ⇒ ô của BOSS đúng ô suy ra từ Diagram, qua 3 seed khác nhau
[Test] public void Layout_KeepsSideOrderWithinFloor()  // hai node cùng tầng, Diagram.y 1 và 7 ⇒ Side(node y=1) < Side(node y=7)
[Test] public void Layout_RandomPlanarGraphs_Valid()   // 10 đồ thị từ GenGraphBuilder.Build(new GenRequest{NodeCount = 8..25, Shape = Medium}, new System.Random(seed 1..10)) — phẳng sẵn vì builder không cắt cạnh; chuyển sang GraphSpec (Node_1 = start, node xa Start nhất = boss, còn lại enemy 1, không Diagram) ⇒ Ok và Validate() rỗng cho ≥ 9/10
[Test] public void Layout_K33_ReportsError()           // A1..A3, B1..B3, mọi cạnh Ai–Bj; A1 = start, B1 = boss, còn lại enemy ⇒ !Ok, Errors không rỗng, không exception, chạy < 10 s
[Test] public void Layout_SameSeedSameResult()         // 2 lần cùng seed ⇒ cùng NodeCells và cùng Routes
[Test] public void Layout_Sample_UnderTwoSeconds()     // Stopwatch < 2000 ms
```

- [ ] **Step 2: Chạy, xác nhận FAIL.**
- [ ] **Step 3: Viết `GridLayouter.Layout`.**
- [ ] **Step 4: Chạy, xác nhận PASS** (`ut.sh HeroTower.Tests.GraphToMap`). Nếu `Layout_RandomPlanarGraphs_Valid` < 9/10, chỉnh cách thử lại, **không** hạ ngưỡng test khi chưa hỏi user.
- [ ] **Step 5: Liệt kê file.**

---

### Task 5: Pipeline + hình học (`GraphToMapPipeline`, `GraphToMapConfigSO`)

**Files:**
- Create: `Assets/_Game/Scripts/ToolEditor/Editor/GraphToMap/GraphToMapConfigSO.cs`
- Create: `Assets/_Game/Scripts/ToolEditor/Editor/GraphToMap/GraphToMapPipeline.cs`
- Create (asset): `Assets/_Game/Data/Configs/LevelGenerator/GraphToMapConfig.asset`
- Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/GraphToMap/GraphToMapPipelineTests.cs`

**Interfaces:**
- Consumes: Task 1–4; `GenMap`, `GenNode`, `GenRequest`, `GenGoal`, `LevelGeneratorConfigSO.LoadDefault()`.
- Produces:
  ```csharp
  [CreateAssetMenu(menuName = "HeroTower/Map/Graph To Map Config")]
  public class GraphToMapConfigSO : ScriptableObject {
      public float plateStepX = 2.43f;   // nửa đường chéo ngang của tấm sàn (world), đo từ Level 20 ở Step 1
      public float plateStepY = 1.215f;  // nửa đường chéo dọc
      public float floorHeight = 1.5f;   // world, đo từ Level 20
      public static GraphToMapConfigSO LoadDefault();                 // load đúng asset ở trên
      public Vector3 CellCenter(Vector2Int cell, float floor);        // x = (u−v)·plateStepX, y = (u+v)·plateStepY + floor·floorHeight
  }
  public sealed class GraphToMapOptions { public int Seed = 1; public int? Floors; public bool FillFloors = true; }
  public sealed class GraphToMapResult {
      public ParseResult Parse; public FloorResult Floors; public LayoutResult Layout;
      public GenMap Map; public GenRequest Request; public Dictionary<string, string> NodeIdByLabel = new();
      public Dictionary<(string a, string b), List<Vector3>> Waypoints = new(); // theo Node_N, world
      public List<string> Report = new(); public bool Ok { get; }
  }
  public static class GraphToMapPipeline { public static GraphToMapResult Run(string text, GraphToMapOptions options, GraphToMapConfigSO cfg); }
  ```

Ánh xạ:
- `Node_1` = Start; các node còn lại đánh số theo `(Depth ô node, Side ô node, nhãn)` tăng dần. `NodeIdByLabel[label] = "Node_k"`.
- `GenNode.Cell` = ô node đầu tiên; `Neighbors` theo `Node_k`; `Kind`, `Value` từ `SpecNode`. `GenMap.StartId = "Node_1"`, `GoalId` = id của đích, `Theme = spec.Enemy ?? mặc định theo theme map` (Theme1 ⇒ `EnemyTheme.Goblin`, Theme2 ⇒ `Demon`, Theme3 ⇒ `Skeleton`), `LevelType` theo đích giống Level Generator (Boss ⇒ `LevelType.Boss`, EndRoom ⇒ `Normal`, Princess ⇒ `SaveTheGirl`).
- `GenRequest`: `LevelNumber = spec.Level`, `StartPower = spec.StartPower`, `Theme` như trên, `Goal` theo đích.
- Vị trí node = `CellCenter(tâm các ô node, Floor)`; phòng 2×2 lấy trung bình 4 ô.
- Waypoint cạnh `a→b` = `CellCenter` mỗi ô của route (bỏ ô đầu và ô cuối); ô Stair dùng tầng `t + 0.5`.
- `Report` = lỗi + cảnh báo của parse, floor, layout, cộng dòng `"Cần lan can: N cạnh"` khi `FenceEdges.Count > 0`.

- [ ] **Step 1: Đo hình học từ Level 20** — viết script tạm `docs/superpowers/scripts/ZZ_MeasureLevel20.cs` (Editor, đặt tạm vào `Assets/_Game/Scripts/ToolEditor/Editor/GraphToMap/`, chạy bằng `unity command eval_file`, xoá sau khi đo). Script mở `Assets/_Game/Prefabs/Map/Map_Level20.prefab`, in **world position thật** (không tin tên) của mọi object có `san_grass`/`san_wall`/`san` (L1), `stair5`, `brick_wall1_2`/`brick_wall1_4`, rồi tính: khoảng cách giữa hai tấm sàn kề nhau cùng tầng theo hai trục ⇒ `plateStepX/Y`; chênh y giữa hai tấm sàn hai đầu một `stair5` ⇒ `floorHeight`. Ghi số vào `GraphToMapConfig.asset` và báo lại trong mô tả task. Không đo được (Editor không phản hồi) ⇒ dừng, nhờ user focus Unity.
- [ ] **Step 2: Viết test thất bại**

```csharp
[Test] public void Run_Sample_Ok()                  // Run(Level81, seed 1) ⇒ Ok, Map.Nodes.Count 13, StartId "Node_1", NodeIdByLabel["S"] == "Node_1"
[Test] public void Run_MapCarriesValuesAndKinds()   // node của "BOSS": Kind Boss, Value 28; của "X1_2": BombTrap 4
[Test] public void Run_NeighborsMirrorEdges()       // tổng Neighbors / 2 == 19, đối xứng
[Test] public void Run_WaypointsFollowRoute()       // mỗi cạnh: số waypoint == route.Count − 2; khoảng cách 2 waypoint liên tiếp ≤ 1.01·max(độ dài bước 1 ô)
[Test] public void Run_HigherFloorIsHigherOnScreen() // y(node BOSS) > y(node S)
[Test] public void Run_ParseError_NoMapNoException() // text lỗi ⇒ !Ok, Map == null, Report có lỗi
[Test] public void Run_ReportsWeakerEnemyWarning()  // text Task 2 ca cảnh báo ⇒ Report có dòng cảnh báo
```

- [ ] **Step 3: Chạy, xác nhận FAIL.**
- [ ] **Step 4: Viết `GraphToMapConfigSO` + `GraphToMapPipeline.Run`.**
- [ ] **Step 5: Chạy, xác nhận PASS.**
- [ ] **Step 6: Liệt kê file** (gồm asset config + số đo được).

---

### Task 6: Lưu asset + prefab tạm (sửa nhỏ Level Generator + `GraphToMapSaver`)

**Files:**
- Modify: `Assets/_Game/Scripts/ToolEditor/Editor/LevelGenerator/GenAssetFactory.cs` (`Create`, dòng ~31–38)
- Modify: `Assets/_Game/Scripts/ToolEditor/Editor/LevelGenerator/GenSaver.cs` (`Save` dòng ~29, `BuildPrefab` dòng ~69–150)
- Create: `Assets/_Game/Scripts/ToolEditor/Editor/GraphToMap/GraphToMapSaver.cs`
- Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/GraphToMap/GraphToMapSaverTests.cs`

**Interfaces:**
- Consumes: `GraphToMapResult` (Task 5), `TerrainPlan` (Task 3), `GraphToMapConfigSO` (Task 5).
- Produces (Level Generator, **chỉ thêm tham số tuỳ chọn**, mặc định giữ nguyên hành vi):
  ```csharp
  public static GenAssets Create(GenMap map, GenRequest request, LevelGeneratorConfigSO cfg, Func<GenNode, Vector3> position = null);
  public sealed class GenPrefabExtras { public bool DrawStraightPaths = true; public Action<GameObject, MapGraphSO> Build; }
  public static bool Save(GenVariant v, GenRequest r, LevelGeneratorConfigSO cfg, out string error, string root = "Assets/_Game", bool addressable = true, GenPrefabExtras extras = null);
  ```
  `BuildPrefab` nhận `extras`: bỏ khối "Paths" khi `DrawStraightPaths == false`; gọi `extras.Build(root, graph)` trước `SaveAsPrefabAsset`.
- Produces (GraphToMap):
  ```csharp
  public static class GraphToMapSaver {
      public static List<string> Conflicts(int level, string root = "Assets/_Game");            // = GenSaver.Conflicts
      public static bool Save(GraphToMapResult result, GraphToMapConfigSO cfg, out string error, string root = "Assets/_Game", bool addressable = true);
  }
  ```

`GraphToMapSaver.Save`:
1. `genCfg = LevelGeneratorConfigSO.LoadDefault()`; `assets = GenAssetFactory.Create(map, request, genCfg, n => vị trí đã tính ở Task 5)`; `GenAssetFactory.WriteValues(map, assets, genCfg, level)`.
2. Với mỗi cạnh: `assets.Graph.SetWaypoints(a, b, waypoints)` (world; prefab root đặt tại gốc toạ độ nên world = local).
3. `GenSaver.Save(new GenVariant { Map = map, Assets = assets, Passed = true }, request, genCfg, out error, root, addressable, extras)` với `extras.DrawStraightPaths = false`, `extras.Build` = tạo con `"GraphToMap_Floors"` dưới root; mỗi ô của `Plan.Cells` một `SpriteRenderer` hình thoi tạm (sprite `UI/Skin/UISprite.psd` xoay 45°, scale theo `plateStepX/Y`) tại `CellCenter(ô, tầng)`, tên `Floor_{u}_{v}_T{tầng}` (ô Stair: `Stair_{u}_{v}_T{tầng}`), màu theo tầng (tầng 0 xanh lá nhạt, 1 vàng, 2 cam, 3 đỏ), `sortingOrder = −100 − Depth·10`.
4. Lỗi giữa chừng ⇒ `assets.Destroy()`, trả `false` + `error`.

- [ ] **Step 1: Viết test thất bại** (root tạm `Assets/_Game/ZZ_G2MTest`, `[TearDown]` xoá)

```csharp
[Test] public void Save_Sample_CreatesThreeFiles()       // Run(Level81 đổi "level 981") + Save ⇒ true; 3 file theo GenSaver.Paths(981, Root) tồn tại
[Test] public void Save_GraphHasWaypoints()              // load MapGraphSO: GetWaypoints(Node_1, x) không rỗng cho cạnh có route > 2 ô
[Test] public void Save_PrefabHasFloorsNoStraightPaths() // prefab có con "GraphToMap_Floors" (≥ 13 con), không có con "Paths"
[Test] public void Save_ConfigCarriesPower()             // LevelConfigSO: spawn của node BOSS powerOverride == 28; playerStartPower == 100
[Test] public void Save_ExistingFile_BlocksAll()         // tạo trước Level_981.asset ⇒ Save false, không có MapGraph/prefab mới
```

- [ ] **Step 2: Chạy, xác nhận FAIL.**
- [ ] **Step 3: Sửa `GenAssetFactory.Create` + `GenSaver.Save/BuildPrefab`** (tham số tuỳ chọn như trên; `position ?? (n => GenGraphBuilder.Position(n.Cell, cfg))`).
- [ ] **Step 4: Chạy `ut.sh HeroTower.Tests.LevelGenerator`** ⇒ 50/50 xanh (chứng minh không đổi hành vi).
- [ ] **Step 5: Viết `GraphToMapSaver`.**
- [ ] **Step 6: Chạy `ut.sh HeroTower.Tests.GraphToMap`** ⇒ xanh.
- [ ] **Step 7: Liệt kê file** (ghi rõ 2 file Level Generator bị sửa).

---

### Task 7: Cửa sổ `HeroTower/Map Từ Graph`

**Files:**
- Create: `Assets/_Game/Scripts/ToolEditor/Editor/GraphToMap/GraphToMapWindow.cs`
- Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/GraphToMap/GraphToMapWindowTests.cs`

**Interfaces:**
- Consumes: `GraphToMapPipeline.Run`, `GraphToMapSaver.Save/Conflicts`, `GraphToMapConfigSO.LoadDefault`.
- Produces: `[MenuItem("HeroTower/Map Từ Graph")] public static void Open()`; `internal static string PreviewSummary(GraphToMapResult r)` (chuỗi tóm tắt cho test: số node, số tầng, số cầu thang, số cạnh cần lan can).

Nội dung (spec §10), cửa sổ chỉ gọi Pipeline/Saver, không chứa luật:
- Ô chọn file `.txt` (nút "Chọn file…") **hoặc** `TextArea` dán text; ô `Level` / `Theme` / `Start Power` / `Số tầng` (0 = theo file), `Seed`, toggle "Lấp sàn". Toggle "Lan can ngăn khu" hiện nhưng ghi chú "bước 2" (bước 1 chỉ báo số cạnh). Giá trị form ghi đè dòng khoá trong text.
- Nút **Dựng thử** ⇒ `Run`. Xem trước: vẽ `Plan.Cells` nhìn từ trên xuống bằng `EditorGUI.DrawRect` (ô thoi xoay 45° không bắt buộc, ô vuông theo `(Side, Depth)` là đủ), màu theo tầng như Task 6, ô Stair có mũi tên "▲", ô node ghi nhãn, `FenceEdges` vẽ vạch đỏ.
- Bảng node: Nhãn | Node_N | Loại | Số | Tầng.
- Khung **Báo cáo** = `result.Report` (lỗi đỏ, cảnh báo vàng).
- Nút **Dựng lại (seed khác)** ⇒ `Seed++` rồi `Run`. Nút **Lưu** ⇒ có `Conflicts` thì hiện danh sách và không lưu; không thì `Save`, báo đường dẫn 3 file và nhắc "tự thêm vào LevelDatabase".
- Form lưu vào `EditorPrefs` (khoá tiền tố `HeroTower.GraphToMap.`) để reload không mất text.

- [ ] **Step 1: Viết test thất bại**

```csharp
[Test] public void PreviewSummary_Sample() // Run(Level81) ⇒ chuỗi chứa "13 node", "3 tầng"
[Test] public void Open_DoesNotThrow()      // GraphToMapWindow.Open(); đóng cửa sổ trong finally
```

- [ ] **Step 2: Chạy, xác nhận FAIL.**
- [ ] **Step 3: Viết `GraphToMapWindow`.**
- [ ] **Step 4: Chạy toàn bộ EditMode** — `bash .superpowers/sdd/2026-10-28-level-generator-stage1/ut.sh` (không filter) ⇒ Failed 0. Ghi tổng số test vào báo cáo. Có test fail không thuộc phạm vi (ví dụ LevelSet do user đang sửa Ads) ⇒ báo trung thực, không sửa.
- [ ] **Step 5: Liệt kê file + checklist Play test cho user:**
  1. Mở `HeroTower/Map Từ Graph`, dán mẫu Level 81 (spec §4), đổi level thành số chưa có, bấm Dựng thử: bố cục giống sơ đồ không, BOSS ở sau cùng, tầng hợp lý không.
  2. Bấm Dựng lại vài seed, chọn bản ưng, Lưu.
  3. Mở prefab: sàn tạm theo tầng nằm đúng chỗ node.
  4. Thêm level vào LevelDatabase, Play: nhân vật đi theo dải ô (waypoint), qua ô cầu thang khi đổi tầng.
  5. Báo lại cảm giác để chốt luật trước khi viết plan bước 2 (dựng khối thật).
