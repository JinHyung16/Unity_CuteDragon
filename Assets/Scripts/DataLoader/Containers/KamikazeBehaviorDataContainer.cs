using System.Collections.Generic;

namespace Game.DataLoader
{
    public class KamikazeBehaviorDataContainer : KamikazeBehaviorDataDictionaryContainer
    {
        private readonly Dictionary<EnemyBehaviorType, KamikazeBehaviorData> _behaviorDict = new Dictionary<EnemyBehaviorType, KamikazeBehaviorData>(4);

        public KamikazeBehaviorData Of(EnemyBehaviorType behaviorType)
        {
            _behaviorDict.TryGetValue(behaviorType, out var value);
            return value;
        }

        public override void Clear()
        {
            _behaviorDict.Clear();
            base.Clear();
        }

        protected override void SubCollectionAdd(int key, KamikazeBehaviorData value)
        {
            base.SubCollectionAdd(key, value);
            _behaviorDict[value.BehaviorType] = value;
        }
    }
}
