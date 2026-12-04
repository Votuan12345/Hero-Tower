# Shop tab Skin + Hero ở Home + slot Pet Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Tab Skin trong Shop (mua/chọn/bỏ chọn Chrono Knight), Home hiện skin đang mặc (Spine load khi cần qua Addressable), bấm hero ở Home mở tab Skin, Home Pet dùng slot đặt sẵn.

**Architecture:** Data đi qua `DataManager` + `HeroCollectionChangedEvent` sẵn có. Shop Skin chép mẫu tab Pet (config SO + card view + tab). `HomeHeroView` sở hữu `SkeletonGraphic` hero ở Home, load model Addressable của skin bằng `AddressableHandleCache` riêng rồi gắn `SkeletonDataAsset`. `HomePetView` đổi data trên 2 slot đặt sẵn thay vì tạo GameObject.

**Tech Stack:** Unity 6000.0.73f1, C#, Spine-Unity (`SkeletonGraphic`), Addressables, UniTask, Unity IAP, NUnit EditMode, Unity CLI.

**Spec:** `docs/superpowers/specs/2026-12-04-skin-shop-home-design.md`

## Global Constraints

- Nguyên tắc `C:\Users\VoTuan\.claude\principles\code-architecture-principles.md`; UI → Data/Gameplay một chiều; data chỉ sửa qua `DataManager`.
- **Không `git add` / `git commit`** — user tự commit; bước "commit" = báo file.
- Sửa `Assets/_Game/Ads/IAPManager.cs` phải gắn tag `// [HeroShop]` ở mọi dòng/khối mới.
- Product ID IAP của Chrono **để trống** (user điền); fallback giá `"$1.99"`; chỉ 1 skin (`heroId` của Chrono lấy từ `Hero_ChronoKnight.asset`).
- Scene/prefab sửa qua Editor (Unity CLI `eval_file`), không sửa tay YAML; trước khi lưu scene kiểm `isDirty` — nếu scene đã dirty trước khi mình đụng → dừng, hỏi user.
- `run_tests` CLI có thể save scene dirty → kiểm `isDirty` trước khi chạy.
- Thẻ Skin dùng ảnh tĩnh (Image) — không SkeletonGraphic trong tab Skin.

## Review Focus

- Đổi skin liên tục ở Home (Chrono → gốc → Chrono nhanh) khi load chưa xong → không hiện nhầm skin cũ, không rò handle. Kiểm huỷ token trong Task 3 (review code + Play).
- Hero đang mặc không còn trong database / `modelPrefab` trống / load lỗi → Home hiện hero gốc, không lỗi đỏ. Id lạ đã có test `HeroDatabaseTests.FindOrDefault_UnknownId_ReturnsDefault`; modelPrefab trống/lỗi: review + Play.
- IAP product ID trống → không đăng ký product, nút Mua khoá, không crash. Test `HeroShopTests.TryGetIapByProductId_EmptyId_False` + card dùng `canBuy` như Pet.
- Restore purchases mở lại skin đã mua (`OnPurchasesFetched`). Review code Task 1 + Play.
- Pet ở Home sau khi chuyển slot: vị trí/scale/aura/win y như cũ, bấm pet → tab Pet. Play test Task 4.

---

### Task 1: Config + mua skin (data + IAP)

**Files:**
- Create: `Assets/_Game/Scripts/Data/SO/Shop/HeroShopConfigSO.cs` (gồm `HeroShopEntry`, `HeroShopConfigSO`, `HeroShopLogic`)
- Modify: `Assets/_Game/Scripts/Manager/DataManager.cs` (cạnh `UnlockHero`, ~389)
- Modify: `Assets/_Game/Ads/IAPManager.cs` (cạnh các khối `// [PetShop]`: field ~24, đăng ký product ~72, ProcessPurchase ~149, restore ~259)
- Create asset: `Assets/_Game/Data/Configs/Shop/HeroShopConfig.asset` (qua Editor), gán vào `IAPManager` trong scene có IAPManager (tìm scene chứa component; Loading.unity theo ghi chú RemoveAds)
- Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/Data/HeroShopTests.cs`

**Interfaces:**
- Produces: `HeroShopEntry { string heroId; PetPriceKind kind; int coinPrice; string productId; string fallbackPrice; }`
- Produces: `HeroShopConfigSO.entries`, `IReadOnlyList<HeroShopEntry> Entries`, `bool TryGetByHeroId(string heroId, out HeroShopEntry entry)`, `bool TryGetIapByProductId(string productId, out HeroShopEntry entry)` (chỉ kind Iap).
- Produces: `static bool HeroShopLogic.CanBuyWithCoins(HeroShopEntry entry, bool owned, int currency)`.
- Produces: `bool DataManager.TryBuyHeroWithCoins(HeroShopEntry entry)` (trừ coin + `Unlock` + commit, như pet).
- Produces: `HeroShopConfigSO IAPManager.HeroShopConfig { get; }`.

- [ ] **Step 1: Viết test fail** — `HeroShopTests` theo mẫu `PetShopTests`:
```csharp
TryGetByHeroId_FindsEntry          // "chrono" Iap, "coinhero" Coin 5000; missing/null → false
TryGetIapByProductId_OnlyIapEntries // coin entry có productId "shared_id" → false; iap "hero_chrono" → true
TryGetIapByProductId_EmptyId_False  // entry Iap productId "" ; TryGetIapByProductId("") → false
CanBuyWithCoins_Cases               // (coin, !owned, 5000) true; 4999 false; owned false; Iap entry false; null false
```
- [ ] **Step 2:** `unity recompile --project-path "G:/Project Unity/Hero Tower"` → Expected: lỗi CS thiếu `HeroShopConfigSO`.
- [ ] **Step 3:** Implement các type ở Interfaces (CreateAssetMenu `HeroTower/Shop/Hero Shop Config`), `TryBuyHeroWithCoins`, IAPManager: field `[SerializeField] HeroShopConfigSO heroShopConfig` + property; đăng ký `ProductType.NonConsumable` cho entry Iap có productId không rỗng; `ProcessPurchase` và `OnPurchasesFetched` thêm nhánh `heroShopConfig.TryGetIapByProductId` → `DataManager.Instance?.UnlockHero(entry.heroId)`. Tag `// [HeroShop]`.
- [ ] **Step 4:** Tạo asset qua `eval_file` (entry Chrono: kind Iap, productId "", fallbackPrice "$1.99"), gán vào IAPManager (scene dirty-check, lưu scene đó).
- [ ] **Step 5:** Recompile + `unity command run_tests --mode EditMode --timeout 560` → Expected: HeroShopTests pass; chỉ 5 fail Terrain có sẵn.
- [ ] **Step 6:** Báo file (không commit).

---

### Task 2: Tab Skin trong Shop

**Files:**
- Create: `Assets/_Game/Scripts/UI/Shop/ShopSkinCardView.cs`, `Assets/_Game/Scripts/UI/Shop/ShopSkinTab.cs`
- Modify: `Assets/_Game/Scripts/UI/Shop/ShopPopup.cs` (field `skinTab`, Awake nối handler thiếu coin như `petTab`)
- Scene: panel Skin user đã vẽ (tìm trong `ShopPopup` ở Main.unity); nối `TabEntry` Skin + references qua Editor. Không tìm thấy panel/thẻ → dừng, báo user tên object cần.

**Interfaces:**
- Consumes: Task 1 (`HeroShopConfigSO`, `HeroShopLogic`, `TryBuyHeroWithCoins`, `IAPManager.HeroShopConfig`); `PetCardState`, `PetShopLogic.GetCardState`; `DataManager.HeroCollection/EquipHero/EquipDefaultHero`; `HeroCollectionChangedEvent`.
- Produces: `ShopSkinCardView.Bind(HeroDataSO hero, PetCardState state, string priceLabel, bool isCoinPrice, Action<HeroDataSO> onAction)`; `HeroDataSO ShopSkinCardView.Hero`; field `[SerializeField] HeroDataSO hero` trên thẻ (gán trong scene); `ShopSkinTab.SetNotEnoughCoinsHandler(Action)`.

- [ ] **Step 1:** `ShopSkinCardView`: fields như `ShopPetCardView` trừ `spine`/`infoButton` (nameText tuỳ chọn — art có sẵn tên thì để trống). Logic nút giống Pet: `canBuy = state != Buy || !string.IsNullOrEmpty(priceLabel)`.
- [ ] **Step 2:** `ShopSkinTab`: `List<ShopSkinCardView> cards`; `OnEnable` subscribe `HeroCollectionChangedEvent` + Refresh; Refresh: mỗi thẻ có `hero` → state theo `IsOwned(heroId)` / `EquippedHeroId == heroId`; giá như `ShopPetTab.GetPriceLabel` (Iap productId rỗng → `null` để khoá nút); action: Equip → `EquipHero`, Equipped → `EquipDefaultHero`, Buy → Iap `BuyPack(productId)` / Coin `TryBuyHeroWithCoins` (thiếu coin → handler; đủ → sfxBuy).
- [ ] **Step 3:** `ShopPopup`: `[SerializeField] ShopSkinTab skinTab;` + `skinTab.SetNotEnoughCoinsHandler(() => SelectTab(ShopTab.Coins))`.
- [ ] **Step 4:** Recompile + EditMode suite → Expected: 0 lỗi CS; chỉ 5 fail Terrain.
- [ ] **Step 5:** Nối scene qua Editor (dirty-check trước). Báo file + đối tượng scene đã nối.

---

### Task 3: Hero ở Home theo skin

**Files:**
- Modify: `Assets/_Game/Scripts/Data/SO/Hero/HeroDataSO.cs` (nhóm Header "Home")
- Create: `Assets/_Game/Scripts/UI/Hero/HomeHeroView.cs`
- Modify: `Assets/_Game/Scripts/UI/HomePanel.cs` (bỏ `SetupCharacterDemo/SetCharacterSkin/PlayIdle/LoopCharacterAnimation*`, `OnClickHero` → `UIManager.Instance?.ShowShop(ShopTab.Skin)`)
- Data qua Editor: `Hero_Default.asset` và `Hero_ChronoKnight.asset` điền field Home; thêm `HomeHeroView` vào Home trong Main.unity, gán graphic + database.

**Interfaces:**
- Produces trên `HeroDataSO`: `public List<string> homeSkins = new();`, `public string homeIdleAnimation = "idle";`, `public string homeSpecialAnimation;`, `public float homeScale = 1f;`
- Consumes: `HeroDatabaseSO.FindOrDefault(string heroId)` sẵn có (rỗng/không tìm thấy → `Default`, đã có test).
- Produces: `HomeHeroView.Play(bool loopSpecial)` và `HomeHeroView.Stop()` (HomePanel gọi trong OnEnable/OnDisable thay cho `isSantoAnim` logic cũ).

- [ ] **Step 1-3:** Thêm field Home vào `HeroDataSO` (không logic → không test riêng); recompile 0 lỗi.
- [ ] **Step 4:** `HomeHeroView`:
  - Fields: `[SerializeField] SkeletonGraphic graphic; [SerializeField] HeroDatabaseSO database;`. Awake lưu `SkeletonDataAsset` gốc + `pmaVertexColors`/`tintBlack` gốc của graphic + scale skeleton gốc.
  - OnEnable subscribe `HeroCollectionChangedEvent` → `ApplyAsync(database.FindOrDefault(evt.EquippedHeroId))`; lần đầu áp theo `DataManager.Instance.HeroCollection.EquippedHeroId`.
  - `ApplyAsync(HeroDataSO hero)`: huỷ CTS cũ; hero gốc (hoặc `modelPrefab` không hợp lệ) → dữ liệu gốc + `ReleaseAll`; skin → `AddressableHandleCache.LoadAsync(hero.modelPrefab, token, "HomeHeroView")` → `GetComponentInChildren<SkeletonAnimation>(true)`; null/lỗi → về gốc, `GameLogger.LogWarning` 1 lần/hero; thành công → gán `skeletonDataAsset`, đặt pma/tintBlack theo `SkeletonAnimation` nguồn, `Initialize(true)`, `ReleaseAllExcept(key)`. Sau đó áp skin (`homeSkins` ghép `new Skin("runtime")`, bỏ qua tên không có + log), `Skeleton.ScaleX/ScaleY = gốc × homeScale` giữ dấu, phát idle (+ vòng special nếu đang Play với loopSpecial và `homeSpecialAnimation` không rỗng). Kết quả load về khi token đã huỷ → bỏ.
  - OnDestroy: huỷ CTS, `ReleaseAll`.
- [ ] **Step 5:** `HomePanel`: field `[SerializeField] HomeHeroView heroView;` gọi `heroView.Play(isSantoAnim)` / `heroView.Stop()`; xoá code anim/skin cũ; `OnClickHero` mở `ShopTab.Skin`.
- [ ] **Step 6:** Editor: điền Home field (Default: `clothes/armor_1`, `weapon/unarmed`, `idle`, `unarmed_attacks_2/unarmed_attacks_2_3`, 1; Chrono: `clothes/skin_giap`, `weapon/unarmed`, `idle`, `unarmed_attacks_2/unarmed_attacks_2_3`, 1); thêm `HomeHeroView` vào object Home, gán graphic = `HomePanel.skeletonAnimation`, database = `HeroDatabase.asset`, `HomePanel.heroView`. Dirty-check, lưu.
- [ ] **Step 7:** Recompile + suite → Expected như Task 2. Báo file.

---

### Task 4: Slot Pet đặt sẵn

**Files:**
- Modify: `Assets/_Game/Scripts/UI/Pet/HomePetView.cs` (`Create` ~156, `Clear` ~258)
- Scene: tạo `HomePet_MainSlot`, `HomePet_WinSlot` (SkeletonGraphic + Button transition None, inactive, cùng parent với hero, ngay sau hero; material = material graphic hero) qua Editor; gán vào `HomePetView`.

**Interfaces:**
- Produces: `[SerializeField] SkeletonGraphic mainSlot, winSlot` trên `HomePetView`.

- [ ] **Step 1:** `Create(prefab, data)` → `Bind(SkeletonGraphic slot, GameObject prefab, PetDataSO data)`: slot null → log 1 lần, return null; gán `skeletonDataAsset` + `Initialize(true)`, bật slot, `MatchRectTransformWithBounds()`, giữ nguyên phần tính anchor/pivot/scale/vị trí/ScaleX; `Button` của slot nối `OnClickPet` một lần trong Awake. Bỏ `NewSkeletonGraphicGameObject`, `AddComponent<Button>`, đổi tên GameObject.
- [ ] **Step 2:** `Clear()`: tắt 2 slot (không Destroy), aura vẫn Destroy như cũ.
- [ ] **Step 3:** Recompile + suite → Expected như Task 2.
- [ ] **Step 4:** Editor tạo 2 slot + gán; dirty-check, lưu. Báo file + checklist Play test toàn tính năng:
  - Shop tab Skin: Chrono hiện "$1.99" và nút khoá cho tới khi có productId (QA unlock để test tiếp) → Chọn → Đang dùng → bấm lại → hero gốc.
  - Home hiện Chrono (idle + anim đặc biệt, đúng màu); đổi qua lại nhanh không hiện nhầm; Profiler chỉ 1 skeleton skin.
  - Bấm hero Home → Shop tab Skin; bấm pet → tab Pet; nút Shop → tab Coins.
  - Pet ở Home: vị trí/scale/aura/win như cũ.
  - Vào trận: đúng skin; về Home: vẫn đúng.
