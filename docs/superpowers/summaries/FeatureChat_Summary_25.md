# Feature Chat Summary 25 — Shadow Prince: bí ngô nổ

Session 2026-12-09, nhánh `relic-system`. Chat trước: `FeatureChat_Summary_24.md`. **CHƯA commit**, Play test chưa làm.

## User chốt
- `eff_vet_no` chỉ dùng cho hit đòn bắn vào quái, **không** dùng làm hiệu ứng bí ngô nổ.
- ~~Quái chết lúc bí ngô nổ~~ → **ĐỔI: quái chết lúc bí ngô CHẠM ĐẤT** + rung cam riêng lúc nổ.
  - Lý do: feel kết liễu = hit-stop 0.06 → rung HeavyHit (giật xuống) → chết kiểu đè bẹp. Tất cả là cảm giác "đập xuống", nên khớp với lúc chạm đất, không khớp với lúc bung nổ.
- User tự chỉnh feel: `impactDelay` (bí ngô nằm đè quái rồi mới nổ), `dropHeight` 7, `hold` 0.15, deathLaunch `mode 3` + `crushScaleY 0.3`, lướt −2.5 / 0.22s.

## Code
- `PumpkinDropTimeline.ImpactTime(appear, timeScale, hold, fall, impactDelay)` = lúc nổ. Test `ImpactTime_IncludesImpactDelay`.
- `PumpkinDropView`:
  - trong `impactDelay` bí ngô bẹp (`landSquash` 1.18×0.8, phần `squashPortion` 0.35), rồi phồng (`burstSwell` 1.08×1.12), rồi nổ;
  - scale tính theo localScale gốc của Spine con.

- `PumpkinDropTimeline.LandTime(...)` = lúc chạm đất; `ImpactTime` = `LandTime` + `impactDelay`. Test `LandTime_ExcludesImpactDelay`.
- `PumpkinDropView.burstShake` (mặc định `LightHit`): lúc nổ phát `CameraShakeRequestedEvent`, giống `BombHazard`/`TrapEntity`. Đặt `None` để tắt.

## Data / script (đều chạy lại an toàn)
- `docs/superpowers/scripts/shadow_pumpkin_hit_sync.cs`: hit bí ngô = delay spawn + `LandTime`.
  - Hiện là **1.98335** ở A, C[2] và Trap.
  - **Chạy lại** mỗi khi đổi timing trên prefab bí ngô.
- `docs/superpowers/scripts/shadow_pumpkin_burst_build.cs`: dựng `Prefabs/Character/Heroes/ShadowPrince/Vfx/Shadow_PumpkinBurst.prefab`, rồi gán vào `Shadow_PumpkinDrop`.
  - Gán `explosionPrefab`, `explosionScale` 1, `explosionLifetime` 1.6.
  - Material nằm ở `Materials/Particle/ShadowPrince/M_pumpkin_*`.
  - Texture (Codex vẽ theo `vfx-briefs/shadow_prince/BRIEF_pumpkin_burst.md`) nằm ở `Texture/VFX/Hero/ShadowPrince/`.
  - Các lớp:

    | Lớp | Nội dung |
    |---|---|
    | Scorch, GroundRing | dưới đất |
    | CoreFlash | khung 0–1 |
    | FireBurst | khung 2–15, 0.7s |
    | ShardEye / Mouth / Stem / Top | 1 mảnh mỗi hệ, hướng cố định, nảy đất |
    | ShardChunks, SeedsPulp | mảnh vụn, hạt và ruột bí |
    | Embers | tia lửa, mượn `M_Frost_Sparkle` tint vàng |
    | Smoke | khói tím |

  - Kích thước nhân theo `P` = bề rộng bí ngô / 6. Tốc độ văng nhân `SP` (=1), tách khỏi `P` vì nhân theo `P` thì mảnh bay khỏi màn hình.
- Render test: `docs/superpowers/scripts/shadow_pumpkin_timeline_test.cs`, xuất ảnh `scratchpad/shadow_pumpkin_timeline.png`, gồm nền tối và nền be.

- **Khói v2** (`docs/superpowers/scripts/shadow_pumpkin_smoke_restore.cs`): chỉ dựng lại lớp `Smoke`, giữ các lớp khác user đã chỉnh tay.
  - Bỏ `pumpkin_smoke_2x2` của Codex: lõi hồng tự phát sáng, 2 ô xoắn chữ S trông như hồn ma.
  - Dùng `reaper_smokepuff_2x2` (puff xám, style đã duyệt) qua material `M_pumpkin_smoke_puff`, tô tím than bằng startColor. 9 puff, alpha tối đa 0.9, delay 0.08.
  - Chạy `shadow_pumpkin_burst_build.cs` thì phải chạy tiếp script khói này.
- User đổi `impactDelay` về 0: chạm đất là nổ luôn, bỏ đoạn bẹp/phồng. Hit 1.983 vẫn khớp.

## Play test checklist
1. Sách A, Trap, Boss bước bí ngô:
   - bí ngô rơi, bẹp lên quái, phồng nhẹ rồi vỡ;
   - quái chết + rung HeavyHit đúng lúc bí ngô chạm đất;
   - 0.2s sau nổ + rung nhẹ LightHit.
2. Mảnh vỏ (mắt / miệng / cuống) văng ra, nảy đất, mờ dần trước 1.6s (prefab bị huỷ lúc 1.6s).
3. Có bị trống 1 khung giữa lúc bí ngô biến mất và lúc lửa hiện không? Lúc render ở +0.02s chưa thấy chớp.
4. Sorting: vết cháy và vòng sóng (order 40–41) đè lên quái. Xem có khó chịu không.
5. Thử trên map sáng và map tối.

## Chỉnh nhanh
- Số trong `shadow_pumpkin_burst_build.cs` (size × `P`, tốc độ × `SP`). Chạy lại script sẽ ghi đè chỉnh tay trên `Shadow_PumpkinBurst`.
- Chỉnh tay trên prefab thì đừng chạy lại script.

## Đòn cầu (Sách B / Chest / Boss bước 1) — 2026-12-09
User chốt: bỏ "ánh sáng đen" (`Shadow_Orb` / `Shadow_OrbBoom` ETFX); cần loé ở sách + quả cầu + hit to dễ nhìn; hit = **flipbook nổ của art**.
- **Texture** (`docs/superpowers/scripts/shadow_orb_textures.py`): tách alpha 2 flipbook art vẽ trên nền đen (`vfx_book_tu_luc1`, `vfx_book_tu_luc_no1`, lưới 4×3) → `Texture/VFX/Hero/ShadowPrince/shadow_book_charge_4x4.png`, `shadow_orb_burst_4x4.png` (12 khung trong lưới 4×4). alpha = (max kênh − 0.06)^0.65.
- **Code:**
  - `WeaponAttackWorldVFXEvent.travelFromBowAnchor` (bay ra từ BowVfxAnchor), `alignToTravel` (xoay +X theo đường bay — sửa M4).
  - `WorldVfxTravel.HeadingDegrees` + test; `PlayerWeaponVFXController.BowVfxAnchor` getter; `PlayerAttackPipeline` truyền anchor. Đòn cũ giữ nguyên hành vi (2 cờ mặc định false).
  - Sửa tooltip `travelFromCaster` (M1: hit phải chỉnh tay).
- **Prefab** (`docs/superpowers/scripts/shadow_orb_build.cs`, chạy lại an toàn, ghi đè chỉnh tay trên 3 prefab này):
  - `Shadow_BookCharge`: xoáy tụ lực (size 3.4) + hạt hút vào + chớp `ReleaseFlash` đúng lúc phóng. vfxEvent @0.05, `attachToBowAnchor`, autoDisable 0.7.
  - `Shadow_OrbBolt`: cầu kéo đuôi (khung 0–1, size 2.6) + tia sáng rơi lại; world event @0.45, bay 0.35, `travelFromBowAnchor` + `alignToTravel`, `worldOffset.y` 3.2, `autoDestroyAfter` = 0.35 (biến mất lúc chạm).
  - `Shadow_OrbBurstArt`: hit, khung 2–11 trong 0.8s, size 5; gốc có Stop Action Disable.
  - Mọi lớp sáng có bản `_Backing` tím đậm phía sau → đọc được trên map be.
- **Hero_ShadowPrince:** `BowVfxAnchor` bone `charge_point` → **`vfx_book1`** (cuốn sách). Shadow không có đòn nào khác dùng `attachToBowAnchor`.
- Hit vẫn 0.8 (B[0], C[0], Chest[0]). `Shadow_Orb` / `Shadow_OrbBoom` không còn được tham chiếu bởi Shadow (có thể xoá sau khi Play test OK).
- Render: `docs/superpowers/scripts/shadow_orb_timeline_test.cs` → `vfx-briefs/shadow_prince/orb_attack_ingame.png`.

### Play test checklist đòn cầu
1. Sách B: xoáy tím trên cuốn sách khi giơ lên → chớp sáng lúc phóng → cầu bay **từ cuốn sách**, đuôi hướng về hero → vòm nổ to trên quái, quái chết đúng lúc nổ.
2. Quay trái và quay phải (cầu xoay đúng hướng, không bay ngược đuôi).
3. Cầu chạm đúng chỗ vòm nổ (đích y 3.2 từ node; quái cao/thấp khác nhau có thể lệch → chỉnh `worldOffset.y`).
4. Chest (rương) + Boss bước 1.
5. Map sáng / map tối.

## Chat sau: đích của quả cầu (CHƯA sửa)
- **Vấn đề user thấy:** cầu không bay đúng tâm quái.
- **Nguyên nhân:**
  - `worldTargetVfxEvents` luôn lấy `nodePosition` (`_targetNode.transform.position`) + `worldOffset`. Cầu đang bay tới tâm node + (0, 3.2) — số 3.2 do Claude ước.
  - Hit VFX (vòm nổ) thì ở `enemy.GetAttackTargetPosition()` = chân quái + (`GetDisplayHeight()` / 2 − 0.25). `GetDisplayHeight` = độ cao world của chữ sức mạnh.
  - Hệ quả: lệch dọc theo cỡ quái, lệch ngang khi quái không đứng giữa node hoặc node có nhiều quái.
- **Mũi tên** (`BowShotPlanner`) dùng `targetPositions` (= các `GetAttackTargetPosition`):
  - Single → quái đầu tiên;
  - GroupPerEnemy → tâm từng quái;
  - ConvergingVolley → tâm node nếu node có nhiều quái.
- **User đồng ý hướng:** thêm cờ `travelToAttackTarget` vào `WeaponAttackWorldVFXEvent`, mặc định tắt (bí ngô giữ tâm node). Pipeline truyền `targetPositions`. Bật cho đòn cầu, `worldOffset` về 0. Viết test thuần cho phần chọn đích.
- **Còn chờ user chốt:**
  1. Node nhiều quái: **mỗi quái 1 cầu** (Claude đề xuất, khớp với vòm nổ từng con) hay **chỉ quái đầu tiên**.
  2. Có hạ vòm nổ `Shadow_OrbBurstArt` xuống ~1/4 chiều cao vòm không (khói ở đáy art để gần chân quái). Claude nghiêng về hạ, nhưng nên quyết sau khi Play test.
- **Chưa làm:** EditMode test sau thay đổi đòn cầu (có test mới `HeadingDegrees_PointsAlongTravel`), Play test đòn cầu, Play test bí ngô với khói v2.
