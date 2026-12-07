using System.Collections.Generic;

namespace Game.DataLoader
{
    public class AugmentGradeWeightDataContainer : AugmentGradeWeightDataDictionaryContainer
    {
        private Dictionary<int, double> _idWeightDict;

        public double Weight(StageLevelType level, AugmentGradeType grade)
        {
            return _idWeightDict.TryGetValue(KeyOf(level, grade), out var weight) ? weight : 0d;
        }

        public override void Clear()
        {
            _idWeightDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _idWeightDict = new Dictionary<int, double>(count);
        }

        protected override void SubCollectionAdd(int key, AugmentGradeWeightData value)
        {
            base.SubCollectionAdd(key, value);

            _idWeightDict[KeyOf(value.StageLevelType, value.AugmentGradeType)] = value.Weight;
        }

        private static int KeyOf(StageLevelType level, AugmentGradeType grade)
        {
            return (int)level * 16 + (int)grade;
        }
    }
}
