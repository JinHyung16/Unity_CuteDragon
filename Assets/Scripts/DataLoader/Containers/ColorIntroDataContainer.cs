using System.Collections.Generic;

namespace Game.DataLoader
{
    public class ColorIntroDataContainer : ColorIntroDataDictionaryContainer
    {
        private readonly Dictionary<int, Dictionary<EnemyType, Dictionary<DragonColorType, int>>> _stageDict = new Dictionary<int, Dictionary<EnemyType, Dictionary<DragonColorType, int>>>(4);

        public bool HasRows(int stageNumber, EnemyType enemyType)
        {
            return _stageDict.TryGetValue(stageNumber, out var byType) && byType.ContainsKey(enemyType);
        }

        public bool Opened(int stageNumber, EnemyType enemyType, DragonColorType colorType, int phaseNumber)
        {
            if (_stageDict.TryGetValue(stageNumber, out var byType) == false || byType.TryGetValue(enemyType, out var byColor) == false)
            {
                return true;
            }
            return byColor.TryGetValue(colorType, out var first) && phaseNumber >= first;
        }

        public override void Clear()
        {
            _stageDict.Clear();
            base.Clear();
        }

        protected override void SubCollectionAdd(int key, ColorIntroData value)
        {
            base.SubCollectionAdd(key, value);
            if (_stageDict.TryGetValue(value.StageNumber, out var byType) == false)
            {
                byType = new Dictionary<EnemyType, Dictionary<DragonColorType, int>>(4);
                _stageDict[value.StageNumber] = byType;
            }
            if (byType.TryGetValue(value.EnemyType, out var byColor) == false)
            {
                byColor = new Dictionary<DragonColorType, int>(4);
                byType[value.EnemyType] = byColor;
            }
            byColor[value.DragonColorType] = value.FirstPhaseNumber;
        }
    }
}
