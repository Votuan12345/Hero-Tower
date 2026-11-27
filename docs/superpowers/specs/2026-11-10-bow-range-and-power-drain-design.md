# Cung bắn xa + Trừ dần power theo đòn — Spec ngắn

Ngày 2026-11-10, nhánh `relic-system`. Hai phần độc lập, làm **A trước, B sau** (mỗi phần duyệt → plan → code riêng).

---

## A. Cung bắn xa

> **Đã đổi khi code (2026-11-11):** thiết kế cuối khác mục này (đo chim bay + giới hạn góc ngắm, không giới hạn node kề, bắn xong đứng yên + `BowStandContext` chọn đường ngắn hơn). Xem `summaries/FeatureChat_Summary_1.md` §1.2.

### Mục đích
Khi cầm cung và **chắc thắng**, player đứng xa bắn để người chơi thấy tên bay. Thua thì vẫn đứng sát để quái chém hợp lý. Không bao giờ bắn qua 2 node (tránh bắn xuyên rào).

### Hiện trạng
- `PlayerMovementController.BuildMovementWorldPath` → `ApplyDestinationStopOffset`: dừng trước node đích `stopOffset + bowStopOffsetBonus` (1.5, `PlayerController`), chỉ cắt trên **đoạn world path cuối**; đoạn cuối ngắn hơn → dừng ở waypoint trước. Không phân biệt thắng/thua.
- `PushFinalPointAwayFromDestinationCenter` đẩy điểm dừng theo **trục X** → dễ ra ngoài map nếu tăng khoảng cách.
- Kết quả trận **đoán được trước khi đi**: `InteractionResolver.Resolve(node, CurrentPower, relics)` là hàm thuần, đã dùng cho projected power (`CalculateProjectedPower`). Range enemy bắn player chỉ xử lý sau khi tới nơi (IdleState) → không đổi power trước lúc resolve.

### Hướng phụ thuộc
```
PlayerMovementController ──► PlayerController.PredictsBowRangedWin(node) ──► PlayerInteractionHandler ──► InteractionResolver (thuần)
PlayerMovementController ──► BowStandPointPlanner (C# thuần, mới)
```
Không đụng UI.

### Thiết kế
- `PlayerController`: field mới `[SerializeField] float bowShootDistance = 4f` thay `bowStopOffsetBonus` (nghĩa khác: khoảng cách tuyệt đối tới quái, không phải cộng thêm). User chỉnh khi test.
- Điều kiện **bắn xa** = cầm Bow **và** node đích có combat entity **và** resolve dự đoán = `CombatWin`.
- `BowStandPointPlanner` (thuần, có test): input = world path, vị trí node trước đích, vị trí quái, `bowShootDistance` → điểm dừng:
  1. Player đang đứng ở node kề và khoảng cách thẳng tới quái ≤ `bowShootDistance` → **đứng yên bắn** (không di chuyển, chỉ quay mặt).
  2. Ngược lại: đi theo path, dừng ở điểm đầu tiên trên **cạnh cuối** (node kề → node đích) có khoảng cách thẳng tới quái ≤ `bowShootDistance`. Cạnh cuối ngắn hơn → dừng tại node kề.
  3. Không bao giờ dừng trước node kề (không bắn qua 2 node).
- Bắn xa thì **bỏ** `PushFinalPointAwayFromDestinationCenter` (điểm luôn nằm trên đường).
- Không bắn xa (thua / không cung / không combat) → giữ nguyên logic cũ, **chỉ dùng `stopOffset` của entity** (bỏ phần cộng cung khi thua).

### Giữ nguyên hành vi
Kiếm/tay không, item, cửa, princess, Divine Sword / Last Resort, Range enemy, tutorial — không đổi.

### Khác biệt có chủ đích
- Cầm cung mà **thua**: đứng gần hơn trước (mất 1.5 cộng thêm).
- Cầm cung **thắng** mà quái ở node kề trong tầm: không bước tới nữa.

### Rủi ro cần kiểm
- Tên bay xa hơn: thời gian bay đang lấy từ `ArrowProjectile.GetFlightDuration`, có chỗ chặn `Math.Min(0.5f, …)` trong `PlayerSpineAnimator` → kiểm hit/VFX/bẫy nổ vẫn khớp ở 4 đơn vị.
- Fallback an toàn: nếu tới nơi resolve ra `CombatLose` mà player đang đứng xa (không lường trước), AttackState bước tới điểm cận chiến trước khi quái đánh.

### Kiểm tra
- EditMode: `BowStandPointPlannerTests` (đứng yên khi trong tầm; dừng trên cạnh cuối; cạnh ngắn → dừng ở node kề; không vượt qua node kề).
- Play: quái kề trong tầm → đứng yên bắn; quái xa 2–3 node → đi tới cạnh cuối rồi bắn; thua cầm cung → đứng sát, quái chém; boss cầm cung; map hẹp/sát mép không ra ngoài map; có rào ở cạnh trước đó.

---

## B. Trừ dần power theo từng đòn

### Mục đích
Mỗi đòn trúng làm **số power hiển thị** giảm dần; đòn kết liễu tween phần còn lại về 0 rồi mới chết. Áp dụng player đánh quái (gồm boss) và quái đánh player (đa số 1 đòn → về 0 luôn).

### Hiện trạng
- `PlayerAttackState.TriggerPlayerHitAsync`: biết tổng đòn (`_remainingPowerHitEvents`, từ `CountUpcomingAttackHitEvents`) và đòn kết liễu; số power trên quái đứng yên tới khi `HandleEnemyFallenAsync` ẩn số.
- `PlayMergedEnemyHitsAsync`: chiều quái đánh, biết `i / hits.Count` và đòn cuối.
- Node ≥ 2 quái: số gộp do `MapNode.ApplyPowerDisplay` hiện trên `nodeDisplay` (tổng `Power`).

### Thiết kế
- **Chỉ đổi số hiển thị**, không đổi `_power` / `CurrentPower` thật (relic, kill reward, power orb, lose flow giữ nguyên).
- `PowerDrainSchedule` (thuần, có test): `RemainingFraction(hitIndex, totalHits, comboShare)` — các đòn combo ăn tổng `comboShare` (mặc định 0.55) chia đều; đòn cuối → 0; 1 đòn → 0 luôn.
- `PowerDisplay` (view): `PlayDrain(int fromValue, int toValue, bool isFinal)` — đếm lùi + nháy đỏ + punch nhỏ; đòn cuối punch mạnh hơn. Thông số tween trên component.
- `EnemyEntity.PlayPowerDrain(fraction, isFinal)` / node nhiều quái: `MapNode.PlayPowerDrain(fraction, isFinal)` trên `nodeDisplay`.
- Player (chiều thua): `PlayerController.PlayPowerDrain(fraction, isFinal)` trên số power của player.
- `comboShare` đặt ở feel database (`PlayerAttackFeelDatabase` / `EnemyAttackFeelDatabase`) — Config.
- Gọi từ `PlayerAttackState` sau mỗi đòn gây sát thương (2 chỗ nêu trên).

### Giữ nguyên hành vi
Thời điểm chết, hit-stop, shake, knockback, power orb, `SetPower` cuối trận.

### Cần chú ý
- Quái đang hiển thị dạng penalty (`_showPowerAsPenalty`, "-N") → không drain (giữ như cũ). *(Xác nhận với user.)*
- Revive sau thua: số power player hiển thị phải về đúng giá trị revive (đang do `SetPower` lo, kiểm lại).

### Kiểm tra
- EditMode: `PowerDrainScheduleTests` (1 đòn, nhiều đòn, đòn cuối = 0, đơn điệu giảm).
- Play: kiếm combo, cung bắn liên tiếp + phát cuối, boss attackC, node 2 quái, quái 1 đòn và quái nhiều đòn đánh player, revive.

---

## Đụng phạm vi refactor (bước 4-b)
`PlayerController` (field cung, `PredictsBowRangedWin`, `PlayPowerDrain`), `PlayerMovementController` (điểm dừng), `PlayerInteractionHandler` (hàm dự đoán), `PlayerAttackState` (gọi drain). Trước khi code mỗi phần sẽ gửi danh sách hàm cho chat refactor.
