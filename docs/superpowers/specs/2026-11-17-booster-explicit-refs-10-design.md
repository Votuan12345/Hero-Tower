# Bước 10 — Tham chiếu tường minh quanh BoosterManager, bỏ Singleton của BoosterManager

Ngày 2026-11-17, nhánh `relic-system`. Hướng A trong chat (Manager ↔ Manager qua `.Instance`). Đây là bước **chốt** chuỗi refactor kiến trúc. `Main.unity` đã commit sạch (0effdafb).

## Mục đích

- RelicManager ↔ BoosterManager và BoosterTutorialManager → UIManager dùng tham chiếu `[SerializeField]` thay cho `.Instance` (nguyên tắc §5).
- `BoosterManager` chỉ sống trong `Main.unity`, không `DontDestroyOnLoad`, và chỉ 4 file dùng `.Instance`. Vì vậy **bỏ hẳn `Singleton<BoosterManager>`**.
- Không đổi hành vi.

## Hiện trạng

`BoosterManager.Instance`: 15 chỗ / 4 file.

| File | Chỗ dùng |
|---|---|
| `GameManager` | :307 `SetLevelContext`; :714-715 `HasAvailableDivineSwordTarget` |
| `RelicManager` | :124, :133 `CancelRelicSword`; :379 `IsDivineSwordActive`; :533 lấy booster cho Last Resort; :565 `RunRelicSwordAsync` |
| `BoosterTutorialManager` | :162 `IsExecutingBooster`; :198-199, :207-210 `TryGetSuggestedDivineSwordTarget` |
| `BoosterSlot` (UI) | :200-201 `HasFreeUse` |

Ngoài ra:
- `BoosterManager` → `RelicManager.Instance` (:433 `PreviewKillReward`). `RelicManager.UseKillSource` là static, giữ nguyên.
- `BoosterTutorialManager` → `UIManager.Instance.InGameUI` (:50).

`BoosterManager` không override `Awake`; Awake hiện tại là của `Singleton<T>`.

## Hướng phụ thuộc đích

```
GameManager ─────────────► BoosterManager            [SerializeField]
RelicManager ◄──────────► BoosterManager             [SerializeField] hai chiều (Manager cùng cấp, cùng scene)
BoosterTutorialManager ──► BoosterManager, InGameUI  [SerializeField]
BoosterBar (UI) ─────────► BoosterManager            [SerializeField] → truyền vào BoosterSlot.Setup
```

## Thiết kế

**`BoosterManager`**
- `: Singleton<BoosterManager>` → `: MonoBehaviour` (giữ `IPlayerTapOverride`).
- Thêm `[SerializeField] private RelicManager relicManager;`. :433 dùng `relicManager != null ? relicManager.PreviewKillReward(...) : enemy.Power`, giữ fallback như cũ.

**`RelicManager`**
- Thêm `[SerializeField] private BoosterManager boosterManager;`.
- 5 chỗ `BoosterManager.Instance` → `boosterManager`, giữ đúng các kiểm tra null hiện có.

**`GameManager`**
- Thêm `[SerializeField] private BoosterManager boosterManager;`.
- 2 chỗ → `boosterManager`.
- GameManager nằm trong `Main` và được `DontDestroyOnLoad` lúc chạy. `Main` chỉ load 1 lần (`LoadingScene.cs:33`), nên tham chiếu không bị mất.

**`BoosterTutorialManager`**
- Thêm `[SerializeField] private BoosterManager boosterManager;` và `[SerializeField] private InGameUI inGameUI;`.
- :50 → `inGameUI != null ? inGameUI.GetBoosterSlot(...) : null`.
- 4 chỗ Booster → `boosterManager`.
- Bỏ `UIManager.Instance`.

**`BoosterBar` / `BoosterSlot` (UI)**
- `BoosterBar`: `[SerializeField] private BoosterManager boosterManager;`.
- `:63 slot.Setup(allBoosters[i], evt.LevelId, boosterManager)`.
- `BoosterSlot.Setup(BoosterDataSO data, int currentLevelId, BoosterManager boosterManager)`: lưu `_boosterManager`. :200 dùng `_boosterManager != null && _boosterManager.HasFreeUse(...)`.
- Có nơi khác gọi `Setup` thì cập nhật luôn (grep trước khi sửa).

**Gán tham chiếu trong scene**
- Dùng script Editor (`eval_file`): mở `Main.unity` nếu chưa mở.
  - **Dừng lại** nếu scene đang dirty (có thay đổi chưa lưu của user).
  - Tìm đúng 1 instance mỗi loại, gán bằng `SerializedObject`, `EditorSceneManager.SaveScene`.
- Script trả về từng field đã gán ≠ null. Thiếu → báo, không đoán.

## Giữ nguyên hành vi

- Mọi kiểm tra `!= null` giữ nguyên ngữ nghĩa: "không có BoosterManager thì bỏ qua".
- Thứ tự Awake không còn quan trọng với BoosterManager. Tham chiếu serialized có sẵn trước Awake, khác với `FindObjectOfType` lazy của Singleton.
- **Khác biệt nhỏ:** `BoosterManager` bỏ logic "trùng instance thì Destroy" của `Singleton.Awake`. `Main` chỉ có 1 BoosterManager và không DDOL, nên không ảnh hưởng.

## Kiểm tra

- Compile, rồi chạy toàn bộ EditMode. Kỳ vọng 755/760, 5 fail GraphToMap có sẵn.
- Grep:
  - không còn `BoosterManager.Instance`;
  - không còn `UIManager.Instance` trong `BoosterTutorialManager`.
- Script gán ref báo đủ 7 field ≠ null (GameManager 1, RelicManager 1, BoosterManager 1, BoosterTutorialManager 2, BoosterBar 1, cộng InGameUI), scene đã Save.
- Play test:
  1. Vào level có booster: thanh booster hiện đúng số lượng / lượt miễn phí.
  2. Divine Sword: nút sáng khi có mục tiêu, chém được. God Blessing dùng được.
  3. Tutorial booster (màn mở khoá Divine Sword): khung chỉ đúng nút, chờ chém xong.
  4. Relic Last Resort: kiếm đỏ chạy. Thua giữa lúc kiếm đỏ / Restart: kiếm bị huỷ.
  5. Relic: popup không mở khi đang cầm Divine Sword (idle gate).

## File dự kiến

- Sửa:
  - `Manager/BoosterManager.cs`, `Manager/RelicManager.cs`, `Manager/GameManager.cs`, `Manager/Tutorial/BoosterTutorialManager.cs`;
  - `UI/BoosterBar.cs`, `UI/BoosterSlot.cs`.
- Scene: `Scenes/Main.unity` (gán ref, Save qua Editor).
