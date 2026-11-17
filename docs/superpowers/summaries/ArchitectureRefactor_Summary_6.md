# Architecture Refactor Summary 6 — Hero Tower (chốt chuỗi refactor)

Session 2026-11-17, nhánh `relic-system`. Nối tiếp `ArchitectureRefactor_Summary_5.md` (bước 7, 7b, 8). **Chuỗi refactor kiến trúc dừng ở bước 10.** Chat sau nên chuyển sang tính năng; refactor chỉ làm khi tính năng đụng tới. Nguyên tắc: `C:\Users\VoTuan\.claude\principles\code-architecture-principles.md`.

## 0. Quy trình (giữ nguyên)

1. Phân tích: vị trí → nguyên nhân → hậu quả.
2. Đưa 2–3 phương án, user chọn.
3. Viết spec ngắn trong `docs/superpowers/specs/`, user duyệt.
4. Code, compile, chạy toàn bộ EditMode.
5. Báo file + checklist Play, user Play test.
6. User tự commit.

Tiếng Việt, comment tối thiểu, không `git add/commit`.

## 1. Đã làm (sau Summary_5)

| Bước | Nội dung | Spec | Trạng thái |
|---|---|---|---|
| 6b | `RelicPowerFeedback` chuyển `Manager/` → `UI/Relic/` (MoveAsset, giữ GUID), namespace `HeroTower.UI`. Implement `IRelicPowerFeedbackPresenter` (`Gameplay/Relic/RelicPresenters.cs`: `PlayPlayerLossAsync(player, amount, ct)`, `PlayEnemyLossAsync(enemy, amount, ct)`). Tự đăng ký `OnEnable/OnDisable` qua `GetComponent<RelicManager>()` (cùng GameObject). Bỏ `GameManager.Instance`. RelicManager bỏ field `feedback` + property `Feedback`, thêm `Set/ClearPowerFeedbackPresenter` | `2026-11-17-relic-power-feedback-presenter-6b-design.md` | Play OK, commit |
| 9 | `BowTrapInteraction` gọi `_player.SetPendingRangeAttackersOnArrival(trapNode)` (hàm lên `internal`). Xoá `PlayerController.StartMovement` (không ai gọi). Xoá `Core/Camera/CameraJitterProbe.cs` (TEMP DEBUG, tự chạy mỗi Play). **`graphify-out` chuyển ra gốc dự án** `Hero Tower/graphify-out/` (bỏ `.meta`), thêm `/graphify-out/` vào `.gitignore`; bản trong Assets vào Thùng rác | `2026-11-17-small-cleanup-9-design.md` | Commit |
| 10 | **BoosterManager bỏ `Singleton`** (→ `MonoBehaviour`). Tham chiếu `[SerializeField]`, gán trong `Main.unity` bằng script Editor và Save: `GameManager.boosterManager`, `RelicManager.boosterManager`, `BoosterManager.relicManager`, `BoosterTutorialManager.boosterManager` + `inGameUI`, `BoosterBar.boosterManager` (override trên prefab). `BoosterSlot.Setup(data, levelId, boosterManager)`. Không còn `BoosterManager.Instance`; `BoosterTutorialManager` hết `UIManager.Instance` | `2026-11-17-booster-explicit-refs-10-design.md` | User chạy Test Runner OK. **Play test + commit: chờ user** |

EditMode chuẩn: **755/760**. 5 fail `GraphToMap` (TerrainBlockPlanner ×3, TerrainWriter ×2), có sẵn. `GraphToMapPipelineTests.Run_Sample_Ok` đôi khi fail ngay sau Refresh; chạy lại thì pass.

## 2. Rà Singleton (kết luận, 2026-11-17)

| Class | `.Instance` | Sống ở đâu | Quyết định |
|---|---|---|---|
| BoosterManager | 15 / 4 file | Chỉ `Main`, không DDOL | **Đã bỏ** (bước 10) |
| RelicManager | 23 / 14 file | Chỉ `Main` | Giữ. Entity runtime/pool (Enemy, Trap, BombHazard) gọi vào, muốn bỏ phải truyền qua spawner |
| UIManager | 12 / 5 file | DDOL | Giữ (UI → UI) |
| GameManager | 92 / 26 file | DDOL (nằm trong `Main`, `Main` load 1 lần) | Giữ. Gameplay → GameManager là hướng B |
| DataManager, AudioManager | 88, 95 | DDOL | Giữ (service toàn game) |
| AdsCountDownManager, AdsOfferManager, IAPManager | 9, 3, 4 | DDOL, xuyên scene Loading ↔ Main | Giữ (code Ads của user) |

Quy tắc rút ra: **sống qua nhiều scene** hoặc **được gọi từ object sinh lúc chạy** thì giữ Singleton. **Chỉ một scene, ít nơi dùng** thì dùng `[SerializeField]`.

## 3. Bản đồ phụ thuộc (bổ sung Summary_5 §2)

- **Relic ↔ UI:** RelicManager chỉ biết 3 interface trong `HeroTower.Relic`: `IRelicChoosePresenter` (UIManager), `IRelicIntroPresenter` (RelicIntroView), `IRelicPowerFeedbackPresenter` (RelicPowerFeedback). Không còn `using HeroTower.UI`.
- **Booster:** `GameManager → BoosterManager`, `RelicManager ↔ BoosterManager`, `BoosterTutorialManager → BoosterManager, InGameUI`, `BoosterBar → BoosterManager → BoosterSlot` đều qua `[SerializeField]`.
- **Range chờ khi tới nơi:** một hàm duy nhất `PlayerController.SetPendingRangeAttackersOnArrival`, dùng cho tới nơi thường, teleport hiệu ứng và bắn bẫy bằng cung.

## 4. Sự cố / mẹo

- **Gán ref scene bằng `eval_file`:** script phải idempotent và tự dừng khi scene dirty. Lần gọi đầu báo timeout nhưng **đã chạy xong** (gán + Save). Sau đó scene lại hiện dirty không rõ lý do.
  - Kiểm bằng `git diff Main.unity` (chỉ thấy ref mới) trước khi làm gì thêm.
  - **Không** Save lại khi chưa rõ.
- **Test Runner CLI timeout 600s / `eval_file` timeout 30s liên tục:** main thread Editor bị chặn (hộp thoại "scene modified", Editor chạy nền…). Dừng gửi lệnh, nhờ user xử lý hoặc tự chạy Test Runner.
- **Field serialized bị xoá** (vd. `RelicManager.feedback`): YAML còn sót, vô hại, Unity bỏ ở lần Save scene sau.
- **Đổi namespace một MonoBehaviour:** scene vẫn giữ component vì tham chiếu theo GUID. Kiểm bằng `MonoScript.GetClass()` và đếm missing script.
- Mẹo cũ (Summary_4/5 §3-4) vẫn đúng: thư mục test mới có thể không được compile (đặt vào thư mục test có sẵn); `\1` trong heredoc Bash; Edit tool giữ CRLF/BOM.

## 5. Còn lại (để sau, làm khi tính năng đụng tới)

- **Hướng B:** Gameplay → `GameManager.Instance` (~25 chỗ):
  - luồng thưởng `GrantCoin/KeyRewardAsync`, `TryClaimRewardRoomKey`, `SpawnRewardRoomAmbushEnemy`, `TryEnterNextPhase`, `PhaseRun` (RewardRoomInteraction, PlayerEndRoomState, PlayerInteractionHandler, LevelTimeUpCutsceneController, LevelIntroFlow);
  - `GameManager.Player` (BombHazard, PlayerPendingDamageQueue).
  - Gợi ý: interface nhỏ (vd. `ILevelRewardService`), GameManager implement và tự đăng ký vào Player. Làm khi Shop/Pet đụng luồng thưởng.
- **RelicManager Singleton:** giữ (xem §2).
- **`PlayRangedEnemyHitsAsync`** chưa dùng `CombatHitFeel`. Đổi hành vi → chat tính năng.
- Pool trap/decor/door/gate bị clear gần như mỗi lần load level không reuse map (câu hỏi mở).
- Còn từ Summary_4: commit phần dọn built-in (đã commit trong 0effdafb nếu user gộp; kiểm `git log`); URP Post Processing, Memory Profiler Door/Gate tuỳ user.

## 6. Tiếp theo

Roadmap tính năng (memory `shop-pet-hero-roadmap`): **base → Shop Coin → Pet → Hero skin**. Trước khi làm, đọc memory/summary tương ứng và `FeatureChat_Summary_2.md`.
