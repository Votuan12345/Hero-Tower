# Level Power Balancer — Summary 37 (2026-10-27, Level 40: nén P1 + bậc thang P2/P3)

Đọc **37 → 36** (cách cân bậc thang §2, quy trình §2.5). Nhánh `relic-system`. Chưa commit (user tự commit). Sao lưu 3 config trước khi ghi: scratchpad phiên `af3c4ece…/scratchpad/bak40/`.

## 1. Hiện trạng trước khi cân

- **P1:** Power ra khỏi P1 tới **2,2k**, quá ngưỡng 1,35k. Start Power 10 → nén log **k = 0.65**.
- **P2:** hai mồi N2 / N3 cạnh điểm xuất phát, ngã ba sau Buff N4: nhánh bắc N6 → N7 → N12 → N8, nhánh nam N5 → N10 → N16 → N11. N15 bắt buộc trước N17 → Boss N18.
- **P3:** hai Bomber mở đầu N2 / N11. Bên phải có teleport tp1 N13 → N8 → hub N7, nên 66% lượt đi thẳng vào chuỗi N7 → N9 → N10 → Boss N25. Nhánh dưới N16 → N17 → N20 → N19 / N22 → N24 (tp2 N23 ↔ N18).

## 2. Số đã ghi (user duyệt)

**P1 (Easy)**

| Loại | Cũ → mới |
|---|---|
| Enemy N3 / N4 (Bomber) / N8 (Bomber) / N9 / N13 / N14 / N12 | 40 / 70 / 100 / 120 / 150 / 180 / 500 → 25 / 35 / 45 / 50 / **50** / 65 / 127 |
| **Boss N20** | 900 → **380** |
| Buff N2 / N10 · BuffRV N6 / N23 | 50 / 120 · 150 / 400 → 28 / 50 · 58 / 110 |
| Ambush N11 · Reward N19 (Add) | 60 · 250 → 32 · 81 |
| Range N9 | giữ 8 |

N13 hạ xuống 50 (79% Power tới) để không bị PaceSpike, vì 93% lượt đi N5 → tp → N13.

**P2 (Normal)**

| Vai trò | Cũ → mới |
|---|---|
| Mồi N2 / N3 | 1,100 / 1,200 → 450 / 600 |
| Buff N4 | 800 → 250 |
| Cổng N6 / N5 | 1,500 / 1,500 → 1,300 / 1,500 |
| Chuỗi bắc N7 / N12 / N8 | 1,900 / 2,300 / 2,800 → 2,000 / 2,600 / 2,500 |
| Nhánh nam N10 / N16 Buff / N11 | 1,800 / 800 / 2,200 → 1,600 / 400 / 1,900 |
| Nhánh phụ N9 DeBuff / N14 / N13 Reward | 1,000 / 2,300 / 1,000 → 600 / 2,000 / 800 |
| N15 / N17 Buff | 4,500 / 2,000 → 3,000 / 800 |
| **Boss N18** | 23,000 → **18,500** |

**P3 (Hard)**

| Vai trò | Cũ → mới |
|---|---|
| Bomber N2 / N11 | 24k → 20k |
| Buff N3 / N12 / N15 · N22 | 4k → 3k · giữ 4k |
| DeBuff N4 / N14 | 8k → 4k |
| Mồi trái N5 | 20k → 22k |
| **Cổng hub N7** | 22k → **40k**, Range 1,500 → 2,000 |
| Cổng phải N16 | 21k → 28k |
| N9 / N10 | 23k / 26k → 33k / 35k |
| N17 / N19 / N24 · Reward N20 | 23k / 28k / 30k · 6k → 35k / 42k / 40k · 8k |
| BuffRV N6 / N21 | giữ 4k |
| **Boss N25** | 218k → **275k** |

## 3. Kết quả (Check trên asset, khớp bản nháp)

- Baseline thắng 100%. Relic 3 / Relic 4 thắng 85% / 82%.
- Power cuối phase: **830 / 40k / 577k** (cũ 2,2k / 51k / 457k).
- **Validate không vi phạm.**
- Lượt chạy kém nhất tới các mốc: Boss P1 386 · Boss P2 18,508 · cổng P3 N7 40,016 · Boss P3 275,350.
- Cảnh báo còn lại (chấp nhận): PaceDrop P3 N16, RV P3 N6 / N21, DominantRoute P1 93% / P3 66% (do teleport).
- Đã xoá `ZZ_LevelCheck.cs`, recompile 0 lỗi CS.

## 4. Ghi chú

- Power ra khỏi P1 ~830, ở mức thấp của khoảng mục tiêu. Muốn cao hơn: nén k = 0.7.
- Cổng N7 P3 rất sát (dư 16). Muốn nới cho Hard: N7 ≈ 38k.
- Sau Apply, git có thêm thay đổi ở vài `.mat` Hovl Studio, `PlayDataEditor.asset`, `Fredoka-Bold SDF.asset` — do Editor tự serialize lại khi `SaveAssets`, không phải số cân. User tự quyết giữ hay revert.
- **Luật mới (user, sau Level 40):** BuffRV (ads) phải cao hơn rõ rệt Buff thường cùng phase, khoảng 1,5–2 lần Buff thường lớn nhất. Level 40 P3 đang vi phạm (BuffRV N6 / N21 4k so với Buff 3–4k). User tạm chấp nhận, áp luật từ các level sau.
- Tiếp theo: Level 45 → 80 (55, 60, 65, 70, 80 đã bị GD sửa map trong `95b338df` → Dump lại, không tin số Summary cũ).
