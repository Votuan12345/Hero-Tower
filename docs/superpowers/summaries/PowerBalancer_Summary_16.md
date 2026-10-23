# Level Power Balancer — Summary 16 (2026-10-22, tách Level 10 + prefab Variant)

Đọc theo thứ tự **16 → 15 → 14**. Nhánh `relic-system`. Chưa commit gì (user tự commit).

## 1. Tách Level 10 (giống Level 5)

Commit `e073a6f5` (GD, 16/10) đã ghi đè Level 10 thường bằng bản P1: một node thành cửa phase, dời node, thêm Node_18 cùng link 15 ↔ 18, và sửa prefab. P2 = bản copy Level 72, P3 = bản copy Level 36. Không config nào trỏ tới P2/P3.

**Đã làm (user duyệt cả 4 mục):**
1. Tạo **`Level_10_P1.asset`** (`nextPhases` = P2, P3) và **`MapGraph_Layout_10_P1.asset`** từ bản GD.
2. Khôi phục `Level_10.asset`, `MapGraph_Layout_10.asset`, `Map_Level10.prefab` về **`15011927`**, rồi `git restore --staged`.
3. **Prefab Variant:**
   - `Map_Level10_P1 Variant.prefab` (mới, gốc là `Map_Level10`).
   - `Map_Level_10_P2.prefab` → Variant của `Map_Level72`; `Map_Level_10_P3.prefab` → Variant của `Map_Level36`. **Hai file này giữ nguyên GUID**, dung lượng giảm từ 44k/131k dòng xuống khoảng 1k dòng.
   - Kiểm chứng: so sâu từng thuộc tính component với bản copy cũ ra **0 khác biệt**; so cây object 2 chiều cũng khớp.
   - Graph P1/P2/P3 đã trỏ lại `mapPrefabEditor` và `mapPrefabReference.m_AssetGUID`.
4. Xoá node thừa (đều nằm trong danh sách "không có trên Map Controller"):
   - Level 10 thường: Node_18–25.
   - P1: Node_19–25 (giữ đến Node_18 là cửa).
   - P3: Node_23–34.

**Level 10 thường** (bản 30/09) đọc được bình thường. Baseline chỉ thắng 84% (16% bị kẹt); đây là tình trạng sẵn có của bản gốc, mình không sửa số.

**Addressables:** prefab map của các level nhiều phase chưa nằm trong group nào. User sẽ tự làm sau.

## 2. Cân số Level_10_P1 → P3 (Easy / Normal / Hard)

| Phase | Nội dung |
|---|---|
| P1 | Enemy 50 → 500; DeBuff-bom N3: 100 → 40 (lỗi kẹt 16%); Buff 60–80; BuffRV N8: 400 → 150 |
| P1 | **Boss N15: 1,100 → 1,150 (69%)** |
| P2 | Enemy mở đầu N2 / N8 / N6 = 1,400 / 1,400 / 1,500; Enemy khác 1,200–1,600 |
| P2 | **Enemy chắn EndRoom N5 / N15 = 8,000 / 10,000** |
| P2 | Buff 500; BuffRV N4 = 1,200; BuffRV N21 / N22: 0 → 1,000 |
| P3 | Enemy 6,000–12,000; Buff 3,000–4,000; DeBuff-bom 4,000; Reward Add 3,000; Ambush 5,000 |
| P3 | Đổi sang Add: N17 Multiplier ×2 → +6,000; N19 MultiplierRV ×3 → BuffRV +8,000 |
| P3 | BuffRV N13 / N22 = 6,000 / 5,000 |
| P3 | **Boss N18: 1 → 100,000 (88%)** |

**Kết quả:**
- Baseline thắng 100%. Relic 3 / Relic 4 thắng 88% / 84%.
- Power cuối phase: 3,1k / 27k / 214k.
- Validate không vi phạm.

## 3. Script mới (`docs/superpowers/scripts/`)

- **`ZZ_Split.cs`**
  - `Build(base, copy, out)`: dựng prefab Variant từ một bản copy unpack. Các bước: xoá object chỉ có ở base, clone object chỉ có ở copy, chép thuộc tính khác nhau và đổi tham chiếu nội bộ sang instance mới. Ghi đè đúng đường dẫn cũ thì GUID được giữ.
  - `Verify(a, b)`: so sâu từng thuộc tính.
  - `Repoint(graph, prefab)`: trỏ graph sang prefab mới.
  - `Prepare()`: viết riêng cho Level 10.
  - **Lỗi đã sửa:** khi chép ObjectReference phải dừng, không đi tiếp vào `m_FileID`; nếu không, danh sách node của MapController thành null.
- **`ZZ_PrefabDiff.cs`**: so cây object (đường dẫn, vị trí, sprite, danh sách component) giữa 2 prefab.
- **`ev.sh` / `ev2.sh`**: gọi eval qua Unity CLI. `ev2` ghi giá trị trả về ra file.
