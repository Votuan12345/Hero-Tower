# Simian Clone Boss Attack Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Đòn Boss gậy của Khỉ: Khỉ thổi phân thân, sau đó Khỉ đánh B; 3 phân thân vàng (A / B / tay không attack4) đánh cùng, mỗi con 1 nhát thật.

**Architecture:**
- Logic thuần: `CloneAttackPlanner` tính lịch đòn và lịch hit từ `CloneAttackConfigSO`; `CloneLayout` tính vị trí.
- `PlayerAttackPipeline` lên lịch hit phân thân như hit thường và cộng vào số nhát.
- Phần hình: `PlayerCloneAttackController` (C# thuần, cùng tầng `PlayerWeaponVFXController`) dựng `SkeletonAnimation` vàng theo cùng plan.

**Tech Stack:** Unity 6000.0.73f1, Spine 4.2 (`Spine/Skeleton Tint`), UniTask, NUnit EditMode.

**Spec:** `docs/superpowers/specs/2026-12-08-simian-clone-boss-attack-design.md`

## Global Constraints
- Không `git add/commit` (user tự commit).
- Không public setter trên data. SO dùng public field theo kiểu `WeaponDataSO`.
- Thời gian theo scaled time.
- Hero/vũ khí khác không đổi hành vi: `cloneAttack` trống thì đi đường cũ.
- Không chạy lại `docs/superpowers/scripts/simian_build.cs`, vì nó ghi đè VFX tay không user đã chỉnh.
- Comment tối thiểu.

## Review Focus
- Boss chết đúng nhát cuối theo thời gian. `CountUpcomingHitEvents` phải bằng số hit thực sự được lên lịch, gồm cả hit phân thân (Task 2 test `Count_MatchesBuiltHits`).
- Huỷ giữa đòn (thua, thoát level): không sót phân thân hay material. Controller giữ danh sách và huỷ trong `finally` / `Dispose`.
- Anim thiếu trong skeleton: planner bỏ step đó và hit của nó. Không crash, không đếm hit ma (Task 1 test).
- Override feel không sửa asset gốc (Task 1 test).
- Quay trái/phải: hướng mặt phân thân theo vị trí mục tiêu (Task 1 `CloneLayoutTests`).

---

### Task 1: Config SO + planner + layout (logic thuần, có test)

**Files:**
- Create: `Assets/_Game/Scripts/Data/SO/Entity/CloneAttackConfigSO.cs`. Namespace `HeroTower.Entities`; enums `CloneHitMode {MainOnly, All, None}`, `CloneVfxMode {All, LastPerStep, None}`; class `CloneAttackEntry`; SO.
- Create: `Assets/_Game/Scripts/Gameplay/Hero/CloneAttackPlanner.cs` (`HeroTower.Hero`).
- Create: `Assets/_Game/Scripts/Gameplay/Hero/CloneLayout.cs` (`HeroTower.Hero`).
- Modify: `WeaponDataSO.cs`:
  - `WeaponAttackStep` thêm `public CloneAttackConfigSO cloneAttack;`
  - `AttackHitEvent` thêm `public AttackHitEvent Copy()` (MemberwiseClone).
- Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/Hero/CloneAttackPlannerTests.cs`, `CloneLayoutTests.cs`.

**Interfaces (Produces):**
- `CloneAttackEntry`: `attackWeapon`, `attackVariant`, `positionFraction`, `appearDelay`, `hitMode`, `overrideFeel`, `feelType`.
- `CloneAttackConfigSO` fields:
  - `clones`, `scale=0.8`, `animSpeed=1`, `sortingOffset=-1`;
  - `vfxMode=LastPerStep`, `vfxScale=0.8`;
  - `tint=#FFD14D`, `darkColor=#8C4700`;
  - `fadeIn=.15`, `hold=.1`, `fadeOut=.25`;
  - `smokePrefab`, `smokeScale=.5`.
- `CloneStepPlan { WeaponAttackStep Step; string Animation; float StartTime; }`
- `ClonePlan { int Index; CloneAttackEntry Entry; float AppearTime; IReadOnlyList<CloneStepPlan> Steps; float EndTime; IReadOnlyList<AttackHitEvent> Hits; }`. Hit là **bản sao**, `delay` = thời điểm tuyệt đối tính từ đầu step thổi.
- `static IReadOnlyList<ClonePlan> CloneAttackPlanner.Build(CloneAttackConfigSO config, Func<string, float> animDuration)`. `animDuration < 0` nghĩa là thiếu anim.
- `static int CloneAttackPlanner.CountHits(IReadOnlyList<ClonePlan> plans)`
- `static Vector3 CloneLayout.Position(Vector3 heroFeet, Vector3 target, float fraction)`. x nội suy không kẹp; y, z lấy của chân hero.
- `static bool CloneLayout.FacesRight(Vector3 clonePos, Vector3 target, bool fallback)`

**Tests (assert chính):**
- `Build_MainOnly_PicksLatestHurtHitAcrossSteps`: 2 step dài 1.0 và 2.0. Hit gây đau @0.5 (step 1) và @1.5 (step 2), hit không đau @1.9. `appearDelay` 0.6. Kết quả: 1 hit, `delay` ≈ 0.6 + 1.0 + 1.5 = 3.1.
- `Build_All_TakesEveryHurtHit` (2 hit), `Build_None_NoHits` (0).
- `Build_AnimSpeed2_HalvesOffsets`: delay = appear + (1.0 + 1.5) / 2.
- `Build_OverrideFeel_CopiesAndLeavesSourceUntouched`.
- `Build_MissingAnim_SkipsStepAndItsHits`.
- `Build_NullConfigOrWeapon_Empty`.
- `CountHits_SumsPlans`.
- Layout: `Position_LerpsXKeepsFeetY` (fraction 0.5 và 1.2); `FacesRight_TargetRight_True` / `Left_False` / `Equal_Fallback`.

- [ ] Viết test, refresh, chạy: FAIL (chưa có type)
- [ ] Code 3 file + 2 field, chạy test: PASS

### Task 2: Pipeline hit + đếm nhát + accessor

**Files:**
- Modify `PlayerSpineAnimator.cs`:
  - `public SkeletonAnimation SkeletonAnimation => skeletonAnimation;`
  - `public float GetAnimationDuration(string name)`, trả −1 khi thiếu.
- Modify `PlayerAppearanceController.cs`: `public string CurrentClothesSkinName`, tên đã resolve như `RebuildSkin`.
- Modify `PlayerAttackPipeline.cs`:
  - ctor nhận thêm `PlayerCloneAttackController clones`;
  - `OnStepStartedMelee`: step có `cloneAttack` thì `Build`, đưa từng hit vào `ScheduleAttackHit`, rồi gọi `_clones?.Play(plans, step.cloneAttack, target, token)`. `target` = `targetPositions[0]`, không có thì `nodePosition`;
  - `CountUpcomingHitEvents`: với vũ khí không phải cung, cộng `CountHits(Build(...))` của mọi step có `cloneAttack`.
- Modify `PlayerController.BindHeroModel` + `OnDestroy`: tạo / `Dispose` `PlayerCloneAttackController`.

- [ ] Code, compile sạch
- [ ] Chạy toàn bộ EditMode. Hỏi user trước, vì `run_tests` lưu scene bẩn. Kỳ vọng chỉ còn 5 baseline hỏng.

### Task 3: PlayerCloneAttackController (hình)

**File:** Create `Assets/_Game/Scripts/Gameplay/Player/PlayerCloneAttackController.cs` (`HeroTower.Player`, `IDisposable`).

- `ctor(PlayerSpineAnimator spine, PlayerAppearanceController appearance, Transform vfxSlot)`
- `void Play(IReadOnlyList<ClonePlan> plans, CloneAttackConfigSO config, Vector3 target, CancellationToken ct)`
- **Mỗi plan** chạy `UniTask` riêng:
  - chờ `AppearTime`;
  - `NewSkeletonAnimationGameObject`;
  - skin = `CurrentClothesSkinName` + `Entry.attackWeapon.GetSkinNameOrDefault()`;
  - vị trí `CloneLayout`; scale = lossyScale hero × `config.scale`, dấu x theo `FacesRight` (phải = âm);
  - sorting layer hero, order hero + `sortingOffset` − Index;
  - VfxSlot con copy ma trận tương đối của vfxSlot hero;
  - `CustomMaterialOverride` sang material `Spine/Skeleton Tint` (`_Color` = tint, `_Black` = dark), cache theo atlas material, huỷ ở `Dispose`.
- **Nhịp đòn:** fade `Skeleton.A` + khói; chạy các `Steps` theo `StartTime`; VFX theo `vfxMode` và `vfxScale`; `hold`, fade out + khói, rồi Destroy.
- **Huỷ:** `try/finally` xoá GameObject nếu `ct` bị huỷ.
- **Bỏ qua:** thiếu shader thì log 1 lần, dùng material gốc.

- [ ] Code, compile sạch

### Task 4: Data + dọn

- [ ] Tạo asset `Assets/_Game/Data/Configs/Hero/DivineSimian/Simian_CloneAttack.asset` (eval_file):
  - 3 entry: Staff A @0.6 frac 0.35; Staff B @0.75 frac 0.6; `Weapon_Unarmed_Simian` C @0.9 frac 0.85;
  - smoke = `Prefabs/Particle/CFXR Smoke Poof Variant.prefab`;
  - dùng số demo nếu user gửi log.
- [ ] `Weapon_Staff_Simian.attackC.steps` = [step thổi (`anim_skin_new/attack3_thoi_gio`, `cloneAttack` = asset), bản sao các step của `attackB`]. Sửa qua `SerializedObject` / JSON copy, `SetDirty` + `SaveAssets`. Không chạy `simian_build.cs`.
- [ ] Xoá `ToolEditor/Editor/Spike/SimianCloneDemoWindow.cs` (+ .meta, thư mục Spike).
- [ ] Viết summary `FeatureChat_Summary_22.md` + cập nhật memory. Báo file và checklist Play test.
