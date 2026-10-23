# Level Power Balancer — Summary 6 (2026-10-19, chiều)

Nối tiếp `PowerBalancer_Summary_5.md` (đọc Summary 4 → 5 → 6). Nhánh `relic-system`.

**Trạng thái:** code đợt này user đã commit ở `fe39dfc4` ("Update Tool, Update Level 45, 50, 55"). Còn **chưa commit**: `docs/superpowers/specs/2026-10-15-level-power-balancer-design.md`, `docs/superpowers/testing/PowerBalancer_GD_Guide.md`, file Summary 4/5/6, spec/plan Target Power, và `Assets/_Game/Data/Configs/PowerBalancer/BalanceConfig.asset` (cả thư mục này đang untracked). Test: PowerBalancer **178/178**, toàn bộ EditMode **365/365**.

## 1. Thay đổi đợt này (GD chốt)

| # | Việc | File chính |
|---|---|---|
| 1 | **B7' — Hướng = đường tới đích của từng phase.** Lần ngược từ node cuối của phase (đích / cửa phase) về Start; mỗi bước lấy **node kề đã đi sớm nhất**. Node đi xuyên (trống / Ignored / Teleport / Door) lấy thứ tự của node kề sớm nhất; cổng Teleport kề đối tác. Enemy / item ăn thêm ngoài đường **không** đổi hướng. Bỏ `routeMergeThreshold`. | `BalanceRouteSignature.cs` (`SetPath`, `PhaseKey`, `BuildPath`, `DecisiveKey`), `BalanceRunSimulator.cs` (`Context.Visited`, dựng path khi thắng) |
| 2 | **Chấm theo từng phase:** mỗi phase so với mục tiêu theo **độ khó của phase đó** (dropdown; null = độ khó chung). Level Đạt khi mọi phase Đạt. `BalanceScore.PhaseRoutes`, `BaselineRoutes` = min các phase. Direction: phase 0 hướng / thiếu win → −1; thiếu > thừa → −1; còn lại +1; thiếu relic khi không thừa → −1. | `BalanceDifficultyEvaluator.cs`, `BalanceScenarioRunner.cs` (`PhaseMainRoutes`, `PhaseMinorRoutes`) |
| 3 | **Hướng nhờ relic (A):** gom lượt thắng có relic quyết định theo **bộ relic quyết định** (`R[last_resort]`…), nhóm ≥ `minRouteShare` lượt thắng kịch bản relic = 1 hướng, **kể cả đi đường baseline cũ**. `RelicContributedRoutes(relicReports)` bỏ tham số baseline; `BalanceRelicAnalyzer.Analyze` bỏ tham số baseline. | `BalanceScenarioRunner.cs` (`RelicRoutes`), evaluator, analyzer |
| 4 | **Hướng mới RV** = đường tới đích (theo phase) chưa có trong baseline (`BalanceSuggester.PhaseRouteKeys`, `NewRoutes(only, baselineKeys)`). | `BalanceSuggester.cs`, window |
| 5 | Dominant Route cảnh báo **theo phase**; window hiện hướng theo phase; Export thêm `phaseRoutes`. | `BalanceWarnings.cs`, `LevelPowerBalancerWindow.cs`, `BalanceExport.cs` |
| 6 | Config: `relicRoutesMax` 2 → **6** cho Normal và Hard (code + asset). | `BalanceConfigSO.cs`, `BalanceConfig.asset` |

Lý do B7': Level_50 (~20 node/phase) ra 491 chữ ký / 500 lượt thắng → 0 hướng chính → Suggest coi là "quá khó" và đẩy số lên hàng triệu.

## 2. Phát hiện quan trọng

- **Suggest Enemy+Boss phình số** trên map nhiều node: enemy = 80% Power lúc tới + mỗi kill cộng vào Power → cấp số nhân. Level_50: 66k / 1.9M / 4.3M; Suggest Item sau đó → thắng 0%. **Khuyên GD dùng Target Từng phase hoặc chỉnh tay, không bấm Suggest Enemy+Boss / Item** ở map lớn.
- **Forbidden Power** (vay 100% Power, sau 5 node trả ×3): mô phỏng đúng runtime nhưng trên Level_50 chỉ thắng 33% → kịch bản relic thắng 74% < baseline 82%; bỏ khỏi pool → 87–88%. "BestImmediate" luôn chọn nó (60%).
- Muốn có **hướng nhờ relic** thì baseline phải < 100%: cần "tường" (enemy/boss ≈ 1.0× Power lúc tới) để relic quyết định thắng.
- Target mode vẫn đẩy **Buff về 1** (`targetBuffScaleMin = 0`) và không chỉnh **RV** (Level_50 Node_20 RV 13,000 làm P1 vô nghĩa).
- Unity CLI hay báo timeout 30 s khi Editor không focus / có hộp thoại; test vẫn chạy được — đọc `%USERPROFILE%/AppData/LocalLow/weup/Count and Conquer_ Hero Power/TestResults.xml`. Lần này phải nhờ user focus / đóng hộp thoại.

## 3. Kết quả level

**Level_50** (P1 Easy · P2 Normal · P3 Hard, bản GD sửa: 5.0k / 87k / 195k):
- Hướng chính 3 / 4 / **4** — P3 Hard cần đúng 3; 4 đường do cấu trúc map (`2>8>5>15>17>4` vs `2>8>9>15>17>4`), tăng số ×2–×5 không đổi.
- Hướng nhờ relic: 7 (đủ pool) / 4 (bỏ Forbidden) — mục tiêu 2–6.
- Đề xuất để Đạt: P3 → Normal (hoặc bỏ link Node_5–Node_15) + bỏ Forbidden Power khỏi pool.

**Level_35** (`MultiPhase Map/Phase 1/Levels/Level_35_P1.asset`, 3 phase; prefab P1 14 node / P2 12 node — node "thiếu" trong cảnh báo là dữ liệu cũ của graph):
- Hiện tại baseline thắng 100% → 0 hướng nhờ relic (tăng enemy P2+P3 ×5 vẫn 100%).
- Đề xuất "2 bức tường": **P2 Node_7 2,500 → 8,000**, **Boss P3 Node_12 1,500 → 24,000** → tổng 6.3k / 10.7k / 30.3k, thắng 75%, 3 hướng nhờ relic. Nâng enemy phụ P3 (50–700) lên ~10–30% Power lúc tới rồi Analyze lại; bỏ Forbidden Power.
- Hướng chính P1 = 1, P2 = 2 do map (P1 mọi đường qua `2>6>7>10>11`; P2 chỉ 2 lối) — chỉnh số không đổi được.

## 4. Việc còn mở (hỏi user trước khi làm)

1. **B — Forbidden Power:** cho người chơi mô phỏng tránh khi không trả nổi nợ + "BestImmediate" tính nợ; hoặc chỉ cảnh báo.
2. **Direction khi thiếu hướng nhờ relic** đang −1 (làm dễ hơn) — có thể sai: thiếu relic thường vì baseline quá dễ → nên +1.
3. **Buff = 1** trong Target mode (`targetBuffScaleMin`), và Target không xét RV.
4. Cân nhắc nới mục tiêu hướng chính cho level nhiều phase khi map cố ý tuyến thẳng (Level_35 P1/P2).
5. Định nghĩa "node kề đi sớm nhất" coi đường vòng (vd Level_35 P1 `2>3>4>8>9>6`) là cùng hướng với đường thẳng `2>6` — nếu GD muốn tính đường vòng là hướng riêng thì đổi sang "node kề đi gần nhất" (rủi ro chia vụn lại trên map lớn).
6. Giao diện window mới (hướng theo phase) user chưa xem.

## 5. Script đo dùng lại

Scratchpad phiên này (có thể đã bị xoá): `l50_v2.cs`, `l50_relic.cs`, `relic_pair.cs`, `relic_by.cs`, `l35_setup.cs`. Mẫu: load `BalanceConfig.asset` + `RelicDatabaseSO`, `BalanceLevelReader.Read(root, db, issues, true)`, đặt `phase.Difficulty`, `BalanceScenarioRunner.Run` baseline + `RelicScenarios`, `BalanceDifficultyEvaluator.Evaluate(..., phaseDifficulties)`; chạy bằng `unity command eval_file --file <abs path> --detach` rồi `unity job wait <id>`, ghi kết quả ra file txt.
