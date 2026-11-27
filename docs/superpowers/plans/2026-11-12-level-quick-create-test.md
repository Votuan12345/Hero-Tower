# Tạo nhanh level + Test nhanh — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Thêm 2 tab "Tạo nhanh" và "Test" vào Level Authoring: tạo khung Level/MapGraph/MapLayout/prefab có ref sẵn, và Play thẳng một LevelConfig trong Editor không ghi save.

**Architecture:** Logic tên/đường dẫn/node ở class C# thuần (`QuickLevelBuilder`), ghi asset ở `QuickLevelCreator`, form ở 2 class tab gọi từ `LevelAuthoringWindow`. Test runtime qua `EditorLevelTestSession` (chỉ `#if UNITY_EDITOR`), tab ghi, `GameManager`/`DataManager` chỉ đọc.

**Tech Stack:** Unity Editor (EditorWindow, AssetDatabase, PrefabUtility, SessionState, EditorSceneManager), NUnit EditMode, UniTask.

**Spec:** `docs/superpowers/specs/2026-11-12-level-quick-create-test-design.md`

## Global Constraints

- Không `git add` / `git commit` — user tự commit. Bỏ mọi bước commit.
- Không asmdef: file tab/builder ở `Assets/_Game/Scripts/ToolEditor/LevelAuthoring/`, bọc toàn file `#if UNITY_EDITOR` (giống `LevelAuthoringWindow.cs`). Test ở `Assets/_Game/Scripts/ToolEditor/Editor/Tests/LevelAuthoring/`, namespace `HeroTower.Tests.LevelAuthoring`. Code namespace `HeroTower.Editor`.
- Mọi đoạn thêm vào runtime (`GameManager`, `DataManager`, session) nằm trong `#if UNITY_EDITOR` và có đúng một dòng comment `// Test nhanh từ Level Authoring (chỉ Editor)`.
- Tên: `Level_{N}`, `MapGraph_Layout_{N}`, `MapLayout_{N}`, `Map_Level{N}`; node `Node_1..Node_K`; `levelId = N − 1`.
- Thư mục mặc định: `Assets/_Game/Data/Configs/Levels`, `Assets/_Game/Data/Configs/Maps`, `Assets/_Game/Data/Configs/Create Map/Map`, `Assets/_Game/Prefabs/Map`. Map mẫu mặc định `Assets/_Game/Prefabs/Map/Map_Level20.prefab`.
- Bước node `(6, 3, 0)` world; `playerStartPower` 2; `playerStartNodeId` `Node_1`; layout `cellWidth 1`, `cellHeight 0.5`.
- EditorPrefs prefix `HeroTower.LevelAuthoring.QuickCreate.`; SessionState prefix `HeroTower.LevelTest.`.
- Không ghi đè file có sẵn; không đụng LevelDatabase, Level Generator, Map Từ Graph. `LevelAuthoringWindow.cs` chỉ thêm enum tab + case + hàm gán config/layout.
- Comment tối thiểu (chỉ chỗ hợp đồng ngầm). Trả lời user tiếng Việt.
- Chạy test: `bash .superpowers/sdd/2026-11-06-graph-to-map-step1/ut.sh <filter>` (từ repo root). Editor không focus dễ timeout → nhờ user focus Unity.

## Review Focus

1. N trùng file với một ô đang tích ☑ → không tạo file nào (kể cả các file không trùng). Test ở Task 2.
2. Ô bỏ tích + file có sẵn của loại khác (vd. graph có sẵn, prefab mới) → prefab mới phải ref đúng graph cũ, graph cũ trỏ `mapPrefabEditor` về prefab mới. Test ở Task 2.
3. K = 1 → 1 node, 0 cạnh, start = Node_1. Test ở Task 1.
4. Session còn sót (đóng Unity giữa Play, hoặc Play thường sau khi test) → Play thường không bị coi là test. Test ở Task 4 (`IsActive` false khi không Play).
5. Thư mục nhập có dấu `/` cuối hoặc chưa tồn tại → đường dẫn không bị `//`, thư mục được tạo. Test ở Task 1 (path) + Task 2 (tạo folder).

---

### Task 1: QuickLevelBuilder (C# thuần)

**Files:**
- Create: `Assets/_Game/Scripts/ToolEditor/LevelAuthoring/QuickLevelBuilder.cs`
- Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/LevelAuthoring/QuickLevelBuilderTests.cs`

**Interfaces:**
- Produces:
  - `enum QuickAssetKind { Level, Graph, Layout, Prefab }`
  - `sealed class QuickLevelFolders { string Level, Graph, Layout, Prefab; static QuickLevelFolders Default(); string Get(QuickAssetKind k); void Set(QuickAssetKind k, string folder); }`
  - `static class QuickLevelBuilder`:
    - `string FileName(QuickAssetKind kind, int level)` → `"Level_81.asset"`, `"MapGraph_Layout_81.asset"`, `"MapLayout_81.asset"`, `"Map_Level81.prefab"`
    - `string AssetPath(string folder, QuickAssetKind kind, int level)` (bỏ `/` hoặc `\` cuối, dùng `/`)
    - `IReadOnlyList<(string id, Vector3 pos)> Nodes(int count, Vector3 step)` — `Node_i` tại `step * (i − 1)`; `count < 1` coi như 1
    - `IReadOnlyList<(string from, string to)> ChainEdges(int count)`
    - `static readonly Vector3 DefaultStep = new(6f, 3f, 0f)`

- [ ] **Step 1: Viết test fail**

```csharp
[Test] public void FileNames_FollowLevelNumber() {
    Assert.AreEqual("Level_81.asset", QuickLevelBuilder.FileName(QuickAssetKind.Level, 81));
    Assert.AreEqual("MapGraph_Layout_81.asset", QuickLevelBuilder.FileName(QuickAssetKind.Graph, 81));
    Assert.AreEqual("MapLayout_81.asset", QuickLevelBuilder.FileName(QuickAssetKind.Layout, 81));
    Assert.AreEqual("Map_Level81.prefab", QuickLevelBuilder.FileName(QuickAssetKind.Prefab, 81));
}
[Test] public void AssetPath_TrimsTrailingSlash() =>
    Assert.AreEqual("Assets/X/Level_5.asset", QuickLevelBuilder.AssetPath("Assets/X/", QuickAssetKind.Level, 5));
[Test] public void Defaults_MatchProjectFolders() {
    var f = QuickLevelFolders.Default();
    Assert.AreEqual("Assets/_Game/Data/Configs/Levels", f.Level);
    Assert.AreEqual("Assets/_Game/Data/Configs/Maps", f.Graph);
    Assert.AreEqual("Assets/_Game/Data/Configs/Create Map/Map", f.Layout);
    Assert.AreEqual("Assets/_Game/Prefabs/Map", f.Prefab);
}
[Test] public void Nodes_StepAlongIsoAxis() {
    var n = QuickLevelBuilder.Nodes(3, QuickLevelBuilder.DefaultStep);
    CollectionAssert.AreEqual(new[] { "Node_1", "Node_2", "Node_3" }, n.Select(x => x.id));
    Assert.AreEqual(new Vector3(12, 6, 0), n[2].pos);
}
[Test] public void SingleNode_NoEdges() {
    Assert.AreEqual(1, QuickLevelBuilder.Nodes(1, QuickLevelBuilder.DefaultStep).Count);
    Assert.AreEqual(0, QuickLevelBuilder.ChainEdges(1).Count);
    Assert.AreEqual(1, QuickLevelBuilder.Nodes(0, QuickLevelBuilder.DefaultStep).Count);
}
[Test] public void ChainEdges_LinkNeighbours() =>
    CollectionAssert.AreEqual(new[] { ("Node_1", "Node_2"), ("Node_2", "Node_3") }, QuickLevelBuilder.ChainEdges(3));
```

- [ ] **Step 2: Chạy `ut.sh HeroTower.Tests.LevelAuthoring` → FAIL (compile: type không có)**
- [ ] **Step 3: Viết `QuickLevelBuilder.cs` theo Interfaces**
- [ ] **Step 4: Chạy lại → 6/6 PASS**

---

### Task 2: QuickLevelCreator (ghi asset + gán ref)

**Files:**
- Create: `Assets/_Game/Scripts/ToolEditor/LevelAuthoring/QuickLevelCreator.cs`
- Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/LevelAuthoring/QuickLevelCreatorTests.cs`

**Interfaces:**
- Consumes: Task 1.
- Produces:
  - `sealed class QuickCreateRequest { int Level; int NodeCount = 1; QuickLevelFolders Folders; HashSet<QuickAssetKind> Create; GameObject ReferenceMap; }`
  - `enum QuickAssetState { New, Exists, Missing }` — New: tích + chưa có; Exists: file đã có (tích → lỗi trùng, bỏ tích → dùng lại); Missing: bỏ tích + chưa có
  - `sealed class QuickCreateResult { bool Ok; List<string> Errors; List<string> Warnings; LevelConfigSO Config; MapGraphSO Graph; MapLayoutSO Layout; GameObject Prefab; }`
  - `static class QuickLevelCreator`:
    - `QuickAssetState State(QuickCreateRequest r, QuickAssetKind k)`
    - `QuickCreateResult Create(QuickCreateRequest r)`

Hành vi `Create`:
- Có bất kỳ kind tích mà `State == Exists` → `Ok=false`, `Errors` liệt kê đường dẫn, **không tạo/sửa gì**.
- Kind bỏ tích + Exists → load asset đó để gán ref; bỏ tích + Missing → ref null + 1 warning.
- Tạo thư mục còn thiếu (đệ quy như `GenSaver.EnsureFolder`).
- Graph mới: `AddOrUpdateNode` theo `Nodes(NodeCount, DefaultStep)`, `AddConnection` theo `ChainEdges`. Graph dùng lại: giữ nguyên node.
- Prefab mới: root `Map_Level{N}` + `MapController`; con `Nodes/<id>` cho **mỗi node của graph đang dùng** (mới hoặc cũ; không có graph → dùng `Nodes(NodeCount)`): `MapNode` (`nodeId`, `clusterStep 0.3`), `CircleCollider2D` (radius lấy từ node đầu tiên của map mẫu, mặc định 3), PowerDisplay của map mẫu (`AssignPowerDisplay`); gán `powerDisplayPrefab`; gọi `FindAllNodes` của MapController (private, gọi qua reflection `BindingFlags.Instance | NonPublic`, như GenSaver gọi `CopyEditorPrefabToAddressableRef`); `SaveAsPrefabAsset`.
- Graph (mới hoặc dùng lại) có prefab → `mapPrefabEditor` = MapController của prefab. Không gán Addressable.
- Config mới: `levelId N−1`, `mapGraphSO`, `playerStartNodeId "Node_1"`, `playerStartPower 2`, `spawnConfigs` rỗng.
- Layout mới: `cellWidth 1`, `cellHeight 0.5`.
- `AssetDatabase.SaveAssets()` cuối.

- [ ] **Step 1: Viết test fail** (root tạm `Assets/_Game/ZZ_QuickTest`, level 981, `[TearDown] AssetDatabase.DeleteAsset(Root)`; helper `Req(int nodes = 1, QuickAssetKind? only = null, QuickAssetKind? except = null)` → folders `Root/Levels|Maps|Layouts|Prefabs`, `Create` = cả 4 / chỉ `only` / cả 4 trừ `except`, `ReferenceMap` = `Map_Level20.prefab`)

```csharp
[Test] public void CreateAll_LinksEverything() {
    var r = QuickLevelCreator.Create(Req(nodes: 4));
    Assert.IsTrue(r.Ok, string.Join("\n", r.Errors));
    Assert.AreEqual(980, r.Config.levelId);
    Assert.AreSame(r.Graph, r.Config.mapGraphSO);
    Assert.AreEqual("Node_1", r.Config.playerStartNodeId);
    Assert.AreEqual(4, r.Graph.Nodes.Count);
    Assert.AreEqual(3, r.Graph.Connections.Count);
    Assert.AreSame(r.Prefab.GetComponent<MapController>(), r.Graph.MapPrefabEditor);
    Assert.AreEqual(4, r.Prefab.GetComponent<MapController>().GetAllNodes().Count());
    Assert.IsNotNull(r.Layout);
    Assert.IsTrue(File.Exists(Root + "/Levels/Level_981.asset"));
}
[Test] public void CheckedExisting_BlocksWholeCreate() {
    QuickLevelCreator.Create(Req(only: QuickAssetKind.Graph));
    var r = QuickLevelCreator.Create(Req());
    Assert.IsFalse(r.Ok);
    Assert.IsFalse(File.Exists(Root + "/Levels/Level_981.asset"));
    Assert.IsFalse(File.Exists(Root + "/Prefabs/Map_Level981.prefab"));
}
[Test] public void UncheckedExisting_GraphReused() {
    var first = QuickLevelCreator.Create(Req(nodes: 2, only: QuickAssetKind.Graph));
    var r = QuickLevelCreator.Create(Req(nodes: 5, except: QuickAssetKind.Graph));
    Assert.IsTrue(r.Ok);
    Assert.AreEqual(first.Graph, r.Graph);
    Assert.AreEqual(2, r.Prefab.GetComponent<MapController>().GetAllNodes().Count());
    Assert.AreSame(r.Prefab.GetComponent<MapController>(), r.Graph.MapPrefabEditor);
}
[Test] public void UncheckedMissing_WarnsAndLeavesNull() {
    var r = QuickLevelCreator.Create(Req(except: QuickAssetKind.Graph));
    Assert.IsTrue(r.Ok);
    Assert.IsNull(r.Config.mapGraphSO);
    Assert.IsNotEmpty(r.Warnings);
}
[Test] public void States_Reported() {
    Assert.AreEqual(QuickAssetState.New, QuickLevelCreator.State(Req(), QuickAssetKind.Level));
    Assert.AreEqual(QuickAssetState.Missing, QuickLevelCreator.State(Req(except: QuickAssetKind.Level), QuickAssetKind.Level));
}
```

- [ ] **Step 2: Chạy `ut.sh HeroTower.Tests.LevelAuthoring` → FAIL (compile)**
- [ ] **Step 3: Viết `QuickLevelCreator.cs`** (kiểm `MapController.FindAllNodes` vẫn là tên đó trước khi dùng reflection; null → lỗi rõ ràng chứ không im lặng)
- [ ] **Step 4: Chạy lại → toàn bộ LevelAuthoring PASS**

---

### Task 3: Tab "Tạo nhanh" + gắn vào Level Authoring

**Files:**
- Create: `Assets/_Game/Scripts/ToolEditor/LevelAuthoring/QuickCreateTab.cs`
- Modify: `Assets/_Game/Scripts/ToolEditor/LevelAuthoringWindow.cs` (enum `AuthoringTab` ~dòng 17; switch trong `OnGUI` ~dòng 227; thêm 1 hàm public)

**Interfaces:**
- Consumes: Task 1–2.
- Produces:
  - `sealed class QuickCreateTab { void Draw(); event Action<QuickCreateResult> Created; }` — tự load/lưu EditorPrefs (`...QuickCreate.Level|Graph|Layout|Prefab|RefMap|Number|Nodes|Create.<Kind>`), nút "Về mặc định".
  - `LevelAuthoringWindow.UseCreatedLevel(LevelConfigSO config, MapLayoutSO layout)` — gán `_levelConfig`, `_mapLayout`, `Repaint()`.
  - Enum thêm `QuickCreate, Test` (thêm **cuối** enum để `[SerializeField] _tab` cũ không lệch).

Form: Level số, Số node (`Mathf.Max(1, …)`), Map mẫu (ObjectField GameObject), 4 dòng `☑ | folder TextField | nút "…" (EditorUtility.OpenFolderPanel → chuyển về đường dẫn "Assets/…") | tên file | trạng thái` (Exists khi tích → chữ đỏ "Đã có — sẽ chặn"; Exists khi bỏ tích → "Dùng file có sẵn"; Missing → vàng "Thiếu — ref để trống"). Nút **Tạo** → `Create`, hiện Errors/Warnings bằng HelpBox; Ok → `Created` event; window gọi `UseCreatedLevel` + `EditorGUIUtility.PingObject(prefab)`.

- [ ] **Step 1: Viết `QuickCreateTab.cs`, thêm enum + case `AuthoringTab.QuickCreate: _quickCreateTab.Draw()` + `UseCreatedLevel`**
- [ ] **Step 2: Chạy `ut.sh` (không filter) → compile OK, toàn bộ EditMode PASS**
- [ ] **Step 3: Kiểm tay qua Unity CLI eval hoặc nhờ user: mở Level Authoring → tab QuickCreate hiện form; đóng/mở lại tool vẫn giữ folder**

---

### Task 4: EditorLevelTestSession + chặn save + GameManager load level test

**Files:**
- Create: `Assets/_Game/Scripts/Gameplay/Level/EditorLevelTestSession.cs`
- Modify: `Assets/_Game/Scripts/Manager/DataManager.cs:52-54`
- Modify: `Assets/_Game/Scripts/Manager/GameManager.cs` (`Start` ~dòng 170; `LoadLevelImmediateAsync` ~dòng 244)
- Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/LevelAuthoring/EditorLevelTestSessionTests.cs`

**Interfaces:**
- Produces (toàn file trong `#if UNITY_EDITOR`, namespace `HeroTower.Level`):
  - `static class EditorLevelTestSession { void Begin(LevelConfigSO config, bool playIntro); void Clear(); bool HasPending { get; } bool IsActive { get; } LevelConfigSO Config { get; } bool PlayIntro { get; } }`
  - Lưu GUID config + intro trong SessionState (`HeroTower.LevelTest.ConfigGuid`, `.PlayIntro`). `HasPending` = có GUID; `IsActive = HasPending && Application.isPlaying && Config != null`.

Sửa runtime (mỗi chỗ `#if UNITY_EDITOR` + comment chuẩn):
- `DataManager.SavePlayerData` / `SaveRelicData`: chuyển sang thân khối, đầu hàm `if (EditorLevelTestSession.IsActive) return;`.
- `GameManager.Start`: sau đoạn ads, `if (EditorLevelTestSession.IsActive) LoadLevel(EditorLevelTestSession.Config.levelId, EditorLevelTestSession.PlayIntro);`
- `GameManager.LoadLevelImmediateAsync`: đầu hàm, nếu `IsActive` → gọi hàm private mới `LoadEditorTestLevelAsync(reuseMapInstance, flowToken)` rồi return. Hàm đó: đảm bảo `_levelLoader` (giống đoạn hiện có), `_currentLevelId = _currentConfigLevelId = config.levelId`, `_rewardRoomKeyTracker.PrepareForLevel(config.levelId)`, `_currentConfig = null`, `await _levelLoader.LoadConfigAsync(config, reuseMapInstance, PlayerSpawnMode.FreshRun, flowToken)`, rồi phần sau giống hệt (`BoosterManager…SetLevelContext`, background, `StartLevel(config, config.levelId)`). Bỏ `LevelSetService.ApplyAtCheckpoint` và `ResolveConfigLevelId`. Để tránh lặp, tách đoạn "sau khi có config" hiện tại thành hàm private `FinishLoadAsync(LevelConfigSO config, int progressLevelId, CancellationToken)` dùng cho cả hai — hành vi đường thường giữ nguyên.

- [ ] **Step 1: Viết test fail**

```csharp
[TearDown] public void TearDown() => EditorLevelTestSession.Clear();
[Test] public void Begin_StoresConfigAndIntro() {
    var cfg = AssetDatabase.LoadAssetAtPath<LevelConfigSO>("Assets/_Game/Data/Configs/Levels/Level_80.asset");
    EditorLevelTestSession.Begin(cfg, true);
    Assert.IsTrue(EditorLevelTestSession.HasPending);
    Assert.AreSame(cfg, EditorLevelTestSession.Config);
    Assert.IsTrue(EditorLevelTestSession.PlayIntro);
}
[Test] public void NotPlaying_IsNotActive() {
    EditorLevelTestSession.Begin(AssetDatabase.LoadAssetAtPath<LevelConfigSO>("Assets/_Game/Data/Configs/Levels/Level_80.asset"), false);
    Assert.IsFalse(EditorLevelTestSession.IsActive);
}
[Test] public void Clear_RemovesPending() {
    EditorLevelTestSession.Begin(AssetDatabase.LoadAssetAtPath<LevelConfigSO>("Assets/_Game/Data/Configs/Levels/Level_80.asset"), false);
    EditorLevelTestSession.Clear();
    Assert.IsFalse(EditorLevelTestSession.HasPending);
}
```

- [ ] **Step 2: Chạy `ut.sh HeroTower.Tests.LevelAuthoring` → FAIL (compile)**
- [ ] **Step 3: Viết session + sửa DataManager + GameManager như trên**
- [ ] **Step 4: Chạy `ut.sh` (không filter) → toàn bộ EditMode PASS**

---

### Task 5: Tab "Test" + vào Play scene Main

**Files:**
- Create: `Assets/_Game/Scripts/ToolEditor/LevelAuthoring/LevelTestTab.cs`
- Modify: `Assets/_Game/Scripts/ToolEditor/LevelAuthoringWindow.cs` (case `AuthoringTab.Test`)

**Interfaces:**
- Consumes: Task 4 `EditorLevelTestSession`.
- Produces: `sealed class LevelTestTab { void Draw(LevelConfigSO current); }` + `[InitializeOnLoad]` static hook đăng ký `EditorApplication.playModeStateChanged` một lần.

Hành vi:
- Field Level Config (mặc định `current` của Authoring; đổi được), toggle "Chạy intro camera" (EditorPrefs `...QuickCreate.TestIntro`), nút **Test** (disable khi đang Play hoặc config null / thiếu `mapGraphSO` → HelpBox lý do), nút **Dừng** khi đang Play (`EditorApplication.isPlaying = false`).
- Test: `AssetDatabase.SaveAssets()`; `EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()` (false → huỷ); `EditorLevelTestSession.Begin`; nhớ `playModeStartScene` cũ vào SessionState (`HeroTower.LevelTest.PrevStartScene`, GUID hoặc rỗng); `playModeStartScene = Main.unity` (`Assets/_Game/Scenes/Main.unity`); `EditorApplication.isPlaying = true`.
- `EnteredEditMode`: nếu `HasPending` → `Clear()` + trả `playModeStartScene` về giá trị cũ.

- [ ] **Step 1: Viết `LevelTestTab.cs` + case trong window**
- [ ] **Step 2: Chạy `ut.sh` (không filter) → toàn bộ EditMode PASS**
- [ ] **Step 3: Play test cùng user (checklist spec §7):** tạo Level 981 (5 node) → đặt 1 quái bằng tab Entities → Test → vào thẳng level, đi + đánh được, Home không che → thắng/thua/Restart vẫn ra level test → Dừng → scene cũ còn nguyên, Play thường vào Home bình thường, save không đổi (so `CurrentLevelId` trước/sau). Nếu Play thẳng Main thiếu manager từ Loading → dừng, báo user. Xoá Level 981 test sau khi xong (hỏi user).

---

## Kết thúc
Báo user: danh sách file mới/sửa, các dòng chạm `GameManager`/`DataManager` (cho chat refactor), kết quả EditMode, checklist Play test. Ghi `docs/superpowers/summaries/QuickLevel_Summary_1.md`.
