# Shop Coin — Design (2026-11-17)

Chat tính năng, nhánh `relic-system`. Nguồn: sheet "IAP shop" trong `Count and Conquer_Hero Power-Weup.xlsx` (số liệu demo). Nguyên tắc: `C:\Users\VoTuan\.claude\principles\code-architecture-principles.md`.

## 1. Mục đích

Thêm popup **Shop Coin** để người chơi mua coin (IAP), nhận coin miễn phí bằng cách xem ads, và mua Remove Ads. Mở bằng nút "+" trên ô coin, được mở ở cả Home lẫn trong trận.

GD chưa chốt giá, id gói, luật gói free, giao diện. Vì vậy:
- mọi số liệu nằm trong asset;
- logic tách khỏi giao diện, để khi có design chỉ làm lại prefab và View.

## 2. Mục tiêu / không làm / tránh

**Mục tiêu**
- 6 gói coin IAP (Consumable): số coin, nhãn, product id, event token Adjust lấy từ asset.
- 1 gói xem ads nhận coin. Thời gian chờ và số lượt mỗi ngày nằm trong asset; giá trị 0 nghĩa là không giới hạn. Khi đang chờ, nút hiện đếm ngược.
- Gói Remove Ads trong shop dùng lại luồng hiện có (thưởng `removeAdsBundleCoinReward`). Đã mua thì ẩn gói này. Hiện cả ở Home lẫn trong trận.
- Nút "+" trên `CurrencyDisplay`: hiện và bấm được ở Home và khi HUD trong trận đang mở. Ẩn khi load màn, intro, tutorial, kết thúc màn (Win / Lose / Treasure).
- Mở shop thì `Time.timeScale = 0`. Đóng shop thì trả lại đúng giá trị trước khi mở.

**Không làm (bước này)**
- Save sở hữu / trang bị cho Pet, Hero: dời sang bước Pet.
- Hiệu ứng coin bay về ô coin sau khi mua.
- Analytics Firebase riêng cho shop.
- Shop Pet / Hero, tab.

**Tránh (dù chạy được vẫn coi là hỏng)**
- Cộng coin hai lần cho cùng một giao dịch.
- Mất coin đã trả tiền khi app bị kill giữa lúc mua.
- Mở shop chồng lên popup kết quả, hoặc làm game chạy lại khi một popup khác đang dừng game.
- Logic luật (thời gian chờ, giới hạn lượt) nằm trong View.

## 3. Ràng buộc từ code hiện có

- `IAPManager` (`Assets/_Game/Ads/`, code Ads của user, Singleton DDOL):
  - đang hardcode 1 sản phẩm NonConsumable `com.count.and.conquer_removeads`;
  - chống xử lý trùng bằng `PlayerPrefs` theo `transactionID`;
  - log Adjust token `7snsqq`.
  - **Mọi chỗ sửa trong file này gắn tag `// [CoinShop]`.**
- Cộng coin: `DataManager.AddCurrency` (phát `CurrencyChangedEvent`, `CurrencyDisplay` tự cập nhật).
- Ads thưởng: `ManagerAds.ins.ShowRewarded(UnityAction<bool> callback, string placeId)`.
  - Ads chưa sẵn sàng thì gọi callback(false) ngay.
  - Không đụng `timeScale` (đã kiểm), nên xem ads khi shop đang dừng game không làm game chạy lại.
- Cổng HUD: `GameplayHudGate` phát `GameplayHudStateChangedEvent` với `State.HudInputEnabled`. Về Home thì `ResetAll()` mở hết. Win / Lose / Treasure chạy dưới khoá `LevelEnd`.
- Popup: kế thừa `PopupUI`, mở qua `UIManager` (mẫu: `ShowAdsOfferPopup`). Win / Lose / Treasure / RelicChoose tự set `timeScale` 0 / 1.
- Bộ đếm ngày của ads hiện có dùng ngày local (`DateTime.Now`, "yyyy-MM-dd") trong `PlayerData`. Gói free dùng cùng quy ước.

## 4. Phương án đã cân nhắc

| | Cách | Đánh đổi |
|---|---|---|
| **A (chọn)** | Config SO + record luật trong `PlayerData` (C# thuần, có test) + `IAPManager` đọc danh sách gói từ config + View mỏng | Nhiều file hơn B. Đúng Data / Logic / View: đổi luật thì sửa asset, đổi design thì sửa View |
| B | Dồn vào `IAPManager` + popup | Nhanh, nhưng logic nằm trong View, không test được, `IAPManager` phình khi thêm Pet / Hero |
| C | Khung "món hàng" chung cho coin / pet / hero | Trừu tượng hoá khi data Pet / Hero chưa có, dễ phải làm lại |

User chọn A.

## 5. Hướng phụ thuộc

```
CoinShopPopup / CoinPackItemView / CoinShopEntryButton (UI)
   ├─→ UIManager (mở popup)
   ├─→ IAPManager.BuyPack / GetLocalizedPrice
   ├─→ ManagerAds.ShowRewarded
   └─→ DataManager (đọc coin, gọi nhận gói free)
IAPManager ─→ CoinShopConfigSO, DataManager
DataManager ─→ PlayerData ─→ RewardedCoinPackRecord (C# thuần)
UI lắng nghe: CurrencyChangedEvent, CoinPackPurchasedEvent, RemoveAdsPurchasedEvent,
              IAPPurchaseFailedEvent, GameplayHudStateChangedEvent
```

Gameplay không biết gì về shop. Shop chỉ đọc trạng thái HUD qua event.

## 6. Thiết kế

### 6.1 Config — `Data/SO/Shop/CoinShopConfigSO.cs` (namespace `HeroTower.Shop`)

```csharp
public enum CoinPackKind { Iap, RewardedAd, RemoveAds }

[Serializable] public class CoinPackEntry
{
    public string packId;        // id nội bộ, dùng cho analytics / debug
    public CoinPackKind kind;
    public string productId;     // chỉ Iap
    public int coinAmount;       // Iap, RewardedAd. RemoveAds lấy từ IAPManager
    public string badge;         // "HOT", "BEST VALUE"… rỗng = không có nhãn
    public string fallbackPrice; // hiện khi store chưa trả giá
    public string adjustToken;   // chỉ Iap; rỗng = không log Adjust
}

CoinShopConfigSO:
    List<CoinPackEntry> packs                  // thứ tự = thứ tự hiển thị
    int rewardedCooldownSeconds                 // 0 = không chờ
    int rewardedDailyLimit                      // 0 = không giới hạn
    string rewardedPlacementId = "CoinShop_Free"
    bool TryGetIapPack(string productId, out CoinPackEntry)
    CoinPackEntry RewardedPack                  // null nếu không có
```

Asset mẫu: `Data/Configs/Shop/CoinShopConfig.asset`, điền số demo từ sheet:
- free: 1000 coin;
- IAP 20k / 50k / 250k / 750k / 2M, giá $0.99 / 2.99 / 4.99 / 9.99 / 19.99;
- product id tạm `com.count.and.conquer_coinpack_1..5`, chờ id thật;
- cooldown 1800s, giới hạn 5 lượt/ngày.

**Cột Bonus của sheet:** coin nhận = `coinAmount`, GD tự cộng bonus vào số này.

### 6.2 Save + luật — `Data/Runtime/RewardedCoinPackRecord.cs` (namespace `HeroTower.Shop`)

Class `[Serializable]` nằm trong `PlayerData` (field `rewardedCoinPack`), cùng mẫu `LevelAttemptRecord`. Save cũ thiếu field vẫn load được (getter `??=`).

- Field lưu: `lastClaimUtcTicks`, `claimDate` (local "yyyy-MM-dd"), `claimCountToday`.
- `double SecondsUntilAvailable(DateTime utcNow, int cooldownSec)`: đếm từ lần nhận cuối; giá trị ≤ 0 nghĩa là đã nhận được.
- `int ClaimsLeftToday(DateTime localNow, int dailyLimit)`: trả `int.MaxValue` nếu dailyLimit = 0. Sang ngày mới thì coi như đã dùng 0 lượt.
- `bool CanClaim(DateTime utcNow, DateTime localNow, int cooldownSec, int dailyLimit)`.
- `void Claim(DateTime utcNow, DateTime localNow)`: tăng lượt (reset nếu sang ngày), ghi thời điểm.

Thời gian truyền vào từ ngoài để test được.

**Đổi giờ máy lùi lại (cooldown âm):** coi như nhận được. Chấp nhận, không chống gian lận ở bước này.

### 6.3 DataManager

- `bool TryClaimRewardedCoinPack(CoinShopConfigSO config)`:
  1. kiểm `CanClaim`;
  2. `Claim`;
  3. `AddCurrency(pack.coinAmount)`;
  4. `SavePlayerData()`;
  5. trả true.
- `void GrantPurchasedCoins(int amount)`: `AddCurrency` + `SavePlayerData()`. Coin trả tiền thì lưu ngay.
- `RewardedCoinPackRecord RewardedCoinPack => PlayerData.RewardedCoinPack` (UI chỉ đọc để vẽ đếm ngược).

### 6.4 IAPManager (`// [CoinShop]`)

- `[SerializeField] CoinShopConfigSO coinShopConfig`. Gán trong scene / prefab chứa `IAPManager`; builder tìm đúng chỗ bằng Editor.
- `FetchProducts()`: giữ Remove Ads, thêm mỗi gói `Iap` thành `ProductType.Consumable`.
- `OnPurchasePending`, sau đoạn chống trùng hiện có:
  - nếu `coinShopConfig.TryGetIapPack(id, out pack)`:
    1. `DataManager.GrantPurchasedCoins(pack.coinAmount)`;
    2. nếu `adjustToken` khác rỗng thì log Adjust revenue (giống Remove Ads);
    3. `EventBus<CoinPackPurchasedEvent>.Raise(new { ProductId, CoinAmount })`.
  - Nhánh Remove Ads không đổi.
  - Vẫn `ConfirmPurchase(order)` ở cuối.
- `OnPurchasesFetched` (restore) không đổi: Consumable không được restore.
- Thêm `public CoinShopConfigSO CoinShopConfig => coinShopConfig;` để UI lấy config. Đây là cách đơn giản nhất vì UI đã gọi `IAPManager.Instance`, không cần thêm Singleton mới.

### 6.5 Event mới — `HeroTower.Events`

Thêm vào `Gameplay/GameEvents.cs`, ngay sau `IAPPurchaseFailedEvent` (struct thuần, không interface):

```csharp
public struct CoinPackPurchasedEvent { public string ProductId; public int CoinAmount; }
```

### 6.6 UI (namespace `HeroTower.UI`)

**`CoinShopEntryButton`** (gắn trên `CurrencyDisplay`, tham chiếu nút "+")
- Nghe `GameplayHudStateChangedEvent`: `button.gameObject.SetActive(evt.State.HudInputEnabled)`.
- Khởi tạo: hiện (Home mặc định mở).
- Bấm → `UIManager.Instance.ShowCoinShopPopup()`.
- Builder kiểm thêm RelicChoosePopup và các popup dừng game khác trong trận có khoá HUD không. Nếu không khoá, thêm điều kiện ẩn "+" khi `Time.timeScale == 0` lúc bấm (chặn bấm, không cần event).

**`CoinShopPopup : PopupUI`**
- `Show`: lưu `_prevTimeScale = Time.timeScale`, đặt 0. Tween / Delay dùng unscaled (`SetUpdate(true)`, `ignoreTimeScale: true`).
- `Hide`: `Time.timeScale = _prevTimeScale`.
- Dựng danh sách `CoinPackItemView` theo `config.packs`, ẩn gói `RemoveAds` nếu `DataManager.HasRemoveAds`.
- Nghe `RemoveAdsPurchasedEvent` (ẩn gói Remove Ads), `CoinPackPurchasedEvent` (sfx / feedback nhẹ), `IAPPurchaseFailedEvent` (không làm gì đặc biệt, chỉ mở lại nút).
- Gói ads:
  1. bấm → `ManagerAds.ins.ShowRewarded(ok => { if (ok) DataManager.Instance.TryClaimRewardedCoinPack(config); refresh(); }, config.rewardedPlacementId)`;
  2. ads không sẵn sàng (callback false) thì không trừ lượt.
- Đếm ngược: cập nhật mỗi giây bằng unscaled time, chỉ khi popup đang mở.

**`CoinPackItemView`**
- Chỉ hiển thị: số coin, giá (`IAPManager.GetLocalizedPrice`, rỗng thì dùng `fallbackPrice`), nhãn, trạng thái nút (khả dụng / đếm ngược "mm:ss" / hết lượt hôm nay).
- Phát callback khi bấm.

**`UIManager`**
- `[SerializeField] CoinShopPopup coinShopPopup`;
- `public void ShowCoinShopPopup()`.

**Prefab placeholder:** popup + item đơn giản (Image, TMP, Button), đặt cạnh các popup hiện có trong canvas của `UIManager`. Thêm nút "+" vào `CurrencyDisplay`. Tạo qua Editor (Unity CLI), không sửa tay YAML.

## 7. Giữ nguyên hành vi

- Mua Remove Ads từ `RemoveAdsOfferPopup` / Home như cũ.
- Restore purchases như cũ.
- `CurrencyDisplay` vẫn hoạt động như cũ ở Win / Treasure (manual mode, fly target). Chỉ thêm nút "+".

## 8. Kiểm tra

**EditMode**
- `RewardedCoinPackRecordTests`: cooldown, giới hạn ngày, sang ngày mới reset lượt, limit 0 / cooldown 0 = không giới hạn, `Claim` cập nhật đúng.
- `CoinShopConfigSO.TryGetIapPack` tìm đúng gói, không nhầm RewardedAd / RemoveAds.
- Chạy toàn bộ EditMode (chuẩn hiện tại 755/760, 5 fail GraphToMap có sẵn).

**Play test**
1. Home: "+" hiện, bấm mở shop; đóng shop thì Home vẫn bình thường.
2. Trong trận đang đi: "+" hiện; mở shop thì game dừng (đồng hồ, nhân vật); đóng thì chạy tiếp.
3. Load màn / intro / tutorial / Win / Lose / Treasure: "+" ẩn.
4. Gói ads: xem xong +1000, nút đếm ngược; hết lượt trong ngày thì báo hết lượt; ads không sẵn sàng thì không mất lượt.
5. Mua IAP (sandbox / Editor fake store): coin cộng đúng một lần; kill app giữa lúc mua rồi mở lại thì coin vẫn vào (pending order).
6. Remove Ads mua trong shop: gói ẩn, banner tắt, +2000 coin; cả trong trận.

## 9. Để builder tự quyết

- Bố cục prefab placeholder, tên GameObject.
- Cách format đếm ngược.
- Vị trí đặt asset config, nếu thư mục `Data/Configs/Shop` không hợp.
