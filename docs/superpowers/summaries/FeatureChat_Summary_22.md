# Feature Chat Summary 22 — Divine Simian: đòn Boss gậy = thổi phân thân vàng

Session 2026-12-08, nhánh `relic-system`. Chat trước: `FeatureChat_Summary_21.md` (Khỉ gậy/tay không, attack4, mây đang kẹt).

**Tài liệu:**
- Spec: `docs/superpowers/specs/2026-12-08-simian-clone-boss-attack-design.md`
- Plan: `docs/superpowers/plans/2026-12-08-simian-clone-boss-attack.md`

**Trạng thái:** **CHƯA commit**.

## User chốt
- Phân thân (attack 3) **chỉ dùng cho Boss khi cầm gậy**. Tay không giữ `attack4`.
- **Khỉ thật:** thổi (`anim_skin_new/attack3_thoi_gio`) rồi đánh B (`attack2`).
- **Phân thân:** 3 con vàng, scale **0.8**, xen kẽ đòn:
  - gậy A = `attack1`;
  - gậy B = `attack2`;
  - tay không C = `attack4` (skin `weapon/tay_khong`).
- **Hit:** phân thân có **hit thật**, mỗi con **1 nhát chính** (nhát gây đau muộn nhất). Tổng 6 nhát.
- **Thông số:** chỉnh bằng SO.

## Code
| File | Nội dung |
|---|---|
| `Data/SO/Entity/CloneAttackConfigSO.cs` (mới) | `CloneHitMode`, `CloneVfxMode`, `CloneAttackEntry` (weapon + ô đòn, % vị trí, appearDelay, hitMode, overrideFeel). SO: scale, animSpeed, sortingOffset, vfxMode/Scale, `tintShader` + tint/dark, fade/hold, smoke |
| `Gameplay/Hero/CloneAttackPlanner.cs` (mới, C# thuần) | `Build(config, animDuration)` → `ClonePlan` (thời điểm hiện, step + start, end, hit **bản sao** với `delay` tính từ đầu step thổi). `CountHits` |
| `Gameplay/Hero/CloneLayout.cs` (mới) | Vị trí: x nội suy Khỉ→mục tiêu, y = chân Khỉ. Hướng mặt |
| `Gameplay/Player/PlayerCloneAttackController.cs` (mới, C# thuần) | Dựng `SkeletonAnimation` vàng: skin = clothes hiện tại + skin vũ khí của entry, material `Spine/Skeleton Tint`, VfxSlot copy ma trận hero. Fade/khói, VFX theo mode. Scaled time. Huỷ theo ct + `Dispose` |
| `WeaponDataSO.cs` | `WeaponAttackStep.cloneAttack`; `AttackHitEvent.Copy()` |
| `PlayerAttackPipeline.cs` | Step có `cloneAttack` thì lên lịch hit phân thân vào `hitTasks` + gọi controller. `CountUpcomingHitEvents` cộng hit phân thân (không tính cung) |
| `PlayerController.cs` | Tạo / Dispose `PlayerCloneAttackController` ở `BindHeroModel` / `OnDestroy` |
| `PlayerSpineAnimator.cs` | `SkeletonAnimation`, `GetAnimationDuration` |
| `PlayerAppearanceController.cs` | `CurrentClothesSkinName` |
| Test | `ToolEditor/Editor/Tests/Hero/CloneAttackPlannerTests.cs` (8), `CloneLayoutTests.cs` (4) |

- Đã xoá bản demo `SimianCloneDemoWindow.cs`.

## Data
**`Data/Configs/Hero/DivineSimian/Simian_CloneAttack.asset`** (số lấy từ demo):

| Con | Đòn | % vị trí | Hiện |
|---|---|---|---|
| 1 | gậy A | 0.35 | 0.6 |
| 2 | gậy B | 0.6 | 0.75 |
| 3 | `Weapon_Unarmed_Simian` C | 0.85 | 0.9 |

- Thông số chung: VFX LastPerStep ×0.8, khói `CFXR Smoke Poof Variant` ×0.5.

**`Weapon_Staff_Simian.attackC`:**
1. `attack3_thoi_gio`: không hit, `cloneAttack` = asset trên.
2. Bản sao step B `attack2`: 3 hit, 3 VFX.

- Bản cũ backup ở scratchpad `staff_attackC_backup.json`.

**Lịch hit (skeleton thật):**
- phân thân: A @1.50, tay không @1.70, B @2.68;
- Khỉ: 1.6 / 2.3 / 3.03, nên **Khỉ kết liễu**.

## Kiểm tra
- Compile sạch. 12/12 test mới pass.
- Toàn bộ EditMode đã chạy 1 lần trước bước data (`success: true`, chưa lấy số tổng). Sau đó Main.unity bẩn nên **chưa chạy lại**, vì `run_tests` tự lưu scene.

## Play test chờ
1. Cầm gậy vào Boss:
   - Khỉ thổi;
   - 3 phân thân vàng hiện lệch nhịp, đứng trên sàn giữa Khỉ và Boss;
   - Khỉ đánh B.
2. Power Boss trừ dần qua 6 nhát, Boss giật theo nhát phân thân, chết ở nhát đập của Khỉ.
3. Quay trái / quay phải; Boss gần / xa; sàn hẹp. Con `attack4` lao có quá Boss không (chỉnh `positionFraction`).
4. Pause giữa đòn thì phân thân dừng. Thua hoặc thoát giữa đòn thì không còn phân thân sót.
5. Tay không Boss vẫn là `attack4`. Hero khác không đổi.
6. **Build:** shader tint được tham chiếu qua `tintShader` trong SO. Kiểm tra trên máy thật.

## Sửa sau Play test 1 (2026-12-08): phân thân mất VFX
- **Nguyên nhân:** `LastPerStep` chỉ giữ VFX có delay muộn nhất của mỗi step.
  - Con `attack4` giữ nhầm khói teleport @1.6, nên mất cú đấm `4.0` / `4.1`.
  - Con `attack2` chỉ còn `2.3`.
- **Sửa (data):**
  - `Simian_CloneAttack.vfxMode = All`.
  - 2 khói `CFXR Smoke Poof` của `Weapon_Unarmed_Simian.attackC` chuyển từ `vfxEvents` sang `motion.vfxEvents`, giữ nguyên delay và offset. Khỉ thật bắn motion VFX cùng frame bắt đầu step (`waitBeforeAnimation` = false) nên không đổi. Phân thân không có teleport nên không còn khói này.
  - Backup: scratchpad `unarmed_simian_backup.json`.

## Lưu ý
- `simian_build.cs` **không biết** step thổi. Chạy lại sẽ ghi đè `attackC` của gậy và VFX tay không → **đừng chạy**.
- Sorting phân thân theo layer của hero (order hero − 1 − thứ tự). Demo cho thấy ổn. Nếu che Boss thì chỉnh `sortingOffset`.
- Mây cân đẩu vân vẫn đang kẹt ở luật cung (Summary 21 §9).
