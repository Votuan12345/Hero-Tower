# Architecture Refactor Summary 2 — Hero Tower

Session 2026-11-04 → 2026-11-05, branch `relic-system`. Nối tiếp `ArchitectureRefactor_Summary_1.md` (bước 1 → 3b-1; mục 3 của file đó cũng đã ghi chi tiết 3b-2 → 3d-2). **Đọc file này trước khi tiếp tục refactor.**

**Chưa commit:** toàn bộ 3a → 3d-2 (user tự commit). Nguyên tắc chung: `C:\Users\VoTuan\.claude\principles\code-architecture-principles.md`.

## 0. Quy trình đã dùng (giữ nguyên)

Phân tích (vị trí → nguyên nhân → hậu quả) → 2–3 phương án → user chọn → spec ngắn → plan → code (Native, TDD với logic thuần) → compile + toàn bộ EditMode qua Unity CLI → báo file + checklist Play → user Play test. Tiếng Việt, comment tối thiểu, không `git add/commit`.

## 1. Đã làm trong session

| Bước | Nội dung | Trạng thái |
|---|---|---|
| 3b-2 | `GameplayHudGate` (khoá HUD theo lý do `[Flags]`), `IGameplayHudPresenter` (InGameUI), event `GameplayHudStateChangedEvent`, `LeverCameraFocusChangedEvent`; bỏ 41 lời gọi Gameplay → InGameUI | Play test OK |
| 3c-1 | `LevelRunState` (state lượt chơi run/phase, `TryWin/TryLose/TryBeginRevive`), `IsPlaying`; xoá `_enemyRemaining` | Play test OK |
| 3c-2 | `ReviveFlow` (gộp 2 `async void`, bắt OCE), `LevelTimeUpFlow`, `PhaseExitRevealFlow`, `RestartFlowCts()`; Win/Lose + vào phase giữ ở GameManager | **Chưa Play test** |
| 3d-1 | `ILevelLoadingPresenter` (UIManager), `IPhaseBannerPresenter` (PhaseStartBannerUI), `LevelIntroTutorials`; LevelTransitionFlow/LevelIntroFlow hết phụ thuộc UI; xoá 6 getter tutorial | **Chưa Play test** |
| 3d-2 | `CameraShakeRequestedEvent` (8 chỗ); feel DB / NodeEffectController / CameraController thành `[SerializeField]` trên PlayerController (scene đã copy + user Save) | **Chưa Play test** |

Kết quả: GameManager 1348 → **879 dòng**; EditMode **518/518**. Spec/plan trong `docs/superpowers/specs|plans/2026-11-04-*`, `2026-11-05-*`.

## 2. Bản đồ phụ thuộc hiện tại (cần biết khi sửa code)

- **Khoá HUD / booster:** chỉ qua `GameManager.Instance.HudGate.Lock/Unlock(HudLockReason.X)`. Không gọi InGameUI. Muốn thêm loại khoá → thêm giá trị enum + mask trong `GameplayHudGate`.
- **State lượt chơi:** `LevelRunState` (`_run` trong GameManager). Thắng/thua/revive qua `TryWin/TryLose/TryBeginRevive`; đọc `GameManager.IsLevelEnded`.
- **Gameplay cần chờ UI:** interface nhỏ trong `Gameplay/Level` (`IScreenFader`, `IRewardFlyPresenter`, `IGameplayHudPresenter`, `ILevelLoadingPresenter`, `IPhaseBannerPresenter`), UI tự đăng ký trong `UIManager.Awake`.
- **Rung camera:** `EventBus<CameraShakeRequestedEvent>.Raise(new CameraShakeRequestedEvent { Type = ... })`. **Không còn** `GameManager.PlayShake`.
- **Camera cho player:** `PlayerController.CameraController`. **Không còn** `GameManager.Instance.CameraController` (GameManager vẫn giữ field riêng cho intro/revive/cutscene).
- **Feel DB, NodeEffectController:** trên PlayerController.
- **Ads:** `GameManager.ShowAdsInter(placement)`, `LogRewardedAdCompleteForLevel` (ManagerAds gọi), `CurrentProgressLevelId` (AdsOfferManager) — **giữ nguyên, không đổi**.

## 3. Sự cố kỹ thuật gặp & cách xử lý

- File .cs mới import hỏng (MonoScript có nhưng không vào `sourceFiles` của Assembly-CSharp, CS0246 cả khi clean build) → `AssetDatabase.DeleteAsset` qua `eval_file`, chép lại file, Refresh. Kiểm bằng `CompilationPipeline.GetAssemblies()`.
- Editor ở nền → `recompile` trả kết quả cũ / eval timeout 5000 ms → nhờ user focus Unity, thử lại.
- 2 test `PowerBalancer.BalanceApplyTests` fail tạm thời do trạng thái Editor (Inspector) — tự hết.
- Mã hoá: có file không UTF-8 (`BombHazard.cs`), có file BOM + CRLF → sửa ở mức byte, giữ BOM/CRLF; Unity khoá file → ghi `r+b` có thử lại.
- Không viết `cat > file` không kèm heredoc trong Bash (treo chờ stdin).

## 4. Còn lại / tiếp theo

1. **Play test** 3c-2, 3d-1, 3d-2 (checklist trong các spec §6 / tin nhắn cuối từng bước), rồi **commit** để tách khỏi việc mới.
2. Bước 4 — **PlayerController** (input, power, pipeline tấn công, hurt/die) → phân tích + phương án như các bước trước.
3. Bước 5 — **PlayerInteractionHandler** (1402 dòng).
4. Để sau: RelicManager vẫn gọi UIManager (PhaseStartBanner.IsPlaying, popup relic) — tạm giữ; `BoosterTutorialManager.GetBoosterSlot`; nghi bug Relic ở Summary_1 §4; dọn `graphify-out/` trong Assets, `CameraJitterProbe.cs`.
