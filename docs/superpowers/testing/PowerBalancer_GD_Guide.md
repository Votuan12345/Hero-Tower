# Hướng dẫn dùng Level Power Balancer (bản mới)

Menu: **HeroTower → Power Balancer → Open Tool**. Thay cho prototype cũ (xoá bản prototype trên máy GD khi bản này dùng ổn).

Tool chỉ cân **con số**. GD vẫn quyết định layout, kết nối, mechanic. Mọi đề xuất nằm trong **bản nháp** cho tới khi bấm Apply.

## 1. Chuẩn bị

- Lưu map prefab và graph (Map Graph Editor) với đúng các đường người chơi được đi. Tool đọc **prefab đã lưu**, không đọc thay đổi chưa lưu trong scene.
- Lần đầu: bấm **Tạo Balance Config mặc định** (tạo `Assets/_Game/Data/Configs/PowerBalancer/BalanceConfig.asset`). Mọi tỉ lệ / ngưỡng nằm ở đây — **giá trị mặc định là bản thử**, GD chỉnh theo dữ liệu thật.

## 2. Nạp level

1. **Root Level**: LevelConfig của level; level nhiều phase thì chọn **phase 1** (tool tự đi theo `nextPhases`).
2. **Relic Database**: tự tìm; cần cho level ≥2 phase.
3. Bấm **Validate / Reload**.
   - Đỏ = phải sửa mới tính được (thiếu Map Prefab Editor, node trùng / thiếu trong graph, không có goal, Door cần Trigger mà không Lever nào có…).
   - Vàng = giả định hoặc giới hạn mô phỏng (Bomber giả định, Timer không tính, node ảo bị bỏ qua…).

Tool đọc được: node nhiều entity (đánh theo **tổng Power**), Boss + Princess cùng node, phục kích (có kiếm → phản đòn, không có → mất Power = Power địch), Lever / Door / Fog, cửa phase, Range Enemy, Reward Room.

## 3. Thiết lập

| Mục | Ý nghĩa |
|---|---|
| Độ khó chung (Easy / Normal / Hard) | Mục tiêu chấm Đạt / Chưa đạt cho cả level (xem §6); phase để "Theo độ khó chung" cũng lấy tỉ lệ đề xuất theo ô này. |
| Các phase của level | Danh sách root + `nextPhases` (bấm để ping config). Mỗi phase chọn độ khó riêng → chỉ đổi **tỉ lệ đề xuất** của phase đó (enemyRatio, bossRatio, buff/debuff, multiplier, khoảng Boss). Tool nhớ lựa chọn theo từng LevelConfig (EditorPrefs của máy). |
| Số lượt / kịch bản | 1.000 là đủ để xem; tăng khi cần chắc hơn. |
| Seed | Giữ nguyên để cùng dữ liệu → cùng kết quả. Mỗi phase có seed riêng: sửa phase trước không làm lệch random của phase sau. |
| Policy | Chỉ dùng khi so sánh. **Đếm hướng giải luôn dùng người chơi "hợp lý"** (không đánh địch mạnh hơn, không nhặt DeBuff gây chết). |
| Đi xuyên node đã xử lý | Bật = như game hiện tại. |
| Tính relic / giới hạn / cách chọn lá | Chỉ có tác dụng ở level ≥2 phase. Tắt thì không chạy kịch bản relic và **không chấm** mục tiêu "hướng nhờ relic" (cả Analyze lẫn Suggest). |
| Bomber | Trúng nổ sau trận / né được. |

## 4. Thứ tự làm

1. **Suggest Item thường** — Buff / DeBuff / Weapon / Armor / Boom theo tỉ lệ × Power lúc tới node; Multiplier chỉ kéo về khoảng min–max của Config. Nếu báo "Baseline chưa có lượt thắng…" thì làm bước 2 ngay.
2. **Suggest Enemy + Boss** — Power địch = tỉ lệ × Power lúc tới; tự chỉnh tỉ lệ cho tới khi đạt mục tiêu độ khó (hoặc giữ bản gần nhất và báo lý do).
3. **Suggest RV** — RV hấp dẫn nhưng mỗi món mở thêm tối đa 3 hướng thắng; đánh dấu **RV OP** cho món được phép vượt (tối đa theo Config, 0–2).
4. **Làm đẹp số** — tròn 2 chữ số có nghĩa và luôn chia hết cho 10 (47 → 50, 1234 → 1200); số < 10 giữ nguyên; RV tròn xuống; Multiplier không đổi. Đổi bội số ở `prettifyMultiple` trong Balance Config (1 = tắt). Tool **tự Analyze lại** ngay sau đó.
5. Sửa tay ô Suggested nếu muốn; tick **Lock** để giữ nguyên node.
6. **Apply** từng node hoặc **Apply All** → xác nhận. Ghi vào override trong LevelConfig, có **Undo**. Asset entity dùng chung không đổi. Nếu bản nháp hiện tại chưa Analyze (vừa Suggest / sửa tay), tool hiện cảnh báo vàng và nhắc trong hộp xác nhận.
7. Chơi thử trong game.

Mọi số do các nút Suggest sinh ra (Item, Enemy + Boss, RV, Target) đều làm tròn: số ≥ 10 thì chia hết cho 10. Hai nút Suggest Item / Enemy + Boss **không** khống chế tổng, nên số vẫn có thể rất to ở phase sau vì Power cộng dồn. Vì vậy khi bật Target Power, **hai nút này bị khoá**. Chọn "Không dùng" để mở lại.

### 4b. Dùng Target Power (khống chế độ lớn của số)

**Tổng Power của map** = Enemy + Boss + Buff không RV + Ambush, tính trên **mọi node** của map, kể cả node Lock và node không tới được. DeBuff, Multiplier và RV không cộng vào tổng nhưng vẫn được mô phỏng. Mỗi dòng phase luôn hiện tổng hiện tại.

1. Ở khối **Các phase của level**, chọn **Target Power**:
   - **Cả level**: nhập 1 Target cho tổng mọi map. Tool chia cho từng phase theo cột **% chia**, mặc định đều; bấm **Lấy tỉ lệ hiện tại** để giữ hình level đang có. Phase nào lệch thì **các phase sau bù lại**, kết quả chấm 1 Đạt / Chưa cho cả level.
   - **Từng phase**: mỗi phase nhập Target riêng, chấm riêng.
2. Bấm **Suggest theo Target**. Tool cân lần lượt phase 1 → 2 → 3:
   - Buff (trong khoảng `targetBuffScaleMin..Max`) chỉnh trước.
   - Khi Buff chạm biên mới lệch tỉ lệ enemy, trong `±targetEnemyRatioBand`.
   - Mọi số ≥ 10 chia hết cho 10. Bản trả về luôn thắng được.
3. Đọc message: `P2: 49,800 / 50,000 (−0.4%) — Đạt`. Khi **Chưa**:
   - "Power vào phase quá lớn so với số node cộng dồn": map nhiều enemy và mỗi enemy hạ được cộng vào Power, nên luật tỉ lệ không cho tổng xuống thấp hơn. Cách xử lý: giảm Target phase trước, giảm Start Power, hoặc bớt node. `targetEnemyRatioBand = 0.75` vẫn cho hạ enemy, nhưng từ 2026-10-20 bị chặn bởi sàn tiến trình (§4c): enemy mở đầu không xuống dưới mốc phase trước, không tụt dưới 80% enemy liền trước.
   - "Power vào phase quá nhỏ": làm ngược lại, hoặc nới `targetBuffScaleMax`.
   - "Chưa hội tụ": tăng `targetIterations` hoặc `targetTolerance`.
4. Tiếp tục **Suggest RV → Analyze → Apply** như thường.

Sai số mặc định ±10% (`targetTolerance`). Export JSON có khối `targets`.

### 4c. Nhịp sức mạnh theo tiến trình (2026-10-20)

Cả **Suggest Enemy + Boss** lẫn **Suggest theo Target** giờ kẹp số theo graph (không theo tên node / thứ tự danh sách):

| Luật | Nghĩa |
|---|---|
| **Mốc cuối phase** | Tool tự tìm node enemy mà **mọi đường** tới đích phase đều phải đánh, lấy node gần đích nhất (thường là Boss / enemy đích). |
| **Nối tiếp phase** | Enemy **mở đầu** từng nhánh của phase sau (enemy đầu tiên gặp được, item / node trống trước nó không tính) phải **> mốc phase trước** và **< Power lúc tới**. Ví dụ Level_35: P1 Boss 2,222 → enemy mở đầu P2 > 2,222 (làm tròn **lên**, vd 2,300). |
| **Trần phase** | Enemy thường < enemy ở node đích; đích không có enemy thì < enemy mạnh nhất trên đường bắt buộc. Boss được miễn. |
| **Tụt nhịp** | Enemy < `paceDropRatio` (0.8) × enemy liền trước. |
| **Tăng đột ngột** | Enemy thường > (`enemyRatio` + `paceSpikeMargin` 0.2) × Power lúc tới. |
| **Tường relic** | Thiếu hướng nhờ relic (Normal / Hard, level ≥2 phase, pool có relic) → nâng Boss / enemy đích từ `bossRatioMax` lên tới `relicWallRatioMax` (1.1) × Power lúc tới, phase cuối → đầu. Không đặt ở nhánh phụ. Nâng mà làm baseline thua hết hoặc mất hướng chính thì dừng và báo. |

**Thứ tự ưu tiên khi xung đột** (trên thắng dưới): Lock → baseline còn thắng → nối tiếp phase → dưới trần → nhịp → mục tiêu độ khó → hướng nhờ relic → Target. Bị nhường thì message ghi **"CHƯA ĐẠT — bị nhường: …"** kèm node và số, ví dụ `1:Node_2: bị Lock = 50 ≤ mốc 2,222 (0:Node_11) — không đổi được.` hoặc `Target 500 < tổng tối thiểu 4,100 để enemy mở đầu P2 > mốc 2,222`. Vì vậy Target **không còn** kéo enemy mở đầu xuống ~5% Power lúc tới.

Node không lượt baseline nào tới thì giữ số và hiện "Chưa kiểm chứng".

## 5. Đọc báo cáo

- **Bảng Node** (sau Analyze): thêm cột **Power lúc tới (min · trung vị · max)**, **Tỉ lệ** (Suggested / trung vị), **Trạng thái** (`Mốc cuối Pn`, `Trần Pn`, `Tường relic`, `↑ Tăng`, `↓ Giảm`, `= Giữ`, `Chưa kiểm chứng`, ⚠ khi có cảnh báo). Bấm **▸** để xem lý do, mốc / trần, Power lúc tới theo từng kịch bản (baseline, relic, từng RV, tất cả RV) và cảnh báo của node.
- **Tổng quan**: ĐẠT / CHƯA ĐẠT, số hướng chính, tỉ lệ thắng, Power cuối **của lượt thắng** (P10 / trung vị / P90), Power cuối mỗi phase, lý do thua thường gặp.
- **Hướng giải** (đổi 2026-10-19): mỗi hướng = **con đường tới đích của từng phase**. Tool lần ngược từ node cuối (đích / cửa phase) về Start, mỗi bước lấy node kề mà người chơi đã đi qua sớm nhất. Enemy / item ăn thêm ngoài con đường đó **không** làm đổi hướng; node trống và cổng Teleport vẫn nằm trên đường. Hiển thị theo phase, ví dụ `Node_1>Node_6>Node_7>…>Node_24`. Đường chiếm < 2% lượt thắng là hướng phụ.
- **Relic**: so sánh giới hạn 0 / 2 / 3 / 4 / 5; hiệu quả từng relic **trên map này** (Thấp / Vừa / Cao) đo bằng cặp lượt chơi cùng đường đi, có và không nhận relic; top combo; pool nháp (lọc relic vô dụng, Save As Level-Specific Pool).
- **RV**: không RV / từng món / tất cả — Power trước/sau, hướng mới, tỉ lệ so với enemy mạnh nhất.
- **Cảnh báo**: Impossible Node, Level cần relic, Mandatory Relic, Dominant Route, Dead Route, Relic Too Strong (mặc định tắt — đặt ngưỡng trong Config), Relic Useless, Boss Too Easy / Too Hard (Boss đang là tường relic thì không báo), RV vượt giới hạn, và mới: Dưới mốc, Tụt nhịp (xét dọc hướng chính thật), Tăng đột ngột, Vượt trần, Cần relic (baseline không ai đánh nổi nhưng có relic thì được — đây là đường nhờ relic), Không vượt được, Kịch bản relic làm thua ở node baseline luôn qua (vd Forbidden Power).
- **Export JSON** để lưu / gửi (có thêm mảng `progression`: báo cáo theo node).

Không thấy lượt thắng trong mẫu **không** chứng minh level không thể thắng.

## 6. Mục tiêu độ khó (Config, chỉnh được)

| | Level 1 phase | Level ≥2 phase (**mỗi phase**) |
|---|---|---|
| Easy | tỉ lệ thắng ≥ 85% và ≥ 3 hướng | như bên trái |
| Normal | 3–5 hướng | 3–5 hướng mỗi phase, relic đóng góp 2–6 (cả level) |
| Hard | 1–2 hướng | 3 hướng mỗi phase, relic tạo 2–6 (cả level) |

**Đếm theo từng phase** (GD chốt 2026-10-19): mỗi phase có mục tiêu riêng theo **độ khó của phase đó** (dropdown trong danh sách phase; để trống = độ khó chung). Level **Đạt** khi mọi phase đạt. Ví dụ Level_50 với số GD đang để: P1 3 · P2 5 · P3 4 hướng → Đạt Normal. Ghép 3 phase thì có 13 tổ hợp, nhưng tool không chấm theo tổ hợp.

"Relic đóng góp" = hướng chỉ thắng được khi có relic (kịch bản relic giới hạn 3 và 4). **Đổi 2026-10-19:** gom các lượt thắng có relic quyết định theo **bộ relic quyết định** (vd `R[last_resort]`), nhóm chiếm ≥ 2% lượt thắng của kịch bản relic là 1 hướng, **kể cả khi đi đường baseline đã có**. Ví dụ Level_50: 7 hướng (last_resort, first_blood, power_boost, boom_master, kill_combo, lucky_step, forbidden_power).

**Relic quyết định thắng** (GD chốt): ở kịch bản relic, tool chạy lại từng lượt thắng theo đúng đường đi và đúng các lá đã chọn, chỉ bỏ riêng một lá. Bỏ lá nào mà lượt đó thua thì lá đó là **relic quyết định**. Chữ ký hướng chỉ ghi relic quyết định; relic đi kèm (không ảnh hưởng thắng/thua) bị bỏ qua.
- Cùng đường A, thắng nhờ Power Boost và thắng nhờ Power Growth → **2 hướng nhờ relic**.
- Cùng đường A + Power Boost, lá còn lại là First Blood hay Kill Combo → vẫn **1 hướng**.
- Đường thắng được cả khi không relic → không tính là hướng nhờ relic (vd Level_MP_P1 hiện ra 0 vì baseline thắng 100%).

## 7. Giới hạn cần nhớ

- Teleport: tới cổng thì sang cổng cùng Pair Id như runtime (dùng được 2 chiều). Range Enemy không bắn khi player vừa dịch chuyển tới.
- Node ảo (có trong Level SO / MapGraph nhưng không có trên Map Controller) bị bỏ qua như runtime; cảnh báo vàng ghi rõ tên node để dọn data.
- Bomber dùng giả định trúng / né, không mô phỏng vị trí nổ.
- Không mô phỏng Timer, Revive, Booster, Ads booster.
- Item `autoCollect` tính như item thường (runtime hiện không dùng cờ này).
- Tỉ lệ mặc định trong Config là bản thử: ví dụ Level_6 (Power khởi đầu 10) đề xuất ra số rất nhỏ — GD chỉnh `buffRatio` / `enemyRatio` cho hợp curve thật.
- Last Resort: tool tự dùng khi có enemy kề không đánh thường được (runtime để người chơi chọn mục tiêu). Sau khi hạ, player vào node đó như runtime; node có Princess → thắng ngay.
- Fog không có Required Trigger Id: runtime không bao giờ mở → tool coi node luôn bị che và báo cảnh báo vàng.
- Save As Level-Specific Pool: Undo chỉ bỏ gán pool khỏi level; file pool vẫn còn trong thư mục, xoá tay nếu không dùng.
