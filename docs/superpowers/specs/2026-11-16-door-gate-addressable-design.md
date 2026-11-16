# Door / TeleportGate → Addressable (C2 + G1)

Ngày 2026-11-16, branch `relic-system`. Sau refactor bước 6.

## 1. Mục đích

Prefab Door (6) và TeleportGate (6) không còn bị nạp sẵn qua tham chiếu trực tiếp; chỉ nạp khi level có dùng, giải phóng cùng lúc với decor. Hết nhân đôi sprite gate trong build.

## 2. Hiện trạng (vị trí → nguyên nhân → hậu quả)

- `GameManager` (scene) → `LevelDatabaseSO.levels` (224 config) → `DoorDataSO` / `TeleportGateDataSO` → `EntityDataSO.prefab` → prefab + texture **luôn trong RAM**.
- Door: 6 prefab dùng chung spine `Model_Spine/Door/anim_cua` (texture 1004x436), chỉ khác material `Shaders/PhaseDoorPortal_ThemeX.mat` (cửa phase).
- Gate: sprite `Sprites/Map/Gate_Entites/*.png` **đã** ở group `Sprites_TeleGate` nhưng prefab tham chiếu thẳng từ built-in content → sprite nằm 2 lần trong build. Prefab còn kéo `Prefabs/Particle/Gate/VortexPortal*` + texture Epic Toon (`glow1`, `portal_ring_twisty` 512x512; `circle` đã ở `Shared_Assets`).
- Gate `_1/_2/_3` dùng chéo giữa các theme → không chia group theo theme.
- Spawn: `LevelLoader` 476/481 → `EntitySpawner.SpawnTeleportGate / SpawnDoor` → `ResolvePrefab` → `data.prefab` (pool thường, không clear theo level).

## 3. Hướng phụ thuộc đích

```
DoorDataSO, TeleportGateDataSO ──implement──► IAddressableEntityData (Data/SO/Entity)
LevelLoader ──► LevelEntityAddressableProvider ──► AddressablePrefabByDataCache<EntityDataSO>
EntitySpawner.ResolvePrefab ──► LevelEntityAddressableProvider
```

Không lớp nào phụ thuộc ngược; Item/Decor/Enemy giữ nguyên.

## 4. Thiết kế

### 4.1 Data
- Mới `Data/SO/Entity/IAddressableEntityData.cs` (namespace `HeroTower.Entities`):
  ```csharp
  public interface IAddressableEntityData
  {
      AssetReferenceGameObject AddressablePrefab { get; }
      bool HasAddressablePrefab { get; }
  }
  ```
- `DoorDataSO`, `TeleportGateDataSO`: thêm `[Header("Addressables")] public AssetReferenceGameObject addressablePrefab;` (cùng tên/tooltip như Decor) + implement interface.
- `EntityDataSO.UsesAddressableRuntimePrefab`: thêm `|| this is IAddressableEntityData a && a.HasAddressablePrefab` (Inspector ẩn `prefab`, hiện `editorPrefab`; `OnValidate` xoá `prefab` như Item/Decor).

### 4.2 Provider — `Gameplay/Spawn/LevelEntityAddressableProvider.cs` (namespace `HeroTower.Level`)
Như `DecorAddressableProvider` nhưng lọc `entry.data is IAddressableEntityData { HasAddressablePrefab: true }`:
- `PreloadAsync(LevelConfigSO, CancellationToken)`, `TryGetPrefab(EntityDataSO, out GameObject)`, `ReleaseAll()`, fallback Editor `GetEditorPrefab()`.
- Cache: `AddressablePrefabByDataCache<EntityDataSO>` với selector `d => ((IAddressableEntityData)d).AddressablePrefab`.

### 4.3 LevelLoader / EntitySpawner
- `LevelLoader`: tạo provider, truyền vào `EntitySpawner`; preload ngay sau decor (lỗi → `UnloadCurrentLevel(...)` + log y như decor); `ReleaseItemAddressables` thêm `ReleaseAll()` của provider mới.
- `EntitySpawner`: thêm ctor param; `ResolvePrefab` thêm nhánh trước `return data.prefab`:
  `data is IAddressableEntityData { HasAddressablePrefab: true }` → `TryGetPrefab` → `levelAddressablePool = true`; thiếu → `LogError` + `null` (giống decor).
- `LevelAuditTool.CheckEntityData`: thêm nhánh `IAddressableEntityData a => a.AddressablePrefab` + sửa comment.

### 4.4 Asset (Editor, qua Unity CLI `eval_file`, theo thứ tự)
1. **Copy `prefab` → `editorPrefab`** cho 12 data asset (trước mọi bước khác; `OnValidate` sẽ xoá `prefab`).
2. Tạo group `Entity_Door`, `Entity_TeleGate` (schema copy từ `Trap_Bear`: Pack Together, LZ4, Local).
   - `Entity_Door`: 6 prefab `Prefabs/Item/Door/Door_*.prefab`.
   - `Entity_TeleGate`: 6 prefab `Prefabs/TeleportGate/TeleportGate_*.prefab`. Sprite gate **giữ** ở `Sprites_TeleGate`.
   - Chỉ đưa prefab vào group: dependency (spine `anim_cua`, `PhaseDoorPortal_Theme*.mat`, `VortexPortal*`, texture Epic Toon) đi ngầm vào **một** bundle của group (Pack Together → không nhân đôi trong group). Không đưa texture Epic Toon vào group vì `glow1.png` còn được `_Game/Materials/Particle/glow1_ADD.mat`, `TeleportPadGlow.mat` (VFX built-in) dùng → sẽ nhân đôi với built-in. Phần trùng còn lại (`glow1`, `portal_ring_twisty` có cả ở built-in lẫn bundle gate) nhỏ, chấp nhận.
   - Address = tên file (như group Trap).
3. Gán `addressablePrefab` cho 12 data asset (→ `prefab` tự bị xoá).
4. Script in báo cáo: mỗi asset `editorPrefab` ≠ null, `addressablePrefab` hợp lệ, `prefab` == null.


### 4.5 Pool
`levelAddressablePool = true` → pool Door/Gate clear khi load level không reuse map (giống decor/trap) — câu hỏi mở "clear gần như mỗi lần load" vẫn để nguyên, không đổi trong bước này.

## 5. Hành vi

Không đổi gameplay. Khác biệt có chủ đích:
1. Level không có cửa/gate không nạp spine cửa / VFX gate.
2. Pool Door/Gate bị clear theo level (trước: pool thường, giữ suốt phiên) → lần đầu spawn mỗi level instantiate lại (số lượng nhỏ).
3. Thiếu Addressable trên máy thật → không spawn + log lỗi (như decor), thay vì dùng `prefab`.

## 6. Kiểm tra

- Compile + toàn bộ EditMode (thêm test `LevelEntityAddressableProviderTests`? — không: provider là vỏ mỏng quanh cache đã dùng ở Decor; kiểm tra bằng Play + Analyze).
- Addressables Analyze: "Check Duplicate Bundle Dependencies" không có `anim_cua` / sprite gate (chấp nhận `glow1`, `portal_ring_twisty`); group `Sprites_TeleGate` không còn bị built-in content tham chiếu ("Check Scene to Addressable Duplicate Dependencies").
- Level Audit tool: không báo thiếu prefab cho Door/Gate.
- Play (Editor, Play Mode Script "Use Existing Build" sau khi build Addressables nếu muốn sát máy thật):
  - Level có lever + cửa thường (Theme1, Theme3); level multi-phase có cửa phase (3 theme): cửa mở, sang phase.
  - Level có gate Gate + FloorPad (đủ `_1/_2/_3`, `.2`): dịch chuyển, màu cặp, VFX vortex.
  - Restart, Next level, về Home rồi vào lại; level không cửa/gate.
- Memory Profiler (user): snapshot trước/sau ở cùng một level **không** có cửa/gate và một level có cả hai; so `anim_cua`, `glow1`, `portal_ring_twisty`, sprite `cong*`.
