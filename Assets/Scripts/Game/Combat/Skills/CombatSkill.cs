using System.Collections.Generic;
using Game.DataLoader;

namespace Game.Combat
{
    public sealed class CombatSkill
    {
        public AugmentKindType Card;

        public bool Awakened;

        public float CriticalChance;

        public float CriticalDamage;

        public SkillData Data;

        public SkillData BaseData;

        public string VisualPath;

        public string Source;

        public ColorType ColorType;

        public readonly SkillValues Values = new SkillValues();

        public readonly SkillValues Branch = new SkillValues();

        public readonly HashSet<SkillBreakthroughType> BreakthroughSet = new HashSet<SkillBreakthroughType>();

        public readonly List<CombatSkillModule> ModuleList = new List<CombatSkillModule>(8);

        public readonly Dictionary<int, SkillStack> EnemyStackDict = new Dictionary<int, SkillStack>(16);

        public SkillEffect Effect;

        public float Unit;

        public int SeriesLockId = -1;

        public float Cooldown;

        public bool Live;

        public bool FromReset;

        public float Heat;

        public int Frenzy;

        public int Locks;

        public int Copies = 1;

        public int Casts;

        public float BaseRatio;

        public CombatSkillModule Module(SkillTriggerType triggerType, SkillModuleType moduleType)
        {
            for(int i = 0; i < ModuleList.Count; ++i)
            {
                var module = ModuleList[i];
                if (module.Data.SkillTriggerType == triggerType && module.Data.SkillModuleType == moduleType)
                {
                    return module;
                }
            }
            return null;
        }

        public bool HasTrigger(SkillTriggerType triggerType)
        {
            for(int i = 0; i < ModuleList.Count; ++i)
            {
                if (ModuleList[i].Data.SkillTriggerType == triggerType)
                {
                    return true;
                }
            }
            return false;
        }

        public float Damage(AugmentValueType valueType)
        {
            return Unit * Values.Get(valueType);
        }
    }

    public sealed class CombatSkillModule
    {
        public SkillModuleData Data;

        public CombatSkill Owner;

        public string Source;

        public readonly SkillValues Values = new SkillValues();

        public int Counter;

        public float Cooldown;

        public float Damage(AugmentValueType valueType)
        {
            return Owner.Unit * Values.Get(valueType);
        }
    }

    public struct SkillStack
    {
        public int Count;

        public float At;
    }
}
