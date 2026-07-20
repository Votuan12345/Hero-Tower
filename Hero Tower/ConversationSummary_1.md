# ConversationSummary — Hero War: Level Timer System + GameManager Refactor

> File này tóm tắt toàn bộ quyết định thiết kế và trạng thái code hiện tại, để tiếp tục làm việc ở đoạn chat mới mà không cần đọc lại lịch sử đầy đủ.

---

## 1. Mục tiêu ban đầu

Thêm hệ thống đếm ngược thời gian (timer) cho mỗi level trong game. Hết giờ = coi như thua (Lose), có cơ chế Revive cộng thêm thời gian. Sau đó mở rộng thêm: hiệu ứng cutscene khi hết giờ (theo từng loại level), và refactor `GameManager` (đang quá lớn) thành các lớp nhỏ hơn.

---

## 2. Kiến trúc Timer — tổng quan luồng

```
Level bắt đầu
   │
   ▼
Intro camera chạy xong → UI tween (nút Home/Replay, booster bar...) chạy xong
   │ (nếu có tutorial: chờ tutorial chạy xong luôn)
   ▼
StartLevelCountdown() → InGameUI.StartCountdown(timerSeconds, HandleLevelTimeUp)
   │
   ▼
Đếm ngược chạy (WorldCounter, format TimeMMSS, blink đỏ khi <= 10s)
   │
   ├─→ Thắng / Restart / Về Home → StopCountdown()
   ├─→ Chết thường (quái/trap) → PauseCountdown() (giữ nguyên giá trị)
   └─→ Hết giờ (0s) → HandleLevelTimeUp() → HandleLevelTimeUpFlowAsync
```

### 2.1. `LevelConfigSO`
- Thêm field `public float timerSeconds = 60f;` — `<= 0` nghĩa là level không có timer (ẩn UI, không bao giờ trigger).

### 2.2. `WorldCounter` (đã được người dùng tự nâng cấp trong lúc thảo luận)
- Hỗ trợ `Pause()/Resume()` dựa trên đồng hồ thực (`Now - clockStart`), không bị trôi (drift).
- `CounterUnit.TimeMMSS` dùng để hiển thị `00:45`.
- `IsRunning`/`Value` là nguồn sự thật (ground-truth) để biết đồng hồ đã tick hết hay còn đang chạy/pause.

### 2.3. `InGameUI` — sở hữu `WorldCounter`
API: `StartCountdown(seconds, onCompleted)`, `StopCountdown()`, `PauseCountdown()`, `ResumeCountdown()`, `EnsureCountdownAtLeast(minSeconds, onCompleted)`.

**`EnsureCountdownAtLeast`** — dùng cho MỌI trường hợp Revive (thay thế hoàn toàn ý tưởng cờ `_timerExpired` đã bị loại bỏ):
```csharp
bool needsFreshStart = _levelCountdown == null || !_levelCountdown.IsRunning || _levelCountdown.Value < minSeconds;
if (needsFreshStart) StartCountdown(minSeconds, onCompleted);
else ResumeCountdown();
```
→ Nếu revive khi còn nhiều thời gian (>= 30s): chỉ resume, giữ nguyên. Nếu còn ít hơn 30s (hoặc đã hết hẳn, kể cả trường hợp hết giờ "chen ngang" bởi cái chết combat thật): luôn đảm bảo có ít nhất 30s. Đây là fix cho 1 bug thực tế đã gặp (xem mục 5).

**Blink đỏ khi <= 10s**: `onTick` callback trong `WorldCounter.Start()` gọi `HandleCountdownTick(value)`, bật/tắt `DOColor` loop Yoyo trên `countdownText` khi qua ngưỡng `countdownWarningThreshold = 10`. Pause/Resume countdown đồng bộ pause/resume luôn tween blink.

### 2.4. `PlayerController` — cờ khoá riêng cho timeout
- `_lockedForTimeUp` (bool) — độc lập hoàn toàn với `_inputEnabled`. Thêm `|| _lockedForTimeUp` vào guard của `HandleFingerDown/Tap/Up`. Reset về `false` trong `Initialize()`.
- `IsMovingAlongPath` — kiểm tra `_moveTween.IsActive() && IsPlaying()` (KHÔNG dùng `IsState<PlayerMovingState>()` vì state không đổi khi nhặt item — xem mục 5).
- `PauseMovementInPlace()/ResumeMovementInPlace()` — gọi `_moveTween.Pause()/Play()` (không `Kill()`, giữ nguyên callback OnComplete/OnWaypointChange).
- `PlayIdleVisualOnly()/PlayMoveVisualOnly()` — chỉ đổi animation Spine, KHÔNG đụng state machine, KHÔNG dùng `PlayDieAsync()` wrapper (tránh set `_isDying = true` bị kẹt vĩnh viễn — xem mục 5).

### 2.5. `GameManager` — logic lõi hết giờ

**Khi timer về 0** (`HandleLevelTimeUp` → `HandleLevelTimeUpFlowAsync`, linked với `_gameStateFlowCts`):
1. Khoá input (`_lockedForTimeUp = true`), khoá booster bar, khoá camera input.
2. Nếu đang di chuyển (`IsMovingAlongPath`): `PauseMovementInPlace()` + đổi anim Idle cosmetic.
3. Nếu không (đang combat/tương tác): `WaitUntil(IsState<PlayerIdleState>)` + failsafe 10s (`TimeUpIdleFailsafeSeconds`), linked cùng token — nếu combat tự thắng/thua thật trước, token bị cancel tự nhiên, không double-trigger.
4. Nếu Win/Lose thật đã xảy ra trước → mở khoá, return (không làm gì thêm).
5. Chạy cutscene theo `levelType` (`timeUpCutscene.PlayAsync`).
6. Set `_currentLoseReason = Timeout`, `_levelFailed = true`, raise `LevelTimeExpiredEvent`, `ShowLosePopup()`.

**Revive theo lý do thua** (`_currentLoseReason`):
- `EnemyOrTrap` → `ExecuteReviveAsync` (player.Revive() thật, animation hồi sinh) + `EnsureReviveCountdown()`.
- `Timeout` → `ExecuteReviveFromTimeoutAsync` (không đụng player.Revive vì player không hề chết) — dọn cutscene, camera snap về, mở khoá, `EnsureReviveCountdown()`, resume movement nếu đã pause.

**Dọn dẹp sạch ở MỌI lối thoát** (Revive / Restart / Home):
- `RestartLevel()`/`GoHome()` đều gọi `timeUpCutscene.Cleanup()` VÀ `player?.ForceStop()` (fix race-condition — xem mục 5).

---

## 3. Cutscene khi hết giờ (theo LevelType) — `LevelTimeUpCutsceneController`

Nguyên tắc: **thuần cosmetic, không đụng gameplay/state thật**, luôn revert sạch khi Revive/Restart/Home.

- **Normal**: Camera lia tới `EndRoomEntity` (rương) → enemy tier 1 (theo theme, lấy từ `TimeUpAmbushDatabaseSO` mới tạo) xuất hiện cạnh rương (dùng `EndRoomEntity.AmbushSpawnOffset`, mirror theo `IsFaceRight`) → rương chạy `PlayAmbushAsync` (tự lo VFX + delay + spawn callback) → `PlayOpenAsync` (KHÔNG gọi `GrantReward()` — tránh phát thưởng thật).
- **Boss**: Spawn `meteorVfxPrefab` tại vị trí player → delay va chạm → `PlayShake` + SFX → `player.SpineAnimator.PlayDieAsync()` (gọi thẳng SpineAnimator, KHÔNG qua `PlayerController.PlayDieAsync` — tránh set `_isDying`).
- **Save the Princess**: Tìm node có CẢ Boss VÀ Princess cùng lúc (`FindNodeWithBossAndPrincess`) — nếu không có, bỏ qua cutscene hoàn toàn. Camera lia tới đó → Boss tấn công (dùng `EnemyDataSO.attackHitEvents`, lấy `hitDelay` = delay lớn nhất trong list làm "đòn kết liễu") → đúng lúc đó Princess chạy `PlayDieAsync`. Chạy song song qua `UniTask.WhenAll(boss.PlayAttackAsync, TriggerDeathAtHitMomentAsync)` — nếu Boss chưa có animation "fight" thật, code vẫn chạy đúng (dùng `AttackHitEvent.DefaultDelay` làm fallback), tự động khớp đúng khi thêm animation sau.

**Cleanup tập trung** (`timeUpCutscene.Cleanup()`): despawn enemy giả (`EntityDespawnRequestedEvent`), reset chest (`ResetCutsceneVisual()` — cần đảm bảo có gọi `HideAmbushVfx()` luôn), destroy meteor instance, princess về `PlayScaredLoop()`, player về `PlayIdleVisualOnly()`.

**File mới tạo**: `TimeUpAmbushDatabaseSO.cs` (map `EnemyTheme → EnemyDataSO tier1`, tạo asset qua `Create → HeroTower → Level → TimeUp Ambush Database`, cần gán trong Inspector của `GameManager`).

**Sửa thêm trong `EndRoomEntity`**: field `ambushSpawnOffset`, `ambushVfxObject` + timing fields, method `PlayAmbushAsync`, `ResetCutsceneVisual`, `HideAmbushVfx`, property `AmbushSpawnOffset`, `IsFaceRight`.

**Sửa thêm trong `PrincessEntity`**: wrapper `PlayDieAsync(ct)` gọi xuống `PrincessSpineAnimator.PlayDie(ct)`.

---

## 4. Camera lock trong lúc cutscene

Phát hiện quan trọng: `CameraController.HandleFingerDown` gọi `KillReturnTween()` (không phải Pause) nếu người chơi chạm màn hình đúng lúc `FocusWorldPositionAsync` đang chạy (`_state == Returning`) — sẽ làm cutscene "vỡ hình" (spawn enemy/mở rương trước khi camera kịp tới đích). Đã thêm `cameraController?.SetInputEnabled(false/true)` ở đầu/cuối `HandleLevelTimeUpFlowAsync`, ở nhánh early-return, ở `catch(OperationCanceledException)`, và ở `ExecuteReviveFromTimeoutAsync`.

---

## 5. Các bug/edge-case quan trọng đã phát hiện và fix

1. **Cancel giữa combat/nhặt item gây desync** (phát hiện sớm, không fix trực tiếp mà THIẾT KẾ TRÁNH): `CollectItemsAsync` chỉ set `CurrentPower` thật SAU vòng lặp collect — nếu cancel giữa chừng, item biến mất khỏi map nhưng power không được cộng. Tương tự nhánh lethal-item: cancel giữa animation chết khiến state machine không biết player đã chết. → Quyết định: KHÔNG BAO GIỜ cancel `_interactionCts` khi hết giờ, chỉ chờ thụ động (`WaitUntil(IsState<Idle>)`).

2. **`_moveTween.Kill()` phá vỡ transition state**: Kill (không complete) khiến `OnMovementComplete` không chạy → `CurrentNode` sai, `MovementCompleted` event không bắn, state machine kẹt ở `MovingState` mãi mãi (phá luôn cơ chế `WaitUntil`). → Dùng `Pause()/Play()` thay vì `Kill()`.

3. **`IsState<PlayerMovingState>()` không đáng tin để phát hiện "đang di chuyển"**: Khi nhặt item, code KHÔNG đổi state (vẫn là `MovingState` trong lúc `CollectItemsAsync` chạy) — đây là chủ đích của người dùng (input vẫn khoá nhờ state cũ chưa `OnEnter` lại), KHÔNG PHẢI bug. → Dùng `IsMovingAlongPath` (kiểm tra tween thật) làm tiêu chí duy nhất, không dùng tên state.

4. **Bug "revive thường không tính lại hết giờ"**: Nếu timer tick về 0 đúng lúc đang chờ Idle, nhưng combat TỰ NHIÊN kết thúc (thua thật) TRƯỚC khi nhánh timeout kịp raise Lose → `HandleLevelFailed` thắng trước, cancel token → Lose popup hiện với reason `EnemyOrTrap` → `ExecuteReviveAsync` gọi `ResumeCountdown()` nhưng `WorldCounter.IsRunning` đã `false` (đã tick hết) → `Resume()` là no-op → đồng hồ "chết" vĩnh viễn. → **Fix bằng `EnsureCountdownAtLeast(30, ...)`** dùng chung cho MỌI đường revive (không cần cờ `_timerExpired` riêng — bị loại bỏ khỏi thiết kế).

5. **`_isDying` bị kẹt `true` vĩnh viễn** nếu dùng `PlayerController.PlayDieAsync()` cho cutscene Boss cosmetic — cờ này chỉ reset ở `Initialize()`/`Revive()` (có guard chỉ chạy khi `IsState<DeadState>`), mà cutscene không đổi state → mọi `PlayHurtAsync` thật sau đó bị chặn âm thầm. → Gọi thẳng `player.SpineAnimator.PlayDieAsync(ct)`, không qua wrapper.

6. **Race-condition Win/Lose đè Restart/Home** (bug thực tế người dùng báo cáo): `PlayerAttackState`/`PlayerInteractionHandler` dùng `player.InteractionToken` (`_interactionCts`) — HOÀN TOÀN TÁCH BIỆT với `_gameStateFlowCts` mà `GameManager` cancel khi Restart/Home. Nếu bấm Replay/Home đúng lúc animation combat/chết đang chạy dở, sequence cũ vẫn chạy ngầm trên token cũ, có thể raise `LevelFailedEvent`/`LevelCompleteEvent` VÀO ĐÚNG LÚC level mới vừa bắt đầu (cờ `_levelCompleted/_levelFailed` vừa reset về false nên guard không chặn được) → level mới bị coi như thua/thắng ngay lập tức. → **Fix**: `player?.ForceStop()` (có sẵn method, cancel `_interactionCts` + `ForceStopMovement` + `ChangeState(Idle, force:true)`) gọi ĐỒNG BỘ ngay đầu `RestartLevel()`/`GoHome()`, trước `.Forget()`.

7. **`timeScale = 0` ngay lập tức KHÔNG tương thích với cutscene**: Ý tưởng ban đầu (đóng băng toàn bộ game bằng `Time.timeScale = 0` ngay khi hết giờ) bị loại bỏ sau khi xác nhận yêu cầu cutscene (camera lia, spawn, animation — đều cần `timeScale = 1` để chạy). Quan trọng: `LosePopup.Show()/Hide()` ĐÃ TỰ QUẢN LÝ `Time.timeScale` từ trước (set 0 lúc Show, set 1 lúc Hide) — đây là cơ chế có sẵn từ lâu, `GameManager` KHÔNG BAO GIỜ tự đụng vào `Time.timeScale`.

---

## 6. Refactor GameManager — tiến độ

**Nguyên tắc xuyên suốt**: `GameManager` vẫn là chủ sở hữu DUY NHẤT của state cốt lõi (`_currentConfig`, `_levelCompleted/_levelFailed`, `_gameStateFlowCts`, `_currentLevelId`). Các lớp mới là stateless flow object, nhận dependency qua `Initialize()`/tham số/callback, không giữ bản sao state riêng. API public trên `GameManager` giữ nguyên chữ ký (delegate mỏng xuống lớp mới) để không phải sửa nơi gọi khác.

| Bước | Lớp mới | Trạng thái |
|---|---|---|
| 1 | `RewardRoomKeyTracker` (namespace `HeroTower.Level`) | ✅ Hoàn thành, đã test |
| 2 | `LevelTimeUpCutsceneController` (`[System.Serializable]`, field trên GameManager để giữ Inspector) | ✅ Hoàn thành, đã test |
| 3 | `LevelIntroFlow` — dùng callback `onGameplayReady` (không biết gì về Timer) | ✅ Hoàn thành, đã test |
| 4 | `LevelTransitionFlow` — dùng 2 callback (`loadLevelConfigAsync`, `finishIntroPhaseAsync`) để không đụng `_currentConfig` trực tiếp | ✅ Hoàn thành, đã test |
| 5 | `LevelOutcomeFlow` (win/lose/revive) | ⏸️ **Hoãn lại theo quyết định của người dùng** — lý do: đây là phần hội tụ nhiều cờ trạng thái nhất, vừa mới sửa xong bug race-condition (mục 5.6), nên để "nguội" ổn định trước khi động vào. Sẽ quay lại nếu sau này phần win/lose/revive phình to thêm đáng kể. |

`GameManager` hiện còn giữ trực tiếp: toàn bộ logic Win/Lose/Revive/Timer-trigger (`HandleLevelFailed`, `TriggerLevelComplete`, `WinFlowAsync`, `LoseFlowAsync`, `ExecuteReviveAsync`, `ExecuteReviveFromTimeoutAsync`, `HandleLevelTimeUp(FlowAsync)`, `EnsureReviveCountdown`, `ShowWinPopup/ShowLosePopup`), cộng với các property/field điều phối chung (`_currentConfig`, `_currentLevelId`, `_gameStateFlowCts`, `CurrentFlowToken`, `CurrentProgressLevelId`).

---

## 7. Danh sách file đã tạo mới

- `LevelTimeExpiredEvent.cs`
- `TimeUpAmbushDatabaseSO.cs`
- `RewardRoomKeyTracker.cs`
- `LevelTimeUpCutsceneController.cs`
- `LevelIntroFlow.cs`
- `LevelTransitionFlow.cs`

## 8. Danh sách file đã sửa

`GameManager.cs`, `InGameUI.cs`, `PlayerController.cs`, `PlayerMovementController.cs`, `BoosterBar.cs`, `LevelConfigSO.cs`, `EndRoomEntity.cs`, `PrincessEntity.cs`.

**Không sửa** (giữ nguyên 100% từ đầu tới cuối): `PlayerInteractionHandler`, `PlayerAttackState`, `PlayerMovingState`, `PlayerIdleState`, `PlayerDeadState`, `PlayerEndRoomState`, `PlayerSaveTheGirlState`, `PlayerStateMachine`, `PlayerSpineAnimator`, `LevelDatabaseSO`, `EnemyEntity`, `BossEntity`, `WorldCounter` (người dùng tự nâng cấp riêng), `FadeUI`, `PopupUI`, `LosePopup`.

---

## 9. Việc cần làm trong Unity Editor (checklist setup, không phải code)

- [ ] Gán `countdownText`/`countdownRoot` trong prefab `InGameUI`.
- [ ] Set `timerSeconds` cho từng `LevelConfigSO` (mặc định 60s).
- [ ] Tạo asset `TimeUpAmbushDatabaseSO`, điền tier-1 enemy theo từng `EnemyTheme`, gán vào `GameManager` (field lồng trong `LevelTimeUpCutsceneController` — do đổi cấu trúc field ở bước 2, cần gán lại nếu Inspector bị mất giá trị).
- [ ] Gán `meteorVfxPrefab` cho cutscene Boss.
- [ ] Chỉnh `ambushSpawnOffset`/`ambushVfxObject`/timing cho từng prefab `EndRoomEntity` (rương).

---

## 10. Câu hỏi/điểm còn treo (nếu quay lại)

- Field `_introduced` trong `GameManager` gốc: xác nhận là dead code, đã bỏ khi tách bước 3 — chưa có phản hồi cuối cùng xác nhận rõ ràng, nên kiểm tra lại nếu thấy thiếu chức năng gì liên quan.
- `RewardRoomKeyTracker`: hành vi "restart cùng level KHÔNG reset key đã nhận" là CHỦ ĐÍCH (chống farm), đã xác nhận, không phải bug.
- Nếu sau này muốn resume Bước 5 (`LevelOutcomeFlow`): nên làm sau khi hệ thống đã chạy ổn định một thời gian, tách theo đúng nguyên tắc callback/state-ownership đã dùng nhất quán ở bước 1-4.
