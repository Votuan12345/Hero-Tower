# ConversationSummary — Hero War: Bow-Trap, Reward Room Sword Counter, Decor Entity, Addressable Refactor, Camera Fixes, UI Reward Fly, Offscreen Teleport Indicator, Game Feel

> File này tóm tắt toàn bộ quyết định thiết kế và trạng thái code sau đoạn chat trước (nối tiếp `ConversationSummary_1.md` — timer/GameManager refactor), để tiếp tục làm việc ở đoạn chat mới mà không cần đọc lại lịch sử đầy đủ.

---

## 1. Cơ chế Trap + Counter bằng Bow

### Thiết kế cuối cùng (đã qua 2 lần đổi hướng)
- **Hướng đầu (đã bỏ)**: dùng stop-offset riêng cho Bow khi đích là Trap (`ApplyDestinationStopOffset` cộng thêm `bowBonus`). Bị revert vì: trap thường có `stopOffset = 0` (đi thẳng vào là chủ đích), set offset cố định (thử nghiệm `10`) bị `Mathf.Min(..., totalLength * 0.8f)` cắt ngắn khi 2 node gần nhau, gây đứng sát/dính tâm trap.
- **Hướng cuối (đang dùng)**: multi-hop dựa theo pathfinding có sẵn. Vì `MapController.FindPath` (BFS) chỉ cho phép node có entity (`IsBlocked`) là điểm dừng cuối cùng của path — node liền trước Trap luôn là 1 vị trí hợp lệ để đứng. Khi cầm Bow và đích là node có Trap:
  - Nếu path chỉ có 2 phần tử (A→B, B là Trap): không di chuyển, bắn ngay tại chỗ.
  - Nếu path dài hơn (A→B→...→Trap): di chuyển thật tới node liền trước Trap, rồi bắn từ đó.
  - Bắn cung dùng đúng pipeline combat Bow có sẵn (`PlayerController.PlayAttackAsync` + `PlayerSpineAnimator.PlayBowAttackAsync` + Spine event `arrow_release` + `ArrowProjectile.FlyToAsync`), không cần thêm animation riêng.
  - Sau khi bắn trúng (`OnArrowHitAsync`): gọi `trap.PlayInteractVisualAsync` + `trap.Collect()` (không gọi `_player.PlayHurtAsync` → không trừ điểm), rồi di chuyển tiếp vào tâm node qua `MoveToNodeCenterAsync` (world-position move, không dùng pathfinding vì `CurrentNode` lúc này đã bằng node đích).

### File đã sửa
- `PlayerMovementController.cs`:
  - `StartNormalTapMovement` mở rộng thêm 2 tham số optional: `resolveOnComplete`, `onArrived` (default giữ nguyên hành vi cũ).
  - Thêm `MoveToNodeCenterAsync(MapNode, CancellationToken)` — dùng `MoveToWorldPositionAsync` nội bộ. **Quan trọng: có set `player.SetCurrentNodeFromMovement(node)` + `RefreshSortingForNode(node)` sau khi tới nơi** — đây là bug đã fix (xem mục Bug).
- `PlayerInteractionHandler.cs`: thêm `TryBuildBowTrapApproach(path, out approachPath, out trap, out trapNode)` và `FireBowAtTrap(trap, trapNode)` / `FireBowAtTrapAsync` (private).
- `PlayerController.cs`: `HandleFingerTap` chèn nhánh rẽ trước khi gọi `StartNormalTapMovement` — nếu `TryBuildBowTrapApproach` trả `true`, di chuyển tới approach-node rồi gọi `FireBowAtTrap` qua callback `onArrived`; nếu approach path chỉ có 1 phần tử (đứng ngay tại chỗ), gọi bắn luôn không di chuyển. Thêm wrapper `MoveToNodeCenterAsync`.
- `ApplyDestinationStopOffset`/`PushFinalPointAwayFromDestinationCenter` đã **revert về nguyên bản gốc** (không còn nhánh bow-trap offset).

### Bug đã phát hiện và fix trong luồng này
**Bug di chuyển "đi lùi"**: Sau khi bắn trap xong và `MoveToNodeCenterAsync` xong, `player.CurrentNode` không được cập nhật (chỉ dịch chuyển transform vật lý, không set node-graph reference) → tap node tiếp theo khiến `FindPath` tính từ node CŨ (trước khi bắn), khiến player di chuyển lùi lại rồi mới đi tiếp. **Fix**: thêm `player.SetCurrentNodeFromMovement(node)` + `RefreshSortingForNode(node)` vào cuối `MoveToNodeCenterAsync`.

### Chưa xử lý / edge-case đã biết nhưng chấp nhận
- Nếu đổi vũ khí khỏi Bow đúng lúc đang di chuyển tới approach-node (trước khi bắn) — animation sẽ tự chạy theo vũ khí hiện tại lúc bắn (không crash, chỉ có thể trông sai). Khả năng xảy ra rất thấp vì Trap luôn là node cuối path, không có chỗ đổi vũ khí giữa đường.
- Chưa đồng bộ với `CalculateProjectedPower` (preview mất điểm trên ground-ring) — theo yêu cầu người dùng, chưa cần làm.

---

## 2. Cơ chế Reward Room Ambush + Counter bằng Sword

### Thiết kế
- "Rương ? — thưởng lớn hoặc ambush" **đã có sẵn từ trước** qua `RewardRoomDataSO.contentMode` (`Rewards`/`EnemyAmbush`), không cần thêm xác suất random lúc mở — đây là quyết định ở tầng level-design, không phải runtime.
- Counter: nếu player đang cầm `WeaponType.Sword` HOẶC `WeaponType.Sword_God` (cả 2 đều tính), khi bị ambush:
  - Enemy KHÔNG tự đánh nữa (bỏ `enemy.PlayAttackAsync`) — thay vào đó player tự động chạy đòn tấn công B (`PlayerController.ForceNextAttackVariant(isA: false)`), dùng đúng 1 timeline duy nhất (hit-event của chính đòn tấn công player) để tránh lệch nhịp giữa 2 timeline độc lập (bug đã gặp và sửa — xem bên dưới).
  - Mỗi hit event không phải hit cuối → enemy `PlayHurtAsync`; hit cuối → enemy `PlayHitFeedbackAsync` + `PlayDieAsync` (chết thật bằng animation, không giấu-sau-khói ngay).
  - Sau khi chết, vẫn chạy `PlayAmbushCloseVFXAsync` (đóng khói) như luồng gốc, rồi `rewardRoom.MarkAmbushResolved()` + `Collect()`.
  - Camera shake/hit VFX/vibration lấy từ chính `AttackHitEvent` của đòn tấn công player (giống `PlayerAttackState.TriggerPlayerHitAsync`), không phải từ enemy.
  - Không cộng điểm dù thắng bằng Sword hay không — `ResolveAmbushEnemy(enemy, true)` với `PowerGained = 0` đã có sẵn từ code gốc, không cần sửa gì thêm.
- Không có Sword: giữ nguyên 100% luồng gốc (player ăn đòn theo timeline enemy, có thể chết, enemy bị xoá âm thầm sau khói không có animation chết).

### Bug đã gặp và sửa trong lúc làm
Lần đầu triển khai dùng **2 timeline song song** (enemy tự đánh theo `AttackHitEvent` + player phản công riêng) → bị lệch nhịp animation. **Fix**: bỏ hẳn enemy tự đánh, chỉ dùng 1 timeline duy nhất là hit-event của đòn tấn công player (giống cách combat thắng thường hoạt động trong `PlayerAttackState.ExecuteWinSequence`).

### Ảnh hưởng của Revive — đã xác nhận, không cần xử lý thêm
- Nhánh Sword không có đường chết → Revive không bao giờ chạy trong lúc counter.
- Nhánh không-Sword: nếu player chết (`playerDied == true`), `rewardRoom.Collect()` KHÔNG được gọi (rương vẫn active, chưa despawn) → sau Revive, `player.ResolveCurrentNode()` sẽ resolve lại đúng node đó → **spawn enemy ambush MỚI, phải đánh lại**. Đây là hành vi đã tồn tại từ trước (từ `ConversationSummary_1.md`), người dùng xác nhận đây là chủ đích ("chết thì phải đối đầu lại"), **không sửa**.

### File đã sửa
- `PlayerController.cs`: thêm `ForceNextAttackVariant(bool isA)`, `CountUpcomingAttackHitEvents()`.
- `PlayerInteractionHandler.cs`: `PlayRewardRoomAmbushEnemyInteractionAsync` thêm nhánh rẽ đầu hàm (`if (HasSwordEquipped())`), thêm `HasSwordEquipped()`, viết lại hoàn toàn `PlayRewardRoomAmbushCounterAsync` (bỏ `PlayPlayerCounterAttackAsync` cũ, gộp logic vào 1 hàm bám theo hit-event của player).

---

## 3. Sword Booster Interactable — đổi từ MovementCompleted sang IdleStateEntered

### Vấn đề
`GameManager.HandleMovementCompleted` (gọi `RefreshSwordBoosterInteractable`) trước đây bind vào `player.MovementCompleted` — event này bắn ngay khi tween di chuyển xong, TRƯỚC KHI interaction (combat/reward room/trap...) chạy xong. Muốn đổi: chỉ refresh khi player thực sự chuyển hẳn về `IdleState`.

### Giải pháp
- `PlayerController.cs`: thêm event mới `IdleStateEntered`, thêm `NotifyIdleStateEnteredFromState()` (internal).
- `PlayerIdleState.cs`: cần gọi `player.NotifyIdleStateEnteredFromState()` ở cuối `OnEnter()` (file chưa được xem trực tiếp trong đoạn chat, chỉ suy luận theo pattern `PlayerMovingState` — **cần xác nhận lại vị trí chèn khi tiếp tục**).
- `GameManager.cs`: `OnEnable`/`OnDisable` đổi `player.MovementCompleted += HandleMovementCompleted` thành `player.IdleStateEntered += HandleIdleStateEntered`; đổi tên hàm `HandleMovementCompleted` → `HandleIdleStateEntered` (nội dung giữ nguyên, chỉ gọi `RefreshSwordBoosterInteractable()`); `CheckInteractableSwordBooster()` gọi `HandleIdleStateEntered()`.

### Lưu ý
- `Initialize()` gọi `ChangeState(IdleState, force: true)` sẽ tự fire thêm 1 lần ngoài `CheckInteractableSwordBooster()` đã gọi tay — vô hại (chỉ tính lại 1 bool).
- Các nhánh không đổi về `IdleState` ở cuối (SaveTheGirlState/EndRoomState/DeadState) sẽ không fire `IdleStateEntered` — coi là đúng ý (sắp qua state khác hẳn/level kết thúc).

---

## 4. CameraController — 2 bug fix

### Bug 1: Pan bị lệch tâm theo trục Y (đã fix)
**Nguyên nhân**: `PanAnchor()` clamp trực tiếp trên `Anchor.position` (world), nhưng điểm camera thực sự "nhìn vào" là `Anchor.position + Cinemachine Framing Transposer's m_TrackedObjectOffset` (game này set `(0, 10, 0)`). Offset 10 làm khoảng cho phép kéo bị lệch tâm — kéo lên thì dư, kéo xuống thì bị chặn sớm.

**Fix**:
```csharp
public void PanAnchor()
{
    var offset = _framingTransposer != null ? _framingTransposer.m_TrackedObjectOffset : Vector3.zero;
    Vector3 framedPos = Anchor.position + offset;
    framedPos.x = Mathf.Clamp(framedPos.x, -_anchorLimtX, _anchorLimtX);
    framedPos.y = Mathf.Clamp(framedPos.y, -_anchorLimitY, _anchorLimitY);
    Anchor.position = framedPos - offset;
}
```

### Bug 2: Giới hạn pan không cập nhật theo zoom (đã fix)
**Nguyên nhân**: `UpdateAnchorLimits()` chỉ gọi 1 lần ở `Awake()`, không gọi lại khi `HandleZoom()` đổi `orthographicSize` → giới hạn cũ dần sai lệch khi zoom out (rìa màn hình có thể lộ ra ngoài biên map).

**Fix**: đổi `UpdateAnchorLimits()` nhận tham số `orthographicSize` (dùng thẳng giá trị vừa tính `newSize`, KHÔNG đọc lại `_mainCamera.orthographicSize` ngay vì Cinemachine Brain có thể áp dụng trễ 1 frame). Gọi `UpdateAnchorLimits(newSize)` + `PanAnchor()` (re-clamp ngay) ở cuối `HandleZoom()` sau khi set size mới, và trong `ResetCamera()`.

### File đã sửa
- `CameraController.cs`: `PanAnchor()`, `UpdateAnchorLimits(float)`, `HandleZoom()`, `ResetCamera()`, `Awake()` (gọi `UpdateAnchorLimits(_mainCamera.orthographicSize)`).

---

## 5. Refactor Addressable Providers — 2 lớp Core mới

### Bug phát hiện được (lý do chính đáng để gộp)
So sánh `MapAddressableProvider` (đúng — có cờ `loadedNewHandle`, chỉ release handle nếu chính mình vừa tạo) với `LevelBackgroundController` gốc (sai — release vô điều kiện `if (_handles.ContainsKey(key))`, có thể release nhầm handle đang được nơi khác dùng chung khi bị cancel giữa chừng). **`LevelBackgroundController` được xử lý riêng ở mục 6, dùng lại `AddressableHandleCache` nên tự động ăn fix này.**

### 2 lớp mới trong `Core/`
- **`AddressableHandleCache`**: lõi load/cache/release theo `AssetReferenceGameObject`, đã có cờ an toàn chống race-condition cancel.
- **`AddressablePrefabByDataCache<TData>`**: cache theo `EntityDataSO` cụ thể + editor fallback (delegate, tự bọc `#if UNITY_EDITOR` ở nơi gọi) + preload theo batch.

### File đã refactor (API public giữ nguyên 100%, không cần sửa nơi gọi)
- `EnemyAddressableProvider.cs`, `ItemAddressableProvider.cs`: viết lại dùng `AddressablePrefabByDataCache<TData>`, còn ~25 dòng mỗi file.
- `MapAddressableProvider.cs`: viết lại phần load nội bộ dùng `AddressableHandleCache`, giữ nguyên toàn bộ logic instantiate/error-handling.
- `LevelBackgroundController.cs` **đã xử lý ở mục 6 riêng** (lúc refactor 3 file trên, cố ý loại `LevelBackgroundController` ra để xử lý sau).

---

## 6. LevelBackgroundController — load async theo MapType, giữ instance khi cùng theme

### Yêu cầu
Background giờ là 1 GameObject được instantiate (giống map prefab), cần load/await như map, và **giữ nguyên instance khi restart cùng level HOẶC level tiếp theo cùng MapType** (chỉ đổi object khi khác MapType) — tương tự cơ chế `_hasCurrentTheme`/`_currentTheme` mà `LevelLoader` đã dùng cho enemy theme.

### Thiết kế
- `LevelBackgroundController.EnsureBackgroundAsync(MapType, CancellationToken)`: so sánh `_currentMapType`, nếu không đổi thì bỏ qua (giữ instance); nếu đổi, load qua `AddressableHandleCache`, destroy instance cũ, instantiate cái mới.
- `ReleaseAll()`: destroy instance + release handle — chỉ gọi khi về Home.
- `GameManager.LoadLevelImmediateAsync`: chèn `await levelBackgroundController.EnsureBackgroundAsync(config.mapType, flowToken)` ngay sau khi `LevelLoader.LoadLevelAsync` trả về config hợp lệ, trước `StartLevel()` — nằm trong đúng khoảng loading screen còn che màn hình, KHÔNG cần sửa `LevelTransitionFlow.cs`.
- `GameManager.GoHomeFlowAsync`: thêm `levelBackgroundController?.ReleaseAll();` cạnh `_levelLoader?.ReleaseAddressableEntities()`.
- `StartLevel()` vẫn giữ nguyên dòng `levelBackgroundController?.ApplyColorTheme(...)` cũ (không xoá, phòng trường hợp có nơi khác gọi `StartLevel` trực tiếp).

### File đã sửa
- `LevelBackgroundController.cs` (viết lại hoàn toàn, dùng `AddressableHandleCache`).
- `GameManager.cs`: `LoadLevelImmediateAsync`, `GoHomeFlowAsync`.

---

## 7. Decor Entity — entity trang trí ăn theo entity chính

### Bối cảnh yêu cầu
Decor (ví dụ: khối coin trang trí quanh rương, tường cạnh trap-bom) không có logic riêng, nhưng phải phản ứng theo vòng đời của entity chính đứng cùng node — xoá theo khi entity chính bị xoá, ẩn theo (không xoá) khi entity chính chỉ tạm ẩn (case rương ambush thua — model chỉ `HideModel()`, không `Collect()`).

### Cơ chế lõi (2 event tách biệt trên `BaseEntity`)
- **`event Action Removed`**: bắn 1 lần trong `OnRemoved()` (one-shot, tự null sau khi invoke để tránh treo reference khi entity được pool tái sử dụng). Reset lại (`Removed = null`) trong `Initialize()`.
- **`event Action<bool> VisibilityChanged`**: bắn khi entity ẩn/hiện mà KHÔNG xoá — hiện có ở `RewardRoomEntity.ShowModel()/HideModel()` (thêm `NotifyVisibilityChanged(true/false)` vào 2 hàm này).
- **`virtual bool IsDecorTarget => true`** trên `BaseEntity` — property lọc "entity nào đáng để Decor bám theo". Override `false` trên `ItemEntity` và `CoinEntity` (nhặt vặt, không phải đối tượng chính). Override lại `true` trên `TrapEntity` (dù kế thừa `ItemEntity`, vẫn được coi là đối tượng chính).

### Pairing — Hướng A (tự động theo node, đã chọn thay vì pairing tường minh qua config)
Sau khi `LevelLoader.SpawnEntities` spawn xong toàn bộ entity trong level, chạy post-pass `LinkDecorEntities()` (giống pattern `ApplyTeleportGatePairVisuals()` có sẵn): với mỗi node có `DecorEntity`, gom các entity khác thoả `IsDecorTarget == true`, gọi `decor.LinkTargets(targets)`. Decor đếm số target còn sống — khi Removed count về 0 mới tự gỡ. Cách đếm-về-0 (thay vì pair 1-1) tự động xử lý node có nhiều enemy.

### `DecorDataSO.removalMode`
- `Immediate`: gỡ ngay khi target cuối `Removed`.
- `PlayVisualThenDespawn`: chờ chạy hết `IItemInteractVisual` (dùng lại interface có sẵn từ `TrapEntity`) rồi mới gỡ — dùng cho case cần animation (tường sập...).

### Ví dụ hành vi quan trọng (đã giải thích rõ cho người dùng)
- Rương ambush + decor coin, player thua (chết) → rương chỉ `HideModel()` (raise `VisibilityChanged(false)`, KHÔNG raise `Removed`) → decor chỉ ẩn theo, KHÔNG xoá. Sau Revive đánh lại, nếu thắng → rương `Collect()` thật (raise `Removed`) → decor mới thực sự biến mất. Hành vi này tự động đúng nhờ tách 2 kênh event, không cần thêm điều kiện đặc biệt.

### File mới
- `DecorDataSO.cs` (kế thừa `EntityDataSO`, có `removalMode`, `addressablePrefab`).
- `DecorEntity.cs` (kế thừa `BaseEntity`, có `LinkTargets`, `HandleTargetRemoved`, `HandleTargetVisibilityChanged`, `ResolveRemovalAsync`).
- `DecorAddressableProvider.cs` (dùng `AddressablePrefabByDataCache<DecorDataSO>`, ~25 dòng).

### File đã sửa
- `EntityType.cs` (Map namespace): thêm giá trị `Decor`.
- `BaseEntity.cs`: thêm `event Action Removed`, `event Action<bool> VisibilityChanged`, `virtual bool IsDecorTarget => true`, `NotifyVisibilityChanged` (protected helper), sửa `Initialize()` (reset `Removed = null`) và `OnRemoved()` (invoke + null event).
- `ItemEntity.cs`: `override bool IsDecorTarget => false`.
- `TrapEntity.cs`: `override bool IsDecorTarget => true`.
- `CoinEntity.cs`: `override bool IsDecorTarget => false` (không sửa gì khác, `Collect()`/`Initialize()` giữ nguyên).
- `RewardRoomEntity.cs`: `ShowModel()`/`HideModel()` thêm gọi `NotifyVisibilityChanged`.
- `EntityDataSO.cs`: `UsesAddressableRuntimePrefab` thêm nhánh `DecorDataSO`.
- `EntitySpawner.cs`: thêm tham số constructor `DecorAddressableProvider`, thêm `SpawnDecor(...)`, thêm nhánh trong `ResolvePrefab`.
- `LevelLoader.cs`: thêm field/constructor `DecorAddressableProvider`, preload trong `LoadLevelAsync`, bundle release trong `ReleaseItemAddressables`, thêm `LinkDecorEntities()` gọi cuối `SpawnEntities`, thêm case `DecorDataSO` trong `SpawnEntry`.

---

## 8. Win Popup & Treasure Popup — hiệu ứng coin bay + chống double-click

### Bối cảnh
Người dùng cung cấp code cũ từ dự án khác: `RewardCollector.cs` (spawn/fly/collect coin), `RewardEffectQueue.cs` (semaphore hàng đợi), `RewardValue.cs` (chỉ có field `int Value`), `RewardUI.cs` (không dùng, chỉ tham khảo ý tưởng).

### Bug quan trọng đã fix trong `RewardCollector` gốc
Code gốc **thiếu `SetUpdate(true)`/`ignoreTimeScale: true`** ở hầu hết tween/delay — vì `WinPopup`/`TreasurePopup` set `Time.timeScale = 0f` lúc Show, nếu port nguyên xi, coin sẽ **đứng im không bay**. Đã sửa toàn bộ: mọi `DOTween` thêm `.SetUpdate(true)`, mọi `UniTask.Delay` thêm `ignoreTimeScale: true`. Thêm tham số `externalToken` linked với token huỷ của MonoBehaviour.

### Quyết định thiết kế
- **Bỏ `RewardEffectQueue`**: không cần vì mỗi popup chỉ gọi coin-fly đúng 1 lần/vòng đời, `canClick` đã chặn double-click từ trước.
- **`CurrencyDisplay` thêm "chế độ thủ công"**: `BeginManualUpdate()` (bỏ qua `CurrencyChangedEvent`), `ApplyManualValue(int)` (set số theo điều khiển ngoài), `EndManualUpdate()` (tắt chế độ thủ công + luôn `Refresh()` lại từ `DataManager` để tự sửa mọi sai lệch). Thêm `CoinFlyTarget` (RectTransform đích bay, fallback = `transform`).
- **WinPopup**: cộng tiền ngay lập tức (`DataManager.AddCurrency`) nhưng `CurrencyDisplay` ở chế độ thủ công, số hiển thị **leo dần** theo từng đồng coin đáp xuống (qua `RewardCollector.OnRewardCollected`), `EndManualUpdate()` sau khi bay xong rồi mới `Hide()`.
- **TreasurePopup**: tiền đã cộng ngay lúc lật từng ô (không đổi) — coin bay lúc bấm Continue chỉ là **hiệu ứng hình ảnh tổng kết**, không cộng thêm gì (phương án (a) đã chọn).
- **Chống click trong lúc bay**: thêm `CanvasGroup interactionDimGroup`, làm mờ (alpha giảm) trong lúc coin đang bay — không cần disable interactable vì `canClick` đã chặn logic từ trước.

### File đã sửa
- `RewardCollector.cs` (sửa timeScale bug + nhận CancellationToken ngoài).
- `CurrencyDisplay.cs` (thêm manual mode + CoinFlyTarget).
- `WinPopup.cs` (thêm field `currencyDisplay`/`rewardCollector`/`coinRewardPrefab`/`interactionDimGroup`, viết lại `Proceed`).
- `TreasurePopup.cs` (thêm field tương tự, viết lại `OnClickContinue`, thêm `GetTotalRevealedCoinValue()`).

### Checklist setup Editor còn treo
- Gán `currencyDisplay`/`rewardCollector`/`coinRewardPrefab` cho cả 2 popup.
- Gán `RewardCollector.spawnParent`/`spawnOrigin` đúng layer hiển thị.
- Thêm `CanvasGroup` quanh khu nút bấm, gán `interactionDimGroup`.
- Gán `CurrencyDisplay.coinFlyTarget` đúng icon coin HUD.

---

## 9. OffscreenIndicatorController — thêm indicator cho Teleport Gate

### Thiết kế cuối (sau 2 lần lặp)
- **Lần 1 (đã bỏ)**: vẽ thẳng từ `_teleportCache`, không giới hạn số lượng/hướng.
- **Lần 2 (đang dùng)**: thêm hẳn 1 bộ direction-slot riêng cho teleport (độc lập với slot enemy vì dùng list item khác `_teleportItems` ≠ `_items`), mỗi hướng chỉ hiện tối đa 1 teleport gate (giống cơ chế enemy) — tiêu chí chọn "ai thắng slot" là khoảng cách gần nhất tới player (đơn giản hơn enemy vì không cần `PathLength`/`Power`).
- Tái dùng `IsVisible(viewport)` và `TryGetDirection(viewport, out _)` có sẵn (đã tự động xử lý `showVerticalIndicators`).
- Icon: `gate.Icon` (từ `BaseEntity.Icon`), fallback riêng `teleportIcon` (field mới, khác `fallbackIcon` của enemy). `power = 0` khiến `powerText` tự ẩn.
- Không throttle theo `refreshInterval` (số lượng teleport gate rất ít trong 1 level).

### File đã sửa
- `OffscreenIndicatorController.cs`: thêm field `teleportIcon`; thêm state `_teleportCache`, `_teleportItems`, `_teleportTargets`, `_teleportDirectionTargets`, `_hasTeleportDirectionTarget`, `_teleportCacheDirty`; thêm struct `TeleportIndicatorTarget`; thêm `RebuildTeleportCache()`, `RefreshTeleportTargets()`, `TrySetTeleportDirectionTarget()`, `AddTeleportDirectionTarget()`, `ClearTeleportDirectionTargets()`, `UpdateTeleportIndicators()`, `EnsureTeleportItemCount()`, `HideAllTeleportItems()`; sửa `OnEnable`/`OnLevelStarted`/`LateUpdate`/`ClearRuntimeCache` để tích hợp.

### Giả định cần xác nhận khi quay lại
`TeleportGateEntity` được giả định kế thừa `BaseEntity` (có `Icon`/`IsActive`/`transform`) — dựa theo cách nó được dùng nhất quán ở nơi khác, **chưa từng xem trực tiếप `TeleportGateEntity.cs`**. Nếu build lỗi ở các dòng liên quan, cần xem file này.

### Vấn đề thẩm mỹ chưa xử lý
Enemy và Teleport có thể cùng chiếm 1 hướng (ví dụ cả 2 đều "Left") → 2 icon có thể đứng gần/đè nhau trên UI. Chưa thêm offset tách biệt — cần test bằng mắt trước khi quyết định có cần sửa không.

---

## 10. Game Feel — các cải thiện đã áp dụng

### Bối cảnh
Người dùng hỏi ý tưởng cải thiện "feel" tổng thể. Đưa ra 7 mục, đã đi sâu 4 mục theo đúng tần suất/impact (traversal loop trước, combat sau):

| # | Mục | Trạng thái |
|---|---|---|
| 6 | Input feedback (hover/tap) | ✅ Xong |
| 4 | Squash & stretch lúc dừng chân | ✅ Xong |
| 1 | Hit-stop | ✅ Xong (A/B/C/D) |
| 2 | Knockback | ✅ Xong (A/B/C/D) |
| 3 | Escalating feedback theo combo | Chưa code — chỉ cần tune `shakeForce` tăng dần trong Inspector (data-only), không cần sửa code |
| 5 | Death impact (particle vỡ, xoay khi chết...) | Chưa code |
| 7 | Số liệu combat bay có biến thiên theo lượng ăn | Một phần đã làm ở mục 8 (coin popup); riêng trong combat chưa làm |

**4 điểm hook dùng xuyên suốt cho Hit-stop/Knockback** (ký hiệu A/B/C/D, dùng lại trong toàn bộ phần này):
- **A** = `PlayerAttackState.TriggerPlayerHitAsync` (combat thắng thường).
- **B** = `PlayerAttackState.PlayMergedEnemyHitsAsync` (combat thua thường).
- **C** = `PlayerInteractionHandler` — Sword counter (`OnHitAsync` trong `PlayRewardRoomAmbushCounterAsync`).
- **D** = `PlayerInteractionHandler.PlayRewardRoomAmbushEnemyHitsAsync` (ambush không-Sword).

### 10.1. Input feedback — `NodeEffectController`
**Phát hiện**: `ShowHoverEffect` nhận `isValidTarget` nhưng KHÔNG dùng; `ShowTapConfirmEffect`/`ShowInvalidTapEffect` hoàn toàn rỗng (TODO). Node trống **không thể** là đích tap trực tiếp (`MapNode.IsInteractable => _entities.Count > 0`, collider chỉ bật khi có entity) → không cần marker riêng cho node trống, mọi node hover/tap luôn có ít nhất 1 entity.

**Timing đã chốt**: đổi màu outline ngay lúc `HandleFingerDown` (phản hồi sớm nhất); shake + rung máy chỉ ở `HandleFingerTap` và chỉ khi invalid (tránh trùng lặp vì Tap luôn xảy ra sau Down).

**File đã sửa**:
- `BaseEntity.cs`: thêm overload `SetOutline(bool, Color)` (giữ nguyên `SetOutline(bool)` gọi overload mới với `defaultOutlineColor`), thêm field `defaultOutlineColor`; thêm `PlayInvalidTapShake()` (dùng `model.DOShakePosition`, field `invalidShakeDuration/Strength/Vibrato`).
- `NodeEffectController.cs`: `ShowHoverEffect` dùng `isValidTarget` chọn `validColor`/`invalidColor` (xanh/đỏ), đổi `node.Entities` → `node.BaseEntities` để gọi được overload màu; `ShowInvalidTapEffect` gọi `PlayInvalidTapShake()` trên từng entity + raise `VibrationRequestedEvent`.

### 10.2. Squash & Stretch lúc dừng chân
**Phạm vi đã chốt**: chỉ áp dụng khi `resolveInteraction == true` trong `OnMovementComplete` (tự động loại trừ case dừng để bắn cung Trap, vì đó luôn gọi `resolveOnComplete: false`). Không áp dụng cho Teleport (không có tween di chuyển) hay `MoveToWorldPositionAsync` (Princess/Trap approach).

**Cơ chế**: tween scale Y trên `visualRoot` (không đụng `transform` gốc) — an toàn tuyệt đối với pathfinding/sorting/resolve vì fire-and-forget (không `await`).

**File đã sửa**: `PlayerMovementController.cs` — thêm field `squashScaleY = 0.85f`, `squashDuration = 0.12f`, `squashEase`; thêm `_squashTween`; thêm `PlayLandingSquash()`; gọi trong `OnMovementComplete` khi `resolveInteraction == true`; dọn dẹp trong `OnDisable()`/`Dispose()`.

### 10.3. Hit-stop
**Cơ chế**: `SkeletonAnimation.timeScale` (field riêng từng skeleton của Spine-Unity, độc lập hoàn toàn với `Time.timeScale` toàn cục — vốn quy ước chỉ dành cho popup). Utility dùng chung `Core/HitStopUtility.PlayAsync(duration, ct, params Action<float>[] freezeActions)` — set `0f` rồi `await UniTask.Delay(ignoreTimeScale: true)` rồi `finally` luôn phục hồi `1f` (chống kẹt đóng băng vĩnh viễn nếu bị cancel giữa chừng).

**Phạm vi đã chốt**: chỉ hit-stop ở **hit cuối/đòn kết liễu** (không phải mọi hit trong combo) — tránh dồn cục khi combo có nhiều hit sát nhau (đã có `EnemyHitMergeWindow = 0.05f` cho thấy hit có thể rất sát nhau). Thời lượng: `HitStopUtility.DefaultDuration = 0.08f` (đã tăng từ 0.05f ban đầu).

**Bug quan trọng đã fix (2 lần)**:
1. **Thứ tự sai**: lần đầu code hit-stop SAU KHI shake/VFX đã bắn — khiến freeze "lạc lõng", không khuếch đại được hiệu ứng. **Fix**: đóng băng phải là bước ĐẦU TIÊN tại đòn kết liễu, rồi shake+VFX+rung máy+bắt đầu chết nổ ra đồng loạt ngay lúc tan băng.
2. **VFX không bị đóng băng**: `SkeletonAnimation.timeScale` chỉ đóng băng animation xương, không đụng `ParticleSystem` (chạy theo thời gian thực riêng) → VFX (vệt kiếm, máu bắn...) vẫn chạy xuyên qua lúc skeleton đứng hình. **Fix**: thêm `SetActiveVfxPaused(bool)` trên cả `EnemyEntity` (duyệt `_attackVfxInstances`/`_weaponHitVfxInstances`, `ParticleSystem.Pause(true)/Play(true)`) và `PlayerWeaponVFXController`/`PlayerController.SetWeaponVfxPaused` (duyệt `_weaponVfxInstances`), truyền thêm vào danh sách freeze-actions.

**File mới**: `Core/HitStopUtility.cs`.

**File đã sửa**:
- `PlayerSpineAnimator.cs`: thêm `SetTimeScale(float)`.
- `EnemySpineAnimator.cs`: thêm `SetTimeScale(float)` (áp cho cả `mainSkeleton` và `dieSkeleton`).
- `EnemyEntity.cs`: thêm `SetAnimationTimeScale(float)` (wrapper), thêm `SetActiveVfxPaused(bool)` + `SetInstanceVfxPaused` (static helper).
- `PlayerWeaponVFXController.cs`: thêm `SetActiveVfxPaused(bool)` + `SetInstanceVfxPaused` (static helper).
- `PlayerController.cs`: thêm `SetWeaponVfxPaused(bool)` (wrapper).
- `PlayerAttackState.cs`: thêm const `HitStopDuration`, thêm `PlayKillingHitStopAsync(ct)` (gom freeze-actions: player skeleton + player VFX + từng enemy skeleton + từng enemy VFX); gọi trong `TriggerPlayerHitAsync` (case A, đổi thành `async`, tính `isKillingHit` trước khi shake/VFX) và `PlayMergedEnemyHitsAsync` (case B, gọi trước `StartPlayerDeath`).
- `PlayerInteractionHandler.cs`: case C (`OnHitAsync` trong Sword counter) và case D (`PlayRewardRoomAmbushEnemyHitsAsync`) đều gọi `HitStopUtility.PlayAsync` trực tiếp (không qua helper riêng vì chỉ có 1 enemy, không cần list) trước khi shake/VFX ở đúng hit cuối.

### 10.4. Knockback
**Phạm vi đã chốt**: áp dụng cho **MỌI hit gây damage** trong combo (khác hit-stop — người dùng chủ động chọn áp dụng rộng hơn, có thể thu hẹp lại sau nếu thấy rối). Hướng đẩy lùi: luôn "away from player" (enemy lùi khỏi player, player lùi khỏi enemy — tính bằng `transform.position` của bên kia, chuẩn hoá, nhân biên độ).

**Cơ chế**: `DOPunchPosition` trên `model` (Enemy, qua `BaseEntity`) / `visualRoot` (Player, qua `PlayerMovementController`) — tự động đàn hồi về vị trí gốc, không cần code "quay lại" thủ công. Kill tween cũ trước khi punch tiếp (tránh cộng dồn lệch vị trí khi combo nhanh).

**File đã sửa**:
- `BaseEntity.cs`: thêm field `knockbackDistance = 0.15f`, `knockbackDuration = 0.15f`; thêm `PlayKnockback(Vector3 awayFromWorldPosition)`; `OnDisable()` thêm dọn dẹp tween + reset `model.localPosition = Vector3.zero`.
- `PlayerMovementController.cs`: thêm field tương tự (`knockbackDistance = 0.12f`, `knockbackDuration = 0.15f`); thêm `PlayKnockback(Vector3)`; dọn dẹp trong `OnDisable()`/`Dispose()`.
- `PlayerController.cs`: thêm wrapper `PlayKnockback(Vector3)`.
- `PlayerAttackState.cs`: case A (`TriggerPlayerHitAsync`) gọi `enemy.PlayKnockback(playerPos)` cho từng enemy khi damaging hit; case B (`PlayMergedEnemyHitsAsync`) gọi `player.PlayKnockback(_targetNode.transform.position)` mỗi hit.
- `PlayerInteractionHandler.cs`: case C (`OnHitAsync`) gọi `enemy.PlayKnockback(_player.transform.position)`; case D (`PlayRewardRoomAmbushEnemyHitsAsync`) gọi `_player.PlayKnockback(enemy.transform.position)` mỗi hit.

### Vấn đề còn treo (game feel)
**Case B thiếu rung camera** — `PlayMergedEnemyHitsAsync` dùng `BuildMergedEnemyHitDelays()` chỉ trích `delay`, bỏ mất `shakeCamera`/`shakeForce` của từng `AttackHitEvent` sau khi merge → khi player bị đánh (combat thua thường), camera KHÔNG rung, khác hẳn lúc thắng hoặc lúc ambush. Đã phát hiện, **chưa sửa** — cần đổi cấu trúc `BuildMergedEnemyHitDelays` để giữ lại thông tin shake sau khi merge nhiều hit gần nhau.

---

## 11. Danh sách file đã tạo mới (toàn bộ đoạn chat này)

- `Core/AddressableHandleCache.cs`
- `Core/AddressablePrefabByDataCache.cs`
- `Core/HitStopUtility.cs`
- `DecorDataSO.cs`
- `DecorEntity.cs`
- `DecorAddressableProvider.cs`

## 12. Danh sách file đã sửa (toàn bộ đoạn chat này)

`PlayerMovementController.cs`, `PlayerInteractionHandler.cs`, `PlayerController.cs`, `PlayerAttackState.cs`, `PlayerSpineAnimator.cs`, `PlayerWeaponVFXController.cs`, `GameManager.cs`, `CameraController.cs`, `EnemyAddressableProvider.cs`, `ItemAddressableProvider.cs`, `MapAddressableProvider.cs`, `LevelBackgroundController.cs`, `EntityType.cs` (Map namespace), `BaseEntity.cs`, `ItemEntity.cs`, `TrapEntity.cs`, `CoinEntity.cs`, `RewardRoomEntity.cs`, `EntityDataSO.cs`, `EntitySpawner.cs`, `LevelLoader.cs`, `EnemyEntity.cs`, `EnemySpineAnimator.cs`, `RewardCollector.cs`, `CurrencyDisplay.cs`, `WinPopup.cs`, `TreasurePopup.cs`, `OffscreenIndicatorController.cs`, `NodeEffectController.cs`.

**Nghi ngờ cần xác nhận lại khi quay lại**: `PlayerIdleState.cs` — được yêu cầu thêm 1 dòng `player.NotifyIdleStateEnteredFromState()` cuối `OnEnter()`, nhưng **file này chưa từng được xem trực tiếp** trong đoạn chat (chỉ suy luận theo pattern của `PlayerMovingState`). Cần bạn xác nhận đã thêm đúng, hoặc gửi file để kiểm tra lại.

---

## 13. Câu hỏi/điểm còn treo (nếu quay lại)

1. **Fix case B thiếu rung camera** (game feel, mục 10.4) — chưa xử lý, cần đổi cấu trúc `BuildMergedEnemyHitDelays` để giữ `shakeForce` sau khi merge.
2. **Mục 5 — Death impact** (particle vỡ khi chết, xoay/knockback mạnh hơn trước khi fade) — chưa code, tự nhiên nối tiếp sau Knockback vì có thể dùng hướng knockback vừa có để enemy "ngã" đúng hướng.
3. **Mục 3 — Escalating feedback theo combo** — không cần code, chỉ cần người dùng tự tăng dần `shakeForce` ở `AttackHitEvent` bước cuối trong Inspector.
4. **Mục 7 — Số liệu combat bay có biến thiên** — mới làm ở UI popup (coin), chưa áp dụng cho số power hiển thị trong lúc combat.
5. **`TeleportGateEntity.cs`** chưa từng được xem trực tiếp — giả định nó kế thừa `BaseEntity` để `OffscreenIndicatorController` hoạt động đúng (`Icon`/`IsActive`). Cần xác nhận nếu build lỗi.
6. **Icon Enemy/Teleport chồng lấn khi cùng hướng** trong `OffscreenIndicatorController` — chưa thêm offset tách biệt, cần test bằng mắt.
7. **`PlayerIdleState.cs`** — cần xác nhận đã thêm đúng `NotifyIdleStateEnteredFromState()` (xem mục 3 và mục 12).
8. Checklist Editor còn treo cho phần Coin-fly popup (mục 8): gán `currencyDisplay`/`rewardCollector`/`coinRewardPrefab`/`interactionDimGroup`/`coinFlyTarget` cho `WinPopup` và `TreasurePopup`.
9. Checklist Editor còn treo cho `OffscreenIndicatorController`: gán `teleportIcon`.
