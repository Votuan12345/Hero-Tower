# Feature Chat Summary 8 — Bàn giao sau chat Mushroom + Reaper

Session 2026-11-20, nhánh `relic-system`. **Đọc file này trước khi làm tiếp pet**; chi tiết kỹ thuật từng bước ở `FeatureChat_Summary_7.md` (phần 1 Mushroom, phần 2 + v2/v3/v4 Reaper). Khung VFX pet: `_6`. Hook/kiến trúc pet: `_4`.

Nguyên tắc: `C:\Users\VoTuan\.claude\principles\code-architecture-principles.md`. User tự commit — **toàn bộ chat này CHƯA commit**.

## 0. Trạng thái

| Pet | Code | Test | Play test level | Ghi chú |
|---|---|---|---|---|
| Frost Fox, Knight Slime | xong (commit b07916d1) | — | tạm ổn | — |
| Mushroom Buddy (Guard) | xong | Pet 73/73 | user test "ok", chưa chỉnh số | `hatOffset`, `capAimOffset`, `guardDistance` có thể cần tinh chỉnh |
| Mini Reaper (Soul Harvest) | xong (v4) | Pet 73/73; full 884/889 (5 fail GraphToMap có sẵn) | user: "tạm ổn" | **chờ texture riêng** (ChatGPT/Codex đang vẽ) |
| Dominance Dragon | chưa | | | pet tiếp theo |
| Red Phoenix | chưa | | | |

## 1. Đã làm trong chat

- **Mushroom:** nấm nhảy ra chắn giữa hero và quái bắn lén (`BeginGuard/BlockHit/EndGuard`), phồng mũ, đạn đập vào mũ (tia lửa, nảy, BLOCK), xẹp mượt rồi về. VFX `Mushroom_*`, script `scripts/mushroom_vfx_build.cs`.
- **Reaper:** phase đầu dịch chuyển tới từng quái (camera theo qua `PetEnterContext.Camera`), phóng tia, quái chết, hồn bị hút quấn quanh rồi truyền vào hero; phase 2+ bản gọn ~1.5s. VFX `Reaper_*` (trail dải hồn kiểu Qiqi + lửa ma trơi, aura 3 ngọn ma trơi), script `scripts/reaper_vfx_build.cs`.
- **Chung (dùng cho mọi pet):**
  - `PetDataSO.auraVfx / auraOffset` — aura luôn bật, con của visual (ẩn/lật/nảy theo pet), sorting bám pet mỗi frame (`AttachSorting`, dùng chung với trail).
  - `IPetActor.SetHidden`, `PetEnterContext.Camera` (LevelIntroFlow truyền camera).
  - `PetController.LateUpdate`: **pet bận thì không snap/follow** (giữ vị trí talent đặt). Bug v2 (dòng `if` dính comment → pet luôn bị kéo về) đã sửa.

## 2. Quy trình mới đã chốt: texture VFX vẽ riêng

- Khi cần texture đẹp hơn texture chung Epic Toon FX: Claude viết **brief** (tiếng Anh) + ảnh tham chiếu vào `docs/superpowers/vfx-briefs/<pet>/`, user đưa cho ChatGPT/Codex vẽ.
- Mẫu: `vfx-briefs/reaper/BRIEF_reaper_vfx_textures.md` (bối cảnh, vấn đề map sáng, quy tắc style: PNG trong suốt, luỹ thừa 2, greyscale lõi sáng + **viền tối** để nổi trên map sáng, sheet đều; bảng "dùng lúc nào/cảm giác gì"; từng file + checklist nền be `#E8E0C8` / navy `#2A2E3A`).
- Texture bàn giao vào `Assets/_Game/Textures/VFX/Pet/<Pet>/` đúng tên trong brief → Claude tạo material, sửa script build, dựng lại prefab, soi preview.

## 3. Việc tiếp theo (chat mới)

1. ✅ **ĐÃ GẮN 2026-11-20** bằng `scripts/reaper_vfx_textures.cs` (texture ở `Assets/_Game/Texture/VFX/Pet/Reaper/` — "Texture", không "s"): GhostFire/Smoke/SpiritBlend/Rune đổi texture, tất cả blend thường (Rune bỏ cộng sáng); sheet 2×2 cho Trail/GhostFire, Aura/WillOWisps, Soul/Wisp; material mới `M_Reaper_SoulRibbon` (trail của Trail/SoulRibbonDark + Aura/WillOWisps; Beam vẫn `M_Reaper_LineBlend` magic_line), `M_Reaper_SoulGlow` (con mới `Soul/SoulGlow` copy từ Rim, size 1.7, tím đậm, order Rim−1); Soul/Spirit màu trắng. Import: alphaIsTransparency, Clamp, max 512. **Chờ user soi preview/Play test.** Ghi chú cũ:
   **Gắn texture Reaper** khi user có: `reaper_ghostfire_2x2`, `reaper_soulribbon`, `reaper_soul` (+ `_glow`), `reaper_rune`, `reaper_smokepuff_2x2` → thay `M_Reaper_GhostFire` (candle_soft), `M_Reaper_LineBlend` (ribbon), `M_Reaper_SpiritBlend`, `M_Reaper_Rune`, `M_Reaper_Smoke`; sheet đổi 3×3 → 2×2 ở chỗ dùng ghostfire/smoke. **Nếu user đã chỉnh tay prefab `Reaper_*` thì không chạy lại cả script** — chỉ đổi material.
2. **Dominance Dragon** (GD: rống phá toàn bộ thùng nổ + −5 power mọi quái kể cả Boss, VFX + SFX rống từ mồm, VFX buff cho player; idle bay, `yawn` 30s; win ở skeleton riêng `dragon_win`). Quy trình: đọc code `DominanceDragonPetSO` + spine → brainstorm feeling với user → spec → code → **viết brief texture ngay từ đầu**.
3. Red Phoenix (Revive dang cánh phát sáng, player bay lên đứng dậy).
4. Còn mở: Mushroom chỉnh số sau Play test; minor review Mushroom (Summary_7 §4); Reaper phase 2 tia xuyên qua hero; art: event `hit` cho Reaper `move`, gộp `reaper_win` / `dragon_win`.

## 4. Lưu ý

- File đang sửa trong working tree **không phải của chat này**: `Pet_KnightSlime.asset`, `PlayerMovementController.cs`, `AudioManager.cs`, font, `Data/Editor/*`, `vHierarchy`, `ToonyTinyPeople/` — đừng đụng/hoàn tác.
- Scene `PetVfxPreview` đang gán Reaper, `killOffsets` (5.5,0)/(−6,0).
- Unity CLI khi Editor ở nền: `eval_file ... --detach` + `unity job wait <id> --json`; test full cũng `--detach`. Ảnh `capture_game_view` hay bị méo (Game view đổi tỉ lệ) → nhờ user soi bằng mắt.

## 5. Texture batch 2 — Common / Frost Fox / Slime / Mushroom (2026-11-20, chưa commit)

- Brief: `vfx-briefs/pets_batch2/BRIEF_pets_batch2_vfx_textures.md` (+ ref ảnh, sinh bằng `scripts/pets_batch2_make_refs.py`). Texture ở `Assets/_Game/Texture/VFX/Pet/{Common,FrostFox,Slime,Mushroom}/`.
- Gắn bằng `scripts/pets_batch2_vfx_textures.cs` (idempotent, không dựng lại prefab):
  - Material đổi texture + chuyển **blend thường**: `M_Frost_Sparkle`→pet_sparkle_2x2 (dùng chung mọi pet, kể cả Reaper), `M_Frost_Ring`+`M_Pet_RingThin`→pet_ring, `M_Pet_Star`→pet_star, `M_Frost_Snowflake`, `M_Frost_Mist`, `M_Pet_Drop`, `M_Pet_Bubble`, `M_Mushroom_{Leaf,Spore}`, `M_Mushroom_Dust`→reaper_smokepuff_2x2. Giữ cộng sáng: `M_Frost_Glow`, `M_Frost_Streak` (flash/tia).
  - Material mới: `M_Frost_Shield`, `M_Frost_Shard`, `M_Slime_Splash`.
  - Sheet 2×2 random cho mọi lớp dùng material dạng sheet (Leaves 3×3→2×2). Spore ×1.6 size, Drop ×1.4 (lớp nhỏ < 0.25). Mist alpha 0.75.
  - Lớp mới: `FrostFox_ShieldForm/Shell` (khiên pha lê, size 4.6, order 1 = trước hero), `FrostFox_ShieldComplete/ShellPop` (khiên phồng 1→1.3 rồi tan), `ShieldComplete/Shards` → mảnh băng; `Slime_Ripple/SplashCrown` (1.6) + `Slime_WinLand/SplashCrown` (2.2), tâm dời lên 0.36×size để đáy vũng chạm đất.
- **Chờ user soi:** độ che hero của Shell, vị trí đáy SplashCrown, sparkle viền tối có hợp Reaper không.

## 6. Dominance Dragon (2026-11-20, chưa commit, chưa Play test)

- Spec `specs/2026-11-20-dominance-dragon-roar-feeling-design.md`; brief texture `vfx-briefs/dragon/` (6 texture đã về, ở `Texture/VFX/Pet/Dragon/`).
- Code:
  - `DominanceDragonPetSO.cs`: talent viết lại — phase đầu bay lên `standOffset` → gồng (`chargeVfx` ở miệng) → hit (fallback 0.33s): `roarBurstVfx` + 3 `roarWaveVfx` bay về mục tiêu xa nhất + `waveRingVfx`; mục tiêu trúng theo `DragonMath.HitDelay` (khoảng cách) trong `waveTravelDuration`, camera `FocusWorldPositionAsync` cùng lúc → về camera, buff hero, bay về. Phase 2+: tại chỗ, 1 sóng, `quickWaveDuration`. Quái trúng: −Power + `ShowEnemyLoss` + `debuffVfx` + `PlayHitFeedbackAsync`. Class hình ảnh `DragonRoarVfx` (dùng chung với preview).
  - `DragonMath` (+ `HitDelay`, `FarthestIndex`, `StandPoint`) ở `MiniReaperTargeting.cs`, 3 test mới.
  - **Chung:** `PetDataSO.winVisualPrefab / winVfx / winVfxOffset`; `PetController.UseWinVisual` đổi sang visual win lúc `LevelCompleteEvent`, trả lại ở `BeginRun` (Reaper dùng lại được với `reaper_win`).
  - `PetVfxPreviewer`: thêm Dragon (2 phase, không camera) + preview visual win.
- Khác spec: bị huỷ giữa chừng thì KHÔNG áp nốt −Power (huỷ = Restart/thoát level, level reset).
- Asset/VFX: script `scripts/dragon_vfx_build.cs` (dùng texture thật nếu có, không thì tạm) → `Prefabs/Pet/Vfx/Dragon_{Aura,Trail,Charge,RoarBurst,RoarWave,WaveRing,Debuff,PlayerBuff,WinRock}`, material `M_Dragon_*`, prefab `Prefabs/Pet/Pet_DominanceDragon_Win` (copy visual chính, SkeletonData `dragon_win`, anim `animation`). `mouthOffset` đo tự động từ khung đầu `dragon_head_roar` (0.14, −0.14). SFX tạm `sfx_Male_Boss_Roar`, rung Heavy, shake HeavyHit.
- Test: full EditMode 893/898 (5 fail GraphToMap có sẵn), Dragon 3/3.
- Cần soi: vị trí miệng, `standOffset`, `winVfxOffset` (chỗ guitar), độ to sóng (`waveScale`), Debuff trên đầu quái/Boss, sorting khi bay lên trước hero.

### Dragon v2 (góp ý 1: camera về nhanh chóng mặt, camera đầu chưa "đã", trail tối/khói đen)
- `CameraController` (chung): overload `FocusWorldPositionAsync(..., Ease, ct)`, `ReturnToFollowAsync(duration, Ease, ct)`; mới `ZoomToAsync(multiplier, duration, ease, ct)` / `RestoreZoomAsync(...)` (zoom tạm cho skill, base lưu `_skillZoomBaseSize`, `ResetCamera` xoá).
- Nhịp camera phase đầu (số chỉnh ở asset, mục "Camera phase đầu"): bay lên + camera lại gần rồng ×0.82 (0.45s InOutSine) → gồng → rống: giật ra ×1.15 (0.22s OutBack) + shake, lia theo sóng InOutSine → dừng 0.4s xem kết quả → về 0.85s InOutSine + trả zoom → buff hero → rồng bay về.
- Trail: bỏ khói, lửa nhỏ vàng-cam 9/s + tàn lửa + lấp lánh vàng nhạt; khói RoarBurst đổi sang kem sáng. Build script chạy lại (prefab Dragon_* ghi đè, GUID giữ).
- Test 893/898 (5 GraphToMap có sẵn).
- v3: trail rõ hơn (lửa 16/s size 0.42–0.62, tàn lửa 20/s, lấp lánh 14/s); camera về 1.3s (asset + default).

## 7. Red Phoenix — Rebirth (2026-11-20, chưa commit, chưa Play test)

- Spec `specs/2026-11-20-red-phoenix-rebirth-feeling-design.md`; brief `vfx-briefs/phoenix/` (5 texture đã về, `Texture/VFX/Pet/Phoenix/`).
- Code:
  - Interface mới `IPetReviveShow` + `PetReviveContext` (player, camera); `PetRun.GetReviveShow()`.
  - `RedPhoenixPetSO.cs`: `RedPhoenixTalent` implement `IPetReviveShow`: timeScale 0.7 → bay tới trên đầu hero + camera Focus/Zoom ×0.75 → lông lửa rơi → anim `revive` (hit fallback 0.5) → Rebirth VFX + nâng hero `liftHeight` 1.2 → `revive()` + Revived VFX (crest) + timeScale 1 + camera bung ×1.05 → hero đáp + Land VFX, camera về 1.1s InOutSine + trả zoom. `PhoenixMath.LiftAt/DropAt` (test). Class hình ảnh `PhoenixRebirthVfx` (dùng chung preview).
  - `PetController.PlayReviveAsync(camera, ct, onHit)`: có `IPetReviveShow` thì chạy (busy), đảm bảo `onHit` đúng 1 lần, lỗi không phải huỷ thì vẫn hồi sinh ở cuối; không có → anim revive cũ. `ReviveFlow` truyền `_cameraController`.
  - `PlayerController.SetVisualLift(height)`: chỉ dịch `modelFrame` (0 = trả về).
  - `PetVfxPreviewer`: thêm Phoenix (hero giả die → nâng → đáp).
- VFX: `scripts/phoenix_vfx_build.cs` → `Phoenix_{Aura,Trail,Gather,FeatherRain,Rebirth,Revived,Land}`, material `M_Phoenix_*` (lửa/tàn lửa/khói dùng lại `M_Dragon_*`).
- Test: full 895/900 (5 GraphToMap có sẵn), Phoenix 3/3.
- Cần soi: vị trí cánh lửa (y 2.6 từ chân) so với hero đang nâng, độ che hero của cột sáng/cánh, thời lượng thực (~3s vì chậm 0.7), timeScale trả đúng nếu popup bật ngay sau.

### Phoenix — chỉnh độ cao, lông lửa và nhịp hiện Power (2026-11-20)

- `Pet_RedPhoenix.asset` / `RedPhoenixPetSO.cs`: `Hover Offset Y` từ `4.6` lên `5.6` so với chân hero. Tạo `Phoenix_FeatherRain` từ vị trí pet khi đến điểm bay, với `Feather Rain Offset Y = -1.4` để bù emitter `Feathers` đã nằm cao `2.4` trong prefab. Tâm phát lông ở khoảng `1.0` đơn vị trên gốc pet. `PetVfxPreviewer.cs` dùng cùng điểm phát.
- `PetController.cs` truyền vị trí đi theo hero vào `PetReviveContext` trong `PetEnterContext.cs`. `IPetActor.PlayMoveLoop` trong `PetInterfaces.cs` dùng lại anim `fly`. Sau khi hero đáp, talent chờ pet thực sự bay về vị trí đó và camera về follow rồi mới hoàn tất.
- `ReviveFlow.cs` ẩn Power đầu màn diễn. Hero vẫn đứng dậy và nhận Power ở nhịp hồi sinh. `PlayerController.cs` hoãn tween hiển thị cho đến khi Power hiện lại, rồi `ReviveFlow` bật VFX Power và popup `+N`. Khi Restart/huỷ, `finally` trả quyền hiển thị về trạng thái bình thường và cập nhật số ngay. Lớp ẩn Power của Relic Intro vẫn có hiệu lực riêng.
- Kiểm tra: compile `Assembly-CSharp` và `Assembly-CSharp-Editor` bằng Roslyn của Unity thành công. EditMode chưa chạy được vì project đang bị Unity khóa và CLI không kết nối được với Editor.
- Play test trong level: nhìn được pet ở đầu khung hình, lông phát từ pet, Power và `+N` chỉ xuất hiện sau khi pet bay về. Thử Restart giữa màn hồi sinh và hồi sinh thường qua popup.

### Rà soát pet — sửa aura, dọn pool và hủy hồi sinh

- `MushroomBuddyPetSO.cs` dùng `guardAuraVfx` cho lúc chắn đạn. `Pet_MushroomBuddy.asset` chuyển reference `Mushroom_GuardAura` sang field mới, và script `mushroom_vfx_build.cs` ghi vào cùng field khi dựng lại asset.
- `ObjectPool.cs` nhận diện object Unity đã bị hủy trước khi gọi callback dọn hoặc lấy `gameObject`. Dọn popup pet lúc thoát scene không truy cập lại component đã bị hủy.
- Restart/Home dùng các luồng chuyển màn hiện có. `ReviveFlow.cs` chuyển cancellation về `GameManager.cs`, nơi kiểm tra lại flow token trước khi bật countdown. `finally` vẫn khôi phục hiển thị Power và kết thúc trạng thái revive.
- Kiểm tra: reference aura khớp GUID và fileID của prefab. Compile runtime và Editor thành công. Unity CLI chưa chạy được EditMode vì project đang bị khóa và CLI chưa kết nối được với Editor.
- Play test: cho Mushroom chắn đạn để xem aura trên mũ, thoát Play Mode sau khi popup pet đã xuất hiện, thử Restart và Home khi HUD mở lại trong màn hồi sinh Phoenix. Trong lượt chơi tiếp theo, kiểm tra đồng hồ bắt đầu theo cấu hình level.
