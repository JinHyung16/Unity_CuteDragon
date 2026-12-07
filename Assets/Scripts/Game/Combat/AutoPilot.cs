using System;
using Game.Core;

namespace Game.Combat
{
    public static class AutoPilot
    {
        private const int DirectionCount = 16;

        private const float Lookahead = 0.5f;

        private const float ShotMargin = 26f;

        private const float BodyMargin = 34f;

        private const float WarnMargin = 40f;

        private const float HoldBonus = 40f;

        private const float AimWeightX = 0.9f;

        private const float AimWeightY = 0.6f;

        private const float DangerWeight = 100000f;

        private const float EdgeInset = 90f;

        private static readonly float[] ProbeTimeArray = { 0.1f, 0.2f, 0.3f, 0.45f, 0.6f, 0.8f, 1.0f };

        private static float _lastX;

        private static float _lastY;

        public static void Reset()
        {
            _lastX = 0f;
            _lastY = 0f;
        }

        public static void Steer(CombatContext context, float speed, out float moveX, out float moveY)
        {
            var player = context.PlayerState;
            var reach = CombatCollision.ElpisRadius(context);
            var step = Math.Max(24f, speed * Lookahead);
            Bounds(context, out var left, out var right, out var top, out var bottom);
            AimPoint(context, left, right, top, bottom, out var aimX, out var aimY);

            var bestScore = float.MaxValue;
            var bestX = 0f;
            var bestY = 0f;
            for(int i = -1; i < DirectionCount; ++i)
            {
                float dx = 0f;
                float dy = 0f;
                if (i >= 0)
                {
                    var angle = i * (float)(Math.PI * 2.0 / DirectionCount);
                    dx = (float)Math.Cos(angle);
                    dy = (float)Math.Sin(angle);
                }
                var cx = Clamp(player.X + dx * step, left, right);
                var cy = Clamp(player.Y + dy * step, top, bottom);
                var danger = Danger(context, player.X, player.Y, cx, cy, speed, reach);
                var aim = Math.Abs(cx - aimX) * AimWeightX + Math.Abs(cy - aimY) * AimWeightY;
                var score = danger * DangerWeight + aim;
                if (i < 0)
                {
                    score -= HoldBonus;
                }
                else
                {
                    score -= (dx * _lastX + dy * _lastY) * HoldBonus * 0.5f;
                }
                if (score < bestScore)
                {
                    bestScore = score;
                    bestX = dx;
                    bestY = dy;
                }
            }

            var aimGap = Math.Abs(player.X - aimX) + Math.Abs(player.Y - aimY);
            if (bestX == 0f && bestY == 0f && aimGap < 6f)
            {
                moveX = 0f;
                moveY = 0f;
                _lastX = _lastY = 0f;
                return;
            }
            _lastX = bestX;
            _lastY = bestY;
            moveX = bestX;
            moveY = bestY;
        }

        private static void Bounds(CombatContext context, out float left, out float right, out float top, out float bottom)
        {
            var field = context.Field;
            if (field.On && field.BossCamActive)
            {
                left = field.BossCamX - FieldWorld.PlayerReach + EdgeInset;
                right = field.BossCamX + FieldWorld.PlayerReach - EdgeInset;
                top = field.BossCamY - CombatContext.ViewH * 0.5f + EdgeInset;
                bottom = field.BossCamY + CombatContext.ViewH * 0.5f - EdgeInset;
                return;
            }
            var margin = GameRoot.Instance.CombatConfigDataContainer.Data.PlayerEdgeMargin;
            left = margin;
            right = CombatContext.ViewW - margin;
            top = margin;
            bottom = CombatContext.ViewH - margin;
        }

        private static void AimPoint(CombatContext context, float left, float right, float top, float bottom,
            out float aimX, out float aimY)
        {
            var player = context.PlayerState;
            var target = Target(context);
            aimY = top + (bottom - top) * 0.78f;
            if (target == null)
            {
                aimX = RockAim(context, left, right, player.X, player.Y);
                return;
            }
            aimX = Clamp(target.X, left, right);
            if (target.Y > aimY - 160f)
            {
                aimY = Math.Min(bottom, target.Y + 160f);
            }
        }

        private static float RockAim(CombatContext context, float left, float right, float x, float y)
        {
            FieldRock best = null;
            var bestGap = float.MaxValue;
            var rocks = context.Field.TerrainNearList;
            for(int i = 0; i < rocks.Count; ++i)
            {
                var rock = rocks[i];
                if (rock.Falling == false || rock.Dead)
                {
                    continue;
                }
                var gap = y - rock.ImageY;
                if (gap > 0f && gap < bestGap)
                {
                    bestGap = gap;
                    best = rock;
                }
            }
            return best == null ? x : Clamp(best.ImageX, left, right);
        }

        private static Enemy Target(CombatContext context)
        {
            Enemy best = null;
            var bestScore = float.MaxValue;
            var player = context.PlayerState;
            var enemies = context.EnemyList;
            for(int i = 0; i < enemies.Count; ++i)
            {
                var enemy = enemies[i];
                if (enemy.Dead || enemy.Invuln)
                {
                    continue;
                }
                var dx = enemy.X - player.X;
                var dy = enemy.Y - player.Y;
                var score = dx * dx + dy * dy;
                if (enemy.SoloBoss || enemy.LegionBoss != null || enemy.Elite != null)
                {
                    score *= 0.25f;
                }
                if (score < bestScore)
                {
                    bestScore = score;
                    best = enemy;
                }
            }
            return best;
        }

        private static float Danger(CombatContext context, float fromX, float fromY, float x, float y, float speed, float reach)
        {
            var danger = 0f;
            var midX = (fromX + x) * 0.5f;
            var midY = (fromY + y) * 0.5f;
            var legX = x - fromX;
            var legY = y - fromY;
            var leg = (float)Math.Sqrt(legX * legX + legY * legY);

            var shots = context.EnemyShotList;
            for(int i = 0; i < shots.Count; ++i)
            {
                var shot = shots[i];
                if (shot.Removed)
                {
                    continue;
                }
                var need = shot.R + reach + ShotMargin;
                for(int p = 0; p < ProbeTimeArray.Length; ++p)
                {
                    var t = ProbeTimeArray[p];
                    var travelled = Math.Min(leg, speed * t);
                    var along = leg > 0f ? travelled / leg : 0f;
                    var px = fromX + legX * along;
                    var py = fromY + legY * along;
                    var sx = shot.X + shot.Vx * t;
                    var sy = shot.Y + shot.Vy * t;
                    var weight = 1.2f - t * 0.7f;
                    danger += Near(px, py, sx, sy, need) * weight;
                }
            }

            var enemies = context.EnemyList;
            for(int i = 0; i < enemies.Count; ++i)
            {
                var enemy = enemies[i];
                if (enemy.Dead)
                {
                    continue;
                }
                var need = enemy.R + reach + BodyMargin;
                danger += Near(x, y, enemy.X, enemy.Y, need) * 1.5f;
                danger += Near(midX, midY, enemy.X, enemy.Y, need) * 0.75f;
            }

            var telegraphs = context.DivisionBossTelegraphList;
            for(int i = 0; i < telegraphs.Count; ++i)
            {
                var telegraph = telegraphs[i];
                if (telegraph.Kind == DivisionBossTelegraphType.Zone)
                {
                    danger += Near(x, y, telegraph.X0, telegraph.Y0, telegraph.Radius + reach + WarnMargin) * 2f;
                    continue;
                }
                var gap = SegmentDistance(x, y, telegraph.X0, telegraph.Y0, telegraph.X1, telegraph.Y1);
                var needWarn = telegraph.Width * 0.5f + reach + WarnMargin;
                if (gap < needWarn)
                {
                    danger += 2f * (1f - gap / needWarn) + 0.5f;
                }
            }

            var rocks = context.Field.TerrainNearList;
            for(int i = 0; i < rocks.Count; ++i)
            {
                var rock = rocks[i];
                if (rock.Falling == false || rock.Dead)
                {
                    continue;
                }
                var need = rock.ColliderR + reach + ShotMargin;
                for(int p = 0; p < ProbeTimeArray.Length; ++p)
                {
                    var t = ProbeTimeArray[p];
                    var travelled = Math.Min(leg, speed * t);
                    var along = leg > 0f ? travelled / leg : 0f;
                    var px = fromX + legX * along;
                    var py = fromY + legY * along;
                    danger += Near(px, py, rock.ImageX + rock.SpeedX * t, rock.ImageY + rock.SpeedY * t, need) * (1.2f - t * 0.7f);
                }
            }

            var aims = context.Field.Meteor.AimList;
            for(int i = 0; i < aims.Count; ++i)
            {
                var aim = aims[i];
                if (aim.Shown == false || aim.Locked == false)
                {
                    continue;
                }
                var gap = SegmentDistance(x, y, aim.X, aim.Y, aim.X, aim.Y + CombatContext.ViewH * 2f);
                var needAim = aim.Rock.ColliderR + reach + WarnMargin;
                if (gap < needAim)
                {
                    danger += 1.5f * (1f - gap / needAim) + 0.5f;
                }
            }

            var marks = context.EnemyWarnMarkList;
            for(int i = 0; i < marks.Count; ++i)
            {
                danger += Near(x, y, marks[i].X, marks[i].Y, marks[i].Radius + reach + WarnMargin) * 2f;
            }
            return danger;
        }

        private static float Near(float x, float y, float ox, float oy, float need)
        {
            var dx = x - ox;
            var dy = y - oy;
            var sq = dx * dx + dy * dy;
            if (sq >= need * need)
            {
                return 0f;
            }
            return 1f - (float)Math.Sqrt(sq) / need + 0.5f;
        }

        private static float SegmentDistance(float px, float py, float ax, float ay, float bx, float by)
        {
            var abx = bx - ax;
            var aby = by - ay;
            var lengthSq = abx * abx + aby * aby;
            var t = lengthSq <= 0f ? 0f : Clamp(((px - ax) * abx + (py - ay) * aby) / lengthSq, 0f, 1f);
            var dx = px - (ax + abx * t);
            var dy = py - (ay + aby * t);
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        private static float Clamp(float value, float min, float max)
        {
            return value < min ? min : value > max ? max : value;
        }
    }
}
