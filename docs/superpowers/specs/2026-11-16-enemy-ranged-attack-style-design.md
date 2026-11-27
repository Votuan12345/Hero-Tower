# Quái thường / Boss đánh xa (kiểu đánh theo data) — Spec ngắn

Ngày 2026-11-16, nhánh `relic-system`. Chat tính năng. Nguyên tắc: `principles/code-architecture-principles.md`.

## Mục đích
Cho quái thường (lv1/2/3, MiniBoss) và Boss **chọn qua data** kiểu đánh **Cận chiến / Đánh xa** để đa dạng hình ảnh (cầm trượng bắn VFX, cầm súng có aim). Luật chơi **không đổi**: vẫn 1 đòn thắng / thua theo power, không bắn trộm, không ngủ/thức, không `awakeAttackRadius`, `EntityType` giữ Enemy/Boss (relic, Power Balancer, tool level không bị ảnh hưởng).

## Quy tắc đã chốt với user
| # | Quy tắc |
|---|---|
| 1 | Thua mà **không cầm cung** → player vẫn đi sát như cũ |
| 2 | Boss đánh xa hay không là **chọn qua data** (mặc định Cận chiến) |
| 3 | Node trộn quái cận chiến + đánh xa → đi sát (giống quái Range) |
| 4 | Cầm cung: thắng → đứng xa bắn (đã có); thua + node toàn quái đánh xa → đứng xa, bị bắn chết từ xa, revive tại chỗ rồi bắn (như quái Range) |

## Hiện trạng
- Phần bắn nằm riêng trong `RangeEnemyEntity` (`PlayRangeAttackAsync` → Archer / CastProjectile / WorldTargetVFX, pool `ArrowProjectile`, impact VFX, `SpineAimController`), cấu hình ở `RangeEnemyDataSO` (`attackMode`, `rangeProjectilePrefab`, `trajectoryType`, `projectileFlightDurationOverride`, `worldTargetVfx`) lẫn với phần riêng của Range (`awakeAttackRadius`, `rangeAttackDamage`).
- Anim bắn: `RangeEnemySpineAnimator.PlayBowAttackAsync` (event `arrow_appear` / `arrow_release`), `PlayCastHoldAsync` — chỉ dùng `mainSkeleton` + anim `fight`, không phụ thuộc gì riêng của Range.
- Gameplay nhận diện "đánh xa" bằng `is RangeEnemyEntity`: `PlayerInteractionHandler.PredictsBowRangedCombat`, `PlayerAttackState.IsBowRangedLose` / `PlayRangedEnemyHitsAsync`, `EnemyAttackPreviewer`.

## Hướng phụ thuộc đích
```
PlayerAttackState / PlayerInteractionHandler ──► EnemyEntity.IsRangedAttacker / PlayRangedAttackAsync
EnemyEntity ──► EnemyRangedAttack (component trên prefab, chỉ bắn + VFX)
EnemyRangedAttack ──► EnemySpineAnimator (PlayShootAsync / PlayCastHoldAsync), SpineAimController, ArrowProjectile
RangeEnemyEntity : EnemyEntity  (chỉ thêm ngủ/thức + bắn trộm khi player tới gần)
EnemyDataSO.attackStyle + rangedAttack (Config, chỉ đọc)
```
Một chiều, không đụng UI.

## Thiết kế

### Bước 1 — Tách phần bắn dùng chung (KHÔNG đổi hành vi quái Range)
- `EnemyRangedAttackConfig` (serializable): `attackMode`, `projectilePrefab`, `trajectoryType`, `flightDurationOverride`, `worldTargetVfx` — gom từ `RangeEnemyDataSO`.
- `EnemyDataSO`: `attackStyle` (`Melee` / `Ranged`, mặc định Melee) + `[ShowIf(Ranged)] rangedAttack` (`EnemyRangedAttackConfig`).
- `RangeEnemyDataSO`: 5 field cũ chuyển vào `rangedAttack` của lớp cha; **migrate 1 lần bằng editor script** cho 3 asset `RangeEnemy_*` (copy giá trị trước khi xoá field). Quái Range luôn coi là `Ranged`, không cần tick.
- `EnemyRangedAttack` (MonoBehaviour mỏng trên prefab, giữ ref scene): `idleArrow`, `moveArrow`, `flyArrowPos`, `aimController`, pool projectile, world VFX instance. API: `PlayAsync(config, groundPos, aimPos, onHit, ct)`. Code chuyển nguyên từ `RangeEnemyEntity` (Archer / CastProjectile / WorldTargetVFX, `FireArrowAndImpactAsync`, `PlayImpactVfxAt`).
- `EnemySpineAnimator` (lớp cha) nhận `PlayBowAttackAsync` (đổi tên `PlayShootAsync`) và `PlayCastHoldAsync` từ `RangeEnemySpineAnimator` → quái thường và `BossSpineAnimator` dùng được.
- `EnemyEntity`: `IsRangedAttacker` (= `attackStyle == Ranged` hoặc là `RangeEnemyEntity`), `PlayRangedAttackAsync(groundPos, aimPos, onHit, ct)` gọi `EnemyRangedAttack`; thiếu component → log warning + fallback anim `fight` rồi hit theo `attackHitEvents[0].delay`.
- `RangeEnemyEntity.PlayRangeAttackAsync`: chờ thức dậy rồi gọi `PlayRangedAttackAsync` của lớp cha. Prefab 3 quái Range: thêm `EnemyRangedAttack`, copy ref `idleArrow/moveArrow/flyArrowPos/aimController` qua Editor (CLI) trước khi xoá field cũ; user Save prefab.

### Bước 2 — Bật đánh xa cho quái thường / Boss
- `PlayerInteractionHandler.PredictsBowRangedCombat` và `PlayerAttackState.IsBowRangedLose`: `is RangeEnemyEntity` → `e.IsRangedAttacker`.
- `PlayerAttackState.PlayRangedEnemyHitsAsync`: duyệt `EnemyEntity` có `IsRangedAttacker`, gọi `PlayRangedAttackAsync`; quái Range vẫn chờ thức như cũ.
- Boss đánh xa khi thua: roar (như cũ) → bắn.
- `EnemyAttackPreviewer`: dùng `IsRangedAttacker` để xem cả quái thường đánh xa.

### Hợp đồng Spine cho art (quái cầm súng / trượng)
| Kiểu | `attackMode` | Anim | Event | Aim |
|---|---|---|---|---|
| Súng | Projectile | `fight` | `arrow_release` = lúc đạn bay ra (`arrow_appear` tuỳ chọn) | IK constraint `AimTarget` + `SpineAimController` (xoay nòng tới player, giới hạn góc lên/xuống) |
| Trượng bắn đạn VFX | CastProjectile | `fight` (giữ pose cuối) | không cần | tuỳ chọn |
| Trượng gọi VFX rơi xuống | WorldTargetVFX | `fight` | không cần | không |
- Thiếu event `arrow_release` → bắn sau khi anim xong (fallback có sẵn).
- Súng không có `arrow_appear` thì bỏ qua (không có mũi tên lắp sẵn); `idleArrow` để trống.

## Giữ nguyên hành vi
- Quái Range: ngủ/thức, bắn trộm (`ResolveAttackersOnArrival`, `PlayerRangeAttackState`), thua cận chiến/xa, damage — y như cũ sau Bước 1.
- Quái `attackStyle = Melee` (mặc định cho mọi asset hiện có): không đổi gì.
- Thắng: không đổi (quái không đánh khi player thắng).

## Cần user xác nhận
- **Q1.** Thua **khi đứng sát** (không cầm cung) với quái đánh xa: (a) vẫn bắn đạn ở cự ly gần (đạn quá sát → trúng ngay khi nhả, có sẵn `IsPointBlank`), hay (b) chỉ chạy anim `fight` + hit theo delay như quái Range hiện tại? Đề xuất **(a)** cho quái thường/boss mới vì anim là anim bắn; quái Range giữ **(b)** như cũ (không đổi hành vi).
- **Q2.** Migrate `RangeEnemyDataSO` (Bước 1) — đồng ý bỏ 5 field cũ sau khi copy sang `rangedAttack`?

## Kiểm tra
- EditMode: chạy toàn bộ test hiện có (Combat, PowerBalancer…) sau mỗi bước.
- Play Bước 1 (regression quái Range): ngủ/thức, bắn trộm khi đi ngang, cầm cung thua đứng xa bị bắn, không cung đi sát, 3 mode (Demon cast, Goblin/Skeleton cung), `EnemyAttackPreviewer`.
- Play Bước 2: tick `Ranged` cho 1 quái thường + 1 Boss (tạm dùng anim `fight` + projectile có sẵn): cầm cung thắng/thua, không cung thua đi sát, node trộn đi sát, revive bắn tại chỗ, relic/Energy tier không đổi.

## Đụng phạm vi refactor
`PlayerAttackState` (`IsBowRangedLose`, `PlayRangedEnemyHitsAsync`), `PlayerInteractionHandler` (`PredictsBowRangedCombat`). Entity / animator / data là vùng chat tính năng. Sau mỗi bước sẽ đưa ghi chú cho chat refactor.
