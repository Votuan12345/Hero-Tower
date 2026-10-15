# Level Power Balancer Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Editor tool `HeroTower/Power Balancer/Open Tool` đọc level thật (đủ phase), mô phỏng đúng luật runtime, đếm hướng giải chính, đề xuất Power cho Enemy/Boss/Item/RV và Apply vào override của `LevelConfigSO` có Undo.

**Architecture:** Lõi thuần C# (model, map rules, simulator, analyzer, suggester) chạy trên `BalanceLevel` dựng từ asset, test bằng dữ liệu dựng tay. Chỉ Reader / Apply / Window dùng `UnityEditor`. Relic gọi thẳng `RelicRunState` runtime qua `BalanceRelicSession`.

**Tech Stack:** Unity 6000.0.73f1, C#, IMGUI EditorWindow, NUnit EditMode (assembly `Assembly-CSharp-Editor`, không asmdef), relic runtime `HeroTower.Relic`.

**Spec:** `docs/superpowers/specs/2026-10-15-level-power-balancer-design.md` (B1–B17). Prototype tham khảo: `C:\Users\VoTuan\Downloads\PowerBalancer\PowerBalancer\` (đặc biệt `BalanceRelicSession` và `PowerBalanceChecks` — 45 check đã pass trên nhánh này).

## Global Constraints

- Mọi file mới nằm trong `Assets/_Game/Scripts/ToolEditor/Editor/PowerBalancer/` (thư mục Editor → không vào build). Test trong `Assets/_Game/Scripts/ToolEditor/Editor/Tests/PowerBalancer/`, namespace `HeroTower.Tests.PowerBalancer`.
- Namespace code: `HeroTower.Editor.PowerBalancer`. Style theo `Hero Tower/AI_CONTEXT.md`: mỗi lệnh một dòng, early return, `[SerializeField] private`, comment thưa (tiếng Việt như code hiện có), file LF không BOM.
- **Không sửa runtime code** (`Gameplay/`, `Manager/`, `Data/`) và asset dùng chung. Tool chỉ ghi `EntityEntry.powerOverride` và (thao tác riêng) `LevelConfigSO.relicPoolOverride`.
- Override ≤ 0 nghĩa là "dùng giá trị SO" trong runtime → tool không bao giờ ghi giá trị < 1.
- Làm tròn hiệu ứng: `RelicMath.RoundHalfUp` (2.5 → 3, −2.5 → −3).
- Combat: thắng khi Player Power **>** tổng Power node (bằng là thua).
- Goal phase: node có Princess hoặc EndRoom (mọi LevelType); node có Boss chỉ khi `LevelType.Boss`.
- Relic chỉ chạy khi level có ≥ 2 phase.
- Mặc định Config (bản thử, GD chỉnh): `minRouteShare = 0.02`, `exitChance = 0.5`, relic scenario caps `{3, 4}`, Easy `minWinRate = 0.85` và ≥ 3 hướng; level 1 phase Normal 3–5 hướng, Hard 1–2 hướng; level ≥2 phase Normal 3–5 (relic 2), Hard 3 (relic 2); RV ≤ 3 hướng mới/món, OP budget 0–2.
- **Không `git commit` / `git add`** (user tự commit). Bước cuối mỗi task là "Báo file".
- Chạy test: Unity MCP `set_active_instance` 6400 → `refresh_unity` (mode force, compile request) → `read_console` (types error) phải rỗng → `run_tests` (mode EditMode, `test_names` hoặc lọc theo namespace `HeroTower.Tests.PowerBalancer`). Toàn bộ EditMode cũ phải vẫn pass.

## Review Focus

1. **Level thật có node nhiều entity + Lever/Door/Fog cùng lúc** → Reader không chặn; mô phỏng không kẹt vòng lặp vô hạn (giới hạn bước). Test: `Simulator_StepLimit_EndsRunAsStuck` (Task 4).
2. **Mọi enemy bị Lock + baseline không thắng** → Suggest báo lý do, bản nháp không đổi. Test: `SuggestEnemies_AllLockedImpossible_KeepsDraftAndExplains` (Task 7).
3. **Nguồn đổi sau khi Read (GD sửa config/prefab rồi bấm Apply)** → Apply từ chối, yêu cầu Reload. Test: `Apply_SourceChanged_Throws` (Task 9).
4. **Level 1 phase bật Include Relics** → tự tắt relic + ghi Limit, không ném lỗi. Test: `Scenarios_SinglePhase_IgnoresRelicCap` (Task 6).
5. **Multiplier / thưởng tràn int** → lượt đó dừng với lý do "overflow", không crash cả báo cáo. Test: `Simulator_MultiplierOverflow_StopsRunWithReason` (Task 4).

---

### Task 1: Model + Config

**Files:**
- Create: `ToolEditor/Editor/PowerBalancer/BalanceModel.cs`
- Create: `ToolEditor/Editor/PowerBalancer/BalanceConfigSO.cs`
- Test: `ToolEditor/Editor/Tests/PowerBalancer/BalanceModelTests.cs`

**Interfaces:**
- Produces (dùng ở mọi task sau):

```csharp
public enum BalanceEntityKind { Enemy, Boss, Item, Key, RewardRoom, Ambush, Princess, EndRoom, Lever, Door, PhaseDoor, Teleport, Ignored }
public enum BalanceDifficulty { Easy, Normal, Hard }
public enum BalancePolicy { Sensible, Random, Greedy, LowestRisk, NearestGoal }
public enum BalanceBombScenario { TakeHitAfterCombat, Evade }
public enum BalanceRelicPick { Random, BestImmediate }

public sealed class BalanceEntity
{
    public int SpawnIndex;                 // index trong NodeSpawnConfig.entities (đích Apply)
    public BalanceEntityKind Kind;
    public EntityDataSO Data;
    public int Current;                    // giá trị asset lúc Read (power enemy / |value| item)
    public int Value;                      // giá trị nháp
    public bool Locked, IsRv, RvAllowOp;
    public ItemType ItemType;              // hiệu lực (override hoặc SO)
    public bool IsWeapon, IsSword, IsBombTrap;
    public EnemyEnergyTier Tier;
    public int RangedDamage = -1, RangedRadius;   // Range Enemy
    public float BombRadius;                       // Bomber
    public int LeverTriggerId = -1;
    public List<int> RequiredTriggerIds = new();   // Door
    public List<RewardRoomRewardEntry> Rewards = new();
    public int AmbushPower;
    public bool IsNumeric { get; }         // Enemy, Boss, Item (trừ Key)
    public BalanceEntity Clone();
}

public sealed class BalanceNode
{
    public string Id;
    public int Phase;
    public int SpawnConfigIndex = -1;      // index trong LevelConfigSO.spawnConfigs, -1 = node trống
    public bool IsStart;
    public List<string> Neighbors = new();
    public List<BalanceEntity> Entities = new();
    public List<int> FogTriggerIds = new(); // rỗng = không bị Fog; nhiều Fog → gộp (AND)
    public string Key => Phase + ":" + Id;
    public int TotalEnemyPower { get; }    // tổng Value của Enemy/Boss
    public bool HasCombat { get; }
    public bool IsGoal(LevelType levelType);
    public BalanceNode Clone();
}

public sealed class BalancePhase
{
    public int Index;
    public LevelConfigSO Config;
    public LevelType LevelType;
    public string StartNodeId;
    public Dictionary<string, BalanceNode> Nodes = new();
    public BalancePhase Clone();
}

public sealed class BalanceLevel
{
    public LevelConfigSO Root;
    public RelicDatabaseSO Database;
    public int StartPower;
    public List<BalancePhase> Phases = new();
    public List<RelicDataSO> Pool = new();
    public bool IsMultiPhase => Phases.Count >= 2;
    public IEnumerable<BalanceNode> AllNodes { get; }
    public BalanceNode FindNode(string key);
    public BalanceLevel Clone();           // deep: node/entity; giữ reference Root/Database/Config/Data
}

public sealed class BalanceIssues
{
    public List<string> Errors = new(), Warnings = new(), Limits = new();
    public bool HasErrors => Errors.Count > 0;
}

public sealed class BalanceSettings   // trạng thái cửa sổ, [Serializable]
{
    public BalanceDifficulty difficulty = BalanceDifficulty.Normal;
    public int runs = 1000, seed = 31;
    public BalancePolicy policy = BalancePolicy.Sensible;
    public bool traverseCleared = true, includeRelics = true;
    public int relicCap = 5;
    public BalanceRelicPick relicPick = BalanceRelicPick.Random;
    public bool claimRv;
    public BalanceBombScenario bomb = BalanceBombScenario.TakeHitAfterCombat;
    public BalanceSettings Copy();
}
```

- `BalanceConfigSO : ScriptableObject` (`[CreateAssetMenu(menuName = "HeroTower/Power Balancer/Balance Config")]`), các field public như spec §8, với `[Serializable] public class DifficultyTargets { enemyRatio, bossRatioMin, bossRatioMax, buffRatio, debuffRatio, multiplierMin, multiplierMax, singlePhaseRoutesMin/Max, multiPhaseRoutesMin/Max, relicRoutesMin/Max, minWinRate }`, `public DifficultyTargets Get(BalanceDifficulty d)`. Chung: `minRouteShare, exitChance, routeMergeThreshold, relicScenarioCaps (int[]), suggestIterations, enemyRatioStep, rvArrivalBonus, rvNormalItemFactor, rvMaxEnemyRatio, rvMaxTrivialFraction, rvMaxNewRoutes, rvOpBudget, relicLowGain, relicHighGain, dominantShare, dominantMargin, relicTooStrongFactor, relicTooStrongRoutes, deadRouteMinSamples, prettifySignificantDigits, maxStepsPerPhase`. `public static BalanceConfigSO CreateDefault()` trả instance mặc định.

Giá trị mặc định (bản thử, tooltip ghi "bản thử – GD chỉnh"):

| | Easy | Normal | Hard |
|---|---|---|---|
| enemyRatio | 0.6 | 0.8 | 0.9 |
| bossRatio min–max | 0.5–0.7 | 0.75–0.9 | 0.85–0.95 |
| buffRatio / debuffRatio | 0.35 / 0.15 | 0.3 / 0.25 | 0.25 / 0.35 |
| multiplier min–max | 2–3 | 2–3 | 2–2 |
| 1 phase routes | 3–99 | 3–5 | 1–2 |
| ≥2 phase routes / relic | 3–99 / 0–99 | 3–5 / 2–2 | 3–3 / 2–2 |
| minWinRate | 0.85 | 0 | 0 |

Chung: `minRouteShare 0.02, exitChance 0.5, routeMergeThreshold 0.05, relicScenarioCaps {3,4}, suggestIterations 8, enemyRatioStep 0.05, rvArrivalBonus 0.75, rvNormalItemFactor 3, rvMaxEnemyRatio 2, rvMaxTrivialFraction 0.75, rvMaxNewRoutes 3, rvOpBudget 2, relicLowGain 0.1, relicHighGain 0.4, dominantShare 0.6, dominantMargin 0.25, relicTooStrongFactor 0 (0 = tắt), relicTooStrongRoutes 0 (0 = tắt), deadRouteMinSamples 20, prettifySignificantDigits 2, maxStepsPerPhase 200`.

- [ ] **Step 1: Viết test** `BalanceModelTests`:
  - `Node_IsGoal_FollowsRuntimeRule`: node có Princess → goal ở Normal/Boss/SaveTheGirl; EndRoom → goal mọi type; Boss → goal chỉ khi `LevelType.Boss`; Enemy thường → không.
  - `Node_TotalEnemyPower_SumsEnemyAndBoss`: Enemy 30 + Enemy 20 + Princess → 50.
  - `Level_Clone_IsDeep`: đổi `Value` entity ở bản clone không đổi bản gốc; `Root` cùng reference.
  - `Config_Default_MatchesSpec`: `CreateDefault().Get(Easy).minWinRate == 0.85f`, `Get(Normal).singlePhaseRoutesMin == 3 && ...Max == 5`, `Get(Hard).singlePhaseRoutesMin == 1 && ...Max == 2`, `minRouteShare == 0.02f`, `exitChance == 0.5f`, `relicScenarioCaps` = `{3,4}`, `rvMaxNewRoutes == 3`.
- [ ] **Step 2:** Chạy test → FAIL (type chưa có).
- [ ] **Step 3:** Viết `BalanceModel.cs`, `BalanceConfigSO.cs` theo Interfaces.
- [ ] **Step 4:** Chạy test → PASS; console không error.
- [ ] **Step 5: Báo file.**

---

### Task 2: Reader + Validate (đọc level thật)

**Files:**
- Create: `ToolEditor/Editor/PowerBalancer/BalanceLevelReader.cs`
- Test: `ToolEditor/Editor/Tests/PowerBalancer/BalanceLevelReaderTests.cs`

**Interfaces:**
- Consumes: Task 1.
- Produces:

```csharp
public sealed class BalanceMapSource      // dữ liệu thật của prefab, tách ra để test không cần prefab
{
    public List<string> NodeIds = new();
    public List<(List<string> nodeIds, List<int> triggerIds)> Fogs = new();
}

public static class BalanceLevelReader
{
    public static BalanceLevel Read(LevelConfigSO root, RelicDatabaseSO database, BalanceIssues issues);
    public static BalanceMapSource ReadMapSource(MapGraphSO graph, BalanceIssues issues, int phaseIndex); // từ MapGraphSO.MapPrefabEditor
    public static BalancePhase BuildPhase(LevelConfigSO config, MapGraphSO graph, BalanceMapSource map, int phaseIndex, BalanceIssues issues);
    public static BalanceEntityKind Classify(EntityEntry entry, LevelType levelType, out ItemType effectiveType);
}
```

Luật (spec §5.1, B3, B4, B12):
- Phase list: `new PhaseRunState(root).Phases`. `StartPower = root.playerStartPower`. Pool: `root.relicPoolOverride != null ? .Relics : database?.Relics`.
- `ReadMapSource`: `MapPrefabEditor` null → Error. Node: `GetAllNodes()`, rỗng thì `GetComponentsInChildren<MapNode>(true)` (giống `MapController.Initialize`). Id null/trùng → Error. Fog: `GetComponentsInChildren<FogArea>(true)`; đọc field private `coveredNodes` và `requiredTriggerIds` bằng `SerializedObject`.
- `BuildPhase`: chỉ giữ node graph có trong `map.NodeIds` (dư → 1 Warning gộp số lượng); node MapController không có trong graph → Error; neighbors lọc theo NodeIds. Spawn trùng nodeId → Error. Start node không tồn tại → Error. Start node có entity → Warning ("bỏ qua entity ở start").
- `Classify`: `BossEntityDataSO` → Boss; `EnemyDataSO` (gồm Range, Bomber) → Enemy; `ItemDataSO` → Item, riêng itemType hiệu lực Key → Key; `RewardRoomDataSO` (mode hiệu lực theo `overrideRewardRoomContent`) → RewardRoom / Ambush; `PrincessDataSO` → Princess; `EndRoomDataSO` → EndRoom; `LeverDataSO` → Lever; `DoorDataSO` → `isPhaseExit ? PhaseDoor : Door`; `TeleportGateDataSO` → Teleport; `CoinEntityDataSO`, `DecorDataSO`, khác → Ignored.
- Giá trị: Enemy/Boss `Current = entry.GetEffectivePower()`; Item `Current = Mathf.Abs(entry.GetEffectiveValue())`; `IsRv = entry.requireRewardedAd` (RV trên non-item → Warning, bỏ cờ); `IsWeapon = item.IsWeapon`, `IsSword = weaponData.weaponType is Sword or Sword_God`; `IsBombTrap = item.isBombTrap`; `Tier = enemy.energyTier`; Range: `RangedDamage = entry.GetEffectiveRangeAttackDamage()`, `RangedRadius = Mathf.Max(1, awakeAttackRadius)`; Bomber: `BombRadius = entry.GetEffectiveExplosionRadius()`; Lever `entry.GetEffectiveLeverTriggerId()`; Door `entry.GetEffectiveRequiredTriggerIds()`; RewardRoom rewards hiệu lực; Ambush power = override ≥ 0 ? override : `ambushEnemyData` power (theo `RewardRoomDataSO.GetAmbushEnemyPower()` khi không override). `Value = Current`.
- Fog: mỗi Fog thêm `triggerIds` vào `FogTriggerIds` của các node nó che.
- Error thêm: phase không có goal (`IsGoal`); Door yêu cầu trigger không Lever nào trong phase có; Start Power < 1. Warning thêm: Teleport có mặt (bỏ qua), Bomber có mặt (giả định), item `autoCollect` (runtime hiện không dùng cờ này → coi như item thường), timer > 0 (không mô phỏng). Mỗi Warning giới hạn mô phỏng cũng thêm vào `issues.Limits`.

- [ ] **Step 1: Viết test** (dựng `LevelConfigSO`, `MapGraphSO` bằng `ScriptableObject.CreateInstance`, `BalanceMapSource` dựng tay; huỷ trong `[TearDown]`):
  - `BuildPhase_MultiEntityNode_KeepsAllEntities`: node 3 enemy (300/300/100) → 3 entity, `TotalEnemyPower == 700`, không Error.
  - `BuildPhase_BossAndPrincess_SaveTheGirl_IsGoal`.
  - `BuildPhase_PrincessInNormalLevel_IsGoal_NoError` (lỗi prototype "no goal matching level type").
  - `BuildPhase_AmbushRoom_ClassifiedAsAmbush_WithPower`.
  - `BuildPhase_LeverDoorFog_ReadTriggers`: Lever id 1, Door cần {1}, Fog che node X cần {1} → `X.FogTriggerIds == {1}`.
  - `BuildPhase_DoorWithoutLever_IsError`.
  - `BuildPhase_ExtraGraphNodes_IgnoredWithWarning`; `BuildPhase_MapNodeMissingFromGraph_IsError`.
  - `BuildPhase_RvOnEnemy_WarnsAndClearsFlag`.
  - `BuildPhase_NoGoal_IsError`.
- [ ] **Step 2:** Chạy → FAIL.
- [ ] **Step 3:** Viết `BalanceLevelReader`.
- [ ] **Step 4:** Chạy → PASS.
- [ ] **Step 5: Kiểm level thật** bằng `execute_code` (codedom): tìm mọi `LevelDatabaseSO` (`AssetDatabase.FindAssets("t:LevelDatabaseSO")`), đọc list `levels` qua `SerializedObject`, gọi `Read` từng level (lấy type qua `AppDomain.CurrentDomain.GetAssemblies()` + `GetType`). In: tổng level, số level không Error, nhóm Error theo nội dung. Kỳ vọng: không còn Error do multi-entity / goal / ambush / lever / door / fog; Error còn lại chỉ là dữ liệu sai thật — ghi danh sách vào báo cáo task.
- [ ] **Step 6: Báo file** + bảng kết quả Step 5.

---

### Task 3: Luật bản đồ (di chuyển, Door/Fog/Lever, khoảng cách)

**Files:**
- Create: `ToolEditor/Editor/PowerBalancer/BalancePhaseState.cs`
- Test: `ToolEditor/Editor/Tests/PowerBalancer/BalancePhaseStateTests.cs`

**Interfaces:**
- Consumes: Task 1.
- Produces:

```csharp
public sealed class BalancePhaseState
{
    public BalancePhaseState(BalancePhase phase);
    public BalancePhase Phase { get; }
    public string Current { get; set; }
    public bool GoalDone { get; set; }
    public HashSet<string> Consumed { get; }        // id node đã xử lý (start luôn consumed)
    public HashSet<int> ActiveTriggers { get; }
    public bool IsDoorClosed(BalanceNode node);     // có Door thường và chưa đủ trigger
    public bool IsFogged(BalanceNode node);          // FogTriggerIds không rỗng và chưa đủ
    public List<BalanceNode> Choices(bool traverseCleared);
    public int HopDistance(string from, string to); // BFS theo graph thuần (không xét chặn), int.MaxValue nếu không tới
    public static HashSet<string> StaticReachable(BalancePhase phase); // bỏ qua Power, mở Door/Fog theo Lever tới được (lặp tới điểm cố định)
}
```

Luật `Choices` (BFS từ `Current`):
- Node bị Fog hoặc Door đóng: không là lựa chọn, không đi xuyên.
- `PhaseDoor`: là lựa chọn chỉ khi `GoalDone`; không đi xuyên.
- Node chưa consumed có entity tương tác được (không phải chỉ Ignored/Teleport) → lựa chọn; không đi xuyên.
- Node trống / chỉ Ignored / Teleport (bỏ qua theo GD) / Door đã mở → đi xuyên, không là lựa chọn.
- Node consumed → đi xuyên chỉ khi `traverseCleared`.

- [ ] **Step 1: Viết test:**
  - `Choices_TraverseCleared_ReachesBeyondConsumed` và `Choices_Strict_StopsAtConsumed` (s–a(consumed)–enemy).
  - `Choices_ClosedDoor_BlocksUntilLeverTrigger`: thêm trigger 1 → node sau cửa thành lựa chọn.
  - `Choices_FoggedNode_HiddenUntilTriggers` (Fog cần {1,2}: chỉ 1 → vẫn ẩn; đủ → hiện).
  - `Choices_PhaseDoor_OnlyAfterGoal`.
  - `Choices_Teleport_PassThroughOnly`.
  - `HopDistance_CountsGraphEdges` (s–a–b → 2).
  - `StaticReachable_LeverBehindFog_Unreachable`: Lever nằm trong Fog cần chính Lever đó → node sau Door không reachable.
- [ ] **Step 2:** FAIL. **Step 3:** Viết. **Step 4:** PASS. **Step 5: Báo file.**

---

### Task 4: Simulator baseline (không relic) + trace + chữ ký hướng

**Files:**
- Create: `ToolEditor/Editor/PowerBalancer/BalanceRunSimulator.cs`
- Create: `ToolEditor/Editor/PowerBalancer/BalancePlayerPolicy.cs`
- Create: `ToolEditor/Editor/PowerBalancer/BalanceRouteSignature.cs`
- Create: `ToolEditor/Editor/PowerBalancer/BalanceRelicSession.cs` (mọi hàm trong Interfaces của Task 5 **trừ** `Acquire`; bọc `RelicRunState` ngay từ đầu — cap 0 thì không có relic nào, pipeline trả nguyên giá trị)
- Test: `ToolEditor/Editor/Tests/PowerBalancer/BalanceRunSimulatorTests.cs`

**Interfaces:**
- Consumes: Task 1, Task 3. Mọi thay đổi Power trong simulator đi qua `BalanceRelicSession` (chữ ký ở Task 5) để Task 5 chỉ cần thêm popup/Acquire/charged.
- Produces:

```csharp
public struct BalanceRunOptions
{
    public BalancePolicy Policy;
    public bool TraverseCleared;
    public int RelicCap;                    // 0 = không relic
    public BalanceRelicPick RelicPick;
    public bool ClaimAllRv;
    public string OnlyRvKey;                // != null: chỉ nhận RV này
    public BalanceBombScenario Bomb;
    public IReadOnlyList<string> Replay;    // Task 8: đi lại đúng chuỗi node key
    public string DeclineRelicId;           // Task 8: gặp lá này thì không nhận relic nào ở popup đó
}

public sealed class BalanceTraceStep { public int Phase; public string NodeKey; public int Before, After, Energy; public string Effects; }

public sealed class BalanceRunResult
{
    public bool Won;
    public string Reason;
    public int FinalPower;
    public List<int> PhaseEndPower = new();
    public List<string> Relics = new();             // theo thứ tự nhận
    public List<BalanceTraceStep> Trace = new();
    public BalanceRouteSignature Signature;
    public Dictionary<string, int> FirstSeenPower = new();  // node key → Power lần đầu node thành lựa chọn
    public Dictionary<string, (int before, int after)> RvVisits = new();
    public List<string> ForkChoices = new();        // mỗi phase: node chọn ở ngã rẽ đầu tiên (≥2 lựa chọn), dạng "phase:nodeId"
}

public sealed class BalanceRouteSignature
{
    public void AddKill(int phase, string nodeId);
    public void AddBenefit(int phase, string nodeId, int effect, int arrivalPower);
    public void AddRelic(string relicId);
    public string Key(bool includeRelics, float mergeThreshold, string excludeNodeKey = null);
}

public static class BalanceRunSimulator
{
    public static BalanceRunResult Run(BalanceLevel level, in BalanceRunOptions options, BalanceConfigSO config, System.Random rng);
}

public static class BalancePlayerPolicy
{
    public static BalanceNode Choose(List<BalanceNode> choices, BalancePhaseState state, int power, BalancePolicy policy, BalanceConfigSO config, System.Random rng);
    public static bool IsSafe(BalanceNode node, int power);  // dùng cho Sensible
}
```

Luật mô phỏng (theo spec §5.1; đối chiếu `InteractionResolver`, `PlayerInteractionHandler`, `RangeEnemyEntity.ResolveAttackersOnArrival`):
- Mỗi phase: `EnterPhase(p)` của session; `Current = StartNodeId`, start consumed. Lặp tối đa `config.maxStepsPerPhase` bước; vượt → thua, `Reason = "Phase N: vượt giới hạn bước"`. Không còn lựa chọn → thua "kẹt".
- Ghi `FirstSeenPower[node.Key]` khi node lần đầu xuất hiện trong `Choices`.
- Thứ tự tại node: combat (tổng Power; thắng → thưởng = `PreviewKillReward(total)`; commit kill từng enemy) → sau đó entity khác cùng node theo thứ tự: Item (mọi item của node, giống `CollectItems`), Key, Reward Room, Ambush, Lever (bật trigger), Princess/EndRoom/Boss-goal → `GoalDone`. Thua combat / Power ≤ 0 → kết thúc lượt.
- Ambush: `IsSword` đang cầm → không mất Power, kill nguồn Ambush (thưởng 0, chỉ Energy); không → trừ `AmbushPower`, ≤ 0 thua; sống thì địch bị hạ cũng nguồn Ambush.
- Weapon: item `IsWeapon` cập nhật vũ khí đang cầm (`IsSword`) — chỉ vũ khí đầu tiên của node (như runtime `weaponEquipped`).
- RV: nhận khi `ClaimAllRv` hoặc `OnlyRvKey == node.Key`; không nhận thì node consumed, không đổi Power. Ghi `RvVisits`.
- Sau tương tác (trừ khi vào PhaseDoor): Bomber vừa đánh + `Bomb == TakeHitAfterCombat` → `ApplyDamage(power địch, bomb: true)`; rồi Range Enemy còn sống trong `RangedRadius` (HopDistance 1..radius) bắn `RangedDamage` (≥0; −1 → Power địch). Sau đó `Settle()` (Idle).
- Goal: phase cuối → thắng, kết thúc. Phase 1–2: `GoalDone = true`, cửa phase thành lựa chọn; vào cửa → `PhaseEndPower.Add`, sang phase sau.
- Chữ ký: `AddKill` cho node combat thắng; `AddBenefit` cho Buff/Multiplier/RV nhận/Reward Room thưởng (effect = Power sau − trước, arrivalPower = Power trước). `Key(includeRelics, mergeThreshold, excludeNodeKey)`: theo phase, tập kill + tập benefit **sắp xếp**, bỏ benefit có `effect < mergeThreshold × arrivalPower` (khi threshold > 0) và bỏ `excludeNodeKey`; relic sắp xếp, thêm khi `includeRelics`. (Diễn giải B7 "khác biệt nhỏ": loại node hiệu ứng nhỏ khỏi chữ ký — xác định, không phụ thuộc thứ tự gom.)
- Tràn số (`checked` / multiplier > int.MaxValue) → bắt `OverflowException`, lượt thua với `Reason = "overflow"`.

Policy:
- **Sensible**: lọc `IsSafe` (combat: power > total; item DeBuff: power − value > 0; Ambush không kiếm: power − ambush > 0; còn lại an toàn). Nếu có goal/PhaseDoor an toàn trong lựa chọn: với xác suất `exitChance` chọn nó; nếu nó là lựa chọn an toàn duy nhất thì chọn. Còn lại chọn ngẫu nhiên có trọng số: node tăng Power trọng số 2, khác 1. Không còn an toàn → trả `null` (thua "kẹt").
- Random: ngẫu nhiên đều. Greedy: lợi tức thời lớn nhất (giống prototype `Choose`). LowestRisk: rủi ro tức thời nhỏ nhất. NearestGoal: BFS gần goal (hoặc PhaseDoor khi `GoalDone`). Hoà → random.

- [ ] **Step 1: Viết test** (level dựng tay, `CreateDefault()` config, `new System.Random(1)`):
  - `Combat_EqualPower_Loses`; `Combat_MultiEnemyNode_UsesTotalPower` (power 60 vs 30+20 → thắng, +50).
  - `BossPrincessNode_WinsLevel_SaveTheGirl`.
  - `Ambush_WithSword_NoLoss`; `Ambush_WithoutSword_LosesAmbushPower`; `Ambush_Lethal_LosesRun`.
  - `Lever_OpensDoor_ThenGoalReachable`.
  - `RangedEnemy_FiresAfterArrival_WithinRadius` (prototype: 100 → 93).
  - `Bomber_HitScenario_AppliesExplosion` (100 → 100) / `Bomber_EvadeScenario_KeepsReward` (→ 110).
  - `Rv_Skip_NoPower`; `Rv_OnlyKey_ClaimsOnlyThatOne`.
  - `PhaseDoor_CarriesPowerToNextPhase` (2 phase, mỗi phase +10 → PhaseEndPower {30}, Final 40 từ 20).
  - `Sensible_NeverAttacksStrongerEnemy` (1000 lượt, không lượt nào thua vì combat).
  - `Signature_IgnoresOrder` (2 thứ tự khác nhau → cùng `Key`); `Signature_MergeThreshold_DropsSmallBenefit`; `Signature_ExcludeNode`.
  - `Simulator_StepLimit_EndsRunAsStuck` (Review Focus 1); `Simulator_MultiplierOverflow_StopsRunWithReason` (Review Focus 5).
  - `SameSeed_SameResult` (so `Trace` 2 lần chạy).
- [ ] **Step 2:** FAIL. **Step 3:** Viết. **Step 4:** PASS. **Step 5: Báo file.**

---

### Task 5: Relic trong mô phỏng

**Files:**
- Modify: `ToolEditor/Editor/PowerBalancer/BalanceRelicSession.cs` (thêm `Acquire`, kiểm lại thứ tự commit theo luật dưới)
- Modify: `ToolEditor/Editor/PowerBalancer/BalanceRunSimulator.cs` (popup, chọn lá, charged, Power Sacrifice)
- Test: `ToolEditor/Editor/Tests/PowerBalancer/BalanceRelicSessionTests.cs`

**Interfaces:**
- Consumes: runtime `RelicRunState`, `RelicEligibility.Collect`, `RelicEligibilityContext`, `RelicRoller.CanOpenPopup/Roll`, `RelicMechanicClassifier.Classify(EntityDataSO, ItemType, bool)`, `RelicDatabaseSO.GetEnergyForTier/MaxEnergy/MaxRelics`, contexts trong `RelicContexts.cs`.
- Produces:

```csharp
public sealed class BalanceRelicSession
{
    public BalanceRelicSession(int power, int maxEnergy, int cap);
    public RelicRunState Run { get; }
    public int Power { get; }
    public int Phase { get; }
    public void SetPower(int value);
    public void EnterPhase(int phase);
    public void NodeInteracted(string nodeId);                      // CommitNodeInteracted
    public bool Combat(IReadOnlyList<BalanceEntity> enemies, Func<EnemyEnergyTier, int> energyForTier, Func<int> countEligible, KillSource source);
    public bool Item(BalanceEntity item, string nodeId);            // false = Power ≤ 0
    public void RewardRoom(BalanceEntity room, string nodeId);
    public void AmbushKill(BalanceEntity ambush, Func<EnemyEnergyTier,int> energy, Func<int> countEligible); // base 0 → chỉ Energy (D25)
    public bool ApplyDamage(int damage, bool bomb);
    public void Settle();                                          // NotifyIdleSettled
    public RelicRuntime Acquire(RelicDataSO data);                 // TryAdd + instant (delta dương cộng ngay, âm qua SetPower max 1) + OnRelicChosen
}
```

Luật (đối chiếu `RelicManager.ReportEnemyDefeated / SelectRelic / RunIdleQueueAsync / CollectReachableEnemies`, `InteractionResolver.ResolveCombat/ResolveItem`, prototype `BalanceRelicSession`):
- Combat: `Power > total` mới thắng (trừ `KillSource.LastResort`: trả `PlayerCost` của `charged.Resolve(Power, total)`, Power tối thiểu 1, `ConsumeCharge`). Thưởng = `Run.PreviewKillReward(total, ctx(first enemy))`; sau đó **mỗi enemy**: `CommitKill(new KillContext(null, enemy.Value, enemy.Tier, Phase, source))` rồi `GainEnergy(energyForTier(tier), countEligible)` khi cap > 0.
- Item: như prototype (`PreviewItemValue` → bomb trap `PreviewBombDelta` → áp → `CommitItemApplied` → weapon `CommitWeaponReceived(WeaponSource.Map)` → `CommitNodePowerEffect` khi có hiệu ứng).
- Reward Room: như prototype (`PreviewRewardRoomPower`, Power ≥ 1, weapon `WeaponSource.RewardRoom`).
- Mỗi node user tới có kết quả ≠ Empty → `NodeInteracted` **trước** tương tác (Forbidden Power).
- Simulator sau `Settle()` (khi cap > 0), đúng hàng đợi Debt → Popup → Last Resort:
  - Popup: `HasPendingPopup` → eligible (pool, `RelicEligibilityContext(null, Run, mechanics)`, mechanics = `Classify` của entity chưa consumed phase này + toàn bộ phase sau, `IsRv` truyền vào `requireRewardedAd`); `< 3` → `ClearPendingPopup`; đủ → `TryConsumePendingPopup`, `Roll` 3 lá; chọn theo `RelicPick` (Random; BestImmediate = lá cho Power sau `Acquire` cao nhất, thử trên bản sao session); `DeclineRelicId` nằm trong 3 lá → bỏ qua popup này (`OnRelicChosen` không gọi, `ClearPendingPopup`). Nhận → `Relics.Add`, `Signature.AddRelic`.
  - Relic `IRelicEnemyPowerEffect` (Power Sacrifice): enemy ở mọi node **tới được** (theo `Choices` + node đã thấy, tương ứng `MapReachability`) giảm `ModifyEnemyPower`, chỉ áp nếu nhỏ hơn.
  - Last Resort (`FindPendingCharged() != null`): policy dùng khi có enemy **kề** (neighbor trực tiếp của `Current`) mà `Power <= total`; chọn enemy đó, Combat với `KillSource.LastResort`, player không di chuyển.
- Energy theo tier: `level.Database.GetEnergyForTier`.

- [ ] **Step 1: Viết test** — chuyển các check relic còn đúng của prototype sang NUnit (giữ số): `PowerBoost_UsesRuntimeConfig` (100 → 250), `AcquisitionOrder_ChangesReward` (140 vs 130), `FirstBlood_ResetsAtPhase` (150), `ForbiddenDebt_DistinctNodes` (200), `ForbiddenDebt_CarriesAcrossPhases_ClampsToOne` (1), `LuckyStep_DoublesNegativeFifthNode` (84), `ItemAmplifier_BeforeBoomMaster` (115), `RiskRebound_ArmsAfterLoss` (115), `WeaponChain_UsesReceipt` (135), `LastResort_CostThenReward` (250, charge hết), `Energy_FewerThanThreeEligible_NoPopup`, `Energy_FullRingRetries`, `OverflowEnergyDiscarded`, `Sacrifice_UsesRuntimeModifier` (31 → 16), `RewardRoom_OrderAndNoItemAmplifier` (220), `Bomber_RespectsBoomMaster` (130). Thêm:
  - `MultiEnemyKill_CommitsPerEnemy_EnergyPerEnemy` (2 enemy tier I, energy 1/kill → Energy 2).
  - `AmbushKill_ZeroReward_EnergyOnly`.
  - `Simulator_DeclineRelic_SkipsThatPopup`.
  - `Simulator_RelicCapZero_NoEnergy`.
- [ ] **Step 2:** FAIL. **Step 3:** Viết. **Step 4:** PASS (gồm toàn bộ test Task 4). **Step 5: Báo file.**

---

### Task 6: Kịch bản, gom hướng giải, chấm độ khó

**Files:**
- Create: `ToolEditor/Editor/PowerBalancer/BalanceScenarioRunner.cs`
- Create: `ToolEditor/Editor/PowerBalancer/BalanceDifficultyEvaluator.cs`
- Test: `ToolEditor/Editor/Tests/PowerBalancer/BalanceScenarioTests.cs`

**Interfaces:**
- Consumes: Task 4, Task 5.
- Produces:

```csharp
public sealed class BalanceScenario { public string Label; public int Runs; public int Seed; public BalanceRunOptions Options; }

public sealed class BalanceRoute { public string Key; public string KeyWithoutRelics; public int Wins; public double Share; public double MeanFinalPower; public BalanceRunResult Example; }

public sealed class BalanceScenarioReport
{
    public string Label;
    public BalanceRunOptions Options;
    public int Attempts, Wins;
    public double WinRate => Attempts == 0 ? 0 : (double)Wins / Attempts;
    public int P10, P50, P90;
    public List<double> PhaseEndPowerMean = new();
    public List<int> PhaseCompletions = new();
    public List<BalanceRoute> MainRoutes = new(), MinorRoutes = new();
    public Dictionary<string, int> MedianFirstSeenPower = new();      // node key → trung vị
    public Dictionary<string, BalanceRvStats> Rv = new();
    public Dictionary<string, (int samples, int wins)> Forks = new();  // ForkChoices
    public List<BalanceRunResult> Examples = new();                   // tối đa 24, khác chữ ký
    public List<string> Limits = new();
}

public sealed class BalanceRvStats { public int Visits; public double MeanBefore, MeanAfter, MaxEnemyRatio, MaxTrivialFraction; }

public static class BalanceScenarioRunner
{
    public static BalanceScenarioReport Run(BalanceLevel level, BalanceScenario scenario, BalanceConfigSO config, Func<float, bool> cancel);
    public static List<BalanceRunResult> RunAll(BalanceLevel level, BalanceScenario scenario, BalanceConfigSO config, Func<float, bool> cancel); // Run = Summarize(RunAll(...))
    public static BalanceScenarioReport Summarize(BalanceScenario scenario, List<BalanceRunResult> results, BalanceConfigSO config);
    public static BalanceScenario Baseline(BalanceSettings s);                 // Sensible, cap 0, không RV
    public static List<BalanceScenario> RelicScenarios(BalanceLevel level, BalanceSettings s, BalanceConfigSO c); // caps c.relicScenarioCaps; rỗng nếu 1 phase
    public static List<BalanceScenario> CompareCaps(BalanceLevel level, BalanceSettings s);                   // 0/2/3/4/5
    public static List<BalanceScenario> CompareRv(BalanceLevel level, BalanceSettings s);                     // không / từng món / tất cả
}

public sealed class BalanceScore
{
    public bool Passed;
    public int Direction;            // +1 quá dễ (cần khó hơn), −1 quá khó, 0 đạt
    public int BaselineRoutes, RelicRoutes;
    public double WinRate;
    public double Distance;          // khoảng cách tới mục tiêu, để chọn bản tốt nhất
    public List<string> Notes = new();
}

public static class BalanceDifficultyEvaluator
{
    public static BalanceScore Evaluate(BalanceDifficulty difficulty, BalanceConfigSO config, BalanceScenarioReport baseline, IReadOnlyList<BalanceScenarioReport> relicReports, bool multiPhase);
    public static HashSet<string> RelicContributedRoutes(BalanceScenarioReport baseline, IReadOnlyList<BalanceScenarioReport> relicReports);
}
```

Luật:
- Run: `System.Random(seed)` một lần cho cả kịch bản; mỗi 25 lượt gọi `cancel(progress)`, true → `OperationCanceledException`. Level 1 phase mà `RelicCap > 0` → ép 0 và thêm Limit "Relic chỉ bật ở level ≥2 phase".
- Gom hướng: nhóm lượt thắng theo `Signature.Key(true, config.routeMergeThreshold)`; `Share = wins nhóm / tổng wins`; `Share ≥ config.minRouteShare` → Main, còn lại Minor (B14).
- `RelicContributedRoutes` = các `KeyWithoutRelics` (= `Key(false, threshold)`) của MainRoutes kịch bản relic mà không có trong tập `KeyWithoutRelics` MainRoutes baseline (B16).
- Evaluate (B8): Easy → `Passed = WinRate ≥ minWinRate && BaselineRoutes ≥ singlePhaseRoutesMin` (1 phase) hoặc tổng routes ≥ `multiPhaseRoutesMin`; thiếu → Direction −1. Normal/Hard 1 phase → routes trong `[singlePhaseRoutesMin, Max]`; nhiều hơn → +1, ít hơn → −1. ≥2 phase → tổng (baseline + relic contributed) trong `[multiPhaseRoutesMin, Max]` **và** relic contributed trong `[relicRoutesMin, Max]`; baseline routes = 0 → −1 và Note "Level cần relic". `Distance` = tổng khoảng lệch ra ngoài các khoảng (0 khi đạt).

- [ ] **Step 1: Viết test:**
  - `Routes_BelowMinShare_AreMinor` (dựng level 2 nhánh, 1 nhánh hiếm qua trọng số; hoặc test trực tiếp hàm gom với danh sách result giả).
  - `RelicContributed_ExcludesRoutesAlreadyInBaseline`.
  - `Evaluate_Easy_NeedsWinRateAndThreeRoutes` (0.9 + 2 routes → fail −1; 0.9 + 3 → pass; 0.8 + 5 → fail).
  - `Evaluate_HardSinglePhase_OneToTwoRoutes` (3 → +1; 0 → −1; 2 → pass).
  - `Evaluate_NormalMultiPhase_NeedsRelicRoutes` (baseline 3 + relic 2 → pass; baseline 5 + relic 0 → fail).
  - `Scenarios_SinglePhase_IgnoresRelicCap` (Review Focus 4).
  - `Run_Cancel_Throws_LevelUnchanged`.
- [ ] **Step 2:** FAIL. **Step 3:** Viết. **Step 4:** PASS. **Step 5: Báo file.**

---

### Task 7: Đề xuất Power (Enemy/Boss, Item thường, RV, làm đẹp số)

**Files:**
- Create: `ToolEditor/Editor/PowerBalancer/BalanceSuggester.cs`
- Test: `ToolEditor/Editor/Tests/PowerBalancer/BalanceSuggesterTests.cs`

**Interfaces:**
- Consumes: Task 6.
- Produces:

```csharp
public sealed class BalanceSuggestResult
{
    public BalanceLevel Level;          // bản nháp mới (source không đổi)
    public BalanceScore Score;
    public List<BalanceScenarioReport> Reports = new();
    public bool ReachedTarget;
    public string Note;
}

public static class BalanceSuggester
{
    public static BalanceSuggestResult SuggestEnemies(BalanceLevel source, BalanceSettings settings, BalanceConfigSO config, Func<float, bool> cancel);
    public static BalanceSuggestResult SuggestItems(BalanceLevel source, BalanceSettings settings, BalanceConfigSO config, Func<float, bool> cancel);
    public static BalanceSuggestResult SuggestRv(BalanceLevel source, BalanceSettings settings, BalanceConfigSO config, Func<float, bool> cancel);
    public static BalanceLevel Prettify(BalanceLevel source, BalanceConfigSO config);
    public static int PrettyValue(int value, int significantDigits, bool roundDown);
}
```

Luật (spec §6):
- Mọi hàm làm trên `source.Clone()`, bỏ qua entity `Locked`, không đổi loại item, giá trị ≥ 1.
- **SuggestEnemies**: `r = Get(d).enemyRatio`, `rb = (bossRatioMin + bossRatioMax)/2`. Lặp `suggestIterations` vòng: chạy baseline → `MedianFirstSeenPower`; mỗi node combat chưa khoá: đích node = `RoundHalfUp(ratio × median)` (Boss/goal dùng `rb`), chia cho các enemy trong node theo tỉ lệ `Current` (enemy cuối nhận phần dư); node chưa từng thấy → giữ, thêm Note. Chạy baseline + `RelicScenarios` → `Evaluate`. Giữ bản `Distance` nhỏ nhất (cùng Distance → bản đầu). `Direction > 0` → `r += enemyRatioStep`; `< 0` → `r -= enemyRatioStep`; `Passed` → dừng. Baseline 0 thắng ở mọi vòng → giữ nháp gốc, `Note` giải thích (khoá quá nhiều / mechanic).
- **SuggestItems**: chạy baseline với giá trị hiện tại; Buff (gồm weapon/armor) = `RoundHalfUp(buffRatio × median)`; DeBuff (gồm Boom) = `RoundHalfUp(debuffRatio × median)`; Multiplier = `Mathf.Clamp(Current, multiplierMin, multiplierMax)`; RV không đụng. Chạy lại baseline; 0 thắng → nhân mọi DeBuff vừa đề xuất ×0.75, lặp tối đa 4 lần; vẫn 0 → trả nháp gốc + Note.
- **SuggestRv** (giữ thuật toán prototype `PowerBalanceRv.Suggest`, thêm giới hạn hướng): RV OP vượt `rvOpBudget` → lỗi. Đích ban đầu = `max(rvArrivalBonus × arrival, rvNormalItemFactor × trung vị item thường cùng loại cùng phase)`, OP ×2; Multiplier → `max(2, ceil(1 + bonus/arrival))`. Mỗi pass (tối đa 6, hệ số 0.75^pass cho món không OP): `CompareRv` → với từng món không OP: **hướng mới** = MainRoutes "chỉ RV i" có `Key(false, threshold, excludeNodeKey: i)` không thuộc tập baseline → phải ≤ `rvMaxNewRoutes`; và `MaxEnemyRatio ≤ rvMaxEnemyRatio`, `MaxTrivialFraction ≤ rvMaxTrivialFraction`. Đạt hết → trả. Không đạt → giữ nháp gốc + Note liệt kê vi phạm. Baseline không thắng → lỗi.
- **PrettyValue**: giữ `significantDigits` chữ số có nghĩa (1234 → 1200 với 2), `roundDown` true → làm tròn xuống (RV), false → `RoundHalfUp` theo đơn vị; ≥ 1. **Prettify** áp cho mọi numeric chưa khoá (RV roundDown) và trả bản mới; window chạy lại phân tích sau đó.

- [ ] **Step 1: Viết test:**
  - `SuggestEnemies_UsesRatioOfArrivalPower` (1 đường thẳng start 100 → enemy: ratio 0.8 → 80).
  - `SuggestEnemies_MultiEnemyNode_SplitsByCurrentShare` (300/100 → đích 200 → 150/50).
  - `SuggestEnemies_RespectsLock`; `SuggestEnemies_SourceUnchanged`.
  - `SuggestEnemies_AllLockedImpossible_KeepsDraftAndExplains` (Review Focus 2).
  - `SuggestItems_BuffAndDebuffFromRatios`; `SuggestItems_MultiplierClampedToRange` (5 → 3 ở Normal); `SuggestItems_DebuffBacksOffUntilBaselineWins`.
  - `SuggestRv_CapsNewRoutesPerItem` (map có RV mở 4 hướng mới → giảm tới ≤ 3 hoặc Note); `SuggestRv_OpBudgetExceeded_Throws`; `SuggestRv_UsesArrivalPower` (prototype: 30 → 75).
  - `PrettyValue_TwoSignificantDigits` (1234 → 1200, 999 roundDown → 990, 1250 → 1300 không roundDown, 1 → 1).
- [ ] **Step 2:** FAIL. **Step 3:** Viết. **Step 4:** PASS. **Step 5: Báo file.**

---

### Task 8: Phân loại relic + cảnh báo

**Files:**
- Create: `ToolEditor/Editor/PowerBalancer/BalanceRelicAnalyzer.cs`
- Create: `ToolEditor/Editor/PowerBalancer/BalanceWarnings.cs`
- Test: `ToolEditor/Editor/Tests/PowerBalancer/BalanceAnalysisTests.cs`

**Interfaces:**
- Consumes: Task 4 (`Replay`, `DeclineRelicId`), Task 6.
- Produces:

```csharp
public enum BalanceRelicTier { NoData, Low, Medium, High }
public sealed class BalanceRelicImpact { public string RelicId; public int Samples; public double MedianGain; public int WinsOnlyWithRelic; public int NewRoutes; public BalanceRelicTier Tier; }
public sealed class BalanceCombo { public string Relics; public int Wins; public double MeanFinalPower; }

public static class BalanceRelicAnalyzer
{
    public static List<BalanceRelicImpact> Analyze(BalanceLevel level, BalanceScenarioReport relicReport, BalanceScenarioReport baseline, BalanceConfigSO config, Func<float, bool> cancel);
    public static List<BalanceCombo> TopCombos(BalanceScenarioReport relicReport, int count);
}

public sealed class BalanceAnalysis
{
    public BalanceScenarioReport Baseline;
    public List<BalanceScenarioReport> RelicReports = new(), CapReports = new(), RvReports = new();
    public List<BalanceRelicImpact> RelicImpacts = new();
    public BalanceScore Score;
}

public enum BalanceWarningType { ImpossibleNode, RequiresRelic, MandatoryRelic, DominantRoute, DeadRoute, RelicTooStrong, RelicUseless, BossTooEasy, BossTooHard, RvOverLimit }
public sealed class BalanceWarning { public BalanceWarningType Type; public string Message; public string NodeKey; }

public static class BalanceWarnings
{
    public static List<BalanceWarning> Build(BalanceLevel level, BalanceAnalysis analysis, BalanceSettings settings, BalanceConfigSO config);
}
```

Luật:
- **Analyze (cặp, spec §6.4)**: lấy toàn bộ lượt bằng `BalanceScenarioRunner.RunAll` với đúng scenario của `relicReport` (cùng seed → cùng kết quả); với mỗi lượt nhận relic X: chạy lại với `Replay` = chuỗi node key của lượt đó và `DeclineRelicId = X`. Gain = `(Final có − Final không) / Final không`. Lượt replay đi được hết và thắng/thua khác → đếm `WinsOnlyWithRelic`. `NewRoutes` = số hướng relic contributed (Task 6) chứa X. Tier: `MedianGain < relicLowGain` → Low, `> relicHighGain` → High, còn lại Medium; < 5 mẫu → NoData. Replay: simulator đi đúng node kế trong list nếu còn là lựa chọn hợp lệ và an toàn; không → lượt đó thua với `Reason = "replay: không đi tiếp được"`.
- **Warnings** (spec §7): ImpossibleNode = node numeric/goal không thuộc `StaticReachable`; RequiresRelic = baseline 0 thắng và có kịch bản relic thắng; MandatoryRelic = mọi MainRoute relic contributed đều chứa cùng relic X; DominantRoute = MainRoute baseline có `Share > dominantShare` hoặc `MeanFinalPower` lớn hơn hướng thứ hai > `dominantMargin`; DeadRoute = fork có `samples ≥ deadRouteMinSamples` và `wins == 0`; RelicTooStrong = (`relicTooStrongFactor > 0` và P90 kịch bản relic > factor × P90 baseline) hoặc (`relicTooStrongRoutes > 0` và relic có `NewRoutes > relicTooStrongRoutes`) — tắt cả hai thì chỉ báo thông tin top combo; RelicUseless = relic trong pool có `requiredMechanic` không có trong mọi phase; BossTooEasy/Hard = Power Boss / `MedianFirstSeenPower` boss ngoài `[bossRatioMin, bossRatioMax]`; RvOverLimit = vi phạm từ `CompareRv`.

- [ ] **Step 1: Viết test:**
  - `Analyze_PairedReplay_AttributesGainToRelic` (map có Power Boost: gain ≈ 1.5 → High).
  - `Analyze_FewSamples_NoData`.
  - `Replay_IllegalStep_EndsWithReason`.
  - `Warnings_ImpossibleNode_BehindUnreachableLever`; `Warnings_RequiresRelic`; `Warnings_DeadRoute_ForkWithoutWins`; `Warnings_RelicUseless_NoBomb`; `Warnings_BossTooEasy`; `Warnings_RelicTooStrong_OffByDefault`.
- [ ] **Step 2:** FAIL. **Step 3:** Viết. **Step 4:** PASS. **Step 5: Báo file.**

---

### Task 9: Apply / Undo / Pool / JSON

**Files:**
- Create: `ToolEditor/Editor/PowerBalancer/BalanceApply.cs`
- Create: `ToolEditor/Editor/PowerBalancer/BalanceExport.cs`
- Test: `ToolEditor/Editor/Tests/PowerBalancer/BalanceApplyTests.cs`

**Interfaces:**
- Consumes: Task 1, Task 2, Task 8.
- Produces:

```csharp
public static class BalanceApply
{
    public static string Fingerprint(LevelConfigSO root, RelicDatabaseSO database);   // như prototype: hash JSON root, phase, graph, map prefab + MapNode, pool, entity data
    public static int Apply(BalanceLevel draft, string fingerprint, string onlyNodeKey); // trả số entry đã ghi
    public static RelicPoolSO SavePool(BalanceLevel draft, string fingerprint, string assetPath);
}

public static class BalanceExport
{
    public static string ToJson(BalanceSettings settings, BalanceLevel draft, BalanceAnalysis analysis, List<BalanceWarning> warnings, BalanceIssues issues);
}
```

Luật (spec §10): fingerprint khác → `InvalidOperationException("Dữ liệu nguồn đã đổi. Bấm Validate / Reload trước khi Apply.")`; ghi `phases[p].Config.spawnConfigs[node.SpawnConfigIndex].entities[e.SpawnIndex].powerOverride = e.Value` cho entity `IsNumeric && !Locked && Value != Current` (và đúng node nếu `onlyNodeKey`); `Value < 1` → lỗi trước khi ghi; `Undo.IncrementCurrentGroup` + `SetCurrentGroupName("Apply Power Balance")` + `Undo.RecordObjects(configs)` + `CollapseUndoOperations`; `SetDirty` + `SaveAssetIfDirty`; cập nhật `Current = Value`. SavePool như prototype (`GenerateUniqueAssetPath`, id duy nhất, `RegisterCreatedObjectUndo`, gán `relicPoolOverride` có Undo). JSON: `JsonUtility` trên DTO phẳng (settings, node key/kind/current/value/locked, score, route list, relic impacts, warnings, limits, coverage text liệt kê giới hạn).

- [ ] **Step 1: Viết test** (asset tạm `Assets/_Game/Scripts/ToolEditor/Editor/Tests/PowerBalancer/Temp/` tạo trong `[SetUp]`, xoá trong `[TearDown]` bằng `AssetDatabase.DeleteAsset`):
  - `Apply_WritesOnlyChangedUnlocked` (2 entry đổi, 1 khoá → 1 ghi).
  - `Apply_MultiEntityNode_WritesEachEntry`.
  - `Apply_Undo_RestoresOverride` (`Undo.PerformUndo()` → giá trị cũ).
  - `Apply_SourceChanged_Throws` (Review Focus 3: sửa `playerStartPower` sau Read).
  - `Apply_ValueBelowOne_Throws_NothingWritten`.
  - `Export_ContainsLimitsAndRoutes` (JSON chứa chuỗi Limit + route key).
- [ ] **Step 2:** FAIL. **Step 3:** Viết. **Step 4:** PASS. **Step 5: Báo file.**

---

### Task 10: Cửa sổ, kiểm trên level thật, tài liệu

**Files:**
- Create: `ToolEditor/Editor/PowerBalancer/LevelPowerBalancerWindow.cs`
- Create (qua nút trong window hoặc `execute_code`): `Assets/_Game/Data/Configs/PowerBalancer/BalanceConfig.asset` (`BalanceConfigSO.CreateDefault()`)
- Create: `docs/superpowers/testing/PowerBalancer_GD_Guide.md`
- Create: `docs/superpowers/summaries/PowerBalancer_Summary_1.md`

**Interfaces:**
- Consumes: mọi task trước.
- Produces: `[MenuItem("HeroTower/Power Balancer/Open Tool", false, 0)] public static void Open()`.

Bố cục theo spec §9 (IMGUI, `EditorGUILayout.Foldout` từng khối, một scroll):
1. Thiết lập: Root Level, Relic Database (tự tìm asset `RelicDatabaseSO` đầu tiên nếu trống), Config (tự tìm `BalanceConfigSO`, không có → nút "Tạo Config mặc định" tại đường dẫn trên); các field `BalanceSettings`; nút **Validate / Reload** → `BalanceLevelReader.Read` + fingerprint; HelpBox Error đỏ / Warning vàng.
2. Node: bảng theo phase (Lock · nút `P{phase} / {id} / {kind}` ping `MapNode` trong prefab · Current · Suggested (IntField, sửa tay) · RV OP (chỉ RV Buff/Multiplier) · Apply). Node nhiều entity: mỗi entity một dòng thụt lề. Nút: Suggest Item thường, Suggest Enemy + Boss, Suggest RV, Làm đẹp số, Apply All (`DisplayDialog` xác nhận). Gợi ý thứ tự trong HelpBox: Item → Enemy → RV → Làm đẹp số.
3. Phân tích: nút **Analyze** chạy baseline + relic scenarios + Evaluate + RelicAnalyzer + Warnings (progress bar huỷ được); **Compare 0/2/3/4/5**; **Compare RV**; **Compare Bomber**.
4. Tổng quan: Balance Score (Đạt / Chưa đạt + Notes), số hướng baseline / relic đóng góp, Win rate, P10/P50/P90, Power cuối từng phase.
5. Hướng giải: MainRoutes (key dễ đọc: "P1: giết N3,N5 · nhận N2 · relic FirstBlood"), share, Power TB; MinorRoutes gập; trace mẫu.
6. Relic: bảng cap compare; impact từng relic (tier); top combo; pool nháp (thêm/bớt, lọc relic vô dụng, Save As Level-Specific Pool).
7. RV: không / từng món / tất cả — Power trước/sau, hướng mới, vi phạm.
8. Cảnh báo + Giới hạn mô phỏng (luôn hiện).
9. Export JSON (`EditorUtility.SaveFilePanel`).
- Mọi thao tác chạy trong `Guard` (try/catch → message, `ClearProgressBar` ở finally). Fingerprint lệch → khoá Apply/Save Pool + HelpBox "Dữ liệu nguồn đã đổi". `Undo.undoRedoPerformed` → xoá nháp + báo cáo.

- [ ] **Step 1:** Viết window; compile; `read_console` không error; mở menu bằng `execute_menu_item("HeroTower/Power Balancer/Open Tool")` không exception.
- [ ] **Step 2: Kiểm level thật** bằng `execute_code` gọi trực tiếp API (không cần UI):
  - Read toàn bộ level trong 2 LevelDatabase: in số level đọc được / Error còn lại (so với 114/236 của prototype).
  - Chọn 5 level mẫu: 1 phase thường (vd `Level_6`), có Lever/Door (`Level_27`), có Fog (`Level_31`), có phục kích + nhiều enemy/node (`Level_12`), nhiều phase (`Configs/Test/Level_MP_P1`): chạy Analyze (runs 1000) → in Score, số hướng, P50, Warnings, thời gian chạy. Kỳ vọng: không exception; mỗi level < ~10 giây ở 1000 lượt (ghi số thật).
  - Chạy SuggestItems → SuggestEnemies trên `Level_6` (bản nháp, **không Apply**) → in bảng Current/Suggested.
- [ ] **Step 3:** Chạy toàn bộ EditMode → mọi test cũ + mới pass (ghi tổng số).
- [ ] **Step 4:** Viết `PowerBalancer_GD_Guide.md` (cách dùng cho GD theo §9, thứ tự Item → Enemy → RV → Làm đẹp số → Analyze → Apply, ý nghĩa Score/hướng giải/cảnh báo, giới hạn mô phỏng, Config nằm ở đâu và field nào nên chỉnh) và `PowerBalancer_Summary_1.md` (theo mẫu các summary trước: file đã tạo, quyết định, kết quả Step 2–3, việc user còn làm: GD test trên level thật, chỉnh Config, xoá prototype khỏi máy GD).
- [ ] **Step 5: Báo file** + kết quả Step 2–3. User tự Play-test: Apply thử đề xuất trên 1 level bản sao, chơi trong game, so Power từng bước với trace của tool.
