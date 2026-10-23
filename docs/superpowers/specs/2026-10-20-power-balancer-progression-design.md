# Level Power Balancer — Nhịp sức mạnh theo tiến trình (thiết kế)

Ngày: 2026-10-20 · Nhánh: `relic-system` · Nối tiếp spec `2026-10-15-level-power-balancer-design.md` (B1–B18, B7'), `2026-10-19-power-balancer-target-power-design.md` và Summary 4–6.

Code: `Assets/_Game/Scripts/ToolEditor/Editor/PowerBalancer/`, test: `ToolEditor/Editor/Tests/PowerBalancer/`.

## 1. Vì sao

Tool hiện chỉ đưa **tổng** Power của map về gần Target. Nó không biết node nào nằm ở đâu trên tiến trình chơi.

Ví dụ thật, Level_35 (`MultiPhase Map/Phase 1/Levels/Level_35_P1.asset`):
- P1 có Boss **2.222** ở cuối, bắt buộc phải đánh.
- Các enemy mở đầu P2 chỉ có 50 / 100 / 300.
- Enemy phía sau của P2 lên tới 8.000.

Người chơi vừa hạ Boss 2.222 nên Power đã > 4.444, vậy enemy 50 ở đầu P2 là vô nghĩa. Còn 8.000 chỉ hợp lý nếu có đường tích lũy đủ Power để tới đánh.

Có hai nguyên nhân trong code:
1. Target mode cho enemy lệch tỉ lệ tới ±`targetEnemyRatioBand` = 0.75 (đã chốt 2026-10-19). Vì vậy enemy có thể chỉ còn ~5% Power lúc tới.
2. Cả Suggest Enemy + Boss lẫn Target dùng **chung một tỉ lệ cho cả phase**. Không có luật nối tiếp giữa các phase, không có luật nhịp trên từng đường, cũng không có luật "enemy thường < boss". GD nói luật này "đã chốt", nhưng **code chưa có**.

Phần đã đúng sẵn: simulator mang Power sang phase sau và không reset (`BalanceRelicSession` sống suốt lượt).

GD muốn tool phân phối Power **theo tiến trình trên graph**: càng gần đích enemy càng mạnh, người chơi luôn có cảm giác leo dần lên. Mỗi node phải giải thích được vì sao nó có con số đó.

## 2. Mục tiêu / Không làm / Thất bại nếu

**Mục tiêu**
- G1. **Nối tiếp phase.** Enemy mở đầu từng nhánh của phase sau phải mạnh hơn mốc cuối bắt buộc của phase trước, và vẫn đánh được bằng Power lúc tới (§4).
- G2. **Nhịp trên graph.** Không tụt nhịp, không tăng đột ngột. Enemy thường luôn < trần của phase (Boss / enemy đích) (§5).
- G3. **Hai loại đường thắng.** Có đường thắng cơ bản (không RV, không relic), và với độ khó yêu cầu thì có thêm **đường thắng nhờ relic** (§6).
- G4. **Xung đột rõ ràng.** Không đạt được hết thì nhường theo thứ tự ưu tiên (§7), trả bản gần nhất **chơi được**, ghi "Chưa đạt" và nêu ràng buộc nào bị nhường.
- G5. **Báo cáo theo node** trong bảng "Node — Current / Suggested" (§8).
- G6. Áp dụng cho **Suggest theo Target**, **Suggest Enemy + Boss**, và báo cáo / cảnh báo của **Analyze** (kể cả số do GD chỉnh tay). *(GD chốt)*

**Không làm**
- Không đổi layout, loại entity, số node, Start Power. Vẫn chỉ ghi `powerOverride` khi GD bấm Apply.
- Không đổi node Lock, kể cả khi node đó gây xung đột (chỉ báo).
- Không tự chỉnh RV (Suggest RV vẫn là nút riêng).
- Không đặt "tường relic" ở nhánh phụ. GD chọn chỉ dùng tường ở Boss / đích (§6, phương án a). Không đạt thì báo xung đột.

**Thất bại nếu**
- Sau khi xác định Boss 2.222 là mốc cuối P1, tool vẫn đề xuất enemy mở đầu P2 ở mức 50–100 (đây là tiêu chí nghiệm thu của GD).
- Tool báo "Đạt" trong khi đã trả lại bộ số cũ, hoặc trong khi một ràng buộc bị nhường.
- Tool âm thầm tạo đoạn bắt buộc không vượt được (baseline thua 100% ở đó) mà không báo.
- Kết luận một node "cân bằng" chỉ dựa vào Power trung bình, trong khi có đường tới node đó với Power khác hẳn.

## 3. Khái niệm trên graph

Mọi khái niệm đều tính trên **graph tĩnh của phase**: `Neighbors`, Teleport theo `TeleportPartner`, Door / Fog mở được bằng Lever tới được (như `StaticReachable`). Không dùng tên node hay thứ tự trong danh sách. *(GD chốt)*

Luật đi lại hiện có: node có tương tác (enemy, item…) chặn đường cho tới khi đã xử lý; node trống / Teleport / Door mở thì đi xuyên.

| Khái niệm | Định nghĩa |
|---|---|
| **Node enemy** | Node có `HasCombat` (Enemy / Boss). Giá trị = `TotalEnemyPower`. |
| **Đích phase** | Node `IsGoal(LevelType)` của phase. Với phase không phải phase cuối, cửa phase (`PhaseDoor`) chỉ mở sau đích. |
| **Node bắt buộc** | Node enemy X mà khi bỏ X khỏi graph thì không còn đường nào từ Start tới đích phase (X chắn mọi đường). Đích có enemy cũng là node bắt buộc. |
| **Mốc cuối phase p** | Trong các node bắt buộc của phase p, lấy node **gần đích nhất**. Các node bắt buộc luôn xếp thành một chuỗi, mọi đường đi qua chúng theo cùng thứ tự, nên lấy node cuối chuỗi. Thường chính là Boss / enemy ở đích. Tool **tự tìm** *(GD chốt)*. Không có node bắt buộc nào → "không có mốc", bỏ luật nối tiếp cho phase p+1 và ghi rõ trong báo cáo. |
| **Enemy mở đầu phase p+1** | Node enemy của phase p+1 tới được từ Start mà **không phải đi qua node enemy nào khác** (lớp enemy đầu tiên của mỗi nhánh). Item / node trống trước nó không tính. |
| **Enemy liền trước** của node X | Các node enemy Y sao cho đi từ Y tới X được mà không qua node enemy nào khác, và Y nằm giữa Start và X (Y tới được từ Start không qua X). Có thể có nhiều Y (nhiều đường vào X). |
| **Trần phase** | Theo thứ tự: (1) enemy ở **node đích** nếu có; (2) không có thì enemy **mạnh nhất trong các node bắt buộc**. *(GD chốt)* Nếu phase có node Boss không phải đích thì Boss đó được miễn luật "dưới trần" giống node trần *(mình chọn)*. Phase không có node bắt buộc nào và đích không có enemy → "không có trần", bỏ luật dưới trần. |

Builder có thể cài node bắt buộc bằng cách xoá từng node enemy rồi BFS lại, hoặc bằng dominator tree. Map chỉ khoảng 30 node nên xoá-thử là đủ.

## 4. Luật nối tiếp giữa các phase (GD chốt)

Với mỗi phase p+1 (p ≥ 1) có mốc ở phase p, mọi enemy mở đầu E của phase p+1:

> **Power mốc < Power E < Power player lúc tới E**

- Power player lúc tới lấy từ **mô phỏng baseline thật**, gồm Power mang sang phase, các trận đánh và item đã nhận. Không giả định lại Power khi qua phase.
- Vế phải so với **trung vị** Power lúc tới (cùng cơ sở với các tỉ lệ hiện có). Nếu E ≥ Power lúc tới **thấp nhất** thì báo ở chi tiết node: "một phần lượt tới không đánh nổi" *(mình chọn)*.
- Hạ mốc xong thì Power người chơi > 2 × mốc, nên khoảng giá trị luôn tồn tại, trừ khi bị Lock, Target hoặc luật khác ép.
- Không tìm được giá trị thỏa (E bị Lock ở 50, hoặc Target quá nhỏ): **báo xung đột**, nêu ràng buộc gây ra (§7). Không âm thầm tạo đoạn bắt buộc không vượt được.
- Làm tròn (bội 10) không được làm phá vế trái. Ví dụ mốc 2.222 thì E làm tròn **lên** thành 2.230, không xuống 2.220.

## 5. Luật nhịp trên graph

Áp cho mọi node enemy chưa Lock khi Suggest, và dùng làm cảnh báo khi Analyze. Mọi ngưỡng nằm trong Config (§9), mặc định do mình chọn, GD đồng ý.

| Luật / cảnh báo | Điều kiện | Khi Suggest |
|---|---|---|
| **Dưới mốc** | Enemy mở đầu phase ≤ mốc phase trước (§4) | Sàn = mốc + 1 (sau làm tròn lên) |
| **Tụt nhịp** | Enemy < `paceDropRatio` (0.8) × enemy liền trước | Sàn = 0.8 × **nhỏ nhất** trong các enemy liền trước *(mình chọn: lấy nhỏ nhất để luôn có giá trị khả thi; cảnh báo vẫn xét theo từng hướng thật, xem dưới)* |
| **Tăng đột ngột** | Enemy thường > (`enemyRatio` + `paceSpikeMargin` 0.2) × Power lúc tới (trung vị) | Trần mềm = mức đó |
| **Vượt trần** | Enemy thường ≥ trần phase | Trần cứng = trần − 1 (sau làm tròn xuống) |
| **Cần relic** | Enemy ≥ Power lúc tới cao nhất của baseline, nhưng có kịch bản relic đánh được | Không phải lỗi. Ghi "cần relic" (đây là đường thắng nhờ relic) |
| **Không vượt được** | Enemy ≥ Power lúc tới cao nhất ở **mọi** kịch bản (baseline, relic, RV) | Cảnh báo. Nhánh phụ khó hơn được phép, nhưng phải có ít nhất 1 lượt đủ Power |
| **Chưa kiểm chứng** | Không lượt mô phỏng nào tới node | Giữ cách xử lý hiện có (Suggest giữ số, Target nhân theo tỉ lệ Power vào phase). Báo cáo ghi rõ |

- **Không ép mọi node tăng đều.** Map nhiều nhánh nên chỉ bảo đảm nhịp trên **từng hướng chơi**. Khi Analyze, cảnh báo tụt nhịp / tăng đột ngột được xét dọc theo **các hướng chính thật** của baseline (đường tới đích B7', `PhaseMainRoutes`), lấy dãy enemy theo thứ tự đi.
- **Trần cứng thắng trần mềm và sàn.** Nếu sàn > trần (vd enemy liền trước đã sát Boss) thì đặt = trần − 1 và báo "tụt nhịp không tránh được vì trần".
- **Boss / enemy đích** dùng `bossRatio` như hiện có. Nó là trần nên không bị luật "dưới trần".

## 6. Hai loại đường thắng và tường relic (GD chốt phương án a)

Level phải có:
1. **Đường thắng cơ bản:** baseline (không RV, không relic) còn thắng, đủ số hướng chính theo độ khó của từng phase (như hiện có).
2. **Đường thắng nhờ relic:** đủ `relicRoutesMin`–`relicRoutesMax` hướng nhờ relic (định nghĩa A, Summary 6 §1.3) với độ khó yêu cầu. Easy có `relicRoutesMin = 0` nên không bắt buộc. Level 1 phase không có relic nên bỏ qua.

Muốn có hướng nhờ relic thì baseline phải < 100% thắng ở đâu đó. Cách duy nhất tool được dùng là **tường ở trần phase** (Boss / enemy đích):
- Chỉ làm khi sau các bước khác vẫn thiếu hướng nhờ relic.
- Nâng tỉ lệ trần từ `bossRatioMax` dần lên tới `relicWallRatioMax` (mặc định 1.1 × Power lúc tới), mỗi bước `enemyRatioStep`. Dừng ở mức đầu tiên đủ hướng nhờ relic mà baseline vẫn thắng **và** vẫn đủ số hướng chính.
- Chọn phase để nâng: các phase có độ khó với `relicRoutesMin > 0`, thử từ **phase cuối về đầu**, mỗi lần một phase *(mình chọn: phase cuối ít ảnh hưởng dây chuyền nhất)*.
- Trần nâng lên thì trần cứng của enemy thường trong phase cũng nâng theo.
- Node được nâng gắn nhãn **"Tường relic"**. Cảnh báo `BossTooHard` bỏ qua node này nếu tỉ lệ ≤ `relicWallRatioMax`.
- Không tìm được mức nào (trần bị Lock, hoặc nâng là mất hướng chính / mất thắng): báo xung đột "thiếu hướng nhờ relic" kèm lý do, không thử nhánh phụ.

Các kịch bản relic và RV dùng để **kiểm tra và báo cáo**: Power lúc tới theo kịch bản, node bị chặn, RV làm node quá dễ. Số đề xuất vẫn đặt theo Power lúc tới của baseline. Normal / Hard không bắt buộc mọi kịch bản đều thắng. Nhưng nếu có kịch bản làm thua ở node mà baseline qua được (vd Forbidden Power) thì cảnh báo ở node đó.

## 7. Thứ tự ưu tiên khi xung đột (GD chốt)

Từ cứng nhất (không bao giờ nhường) tới mềm nhất (nhường đầu tiên):

1. **Lock.** Không đổi node Lock, layout giữ nguyên.
2. **Còn đường thắng cơ bản** (baseline thắng > 0).
3. **Nối tiếp phase** (§4).
4. **Enemy thường < trần** (§5).
5. **Nhịp:** tụt nhịp / tăng đột ngột (§5).
5b. **Mục tiêu độ khó:** số hướng chính mỗi phase và `minWinRate` (`BalanceDifficultyEvaluator`). *(GD chốt 2026-10-20: giữ luật nhịp, chấp nhận độ khó "Chưa đạt"; lý do: số hướng chính chủ yếu do hình map quyết định — Summary 6.)*
6. **Đủ hướng nhờ relic** (§6).
7. **Target.**

**"Đạt"** = mọi ràng buộc 1–7 đều thỏa, không có gì bị nhường. Chọn bản tốt nhất trong vòng lặp Suggest: so theo thứ tự ưu tiên (bản vi phạm ràng buộc cao hơn luôn thua), cùng mức thì so `Distance` như hiện tại.

**Target mode cũng chạy đủ** (GD chốt 2026-10-20): Suggest theo Target, sau khi cân xong các phase theo Target, chạy kịch bản relic và bước tường relic (§6) như Suggest Enemy + Boss. Chấp nhận mỗi lần bấm chậm hơn. Tường nâng Boss nên đổi tổng map → kết quả Target tính lại sau bước tường và báo lệch nếu ra khỏi sai số (Target là thứ nhường đầu tiên).

Hệ quả cho Target mode: sàn / trần của §4–§5 luôn áp **sau** bước chỉnh tỉ lệ của Target, nên `targetEnemyRatioBand` không còn kéo enemy xuống dưới sàn được. Target là thứ nhường đầu tiên.

**Khi phải nhường:**
- Trả **bản gần nhất chơi được**, tức là bản thỏa nhiều ràng buộc ưu tiên cao nhất, và trong số đó gần Target nhất.
- Kết quả là **"Chưa đạt"** và liệt kê từng ràng buộc bị nhường kèm số. Ví dụ:
  - "P2: Target 15.000 < tổng tối thiểu 21.400 để mọi enemy mở đầu P2 > mốc 2.222 (P1 Node_11)."
  - "P2 Node_2 bị Lock = 50 ≤ mốc 2.222 — không đổi được."
  - "Thiếu hướng nhờ relic: nâng Boss P3 tới 1.1× làm hướng chính P3 còn 2 (cần 3)."
- Muốn báo được "tổng tối thiểu", tool tính tổng map khi mọi node chưa Lock ở mức sàn (và tổng tối đa khi ở mức trần). Target nằm ngoài khoảng đó thì báo ngay là xung đột, không phải "chưa hội tụ".
- Nếu không có bản nào thỏa (1) + (2): giữ nguyên bản nháp, ghi rõ "không có bản nào chơi được — giữ nguyên, CHƯA ĐẠT". **Không bao giờ** báo thành công khi trả lại bộ số cũ (hiện `BalanceTargetPower.Suggest` đã đặt `Passed = false`, giữ như vậy và áp cho cả Suggest Enemy + Boss).

## 8. Báo cáo cho GD (GD chọn phương án A — gộp vào bảng Node)

Bảng **"Node — Current / Suggested"** thêm cột:

| Cột | Nội dung |
|---|---|
| Power lúc tới | Baseline: **thấp nhất · trung vị · cao nhất**. Không lượt nào tới → "— chưa lượt nào tới —" |
| Tỉ lệ | Suggested / trung vị Power lúc tới |
| Trạng thái | Một nhãn chính: `Mốc cuối Pn` · `Trần Pn` · `Tường relic` · `↑ Tăng` · `↓ Giảm` · `= Giữ` · `Chưa kiểm chứng`, kèm dấu cảnh báo nếu có |

Bấm ▸ ở dòng node để mở chi tiết:
- **Lý do** giữ / tăng / giảm, kèm luật áp dụng. Ví dụ: "Mở đầu nhánh P2 → phải > mốc 2.222 và < Power lúc tới. Hiện 50 = 1% Power lúc tới → tụt nhịp. Đề xuất 2.800."
- **Mốc** so sánh (node + giá trị) và **trần** của phase.
- **Power lúc tới theo kịch bản:** baseline, các kịch bản relic (gộp khoảng thấp nhất–cao nhất), từng RV, tất cả RV. Chỉ có khi các kịch bản đó đã chạy (Analyze / Compare RV).
- **Cảnh báo** của node: tụt nhịp, tăng đột ngột, vượt trần, dưới mốc, cần relic, không vượt được, một phần lượt không đánh nổi, kịch bản X làm thua ở đây.

Các cảnh báo này cũng thêm vào khối "Cảnh báo + giới hạn mô phỏng" (loại mới trong `BalanceWarningType`). Export JSON thêm phần báo cáo theo node (Power lúc tới, nhãn, lý do, cảnh báo) *(mình chọn)*.

Mockup tham khảo: `.superpowers/brainstorm/1340-1792461228/content/node-report.html` (phương án A).

## 9. Config mới (`BalanceConfigSO`, header "Nhịp sức mạnh")

| Trường | Mặc định | Ý nghĩa |
|---|---|---|
| `paceDropRatio` | 0.8 | Enemy < tỉ lệ này × enemy liền trước → tụt nhịp |
| `paceSpikeMargin` | 0.2 | Enemy thường > (`enemyRatio` + margin) × Power lúc tới → tăng đột ngột |
| `relicWallRatioMax` | 1.1 | Mức cao nhất được nâng trần (Boss / đích) khi tạo tường relic |

Mặc định là bản thử, GD chỉnh. Cập nhật cả `Assets/_Game/Data/Configs/PowerBalancer/BalanceConfig.asset`.

## 10. Kiểm thử

**Đơn vị (graph dựng tay):**
- Tìm node bắt buộc / mốc cuối: đường thẳng; hai nhánh hội lại trước Boss; nhánh có Teleport; Door mở bằng Lever; phase không có node bắt buộc.
- Enemy mở đầu: item / node trống trước enemy không tính; nhiều nhánh.
- Trần: đích có enemy; đích là Princess không có enemy (lấy enemy bắt buộc mạnh nhất); không có trần.
- Sàn / trần khi Suggest: dưới mốc → nâng lên > mốc (kể cả khi làm tròn); vượt trần → hạ; sàn > trần → trần − 1 và có báo.
- Lock vi phạm luật → không đổi, có xung đột.
- Target nhỏ hơn tổng tối thiểu → "Chưa đạt" với lý do nêu ràng buộc; không trả bản thua.

**Tích hợp:**
- **Level_35 (tiêu chí nghiệm thu GD):** mốc P1 = Node_11 Boss 2.222 (`powerOverride` 2222); sau Suggest Enemy + Boss và sau Suggest theo Target (cả 2 chế độ), mọi enemy mở đầu P2 > 2.222. Toàn bộ chuỗi phase được mô phỏng lại, node Lock giữ nguyên, không ghi asset cho tới khi Apply.
- Level_50 và Level_45: chạy lại, ghi số hướng chính / hướng nhờ relic / xung đột vào summary.
- Toàn bộ EditMode suite vẫn pass.

## 10b. Các quyết định nhỏ (mình chọn, sau builder check)

- **Direction của evaluator:** bỏ phần "thiếu hướng nhờ relic → −1" ra khỏi `Direction`. Hướng nhờ relic chỉ do bước tường relic (§6) xử lý, để hai cơ chế không kéo ngược nhau (đây cũng là việc mở số 2 trong Summary 6).
- **Thừa hướng nhờ relic** (> `relicRoutesMax`): chỉ cảnh báo, không tự hạ số. Bước tường dừng ở mức đầu tiên đạt `relicRoutesMin`.
- **Tường nhiều phase:** cộng dồn. Nâng phase cuối tới `relicWallRatioMax`, vẫn thiếu thì sang phase trước, tới khi đủ hoặc hết phase thì báo thiếu.
- **Tăng đột ngột trong Target mode:** trần mềm vẫn áp, vì nhịp (5) đứng trên Target (7). Hệ quả: Target cao chỉ nâng enemy được tới (`enemyRatio` + 0.2) × Power lúc tới, phần còn lại phải nhờ Buff. Không đạt thì báo "Chưa đạt — bị chặn bởi luật tăng đột ngột".

## 11. Để builder quyết

- Cài node bắt buộc (xoá-thử + BFS hay dominator tree), cache theo phase.
- Lưu Power lúc tới thấp nhất / cao nhất (hiện chỉ có `MedianArrivalPower`) trong `BalanceScenarioReport`.
- Gắn sàn / trần vào `ApplyEnemyRatio` và `BalanceTargetPower.SetPhase` bằng một hàm dùng chung. Thứ tự đặt số trong một vòng: trần phase trước, rồi tới các enemy khác.
- Vòng lặp tường relic đặt sau vòng Suggest hiện có hay lồng vào; số vòng tối đa.
- Cấu trúc dữ liệu báo cáo theo node và bố cục dòng ▸ trong IMGUI.
