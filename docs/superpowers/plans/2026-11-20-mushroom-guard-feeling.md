# Mushroom Guard Feeling Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Nấm nhảy ra chắn giữa hero và quái bắn lén, phồng mũ chờ đạn, đạn đập vào mũ (tia lửa, nảy, BLOCK), xẹp mượt rồi về.

**Architecture:** `PlayerRangeAttackState` gọi thẳng `PetController.BeginGuard/BlockHit/EndGuard`. Toán thuần trong `MushroomGuardMath` (test được), hình ảnh trong class thuần `MushroomGuardVfx` dùng chung controller + preview. VFX prefab dựng bằng script eval_file.

**Tech Stack:** Unity, C#, Spine-Unity 4.2, UniTask, NUnit EditMode, Unity CLI.

**Spec:** `docs/superpowers/specs/2026-11-20-mushroom-guard-feeling-design.md`

## Global Constraints

- Không `git add/commit` (user tự commit). Comment tối thiểu, tiếng Việt khi cần.
- Không đổi luật: chỉ `PlayerRangeAttackState`; nhánh không pet giữ nguyên từng dòng.
- Pet có `BlocksSneakShot` nhưng data không phải `MushroomBuddyPetSO` → hành vi cũ (`BlockPoint` + `Protect` + `ShowBlock`).
- `MatchSorting` chỉ gọi 1 lần / instance; `sortingOrder` trên prefab = độ lệch so với renderer pet.
- VFX: shader `HeroTower/VFX/Particle Blend`, texture `Assets/Epic Toon FX/Textures`, Max Particle Size = 5, material `Materials/Particle/Pet/M_Mushroom_*`.
- Script dựng VFX chỉ ghi đè prefab `Mushroom_*`; không chạy lại script Fox/Slime.

## Review Focus

- Đạn tới khi nấm còn đang nhảy (quái sát / point blank) → snap tới điểm đứng + phồng ngay, không chặn trễ.
- Lượt bị huỷ giữa chừng (Restart, `InteractionToken` cancel) → `EndGuard` trong `finally`, pet hết bận, aura bị huỷ, không kẹt mũ phồng.
- Quái hai phía → đứng phía quái gần nhất; `GuardSide` test.
- `BeginGuard` gọi khi pet không có visual/skeleton → vẫn trả aim hợp lệ, không null ref.
- Thắng/thua (LevelComplete, player chết) trong lúc guard → anim win không bị protect đè (EndGuard chạy trước khi đổi state).

---

### Task 1: MushroomGuardMath + SO fields

**Files:**
- Modify: `Assets/_Game/Scripts/Gameplay/Pet/Talents/MushroomBuddyPetSO.cs`
- Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/Pet/PetMotionMathTests.cs` (thêm test)

**Interfaces:**
- Produces: `public static class MushroomGuardMath { static float GuardSide(float playerX, IReadOnlyList<float> attackerXs, float fallbackSide); static Vector3 GuardSpot(Vector3 player, float side, float distance); }` — side = ±1; rỗng → fallbackSide.
- Produces: fields trên `MushroomBuddyPetSO`: `guardDistance=1.8`, `guardHopHeight=1.2`, `guardHopDuration=0.25`, `capAimOffset=(0.3,1.6)` (x theo hướng side), `hatBone="mushroom_hat"`, `hatOffset`, `landVfx`, `auraVfx`, `impactVfx`, `bounceScale=(1.12,0.88)`, `bounceDuration=0.12`, `bounceKnockback=0.15`, `deflateDuration=0.2`.

- [ ] Test: `GuardSide_SingleRight_ReturnsPlus` (player 0, [3] → 1), `GuardSide_SingleLeft_ReturnsMinus` ([-2] → -1), `GuardSide_BothSides_PicksNearest` ([-4, 2.5] → 1), `GuardSide_Empty_UsesFallback` ([] , fallback -1 → -1), `GuardSpot_OffsetsBySide` (GuardSpot((1,2,0), -1, 1.8) == (-0.8,2,0)).
- [ ] Run EditMode Pet tests → FAIL (chưa có type).
- [ ] Implement trong `MushroomBuddyPetSO.cs` (cùng file, như KnightSlime).
- [ ] Run → PASS.

### Task 2: MushroomGuardVfx (hình ảnh thuần)

**Files:** Modify `MushroomBuddyPetSO.cs`.

**Interfaces:**
- Produces: `public sealed class MushroomGuardVfx { ctor(MushroomBuddyPetSO data, Renderer sortingReference); void Land(Vector3 at); void StartAura(Func<Vector3> hat, CancellationToken ct); void StopAura(); void Impact(Vector3 at, Vector3 bulletFrom); }` — aura bám hàm vị trí mỗi PreLateUpdate như `SlimeSwallowVfx.StartSuck`; Impact xoay theo `Atan2` quanh Z hướng (at − bulletFrom) để tia văng ngược đạn; mọi instance qua `PetVfx.MatchSorting`.
- [ ] Implement; compile sạch (`unity recompile`).

### Task 3: PetController guard

**Files:** Modify `Assets/_Game/Scripts/Gameplay/Pet/PetController.cs`

**Interfaces:**
- Consumes: Task 1, 2.
- Produces: `public Vector3 BeginGuard(IReadOnlyList<Vector3> attackers)` → điểm nhắm; `public void BlockHit(Vector3 from)`; `public void EndGuard()`.
- Hành vi: BeginGuard tính side/spot từ `player.transform.position`, `_busy.Begin()` (giữ generation), FaceTarget, chạy `GuardHopAsync` (PetArc, anim move loop, CTS riêng `_guardCts` link destroy) → land: `Land`, `SetAnimation(protect,false)`, `StartAura(() => GetBonePoint(hatBone, hatOffset))`. BlockHit: nếu đang hop → hủy hop, snap, land ngay; `Impact` tại bone mũ; `PlayFeedback(protectFeedback)`; bounce visual localScale (giữ dấu x) + knockback ngược hướng đạn rồi về trong `bounceDuration`; `ShowPopup(blockText, …, hat)`. EndGuard: cancel `_guardCts`, `StopAura`, `SetAnimation(idle,true).MixDuration = deflateDuration`, `_loopAnim = idle`, hop về `FollowTarget()` rồi `_busy.End`. Data không phải Mushroom: Begin trả `BlockPoint`, BlockHit = hành vi cũ, End no-op. `BeginRun`/`HandleLevelComplete` gọi EndGuard nếu đang guard (không hop, snap).
- [ ] Implement; recompile sạch; run EditMode Pet → PASS.

### Task 4: PlayerRangeAttackState nối guard

**Files:** Modify `Assets/_Game/Scripts/Gameplay/State/Player/PlayerRangeAttackState.cs:56-108`
- [ ] Trước vòng lặp: nếu `pet != null` → `aim = pet.BeginGuard(vị trí attackers còn thức)`; `ground = aim` cho mọi quái. Nhánh pet trong `OnEnemyHitAsync` → `pet.BlockHit(source.transform.position)`. Bọc `WhenAll` trong `try/finally { pet?.EndGuard(); }`. Nhánh không pet giữ nguyên.
- [ ] Recompile; run toàn bộ EditMode → báo số pass/fail thật.

### Task 5: Preview scenario

**Files:** Modify `Assets/_Game/Scripts/ToolEditor/PetVfxPreviewer.cs`
- [ ] Thêm `[SerializeField] GameObject previewBullet; float bulletSpeed=18; float bulletStagger=0.15`. `GuardAsync(MushroomBuddyPetSO)`: hop tới spot (GuardSpot từ `killOffsets`), protect giữ, aura; mỗi offset bắn bullet bay thẳng tới bone mũ (so le) → Impact + bounce; xong deflate mix + về. Gọi trong `LoopAsync` khi `pet is MushroomBuddyPetSO`.
- [ ] Recompile sạch.

### Task 6: VFX prefab + asset

**Files:** Create `docs/superpowers/scripts/mushroom_vfx_build.cs`; prefabs `Assets/_Game/Prefabs/Pet/Vfx/Mushroom_{Trail,Step,WinLand,GuardLand,GuardAura,GuardImpact}.prefab`; modify `Pet_MushroomBuddy.asset`.
- [ ] Script dựng 6 prefab theo spec §6 + gán SO: `anims.idle="idle"`, `moveStepTimes=[0.333,0.667]`, `winStepTimes=[0.2,0.6]`, trail/step/winStep/land/aura/impact; `previewBullet` trong scene preview dùng `Mushroom_GuardImpact`? Không — dùng orb Slime (`Slime_Orb`) đổi màu không cần; gán `Slime_Orb` làm `previewBullet`.
- [ ] `unity command eval_file` chạy script; kiểm prefab tồn tại.
- [ ] Mở `Scenes/PetVfxPreview.unity` (chỉ khi Main không dirty), gán pet Mushroom, Play, `editor_focus` + `capture_game_view` vài khung → montage `docs/superpowers/testing/mushroom_vfx_preview.png`; chỉnh số liệu nếu lệch; trả lại `Main.unity`.
- [ ] Viết `docs/superpowers/summaries/FeatureChat_Summary_7.md` + cập nhật memory.
