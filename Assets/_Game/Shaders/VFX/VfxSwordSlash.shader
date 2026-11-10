Shader "HeroTower/VFX/Sword Slash"
{
    Properties
    {
        _MainTexture ("MainTexture", 2D) = "white" {}
        _EmissionTex ("EmissionTex", 2D) = "white" {}
        _Dissolve ("Dissolve", 2D) = "white" {}
        _SpeedMainTexUVNoiseZW ("Speed MainTex U/V + Noise Z/W", Vector) = (0, 0, 0, 0)
        _Opacity ("Opacity", Float) = 1
        _Emission ("Emission", Float) = 1
        _AddColor ("Add Color", Color) = (0, 0, 0, 0)
        _Remap ("Remap", Vector) = (-2, 1, 0, 0)
        _Desaturation ("Desaturation", Float) = 0
        [Toggle] _Usesmoothdissolve ("Use smooth dissolve", Float) = 0

        [Toggle(_FLOW_ON)] _UseFlow ("Use Flow", Float) = 0
        _Flow ("Flow", 2D) = "white" {}
        _Flowpower ("Flow power", Float) = 0
        _SpeedFlow ("Speed Flow", Vector) = (0, 0, 0, 0)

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

            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _FLOW_ON

            #include "VfxParticleCommon.hlsl"

            TEXTURE2D(_MainTexture); SAMPLER(sampler_MainTexture);
            TEXTURE2D(_EmissionTex); SAMPLER(sampler_EmissionTex);
            TEXTURE2D(_Dissolve);    SAMPLER(sampler_Dissolve);
            TEXTURE2D(_Flow);        SAMPLER(sampler_Flow);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTexture_ST;
                float4 _EmissionTex_ST;
                float4 _Dissolve_ST;
                float4 _Flow_ST;
                float4 _SpeedMainTexUVNoiseZW;
                float4 _SpeedFlow;
                float4 _Remap;
                half4 _AddColor;
                half _Opacity;
                half _Emission;
                half _Desaturation;
                half _Usesmoothdissolve;
                half _UseFlow;
                half _Flowpower;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float4 uvMainFlow : TEXCOORD0;
                float4 uvDissolveEmission : TEXCOORD1;
                float4 raw : TEXCOORD2;
            };

            Varyings vert(VfxAttributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;

                float2 uv = v.uv0.xy;
                o.uvMainFlow.xy = VfxTransform(uv, _MainTexture_ST);
                o.uvMainFlow.zw = VfxTransform(uv, _Flow_ST);
                o.uvDissolveEmission.xy = VfxTransform(uv + float2(0.0, v.uv1.w), _Dissolve_ST);
                o.uvDissolveEmission.zw = VfxTransform(uv, _EmissionTex_ST);
                o.raw = float4(v.uv0.x, v.uv0.z, v.uv0.w, v.uv1.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 flow = 0;
                #if defined(_FLOW_ON)
                    flow = SAMPLE_TEXTURE2D(_Flow, sampler_Flow, i.uvMainFlow.zw + VfxScroll(_SpeedFlow.xy)).xy * _Flowpower;
                #endif

                half mainA = SAMPLE_TEXTURE2D(_MainTexture, sampler_MainTexture, i.uvMainFlow.xy + VfxScroll(_SpeedMainTexUVNoiseZW.xy) - flow).a;
                float3 em = SAMPLE_TEXTURE2D(_EmissionTex, sampler_EmissionTex, i.uvDissolveEmission.zw - flow).rgb;
                half d = SAMPLE_TEXTURE2D(_Dissolve, sampler_Dissolve, i.uvDissolveEmission.xy + VfxScroll(_SpeedMainTexUVNoiseZW.zw)).r;

                float threshold = step(1.0 - i.raw.x, i.raw.z) * (_Usesmoothdissolve != 0 ? 1.0 : i.raw.y);
                half dissolveMask = threshold >= d ? 1.0 : 0.0;

                float3 c = VfxSaturation(VfxHueNormalized(em, i.raw.w), 1.0 - _Desaturation);
                c = clamp(_Remap.x + c * (_Remap.y - _Remap.x), 0.0, 1.0);

                half3 rgb = _AddColor.rgb * i.color.rgb + _Emission * c * i.color.rgb;
                half alpha = i.color.a * saturate(mainA * _Opacity) * dissolveMask;
                return half4(rgb, alpha);
            }
            ENDHLSL
        }
    }
}
