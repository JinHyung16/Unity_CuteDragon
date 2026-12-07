using System.Collections.Generic;

namespace Game.DataLoader
{
    public class GunnerBehaviorDataContainer : GunnerBehaviorDataDictionaryContainer
    {
        private readonly Dictionary<EnemyBehaviorType, GunnerBehaviorData> _behaviorDict = new Dictionary<EnemyBehaviorType, GunnerBehaviorData>(4);

        public GunnerBehaviorData Of(EnemyBehaviorType behaviorType)
        {
            _behaviorDict.TryGetValue(behaviorType, out var value);
            return value;
        }

        public override void Clear()
        {
            _behaviorDict.Clear();
            base.Clear();
        }

        protected override void SubCollectionAdd(int key, GunnerBehaviorData value)
        {
            base.SubCollectionAdd(key, value);
            _behaviorDict[value.BehaviorType] = value;
        }
    }
}
