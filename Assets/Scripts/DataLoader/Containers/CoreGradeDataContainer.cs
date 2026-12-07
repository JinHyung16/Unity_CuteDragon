using System.Collections.Generic;
using Game.Utility;

namespace Game.DataLoader
{
    public class CoreGradeDataContainer : CoreGradeDataDictionaryContainer
    {
        private readonly Dictionary<CoreGradeType, CoreGradeData> _gradeTypeDict = new Dictionary<CoreGradeType, CoreGradeData>(6);

        public CoreGradeData Get(CoreGradeType gradeType)
        {
            _gradeTypeDict.TryGetValue(gradeType, out var value);
            Log.Assert(value != null, $"[{Name}] 등급 {gradeType} 행이 없다");
            return value;
        }

        public override void Clear()
        {
            _gradeTypeDict.Clear();
            base.Clear();
        }

        protected override void SubCollectionAdd(int key, CoreGradeData value)
        {
            base.SubCollectionAdd(key, value);
            _gradeTypeDict[value.CoreGradeType] = value;
        }
    }
}
