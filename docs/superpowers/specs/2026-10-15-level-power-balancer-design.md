# Level Power Balancer — Editor Tool cân bằng Power cho GD — Design

Ngày: 2026-10-15 · Nhánh: `merge/relic-into-main` (main + relic-system đã merge) · Trạng thái: **chờ user duyệt spec** · Không commit (user tự commit)

Tài liệu nguồn:
- `HeroPower_Level_Power_Balancer_Order_Tool.docx` (brief gốc của GD).
- "Yêu Cầu Đã Chốt – Level Power Balancer" và "Hướng Dẫn Dùng Level Power Balancer" (GD gửi trong chat 2026-10-15).
- Prototype của GD: `C:\Users\VoTuan\Downloads\PowerBalancer\PowerBalancer\` (5 file, ~975 dòng, namespace `HeroTower.Editor.PowerBalancer`). **Chỉ dùng để tham khảo**, user cho phép làm bản tốt hơn, không cần bám theo.

## 1. Mục tiêu và lý do

GD hiện tự đặt Power cho từng node của mỗi level. Việc này tốn thời gian và vẫn dễ sai: boss quá dễ hoặc quá khó, có node không tới được, level chỉ qua được khi gặp đúng relic. Tool giúp GD:

1. **Kiểm tra** level đã dựng: tìm lỗi trước khi vào Play.
2. **Đề xuất** Power cho Enemy, Item thường, Item RV và Boss, dựa trên mô phỏng đúng luật runtime.
3. **Báo cáo** độ khó theo số hướng giải chính, tác động của relic và RV, cảnh báo.

Nguyên tắc cốt lõi (GD): **GD quyết định layout và mechanic; tool chỉ cân bằng con số.** Level phải có đường thắng **không phụ thuộc** việc roll trúng relic hay nhận RV.

### Non-goals
- Không vẽ map, không đổi layout, graph, kết nối, loại entity hay loại item (cộng ↔ nhân).
- Không sửa asset dùng chung (EnemyDataSO, ItemDataSO, RewardRoomDataSO, …). Chỉ ghi override trong `LevelConfigSO`.
- Không chạy hàng loạt nhiều level (chưa yêu cầu). Không xuất CSV/Excel.
- Không mô phỏng timer, Teleport (GD yêu cầu bỏ), thời gian thực/vị trí nổ của Bomber.
- Không gọi SDK quảng cáo.

### Anti-goals (làm vậy là hỏng dù chạy được)
- Âm thầm coi mechanic chưa hỗ trợ là đã tính đúng. Mọi giả định/giới hạn phải hiện trong báo cáo.
- Ghi vào asset khi GD chưa bấm Apply và xác nhận; Apply không Undo được.
- Báo "level không thể thắng" chỉ vì mẫu mô phỏng không tìm thấy lượt thắng.
- Mô phỏng relic bằng công thức tự viết lại thay vì gọi pipeline runtime → số tool khác số trong game.
- Code lọt vào build store (dùng `UnityEditor` ngoài thư mục Editor).

## 2. Hiện trạng (khảo sát 2026-10-15)

- Prototype compile sạch trên nhánh hiện tại, 45/45 "Run Checks" của GD pass. Các API runtime nó gọi đều có: `RelicRunState`, `RelicEligibility`, `RelicRoller`, `RelicMechanicClassifier.Classify`, `MapGraphSO.MapPrefabEditor`, `MapController.GetAllNodes`, `RelicDatabaseSO.GetEnergyForTier`, `RelicMath.RoundHalfUp`, …
- Chạy Validate của prototype trên 236 LevelConfig: **114 tính được, 122 bị chặn.** Lý do (số level):

| Lý do | Số level | Runtime thật |
|---|---|---|
| Node nhiều entity (Boss + Princess; 2–3 enemy) | 59 | `InteractionResolver.ResolveCombat` dùng `node.TotalPower` (tổng); thắng xong mới tới Princess |
| "Không có goal hợp LevelType" | 58 | Princess / EndRoom kết thúc level ở **mọi** LevelType (`GameManager.HandlePrincessSaved` / `HandleEndRoomRescued`); Boss chỉ thắng ở LevelType Boss (`HandleBossDefeated`) |
| Reward Room phục kích | 53 | `PlayerInteractionHandler.CollectRewardRoomAmbushAsync`: có kiếm (`Sword`/`Sword_God`) → phản đòn; không → mất Power = Power địch phục kích |
| Lever / Door thường | 20 / 14 | Door chặn node (`IsHardBlocking`) tới khi đủ trigger Lever (AND) |
| Fog | 13 | `FogArea` (ILeverTriggerable) chặn node bên dưới tới khi Lever mở |
| Khác (EndRoom ở level SaveTheGirl, RV trên non-item, thiếu Map Prefab, node id trùng) | ~10 | |

- Hiện chỉ có 1 level nhiều phase (`Configs/Test/Level_MP_P1`). Relic chỉ bật ở level ≥2 phase (`RelicManager.IsSystemEnabled`).
- Hạn chế khác của prototype: đề xuất Enemy bằng cách nhân **mọi** enemy chưa khoá với cùng một hệ số (0.4–1.6) cho tới khi chạm tỉ lệ thắng mục tiêu; không đề xuất item thường; policy Random lao vào địch mạnh hơn nên "tỉ lệ thắng" đo độ xui; chưa đếm hướng giải; chưa phân loại hiệu quả relic; chưa kiểm giới hạn 3 hướng/RV. Code dồn nhiều lệnh trên một dòng, không đúng style project; không có `#if UNITY_EDITOR` (an toàn chỉ khi nằm trong thư mục Editor).

## 3. Quyết định đã chốt

| # | Quyết định | Nguồn |
|---|---|---|
| B1 | **Viết lại** theo style project (`AI_CONTEXT.md`), đặt ở `Assets/_Game/Scripts/ToolEditor/Editor/PowerBalancer/`. Giữ các ý tốt của prototype (bảng nháp, Lock, Apply từng node / tất cả, Undo, fingerprint chống dữ liệu cũ, seed, xuất JSON, gọi thẳng pipeline relic runtime). Bản mới chạy ổn thì bỏ prototype. | user |
| B2 | Menu `HeroTower/Power Balancer/Open Tool`. Đầu vào: **Root Level** (LevelConfig phase 1; tool tự đi theo `nextPhases`) + **Relic Database** runtime. | GD |
| B3 | Nguồn node: đối chiếu `LevelConfigSO` + `MapGraphSO` với danh sách node thật của `MapController` trên **prefab đã lưu** (`MapGraphSO.MapPrefabEditor`). Bỏ qua dữ liệu dư (cảnh báo vàng), **không xoá** dữ liệu GD. Không đọc thay đổi chưa lưu trong scene. | GD |
| B4 | **Luật thắng theo runtime**: thắng enemy khi Player Power > tổng Power node; Princess/EndRoom kết thúc level ở mọi LevelType; Boss chỉ là goal ở LevelType Boss. Phase 1–2: hoàn thành goal → cửa phase mở → người chơi phải tự đi vào cửa. Không bắt buộc giết hết enemy. | GD + runtime |
| B5 | Node đã xử lý: đi xuyên được nhưng không nhận thưởng lại (mặc định như runtime; có tuỳ chọn tắt để test luật chặt). | GD |
| B6 | Làm tròn hiệu ứng như runtime (`RelicMath.RoundHalfUp`: 2.5 → 3, −2.5 → −3). **Làm đẹp số** là bước riêng, sau đó mô phỏng lại. | GD |
| B7 | **Hướng giải chính**: hai lượt thắng cùng hướng khi **mỗi phase** có cùng tập enemy đã giết + cùng tập item có lợi đã nhận (Buff, Multiplier, RV, Reward Room) + cùng các relic đã chọn. Bỏ qua thứ tự đi, node DeBuff và node trống. Tuỳ chọn gộp: hai hướng chỉ khác 1 node có hiệu ứng < X% Power lúc tới thì gộp làm một (X trong Config). | user chốt đề xuất |
| B7' (2026-10-19, thay B7) | **Hướng = con đường tới đích của từng phase**: lần ngược từ node cuối của phase về Start, mỗi bước lấy node kề đã đi sớm nhất (node đi xuyên lấy thứ tự node kề sớm nhất; Teleport kề đối tác). Enemy/item ăn thêm ngoài đường không đổi hướng; bỏ gộp X%. Mục tiêu số hướng chấm **từng phase** theo độ khó của phase (null = độ khó chung), level Đạt khi mọi phase Đạt; relic đóng góp vẫn tính cả level. Hướng mới RV = đường của phase chưa có trong hướng chính baseline của phase đó. Hướng nhờ relic (GD chốt, cùng ngày) = lượt thắng có relic quyết định, gom theo bộ relic quyết định, nhóm ≥ minRouteShare lượt thắng kịch bản relic, tính cả khi đi đường baseline đã có. Lý do: Level_50 (~20 node/phase) ra 491 chữ ký / 500 lượt thắng → 0 hướng chính, Suggest đẩy số lên hàng triệu. | GD chốt |
| B8 | Độ khó đo bằng **số hướng giải chính**; riêng Easy dùng thêm tỉ lệ thắng. Mục tiêu (mặc định, chỉnh trong Config): **Easy** = tỉ lệ thắng của người chơi Sensible ≥ 85% **và** ≥ 3 hướng chính. **Level 1 phase** (không relic): Normal 3–5 hướng, Hard 1–2 hướng, đếm ở baseline. **Level ≥2 phase**: Normal ≈ 3–5 hướng, relic đóng góp ≈ 2/5; Hard ≈ 3 hướng, relic tạo 2. "Relic đóng góp" = hướng **chỉ thắng được khi có relic** (B16). | GD + user chốt |
| B14 | Một tổ hợp chỉ là **hướng chính** khi chiếm ≥ `minRouteShare` số lượt thắng của kịch bản (mặc định 2%, Config). Tổ hợp hiếm hơn vẫn hiện trong báo cáo ở mục "hướng phụ" nhưng không tính vào mục tiêu, RV, cảnh báo. | mình quyết |
| B15 | Sensible gặp goal / cửa phase đi vào được an toàn thì đi vào với xác suất `exitChance` mỗi lượt chọn (mặc định 50%, Config), còn lại tiếp tục gom; hết lựa chọn an toàn khác thì đi vào goal. | mình quyết |
| B16 | Level ≥2 phase kiểm 2 kịch bản: **baseline** (không relic, không RV) và **relic** (giới hạn 3 và 4, chọn lá ngẫu nhiên). Hướng relic đóng góp = hướng chính của kịch bản relic mà chữ ký (**bỏ tên relic**) không có trong tập hướng chính baseline. | mình quyết |
| B17 | Cùng một bộ đếm hướng (B7 + B14) dùng cho mục tiêu Difficulty, giới hạn RV (B11), Dominant Route, Mandatory Relic. | mình quyết |
| B18 | Chữ ký hướng ở kịch bản relic chỉ chứa **relic quyết định thắng**: relic mà bỏ đi (cùng đường, cùng các lá khác — phân tích cặp) thì lượt đó thua. Cùng đường + relic quyết định khác nhau = hướng khác nhau (GD chốt "tính 2 hướng"). Relic đi kèm không ảnh hưởng thắng/thua bị bỏ khỏi chữ ký. | GD chốt 2026-10-15 |
| B9 | Đề xuất cho **Enemy, Boss, Item thường (Buff / DeBuff / Multiplier, gồm Weapon, Armor, Boom) và Item RV**. Item giữ nguyên loại (cộng vẫn cộng, nhân vẫn nhân). | user + GD |
| B10 | Relic: hai chiều riêng. **Số lượng**: so sánh 0 / 2 / 3 / 4 / 5 (giới hạn, không phải chắc nhận đủ). **Hiệu quả** thấp / vừa / cao: phân loại theo mô phỏng trên map đó (§6.4), không gán cố định cho relic. | GD |
| B11 | RV: mỗi món mở thêm **tối đa 3 hướng thắng** (tính riêng từng món); nhiều RV được cộng dồn; ngân sách 0–2 món "OP" GD tự đánh dấu được vượt giới hạn. Không nhận RV vẫn phải có đường thắng. | GD |
| B12 | Mechanic chưa hỗ trợ đủ → chạy được nhưng **ghi giới hạn vào báo cáo**; chỉ chặn tính toán khi dữ liệu sai thật (thiếu prefab, node id trùng, không có goal). | GD |
| B13 | Một lần chạy = 1 level gồm đủ phase. Báo cáo xem trong Unity + xuất JSON. | GD |

## 4. Kiến trúc

Thư mục `ToolEditor/Editor/PowerBalancer/` (assembly Editor, không vào build). Namespace `HeroTower.Editor.PowerBalancer`. Tách theo vai trò để test được phần thuần:

| Thành phần | Vai trò |
|---|---|
| `BalanceLevelReader` | Đọc Root Level → `BalanceLevel` (danh sách phase; mỗi phase: node, cạnh, entity đã phân loại, start, goal, cửa phase, lever/door/fog). Validate → lỗi (đỏ, chặn) / cảnh báo (vàng). |
| `BalanceLevel` / `BalanceNode` / `BalanceEntity` | Mô hình dữ liệu thuần, không tham chiếu scene. Mỗi node giữ **danh sách entity** (tối đa 3) để hỗ trợ node nhiều entity. |
| `BalanceRunSimulator` | Mô phỏng 1 lượt chơi qua mọi phase: di chuyển, tương tác, mechanic, relic, RV. Trả `BalanceRunResult` (thắng/thua, lý do, trace từng bước, Power cuối từng phase, relic đã chọn, chữ ký hướng giải). |
| `BalanceRelicSession` | Bọc `RelicRunState` runtime (giữ ý prototype): Kill / Item / RewardRoom / Settle / Acquire / EnterPhase, gọi đúng thứ tự Preview → Commit như runtime. |
| `BalancePlayerPolicy` | Cách "người chơi" chọn node tiếp theo (§5.3). |
| `BalanceRouteAnalyzer` | Gom lượt thắng thành hướng giải chính (B7), đếm theo kịch bản, so sánh có/không relic, có/không RV. |
| `BalanceSuggester` | Đề xuất Power (§6). |
| `BalanceWarnings` | Sinh các cảnh báo §7. |
| `BalanceConfigSO` | ScriptableObject chứa mọi ngưỡng/tỉ lệ theo Difficulty (§8). Một asset mặc định trong project; GD chỉnh trực tiếp. |
| `BalanceDraft` | Bản nháp giá trị (Current / Suggested / Lock / OP) + fingerprint nguồn. Apply ghi override với Undo. |
| `LevelPowerBalancerWindow` | Cửa sổ IMGUI (§9). |

Phần đọc asset (Reader, Apply) dùng `UnityEditor`. Phần mô phỏng/đề xuất/đếm hướng là C# thuần trên `BalanceLevel` → test EditMode bằng dữ liệu dựng tay, không cần prefab.

## 5. Mô phỏng

### 5.1 Đọc level và hỗ trợ mechanic

| Mechanic | Cách mô phỏng |
|---|---|
| Enemy / Range / Bomber / Boss trên cùng node | Đánh theo **tổng Power node** như `ResolveCombat`. Thắng → nhận thưởng; relic kill xử lý **từng enemy** như runtime (mỗi enemy một Kill event, theo thứ tự entity). Builder đối chiếu `EnemyEntity.OnDefeated` / `ReportRelicKill` để giữ đúng thứ tự và base reward từng enemy. |
| Boss + Princess cùng node | Đánh boss trước; thắng thì cứu Princess → goal. |
| Princess / EndRoom | Goal ở mọi LevelType (B4). |
| Boss | Goal chỉ khi LevelType Boss; level khác thì là enemy thường. |
| Buff / DeBuff / Multiplier / Weapon / Armor / Boom | Theo `InteractionResolver.ResolveItem` + relic `PreviewItemValue` / `PreviewBombDelta`. DeBuff làm Power ≤ 0 → thua. Weapon cập nhật vũ khí đang cầm (cần cho phục kích) và bắn `CommitWeaponReceived`. |
| Item `autoCollect` | Nhận khi đi ngang node, theo runtime. Builder kiểm cách runtime xử lý trước khi code; nếu khác thì làm theo runtime. |
| Key | Không đổi Power; không chặn. |
| Coin | Bỏ qua (không ảnh hưởng Power). |
| Range Enemy | Sau mỗi lần tới node: mọi Range Enemy còn sống trong bán kính `awakeAttackRadius` (đếm bước graph, ≥1) bắn, trừ `RangeAttackDamage` (override → SO → Power). Theo `RangeEnemyEntity.ResolveAttackersOnArrival`. |
| Bomber | Kịch bản chọn: trúng nổ sau trận / né. Ghi rõ là xấp xỉ. |
| Reward Room thưởng | Lần lượt từng reward (cộng / nhân) qua `PreviewRewardRoomPower`. Phần thưởng vũ khí cập nhật vũ khí đang cầm. |
| Reward Room phục kích | Có Sword / Sword_God → phản đòn (theo runtime: builder đối chiếu `PlayRewardRoomAmbushCounterAsync` xem có thưởng / có tính kill cho relic không, Rev 5 D25: ambush kill thưởng gốc 0, chỉ cộng Energy). Không có → trừ Power = Power địch phục kích (override → SO); về 0 → thua. |
| Lever | Tương tác → bật trigger id. |
| Door thường | Chặn node (không đi xuyên, không tương tác) tới khi đủ mọi `requiredTriggerIds`. |
| Fog | Node nằm dưới Fog bị chặn tới khi Fog đủ trigger. Builder lấy danh sách node bị Fog che theo cách runtime tính `MapNode._blockingFogAreas`. |
| Cửa phase | Chỉ đi vào được khi goal phase đã xong. Vào cửa → sang phase sau, giữ Power, relic, Energy, bộ đếm, nợ (Forbidden Power) và buff/debuff đang có. |
| Teleport | Bỏ qua (GD): chỉ đi theo cạnh graph, ghi cảnh báo. |
| Revive, Booster, Ads booster, Timer | Không mô phỏng; ghi trong báo cáo. |

Lỗi đỏ (chặn tính): không có Map Prefab; node id null/trùng trong MapController; node của MapController không có trong graph đã lưu; start node không tồn tại; phase không có goal (theo B4); Door yêu cầu trigger không Lever nào có; Start Power < 1; level ≥2 phase mà bật relic nhưng thiếu Relic Database. Mọi thứ khác là cảnh báo vàng.

### 5.2 Relic

- Chỉ bật ở level ≥2 phase (giống `RelicManager.IsSystemEnabled`); level 1 phase tự tắt và ghi chú.
- Pool: `relicPoolOverride` của root level, không có thì pool của database. Eligibility, Energy theo tier, popup cần ≥3 lá hợp lệ, roll 3 lá, giới hạn số relic: gọi đúng `RelicEligibility` / `RelicRoller` / `RelicRunState` runtime.
- Relic có hành động riêng: Power Sacrifice (áp ngay khi nhận: player −20%, enemy trong vùng `CollectReachableEnemies` ×50%, tối thiểu 1 — builder đối chiếu `RelicManager.RunAcquireLossSequenceAsync`); Last Resort (charge: thanh kiếm đỏ hạ 1 enemy kề — policy dùng khi có enemy kề mà người chơi không thắng nổi bằng đánh thường); Forbidden Power (nợ sau node thứ 5). Thứ tự hàng đợi Idle như runtime: Debt → Popup → Last Resort.
- Chọn lá: mặc định ngẫu nhiên 1 trong 3 (như prototype). Có thêm tuỳ chọn "chọn lá có lợi nhất trước mắt" (đánh giá Power sau khi nhận) để so sánh. Reroll không mô phỏng.
- Mỗi kịch bản giới hạn relic 0 / 2 / 3 / 4 / 5 là một lần chạy riêng.

### 5.3 Người chơi mô phỏng (policy)

Mặc định **Hợp lý (Sensible)**: chỉ chọn trong các node tới được và **không tự sát**: không đánh enemy có tổng Power ≥ Power mình, không nhặt DeBuff làm Power ≤ 0, không vào phục kích khi chắc chết. Trong các lựa chọn an toàn thì chọn ngẫu nhiên (có trọng số nhẹ cho lựa chọn tăng Power). Nếu không còn lựa chọn an toàn → lượt đó thua ("kẹt").

Các policy khác giữ để so sánh: Random (chọn bừa), Greedy (lợi tức thời lớn nhất), Lowest Risk (rủi ro thấp nhất), Nearest Goal (gần goal nhất). Đếm hướng giải (B7, B8) **chỉ dùng Sensible**.

Seed cố định → cùng dữ liệu + cùng thiết lập cho ra cùng báo cáo. Số lượt mỗi kịch bản 1.000 – 10.000; có progress bar huỷ được; huỷ không đổi dữ liệu.

### 5.4 Kịch bản RV

- Baseline luôn **bỏ qua RV**.
- So sánh: không RV / chỉ nhận RV i (từng món) / nhận tất cả; mỗi trường hợp tính kèm thiết lập relic đang chọn.

## 6. Đề xuất Power

Mọi đề xuất chỉ nằm trong bản nháp. Node bị Lock không đổi. Đề xuất chạy trên baseline **không relic, không RV** — level phải thắng được ở baseline.

### 6.1 Enemy và Boss

1. Mô phỏng baseline (Sensible) với giá trị hiện tại, ghi **Power lúc tới** mỗi enemy trên các lượt thắng và cả lượt thua.
2. Power đề xuất của enemy = tỉ lệ `enemyRatio` (Config theo Difficulty, có thể theo phase) × Power lúc tới (trung vị). Boss / goal = `bossRatio` × Power lúc vào node Boss.
3. Node nhiều enemy: chia tổng đề xuất theo tỉ lệ Power hiện tại giữa các enemy trong node.
4. Mô phỏng lại; lặp có giới hạn (số vòng trong Config) cho tới khi đạt mục tiêu Difficulty (B8): baseline luôn kiểm; level ≥2 phase kiểm thêm kịch bản relic (B16) mỗi vòng. Hết vòng → giữ bản gần mục tiêu nhất và báo lý do. Nhiều hướng quá → tăng `enemyRatio` (khó hơn); ít quá → giảm.
5. Giá trị luôn ≥ 1 (override 0 hoặc âm = dùng mặc định SO trong runtime).

### 6.2 Item thường

Cùng cách: Buff = `buffRatio` × Power lúc tới; DeBuff = `debuffRatio` × Power lúc tới (luôn để lại đường thắng ở baseline); Multiplier = hệ số nguyên trong khoảng Config. Weapon / Armor / Boom là Buff / DeBuff theo `itemType` hiệu lực. Ghi vào `powerOverride` (giá trị dương; dấu theo loại item, như runtime).

### 6.3 RV

Giữ cách prototype và mở rộng:
- Mục tiêu hấp dẫn: thưởng ≥ `rvArrivalBonus` × Power lúc tới, và ≥ `rvNormalItemFactor` × item thường cùng loại trong phase.
- Giới hạn an toàn cho từng món chưa đánh dấu OP: **số hướng thắng mới** khi chỉ nhận món đó ≤ 3 (B11) **và** các tỉ lệ sức mạnh (Power sau nhận / enemy mạnh nhất còn lại ≤ `rvMaxEnemyRatio`; tỉ lệ enemy còn lại bị "nghiền" (Power ≥ 2× enemy) ≤ `rvMaxTrivialFraction`).
- Vượt giới hạn → giảm dần mức thưởng; không tìm được → giữ nháp cũ và báo lý do.
- "Hướng thắng mới" của món i = hướng giải chính có trong kịch bản "chỉ RV i" mà không có trong baseline, so chữ ký **bỏ node RV i ra**.

### 6.4 Phân loại hiệu quả relic (báo cáo, không đề xuất số)

Minh bạch, không lấy phân vị Power tổng:
- Với mỗi relic: so **cặp** lượt chơi cùng seed và cùng các quyết định đi đường, một lượt có relic đó, một lượt thay bằng "không nhận relic" ở đúng thời điểm đó. Chênh Power cuối và chênh thắng/thua quy cho relic đó.
- Tổng hợp theo map: mức tăng Power trung vị (%) và số hướng thắng relic đó mở thêm. Ngưỡng thấp / vừa / cao trong Config.
- Combo: báo top các tổ hợp relic cho Power cuối cao nhất và hướng mở thêm, để GD xem "Relic Too Strong".

### 6.5 Làm đẹp số

Nút riêng: làm tròn số nháp về dạng dễ đọc (bước tròn trong Config, ví dụ theo 2 chữ số có nghĩa; RV làm tròn **xuống** để không vượt giới hạn đã kiểm). Sau đó mô phỏng lại và báo nếu kết quả đổi kịch bản/mục tiêu.

## 7. Cảnh báo

| Cảnh báo | Cách xác định |
|---|---|
| Impossible Node | Không tới được từ start theo graph + Door/Fog/Lever (kiểm tĩnh) hoặc không lượt nào tới được (kiểm mẫu, ghi rõ là mẫu). |
| Level cần Relic | Baseline không có lượt thắng nhưng có relic thì có. |
| Mandatory Relic | Mọi hướng thắng (khi có relic) đều chứa relic X. |
| Dominant Route | Một hướng chiếm > `dominantShare` số lượt thắng, hoặc Power cuối luôn cao hơn các hướng khác > `dominantMargin`. |
| Dead Route | Một nhánh rẽ (node đầu tiên đi vào tại một ngã rẽ) mà mọi lượt đi qua đều thua và không mang lại thưởng nào bù lại. |
| Relic Too Strong | Relic / combo đẩy Power vượt mục tiêu > `relicTooStrongFactor` **hoặc** mở > N hướng mới (cả hai trong Config, mặc định chỉ báo thông tin vì GD chưa chốt ngưỡng). |
| Relic Useless | Relic trong pool nhưng mechanic cần (`requiredMechanic`) không có trong level. |
| Boss Too Easy / Too Hard | Tỉ lệ Power Boss / Power trung vị lúc vào Boss ngoài khoảng Difficulty. |
| RV vượt giới hạn | §6.3. |
| Giới hạn mô phỏng | Teleport bỏ qua, Bomber xấp xỉ, autoCollect, mechanic chưa chắc đúng… luôn liệt kê. |

## 8. Config (`BalanceConfigSO`)

Theo từng Difficulty (Easy / Normal / Hard): `enemyRatio` (có thể theo phase), `bossRatio` (min–max), `buffRatio`, `debuffRatio`, khoảng hệ số Multiplier, khoảng số hướng giải mục tiêu (riêng cho level 1 phase và ≥2 phase), số hướng relic đóng góp mục tiêu, tỉ lệ thắng tối thiểu (Easy 85%; Normal/Hard chỉ tham khảo 68 / 47). Chung: `minRouteShare` (2%), `exitChance` (50%), relic cap cho kịch bản relic (3, 4), ngưỡng gộp hướng X%, số vòng lặp đề xuất, tham số RV (4 tham số của prototype + giới hạn 3 hướng), ngưỡng phân loại relic, `dominantShare`, `dominantMargin`, `relicTooStrongFactor`, bước làm tròn. **Giá trị mặc định là bản thử, GD chỉnh theo dữ liệu thật**, không hard-code trong code.

## 9. Giao diện

Cửa sổ một cột, cuộn được, chia các khối gập:

1. **Thiết lập**: Root Level, Relic Database, Config; Difficulty; Runs; Seed; Policy; Traverse cleared nodes; Include relics + giới hạn; cách chọn lá relic; RV (Skip / Claim); Bomber (trúng / né). Nút **Validate / Reload** — lỗi đỏ, cảnh báo vàng.
2. **Node**: bảng theo phase — Lock · Phase/Node (bấm để ping trên prefab) · Loại · Current · Suggested (sửa tay được) · RV OP · Apply. Nút Suggest Enemy+Boss, Suggest Item thường, Suggest RV, Làm đẹp số, Apply All (hộp xác nhận, Undo).
3. **Tổng quan**: Balance Score (đạt / chưa đạt mục tiêu Difficulty), số hướng giải chính (baseline / có relic / relic đóng góp), Power cuối (P10 / trung vị / P90), Power cuối từng phase (Phase 1 end, Phase 2 end, Boss entry).
4. **Hướng giải**: danh sách hướng chính (node đã giết/nhận, relic), số lượt, Power cuối; xem trace mẫu từng bước.
5. **Relic**: so sánh 0 / 2 / 3 / 4 / 5; phân loại hiệu quả từng relic; top combo; pool nháp (thêm/bớt, lọc relic vô dụng, Save As Level-Specific Pool).
6. **RV**: không RV / từng món / tất cả — Power trước/sau, hướng mới, vi phạm giới hạn.
7. **Cảnh báo** (§7) và **Giới hạn mô phỏng**.
8. **Xuất JSON** (thiết lập, giá trị nháp, báo cáo, danh sách giới hạn).

Dữ liệu nguồn đổi (fingerprint khác) → khoá Apply, yêu cầu Reload.

## 10. Apply

- Ghi `EntityEntry.powerOverride` của đúng entry (node nhiều entity → từng entry). Chỉ ghi entry có thay đổi, không Lock.
- `Undo.RecordObjects` trên các `LevelConfigSO` bị đổi, gom 1 nhóm Undo, `SetDirty` + `SaveAssetIfDirty`.
- Không ghi khi còn lỗi đỏ hoặc nguồn đã đổi. Có hộp xác nhận.
- Save As Level-Specific Pool: tạo `RelicPoolSO` mới và gán `relicPoolOverride` cho root level (thao tác lưu riêng, có Undo).

## 11. Test

- EditMode trong `ToolEditor/Editor/Tests/PowerBalancer/`: chuyển 45 check của prototype thành NUnit (phần còn đúng), cộng thêm test cho: node nhiều entity, Boss + Princess, goal theo B4, phục kích có/không kiếm, Lever/Door/Fog, chữ ký hướng giải (B7, gộp X%), đếm hướng mới của RV, phân loại relic dạng cặp, đề xuất tôn trọng Lock, Apply + Undo.
- Kiểm thật: chạy Validate trên toàn bộ level trong 2 LevelDatabase (Normal, TJ) → số level bị chặn chỉ còn do dữ liệu sai thật. Chạy thử đề xuất trên vài level mẫu (1 phase thường, có Lever/Fog, có phục kích, `Level_MP_P1`) rồi chơi thử trong game để so số.

## 12. Thứ tự làm (gợi ý cho plan)

1. Mô hình + Reader + Validate đủ mechanic (§5.1) → mục tiêu "đọc được level thật".
2. Simulator baseline + policy + phase + trace, test.
3. Relic session + kịch bản 0/2/3/4/5.
4. Route analyzer (B7, B8) + RV so sánh.
5. Suggester Enemy/Boss → Item thường → RV → làm đẹp số.
6. Phân loại relic + cảnh báo.
7. Window + Apply/Undo + JSON.

## 13. Còn để builder quyết

- Cấu trúc class chi tiết, tên field, bố cục IMGUI cụ thể.
- Giá trị mặc định trong `BalanceConfigSO` (đánh dấu "bản thử").
- Trọng số trong policy Sensible.
- Cách đối chiếu chính xác các hành vi runtime ghi "builder đối chiếu" ở §5 — **phải đọc code runtime trước khi viết**, nếu khác spec thì làm theo runtime và ghi lại.
