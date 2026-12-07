namespace Game.System
{
    public partial class StatSnapshot
    {
        public double Value(StatFieldType field)
        {
            switch (field)
            {
                case StatFieldType.GunFireInterval: return FireCooldown;
                case StatFieldType.FireRate: return FireCooldown > 0.0 ? 1.0 / FireCooldown : 0.0;
                case StatFieldType.Damage: return Damage;
                case StatFieldType.FireCooldown: return FireCooldown;
                case StatFieldType.Projectiles: return Projectiles;
                case StatFieldType.Pierce: return Pierce;
                case StatFieldType.MaxHp: return MaxHp;
                case StatFieldType.MoveSpeed: return MoveSpeed;
                case StatFieldType.ProjectileSpeed: return ProjectileSpeed;
                case StatFieldType.CriticalChance: return CriticalChance;
                case StatFieldType.CriticalMultiplier: return CriticalMultiplier;
                case StatFieldType.FireMultiplier: return FireMultiplier;
                case StatFieldType.GunMultiplier: return GunMultiplier;
                case StatFieldType.GunDamage: return GunDamage;
                case StatFieldType.Explosive: return Explosive ? 1.0 : 0.0;
                case StatFieldType.SplashRadius: return SplashRadius;
                case StatFieldType.SplashFraction: return SplashFraction;
                case StatFieldType.GuidedCritical: return GuidedCritical;
                case StatFieldType.GuidedCriticalMultiplier: return GuidedCriticalMultiplier;
                case StatFieldType.Railgun: return Railgun ? 1.0 : 0.0;
                case StatFieldType.RailgunDamage: return RailgunDamage;
                case StatFieldType.RailgunCooldown: return RailgunCooldown;
                case StatFieldType.RailgunWidth: return RailgunWidth;
                case StatFieldType.Missile: return Missile ? 1.0 : 0.0;
                case StatFieldType.MissileCount: return MissileCount;
                case StatFieldType.MissileDamage: return MissileDamage;
                case StatFieldType.MissileCooldown: return MissileCooldown;
                case StatFieldType.MissileSplash: return MissileSplash;
                case StatFieldType.LaserRange: return LaserRange;
                case StatFieldType.HomingTurn: return HomingTurn;
                case StatFieldType.OrbitalCount: return OrbitalCount;
                case StatFieldType.OrbitalDamage: return OrbitalDamage;
                case StatFieldType.OrbitalRadius: return OrbitalRadius;
                case StatFieldType.OrbitalSpeed: return OrbitalSpeed;
                case StatFieldType.OrbitalShield: return OrbitalShield ? 1.0 : 0.0;
                case StatFieldType.OrbitalSizeMultiplier: return OrbitalSizeMultiplier;
                case StatFieldType.ElectroMagneticPulse: return ElectroMagneticPulse ? 1.0 : 0.0;
                case StatFieldType.ElectroMagneticPulseDamage: return ElectroMagneticPulseDamage;
                case StatFieldType.ElectroMagneticPulseTargets: return ElectroMagneticPulseTargets;
                case StatFieldType.ElectroMagneticPulseJumps: return ElectroMagneticPulseJumps;
                case StatFieldType.ElectroMagneticPulseCooldown: return ElectroMagneticPulseCooldown;
                case StatFieldType.Boomerang: return Boomerang ? 1.0 : 0.0;
                case StatFieldType.BoomerangCooldown: return BoomerangCooldown;
                case StatFieldType.BoomerangCount: return BoomerangCount;
                case StatFieldType.BoomerangDamage: return BoomerangDamage;
                case StatFieldType.BoomerangSizeMultiplier: return BoomerangSizeMultiplier;
                case StatFieldType.GoldGain: return GoldGain;
                case StatFieldType.HitShockwave: return HitShockwave ? 1.0 : 0.0;
                case StatFieldType.MainGunDamageMultiplier: return MainGunDamageMultiplier;
                case StatFieldType.AugmentWeaponDamageMultiplier: return AugmentWeaponDamageMultiplier;
                case StatFieldType.IncomingDamageReduction: return IncomingDamageReduction;
                case StatFieldType.ExperienceGain: return ExperienceGain;
                case StatFieldType.OutgoingDamageMultiplier: return OutgoingDamageMultiplier;
            }
            return 0.0;
        }
    }
}
