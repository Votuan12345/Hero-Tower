#ifndef HERO_VFX_PARTICLE_COMMON_INCLUDED
#define HERO_VFX_PARTICLE_COMMON_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

struct VfxAttributes
{
    float4 positionOS : POSITION;
    half4 color : COLOR;
    float4 uv0 : TEXCOORD0;
    float4 uv1 : TEXCOORD1;
};

// Shader Graph pan (uv + speed / tiling * t) rồi áp _ST khi sample, tương đương uv * ST + speed * t.
// Cộng thời gian ở fragment: nội suy UV đã cộng thời gian lớn từ vertex làm mất độ chính xác.
float2 VfxScroll(float2 speed)
{
    return speed * _TimeParameters.x;
}

float2 VfxTransform(float2 uv, float4 st)
{
    return uv * st.xy + st.zw;
}

// Chép từ node Hue (Normalized) của Shader Graph.
float3 VfxHueNormalized(float3 c, float offset)
{
    float4 K = float4(0.0, -1.0 / 3.0, 2.0 / 3.0, -1.0);
    float4 P = lerp(float4(c.bg, K.wz), float4(c.gb, K.xy), step(c.b, c.g));
    float4 Q = lerp(float4(P.xyw, c.r), float4(c.r, P.yzx), step(P.x, c.r));
    float D = Q.x - min(Q.w, Q.y);
    float E = 1e-10;
    float3 hsv = float3(abs(Q.z + (Q.w - Q.y) / (6.0 * D + E)), D / (Q.x + E), Q.x);
    float hue = hsv.x + offset;
    hsv.x = (hue < 0) ? hue + 1 : (hue > 1) ? hue - 1 : hue;
    float4 K2 = float4(1.0, 2.0 / 3.0, 1.0 / 3.0, 3.0);
    float3 P2 = abs(frac(hsv.xxx + K2.xyz) * 6.0 - K2.www);
    return hsv.z * lerp(K2.xxx, saturate(P2 - K2.xxx), hsv.y);
}

float3 VfxSaturation(float3 c, float s)
{
    float luma = dot(c, float3(0.2126729, 0.7151522, 0.0721750));
    return luma.xxx + s.xxx * (c - luma.xxx);
}

#endif
