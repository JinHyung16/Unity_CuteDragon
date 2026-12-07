Shader "CuteDragon/BossGlowComposite"
{
    Properties
    {
        _MainTex ("사단장 · 군단장 몸만 접은 그림", 2D) = "black" {}
        _GlowColor ("몸 둘레 빛 색", Color) = (1, 0.82, 0.3, 0.8)
        _GlowWidth ("빛이 몸 밖으로 번지는 두께(화면 픽셀)", Float) = 10
        _CoreWidth ("몸에 붙어 진하게 남는 두께(화면 픽셀)", Float) = 3
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderPipeline" = "UniversalPipeline"
        }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        ZWrite Off
        ZTest Always
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _MainTex_TexelSize;

            CBUFFER_START(UnityPerMaterial)
                half4 _GlowColor;
                float _GlowWidth;
                float _CoreWidth;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.uv = input.uv;
                return output;
            }

            half Spread(float2 uv, float2 step)
            {
                half highest = 0;
                [unroll]
                for (int i = 0; i < 16; i++)
                {
                    float angle = i * 0.392699;
                    highest = max(highest, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + float2(cos(angle), sin(angle)) * step).a);
                }
                return highest;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 texel = _MainTex_TexelSize.xy;
                half body = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).a;
                half core = Spread(input.uv, texel * _CoreWidth);
                half mid = Spread(input.uv, texel * lerp(_CoreWidth, _GlowWidth, 0.5));
                half outer = Spread(input.uv, texel * _GlowWidth);
                half glow = max(core, max(mid * 0.7, outer * 0.35));
                return half4(_GlowColor.rgb, glow * (1 - saturate(body * 4)) * _GlowColor.a);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
