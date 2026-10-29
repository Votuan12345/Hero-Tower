# Level Generator — sinh level mới từ 81 trở đi (thiết kế, giai đoạn 1)

Ngày: 2026-10-28 · Nhánh: `relic-system` · Nối tiếp tool cân `PowerBalancer` (spec 2026-10-15 / 10-19 / 10-20) và cách cân bậc thang ở Summary 29 §2, 36 §2, 46 §2–§3.

Code mới: `Assets/_Game/Scripts/ToolEditor/Editor/LevelGenerator/`, test: `ToolEditor/Editor/Tests/LevelGenerator/`.

## 1. Vì sao

GD sẽ không tự xếp level nữa. Từ level 81 trở đi, user muốn một tool:
- nhập vài thông số (số node, độ khó, cơ chế…) rồi bấm sinh;
- nhận về một level **chơi được ngay**: sơ đồ node, entity trên node, số Power, kèm một map demo;
- sau đó user tự vẽ terrain lên map demo.

Hiện tại chỉ có tool cân số **trên map có sẵn**. Không có gì sinh sơ đồ hay đặt entity. Số liệu độ khó đo được của 80 level hiện có không tăng theo số level (điểm 1–65 lên xuống thất thường), nên không có đường cong nào để học theo.

User lo nhất là **độ khó không kiểm soát được**. Level sinh ra mà khó xử lý thì vô ích, level 3 phase còn khó hơn. Vì vậy công việc chia làm 3 giai đoạn, xong và kiểm từng giai đoạn mới làm tiếp *(user chốt)*:

| Giai đoạn | Nội dung | Kiểm bằng |
|---|---|---|
| **1 (spec này)** | Sinh **level thường 1 phase**: sơ đồ + entity + số + map demo, độ khó **chọn tay** | User chơi thử vài level, xem "cảm giác" Dễ / Khó đã đúng chưa |
| 2 | Độ khó **tự động** theo số level, nhịp khối 5 | Sinh thử dãy 81–90, xem điểm khó đúng nhịp |
| 3 | Level **3 phase**: nối 3 phase + Relic | Sinh 85, 90, so với level 3 phase đã cân tay |

Giai đoạn 2 và 3 chỉ được mô tả ở §12 để giai đoạn 1 không chặn đường. Mỗi giai đoạn sẽ có spec riêng.

## 2. Mục tiêu / Không làm / Thất bại nếu

**Mục tiêu (giai đoạn 1)**
- G1. Từ các trường nhập (§4), sinh ra **vài biến thể** level thường, xem trước được trong cửa sổ tool. **Chưa tạo file nào** ở bước này.
- G2. Mỗi biến thể được **mô phỏng và chấm điểm**: baseline thắng, điểm khó đo được, có nằm trong khoảng của mức khó đã chọn hay không.
- G3. User chọn một biến thể và bấm **Lưu**. Tool tạo `LevelConfigSO`, `MapGraphSO` và prefab map demo. Bấm Play là chơi được ngay.
- G4. Cách đặt entity và hình dạng map **giống GD**, theo thống kê ở §6 và §7.
- G5. Sinh lại được: cùng trường nhập + cùng seed thì ra **đúng bản cũ**.

**Không làm**
- Không sửa level 1–80. Không xếp số cho map có sẵn.
- Không ghép tile terrain. Map demo chỉ có node, đường nối đơn giản và vùng sương mù tạm.
- Không tự thêm level vào `LevelDatabase_Normal` / `_TapJoy` *(user chốt: user tự thêm)*.
- Không ghi đè file đã có *(user chốt)*.
- Không sửa lõi `PowerBalancer`. Chỉ gọi lại, hoặc tách thêm hàm public nếu cần (§10).
- Không dùng Suggest / Target của tool cân để xếp số (số bị trôi, user đã không ưng).

**Thất bại nếu**
- Tool cho Lưu một biến thể mà baseline không thắng 100%.
- Tool báo một biến thể là "đạt" trong khi điểm khó đo được nằm ngoài khoảng của mức khó đã chọn.
- Asset lưu ra không chơi được ngay: thiếu đích, node lệch giữa prefab và graph, entity không có trong ItemUnlockDatabase…
- Cùng seed mà ra level khác.
- Map có node chồng nhau, hoặc đường nối cắt nhau.

## 3. Cách làm đã chọn

User đã chọn **A + luật vai trò**.

| Cách | Mô tả | Kết quả |
|---|---|---|
| **A. Sinh sơ đồ theo luật trên lưới** | Đường chính Start → đích, gắn nhánh cụt, thêm vòng theo Hình dạng; node đặt trên lưới | **Chọn**. Kiểm soát hoàn toàn số node và cơ chế, level nào cũng mới. Hình dạng có thể hơi "đều" lúc đầu, chỉnh dần bằng tham số |
| B. Biến tấu 80 map của GD | Lấy map GD có số node gần đúng, thêm / bớt node | Bỏ: bó theo 80 map có sẵn, số node không khớp, map lặp lại. User không muốn dựa vào map có sẵn |
| **Số theo luật vai trò** | Gán mồi / cổng / chắn / tường từ graph, đặt số theo bảng núm, mô phỏng rồi chỉnh 2–4 vòng | **Chọn**. Giống cách Claude đã cân tay Level 5–80 |
| Số theo Suggest / Target | Gọi tối ưu sẵn có | Bỏ: số bị trôi |

## 4. Trường nhập

Cửa sổ mới: menu `HeroTower/Level Generator`. Mục nào để **Tự động** thì tool chọn theo thống kê ở §7.

| Trường | Kiểu | Mặc định | Ghi chú |
|---|---|---|---|
| Số level | int | — (bắt buộc) | Dùng để đặt tên file (§9) và ghi `levelId` |
| Loại đích | Boss / EndRoom (giết hết) / Princess | Tự động | Đổi theo `levelType`: Boss → `Boss`, EndRoom → `Normal`, Princess → `SaveTheGirl` |
| Số node | int (7–35) | 18 | Tính cả node xuất phát |
| Hình dạng | Thẳng / Vừa / Nhiều nhánh | Vừa | Số vòng và số nhánh cụt (§6) |
| Độ khó | Dễ / Thường / Khó / Rất khó | Thường | Giai đoạn 2 thêm lựa chọn **Tự động** |
| Start Power | int | 100 | Level thường của GD từ 51 trở đi chủ yếu dùng 50–200 |
| Enemy Theme | Skeleton / Goblin / Demon | Tự động | Chọn SO enemy / boss / bomber / range / trap ambush theo theme |
| Teleport | Tắt / Tự động / số cặp (1–3) | Tự động | |
| Sương mù + Cần gạt | Tắt / Tự động / số vùng (1–2) | Tự động | |
| Cửa + Cần gạt | Tắt / Tự động / số cửa (1–2) | Tự động | |
| Range Enemy | Tắt / Tự động / số con | Tự động | Thường 1 con |
| Bomber | Tắt / Tự động / số con | Tự động | Enemy cấp 2, dùng ít giống Range *(user)*, thường 2 con |
| Bomb trap | Tắt / Tự động / số lượng | Tự động | |
| RewardRoom (thưởng / phục kích) | Tắt / Tự động / số lượng | Tự động | |
| BuffRV | Tắt / Tự động / số lượng | Tự động | Luật 1 của Summary 46: khoảng ×1,2–1,6 Buff thường |
| Seed | int | ngẫu nhiên | Có nút 🎲 |
| Số biến thể | int | 4 | Mỗi biến thể dùng seed + i |

Ở chế độ Tự động, cơ chế xuất hiện theo xác suất rút từ §7. Ví dụ teleport có ở khoảng 40% level. Có thể nâng xác suất này vì từ 81 mọi cơ chế đều đã được giới thiệu *(việc của builder: đặt bảng xác suất trong config, xem §11)*.

## 5. Luồng chạy

```
Trường nhập + seed
  → (1) Sinh sơ đồ trên lưới                                   §6
  → (2) Đặt đích, cơ chế (teleport / cần gạt / cửa / sương mù)  §7
  → (3) Gán vai trò cho từng node                              §8
  → (4) Chọn SO entity (theme, tier)                           §7.3
  → (5) Xếp số theo luật bậc thang + bảng núm độ khó           §8
  → (6) Dựng BalanceLevel trong bộ nhớ → mô phỏng → chấm điểm  §10
  → (7) Lệch mục tiêu thì chỉnh núm, quay lại (5), tối đa N vòng
  → Biến thể: ĐẠT / KHÔNG ĐẠT (kèm lý do)
Xem trước (vẽ sơ đồ + bảng node) → user chọn → Lưu           §9
```

Bước (1) và (2) thất bại (ví dụ không đủ node cho số cơ chế đã bật) thì biến thể bị đánh dấu **không đạt**, kèm lý do. Tool không âm thầm bỏ bớt cơ chế.

## 6. Sinh sơ đồ (cách A)

### 6.1 Hình học, theo số đo trên 80 map của GD

- Cạnh nối chủ yếu theo hướng **chéo 45° / 135°** (1.564 / 2.284 cạnh), sau đó là **ngang** (573). Dọc rất ít (147).
- Độ dài cạnh: trung vị **12,8**, tứ phân vị 9,6–17,8 (đơn vị `localPosition` của `MapNodeData`).
- Kích thước map: trung vị **70 × 49**.
- **Luật:** node nằm trên lưới chéo, bước cơ sở khoảng 12–13. Cạnh chỉ đi theo 3 hướng chéo trái, chéo phải và ngang. **Không có hai node trùng ô**, **không có hai cạnh cắt nhau**.

### 6.2 Cấu trúc

1. **Đường chính** từ Node_1 tới đích. Độ dài khoảng 40–60% số node, tuỳ Hình dạng. Đích luôn là node **xa Node_1 nhất** (theo BFS, có tính teleport). Ở GD, Boss / EndRoom / Princess luôn có độ sâu tương đối 1,0.
2. **Nhánh:** gắn vào các node của đường chính. Dài 1–4 node, có thể rẽ tiếp.
3. **Vòng:** nối thêm cạnh giữa hai node gần nhau trên lưới, miễn không cắt cạnh khác.
4. Số liệu GD để chọn tham số cho từng Hình dạng (`cyc` = số cạnh − số node + 1, `hub` = node có ≥ 3 cạnh):

| Hình dạng | Vòng (cyc) | Nhánh cụt (leaf) | Hub / node | Ví dụ GD |
|---|---|---|---|---|
| Thẳng | 0–1 | 2–5 | ~0,15 | 47, 61, 33 |
| Vừa | 2–5 | 1–4 | ~0,3 | 63, 66, 68, 69 |
| Nhiều nhánh | 6–12 | 0–2 | ~0,5 | 57, 58, 64, 74, 78 |

5. Tên node là `Node_1` … `Node_N`. Node_1 là điểm xuất phát (`playerStartNodeId`) và **để trống** (GD: 80/80 level).

## 7. Đặt entity và cơ chế

### 7.1 Thống kê GD (68 level 1 phase, 945 node)

- **Mỗi node 1 entity.** Chỉ 14/945 node có từ 2 entity trở lên. Luật: mỗi node đúng 1 entity, trừ Node_1.
- Tỉ lệ trên mỗi level:

| Loại | Lượng | Vị trí |
|---|---|---|
| Enemy | ~45% số node | Hub và đường đi (độ sâu tương đối trung vị 0,57) |
| Buff | ~16% số node | Rải đều |
| RewardRoom | 1–2 | Node sâu (trung vị 0,71) |
| BuffRV | ~1 | |
| Bomb trap (`Boom`, DeBuff) | ~1 | Không đặt ở ngõ cụt |
| Range | thường 1 | Không đặt ở ngõ cụt |
| Bomber | thường 2 | Không đặt ở ngõ cụt |
| Teleport | 1–3 cặp | **3/4 đặt ở ngõ cụt** |
| Lever + Door | 1–2 | Lever ở nhánh bên, Door trên đường tới đích (độ sâu ~0,87) |
| Sương mù | 1–2 vùng | Phủ 1 cụm node, mở bằng Lever |

- Node trống: ngoài Node_1 thì gần như không có. Tool chỉ để trống những node mà cơ chế cần (ví dụ đầu teleport đã có entity Teleport).

### 7.2 Luật cơ chế

- **Teleport:** một cặp gồm 2 node, entity `TeleportGate_k` / `TeleportGate_k.2`, cùng `teleportPairId`. Ít nhất một đầu nằm ở ngõ cụt. Hai đầu cách nhau xa trên graph, để teleport thực sự rút ngắn đường.
- **Lever + Door:** Door là entity `Door_Theme1/3` (`isPhaseExit = false`), đặt trên một node bắt buộc của đường tới đích, `requiredTriggerIds` = `leverTriggerId` của Lever. Lever là entity trên một node của nhánh khác, **tới được mà không cần qua Door đó**. Dùng lại phần kiểm tra tới được (`StaticReachable`) của tool cân.
- **Sương mù:** `FogArea` phủ 1 cụm node liền nhau (không gồm Node_1, không gồm đích), mở bằng một Lever tới được từ ngoài vùng sương. Phần hình của sương là tile tạm trong prefab demo (§9.3).
- Mọi Lever / Door / Fog phải qua kiểm tra: **level thắng được ở baseline**. Không qua thì biến thể không đạt.

### 7.3 Chọn SO entity

Dùng lại SO có sẵn, **không tạo SO entity mới**.

- **Enemy:** `Enemy_{Theme}_1/2/3` chọn theo thứ hạng Power trong level, giống GD. Thứ hạng trung vị của _1 là 0,2, của _2 là 0,67, của _3 là 1,0. Enemy chắn Boss có thể dùng `Enemy_{Theme}_Weakened Boss`.
- **Boss:** `Boss_{Theme}`. Có thể dùng `MiniBoss_{Theme}_2/3` cho chắn Boss *(việc của builder)*.
- **Range / Bomber / Ambush:** `RangeEnemy_{Theme}`, `Enemy_{Theme}_Bomber`, `Trap_{Theme}_I_Ambush`.
- **Buff:** `Sword` / `Bow` / `Armor` `_I/II/III`, tier theo giá trị. Phải có trong `ItemUnlockDatabase` và unlock ≤ số level.
- **Trap:** `Boom`.
- **EndRoom:** `EndRoom_Data_Key_200Coin`. **Princess:** `Princess`.
- **RewardRoom:** chọn từ các SO GD đang dùng. Số thưởng ghi bằng override (`rewardRoom*Override`). Multiply đổi sang Add (luật 5 Summary 46).
- **Số Power luôn ghi bằng `powerOverride`.** Không sửa giá trị trong SO.

## 8. Vai trò và số Power

### 8.1 Vai trò (Summary 46 §3.2, giữ nguyên ý)

| Vai trò | Cách tìm trên graph | Số |
|---|---|---|
| **Mồi** | Enemy gần Node_1, không có enemy khác chắn trước | 50–90% Power vào |
| **Cổng** | Enemy đầu tiên sau hub | Theo núm "Cổng", tính trên Power **khi tới sớm nhất** |
| **Mồi sau cổng / node sâu** | Còn lại | 10–40% Power khi tới, cộng dồn để tạo đà |
| **Chắn Boss** | Enemy cuối trên mỗi đường vào đích (node bắt buộc gần đích) | Lớn nhất phase trừ Boss |
| **Boss / tường** | Đích có enemy | Power tới **ở lượt kém nhất** / núm "Độ dư" |
| **Bomber** | | Không cộng Power. Lớn hơn mốc trước, nhỏ hơn Power tới |
| **Buff / Reward** | | Theo núm "Buff" |
| **Trap / DeBuff / Ambush / Range** | | Theo núm "Trap" |

Power "khi tới" lấy từ **mô phỏng** (min / trung vị qua các lượt), không ước lượng bằng tay. Lặp 2–4 vòng giống cách làm tay: đặt số → mô phỏng → đọc Power tới → đặt lại.

Level EndRoom (giết hết) không có Boss. Khi đó "tường" là enemy cuối cùng bắt buộc, giống cách đã xử lý P1 có EndRoom (luật 3 Summary 46).

### 8.2 Bảng núm theo độ khó (bản nháp, hiệu chỉnh ở giai đoạn 1)

| Núm | Dễ | Thường | Khó | Rất khó |
|---|---|---|---|---|
| Cổng (% Power khi tới sớm nhất) | 70% | 80% | 90% | 95–100% |
| Độ dư ở Boss (Power tới min / Boss) | 1,15 | 1,08 | 1,03 | 1,00–1,02 |
| Tỉ lệ enemy > Power vào | 50% | 65% | 80% | 90% |
| Buff (% Power lúc tới) | 15% | 10% | 8% | 5% |
| Trap (% Power lúc tới) | 3–5% | 5–8% | 8–12% | 10–15% |

Bảng này nằm trong một `LevelGeneratorConfigSO` để chỉnh được mà không sửa code.

## 9. Lưu asset

### 9.1 Tên và chỗ lưu

User nhập số level N *(user chốt)*. Theo đúng thư mục hiện có:

| Asset | Đường dẫn |
|---|---|
| LevelConfig | `Assets/_Game/Data/Configs/Levels/Level_N.asset` |
| MapGraph | `Assets/_Game/Data/Configs/Maps/MapGraph_Layout_N.asset` |
| Prefab map demo | `Assets/_Game/Prefabs/Map/Map_LevelN.prefab` |

- **Trước khi Lưu, kiểm tra cả 3 đường dẫn.** File nào đã có thì **chặn** và báo tên file, không ghi đè *(user chốt)*. Muốn làm lại thì user tự xoá rồi Lưu lại.
- Tool **không** thêm vào LevelDatabase.

### 9.2 LevelConfigSO

- `levelId` = N − 1, theo cách đánh số hiện có (`Level_79.asset` có `levelId: 78`). `levelType` theo Loại đích, `enemyTheme`, `playerStartNodeId = "Node_1"`, `playerStartPower`, `mapGraphSO`.
- `spawnConfigs`: một `NodeSpawnConfig` cho mỗi node có entity, `EntityEntry` có `powerOverride`, `requireRewardedAd`, `teleportPairId`, `leverTriggerId`, `requiredTriggerIds`, override RewardRoom.
- Các trường khác giữ mặc định của SO (`timerSeconds`, `mapType`…). Riêng `mapType` để builder chọn theo theme.
- Sau khi lưu, nút **Validate Config** có sẵn của `LevelConfigSO` phải không báo lỗi.

### 9.3 MapGraphSO và prefab demo

- MapGraphSO: `nodes` (id, `localPosition`, `neighborIds` hai chiều), `connections`, `mapPrefabEditor` + `mapPrefabReference` (dùng lại logic của nút "Copy Editor Prefab To Addressable Ref").
- Prefab demo:
  - root có `MapController` (`allNodes`, `fogAreas`, `powerDisplayPrefab`);
  - mỗi node là một GameObject có `MapNode` (đúng `nodeId`, collider, `PowerDisplay`), đặt tại `localPosition`;
  - đường nối là sprite / line đơn giản, hiển thị cả trong game;
  - sương mù là `FogArea` với tile tạm phủ các node của vùng.
  - Cấu trúc GameObject của một node **chép theo một map GD có sẵn** để runtime nhận đúng. Builder đọc một `Map_LevelNN.prefab` để xác định các component bắt buộc.
- Khi user dời node lúc vẽ terrain: dùng nút **Bake Positions** đã có trong `HeroTower/Map Graph Editor` để đồng bộ vị trí về MapGraph. Không làm nút mới.

## 10. Dùng lại PowerBalancer

- `BalanceModel` (`BalanceLevel` / `BalancePhase` / `BalanceNode` / `BalanceEntity`) đã tách khỏi prefab ("để test không cần prefab"). Generator dựng `BalanceLevel` **trong bộ nhớ** từ biến thể, không cần asset.
- Mô phỏng: `BalanceScenarioRunner.RunAll` / `Summarize` với `Baseline(settings)`, `BalanceRunSimulator`. Validate / cảnh báo: `BalanceWarnings.Build`.
- **Điểm khó 0–100:** chuyển công thức trong `docs/superpowers/scripts/level_map/difficulty_rows.py` (cùng phần đo của `ZZ_Difficulty.cs`) vào code:
  - `score = 100·(0.35·(1−winSensible) + 0.30·(1−winRandom) + 0.25·tight + 0.10·(1−winGreedy))`;
  - `tight` lấy từ `margin = arrivalMin / ceiling`.
- **Khoảng điểm mục tiêu** cho từng mức (đã hiệu chỉnh 2026-10-29): Dễ 20–40, Thường 40–49, Khó 49–54, Rất khó 54–65. Bản nháp cũ là 20–35 / 35–50 / 50–65 / 65–80; mức 65–80 không đạt được vì khi baseline thắng 100% thì điểm tối đa là 65. Tiếp tục chỉnh sau khi user chơi thử.
- Cần tách hàm nào khỏi PowerBalancer thì chỉ thêm `public` hoặc tách hàm. Không đổi hành vi, test PowerBalancer cũ phải xanh.

## 11. Phần để builder tự quyết

- Thuật toán cụ thể để đặt nhánh và vòng trên lưới, miễn đạt §6 (không trùng ô, không cắt cạnh, đúng số node, đích xa nhất).
- Bảng xác suất cơ chế ở chế độ Tự động, và cách co dãn số mồi / Buff theo số node.
- Số vòng lặp tối đa ở bước (7) và số lượt mô phỏng trên mỗi biến thể. Cần đủ nhanh: 4 biến thể × 25 node chạy xong trong vài giây.
- Cách vẽ xem trước trong cửa sổ: sơ đồ node + bảng node (vai trò, entity, số, Power tới min / trung vị).
- Chọn `mapType`, chọn RewardRoom SO, có dùng MiniBoss hay không.

## 12. Giai đoạn sau (chỉ để không chặn đường)

- **Giai đoạn 2, độ khó tự động** *(user chốt nhịp)*. Khối 5 level:
  - x1 là level **thở** (dễ hơn nền một bậc);
  - x2–x4 tăng dần;
  - x5 là level 3 phase, khó nhất khối;
  - nền tăng nhẹ sau mỗi khối (ví dụ mỗi 10 level lên một nấc).
  - Ô Độ khó thêm lựa chọn **Tự động** để dùng nhịp này.
  - → Giai đoạn 1 phải để mức khó là **dữ liệu** (bảng núm + khoảng điểm), không viết cứng.
- **Giai đoạn 3, level 3 phase.** Sinh từng phase bằng cùng bộ máy:
  - P2 nhận Power ra khỏi P1 **ở lượt thấp nhất** (luật 4 Summary 46), P3 tương tự;
  - mỗi phase lệch độ khó một bậc;
  - có cửa phase và `nextPhases`;
  - tổng Power khoảng 1k / 18–47k / 500–600k, Relic thắng 75–85%.
  - → Giai đoạn 1 phải cho bộ sinh 1 phase nhận "Power vào" và "đích là cửa phase" làm tham số.

## 13. Kiểm thử

- **EditMode test** (`Tests/LevelGenerator/`):
  - sơ đồ đúng số node, liên thông (tính teleport), không trùng ô, không cắt cạnh, đích xa nhất;
  - cùng seed thì ra cùng kết quả;
  - mỗi node đúng 1 entity, Node_1 trống;
  - Lever tới được trước Door / Fog;
  - biến thể "ĐẠT" thì baseline thắng 100% và điểm nằm trong khoảng mục tiêu;
  - Lưu chặn khi file đã có.
- Toàn bộ test PowerBalancer và EditMode hiện có vẫn xanh.
- **Nghiệm thu của user:** sinh vài level ở mỗi mức khó, Lưu, chơi thử trong game, rồi chỉnh bảng núm và khoảng điểm.
