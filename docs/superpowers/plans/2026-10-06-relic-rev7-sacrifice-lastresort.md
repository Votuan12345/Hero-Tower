# Relic Rev 7 — Power Sacrifice tự động, Last Resort kiếm đỏ, feedback trừ Power — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Đổi Power Sacrifice thành hiệu ứng tự động theo vùng, Last Resort thành kiếm đỏ dùng lại luồng booster Divine Sword, thêm feedback trừ Power cho relic, hàng đợi Idle có khoá; gỡ hệ targeting relic cũ.

**Architecture:** Công thức vẫn nằm trong runtime thuần (test EditMode). `RelicManager` điều phối trình tự (khoá input, feedback, hàng đợi Idle). `BoosterManager` có thêm "chế độ kiếm relic" — dùng chung hover/tap/execute của Divine Sword, chỉ khác object kiếm (đỏ), `KillSource` và bước mở đầu (hạt + fade). `RelicPowerFeedback` là component hiển thị VFX + chữ `−số`.

**Tech Stack:** Unity (URP 17), C#, UniTask, DOTween, Odin, TextMeshPro, `EventBus<T>`, Unity Test Framework (EditMode).

**Spec:** `docs/superpowers/specs/2026-10-01-relic-system-design.md` **Rev 7** — D10, D26–D30, §4.3, §4.4 (dòng 05, 12), §6.4, §6.6, §6.7.

## Global Constraints

- Power Sacrifice: player `−Round(P × 20%)`, Power ≥ 1, **luôn trừ** kể cả khi không có enemy; enemy `max(1, Round(Power × 50%))` trên mọi node `MapReachability.Build(player.CurrentNode, MapController.Current)` (bỏ node hiện tại, chỉ `IsInteractable`), gồm Boss.
- Last Resort: cost `Round(P × 50%)`, Power ≥ 1; kiếm đỏ fade 0 → 1 trong **1s** song song với hạt bay từ số Power của player tới kiếm; charge không hoàn khi bị huỷ.
- Target kiếm (booster + relic): node kề + đường đi hợp lệ + `EnemyEntity` active **mọi loại** (Enemy, RangeEnemy, Bomber, Boss).
- Feedback `−số` chỉ cho relic; amount = Power thực bị trừ sau clamp; 0 → không hiện.
- Hàng đợi Idle: Debt → Popup → Last Resort, chỉ 1 lượt chạy (khoá).
- Không đổi behaviour booster Divine Sword ngoài việc nhận thêm Range Enemy.
- Sửa bằng Edit tool, giữ line ending của file; `BombHazard.cs` không đụng.
- **Git: không commit.** Bước cuối mỗi task = "Báo file" (kèm `.meta`). Test: Unity MCP `run_tests` EditMode (hiện 105 pass). Play mode = checklist cho user.

## Review Focus

1. **Player chết (bom nổ) trong lúc chọn target kiếm đỏ** — mong kiếm ẩn, không kẹt input, revive chơi tiếp bình thường. Thủ công Task 4 Step 6.
2. **Kill Last Resort làm đầy Energy** — mong popup chọn relic chỉ mở **sau** khi kiếm đỏ xong và player về Idle, không chồng lên. Thủ công Task 4 Step 6.
3. **Power Sacrifice khi Power = 1** — mong không hiện `−0`, Power vẫn 1. Test `PowerSacrifice_Apply_Cost(1, 0)` ở Task 1.
4. **Bấm booster (God Blessing/Kiếm) trong lúc kiếm đỏ đang intro hoặc chờ target** — mong bị bỏ qua. Thủ công Task 3 Step 5.
5. **Last Resort giết Boss = goal của phase (Multi-Phase)** — mong luồng kiếm kết thúc gọn rồi mới tới reveal cửa thoát phase. Thủ công Task 4 Step 6.

---

## File Structure

| File | Thay đổi |
|---|---|
| `Gameplay/Relic/RelicInterfaces.cs` | + `IRelicEnemyPowerEffect` |
| `Gameplay/Relic/Effects/PowerSacrificeRelicSO.cs` | Bỏ charged → `IRelicInstantEffect` + `IRelicEnemyPowerEffect` |
| `Manager/RelicPowerFeedback.cs` (mới) | VFX debuff + `−số` cho player/enemy |
| `Gameplay/Player/PlayerController.cs` | + `PowerDisplayAnchor`, + `PlayPowerTransferAsync`; gỡ nhánh input relic targeting |
| `Gameplay/Player/PlayerPowerOrbVFXController.cs` | + `PlayTransferAsync` (bay tới vị trí cho trước) |
| `Core/Bootstrap/DivineSwordTargeting.cs` | + `SwordWorldPosition`, `SetSwordAlpha`, `FadeInAsync` |
| `Manager/BoosterManager.cs` | Range Enemy fix; chế độ kiếm relic (`RunRelicSwordAsync`, `CancelRelicSword`) |
| `Manager/RelicManager.cs` | Gỡ targeting; hàng đợi Idle có khoá; trình tự Sacrifice / Debt / Last Resort |
| `Manager/UIManager.cs` | Gỡ `relicTargetingView` |
| Xoá | `Manager/RelicTargetingController.cs`, `UI/Relic/RelicTargetingView.cs` (+ `.meta`) |
| `Scenes/Main.unity` | Gỡ component `RelicTargetingController`, thêm `RelicPowerFeedback` trên GO RelicManager |
| Test | `ToolEditor/Editor/Tests/Relic/RiskRelicTests.cs` |

---

### Task 1: Power Sacrifice thuần (instant + enemy power effect)

**Files:**
- Modify: `Gameplay/Relic/RelicInterfaces.cs`, `Gameplay/Relic/Effects/PowerSacrificeRelicSO.cs`
- Test: `ToolEditor/Editor/Tests/Relic/RiskRelicTests.cs`

**Interfaces:**
- Produces: `interface IRelicEnemyPowerEffect { int ModifyEnemyPower(int power); }`; `PowerSacrificeRelic : RelicRuntime, IRelicInstantEffect, IRelicEnemyPowerEffect` — `Apply(ctx)` trả `new RelicPowerChange(-Round(P × costPercent/100))` (chưa clamp, caller clamp ≥ 1); `ModifyEnemyPower(p) = max(1, Round(p × targetPowerPercent/100))`. **Không** còn `IRelicChargedAction`. SO fields giữ nguyên (`costPercent = 20`, `targetPowerPercent = 50`), `FormatDescription` giữ nguyên.

- [ ] **Step 1: Write the failing test** — trong `RiskRelicTests.cs` thay test `PowerSacrifice_CostAndHalvedTarget` bằng:

```csharp
[TestCase(100, -20)] [TestCase(1, 0)] [TestCase(237, -47)]
public void PowerSacrifice_Apply_Cost(int p, int delta)
{
    var r = (IRelicInstantEffect)So<PowerSacrificeRelicSO>().CreateRuntime();
    Assert.AreEqual(delta, r.Apply(new RelicActionContext(p)).Delta);
}

[TestCase(31, 16)] [TestCase(1, 1)] [TestCase(9, 5)]
public void PowerSacrifice_EnemyPower_HalvedMinOne(int before, int after) =>
    Assert.AreEqual(after, ((IRelicEnemyPowerEffect)So<PowerSacrificeRelicSO>().CreateRuntime()).ModifyEnemyPower(before));

[Test]
public void PowerSacrifice_IsNotCharged()
{
    var s = new RelicRunState(10, 5);
    var r = So<PowerSacrificeRelicSO>().CreateRuntime();
    s.TryAdd(r);
    Assert.IsNotInstanceOf<IRelicChargedAction>(r);
    Assert.IsNull(s.FindPendingCharged());
}
```

- [ ] **Step 2: Run** — EditMode. Expected: compile error (`IRelicEnemyPowerEffect` chưa có).
- [ ] **Step 3: Implement** theo Interfaces.
- [ ] **Step 4: Run** — Expected: tổng **109/109** pass (105 − 3 cũ + 7 mới).
- [ ] **Step 5: Báo file.** Ghi chú: giữa Task 1 và Task 4, `RelicManager` vẫn compile (chỉ dùng interface chung); Sacrifice tạm chạy nhánh instant cũ (trừ Power ngay, chưa giảm enemy) cho tới Task 4.

---

### Task 2: `RelicPowerFeedback` + anchor Power của player

**Files:**
- Create: `Manager/RelicPowerFeedback.cs`
- Modify: `Gameplay/Player/PlayerController.cs`

**Interfaces:**
- Produces:
  - `PlayerController.Transform PowerDisplayAnchor` (`powerDisplay != null ? powerDisplay.transform : transform`).
  - `RelicPowerFeedback : MonoBehaviour` (global ns, cùng GO `RelicManager`):
    - `[SerializeField] GameObject debuffVfxPrefab` (optional), `[SerializeField] DamagePopupView popupPrefab`, `[SerializeField] float effectDuration = 0.6f`, `[SerializeField] Vector3 enemyPopupOffset = (0, 0.5, 0)`.
    - `UniTask PlayPlayerLossAsync(int amount, CancellationToken ct)` — amount ≤ 0 → return; spawn VFX tại player (parent = player, tự huỷ/disable sau `effectDuration`); `player.ShowDamagePopup(amount)`; `await UniTask.Delay(effectDuration)`.
    - `UniTask PlayEnemyLossAsync(EnemyEntity enemy, int amount, CancellationToken ct)` — VFX tại enemy; popup từ pool `ObjectPool<DamagePopupView>` tại `enemy.transform.position + Vector3.up * enemy.GetDisplayHeight() + enemyPopupOffset`; await `effectDuration`.
  - VFX: `Instantiate` + `Destroy(go, effectDuration + 0.5f)` (không cần pool — dùng hiếm).

- [ ] **Step 1: Implement** theo Interfaces (khuôn `PlayerDamagePopupController`).
- [ ] **Step 2: Verify** — compile sạch (reflection: `RelicPowerFeedback.PlayEnemyLossAsync`, `PlayerController.PowerDisplayAnchor`); EditMode 109/109.
- [ ] **Step 3: Báo file.**

---

### Task 3: BoosterManager — Range Enemy + chế độ kiếm relic

**Files:**
- Modify: `Manager/BoosterManager.cs`, `Core/Bootstrap/DivineSwordTargeting.cs`, `Gameplay/Player/PlayerPowerOrbVFXController.cs`, `Gameplay/Player/PlayerController.cs`

**Interfaces:**
- Consumes: `KillSource.LastResort`, `PlayerController.PowerDisplayAnchor` (Task 2).
- Produces:
  - `DivineSwordTargeting`: `Vector3 SwordWorldPosition`, `void SetSwordAlpha(float alpha)`, `UniTask FadeInAsync(float duration, CancellationToken ct)` (DOFade `swordSpriteRenderer` 0 → 1).
  - `PlayerPowerOrbVFXController.UniTask PlayTransferAsync(Vector3 from, Vector3 to, int orbCount, CancellationToken ct)` — cùng rise/hold/fly như `PlayOrbAsync` nhưng đích là `to` (không cộng `targetOffsetY`). Tách `PlayOrbAsync` nhận `Vector3 targetPosition` thay vì `Transform fallbackTarget` (caller cũ truyền `GetTargetPosition(fallbackTarget)`).
  - `PlayerController.UniTask PlayPowerTransferAsync(Vector3 target, int orbCount, CancellationToken ct)` → `powerOrbVFXController.PlayTransferAsync(PowerDisplayAnchor.position, target, orbCount, ct)`.
  - `BoosterManager`:
    - `[SerializeField] DivineSwordTargeting relicSwordTargeting` (null → fallback `divineSwordTargeting` + LogWarning), `[SerializeField, Min(0f)] float relicSwordFadeDuration = 1f`, `[SerializeField, Min(1)] int relicSwordOrbCount = 3`.
    - `bool IsRelicSwordActive`
    - `UniTask RunRelicSwordAsync(CancellationToken ct)` — hoàn tất khi execute xong hoặc bị huỷ.
    - `void CancelRelicSword()` — chỉ huỷ khi `IsRelicSwordActive`.

- [ ] **Step 1: Range Enemy (D28).** `HasCombatEntities` → `e.EntityType is EntityType.Enemy or EntityType.Boss or EntityType.RangeEnemy`. Kiểm tra `IsValidDivineSwordTargetFrom` / `TryGetDivineSwordNodeInfo` / `GetBestDivineSwordEnemy` không lọc thêm loại (hiện dùng `OfType<EnemyEntity>` → đã gồm Range).
- [ ] **Step 2: Chế độ kiếm dùng chung.** Thêm runtime `_activeSword` (`DivineSwordTargeting`), `_swordKillSource` (`KillSource`), `_relicSwordTcs` (`UniTaskCompletionSource`). `ActivateDivineSword` đặt `_activeSword = divineSwordTargeting`, `_swordKillSource = KillSource.DivineSword`, `IsRelicSwordActive = false`. Mọi chỗ đang dùng `divineSwordTargeting` trong hover / hover end / tap / execute / cancel → dùng `_activeSword`. Execute: `PreviewKillReward(..., _swordKillSource)` và `UseKillSource(_swordKillSource)`. `OnDivineSwordTap` chỉ raise `DivineSwordTargetSelectedEvent` khi `!IsRelicSwordActive`. `finally` của execute và `CancelDivineSword`: nếu relic → `IsRelicSwordActive = false`, `_relicSwordTcs?.TrySetResult()`.
- [ ] **Step 3: `RunRelicSwordAsync`.**
  1. `_activeSword = relicSwordTargeting ?? divineSwordTargeting`; `_swordKillSource = KillSource.LastResort`; `IsRelicSwordActive = true`; `IsDivineSwordActive = true`; `_divineSwordData = null`; `_relicSwordTcs = new()`.
  2. `_activeSword.Show(player.transform.position)` → `SetSwordAlpha(0)`.
  3. `await UniTask.WhenAll(player.PlayPowerTransferAsync(_activeSword.SwordWorldPosition, relicSwordOrbCount, ct), _activeSword.FadeInAsync(relicSwordFadeDuration, ct))`.
  4. `player.SetInputEnabled(true)` → `await _relicSwordTcs.Task` (attach `ct`; cancel → `CancelDivineSword()`).
  - `HandleBoosterRequested`: `IsRelicSwordActive` → log + return (Review Focus 4).
  - `CancelRelicSword()` → `if (IsRelicSwordActive) CancelDivineSword();`
- [ ] **Step 4: Verify** — compile sạch; EditMode 109/109.
- [ ] **Step 5: Checklist Play (user):** booster kiếm chọn được Range Enemy; booster kiếm cũ vẫn đúng (Enemy/Boss, tutorial booster, Princess); bấm booster trong lúc kiếm đỏ → không có gì xảy ra (sau Task 4).
- [ ] **Step 6: Báo file** (+ user nhân bản object kiếm trong scene → art/VFX đỏ → gán `BoosterManager.relicSwordTargeting`).

---

### Task 4: RelicManager — hàng đợi Idle, Sacrifice, Debt, Last Resort; gỡ targeting cũ

**Files:**
- Modify: `Manager/RelicManager.cs`, `Gameplay/Player/PlayerController.cs`, `Manager/UIManager.cs`, `Scenes/Main.unity`
- Delete: `Manager/RelicTargetingController.cs`, `UI/Relic/RelicTargetingView.cs` (+ `.meta`)

**Interfaces:**
- Consumes: `IRelicEnemyPowerEffect` (T1), `RelicPowerFeedback` (T2), `BoosterManager.RunRelicSwordAsync / CancelRelicSword / IsRelicSwordActive / HasAvailableDivineSwordTarget()` (T3).
- Produces (`RelicManager`): `[SerializeField] RelicPowerFeedback feedback` (null → `GetComponent`); `bool IsSequenceRunning`; `RunIdleQueue()` giữ public.

- [ ] **Step 1: Gỡ targeting cũ.** Xoá 2 file (+ `.meta`); gỡ `targeting`, `Targeting`, `IsTargeting`, `ForceEndTargeting` khỏi `RelicManager`; gỡ `IsRelicTargetingMode` + 3 nhánh input khỏi `PlayerController`; gỡ `relicTargetingView` khỏi `UIManager`; trên GO RelicManager trong `Main.unity`: remove `RelicTargetingController`, add `RelicPowerFeedback`, save scene.
- [ ] **Step 2: Khoá + gate.** Field `_idleQueueRunning`, `_sequenceRunning`, `_sequenceCts`. `IsIdleGateOpen` thay `!IsTargeting` bằng `!_sequenceRunning` (đã có `!IsDivineSwordActive`). `BeginRun`/`EndRun`: huỷ `_sequenceCts`, `_sequenceRunning = false`, `BoosterManager.Instance?.CancelRelicSword()`. `LevelFailedEvent` → `CancelRelicSword()` (D30, Review Focus 1).
- [ ] **Step 3: Hàng đợi Idle.** `RunIdleQueueAsync`: `if (_idleQueueRunning) return;` → set true / `finally` false → `await Yield` → gate → `await ApplyIdleSettledAsync(ct)` → gate lại → popup (logic cũ, mở thì return) → `TryStartLastResort()`.
  - `ApplyIdleSettledAsync`: `delta = Run.NotifyIdleSettled(P)`; `delta < 0` → `_sequenceRunning = true`, input off, `SetPower(P + delta)`, `await feedback.PlayPlayerLossAsync(-delta, ct)`, input on, `_sequenceRunning = false`; `delta > 0` → `SetPower`; `RaiseDebtChanged()`.
- [ ] **Step 4: Chọn relic.** Trong `SelectRelic` (sau `Run.TryAdd`, mô tả, `OnRelicChosen`, `ClosePopupIfOpen`, các event):
  - `IRelicInstantEffect` có `Delta ≥ 0` → `SetPower` ngay (như cũ).
  - `Delta < 0` **hoặc** `IRelicEnemyPowerEffect` → `RunAcquireLossSequenceAsync(runtime, delta).Forget()`: `_sequenceRunning = true`, input off; `newP = max(1, P + delta)`, `SetPower(newP)`, task `PlayPlayerLossAsync(P − newP)`; với mỗi enemy trong `CollectReachableEnemies()` (MapReachability, Global Constraints): `old = enemy.Power`, `nw = effect.ModifyEnemyPower(old)`, `nw < old` → `enemy.SetRuntimePower(nw)` + task `PlayEnemyLossAsync(enemy, old − nw)`; `await WhenAll`; `finally` input on (nếu không Dead), `RefreshReachableGroundRings()`, `_sequenceRunning = false`, `RunIdleQueue()`.
  - `IRelicChargedAction` → `TryStartLastResort()`.
- [ ] **Step 5: Last Resort.** `bool TryStartLastResort()`: `charged = Run.FindPendingCharged()`; null hoặc `!BoosterManager.Instance.HasAvailableDivineSwordTarget()` → false; ngược lại `RunLastResortAsync(charged, data).Forget()`, true.
  `RunLastResortAsync`: `_sequenceRunning = true`, input off, `InGameUI.SetBoosterBarInteractable(false)`, `PauseCountdown()`; `cost = charged.Resolve(P, 0).PlayerCost`; `newP = max(1, P − cost)`; `SetPower(newP)`; `charged.ConsumeCharge()`; raise `RelicActivatedEvent`; `feedback.PlayPlayerLossAsync(P − newP).Forget()`; `await BoosterManager.Instance.RunRelicSwordAsync(ct)`; `finally`: `_sequenceRunning = false`, booster bar on, `ResumeCountdown()`, `RunIdleQueue()`.
- [ ] **Step 6: Verify** — compile sạch; EditMode 109/109. Checklist Play (user):
  - Power Sacrifice: player `−20%` + chữ; mọi enemy có vòng sáng (gồm Boss) giảm 50% + chữ trên đầu; không enemy → vẫn `−20%`; P = 1 → không hiện `−0`.
  - Last Resort có target: Power trừ + chữ, hạt bay từ số Power tới kiếm đỏ, kiếm fade 1s, rồi chọn target như booster kiếm; enemy chết, player vào node, reward qua relic khác; Range Enemy chọn được.
  - Last Resort không target: giữ lượt; tới node có enemy kề → tự kích hoạt khi Idle.
  - Kill Last Resort đầy Energy → popup mở **sau** khi kiếm xong (RF 2).
  - Forbidden node thứ 5: thấy cộng node trước, về Idle mới `−Debt`.
  - Bom nổ chết lúc chờ target kiếm đỏ → kiếm ẩn, revive bình thường (RF 1). Restart/Home giữa kiếm đỏ → không kẹt.
  - Multi-Phase: Last Resort giết Boss goal → kiếm xong rồi mới reveal cửa (RF 5).
- [ ] **Step 7: Báo file** (+ user: gán `RelicPowerFeedback.popupPrefab` = prefab `DamagePopupView` của player, `debuffVfxPrefab` nếu có).
