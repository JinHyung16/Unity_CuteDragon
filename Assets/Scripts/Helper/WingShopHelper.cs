using Game.Core;

namespace Game.UI
{
    public static class WingShopHelper
    {
        public static string AdAmount()
        {
            return Localization.GetString(LocalKey.Public_Count, GameRoot.Instance.WingConfigDataContainer.Data.AdWingAmount);
        }

        public static string DiamondAmount()
        {
            return Localization.GetString(LocalKey.Public_Count, GameRoot.Instance.WingConfigDataContainer.Data.DiamondWingAmount);
        }

        public static string DiamondCost()
        {
            return GameRoot.Instance.WingConfigDataContainer.Data.DiamondWingCost.ToString();
        }

        public static string AdLeft()
        {
            return Localization.GetString(LocalKey.WingShop_AdLeft, GameManager.Instance.WingMgr.AdLeft);
        }

        public static string DiamondLeft()
        {
            return Localization.GetString(LocalKey.WingShop_DiamondLeft, GameManager.Instance.WingMgr.DiamondLeft);
        }

        public static bool CanAd()
        {
            return GameManager.Instance.WingMgr.AdLeft > 0;
        }

        public static bool CanDiamond()
        {
            return GameManager.Instance.WingMgr.DiamondLeft > 0;
        }
    }
}
