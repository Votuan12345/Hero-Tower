# Power Balancer — Target Power Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** GD nhập Target tổng Power của map (cả level hoặc từng phase). Nút "Suggest theo Target" phân bổ Power cho node sao cho tổng map nằm trong sai số, số ≥ 10 chia hết cho 10, baseline vẫn thắng.

**Architecture:** File mới `BalanceTargetPower.cs` chứa toàn bộ logic thuần (tổng map, chia Target, thuật toán cân lần lượt phase 1 → n), dùng lại mô phỏng / làm đẹp số / chia enemy của `BalanceSuggester`. Window chỉ lo nhập liệu (EditorPrefs) và hiển thị kết quả. Export thêm khối target.

**Tech Stack:** Unity 6000.0 Editor C#, NUnit EditMode; verify bằng Unity CLI (`unity recompile`, `unity command run_tests`).

**Spec:** `docs/superpowers/specs/2026-10-19-power-balancer-target-power-design.md`

## Global Constraints

- Tool chỉ ghi `EntityEntry.powerOverride` qua Apply cũ; không đổi Start Power, layout, loại item, RV, Ambush power.
- Tổng map = Enemy + Boss (`Value`) + Buff không RV (`Value`) + Ambush (`AmbushPower`) của mọi node trong phase (kể cả Lock, kể cả node không tới được). Không tính DeBuff, Multiplier, item RV, Weapon / Armor / Boom / Key / Reward Room thưởng.
- Mọi giá trị tool đặt dùng `BalanceSuggester.PrettyValue(v, config.prettifySignificantDigits, roundDown: false, config.prettifyMultiple)`. Riêng Multiplier không làm đẹp, chỉ kẹp `multiplierMin..multiplierMax`.
- Config mặc định: `targetTolerance = 0.1f`, `targetIterations = 12`, `targetBuffScaleMin = 0f`, `targetBuffScaleMax = 5f`, `targetEnemyRatioBand = 0.15f`.
- Điều kiện nhận 1 vòng khi cân phase p: `report.PhaseCompletions[p] > 0` (baseline: không relic, không RV).
- Chế độ Cả level: bù lệch, Target còn lại = Target level − tổng đã đạt của phase 1..p, chia cho các phase sau theo tỉ lệ đã chuẩn hoá. Chấm một Đạt / Chưa cho cả level.
- Không commit (user tự commit). Text UI / message bằng tiếng Việt, số có dấu phẩy ngăn nghìn (`value.ToString("N0", CultureInfo.InvariantCulture)`).
- Không đổi hành vi các nút cũ (Suggest Item thường, Suggest Enemy + Boss, Suggest RV, Làm đẹp số).

## Review Focus

- Target nhỏ hơn mức tối thiểu đạt được (Power vào phase quá lớn) → giữ bản gần nhất, message có lý do, không treo / không lặp vô hạn.
- Giảm số phase 1 khi phase 2 còn số cũ rất to → phase 1 vẫn giảm được (chỉ xét qua phase 1), sau đó phase 2 được cân lại tới khi qua được.
- Node Lock trong phase: không đổi giá trị nhưng vẫn cộng vào tổng.
- Phase có tổng hiện tại = 0 ở chế độ Cả level → chia đều phần còn lại, không chia cho 0.
- Level 1 phase: chế độ Cả level và Từng phase cho cùng kết quả, chỉ có 1 ô Target.

---

### Task 1: Tổng map, chia Target và config

**Files:**
- Create: `Assets/_Game/Scripts/ToolEditor/Editor/PowerBalancer/BalanceTargetPower.cs`
- Modify: `Assets/_Game/Scripts/ToolEditor/Editor/PowerBalancer/BalanceConfigSO.cs` (thêm header "Target Power" sau header "Đề xuất")
- Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/PowerBalancer/BalanceTargetPowerTests.cs`

**Interfaces:**
- Produces:
  - `public enum BalanceTargetMode { None, Level, PerPhase }`
  - `public sealed class BalanceTargetInput { public BalanceTargetMode Mode; public long LevelTarget; public List<long> PhaseTargets = new(); public List<double> Shares = new(); }`. `Shares` dùng cho chế độ Level, cùng độ dài với số phase, không cần cộng đủ 1.
  - `public static class BalanceTargetPower`
    - `public static bool Counts(BalanceEntity e)` — true cho Enemy / Boss, Item Buff không RV, Ambush.
    - `public static long MapTotal(BalancePhase phase)` — tổng theo Global Constraints (Ambush cộng `AmbushPower`, còn lại cộng `Value`), dùng `long`.
    - `public static List<double> CurrentShares(BalanceLevel level)` — tỉ lệ `MapTotal` từng phase / tổng. Tổng = 0 thì chia đều.
    - `public static List<long> Split(long total, IReadOnlyList<double> shares)` — chia theo tỉ lệ đã chuẩn hoá. Share ≤ 0 hoặc mọi share = 0 → phase đó nhận phần đều của tổng (spec §3). Làm tròn về `long`, tổng các phần = `total`.
  - Config: 5 trường trong Global Constraints, kèm `[Tooltip]` tiếng Việt như spec §6.

- [ ] **Step 1: Write the failing tests** trong `BalanceTargetPowerTests` (dùng `BalanceTestLevels`):
  - `MapTotal_CountsEnemyBossBuffAmbush_SkipsDebuffMultiplierRv`: phase có Enemy(100), Boss(300), Buff(50), Buff RV(1000), Debuff(40), Multiplier(3), Ambush (`AmbushPower = 70`) → `Assert.AreEqual(520, MapTotal(phase))`.
  - `MapTotal_LockedAndUnreachableStillCount`: Enemy(200) Locked trên node không nối cạnh nào → tổng chứa 200.
  - `Split_ByShares_SumsToTotal`: `Split(10000, {1, 3, 6})` → `{1000, 3000, 6000}`. `Split(1001, {1,1,1})` có tổng 1001.
  - `Split_ZeroShares_SplitsEvenly`: `Split(900, {0, 0, 0})` → `{300, 300, 300}`.
  - `CurrentShares_EmptyLevel_IsEven`: level 2 phase không có entity → `{0.5, 0.5}`.
- [ ] **Step 2: Run tests, verify fail** — `unity recompile --format json --project-path "G:/Project Unity/Hero Tower"` báo lỗi compile vì thiếu `BalanceTargetPower` (expected).
- [ ] **Step 3: Implement** config fields + `BalanceTargetPower` (4 hàm trên, có comment tiếng Việt như code xung quanh).
- [ ] **Step 4: Run tests, verify pass** — `unity status --until-ready …` rồi `unity command run_tests --mode EditMode --filter HeroTower.Tests.PowerBalancer.BalanceTargetPowerTests --timeout 900 --result-only --project-path "G:/Project Unity/Hero Tower"` → mọi test Passed.

### Task 2: Thuật toán "Suggest theo Target"

**Files:**
- Modify: `BalanceTargetPower.cs` (thêm kết quả + `Suggest`)
- Modify: `BalanceSuggester.cs` — đổi `Split(List<BalanceEntity>, int)` từ `private` sang `internal static` để dùng lại. Không đổi logic.
- Test: `BalanceTargetPowerTests.cs`

**Interfaces:**
- Consumes: Task 1; `BalanceScenarioRunner.RunAll / Summarize / Baseline(settings)`; `BalanceConfigSO.ForPhase`; `BalanceSuggester.PrettyValue`, `BalanceSuggester.Split`.
- Produces:
  - `public sealed class BalancePhaseTargetResult { public int Phase; public long Target; public long Achieved; public bool Passed; public string Reason; public List<string> UnreachedNodes = new(); }`
  - `public sealed class BalanceTargetResult { public BalanceLevel Level; public BalanceTargetMode Mode; public long LevelTarget; public long LevelAchieved; public bool Passed; public List<BalancePhaseTargetResult> Phases = new(); public BalanceScore Score; public List<BalanceScenarioReport> Reports = new(); public string Note = ""; }`
  - `public static BalanceTargetResult Suggest(BalanceLevel source, BalanceTargetInput input, BalanceSettings settings, BalanceConfigSO config, Func<float, bool> cancel)` — làm trên `source.Clone()`, không đổi `source`.
  - `public static string Describe(BalanceTargetResult r)` — message nhiều dòng theo spec §7: dòng `Cả level: 548,000 / 550,000 (−0.4%) — Đạt` (chỉ chế độ Level), rồi mỗi phase `P2: 49,800 / 50,000 (−0.4%) — Đạt`. Có lý do và danh sách node không tới nếu có.

**Thuật toán (spec §5) — phần chữ ký không tự quyết được:**

```
targets = Mode == PerPhase ? PhaseTargets : Split(LevelTarget, Shares)
oldIn[p] = Power vào phase p (trung vị PhaseEndPower[p-1] của lượt baseline trên source; p=0: StartPower)
for p in 0..n-1:
  if Mode == Level && p > 0: targets[p..] = Split(LevelTarget - Σ achieved[0..p-1], Shares[p..])  (≤ 0 → 0, phase cố đạt mức nhỏ nhất, Reason ghi "Target còn lại ≤ 0")
  s = 1, d = 0, best = null
  for i in 0..targetIterations-1:
     results = RunAll(current, Baseline(settings)); report = Summarize(...)
     arrival = report.MedianArrivalPower
     candidate = current.Clone(); set phase p (node chưa Lock):
        Buff không RV = Pretty(buffRatio * s * arrival)
        DeBuff không RV = Pretty(debuffRatio * arrival)
        Multiplier = clamp(min, max)
        Enemy/Boss: Split(unlocked, Pretty(clamp(ratio + d, 0.05, 2) * arrival) - lockedSum), ratio = isBoss ? (bossMin+bossMax)/2 : enemyRatio; mỗi phần Pretty
        node không có trong arrival: giá trị * (newIn[p] / oldIn[p]) rồi Pretty; ghi vào UnreachedNodes
     total = MapTotal(candidate phase p)
     accept chỉ khi Summarize(RunAll(candidate)).PhaseCompletions[p] > 0; best = candidate gần target nhất
     if |total - target| <= tolerance * target: break
     điều chỉnh: s *= sqrt(target / total) (hãm), kẹp [scaleMin, scaleMax];
                 nếu s đã ở biên theo đúng hướng cần → d += enemyRatioStep * sign(target - total), kẹp ±band
     current = candidate (luôn đi tiếp từ bản vừa thử, như SuggestEnemies)
  current = best ?? current trước phase p; ghi BalancePhaseTargetResult
```
- Không vòng nào qua được phase p: giữ bản trước phase p, `Passed = false`, `Reason = "Không tìm được bộ số qua được phase p+1 — kiểm tra node Lock / mechanic."`.
- Chưa đạt sau mọi vòng: `Reason` ghi tổng nhỏ / lớn nhất đã thấy và `P_in`, ví dụ `"Tổng tối thiểu đạt được 412,000 > Target 300,000 — Power vào phase quá lớn (180,000). Giảm Target phase trước hoặc Start Power."` (vượt trên) hoặc `"Tổng tối đa … < Target … — Power vào phase quá nhỏ (…)."` (thiếu).
- Cuối cùng: `Score` = `BalanceDifficultyEvaluator.Evaluate(settings.difficulty, config, baseline, relicReports, level.IsMultiPhase, settings.includeRelics)` trên bản cuối, giống `BalanceSuggester.Analyze` (đổi `Analyze` sang `internal static` để dùng lại). `Passed` = Level: `|LevelAchieved − LevelTarget| ≤ tol × LevelTarget`; PerPhase: mọi phase Passed.

- [ ] **Step 1: Write the failing tests** (`_settings = runs 200, seed 1, Normal`; config default):
  - `Suggest_SinglePhase_ReachesTargetWithinTolerance`: line s–b(Buff 10)–e1(Enemy 10)–b2(Buff 10)–e2(Enemy 10)–e3(Enemy 10)–end, start 100, PerPhase Target 2000 → `Phases[0].Passed`, `|Achieved − 2000| ≤ 200`, `MapTotal(result.Level.Phases[0]) == Phases[0].Achieved`.
  - `Suggest_AllValuesAtLeastTenAreMultiplesOfTen`: cùng level → mọi entity `IsNumeric` không phải Multiplier có `Value < 10 || Value % 10 == 0`.
  - `Suggest_BaselineStillWins`: chạy `BalanceScenarioRunner.Run(result.Level, Baseline(_settings), _config, null).Wins > 0`.
  - `Suggest_LockedEntityUnchangedButCounted`: e1 Locked Value 500 → sau Suggest vẫn 500, và `Achieved` = `MapTotal` (có 500).
  - `Suggest_DoesNotMutateSource`: giá trị của level gốc giữ nguyên.
  - `Suggest_ShrinkPhase1_NotBlockedByBloatedPhase2`: 2 phase (helper giống `TwoPhase` trong `BalanceSuggesterTests`): phase 1 Enemy(5000) start 10000, phase 2 Enemy(14000). PerPhase targets {600, 1000}, start 1000 → phase 1 `Achieved` < 5000 và level cuối baseline thắng.
  - `Suggest_LevelMode_LaterPhaseCompensates`: 2 phase, phase 1 Lock Enemy(3000) (tổng phase 1 ≥ 3000 cố định), Level Target 4000, shares {0.5, 0.5} → `Phases[1].Target == 4000 − Phases[0].Achieved`; `LevelAchieved == Phases[0].Achieved + Phases[1].Achieved`.
  - `Suggest_UnreachableTarget_KeepsClosestWithReason`: start 1000, 1 enemy, PerPhase Target 10 → `Passed == false`, `Reason` chứa `"quá lớn"`, baseline vẫn thắng.
  - `Suggest_UnreachedNode_ScaledAndListed`: node Enemy(900) phía sau Door không có Lever → `UnreachedNodes` chứa id đó.
  - `Describe_FormatsThousands`: `Describe` của kết quả dựng tay (Target 50000, Achieved 49800, Passed) chứa `"49,800 / 50,000"` và `"Đạt"`.
- [ ] **Step 2: Run tests, verify fail** (compile lỗi thiếu `Suggest`).
- [ ] **Step 3: Implement** theo khung trên; dùng `long` / `checked` cho tổng (tràn → bắt `OverflowException`, phase không nhận vòng đó).
- [ ] **Step 4: Run** filter `HeroTower.Tests.PowerBalancer` → toàn bộ Passed (gồm test cũ của Suggester).

### Task 3: Giao diện window

**Files:**
- Modify: `Assets/_Game/Scripts/ToolEditor/Editor/PowerBalancer/LevelPowerBalancerWindow.cs` (`DrawPhases`, `DrawNodes` hàng nút Suggest, thông báo)

**Interfaces:**
- Consumes: Task 1–2 (`BalanceTargetInput`, `BalanceTargetPower.MapTotal / CurrentShares / Suggest / Describe`), `UseSuggestion` pattern hiện có.
- Produces: không.

- [ ] **Step 1: Implement**
  - EditorPrefs key prefix `"HeroTower.PowerBalancer.Target."` + GUID của root LevelConfig: lưu mode (int), level target (string của long), từng phase target và share. Theo cách `LoadPhaseDifficulty` / `SavePhaseDifficulty`.
  - Trong `DrawPhases`: dòng `EnumPopup` "Target Power" (`Không dùng / Cả level / Từng phase`, hiển thị tiếng Việt qua `GUIContent[]`). Chế độ Cả level: `LongField` "Target cả level" + nút "Lấy tỉ lệ hiện tại" (gán `CurrentShares(_draft)`). Mỗi dòng phase thêm: tổng map hiện tại của `_draft` (`N0`, khi đã Reload) + ô `% chia` (Level) hoặc `LongField` Target (PerPhase).
  - Đổi Target / mode → `ClearAnalysis()` như đổi độ khó phase.
  - Hàng nút Suggest: thêm nút "Suggest theo Target", `DisabledScope` khi `blocked`, hoặc mode None, hoặc có Target ≤ 0. Bấm → `Guard(() => UseTarget(BalanceTargetPower.Suggest(_draft, input, settings, config, Cancel)))`. `UseTarget` gán `_draft = result.Level`, `ClearAnalysis()`, `_message = BalanceTargetPower.Describe(result)`.
  - HelpBox thứ tự gợi ý: thêm dòng `"Dùng Target: Suggest theo Target → Suggest RV → Analyze → Apply."`
- [ ] **Step 2: Compile** — `unity recompile --format json …` → 0 errors.
- [ ] **Step 3: Kiểm tra tay (user)** — mở `HeroTower/Power Balancer/Open Tool`, chọn Level_5 + Relic Database, Reload, chế độ Từng phase, Target 100 / 1,000 / 10,000, bấm Suggest theo Target → message hiện 3 dòng phase. (CLI không chụp được EditorWindow — nhờ user xem.)

### Task 4: Export JSON + chạy trên level thật + tài liệu

**Files:**
- Modify: `BalanceExport.cs` — thêm `[Serializable] class TargetRow { public int phase; public long target; public long achieved; public bool passed; public string reason; }` và vào `Root`: `public string targetMode; public long levelTarget; public long levelAchieved; public List<TargetRow> targets = new();`. `ToJson` nhận thêm tham số tùy chọn `BalanceTargetResult target = null`; window giữ `_lastTarget` (xoá khi `Invalidate` / sửa số) và truyền vào.
- Modify: `docs/superpowers/testing/PowerBalancer_GD_Guide.md` — mục Target Power (2 chế độ, đối tượng tính / không tính, sai số, bù lệch, thứ tự nút, khi không đạt thì làm gì).
- Test: `BalanceApplyTests.cs` (nơi đang test Export) — `Export_IncludesTargetBlock`: JSON chứa `"levelTarget"` và `"achieved"` khi truyền target, và không lỗi khi `null`.

- [ ] **Step 1: Write failing test** `Export_IncludesTargetBlock`.
- [ ] **Step 2: Implement** Export + window truyền `_lastTarget`.
- [ ] **Step 3: Run full EditMode** — `unity command run_tests --mode EditMode --timeout 900 --result-only …` → Failed 0.
- [ ] **Step 4: Chạy trên level thật** bằng `unity command eval_file --detach` (script trong scratchpad): Level_5 và Level_45, PerPhase {100, 1,000, 10,000} và Level mode 500,000 → ghi Achieved / Passed / thời gian chạy của từng phase.
- [ ] **Step 5: Cập nhật GD guide + summary** `docs/superpowers/summaries/PowerBalancer_Summary_5.md` (thay đổi từ Summary 4: seed theo phase, Teleport, node ảo, làm tròn bội 10, Target Power + kết quả Step 4).
