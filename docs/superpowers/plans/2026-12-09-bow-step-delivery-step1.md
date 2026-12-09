# Bow Step Delivery — Bước 1 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: superpowers:executing-plans. Steps dùng checkbox (`- [ ]`).

**Goal:** Mỗi step bow có `delivery` (Arrow / CastProjectile / WorldTarget). Cầu tím của sách Shadow bắn như đạn thật: hit lúc chạm, mỗi quái 1 cầu.

**Architecture:**
- Enum trên `WeaponAttackStep` thay 3 cờ cũ (chuyển data bằng script trước khi xoá).
- `BowShotPlanner` (thuần) quyết định nhánh hit + số lần nhả.
- `PlayerSpineAnimator` tách xử lý nhả thành hàm, gọi được từ event Spine hoặc hẹn giờ.

**Tech Stack:** Unity, C#, UniTask, Odin, NUnit EditMode.

**Spec:** `docs/superpowers/specs/2026-12-09-shadow-book-ranged-delivery-design.md` (Bước 1)

## Global Constraints
- Không `git add` / `commit` (user tự commit).
- Không comment thừa; chỉ comment hợp đồng ngầm.
- Cung hiện có giữ nguyên hành vi (`delivery` mặc định `Arrow`).
- Không chạy lại `shadow_build.cs`, `shadow_scythe_a_build.cs` (ghi đè số user chỉnh tay).
- Chạy test CLI có thể lưu `Main.unity`: kiểm tra scene dirty / hỏi user trước.

## Review Focus
- Step CastProjectile nhưng thiếu `flyArrowPrefab` → không đạn: hit vẫn phải tới (không treo đòn, quái vẫn chết).
- Huỷ đòn (ct cancel) trước `releaseDelay` → không bắn, không exception rò.
- `releaseDelay` > độ dài anim step → vẫn bắn đúng 1 lần, đếm hit khớp.
- Quái đứng sát (point blank) → hit ngay lúc nhả.
- Step CastProjectile mà anim lại có `arrow_release` → chỉ bắn 1 lần (bỏ qua event Spine).

---

### Task 1: Enum `delivery` + chuyển data + xoá cờ cũ
**Files:**
- Modify: `Assets/_Game/Scripts/Data/SO/Entity/WeaponDataSO.cs`
- Create: `docs/superpowers/scripts/bow_delivery_migrate.cs`

- [ ] Thêm `public enum BowStepDelivery { Arrow, CastProjectile, WorldTarget }`.
- [ ] `WeaponAttackStep.delivery` (mặc định Arrow), `releaseDelay` (`ShowIf` CastProjectile, Min 0).
- [ ] Ẩn tạm 3 cờ cũ (`HideInInspector`).
- [ ] Script: mọi `WeaponDataSO` → sequence cờ false (hoặc step override false) → step `WorldTarget`; còn lại `Arrow`. Log + `SaveAssets`. Chạy, đối chiếu log: chỉ Book (A, B, C, Chest, Trap) + Cloud Simian (A, B, C, Trap).
- [ ] Xoá 3 cờ cũ. Sửa `ResolveUsesProjectileFlightTiming(step)` = `delivery != WorldTarget`, bỏ tham số sequence ở planner/pipeline.

### Task 2: BowShotPlanner — số lần nhả cho CastProjectile (TDD)
**Files:**
- Modify: `Gameplay/Player/BowShotPlanner.cs`, `Gameplay/Player/PlayerAttackPipeline.cs`
- Test: `ToolEditor/Editor/Tests/Combat/BowShotPlannerTests.cs`, `PlayerAttackPipelineTests.cs`

**Produces:**
- `BowShotPlanner.ResolveReleaseCount(WeaponAttackStep step, int animReleaseEvents) -> int`: CastProjectile → 1, còn lại → `animReleaseEvents`.
- `CountStepHitSignals(WeaponAttackStep step, int animReleaseEvents)`.
- `BowStepShotPlan.Delivery`, `BowStepShotPlan.ReleaseDelay`.

Tests:
- `CastProjectile_ReleaseCountIsOne_EvenWithoutAnimEvents`: step CastProjectile, anim 0 event → `CountStepHitSignals` = 1, `plan.ReleaseCount` = 1, `plan.UsesProjectileFlightTiming` = true.
- `CastProjectile_IgnoresAnimReleaseEvents`: anim 3 event → vẫn 1.
- `WorldTarget_UsesHitEvents` (thay test override cũ): 5 hit → 5.
- `Arrow_IsDefault`: `new WeaponAttackStep().delivery == Arrow`.
- `PlayerAttackPipelineTests`: helper `Sequence(params steps)`, test bow dùng mặc định Arrow.

### Task 3: PlayerSpineAnimator — nhả ảo
**Files:** Modify `Gameplay/Player/PlayerSpineAnimator.cs`
- [ ] Tách khối `arrow_release` thành `HandleRelease(...)` (closure trong `PlayBowAttackAsync`).
- [ ] Event Spine `arrow_release` bỏ qua step CastProjectile.
- [ ] `OnStepStartedWithIndex`: plan CastProjectile → `UniTask.Delay(releaseDelay, ct)` (scaled time, giống hit delay) rồi `HandleRelease`. Huỷ ct → nuốt `OperationCanceledException`.
- [ ] CastProjectile:
  - đặt `moveArrow` tại `arrowLaunchPoint` (fallback idle arrow);
  - không yêu cầu idle arrow hiện;
  - `flyToRealTarget` = true.
- [ ] Không có pool / prefab → vẫn gọi `onArrowReleased(0)` để hit tới (Review Focus 1).

### Task 4: Data Shadow + prefab đạn
**Files:**
- Create: `ShadowPrince/Vfx/Shadow_OrbProjectile.prefab`, `docs/superpowers/scripts/shadow_orb_projectile_setup.cs` (chạy lại an toàn)
- Modify: `Weapon_Book_Shadow.asset`, `Hero_ShadowPrince.prefab`, `shadow_scythe_boss_combo.cs`, header các script cũ.
- [ ] Prefab:
  - copy `Shadow_OrbBolt` + `ArrowProjectile` (`arcHeight` 0, `flySpeed` sao cho quãng thường ≈ 0.35s);
  - tắt `autoDestroy` / hành vi tự huỷ (pool quản lý).
- [ ] Step `attack2.1` ở B, C, Chest:
  - CastProjectile, `releaseDelay` 0.45, `flyArrowPrefabOverride`;
  - hit[0] GroupPerEnemy;
  - xoá world event OrbBolt.
- [ ] `arrowLaunchPoint` của Shadow bám bone `vfx_book1`.
- [ ] Test `ShadowPrinceWeaponDataTests.Book_OrbStepsAreCastProjectile`.

### Task 5: Kiểm tra
- [ ] Recompile, console sạch.
- [ ] EditMode toàn bộ: baseline 5 fail (`TerrainBlockPlanner`×3, `TerrainWriter`×2).
- [ ] Báo file + checklist Play test.
