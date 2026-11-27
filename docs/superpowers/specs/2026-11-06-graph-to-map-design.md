# Map Từ Graph — dựng phôi map nhiều tầng từ sơ đồ node (thiết kế)

Ngày: 2026-11-06 · Nhánh: `relic-system` · Dùng lại phần lưu asset của Level Generator (spec `2026-10-28-level-generator-design.md`, Summary `LevelGenerator_Summary_1.md`).

Code mới: `Assets/_Game/Scripts/ToolEditor/Editor/GraphToMap/`, test: `ToolEditor/Editor/Tests/GraphToMap/`.

## 1. Vì sao

User có sơ đồ level dạng **node + đường nối** (vẽ 2D, node đặt tự do, đường chéo đủ góc, nhiều chỗ cắt nhau). Việc khó và tốn thời gian **không phải tô gạch** mà là **tự hình dung một khối map giả 3D nhiều tầng** dựng được sơ đồ đó:
- tầng nào cao, tầng nào thấp, cầu thang đặt ở đâu;
- các đường cắt nhau trên sơ đồ phải được "gỡ" ra;
- mỗi khối là sprite 2D một mặt, không phải hai khối nào cũng ghép được.

Hiện mất **khoảng 1 ngày cho 1 map**. User muốn một tool: đưa sơ đồ vào, ra **phôi map đúng hình khối** (sàn, tầng, tường, cầu thang, lan can), **không cần decor**. User chỉ còn việc sửa và trang trí.

Luật của game (user chốt):
- **Càng lên cao càng khó.** Start ở tầng thấp nhất, phía trước (dưới màn hình). Đích/Boss ở tầng cao nhất, phía sau (trên màn hình). Quái tầng trên phải mạnh hơn tầng dưới.
- Giữa hai tầng là mặt tường đứng. **Chỉ lên/xuống được bằng cầu thang**, không bay được.
- **Không có teleport** nếu sơ đồ không có node teleport. Chỗ cắt nhau chỉ được giải bằng sắp lại vị trí + phân tầng + cầu thang.
- Trên cùng một tầng, hai node cạnh nhau mà **không nối nhau** thì nên có vật cản (lan can, tường…) ngăn ra. Nếu khó thì bỏ, user tự thêm.

Ảnh tham khảo của user: map nhiều tầng kiểu bậc thang, mỗi tầng là mặt sàn rộng chứa vài node, cầu thang nối tầng, lan can ở mép, tường bao phía sau.

## 2. Mục tiêu / Không làm / Thất bại nếu

**Mục tiêu**
- G1. Đọc một **file text** mô tả node + đường nối (§4), không cần ảnh.
- G2. **Gán tầng** cho từng node theo luật "càng xa Start càng cao, đích cao nhất" (§6).
- G3. **Sắp node lên lưới isometric**, lấy thứ tự từ sơ đồ của user làm gốc, rồi nắn lại cho **không đường nào cắt nhau** và đường chỉ chạy theo trục lưới (§7).
- G4. **Dựng khối**: sàn, tường mặt đứng, cầu thang, lan can, tường bao (§8).
- G5. **Lưu** `LevelConfigSO` + `MapGraphSO` + prefab map. Bấm Play là chơi được, nhân vật đi đúng qua cầu thang (§9).
- G6. Xem trước bố cục trong cửa sổ tool trước khi lưu. Cùng file text + cùng seed thì ra đúng bản cũ.

**Không làm**
- Không decor (đèn, cờ, đầu lâu, cỏ…), không mây/nền.
- Không cầu vượt, không tự thêm teleport.
- Không tự xếp số Power. Số lấy nguyên từ file text. Tool chỉ **cảnh báo** chỗ quái tầng trên yếu hơn tầng dưới.
- Không sửa level 1–80, không ghi đè file đã có, không tự thêm vào `LevelDatabase` (giống Level Generator).
- Không hỗ trợ cửa / lever / sương mù / teleport ở bản này (§11).
- Không học luật ghép khối từ map cũ. Khối được chọn qua bảng "bộ khối" theo theme (§8.1).

**Thất bại nếu**
- Map ra mà nhân vật đi xuyên tường, hoặc lên tầng không qua cầu thang.
- User mở prefab ra vẫn phải nghĩ lại hình khối từ đầu (tức phôi sai cấu trúc tới mức không sửa được mà phải xếp lại).
- Tool im lặng dựng bừa khi sơ đồ không xếp được. Phải báo rõ lý do và cạnh/node gây lỗi.

## 3. Cách làm đã chọn

Đã cân nhắc (user chọn A, làm theo 2 bước):

| Cách | Nội dung | Đánh đổi |
|---|---|---|
| **A. Tự động toàn bộ** (chọn) | Graph → gán tầng → sắp lên lưới → dựng khối → prefab | Mất công nhất nhưng bỏ hẳn phần "tưởng tượng" và phần tô tay |
| B. Chỉ ra bản vẽ thi công | Tool sắp + gán tầng, hiện bản vẽ; user tô bằng Map Composer | Nhanh làm, nhưng user vẫn tô tay từng khối |
| C. Ghép mảnh mẫu | User làm sẵn prefab mảnh (đoạn thẳng, góc, cầu thang); tool ghép | Không phải giải ghép khối, nhưng map lặp và phải làm bộ mảnh cho mỗi theme |

**Vị trí node** (user chốt cách kết hợp): không lấy nguyên vị trí trên sơ đồ (giữ cả chỗ cắt nhau, không dựng được), cũng không để tool tự đặt hoàn toàn (khó đối chiếu với bản vẽ). Tool **lấy thứ tự trước/sau, trái/phải từ sơ đồ** rồi **dời ít nhất có thể**. Node có toạ độ ghim thì không dời.

**Hai bước giao hàng:**

| Bước | Nội dung | User kiểm bằng |
|---|---|---|
| **1** | Đọc text, gán tầng, sắp lên lưới, xem trước trong cửa sổ, lưu 3 file. Prefab chỉ có node + **sàn phẳng mỗi ô có ghi số tầng** + waypoint đường đi | Nhìn bố cục: tầng đúng chưa, có giống sơ đồ không, có đi được không |
| **2** | Dựng khối thật: tường, cầu thang, lan can, tường bao | Mở prefab, so với map xếp tay |

Mỗi bước có plan riêng. Spec này mô tả cả hai.

## 4. Đầu vào: file text

Một file `.txt` (hoặc dán thẳng vào ô text trong cửa sổ). Mỗi dòng một mục, `#` là chú thích. Ví dụ theo sơ đồ user gửi:

```
level 81
theme 1
start 100
floors 3          # số tầng tối đa, bỏ trống = tự chọn

# id    loại     số     [@ x,y]   (x,y = toạ độ trên sơ đồ, không bắt buộc)
S       start           @ 0,4
B1      buff     5      @ 1,1
M1      reward   12     @ 2,1
E2      enemy    15     @ 3,1
E1      enemy    9      @ 1,4
X1_2    trap     4      @ 2,4
X2_2    enemy    17     @ 3,4
X2_3    range    20     @ 4,2
X1_1    range    10     @ 1,7
X2_1    buff     5      @ 2,7
X3_1    range    17     @ 3,7
X3_2    trap     6      @ 4,6
BOSS    boss     28     @ 5,4  !     # "!" = ghim, không được dời

# đường nối (vô hướng)
S-B1 S-E1 S-X1_1 S-X2_1 S-X3_1
B1-M1 M1-E2 E1-E2 E2-BOSS
X1_1-X2_1 X2_1-X3_1 X1_1-X1_2 X1_2-X2_2 X2_1-X2_2
X2_2-X2_3 X2_2-BOSS X2_3-BOSS X3_1-X3_2 X3_2-BOSS
```

- **`theme N`** là theme **khối map** (Theme1–3). Theme quái là dòng riêng không bắt buộc `enemy skeleton|goblin|demon`; thiếu thì lấy mặc định theo theme map (Theme1 → Goblin, Theme2 → Demon, Theme3 → Skeleton, như Level 25).
- **Loại:** `start, enemy, range, bomber, boss, buff, buffrv, trap, reward, ambush, endroom, princess`. Ánh xạ sang `GenEntityKind` có sẵn. Số của `trap` ghi dương, tool tự hiểu là trừ.
- **Đích:** node `boss` / `endroom` / `princess`, hoặc dòng `goal <id>` nếu cần chỉ rõ. Đúng một đích.
- **Toạ độ sơ đồ** chỉ dùng để lấy **thứ tự**: x lớn hơn = gần đích hơn (sau màn hình), y lớn hơn = phía dưới sơ đồ. Node thiếu toạ độ thì tool tự đặt.
- **Id trong file** (E1, X1_2…) chỉ là nhãn. Khi lưu, tool đánh lại `Node_1…Node_N` (Start là `Node_1`, Level Generator và `GenGraphBuilder.Number` yêu cầu dạng này). Bảng đối chiếu nhãn ↔ `Node_N` hiện trong cửa sổ và ghi vào báo cáo.
- **Lỗi đầu vào phải báo theo dòng:** id trùng, đường nối tới id không có, đồ thị không liên thông, không có hoặc có nhiều hơn một Start/đích, loại không hỗ trợ.

## 5. Luồng chạy

```
File text ──Parse──▶ GraphSpec (node, cạnh, toạ độ sơ đồ)
                       │
                       ▼
                 Gán tầng (§6) ──▶ cảnh báo độ khó theo tầng
                       │
                       ▼
                 Sắp lên lưới (§7) ──thất bại──▶ báo cạnh/node gây lỗi, dừng
                       │
                       ▼
                 TerrainPlan: mỗi ô thô = (tầng, loại: sàn/cầu thang/trống, khu)
                       │
          ┌────────────┴─────────────┐
          ▼                          ▼
   Xem trước trong cửa sổ      Dựng khối (§8) ──▶ Lưu 3 file (§9)
```

**Hướng phụ thuộc** (đúng nguyên tắc dự án: thuật toán ở class C# thuần, cửa sổ mỏng):

```
GraphToMapWindow (EditorWindow, chỉ form + xem trước + nút)
      │
      ▼
GraphToMapPipeline ──▶ GraphSpecParser ──▶ FloorAssigner ──▶ GridLayouter ──▶ TerrainPlan
      │                                                                        │
      ▼                                                                        ▼
GenAssetFactory / GenSaver (có sẵn, Level Generator)            TerrainBuilder (bước 2, dùng TerrainKitSO)
```

Mọi mũi tên một chiều. Parser, FloorAssigner, GridLayouter, TerrainPlan là class thuần, test EditMode được không cần scene. Chỉ `TerrainBuilder` và phần lưu đụng tới Unity object.

## 6. Gán tầng

**Đầu vào:** đồ thị, Start, đích, số tầng tối đa `F` (mặc định tự chọn: 3 nếu đường ngắn nhất Start→đích ≥ 4 bước, ngược lại 2; tối đa 4).

**Luật:**
1. Start ở tầng 0, đích ở tầng `F-1`.
2. Mỗi node khác: gọi `a` = số bước ngắn nhất từ Start, `b` = số bước ngắn nhất tới đích. Tầng gợi ý = `round((F-1) × a / (a + b))`.
3. Hai node nối nhau **lệch tối đa 2 tầng**. Lệch 2 → hai cầu thang liên tiếp có chiếu nghỉ ở giữa. Lệch nhiều hơn thì kéo node lại gần cho đủ luật.
4. Tầng cao nhất được chứa thêm node khác ngoài đích (như ảnh tham khảo, boss chung mặt sàn với vài node). Luật chỉ là đích phải ở tầng cao nhất.
5. Node ghim toạ độ không ảnh hưởng tầng.

**Kiểm độ khó theo tầng (chỉ cảnh báo, không sửa số):** với mỗi cặp quái (enemy/range/bomber/boss) ở tầng `t` và `t+1` **trên cùng một đường đi lên**, nếu quái tầng trên có số nhỏ hơn quái tầng dưới thì báo dòng cảnh báo `X2_3 (tầng 2, 20) yếu hơn E2 (tầng 1, 15)?`. User tự sửa số hoặc ghi tầng tay.

**Ghi tầng tay:** cho phép thêm `floor=N` sau node trong file text để ép tầng. Tool vẫn kiểm luật 3.

## 7. Sắp lên lưới

### 7.1 Lưới thô

- Mỗi **ô thô** = một tấm sàn lớn (`san_wall` Theme1 rộng ≈ 4.86 ô lưới nhỏ của `MapLayoutSO`; kích thước thật lấy từ `blockWidth`/`blockDepth` của khối sàn trong bộ khối, §8.1).
- Ô thô ánh xạ sang ô của `MapLayoutSO` theo số đo ở §8.1.
- Hai trục `u`, `v` của lưới thô trùng hai cạnh của tấm sàn isometric (cả hai chạy chéo trên màn hình). "Phía sau" = **lên trên màn hình** = `u + v` tăng; "ngang" = `u − v`. *(Builder check — mình quyết: giống ảnh tham khảo, tầng lùi về sau theo cả hai trục như kim tự tháp, tường lộ ở cả hai mặt trước.)*
- Luật tầng: ô `(u,v)` tầng `t` thì ô sau nó `(u+1,v)` và `(u,v+1)` nếu có sàn phải ở tầng `≥ t`, **trừ** khi hai ô thuộc hai khu khác nhau ngăn bằng lan can (khi đó mép thấp hơn ở phía sau sẽ bị che, builder ghi cảnh báo). Nhờ vậy mặt tường đứng luôn quay ra trước.
- Mỗi tầng chiếm một dải theo hướng `u + v`; dải có thể so le.

### 7.2 Đặt node

- Toạ độ sơ đồ: x → trục sâu (đã gần khớp với tầng), y → trục ngang (trên sơ đồ = trái màn hình, dưới sơ đồ = phải màn hình; builder có thể lật nếu đẹp hơn, ghi lại).
- Mỗi node chiếm 1 ô thô. Hai node không chung ô. Node có **hơn 4 đường nối** (ví dụ `S` trong mẫu có 5) chiếm một **phòng 2×2 ô** để đủ cạnh cho các dải đi ra. *(Builder check — mình quyết.)*
- Giữ **thứ tự ngang** của các node trong cùng tầng theo y của sơ đồ. Được phép giãn khoảng cách.

### 7.3 Vạch đường

- Mỗi đường nối thành **một dải ô thô liên tục**, chỉ đi theo trục sâu hoặc trục ngang, rẽ được (chữ L, chữ Z).
- Dải của hai khu khác nhau **không dùng chung ô** và không cắt nhau. Dải **trong cùng một khu** (§7.5) được đi chung ô sàn: trên mặt sàn rộng, hai đường đi qua cùng một ô là bình thường; waypoint vẫn tách theo từng đường. *(Builder check — mình quyết.)*
- Đường cùng tầng: mọi ô cùng tầng đó. Đường khác tầng: có **ô cầu thang** ở chỗ đổi tầng, cầu thang chạy theo trục `u` hoặc `v` (đi lên = đi về phía sau), hướng còn lại dùng lật X.
- Ưu tiên dải ngắn, ít rẽ.

### 7.4 Tìm bố cục

- Đây là bài toán tìm kiếm: thử đặt node (giữ thứ tự), vạch đường, nếu kẹt thì dời node hoặc đổi thứ tự cạnh, lặp có giới hạn. Điểm cho mỗi bố cục: tổng độ dài dải + số chỗ rẽ + độ lệch so với thứ tự sơ đồ + diện tích map. Lấy bố cục điểm tốt nhất trong `N` lần thử có seed.
- **Thất bại** khi hết số lần thử: báo cạnh không vạch được và node liên quan. Nếu đồ thị **không phẳng** (không có cách vẽ nào không cắt nhau) thì báo thẳng như vậy, kèm một cặp cạnh gây cắt.
- Thuật toán cụ thể để builder chọn (§12), miễn đáp ứng luật trên và chạy dưới vài giây với ≤ 30 node.

### 7.5 Khu (vùng sàn liền)

- Gom các ô sàn **cùng tầng, kề nhau và thuộc cùng một nhóm node nối với nhau bằng đường cùng tầng** thành một **khu**.
- Hai ô kề nhau cùng tầng nhưng khác khu → cạnh chung là chỗ đặt **lan can ngăn** (§8.3).
- Có thể **lấp thêm** ô sàn trống giữa các dải cùng khu cho mặt sàn rộng như ảnh tham khảo (tuỳ chọn "Lấp sàn", mặc định bật), miễn không nối liền hai khu khác nhau.

## 8. Dựng khối (bước 2)

### 8.1 Bộ khối theo theme

`TerrainKitSO` (một asset cho mỗi theme, Theme1/2/3), chọn từ các `MapBlockDataSO` có sẵn trong `Data/Configs/Create Map/Block/ThemeN`:

| Ô | Dùng cho |
|---|---|
| Sàn | Mặt sàn mỗi ô thô (Theme1: `san_wall`) |
| Tường cạnh trái / cạnh phải | Mặt đứng giữa hai tầng (`EdgeType.LeftEdge` / `RightEdge`, ví dụ `wall_1` / `wall_2`) |
| Góc | Chỗ mặt tường trái gặp mặt tường phải (`EdgeType.Corner`) |
| Cột chân | Phần đứng dưới tấm sàn tầng cao (`wall_00`) |
| Cầu thang | `stair5` (+ lật X cho hướng còn lại) |
| Lan can trái / phải | Mép sàn không có cầu thang, chỗ ngăn khu |
| Tường bao | Phía sau tầng cao nhất (`wall_hight`) |
| Chiều cao 1 tầng | Số đơn vị world mà tấm sàn tầng trên bị đẩy lên |

**Map mẫu (user chốt): Level 20**, `Assets/_Game/Prefabs/Map/Map_Level20.prefab` (chính là ảnh tham khảo). Builder đo **trên transform thật** của các object trong prefab này (tên object `Terrain_x_y_…` có thể lệch vị trí thật vì đã kéo tay / `extraOffset`, đừng tin tên): kích thước ô thô, chiều cao một tầng, độ lệch đặt tường/cầu thang/lan can. Kết quả ghi vào bộ khối đầu tiên; các theme khác user điền hoặc copy rồi chỉnh.

Khối mà Level 20 đang dùng (đọc từ prefab), làm bộ khối mặc định đầu tiên:

| Vai trò | Khối trong Level 20 | Layer Slot |
|---|---|---|
| Sàn | `san_grass`, `san_wall`, `san` (Theme1) | L1 |
| Cột chân dưới sàn cao | `wall_00` | L1 |
| Tường mặt đứng trái / phải | `brick_wall1_2` / `brick_wall1_4` | L3 |
| Cầu thang | `stair5` (+ `stair3_2`) | L3 |
| Lan can | `wall_3`, `wall_4`, `wall_5` (Theme2) | L4 |

**Layer Slot dùng theo loại khối, không theo tầng** (đọc từ Level 20): L1 = sàn + cột chân + nền, L3 = tường đứng + cầu thang, L4 = lan can / tường trên. Mọi tầng dùng chung slot. Tool làm đúng như vậy. Độ cao tầng vì thế phải được thể hiện bằng **vị trí** (dời ô và/hoặc `extraOffset`), builder đo cách Level 20 đang làm rồi làm theo.

### 8.2 Luật đặt

- **Sàn:** mỗi ô sàn/ô node một tấm sàn, đẩy lên `tầng × chiều cao 1 tầng`.
- **Mặt tường đứng:** với mỗi ô sàn, cạnh quay về **phía trước màn hình** (trái-dưới, phải-dưới) mà ô bên cạnh **thấp hơn hoặc trống** → đặt tường cạnh đó, chồng đủ số tầng chênh. Chỗ hai cạnh gặp nhau → khối góc.
- **Cầu thang:** ô cầu thang đặt khối cầu thang hướng về tầng cao, chân nằm ở ô tầng thấp.
- **Lan can:** cạnh của ô sàn giáp ô thấp hơn mà không có cầu thang; cạnh chung của hai khu khác nhau cùng tầng (bật/tắt bằng ô tick "Lan can ngăn khu").
- **Tường bao:** cạnh phía sau của các ô thuộc tầng cao nhất.
- **Thứ tự vẽ (sortingOrder):** theo cách Map Composer đang làm (`autoSortByWorldY`, `_sortYMultiplier`, cộng thêm theo `blockHeight`). Builder dùng lại đúng công thức đó để khối mới chồng đúng với khối user thêm tay sau này.

### 8.3 Cách lưu terrain

Ghi khối theo **đúng cấu trúc Level Authoring Tool** (`LevelAuthoringWindow`, menu `HeroTower/Level Authoring Tool`, là tool đã tạo ra các object `Terrain_…` trong map thật; *Map Composer chỉ giữ 1 khối/ô nên không dùng*): một `MapLayoutSO` mới (`MapLayout_<level>`), root `GD_Terrain_Root`, object tên `Terrain_<x>_<y>_L<slot+1>_<tên khối>` kèm marker như tool đó tạo, sortingOrder theo đúng công thức layer base của tool đó. Như vậy user mở Level Authoring Tool là sửa/tô tiếp được ngay. *(Builder check — mình quyết sau khi đọc code.)*

Độ cao tầng và Layer Slot làm giống Level 20 (§8.1).

## 9. Lưu asset

- Dùng lại `GenAssetFactory.Create` / `WriteValues` và `GenSaver` của Level Generator: dựng `GenMap` từ kết quả §6–§7 (Cell, Neighbors, Kind, Value), số Power lấy từ file text.
- Tên và chỗ lưu giống Level Generator: `Level_<N>.asset`, `MapGraph_Layout_<N>.asset`, `Prefabs/Map/Map_Level<N>.prefab`. **Trùng file thì chặn cả 3.**
- **Vị trí node** trong `MapGraphSO` = tâm tấm sàn của ô node, cộng độ cao tầng.
- **Waypoint** mỗi đường nối: tâm các ô trên dải (§7.3), qua chân và đỉnh cầu thang, ghi bằng `MapGraphSO.SetWaypoints`. Nhân vật phải đi theo dải, không đi đường thẳng xuyên tường.
- Prefab bước 1: node như prefab demo hiện tại + sàn phẳng tạm cho mỗi ô (màu theo tầng, ghi số tầng). Bỏ sprite "đường nối thẳng" của prefab demo vì đã có dải ô.
- Prefab bước 2: thay sàn tạm bằng khối thật (§8).
- Cần tách phần dựng prefab của `GenSaver.BuildPrefab` để nhận thêm "lớp terrain" và waypoint, và cho `GenAssetFactory.Create` nhận **hàm tính vị trí node** (mặc định vẫn là `GenGraphBuilder.Position`). Chỉ thêm tham số tuỳ chọn / overload, **không đổi hành vi** Level Generator (test Level Generator phải vẫn xanh). *(Builder check — mình quyết.)*

## 10. Cửa sổ tool

Menu `HeroTower/Map Từ Graph`.

- Ô chọn file text hoặc ô dán text, các ô: Level, Theme, Start Power, Số tầng (ghi đè dòng trong file), Seed, "Lấp sàn", "Lan can ngăn khu".
- Nút **Dựng thử**: chạy §6–§7, hiện xem trước: lưới ô thô nhìn từ trên xuống, tô màu theo tầng, ghi nhãn node, vẽ dải đường và cầu thang. Bên cạnh là bảng node: nhãn, `Node_N`, loại, số, tầng.
- Khung **Báo cáo**: lỗi đầu vào, cảnh báo độ khó theo tầng, cạnh không vạch được, cạnh cần lan can mà thiếu khối.
- Nút **Dựng lại (seed khác)** và **Lưu**.

## 11. Ngoài phạm vi bản này

- Cửa + lever, sương mù, teleport, level 3 phase: chưa hỗ trợ. File text có các loại này → báo lỗi "chưa hỗ trợ".
- Decor, mây, nền, đèn, cờ.
- Tự sinh sơ đồ: đã có Level Generator. Sau này có thể nối: Level Generator sinh graph → tool này dựng terrain.

## 12. Để builder tự quyết

- Thuật toán sắp lưới và vạch đường (§7.4), số lần thử, hàm điểm cụ thể.
- Cách lật trục ngang (§7.2) nếu bố cục đẹp hơn.
- Màu và kiểu xem trước.
- Kích thước ô thô và độ cao tầng: đo từ map thật (§8.1).

## 13. Kiểm thử

**EditMode (class thuần):**
- Parser: file mẫu ở §4 đọc đúng 13 node, 19 cạnh; từng loại lỗi đầu vào báo đúng dòng.
- Gán tầng: Start = 0, đích = F-1, mọi cạnh lệch ≤ 2; ép `floor=N` được tôn trọng; cảnh báo độ khó bắn đúng ca.
- Sắp lưới: với sơ đồ §4 và vài đồ thị phẳng ngẫu nhiên ≤ 30 node: không hai dải chung ô, dải chỉ theo trục, ô cầu thang đúng chỗ đổi tầng, tầng cao luôn nằm sau tầng thấp cùng cột. Đồ thị không phẳng (K3,3) → báo lỗi, không ném exception.
- Cùng seed → cùng kết quả.
- Khu và lan can: hai khu cùng tầng kề nhau → có cạnh lan can.
- Toàn bộ EditMode hiện có (Level Generator, PowerBalancer…) vẫn xanh.

**Chơi thử (user):**
1. Dán sơ đồ §4, Dựng thử, xem bố cục có giống sơ đồ không, tầng có hợp lý không.
2. Lưu Level 81, thêm vào LevelDatabase, bấm Play: nhân vật đi đúng dải, lên tầng qua cầu thang.
3. Bước 2: mở prefab, so hình khối với map xếp tay; mở Map Composer sửa thử vài khối.
4. Đo thời gian: từ file text tới map đã trang trí xong, so với khoảng 1 ngày hiện tại.

## 14. Đã chốt sau builder check

1. Map mẫu: **Level 20** (§8.1).
2. Layer Slot theo loại khối, đọc từ Level 20 (§8.1).
3. Ký hiệu sơ đồ (sơ đồ do Claude vẽ trước đây, theo màu của cửa sổ Level Generator): `R` = Range *(user xác nhận)*, `RV` = vũ khí xem quảng cáo (`buffrv`) *(user xác nhận)*; `$` = Reward Room, `+` = buff, `−` tím số âm = bẫy bom (`trap`) *(Claude đối chiếu với code vẽ)*. Sơ đồ mẫu §4 là level mới user tự thêm, không phải level có sẵn.
