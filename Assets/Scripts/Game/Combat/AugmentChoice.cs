using System;
using Game.Utility;

namespace Game.Combat
{
    public enum AugmentChoiceType
    {
        Skill,
        SkillUpgrade,
        Stat,
        Attack,
        Supplement,
        Breakthrough,
        BreakthroughBranch,
    }

    public struct AugmentChoice : IEquatable<AugmentChoice>
    {
        public AugmentChoiceType ChoiceType;
        public AugmentKindType Kind;
        public int BreakthroughId;
        public int Upgrade;
        public int Slot;

        public static AugmentChoice OfSpirit(AugmentKindType kind, int slot)
        {
            return new AugmentChoice { ChoiceType = AugmentChoiceType.Stat, Kind = kind, Slot = slot };
        }

        public static AugmentChoice Of(AugmentChoiceType choiceType, AugmentKindType kind)
        {
            return new AugmentChoice { ChoiceType = choiceType, Kind = kind };
        }

        public static AugmentChoice OfUpgrade(AugmentKindType kind, int upgradeId)
        {
            return new AugmentChoice { ChoiceType = AugmentChoiceType.SkillUpgrade, Kind = kind, Upgrade = upgradeId };
        }

        public static AugmentChoice OfBranch(AugmentKindType kind, int breakthroughId)
        {
            return new AugmentChoice { ChoiceType = AugmentChoiceType.BreakthroughBranch, Kind = kind, BreakthroughId = breakthroughId };
        }

        public bool Equals(AugmentChoice other)
        {
            return ChoiceType == other.ChoiceType && Kind == other.Kind && BreakthroughId == other.BreakthroughId && Upgrade == other.Upgrade
                && Slot == other.Slot;
        }

        public override bool Equals(object obj)
        {
            return obj is AugmentChoice other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashUtils.BuildHash((int)ChoiceType, (int)Kind, BreakthroughId, Upgrade, Slot);
        }
    }
}
