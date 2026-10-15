# Level Power Balancer — Summary 2

Chat 2026-10-15 (session phụ), nhánh `merge/relic-into-main`. Tiếp theo `PowerBalancer_Summary_1.md`: sửa 13 lỗi Minor đã hoãn ở review cuối (bỏ qua (20) CRLF). Ledger: các dòng "Minor pass" cuối `.superpowers/sdd/2026-10-15-level-power-balancer/progress.md`.

**Trạng thái:** **chưa commit** (user tự commit). EditMode **321/321** (306 cũ + 15 test mới). Level thật đọc **160/160**, 0 lỗi đỏ, không level nào có Fog thiếu trigger. Compile 0 lỗi.

Quy tắc làm việc + cách chạy test bằng Unity CLI: giữ như Summary 1 §1. Lưu ý thêm: `unity command run_tests` mặc định timeout 30 s — suite đầy đủ cần `--timeout 900`; ngay sau recompile có thể trả 400 → đợi `unity status --until-ready` rồi chạy lại.

## 1. Đã sửa (theo thứ tự ưu tiên)

| # | Lỗi | Sửa | Test |
|---|---|---|---|
| 9 | Reward Room cho Bow không bỏ kiếm | `RewardRoom(..., out bool? equippedSword)`: có vũ khí thì thay vũ khí cũ như `SetWeapon` | `RewardRoomBow_ReplacesSword_AmbushHurts` |
| 8 | Tắt "Tính relic" vẫn chấm mục tiêu relic; Suggest vẫn chạy kịch bản relic | `RelicScenarios` rỗng khi tắt; `Evaluate(..., includeRelics)` bỏ mục tiêu + hướng nhờ relic (Analyze và Suggest) | `Evaluate_MultiPhase_RelicsOff_SkipsRelicTarget`, `RelicScenarios_RelicsOff_Empty` |
| 12 | P10/P50/P90 gồm lượt thua | Chỉ tính lượt thắng (không thắng → 0); nhãn UI/Export "lượt thắng"; Relic Too Strong (P90) cũng theo lượt thắng | `Summarize_Percentiles_WinsOnly`, `Summarize_NoWins_PercentilesZero` |
| 16 | Fog không trigger coi như mở | `BalanceNode.FogPermanent` → luôn che + cảnh báo vàng | `BuildPhase_FogWithoutTriggerIds_AlwaysFogged_Warns` |
| 11 | Last Resort không khớp runtime | Preview reward **từng enemy**; player **đi vào node** mục tiêu (không tương tác, Range không bắn); node có Princess → đạt goal ngay; rồi Settle + chạy lại hàng đợi Idle | `LastResort_MultiEnemy_PreviewPerEnemy`, `Simulator_LastResort_MovesPlayerIntoTarget`, `Simulator_LastResort_PrincessNode_WinsImmediately` |
| 10 | Gating commit item theo delta sau modifier | Theo giá trị SO: `itemData.value ≠ 0 \|\| IsWeapon` (như `PlayerInteractionHandler.CollectItems`), áp cho cả ItemApplied và NodePowerEffect | `Items_CommitGating_UsesSoValue` |
| 13 | Làm đẹp số không Analyze lại; Apply khi chưa Analyze | Làm đẹp số tự Analyze; Apply hiện HelpBox vàng + cảnh báo trong hộp xác nhận khi chưa Analyze (không khoá nút) | Không có test tự động (EditorWindow) |
| 14 | Compare Bomber ghi đè Compare caps | `BalanceAnalysis.BombReports` riêng (vẽ + export) | `Export_BomberAndCapReportsKeptSeparately` |
| 17 | Fingerprint thiếu SO gián tiếp | Duyệt mọi ScriptableObject được tham chiếu từ data entity (ambush enemy, reward itemData, weaponData…) | `Fingerprint_IncludesTransitiveSo` |
| 18 | Undo Save Pool để lại asset hỏng | Bỏ `RegisterCreatedObjectUndo`; Undo chỉ bỏ gán `relicPoolOverride`, file pool vẫn hợp lệ (thông báo trong cửa sổ + GD guide) | `SavePool_Undo_UnassignsAndKeepsValidAsset` |
| 19 | Tràn số | Kiểm tràn theo đúng phép float của `PowerValue.ApplyTo`; `TotalEnemyPower` và tổng combat dùng `checked` | `Items_MultiplierFloatRoundingNearMax_Overflow`, `Simulator_EnemySumOverflow_StopsRunWithReason` |
| 15 | Code thừa | Bỏ `baselineSettings` trong `SuggestRv` và `BalanceSettings.Copy()` (không còn dùng) | — |

## 2. File đã đổi

Code (`Assets/_Game/Scripts/ToolEditor/Editor/PowerBalancer/`): `BalanceApply.cs`, `BalanceDifficultyEvaluator.cs`, `BalanceExport.cs`, `BalanceLevelReader.cs`, `BalanceModel.cs`, `BalancePhaseState.cs`, `BalanceRelicSession.cs`, `BalanceRunSimulator.cs`, `BalanceScenarioRunner.cs`, `BalanceSuggester.cs`, `BalanceWarnings.cs`, `LevelPowerBalancerWindow.cs`.

Test (`.../Tests/PowerBalancer/`): `BalanceApplyTests.cs`, `BalanceLevelReaderTests.cs`, `BalanceRelicSessionTests.cs`, `BalanceRunSimulatorTests.cs`, `BalanceScenarioTests.cs`.

Docs: `docs/superpowers/testing/PowerBalancer_GD_Guide.md` (Tính relic, Làm đẹp số, Apply, Power cuối lượt thắng, 3 dòng giới hạn mới), ledger `progress.md`, file này.

## 3. Lưu ý / còn lại

- Last Resort: mục tiêu vẫn do tool chọn (chỉ dùng khi có enemy kề không đánh thường được); runtime để người chơi chọn. Entity khác (không phải Princess) còn lại trên node mục tiêu: node chưa xử lý, player phải rời rồi quay lại mới tương tác.
- (13) chỉ kiểm bằng compile + suite; nên mở cửa sổ thử: Làm đẹp số → thấy Tổng quan cập nhật; sửa tay 1 số → thấy cảnh báo vàng trên Apply All.
- Việc cũ ở Summary 1 §5 (user commit, GD chỉnh Config, câu hỏi chữ ký hướng có tên relic) vẫn nguyên.
