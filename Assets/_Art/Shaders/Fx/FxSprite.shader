Shader "CuteDragon/Fx/Sprite"
{
    Properties
    {
        [MainTexture] [NoScaleOffset] _MainTex ("텍스처", 2D) = "white" {}
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("대상 블렌드 (10 알파, 1 가산)", Float) = 10
        _Glow ("빛 세기", Range(0, 8)) = 1
        [Toggle] _AlphaClip ("판정 몸 (알파 0 · 1 로 자름)", Float) = 0
        [Toggle] _Cel ("셀 (흰 심 · 본색 · 진한 가장자리 세 단, 경계 또렷)", Float) = 0
        _CelCore ("셀 흰 심 문턱 (텍스처 밝기, 1 을 넘기면 흰 심 없음)", Range(0, 1.1)) = 0.9
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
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

            CBUFFER_START(UnityPerMaterial)
                half _DstBlend;
                half _Glow;
                half _AlphaClip;
                half _Cel;
                half _CelCore;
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
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 c = FxCel(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv), i.color, _Cel, _CelCore);
                return FxFinish(c, _Glow, _AlphaClip, _DstBlend);
            }
            ENDHLSL
        }
    }
}
