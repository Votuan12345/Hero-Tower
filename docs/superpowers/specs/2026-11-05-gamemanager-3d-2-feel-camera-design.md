# 3d-2 — Rung camera bằng event; feel DB / NodeEffectController / CameraController về PlayerController

Ngày 2026-11-05, branch `relic-system`. Bước cuối của 3d (phương án B). Tiếp nối 3d-1.

## 1. Mục đích

GameManager thôi làm trạm trung chuyển cho những thứ nó không dùng: hàm `PlayShake`, 2 feel DB, `NodeEffectController`, `CameraController` (cho player). Mỗi thứ về đúng chủ hoặc đi bằng event.

## 2. Hiện trạng

| Member GameManager | Nơi dùng (`GameManager.Instance.X`) | GameManager tự dùng? |
|---|---|---|
| `PlayShake(type)` → `cameraController.PlayShake` | BombHazard:299, TrapEntity:130, LevelTimeUpCutsceneController:147, PlayerInteractionHandler:930/1029, PlayerAttackState:219/295, BoosterManager:520 (8 chỗ / 6 file) | Không |
| `PlayerAttackFeelDatabase` | PlayerInteractionHandler:916, PlayerAttackState:212, BoosterManager:507 | Không |
| `EnemyAttackFeelDatabase` | PlayerInteractionHandler:1016, PlayerAttackState:286 | Không |
| `NodeEffectController` | PlayerController.Start:249 (gán property, dùng 5 chỗ) | Không |
| `CameraController` (property) | PlayerInteractionHandler:435, PlayerMovementController:337/360 | **Có** (field dùng cho intro, revive, cutscene… — giữ field) |

Prefab/scene: `GameManager.prefab` và `Player.prefab` đều có instance trong `Main.unity` (không scene nào khác chứa chúng). Feel DB là asset; `NodeEffectController`, `CameraController` là object trong scene.

## 3. Hướng phụ thuộc đích

```
BombHazard / TrapEntity / cutscene / PlayerInteractionHandler / PlayerAttackState / BoosterManager
    ──Raise──▶ CameraShakeRequestedEvent { Type }
CameraController ──Subscribe (OnEnable/OnDisable)──▶ CameraShakeRequestedEvent
PlayerController [SerializeField]: playerAttackFeelDatabase, enemyAttackFeelDatabase, nodeEffectController, cameraController
PlayerInteractionHandler / PlayerAttackState / PlayerMovementController ──đọc──▶ PlayerController (chủ của chúng)
BoosterManager ──đọc feel DB qua──▶ player [SerializeField sẵn có]
```

## 4. Thiết kế

### 4.1 Event (GameEvents.cs)
`public struct CameraShakeRequestedEvent { public CameraShakeType Type; }` — chọn event cho cả 8 chỗ (nguyên tắc 6: một kiểu cho một loại giao tiếp), kể cả cutscene đang có sẵn `_cameraController`.

`CameraController`: trong `OnEnable`/`OnDisable` hiện có thêm Subscribe/Unsubscribe → `PlayShake(evt.Type)`. Giữ `PlayShake` public (nút `[Button]` debug trong Inspector).

Hành vi khi chưa có camera: cũ `cameraController?.PlayShake` → bỏ qua; mới: không ai nghe → bỏ qua. Giống nhau.

### 4.2 PlayerController
Thêm `[Header("Combat Feel")]`:
```csharp
[SerializeField] private CombatFeelPresetDatabaseSO playerAttackFeelDatabase;
[SerializeField] private CombatFeelPresetDatabaseSO enemyAttackFeelDatabase;
[SerializeField] private NodeEffectController nodeEffectController;
[SerializeField] private CameraController cameraController;
public CombatFeelPresetDatabaseSO PlayerAttackFeelDatabase => playerAttackFeelDatabase;
public CombatFeelPresetDatabaseSO EnemyAttackFeelDatabase => enemyAttackFeelDatabase;
public CameraController CameraController => cameraController;
```
`NodeEffectController` property đổi từ `{ get; private set; }` gán ở Start → `=> nodeEffectController`; xoá dòng gán ở `Start`.

### 4.3 Chỗ dùng
- PlayerInteractionHandler: `_player.PlayerAttackFeelDatabase`, `_player.EnemyAttackFeelDatabase`, `_player.CameraController`; shake → Raise event.
- PlayerAttackState: `player.PlayerAttackFeelDatabase` / `EnemyAttackFeelDatabase`; shake → Raise event.
- PlayerMovementController: `player?.CameraController` (đã có `ResolvePlayer()`).
- BoosterManager: `player?.PlayerAttackFeelDatabase`; shake → Raise event.
- BombHazard, TrapEntity, LevelTimeUpCutsceneController: shake → Raise event.

### 4.4 GameManager
Xoá `PlayShake`, property `NodeEffectController`, `PlayerAttackFeelDatabase`, `EnemyAttackFeelDatabase`, `CameraController`, và field `nodeEffectController`, `playerAttackFeelDatabase`, `enemyAttackFeelDatabase` (sau khi copy giá trị). Giữ field `cameraController` (GameManager dùng).

### 4.5 Scene / prefab (qua Unity CLI, **copy trước khi xoá field**)
1. Đọc giá trị hiện tại của 3 field trên instance GameManager trong `Main.unity` (+ `cameraController`).
2. Gán vào instance PlayerController trong `Main.unity` bằng `SerializedObject` + `Undo` + `MarkSceneDirty`: 2 feel DB, `nodeEffectController`, `cameraController`. (Feel DB là asset → có thể gán thẳng vào `Player.prefab`; NodeEffect/Camera là object scene → chỉ gán được ở instance. Gán cả 4 ở instance để đồng nhất, không sửa prefab.)
3. Kiểm tra đọc lại 4 giá trị khác null. **User Save scene.** Sau đó mới xoá field khỏi GameManager (Unity sẽ bỏ giá trị cũ khi lưu lại prefab/scene).

## 5. Giữ nguyên hành vi

Cùng profile rung, cùng thời điểm, cùng preset feel, cùng hiệu ứng node; chỉ đổi đường đi của tham chiếu. Không có khác biệt có chủ đích.

## 6. Kiểm tra

- Grep: `GameManager.Instance` không còn `.PlayShake`, `.PlayerAttackFeelDatabase`, `.EnemyAttackFeelDatabase`, `.NodeEffectController`, `.CameraController` trong `Assets/_Game` (cả Ads); YAML `.unity/.prefab` không có UnityEvent gọi `PlayShake` trên GameManager.
- Compile + toàn bộ EditMode (baseline 518/518).
- Play: đánh thường / combo / đòn kết liễu (rung + hit-stop theo preset), enemy đánh player, Kiếm đỏ (booster) và Relic Sword, bom nổ, bẫy, cutscene hết giờ (rung Ultimate), hover / tap node hợp lệ & không hợp lệ (hiệu ứng node), lever camera focus + Skip, teleport (camera giữ vị trí), Restart / load map (camera invalidate đúng).
