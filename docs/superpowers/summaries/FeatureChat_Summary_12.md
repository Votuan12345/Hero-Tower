# Feature Chat Summary 12: VFX độc cho Nấm pháp sư (Nam_Level_3)

Chat 2026-11-25 (tiếp Summary 11), nhánh `relic-system`. User tự commit, **chưa commit**.

## 0. Trạng thái

| Phần | Trạng thái |
|---|---|
| VFX Nam_Level_3 v2 (sau feedback) | Xong, test Play mode trong `EnemyAttackPreview`, **chờ user duyệt bằng mắt** |
| MiniBoss_Nam_3 (cùng spine quai5_lv5, dùng trượng/FireBall) | Chưa đụng |
| VFX Nấm trượng, slash cận chiến, hệ thống độc | Còn mở (xem Summary 11 mục 7) |

## 1. Hướng user chọn

- **Vận phép:** dùng art spine có sẵn + phụ thêm ít particle.
- **Đạn:** quả cầu xoáy (sprite `qua_cau` của spine), bay thẳng.
- **Trúng:** nổ độc + mây đầu lâu (sau này dùng luôn làm dấu hiệu trúng độc).

## 2. Spine quai5_lv5

- Pháp sư Nấm: tay trái cầm sách đầu lâu, tay phải cầm trượng có quả cầu xanh (bone `qua_cau`).
- `fight_co_effect` / `fight_khong_effect` dài 2s, đọc phép 0.4–1.6s. Trong đoạn này **trượng vung qua lại trên đầu**.
- Bản `co_effect` có slot `effect`: vòng xoáy độc xanh 9 frame (họa sĩ vẽ) nằm trên đầu.
- Không có event bắn → vẫn dùng `fallbackReleaseDelay = 0.9`.

## 3. Thay đổi

| File | Thay đổi |
|---|---|
| `Prefabs/Enemies/Nam_Level_3` | `EnemySpineAnimator.fightAnimation = fight_co_effect`. Thêm `Model/StaffOrb` (BoneFollower bone `qua_cau`, không theo rotation, theo flip) làm `EnemyRangedAttack.moveArrow` + `EnemyEntity.bowVfxAnchor`. `ArrowFlySpawn` cũ không còn dùng. |
| `Enemy_Nam_3` SO | attackVFXs[0] = `Poison Cast - Nam`, delay 0.9, `attachToBowAnchor`, offset 0, scale 1, autoStop 1.2. Projectile = `PoisonOrb_NamEnemy`. worldTargetVfx scale 1. |
| `Prefabs/Arrow/PoisonOrb_NamEnemy` (mới) | Copy khung `Bullet_NamEnemy`: `OrbShell` (quầng đổi sang xanh), `Ball` = material `M_nam_poison_orb` (texture `nam_poison_orb.png`), xoay -540°/s, `Trail` khói xanh độc. ArrowProjectile copy từ PoisonBall (flySpeed 50). |
| `Particle/Combat/Nam/Poison Cast - Nam` (mới) | Chớp tại quả cầu lúc nhả đạn: CFXR Impact Glowing (Green, No Flare) ×0.5 + CFXR Hit A (Green) ×0.55. |
| `Particle/Combat/Nam/Poison Hit - Nam` (ghi đè, giữ GUID + fileID) | Core = Impact Glowing xanh ×0.8, Spikes = Hit A xanh ×0.9, PoisonCloud = CFXR2 Poison Cloud + Skulls ×0.5 (lifetime ×0.7). |
| `Texture/VFX/Enemy/Nam/nam_poison_orb.png` + `M_nam_poison_orb.mat` (mới) | Sprite `qua_cau` cắt từ atlas `quai5_lv5.png` bằng Python, **đã bỏ premultiplied alpha** (atlas `pma:true`). |

Tất cả renderer ở sorting layer `VFX`, simulation World, scalingMode Hierarchy, bỏ AudioSource/Light/script CFXR.

**Không còn dùng (có thể xoá):** `Arrow/PoisonBall_NamEnemy`, `Particle/Combat/Nam/LightGlow - Nam Poison`.

## 3b. v2 — sau feedback user ("yếu, quả cầu đưa nguyên vào, bắn từ không khí")

- **Lỗi bắn từ không khí:** v1 gắn BoneFollower lên chính `moveArrow`. `EnemyRangedAttack.ShowFlyArrow(false)` tắt moveArrow giữa các lượt → follower không chạy, lúc nhả đạn vị trí còn cũ. **Sửa:** `StaffOrb` (BoneFollower, luôn bật) → con `OrbMuzzle` = moveArrow (giống GunBone/Muzzle của Nam_2). Đã chụp 2 lượt bắn liên tiếp, đạn ra từ đầu trượng.
- **Tích phép** `Poison Charge - Nam` (mới): CFXR Magical Source đổi xanh + Stars của Power Aura, Local, bám StaffOrb. attackVFXs[0] delay 0.4, autoStop 0.5.
- **Nhả** `Poison Cast - Nam`: to hơn (Flash ×0.85, Spikes ×0.9). attackVFXs[1] delay 0.9, autoStop 1.0.
- **Đạn** `PoisonOrb_NamEnemy` dựng lại (giữ root + ArrowProjectile): `Aura` (quầng Power Aura Circles), `AuraSpikes` (gai hội tụ), `Core` (sprite qua_cau ×4.3, xoay -760°/s, nhịp phồng), `CoreGlow` (glow cộng), `ToxicFlame` (CFXR2 Fireball Green chuyển World space làm đuôi lửa + than). Màu đuôi đẩy về xanh (`nam3_orb_trail_tint.cs`). **flySpeed 50 → 26** để kịp thấy quả cầu xoay.
- **Trúng** `Poison Hit - Nam`: Core ×1.3, Spikes ×1.4, `FlameBurst` (lửa độc bung), `Droplets` (giọt độc văng, gravity), PoisonCloud ×0.7.
- Script: `nam3_poison_vfx_v2.cs` (thay v1, ⚠ ghi đè chỉnh tay) + `nam3_orb_trail_tint.cs`.
- Không dùng nữa: `Model/ArrowFlySpawn` trong Nam_Level_3.

## 4. Scripts (`docs/superpowers/scripts/`)

- `nam3_poison_vfx_build.cs`: build 3 VFX + gắn SO/anim. ⚠ Chạy lại sẽ ghi đè chỉnh tay trên 3 prefab đó.
- `nam3_staff_orb_setup.cs`: StaffOrb BoneFollower.
- Công cụ kiểm tra (chỉ đọc, dùng lại được cho quái khác):
  - `vfx_sheet.cs`: contact sheet prefab VFX theo thời gian.
  - `nam3_snapshot.cs` / `nam3_vfx_check.cs`: render spine + VFX trong preview scene, không cần Play.
  - `nam3_play_capture.cs`: trong Play mode chọn SO trên `EnemyAttackPreviewer`, PlayOnce, chụp `Camera.main` theo mốc thời gian (qua `EditorApplication.update`).
  - `nam3_inspect.cs`: dump cấu trúc prefab + vị trí bone.

## 5. Mẹo / bài học

- **Chụp pose spine:** phải `ClearTracks` + `SetToSetupPose` + `te.MixDuration = 0`. Nếu không, frame đầu bị mix với pose trước, nhìn ra sai vị trí trượng.
- Particle CFXR bản `HDR`: dự án tắt HDR (`URP-Mobie m_SupportsHDR 0`) nên màu chỉ bị clamp, vẫn dùng được.
- `CFXR2 Bubbles Burst` gần như không thấy trên nền tối → không dùng.
- Đạn bám vật thể đang vung (trượng/súng) → BoneFollower làm `moveArrow`. Fix `GetFlightParent` ở Summary 11 lo chuyện đạn bị kéo lệch lúc bay.

## 6. Play test checklist (user)

1. `EnemyAttackPreview`, chọn `Enemy_Nam_3` → Play Loop: vòng xoáy xanh trên đầu lúc đọc phép; chớp xanh tại quả cầu trượng ~0.9s; quả cầu xoáy bay ra từ đúng trượng.
2. Trúng: chớp xanh + gai, sau đó mây độc có đầu lâu phủ hero. Xem kích thước có ổn không.
3. Thử quái quay trái/phải (flip): chớp và đạn vẫn ở đúng quả cầu.
4. Trong level thật: đạn không bị cong khi trượng vung.
