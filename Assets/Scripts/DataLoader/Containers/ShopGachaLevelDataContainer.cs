namespace Game.DataLoader
{
    public class ShopGachaLevelDataContainer : ShopGachaLevelDataDictionaryContainer
    {
        public int MaxLevel
        {
            get
            {
                var max = 0;
                for(int i = 0; i < AllValueList.Count; ++i)
                {
                    max = global::System.Math.Max(max, AllValueList[i].Level);
                }
                return max;
            }
        }

        public int LevelOf(int pullCount)
        {
            var level = 1;
            for(int i = 0; i < AllValueList.Count; ++i)
            {
                var row = AllValueList[i];
                if (pullCount >= row.RequiredPullCount && row.Level > level)
                {
                    level = row.Level;
                }
            }
            return level;
        }

        public int RequiredPullCount(int level)
        {
            for(int i = 0; i < AllValueList.Count; ++i)
            {
                if (AllValueList[i].Level == level)
                {
                    return AllValueList[i].RequiredPullCount;
                }
            }
            return 0;
        }
    }
}
