using System.Collections.Generic;
using Game.Utility;

namespace Game.DataLoader
{
    public class StagePhaseTypeDataContainer : StagePhaseTypeDataDictionaryContainer
    {
        private Dictionary<ChartNodeType, StagePhaseTypeData> _codeDict;

        public StagePhaseTypeData Get(ChartNodeType code)
        {
            StagePhaseTypeData value = null;
            if (_codeDict != null)
            {
                _codeDict.TryGetValue(code, out value);
            }
            if (value == null)
            {
                Log.Assert(false, $"[{Name}] '{code}' 행이 없다");
            }
            return value;
        }

        public override void Clear()
        {
            _codeDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _codeDict = new Dictionary<ChartNodeType, StagePhaseTypeData>(count);
        }

        protected override void SubCollectionAdd(int key, StagePhaseTypeData value)
        {
            base.SubCollectionAdd(key, value);

            _codeDict.Add(value.NodeType, value);
        }
    }
}
