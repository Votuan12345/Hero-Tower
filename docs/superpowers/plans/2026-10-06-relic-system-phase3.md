# Relic System — Giai đoạn 3 (10 relic còn lại) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Hoàn thiện 10 relic còn lại (Power Growth, Power Master, Forbidden Power, Power Sacrifice, First Blood, Risk Rebound, Boom Master, Last Resort, Weapon Upgrade, Lucky Step) cùng phần framework còn thiếu (event node/item, Reward Room/Bomb modifier, Idle settled, Revive, charged targeting).

**Architecture:** Giữ nguyên mô hình GĐ1: relic = 1 file `<Name>RelicSO.cs` (SO + runtime), modifier thuần + listener đổi state, `RelicRunState` phân loại theo interface và dispatch. Gameplay chỉ raise event / gọi Preview tại đúng chỗ áp Power hiện có. Charged relic (Power Sacrifice, Last Resort) dùng `RelicTargetingController` mới (kiểu Divine Sword); logic số (cost, power target) nằm trong runtime thuần để test EditMode.

**Tech Stack:** Unity 2022.3.62f2, C#, UniTask, DOTween, Odin, TextMeshPro, `EventBus<T>`, Unity Test Framework 1.6.0 (EditMode).

**Spec:** `docs/superpowers/specs/2026-10-01-relic-system-design.md` (Rev 6) §4.3, §4.4, §5, §6.4, §6.6, §8, §9, §11, §12 — đọc kèm. Bối cảnh code GĐ1 + Multi-Phase: `docs/superpowers/ConversationSummary_20.md`.

## Global Constraints

- Namespace: runtime/SO `HeroTower.Relic`, test `HeroTower.Tests.Relic`, event `HeroTower.Events` (`Gameplay/GameEvents.cs`), `RelicManager` + `RelicTargetingController` ở global namespace (như `GameManager`).
- Không `.asmdef`; test trong `Assets/_Game/Scripts/ToolEditor/Editor/Tests/Relic/`.
- File relic: `Gameplay/Relic/Effects/<Name>RelicSO.cs` (tên class SO == tên file — Unity cần để tạo asset).
- Làm tròn `RelicMath.Scale` / `RoundHalfUp` sau **mỗi** modifier; thứ tự = thứ tự nhận relic.
- Rule D25: kill `BaseReward <= 0` không qua modifier, không dispatch `IOnEnemyKilled` (đã có trong `RelicRunState`, không lặp lại trong relic).
- Giá trị pin (field SO, sửa được trong asset): Power Growth `+10·2^(n−1)`, n = 1..5; Power Master 10/20/30%; Forbidden Power vay 100%, 5 node, trả `Borrowed × 3`, Power tối thiểu 1; Power Sacrifice cost 20%, target 50%; First Blood x2; Risk Rebound x2; Last Resort cost 50%; Weapon Upgrade x2; Lucky Step node thứ 5 x2.
- `KillSource.LastResort` thêm **cuối** enum (giữ giá trị int cũ).
- `relics == null` / không có relic → mọi luồng giữ 100% hành vi cũ.
- Line endings: sửa bằng Edit tool, không rewrite cả file bằng script (file CRLF/LF lẫn lộn).
- **Git: không commit.** Bước cuối mỗi task = "Báo file" (danh sách file tạo/sửa kèm `.meta`).
- Chạy test: Unity MCP `run_tests` mode `EditMode` (hoặc Test Runner). Hiện có 77 test pass. Play mode bị đứng khi Editor không focus → mọi kiểm tra Play = checklist cho user.

## Quyết định implementation (spec không nói rõ — cần user xác nhận khi review)

| # | Quyết định | Lý do |
|---|---|---|
| P1 | Charged relic: Power sau khi trừ cost **tối thiểu 1** (`max(1, P − Cost)`). | Power 1 + Last Resort: `Round(0.5) = 1` → về 0 = chết vô lý. Đồng bộ "min 1" của Forbidden Power. |
| P2 | Last Resort giống Divine Sword: enemy chết → player **di chuyển vào node** (`MoveToNodeWithoutInteractionAsync`) → cộng reward → raise `EnemyDefeatedEvent`/`BossDefeatedEvent` trễ → node có Princess thì vào `SaveTheGirlState`. Không có target → không vào targeting bắt buộc (D10: Cancel giữ charge, Idle sau có target mới mở). | User chốt 2026-10-06. |
| P3 | Target hợp lệ của charged relic = node **kề** + có đường đi hợp lệ + có `EnemyEntity` đang active — **gồm cả Boss/MiniBoss** (`BossEntity`), Enemy, RangeEnemy, Bomber. Last Resort giết Boss ở level Boss → `BossDefeatedEvent` → thắng level như Divine Sword. | User chốt 2026-10-06 (ghi đè spec "không Boss"). |
| P4 | Lucky Step đếm **mọi kill có điểm** (Combat, Divine Sword, Last Resort) qua `IOnEnemyKilled`, còn node Item / Reward Room qua `NodePowerEffectEvent`. | Modifier kill chạy cho mọi nguồn → nếu nguồn nào không đếm thì preview x2 mà không tiêu lượt. |
| P5 | Forbidden Power khoá node theo `phaseIndex:nodeId`: cùng id ở 2 phase = 2 node khác nhau; trong 1 phase mỗi node chỉ đếm 1 lần. Bộ đếm 5 giữ qua phase. Node có kết quả ≠ `Empty` đều đếm (kể cả `PhaseExitReached`, item Ads bị bỏ qua). | Map phase 2/3 có thể dùng lại nodeId của phase 1. |
| P6 | `WeaponReceivedEvent` của item trên map dời xuống **sau vòng lặp** item (cùng chỗ raise `ItemAppliedEvent`); ở Reward Room, Power của phần thưởng được tính **trước** khi trao Weapon. | Weapon Upgrade/Lucky Step phải preview trước commit; nếu commit giữa vòng lặp, projected power (preview cả node) lệch Power thực nhận. |
| P7 | Reward Room: **Item Amplifier không áp** (spec: Item Mod chỉ cho item trên map). Chỉ Weapon Upgrade và Lucky Step có `IRewardRoomPowerModifier`. | Theo bảng §4.4. |
| P8 | Category: Power Growth/Power Master → `PowerGrowth`; Forbidden/Sacrifice/Risk Rebound/Last Resort → `Risk`; First Blood → `KillCombo`; Boom Master/Weapon Upgrade/Lucky Step → `ItemMapInteraction`. | Đề xuất — chỉnh trong asset nếu GD khác. |

## Review Focus

1. **Forbidden Power qua nhiều phase dùng lại nodeId** — người chơi mong node phase 2 vẫn được đếm dù trùng id với phase 1. Test `Forbidden_SameNodeIdDifferentPhase_CountsTwice` ở Task 4.
2. **Chết ở node thứ 5 của Forbidden Power rồi Revive** — mong không bị trừ Debt ngay, bộ đếm quay về 5. Test `Forbidden_RevivedAfterFifthNode_ResetsWithoutDebt` ở Task 4.
3. **Charged relic khi Power = 1** — mong không chết vì cost. Test `LastResort_PowerOne_CostOne` (Task 4) + clamp P1 kiểm thủ công ở Task 8 Step 5.
4. **Node có nhiều item ở lượt Lucky Step thứ 5 / 2 Weapon trên 1 node khi có Weapon Upgrade** — mong số projected khi hover bằng đúng Power nhận. Test `LuckyStep_FifthNode_DoublesEveryValueOfThatNode` (Task 3) + thủ công Task 6 Step 5.
5. **Boom nổ trúng player đang di chuyển khi có Boom Master** — mong Power tăng, không chết, không kẹt movement. Thủ công Task 7 Step 4.

---

## File Structure

**Tạo mới — `Assets/_Game/Scripts/Gameplay/Relic/Effects/`**
`PowerGrowthRelicSO.cs`, `PowerMasterRelicSO.cs`, `FirstBloodRelicSO.cs`, `RiskReboundRelicSO.cs`, `WeaponUpgradeRelicSO.cs`, `LuckyStepRelicSO.cs`, `BoomMasterRelicSO.cs`, `ForbiddenPowerRelicSO.cs`, `PowerSacrificeRelicSO.cs`, `LastResortRelicSO.cs`.

**Tạo mới — khác**
| File | Trách nhiệm |
|---|---|
| `Manager/RelicTargetingController.cs` | Chế độ chọn target cho charged relic: validate target, hover/tap, thực thi Sacrifice / Last Resort, Cancel |
| `UI/Relic/RelicTargetingView.cs` | UI gợi ý khi targeting (icon, text, nút Cancel chỉ khi không có target) |
| `UI/Relic/RelicDebtCountdownView.cs` | Số đếm ngược Forbidden Power dưới chân player |
| Test: `KillRelicTests.cs`, `NodeRelicTests.cs`, `RiskRelicTests.cs`, `RelicFrameworkPhase3Tests.cs` | EditMode |

**Sửa:** `Gameplay/Relic/RelicContexts.cs`, `Gameplay/Relic/RelicInterfaces.cs`, `Gameplay/Relic/RelicRunState.cs`, `Gameplay/GameEvents.cs`, `Manager/RelicManager.cs`, `Gameplay/Player/PlayerInteractionHandler.cs`, `Gameplay/Player/PlayerController.cs`, `Manager/GameManager.cs`, `Gameplay/Entity/EnemyEntity.cs`, `Gameplay/Entity/BombHazard.cs`, `Gameplay/Player/PlayerPendingDamageQueue.cs`, `UI/Relic/RelicIconFlyView.cs`, asset `Data/Configs/Relic/RelicDatabase.asset` (+10 asset relic).

---

### Task 1: Framework — context, interface, dispatch trong `RelicRunState`

**Files:**
- Modify: `Gameplay/Relic/RelicContexts.cs`, `Gameplay/Relic/RelicInterfaces.cs`, `Gameplay/Relic/RelicRunState.cs`
- Test: `ToolEditor/Editor/Tests/Relic/RelicFrameworkPhase3Tests.cs`

**Interfaces:**
- Produces (contexts):
  - `enum KillSource { Combat, DivineSword, Ambush, LastResort }`
  - `readonly struct NodeContext { string NodeId; int PhaseIndex; string Key => $"{PhaseIndex}:{NodeId}"; ctor(string nodeId, int phaseIndex) }`
  - `readonly struct RewardRoomContext { ItemDataSO Item; bool IsWeapon; int PhaseIndex; ctor(ItemDataSO item, bool isWeapon, int phaseIndex) }` (`Item` null = phần thưởng Power thuần)
  - `readonly struct ItemAppliedContext { ItemDataSO ItemData; int AppliedDelta; bool IsNegative; ctor(...) }`
  - `readonly struct ChargedOutcome { int PlayerCost; int NewTargetPower; bool KillsTarget; ctor(...) }`
- Produces (interfaces, trong `RelicInterfaces.cs`):
  - `IRewardRoomPowerModifier { PowerValue ModifyRewardRoomPower(PowerValue value, in RewardRoomContext ctx); }`
  - `IBombValueModifier { int ModifyBombDelta(int delta); }` (delta âm = damage)
  - `IOnItemApplied { void OnItemApplied(in ItemAppliedContext ctx); }`
  - `IOnNodePowerEffect { void OnNodePowerEffect(in NodeContext ctx); }`
  - `IOnNodeInteracted { void OnNodeInteracted(in NodeContext ctx); }`
  - `IOnIdleSettled { RelicPowerChange OnIdleSettled(in RelicActionContext ctx); }`
  - `IOnRevived { void OnRevived(); }`
  - `IRelicChargedAction { int Charges { get; } ChargedOutcome Resolve(int playerPower, int targetPower); void ConsumeCharge(); }` (`Resolve` thuần)
  - `IRelicCountdown { bool IsCountdownActive { get; } int CountdownRemaining { get; } }`
- Produces (`RelicRunState`, public):
  - `PowerValue PreviewRewardRoomPower(PowerValue baseValue, in RewardRoomContext ctx)`
  - `int PreviewBombDelta(int delta)`
  - `void CommitItemApplied(in ItemAppliedContext ctx)`, `void CommitNodePowerEffect(in NodeContext ctx)`, `void CommitNodeInteracted(in NodeContext ctx)`, `void NotifyRevived()`
  - `int NotifyIdleSettled(int currentPower)` — gọi lần lượt `OnIdleSettled` với Power đang chạy (`p += change.Delta` sau mỗi relic), trả tổng delta `p − currentPower`
  - `IRelicChargedAction FindPendingCharged()` — relic charged đầu tiên (theo thứ tự nhận) có `Charges > 0`, không có → `null`
  - `IRelicCountdown FindActiveCountdown()` — relic đầu tiên có `IsCountdownActive`, không có → `null`

- [ ] **Step 1: Write the failing test** — `RelicFrameworkPhase3Tests.cs`, stub relic khai báo trong file test như `RelicRunStatePipelineTests`:

```csharp
[Test] public void RewardRoomAndBombModifiers_RunInAcquisitionOrder()
{
    var s = new RelicRunState(10, 5);
    s.TryAdd(new RoomMul(2f)); s.TryAdd(new RoomMul(1.5f)); s.TryAdd(new BombFlip());
    var ctx = new RewardRoomContext(null, false, 0);
    Assert.AreEqual(30, s.PreviewRewardRoomPower(PowerValue.Additive(10), ctx).Delta);
    Assert.AreEqual(3f, s.PreviewRewardRoomPower(PowerValue.Multiplier(1f), ctx).Factor, 1e-4f);
    Assert.AreEqual(25, s.PreviewBombDelta(-25));
}

[Test] public void NoRelics_PreviewsReturnBaseValue()
{
    var s = new RelicRunState(10, 5);
    Assert.AreEqual(7, s.PreviewRewardRoomPower(PowerValue.Additive(7), default).Delta);
    Assert.AreEqual(-9, s.PreviewBombDelta(-9));
    Assert.AreEqual(0, s.NotifyIdleSettled(100));
    Assert.IsNull(s.FindPendingCharged());
    Assert.IsNull(s.FindActiveCountdown());
}

[Test] public void Commits_DispatchToListeners_AndResetClears()
{
    var s = new RelicRunState(10, 5); var l = new AllListener(); s.TryAdd(l);
    s.CommitItemApplied(new ItemAppliedContext(null, -5, true));
    s.CommitNodePowerEffect(new NodeContext("A", 0));
    s.CommitNodeInteracted(new NodeContext("A", 0));
    s.NotifyRevived();
    Assert.AreEqual(4, l.Calls);
    s.Reset(); s.NotifyRevived();
    Assert.AreEqual(4, l.Calls);
}

[Test] public void IdleSettled_ChainsPowerBetweenRelics()
{
    var s = new RelicRunState(10, 5);
    s.TryAdd(new IdleHalve()); s.TryAdd(new IdleHalve());   // mỗi relic: Delta = -(P/2)
    Assert.AreEqual(-75, s.NotifyIdleSettled(100));          // 100 → 50 → 25
}

[Test] public void FindPendingCharged_SkipsSpentCharges()
{
    var s = new RelicRunState(10, 5); var a = new Charged(); var b = new Charged();
    s.TryAdd(a); s.TryAdd(b);
    Assert.AreSame(a, s.FindPendingCharged());
    a.ConsumeCharge();
    Assert.AreSame(b, s.FindPendingCharged());
}

[Test] public void NodeContext_KeyIncludesPhase() =>
    Assert.AreNotEqual(new NodeContext("N1", 0).Key, new NodeContext("N1", 1).Key);
```

Stub: `RoomMul(k)` (`IRewardRoomPowerModifier`, `value.Scale(k)`), `BombFlip` (`IBombValueModifier`, `-delta` khi `delta < 0`), `AllListener` (4 interface `IOnItemApplied/IOnNodePowerEffect/IOnNodeInteracted/IOnRevived`, đếm `Calls`), `IdleHalve` (`IOnIdleSettled`, `new RelicPowerChange(-(ctx.CurrentPower / 2))`), `Charged` (`IRelicChargedAction`, `Charges = 1`, `ConsumeCharge` → 0). Tất cả `base(null)`.

- [ ] **Step 2: Run test to verify it fails** — `run_tests` EditMode, filter `HeroTower.Tests.Relic.RelicFrameworkPhase3Tests`. Expected: compile error (type chưa tồn tại).

- [ ] **Step 3: Implement** — thêm type/interface theo Interfaces. Trong `RelicRunState`: 7 list mới (`_rewardRoomModifiers`, `_bombModifiers`, `_itemAppliedListeners`, `_nodePowerListeners`, `_nodeInteractedListeners`, `_idleSettledListeners`, `_revivedListeners`) + `_charged`, `_countdowns`; phân loại trong `TryAdd`, clear trong `Reset`. Các hàm Preview/Commit theo khuôn `PreviewItemValue` / `CommitWeaponReceived` sẵn có.

- [ ] **Step 4: Run test to verify it passes** — Expected: 6 PASS; toàn bộ EditMode 83/83.

- [ ] **Step 5: Báo file.**

---

### Task 2: Relic kill — Power Growth, Power Master, First Blood, Risk Rebound

**Files:**
- Create: `Gameplay/Relic/Effects/PowerGrowthRelicSO.cs`, `PowerMasterRelicSO.cs`, `FirstBloodRelicSO.cs`, `RiskReboundRelicSO.cs`
- Test: `ToolEditor/Editor/Tests/Relic/KillRelicTests.cs`

**Interfaces:**
- Consumes: Task 1 (`IOnItemApplied`, `ItemAppliedContext`); GĐ1 `IKillRewardModifier`, `IOnEnemyKilled`, `IOnPhaseEntered`.
- Produces:
  - `PowerGrowthRelicSO { int baseBonus = 10; int maxKills = 5; }` → `PowerGrowthRelic : IKillRewardModifier, IOnEnemyKilled` — kill thứ n (0-based `_kills < maxKills`): `value + baseBonus · 2^_kills`; sau `maxKills` kill không cộng nữa.
  - `PowerMasterRelicSO { float[] percents = {10, 20, 30}; }` → `PowerMasterRelic : IKillRewardModifier, IOnEnemyKilled, IOnPhaseEntered` — kill thứ i của phase (`i < percents.Length`): `value + RelicMath.Scale(value, percents[i]/100)`; `OnPhaseEntered` → `_kills = 0`.
  - `FirstBloodRelicSO { float multiplier = 2f; }` → `FirstBloodRelic : IKillRewardModifier, IOnEnemyKilled, IOnPhaseEntered` — chưa kill trong phase → `Scale(value, multiplier)`.
  - `RiskReboundRelicSO { float multiplier = 2f; }` → `RiskReboundRelic : IKillRewardModifier, IOnItemApplied, IOnEnemyKilled` — `OnItemApplied` arm khi `ctx.IsNegative && ctx.AppliedDelta < 0`; armed → kill kế tiếp `Scale(value, multiplier)`; `OnEnemyKilled` → disarm.

- [ ] **Step 1: Write the failing test** — `KillRelicTests.cs` dùng helper `Kill(r)`, `So<T>()`, `With(...)` như `SampleRelicTests`:

```csharp
[Test] public void PowerGrowth_AddsDoublingBonus_ForFiveKills()
{
    var s = With(So<PowerGrowthRelicSO>());
    int[] expected = { 20, 30, 50, 90, 170, 10, 10 };
    for (int i = 0; i < expected.Length; i++)
    {
        Assert.AreEqual(expected[i], s.PreviewKillReward(10, Kill(10)), $"kill {i + 1}");
        s.CommitKill(Kill(10));
    }
}

[Test] public void PowerMaster_FirstThreeKillsOfPhase_ThenResetsOnPhase()
{
    var s = With(So<PowerMasterRelicSO>());
    int[] expected = { 110, 120, 130, 100 };
    foreach (var e in expected) { Assert.AreEqual(e, s.PreviewKillReward(100, Kill(100))); s.CommitKill(Kill(100)); }
    s.NotifyPhaseEntered(1);
    Assert.AreEqual(110, s.PreviewKillReward(100, Kill(100)));
}

[Test] public void PowerMaster_RoundsHalfUp() => Assert.AreEqual(39, With(So<PowerMasterRelicSO>()).PreviewKillReward(35, Kill(35))); // 35 + Round(3.5)

[Test] public void FirstBlood_DoublesFirstKillEachPhase()
{
    var s = With(So<FirstBloodRelicSO>());
    Assert.AreEqual(200, s.PreviewKillReward(100, Kill(100))); s.CommitKill(Kill(100));
    Assert.AreEqual(100, s.PreviewKillReward(100, Kill(100)));
    s.NotifyPhaseEntered(1);
    Assert.AreEqual(200, s.PreviewKillReward(100, Kill(100)));
}

[Test] public void FirstBlood_ThenWeaponChain_GddExample()
{
    var s = With(So<FirstBloodRelicSO>(), So<WeaponChainRelicSO>());
    s.CommitWeaponReceived(new WeaponContext(null, WeaponSource.Map));
    Assert.AreEqual(375, s.PreviewKillReward(125, Kill(125)));
}

[Test] public void RiskRebound_ArmsOnlyOnRealNegativeItem()
{
    var s = With(So<RiskReboundRelicSO>());
    s.CommitItemApplied(new ItemAppliedContext(null, 20, false));
    s.CommitItemApplied(new ItemAppliedContext(null, 0, true));
    Assert.AreEqual(50, s.PreviewKillReward(50, Kill(50)));
    s.CommitItemApplied(new ItemAppliedContext(null, -5, true));
    Assert.AreEqual(100, s.PreviewKillReward(50, Kill(50)));
    s.CommitKill(Kill(50));
    Assert.AreEqual(50, s.PreviewKillReward(50, Kill(50)));
}

[Test] public void ZeroRewardKill_DoesNotConsumeGrowthOrFirstBlood()
{
    var s = With(So<PowerGrowthRelicSO>(), So<FirstBloodRelicSO>());
    s.CommitKill(new KillContext(null, 0, EnemyEnergyTier.I, 0, KillSource.Ambush));
    Assert.AreEqual(40, s.PreviewKillReward(10, Kill(10))); // (10+10)·2
}
```

- [ ] **Step 2: Run** — Expected: compile error.
- [ ] **Step 3: Implement** 4 file theo Interfaces, khuôn `KillComboRelicSO.cs` (`[CreateAssetMenu(fileName = "Relic_<Name>", menuName = "HeroTower/Relic/Effects/<Name>")]`).
- [ ] **Step 4: Run** — Expected: 7 PASS; tổng 90/90.
- [ ] **Step 5: Báo file.**

---

### Task 3: Relic node — Weapon Upgrade, Lucky Step, Boom Master

**Files:**
- Create: `Gameplay/Relic/Effects/WeaponUpgradeRelicSO.cs`, `LuckyStepRelicSO.cs`, `BoomMasterRelicSO.cs`
- Test: `ToolEditor/Editor/Tests/Relic/NodeRelicTests.cs`

**Interfaces:**
- Consumes: Task 1 (`IRewardRoomPowerModifier`, `IBombValueModifier`, `IOnNodePowerEffect`, `RewardRoomContext`, `NodeContext`).
- Produces:
  - `WeaponUpgradeRelicSO { float multiplier = 2f; }` → `WeaponUpgradeRelic : IItemValueModifier, IRewardRoomPowerModifier, IOnWeaponReceived, IOnPhaseEntered` — chưa dùng lượt phase này && `ctx.IsWeapon` → `value.Scale(multiplier)`; `OnWeaponReceived` → dùng lượt (D24: cả khi Power 0); `OnPhaseEntered` → reset.
  - `LuckyStepRelicSO { int nodesPerTrigger = 5; float multiplier = 2f; }` → `LuckyStepRelic : IKillRewardModifier, IItemValueModifier, IRewardRoomPowerModifier, IOnEnemyKilled, IOnNodePowerEffect` — `IsLuckyNext => _count + 1 == nodesPerTrigger`; 3 modifier: lucky → Scale; `OnEnemyKilled` / `OnNodePowerEffect` → `_count++`, chạm `nodesPerTrigger` → 0 (quyết định P4).
  - `BoomMasterRelicSO` → `BoomMasterRelic : IBombValueModifier` — `delta < 0 ? -delta : delta`.

- [ ] **Step 1: Write the failing test** — `NodeRelicTests.cs`:

```csharp
private static ItemContext Weapon() => new ItemContext(null, true, false, 0);
private static ItemContext Plain(bool negative = false) => new ItemContext(null, false, negative, 0);
private static NodeContext Node(string id) => new NodeContext(id, 0);

[Test] public void WeaponUpgrade_FirstWeaponPerPhase_MapAndRewardRoom()
{
    var s = With(So<WeaponUpgradeRelicSO>());
    Assert.AreEqual(20, s.PreviewItemValue(PowerValue.Additive(20), Plain()).Delta);
    Assert.AreEqual(40, s.PreviewItemValue(PowerValue.Additive(20), Weapon()).Delta);
    Assert.AreEqual(40, s.PreviewRewardRoomPower(PowerValue.Additive(20), new RewardRoomContext(null, true, 0)).Delta);
    s.CommitWeaponReceived(new WeaponContext(null, WeaponSource.RewardRoom));
    Assert.AreEqual(20, s.PreviewItemValue(PowerValue.Additive(20), Weapon()).Delta);
    s.NotifyPhaseEntered(1);
    Assert.AreEqual(40, s.PreviewItemValue(PowerValue.Additive(20), Weapon()).Delta);
}

[Test] public void LuckyStep_FifthPowerNode_Doubles_CountsKillsAndNodes()
{
    var s = With(So<LuckyStepRelicSO>());
    s.CommitKill(Kill(10)); s.CommitNodePowerEffect(Node("a")); s.CommitKill(Kill(10)); s.CommitNodePowerEffect(Node("b"));
    Assert.AreEqual(20, s.PreviewKillReward(10, Kill(10)));
    Assert.AreEqual(-20, s.PreviewItemValue(PowerValue.Additive(-10), Plain(true)).Delta);
    Assert.AreEqual(4f, s.PreviewItemValue(PowerValue.Multiplier(2f), Plain()).Factor, 1e-4f);
    Assert.AreEqual(20, s.PreviewRewardRoomPower(PowerValue.Additive(10), default).Delta);
    s.CommitNodePowerEffect(Node("e"));
    Assert.AreEqual(10, s.PreviewKillReward(10, Kill(10)), "reset sau node thứ 5");
}

[Test] public void LuckyStep_FifthNode_DoublesEveryValueOfThatNode()
{
    var s = With(So<LuckyStepRelicSO>());
    for (int i = 0; i < 4; i++) s.CommitNodePowerEffect(Node("n" + i));
    for (int i = 0; i < 3; i++)
        Assert.AreEqual(30, s.PreviewItemValue(PowerValue.Additive(15), Plain()).Delta, "mọi item của node thứ 5");
}

[Test] public void LuckyStep_ZeroRewardKill_DoesNotCount()
{
    var s = With(So<LuckyStepRelicSO>());
    for (int i = 0; i < 4; i++) s.CommitKill(new KillContext(null, 0, EnemyEnergyTier.I, 0, KillSource.Ambush));
    Assert.AreEqual(10, s.PreviewKillReward(10, Kill(10)));
}

[Test] public void WeaponUpgrade_ThenLuckyStep_Stack()
{
    var s = With(So<WeaponUpgradeRelicSO>(), So<LuckyStepRelicSO>());
    for (int i = 0; i < 4; i++) s.CommitNodePowerEffect(Node("n" + i));
    Assert.AreEqual(200, s.PreviewItemValue(PowerValue.Additive(50), Weapon()).Delta);
}

[Test] public void BoomMaster_FlipsDamageSign()
{
    Assert.AreEqual(30, With(So<BoomMasterRelicSO>()).PreviewBombDelta(-30));
    Assert.AreEqual(-30, new RelicRunState(10, 5).PreviewBombDelta(-30));
}
```

- [ ] **Step 2: Run** — Expected: compile error.
- [ ] **Step 3: Implement** 3 file theo Interfaces.
- [ ] **Step 4: Run** — Expected: 6 PASS; tổng 96/96.
- [ ] **Step 5: Báo file.**

---

### Task 4: Relic risk — Forbidden Power, Power Sacrifice, Last Resort

**Files:**
- Create: `Gameplay/Relic/Effects/ForbiddenPowerRelicSO.cs`, `PowerSacrificeRelicSO.cs`, `LastResortRelicSO.cs`
- Test: `ToolEditor/Editor/Tests/Relic/RiskRelicTests.cs`

**Interfaces:**
- Consumes: Task 1 (`IOnNodeInteracted`, `IOnIdleSettled`, `IOnRevived`, `IRelicChargedAction`, `IRelicCountdown`, `ChargedOutcome`, `NodeContext.Key`).
- Produces:
  - `ForbiddenPowerRelicSO { float borrowPercent = 100f; int nodesToRepay = 5; float debtMultiplier = 3f; }` + `FormatDescription(power)` thay `{X}` bằng `Scale(power, borrowPercent/100)`, `GetGenericDescription` thay `{X}` bằng `"{borrowPercent}%"` (khuôn `PowerBoostRelicSO`).
  - `ForbiddenPowerRelic : IRelicInstantEffect, IOnNodeInteracted, IOnIdleSettled, IOnRevived, IRelicCountdown`:
    - `Apply(ctx)` → `Borrowed = Scale(P, borrowPercent/100)`, `_remaining = nodesToRepay`, trả `+Borrowed`.
    - `IsCountdownActive => Borrowed > 0 && !_repaid`; `CountdownRemaining => _remaining`.
    - `OnNodeInteracted` → khi active, `_remaining > 0` và `HashSet<string>.Add(ctx.Key)` → `_remaining--`.
    - `OnIdleSettled(ctx)` → active && `_remaining == 0` → `_repaid = true`, trả `max(1, P − Scale(Borrowed, debtMultiplier)) − P`; ngược lại `None`.
    - `OnRevived` → active → `_remaining = nodesToRepay`, clear set.
  - `PowerSacrificeRelicSO { float costPercent = 20f; float targetPowerPercent = 50f; }` → `PowerSacrificeRelic : IRelicChargedAction` — `Charges` bắt đầu 1; `Resolve(P, T) = new ChargedOutcome(Scale(P, costPercent/100), max(1, Scale(T, targetPowerPercent/100)), false)`. `FormatDescription` `{X}` = cost.
  - `LastResortRelicSO { float costPercent = 50f; }` → `LastResortRelic : IRelicChargedAction` — `Resolve(P, T) = new ChargedOutcome(Scale(P, costPercent/100), 0, true)`. `FormatDescription` `{X}` = cost.

- [ ] **Step 1: Write the failing test** — `RiskRelicTests.cs`:

```csharp
private static (RelicRunState s, ForbiddenPowerRelic r) Forbidden(int power, out int borrowed)
{
    var s = new RelicRunState(10, 5);
    var r = (ForbiddenPowerRelic)So<ForbiddenPowerRelicSO>().CreateRuntime();
    s.TryAdd(r);
    borrowed = r.Apply(new RelicActionContext(power)).Delta;
    return (s, r);
}
private static void Interact(RelicRunState s, string id, int phase = 0) => s.CommitNodeInteracted(new NodeContext(id, phase));

[Test] public void Forbidden_Borrows_CountsDistinctNodes_RepaysAtIdle()
{
    var (s, r) = Forbidden(100, out int borrowed);
    Assert.AreEqual(100, borrowed);
    Interact(s, "a"); Interact(s, "a"); Interact(s, "b");
    Assert.AreEqual(3, r.CountdownRemaining);
    Assert.AreEqual(0, s.NotifyIdleSettled(200), "chưa đủ 5 node");
    Interact(s, "c"); Interact(s, "d"); Interact(s, "e");
    Assert.AreEqual(0, r.CountdownRemaining);
    Assert.AreEqual(-300, s.NotifyIdleSettled(450));      // P = 450 − 100×3 = 150
    Assert.IsFalse(r.IsCountdownActive);
    Assert.AreEqual(0, s.NotifyIdleSettled(150), "chỉ trả 1 lần");
}

[Test] public void Forbidden_DebtNeverDropsBelowOne()
{
    var (s, _) = Forbidden(100, out _);
    foreach (var id in new[] { "a", "b", "c", "d", "e" }) Interact(s, id);
    Assert.AreEqual(-79, s.NotifyIdleSettled(80));       // còn 1
}

[Test] public void Forbidden_SameNodeIdDifferentPhase_CountsTwice()
{
    var (s, r) = Forbidden(10, out _);
    Interact(s, "n1", 0); Interact(s, "n1", 1);
    Assert.AreEqual(3, r.CountdownRemaining);
}

[Test] public void Forbidden_RevivedAfterFifthNode_ResetsWithoutDebt()
{
    var (s, r) = Forbidden(10, out _);
    foreach (var id in new[] { "a", "b", "c", "d", "e" }) Interact(s, id);
    s.NotifyRevived();
    Assert.AreEqual(5, r.CountdownRemaining);
    Assert.AreEqual(0, s.NotifyIdleSettled(20));
    Interact(s, "a");
    Assert.AreEqual(4, r.CountdownRemaining, "node đã đếm trước revive được đếm lại");
}

[TestCase(100, 31, 20, 16)] [TestCase(1, 1, 0, 1)] [TestCase(237, 9, 47, 5)]
public void PowerSacrifice_CostAndHalvedTarget(int p, int t, int cost, int newT)
{
    var r = (IRelicChargedAction)So<PowerSacrificeRelicSO>().CreateRuntime();
    var o = r.Resolve(p, t);
    Assert.AreEqual(cost, o.PlayerCost); Assert.AreEqual(newT, o.NewTargetPower); Assert.IsFalse(o.KillsTarget);
}

[Test] public void LastResort_HalfCost_Kills_ChargeConsumedOnce()
{
    var r = (IRelicChargedAction)So<LastResortRelicSO>().CreateRuntime();
    Assert.AreEqual(1, r.Charges);
    var o = r.Resolve(101, 50);
    Assert.AreEqual(51, o.PlayerCost); Assert.IsTrue(o.KillsTarget);
    Assert.AreEqual(1, r.Charges, "Resolve thuần");
    r.ConsumeCharge();
    Assert.AreEqual(0, r.Charges);
}

[Test] public void LastResort_PowerOne_CostOne() =>
    Assert.AreEqual(1, ((IRelicChargedAction)So<LastResortRelicSO>().CreateRuntime()).Resolve(1, 5).PlayerCost); // clamp ở RelicTargetingController (P1)
```

- [ ] **Step 2: Run** — Expected: compile error.
- [ ] **Step 3: Implement** 3 file theo Interfaces.
- [ ] **Step 4: Run** — Expected: 9 PASS; tổng 105/105.
- [ ] **Step 5: Báo file.**

---

### Task 5: Event + `RelicManager` — commit node/item, Idle settled, Revive, Debt UI event

**Files:**
- Modify: `Gameplay/GameEvents.cs`, `Manager/RelicManager.cs`, `Manager/GameManager.cs`
- Create: `UI/Relic/RelicDebtCountdownView.cs`

**Interfaces:**
- Consumes: Task 1–4.
- Produces (events, `GameEvents.cs`):
  - `ItemAppliedEvent { ItemDataSO ItemData; int AppliedDelta; bool IsNegative; }`
  - `NodeInteractedEvent { string NodeId; }`, `NodePowerEffectEvent { string NodeId; }`
  - `RelicActivatedEvent { RelicDataSO Relic; }`
  - `RelicDebtChangedEvent { bool Active; int RemainingNodes; }`
- Produces (`RelicManager`, public):
  - `PowerValue PreviewRewardRoomPower(ItemDataSO item, PowerValue baseValue)` — `RewardRoomContext(item, item != null && item.IsWeapon, CurrentPhase)`
  - `int PreviewBombDelta(int delta)`
  - `void NotifyRevived()` — `Run.NotifyRevived()` + `RaiseDebtChanged()`
  - `void RunIdleQueue()` — public để `RelicTargetingController` gọi lại sau khi targeting xong (Task 8)
  - `bool IsIdleGateOpen()` — phần chung của `CanOpenPopupNow` (mọi điều kiện trừ `!_popupOpen && Run.HasPendingPopup`), thêm `!(BoosterManager.Instance?.IsDivineSwordActive ?? false)`
- Produces (`RelicDebtCountdownView : MonoBehaviour`, ns `HeroTower.UI`): `[SerializeField] GameObject root; [SerializeField] TMP_Text countText;` subscribe `RelicDebtChangedEvent` (hiện/ẩn + số), `RunResetEvent` (ẩn).

- [ ] **Step 1: Thêm 5 event** vào `GameEvents.cs` cạnh nhóm relic hiện có.

- [ ] **Step 2: `RelicManager`**
  - Subscribe/Unsubscribe trong `OnEnable/OnDisable`: `ItemAppliedEvent` → `Run.CommitItemApplied`; `NodePowerEffectEvent` → `Run.CommitNodePowerEffect(new NodeContext(id, CurrentPhase))`; `NodeInteractedEvent` → `Run.CommitNodeInteracted(...)` rồi `RaiseDebtChanged()`.
  - `HandleIdleStateEntered` → `RunIdleQueue()`; `RunIdleQueue()` → `RunIdleQueueAsync().Forget()`: `await UniTask.Yield()` (giữ như cũ) → `if (!IsIdleGateOpen()) return;` → `ApplyIdleSettled()` → nếu `Run.HasPendingPopup && !_popupOpen` chạy logic popup hiện có (kiểm eligible, consume, `OpenChoosePopup`) → ngược lại `targeting?.TryBeginMandatory()` (Task 8; ở task này để `// Task 8` + bỏ qua khi `targeting == null`).
  - `ApplyIdleSettled()`: `int delta = Run.NotifyIdleSettled(player.CurrentPower)`; `delta != 0` → `player.SetPower(player.CurrentPower + delta)`; `RaiseDebtChanged()`.
  - `RaiseDebtChanged()`: `var c = Run.FindActiveCountdown();` raise `{ Active = c != null, RemainingNodes = c?.CountdownRemaining ?? 0 }`. Gọi thêm ở `BeginRun` và cuối `SelectRelic`.
  - `SelectRelic`: không đổi logic Instant (Forbidden Power vay qua nhánh `IRelicInstantEffect` sẵn có).
- [ ] **Step 3: `GameManager`** — gọi `RelicManager.Instance?.NotifyRevived()` ngay sau `IsReviveInProgress = true;` trong **cả** `ExecuteReviveAsync` và `ExecuteReviveFromTimeoutAsync`.
- [ ] **Step 4: Tạo `RelicDebtCountdownView`** theo Interfaces (khuôn `EnergyRingView`).
- [ ] **Step 5: Verify** — Unity compile sạch (`read_console` không error); EditMode 105/105.
- [ ] **Step 6: Báo file** (kèm ghi chú: user gắn `RelicDebtCountdownView` làm child Player, cạnh `EnergyRingView`).

---

### Task 6: Hook gameplay — node interacted, item applied, Reward Room, Weapon

**Files:**
- Modify: `Gameplay/Player/PlayerInteractionHandler.cs`, `Gameplay/Player/PlayerController.cs`

**Interfaces:**
- Consumes: Task 5 events, `RelicManager.PreviewRewardRoomPower`.
- Produces: `PlayerInteractionHandler.ResolveDestinationInteraction(bool userInitiated)`; `PlayerController.ResolveCurrentNode(bool userInitiated = false)`.

- [ ] **Step 1: User-tap flag.** `PlayerController.ResolveCurrentNode(bool userInitiated = false)` và `ResolveDestinationInteraction(bool userInitiated)` truyền xuống handler. Tap lại node hiện tại (2 chỗ gọi trong `HandleFingerTap`, `ResolveCurrentNode` ở dòng ~373/375) → `true`; `ResolveDestinationInteractionFromMovement` → `true`; `GameManager` (revive, `ContinueMovementAfterReviveAsync`) giữ mặc định `false`.
- [ ] **Step 2: `NodeInteractedEvent`.** Trong `ResolveDestinationInteraction`, ngay sau `InteractionResolver.Resolve(...)`: `if (userInitiated && result.ResultType != InteractionResultType.Empty)` raise `NodeInteractedEvent { NodeId = node.NodeId }` (P5).
- [ ] **Step 3: `CollectItemsAsync`.**
  - Trong vòng lặp, với mỗi item không lethal: ghi lại `(itemData, deltaApplied = virtualPower sau − trước, isNegative = item.ItemType == ItemType.DeBuff)` vào list cục bộ; `hasPowerEffect |= item.ItemType != ItemType.Key`.
  - Giữ `SetWeapon` trong vòng lặp; **bỏ** raise `WeaponReceivedEvent` trong vòng lặp, lưu `ItemDataSO receivedWeapon` (P6).
  - Ngay sau khối `SetPower(finalPower…)` cuối (sau dance/delay): raise `ItemAppliedEvent` cho từng item đã ghi, `WeaponReceivedEvent { WeaponItem = receivedWeapon, Source = WeaponSource.Map }` nếu có, `NodePowerEffectEvent { NodeId = _player.CurrentNode?.NodeId }` nếu `hasPowerEffect`. Nhánh lethal không raise gì.
- [ ] **Step 4: Reward Room.**
  - Thêm `private static int ApplyRewardRoomPower(RewardRoomRewardEntry reward, int power)`: không `IsPowerReward` → `reward.ApplyPower(power)` (giữ cũ); có → base `Add → PowerValue.Additive(reward.value)`, `Multiply → PowerValue.Multiplier(Mathf.Max(1, reward.value))`, qua `RelicManager.Instance?.PreviewRewardRoomPower(reward.itemData, base) ?? base`, trả `value.ApplyTo(power)`. Không relic → kết quả bằng `ApplyPower` cũ (factor nguyên).
  - Trong `ApplyRevealedReward`: tính `nextPower = Mathf.Max(1, ApplyRewardRoomPower(reward, rewardRoomPower))` **trước** `ApplyRewardRoomEntry(...)` (P6); `hadPowerEffect |= reward.IsPowerReward`.
  - Sau `rewardRoom.Collect();` → `hadPowerEffect` thì raise `NodePowerEffectEvent`.
- [ ] **Step 5: Verify** — compile sạch; EditMode 105/105. Checklist Play cho user:
  - Không có relic: nhặt item, Reward Room (Add + Multiply), Weapon map + Reward Room → Power như trước.
  - Weapon Upgrade: hover node Weapon → projected = Power nhận (x2); node có 2 Weapon → projected khớp; Weapon thứ 2 cùng phase không x2.
  - Lucky Step: đếm 4 node (kill/item/Reward Room có Power), node 5 có nhiều item → projected khớp Power nhận; Key/Coin/Lever/Teleport không đếm.
  - Risk Rebound: Debuff/Trap trừ Power → kill sau x2.
- [ ] **Step 6: Báo file.**

---

### Task 7: Boom Master — delta Bomb có dấu

**Files:**
- Modify: `Gameplay/Player/PlayerPendingDamageQueue.cs`, `Gameplay/Entity/BombHazard.cs`

**Interfaces:**
- Consumes: `RelicManager.PreviewBombDelta(int delta)` (Task 5).
- Produces: `PlayerPendingDamageQueue.EnqueueDelta(int delta)` (âm = damage, dương = cộng Power); `Enqueue(int damage)` giữ nguyên chữ ký, gọi `EnqueueDelta(-damage)` khi `damage > 0`.

- [ ] **Step 1: Queue.** `_pending` lưu delta có dấu; bỏ qua `delta == 0`. Trong `ProcessPendingCoreAsync`: `delta < 0` → nhánh damage hiện tại với `damage = -delta` (không đổi); `delta > 0` → `player.SetPower(player.CurrentPower + delta)` (VFX/SFX mặc định), không hurt, không chết, `continue`.
- [ ] **Step 2: `BombHazard`.** Helper `private static int ResolveBombDelta(int damage) => RelicManager.Instance != null ? RelicManager.Instance.PreviewBombDelta(-damage) : -damage;`
  - `Detonate`: `powerText` = `delta > 0 ? "+" + delta : "-" + (-delta)` (ZString như cũ).
  - `ApplyExplosionDamage`: giữ guard `damage <= 0` và check vùng nổ; enqueue `PlayerPendingDamageQueue.EnqueueDelta(ResolveBombDelta(damage))` (tính lại lúc nổ — relic có thể được chọn giữa countdown).
- [ ] **Step 3: Verify** — compile sạch; EditMode 105/105.
- [ ] **Step 4: Checklist Play cho user:** không relic → Boom trừ Power, chết khi ≤ 0 như cũ; có Boom Master → text `+d`, nổ trúng player (đang Idle **và** đang di chuyển) → Power tăng, không chết, movement tiếp tục; ngoài vùng nổ → không đổi.
- [ ] **Step 5: Báo file.**

---

### Task 8: Charged relic — targeting Power Sacrifice / Last Resort

**Files:**
- Create: `Manager/RelicTargetingController.cs`, `UI/Relic/RelicTargetingView.cs`
- Modify: `Gameplay/Entity/EnemyEntity.cs`, `Manager/RelicManager.cs`, `Gameplay/Player/PlayerController.cs`, `Manager/UIManager.cs`

**Interfaces:**
- Consumes: `IRelicChargedAction`, `ChargedOutcome`, `RelicRunState.FindPendingCharged()`, `RelicManager.PreviewKillReward`, `RelicManager.UseKillSource`, `RelicManager.RunIdleQueue`, `RelicActivatedEvent`.
- Produces:
  - `EnemyEntity.SetRuntimePower(int power)` — `_power = Mathf.Max(1, power)`, `UpdateCurrentPowerText()`, `RefreshPowerTextVisual()`, `OccupiedNode?.RefreshPowerDisplay()`.
  - `RelicTargetingController : MonoBehaviour` (cùng GO `RelicManager`; `RelicManager` có `[SerializeField] RelicTargetingController targeting` + property `Targeting`):
    - `bool IsActive`
    - `void Begin(IRelicChargedAction action, RelicDataSO data, bool allowCancelWhenNoTarget)`
    - `bool TryBeginMandatory()` — `Run.FindPendingCharged()` != null && `HasAnyValidTarget()` → `Begin(..., false)`, trả true
    - `bool OnHover(MapNode node)`, `void OnHoverEnd()`, `void OnTap(MapNode node)`, `void Cancel()` (giữ charge), `void ForceEnd()` (Restart/Home/LevelFailed — giữ charge)
    - `bool TryGetValidTarget(MapNode node, out EnemyEntity enemy)` — quyết định P3; `bool HasAnyValidTarget()`
  - `RelicTargetingView : MonoBehaviour` (ns `HeroTower.UI`): `Show(RelicDataSO relic, bool showCancel, Action onCancel)`, `Hide()`; field `root`, `Image icon`, `TMP_Text hintText`, `Button cancelButton`. `UIManager.RelicTargetingView` (field serialize, null-safe).

- [ ] **Step 1: `EnemyEntity.SetRuntimePower`** theo Interfaces.

- [ ] **Step 2: `RelicTargetingController`.**
  - `Begin`: `IsActive = true`; `player.SetInputEnabled(true)`; `InGameUI.PauseCountdown()`, `SetBoosterBarInteractable(false)`; view `Show(data, showCancel: allowCancelWhenNoTarget && !HasAnyValidTarget(), Cancel)`. Có target → bắt buộc, không Cancel (D10).
  - `OnHover/OnTap`: chỉ khi `IsActive` và player Idle; target hợp lệ → hover dùng `NodeEffectController` qua luồng `BeginHover` sẵn có của player (trả `true`); tap hợp lệ → `ExecuteAsync(node, enemy).Forget()`.
  - `ExecuteAsync` (thứ tự Preview → SetPower → OnDefeated, spec §5.1):
    1. `player.SetInputEnabled(false)`, ẩn view.
    2. `var o = action.Resolve(P, enemy.Power)`; `player.SetPower(Mathf.Max(1, P − o.PlayerCost), false, false)` (P1); `action.ConsumeCharge()`; raise `RelicActivatedEvent { Relic = data }`.
    3. `o.KillsTarget` (P2, khuôn `BoosterManager.ExecuteDivineSwordAsync`): ghi lại thông tin defeat (`isBoss`, entityId, nodeId, power) → `int reward = RelicManager.Instance.PreviewKillReward(enemy, enemy.Power, KillSource.LastResort)` → `await UniTask.WhenAll(enemy.PlayHitFeedbackAsync(ct), enemy.PlayDieAsync(ct))` → `using (RelicManager.UseKillSource(KillSource.LastResort)) enemy.OnDefeated(raiseEvent: false);` → `await player.MoveToNodeWithoutInteractionAsync(node, ct)` → `player.SetPower(player.CurrentPower + reward)` → raise `BossDefeatedEvent` (boss) / `EnemyDefeatedEvent` → node có `PrincessEntity` → `ResetInteractionCts` + `SaveTheGirlState.Setup(node)` + `ChangeState`, **không** bật input ở finally (như Divine Sword).
       (Thứ tự Preview reward trước `OnDefeated`, `SetPower` sau — giống Divine Sword hiện có: preview đã tính trước commit nên giá trị không lệch.)
       Ngược lại (Sacrifice) → `enemy.SetRuntimePower(o.NewTargetPower)`; `await enemy.PlayHurtAsync(ct)`.
    4. `finally`: `End()` (IsActive false, view Hide, `ResumeCountdown`, booster bar bật lại, nếu player đang `PlayerMovingState` → về Idle, input bật nếu không Dead và không vào SaveTheGirl, `RefreshReachableGroundRings()`), rồi `RelicManager.Instance.RunIdleQueue()` (popup pending do Energy từ kill Last Resort).
  - Token: CTS riêng, huỷ trong `ForceEnd`.
- [ ] **Step 3: `RelicManager`.**
  - `SelectRelic`: sau `ClosePopupIfOpen()` → nếu `runtime is IRelicChargedAction charged` → `targeting?.Begin(charged, data, allowCancelWhenNoTarget: true)`.
  - `RunIdleQueueAsync`: thay `// Task 8` bằng `targeting?.TryBeginMandatory()`; `IsIdleGateOpen` thêm `!(targeting?.IsActive ?? false)`.
  - `BeginRun` / `EndRun` → `targeting?.ForceEnd()`; subscribe `LevelFailedEvent` → `targeting?.ForceEnd()`.
- [ ] **Step 4: `PlayerController`.** Thêm `IsRelicTargetingMode => RelicManager.Instance != null && RelicManager.Instance.Targeting != null && RelicManager.Instance.Targeting.IsActive`; ở **mọi** nhánh đang xét `IsDivineSwordMode` (finger down / tap / up / hover end), thêm nhánh tương ứng gọi `Targeting.OnHover/OnTap/OnHoverEnd` theo đúng khuôn Divine Sword (đặt ngay sau nhánh Divine Sword).
- [ ] **Step 5: Verify** — compile sạch; EditMode 105/105. Checklist Play cho user (sau khi gắn `RelicTargetingController` vào GO RelicManager và `RelicTargetingView` vào InGameUI):
  - Chọn Power Sacrifice khi có enemy kề → targeting bắt buộc, không nút Cancel; chọn enemy → Power player −20%, số enemy giảm 50% (hiển thị cập nhật, màu nền đúng), icon bay.
  - Chọn Last Resort khi không có enemy kề → nút Cancel; Cancel → giữ charge; đi tới Idle cạnh enemy → targeting bắt buộc tự mở.
  - Last Resort: enemy chết, Power = P − 50% + reward (qua pipeline, vd First Blood x2), Energy cộng, Kill Combo đếm; Power 1 → không chết (P1).
  - Last Resort: player đi vào node sau khi enemy chết; Boss ở level Boss → thắng level; node có Princess → cứu Princess. Power Sacrifice lên Boss → Boss giảm 50%. Bomber → player vào node, bom nổ bình thường.
  - Restart/Home giữa targeting → không kẹt input; Restart xoá charge (BeginRun).
- [ ] **Step 6: Báo file.**

---

### Task 9: UI hoàn thiện + asset 10 relic + regression

**Files:**
- Modify: `UI/Relic/RelicIconFlyView.cs`, `Data/Configs/Relic/RelicDatabase.asset`
- Create (asset): `Data/Configs/Relic/{PowerGrowth,PowerMaster,ForbiddenPower,PowerSacrifice,FirstBlood,RiskRebound,BoomMaster,LastResort,WeaponUpgrade,LuckyStep}.asset`

**Interfaces:**
- Consumes: `RelicActivatedEvent` (Task 5), 10 SO class (Task 2–4).

- [ ] **Step 1: `RelicIconFlyView`** subscribe thêm `RelicActivatedEvent` → cùng handler bay icon như `RelicAcquiredEvent` (D18).
- [ ] **Step 2: Tạo 10 asset** (Unity MCP `manage_scriptable_object`), field:

| Asset | relicId | requiredMechanic | category |
|---|---|---|---|
| PowerGrowth | `power_growth` | Enemy | PowerGrowth |
| PowerMaster | `power_master` | Enemy | PowerGrowth |
| ForbiddenPower | `forbidden_power` | None | Risk |
| PowerSacrifice | `power_sacrifice` | Enemy | Risk |
| FirstBlood | `first_blood` | Enemy | KillCombo |
| RiskRebound | `risk_rebound` | NegativeItem | Risk |
| BoomMaster | `boom_master` | Bomb | ItemMapInteraction |
| LastResort | `last_resort` | Enemy | Risk |
| WeaponUpgrade | `weapon_upgrade` | Weapon | ItemMapInteraction |
| LuckyStep | `lucky_step` | None | ItemMapInteraction |

  `displayName` = tên relic; `description` = câu ngắn theo cột Logic spec §4.4 (Forbidden/Sacrifice/Last Resort có `{X}`); icon để trống — user gán icon + chỉnh text. Thêm cả 10 vào list `RelicDatabase.asset` (tổng 14).
- [ ] **Step 3: Verify** — EditMode toàn bộ: 105/105; `RelicSelectionTests` vẫn pass với database 14 relic.
- [ ] **Step 4: Checklist Play tổng cho user** (spec §13.2): Revive khi đang có charge / Forbidden đang đếm (counter về 5, không đếm `ResolveCurrentNode` sau revive); bấm lại Teleport đã đếm không giảm countdown; Debt trừ đúng lúc về Idle sau node thứ 5; Power Master / First Blood / Weapon Upgrade reset khi sang phase 2 (level Multi-Phase test); Relic Book hiện 14 slot; Ambush trong rương không tiêu First Blood/Power Growth/Lucky Step.
- [ ] **Step 5: Báo file** (+ nhắc: gán icon/text 10 asset, gắn `RelicDebtCountdownView`, `RelicTargetingController`, `RelicTargetingView`).
