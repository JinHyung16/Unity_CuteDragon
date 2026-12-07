Shader "CuteDragon/Fx/Dissolve"
{
    Properties
    {
        [MainTexture] _MainTex ("텍스처", 2D) = "white" {}
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("대상 블렌드 (10 알파, 1 가산)", Float) = 10
        _Glow ("빛 세기", Range(0, 8)) = 1
        [Toggle] _AlphaClip ("판정 몸 (알파 0 · 1 로 자름)", Float) = 0
        [Toggle] _Cel ("셀 (흰 심 · 본색 · 진한 가장자리 세 단, 경계 또렷)", Float) = 0
        _CelCore ("셀 흰 심 문턱 (텍스처 밝기, 1 을 넘기면 흰 심 없음)", Range(0, 1.1)) = 0.9
        _DissolveTex ("디졸브 노이즈 (R)", 2D) = "white" {}
        _Dissolve ("디졸브 문턱 (입자는 Custom1.x 를 더한다)", Range(0, 1)) = 0
        _DissolveEdge ("가장자리 폭", Range(0.001, 0.3)) = 0.06
        _EdgeGlow ("가장자리 빛 세기", Range(0, 4)) = 1
        _NoiseTex ("일렁임 노이즈 (R)", 2D) = "gray" {}
        _NoiseFlow ("노이즈 흐름 (x U, y V, 초당 반복)", Vector) = (0, 0, 0, 0)
        _NoiseStrength ("노이즈가 흔드는 세기 (UV)", Range(0, 0.2)) = 0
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
            TEXTURE2D(_DissolveTex);
            SAMPLER(sampler_DissolveTex);
            TEXTURE2D(_NoiseTex);
            SAMPLER(sampler_NoiseTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half _DstBlend;
                half _Glow;
                half _AlphaClip;
                half _Cel;
                half _CelCore;
                float4 _DissolveTex_ST;
                half _Dissolve;
                half _DissolveEdge;
                half _EdgeGlow;
                float4 _NoiseTex_ST;
                float4 _NoiseFlow;
                half _NoiseStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float4 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 noiseUv : TEXCOORD1;
                float threshold : TEXCOORD2;
                float2 flowUv : TEXCOORD3;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;
                o.uv = v.uv.xy * _MainTex_ST.xy + _MainTex_ST.zw;
                o.noiseUv = v.uv.xy * _DissolveTex_ST.xy + _DissolveTex_ST.zw;
                o.threshold = saturate(_Dissolve + v.uv.z);
                o.flowUv = v.uv.xy * _NoiseTex_ST.xy + _NoiseTex_ST.zw + _Time.y * _NoiseFlow.xy;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv;
                if (_NoiseStrength > 0.0h)
                {
                    uv += (SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, i.flowUv).r - 0.5h) * _NoiseStrength;
                }
                half4 c = FxCel(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv), i.color, _Cel, _CelCore);
                if (i.threshold > 0.0h)
                {
                    half n = SAMPLE_TEXTURE2D(_DissolveTex, sampler_DissolveTex, i.noiseUv).r * (1.0h - _DissolveEdge) + _DissolveEdge;
                    half keep = smoothstep(i.threshold, i.threshold + _DissolveEdge, n);
                    half edge = keep * (1.0h - smoothstep(i.threshold + _DissolveEdge, i.threshold + _DissolveEdge * 2.0h, n));
                    c.rgb += edge * _EdgeGlow * c.rgb;
                    c.a *= keep;
                }
                return FxFinish(c, _Glow, _AlphaClip, _DstBlend);
            }
            ENDHLSL
        }
    }
}
