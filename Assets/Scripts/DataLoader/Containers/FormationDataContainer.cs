using System.Collections.Generic;
using Game.Utility;

namespace Game.DataLoader
{
    public class FormationDataContainer : FormationDataDictionaryContainer
    {
        private Dictionary<EnemyFormationType, FormationData> _formationTypeDict;

        public FormationData Get(EnemyFormationType type)
        {
            _formationTypeDict.TryGetValue(type, out var value);
            Log.Assert(value != null, $"[{Name}] {type} 행이 없다");
            return value;
        }

        public override void Clear()
        {
            _formationTypeDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);
            _formationTypeDict = new Dictionary<EnemyFormationType, FormationData>(count);
        }

        protected override void SubCollectionAdd(int key, FormationData value)
        {
            base.SubCollectionAdd(key, value);
            _formationTypeDict[value.FormationType] = value;
        }
    }
}
