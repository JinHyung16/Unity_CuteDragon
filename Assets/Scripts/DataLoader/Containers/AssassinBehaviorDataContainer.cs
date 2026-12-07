using System.Collections.Generic;

namespace Game.DataLoader
{
    public class AssassinBehaviorDataContainer : AssassinBehaviorDataDictionaryContainer
    {
        private readonly Dictionary<EnemyBehaviorType, AssassinBehaviorData> _behaviorDict = new Dictionary<EnemyBehaviorType, AssassinBehaviorData>(4);

        public AssassinBehaviorData Of(EnemyBehaviorType behaviorType)
        {
            _behaviorDict.TryGetValue(behaviorType, out var value);
            return value;
        }

        public override void Clear()
        {
            _behaviorDict.Clear();
            base.Clear();
        }

        protected override void SubCollectionAdd(int key, AssassinBehaviorData value)
        {
            base.SubCollectionAdd(key, value);
            _behaviorDict[value.BehaviorType] = value;
        }
    }
}
