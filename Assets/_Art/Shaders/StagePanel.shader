Shader "CuteDragon/StagePanel"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [PerRendererData] _Fade ("아래 끝에서 서서히 나타나는 띠 (판 높이 몫)", Float) = 0
        [PerRendererData] _Blur ("가운데 띠 아래끝 · 위끝 (화면 높이 몫) · 아래끝 흐림 · 위끝 흐림 (텍셀 반경)", Vector) = (0, 1, 0, 0)
        [PerRendererData] _BlurCenter ("가운데 띠 흐림 (텍셀 반경)", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
            "PreviewType" = "Plane"
            "RenderPipeline" = "UniversalPipeline"
        }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float rise : TEXCOORD1;
                float screenV : TEXCOORD2;
                half4 color : COLOR;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            static const int BlurTapCount = 12;

            static const float2 BlurTaps[BlurTapCount] =
            {
                float2(0.2041, 0.0000), float2(-0.2607, 0.2388), float2(0.0399, -0.4547), float2(0.3286, 0.4286),
                float2(-0.6030, -0.1067), float2(0.5712, -0.3634), float2(-0.1911, 0.7107), float2(-0.3644, -0.7016),
                float2(0.7906, 0.2887), float2(-0.8224, 0.3395), float2(0.3965, -0.8472), float2(0.2930, 0.9341)
            };

            CBUFFER_START(UnityPerMaterial)
                float _Fade;
                float4 _Blur;
                float _BlurCenter;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.screenV = output.positionCS.y / output.positionCS.w * _ProjectionParams.x * 0.5 + 0.5;
                output.uv = input.uv;
                output.rise = input.uv.y;
                output.color = input.color;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half low = saturate(1.0 - input.screenV / max(_Blur.x, 0.0001));
                half high = saturate((input.screenV - _Blur.y) / max(1.0 - _Blur.y, 0.0001));
                float radius = _BlurCenter + (_Blur.z - _BlurCenter) * smoothstep(0.0, 1.0, low)
                    + (_Blur.w - _BlurCenter) * smoothstep(0.0, 1.0, high);
                half4 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                if (radius > 0.25)
                {
                    float texWidth;
                    float texHeight;
                    _MainTex.GetDimensions(texWidth, texHeight);
                    float2 reach = float2(1.0 / texWidth, 1.0 / texHeight) * radius;
                    [unroll]
                    for (int i = 0; i < BlurTapCount; i++)
                    {
                        color += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + BlurTaps[i] * reach);
                    }
                    color /= BlurTapCount + 1;
                }
                color *= input.color;
                half blend = _Fade > 0.0 ? smoothstep(0.0, _Fade, input.rise) : 1.0;
                color.a *= blend;
                return color;
            }
            ENDHLSL
        }
    }

    Fallback Off
}
