using System.Collections.Generic;
using Game.Utility;

namespace Game.DataLoader
{
    public class LegionBossSequenceDataContainer : LegionBossSequenceDataDictionaryContainer
    {
        private Dictionary<(int, int), List<LegionBossSequenceData>> _formDict;

        public IReadOnlyList<LegionBossSequenceData> Sequence(int legionBossId, int form = 1)
        {
            _formDict.TryGetValue((legionBossId, form), out var list);
            if (list == null)
            {
                Log.Assert(false, $"[{Name}] 군단장 {legionBossId} 형태 {form} 의 패턴 순서 행이 없다");
            }
            return list;
        }

        public override void Clear()
        {
            _formDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _formDict = new Dictionary<(int, int), List<LegionBossSequenceData>>(count);
        }

        protected override void SubCollectionAdd(int key, LegionBossSequenceData value)
        {
            base.SubCollectionAdd(key, value);

            var form = (value.LegionBossId, value.FormNumber > 0 ? value.FormNumber : 1);
            if (_formDict.TryGetValue(form, out var list) == false)
            {
                list = new List<LegionBossSequenceData>(8);
                _formDict.Add(form, list);
            }
            list.Add(value);
            list.Sort((a, b) => a.OrderIndex.CompareTo(b.OrderIndex));
        }
    }
}
