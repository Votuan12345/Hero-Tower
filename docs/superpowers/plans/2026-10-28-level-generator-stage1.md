# Level Generator (giai đoạn 1) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Cửa sổ Editor `HeroTower/Level Generator` sinh level thường 1 phase (sơ đồ + entity + số Power + map demo) từ các trường nhập, mô phỏng và chấm điểm từng biến thể, rồi lưu ra `LevelConfigSO` / `MapGraphSO` / prefab chơi được ngay.

**Architecture:** Bộ sinh tạo `GenMap` thuần dữ liệu (graph trên lưới + entity đã lên kế hoạch), sau đó dựng `LevelConfigSO` + `MapGraphSO` **trong bộ nhớ** (`ScriptableObject.CreateInstance`, chưa lưu). Từ hai SO này gọi `BalanceLevelReader.BuildPhase` có sẵn để ra `BalanceLevel`, nhờ vậy mô phỏng dùng đúng code của PowerBalancer. Xếp số = luật vai trò + đọc Power tới từ mô phỏng, lặp vài vòng. Lưu = `AssetDatabase.CreateAsset` chính các SO đó, cộng với một prefab demo.

**Tech Stack:** Unity Editor C# (namespace `HeroTower.Editor.LevelGenerator`), NUnit EditMode tests (namespace `HeroTower.Tests.LevelGenerator`), Odin đã có trong project (không bắt buộc dùng).

**Spec:** `docs/superpowers/specs/2026-10-28-level-generator-design.md`

## Global Constraints

- Code: `Assets/_Game/Scripts/ToolEditor/Editor/LevelGenerator/`. Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/LevelGenerator/`. Không có asmdef, giống PowerBalancer.
- **Không git commit.** User tự commit. Mỗi task kết thúc bằng "để thay đổi trong working tree" và liệt kê file.
- Không sửa hành vi PowerBalancer. Chỉ được đổi `private` → `public` nếu thật sự cần. Toàn bộ test PowerBalancer + EditMode hiện có phải xanh.
- Mọi ngẫu nhiên đi qua `System.Random(seed)`. Mô phỏng dùng `new System.Random(31)` cho từng policy, giống `ZZ_Difficulty.cs`. Cùng request + seed ⇒ cùng kết quả.
- Tên node `Node_1`…`Node_N`. `Node_1` là start và để trống.
- `levelId = N − 1`. Goal → `levelType`: Boss → `LevelType.Boss`, EndRoom → `LevelType.Normal`, Princess → `LevelType.SaveTheGirl`.
- Đường dẫn lưu: `Assets/_Game/Data/Configs/Levels/Level_N.asset`, `Assets/_Game/Data/Configs/Maps/MapGraph_Layout_N.asset`, `Assets/_Game/Prefabs/Map/Map_LevelN.prefab`. Có bất kỳ file nào trong 3 file thì **chặn cả 3**, không ghi gì.
- Không thêm vào LevelDatabase.
- Số Power chỉ ghi bằng `EntityEntry.powerOverride`. RewardRoom dùng `overrideRewardRoomContent` + `rewardRoomRewardsOverride` (powerMode Add = 1) hoặc `rewardRoomAmbushPowerOverride`. Không sửa SO entity.
- Combat thắng khi Power **>** tổng Power node (`ReasonCombatLost` = "Power ≤ tổng Power node"). Mọi số enemy phải ≥ 1.
- Móc cho giai đoạn 3 (spec §12): mọi hàm xếp số nhận `powerIn` làm tham số, không đọc thẳng `StartPower`. "Đích là cửa phase" **chưa** làm ở giai đoạn này. `GenGoal` sẽ thêm `PhaseDoor` ở giai đoạn 3.
- Chạy test: `unity command run_tests --mode EditMode --detach`, rồi `unity job status <id> --format json`. Nếu CLI timeout (Editor không focus), đọc `%USERPROFILE%/AppData/LocalLow/weup/Count and Conquer_ Hero Power/TestResults.xml`.

## Review Focus

1. Bật nhiều cơ chế hơn số node chứa được (ví dụ 7 node + 3 cặp teleport + 2 sương mù): biến thể phải ra **KHÔNG ĐẠT** kèm lý do, không ném exception, không âm thầm bỏ cơ chế. → test ở Task 3.
2. Start Power rất nhỏ (1–2): sau khi làm tròn, không enemy nào = 0, mồi vẫn < Power vào (thắng được). → test ở Task 6.
3. Chỉ một trong 3 file đích đã tồn tại (ví dụ chỉ có prefab): chặn hết, không tạo LevelConfig / MapGraph lẻ. → test ở Task 7.
4. Sương mù / cửa đặt sao cho Lever nằm sau chính nó: phải bị loại ngay lúc đặt; nếu lọt qua thì mô phỏng baseline thua và biến thể KHÔNG ĐẠT. → test ở Task 3.
5. Bấm Generate nhiều lần: SO tạo trong bộ nhớ của lượt trước phải bị `DestroyImmediate`, không rò rỉ, không lưu nhầm. → test ở Task 8 (`Discard`).

---

### Task 1: Model + Config SO

**Files:**
- Create: `ToolEditor/Editor/LevelGenerator/GenModel.cs`
- Create: `ToolEditor/Editor/LevelGenerator/LevelGeneratorConfigSO.cs`
- Test: `ToolEditor/Editor/Tests/LevelGenerator/GenConfigTests.cs`

**Interfaces:**
- Produces (`GenModel.cs`):
  - `enum GenDifficulty { Easy, Normal, Hard, VeryHard }`
  - `enum GenShape { Straight, Medium, Branchy }`
  - `enum GenGoal { Auto, Boss, EndRoom, Princess }`
  - `enum GenRole { None, Bait, Gate, Deep, Blocker, Wall }`
  - `enum GenEntityKind { None, Enemy, Range, Bomber, Boss, Buff, BuffRv, BombTrap, RewardRoom, Ambush, Teleport, Lever, Door, EndRoom, Princess }`
  - `sealed class GenRequest { int LevelNumber; GenGoal Goal; int NodeCount = 18; GenShape Shape = Medium; GenDifficulty Difficulty = Normal; int StartPower = 100; EnemyTheme? Theme; int Teleports = -1; int Fogs = -1; int Doors = -1; int Ranges = -1; int Bombers = -1; int BombTraps = -1; int RewardRooms = -1; int BuffRvs = -1; int Seed; int Variants = 4; }`. Với các số cơ chế: −1 = Tự động, 0 = Tắt, >0 = đúng số đó.
  - `sealed class GenNode { string Id; Vector2Int Cell; List<string> Neighbors; GenEntityKind Kind; GenRole Role; int Value; int TeleportPairId = -1; int LeverTriggerId = -1; List<int> RequiredTriggerIds; }`
  - `sealed class GenFog { List<string> NodeIds; int TriggerId; }`
  - `sealed class GenMap { Dictionary<string, GenNode> Nodes; string StartId = "Node_1"; string GoalId; List<GenFog> Fogs; LevelType LevelType; EnemyTheme Theme; List<string> Failures; bool Failed => Failures.Count > 0; }`
- Produces (`LevelGeneratorConfigSO.cs`, `[CreateAssetMenu(menuName = "HeroTower/Level Generator Config")]`):
  - `[Serializable] class GenKnobs { float gate; float margin; float aboveEntryRatio; float buff; Vector2 trap; Vector2 scoreBand; }`
  - Field `GenKnobs[] knobs` (index = `(int)GenDifficulty`), giá trị mặc định đúng spec §8.2 và §10:

    | | gate | margin | aboveEntryRatio | buff | trap | scoreBand |
    |---|---|---|---|---|---|---|
    | Easy | 0.70 | 1.15 | 0.50 | 0.15 | (0.03, 0.05) | (20, 35) |
    | Normal | 0.80 | 1.08 | 0.65 | 0.10 | (0.05, 0.08) | (35, 50) |
    | Hard | 0.90 | 1.03 | 0.80 | 0.08 | (0.08, 0.12) | (50, 65) |
    | VeryHard | 0.97 | 1.01 | 0.90 | 0.05 | (0.10, 0.15) | (65, 80) |

  - `[Serializable] class GenThemeSet { EnemyTheme theme; EnemyDataSO tier1, tier2, tier3, weakenedBoss; BossEntityDataSO boss; RangeEnemyDataSO range; BomberDataSO bomber; RewardRoomDataSO ambush; DoorDataSO door; }`, field `List<GenThemeSet> themes`.
  - Field: `List<ItemDataSO> buffItems` (Sword/Bow/Armor I–III), `ItemDataSO bombTrap` (`Boom`), `List<TeleportGateDataSO> teleportPairs` (theo thứ tự `TeleportGate_1`, `_1.2`, `_2`, `_2.2`, `_3`, `_3.2`), `LeverDataSO lever`, `EndRoomDataSO endRoom` (`EndRoom_Data_Key_200Coin`), `PrincessDataSO princess`, `List<RewardRoomDataSO> rewardRooms`, `ItemUnlockDatabaseSO unlockDb`, `BalanceConfigSO balanceConfig` (`Data/Configs/PowerBalancer/BalanceConfig.asset`), `MapController referenceMap` (`Map_Level79.prefab`).
  - Field: `int simRuns = 200`, `int maxNumberRounds = 4`, `int maxTuneRounds = 3`, `float cellStepX = 9f`, `float cellStepY = 9f`.
  - Field: `float[] autoChance` = xác suất bật cơ chế ở Tự động, theo thứ tự Teleport, Fog, Door, Range, Bomber, BombTrap, RewardRoom, BuffRv; mặc định `{0.45, 0.15, 0.15, 0.4, 0.3, 0.8, 0.7, 0.8}` *(builder's call, spec §11)*.
  - `public GenKnobs Knobs(GenDifficulty d)`, `public GenThemeSet Theme(EnemyTheme t)`.
  - `[Button] public void FillDefaults()` (editor): tìm SO theo **tên asset** (`AssetDatabase.FindAssets("t:EnemyDataSO Enemy_Goblin_1")`…) cho cả 3 theme; door theme: Skeleton → `Door_Theme3`, Goblin → `Door_Theme1`, Demon → `Door_Theme1` (không có `Door_Theme2`).
- Asset: tạo `Assets/_Game/Data/Configs/LevelGenerator/LevelGeneratorConfig.asset` và chạy `FillDefaults`.

- [ ] **Step 1: Write the failing test** `GenConfigTests`:
  - `Knobs_DefaultsMatchSpec`: `CreateInstance<LevelGeneratorConfigSO>()`; `Knobs(Normal).gate == 0.80f`, `Knobs(Hard).margin == 1.03f`, `Knobs(Easy).scoreBand == new Vector2(20, 35)`.
  - `FillDefaults_FindsGoblinSet`: sau `FillDefaults()`, `Theme(EnemyTheme.Goblin).tier1.name == "Enemy_Goblin_1"`, `.boss.name == "Boss_Goblin"`, `bombTrap.name == "Boom"`, `teleportPairs.Count == 6`, `buffItems.Count == 9`.
- [ ] **Step 2:** Chạy test, mong đợi FAIL (chưa có type).
- [ ] **Step 3:** Viết `GenModel.cs` và `LevelGeneratorConfigSO.cs` theo Interfaces. Tạo asset config + `FillDefaults`.
- [ ] **Step 4:** Chạy test, mong đợi PASS.
- [ ] **Step 5:** Để thay đổi trong working tree (không commit), ghi lại danh sách file.

### Task 2: Sinh sơ đồ trên lưới

**Files:**
- Create: `ToolEditor/Editor/LevelGenerator/GenGraphBuilder.cs`
- Test: `ToolEditor/Editor/Tests/LevelGenerator/GenGraphBuilderTests.cs`

**Interfaces:**
- Consumes: `GenRequest`, `GenMap`, `GenNode`, `GenShape`.
- Produces:
  - `static GenMap GenGraphBuilder.Build(GenRequest request, System.Random rng)`: chỉ có node + cạnh + `GoalId`, chưa có entity.
  - `static Vector3 GenGraphBuilder.Position(Vector2Int cell, LevelGeneratorConfigSO cfg)` = `(cell.x * cellStepX, cell.y * cellStepY, 0)`.
  - `static int GenGraphBuilder.Cycles(GenMap m)` (= số cạnh − số node + 1), `static int Leaves(GenMap m)`, `static Dictionary<string,int> Distances(GenMap m, bool viaTeleports)` (BFS từ Start; teleport nối hai đầu cùng `TeleportPairId`).

Lưới: chỉ dùng ô có `x + y` chẵn. Bước hợp lệ: `(±1, ±1)` (chéo, dài ≈ 12,7) và `(±2, 0)` (ngang, dài 18). Không có cạnh dọc.

Thuật toán (body cụ thể là việc của builder, chỉ cần đạt các ràng buộc):
1. Đường chính: random walk tự tránh từ `(0,0)`, dài `round(N × spine)`. `spine` = 0.6 (Straight) / 0.5 (Medium) / 0.4 (Branchy).
2. Gắn nhánh: lặp chọn một node có sẵn còn ô trống kề, mọc thêm 1 node, cho tới khi đủ N node. Straight ưu tiên mọc từ đầu nhánh (tạo nhánh dài), Branchy ưu tiên mọc từ node có ít cạnh.
3. Thêm vòng: nối các cặp node kề trên lưới chưa nối, tới khi `Cycles` đạt mục tiêu: Straight 0–1, Medium 2–5, Branchy 6–12 (bốc ngẫu nhiên trong khoảng, chặn trên bởi số cặp có thể nối).
4. Mỗi cạnh mới phải qua kiểm tra giao đoạn thẳng với mọi cạnh cũ (trừ cạnh chung đầu mút).
5. Đánh số lại `Node_1` = start, phần còn lại theo BFS. `GoalId` = node có `Distances` lớn nhất; hoà thì lấy node ít cạnh hơn.

- [ ] **Step 1: Write the failing tests** `GenGraphBuilderTests`. Với seed 1..20 và mọi `GenShape`, N ∈ {7, 18, 33}:
  - `Build_HasExactNodeCount`: `m.Nodes.Count == N`.
  - `Build_IsConnected`: `Distances(m,false).Count == N`.
  - `Build_NoSharedCells`: các `Cell` khác nhau từng đôi một.
  - `Build_EdgesAreGridSteps`: mọi cạnh có `|dx|==|dy|==1` hoặc `(|dx|==2 && dy==0)`.
  - `Build_NoCrossingEdges`: không có cặp cạnh nào giao nhau (trừ khi chung đầu mút).
  - `Build_GoalIsFarthest`: `Distances[GoalId] == Distances.Values.Max()`.
  - `Build_StartIsNode1`: `m.StartId == "Node_1"`, và các id là `Node_1..Node_N`.
  - `Build_CyclesMatchShape`: Straight ≤ 1; Branchy ≥ 3 khi N ≥ 18.
  - `Build_SameSeedSameMap`: hai lần `Build(req, new Random(7))` cho cùng `Cell` / `Neighbors` từng node.
  - `Neighbors_AreSymmetric`.
- [ ] **Step 2:** Chạy, mong đợi FAIL.
- [ ] **Step 3:** Viết `GenGraphBuilder` theo thuật toán trên.
- [ ] **Step 4:** Chạy, mong đợi PASS.
- [ ] **Step 5:** Để trong working tree.

### Task 3: Đặt đích, cơ chế và loại entity

**Files:**
- Create: `ToolEditor/Editor/LevelGenerator/GenMechanics.cs`
- Test: `ToolEditor/Editor/Tests/LevelGenerator/GenMechanicsTests.cs`

**Interfaces:**
- Consumes: `GenGraphBuilder.Distances/Leaves`, `GenMap`, `GenRequest`, `LevelGeneratorConfigSO.autoChance`.
- Produces: `static void GenMechanics.Place(GenMap map, GenRequest request, LevelGeneratorConfigSO cfg, System.Random rng)`. Hàm gán `Kind` cho mọi node trừ start, đặt `GoalId`'s kind, `LevelType`, `Theme`, teleport / lever / door / fog. Không xếp được thì thêm chuỗi vào `map.Failures`, không throw.

Luật (spec §7):
- Goal Auto: bốc Boss 50% / EndRoom 30% / Princess 20% (tỉ lệ GD 39/25/13 làm tròn). Goal node: Boss → `Boss`; EndRoom → `EndRoom`; Princess → `Princess`, và enemy kề duy nhất trên đường vào (node bắt buộc gần nhất) thành `Enemy` có vai trò tường ở Task 6.
- Theme null → bốc đều trong 3 theme.
- Số lượng ở Tự động: bốc theo `autoChance` (bật / tắt), rồi lượng = Teleport 1–2 cặp, Fog 1, Door 1, Range 1, Bomber 2, BombTrap 1, RewardRoom 1–2, BuffRv 1.
- Thứ tự đặt: Teleport → Door + Lever → Fog + Lever → Range / Bomber / BombTrap / RewardRoom / BuffRv → Buff ≈ 16% số node → còn lại là Enemy.
- **Teleport:** mỗi cặp 2 node, ít nhất 1 đầu là lá (degree 1), hai đầu cách nhau ≥ 3 bước BFS, `TeleportPairId` = 1,2,3. Entity: `teleportPairs[2(k-1)]` và `[2(k-1)+1]`.
- **Door:** đặt trên một node **bắt buộc** (bỏ node đó thì start không tới được goal), không phải goal. Lever đặt trên node tới được từ start mà không đi qua door. `LeverTriggerId` = `RequiredTriggerIds[0]` = 1, 2…
- **Fog:** một cụm 2–3 node liền nhau, không chứa start, goal, lever của chính nó. Lever tới được mà không đi qua cụm. Trigger id tiếp số sau door.
- Range / Bomber / BombTrap: không đặt ở lá. RewardRoom: ưu tiên node có độ sâu tương đối ≥ 0.6. Teleport đã chiếm thì không đặt gì thêm.
- Không đủ node trống cho các cơ chế bật cứng (>0) → `Failures.Add("Không đủ node cho …")`.

- [ ] **Step 1: Write the failing tests** `GenMechanicsTests` (map từ `GenGraphBuilder.Build`, seed 1..20):
  - `Place_StartEmpty_OthersHaveOneKind`: start `Kind == None`; các node khác `Kind != None`.
  - `Place_GoalKindMatchesGoal`: request Goal = Boss ⇒ `Nodes[GoalId].Kind == Boss` và `LevelType == LevelType.Boss`; tương tự EndRoom → `LevelType.Normal`, Princess → `LevelType.SaveTheGirl`.
  - `Place_TeleportPairs`: `Teleports = 2` ⇒ đúng 4 node Teleport, mỗi `TeleportPairId` xuất hiện 2 lần, mỗi cặp có ít nhất 1 lá.
  - `Place_LeverReachableBeforeDoor`: `Doors = 1` ⇒ bỏ node Door khỏi graph thì goal không tới được (cửa thực sự chặn), và Lever cùng trigger vẫn tới được (Review Focus 4).
  - `Place_FogLeverOutsideFog`: `Fogs = 1` ⇒ Lever của fog không nằm trong `Fog.NodeIds` và tới được khi coi các node fog là tường.
  - `Place_NoRangeBomberTrapOnLeaf`.
  - `Place_TooManyMechanics_Fails`: N = 7, `Teleports = 3`, `Fogs = 2`, `Doors = 2` ⇒ `map.Failed`, có message, không exception (Review Focus 1).
  - `Place_SameSeedSameKinds`.
- [ ] **Step 2:** Chạy, mong đợi FAIL.
- [ ] **Step 3:** Viết `GenMechanics.Place`.
- [ ] **Step 4:** Chạy, mong đợi PASS.
- [ ] **Step 5:** Để trong working tree.

### Task 4: Dựng SO trong bộ nhớ + BalanceLevel

**Files:**
- Create: `ToolEditor/Editor/LevelGenerator/GenAssetFactory.cs`
- Test: `ToolEditor/Editor/Tests/LevelGenerator/GenAssetFactoryTests.cs`

**Interfaces:**
- Consumes: `GenMap`, `LevelGeneratorConfigSO`, `BalanceLevelReader.BuildPhase(LevelConfigSO, MapGraphSO, BalanceMapSource, int, BalanceIssues)`, `MapGraphSO.AddOrUpdateNode / AddConnection`.
- Produces:
  - `sealed class GenAssets { LevelConfigSO Config; MapGraphSO Graph; BalanceMapSource MapSource; void Destroy(); }`. `Destroy()` gọi `DestroyImmediate` cho các SO chưa lưu (bỏ qua nếu `AssetDatabase.Contains`).
  - `static GenAssets GenAssetFactory.Create(GenMap map, GenRequest request, LevelGeneratorConfigSO cfg)`: tạo SO trong bộ nhớ, `levelId = LevelNumber − 1`, `playerStartNodeId = "Node_1"`, `playerStartPower`, `enemyTheme`, `levelType`, `mapGraphSO`, một `NodeSpawnConfig` cho mỗi node có `Kind != None`, mỗi config một `EntityEntry`.
  - `static void GenAssetFactory.WriteValues(GenMap map, GenAssets assets)`: ghi lại `GenNode.Value` vào `powerOverride` (Buff / BuffRv / BombTrap: dùng `powerOverride`; RewardRoom: `overrideRewardRoomContent = true`, `rewardRoomContentModeOverride = Rewards`, `rewardRoomRewardsOverride = [{powerMode Add(1), value}]`; Ambush: `rewardRoomContentModeOverride = EnemyAmbush`, `rewardRoomAmbushPowerOverride = value`).
  - `static BalanceLevel GenAssetFactory.ToBalance(GenAssets assets, BalanceIssues issues)`: `new BalanceLevel { Root = assets.Config, StartPower = …, Phases = { BuildPhase(...) } }`.
  - `static EntityDataSO GenAssetFactory.PickData(GenNode node, GenMap map, LevelGeneratorConfigSO cfg, int levelNumber)`. Enemy chọn tier theo thứ hạng `Value` trong level: hạng < 0.4 → tier1, < 0.85 → tier2, còn lại tier3; Blocker → `weakenedBoss`. Buff tier theo hạng giá trị (I / II / III theo tam phân vị), chỉ lấy item có `unlockDb.GetUnlockLevel(id)` trong khoảng `1..levelNumber`. `PickData` được gọi lại trong `WriteValues` vì tier phụ thuộc số.
  - `EntityEntry` cho BuffRv: `requireRewardedAd = true`. Teleport: `teleportPairId`. Lever: `leverTriggerId`. Door: `requiredTriggerIds`.
- Fog: `MapSource.Fogs.Add((nodeIds, new List<int>{triggerId}))`. `MapSource.NodeIds` = toàn bộ id.

- [ ] **Step 1: Write the failing tests** `GenAssetFactoryTests` (map ở Task 3, seed 3, mọi cơ chế = 1):
  - `Create_OneSpawnPerNonEmptyNode`: `Config.spawnConfigs.Count == Nodes.Count(k != None)`, mỗi `entities.Count == 1`, không có spawn cho `Node_1`.
  - `Create_GraphMatchesMap`: `Graph.Nodes.Count == N`, `HasConnection(a,b)` đúng với mọi cạnh, `localPosition == GenGraphBuilder.Position(cell)`.
  - `ToBalance_NoErrors`: `issues.Errors` rỗng; `level.Phases[0].Nodes.Count == N`; node goal `IsGoal(levelType)` đúng.
  - `ToBalance_FogApplied`: node trong fog có `FogTriggerIds` chứa trigger.
  - `PickData_RespectsUnlock`: `levelNumber = 1` thì không chọn item có unlock > 1.
  - `WriteValues_RewardRoomUsesAdd`: RewardRoom có `rewardRoomRewardsOverride[0].powerMode == Add` (giá trị enum = 1).
  - `Destroy_RemovesInstances`: sau `Destroy()`, `assets.Config == null` (Unity null).
- [ ] **Step 2:** Chạy, mong đợi FAIL.
- [ ] **Step 3:** Viết `GenAssetFactory`.
- [ ] **Step 4:** Chạy, mong đợi PASS.
- [ ] **Step 5:** Để trong working tree.

### Task 5: Mô phỏng + điểm khó

**Files:**
- Create: `ToolEditor/Editor/LevelGenerator/GenScorer.cs`
- Test: `ToolEditor/Editor/Tests/LevelGenerator/GenScorerTests.cs`

**Interfaces:**
- Consumes: `BalanceRunSimulator.Run(BalanceLevel, in BalanceRunOptions, BalanceConfigSO, Random)`, `BalanceProgression.Ceiling(BalancePhase)`, `BalanceRunResult.ArrivalPower / Trace / Won`.
- Produces:
  - `sealed class GenScore { float WinSensible, WinGreedy, WinRandom; float? Margin; int Score; Dictionary<string,int> ArrivalMin; Dictionary<string,int> ArrivalMedian; }`. Key của arrival = `BalanceNode.Key` ("0:Node_5").
  - `static GenScore GenScorer.Evaluate(BalanceLevel level, BalanceConfigSO config, int runs)`.
  - `static int GenScorer.Formula(float ws, float wg, float wr, float? margin)`: bê nguyên `difficulty_rows.py`:
    ```
    blocked = ws == 0
    tight = blocked ? 1 : margin == null ? 0 : clamp01((1.3 - margin) / 0.3)
    score = round(100 * (0.35*(1-ws) + 0.30*(1-wr) + 0.25*tight + 0.10*(1-wg)))
    ```
- Cách chạy: mỗi policy Sensible / Greedy / Random dùng `rng = new Random(31)`, `options = { Policy, TraverseCleared = true, Bomb = TakeHitAfterCombat }`, chạy `runs` lượt. Arrival min / median của **mọi node** lấy từ `ArrivalPower` của lượt Sensible + Random. Margin = arrival min (Sensible) tại ceiling / `ceiling.Value`, giống `ZZ_Difficulty.cs`.

- [ ] **Step 1: Write the failing tests** `GenScorerTests`:
  - `Formula_MatchesPython`: `Formula(1,1,1,1.3f) == 0`; `Formula(0,0,0,null) == 100`; `Formula(1,1,0.5f,1.0f) == round(100*(0.15+0.25)) == 40`.
  - `Evaluate_TrivialLevelWins`: level dựng bằng `BalanceTestLevels` có sẵn (hoặc dựng tay: start 10 → enemy 5 → boss 12) ⇒ `WinSensible == 1`, `ArrivalMin["0:<boss>"] == 15`.
  - `Evaluate_IsDeterministic`: gọi 2 lần ⇒ cùng `Score`.
- [ ] **Step 2:** Chạy, mong đợi FAIL.
- [ ] **Step 3:** Viết `GenScorer`.
- [ ] **Step 4:** Chạy, mong đợi PASS.
- [ ] **Step 5:** Để trong working tree.

### Task 6: Vai trò + xếp số + vòng chỉnh, ghép thành `LevelGenerator.Generate`

**Files:**
- Create: `ToolEditor/Editor/LevelGenerator/GenRoles.cs`
- Create: `ToolEditor/Editor/LevelGenerator/GenNumbers.cs`
- Create: `ToolEditor/Editor/LevelGenerator/LevelGenerator.cs`
- Test: `ToolEditor/Editor/Tests/LevelGenerator/GenRolesTests.cs`, `GenNumbersTests.cs`, `LevelGeneratorTests.cs`

**Interfaces:**
- Consumes: mọi thứ từ Task 2–5, `BalanceProgression.MandatoryEnemyNodes(BalancePhase)`.
- Produces:
  - `static void GenRoles.Assign(GenMap map, BalancePhase phase)`: gán `GenRole` cho node `Enemy / Range / Bomber / Boss` (spec §8.1):
    - **Wall:** node goal có enemy (Boss). Level EndRoom / Princess: node bắt buộc gần goal nhất trong `MandatoryEnemyNodes`.
    - **Blocker:** các node bắt buộc còn lại kề trên đường vào Wall (node cuối trước Wall trên mỗi đường).
    - **Bait:** tới được từ start mà không phải qua node enemy nào khác.
    - **Gate:** enemy đầu tiên (theo BFS) sau một node có ≥ 3 cạnh, không phải Bait.
    - **Deep:** còn lại.
  - `static void GenNumbers.Initial(GenMap map, int powerIn, GenKnobs k, System.Random rng)`: số khởi đầu, chưa có mô phỏng. Enemy = `powerIn × (0.5 + 0.4·rng)` cho Bait, `powerIn × (1 + độ sâu tương đối)` cho phần còn lại. Buff = `k.buff × powerIn`.
  - `static bool GenNumbers.Refine(GenMap map, GenScore s, int powerIn, GenKnobs k, System.Random rng)`: đặt lại số theo arrival, trả `true` nếu có node đổi > 5%.
  - `sealed class GenVariant { int Seed; GenMap Map; GenAssets Assets; GenScore Score; bool Passed; List<string> Reasons; }`
  - `static List<GenVariant> LevelGenerator.Generate(GenRequest request, LevelGeneratorConfigSO cfg)`: biến thể i dùng seed `request.Seed + i`.
  - `static void LevelGenerator.Discard(IEnumerable<GenVariant> variants)` → `Assets.Destroy()` từng cái.

Quy tắc `Refine` (`a` = ArrivalMin, `m` = ArrivalMedian của node; node chưa có arrival dùng `powerIn`; mọi số làm tròn nguyên, tối thiểu 1):
```
Bait    = clamp(powerIn × U(0.5,0.9), 1, powerIn − 1)
Gate    = k.gate × a
Deep    = U(0.10,0.40) × m, nhưng nếu node nằm trong top aboveEntryRatio (theo độ sâu) thì max(Deep, powerIn × 1.1)
Blocker = min(0.95 × a, max(mọi enemy khác) × 1.1)   // lớn nhất trừ Wall
Wall    = a / k.margin  (ArrivalMin của Wall lấy theo Sensible)
Bomber  = clamp(0.5 × a, maxBait + 1, a − 1)   // Bomber không cộng Power; maxBait = Bait lớn nhất
Range   = Power như enemy theo vai trò của nó; rangeAttackDamageOverride = U(k.trap.x, k.trap.y) × m
Buff    = k.buff × m ; BuffRv = round(1.4 × trung bình Buff thường), tối thiểu Buff lớn nhất + 1
BombTrap / Ambush = U(k.trap.x, k.trap.y) × m
RewardRoom (Add) = k.buff × m
```

Vòng trong `Generate` cho mỗi biến thể:
```
map = GenGraphBuilder.Build → GenMechanics.Place; if map.Failed → variant KHÔNG ĐẠT (Reasons = map.Failures)
assets = GenAssetFactory.Create; GenNumbers.Initial; WriteValues
repeat maxNumberRounds:  level = ToBalance; s = GenScorer.Evaluate; GenRoles.Assign (lần đầu); if !Refine(...) break; WriteValues
repeat maxTuneRounds:    s = Evaluate; if s.Score in band && s.WinSensible == 1 → break
                         nhích knob tạm của biến thể: dễ quá → gate += 0.03, margin −= 0.02; khó quá → ngược lại; Refine; WriteValues
Passed = issues.Errors rỗng && s.WinSensible == 1 && Score ∈ k.scoreBand
Reasons: ghi rõ cái nào không đạt ("Baseline thắng 87%", "Điểm 58 ngoài 35–50", lỗi reader…)
```

- [ ] **Step 1: Write the failing tests**
  - `GenRolesTests.Assign_LinearBossLevel`: start → A → B(hub, 3 cạnh) → C → Boss, và B → D (lá). Mong đợi A = Bait, C = Gate, Boss = Wall.
  - `GenRolesTests.Assign_EndRoomWallIsLastMandatory`.
  - `GenNumbersTests.Refine_TinyStartPower`: `powerIn = 2` ⇒ mọi enemy ≥ 1, Bait < 2 (Review Focus 2).
  - `GenNumbersTests.Refine_WallFromArrival`: `a(wall) = 1080`, `margin = 1.08` ⇒ `Wall == 1000`.
  - `GenNumbersTests.Refine_BuffRvAboveBuff`: mọi BuffRv > mọi Buff thường, và ≤ 1.6 × Buff thường lớn nhất.
  - `LevelGeneratorTests.Generate_ReturnsRequestedVariants`: `Variants = 3` ⇒ 3 biến thể, seed liên tiếp.
  - `LevelGeneratorTests.Generate_PassedImpliesBaselineAndBand`: với 18 node, Normal, seed 1..5: mọi biến thể `Passed` có `WinSensible == 1` và `Score` trong `(35,50)`; biến thể không Passed có `Reasons.Count > 0`.
  - `LevelGeneratorTests.Generate_SameSeedSameNumbers`: hai lần Generate ⇒ cùng `Value` từng node.
  - `LevelGeneratorTests.Generate_AtLeastOnePassPerDifficulty`: mỗi `GenDifficulty`, seed 1..8, 18 node, Medium ⇒ có ít nhất 1 biến thể Passed. (Đây là test hiệu chỉnh: nếu đỏ thì chỉnh luật `Refine` / knob, **không** nới test.)
- [ ] **Step 2:** Chạy, mong đợi FAIL.
- [ ] **Step 3:** Viết `GenRoles`, `GenNumbers`, `LevelGenerator`.
- [ ] **Step 4:** Chạy, mong đợi PASS. Đo thời gian `Generate` (4 biến thể × 25 node) và ghi vào báo cáo task. Mục tiêu vài giây; nếu chậm thì hạ `simRuns`.
- [ ] **Step 5:** Để trong working tree.

### Task 7: Lưu asset + prefab demo

**Files:**
- Create: `ToolEditor/Editor/LevelGenerator/GenSaver.cs`
- Test: `ToolEditor/Editor/Tests/LevelGenerator/GenSaverTests.cs`

**Interfaces:**
- Consumes: `GenVariant`, `GenAssets`, `LevelGeneratorConfigSO.referenceMap`.
- Produces:
  - `static (string level, string graph, string prefab) GenSaver.Paths(int levelNumber, string root = "Assets/_Game")`.
  - `static List<string> GenSaver.Conflicts(int levelNumber, string root = "Assets/_Game")`: trả các đường dẫn đã có file.
  - `static bool GenSaver.Save(GenVariant v, GenRequest r, LevelGeneratorConfigSO cfg, out string error, string root = "Assets/_Game")`. Có conflict hoặc `!v.Passed` ⇒ `false` + error, **không tạo file nào**.
- Thứ tự lưu:
  1. `CreateAsset(Graph)`.
  2. Dựng prefab: root `Map_LevelN` + `MapController`; con `Nodes/Node_k` (Transform `localPosition` = graph position, `MapNode` set `nodeId` + `clusterStep = 0.3` qua `SerializedObject`, `CircleCollider2D` radius = radius của node đầu tiên trong `referenceMap`). PowerDisplay: `PrefabUtility.InstantiatePrefab(powerDisplayPrefab của referenceMap)` làm con, rồi `node.AssignPowerDisplay`. `MapController.allNodes`, `powerDisplayPrefab` qua `SerializedObject`. Con `Paths/` có một `LineRenderer` cho mỗi cạnh. Con `Fogs/` có `FogArea` + `SetCoveredNodesEditor`, `SetRequiredTriggerIdsEditor`, `SetTileVisualsEditor` (một `SpriteRenderer` vuông cho mỗi node bị phủ, `cell` = `GenNode.Cell`); `fogAreas` của MapController. Lưu bằng `PrefabUtility.SaveAsPrefabAsset`.
  3. Graph: gán `mapPrefabEditor` qua `SerializedObject`, rồi gọi private `CopyEditorPrefabToAddressableRef` bằng reflection để không chép lại logic Addressables.
  4. `CreateAsset(Config)`, `SaveAssets`.
- Các test dùng `root` = một thư mục tạm `Assets/_Game/ZZ_GenTest` và xoá trong TearDown.

- [ ] **Step 1: Write the failing tests** `GenSaverTests`:
  - `Paths_FollowConvention`: `Paths(81)` == `("Assets/_Game/Data/Configs/Levels/Level_81.asset", "Assets/_Game/Data/Configs/Maps/MapGraph_Layout_81.asset", "Assets/_Game/Prefabs/Map/Map_Level81.prefab")`.
  - `Conflicts_Level79Exists`: `Conflicts(79)` chứa đường dẫn `Level_79.asset` và `Map_Level79.prefab`.
  - `Save_BlocksWhenOnlyPrefabExists`: trong root tạm, tạo sẵn đúng file prefab ⇒ `Save == false`, file `Level_N.asset` và `MapGraph_Layout_N.asset` **không** tồn tại (Review Focus 3).
  - `Save_RefusesNotPassed`.
  - `Save_ThenReaderRoundTrip`: lưu một biến thể Passed vào root tạm, rồi `BalanceLevelReader.Read(savedConfig, null, issues, includeRelics:false)` ⇒ `issues.Errors` rỗng, số node bằng nhau, giá trị enemy bằng nhau từng node.
  - `Save_PrefabNodesMatchGraph`: mọi `MapNode` trong prefab có `transform.localPosition == graph.GetNodeData(id).localPosition`; `graph.MapPrefabEditor != null`.
- [ ] **Step 2:** Chạy, mong đợi FAIL.
- [ ] **Step 3:** Viết `GenSaver`.
- [ ] **Step 4:** Chạy, mong đợi PASS.
- [ ] **Step 5:** Để trong working tree.

### Task 8: Cửa sổ Level Generator + nghiệm thu

**Files:**
- Create: `ToolEditor/Editor/LevelGenerator/LevelGeneratorWindow.cs`
- Test: `ToolEditor/Editor/Tests/LevelGenerator/LevelGeneratorWindowTests.cs`

**Interfaces:**
- Consumes: `LevelGenerator.Generate / Discard`, `GenSaver.Conflicts / Save`, `LevelGeneratorConfigSO`.
- Produces: `[MenuItem("HeroTower/Level Generator")]` `LevelGeneratorWindow : EditorWindow`.
  - Bên trái: form có mọi trường của `GenRequest` (mục cơ chế là dropdown Tắt / Tự động / số), ô Config (mặc định load `LevelGeneratorConfig.asset`), nút 🎲 seed, nút **Generate**.
  - Bên phải: tab cho mỗi biến thể. Mỗi tab vẽ sơ đồ (vòng tròn ở `Position(cell)` đã scale vào khung, màu theo `Kind`, chữ = `Value`) cùng nhãn ĐẠT / KHÔNG ĐẠT, Score, `WinSensible`, Reasons, và bảng node (Id, Kind, Role, Value, ArrivalMin, ArrivalMedian).
  - Nút **Lưu**: disable nếu biến thể không Passed. Có conflict thì hiện danh sách conflict ngay dưới ô Số level.
  - Mỗi lần Generate mới, cũng như `OnDisable`, gọi `LevelGenerator.Discard` cho các biến thể cũ.
- Tách logic để test được: `internal void SetVariants(List<GenVariant> v)` (gọi Discard cho bộ cũ trước khi gán).

- [ ] **Step 1: Write the failing test** `LevelGeneratorWindowTests.SetVariants_DiscardsPrevious`: `SetVariants(a)` rồi `SetVariants(b)` ⇒ `a[0].Assets.Config == null` (Review Focus 5).
- [ ] **Step 2:** Chạy, mong đợi FAIL.
- [ ] **Step 3:** Viết `LevelGeneratorWindow`.
- [ ] **Step 4:** Chạy toàn bộ EditMode: test LevelGenerator + PowerBalancer + phần còn lại đều PASS (trừ các test đỏ sẵn từ trước, ví dụ `LevelSet OrganicConversionJson_LocksNormal`; ghi rõ trong báo cáo).
- [ ] **Step 5: Kiểm tay trong Editor.** Mở cửa sổ, sinh Level 81 (18 node, Medium, Normal), Lưu, bấm Play vào level đó qua `PlayDataEditor` (hoặc cách user hay test) và xác nhận đi được tới đích. Bấm **Validate Config** trên `Level_81.asset`: Console không có warning / error (spec §9.2). Sau đó xoá 3 file test, trừ khi user muốn giữ.
- [ ] **Step 6:** Để trong working tree. Viết `docs/superpowers/summaries/LevelGenerator_Summary_1.md` gồm: file đã tạo, số test, thời gian Generate, việc còn mở cho giai đoạn 2.
