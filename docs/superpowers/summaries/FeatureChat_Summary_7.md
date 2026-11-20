# Feature Chat Summary 7 — Mushroom Buddy (Guard feeling)

Session 2026-11-20, nhánh `relic-system`. Nối tiếp `FeatureChat_Summary_6.md` (khung VFX pet, Fox, Slime). **Chưa commit** — user tự commit.

Spec `specs/2026-11-20-mushroom-guard-feeling-design.md`, plan `plans/2026-11-20-mushroom-guard-feeling.md`.

## 0. Trạng thái

| Phần | Code | Test | Soi preview | Play test level |
|---|---|---|---|---|
| Guard (nhảy ra chắn, phồng mũ, đạn vào mũ, nảy, xẹp, về) | xong | Pet 68/68; full 879/884 (5 fail GraphToMap có sẵn) | có (montage) — vị trí aura/impact cần user soi | chưa |
| Trail / Step / WinLand nấm | xong | — | có | chưa |

## 1. Luồng (PlayerRangeAttackState → PetController)

- `BeginGuard(vị trí quái)` chỉ khi có ≥1 quái thức: phía = quái gần nhất (`MushroomGuardMath.GuardSide`), điểm đứng = player ± `guardDistance`; nấm bận, nhảy `PetArc` (`guardHopHeight/Duration`, anim walk) → đáp: `landVfx` + `protect` (giữ khung cuối = mũ phồng) + `auraVfx` bám bone `hatBone` + `hatOffset`. Trả **điểm nhắm** = spot + (`capAimOffset.x`×phía, `capAimOffset.y`); `GuardGround` = spot (quái FaceTarget / VFX đất).
- `BlockHit(từ quái)`: đang nhảy thì snap + phồng ngay; `impactVfx` tại mũ, trục +X = hướng văng (ngược đạn); `protectFeedback`; popup BLOCK tại mũ; nảy visual (`bounceScale/Duration/Knockback`).
- `EndGuard()` (trong `finally`): đã đáp → tắt aura, idle `MixDuration = deflateDuration` (xẹp), chờ rồi nhảy về; chưa đáp → nhảy thẳng về. `EndGuardNow` (BeginRun / LevelComplete / BeginGuard mới) cắt ngay, trả visual + busy.
- Pet khác có `IPetSneakShotGuard` (không phải Mushroom): hành vi cũ.

## 2. Asset / VFX

- `Pet_MushroomBuddy`: `anims.idle = idle`, `followOffset (-2.6, 0)`, `moveStepTimes [0.333, 0.667]`, `winStepTimes [0.2, 0.6]`, `hatOffset (0.6, 0)` (bone hat trục X hướng lên, đơn vị skeleton đã scale), `protectFeedback.vibrate = true`.
- Prefab `Prefabs/Pet/Vfx/Mushroom_{Trail,Step,GuardLand,GuardAura,GuardImpact,WinLand}`, material `M_Mushroom_{Leaf,Dust,Spore}` (leaf_3x3 / cloud_2x2_soft dùng Texture Sheet random frame).
- Script `docs/superpowers/scripts/mushroom_vfx_build.cs` — **chạy lại sẽ ghi đè prefab Mushroom_***; nếu user đã chỉnh tay thì KHÔNG chạy lại.
- Preview: `PetVfxPreview` đang gán pet Mushroom + `previewBullet = Slime_Orb`; ảnh `testing/mushroom_vfx_preview.png`.

## 3. Mẹo CLI (mới)

- Editor ở nền / bận → `eval_file` báo "Main thread operation timed out after 5000ms" kể cả script rỗng. Dùng **`--detach`** rồi `unity job wait <id> --json` — chạy ổn. Full EditMode cũng chạy `--detach` (~vài phút).
- `capture_game_view --save_path` tương đối **Assets/** (tạo `Assets/Temp`) → dùng base64 (`--result-only`, key `base64`). Sau `editor_focus` Game view có thể đổi tỉ lệ → ảnh méo.

## 4. Còn mở

1. **User soi preview / Play test:** vị trí quầng sáng + tia lửa trên mũ (`hatOffset`), độ lớn aura, điểm đạn nhắm `capAimOffset`, `guardDistance` (mũ phồng che hero), phòng có quái bắn lén 1 phía / 2 phía / quái sát, Restart giữa lúc chắn.
2. Minor deferred (review): đạn bay tới sau LevelComplete chạy Protect đè Win (đường cũ); aura không dọn trong OnDestroy; snap phase giữa lúc nhảy bị arc ghi đè; vài list nhỏ mỗi lần bắn lén; preview nảy lệch nếu stagger < bounce; chưa test 2 quái cách đều.
3. Luật: vẫn chỉ chặn đòn **bắn lén** (GD ghi "toàn bộ đạn" — để user quyết).
4. Pet tiếp: Mini Reaper (move làm Dominance, hit delay tạm) → Dragon → Phoenix.

---

# Phần 2 — Mini Reaper (Soul Harvest feeling)

Spec `specs/2026-11-20-mini-reaper-harvest-feeling-design.md`. **Chưa commit.** Test: Pet 73/73; full 884/889 (5 fail GraphToMap có sẵn). Preview `testing/reaper_vfx_preview.png` (ảnh méo do Game view; dummy quái nằm ngoài khung). **Chưa Play test level.**

## Luồng
- **Phase đầu** (`RunFullAsync`): summon (hào quang + rune) → khói, ẩn → mỗi quái (Pick, gần player trước): camera `FocusWorldPositionAsync` giữa Reaper–quái → Reaper hiện tại `ReaperMath.StandPoint` (quái ± StopOffset + `standDistance`, cao `standHeight`) → anim `move` (= Dominance, hit fallback 0.3s) → lúc hit: beam + hit VFX + `PlayHitFeedbackAsync` + `skillFeedback` (rung, LightHit) → `PlayDieAsync` + `OnDefeated`; hồn bốc lên rồi bị hút, quấn quanh Reaper → khói, ẩn → quái kế. Về: camera `ReturnToFollowAsync`, Reaper hiện ở chỗ cũ, hồn lần lượt bay cong vào hero (transfer) → cộng điểm + popup.
- **Phase 2+** (`RunQuickAsync`, ~1.5s): tại chỗ, lúc hit phóng beam so le tới từng quái, quái chết cùng lúc, hồn bay cong về hero.
- Huỷ: `finally` hiện lại Reaper, xoá hồn; không cộng điểm.

## Thay đổi chung
- `PetEnterContext.Camera` (FromMap nhận camera; `LevelIntroFlow` truyền `_cameraController`).
- `IPetActor.SetHidden` (bật/tắt visual + tắt trail; `BeginRun` hiện lại).
- **PetController.LateUpdate: pet bận thì KHÔNG snap/follow** (trước: vẫn snap khi xa > snapDistance lúc bận). Hết bận mà xa → snap. Cần để ý RewardRoomInteraction (`MoveToGuardPosition`) khi Play test.
- `MiniReaperPetSO`: bỏ `soulFlyDuration`; thêm ô §4 spec; `ReaperMath` (test), `ReaperHarvestVfx`.
- Script `scripts/reaper_vfx_build.cs` → `Reaper_{Trail,Summon,Vanish,Beam,Hit,Soul,Transfer}` + `M_Reaper_{Smoke,Spirit,Rune,Line}`; asset: followOffset (-2.4, 0.6), trail, VFX, skillFeedback rung + LightHit. Beam: con `Core` (alignment Local) kéo dài theo khoảng cách.

## Cần soi / còn mở
1. Play test: level ≥3 quái, quái tầng khác (sorting Reaper bám hero), chỉ 1–2 quái, phase 2, Restart giữa lúc diễn; độ dài phase đầu (summonDuration, cameraMoveDuration, perEnemyGap).
2. Phase 2: Reaper đứng sau hero nên beam đi xuyên qua hero — có thể cho Reaper bay lên trước hoặc đổi gốc beam.
3. Art: event `hit` cho `move`, gộp win `reaper_win`.

## Reaper v2 (sau góp ý user 2026-11-20)
- User: trail nhạt (so với Cáo), muốn aura pet xịn sau lưng; lúc lấy hồn chỉ thấy khói gần quái; hồn trắng xoá trên map sáng.
- Sửa: **aura chung** `PetDataSO.auraVfx/auraOffset` (con của visual → ẩn/lật/nảy theo pet; sorting bám pet mỗi frame qua `AttachSorting`, dùng chung cho trail). Prefab mới `Reaper_Aura` (quầng tím đậm, lửa tím blend thường, lấp lánh + hồn nhỏ xoay quanh).
- `Reaper_Trail` dày như Cáo (lửa tím 24/s, khói, luồng hồn, lấp lánh 30/s), sau lưng. `Reaper_Vanish` chỉ còn chớp + vòng + ít khói (không che Reaper). `Reaper_Beam` dày hơn, thêm lớp tím đậm blend thường. `Reaper_Hit` thêm cột sáng tím + chớp tối. `Reaper_Soul`: mặt quỷ `M_Reaper_SpiritBlend` (blend thường) + quầng tím đậm → thấy trên map sáng.
- Asset: `standDistance` 2.5, `standHeight` 1.2, `auraOffset` (0, 1.2), `trailOffset` (0, 0.9). Material mới `M_Reaper_{SpiritBlend,GlowDark,Flame,LineBlend}`.
- Preview scene: `killOffsets` đổi thành (5.5,0) / (−6,0) — ảnh CLI vẫn méo, chưa soi được lúc lấy hồn → **user Play test**.

## Reaper v3 (góp ý 2 — 2026-11-20)
- **BUG (do mình, đã sửa):** ở v2 lúc xoá 1 dòng comment trong `PetController.LateUpdate`, dòng `if (!_busy.IsBusy)` bị dính vào cuối comment → pet LUÔN bị snap/follow về player kể cả lúc bận → Reaper không dịch chuyển được, Nấm chắn đạn cũng bị kéo. Đã tách lại dòng.
- Aura: bỏ quầng glow3 + lửa; chỉ còn **đốm ma trơi** (`magic_orb` cộng sáng, 2–3 đốm bay quanh, đuôi ribbon ngắn, noise) + lấp lánh nhỏ.
- Trail kiểu Qiqi: **dải hồn ribbon** uốn lượn (Trails module, renderMode None, noise) — lớp tím đậm blend thường (`M_Reaper_LineBlend`) + lớp sáng cộng (`M_Frost_Streak`) + đốm hồn. Bỏ lửa `fire_soft` (bị ra màu nâu); xoá `M_Reaper_Flame`.

## Reaper v4 (góp ý 3)
- User: trail chỉ thấy vệt trắng/tím mảnh, aura là "ô trắng chạy quanh" (magic_orb cộng sáng → trắng trên map sáng), pet nhỏ khó để ý.
- Aura: 3 **ngọn ma trơi** `candle_soft` (sheet 3×3, blend thường, tím đậm `M_Reaper_GhostFire`) to 0.75–0.9, bay quanh (orbit + noise), phình nhẹ, đuôi ribbon tím đậm; lấp lánh tím nhạt.
- Trail: dải hồn tím đậm to (0.7–0.9) + dải sáng mảnh + **lửa ma trơi bốc lên** 16/s + lấp lánh tím nhạt. Bỏ `M_Reaper_Wisp` (magic_orb).
