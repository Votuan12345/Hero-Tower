# Shop Skin — anim idle Spine thay ảnh tĩnh (vẫn Addressable)

Ngày 2026-12-07, nhánh `relic-system`. Phương án A, user đã chọn.

## Mục đích
Thẻ skin ở Shop (tab Skin) phát anim idle Spine của skin thay vì chỉ ảnh tĩnh. Skeleton và atlas của skin vẫn load qua Addressable (`HeroDataSO.modelPrefab`): không gắn cứng vào Shop popup và không bị duplicate trong build. Scale ở Shop độc lập với Home.

## Hiện trạng
- `HomeHeroView` tự làm hết: load `modelPrefab` (qua `AddressableHandleCache`), lấy `SkeletonAnimation` → gán `SkeletonDataAsset` + PMA/tintBlack cho `SkeletonGraphic`, áp `homeSkins` và `homeScale`, phát idle/special, release.
- `ShopSkinCardView` chỉ có nút mua/trang bị, art là ảnh tĩnh. Panel tab bật/tắt bằng `SetActive` nên `OnEnable`/`OnDisable` của thẻ chạy theo tab.

## Hướng phụ thuộc
```
HomeHeroView ──► HeroSkeletonGraphicLoader ──► AddressableHandleCache, HeroDataSO
ShopSkinCardView ──► HeroSkeletonGraphicLoader
```
Loader là View thuần, không biết Home hay Shop. Gameplay không đổi.

## Thiết kế
**Mới: `UI/Hero/HeroSkeletonGraphicLoader.cs`** (MonoBehaviour, cùng GO với `SkeletonGraphic`)
- `UniTask<bool> ShowAsync(HeroDataSO hero, float scale, CancellationToken ct)`: load `modelPrefab` → gán skeleton → áp `homeSkins` → scale = scale gốc của graphic × `scale`. Trả false khi `modelPrefab` trống hoặc load lỗi (warn 1 lần mỗi hero).
- `void ShowDefault(HeroDataSO hero, float scale)`: dùng `SkeletonDataAsset` có sẵn trên graphic lúc Awake (hero gốc ở Home) rồi release các handle.
- `void Release()`: release handle; tự gọi ở `OnDestroy`.
- Phần chuyển từ `HomeHeroView` sang: `CaptureDefaults`, `SetSkeleton` (giữ gotcha xoá `initialSkinName`/`startingAnimation`), `ApplySkinAndScale`, cache.

**Sửa: `HomeHeroView`**: giữ việc chọn hero theo `EquippedHeroId`, fallback hero gốc, idle/special loop. Gọi loader với `hero.homeScale`. Hành vi giữ nguyên.

**Sửa: `ShopSkinCardView`**: thêm `preview` (loader), `staticArt` (GameObject ảnh tĩnh hiện tại), `previewScale` (mặc định 1).
- `OnEnable`: `ShowAsync(hero, previewScale)`. Thành công → bật graphic, tắt ảnh tĩnh, phát `homeIdleAnimation` loop. Thất bại → giữ ảnh tĩnh.
- `OnDisable`: huỷ load, release, tắt graphic, bật lại ảnh tĩnh.

**Prefab (qua Editor, bằng script):**
- Thêm `SkeletonGraphic` (Spine UI material, tắt sẵn) + loader vào mỗi thẻ skin.
- Gán `staticArt`.
- Home: thêm loader cạnh `SkeletonGraphic` của `HomeHeroView`.

## Giữ nguyên hành vi
- Home: hero, skin, scale, idle/special như cũ.
- Shop: nút, giá, trạng thái như cũ. Nếu skin chưa có `modelPrefab` thì vẫn hiện ảnh tĩnh.

## Kiểm tra
- Compile, chạy full EditMode (baseline: 5 test Terrain hỏng sẵn).
- Play:
  - Mở Shop tab Skin → Chrono phát idle.
  - Đổi tab hoặc đóng Shop → không lỗi; mở lại vẫn phát.
  - Home vẫn đúng hero đang trang bị và scale cũ.
  - Chỉnh `previewScale` trên thẻ không làm đổi Home.
