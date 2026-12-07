using System;
using Game.Core;
using Game.DataLoader;
using Game.System;

namespace Game.Combat
{
    public static class CombatAugmentStats
    {
        public static float Value(CombatContext context, AugmentKindType kindType, AugmentValueType valueType)
        {
            var row = GameRoot.Instance.AugmentValueDataContainer.Get(kindType, valueType);
            var stage = CombatAugments.StageOf(context, kindType);
            if (row == null || stage <= 0)
            {
                return 0f;
            }
            var value = SkillValues.FromSheet(valueType, row.BaseValue + row.StageValue * (stage - 1));
            return row.LevelScaled ? value * CombatAugments.LevelScale(kindType) : value;
        }

        public static void Refresh(CombatContext context)
        {
            var state = context.Augment;
            var s = GameManager.Instance.StatMgr.ComputeFresh(ElpisAttack.Step(context));
            state.Skills.ResetValues();

            ApplySquadStats(context, s);
            ApplyStats(context, s);
            DragonForce.Refresh(context);

            CombatSkills.Build(context, s);
            ApplyCardEffects(context, state);

            var attack = ElpisAttack.Of(context);
            var explosion = ElpisAttack.ExplosionRadius(attack, ElpisAttack.Step(context));
            if (explosion > 0f)
            {
                s.SplashRadius = explosion;
                s.SplashFraction = attack.ExplosionDamageRatio;
            }

            var player = context.PlayerState;
            var previousMax = player.MaxHp;
            context.Stats = s;
            player.MaxHp = (float)s.MaxHp;
            player.BodyScale = 1f - Value(context, AugmentKindType.Shrink, AugmentValueType.BodyScale);
            player.Hp = Math.Max(0f, Math.Min(player.MaxHp, player.Hp + (player.MaxHp - previousMax)));
        }

        private static void ApplySquadStats(CombatContext context, StatSnapshot s)
        {
            var squad = context.SquadStats;
            squad.CriticalChance = Math.Min(1.0, s.CriticalChance);
            squad.CriticalMultiplier = s.CriticalMultiplier;
            squad.FireCooldown = s.FireCooldown;
            squad.AttackSpeed = s.AttackSpeed;
            var all = Value(context, AugmentKindType.SubStrength, AugmentValueType.DamageBonus);
            var haste = Value(context, AugmentKindType.SubHeartbeat, AugmentValueType.AttackSpeed);
            all += SubAugments.Resonance(context);
            for(int side = 0; side < 2; ++side)
            {
                var own = Value(context, side == 0 ? AugmentKindType.LeftStrength : AugmentKindType.RightStrength, AugmentValueType.DamageBonus);
                squad.OutgoingArray[side] = s.OutgoingDamageMultiplier * (1.0 + s.AttackRate + own + all) / (1.0 + s.AttackRate);
                squad.HasteArray[side] = haste;
                squad.PulseArray[side] = CombatAugments.StageOf(context, side == 0 ? AugmentKindType.LeftMainGun : AugmentKindType.RightMainGun);
            }
        }

        private static void ApplyStats(CombatContext context, StatSnapshot s)
        {
            s.OutgoingDamageMultiplier *= (1.0 + s.AttackRate + Value(context, AugmentKindType.MainGun, AugmentValueType.DamageBonus)
                + SubAugments.Resonance(context)) / (1.0 + s.AttackRate);
            s.OutgoingDamageMultiplier *= 1.0 + Value(context, AugmentKindType.BerserkBlood, AugmentValueType.DamageBonus);
            s.GoldGain *= 1.0 + Value(context, AugmentKindType.GoldenOath, AugmentValueType.GoldGain);

            var haste = Value(context, AugmentKindType.Heartbeat, AugmentValueType.AttackSpeed)
                + Value(context, AugmentKindType.GlassScale, AugmentValueType.AttackSpeed);
            if (haste > 0f)
            {
                s.FireCooldown = Math.Max(0.05, s.FireCooldown * (1.0 + s.AttackSpeed) / (1.0 + s.AttackSpeed + haste));
                s.AttackSpeed += haste;
            }

            var critChance = Value(context, AugmentKindType.DragonEye, AugmentValueType.CriticalChance);
            var critDamage = Value(context, AugmentKindType.DragonEye, AugmentValueType.CriticalDamage);
            s.CriticalChance = Math.Min(1.0, s.CriticalChance + critChance);
            s.GuidedCritical = Math.Min(1.0, s.GuidedCritical + critChance);
            s.CriticalMultiplier += critDamage;
            s.GuidedCriticalMultiplier += critDamage;

            s.MaxHp = Math.Round(s.MaxHp * (1.0 + s.HealthRate + Value(context, AugmentKindType.DragonHeart, AugmentValueType.MaxHp))
                / (1.0 + s.HealthRate));
            s.MaxHp = Math.Max(1.0, Math.Round(s.MaxHp * (1.0 + Value(context, AugmentKindType.GlassScale, AugmentValueType.MaxHp))));
            s.HealAmount += Value(context, AugmentKindType.Vitality, AugmentValueType.HealAmount);
            GameManager.Instance.ElpisMgr.Run.ChargeBonus = Value(context, AugmentKindType.UltimateCharge, AugmentValueType.GaugeGain);

            var guard = Value(context, AugmentKindType.HardScale, AugmentValueType.DamageReduction);
            s.IncomingDamageReduction = 1.0 - (1.0 - s.IncomingDamageReduction) * (1.0 - guard)
                * (1.0 + Value(context, AugmentKindType.BerserkBlood, AugmentValueType.DamageTaken));
        }

        private static void ApplyCardEffects(CombatContext context, CombatAugmentState state)
        {
            var skills = state.Skills;
            if (CombatAugments.Has(context, AugmentKindType.FrostShatter))
            {
                var shatter = AnySlow(context, skills);
                shatter.Kind = AugmentKindType.FrostShatter;
                skills.KeyEffectDict[SourceOf(AugmentKindType.FrostShatter)] = shatter;
            }
        }

        private static string SourceOf(AugmentKindType kindType)
        {
            return GameRoot.Instance.AugmentDataContainer.Get(kindType).CardName;
        }

        private static SkillEffect AnySlow(CombatContext context, CombatSkillState skills)
        {
            var slows = false;
            for(int i = 0; i < skills.List.Count; ++i)
            {
                slows |= skills.List[i].Effect.SlowSeconds > 0f;
            }
            return new SkillEffect { SlowSeconds = slows ? 1f : 0f, SlowChance = 1f };
        }
    }
}
