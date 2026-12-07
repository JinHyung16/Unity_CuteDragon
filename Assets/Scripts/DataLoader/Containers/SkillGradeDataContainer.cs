using System.Collections.Generic;
using Game.Utility;

namespace Game.DataLoader
{
    public class SkillGradeDataContainer : SkillGradeDataDictionaryContainer
    {
        private Dictionary<SkillGradeType, SkillGradeData> _gradeTypeDict;

        public SkillGradeData Of(SkillGradeType grade)
        {
            _gradeTypeDict.TryGetValue(grade, out var row);
            if (row == null)
            {
                Log.Assert(false, $"[{Name}] 스킬 등급 '{grade}' 행이 없다");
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

            _gradeTypeDict = new Dictionary<SkillGradeType, SkillGradeData>(count);
        }

        protected override void SubCollectionAdd(int key, SkillGradeData value)
        {
            base.SubCollectionAdd(key, value);

            _gradeTypeDict[value.SkillGradeType] = value;
        }
    }
}
