using System.Collections.Generic;
using Game.Utility;

namespace Game.DataLoader
{
    public class AugmentGradeDataContainer : AugmentGradeDataDictionaryContainer
    {
        private Dictionary<AugmentGradeType, AugmentGradeData> _gradeTypeDict;

        public AugmentGradeData Of(AugmentGradeType grade)
        {
            _gradeTypeDict.TryGetValue(grade, out var row);
            if (row == null)
            {
                Log.Assert(false, $"[{Name}] 등급 '{grade}' 행이 없다");
            }
            return row;
        }

        public override void Clear()
        {
            _gradeTypeDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _gradeTypeDict = new Dictionary<AugmentGradeType, AugmentGradeData>(count);
        }

        protected override void SubCollectionAdd(int key, AugmentGradeData value)
        {
            base.SubCollectionAdd(key, value);

            _gradeTypeDict[value.AugmentGradeType] = value;
        }
    }
}
