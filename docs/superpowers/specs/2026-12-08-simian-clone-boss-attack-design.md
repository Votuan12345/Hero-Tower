# Divine Simian — Đòn Boss phân thân (attack 3) — Thiết kế

Ngày 2026-12-08, nhánh `relic-system`. Bản thử: `ToolEditor/Editor/Spike/SimianCloneDemoWindow.cs` (xoá khi xong).

## 1. Mục đích
- Đòn Boss của Khỉ khi **cầm gậy**:
  1. Khỉ thổi phân thân (`anim_skin_new/attack3_thoi_gio`).
  2. Khỉ tự đánh B (`attack2`), cùng lúc 3 phân thân vàng đánh Boss.
- Tay không giữ nguyên Boss = `attack4` (Summary 21 §8).
- Thông số chỉnh bằng **ScriptableObject**, không phải sửa code.

**Không làm:**
- Phân thân cho tay không hay cho hero khác. Data cho phép làm sau, chỉ cần điền SO.
- Phân thân đứng sau lưng Boss.
- Phân thân có va chạm hay luật chơi riêng. Hit của phân thân chỉ là nhát trong cùng trận của Khỉ (§4).

**Coi là hỏng nếu:**
- Phân thân lơ lửng giữa không.
- Phân thân che mặt Boss.
- VFX rối khi camera zoom.
- Boss chết lệch nhịp so với Khỉ thật.

## 2. Hướng phụ thuộc
```
PlayerAttackState ──> PlayerController ──> PlayerAttackPipeline ──┬─> CloneAttackPlanner (C# thuần: lịch hit + lịch đòn, test được)
                                                                   └─> PlayerCloneAttackController (hình, cùng tầng PlayerWeaponVFXController)
                                                                          └─> CloneAttackPlanner, CloneLayout (C# thuần)
CloneAttackConfigSO: chỉ đọc, cả hai bên dùng chung
```
- **Hit của phân thân là hit thật** (bạn chốt 2026-12-08): mỗi con **1 nhát chính**.
- **Lịch hit do gameplay tính**: `PlayerAttackPipeline` lên lịch hit từ `CloneAttackPlanner`, không phụ thuộc phần hình.
- **Phần hình chỉ vẽ**: `PlayerCloneAttackController` dùng chung planner nên luôn khớp lịch hit. Hình lỗi hay thiếu thì luật chơi vẫn đúng.
- `PlayerAttackState` không đổi. Nó đã đếm theo số nhát, nên Boss chết ở nhát cuối cùng theo thời gian, dù đó là nhát của Khỉ hay của phân thân.

## 3. Data

**`CloneAttackConfigSO`** (mới, `Data/SO/Entity/`), 1 asset `Simian_CloneAttack`:

| Nhóm | Field |
|---|---|
| Danh sách phân thân | `List<CloneEntry>`: `attackWeapon` (WeaponDataSO), `attackVariant` (AttackVariant), `positionFraction` (% quãng Khỉ→mục tiêu), `appearDelay` (s, tính từ đầu step), `hitMode` (**MainOnly** mặc định / All / None), `overrideFeel` + `feelType` (hit feel nhẹ hơn Khỉ) |
| Chung | `scale` (0.8), `animSpeed`, `sortingOffset`, `behindTarget` |
| VFX | `vfxMode` (All / LastPerStep / None), `vfxScale` |
| Màu vàng | `tint`, `darkColor` (shader `Spine/Skeleton Tint`) |
| Xuất hiện | `fadeIn`, `hold`, `fadeOut`, `smokePrefab`, `smokeScale` |

**`WeaponAttackStep`** thêm 1 field `cloneAttack` (CloneAttackConfigSO, trống = không có phân thân). Data cũ không đổi.

**`Weapon_Staff_Simian.attackC`** thành 2 step:
1. `attack3_thoi_gio`: không có hit, `cloneAttack = Simian_CloneAttack`.
2. `attack2`: copy nguyên từ B (3 hit + 3 VFX).

Mặc định 3 phân thân, lấy số từ bản demo. **Chờ dòng "Log bộ số" của bạn**, tạm dùng số demo:

| Con | Đòn | Vị trí | Hiện |
|---|---|---|---|
| 1 | Gậy A (`attack1`) | 0.35 | 0.60 |
| 2 | Gậy B (`attack2`) | 0.60 | 0.75 |
| 3 | Tay không C (`attack4`) | 0.85 → chỉnh gần Khỉ vì đòn có cú lao | 0.90 |

## 4. Hit của phân thân

**`CloneAttackPlanner`** (C# thuần, `Gameplay/Hero/`):
- `BuildClonePlans(config, Func<string, float> animDuration)` trả về, cho mỗi con:
  - thời điểm hiện;
  - các step kèm thời điểm bắt đầu;
  - danh sách hit `(time, AttackHitEvent)`.
- Thời gian tính từ đầu step thổi, theo `animSpeed`.
- **Nhát chính:** hit gây đau (`playTargetHurt`) có thời điểm muộn nhất trong cả chuỗi đòn của con đó. Với Khỉ:
  - `attack1` → 0.9;
  - `attack2` → nhát đập 1.93;
  - `attack4` → 0.8.
- `hitMode = All` lấy mọi hit gây đau; `None` không lấy hit nào.
- `overrideFeel` thì dùng **bản sao** `AttackHitEvent` đã đổi `feelType`. Không sửa asset gốc.

**`PlayerAttackPipeline`:**
- `OnStepStartedMelee`: step có `cloneAttack` thì lên lịch các hit phân thân, đưa vào `hitTasks` giống `ScheduleAttackStepHits`. Như vậy pipeline chờ đủ hit trước khi xong.
- `CountHitEvents` cộng thêm số hit phân thân, để `CountUpcomingAttackHitEvents` đúng tổng (power Boss trừ dần qua mọi nhát).
- Thời lượng anim lấy từ `PlayerSpineAnimator`. Thêm `GetAnimationDuration(name)` nếu chưa có. Anim không có thì bỏ step đó và log 1 lần.

**Tổng nhát của gậy Boss:** Khỉ 3 + phân thân 3 = **6**. Theo số demo, nhát cuối là nhát đập của Khỉ ở ~3.0s, nên Khỉ ra đòn kết liễu.

## 5. Hiển thị
`PlayerCloneAttackController` (C# thuần, PlayerController tạo cùng chỗ với `PlayerWeaponVFXController`):

**Khi nào chạy:**
- Pipeline gọi `PlayStep(step, heroSkeleton, vfxSlot, targetPos, ct)` lúc step bắt đầu.
- Step có `cloneAttack` thì sinh phân thân theo config.

**Mỗi phân thân:**
- **Sinh ra:** `SkeletonAnimation` mới, cùng `SkeletonDataAsset` với hero.
- **Skin:** clothes hiện tại của hero + `attackWeapon.skinName`. Cần `PlayerAppearanceController` có getter tên skin clothes hiện tại.
- **Vị trí:**
  - `CloneLayout.Position(heroPos, targetPos, fraction)`: x nội suy giữa Khỉ và mục tiêu, **y = chân Khỉ**;
  - hướng mặt về mục tiêu;
  - scale = scale hero × `scale`.
- **Thứ tự vẽ:** sorting theo hero + offset; khi `behindTarget` thì vẽ sau Boss.
- **Màu vàng:** material override `Spine/Skeleton Tint`. Mỗi controller tạo 1 lần cho mỗi trang atlas và huỷ khi `Dispose`.
- **Nhịp đòn:**
  - fade alpha `Skeleton.A` + khói khi hiện;
  - chạy các step của `attackWeapon.GetAttackSequence(attackVariant)`;
  - VFX theo `vfxMode`, gắn vào VfxSlot riêng của phân thân (copy vị trí tương đối của vfxSlot hero);
  - hết đòn thì `hold`, fade out + khói, rồi huỷ.
- **Thời gian:** theo scaled time (UniTask), nên popup `timeScale 0` thì phân thân dừng theo.
- **Huỷ giữa chừng:** `ct` huỷ (thua, thoát level) thì xoá hết phân thân ngay, trong `finally`.

## 6. Giữ nguyên hành vi
- Hero và vũ khí khác: không có `cloneAttack`, không đổi gì.
- Tay không Khỉ: không đổi.
- Đếm nhát trúng: chỉ khác khi có step mang `cloneAttack`. Mọi đòn hiện có không có field này nên giữ nguyên số nhát.
- Khác biệt có chủ đích (gậy Khỉ đánh Boss):
  - dài thêm ~1.1s (cú thổi);
  - 6 nhát thay vì 3 nhát;
  - Boss giật cả theo nhát của phân thân.

## 7. Kiểm tra
- **EditMode:**
  - `CloneLayoutTests`: nội suy x, y theo chân, hướng mặt trái/phải, fraction > 1.
  - `CloneAttackPlannerTests`:
    - nhát chính = hit gây đau muộn nhất qua nhiều step;
    - các hitMode All/None;
    - `animSpeed`;
    - override feel không sửa event gốc;
    - anim thiếu thì bỏ qua.
  - `CountHitEvents` có cộng hit phân thân.
  - Chạy toàn bộ test. Baseline có 5 test hỏng sẵn, và `run_tests` lưu scene bẩn nên mình hỏi trước khi chạy.
- **Play test:**
  - gậy Boss trên 2–3 level (Boss gần/xa, sàn hẹp), quay trái và quay phải;
  - power Boss trừ dần qua 6 nhát, Boss giật theo mỗi nhát của phân thân và chết ở nhát cuối;
  - pause giữa đòn;
  - thua hoặc thoát giữa đòn thì không còn phân thân sót;
  - tay không Boss vẫn là `attack4`.
- Xoá `SimianCloneDemoWindow.cs` khi xong.

## 8. Phương án đã cân nhắc
1. **Dữ liệu phân thân gắn vào step + bộ sinh riêng (chọn).** Chỉnh bằng SO, dùng lại được cho hero khác.
2. Component riêng cho Khỉ, nhịp viết cứng: nhanh nhưng phải sửa code mỗi lần chỉnh.
3. Mỗi phân thân là một `PlayerSpineAnimator`: dính lift/pet/hit của player, dễ lỗi ngầm. Đã loại.

## 9. Mình tự quyết (bạn kiểm lại)
- Config tách thành SO riêng thay vì list nằm thẳng trong step, để chỉnh một chỗ và dùng chung được.
- Không dùng pool: Boss mỗi level chỉ 1 lần.
- Khỉ thật đánh B ngay sau khi thổi (step nối tiếp), không chồng thời gian.
