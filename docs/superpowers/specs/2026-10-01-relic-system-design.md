# Relic System + Multi-Phase Contract — Design Spec

- **Ngày:** 2026-10-06 — **Revision 7** (Power Sacrifice tự động theo vùng, Last Resort dùng kiếm đỏ của booster Divine Sword, feedback trừ Power của relic, hàng đợi Idle có khoá)
- **Trạng thái:** Rev 6 đã code (GĐ1 + GĐ3). Rev 7 chờ duyệt — thay D10, dòng 05/12 của §4.4, §6.4, §6.6, §12; thêm D26–D30 và §6.7. Không còn TBD.
- **Nguồn (source of truth theo thứ tự ưu tiên):** Quyết định team đợt 7 (2026-10-06, Rev 7) > Quyết định team đợt 4–6 > GD Q&A đợt 3 > GD Q&A đợt 2 > GD "Rule 7 – Relic system" > `Hero_War_Multi_Phase_Relic_System_GDD_v2.docx`.
- **Code gốc:** `Assets/_Game/Scripts` (Unity 2022.3.62f2, UniTask, DOTween, Odin, EventBus).

---

## 1. Scope

### Trong scope
- Relic Core: Energy, Choose Relic popup, Relic pool/eligibility, Reroll, Relic Book (persistent), Current Relics panel, Energy Ring.
- Framework hiệu ứng Relic (Strategy + Modifier pipeline + Event commit) và 14 relic.
- **Phase contract tối thiểu** (event + content tracking theo phase) để relic reset theo phase hoạt động đúng ngay khi Multi-Phase được làm.

### Ngoài scope
- **Full Multi-Phase Level** (Main Target, Door chuyển phase, camera, Inter Ads mỗi phase) — spec riêng `specs/2026-10-02-multi-phase-level-design.md`, giai đoạn 2.
- **`GodGuidesPathfinder`** — system không còn dùng và sẽ bị remove. Relic **không** tích hợp, không mô phỏng, không có `CloneForSimulation()`.
- **Node có nhiều enemy** — scope giả định mỗi combat node có đúng 1 enemy (xem §6.1).

### Tiêu chí thành công
1. Power hiển thị (projected) luôn khớp Power thực nhận khi có relic.
2. Preview gọi bao nhiêu lần cũng không làm đổi state relic.
3. Thêm relic mới = thêm 1 file (SO + Runtime), không sửa luồng combat/item.
4. **Mọi nguồn kill** đi qua cùng một semantic Relic Kill — không nguồn nào bị bỏ sót.
5. Logic Energy/eligibility/pipeline test được bằng EditMode, không cần Play Mode.

---

## 2. Quyết định đã chốt

| # | Quyết định |
|---|---|
| D1 | Pattern: **Strategy** (1 runtime class / relic) + **Modifier pipeline** theo thứ tự nhận + **EventBus** cho trigger. **Không dùng Decorator.** |
| D2 | Peek/Commit tách ở **tầng API pipeline** (`Preview…` / `Commit…`). Relic viết công thức 1 lần trong Modifier thuần; state chỉ đổi trong Event listener. |
| D3 | `RelicDataSO` bất biến (config). Mỗi lần nhận relic tạo instance `RelicRuntime` mới chứa state. Revive giữ, Restart bỏ. |
| D4 | `RelicRuntime` **không** là base class nhiều virtual. Tách theo vai trò: Instant / Charged Action / Modifier / Event (§4.3). |
| D5 | Kill semantic: **mỗi enemy bị defeat = 1 Kill**. Scope: 1 enemy / node. |
| D6 | Pool: cả 14 relic mở từ đầu; `LevelConfigSO` có `RelicPoolSO` override tuỳ chọn (thay thế hoàn toàn base pool). |
| D7 | Eligibility stateless, nhận context; mechanic còn lại lấy từ `MapContentTracker` (không quét map). Xét **phase hiện tại hoặc phase kế tiếp**. |
| D8 | Không có cờ `Blocked` lưu trữ — trạng thái chặn được suy ra lại ở mỗi lần nhận Energy. |
| D9 | Instant relic (Power Boost, vay của Forbidden Power) chạy đồng bộ, không qua async flow. |
| D10 | *(Rev 7)* Chỉ **Last Resort** là charged relic: add relic ngay khi chọn, giữ 1 **charge**. Có target hợp lệ → kích hoạt kiếm đỏ ngay (bắt buộc, không Cancel). Không có target → giữ charge, tự kích hoạt ở lần Idle đầu tiên có target (§6.6). Power Sacrifice **không** còn là charged (D26). |
| D11 | Event riêng cho Relic, **không tái dùng** `EnemyDefeatedEvent` / `ItemCollectedEvent`. |
| D12 | Round sau **mỗi** modifier (0.5 làm tròn lên), kết quả cuối là số nguyên. |
| D13 | Relic Kill = **mọi nguồn**: combat (Enemy/Range/Bomber/Boss), Divine Sword, Last Resort, **Ambush trong rương khi player cầm kiếm hạ enemy** (GD xác nhận lại, thay quyết định đợt 4; Rev 8: enemy đánh player rồi biến mất / player chết → không phải kill). Commit kill đi qua **một điểm hội tụ duy nhất**: `EnemyEntity.OnDefeated` (§6.1). |
| D14 | Boom Master **đảo dấu** giá trị Power của Boom (âm → dương). Không có `%` bonus. |
| D15 | Reroll: tối đa **1 lượt Coin (200) + 2 lượt Rewarded Ads / Run**; reset khi bắt đầu Run mới. Cách tính lượt Ads thay Coin khi thiếu Coin là **config** (§7.3). |
| D16 | Forbidden Power đếm "round" = **mỗi node có tương tác** (kết quả resolve ≠ `Empty`, gồm cả Lever/Teleport/Key) mà user bấm tới. Node trống / chỉ có Coin không tính. **Mỗi node chỉ tính 1 lần** (vd Teleport bấm lại không tính thêm). Debt trả khi player **về Idle sau tương tác thứ 5**. |
| D17 | Lucky Step chỉ đếm node **cộng/trừ Power**: Combat thắng, Item (Buff/Debuff/Multiplier/Weapon), Reward Room có phần thưởng Power. **Không** tính Key, Coin, Lever, Teleport, node trống. x2 áp lên **lượng Power thực nhận** của node đó, stack theo thứ tự nhận với các relic khác. |
| D18 | Icon relic bay giữa màn hình → Relic Tab khi **nhận** (mọi relic) và khi **Charged relic được dùng** (*Rev 7:* chỉ Last Resort — Power Sacrifice tác dụng ngay lúc nhận nên chỉ bay 1 lần khi nhận). Relic bị động proc không bay icon. |
| D19 | `energyTier` là data field trên `EnemyDataSO`; dev điền tay trong Unity theo Character sheet của GD. |
| D20 | "Nhận Weapon" (Weapon Chain, Weapon Upgrade) = **mọi nguồn**: Weapon trên map, Weapon trong Reward Room, Weapon trong End Room. |
| D21 | Kill Combo = **x2** ở kill thứ 4 (field SO, đổi được). |
| D22 | Reroll `coinFallbackAdMode` mặc định = **`ReplacesCoinSlot`** (đổi sang `ConsumesAdSlot` bằng asset, không sửa code). |
| D23 | Item **Ads** (`RequireRewardedAd`): **chỉ khi player xem Ads thành công và thực nhận** thì giá trị đi qua Item Amplifier (x1.5) và tính là node Power cho Lucky Step. Không xem / xem thất bại → không áp dụng, không đếm. Eligibility của Item Amplifier vẫn **không** tính item Ads là "còn Item" (GD Q2). |
| D25 | **Kill không điểm** (`BaseReward = 0`, vd Ambush): **chỉ cộng Energy** theo tier. Không qua modifier, không đổi state relic nào (Kill Combo không đếm, Weapon Chain giữ buff, Power Growth/Power Master/First Blood/Risk Rebound không tính) — hiệu ứng dành cho kill **có điểm** tiếp theo. Kill có điểm (`BaseReward > 0`) đi qua đầy đủ. |
| D24 | Weapon Upgrade: Weapon đầu tiên của phase **luôn dùng lượt** kể cả khi Power = 0 (0 cũng là điểm; data thực tế config > 0). |
| D26 | *(Rev 7)* **Power Sacrifice tự động khi nhận:** player −`Round(P × 20%)` (Power ≥ 1); **mọi** `EnemyEntity` active (Enemy, Range, Bomber, Boss, MiniBoss) trên các node **player có thể đến** — đúng tập node đang hiện vòng sáng (`MapReachability.Build(player.CurrentNode)`, bỏ node hiện tại, chỉ node `IsInteractable`) — bị `Power = max(1, Round(Power × 50%))`. Không có enemy nào → **vẫn trừ 20%** của player (người chơi tự tính toán). Không targeting, không charge. |
| D27 | *(Rev 7)* **Last Resort = kiếm đỏ:** dùng lại luồng booster Divine Sword (hover / tap / kiếm rơi / enemy chết / player vào node / reward / event defeat trễ / Princess) với object kiếm đỏ riêng, bước mở đầu: trừ cost → hạt bay từ số Power của player tới kiếm đỏ, kiếm fade 0 → 100% trong 1s. Kill tính `KillSource.LastResort`. Không tiêu booster/coin/ads, không raise `BoosterActivatedEvent` / `DivineSwordTargetSelectedEvent`. |
| D28 | *(Rev 7)* Target của **cả booster Divine Sword và Last Resort**: node **kề** có đường đi hợp lệ, chứa enemy **mọi loại** (Enemy, Range Enemy, Bomber, Boss/MiniBoss). Sửa lỗi booster kiếm đang bỏ sót Range Enemy. |
| D29 | *(Rev 7)* **Feedback trừ Power — chỉ cho relic:** mỗi lần relic trừ Power (cost Power Sacrifice, cost Last Resort, Debt Forbidden Power, enemy bị giảm 50%) → VFX debuff + chữ `−số` bay lên trên đối tượng. Phần cộng của node và phần trừ của relic là **2 nhịp riêng** (Debt Forbidden trừ ở Idle, sau khi cộng của node thứ 5 đã hiển thị xong). Bomb / Debuff / Trap / Ambush giữ nguyên hiển thị cũ. |
| D30 | *(Rev 7)* Last Resort: charge tiêu ngay khi trả cost (bước mở đầu). Bị huỷ giữa chừng (Restart, Home, đổi phase, player chết) → **không hoàn** charge/Power. |

---

## 3. Kiến trúc thành phần

```
Data/SO/Relic/
  RelicDatabaseSO        14 RelicDataSO + config chung (Energy max, Max relic, tier→energy, reroll coin cost, max RV reroll)
  RelicDataSO (abstract) relicId, icon, name, description, category, requiredMechanic, CreateRuntime()
  <Relic>SO : RelicDataSO   tham số riêng từng relic (cùng file với Runtime)
  RelicPoolSO            danh sách relic override cho level đặc biệt

Gameplay/Relic/          (C# thuần, không MonoBehaviour)
  RelicRuntime (abstract)   Data, Id — không hook
  Role interfaces (§4.3)
  Effects/<Relic>Relic.cs   14 class (SO + Runtime cùng file)
  RelicRunState             owned relics theo thứ tự nhận, Energy, reroll budget, pipeline Preview/Commit
  RelicEligibility          static, stateless
  RelicRoller               static, nhận System.Random
  RelicMechanic             [Flags] enum
  KillSource                enum
  MapContentTracker         đếm mechanic còn lại của map hiện tại (do MapController sở hữu)
  PhaseContentScanner       quét tĩnh mechanic của config phase kế (map chưa load)

Manager/
  RelicManager : Singleton<RelicManager>   orchestration: nghe event, Energy, gate popup/targeting, reroll, Book

UI/Relic/
  RelicChoosePopup, RelicCard, RelicBookPanel, RelicBookSlot,
  CurrentRelicsPanel, RelicTabButton, EnergyRingView, RelicDebtCountdownView, RelicIconFlyView
```

| Thành phần | Trách nhiệm | Không làm |
|---|---|---|
| `RelicDataSO` + subclass | Config bất biến + `CreateRuntime()` + format mô tả theo Current Power | Giữ state runtime |
| `RelicRuntime` + role interfaces | Công thức (Modifier thuần), state (Event), action | Gọi `SetPower`, đụng UI |
| `RelicRunState` | Thứ tự relic, Energy, reroll budget, dispatch pipeline/event | Phụ thuộc Unity scene |
| `RelicEligibility` / `RelicRoller` | Rule 7 | Giữ state |
| `RelicManager` | Keo dán: event → state → UI, áp delta Power qua `PlayerController.SetPower` | Chứa công thức relic |

---

## 4. Mô hình Relic

### 4.1 Data
```csharp
public abstract class RelicDataSO : ScriptableObject
{
    public string relicId;              // stable string id — dùng cho save
    public Sprite icon;
    public string displayName;
    public string description;          // có placeholder {X} cho giá trị tính từ Current Power
    public RelicCategory category;
    public RelicMechanic requiredMechanic;  // None = không điều kiện
    public abstract RelicRuntime CreateRuntime();
    public virtual string FormatDescription(int currentPower) => description;
}
```
Backend chỉ lưu % config; UI hiển thị số nguyên đã tính từ Current Power (vd Power Boost hiện "+150").

### 4.2 Runtime
`RelicRuntime` chỉ có `Data`, `Id`. Mọi state (counter, flag, debt, charge) nằm trong field của instance runtime, không nằm trong SO.

### 4.3 Role interfaces
```csharp
// Instant — sync, không fail
interface IRelicInstantEffect { RelicPowerChange Apply(in RelicActionContext ctx); }

// Charged action — Last Resort (Rev 7). Resolve thuần (tính cost), ConsumeCharge đổi state.
// Luồng chọn target / kiếm đỏ nằm ở BoosterManager (D27), không nằm trong relic.
interface IRelicChargedAction
{
    int Charges { get; }
    ChargedOutcome Resolve(int playerPower, int targetPower);
    void ConsumeCharge();
}

// Enemy power effect — Power Sacrifice (Rev 7). Thuần: Power mới của 1 enemy.
interface IRelicEnemyPowerEffect { int ModifyEnemyPower(int power); }

// Modifier — THUẦN: đọc state, không ghi
interface IKillRewardModifier       { int ModifyKillReward(int value, in KillContext ctx); }
interface IItemValueModifier        { PowerValue ModifyItemValue(PowerValue value, in ItemContext ctx); }        // item trên map
interface IRewardRoomPowerModifier  { PowerValue ModifyRewardRoomPower(PowerValue value, in NodeContext ctx); }  // phần thưởng Power của Reward Room
interface IBombValueModifier        { int ModifyBombDelta(int delta, in BombContext ctx); }                      // delta âm = damage

// Event — CHỈ ghi state
interface IOnEnemyKilled      { void OnEnemyKilled(in KillContext ctx); }
interface IOnWeaponReceived   { void OnWeaponReceived(in WeaponContext ctx); }       // mọi nguồn Weapon (D20)
interface IOnItemApplied      { void OnItemApplied(in ItemContext ctx); }
interface IOnNodePowerEffect  { void OnNodePowerEffect(in NodeContext ctx); }        // node cộng/trừ Power (Lucky Step, D17)
interface IOnNodeInteracted   { void OnNodeInteracted(in NodeContext ctx); }         // node có tương tác ≠ Empty (Forbidden Power, D16)
interface IOnIdleSettled      { RelicPowerChange OnIdleSettled(); }                  // về Idle sau tương tác (Forbidden Power trả Debt)
interface IOnPhaseEntered     { void OnPhaseEntered(int phaseIndex); }
interface IOnRevived          { void OnRevived(); }
```
`RelicRunState.Add()` phân loại relic vào list theo interface một lần; dispatch không cần type-check.

`PowerValue` phân biệt hai loại giá trị:
- **Additive** (Buff/Debuff/Weapon, Reward Room `Add`): modifier nhân vào `Delta`, giữ dấu, Round mỗi bước.
- **Multiplier** (item Multiplier, Reward Room `Multiply`): modifier nhân vào `Factor` (vd x2 × 1.5 × 2 = x6), Power được Round **một lần** khi áp dụng.

`KillContext` gồm `Enemy`, `BaseReward`, `EnergyTier`, `PhaseIndex`, `Source` (`KillSource`: Combat, DivineSword, LastResort, Ambush), `IsRewarded => BaseReward > 0`.

### 4.4 Bảng 14 relic

| # | Relic | Vai trò | Logic | Mechanic | Ghi chú |
|---|---|---|---|---|---|
| 01 | Power Boost | Instant | `X = Round(P × 150%)`, `P += X` | None | |
| 02 | Power Growth | Kill Mod + OnKilled | reward `+= 10·2^(n−1)`, n = 1..5, hết sau kill 5 | Enemy | |
| 03 | Power Master | Kill Mod + OnKilled + OnPhaseEntered | kill 1/2/3 của phase: `+Round(value × 10/20/30%)` | Enemy | `value` = giá trị đang chạy trong pipeline |
| 04 | Forbidden Power | Instant + OnNodeInteracted + OnIdleSettled + OnRevived | vay: `Borrowed = P`, `P += Borrowed`; đếm **5 node có tương tác khác nhau** (D16); về Idle sau node thứ 5: `P = max(1, P − Borrowed×3)`; Revive reset bộ đếm về 5 và xoá danh sách node đã đếm | None | UI đếm ngược dưới chân |
| 05 | Power Sacrifice | Instant + Enemy Power Effect *(Rev 7)* | Khi nhận: `P −= Round(P × 20%)` (≥ 1); mọi enemy trên node player có thể đến: `power = max(1, Round(power × 50%))` | Enemy | D26. Gồm cả Boss. Không có enemy vẫn trừ 20% |
| 06 | Kill Combo | Kill Mod + OnKilled | kill thứ 4: `Round(value × 2)`, reset 0 | Enemy | D21 |
| 07 | First Blood | Kill Mod + OnKilled + OnPhaseEntered | kill đầu mỗi phase: `Round(value × 2)` | Enemy | |
| 08 | Weapon Chain | Kill Mod + OnWeaponReceived + OnKilled | nhận Weapon (mọi nguồn, D20) → kill tiếp theo `Round(value × 1.5)` | Weapon | |
| 09 | Risk Rebound | Kill Mod + OnItemApplied + OnKilled | Negative Item **thực sự trừ Power** → kill tiếp theo `Round(value × 2)` | NegativeItem | |
| 10 | Boom Master | Bomb Mod | Boom vẫn nổ/effect như cũ; delta Power của Boom **đảo dấu**: `−d → +d` | Bomb | Không có `%`. Chỉ áp khi Boom thực sự tác động lên player (trong vùng nổ) |
| 11 | Item Amplifier | Item Mod | Additive `Round(delta × 1.5)` giữ dấu; Multiplier: `factor × 1.5` | Item | Item Ads: áp dụng khi thực nhận (D23); không tính vào eligibility |
| 12 | Last Resort | Charged *(Rev 7)* | `Cost = Round(P × 50%)` (P còn ≥ 1) trừ khi kích hoạt → kiếm đỏ (luồng Divine Sword), target chết, nhận reward qua kill pipeline (`Source = LastResort`) | Enemy | D27, D28, D30. Gồm cả Boss |
| 13 | Weapon Upgrade | Item Mod + RewardRoom Mod + OnWeaponReceived + OnPhaseEntered | Weapon đầu tiên mỗi phase (mọi nguồn, D20): Power nhận từ Weapon đó `Round(value × 2)` | Weapon | D24 |
| 14 | Lucky Step | Kill Mod + Item Mod + RewardRoom Mod + OnNodePowerEffect | node cộng/trừ Power thứ 5 (D17): x2 lượng Power thực nhận (giữ dấu; Multiplier nhân vào factor), reset | None | Key/Coin/Lever/Teleport/node trống không đếm. Item Ads chỉ đếm khi thực nhận (D23) |

"Mechanic" = điều kiện eligible (§7.1). "Relic combat" (cần Enemy) = 02, 03, 05, 06, 07, 12.

---

## 5. Pipeline & Peek/Commit

### 5.1 Luồng
```
PREVIEW (bất kỳ lúc nào, bao nhiêu lần cũng được)
  Combat / Item   : InteractionResolver.Resolve / ResolveItem(…, relics) → RelicRunState.Preview…
  Divine Sword    : BoosterManager → RelicManager.PreviewKillReward(enemy, base, DivineSword)
  Last Resort     : relic CommitAsync → RelicManager.PreviewKillReward(enemy, base, LastResort)
  Reward Room     : PlayerInteractionHandler (phần thưởng Power) → RelicManager.PreviewRewardRoomPower(…)
  Boom            : BombHazard → RelicManager.PreviewBombDelta(−damage)

APPLY
  SetPower(…) tại đúng chỗ đang áp dụng Power hiện nay (không đổi luồng)

COMMIT (sau khi Power thật đã áp dụng)
  Kill   : EnemyEntity.OnDefeated → RelicManager.CommitKill(ctx)         (điểm hội tụ, §6.1)
  Weapon : WeaponReceivedEvent    → IOnWeaponReceived                    (map / Reward Room / End Room)
  Item   : ItemAppliedEvent       → IOnItemApplied
  Node   : NodePowerEffectEvent   → IOnNodePowerEffect                   (Lucky Step)
           NodeInteractedEvent    → IOnNodeInteracted                    (Forbidden Power)
  Idle   : Idle gate OK           → IOnIdleSettled                       (Forbidden Power trả Debt)
```
Vì Modifier thuần, preview và giá trị thật luôn tính từ cùng một state và cùng một hàm. Consumer của Preview: resolve thật, projected power (`CalculateProjectedPower`), Divine Sword reward, Last Resort reward, Reward Room Power, Boom delta.

**Lucky Step trên node nhiều nguồn Power** (vd node có nhiều item): node chỉ tăng counter **1 lần**; nếu node là node thứ 5 thì x2 áp lên **từng** giá trị Power của node đó (mỗi item / phần thưởng đi qua modifier như bình thường).

**Thứ tự bắt buộc ở mỗi nguồn kill:** Preview reward → `SetPower` → `OnDefeated` (Commit). Không commit trước khi preview của chính kill đó đã được tính.

### 5.2 Rounding
- Mỗi modifier: `Round(value × k)` với 0.5 làm tròn lên (số âm: làm tròn theo trị tuyệt đối rồi giữ dấu).
- Thứ tự = thứ tự nhận relic.
- Ví dụ GD: 125 → ×2 = 250 → ×1.5 = 375.

### 5.3 Điều kiện thắng không đổi
`ResolveCombat` vẫn so `playerPower > enemyPower` gốc. Relic chỉ đổi **phần thưởng** (`PowerDelta`). `IsLethal` của item tính **sau** modifier (Item Amplifier / Lucky Step làm debuff nặng hơn).

---

## 6. Energy & Popup

### 6.1 Relic Kill — một semantic cho mọi nguồn hợp lệ
- **Commit kill duy nhất tại `EnemyEntity.OnDefeated`** (bất kể `raiseEvent`). Mọi nguồn kill hiện có đều gọi hàm này:

| Nguồn | Chỗ gọi `OnDefeated` hiện tại | Relic Kill? | Base reward | Reward qua pipeline |
|---|---|---|---|---|
| Combat (Enemy/Range/Bomber/Boss) | `PlayerAttackState.DefeatEntities` | ✅ | enemy power | `InteractionResolver` (đã preview) |
| Divine Sword | `BoosterManager` (sau die anim) | ✅ | `powerReward` hiện có | `RelicManager.PreviewKillReward` trước `SetPower` |
| Last Resort | relic `CommitAsync` | ✅ | enemy power | `RelicManager.PreviewKillReward` |
| Ambush trong rương (Reward Room) | `PlayerInteractionHandler.ResolveAmbushEnemy` | ✅ kill **không điểm** (D25) — **chỉ khi player cầm kiếm hạ enemy** (Rev 8); không kiếm → enemy chỉ OnRemoved + Despawn, không kill | **ép = 0** (player không nhận điểm dù enemy có Power) | Không (chỉ Energy) |

- `OnDefeated` → `RelicManager.CommitKill(enemy, source)` → dispatch `IOnEnemyKilled` + cộng Energy + raise `EnemyKilledEvent` (cho UI/analytics).
- **Ambush:** `ResolveAmbushEnemy` gọi `OnDefeated` trong scope `KillSource.Ambush` → `RelicManager` ép `BaseReward = 0` → chỉ cộng Energy (D25).
- **Rule kill không điểm (D25) nằm ở `RelicRunState`**, không ở từng relic: `PreviewKillReward` trả `baseReward` ngay khi `baseReward <= 0`; `CommitKill` không dispatch `IOnEnemyKilled` khi `!ctx.IsRewarded`. Energy vẫn cộng ở `RelicManager` cho mọi kill.
- `BossEntity` / `BomberEntity` override `OnDefeated` — implementation phải đảm bảo hook chạy cho cả override (gọi `base` hoặc hook riêng); plan phải kiểm tra từng override.
- `KillSource` được truyền bằng context do nguồn đặt trước khi gọi `OnDefeated`, mặc định `Combat`.
- `OnDefeated` chỉ dùng cho defeat thật; dọn map dùng `OnRemoved` — không bị đếm nhầm.
- Guard: node combat có > 1 enemy → `GameLogger.LogWarning` lúc load. Không xử lý thêm.

### 6.2 Energy
- Energy theo tier: I → 1, II → 2, III → 3, IV/Boss → 4.
- `EnemyDataSO.energyTier` (mới, enum I–IV). Dev điền tay theo Character sheet GD. Gợi ý mặc định khi tạo field: Enemy thường I, Range Enemy II, Bomber II, Boss IV.

### 6.3 Gating (D8)
```
OnEnergyGained(gain):
  wasFull = energy == Max
  if ownedCount >= MaxRelics (5):  energy = Max; if wasFull → raise MaxRelicTooltip; return
  energy = min(Max, energy + gain)            // phần dư bị bỏ
  if energy < Max: return
  eligible = RelicEligibility.Collect(...)
  if eligible.Count >= 3:  _pendingPopup = true
  else if wasFull:         raise MaxRelicTooltip
```
- Đổi phase **không** kích hoạt kiểm tra; eligible tăng lại ≥ 3 thì popup mở ở **lần nhận Energy kế tiếp**, khi Idle.
- Đủ 5 relic: Ring giữ Full, nhận thêm Energy → tooltip MAX RELIC, không mở popup.

### 6.4 Idle orchestration
Gate chung cho mọi thứ chờ Idle:
```
player ở Idle && !levelCompleted && !levelFailed && !reviveInProgress
&& không có cutscene/popup khác (Lever camera focus, time-up cutscene, popup đang mở)
```
`reviveInProgress` cần thiết vì `DeadState` vào `PlayerIdleState` **trước khi** fade revive xong (Summary 18 §5).

*(Rev 7)* Gate thêm: không có kiếm nào đang chạy (`BoosterManager.IsDivineSwordActive` — booster hoặc kiếm đỏ), không có trình tự relic đang chạy (Power Sacrifice, Debt), và hàng đợi Idle không đang chạy (khoá — chỉ 1 lượt xử lý tại một thời điểm).

Mỗi lần vào Idle (sau 1 frame cho tutorial kịp đặt cờ), nếu gate OK, xử lý theo thứ tự:
1. **Debt Forbidden Power** (`IOnIdleSettled`): nếu tới hạn → khoá input → trừ Power → chờ feedback (§6.7) xong → mở input → kiểm tra lại gate, đi tiếp bước 2.
2. **Relic Choose Popup** (`_pendingPopup`, kiểm tra lại eligible ≥ 3) → mở rồi **dừng**.
3. **Last Resort đang giữ charge** + có target hợp lệ (D28) → chạy kiếm đỏ (§6.6) rồi **dừng**.

Tutorial (`LeverTutorialManager`, `TeleportTutorialManager`, `WeaponTrapTutorialManager`) tự chạy ở Idle; đang chạy thì gate đóng. Việc chưa chạy được giữ trạng thái chờ, thử lại ở lần Idle sau. Kết thúc trình tự Power Sacrifice hoặc kiếm đỏ → chạy lại hàng đợi (Energy từ kill Last Resort có thể đã tạo popup chờ).

### 6.5 Chọn relic
1. Popup → `RelicManager.Select(data)`.
2. `runtime = data.CreateRuntime()` → `RelicRunState.Add(runtime)` → Energy = 0 (nếu vừa đạt `MaxRelics` thì Energy = Max, Ring giữ Full) → `RelicAcquiredEvent` → icon fly.
3. `IRelicInstantEffect` → `Apply()` sync → `RelicManager` gọi `SetPower`.
4. `IRelicChargedAction` → `Charges = 1` → xử lý theo §6.6.

### 6.6 Last Resort — kiếm đỏ (D10, D27, D28, D30) *(Rev 7)*
```
Kích hoạt khi: ngay sau khi chọn relic nếu có target; hoặc bước 3 của §6.4 (charge > 0 && có target).

BoosterManager.ActivateRelicSwordAsync:
  1. Khoá input, tắt thanh Booster, pause countdown, đánh dấu kiếm đang chạy (gate §6.4 đóng, booster request bị bỏ qua).
  2. P = max(1, P − Round(P × 50%)) + feedback trừ Power (§6.7); ConsumeCharge; RelicActivatedEvent → icon fly.
  3. Kiếm đỏ Show ở player với alpha 0. Song song:
       - hạt (prefab orb của PlayerPowerOrbVFXController) bay từ số Power của player → kiếm đỏ
       - kiếm fade alpha 0 → 1 trong 1s
     Chờ cả hai xong → kiếm hiện 100%.
  4. Mở input → targeting y hệt booster Divine Sword (hover lia kiếm, tap node hợp lệ D28; tap sai thì chờ tiếp; không Cancel).
  5. Execute như Divine Sword: Preview reward (KillSource.LastResort) → kiếm rơi → enemy chết
     → OnDefeated(raiseEvent:false) trong scope LastResort → player vào node → SetPower(+reward)
     → raise Enemy/BossDefeatedEvent trễ → Princess → SaveTheGirl.
  6. Kết thúc: ẩn kiếm, mở thanh Booster, resume countdown, chạy lại hàng đợi Idle.
Huỷ (Restart / Home / đổi phase / player chết): ẩn kiếm, không hoàn charge/Power (D30).
```
Kiếm đỏ = một instance `DivineSwordTargeting` riêng (prefab nhân bản, art/VFX đỏ do artist chỉnh), có thêm API fade alpha. Không còn `RelicTargetingController` / `RelicTargetingView`. Targeting: `timeScale = 1` như booster kiếm.

### 6.7 Feedback trừ Power của relic (D29) *(Rev 7)*
- `RelicPowerFeedback` (component cùng GameObject `RelicManager`):
  - `UniTask PlayPlayerLossAsync(int amount)` — VFX debuff trên player + `PlayerController.ShowDamagePopup(amount)`.
  - `UniTask PlayEnemyLossAsync(EnemyEntity enemy, int amount)` — VFX debuff tại enemy + `DamagePopupView` (pool riêng) trên đầu enemy.
  - `debuffVfxPrefab` để trống → chỉ hiện chữ. Await xong khi hiệu ứng kết thúc (~thời lượng popup).
- Dùng cho: cost Power Sacrifice, enemy bị giảm 50% (mỗi enemy 1 lần, cùng lúc), cost Last Resort, Debt Forbidden Power. `amount` = lượng Power thực bị trừ (sau clamp ≥ 1); 0 thì không hiện.
- **Power Sacrifice — trình tự khi nhận:** popup đóng → khoá input → trừ player + feedback, đồng thời giảm 50% từng enemy (`EnemyEntity.SetRuntimePower`) + feedback → chờ xong → mở input, refresh vòng sáng → chạy lại hàng đợi Idle.

---

## 7. Pool, Eligibility, Reroll

### 7.1 Eligibility (stateless)
```csharp
public readonly struct RelicEligibilityContext
{
    public readonly int LevelId;
    public readonly int PhaseIndex;
    public readonly RelicPoolSO OverridePool;          // null = RelicDatabaseSO
    public readonly IReadOnlyCollection<string> OwnedIds;
    public readonly RelicMechanic AvailableMechanics;  // MapContentTracker (map hiện tại) | quét tĩnh phase kế
}
```
```
basePool = OverridePool != null ? OverridePool.Relics : database.All
eligible = basePool − OwnedIds − (relic có requiredMechanic không có trong AvailableMechanics)
```

| Mechanic | Đếm từ |
|---|---|
| Enemy | Enemy, RangeEnemy, Bomber, Boss/Main Target còn active |
| Weapon | `ItemEntity` có `IsWeapon` |
| NegativeItem | `ItemType.DeBuff` (gồm `TrapEntity`) |
| Item | Buff/DeBuff/Multiplier/Weapon, **trừ** item `RequireRewardedAd` |
| Bomb | `BomberEntity` còn active (Boom chưa trigger hết) |

### 7.2 MapContentTracker
- Do `MapController` sở hữu, cập nhật trong `RegisterEntity` / `UnregisterEntity`.
- Mỗi map chỉ chứa đúng 1 phase (Multi-Phase = các map nối tiếp) → tracker **không có `phaseIndex`**: `Register(key, mechanics)`, `Unregister(key)`, `RelicMechanic GetAvailable()` (map hiện tại, O(1)), `Clear()`.
- Reset theo vòng đời map (`MapController.Initialize`).
- **Phase kế:** map chưa load → `PhaseContentScanner.Scan(LevelConfigSO nextConfig)` quét tĩnh `spawnConfigs` (data SO + item type hiệu lực). `RelicManager` tính 1 lần ở `BeginRun` / `EnterPhase`, cache `_nextPhaseMechanics`; phase cuối / level thường = `None`.
- `AvailableMechanics = tracker.GetAvailable() | _nextPhaseMechanics`.
- `RelicMechanicClassifier.Classify(EntityDataSO data, ItemType effectiveType)` là lõi dùng chung; overload `Classify(IMapEntity)` gọi lõi → runtime và quét tĩnh phân loại giống hệt.
- Nội dung sinh lúc runtime (Ambush trong Reward Room) không được tính trước — chấp nhận.

### 7.3 Roller & Reroll
- Popup chỉ mở khi eligible ≥ 3; hiện 3 card ngẫu nhiên.
- Relic đã xuất hiện nhưng chưa chọn vẫn có thể ra lại.
- Bộ reroll mới phải khác bộ trước **ít nhất 1 relic**.
- **Budget theo Run** (reset ở `BeginRun()`, dùng chung cho mọi popup trong Run):
  - Lượt Coin: 1 lần, `rerollCoinCost = 200`. Coin không đủ → nút chuyển thẳng sang Watch Ads, không có trạng thái disabled.
  - Lượt Rewarded Ads: tối đa `maxAdRerollsPerRun = 2`, qua `RewardedAdsAwaiter`.
  - Lượt Ads thay Coin (khi thiếu Coin) tính vào đâu = **config** `RelicDatabaseSO.coinFallbackAdMode` (cả hai cách đều được code sẵn):
    - `ReplacesCoinSlot` — lượt Ads đó dùng **lượt Coin**; còn nguyên 2 lượt RV → tổng tối đa 3 reroll / Run.
    - `ConsumesAdSlot` — lượt Ads đó **trừ vào 2 lượt RV**; lượt Coin vẫn còn cho lần sau khi đủ Coin.
    - Giá trị mặc định: `ReplacesCoinSlot` (D22).
- Nút Reroll **chỉ hiện** khi `eligible ≥ 4` **và** còn budget. Không đủ relic để tạo lựa chọn mới → ẩn.
- Thứ tự nút: còn lượt Coin → nút Coin (hoặc Ads nếu thiếu Coin); hết lượt Coin → nút RV nếu còn budget RV.
- `RelicRoller` nhận `System.Random` inject để test deterministic.

---

## 8. Events (`GameEvents.cs`)

| Event | Raise tại | Consumer |
|---|---|---|
| `EnemyKilledEvent { Enemy, Source, BaseReward, EnergyTier, PhaseIndex }` | `RelicManager.CommitKill` (từ `OnDefeated`) | UI, analytics |
| `WeaponReceivedEvent { WeaponData, Source }` | Mọi chỗ gọi `PlayerController.SetWeapon` do nhận Weapon: `CollectItemsAsync` (map), `ApplyRewardRoomEntry` (Reward Room), End Room | RelicManager |
| `ItemAppliedEvent { ItemData, AppliedDelta, IsNegative }` | `PlayerInteractionHandler.CollectItemsAsync` sau `SetPower` cuối | RelicManager (Risk Rebound) |
| `NodeInteractedEvent { NodeId }` | Destination **do user bấm** được resolve với kết quả ≠ `Empty` | RelicManager (Forbidden Power) |
| `NodePowerEffectEvent { NodeId }` | Sau khi node Combat/Item/Reward Room có Power thay đổi được áp dụng | RelicManager (Lucky Step) |
| `PhaseEnteredEvent { PhaseIndex }` | `RelicManager.BeginRun()` (phase 0) và `RelicManager.EnterPhase(n)` (n ≥ 1, gọi từ `GameManager.StartPhase`) | UI relic, relic listener qua `Run.NotifyPhaseEntered` |
| `RunResetEvent` | `RelicManager.BeginRun()` | UI relic |
| `RelicEnergyChangedEvent { Energy, Max }` | RelicManager | EnergyRingView |
| `RelicAcquiredEvent { RelicId }` | RelicManager | CurrentRelicsPanel, icon fly |
| `RelicActivatedEvent { RelicId }` | RelicManager — **chỉ** khi Charged relic commit (D18) | icon fly |
| `RelicMaxTooltipEvent` | RelicManager | EnergyRingView |

`EnemyDefeatedEvent`, `BossDefeatedEvent`, `ItemCollectedEvent` giữ nguyên, không sửa.

`NodeInteractedEvent` **không** raise khi: node trống / chỉ có Coin (`Empty`), `ResolveCurrentNode()` sau revive, node đi qua giữa đường, cổng ra của teleport, `MoveToNodeWithoutInteractionAsync` (Divine Sword). Việc "mỗi node chỉ tính 1 lần" do Forbidden Power tự giữ `HashSet<string>` nodeId, không phải do event.

---

## 9. Điểm móc vào code hiện tại

| File | Thay đổi |
|---|---|
| `Gameplay/Player/InteractionResolver.cs` | `Resolve` / `ResolveItem` thêm tham số `IRelicModifierView relics = null`. `null` → hành vi giữ nguyên 100%. Combat: `PowerDelta` qua `PreviewKillReward`. Item: value qua modifier, `IsLethal` tính sau modifier. |
| `Gameplay/Player/PlayerInteractionHandler.cs` | Truyền modifier view vào 3 chỗ gọi resolver (resolve thật, `CalculateProjectedPower`, `CollectItemsAsync`). Phần thưởng Power của Reward Room qua `PreviewRewardRoomPower`. Raise `ItemAppliedEvent`, `WeaponReceivedEvent` (map + Reward Room), `NodePowerEffectEvent`, `NodeInteractedEvent` (chỉ từ luồng user tap). `ResolveAmbushEnemy` gọi `OnDefeated` trong scope suppress kill. |
| `Gameplay/State/Player/PlayerEndRoomState.cs` | Raise `WeaponReceivedEvent` khi End Room trao Weapon. |
| `PlayerInteractionHandler.CollectRewardedAdItemAsync` | Sau khi xem Ads thành công: giá trị item qua `IItemValueModifier`, raise `ItemAppliedEvent` / `WeaponReceivedEvent` / `NodePowerEffectEvent`. Ads thất bại / bỏ qua → không raise gì (D23). |
| `Gameplay/State/Player/PlayerAttackState.cs` | Giữ thứ tự `ApplyPower()` → `DefeatEntities()` (đã đúng: preview → apply → commit). |
| `Gameplay/Entity/EnemyEntity.cs` (+ override ở `BossEntity`, `BomberEntity`) | `OnDefeated` → `RelicManager.CommitKill`. API giảm power runtime + refresh `PowerDisplay` (Power Sacrifice). |
| `Manager/BoosterManager.cs` (Divine Sword) | `powerReward` tính qua `RelicManager.PreviewKillReward(…, DivineSword)` trước `SetPower`; đặt `KillSource.DivineSword` trước `OnDefeated`. |
| `Gameplay/Entity/BombHazard.cs` | Delta Power của Boom qua `RelicManager.PreviewBombDelta(−damage)`; Boom Master → `+damage`. `powerText` hiển thị dấu theo giá trị sau modifier (`+d` khi có Boom Master). |
| `Gameplay/Player/PlayerPendingDamageQueue.cs` | Hỗ trợ delta có dấu (dương = cộng Power, không gây chết) cho Boom Master. |
| `Gameplay/Map/MapController.cs` | Sở hữu `MapContentTracker` (map hiện tại), cập nhật trong Register/Unregister. |
| `Manager/GameManager.cs` | `StartLevel` → `RelicManager.BeginRun()` (raise `RunResetEvent` + `PhaseEnteredEvent(0)`). Revive → `RelicManager.NotifyRevived()`. Expose `reviveInProgress` cho Idle gate. Giai đoạn Multi-Phase: `StartPhase` (n ≥ 1) → `RelicManager.EnterPhase(n, config)`; expose `PhaseRun`, `IsPhaseExitRevealRunning`. |
| `Data/SO/Entity/EnemyDataSO.cs` | `energyTier` (I–IV). |
| `Data/SO/Level/LevelConfigSO.cs` | `RelicPoolSO relicPoolOverride` (optional). |
| `Data/Runtime/PlayerData.cs`, `Manager/DataManager.cs` | `discoveredRelicIds`, `DiscoverRelic(id) → bool isNew`, `IsRelicDiscovered(id)`. |
| `Manager/UIManager.cs`, `UI/InGameUI.cs`, `UI/HomePanel` | Gắn view relic mới. Không đổi logic UI cũ. |
| `Gameplay/Player/PlayerController.cs` | Child `EnergyRingView`, `RelicDebtCountdownView`. |

---

## 10. Phase contract (foundation)

- `PhaseEnteredEvent(0)` raise ở `BeginRun()`. Giai đoạn 1: cả level = phase 0, `CurrentPhase = 0`, `_nextPhaseMechanics = None`.
- `MapContentTracker` đếm map hiện tại; phase kế quét tĩnh (§7.2).
- Relic reset theo phase (`IOnPhaseEntered`): Power Master, First Blood, Weapon Upgrade.
- Giai đoạn 2 (Multi-Phase, xem spec riêng §12) chỉ cần:
  - `RelicManager.EnterPhase(int phaseIndex, LevelConfigSO phaseConfig)` → `Run.NotifyPhaseEntered(n)` + `PhaseEnteredEvent(n)` + tính lại `_nextPhaseMechanics`.
  - `CurrentPhase` đọc `GameManager.PhaseRun.CurrentPhaseIndex`.
  - Idle gate thêm `!PhaseRun.IsTransitioning && !IsPhaseExitRevealRunning`.
  - Energy, relic sở hữu, reroll budget, pending popup giữ qua phase.
  - Code từng relic không đổi; entity không cần `phaseIndex`.

---

## 11. Vòng đời & Save

### 11.1 Vòng đời run

| Sự kiện | Run state (relic, Energy, counter, charge, reroll budget) | Relic Book |
|---|---|---|
| `StartLevel` (mới / Next / Restart / từ Home) | `BeginRun()`: xoá hết, Energy 0, xoá pending, xoá Debt, reset reroll budget | Giữ |
| Revive (thường + hết giờ) | Giữ toàn bộ (kể cả charge, reroll budget); Forbidden Power reset bộ đếm 5 | Giữ |
| Thua | Giữ, chờ Revive/Restart | Giữ |
| Thắng | Giữ tới `StartLevel` kế; bỏ pending popup; không mở popup | Giữ |
| GoHome | `EndRun()` ẩn UI relic; xoá ở `StartLevel` kế | Giữ |
| Kill app giữa level | Không lưu (PlayerData chỉ lưu `currentLevelId`) → chơi lại từ đầu = Restart | Đã lưu |

### 11.2 Time scale
- Choose Relic popup: `Time.timeScale = 0` như `WinPopup`/`LosePopup`/`TreasurePopup`; tween `SetUpdate(true)`; countdown pause (`InGameUI.PauseCountdown`). Không có nút Close, tap ngoài không đóng.
- Kiếm đỏ Last Resort: `timeScale = 1`, countdown pause (§6.6). Trình tự Power Sacrifice / Debt: `timeScale = 1`, input khoá trong lúc feedback.

### 11.3 Save
- `PlayerData`: `[SerializeField] private List<string> discoveredRelicIds;` — lưu `relicId` string, không lưu index.
- Save cũ thiếu field → khởi tạo list rỗng (như `boosterInventory`).
- `DiscoverRelic(id)` gọi **trước khi render card** để biết `NEW!`, save ngay.

---

## 12. UI

| View | Mô tả |
|---|---|
| `RelicChoosePopup` + `RelicCard` | 3 card (icon, tên, mô tả có X tính từ Current Power, badge NEW!), nút Reroll Coin/Ads/RV theo §7.3 |
| `RelicBookPanel` + `RelicBookSlot` | Nút bên trái Main Screen. Đủ 14 slot; chưa gặp = Locked "?"; tiến độ `n/14` |
| `RelicTabButton` + `CurrentRelicsPanel` | Giữa mép trái màn gameplay; tap trượt panel vào/ra; chỉ xem |
| `EnergyRingView` | Dưới chân player, Empty → Full; tooltip MAX RELIC |
| `RelicDebtCountdownView` | Đếm ngược Forbidden Power dưới chân (giống countdown Boom), giảm mỗi node có tương tác mới |
| `RelicIconFlyView` | Icon relic giữa màn hình → bay về Relic Tab, khi **nhận** (mọi relic) và khi **Last Resort kích hoạt** |
| Kiếm đỏ (`DivineSwordTargeting` instance thứ 2) | *(Rev 7)* Last Resort, fade-in 1s + hạt Power bay vào (§6.6) |
| `RelicPowerFeedback` | *(Rev 7)* VFX debuff + chữ `−số` trên player/enemy khi relic trừ Power (§6.7) |
| `BombHazard.powerText` | Hiển thị `+d` thay `−d` khi Boom Master active |

---

## 13. Kiểm thử

### 13.1 EditMode (Unity Test Framework 1.6.0 đã có)
Project chưa có `.asmdef` → test đặt trong thư mục `Editor/Tests` thuộc `Assembly-CSharp-Editor`, không tạo asmdef.

| Nhóm | Test |
|---|---|
| Pipeline | Thứ tự theo lượt nhận; Round 0.5 lên mỗi bước; Preview N lần không đổi state, cùng kết quả; Preview trước Commit = giá trị thật; Multiplier stack x2·1.5·2 = x6 |
| Kill semantic | Combat, DivineSword, LastResort cộng Energy và tăng counter đúng 1 lần; Ambush (base 0) cộng Energy nhưng không qua modifier, không đổi counter (Kill Combo không đếm, Weapon Chain giữ buff) |
| Từng relic | Công thức + counter; reset theo `PhaseEnteredEvent`; Forbidden Power: min 1 Power, node trống không đếm, mỗi node 1 lần, trả Debt ở Idle sau node thứ 5, reset khi revive; Power Sacrifice (Rev 7) player −20% + enemy ×50% min 1; Boom Master đảo dấu; Lucky Step chỉ đếm node Combat/Item/Reward Room, x2 stack với Weapon Upgrade; Weapon Chain/Upgrade nhận Weapon từ map + Reward Room + End Room; Kill Combo x2 |
| Reroll config | `ReplacesCoinSlot` và `ConsumesAdSlot` đều cho đúng budget |
| Energy gating | Cap 10, bỏ dư; eligible ≤ 2 → tooltip, không popup; eligible tăng lại → mở ở lần Energy kế; đủ 5 relic → dừng |
| Eligibility | Override pool; loại owned; mechanic phase hiện tại + kế; loại item Ads |
| Roller / Reroll | eligible = 3 → ẩn; ≥ 4 → khác ≥ 1; budget 1 Coin + 2 RV / Run, dùng chung giữa các popup, reset khi BeginRun; seed cố định |
| Charged *(Rev 7)* | Last Resort: cost 50% (Power ≥ 1 do caller clamp), Resolve thuần, ConsumeCharge chỉ 1 lần. Power Sacrifice: player −20%, `ModifyEnemyPower` = max(1, Round(×50%)), không charge |

### 13.2 Thủ công trong Unity
- Revive khi đang pending popup / khi đang có charge (Forbidden counter reset, không đếm `ResolveCurrentNode`).
- Restart / Home / player chết giữa lúc kiếm đỏ Last Resort (kiếm ẩn, không kẹt input, charge không hoàn); Home khi popup đang mở.
- *(Rev 7)* Power Sacrifice: enemy trên mọi node có vòng sáng (gồm Boss) giảm 50% + chữ `−số`; không có enemy vẫn −20%. Last Resort: hạt bay từ số Power tới kiếm đỏ, kiếm fade 1s, sau đó giống booster kiếm; không có target → giữ charge, tự kích hoạt ở Idle có target. Booster kiếm chọn được Range Enemy.
- *(Rev 7)* Debt Forbidden Power ở node thứ 5: thấy cộng của node trước, sau đó mới thấy `−Debt` khi về Idle.
- Chuỗi kill khiến Energy đầy ngay trong combat (popup chỉ mở sau khi về Idle).
- Divine Sword kill cộng Energy/counter; Ambush trong rương cộng Energy nhưng **không** đếm Kill Combo / không tiêu Weapon Chain.
- Forbidden Power: bấm lại Teleport đã đếm không giảm countdown; Debt trừ đúng lúc về Idle.
- Boom nổ trúng player khi có Boom Master: Power tăng, không chết, text hiện `+`.
- Projected power khớp power thực nhận với từng relic có modifier.
- Tutorial và popup cùng một lần Idle.

---

## 14. Giai đoạn triển khai

1. **Foundation + Relic Core**: data, runtime framework, `RelicRunState`, eligibility, roller, `MapContentTracker`, `RelicManager`, kill choke point, events, hook resolver/attack/item, save Book, UI core; relic mẫu: Power Boost, Kill Combo, Item Amplifier, Weapon Chain.
2. **Multi-Phase Level** (spec riêng).
3. **Các relic còn lại**, gồm charged relic, Boom Master, Forbidden Power và relic phụ thuộc phase.

---

## 15. TBD

Không còn mục mở. Mọi câu hỏi đã được chốt ở §2 (D1–D24).

---

## 16. Rủi ro

| Rủi ro | Giảm thiểu |
|---|---|
| Modifier vô tình ghi state → preview lệch | Interface tách Modifier/Event; test "Preview N lần" |
| Bỏ sót nguồn kill | Commit kill tại điểm hội tụ `OnDefeated`; test theo từng `KillSource`; kiểm tra override Boss/Bomber |
| Commit trước preview ở nguồn kill mới | Quy tắc thứ tự §5.1 + test |
| Forbidden counter đếm nhầm ở revive/teleport | `NodeInteractedEvent` chỉ raise từ luồng user tap, node đã đếm lưu trong `HashSet` (§8) |
| Kill không điểm làm hỏng counter / tạo điểm từ 0 | Rule D25 tập trung ở `RelicRunState` + test |
| Boom Master cộng Power qua queue vốn chỉ trừ | Queue hỗ trợ delta có dấu, test không gây chết |
| Popup bật giữa revive fade | `reviveInProgress` trong Idle gate |
| Xung đột nhiều hệ thống chờ Idle | 1 việc / lần Idle, thứ tự cố định (§6.4) |
| Content mở lại multi-enemy node | Warning lúc load; mở rộng `KillContext` khi cần |
| SO bị ghi state trong Editor | State chỉ nằm trong runtime instance (D3) |

---

## 17. Lịch sử thay đổi

- **Rev 7 (team đợt 7, 2026-10-06):** Power Sacrifice tự động khi nhận, giảm 50% mọi enemy trên node player có thể đến, vẫn trừ 20% khi không có enemy (D26). Last Resort dùng kiếm đỏ của booster Divine Sword + hạt Power bay vào + fade 1s (D27, §6.6); charge không hoàn khi bị huỷ (D30). Target kiếm (booster + relic) gồm mọi loại enemy, sửa lỗi bỏ sót Range Enemy (D28). Feedback trừ Power chỉ cho relic (D29, §6.7). Hàng đợi Idle có khoá, thứ tự Debt → Popup → Last Resort (§6.4). Bỏ `RelicTargetingController` / `RelicTargetingView`.

- **Rev 8 (user, 2026-10-26):** Ambush chỉ là kill (không điểm, +Energy) khi player cầm kiếm hạ enemy. Enemy đánh player rồi biến mất, hoặc player chết → không kill, không Energy (`ResolveAmbushEnemy(..., killedByPlayer)`).
- **Rev 5 (team đợt 6):** Ambush tính là kill nhưng là kill không điểm (D25): chỉ cộng Energy, không qua modifier, không đổi state relic; `KillSource.Ambush`, base ép = 0. Bỏ cơ chế loại trừ `KillSource.None`.
- **Rev 4 (team đợt 5):** Reroll fallback mặc định `ReplacesCoinSlot`; item Ads áp Item Amplifier + đếm Lucky Step chỉ khi thực nhận; Weapon Upgrade luôn dùng lượt kể cả Power 0. Đóng toàn bộ TBD.
- **Rev 3 (team đợt 4):** Ambush trong rương **không** là kill; Forbidden Power đếm node có tương tác (≠ Empty), mỗi node 1 lần, trả Debt khi về Idle sau node thứ 5; Lucky Step chỉ node Combat/Item/Reward Room, x2 lượng Power thực nhận (thêm `IRewardRoomPowerModifier`, `ItemValue` → `PowerValue`); Kill Combo x2; Weapon từ mọi nguồn (thêm `WeaponReceivedEvent`); icon fly khi active chỉ cho Charged relic; reroll fallback thành config.
- **Rev 2 (GD đợt 3):** Reroll 1 Coin + 2 RV / Run; Forbidden Power đếm theo user tap; Charged relic không Cancel khi có target; Power Sacrifice **chỉ node target** (bỏ node kề); icon fly cho mọi relic khi nhận + active; mọi nguồn kill tính Relic Kill (choke point `OnDefeated`); Boom Master đảo dấu (bỏ `IBombBonusProvider`, `BoomBonusPercent`); Lucky Step chỉ đếm node có effect; `energyTier` điền tay theo sheet GD.
- **Rev 1:** Bản đầu.
