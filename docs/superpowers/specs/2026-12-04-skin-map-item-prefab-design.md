# Item trên Map theo skin (prefab riêng) — design ngắn

Ngày 2026-12-04, nhánh `relic-system`. User duyệt trong chat.

## Mục đích
Khi chọn skin (vd. Chrono Knight), item vũ khí/giáp trên Map spawn **prefab item của skin** thay vì prefab của hero gốc. Skin không có cấp 1/2/3 → mọi cấp đồ gốc ra cùng một prefab của skin. Thêm skin sau này **chỉ thêm dữ liệu vào SO**, không sửa code/level.

## Không làm (non-goals)
- Màn Win / tiến trình mở khoá: giữ đồ hero gốc như cũ.
- Addressable cho prefab item skin: chưa (vài skin < 1 MB). Làm sau khi có thêm hero.
- Không đổi luật: sức mạnh, loại đồ, đồ nhận khi nhặt vẫn lấy từ `ItemDataSO` gốc + `HeroLoadout`.
- `mapSprite` giữ nguyên (icon rương / end room vẫn dùng).

## Hiện trạng
- Level đặt `ItemDataSO` gốc (Sword_I…Armor_III), mỗi cái có `prefab` riêng (không Addressable).
- Spawn duy nhất: `LevelLoader` (case `ItemDataSO`) → `EntitySpawner.SpawnItem` → `GetEntity` → `ResolvePrefab` → `EntityPoolManager`.
- Lỗi ẩn: nhánh không themed/không Addressable của `GetEntity` gọi `_pool.Get<T>(data)` → dùng `data.prefab`, **bỏ qua prefab đã resolve**.
- Pool khoá theo prefab; pool item thường **không bao giờ dọn** (chỉ themed + level-addressable được dọn).
- `HeroDataSO.weapons/skins` đã map đồ gốc → đồ skin (Chrono: Sword_1/2/3 → `Weapon_Sword_Chrono`, Bow_1/2/3 → `Weapon_Gun_Chrono`, Skin_1/2/3 → `Skin_Armor_Chrono`).

## Hướng phụ thuộc
```
LevelLoader → HeroLoadout.ResolveMapItemPrefab(item) → WeaponDataSO/SkinDataSO.mapItemPrefab
LevelLoader → EntitySpawner.SpawnItem(..., prefabOverride) → EntityPoolManager (nhóm pool skin)
```
Spawner/PoolManager không biết hero; chỉ nhận prefab + cờ nhóm pool.

## Phương án (đã chọn A)
- **A (chọn):** field `mapItemPrefab` trên đồ của skin (`WeaponDataSO`, `SkinDataSO`), resolve qua bảng đổi đồ có sẵn. Thêm skin = tạo prefab + kéo vào 3 SO. Skin có nhiều cấp vẫn gán được từng cấp.
- B: bảng "item gốc → prefab" trong `HeroDataSO` — ~9 dòng/skin, lặp bảng đổi đồ, dễ sót.
- C: prefab theo loại đồ trên hero — gọn nhưng gãy khi có skin nhiều cấp / loại đồ mới.

## Thiết kế
1. `WeaponDataSO` + `SkinDataSO`: `public GameObject mapItemPrefab;` (tuỳ chọn, trống = prefab gốc). Editor validate: prefab phải có `ItemEntity`.
2. `HeroLoadout.ResolveMapItemPrefab(ItemDataSO item)`: weapon → `ResolveWeapon(...).mapItemPrefab`, skin → `ResolveSkin(...).mapItemPrefab`; item null / không phải đồ / không có trong bảng / field trống → `null`. Không log thêm (Resolve đã log thiếu đồ). Thêm getter `HeroId`.
3. `EntitySpawner.SpawnItem(..., GameObject prefabOverride = null)`: có override → dùng override, pool nhóm skin; không → như cũ.
4. Sửa `GetEntity`: luôn đưa prefab đã resolve vào pool (bỏ `_pool.Get<T>(data)`). Hành vi hiện tại giữ nguyên vì với entity thường prefab resolve = `data.prefab`.
5. `EntityPoolManager`: nhóm `_heroItemPoolPrefabs` + `ClearHeroItemPools()` (cùng mẫu themed).
6. `LevelLoader`: trước khi spawn, nếu `HeroId` của loadout khác lần spawn trước → `ClearHeroItemPools()`; truyền `prefabOverride` cho item.
7. `ItemEntity.ApplyHeroItemVisual` giữ nguyên (prefab skin đã đúng hình; nếu có `mapSprite` thì vẫn đè như trước).

## Giữ nguyên hành vi
Hero gốc / skin không gán `mapItemPrefab` → spawn y như hiện tại.

## Kiểm tra
- EditMode `HeroLoadoutTests`: có prefab → trả prefab; field trống → null; item không trong bảng → null; Identity → null; item không phải đồ → null.
- EditMode pool (nếu dựng được không cần scene): `ClearHeroItemPools` chỉ dọn nhóm skin.
- Play test: Chrono → Sword I/II/III, Bow, Armor trên Map ra prefab Chrono; nhặt vẫn đúng sức mạnh/đồ; đổi về hero gốc → prefab gốc, pool skin bị dọn; hero gốc không đổi gì.

## Để builder quyết
Tên prefab/folder (gợi ý `Prefabs/Item/Skins/<Hero>/`), user tự dựng prefab.
