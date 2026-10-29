# Phase Door Portal — Design (short)

Ngày: 2026-10-28 · Branch `relic-system` · Kích thước: thay đổi nhỏ.

## Mục đích
Cửa thoát phase (`Door_PhaseExit_Theme1..3`) mở ra thì phía sau là khoảng trống → nhìn xấu. Thêm portal năng lượng trong lòng cửa, hợp theme, báo hiệu "đi vào để sang phase mới".

## Phạm vi
- Chỉ 3 prefab `Door_PhaseExit_Theme1..3`. Cửa lever thường không đổi.
- Non-goal: không sửa Spine/skin; không particle (có thể thêm sau làm lớp phụ).
- Anti-goal: portal tràn ra ngoài khung đá; portal vẽ đè lên cánh/khung; nặng trên máy yếu (Galaxy A22).

## Approaches
- **A (chọn):** Shader Graph trên 1 SpriteRenderer/quad đặt sau skeleton cửa. 1 draw call, chỉnh trong Inspector, user thích Shader Graph.
- B: Particle + SpriteMask — khó lấp kín lòng cửa, overdraw trên mobile → để làm lớp phụ sau.
- C: Spine slot + clipping — phải sửa 3 skin + material override slot → phức tạp nhất.

## Look
Xoáy năng lượng + lõi sáng toả ra + mép tối dần vào khung. Màu theo theme (đề xuất, chỉnh trên material):
- Theme1 (Goblin): xanh lá ngả vàng · Theme2 (Demon): đỏ cam, lõi vàng · Theme3 (Skeleton): xanh lam/tím lạnh.

## Cách khít khung (quyết định của mình)
- Portal vẽ **sau** skeleton cửa (order = order cửa − 1) và **to hơn lòng cửa một chút** → khung đá che mép; cánh cửa che portal khi đóng, lộ dần theo anim `cua_mo`.
- Dáng cắt **procedural trong shader** (hình chữ nhật + vòm elip, có độ nghiêng isometric, mép mềm) — không cần vẽ texture mask; chỉnh tham số trong material để khớp lòng cửa (3 skin cùng 1 skeleton → nhiều khả năng cùng dáng).
- Sorting: gắn renderer portal vào list `effectFloorRenderers` có sẵn của `BaseEntity` → tự nhận `minRendererOrder − 1` mỗi khi cửa đổi sorting. Không cần code sorting mới.

## Shader (Shader Graph, URP Sprite Unlit, Additive hoặc Alpha)
Tham số: `_CoreColor`, `_EdgeColor` (HDR), `_NoiseTex` (mặc định dùng lại `Shaders/EnergyWave2.png` nếu hợp), `_SwirlSpeed`, `_TwirlStrength`, `_CoreSize`, `_Reveal` (0..1), dáng: `_ArchWidth`, `_ArchHeight`, `_ArchRadius`, `_Skew`, `_EdgeSoftness`.
Tính: UV → Twirl + Polar Coordinates cuộn theo thời gian → sample noise → pha `_EdgeColor`→`_CoreColor` theo khoảng cách tâm → nhân mask dáng → nhân `_Reveal`.

## Code (nhỏ)
- `DoorEntity`: field tuỳ chọn `[SerializeField] Renderer portalRenderer` + `portalRevealDuration`. `PlayClosedVisual()` đặt `_Reveal = 0`; `PlayOpenVisualAsync` tween `_Reveal` 0→1 song song anim mở (MaterialPropertyBlock, không tạo material instance). Null → không làm gì (cửa thường).
- Pool: `Initialize` đã gọi `PlayClosedVisual` → portal reset khi lấy lại từ pool.

## File dự kiến
- Mới: `Assets/_Game/Shaders/PhaseDoorPortal.shadergraph` (mình tạo khung graph; nếu file graph sinh tay khó ổn định thì làm bằng `.shader` HLSL URP tương đương — báo bạn trước).
- Mới: 3 material `PhaseDoorPortal_Theme1..3.mat`.
- Sửa: `Gameplay/Entity/DoorEntity.cs`.
- Prefab (bạn làm hoặc mình làm qua Unity MCP): thêm child `Portal` (SpriteRenderer, sprite vuông trắng) vào 3 prefab, gán material, thêm vào `effectFloorRenderers`, gán `portalRenderer`, chỉnh dáng cho khít.

## Còn để builder / chỉnh khi test
Giá trị dáng/màu cụ thể, blend mode (Additive vs Alpha) chọn khi xem trên nền map thật.
