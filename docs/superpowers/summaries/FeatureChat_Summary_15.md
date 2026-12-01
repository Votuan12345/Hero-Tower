# Feature Chat — Summary 15 (2026-12-01, chiều)

Nhánh `relic-system`. **Chưa commit gì trong chat này** (user tự commit). Tiếp nối `FeatureChat_Summary_14.md` (các việc mở của Summary 14 vẫn còn, xem §6).

---

## 1. VFX Boss Nấm nhảy/đáp (v3, theo video demo) ⏳ chưa Play test

- Lần 1 (v2) dựng từ 6 texture ChatGPT (`bossnam_*`: khói hồng, đá tím, nổ gai, vòng đất, lá, xoáy) → user chê "không ổn", gửi video demo + 4 sheet.
- Demo lưu tại `docs/superpowers/vfx-briefs/boss_nam_slam/`: `demo_attack_boss.mp4`, `demo_sheet_1..4.webp` (sheet 1 = nổ đầy đủ, 2 = mảnh rời, 3 = gai + xoáy xanh, 4 = bản tím).
- **User chốt:** màu theo **video** (bụi be, đá nâu, năng lượng xanh lime, KHÔNG hồng/tím); cách **kết hợp** (phần phát sáng = flipbook cắt từ sheet 3, phần còn lại = particle).
- Texture mới (`Texture/VFX/Enemy/Nam/`), tạo bằng `docs/superpowers/scripts/bossnam_v3_textures.py`:
  - `bossnam_spike_flip_4x4` (2048×1024, 12 khung gai → xoáy, nền đen → alpha), `bossnam_dust_2x2` (đổi màu từ smoke), `bossnam_rockbrown_2x2` (đổi màu từ rock), `bossnam_beam` (vệt sáng mềm), `bossnam_grounddisk` (đĩa sáng dưới đất).
- Prefab dựng bằng `docs/superpowers/scripts/bossnam_slam_v3.cs` (giữ tên/GUID, `Boss_Nam` + `Enemy_Nam_Weakened Boss` không phải gán lại). ⚠ Không chạy lại `bossnam_vfx_build.cs`.
  - `Boss Jump - Nam` (0.3s, autoStop 1.5): chớp gai, cột sáng bắn lên, bụi be, sỏi nảy, vệt gió lúc rơi (~0.95s).
  - `Boss Slam - Nam` (1.167s, autoStop 2.0): đĩa sáng + vòng sáng, bụi be tạt ngang, flipbook gai → xoáy, 12 đá nâu nảy (collision plane con `GroundPlane`), đốm sáng.
- Material `Materials/Particle/Nam/M_bossnam_*` (shader `HeroTower/VFX/Particle Blend`). Đã xoá mat v2 không dùng (smoke/rock/burst); còn `M_bossnam_leaf_2x2`, `M_bossnam_swirl_2x2` (để dành cho Root Lash).
- Ảnh kiểm tra: `vfx-briefs/boss_nam_slam/unity_snapshot_v3.png`. User: "tạm ổn".
- Root Lash / Root Hit **chưa đổi** (có thể dùng sheet 3/4 sau).

## 2. Rà VFX quái Nấm khác (file drive-download) → không làm

- Đối chiếu 12 file tham khảo với VFX hiện tại. Đề xuất Nam_3 (tụ lực + đạn đuôi dài + vòng độc) và Nam_2 (chớp nòng `eff_quai2`) — **user thấy đòn pháp sư hiện tại ổn**, không làm. Nam_1 giữ chém tím, Range Nấm user tự làm, Bomber ổn.

## 3. Sửa thứ tự đặt đạn (EnemyRangedAttack) ⏳ chưa Play test

- `Gameplay/Entity/EnemyRangedAttack.cs` `FireAndImpactAsync`: `pool.Get()` bật đạn trước khi dời về điểm phóng, và đạn trả pool ở vị trí xa → particle world-space `rateOverDistance` (PoisonOrb/ArcaneOrb) phun vệt dọc quãng "dịch chuyển".
- Sửa: dời `moveArrow` **trước** `pool.Get()`, thêm `PlaceAtLaunch()` (gọi sau Get và trước Release). Dùng chung cho mọi quái bắn xa (Nấm, Goblin, Skeleton, Demon). Compile OK; EditMode test user tự chạy (CLI timeout).
- Hoá ra **không phải** nguyên nhân màn hồng (§4) nhưng vẫn là lỗi thật.

## 4. Màn hình phủ hồng / tia dài khi pháp sư Nấm tụ lực ✅ đã sửa (⏳ Play test)

- Triệu chứng: đôi khi cả Game view + Scene view phủ hồng (Range Nấm) / xanh + tia dài (Nam_3) lúc tụ lực.
- Bắt quả tang lúc pause: tắt `Arcane Charge - Nam Range` là hết. User tìm ra lớp: `Stars` → phủ màu, `Small glows` → tia.
- **Gốc lỗi (đã chứng minh bằng thử nghiệm):** anchor trượng `StaffOrb` (BoneFollower `followSkeletonFlip`) có scale X = -1 khi pháp sư quay mặt về phía lật; particle **đang bay** + `Scaling Mode = Hierarchy` vỡ hình dưới scale âm. Đổi shader/material, tắt Limit Velocity, mô phỏng World đều **không** chữa; `Scaling Mode = Local` hoặc `Shape` chữa được.
- Sửa (script `docs/superpowers/scripts/mage_vfx_flip_fix.cs`): Scaling Mode **Local** cho `Stars` + `Source/Small glows` của `Arcane Charge - Nam Range` và `Poison Charge - Nam`, và `Sparks` của `Arcane Hit - Nam Range`.
- Quét lại mọi VFX pháp sư (Nấm, Goblin, Skeleton, Demon) ở scale -1: sạch.
- Việc thay material sang shader game (`M_Mage_*`) đã **hoàn tác** (mat đã xoá). Lưu ý: trong Arcane/Poison Charge có chỉnh tay **của user** (tắt ClampVelocity, bật LifetimeByEmitterSpeed ở 2 lớp) — giữ nguyên, user có thể bật/tắt lại vì không phải gốc lỗi.
- Bài học: VFX gắn vào bone/anchor có thể bị lật → test thêm trạng thái cha scale -1.

## 5. Camera "xám xịt" trong Editor ❓ chưa xong

- Bị ngắt giữa chừng. Đã thấy: Main Camera ngoài Play mode, clear SolidColor đen, URP-Mobie (HDR off, post off), Gamma; ProjectSettings chỉ đổi version. Chưa tìm ra nguyên nhân → nếu còn, xin ảnh Game view.

## 6. Việc tiếp theo

**Chat sau (user):** thêm các **model skin hero** — làm **từng cái một** — rồi làm **Shop** (tab Skin).
- Đọc trước: `FeatureChat_Summary_5.md` (kiến trúc hero skin, cách thêm 1 hero §3), spec `specs/2026-11-18-hero-skin-design.md`; Shop: `specs/2026-11-20-shop-popup-design.md` (tab Skin đang để trống, chưa nối).
- Nhắc: gỡ `Hero_Test` khỏi `HeroDatabase.asset` trước khi build.

**Còn mở:**
1. Play test: Boss Nấm Jump/Slam (Boss_Nam + Weakened Boss), pháp sư Nấm tụ lực cả 2 hướng, đạn quái bắn xa (cả Goblin/Skeleton/Demon), Arcane Hit.
2. EditMode test sau sửa `EnemyRangedAttack.cs` (user tự chạy).
3. Root Lash Boss Nấm (tuỳ chọn, dùng sheet 3/4).
4. Từ Summary 14: tụ lực cung (Light tier chưa vàng, thời điểm đỉnh, chuyển `PrepareParticlePlayback` sang `PlayerWeaponVFXController` — chưa trả lời); Play test mây decor, sfx pet, Yeah.
5. Có thể xoá script debug: `debug_find_huge_vfx.cs`, `debug_dump_charge_particles.cs`.

## 7. Danh sách file chat này (chưa commit)

- Code: `Gameplay/Entity/EnemyRangedAttack.cs`.
- Prefab: `Boss Jump - Nam`, `Boss Slam - Nam`, `Arcane Charge - Nam Range`, `Poison Charge - Nam`, `Arcane Hit - Nam Range` (+ `Arcane Cast`, `Poison Hit` chỉ bị ghi lại material cũ, không đổi hình).
- Texture: 6 `bossnam_*` ChatGPT + 5 v3 (`spike_flip_4x4`, `dust_2x2`, `rockbrown_2x2`, `beam`, `grounddisk`) trong `Texture/VFX/Enemy/Nam/`.
- Material: `Materials/Particle/Nam/M_bossnam_*` (spike_flip, dust, rockbrown, beam, grounddisk, groundring, leaf, swirl).
- Docs/scripts: `bossnam_v3_textures.py`, `bossnam_slam_v3.cs`, `mage_vfx_flip_fix.cs`, `debug_find_huge_vfx.cs`, `debug_dump_charge_particles.cs`; `vfx-briefs/boss_nam_slam/` (demo mp4, demo_sheet_1..4, unity_snapshot_v3).
