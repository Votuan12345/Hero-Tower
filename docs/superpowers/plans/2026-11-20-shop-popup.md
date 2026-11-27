# Shop Popup (Coins + Pet) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans. Steps use checkbox (`- [ ]`) syntax.

**Goal:** Gắn logic cho `ShopPopup` có sẵn trên `Main.unity`. Shop có 2 tab Coins và Pet, mở theo tab. Pet mua được bằng coin hoặc IAP, có Spine, có nút Equip / bỏ trang bị và popup info.

**Architecture:** Config pet shop và logic thuần nằm ở `HeroTower.Shop`. `DataManager` sở hữu thao tác ghi. `IAPManager` mở khoá pet khi giao dịch IAP xong. Các view UI bind vào node có sẵn trên scene và refresh qua EventBus.

**Tech Stack:** Unity 6, UGUI + TMP, Spine `SkeletonGraphic`, Unity IAP v5, NUnit EditMode.

**Spec:** `docs/superpowers/specs/2026-11-20-shop-popup-design.md`

## Global Constraints
- Không đụng `Assets/_Game/Materials/Particle/Pet`, `Assets/_Game/Prefabs/Pet/Vfx`, `Assets/_Game/Texture/VFX`, `PetDataSO.cs`.
- Không `git add` / `commit`. Mọi chỗ sửa trong `IAPManager` gắn tag `[PetShop]`.
- Product id IAP của pet có dạng `com.count.and.conquer_pet_<petid lowercase>`, kiểu NonConsumable.
- Giá pet ban đầu: Knight_slime 20000 coin, Mushroom_buddy 25000 coin, Frost_fox 50000 coin, Mini_Reaper $4.99 IAP, Dominance_dragon $7.99 IAP, Red_Phoenix $8.99 IAP.
- Comment tối thiểu, không public setter trên data.

## Review Focus
- Không đủ coin: không trừ coin, không mở khoá, chuyển sang tab Coins.
- Pet đã sở hữu: gọi mua lại cũng không trừ coin.
- Restore purchases: mở khoá lại pet IAP nhưng không cộng thêm thứ gì.
- `petId` có trong DB nhưng thiếu trong `PetShopConfig`: thẻ ẩn nút mua, không crash.
- Mở shop khi popup khác đang dừng game (`timeScale` = 0): tắt shop xong phải trả lại `timeScale` cũ.

---

### Task 1: PetShopConfigSO + PetShopLogic (logic thuần)
**Files:**
- Create: `Assets/_Game/Scripts/Data/SO/Shop/PetShopConfigSO.cs`
- Create: `Assets/_Game/Scripts/Data/SO/Shop/PetShopLogic.cs`
- Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/Data/PetShopTests.cs`

**Produces:**
- `enum PetPriceKind { Coin, Iap }`
- `[Serializable] class PetShopEntry { string petId; PetPriceKind kind; int coinPrice; string productId; string fallbackPrice; }`
- `PetShopConfigSO.Entries`, `TryGetByPetId(string, out PetShopEntry)`, `TryGetIapByProductId(string, out PetShopEntry)`
- `enum PetCardState { Buy, Equip, Equipped }`
- `static PetShopLogic.GetCardState(bool owned, bool equipped)`
- `static bool PetShopLogic.CanBuyWithCoins(PetShopEntry, bool owned, int currency)`

- [ ] Viết test:
  - Tra cứu theo petId / productId; productId của entry giá Coin không khớp `TryGetIapByProductId`.
  - Trạng thái nút: (F,F) → Buy, (T,F) → Equip, (T,T) → Equipped.
  - `CanBuyWithCoins`: đủ coin → true; thiếu coin → false; đã sở hữu → false; entry Iap → false; null → false.
- [ ] Viết code, chạy EditMode test, PASS.

### Task 2: DataManager + IAPManager
**Files:**
- Modify: `Assets/_Game/Scripts/Manager/DataManager.cs`: thêm `bool TryBuyPetWithCoins(PetShopEntry entry)`.
- Modify: `Assets/_Game/Ads/IAPManager.cs`:
  - Thêm field `petShopConfig` và getter `PetShopConfig`.
  - Fetch product pet dạng NonConsumable.
  - Pending và Restore gặp product pet thì gọi `DataManager.UnlockPet`.

- [ ] `TryBuyPetWithCoins`:
  - Dùng `CanBuyWithCoins` với `PlayerData.Currency`.
  - Hợp lệ thì `SpendCurrency`, `Unlock`, rồi `CommitPetCollectionChange`.
- [ ] Sửa IAPManager. Recompile, không có lỗi.

### Task 3: UI scripts
**Files (Create, trong `Assets/_Game/Scripts/UI/Shop/`):**
- `ShopTab.cs`: `enum ShopTab { Pet, Coins }`.
- `ShopPopup.cs`:
  - `ShowTab(ShopTab)`, `Show()` mở tab mặc định Pet.
  - Nút tab và sprite tab active/inactive.
  - Dừng `timeScale` khi mở, trả lại khi đóng.
- `ShopCoinsTab.cs`:
  - Danh sách `[Serializable] CoinPackSlot { string packId; Button button; TMP_Text priceText; TMP_Text coinText; }`.
  - Thẻ video có cooldown. Thẻ RemoveAds ẩn khi đã mua.
- `ShopPetTab.cs` + `ShopPetCardView.cs`:
  - Thẻ pet gồm tên, `SkeletonGraphic`, nút + chữ, chấm than.
  - Bấm `Equipped` thì bỏ trang bị.
- `PetInfoPopup.cs`: hiện tên, rank, talentName, talentDescription.

**Modify:**
- `UIManager.cs`: thêm `ShowShop(ShopTab)`. `ShowCoinShopPopup` và `ShowPetSelectPopup` chuyển sang gọi Shop (giữ fallback popup cũ nếu chưa gán shop).

- [ ] Recompile sạch. Chạy toàn bộ EditMode test.

### Task 4: Scene + asset (Unity CLI eval)
- [ ] Tạo `Assets/_Game/Data/Configs/Shop/PetShopConfig.asset` với giá trong Global Constraints, gán vào `IAPManager` trên `Loading.unity`.
- [ ] Trên `Main.unity`:
  - Gắn `ShopPopup` / `ShopCoinsTab` vào các node có sẵn.
  - Dựng `PopupPet`: 6 thẻ theo mockup, dùng `box_pet`, `ic_notice`, `btn_continue`.
  - Dựng `PetInfoPopup` dùng `box_info`.
  - Gán vào `UIManager.shopPopup`.
- [ ] Save scene, nhưng chỉ khi scene không có thay đổi chưa lưu của user. Kiểm tra lại console không có lỗi.
