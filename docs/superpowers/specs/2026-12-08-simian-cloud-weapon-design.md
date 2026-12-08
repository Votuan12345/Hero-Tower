# Divine Simian — Cân đẩu vân (vũ khí tầm xa) — Thiết kế

Ngày 2026-12-08, nhánh `relic-system`. Thay hướng "phụ kiện" trong `FeatureChat_Summary_21.md` §9.

## 1. Mục đích và quyết định của user
- **Mây là vũ khí loại `Bow`.**
  - Khi Khỉ nhặt item cung 1/2/3 sẽ ra `Weapon_Cloud_Simian`.
  - Không dùng chung với gậy: nhặt mây thì mất gậy, và ngược lại.
- **Toàn bộ luật cung áp dụng nguyên**, không sửa code luật:
  - bắn bẫy từ xa;
  - đường gợi ý bỏ qua bẫy;
  - luật quái đánh xa;
  - đứng xa (`bowShootDistance`);
  - Relic nâng vũ khí;
  - **bị quái rương phục kích đánh** (user chốt: "giữ như cung").
- **Hình:**
  - Khỉ không cầm gì (skin `weapon/tay_khong`), mây `cloud.png` ở dưới chân.
  - Di chuyển thì bay, có VFX bay (giống Robot/Chrono). Đứng yên thì đáp xuống.
- **Không có anim mới từ 2D.** Ghép từ anim có sẵn, phần còn thiếu làm bằng code (motion).

| Ô | Đòn |
|---|---|
| A (trận thường) | **Đòn 1:** nhảy khỏi mây, tiếp đất, lao tới, đấm (giống tay không), nhảy về chỗ cũ |
| B (trận thường) | **Đòn 2:** cưỡi mây lao tới, đấm, xuống mây, nhảy lùi về chỗ cũ |
| Trap | **Đòn 3:** thổi (`attack3_thoi_gio`) tại chỗ đứng xa, mây nuốt bẫy, bẫy nổ |
| C (Boss) | Copy ô C của `Weapon_Unarmed_Simian` (`attack4` + teleport fade) |
| Chest | Không dùng: cung không phản đòn ở rương |

- Sau đòn 1 và 2: Khỉ **đứng đất, không có mây**. Lần di chuyển kế tiếp Khỉ nhảy lên, mây hiện ra (có khói), rồi bay.

**Coi là hỏng nếu:**
- Khỉ lao xuyên qua quái.
- Lao hụt (dừng quá xa quái).
- Nhát trúng lệch hình.
- Mây lơ lửng tách khỏi chân.
- Hero/vũ khí khác bị đổi chuyển động đòn.

## 2. Hướng phụ thuộc
```
PlayerAttackPipeline ──(target world pos)──> PlayerSpineAnimator.PlayAttackAsync / PlayBowAttackAsync
PlayerSpineAnimator ──event MountRequested(bool mounted)──> WeaponMountView (View, trong prefab mount của vũ khí)
PlayerController.ApplyWeapon ──spawn/huỷ──> mount prefab của WeaponDataSO (gắn dưới skeleton, đi theo lift + motion)
```
- **Gameplay không biết mây.** Gameplay chỉ phát sự kiện "lên/xuống vật cưỡi" và bay/đáp. View tự hiện, ẩn, phát khói và trail.

## 3. Thay đổi data / code

### 3.1 Motion mở rộng (`WeaponDataSO.cs`)
**`WeaponAttackMotionMode` thêm:**
- **`ToTarget`:** tween model tới vị trí mục tiêu (world), dừng cách mục tiêu `stopDistance` theo trục x. y giữ nguyên chỗ gốc. Thời gian **cố định** `duration`, chỉ tốc độ đổi theo khoảng cách, nên hit luôn đúng nhịp. Không có mục tiêu thì đứng yên, log 1 lần.
- **`ReturnToOrigin`:** tween về vị trí gốc của model lúc bắt đầu đòn.

**`WeaponAttackMotion` thêm:**
- **`arcHeight`:** độ cao vòng cung, cộng sin(π·t) vào y. Dùng cho Tween / ToTarget / ReturnToOrigin. 0 = đi thẳng như cũ.
- **`stopDistance`:** chỉ dùng cho ToTarget.

**`WeaponAttackStep` thêm `mount`** (`Keep` mặc định / `Dismount`):
- `Dismount` phát sự kiện xuống mây ở **đầu step**, cộng `mountDelay`.

**Truyền mục tiêu:**
- `PlayAttackAsync` / `PlayBowAttackAsync` nhận thêm `Vector3? targetWorld`.
- Pipeline truyền `targetPositions[0]`, không có thì `nodePosition`.
- Mọi lời gọi cũ không truyền thì vẫn chạy như cũ.

### 3.2 Vật cưỡi
**`WeaponDataSO` thêm `mountPrefab`** (GameObject, trống = không có).
- **`PlayerController.ApplyWeapon`:**
  - vũ khí có `mountPrefab` thì spawn làm con của skeleton (đi theo lift và motion);
  - đổi vũ khí thì huỷ;
  - mount được bind với `PlayerSpineAnimator`.

**`PlayerSpineAnimator`:**
- **Sự kiện:** `MountChanged(bool mounted)`, `AirborneChanged(bool airborne)`.
- **Trạng thái `_dismounted`:**
  - bật khi step có `Dismount`;
  - lần `TakeOff()` kế tiếp (bắt đầu di chuyển) thì tắt cờ và phát `MountChanged(true)`.

**`WeaponMountView` (MonoBehaviour trong prefab mây):**
- SpriteRenderer `cloud.png`, offset dưới chân. Sorting theo hero −1.
- Nghe 2 sự kiện trên:
  - xuống mây: khói + mây co lại rồi ẩn;
  - lên mây: khói + mây phình ra;
  - bay: bật trail;
  - đáp: tắt trail.
- **Nhấp nhô:** ±0.08 / 1.2s khi đang bay, cộng vào localPosition của chính nó.

### 3.3 Locomotion Khỉ (`Hero_DivineSimian.asset`)
- Thêm entry `weapon = Bow`:
  - idle `anim_skin_new/idle`, move `anim_skin_new/idle` (cưỡi mây đứng yên);
  - `flyHeight` 1 (user tự chỉnh);
  - âm bay giống Chrono (`Hero_Fly`).

### 3.4 `Weapon_Cloud_Simian` (mới)
- `weaponType` Bow, skin `weapon/tay_khong`, không có mũi tên (idle/fly arrow trống), `mountPrefab` = `Simian_Cloud`.
- **Mọi sequence:** `usesProjectileFlightTiming = false`, mọi step `disableAim = true`.

| Ô | Step |
|---|---|
| A | 1. `anim_skin_new/idle`: Dismount, Tween arcHeight ~1 tại chỗ, ~0.35s. 2. `unarmed_attacks_1_1_ForwardDash`: ToTarget, stop ~1.5, 0.25s, `waitForComplete`. 3. `unarmed_attacks_1_2`, `1_3`: hit, VFX copy từ `Weapon_Unarmed_Simian` A. 4. `sword_attacks_2/sword_attacks_2_1_Backdash`: ReturnToOrigin arcHeight ~1.2 |
| B | 1. `anim_skin_new/idle`: ToTarget (vẫn trên mây), stop ~1.5, 0.3s, `waitForComplete`. 2. `unarmed_attacks_2_3`: hit, VFX copy từ tay không B. 3. `Backdash`: Dismount ở đầu step, ReturnToOrigin arcHeight ~1.2 |
| Trap | 1. `anim_skin_new/attack3_thoi_gio`: hit @~0.55. `worldTargetVfxEvents` = VFX mây nuốt mục tiêu. **Không** Dismount |
| C | Copy nguyên ô C của `Weapon_Unarmed_Simian` |

- Mọi số liệu ở bảng trên là số khởi đầu. Bạn chỉnh trong asset.

**`Hero_DivineSimian.weapons`:** Cung 1/2/3 → `Weapon_Cloud_Simian`. Hiện đang trống, đang rơi về cung mặc định.

### 3.5 VFX mới
- **`Simian_CloudEngulf`:** particle từ `cloud.png`, 6–8 cụm mây phình ra quanh mục tiêu rồi tan, ~1s, shader `HeroTower/VFX`.
- **`Simian_CloudTrail`:** vệt khói mây phía sau khi bay.
- **Khói lên/xuống mây:** dùng lại `CFXR Smoke Poof Variant`.
- Bạn xem rồi chỉnh. Cần thì mình viết brief cho Codex vẽ texture riêng.

## 4. Giữ nguyên hành vi
- Mode Tween / Teleport / Stop với `arcHeight = 0`: y hệt hiện tại.
- Step không bật `mount`: không có sự kiện gì.
- Vũ khí không có `mountPrefab`: không spawn gì.
- Lời gọi `PlayAttackAsync` không truyền target: như cũ.
- Hero khác và cung mặc định: không đổi.

## 5. Kiểm tra
**EditMode (logic thuần):**
- `AttackMotionMath.ToTargetLocal(...)`: dừng cách mục tiêu, quay trái/phải, mục tiêu gần hơn `stopDistance` thì đứng yên.
- `ArcOffset(t, height)`: 0 ở đầu và cuối, đỉnh ở giữa.
- Trạng thái mount: Dismount → TakeOff → mounted lại.
- Chạy toàn bộ test. Hỏi trước, vì scene có thể đang bẩn.

**Play test:**
1. Nhặt cung: Khỉ tay không + mây, bay khi đi, đáp khi đứng, trail.
2. Đòn A / B với quái gần / xa, quay trái / phải: lao đúng, hit đúng, về chỗ cũ. Sau đòn mất mây, đi tiếp thì lên mây.
3. Bẫy bom: đứng xa, thổi, mây nuốt bẫy, bẫy nổ, không đi tới bẫy.
4. Rương phục kích: bị đánh như cung.
5. Boss: `attack4`.
6. Đổi sang gậy: mây biến mất. Nhặt lại cung: mây về.

## 6. Phương án đã cân nhắc
1. **Mở rộng motion + vật cưỡi gắn vào vũ khí (chọn).** Data-driven, dùng lại được.
2. Code riêng cho mây Khỉ: không có SO để chỉnh, trùng pipeline. Loại.
3. (Cũ) Mây là phụ kiện song song với vũ khí: vướng 5 luật cung. Loại sau khi user đổi hướng.

## 7. Mình tự quyết (bạn kiểm lại)
- Vật cưỡi là **`mountPrefab` trên vũ khí**, không phải hệ phụ kiện riêng.
- Cưỡi mây lúc bay dùng anim `idle`. Khi lên mây không có anim nhảy riêng: dùng tween cất cánh có sẵn + khói.
- Đòn 1 kết thúc bằng nhảy về chỗ cũ (user không nói rõ). Lý do: Khỉ đang đứng ở vị trí bắn xa, model phải về gốc.
- Không cho đòn 3 vào luân phiên A/B. Ô Chest để trống.
