namespace Game.DataLoader
{
    public class SoldierCounterDataContainer : SoldierCounterDataDictionaryContainer
    {
        public SoldierCounterData Of(EnemyType enemyType)
        {
            var rows = AllValueList;
            for(int i = 0; i < rows.Count; ++i)
            {
                if (rows[i].EnemyType == enemyType)
                {
                    return rows[i];
                }
            }
            return null;
        }
    }
}
