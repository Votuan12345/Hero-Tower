# Spec — Hero skin Chrono Knight (bước 1: logic)

Ngày 2026-12-01, nhánh `relic-system`. Nguồn: sheet `Hero` trong `Hero Tower/Count and Conquer_Hero Power-Weup.xlsx`, Spine `Model_Spine/Character/Chrono Knight`. Khung hero: `FeatureChat_Summary_5.md` §3.

## Mục đích

Chrono Knight (ID `Chrono_knight`) chơi được trọn trận: kiếm dùng anim kiếm hiện có, vũ khí tầm xa là **súng** (3 anim `ban_sung`, bỏ anim cung), mặc giáp thì **mọc cánh + bay khi di chuyển**, tới mục tiêu thì hạ xuống đánh như thường. VFX Spine (`Chrono Knight/Vfx`) để bước sau.

## Hiện trạng (đã đọc)

- Spine Chrono: skin `clothes/skin_giap`, `clothes/skin_swing`, `weapon/gun`, `weapon/sword_kiem`, `weapon/unarmed`. Không có nấc 1/2/3.
- Anim riêng: `anim_vk_moi/ban_sung1..3`, `anim_vk_moi/fly` (body nâng ~190 trong anim), `anim_vk_moi/xoe_canh` (xoè cánh, kết thúc ở thế bay).
- Event bắn súng tên `stard_gun`; code bắn tầm xa chỉ nghe `arrow_release` (`PlayerSpineAnimator.cs:629`). → **súng sẽ không ra đạn nếu không xử lý**.
- `ban_sung3` có thêm `eff_tu_luc` (gồng lực), `eff_vong_bao_ve`.
- Khung hero hỗ trợ sẵn bằng data: `HeroLocomotionTable` (move theo áo/vũ khí), `equipAnimation`, `attackA/B/C/Chest`, `hasFinalShot`, `arrowLaunchPoint` trên `PlayerSpineAnimator`.

## Hướng phụ thuộc

Không đổi: `PlayerController → PlayerSpineAnimator`; data (`HeroDataSO`, `WeaponDataSO`, `SkinDataSO`) chỉ đọc. Không UI.

## Thiết kế

**Code (1 thay đổi nhỏ):** `PlayerSpineAnimator.releaseEventName` (mặc định `arrow_release`) ghi đè event thả đạn theo prefab hero; prefab Chrono đặt `stard_gun`. Dùng cho bắn, đếm số phát (`PlayerAttackPipeline.CountArrowReleases`) và liên thanh.

**Data (không code):**

1. Prefab `Prefabs/Character/Heroes/Hero_ChronoKnight.prefab` (nhân bản `Hero_Default`), SkeletonData Chrono, `arrowLaunchPoint` = BoneFollower ở nòng súng; Addressable group `Hero_Models`.
2. `Data/Configs/Hero/ChronoKnight/`:
   - 7 `WeaponDataSO`: tay không (`weapon/unarmed`), kiếm 1–3 (cùng `weapon/sword_kiem`, anim kiếm như mặc định), súng 1–3 (cùng `weapon/gun`, `weaponType = Bow`).
   - Súng: A = `ban_sung1` (đánh thường + bẫy: B để trống → rơi về A), C = `ban_sung3` (Boss). `ban_sung2` chưa dùng. Chest rơi về C theo luật cũ.
   - 4 `SkinDataSO`: Normal = `clothes/skin_giap`, giáp 1–3 = `clothes/skin_swing` (có cánh), `equipAnimation` giáp = `anim_vk_moi/xoe_canh`.
   - God: để trống (giữ đồ, chỉ VFX God) cho tới khi có art.
   - `locomotion`: `clothes = Armor` → move `anim_vk_moi/fly`, idle `idle`.
3. `Hero_ChronoKnight.asset` (heroId `Chrono_knight`, priceLabel `3.99`) + thêm vào `HeroDatabase.asset`.
4. Hạ cánh: mix Spine `fly → *` 0.3s trong `hero_Chrono_knight_SkeletonData.asset` (mặc định 0.2s) để thấy hạ xuống chứ không giật.

## Giữ nguyên hành vi

Hero mặc định và Hero_Test không đổi. Luật đánh, chỉ số, item trên map không đổi (chỉ đổi hình nếu có `mapSprite`).

## Kiểm tra

- EditMode test: event phụ (`stard_gun`) kích hoạt thả đạn giống `arrow_release` (nếu chọn phương án code).
- Play test: QA mở Chrono → vào trận; kiếm 1/2/3; súng đánh thường / Boss / thùng nổ; nhặt giáp → xoè cánh → bay khi đi, hạ xuống khi tới; rương; God; revive; win; về Home.

## Đã chốt (user 2026-12-01)

1. Boss = `ban_sung3`; thường + bẫy = `ban_sung1` (1 phát).
2. Có giáp (cánh) = `skin_swing`.
3. Giữ event `stard_gun`, ghi đè tên event theo hero.

## Cập nhật 2026-12-02

Đòn B dùng cho cả đánh thường (luân phiên A/B) lẫn bắn bẫy → thêm đòn Trap riêng (`attackTrap`, trống → B → A). Chrono: A = `ban_sung1`, B = `ban_sung2`, Trap = copy A, C = `ban_sung3`.
