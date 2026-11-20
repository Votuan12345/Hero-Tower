# Hero Skin — Design (2026-11-18)

Chat tính năng, nhánh `relic-system`. Nguồn: sheet "Hero" trong `Count and Conquer_Hero Power-Weup (1).xlsx` (3 hero: Chrono_knight 3.99, Divine_simian 5.99, Shadow_prince 4.99; sheet chưa hoàn thiện, cột Talent và sheet "Skin" còn trống). Nguyên tắc: `C:\Users\VoTuan\.claude\principles\code-architecture-principles.md`.

Ký hiệu: **(user chốt)** = user đã quyết trong chat; **(đề xuất)** = mình tự quyết, user kiểm khi đọc.

## 1. Mục đích

Người chơi sở hữu nhiều **Hero** và chọn 1 hero ở Home. Vào trận, Player dùng hình và đòn đánh của hero đó. Hero là **nhân vật mới hoàn toàn**: skeleton Spine riêng, đồ riêng theo từng nấc (áo Normal → Giáp, Tay không → Kiếm / Cung tier 1–3, đồ God), đòn đánh riêng, idle / di chuyển riêng theo đồ đang mặc (vd. Chrono Knight lơ lửng khi có giáp, Divine Simian cưỡi mây khi cầm vũ khí xa).

Lý do làm bây giờ **(user chốt)**: Pet đang chờ art lâu, dựng trước **khung** chọn hero để khi có art chỉ việc cắm vào.

## 2. Mục tiêu / không làm / tránh

**Mục tiêu**
- Hero **chỉ khác hình và đòn**, không đổi luật chơi **(user chốt)**: power, thắng thua, relic, pet, booster, tutorial giữ nguyên.
- Mỗi hero 1 **prefab Model riêng** (phương án A, **user chốt**), chỉ hero đang chọn được load.
- Item trên map **không phải sửa**: item vẫn trỏ đồ của hero mặc định, khung tự "dịch" sang đồ của hero đang chọn.
- Thêm loại đòn **Chest** cho quái rương, áp dụng cho **mọi hero kể cả hero mặc định** **(user chốt)**.
- Mỗi hero có **đồ God riêng** **(user chốt)**.
- Mỗi hero có **3 nấc giáp + 3 nấc mỗi vũ khí** như hero gốc **(user chốt)**.
- Vũ khí / giáp nằm trên map hiện **hình của hero đang chọn** **(user chốt)**.
- Luật vũ khí **như hero gốc** **(user chốt)**: cận chiến phản đòn quái rương, tầm xa bắn nổ bẫy.
- Save sở hữu / đang chọn, mở khoá bằng **nút QA**, popup chọn hero placeholder ở Home **(user chốt)**.
- Hero mặc định sau khi đổi khung chạy **y như hiện tại**.

**Không làm (đợt này)**
- Mua hero bằng IAP, tab Shop chung Pet + Skin **(user chốt: để sau)**.
- Đổi hình hero ở UI: Home, banner Battle Start, Win, Lose vẫn dùng hero mặc định **(user chốt)**.
- Talent / chỉ số theo hero.
- Đổi hero giữa trận.
- Analytics hero.
- Đổi kiểu chết của quái theo đòn (vd. Shadow Prince làm quái biến mất trong khói tím) — ghi lại, làm sau.

**Tránh (dù chạy được vẫn coi là hỏng)**
- Gameplay / interaction / state biết id hero cụ thể (`if (hero.id == "Chrono_knight")`).
- Hero mặc định đổi hành vi sau khi tách Model (vị trí VFX, mũi tên, aim cung, popup, teleport, motion đòn).
- Thiếu skin / anim / đồ ở hero mới làm crash hoặc treo flow: phải fallback + log 1 lần.
- Giữ nhiều hero trong RAM cùng lúc.
- Code ngoài khối Model giữ cache tham chiếu skeleton / `PlayerSpineAnimator` cũ sau khi đổi hero.

## 3. Hiện trạng (2026-11-18)

**Player.prefab** (`Prefabs/Character/Player.prefab`):
```
Player  [PlayerController, PlayerMovementController, PlayerPowerOrbVFXController, PlayerReachableGroundRingController]
  PlayerAppearanceController  [PlayerAppearanceController]
  EnergyRing, RelicDebtCountdownView, DamagePop, CameraAnchor, Center
  Model  [MeshRenderer, SkeletonAnimation, PlayerSpineAnimator, SpineAimController]
    BowVfxAnchor  [BoneFollower]
    SlotVFX       (VFX chung: Heal, PowerUp, Debuff, Smoke, BloodPool, Flash, Area_star…)
    Shadow
    ArrowWeaponIdle, ArrowWeaponFly (prefab instance)
```

**Ngoại hình:** `PlayerAppearanceController.RebuildSkin` ghép skin Spine `clothes/*` + `weapon/*` trên 1 skeleton. God Blessing ép tên cứng `clothes/armor_god` + `weapon/sword_god`.

**Đồ:** `ItemDataSO.weaponData` → `WeaponDataSO` (9 asset `Data/Configs/Items/Weapon_Data/`: Sword/Bow 1–3, Bow_Old, Unarmed, Sword_God); `ItemDataSO.skinData` → `SkinDataSO` (5 asset `Data/Configs/Items/Skin/`). Mọi thay đồ đi qua **2 cửa**: `PlayerController.SetWeapon(WeaponDataSO)` và `SetSkin(SkinDataSO)` (God Blessing gọi qua `SetGodBlessingSkin`). Mặc định: `unarmedWeaponData`, `defaultSkinData` trên PlayerController.

**Đòn:** `WeaponDataSO.attackA/B/C`. `PlayerAttackPipeline` luân phiên A/B; `PlayerAttackState` ép C khi Boss; `RewardRoomInteraction.PlayRewardRoomAmbushCounterAsync` ép C khi phản đòn quái rương (chỉ khi cầm kiếm); `BowTrapInteraction` ép B.

**Anim:** `PlayerSpineAnimator` dùng tên cứng `idle`, `move`, `move_2`, `hurt`, `die`, `unshackle`, `dance_win`, `dance_reward`; event `arrow_release`; bone `arrowBoneName` (serialized). `SpineAimController` có tên bone IK/muzzle serialized.

**Truy cập từ ngoài:** gần như mọi nơi đi qua getter `PlayerController.SpineAnimator` (interactions, movement, `LevelTimeUpCutsceneController`, `CombatHitFeel`). Field Model-bound trên PlayerController: `spineAnimator`, `appearanceController`, `vfxSlot`, `bowVfxAnchor`, `headAnchor`, `centerPoint`; `PlayerWeaponVFXController` được tạo với `(vfxSlot, bowVfxAnchor)`.

## 4. Phương án đã cân nhắc

| | Cách | Được | Mất |
|---|---|---|---|
| **A (user chốt)** | Mỗi hero 1 prefab Model; Player load prefab của hero đang chọn và nối tham chiếu qua 1 component trên Model | Art tự do (cánh, mây, sách bay); anchor / IK / bone chỉnh trực tiếp trong prefab; chỉ hero đang dùng nằm RAM | Phải tách Model khỏi Player.prefab qua Editor; script đang trỏ thẳng skeleton phải nhận từ Model |
| B | Giữ object Model, chỉ đổi `SkeletonDataAsset`; tên bone / offset anchor / IK khai báo trong SO | Ít file hơn | Mọi khác biệt hình học thành số trong SO; hero càng khác hình càng dễ lệch |
| C (loại) | Đặt sẵn mọi hero trong Player, bật / tắt | Đơn giản | Tốn RAM theo số hero |

## 5. Thiết kế

### 5.1 Hướng phụ thuộc

```
UI (HeroSelectPopup, HeroItemView, nút HERO ở HomePanel, QaPanel) → DataManager, HeroDatabaseSO
GameManager / level load → PlayerController.ApplyHero(HeroDataSO)
PlayerController → HeroModelView (prefab của hero) → PlayerSpineAnimator, PlayerAppearanceController, SpineAimController, anchor
PlayerController.SetWeapon / SetSkin → HeroLoadout (C# thuần) → WeaponDataSO / SkinDataSO của hero
```
Gameplay không biết UI; HeroModelView không biết gameplay (chỉ khai báo tham chiếu).

### 5.2 Data

**Config — `HeroDataSO`** (asset ở `Data/Configs/Hero/`, script ở `Data/SO/Hero/`):
- `id` (string, khớp sheet), `displayName`, `rank`, `priceLabel` (chỉ hiển thị), `icon`.
- `modelPrefab`: `AssetReferenceGameObject` (Addressables). Hero mặc định: tham chiếu trực tiếp trên PlayerController làm fallback, không qua Addressables **(đề xuất)** — luôn có sẵn, không bao giờ load lỗi.
- **Bảng đồ** (`HeroLoadout` data) **(đề xuất, sau builder check)** — khoá bằng **asset của hero mặc định**, không theo (loại, tier):
  - `weapons`: danh sách cặp `WeaponDataSO` mặc định → `WeaponDataSO` của hero (Unarmed, Sword_1–3, Bow_1–3).
  - `skins`: cặp `SkinDataSO` mặc định → `SkinDataSO` của hero (Original, Skin_1–3 giáp — xem mục 8.2).
  - `godWeapon`, `godSkin`: đồ God riêng **(user chốt)**.
  - Lý do: hiện có 3 giáp cùng `clothesType: Armor` (`Skin_1/2/3`, `SkinDataSO` không có tier) và `Weapon_Sword_God` khai báo `weaponType: Sword, tier: 1`; khoá theo loại / tier sẽ gộp sai. Khoá theo asset không cần thêm field, không migrate asset. `Weapon_Bow_Old` không asset nào dùng → bỏ khỏi bảng.
- **Bảng anim nền** theo đồ: danh sách (`ClothesType`?, `WeaponType`?) → `idle`, `move` (có thể nhiều tên move như `move` / `move_2`). Hàng nào khớp cụ thể nhất thắng; không khớp → `idle` / `move` / `move_2` như hiện tại.

**`HeroDatabaseSO`**: danh sách hero + id hero mặc định.

**Hero mặc định** (id đề xuất `Default_hero`, đổi tên được): bảng đồ trỏ đúng 9 `WeaponDataSO` + `SkinDataSO` hiện có, God = `Weapon_Sword_God` / `Skin_God`, bảng anim trống. Hero mới tạo bằng cách nhân bản asset này.

**Save — `HeroCollectionRecord`** trong `PlayerData` (field mới `heroCollection`), giống `PetCollectionRecord`: danh sách id đã sở hữu + id đang chọn. Hero mặc định luôn coi như sở hữu; id đang chọn trống / không tồn tại trong database → hero mặc định. Save cũ không có field → hero mặc định.

**`DataManager`**: `UnlockHero(id)`, `EquipHero(id)`, `ResetHeroesDebug()`; lưu ngay, phát `HeroCollectionChangedEvent`.

### 5.3 Dịch đồ — `HeroLoadout` (C# thuần, có test)

- Tạo từ `HeroDataSO` của hero đang chọn + `HeroDataSO` mặc định.
- `ResolveWeapon(WeaponDataSO itemWeapon)`: null → Unarmed của hero; còn lại tra asset trong bảng hero; không có → **giữ nguyên** `itemWeapon` (đồ hero mặc định) + log 1 lần.
- `ResolveSkin(SkinDataSO itemSkin)`: tương tự.
- **God nhận theo đường vào, không theo loại** **(đề xuất)**: chỉ `SetGodBlessingSkin` (gọi từ `BoosterManager.ActivateGodBlessing`) mới dùng `godWeapon` / `godSkin` của hero. Không sửa `weaponType` của asset `Weapon_Sword_God` (đổi sẽ ảnh hưởng mọi chỗ kiểm `CurrentWeapon == Sword`).
- Hero mặc định: mọi cặp trỏ về chính nó → kết quả y như hiện tại.
- **Fallback hero mới thiếu đồ:** trả đồ hero mặc định là sai skeleton (tên skin không có). `PlayerAppearanceController` đã log khi không tìm thấy skin, nên không crash; đòn đánh vẫn chạy theo `WeaponDataSO` mặc định với tên anim có thể không có → `PlayerSpineAnimator` phải fallback (xem 5.6). **(đề xuất)** chấp nhận cho đến khi art đủ; validate trong Inspector `HeroDataSO` báo ô còn trống.
- **God trống** ở hero mới: giữ đồ đang cầm, chỉ bật VFX God **(đã nêu, user không phản đối)**.

**Cắm vào:** `PlayerController.SetWeapon` / `SetSkin` / `SetGodBlessingSkin` đi qua `HeroLoadout` trước khi gán `CurrentWeaponData` / `CurrentSkinData`. `unarmedWeaponData` / `defaultSkinData` lấy từ hero. Đây là chỗ cắm duy nhất; interaction, booster, item collect không đổi.

`PlayerAppearanceController.RebuildSkin` bỏ tên cứng God: khi God Blessing bật, dùng skin name của `godWeapon` / `godSkin` của hero (truyền vào khi `ApplyHero`); hero mặc định có `weapon/sword_god` / `clothes/armor_god` nên hành vi giữ nguyên.

### 5.4 Đòn Chest

- `AttackVariant` thêm giá trị **`Chest`** ở **cuối** enum (không đổi số A/B/C đã serialize).
- `WeaponDataSO` thêm `attackChest` (`WeaponAttackSequence`), có nút Copy / Paste như A/B/C.
- **Chuỗi fallback ô trống** **(đề xuất)**: `Chest` trống → `C`; `C` trống → `A`; `B` trống → `A`. Hiện mọi asset vũ khí mặc định đều đã điền A/B/C (đã kiểm 2026-11-18), nên hero mặc định không đổi. Hero mới chỉ có 1 đòn thường (Divine Simian cận chiến) hoặc chưa có đòn Boss (Shadow Prince cận chiến, Divine Simian xa) vẫn chạy.
- `RewardRoomInteraction.PlayRewardRoomAmbushCounterAsync` ép `Chest` thay vì `C`.
- `PlayerSpineAnimator` (chỗ fallback tên anim mặc định theo variant) và `PlayerAttackPipeline` / `CountUpcomingAttackHitEvents` phải xử lý `Chest` như một variant ép (giống C).
- **Luật giữ như hero gốc (user chốt):** vũ khí **cận chiến** phản đòn quái rương (dùng đòn Chest); vũ khí **tầm xa** bắn nổ bẫy (`BowTrapInteraction` ép đòn **B**, như hiện tại). Hero nào cũng theo đúng luật này, chỉ khác hình đòn. Art xếp đòn bắn bẫy của hero vào ô B (vd. Chrono Knight đòn 3 "gồng lực bắn").
- Ô `attackChest` chỉ có ý nghĩa với vũ khí cận chiến; với cung vẫn điền được nhưng không dùng tới.

**Gán đòn theo sheet (tham khảo cho art / GD, không phải code):**

| Hero | Cận chiến | Tầm xa |
|---|---|---|
| Chrono Knight | anim hiện tại của hero gốc | A = né + bắn đạn sáng; B = gồng lực bắn (cũng là đòn bắn bẫy); C (Boss) = 2 phát + đạn to xuyên |
| Divine Simian | A = B = nhảy đập; Chest = lùi rồi lao 2 đầu gậy; C (Boss) = thổi lông nhân bản | A = nhảy khỏi mây, lao tới đánh; B = cưỡi mây lao vào rồi nhảy lùi (xem 5.6 "idle sau đòn"); C trống → A |
| Shadow Prince | A = 1 tay nhảy đập; B = 2 tay đập; C chưa có (→ A) | A = bí ngô rơi; B = khói tím làm quái biến mất (kiểu chết riêng: đợt sau) |

### 5.5 Model prefab — `HeroModelView`

**Tách khỏi Player.prefab (qua Unity Editor, không sửa tay YAML):**
- Player giữ object `Model` làm **khung** (motion root, flip, scale teleport) cùng `SlotVFX` (VFX chung) và `Shadow` **(đề xuất)** — các VFX này không phụ thuộc hero, giữ chung để khỏi nhân bản cho mỗi hero.
- Prefab hero (vd. `Prefabs/Character/Heroes/Hero_Default.prefab`) là **con** của `Model`, chứa: `SkeletonAnimation` + `MeshRenderer`, `PlayerSpineAnimator`, `SpineAimController`, `PlayerAppearanceController`, `BowVfxAnchor` (BoneFollower), `ArrowWeaponIdle` / `ArrowWeaponFly`, và (tuỳ chọn) anchor đầu / tâm riêng.
- **`HeroModelView`** (MonoBehaviour mỏng, trên root prefab hero): khai báo tham chiếu `PlayerSpineAnimator`, `PlayerAppearanceController`, `SpineAimController`, `bowVfxAnchor`, và anchor tuỳ chọn (`headAnchorOverride`, `centerOverride`, `vfxSlotOverride` — trống = dùng của Player).

**Nối tham chiếu:** `PlayerController.ApplyHero(...)` instantiate prefab dưới `Model`, đọc `HeroModelView`, gán lại `spineAnimator`, `appearanceController`, anchor; tạo lại `PlayerWeaponVFXController`; gọi khởi tạo `PlayerSpineAnimator` với `modelMotionRoot` = `Model` của Player (trước đây serialized, nay truyền vào); áp lại sorting layer, vũ khí / áo hiện tại, God Blessing nếu đang bật.

**Thời điểm đổi:** lúc load level, trước intro, chỉ khi id hero đang chọn khác hero đang dựng. Hero chỉ đổi được ở Home nên không có đổi giữa trận.

**Addressables:** load prefab hero đang chọn, giải phóng prefab hero cũ khi đổi. Load lỗi → dùng hero mặc định + log.

**Rà cache:** builder rà mọi nơi giữ tham chiếu `SpineAnimator`, `SkeletonAnimation`, `Renderer`, anchor lâu hơn 1 lời gọi (vd. `PlayerWeaponVFXController`, `GhostTrailController`, `CombatHitFeel` lấy delegate `SetTimeScale` — chỉ trong 1 lượt hit nên an toàn, vẫn nên xác nhận), danh sách `renderers` của `PlayerSpineAnimator`, `PlayerDamagePopupController`, `PetController` (đi theo `transform` player), camera.

### 5.6 Anim nền và fallback

- `PlayerSpineAnimator` hỏi bảng anim nền của hero (qua dữ liệu được truyền khi `ApplyHero`) để chọn tên `idle` / `move` theo đồ hiện tại; gọi lại `PlayIdle` khi đồ đổi.
- Thiếu anim (nền hoặc đòn) → log **1 lần mỗi tên** rồi fallback: anim nền → `idle` / `move`; đòn → bỏ anim, vẫn chạy hit theo `fallbackDuration` để flow không treo (cùng tinh thần Pet).
- **Idle sau đòn** **(đề xuất)**: `WeaponAttackSequence` thêm ô tuỳ chọn `idleAfterAttack` (tên anim). Có giá trị → sau đòn đó, idle dùng anim này **cho tới lần di chuyển kế tiếp**; lúc bắt đầu di chuyển có thể chạy 1 anim chuyển tiếp tuỳ chọn (`moveResumeAnimation`, vd. Simian nhảy lên mây). Trống → như hiện tại.
- **Anim khi mặc đồ** **(đề xuất)**: `SkinDataSO` và `WeaponDataSO` thêm ô tuỳ chọn `equipAnimation`. Nhặt item xong (`ItemCollectInteraction`, sau `SetSkin` / `SetWeapon`) nếu có thì chạy 1 lần rồi về idle (vd. Chrono Knight mọc cánh / mở dần cơ khí — mỗi nấc giáp 1 anim). Trống → như hiện tại.
- Bộ anim tối thiểu mỗi hero **(đề xuất)**: `idle`, `move`, `hurt`, `die`, `dance_win`, `dance_reward`, `unshackle`, event `arrow_release` trong anim bắn cung, bone mũi tên / muzzle khai báo trên `PlayerSpineAnimator` / `SpineAimController` của prefab hero.

### 5.7 Hình item trên map theo hero (user chốt)

Chọn hero nào thì vũ khí / giáp nằm trên map cũng mang **hình của hero đó**.

- Hiện tại: mỗi `ItemDataSO` (vd. `Buff/Sword_I.asset`) có prefab riêng (`Prefabs/Item/Weapon/Sword_I.prefab`), hình là `SpriteRenderer` dưới object `Model`; `ItemDataSO.icon` dùng ở rương thưởng (`RewardRoomVisual`) và UI.
- **(đề xuất)** `WeaponDataSO` / `SkinDataSO` thêm ô `mapSprite` (Sprite). Khi spawn item trang bị, item hỏi `HeroLoadout` đồ tương ứng của hero; đồ đó có `mapSprite` → thay sprite của `SpriteRenderer` trong prefab item; trống → giữ hình hiện tại. Hero mặc định để trống → không đổi.
- Áp cho mọi chỗ **trong trận**: item trên node, icon item trong rương thưởng (`RewardRoomVisual`). UI ngoài trận (vd. `ItemUnlockProgressUI`) giữ hình mặc định như các màn UI khác.
- Item không tự đi tìm hero (không `.Instance`): `HeroLoadout` của lượt chơi được truyền xuống lúc load level (vd. `LevelLoader` nhận qua `Initialize`, rồi đưa sprite cho item). Builder chọn cách truyền cụ thể.
- Nếu art cần đổi cả prefab item (vd. Spine thay vì sprite) thì làm sau; đợt này chỉ đổi sprite.

### 5.8 UI + QA (placeholder)

- Nút **HERO** ở `HomePanel` (nhân bản nút PET), mở `HeroSelectPopup` (nhân bản `PetSelectPopup`), item `HeroItemView` (nhân bản `PetItemView`): tên, rank, giá (chỉ chữ), trạng thái Đã có / Đang dùng / Khoá, nút chọn. UI gọi `DataManager.EquipHero`, nghe `HeroCollectionChangedEvent`.
- `QaPanel`: "Hero: All" / "Hero: Reset" cạnh nút Pet.
- Đổi hero có hiệu lực ở level kế tiếp (Player áp hero khi load level).

## 6. Giữ nguyên hành vi

- Hero mặc định: hình, anim, mũi tên, aim cung, VFX slot, popup, teleport, motion đòn, God Blessing như trước.
- `attackChest` trống → quái rương dùng đòn C như trước.
- Save cũ load được, hero mặc định.
- Không đổi số power, luật, tutorial, relic, pet, PowerBalancer.

## 7. Thứ tự làm (mỗi bước play test được, giữ nguyên hành vi)

1. **Đòn Chest** — enum, `attackChest` + fallback, RewardRoom ép Chest. Test pipeline. Nhỏ, độc lập.
2. **Tách Model hero mặc định** — `HeroModelView`, prefab `Hero_Default`, PlayerController nối tham chiếu từ Model (chưa Addressables, chưa đổi hero). **Play test giữ nguyên hành vi** trước khi đi tiếp — bước rủi ro nhất.
3. **Data + dịch đồ** — `HeroDataSO`, `HeroDatabaseSO`, `HeroLoadout` (EditMode test), cắm vào `SetWeapon` / `SetSkin` / God; `RebuildSkin` bỏ tên cứng; bảng anim nền, idle sau đòn, anim khi mặc đồ; hình item trên map theo hero.
4. **Đổi hero lúc load level** — Addressables, giải phóng hero cũ, fallback.
5. **Save + QA + popup chọn hero** — `HeroCollectionRecord`, DataManager, QA, Home.
6. **Hero test** — nhân bản `Hero_Default` thành hero giả (đổi màu / scale, hoặc gắn tạm spine khác) để kiểm đổi hero end-to-end khi chưa có art.

## 8. Còn mở

1. ~~Đòn Chest của vũ khí xa~~ → **đã chốt**: luật như hero gốc (cận chiến đánh quái rương, tầm xa bắn bẫy), xem 5.4.
2. ~~Giáp 3 nấc~~ → **đã chốt**: mỗi hero 3 nấc giáp + 3 nấc mỗi vũ khí như hero gốc.
3. UI hiện hero theo lựa chọn (Home, Battle Start, Win, Lose) — đợt sau.
4. Mua hero (IAP non-consumable, restore, tab Shop chung Pet + Skin) — đợt sau.
5. Kiểu chết theo đòn (Shadow Prince) — đợt sau.

## 9. Để builder quyết

- Tên file / namespace cụ thể (theo lối `HeroTower.Pet` → `HeroTower.Hero`), vị trí asset.
- Cách viết bảng đồ trong `HeroDataSO` (list cặp key/value hay field theo ô) miễn Inspector dễ điền và validate được ô trống.
- Có giữ prefab hero mặc định dưới Model sẵn trong Player.prefab (để Scene view còn thấy nhân vật) rồi thay khi hero khác, hay luôn instantiate lúc runtime.
