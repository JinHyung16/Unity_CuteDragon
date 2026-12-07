Shader "CuteDragon/Indicator"
{
    Properties
    {
        [MainTexture] _MainTex("Main Texture", 2D) = "white" {}
        [HideInInspector] _Color("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor("RendererColor", Color) = (1,1,1,1)

        [Enum(Rect, 0, Sector, 1)] _Shape("모양", Float) = 0

        [HDR] _FillColor("Fill Color", Color) = (1, 0.236, 0.236, 1)
        _TrackColor("Track Color", Color) = (1, 1, 1, 0.35)
        _Fill("Fill 0-1 (runtime)", Range(0, 1)) = 0
        _OutlineColor("Outline Color", Color) = (1, 0.3689726, 0.3238992, 0.8627451)
        _OutlineWidth("Outline Width (runtime, 사각은 Size 단위, 부채꼴은 반지름 비율)", Float) = 0.1

        _Size("Size (사각, runtime, length x width)", Vector) = (4, 1, 0, 0)

        _Sweep("Sweep Angle (부채꼴, deg)", Range(0, 360)) = 180
        _InnerRadius("Inner Radius (부채꼴, 0 = solid sector)", Range(0, 1)) = 0
        _EdgeSoftness("Edge Softness (부채꼴)", Range(0, 0.1)) = 0.01

        [HideInInspector] _SrcBlend("Src Blend", Float) = 5
        [HideInInspector] _DstBlend("Dst Blend", Float) = 10
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }

        Blend [_SrcBlend] [_DstBlend], One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #pragma vertex   vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            struct Attributes
            {
                float3 positionOS : POSITION;
                float4 color      : COLOR;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 color      : COLOR;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float  _Shape;
                float4 _FillColor;
                float4 _TrackColor;
                float  _Fill;
                float4 _OutlineColor;
                float  _OutlineWidth;
                float4 _Size;
                float  _Sweep;
                float  _InnerRadius;
                float  _EdgeSoftness;
                float  _SrcBlend;
                float  _DstBlend;
            CBUFFER_END

            float4 _RendererColor;

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                o.positionCS = TransformObjectToHClip(v.positionOS);
                o.uv         = v.uv;
                o.color      = v.color * _Color * _RendererColor;
                return o;
            }

            // 사각: +X 가 시작점에서 끝점 방향이다. 오브젝트 회전이 방향을, 비균등 스케일이 길이 · 폭을 정한다.
            // 테두리 · 채움 경계는 Size 단위로 재서 늘어난 사각에서도 두께가 고르다
            half4 Rect(float2 uv)
            {
                float2 p  = uv * _Size.xy;
                float  aa = max(fwidth(p.x), 1e-5);

                float filled = _Fill <= 0.0
                    ? 0.0
                    : 1.0 - smoothstep(_Fill * _Size.x - aa, _Fill * _Size.x + aa, p.x);

                half4 col = lerp(_TrackColor, _FillColor, filled);

                float d = min(min(p.x, _Size.x - p.x), min(p.y, _Size.y - p.y));
                float stroke = _OutlineWidth <= 0.0
                    ? 0.0
                    : 1.0 - smoothstep(_OutlineWidth - aa, _OutlineWidth + aa, d);
                return lerp(col, _OutlineColor, stroke);
            }

            // 부채꼴: 0도 = +X. 오브젝트 회전이 부채꼴 방향을 결정한다.
            half4 Sector(float2 uv)
            {
                float2 p = uv * 2.0 - 1.0;
                float  r = length(p);

                float rAA   = max(fwidth(r), 1e-5);
                float outer = 1.0 - smoothstep(1.0 - _EdgeSoftness - rAA, 1.0, r);
                float inner = _InnerRadius > 0.0
                    ? smoothstep(_InnerRadius, _InnerRadius + _EdgeSoftness + rAA, r)
                    : 1.0;

                float ang       = atan2(p.y, p.x);
                float angAA     = clamp(fwidth(ang), 1e-5, 0.25);
                float halfSweep = radians(_Sweep) * 0.5;

                // 360도는 atan2 의 +-PI 이음매가 도형 안에 들어와 줄이 생기므로 각도 판정을 건너뛴다
                float sector = _Sweep >= 360.0
                    ? 1.0
                    : 1.0 - smoothstep(halfSweep - angAA, halfSweep + angAA, abs(ang));

                // 채움은 꼭짓점에서 호 방향(반경)으로 뻗는다
                float filled = _Fill <= 0.0
                    ? 0.0
                    : 1.0 - smoothstep(_Fill - rAA, _Fill + rAA, r);

                half4 col = lerp(_TrackColor, _FillColor, filled);

                // 테두리: 바깥 호 · 안쪽 호 · 양 사이드 선(반직선)까지의 최소 거리
                float2 edgeDir = float2(cos(halfSweep), sin(halfSweep));
                float2 q       = float2(p.x, abs(p.y));
                float  dSide   = length(q - edgeDir * max(dot(q, edgeDir), 0.0));
                float  d       = 1.0 - r;
                d = _InnerRadius > 0.0 ? min(d, r - _InnerRadius) : d;
                d = _Sweep >= 360.0 ? d : min(d, dSide);
                float stroke = _OutlineWidth <= 0.0
                    ? 0.0
                    : 1.0 - smoothstep(_OutlineWidth - rAA, _OutlineWidth + rAA, d);
                col = lerp(col, _OutlineColor, stroke);

                col.a *= outer * inner * sector;
                return col;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 col = _Shape < 0.5 ? Rect(i.uv) : Sector(i.uv);
                return col * i.color;
            }
            ENDHLSL
        }
    }

    Fallback "Sprites/Default"
}
