#ifndef ENERGY_RING_FILL_INCLUDED
#define ENERGY_RING_FILL_INCLUDED

// Custom Function cho Shader Graph (Type: File, Name: EnergyRingFill).
// Sprite elip vẽ khít khung → trong không gian UV 0..1 nó là hình tròn,
// nên góc tính ở UV local cho vạch fill chạy đều như vòng tròn nằm trên mặt đất (2.5D).
//
// UV         : UV0 của mesh (có thể là toạ độ trong atlas)
// UVRect     : xy = góc dưới-trái, zw = kích thước của sprite trong texture (C# set qua MaterialPropertyBlock)
// Fill       : 0..1
// StartAngle : độ, 90 = đỉnh elip (phía xa camera), 270 = đáy
// Clockwise  : 1 = theo chiều kim đồng hồ, 0 = ngược lại
void EnergyRingFill_float(float2 UV, float4 UVRect, float Fill, float StartAngle, float Clockwise, out float Mask)
{
    float2 local = (UV - UVRect.xy) / max(UVRect.zw, float2(1e-5, 1e-5));
    float2 p = local - 0.5;

    float angle = atan2(p.y, p.x);
    float t = (angle - radians(StartAngle)) / 6.28318530718;
    t = frac(Clockwise > 0.5 ? -t : t);

    Mask = Fill >= 0.9999 ? 1.0 : step(t, Fill) * step(0.0001, Fill);
}

void EnergyRingFill_half(half2 UV, half4 UVRect, half Fill, half StartAngle, half Clockwise, out half Mask)
{
    float mask;
    EnergyRingFill_float(UV, UVRect, Fill, StartAngle, Clockwise, mask);
    Mask = mask;
}

#endif
