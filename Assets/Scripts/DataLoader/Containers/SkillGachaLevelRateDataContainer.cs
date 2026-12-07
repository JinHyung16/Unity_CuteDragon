using System.Collections.Generic;

namespace Game.DataLoader
{
    public class SkillGachaLevelRateDataContainer : SkillGachaLevelRateDataDictionaryContainer
    {
        private Dictionary<long, double> _rateDict;

        public double Rate(int level, SkillGradeType grade)
        {
            return _rateDict.TryGetValue(KeyOf(level, grade), out var rate) ? rate : 0d;
        }

        public override void Clear()
        {
            _rateDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _rateDict = new Dictionary<long, double>(count);
        }

        protected override void SubCollectionAdd(int key, SkillGachaLevelRateData value)
        {
            base.SubCollectionAdd(key, value);

            _rateDict[KeyOf(value.Level, value.SkillGradeType)] = value.Rate;
        }

        private static long KeyOf(int level, SkillGradeType grade)
        {
            return (long)level * 64 + (int)grade;
        }
    }
}
