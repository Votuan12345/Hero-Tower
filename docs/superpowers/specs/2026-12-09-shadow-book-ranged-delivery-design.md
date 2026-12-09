# Spec — Cách ra đòn tầm xa theo step + đòn sách Shadow Prince

Ngày 2026-12-09, nhánh `relic-system`. Liên quan: `FeatureChat_Summary_25.md`, `2026-11-16-enemy-ranged-attack-style-design.md`.

## Mục đích
1. **Đòn 2 (cầu tím)** bắn như đạn thật: bay tới từng quái, **hit đúng lúc cầu chạm**, không còn hẹn giờ cứng.
2. Mỗi step bow ghi rõ **cách ra đòn** (3 kiểu như quái tầm xa) thay cho các cờ rải rác.
3. **VFX hit** của cầu nổ giữa không trung, không dùng vòm nổ mặt đất.
4. **Đòn 1 (bí ngô)** rơi vào **chân quái đầu tiên**, to và cao theo **chiều cao quái** (Boss).

## Hiện trạng
- Bow có 2 nhánh hit, chọn bằng `BowShotPlanner.ResolveUsesProjectileFlightTiming`:
  - **Theo đạn**: đạn bắn ở event Spine `arrow_release`, hit lúc tới nơi.
  - **Hẹn giờ**: hit theo `hitEvents.delay`.
  - Chọn bằng `WeaponAttackSequence.usesProjectileFlightTiming`, step ghi đè bằng `overrideProjectileFlightTiming` + `projectileFlightTiming`. Không asset nào bật cặp ghi đè này; chỉ `Weapon_Book_Shadow` và `Weapon_Cloud_Simian` đặt sequence = false.
- Anim sách `anim_tam_xa/*` **không có event** → không bắn được đạn → sách đang dùng nhánh hẹn giờ.
  - Cầu `Shadow_OrbBolt` chỉ là world VFX bay tới `nodePosition + worldOffset` (offset 0 = gốc node). 1 cầu cho cả node, hit 0.8 canh tay.
- `hitVfxPrefab` = `Shadow_OrbBurstArt`: vòm nổ vẽ cho mặt đất, đặt ở giữa thân quái trông lơ lửng.
- Bí ngô (`worldTargetVfxEvents`) rơi vào tâm node, `dropHeight` 7 cố định → Boss cao thì bí ngô hiện trong người Boss / lệch.
- `PlayerController.PlayAttackAsync` chỉ nhận `targetPositions` (tâm thân) + `nodePosition`. Không biết chân quái hay chiều cao quái.
- Quái tầm xa (`EnemyRangedAttackConfig.attackMode`): Projectile / CastProjectile / WorldTargetVFX. Hit = lúc đạn tới (`onArrived`).

## Hướng phụ thuộc
```
PlayerAttackState / BowTrapInteraction / RewardRoomInteraction
        │ (AttackTarget: center, ground, height)
        ▼
PlayerController → PlayerAttackPipeline ──► BowShotPlanner (C# thuần)
                         │                  WorldVfxTargeting (C# thuần, mới)
                         ▼
                 PlayerSpineAnimator (bắn đạn, nhả ảo)
                         ▼
                 ArrowProjectile / prefab VFX (PumpkinDropView)
```
Một chiều. Pipeline không biết `PumpkinDropView`: chỉ đặt vị trí + scale cho instance. `PumpkinDropView` tự nhân scale vụ nổ theo scale gốc.

## Thiết kế

### Bước 1 — Kiểu ra đòn theo step + cầu là đạn thật
**Data** (`WeaponDataSO.cs`):
```csharp
public enum BowStepDelivery
{
    Arrow,          // mặc định — cung thường: tên hiện ở arrow_appear, bay ở event Spine arrow_release, hit lúc tới
    CastProjectile, // đạn bắn ở releaseDelay (anim không cần event), hit lúc tới
    WorldTarget     // không bắn đạn; hit theo hitEvents.delay, hình ảnh do worldTargetVfxEvents
}
```
- **User chốt 3 giá trị** (không có `FromSequence`): step là **nơi duy nhất** quyết định kiểu ra đòn.
- `WeaponAttackStep.delivery` (mặc định `Arrow`) **thay cho** cả 3 cờ cũ:
  - `WeaponAttackSequence.usesProjectileFlightTiming`
  - `WeaponAttackStep.overrideProjectileFlightTiming`
  - `WeaponAttackStep.projectileFlightTiming`
- **Chuyển data trước khi xoá cờ** (copy giá trị serialized trước khi xoá field):
  1. Thêm `delivery`; giữ 3 cờ cũ, ẩn khỏi Inspector.
  2. Script chạy 1 lần `docs/superpowers/scripts/bow_delivery_migrate.cs`, áp cho mọi `WeaponDataSO`:
     - sequence có cờ = false → mọi step trong sequence = `WorldTarget`;
     - còn lại → `Arrow`.
     - Log danh sách asset / step đã đổi. Hiện chỉ có `Weapon_Book_Shadow` (A, B, C, Chest, Trap) và `Weapon_Cloud_Simian` (A, B, C, Trap; Chest = true).
  3. Kiểm tra log, rồi xoá 3 cờ cũ.
- **Code sửa theo:**
  - `BowShotPlannerTests`, `PlayerAttackPipelineTests`: đang dựng sequence bằng cờ cũ → chuyển sang `delivery`.
  - Script phụ dùng cờ cũ:
    - `shadow_scythe_boss_combo.cs` còn dùng (chạy lại an toàn) → sửa;
    - `shadow_build.cs`, `shadow_scythe_chest_restore.cs`, `simian_build.cs`, `chrono_*.cs` là script dựng cũ, không chạy lại → ghi chú lỗi thời ở đầu file.
- `WeaponAttackStep.releaseDelay` (`ShowIf` CastProjectile, Min 0): giây tính từ lúc anim step bắt đầu.
- Odin `ShowIf`: chỉ hiện field bow liên quan tới kiểu đang chọn.

**BowShotPlanner (thuần, có test):**
- `ResolveUsesProjectileFlightTiming(step)` = `step.delivery != WorldTarget` (bỏ tham số sequence).
- `ResolveReleaseCount(step, animEventCount)`: CastProjectile → 1; còn lại → số event như cũ.
  - Dùng trong `BuildStepPlans` và `CountStepHitSignals` → đếm hit đúng, quái chết đúng.
- `BowStepShotPlan` thêm `Delivery` + `ReleaseDelay`.

**PlayerSpineAnimator:**
- Tách khối xử lý `arrow_release` trong `OnSpineEvent` thành `HandleRelease(stepIndex)`. Event Spine vẫn gọi nó như cũ.
- Step CastProjectile: khi step bắt đầu, hẹn `releaseDelay` rồi gọi `HandleRelease`. Huỷ theo ct.
- Với CastProjectile:
  - đạn xuất phát ở `arrowLaunchPoint` (bỏ qua tư thế lên dây / idle arrow);
  - bay **thẳng tới tâm quái** (`flyToRealTarget` = true) dù step `disableAim`;
  - không hiện idle arrow.
- Arrow / WorldTarget: không đổi.

**Pipeline / tham chiếu:** không đổi luồng. Nhánh `OnArrowReleased` → `PlayBowHitAsync` đã lo hit theo thời gian bay.

**Data Shadow** (script chạy lại an toàn `docs/superpowers/scripts/shadow_orb_projectile_setup.cs`, chỉ ghi các field dưới, không đụng số user đã chỉnh):
- Prefab đạn mới `ShadowPrince/Vfx/Shadow_OrbProjectile`:
  - lấy hình `Shadow_OrbBolt` + `ArrowProjectile`, quỹ đạo thẳng, `arcHeight` 0;
  - `flySpeed` chỉnh để quãng thường bay ≈ 0.35s (thời gian bay bị kẹp tối đa 0.5s).
- Step `attack2.1` ở B, C, Chest:
  - `delivery` CastProjectile, `releaseDelay` 0.45;
  - `flyArrowPrefabOverride` = `Shadow_OrbProjectile`;
  - hit `shotMode` GroupPerEnemy (node nhiều quái → mỗi quái 1 cầu);
  - xoá world event `Shadow_OrbBolt`. Giữ `Shadow_BookCharge`.
- Step `attack1.x`, `attack2.2`: `delivery` WorldTarget (đã có từ script chuyển data).
- `Hero_ShadowPrince`: `arrowLaunchPoint` bám bone `vfx_book1` (cuốn sách). Shadow không có đòn Arrow nào nên không ảnh hưởng gì khác.

### Bước 2 — VFX hit cầu nổ giữa không trung
- Prefab mới `Shadow_OrbBurstAir` (script chạy lại an toàn `shadow_orb_burst_air_build.cs`), dựng từ texture có sẵn:
  - lõi cầu phóng to rồi tắt (`shadow_orb_burst_4x4` khung 0–1);
  - vòng sóng;
  - tia lửa;
  - khói tím `reaper_smokepuff_2x2` (style đã duyệt);
  - mỗi lớp sáng có `_Backing` tím đậm để đọc được trên map be.
- Hit `attack2.1` (B, C, Chest):
  - `hitVfxPrefab` = `Shadow_OrbBurstAir`;
  - `groundHitVfxPrefab` = `Shadow_OrbBurstArt` (vòm nổ ở chân quái, `groundHitVfxKillOnly`).
  - Play test thấy rối thì bỏ lớp đất.
- Chưa đẹp → viết brief Codex vẽ flipbook nổ tròn (`vfx-briefs/shadow_prince/BRIEF_orb_air_burst.md`).

### Bước 3 — Bí ngô rơi vào quái đầu, căn theo chiều cao
**Thông tin mục tiêu** — struct thuần mới (`Gameplay/Player/AttackTarget.cs`):
```csharp
public readonly struct AttackTarget { Vector3 Center; Vector3 Ground; float Height; }
```
- `PlayerController.PlayAttackAsync` / `PlayerAttackPipeline.PlayAsync` nhận `IReadOnlyList<AttackTarget>` thay `IReadOnlyList<Vector3>`. Pipeline tự lấy `Center` cho `BowShotPlanner` (không đổi planner).
- Nơi gọi:
  - `PlayerAttackState`: Center = `GetAttackTargetPosition()`, Ground = `transform.position`, Height = `GetDisplayHeight()`.
  - `BowTrapInteraction`: Center = Ground = vị trí bẫy, Height 0.
  - `RewardRoomInteraction` (rương): **giữ Center = `enemy.transform.position`** như hiện tại (không đổi đích tên cho mọi hero). Ground cùng điểm, Height = `GetDisplayHeight()`.

**World VFX event** (`WeaponAttackWorldVFXEvent`) thêm:
- `anchor`: `Node` (mặc định, như cũ) / `FirstTargetGround` (chân quái đầu; không có quái → node).
- `scaleByTargetHeight` + `referenceHeight` + `scaleRange`: cùng công thức với `AttackHitEvent.GetHitVfxWorldScale`. Nhân vào `localScale` của instance; Height 0 → 1.
- Logic chọn điểm + scale nằm ở class thuần `WorldVfxTargeting`, có test.

**PumpkinDropView:**
- Bí ngô là con của gốc prefab nên scale gốc tự nâng cả `dropHeight` và cỡ bí ngô: Boss cao gấp đôi → bí ngô to gấp đôi, hiện cao gấp đôi.
- Sửa: vụ nổ (spawn ngoài, không làm con) nhân thêm scale gốc: `explosionScale × transform.lossyScale`.
- **Hit không đổi:** thời gian rơi `fall` cố định, không phụ thuộc độ cao → `LandTime` giữ 1.98335, không cần chạy lại `shadow_pumpkin_hit_sync.cs`.

**Data Shadow:** world event bí ngô ở A, C, Trap → `anchor` FirstTargetGround, `scaleByTargetHeight` bật.
- `referenceHeight` = chiều cao quái thường đo trong Editor (quái thường ≈ scale 1).
- `scaleRange` khởi điểm (1, 2.2).
- Trap: Height 0 → scale 1, rơi tại bẫy như cũ.

## Giữ nguyên hành vi
- Mọi cung hiện có: sequence cờ = true → `Arrow` (mặc định) → y như cũ. Book + Khỉ mây: cờ = false → `WorldTarget` → y như cũ. User sẽ Play test lại Khỉ và các skin.
- World VFX cũ: `anchor` Node, không scale → y như cũ.
- Cung bắn rương vẫn nhắm `enemy.transform.position`.
- Khác biệt có chủ đích (chỉ Shadow):
  - cầu bắn 0.45s, hit = 0.45 + thời gian bay (≈ 0.8, đổi theo khoảng cách);
  - node nhiều quái → nhiều cầu;
  - bí ngô dời từ tâm node sang chân quái đầu.

## Kiểm tra
- **EditMode:**
  - `BowShotPlannerTests`: 3 kiểu `delivery` → đúng nhánh hit; CastProjectile releaseCount = 1 khi anim 0 event; CountStepHitSignals = 1; sửa test ghi đè cũ.
  - `WorldVfxTargetingTests`: Node / FirstTargetGround / không có quái → node; scale theo chiều cao + kẹp + Height 0 → 1.
  - `ShadowPrinceWeaponDataTests`: cập nhật (B/C/Chest step cầu = CastProjectile, có `flyArrowPrefabOverride`).
  - Chạy toàn bộ EditMode. Baseline 5 fail cũ (`TerrainBlockPlanner`×3, `TerrainWriter`×2). Chạy test có thể lưu `Main.unity` → hỏi trước nếu scene đang dirty.
- **Play test:**
  1. Sách B: tụ lực ở sách → cầu bay từ sách tới **tâm quái** → nổ tròn + quái chết đúng lúc chạm. Quay trái / phải.
  2. Node 2+ quái (nếu có): mỗi quái 1 cầu.
  3. Rương, Boss C (cầu → bí ngô).
  4. Bí ngô A: rơi đúng chân quái; Boss: bí ngô to hơn, hiện trên đầu Boss; quái chết lúc chạm đất.
  5. Trap: bí ngô rơi tại bẫy như cũ.
  6. Không hồi quy (user test): hero cung mặc định, Chrono súng, Khỉ mây (A/B/C/Trap hẹn giờ, Chest bắn), các skin hiện có.
  7. Inspector: step chỉ còn 1 ô `delivery`, `releaseDelay` chỉ hiện khi CastProjectile.

## Thứ tự làm
Bước 1 → Play test → Bước 2 → Play test → Bước 3 → Play test. Mỗi bước báo file + checklist.
