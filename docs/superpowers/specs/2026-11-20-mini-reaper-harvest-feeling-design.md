# Mini Reaper — Soul Harvest feeling (design)

Ngày 2026-11-20, nhánh `relic-system`. Nối tiếp `summaries/FeatureChat_Summary_7.md` (Mushroom) và `_6` (khung VFX pet).

## 1. Mục đích

Mini Reaper là pet cao cấp (mua tiền thật): talent "giết ngay 3 quái gần nhất khi vào trận, cộng điểm cho player". Hiện tại 3 quái chết cùng lúc sau 0.3s, linh hồn bay thẳng về hero; quái ở xa / tầng khác thì người chơi **không thấy quái nào chết, chết ra sao**. Mục tiêu: người chơi **tận mắt thấy từng con bị tử thần lấy hồn** (GD: "toả tia sáng tím, biến 3 quái thành luồng sáng tím bay về phía người chơi").

Không đổi luật: chọn quái (`MiniReaperTargeting.Pick`, trừ Boss/Bomber), điểm cộng = tổng power, chạy mọi phase.

## 2. Hiện trạng

- `MiniReaperTalent.RunAsync`: FaceTarget quái đầu → `PlayAnimAsync(Skill)` (= `move`, hit fallback 0.3s) → cùng lúc `PlayDieAsync` + `OnDefeated` + `PetVfx.FlyAsync(soulVfx)` thẳng về hero → `SetPower` + popup.
- Spine `reaper_1`: chỉ `idle` (1.333s), `move` (0.667s), không event, không bone lưỡi hái. Win ở skeleton riêng `reaper_win` → ô `win` trống (chờ art gộp, ngoài phạm vi).
- Asset `Pet_MiniReaper`: `followOffset` mặc định, chưa có VFX nào.
- Gọi từ `LevelIntroFlow.RunPetEnterTalentAsync` lúc input/HUD đang khoá (PreGameplay) → camera rảnh để dùng.

## 3. Phương án đã chọn

- **Phase đầu — diễn đầy đủ (user chọn):** Reaper **dịch chuyển tức thời** tới từng quái (khói tím biến mất/hiện ra), camera lướt theo, lấy hồn từng con, rồi về truyền hồn cho hero. Bay thật tới quái bị loại (xuyên tường/sàn khi khác tầng, lâu hơn).
- **Phase 2+ — bản gọn (~1.5s, user chọn):** không lướt camera; Reaper tại chỗ phóng luồng sáng tím tới các quái (kể cả ngoài màn hình), quái chết cùng lúc, hồn bay cong về hero.
- Camera đi qua `PetEnterContext.Camera` (CameraController, có thể null → bỏ phần camera). Không dùng `.Instance`.

Hướng phụ thuộc: `LevelIntroFlow → PetController.RunEnterTalentAsync → MiniReaperTalent → IPetActor / CameraController / EnemyEntity / ReaperHarvestVfx`. Không chạm UI.

## 4. Luồng

### Phase đầu (`ctx.IsFirstPhase`)
1. **Gọi lực:** Reaper quay về quái đầu, `summonVfx` (hào quang tím bùng) tại Reaper, chờ `summonDuration` (0.4s) → `vanishVfx` (khói tím) + ẩn Reaper.
2. **Mỗi quái** (theo thứ tự Pick = gần player trước):
   - điểm đứng = quái ± (`StopOffset` + `standDistance`) về phía player (x), + `standHeight` (Reaper bay); camera `FocusWorldPositionAsync(điểm giữa Reaper–quái, cameraMoveDuration 0.35)`;
   - Reaper đặt tại điểm đứng, hiện ra + `vanishVfx`, quay mặt về quái;
   - `PlayAnimAsync(Skill)` (move = Dominance; hit = `skillFeedback` fallback delay, sẵn event `hit` khi art thêm): lúc hit → `beamVfx` (luồng tím kéo từ Reaper tới `GetAttackTargetPosition()` quái) + `hitVfx` tại quái + `enemy.PlayHitFeedbackAsync` (chớp + tiếng) + `skillFeedback` (camera giật nhẹ) → `PlayDieAsync` + `OnDefeated`;
   - đồng thời **hồn bốc lên** (`soulVfx` bay lên `soulRiseHeight` trong `soulRiseDuration`) rồi **bị hút** về Reaper và **quấn quanh** Reaper (`orbitRadius`) cho tới cuối;
   - chờ `perEnemyGap` → `vanishVfx` + ẩn → quái kế.
3. **Về:** Reaper hiện lại ở vị trí follow + `vanishVfx`; camera `ReturnToFollowAsync`; các hồn đang quấn lần lượt bay cong (`PetArc`, `soulArcHeight`, `soulFlySpeed`, trần `soulMaxFlyTime`, so le `soulStagger`) vào tâm hero → mỗi hồn tới: `transferVfx` trên hero; hồn cuối tới → `SetPower(+tổng)` + popup **+N**.

### Phase 2+
FaceTarget quái đầu → `PlayAnimAsync(Skill)`; lúc hit: `beamVfx` tới từng quái (so le `soulStagger`) + `hitVfx` + chết; hồn bay cong từ quái về hero (không quấn) → `transferVfx` → cộng điểm + popup.

### Huỷ (Restart / thoát level)
`finally`: hiện lại Reaper, huỷ mọi hồn đang bay/quấn. Không cộng điểm nếu chưa tới bước cộng (lượt chơi bị reset). Camera do flow restart lo.

## 5. Thay đổi code

| File | Thay đổi |
|---|---|
| `PetEnterContext.cs` | Thêm `CameraController Camera` (tham số `FromMap`, getter-only). |
| `LevelIntroFlow.cs` | Truyền `_cameraController` vào `FromMap`. |
| `PetInterfaces.cs` (`IPetActor`) | `void SetHidden(bool hidden)`. |
| `PetController.cs` | `SetHidden`: bật/tắt `_visual` + trail; `BeginRun` luôn hiện lại. |
| `Talents/MiniReaperPetSO.cs` | Ô chỉnh §4 (thay `soulFlyDuration` bằng speed/trần — giữ field cũ nếu prefab/SO tham chiếu); `MiniReaperTalent` tách `RunFullAsync` / `RunQuickAsync`; class thuần **`ReaperHarvestVfx`** (beam, hit, vanish, hồn bốc lên/quấn/bay cong, transfer) dùng chung preview; hàm thuần **`ReaperMath.StandPoint(enemyPos, playerX, stopOffset, standDistance, standHeight)`** + **`ReaperMath.OrbitOffset(index, count, time, radius)`**. |
| `PetVfxPreviewer.cs` | Kịch bản Reaper: quái giả (hero skeleton nhuộm tối) ở `killOffsets`, chạy bản đầy đủ (không camera) rồi bản gọn. |
| Asset + script | `docs/superpowers/scripts/reaper_vfx_build.cs` dựng `Prefabs/Pet/Vfx/Reaper_{Trail,Summon,Vanish,Beam,Hit,Soul,Transfer}` (tím `#9B4DFF` / hồng tím / trắng), gán SO; `followOffset`, `moveAnimSpeed`. |

## 6. VFX

- **Trail:** khói tím mỏng + đốm sáng tím trôi sau vạt áo.
- **Summon:** vòng tím loé + tia sáng toả + khói tím cuộn lên.
- **Vanish:** cụm khói tím phụt + vài đốm sáng (dùng cả lúc biến và hiện).
- **Beam:** dải sáng tím kéo dài theo trục +X (scale X = khoảng cách), lõi trắng, tắt dần ~0.3s.
- **Hit:** chớp tím + vòng sóng + mảnh sáng.
- **Soul:** đốm hồn trắng-tím có đuôi (World trail), loop.
- **Transfer:** chớp tím trên hero + vòng sáng thu vào + lấp lánh.

## 7. Giữ nguyên hành vi

Chọn quái, điểm, `OnDefeated` (event + relic kill), chạy mọi phase. Khác biệt có chủ đích: quái chết **lần lượt** ở phase đầu (trước: cùng lúc), thời gian talent phase đầu ~4–5s (các mốc là ô chỉnh), Reaper rời vị trí follow / ẩn trong lúc diễn, camera di chuyển.

## 8. Kiểm tra

- EditMode: `ReaperMath.StandPoint` (player trái/phải, StopOffset), `OrbitOffset` (bán kính, chia đều góc); test Pet + `PetTalentTests` hiện có vẫn pass.
- Preview `PetVfxPreview` kịch bản Reaper.
- Play test (user): level có 3+ quái gần / quái tầng khác / chỉ 1–2 quái / phase 2; Restart giữa lúc diễn; sorting Reaper khi đứng cạnh quái tầng khác.

## 9. Để builder tự quyết

Số liệu mặc định, màu, thứ tự so le — chỉnh theo preview; user tinh chỉnh tay sau.
