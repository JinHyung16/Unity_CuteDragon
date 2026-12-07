using System.Collections.Generic;

namespace Game.DataLoader
{
    public class KamikazeBurstDataContainer : KamikazeBurstDataDictionaryContainer
    {
        private readonly Dictionary<EnemyBehaviorType, List<KamikazeBurstData>> _behaviorDict = new Dictionary<EnemyBehaviorType, List<KamikazeBurstData>>(8);

        public IReadOnlyList<KamikazeBurstData> Of(EnemyBehaviorType behaviorType)
        {
            _behaviorDict.TryGetValue(behaviorType, out var value);
            return value;
        }

        public override void Clear()
        {
            _behaviorDict.Clear();
            base.Clear();
        }

        protected override void SubCollectionAdd(int key, KamikazeBurstData value)
        {
            base.SubCollectionAdd(key, value);
            if (_behaviorDict.TryGetValue(value.BehaviorType, out var list) == false)
            {
                list = new List<KamikazeBurstData>(4);
                _behaviorDict[value.BehaviorType] = list;
            }
            list.Add(value);
        }
    }
}
