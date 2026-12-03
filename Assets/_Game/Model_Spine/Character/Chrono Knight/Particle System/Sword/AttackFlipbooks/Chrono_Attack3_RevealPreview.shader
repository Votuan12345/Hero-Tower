Shader "HeroTower/VFX/Chrono Attack 3 Reveal Preview"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Attack 3 Atlas", 2D) = "white" {}
        _RevealTicks ("Reveal Frames at 60 FPS", Range(2, 12)) = 6
        _OpeningArc ("Visible Arc on First Frame", Range(0.02, 0.5)) = 0.20
        _EdgeSoftness ("Sweep Edge Softness", Range(0.01, 0.15)) = 0.055
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_TexelSize;
                float _RevealTicks;
                float _OpeningArc;
                float _EdgeSoftness;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                half4 color : COLOR;
                // The renderer packs UV.xy and the normalized particle age into TEXCOORD0.
                float3 uvAndAge : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float age : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.color = input.color;
                output.uv = input.uvAndAge.xy;
                output.age = saturate(input.uvAndAge.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // A 0.30 second particle spans 18 ticks at 60 FPS. Each original drawing occupies two ticks.
                float tick = min(floor(input.age * 18.0), 17.0);
                float frame = floor(tick * 0.5);
                float2 tile = float2(fmod(frame, 3.0), 2.0 - floor(frame / 3.0));
                float2 inset = 0.5 * _MainTex_TexelSize.xy;
                float2 atlasUv = tile / 3.0 + lerp(inset, 1.0 / 3.0 - inset, saturate(input.uv));
                half4 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, atlasUv) * input.color;

                // Sweep clockwise from the lower left of the unmirrored artwork.
                float2 radial = input.uv - float2(0.48, 0.49);
                float turn = atan2(radial.y, radial.x) * 0.15915494;
                float alongArc = frac(0.5833333 - turn);
                float reveal = lerp(_OpeningArc, 1.0 + _EdgeSoftness, saturate(tick / _RevealTicks));
                color.a *= 1.0 - smoothstep(reveal - _EdgeSoftness, reveal, alongArc);
                color.a *= 1.0 - smoothstep(14.0, 18.0, input.age * 18.0);
                return color;
            }
            ENDHLSL
        }
    }
}
