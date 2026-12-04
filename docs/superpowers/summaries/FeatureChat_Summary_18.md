# Feature Chat Summary 18 — Chrono Knight: VFX kiếm (B/Boss/rương) + VFX súng dựng lại theo 2D

Session 2026-12-02 → 04, nhánh `relic-system`. **Đọc file này trước** khi làm tiếp Chrono. Bối cảnh trước đó: `FeatureChat_Summary_17.md` (đấm + chém bổ A). Nguyên tắc: `C:\Users\VoTuan\.claude\principles\code-architecture-principles.md`. User tự commit: phần đến hết bản súng v3 đã ở commit `dec8109b`; phần còn lại **chưa commit** (xem `git status`).

## 1. Luật / quyết định user đã chốt (mới trong chat này)

- **VFX hero mới: dùng lại y VFX hero cũ, chỉ đổi material/texture/màu sang style Chrono** (như đòn A). Anim kiếm Chrono **giống hệt** hero cũ (cùng key, curve) nên offset/góc/delay/hit của hero cũ dùng nguyên.
- Vệt chém 2D (crescent): user đọc **đầu nhọn răng cưa = điểm bắt đầu** của nét chém.
- Event scale VFX để **1**; chỉnh cỡ bằng prefab, không bằng scale event.
- Súng: VFX do bên 2D cung cấp là chuẩn — phải tách đúng vai trò (nổ nòng / đạn / hit). Video demo `Downloads/.../demo_ban_sung3.mp4` là mẫu cảm giác (nhân vật khác).
- Pool: chỉ dùng cho thứ spawn lặp nhiều nơi; **reset vị trí/xoay/scale cả khi lấy ra và khi trả về**; làm kỹ, có test.

## 2. Kiếm — xong, user "tạm ổn"

| Đòn | VFX |
|---|---|
| A `sword_attacks_1` | (Summary 17) `Chop3_Slash_Chrono` + `Chop4_Ground_Chrono`, HeavySlam |
| B `2_3` + `sword_attacks_3` | `Sword/SwordSlashB_Chrono` = `Sword Slash B - DarkBlue Variant` + material `M_Chop4_Slash` + 5 lớp phụ đổi màu Chrono; offset/rot/delay/hit copy từ `Weapon_Sword_1` (hit 0.2 / 0.367) |
| Boss `attackC` + rương `attackChest` | Slash B → `SwordSlashB_Chrono`; Slash A (`2_5`) → `Chop3_Slash_Chrono`; Crater → `Chop4_Ground_Chrono` @(-2.2,0) scale 1; Shafts/Flash bản Blue → DarkBlue (như đòn A) |

Script: `chrono_swordB2_build.cs`, `chrono_swordCChest_build.cs`. Bản thử vệt 2D `Sword/SlashB_Chrono`, `Sword/ChopB_Chrono` **không còn dùng** (rác).

## 3. Súng — dựng lại theo đúng 2D (bản hiện hành)

| Đòn | Nổ nòng (release VFX, gắn `GunMuzzle/Tip`) | Đạn | Trúng |
|---|---|---|---|
| A/B/Trap `ban_sung1/2` | `Gun/Gun_MuzzleShot_Chrono` = `eff_attack1` bỏ Traveling streak/orb | `Chrono_Bullet` (Traveling orb + streak) | `Gun/Gun_Hit_Chrono` = `vet_no`, **không** scale theo quái |
| Boss `ban_sung3` | `Gun/Gun_Muzzle_Chrono` (tia sao), viên cuối scale lớn hơn | `Chrono_Bullet_Bolt` (Gun_Bolt), viên cuối `Chrono_Bullet_Final` | `Gun/Gun_HitBoss_Chrono` (chớp sao ở thân, scale theo chiều cao) + **mỗi viên** `Gun/Gun_GroundBurst_Chrono` ở **chân** boss |
| Boss event `eff_tu_luc` @0.367 | `Gun/Gun_Charge_Chrono` (xoáy hàng 2) quanh hero | | |
| Boss event `eff_vong_bao_ve` @0.567 | `Gun/Gun_Shield_Chrono` (vòm hàng 4) bao hero, đáy ở chân | | |

- Hàng 3 sheet Boss (nổ mặt đất có vòng sáng) cắt từ `Vfx/eff_ban_sung3.png` → flipbook `Textures/Gun_GroundBurst_7f.png` + material `Gun_GroundBurst_7f_Add`.
- Đòn A/B/Trap 1 viên mỗi lần nhả (`Single`), không loạt 3 mũi; aim giữ nguyên. Boss: 2 viên thường + `hasFinalShot`.
- User đã tự chỉnh vị trí/thời gian nổ nòng và cỡ VFX sau cùng ("tạm ổn") — số trong data/prefab là của user, đừng ghi đè bằng script cũ.
- Script dựng: `chrono_gun_rebuild.cs` (+ `_size`, `_test`). **Không chạy lại** các script súng cũ (`chrono_gun_vfx_*`, `chrono_gun_fix2/3`, `chrono_gun_killhit*`, `chrono_gun_bullet_bolt`) — lỗi thời, ghi đè bản mới.

### Chỉnh tay (đã hướng dẫn user)

- Vị trí nổ nòng: `Weapon_Gun_Chrono` → `Steps[0]` → `Release Vfx Events` / `Final Release Vfx Events` → `Offset` (hệ toạ độ nòng: X dọc nòng, Y vuông góc; model hero scale 0.7). Dời cả điểm bắn: `Hero_ChronoKnight` → `GunMuzzle/Tip`.
- Thời gian: `Delay` (giây sau event nhả đạn); trong prefab: `Start Delay`, `Start Lifetime`, `Simulation Speed` từng lớp. Gốc thời gian = event Spine `stard_attack`.

## 4. Lỗi "bắn súng không thấy VFX" (2026-12-04) — đã sửa, đã kiểm trong Play

- **Nguyên nhân:** Spine `hero_Chrono_knight.json` export lại (2026-12-03, vào commit `dec8109b`) đổi event **`stard_gun` → `stard_attack`** (ban_sung1/2/3; `sword_attacks_3` cũng có `stard_attack` nhưng kiếm không đọc event). Prefab vẫn chờ `stard_gun` → 0 lần nhả đạn → không đạn/nổ nòng/hit (quái vẫn chết qua đường dự phòng).
- **Sửa:** `Hero_ChronoKnight` `PlayerSpineAnimator.releaseEventName = stard_attack` (script `chrono_release_event_fix.cs`). **Mỗi lần 2D export lại Spine phải kiểm tên event.**
- Bắn bẫy thiếu VFX: `PlayerWeaponVFXController.SwapCombatVFX` bỏ sót `attackTrap` (đã thêm); bẫy không có hit VFX → `BowTrapInteraction` bật `hitVfxPrefab` của đòn Trap tại vị trí bẫy qua `WorldVfxPool("TrapHitVfxPool")`, trả pool theo `WorldVfxPool.EstimateLifetime`, dọn ở `PlayerController.OnDestroy` (`PlayerInteractionHandler.DisposeVfx`).
- Đã kiểm trong Play bằng Unity CLI (bấm START, `SetWeapon`, `TeleportToNode`, `HandleNodeTapped`, theo dõi từng frame): quái A/B và bẫy đều có nổ nòng + đạn + hit. **Đòn Boss chưa kiểm trong Play.**

## 5. Code mới / sửa (tóm tắt)

| File | Thay đổi |
|---|---|
| `WeaponDataSO.AttackHitEvent` | `scaleHitVfxByTargetHeight` + `hitVfxReferenceHeight` (6) + `hitVfxScaleRange` (0.8–2.5) + `GetHitVfxWorldScale`; `groundHitVfxPrefab` / `groundHitVfxKillOnly` / `groundHitVfxDelay` / `groundHitVfxLifetime` (`FormerlySerializedAs` từ `killHitVfx*`) + `ShouldPlayGroundHitVfx` |
| `EnemyEntity.PlayWeaponHitVfx` | thêm tham số `worldScale` (bù scale quái, giữ dấu lật); 0 = như cũ |
| `PlayerAttackState` | hit VFX theo cỡ quái; VFX mặt đất spawn ở chân quái ngoài world qua `WorldVfxPool("GroundHitVfxPool")` |
| `WorldVfxPool` (mới, `Gameplay/Player`) | pool VFX world theo prefab: reset transform khi Spawn & Release, `Stop(StopEmittingAndClear)+Play`, bỏ qua instance bị huỷ, `Dispose`, `EstimateLifetime` |
| `PlayerSpineAnimator` | `alwaysLaunchFromLaunchPoint` (Chrono bật: đạn phóng từ `arrowLaunchPoint`=Tip, vị trí + hướng); `flyArrowTransform` súng = 0 |
| `PlayerWeaponVFXController` | spawn VFX cho `attackTrap` |
| `BowTrapInteraction`, `PlayerInteractionHandler`, `PlayerController` | hit VFX khi bắn trúng bẫy + dọn pool |
| Test | `HitVfxScaleTests`, `WorldVfxPoolTests`, `PlayerWeaponVFXControllerTests` |

EditMode cuối: **961/966** (5 fail GraphToMap có sẵn). Lưu ý test: sau khi vào/thoát Play bằng CLI, `GameLogger.EnableLogging` bị `GameManager` để `False` (không reload domain) → `HeroLoadoutTests.From_MissingPair_WarnsOncePerSource` fail giả; recompile để reset rồi chạy lại.

## 6. Còn mở / rác chờ user

- `Chrono_Bullet` **mất lớp Orb** sau commit `dec8109b` (chỉ còn Streak) — hỏi user có cố ý không; nếu không thì khôi phục từ commit.
- Đòn Boss súng: Play test chưa làm.
- Rác: `Sword/SlashB_Chrono`, `Sword/ChopB_Chrono`; các mục rác ở Summary 17 §6; script súng/kiếm cũ đã lỗi thời. `Gun_MuzzleBoss_Chrono` user đã xoá.
- Cánh (lửa đẩy khi bay) chưa duyệt; SFX đập đất riêng cho chém bổ còn tạm.

## 7. Việc tiếp theo (gợi ý)

1. Play test đòn Boss súng; quyết Orb của đạn.
2. VFX cánh khi bay; SFX chém bổ.
3. Dọn rác (hỏi user, kiểm GUID trước khi xoá).
4. Sau Chrono: Divine Simian, rồi Shop tab Skin. Nhớ xoá `Hero_Test` khỏi HeroDatabase trước build.

## 8. Mẹo kỹ thuật (đừng lặp lại)

- Kiểm VFX thật: Unity CLI `editor_play` → eval bấm `StartButton.onClick` → `pc.SetWeapon(...)` → `TeleportToNode` ô kề → `HandleNodeTapped` (internal, gọi bằng reflection) + `UniTask.Void` theo dõi từng frame ghi file. `capture_game_view --save_path` lưu vào `Assets/...` → nhớ xoá.
- Render ảnh test ngoài Play: preview scene + `ParticleSystem.Simulate`; hero nhìn phải = model scale -1.
- `eval_file` hay timeout khi Editor chạy nền → script idempotent, chạy lặp; `run_tests --timeout 560` mới đủ.
