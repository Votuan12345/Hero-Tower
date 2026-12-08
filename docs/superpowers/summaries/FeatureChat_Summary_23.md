# Feature Chat Summary 23 — Divine Simian: Cân đẩu vân (vũ khí tầm xa kiểu Bow)

Session 2026-12-08, nhánh `relic-system`. Chat trước: `FeatureChat_Summary_22.md` (phân thân vàng Boss gậy).

**Spec:** `docs/superpowers/specs/2026-12-08-simian-cloud-weapon-design.md` (Cách 1: mở rộng motion)

**Trạng thái:** **CHƯA commit**, Play test chưa làm.

## User chốt
- Cân đẩu vân là **vũ khí tầm xa** `WeaponType.Bow`: nhặt item cung 1/2/3 → Khỉ có mây. Không dùng chung với gậy.
- **Luật cung giữ nguyên hết:**
  - đứng xa (`bowShootDistance`);
  - bắn bẫy từ xa;
  - vẫn bị quái trong rương đánh (ambush);
  - Boss thì đứng sát như kiếm.
- **Hình:**
  - Khỉ tay không (`weapon/tay_khong`) + mây `cloud.png` dưới chân;
  - di chuyển = bay (flyHeight 1) + trail mây + sfx `Hero_Fly`.
- **Đòn A:** nhảy khỏi mây → lao tới mục tiêu → đấm (3 đòn tay không A) → nhảy về chỗ cũ.
- **Đòn B:** cưỡi mây lao tới → đấm (2 nhát) → nhảy khỏi mây, backdash về chỗ cũ.
- **Sau A/B:** không có mây cho tới lần di chuyển kế tiếp; khi cất cánh thì mây hiện lại.
- **Bẫy:** `attack3_thoi_gio` tại chỗ đứng kiểu cung + VFX mây nuốt bẫy (world).
- **Boss (C):** copy đòn tay không C (`attack4`). Chest không dùng.
- Bên 2D không hỗ trợ → ghép anim có sẵn + code.

## Code
| File | Nội dung |
|---|---|
| `Gameplay/Player/AttackMotionMath.cs` (mới, C# thuần) | `ToTargetX(origin, target, stop)`, `ArcOffset(t, h)` |
| `Gameplay/Player/WeaponMountState.cs` (mới, C# thuần) | `Mounted` / `Dismount()` / `OnTakeOff()` / `Reset()` (trả về có đổi không) |
| `WeaponDataSO.cs` | `mountPrefab`; step `mount` (Keep/Dismount) + `mountDelay`; motion mode mới `ToTarget` (`stopDistance`), `ReturnToOrigin`; `arcHeight` (nhảy vòng cung) |
| `PlayerSpineAnimator.cs` | Lưu `_attackTarget`; motion ToTarget/ReturnToOrigin/arc; event `MountChanged`, `AirborneChanged`; `IsMounted`; TakeOff = lên mây lại; step Dismount = xuống mây |
| `PlayerAttackPipeline.cs` | Melee truyền target cho motion; nhánh cung truyền `durationReferencePosition` |
| `Gameplay/Hero/WeaponMountView.cs` (mới, view) | Nghe animator. Hiện/ẩn mây (scale tween + khói), trail khi đang cưỡi + bay, nhấp nhô, sorting theo hero + offset |
| `PlayerController.cs` | `RefreshMount()` spawn `mountPrefab` dưới SkeletonAnimation (đổi vũ khí / đổi hero), `DestroyMount()` |

Tests mới: `AttackMotionMathTests`, `WeaponMountStateTests`.

## Data
- **Spine:** `hero_Divine_simian.json` thêm anim `anim_skin_new/cloud_ride`, copy của `idle`.
  - Lý do: `IsPlayingMove` so theo tên anim, nên anim move phải khác idle.
  - **Mất khi 2D re-export** → phải thêm lại.
- **Thư mục `Assets/_Game/Prefabs/Character/Heroes/DivineSimian/Cloud/`:**
  - `Mat_SimianCloud.mat`: `HeroTower/VFX/Particle Blend`, alpha blend, cloud.png.
  - `Simian_CloudEngulf.prefab`: burst 8+6 cục mây quanh mục tiêu, ~1.2s, sorting `VFX/50`, tự huỷ.
  - `Simian_Cloud.prefab`: root `WeaponMountView`.
    - Visual: SpriteRenderer, scale 0.8, y 0.2.
    - Trail: particle world, rateOverDistance 6; là `flyOnly`.
    - Khói lên/xuống: `CFXR Smoke Poof Variant`.
- **`Weapon_Cloud_Simian.asset`** (clone từ Unarmed): Bow, skin `weapon/tay_khong`. Mọi sequence `usesProjectileFlightTiming=false`, mọi step `disableAim`.
  - **A (5 step):**
    1. `unarmed_attacks_2_1_BackDash`: Dismount, Tween nhảy tại chỗ, arc 0.8, 0.3s.
    2. `_1_1_ForwardDash`: ToTarget 0.22s, stop 1.5.
    3. `_1_2`: copy step tay không, tắt motion.
    4. `_1_3`: copy step tay không, tắt motion.
    5. `sword_attacks_2_1_Backdash`: ReturnToOrigin, arc 1, 0.4s.
  - **B (3 step):**
    1. `_2_2_ForwardDash`: ToTarget 0.3s, còn cưỡi mây.
    2. `_2_3`: copy step tay không.
    3. Backdash: Dismount sau 0.05s, ReturnToOrigin, arc 1.
  - **Trap:** `attack3_thoi_gio`, hit 0.55s, engulf lúc 0.4s (offset y 1), whoosh lúc 0.3s.
  - **C:** copy `attack4` tay không.
- **`Hero_DivineSimian`:**
  - Bow_1/2/3 → `Weapon_Cloud_Simian`.
  - Locomotion mới: weapon=Bow, idle `anim_skin_new/idle`, move `anim_skin_new/cloud_ride`, flyHeight 1, lift 0, takeOff 0.25, sfx `Hero_Fly`.
- **Build script:** scratchpad `build_cloud.cs`. Chạy lại sẽ ghi đè weapon/prefab/locomotion Bow.

## Test
- EditMode: 1037/1042 pass.
- 5 test fail đều là GraphToMap `TerrainBlockPlanner/TerrainWriter`: test RED có sẵn từ trước, không liên quan thay đổi này.

## Play test checklist
1. Nhặt cung 1/2/3 với Khỉ:
   - có mây dưới chân;
   - đi = bay, có trail, có sfx;
   - dừng = hạ xuống.
   - Chỉnh scale/y mây ở `Simian_Cloud/Visual`.
2. **Đòn A** quái thường đứng xa:
   - nhảy khỏi mây (mây tan);
   - lao tới, đấm 3 nhát (đủ hit, quái chết đúng nhát cuối);
   - nhảy về vị trí cũ.
3. **Đòn B:** cưỡi mây lao tới, đấm, nhảy khỏi mây về chỗ cũ.
4. Sau A/B đứng yên không có mây; đi tiếp thì mây hiện lại (khói).
5. **Bẫy:** đứng xa, thổi, mây nuốt bẫy, bẫy nổ.
6. **Rương:** vẫn bị quái rương đánh (như cung).
7. **Boss:** đứng sát, đánh `attack4`.
8. **Khoảng cách dừng / độ cao nhảy:** tinh chỉnh `stopDistance` / `arcHeight` / `duration` trong weapon nếu lệch.
9. Đổi hero khác / đổi sang gậy → mây biến mất, không lỗi console.

## Sửa sau feedback (2026-12-08)
- **Lướt theo đường có sẵn:**
  - `PlayerMovementController.GetApproachPathFromStand()` trả đoạn `BowStandContext.ToAhead`: từ chỗ đứng bắn tới node mục tiêu.
  - Path được truyền `PlayerController` → `PlayerAttackPipeline.PlayAsync(approachPath)` → `PlayerSpineAnimator.PlayAttackAsync`.
  - **ToTarget:** đi theo polyline, cắt `stopDistance` cuối **theo độ dài đường**.
  - **ReturnToOrigin:** đi ngược lại đúng đoạn đó.
  - Không đứng ở điểm bắn (đi sát kiểu cận chiến) → về cách cũ: lướt thẳng theo x.
  - Hàm thuần mới: `AttackMotionMath.PathLength/TrimEnd/Evaluate` (+4 test).
- **Bay cao hơn:** locomotion Bow `flyHeight` 1 → 1.6.
- **Bug reset không tắt mây:** `ResetForNode` gán vũ khí trực tiếp, không qua `ApplyWeapon` → thêm `RefreshMount()`.
- **`WeaponMountView`:** chỉ gán sorting / localPosition khi giá trị đổi.
- Test: 1041/1046 pass. 5 fail vẫn là GraphToMap có sẵn.
- Play test thêm: lướt khi path có bậc / đổi tầng; hướng mặt **không** đổi giữa đường; replay level khi đang cầm mây.

## Đòn Boss mây + điểm dừng lướt (2026-12-08, lần 2)
- **Khoảng cận chiến thực tế** (`EntityDataSO.stopOffset`, dừng cách tâm node):
  - quái thường phần lớn 3.5;
  - boss 5.5–8;
  - mini boss 5–9.5;
  - node có nhiều con: +`clusterStep` (1) mỗi con dư.
- **Điểm dừng lướt:**
  - ToTarget dừng tại `MapNode.GetStopOffset()`, tức đúng chỗ đứng cận chiến.
  - Field `stopDistance` bỏ, thay bằng `closerBy`: áp sát thêm (world unit), mặc định 0.
  - Struct mới `Gameplay/Player/AttackApproach.cs` (Path + StopDistance), dựng ở `PlayerController.BuildAttackApproach()`.
- **Boss C của `Weapon_Cloud_Simian`:**
  1. BackDash nhảy khỏi mây (Dismount).
  2. `_1_1_ForwardDash`: ToTarget, `closerBy 1.8`.
  3. `_1_2`: đấm.
  4. Backdash vòng cung về chỗ cũ.
  5. `attack4` tay không: nhát cuối.
  - A/B: `closerBy 0`.
- **Test:**
  - 1040/1046 lần chạy đầu.
  - 5 fail GraphToMap có sẵn.
  - `GraphToMapPipelineTests.Run_NeighborsMirrorEdges` fail chập chờn: chạy riêng pass 8/8.
- **Play test:**
  - Boss: lao vào đấm 2 nhát → giật về → `attack4`, boss chết đúng nhát cuối.
  - Quái thường: A/B dừng đúng chỗ cận chiến, không lẹm vào thân quái.
