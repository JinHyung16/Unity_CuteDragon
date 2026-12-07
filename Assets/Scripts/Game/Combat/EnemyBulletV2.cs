using System;
using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using Game.Utility;

namespace Game.Combat
{
    public static class EnemyBulletV2
    {
        private static readonly List<EnemyShot> _armorList = new List<EnemyShot>(8);

        public static IReadOnlyList<EnemyShot> ArmorShotList => _armorList;

        private static EnemySpecialAttackData Special(EnemySpecialAttackType type) => GameRoot.Instance.EnemySpecialAttackDataContainer.Get(type);

        public static int GradeOf(Enemy e)
        {
            if (e == null || e.Charger)
            {
                return 0;
            }
            if (e.Type == EnemyType.LegionBoss || e.Type == EnemyType.Boss)
            {
                return 0;
            }
            return GameRoot.Instance.EnemyDataContainer.Get(e.Type).BulletGrade;
        }

        public static bool IsV2(Enemy e)
        {
            return GradeOf(e) > 0;
        }

        public static EnemyBulletGradeData SpiritGradeData(Enemy e)
        {
            var grade = GradeOf(e);
            return grade > 0 ? GameRoot.Instance.EnemyBulletGradeDataContainer.Get(grade) : null;
        }

        public static float ShotSpeed(CombatContext context, Enemy e)
        {
            var enemyConfigData = GameRoot.Instance.EnemyConfigDataContainer.Data;
            return enemyConfigData.BulletSpeed * context.EnemyRules.ShotSpeedMul * SlowOf(e);
        }

        public static float SlowOf(Enemy e)
        {
            return e.SlowT > 0f ? e.SlowFactor : 1f;
        }

        public static bool IsSpecialOpen(CombatContext context)
        {
            var enemyConfigData = GameRoot.Instance.EnemyConfigDataContainer.Data;
            var stage = context.Field.Stage;
            if (stage == enemyConfigData.BulletSpecialFromStage)
            {
                return context.Chart.VertWaveN == enemyConfigData.BulletSpecialIntroPhaseNumber;
            }
            return stage > enemyConfigData.BulletSpecialFromStage;
        }

        public static EnemyBulletGradeData Ready(Enemy e)
        {
            var enemyConfigData = GameRoot.Instance.EnemyConfigDataContainer.Data;
            var data = SpiritGradeData(e);
            if (data == null || enemyConfigData.BulletEnabled == false)
            {
                return null;
            }
            if (e.SpecialCooldown < 0f)
            {
                e.SpecialCooldown = enemyConfigData.BulletFirstDelay + (float)(RandomUtil.Value * enemyConfigData.BulletFirstDelayVariance);
                return null;
            }
            return e.SpecialCooldown <= 0f ? data : null;
        }

        public static void Arm(Enemy e, EnemyBulletGradeData data)
        {
            var enemyConfigData = GameRoot.Instance.EnemyConfigDataContainer.Data;
            e.SpecialCooldown = (float)(data.SpecialCooldown * enemyConfigData.BulletCooldownMultiplier
                                        * (0.85 + RandomUtil.Value * 0.4));
        }

        public static void Fire(CombatContext context, Enemy e, float aim, EnemyBulletGradeData data)
        {
            var enemyConfigData = GameRoot.Instance.EnemyConfigDataContainer.Data;
            var size = enemyConfigData.BulletSpecialSizeMultiplier;
            var ca = (float)Math.Cos(aim);
            var sa = (float)Math.Sin(aim);
            var sx = e.X + ca * (e.R + 4f);
            var sy = e.Y + sa * (e.R + 4f);

            switch (data.SpecialAttackType)
            {
                case EnemySpecialAttackType.Warn:
                {
                    context.EnemyWarnMarkList.Add(new EnemyWarnMark
                    {
                        Enemy = e, X = e.X, Y = e.Y, Time = Special(EnemySpecialAttackType.Warn).WarnSeconds, Duration = Special(EnemySpecialAttackType.Warn).WarnSeconds,
                        Angle = aim, Radius = Special(EnemySpecialAttackType.Warn).BulletRadius * enemyConfigData.BulletSpecialSizeMultiplier,
                    });
                    context.PendingEnemyShotList.Add(new EnemyShotDelayed
                    {
                        Enemy = e, Time = Special(EnemySpecialAttackType.Warn).WarnSeconds, Angle = aim,
                        Grade = data, Kind = EnemySpecialAttackType.Warn,
                    });
                    break;
                }
                case EnemySpecialAttackType.ElectroMagneticPulse:
                {
                    var speed = ShotSpeed(context, e) * Special(EnemySpecialAttackType.ElectroMagneticPulse).SpeedMultiplier;
                    var shot = New(context, e, data, sx, sy, ca * speed, sa * speed,
                        Special(EnemySpecialAttackType.ElectroMagneticPulse).BulletRadius * size, enemyConfigData.BulletSpecialLifeSeconds);
                    if (shot == null)
                    {
                        return;
                    }
                    shot.Behavior = EnemyShotBehaviorType.ElectroMagneticPulse;
                    shot.Fuse = Special(EnemySpecialAttackType.ElectroMagneticPulse).TravelDistance / speed;
                    shot.FuseStart = shot.Fuse;
                    shot.BlastRadius = Special(EnemySpecialAttackType.ElectroMagneticPulse).Radius;
                    break;
                }
                case EnemySpecialAttackType.Missile:
                {
                    var speed = ShotSpeed(context, e) * Special(EnemySpecialAttackType.Missile).SpeedStart;
                    var shot = New(context, e, data, sx, sy, ca * speed, sa * speed,
                        Special(EnemySpecialAttackType.Missile).BulletRadius * size, enemyConfigData.BulletSpecialLifeSeconds);
                    if (shot == null)
                    {
                        return;
                    }
                    shot.Homing = true;
                    shot.HomeT = Special(EnemySpecialAttackType.Missile).HomeSeconds;
                    shot.Turn = Special(EnemySpecialAttackType.Missile).TurnRate;
                    shot.Behavior = EnemyShotBehaviorType.Accelerate;
                    shot.Acceleration = Special(EnemySpecialAttackType.Missile).Acceleration;
                    shot.SpeedMax = ShotSpeed(context, e) * Special(EnemySpecialAttackType.Missile).SpeedMax;
                    break;
                }
                case EnemySpecialAttackType.Curtain:
                {
                    var speed = ShotSpeed(context, e) * Special(EnemySpecialAttackType.Curtain).SpeedMultiplier;
                    var shot = New(context, e, data, sx, sy, ca * speed, sa * speed,
                        Special(EnemySpecialAttackType.Curtain).BulletRadius * size, enemyConfigData.BulletSpecialLifeSeconds);
                    if (shot == null)
                    {
                        return;
                    }
                    shot.Behavior = EnemyShotBehaviorType.Split;
                    shot.Fuse = Special(EnemySpecialAttackType.Curtain).TravelDistance / speed;
                    shot.FuseStart = shot.Fuse;
                    shot.SplitCount = Special(EnemySpecialAttackType.Curtain).Count;
                    shot.SplitSpread = Special(EnemySpecialAttackType.Curtain).Arc;
                    shot.SplitSpeed = ShotSpeed(context, e) * Special(EnemySpecialAttackType.Curtain).BurstSpeedMultiplier;
                    shot.SplitRadius = Special(EnemySpecialAttackType.Curtain).BurstRadius * size;
                    shot.SplitSprite = data.NormalSpriteType;
                    break;
                }
                case EnemySpecialAttackType.Armor:
                {
                    var speed = ShotSpeed(context, e) * Special(EnemySpecialAttackType.Armor).SpeedMultiplier;
                    var shot = New(context, e, data, sx, sy, ca * speed, sa * speed,
                        Special(EnemySpecialAttackType.Armor).BulletRadius * size, enemyConfigData.BulletSpecialLifeSeconds);
                    if (shot == null)
                    {
                        return;
                    }
                    shot.Shield = Special(EnemySpecialAttackType.Armor).ShieldBlockCount;
                    shot.ShieldMax = Special(EnemySpecialAttackType.Armor).ShieldBlockCount;
                    break;
                }
            }
        }

        public static void Tick(CombatContext context, float dt)
        {
            var enemies = context.EnemyList;
            for(int i = 0; i < enemies.Count; ++i)
            {
                var e = enemies[i];
                if (e.Dead || e.SpecialCooldown <= 0f)
                {
                    continue;
                }
                e.SpecialCooldown -= dt;
            }

            var queue = context.PendingEnemyShotList;
            for(int i = queue.Count - 1; i >= 0; --i)
            {
                var q = queue[i];
                if (q.Enemy != null && q.Enemy.Dead)
                {
                    queue.RemoveAt(i);
                    continue;
                }
                q.Time -= dt;
                if (q.Time > 0f)
                {
                    queue[i] = q;
                    continue;
                }
                queue.RemoveAt(i);
                Release(context, q);
            }

            var marks = context.EnemyWarnMarkList;
            for(int i = marks.Count - 1; i >= 0; --i)
            {
                var w = marks[i];
                w.Time -= dt;
                if (w.Enemy != null && w.Enemy.Dead == false)
                {
                    w.X = w.Enemy.X;
                    w.Y = w.Enemy.Y;
                }
                if (w.Time <= 0f || (w.Enemy != null && w.Enemy.Dead))
                {
                    marks.RemoveAt(i);
                    continue;
                }
                marks[i] = w;
            }

            _armorList.Clear();
            var shots = context.EnemyShotList;
            for(int i = 0; i < shots.Count; ++i)
            {
                var fs = shots[i];
                if (fs.Removed == false && fs.ShieldMax > 0)
                {
                    _armorList.Add(fs);
                }
            }
        }

        private static void Release(CombatContext context, EnemyShotDelayed q)
        {
            var enemyConfigData = GameRoot.Instance.EnemyConfigDataContainer.Data;
            var e = q.Enemy;
            if (e == null || e.Dead || context.Over)
            {
                return;
            }
            var ca = (float)Math.Cos(q.Angle);
            var sa = (float)Math.Sin(q.Angle);
            var speed = ShotSpeed(context, e) * Special(EnemySpecialAttackType.Warn).SpeedMultiplier;
            New(context, e, q.Grade, e.X + ca * (e.R + 4f), e.Y + sa * (e.R + 4f),
                ca * speed, sa * speed, Special(EnemySpecialAttackType.Warn).BulletRadius * enemyConfigData.BulletSpecialSizeMultiplier,
                enemyConfigData.BulletSpecialLifeSeconds);
        }

        public static bool ArmorHit(CombatContext context, float px, float py, float pr)
        {
            for(int i = 0; i < _armorList.Count; ++i)
            {
                var fs = _armorList[i];
                if (fs.Removed)
                {
                    continue;
                }
                var data = EnemyShotSprites.Data(fs.Sprite);
                var scale = data != null ? data.Scale : 6.8f;
                var shieldR = fs.R * scale * Special(EnemySpecialAttackType.Armor).ShieldRadiusFraction;
                if (CombatCollision.Circle(fs.X, fs.Y, shieldR, px, py, pr) == false)
                {
                    continue;
                }

                fs.ShieldHit++;
                fs.ShieldAngle = (float)Math.Atan2(py - fs.Y, px - fs.X);
                if (fs.Shield > 0)
                {
                    fs.Shield--;
                }
                else
                {
                    fs.Removed = true;
                    CombatFx.Shake(context, CombatShakeType.EnemyArmorBreak);
                }
                return true;
            }
            return false;
        }

        private static EnemyShot New(CombatContext context, Enemy e, EnemyBulletGradeData data,
            float x, float y, float vx, float vy, float radius, float life)
        {
            if (context.EnemyShotList.Count > CombatContext.EnemyShotCap)
            {
                return null;
            }
            var shot = context.Pools.EnemyShots.Get();
            shot.DamageScale = SkillStatus.AttackScale(e);
            shot.X = x;
            shot.Y = y;
            shot.Vx = vx;
            shot.Vy = vy;
            shot.R = radius;
            shot.Life = life;
            shot.FromBoss = e.Rank != EnemyRankType.Normal;
            EnemyShotSprites.Apply(shot, data.SpecialSpriteType);
            context.AddEnemyShot(shot);
            return shot;
        }
    }
}
