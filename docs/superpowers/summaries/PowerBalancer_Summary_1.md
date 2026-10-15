# Level Power Balancer — Summary 1

Chat 2026-10-15, nhánh `merge/relic-into-main`. Spec `docs/superpowers/specs/2026-10-15-level-power-balancer-design.md` (B1–B17), plan `docs/superpowers/plans/2026-10-15-level-power-balancer.md` (10 task, đã chạy xong theo Native). Ledger chi tiết mọi quyết định: `.superpowers/sdd/2026-10-15-level-power-balancer/progress.md`.

**Trạng thái:** code xong, **chưa commit** (user tự commit). EditMode **306/306** (187 cũ + 119 mới). Đọc được **160/160** level trong 2 LevelDatabase. Console 0 lỗi. Review cuối (opus): 6 Important đã sửa, 14 Minor để sau.

## 1. Quy tắc làm việc (giữ nguyên)

- Tiếng Việt, xưng "mình", gọi "bạn". Đọc code thật trước khi đề xuất. Không `git commit`.
- **Kiểm tra Unity:** Unity MCP có thể rớt kết nối. Dùng **Unity CLI** (package `com.unity.pipeline` đã có trong manifest):
  - `unity recompile --format json` → lỗi compile.
  - `unity command run_tests --mode EditMode --filter HeroTower.Tests.PowerBalancer --result-only` (bỏ `--filter` = cả suite). Ngay sau recompile thì đợi `unity status --until-ready --project-path "G:/Project Unity/Hero Tower"` (không thì lỗi 400).
  - Code dài: `unity command eval_file --file <.cs> --detach` rồi `unity job wait <id>` (eval thường bị giới hạn 5 giây trên main thread).

## 2. File (tất cả mới, Editor-only)

`Assets/_Game/Scripts/ToolEditor/Editor/PowerBalancer/`:

| File | Vai trò |
|---|---|
| `BalanceModel.cs` | `BalanceLevel/Phase/Node/Entity`, `BalanceIssues`, `BalanceSettings`; `BalanceNode.Resolved()` (thứ tự xử lý như `InteractionResolver`), `IsGoal`. |
| `BalanceConfigSO.cs` | Mọi ngưỡng/tỉ lệ (bản thử). Asset tạo bằng nút trong cửa sổ tại `Assets/_Game/Data/Configs/PowerBalancer/BalanceConfig.asset`. |
| `BalanceLevelReader.cs` | Đọc root + `nextPhases`, đối chiếu Map Prefab Editor, Fog (`coveredNodes`), validate đỏ/vàng, giới hạn mô phỏng. |
| `BalancePhaseState.cs` | Lựa chọn tới được (Door/Fog/Lever/cửa phase/đi xuyên), hop distance, `StaticReachable`. |
| `BalanceRelicSession.cs` | Bọc `RelicRunState` runtime: Combat (preview 1 lần trên tổng, commit từng enemy), Items, RewardRoom, AmbushKill (D25), Settle, Acquire. |
| `BalancePlayerPolicy.cs` | Sensible (mặc định, dùng đếm hướng) + Random/Greedy/LowestRisk/NearestGoal. |
| `BalanceRunSimulator.cs` | 1 lượt chơi qua mọi phase; hàng đợi Idle Debt → Popup → Last Resort; Replay + ForcedPicks cho phân tích cặp. |
| `BalanceRouteSignature.cs` | Chữ ký hướng giải B7 (bỏ thứ tự, bỏ node hiệu ứng < 5%). |
| `BalanceScenarioRunner.cs` | Chạy N lượt, gom hướng chính (≥2%), percentile, Power lúc tới (trung vị), RV stats, forks. |
| `BalanceDifficultyEvaluator.cs` | Chấm Easy/Normal/Hard (1 phase vs ≥2 phase), hướng nhờ relic. |
| `BalanceSuggester.cs` | Suggest Enemy+Boss / Item thường / RV / Làm đẹp số. |
| `BalanceRelicAnalyzer.cs` | Hiệu quả relic theo cặp (cùng đường, cùng lá khác, chỉ bỏ 1 lá), top combo. |
| `BalanceWarnings.cs` | Các cảnh báo spec §7 + `BalanceAnalysis`. |
| `BalanceApply.cs` | Fingerprint, Apply (override, Undo), Save As Level-Specific Pool. |
| `BalanceExport.cs` | JSON. |
| `LevelPowerBalancerWindow.cs` | Menu `HeroTower/Power Balancer/Open Tool`. |

Test: `ToolEditor/Editor/Tests/PowerBalancer/` (9 file, 119 test). Hướng dẫn GD: `docs/superpowers/testing/PowerBalancer_GD_Guide.md`.

## 3. Quyết định quan trọng (đã ledger)

- **Power lúc tới** = Power ngay trước khi tương tác; node không tới = Power lần cuối node còn là lựa chọn (dùng "lần đầu thấy" làm Boss Level_6 tụt 222 → 28).
- Suggest Item giữ đề xuất kể cả khi baseline thua → nhắc chạy Suggest Enemy tiếp. Suggest Enemy luôn đi tiếp từ bản vừa đề xuất (để lộ node phía sau enemy mạnh), chọn bản gần mục tiêu nhất trong các bản thắng được.
- Graph **có hướng** như runtime; cạnh một chiều → cảnh báo vàng (2 cạnh trong level đang dùng, vd Layout_20 Node_16→Node_8).
- Relic eligibility = phase hiện tại + **phase kế** (như `RelicManager`).
- Node nhiều loại tương tác: chỉ xử lý loại ưu tiên (combat → lever → item → reward room → princess → endroom; Princess nối sau combat). Hiện level thật chỉ có Enemy+Princess.
- Last Resort: dùng khi có enemy kề không đánh thường được; Boss goal ở level Boss chết = thắng.

## 4. Kết quả level thật (1000 lượt, Normal)

| Level | Thời gian | Hướng chính | Ghi chú |
|---|---|---|---|
| Level_6 | 0,1 s | 1 | Dominant Route; Suggest Item→Enemy đạt 3 hướng (1,4 s) nhưng số rất nhỏ vì Power khởi đầu 10 và tỉ lệ bản thử |
| Level_27 | 0,4 s | 9 (+37 phụ) | Boss Too Easy |
| Level_31 | 0,2 s | 6 | Boss Too Easy |
| Level_12 | 0,4 s | 3 | ĐẠT Normal |
| Level_MP_P1 | 1,6 s | 13 (+42 phụ) | 3 phase; relic: power_boost Cao, forbidden/growth/first_blood/power_master Vừa |

## 5. Việc còn lại

1. **User:** commit; mở tool, tạo Balance Config, thử trên vài level; Apply trên bản sao rồi chơi thử so với trace.
2. **GD:** chỉnh tỉ lệ trong Config theo curve thật (`enemyRatio`, `buffRatio`, `bossRatio`…). Xoá prototype cũ trên máy GD.
3. **Hỏi GD:** chữ ký hướng có tên relic → ở kịch bản relic mỗi combo relic là 1 hướng riêng, khó qua ngưỡng 2% → "hướng nhờ relic" bị đếm thấp (Level_MP_P1 ra 0). Có nên bỏ tên relic khỏi chữ ký khi đếm hướng nhờ relic không?
4. **14 Minor để sau** (ledger "Final: minor (deferred)"): tắt relic vẫn chấm mục tiêu relic; Reward Room cho Bow không bỏ kiếm; Last Resort không di chuyển player; percentile gồm cả lượt thua; Làm đẹp số chưa tự Analyze lại; Compare Bomber ghi đè Compare caps; Fog không trigger coi như mở; fingerprint thiếu SO gián tiếp; Undo Save Pool; tràn số float sát int.MaxValue; file CRLF…
