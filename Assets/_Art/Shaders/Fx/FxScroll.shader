Shader "CuteDragon/Fx/Scroll"
{
    Properties
    {
        [MainTexture] _MainTex ("텍스처", 2D) = "white" {}
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("대상 블렌드 (10 알파, 1 가산)", Float) = 10
        _Glow ("빛 세기", Range(0, 8)) = 1
        [Toggle] _AlphaClip ("판정 몸 (알파 0 · 1 로 자름)", Float) = 0
        [Toggle] _Cel ("셀 (흰 심 · 본색 · 진한 가장자리 세 단, 경계 또렷)", Float) = 0
        _CelCore ("셀 흰 심 문턱 (텍스처 밝기, 1 을 넘기면 흰 심 없음)", Range(0, 1.1)) = 0.9
        _FlowSpeed ("텍스처 흐름 (x U, y V, 초당 반복)", Vector) = (0, 0, 0, 0)
        _NoiseTex ("일렁임 노이즈 (R)", 2D) = "gray" {}
        _NoiseFlow ("노이즈 흐름 (x U, y V, 초당 반복)", Vector) = (0, 0, 0, 0)
        _NoiseStrength ("노이즈가 흔드는 세기 (UV)", Range(0, 0.2)) = 0
        _FadeIn ("길이 방향 앞쪽 알파 그라데이션 (UV)", Range(0, 2)) = 0
        _FadeOut ("길이 방향 뒤쪽 알파 그라데이션 (UV, 0 ~ 1 띠만)", Range(0, 1)) = 0
        _Rows ("세로 줄 수 (줄 순환)", Float) = 1
        _RowRate ("줄을 바꾸는 빠르기 (초당)", Float) = 0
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

        Blend SrcAlpha [_DstBlend], One OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "FxCommon.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_NoiseTex);
            SAMPLER(sampler_NoiseTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half _DstBlend;
                half _Glow;
                half _AlphaClip;
                half _Cel;
                half _CelCore;
                float4 _FlowSpeed;
                float4 _NoiseTex_ST;
                float4 _NoiseFlow;
                half _NoiseStrength;
                half _FadeIn;
                half _FadeOut;
                half _Rows;
                half _RowRate;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 raw : TEXCOORD0;
                float2 uv : TEXCOORD1;
                float2 noiseUv : TEXCOORD2;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;
                o.raw = v.uv;
                o.uv = v.uv * _MainTex_ST.xy + _MainTex_ST.zw + _Time.y * _FlowSpeed.xy;
                if (_Rows > 1.5)
                {
                    o.uv.y = (saturate(v.uv.y) + fmod(floor(_Time.y * _RowRate), _Rows)) / _Rows;
                }
                o.noiseUv = v.uv * _NoiseTex_ST.xy + _NoiseTex_ST.zw + _Time.y * _NoiseFlow.xy;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv;
                if (_NoiseStrength > 0.0h)
                {
                    half n = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, i.noiseUv).r - 0.5h;
                    uv += n * _NoiseStrength;
                }
                half4 c = FxCel(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv), i.color, _Cel, _CelCore);
                if (_FadeIn > 0.0h)
                {
                    c.a *= saturate(i.raw.x / _FadeIn);
                }
                if (_FadeOut > 0.0h)
                {
                    c.a *= saturate((1.0h - i.raw.x) / _FadeOut);
                }
                return FxFinish(c, _Glow, _AlphaClip, _DstBlend);
            }
            ENDHLSL
        }
    }
}
