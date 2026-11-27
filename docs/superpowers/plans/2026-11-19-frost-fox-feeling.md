# Frost Fox Feeling Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Frost Fox gầm → hơi băng phun từ miệng vào hero, khiên lớn dần, hoàn thành ở `roar_end` kèm +10 Power.

**Architecture:** `PetController.PlayAnimAsync` báo mọi event spine qua callback tuỳ chọn; `IPetActor` thêm `GetBonePoint`. `FrostFoxTalent` điều phối VFX theo event, khiên lớn theo thời gian (hàm thuần `FrostShieldScale`).

**Tech Stack:** Unity 6000.0.73f1, Spine-Unity, UniTask, NUnit EditMode.

**Spec:** `docs/superpowers/specs/2026-11-19-frost-fox-feeling-design.md`

## Global Constraints

- User chốt: **1 event `roar_start`** (art sẽ gộp); spine hiện tại còn 3 → code vẫn phải chạy đúng (mỗi event 1 luồng hơi, khiên chỉ spawn ở lần đầu).
- Không `git add` / `git commit` — user tự commit.
- Tham số mới đều tuỳ chọn; lời gọi cũ (Reaper, Dragon, Knight, Phoenix, Scorpion) không đổi.
- Comment tối thiểu; không đụng UI.

## Review Focus

- Restart / huỷ token giữa anim → khiên đang hình thành bị huỷ, không sót object (`try/finally` trong talent).
- Callback `onEvent` ném lỗi → log, Spine vẫn phát Complete (bọc try/catch như `PetHitGate`).
- Cáo đứng bên phải hero (flip) → điểm miệng lấy qua bone nên tự lật; hướng phun quay theo vector miệng→hero.
- Không có visual / skeleton (`visualPrefab` null) → `GetBonePoint` trả `Position`, talent vẫn cộng +10 ở fallback.
- `elapsed` vượt `duration` hoặc `duration <= 0` → scale = 1 (test ở Task 2).

---

### Task 1: Event callback + bone point + spawn có rotation

**Files:**
- Modify: `Assets/_Game/Scripts/GamePlay/Pet/PetInterfaces.cs` (`IPetActor`)
- Modify: `Assets/_Game/Scripts/GamePlay/Pet/PetController.cs` (`PlayAnimAsync`, thêm `GetBonePoint`)
- Modify: `Assets/_Game/Scripts/GamePlay/Pet/PetVfx.cs`

**Interfaces:**
- Produces:
  - `UniTask IPetActor.PlayAnimAsync(PetAnimRole role, CancellationToken ct, Action onHit = null, Action<string> onEvent = null)`
  - `Vector3 IPetActor.GetBonePoint(string bone, Vector2 localOffset)`
  - `GameObject PetVfx.Spawn(GameObject prefab, Vector3 position, Quaternion rotation, float lifetime = 3f)`

- [ ] **Step 1:** `PlayAnimAsync`: khi `onEvent != null` và có anim, đăng ký thêm 1 handler trên `AnimationState.Event` lọc `e == entry`, gọi `onEvent(ev.Data.Name)` trong try/catch (`Debug.LogException`); gỡ trong `finally`. Handler hit cũ giữ nguyên.
- [ ] **Step 2:** `GetBonePoint`: `FindBone(bone)` → `bone.LocalToWorld(offset.x, offset.y, out wx, out wy)` → `_skeleton.transform.TransformPoint(wx, wy, 0)`. Thiếu skeleton/bone → `LogMissingOnce("bone:"+bone, ...)`, trả `Position`.
- [ ] **Step 3:** `PetVfx.Spawn` overload có rotation; overload cũ gọi sang với `Quaternion.identity`.
- [ ] **Step 4:** Recompile (`unity recompile --project-path`), `console_status` → `compilationFailed: false`. Chạy `run_tests --mode EditMode --filter HeroTower.Tests.Pet` → 45/45.

### Task 2: Frost Fox talent + hàm thuần khiên

**Files:**
- Modify: `Assets/_Game/Scripts/GamePlay/Pet/Talents/FrostFoxPetSO.cs`
- Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/Pet/PetTalentTests.cs` (thêm test)

**Interfaces:**
- Consumes: Task 1.
- Produces: `public static class FrostShieldScale { public static float Evaluate(float elapsed, float duration, float startScale); }` (cùng file `FrostFoxPetSO.cs`).
- Fields `FrostFoxPetSO` (bỏ `shieldVfx`): `string mouthBone = "fox_head_3"`, `Vector2 mouthOffset`, `string breathEvent = "roar_start"`, `GameObject breathVfx`, `GameObject snowFlyVfx`, `[Min(0)] float snowFlyDuration = 0.25f`, `GameObject shieldFormVfx`, `[Range(0,1)] float shieldStartScale = 0.3f`, `[Min(0)] float shieldFormDuration = 0.85f`, `GameObject shieldCompleteVfx`.

- [ ] **Step 1: Test** (`PetTalentTests`)

```csharp
[Test] public void FrostShieldScale_StartsAtStartScale() => Assert.AreEqual(0.3f, FrostShieldScale.Evaluate(0f, 0.85f, 0.3f), 1e-4f);
[Test] public void FrostShieldScale_Midway() => Assert.AreEqual(0.65f, FrostShieldScale.Evaluate(0.425f, 0.85f, 0.3f), 1e-4f);
[Test] public void FrostShieldScale_ClampsAtOne() => Assert.AreEqual(1f, FrostShieldScale.Evaluate(2f, 0.85f, 0.3f), 1e-4f);
[Test] public void FrostShieldScale_ZeroDuration_IsOne() => Assert.AreEqual(1f, FrostShieldScale.Evaluate(0f, 0f, 0.3f), 1e-4f);
```

- [ ] **Step 2:** Chạy → FAIL (chưa có `FrostShieldScale`).
- [ ] **Step 3:** Cài `Evaluate` = `duration <= 0 ? 1 : Mathf.Lerp(startScale, 1, elapsed / duration)` (Lerp tự clamp). Cài `RunAsync`:
  - `onEvent(name)`: nếu `name == breathEvent` → `mouth = actor.GetBonePoint(mouthBone, mouthOffset)`, `target = player.GetCenterPosition()`, spawn `breathVfx` tại `mouth` với rotation `Quaternion.FromToRotation(Vector3.right, target - mouth)`; `PetVfx.FlyAsync(snowFlyVfx, mouth, target, snowFlyDuration, ct).Forget()`; lần đầu → instantiate `shieldFormVfx` tại `target` + chạy vòng scale (`FrostShieldScale`, scaled time) tới khi hit/huỷ.
  - `onHit`: destroy khiên đang hình thành, `PetVfx.Spawn(shieldCompleteVfx, target)`, `SetPower(+powerBonus)`, `ShowPlayerGain`.
  - `try/finally` quanh `await actor.PlayAnimAsync(...)` để destroy khiên khi huỷ.
- [ ] **Step 4:** Chạy test Pet → toàn bộ pass (49).

### Task 3: Prefab VFX + data

**Files:**
- Create: `Assets/_Game/Prefabs/Pet/Vfx/FrostFox_Breath.prefab`, `FrostFox_SnowFly.prefab`, `FrostFox_ShieldForm.prefab`, `FrostFox_ShieldComplete.prefab` (qua Editor, bọc prefab Epic Toon FX: `FrostMuzzle`/`SnowMuzzle`, `SnowMissile`, `ShieldSoftBlue`, `NovaFrost`; cha xoay để +X là hướng phun, scale nhỏ cho cỡ pet)
- Modify: `Assets/_Game/Data/Configs/Pet/Pet_FrostFox.asset` (qua SerializedObject): gán 4 VFX, `skillFeedback.hitEvent = roar_end`, `skillFeedback.fallbackHitDelay = 1.17`, `skillFeedback.vibrate = true`, `cameraShake = Light` (nếu enum có).

- [ ] **Step 1:** Tạo prefab + gán data bằng `eval_file`; kiểm YAML trên đĩa.
- [ ] **Step 2:** Chạy test Pet → pass; `console_status` sạch.
- [ ] **Step 3:** Bàn giao checklist play test (spec §Kiểm tra) — scale/offset VFX chỉnh tay khi play test.
