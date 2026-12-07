# Feature Chat Summary 20 — Chrono: shader kiếm, bay/hạ cánh, sfx bay, scale VFX; Shop Skin Spine; VFX pet Phoenix/Dragon

Session 2026-12-04 → 07, nhánh `relic-system`. Chat trước: `FeatureChat_Summary_19.md`. Nguyên tắc: `C:\Users\VoTuan\.claude\principles\code-architecture-principles.md`.

- **Mọi thứ dưới đây CHƯA commit** (user tự commit).
- EditMode: **1002/1007**. 5 test hỏng là baseline có sẵn (`TerrainBlockPlannerTests`×3, `TerrainWriterTests`×2).
- **Chat sau: làm hero mới.** Đọc file này + Summary 19 + memory `chrono-knight-skin`, `vfx-iteration-lessons`, `hero-skin-system`. Chrono là hero mẫu để làm theo.

## 1. Chat chính

### 1.1 Shader flipbook kiếm Chrono bị bạc trắng
- **Nguyên nhân:** `eff_sword_attacks_1.mat` dùng blend cộng (Additive) trên texture nền đen, alpha = 255 ở mọi pixel. Trên nền sáng, màu xanh bị cộng thành trắng.
- **Sửa shader chung** `Shaders/VFX/VfxParticleBlend.shader`: thêm toggle `_UseLumaAlpha` (keyword `_LUMAALPHA_ON`, **mặc định tắt**). Khi bật: alpha = max(rgb), output premultiplied, dùng với Blend `One / OneMinusSrcAlpha`. Khoảng 60 material khác không đổi.
- **Material:** `eff_sword_attacks_1.mat` đã bật toggle + blend One/OneMinusSrcAlpha. Script: `chrono_sword_attack1_luma_alpha.cs`.
- Ảnh test (nền sàn, nền rêu, nền tối) cho thấy giữ đúng màu xanh. Flipbook/VFX nền đen nào khác bị bạc thì áp cùng cách.

### 1.2 Sfx bay theo locomotion (hoàn tất §0 của Summary 19)
- Đã compile. `Hero_Fly.ogg` gán vào `Hero_ChronoKnight.asset` → `locomotion[Armor].moveLoopSfx`. Script: `chrono_fly_sfx_locomotion.cs`.
- Kết quả:
  - Chrono mặc giáp có cánh → tiếng bay.
  - Chưa có cánh, và mọi hero khác → `AudioManager.sfxRunning`.

### 1.3 Chrono bay cao 1 unit + hạ cánh chạm đất rồi mới idle
- **Data** `HeroLocomotionEntry` (trong `HeroDataSO.cs`), mới:

  | Field | Ý nghĩa |
  |---|---|
  | `flyHeight` | Khe chân–đất khi bay, world unit; 0 = đi bộ |
  | `flyAnimLift` | Anim bay tự nâng chân bao nhiêu |
  | `takeOffLandDuration` | Thời gian cất/hạ cánh |

  Cùng các getter `Flies`, `AirborneOffset = flyHeight − flyAnimLift`, `GroundedOffset = −flyAnimLift`. `HeroLocomotionTable.Resolve` giờ là public.
- **Số đo Chrono:**
  - Xương chân `leg_*_original2/3`: idle ở 0.44; `anim_vk_moi/fly` ở 1.86–2.02, tức anim tự nâng chân 1.42–1.59.
  - Giá trị đã gán: `flyHeight` 1, `flyAnimLift` 1.45, `takeOffLandDuration` 0.25. Script: `chrono_fly_height.cs`.
- **`PlayerSpineAnimator`:** nâng/hạ `skeletonAnimation.transform` (world → local chia parent lossyScale). Bóng nằm ở `Player/Model/Shadow` nên không bị nâng theo. Cánh và trail là con của hero prefab nên lên theo.
  - **`PlayMove`:** `TakeOff`. Từ mặt đất: đặt offset = GroundedOffset, set anim bay với MixDuration 0, rồi tween lên AirborneOffset. Hero bay thì bỏ resume animation.
  - **`PlayIdle` khi đang bay:** `BeginLanding`. Giữ anim bay, tween về GroundedOffset rồi `FinishLanding`: offset = 0, idle với MixDuration 0.
  - **Anim khác chen vào giữa lúc hạ cánh:** đặt chân xuống đất ngay.
  - **Public API:** `IsAirborne`, `LandAsync()`, `FinishLandingNow()`.
  - **Reset độ nâng:** trong `SetLocomotion`, khi đổi đồ sang dòng không bay, trong `PlayAttackAsync`, `Dispose` và `OnDisable`.
- **`PlayerMovementController.OnMovementComplete`:** nếu đang bay thì `LandThenArriveAsync` (chờ hạ cánh) rồi mới `Arrive` → `InteractionArrived` / `onComplete`. `CancelMovementPreview` gọi `FinishLandingNow` để lượt tới node chạy ngay như trước. Hero không bay chạy đồng bộ như cũ.
- **Test:** `ToolEditor/Editor/Tests/Hero/HeroFlightTests.cs` (5 test).
- **Chỉnh:** lệch chân khi hạ cánh thì sửa `flyAnimLift` trên asset, không sửa code.

### 1.4 Shop Skin phát anim idle Spine (vẫn Addressable)
- **Spec:** `specs/2026-12-07-shop-skin-spine-preview-design.md`.
- **Mới:** `UI/Hero/HeroSkeletonGraphicLoader.cs`
  - `ShowAsync(hero, scale, ct)`, `ShowDefault`, `Release`.
  - Mỗi loader có `AddressableHandleCache` riêng. Game, Home và Shop dùng chung asset nhờ refcount của Addressable: đóng Shop chỉ trả lượt của Shop.
- **`HomeHeroView`:** phần load chuyển sang loader. Loader đặt trên `HomeCanvas/Model`, field `loader`. Hành vi giữ nguyên.
- **`ShopSkinCardView`:** thêm field `preview`, `staticArt` (= `Icon`), `previewScale` (độc lập với `homeScale`). Load trong `OnEnable`, release trong `OnDisable`. Icon hiện khi đang load hoặc load lỗi.
- **Scene `Main.unity`** (đã lưu; trước khi chạy không có thay đổi chưa lưu): `Skin_ChronoKnight/SpinePreview` (SkeletonGraphic material `Hero_SkeletonGraphic_UI` + loader, tắt sẵn). Script: `shop_skin_spine_preview_setup.cs`.
- **Art phải tự căn** vị trí `SpinePreview` và `previewScale`. Nếu gán tạm SkeletonDataAsset để căn thì **phải xoá lại**, nếu không skeleton bị gắn cứng vào scene.

### 1.5 Pet → Addressable: user quyết **để sau**
- Đo được: atlas Spine mỗi pet 512px ASTC (~0.04MB). Cả 6 pet kể cả VFX + icon khoảng **4.6MB**, nặng nhất Phoenix 2.1MB (VFX).
- `PetDatabase.asset` chưa Addressable. `ShopPetCardView` đã phát Spine idle từ `visualPrefab`.
- **Khi làm** (lúc có khoảng 15 pet trở lên hoặc VFX/atlas lớn): mỗi pet một prefab Addressable gồm Spine + VFX (dời các field VFX khỏi `PetDataSO`, copy giá trị trước). `PetController.CreateVisual` chuyển sang load async lúc vào level. Sửa `HomePetView` và `ShopPetCardView`. Dùng `HeroSkeletonGraphicLoader` làm mẫu.

## 2. Session con

### 2.1 [Trail phượng hoàng] — VFX pet Phoenix/Dragon
Chi tiết trong memory `phoenix-ember-trail`.
- **`Phoenix_Trail.prefab`** dựng lại thành ribbon lửa + flames + embers + sparks phát từ bone đuôi, bỏ lông. Kích thước to cho màn rộng (camera ortho 30–45). Script: `phoenix_trail_embers.cs`, render: `phoenix_trail_render.cs`.
- **`PetDataSO.trailBone` (mới):** `PetController.UpdateTrail` đặt trail tại bone này, fallback về `trailOffset`. Phoenix dùng `phoenix_body6`, Dragon dùng `dragon_body6`.
- **Aura:** script `pet_aura_phoenix_dragon.cs`, render `pet_aura_render.cs`.
  - `Phoenix_Aura`: vòng lửa elip dưới chân.
  - `Dragon_Aura`: than hồng + khói ấm màu đào + sparks.
  - `Dragon_Trail` phát từ đuôi.
- **Quyết định của user:** không làm giống Reaper (wisp quay quanh); không dùng khói tối/xám. VFX các pet khác "tạm được".
- **Đã xoá 11 file VFX pet không dùng:**
  - Prefab: `Dragon_Debuff`, `Dragon_RoarWave`.
  - Material: `M_Dragon_Debuff`, `M_Dragon_RoarWave`, `M_Phoenix_Pillar`, `M_Phoenix_Sunburst`, `M_Phoenix_Wings`, `M_Reaper_Spirit`.
  - Texture: `dragon_debuff_arrow.png`, `dragon_roarwave.png`, `phoenix_sunburst.png`.
  - Khôi phục được từ commit `4e9f491f`.

### 2.2 [VFX + đạn hero Chrono Knight]
- **Kiếm:** trong `Weapon_Sword_Chrono.asset`, scale vệt chém chính của mọi đòn lên ×1.3 (9 event; đòn A user đã tự sửa), giữ dấu lật. Offset các đòn khác giữ nguyên; lớp phụ Shafts/Flash/Smoke giữ nguyên. Script: `chrono_sword_vfx_scale13.cs`.
- **Súng ×1.3** (script `chrono_gun_vfx_scale13.cs`, render `chrono_gun_scale13_test.cs`, đọc số `chrono_gun_scale_probe.cs`):
  - Đạn: `flyArrowTransform` 1.3.
  - Nổ nòng A/B/Trap: 1.3, offset −2 → −2.51.
  - Nổ nòng Boss: 2.86; viên cuối 3.77.
  - `Gun_Hit_Chrono` 0.78; `Gun_HitBoss_Chrono` và `Gun_GroundBurst_Chrono` 3.12. Ba prefab này chỉ Chrono dùng.
  - Tụ lực Boss 1.3.
  - **Khiên Boss:** 1.8 → 2.5, offset Y → −0.52, bao trọn người, vòng sáng ngang chân.
- **Lưu ý:** lúc chạy game, `localScale` của VFX event trong WeaponDataSO ghi đè scale gốc của prefab. Muốn chỉnh khiên, tụ lực, nổ nòng thì chỉnh ở event (`Weapon_Gun_Chrono` → Attack C → `Gun_Shield_Chrono`).

## 3. Play test còn chờ
1. **Flipbook kiếm A:** xanh trên nền sáng, không cháy trắng khi chồng nhau.
2. **Chrono có cánh:**
   - Cất cánh mượt; khe hở chân–đất khoảng 1 khi bay; bóng vẫn dưới đất.
   - Dừng thì hạ chân chạm đất rồi mới idle; tới node có quái thì hạ cánh xong mới đánh.
   - Bị đánh, teleport, restart không bị kẹt lơ lửng.
   - Tiếng `Hero_Fly`; chưa có cánh thì tiếng chạy thường.
3. **Shop tab Skin:** Chrono phát idle; đổi tab, đóng/mở lại không lỗi; Home không mất hình; `previewScale` không ảnh hưởng Home.
4. **Kiếm/súng Chrono ×1.3:** vị trí khớp lưỡi kiếm và đầu nòng; khiên bao người; thử cả khi hero quay trái/phải.
5. **Pet:** trail lửa Phoenix/Dragon từ đuôi, aura vòng lửa Phoenix, aura than Dragon; không có VFX pet nào báo Missing.

## 4. Gotcha
- **Unity Editor ở nền:**
  - `eval_file` / `recompile` / `test_status` timeout 5–30s, nhưng lệnh thường vẫn chạy ngầm. Kiểm tra file trên đĩa trước khi chạy lại, và chỉ chạy lại script nào chạy nhiều lần cũng an toàn.
  - Chạy test bằng `unity command run_tests --mode EditMode --timeout 580` (mặc định 30s sẽ huỷ, `test_status` trả `no_tests`). Kết quả chi tiết ở `%USERPROFILE%/AppData/LocalLow/weup/Count and Conquer_ Hero Power/TestResults.xml`.
  - Trước `run_tests`, kiểm tra Main có dirty không (xem memory `run-tests-saves-scene`).
- **Spine:** đổi idle ↔ anim có root bay khi offset transform nhảy trong 1 frame thì phải đặt `MixDuration = 0`, nếu không thân sẽ nhảy lên rồi rơi xuống.
- **Texture VFX nền đen không có alpha:** dùng `_UseLumaAlpha` thay vì blend cộng nếu cần giữ màu trên nền sáng.

## 5. Dở dang / để sau
- Pet → Addressable (mục 1.5).
- Lỗi nhỏ để lại từ Summary 19 §4: race của `AddressableHandleCache` khi huỷ trễ; `TryBuyHeroWithCoins` trừ coin trước khi kiểm tra; giá IAP không tự cập nhật.
- Nhạc nền `bgm_1` lúc to lúc nhỏ: bản leveled vẫn chờ user (Summary 19 §5).
- Hero mới: chưa bắt đầu. Làm theo mẫu Chrono — `HeroDataSO` + locomotion (có thể dùng `flyHeight`), gear SO + `mapItemPrefab`, prefab model Addressable (`modelPrefab`) có trail/VFX riêng, `homeSkins`/`homeScale`, thẻ Shop dùng `SpinePreview` + loader, `HeroShopConfig` entry.
