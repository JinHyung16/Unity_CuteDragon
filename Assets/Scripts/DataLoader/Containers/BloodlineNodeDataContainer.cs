namespace Game.DataLoader
{
    public class BloodlineNodeDataContainer : BloodlineNodeDataDictionaryContainer
    {
        public BloodlineNodeData Get(BloodlineNodeType nodeType)
        {
            var rows = AllValueList;
            for(int i = 0; i < rows.Count; ++i)
            {
                if (rows[i].BloodlineNodeType == nodeType)
                {
                    return rows[i];
                }
            }
            return null;
        }
    }
}
