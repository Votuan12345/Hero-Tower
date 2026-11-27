# Mushroom Buddy — Guard feeling (design)

Ngày 2026-11-20, nhánh `relic-system`. Nối tiếp `summaries/FeatureChat_Summary_6.md` (khung VFX pet, Fox, Slime).

## 1. Mục đích

Talent Guardian (chặn đạn bắn lén của quái bắn xa) hiện chỉ "đúng luật" nhưng không có cảm giác: nấm đứng sau lưng hero, mũ phồng **sau** khi đạn đã trúng, đạn bay xuyên hero tới chân nấm. Mục tiêu: nhìn vào là thấy **nấm lao ra đỡ đạn cho hero** (GD: "Pet phình to phần mũ nấm ra và chặn đòn đánh từ enemy đánh xa").

Không đổi luật: vẫn chỉ chặn đòn bắn lén trong `PlayerRangeAttackState` (đánh xa trong trận thường `PlayerAttackState` giữ nguyên — GD ghi "toàn bộ đạn", để sau nếu user muốn).

## 2. Hiện trạng

- `PlayerRangeAttackState.PlayAttackersAsync`: `aim = pet.BlockPoint` (tính lúc bắt đầu bắn), mỗi đạn tới → `pet.FaceTarget` + `ShowBlock` + `PlayAnimAsync(Protect)`.
- Spine `mushroom`: `idle` 1s, `walk` 0.667s (chạm đất ~0.333 / 0.667), `protect` 0.367s (thụp 0–0.167, mũ `mushroom_hat` phồng 1.684× ở 0.367, **dừng ở tư thế phồng**), `win` 0.8s (đáp 0.2 / 0.6). Không có event.
- `Pet_MushroomBuddy.asset`: `anims.idle` trống, chưa có VFX.

## 3. Phương án đã chọn

- **A (chọn):** nấm nhảy ra đứng giữa hero và quái, phồng mũ chờ sẵn, đạn đập vào mũ. (B — đứng tại chỗ bung vòm — bỏ vì ít cảm giác "hộ vệ".)
- **Cách nối 1 (chọn):** `PlayerRangeAttackState` gọi thẳng `PetController.BeginGuard / BlockHit / EndGuard`. (Cách 2 — 3 event cho đúng 1 listener — bỏ, trừu tượng thừa.)
- Quái **hai phía**: đứng chắn phía có quái **gần nhất** (theo x); đạn phía kia vẫn nhắm mũ nấm (bay qua đầu hero, như hiện tại).

Hướng phụ thuộc: `PlayerRangeAttackState → PetController → MushroomGuardVfx / MushroomBuddyPetSO`. Không chạm UI.

## 4. Luồng

1. **BeginGuard(attackers)** — gọi trong `PlayAttackersAsync` *trước* khi quái bắn, **trả về điểm nhắm** (mũ lúc phồng) để truyền làm `aim`/`ground` cho `PlayRangeAttackAsync`:
   - phía = dấu (x quái gần nhất − x player); điểm đứng = player + (phía × `guardDistance`, 0);
   - pet bận (`_busy`), quay mặt về phía quái, **nhảy vòng** tới điểm đứng (`PetArc`, `guardHopHeight`, `guardHopDuration` ~0.25s, anim `walk`);
   - đáp: `landVfx` (bụi bào tử) → `protect` (không loop, **giữ khung cuối** = mũ phồng) + `auraVfx` bám bone `mushroom_hat` (quầng sáng) chạy tới EndGuard.
2. **BlockHit(from)** — mỗi viên đạn tới:
   - nếu còn đang nhảy → snap tới điểm đứng, phồng ngay (đạn sát/nhanh);
   - `impactVfx` tại mũ, xoay theo hướng đạn tới (tia lửa bắn ngược lại); mũ **nảy**: squash visual (`bounceScale`, `bounceDuration` ~0.12s) + lùi nhẹ `bounceKnockback`; `protectFeedback` (sfx/rung); popup **BLOCK** tại mũ.
3. **EndGuard()** — sau `WhenAll` đạn (kể cả bị huỷ, gọi trong `finally`):
   - tắt aura (StopEmitting); `idle` với `MixDuration = deflateDuration` (~0.2s) → mũ **xẹp mượt**;
   - nhảy về vị trí follow (cùng hop), hết bận → follow như thường.
4. Pet khác có `IPetSneakShotGuard` nhưng **không phải** `MushroomBuddyPetSO` (chỉ test FakeTalent): giữ hành vi cũ (BlockPoint + protect + BLOCK).

## 5. Thay đổi code

| File | Thay đổi |
|---|---|
| `Talents/MushroomBuddyPetSO.cs` | Thêm ô: `guardDistance`, `guardHopHeight`, `guardHopDuration`, `capAimOffset` (điểm nhắm so với điểm đứng, theo hướng), `hatBone = "mushroom_hat"` + `hatOffset`, `landVfx`, `auraVfx`, `impactVfx`, `bounceScale`, `bounceDuration`, `bounceKnockback`, `deflateDuration`. Class thuần **`MushroomGuardVfx`** (aura bám bone, impact, land) dùng chung controller + preview, như `SlimeSwallowVfx`. Hàm thuần **`MushroomGuardMath.GuardSide(playerX, attackerXs)`**. |
| `PetController.cs` | `BeginGuard / BlockHit / EndGuard` (+ hop dùng `PetArc`, bounce, mix xẹp). Một nơi giữ state guard. |
| `PlayerRangeAttackState.cs` | Dùng `BeginGuard` lấy aim; nhánh pet trong `OnEnemyHitAsync` → `BlockHit(source)`; `finally` → `EndGuard`. Nhánh không pet giữ nguyên. |
| `PetVfxPreviewer.cs` | Kịch bản Mushroom: quái giả ở `killOffsets` (dùng lại) bắn `previewBullet` bay thẳng vào mũ, so le. |
| Asset | `Pet_MushroomBuddy`: `anims.idle = idle`, `followOffset`/`moveAnimSpeed` chỉnh theo preview, `moveStepTimes [0.333, 0.667]`, `winStepTimes [0.2, 0.6]`, trail + step + winStep + 3 VFX guard. |
| Script | `docs/superpowers/scripts/mushroom_vfx_build.cs` dựng `Prefabs/Pet/Vfx/Mushroom_{Trail,Step,WinLand,GuardLand,GuardAura,GuardImpact}` (Particle Blend + texture Epic Toon FX, Max Particle Size 5), gán SO. |

## 6. VFX (màu nấm: xanh lá nhạt / vàng kem / chấm trắng)

- **Trail:** vài hạt bào tử vàng nhạt trôi lên, Rate over Time.
- **Step:** bụi bào tử nhỏ + 1 lá rơi.
- **GuardLand:** vòng bụi ellipse dưới chân + bào tử bung.
- **GuardAura:** quầng sáng xanh-vàng sau mũ (sorting âm) + hạt lấp lánh quanh vành mũ, loop.
- **GuardImpact:** chớp trắng + tia lửa vàng văng ngược hướng đạn + vòng sóng nhỏ trên mũ.
- **WinLand:** vòng bào tử + lá xoay + sao vàng nhỏ.

## 7. Giữ nguyên hành vi

Luật chặn, damage, popup BLOCK, thứ tự chết/thắng không đổi. Khác biệt có chủ đích: điểm đạn nhắm (mũ nấm thay vì chân nấm sau lưng), nấm rời vị trí follow trong lúc chặn.

## 8. Kiểm tra

- EditMode: `MushroomGuardMath.GuardSide` (1 quái trái/phải, 2 phía chọn gần nhất, danh sách rỗng); test Pet hiện có vẫn pass.
- Preview `PetVfxPreview`: chạy, guard 3 đạn, win — chụp montage `docs/superpowers/testing/mushroom_vfx_preview.png`.
- Play test (user): phòng có quái bắn lén 1 phía / 2 phía / quái sát; Restart giữa lúc chặn; sorting qua tầng.

## 9. Để builder tự quyết

Số liệu mặc định (khoảng cách, thời gian, màu) chỉnh theo preview; user tự tinh chỉnh tay sau.
