using System;
using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using Game.System;
using Game.Utility;

namespace Game.Combat
{
    public static class FieldTerrain
    {
        public const float NearRange = 2900f;

        public const float LosColliderFraction = 0.92f;

        public static void RefreshNear(CombatContext context)
        {
            var field = context.Field;
            var terrainNear = field.TerrainNearList;
            terrainNear.Clear();

            var cx = field.CamX;
            var cy = field.CamY;
            var w = field.Width;
            var h = field.Height;

            var terrain = field.TerrainList;
            for(int i = 0; i < terrain.Count; ++i)
            {
                var o = terrain[i];
                if (o.Dead)
                {
                    continue;
                }
                var ix = o.X + (float)JsMath.Round((cx - o.X) / w) * w;
                var iy = o.Y + (float)JsMath.Round((cy - o.Y) / h) * h;
                var dx = ix - cx;
                var dy = iy - cy;
                var rr = NearRange + o.R;
                if (dx * dx + dy * dy < rr * rr)
                {
                    o.ImageX = ix;
                    o.ImageY = iy;
                    terrainNear.Add(o);
                }
            }
        }

        public static void Push(CombatContext context, ref float x, ref float y, float radius)
        {
            var terrainNear = context.Field.TerrainNearList;
            for(int i = 0; i < terrainNear.Count; ++i)
            {
                var k = terrainNear[i];
                if (k.Dead)
                {
                    continue;
                }
                var dx = x - k.ImageX;
                var dy = y - k.ImageY;
                var rr = k.ColliderR + radius;
                var d2 = dx * dx + dy * dy;
                if (d2 >= rr * rr)
                {
                    continue;
                }
                if (d2 == 0f)
                {
                    x = k.ImageX + rr;
                    continue;
                }
                var d = (float)Math.Sqrt(d2);
                x = k.ImageX + dx / d * rr;
                y = k.ImageY + dy / d * rr;
            }
        }

        public static bool LineClear(List<FieldRock> occluders, float x1, float y1, float x2, float y2)
        {
            var dx = x2 - x1;
            var dy = y2 - y1;
            var len2 = dx * dx + dy * dy;
            if (len2 == 0f)
            {
                len2 = 1f;
            }
            for(int i = 0; i < occluders.Count; ++i)
            {
                var k = occluders[i];
                if (k.Dead)
                {
                    continue;
                }
                var cr = k.ColliderR * LosColliderFraction;
                var fx = k.ImageX - x1;
                var fy = k.ImageY - y1;
                var t = (fx * dx + fy * dy) / len2;
                if (t < 0f)
                {
                    t = 0f;
                }
                else if (t > 1f)
                {
                    t = 1f;
                }
                var px = fx - dx * t;
                var py = fy - dy * t;
                if (px * px + py * py < cr * cr)
                {
                    return false;
                }
            }
            return true;
        }

        public static FieldRock BlockProjectile(CombatContext context, float x, float y, float radius, float damage, bool noDamage)
        {
            var terrainNear = context.Field.TerrainNearList;
            for(int i = 0; i < terrainNear.Count; ++i)
            {
                var k = terrainNear[i];
                if (k.Dead)
                {
                    continue;
                }
                if (CombatCollision.Circle(x, y, radius, k.ImageX, k.ImageY, k.ColliderR))
                {
                    if (noDamage == false)
                    {
                        Hit(context, k, damage);
                    }
                    return k;
                }
            }
            return null;
        }

        public static void Hit(CombatContext context, FieldRock rock, float damage)
        {
            if (rock.Dead)
            {
                return;
            }
            rock.Hp -= damage;
            rock.FlashT = context.Time + GameRoot.Instance.CombatGlowStyleDataContainer.Data.MeteorHitSeconds;
            if (rock.Hp <= 0f)
            {
                Destroy(context, rock);
            }
        }

        public static void Destroy(CombatContext context, FieldRock rock)
        {
            var terrainConfigData = GameRoot.Instance.TerrainConfigDataContainer.Data;
            if (rock.Dead)
            {
                return;
            }
            rock.Dead = true;

            var field = context.Field;
            var x = rock.ImageX;
            var y = rock.ImageY;

            var gold = JsMath.Round((terrainConfigData.SmallGoldBase + terrainConfigData.SmallGoldPerStage * field.Stage) * (double)rock.GoldScale);
            context.Run.Gold += gold;
            var debrisRadius = rock.ColliderR > 0f ? rock.ColliderR : rock.R;
            CombatFx.AddDeathCloud(context, x, y,
                Math.Max(MeteorBombMinRadius, debrisRadius * MeteorBombScale));

            if (rock.Explosive)
            {
                var damage = terrainConfigData.ExplosiveDamageBase + terrainConfigData.ExplosiveDamagePerStage * field.Stage;
                field.TerrainChainList.Add(new FieldChainBlast
                {
                    X = x,
                    Y = y,
                    T = terrainConfigData.ExplosiveChainDelay,
                    R = terrainConfigData.ExplosiveRadius,
                    Damage = (float)JsMath.Round(damage),
                });
            }

            VerticalMeteor.OnDestroy(context, rock);
        }

        private const float MeteorBombMinRadius = 30f;

        private const float MeteorBombScale = 0.9f;

        public static void ChainTick(CombatContext context, DamageSystem damageSystem, float dt)
        {
            var chain = context.Field.TerrainChainList;
            for(int i = chain.Count - 1; i >= 0; --i)
            {
                var c = chain[i];
                c.T -= dt;
                if (c.T > 0f)
                {
                    continue;
                }
                chain.RemoveAt(i);
                CombatFx.Shake(context, CombatShakeType.TerrainChainBlast);
                damageSystem.DoSplash(c.X, c.Y, c.R, c.Damage, -1, Localization.GetString(LocalKey.Banner_ChainDetonation));
            }
        }
    }
}
