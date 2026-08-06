# Conversation Summary 3 — Hero War / Hero Tower

Nối tiếp `ConversationSummary_2.md` (đọc file đó trước để có bối cảnh combat-feel/coin-fly). File này tập trung vào phần đã làm **sau** thời điểm tạo Summary 3: xác nhận tính năng `attackC`, và đặc biệt là **đại tu toàn bộ hệ thống Bow/Arrow** qua nhiều vòng thảo luận — đây là phần thay đổi nhiều nhất, code cuối cùng đã khác khá xa so với bản đầu tiên trong Summary 3.

## 1. `attackC` — đòn đánh riêng cho Boss (đã chốt & code xong)

Quyết định: `AttackVariant` enum `{A, B, C}` thay hoàn toàn cho `bool isA` xuyên suốt `WeaponDataSO.GetAttackSequence`, `PlayerSpineAnimator.GetAttackSteps/PlayAttackAsync/PlayBowAttackAsync`, `PlayerController`.

- Khi đánh Boss (`isBossTarget = true`): dùng `AttackVariant.C`, **KHÔNG** toggle `_lastAttackWasA` (đóng băng luân phiên A/B trong lúc đánh Boss — user xác nhận, dù nói "không quá quan trọng vì đánh boss xong thường thắng luôn").
- `attackC.steps` rỗng → user tự đảm bảo sẽ điền, không cần code fallback đặc biệt.
- Ambush Reward Room (`PlayRewardRoomAmbushCounterAsync`) **không đụng tới** — `RewardRoomDataSO.IsAmbushEnemyDataValid` đã chặn `BossEntityDataSO` từ trước, ambush không bao giờ gặp boss.
- `PlayerController.CountUpcomingAttackHitEvents(bool isBossTarget)` — thêm tham số để đếm đúng số hit của `attackC`.
- `arrowIconInAttackC` được thêm ở giai đoạn này — **NHƯNG sau đó bị xoá hoàn toàn** khi hệ arrow chuyển từ sprite sang prefab (xem mục 3).

**⚠️ Bug chưa xác nhận sửa, CHƯA NHẬN ĐƯỢC FILE**: đòn `attackC` bị **mất toàn bộ VFX** (animation chạy đúng, logic gọi `_weaponVFXController.PlayAttackStepVFX(step, ...)` đúng, nhưng VFX không hiện). Nghi ngờ mạnh: `PlayerWeaponVFXController.cs` (chưa từng được gửi trong toàn bộ conversation) có thể cache VFX theo cách hardcode đọc trực tiếp `weaponData.attackA`/`weaponData.attackB` (viết từ trước khi `attackC` tồn tại), không lặp generic qua `GetAttackSequence(variant)` → cache miss im lặng cho `attackC`. **Cần user gửi `PlayerWeaponVFXController.cs` để xác nhận và sửa đúng chỗ** — đây là việc còn treo quan trọng nhất chưa giải quyết.

## 2. Combat feel — hit target vị trí "center" của Entity (đã code)

`BaseEntity.GetAttackTargetPosition()` — tái dùng `GetDisplayHeight()` (đọc `powerTextOffsetY` có sẵn, user xác nhận chấp nhận dùng chung, "không lệch nhiều trên đầu enemy"):
```csharp
public virtual Vector3 GetAttackTargetPosition() => transform.position + Vector3.up * GetDisplayHeight();
```
Dùng thay cho hardcode `+ new Vector3(0, 3f, 0)` ở `TriggerPlayerHitAsync` (vị trí `hitVfxPrefab`) và ở việc build target position cho combat chính. **Còn 2 chỗ hardcode `+3f` CHƯA đổi** (không nằm trong phạm vi đã sửa): `PlayerInteractionHandler.PlayRewardRoomAmbushCounterAsync`'s `targetPos`/`OnHitAsync`'s `vfxPos` — hỏi user có muốn đổi nốt nhưng chưa có câu trả lời dứt khoát.

## 3. Đại tu hệ Arrow — từ sprite sang prefab + pool (thay đổi lớn nhất phiên này)

### 3a. Lý do đổi
Ban đầu bàn về "bắn nhiều mũi tên khi node có nhiều enemy" (multi-shot). User xác nhận: node thường 1-3 enemy, **đứng cách nhau** (không sát) → phương án "tính trung bình vị trí" bị loại ngay (dễ bắn vào khoảng trống) → chọn "nhiều mũi tên thật" (Hướng 1).

Sau đó user yêu cầu đổi hẳn cách hiển thị: bỏ `arrowSprite`/`ArrowIconTranform` áp lên `SpriteRenderer` (cách cũ trong `PlayerAppearanceController`), chuyển sang **2 prefab thật** (Idle prefab lắp trên tay, Fly prefab chính là `ArrowProjectile`) + pool.

### 3b. Kiến trúc arrow hiện tại (trạng thái CUỐI CÙNG, đã code)

**`WeaponDataSO.cs`**:
- Field mới: `idleArrowPrefab` (GameObject), `flyArrowPrefab` (ArrowProjectile), `arrowTransform` (dùng lại class `ArrowIconTranform` cũ — localPos/localRot/localScale, áp DÙNG CHUNG cho cả Idle lẫn Fly, user xác nhận không cần tách riêng).
- Đã XOÁ: `arrowSprite`, `arrowIconInAttackA/B/C`.
- `WeaponAttackSequence` (attackA/B/C) có thêm:
  - `usesProjectileFlightTiming` (bool, mặc định `true`) — quyết định hit trigger theo lúc tên bay-tới-đích (true) hay theo `hitEvents.delay` cố định như Sword (false). Dùng cho đòn "mưa tên"/đòn không phải bắn-cung-thật.
  - `flyArrowPrefabOverride` (ArrowProjectile, optional) — override riêng cho sequence đó, fallback về `flyArrowPrefab` cấp `WeaponDataSO` nếu để trống. Lấy qua `WeaponDataSO.GetFlyArrowPrefab(AttackVariant variant)`.
- `AttackHitEvent` thêm:
  - `shotMode` (enum `BowShotMode { Single, GroupPerEnemy, ConvergingVolley }`) — thay thế hoàn toàn 2 bool cũ đã bị bỏ dọc đường (`multiShotOnGroupTarget` ở cấp `WeaponDataSO`, rồi chuyển xuống cấp `AttackHitEvent`, rồi cuối cùng gộp vào enum này).
  - `multiShotCount` (int, `ShowIf ConvergingVolley`) — số mũi tên hội tụ.
  - `multiShotDurationSpread` (0-0.9, `ShowIf ConvergingVolley`) — độ lệch tốc độ ngẫu nhiên giữa các mũi, mũi CUỐI luôn full-duration (chậm nhất, tới sau cùng, tất định — đảm bảo Finisher preset áp đúng lúc mắt thấy tên cuối chạm đích).
  - `hitVfxPrefab` dùng chung cho mọi lần chạm trong 1 loạt bắn (user xác nhận không cần khác nhau).
- `AttackHitEvent.delay` (đã có từ trước): với Bow ý nghĩa là "độ trễ CỘNG THÊM sau khi tên chạm đích" (có thể âm/dương) — **đã bỏ `[Min(0f)]` validator** để cho phép số âm (áp dụng chung mọi vũ khí, nhưng nơi dùng cho Sword/Unarmed vẫn tự `Mathf.Max(0f, delay)` nên không lỗi runtime).
- `WeaponAttackStep` thêm 2 list mới, độc lập với `hitEvents`/`vfxEvents` cũ:
  - `audioEvents: List<WeaponAttackAudioEvent>` (clip + delay) — phát SFX tuỳ ý theo step, không liên quan gì tới hit.
  - `worldTargetVfxEvents: List<WeaponAttackWorldVFXEvent>` (vfxPrefab + delay + worldOffset + autoDestroyAfter) — spawn VFX tại 1 vị trí WORLD cố định (node/anchor hiện tại), khác `vfxEvents` cũ (offset tương đối theo player).

**`PlayerAppearanceController.cs`** — xoá sạch hệ sprite cũ: field `arrowSpriteRenderers`, `_isCacheArrowIconTranform`, `_arrowIconTransforms`; method `SetArrowSprite`, `CacheArrowIconTranform`, `SetArrowIconTranform`, `ResetArrowIconTranform`. `Initialize`/`SetWeapon`/`SetLayerSorting` đã cập nhật bỏ các lời gọi liên quan.

**`ArrowProjectile.cs`** (đã trải qua nhiều vòng sửa, user tự cập nhật file 1 lần giữa chừng — code hiện tại đã có sẵn `duration` tham số + `callback` + `StopTween`/`OnDisable`):
- `GetFlightDuration(Vector3 targetPos)` — tính trước thời lượng bay bằng đúng công thức nội bộ (`distance/flySpeed`), dùng để đồng bộ với `hitEvent.delay` phía ngoài.
- `SetBaseLocalScale(Vector3 scale)` — **fix bug quan trọng**: `ApplyParentFlipCompensation` cache `_defaultLocalScale` chỉ 1 lần (`Awake`), nếu không update qua method này thì set `localScale` từ `WeaponDataSO.arrowTransform` trước khi bay sẽ **bị ghi đè mất** ngay khi `FlyToAsync` chạy.
- Test riêng theo yêu cầu user: thêm tham số `ignoreTargetHeightOnStraightFlight` (bool) cho `FlyStraightAsync` — giữ nguyên góc bắn ra ban đầu (không tính lại theo target), chỉ dùng `dx` (khoảng cách ngang) để suy ra điểm dừng theo đúng hướng đó. Có fallback an toàn khi góc gần thẳng đứng (`cos(angle)` quá nhỏ → về lại hành vi bay thẳng tới target như cũ, tránh NaN/bay vô cực). **Đây chỉ là code thử nghiệm theo yêu cầu test, CHƯA rõ có được giữ lại/wire vào pipeline chính hay không** — user chưa xác nhận áp dụng chính thức.

**`PlayerSpineAnimator.cs`** — trung tâm hoá toàn bộ logic arrow-visual:
- Field: `idleArrow` (GameObject, anchor theo bone tay — spawn Idle prefab làm con), `moveArrow` (GameObject, cha của các `ArrowProjectile` đang bay — được set position/rotation trùng `idleArrow` mỗi lúc bắn, bật lên khi có sự kiện thả tên).
- **Không còn field `arrowProjectile` cố định nào cả** — mọi mũi tên (kể cả mũi đầu) đều lấy từ pool.
- Pool: `Dictionary<ArrowProjectile, ObjectPool<ArrowProjectile>> _flyArrowPoolsByPrefab` — pool theo TỪNG PREFAB reference (không phải 1 pool cứng), tạo lười (lazy) qua `GetOrCreateFlyArrowPool(prefab)`. Lý do đổi từ "1 pool duy nhất" sang dictionary: hỗ trợ `flyArrowPrefabOverride` theo từng sequence, đồng thời **tự động giải quyết** race-condition (đổi vũ khí giữa lúc tên đang bay → trả nhầm pool) vì mỗi lượt bắn tự giữ đúng tham chiếu `pool` của nó qua closure.
- `SetWeaponArrowVisual(WeaponDataSO weaponData)` — gọi mỗi khi đổi vũ khí (từ `PlayerController.SetWeapon`/`Initialize`): huỷ Idle instance cũ, dispose toàn bộ pool cũ, spawn Idle instance mới theo `idleArrowPrefab`, áp `arrowTransform`.
- `Dispose()` — dọn dẹp (gọi từ `PlayerController.OnDestroy`).
- `PlayBowAttackAsync` — chữ ký hiện tại (bản CUỐI):
```csharp
public async UniTask PlayBowAttackAsync(
    WeaponDataSO weaponData, AttackVariant variant,
    IReadOnlyList<ArrowShotTarget> shots, ArrowProjectile flyArrowPrefab,
    Vector3 durationReferencePosition, ProjectileTrajectoryType? trajectoryOverride,
    CancellationToken ct,
    Action<WeaponAttackStep, CancellationToken> onStepStarted, Action<WeaponAttackStep> onStepEnded,
    Action<WeaponAttackStep, CancellationToken> onMotionStarted, Action<float, CancellationToken> onArrowReleased)
```
  Spine event `"arrow_release"` → snapshot vị trí/rotation `idleArrow` vào `moveArrow`, lấy pool đúng prefab, `firstArrow = pool.Get()`, tính `baseDuration` qua `GetFlightDuration(durationReferencePosition)`, gọi `FireArrowVolleyAsync`.
- `FireArrowVolleyAsync` — lặp qua `IReadOnlyList<ArrowShotTarget>` (struct: `Position`, `DurationMultiplier`, `TriggersHit`), mỗi shot: lấy arrow từ pool (mũi đầu dùng lại `firstArrow`, các mũi sau `pool.Get()` mới), bay với `duration = baseDuration * DurationMultiplier`, nếu `TriggersHit` thì gọi `onArrowReleased?.Invoke(duration, ct)` — **N lần độc lập**, không phải 1 lần chung cho cả nhóm như thiết kế cũ.
- `arrowTrajectoryType` (field, default `Arc`) — trajectory mặc định; có thể override per-call qua tham số `trajectoryOverride` (giải quyết câu hỏi A còn treo từ Summary 3 — quyết định "cả hai": field mặc định + override khi cần, VD `FireBowAtTrapAsync` luôn ép `Arc`).

### 3c. `BowShotPlanner.cs` (file MỚI) — tách hẳn "Bow chọn & bắn" khỏi `PlayerController`

Quyết định kiến trúc quan trọng nhất phiên này: sau khi thêm `ConvergingVolley` (mũi tên hội tụ, tốc độ khác nhau, MỖI mũi trigger hit riêng — không phải 1 tín hiệu chung như `GroupPerEnemy`), logic chọn/bắn tên phình to trong `PlayAttackCoreAsync`. User + tôi thống nhất: **KHÔNG** làm hệ "trigger tổng quát cho mọi vũ khí" (đã bác bỏ hướng này từ trước — rủi ro migrate data lớn, YAGNI vì mới có 2 loại điều kiện kích hoạt), mà chỉ refactor HẸP: tách phần Bow ra thành class tĩnh riêng.

```csharp
public readonly struct ArrowShotTarget { Vector3 Position; float DurationMultiplier; bool TriggersHit; }

public static class BowShotPlanner
{
    public static IReadOnlyList<ArrowShotTarget> BuildTargets(AttackHitEvent hitEvent, IReadOnlyList<Vector3> targetPositions, Vector3 groupAnchorPosition);
    public static int CountHitSignals(AttackHitEvent hitEvent);   // ConvergingVolley → multiShotCount; còn lại → 1
}
```
**Quan trọng — đã sửa 1 lần**: `BuildTargets` LÚC ĐẦU nhận `IReadOnlyList<EnemyEntity>`, nhưng user chỉ ra `FireBowAtTrapAsync` (bắn cung diệt Trap) cũng cần luồng y hệt (1 mũi tên, chờ đúng lúc chạm đích) mà Trap không phải `EnemyEntity` → **đã đổi sang `IReadOnlyList<Vector3>` thuần Vector3**, hoàn toàn không phụ thuộc loại entity nào. Đây là trạng thái CUỐI CÙNG, đúng.

Logic 3 mode:
- `Single`: 1 shot, tại `targetPositions[0]` (hoặc `groupAnchorPosition` nếu rỗng).
- `GroupPerEnemy` (khi `targetPositions.Count > 1`): N shot, mỗi shot 1 vị trí trong `targetPositions`, cùng `DurationMultiplier = 1` (đồng loạt), chỉ shot CUỐI có `TriggersHit = true` (1 tín hiệu hit chung, giữ đúng hành vi combat-per-node cũ).
- `ConvergingVolley`: N shot (theo `multiShotCount`) cùng hội tụ 1 điểm (`groupAnchorPosition` nếu nhiều target, `targetPositions[0]` nếu 1), mỗi shot tự `DurationMultiplier` ngẫu nhiên trong `[1-spread, 1]` (mũi cuối luôn = 1, chậm nhất, tất định), **MỌI** shot đều `TriggersHit = true`.

### 3d. `PlayerController.cs` — chữ ký `PlayAttackAsync` CUỐI CÙNG (đã đổi 3 lần trong phiên, đây là bản mới nhất)

```csharp
public UniTask PlayAttackAsync(
    CancellationToken ct,
    IReadOnlyList<Vector3> targetPositions,
    Vector3 groupAnchorPosition,
    Func<AttackHitEvent, CancellationToken, UniTask> onHit = null,
    bool isBossTarget = false,
    ProjectileTrajectoryType? trajectoryOverride = null)
```
- `PlayAttackCoreAsync` (private) — logic chung mọi vũ khí (chọn `AttackVariant`, VFX/audio/world-VFX theo step qua `OnStepStarted`).
- Với Bow: gọi `ResolveBowAttackAsync` (private, MỚI, tách hẳn phần Bow-only ra khỏi core) — trong đó: check `usesProjectileFlightTiming` từ sequence, `FindBowHitEvent` (quét chuỗi lấy đúng 1 hitEvent có `playTargetHurt=true`), `flyArrowPrefab` qua `GetFlyArrowPrefab(variant)`, gọi `BowShotPlanner.BuildTargets`, tính `durationReferencePosition` (= `targetPositions[0]` nếu đúng 1 target, ngược lại `groupAnchorPosition`).
- **`spawnsArrowVisual` và `waitsForArrowImpact` là 2 biến ĐỘC LẬP** (điểm mấu chốt "Hướng 1" đã chọn ở câu hỏi trước đó): `spawnsArrowVisual` quyết định có bắn tên thật hay không; `waitsForArrowImpact` (= `usesProjectileFlightTiming`) quyết định RIÊNG việc hit có chờ tên bay xong hay chạy theo `delay` cố định. Cho phép: bắn tên thật NHƯNG hit độc lập theo delay (dùng cho "mưa tên" nếu sau này đổi ý dùng arrow thật thay vì world-VFX).
- `CountUpcomingAttackHitEvents(bool isBossTarget)` — dùng `BowShotPlanner.CountHitSignals(hitEvent)` để đếm đúng, thay vì đếm cứng `hitEvents.Count` (quan trọng: nếu không sửa, `ConvergingVolley` N-mũi sẽ bị tính là 1 hit → enemy "chết" ngay từ mũi đầu tiên trong khi các mũi sau vẫn đang bay).
- Đã XOÁ (dead code từ các vòng thiết kế trước, không còn dùng): `PlayGroupAttackAsync`, `WillUseGroupShotAttack`, `PeekNextComboVariant`, `GetArrowIconTransform`.

### 3e. Call site đã cập nhật theo chữ ký mới nhất

- `PlayerAttackState.ExecuteWinSequence`: `var targetPositions = enemies.Select(e => e.GetAttackTargetPosition()).ToList(); await player.PlayAttackAsync(ct, targetPositions, nodePosition, TriggerPlayerHitAsync, isBoss);`
- `PlayerInteractionHandler.FireBowAtTrapAsync`: `await _player.PlayAttackAsync(ct, new[] { trapPosition }, trapPosition, trajectoryOverride: ProjectileTrajectoryType.Arc);` — không truyền `onHit` (an toàn, `PlayBowHitAsync` tự xử lý `onHit == null`), nhờ vậy vẫn đợi đúng tên bay xong mới `trap.PlayInteractVisualAsync`.
- `PlayerInteractionHandler.PlayRewardRoomAmbushCounterAsync`: `await _player.PlayAttackAsync(ct, new[] { targetPos }, targetPos, OnHitAsync);` (targetPos lấy qua `enemy.GetAttackTargetPosition()`).

## 2. Đòn "mưa tên" (arrow rain) — thiết kế đã bàn nhưng CHƯA hoàn thiện chi tiết cuối

Quyết định: KHÔNG dựng hệ `WeaponAttackScatterVFXEvent` riêng — tái dùng `usesProjectileFlightTiming = false` trên 1 `WeaponAttackSequence` (VD gán vào `attackC` hoặc sequence riêng khác), cộng với `worldTargetVfxEvents` (VFX mưa tên spawn tại vị trí node, không cần bán kính rải — user tự config scale của VFX, không cần code phức tạp thêm) + `hitEvents` chạy theo `delay` độc lập như Sword.

Chưa rõ/CHƯA CHỐT: đòn này cuối cùng dùng world-VFX thuần (`worldTargetVfxEvents`, không đụng `ArrowProjectile`) hay có kết hợp bắn tên thật (`spawnsArrowVisual=true` + `waitsForArrowImpact=false`, tận dụng "Hướng 1" mới tách) — 2 lượt cuối cuộc trò chuyện đã rẽ sang thảo luận "converging volley" (mục 3) thay vì chốt nốt phần mưa tên này. **Nếu quay lại việc này, cần hỏi lại user muốn dùng cách nào.**

## 3. Đòn "hội tụ" (Converging Volley) — trạng thái: ĐÃ THIẾT KẾ + CODE XONG (mục 3c ở trên), CHƯA thấy user xác nhận đã áp dụng vào project thật

Lịch sử quyết định (để tránh nhầm các phương án đã bị bác bỏ):
- Phương án A ("3 lượt riêng biệt, mỗi lượt hurt riêng, tụ lực trước lượt cuối" — dùng 4 `WeaponAttackStep` riêng) — **KHÔNG chọn**, chỉ phân tích, không code.
- Phương án B ("1 lần tụ lực, bắn nhiều mũi cùng lúc") — chọn hướng này, sau đó refine thêm: "mỗi mũi tên đến vị trí đều hit event riêng" + "tốc độ khác nhau" → đây chính là `ConvergingVolley` đã code ở mục 3c.
- Đã xác nhận: `FlyArcAsync` hình dạng cung độc lập với `duration` (chỉ phụ thuộc `t`), nên đổi tốc độ giữa các mũi không làm méo dáng bay — an toàn về mặt hình ảnh.
- 2 vấn đề kỹ thuật đã tìm ra VÀ ĐÃ SỬA: (a) đếm hit sai nếu không nhân theo `multiShotCount` → sửa qua `BowShotPlanner.CountHitSignals`; (b) đảm bảo mũi hội tụ CUỐI luôn là mũi CHẬM NHẤT (tất định, không phải ăn may) → sửa bằng cách ép `DurationMultiplier = 1` cho index cuối trong `BuildConvergingVolley`.

## Việc còn treo (ưu tiên theo mức độ quan trọng)

1. **Bug mất VFX ở `attackC`** — cần `PlayerWeaponVFXController.cs` để xác nhận/sửa. Chưa nhận được file này trong suốt conversation dù đã hỏi nhiều lần.
2. Đòn "mưa tên" — chưa chốt world-VFX thuần hay kết hợp arrow thật (xem mục 2).
3. `ignoreTargetHeightOnStraightFlight` trong `ArrowProjectile` — code test đã đưa, chưa rõ có giữ/wire chính thức vào `WeaponDataSO`/pipeline hay chỉ để test rời qua nút `[Button]`.
4. Mọi việc còn treo từ `ConversationSummary_2.md` (coin-fly EndRoom await/Forget, TrapEntity migrate shakeType enum, Cinemachine `GenerateImpulseWithVelocity` API confirm, camera-shake TakeDamage/Earthquake số liệu, subscriber khác của `CoinCollectedEvent`) — **CHƯA được nhắc lại/giải quyết trong phần tiếp nối này**, vẫn còn nguyên trạng thái treo như Summary 3 đã ghi.

---
*File này ghi lại quyết định/trạng thái tới thời điểm tạo — code đầy đủ đã đưa trực tiếp trong lịch sử chat. Đọc cùng `ConversationSummary_2.md` để có bức tranh đầy đủ (coin-fly, combat-feel database, camera shake, bug thiếu hitEvents). Nếu cần xem lại đoạn code cụ thể, hỏi lại và mô tả rõ file/method để tra đúng.*
