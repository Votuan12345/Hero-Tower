// Portal cửa thoát phase (Door_PhaseExit_Theme1..3).
// - PhaseDoorPortal(...)  : toàn bộ hiệu ứng (lòng sâu tối, xoáy năng lượng, viền sáng theo dáng vòm, đốm sáng hút vào).
//                           Dùng bởi PhaseDoorPortal.shader.
// - ArchMask_float/_half  : chỉ mask dáng vòm (cho Custom Function trong Shader Graph cũ).
//
// Dáng lòng cửa (UV 0..1 của sprite vuông):
//   ArchWidth  : bề rộng lòng cửa
//   BottomLeft / BottomRight : đáy lòng cửa tại mép trái / phải (UV.y) — đáy là đường thẳng nối 2 điểm,
//                              độc lập với Skew để khớp đúng ngưỡng cửa
//   ArchSpring : chỗ vòm bắt đầu cong   ArchRadius : chiều cao phần vòm
//   Skew       : nghiêng isometric (âm = dốc xuống bên phải)

#ifndef PHASE_DOOR_PORTAL_INCLUDED
#define PHASE_DOOR_PORTAL_INCLUDED

#define PDP_TAU 6.28318530718

float PDP_Hash21(float2 p)
{
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

float PDP_ValueNoise(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    float a = PDP_Hash21(i);
    float b = PDP_Hash21(i + float2(1.0, 0.0));
    float c = PDP_Hash21(i + float2(0.0, 1.0));
    float d = PDP_Hash21(i + float2(1.0, 1.0));
    float2 u = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
}

float PDP_Fbm(float2 p)
{
    float v = 0.0;
    float amp = 0.5;
    for (int k = 0; k < 3; k++)
    {
        v += amp * PDP_ValueNoise(p);
        p = p * 2.03 + 17.1;
        amp *= 0.5;
    }
    return v / 0.875; // chuẩn hoá về ~0..1
}

float2 PDP_Rotate(float2 v, float angle)
{
    float s = sin(angle);
    float c = cos(angle);
    return float2(c * v.x - s * v.y, s * v.x + c * v.y);
}

// e: 0 ở giữa lòng cửa → 1 ở mép khung (theo dáng vòm). bottom: mask đáy (đường thẳng BottomLeft → BottomRight).
void PDP_ArchDistance(float2 uv, float archWidth, float bottomLeft, float bottomRight, float archSpring, float archRadius,
                      float skew, float softness, float bottomSoftness,
                      out float2 p, out float e, out float bottom, out float bottomGap)
{
    p = uv;
    p.y -= skew * (uv.x - 0.5);

    float halfW = max(archWidth * 0.5, 1e-4);
    float dx = (p.x - 0.5) / halfW;
    float dy = max(p.y - archSpring, 0.0) / max(archRadius, 1e-4);
    e = length(float2(dx, dy));

    // Đáy tính trên UV gốc (không Skew): nội suy tuyến tính giữa mép trái và mép phải lòng cửa.
    float t = (uv.x - (0.5 - halfW)) / (2.0 * halfW);
    float bottomY = lerp(bottomLeft, bottomRight, t);
    float bs = max(bottomSoftness, 1e-4);
    bottom = smoothstep(bottomY - bs, bottomY, uv.y);
    bottomGap = uv.y - bottomY;
}

void PhaseDoorPortal(
    float2 uv, float time,
    float archWidth, float bottomLeft, float bottomRight, float archSpring, float archRadius, float skew,
    float edgeSoftness, float bottomSoftness,
    float2 center,
    float3 deepColor, float3 midColor, float depthPower,
    float3 swirlColor, float swirlSpeed, float swirlTwist, float noiseScale, float swirlIntensity,
    float3 rimColor, float rimWidth, float rimIntensity,
    float sparkleCount, float sparkleSpeed, float sparkleIntensity,
    float reveal,
    out float3 color, out float alpha)
{
    float2 p;
    float e;
    float bottom;
    float bottomGap;
    PDP_ArchDistance(uv, archWidth, bottomLeft, bottomRight, archSpring, archRadius, skew, edgeSoftness, bottomSoftness,
                     p, e, bottom, bottomGap);

    float soft = max(edgeSoftness, 1e-4);
    float inside = (1.0 - smoothstep(1.0 - soft, 1.0, e)) * bottom;

    // Hiện dần từ giữa ra mép theo dáng vòm.
    float grow = 1.0 - smoothstep(reveal * 1.15 - 0.15, reveal * 1.15, e);
    alpha = inside * grow;

    // Tối ưu: pixel ngoài lòng cửa (lề quad do Shape Zoom) hoặc chưa reveal → trả trong suốt, bỏ qua noise.
    color = 0.0;
    [branch] if (alpha <= 0.001)
        return;

    // Toạ độ quanh tâm portal, chuẩn hoá theo kích thước lòng cửa.
    float halfW = max(archWidth * 0.5, 1e-4);
    float halfH = max((archSpring + archRadius - (bottomLeft + bottomRight) * 0.5) * 0.5, 1e-4);
    float2 q = (p - center) / float2(halfW, halfH);
    float r = length(q);

    // Khoảng cách tới mép gần nhất (vòm/hai bên hoặc đáy) — để đáy cũng có viền + sáng dần như các mép khác.
    float edge = max(e, 1.0 - bottomGap / halfW);

    // Lòng sâu: tối ở giữa, sáng dần ra mép.
    float depth = pow(saturate(edge), depthPower);
    color = lerp(deepColor, midColor, depth);

    // Xoáy: xoay noise quanh tâm, gần tâm xoay mạnh hơn (không dùng polar → không có đường nối).
    float spin = time * swirlSpeed * PDP_TAU;
    float twist = swirlTwist / (r + 0.25);
    float n1 = PDP_Fbm(PDP_Rotate(q, spin + twist) * noiseScale);
    // Lớp phụ chỉ 1 tầng noise (mobile): góp 35% nên khác biệt khó thấy, tiết kiệm 2 lần noise / pixel.
    float n2 = PDP_ValueNoise(PDP_Rotate(q, spin * 0.6 + twist * 1.4 + 1.7) * noiseScale * 1.8);
    float wisps = smoothstep(0.45, 0.85, n1 * 0.65 + n2 * 0.35);
    color += swirlColor * wisps * swirlIntensity * (0.25 + 0.75 * depth);

    // Viền sáng chạy theo dáng vòm và đáy.
    float rim = smoothstep(1.0 - rimWidth, 1.0 - soft * 0.5, edge);
    color += rimColor * rim * rimIntensity;

    // Đốm sáng xoắn hút vào tâm (lưới log-polar; số cột nguyên → không đường nối).
    // Sparkle Intensity = 0 → bỏ qua cả khối (điều kiện theo material, mọi pixel cùng nhánh → không tốn).
    [branch] if (sparkleIntensity <= 0.0)
        return;

    float count = max(floor(sparkleCount), 1.0);
    float a01 = atan2(q.y, q.x) / PDP_TAU + 0.5;
    float2 sg = float2(a01 * count, log(max(r, 1e-3)) * count * 0.16 + time * sparkleSpeed);
    float2 sid = floor(sg);
    sid.x = fmod(sid.x + count, count);
    float2 sf = frac(sg) - 0.5;
    float h = PDP_Hash21(sid);
    float2 offset = (float2(PDP_Hash21(sid + 3.1), PDP_Hash21(sid + 7.7)) - 0.5) * 0.5;
    float star = smoothstep(0.22, 0.0, length(sf - offset)) * step(0.72, h);
    star *= 0.55 + 0.45 * sin(time * 4.0 + h * 40.0);
    color += rimColor * star * sparkleIntensity * saturate(r * 1.5);
}

// ─── Mask riêng cho Shader Graph (Custom Function, Type = File, Name = ArchMask) ───
void ArchMask_float(float2 UV, float ArchWidth, float ArchBottom, float ArchSpring, float ArchRadius,
                    float Skew, float Softness, out float Out)
{
    float2 p;
    float e;
    float bottom;
    float bottomGap;
    PDP_ArchDistance(UV, ArchWidth, ArchBottom, ArchBottom, ArchSpring, ArchRadius, Skew, Softness, Softness * 0.5,
                     p, e, bottom, bottomGap);
    Out = (1.0 - smoothstep(1.0 - max(Softness, 1e-4), 1.0, e)) * bottom;
}

void ArchMask_half(half2 UV, half ArchWidth, half ArchBottom, half ArchSpring, half ArchRadius,
                   half Skew, half Softness, out half Out)
{
    float result;
    ArchMask_float(UV, ArchWidth, ArchBottom, ArchSpring, ArchRadius, Skew, Softness, result);
    Out = (half)result;
}

#endif
