# PhaseDoorPortal — hướng dẫn nối node Shader Graph

Design: `2026-10-28-phase-door-portal-design.md`. Code `DoorEntity` đã có sẵn (`portalRenderer`, `_Reveal`).

## 0. Tạo graph
- `Assets/_Game/Shaders` → Create > Shader Graph > URP > **Sprite Unlit Shader Graph** → tên `PhaseDoorPortal`.
- Graph Settings: Target Universal, Material **Sprite Unlit**, Blend Mode **Alpha** (thử Additive sau nếu muốn rực hơn).

## 1. Blackboard (Properties) — Reference phải đúng chữ

| Tên | Reference | Kiểu | Mặc định |
|---|---|---|---|
| MainTex | `_MainTex` | Texture2D | trắng (SpriteRenderer cần, không dùng) |
| CoreColor | `_CoreColor` | Color **HDR** | vàng/xanh sáng, Intensity ~2 |
| EdgeColor | `_EdgeColor` | Color **HDR** | màu theme đậm, Intensity ~0.5 |
| PortalCenter | `_PortalCenter` | Vector2 | (0.5, 0.5) |
| SwirlSpeed | `_SwirlSpeed` | Float | 0.3 |
| TwirlStrength | `_TwirlStrength` | Float | 6 |
| NoiseScale | `_NoiseScale` | Float | 6 |
| NoiseTiling | `_NoiseTiling` | Vector2 | (3, 1) |
| NoiseIntensity | `_NoiseIntensity` | Float | 0.8 |
| CoreSize | `_CoreSize` | Float | 0.12 |
| CoreSoftness | `_CoreSoftness` | Float | 0.35 |
| Reveal | `_Reveal` | Float **Slider 0..1** | 1 (để xem trong Editor; code tự đặt 0 khi cửa đóng) |
| ArchWidth | `_ArchWidth` | Float | 0.8 |
| ArchBottom | `_ArchBottom` | Float | 0.02 |
| ArchSpring | `_ArchSpring` | Float | 0.55 |
| ArchRadius | `_ArchRadius` | Float | 0.4 |
| Skew | `_Skew` | Float | 0 |
| EdgeSoftness | `_EdgeSoftness` | Float | 0.08 |

## 2. Nhánh A — Xoáy năng lượng (Noise)
1. **UV** (UV0).
2. **Twirl**: UV ← UV · Center ← `PortalCenter` · Strength ← `TwirlStrength` · Offset để (0,0).
3. **Polar Coordinates**: UV ← Twirl.Out · Center ← `PortalCenter` · Radial Scale 1 · Length Scale 1.
4. **Time** → Time × `SwirlSpeed` (**Multiply**) = `t`.
5. **Vector2**: X ← `t` × −1 (Negate) · Y ← `t` × 0.2 (Multiply) → làm Offset.
6. **Tiling And Offset**: UV ← Polar.Out · Tiling ← `NoiseTiling` · Offset ← Vector2 bước 5.
7. **Gradient Noise**: UV ← TilingOffset.Out · Scale ← `NoiseScale` → `noise` (0..1).
   - (Tuỳ chọn đẹp hơn) lặp 6–7 với Tiling khác + tốc độ khác rồi **Multiply** 2 noise với nhau.

## 3. Nhánh B — Lõi sáng
8. **Distance**: A ← UV · B ← `PortalCenter` → `dist`.
9. **Add**: `CoreSize` + `CoreSoftness` → `coreEdge`.
10. **Smoothstep**: Edge1 ← `CoreSize` · Edge2 ← `coreEdge` · In ← `dist` → **One Minus** → `core` (1 ở giữa, 0 ra ngoài).

## 4. Màu
11. **Multiply**: `noise` × `NoiseIntensity`.
12. **Add**: bước 11 + `core` → **Saturate** → `mixT`.
13. **Lerp**: A ← `EdgeColor` · B ← `CoreColor` · T ← `mixT` → `color`.
14. **Multiply**: `color` × (bước 11 + `core`) → **Base Color** (tăng sáng chỗ noise dày + lõi).

## 5. Nhánh C — Dáng lòng cửa (Custom Function)
15. **Custom Function** — Type **String**, Name `ArchMask`.
   - Inputs (Float trừ UV): `UV` (Vector2), `ArchWidth`, `ArchBottom`, `ArchSpring`, `ArchRadius`, `Skew`, `Softness`.
   - Output: `Out` (Float).
   - Body:
```hlsl
float2 p = UV;
p.y -= Skew * (p.x - 0.5);
float halfW = max(ArchWidth * 0.5, 1e-4);
float dx = (p.x - 0.5) / halfW;
float dy = max(p.y - ArchSpring, 0) / max(ArchRadius, 1e-4);
float e = length(float2(dx, dy));
float side = 1 - smoothstep(1 - Softness, 1, e);
float bottom = smoothstep(ArchBottom, ArchBottom + Softness * 0.5, p.y);
Out = side * bottom;
```
   - Nối: UV ← UV node · các input ← property cùng tên · Softness ← `EdgeSoftness` → `arch`.

## 6. Hiện dần (Reveal) + Alpha
16. **Smoothstep**: Edge1 ← `Reveal` (×1.0) · Edge2 ← `Reveal` − 0.15 (**Subtract**) · In ← `dist` → `grow`
    (Reveal 0 = không thấy gì, tăng dần thì portal loang từ tâm ra; Edge1 > Edge2 nên tự đảo chiều).
    - Nếu thấy chưa phủ hết góc vòm ở Reveal 1: nhân `Reveal` với 1.2 trước khi đưa vào.
17. **Multiply**: `arch` × `grow` → **Alpha**.

## 7. Dùng trên prefab (3 prefab Door_PhaseExit_Theme1..3)
- Material: Create > Material từ graph → `PhaseDoorPortal_Theme1/2/3`, chỉnh màu theme.
- Child mới `Portal` dưới root prefab: **SpriteRenderer**, Sprite = hình vuông trắng (Create > 2D > Sprites > Square), Material = theme.
- Kéo `Portal` scale/position sao cho **to hơn lòng cửa một chút** (khung đá che mép). Chỉnh `ArchWidth/Spring/Radius/Skew` trên material cho đúng dáng vòm.
- Root `DoorEntity`: thêm `Portal` vào **Effect Floor Renderers** (để order = cửa − 1) và gán **Portal Renderer**.
- Test: mở cửa phase → portal loang ra trong ~0.6s (`portalRevealDuration`) cùng anim `cua_mo`.
