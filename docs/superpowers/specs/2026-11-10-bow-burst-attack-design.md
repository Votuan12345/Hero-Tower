# Đòn cung bắn liên thanh (bow_attacks_3) — design

Ngày: 2026-11-10 · Nhánh: `relic-system` · Trạng thái: chờ user duyệt

## Mục đích
Anim Spine mới của `bow_attacks_3` là bắn liên thanh + 1 phát cực mạnh cuối, không còn là "mưa tên". Đòn phải trông có lực, đã tay:
mỗi mũi tên bay thẳng vào địch, **mỗi mũi trúng = 1 hit**, **mũi cuối to/xịn, trúng là kết liễu**.

## Hiện trạng
- `bow_attacks_3` (hero.json đã sửa 2026-11-10): `arrow_release` 0.933 / 1.1 / 1.267 / 1.4, lắp tên 1.733, **phát cuối 2.2** (1 event).
- Mỗi `arrow_release` → `FireArrowVolleyAsync` bắn `plan.Shots`; với step dùng projectile timing, mỗi mũi `TriggersHit` gọi `PlayBowHitAsync` (đã đúng "mỗi mũi trúng = 1 hit").
- Sai: `CountUpcomingAttackHitEvents` đếm **theo hitEvent trong data**, không theo số lần bắn → hit kết liễu không rơi vào mũi cuối. Cả step chỉ dùng **1** hitEvent (`FindStepHitEvent`) → mũi cuối không khác mũi thường.
- Data attackA/attackC đang cấu hình mưa tên: aim cố định 55°, hit theo delay, world rain VFX, motion Stop 0.65, VFX hẹn giờ.

## Mục tiêu / Không làm / Không được xảy ra
- Mục tiêu: 4 lần bắn × 2–3 mũi so le + 1 mũi cuối to; hit kết liễu = mũi cuối; VFX bắn đi theo event Spine.
- Không làm (đợt này): `bow_attacks_1` (nhảy lên bắn, chữ che, bắn trap) — làm sau; `WeaponVFXTester` preview loạt bắn; refactor PlayerController (bước 4 của chat refactor).
- Không được: hit kết liễu rơi sai mũi khi animator thêm/bớt event; thêm hit stop cho từng mũi (anim đã tự có nhịp khựng).

## Các phương án
- **A (đã chọn)** — cấu hình "mũi cuối" trên step + đếm hit theo số `arrow_release` trong anim. Robust khi export lại; logic ở C# thuần test được. Sửa ~5 file.
- B — liệt kê 13 hitEvent theo thứ tự. Ít code nhưng gõ tay ×3 vũ khí, export lại là lệch đếm.
- C — 1 hit mỗi lần bắn, mũi phụ chỉ để nhìn. Đơn giản nhưng trái ý "mỗi mũi = 1 hit".

## Hướng phụ thuộc (không đổi)
`PlayerController → PlayerSpineAnimator`, `PlayerController → BowShotPlanner`, `PlayerController → PlayerWeaponVFXController`, tất cả → `WeaponDataSO` (Config). Không có mũi tên nào tới UI.

## Thiết kế
1. **Data (`WeaponAttackStep`, thêm nhóm "Bow — Final Shot")**
   - `bool hasFinalShot`
   - `AttackHitEvent finalShotHit` — feel, death launch, `hitVfxPrefab`, `hitSfxOverride`, shotMode (thường Single).
   - `ArrowProjectile finalShotArrowPrefab` — mũi tên to; trống = dùng prefab của step.
   - `List<WeaponAttackVFXEvent> releaseVfxEvents` — bật **mỗi lần** `arrow_release` (trừ mũi cuối), `delay` tính từ lúc thả.
   - `List<WeaponAttackVFXEvent> finalReleaseVfxEvents` — bật ở lần thả cuối.
   - Mũi thường vẫn dùng `hitEvents[0]` như hiện tại (ConvergingVolley, `multiShotCount` 2–3, lateral spacing, duration spread = "so le").
2. **Đếm lần bắn từ Spine** — `PlayerSpineAnimator.CountAnimationEvents(animName, "arrow_release")` đọc `SkeletonData` (không chạy anim).
3. **`BowShotPlanner` (C# thuần)**
   - `BowStepShotPlan` thêm `ReleaseCount`, `FinalHitEvent`, `FinalShots`, `FinalFlyArrowPrefab`; `IsFinalRelease(index)` = `hasFinalShot && index == ReleaseCount - 1`.
   - `CountStepHitSignals(step, releaseCount)`: step projectile timing → `(release thường × CountHitSignals(hitEvents[0])) + CountHitSignals(finalShotHit)`; step hit-theo-delay → giữ cách đếm cũ (theo hitEvents). Không có final → `releaseCount × CountHitSignals(hit)` (bow_attacks_1: 1 release → không đổi).
4. **`PlayerSpineAnimator.OnSpineEvent`** đếm `releaseIndex` trong step; lần cuối dùng `FinalShots` / `FinalFlyArrowPrefab`, báo `onArrowReleased(stepIndex, isFinal, duration)`; mỗi lần thả báo thêm `onRelease(step, isFinal)` để bật VFX bắn.
5. **`PlayerController`** — `OnArrowReleased` chọn `plan.FinalHitEvent` khi `isFinal`; `CountUpcomingAttackHitEvents` dùng `BowShotPlanner.CountStepHitSignals` + số release từ animator; VFX bắn gọi `_weaponVFXController.PlayReleaseVFX(step, isFinal, ct)`.
6. **`PlayerWeaponVFXController`** — spawn sẵn `releaseVfxEvents`/`finalReleaseVfxEvents` như vfxEvents; `PlayReleaseVFX` restart instance (bắn nhanh 0.17s/lần → bật lại từ đầu).
7. **Data Weapon_Bow_1/2/3, step `bow_attacks_3` (attackA + attackC)** — qua Unity CLI:
   aim theo target (`disableAim` 0), projectile timing ON, bỏ motion Stop, bỏ world rain VFX + hit hẹn giờ; `hitEvents[0]` = ConvergingVolley 3 mũi, feel không hit stop; `hasFinalShot` 1 + `finalShotHit` (feel kết liễu, death launch hiện có). Prefab mũi tên to và VFX bắn/trúng: **user chọn/gắn trong Inspector** (mình để trống hoặc tạm dùng prefab hiện có).

## Giữ nguyên hành vi
Kiếm, tay không, `bow_attacks_1`, enemy bắn cung, step mưa tên kiểu cũ (hit theo delay) chạy như trước. Khác biệt có chủ đích: đếm hit cho step cung dùng projectile timing giờ theo số lần bắn trong anim.

## Kiểm tra
- EditMode: test `BowShotPlanner` — đếm hit (có/không final, 1 release, ConvergingVolley 3), `IsFinalRelease`, step hit-theo-delay giữ cách đếm cũ. Chạy toàn bộ EditMode.
- Play test: 4 loạt × 3 mũi bay vào địch, mỗi mũi 1 hit, không hit stop; mũi cuối to, VFX riêng, địch chết đúng lúc mũi cuối trúng; boss (attackC) chưa chết ở mũi cuối bow_attacks_3 mà ở đòn sau.

## Để builder tự quyết
Tên field cụ thể, Odin `ShowIf`, tooltip ngắn; cách restart particle khi bắn liên tục.
