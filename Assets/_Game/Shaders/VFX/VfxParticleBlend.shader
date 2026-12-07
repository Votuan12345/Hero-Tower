Shader "HeroTower/VFX/Particle Blend"
{
    Properties
    {
        _MainTex ("MainTex", 2D) = "white" {}
        _SpeedMainTexUVNoiseZW ("Speed MainTex U/V + Noise Z/W", Vector) = (0, 0, 0, 0)
        _Emission ("Emission", Float) = 1
        _Opacity ("Opacity", Float) = 1

        [Toggle(_NOISE_ON)] _UseNoise ("Use Noise", Float) = 0
        _Noise ("Noise", 2D) = "white" {}

        [Toggle(_FLOW_ON)] _UseFlow ("Use Flow", Float) = 0
        _Flow ("Flow", 2D) = "white" {}
        _DistortionSpeedXYPowerZ ("Distortion Speed XY Power Z", Vector) = (0, 0, 0, 0)

        [Toggle(_CENTERGLOW_ON)] _Usecenterglow ("Use center glow?", Float) = 0
        _Mask ("Mask", 2D) = "white" {}

        // Black-background textures without alpha: alpha = max(rgb), output premultiplied; use Blend One OneMinusSrcAlpha.
        [Toggle(_LUMAALPHA_ON)] _UseLumaAlpha ("Alpha From Brightness (premultiplied)", Float) = 0

        [Header(Render State)]
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src Blend", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst Blend", Float) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlendAlpha ("Src Blend Alpha", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlendAlpha ("Dst Blend Alpha", Float) = 0
        [Enum(Off, 0, On, 1)] _ZWrite ("ZWrite", Float) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("ZTest", Float) = 4
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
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

            Blend [_SrcBlend] [_DstBlend], [_SrcBlendAlpha] [_DstBlendAlpha]
            ZWrite [_ZWrite]
            ZTest [_ZTest]
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _NOISE_ON
            #pragma shader_feature_local _FLOW_ON
            #pragma shader_feature_local _CENTERGLOW_ON
            #pragma shader_feature_local _LUMAALPHA_ON

            #include "VfxParticleCommon.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_Noise);   SAMPLER(sampler_Noise);
            TEXTURE2D(_Flow);    SAMPLER(sampler_Flow);
            TEXTURE2D(_Mask);    SAMPLER(sampler_Mask);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _Noise_ST;
                float4 _Flow_ST;
                float4 _Mask_ST;
                float4 _SpeedMainTexUVNoiseZW;
                float4 _DistortionSpeedXYPowerZ;
                half _Emission;
                half _Opacity;
                half _UseNoise;
                half _UseFlow;
                half _Usecenterglow;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float4 uvMainNoise : TEXCOORD0;
                float4 uvFlowMask : TEXCOORD1;
                float2 glowEmission : TEXCOORD2;
            };

            Varyings vert(VfxAttributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;

                float2 uv = v.uv0.xy;
                o.uvMainNoise.xy = VfxTransform(uv, _MainTex_ST);
                o.uvMainNoise.zw = VfxTransform(uv + fmod(v.uv0.w, 0.9999), _Noise_ST);
                o.uvFlowMask.xy = VfxTransform(uv, _Flow_ST);
                o.uvFlowMask.zw = VfxTransform(uv, _Mask_ST);

                o.glowEmission.x = v.uv0.z;
                o.glowEmission.y = clamp(v.uv0.x == v.uv1.x ? 0.0 : v.uv1.x, 1.0, 1000000.0);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 mainUV = i.uvMainNoise.xy + VfxScroll(_SpeedMainTexUVNoiseZW.xy);

                #if defined(_FLOW_ON) || defined(_CENTERGLOW_ON)
                    half4 mask = SAMPLE_TEXTURE2D(_Mask, sampler_Mask, i.uvFlowMask.zw);
                #endif

                #if defined(_FLOW_ON)
                    half4 flow = SAMPLE_TEXTURE2D(_Flow, sampler_Flow, i.uvFlowMask.xy + VfxScroll(_DistortionSpeedXYPowerZ.xy));
                    mainUV -= (flow * mask).xy * _DistortionSpeedXYPowerZ.z;
                #endif

                half4 col = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, mainUV);

                #if defined(_NOISE_ON)
                    col *= SAMPLE_TEXTURE2D(_Noise, sampler_Noise, i.uvMainNoise.zw + VfxScroll(_SpeedMainTexUVNoiseZW.zw));
                #endif

                half3 rgb = col.rgb;

                #if defined(_CENTERGLOW_ON)
                    rgb *= saturate(mask.rgb * saturate(mask.rgb - (1.0 - i.glowEmission.x)));
                #endif

                rgb *= _Emission * i.color.rgb * i.glowEmission.y;

                #if defined(_LUMAALPHA_ON)
                    half fade = saturate(i.color.a * _Opacity);
                    half alpha = saturate(max(col.r, max(col.g, col.b)) * fade);
                    return half4(rgb * fade, alpha);
                #else
                    half alpha = saturate(i.color.a * col.a * _Opacity);
                    return half4(rgb, alpha);
                #endif
            }
            ENDHLSL
        }
    }
}
