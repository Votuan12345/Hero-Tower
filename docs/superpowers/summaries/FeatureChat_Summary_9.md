# Feature Chat Summary 9 — Bàn giao chat polish pet (texture riêng + Dragon + Phoenix)

Chat 2026-11-20 → 11-23, nhánh `relic-system`. **Đọc file này trước khi làm tiếp pet / VFX pet.** Chi tiết từng bước: `FeatureChat_Summary_8.md` §5–7 (texture batch 2, Dragon, Phoenix); Mushroom/Reaper: `_7`; khung VFX pet: `_6`; hook/kiến trúc pet: `_4`.

Nguyên tắc code: `C:\Users\VoTuan\.claude\principles\code-architecture-principles.md`. User tự commit.

## 0. Trạng thái

- **Toàn bộ code + asset của chat này đã được user commit ở `4e9f491f` "Update Vfx Pet, logic Pet, Shop"** (gồm cả Shop popup làm ở session riêng). Working tree còn lại chỉ là thay đổi của user (displayName pet rút gọn "Dragon"/"Phoenix", font, Data/Editor, URP…) — không phải của chat này.
- `docs/superpowers` (brief, spec, script, summary) có thể chưa commit — kiểm tra `git status docs`.
- Test EditMode lần cuối: **895/900** (5 fail GraphToMap có sẵn, không liên quan).

| Pet | VFX/feeling | Texture riêng | Play test |
|---|---|---|---|
| Frost Fox | xong | batch 2 (snowflake/shield/shard/mist) | soi preview, chưa test lại sau texture mới |
| Knight Slime | xong | batch 2 (drop/bubble/splash) | như trên |
| Mushroom Buddy | xong | batch 2 (leaf/spore; dust = reaper_smokepuff) | như trên |
| Mini Reaper | xong | bộ Reaper (ghostfire/ribbon/soul/rune/smoke) | user "ok" |
| Dominance Dragon | xong v3 | bộ Dragon (6 file) | user đã test, chỉnh camera/trail 2 vòng |
| Red Phoenix | xong + chỉnh sau góp ý | bộ Phoenix (5 file) | user đang test |

## 1. Quy trình texture VFX (đã chạy 4 lượt, user rất hài lòng)

1. Claude viết brief tiếng Anh + ảnh tham chiếu sinh bằng Python (PIL) vào `docs/superpowers/vfx-briefs/<pet>/`: `ref_approved_style_*` (bộ đã duyệt), art atlas, palette, storyboard, layout guide (phác thảo thô). Script sinh ref: `scripts/pets_batch2_make_refs.py`, `dragon_make_refs.py`, `phoenix_make_refs.py`.
2. **Đặt texture trước khi code** (user nhờ ChatGPT vẽ, lâu) — user muốn Claude order sớm.
3. User bỏ PNG vào `Assets/_Game/Texture/VFX/Pet/<Pet>/` (chú ý: **"Texture"**, không "Textures").
4. Quy tắc style: greyscale (trừ file COLOR), lõi sáng + **viền tối**, PNG trong suốt luỹ thừa 2, sheet `_2x2`; material **alpha blend** (cộng sáng mất trên map be). Import: alphaIsTransparency, Clamp, tắt mipmap, max 512.
5. Gắn: script eval idempotent. Build script mới (`dragon_vfx_build.cs`, `phoenix_vfx_build.cs`) tự dùng texture thật nếu có, không thì texture tạm. Prefab user đã chỉnh tay → chỉ đổi material (như `reaper_vfx_textures.cs`, `pets_batch2_vfx_textures.cs`), **không chạy lại cả build script**.

## 2. Hạ tầng chung thêm trong chat

- `PetDataSO.winVisualPrefab / winVfx / winVfxOffset` + `PetController.UseWinVisual` — thắng thì đổi sang skeleton win riêng (Dragon dùng `Pet_DominanceDragon_Win`, Reaper có `reaper_win` dùng lại được).
- `CameraController`: overload `FocusWorldPositionAsync(..., Ease, ct)`, `ReturnToFollowAsync(duration, Ease, ct)`; `ZoomToAsync(multiplier, duration, ease, ct)` / `RestoreZoomAsync(...)` (zoom tạm cho skill, `ResetCamera` xoá).
- `IPetReviveShow` + `PetReviveContext`, `PetRun.GetReviveShow()`; `PetController.PlayReviveAsync(camera, ct, onHit)` đảm bảo hồi sinh đúng 1 lần (lỗi không phải huỷ vẫn hồi sinh ở cuối).
- `PlayerController.SetVisualLift(height)` (chỉ dịch `modelFrame`), `SetPetRevivePowerHidden(...)` (ẩn số Power lúc phượng hoàng diễn, hiện + tween sau khi bay về).
- `PetVfxPreviewer` (scene `PetVfxPreview`): preview được Dragon (2 phase + win visual) và Phoenix (hero giả die → nâng → đáp).

## 3. Dragon — thông số chốt (asset `Pet_DominanceDragon`)

Camera phase đầu: lại gần ×0.82 (0.45s) → rống giật ra ×1.15 (OutBack) + shake → lia theo sóng InOutSine → dừng 0.4s → về **1.3s** InOutSine + trả zoom. Trail: lửa 16/s, tàn lửa 20/s, lấp lánh 14/s, **không khói** (user chê khói đen; khói RoarBurst đổi kem sáng). SFX tạm `sfx_Male_Boss_Roar`. Mouth offset đo tự động (0.14, −0.14).

## 4. Phoenix — thông số chốt (asset `Pet_RedPhoenix`)

`hoverOffset` (0, **5.6**) (user nâng 2 lần: 2.6 → 4.6 → 5.6); lông lửa rơi **từ phượng hoàng** (`featherRainOffset` (0, −1.4)); số Power của player ẩn trong lúc diễn, hiện lại + tween sau khi phượng hoàng bay về; timeScale 0.7 lúc diễn; camera zoom ×0.75, về 1.1s.

## 5. Việc còn mở

1. Play test lại Fox/Slime/Mushroom với texture batch 2 (shield che hero? đáy SplashCrown? sparkle viền tối hợp chưa?).
2. Phoenix: user đang Play test sau chỉnh hover/power/feather — chờ góp ý.
3. Dragon: SFX rống riêng; art event `hit` cho roar; `winVfxOffset` khớp guitar.
4. Reaper: art event `hit` cho `move`; có thể gắn `winVisualPrefab` = `reaper_win`.
5. Mushroom chỉnh số sau Play test (Summary_7 §4).
6. Trước build: bỏ `Hero_Test` (memory hero-skin-system).

## 6. Lưu ý kỹ thuật

- Unity CLI: `unity command eval_file <file> --detach` + `unity job wait <id> --json`; `unity status --until-ready` trước khi chạy; `recompile` hay timeout 30s → chờ status rồi chạy tiếp. Script eval không dùng `using`, tránh trùng tên biến (`s`) trong scope.
- Bash heredoc dài chứa `'''` hỏng → ghi script Python ra file trong scratchpad rồi chạy.
- `capture_game_view` méo tỉ lệ → nhờ user soi bằng mắt.
