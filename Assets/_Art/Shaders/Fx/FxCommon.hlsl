#ifndef CUTEDRAGON_FX_COMMON_INCLUDED
#define CUTEDRAGON_FX_COMMON_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

half4 _OverlayAlphaParams;

half FxToLinear(half srgb)
{
    return srgb <= 0.04045h ? srgb / 12.92h : pow(max((srgb + 0.055h) / 1.055h, 0.0h), 2.4h);
}

half FxFunnel(half alpha, half dstBlend)
{
    if (_OverlayAlphaParams.x < 0.5h || dstBlend < 5.0h || alpha <= 0.0h || alpha >= 1.0h)
    {
        return alpha;
    }
    half background = _OverlayAlphaParams.y;
    half backgroundLinear = _OverlayAlphaParams.z;
    half shown = background + alpha * (1.0h - background);
    return saturate((FxToLinear(shown) - backgroundLinear) / max(1.0h - backgroundLinear, 0.0001h));
}

half4 FxCel(half4 tex, half4 color, half cel, half core)
{
    if (cel < 0.5h)
    {
        return color * tex;
    }
    half light = max(tex.r, max(tex.g, tex.b));
    half3 body = color.rgb * tex.rgb / max(light, 0.001h);
    half gray = dot(body, half3(0.299h, 0.587h, 0.114h));
    half3 rim = saturate(lerp(gray.xxx, body, 1.25h)) * 0.85h;
    half lightEdge = max(fwidth(light) * 1.5h, 0.04h);
    half alphaEdge = max(fwidth(tex.a) * 1.5h, 0.05h);
    half rimMask = max(1.0h - smoothstep(0.55h - lightEdge, 0.55h + lightEdge, light),
        1.0h - smoothstep(0.62h - alphaEdge, 0.62h + alphaEdge, tex.a));
    half coreMask = smoothstep(core - lightEdge, core + lightEdge, light);
    half3 rgb = lerp(lerp(body, rim, rimMask), lerp(body, 1.0h, 0.85h), coreMask);
    half alpha = smoothstep(0.4h - alphaEdge, 0.4h + alphaEdge, tex.a);
    return half4(rgb, alpha * color.a);
}

half4 FxFinish(half4 c, half glow, half alphaClip, half dstBlend)
{
    c.rgb *= glow;
    if (alphaClip > 0.5h)
    {
        c.a = step(0.5h, c.a);
        clip(c.a - 0.5h);
    }
    c.a = FxFunnel(c.a, dstBlend);
    return c;
}

#endif
