# Spec: Cutscene dùng thử pet Slime ở Level 5

Ngày 2026-11-26, nhánh `relic-system`. Trạng thái: **chờ user duyệt**, chưa code.

## 1. Mục đích

Cho người chơi dùng thử pet Knight Slime suốt phần còn lại của Level 5. Sau khi hạ boss ở phase 1, cửa thoát phase mở ra, Slime đi ra từ cửa rồi chạy về chỗ player. Có VFX trái tim bay lên và popup "0" trên đầu pet.

## 2. Hiện trạng

- Level 5 = progress `levelId 4`. Config `Level_5_P1` có 3 phase, phase 1 là màn Boss, dùng cho cả bộ Normal và TapJoy.
- Khi boss chết ở phase 1, game chạy `HandleBossDefeated`, rồi `TriggerLevelComplete`, rồi `CompletePhase`. Lúc này timer level đã dừng. Tiếp theo `PhaseExitRevealFlow.RunAsync`:
  1. Chờ player về Idle.
  2. Tìm cửa thoát phase.
  3. Chạy tutorial cửa (`PhaseDoorTutorialManager`, level 4, chỉ chạy một lần) **hoặc** camera reveal cửa.
- Trong lúc flow trên chạy, Relic chờ (`IsPhaseExitRevealRunning`).
- Pet chỉ được tạo lúc `StartLevel` qua `GameManager.BeginPetRun`, đọc `EquippedPetId` từ save. Qua phase mới chỉ gọi `OnPhaseEntered`, tức đặt pet lại cạnh player. Restart, chơi tiếp level hoặc về Home đều gọi lại `StartLevel`.

## 3. Thiết kế

### 3.1 Nơi chèn cutscene

Trong `PhaseExitRevealFlow.RunAsync`, sau khi tìm thấy cửa và trước nhánh tutorial / reveal:

```
if (_petTrial != null && _petTrial.HasPending(phaseIndex))
    await _petTrial.PlayAsync(door, ct);   // tự door.Open() + chờ mở
// rồi tới nhánh cũ: tutorial cửa / RevealPhaseExitAsync (camera lia lại cửa — user chấp nhận)
```

`door.Open()` không làm gì nếu cửa đã mở, nên nhánh cũ vẫn giữ nguyên.

### 3.2 `PetTrialCutscene` (class `[Serializable]` thuần, field trên `GameManager`, cùng kiểu `LevelTimeUpCutsceneController`)

> Lúc code đổi từ MonoBehaviour sang class serializable: không cần thêm object vào scene, `Initialize(camera, player, hudGate)` truyền dependency rõ ràng (không dùng `GameManager.Instance`). `HasPending(levelId, phaseIndex)` nhận levelId từ `PhaseExitRevealFlow.RunAsync`.

- **Field:** `trialLevelId` = 4, `pet` (`KnightSlimePetSO`), `heartVfx`, `showZeroPopup` (bool, mặc định bật; tắt nếu popup che pet khi pet to), cùng các thời gian như `doorFocusDuration` và `fadeInDuration`.
- **Tham chiếu:** `PlayerController`, `CameraController` (qua `[SerializeField]`, gắn trong scene Main). `GameManager` truyền nó vào `PhaseExitRevealFlow.Initialize(...)` giống `phaseDoorTutorialManager`.
- `HasPending(phaseIndex)`: đúng khi `phaseIndex == 0`, level đang chơi có `CurrentProgressLevelId == trialLevelId` và `pet != null`. **Không** lưu cờ, nên lần nào chơi Level 5 cũng chạy.
- `PlayAsync(door, ct)` chạy theo thứ tự, mọi bước đều huỷ được bằng `ct` (Restart / Home):
  1. Khoá input player (`PlayerInputLock.Tutorial`), khoá HUD (`HudLockReason.Tutorial`), tắt kéo camera. Không có nút Skip.
  2. Camera tween tới cửa (`FocusWorldPositionAsync`), đồng thời `door.Open()`.
  3. Camera tới cửa xong, lúc này pet cũ đã ra khỏi khung hình. Gọi `player.Pet.BeginRun(pet, true)`, tức đổi sang Slime với talent bật. Đặt Slime tại cửa, alpha = 0.
  4. Chờ `door.WaitForOpenAsync()`.
  5. Gọi `player.Pet.PlayTrialEntranceAsync(...)` (xem 3.3). Trong lúc pet đi, mỗi frame camera đặt theo vị trí pet (`FocusWorldPositionAsync(pos, 0)`).
  6. Pet tới nơi thì `ReturnToFollowAsync`, camera về player.
  7. `finally`: mở khoá input, HUD và camera.

### 3.3 `PetController.PlayTrialEntranceAsync(Vector3[] path, GameObject heartVfx, bool showZero, ct)` (hàm mới)

- **Đường đi:** `MapController.FindPath(doorNode, player.CurrentNode)` rồi ghép `GetWaypoints`. Cắt đoạn cuối để dừng đúng chỗ đứng follow bình thường (`FollowTarget()`). Phần tính đường đặt ở hàm **C# thuần** (`PetTrialPath.Build`) để viết test.
- **Ra khỏi cửa:** alpha skeleton tăng từ 0 lên 1 trong `fadeInDuration`, đồng thời bắt đầu đi.
- **Di chuyển:** anim Move, tốc độ `followSpeed` của pet, quay mặt theo hướng đi. Đây là cách pet đi bình thường, không nhảy đặc biệt.
- **Tới nơi:** quay mặt cùng hướng player. Spawn `heartVfx` (scale theo `VisualScale`, sorting theo pet). Nếu `showZero` thì popup "0" màu xanh trên đầu pet bằng `ShowPopup` sẵn có, với một field màu mới `trialZeroColor`.
- **Kết thúc:** reset follow (dấu chân bắt đầu từ chỗ pet đứng) để pet theo player như thường. Đi qua `RunBusyAsync` để `LateUpdate` không kéo pet trong lúc diễn.

### 3.4 Trả lại pet cũ

Không cần code riêng. Pet thử chỉ nằm ở runtime (`PetController`), **không ghi save** và không phát `PetCollectionChangedEvent`. Lần `StartLevel` tiếp theo (thắng sang Level 6, thua rồi chơi lại, Restart, Home) sẽ gọi `BeginPetRun` đọc lại save, nên pet cũ (hoặc không pet) tự quay lại. Phase 2 và 3 giữ Slime vì giữa các phase không gọi `BeginRun`.

## 4. Hướng phụ thuộc

```
GameManager ──► PhaseExitRevealFlow ──► PetTrialCutsceneManager ──► PetController (diễn, popup, VFX)
                       │                        ├──► CameraController
                       │                        └──► PlayerController (lock input, CurrentNode) / HudGate
                       └──► PhaseDoorTutorialManager (chạy SAU cutscene)
PetController ──► PetTrialPath (C# thuần) ──► MapController (đường đi)
```

Tất cả là Gameplay, không có mũi tên nào đi vào UI. HUD dùng `HudGate` giống tutorial đang làm.

## 5. Hành vi giữ nguyên

- Level khác và phase khác của Level 5 không đổi gì.
- Save pet, Shop, Home pet không bị chạm tới.
- Tutorial cửa vẫn chạy như cũ, chỉ chạy sau cutscene. Camera lia cửa thêm lần nữa (user chấp nhận).
- Relic không chen ngang vì vẫn nằm trong `PhaseExitRevealFlow`.
- **Khác biệt có chủ đích:**
  - Pet cũ biến mất khi camera đang ở cửa (người chơi không nhìn thấy).
  - Trạng thái talent của pet cũ trong level này mất, vd. Phượng Hoàng chưa dùng hồi sinh.
  - Nếu đang dùng Slime sẵn: cutscene vẫn chạy, pet được dời ra cửa rồi đi về.

## 6. Asset

- `heartVfx`: chưa có. Brief cho ChatGPT ở `docs/superpowers/vfx-briefs/slime_trial/BRIEF_slime_trial_heart.md`. Khi chưa có asset thì bỏ qua VFX, không lỗi.

## 7. Test

**EditMode:** `PetTrialPath.Build`
- đường bình thường,
- player đứng ngay cạnh cửa (đường ngắn hơn khoảng follow),
- không tìm được đường → trả về rỗng; khi đó pet xuất hiện ngay ở chỗ follow, kèm tim và popup,
- cắt đúng khoảng D cuối đường.

Chạy toàn bộ EditMode sau khi code.

**Play test:**
1. Level 5 có pet khác (vd. Rồng): hạ boss → camera tới cửa → cửa mở → Slime đi ra (mờ dần lên) → camera theo pet → pet đứng sau player → tim + "0" xanh → camera về player.
2. Lần đầu (tutorial cửa chưa xong): cutscene chạy trước, rồi tutorial chỉ tay vào cửa.
3. Không có pet: Slime vẫn xuất hiện. Đang dùng Slime: vẫn chạy cutscene.
4. Phase 2 và 3: Slime theo player, kill được +1 kèm anim nuốt.
5. Thắng Level 5 → Level 6: pet cũ quay lại (hoặc không pet). Shop/Home vẫn hiện pet cũ.
6. Chết hoặc Restart ở phase 2 → chơi lại Level 5 với pet cũ → hạ boss → cutscene chạy lại.
7. Bấm Home / Restart giữa cutscene: không kẹt input/HUD, không lỗi.
8. Trong lúc cutscene: không chạm được node, HUD khoá, không kéo được camera, Relic không bật lên.
9. Level 5 bản TapJoy: chạy giống bản Normal.
