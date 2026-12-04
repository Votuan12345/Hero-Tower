# Shop tab Skin + Hero ở Home theo skin + slot Pet đặt sẵn — design

Ngày 2026-12-04, nhánh `relic-system`. User duyệt trong chat. Mockup: tab Skin (thẻ Chrono Knight giá $1.99, thẻ Divine Simian nút Equip) — user đã vẽ UI.

## Mục đích / vì sao
Skin hero (cosmetic) cần chỗ **mua / chọn / bỏ chọn** cho người chơi và phải **thấy được ở Home**. Hiện chỉ có `HeroSelectPopup` tạm (QA) và Home luôn vẽ hero gốc. Đồng thời user muốn Home Pet đi cùng một kiểu với Hero (slot đặt sẵn trong scene), và về lâu dài giảm RAM (load khi cần).

## Mục tiêu
1. Tab **Skin** trong `ShopPopup`: mỗi skin một thẻ (đặt sẵn trong scene), nút **Mua → Chọn → Đang dùng**; bấm "Đang dùng" = bỏ chọn → hero gốc.
2. **Home** hiện skin đang mặc; Spine của skin **load khi cần** qua Addressable (model `HeroDataSO.modelPrefab` sẵn có), chỉ skin đang mặc ở RAM.
3. Bấm vào hero ở Home (gốc hay skin) → mở Shop tab Skin.
4. `HomePetView` dùng **slot đặt sẵn** (SkeletonGraphic + Button, mặc định tắt) thay vì tạo lúc chạy.

## Không làm (non-goals)
- Addressable cho Pet / VFX hero / hero mặc định (task sau).
- Thẻ cho hero gốc trong tab Skin (bỏ chọn skin = về hero gốc).
- Đổi luật chơi, tab Pet/Coins, item trên Map theo skin (đã làm).
- Màn Win/Lose/Banner theo skin.

## Anti-goals
- Spine của mọi skin nằm sẵn trong RAM ở Home (đúng thứ user muốn tránh).
- Home trống / nhấp nháy khi đang load skin: phải luôn có hình (hero gốc) cho tới khi skin sẵn sàng.

## Ràng buộc
- Nguyên tắc `C:\Users\VoTuan\.claude\principles\code-architecture-principles.md`: UI → Gameplay/Data một chiều; data sửa qua `DataManager` (`UnlockHero`, `EquipHero`, `EquipDefaultHero`); event `HeroCollectionChangedEvent` đã có; comment tối thiểu; không DI container.
- `IAPManager` (Assets/_Game/Ads) là code của user: mọi sửa đổi gắn tag `// [HeroShop]` như `// [PetShop]` đang có.
- **Product ID IAP để trống — user tự điền.** Hiện chỉ 1 skin (Chrono Knight, IAP, fallback "$1.99").
- Sửa scene/prefab qua Editor (Unity CLI), không sửa tay YAML; không tự Save scene khi user có thay đổi chưa lưu. User tự commit.

## Hiện trạng (đã đọc code)
- `HeroCollectionRecord` (owned list + equippedHeroId, rỗng = gốc), `DataManager.UnlockHero/EquipHero/EquipDefaultHero` → `HeroCollectionChangedEvent { EquippedHeroId }`.
- `ShopPopup`: enum `ShopTab { Pet, Coins, Skin }`, `TabEntry[]` (button/image/panel), `ShowTab(tab, allowTabSwitch)`. Tab Skin chưa nối.
- Tab Pet mẫu: `ShopPetTab` (cards theo thứ tự database, Refresh khi event), `ShopPetCardView.Bind(...)`, `PetShopConfigSO` (entry: id, kind Coin/Iap, coinPrice, productId, fallbackPrice), `PetShopLogic.GetCardState/CanBuyWithCoins`, `DataManager.TryBuyPetWithCoins`, `IAPManager`: đăng ký product NonConsumable từ config, `ProcessPurchase` + restore (`OnPurchasesFetched`) → `UnlockPet`. Mua xong **không** tự mặc (thẻ chuyển sang "Chọn").
- `HomePanel`: `SkeletonGraphic skeletonAnimation` (hero gốc) + `heroButton` → `UIManager.ShowHeroSelectPopup()`; `SetupCharacterDemo()` ghép skin `clothes/armor_1` + `weapon/unarmed`; idle `idle`, lặp `unarmed_attacks_2/unarmed_attacks_2_3` nếu `isSantoAnim`.
- `HomePetView`: tạo `SkeletonGraphic` (main + win) bằng `NewSkeletonGraphicGameObject` từ `SkeletonAnimation.skeletonDataAsset` của `visualPrefab`/`winVisualPrefab`, AddComponent `Button`, đặt sibling sau hero, tính vị trí/scale theo `worldToHome`, `followOffset`, `visualScale`; aura bằng `UIParticle`.
- `PlayerController` load model hero qua `AddressableHandleCache` riêng; Addressables đếm tham chiếu nên Home load cùng key không nhân đôi RAM.

## Hướng phụ thuộc
```
ShopSkinTab / ShopSkinCardView (UI) → DataManager (HeroCollection), HeroDatabaseSO, IAPManager.HeroShopConfig
HomeHeroView (UI) → HeroDatabaseSO, DataManager.HeroCollection, AddressableHandleCache ; lắng nghe HeroCollectionChangedEvent
HomePanel (UI) → HomeHeroView (gọi play/stop), UIManager (mở Shop tab Skin)
IAPManager → DataManager.UnlockHero (giống UnlockPet)
HomePetView (UI) → slot SkeletonGraphic đặt sẵn
```
Không mũi tên ngược từ Data/Gameplay sang UI.

## Phương án (đã chọn)
- Home load skin: **load khi cần** (Addressable model sẵn có → lấy `SkeletonDataAsset` gắn vào `SkeletonGraphic` có sẵn) — chọn. Loại: field Spine UI tham chiếu thẳng trong `HeroDataSO` (mọi skin ở RAM).
- Thẻ shop: **đặt sẵn trong scene theo art user** (như tab Pet) — chọn. Loại: sinh thẻ từ data (art mỗi thẻ khác nhau).
- Pet ở Home: **slot đặt sẵn** — chọn vì đồng bộ với hero và chỉnh được trong Editor; không nhẹ hơn đáng kể (texture pet vẫn tham chiếu thẳng — để task Addressable).

## Thiết kế
### A. Tab Skin
- `HeroShopConfigSO` (`Data/SO/Shop/`), cùng mẫu `PetShopConfigSO`: entry `{ heroId, kind (Coin/Iap), coinPrice, productId, fallbackPrice }`, `TryGetByHeroId`, `TryGetIapByProductId`. Dùng lại enum `PetPriceKind` và `PetCardState`/`PetShopLogic` (đổi tên chung không làm — tránh refactor ngoài phạm vi). Asset `Data/Configs/Shop/HeroShopConfig.asset`: Chrono, Iap, productId trống, fallback "$1.99".
- `IAPManager`: field `heroShopConfig` + property; đăng ký product NonConsumable (bỏ qua productId trống); `ProcessPurchase` + restore → `DataManager.UnlockHero(heroId)`. Tag `// [HeroShop]`.
- `DataManager.TryBuyHeroWithCoins(HeroShopEntry)` (cùng mẫu pet) — để hỗ trợ skin giá coin sau này.
- `ShopSkinTab` + `ShopSkinCardView` (`UI/Shop/`): cards đặt sẵn, gán `HeroDataSO` trực tiếp trên từng thẻ (không theo thứ tự database vì database chứa hero gốc + `Hero_Test`). Card: tên, nút, label giá/icon coin, trạng thái Mua/Chọn/Đang dùng, nút khoá khi IAP thiếu productId hoặc không có entry. Refresh khi `HeroCollectionChangedEvent`. Thiếu coin → chuyển tab Coins (như Pet).
- `ShopPopup`: field `skinTab`, nối handler thiếu coin; tab Skin hiện như các tab khác. Scene: user dựng panel + thẻ theo art; Claude nối reference qua Editor nếu user muốn.
- Mua xong: thẻ sang "Chọn" (giống Pet, không tự mặc).

### B. Hero ở Home
- `HeroDataSO` thêm nhóm "Home": `homeSkins` (List<string>, tên skin Spine ghép lại; trống = skin mặc định của skeleton), `homeIdleAnimation` (mặc định "idle"), `homeSpecialAnimation` (trống = chỉ idle), `homeScale` (float, 1). Hero gốc điền đúng giá trị hiện tại (`clothes/armor_1`, `weapon/unarmed`, `idle`, `unarmed_attacks_2/unarmed_attacks_2_3`).
- `HomeHeroView` (`UI/Hero/`, MonoBehaviour trên Home): giữ `SkeletonGraphic` hero sẵn có + `HeroDatabaseSO`. Lấy hero đang mặc (rỗng/không tìm thấy → `database.Default`). Hero gốc: dùng `SkeletonDataAsset` gốc của graphic (lưu lúc Awake). Skin: `AddressableHandleCache.LoadAsync(hero.modelPrefab)` → `GetComponentInChildren<SkeletonAnimation>(true).skeletonDataAsset` → gán + `Initialize(true)`, áp skin/anim/scale; đổi hero → `ReleaseAllExcept(key)`; về gốc / OnDestroy → `ReleaseAll`. Trong lúc load vẫn hiện hình cũ; load lỗi/huỷ → giữ hero gốc, log 1 lần. Huỷ theo `CancellationToken` khi đổi lần nữa hoặc destroy.
- Vòng anim idle/đặc biệt chuyển từ `HomePanel` sang `HomeHeroView` (`Play()`/`Stop()` gọi từ `HomePanel.OnEnable/OnDisable`, giữ cờ `isSantoAnim`). `SetupCharacterDemo`/`SetCharacterSkin` của `HomePanel` chuyển vào view (dùng `homeSkins`).
- `HomePanel.OnClickHero` → `UIManager.ShowShop(ShopTab.Skin)` (hoặc hàm tương đương sẵn có). `HeroSelectPopup` không còn được gọi (giữ file). QA "Hero: All" giữ nguyên.
- `HomePetView` đang đặt pet theo `hero.rectTransform` → không đổi; nếu skin đổi size hình, vị trí pet theo rect hero vẫn đúng tương đối.

### C. Slot Pet đặt sẵn
- `HomePetView` thêm `[SerializeField] SkeletonGraphic mainSlot, winSlot` (mỗi slot có `Button`, mặc định inactive, nằm sau hero trong hierarchy). `Create(...)` đổi thành gán `skeletonDataAsset` + `Initialize(true)` lên slot, bật slot; bỏ `NewSkeletonGraphicGameObject` + `AddComponent<Button>`; `Clear()` tắt slot + gỡ data thay vì Destroy. Phần tính vị trí/scale/aura giữ nguyên. Slot thiếu → log 1 lần, không hiện pet.
- Dựng 2 slot trong scene: Claude dựng qua Editor (copy cấu hình rect/material từ graphic hero, Button transition None), user chỉnh lại nếu cần.

## Giữ nguyên hành vi
Không mặc skin → Home y như hiện tại (hero gốc, cùng skin/anim). Pet ở Home cùng vị trí/scale/aura/win loop. Tab Pet/Coins không đổi.

## Khác biệt có chủ đích
- Nút hero ở Home mở Shop tab Skin thay vì `HeroSelectPopup`.

## Kiểm tra
- EditMode: `HeroShopConfigSO` lookup (theo heroId, theo productId, chỉ Iap), `TryBuyHeroWithCoins` (đủ/thiếu coin, đã sở hữu, entry Iap), trạng thái thẻ dùng lại `PetShopLogic` (đã có test).
- Play test: mua Chrono (IAP test / QA unlock) → Chọn → Home hiện Chrono (idle + anim đặc biệt), vào trận đúng skin; "Đang dùng" → bỏ → Home về gốc, RAM (Profiler) chỉ còn skin đang mặc; bấm hero Home → Shop tab Skin; thiếu productId → nút khoá; restore purchases mở lại skin; pet ở Home y như cũ (vị trí, aura, win), bấm pet → tab Pet; Spine Chrono qua SkeletonGraphic đúng màu (premultiply alpha).

## Làm rõ sau builder check
Đã trả lời trong chat:
- Thẻ Skin dùng **ảnh tĩnh user đã vẽ** (Image trong scene), **không** SkeletonGraphic → không giữ Spine của skin nào trong RAM. `ShopPopup.Awake` chỉ áp fade material cho SkeletonGraphic dưới `petTab` — không đụng.
- Chỉ **Chrono Knight** trong task này (user: "hiện tại làm 1 skin thôi"). Thẻ Divine Simian trong mockup là mẫu; thêm khi hero đó có `HeroDataSO`.
- `HomePanel.OnClickPet` mở tab Coins là **cố ý** (user yêu cầu 2026-11-27) — giữ nguyên.

Quyết định của Claude (user kiểm khi đọc):
- `homeScale` chỉ nhân vào `Skeleton.ScaleX/ScaleY` (giữ dấu lật), **không** đổi `RectTransform` hero → `HomePetView` (tính theo rect hero) không đổi vị trí/size pet. Pet không cần đặt lại khi đổi hero.
- Giá trị Home của Chrono (Spine có đủ, đã kiểm `hero_Chrono_knight.json`): `homeSkins` = `clothes/skin_giap`, `weapon/unarmed`; `homeIdleAnimation = "idle"`; `homeSpecialAnimation = "unarmed_attacks_2/unarmed_attacks_2_3"` (giống hero gốc). User chỉnh trong SO sau Play test.
- Material/PMA: giữ material Home của graphic; đặt `MeshGenerator.settings.pmaVertexColors` (và `tintBlack` nếu có) theo `SkeletonAnimation` nguồn của model đã load, và trả lại giá trị gốc khi về hero gốc. Sai màu → Play test phát hiện, chỉnh tiếp.

## Để builder quyết
- Tên file/class như trên. Mở Shop dùng hàm có sẵn `UIManager.ShowShop(ShopTab tab)`.
