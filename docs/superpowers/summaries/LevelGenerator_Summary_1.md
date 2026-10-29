# Level Generator — Summary 1 (2026-10-29, giai đoạn 1 đã code xong, chờ chơi thử)

Phiên sau đọc file này trước. Spec: `docs/superpowers/specs/2026-10-28-level-generator-design.md`. Plan: `docs/superpowers/plans/2026-10-28-level-generator-stage1.md`. Ledger (mọi ruling): `.superpowers/sdd/2026-10-28-level-generator-stage1/progress.md` (git-ignored).

## 1. Đã làm

- **Chưa commit gì.** User tự commit.
- Code: `Assets/_Game/Scripts/ToolEditor/Editor/LevelGenerator/` (11 file). Test: `ToolEditor/Editor/Tests/LevelGenerator/` (9 file, 50 test). Config: `Assets/_Game/Data/Configs/LevelGenerator/LevelGeneratorConfig.asset`.
- Test: LevelGenerator 50/50, toàn bộ EditMode **461/461** (sau khi sửa theo review).
- Menu: `HeroTower/Level Generator`.

| File | Vai trò |
|---|---|
| `GenModel.cs` | Enum + GenRequest / GenNode / GenMap |
| `LevelGeneratorConfigSO.cs` | Bảng núm độ khó + khoảng điểm, SO entity theo theme (nút FillDefaults) |
| `GenGraphBuilder.cs` | Sinh sơ đồ trên lưới chéo (x+y chẵn, bước chéo / ngang), không trùng ô, không cắt cạnh |
| `GenMechanics.cs` | Đích, teleport, cửa + lever, sương + lever, Range / Bomber / trap / RewardRoom / Buff / enemy |
| `GenAssetFactory.cs` | Dựng LevelConfigSO + MapGraphSO trong bộ nhớ → `BalanceLevelReader.BuildPhase` |
| `GenScorer.cs` | Mô phỏng Sensible / Greedy / Random, điểm 0–100 giống dashboard |
| `GenRoles.cs` | Vai trò: Wall > Bait > Blocker > Gate > Deep |
| `GenNumbers.cs` | **Lượt mẫu**: đi từ Start, gán số enemy = f × Power lúc đánh → bậc thang tự nhiên; Refine chỉnh tường theo mô phỏng |
| `LevelGenerator.cs` | Luồng sinh + vòng chỉnh núm |
| `GenSaver.cs` | Lưu 3 file + prefab demo; trùng file thì chặn cả 3 |
| `LevelGeneratorWindow.cs` | Cửa sổ: form, xem trước sơ đồ + bảng node, nút Lưu |

## 2. Thay đổi so với plan (ruling quan trọng)

1. **Xếp số bằng "lượt mẫu"** thay cho công thức theo vai trò. Công thức cũ cho số phẳng: bấm bừa thắng 99–100%, điểm ≤ 25 ở mọi mức.
2. **Power tới chỉ lấy từ lượt người chơi khôn** (Sensible), không lấy Random.
3. **Khoảng điểm hiệu chỉnh lại:** Dễ 20–40, Thường 40–49, Khó 49–54, Rất khó 54–65. Bản nháp 65–80 không đạt được: khi baseline thắng 100% thì điểm tối đa của công thức là 65.
4. **Range trừ sát thương** trong lượt mẫu. **Mồi luôn 50–90% Power vào.**

## 3. Hiệu chỉnh (seed 1, 8 biến thể mỗi ô, số biến thể ĐẠT)

| Số node | Dễ | Thường | Khó | Rất khó |
|---|---|---|---|---|
| 12 | 8 | 7 | 6 | **0** |
| 18 | 8 | 8 | 8 | 7 |
| 26 | 8 | 8 | 8 | 8 |

- Mỗi biến thể khoảng 0,65 giây.
- Map 12 node không đạt mức Rất khó: map nhỏ quá ít bậc nên bấm bừa vẫn có cơ thắng.

## 4. Việc còn mở

1. **User chơi thử:**
   - mở cửa sổ, sinh Level 81 (18 node, Thường), Lưu;
   - tự thêm vào LevelDatabase rồi chơi;
   - bấm Validate Config trên `Level_81.asset`;
   - xem cảm giác Dễ / Khó đã đúng chưa, rồi chỉnh bảng núm và khoảng điểm trong config.
2. Review cuối (opus): 0 Critical; đã sửa 3 lỗi (tường giữa map bỏ sót node, 2 vùng sương khoá chéo, Start Power 1). Minor để lại: lưu không nguyên tử, `mapType` luôn Map1, prefab vào Default Local Group (map thật ở Map_Theme1/2/3), đích không kiểm lại sau teleport, lỗi config làm dừng cả Generate, form không lưu khi reload, sortingOrder đường / sương cần kiểm khi chơi thử.
3. Giai đoạn 2 (độ khó tự động theo nhịp khối 5) và giai đoạn 3 (3 phase): spec §12.
4. Script tạm: `.superpowers/sdd/2026-10-28-level-generator-stage1/ut.sh` (chạy test), `calib.sh` + `calib.cs` (đo hiệu chỉnh).
