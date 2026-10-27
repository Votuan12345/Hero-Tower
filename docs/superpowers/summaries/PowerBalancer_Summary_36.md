# Level Power Balancer — Summary 36 (2026-10-27, TỔNG KẾT CHAT: cân lại 3 phase theo kiểu BẬC THANG)

Phiên tiếp theo đọc **36 trước**, cần thì đọc thêm **29** (lý do đổi cách cân) và **17** (quy trình tool cũ, cú pháp edit). Chi tiết số của từng level nằm ở Summary 29–35. Nhánh `relic-system`.

## 1. Đã làm trong chat

**Vấn đề user báo:** qua P1 xong, người chơi đã mạnh hơn mọi enemy của P2 (trừ enemy cuối), và P3 cũng vậy. Chọn node nào cũng thắng nên người chơi không phải suy nghĩ.

**Nguyên nhân:** cách cân cũ (Summary 10–28) so enemy mở đầu phase sau với **Power của Boss phase trước**, chứ không so với **Power người chơi mang sang**, vốn cao hơn nhiều vì Power cộng dồn.

**Hướng xử lý (user chọn hướng A):** xếp mỗi phase thành bậc thang giống level thường của GD. User chấp nhận tổng cao hơn trước: P3 khoảng 500–600k, vẫn không lên hàng triệu.

| Level | P1 | Power cuối phase (P1 / P2 / P3) | Summary | Commit |
|---|---|---|---|---|
| 5 | giữ nguyên | 722 / 32k / 522k | 29 | `f02771b4` (user) |
| 10 | ×1/3, Start Power 100 → **35** | 1,1k / 33k / 507k | 30 | `f02771b4` |
| 15 | giữ nguyên | 980 / 14k / 541k | 31 | `f02771b4` |
| 20 | ×0.4, Start Power 100 → **40** | 1,1k / 39k / 581k | 32 | `f02771b4` |
| 25 | nén log 0.65 | 1,35k / 43k / 565k | 33 | `f02771b4` |
| 30 | nén log 0.62 | 1,2k / 47k / 560k | 34 | `f02771b4` |
| 35 | nén log 0.6 | 1,2k / 25k / 592k | 35 | **chưa commit** |

- Mọi level ở trên đều đạt: baseline thắng 100%, Relic 3 / 4 thắng khoảng 80–90%.
- Ở lượt chạy kém nhất, người chơi tới mốc cuối mỗi phase với Power chỉ vừa đủ thắng.

**Còn lại:** Level **40, 45, 50, 55, 60, 65, 70, 75, 80** vẫn đang phẳng theo cách cân cũ. Level 40 chưa bắt đầu và chưa đụng file nào.

## 2. CÁCH CÂN KIỂU BẬC THANG (dùng cho các level còn lại)

### 2.1 Nguyên tắc (rút ra từ 12 level thường của GD)

- **Phần lớn enemy của một phase phải mạnh hơn Power lúc vào phase.** Ở level thường, 70–100% enemy lớn hơn Start Power.
- Mỗi phase gồm bốn vai trò:

| Vai trò | Kích thước | Vị trí | Ý nghĩa |
|---|---|---|---|
| **Mồi** | 50–90% Power lúc vào phase, vài con | Cạnh điểm xuất phát | Đánh được ngay |
| **Cổng** | **75–100% Power khi tới sớm nhất** | Ở ngã ba / ngã tư | Phải ăn mồi bên nào trước mới mở được. Đây là chỗ người chơi phải suy nghĩ. |
| **Mồi sau cổng** | Nhỏ hơn cổng đứng trước | Sau cổng | Phần thưởng cho việc mở cổng |
| **Enemy cuối / tường / Boss** | ~80–88% Power nếu ăn hết map | Cuối phase | Lượt chạy kém nhất tới chỉ dư vài chục. Bỏ sót nhiều nhánh là thua. |

- **Trap** (DeBuff, Ambush, sát thương Range) nhỏ, khoảng 3–15% Power lúc tới. Không có trap hay rương nào cao bất thường.
- **Không cần ép từng con đều chặt.** Mỗi lần giết enemy, Power cộng nguyên giá trị con đó, nên trong một phase chỉ có khoảng 3–5 cổng thật sự chặt. Các node sâu thường chỉ còn 10–40% Power khi tới, chuyện này bình thường.
- **Enemy mở đầu phase sau phải lớn hơn mốc cuối của phase trước.** Mốc cuối là tường / Boss, hoặc enemy mạnh nhất nếu phase không có tường.

### 2.2 Mức tổng mục tiêu

- **Power ra khỏi P1 khoảng 0,7–1,35k.**
- **P2 khoảng 25–47k.** Map nhỏ thì thấp hơn: Level 15 chỉ 14k.
- **P3 khoảng 500–600k.**
- Một phase kiểu bậc thang làm Power tăng khoảng 15–40 lần. Vì vậy nếu P1 ra quá lớn thì P3 sẽ lên tới hàng triệu, và **phải thu nhỏ P1 trước**.

### 2.3 Thu nhỏ P1 (khi Power ra khỏi P1 lớn hơn khoảng 1,35k)

- **Start Power lớn (100):** nhân mọi số với cùng một hệ số, kể cả Start Power. Ví dụ Level 10 nhân 1/3 (100 → 35), Level 20 nhân 0.4 (100 → 40).
  - Tool không ghi Start Power. Phải tự đặt `playerStartPower` trên `Level_X_P1` qua eval.
  - User đã duyệt việc Start Power khác level thường.
- **Start Power nhỏ (10):** dùng **nén log** `v' = 10 × (v / 10)^k`, với k khoảng 0.6–0.65. Nén cả enemy, Buff, DeBuff, Reward, Ambush và sát thương Range.
  - Số nhỏ gần như giữ nguyên, số lớn bị thu mạnh, thứ tự bậc thang không đổi.
  - **Boss P1 đặt bằng tay** sao cho lượt chạy kém nhất tới Boss chỉ vừa đủ, thường khoảng 450–500.
  - Bomber 5 giữ nguyên.
  - Enemy đầu tiên không được vượt khoảng 0.8 lần Power lúc tới (Easy), nếu không sẽ bị PaceSpike. Ví dụ Level 35 N3 phải hạ xuống 35.

### 2.4 Cách tính số cho P2 / P3

1. Chạy `Dump` để xem graph: ngã ba, nhánh cụt, teleport, tường trước EndRoom / Boss.
2. Xác định **Power vào phase thấp nhất**, tức Power cuối phase trước ở lượt chạy kém nhất.
3. Đặt mồi, rồi cổng theo **Power khi tới sớm nhất** (cột `tới min/median/max` trong Check).
4. Tính Power tối đa trước enemy cuối: Power vào + Σ enemy + Σ Buff/Reward − trap. Đặt tường / Boss bằng khoảng 80–88% số đó.
5. Chạy Check, rồi chỉnh tới khi đạt:
   - baseline thắng 100%;
   - cột `tới min` của mốc cuối chỉ vừa vượt giá trị mốc;
   - tổng mỗi phase nằm trong mục tiêu ở §2.2.
6. **Bỏ qua các cảnh báo sau khi cân kiểu bậc thang** (đã thống nhất với user):
   - `PaceDrop` / "tụt nhịp" ở mồi sau cổng;
   - `AboveCeiling` khi phase không có tường cuối;
   - RV "nghiền enemy" ở node tới muộn.
7. **Phase có 2 tường trước EndRoom** (Level 10, 20, 25, 30): đặt hai tường bằng nhau, coi như hai lối ra cho người chơi chọn. Ai đánh cả hai thì được thêm Power, nên Power vào P3 dao động mạnh hơn.
8. Độ khó trong EditorPrefs: **P1 Easy / P2 Normal / P3 Hard**. Đặt lại mỗi lần làm level mới, vì giá trị cũ có thể bị lệch.

### 2.5 Quy trình thao tác (đã dùng cho 7 level)

1. Sao lưu 3 config vào scratchpad, thư mục `bakXX/`.
2. Copy `docs/superpowers/scripts/ZZ_LevelCheck.cs` vào `Assets/_Game/Scripts/ToolEditor/Editor/PowerBalancer/`. Chạy `unity recompile`, rồi `unity status --until-ready`.
   - Ngay sau khi copy, lần gọi đầu thường báo "Cannot connect 7800". Chờ ready rồi chạy lại.
3. Đặt độ khó và Dump trong cùng một lệnh eval:
   - đặt `EditorPrefs` theo `PhaseRunState(root).Phases` với giá trị 0 / 1 / 2;
   - sau đó gọi `ZZ_LevelCheck.Dump(root, "", out)`.
4. Lưu edit của từng phase vào các file `lXXp1.txt`, `lXXp2a.txt`, `lXXp3a.txt` trong scratchpad. Chạy `SP=... bash powerbalancer_lc.sh Check "<root P1>" "<p1;p2;p3>" <name>`. Đây chỉ là nháp, không ghi asset.
5. **Gửi bản nháp cho user duyệt.** Mỗi bảng có các cột: vai trò, node cũ → mới, % Power khi tới sớm nhất.
6. Sau khi user duyệt, ghi số vào asset bằng `ev.sh`:
   - gọi `ZZ_LevelCheck.Apply(root, E)` và `ZZ_LevelCheck.ApplyRooms(root, E)`;
   - nếu có đổi Start Power, set thêm `playerStartPower`.
   - Chỉ chạy **một lần**, không chạy lại Apply.
7. Kiểm tra lại:
   - `git diff` phải có `rangeAttackDamageOverride`, `rewardRoomAmbushPowerOverride` và `value` của Reward;
   - chạy `Check "<root>" ""` trên asset, kết quả phải khớp bản nháp.
8. Xoá `ZZ_LevelCheck.cs` và file `.meta` khỏi Assets, recompile (0 lỗi CS). Viết Summary, cập nhật memory. **Không commit.**

**Cú pháp edit:** xem Summary 17 §4.8. Chat này bổ sung:

| Cú pháp | Ý nghĩa |
|---|---|
| `start=V` | Start Power, chỉ dùng khi thử số |
| `p:Node_x#0=V` | Boss có kèm công chúa |
| `p:Node_x!rng=V` | Sát thương Range |
| `p:Node_x!rw0=V` | Reward thứ 0 |
| `p:Node_x!amb=V` | Ambush |

## 3. Việc còn mở

1. **Level 40 → 80** cân lại theo §2. Nên làm lần lượt; mỗi level gửi bản nháp cho user trước khi ghi.
2. **Level 35 chưa commit** (3 file `Level_35_P1/P2/P3.asset`). Summary 29–36 cũng chưa commit.
3. Chưa chơi thử trong game các level đã cân theo kiểu bậc thang.
4. `Level_25_P1` còn spawn thừa ở Node_29 (Power 2,880, không có trên map). User tự xử lý.
5. Có thể sửa luật trong tool cho hợp kiểu bậc thang (chưa làm):
   - mốc của phase sau lấy theo Power người chơi ra khỏi phase trước;
   - tắt PaceDrop với mồi;
   - Apply ghi cả Start Power.
6. Các mục mở cũ trong Summary 17 §5 (Addressables cho prefab Variant…) vẫn còn.
