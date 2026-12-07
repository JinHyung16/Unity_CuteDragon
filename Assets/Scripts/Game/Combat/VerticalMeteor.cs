using System;
using System.Collections.Generic;
using Game.Core;
using Game.System;
using Game.DataLoader;
using Game.Utility;

namespace Game.Combat
{
    public static class VerticalMeteor
    {
        private static MeteorConfigData Config =>
            GameRoot.Instance.MeteorConfigDataContainer.Data;

        private const double EarlyEndRampSeconds = 0.3d;

        public static void Enter(CombatContext context)
        {
            var field = context.Field;
            var state = field.Meteor;
            field.TerrainList.Clear();
            field.TerrainNearList.Clear();
            state.AimList.Clear();
            state.EventOn = false;
            state.ClearZone();
            state.LastWave = -99;
        }

        public static bool OnWave(CombatContext context, int waveNumber)
        {
            var state = context.Field.Meteor;
            if (state.EventOn || state.ZoneOn)
            {
                return false;
            }
            var config = Config;
            if (context.Field.Stage < config.MeteorFromStage || waveNumber < config.MeteorFromWave)
            {
                return false;
            }
            if (waveNumber - state.LastWave < config.MeteorMinGapWaves)
            {
                return false;
            }
            if (RandomUtil.Value >= config.MeteorChance)
            {
                return false;
            }

            state.EventOn = true;
            state.EventFalling = false;
            state.EventT = config.MeteorWarnSeconds;
            state.EventDuration = (float)RandomUtil.Range((double)config.MeteorDurationMin, config.MeteorDurationMax);
            state.EventSpawnT = 0f;
            state.LastWave = waveNumber;
            CombatFx.Shake(context, CombatShakeType.MeteorShower);
            return true;
        }

        public static void ZoneStart(CombatContext context, StageMeteorWaveData data)
        {
            var meteorConfigData = GameRoot.Instance.MeteorConfigDataContainer.Data;
            var state = context.Field.Meteor;
            state.EventOn = false;
            state.ClearZone();
            state.ZoneOn = true;
            state.ZoneData = data;
            state.ZoneDuration = data.DurationSeconds;
            state.ZoneSpawnT = meteorConfigData.WaveMeteorWarnSeconds + 0.2f;
        }

        public static void Tick(CombatContext context, DamageSystem damage, float dt)
        {
            var field = context.Field;
            var config = Config;
            var alive = 0;
            var terrain = field.TerrainList;
            var hurry = field.Meteor.ZoneOn && field.Meteor.ZoneEarly;
            var hurrySpeed = config.MeteorEarlyEndFallSpeed;
            var hurryStep = (float)((double)hurrySpeed / EarlyEndRampSeconds * dt);
            for(int i = terrain.Count - 1; i >= 0; --i)
            {
                var rock = terrain[i];
                if (rock.Falling == false)
                {
                    continue;
                }
                if (rock.Dead)
                {
                    terrain.RemoveAt(i);
                    continue;
                }
                if (hurry)
                {
                    Hurry(rock, hurrySpeed, hurryStep);
                }
                rock.Y += rock.SpeedY * dt;
                rock.X += rock.SpeedX * dt;
                if (FieldWorld.Leaving(context, rock.X, rock.Y, rock.SpeedX, rock.SpeedY, rock.R * 2f))
                {
                    terrain.RemoveAt(i);
                    continue;
                }
                alive++;
            }

            var state = field.Meteor;
            AimTick(context, state, dt);
            alive += state.AimList.Count;
            if (state.ZoneOn && state.ZoneDone == false)
            {
                ZoneTick(context, state, alive, dt);
                return;
            }

            if (state.EventOn == false)
            {
                return;
            }
            state.EventT -= dt;
            if (state.EventFalling == false)
            {
                if (state.EventT <= 0f)
                {
                    state.EventFalling = true;
                    state.EventT = state.EventDuration;
                    state.EventSpawnT = 0f;
                }
                return;
            }
            if (state.EventT <= 0f)
            {
                state.EventOn = false;
                return;
            }
            state.EventSpawnT -= dt;
            if (state.EventSpawnT <= 0f && alive < config.MeteorMaxAlive)
            {
                Spawn(context, 0f);
                state.EventSpawnT = (float)RandomUtil.Range((double)config.MeteorSpawnGapMin, config.MeteorSpawnGapMax);
            }
        }

        private static void ZoneTick(CombatContext context, VerticalMeteorState state,
            int alive, float dt)
        {
            var meteorConfigData = GameRoot.Instance.MeteorConfigDataContainer.Data;
            var data = state.ZoneData;
            var stage = context.Field.Stage;
            state.ZoneT += dt;
            if (state.ZoneEnded == false)
            {
                if (state.ZoneT < state.ZoneDuration)
                {
                    state.ZoneSpawnT -= dt;
                    if (state.ZoneSpawnT <= 0f && alive < meteorConfigData.WaveMeteorMaxAlive)
                    {
                        Spawn(context,
                            meteorConfigData.WaveMeteorSpeedMultiplier * (1f + meteorConfigData.WaveMeteorSpeedMultiplierPerStage * (stage - 1)));
                        state.ZoneSpawned++;
                        var density = 1f - Math.Min(0.4f, meteorConfigData.WaveMeteorDensityPerStage * (stage - 1));
                        state.ZoneSpawnT = (float)RandomUtil.Range((double)data.SpawnGapMin, data.SpawnGapMax)
                            * density;
                    }
                }
                else
                {
                    state.ZoneEnded = true;
                }

                if (state.ZoneEnded == false
                    && state.ZoneT / state.ZoneDuration >= meteorConfigData.WaveMeteorEarlyFraction
                    && state.ZoneKilled >= meteorConfigData.WaveMeteorEarlyMinKill)
                {
                    state.ZoneEarly = true;
                    state.ZoneEnded = true;
                    state.AimList.RemoveAll(aim => aim.Shown == false);
                }
            }

            if (state.ZoneEnded == false)
            {
                return;
            }

            if (alive == 0)
            {
                state.ZoneDone = true;
            }
        }

        private static void Hurry(FieldRock rock, float hurrySpeed, float hurryStep)
        {
            var speed = (float)Math.Sqrt(rock.SpeedX * rock.SpeedX + rock.SpeedY * rock.SpeedY);
            if (speed <= 0f || speed >= hurrySpeed)
            {
                return;
            }
            var scale = Math.Min(hurrySpeed, speed + hurryStep) / speed;
            rock.SpeedX *= scale;
            rock.SpeedY *= scale;
        }

        private static void AimTick(CombatContext context, VerticalMeteorState state, float dt)
        {
            var aims = state.AimList;
            var player = context.PlayerState;
            var shown = 0;
            var i = 0;
            while (i < aims.Count)
            {
                var aim = aims[i];
                if (aim.Shown == false)
                {
                    if (shown >= MaxAims(context))
                    {
                        i++;
                        continue;
                    }
                    aim.Shown = true;
                }
                aim.T += dt;
                aim.Y = context.Field.CamY - CombatContext.VisibleHeight * 0.5f - aim.Rock.R;
                if (aim.Locked == false)
                {
                    var step = aim.FollowSpeed * dt;
                    aim.X += Math.Max(-step, Math.Min(step, player.X - aim.X));
                }
                if (aim.T < aim.TrackSeconds + aim.LockSeconds)
                {
                    shown++;
                    i++;
                    continue;
                }
                Launch(context, aim);
                aims.RemoveAt(i);
            }
        }

        private static void Launch(CombatContext context, MeteorAim aim)
        {
            var rock = aim.Rock;
            rock.X = rock.ImageX = aim.X;
            rock.Y = rock.ImageY = aim.Y;
            rock.SpeedX = 0f;
            rock.SpeedY = aim.Speed;
            context.Field.TerrainList.Add(rock);
        }

        private static int MaxAims(CombatContext context)
        {
            var meteorConfigData = GameRoot.Instance.MeteorConfigDataContainer.Data;
            return meteorConfigData.WaveMeteorAimMaxConcurrent;
        }

        public static void SpawnEndless(CombatContext context)
        {
            var rock = Spawn(context, 0f);
            var state = context.DungeonRun;
            if (rock == null || state == null || state.Rule.MeteorHpDoubleSeconds <= 0d)
            {
                return;
            }
            var growth = (float)(state.Rule.MeteorHpMultiplier * Math.Pow(2d, state.Elapsed / state.Rule.MeteorHpDoubleSeconds));
            rock.Hp *= growth;
            rock.MaxHp *= growth;
        }

        private static FieldRock Spawn(CombatContext context, float speedMultiplier)
        {
            var meteorConfigData = GameRoot.Instance.MeteorConfigDataContainer.Data;
            var config = Config;
            var field = context.Field;
            var stage = field.Stage;

            var radius = config.MeteorRadius;
            var speed = config.MeteorSpeed;
            var explosive = RandomUtil.Value < config.MeteorExplodeChance;
            var hp = (float)((config.MeteorHpSmallBase + config.MeteorHpSmallPerStage * stage) * (explosive ? 0.72d : 1d));
            if (speedMultiplier > 0f)
            {
                speed *= speedMultiplier;
            }

            var rock = new FieldRock
            {
                X = field.CamX + (float)RandomUtil.Range(-0.44d, 0.44d) * CombatContext.ViewW,
                R = radius,
                ColliderR = radius * config.MeteorColliderFraction,
                Falling = true,
                Explosive = explosive,
                Hp = hp,
                MaxHp = hp,
                ArtIndex = RandomUtil.RangeInclusive(1, 12),
                Rot = (float)RandomUtil.Range(0d, 6.283d),
                RotSpeed = (float)RandomUtil.Range(-0.0042d, 0.0042d),
                Seed = (float)RandomUtil.Range(0d, 6.283d),
            };
            if (explosive == false)
            {
                rock.SplitId = config.MeteorSplitId;
                rock.SplitLeft = CombatSplit.RollDepth(CombatSplit.Data(rock.SplitId));
            }

            var top = field.CamY - CombatContext.VisibleHeight * 0.5f - radius;
            field.Meteor.AimList.Add(new MeteorAim
            {
                Rock = rock,
                X = rock.X,
                Y = top,
                Speed = speed * meteorConfigData.WaveMeteorLaunchSpeedMultiplier,
                TrackSeconds = meteorConfigData.WaveMeteorAimTrackSeconds,
                LockSeconds = meteorConfigData.WaveMeteorAimLockSeconds,
                FollowSpeed = meteorConfigData.WaveMeteorAimFollowSpeed,
            });
            return rock;
        }

        public static void PlayerHit(CombatContext context, DamageSystem damage, float dt)
        {
            var near = context.Field.TerrainNearList;
            if (near.Count == 0)
            {
                return;
            }
            var player = context.PlayerState;
            for(int i = 0; i < near.Count; ++i)
            {
                var rock = near[i];
                if (rock.Falling == false || rock.Dead)
                {
                    continue;
                }
                if (CombatCollision.TouchesElpis(context, rock.ImageX, rock.ImageY, rock.ColliderR) == false
                    || damage.ElpisHittable() == false)
                {
                    continue;
                }
                if (DungeonChallenge.Active(context))
                {
                    damage.HitPlayerRatio((float)context.DungeonRun.Rule.PressureDamageRatio);
                }
                else
                {
                    damage.HitPlayer(PlayerHitType.Body, false);
                }
                CombatFx.Shake(context, CombatShakeType.MeteorHit);
                return;
            }
        }

        public static void OnDestroy(CombatContext context, FieldRock rock)
        {
            if (rock.Falling == false)
            {
                return;
            }
            var state = context.Field.Meteor;
            if (state.ZoneOn && state.ZoneDone == false)
            {
                state.ZoneKilled++;
            }
            if (rock.Piece == false)
            {
                DungeonChallenge.OnMeteorBroken(context);
            }
            if (rock.SplitLeft <= 0)
            {
                return;
            }

            var config = Config;
            var split = CombatSplit.Data(rock.SplitId);
            var baseX = rock.ImageX;
            var baseY = rock.ImageY;
            var radius = rock.R * split.RadiusMultiplier;
            var hp = (float)((double)rock.MaxHp * split.HpMultiplier);
            var goldScale = (float)((double)rock.GoldScale * split.GoldMultiplier);
            var speedY = (float)CombatSplit.PieceSpeedY(split, rock.SpeedY);
            for(int i = 0; i < split.PieceCount; ++i)
            {
                var angle = CombatSplit.PieceAngle(split, i);
                context.Field.TerrainList.Add(new FieldRock
                {
                    X = baseX + (float)(Math.Cos(angle) * rock.R * 0.55d),
                    Y = baseY + (float)(Math.Sin(angle) * rock.R * 0.55d),
                    R = radius,
                    ColliderR = radius * config.MeteorColliderFraction,
                    Falling = true,
                    SpeedY = speedY,
                    SpeedX = (float)CombatSplit.PieceSpeedX(split, i),
                    Hp = hp,
                    MaxHp = hp,
                    ArtIndex = rock.ArtIndex,
                    Rot = (float)RandomUtil.Range(0d, 6.283d),
                    RotSpeed = (float)RandomUtil.Range(-0.006d, 0.006d),
                    Seed = rock.Seed,
                    SplitId = rock.SplitId,
                    SplitLeft = rock.SplitLeft - 1,
                    GoldScale = goldScale,
                    Piece = true,
                });
            }
        }
    }
}
