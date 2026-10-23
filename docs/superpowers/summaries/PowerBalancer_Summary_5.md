# Level Power Balancer — Summary 5 (2026-10-16 → 10-19)

Nối tiếp `PowerBalancer_Summary_4.md` (đọc file đó trước). Nhánh `relic-system`. **Chưa commit** — user tự commit.

## 1. Thay đổi trong đợt này

| # | Việc | File chính |
|---|---|---|
| 1 | **Seed riêng từng phase**: mỗi lượt rút 1 số từ seed chung, phase dùng `PhaseSeed(runSeed, index)` → sửa phase trước không làm lệch random phase sau | `BalanceRunSimulator.cs` |
| 2 | **Teleport như runtime**: cổng chặn đường, tới cổng → cổng cùng Pair Id, dùng 2 chiều; `StaticReachable` đi theo; reader đọc `TeleportPairId`, cảnh báo cặp lẻ | `BalancePhaseState.cs`, `BalanceLevelReader.cs` |
| 3 | **Node ảo**: spawn / node graph không có trên Map Controller bị bỏ qua như `LevelLoader`; cảnh báo nay ghi rõ tên node (vd Level_30: Node_24–34) | `BalanceLevelReader.cs` |
| 4 | **Làm đẹp số bội 10**: số ≥ 10 giữ 2 chữ số có nghĩa và chia hết cho `prettifyMultiple` (10); < 10 giữ nguyên; RV tròn xuống | `BalanceSuggester.PrettyValue` |
| 5 | **Target Power**: spec `specs/2026-10-19-power-balancer-target-power-design.md`, plan `plans/2026-10-19-power-balancer-target-power.md` | `BalanceTargetPower.cs` (mới), window, Export, config |

Quét 236 LevelConfig sau Teleport: mọi level trong `Configs/Levels` tới được hết node; phần sót chỉ ở `Prefabs/Dung GD/…` và `Old_Levels/…`.

## 2. Target Power — GD chốt

- 2 chế độ: **Cả level** (chia theo % map, phase sau bù lệch, chấm 1 Đạt/Chưa) và **Từng phase**.
- Tổng map = Enemy + Boss + Buff không RV + Ambush trên mọi node (Lock và node không tới vẫn tính). DeBuff / Multiplier / RV không tính nhưng vẫn mô phỏng.
- Thuật toán: cân lần lượt phase; chỉnh hệ số Buff trước, chạm biên mới lệch enemy ±`targetEnemyRatioBand`; nhận vòng khi qua được phase đang cân; node không tới nhân theo Power vào phase.

## 3. Kết quả trên level thật (config mặc định, 500 lượt)

| Level | Chế độ | Kết quả |
|---|---|---|
| Level_45 (GD chỉnh) | Cả level 500,000 | **Đạt** 502,127 (+0.4%) — phase 3 bù cho phase 1–2 |
| Level_45 | Từng phase 100 / 1,000 / 10,000 | P1 Đạt; P2 +14.6%; P3 +130% |
| Level_5 (tool cũ, phình) | Từng phase 100 / 1,000 / 10,000 | Không đạt: tối thiểu 339 / 60,462 / 551,102 |
| Level_5 | Cả level 500,000 | P1, P2 Đạt; P3 +126% → cả level +102% |

**Giới hạn quan trọng:** enemy phải ≥ (tỉ lệ − band) × Power lúc tới và mỗi enemy hạ được cộng vào Power → map nhiều enemy có tổng tối thiểu tăng theo cấp số nhân. Nới band 0.5 / buffScaleMax 20 vẫn không kéo Level_5 P2 xuống dưới ~39,000 (P_in 349, ~20 node). Target nhỏ cho map nhiều node cần GD chấp nhận enemy rất nhẹ so với Power hoặc đổi luật.

**Sau khi GD chốt (2026-10-19): nới mặc định** `targetEnemyRatioBand` 0.15 → **0.75**, `targetIterations` 12 → **20** (enemy được xuống ~5% Power lúc tới, chấp nhận dễ hơn). Đo lại, Từng phase 100 / 1,000 / 10,000:

| Level | Kết quả | Thắng |
|---|---|---|
| Level_45 | 91 / 922 / 10,733 — **Đạt cả 3** | 100% |
| Level_5 | 88 (−12%) / 1,422 (+42%) / 9,733 (Đạt) | 100% |

Bảng phía trên là số đo **trước** khi nới band và trước các bản sửa sau review.

## 4. Kiểm thử

EditMode PowerBalancer 172 test (gồm 24 test Target Power), toàn bộ project **359/359**. Review cuối (opus): 3 Important đã sửa (trả bản không thắng → giữ bản gốc + Chưa; Buff kẹt ở 0; Suggest RV làm mất khối Target khi Export), 5 Minor để sau. Ledger: `.superpowers/sdd/2026-10-19-power-balancer-target-power/progress.md`. Giao diện window chưa được user xem.
