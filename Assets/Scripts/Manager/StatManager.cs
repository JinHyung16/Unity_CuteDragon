using System;
using Game.Combat;
using Game.Core;
using Game.DataLoader;

namespace Game.System
{
    public class StatManager : BaseManager
    {
        private StatSnapshot _cached;

        private bool _dirty = true;

        public void Invalidate()
        {
            _dirty = true;
            _cached = null;
        }

        public StatSnapshot Compute()
        {
            if (_dirty || _cached == null)
            {
                _cached = BuildSnapshot(0);
                _dirty = false;
            }
            return _cached;
        }

        public double CombatPower()
        {
            var s = Compute();
            var power = CombatPower(s, s.BaseShotDamage, s.MaxHp);
            var elpis = GameManager.Instance.ElpisMgr;
            var squad = elpis.Squad();
            for(int i = 1; i < squad.Count; ++i)
            {
                power += SubCombatPower(squad[i]);
            }
            return power;
        }

        public double SubCombatPower(int id)
        {
            var elpis = GameManager.Instance.ElpisMgr;
            return SubAttackShare(GameRoot.Instance.ElpisDataContainer.Get(id)) * elpis.SubRate(id)
                * GameRoot.Instance.SquadConfigDataContainer.Data.SubCombatPowerScale;
        }

        public double SubAttackShare(ElpisData elpis)
        {
            var s = Compute();
            var w = GameRoot.Instance.CombatPowerConfigDataContainer.Data;
            var attack = ElpisAttack.BaseShotDamage(FirepowerOf(elpis));
            return attack * w.AttackWeight
                + attack * (s.CriticalChance * w.CriticalRateWeight + s.CriticalMultiplier * w.CriticalDamageWeight
                    + s.AttackSpeed * w.AttackSpeedWeight);
        }

        public double CombatPowerOf(ElpisData elpis)
        {
            return CombatPower(Compute(), ElpisAttack.BaseShotDamage(FirepowerOf(elpis)), MaxHpOf(elpis));
        }

        private static double CombatPower(StatSnapshot s, double attack, double health)
        {
            var w = GameRoot.Instance.CombatPowerConfigDataContainer.Data;
            return attack * w.AttackWeight + health * w.HealthWeight
                + attack * (s.CriticalChance * w.CriticalRateWeight + s.CriticalMultiplier * w.CriticalDamageWeight
                    + s.AttackSpeed * w.AttackSpeedWeight)
                + health * ((s.HealAmount - 1d) * w.HealWeight + s.IncomingDamageReduction * w.DamageReductionWeight);
        }

        public StatSnapshot ComputeFresh(int mainGunStep)
        {
            return BuildSnapshot(mainGunStep);
        }

        protected override void OnInitialize()
        {
            GameEvents.OnStatsInvalidated += Invalidate;
        }

        protected override void OnDispose()
        {
            GameEvents.OnStatsInvalidated -= Invalidate;
        }

        public double FirepowerOf(ElpisData elpis)
        {
            var gm = GameManager.Instance;
            return (gm.ElpisMgr.Firepower(elpis)
                + ElpisAttack.FirepowerOfAttack(gm.BloodlineMgr.Bonus(BloodlineType.Attack) + gm.EquipmentMgr.Stat(ElpisStatType.Attack)))
                * (1.0 + gm.EquipmentMgr.Rate(CoreEffectType.AttackPercent));
        }

        public double MaxHpOf(ElpisData elpis)
        {
            var gm = GameManager.Instance;
            return JsMath.Round((gm.ElpisMgr.MaxHp(elpis) + gm.BloodlineMgr.Bonus(BloodlineType.Health) + gm.EquipmentMgr.Stat(ElpisStatType.Health))
                * (1.0 + gm.EquipmentMgr.Rate(CoreEffectType.MaxHealthPercent)));
        }

        private StatSnapshot BuildSnapshot(int mainGunStep)
        {
            var elpisStatConfigData = GameRoot.Instance.ElpisStatConfigDataContainer.Data;
            var s = new StatSnapshot();
            var gm = GameManager.Instance;

            var elpis = gm.ElpisMgr.Equipped;
            var bloodline = gm.BloodlineMgr;
            var equipment = gm.EquipmentMgr;
            s.AttackRate = equipment.Rate(CoreEffectType.AttackPercent);
            s.HealthRate = equipment.Rate(CoreEffectType.MaxHealthPercent);
            var elpisFirepower = FirepowerOf(elpis);

            var attack = GameRoot.Instance.ElpisAttackDataContainer.GetElpis(elpis.Id);

            s.FireCooldown = ElpisAttack.FireInterval(attack, mainGunStep);

            s.AttackSpeed = elpisStatConfigData.BaseAttackSpeed;
            s.CriticalChance = Math.Min(1.0, elpisStatConfigData.BaseCriticalChance + equipment.Rate(CoreEffectType.CriticalChance)
                + bloodline.Bonus(BloodlineType.CriticalChance));
            s.CriticalMultiplier = elpisStatConfigData.BaseCriticalDamage + equipment.Rate(CoreEffectType.CriticalDamage)
                + equipment.Stat(ElpisStatType.CriticalDamage) + bloodline.Bonus(BloodlineType.CriticalDamage);
            s.HealAmount = elpisStatConfigData.BaseHealAmount + equipment.Rate(CoreEffectType.HealAmount)
                + equipment.Stat(ElpisStatType.HealAmount) + bloodline.Bonus(BloodlineType.HealAmount);
            s.GuidedCritical = s.CriticalChance;
            s.GuidedCriticalMultiplier = s.CriticalMultiplier;

            s.GunDamage = ElpisAttack.ShotDamage(attack, elpisFirepower, mainGunStep) * s.GunMultiplier;
            s.BaseDamagePerSecond = ElpisAttack.BaseDamagePerSecond(elpisFirepower);
            s.BaseShotDamage = ElpisAttack.BaseShotDamage(elpisFirepower);

            s.MaxHp = MaxHpOf(elpis);

            s.GoldGain = 1.0 + equipment.Rate(CoreEffectType.GoldGain) + bloodline.Bonus(BloodlineType.GoldGain);
            s.IncomingDamageReduction = equipment.Rate(CoreEffectType.DamageReduction);
            s.UltimateChargeRate = equipment.Rate(CoreEffectType.UltimateCharge);
            s.EliteBossDamage = equipment.Rate(CoreEffectType.EliteBossDamage);
            s.MatchupBonus = equipment.Rate(CoreEffectType.MatchupMultiplier);
            s.StartShield = equipment.Rate(CoreEffectType.StartShield);
            s.ExtraRerolls = (int)equipment.Sum(CoreEffectType.ExtraReroll);
            s.StartSkillAugment = equipment.Sum(CoreEffectType.StartSkillAugment) > 0d;
            s.ExclusiveSkillDamageRate = equipment.Rate(CoreEffectType.ExclusiveSkillDamage);
            s.AttackSpeed += equipment.Rate(CoreEffectType.AttackSpeed);
            s.NormalEnemyDamage = equipment.Rate(CoreEffectType.NormalEnemyDamage);
            s.SkillDamage = equipment.Rate(CoreEffectType.SkillDamage);
            s.SkillCooldownReduction += equipment.Rate(CoreEffectType.SkillCooldown);
            s.SkillAreaMultiplier += equipment.Rate(CoreEffectType.SkillArea);
            s.SkillDurationMultiplier = 1.0 + equipment.Rate(CoreEffectType.SkillDuration);
            s.SkillCountChance = equipment.Rate(CoreEffectType.SkillCountChance);
            s.HitInvincibleSeconds = equipment.Sum(CoreEffectType.HitInvincibleSeconds);
            s.ExperienceGain += equipment.Rate(CoreEffectType.ExperienceGain);
            s.HealingCoreAmount = equipment.Rate(CoreEffectType.HealingCoreAmount);
            s.HealingCoreDropChance = equipment.Rate(CoreEffectType.HealingCoreDropChance);
            for(ElementType element = ElementType.Fire; element <= ElementType.Light; ++element)
            {
                s.ElementDamageRateArray[(int)element] = equipment.Rate(CoreEffectType.ElementDamage, element);
                s.ElementExclusiveSkillDamageRateArray[(int)element] = equipment.Rate(CoreEffectType.ElementExclusiveSkillDamage, element);
            }
            equipment.SkillRates(s.KindTypeSkillDamageRateDict);

            gm.ElpisMgr.ApplyRunBuff(s);
            s.FireCooldown = Math.Max(0.05, s.FireCooldown * s.FireMultiplier / (1.0 + s.AttackSpeed));

            return s;
        }
    }
}
