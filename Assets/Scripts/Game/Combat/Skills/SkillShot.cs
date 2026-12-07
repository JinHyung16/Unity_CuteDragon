using System.Collections.Generic;

namespace Game.Combat
{
    public sealed class SkillShot
    {
        public CombatSkill Skill;

        public CombatSkillModule Via;

        public CombatSkillModule Companion;

        public bool Root;

        public int Forks;

        public float BlastRadius;

        public int Depth;

        public string Source;

        public int Pierce;

        public int Rebounds;

        public int Hits;

        public int Kills;

        public float DamageScale = 1f;

        public float SizeScale = 1f;

        public float GrowT;

        public float MarkT = -1f;

        public float GrowScale = 1f;

        public bool Grown;

        public bool TurnedBack;

        public bool Echo;

        public CombatSkillModule Charge;

        public float StartX;

        public float StartY;

        public float Push;

        public float RiftLength;

        public Projectile Partner;

        public Dictionary<int, float> IdHeatDict;

        public Dictionary<int, float> IdSinceDict;

        public int Grows;

        public int Erased;

        public Projectile Body;

        public float BodyRadius;

        public float BodyWidth;

        public int Pending;

        public float CarryBurnSeconds;

        public float CarryBurnDamagePerSecond;

        public string CarryBurnSource;

        public bool FieldSet;

        public float FieldX;

        public float FieldY;

        public float CarryStunSeconds;

        public float CarrySlowSeconds;

        public float CarrySlowRatio;

        public float PartnerSide;

        public int Walls;

        public float WallGrowth;

        public float FlyGrowth;

        public float FlyScale = 1f;

        public float FarRatio;

        public float FarDistance;

        public float FarScale = 1f;

        public float CritBonus;

        public Enemy LinkEnemy;

        public int LinkId;

        public bool Main => Via == null;

        public float Size => GrowT > 0f ? SizeScale * GrowScale : SizeScale;
    }
}
