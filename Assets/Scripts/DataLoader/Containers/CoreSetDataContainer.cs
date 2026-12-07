namespace Game.DataLoader
{
    public class CoreSetDataContainer : CoreSetDataDictionaryContainer
    {
        public CoreSetData GetBySet(CoreSetType setType)
        {
            var rows = AllValueList;
            for(int i = 0; i < rows.Count; ++i)
            {
                if (rows[i].CoreSetType == setType)
                {
                    return rows[i];
                }
            }
            return null;
        }
    }
}
