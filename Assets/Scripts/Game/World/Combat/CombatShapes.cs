using System.Collections.Generic;
using UnityEngine;

namespace Game.World
{
    public static class CombatShapes
    {

        private static readonly float[] LineRingRatioArray =
            { 0.006f, 0.012f, 0.024f, 0.048f, 0.096f, 0.192f, 0.384f };

        private static readonly float[] SoftRingRatioArray = { 0.0125f, 0.025f, 0.05f, 0.1f, 0.2f, 0.4f };

        private const int ArrowSize = 192;

        private const int MarkerSize = 128;

        private const int DiscSize = 256;

        private const int EllipseRingSize = 128;

        private const int RingSizeMax = 512;

        private const float RingPad = 0.90f;

        private const int RingWidthSteps = 1000;

        private const int EllipseAxisSteps = 50;

        private const int DashRingCountCap = 64;

        private const int Samples = 4;

        private static readonly Vector2[] PlainTrianglePolygonArray =
        {
            new Vector2(1f, 0f), new Vector2(-1f, -1f), new Vector2(-1f, 1f),
        };

        private static readonly Vector2[] WarnTrianglePolygonArray =
        {
            new Vector2(0f, 1f), new Vector2(0.92f, -0.66f), new Vector2(-0.92f, -0.66f),
        };

        private static readonly Vector2 WarnBracketArmA0 = new Vector2(1f, 0.04f);

        private static readonly Vector2 WarnBracketArmA1 = new Vector2(1f, 0.42f);

        private static readonly Vector2 WarnBracketArmB0 = new Vector2(0.58f, 0.42f);

        private static readonly Vector2 WarnBracketArmB1 = new Vector2(1f, 0.42f);

        private const float WarnBangHalfWidth = 0.11f;

        private const float WarnBangTop = 0.42f;

        private const float WarnBangBottom = -0.20f;

        private const float WarnBangDotY = -0.40f;

        private const float WarnBangDotRadius = 0.135f;

        private static readonly Vector2[] RavenBirdPolygonArray = BuildRavenBird();

        private static readonly Dictionary<string, Sprite> _keyBakedDict = new Dictionary<string, Sprite>(4);

        private static Sprite _solid;

        private static Sprite _solidLeft;

        private static Sprite _lightWedge;

        private const int WedgeWidth = 128;

        private const int WedgeHeight = 64;

        private const float WedgeNeck = 0.22f;

        private const float WedgeStopNear = 0.3f;

        private const float WedgeStopFar = 0.75f;

        private const float WedgeAlphaNear = 0.8f;

        private const float WedgeAlphaFar = 0.28f;

        public static Sprite SolidDisc => Baked("solidDisc", DiscSize, (x, y) => x * x + y * y <= 1f);

        public static Sprite Blades3 => Baked("blades3", ArrowSize, Blades3Contains);

        public static Sprite Triangle => Baked("tri", ArrowSize, TriangleContains);

        public static Sprite WarnBang => Baked("warnBang", MarkerSize, WarnBangContains);

        public static Sprite WarnTriangleEdge(float widthRatio)
        {
            var step = Mathf.Clamp(Mathf.RoundToInt(widthRatio * RingWidthSteps), 1, RingWidthSteps / 2);
            var half = step / (float)RingWidthSteps * 0.5f;
            return Baked("warnTriEdge_" + step, MarkerSize,
                (x, y) => NearPolygonEdge(x, y, WarnTrianglePolygonArray, half));
        }

        public static Sprite WarnBrackets(float widthRatio)
        {
            var step = Mathf.Clamp(Mathf.RoundToInt(widthRatio * RingWidthSteps), 1, RingWidthSteps / 2);
            var half = Mathf.Max(step / (float)RingWidthSteps * 0.5f, 1.1f / MarkerSize);
            return Baked("warnBrackets_" + step, MarkerSize, (x, y) =>
            {
                var px = x;
                var py = y;
                for(int i = 0; i < 4; ++i)
                {
                    if (DistanceToSegment(new Vector2(px, py), WarnBracketArmA0, WarnBracketArmA1) <= half
                        || DistanceToSegment(new Vector2(px, py), WarnBracketArmB0, WarnBracketArmB1) <= half)
                    {
                        return true;
                    }
                    var nx = -py;
                    py = px;
                    px = nx;
                }
                return false;
            });
        }

        public static Sprite TriangleEdge => Baked("triEdge", ArrowSize, TriangleEdgeContains);

        public static Sprite RavenMarkBird => Baked("ravenBird", MarkerSize, RavenBirdContains);

        public static Sprite Solid => SolidSprite(ref _solid, new Vector2(0.5f, 0.5f), "CombatShapeSolid");

        public static Sprite SolidLeft => SolidSprite(ref _solidLeft, new Vector2(0f, 0.5f), "CombatShapeSolidLeft");

        public static Sprite LightWedge => LightWedgeSprite();

        public static float SoftRingPosition(float radius, float sigma)
        {
            var last = SoftRingRatioArray.Length - 1;
            var wanted = radius > 0f ? sigma / radius : SoftRingRatioArray[last];
            if (wanted <= SoftRingRatioArray[0])
            {
                return 0f;
            }
            for(int i = 0; i < last; ++i)
            {
                if (wanted < SoftRingRatioArray[i + 1])
                {
                    return i + Mathf.Log(wanted / SoftRingRatioArray[i]) / Mathf.Log(SoftRingRatioArray[i + 1] / SoftRingRatioArray[i]);
                }
            }
            return last;
        }

        public static float RingSpanScale => 1f / RingPad;

        public static float EllipseRingScale(float radius, float lineWidth)
        {
            return (1f + RingWidthRatio(radius, lineWidth) * 0.5f) / RingPad;
        }

        public static Sprite EllipseRing(float axisRatio, float radius, float lineWidth)
        {
            var step = RingWidthStep(radius, lineWidth);
            var size = RingSize(radius);
            var axisStep = Mathf.Clamp(Mathf.RoundToInt(axisRatio * EllipseAxisSteps), 1,
                EllipseAxisSteps);
            var key = "ellipseRing_" + axisStep + "_" + step + "_" + size;
            if (_keyBakedDict.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }
            var width = step / (float)RingWidthSteps;
            var inner = RingPad / (1f + width * 0.5f);
            var ax = inner;
            var ay = axisStep / (float)EllipseAxisSteps * inner;
            var half = StrokeHalf(width * inner, size);
            return BakedAlpha(key, size, (x, y) =>
            {
                var fx = x / ax;
                var fy = y / ay;
                var field = fx * fx + fy * fy - 1f;
                var slope = 2f * Mathf.Sqrt(fx * fx / (ax * ax) + fy * fy / (ay * ay));
                if (slope <= 0f)
                {
                    return 0f;
                }
                return Mathf.Abs(field / slope) <= half ? 1f : 0f;
            });
        }

        public static Sprite DashedLineRing(float radius, float lineWidth, float dashPixels, float gapPixels)
        {
            var step = RingWidthStep(radius, lineWidth);
            var size = RingSize(radius);
            var period = dashPixels + gapPixels;
            var count = period > 0f
                ? Mathf.Clamp(Mathf.RoundToInt(2f * Mathf.PI * radius / period), 1, DashRingCountCap)
                : 1;
            var onPercent = period > 0f ? Mathf.RoundToInt(dashPixels / period * 100f) : 100;
            var key = "dashRing_" + step + "_" + count + "_" + onPercent + "_" + size;
            if (_keyBakedDict.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }
            var width = step / (float)RingWidthSteps;
            var inner = RingPad / (1f + width * 0.5f);
            var half = StrokeHalf(width * inner, size);
            var onRatio = onPercent / 100f;
            return BakedAlpha(key, size, (x, y) =>
            {
                var distance = Mathf.Sqrt(x * x + y * y);
                if (Mathf.Abs(distance - inner) > half)
                {
                    return 0f;
                }
                var turn = Mathf.Atan2(y, x) / (2f * Mathf.PI) + 0.5f;
                return Mathf.Repeat(turn * count, 1f) < onRatio ? 1f : 0f;
            });
        }

        public static Sprite CrossTicks(float innerFraction, float lineWidth, float reach)
        {
            var innerPercent = Mathf.Clamp(Mathf.RoundToInt(innerFraction * 100f), 0, 100);
            var widthStep = RingWidthStep(reach, lineWidth);
            var size = RingSize(reach);
            var key = "crossTicks_" + innerPercent + "_" + widthStep + "_" + size;
            if (_keyBakedDict.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }
            var inner = innerPercent / 100f * RingPad;
            var half = StrokeHalf(widthStep / (float)RingWidthSteps, size);
            return BakedAlpha(key, size, (x, y) =>
            {
                var ax = Mathf.Abs(x);
                var ay = Mathf.Abs(y);
                var horizontal = ay <= half && ax >= inner && ax <= RingPad;
                var vertical = ax <= half && ay >= inner && ay <= RingPad;
                return horizontal || vertical ? 1f : 0f;
            });
        }

        private static int RingWidthStep(float radius, float lineWidth)
        {
            var ratio = radius > 0f ? lineWidth / radius : LineRingRatioArray[0];
            return Mathf.Clamp(Mathf.RoundToInt(ratio * RingWidthSteps), 1, RingWidthSteps / 2);
        }

        private static float RingWidthRatio(float radius, float lineWidth)
        {
            return RingWidthStep(radius, lineWidth) / (float)RingWidthSteps;
        }

        private static int RingSize(float radius)
        {
            var wanted = Mathf.CeilToInt(radius * 2f / RingPad);
            return Mathf.Clamp(Mathf.NextPowerOfTwo(wanted), EllipseRingSize, RingSizeMax);
        }

        private static float StrokeHalf(float normalizedWidth, int size)
        {
            return Mathf.Max(normalizedWidth * 0.5f, 1.1f / size);
        }

        public static Sprite DashStrip(int periods, int onPixels, int offPixels)
        {
            if (periods < 1)
            {
                periods = 1;
            }
            else if (periods > DashPeriodCap)
            {
                periods = DashPeriodCap;
            }
            var key = "dash_" + periods + "_" + onPixels + "_" + offPixels;
            if (_keyBakedDict.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }
            var period = onPixels + offPixels;
            var width = periods * period;
            var texture = new Texture2D(width, 1, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Point;
            var pixels = new Color[width];
            var clear = new Color(1f, 1f, 1f, 0f);
            for(int i = 0; i < width; ++i)
            {
                pixels[i] = i % period < onPixels ? Color.white : clear;
            }
            texture.SetPixels(pixels);
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, width, 1f),
                new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect);
            sprite.name = key;
            _keyBakedDict[key] = sprite;
            return sprite;
        }

        public static Sprite Flare(float neckRatio)
        {
            var step = FlareStep(neckRatio);
            var key = "flare_" + step;
            if (_keyBakedDict.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }
            var ratio = step / (float)FlareRatioSteps;
            return Baked(key, FlareSize, (x, y) => FlareContains(x, y, ratio));
        }

        private static int FlareStep(float neckRatio)
        {
            var step = Mathf.RoundToInt(neckRatio * FlareRatioSteps);
            if (step < 1)
            {
                step = 1;
            }
            else if (step > FlareRatioSteps)
            {
                step = FlareRatioSteps;
            }
            return step;
        }

        private static bool FlareHalf(float y, float ratio, out float half)
        {
            const float ControlV = FlareControlT * 2f - 1f;
            const float A = -2f * ControlV;
            const float B = 2f + 2f * ControlV;
            half = 0f;
            var c = -1f + y;
            var disc = B * B - 4f * A * c;
            if (disc < 0f)
            {
                return false;
            }
            var s = (-B + Mathf.Sqrt(disc)) / (2f * A);
            if (s < 0f || s > 1f)
            {
                return false;
            }
            var rest = 1f - s;
            half = rest * rest * ratio + 2f * s * rest * FlareControlX + s * s;
            return true;
        }

        private static bool FlareContains(float x, float y, float ratio)
        {
            return FlareHalf(y, ratio, out var half) && x <= half && x >= -half;
        }

        private const int FlareSize = 128;

        private const int FlareRatioSteps = 100;

        private const float FlareControlX = 0.80f;

        private const float FlareControlT = 0.42f;

        private const int DashPeriodCap = 160;

        private static Sprite SolidSprite(ref Sprite cache, Vector2 pivot, string name)
        {
            if (cache != null)
            {
                return cache;
            }
            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            texture.filterMode = FilterMode.Point;
            cache = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), pivot, 1f);
            cache.name = name;
            return cache;
        }

        private static Sprite LightWedgeSprite()
        {
            if (_lightWedge != null)
            {
                return _lightWedge;
            }

            var texture = new Texture2D(WedgeWidth, WedgeHeight, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            var pixels = new Color[WedgeWidth * WedgeHeight];

            const float Step = 1f / Samples;
            const float Weight = 1f / (Samples * Samples);
            for(int y = 0; y < WedgeHeight; ++y)
            {
                for(int x = 0; x < WedgeWidth; ++x)
                {
                    var sum = 0f;
                    for(int sy = 0; sy < Samples; ++sy)
                    {
                        for(int sx = 0; sx < Samples; ++sx)
                        {
                            var along = (x + (sx + 0.5f) * Step) / WedgeWidth;
                            var across = (y + (sy + 0.5f) * Step) / WedgeHeight * 2f - 1f;
                            sum += WedgeAlpha(along, across);
                        }
                    }
                    pixels[y * WedgeWidth + x] = new Color(1f, 1f, 1f, sum * Weight);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();

            _lightWedge = Sprite.Create(texture, new Rect(0f, 0f, WedgeWidth, WedgeHeight),
                new Vector2(0f, 0.5f), 1f, 0, SpriteMeshType.FullRect);
            _lightWedge.name = "CombatShapeLightWedge";
            return _lightWedge;
        }

        private static float WedgeAlpha(float along, float across)
        {
            var half = WedgeNeck + (1f - WedgeNeck) * along;
            if (across > half || across < -half)
            {
                return 0f;
            }
            if (along <= WedgeStopNear)
            {
                return Mathf.Lerp(1f, WedgeAlphaNear, along / WedgeStopNear);
            }
            if (along <= WedgeStopFar)
            {
                return Mathf.Lerp(WedgeAlphaNear, WedgeAlphaFar,
                    (along - WedgeStopNear) / (WedgeStopFar - WedgeStopNear));
            }
            return Mathf.Lerp(WedgeAlphaFar, 0f, (along - WedgeStopFar) / (1f - WedgeStopFar));
        }

        private static Sprite BakedAlpha(string key, int size,
            global::System.Func<float, float, float> alpha)
        {
            if (_keyBakedDict.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            var pixels = new Color[size * size];

            const float Step = 1f / Samples;
            const float Weight = 1f / (Samples * Samples);
            for(int y = 0; y < size; ++y)
            {
                for(int x = 0; x < size; ++x)
                {
                    var sum = 0f;
                    for(int sy = 0; sy < Samples; ++sy)
                    {
                        for(int sx = 0; sx < Samples; ++sx)
                        {
                            var nx = (x + (sx + 0.5f) * Step) / size * 2f - 1f;
                            var ny = (y + (sy + 0.5f) * Step) / size * 2f - 1f;
                            sum += alpha(nx, ny);
                        }
                    }
                    pixels[y * size + x] = new Color(1f, 1f, 1f, sum * Weight);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();

            var sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect);
            sprite.name = "CombatShape_" + key;
            _keyBakedDict[key] = sprite;
            return sprite;
        }

        private static Sprite Baked(string key, int size, global::System.Func<float, float, bool> contains)
        {
            if (_keyBakedDict.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            var pixels = new Color[size * size];

            const float Step = 1f / Samples;
            const float Weight = 1f / (Samples * Samples);
            for(int y = 0; y < size; ++y)
            {
                for(int x = 0; x < size; ++x)
                {
                    var inside = 0;
                    for(int sy = 0; sy < Samples; ++sy)
                    {
                        for(int sx = 0; sx < Samples; ++sx)
                        {
                            var nx = (x + (sx + 0.5f) * Step) / size * 2f - 1f;
                            var ny = (y + (sy + 0.5f) * Step) / size * 2f - 1f;
                            if (contains(nx, ny))
                            {
                                inside++;
                            }
                        }
                    }
                    pixels[y * size + x] = new Color(1f, 1f, 1f, inside * Weight);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();

            var sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 1f);
            sprite.name = "CombatShape_" + key;
            _keyBakedDict[key] = sprite;
            return sprite;
        }

        private static bool TriangleContains(float x, float y)
        {
            return PointInPolygon(x, y, PlainTrianglePolygonArray);
        }

        private static bool WarnBangContains(float x, float y)
        {
            if (Mathf.Abs(x) <= WarnBangHalfWidth && y >= WarnBangBottom && y <= WarnBangTop)
            {
                return true;
            }
            var dy = y - WarnBangDotY;
            return x * x + dy * dy <= WarnBangDotRadius * WarnBangDotRadius;
        }

        private static bool TriangleEdgeContains(float x, float y)
        {
            return NearPolygonEdge(x, y, PlainTrianglePolygonArray, 3f * 0.5f / 15f);
        }

        private static bool Blades3Contains(float x, float y)
        {
            var p = new Vector2(x, y);
            const float Half = 4.5f * 0.5f / 16f;
            for(int i = 0; i < 3; ++i)
            {
                var a = (i + 1) * (Mathf.PI * 2f / 3f);
                var tip = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                if (DistanceToSegment(p, Vector2.zero, tip) <= Half)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool NearPolygonEdge(float x, float y, Vector2[] polygon, float halfWidth)
        {
            var p = new Vector2(x, y);
            for(int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
            {
                if (DistanceToSegment(p, polygon[j], polygon[i]) <= halfWidth)
                {
                    return true;
                }
            }
            return false;
        }

        private static bool RavenBirdContains(float x, float y)
        {
            return PointInPolygon(x, -y, RavenBirdPolygonArray);
        }

        private static Vector2[] BuildRavenBird()
        {
            var p0 = new Vector2(0f, -16f);
            var c1 = new Vector2(-5.5f, -21f);   var p1 = new Vector2(-9f, -18f);
            var c2 = new Vector2(-4f, -18f);     var p2 = new Vector2(-2.2f, -14.5f);
            var c3 = new Vector2(0f, -15.5f);    var p3 = new Vector2(2.2f, -14.5f);
            var c4 = new Vector2(4f, -18f);      var p4 = new Vector2(9f, -18f);
            var c5 = new Vector2(5.5f, -21f);

            var pts = new List<Vector2>(32);
            const int Steps = 6;
            AppendQuad(pts, p0, c1, p1, Steps);
            AppendQuad(pts, p1, c2, p2, Steps);
            AppendQuad(pts, p2, c3, p3, Steps);
            AppendQuad(pts, p3, c4, p4, Steps);
            AppendQuad(pts, p4, c5, p0, Steps);

            for(int i = 0; i < pts.Count; ++i)
            {
                pts[i] = new Vector2(pts[i].x / 9f, (pts[i].y + 17.75f) / 3.25f);
            }
            return pts.ToArray();
        }

        private static void AppendQuad(List<Vector2> into,
            Vector2 a, Vector2 c, Vector2 b, int steps)
        {
            for(int i = 0; i < steps; ++i)
            {
                into.Add(Quadratic(a, c, b, i / (float)steps));
            }
        }

        private static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            var len2 = ab.sqrMagnitude;
            if (len2 <= 1e-6f)
            {
                return Vector2.Distance(p, a);
            }
            var t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2);
            return Vector2.Distance(p, a + ab * t);
        }

        private static Vector2 Quadratic(Vector2 a, Vector2 c, Vector2 b, float t)
        {
            var u = 1f - t;
            return u * u * a + 2f * u * t * c + t * t * b;
        }

        private static bool PointInPolygon(float x, float y, Vector2[] polygon)
        {
            var inside = false;
            for(int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
            {
                if (polygon[i].y > y != polygon[j].y > y
                    && x < (polygon[j].x - polygon[i].x) * (y - polygon[i].y)
                        / (polygon[j].y - polygon[i].y) + polygon[i].x)
                {
                    inside = !inside;
                }
            }
            return inside;
        }
    }
}
