# Level Power Balancer — Summary 46 (2026-10-27, TỔNG KẾT CHAT + đầu vào cho đợt nâng cấp tool)

Phiên tiếp theo đọc **46 trước**. Nếu cần chi tiết thì đọc thêm:
- **45**: bảng số Level 40–80 và các bài học;
- **36 §2**: cách cân bậc thang;
- **29 §2**: cách GD xếp số ở 12 level thường.

Nhánh `relic-system`. Code tool nằm ở `Assets/_Game/Scripts/ToolEditor/Editor/PowerBalancer/`. Spec cũ:
- `specs/2026-10-15-level-power-balancer-design.md`;
- `…-10-19-…-target-power-design.md`;
- `…-10-20-…-progression-design.md`.

## 1. Chat này đã làm gì

- **Cân lại Level 40 → 80 (9 level, 3 phase) theo kiểu bậc thang.**
  - Mỗi level đều đi theo cùng quy trình: Dump graph → lập bản nháp → user duyệt → Apply một lần → Check lại trên asset → xoá `ZZ_LevelCheck`.
  - Số chi tiết của từng level nằm ở Summary 37–45.
- **Kết quả chung:**
  - Baseline thắng 100%, Validate không vi phạm ở mọi level.
  - Power cuối phase khoảng **0,8–1,35k / 18–40k / 500–580k**.
  - Relic thắng 72–87%, đa số khoảng 76–80%.
- **Commit:** Level 35–50 user đã commit trong `b3527c08`. **Level 55–80 và Summary 37–46 chưa commit.**
- **Toàn bộ level 3 phase (5 → 80) đã cân xong.** Việc còn lại là chơi thử trong game.

## 2. Luật mới chốt trong chat này (thêm vào Summary 36 §2)

| # | Luật | Nguồn |
|---|---|---|
| 1 | **BuffRV chỉ cao hơn Buff / Reward thường cùng phase một chút**, khoảng 1,2–1,6 lần. Ví dụ thường 300 thì RV 400–500. Không được thấp hơn (không ai xem ads), cũng không gấp đôi. | User, sau Level 40 / 45 |
| 2 | **Start Power lớn (50–500) thì nhân cả map**, kể cả Start Power (×0.1–0.5), để Power ra khỏi P1 khoảng 1k. Start Power nhỏ (2–10) thì nén log `v' = s·(v/s)^k`, với k = 0.6–0.65. | User duyệt cho 50, 65, 70, 75, 80 |
| 3 | **P1 kết thúc bằng EndRoom có nhiều lối ra** (2–3 enemy cạnh EndRoom): coi mỗi enemy là một lối ra. Lối ra cạnh hub thường bị PaceSpike vì người chơi đánh ngay khi vừa đủ, nên phải hạ xuống. | Level 50, 70, 80 |
| 4 | **Mồi đầu phase sau < Power ra khỏi phase trước ở lượt THẤP NHẤT,** không phải trung vị. Sai chỗ này thì baseline kẹt 2–9% ngay đầu P2. | Level 50, 70, 80 |
| 5 | **Reward Multiply ×2 đổi sang Add** bằng `!rwmK=1;!rwK=V`. RewardRoomPowerMode: None 0 / Add 1 / Multiply 2. | Level 65 |
| 6 | **Boss / tường = Power tới ở lượt kém nhất** (dư vài chục tới vài nghìn), khoảng 83–95% Power tới trung vị. Nếu trung vị cao hơn hẳn min thì BossTooEasy (dưới 85%) là chấp nhận được. | Level 60 |
| 7 | **Buff / Reward GD đặt quá lớn so với enemy** (Buff 2,000 khi enemy ~1,5k; Reward 2,000; DeBuff 30k) thì hạ về cỡ 5–15% Power lúc tới. | Level 45, 50, 60 |
| 8 | **Relic 72–80% là đặc điểm của cách cân chặt.** Nới cổng chỉ tăng khoảng 2%. Thua là "Kẹt", rải ở P2 / P3. | Level 45–80 |
| 9 | **ĐIỂM CHƯA do số hướng** (map thẳng hoặc nhiều nhánh) là lệch cấu trúc, không sửa bằng số được. | Hầu hết level |

## 3. Việc tiếp theo: NÂNG CẤP TOOL ĐỂ TỰ XẾP SỐ (user yêu cầu)

### 3.1 Mục tiêu (lời user)

- Tool tự config điểm **"thông minh được như Claude"**, vì GD sẽ không tự xếp điểm nữa.
- Áp dụng cho **cả level 3 phase lẫn level thường.**
- Học theo cách GD đã xếp ở các level hiện có (12 level thường trong Summary 29 §2, cùng các level 3 phase đã cân trong chat).
- **Độ khó tăng theo số level:** level càng về sau càng khó. **Xen giữa một vài level dễ** để người chơi dễ thở.

### 3.2 Thuật toán mình đang làm bằng tay (cần chuyển thành code)

Với mỗi phase (level thường coi như 1 phase):

1. **Đọc graph.** Xác định:
   - điểm xuất phát, các ngã ba / ngã tư (hub), nhánh cụt, teleport, cửa / cần gạt / sương mù;
   - node bắt buộc trước đích: tường trước EndRoom, Boss, các enemy chắn Boss;
   - các lối ra của P1 khi có nhiều enemy cạnh EndRoom.
2. **Power vào phase:**
   - P1 dùng Start Power (sau khi nhân / nén theo luật 2);
   - phase sau dùng Power ra khỏi phase trước ở **lượt thấp nhất**.
3. **Gán vai trò cho từng enemy theo vị trí trên graph:**
   - **Mồi:** cạnh điểm xuất phát, 50–90% Power vào phase. Phải lớn hơn mốc của phase trước và nhỏ hơn Power ra thấp nhất.
   - **Cổng:** enemy đầu tiên sau hub, 75–100% Power **khi tới sớm nhất**. Buộc người chơi ăn mồi bên khác trước.
   - **Mồi sau cổng / node sâu:** khoảng 10–40% Power khi tới, cộng dồn để tạo đà.
   - **Chắn Boss:** enemy cuối trên mỗi đường vào đích, lớn nhất trong phase trừ Boss.
   - **Boss / tường:** ≈ Power tới ở lượt kém nhất, tức khoảng 80–88% Power nếu ăn hết map.
   - **Bomber:** không cộng Power. Chỉ cần lớn hơn mốc phase trước và nhỏ hơn Power tới.
4. **Item:**
   - Buff / Reward thường khoảng 5–15% Power lúc tới;
   - DeBuff / Ambush / Range khoảng 3–15%;
   - BuffRV theo luật 1;
   - Reward Multiply đổi sang Add.
5. **Kiểm tổng:** P1 ra khoảng 0,7–1,35k, P2 khoảng 18–47k (map nhỏ thì thấp hơn), P3 khoảng 500–600k. Lệch thì co / giãn các node sâu trước, rồi mới tới cổng.
6. **Mô phỏng (Check) rồi lặp:**
   - baseline thắng 100%;
   - `tới min` của Boss / tường chỉ vừa vượt;
   - Validate sạch, gồm PaceSpike cho enemy Easy (≤ 0.8 × Power tới trung vị);
   - mồi phase sau không làm kẹt.
   - Thường mất 2–4 vòng.

### 3.3 Những chỗ tool hiện tại làm sai so với cách trên (đã ghi từ Summary 29 / 36)

- Mốc của phase sau đang so với Boss phase trước. Cần so với **Power người chơi mang sang** (lượt thấp nhất).
- **PaceDrop / sàn nhịp** đang báo lỗi cho mồi sau cổng. Kiểu bậc thang cần tắt cho mồi.
- **PaceSpike** báo cho tường / lối ra cạnh hub (người chơi tới đúng lúc vừa đủ). Cần luật riêng.
- **Apply không ghi Start Power.** Đang phải set `playerStartPower` bằng eval.
- **Suggest / Target bị trôi số.** User đã nói thích số mình tính tay hơn (memory 2026-10-21).
- **Không có khái niệm "vai trò node"** (mồi / cổng / chắn / tường). Đây là phần lõi cần thêm.
- **Không có đường cong độ khó theo số level.**

### 3.4 Đường cong độ khó theo level (cần brainstorm với user trước khi code)

Gợi ý các "núm" độ khó mà tool có thể điều chỉnh theo số level:

- **Độ chặt cổng:** % Power khi tới sớm nhất. Dễ khoảng 70%, khó khoảng 95–100%.
- **Độ dư ở Boss / tường:** Power tới min / Boss. Dễ khoảng 1,15, khó khoảng 1,00–1,02.
- **Tỉ lệ enemy lớn hơn Power vào phase.** Dễ khoảng 50%, khó khoảng 80–100% (dữ liệu GD: 70–100%).
- **Lượng mồi và Buff.** Level dễ nhiều mồi, Buff lớn hơn.
- **Trap.** Dễ khoảng 3–5%, khó khoảng 10–15%.
- **Độ khó phase** (Easy / Normal / Hard) có thể tăng dần theo level, thay vì cố định P1 Easy / P2 Normal / P3 Hard.
- **Level "thở"**, ví dụ mỗi 5 level có 1 level dễ hơn đường cong một bậc. Cần user chốt nhịp: cố định hay GD tự đánh dấu.

**Câu hỏi để chốt ở phiên sau:**
1. Độ khó tính theo số level tuyệt đối (1…N), hay theo nhóm / chương?
2. Level dễ xen giữa: chu kỳ cố định (mỗi 5 / 10 level), sau mỗi level Boss, hay GD đánh dấu bằng tay?
3. Tool tự Apply luôn, hay đưa bản nháp cho GD duyệt như quy trình hiện tại?
4. Level thường có cần mục tiêu Power cuối (giống 0,7–1,35k / 500k của 3 phase) hay chỉ cần nhịp trong level?
5. Có giữ "Relic thắng khoảng 75–85%" làm mục tiêu không?
6. Tool có được tự đổi Start Power / Multiply → Add không, hay chỉ đề xuất?

Nên bắt đầu phiên sau bằng **superpowers:brainstorming** → viết spec → viết plan → code + test, như các đợt trước của tool.

## 4. Việc còn mở khác

1. Commit Level 55–80 và Summary 37–46.
2. Chơi thử trong game các level đã cân.
3. Node graph thừa không có trên Map Controller (Level 60 P2 / P3, 65 P1 / P3, 25 P1 Node_29): user tự dọn.
4. Lúc cân, `git status` có thay đổi không phải của mình: `Level_40*`, `Map_Level40/45`, `Level_55_P1` + `Map_Level_55_P1.prefab`, `Test.unity`, `.mat` Hovl, font. Có lẽ do user chơi thử hoặc Editor tự serialize lại. User tự kiểm khi commit.
5. Script tạm vẫn để ở `docs/superpowers/scripts/` (`ZZ_LevelCheck.cs`, `powerbalancer_lc.sh`, `ev.sh`). Cách dùng xem Summary 36 §2.5. Phần lõi của các script này có thể chuyển vào tool khi nâng cấp.
