namespace Game.DataLoader
{
    public class BossHoverDataContainer : BossHoverDataDictionaryContainer
    {
        public BossHoverData Of(BossTierType tierType)
        {
            var rows = AllValueList;
            for(int i = 0; i < rows.Count; ++i)
            {
                if (rows[i].BossTierType == tierType)
                {
                    return rows[i];
                }
            }
            return null;
        }
    }
}
