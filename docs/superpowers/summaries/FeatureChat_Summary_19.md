# Feature Chat Summary 19 — Skin: cánh, item map, Shop Skin + Home, trail bay, sfx bay, Addressable dupe

Session 2026-12-04, nhánh `relic-system`. Đọc file này trước khi làm tiếp phần skin/shop. Chat trước: `FeatureChat_Summary_18.md` (VFX Chrono). Nguyên tắc: `C:\Users\VoTuan\.claude\principles\code-architecture-principles.md`. **Toàn bộ chat này chưa commit** (user tự commit). EditMode baseline: chỉ 5 test Terrain hỏng sẵn (`TerrainBlockPlannerTests`×3, `TerrainWriterTests`×2).

## 0. ĐANG DỞ — làm trước tiên

Sfx bay đã chuyển từ cấp hero sang **dòng locomotion**. Code đã viết, **chưa biên dịch** (Unity treo vì cửa sổ ở nền):
- `HeroLocomotionEntry.moveLoopSfx` (mới); field `HeroDataSO.moveLoopSfx` và hàm `HeroDataSO.ResolveMoveLoopSfx` đã **xoá**.
- `HeroLocomotionTable`: thêm `Resolve` (private) và `ResolveMoveLoopSfx(clothes, weapon, fallback)`. `TryResolve` giờ dùng `Resolve`.
- `PlayerController`: thêm field `_locomotionTable` (gán ở `ApplyHeroAsync`), property `CurrentClothes`, hàm `ResolveMoveLoopSfx(fallback)`.
- `PlayerMovementController.StartRunningSfx`: gọi `player.ResolveMoveLoopSfx(AudioManager.Instance.sfxRunning)`.
- Test `HeroMoveSfxTests.cs` (5 test) đã viết lại theo bảng locomotion.

**Việc còn lại:**
1. Nhờ user bấm vào cửa sổ Unity, rồi `unity recompile`.
2. Qua Editor, gán `Hero_Fly.ogg` vào `Hero_ChronoKnight.asset` → `locomotion[0]` (dòng `clothes = Armor`) → `moveLoopSfx`. Giá trị cũ ở cấp hero sẽ mất khi field bị xoá.
3. Chạy suite và đối chiếu với baseline.

Luật đúng: Chrono **chỉ bay (anim `anim_vk_moi/fly` + tiếng `Hero_Fly`) khi mặc giáp có cánh**; chưa có cánh thì đi bộ với tiếng chạy thường.

## 1. Quyết định user đã chốt

- **Cánh Chrono `phan_luc_canh`:** chỉ giữ bản sau lưng, sorting = player −1, pet = player −2. `WingVfx_Front` đã xoá.
- **Item trên map theo skin:** gear SO của skin có `mapItemPrefab`. Màn Win vẫn mở khoá đồ của hero gốc. Chưa dùng Addressables (để sau khi có thêm vài hero, gồm cả hero gốc, VFX và Pet).
- **Shop Skin:**
  - Hiện chỉ có Chrono, bán IAP $1.99. **productId để trống cho user điền.** Khi trống vẫn hiện giá fallback nhưng nút Mua khoá.
  - Mua xong không tự trang bị. Bấm "Equipped" thì quay về hero gốc.
  - Thẻ skin là art tĩnh, không dùng Spine.
- **Home:**
  - Bấm hero (gốc hoặc skin) mở Shop tab Skin; nút pet mở tab Coins (cố ý).
  - Skeleton của skin chỉ load khi cần qua Addressables.
  - `homeScale` chỉ scale skeleton, không scale khung UI.
- **Pet ở Home:** dùng 2 slot đặt sẵn (SkeletonGraphic + Button, mặc định tắt), không tạo object lúc chạy.
- **Trail:** khói (`SmokeVFx`) chỉ dành cho hero gốc; mỗi hero mới tự mang trail trong prefab model của nó.
- **3 lỗi nhỏ reviewer báo:** user không cần sửa, vì khó gặp hoặc chưa ảnh hưởng. Chi tiết ở mục 4.

## 2. Đã làm

| Việc | File / asset | Script dựng (`docs/superpowers/scripts/`) |
|---|---|---|
| Cánh sau lưng theo sorting player | `GamePlay/Player/SortingOffsetFollower.cs`; `PetController._maxAttachedFrontOffset`; `Hero_ChronoKnight.prefab` | `chrono_wing_sorting.cs`, `chrono_wing_remove_front.cs` |
| Item map theo skin + pool tách theo hero | `WeaponDataSO`/`SkinDataSO.mapItemPrefab`; `HeroLoadout.ResolveMapItemPrefab`; `EntityPoolManager` (`heroItemPool`, `ClearHeroItemPools`); `EntitySpawner`; `LevelLoader`; test `EntityPoolManagerTests`, `HeroLoadoutTests` | — |
| Icon Reward Room / EndRoom theo skin | lấy từ `mapSprite` trên gear SO (user đã điền, không sửa code) | — |
| Shop Skin (IAP) | `Data/SO/Shop/HeroShopConfigSO.cs` + `Configs/Shop/HeroShopConfig.asset` (gán ở IAPManager, Loading.unity); `DataManager.TryBuyHeroWithCoins`; `IAPManager` (tag `// [HeroShop]`); `UI/Shop/ShopSkinTab.cs`, `ShopSkinCardView.cs`; `ShopPopup.skinTab`; test `HeroShopTests` | `hero_shop_config_setup.cs`, `skin_shop_wire.cs` |
| Hero ở Home theo skin | `UI/Hero/HomeHeroView.cs` (trên HomeCanvas); `HeroDataSO` thêm `homeSkins`, `homeIdleAnimation`, `homeSpecialAnimation`, `homeScale`; `HomePanel` bỏ code anim/skin cũ, thêm `heroView`; Button trên `Model` (`HomePanel.heroButton`) | `home_hero_view_setup.cs`, `home_hero_button_setup.cs` |
| Slot pet ở Home | `UI/Pet/HomePetView.cs` (`mainSlot`/`winSlot`); `HomePet_MainSlot`/`WinSlot` dưới `ModelPreview` | `home_pet_slots_setup.cs` |
| Trail khói chỉ cho hero gốc | `SmokeVFx` chuyển từ `Player.prefab` (`Model/SlotVFX`) sang `Hero_Default.prefab`, giữ nguyên transform world | `hero_trail_move_smoke.cs` |
| Trail bay Chrono | `Hero_ChronoKnight.prefab` → `ChronoTrail` (SortingGroup, offset −1) gồm 3 lớp phát theo quãng đường: `Motes`, `Glyphs`, `Streak`; texture Codex `chrono_trail_mote_2x2` / `_glyph` / `_streak`; material ở `Chrono Knight/Particle System/Trail/`; brief `vfx-briefs/chrono_knight/BRIEF_chrono_fly_trail_textures.md` | `chrono_trail_build.cs` (chạy lại = dựng lại, ghi đè chỉnh tay) |
| Addressable dupe | `VfxParticleBlend.shader` (address `HeroTower/VFX/Particle Blend`) và `circle_AB.mat` đưa vào group `Shared_Assets` | `addressable_shared_vfx_shader.cs` |
| Công chúa kêu sợ hãi mỗi 15–20s, dừng ở node boss | làm ở session riêng: `PrincessEntity.cs`, `Gameplay/Entity/PrincessScaredSfxSchedule.cs`, test `PrincessScaredSfxScheduleTests` (17 test) | — |
| Dọn rác Chrono | các prefab/material/script thử nghiệm cũ của kiếm và súng | — |

Spec/plan:
- Item map: `specs/2026-12-04-skin-map-item-prefab-design.md`, `plans/2026-12-04-skin-map-item-prefab.md`.
- Shop + Home: `specs/2026-12-04-skin-shop-home-design.md`, `plans/2026-12-04-skin-shop-home.md`.

## 3. Gotcha

- `SkeletonGraphic.Initialize(true)` áp `initialSkinName` của skeleton cũ. Nếu skeleton mới không có skin đó (ví dụ `clothes/armor_1` trên Chrono) thì Spine ném "Skin not found". `HomeHeroView` xoá `initialSkinName` và `startingAnimation` trước khi `Initialize`.
- Prefab Player:
  - Model hero gốc được đặt sẵn trong Player (`defaultHeroModel`) và bị tắt khi dùng hero khác.
  - Hero skin được Instantiate dưới `Model`.
  - Vì vậy trail hoặc VFX riêng của từng hero phải nằm trong prefab model của hero đó.
- Model hero gốc ≈ 7 đơn vị local, scale world ≈ 0.7. Hạt khói gốc có size 0.3–0.5 nhân scale 3.
- Unity ở nền làm `eval_file`/`recompile` timeout, nhưng lệnh đôi khi vẫn chạy ngầm. Kiểm tra kết quả trên file trước khi chạy lại. Script nặng thì nhờ user bấm vào cửa sổ Unity.
- Gán serialized field qua script trước, rồi mới xoá field cũ (ví dụ `delaySantoAnim` → `HomeHeroView.specialAnimInterval`).

## 4. Lỗi nhỏ để lại (user đồng ý không sửa)

- `AddressableHandleCache`: catch huỷ trễ 1 frame có thể `Release` nhầm handle mới, nếu đổi skin 2 lần trong cùng 1 frame.
- `TryBuyHeroWithCoins` trừ coin trước khi kiểm tra hero hợp lệ. Hiện chưa có skin bán bằng coin; khi có thì sửa luôn.
- Giá IAP ở tab Skin (và tab Pet) không tự cập nhật khi store trả giá muộn.

## 5. Nhạc nền "lúc to lúc nhỏ" — đã điều tra, chưa sửa

- Code chỉ phát lần lượt `bg[]` (`bgm_1`, `bgm_2`) với volume 0.9 nhân volume Setting. Mixer chỉ có Attenuation, cấu hình không có thay đổi chưa commit.
- Đo bằng ffmpeg: độ to trung bình 2 bài như nhau (-22.2 / -22.3 LUFS).
  - `bgm_1`: chênh to/nhỏ trong bài tới 13.9 LU — vào bài -34, đoạn 70–90s lên -18.6, cuối bài nhỏ dần.
  - `bgm_2`: chênh 8.6 LU.
- **Nguyên nhân là chính file nhạc.** Đã đề xuất (chờ user đồng ý) dùng ffmpeg làm bản `bgm_1` đều tiếng hơn (khoảng 7 LU) để nghe thử. Không thay file gốc khi user chưa đồng ý.

## 6. Việc tiếp theo

- Làm xong mục 0.
- User build lại Addressables, rồi đọc `Library/com.unity.addressables/buildlayout.json` → `DuplicatedAssets` (kỳ vọng rỗng).
- User điền productId IAP của Chrono vào `HeroShopConfig.asset`.
- Commit đợt này khi user Play test ổn. Bỏ `Hero_Test` trước khi build.
- Skin hero tiếp theo, mỗi skin gồm:
  - prefab model, kèm trail riêng nếu có;
  - SO hero + gear có `mapItemPrefab` và `mapSprite`;
  - field Home;
  - dòng locomotion (anim + sfx);
  - 1 dòng `HeroShopConfig`;
  - 1 thẻ trong tab Skin.
- Để sau: chuyển hero gốc, VFX hero và Pet sang Addressables.

## 7. Checklist Play test (chưa test)

- [ ] **Shop Skin:** Chrono hiện "$1.99", nút khoá. Mở khoá bằng QA rồi kiểm tra Chọn → Đang dùng → bấm lại thì về hero gốc.
- [ ] **Home hero:** hiện đúng skin, đúng màu, không lỗi đỏ. Đổi skin nhanh liên tục không hiện nhầm. Bấm hero mở tab Skin, bấm pet mở tab Pet.
- [ ] **Home pet:** vị trí, scale, aura và anim win giống trước.
- [ ] **Item trên map và Reward Room:** đúng đồ và icon của skin. Đổi hero thì pool không giữ prefab cũ.
- [ ] **Hero gốc:** vẫn có khói khi chạy, tiếng chạy cũ.
- [ ] **Chrono chưa có cánh:** đi bộ, tiếng chạy thường, không trail. Cần làm xong mục 0 trước.
- [ ] **Chrono có cánh:** bay, có trail cyan sau lưng, tiếng `Hero_Fly`. Kiểm tra hướng vệt `Streak` (đầu dày phía trước; nếu ngược thì bật Flip X trong Renderer). Đi qua cổng dịch chuyển không bị phát một vệt dài.
- [ ] **Công chúa:** kêu mỗi 15–20s, im khi tới node boss.
