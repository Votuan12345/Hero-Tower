# Power Balancer — Nhịp sức mạnh theo tiến trình Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Suggest Enemy + Boss và Suggest theo Target đặt Power theo tiến trình trên graph: enemy mở đầu phase sau > mốc cuối bắt buộc của phase trước, enemy thường < trần phase, không tụt nhịp / tăng đột ngột, có tường relic ở Boss / đích khi thiếu hướng nhờ relic, và báo cáo theo node trong bảng Node.

**Architecture:** File mới `BalanceProgression.cs` chứa phần thuần về graph (node bắt buộc, mốc, enemy mở đầu, enemy liền trước, trần) và hàm `Constrain` dùng chung để kẹp số sau mỗi lần đặt theo tỉ lệ. File mới `BalanceRelicWall.cs` nâng trần khi thiếu hướng nhờ relic. File mới `BalanceNodeInsights.cs` dựng báo cáo theo node cho window, warnings và export. Hai đường Suggest hiện có gọi `Constrain` và `BalanceRelicWall` thay vì tự viết luật.

**Tech Stack:** Unity 6000.0 Editor C#, NUnit EditMode; verify bằng Unity CLI.

**Spec:** `docs/superpowers/specs/2026-10-20-power-balancer-progression-design.md`

## Global Constraints

- Code: `Assets/_Game/Scripts/ToolEditor/Editor/PowerBalancer/`, namespace `HeroTower.Editor.PowerBalancer`. Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/PowerBalancer/`, namespace `HeroTower.Tests.PowerBalancer`, dựng level bằng `BalanceTestLevels` (`Phase`, `Add`, `Link`, `Chain`, `Enemy`, `Boss`, `Buff`, `Of`, `Lever`, `Door`, `Gate`, `MakeLevel`).
- Khái niệm graph tính trên graph tĩnh: `Neighbors`, Teleport qua `BalancePhaseState.TeleportPartner`, Door / Fog mở theo điểm cố định Lever của `StaticReachable`. Không dùng tên node / thứ tự danh sách.
- Combat thắng khi `Power > tổng enemy node`, hạ xong `Power += tổng enemy` (`BalanceRelicSession.Combat`).
- Config mới (header "Nhịp sức mạnh" sau header "Target Power"): `paceDropRatio = 0.8f`, `paceSpikeMargin = 0.2f`, `relicWallRatioMax = 1.1f`, có `[Tooltip]` tiếng Việt. Cập nhật cả `Assets/_Game/Data/Configs/PowerBalancer/BalanceConfig.asset`.
- Thứ tự ưu tiên (spec §7): 1 Lock · 2 baseline thắng > 0 · 3 nối tiếp phase · 4 enemy thường < trần · 5 nhịp · 5b mục tiêu độ khó · 6 đủ hướng nhờ relic · 7 Target. "Đạt" = không ràng buộc nào bị nhường.
- Mọi số tool đặt: `BalanceSuggester.PrettyValue(..., config.prettifyMultiple)`. Sàn làm tròn **lên**, trần cứng làm tròn **xuống** (vd mốc 2,222 → sàn 2,230).
- Không đổi node Lock, layout, loại entity, Start Power, RV. Chỉ ghi `powerOverride` khi GD bấm Apply.
- Không commit (user tự commit). Text UI / message tiếng Việt, số dùng `ToString("N0", CultureInfo.InvariantCulture)`.
- Chạy test: `unity recompile --format json --project-path "G:/Project Unity/Hero Tower"`, `unity status --until-ready --project-path "G:/Project Unity/Hero Tower"`, rồi `unity command run_tests --mode EditMode --filter <filter> --timeout 900 --result-only --project-path "G:/Project Unity/Hero Tower"`. CLI timeout khi Editor không focus → đọc `%USERPROFILE%/AppData/LocalLow/weup/Count and Conquer_ Hero Power/TestResults.xml`, hoặc nhờ user focus Editor.

## Review Focus

- **Phase cuối không có PhaseDoor / level 1 phase:** không có phase sau → không có luật nối tiếp, không crash. Test ở Task 3 (`Constrain_SinglePhase_NoContinuityRule`).
- **Nhiều node đích / đích không tới được:** node bắt buộc phải chắn mọi đích; đích không tới được → không có mốc, không coi mọi node là bắt buộc. Test ở Task 1 (`Mandatory_GoalUnreachable_IsEmpty`).
- **Node nhiều enemy (Split):** kẹp theo `TotalEnemyPower`, chia lại cho các enemy chưa Lock theo tỉ lệ cũ, enemy Lock giữ nguyên. Test ở Task 3 (`Constrain_MultiEnemyNode_KeepsLockedPart`).
- **Sàn > trần** (enemy liền trước đã sát Boss): đặt trần − 1 sau làm tròn xuống, có note, không vòng lặp vô hạn. Test ở Task 3 (`Constrain_FloorAboveCap_UsesCapAndNotes`).
- **Tường relic làm baseline thua / mất hướng chính:** lùi về mức trước, báo xung đột, không trả bản thua. Test ở Task 5 (`Wall_StopsBeforeLosingMainRoutes`).

---

### Task 1: Phân tích graph — node bắt buộc, mốc, enemy mở đầu, enemy liền trước, trần

**Files:**
- Create: `PowerBalancer/BalanceProgression.cs`
- Modify: `PowerBalancer/BalancePhaseState.cs` (`StaticReachable`)
- Test: `Tests/PowerBalancer/BalanceProgressionGraphTests.cs`

**Interfaces:**
- Produces:
  - `BalancePhaseState.StaticReachable(BalancePhase phase, ISet<string> blocked = null)` — `blocked` là node coi như tường: không vào, không nhặt Lever trong đó. Gọi cũ không đổi kết quả.
  - `public enum BalanceCeilingSource { None, GoalEnemy, StrongestMandatory }`
  - `public sealed class BalanceCeiling { public string NodeId; public int Value; public BalanceCeilingSource Source; }`
  - `public static class BalanceProgression`:
    - `public static List<string> MandatoryEnemyNodes(BalancePhase phase)` — node `HasCombat` mà khi chặn thì không node `IsGoal(phase.LevelType)` nào tới được. Thứ tự từ Start tới đích (sắp theo `HopDistance` từ Start). Đích không tới được → rỗng.
    - `public static string Anchor(BalancePhase phase)` — phần tử cuối của `MandatoryEnemyNodes`, null nếu rỗng.
    - `public static List<string> OpeningEnemies(BalancePhase phase)` — node enemy tới được từ Start không đi qua node enemy khác (BFS dừng ở node enemy; Door / Fog theo điểm cố định Lever toàn phase).
    - `public static List<string> Predecessors(BalancePhase phase, string nodeId)` — node enemy Y ≠ X: từ X đi ngược qua node không phải enemy chạm tới Y, và Y tới được từ Start khi chặn X.
    - `public static BalanceCeiling Ceiling(BalancePhase phase)` — đích có enemy → `GoalEnemy`; không thì enemy có `TotalEnemyPower` lớn nhất trong `MandatoryEnemyNodes` → `StrongestMandatory`; không có → `Source = None`.
    - `public static bool IsCeilingExempt(BalancePhase phase, BalanceNode node, BalanceCeiling ceiling)` — true cho node trần và node có `Boss` (spec §3: Boss không phải đích cũng được miễn).

- [ ] **Step 1: Write the failing tests** trong `BalanceProgressionGraphTests`:
  - `Mandatory_Line_AllEnemiesInOrder`: `s-a(E10)-b(E20)-boss(Boss 50, Boss level)` → `{a, b, boss}`; `Anchor == "boss"`.
  - `Mandatory_TwoBranchesMerge_OnlyMergePoint`: `s-a(E)-m(E)`, `s-b(E)-m`, `m-g(Boss)` → `{m, g}`.
  - `Mandatory_Teleport_BypassCountsAsAlternative`: `s-a(E)-g(EndRoom)` và `s-t1(Gate 1)`, `t2(Gate 1)-g` → `a` không bắt buộc.
  - `Mandatory_GoalUnreachable_IsEmpty`: đích không nối → rỗng, `Anchor == null`.
  - `Openings_SkipsItemsAndEmptyNodes`: `s-i(Buff)-a(E)-b(E)`, `s-c(E)` → `{a, c}`.
  - `Predecessors_TwoEntrances`: `s-a(E)-x(E)`, `s-b(E)-x` → `Predecessors(x) == {a, b}`; `Predecessors(a)` rỗng.
  - `Ceiling_GoalEnemy` (Boss level, đích Boss 500) → `GoalEnemy, 500`; `Ceiling_PrincessGoal_UsesStrongestMandatory` (`s-a(E100)-b(E300)-p(Princess)`) → `StrongestMandatory, b, 300`; `Ceiling_NoMandatory_IsNone`.
  - `StaticReachable_BlockedNode_NotEntered`: chặn node có Lever → Door phía sau không mở.
- [ ] **Step 2: Run tests, verify fail** — `unity recompile …` báo thiếu `BalanceProgression` (expected).
- [ ] **Step 3: Implement** `StaticReachable(blocked)` và các hàm trên. Node bắt buộc: chặn-thử từng node enemy rồi gọi `StaticReachable(phase, {x})`, map ~30 node nên đủ nhanh.
- [ ] **Step 4: Run tests, verify pass** — filter `HeroTower.Tests.PowerBalancer.BalanceProgressionGraphTests` → Passed; filter `HeroTower.Tests.PowerBalancer.BalancePhaseStateTests` vẫn Passed.

### Task 2: Power lúc tới thấp nhất / cao nhất trong report

**Files:**
- Modify: `PowerBalancer/BalanceScenarioRunner.cs` (`BalanceScenarioReport`, `BuildFirstSeen`, `Median`)
- Test: `Tests/PowerBalancer/BalanceScenarioTests.cs`

**Interfaces:**
- Produces: `BalanceScenarioReport.MinArrivalPower`, `BalanceScenarioReport.MaxArrivalPower` (`Dictionary<string, int>`, key = `node.Key`, cùng mẫu với `MedianArrivalPower`).

- [ ] **Step 1: Write the failing test** `Report_ArrivalMinMax_SpanRuns`: `s` nối `i(Buff 50)` và `x(E10)`, `i-x`, `x-end(EndRoom)`, Start 100, Random policy 200 lượt → `MinArrivalPower[x] == 100`, `MaxArrivalPower[x] == 150`, `MedianArrivalPower[x]` nằm trong khoảng.
- [ ] **Step 2: Run, verify fail** (thiếu field).
- [ ] **Step 3: Implement** — gom min / max trong cùng vòng với trung vị.
- [ ] **Step 4: Run** filter `HeroTower.Tests.PowerBalancer.BalanceScenarioTests` → Passed.

### Task 3: Sàn / trần và `Constrain` dùng chung + config

**Files:**
- Modify: `PowerBalancer/BalanceProgression.cs`, `PowerBalancer/BalanceSuggester.cs` (thêm hàm làm tròn), `PowerBalancer/BalanceConfigSO.cs`, `Assets/_Game/Data/Configs/PowerBalancer/BalanceConfig.asset`
- Test: `Tests/PowerBalancer/BalanceProgressionConstrainTests.cs`

**Interfaces:**
- Consumes: Task 1, Task 2.
- Produces:
  - `BalanceSuggester.PrettyAtLeast(int value, int min, BalanceConfigSO config)` — `PrettyValue` rồi tăng từng đơn vị làm tròn tới khi ≥ `min`. `BalanceSuggester.PrettyAtMost(int value, int max, BalanceConfigSO config)` — tương tự, giảm, không dưới 1.
  - `public enum BalanceConstraint { Lock, BaselineWin, Continuity, Ceiling, Pace, Difficulty, RelicRoutes, Target }` (thứ tự = ưu tiên).
  - `public sealed class BalanceConflict { public BalanceConstraint Constraint; public string NodeKey; public string Message; }`
  - `public sealed class BalanceNodeBounds { public int Floor; public int SoftCap = int.MaxValue; public int HardCap = int.MaxValue; public string AnchorKey; public int AnchorValue; public string FloorRule; public string CapRule; }`
  - `public static List<BalanceConflict> BalanceProgression.Constrain(BalanceLevel level, BalanceScenarioReport baseline, BalanceConfigSO config, BalanceDifficulty levelDifficulty, Dictionary<string, BalanceNodeBounds> bounds = null, int? onlyPhase = null)` — sửa tại chỗ enemy chưa Lock; `onlyPhase` (Target đang cân phase p) thì chỉ sửa phase đó, phase khác chỉ đọc; `bounds` (nếu truyền) nhận sàn / trần từng node để báo cáo dùng lại.
  - `public static (long min, long max) BalanceProgression.FeasibleEnemyTotals(BalancePhase phase, Dictionary<string, BalanceNodeBounds> bounds)` — tổng enemy nếu mọi node chưa Lock ở sàn / ở trần cứng (Lock cộng giá trị hiện tại).

Thuật toán `Constrain` (mỗi phase theo thứ tự, trong phase theo thứ tự BFS từ Start để enemy liền trước luôn xong trước):
```
ceiling = Ceiling(phase)            // đặt trước, theo giá trị đã có của node trần
anchor  = p > 0 ? Anchor(phase p-1) : null
với mỗi node enemy X (bỏ node trần):
  arrival = baseline.MedianArrivalPower[X.Key]   // không có → bỏ, giữ số (Chưa kiểm chứng)
  floor   = X ∈ OpeningEnemies && anchor != null ? anchorValue + 1   (Continuity)
  floor   = max(floor, paceDropRatio × min(Predecessors values))      (Pace)
  soft    = (enemyRatio(phase) + paceSpikeMargin) × arrival            (Pace) — chỉ enemy thường
  hard    = IsCeilingExempt ? ∞ : ceiling.Value − 1                   (Ceiling)
  target  = clamp(X hiện tại, floor, min(soft, hard)); floor > hard → hard + note Pace
  X Lock và vi phạm floor/hard → conflict (Lock thắng), không đổi
  ghi target bằng Split + PrettyAtLeast(floor) / PrettyAtMost(hard)
```
Vế "< Power lúc tới" của luật nối tiếp nằm trong `soft` (enemyRatio + 0.2 < 1 với mọi độ khó mặc định). Nếu `floor ≥ arrival` thì thêm conflict `Continuity` "không đánh nổi với Power lúc tới".

- [ ] **Step 1: Write the failing tests** trong `BalanceProgressionConstrainTests` (baseline lấy bằng `BalanceScenarioRunner.Run(level, Baseline(settings), config, null)`):
  - `Constrain_OpeningBelowAnchor_RaisedAboveAnchor`: P1 `s-b(Boss 2222)-door(PhaseDoor)`, Boss level; P2 `s-a(E50)-g(Boss 9000)`; Start 3000 → `a.Value > 2222` và `a.Value % 10 == 0` (2,230 hoặc hơn).
  - `Constrain_AboveCeiling_Lowered`: `s-a(E900)-g(Boss 500)` → `a.Value ≤ 490`.
  - `Constrain_PaceDrop_Raised`: `s-a(E400)-b(E100)-g(Boss 5000)`, Start 1000 → `b.Value ≥ 320`.
  - `Constrain_Spike_Lowered`: Normal, `s-a(E1500)-g(Boss 5000)`, Start 1000 → `a.Value ≤ 1000` (0.8 + 0.2 = 1.0 × arrival).
  - `Constrain_Locked_ReportsConflict`: như test đầu nhưng `a.Locked = true` → `a.Value == 50`, có conflict `Continuity` với `NodeKey == "1:a"`.
  - `Constrain_FloorAboveCap_UsesCapAndNotes`: `s-a(E1200, Locked)-b(E100)-g(Boss 950)`, Start 3000 → sàn b = 960 > trần 949 → `b.Value == 940`, có conflict `Pace` cho b và `Ceiling` cho a (Lock giữ 1200).
  - `Constrain_MultiEnemyNode_KeepsLockedPart`: node có Enemy(30) Lock + Enemy(20), cần sàn 2,230 → enemy Lock vẫn 30, tổng node ≥ 2,230.
  - `Constrain_SinglePhase_NoContinuityRule`: level 1 phase, enemy mở đầu 50 dưới mọi luật khác → giữ 50.
  - `Constrain_UnreachedNode_Untouched`.
  - `FeasibleEnemyTotals_SumsFloorsAndCaps`.
- [ ] **Step 2: Run, verify fail.**
- [ ] **Step 3: Implement** config 3 trường + asset (`paceDropRatio: 0.8`, `paceSpikeMargin: 0.2`, `relicWallRatioMax: 1.1`), hai hàm làm tròn, `Constrain`, `FeasibleEnemyTotals`.
- [ ] **Step 4: Run** filter `HeroTower.Tests.PowerBalancer` → Passed (cả test cũ).

### Task 4: Gắn `Constrain` vào hai đường Suggest, xếp hạng theo ưu tiên, xung đột rõ ràng

**Files:**
- Modify: `PowerBalancer/BalanceSuggester.cs` (`SuggestEnemies`, `BalanceSuggestResult`), `PowerBalancer/BalanceTargetPower.cs` (`TunePhase`, `SetPhase`, `MissReason`, `Suggest`, `BalanceTargetResult`, `Describe`), `PowerBalancer/BalanceDifficultyEvaluator.cs` (Direction)
- Test: `Tests/PowerBalancer/BalanceSuggesterTests.cs`, `Tests/PowerBalancer/BalanceTargetPowerTests.cs`, `Tests/PowerBalancer/BalanceAnalysisTests.cs`

**Interfaces:**
- Consumes: Task 3.
- Produces:
  - `BalanceSuggestResult.Conflicts` và `BalanceTargetResult.Conflicts` (`List<BalanceConflict>`); `Passed` / `ReachedTarget` chỉ true khi `Conflicts.Count == 0` và độ khó Đạt.
  - `internal static int BalanceProgression.Rank(BalanceScenarioReport baseline, IReadOnlyList<BalanceConflict> conflicts)` — số bậc ưu tiên cao nhất bị vi phạm (thấp hơn = tốt hơn; baseline thua = `BaselineWin`). Hai vòng lặp chọn bản tốt nhất theo `(Rank, Distance)` thay cho chỉ `Distance`.

- [ ] **Step 1: Write the failing tests:**
  - `SuggestEnemies_TwoPhases_OpeningAboveAnchor` (BalanceSuggesterTests): level 2 phase như Task 3 test đầu, `a` ban đầu 50 → mọi enemy mở đầu P2 > Boss P1 sau Suggest.
  - `SuggestEnemies_LockedConflict_NotPassed`: `a` Lock 50 → `ReachedTarget == false`, `Note` chứa "1:a" và "2,222".
  - `Target_SmallTarget_ReportsContinuityConflict` (BalanceTargetPowerTests): PerPhase Target P2 = 500 trong khi sàn tổng > 2,222 → phase 2 `Passed == false`, `Reason` chứa "tổng tối thiểu" và "mốc".
  - `Target_RespectsFloorDespiteBand`: Target nhỏ, band 0.75 → enemy mở đầu P2 vẫn > mốc.
  - `Target_NoPlayableCandidate_KeepsDraftNotPassed` (giữ hành vi hiện có: trả `source.Clone()`, `Passed == false`, `Note` có "giữ nguyên").
  - `Evaluate_RelicShortOnly_DirectionNotEasier` (BalanceAnalysisTests): đủ hướng chính, thiếu hướng nhờ relic → `Direction != -1`.
- [ ] **Step 2: Run, verify fail.**
- [ ] **Step 3: Implement:**
  - `SuggestEnemies`: sau `ApplyEnemyRatio` gọi `Constrain(candidate, arrival, …)`; gom conflicts vào notes; chọn best theo `Rank` rồi `Distance`.
  - `BalanceTargetPower.TunePhase`: sau `SetPhase` gọi `Constrain` với `onlyPhase: p`. `MissReason`: nếu Target < `FeasibleEnemyTotals.min` + phần không phải enemy → "Target {N} < tổng tối thiểu {N} để enemy mở đầu P{p} > mốc {N} ({anchorKey})"; trần tương tự với luật tăng đột ngột / trần.
  - Evaluator: bỏ vế `over == 0 && relicShort` khỏi `Direction` (spec 10b).
  - `Describe` / notes liệt kê conflicts dạng `"{NodeKey}: {Message}"`.
- [ ] **Step 4: Run** filter `HeroTower.Tests.PowerBalancer` → Passed. Test cũ có giả định khác (vd enemy hạ xuống 5% Power lúc tới) thì sửa kỳ vọng theo spec và ghi lý do trong comment test.

### Task 5: Tường relic ở Boss / đích

**Files:**
- Create: `PowerBalancer/BalanceRelicWall.cs`
- Modify: `PowerBalancer/BalanceSuggester.cs` (`SuggestEnemies` gọi wall sau vòng lặp), `PowerBalancer/BalanceTargetPower.cs` (`Suggest` gọi wall sau khi cân xong mọi phase, rồi tính lại `Achieved` / `Passed` theo tổng mới), `PowerBalancer/BalanceWarnings.cs` (`Bosses`)
- Test: `Tests/PowerBalancer/BalanceRelicWallTests.cs`

**Interfaces:**
- Consumes: Task 3, Task 4, `BalanceSuggester.Analyze`, `BalanceDifficultyEvaluator`.
- Produces:
  - `public sealed class BalanceWallResult { public BalanceLevel Level; public BalanceScore Score; public List<BalanceScenarioReport> Reports; public List<string> WallNodes = new(); public List<BalanceConflict> Conflicts = new(); }`
  - `public static BalanceWallResult BalanceRelicWall.Raise(BalanceLevel source, BalanceSettings settings, BalanceConfigSO config, Func<float, bool> cancel)` — không làm gì (trả nguyên) khi level 1 phase, `!settings.includeRelics`, độ khó level Easy, hoặc đã đủ `relicRoutesMin`.
  - `public static bool BalanceRelicWall.IsWall(BalancePhase phase, BalanceNode node, int arrival, BalanceConfigSO.DifficultyTargets targets, BalanceConfigSO config)` — node trần có tỉ lệ trong `(bossRatioMax, relicWallRatioMax]`.

Thuật toán: phase từ cuối về đầu, chỉ phase có `config.ForPhase(phase, difficulty).relicRoutesMin > 0` và trần chưa Lock với `Source == GoalEnemy` (hoặc node Boss). Tỉ lệ từ `bossRatioMax + enemyRatioStep` tới `relicWallRatioMax`, bước `enemyRatioStep`: đặt trần = `Pretty(ratio × MedianArrivalPower)`, gọi `Constrain`, `Analyze`. Nhận bước nếu baseline thắng > 0 và mọi phase giữ `PhaseRoutes[p] ≥` min (hoặc không ít hơn trước khi nâng). Dừng ngay khi `RelicRoutes ≥ relicRoutesMin`. Hết mức ở phase này mà chưa đủ → giữ mức cao nhất đã nhận, sang phase trước (cộng dồn). Hết phase → conflict `RelicRoutes` kèm lý do (trần Lock / mất hướng chính P{n} còn {k} (cần {min}) / baseline thua).

- [ ] **Step 1: Write the failing tests:**
  - `Wall_SinglePhase_NoOp`, `Wall_Easy_NoOp`.
  - `Wall_RaisesGoalBoss_UntilRelicRoutes`: 2 phase, pool có relic tăng Power (dùng relic test có sẵn trong `BalanceRelicSessionTests` / `BalanceScenarioTests`), baseline thắng 100% → sau `Raise`: Boss P2 tăng, `Score.RelicRoutes ≥ relicRoutesMin` hoặc có conflict `RelicRoutes`; baseline `Wins > 0`.
  - `Wall_StopsBeforeLosingMainRoutes`: map 2 đường mà nâng Boss làm 1 đường thua hết → Boss giữ ở mức cuối còn đủ hướng, có conflict `RelicRoutes`.
  - `Wall_LockedCeiling_Conflict`.
  - `Warnings_WallBoss_NoBossTooHard` (BalanceAnalysisTests): Boss = 1.05 × Power lúc tới → không có `BossTooHard`; 1.2× → có.
- [ ] **Step 2: Run, verify fail.**
- [ ] **Step 3: Implement** `BalanceRelicWall`, gọi từ hai đường Suggest, `Bosses` bỏ qua node `IsWall`.
- [ ] **Step 4: Run** filter `HeroTower.Tests.PowerBalancer` → Passed.

### Task 6: Báo cáo theo node, cảnh báo mới, export

**Files:**
- Create: `PowerBalancer/BalanceNodeInsights.cs`
- Modify: `PowerBalancer/BalanceWarnings.cs` (`BalanceWarningType`, `Build`), `PowerBalancer/BalanceExport.cs`
- Test: `Tests/PowerBalancer/BalanceNodeInsightsTests.cs`

**Interfaces:**
- Consumes: Task 1–5, `BalanceAnalysis`.
- Produces:
  - `public enum BalanceNodeStatus { Anchor, Ceiling, RelicWall, Raised, Lowered, Kept, Unverified }`
  - `public sealed class BalanceNodeInsight { public string NodeKey; public int? ArrivalMin, ArrivalMedian, ArrivalMax; public double Ratio; public BalanceNodeStatus Status; public List<string> Reasons = new(); public List<string> Warnings = new(); public List<string> Scenarios = new(); }`
  - `public static Dictionary<string, BalanceNodeInsight> BalanceNodeInsights.Build(BalanceLevel level, BalanceAnalysis analysis, BalanceSettings settings, BalanceConfigSO config)` — chỉ node enemy. Gọi `Constrain` trên **bản sao** để lấy `bounds` (không sửa draft).
  - `BalanceWarningType` thêm: `BelowAnchor, PaceDrop, PaceSpike, AboveCeiling, NeedsRelic, Unbeatable, ScenarioBlocks, Unverified`.

Luật cảnh báo (spec §5, §6): Dưới mốc · Tụt nhịp và Tăng đột ngột xét dọc từng `PhaseMainRoutes[p]` (tách `route.Key` theo `>`, lọc node enemy theo thứ tự) · Vượt trần · Cần relic (≥ `MaxArrivalPower` baseline nhưng `<` max của một kịch bản relic) · Không vượt được (≥ max mọi kịch bản đã chạy) · Kịch bản X làm thua ở đây (`LoseReasons` / trace của report relic có node này là bước thua trong khi baseline qua) · Một phần lượt không đánh nổi (≥ `MinArrivalPower`) · Chưa kiểm chứng. `Scenarios` = dòng "baseline a · b · c", "relic min–max", "RV {node}: …", "Tất cả RV: …" cho các report đã có trong `analysis`.

- [ ] **Step 1: Write the failing tests:** `Insights_AnchorAndCeilingLabeled`, `Insights_OpeningBelowAnchor_WarnsAndReasonNamesAnchor` (Reason chứa "2,222"), `Insights_PaceDropAlongMainRoute`, `Insights_UnreachedNode_Unverified`, `Insights_DoesNotMutateDraft`, `Warnings_Build_IncludesProgressionTypes`.
- [ ] **Step 2: Run, verify fail.**
- [ ] **Step 3: Implement** + `BalanceWarnings.Build` thêm cảnh báo từ insights + `BalanceExport.ToJson` thêm mảng `nodes` (`key, arrivalMin, arrivalMedian, arrivalMax, ratio, status, reasons, warnings`).
- [ ] **Step 4: Run** filter `HeroTower.Tests.PowerBalancer` → Passed.

### Task 7: Window — cột mới trong bảng Node và dòng ▸ chi tiết

**Files:**
- Modify: `PowerBalancer/LevelPowerBalancerWindow.cs` (`DrawNodes`, `DrawEntityRow`, `Analyze`, `UseSuggestion`, `UseTarget`)

**Interfaces:**
- Consumes: `BalanceNodeInsights.Build`, `BalanceSuggestResult.Conflicts`, `BalanceTargetResult.Conflicts`.

- [ ] **Step 1: Implement** (IMGUI, không có test tự động):
  - Lưu `_insights` sau `Analyze()`; `ClearAnalysis` xoá nó.
  - Header bảng thêm `Power lúc tới (min · TV · max)`, `Tỉ lệ`, `Trạng thái`. Dòng entity đầu của node enemy hiện 3 cột (định dạng `N0`), "— chưa lượt nào tới —" khi null. Nhãn trạng thái: `Mốc cuối P{n}`, `Trần P{n}`, `Tường relic`, `↑ Tăng`, `↓ Giảm`, `= Giữ`, `Chưa kiểm chứng`, thêm `⚠` khi có cảnh báo.
  - Foldout ▸ theo node (`HashSet<string> _openNodes`) hiện `Reasons`, mốc / trần, `Scenarios`, `Warnings` bằng `wordWrappedMiniLabel`.
  - Chưa Analyze → không hiện cột mới (chỉ header cũ), giữ HelpBox "chưa Analyze".
  - Message sau Suggest / Target: dòng "CHƯA ĐẠT — bị nhường: …" khi có conflicts.
- [ ] **Step 2: Verify compile** — `unity recompile --format json …` không lỗi; full suite filter `HeroTower.Tests.PowerBalancer` → Passed.
- [ ] **Step 3: Nhờ user mở window với Level_35**, bấm Analyze, xem cột và ▸ (đối chiếu mockup `.superpowers/brainstorm/1340-1792461228/content/node-report.html`, phương án A).

### Task 8: Nghiệm thu Level_35, chạy Level_45/50, tài liệu

**Files:**
- Create (scratchpad, không vào repo): script `l35_progression.cs` cho `unity command eval_file`
- Modify: `docs/superpowers/testing/PowerBalancer_GD_Guide.md`
- Create: `docs/superpowers/summaries/PowerBalancer_Summary_7.md`

- [ ] **Step 1: Script nghiệm thu** — load `BalanceConfig.asset`, `RelicDatabaseSO`, `BalanceLevelReader.Read(Level_35_P1 root, db, issues, true)`, đặt độ khó phase như GD; kiểm `BalanceProgression.Anchor(P1) == "Node_11"`, giá trị 2,222; chạy `SuggestEnemies` và `BalanceTargetPower.Suggest` (chế độ Level và PerPhase, vài Target); ghi ra txt: giá trị mọi enemy mở đầu P2 (phải > 2,222), conflicts, số hướng chính / hướng nhờ relic, xác nhận asset không đổi (`BalanceApply.Fingerprint` trước = sau).
- [ ] **Step 2: Run** `unity command eval_file --file <abs path> --detach` → `unity job wait <id>`; đọc txt. Kỳ vọng: không enemy mở đầu P2 nào ≤ 2,222.
- [ ] **Step 3: Chạy tương tự Level_45, Level_50**, ghi số liệu.
- [ ] **Step 4: Full EditMode suite** — `unity command run_tests --mode EditMode --timeout 900 --result-only …` → Passed hết.
- [ ] **Step 5: Cập nhật GD guide** (luật mốc / trần / nhịp / tường relic, thứ tự ưu tiên, cột mới trong bảng Node, config mới) và viết Summary 7 (thay đổi, kết quả Level_35/45/50, việc còn mở). Không commit.
