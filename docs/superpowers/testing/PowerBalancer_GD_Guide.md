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
   - Vàng = giả định hoặc giới hạn mô phỏng (Teleport bỏ qua, Bomber giả định, Timer không tính…).

Tool đọc được: node nhiều entity (đánh theo **tổng Power**), Boss + Princess cùng node, phục kích (có kiếm → phản đòn, không có → mất Power = Power địch), Lever / Door / Fog, cửa phase, Range Enemy, Reward Room.

## 3. Thiết lập

| Mục | Ý nghĩa |
|---|---|
| Easy / Normal / Hard | Mục tiêu độ khó (xem §6). |
| Số lượt / kịch bản | 1.000 là đủ để xem; tăng khi cần chắc hơn. |
| Seed | Giữ nguyên để cùng dữ liệu → cùng kết quả. |
| Policy | Chỉ dùng khi so sánh. **Đếm hướng giải luôn dùng người chơi "hợp lý"** (không đánh địch mạnh hơn, không nhặt DeBuff gây chết). |
| Đi xuyên node đã xử lý | Bật = như game hiện tại. |
| Tính relic / giới hạn / cách chọn lá | Chỉ có tác dụng ở level ≥2 phase. Tắt thì không chạy kịch bản relic và **không chấm** mục tiêu "hướng nhờ relic" (cả Analyze lẫn Suggest). |
| Bomber | Trúng nổ sau trận / né được. |

## 4. Thứ tự làm

1. **Suggest Item thường** — Buff / DeBuff / Weapon / Armor / Boom theo tỉ lệ × Power lúc tới node; Multiplier chỉ kéo về khoảng min–max của Config. Nếu báo "Baseline chưa có lượt thắng…" thì làm bước 2 ngay.
2. **Suggest Enemy + Boss** — Power địch = tỉ lệ × Power lúc tới; tự chỉnh tỉ lệ cho tới khi đạt mục tiêu độ khó (hoặc giữ bản gần nhất và báo lý do).
3. **Suggest RV** — RV hấp dẫn nhưng mỗi món mở thêm tối đa 3 hướng thắng; đánh dấu **RV OP** cho món được phép vượt (tối đa theo Config, 0–2).
4. **Làm đẹp số** — tròn 2 chữ số có nghĩa (RV tròn xuống). Tool **tự Analyze lại** ngay sau đó.
5. Sửa tay ô Suggested nếu muốn; tick **Lock** để giữ nguyên node.
6. **Apply** từng node hoặc **Apply All** → xác nhận. Ghi vào override trong LevelConfig, có **Undo**. Asset entity dùng chung không đổi. Nếu bản nháp hiện tại chưa Analyze (vừa Suggest / sửa tay), tool hiện cảnh báo vàng và nhắc trong hộp xác nhận.
7. Chơi thử trong game.

## 5. Đọc báo cáo

- **Tổng quan**: ĐẠT / CHƯA ĐẠT, số hướng chính, tỉ lệ thắng, Power cuối **của lượt thắng** (P10 / trung vị / P90), Power cuối mỗi phase, lý do thua thường gặp.
- **Hướng giải**: mỗi hướng = tập enemy đã giết + tập item có lợi đã nhận (+ relic) trong từng phase, **không tính thứ tự**. Hướng chiếm < 2% lượt thắng là hướng phụ. Node hiệu ứng < 5% Power lúc tới không tính vào chữ ký (gộp khác biệt nhỏ).
- **Relic**: so sánh giới hạn 0 / 2 / 3 / 4 / 5; hiệu quả từng relic **trên map này** (Thấp / Vừa / Cao) đo bằng cặp lượt chơi cùng đường đi, có và không nhận relic; top combo; pool nháp (lọc relic vô dụng, Save As Level-Specific Pool).
- **RV**: không RV / từng món / tất cả — Power trước/sau, hướng mới, tỉ lệ so với enemy mạnh nhất.
- **Cảnh báo**: Impossible Node, Level cần relic, Mandatory Relic, Dominant Route, Dead Route, Relic Too Strong (mặc định tắt — đặt ngưỡng trong Config), Relic Useless, Boss Too Easy / Too Hard, RV vượt giới hạn.
- **Export JSON** để lưu / gửi.

Không thấy lượt thắng trong mẫu **không** chứng minh level không thể thắng.

## 6. Mục tiêu độ khó (Config, chỉnh được)

| | Level 1 phase | Level ≥2 phase |
|---|---|---|
| Easy | tỉ lệ thắng ≥ 85% và ≥ 3 hướng | như bên trái (tổng hướng) |
| Normal | 3–5 hướng | 3–5 hướng, relic đóng góp 2 |
| Hard | 1–2 hướng | 3 hướng, relic tạo 2 |

"Relic đóng góp" = hướng chỉ thắng được khi có relic (kịch bản relic giới hạn 3 và 4).

**Relic quyết định thắng** (GD chốt): ở kịch bản relic, tool chạy lại từng lượt thắng theo đúng đường đi và đúng các lá đã chọn, chỉ bỏ riêng một lá. Bỏ lá nào mà lượt đó thua thì lá đó là **relic quyết định**. Chữ ký hướng chỉ ghi relic quyết định; relic đi kèm (không ảnh hưởng thắng/thua) bị bỏ qua.
- Cùng đường A, thắng nhờ Power Boost và thắng nhờ Power Growth → **2 hướng nhờ relic**.
- Cùng đường A + Power Boost, lá còn lại là First Blood hay Kill Combo → vẫn **1 hướng**.
- Đường thắng được cả khi không relic → không tính là hướng nhờ relic (vd Level_MP_P1 hiện ra 0 vì baseline thắng 100%).

## 7. Giới hạn cần nhớ

- Teleport bị bỏ qua (chỉ đi theo cạnh graph).
- Bomber dùng giả định trúng / né, không mô phỏng vị trí nổ.
- Không mô phỏng Timer, Revive, Booster, Ads booster.
- Item `autoCollect` tính như item thường (runtime hiện không dùng cờ này).
- Tỉ lệ mặc định trong Config là bản thử: ví dụ Level_6 (Power khởi đầu 10) đề xuất ra số rất nhỏ — GD chỉnh `buffRatio` / `enemyRatio` cho hợp curve thật.
- Last Resort: tool tự dùng khi có enemy kề không đánh thường được (runtime để người chơi chọn mục tiêu). Sau khi hạ, player vào node đó như runtime; node có Princess → thắng ngay.
- Fog không có Required Trigger Id: runtime không bao giờ mở → tool coi node luôn bị che và báo cảnh báo vàng.
- Save As Level-Specific Pool: Undo chỉ bỏ gán pool khỏi level; file pool vẫn còn trong thư mục, xoá tay nếu không dùng.
