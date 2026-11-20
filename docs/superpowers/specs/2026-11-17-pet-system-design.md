# Pet — Design (2026-11-17)

Chat tính năng, nhánh `relic-system`. Nguồn: sheet "Pet" và "IAP shop" trong `Count and Conquer_Hero Power-Weup.xlsx` (id, tên, giá là demo). Nguyên tắc: `C:\Users\VoTuan\.claude\principles\code-architecture-principles.md`. Brainstorm: `summaries/FeatureChat_Summary_3.md` mục 3 + chat 2026-11-17.

Ký hiệu: **(user chốt)** = user đã quyết trong chat; **(đề xuất)** = mình tự quyết, user kiểm khi đọc.

## 1. Mục đích

Thêm hệ thống Pet: người chơi sở hữu nhiều pet, trang bị 1 pet. Pet đi theo player trong trận và mang 1 talent ảnh hưởng gameplay.

Đợt này **(user chốt)**:
- bản chơi được với **đủ 8 talent** theo sheet;
- khung code tốt để sau này thêm anim, thêm / sửa talent mà không phải sửa lại các chỗ cắm vào gameplay.

Chưa có spine pet. Thiếu anim thì log rồi bỏ qua, gameplay vẫn chạy. User sẽ gắn tạm spine quái để test.

## 2. Mục tiêu / không làm / tránh

**Mục tiêu**
- Save "đã sở hữu / đang trang bị", màn chọn pet đơn giản ở Home, mở khoá pet bằng QA **(user chốt: phương án b)**.
- 8 talent chạy ở **mọi màn** (cả màn 1 phase lẫn multi-phase).
- Pet hiện trong trận, đi theo player, chạy anim theo tình huống. Pet bắn đạn có **aim thật** như cung của player hoặc quái đánh xa **(user chốt)**.
- Logic talent nằm trong class C# thuần, có EditMode test.

**Không làm (đợt này)**
- Mua pet bằng coin / IAP, tab Pet trong shop, gói pet + coin (sheet "Shop Pet"): để đợt sau, khi có product id thật và design.
- Nâng cấp pet, độ hiếm ảnh hưởng chỉ số.
- Đưa pet vào PowerBalancer (`BalanceRelicSession`). Balancer vẫn tính như không có pet.
- Analytics riêng cho pet (vd. param `pet_revive`, pet đang trang bị trong `Level_start`).
- Đổi pet giữa trận.

**Tránh (dù chạy được vẫn coi là hỏng)**
- Gameplay biết tên pet cụ thể (`if (pet.id == "Red_Phoenix")`) ở chỗ cắm hook.
- Pet / talent gọi UI.
- Kẹt tutorial vì pet đổi map.
- Phoenix cứu quá 1 lần trong một lượt chơi, hoặc cứu xong mà vẫn tính thua (`lose_index`, popup Lose, quảng cáo).
- Thiếu spine / anim / đạn làm crash hoặc treo flow.
- Số power dự đoán trước combat (projected power) lệch với số thật nhận được khi có Knight_slime.

## 3. Luật 8 talent

| # | Pet (id tạm) | Nhóm | Luật |
|---|---|---|---|
| 1 | `Knight_slime` | thụ động | +1 power cho **mỗi** quái player tiêu diệt |
| 2 | `Red_Phoenix` | chặn chết | miễn chết 1 lần mỗi lượt chơi |
| 3 | `Frost_fox` | vào trận | +10 power cho player |
| 4 | `Mini_Reaper` | vào trận | diệt 3 quái gần nhất, cộng power của chúng cho player |
| 5 | `Mushroom_buddy` | thụ động | chặn đạn bắn trộm của `Range_enemy` |
| 6 | `Dominance_dragon` | vào trận | phá mọi thùng nổ trong map, −5 power mọi quái (kể cả Boss) |
| 7 | `Ice_scorpion` (tên tạm) | thụ động | pet bắn phá bẫy từ xa, không cần cung |
| 8 | `Lucky_cat` (tên tạm) | thụ động | quái phục kích trong rương không trừ power |

Mọi con số (10, 3, 5, 1) nằm trong asset của từng pet.

### 3.0 Tắt talent ở level có tutorial (user chốt)

- **1 điều kiện chung:** đầu lượt chơi, nếu level hiện tại có **bất kỳ** tutorial nào chờ chạy (Gameplay, Booster unlock, WeaponTrap, Ambush, Lever, Teleport, PhaseDoor…), thì **tắt mọi talent** của pet trong cả lượt đó. Pet vẫn hiện và đi theo player.
- **Lý do:** nhiều tutorial chọn mục tiêu theo nội dung map (bẫy, rương phục kích, quái cho Divine Sword…). Talent đổi map hoặc xoá hình phạt thì tutorial có thể kẹt hoặc dạy sai.
- Builder gom phép kiểm "level có tutorial chờ" vào một hàm duy nhất (vd. trong `LevelIntroTutorials` hoặc helper cạnh nó), dựa trên các `HasPending…` hiện có. Mọi hook của pet đọc cờ "talent tắt" từ `PetController`, không tự kiểm tutorial.
- Đổi lại: người có pet sẽ thấy pet "không làm gì" ở vài level tutorial đầu game. User chấp nhận.

### 3.1 Talent "vào trận" (Frost_fox, Mini_Reaper, Dominance_dragon)

- **Thời điểm (user chốt):**
  - sau banner (multi-phase: Relic Intro + banner phase; màn thường: banner Battle Start);
  - nếu không có banner thì sau tween hiện HUD;
  - luôn trước tutorial và trước khi mở input;
  - input player / camera / HUD bị giữ khoá cho tới khi talent diễn xong.
- **Multi-phase (user chốt):** Frost_fox chỉ chạy ở phase đầu. Mini_Reaper và Dragon chạy lại **mỗi phase**.
- **Level có tutorial chờ:** không chạy (theo §3.0).
- **Phải chạy ở mọi đường vào gameplay:** có camera intro, bỏ qua intro (`SkipIntro`), không intro (`EnableGameplayAfterLevelLoad`: Replay, phase sau…). Chơi lại / Restart là lượt mới nên chạy lại.

**Frost_fox**
- Anim `Upgrade_skill`, VFX khiên trên player.
- `player.SetPower(power + 10)`.

**Mini_Reaper**
- **Chọn mục tiêu (user chốt):** khoảng cách thẳng (world position) từ player tới quái, lấy 3 quái gần nhất. Bằng nhau thì chọn ngẫu nhiên.
- **Loại trừ (đề xuất):**
  - Boss;
  - quái phục kích trong rương (chưa spawn);
  - `BomberEntity`, vì giết nó sẽ làm nổ bom và có thể trúng player;
  - quái không active.
- Ít hơn 3 quái hợp lệ thì diệt hết số có. Không có quái nào thì không chạy anim.
- **Diễn:** anim `Dominance` → mỗi quái hoá luồng sáng tím bay về player (VFX trong asset, trống thì bỏ qua) → quái chết.
- **Player nhận** tổng power **đang hiện** của các quái bị diệt (power lúc chạy, `enemy.Power`, đã gồm override level / thay đổi của Relic) **(đề xuất)**.
- **Quan hệ với Relic:**
  - **(user chốt)** tính như kill thường: quái bị diệt đi qua đường defeat bình thường (`OnDefeated`, `KillSource` mặc định Combat). Relic đếm kill / combo / Energy như khi player tự giết. Không sửa code Relic;
  - **(đề xuất)** phần cộng power **không** qua modifier của Relic (đây là talent của pet, không phải combat).

**Dominance_dragon**
- Anim `Roar_Atk`.
- **Thùng nổ (đề xuất):** mọi `TrapEntity` active có `IsBomb` trong phase hiện tại. Mỗi thùng chạy `PlayInteractVisualAsync` rồi `Collect`. **Không** trừ / cộng power player, kể cả khi có relic Boom Master.
- **Quái:** mọi `EnemyEntity` active trong phase (gồm Boss, Range, Bomber) bị `SetRuntimePower(max(1, power − 5))`. Hiện số power giảm (cách hiện tham khảo `RelicManager`, đoạn `PlayEnemyLossAsync`).
- VFX buff cho player trong asset, trống thì bỏ qua.
- Anim `Idle_Fly2` (ngáp) chạy mỗi 30s lúc idle (khoảng cách nằm trong asset).

### 3.2 Red_Phoenix — miễn chết 1 lần (user chốt)

- **Chỉ cứu khi chết do quái / bẫy**: đường `LevelFailedEvent` → `GameManager.HandleLevelFailed`. Thua do hết giờ thì không cứu.
- **Pet chặn trước khi tính là thua.** Khi Phoenix còn lượt:
  - không gọi `_run.TryLose`;
  - không quảng cáo xen kẽ, không popup Lose;
  - không `MarkLevelAttemptLost`;
  - không bắn event Firebase `Level_fail_N`.
- **Hồi sinh:**
  - player dậy tại chỗ với power = `DeadState.RevivePower` (giống hồi sinh thường);
  - pet chạy anim `Revive` + VFX;
  - player đi tiếp như nhánh chết trong `ReviveFlow.ReviveFromDeathAsync`: `Revive` → `ReleaseRangeAttackHold` → `ResumePendingMovement` / `ResolveCurrentNode`;
  - **không** fade màn hình.
- **Không tính** vào `revive_count`, không gọi `MarkLevelAttemptRevived`, không tốn lượt `maxRevivesPerLevel`.
- **Mỗi lượt chơi 1 lần**, màn multi-phase cũng chỉ 1 lần cho cả màn. Restart / Replay thì có lại.
- Đã dùng rồi thì chết lần sau đi luồng thua bình thường.
- **(đề xuất):**
  - vẫn gọi `RelicManager.NotifyRevived()`, vì về mặt gameplay player đã hồi sinh (Forbidden Power reset bộ đếm như hồi sinh thường);
  - vẫn gọi `EnsureReviveCountdown()` (tối thiểu 30s), cho giống hồi sinh thường;
  - đồng hồ màn dừng trong lúc diễn, chạy lại khi player dậy.
- **Thứ tự sự kiện cần lưu ý:** mọi nơi raise `LevelFailedEvent` đều gọi `SetDeathContext` trước, rồi raise, rồi mới `ChangeState(DeadState)`. Vì vậy luồng Phoenix phải **chờ player vào `PlayerDeadState`** (vd. đợi 1 frame hoặc chờ state) rồi mới gọi `player.Revive(...)` (hàm này return nếu chưa ở DeadState).
- **Tác dụng phụ trước khi Phoenix kịp chặn (đề xuất: chấp nhận):** lúc event được bắn, player đã chạy anim chết, power đã về 0, `PlayerDeadState` đã đổi tốc độ anim. Điều này khớp với sheet ("player đang ngã thì bay lên đứng dậy"), và `player.Revive` trả lại power + `SetTimeScale(1)`. `RelicManager` cũng nghe `LevelFailedEvent` để huỷ kiếm đỏ Last Resort nếu đang chọn mục tiêu: chấp nhận mất kiếm đỏ trong trường hợp hiếm này. Không thêm helper "báo chết" vào 6 chỗ raise.
- **Các nơi raise cần kiểm** (builder đọc từng chỗ):
  - `PlayerAttackState`;
  - `PlayerRangeAttackState`;
  - `PlayerPendingDamageQueue`;
  - `ItemCollectInteraction`;
  - `RewardRoomInteraction`;
  - `PlayerInteractionHandler`.

### 3.3 Knight_slime — +1 mỗi kill

- **Áp cho mọi kill do player gây ra (đề xuất):**
  - combat thường: +1 × số quái trên node;
  - Divine Sword;
  - Last Resort;
  - phản đòn bằng kiếm khi quái phục kích (`KillSource.Ambush`, power gốc 0, vẫn +1).
- **Thứ tự với Relic (đề xuất):** bonus cộng **sau** modifier Relic: `reward = relicReward + 1 × số quái`. Không đổi input của `PreviewKillReward`.
- Không áp cho kill của Mini_Reaper (không thể trang bị cùng lúc, nhưng code không cần phân biệt).
- **Phải vào phần dự đoán:**
  - `InteractionResolver.ResolveCombat` cộng bonus vào `reward`;
  - `BoosterManager` (dòng tính reward sword) cũng cộng.
  - Như vậy projected power = power nhận thật. Builder rà mọi chỗ tính kill reward bằng grep `PreviewKillReward` / `KillSource`.
- Anim `Swallow` (phình rồi thu nhỏ) + VFX viên sáng từ quái bay vào pet, mỗi lần kill.

### 3.4 Mushroom_buddy — chặn đạn bắn trộm (user chốt)

- **Chỉ chặn** đạn bắn trộm của `RangeEnemyEntity` (`PlayerRangeAttackState`, sát thương `RangeAttackDamage`).
- **Không đổi** đạn khi thua combat với quái `attackStyle = Ranged`, vì đó chỉ là hình ảnh của trận thua.
- **Diễn:**
  - quái vẫn thức dậy và bắn;
  - **(đề xuất)** đạn aim vào điểm chặn của pet (`PetBlockPoint`); pet chưa có điểm này thì aim vào player như cũ;
  - lúc trúng: pet chạy anim `Protect`, **không** trừ power, không popup damage, không rung, không anim hurt của player.
- Bom nổ (`BombHazard` → `PlayerPendingDamageQueue`) **không** bị chặn.

### 3.5 Pet 7 — bắn bẫy từ xa (user chốt)

- Bắn **mọi loại bẫy** (`TrapEntity` active), giống cung.
- **Ưu tiên pet hơn cung:** player cầm cung mà có pet 7 thì pet bắn.
- **Ngoại lệ:** level có tutorial chờ (gồm WeaponTrap) thì pet không bắn, player bắn bằng cung như cũ (theo §3.0).
- **Dùng lại luồng `BowTrapInteraction`:**
  - `TryBuildBowTrapApproach`: điều kiện đổi từ "cầm cung" thành "pet bắn được bẫy **hoặc** cầm cung";
  - `FireBowAtTrapAsync`: tách người bắn. Pet bắn thì player đứng idle, pet quay về bẫy, aim, bắn (anim `Attack`), bẫy nổ lúc đạn trúng. Phần sau (Boom Master, `MoveToNodeCenterAsync`, Range Enemy thức dậy) giữ nguyên.
- Thiếu prefab đạn thì bẫy nổ sau `fallbackHitDelay` (trong asset).

### 3.6 Pet 8 — quái trong rương không trừ power (user chốt)

- Trong `RewardRoomInteraction.PlayRewardRoomAmbushEnemyInteractionAsync`:
  - **cầm kiếm** → giữ nguyên phản đòn (kiếm ưu tiên);
  - **không cầm kiếm mà có pet 8** → quái vẫn chui ra; pet đứng chắn giữa player và quái (anim `Protect`); quái chạy anim đánh; player **không** bị trừ power; quái biến mất (`ResolveAmbushEnemy(enemy, true, killedByPlayer: false)`); rương được nhận (`MarkAmbushResolved` + `Collect`) như khi sống sót.

## 4. Ràng buộc từ code hiện có

- **Relic** (`Gameplay/Relic/`):
  - mỗi relic = `RelicDataSO` (abstract, `CreateRuntime()`) + runtime class implement hook interface;
  - chỉ bật ở màn multi-phase (`RelicManager.BeginRun`).
  - Pet **học theo cách chia hook** nhưng là hệ riêng, không đụng code Relic.
- **Quy tắc kill reward:** `InteractionResolver.Resolve(node, power, IRelicModifierView)` trả `PowerDelta` để player áp dụng. Số dự đoán chính là số áp vào.
- **Đạn đánh xa:** `EnemyRangedAttack` (MonoBehaviour) + `EnemyRangedAttackConfig` (mode Projectile / CastProjectile / WorldTargetVFX, quỹ đạo, thời gian bay, VFX trúng).
- **Save:** `PlayerData` có các record con (`LevelAttemptRecord`, `RewardedCoinPackRecord`). Getter `??=` để save cũ vẫn load được. Chỉ `DataManager` gọi hàm sửa.
- **Singleton:** hạn chế thêm mới. `GameManager`, `DataManager`, `RelicManager`, `UIManager` đã có.
- **Intro:** `LevelIntroFlow` (C# thuần, `GameManager` giữ) có 2 nhánh: `CompleteIntroWithTutorialsAsync` và `EnableGameplayInputAfterIntroAsync`.

## 5. Phương án đã cân nhắc

| | Cách | Đánh đổi |
|---|---|---|
| **A (chọn)** | Khung riêng cho Pet: `PetDataSO` + talent C# thuần implement interface hook nhỏ. Gameplay hỏi pet đang trang bị qua interface, không biết pet cụ thể | File ban đầu nhiều hơn C. Thêm talent = thêm SO + class, không sửa chỗ cắm. Test được |
| B | Gắn pet vào Relic như relic cố định | Relic chỉ bật ở multi-phase; bật mọi màn mà giấu chọn relic / panel / Energy dễ lỗi lan sang Relic. 4/8 talent Relic không có hook |
| C | `PetManager` + `switch` enum ở từng chỗ cắm | Nhanh nhất, nhưng mỗi talent mới phải sửa nhiều file gameplay |

User chọn A.

## 6. Hướng phụ thuộc

```
UI: PetSelectPopup / PetItemView / nút Pet ở HomePanel / QaPanel
   ├─→ UIManager (mở popup)
   ├─→ DataManager (đọc sở hữu / trang bị; UnlockPet / EquipPet)
   └─→ PetDatabaseSO (đọc danh sách pet để vẽ)

GameManager ─→ PetController.BeginRun(petData)       (đầu lượt / phase)
            ─→ PetController.TryGuardDeath(...)        (Phoenix)
LevelIntroFlow ─→ PetController.RunEnterTalentsAsync(ctx, token)
Player interactions / states / InteractionResolver / BoosterManager
            ─→ player.Pet (hỏi hook)

PetController (MonoBehaviour mỏng)
   ├─→ PetTalent (C# thuần, tạo từ PetDataSO)
   ├─→ PetVisual (spine, anim theo tên trong asset)
   └─→ PetRangedShooter (aim + đạn, dùng EnemyRangedAttackConfig)
PetTalent ─→ IPetActor (anim / bắn / vị trí, PetController implement)

DataManager ─→ PlayerData ─→ PetCollectionRecord (C# thuần)
```

- Gameplay và Pet **không biết UI**. UI chỉ đọc data / config.
- Pet thuộc về player trong trận. Truy cập qua `PlayerController.Pet`, **không thêm Singleton** (đề xuất).

## 7. Thiết kế

### 7.1 Data — Config

**`Data/SO/Pet/PetDataSO.cs`** (namespace `HeroTower.Pet`, abstract, mẫu `RelicDataSO`)

```csharp
public enum PetRank { Common, Uncommon, Rare, UltraRare, Legendary }

public abstract class PetDataSO : ScriptableObject
{
    public string petId;            // khoá save, không đổi sau khi phát hành
    public string displayName;
    public PetRank rank;
    [TextArea] public string talentName;
    [TextArea] public string talentDescription;
    public Sprite icon;
    public string priceLabel;       // chỉ hiển thị ("20.000", "$8.99"); chưa dùng để mua
    public GameObject visualPrefab; // spine pet; null = không hiện pet nhưng talent vẫn chạy
    public PetAnimNames anims;      // tên anim theo vai trò, trống = bỏ qua
    public abstract PetTalent CreateTalent();
}

[Serializable] public class PetAnimNames
{
    public string idle, move, win;          // vd. Knight_slime: move = "Jump"
    public string skill;                    // Upgrade_skill / Dominance / Roar_Atk / Swallow
    public string protect, attack, revive;
    public string idleExtra; public float idleExtraInterval; // Dragon ngáp mỗi 30s; 0 = tắt
}
```

- Mỗi talent là một subclass có field số liệu riêng, kèm class runtime trong cùng file (mẫu `PowerBoostRelicSO`).
  - Vd. `FrostFoxPetSO { int powerBonus = 10; }`, `MiniReaperPetSO { int killCount = 3; GameObject soulVfx; }`.
  - Pet có đạn (7) thêm `EnemyRangedAttackConfig shot; float fallbackHitDelay`.
- Đặt file trong `Gameplay/Pet/Talents/` (giống `Gameplay/Relic/Effects/`), base `PetDataSO` trong `Data/SO/Pet/`.

**`PetDatabaseSO`**
- `List<PetDataSO> pets` (thứ tự hiển thị);
- `PetDataSO Find(string petId)`.

Asset: `Data/Configs/Pet/PetDatabase.asset` + 8 asset pet với số demo trong sheet. Id 7 / 8 đặt tạm, user đổi sau.

### 7.2 Data — Save

**`Data/Runtime/PetCollectionRecord.cs`** (namespace `HeroTower.Pet`, `[Serializable]`, field `petCollection` trong `PlayerData`, getter `??=`)

- Field: `List<string> ownedPetIds`, `string equippedPetId` (rỗng = không trang bị).
- `bool IsOwned(string id)`.
- `bool Unlock(string id)`: thêm nếu chưa có; trả true nếu có thay đổi.
- `bool Equip(string id)`: chỉ khi đã sở hữu; trả true nếu có thay đổi.
- `void Unequip()`.
- `string EquippedPetId`.

Mặc định chưa sở hữu pet nào **(đề xuất)**.

**DataManager**
- `PetCollectionRecord PetCollection => PlayerData.PetCollection` (chỉ đọc).
- `UnlockPet(id)` / `EquipPet(id)` / `UnequipPet()`: sửa record → `SavePlayerData()` ngay (hành động hiếm, phải giữ được) → raise `PetCollectionChangedEvent`.
- Id không có trong database lúc vào trận (vd. pet bị xoá) thì coi như không trang bị và log warning.

**Event mới** (`Gameplay/GameEvents.cs`):

```csharp
public struct PetCollectionChangedEvent { public string EquippedPetId; }
```

### 7.3 Logic — Talent và hook

**`Gameplay/Pet/PetTalent.cs`** (base C# thuần)
- Giữ data và state của lượt (vd. Phoenix đã dùng chưa).
- `virtual void BeginRun()`: reset state đầu lượt chơi mới.

**`Gameplay/Pet/PetInterfaces.cs`** (mỗi talent implement cái mình cần)

```csharp
public interface IPetEnterTalent      { bool RunsEveryPhase { get; } UniTask RunAsync(PetEnterContext ctx, IPetActor actor, CancellationToken ct); }
public interface IPetKillRewardBonus  { int BonusPerKill { get; } }
public interface IPetDeathGuard       { bool CanGuard { get; } void Consume(); }
public interface IPetSneakShotGuard   { }   // có = chặn
public interface IPetTrapShooter      { }   // có = pet bắn bẫy
public interface IPetAmbushGuard      { }   // có = chặn quái rương
```

- Interface "đánh dấu" rỗng vẫn tốt hơn `bool` trên base, vì talent mới chỉ cần implement thứ nó có.
- Builder được gộp thành property nếu thấy gọn hơn, miễn chỗ cắm không biết pet cụ thể.

**`PetEnterContext`**: player, phase index, danh sách quái / bẫy của phase hiện tại (builder lấy từ nguồn `RelicManager.CollectReachableEnemies` / `MapContentTracker` đang dùng), `isFirstPhase`.

**Phần chọn mục tiêu viết thành hàm thuần** để test:
- `MiniReaperTargeting.Pick(IReadOnlyList<(T item, Vector2 pos)> candidates, Vector2 playerPos, int count, System.Random rng)`;
- `DragonMath.ReducePower(int power, int amount) => max(1, power - amount)`.

**`IPetActor`** (PetController implement; trong test dùng fake)
- `UniTask PlayAnimAsync(PetAnimRole role, CancellationToken ct)`: thiếu anim → log 1 lần cho mỗi role/pet rồi return ngay.
- `UniTask ShootAsync(Vector3 target, CancellationToken ct)`: xong khi đạn trúng (hoặc sau `fallbackHitDelay` nếu thiếu đạn).
- `Vector3 Position`, `Vector3 BlockPoint`.
- `void FaceTarget(Vector3 p)`.
- `void MoveToGuardPosition(Vector3 between)`: pet 8 đứng chắn.

### 7.4 PetController (MonoBehaviour mỏng)

- Đặt trong scene gameplay cạnh player. `PlayerController` có `[SerializeField] PetController pet` + `public PetController Pet => pet`.
- `BeginRun(PetDataSO data, bool talentsEnabled)`, do `GameManager` gọi khi bắt đầu lượt chơi (StartLevel / Restart / Replay). `talentsEnabled = false` khi level có tutorial chờ (§3.0); lúc đó mọi hook trả "không có" nhưng pet vẫn hiện:
  - tạo talent mới;
  - spawn `visualPrefab` (đổi pet thì huỷ visual cũ);
  - đặt cạnh player.
  - `data == null` → ẩn, mọi hook trả "không có".
- Phase mới: chỉ đặt lại vị trí, **không** reset talent (Phoenix tính cả màn).
- **Hook cho gameplay**, mỗi cái 1 dòng:
  - `int KillRewardBonus(int killCount)`;
  - `bool BlocksSneakShot`;
  - `bool ShootsTraps`;
  - `bool GuardsAmbush`;
  - `bool TryConsumeDeathGuard()`;
  - `UniTask RunEnterTalentsAsync(PetEnterContext ctx, CancellationToken ct)`.
- **Đi theo player:**
  - bám điểm offset phía sau player bằng SmoothDamp, quay mặt theo hướng di chuyển;
  - xa quá ngưỡng (teleport, đổi phase) thì snap tới;
  - anim `move` khi di chuyển, `idle` khi đứng.
  - Kích thước 40% player chỉnh ở prefab.
- **Thắng:** nghe event thắng màn hiện có (builder chọn event mà `WinPopup` / `LevelResultPresenter` đang dùng phía gameplay) → anim `win` lặp.
- **Thời gian:** anim và di chuyển theo scaled time.
- **`PetRangedShooter`:** tách logic aim / bắn của `EnemyRangedAttack` thành dạng dùng lại được cho pet. Builder chọn: dùng chung component hoặc tạo component pet gọi cùng helper. Giữ nguyên hành vi của quái.

### 7.5 Chỗ cắm vào gameplay

| Chỗ | Thay đổi |
|---|---|
| `GameManager` (bắt đầu lượt) | `player.Pet.BeginRun(petDatabase.Find(DataManager.PetCollection.EquippedPetId))`. `[SerializeField] PetDatabaseSO petDatabase` |
| `GameManager.HandleLevelFailed` | Đầu hàm: `if (player.Pet.TryConsumeDeathGuard()) { PetReviveAsync(...).Forget(); return; }`. Luồng này nằm trong `ReviveFlow` (thêm `RunPetReviveAsync`) hoặc class nhỏ cạnh nó, theo §3.2 |
| `LevelIntroFlow` | Ở cả 2 nhánh, sau banner và trước tutorial / mở input: `await player.Pet.RunEnterTalentsAsync(...)`, trừ khi có tutorial gameplay chờ. Nhánh không banner hiện mở input ngay → nếu pet có talent vào trận thì phải giữ khoá cho tới khi xong |
| `InteractionResolver.ResolveCombat` | Thêm tham số `int killBonusPerEnemy = 0` (hoặc view nhỏ cho pet): `reward += bonus × số quái`. Caller (`PlayerInteractionHandler` ×3) truyền `player.Pet.KillRewardBonus`. PowerBalancer không truyền nên không đổi |
| `BoosterManager` (reward Divine Sword / Last Resort) | Cộng bonus pet |
| Ambush phản đòn bằng kiếm | Cộng bonus pet (builder tìm chỗ cộng power trong `PlayRewardRoomAmbushCounterAsync`) |
| `PlayerRangeAttackState.OnEnemyHitAsync` | `BlocksSneakShot` → pet `Protect`, bỏ damage. Aim vào `BlockPoint` |
| `BowTrapInteraction` | Điều kiện + người bắn theo §3.5 |
| `RewardRoomInteraction` | Nhánh pet 8 theo §3.6 |

Pet hiện / ẩn trong cutscene Time-Up, Relic Intro, popup: giữ đơn giản, pet là object trong map như player, không ẩn riêng **(đề xuất)**.

### 7.6 UI

**Nút "Pet" trên `HomePanel`** → `UIManager.ShowPetSelectPopup()`.

**`UI/Pet/PetSelectPopup : PopupUI`**
- Danh sách `PetItemView` theo `PetDatabaseSO.pets`.
- Nghe `PetCollectionChangedEvent` để vẽ lại.

**`PetItemView`**
- Hiện: icon, tên, rank, tên + mô tả talent, `priceLabel`.
- Trạng thái:
  - chưa sở hữu → khoá, không có nút mua;
  - đã sở hữu → nút "Trang bị";
  - đang trang bị → nút "Bỏ trang bị".
- Bấm → `DataManager.EquipPet` / `UnequipPet`.

**`QaPanel`**
- Nút "Unlock all pets" → `DataManager.UnlockPet` cho mọi pet trong database.
- (Tuỳ chọn) nút "Reset pets".

**Prefab placeholder** (Image, TMP, Button), tạo qua Editor (Unity CLI `eval_file`), không sửa tay YAML. Có design thì làm lại prefab, code giữ nguyên.

## 8. Giữ nguyên hành vi

- Không trang bị pet → game chạy **y hệt** hiện tại (mọi hook trả "không có", intro không thêm chờ).
- Relic, PowerBalancer, analytics `Level_start` / `Level_end`, hồi sinh từ popup: không đổi.
- Cung bắn bẫy khi không có pet 7: không đổi.

## 9. Kiểm tra

**EditMode**
- `PetCollectionRecordTests`:
  - unlock / equip (chưa sở hữu thì không equip được) / unequip;
  - save cũ thiếu field → record rỗng.
- Talent:
  - Phoenix 1 lần / lượt, `BeginRun` reset;
  - Knight_slime bonus × số quái;
  - Frost chỉ phase đầu, Reaper / Dragon mỗi phase;
  - `MiniReaperTargeting.Pick` (gần nhất theo khoảng cách thẳng, ít hơn 3, loại trừ);
  - `DragonMath.ReducePower` (min 1).
- `InteractionResolver` có bonus: `PowerDelta` = power quái + bonus × số quái.
- Chạy toàn bộ EditMode (chuẩn hiện tại 766/771, 5 fail GraphToMap có sẵn).

**Play test** (gắn tạm spine quái làm pet)
1. Không pet: chơi 1 màn thường + 1 màn multi-phase, không khác trước.
2. QA unlock → Home → Pet → trang bị từng pet; thoát app mở lại vẫn giữ.
3. Frost_fox: vào màn power +10; multi-phase chỉ phase 1.
4. Mini_Reaper: 3 quái gần nhất (thẳng) chết, player cộng đúng; không đụng Boss / Bomber; mỗi phase.
5. Dragon: thùng nổ biến mất, player không mất máu; mọi quái −5 (min 1), kể cả Boss; mỗi phase.
6. Knight_slime: power dự đoán = power nhận; Divine Sword cũng +1.
7. Mushroom: đi ngang Range_enemy, quái bắn, pet chặn, không mất power; thua combat với quái Ranged vẫn thua.
8. Pet 7: có / không cung đều do pet bắn; bẫy gai / kẹp cũng bắn.
9. Pet 8: rương có quái, không kiếm → không mất power, nhận đồ; có kiếm → phản đòn như cũ.
10. Phoenix: chết do quái → dậy tại chỗ, không popup / ads; chết lần 2 → popup Lose bình thường; hết giờ → thua bình thường; Restart → có lại; `Level_end` có `revive_count` không tính lần pet.
11. Level có tutorial (Gameplay, WeaponTrap, Ambush, Booster…): mọi talent tắt, pet vẫn đi theo, tutorial không kẹt.
12. Thiếu anim / đạn: chỉ có log, flow không treo.

## 10. Để builder tự quyết

- Tên file / class phụ, chia file trong `Gameplay/Pet/`.
- Cách tách aim / bắn của `EnemyRangedAttack` để pet dùng lại (§7.4).
- Lấy danh sách quái / bẫy của phase cho `PetEnterContext`.
- Event thắng màn để pet chạy anim `win`.
- Chia bước code (gợi ý: Data + save + QA + UI chọn → PetController đi theo + anim → từng nhóm talent).
