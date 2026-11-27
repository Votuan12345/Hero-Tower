# Đòn cung bắn liên thanh — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** `bow_attacks_3` bắn 4 loạt × N mũi vào địch (mỗi mũi 1 hit) + 1 mũi cuối riêng (prefab/VFX/feel riêng, là hit kết liễu), số hit đếm từ event Spine.

**Architecture:** Config mũi cuối + VFX lúc thả nằm trên `WeaponAttackStep`. `BowShotPlanner` (C# thuần) quyết định đếm hit và mũi nào là cuối; `PlayerSpineAnimator` đếm `arrow_release` trong step và chọn shots; `PlayerController` nối hit/VFX; `PlayerWeaponVFXController` bật VFX lúc thả.

**Tech Stack:** Unity 6000.0.73f1, Spine-Unity 4.2, UniTask, Odin, NUnit EditMode (Assembly-CSharp-Editor, không asmdef).

**Spec:** `docs/superpowers/specs/2026-11-10-bow-burst-attack-design.md`

## Global Constraints
- Không `git add` / `git commit` (user tự commit) — bỏ mọi bước commit.
- Gameplay không biết UI; comment tối thiểu; sửa đúng chỗ, không refactor ngoài phạm vi.
- Giữ nguyên hành vi: kiếm, tay không, `bow_attacks_1`, enemy bắn cung, step cung hit-theo-delay.
- Event name: `"arrow_release"` (đếm), `"arrow_appear"`, `"arrow_disappear"`.
- Data sửa qua Unity CLI `eval_file` (không sửa tay YAML); Editor nền dễ timeout → nhờ user focus Unity.
- Test chạy: `bash .superpowers/sdd/2026-11-06-graph-to-map-step1/ut.sh <filter>` (chạy nền, có thể > 10 phút).

## Review Focus
1. Step có `hasFinalShot` nhưng anim chỉ có 1 `arrow_release` → lần thả duy nhất là mũi cuối; đếm = signals(final). → Task 1 `CountStepHitSignals_SingleReleaseWithFinal_CountsFinalOnly`.
2. Anim không có event (`releaseCount` 0, anim thiếu) → đếm 0 cho step projectile, không chia âm. → Task 1 `CountStepHitSignals_ZeroRelease_ReturnsZero`.
3. `finalShotHit` null dù `hasFinalShot` → coi như không có final. → Task 1 `ResolveFinal_NullHit_NoFinal`.
4. Step hit-theo-delay (mưa tên cũ) giữ cách đếm theo hitEvents. → Task 1 `CountStepHitSignals_DelayTimedStep_UsesHitEvents`.
5. Bắn liên tiếp 0.17s/lần: VFX lúc thả phải bật lại từ đầu, không bị bỏ qua vì instance đang active. → Task 3 Play test checklist (không unit test được particle).

---

### Task 1: Data mũi cuối + planner đếm hit

**Files:**
- Modify: `Assets/_Game/Scripts/Data/SO/Entity/WeaponDataSO.cs` (class `WeaponAttackStep`, sau nhóm "Bow — Step Override")
- Modify: `Assets/_Game/Scripts/Gameplay/Player/BowShotPlanner.cs`
- Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/Combat/BowShotPlannerTests.cs` (mới)

**Interfaces:**
- Produces (WeaponAttackStep, header `"Bow — Final Shot"`):
  `public bool hasFinalShot;` `public AttackHitEvent finalShotHit = new();` `public ArrowProjectile finalShotArrowPrefab;`
  `public List<WeaponAttackVFXEvent> releaseVfxEvents = new();` `public List<WeaponAttackVFXEvent> finalReleaseVfxEvents = new();`
  `public bool HasFinalShot => hasFinalShot && finalShotHit != null;`
- Produces (BowStepShotPlan thêm field, ctor thêm tham số cuối):
  `int ReleaseCount`, `AttackHitEvent FinalHitEvent` (null nếu không final), `IReadOnlyList<ArrowShotTarget> FinalShots`, `ArrowProjectile FinalFlyArrowPrefab`, `bool IsFinalRelease(int releaseIndex)` = `FinalHitEvent != null && releaseIndex == ReleaseCount - 1`.
- Produces (BowShotPlanner):
  `BuildStepPlans(weaponData, sequence, variant, targetPositions, nodePosition, Func<string,int> countReleases)` — `countReleases(step.animationName)`; null func → 1.
  `public static int CountStepHitSignals(WeaponAttackStep step, WeaponAttackSequence sequence, int releaseCount)`.
  `FinalFlyArrowPrefab` = `finalShotArrowPrefab` ?? prefab của step.

- [ ] **Step 1: Viết test fail** (`BowShotPlannerTests`, tạo step bằng `new WeaponAttackStep`, sequence `usesProjectileFlightTiming = true`)
  - `CountStepHitSignals_BurstWithFinal`: hitEvents[0] ConvergingVolley `multiShotCount` 3, `hasFinalShot` true, final Single, releaseCount 5 → `13`.
  - `CountStepHitSignals_NoFinal`: hit Single, releaseCount 1 → `1`; ConvergingVolley 3, releaseCount 4 → `12`.
  - `CountStepHitSignals_SingleReleaseWithFinal_CountsFinalOnly`: releaseCount 1, final Single → `1`.
  - `CountStepHitSignals_ZeroRelease_ReturnsZero` → `0`.
  - `CountStepHitSignals_DelayTimedStep_UsesHitEvents`: step `overrideProjectileFlightTiming` true / `projectileFlightTiming` false, 5 hitEvents Single (`playTargetHurt` true), releaseCount 8 → `5`.
  - `ResolveFinal_NullHit_NoFinal`: `hasFinalShot` true, `finalShotHit = null` → `BuildStepPlans(... , _ => 5)[0].FinalHitEvent == null` và `IsFinalRelease(4) == false`.
  - `BuildStepPlans_FinalPlan`: releaseCount 5 → `ReleaseCount == 5`, `IsFinalRelease(4)` true, `IsFinalRelease(3)` false, `FinalShots.Count == 1`.
- [ ] **Step 2: Chạy** `ut.sh BowShotPlannerTests` → FAIL compile (chưa có API).
- [ ] **Step 3: Implement** field + plan + `CountStepHitSignals`. Projectile step: `normal = HasFinalShot ? max(0, releaseCount-1) : releaseCount`; tổng `normal × CountHitSignals(FindStepHitEvent(step)) + (HasFinalShot && releaseCount>0 ? CountHitSignals(finalShotHit) : 0)`; không có hit event hurt → 0. Delay step: đếm `hitEvents` có `playTargetHurt` (giống `PlayerController.CountUpcomingAttackHitEvents` hiện tại, mỗi cái × `CountHitSignals`). `FinalShots` dùng `BuildTargets(finalShotHit, ...)`.
- [ ] **Step 4: Chạy** `ut.sh BowShotPlannerTests` → PASS.

### Task 2: Animator đếm event + chọn mũi cuối

**Files:**
- Modify: `Assets/_Game/Scripts/Gameplay/Player/PlayerSpineAnimator.cs` (`PlayBowAttackAsync`, thêm `CountAnimationEvents`)

**Interfaces:**
- Consumes: `BowStepShotPlan.IsFinalRelease`, `FinalShots`, `FinalFlyArrowPrefab` (Task 1).
- Produces:
  `public int CountAnimationEvents(string animName, string eventName)` — đọc `skeletonAnimation.Skeleton.Data.FindAnimation(animName)`, duyệt timeline `Spine.EventTimeline` đếm `Events[i].Data.Name == eventName`; không có anim/skeleton → 0.
  `PlayBowAttackAsync(..., Action<int, bool, float, CancellationToken> onArrowReleased, Action<WeaponAttackStep, bool, CancellationToken> onRelease)` — `onArrowReleased(stepIndex, isFinal, duration, ct)`; `onRelease(step, isFinal, ct)` gọi 1 lần mỗi `arrow_release` (trước khi bắn).
- [ ] **Step 1:** Trong `PlayBowAttackAsync`: biến `releaseIndex` reset ở `OnStepStartedWithIndex`; ở `arrow_release`: `isFinal = plan.IsFinalRelease(releaseIndex++)`; shots/pool lấy theo `isFinal ? FinalShots/FinalFlyArrowPrefab : Shots/FlyArrowPrefab`; `parallelVolley` theo hit event tương ứng; gọi `onRelease` rồi bắn. Lưu step hiện tại để truyền vào `onRelease`.
- [ ] **Step 2:** Biên dịch qua `ut.sh BowShotPlannerTests` → compile OK, PASS (PlayerController chưa sửa sẽ lỗi compile → làm Task 3 ngay trước khi chạy nếu cần; chạy chung sau Task 3).

### Task 3: Nối PlayerController + VFX lúc thả

**Files:**
- Modify: `Assets/_Game/Scripts/Gameplay/Player/PlayerController.cs` (`ResolveBowAttackAsync`, `CountUpcomingAttackHitEvents`)
- Modify: `Assets/_Game/Scripts/Gameplay/Player/PlayerWeaponVFXController.cs`

**Interfaces:**
- Consumes: Task 1 (`CountStepHitSignals`, `BuildStepPlans(..., countReleases)`, `FinalHitEvent`), Task 2 (`CountAnimationEvents`, callbacks mới).
- Produces: `PlayerWeaponVFXController.PlayReleaseVFX(WeaponAttackStep step, bool isFinal, CancellationToken ct)`.
- [ ] **Step 1:** `PlayerWeaponVFXController`: `SpawnSequenceVFX` spawn thêm `step.releaseVfxEvents`, `step.finalReleaseVfxEvents`; `PlayReleaseVFX` → `PlayVFXEvents(isFinal ? final : release, ct)` (đã tắt-rồi-bật instance nên bắn liên tiếp restart được); `DisableStepEndVFX` xử lý thêm 2 list.
- [ ] **Step 2:** `PlayerController`: `countReleases = name => spineAnimator.CountAnimationEvents(name, "arrow_release")` truyền vào `BuildStepPlans`; `OnArrowReleased(stepIndex, isFinal, duration, token)` dùng `isFinal ? plan.FinalHitEvent : plan.HitEvent`; `onRelease` → `_weaponVFXController.PlayReleaseVFX`. `CountUpcomingAttackHitEvents`: Bow → cộng `BowShotPlanner.CountStepHitSignals(step, sequence, CountAnimationEvents(step.animationName, "arrow_release"))`; vũ khí khác giữ nguyên vòng lặp cũ.
- [ ] **Step 3:** Chạy toàn bộ EditMode `ut.sh` → compile OK, tất cả PASS.

### Task 4: Data Weapon_Bow_1/2/3 cho bow_attacks_3

**Files:**
- Modify qua CLI: `Assets/_Game/Data/Configs/Items/Weapon_Data/Weapon_Bow_{1,2,3}.asset` (step `bow_attacks_3` ở attackA và attackC)
- Script tạm: scratchpad `burst_data.cs`

- [ ] **Step 1:** Script `eval_file` (tên đầy đủ, không `using`) cho mỗi step `bow_attacks_3`:
  `disableAim` false, `fixedAim` false, `overrideProjectileFlightTiming` false, `motion.enabled` false, `worldTargetVfxEvents` clear;
  `hitEvents` = 1 phần tử: copy hit đầu cũ (giữ `hitVfxPrefab`, deathLaunch), `shotMode` ConvergingVolley, `multiShotCount` 3, `delay` 0, `feelType` = loại không hit stop (xem `CombatFeelSequenceType`/feel DB, chọn type có `hitStopDuration` 0 — nếu không có, hỏi user);
  vfxEvents: chuyển muzzle (vfx không attachToBowAnchor, delay > 0.7) sang `releaseVfxEvents` với `delay` 0; giữ VFX tụ lực;
  `hasFinalShot` true, `finalShotHit` = copy hit cũ với `shotMode` Single, `feelType` Combo (Finisher tự áp do isKillingHit), giữ deathLaunch; `finalShotArrowPrefab` null (user gắn); `finalReleaseVfxEvents` = bản sao muzzle, scale ×1.5 (user thay).
  Log trước/sau, `SaveAssets`.
- [ ] **Step 2:** `git diff --stat` 3 file; đọc lại log. Chạy `ut.sh` toàn bộ → PASS.

### Task 5: Báo cáo
- [ ] Danh sách file mới/sửa; ghi chú cho user: gắn prefab mũi tên to, VFX bắn/trúng mũi cuối; Play test checklist (spec §Kiểm tra + Review Focus 5); cập nhật memory `hero-spine-timing.md`.
