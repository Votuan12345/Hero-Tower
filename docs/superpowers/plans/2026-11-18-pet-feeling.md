# Pet Feeling Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Pet làm gì cũng nhìn thấy rõ: hiệu ứng chạy đúng lúc event spine `hit`, popup "+N" xanh trên player / "−N" đỏ + VFX debuff trên quái / "BLOCK", kèm SFX / rung / camera shake theo ô cấu hình trong asset.

**Architecture:**
- `PetMomentFeedback` (ô cấu hình theo vai trò anim) nằm trong `PetDataSO`.
- `PetController.PlayAnimAsync(role, ct, onHit)` bắt event spine (hoặc dùng thời gian dự phòng), chạy feedback rồi gọi `onHit`.
- Popup là object trong world: player tự hiện popup của mình, `PetController` giữ pool popup cho quái / BLOCK.
- Talent chỉ đổi chỗ hiệu ứng vào `onHit`.

**Tech Stack:** Unity, C#, UniTask, Spine, DOTween, NUnit EditMode, Unity CLI.

**Spec:** `docs/superpowers/specs/2026-11-18-pet-feeling-design.md` (đọc trước). Code Pet hiện có: `Assets/_Game/Scripts/Gameplay/Pet/`.

## Global Constraints

- Nguyên tắc: `C:\Users\VoTuan\.claude\principles\code-architecture-principles.md`. Không gọi UI từ Pet / Gameplay; comment tối thiểu; targeted edit.
- **Không `git add` / `git commit`.** Cuối mỗi task: báo file, user tự commit.
- Hiệu ứng gameplay **luôn** chạy (thiếu anim / event / asset vẫn chạy). Huỷ token thì không chạy.
- Số power / luật không đổi, chỉ dời thời điểm hiển thị / áp dụng tới `hit`.
- Không trang bị pet → không có gì đổi. Popup damage "−N" đỏ của player giữ nguyên.
- Test namespace `HeroTower.Tests.Pet`, thư mục `Assets/_Game/Scripts/ToolEditor/Editor/Tests/Pet/`.
- Lệnh test: `unity command run_tests --mode EditMode --filter "HeroTower.Tests.Pet" --result-only`; toàn bộ bỏ `--filter`. Chuẩn 799/804 (5 fail GraphToMap có sẵn).
- Script Editor (`eval_file`) không dùng `using`, phải ghi tên đầy đủ. Dừng nếu scene dirty.

## Review Focus

1. **Anim bị ngắt / huỷ giữa chừng:** `onHit` chạy đúng 1 lần nếu chưa chạy và token chưa huỷ; không chạy 2 lần khi event `hit` tới sau fallback (Task 2 test `HitGate_*`).
2. **Anim có nhiều event `hit`:** chỉ lần đầu tính (Task 2 `HitGate_SecondTriggerIgnored`).
3. **Phoenix huỷ giữa revive** (Restart): player không bị revive sau khi đã huỷ (Task 4 bước kiểm token trước `Revive`).
4. **Knight: sword / node có nhiều quái** → số popup = số quái (Task 5 Play check).
5. **Asset pet cũ** (đã tạo trước task này) load lên có `hitEvent == "hit"`, `fallbackHitDelay == 0.3` (Task 1 `OldAsset_GetsDefaults`).

---

### Task 1: Config feedback + text popup

**Files:**
- Modify: `Assets/_Game/Scripts/Data/SO/Pet/PetDataSO.cs`
- Create: `Assets/_Game/Scripts/Gameplay/Pet/PetPopupText.cs`
- Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/Pet/PetFeedbackConfigTests.cs`

**Interfaces — Produces:**
- `[Serializable] class PetMomentFeedback`, đúng field theo spec §5.1: `hitEvent = "hit"`, `fallbackHitDelay = 0.3f`, `AudioClip sfx`, `bool vibrate`, `VibrationType vibration = Light`, `CameraShakeType cameraShake = None`, `GameObject vfx`.
  - `VibrationType` / `CameraShakeType` nằm trong `Gameplay/GameEnums.cs`; kiểm namespace khi compile.
- `PetDataSO`: `public PetMomentFeedback skillFeedback = new(), protectFeedback = new(), attackFeedback = new(), reviveFeedback = new();` + `public PetMomentFeedback GetFeedback(PetAnimRole role)`. Skill / Protect / Attack / Revive trả ô tương ứng, role khác trả null.
- `static class PetPopupText { static string Gain(int amount); static string Loss(int amount); }` → "+N" / "-N".

- [ ] **Step 1: Test**
  - `Gain_PrefixesPlus`: `Gain(10) == "+10"`;
  - `Loss_PrefixesMinus`: `Loss(5) == "-5"`;
  - `GetFeedback_MapsRoles`: Skill → `skillFeedback`… (AreSame); `Idle` / `Move` / `Win` / `IdleExtra` → null;
  - `NewFeedback_Defaults`: `hitEvent == "hit"`, `fallbackHitDelay == 0.3f`, `vibrate == false`, `cameraShake == None`;
  - `OldAsset_GetsDefaults`: `ScriptableObject.CreateInstance<FrostFoxPetSO>()` → `JsonUtility.FromJsonOverwrite("{}", so)` → `so.skillFeedback.hitEvent == "hit"`.
- [ ] **Step 2: Compile → RED.**
- [ ] **Step 3: Code theo Interfaces.**
- [ ] **Step 4: Test Pet → PASS.**
- [ ] **Step 5: Báo file.**

---

### Task 2: Cổng `hit` + `PlayAnimAsync(role, ct, onHit)`

**Files:**
- Create: `Assets/_Game/Scripts/Gameplay/Pet/PetHitGate.cs`
- Modify: `Assets/_Game/Scripts/Gameplay/Pet/PetInterfaces.cs` (`IPetActor`)
- Modify: `Assets/_Game/Scripts/Gameplay/Pet/PetController.cs`
- Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/Pet/PetHitGateTests.cs`

**Interfaces — Produces:**
- `sealed class PetHitGate`:
  - `PetHitGate(Action hit)`;
  - `bool HasFired`;
  - `void Trigger()`: gọi `hit` lần đầu, các lần sau bỏ qua;
  - `void Finish(bool cancelled)`: nếu chưa fire và `!cancelled` thì Trigger.
- `IPetActor.PlayAnimAsync(PetAnimRole role, CancellationToken ct, Action onHit = null)`. Bỏ chữ ký cũ: mọi caller vẫn compile nhờ default param.

- [ ] **Step 1: Test `PetHitGateTests`**
  - `Trigger_FiresOnce`: Trigger 2 lần → đếm 1;
  - `HitGate_SecondTriggerIgnored`: (như trên, tên theo Review Focus 2);
  - `Finish_NotFired_Fires`: Finish(false) → đếm 1;
  - `Finish_AfterTrigger_DoesNotRefire`: Trigger + Finish(false) → 1;
  - `Finish_Cancelled_DoesNotFire`: Finish(true) → 0.
- [ ] **Step 2: Compile → RED.**
- [ ] **Step 3: `PetHitGate`.**
- [ ] **Step 4: `PetController.PlayAnimAsync(role, ct, onHit)`** theo spec §5.2:
  - `var gate = new PetHitGate(() => { PlayFeedback(feedback); onHit?.Invoke(); })`;
  - **Có anim + event có trong anim** (cache theo tên anim: `SkeletonData.FindAnimation(name).Timelines` có `EventTimeline` chứa `Events[i].Data.Name == hitEvent`): đăng ký `_skeleton.AnimationState.Event` lọc đúng `TrackEntry` vừa set + tên → `gate.Trigger()`.
  - **Ngược lại** (thiếu anim / thiếu event / `hitEvent` trống): `UniTask.Delay(fallbackHitDelay, cancellationToken: ct).ContinueWith(gate.Trigger)` chạy song song (`Forget`, bắt `OperationCanceledException`).
  - **Thiếu anim:** chờ fallback rồi return (vẫn tính busy trong lúc chờ).
  - `finally`: gỡ handler Event, `gate.Finish(ct.IsCancellationRequested)`, `_busy.End`.
  - `feedback == null` (role không có ô) → `onHit` gọi như hành vi cũ khi anim xong; không có feedback.
- [ ] **Step 5: `PlayFeedback(PetMomentFeedback f)`:**
  - `AudioManager.Instance?.PlaySFX(f.sfx)` (nếu sfx != null);
  - `vibrate` → `VibrationRequestedEvent`;
  - `cameraShake != None` → `CameraShakeRequestedEvent`;
  - `PetVfx.Spawn(f.vfx, transform.position)`.
- [ ] **Step 6: Compile, test Pet + toàn bộ EditMode → PASS** (talent chưa dùng `onHit`, hành vi như cũ).
- [ ] **Step 7: Báo file.**

---

### Task 3: Popup (player gain, quái loss, BLOCK)

**Files:**
- Modify: `Assets/_Game/Scripts/UI/DamagePopupView.cs` (thêm `PlayText`; `Play(int)` gọi lại `PlayText("-"+amount, damageColor, ...)`; hành vi y hệt cũ)
- Modify: `Assets/_Game/Scripts/Gameplay/Player/PlayerDamagePopupController.cs` (`[SerializeField] Color gainColor = new(0.235f, 0.9f, 0.353f, 1f)`, `ShowGain(int)`)
- Modify: `Assets/_Game/Scripts/Gameplay/Player/PlayerController.cs` (`public void ShowGainPopup(int amount) => damagePopupController?.ShowGain(amount);`)
- Modify: `Assets/_Game/Scripts/Gameplay/Pet/PetController.cs` + `PetInterfaces.cs`
- Scene (Editor script): gán `PetController.popupPrefab` = prefab popup đang gán ở `PlayerDamagePopupController` của player.

**Interfaces — Produces** (`IPetActor`):
- `void ShowPlayerGain(int amount)` → `player.ShowGainPopup(amount)` (amount ≤ 0 bỏ qua);
- `void ShowEnemyLoss(EnemyEntity enemy, int amount)` → popup "−N" màu đỏ của popup + bật lại `enemy.RelicDebuffVfx`, tắt sau `debuffVfxDuration` (`[SerializeField] float = 1f`). Builder tắt bằng UniTask delay + kiểm object còn sống;
- `void ShowBlock()` → `PlayText(blockText, blockColor, BlockPoint)`; `[SerializeField] string blockText = "BLOCK"`, `Color blockColor = Color.white`.

- [ ] **Step 1: Code 3 phần trên.** Pool popup trong `PetController` theo mẫu `PlayerDamagePopupController` (`ObjectPool<DamagePopupView>`, prewarm 2, dispose ở `OnDestroy`).
- [ ] **Step 2: Editor script gán `popupPrefab`, lưu scene.** Kiểm diff `Main.unity` chỉ đổi field.
- [ ] **Step 3: Compile + toàn bộ EditMode → PASS.**
- [ ] **Step 4: Báo file.**

---

### Task 4: Đổi talent sang `onHit` + popup

**Files:**
- Modify: `Gameplay/Pet/Talents/FrostFoxPetSO.cs`, `MiniReaperPetSO.cs`, `DominanceDragonPetSO.cs`
- Modify: `Gameplay/Pet/PetController.cs` (`ShootAsync`, `PlayReviveAsync`)
- Modify: `Gameplay/Level/ReviveFlow.cs` (`RunPetReviveAsync`)

Theo bảng spec §5.4:
- [ ] **Step 1: Frost.** `await actor.PlayAnimAsync(Skill, ct, onHit: () => { VFX khiên; player.SetPower(+powerBonus); actor.ShowPlayerGain(powerBonus); })`.
- [ ] **Step 2: Reaper.**
  - chọn mục tiêu như cũ;
  - trong `onHit`: bắt đầu `KillAsync` cho từng quái (task lưu lại);
  - sau anim: `await WhenAll(kills)`;
  - `SetPower(+reward)` + `ShowPlayerGain(reward)` (1 popup tổng).
- [ ] **Step 3: Dragon.**
  - trong `onHit`: VFX buff player; nổ thùng (task lưu lại); mỗi quái `SetRuntimePower` + `actor.ShowEnemyLoss(enemy, before - after)`;
  - **bỏ** `PlayPowerDrain`;
  - sau anim: `await WhenAll(trap tasks)`.
- [ ] **Step 4: Pet 7 `ShootAsync`.**
  - `PlayAnimAsync(Attack, ct, onHit: bắn)`;
  - bắn = `_shooter.PlayAsync(...)` như hiện tại;
  - không có shooter / config → hit chính là lúc bẫy nổ (giữ `fallbackHitDelay` của `IceScorpionPetSO`? **Không:** dùng `attackFeedback.fallbackHitDelay`, bỏ field `fallbackHitDelay` cũ khỏi `IceScorpionPetSO`; copy giá trị cũ của asset sang `attackFeedback.fallbackHitDelay` bằng Editor script **trước** khi xoá field);
  - `ShootAsync` xong khi đạn trúng (hoặc lúc hit nếu không có đạn).
- [ ] **Step 5: Phoenix.**
  - `PetController.PlayReviveAsync(Vector3 playerCenter, CancellationToken ct, Action onHit)`;
  - `ReviveFlow.RunPetReviveAsync`: ghi `revivePower` + pending movement như cũ; phần `player.Revive`, `SetInputEnabled(false)`, `ShowRevivePowerVFX`, `_hud.Unlock` dời hết vào `onHit`, thêm `pet.ShowPlayerGain(revivePower)`;
  - `reviveVfx` cũng spawn trong `onHit` (bên trong `PlayReviveAsync`);
  - sau `await` anim, nếu `onHit` chưa chạy (token huỷ) → return, không đi tiếp.
- [ ] **Step 6: Compile + toàn bộ EditMode → PASS.**
- [ ] **Step 7: Báo file.**

---

### Task 5: Knight (mỗi quái), Mushroom / pet 8 (BLOCK)

**Files:**
- Modify: `Gameplay/Pet/PetController.cs` (`PlayKillReaction`)
- Modify: `Gameplay/State/Player/PlayerAttackState.cs:171`, `Manager/BoosterManager.cs:506`, `Gameplay/Player/Interaction/RewardRoomInteraction.cs:383` (Knight)
- Modify: `Gameplay/State/Player/PlayerRangeAttackState.cs:67` (Mushroom)
- Modify: `Gameplay/Player/Interaction/RewardRoomInteraction.cs` (`PlayRewardRoomAmbushPetGuardAsync`, pet 8)

**Interfaces:** `PetController.PlayKillReaction(IReadOnlyList<Vector3> killedAt)` thay bản 1 vị trí.

- [ ] **Step 1: `PlayKillReaction`.**
  - bonus ≤ 0 thì return;
  - mỗi vị trí 1 `FlyAsync(orb, pos → BlockPoint)`, chờ tất cả (`WhenAll`);
  - sau đó chạy **1 lần** `PlayAnimAsync(Skill, token, onHit: () => mỗi kill 1 lần ShowPlayerGain(bonusPerKill))`;
  - token = destroy token. (Spec §5.4: 1 Swallow cho cả loạt.)
- [ ] **Step 2: 3 caller truyền danh sách.**
  - combat: vị trí mọi `EnemyEntity` trên `_targetNode` lấy **trước** `DefeatEntities`;
  - sword: `enemies` (vị trí lấy trước khi die);
  - rương: `[enemySpawnPosition]`.
- [ ] **Step 3: Mushroom.** Trong nhánh pet của `OnEnemyHitAsync`: `pet.ShowBlock()`, rồi `PlayAnimAsync(Protect, hitCt).Forget()` (đã có).
- [ ] **Step 4: Pet 8.**
  - thay `WhenAll(enemy.PlayAttackAsync, pet.PlayAnimAsync(Protect))` bằng `WhenAll(enemy.PlayAttackAsync, pet.PlayAnimAsync(Protect), BlockHitsAsync)`;
  - `BlockHitsAsync`: duyệt `BuildAmbushEnemyHitEvents(enemy)`, chờ delay mỗi đòn (giống `PlayRewardRoomAmbushEnemyHitsAsync`), mỗi đòn `pet.ShowBlock()`;
  - kèm minor còn nợ: thêm `if (rewardRoom == null) return;` ở đầu hàm guard.
- [ ] **Step 5: Compile + toàn bộ EditMode → PASS.**
- [ ] **Step 6: Báo file.**

---

### Task 6: Kiểm tổng + review + summary

- [ ] **Step 1:** Toàn bộ EditMode; báo đúng số.
- [ ] **Step 2:** Final review (reviewer mới, model mạnh nhất) với Review Focus ở trên; sửa Critical / Important bằng TDD.
- [ ] **Step 3:** Checklist Play test spec §7 cho user.
- [ ] **Step 4:** Cập nhật `docs/superpowers/summaries/FeatureChat_Summary_4.md` (mục Feeling) + memory.
