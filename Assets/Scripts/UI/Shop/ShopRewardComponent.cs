using Game.UIFramework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class ShopRewardComponent : BaseComponent, IPoolable
    {
        public static readonly PrefabAuto<ShopRewardComponent> Auto =
            PrefabAuto.Get<ShopRewardComponent>("UI/Components/ShopRewardComponent");

        [SerializeField] private Image _icon;
        [SerializeField] private TextMeshProUGUI _amount;
        [SerializeField] private ItemInfoTap _tap;

        void IPoolable.OnSpawn()
        {
        }

        void IPoolable.OnDespawn()
        {
        }

        public void SetData(ShopRewardEntry entry)
        {
            SetIcon(entry.Icon, entry.IconTint);
            _tap.Set(ItemInfoHelper.Of(entry.Currency));
            SetAmount(entry.AmountText, entry.AmountColor);
        }

        private void SetIcon(Sprite sprite, Color tint)
        {
            _icon.sprite = sprite;
            _icon.color = tint;
        }

        private void SetAmount(string text, Color color)
        {
            _amount.SetText(text);
            _amount.color = color;
        }
    }
}
