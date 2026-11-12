// Portal trong lòng cửa thoát phase. Gắn lên SpriteRenderer (sprite vuông trắng) đặt SAU skeleton cửa.
// _Reveal do DoorEntity điều khiển qua MaterialPropertyBlock (0 = ẩn, 1 = hiện hết).
Shader "HeroTower/PhaseDoorPortal"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}

        [Header(Shape)]
        _ShapeZoom ("Shape Zoom (thu dáng trong quad)", Range(1, 3)) = 1
        _ArchWidth ("Arch Width", Range(0.1, 1)) = 0.8
        _BottomLeft ("Bottom Left (đáy mép trái)", Range(-1, 1)) = 0.05
        _BottomRight ("Bottom Right (đáy mép phải)", Range(-1, 1)) = -0.05
        _BottomSoftness ("Bottom Softness", Range(0.001, 0.1)) = 0.005
        _ArchSpring ("Arch Spring", Range(0, 1)) = 0.55
        _ArchRadius ("Arch Radius", Range(0.05, 1)) = 0.4
        _Skew ("Skew (isometric)", Range(-1, 1)) = -0.2
        _EdgeSoftness ("Edge Softness", Range(0.001, 0.3)) = 0.04
        _PortalCenter ("Portal Center (UV)", Vector) = (0.5, 0.45, 0, 0)

        [Header(Depth)]
        [HDR] _DeepColor ("Deep Color (center)", Color) = (0.01, 0.02, 0.08, 1)
        [HDR] _MidColor ("Mid Color (edge)", Color) = (0.0, 0.25, 0.8, 1)
        _DepthPower ("Depth Power", Range(0.2, 4)) = 1.6

        [Header(Swirl)]
        [HDR] _SwirlColor ("Swirl Color", Color) = (0.45, 1.05, 1.5, 1)
        _SwirlSpeed ("Swirl Speed", Range(-2, 2)) = 0.12
        _SwirlTwist ("Swirl Twist", Range(0, 3)) = 0.6
        _NoiseScale ("Noise Scale", Range(0.5, 10)) = 3
        _SwirlIntensity ("Swirl Intensity", Range(0, 3)) = 1

        [Header(Rim)]
        [HDR] _RimColor ("Rim Color", Color) = (0.4, 1.3, 2.6, 1)
        _RimWidth ("Rim Width", Range(0.01, 0.5)) = 0.12
        _RimIntensity ("Rim Intensity (0 = tắt viền, đốm sáng vẫn giữ)", Range(0, 3)) = 1

        [Header(Sparkle)]
        [IntRange] _SparkleCount ("Sparkle Count", Range(1, 32)) = 12
        _SparkleSpeed ("Sparkle Speed", Range(0, 3)) = 0.6
        _SparkleIntensity ("Sparkle Intensity", Range(0, 5)) = 1.5

        [Header(Reveal)]
        _Reveal ("Reveal", Range(0, 1)) = 1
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
            "CanUseSpriteAtlas" = "True"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "PhaseDoorPortal.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _ShapeZoom;
                float _ArchWidth;
                float _BottomLeft;
                float _BottomRight;
                float _BottomSoftness;
                float _ArchSpring;
                float _ArchRadius;
                float _Skew;
                float _EdgeSoftness;
                float4 _PortalCenter;
                float4 _DeepColor;
                float4 _MidColor;
                float _DepthPower;
                float4 _SwirlColor;
                float _SwirlSpeed;
                float _SwirlTwist;
                float _NoiseScale;
                float _SwirlIntensity;
                float4 _RimColor;
                float _RimWidth;
                float _RimIntensity;
                float _SparkleCount;
                float _SparkleSpeed;
                float _SparkleIntensity;
                float _Reveal;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 color;
                float alpha;
                // Zoom > 1 thu nhỏ dáng vòm vào giữa quad → chừa lề cho Skew / đáy, không bị mép quad cắt thẳng.
                float2 shapeUV = (input.uv - 0.5) * _ShapeZoom + 0.5;
                PhaseDoorPortal(
                    shapeUV, _Time.y,
                    _ArchWidth, _BottomLeft, _BottomRight, _ArchSpring, _ArchRadius, _Skew,
                    _EdgeSoftness, _BottomSoftness,
                    _PortalCenter.xy,
                    _DeepColor.rgb, _MidColor.rgb, _DepthPower,
                    _SwirlColor.rgb, _SwirlSpeed, _SwirlTwist, _NoiseScale, _SwirlIntensity,
                    _RimColor.rgb, _RimWidth, _RimIntensity,
                    _SparkleCount, _SparkleSpeed, _SparkleIntensity,
                    _Reveal,
                    color, alpha);

                // Màu SpriteRenderer (tint + alpha) vẫn có tác dụng.
                return half4(color * input.color.rgb, alpha * input.color.a);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
