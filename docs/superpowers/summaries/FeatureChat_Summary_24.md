# Feature Chat Summary 24 — Hero Shadow Prince (lưỡi hái + sách + tay không)

Session 2026-12-08, nhánh `relic-system`. Chat trước: `FeatureChat_Summary_23.md` (Khỉ cưỡi mây).
- Spec: `docs/superpowers/specs/2026-12-08-shadow-prince-hero-design.md`
- Plan: `docs/superpowers/plans/2026-12-08-shadow-prince-hero.md`
- Ledger: `.superpowers/sdd/2026-12-08-shadow-prince-hero/progress.md`

**Trạng thái:** CHƯA commit (user tự commit). EditMode 1047/1052: 5 fail là baseline (`TerrainBlockPlanner`×3, `TerrainWriter`×2). Play test chưa làm.

## User chốt
- GDD (bản user dán):
  - Lưỡi hái: 1 nhảy tới đập; 2 giơ cao đập → lốc xoáy chạy tới quái; 3 xoay đỡ rồi đâm (quái rương).
  - Sách: 1 bí ngô rơi nổ; 2 ném cầu tím nổ. Cả hai đều lướt tới một đoạn rồi **lướt về chỗ cũ**.
- Boss = combo dài:
  - lưỡi hái: attacks_1 → attacks_3 → attacks_2 + lốc;
  - sách: cầu → bí ngô.
- Tay không dùng anim cũ.
- VFX Codex đã chuyển particle (`Shadow Prince/Particle Systems/`). Bí ngô được phép dùng Spine.

## Code mới
| File | Nội dung |
|---|---|
| `Gameplay/Player/WorldVfxTravel.cs` (C# thuần) | `SpawnPosition`, `Evaluate` (kẹp t) |
| `Gameplay/Hero/PumpkinDropTimeline.cs` (C# thuần) | `ImpactTime(appear, timeScale, hold, fall)` |
| `Gameplay/Hero/PumpkinDropView.cs` (view) | Bí ngô Spine `vfx_xh_bingo` (×2 tốc độ) → `idle_bingo` → rơi InQuad → nổ `eff_vet_no` → tự huỷ |
| `WeaponDataSO.WeaponAttackWorldVFXEvent` | `travelFromCaster` + `travelDuration`: spawn ở hero rồi bay tới anchor. Tắt thì giữ hành vi cũ |
| `PlayerAttackPipeline` | `ScheduleWorldTargetVFX(..., caster)` + `TravelAsync` (huỷ instance khi ct cancel) |

Tests: `WorldVfxTravelTests`, `PumpkinDropTimelineTests`, `ShadowPrinceWeaponDataTests` (hit sách = 1 tín hiệu).

## Data (script `docs/superpowers/scripts/shadow_build.cs`, chạy lại = dựng lại, ghi đè data đòn)
- **Prefab:** `Prefabs/Character/Heroes/ShadowPrince/Hero_ShadowPrince.prefab` (Addressable `Hero_ShadowPrince`).
- **VFX tạm** trong `ShadowPrince/Vfx/`: `Shadow_PumpkinDrop`, `Shadow_Orb` + `Shadow_OrbBoom` (copy Epic Toon FX Shadow, đã bỏ script/collider/light).
- **Config `Data/Configs/Hero/ShadowPrince/`:**
  - Hero `Shadow_prince` 4.99 (đã thêm vào `HeroDatabase`).
  - `HeroShopConfig`: IAP, `productId` trống = chưa bán, fallback $4.99.
- **Lưỡi hái `Weapon_Scythe_Shadow`** (Sword 1/2/3):
  - A = `attacks_1`, hit 1.0.
  - B = Trap = `attacks_2`, lốc (particle `vfx_attack2`) spawn 0.85, bay 0.4, y 2.4, scale 0.7 → hit 1.25.
  - Chest = `attacks_3`, vòng `vfx_attack3` @0.067 ở SlotVFX (0, 2.1), scale 0.35 → hit 1.3.
  - C = 3 step như trên, hit cuối là hit Boss của Sword_1.
- **Sách `Weapon_Book_Shadow`** (Bow 1/2/3): mọi sequence `usesProjectileFlightTiming=false`, mọi step `disableAim`.
  - Bí ngô = `attack1.1` (Tween x −2, 0.2s; bí ngô @0.4; hit 0.4 + 1.533) + `attack1.2` (ReturnToOrigin 0.25).
  - Cầu = `attack2.1` (lướt; cầu bay @0.45, 0.35s, y 1; hit 0.8 + nổ) + `attack2.2` (lướt về).
  - A = Trap = bí ngô; B = Chest = cầu; C = cầu + bí ngô.
- **Locomotion:** mặc định `idle`/`move`; cầm sách thì idle `anim_tam_xa/idle_co_sach` (linh hồn slot `001` có sẵn trong skeleton).
- **Giáp:** `khong_ao_choang` / `co_ao_choang`. mapSprite lấy từ `Sprites/Weapon/Shadow/`.
- **Probe slot:** lưỡi hái hiện đủ trong mọi anim nền; sách `book2` luôn hiện. Không cần sửa json.

## Brief texture cho ChatGPT (`docs/superpowers/vfx-briefs/shadow_prince/`)
- `BRIEF_purple_orb.md`: core, wisps, burst 4×4.
- `BRIEF_scythe_jump_trail.md`: streak, wisp 2×2, glint.
- Ảnh lưu vào `Assets/_Game/Texture/VFX/Hero/ShadowPrince/`, rồi dựng particle và thay `Shadow_Orb` / `Shadow_OrbBoom`.

## Lưu ý / minor để sau
- Hit delay ở các đòn có travel phải chỉnh tay = `delay` + `travelDuration` (tooltip ghi "tự canh" là sai, M1).
- Đổi `appearTimeScale` / `hold` / `fall` trên prefab bí ngô thì phải chạy lại script hoặc sửa hit delay bí ngô (M2).
- Huỷ đòn giữa chừng thì bí ngô vẫn rơi nổ, chỉ ảnh hưởng hình (M3). Cầu bay chưa xoay theo hướng bay (M4).
- Scale / offset VFX và quãng lướt −2 là số khởi điểm, chưa đo. Chỉnh khi Play test.

## Play test checklist
1. Mở khoá + chọn Shadow Prince:
   - idle;
   - đi;
   - nhặt giáp → áo choàng.
2. **Lưỡi hái:**
   - A nhảy đập;
   - B / Trap: lốc chạy từ hero tới quái, quái chết lúc lốc tới;
   - Chest: vòng xoay + đâm;
   - Boss: combo 3 nhịp, Boss chết ở lốc.
   - Kiểm cả quay trái và quay phải.
3. **Sách:**
   - idle sách bay + linh hồn;
   - A: lướt tới → bí ngô hiện, rơi, nổ → lướt về (hướng lướt đúng về phía quái);
   - B: cầu tím bay, nổ;
   - Trap bắn từ xa;
   - Boss combo;
   - ambush rương.
   - Quái phải chết đúng nhịp hit, không trễ.
4. Tay không. Hurt / die / dance. Home + thẻ Shop.

## Cập nhật 2026-12-08 chiều — VFX
- **Tay không:** `Shadow Prince/Particle Systems/Unarmed/Punch Hit_Shadow`, `Punch Slash_Shadow`. Copy VFX đấm của hero gốc, hue 0.77 (tím). `Weapon_Unarmed_Shadow` thay 9 chỗ. Script `shadow_unarmed_vfx.cs`, ảnh `vfx-briefs/shadow_prince/unarmed_compare.png`. User OK.
- **Đòn A lưỡi hái (bản tạm):**
  - Đòn A của Chrono **thực tế dùng flipbook 2D `eff_sword_attacks_1`** (12 frame, 4×3). User đổi sang flipbook trong commit dec8109b, Summary 17/18 ghi Chop3/Chop4 là đã cũ.
  - Copy flipbook đó, đổi sang tím → `Particle Systems/Scythe/Shadow_ScytheSlashA` + `shadow_scythe_slash.png`.
  - Event @1.02, offset (0.2, 2.3), scale (−1.3, 1.3, 1.3). Hit dời về **1.12** (lưỡi chạm đất); A dùng HeavySlam.
  - Bước 1 của Boss: cùng VFX, hit cũng 1.12.
  - Script `shadow_scythe_a_build.cs`; ảnh `scythe_a_placeholder_ingame.png`.
  - Brief frame riêng: `BRIEF_scythe_slash_A_flipbook.md`. Ghi đè png rồi Play test.
- **Cảnh báo:** chạy lại `shadow_build.cs` sẽ ghi đè data đòn lưỡi hái (mất VFX A + hit 1.12). Phải chạy lại `shadow_scythe_a_build.cs` sau đó.

## Cập nhật 2026-12-09 — Lưỡi hái xong, fix VFX phát lại sau hit-stop
- **Data lưỡi hái do user chỉnh tay** (đừng chạy lại `shadow_build.cs` hay `shadow_scythe_a_build.cs`, sẽ ghi đè):
  - A: VFX `Shadow_ScytheSlashA` @1.02, offset (−0.57, 3.15), scale (−1.3, 1.3). Hit 1.12 HeavySlam.
  - B: 5 hit 0.9 / 1.02 / 1.1 / 1.2 / 1.25. Lốc `vfx_attack2` @0.85, worldOffset (0.8, −0.3), scale 1.3, travel 0.4.
  - Chest: user lỡ xoá → điền lại bằng `shadow_scythe_chest_restore.cs`, rồi user tự chỉnh: 5 hit 0.2 / 0.45 / 0.65 / 0.85 / 1.1; `vfx_attack3` offset (0, 1.14), scale 0.8.
  - Trap để trống → tự dùng B.
- **Boss (attackC) = A → Chest → B**, ghép bằng `docs/superpowers/scripts/shadow_scythe_boss_combo.cs` (chỉ ghi attackC; user sửa A/B/Chest thì chạy lại script này).
  - Riêng Boss: `vfx_attack3` scale 1.1; lốc `vfx_attack2` scale 1.5, worldOffset (1, −0.5).
  - Hit giữ nguyên feel của đòn gốc; chưa thêm feel nặng cho đòn kết.
- **Bug "VFX đòn A bật lại khi đánh đòn B"** (sửa cả hero lẫn quái):
  - Nguyên nhân: hit-stop gọi `SetActiveVfxPaused` → khi hết hit-stop thì `Play(true)` mọi VFX còn `activeSelf`, kể cả VFX đã chạy xong.
  - Hero cũ không bị vì prefab VFX của họ có Stop Action = Disable (hoặc `autoDisableAfter`). Prefab Codex mới và flipbook Chrono `eff_sword_attacks_1` để Stop Action = None → bị phát lại.
  - Fix ở `PlayerWeaponVFXController.SetPsVfxPaused` và `EnemyEntity.SetInstanceVfxPaused`: chỉ Pause nếu `IsAlive(true)`, chỉ Play lại nếu `isPaused`. Đã biên dịch OK, chưa Play test.
  - Từ giờ prefab VFX mới không bắt buộc đặt Stop Action = Disable.
- **Slot Spine `fx_attack2`:** anim `attacks_2` có sẵn vệt chém tím vàng (slot `fx_attack2`, bone `book`, hiện 0.43s → mờ hết 1.17s). Đây là hình art vẽ, không phải bug. Muốn bỏ thì nhờ art.
- **Bug tool (chưa sửa):** `WeaponVFXTester.GetSequence` (dòng ~586) luôn lấy `AttackVariant.A`, nên nút "Play Attack B" thực chất chạy đòn A.

## Chat sau: đòn đánh xa (Sách)
- Kiểm tra / chỉnh `Weapon_Book_Shadow` theo đúng cách đã làm với lưỡi hái:
  - A = Trap = bí ngô (`attack1.1` lướt tới + `attack1.2` lướt về);
  - B = Chest = cầu tím (`attack2.1` + `attack2.2`);
  - C = Boss.
- Render kiểm tra vị trí + scale VFX, đo hit theo nhịp thật.
- Cầu / nổ cầu (`Shadow_Orb`, `Shadow_OrbBoom`) vẫn là placeholder ETFX: chờ texture từ `BRIEF_purple_orb.md`, hoặc tận dụng `vfx_book_tu_luc1.png` / `vfx_book_tu_luc_no1.png` có sẵn trong thư mục Spine Shadow Prince.
- Bí ngô: `Shadow_PumpkinDrop`; Codex đã có `vfx_xh_bingo`, `idle_bingo`, `eff_vet_no` dạng particle.
- Hỏi user có muốn sửa nút "Play Attack B" của `WeaponVFXTester` không.
