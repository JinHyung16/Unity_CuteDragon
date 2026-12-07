using System.Collections.Generic;

namespace Game.System
{
    public partial class StatSnapshot
    {
        public double Damage = 9;
        public double FireCooldown = 0.45;
        public int Projectiles = 1;
        public int Pierce;
        public double MaxHp = 125;
        public double MoveSpeed = 610;
        public double ProjectileSpeed = 540;
        public double CriticalChance;
        public double CriticalMultiplier = 1.5;
        public double HealAmount = 1;
        public double FireMultiplier = 1;

        public double AttackSpeed;
        public double GunMultiplier = 1;
        public double GunDamage;
        public double BaseDamagePerSecond;
        public double BaseShotDamage;

        public bool Explosive;
        public double SplashRadius;
        public double SplashFraction = 0.5;

        public double GuidedCritical;
        public double GuidedCriticalMultiplier = 1.5;

        public bool Railgun;
        public double RailgunDamage;
        public double RailgunCooldown = 5;
        public double RailgunWidth = 27;

        public bool Missile;
        public int MissileCount;
        public double MissileDamage;
        public double MissileCooldown = 2.2;
        public double MissileSplash = 64;
        public double LaserRange = 720;
        public double HomingTurn = 4.5;

        public int OrbitalCount;
        public double OrbitalDamage;
        public double OrbitalRadius = 292;
        public double OrbitalSpeed = 2;
        public bool OrbitalShield;
        public double OrbitalSizeMultiplier = 1;
        public bool ElectroMagneticPulse;
        public double ElectroMagneticPulseDamage;
        public int ElectroMagneticPulseTargets = 3;
        public int ElectroMagneticPulseJumps = 2;
        public double ElectroMagneticPulseCooldown = 3;
        public bool Boomerang;
        public double BoomerangCooldown = 2.2;
        public int BoomerangCount;
        public double BoomerangDamage;
        public double BoomerangSizeMultiplier = 1;

        public double GoldGain = 1;

        public bool HitShockwave;
        public double MainGunDamageMultiplier = 1;
        public double AugmentWeaponDamageMultiplier = 1;
        public double IncomingDamageReduction;
        public double ExperienceGain = 1;
        public double OutgoingDamageMultiplier = 1;
        public double AttackRate;
        public double HealthRate;
        public double ElementSkillDamage;
        public readonly global::System.Collections.Generic.Dictionary<AugmentKindType, double> KindTypeSkillDamageRateDict = new global::System.Collections.Generic.Dictionary<AugmentKindType, double>();
        public readonly double[] ElementDamageRateArray = new double[8];
        public readonly double[] ElementExclusiveSkillDamageRateArray = new double[8];
        public double ExclusiveSkillDamageRate;
        public double SkillCooldownReduction;
        public double SkillAreaMultiplier = 1;
        public double UltimateChargeRate;
        public double EliteBossDamage;
        public double MatchupBonus;
        public double StartShield;
        public double NormalEnemyDamage;
        public double SkillDamage;
        public double SkillDurationMultiplier = 1;
        public double SkillCountChance;
        public double HitInvincibleSeconds;
        public double HealingCoreAmount;
        public double HealingCoreDropChance;
        public int ExtraRerolls;
        public bool StartSkillAugment;
    }
}
