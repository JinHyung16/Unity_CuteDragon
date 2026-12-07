using Game.Core;

namespace Game.UI
{
    public static class SkillRecommendHelper
    {
        public static SkillRecommendEntry Entry(AugmentKindType kind)
        {
            var cards = GameManager.Instance.SkillCardMgr;
            var owned = cards.IsOwned(kind);
            return new SkillRecommendEntry
            {
                Kind = kind,
                Icon = SkillCardHelper.Icon(kind),
                Owned = owned,
                Source = owned ? string.Empty : SkillCardHelper.SourceText(kind),
            };
        }
    }
}
