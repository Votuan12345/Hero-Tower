# Feature Chat Summary 4 — Hero Tower

Session 2026-11-17 → 18, nhánh `relic-system`. Nối tiếp `FeatureChat_Summary_3.md`. **Đọc file này trước khi tiếp tục chat feature.**

Nguyên tắc: `C:\Users\VoTuan\.claude\principles\code-architecture-principles.md`. User tự commit, mình không `git add` / `commit`.

## 0. Trạng thái cuối chat

| Phần | Code | Test | Play test | Commit |
|---|---|---|---|---|
| Pet (8 talent, save, chọn pet, QA) | xong | EditMode OK | **OK** (user, 2026-11-18) | user tự commit |
| Pet Feeling (event `hit`, popup, feedback) | xong | EditMode 811/816 | **chưa** | chưa |
| Popup Boss to 2.2× + offset quái (relic + pet) | xong | compile OK | **chưa** | chưa |

5 test fail EditMode là GraphToMap, có sẵn từ trước, không liên quan.

Tài liệu:
- Pet: spec `specs/2026-11-17-pet-system-design.md`, plan `plans/2026-11-17-pet-system.md`
- Feeling: spec `specs/2026-11-18-pet-feeling-design.md`, plan `plans/2026-11-18-pet-feeling.md`

## 1. Pet — kiến trúc (phương án A, user chọn)

```
UI (PetSelectPopup, PetItemView, nút PET ở HomePanel, QaPanel) → DataManager, PetDatabaseSO
GameManager → PlayerController.Pet (PetController) → PetRun (C# thuần) → PetTalent (C# thuần)
LevelIntroFlow / interactions / states / BoosterManager → player.Pet (hook)
```

- **Data:**
  - `PetCollectionRecord` (trong `PlayerData`, field `petCollection`): danh sách id đã sở hữu + id đang trang bị;
  - `DataManager.UnlockPet` / `EquipPet` / `UnequipPet` / `ResetPetsDebug` lưu ngay và phát `PetCollectionChangedEvent`.
- **Config:**
  - `PetDataSO` (abstract): id, tên, rank, mô tả talent, giá (chỉ hiển thị), `visualPrefab`, `PetAnimNames`, 4 ô feedback;
  - 8 SO trong `Gameplay/Pet/Talents/`; `PetDatabaseSO`;
  - asset trong `Data/Configs/Pet/`. Id 7 / 8 tạm là `Ice_scorpion` / `Lucky_cat`.
- **Logic:**
  - hook là interface nhỏ trong `Gameplay/Pet/PetInterfaces.cs`;
  - `PetRun` chặn mọi hook khi `talentsEnabled = false`;
  - `PetBusyTracker`, `PetSafeRun`, `PetHitGate` lo anim bị ngắt, talent ném lỗi, hiệu ứng chạy đúng 1 lần.
- **View:** `PetController` (object `Pet` ở root `Main.unity`, không làm con Player):
  - đi theo player, chạy anim theo `PetAnimNames` (thiếu thì log 1 lần);
  - bắn đạn bằng `EnemyRangedAttack` đặt trên `visualPrefab` (animator null);
  - giữ pool popup riêng cho quái / BLOCK.
- **Cổng tutorial (user chốt):**
  - level có **bất kỳ** tutorial nào chờ chạy thì tắt mọi talent, pet vẫn đi theo;
  - `LevelTutorialGate.HasAnyPending`: các tutorial manager thêm `HasPendingTutorialForLevel`, `GameManager` thêm ref `ambushTutorialManager`.

## 2. Luật 8 talent (user chốt)

| Pet | Luật |
|---|---|
| Knight_slime | +1 mỗi quái player giết (combat, Divine Sword, Last Resort, phản đòn rương); có trong power dự đoán; cộng sau modifier Relic |
| Red_Phoenix | Miễn chết do quái / bẫy 1 lần mỗi lượt (cả màn multi-phase); không popup Lose / ads / `lose_index` / `revive_count`; power như hồi sinh thường; hết giờ không cứu |
| Frost_fox | +10 power khi vào trận, chỉ phase đầu |
| Mini_Reaper | Diệt 3 quái gần nhất theo khoảng cách thẳng (bỏ Boss, Bomber, quái rương), mỗi phase; tính kill thường cho Relic |
| Mushroom_buddy | Chặn đạn bắn trộm của `Range_enemy`; không đổi đạn khi thua combat với quái Ranged |
| Dominance_dragon | Phá mọi thùng nổ (không đụng power player), mọi quái −5 (min 1) kể cả Boss, mỗi phase |
| Pet 7 | Bắn mọi loại bẫy, ưu tiên hơn cung |
| Pet 8 | Quái rương không trừ power, vẫn nhận đồ; cầm kiếm thì phản đòn như cũ |

## 3. Chỗ cắm vào gameplay

| Talent | File |
|---|---|
| Knight_slime | `InteractionResolver.Resolve(..., petBonusPerKill)` + `PlayerInteractionHandler` ×3, `BoosterManager` (sword), `RewardRoomInteraction` (phản đòn); anim / popup qua `PetController.PlayKillReaction(list vị trí)` |
| Mushroom | `PlayerRangeAttackState` |
| Pet 7 | `BowTrapInteraction` |
| Pet 8 | `RewardRoomInteraction.PlayRewardRoomAmbushPetGuardAsync` + `ShowPetBlocksAsync` |
| Red_Phoenix | `GameManager.HandleLevelFailed` → `PetReviveFlowAsync` → `ReviveFlow.RunPetReviveAsync` |
| Frost / Reaper / Dragon | `LevelIntroFlow.RunPetEnterTalentAsync` (cả 2 nhánh intro), `PetEnterContext.FromMap` |

## 4. Pet Feeling

- **Event spine chung `hit` (user chốt):**
  - `PetDataSO` có 4 ô `PetMomentFeedback` (Skill / Protect / Attack / Revive): `hitEvent`, `fallbackHitDelay` 0.3, SFX, rung máy, rung camera, VFX;
  - anim thiếu event / thiếu anim thì chạy sau thời gian dự phòng;
  - `PetController.PlayAnimAsync(role, ct, onHit)`: hiệu ứng chạy đúng 1 lần, kể cả khi anim bị ngắt. Huỷ token thì không chạy. Callback ném lỗi thì log, không treo Spine.
- **Popup (user chốt):**
  - player "+N" xanh lá: `PlayerDamagePopupController.ShowGain` / `PlayerController.ShowGainPopup`;
  - quái "−N" đỏ + bật `RelicDebuffVfx`;
  - "BLOCK" khi Mushroom / pet 8 chặn.
- **Talent chạy ở `hit`:**
  - Frost: +10 + popup;
  - Reaper: quái chết, hồn bay về, 1 popup tổng;
  - Dragon: thùng nổ, mỗi quái popup `before - after`;
  - pet 7 bắn ở hit (thiếu đạn thì bẫy nổ ngay lúc hit);
  - Phoenix đỡ player dậy ở hit, kèm "+N";
  - Knight: mỗi quái 1 viên sáng → 1 lần Swallow → N popup giãn `gainPopupInterval` 0.12s.
- `IceScorpionPetSO.fallbackHitDelay` đã bỏ; giá trị cũ đã chuyển sang `attackFeedback`.

## 5. Popup Boss + offset (cuối chat)

- `DamagePopupView.Play` / `PlayText` thêm `sizeMultiplier` (mặc định 1): cỡ chữ = `fontSize` gốc của prefab × hệ số, luôn tính lại từ cỡ gốc nên không phình dần trong pool.
- `RelicPowerFeedback` và `PetController` đều có `bossSizeMultiplier = 2.2`, áp khi quái là `BossEntity`.
- `enemyPopupOffset = (0, 0.5, 0)`:
  - pet: field mới;
  - relic: field trước đây khai báo mà không dùng, **nay đã áp** (user đồng ý). Popup relic cao hơn trước 0.5.

## 6. Quyết định đã ghi (rulings chính)

- **Reaper:** giết bằng `PlayDieAsync` + `OnDefeated()`; chọn quái trên toàn map, kể cả khu chưa tới được.
- **Knight:** anim gọi trực tiếp ở 3 chỗ commit kill, không nghe `EnemyDefeatedEvent` (event này cũng bắn khi quái rương biến mất mà không bị giết).
- **Phoenix:** chỉ cứu khi màn đang chơi (`IsPlaying`).
- **Pool popup của pet** đặt dưới `transform.parent` (root) để không bị tắt theo object Pet.
- **Số power dự đoán** ở ô bẫy khi có pet 7: giữ như khi cầm cung.
- **UI placeholder:**
  - popup chọn pet nhân bản từ khung `CoinShopPopup`;
  - `Prefabs/UI/Pet/PetItem.prefab` nhân bản từ `CoinPackItem`;
  - nút PET nhân bản từ nút Relic Book;
  - nút QA "Pet: All" / "Pet: Reset" đặt tạm trong grid KeyPanel của QaPanel.

## 7. Cách test pet

1. `Loading.unity` → `ManagerAds` tick `isMarketing`, để hiện nút QA. **Bỏ tick trước khi build.**
2. QA → "Pet: All". Home → nút PET → trang bị.
3. Gắn tạm spine quái vào `visualPrefab` + sửa `Anims` cho khớp tên anim của quái.
4. Test ở level đã qua tutorial (level có tutorial thì talent bị tắt).

## 8. Còn mở

1. **Play test Feeling + popup Boss / offset:**
   - popup đúng số, màu, chỗ; quái của Dragon có VFX debuff;
   - Knight 2 quái → 2 viên sáng, 2 popup lần lượt;
   - BLOCK ở Mushroom / pet 8;
   - pet 7 bắn đạn ở hit, bẫy nổ khi trúng;
   - Phoenix dậy kèm "+N";
   - Boss: popup chữ to; relic Power Sacrifice: popup cao hơn 0.5.
2. **Art:** đặt event `hit` trong `Upgrade_skill`, `Dominance`, `Roar_Atk`, `Swallow`, `Protect`, `Attack`, `Revive`; gắn SFX / VFX vào ô feedback của từng pet; spine pet thật.
3. **Minor để sau:**
   - KillReaction dùng destroy token, popup có thể lọt sang lượt mới sau Restart;
   - VFX debuff dùng chung preset `RelicDebuffVfx` với Relic;
   - token đã huỷ vẫn `SetAnimation` 1 frame;
   - YAML `Pet_IceScorpion.asset` còn field cũ;
   - Pet bị tắt giữa anim thì chỉ còn chờ được nhờ token;
   - thiếu anim Protect thì pet trượt khỏi chỗ chắn;
   - chưa có test `InteractionResolver` với bonus pet.
4. **Đợt sau:** mua pet (coin / IAP, sheet "Shop Pet"), analytics pet, đưa pet vào PowerBalancer.
5. **Lộ trình (user chốt):** Shop Coin (xong) → Pet (gần xong, chờ art) → Hero skin.

## 9. Mẹo Unity CLI (bổ sung)

- `eval_file` không nhận `using`, phải ghi tên đầy đủ. Hàm local generic có constraint không compile được, nên truyền `System.Type`.
- `eval_file` / `recompile` báo "Main thread operation timed out" khi Editor chạy nền. Lệnh thường **vẫn chạy**: kiểm file / diff trước khi chạy lại, hoặc nhờ user focus cửa sổ Unity.
- Trước khi compile nên `clear_console` để không đọc nhầm lỗi cũ. Kiểm trạng thái compile bằng `console_status` (`compilationFailed`, `compiling`).
- `run_tests --mode EditMode --filter "HeroTower.Tests.Pet" --result-only` trả JSON có `Summary`.
