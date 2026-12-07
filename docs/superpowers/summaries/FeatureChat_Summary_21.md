# Feature Chat Summary 21 — Hero Divine Simian (Khỉ): gậy + tay không, VFX theo demo 2D, idle phụ xoay gậy

Session 2026-12-07, nhánh `relic-system`. Chat trước: `FeatureChat_Summary_20.md` (Chrono, Shop Skin Spine, pet VFX). Nguyên tắc: `C:\Users\VoTuan\.claude\principles\code-architecture-principles.md`.

- **CHƯA commit** (user tự commit). EditMode **1007/1012**: 5 test hỏng là baseline có sẵn (`TerrainBlockPlannerTests`×3, `TerrainWriterTests`×2), 5 test mới `IdleVariantSchedulerTests` pass.
- GDD: sheet `Hero` trong `Hero Tower/Count and Conquer_Hero Power-Weup.xlsx`, dòng Divine Simian (id `Divine_simian`, 5.99).

## 1. Asset Spine (đọc, không sửa)

- `Model_Spine/Character/Divine Simian/hero_Divine_simian.json` (4.2.43). Atlas đủ hình (attachment dùng field `name` làm tên region).
- Skin:
  - Giáp: `clothes/co_giap` (khăn, khăn choàng, rau hiện) / `clothes/khong_giap` (ẩn bằng alpha 0).
  - Vũ khí: `weapon/gay_nhu_y` (gậy) / `weapon/tay_khong`.
- Anim mới `anim_skin_new/`: `attack1` (nhảy đập), `attack2` (lùi + 2 đầu gậy), `attack3_thoi_gio` (thổi phân thân), `attack4` (đấm lửa, thân lao theo ~1180px và đứng luôn ở xa), `idle`, `idle2_xoaygay`.
  - Các anim này không dịch thân theo chiều ngang (trừ attack4). Event chỉ có `effect_attack_start/end`.
  - Không có anim `idle` tên trơn → idle lấy từ locomotion.
- `hero_co_VFX.json` = skeleton + slot VFX `000`–`004` = **demo 2D**, nguồn để đo vị trí/scale/thời điểm VFX.
- Anim kiếm cũ (`sword_attacks_*`) có trong skeleton nhưng không bật slot gậy → không dùng.

## 2. Đã dựng (script `docs/superpowers/scripts/simian_build.cs`, chạy lại = dựng lại)

| Asset | Nội dung |
|---|---|
| `Prefabs/Character/Heroes/DivineSimian/Hero_DivineSimian.prefab` | Copy `Hero_Default` (BowVfxAnchor `charge_point`, ArrowWeapon `arrow`, SmokeVFx bụi chân), skeleton Khỉ, skin đầu `clothes/khong_giap`, idle `anim_skin_new/idle`. Addressable group `Hero_Models`, address `Hero_DivineSimian` |
| `Data/Configs/Hero/DivineSimian/Hero_DivineSimian.asset` | heroId `Divine_simian`, 5.99, đã thêm vào `HeroDatabase` |
| `Weapon_Unarmed_Simian` | Copy `Weapon_Unarmed` mặc định, skin `weapon/tay_khong`. A = `unarmed_attacks_1` (3 bước), B = C = `unarmed_attacks_2` |
| `Weapon_Staff_Simian` | Sword 1/2/3 → gậy `weapon/gay_nhu_y`, không chia nấc. `equipAnimation` = `idle2_xoaygay` (nhặt gậy xoay gậy, mình tự thêm) |
| `Skin_Original_Simian` / `Skin_Armor_Simian` | `khong_giap` / `co_giap` (Skin 1/2/3 → 1 giáp) |

**Đòn gậy:**

| Ô | Anim | Hit | VFX |
|---|---|---|---|
| A | `attack1` | 0.9 (đập nặng, copy hit Sword_1 A) | `vfx_attack1` @0.833 |
| B, Boss (C) tạm, Chest | `attack2` | 0.5, 1.2 (combo, copy Chrono chest), 1.93 (đập nặng) | `vfx_attack2.1` @0.467, `vfx_attack1` @1.167, `vfx_attack2.3` @1.9 |
| Trap | trống → B | | |

- Cung 1/2/3: **chưa map** (tầm xa để sau) → dùng đồ cung mặc định, skeleton Khỉ không có hình cung (log `Skin not found` + `HeroLoadout thiếu đồ`).
- God: trống (giữ đồ đang cầm). `mapSprite` / `mapItemPrefab`: trống (item trên map giữ hình mặc định).
- Locomotion:
  - Mọi đồ: idle `anim_skin_new/idle`, move `move`.
  - Riêng khi cầm gậy (Sword): thêm idle phụ `idle2_xoaygay` mỗi 4–8 giây.
- Home: `homeSkins` co_giap + gay_nhu_y, idle `anim_skin_new/idle`, special `idle2_xoaygay`. **Chưa làm** thẻ Shop (`SpinePreview`) và `HeroShopConfig`.

## 3. VFX gậy (particle Codex)

- **Đo:** `simian_vfx_measure.cs` dựng `hero_co_VFX`, lấy khung slot tại thời điểm, quy ra `offset`/`localScale` theo `SlotVFX`.
  - Hero root nằm ở gốc Model, `SlotVFX` scale 2.857. `GetSkeletonData` đã nhân 0.01.
  - Bone VFX tween 2 frame đầu → lấy tư thế cuối (attack1 @0.9, vfx_attack1 trong attack2 @1.233). Bỏ góc xoay nhỏ (−8°/5°).

  | Prefab | offset | localScale |
  |---|---|---|
  | attack1 | (−1.935, 3.019) | 0.34 |
  | 2.1 | (−2.016, 0.577) | (0.365, 0.35) |
  | vfx_attack1 trong combo | (−2.189, 2.391) | 0.291 |
  | 2.3 | (0.392, 3.534) | 0.389 |
- **Sửa prefab Codex** (`Divine Simian/Particle Systems/*.prefab`, script `simian_vfx_local_align.cs`):
  - Renderer Mesh/View → **Billboard/Local**, giống flipbook kiếm Chrono.
  - **Max Particle Size 0.5 → 1**: VFX to (~18 unit) bị kẹp theo chiều cao màn hình.
- **Gotcha:** 5 flipbook Codex **đã lật ngang sẵn** so với frame Spine gốc (kiểm bằng so pixel). Vì vậy scale X của event để **dương**.
- **Kiểm tra:** `simian_vfx_compare.cs` render hàng game ngay trên hàng demo 2D (nền sàn + nền tối, quay phải + quay trái). Đã khớp vị trí, cỡ và chiều. Chỉ lệch 1–2 frame đầu, lúc VFX trong demo còn trượt theo gậy.
- Đếm hướng: quay phải = Model scale X âm (`PlayerMovementController.SetFacing`).

## 4. Code mới: idle phụ

- `HeroLocomotionEntry` thêm:
  - `idleVariant` (string, trống = không có).
  - `idleVariantInterval` (Vector2 min–max giây, mặc định 4–8).
- `Gameplay/Hero/IdleVariantScheduler.cs` (C# thuần): đếm thời gian đứng idle liên tục; rời idle thì đếm lại. Test: `ToolEditor/Editor/Tests/Hero/IdleVariantSchedulerTests.cs`.
- `PlayerSpineAnimator`:
  - `SetLocomotion` xoá idle phụ.
  - `RefreshLocomotion` cấu hình lại theo đồ (anim không có thì log 1 lần, bỏ qua).
  - `Update` mới: đang idle thường (không bay) đủ thời gian thì `SetAnimation(variant, loop false)` + `AddAnimation(idle, loop)`.
  - Theo scaled time. Hero khác không có `idleVariant` → không đổi hành vi.

## 5. Play test chờ
1. QA mở khoá + chọn Divine Simian → vào trận: idle đung đưa, khoảng 4–8s xoay gậy (chỉ khi cầm gậy); đi bộ; bụi chân.
2. Nhặt giáp: hiện khăn đỏ. Nhặt gậy: xoay gậy (equip).
3. Đòn A (đập + vệt vàng + đá) / Chest / Boss (combo 3 nhịp + 3 VFX): VFX khớp gậy, quay trái/phải, quái chết đúng nhịp cuối.
4. Tay không: 2 đòn unarmed. Hurt/die/dance_win/dance_reward/unshackle.
5. Nhặt cung: không lỗi đỏ (chỉ warning), vẫn bắn được (hình chưa đúng, chờ phần tầm xa).

## 6. Để sau
- **Tầm xa (đã chốt cách 1):** `attack4` cho toàn bộ ô tầm xa.
  - Hit theo delay, không dùng `effect_attack_start` vì anim có event này 2 lần.
  - VFX `4.0` @0.167 (0.529, 1.189, 0.35) và `4.1` @0.667 (nắm đấm bay; số đo ở `simian_vfx_measure.txt`).
  - **Chờ 2D trả lời** việc thân lao 1180px rồi đứng luôn ở xa ở cuối anim.
- **Boss:** `attack3_thoi_gio` + hiệu ứng phân thân (ảnh mẫu `eff_nhan_ban.png`, `anim_nhanban.gif`). Hiện Boss tạm dùng `attack2`.
- `attack2` hiện đánh tại chỗ; nếu cần lùi/lao thật thì phải có motion nhiều mốc trong một step.
- Shop: thẻ Skin + `SpinePreview` + `HeroShopConfig`. Map item prefab / icon gậy, giáp. Mây cân đẩu vân (art).

## 7. Sửa tay json: gậy mất khi move/dance (2026-12-07)
- Gậy cầm tay vẽ chung ảnh tay ở slot `hand` (`hand3` = `hand_sword_2`). Ảnh mặc định của slot là `hand_thoi_gio` (không gậy).
- `move`, `dance_win`, `dance_reward`, `die`, `unshackle` (copy từ hero mẫu) không gán slot này nên gậy biến mất.
- Mình đã thêm `hand: hand3` @0 vào 5 anim trong `hero_Divine_simian.json` (sửa text, đã kiểm bằng Spine runtime). Bản gốc trước khi sửa backup ở scratchpad.
- **2D xuất lại file thì mất** → báo 2D thêm vào file Spine gốc, hoặc chạy lại bước chèn này.
- Không đổi ảnh mặc định của slot `hand` thành `hand3`, vì `attack3_thoi_gio` cần `hand_thoi_gio`.
- `attack1` mất gậy (chỉ còn tay bổ): idle/move đặt slot `gay_nhu_y_fr` alpha 0, `attack1` chỉ key màu `rgb` (không có alpha) nên alpha 0 bị giữ lại từ anim trước. Đã đổi timeline đó thành `rgba` alpha ff + thêm key trắng ở frame 0. `attack2` không bị (Spine tự trả alpha về setup).

## 8. Boss tay không = attack4 + motion fade (2026-12-07)

**Code:**
- `WeaponAttackMotion` (`WeaponDataSO.cs`) thêm `fade` + `fadeDuration` (chỉ hiện khi mode Teleport).
- `PlayerSpineAnimator`:
  - `PlayFadeTeleportMotionAsync`: alpha skeleton 1→0, chờ `hiddenDuration`, đặt vị trí, rồi 0→1.
  - Đòn kết thúc lúc còn ẩn: idle vào **không mix** (`IsMotionFaded`), và `ResetAttackMotion` → `FadeInAfterMotion` cho hiện dần ở chỗ gốc.
  - Tween `_motionFadeTween` bị kill ở `OnDisable` và `PlayTeleportOutAsync`.
  - Teleport không fade giữ nguyên hành vi cũ.

**Data `Weapon_Unarmed_Simian`:**
- C (Boss) = `anim_skin_new/attack4`:
  - hit 0.8 (copy hit cuối của Boss tay không mặc định);
  - VFX `4.0` @0.167 (0.529, 1.189, 0.35);
  - VFX `4.1` @0.667 đặt ngay **điểm nổ** (−5.415, 1.054, 0.352/0.349). Demo có quả cầu bay 0.667→0.8, particle thì đứng yên → 0.73–0.77 cầu hiện sẵn ở xa, từ 0.8 khớp demo;
  - khói `CFXR Smoke Poof Variant` (rot y 90, 0.5, như Sword_1): @1.45 ở chỗ xa (x = 0.43 − 11.83/2.857), @1.6 ở chỗ gốc (0.43, 0.145).
- Motion: Teleport fade, delay 1.45, fade 0.12, hidden 1 (dài hơn phần còn lại → hết đòn lúc đang ẩn).
- Chest = copy Boss cũ của hero mặc định (`unarmed_attacks_2`). Lý do: Chest trống sẽ rơi về C = attack4.

**Kiểm tra:**
- Render `simian_a4_cmp.cs` (scratchpad): game vs demo.
- EditMode 1006/1012: 5 baseline + `GridLayouterTests.Layout_GoalIsDeepest` chập chờn (chạy lại riêng 10/10 pass).

**Lưu ý:**
- Quãng lao 8.3 unit là cố định. Nếu Boss đứng gần hơn thì đấm xuyên qua Boss.
- Ô tầm xa (dùng attack4 tạm) vẫn chưa làm.

## 9. Cân đẩu vân (mây) — ĐANG THẢO LUẬN, chưa code (2026-12-07)

**User đã chốt:**
- Khỉ có 3 món tách riêng, mỗi món là một item, dùng chung được:
  - khăn đỏ = giáp 1, chỉ làm đẹp;
  - gậy = vũ khí;
  - **mây = phụ kiện 2**, chạy song song với giáp 1.
- Mây giống cánh của Chrono: chỉ bay khi di chuyển, cách đất mặc định 1 (user tự chỉnh). Lúc cưỡi mây Khỉ chạy anim `idle`. Có hiệu ứng lên mây và rời mây.
- Mây **không đổi đòn đánh**: có gậy thì đánh gậy, không có thì tay không.
- Boss (để sau): phân thân, dùng đúng đòn Boss của gậy hoặc tay không.
- **Item cung** (Cung 1/2/3) trên map → với Khỉ thành mây, vũ khí đang cầm giữ nguyên.
  - Thay quyết định cũ "attack4 cho mọi ô tầm xa".
  - attack4 hiện vẫn là Boss tay không (mục 8).
- Kiến trúc chọn **Cách 1 — ô phụ kiện chung**:
  - `AccessoryDataSO` mới: prefab mây, thông số bay, anim cưỡi, mapSprite/mapItemPrefab;
  - `HeroDataSO` thêm bảng ghép item gốc (cung) → phụ kiện;
  - `PlayerController` hỏi bảng khi nhặt: có phụ kiện thì bật phụ kiện, không đổi vũ khí;
  - locomotion bay theo phụ kiện, không theo giáp;
  - `HeroLoadout.ResolveMapSprite/Prefab` xét phụ kiện.
- Hiển thị mây **cách A**:
  - `cloud.png` (cùng thư mục Spine của Khỉ, scale ~1.5) là con của hero, nâng theo lift;
  - component View riêng nghe sự kiện lên mây / rời mây từ `PlayerSpineAnimator`;
  - nhấp nhô cộng vào lift, không giành transform.
- Hiệu ứng đề xuất (user chưa duyệt chi tiết):
  1. lên mây: khói + mây phình nảy, Khỉ nhún;
  2. bay: nhấp nhô ±0.08 / 1.2s, Khỉ trễ pha + mây bẹp nhẹ;
  3. nghiêng theo hướng bay (chúi khi tăng tốc, ngả khi dừng);
  4. vệt khói mây phía sau;
  5. rời mây: Khỉ nhảy xuống, mây bẹp rồi tan khói.

**CHỖ KẸT (user nói "không ổn lắm", sẽ thảo luận ở chat sau):** cung không chỉ là hình, nhiều luật chơi kiểm `CurrentWeapon == WeaponType.Bow`:
1. `BowTrapInteraction.TryBuildBowTrapApproach`: cầm cung (hoặc pet bắn bẫy) thì bắn bẫy từ xa, không bị trừ.
2. `GodGuidesPathfinder` (dòng ~195, ~288): cầm cung thì bỏ qua bẫy khi tính đường gợi ý.
3. `PlayerAttackState.IsRangedLose`: luật quái đánh xa khi cầm cung.
4. `PlayerController.TryGetBowShootDistance`: đứng xa bắn (trừ Boss).
5. `WeaponReceivedEvent` → `RelicManager.HandleWeaponReceived` (Relic nâng vũ khí).

Hai hướng đã nêu:
- **(a) Mây giữ năng lực tầm xa như cung** (bay qua hoặc thổi bẫy, đường gợi ý, luật quái xa, Relic), đòn vẫn cận chiến.
- **(b) Mây chỉ làm đẹp:** Khỉ thiệt ở level có cung + bẫy.

User chưa chọn, có thể cần hướng khác (vd. đổi item nguồn của mây).

**Lưu ý:**
- User đã **tự phóng to VFX tay không** trong `Weapon_Unarmed_Simian`.
- `simian_build.cs` hiện **ghi đè** `attackC` (attack4) và `attackChest` của tay không → **đừng chạy lại** trước khi sửa script để không đụng VFX tay không (hoặc đọc giá trị hiện tại của user trước).
