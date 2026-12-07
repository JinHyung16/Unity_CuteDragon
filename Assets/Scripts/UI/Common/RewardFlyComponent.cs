using Game.UIFramework;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class RewardFlyComponent : BaseComponent
    {
        public static readonly PrefabAuto<RewardFlyComponent> Auto =
            PrefabAuto.Get<RewardFlyComponent>("UI/Components/RewardFlyComponent");

        [SerializeField] private Image _icon;

        public RectTransform Rect => (RectTransform)transform;

        public void SetIcon(Sprite icon)
        {
            _icon.sprite = icon;
        }
    }
}
