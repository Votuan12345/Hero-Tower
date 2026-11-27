# Shop Popup (tab Coins + Pet) — design

Ngày: 2026-11-20 · Nhánh `relic-system`

## Mục đích
Một `ShopPopup` dùng chung (đã dựng sẵn trên `Main.unity`) với 2 tab:
- **Coins**: thẻ xem video nhận coin free, pack Remove Ads, các gói coin.
- **Pet**: lưới 6 thẻ pet, có hình Spine động, nút giá / `Equip` / `Equipped`, dấu chấm than mở popup info talent.

Tab Skin để sau (chưa có hero). Shop này cũng là phần mua pet trước đây đã hoãn.

## Quyết định của user
- Pet mua theo giá từng pet: pet giá coin thì trừ coin, pet giá $ thì mua IAP.
- Nút Pet ở Home mở Shop ở tab Pet. Shop **phải có nút bỏ trang bị**.
- Nút "+" ở ô coin (`CoinShopEntryButton`) mở Shop ở tab Coins. Mở từ chỗ khác thì vào tab mặc định.

## Phương án
1. **(Chọn)** Thêm script `ShopPopup` mới, gắn vào popup trên scene, kèm 2 view tab bind vào các thẻ đã dựng sẵn. `CoinShopPopup` cũ (dạng list sinh từ prefab) ngừng được gọi. File và config của nó vẫn giữ nguyên.
2. Mở rộng `CoinShopPopup` cũ. Loại vì layout của nó là list sinh từ prefab, không khớp các pack user đã dựng tay.
3. Lấy giá pet bằng cách parse chuỗi `priceLabel`. Loại vì chuỗi kiểu "50.000" / "$4.99" dễ sai. Thay bằng config có kiểu dữ liệu rõ ràng.

## Hướng phụ thuộc
```
ShopPopup (UI) ──► ShopCoinsTab / ShopPetTab / PetInfoPopup (UI)
ShopPetTab ──► DataManager (TryBuyPetWithCoins / EquipPet / UnequipPet), IAPManager.BuyPack, PetShopConfigSO, PetDatabaseSO
ShopCoinsTab ──► DataManager, IAPManager, ManagerAds, CoinShopConfigSO
IAPManager ──► DataManager.UnlockPet (giao dịch pet)
DataManager ──EventBus──► PetCollectionChangedEvent / CurrencyChangedEvent ──► UI tự refresh
```
Gameplay/Data không biết UI.

## Thiết kế
**Data / config**
- `PetShopConfigSO` (mới, `Data/Configs/Shop/PetShopConfig.asset`), mỗi pet một entry: `petId`, `PetPriceKind {Coin, Iap}`, `coinPrice`, `productId`, `fallbackPrice`.
  - Có thêm `TryGetByPetId` và `TryGetIapByProductId`.
  - Giá ban đầu chép từ `priceLabel`: Slime/Mushroom/Fox giá coin, Reaper/Dragon/Phoenix giá IAP.
  - Không sửa `PetDataSO.cs`, vì chat VFX đang sửa dở file đó.
- Logic thuần (test được) `PetShopLogic`: tính trạng thái nút `Buy / Equip / Equipped` từ owned + equipped.
- `DataManager.TryBuyPetWithCoins(petId, cost)`: `SpendCurrency` thành công thì `UnlockPet`. Trả về bool.

**IAP** (sửa trong `IAPManager`, tag `[PetShop]`)
- Fetch product pet dạng NonConsumable.
- `OnPurchasePending` gặp product pet thì `UnlockPet`.
- `OnPurchasesFetched` (restore) gặp product pet thì `UnlockPet`.
- Product id mặc định: `com.count.and.conquer_pet_<petid>`. User đổi lại cho khớp store.

**UI**
- `ShopPopup : PopupUI`
  - Có `Show(ShopTab tab)` và `Show()` (= tab mặc định Pet).
  - Đổi sprite tab xanh/vàng theo tab đang mở, bật/tắt panel tương ứng.
  - Dừng `timeScale` giống `CoinShopPopup` cũ, vì nút "+" mở được shop lúc đang trong màn chơi.
- `ShopCoinsTab`: bind các node đã có (`Watch_Video Pack`, `RemoveAds`, `PaclCoins1..5`) với `CoinShopConfigSO` theo `packId` gán trên Inspector.
  - Hiện giá localized hoặc giá fallback.
  - Thẻ video giữ cooldown và giới hạn lượt/ngày.
  - Mua Remove Ads xong thì ẩn thẻ RemoveAds.
- `ShopPetTab` + `ShopPetCardView` (6 thẻ dựng trên scene qua Unity CLI theo layout mockup):
  - Mỗi thẻ có tên, `SkeletonGraphic` phát anim idle, nút và chấm than.
  - `SkeletonDataAsset` lấy từ `SkeletonAnimation` trong `visualPrefab` của pet, nên không cần thêm data.
  - Nút giá: pet giá coin hiện số coin (vd. "20,000"); pet giá IAP hiện giá store, store chưa trả giá thì dùng `fallbackPrice`.
  - Bấm `Equip` thì trang bị pet. Bấm `Equipped` thì **bỏ trang bị** (nút đổi về `Equip`).
  - Không đủ coin thì chuyển sang tab Coins.
- `PetInfoPopup`: tên, rank, `talentName`, `talentDescription`. Bấm nền hoặc nút X để đóng.
- `UIManager`
  - Thêm `ShowShop(ShopTab)`.
  - `ShowCoinShopPopup()` chuyển sang gọi `ShowShop(Coins)`.
  - `ShowPetSelectPopup()` chuyển sang gọi `ShowShop(Pet)`.
  - `PetSelectPopup` / `CoinShopPopup` giữ lại file, chỉ không còn được gọi.

## Giữ nguyên hành vi
- Quy tắc cooldown / giới hạn lượt của rewarded coin pack.
- Luồng IAP coin, Remove Ads, Adjust.
- Save pet (`PetCollectionRecord`).

## Khác biệt có chủ đích
- Nút Home Pet giờ mở Shop thay vì `PetSelectPopup`.
- Nút "+" giờ mở Shop mới.

## Lưu ý để user xử lý
- Thẻ RemoveAds ghi "+25000 Coins", nhưng `removeAdsBundleCoinReward` trên `Loading.unity` = 500. Text và giá trị nên khớp nhau.
- Product id IAP của pet phải được tạo trên store.

## Kiểm tra
- EditMode test:
  - `PetShopConfigSO` (tra cứu theo petId và productId).
  - `PetShopLogic` (trạng thái nút).
  - Logic mua bằng coin: đủ coin / thiếu coin / đã sở hữu.
- Play test: xem checklist ở báo cáo cuối.
