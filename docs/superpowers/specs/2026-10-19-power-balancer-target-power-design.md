# Level Power Balancer — Target Power (thiết kế)

Ngày: 2026-10-19 · Nhánh: `relic-system` · Nối tiếp spec `2026-10-15-level-power-balancer-design.md` (B1–B18) và các bổ sung sau đó (độ khó theo phase, seed theo phase, Teleport, làm đẹp số bội 10).

## 1. Vì sao

Số do tool sinh ra tuy đã tròn nhưng **phình quá to**. Enemy đặt theo % Power lúc tới, và mỗi enemy hạ được lại cộng thẳng vào Power, nên Power tăng theo cấp số nhân qua từng node / phase.

Ví dụ Level_5, bản do tool cũ sinh: phase 3 có 12 enemy cỡ 47,306 / 47,415…, Power cuối trung vị khoảng 666,000. So sánh với Level_45 do GD chỉnh tay: cuối P1 / P2 / P3 khoảng 114 / 1,049 / 8,779, số tròn, dễ đọc.

GD muốn **khống chế độ lớn của số**: nhập một con số Target (vd 500,000), tool tự phân bổ Power cho các đối tượng sao cho tổng ra gần Target, số ≥ 10 luôn chia hết cho 10.

## 2. Mục tiêu / Không làm / Thất bại nếu

**Mục tiêu**
- G1. GD nhập Target theo một trong hai chế độ (§3). Tool đề xuất giá trị node để tổng Power của map nằm trong sai số so với Target.
- G2. Vẫn theo luật cân bằng hiện có: tỉ lệ enemy / boss / buff / debuff theo độ khó của phase, Multiplier kẹp min–max, baseline phải còn lượt thắng.
- G3. Mọi giá trị ≥ 10 do tool sinh ra chia hết cho 10 (dùng `prettifyMultiple`), số < 10 giữ nguyên.
- G4. Kết quả cho thấy rõ: Target, tổng đạt được, lệch bao nhiêu %, Đạt / Chưa, lý do nếu không đạt.

**Không làm**
- Không sửa Start Power, layout, loại item, số lượng node. Tool vẫn chỉ ghi `EntityEntry.powerOverride` qua Apply như cũ.
- Không tự chỉnh RV. Item RV giữ nguyên, GD chạy "Suggest RV" sau nếu cần.
- Không sửa Ambush power (tool chưa ghi được trường này) — chỉ tính vào tổng.
- Không thêm nút chọn nhanh mốc 1,000 / 10,000 / 100,000. GD gõ số trực tiếp. *(mình chọn — mốc lớn được khống chế bằng chính ô Target)*

**Thất bại nếu**
- Tổng đạt Target nhưng baseline không thắng được → không bao giờ trả bản như vậy.
- Tool âm thầm trả số lệch xa Target mà không báo.
- Số sinh ra lại lẻ (vd 137, 2,583).

## 3. Chế độ nhập Target (GD chốt)

| Chế độ | GD nhập | Tool làm |
|---|---|---|
| Không dùng | — | Tool hoạt động như hiện tại |
| **Cả level** | 1 Target = tổng Power của mọi map (3 phase → 3 map; level 1 phase → 1 map) | Chia Target cho từng phase theo **tỉ lệ tổng Power hiện tại của từng map** (phase đang chiếm x% tổng thì nhận x% Target). Tỉ lệ hiện trong UI, GD sửa được. |
| **Từng phase** | Mỗi phase 1 Target riêng | Dùng thẳng |

Sau khi chia (chế độ Cả level), hai chế độ chạy cùng một thuật toán theo phase (§5).

**Bù lệch ở chế độ Cả level (GD chốt):** các phase sau bù phần lệch của phase trước. Cân xong phase p thì tool tính lại `Target còn lại = Target level − tổng đã đạt của phase 1..p`, rồi chia phần còn lại cho các phase sau theo tỉ lệ % của chúng (chuẩn hoá lại tỉ lệ). Kết quả chấm **một Đạt / Chưa cho cả level** (tổng 3 map so với Target level). Từng phase chỉ hiện để tham khảo: Target sau bù và tổng đạt. Nếu phần còn lại ≤ 0 thì phase sau dùng mức nhỏ nhất đạt được và báo lý do. Chế độ Từng phase không bù, mỗi phase chấm riêng.

Nếu một map hiện có tổng = 0 (vd phase mới chưa có số) thì ở chế độ Cả level phase đó nhận tỉ lệ đều phần còn lại. *(mình chọn)*

## 4. "Tổng Power của map" (GD chốt)

Tổng Power của 1 phase = tổng giá trị của mọi đối tượng sau trên map của phase, **không phụ thuộc người chơi đi đường nào**:

| Tính vào tổng | Không tính vào tổng (nhưng vẫn mô phỏng, vẫn ảnh hưởng cân bằng) |
|---|---|
| Enemy, Boss (`Value`, mọi enemy trong node) | DeBuff |
| Item Buff không RV | Multiplier (là hệ số, vd x2) |
| Ambush (`AmbushPower` của Reward Room phục kích) | Mọi item RV |
| | Weapon / Armor / Boom / Key / Reward Room thưởng *(mình chọn: không tính, vì GD chỉ nêu enemy / boss / buff / ambush)* |

- Chỉ tính node thật (có trên Map Controller + graph). Node ảo đã bị reader bỏ qua.
- Node bị Lock **vẫn tính** vào tổng nhưng không bị đổi giá trị.
- Node không tới được vẫn tính (đó là "giá trị trên map"). *(mình chọn)*

## 5. Thuật toán (đề xuất của mình, GD đồng ý hướng)

Nút mới **"Suggest theo Target"**. Nút này thay cho cặp "Suggest Item thường → Suggest Enemy + Boss" khi GD dùng Target. Hai nút cũ vẫn giữ nguyên.

**Quan sát:** trong 1 phase, Power vào phase (`P_in`) là cố định: phase 1 là Start Power, phase sau là Power cuối phase trước. Enemy đặt bằng tỉ lệ × Power lúc tới, Buff cũng vậy. Vì thế tổng map gần như do `P_in`, tỉ lệ buff và tỉ lệ enemy quyết định. Muốn đổi tổng thì phải đổi Buff (và nếu cần thì đổi tỉ lệ enemy).

**Cân lần lượt phase 1 → 2 → 3**, vì phase sau nhận Power từ phase trước. Với mỗi phase p:

1. Lấy tỉ lệ của phase (`ForPhase`). Bắt đầu với hệ số buff `s = 1` và độ lệch enemy `d = 0`.
2. Lặp tối đa `targetIterations` vòng:
   - Mô phỏng baseline (như hiện tại, không relic, không RV) trên bản nháp hiện tại → Power lúc tới (trung vị) mỗi node.
   - Đặt lại các node chưa Lock của phase p:
     - Buff = `buffRatio × s × Power lúc tới`.
     - DeBuff = `debuffRatio × Power lúc tới`.
     - Multiplier kẹp min–max.
     - Enemy / Boss = (`enemyRatio` / trung điểm boss) `+ d` × Power lúc tới. Chia cho nhiều enemy trong node như `ApplyEnemyRatio` hiện có.
   - Làm đẹp số (bội 10) cho các giá trị vừa đặt.
   - Tính tổng map của phase p (§4). Lệch ≤ `targetTolerance` thì xong phase p.
   - Chưa đạt: chỉnh `s` theo hướng `Target / tổng` (nhân, có hãm để không dao động), kẹp trong `[targetBuffScaleMin, targetBuffScaleMax]`. Khi `s` đã chạm biên mà vẫn chưa đạt thì mới chỉnh `d` theo bước `enemyRatioStep`, kẹp trong `±targetEnemyRatioBand`.
   - Node của phase p mà baseline không lượt nào tới (Fog luôn che, nhánh không đi, sau enemy quá mạnh): vẫn tính vào tổng. Giá trị chưa Lock được nhân theo tỉ lệ `P_in mới / P_in cũ` của phase (Power vào phase trung vị trước và sau khi cân các phase trước), rồi làm đẹp số. Tên các node này được liệt kê trong kết quả. *(mình chọn)*
   - Điều kiện nhận một vòng: **phase p vẫn qua được**, tức `PhaseCompletions[p] > 0`. Không xét thắng cả level vì các phase sau còn số cũ, sẽ được cân tiếp. Với phase cuối, điều kiện này chính là baseline thắng. Vì vậy bản trả về luôn thắng được. *(mình chọn)*
   - Vòng nào không qua được phase p thì không nhận, giữ bản tốt nhất trước đó.
3. Hết vòng mà chưa đạt: giữ bản **gần Target nhất** (vẫn còn lượt thắng) và ghi lý do. Ví dụ: "Phase 3: tổng tối thiểu đạt được 412,000 > Target 300,000 — Power vào phase quá lớn (180,000). Giảm Target phase 2 hoặc Start Power."

Sau khi xong mọi phase: chạy chấm độ khó như Analyze (số hướng, tỉ lệ thắng), hiện Đạt / Chưa **bên cạnh** kết quả Target. *(mình chọn: Target là mục tiêu chính của nút này. Độ khó vẫn được giữ qua tỉ lệ của phase, enemy chỉ lệch tối đa ±band, và được chấm để GD thấy. Tool không vòng lại để ép độ khó, vì vậy có thể phá Target.)*

## 6. Config mới (`BalanceConfigSO`, header "Target Power")

| Trường | Mặc định | Ý nghĩa |
|---|---|---|
| `targetTolerance` | 0.1 | Sai số cho phép (±10%) |
| `targetIterations` | 20 | Số vòng tối đa mỗi phase |
| `targetBuffScaleMin` / `Max` | 0 / 5 | Biên hệ số Buff |
| `targetEnemyRatioBand` | 0.75 | Enemy được lệch tối đa ± so với tỉ lệ của độ khó. **GD chốt sau khi chạy thử (2026-10-19):** cho hạ enemy xuống ~5% Power lúc tới, chấp nhận level dễ hơn để đạt Target |

Mặc định là bản thử, GD chỉnh.

## 7. Giao diện (`LevelPowerBalancerWindow`)

Trong khối **"Các phase của level"**:
- Dòng chọn chế độ: `Không dùng / Cả level / Từng phase`.
- Chế độ Cả level: 1 ô Target của level. Mỗi dòng phase hiện thêm cột **% chia** (sửa được) và nút "Lấy tỉ lệ hiện tại".
- Chế độ Từng phase: mỗi dòng phase có ô Target riêng.
- Mỗi dòng phase luôn hiện **tổng Power hiện tại của map** (theo §4, tính trên bản nháp) để GD so với Target.
- Số hiển thị có dấu phẩy ngăn nghìn (500,000).
- Lưu lựa chọn theo từng LevelConfig bằng EditorPrefs, giống độ khó theo phase.

Khối nút đề xuất: thêm **"Suggest theo Target"** (chỉ bật khi chế độ ≠ Không dùng và mọi Target > 0). Gợi ý thứ tự khi dùng Target: `Suggest theo Target → Suggest RV → Analyze → Apply`.

Sau khi chạy, `_message` liệt kê từng phase dạng `P2: 49,800 / 50,000 (−0.4%) — Đạt`, kèm lý do nếu Chưa. Chế độ Cả level có thêm dòng đầu `Cả level: 548,000 / 550,000 (−0.4%) — Đạt`, và Target của từng phase là Target sau khi bù.

## 8. Export JSON

Thêm vào báo cáo: chế độ, Target từng phase, tổng đạt, lệch %. *(mình chọn)*

## 9. Kiểm thử

- Đơn vị: hàm tính tổng map (đúng đối tượng tính / không tính, Lock vẫn tính, RV / DeBuff / Multiplier không tính).
- Chia Target chế độ Cả level theo tỉ lệ (kể cả phase tổng 0), và bù lệch: phase 1 vượt thì phase sau nhận Target còn lại.
- Giảm số ở phase 1 không bị chặn bởi phase 2 còn số cũ (chỉ xét qua được phase đang cân).
- Node không tới được được nhân theo tỉ lệ Power vào phase.
- Suggest theo Target trên level dựng tay 1 phase và 3 phase: tổng vào sai số, mọi số ≥ 10 chia hết cho 10, baseline còn thắng, node Lock không đổi.
- Target không thể đạt → giữ bản gần nhất, có lý do, không trả bản thua.
- Chạy thử trên Level_5 (3 phase) và Level_45 với vài Target, ghi kết quả vào summary.

## 10. Để builder quyết

Cách hãm hệ số `s` (vd căn bậc hai của Target/tổng), điểm dừng sớm, cách tái dùng `ApplyEnemyRatio` / `SuggestItems`, bố cục chi tiết các ô trong window.
