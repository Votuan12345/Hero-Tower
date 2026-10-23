# Level Power Balancer — Summary 9 (2026-10-20, tổng kết chat)

Tổng kết cả đoạn chat ngày 2026-10-20. Đọc theo thứ tự **9 → 8 → 7** (6 nếu cần lịch sử). Nhánh `relic-system`. **Chưa commit gì**: user tự commit.

## 1. Đã làm trong chat

| Bước | Kết quả | Tài liệu |
|---|---|---|
| GD feedback "Nhịp sức mạnh theo tiến trình" → brainstorm | GD chốt mốc / trần / nhịp / tường relic / thứ tự ưu tiên / báo cáo kiểu A (xem Summary 7 §2) | — |
| Spec (đã qua builder check, user duyệt) | | `docs/superpowers/specs/2026-10-20-power-balancer-progression-design.md` |
| Plan 8 task, chạy Native | 4 file mới + sửa 9 file; review cuối (opus) có 6 điểm Important, đã sửa hết | `docs/superpowers/plans/2026-10-20-power-balancer-progression.md`, Summary 7 |
| Session phụ sửa các Minor | Chọn bản tốt nhất theo Rank trong Target, `IsWall` chỉ bật khi tường chạy, lý do sau tường, tường không hạ Boss, loại cảnh báo `PartlyUnbeatable`, thêm test | Summary 8 |
| GD guide | §4c mới (luật nhịp, ưu tiên), §5 (cột bảng Node, cảnh báo mới) | `docs/superpowers/testing/PowerBalancer_GD_Guide.md` |
| Cân số Level_35 và Level_55 bằng tool | Ghi thẳng vào asset (như Apply), chưa commit | §3, §4 bên dưới |

**Test cuối:** PowerBalancer 234/234, EditMode 421/421 (theo Summary 8).

## 2. Hướng dẫn đã gửi user

- **Cách test tool:**
  1. Menu HeroTower → Power Balancer → Open Tool, chọn root `Level_35_P1`, bấm Validate / Reload rồi Analyze.
  2. Xem các cột mới và dòng ▸.
  3. Thử Suggest Enemy + Boss với Boss P1 đã Lock.
  4. Thử Target P2 nhỏ: phải báo "tổng tối thiểu … mốc".
  5. Thử Lock enemy mở đầu: phải báo "CHƯA ĐẠT — bị nhường".
  6. Thử tường relic.
- **Cảnh báo nào nên sửa tay:**
  - Nên sửa: Dưới mốc, Vượt trần, Không vượt được.
  - Tuỳ ý đồ thiết kế: Tụt nhịp, Tăng đột ngột.
  - **Không phải lỗi:** Cần relic (đây là đường thắng nhờ relic).
  - Không sửa số: Kịch bản relic làm thua (xử lý bằng pool), Chưa kiểm chứng (kiểm map).
- **Không nên dùng Suggest theo Target cho Level_35.** Bản thử ra kết quả tệ: Buff về 1, DeBuff P3 Node_14 lên 110,000, Boss tụt xuống 49%.

## 3. Level_35 (root `MultiPhase Map/Phase 1/Levels/Level_35_P1.asset`)

User đã Apply một bộ số trước đó (P2 mở đầu 4,800–5,100; Boss P3 220,000). Mình nâng thêm các "điểm khó" trước Boss:

| Node | Cũ → Mới |
|---|---|
| P2 Node_6 | 5,600 → 9,900 |
| P2 Node_7 (mốc P2) | 7,100 → 19,000 |
| P3 Node_2 (mở đầu) | 15,000 → 23,000 |
| P3 Node_4 | 17,000 → 19,000 |
| P3 Node_9 | 34,000 → 120,000 |
| P3 Node_17 | 60,000 → 120,000 |
| P3 Node_12 Boss | 220,000 → 310,000 (91%) |

**Kết quả:**
- Kiểm lại không vi phạm luật nhịp.
- Hướng nhờ relic: 5. Baseline thắng 100%, kịch bản relic thắng 88%.
- Hướng chính P1 1 / P2 2 / P3 4: không đạt, do map. User xác nhận **không sửa được link map**.

**Gợi ý còn mở:**
- P3 Hard → Normal (Hard cần đúng 3 hướng mà map có 4).
- P1 Easy → Normal, hoặc hạ Boss về ~1,900 (Boss 2,222 = 80% là quá khó cho Easy).
- Tick RV OP cho P3 Node_10. Hạ RV P2 Node_11 xuống ~200 hoặc tick RV OP.

## 4. Level_55 (root `MultiPhase Map/Phase 1/Level_55_P1.asset`, độ khó Easy / Normal / Hard)

**Trước khi sửa:**
- P1: 23% lượt bị kẹt. Người chơi dính DeBuff Node_8 trước nên không hạ nổi enemy 360, baseline chỉ thắng 77%.
- P2: enemy mở đầu 820 ≤ mốc 870. Node_7 mạnh hơn Boss. Boss chỉ 55%.
- P3: enemy 9–15% Power lúc tới, Boss 14%.
- Hướng nhờ relic: 0.

**Đã ghi 18 số:**

| Phase | Node | Cũ → Mới |
|---|---|---|
| P1 | Node_2 Buff | 180 → 300 |
| P1 | Node_5, Node_6 | 360 → 230 |
| P1 | Node_9 | 870 → 560 |
| P2 | Node_4, Node_5 | 1,200 → 1,300; 2,800 → 3,100 |
| P2 | Node_8 Boss | 4,700 → 7,200 |
| P3 | Node_2, Node_4 | 3,000 → 11,000; 2,600 → 13,000 |
| P3 | Node_5, Node_9 | 3,600 → 19,000; 3,200 → 19,000 |
| P3 | Node_6, Node_10 | 4,500 → 33,000; 3,800 → 31,000 |
| P3 | Node_11, Node_12 | 4,400 → 60,000; 5,000 → 58,000 |
| P3 | Node_17, Node_19 | 4,500 → 81,000; 3,900 → 83,000 |
| P3 | Node_20 Boss | 6,500 → 260,000 |

**Kết quả:**
- Baseline thắng 100%.
- Hướng nhờ relic: 5.
- Kiểm lại không vi phạm luật nhịp.

**Còn chưa đạt:**
- Boss P3 = 82%, Hard cần 85%. Thử 290,000 thì chỉ lên 83% mà hướng nhờ relic vọt lên 9, vượt tối đa 6, nên giữ 260,000.
- Hướng chính P1 1 / P2 1 / P3 7: do map.
- Kịch bản relic thắng 88%, khả năng do Forbidden Power.

**Git:** `Level_55_P.asset` bị xoá, `Level_55_P1.asset` mới chưa track. Khi commit phải add file mới.

## 5. Script dùng lại (cân số qua Unity CLI)

`docs/superpowers/scripts/ZZ_LevelCheck.cs` + `docs/superpowers/scripts/powerbalancer_lc.sh`.

**Cách dùng:**
1. Copy `ZZ_LevelCheck.cs` vào `Assets/_Game/Scripts/ToolEditor/Editor/PowerBalancer/`.
2. Chạy `bash powerbalancer_lc.sh <Check|Tune|Apply> "<root asset path>" "<edits/steps>" <outname>`.
3. Xoá file `.cs` và `.meta` sau khi dùng.

**Các lệnh:**
- `Check`: Analyze số hiện tại, hoặc số có edits áp lên nháp. In điểm, hướng, Validate, từng node kèm Power lúc tới và cảnh báo.
- `Tune`: chạy các bước `key=value` (gán số) hoặc `key@ratio` (× Power lúc tới, mô phỏng lại sau mỗi bước), rồi Constrain. Cuối file in dòng `EDITS:` để Apply đúng bộ số đã kiểm.
- `Apply`: ghi edits vào asset như nút Apply của tool.

**Edits** có dạng `"1:Node_6#0=9900;2:Node_9#0=120000"` (phase:node#chỉ số entity số = giá trị).

**Lưu ý:**
- Luôn chạy bằng `--detach` + `unity job wait`. `eval` thường bị giới hạn 5 giây và **vẫn chạy ngầm sau khi báo timeout**: Level_35 từng bị nâng chồng 2 lần vì chạy lại.
- Khi Apply, dùng chuỗi `EDITS` cố định, không chạy lại Tune.

## 6. Việc còn mở

1. **Mục tiêu số hướng chính riêng cho từng level**, cho map tuyến thẳng (Level_35, Level_55). Mình đã đề xuất, user chưa trả lời.
2. **Luật "enemy quá yếu so với Power lúc tới"**: luật nhịp chỉ so enemy với enemy trước nó, nên không bắt được trường hợp P3 Level_35 / 55 chỉ 10–15%.
3. **Suggest theo Target trên map nhiều node** vẫn đẩy Buff về 1 và có thể sinh DeBuff rất to (Level_35 P3 Node_14 = 110,000). Cần chặn DeBuff theo trần / nhịp.
4. **Forbidden Power** làm kịch bản relic thắng thấp hơn baseline (việc mở từ Summary 6).
5. **Level_45_P2** thiếu cửa thoát phase (lỗi dữ liệu của GD).
6. `.superpowers/` chưa có trong `.gitignore`.
7. User chưa xem giao diện mới của window: cột mới trong bảng Node và dòng ▸.
