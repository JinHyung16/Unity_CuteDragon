namespace Game.DataLoader
{
    public class PickupConfigDataContainer : PickupConfigDataSingleContainer
    {
        public bool IsCoinEnabled => Data.CoinEnabled != 0;
    }
}
