# Level Power Balancer — Summary 17 (2026-10-20 → 10-22, tổng kết chat)

Tổng kết cả đoạn chat. Đọc **17** trước. Cần chi tiết từng level thì đọc **10–16**. Nhánh `relic-system`. **Không commit gì**: user tự commit.

## 1. Đã làm trong chat

| Level | Việc chính | Kết quả (baseline / Power cuối phase) | Summary |
|---|---|---|---|
| 60 | Nối cửa P2 Node_10 ↔ Node_16. Cân số (dùng Suggest của tool). | 100% · 3,2k / 68k / 2,3M (**quá lớn**: làm trước khi có quy tắc cân tay) | 10 |
| 65 | User sửa map (graph trỏ Variant, link cửa). Xoá P2 Node_16. Cân tay. P3 Node_5: RV ×2 → Buff. | 100% · 2,1k / 17k / 353k | 11 |
| 70 | Xoá P2 Node_18, P3 Node_24–34. Cân tay. P3 Node_6 / Node_21: ×2 → Add. | 100% · 2,7k / 19k / 331k | 12 |
| 75 | User thêm `nextPhases` và cửa P2. Xoá node thừa. Cân theo **tổng phase**. Reward / RV ×2 → Add. | 100% · 8,1k / 43k / 397k | 13 |
| 80 | Khôi phục P1 Node_13 (Ambush). Xoá node thừa. Cân tay. P3 Node_7 ×106 → Add. | 100% · 3,9k / 33k / 390k | 14 |
| Map_Level34 | User đổi Fog sang Lever 1. Đã kiểm 3 level dùng chung prefab: 34, 34_TJ, 80_P3. | Lever1 mở Fog, Lever2 mở cửa | 15 |
| 5 | Khôi phục Level 5 thường về `15011927`. Xoá node thừa. Cân bộ 3 phase. | 100% · 722 / 8,6k / 126k | 15 |
| 10 | Tách P1 riêng. Khôi phục Level 10 thường. **Chuyển P1/P2/P3 sang prefab Variant**. Cân bộ 3 phase. | 100% · 3,1k / 27k / 214k | 16 |

## 2. Quy tắc làm việc đã thống nhất với user

- **Tự tính số, không dùng Suggest của tool** (tool hay lệch).
  - P1 để nhỏ, tăng dần qua các phase.
  - **Phase cuối chỉ vài trăm nghìn, không lên hàng triệu.**
  - Cân cả trap (DeBuff bom, Bomber, Range, Ambush), item, Reward và item ads.
- **Độ khó mặc định: P1 Easy, P2 Normal, P3 Hard.** Lưu vào EditorPrefs của tool bằng eval.
- **Multiplier quá mạnh (RV hay thường) và Reward ×2 → đổi sang Add Power** (`itemTypeOverride = Buff` / `powerMode = Add`). User đã duyệt nguyên tắc này.
- **Map thiếu dữ liệu thì báo user tự sửa, không vá tạm.** Các lỗi hay gặp:
  - graph trỏ prefab gốc thay vì Variant;
  - cửa phase chưa nối link;
  - `nextPhases` trống;
  - node thừa.
- Hỏi user số node tối đa của từng phase trước khi xoá node thừa. **Kiểm tra prefab trước khi xoá**: chỉ xoá node nằm trong danh sách tool báo "không có trên Map Controller". Bài học từ Level_75 P3 Node_20.
- **Tách level 3 phase:** level thường giữ nguyên (khôi phục về `15011927`, 30/09, trước khi GD làm 3 phase). Bộ P1/P2/P3 dùng config, graph và **prefab Variant** riêng của mình.
- Sau `git checkout <commit> -- file` phải chạy `git restore --staged` để chỉ để lại thay đổi trong working tree.
- **Luôn sao lưu** file vào scratchpad trước khi ghi đè.

## 3. Cơ chế mô phỏng cần nhớ khi tính số

- Giết enemy: Power += Power của enemy. **Bomber** nổ trừ đúng bằng Power của nó, nên net bằng 0.
- **Range Enemy**: khi còn sống, mỗi bước đi trong bán kính (số hop) đều bị trừ `rangeAttackDamageOverride`.
- **Ambush**: trừ sức phục kích, không cộng Power.
- Ở map có nhiều nhánh, người chơi mô phỏng thường **dọn hết phase trước khi đánh Boss**. Vì vậy:
  - Power lúc tới Boss ≈ Power lúc vào phase + Σ enemy + Σ Buff − DeBuff/Ambush.
  - Boss khoảng 55–70% (Easy) / 75–88% (Normal) / 85–92% (Hard) của tổng đó.
- Enemy mở đầu phase sau phải **lớn hơn** mốc của phase trước (Boss hoặc enemy bắt buộc mạnh nhất).
- Luật nhịp: mỗi enemy trên một hướng phải lớn hơn 0.8 lần enemy liền trước. Riêng Easy, enemy không được vượt (enemyRatio + 0.2) × Power lúc tới.
- `powerOverride` đặt trên Reward Room / Ambush **bị bỏ qua**. Phải ghi qua các trường `rewardRoom*Override`.
- Cảnh báo RV kiểu "nghiền enemy" hay xuất hiện ở node RV mà người chơi tới muộn. Đây là do cấu trúc map, chấp nhận được.

## 4. Quy trình cho level tiếp theo

Các script nằm trong `docs/superpowers/scripts/`:
- `ZZ_LevelCheck.cs`, `powerbalancer_lc.sh`, `ev.sh`, `ev2.sh`, `rmnodes.py`;
- `ZZ_Split.cs`, `ZZ_PrefabDiff.cs` (dùng khi tách level / dựng Variant).

**Các bước:**
1. Chép `ev.sh`, `ev2.sh`, `rmnodes.py` vào scratchpad.
2. Sao lưu asset của level vào scratchpad.
3. Copy `ZZ_LevelCheck.cs` vào `Assets/_Game/Scripts/ToolEditor/Editor/PowerBalancer/` và chạy `AssetDatabase.Refresh`.
4. Đặt độ khó qua eval: `EditorPrefs "HeroTower.PowerBalancer.PhaseDifficulty." + guid` = 0 / 1 / 2.
5. `Dump(root, "", out)` để xem toàn bộ entity, link, fog, trap. Sau đó `SP=... bash powerbalancer_lc.sh Check "<root>" "" <name>` để xem lỗi đọc, node bị bỏ qua và Validate.
6. Nếu map có vấn đề thì báo user và chờ user sửa.
7. Tính số theo tổng phase rồi chạy `Check "<root>" "<edits>"` và lặp lại cho tới khi baseline 100% và Validate không vi phạm.
8. **Cú pháp edit:**

   | Cú pháp | Ý nghĩa |
   |---|---|
   | `p:Node_x=V` | Đặt giá trị (enemy tổng chia đều) |
   | `p:Node_x#k=V` | Đặt giá trị entity số thứ k |
   | `!amb=V` | Sức Ambush |
   | `!rwK=V` | Giá trị reward thứ K |
   | `!rwmK=1` | Đổi reward thứ K sang Add |
   | `!rng=V` | Sát thương Range Enemy |
   | `!type=0` | Đổi loại item sang Buff |

9. Ghi số: `Apply(root, E) + ApplyRooms(root, E)` qua `ev.sh`. Check lại trên asset, đếm số dòng `→` (phải bằng 0, trừ cảnh báo).
10. Xoá `ZZ_*.cs` và `.meta` khỏi Assets, recompile, viết Summary mới.

**Tách level 3 phase:**
1. Copy config/graph của level thường sang P1.
2. Khôi phục level thường về `15011927`.
3. `ZZ_Split.Build(base, copy, out)` để dựng Variant.
4. `Verify` phải ra 0 khác biệt.
5. `Repoint` để trỏ graph sang prefab mới.

**Lưu ý với Unity CLI:**
- Lệnh `eval` có thể bị timeout nhưng vẫn chạy ngầm. Luôn dùng `--detach` + `job wait`, không chạy lại Apply.
- Nếu báo "Cannot connect … 7800" thì đợi `unity status --until-ready`, hoặc nhờ user focus Editor.

## 5. Việc còn mở

1. **Addressables:** prefab map của các level nhiều phase (5_P1, 10_P1/P2/P3, 60–80 Variant…) chưa nằm trong group nào. User sẽ làm sau.
2. **Level 10 thường** (bản 30/09) chỉ thắng 84% (16% kẹt). Chưa hỏi lại user có muốn cân không.
3. **Level 60** cân bằng Suggest nên số quá lớn (Boss P3 1,1 triệu). Nên cân tay lại theo quy tắc mới.
4. Level_75 P3: prefab còn object Node_20 rỗng. Nếu không dùng thì user xoá trong prefab rồi lưu lại graph.
5. Sửa Fog ở `Map_Level34` (prefab gốc) làm đổi cả Level_34 / 34_TJ.
6. Các mục mở về code tool trong Summary 9 §6 vẫn còn: luật "enemy quá yếu so với Power lúc tới", Suggest theo Target trên map lớn, Forbidden Power.
7. Summary 10–17, các spec/plan và `docs/superpowers/scripts/` **chưa commit**. File mới (Level_X_P1, MapGraph P1, prefab Variant) cũng cần add khi commit.
