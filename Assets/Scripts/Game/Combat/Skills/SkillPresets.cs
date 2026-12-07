using System;
using Game.Core;

namespace Game.Combat
{
    public static class SkillPresets
    {
        public static string MethodOf(AugmentKindType card)
        {
            var root = GameRoot.Instance;
            return root.SkillDataContainer.Get(root.AugmentDataContainer.Get(card).SkillId).MethodPath;
        }
    }
}
