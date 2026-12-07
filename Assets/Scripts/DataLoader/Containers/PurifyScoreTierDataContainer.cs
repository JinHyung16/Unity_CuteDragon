namespace Game.DataLoader
{
    public class PurifyScoreTierDataContainer : PurifyScoreTierDataDictionaryContainer
    {
        public PurifyScoreTierData TierOf(float rate)
        {
            PurifyScoreTierData best = null;
            var values = AllValueList;
            for(int i = 0; i < values.Count; ++i)
            {
                var tier = values[i];
                if (tier.MinRate <= rate && (best == null || tier.MinRate > best.MinRate))
                {
                    best = tier;
                }
            }
            return best;
        }

        public override bool Validate(out string errorMessage)
        {
            if (base.Validate(out errorMessage) == false)
            {
                return false;
            }
            if (TierOf(0f) == null)
            {
                errorMessage = $"[{Name}] MinRate 0 인 행이 없다";
                return false;
            }
            return true;
        }
    }
}
