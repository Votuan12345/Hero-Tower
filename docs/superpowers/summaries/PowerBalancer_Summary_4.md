# Level Power Balancer — Tổng kết chat (2026-10-15 → 10-16)

Bản gộp toàn bộ chat làm tool. **Chat sau về tool: đọc file này trước** (chi tiết từng đợt: Summary 1 tool, Summary 2 lỗi Minor, Summary 3 relic quyết định; ledger mọi quyết định: `.superpowers/sdd/2026-10-15-level-power-balancer/progress.md`).

**Trạng thái:** tool đã commit ở `47cd3470` ("Add Level Power Balancer tool…"). Phần **độ khó theo phase** (2026-10-16) mới **stage, chưa commit**. EditMode toàn project **328/328**, đọc **160/160** level đang dùng, console 0 lỗi. Nhánh hiện tại khi viết: `relic-system`.

## 1. Bối cảnh

- GD gửi brief `HeroPower_Level_Power_Balancer_Order_Tool.docx` + "Yêu cầu đã chốt" + "Hướng dẫn dùng" + prototype (`C:\Users\VoTuan\Downloads\PowerBalancer\PowerBalancer\`, 5 file). User cho phép làm bản tốt hơn, prototype chỉ để tham khảo.
- Prototype chặn 122/236 level (node nhiều entity, goal sai theo LevelType, phục kích, Lever/Door, Fog) và đề xuất enemy bằng cách nhân mọi enemy cùng 1 hệ số.
- Quy trình: brainstorm → spec `docs/superpowers/specs/2026-10-15-level-power-balancer-design.md` (B1–B18) → plan `docs/superpowers/plans/2026-10-15-level-power-balancer.md` (10 task) → thực thi Native (TDD) → review cuối (opus) → session phụ sửa Minor → B18 → độ khó theo phase.

## 2. Quy tắc làm việc

- Tiếng Việt, "mình"/"bạn"; đọc code thật trước khi đề xuất; hỏi khi chưa chắc; **không commit** (user tự commit).
- **Unity MCP hay rớt** → dùng **Unity CLI** (package `com.unity.pipeline` đã có):
  - `unity recompile --format json` → lỗi compile.
  - `unity status --until-ready --project-path "G:/Project Unity/Hero Tower"` ngay sau recompile (không thì `run_tests` trả 400).
  - `unity command run_tests --mode EditMode [--filter HeroTower.Tests.PowerBalancer] --timeout 900 --result-only`.
  - Code dài: `unity command eval_file --file x.cs --detach` → `unity job wait <id>` (eval thường giới hạn 5 s main thread).
  - CLI không chụp được EditorWindow (chỉ Scene/Game view) → giao diện cần user tự xem.

## 3. Quyết định đã chốt (user / GD)

| # | Quyết định |
|---|---|
| Hướng giải | Mỗi phase: tập enemy đã giết + item có lợi đã nhận + relic; bỏ thứ tự; hướng chính ≥ 2% lượt thắng; node hiệu ứng < 5% Power lúc tới bỏ khỏi chữ ký |
| Đề xuất | Enemy + Boss + Item thường (Buff/DeBuff/Weapon/Armor/Boom, Multiplier chỉ kẹp min–max) + RV; giữ loại item |
| Mục tiêu | Level 1 phase: Normal 3–5, Hard 1–2 hướng; Easy = Sensible thắng ≥ 85% và ≥ 3 hướng; ≥2 phase: Normal 3–5 (relic 2), Hard 3 (relic 2) |
| B18 relic | Cùng đường + relic khác = 2 hướng, nhưng **chỉ tính relic quyết định thắng** (bỏ đi trong lượt chạy lại cặp thì thua) |
| Độ khó theo phase | Mỗi phase dropdown riêng → chỉ đổi tỉ lệ đề xuất; **độ khó chung** vẫn là mục tiêu chấm Đạt/Chưa cho cả level |
| Tool sửa gì | Chỉ `EntityEntry.powerOverride` (+ `relicPoolOverride` khi Save Pool); Lock, Apply từng node / all, Undo |

## 4. Kiến trúc (`Assets/_Game/Scripts/ToolEditor/Editor/PowerBalancer/`, 16 file)

| File | Vai trò |
|---|---|
| `BalanceModel.cs` | Level/Phase (`Difficulty?`)/Node (`Resolved()`, `IsGoal`)/Entity, Issues, Settings |
| `BalanceConfigSO.cs` | Ngưỡng/tỉ lệ theo Difficulty + `ForPhase()`; asset `Assets/_Game/Data/Configs/PowerBalancer/BalanceConfig.asset` (tạo bằng nút) |
| `BalanceLevelReader.cs` | Đọc root + `nextPhases` từ prefab đã lưu, Fog, validate đỏ/vàng, cạnh một chiều, node nhiều loại |
| `BalancePhaseState.cs` | Lựa chọn tới được (Door/Fog/Lever/cửa phase/đi xuyên), hop distance, StaticReachable |
| `BalanceRelicSession.cs` | Bọc `RelicRunState` runtime: Combat, Items, RewardRoom, Ambush, Settle, Acquire |
| `BalancePlayerPolicy.cs` | Sensible (đếm hướng) + Random/Greedy/LowestRisk/NearestGoal |
| `BalanceRunSimulator.cs` | 1 lượt chơi; Idle Debt → Popup → Last Resort; Replay + ForcedPicks/DeclinePopupIndex |
| `BalanceRouteSignature.cs` | Chữ ký hướng + relic quyết định |
| `BalanceScenarioRunner.cs` | N lượt, gom hướng, Power lúc tới (trung vị), percentile lượt thắng, `MarkDecisiveRelics` |
| `BalanceDifficultyEvaluator.cs` | Chấm độ khó, hướng nhờ relic |
| `BalanceSuggester.cs` | Suggest Enemy+Boss / Item / RV / Làm đẹp số (tỉ lệ theo phase + offset chung) |
| `BalanceRelicAnalyzer.cs` | Hiệu quả relic theo cặp, top combo |
| `BalanceWarnings.cs` | Cảnh báo spec §7 (Boss theo khoảng của phase) |
| `BalanceApply.cs`, `BalanceExport.cs` | Fingerprint + Apply/Undo + Save Pool; JSON |
| `LevelPowerBalancerWindow.cs` | Menu `HeroTower/Power Balancer/Open Tool`; danh sách phase + dropdown độ khó (EditorPrefs theo GUID config) |

Test: `ToolEditor/Editor/Tests/PowerBalancer/` (10 file, ~141 test).

## 5. Lỗi đáng nhớ đã bắt và sửa

- `EnemyEnergyTier` bắt đầu từ 1 → tier mặc định 0 làm mất Energy.
- "Power lúc tới" ban đầu = lúc node mới hiện → Boss Level_6 222 → 28. Nay = Power ngay trước tương tác (node không tới: lần cuối còn là lựa chọn).
- Suggest Enemy kẹt với node sau enemy mạnh → luôn đi tiếp từ bản vừa đề xuất.
- Review cuối: graph có hướng như `MapController`; relic eligibility = phase hiện tại + phase **kế**; phân tích relic phải đúng cặp (ép lại các lá khác); node chỉ xử lý 1 loại tương tác; thiếu Relic Database ở level nhiều phase = lỗi đỏ; Undo trong editor không xoá bản nháp.
- B18: lượt đối chứng mở thêm popup ngoài lượt gốc → popup đó không nhận relic (nếu không mọi relic bị coi là "quyết định").
- 12 lỗi Minor (Summary 2): Bow thay kiếm, tắt relic không chấm relic, percentile chỉ lượt thắng, Fog không trigger luôn che, Last Resort khớp runtime hơn, commit gating theo SO, fingerprint SO gián tiếp, tràn số…

## 6. Kết quả trên level thật (1000 lượt, Normal)

| Level | Thời gian | Hướng chính | Ghi chú |
|---|---|---|---|
| Level_6 | 0,1 s | 1 | Dominant Route; Item→Enemy đạt 3 hướng nhưng số rất nhỏ (Power khởi đầu 10, tỉ lệ bản thử) |
| Level_27 | 0,3 s | 9 | Boss Too Easy |
| Level_31 | 0,2 s | 6 | Boss Too Easy |
| Level_12 | 0,3 s | 3 | Đạt Normal |
| Level_MP_P1 | 2,4 s | 13 | 3 phase; relic quyết định = 0 vì baseline thắng 100% |

## 7. Tài liệu cho GD

- Doc: [Hướng dẫn Level Power Balancer cho GD](https://claude.ai/code/artifact/1eada359-fa05-4c97-b878-2eddcfb4a937) (riêng tư — bấm Share để GD mở).
- Repo: `docs/superpowers/testing/PowerBalancer_GD_Guide.md`.
- Gửi tool cho GD: tốt nhất GD pull nhánh. Nếu chép thư mục: **xoá prototype cũ trước** (trùng namespace + tên class → Editor assembly không compile), kèm `.meta`, project GD phải có runtime relic như nhánh này.

## 8. Còn lại

1. User commit phần độ khó theo phase (đang stage); mở tool xem khối "Các phase của level".
2. GD chỉnh `BalanceConfig.asset` theo curve thật (tỉ lệ mặc định là bản thử).
3. Muốn thấy "relic đóng góp hướng", level nhiều phase phải có đường chỉ qua được khi có relic.
4. Ý tưởng chưa làm: nút khoá cả 1 phase (hiện phải Lock từng node).
