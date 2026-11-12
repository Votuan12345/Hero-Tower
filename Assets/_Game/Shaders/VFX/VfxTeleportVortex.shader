// Mặt nước xoáy trên bục teleport. Gắn lên 1 particle tĩnh (billboard, Local alignment); dáng elip do startSize3D X/Y.
// Màu chính lấy từ vertex color (startColor do TeleportGateEntity.ApplyPairVisual gán), các sắc khác suy ra từ hệ số.
Shader "HeroTower/VFX/Teleport Vortex"
{
    Properties
    {
        [Header(Water)]
        _CenterLight ("Center Light", Range(0, 1)) = 0.3
        _EdgeDeep ("Edge Deep", Range(0, 1.5)) = 0.75
        _Whiten ("Highlight Whiten", Range(0, 1)) = 0.75
        _BodyIntensity ("Body Swirl Intensity", Range(0, 1)) = 0.12

        [Header(Swirl)]
        _SwirlSpeed ("Swirl Speed (vòng/giây)", Range(-1, 1)) = 0.12
        _InnerBoost ("Inner Speed Boost", Range(0, 4)) = 1.5
        _SwirlTwist ("Swirl Twist", Range(0, 2)) = 0.6

        [Header(Streaks)]
        [IntRange] _Rings ("Rings", Range(2, 12)) = 6
        [IntRange] _Segments ("Segments (vòng trong)", Range(1, 6)) = 2
        _StreakDensity ("Streak Density", Range(0, 1)) = 0.75
        _StreakMinLen ("Streak Min Length", Range(0.05, 1)) = 0.3
        _StreakMaxLen ("Streak Max Length", Range(0.05, 1)) = 0.8
        _StreakWidth ("Streak Width", Range(0.05, 0.9)) = 0.35
        _StreakIntensity ("Streak Intensity", Range(0, 1)) = 0.9

        [Header(Rim)]
        _RimWidth ("Rim Line Width", Range(0.005, 0.2)) = 0.035
        _RimIntensity ("Rim Line Intensity", Range(0, 1)) = 0.9
        _RimGlow ("Rim Inner Glow", Range(0, 2)) = 0.6
        _EdgeSoftness ("Edge Softness", Range(0.005, 0.3)) = 0.03

        _Opacity ("Opacity", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
            "PreviewType" = "Plane"
        }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "VfxParticleCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half _CenterLight;
                half _EdgeDeep;
                half _Whiten;
                half _BodyIntensity;
                float _SwirlSpeed;
                float _InnerBoost;
                float _SwirlTwist;
                float _Rings;
                float _Segments;
                half _StreakDensity;
                half _StreakMinLen;
                half _StreakMaxLen;
                half _StreakWidth;
                half _StreakIntensity;
                half _RimWidth;
                half _RimIntensity;
                half _RimGlow;
                half _EdgeSoftness;
                half _Opacity;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 p : TEXCOORD0;
            };

            float Hash21(float2 v)
            {
                return frac(sin(dot(v, float2(127.1, 311.7))) * 43758.5453);
            }

            Varyings vert(VfxAttributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;
                o.p = v.uv0.xy * 2.0 - 1.0;
                return o;
            }

            // Vệt sáng hình dấu phẩy: chia mặt nước thành các vành (ring), mỗi vành chia đoạn theo góc;
            // mỗi đoạn ngẫu nhiên có/không vệt, độ dài và lệch tâm riêng. Vành trong quay nhanh hơn.
            half Streaks(float r, float turns, float t)
            {
                float rr = r * _Rings;
                float ring = floor(rr);
                float fr = frac(rr) - 0.5;

                float speed = _SwirlSpeed * (1.0 + _InnerBoost * (1.0 - ring / _Rings));
                float ang = turns - r * _SwirlTwist - t * speed + Hash21(float2(ring, 1.7));

                // Số đoạn là số nguyên để không lộ đường nối tại góc ±PI.
                float segs = floor(_Segments + ring);
                float x = ang * segs;
                float cell = floor(x);
                float f = frac(x);
                float cid = cell - segs * floor(cell / segs);

                float h1 = Hash21(float2(ring, cid));
                float h2 = Hash21(float2(cid, ring) + 3.1);
                float h3 = Hash21(float2(ring + 7.3, cid * 1.7));

                float len = lerp(_StreakMinLen, _StreakMaxLen, h1);
                float along = saturate(f / len);
                float exists = step(f, len) * step(h3, _StreakDensity);

                float halfW = 0.5 * _StreakWidth * sin(PI * pow(along, 0.6));
                float offset = (h2 - 0.5) * (1.0 - _StreakWidth);
                float d = abs(fr - offset);
                float aa = fwidth(rr) + 1e-4;
                return exists * (1.0 - smoothstep(halfW - aa, halfW + aa, d));
            }

            half4 frag(Varyings i) : SV_Target
            {
                float r = length(i.p);
                float turns = atan2(i.p.y, i.p.x) / TWO_PI;
                float t = _TimeParameters.x;
                half3 c = i.color.rgb;
                half3 light = lerp(c, 1.0, _Whiten);

                half3 col = lerp(lerp(c, 1.0, _CenterLight), c * _EdgeDeep, smoothstep(0.0, 0.95, r));

                half body = sin(TWO_PI * (2.0 * turns - r * _SwirlTwist * 2.0 - t * _SwirlSpeed)) * 0.5 + 0.5;
                col = lerp(col, light, body * _BodyIntensity * smoothstep(0.1, 0.6, r));

                half streak = Streaks(r, turns, t) * smoothstep(0.06, 0.2, r) * (1.0 - smoothstep(0.86, 0.93, r));
                col = lerp(col, light, streak * _StreakIntensity);

                col += c * smoothstep(0.7, 0.97, r) * _RimGlow;
                half rimLine = 1.0 - smoothstep(0.0, _RimWidth, abs(r - (1.0 - _EdgeSoftness - _RimWidth)));
                col = lerp(col, lerp(c, 1.0, 0.85), rimLine * _RimIntensity);

                half mask = 1.0 - smoothstep(1.0 - _EdgeSoftness, 1.0, r);
                return half4(col, saturate(mask * i.color.a * _Opacity));
            }
            ENDHLSL
        }
    }

    Fallback Off
}
