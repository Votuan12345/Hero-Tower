
Shader "HocShader/MaskFlow"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.05, 0.08, 0.15, 1)

        _FlowTex ("Flow Texture", 2D) = "white" {}
        _MaskTex ("Effect Mask", 2D) = "white" {}

        _FlowColor ("Flow Color", Color) = (0, 0.8, 1, 1)

        _ScrollX ("Scroll X Speed", Range(-1, 1)) = 0.2
        _ScrollY ("Scroll Y Speed", Range(-1, 1)) = 0

        _EffectStrength ("Effect Strength", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" }

        Pass
        {
            CGPROGRAM

            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            sampler2D _FlowTex;
            sampler2D _MaskTex;

            float4 _FlowTex_ST;
            float4 _MaskTex_ST;

            fixed4 _BaseColor;
            fixed4 _FlowColor;

            float _ScrollX;
            float _ScrollY;
            float _EffectStrength;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 position : SV_POSITION;
                float2 flowUV : TEXCOORD0;
                float2 maskUV : TEXCOORD1;
            };

            v2f vert(appdata v)
            {
                v2f o;

                o.position = UnityObjectToClipPos(v.vertex);

                o.flowUV = TRANSFORM_TEX(v.uv, _FlowTex);
                o.maskUV = TRANSFORM_TEX(v.uv, _MaskTex);

                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 flowUV = i.flowUV
                    + float2(_ScrollX, _ScrollY) * _Time.y;

                fixed4 flowSample = tex2D(_FlowTex, flowUV);
                fixed3 flowColor = flowSample.rgb * _FlowColor.rgb;

                float mask = tex2D(_MaskTex, i.maskUV).r;

                float effect = saturate(mask * _EffectStrength);

                fixed3 finalColor = lerp(
                    _BaseColor.rgb,
                    flowColor,
                    effect
                );

                return fixed4(finalColor, _BaseColor.a);
            }

            ENDCG
        }
    }
}
