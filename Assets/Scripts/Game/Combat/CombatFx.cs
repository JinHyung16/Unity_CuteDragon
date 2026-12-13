using System;
using System.Collections.Generic;
using Game.Core;
using Game.Utility;

namespace Game.Combat
{
    public enum BeamKind
    {
        Line,

        Spine,
    }

    public struct CombatSpinePoint
    {
        public float X;
        public float Y;
    }

    public struct CombatBeam
    {
        public BeamKind Kind;

        public float X1, Y1, X2, Y2;

        public int SpineStart;
        public int SpineCount;

        public float Width;

        public float Life;
        public float Max;

        public byte R, G, B;

        public BeamVariantType Variant;

        public bool Big;

        public bool Charged;

        public string SpritePath;
    }

    public enum FxAnimKind
    {
        DivisionBossDeath,
    }

    public struct CombatBurst
    {
        public float X;
        public float Y;
        public float Radius;
        public bool Tinted;
        public ColorType Tint;
    }

    public struct SkillPop
    {
        public string SpritePath;
        public float X;
        public float Y;
        public float Angle;
        public float Radius;
        public float Life;
        public float Max;
        public bool Glow;
        public ColorType Color;
    }

    public class CombatFlipbook
    {
        public string[] FrameArray;
        public float X;
        public float Y;
        public float Size;
        public float Fps;
        public bool Loop;
        public float Delay;
        public float Phase;
        public float Age;
        public float Fade = 1f;
        public ColorType Color;
        public bool Ground;
        public bool Done;
    }

    public struct SkillSwipe
    {
        public string SpritePath;
        public float X;
        public float Y;
        public float Reach;
        public float Sweep;
        public float Life;
        public float Max;
        public bool Follow;
    }

    public struct CombatFxAnim
    {
        public FxAnimKind Kind;
        public float X;
        public float Y;

        public float Radius;

        public int Variant;

        public int Seed;

        public float Time;

        public float NextChain;

        public float ChainSeconds;

        public float ChainInterval;

        public float EndShake;
    }

    public static class CombatFx
    {
        public static int MaxSpinePoints =>
            GameRoot.Instance.ConstantDataContainer.GetInt(ConstantType.EffectMaxSpinePoints);

        public static void AddDeathCloud(CombatContext context, float x, float y, float radius, ColorType? tint = null)
        {
            var constantDataContainer = GameRoot.Instance.ConstantDataContainer;
            if (context == null || context.Fx.DeathCloudList.Count >= constantDataContainer.GetInt(ConstantType.EffectMaxAnimations))
            {
                return;
            }
            context.Fx.DeathCloudList.Add(new CombatBurst { X = x, Y = y, Radius = radius, Tinted = tint.HasValue, Tint = tint ?? default });
        }

        public const int WhiteBurstCap = 24;

        public static void AddWhiteBurst(CombatContext context, float x, float y, float radius, ElementType element, float seconds, int shards)
        {
            if (context == null || context.Fx.WhiteBurstList.Count >= WhiteBurstCap)
            {
                return;
            }
            context.Fx.WhiteBurstList.Add(new WhiteBurst
            {
                X = x, Y = y, Radius = radius, Seconds = seconds, Element = element, Shards = shards,
                Seed = context.Fx.WhiteBurstSeed++,
            });
        }

        public static void AddTouch(CombatContext context, float x, float y)
        {
            var constantDataContainer = GameRoot.Instance.ConstantDataContainer;
            if (context.Fx.TouchList.Count >= constantDataContainer.GetInt(ConstantType.EffectMaxAnimations))
            {
                return;
            }
            context.Fx.TouchList.Add(new CombatBurst { X = x, Y = y, Radius = 1f });
        }

        public static void AddDivisionBossDeath(CombatContext context, float x, float y, float radius, float chainSeconds,
            float chainInterval, float endShake)
        {
            if (context == null)
            {
                return;
            }
            Push(context, new CombatFxAnim
            {
                Kind = FxAnimKind.DivisionBossDeath,
                X = x, Y = y,
                Radius = radius,
                ChainSeconds = chainSeconds,
                ChainInterval = chainInterval,
                EndShake = endShake,
                Time = 0f,
                NextChain = 0f,
            });
        }

        private static void Push(CombatContext context, CombatFxAnim anim)
        {
            var maxFxAnims = GameRoot.Instance.ConstantDataContainer.GetInt(ConstantType.EffectMaxAnimations);
            if (context.Fx.AnimList.Count < maxFxAnims)
            {
                context.Fx.AnimList.Add(anim);
                return;
            }
            context.Fx.AnimList[context.Fx.AnimCursor] = anim;
            context.Fx.AnimCursor = (context.Fx.AnimCursor + 1) % maxFxAnims;
        }

        public static void AddPop(CombatContext context, string spritePath, float x, float y, float radius, float angle)
        {
            var seconds = GameRoot.Instance.SkillConfigDataContainer.Data.BurstSeconds;
            if (string.IsNullOrEmpty(spritePath) || radius <= 0f || seconds <= 0f)
            {
                return;
            }
            context.Fx.PopList.Add(new SkillPop
            {
                SpritePath = spritePath,
                X = x, Y = y,
                Angle = angle,
                Radius = radius,
                Life = seconds, Max = seconds,
            });
        }

        public static void AddGlow(CombatContext context, ColorType color, float x, float y, float radius, float seconds)
        {
            if (radius <= 0f || seconds <= 0f)
            {
                return;
            }
            context.Fx.PopList.Add(new SkillPop
            {
                Glow = true,
                Color = color,
                X = x, Y = y,
                Radius = radius,
                Life = seconds, Max = seconds,
            });
        }

        private static readonly Dictionary<string, string[]> _flipbookFrameDict = new Dictionary<string, string[]>(4);

        public static CombatFlipbook AddFlipbook(CombatContext context, string spritePath, float x, float y, float size,
            float fps, bool loop, float delay, ColorType color, float fade, bool ground)
        {
            if (string.IsNullOrEmpty(spritePath) || size <= 0f)
            {
                return null;
            }
            if (_flipbookFrameDict.TryGetValue(spritePath, out var frames) == false)
            {
                var grid = spritePath.Substring(spritePath.LastIndexOf('_') + 1).Split('x');
                var count = grid.Length == 2 && int.TryParse(grid[0], out var cols) && int.TryParse(grid[1], out var rows)
                    ? cols * rows
                    : 1;
                frames = new string[count];
                for(int i = 0; i < count; ++i)
                {
                    frames[i] = spritePath + "_" + i;
                }
                _flipbookFrameDict[spritePath] = frames;
            }
            var item = new CombatFlipbook
            {
                FrameArray = frames,
                X = x, Y = y,
                Size = size,
                Fps = fps,
                Loop = loop,
                Delay = delay,
                Fade = fade,
                Color = color,
                Ground = ground,
            };
            if (loop && fps > 0f)
            {
                item.Phase = (float)RandomUtil.Value * frames.Length / fps;
            }
            context.Fx.FlipbookList.Add(item);
            return item;
        }

        public static void AddSwipe(CombatContext context, string spritePath, float x, float y, float reach, float sweep, float seconds, bool follow)
        {
            if (string.IsNullOrEmpty(spritePath) || reach <= 0f || seconds <= 0f)
            {
                return;
            }
            context.Fx.SwipeList.Add(new SkillSwipe
            {
                SpritePath = spritePath,
                X = x, Y = y,
                Reach = reach,
                Sweep = sweep,
                Life = seconds, Max = seconds,
                Follow = follow,
            });
        }

        public static void AddBeam(CombatContext context, float x1, float y1, float x2, float y2,
            float width, float life, byte r, byte gg, byte b, BeamVariantType variant,
            bool big = false, bool charged = false, string spritePath = null)
        {
            var constantDataContainer = GameRoot.Instance.ConstantDataContainer;
            if (context == null || context.Fx.BeamList.Count >= constantDataContainer.GetInt(ConstantType.EffectMaxBeams))
            {
                return;
            }
            context.Fx.BeamList.Add(new CombatBeam
            {
                Kind = BeamKind.Line,
                X1 = x1, Y1 = y1, X2 = x2, Y2 = y2,
                Width = width,
                Life = life, Max = life,
                R = r, G = gg, B = b,
                Variant = variant, Big = big, Charged = charged,
                SpritePath = spritePath,
            });
        }

        public static void AddBeamRay(CombatContext context, float x, float y, float angle, float length,
            float width, float life, byte r, byte gg, byte b, BeamVariantType variant,
            bool big = false, bool charged = false, string spritePath = null)
        {
            AddBeam(context, x, y,
                x + (float)Math.Cos(angle) * length,
                y + (float)Math.Sin(angle) * length,
                width, life, r, gg, b, variant, big, charged, spritePath);
        }

        public static void AddBeamSpine(CombatContext context, List<CombatSpinePoint> points, int count,
            float width, float life, byte r, byte gg, byte b, BeamVariantType variant,
            bool big = false, bool charged = false, string spritePath = null)
        {
            var constantDataContainer = GameRoot.Instance.ConstantDataContainer;
            if (context == null || count < 2 || context.Fx.BeamList.Count >= constantDataContainer.GetInt(ConstantType.EffectMaxBeams))
            {
                return;
            }
            var buffer = context.Fx.SpinePointList;
            if (buffer.Count + count > MaxSpinePoints)
            {
                return;
            }
            var start = buffer.Count;
            for(int i = 0; i < count; ++i)
            {
                buffer.Add(points[i]);
            }
            context.Fx.BeamList.Add(new CombatBeam
            {
                Kind = BeamKind.Spine,
                X1 = points[0].X, Y1 = points[0].Y,
                X2 = points[count - 1].X, Y2 = points[count - 1].Y,
                SpineStart = start, SpineCount = count,
                Width = width,
                Life = life, Max = life,
                R = r, G = gg, B = b,
                Variant = variant, Big = big, Charged = charged,
                SpritePath = spritePath,
            });
        }

        public static void AddBolt(CombatContext context, float x1, float y1, float x2, float y2,
            int segments, float jitterFraction, float width, float life,
            byte r, byte gg, byte b, BeamVariantType variant, string spritePath = null)
        {
            if (context == null || segments < 1)
            {
                return;
            }
            var dx = x2 - x1;
            var dy = y2 - y1;
            var len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len <= 0.0001f)
            {
                return;
            }
            var nx = -dy / len;
            var ny = dx / len;
            var amp = len * jitterFraction;

            var pts = context.Fx.BoltScratchList;
            pts.Clear();
            for(int i = 0; i <= segments; ++i)
            {
                var t = i / (float)segments;
                var edge = (i == 0 || i == segments) ? 0f : 1f;
                var j = (context.Rand01() - 0.5f) * 2f * amp * edge;
                pts.Add(new CombatSpinePoint { X = x1 + dx * t + nx * j, Y = y1 + dy * t + ny * j });
            }
            AddBeamSpine(context, pts, pts.Count, width, life, r, gg, b, variant, false, false, spritePath);
        }

        public static void Shake(CombatContext context, float amount)
        {
            if (context == null)
            {
                return;
            }
            if (amount > context.Fx.Shake)
            {
                context.Fx.Shake = amount;
            }
        }

        public static void Shake(CombatContext context, CombatShakeType type, float value = 0f)
        {
            if (context == null)
            {
                return;
            }
            context.Fx.ShakeRequestList.Add(new CombatShakeRequest { Type = type, Value = value });
        }

        public static void HeavyHit(CombatContext context)
        {
            if (context.Fx.HeavyHitCooldown > 0f)
            {
                return;
            }
            var constants = GameRoot.Instance.ConstantDataContainer;
            context.Fx.HeavyHitCooldown = constants.GetFloat(ConstantType.SkillHeavyHitInterval);
            context.Field.HitStopT = Math.Max(context.Field.HitStopT, constants.GetFloat(ConstantType.SkillHeavyHitStopSeconds));
            Shake(context, CombatShakeType.SkillHeavyHit);
        }

        public static void Flash(CombatContext context, float seconds)
        {
            if (context == null || seconds <= 0f)
            {
                return;
            }
            context.Fx.FlashSeconds = seconds;
            context.Fx.Flash = 1f;
        }

        public static void ClearField(CombatContext context)
        {
            if (context == null)
            {
                return;
            }

            var fx = context.Fx;
            fx.BeamList.Clear();
            fx.SpinePointList.Clear();
            fx.SpineKeptList.Clear();
            fx.BoltScratchList.Clear();
            fx.AnimList.Clear();
            fx.AnimCursor = 0;
            fx.PopList.Clear();
            fx.SwipeList.Clear();
            fx.FlipbookList.Clear();
            fx.EffectList.Clear();
            fx.EffectPointList.Clear();
            fx.UltimateItemList.Clear();
            fx.FoeItemList.Clear();
            fx.UltimatePointList.Clear();
            fx.UltimateDropList.Clear();
            fx.UltimateDropTimeList.Clear();
        }

        public static void Tick(CombatContext context, float dt)
        {
            if (context == null || dt <= 0f)
            {
                return;
            }
            context.Fx.FoeItemList.Clear();
            var bursts = context.Fx.WhiteBurstList;
            for(int i = bursts.Count - 1; i >= 0; --i)
            {
                var burst = bursts[i];
                burst.Age += dt;
                if (burst.Age >= burst.Seconds)
                {
                    bursts.RemoveAt(i);
                    continue;
                }
                bursts[i] = burst;
            }

            context.Fx.EffectList.Clear();
            context.Fx.EffectPointList.Clear();
            context.Fx.EffectSerial++;
            if (context.Fx.HeavyHitCooldown > 0f)
            {
                context.Fx.HeavyHitCooldown -= dt;
            }

            var beams = context.Fx.BeamList;
            var spine = context.Fx.SpinePointList;
            var kept = context.Fx.SpineKeptList;
            kept.Clear();
            var bw = 0;
            for(int i = 0; i < beams.Count; ++i)
            {
                var b = beams[i];
                b.Life -= dt;
                if (b.Life <= 0f)
                {
                    continue;
                }
                if (b.Kind == BeamKind.Spine)
                {
                    var moved = kept.Count;
                    for(int j = 0; j < b.SpineCount; ++j)
                    {
                        kept.Add(spine[b.SpineStart + j]);
                    }
                    b.SpineStart = moved;
                }
                beams[bw++] = b;
            }
            if (bw < beams.Count)
            {
                beams.RemoveRange(bw, beams.Count - bw);
            }
            spine.Clear();
            for(int i = 0; i < kept.Count; ++i)
            {
                spine.Add(kept[i]);
            }
            kept.Clear();

            var pops = context.Fx.PopList;
            var pw = 0;
            for(int i = 0; i < pops.Count; ++i)
            {
                var pop = pops[i];
                pop.Life -= dt;
                if (pop.Life > 0f)
                {
                    pops[pw++] = pop;
                }
            }
            if (pw < pops.Count)
            {
                pops.RemoveRange(pw, pops.Count - pw);
            }

            var swipes = context.Fx.SwipeList;
            var sw = 0;
            for(int i = 0; i < swipes.Count; ++i)
            {
                var swipe = swipes[i];
                swipe.Life -= dt;
                if (swipe.Life > 0f)
                {
                    swipes[sw++] = swipe;
                }
            }
            if (sw < swipes.Count)
            {
                swipes.RemoveRange(sw, swipes.Count - sw);
            }

            var books = context.Fx.FlipbookList;
            var keep = 0;
            for(int i = 0; i < books.Count; ++i)
            {
                var book = books[i];
                book.Age += dt;
                if (book.Done == false && book.Loop == false && book.Age - book.Delay >= book.FrameArray.Length / Math.Max(book.Fps, 0.01f))
                {
                    book.Done = true;
                }
                if (book.Done == false)
                {
                    books[keep++] = book;
                }
            }
            if (keep < books.Count)
            {
                books.RemoveRange(keep, books.Count - keep);
            }

            if (context.Fx.Shake > 0f)
            {
                context.Fx.Shake = Math.Max(0f, context.Fx.Shake - dt * 60f);
            }
        }
    }
}
