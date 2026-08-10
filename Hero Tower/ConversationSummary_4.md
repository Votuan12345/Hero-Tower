# ConversationSummary — Hero War: Bow Attack Overhaul + Combat Timing Fixes

> File này tóm tắt toàn bộ quyết định thiết kế và trạng thái code hiện tại, để tiếp tục làm việc ở đoạn chat mới mà không cần đọc lại lịch sử đầy đủ.

---

## 1. Mục tiêu ban đầu

Xử lý lại cơ chế attack Bow: mũi tên bắn loạt (`GroupPerEnemy`/`ConvergingVolley`) bị chồng khít lên nhau, và Bow cần hỗ trợ đòn nhiều step (như Sword) với khả năng ghi đè timing/visual riêng theo từng step. Trong quá trình làm phát sinh thêm vài bugfix/tính năng nhỏ khác: cơ chế ép `AttackVariant`, công cụ debug timing trong Editor, box "Help Me" cho công chúa, 1 race-condition khiến player "đứng dậy" sau khi thua vì hết giờ, và lệch thời điểm SFX bị đánh so với camera shake.

---

## 2. Kiến trúc Bow Attack — trạng thái hiện tại (sau toàn bộ thay đổi trong session)

### 2.1. Mũi tên chồng khít khi bắn loạt — fix bằng Lateral Offset

**Nguyên nhân gốc**: mọi mũi tên trong 1 loạt bắn dùng chung `startPos` + hướng bắn cố định (`ignoreTargetHeightOnStraightFlight = true`, cố ý bật để tránh mũi tên bị bẻ cong nhìn xấu trong góc nhìn isometric 2D) → khi target trùng nhau (`ConvergingVolley`) hoặc gần nhau (`GroupPerEnemy`), các đường bay trùng lên nhau.

**Fix (Hướng 1 — offset song song, đã chọn sau khi cân nhắc 3 hướng)**: mỗi mũi tên trong loạt dịch `startPos` theo trục **vuông góc với hướng bắn cố định**, toả đều đối xứng quanh tâm theo index (`BuildSymmetricOffsets`). Vì công thức `endPos.x = startPos.x + dx` trong `ArrowProjectile.FlyStraightAsync` luôn ép `endPos.x` về đúng cột X của target bất kể `startPos` bị dịch bao nhiêu, offset chỉ làm các đường bay tách thành hình quạt — **không tái tạo hiện tượng bẻ cong**.

- `AttackHitEvent` thêm field `multiShotLateralSpacing` (world units, tunable per-hitEvent trong Inspector, mặc định `0.35f`).
- `ArrowShotTarget` (struct, `BowShotPlanner.cs`) thêm field `LateralOffset`.
- `ArrowProjectile.FlyToAsync` thêm tham số `lateralOffset`; áp dụng qua method mới `ApplyLateralOffset()` (dịch `transform.position` theo vector vuông góc `releaseAngleRad`, chạy **trước** khi tính bay — không đổi góc bắn).
- **Trạng thái**: đã viết code đầy đủ, **CHƯA có xác nhận test OK** từ người dùng (cuộc trò chuyện chuyển sang topic khác trước khi nhận phản hồi).

### 2.2. `AttackVariant` force — thay `bool isBossTarget` bằng `AttackVariant? forcedVariant`

**Bối cảnh**: cần thêm 1 case ép variant thứ 2 (Sword counter trong Reward Room ambush) ngoài case Boss (`AttackVariant.C`) đã có. Quyết định dùng **nullable `AttackVariant?`** thay vì thêm bool thứ 2 hay tạo enum riêng — tránh tổ hợp bool vô nghĩa, tận dụng đúng enum `AttackVariant` sẵn có.

- **Quy tắc đã chốt**: khi bị force, variant KHÔNG ảnh hưởng nhịp luân phiên A/B của các đòn thường tiếp theo — giống hệt cách `isBossTarget` cũ hoạt động.
- `PlayerController`: `PlayAttackAsync`/`PlayAttackCoreAsync` đổi tham số cuối thành `AttackVariant? forcedVariant`. Thêm 2 method:
  - `ResolveNextAttackVariant(forcedVariant)` — có side-effect (đổi `_lastAttackWasA`) chỉ khi KHÔNG bị force, dùng lúc thực sự đánh.
  - `PeekNextAttackVariant(forcedVariant)` — KHÔNG có side-effect, chỉ xem trước, dùng trong `CountUpcomingAttackHitEvents(AttackVariant? forcedVariant = null)`.
- `PlayerAttackState.ExecuteWinSequence`: `forcedVariant = isBoss ? AttackVariant.C : null`.
- `PlayerInteractionHandler.PlayRewardRoomAmbushCounterAsync`: `forcedVariant: AttackVariant.B` (thay dòng `ForceNextAttackVariant(isA: false)` cũ đang bị comment).
- Xoá hẳn method `ForceNextAttackVariant(bool isA)` — không còn cần (trước đây phải "đặt cờ trước rồi hy vọng đúng nhịp", giờ ép trực tiếp ngay lúc gọi).
- **Trạng thái**: ✅ đã chốt thiết kế và code, không có phản hồi test riêng (được gộp test cùng các thay đổi Bow sau đó).

### 2.3. Bug multi-step Bow: mọi step dùng chung 1 hit-event/shot-plan

**Phát hiện qua thảo luận** (không phải người dùng report trực tiếp, mà do hỏi "cung nhiều step thì sao"): `PlayerController.ResolveBowAttackAsync` (bản cũ) tính `bowHitEvent` (qua `FindBowHitEvent` — tìm hitEvent `playTargetHurt` **đầu tiên trong cả sequence**) và `shots` **1 lần duy nhất trước khi sequence chạy**, dùng chung cho mọi lần `arrow_release` dù event này fire nhiều lần (1 lần/step). Hệ quả: step 2 trở đi luôn bắn/tính hit theo đúng data của step 1, sai lệch với `CountUpcomingAttackHitEvents` (vốn đã đúng vì duyệt per-step) → enemy có thể không chết đúng lúc.

**Điều kiện xác nhận từ người dùng**: mỗi step muốn bắn phải có **đúng 1** hitEvent với `playTargetHurt = true` khi `usesProjectileFlightTiming = true` (đã xác nhận animation hiện tại tuân đúng quy tắc này). Trường hợp "mưa tên" (nhiều hitEvent trong 1 step) chỉ áp dụng khi `usesProjectileFlightTiming = false` — không bị ảnh hưởng bởi thiết kế này (xem 2.3.1).

**Thiết kế fix — `BowShotPlanner.BowStepShotPlan`**:
```csharp
public readonly struct BowStepShotPlan
{
    public readonly AttackHitEvent HitEvent;
    public readonly IReadOnlyList<ArrowShotTarget> Shots;
    public readonly bool UsesProjectileFlightTiming;
    public readonly ArrowProjectile FlyArrowPrefab;
    public readonly ArrowIconTranform IdleArrowTransform;
    public readonly ArrowIconTranform FlyArrowTransform;
    public bool HasHit => HitEvent != null;
}
```
- `BowShotPlanner.BuildStepPlans(weaponData, sequence, variant, targetPositions, nodePosition)` — build sẵn 1 plan cho **từng step**, resolve theo đúng thứ tự ưu tiên step override → sequence → weapon default (xem 2.4).
- `PlayerSpineAnimator.PlayBowAttackAsync` — đổi tham số `shots` (1 danh sách chung) thành `stepPlans` (`IReadOnlyList<BowStepShotPlan>`); tự đếm step hiện tại bằng 1 counter cục bộ (`currentStepIndex`, wrap quanh `onStepStarted` nội bộ — **không đổi chữ ký `PlayAttackAsync` dùng chung với melee**, giữ rủi ro phá luồng ở mức tối thiểu theo đúng yêu cầu của người dùng); khi `arrow_release` fire thì tra đúng `stepPlans[stepIndex]`.
- `PlayerController.ResolveBowAttackAsync` — gọi `BuildStepPlans` 1 lần; `OnArrowReleased(stepIndex, duration, token)` tra đúng plan trước khi `PlayBowHitAsync`; xoá `FindBowHitEvent` (dead code).
- **Không đổi hành vi**: `CountUpcomingAttackHitEvents` (đã đúng per-step từ trước), nhánh `usesProjectileFlightTiming = false` (`ScheduleAttackStepHits`, đã đúng per-step), melee, `FireArrowVolleyAsync`/`ArrowProjectile`, Bow-bắn-Trap, Sword counter.
- **Trạng thái**: ✅ đã code, chưa có xác nhận test riêng (gộp cùng 2.4).

#### 2.3.1. Case "mưa tên" — đã làm từ trước, xác nhận KHÔNG bị ảnh hưởng
Người dùng làm mưa tên bằng: 1 step, `shotMode: Single`, **không tick** `usesProjectileFlightTiming`, mũi tên bắn thẳng lên trời rồi biến mất (không có `arrow_release` chạy hit thật), damage giả lập bằng **5 hitEvent** rải delay khác nhau trong cùng step. Route này đi qua `ScheduleAttackStepHits` (duyệt HẾT `step.hitEvents`, không giới hạn 1) — hoàn toàn tách biệt khỏi `BowStepShotPlan`/`stepPlans`. Quy tắc "1 step = 1 hitEvent" ở 2.3 **chỉ áp dụng khi `usesProjectileFlightTiming = true`**.

### 2.4. Per-step override: timing / prefab / transform

Mở rộng theo yêu cầu: cho phép từng step override riêng `usesProjectileFlightTiming`, `flyArrowPrefab`, và tách `arrowTransform` cũ thành `idleArrowTransform`/`flyArrowTransform` (cũng override được riêng theo step).

- **Convention đã chọn**: "trống (null) = kế thừa mặc định cấp cao hơn" — giống hệt `flyArrowPrefabOverride` cũ đang dùng, **không thêm bool toggle riêng** (đỡ rối Inspector, nhất quán).
- `WeaponDataSO`: tách field `arrowTransform` → `idleArrowTransform` (giữ data cũ qua `[FormerlySerializedAs("arrowTransform")]`) + `flyArrowTransform` (field mới, **cần copy tay** giá trị cũ — xem mục 6).
- `WeaponAttackStep` thêm 4 field: `bool? usesProjectileFlightTimingOverride`, `ArrowProjectile flyArrowPrefabOverride`, `ArrowIconTranform idleArrowTransformOverride`, `ArrowIconTranform flyArrowTransformOverride`.
- `BowShotPlanner.ResolveUsesProjectileFlightTiming(step, sequence)` — helper dùng chung cho cả `PlayerController` (route hit) lẫn `BuildStepPlans` (đóng gói sẵn vào plan).
- **Idle arrow transform** cần xử lý khác Fly arrow: trước đây chỉ `ApplyArrowTransform` 1 lần lúc đổi vũ khí (`SetWeaponArrowVisual`) — giờ phải áp dụng **lại mỗi lần `arrow_appear` fire** (dùng `stepPlans[currentStepIndex].IdleArrowTransform`), vì đây là nơi duy nhất biết đang chuẩn bị hiện idle arrow cho step nào.
- **Trạng thái**: ✅ đã code đầy đủ (4 file: `WeaponDataSO.cs`, `BowShotPlanner.cs`, `PlayerSpineAnimator.cs`, `PlayerController.cs`), người dùng xác nhận "ổn" trước khi yêu cầu implement, nhưng **chưa test trong Editor**.

### 2.5. Công cụ debug: `AttackStepTimingDebugger` (Editor-only)

Mục đích: đếm thời gian (giây) từ lúc 1 attack step bắt đầu chạy, có nút Odin log ra thời điểm hiện tại — dùng để canh chính xác các giá trị `delay` trong `WeaponDataSO` (hitEvents/vfxEvents/audioEvents/motion).

- `PlayerSpineAnimator.PlayAttackAsync` thêm 2 event **chỉ tồn tại trong Editor** (`#if UNITY_EDITOR`): `DebugStepStarted`/`DebugStepEnded` (kèm `stepIndex`), fire tại đúng vị trí gọi `onStepStarted`/`onStepEnded` sẵn có. Áp dụng cho cả melee lẫn Bow (Bow gọi lại đúng hàm này).
- File mới `Assets/_Game/Scripts/ToolEditor/AttackStepTimingDebugger.cs` — subscribe 2 event trên, hiển thị `ElapsedSinceStepStart` (dựa `Time.time`) qua Odin `[ShowInInspector, ReadOnly]`, nút `[Button("Log Current Time")]` log ra Console — hoạt động được cả khi Pause Editor.
- **Trạng thái**: ✅ hoàn thành, chưa có phản hồi đã dùng thử.

---

## 3. Các hệ thống/bugfix khác trong session

### 3.1. Princess "Help Me" box

Yêu cầu: 1 GameObject hiện/ẩn theo chu kỳ (blink), tắt khi công chúa được cứu, xử lý cẩn thận về Home/Load/Init.

- `PrincessEntity` thêm `helpMeBox`, `helpBoxVisibleDuration`/`helpBoxHiddenDuration`, vòng lặp blink chạy qua `CancellationTokenSource` riêng (`_helpBoxCts`), reset ở `Initialize()` (phòng pool tái sử dụng), huỷ ở **cả 2 nơi**: `OnRemoved()` (chốt chặn cuối — luôn tắt khi entity bị gỡ khỏi map, bất kể lý do) và `OnDisable()` override (safety net cho trường hợp bị tắt đột ngột — pool recycle cưỡng bức, về Home, unload scene giữa chừng).
- **Giả định CHƯA xác nhận**: coi `PlayDanceLoop()` (đòn ăn mừng) là tín hiệu "đã được cứu", dừng box ngay tại đó — an toàn dù giả định sai vì vẫn có chốt chặn cuối ở `OnRemoved()`.
- **Câu hỏi còn treo**: (1) `PlayDanceLoop()` có đúng là thời điểm rescue thật không, hay cần hook chỗ khác (`SaveTheGirlState` chưa được gửi để xác nhận); (2) `helpBoxVisibleDuration`/`helpBoxHiddenDuration` nên giữ ở entity (đơn giản) hay chuyển vào `PrincessDataSO` (data-driven per level) — **chưa có quyết định**.
- **Trạng thái**: ⏸️ đã code, đang chờ trả lời 2 câu hỏi trên, chưa test.

### 3.2. Bug: nhân vật "đứng dậy" sau khi thua vì hết giờ (race condition)

**Người dùng báo cáo**: nghi ngờ liên quan tới trường hợp hết thời gian. Đã xác nhận đúng.

**Chuỗi lỗi**: player đang thua combat thật (`PlayerAttackState.ExecuteLoseSequence` chạy dở) → đúng lúc đó timer về 0, `HandleLevelTimeUpFlowAsync` bắt đầu chạy song song (vì `_levelFailed` lúc đó vẫn `false`) → combat kết thúc thật, raise `LevelFailedEvent` → `GameManager.HandleLevelFailed` cancel `_gameStateFlowCts` (chính là token mà nhánh time-up đang `await`) → nhánh time-up nhảy vào `catch (OperationCanceledException)` → gọi `timeUpCutscene.Cleanup()` → `Cleanup()` gọi `_player?.PlayIdleVisualOnly()` **vô điều kiện, không check state** → player vừa chết (đã ở `PlayerDeadState`) bị ép idle ngay sau đó.

**Fix**: `LevelTimeUpCutsceneController.Cleanup()` thêm guard trước dòng cuối:
```csharp
if (_player != null && !_player.StateMachine.IsState<PlayerDeadState>())
    _player.PlayIdleVisualOnly();
```
Chỉ 1 điều kiện, 1 file — mọi nơi gọi `Cleanup()` (catch block, Restart, Home, Hack-skip) tự động được bảo vệ chung.

**Ghi nhận phụ (KHÔNG fix trong session này, nằm ngoài phạm vi bug đang báo)**: case Boss time-up (`PlayBossAsync`) gọi thẳng `_player.SpineAnimator.PlayDieAsync()` (cosmetic), **không** đi qua `StateMachine.ChangeState(DeadState)` — guard trên không bảo vệ được path này, nhưng vì `Cleanup()` không bị race lại ngay sau khi Boss time-up hoàn tất bình thường nên chưa cần xử lý ngay. Cần quay lại nếu phát hiện hiện tượng tương tự riêng ở luồng Boss.

**Trạng thái**: ✅ đã áp dụng fix, đang chờ người dùng test lại.

### 3.3. SFX bị đánh (`PlayPlayerHurt`) lệch thời điểm so với Camera Shake

**Người dùng hỏi kiểm tra**: xác nhận có bug thật — không nhất quán giữa 2 luồng:
- **Player tấn công** (win combat, Sword counter): SFX (`PlayPlayerAttack`) phát **trước** hit-stop/shake (nằm trong `PlayAttackHitAsync`/`PlayBowHitAsync`, chạy trước khi gọi `onHit`).
- **Player bị đánh** (lose combat, ambush thường): SFX (`PlayPlayerHurt`, nằm bên trong `PlayerController.PlayHurtAsync`) phát **sau** hit-stop/shake — vì `PlayHurtAsync` chỉ được gọi ở cuối, sau khi `PlayMergedEnemyHitsAsync`/`PlayRewardRoomAmbushEnemyHitsAsync` đã tự chạy `PlayHitStopAsync` + `PlayShake` ở tầng gọi.

**Fix đã chọn (Hướng A)**: đồng bộ theo kiểu tấn công — SFX phát **ngay lúc trúng đòn**, trước hit-stop/shake.
- `PlayerController.PlayHurtAsync`: bỏ dòng `AudioManager.Instance.PlayPlayerHurt()` — audio giờ do caller tự quyết định thời điểm.
- `PlayerAttackState.PlayMergedEnemyHitsAsync`: gọi `AudioManager.Instance?.PlayPlayerHurt()` ngay đầu mỗi vòng lặp hit (trước `PlayKnockback`/hit-stop/shake), **trừ** hit cuối gây chết (đã có SFX chết riêng qua `PlayDieAsync`).
- `PlayerInteractionHandler.PlayRewardRoomAmbushEnemyHitsAsync`: tính sẵn `finalPower`/`playerWillDie` lên đầu hàm để biết chắc hit nào là killing hit ngay từ vòng lặp đầu, áp dụng cùng logic trên.
- `PlayerInteractionHandler.CollectItemsAsync` (case Trap): **phát hiện phụ quan trọng** — đây cũng gọi `PlayHurtAsync` nhưng không có hit-stop/shake bao quanh, nên khi bỏ SFX khỏi `PlayHurtAsync` sẽ mất tiếng hoàn toàn nếu không xử lý → đã thêm lại `AudioManager.Instance?.PlayPlayerHurt()` ngay tại chỗ, giữ nguyên timing gốc.

**Edge case nhỏ đã ghi nhận, không sửa**: guard `if (_isDying) return;` trước đây bảo vệ luôn cả SFX case Trap (vì nằm trong `PlayHurtAsync`) — giờ tách ra nên về lý thuyết mất bảo vệ đó, nhưng thực tế Trap chỉ resolve từ `IdleState` nên không xảy ra.

**Phạm vi chưa kiểm tra**: SFX tấn công của **enemy** (không phải `PlayPlayerHurt`) — cần file `EnemyEntity.cs` (chưa được gửi trong session này) để xác nhận có bị lệch tương tự không.

**Trạng thái**: ✅ đã áp dụng fix, đang chờ người dùng test lại (cả combat thường và ambush).

---

## 4. Danh sách file đã tạo mới

- `Assets/_Game/Scripts/ToolEditor/AttackStepTimingDebugger.cs` (Editor-only)

## 5. Danh sách file đã sửa

`WeaponDataSO.cs`, `ArrowProjectile.cs`, `BowShotPlanner.cs`, `PlayerSpineAnimator.cs`, `PlayerController.cs`, `PlayerAttackState.cs`, `PlayerInteractionHandler.cs`, `PrincessEntity.cs`, `LevelTimeUpCutsceneController.cs`.

**Chỉ đọc để chẩn đoán, KHÔNG sửa**: `GameManager.cs`, `BaseEntity.cs`.

---

## 6. Việc cần làm trong Unity Editor (checklist setup, không phải code)

- [ ] Test Bow bắn loạt (`GroupPerEnemy`/`ConvergingVolley`) sau khi thêm Lateral Offset — xem mũi tên đã tách rời chưa, có bị "bay ra từ chỗ lạ" không (nếu có, cân nhắc giảm `multiShotLateralSpacing` hoặc chuyển hướng xử lý khác).
- [ ] Với mọi `WeaponDataSO` (Bow) đã setup từ trước: **copy tay** giá trị `idleArrowTransform` (= `arrowTransform` cũ) sang field mới `flyArrowTransform` — nếu không, mũi tên đang bay sẽ dùng transform mặc định thay vì giá trị đã tune.
- [ ] Test đòn Bow nhiều step (mỗi step tự có `arrow_release` + đúng 1 hitEvent `playTargetHurt`) — xác nhận bắn/hit/dead enemy đúng theo từng step.
- [ ] Test các field override mới theo step (`usesProjectileFlightTimingOverride`, `flyArrowPrefabOverride`, `idleArrowTransformOverride`, `flyArrowTransformOverride`).
- [ ] Gắn `AttackStepTimingDebugger` lên Player prefab để dùng khi cần canh timing.
- [ ] Gán `helpMeBox` + set `helpBoxVisibleDuration`/`helpBoxHiddenDuration` cho `PrincessEntity` prefab (sau khi chốt câu hỏi 3.1).
- [ ] Test lại bug "đứng dậy sau khi thua vì hết giờ" (mục 3.2) — cần dựng lại đúng race (thua combat đúng lúc hết giờ) để xác nhận đã hết.
- [ ] Test SFX bị đánh vs camera shake đã đồng bộ đúng thứ tự chưa (mục 3.3), cả combat thường lẫn ambush.

---

## 7. Câu hỏi/điểm còn treo (nếu quay lại)

1. **Lateral Offset (2.1)**: chưa có xác nhận test OK — nếu không đạt, hướng dự phòng đã bàn là "chốt lại đúng target ở ~10-15% cuối quãng đường bay" (kết hợp Hướng 1 + Hướng 3 đã đề cập lúc thảo luận).
2. **Validate rule "1 step = 1 hitEvent"**: đã đề xuất thêm nút Odin cảnh báo (giống các nút Copy/Paste/SetFeelType sẵn có trong `WeaponDataSO`) nếu step nào vi phạm khi `usesProjectileFlightTiming = true` — **chưa làm**, người dùng chưa yêu cầu chính thức.
3. **Princess Help-Me box (3.1)**: cần xác nhận `PlayDanceLoop()` đúng là thời điểm rescue, và quyết định vị trí lưu 2 field duration (entity vs `PrincessDataSO`).
4. **Boss time-up cosmetic-death (3.2)**: không đi qua `DeadState`, guard hiện tại không bảo vệ được — để ngỏ, quay lại nếu phát hiện case tương tự.
5. **SFX enemy tấn công (3.3)**: chưa kiểm tra được vì thiếu `EnemyEntity.cs` — cần gửi file này nếu muốn rà soát tiếp.
6. **`LevelOutcomeFlow` (refactor GameManager bước 5)**: vẫn đang hoãn theo quyết định từ session trước — chưa được nhắc lại trong session này.
