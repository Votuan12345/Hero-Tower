# Dominance Dragon — feeling "Scorched Earth" (spec)

2026-11-20. Brief texture: `docs/superpowers/vfx-briefs/dragon/BRIEF_dragon_vfx_textures.md` (đặt trước, ChatGPT đang vẽ). User đã chọn: **camera lia theo sóng**, **phase 2+ bản gọn**, **làm luôn win (skeleton `dragon_win`)**.

## 1. Mục đích

Rống đầu mỗi phase: phá mọi thùng nổ + −5 Power mọi quái (kể cả Boss) — logic giữ nguyên như `DominanceDragonTalent` hiện tại. Thêm cảm giác: rồng bay lên rống, sóng rống quét qua map, thùng nổ / quái hiện mũi tên đỏ "−5" theo lúc sóng chạm, hero nhận huy hiệu buff; thắng thì rồng đổi sang bản rock-star cầm guitar.

## 2. Hiện trạng

- `DominanceDragonTalent.RunAsync`: `PlayAnimAsync(Skill)` → lúc hit (fallback 0.3s, spine chưa có event): spawn `playerBuffVfx`, nổ tất cả thùng cùng lúc, giảm Power + `ShowEnemyLoss` cùng lúc. Không camera, không VFX riêng.
- Spine `dragon_1`: `idle` 0.667s, `roar` 1.333s (0–0.33 thu người, **0.33–1.13 rống, đầu phình 4 nhịp** .33/.6/.87/1.13, 1.13–1.33 hồi), `yawn` 1.333s. Không event. `dragon_win`: 1 anim `animation` 0.667s, skeleton khác (kính râm + guitar).
- `PetDataSO` chưa có chỗ cho skeleton win riêng; `PetController.HandleLevelComplete` chỉ đổi loop sang `anims.win` trên cùng skeleton.

## 3. Hướng phụ thuộc (giữ nguyên)

`DominanceDragonTalent` (Gameplay) → `IPetActor` (interface, `PetController` implement) / `CameraController` (qua `PetEnterContext.Camera`) / `PetVfx`. Không chạm UI. Popup "−5" vẫn qua `actor.ShowEnemyLoss` như cũ.

## 4. Thiết kế

### 4.1 Phase đầu (`RunFullAsync`, ~2.6s)
1. **Bay lên** (0.3s): rồng bay mượt từ chỗ follow tới `stand = hero + (hướng mặt × standOffset.x, standOffset.y)`, quay mặt về phía cụm mục tiêu xa nhất. (Talent lerp + `actor.MoveToGuardPosition` mỗi frame — không thêm hàm interface.)
2. **Gồng** (anim 0–0.33): `chargeVfx` ở miệng (đốm lửa hút vào miệng + quầng nóng).
3. **Rống** (hit ≈ 0.33): `roarBurstVfx` ở miệng (lửa phụt + khói + vòng sóng), `skillFeedback`: rung Heavy, camera shake, SFX rống (tạm `sfx_Male_Boss_Roar`, có clip riêng thì thay).
   - 3 sóng `roarWaveVfx` bắn so le (0 / 0.12 / 0.24s) từ miệng về hướng mục tiêu xa nhất, vừa bay vừa phình to, mờ dần; + 1 vòng `waveRingVfx` lan tròn (cho map nhiều tầng).
4. **Sóng quét** (`waveTravelDuration` 1.1s): bán kính sóng tăng tuyến tính từ 0 tới khoảng cách mục tiêu xa nhất. Camera `FocusWorldPositionAsync` từ rồng tới mục tiêu xa nhất trong cùng thời gian. Mục tiêu nào có khoảng cách ≤ bán kính thì **trúng ngay lúc đó**:
   - thùng nổ: `PlayInteractVisualAsync` + `Collect` (như cũ);
   - quái: giảm Power + `ShowEnemyLoss` + `debuffVfx` (mũi tên đỏ chúi xuống + tàn lửa) trên đầu quái.
5. **Về**: camera `ReturnToFollowAsync`; `playerBuffVfx` trên hero (huy hiệu rồng loé + vòng lửa + tàn lửa bốc lên); rồng bay về chỗ follow.
6. Huỷ giữa chừng (Restart): `finally` áp nốt hiệu ứng cho mục tiêu chưa trúng (luật chơi không phụ thuộc VFX), trả camera về follow.

### 4.2 Phase 2+ (`RunQuickAsync`, ~1.3s)
Rống tại chỗ follow (không bay, không camera): gồng → hit: burst + 1 sóng + vòng; mục tiêu trúng so le theo khoảng cách trong `quickWaveDuration` 0.4s; buff hero.

### 4.3 Aura / Trail / Idle
- `auraVfx`: tàn lửa bốc lên quanh rồng + 2–3 ngọn lửa nhỏ lập loè dưới cánh (lửa `dragon_flame_2x2`).
- `moveTrailVfx`: lửa + tàn lửa + chút khói sau lưng khi bay theo hero.
- `yawn`: chưa làm VFX (có thể thêm khói nhỏ từ miệng sau).

### 4.4 Win (chung cho mọi pet có skeleton win riêng)
- `PetDataSO` thêm `winVisualPrefab` (tuỳ chọn). Có → lúc `LevelCompleteEvent`, `PetController` ẩn visual chính, tạo visual win (cùng sorting/hướng/bounce như visual chính), loop `anims.win` trên skeleton đó. Không có → như cũ.
- Rồng: `winVisualPrefab` = prefab từ `dragon_win` SkeletonData, `anims.win = "animation"`; `winVfx` (aura win) bắn nốt nhạc / tia sét / sao từ guitar (`dragon_rock_2x2`). Sau này Reaper (`reaper_win`) dùng lại được.

### 4.5 Data mới trên `DominanceDragonPetSO`
`standOffset` (1.2, 2.0), `flyDuration` 0.3, `mouthBone` + `mouthOffset`, `chargeVfx`, `roarBurstVfx`, `roarWaveVfx`, `waveRingVfx`, `debuffVfx`, `waveTravelDuration` 1.1, `quickWaveDuration` 0.4, `waveStagger` 0.12. `PetDataSO`: `winVisualPrefab`, `winVfx`.

### 4.6 Logic thuần (test EditMode)
`DragonMath`: `HitTime(distance, maxDistance, duration)` (tuyến tính, maxDistance 0 → 0), sắp mục tiêu theo khoảng cách, chọn mục tiêu xa nhất / hướng sóng.

## 5. Giữ nguyên hành vi
Luật chơi không đổi: mọi thùng nổ đều bị phá, mọi quái −5 (tối thiểu 1). Chỉ khác **thời điểm**: trước là cùng lúc ở hit, nay so le theo sóng (tối đa ~1.1s phase đầu, 0.4s phase sau) — vẫn xong trước khi talent kết thúc. Bị huỷ thì áp nốt ngay.

## 6. VFX (texture)
Dựng trước bằng texture sẵn có (pet_ring, pet_sparkle, reaper_smokepuff, flame tạm `candle_soft`), khi có bộ `dragon_*` thì chạy script đổi material (như Reaper). Prefab `Prefabs/Pet/Vfx/Dragon_{Aura,Trail,Charge,RoarBurst,RoarWave,WaveRing,Debuff,PlayerBuff,WinRock}`, script `docs/superpowers/scripts/dragon_vfx_build.cs`.

## 7. Kiểm tra
- EditMode: `DragonMath` mới + test talent hiện có (Pet tests) xanh; chạy full test.
- Preview `PetVfxPreview` (gán Dragon) + Play test: level có thùng nổ + quái nhiều tầng + Boss; phase 2; Restart lúc đang rống; thắng → rồng guitar.
