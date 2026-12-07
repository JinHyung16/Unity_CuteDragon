using System.Collections.Generic;

namespace Game.Combat
{
    public interface IWeaponMethod
    {
        void Setup(CombatContext context);

        void Fire(CombatContext context, DamageSystem damage, WeaponFireRequest req);

        void Tick(CombatContext context, DamageSystem damage, float dt);
    }
    
    public enum WeaponPierceType
    {
        FromPreset,

        Single,

        Pierce,
    }

    public struct WeaponFireRequest
    {
        public CombatSkillModule Charge;


        public string MasterCode;

        public float X;
        public float Y;
        public float Angle;
        public float Dmg;
        public int Count;
        public string Source;

        public float Width;
        public WeaponPierceType PierceMode;

        public int PierceCount;
        public bool Explosive;
        public bool EraseEnemyShot;
        public bool Side;
        public bool Drone;
        public float Speed;

        public bool FanLayout;
        public float FanSpread;

        public bool ColumnLayout;
        public float ColumnGap;
        public float ColumnSpanMax;
        public float ColumnStagger;
        public int ColumnTierMax;

        public float[] ColumnTierRadiusMultiplierArray;

        public float EffectLife;
        public BeamVariantType Variant;

        public float Range;
        public float Radius;
        public float Arc;
        public float Duration;
        public float FollowSeconds;
        public float Offset;

        public float CritChance;
        public float CritMultiplier;

        public int Targets;
        public int Jumps;
        public HashSet<int> HitIdSet;
        public float SizeMultiplier;

        public int Level;
        public int Depth;

        public string MethodPath;
        public string VisualPath;
        public string SpritePath;
        public float ShotLength;
        public float ShotWidthScale;

        public CombatSkill Skill;
        public CombatSkillModule Via;
        public CombatSkillModule Companion;
        public SkillShot Shot;
        public SkillShot Clone;
        public Enemy Target;
        public float BlastRadius;
        public float BurstDamage;
        public float BurstRadius;
        public float Tick;
        public float TurnSpeed;
        public float Step;
        public float SizeScale;
        public bool Sub;
        public float SpeedScale;
        public float LifeScale;
        public float HitScale;
        public int Bounce;
        public float BounceRange;
        public bool Once;
        public bool Echo;
        public Enemy Except;
    }
}
