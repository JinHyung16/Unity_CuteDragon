using System;
using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using Game.System;
using Game.Utility;

namespace Game.Combat
{
    public class DamageSystem
    {
        public static float DevDamageMultiplier;

        private CombatContext _context;


        public event Action<Enemy> OnEnemyKilled;

        public Func<bool> IsPlayerInvulnerable;

        public Func<float> ElpisWeaponMultiplier;

        public DamageSystem(CombatContext context)
        {
            _context = context;
        }

        public float HurtEnemy(Enemy enemy, float dmg, int pen, string src, bool crit = false, bool elpis = false)
        {
            var elpisWeapon = ElpisWeaponMultiplier != null ? ElpisWeaponMultiplier() : 1f;
            var dealt = Hurt(enemy, dmg, elpisWeapon, pen, src, crit, elpis);
            if (dealt > 0f && enemy.Hp > 0f)
            {
                GameManager.Instance.SoundMgr.PlaySoundEffect(SoundEffectType.EnemyHit);
            }
            return dealt;
        }

        public float HurtEnemyByElpis(Enemy enemy, float dmg, int pen, string src)
        {
            return Hurt(enemy, dmg, 1f, pen, src, false, true);
        }

        public float HurtEnemyOverTime(Enemy enemy, float dmg, int pen, string src)
        {
            var elpisWeapon = ElpisWeaponMultiplier != null ? ElpisWeaponMultiplier() : 1f;
            return Hurt(enemy, dmg, elpisWeapon, pen, src, false, false, true, true);
        }

        public float HurtEnemyByBurn(Enemy enemy, float dmg, string src)
        {
            var log = _context.DamageLog;
            var branch = log.Branch;
            log.Branch = "BurnTick";
            var dealt = Hurt(enemy, dmg, 1f, 999, src, false, false, false);
            log.Branch = branch;
            return dealt;
        }

        private static double ExclusiveDamage(StatSnapshot stats, AugmentKindType card)
        {
            var owner = ExclusiveWeapons.ElpisOf(card);
            if (owner == 0)
            {
                return 0.0;
            }
            var element = GameManager.Instance.ElpisMgr.ElementOf(owner);
            return stats.ExclusiveSkillDamageRate + stats.ElementExclusiveSkillDamageRateArray[(int)element];
        }

        private float Hurt(Enemy enemy, float dmg, float weaponMultiplier, int pen, string src, bool crit, bool elpis,
            bool effects = true, bool sustained = false)
        {
            var context = _context;
            if (enemy.Invuln)
            {
                return 0f;
            }

            var skill = CombatSkills.BySource(context, src);
            var element = skill != null ? skill.Data.ElementType : context.PlayerState.Element;
            var enhance = GameManager.Instance.ElementEnhanceMgr;
            var stats = context.Stats;
            dmg *= (float)(1.0 + enhance.DamageRate(element) + (skill != null ? enhance.SkillDamageRate(skill.BaseData.Id) : 0.0)
                + stats.ElementDamageRateArray[(int)element]);
            if (skill != null)
            {
                stats.KindTypeSkillDamageRateDict.TryGetValue(skill.Card, out var specific);
                dmg *= (float)(1.0 + specific + stats.SkillDamage
                    + (element != ElementType.None && element == context.PlayerState.Element ? stats.ElementSkillDamage : 0.0)
                    + ExclusiveDamage(stats, skill.Card));
            }
            if (enemy.Elite != null || enemy.LegionBoss != null)
            {
                dmg *= (float)(1.0 + stats.EliteBossDamage);
            }
            dmg *= CoreSetEffects.DamageScale(context, enemy);
            if (enemy.Elite == null && enemy.LegionBoss == null && enemy.Type != EnemyType.Boss)
            {
                dmg *= (float)(1.0 + stats.NormalEnemyDamage);
            }

            var side = CombatSquad.SideOf(context, src, skill != null ? skill.Card : AugmentKindType.None);
            var outgoing = side >= 0 ? context.SquadStats.OutgoingArray[side] : context.Stats.OutgoingDamageMultiplier;
            dmg *= weaponMultiplier * (float)outgoing * context.PlayerState.AttackScale;

            if (enemy.WeakenT > 0f)
            {
                dmg *= 1f + enemy.WeakenRatio;
            }

            dmg *= DragonForce.Damage(context);

            if (DevDamageMultiplier > 0f)
            {
                dmg *= DevDamageMultiplier;
            }

            var matchup = ElementMatchup.Multiplier(context, element, enemy);
            dmg *= matchup;

            var real = Math.Max(0f, dmg);
            var landed = Math.Min(real, Math.Max(0f, enemy.Hp));
            enemy.Hp -= real;
            if (enemy.Endless)
            {
                enemy.Hp = enemy.MaxHp;
                DungeonChallenge.OnDamage(context, real);
            }
            ElpisUltimate.BankFrost(enemy, real);
            enemy.LastSource = src;
            if (effects)
            {
                enemy.HitCount++;
            }

            context.DamageLog.Add(src, landed);
            if (effects && sustained == false)
            {
                TrackSweep(src, enemy.Id);
            }
            if (sustained)
            {
                DamageTexts.AddSustained(context, enemy, real, matchup > 1f);
            }
            else
            {
                DamageTexts.Add(context, enemy, real, crit, matchup > 1f);
            }
            if (effects)
            {
                CombatSkillEffects.OnHit(context, enemy, src);
            }

            if (ElpisAttack.IsMainShot(src))
            {
                DragonForce.Hit(context);
            }

            return real;
        }

        private int _sweepFrame = -1;

        private readonly global::System.Collections.Generic.Dictionary<string, global::System.Collections.Generic.HashSet<int>> _sweepDict =
            new global::System.Collections.Generic.Dictionary<string, global::System.Collections.Generic.HashSet<int>>(16);

        private void TrackSweep(string src, int enemyId)
        {
            if (_sweepFrame != UnityEngine.Time.frameCount)
            {
                _sweepFrame = UnityEngine.Time.frameCount;
                foreach (var pair in _sweepDict)
                {
                    pair.Value.Clear();
                }
            }
            var key = src ?? string.Empty;
            if (_sweepDict.TryGetValue(key, out var set) == false)
            {
                set = new global::System.Collections.Generic.HashSet<int>();
                _sweepDict.Add(key, set);
            }
            set.Add(enemyId);
            if (set.Count > _context.Run.MaxSweep)
            {
                _context.Run.MaxSweep = set.Count;
            }
        }

        private const float SlimeCatchBurstSpan = 2f;

        private const float SlimeCatchGlowSpan = 3f;

        private const float SlimeCatchGlowSeconds = 0.3f;

        public void KillEnemy(Enemy enemy)
        {
            var context = _context;
            var idx = context.EnemyList.IndexOf(enemy);
            if (idx < 0)
            {
                return;
            }
            if (enemy.Type == EnemyType.Kamikaze && enemy.KamikazeDone == false)
            {
                if (enemy.KamikazeT < 0f)
                {
                    KamikazeEnemies.Prime(context, enemy);
                }
                return;
            }
            enemy.Dead = true;
            GameManager.Instance.SoundMgr.PlaySoundEffect(SoundEffectType.EnemyKill);
            if (Bombs.Is(enemy))
            {
                Bombs.Burst(context, enemy);
                context.DespawnEnemyAt(idx);
                return;
            }
            SkillTriggers.Kill(context, this, enemy, enemy.LastSource);
            OnEnemyKilled?.Invoke(enemy);

            EmitDeathBurst(context, enemy);
            BossPresence.Death(context, enemy);

            var killReward = ChartNodeRunner.KillReward(context, enemy);
            context.Run.Gold += enemy.Gold * context.Stats.GoldGain * killReward;
            context.Run.Kills++;
            if (context.Chart.FinalNode == false)
            {
                GameManager.Instance.ElpisMgr.AddGaugeFlat(GameRoot.Instance.UltimateConfigDataContainer.Data.KillGauge * killReward);
            }
            CombatTutorials.NoticeFirstKill(context);
            StagePurify.OnKill(context, enemy);
            context.Run.Combo++;
            context.Run.MaxCombo = Math.Max(context.Run.MaxCombo, context.Run.Combo);

            if (context.Field.On)
            {
                if (enemy.Type == EnemyType.LegionBoss || enemy.Type == EnemyType.Boss)
                {
                    FieldPickups.Spawn(context, enemy.X, enemy.Y, ArenaPickupType.Gold);
                }

                if (SupplySlimes.Is(enemy))
                {
                    var slimeConfig = GameRoot.Instance.SupplySlimeConfigDataContainer.Data;
                    CombatFx.AddGlow(context, ColorType.SkillYellow, enemy.X, enemy.Y,
                        Math.Max(EnemyBombMinRadius, enemy.R) * SlimeCatchGlowSpan, SlimeCatchGlowSeconds);
                    SkillEffects.Ultimate(context, slimeConfig.CatchBurstVisualPath, slimeConfig.GlowColorType, enemy.X, enemy.Y, 0f,
                        Math.Max(EnemyBombMinRadius, enemy.R) * GameRoot.Instance.CombatEnemyStyleDataContainer.Data.DeathBurstScale * SlimeCatchBurstSpan, false, slimeConfig.DustLifeSeconds);
                    FieldPickups.FlySupplyMark(context, enemy.X, enemy.Y - EnemyBodies.HalfBox(enemy),
                        enemy.Type == EnemyType.SupplySlimeGolden ? ArenaPickupType.SupplyMarkGolden : ArenaPickupType.SupplyMark);
                    if (enemy.Type != EnemyType.SupplySlimeGolden)
                    {
                        FieldPickups.Spawn(context, enemy.X, enemy.Y, ArenaPickupType.Gold);
                    }
                }

                if (enemy.Type == EnemyType.Boss || enemy.Type == EnemyType.LegionBoss)
                {
                    context.Field.HitStopT = Math.Max(context.Field.HitStopT, 0.12f);
                }
            }

            idx = context.EnemyList.IndexOf(enemy);
            if (idx >= 0)
            {
                context.DespawnEnemyAt(idx);
            }
        }

        public void HitPlayer(PlayerHitType hitType, bool apostle, float scale = 1f, float bodyScale = 1f)
        {
            var config = GameRoot.Instance.CombatConfigDataContainer.Data;
            var amount = _context.EnemyRules.PlayerShotDamage * ApostleMultiplier(config, apostle) * scale;
            if (hitType == PlayerHitType.Body)
            {
                amount = (amount * config.PlayerBodyDamageMultiplier
                    + _context.PlayerState.MaxHp
                    * GameRoot.Instance.ZoneDataContainer.GetByStage(_context.Field.Stage).PlayerBodyMaxHealthFraction) * bodyScale;
            }
            DamagePlayer(amount, true);
        }

        public void HitPlayerRatio(float ratio)
        {
            DamagePlayer(_context.PlayerState.MaxHp * ratio, true);
        }

        public void HitPlayerScaled(double multiplier, bool apostle)
        {
            var config = GameRoot.Instance.CombatConfigDataContainer.Data;
            DamagePlayer((float)(_context.EnemyRules.PlayerShotDamage * ApostleMultiplier(config, apostle) * multiplier), true);
        }

        public void BurnPlayer(float seconds, bool apostle)
        {
            var context = _context;
            var p = context.PlayerState;
            if (BeamReachable() == false || p.BeamGuardT > 0f)
            {
                return;
            }
            if (p.BeamHurtT <= 0f)
            {
                context.Fx.BeamContactSerial++;
            }
            var config = GameRoot.Instance.CombatConfigDataContainer.Data;
            var amount = Reduce(context.EnemyRules.PlayerShotDamage * config.PlayerBeamDamageMultiplier
                * ApostleMultiplier(config, apostle) * seconds);
            Subtract(p, amount);
            var motion = GameRoot.Instance.CombatMotionStyleDataContainer.Data;
            p.BeamHurtT = motion.BeamHurtSeconds;
            p.BeamPending += amount;
            if (p.BeamTextT <= 0f)
            {
                DamageTexts.AddElpis(context, p.BeamPending);
                p.BeamPending = 0f;
                p.BeamTextT = motion.BeamDamageTextSeconds;
            }
            CheckDown(p);
        }

        private bool BeamReachable()
        {
            var context = _context;
            if (context.Augment.Downed || (IsPlayerInvulnerable != null && IsPlayerInvulnerable()))
            {
                return false;
            }
            return context.Field.On == false || (context.Field.ReviveGuardT <= 0f && context.Field.IntroT <= 0f);
        }

        private float Reduce(float amount)
        {
            return amount * (float)(1.0 - _context.Stats.IncomingDamageReduction) * CoreSetEffects.IncomingScale(_context);
        }

        private void Subtract(PlayerState p, float amount)
        {
            var absorbed = Math.Min(p.Overheal, amount);
            p.Overheal -= absorbed;
            p.Hp -= amount - absorbed;
            var context = _context;
            if (context.Field.On && context.Sandbox == false && context.IsDungeonRun == false)
            {
                p.Hp = Math.Max(p.Hp, (float)(p.MaxHp * StagePurify.StageOf().MinPlayerHealthFraction));
            }
        }

        private void CheckDown(PlayerState p)
        {
            if (p.Hp > 0f)
            {
                return;
            }
            p.Hp = 0f;
            GameManager.Instance.SoundMgr.PlaySoundEffect(SoundEffectType.PlayerDeath);
            CombatRevive.BeginDown(_context);
        }

        public void HurtPlayerOverTime(float amount)
        {
            DamagePlayer(amount, false);
        }

        private static float ApostleMultiplier(CombatConfigData config, bool apostle)
        {
            return apostle ? config.PlayerApostleDamageMultiplier : 1f;
        }

        public bool ElpisHittable()
        {
            var context = _context;
            if (context.Augment.Downed)
            {
                return false;
            }
            if (IsPlayerInvulnerable != null && IsPlayerInvulnerable())
            {
                return false;
            }
            return context.Field.On == false || (context.Field.ReviveInvulnT <= 0f && context.Field.IntroT <= 0f);
        }

        public void BreakEnemy(Enemy enemy)
        {
            var context = _context;
            var idx = context.EnemyList.IndexOf(enemy);
            if (idx < 0)
            {
                return;
            }
            enemy.Dead = true;
            EmitDeathBurst(context, enemy);
            context.DespawnEnemyAt(idx);
        }

        private void DamagePlayer(float amount, bool hit)
        {
            var context = _context;
            var p = context.PlayerState;

            if (amount <= 0f || ElpisHittable() == false)
            {
                return;
            }

            var config = GameRoot.Instance.CombatConfigDataContainer.Data;
            if (hit && WeaponMethodClone.Guard(context, amount))
            {
                GrantHitInvulnerability(config);
                return;
            }

            if (hit && SubAugments.Block(context))
            {
                GrantHitInvulnerability(config);
                return;
            }

            amount = Reduce(amount);
            Subtract(p, amount);
            DamageTexts.AddElpis(context, amount);
            if (hit)
            {
                GrantHitInvulnerability(config);
                var ratio = p.MaxHp > 0f ? amount / p.MaxHp : 0f;
                CombatFx.Shake(context, CombatShakeType.PlayerHit, ratio);
                context.Fx.PlayerHitSerial++;
                GameManager.Instance.SoundMgr.PlaySoundEffect(SoundEffectType.PlayerHit);
                context.Run.Combo = 0;
                context.Run.HitsTaken++;
                CoreSetEffects.OnPlayerHit(context, this);
            }
            CheckDown(p);
        }

        private void GrantHitInvulnerability(CombatConfigData config)
        {
            var field = _context.Field;
            if (field.On == false)
            {
                return;
            }
            field.ReviveInvulnT = Math.Max(field.ReviveInvulnT, config.PlayerHitInvulnerableSeconds + (float)_context.Stats.HitInvincibleSeconds);
        }

        public void DoSplash(float x, float y, float r, float dmg, int exceptId, string src,
            bool critical = false, bool elpis = false)
        {
            var context = _context;

            List<FieldRock> occluders = null;
            if (context.Field.On && context.Field.TerrainNearList.Count > 0)
            {
                var terrainNear = context.Field.TerrainNearList;
                for(int i = 0; i < terrainNear.Count; ++i)
                {
                    var rock = terrainNear[i];
                    if (rock.Dead)
                    {
                        continue;
                    }
                    if (CombatCollision.Circle(x, y, r, rock.ImageX, rock.ImageY, rock.ColliderR))
                    {
                        if (occluders == null)
                        {
                            occluders = new List<FieldRock>(4);
                        }
                        occluders.Add(rock);
                        FieldTerrain.Hit(context, rock, dmg);
                    }
                }
            }

            for(int k = context.EnemyList.Count - 1; k >= 0; --k)
            {
                if (k >= context.EnemyList.Count)
                {
                    continue;
                }
                var e = context.EnemyList[k];
                if (CombatCollision.Hittable(e) == false || e.Id == exceptId)
                {
                    continue;
                }
                if (EnemyHitShapes.Hits(e, x, y, r))
                {
                    if (occluders != null && FieldTerrain.LineClear(occluders, x, y, e.X, e.Y) == false)
                    {
                        continue;
                    }
                    var hitDamage = dmg;
                    var crit = critical && CombatHit.RollCritical(context, ref hitDamage, src, e);
                    HurtEnemy(e, hitDamage, 999, src, crit, elpis);
                    if (e.Hp <= 0f)
                    {
                        KillEnemy(e);
                    }
                }
            }
        }

        private const float EnemyBombMinRadius = 24f;

        private const float EnemyBombEliteScale = 1f;

        private void EmitDeathBurst(CombatContext context, Enemy enemy)
        {
            if (VerticalBossFinal.IsBoss(enemy))
            {
                DivisionBossDeath.Begin(context, enemy);
                CombatFx.Shake(context, CombatShakeType.BossFinalDeath);
                return;
            }

            var style = GameRoot.Instance.CombatEnemyStyleDataContainer.Data;
            var scale = enemy.Type == EnemyType.LegionBoss ? EnemyBombEliteScale : style.DeathBurstScale;
            CombatFx.AddWhiteBurst(context, enemy.X, enemy.Y, Math.Max(EnemyBombMinRadius, enemy.R) * scale, enemy.Element,
                style.DeathBurstSeconds, style.DeathShardCount);
            CombatFx.AddDeathCloud(context, enemy.X, enemy.Y,
                Math.Max(EnemyBombMinRadius, enemy.R) * scale, enemy.Type == EnemyType.StoneSentinel ? ColorType.PublicElementEarth : (ColorType?)null);

            switch (enemy.Type)
            {
                case EnemyType.Boss:
                    CombatFx.Shake(context, CombatShakeType.BossDeath);
                    break;
                case EnemyType.LegionBoss:
                    CombatFx.Shake(context, CombatShakeType.LegionBossDeath);
                    break;
            }
        }
    }
}
