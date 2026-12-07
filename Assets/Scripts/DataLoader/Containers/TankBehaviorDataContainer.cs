using System.Collections.Generic;

namespace Game.DataLoader
{
    public class TankBehaviorDataContainer : TankBehaviorDataDictionaryContainer
    {
        private readonly Dictionary<EnemyBehaviorType, TankBehaviorData> _behaviorDict = new Dictionary<EnemyBehaviorType, TankBehaviorData>(4);

        public TankBehaviorData Of(EnemyBehaviorType behaviorType)
        {
            _behaviorDict.TryGetValue(behaviorType, out var value);
            return value;
        }

        public override void Clear()
        {
            _behaviorDict.Clear();
            base.Clear();
        }

        protected override void SubCollectionAdd(int key, TankBehaviorData value)
        {
            base.SubCollectionAdd(key, value);
            _behaviorDict[value.BehaviorType] = value;
        }
    }
}
