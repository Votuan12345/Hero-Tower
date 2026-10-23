# Level Power Balancer — Summary 8 (2026-10-20)

Nối tiếp Summary 7 (đọc 4 → 5 → 6 → 7 → 8). Nhánh `relic-system`. **Chưa commit gì** (user tự commit).

Phạm vi: sửa các Minor đã hoãn ở Summary 7 §6 (review cuối tính năng "Nhịp sức mạnh theo tiến trình"). Mỗi việc có test viết trước (đỏ vì thiếu API, rồi xanh).

Test: PowerBalancer **234/234**, toàn bộ EditMode **421/421**.

## 1. Đã sửa

| # | Minor | Sửa | File |
|---|---|---|---|
| 1 | TunePhase chọn bản tốt nhất theo số conflict | Chọn theo `BalanceProgression.Rank` như SuggestEnemies; cùng bậc thì tổng gần Target hơn (`BetterAttempt`) | `BalanceTargetPower.cs` |
| 2 | `IsWall` gắn nhãn / ẩn BossTooHard cả khi tường không chạy | Thêm `BalanceRelicWall.Runs(level, settings)`: ≥2 phase, includeRelics bật, không Easy, pool có relic. `Raise` và `IsWall` cùng dùng. `IsWall` đổi chữ ký: nhận `BalanceSettings` thay cho `DifficultyTargets` | `BalanceRelicWall.cs`, `BalanceWarnings.cs`, `BalanceNodeInsights.cs` |
| 3 | Sau tường relic, lý do phase vẫn ghi "Chưa hội tụ…" | `ApplyWall`: phase có tổng map đổi và ra khỏi sai số → lý do "Ngoài sai số vì nhường cho tường relic (node): tổng map A → B." Nếu trước tường phase đã ngoài sai số thì giữ lý do cũ phía sau ("Trước tường: …") | `BalanceTargetPower.cs` |
| 4 | Tường có thể hạ Boss đang cao hơn bossRatioMax | Vòng nâng bắt đầu từ max(tỉ lệ hiện tại, bossRatioMax) + bước | `BalanceRelicWall.cs` |
| 5 | "Một phần lượt tới không đánh nổi" dùng chung PaceSpike | Loại mới `BalanceWarningType.PartlyUnbeatable` (đặt ngay sau PaceSpike; Export ghi theo tên nên không ảnh hưởng) | `BalanceWarnings.cs`, `BalanceNodeInsights.cs` |

## 2. Thay đổi hành vi kéo theo việc 1 (cần GD biết)

Khi chọn theo `Rank`, bản **baseline còn thắng** luôn hơn bản sát Target nhưng làm baseline thua (BaselineWin đứng trên Target).

Ví dụ test `Suggest_LaterPhaseImpassable_*`: P1 enemy 800, P2 Lock 1700, Target P1 = 650.
- Trước: chọn P1 sát 650 → P2 không qua được → cả level thua → trả về bản gốc (800) kèm note "không thắng".
- Nay: giữ bản P1 = 750 (vẫn qua được P2). P1 ghi **Chưa**, lý do: "Tổng X (gần Target hơn) làm baseline thua ở phase sau — giữ bản thắng Y." Lý do này cũng thêm một conflict loại Target.

Test cũ `Suggest_LaterPhaseImpassable_ReturnsSourceNotPassed` đổi thành `Suggest_LaterPhaseImpassable_KeepsWinningVersionNotPassed`. Đường lùi về bản gốc khi bản cuối thua vẫn còn (Suggest, spec §2).

## 3. Test mới

- `BalanceTargetPowerTests`: `BetterAttempt_HigherRankWins_EvenWithMoreConflicts`, `ApplyWall_PhasePushedOut_ReasonSaysYieldedToWall`, `Suggest_LaterPhaseImpassable_KeepsWinningVersionNotPassed` (thay test cũ).
- `BalanceRelicWallTests`: `IsWall_OnlyWhenWallWouldRun`, `Warnings_NoPool_BossTooHardShown`, `Wall_BossAboveRatioMax_NeverLowered`, `Wall_StepsBackWhenBaselineLoses` (tường lùi vì baseline thua). `Warnings_WallBoss_NoBossTooHard` nay dựng level có pool.
- `BalanceNodeInsightsTests`: `Insights_OpeningAboveWeakestArrival_OwnWarningType`, `Insights_LastPhaseWithoutPhaseDoor_NoAnchorCeilingFromMandatory`.
- `BalanceProgressionGraphTests`: `Mandatory_DoorOpenedByLever_LeverNodeIsMandatory`, `Mandatory_EnemyOnDoorNode_IsMandatory`, `Mandatory_SeveralGoals_UnreachableGoalIgnored`, `Mandatory_TwoReachableGoals_BranchEnemyNotMandatory`.

## 4. Việc còn mở (từ Summary 7, chưa làm)

- Window chưa được user xem: cột mới, dòng ▸, và nhãn cảnh báo PartlyUnbeatable.
- Target sau mô phỏng vẫn có thể còn vi phạm nhịp vì Power lúc tới thay đổi (có thể thêm một vòng Constrain + chạy lại trong TunePhase).
- "Boss GD chỉnh tay" chưa có cờ riêng: `IsWall` chỉ dựa vào tỉ lệ + điều kiện chạy tường.
- Việc mở cũ ở Summary 6 §4: Forbidden Power, Buff = 1 trong Target, RV.
- `.superpowers/` chưa có trong `.gitignore`.
