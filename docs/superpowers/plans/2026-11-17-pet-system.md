# Pet System Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Hệ thống Pet chơi được với đủ 8 talent: lưu sở hữu / trang bị, màn chọn pet, mở khoá bằng QA, pet đi theo player và talent cắm vào gameplay qua hook.

**Architecture:**
- Mỗi pet = `PetDataSO` (config) + talent C# thuần implement interface hook nhỏ.
- `PetRun` (C# thuần) giữ talent của lượt chơi và trả lời các hook.
- `PetController` (MonoBehaviour mỏng, thuộc player) lo hiển thị / đi theo / bắn đạn.
- Gameplay chỉ hỏi `player.Pet`, không biết pet cụ thể, không thêm Singleton.

**Tech Stack:** Unity, C#, UniTask, Spine, NUnit EditMode, Unity CLI.

**Spec:** `docs/superpowers/specs/2026-11-17-pet-system-design.md`. Đọc cả spec trước khi làm task bất kỳ; mục § dưới đây trỏ vào spec.

## Global Constraints

- Nguyên tắc: `C:\Users\VoTuan\.claude\principles\code-architecture-principles.md`. Gameplay / Pet không gọi UI; comment tối thiểu; targeted edit.
- **Không `git add` / `git commit`.** Cuối mỗi task: báo file mới / sửa, user tự commit.
- Không thêm Singleton. Truy cập pet qua `PlayerController.Pet`.
- Không sửa code Relic (`Gameplay/Relic/**`, `RelicManager`), trừ khi task ghi rõ.
- Không trang bị pet → game chạy y hệt hiện tại.
- Thiếu anim / visual / đạn → `GameLogger.LogWarning` 1 lần cho mỗi (pet, role), không throw, không treo flow.
- Namespace `HeroTower.Pet`; test namespace `HeroTower.Tests.Pet`, đặt trong `Assets/_Game/Scripts/ToolEditor/Editor/Tests/Pet/`.
- Scene / prefab / asset tạo qua Editor (Unity CLI `eval_file`, script idempotent, dừng nếu scene dirty). Không sửa tay YAML khi Editor mở.
- Lệnh test: `unity command run_tests --mode EditMode --project-path "G:/Project Unity/Hero Tower" --filter "HeroTower.Tests.Pet"`. Toàn bộ: bỏ `--filter`. Chuẩn hiện tại 766/771, 5 fail GraphToMap có sẵn. Timeout → nhờ user focus cửa sổ Unity, `unity status --until-ready` rồi chạy lại.

## Review Focus

1. **Lượt chơi mới sau Restart / Replay / Next:** Phoenix có lại lượt, Frost chạy lại. `PetRun` phải được tạo mới ở **mọi** đường vào `GameManager.StartLevel` (Task 4 có test `BeginRun_ResetsDeathGuard`).
2. **Phase 2/3 không reset talent:** `StartPhase` không gọi `BeginRun`. Phoenix đã dùng ở phase 1 thì phase 2 không cứu nữa (Task 2 `NewPhase_DoesNotResetDeathGuard`).
3. **Lượt có tutorial chờ:** mọi hook trả "không có" kể cả Phoenix và Knight_slime (Task 2 `TalentsDisabled_AllHooksOff`).
4. **Pet id trong save không còn trong database:** coi như không trang bị, không null-ref (Task 4 bước kiểm `Find` null).
5. **Không pet:** intro không thêm await nào, `InteractionResolver` reward không đổi (Task 5 `NoPet_KillBonusZero`).

---

### Task 1: Data — save sở hữu / trang bị + config base

**Files:**
- Create: `Assets/_Game/Scripts/Data/Runtime/PetCollectionRecord.cs`
- Create: `Assets/_Game/Scripts/Data/SO/Pet/PetDataSO.cs` (gồm `PetRank`, `PetAnimNames`, `PetAnimRole`)
- Create: `Assets/_Game/Scripts/Data/SO/Pet/PetDatabaseSO.cs`
- Modify: `Assets/_Game/Scripts/Data/Runtime/PlayerData.cs` (field `petCollection` + getter `??=` + khởi tạo trong constructor)
- Modify: `Assets/_Game/Scripts/Manager/DataManager.cs` (cạnh khối `RewardedCoinPack`)
- Modify: `Assets/_Game/Scripts/Gameplay/GameEvents.cs` (event mới, sau `CoinPackPurchasedEvent`)
- Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/Pet/PetCollectionRecordTests.cs`

**Interfaces:**
- Produces:
  - `PetCollectionRecord`: `IReadOnlyList<string> OwnedPetIds`, `string EquippedPetId`, `bool IsOwned(string)`, `bool Unlock(string)`, `bool Equip(string)`, `bool Unequip()`.
  - `PlayerData.PetCollection`.
  - `DataManager`: `PetCollection` (read-only), `void UnlockPet(string)`, `void EquipPet(string)`, `void UnequipPet()`.
  - `struct PetCollectionChangedEvent { public string EquippedPetId; }`.
  - `enum PetRank { Common, Uncommon, Rare, UltraRare, Legendary }`.
  - `enum PetAnimRole { Idle, Move, Win, Skill, Protect, Attack, Revive, IdleExtra }`.
  - `PetAnimNames`: fields theo spec §7.1, `string Get(PetAnimRole)` (trống = không có).
  - `abstract class PetDataSO : ScriptableObject`: fields theo spec §7.1, `public abstract PetTalent CreateTalent();`.
    - `PetTalent` là type của Task 2. Trong Task 1, khai báo base rỗng `public abstract class PetTalent { }` ở `Gameplay/Pet/PetTalent.cs` để compile; Task 2 điền tiếp.
  - `PetDatabaseSO`: `IReadOnlyList<PetDataSO> Pets`, `PetDataSO Find(string petId)` (null nếu không có / id rỗng).

- [ ] **Step 1: Viết test `PetCollectionRecordTests`**
  - `New_IsEmpty`: `OwnedPetIds.Count == 0`, `EquippedPetId == ""`.
  - `Unlock_AddsOnce`: `Unlock("a")` true, gọi lại false, Count 1.
  - `Equip_RequiresOwned`: `Equip("a")` false khi chưa sở hữu; sau `Unlock("a")` thì true và `EquippedPetId == "a"`; `Equip("a")` lần 2 false.
  - `Unequip_ClearsEquipped`: sau equip, `Unequip()` true, `EquippedPetId == ""`; gọi lại false.
  - `JsonRoundTrip_KeepsState`: `JsonUtility.ToJson` / `FromJson<PetCollectionRecord>` giữ owned + equipped.
  - `PlayerData_OldSaveWithoutField_HasEmptyRecord`: `JsonUtility.FromJson<PlayerData>("{}")`, `.PetCollection` không null, rỗng.
- [ ] **Step 2: Chạy test, xác nhận fail** (compile error / type chưa có).
- [ ] **Step 3: Viết `PetCollectionRecord`**: `[SerializeField] List<string> ownedPetIds`, `[SerializeField] string equippedPetId`; null-safe khi field thiếu.
- [ ] **Step 4: Viết `PetDataSO`, `PetDatabaseSO`, base `PetTalent` rỗng.** `[CreateAssetMenu]` cho database: `menuName = "HeroTower/Pet/Pet Database"`.
- [ ] **Step 5: `PlayerData` + `DataManager` + event.** Mỗi hàm sửa của `DataManager`: gọi record → nếu có thay đổi thì `SavePlayerData()` + raise `PetCollectionChangedEvent { EquippedPetId = record.EquippedPetId }`.
- [ ] **Step 6: Chạy test Pet → PASS.**
- [ ] **Step 7: Báo file, user commit.**

---

### Task 2: Lõi talent thuần — interface hook + `PetRun`

**Files:**
- Modify: `Assets/_Game/Scripts/Gameplay/Pet/PetTalent.cs`
- Create: `Assets/_Game/Scripts/Gameplay/Pet/PetInterfaces.cs` (hook interfaces + `IPetActor`)
- Create: `Assets/_Game/Scripts/Gameplay/Pet/PetEnterContext.cs`
- Create: `Assets/_Game/Scripts/Gameplay/Pet/PetRun.cs`
- Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/Pet/PetRunTests.cs`

**Interfaces:**
- Consumes: `PetDataSO`, `PetAnimRole` (Task 1).
- Produces:

```csharp
public abstract class PetTalent
{
    protected PetTalent(PetDataSO data);
    public PetDataSO Data { get; }
    public virtual void BeginRun() { }
}

public interface IPetEnterTalent     { bool RunsEveryPhase { get; } UniTask RunAsync(PetEnterContext ctx, IPetActor actor, CancellationToken ct); }
public interface IPetKillRewardBonus { int BonusPerKill { get; } }
public interface IPetDeathGuard      { bool CanGuard { get; } void Consume(); }
public interface IPetSneakShotGuard  { }
public interface IPetTrapShooter     { }
public interface IPetAmbushGuard     { }

public interface IPetActor
{
    Vector3 Position { get; }
    Vector3 BlockPoint { get; }
    void FaceTarget(Vector3 worldPos);
    void MoveToGuardPosition(Vector3 worldPos);
    UniTask PlayAnimAsync(PetAnimRole role, CancellationToken ct);
    UniTask ShootAsync(Vector3 target, CancellationToken ct);
}

public sealed class PetEnterContext
{
    public PlayerController Player { get; }
    public int PhaseIndex { get; }
    public bool IsFirstPhase { get; }
    public IReadOnlyList<EnemyEntity> Enemies { get; }   // active, trong phase hiện tại
    public IReadOnlyList<TrapEntity> Traps { get; }      // active, trong phase hiện tại
}

public sealed class PetRun
{
    public static readonly PetRun None;                  // không pet
    public PetRun(PetTalent talent, bool talentsEnabled); // gọi talent.BeginRun()
    public PetTalent Talent { get; }
    public bool TalentsEnabled { get; }
    public int KillRewardBonus(int killCount);           // BonusPerKill × killCount, 0 nếu tắt / không có
    public bool BlocksSneakShot { get; }
    public bool ShootsTraps { get; }
    public bool GuardsAmbush { get; }
    public bool TryConsumeDeathGuard();                  // CanGuard → Consume → true
    public IPetEnterTalent GetEnterTalent(bool isFirstPhase); // null nếu tắt / không có / !RunsEveryPhase && !isFirstPhase
}
```

- [ ] **Step 1: Viết `PetRunTests`** với talent giả trong file test (class implement các interface, `PetDataSO` tạo bằng `ScriptableObject.CreateInstance` của một subclass test):
  - `None_AllHooksOff`: `PetRun.None` → bonus 0, 3 bool false, `TryConsumeDeathGuard` false, `GetEnterTalent(true)` null.
  - `TalentsDisabled_AllHooksOff`: talent implement mọi interface, `talentsEnabled = false` → như trên.
  - `KillBonus_MultipliesByCount`: `BonusPerKill = 1` → `KillRewardBonus(3) == 3`; `KillRewardBonus(0) == 0`.
  - `DeathGuard_OncePerRun`: lần 1 true, lần 2 false.
  - `BeginRun_ResetsDeathGuard`: `new PetRun(sameTalent, true)` sau khi đã dùng → lại true (talent reset trong `BeginRun`).
  - `NewPhase_DoesNotResetDeathGuard`: gọi `GetEnterTalent(false)` không ảnh hưởng guard; guard đã dùng vẫn false.
  - `EnterTalent_FirstPhaseOnly`: `RunsEveryPhase = false` → `GetEnterTalent(true)` khác null, `GetEnterTalent(false)` null.
  - `EnterTalent_EveryPhase`: `RunsEveryPhase = true` → cả hai khác null.
- [ ] **Step 2: Chạy → FAIL.**
- [ ] **Step 3: Viết code theo Interfaces.**
- [ ] **Step 4: Chạy → PASS.**
- [ ] **Step 5: Báo file, user commit.**

---

### Task 3: 8 talent + hàm thuần chọn mục tiêu

**Files** (mỗi file chứa `XxxPetSO : PetDataSO` + class runtime, mẫu `Gameplay/Relic/Effects/PowerBoostRelicSO.cs`):
- Create trong `Assets/_Game/Scripts/Gameplay/Pet/Talents/`:
  - `KnightSlimePetSO.cs`;
  - `RedPhoenixPetSO.cs`;
  - `FrostFoxPetSO.cs`;
  - `MiniReaperPetSO.cs`;
  - `MushroomBuddyPetSO.cs`;
  - `DominanceDragonPetSO.cs`;
  - `IceScorpionPetSO.cs`;
  - `LuckyCatPetSO.cs`;
  - `MiniReaperTargeting.cs`;
  - `DragonMath.cs`.
- Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/Pet/PetTalentTests.cs`

**Interfaces:**
- Consumes: Task 2.
- Produces:

| SO | Field (giá trị mặc định) | Runtime implement |
|---|---|---|
| `KnightSlimePetSO` | `int bonusPerKill = 1`, `GameObject swallowOrbVfx` | `IPetKillRewardBonus` |
| `RedPhoenixPetSO` | `GameObject reviveVfx` | `IPetDeathGuard` (1 lần, reset ở `BeginRun`) |
| `FrostFoxPetSO` | `int powerBonus = 10`, `GameObject shieldVfx` | `IPetEnterTalent`, `RunsEveryPhase = false` |
| `MiniReaperPetSO` | `int killCount = 3`, `GameObject soulVfx`, `float soulFlyDuration = 0.5f` | `IPetEnterTalent`, `RunsEveryPhase = true` |
| `MushroomBuddyPetSO` | — | `IPetSneakShotGuard` |
| `DominanceDragonPetSO` | `int enemyPowerReduction = 5`, `GameObject playerBuffVfx` | `IPetEnterTalent`, `RunsEveryPhase = true` |
| `IceScorpionPetSO` | `EnemyRangedAttackConfig shot`, `float fallbackHitDelay = 0.3f` | `IPetTrapShooter` |
| `LuckyCatPetSO` | — | `IPetAmbushGuard` |

  - `[CreateAssetMenu(menuName = "HeroTower/Pet/<Tên>")]` cho mỗi SO.
  - `static class MiniReaperTargeting { static List<int> Pick(IReadOnlyList<Vector2> positions, Vector2 playerPos, int count, System.Random rng); }`: trả index của tối đa `count` phần tử gần nhất theo khoảng cách thẳng. Bằng nhau thì xáo bằng `rng`. Lọc loại trừ làm **trước** khi gọi (ở `RunAsync`).
  - `static class DragonMath { static int ReducePower(int power, int amount) => Mathf.Max(1, power - amount); }`.

- [ ] **Step 1: Viết `PetTalentTests`**
  - `Pick_ReturnsNearestByStraightDistance`: player (0,0), vị trí `[(5,0), (1,1), (0,3), (2,0)]`, count 3 → tập index `{1, 3, 2}`.
  - `Pick_FewerThanCount_ReturnsAll`: 2 vị trí, count 3 → 2 index.
  - `Pick_Empty_ReturnsEmpty`.
  - `Pick_TieUsesRng`: 2 vị trí cách đều, count 1, seed khác nhau → mỗi kết quả đều thuộc tập 2 index (không throw).
  - `ReducePower_FloorsAtOne`: `ReducePower(3, 5) == 1`, `ReducePower(10, 5) == 5`, `ReducePower(1, 5) == 1`.
  - `Knight_BonusPerKill_FromAsset`: tạo SO, `CreateTalent()` là `IPetKillRewardBonus` với `BonusPerKill == 1`.
  - `Phoenix_OnceThenResetOnBeginRun`.
  - `Frost_FirstPhaseOnly_ReaperAndDragon_EveryPhase` (kiểm `RunsEveryPhase`).
  - `EachSO_CreatesTalentWithExpectedHook`: 8 SO, mỗi cái `CreateTalent()` implement đúng interface theo bảng.
- [ ] **Step 2: Chạy → FAIL.**
- [ ] **Step 3: Viết 8 SO + runtime + 2 helper.** Logic `RunAsync` của 3 talent vào trận theo spec §3.1:
  - **Frost:**
    - `actor.PlayAnimAsync(Skill)` song song VFX khiên (nếu có);
    - xong thì `ctx.Player.SetPower(ctx.Player.CurrentPower + powerBonus)`.
  - **Reaper:**
    - lọc `ctx.Enemies`: bỏ `BossEntity`, `BomberEntity`, `!IsActive`;
    - `Pick` lấy mục tiêu; không có mục tiêu thì return luôn (không anim);
    - anim `Skill`; mỗi mục tiêu: VFX hồn bay về player (nếu có); `sum += enemy.Power`; giết qua đường defeat thường (builder dùng cách Divine Sword đang giết quái từ xa trong `BoosterManager`: `OnDefeated` + `PlayDieAsync`; `KillSource` mặc định Combat);
    - cuối cùng `SetPower(+sum)`.
  - **Dragon:**
    - anim `Skill`;
    - mỗi trap trong `ctx.Traps` có `IsBomb`: `await PlayInteractVisualAsync` → `Collect()`, **không** đụng power player;
    - mỗi enemy active (gồm Boss): `SetRuntimePower(DragonMath.ReducePower(...))` + hiện số giảm (mẫu `PlayEnemyLossAsync` của `RelicManager`);
    - VFX buff player (nếu có).
  - **Dragon `IdleExtra`:** do `PetController` lo (Task 4), không nằm trong talent.
- [ ] **Step 4: Chạy → PASS.**
- [ ] **Step 5: Báo file, user commit.**

---

### Task 4: `PetController` + gắn vào player + bắt đầu lượt + cổng tutorial + asset

**Files:**
- Create: `Assets/_Game/Scripts/Gameplay/Pet/PetController.cs` (implement `IPetActor`)
- Create: `Assets/_Game/Scripts/Gameplay/Pet/PetRangedShooter.cs`, hoặc tách helper từ `Gameplay/Entity/EnemyRangedAttack.cs` (spec §10, builder chọn; hành vi quái giữ nguyên)
- Create: `Assets/_Game/Scripts/Gameplay/Level/LevelTutorialGate.cs`
- Modify: `Assets/_Game/Scripts/Gameplay/Player/PlayerController.cs` (`[SerializeField] PetController pet; public PetController Pet => pet;`)
- Modify: `Assets/_Game/Scripts/Manager/GameManager.cs` (`[SerializeField] PetDatabaseSO petDatabase`; trong `StartLevel` sau `_run.BeginRun`)
- Modify: `Manager/Tutorial/WeaponTrapTutorialManager.cs`, `AmbushTutorialManager.cs`, `TeleportTutorialManager.cs`, `LeverTutorialManager.cs`: thêm `public bool HasPendingTutorialForLevel(int levelId)` = `levelId == tutorialLevelId && !DataManager.IsTutorialDone(id)` (tách từ `HasPendingTutorial` private, bỏ điều kiện `IsLevelActive`)
- Asset (qua Editor): `Data/Configs/Pet/PetDatabase.asset` + 8 asset pet (số trong bảng Task 3; tên / rank / giá / mô tả từ sheet; id 7 = `Ice_scorpion`, id 8 = `Lucky_cat`); object `Pet` trong scene gameplay gắn `PetController`, gán vào player và `GameManager.petDatabase`.

**Interfaces:**
- Consumes: Task 1–3.
- Produces:
  - `PetController`:
    - `void BeginRun(PetDataSO data, bool talentsEnabled)`;
    - `void OnPhaseEntered()` (chỉ snap vị trí);
    - `PetRun Run { get; }` (không bao giờ null; không pet = `PetRun.None`);
    - wrapper 1 dòng: `int KillRewardBonus(int killCount)`, `bool BlocksSneakShot`, `bool ShootsTraps`, `bool GuardsAmbush`, `bool TryConsumeDeathGuard()`;
    - `UniTask RunEnterTalentAsync(bool isFirstPhase, PetEnterContext ctx, CancellationToken ct)` (không có talent → `UniTask.CompletedTask`);
    - `bool HasEnterTalent(bool isFirstPhase)`.
  - `static class LevelTutorialGate { static bool HasAnyPending(int levelId, LevelIntroTutorials tutorials, AmbushTutorialManager ambush, PhaseDoorTutorialManager phaseDoor); }`. True nếu một trong các điều kiện sau đúng:
    - `Gameplay.HasPendingTutorial(levelId)`;
    - `Booster.HasPendingUnlockTutorial(levelId)`;
    - WeaponTrap / Teleport / Lever / Ambush `.HasPendingTutorialForLevel(levelId)`;
    - phaseDoor còn chưa xong ở level của nó (builder thêm hàm tương tự cho PhaseDoor, bỏ điều kiện phase).

- [ ] **Step 1: `PetController`.**
  - **`BeginRun`:**
    - huỷ visual cũ;
    - `data == null` → ẩn, `Run = PetRun.None`;
    - ngược lại → spawn `visualPrefab` (null → không visual, log 1 lần), `Run = new PetRun(data.CreateTalent(), talentsEnabled)`, snap cạnh player.
  - **Đi theo:**
    - `LateUpdate`: SmoothDamp tới `player.position + followOffset` (offset lật theo hướng player);
    - xa hơn `snapDistance` → snap;
    - anim `Move` / `Idle` theo vận tốc.
  - **Anim:**
    - tìm `SkeletonAnimation` trên visual; tên lấy từ `PetAnimNames.Get(role)`;
    - không có → log 1 lần cho mỗi (petId, role) rồi return completed;
    - `PlayAnimAsync` chờ hết track (không loop).
  - **`IdleExtra`:** đếm thời gian idle; nếu `idleExtraInterval > 0` thì chạy anim này rồi về Idle.
  - **Thắng:** nghe event thắng màn phía gameplay (builder chọn, spec §10) → `Win` loop. Pet là object gameplay, không phải UI.
  - **Bắn:** `ShootAsync` aim + bắn bằng config `IceScorpionPetSO.shot` qua `PetRangedShooter`. `shot` null hoặc không có projectile → `UniTask.Delay(fallbackHitDelay)`.
- [ ] **Step 2: `LevelTutorialGate` + 4–5 hàm `HasPendingTutorialForLevel`.** Hàm private cũ gọi lại hàm mới để không trùng logic.
- [ ] **Step 3: `GameManager.StartLevel`.**
  - Sau `_run.BeginRun(...)`:
    - lấy `petDatabase?.Find(DataManager.Instance?.PetCollection.EquippedPetId)`;
    - id khác rỗng mà `Find` null → `LogWarning`, coi như không pet;
    - gọi `player.Pet?.BeginRun(data, !LevelTutorialGate.HasAnyPending(...))`.
  - `StartPhase`: gọi `player.Pet?.OnPhaseEntered()`.
  - Builder kiểm `StartLevel` có chạy ở mọi đường Restart / Replay / Next / Revive-không-reload. Nếu có đường tạo lượt mới mà không qua `StartLevel` thì báo lại trước khi sửa.
- [ ] **Step 4: Tạo asset + object scene qua `eval_file`;** `AssetDatabase.Refresh()`.
- [ ] **Step 5: Recompile, chạy toàn bộ EditMode** → 766 + test Pet mới pass, chỉ 5 fail GraphToMap.
- [ ] **Step 6: Play check nhanh (user):** QA chưa có, nên tạm sửa `equippedPetId` trong `SaveDataEditor` / PlayDataEditor; gắn spine quái vào `visualPrefab` 1 pet; pet đi theo, không lỗi console; không pet thì không có gì hiện.
- [ ] **Step 7: Báo file, user commit.**

---

### Task 5: Hook thụ động — Knight_slime, Mushroom, pet 7, pet 8

**Files:**
- Modify: `Assets/_Game/Scripts/Gameplay/Player/InteractionResolver.cs`
  - `Resolve(MapNode node, int playerPower, IRelicModifierView relics = null, int petBonusPerKill = 0)`;
  - `ResolveCombat` thêm cùng tham số;
  - win: `reward += petBonusPerKill * enemies.Count()`, cộng **sau** modifier Relic.
- Modify: `Assets/_Game/Scripts/Gameplay/Player/PlayerInteractionHandler.cs` (3 lời gọi `Resolve` dòng ~37 / 139 / 165): truyền `_player.Pet != null ? _player.Pet.KillRewardBonus(1) : 0`
- Modify: `Assets/_Game/Scripts/Manager/BoosterManager.cs` (~434, reward kiếm Divine Sword / Last Resort): `+ pet.KillRewardBonus(1)`
- Modify: `Assets/_Game/Scripts/Gameplay/Player/Interaction/RewardRoomInteraction.cs`
  - phản đòn bằng kiếm → +bonus;
  - nhánh `GuardsAmbush` theo spec §3.6.
- Modify: `Assets/_Game/Scripts/Gameplay/State/Player/PlayerRangeAttackState.cs` (`OnEnemyHitAsync` + aim vào `BlockPoint`, spec §3.4)
- Modify: `Assets/_Game/Scripts/Gameplay/Player/Interaction/BowTrapInteraction.cs` (spec §3.5)
- Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/Pet/PetRunTests.cs` (thêm)

**Interfaces:**
- Consumes: `PetController` wrapper (Task 4), `IPetActor` (Task 2).

- [ ] **Step 1: Thêm test `NoPet_KillBonusZero`** (`PetRun.None.KillRewardBonus(1) == 0`) và `KnightSlime_BonusOnePerKill` (talent thật từ `KnightSlimePetSO`). Chạy → PASS ngay nếu Task 2–3 đúng (test chốt hành vi). `InteractionResolver` cần `MapNode` nên kiểm bằng Play test.
- [ ] **Step 2: Knight_slime.**
  - Sửa `InteractionResolver` + 3 caller + BoosterManager + ambush counter.
  - Mỗi lần giết có bonus > 0: `pet.PlayAnimAsync(Skill).Forget()` + VFX orb (nếu có). Gọi ở chỗ quái chết; builder chọn chỗ chung nhất, không gọi trong Resolver (Resolver là hàm dự đoán).
- [ ] **Step 3: Mushroom.**
  - `PlayerRangeAttackState`: nếu `player.Pet.BlocksSneakShot` → aim `pet.BlockPoint`.
  - Trong `OnEnemyHitAsync`: `pet.PlayAnimAsync(Protect).Forget()`, return trước khi trừ power / popup / rung / hurt.
  - `BombHazard` không đổi.
- [ ] **Step 4: Pet 7.**
  - `TryBuildBowTrapApproach`: `if (!(_player.Pet.ShootsTraps || _player.CurrentWeapon == WeaponType.Bow)) return false;`.
  - `FireBowAtTrapAsync`: nếu `ShootsTraps` → `pet.FaceTarget` + `pet.ShootAsync(trapPosition)` + anim `Attack` thay cho `_player.PlayAttackAsync`. Bẫy nổ khi `ShootAsync` xong. Phần sau giữ nguyên.
  - Kiểm nơi gọi `TryBuildBowTrapApproach` / `PlayerMovementController` không còn giả định "đang cầm cung" ở chỗ khác. Bow stand planner chỉ dùng cho combat, không đổi.
- [ ] **Step 5: Pet 8.**
  - Trong `PlayRewardRoomAmbushEnemyInteractionAsync`, sau nhánh `HasSwordEquipped()`, thêm nhánh `GuardsAmbush`:
    - `pet.MoveToGuardPosition(giữa player và enemy)`;
    - `WhenAll(enemy.PlayAttackAsync, pet.PlayAnimAsync(Protect))`;
    - close VFX + delay như nhánh sống;
    - `MarkAmbushResolved()` + `Collect()` + `ResolveAmbushEnemy(enemy, true, killedByPlayer: false)`.
  - Không trừ power.
- [ ] **Step 6: Recompile, toàn bộ EditMode → PASS** (ngoài 5 GraphToMap).
- [ ] **Step 7: Báo file + checklist Play test spec §9 mục 6–9, user commit.**

---

### Task 6: Talent vào trận trong intro

**Files:**
- Modify: `Assets/_Game/Scripts/Gameplay/Level/LevelIntroFlow.cs`
- Modify: `Assets/_Game/Scripts/Manager/GameManager.cs` (nếu cần cấp `PetEnterContext`: hàm `BuildPetEnterContext()`)

**Interfaces:**
- Consumes: `PetController.HasEnterTalent(bool)`, `RunEnterTalentAsync(bool, PetEnterContext, CancellationToken)` (Task 4).

- [ ] **Step 1: `BuildPetEnterContext()`.**
  - Danh sách enemy / trap active của phase hiện tại (builder lấy từ nguồn `RelicManager` / `MapContentTracker` / `LevelLoader` đang dùng để duyệt entity);
  - `IsFirstPhase = CurrentPhaseIndex == 0`.
- [ ] **Step 2: Nhánh tutorial `CompleteIntroWithTutorialsAsync`:** sau khối banner, trước `_player.UnlockInput(LevelFlow)`: `await pet.RunEnterTalentAsync(...)`. Nhánh này đi khi có tutorial nên thực tế pet bị tắt; vẫn gọi cho đúng thứ tự.
- [ ] **Step 3: Nhánh thường `EnableGameplayInputAfterIntroAsync`.**
  - `holdInput = playPhaseBanner || playBattleStart || pet.HasEnterTalent(isFirstPhase)`.
  - Sau banner (hoặc sau `enterTask` nếu không banner) → `await RunEnterTalentAsync` → `_hud.Unlock(PreGameplay)` + `EnableGameplayInput()`.
  - Giữ nguyên thứ tự `RelicManager.RunIdleQueue()` (sau khi mở input).
- [ ] **Step 4: Kiểm 3 đường vào:** `PlayIntroAsync`, `SkipIntro`, `EnableGameplayAfterLevelLoad` (Replay, phase sau) đều đi qua `CompleteIntroForGameplay` → có talent. Nếu phase 2/3 không đi qua `LevelIntroFlow` thì báo lại trước khi sửa.
- [ ] **Step 5: Recompile, toàn bộ EditMode.**
- [ ] **Step 6: Báo file + checklist Play test spec §9 mục 1, 3–5, 11, user commit.**

---

### Task 7: Red_Phoenix

**Files:**
- Modify: `Assets/_Game/Scripts/Manager/GameManager.cs` (`HandleLevelFailed`)
- Modify: `Assets/_Game/Scripts/Gameplay/Level/ReviveFlow.cs` (thêm `RunPetReviveAsync`)

**Interfaces:**
- Consumes: `PetController.TryConsumeDeathGuard()`, `IPetActor.PlayAnimAsync(Revive)`.
- Produces: `ReviveFlow.RunPetReviveAsync(IPetActor pet, GameObject reviveVfx, CancellationToken ct)`.

- [ ] **Step 1: `HandleLevelFailed`.** Đầu hàm, trước `_run.TryLose`:

```csharp
if (player.Pet != null && player.Pet.TryConsumeDeathGuard())
{
    PetReviveAsync(CurrentFlowToken).Forget();
    return;
}
```

  `PetReviveAsync`:
  - `_hudGate.Lock(LevelEnd)` + `_levelTimer.Pause()`;
  - chờ `player.StateMachine.IsState<PlayerDeadState>()` (`UniTask.WaitUntil`, có token);
  - `RelicManager.Instance?.NotifyRevived()` + `EnsureReviveCountdown()`;
  - `await _reviveFlow.RunPetReviveAsync(...)`;
  - `_levelTimer.Resume()` (builder kiểm tên hàm của `_levelTimer`).
  - **Không** gọi `MarkLevelAttemptRevived`, `_run.TryBeginRevive`, analytics, ads.
- [ ] **Step 2: `RunPetReviveAsync`.** Theo `ReviveFromDeathAsync`:
  - lấy `RevivePower` + pending movement;
  - song song `pet.PlayAnimAsync(Revive)` + VFX;
  - `player.Revive(revivePower)`, `SetInputEnabled(false)`, `ShowRevivePowerVFX()`, `_hud.Unlock(LevelEnd)`;
  - **không fade**;
  - delay `PostFadeDelay`;
  - `ReleaseRangeAttackHold` → `ResumePendingMovement` / `ResolveCurrentNode`;
  - `IsRunning` bật / tắt như `RunAsync` để `IsReviveInProgress` đúng.
- [ ] **Step 3: Kiểm 6 nơi raise `LevelFailedEvent`** (spec §3.2): mỗi nơi `SetDeathContext` trước khi raise và `ChangeState(DeadState)` ngay sau, không có await giữa. Nơi nào khác (vd. `ItemCollectInteraction`, `RewardRoomInteraction`, `PlayerInteractionHandler`) → ghi lại, báo user trước khi sửa.
- [ ] **Step 4: Recompile, toàn bộ EditMode.**
- [ ] **Step 5: Báo file + checklist spec §9 mục 10, user commit.**

---

### Task 8: UI chọn pet + QA unlock

**Files:**
- Create: `Assets/_Game/Scripts/UI/Pet/PetSelectPopup.cs` (`PopupUI`)
- Create: `Assets/_Game/Scripts/UI/Pet/PetItemView.cs`
- Modify: `Assets/_Game/Scripts/Manager/UIManager.cs` (`[SerializeField] PetSelectPopup petSelectPopup; public void ShowPetSelectPopup()`, mẫu `ShowCoinShopPopup`)
- Modify: `Assets/_Game/Scripts/UI/HomePanel.cs` (nút Pet → `UIManager.Instance.ShowPetSelectPopup()`)
- Modify: `Assets/_Game/Scripts/QA/QaPanel.cs` (nút "Unlock all pets", "Reset pets")
- Prefab placeholder qua Editor: popup trong canvas `UIManager` (`Main.unity`, cạnh `CoinShopPopup`), `Prefabs/UI/Pet/PetItem.prefab`, nút Pet trên Home.

**Interfaces:**
- Consumes: `DataManager.PetCollection` / `EquipPet` / `UnequipPet` / `UnlockPet`, `PetCollectionChangedEvent`, `PetDatabaseSO` (Task 1).
- Produces:
  - `PetItemView.Bind(PetDataSO data, bool owned, bool equipped, Action<PetDataSO> onEquip, Action onUnequip)`.
  - "Reset pets" cần `DataManager.ResetPetsDebug()` → `PetCollectionRecord.ClearDebug()`. Thêm cả hai trong task này, kèm test `ClearDebug_RemovesAll` trong `PetCollectionRecordTests`.

- [ ] **Step 1: Test `ClearDebug_RemovesAll` → FAIL → viết `ClearDebug` + `ResetPetsDebug` → PASS.**
- [ ] **Step 2: `PetSelectPopup`.**
  - `[SerializeField] PetDatabaseSO database`, `PetItemView itemPrefab`, `Transform content`;
  - `Show` dựng list, nghe `PetCollectionChangedEvent` (OnEnable / OnDisable) để `Refresh()`.
  - Popup chỉ mở ở Home: không đụng `timeScale`.
- [ ] **Step 3: `PetItemView`.** Hiển thị icon, `displayName`, rank, `talentName` + `talentDescription`, `priceLabel`. Nút theo 3 trạng thái (spec §7.6). Chưa sở hữu → nút ẩn, hiện ổ khoá / text "Locked".
- [ ] **Step 4: QaPanel.** Hai nút gọi `DataManager.UnlockPet` cho mọi pet trong database / `ResetPetsDebug`. Database lấy qua `[SerializeField]` trên QaPanel.
- [ ] **Step 5: Prefab + nút qua `eval_file`**, gán reference. Kiểm `git diff` scene (header `--- !u!` không bị xoá ngoài ý muốn).
- [ ] **Step 6: Recompile, toàn bộ EditMode.**
- [ ] **Step 7: Báo file + checklist spec §9 mục 2, user commit.**

---

### Task 9: Kiểm tổng + summary

- [ ] **Step 1:** Toàn bộ EditMode. Báo đúng số pass / fail.
- [ ] **Step 2:** Đưa user checklist đầy đủ spec §9 (Play test 1–12).
- [ ] **Step 3:** Ghi `docs/superpowers/summaries/FeatureChat_Summary_4.md` (đã làm, file chính, còn mở: spine thật, mua pet, analytics pet, PowerBalancer).
