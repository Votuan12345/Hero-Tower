# Level Power Balancer — Summary 7 (2026-10-20)

Nối tiếp Summary 6 (đọc 4 → 5 → 6 → 7). Nhánh `relic-system`. **Chưa commit gì** (user tự commit).

Spec: `docs/superpowers/specs/2026-10-20-power-balancer-progression-design.md`. Plan: `docs/superpowers/plans/2026-10-20-power-balancer-progression.md`. Test: PowerBalancer **222/222**, toàn bộ EditMode **409/409**.

## 1. Vì sao

GD feedback "Nhịp sức mạnh theo tiến trình". Ví dụ Level_35: P1 có Boss 2,222 bắt buộc, nhưng enemy mở đầu P2 chỉ 50 / 100, còn cuối P2 lên tới 8,000. Có hai nguyên nhân:
- Target mode cho enemy xuống ~5% Power lúc tới (band 0.75).
- Tool không có luật nào theo graph.

## 2. GD chốt (brainstorm 2026-10-20)

- **Mốc** do tool tự tìm: node enemy cuối mà mọi đường tới đích phase đều phải đánh.
- **Enemy mở đầu** phase sau phải > mốc và < Power lúc tới.
- **Trần phase** = enemy ở node đích. Đích không có enemy thì lấy enemy mạnh nhất trên đường bắt buộc. Boss được miễn.
- **Nhịp:** tụt khi < 0.8 × enemy liền trước, tăng đột ngột khi > (enemyRatio + 0.2) × Power lúc tới. Hai số này nằm trong Config.
- Level phải có **cả hai loại đường thắng**: không relic / RV, và nhờ relic. **Tường relic** chỉ đặt ở Boss / đích (phương án a), không đặt ở nhánh phụ.
- **Thứ tự ưu tiên** (trên thắng dưới): Lock → baseline thắng → nối tiếp → dưới trần → nhịp → độ khó → hướng nhờ relic → Target. Target mode cũng chạy tường relic.
- **Báo cáo** gộp vào bảng Node (phương án A): cột Power lúc tới, tỉ lệ, trạng thái, bấm ▸ xem chi tiết.

## 3. File

| File | Vai trò |
|---|---|
| `BalanceProgression.cs` (mới) | Graph: `MandatoryEnemyNodes`, `Anchor`, `OpeningEnemies`, `Predecessors`, `Ceiling`, `IsCeilingExempt` |
| `BalanceProgressionConstrain.cs` (mới) | `Constrain` (sàn / trần, sửa tại chỗ, `onlyPhase`), `Validate` (kiểm lại sau mô phỏng), `FitPretty`, `FeasibleEnemyTotals`, `Rank`, `DescribeConflicts`, `Merge`, `BalanceConstraint` / `BalanceConflict` / `BalanceNodeBounds` |
| `BalanceRelicWall.cs` (mới) | `Raise` (nâng trần từ bossRatioMax tới relicWallRatioMax, phase cuối → đầu, dừng khi baseline thua hoặc mất hướng chính), `IsWall` |
| `BalanceNodeInsights.cs` (mới) | Báo cáo theo node: Power lúc tới min / TV / max, tỉ lệ, trạng thái, lý do, kịch bản, cảnh báo |
| `BalancePhaseState.cs` | `StaticReachable(phase, blocked)` + overload trả về các trigger |
| `BalanceScenarioRunner.cs` | `MinArrivalPower` / `MaxArrivalPower` |
| `BalanceSuggester.cs` | Suggest Enemy + Boss: Constrain → chọn theo Rank → tường relic → Validate; `Conflicts`; `PrettyAtLeast` / `PrettyAtMost` |
| `BalanceTargetPower.cs` | TunePhase gọi Constrain (onlyPhase); lý do xung đột "tổng tối thiểu / tối đa"; tường relic + Validate sau khi cân |
| `BalanceDifficultyEvaluator.cs` | Thiếu chỉ hướng nhờ relic → Direction 0; thêm `RelicGap` |
| `BalanceWarnings.cs` | 8 loại cảnh báo mới; `BalanceAnalysis.Insights`; Boss là tường thì không báo BossTooHard |
| `BalanceExport.cs` | Thêm mảng `progression` |
| `LevelPowerBalancerWindow.cs` | Thêm cột vào bảng Node, dòng ▸ chi tiết |
| `BalanceConfigSO.cs` + `BalanceConfig.asset` | `paceDropRatio` 0.8, `paceSpikeMargin` 0.2, `relicWallRatioMax` 1.1 |
| GD guide | §4c mới, cập nhật §5 |

## 4. Kết quả level (script `l35_progression.cs` trong scratchpad, đã xoá khỏi project)

- **Level_35:** mốc P1 = `Node_11` Boss 2,222. Sau Suggest Enemy + Boss và Target (từng phase / cả level / Target nhỏ), mọi enemy mở đầu P2 > mốc P1 → **đạt tiêu chí nghiệm thu GD**. Tường relic đặt ở P3 Node_12. Asset không đổi trước khi Apply.
- **Level_50:** Target báo trung thực "CHƯA ĐẠT — bị nhường: …". Ví dụ P2 có node < sàn nhịp, node ≥ trần sau mô phỏng.
- **Level_45:** dữ liệu lỗi. Reader báo "Phase 2 cần đúng 1 cửa thoát phase, đang có 0", nên baseline thua 100%. GD cần sửa map.
- **Suggest Enemy + Boss vẫn phình số** ở phase có nhiều node: Level_35 P3 Boss khoảng 3.2M, vì mỗi kill cộng vào Power. Không phải lỗi mới. Level_50 thì đã giảm từ 1.9M / 4.3M xuống 564k / 1.17M. Vẫn khuyên GD dùng Target.

## 5. Review cuối (opus) + fix

Đã sửa 6 điểm Important, mỗi điểm có test fail trước:
1. Thiếu chỉ hướng nhờ relic → Direction 0, vòng lặp bỏ `RelicGap`.
2. Luật tăng đột ngột chỉ miễn Boss / đích. Trước đó cả node trần StrongestMandatory và phase không có trần đều được miễn.
3. `Validate` sau mô phỏng: vi phạm còn lại thành conflict, không báo "Đạt".
4. `FitPretty`: khung hẹp thì thêm chữ số có nghĩa. Không vừa thì giữ bên có bậc ưu tiên cao hơn và báo conflict.
5. Tường relic giữ lại conflict của Constrain.
6. "Tổng tối đa" chỉ kết luận khi mọi node đều có trần.

## 6. Việc còn mở

**Các điểm Minor để lại** (từ review):
- TunePhase chọn bản tốt nhất theo số conflict chứ chưa theo `Rank`.
- `IsWall` gắn nhãn hoặc ẩn BossTooHard cả khi không chạy tường (Easy, includeRelics tắt, pool rỗng, Boss GD chỉnh tay).
- Sau bước tường, lý do của phase vẫn ghi "Chưa hội tụ…" là sai.
- Tường có thể **hạ** Boss đang cao hơn bossRatioMax.
- Cảnh báo "một phần lượt không đánh nổi" đang dùng chung loại PaceSpike.
- Thiếu test cho: Door / Lever trên node bắt buộc, nhiều đích, phase cuối không có cửa trong Insights, tường lùi vì baseline thua.

**Việc khác:**
- Window chưa được user xem: cột mới và dòng ▸.
- Target sau mô phỏng vẫn có vi phạm nhịp vì Power lúc tới thay đổi. Có thể thêm một vòng Constrain + chạy lại trong TunePhase.
- Việc mở cũ ở Summary 6 §4: Forbidden Power, Buff = 1 trong Target, RV.
- `.superpowers/` chưa có trong `.gitignore`.
