# Feature Chat Summary 12: Quái Nấm theme 5 — VFX lv3/Range, Bomber ném lựu đạn, Boss Nấm 2 giai đoạn, MiniBoss

Chat 2026-11-25 → 2026-11-26 (tiếp Summary 11), nhánh `relic-system`. User tự commit — **toàn bộ chưa commit**. **Đọc file này trước khi làm tiếp quái Nấm.** Nguyên tắc: `C:/Users/VoTuan/.claude/principles/code-architecture-principles.md`.

## 0. Trạng thái tổng

| Phần | Trạng thái | Mục |
|---|---|---|
| Nam_Level_3 (pháp sư độc) VFX v2 | User OK | 1–6 |
| Nam_Range (pháp sư trượng) VFX tím | User OK; user **tự vẽ lại `nam_arcane_wisps.png` qua ChatGPT** (brief `docs/superpowers/vfx-briefs/nam_range_orb/`) và tự chỉnh VFX — không đụng nếu chưa được nhờ | 7 |
| Nam_Bomber ném lựu đạn + bom chỉ hiện khi chết (fix pool) | User OK; test level thật thắng/thua/restart/cầm cung | 8 |
| Boss Nấm GĐ1 (nhảy/đáp/quất rễ, hit 1.6s, rung camera, hit VFX bám hero) | User "tạm ổn" | 9 |
| Boss Nấm GĐ2 (3 nấm lùn mọc khi đáp, roar căn miệng) | User "tạm ổn" | 10 |
| MiniBoss Nấm 2 (súng) / Nấm Bom (lựu đạn) + roar | User "tạm ổn" | 11 |
| Còn mở | xem mục 12 | 12 |

### Code C# đã sửa trong chat
- `Gameplay/Entity/BomberEntity.cs` — `hideBombUntilDeath`.
- `Gameplay/Entity/EnemySpineAnimator.cs` — `impactEventName`/`impactShake` + hook `OnImpactEvent()`.
- `Gameplay/Entity/BossSpineAnimator.cs` — `minionCrowd`, `minionRoarDelay`, override Init/OnImpactEvent/PlayDieAsync, Shout khi roar.
- `Gameplay/Entity/BossMinionCrowd.cs` — mới.
- `Gameplay/State/Player/PlayerAttackState.cs` — `MergedEnemyHit.Attacker`, hiện `hitVfxPrefab` tại tâm hero khi quái đánh trúng.
- `ToolEditor/EnemyAttackPreviewer.cs` — preview cũng hiện `hitVfxPrefab`.
- EditMode cuối: **918/923** (5 fail GraphToMap có từ trước).

## 1. Nam_Level_3 — hướng user chọn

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

## 7. Nam_Range (pháp sư trượng, spine quai5_lv4) — VFX arcane tím (2026-11-26)

User duyệt bộ Nam_Level_3 v2 → làm Nam_Range cùng khung, đổi sang tím arcane cho khớp quả cầu tím của spine.

- Spine: `fight` chỉ 0.2s (giơ trượng), RangeEnemy giữ tư thế cuối rồi bắn (CastProjectile). Atlas có `qua_cau` (cầu xoáy tím), `qua_cau1` (lửa tím vờn quanh).
- Script `namrange_arcane_vfx.cs`: copy 4 prefab của lv3 → đổi hue mọi particle sang tím (0.79):
  - `Arcane Charge - Nam Range`: attackVFXs[0], delay 0, autoStop 0.3.
  - `Arcane Cast - Nam Range`: attackVFXs[1], delay 0.2.
  - `Arrow/ArcaneOrb_NamEnemy`: lõi `nam_arcane_orb.png`, thêm `Wisps` (`nam_arcane_wisps.png`, xoay ngược +430°/s), đuôi `ArcaneFlame`.
  - `Arcane Hit - Nam Range`: bỏ mây đầu lâu (dành cho độc), thêm CFXR Sparks Impact (Purple), giọt văng thành tia lơ lửng.
- Prefab `Nam_Range`: thêm `Model/StaffOrb` (BoneFollower `qua_cau`) làm `bowVfxAnchor` cho charge/cast. Điểm bắn **giữ nguyên** `ArrowIdle` (-0.61, 6.4) = quả cầu ở cuối anim.
- Test Play mode: OK. Không còn dùng: `FireBall_NamEnemy`, `FireBall Hit - Nam`, `LightGlow - Nam Staff` — **nhưng MiniBoss_Nam_3 vẫn dùng 3 cái này** (chưa đổi).
- `namrange_play_capture.cs` / `namrange_snapshot.cs` / `namrange_inspect.cs`: công cụ chụp/dump cho Range.

## 8. Nam_Bomber — ném lựu đạn, bom chỉ hiện khi chết (2026-11-26)

Yêu cầu user: khác Bomber thường — **đánh = ném lựu đạn gây nổ**, **không đeo bom trên người**; chết thì bom hiện ra và đếm ngược như cũ.

### Hiện trạng trước khi sửa
- Prefab Nam_Bomber (copy Goblin_Bomber): `Bom_enemy` đã để **tắt** (user), nhưng SO vẫn **cận chiến** (slash `SwordSlashThin - Nam`).
- **Lỗi pool:** `BomberEntity.PlayDieAsync/OnDefeated` bật `Bom_enemy`; khi quái được lấy lại từ pool, `Initialize` chỉ gọi `bomb.Init()` (bật lại model bom) → bom hiện trên người ngay từ đầu ở lượt sau / sau Restart.

### Thay đổi
- **Code** `BomberEntity`: field `hideBombUntilDeath` (mặc định false = Bomber thường không đổi). True → `Initialize` tắt `Bom_enemy` sau `bomb.Init()`.
- **Prefab** Nam_Bomber: `hideBombUntilDeath = true`; thêm `EnemyRangedAttack`; `Model/GrenadeBone` (BoneFollower `demon_lv2_ arm_fr_3`, theo rotation) → `GrenadeSpawn` (0.13, -0.74) = tâm lựu đạn trên tay = `moveArrow`.
- **SO** Enemy_Nam_Bomber: `attackStyle = Ranged`, Projectile, **Arc**, `fallbackReleaseDelay = 0.92` (spine: vung 0–0.83s, ném 0.83–0.93s, lựu đạn biến khỏi tay ở 0.933s), bỏ slash cận chiến. Bom chết giữ nguyên (15s, bán kính 5).
- **Đạn** `Arrow/Grenade_NamEnemy`: copy khung Bullet_NamEnemy, lõi = sprite `boom` (bom đầu lâu có ngòi cháy) cắt từ atlas quai5_lv2_3 → `Texture/VFX/Enemy/Nam/nam_grenade.png` + `M_nam_grenade.mat`, xoay -600°/s, vệt khói xám; flySpeed 16, **arcHeight 4**.
- **Nổ** `Particle/Combat/Nam/Grenade Hit - Nam`: copy nổ trap Boom (`CFXR Explosion 2 Variant`, giữ rot X 90, scale 1.1) — cùng họ với bom.
- Script: `docs/superpowers/scripts/nambomber_grenade_setup.cs` (⚠ chạy lại ghi đè chỉnh tay trên 2 prefab VFX).

### Test (đã chạy, Play mode)
- `EnemyAttackPreview`: lựu đạn rời tay đúng lúc, bay vòng cung, nổ trúng hero; lựu đạn hiện lại trên tay khi về idle.
- **Level thật** (bản copy tạm Level_33, Goblin Bomber → Nam Bomber, đã xoá sau test; chạy qua tab Test của Level Authoring, hero đi Node_2→5 bằng `HandleNodeTapped`):
  - Lúc sống: `Bom_enemy` tắt ở cả 2 con.
  - Thắng: quái chết → bom hiện + vòng cảnh báo + đếm 00:15→00:01 → nổ, hero trong vùng bị trừ 200 power → quái despawn.
  - **Restart level**: instance đã chết được tái sử dụng (cùng InstanceID) → bom vẫn tắt ✔ (fix pool).
  - Thua (hero 50 vs 200): quái ném lựu đạn, nổ trên hero, hero chết; bom không hiện (quái còn sống) ✔.
- Ghi nhận: lúc thua, hero cầm kiếm vẫn đi sát quái rồi mới bị ném (hành vi chung của quái đánh xa khi hero không cầm cung, không riêng Bomber) → cú ném rất ngắn.
- Scripts test dùng lại được: `nambomber_test_start.cs` (tạo level test + Play), `nambomber_probe.cs`, `nambomber_walk.cs` / `nambomber_walk_lose.cs`, `map_graph_dump.cs`, `nambomber_play_capture.cs`. Popup thua đặt `timeScale = 0` → script chụp phải dùng `realtimeSinceStartup`.
- EditMode sau khi sửa: **918/923**, 5 fail GraphToMap có từ trước. Lưu ý: chạy test ngay sau khi Play scene Main sẽ fail thêm `HeroLoadoutTests.From_MissingPair_WarnsOncePerSource`, vì `GameManager` đặt `GameLogger.EnableLogging = false` (static, thoát Play không reset). Bật lại `GameLogger.EnableLogging = true` hoặc recompile rồi chạy lại.
- **Test cầm cung** (level tạm `Level_NamBomberTest`, Node_2 = Nam Bomber 200; script `nambomber_bow_test_start.cs` + `nambomber_bow_demo.cs`, mode win/lose trong scratchpad `mode.txt`):
  - Thắng: hero đứng ở Node_1 bắn từ xa 8.56 → bom hiện, nổ sau 15s, hero ngoài bán kính 5 → không mất power ✔.
  - Thua: hero vẫn đứng xa 8.56, Nam Bomber ném lựu đạn trúng, hero chết ✔.
- Logic có sẵn (đã đọc code): hero chỉ dừng xa (`bowShootDistance`) khi **cầm cung** (`PlayerController.TryGetBowShootDistance`, trừ Boss). Cầm kiếm thì đi sát; khi thua thì `PlayerAttackState.IsRangedLose` cho quái đánh xa (trừ `RangeEnemyEntity`) vẫn bắn/ném ở cự ly sát.
- Aim (SpineAimController): **không gắn** cho Bomber, vì ném vòng cung không cần xoay tay theo mục tiêu như súng Nam_2.

## 9. Boss Nấm — giai đoạn 1: logic đòn + VFX (2026-11-26)

User gửi 3 ảnh demo (nhảy lên: vệt sáng bốc lên + bụi; đáp: chớp vàng, đá vụn, tia lửa; đánh: năng lượng xanh quấn rễ). Giai đoạn 2 (nấm lùn mọc cạnh boss, spine `anim_quai_nho`, event `quai_nho`) **chưa làm**.

### Spine `boss_nam_map5` — anim `fight` 2.033s
| Thời điểm | Diễn biến |
|---|---|
| 0–0.3 | nhún lấy đà |
| 0.3–1.033 | nhảy lên (ik_body y tới ~8.7 unit) |
| 1.033–1.167 | rơi, **đáp ở 1.167 = event `quai_nho`** |
| 1.167–1.5 | lún + nảy |
| 1.567–1.933 | rễ `re_cay` quất ngang về -X, duỗi tới x ≈ -26.7 (rootLocal), y 1.3–3.9; qua chỗ hero ~1.6 |

### Quyết định user
- Hit chuyển 1.17 → **1.6** (lúc rễ chạm hero), đáp đất chỉ là VFX + rung camera.
- Rung camera khi đáp.
- Áp cho cả `Enemy_Nam_Weakened Boss` (cùng model).

### Code
- `EnemySpineAnimator`: field `impactEventName` + `impactShake` (mặc định `BossSmash` = profile 0.5s). OnEnable/OnDisable nghe `mainSkeleton.AnimationState.Event`, trùng tên thì phát `CameraShakeRequestedEvent`. Đặt ở lớp cha vì Weakened Boss dùng `EnemySpineAnimator`, không phải `BossSpineAnimator`. Để trống = không đổi gì với quái khác.

### Data / VFX (script `bossnam_vfx_build.cs`, ⚠ chạy lại ghi đè chỉnh tay)
- `Particle/Combat/Nam/Boss Jump - Nam` (delay 0.3): bụi đất, vệt sáng vàng bốc lên 0.55s, sỏi.
- `Boss Slam - Nam` (delay 1.167): chớp vàng, vòng sóng (proc ring nghiêng X 72°), tia sáng nón hướng lên, tia lửa cam rơi, bụi đất toả ngang, đá vụn nâu.
- `Boss Root Lash - Nam` (delay 1.567): lửa độc xanh (CFXR2 Firewall C Green, edge dài 19) dọc rễ, vệt năng lượng xanh chạy về -X, chớp xanh + gai ở chỗ hero (x -6.2 local = stopOffset 8 của Boss_Nam).
- Boss_Nam + Weakened: attackVFXs = 3 cái trên (thay slash tím cũ), `attackHitEvents[0].delay = 1.6`; prefab `impactEventName = quai_nho`.
- Ghi nhận: Weakened Boss `stopOffset` 5.5 (Boss 8) → chớp trúng trong Root Lash lệch ~2 unit so với hero của Weakened; nếu cần thì làm bản Root Lash riêng hoặc chỉnh offset.
- Đã xem trong EnemyAttackPreview (Play): các mốc khớp anim. Chưa test trong level thật.
- **Hit VFX bám theo hero (phương án A, user chọn):** trước đây chớp trúng nằm cố định trong Root Lash (x -6.2), lệch khi hero đứng chỗ khác (Weakened `stopOffset` 5.5, `stopOffsetOverride`, bị đẩy lùi).
  - `PlayerAttackState`: `MergedEnemyHit` nhớ thêm `Attacker`. `PlayMergedEnemyHitsAsync` thấy `hitEvent.hitVfxPrefab` thì gọi `attacker.PlayWeaponHitVfx(prefab, player.GetCenterPosition())`. Trước đây `hitVfxPrefab` chỉ dùng khi hero đánh quái; không SO quái nào điền nên quái khác không đổi. Trúng gộp trong cửa sổ merge chỉ hiện VFX của hit đầu.
  - `EnemyAttackPreviewer`: cũng hiện `hitVfxPrefab` tại tâm hình nhân.
  - `Boss Root Hit - Nam` (mới, tách từ Root Lash bằng `bossnam_hit_split.cs`) gắn vào hit 1.6s của Boss_Nam + Weakened. Chạy lại `bossnam_vfx_build.cs` thì phải chạy tiếp script split.
  - Preview: chớp đúng giữa người hero ở cả Boss_Nam và Weakened.

## 10. Boss Nấm — giai đoạn 2: nấm lùn + roar (2026-11-26)

### Quyết định user
- 3 nấm lùn (spine `anim_quai_nho`), **chỉ trang trí** (không power/node/combat), **chỉ Boss_Nam** (Weakened không có).
- Ban đầu chọn "đứng sẵn + phụ hoạ", sau đó user đổi: **cùng hướng boss, chỉ mọc khi có event** `quai_nho` (boss đáp đất). Hệ quả: chỉ thấy nấm lùn khi hero THUA (anim fight chỉ chạy lúc thua); thắng thì boss roar → chết, không có nấm.

### Code
- Mới `Gameplay/Entity/BossMinionCrowd.cs` (view): `Hide()` (Init/pool), `Sprout()` (bật → `1start_xuat_hien` → `gam_gian_du` → `idle`; đã mọc thì chỉ gầm lại), `Shout(delay)` (gầm so le `shoutStagger`; delay ≤ 0 phải SetAnimation thẳng vì AddAnimation delay 0 = chờ hết vòng idle), `Die()` (anim die + DOScale về 0).
- `EnemySpineAnimator`: thêm hook `protected virtual void OnImpactEvent()` gọi sau rung camera.
- `BossSpineAnimator`: field `minionCrowd`, `minionRoarDelay`; `Init` → Hide; `OnImpactEvent` → Sprout; roar → Shout (chỉ con đang bật); `PlayDieAsync` → Die.

### Prefab Boss_Nam (script `bossnam_minions_setup.cs`, chạy lại được)
- `Model/Minions` (BossMinionCrowd) → `Minion_HeroSide` (-3.1, 2.0), `Minion_FrontRight` (4.3, -0.6), `Minion_Back` (5.4, 1.5) — local Model (lật theo `SetFacing`), scale 1.4 (+X = cùng hướng boss), mặc định tắt, mỗi con có Shadow copy từ boss.
- Renderer nấm thêm vào `BaseEntity.renderers` → tự xếp trước/sau boss theo y; `rendererSortingMaxBackOffset` 2 → 3.
- **Roar:** `Spine GameObject (wind)` dời (-3.08, 4.03) → (-3.20, 4.30) để mép phải vệt gió nằm đúng miệng (bone `mieng`) lúc roar.

### Test (level tạm copy Level_3, Boss_Goblin → Boss_Nam, đã xoá; script `bossnam_test_start.cs` + `bossnam_walk.cs` mode win/lose)
- Thua: nấm ẩn suốt roar, boss đáp (fight 1.167) → rung camera + 3 nấm chui lên, gầm, idle; cùng hướng boss; con phía hero nấp sau vai boss, không che hero ✔.
- (Bản "đứng sẵn" trước đó đã test thắng: roar → nấm gầm so le, boss chết → nấm thu nhỏ biến mất.)

## 11. MiniBoss Nấm 2 / Nấm Bom (2026-11-26)

User: miniboss = logic quái Nấm thường tương ứng + roar. User đã **đổi MiniBoss Nấm 3 sang model cầm bom** (`quai5_lv2_3` skin `quai_lvl3`), SO đổi tên `Boss/MiniBoss_Nam_Bom.asset` (prefab vẫn `MiniBoss_Nam_Level_3`), tự set stopOffset/power/center/radius. Là boss → chết **không để lại bom**, chỉ roar + ném lựu đạn. (Spine quai5_lv5 không có anim `roar` — không còn dùng cho miniboss nên bỏ qua.)

- Script `miniboss_nam_setup.cs` (chạy lại được):
  - Cả 2: `fightAnimation = fight` (lv3 cũ đang `fight_khong_effect` của model lv5), `EnemyRangedAttack`, xoá `ArrowFlySpawn`.
  - **MiniBoss_Nam_Level_2** (súng): SpineAimController RotateBone `demon_lv2_ arm_fr_3`, `GunBone/Muzzle` (1.7, -0.85) = moveArrow + bowVfxAnchor; SO copy `attackStyle/rangedAttack/attackVFXs` từ `Enemy_Nam_2` (Bullet_NamEnemy, Cannon Muzzle/Hit).
  - **MiniBoss_Nam_Level_3** (bom): `GrenadeBone/GrenadeSpawn` (0.13, -0.74) = moveArrow; SO copy từ `Enemy_Nam_Bomber` (Grenade_NamEnemy, Arc, release 0.92, Grenade Hit - Nam).
  - Chỉ số user set giữ nguyên.
  - Roar: `RoarSpine` của 2 prefab dời về (-2.52, 3.16) để mép phải vệt gió ở miệng (slot `demon_lv2_head_road` lúc roar 1.0s).
- Test level thật (copy Level_3, boss → miniboss qua `scratchpad/boss_so.txt`, đã xoá), lượt thua: roar quay về hero + gió từ miệng → MiniBoss 2 nhắm súng bắn, MiniBoss Bom ném lựu đạn vòng cung, nổ trúng hero ✔. Hero cầm kiếm đứng sát (stopOffset user set) nên đạn/lựu đạn bay ngắn.

## 12. Việc còn mở / lưu ý cho chat sau

1. User còn **vài vấn đề cần sửa** — sẽ nêu ở chat sau.
2. `nam_arcane_wisps.png` (Range): chờ texture ChatGPT, user tự thay + chỉnh VFX.
3. Boss Nấm: nấm lùn chỉ mọc khi boss đáp đất (anim `fight` chỉ chạy khi hero THUA) → thắng thì không thấy nấm.
4. Hero cầm kiếm luôn đi sát quái đánh xa → đạn/lựu đạn bay rất ngắn (hành vi chung `PlayerController.TryGetBowShootDistance`; user chưa yêu cầu đổi).
5. Spine `quai5_lv5` không có anim `roar` (không còn dùng cho miniboss).
6. Từ Summary 11 vẫn mở: hệ thống hiệu ứng độc, số GD power/tier, âm thanh riêng Nấm, nối theme 5 vào map / `EnemyThemeConversionMap`, VFX slash cận chiến Nam_1.
7. Có thể xoá (grep GUID trước): `Arrow/PoisonBall_NamEnemy`, `Particle/Combat/Nam/LightGlow - Nam Poison`, `Muzzle - Nam Gun`, `Bullet Hit - Nam`; `FireBall_NamEnemy`, `FireBall Hit - Nam`, `LightGlow - Nam Staff` (MiniBoss lv3 đã chuyển sang bom).

## 13. Mẹo kỹ thuật rút ra

- **Test level thật không cần tay:** copy level có sẵn → đổi entity trong bản copy → `LevelTestTab.StartTest` (reflection) → điều khiển hero bằng `PlayerController.HandleNodeTapped` (internal, reflection), chờ `PlayerIdleState` giữa các lần → `GameManager.RestartLevel()` để test pool → xoá level copy. Scripts: `bossnam_test_start.cs` (+ `scratchpad/boss_so.txt`), `bossnam_walk.cs`, `nambomber_walk*.cs`, `nambomber_bow_*.cs`, `map_graph_dump.cs`, `nambomber_probe.cs`.
- Popup thua đặt `Time.timeScale = 0` → script chụp dùng `realtimeSinceStartup`.
- Sau khi Play scene Main, `GameLogger.EnableLogging` (static) có thể tắt → set `true` trước EditMode test, nếu không `HeroLoadoutTests.From_MissingPair_WarnsOncePerSource` fail giả.
- Không gắn `BoneFollower` lên chính `moveArrow` (EnemyRangedAttack tắt nó giữa lượt) → dùng con của BoneFollower luôn bật.
- Spine `AddAnimation(..., delay <= 0)` = chờ hết vòng anim trước; muốn chạy ngay dùng `SetAnimation`.
- Chụp pose spine: `ClearTracks` + `SetToSetupPose` + `MixDuration = 0`.
- CFXR ground hit/explosion làm cho 3D top-down → dựng lại shape (Cone `rotation -90 X` bắn lên, Box ngang, ring nghiêng X ~72°).
- `hitVfxPrefab` trong `attackHitEvents` giờ dùng cho cả quái → hero (hiện ở tâm hero).
- Git lưu thư mục `Scripts/GamePlay` (G hoa) — `git diff` phải đúng hoa thường.
