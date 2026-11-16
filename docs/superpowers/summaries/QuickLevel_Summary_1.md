# Tạo nhanh + Test nhanh (Level Authoring) — Summary 1 (2026-11-12)

Phiên sau đọc file này trước. Spec `docs/superpowers/specs/2026-11-12-level-quick-create-test-design.md`, plan `docs/superpowers/plans/2026-11-12-level-quick-create-test.md`, ledger `.superpowers/sdd/2026-11-12-level-quick-create-test/progress.md`.

## Đã làm (chưa commit)
- Level Authoring thêm tab **Tạo nhanh** (Level_N + MapGraph_Layout_N + MapLayout_N + Map_LevelN.prefab, ref gán sẵn, ☑ từng file + thư mục nhớ EditorPrefs) và tab **Test** (Play thẳng scene Main với LevelConfig chọn, bỏ Loading/Home/LevelDatabase, không ghi save).
- Mới: `ToolEditor/LevelAuthoring/{QuickLevelBuilder,QuickLevelCreator,QuickCreateTab,LevelTestTab}.cs`, `Gameplay/Level/EditorLevelTestSession.cs`, test `ToolEditor/Editor/Tests/LevelAuthoring/` (18 test).
- Sửa: `LevelAuthoringWindow.cs` (enum tab + 2 case + `UseCreatedLevel`), `GameManager.cs` (Start + `LoadLevelImmediateAsync` → tách `FinishLoadAsync`, thêm `LoadEditorTestLevelAsync`), `DataManager.cs` (SavePlayerData/SaveRelicData bỏ qua khi test). Mọi đoạn runtime trong `#if UNITY_EDITOR` + comment "Test nhanh từ Level Authoring (chỉ Editor)".
- EditMode: 18/18 LevelAuthoring pass; toàn bộ 713/720 (5 GraphToMap RED có chủ đích + 2 PowerBalancer Undo bị package Mobile Notifications log lỗi khi Project Settings mở).

## Ruling quan trọng
1. File tick ☑ mà đã có → chặn cả lần tạo. Bỏ tick + có file → dùng file đó để gán ref (không sửa Level/Layout cũ; graph chỉ đổi `mapPrefabEditor` khi graph hoặc prefab mới).
2. `FindAllNodes` chỉ gọi khi id graph đúng dãy Node_1..K (nó đổi tên node); không thì gán `allNodes` trực tiếp.
3. Gán graph→prefab sau mọi CreateAsset rồi SaveAssets ngay (CreateAsset vào đường dẫn từng bị xoá làm Unity nạp lại graph, mất thay đổi chưa lưu).
4. Unity từ chối vào Play → `delayCall` tự gỡ phiên test.
5. Node mới: hàng theo trục iso bước (6,3), nối chuỗi, start Node_1, power 2.

## Lỗi nhỏ để sau
Config chưa lưu không bị chặn (UI không chọn được); IsActive load asset mỗi lần; graph có Addressable ref thì prefab mới không được dùng khi Test (chưa cảnh báo); banner "Đã tạo Level N" theo ô đang gõ.

## Việc tiếp
1. User Play test: tạo Level 981 (5 node) → đặt 1 quái ở tab Entities → Test → đi/đánh, thắng/thua/Restart vẫn ra level test → Dừng → Play thường vào Home, save không đổi. Chú ý: Play thẳng Main bỏ Loading — nếu thiếu manager báo lại.
2. Tạo nhanh giờ tự đặt prefab lên scene (0,0,0) + chọn sẵn (`QuickLevelCreator.PlaceInScene`).

## Tool 3 — Kéo dòng (đã code, chưa commit, chờ Play test)
Spec `docs/superpowers/specs/2026-11-12-terrain-line-drag-design.md`, plan `docs/superpowers/plans/2026-11-12-terrain-line-drag.md`, ledger `.superpowers/sdd/2026-11-12-terrain-line-drag/progress.md`.
- `MapBlockDataSO.dragStepCells` (Vector2, cho phép lẻ vd. 2.5, min 1) + UI "Bước kéo (ô)" / "Đo từ sprite" trong tab Terrain.
- Terrain toolbar thêm "Kéo dòng": khoá 1 trục iso, bóng mờ + nhãn "n viên", kéo ngược ngắn lại, thả mới ghi (1 Undo), Esc/chuột phải huỷ. Kéo tiếp từ viên có sẵn chép lệch/flip/sorting; bước lẻ → ô làm tròn + phần lẻ vào extraOffset.
- Flip X toggle (mặc định tắt); Spawn áp flipX/flipY (khác biệt: layout MapComposer/GraphToMap có flip nay hiện đúng khi Rebuild).
- Sync layout from scene giờ giữ extraOffset thật (trước ép 0 → mất Nudge).
- Code: `ToolEditor/LevelAuthoring/TerrainLineDrag.cs` (thuần, 13 test), `LevelAuthoringWindow.LineDrag.cs` (partial). `LevelAuthoringWindow` thành `partial`.
- Sau Play test (user OK): Paint chỉ click (bỏ kéo), Erase vẫn kéo; phím tắt Shift+1..4 = None/Paint/Erase/Kéo dòng (`LevelAuthoringWindow.Shortcuts.cs`, đổi ở Edit > Shortcuts > HeroTower).
- Play test: kéo X/Y/ngược; bước 2.5; nudge 1 viên rồi kéo từ nó; thả chuột ngoài SceneView / giữ Alt; Ctrl+Z rồi kéo lại (đếm object); bấm viên nằm dưới node/quái; map cũ không marker; Rebuild giữ flip; Sync giữ lệch.

## Cập nhật cuối ngày 2026-11-12
- Tạo nhanh có lựa chọn **Normal / TapJoy** (TapJoy: đuôi `_TJ`, thư mục + EditorPrefs riêng; `Map_LevelN_TJ Variant.prefab` có sẵn coi là đã có).
- **Đổi cấu trúc thư mục** (MoveAsset trong Unity, giữ GUID):
  - `Data/Configs/Levels` → `Data/Configs/Normal/Levels`; `Data/Configs/Maps` → `Data/Configs/Normal/MapGraphs` (TapJoy giữ `Data/Configs/TapJoy/Levels|MapGraphs`).
  - `Prefabs/Map` → `Prefabs/Maps/MapNormal`; `Prefabs/Tayjoy` → `Prefabs/Maps/MapTapJoy`; `MultiPhase_Map`, `MapBlocks`, `OldMap`, `Dung GD` → `Prefabs/Maps/`.
  - Đường dẫn cứng đã sửa: GenSaver, LevelGeneratorConfigSO, QuickLevelBuilder, QuickCreateTab, test, `docs/superpowers/scripts/ZZ_Split.cs`. Summary/spec cũ vẫn ghi đường dẫn cũ (lịch sử).
- EditMode 740/745 (5 GraphToMap RED có chủ đích).
