using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public enum ItemDisplayType
    {
        Icon,
        IconAmount,
        IconName,
        IconNameAmount,
    }

    public class ItemComponent : BaseButtonComponent
    {
        private const string DefaultStyleKey = "Light";

        public const string DarkStyleKey = "Dark";

        public static readonly PrefabAuto<ItemComponent> Auto =
            PrefabAuto.Get<ItemComponent>("UI/Components/ItemComponent");

        public static readonly PrefabAuto<ItemComponent> IconAuto =
            PrefabAuto.Get<ItemComponent>("UI/Components/ItemIconComponent");

        [SerializeField] private Image _icon;

        [SerializeField] private TextMeshProUGUI _nameTmp;

        [SerializeField] private TextMeshProUGUI _amountTmp;

        [SerializeField] private ItemInfoTap _tap;

        [SerializeField] private UIEnableController _plateStyle;

        [SerializeField] private UIColorList _textStyle;

        public void SetData(ItemDisplayType displayType, Sprite icon, string itemName = null, string amount = null)
        {
            _icon.sprite = icon;
            _tap.Clear();
            var showName = displayType == ItemDisplayType.IconName || displayType == ItemDisplayType.IconNameAmount;
            var showAmount = displayType == ItemDisplayType.IconAmount || displayType == ItemDisplayType.IconNameAmount;
            _nameTmp.gameObject.SetActive(showName);
            _amountTmp.gameObject.SetActive(showAmount);
            _nameTmp.SetText(showName ? itemName : string.Empty);
            _amountTmp.SetText(showAmount ? amount : string.Empty);
        }

        public void SetInfo(ItemType itemType, int subId = 0)
        {
            _tap.Set(itemType, subId);
        }

        public void SetStyle(string key)
        {
            _plateStyle.Set(key);
            _textStyle.Set(key);
        }

        public void Release()
        {
            SetStyle(DefaultStyleKey);
            Auto.Release(this);
        }
    }
}
