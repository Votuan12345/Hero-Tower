# Relic System — Giai đoạn 1 (Foundation + Relic Core) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Dựng framework Relic (data, runtime, pipeline Preview/Commit, Energy, eligibility, reroll, Relic Book) gắn vào gameplay hiện tại, kèm 4 relic mẫu: Power Boost, Kill Combo, Item Amplifier, Weapon Chain.

**Architecture:** Logic thuần C# (`RelicRunState`, `RelicEligibility`, `RelicRoller`, `RerollBudget`, `MapContentTracker`, relic runtime) tách khỏi `RelicManager` (MonoBehaviour orchestration). Modifier thuần chạy trong `InteractionResolver` (preview + resolve thật), state chỉ đổi ở Commit qua điểm hội tụ `EnemyEntity.OnDefeated` và `WeaponReceivedEvent`. Cả level = phase 0 (phase contract tối thiểu).

**Tech Stack:** Unity 2022.3.62f2, C#, UniTask, DOTween, Odin Inspector, TextMeshPro, `EventBus<T>`, Unity Test Framework 1.6.0 (EditMode).

**Spec:** `docs/superpowers/specs/2026-10-01-relic-system-design.md` (Rev 6) — đọc kèm plan này. Phần nối phase: `specs/2026-10-02-multi-phase-level-design.md` §12.

## Global Constraints

- Namespace mới: `HeroTower.Relic` (runtime + SO), `HeroTower.Tests.Relic` (test). Event mới đặt trong `HeroTower.Events` (`Gameplay/GameEvents.cs`).
- Không tạo `.asmdef`. Test đặt dưới `Assets/_Game/Scripts/ToolEditor/Editor/Tests/Relic/` (thư mục `Editor` → `Assembly-CSharp-Editor`).
- Field private dùng `[SerializeField]`; guard bằng early return; comment ít; sửa đúng chỗ, không refactor lan.
- Không đụng `GodGuidesPathfinder`. Không hỗ trợ node nhiều enemy.
- Làm tròn: `RelicMath.RoundHalfUp` — 0.5 làm tròn **xa 0** (2.5 → 3, −2.5 → −3), Round sau **mỗi** modifier.
- Giá trị pin từ spec: `MaxEnergy = 10`, `MaxRelics = 5`, Energy theo tier I/II/III/IV = 1/2/3/4, `rerollCoinCost = 200`, `maxAdRerollsPerRun = 2`, `coinFallbackAdMode = ReplacesCoinSlot`, popup cần eligible ≥ 3, Reroll cần eligible ≥ 4, `ChoiceCount = 3`.
- Relic mẫu: Power Boost 150%, Kill Combo x2 ở kill thứ 4, Item Amplifier x1.5, Weapon Chain x1.5.
- Popup chọn relic: `Time.timeScale = 0`, tween `SetUpdate(true)`, không nút Close.
- **Git: không commit.** User tự commit. Các bước "Commit" trong plan = báo lại danh sách file đã tạo/sửa của task (kèm `.meta`) để user tự add.
- Chạy test: Unity Test Runner (Window ▸ General ▸ Test Runner ▸ EditMode) hoặc Unity MCP `run_tests` (mode `EditMode`). Sau mỗi sửa code: Unity compile xong, Console không có error.

## Review Focus

1. **Popup bật giữa lúc revive fade / tutorial đang chạy / level đã kết thúc** — người chơi mong popup chỉ hiện khi đã thật sự rảnh tay ở Idle. Test thủ công ở Task 10 Step 5.
2. **Một enemy bị đếm kill 2 lần** (`OnDefeated` gọi lặp, hoặc Bomber despawn trễ) — mong mỗi enemy chỉ cộng Energy/counter 1 lần. Guard `IsActive` + test thủ công ở Task 11 Step 4.
3. **Projected power lệch Power thực nhận khi có Item Amplifier trên Debuff sát ngưỡng chết** — mong nếu preview báo chết thì thực tế cũng chết và ngược lại. Test thủ công ở Task 12 Step 6.
4. **Save cũ không có `discoveredRelicIds`** — mong không crash, Book rỗng. Test ở Task 8.
5. **Thiếu Coin ở lượt Reroll đầu / eligible đúng 3** — mong nút đổi sang Ads (không disabled) và ẩn hẳn khi eligible = 3. Test ở Task 6.

---

## File Structure

**Tạo mới — `Assets/_Game/Scripts/Gameplay/Relic/`**
| File | Trách nhiệm |
|---|---|
| `RelicMath.cs` | `RoundHalfUp`, `Scale` |
| `PowerValue.cs` | Giá trị Power additive / multiplier |
| `RelicContexts.cs` | `KillContext`, `ItemContext`, `WeaponContext`, `RelicActionContext`, `RelicPowerChange`, enum `KillSource`, `WeaponSource` |
| `RelicInterfaces.cs` | `IRelicInstantEffect`, `IKillRewardModifier`, `IItemValueModifier`, `IOnEnemyKilled`, `IOnWeaponReceived`, `IOnPhaseEntered`, `IRelicModifierView` |
| `RelicRuntime.cs` | Base runtime |
| `RelicRunState.cs` | Owned relic, pipeline, Energy |
| `RelicEligibility.cs` | Lọc pool (static) |
| `RelicRoller.cs` | Bốc 3 relic, rule reroll (static) |
| `RerollBudget.cs` | Budget reroll theo Run |
| `MapContentTracker.cs` | Đếm mechanic còn lại của map hiện tại + `RelicMechanicClassifier` (lõi theo data) |
| `PhaseContentScanner.cs` | Quét tĩnh `spawnConfigs` của config phase kế → `RelicMechanic` (spec Relic §7.2 Rev 6) |
| `Effects/PowerBoostRelic.cs`, `Effects/KillComboRelic.cs`, `Effects/ItemAmplifierRelic.cs`, `Effects/WeaponChainRelic.cs` | SO + Runtime mỗi relic |

**Tạo mới — `Assets/_Game/Scripts/Data/SO/Relic/`**: `RelicDataSO.cs` (+ enum `RelicMechanic`, `RelicCategory`), `RelicPoolSO.cs`, `RelicDatabaseSO.cs` (+ enum `CoinFallbackAdMode`).

**Tạo mới — `Assets/_Game/Scripts/Manager/RelicManager.cs`**

**Tạo mới — `Assets/_Game/Scripts/UI/Relic/`**: `RelicChoosePopup.cs`, `RelicCard.cs`, `EnergyRingView.cs`, `RelicIconFlyView.cs`, `RelicTabButton.cs`, `CurrentRelicsPanel.cs`, `RelicBookPanel.cs`, `RelicBookSlot.cs`.

**Tạo mới — test `Assets/_Game/Scripts/ToolEditor/Editor/Tests/Relic/`**: `RelicMathTests.cs`, `RelicRunStatePipelineTests.cs`, `SampleRelicTests.cs`, `RelicEnergyTests.cs`, `RelicSelectionTests.cs`, `MapContentTrackerTests.cs` (gồm test `PhaseContentScanner`), `RelicSaveTests.cs`.

**Sửa:** `Gameplay/GameEnums.cs`, `Gameplay/GameEvents.cs`, `Data/SO/Entity/EnemyDataSO.cs`, `Data/SO/Level/LevelConfigSO.cs`, `Data/Runtime/PlayerData.cs`, `Manager/DataManager.cs`, `Gameplay/Map/MapController.cs`, `Gameplay/Entity/EnemyEntity.cs`, `Gameplay/Entity/BossEntity.cs`, `Gameplay/Entity/BomberEntity.cs`, `Gameplay/Player/InteractionResolver.cs`, `Gameplay/Player/PlayerInteractionHandler.cs`, `Manager/BoosterManager.cs`, `Manager/GameManager.cs`, `Manager/Tutorial/LeverTutorialManager.cs`, `Manager/Tutorial/TeleportTutorialManager.cs`, `Manager/Tutorial/WeaponTrapTutorialManager.cs`, `Manager/UIManager.cs`, `UI/InGameUI.cs`, `UI/HomePanel.cs`.

---

### Task 1: Test harness + `RelicMath` + `PowerValue`

**Files:**
- Create: `Assets/_Game/Scripts/Gameplay/Relic/RelicMath.cs`, `Assets/_Game/Scripts/Gameplay/Relic/PowerValue.cs`
- Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/Relic/RelicMathTests.cs`

**Interfaces:**
- Produces: `static int RelicMath.RoundHalfUp(float value)`, `static int RelicMath.Scale(int value, float multiplier)`; `readonly struct PowerValue { bool IsMultiplier; int Delta; float Factor; static PowerValue Additive(int delta); static PowerValue Multiplier(float factor); PowerValue Scale(float k); int ApplyTo(int power); }`

- [ ] **Step 1: Write the failing test**

```csharp
namespace HeroTower.Tests.Relic
{
    public class RelicMathTests
    {
        [TestCase(2.5f, 3)] [TestCase(-2.5f, -3)] [TestCase(35.55f, 36)] [TestCase(7.4f, 7)] [TestCase(0f, 0)]
        public void RoundHalfUp_RoundsHalfAwayFromZero(float input, int expected)
            => Assert.AreEqual(expected, RelicMath.RoundHalfUp(input));

        [Test] public void Scale_GddExample() => Assert.AreEqual(36, RelicMath.Scale(237, 0.15f));

        [Test] public void PowerValue_AdditiveScale_KeepsSign()
        {
            Assert.AreEqual(30, PowerValue.Additive(20).Scale(1.5f).Delta);
            Assert.AreEqual(-30, PowerValue.Additive(-20).Scale(1.5f).Delta);
            Assert.AreEqual(8, PowerValue.Additive(5).Scale(1.5f).Delta);
        }

        [Test] public void PowerValue_MultiplierScale_MultipliesFactor()
        {
            var v = PowerValue.Multiplier(2f).Scale(1.5f).Scale(2f);
            Assert.AreEqual(6f, v.Factor, 1e-4f);
            Assert.AreEqual(60, v.ApplyTo(10));
        }

        [Test] public void PowerValue_ApplyTo_Additive() => Assert.AreEqual(7, PowerValue.Additive(-3).ApplyTo(10));
    }
}
```

- [ ] **Step 2: Run test to verify it fails**

Run: Test Runner EditMode → `HeroTower.Tests.Relic.RelicMathTests`
Expected: compile error `RelicMath`/`PowerValue` không tồn tại. **Nếu lỗi là `NUnit`/`TestCase` không tồn tại** → thư mục `Editor` không thấy NUnit: dừng lại và báo user trước khi đi tiếp (không tự tạo asmdef).

- [ ] **Step 3: Implement `RelicMath` và `PowerValue`**

`RoundHalfUp(x) = sign(x) * floor(|x| + 0.5)`. `Scale(v, k) = RoundHalfUp(v * k)`. `PowerValue.Scale`: additive → `Delta = RelicMath.Scale(Delta, k)`; multiplier → `Factor *= k` (không round). `ApplyTo`: additive → `power + Delta`; multiplier → `RoundHalfUp(power * Factor)`.

- [ ] **Step 4: Run test to verify it passes** — Expected: 9 PASS.

- [ ] **Step 5: Báo file** — liệt kê file đã tạo/sửa của task (kèm `.meta`) cho user tự commit. Không chạy `git`.

---

### Task 2: Data — `RelicDataSO`, `RelicPoolSO`, `RelicDatabaseSO`, `energyTier`, pool override

**Files:**
- Create: `Assets/_Game/Scripts/Data/SO/Relic/RelicDataSO.cs`, `RelicPoolSO.cs`, `RelicDatabaseSO.cs`, `Assets/_Game/Scripts/Gameplay/Relic/RelicRuntime.cs`
- Modify: `Assets/_Game/Scripts/Gameplay/GameEnums.cs` (thêm `EnemyEnergyTier`), `Assets/_Game/Scripts/Data/SO/Entity/EnemyDataSO.cs`, `Assets/_Game/Scripts/Data/SO/Level/LevelConfigSO.cs`
- Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/Relic/RelicSelectionTests.cs` (tạo file, fixture `RelicDatabaseTests`)

**Interfaces:**
- Produces:
  - `abstract class RelicRuntime { protected RelicRuntime(RelicDataSO data); RelicDataSO Data { get; } string Id => Data != null ? Data.relicId : string.Empty; }` (return type của `CreateRuntime`)
  - `HeroTower.Shared.EnemyEnergyTier { I = 1, II = 2, III = 3, IV = 4 }`
  - `[Flags] enum RelicMechanic { None = 0, Enemy = 1, Weapon = 2, NegativeItem = 4, Item = 8, Bomb = 16 }`; `enum RelicCategory { PowerGrowth, Risk, KillCombo, ItemMapInteraction }`
  - `abstract class RelicDataSO : ScriptableObject { public string relicId; public Sprite icon; public string displayName; [TextArea] public string description; public RelicCategory category; public RelicMechanic requiredMechanic; public abstract RelicRuntime CreateRuntime(); public virtual string FormatDescription(int currentPower) => description; }`
  - `class RelicPoolSO : ScriptableObject { [SerializeField] List<RelicDataSO> relics; public IReadOnlyList<RelicDataSO> Relics; }`
  - `enum CoinFallbackAdMode { ReplacesCoinSlot, ConsumesAdSlot }`
  - `class RelicDatabaseSO : ScriptableObject` — serialized: `relics` (List), `maxEnergy = 10`, `maxRelics = 5`, `energyPerTier = {1,2,3,4}` (int[4]), `rerollCoinCost = 200`, `maxAdRerollsPerRun = 2`, `coinFallbackAdMode = ReplacesCoinSlot`; API: `IReadOnlyList<RelicDataSO> Relics`, `int MaxEnergy`, `int MaxRelics`, `int RerollCoinCost`, `int MaxAdRerollsPerRun`, `CoinFallbackAdMode CoinFallbackAdMode`, `int GetEnergyForTier(EnemyEnergyTier tier)`, `RelicDataSO Find(string relicId)`
  - `EnemyDataSO.energyTier` (`public EnemyEnergyTier energyTier = EnemyEnergyTier.I;`, Odin `[BoxGroup]` theo style file)
  - `LevelConfigSO.relicPoolOverride` (`public RelicPoolSO relicPoolOverride;`, Odin optional)
  - `[CreateAssetMenu]` cho 3 SO mới (menu `HeroTower/Relic/...`).

- [ ] **Step 1: Write the failing test**

```csharp
public class RelicDatabaseTests
{
    [TestCase(EnemyEnergyTier.I, 1)] [TestCase(EnemyEnergyTier.II, 2)]
    [TestCase(EnemyEnergyTier.III, 3)] [TestCase(EnemyEnergyTier.IV, 4)]
    public void GetEnergyForTier_DefaultTable(EnemyEnergyTier tier, int expected)
    {
        var db = ScriptableObject.CreateInstance<RelicDatabaseSO>();
        Assert.AreEqual(expected, db.GetEnergyForTier(tier));
    }

    [Test] public void Defaults_MatchSpec()
    {
        var db = ScriptableObject.CreateInstance<RelicDatabaseSO>();
        Assert.AreEqual(10, db.MaxEnergy);
        Assert.AreEqual(5, db.MaxRelics);
        Assert.AreEqual(200, db.RerollCoinCost);
        Assert.AreEqual(2, db.MaxAdRerollsPerRun);
        Assert.AreEqual(CoinFallbackAdMode.ReplacesCoinSlot, db.CoinFallbackAdMode);
    }
}
```

- [ ] **Step 2: Run test to verify it fails** — Expected: compile error (types chưa có).
- [ ] **Step 3: Implement các SO, enum, field** theo Interfaces. `Find` dùng vòng `for`, trả `null` khi không có.
- [ ] **Step 4: Run test to verify it passes** — Expected: 5 PASS. Mở 1 `EnemyDataSO` và 1 `LevelConfigSO` trong Inspector: field mới hiện, data cũ còn nguyên.
- [ ] **Step 5: Báo file** — liệt kê file đã tạo/sửa của task (kèm `.meta`) cho user tự commit. Không chạy `git`.

---

### Task 3: `RelicRuntime`, interfaces, contexts, `RelicRunState` pipeline

**Files:**
- Create: `Gameplay/Relic/RelicInterfaces.cs`, `RelicContexts.cs`, `RelicRunState.cs`
- Test: `ToolEditor/Editor/Tests/Relic/RelicRunStatePipelineTests.cs`

**Interfaces:**
- Consumes: `RelicMath`, `PowerValue` (Task 1), `RelicDataSO`, `RelicRuntime` (Task 2).
- Produces:
  - `enum KillSource { Combat, DivineSword, Ambush }`; `enum WeaponSource { Map, RewardRoom, EndRoom }`
  - `readonly struct KillContext(EnemyEntity enemy, int baseReward, EnemyEnergyTier tier, int phaseIndex, KillSource source)` — properties cùng tên PascalCase + `bool IsRewarded => BaseReward > 0`
  - `readonly struct ItemContext(ItemEntity item, bool isWeapon, bool isNegative, int phaseIndex)`
  - `readonly struct WeaponContext(ItemDataSO weaponItem, WeaponSource source)`
  - `readonly struct RelicActionContext(int currentPower)`; `readonly struct RelicPowerChange(int delta) { static RelicPowerChange None; }`
  - `interface IRelicInstantEffect { RelicPowerChange Apply(in RelicActionContext ctx); }`
  - `interface IKillRewardModifier { int ModifyKillReward(int value, in KillContext ctx); }`
  - `interface IItemValueModifier { PowerValue ModifyItemValue(PowerValue value, in ItemContext ctx); }`
  - `interface IOnEnemyKilled { void OnEnemyKilled(in KillContext ctx); }`, `interface IOnWeaponReceived { void OnWeaponReceived(in WeaponContext ctx); }`, `interface IOnPhaseEntered { void OnPhaseEntered(int phaseIndex); }`
  - `interface IRelicModifierView { int PreviewKillReward(EnemyEntity enemy, int baseReward, KillSource source); PowerValue PreviewItemValue(ItemEntity item, PowerValue baseValue); }` (implement ở Task 10)
  - `class RelicRunState`: `RelicRunState(int maxEnergy, int maxRelics)`, `IReadOnlyList<RelicRuntime> Owned`, `int OwnedCount`, `bool IsOwned(string relicId)`, `bool TryAdd(RelicRuntime relic)` (false nếu `relic == null`, `OwnedCount >= MaxRelics`, hoặc `Id` không rỗng và đã sở hữu; **không có `Add` public** — đây là guard MaxRelics ở tầng logic, không dựa vào UI), `void Reset()`, `int PreviewKillReward(int baseReward, in KillContext ctx)` (trả `baseReward` ngay khi `baseReward <= 0` — spec D25), `PowerValue PreviewItemValue(PowerValue baseValue, in ItemContext ctx)`, `void CommitKill(in KillContext ctx)` (không dispatch `IOnEnemyKilled` khi `!ctx.IsRewarded`), `void CommitWeaponReceived(in WeaponContext ctx)`, `void NotifyPhaseEntered(int phaseIndex)`. Energy thêm ở Task 5.

- [ ] **Step 1: Write the failing test** (fake relic trong file test, truyền `data: null`)

```csharp
public class RelicRunStatePipelineTests
{
    class MulRelic : RelicRuntime, IKillRewardModifier
    { readonly float k; public MulRelic(float k) : base(null) { this.k = k; }
      public int ModifyKillReward(int v, in KillContext c) => RelicMath.Scale(v, k); }
    class AddRelic : RelicRuntime, IKillRewardModifier
    { readonly int a; public AddRelic(int a) : base(null) { this.a = a; }
      public int ModifyKillReward(int v, in KillContext c) => v + a; }
    class CountingListener : RelicRuntime, IOnEnemyKilled, IOnPhaseEntered
    { public int Kills, Phases; public CountingListener() : base(null) { }
      public void OnEnemyKilled(in KillContext c) => Kills++; public void OnPhaseEntered(int p) => Phases++; }

    static KillContext Kill(int reward) => new KillContext(null, reward, EnemyEnergyTier.I, 0, KillSource.Combat);

    [Test] public void Pipeline_RunsInAcquisitionOrder()
    {
        var a = new RelicRunState(10, 5); a.TryAdd(new MulRelic(2f)); a.TryAdd(new AddRelic(10));
        var b = new RelicRunState(10, 5); b.TryAdd(new AddRelic(10)); b.TryAdd(new MulRelic(2f));
        Assert.AreEqual(20, a.PreviewKillReward(5, Kill(5)));
        Assert.AreEqual(30, b.PreviewKillReward(5, Kill(5)));
    }

    [Test] public void Pipeline_RoundsEachStep_GdExample()
    {
        var s = new RelicRunState(10, 5); s.TryAdd(new MulRelic(2f)); s.TryAdd(new MulRelic(1.5f));
        Assert.AreEqual(375, s.PreviewKillReward(125, Kill(125)));
    }

    [Test] public void NoRelic_ReturnsBase() => Assert.AreEqual(7, new RelicRunState(10, 5).PreviewKillReward(7, Kill(7)));

    [Test] public void CommitAndPhase_DispatchToListeners_PreviewDoesNot()
    {
        var s = new RelicRunState(10, 5); var l = new CountingListener(); s.TryAdd(l);
        s.PreviewKillReward(5, Kill(5)); s.PreviewKillReward(5, Kill(5));
        Assert.AreEqual(0, l.Kills);
        s.CommitKill(Kill(5)); s.NotifyPhaseEntered(0);
        Assert.AreEqual(1, l.Kills); Assert.AreEqual(1, l.Phases);
    }

    [Test] public void TryAdd_RejectsBeyondMaxRelics_AndNull()
    {
        var s = new RelicRunState(10, 2);
        Assert.IsTrue(s.TryAdd(new AddRelic(1))); Assert.IsTrue(s.TryAdd(new AddRelic(2)));
        Assert.IsFalse(s.TryAdd(new AddRelic(3))); Assert.IsFalse(s.TryAdd(null));
        Assert.AreEqual(2, s.OwnedCount);
    }

    [Test] public void ZeroRewardKill_SkipsModifiersAndListeners()
    {
        var s = new RelicRunState(10, 5); var l = new CountingListener();
        s.TryAdd(new AddRelic(10)); s.TryAdd(l);
        var ambush = new KillContext(null, 0, EnemyEnergyTier.II, 0, KillSource.Ambush);
        Assert.AreEqual(0, s.PreviewKillReward(0, ambush));
        s.CommitKill(ambush);
        Assert.AreEqual(0, l.Kills);
    }

    [Test] public void Reset_ClearsOwned()
    {
        var s = new RelicRunState(10, 5); s.TryAdd(new AddRelic(1)); s.Reset();
        Assert.AreEqual(0, s.OwnedCount); Assert.AreEqual(3, s.PreviewKillReward(3, Kill(3)));
    }
}
```

- [ ] **Step 2: Run test to verify it fails** — Expected: compile error.
- [ ] **Step 3: Implement** — `TryAdd` kiểm guard rồi phân loại relic vào các `List<>` theo interface (một lần), `Reset` xoá hết các list. Preview/Commit duyệt list theo thứ tự thêm, dùng `for` (không LINQ).
- [ ] **Step 4: Run test to verify it passes** — Expected: 7 PASS.
- [ ] **Step 5: Báo file** — liệt kê file đã tạo/sửa của task (kèm `.meta`) cho user tự commit. Không chạy `git`.

---

### Task 4: 4 relic mẫu

**Files:**
- Create: `Gameplay/Relic/Effects/PowerBoostRelic.cs`, `KillComboRelic.cs`, `ItemAmplifierRelic.cs`, `WeaponChainRelic.cs` (mỗi file: `<Name>RelicSO : RelicDataSO` + `<Name>Relic : RelicRuntime`)
- Test: `ToolEditor/Editor/Tests/Relic/SampleRelicTests.cs`

**Interfaces:**
- Consumes: Task 1–3.
- Produces (SO field — `[SerializeField] private`, có getter):
  - `PowerBoostRelicSO` — `percent = 150f`; `FormatDescription(currentPower)` thay `{X}` bằng `RelicMath.Scale(currentPower, percent / 100f)`. Runtime `PowerBoostRelic : IRelicInstantEffect`.
  - `KillComboRelicSO` — `killsPerTrigger = 4`, `multiplier = 2f`. Runtime: `IKillRewardModifier`, `IOnEnemyKilled`.
  - `ItemAmplifierRelicSO` — `multiplier = 1.5f`. Runtime: `IItemValueModifier` (`value.Scale(multiplier)`).
  - `WeaponChainRelicSO` — `multiplier = 1.5f`. Runtime: `IKillRewardModifier`, `IOnWeaponReceived`, `IOnEnemyKilled`.

- [ ] **Step 1: Write the failing test**

```csharp
public class SampleRelicTests
{
    static KillContext Kill(int r) => new KillContext(null, r, EnemyEnergyTier.I, 0, KillSource.Combat);
    static T So<T>() where T : RelicDataSO => ScriptableObject.CreateInstance<T>();
    static RelicRunState With(params RelicDataSO[] data)
    { var s = new RelicRunState(10, 5); foreach (var d in data) s.TryAdd(d.CreateRuntime()); return s; }

    [TestCase(100, 150)] [TestCase(237, 356)]
    public void PowerBoost_Applies150Percent(int power, int expected)
    {
        var fx = (IRelicInstantEffect)So<PowerBoostRelicSO>().CreateRuntime();
        Assert.AreEqual(expected, fx.Apply(new RelicActionContext(power)).Delta);
    }

    [Test] public void KillCombo_FourthKillDoubles_ThenResets()
    {
        var s = With(So<KillComboRelicSO>());
        int[] expected = { 10, 10, 10, 20, 10, 10, 10, 20 };
        for (int i = 0; i < expected.Length; i++)
        {
            Assert.AreEqual(expected[i], s.PreviewKillReward(10, Kill(10)), $"kill {i + 1}");
            Assert.AreEqual(expected[i], s.PreviewKillReward(10, Kill(10)), "preview idempotent");
            s.CommitKill(Kill(10));
        }
    }

    [Test] public void ItemAmplifier_ScalesAdditiveKeepSign_AndFactor()
    {
        var s = With(So<ItemAmplifierRelicSO>()); var ctx = new ItemContext(null, false, false, 0);
        Assert.AreEqual(30, s.PreviewItemValue(PowerValue.Additive(20), ctx).Delta);
        Assert.AreEqual(-30, s.PreviewItemValue(PowerValue.Additive(-20), ctx).Delta);
        Assert.AreEqual(3f, s.PreviewItemValue(PowerValue.Multiplier(2f), ctx).Factor, 1e-4f);
    }

    [Test] public void ZeroRewardKill_DoesNotAdvanceComboOrConsumeChain()
    {
        var s = With(So<KillComboRelicSO>(), So<WeaponChainRelicSO>());
        var ambush = new KillContext(null, 0, EnemyEnergyTier.I, 0, KillSource.Ambush);
        for (int i = 0; i < 3; i++) s.CommitKill(Kill(10));
        s.CommitWeaponReceived(new WeaponContext(null, WeaponSource.Map));
        s.CommitKill(ambush);
        Assert.AreEqual(30, s.PreviewKillReward(10, Kill(10)), "kill có điểm kế tiếp: combo x2 rồi chain x1.5");
    }

    [Test] public void TryAdd_RejectsDuplicateRelicId()
    {
        var so = So<PowerBoostRelicSO>(); so.relicId = "dup"; var s = new RelicRunState(10, 5);
        Assert.IsTrue(s.TryAdd(so.CreateRuntime())); Assert.IsFalse(s.TryAdd(so.CreateRuntime()));
    }

    [Test] public void WeaponChain_NextKillAfterWeapon_OnlyOnce()
    {
        var s = With(So<WeaponChainRelicSO>()); var w = new WeaponContext(null, WeaponSource.Map);
        Assert.AreEqual(125, s.PreviewKillReward(125, Kill(125)));
        s.CommitWeaponReceived(w); s.CommitWeaponReceived(w);
        Assert.AreEqual(188, s.PreviewKillReward(125, Kill(125)));
        s.CommitKill(Kill(125));
        Assert.AreEqual(125, s.PreviewKillReward(125, Kill(125)));
    }
}
```

- [ ] **Step 2: Run test to verify it fails** — Expected: compile error.
- [ ] **Step 3: Implement 4 relic** — Kill Combo: modify trả `Scale(value, multiplier)` khi `_count + 1 == killsPerTrigger`; `OnEnemyKilled`: `_count++`, về 0 khi đạt `killsPerTrigger`. Weapon Chain: cờ `_armed`.
- [ ] **Step 4: Run test to verify it passes** — Expected: 7 PASS.
- [ ] **Step 5: Báo file** — liệt kê file đã tạo/sửa của task (kèm `.meta`) cho user tự commit. Không chạy `git`.

---

### Task 5: Energy gating trong `RelicRunState`

**Files:**
- Modify: `Gameplay/Relic/RelicRunState.cs`
- Test: `ToolEditor/Editor/Tests/Relic/RelicEnergyTests.cs`

**Interfaces:**
- Produces: `enum EnergyGainResult { None, PopupPending, MaxRelicTooltip }`; trên `RelicRunState`: `int Energy`, `int MaxEnergy`, `int MaxRelics`, `bool HasPendingPopup`, `EnergyGainResult GainEnergy(int amount, Func<int> countEligible)`, `bool TryConsumePendingPopup()`, `void ClearPendingPopup()`, `void OnRelicChosen()`. `Reset()` cũng về Energy 0 + xoá pending.

Thuật toán đúng spec §6.3:
```
wasFull = Energy == MaxEnergy
if OwnedCount >= MaxRelics: Energy = MaxEnergy; return wasFull ? MaxRelicTooltip : None
Energy = min(MaxEnergy, Energy + amount); if Energy < MaxEnergy: return None
if countEligible() >= RelicRoller.ChoiceCount (3): pending = true; return PopupPending
return wasFull ? MaxRelicTooltip : None
```
`OnRelicChosen()`: pending = false; `Energy = OwnedCount >= MaxRelics ? MaxEnergy : 0`.
(`RelicRoller.ChoiceCount` chưa có → dùng hằng `3` tạm trong `RelicRunState`, Task 6 đổi sang tham chiếu `RelicRoller.ChoiceCount`.)

- [ ] **Step 1: Write the failing test**

```csharp
public class RelicEnergyTests
{
    class Dummy : RelicRuntime { public Dummy() : base(null) { } }

    [Test] public void Gain_BelowMax_DoesNotQueryEligibility()
    {
        var s = new RelicRunState(10, 5); int calls = 0;
        Assert.AreEqual(EnergyGainResult.None, s.GainEnergy(3, () => { calls++; return 5; }));
        Assert.AreEqual(3, s.Energy); Assert.AreEqual(0, calls);
    }

    [Test] public void Gain_Overflow_CapsAtMax_AndQueuesPopup()
    {
        var s = new RelicRunState(10, 5); s.GainEnergy(9, () => 5);
        Assert.AreEqual(EnergyGainResult.PopupPending, s.GainEnergy(4, () => 5));
        Assert.AreEqual(10, s.Energy); Assert.IsTrue(s.HasPendingPopup);
        Assert.IsTrue(s.TryConsumePendingPopup()); Assert.IsFalse(s.TryConsumePendingPopup());
    }

    [Test] public void FullWithFewEligible_TooltipOnlyOnNextGain_ThenRecoversWhenEligibleRises()
    {
        var s = new RelicRunState(10, 5);
        Assert.AreEqual(EnergyGainResult.None, s.GainEnergy(10, () => 2));
        Assert.IsFalse(s.HasPendingPopup);
        Assert.AreEqual(EnergyGainResult.MaxRelicTooltip, s.GainEnergy(1, () => 2));
        Assert.AreEqual(EnergyGainResult.PopupPending, s.GainEnergy(1, () => 3));
    }

    [Test] public void MaxRelicsOwned_KeepsFull_AndTooltips()
    {
        var s = new RelicRunState(10, 5);
        for (int i = 0; i < 5; i++) s.TryAdd(new Dummy());
        s.OnRelicChosen();
        Assert.AreEqual(10, s.Energy);
        Assert.AreEqual(EnergyGainResult.MaxRelicTooltip, s.GainEnergy(2, () => 9));
        Assert.IsFalse(s.HasPendingPopup);
    }

    [Test] public void OnRelicChosen_BelowMax_ResetsEnergy()
    {
        var s = new RelicRunState(10, 5); s.GainEnergy(10, () => 5); s.TryAdd(new Dummy()); s.OnRelicChosen();
        Assert.AreEqual(0, s.Energy); Assert.IsFalse(s.HasPendingPopup);
    }
}
```

- [ ] **Step 2: Run test to verify it fails** — Expected: compile error.
- [ ] **Step 3: Implement** theo thuật toán trên.
- [ ] **Step 4: Run test to verify it passes** — Expected: 5 PASS (+ test Task 3/4 vẫn PASS).
- [ ] **Step 5: Báo file** — liệt kê file đã tạo/sửa của task (kèm `.meta`) cho user tự commit. Không chạy `git`.

---

### Task 6: Eligibility, Roller, RerollBudget

**Files:**
- Create: `Gameplay/Relic/RelicEligibility.cs`, `RelicRoller.cs`, `RerollBudget.cs`
- Modify: `Gameplay/Relic/RelicRunState.cs` (thêm `RerollBudget Reroll`, dùng `RelicRoller.ChoiceCount`)
- Test: `ToolEditor/Editor/Tests/Relic/RelicSelectionTests.cs` (thêm fixture `RelicEligibilityTests`, `RelicRollerTests`, `RerollBudgetTests`)

**Interfaces:**
- Produces:
  - `readonly struct RelicEligibilityContext(IReadOnlyList<RelicDataSO> overridePool, RelicRunState run, RelicMechanic availableMechanics)`
  - `static void RelicEligibility.Collect(IReadOnlyList<RelicDataSO> all, in RelicEligibilityContext ctx, List<RelicDataSO> result)` — `basePool = overridePool ?? all`; loại `run.IsOwned(id)`; loại relic có `(requiredMechanic & ~availableMechanics) != 0`; bỏ `null`.
  - `static class RelicRoller { const int ChoiceCount = 3; const int MinEligibleForReroll = 4; static bool CanOpenPopup(int eligible); static bool CanReroll(int eligible); static void Roll(IReadOnlyList<RelicDataSO> eligible, IReadOnlyList<RelicDataSO> previous, System.Random rng, List<RelicDataSO> result); }` — `result` có `min(3, eligible)` relic không trùng; nếu `previous != null` và `eligible.Count >= 4` thì bảo đảm ≥ 1 relic không thuộc `previous` (nếu bốc ra toàn bộ nằm trong `previous`, thay 1 slot ngẫu nhiên bằng 1 relic ngẫu nhiên ngoài `previous`).
  - `enum RerollOption { None, Coin, CoinFallbackAd, Ad }`
  - `class RerollBudget { RerollBudget(int coinCost, int maxAdRerolls, CoinFallbackAdMode mode); int CoinCost; RerollOption GetNextOption(int currentCoins); void Consume(RerollOption option); void Reset(); }`
    - Lượt Coin chưa dùng: `currentCoins >= coinCost` → `Coin`; ngược lại → `CoinFallbackAd` (nếu mode `ConsumesAdSlot` mà đã hết lượt Ads → `None`).
    - Lượt Coin đã dùng: còn lượt Ads → `Ad`; hết → `None`.
    - `Consume(Coin)` → dùng lượt Coin. `Consume(CoinFallbackAd)` → `ReplacesCoinSlot`: dùng lượt Coin; `ConsumesAdSlot`: +1 lượt Ads. `Consume(Ad)` → +1 lượt Ads.
  - `RelicRunState(int maxEnergy, int maxRelics, RerollBudget reroll = null)`; `RelicRunState.Reroll`; `Reset()` gọi `Reroll?.Reset()`.

- [ ] **Step 1: Write the failing tests**

```csharp
public class RelicEligibilityTests
{
    static RelicDataSO R(string id, RelicMechanic m)
    { var so = ScriptableObject.CreateInstance<PowerBoostRelicSO>(); so.relicId = id; so.requiredMechanic = m; return so; }

    [Test] public void Collect_RemovesOwned_AndMissingMechanic()
    {
        var all = new List<RelicDataSO> { R("a", RelicMechanic.None), R("b", RelicMechanic.Weapon), R("c", RelicMechanic.Enemy) };
        var run = new RelicRunState(10, 5); run.TryAdd(all[0].CreateRuntime());
        var result = new List<RelicDataSO>();
        RelicEligibility.Collect(all, new RelicEligibilityContext(null, run, RelicMechanic.Enemy), result);
        CollectionAssert.AreEqual(new[] { all[2] }, result);
    }

    [Test] public void Collect_OverridePoolReplacesBase()
    {
        var all = new List<RelicDataSO> { R("a", 0), R("b", 0) }; var pool = new List<RelicDataSO> { all[1] };
        var result = new List<RelicDataSO>();
        RelicEligibility.Collect(all, new RelicEligibilityContext(pool, new RelicRunState(10, 5), RelicMechanic.None), result);
        CollectionAssert.AreEqual(new[] { all[1] }, result);
    }
}

public class RelicRollerTests
{
    static List<RelicDataSO> Many(int n)
    { var l = new List<RelicDataSO>(); for (int i = 0; i < n; i++) { var so = ScriptableObject.CreateInstance<PowerBoostRelicSO>(); so.relicId = "r" + i; l.Add(so); } return l; }

    [TestCase(2, false, false)] [TestCase(3, true, false)] [TestCase(4, true, true)]
    public void Thresholds(int eligible, bool popup, bool reroll)
    { Assert.AreEqual(popup, RelicRoller.CanOpenPopup(eligible)); Assert.AreEqual(reroll, RelicRoller.CanReroll(eligible)); }

    [Test] public void Roll_ThreeDistinct()
    {
        var result = new List<RelicDataSO>(); RelicRoller.Roll(Many(6), null, new System.Random(1), result);
        Assert.AreEqual(3, result.Count); Assert.AreEqual(3, result.Distinct().Count());
    }

    [Test] public void Reroll_AlwaysDiffersByAtLeastOne()
    {
        var eligible = Many(4);
        for (int seed = 0; seed < 200; seed++)
        {
            var prev = new List<RelicDataSO>(); RelicRoller.Roll(eligible, null, new System.Random(seed), prev);
            var next = new List<RelicDataSO>(); RelicRoller.Roll(eligible, prev, new System.Random(seed + 1000), next);
            Assert.IsTrue(next.Any(r => !prev.Contains(r)), $"seed {seed}");
        }
    }
}

public class RerollBudgetTests
{
    [Test] public void ReplacesCoinSlot_EnoughCoin_CoinThenTwoAds()
    {
        var b = new RerollBudget(200, 2, CoinFallbackAdMode.ReplacesCoinSlot);
        Assert.AreEqual(RerollOption.Coin, b.GetNextOption(500)); b.Consume(RerollOption.Coin);
        Assert.AreEqual(RerollOption.Ad, b.GetNextOption(500)); b.Consume(RerollOption.Ad);
        Assert.AreEqual(RerollOption.Ad, b.GetNextOption(500)); b.Consume(RerollOption.Ad);
        Assert.AreEqual(RerollOption.None, b.GetNextOption(500));
    }

    [Test] public void ReplacesCoinSlot_NotEnoughCoin_FallbackAdUsesCoinSlot()
    {
        var b = new RerollBudget(200, 2, CoinFallbackAdMode.ReplacesCoinSlot);
        Assert.AreEqual(RerollOption.CoinFallbackAd, b.GetNextOption(199)); b.Consume(RerollOption.CoinFallbackAd);
        Assert.AreEqual(RerollOption.Ad, b.GetNextOption(999)); b.Consume(RerollOption.Ad);
        Assert.AreEqual(RerollOption.Ad, b.GetNextOption(999)); b.Consume(RerollOption.Ad);
        Assert.AreEqual(RerollOption.None, b.GetNextOption(999));
    }

    [Test] public void ConsumesAdSlot_FallbackKeepsCoinSlot()
    {
        var b = new RerollBudget(200, 2, CoinFallbackAdMode.ConsumesAdSlot);
        b.Consume(RerollOption.CoinFallbackAd);
        Assert.AreEqual(RerollOption.Coin, b.GetNextOption(200)); b.Consume(RerollOption.Coin);
        Assert.AreEqual(RerollOption.Ad, b.GetNextOption(0)); b.Consume(RerollOption.Ad);
        Assert.AreEqual(RerollOption.None, b.GetNextOption(0));
    }

    [Test] public void Reset_RestoresBudget()
    {
        var b = new RerollBudget(200, 2, CoinFallbackAdMode.ReplacesCoinSlot);
        b.Consume(RerollOption.Coin); b.Consume(RerollOption.Ad); b.Consume(RerollOption.Ad); b.Reset();
        Assert.AreEqual(RerollOption.Coin, b.GetNextOption(200));
    }
}
```

- [ ] **Step 2: Run tests to verify they fail** — Expected: compile error.
- [ ] **Step 3: Implement** 3 class + sửa `RelicRunState` theo Interfaces. Roller dùng Fisher–Yates trên list tạm.
- [ ] **Step 4: Run tests to verify they pass** — Expected: toàn bộ fixture Relic PASS.
- [ ] **Step 5: Báo file** — liệt kê file đã tạo/sửa của task (kèm `.meta`) cho user tự commit. Không chạy `git`.

---

### Task 7: `MapContentTracker` + `PhaseContentScanner` + hook `MapController`

**Files:**
- Create: `Gameplay/Relic/MapContentTracker.cs` (gồm `MapContentTracker` + static `RelicMechanicClassifier`)
- Create: `Gameplay/Relic/PhaseContentScanner.cs`
- Modify: `Gameplay/Map/MapController.cs` (`Initialize`, `RegisterEntity`, `UnregisterEntity`)
- Test: `ToolEditor/Editor/Tests/Relic/MapContentTrackerTests.cs`

**Interfaces:**
- Produces:
  - `class MapContentTracker { void Register(object key, RelicMechanic mechanics); void Unregister(object key); RelicMechanic GetAvailable(); void Clear(); }` — mỗi map chỉ chứa 1 phase (spec Multi-Phase M1) nên **không có `phaseIndex`**; lưu `Dictionary<object, RelicMechanic>` + bộ đếm theo bit; `Register` lại cùng key thì thay thế.
  - `static RelicMechanic RelicMechanicClassifier.Classify(EntityDataSO data, ItemType effectiveType)` — **lõi theo data** dùng chung runtime + quét tĩnh: `EnemyDataSO` (gồm Boss/Range/Bomber data) → `Enemy`; data Bomber thêm `Bomb`; `ItemDataSO`: `effectiveType == Key` → `None`; `DeBuff` → thêm `NegativeItem`; `IsWeapon` → thêm `Weapon`; `!RequireRewardedAd` → thêm `Item`. Overload `Classify(IMapEntity entity)` lấy data + item type hiệu lực của entity rồi gọi lõi (`TrapEntity` → `NegativeItem | Item`). Khi implement: đọc `EnemyDataSO`/`BomberDataSO`/`ItemDataSO` thật để chọn đúng cách nhận diện Bomber theo data.
  - `static RelicMechanic PhaseContentScanner.Scan(LevelConfigSO config)` — `null` → `None`; duyệt `config.spawnConfigs` → từng `EntityEntry` (`data`, item type hiệu lực theo `useItemTypeOverride`) → OR `Classify(data, type)`. Giai đoạn 1 chưa có caller runtime (chỉ test); Multi-Phase dùng ở `RelicManager.EnterPhase`.
  - `MapController.ContentTracker` (public getter). `Initialize` gọi `Clear()`; `RegisterEntity` gọi `Register(entity, Classify(entity))`; `UnregisterEntity` gọi `Unregister(entity)` (đặt trước dòng `return` guard để entity không có node vẫn được gỡ).

- [ ] **Step 1: Write the failing test**

```csharp
public class MapContentTrackerTests
{
    [Test] public void RegisterUnregister_TracksMechanics()
    {
        var t = new MapContentTracker(); object a = new object(), b = new object();
        t.Register(a, RelicMechanic.Enemy); t.Register(b, RelicMechanic.Item | RelicMechanic.Weapon);
        Assert.AreEqual(RelicMechanic.Enemy | RelicMechanic.Item | RelicMechanic.Weapon, t.GetAvailable());
        t.Unregister(b);
        Assert.AreEqual(RelicMechanic.Enemy, t.GetAvailable());
    }

    [Test] public void SameMechanicFromTwoKeys_StaysUntilBothRemoved()
    {
        var t = new MapContentTracker(); object a = new object(), b = new object();
        t.Register(a, RelicMechanic.Bomb); t.Register(b, RelicMechanic.Bomb);
        t.Unregister(a);
        Assert.AreEqual(RelicMechanic.Bomb, t.GetAvailable());
        t.Unregister(b);
        Assert.AreEqual(RelicMechanic.None, t.GetAvailable());
    }

    [Test] public void ReRegister_ReplacesPrevious_AndClearEmpties()
    {
        var t = new MapContentTracker(); object a = new object();
        t.Register(a, RelicMechanic.Enemy); t.Register(a, RelicMechanic.Item);
        Assert.AreEqual(RelicMechanic.Item, t.GetAvailable());
        t.Unregister(a); t.Unregister(a);
        Assert.AreEqual(RelicMechanic.None, t.GetAvailable());
        t.Register(a, RelicMechanic.Enemy); t.Clear();
        Assert.AreEqual(RelicMechanic.None, t.GetAvailable());
    }

    [Test] public void Scanner_NullConfig_ReturnsNone()
    {
        Assert.AreEqual(RelicMechanic.None, PhaseContentScanner.Scan(null));
    }
    // Test Scan với config tạo bằng ScriptableObject.CreateInstance: Bomber → Enemy|Bomb, item Ads không có Item,
    // Key → None, useItemTypeOverride được áp dụng. Viết khi implement, sau khi đọc cấu trúc NodeSpawnConfig/EntityEntry thật.
}
```

- [ ] **Step 2: Run test to verify it fails** — Expected: compile error.
- [ ] **Step 3: Implement tracker, classifier (lõi theo data + overload entity), `PhaseContentScanner`, hook MapController.**
- [ ] **Step 4: Run test + Play một level** — test PASS; Play level bất kỳ, Console không error.
- [ ] **Step 5: Báo file** — liệt kê file đã tạo/sửa của task (kèm `.meta`) cho user tự commit. Không chạy `git`.

---

### Task 8: Save Relic Book

**Files:**
- Modify: `Data/Runtime/PlayerData.cs`, `Manager/DataManager.cs`
- Test: `ToolEditor/Editor/Tests/Relic/RelicSaveTests.cs`

**Interfaces:**
- Produces: `PlayerData`: `[SerializeField] private List<string> discoveredRelicIds;` (khởi tạo `new List<string>()` trong constructor như `boosterInventory`), `bool DiscoverRelic(string relicId)` (true nếu mới), `bool IsRelicDiscovered(string relicId)`, `int DiscoveredRelicCount`. Mọi hàm tự `discoveredRelicIds ??= new List<string>()`. `DataManager`: `bool DiscoverRelic(string relicId)` (gọi `SavePlayerData()` khi mới), `bool IsRelicDiscovered(string relicId)`, `int DiscoveredRelicCount`.

- [ ] **Step 1: Write the failing test**

```csharp
public class RelicSaveTests
{
    [Test] public void Discover_FirstTimeTrue_ThenFalse()
    {
        var d = new PlayerData();
        Assert.IsTrue(d.DiscoverRelic("power_boost")); Assert.IsFalse(d.DiscoverRelic("power_boost"));
        Assert.IsTrue(d.IsRelicDiscovered("power_boost")); Assert.AreEqual(1, d.DiscoveredRelicCount);
    }

    [Test] public void OldSaveWithoutField_DoesNotThrow()
    {
        var d = JsonUtility.FromJson<PlayerData>("{\"currentLevelId\":3}");
        Assert.IsFalse(d.IsRelicDiscovered("x")); Assert.IsTrue(d.DiscoverRelic("x"));
    }

    [Test] public void RoundTrip_KeepsIds()
    {
        var d = new PlayerData(); d.DiscoverRelic("a");
        var back = JsonUtility.FromJson<PlayerData>(JsonUtility.ToJson(d));
        Assert.IsTrue(back.IsRelicDiscovered("a"));
    }
}
```

- [ ] **Step 2: Run → FAIL (compile).** **Step 3: Implement.** **Step 4: Run → 3 PASS.**
- [ ] **Step 5: Báo file** — liệt kê file đã tạo/sửa của task (kèm `.meta`) cho user tự commit. Không chạy `git`.

---

### Task 9: Events + flags hỗ trợ ở GameManager / tutorial

**Files:**
- Modify: `Gameplay/GameEvents.cs`, `Manager/GameManager.cs`, `Manager/Tutorial/LeverTutorialManager.cs`, `TeleportTutorialManager.cs`, `WeaponTrapTutorialManager.cs`

**Interfaces:**
- Produces (struct trong `HeroTower.Events`):
  - `EnemyKilledEvent { EnemyEntity Enemy; KillSource Source; int BaseReward; EnemyEnergyTier EnergyTier; int PhaseIndex; }`
  - `WeaponReceivedEvent { ItemDataSO WeaponItem; WeaponSource Source; }`
  - `PhaseEnteredEvent { int PhaseIndex; }`, `RunResetEvent { }`
  - `RelicEnergyChangedEvent { int Energy; int Max; }`, `RelicAcquiredEvent { RelicDataSO Relic; }`, `RelicMaxTooltipEvent { }`
- `GameManager`: `public LevelConfigSO CurrentConfig => _currentConfig;`, `public bool IsLevelEnded => _levelCompleted || _levelFailed;`, `public bool IsReviveInProgress { get; private set; }` (true đầu `ExecuteReviveAsync` / `ExecuteReviveFromTimeoutAsync`, false ở cuối mỗi hàm trong `try/finally`), `public bool IsAnyIdleTutorialRunning` (OR `IsRunning` của Lever/Teleport/WeaponTrap tutorial manager; nếu GameManager chưa có reference tới `LeverTutorialManager` thì thêm `[SerializeField]` + property giống `TeleportTutorialManager`).
- Mỗi tutorial manager trên: `public bool IsRunning => _isRunning;` (nếu chưa có field `_isRunning` thì thêm, set true/false quanh luồng chạy tutorial theo đúng pattern `LeverTutorialManager`).

- [ ] **Step 1: Thêm event struct + property/flag** (không đổi logic hiện có ngoài việc set `IsReviveInProgress`).
- [ ] **Step 2: Verify** — Unity compile sạch; Play: chết → Revive vẫn hoạt động như cũ (thường + hết giờ).
- [ ] **Step 3: Báo file** — liệt kê file đã tạo/sửa của task (kèm `.meta`) cho user tự commit. Không chạy `git`.

---

### Task 10: `RelicManager`

**Files:**
- Create: `Assets/_Game/Scripts/Manager/RelicManager.cs`
- Modify: `Manager/GameManager.cs` (`StartLevel` → `BeginRun`, `GoHome` → `EndRun`)

**Interfaces:**
- Consumes: Task 2–9; `UIManager.Instance.InGameUI` (`PauseCountdown`/`ResumeCountdown`), `RelicChoosePopup` (Task 13 — trước Task 13 chỉ log `GameLogger.Log` thay vì mở popup).
- Produces: `public class RelicManager : Singleton<RelicManager>, IRelicModifierView`
  - Serialized: `RelicDatabaseSO database`.
  - `RelicRunState Run { get; }`, `int CurrentPhase { get; }` (=0 ở Giai đoạn 1; Multi-Phase đọc `GameManager.PhaseRun.CurrentPhaseIndex`), `IReadOnlyList<RelicRuntime> OwnedRelics`, `RelicDatabaseSO Database`
  - `void BeginRun(int levelId, LevelConfigSO config)` — đóng popup nếu đang mở (đưa `timeScale` về 1, bật lại input), `Run.Reset()`, lưu config, raise `RunResetEvent`, `PhaseEnteredEvent(0)` (+ `Run.NotifyPhaseEntered(0)`), `RelicEnergyChangedEvent`.
  - `void EnterPhase(int phaseIndex, LevelConfigSO phaseConfig)` — `Run.NotifyPhaseEntered(phaseIndex)`, raise `PhaseEnteredEvent(phaseIndex)`, tính lại `_nextPhaseMechanics`. Giai đoạn 1 chưa có caller (GameManager gọi từ `StartPhase` ở plan Multi-Phase).
  - `RelicMechanic _nextPhaseMechanics` — Giai đoạn 1 luôn `None` (level 1 phase); `BeginRun`/`EnterPhase` gán `PhaseContentScanner.Scan(config phase kế)` khi Multi-Phase có `PhaseRunState`.
  - `void EndRun()` — đóng popup nếu đang mở, xoá pending.
  - `IRelicModifierView`: `PreviewKillReward(enemy, baseReward, source)` dựng `KillContext` (tier từ `enemy.EnergyTier`, phase `CurrentPhase`) → `Run.PreviewKillReward`; `PreviewItemValue(item, baseValue)` dựng `ItemContext` (`isWeapon` từ `ItemDataSO.IsWeapon`, `isNegative` = `ItemType.DeBuff`).
  - `void ReportEnemyDefeated(EnemyEntity enemy)` — bỏ qua nếu `enemy == null || !enemy.IsActive || !GameManager.Instance.IsLevelActive`; `baseReward = _killSource == KillSource.Ambush ? 0 : enemy.Power` (spec D25); `Run.CommitKill` (tự bỏ qua listener khi base 0); Energy cộng cho **mọi** kill kể cả base 0; `GainEnergy(database.GetEnergyForTier(tier), CountEligible)`; raise `EnemyKilledEvent`, `RelicEnergyChangedEvent`, và `RelicMaxTooltipEvent` khi kết quả là `MaxRelicTooltip`.
  - `static KillSourceScope UseKillSource(KillSource source)` — `readonly struct KillSourceScope : IDisposable` set/restore `_killSource` tĩnh (mặc định `Combat`).
  - `void HandleWeaponReceived(WeaponReceivedEvent e)` (subscribe EventBus) → `Run.CommitWeaponReceived`.
  - `int CountEligible()` — `RelicEligibility.Collect(database.Relics, ctx(config.relicPoolOverride?.Relics, Run, MapController.Current.ContentTracker.GetAvailable() | _nextPhaseMechanics), _eligibleBuffer)`.
  - Idle: subscribe `GameManager.Instance.Player.IdleStateEntered` (OnEnable/OnDisable, đúng event cũ, theo pattern tutorial manager) → `TryOpenPendingPopupAsync().Forget()`: `await UniTask.Yield()`, rồi gate: `IsLevelActive && !IsLevelEnded && !IsReviveInProgress && !IsAnyIdleTutorialRunning && player.StateMachine.IsState<PlayerIdleState>() && !_popupOpen && Run.HasPendingPopup`. Re-check `CountEligible() >= 3`: đủ → `TryConsumePendingPopup()` + mở popup; không đủ → `ClearPendingPopup()`. (Multi-Phase sẽ thêm `!PhaseRun.IsTransitioning && !IsPhaseExitRevealRunning` vào gate — spec Multi-Phase §12.)
  - Popup flow: `player.SetInputEnabled(false)`, `PauseCountdown()`; roll bằng `RelicRoller.Roll` (`System.Random` field); với mỗi card gọi `DataManager.Instance.DiscoverRelic(id)` **trước** khi hiển thị để biết `isNew`.
  - `void SelectRelic(RelicDataSO data)` — `runtime = data.CreateRuntime()`; `if (!Run.TryAdd(runtime))` → `GameLogger.LogError`, đóng popup, return (không áp effect); nếu `IRelicInstantEffect` → `player.SetPower(player.CurrentPower + Apply(...).Delta)`; `Run.OnRelicChosen()`; đóng popup, `ResumeCountdown()`, `SetInputEnabled(true)`; raise `RelicAcquiredEvent`, `RelicEnergyChangedEvent`.
  - `UniTask RequestRerollAsync(CancellationToken ct)` — `option = Run.Reroll.GetNextOption(DataManager.Instance.PlayerData.Currency)`; `Coin` → `DataManager.Instance.SpendCurrency(cost)`; `CoinFallbackAd`/`Ad` → `await RewardedAdsAwaiter.ShowAsync("REWARD_RELIC_REROLL", ct)` (thất bại → return); `Consume(option)`; roll lại với `previous` = bộ hiện tại; DiscoverRelic cho card mới; refresh popup.
  - `RerollOption CurrentRerollOption` — `RelicRoller.CanReroll(eligibleCount) ? Run.Reroll.GetNextOption(coins) : None`.
- `GameManager.StartLevel` (cuối hàm, sau `LevelStartedEvent`): `RelicManager.Instance?.BeginRun(_currentLevelId, _currentConfig);`. `GoHome`: `RelicManager.Instance?.EndRun();`.
- Scene: thêm GameObject `RelicManager` cạnh `BoosterManager` (cùng scene/`DontDestroyOnLoad` như các manager khác), gán `RelicDatabaseSO`.

- [ ] **Step 1: Implement `RelicManager` + 2 dòng ở GameManager.** Code thuần đã có test; phần này là keo dán, giữ mỏng.
- [ ] **Step 2: Tạo tạm asset** `RelicDatabaseSO` + 4 relic SO (xem Task 16 Step 1) để test.
- [ ] **Step 3: Verify compile** — Console sạch.
- [ ] **Step 4: Debug nhanh** — Odin `[Button]` tạm trên RelicManager `DebugAddEnergy(int)` (bọc `#if UNITY_EDITOR`): cộng 10 Energy → về Idle → log "open popup" (trước Task 13).
- [ ] **Step 5: Kiểm tra gate (Review Focus 1)** — với pending popup: (a) chết → Revive: log mở popup chỉ xuất hiện **sau** khi fade revive xong; (b) level có Lever/Teleport tutorial: popup không mở cùng lần Idle với tutorial; (c) kill boss cuối → Win: không mở popup.
- [ ] **Step 6: Báo file** — liệt kê file đã tạo/sửa của task (kèm `.meta`) cho user tự commit. Không chạy `git`.

---

### Task 11: Kill hooks — một semantic cho mọi nguồn

**Files:**
- Modify: `Gameplay/Entity/EnemyEntity.cs`, `BossEntity.cs`, `BomberEntity.cs`, `Gameplay/Player/PlayerInteractionHandler.cs` (`ResolveAmbushEnemy`), `Manager/BoosterManager.cs` (Divine Sword)

**Interfaces:**
- Consumes: `RelicManager.ReportEnemyDefeated`, `RelicManager.UseKillSource`, `RelicManager.Instance` as `IRelicModifierView` (Task 10).
- Produces: `EnemyEntity.EnergyTier` (`public EnemyEnergyTier EnergyTier => _enemyData != null ? _enemyData.energyTier : EnemyEnergyTier.I;`), `protected void ReportRelicKill() => RelicManager.Instance?.ReportEnemyDefeated(this);`

- [ ] **Step 1: Gọi `ReportRelicKill()` dòng đầu** trong `OnDefeated` của **cả 3** class `EnemyEntity`, `BossEntity`, `BomberEntity` (Boss/Bomber override không gọi `base`). Gọi trước `OnRemoved()` để `IsActive` còn true.
- [ ] **Step 2: Ambush** — trong `ResolveAmbushEnemy`, bọc `enemy.OnDefeated(false)` bằng `using (RelicManager.UseKillSource(KillSource.Ambush)) { ... }` (kill không điểm — chỉ cộng Energy).
- [ ] **Step 3: Divine Sword** — ở chỗ tính `powerReward` (`BoosterManager`, hiện là `enemies.Sum(enemy => enemy.Power)`): mỗi enemy dùng `RelicManager.Instance?.PreviewKillReward(enemy, enemy.Power, KillSource.DivineSword) ?? enemy.Power`; bọc vòng `enemy.OnDefeated(raiseEvent: false)` bằng `using (RelicManager.UseKillSource(KillSource.DivineSword))`.
- [ ] **Step 4: Verify (Review Focus 2)** — Play với Kill Combo đã nhận: đánh thường 3 enemy rồi Divine Sword enemy thứ 4 → reward x2; Energy tăng đúng tier mỗi kill (log `EnemyKilledEvent`); nhận Kill Combo + Weapon Chain, mở Reward Room có Ambush → Energy **có** tăng theo tier, nhưng bộ đếm Kill Combo không đổi và buff Weapon Chain vẫn còn cho kill có điểm kế tiếp; Bomber bị đánh chết → Energy tăng **đúng 1 lần** (không tăng lần 2 khi bomb nổ/despawn).
- [ ] **Step 5: Báo file** — liệt kê file đã tạo/sửa của task (kèm `.meta`) cho user tự commit. Không chạy `git`.

---

### Task 12: Resolver + item/weapon hooks

**Files:**
- Modify: `Gameplay/Player/InteractionResolver.cs`, `Gameplay/Player/PlayerInteractionHandler.cs`

**Interfaces:**
- Consumes: `IRelicModifierView`, `PowerValue`, `RelicMath`, `WeaponReceivedEvent`.
- Produces:
  - `InteractionResolver.Resolve(MapNode node, int playerPower, IRelicModifierView relics = null)`, `ResolveItem(ItemEntity item, int playerPower, IRelicModifierView relics = null)`. `relics == null` → kết quả giữ nguyên 100%.
  - `ResolveCombat`: điều kiện thắng giữ `playerPower > enemyPower`; `PowerDelta = relics?.PreviewKillReward(firstEnemy, enemyPower, KillSource.Combat) ?? enemyPower`; `RevivePower` giữ `enemyPower + 1`. Khi `relics != null` và node có > 1 `EnemyEntity` → `GameLogger.LogWarning` (scope spec: 1 enemy/node), vẫn tính như cũ.
  - `ResolveItem`: base `PowerValue` (Buff `+|v|`, DeBuff `−|v|`, Multiplier `×|v|`) → `relics?.PreviewItemValue(item, base) ?? base`; Buff/DeBuff `PowerDelta = value.Delta`; DeBuff `IsLethal = playerPower + value.Delta <= 0`, `RevivePower = -value.Delta + 1`; Multiplier `PowerMultiplier = value.Factor`; Key không đổi.

- [ ] **Step 1: Sửa resolver** theo Interfaces.
- [ ] **Step 2: Truyền view** `RelicManager.Instance` vào 3 chỗ gọi trong `PlayerInteractionHandler`: `ResolveDestinationInteraction` (`Resolve`), `CalculateProjectedPower` (`Resolve` + `ResolveItem`), `CollectItemsAsync` (`ResolveItem`).
- [ ] **Step 3: Rounding multiplier** — đổi `Mathf.RoundToInt(power * PowerMultiplier)` thành `RelicMath.RoundHalfUp(power * PowerMultiplier)` ở `CalculateProjectedPower` và `CollectItemsAsync` (hệ số gốc là số nguyên nên không có relic thì kết quả không đổi).
- [ ] **Step 4: Weapon event** — ngay sau mỗi `_player.SetWeapon(...)` do nhận Weapon: `CollectItemsAsync` (raise `Source = Map`), `ApplyRewardRoomEntry` (`Source = RewardRoom`). Chạy `rg "SetWeapon\(" Assets/_Game/Scripts` để xác nhận End Room đi qua đâu: nếu End Room dùng chung `ApplyRewardRoomEntry` thì truyền nguồn `EndRoom` từ caller; nếu có chỗ gọi riêng thì raise ở đó với `Source = EndRoom`.
- [ ] **Step 5: Verify Item Amplifier** — Play với Item Amplifier: Buff +20 → nhận +30, projected hiển thị +30; Multiplier x2 → x3; item Ads chỉ x1.5 khi xem Ads xong (không xem → không nhận gì).
- [ ] **Step 6: Verify ngưỡng chết (Review Focus 3)** — Power 25, Debuff −20 có Item Amplifier (−30): projected = 0 (báo chết) và thực tế chết; Power 31: projected 1, thực tế sống còn 1.
- [ ] **Step 7: Verify Weapon Chain** — nhặt Weapon trên map → kill kế tiếp x1.5; Weapon trong Reward Room cũng kích hoạt.
- [ ] **Step 8: Báo file** — liệt kê file đã tạo/sửa của task (kèm `.meta`) cho user tự commit. Không chạy `git`.

---

### Task 13: Choose Relic popup + card + reroll

**Files:**
- Create: `UI/Relic/RelicChoosePopup.cs`, `UI/Relic/RelicCard.cs`
- Modify: `Manager/UIManager.cs` (field + `ShowRelicChoosePopup`/`HideRelicChoosePopup`), `Manager/RelicManager.cs` (thay log bằng gọi popup)

**Interfaces:**
- Produces:
  - `readonly struct RelicCardData(RelicDataSO relic, bool isNew, string description)`
  - `RelicCard : MonoBehaviour` — serialized `Image icon`, `TextMeshProUGUI nameText`, `TextMeshProUGUI descriptionText`, `GameObject newBadge`, `Button button`; `void Bind(RelicCardData data, Action onClick)`.
  - `RelicChoosePopup : PopupUI` — serialized `RelicCard[] cards` (3), `Button coinRerollButton`, `TextMeshProUGUI coinCostText`, `Button adRerollButton`; `void Setup(IReadOnlyList<RelicCardData> cards, RerollOption reroll, int coinCost, Action<int> onPick, Action onReroll)`; `void Refresh(IReadOnlyList<RelicCardData> cards, RerollOption reroll)`. `Show` đặt `Time.timeScale = 0f`, `Hide` đặt lại `1f` (như `TreasurePopup`); không gán `exitButton`; card dư (eligible < 3 không xảy ra vì gate) ẩn đi. Nút: `Coin` → hiện `coinRerollButton`; `CoinFallbackAd`/`Ad` → hiện `adRerollButton`; `None` → ẩn cả hai. Khoá click trong lúc đang reroll.
  - `UIManager`: `[SerializeField] RelicChoosePopup relicChoosePopup;` + `public RelicChoosePopup RelicChoosePopup => relicChoosePopup;`.
  - Mô tả card: `relic.FormatDescription(player.CurrentPower)`.

- [ ] **Step 1: Implement script.**
- [ ] **Step 2: Dựng prefab trong Unity** (thủ công hoặc qua Unity MCP): popup dưới `popupUI` của UIManager, 3 card, 2 nút reroll; gán field.
- [ ] **Step 3: Verify (Review Focus 5)** — Energy đầy → về Idle → popup hiện 3 card, game dừng (timeScale 0), countdown dừng, tap ngoài không đóng. Lần đầu thấy relic có `NEW!`, lần sau không. Coin ≥ 200 → nút Coin, trừ 200 khi bấm, bộ mới khác ≥ 1 card; Coin < 200 → nút Ads ngay (không disabled). Sau 1 Coin + 2 Ads → ẩn nút. Chỉ còn đúng 3 relic eligible → không có nút Reroll. Chọn Power Boost → Power tăng đúng 150%, Energy về 0.
- [ ] **Step 4: Báo file** — liệt kê file đã tạo/sửa của task (kèm `.meta`) cho user tự commit. Không chạy `git`.

---

### Task 14: Energy Ring, MAX RELIC tooltip, icon fly, Current Relics panel

**Files:**
- Create: `UI/Relic/EnergyRingView.cs`, `UI/Relic/RelicIconFlyView.cs`, `UI/Relic/RelicTabButton.cs`, `UI/Relic/CurrentRelicsPanel.cs`
- Modify: `UI/InGameUI.cs` (field + property cho `RelicTabButton`, `CurrentRelicsPanel`, `RelicIconFlyView`)

**Interfaces:**
- Consumes: `RelicEnergyChangedEvent`, `RelicMaxTooltipEvent`, `RelicAcquiredEvent`, `RunResetEvent`, `RelicManager.OwnedRelics`.
- Produces:
  - `EnergyRingView : MonoBehaviour` (con của Player, world-space canvas) — serialized `Image fill`, `GameObject maxTooltip`, `float tooltipDuration = 1.5f`; fill = `Energy / Max`; tooltip bật khi `RelicMaxTooltipEvent` rồi tự tắt (`ignoreTimeScale: true`).
  - `RelicTabButton : MonoBehaviour` — serialized `Button button`, `CurrentRelicsPanel panel`; `RectTransform FlyTarget`; click → `panel.Toggle()`.
  - `CurrentRelicsPanel : MonoBehaviour` — serialized `RectTransform root`, `Vector2 hiddenAnchoredPosition`, `Vector2 shownAnchoredPosition`, `float slideDuration = 0.25f`, `Image slotPrefab`, `Transform slotParent`; `void Toggle()`, `void Rebuild(IReadOnlyList<RelicRuntime> owned)`; giữ vị trí hidden/shown nhập tay (pattern `KeyDisplay`); kill tween khi disable; Rebuild khi `RelicAcquiredEvent`/`RunResetEvent`.
  - `RelicIconFlyView : MonoBehaviour` — serialized `Image flyIcon`, `float flyDuration = 0.6f`, `RelicTabButton target`; khi `RelicAcquiredEvent`: icon hiện giữa màn hình rồi tween tới `target.FlyTarget` bằng `SetUpdate(true)`.

- [ ] **Step 1: Implement 4 script + gắn vào InGameUI/Player prefab.**
- [ ] **Step 2: Verify** — kill tăng ring đúng tier; chọn relic → icon bay về tab, ring về 0; tap tab → panel trượt ra liệt kê relic, tap lại → thu vào; đủ 5 relic (hoặc eligible ≤ 2 khi Energy đầy) + kill tiếp → tooltip MAX RELIC; Restart → panel rỗng, ring 0; Revive → giữ nguyên.
- [ ] **Step 3: Báo file** — liệt kê file đã tạo/sửa của task (kèm `.meta`) cho user tự commit. Không chạy `git`.

---

### Task 15: Relic Book (Home)

**Files:**
- Create: `UI/Relic/RelicBookPanel.cs`, `UI/Relic/RelicBookSlot.cs`
- Modify: `UI/HomePanel.cs` (nút mở Book bên trái), `Manager/UIManager.cs` (field + `ShowRelicBook()`)

**Interfaces:**
- Consumes: `RelicManager.Database.Relics`, `DataManager.IsRelicDiscovered`, `DataManager.DiscoveredRelicCount`.
- Produces:
  - `RelicBookSlot : MonoBehaviour` — serialized `Image icon`, `TextMeshProUGUI nameText`, `TextMeshProUGUI descriptionText`, `GameObject lockedRoot`; `void Bind(RelicDataSO relic, bool discovered)` (chưa gặp → `lockedRoot` "?" và ẩn tên/mô tả).
  - `RelicBookPanel : PopupUI` — serialized `RelicBookSlot slotPrefab`, `Transform slotParent`, `TextMeshProUGUI progressText`; `Show` rebuild đủ slot theo `Database.Relics`, `progressText = $"{discovered}/{total}"`. Có nút đóng (`exitButton`).

- [ ] **Step 1: Implement + dựng prefab + nút ở HomePanel.**
- [ ] **Step 2: Verify** — save mới: mọi slot "?" và `0/N`; vào game, popup hiện 3 relic → về Home, 3 slot mở khoá, `3/N` (không cần chọn); xoá app/kill app giữa level → Book vẫn giữ.
- [ ] **Step 3: Báo file** — liệt kê file đã tạo/sửa của task (kèm `.meta`) cho user tự commit. Không chạy `git`.

---

### Task 16: Data asset + kiểm thử tổng

**Files:**
- Create (asset): `Assets/_Game/Data/Configs/Relic/RelicDatabase.asset`, `PowerBoost.asset`, `KillCombo.asset`, `ItemAmplifier.asset`, `WeaponChain.asset`
- Modify (asset): các `EnemyDataSO` (`energyTier`)

- [ ] **Step 1: Tạo asset relic** — `relicId` / `requiredMechanic` / `category`:
  - `power_boost` / `None` / `PowerGrowth`, description chứa `{X}` (vd "Gain +{X} Power instantly.")
  - `kill_combo` / `Enemy` / `KillCombo`
  - `item_amplifier` / `Item` / `Risk`
  - `weapon_chain` / `Weapon` / `KillCombo`
  - `RelicDatabase`: thêm 4 relic, giữ default (10 / 5 / 1-2-3-4 / 200 / 2 / `ReplacesCoinSlot`). Gán vào `RelicManager`.
- [ ] **Step 2: Điền `energyTier`** — mặc định gợi ý: enemy thường `I`, `RangeEnemyDataSO` `II`, `BomberDataSO` `II`, `BossEntityDataSO` `IV`; sau đó dev chỉnh theo Character sheet của GD.
- [ ] **Step 3: Chạy toàn bộ EditMode test** — Expected: tất cả fixture `HeroTower.Tests.Relic.*` PASS.
- [ ] **Step 4: Kiểm thử thủ công (spec §13.2, phần Giai đoạn 1)** — Revive khi pending popup; Restart/Home khi popup mở (popup đóng, timeScale = 1, run reset); chuỗi kill làm Energy đầy giữa combat → popup chỉ mở khi về Idle; Divine Sword kill cộng Energy + counter; Ambush chỉ cộng Energy; projected power khớp thực nhận với Item Amplifier/Kill Combo/Weapon Chain; tutorial và popup cùng lần Idle → tutorial trước.
- [ ] **Step 5: Báo file** — liệt kê file đã tạo/sửa của task (kèm `.meta`) cho user tự commit. Không chạy `git`.
