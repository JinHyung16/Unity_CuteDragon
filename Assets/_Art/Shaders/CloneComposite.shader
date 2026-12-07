Shader "CuteDragon/CloneComposite"
{
    Properties
    {
        _MainTex ("분신을 한 장으로 접은 그림", 2D) = "black" {}
        _RimColor ("밝은 외곽선 색", Color) = (1, 1, 1, 1)
        _RimWidth ("밝은 외곽선 두께(화면 픽셀)", Float) = 3
        _EdgeColor ("어두운 테 색", Color) = (0.12, 0.05, 0.22, 1)
        _EdgeWidth ("어두운 테까지의 두께(화면 픽셀)", Float) = 5
        _Pulse ("테가 일렁이는 폭(두께 배율)", Range(0, 1)) = 0.25
        _PulseSpeed ("테가 일렁이는 빠르기", Float) = 6
        _Solid ("몸을 불투명하게 메우는 배율. 파츠의 반투명한 곳도 몸으로 채운다", Float) = 4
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
                half4 _RimColor;
                float _RimWidth;
                half4 _EdgeColor;
                float _EdgeWidth;
                half _Pulse;
                float _PulseSpeed;
                half _Solid;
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
                    float2 direction = float2(cos(angle), sin(angle));
                    highest = max(highest, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + direction * step).a);
                    highest = max(highest, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + direction * step * 0.5).a);
                }
                return highest;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 body = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half wave = 1.0 + _Pulse * sin(_Time.y * _PulseSpeed + input.uv.y * 40.0);
                half rim = Spread(input.uv, _MainTex_TexelSize.xy * _RimWidth * wave);
                half edge = Spread(input.uv, _MainTex_TexelSize.xy * _EdgeWidth * wave);
                half3 color = _EdgeColor.rgb;
                color = lerp(color, _RimColor.rgb, rim);
                half3 bodyColor = body.a > 0.001 ? body.rgb / body.a : 0;
                half solid = saturate(body.a * _Solid);
                color = lerp(color, bodyColor, solid);
                half alpha = max(solid, max(rim * _RimColor.a, edge * _EdgeColor.a));
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
