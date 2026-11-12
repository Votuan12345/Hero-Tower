# Tạo nhanh level + Test nhanh (2 tab trong Level Authoring) — spec

Ngày: 2026-11-12. Phạm vi: tool 1 (tạo nhanh) + tool 2 (test nhanh). Tool 3 (kéo tường/sàn kiểu CoC) làm sau, spec riêng.

## 1. Mục đích

- GD tạo khung level mới (vd. 81) trong một lần bấm, mọi ref đã gán sẵn, rồi xếp map bằng Level Authoring.
- GD bấm Test là vào chơi ngay level đó trong Editor để xem player đi / combat có bị đè không. Không cần Addressable, không cần thêm vào LevelDatabase, không ghi save.
- Gom vào **một cửa sổ** (Level Authoring) để GD không phải mở thêm tool. Sau này tool 3, Level Preview, MapGraph có thể gộp vào theo cùng cách.

## 2. Hiện trạng

- `LevelAuthoringWindow` (2863 dòng) có tab `Terrain, Entities, Player, Fog, ThemeSwap, Validate`; giữ `_levelConfig`, `_mapLayout`; nhớ setting bằng EditorPrefs (`HeroTower.LevelAuthoring.*`).
- Level Generator (`GenSaver`) đã biết tạo Level + MapGraph + prefab có MapController/node, nhưng gắn chặt với `GenVariant` (biến thể đã chấm điểm) → không dùng lại trực tiếp, chỉ học cách dựng node (collider + PowerDisplay copy từ map mẫu).
- `MapController` có nút **Find All Nodes** (`GetComponentsInChildren<MapNode>(true)`).
- Đường dẫn hiện tại: `Data/Configs/Levels/Level_N.asset`, `Data/Configs/Maps/MapGraph_Layout_N.asset`, `Prefabs/Map/Map_LevelN.prefab`, `Data/Configs/Create Map/Map/MapLayout_N.asset`. `levelId = N − 1`.
- Runtime: game chỉ load level qua `LevelDatabase.GetConfig(index)` (`GameManager.LoadLevelImmediateAsync`). Map: trong Editor nếu MapGraph chưa có Addressable ref thì `MapAddressableProvider` tự dùng `mapPrefabEditor` → map **không cần** Addressable. Quái/item vẫn load Addressable như thường (EntityData sẵn có đều đã Addressable).
- Save: `DataManager.SavePlayerData / SaveRelicData / SaveAll` (gọi khi mất focus, thoát app, và các chỗ gọi trực tiếp).
- Main được vào từ scene Loading (chờ ≥ 8 s + quảng cáo) → Home → nút Start → `GameManager.LoadLevel`.

## 3. Hướng phụ thuộc

```
LevelAuthoringWindow ──> QuickCreateTab ──> QuickLevelBuilder (C# thuần) ──> LevelConfigSO / MapGraphSO / MapLayoutSO / MapController
                    └──> LevelTestTab ───> EditorLevelTestSession (runtime, chỉ #if UNITY_EDITOR)
GameManager ──> EditorLevelTestSession   (đọc: có đang test không, config nào)
DataManager ──> EditorLevelTestSession   (đọc: có đang test không → bỏ lưu)
```

Gameplay không biết tool / UI. Tool chỉ ghi vào session, gameplay chỉ đọc. Single writer: session chỉ do `LevelTestTab` ghi / xoá.

## 4. Thiết kế

### 4.1 Tab "Tạo nhanh" (QuickCreateTab, file riêng)

Form:
- **Level số** (int ≥ 1). Tên tự sinh: `Level_{N}`, `MapGraph_Layout_{N}`, `MapLayout_{N}`, `Map_Level{N}`.
- **Số node** (min 1). Tên `Node_1..Node_K`.
- Mỗi file 1 dòng: ☑ Tạo · thư mục (sửa được, nút chọn folder) · tên file · trạng thái (Mới / **Đã có** / Thiếu).
- **Map mẫu** (mặc định `Map_Level20.prefab`): chỉ để lấy bán kính collider node + `powerDisplayPrefab`.
- Nút **Tạo**.

Luật:
- Bật ☑ mà file đã có → chặn cả lần tạo, báo file trùng (không ghi đè, giống GenSaver).
- Tắt ☑ mà file đã có ở đường dẫn đó → **dùng file có sẵn để gán ref** (vd. tạo prefab mới cho graph cũ). Tắt mà không có → ref để trống, báo vàng.
- Thư mục + map mẫu lưu EditorPrefs (`HeroTower.LevelAuthoring.QuickCreate.*`), mở lại tool vẫn giữ. Nút "Về mặc định".

Nội dung tạo ra:
- **MapGraph**: K node xếp một hàng theo trục iso x, bước `(6, 3)` world (số đo Level 20 trong GraphToMapConfig), nối chuỗi `Node_1–Node_2–…–Node_K` để player đi được ngay. `mapPrefabEditor` = prefab mới; **không** gán Addressable.
- **Prefab** `Map_LevelN`: root có `MapController`; con `Nodes/Node_i` (MapNode `nodeId`, CircleCollider2D, PowerDisplay từ map mẫu); sau đó gọi **Find All Nodes** (cùng logic với nút) để đưa toàn bộ node con vào `allNodes`; gán `powerDisplayPrefab`.
- **LevelConfig**: `levelId = N − 1`, `mapGraphSO` = graph, `playerStartNodeId = Node_1`, `playerStartPower` mặc định 2, `spawnConfigs` rỗng; các field khác để mặc định.
- **MapLayout**: SO mới, `cellWidth 1`, `cellHeight 0.5` (giống layout hiện có).
- Sau khi tạo: gán Level Config + Map Layout vừa tạo vào Level Authoring, ping/chọn prefab. Không đụng LevelDatabase.

Logic tên / đường dẫn / vị trí node / cạnh nằm trong `QuickLevelBuilder` (C# thuần, test được); tab chỉ vẽ form và gọi builder.

### 4.2 Tab "Test" (LevelTestTab, file riêng)

Form: **Level Config** (mặc định = config đang chọn trong Level Authoring), ☐ Chạy intro camera, nút **Test** / **Dừng**.

Bấm Test:
1. Lưu asset đang dirty (`AssetDatabase.SaveAssets`) và hỏi lưu scene đang sửa (hộp thoại chuẩn của Unity).
2. Ghi `EditorLevelTestSession` (SessionState: GUID config + cờ intro).
3. `EditorSceneManager.playModeStartScene = Main.unity` rồi Enter Play → bỏ qua scene Loading, scene GD đang mở không bị thay.
4. Thoát Play → tab xoá session và trả `playModeStartScene` về như cũ.

Runtime (mọi đoạn đều nằm trong `#if UNITY_EDITOR` + comment một dòng `// Test nhanh từ Level Authoring (chỉ Editor)` để đọc lại là hiểu):
- `EditorLevelTestSession` (Scripts/Gameplay/Level): `IsActive`, `Config`, `PlayIntro`. Build thật: class rỗng/không tồn tại, không ảnh hưởng.
- `GameManager.Start`: nếu đang test → `LoadLevel(config.levelId, playIntro)` ngay (Home bị thay bởi gameplay như khi bấm Start).
- `GameManager.LoadLevelImmediateAsync`: nếu đang test → load **thẳng config test** qua `_levelLoader.LoadConfigAsync(...)`, bỏ `LevelSetService.ApplyAtCheckpoint` và `ResolveConfigLevelId`. Mọi lần load trong phiên test (Restart, Next, Revive…) đều ra level test.
- `DataManager.SavePlayerData / SaveRelicData / SaveAll`: nếu đang test → return (dữ liệu trong RAM vẫn đổi bình thường, chỉ không ghi file).

## 5. Giữ nguyên hành vi

- Build thật và Play bình thường (không bấm Test): không đổi gì.
- Level Authoring các tab cũ: không đổi; chỉ thêm 2 giá trị enum tab + 2 case gọi sang file mới.
- Level Generator / Map Từ Graph: không đụng.

## 6. Rủi ro / điểm phải kiểm khi code

- Play thẳng Main (bỏ Loading): cần kiểm các manager khởi tạo ở Loading (ManagerAds…) — code hiện null-check `ManagerAds.ins`; nếu thiếu gì sẽ báo lại user trước khi vá.
- `PlayerPrefs` do `LevelSetService` / `QaToolController` ghi không bị chặn (LevelSet checkpoint đã bị bỏ qua khi test nên thực tế không ghi).
- `GameManager` / `DataManager` là file của chat refactor kiến trúc → chỉ chạm các dòng trên, liệt kê rõ khi báo cáo.

## 7. Kiểm tra

- EditMode: `QuickLevelBuilder` — tên/đường dẫn theo N, trùng file chặn, tắt ☑ dùng file có sẵn, K node + K−1 cạnh, vị trí theo bước, K=1 không cạnh; tạo thật vào thư mục tạm: ref config→graph→prefab, `allNodes.Count == K`, layout tồn tại. Chạy toàn bộ EditMode.
- Play test (user): tạo Level 81 với 5 node → mở prefab thấy 5 node nối chuỗi → đặt 1 quái bằng tab Entities → Test → vào thẳng level, đi + đánh được → thắng/thua/Restart vẫn ra level 81 → thoát Play, chạy game bình thường thấy level + save không đổi.

## 8. Phần để người code tự quyết

Bố cục form chi tiết, thông báo lỗi. Vị trí file đã kiểm: dự án không có asmdef; `LevelAuthoringWindow.cs` nằm ngoài thư mục Editor (Assembly-CSharp, bọc `#if UNITY_EDITOR`) nên không gọi được code trong `ToolEditor/Editor/`. Vì vậy `QuickCreateTab.cs`, `LevelTestTab.cs`, `QuickLevelBuilder.cs` đặt ở `ToolEditor/LevelAuthoring/` và bọc `#if UNITY_EDITOR` giống file gốc; test ở `ToolEditor/Editor/Tests/LevelAuthoring/` (Assembly-CSharp-Editor thấy được Assembly-CSharp).
