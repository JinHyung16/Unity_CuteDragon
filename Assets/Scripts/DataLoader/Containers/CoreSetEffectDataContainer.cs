using System.Collections.Generic;

namespace Game.DataLoader
{
    public class CoreSetEffectDataContainer : CoreSetEffectDataDictionaryContainer
    {
        private readonly Dictionary<CoreSetType, List<CoreSetEffectData>> _setTypeByDict = new Dictionary<CoreSetType, List<CoreSetEffectData>>(4);

        private static readonly List<CoreSetEffectData> EmptyList = new List<CoreSetEffectData>();

        public IReadOnlyList<CoreSetEffectData> OfSet(CoreSetType setType)
        {
            return _setTypeByDict.TryGetValue(setType, out var list) ? list : EmptyList;
        }

        public override void Clear()
        {
            _setTypeByDict.Clear();
            base.Clear();
        }

        protected override void SubCollectionAdd(int key, CoreSetEffectData value)
        {
            base.SubCollectionAdd(key, value);
            if (_setTypeByDict.TryGetValue(value.CoreSetType, out var list) == false)
            {
                list = new List<CoreSetEffectData>(3);
                _setTypeByDict[value.CoreSetType] = list;
            }
            list.Add(value);
        }
    }
}
