# Kéo dòng tường/sàn theo trục iso (Level Authoring, tab Terrain) — spec

Ngày: 2026-11-12. Tool 3 trong chuỗi "xếp map nhanh" (tool 1–2: `2026-11-12-level-quick-create-test-design.md`).

## 1. Mục đích

GD mất nhiều thời gian nhất ở việc xếp sàn và tường: phải căn từng viên cho khớp, sorting hay lệch. Tool hiện tại cho kéo chuột nhưng mỗi bước 1 ô (viên gạch rộng ~3 ô → chồng nhau), không khoá trục (dãy bị lung tung). Mục tiêu: kéo kiểu tilemap — chọn viên đầu, kéo theo **một** trục iso, các viên tự nối khít và sorting tự đúng; kéo tiếp được từ một viên đã chỉnh lệch mà cả dãy khớp theo.

Không phải mục tiêu: xoá theo dòng, kéo vùng chữ nhật, đổi định dạng MapLayoutSO, sửa map cũ hàng loạt.

## 2. Hiện trạng

- Lưới: ô `(x, y)` → world `((x−y)·cw/2, (x+y)·ch/2)`, `cw = cellWidth·mapScale` (mặc định 1·5), `ch = 0.5·5` (`CellToWorld` / `WorldToCell`). Override Cell Spacing thay cw/ch.
- `MapLayoutSO.placements`: mỗi `(cell, layerSlot)` một `MapBlockPlacement { cell, layerSlot, blockData, extraOffset, sortingLayerName, sortingOrder, flipX, flipY, rotationZ }`. `SetPlacement` thay chỗ trùng `(cell, slot)`.
- Vẽ: `HandleTerrainSceneInput` — Paint/Erase theo từng ô dưới chuột, kể cả MouseDrag; sorting `ComputeTerrainSortingOrder(cell)` theo slot + sort mode + `_terrainSortingOrder`.
- `SpawnTerrainInstance` tạo `Terrain_x_y_L{slot+1}_{block}` + SpriteRenderer + `TerrainCellMarker`; **không** áp `flipX/flipY` của placement.
- Nudge sửa `placement.extraOffset` (world/mapScale). GD cũng hay kéo tay transform trong scene (không ghi vào layout).
- `TerrainCellMarker` nằm trong `LevelAuthoringWindow.cs` (tên file ≠ tên class) → không serialize được vào prefab/scene đã lưu; map cũ (vd. Level 20) không có marker. Tra block từ sprite có sẵn: `BuildSpriteLookup(_themePalette)`.
- `MapBlockDataSO.blockWidth/blockDepth` chỉ dùng để vẽ khung xem trước trong Map Block Definition, không gắn với lưới.

## 3. Hướng phụ thuộc

```
LevelAuthoringWindow (input, preview, ghi layout/scene) ──> TerrainLineDrag (C# thuần: trục, danh sách ô, offset, sorting)
                    └──> MapBlockDataSO.dragStepCells (config, chỉ đọc lúc kéo; GD sửa trong tab)
```

Không đụng runtime gameplay.

## 4. Thiết kế

### 4.1 Data: bước kéo của khối (phương án A — user chọn)

- `MapBlockDataSO` thêm `public Vector2 dragStepCells = Vector2.one;` (số ô mỗi bước kéo theo trục X / Y iso, **cho phép lẻ** vd. 2.5; khi đọc ép min 1 — nhỏ hơn 1 hai viên có thể rơi cùng ô). Asset cũ chưa có field → mặc định (1,1) khi load, không cần migration.
- Tab Terrain, khi đã chọn block: hai ô "Bước kéo X/Y (ô)" sửa thẳng asset (Undo + SetDirty) + nút **Đo từ sprite** điền gợi ý:
  - Floor / Center / FreePlace: `n = max(1, round1(sprite.bounds.size.x / cellWidth))` cho cả X và Y.
  - LeftEdge / RightEdge / Corner: `n = max(1, round1(sprite.bounds.size.x / (cellWidth/2)))` cho cả X và Y.
  - `round1` = làm tròn 0.1.
  - (`cellWidth` = cellWidth của layout hoặc Spacing Width khi override; không nhân mapScale vì sprite cũng scale theo mapScale.) Chỉ là gợi ý — GD sửa nếu chưa khớp.

### 4.2 Chế độ "Kéo dòng"

- Toolbar Terrain: `None | Paint | Erase | Kéo dòng` (thêm cuối enum `TerrainTool.Line`).
- Ô **Flip X** (mặc định tắt, nhớ EditorPrefs) dùng cho Paint và Kéo dòng khi bắt đầu từ ô trống.

**Nhấn chuột (MouseDown trái):**
- Nếu dưới chuột có SpriteRenderer thuộc Terrain Root (pick theo `HandleUtility.PickGameObject`) → **viên gốc** = viên đó:
  - block: marker.blockData, không có marker → tra theo sprite (`BuildSpriteLookup`); không tra được → dùng block đang chọn.
  - slot: marker.layerSlot, không có marker → slot đang chọn.
  - ô gốc: marker.cell, không có → `WorldToCell(transform.position)`.
  - lệch gốc = `transform.position − vị trí chuẩn của block tại ô gốc` (vị trí chuẩn = `GetTerrainPlacementWorld` với extraOffset 0, flip như viên gốc).
  - flipX = `sr.flipX`; sorting chỉnh tay = `sr.sortingOrder − ComputeTerrainSortingOrder(ô gốc, slot)`; sortingLayer = `sr.sortingLayerName`.
  - Viên gốc giữ nguyên, dãy bắt đầu từ bước kế tiếp.
- Không có → viên gốc ảo tại ô dưới chuột: block đang chọn, slot đang chọn, lệch 0, flip = ô Flip X, sorting chỉnh tay 0 (vẫn cộng `_terrainSortingOrder` như Paint), dãy gồm cả ô đó.

**Kéo (MouseDrag):** ô chuột `m`, ô gốc `s`, `d = m − s`.
- Trục: `|d.x| ≥ |d.y|` → X, ngược lại Y (khoá trục **mỗi lần** cập nhật, nên đổi hướng giữa chừng được, nhưng dãy luôn chỉ một trục).
- Bước `k = max(1, dragStepCells.x)` (trục X) hoặc `.y` (trục Y), số thực; số viên `n = floor(|d_trục| / k)`; dấu theo hướng kéo. Viên i ở vị trí liên tục `t = sign·i·k` ô dọc trục, i = 1..n (cộng i = 0 khi gốc ảo); ô ghi layout = `s + floor(t + 0.5)·trục`, phần lẻ `t − floor(t + 0.5)` (đơn vị ô, |lẻ| ≤ 0.5) đổi sang world và cộng vào extraOffset → hiển thị đúng bước lẻ; sorting theo ô nguyên (tăng đều theo trục).
- Kéo ngược lại → n giảm → dãy ngắn lại. Chưa ghi gì: chỉ vẽ **bóng mờ** (sprite bán trong suốt qua `Handles`/preview object ẩn) tại vị trí cuối cùng của từng viên + nhãn số viên.

**Thả chuột (MouseUp):** ghi từng viên trong **một** Undo group:
- placement: cell = ô i, slot, block, flipX, sortingLayer gốc, `sortingOrder = ComputeTerrainSortingOrder(ô i, slot) + sorting chỉnh tay`, `extraOffset = (lệch gốc + world(phần lẻ)) / mapScale` (cùng đơn vị Nudge) → mọi viên lệch giống viên gốc và đúng bước lẻ nên khít với nó.
- `_mapLayout.SetPlacement` (trùng `(cell, slot)` thì thay) + `SpawnTerrainInstance`.
- Esc hoặc chuột phải trong lúc kéo → huỷ, không ghi.

### 4.3 Áp flip khi spawn

`SpawnTerrainInstance` gán `sr.flipX = placement.flipX; sr.flipY = placement.flipY` (sửa luôn lỗi Rebuild làm mất lật). Paint ghi `flipX` từ ô Flip X.

### 4.4 Logic thuần — `TerrainLineDrag` (file riêng, `ToolEditor/LevelAuthoring/`, `#if UNITY_EDITOR`)

- `struct LineStep { Vector2Int cell; Vector2 remainder; }` (remainder đơn vị ô)
- `static (LineAxis axis, List<LineStep> steps) Steps(Vector2Int start, Vector2Int mouse, Vector2 step, bool includeStart)`
- `static Vector3 CellDeltaToWorld(Vector2 cells, float cw, float ch)` = `((x−y)·cw/2, (x+y)·ch/2, 0)`
- `static int SortingFor(int computedAtCell, int manualDelta)` và `static int ManualDelta(int actual, int computedAtStart)`
- `static Vector2 ExtraOffset(Vector3 actualStart, Vector3 standardStart, float mapScale)`
- `static float SuggestStep(float spriteWidth, float cellWidth, EdgeType edge)`

Window chỉ lo input, pick, preview, ghi.

## 5. Giữ nguyên hành vi

Paint/Erase/Nudge/Rebuild/Sync như cũ (khác biệt có chủ đích: Paint ghi flipX theo ô Flip X — mặc định tắt = như cũ; Spawn áp flip — placement cũ flipX=false nên không đổi gì, trừ các placement Map Từ Graph có flipX=true nay hiển thị đúng khi Rebuild). Asset MapBlockDataSO cũ: bước (1,1) = giống kéo Paint hiện tại nhưng có khoá trục.

## 6. Kiểm tra

- EditMode `TerrainLineDragTests`: trục X/Y theo |d|; bước 3 → ô 0,3,6; bước 2.5 → ô 3 (lẻ −0.5), 5, 8 (lẻ −0.5); bước < 1 → 1; kéo âm; kéo ngược ngắn lại (n giảm); |d| < bước → 0 viên (gốc thật) / 1 viên (gốc ảo); hoà |dx|=|dy| → X; sorting delta giữ chỉnh tay; ExtraOffset chia mapScale; SuggestStep cho Floor / LeftEdge.
- Chạy toàn bộ EditMode.
- Play test (user/GD): chọn `san_grass`, Đo từ sprite → chỉnh bước cho khít; kéo dòng X rồi Y; kéo ngược thấy ngắn lại; nudge một viên lệch rồi kéo từ nó → cả dãy lệch theo, khít; Flip X; Ctrl+Z gỡ cả dãy; Rebuild giữ flip; map cũ không marker vẫn kéo tiếp được từ viên có sẵn.

## 7. Để người code tự quyết

Cách vẽ bóng mờ (preview GameObject `HideFlags.HideAndDontSave` hay `Graphics.DrawTexture`/`Handles`), màu nhãn, vị trí UI trong tab.
